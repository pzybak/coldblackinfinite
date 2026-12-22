using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A city's traffic: cars on every street and flyers in lanes over the avenues. Everything follows from the city's seed and the clock, so nothing is stored or sent, and every client sees the same cars in the same places.
/// <para>Cars keep a time-slotted rhythm: every car covers one block (120 m) every <see cref="Tg"/> seconds. Cars along X go through crossings in the first half of that beat and cars along Z in the second, so they interleave through every crossing without stopping and without lights.
/// Where a street ends at the port's grounds, its cars turn round in the crossing at the end and come back on the other side.</para>
/// <para>Flyers keep to lanes over the avenues, lanes along X a little lower than lanes along Z, so they cross over and under one another.</para>
/// <para>Each instance is one place in the rhythm on one stretch of lane (a slot); client/shaders/traffic.gdshader moves it with the clock and decides from a hash of which car it is whether a car is there, more where the city is dense.</para></summary>
public partial class TrafficView : Node3D
{
    // ---- tuning
    /// <summary>A car's speed, m/s; the beat in which it covers one block, s.</summary>
    public const double Vg = 12, Tg = StarSystem.CityPitch / Vg;
    /// <summary>A flyer's speed, m/s; the stretch of lane each slot covers in a beat (one avenue to the next), m; the beat, s.</summary>
    public const double Va = 36, Pa = StarSystem.CityPitch * 5, Ta = Pa / Va;
    /// <summary>How far off cars and flyers are drawn, m (beyond, they are smaller than a pixel).</summary>
    const double ReachG = 2600, ReachA = 6500, Slack = 260;
    /// <summary>The places in the beat a car may have on a block: for cars along X it puts them in crossings from 0.23 to 4.77 s into it, along Z from 5.23 to 9.77 s, clear of each other even across an avenue.</summary>
    static readonly double[] SlotsX = { 80, 90, 100 }, SlotsZ = { 20, 30, 40 };
    /// <summary>The flyers' heights over the ground, m: along X one way and the other, then along Z.</summary>
    static readonly double[] Alt = { 78, 88, 118, 128 };

    /// <summary>Within these of the eye cars and flyers have their full bodies, m; beyond, a few boxes (they are a few pixels long there).</summary>
    const double FineG = 220, FineA = 450;
    sealed class Found { public int Body; public D3 Origin; public float[] G = null!, A = null!, Gf = null!, Af = null!; }
    /// <summary>The modelled cars and flyers (art/traffic.py); each car picks one from its hash, in the shader.</summary>
    static readonly string[] CarModels = { "tr_car_a", "tr_car_b", "tr_car_c" }, FlyerModels = { "tr_fly_a", "tr_fly_b" };
    readonly List<MultiMeshInstance3D> _g = new(), _a = new(); readonly MultiMeshInstance3D _gf = new(), _af = new(); readonly List<ShaderMaterial> _mats = new(); ShaderMaterial _mg = null!, _ma = null!; bool _busy; int _body = -1; D3 _origin; bool _got; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    public static int Count;
    /// <summary>Ships standing on the ground of the body: where (a direction from its centre in its axes) and how far round them is taken up, m. Set by the ground view; the street under one is closed, and cars turn round short of it.</summary>
    public readonly List<(D3 n, double r)> Parked = new(); public string ParkedKey = ""; string _parkedFor = "";

    public override void _Ready()
    {
        ShaderMaterial Mat(bool air, int model, int models) { var m = new ShaderMaterial { Shader = Mats.Sh("traffic") }; m.SetShaderParameter(Sn.Of("air"), air); m.SetShaderParameter(Sn.Of("model"), model); m.SetShaderParameter(Sn.Of("models"), models); _mats.Add(m); return m; }
        MultiMeshInstance3D Mm(MultiMeshInstance3D m, ShaderMaterial mat, Mesh mesh) { m.Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = mesh }; m.MaterialOverride = mat; m.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; m.Visible = false; m.ExtraCullMargin = 400; AddChild(m); return m; }
        _mg = Mat(false, -1, 1); _ma = Mat(true, -1, 1); Mm(_gf, _mg, CarFar()); Mm(_af, _ma, FlyerFar());
        for (int k = 0; k < CarModels.Length; k++) _g.Add(Mm(new(), Mat(false, k, CarModels.Length), FromModel(CarModels[k])));
        for (int k = 0; k < FlyerModels.Length; k++) _a.Add(Mm(new(), Mat(true, k, FlyerModels.Length), FromModel(FlyerModels[k])));
    }
    public void Light(Vector3 sky, float night) { foreach (var m in _mats) { m.SetShaderParameter(Sn.Of("sky_light"), sky); m.SetShaderParameter(Sn.Of("eye_sun"), SpaceView.EyeSun); m.SetShaderParameter(Sn.Of("night"), night); } }

    /// <summary>Takes in what was gathered, gathers again where the eye has gone, places the lanes and sets the clock.</summary>
    public void Sync(Body? body, D3 cam, D3 rel, Quat rot, double now)
    {
        while (_done.TryDequeue(out var f)) { _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin; foreach (var m in _g) Fill(m.Multimesh, f.G); foreach (var m in _a) Fill(m.Multimesh, f.A); Fill(_gf.Multimesh, f.Gf); Fill(_af.Multimesh, f.Af); }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < ReachA + c.Reach * City.Edge); Count = 0;
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack || _parkedFor != ParkedKey)) { _busy = true; var bd = body; var at = cam; var parked = Parked.ToList(); _parkedFor = ParkedKey; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at, parked); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got; var tr = on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity;
        foreach (var m in _g.Concat(_a).Append(_gf).Append(_af)) { bool vis = on && m.Multimesh.InstanceCount > 0; if (m.Visible != vis) m.Visible = vis; if (vis) { m.Transform = tr; Count += m.Multimesh.InstanceCount; } }
        if (!on) return;
        double pg = Math.Floor(now / Tg), pa = Math.Floor(now / Ta);   /* the beat: how far into it, and which it is (kept small, so a float holds it exactly) */
        foreach (var m in _mats) { bool air = (bool)m.GetShaderParameter("air"); m.SetShaderParameter(Sn.Of("tau"), (float)(air ? now - pa * Ta : now - pg * Tg)); m.SetShaderParameter(Sn.Of("per"), (float)((air ? pa : pg) % 65536)); }
        var eye = GetViewport()?.GetCamera3D()?.GlobalPosition ?? Vector3.Zero; var near = RoverView.Live.Where(v => IsInstanceValid(v) && v.IsVisibleInTree()).Select(v => (v, d: (v.GlobalPosition - eye).LengthSquared())).Where(x => x.d < 400 * 400).OrderBy(x => x.d).Take(4).Select(x => new Vector4(x.v.GlobalPosition.X, x.v.GlobalPosition.Y, x.v.GlobalPosition.Z, (float)x.v.V.Def.Body.Max.X)).ToArray();
        var ob = new Vector4[4]; Array.Copy(near, ob, near.Length); foreach (var m in _mats) { m.SetShaderParameter(Sn.Of("obst"), ob); m.SetShaderParameter(Sn.Of("obsts"), near.Length); }
    }
    static void Fill(MultiMesh mm, float[] a) { int n = a.Length / 20; mm.InstanceCount = n; if (n > 0) mm.Buffer = a; }

    /// <summary>The slots round the eye, as instance buffers. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam, List<(D3 n, double r)> parked)
    {
        var t = body.Land; var g = new List<float>(); var a = new List<float>(); var gf = new List<float>(); var af = new List<float>(); const double P = StarSystem.CityPitch;
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > ReachA + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm()); double lim = c.Reach * City.Edge; var hs = new Dictionary<(long, long), double>();
            /* the ground at a crossing, m from the body's centre; nought in the sea */
            double H(long i, long j) { if (hs.TryGetValue((i, j), out var h)) return h; var n = c.Dir(i * P, j * P); h = t.Height(n, 2) - (t.Flats.Count > 0 ? t.Sink(n) : 0); if (t.HasSea && h < t.Sea + 0.5) h = double.NaN; return hs[(i, j)] = t.R + h; }
            uint salt = (uint)(c.Seed & 0xffffff);
            foreach (bool air in new[] { false, true })
            {
                double reach = air ? ReachA : ReachG, seg = air ? Pa : P; int step = air ? 5 : 1;
                for (int axis = 0; axis < 2; axis++)   // 0: lanes along X (lines of constant Z); 1: along Z
                {
                    double across = axis == 0 ? ez : ex, along = axis == 0 ? ex : ez;
                    long l0 = (long)Math.Ceiling(Math.Max(-lim, across - reach) / (P * step)) * step, l1 = (long)Math.Floor(Math.Min(lim, across + reach) / (P * step)) * step;
                    for (long line = l0; line <= l1; line += step)
                    {
                        double w = Terrain.LineW(line); var (block0, block1, has) = Blocked(c, axis, line);
                        if (!air) foreach (var (pn, pr) in parked)   /* a ship standing in the street: that stretch is closed too (one closed stretch a line: it and the port's grounds become one) */
                        {
                            var (sx, sz) = c.Plane(pn); double off = axis == 0 ? sz - line * P : sx - line * P, sa = axis == 0 ? sx : sz; if (Math.Abs(off) > w / 2 + pr) continue;
                            long s0 = (long)Math.Floor((sa - pr - 10) / P), s1 = (long)Math.Floor((sa + pr + 10) / P); if (has) { block0 = Math.Min(block0, s0); block1 = Math.Max(block1, s1); } else { block0 = s0; block1 = s1; has = true; }
                        } long m0 = (long)Math.Floor(Math.Max(-lim, along - reach) / seg), m1 = (long)Math.Floor(Math.Min(lim, along + reach) / seg);
                        for (long m = m0; m <= m1; m++)
                        {
                            if (!air && has && m >= block0 && m <= block1) continue; double s0 = m * seg, s1 = s0 + seg, mid = s0 + seg / 2;
                            double u = Math.Max(t.Density(c, axis == 0 ? mid : line * P, axis == 0 ? line * P : mid), Math.Max(t.Density(c, axis == 0 ? s0 : line * P, axis == 0 ? line * P : s0), t.Density(c, axis == 0 ? s1 : line * P, axis == 0 ? line * P : s1)));
                            if (u < 0.03) continue;
                            long ia = axis == 0 ? (long)Math.Round(s0 / P) : line, ja = axis == 0 ? line : (long)Math.Round(s0 / P), ib = axis == 0 ? (long)Math.Round(s1 / P) : line, jb = axis == 0 ? line : (long)Math.Round(s1 / P);
                            double h0 = H(ia, ja), h1 = H(ib, jb); if (double.IsNaN(h0) || double.IsNaN(h1)) continue;
                            var n0 = c.Dir(ia * P, ja * P); var n1 = c.Dir(ib * P, jb * P); var p0 = n0 * h0; var p1 = n1 * h1; double dm = ((p0 + p1) * 0.5 - cam).Length; if (dm > reach + seg) continue; var list = air ? (dm < FineA ? a : af) : (dm < FineG ? g : gf);
                            var up = (n0 + n1).Norm(); var dir = (p1 - p0); dir = (dir - up * dir.Dot(up)).Norm(); double slope = (h1 - h0) / seg;
                            uint ls = Mix(salt, (uint)axis, (uint)line);
                            for (int d = 0; d < 2; d++)   // d 0 runs the way the grid counts, d 1 back
                            {
                                var o = d == 0 ? p0 : p1; var x = d == 0 ? dir : -dir; var z = x.Cross(up); double sl = d == 0 ? slope : -slope;
                                if (air) { double alt = Alt[axis * 2 + d]; var at = o + up * alt - cam; for (int k = 0; k < 8; k++) Put(list, x, up, z, at, k * 75 + Rnd(ls, (uint)k) * 40, 6.0, sl, u, m, d == 0 ? -1 : 1, 1e6, Mix(ls, (uint)d, 0)); continue; }
                                var lanes = w > 20 ? new[] { 4.5, 10.5 } : new[] { 3.5 }; var slots = axis == 0 ? SlotsX : SlotsZ; var at0 = o - cam;
                                /* which car a slot holds: one running the way the grid counts is car m - beat, one running back m + beat. Where the street ends at the port's grounds, the lane running into the end turns round in the crossing there,
                                   and beyond the grounds each lane coming away carries the other lane's cars, turned round: the same car, so the same number and salt */
                                double fold = 1e6; float idb = m, sign = d == 0 ? -1 : 1; uint dsalt = (uint)d;
                                if (has)
                                {
                                    if (d == 0 && m == block0 - 1 || d == 1 && m == block1 + 1) fold = seg;
                                    if (d == 0 && m > block1) { idb = 2 * (block1 + 1) - 1 - m; sign = 1; dsalt = 1; }
                                    if (d == 1 && m < block0) { idb = 2 * block0 - 1 - m; sign = -1; dsalt = 0; }
                                }
                                for (int li = 0; li < lanes.Length; li++) foreach (var s in slots) Put(list, x, up, z, at0, s, lanes[li], sl, u, idb, sign, fold, Mix(ls, dsalt, (uint)li + 7));
                            }
                        }
                    }
                }
            }
        }
        return new() { Body = body.Id, Origin = cam, G = g.ToArray(), A = a.ToArray(), Gf = gf.ToArray(), Af = af.ToArray() };
    }
    /// <summary>The stretch of a grid line closed by the port's grounds, in blocks along it: the line through the middle of the grounds each way.</summary>
    static (long b0, long b1, bool has) Blocked(City c, int axis, long line) => axis == 0 ? (line == c.PortJ ? (-1, 0, true) : (0, 0, false)) : (line == 0 ? (c.PortJ - 1, c.PortJ, true) : (0, 0, false));
    /// <summary>One slot: its frame (X the way it runs, Y up, Z to its right) at the start of its stretch; COLOR (lane offset / 16, 0.5 + slope * 20, how built up, its salt); CUSTOM (its place in the beat, m; which car it is at beat nought; how that counts with the beats; where it turns round, m).</summary>
    static void Put(List<float> l, D3 x, D3 y, D3 z, D3 at, double slot, double lane, double slope, double u, float idb, float sign, double fold, uint salt)
    {
        l.AddRange(new[] { (float)x.X, (float)y.X, (float)z.X, (float)at.X, (float)x.Y, (float)y.Y, (float)z.Y, (float)at.Y, (float)x.Z, (float)y.Z, (float)z.Z, (float)at.Z,
            (float)(lane / 16), (float)Math.Clamp(0.5 + slope * 20, 0, 1), (float)u, (salt & 4095) / 4096f, (float)slot, idb, sign, (float)fold });
    }
    static uint Mix(uint a, uint b, uint c) { uint h = a * 0x9E3779B1u ^ b * 0x85EBCA77u ^ c * 0xC2B2AE3Du; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; return h; }
    static double Rnd(uint a, uint b) => (Mix(a, b, 99) & 0xffff) / 65536.0;

    // ---- shapes: part numbers in UV.x for the shader (0 body, 1 glass, 2 lamps ahead, 3 lamps behind, 4 a glowing strip)
    /// <summary>A car of the far century: a low rounded body on hidden wheels, a long glass canopy, a light bar across the nose and the tail, a glowing strip low along each side.</summary>
    static ArrayMesh Car()
    {
        var k = new Parts();
        k.Loft(-2.25f, 2.25f, 14, 18, 3.5f, 0, f => { float e = Edge(f, 0.12f, 0.1f); return (0.9f * (0.75f + 0.25f * e), 0.2f + 0.04f * (1 - e), 0.84f - 0.22f * (1 - Edge(f, 0.3f, 0.2f))); });
        k.Loft(-1.35f, 1.25f, 10, 14, 2.6f, 1, f => { float e = Edge(f, 0.35f, 0.25f); return (0.8f * (0.6f + 0.4f * e), 0.78f, 0.82f + 0.6f * e); });
        k.Box(2.12f, 2.2f, 0.58f, 0.68f, -0.62f, 0.62f, 2); k.Box(-2.2f, -2.12f, 0.6f, 0.7f, -0.7f, 0.7f, 3); k.Box(-1.7f, 1.7f, 0.2f, 0.26f, -0.88f, 0.88f, 4); return k.Mesh();
    }
    /// <summary>A flyer: a long teardrop with a bubble canopy forward, short stub wings with lift fans, a light bar at each end and a glowing strip underneath.</summary>
    static ArrayMesh Flyer()
    {
        var k = new Parts();
        k.Loft(-3.6f, 3.4f, 16, 18, 2.6f, 0, f => { float e = (float)Math.Sin(Math.PI * Math.Pow(f, 0.8)); return (1.0f * Math.Max(e, 0.05f) + 0.05f, -0.55f * Math.Max(e, 0.05f), 0.45f * Math.Max(e, 0.05f)); });
        k.Loft(0.2f, 2.6f, 8, 14, 2.4f, 1, f => { float e = (float)Math.Sin(Math.PI * f); return (0.7f * Math.Max(e, 0.05f), 0.2f, 0.25f + 0.55f * Math.Max(e, 0.05f)); });
        foreach (var sz in new[] { -1f, 1f }) { k.Box(-1.6f, -0.2f, -0.12f, 0.06f, sz > 0 ? 0.9f : -2.4f, sz > 0 ? 2.4f : -0.9f, 0); k.Loft(-1.4f, -0.4f, 6, 12, 2.2f, 4, f => (0.18f, -0.2f, -0.12f), sz * 1.9f); }
        k.Box(3.3f, 3.42f, -0.12f, 0.12f, -0.4f, 0.4f, 2); k.Box(-3.62f, -3.5f, -0.15f, 0.15f, -0.5f, 0.5f, 3); k.Box(-2.4f, 2.4f, -0.6f, -0.54f, -0.5f, 0.5f, 4); return k.Mesh();
    }
    static readonly Dictionary<string, int> TrafficParts = new() { ["tr_paint"] = 0, ["tr_glass"] = 1, ["tr_head"] = 2, ["tr_tail"] = 3, ["tr_under"] = 4, ["tr_trim"] = 5, ["tr_tyre"] = 6, ["tr_metal"] = 7 };
    static ArrayMesh FromModel(string name) => PartMesh.Load(name, TrafficParts, 5);
    /// <summary>The same, far off: a few boxes.</summary>
    static ArrayMesh CarFar() { var k = new Parts(); k.Box(-2.2f, 2.2f, 0.25f, 0.95f, -0.9f, 0.9f, 0); k.Box(-1.3f, 1.1f, 0.95f, 1.4f, -0.75f, 0.75f, 1); k.Box(2.2f, 2.24f, 0.6f, 0.7f, -0.7f, 0.7f, 2); k.Box(-2.24f, -2.2f, 0.62f, 0.72f, -0.75f, 0.75f, 3); return k.Mesh(); }
    static ArrayMesh FlyerFar() { var k = new Parts(); k.Box(-3.4f, 3.2f, -0.5f, 0.4f, -1.0f, 1.0f, 0); k.Box(-1.8f, -0.2f, -0.12f, 0.06f, -2.4f, 2.4f, 0); k.Box(3.2f, 3.4f, -0.15f, 0.15f, -0.5f, 0.5f, 2); k.Box(-3.6f, -3.4f, -0.2f, 0.2f, -1.2f, 1.2f, 3); k.Box(-2.6f, 2.6f, -0.56f, -0.5f, -0.8f, 0.8f, 4); return k.Mesh(); }
    /// <summary>1 along the middle of a length, easing to nought over the last a (fraction) at the back and b at the front.</summary>
    static float Edge(float f, float a, float b) { float r = f < a ? f / a : f > 1 - b ? (1 - f) / b : 1; return (float)Math.Sqrt(Math.Max(0, 1 - (1 - r) * (1 - r))); }
    sealed class Parts
    {
        readonly List<Vector3> _v = new(), _n = new(); readonly List<Vector2> _uv = new(); readonly List<int> _i = new();
        public void Box(float x0, float x1, float y0, float y1, float z0, float z1, int part)
        {
            void Q(Vector3 n, Vector3 a, Vector3 b, Vector3 c, Vector3 d) { int s = _v.Count; _v.AddRange(new[] { a, b, c, d }); for (int q = 0; q < 4; q++) { _n.Add(n); _uv.Add(new(part, 0)); } var t = new[] { s, s + 1, s + 2, s, s + 2, s + 3 }; if ((b - a).Cross(c - a).Dot(n) < 0) t = new[] { s, s + 2, s + 1, s, s + 3, s + 2 }; _i.AddRange(t); }
            Q(Vector3.Right, new(x1, y0, z0), new(x1, y1, z0), new(x1, y1, z1), new(x1, y0, z1)); Q(Vector3.Left, new(x0, y0, z0), new(x0, y1, z0), new(x0, y1, z1), new(x0, y0, z1));
            Q(Vector3.Up, new(x0, y1, z0), new(x1, y1, z0), new(x1, y1, z1), new(x0, y1, z1)); Q(Vector3.Down, new(x0, y0, z0), new(x1, y0, z0), new(x1, y0, z1), new(x0, y0, z1));
            Q(Vector3.Back, new(x0, y0, z1), new(x1, y0, z1), new(x1, y1, z1), new(x0, y1, z1)); Q(Vector3.Forward, new(x0, y0, z0), new(x1, y0, z0), new(x1, y1, z0), new(x0, y1, z0));
        }
        /// <summary>A body lofted along X from x0 to x1: rings of a rounded square (superellipse of power pw), each its half width, bottom and top from shape(fraction along), set off sideways by dz.</summary>
        public void Loft(float x0, float x1, int nx, int nr, float pw, int part, Func<float, (float w, float y0, float y1)> shape, float dz = 0)
        {
            int s = _v.Count;
            for (int i = 0; i <= nx; i++)
            {
                float f = i / (float)nx, x = x0 + (x1 - x0) * f; var (w, y0, y1) = shape(f); float hc = (y0 + y1) / 2, hh = Math.Max((y1 - y0) / 2, 0.01f); w = Math.Max(w, 0.01f);
                for (int r = 0; r < nr; r++)
                {
                    double a = Math.Tau * r / nr, c = Math.Cos(a), sn = Math.Sin(a); float cy = (float)(Math.Sign(c) * Math.Pow(Math.Abs(c), 2 / pw)), cz = (float)(Math.Sign(sn) * Math.Pow(Math.Abs(sn), 2 / pw));
                    _v.Add(new(x, hc + hh * cy, dz + w * cz)); var n = new Vector3(0, (float)(Math.Sign(c) * Math.Pow(Math.Abs(cy), pw - 1)) / hh, (float)(Math.Sign(sn) * Math.Pow(Math.Abs(cz), pw - 1)) / w);
                    if (i == 0 || i == nx) n += new Vector3(i == 0 ? -1 : 1, 0, 0) * n.Length() * 0.6f; _n.Add(n.Normalized()); _uv.Add(new(part, 0));
                }
            }
            for (int i = 0; i < nx; i++) for (int r = 0; r < nr; r++) { int a = s + i * nr + r, b = s + i * nr + (r + 1) % nr, c = a + nr, d = b + nr; _i.AddRange(new[] { a, b, d, a, d, c }); }
            foreach (int i in new[] { 0, nx }) { int cc = _v.Count; var (w, y0, y1) = shape(i / (float)nx); _v.Add(new(x0 + (x1 - x0) * i / nx, (y0 + y1) / 2, dz)); _n.Add(new(i == 0 ? -1 : 1, 0, 0)); _uv.Add(new(part, 0)); for (int r = 0; r < nr; r++) _i.AddRange(new[] { cc, s + i * nr + r, s + i * nr + (r + 1) % nr }); }
        }
        public ArrayMesh Mesh() { var arr = new Godot.Collections.Array(); arr.Resize((int)Godot.Mesh.ArrayType.Max); arr[(int)Godot.Mesh.ArrayType.Vertex] = _v.ToArray(); arr[(int)Godot.Mesh.ArrayType.Normal] = _n.ToArray(); arr[(int)Godot.Mesh.ArrayType.TexUV] = _uv.ToArray(); arr[(int)Godot.Mesh.ArrayType.Index] = _i.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr); return m; }
    }
}
