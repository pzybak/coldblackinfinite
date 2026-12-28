using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>People walking round the blocks of a city, on the pavements (near ones from the same clothes as everybody else, art/figures/walk.py; further ones from art/walkers.py). Like the traffic, everything follows from the city's seed and the clock: nothing is stored or sent, and every client sees the same people in the same places.
/// <para>Round each block run three lanes, two going one way and one the other, each lane three streams of people a little apart, a stream all of one outfit in colours of their own. In a stream everyone walks at <see cref="V"/>, evenly spaced but for a jitter of their own, round and round the block.
/// Each instance is one slot on one stretch of a stream (a side of the block, or part of one where the ground bends): client/shaders/people.gdshader works out from the clock which person is in it, if any, walks them and dresses them.
/// They step round shelters and information pillars.</para></summary>
public partial class PeopleView : Node3D
{
    // ---- tuning
    /// <summary>Walking speed, m/s; the clock's cycle, s (V·T in whole centimetres, so the shader can carry the cycles over exactly).</summary>
    public const double V = 1.3, T = 1000;
    /// <summary>Within Near of the eye people have their full bodies; out to Mid, a rough one; out to Far, four boxes; how far the eye may move before they are placed again, m.</summary>
    const double Near = 60, Mid = 150, Far = 380, Slack = 20;
    /// <summary>The lanes, m in from the kerb (the shader keeps the same list), and the gap between people in one stream where the city is densest, m.</summary>
    static readonly double[] Lanes = { 2.05, 2.6, 3.95 };
    const double Gap = 27;
    /// <summary>How many outfits walk about near the eye; after them, the rough body, and the boxes.</summary>
    const int Outfits = 12, Rough = Outfits, Boxes = Outfits + 1; static string Body(int k) => k == Rough ? "wk_far" : k == Boxes ? "wk_dot" : "people/walk" + k;
    /// <summary>The multimesh that casts the near people's shadows, after one per body.</summary>
    const int Shadows = Outfits + 2;
    static readonly Dictionary<string, int> Parts = new() { ["wk_skin"] = 0, ["wk_hair"] = 1, ["wk_top"] = 2, ["wk_legs"] = 3, ["wk_shoe"] = 4, ["wk_trim"] = 5, ["wk_hat"] = 6, ["wk_helm"] = 7 };

    sealed class Found { public int Body; public D3 Origin; public List<float>[] Sets = null!; }
    readonly List<MultiMeshInstance3D> _mm = new(); ShaderMaterial _mat = null!; bool _busy, _got; int _body = -1; D3 _origin; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    public static int Count;
    static ShaderMaterial Dress() { var m = new ShaderMaterial { Shader = Mats.Sh("people") }; foreach (var t in new[] { "col", "nrm" }) m.SetShaderParameter(t, GD.Load<Texture2D>($"res://textures/walk_{t}.png")); return m; }
    /// <summary>For the test pictures: one of every body, side by side along x, standing or in mid stride, facing -z.</summary>
    public static Node3D Row(float gap, uint salt)
    {
        var r = new Node3D(); var mat = Dress(); for (int k = 0; k < Outfits; k++)
        {
            var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = PartMesh.Walker(Body(k), Parts, k), InstanceCount = 1 }; float x = (k - (Outfits - 1) / 2f) * gap;
            mm.Buffer = new[] { 0f, 0, 1, x, 0, 1, 0, 0, -1, 0, 0, 0, 0, 9 + k % 3, 2, 0, 0, 1, 1, salt + k * 7 }; r.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mat, ExtraCullMargin = 5 });
        }
        return r;
    }

    public override void _Ready()
    {
        _mat = Dress();
        var meshes = Enumerable.Range(0, Shadows).Select(k => PartMesh.Walker(Body(k), Parts, k < Outfits ? k : -1)).ToArray();
        /* the near bodies, then the rough one further off, the boxes further still, then the rough one again casting the near ones' shadows (a twelfth of the triangles in every shadow map) */
        for (int k = 0; k <= Shadows; k++) { var m = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = meshes[k == Shadows ? Rough : k] }, MaterialOverride = _mat, CastShadow = k == Shadows ? GeometryInstance3D.ShadowCastingSetting.ShadowsOnly : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, ExtraCullMargin = 60 }; AddChild(m); _mm.Add(m); }
    }
    public void Light(Vector3 sky, float night) { _mat.SetShaderParameter(Sn.Of("sky_light"), sky); _mat.SetShaderParameter(Sn.Of("eye_sun"), SpaceView.EyeSun); _mat.SetShaderParameter(Sn.Of("night"), night); }

    /// <summary>How loud the city is where the eye is, 0 to 1: its traffic, and the people on the pavement about it. Main sets the sounds from these.</summary>
    public static float Traffic, Walkers;
    static void Hear(Body? body, D3 cam)
    {
        Traffic = Walkers = 0; if (body == null) return; var t = body.Land; const double P = StarSystem.CityPitch;
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > c.Reach * City.Edge + 600) continue; var n = cam.Norm(); var (ex, ez) = c.Plane(n); double u = Math.Min(1, t.Density(c, ex, ez)); if (u <= 0) continue;
            double h = cam.Length - t.R - t.Height(n, 1); long ki = (long)Math.Round(ex / P), kj = (long)Math.Round(ez / P);
            double sx = Math.Abs(ex - ki * P) - Terrain.LineW(ki) / 2, sz = Math.Abs(ez - kj * P) - Terrain.LineW(kj) / 2, kerb = Math.Min(sx, sz);   /* m from the nearest kerb: negative in the road */
            float tr = (float)(u * Math.Clamp(1 - h / 500, 0, 1) * (0.4 + 0.6 * Math.Exp(-Math.Max(0, kerb) / 35))), wk = (float)(u * Math.Clamp(1 - h / 50, 0, 1) * (0.35 + 0.65 * Math.Exp(-Math.Max(0, kerb - Terrain.Pavement) / 12)) * (c.InGrounds(ex, ez) ? 0.3 : 1));
            if (c.Sealed) { bool under = kerb > Terrain.GalleryIn && kerb < Terrain.Pavement && h < Terrain.GalleryHigh; tr *= under ? 0.3f : 1; wk *= under ? 1 : 0.25f; }   /* the gallery glass between: the street muffled inside, the people muffled outside */
            Traffic = Math.Max(Traffic, tr); Walkers = Math.Max(Walkers, wk);
        }
    }

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot, double now)
    {
        Hear(body, cam);
        while (_done.TryDequeue(out var f)) { _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin; for (int k = 0; k < _mm.Count; k++) { var a = k < Shadows ? f.Sets[k] : f.Sets.Take(Outfits).SelectMany(x => x).ToList(); int n = a.Count / 20; _mm[k].Multimesh.InstanceCount = n; if (n > 0) _mm[k].Multimesh.Buffer = a.ToArray(); } }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < Far + c.Reach * City.Edge) && cam.Length - body.R < 600 + body.Land.Height(cam.Norm(), 30); Count = 0;
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got; var tr = on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity;
        foreach (var m in _mm) { bool vis = on && m.Multimesh.InstanceCount > 0; if (m.Visible != vis) m.Visible = vis; if (vis) { m.Transform = tr; if (m != _mm[Shadows]) Count += m.Multimesh.InstanceCount; } }
        if (!on) return;
        double cyc = Math.Floor(now / T); _mat.SetShaderParameter(Sn.Of("tau"), (float)(now - cyc * T)); _mat.SetShaderParameter(Sn.Of("cyc"), (int)(cyc % 1048576));
    }

    /// <summary>The slots round the eye, as instance buffers per body. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam)
    {
        var t = body.Land; var sets = Enumerable.Range(0, Shadows).Select(_ => new List<float>()).ToArray();
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > Far + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm());   /* where the air cannot be breathed they walk under the galleries' glass, which covers their lanes */
            var (i0, j0) = Terrain.BlockOf(ex - Far, ez - Far); var (i1, j1) = Terrain.BlockOf(ex + Far, ez + Far); uint seed = (uint)(c.Seed & 0xffffffff);
            for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++)
            {
                var (x0, x1, z0, z1) = Terrain.BlockAt(i, j); double mx = (x0 + x1) / 2, mz = (z0 + z1) / 2;
                { double dx = Math.Max(Math.Abs(mx - ex) - (x1 - x0) / 2, 0), dz = Math.Max(Math.Abs(mz - ez) - (z1 - z0) / 2, 0); if (dx * dx + dz * dz > Far * Far) continue; }
                double u = t.Density(c, mx, mz); if (u < 0.05) continue;
                if (c.InGrounds(mx, z0 - 3) || c.InGrounds(mx, z1 + 3) || c.InGrounds(x0 - 3, mz) || c.InGrounds(x1 + 3, mz)) continue;   /* a block beside the port's grounds */
                double H(double x, double z) { var n = c.Dir(x, z); return t.R + t.Height(n, 1) - (t.Flats.Count > 0 ? t.Sink(n) : 0); }
                if (t.HasSea && H(mx, mz) < t.R + t.Sea + 0.3) continue;
                var obs = new List<(int kind, double x, double z, double ox, double oz)>(); StreetView.Place(c, i, j, (kind, x, z, ox, oz, _) => { if (kind is StreetView.Shelter or StreetView.Pillar or StreetView.Bench) obs.Add((kind, x, z, ox, oz)); });
                uint bh = StreetView.Mix(seed, (uint)i, (uint)j); float salt = (float)(bh % 65521);
                /* people standing: waiting under the shelters, and at the corners to cross */
                int spot = 0; void Stand(double x, double z, double fx, double fz, double odds, bool sit = false)
                {
                    double dd = Math.Sqrt((x - ex) * (x - ex) + (z - ez) * (z - ez)); if (dd > Far) return; var n = c.Dir(x, z); var at = n * H(x, z) - cam; var f = c.X * fx + c.Z * fz; var X = (f - n * f.Dot(n)).Norm(); var Z = X.Cross(n);
                    uint sh = StreetView.Mix(bh, (uint)spot++, 77); int m = (int)(sh % 3); float own = (float)(sh % 65521);
                    sets[dd < Near ? (int)(sh / 3 % Outfits) : dd < Mid ? Rough : Boxes].AddRange(new[] { (float)X.X, (float)n.X, (float)Z.X, (float)at.X, (float)X.Y, (float)n.Y, (float)Z.Y, (float)at.Y, (float)X.Z, (float)n.Z, (float)Z.Z, (float)at.Z, 0f, (float)(9 + m), (float)odds, sit ? 1f : 0f, 0f, 1f, 1f, own });
                }
                foreach (var (kind, ox, oz, fx, fz) in obs) if (kind == StreetView.Shelter) foreach (var a in new[] { -1.5, -0.2, 1.1 }) Stand(ox - fz * a + fx * 0.45, oz + fx * a + fz * 0.45, fx, fz, 0.2 + 0.5 * Math.Min(u, 1));
                /* and sitting on the benches, facing the road, two to a bench at most */
                foreach (var (kind, bx, bz, fx, fz) in obs) if (kind == StreetView.Bench) foreach (var a in new[] { -0.5, 0.55 }) Stand(bx + fz * a - fx * 0.06, bz - fx * a - fz * 0.06, fx, fz, 0.25 + 0.35 * Math.Min(u, 1), true);
                {
                    var sides = new (double sx, double sz, double ax, double az, double len)[] { (x0, z0, 1, 0, x1 - x0), (x1, z1, -1, 0, x1 - x0), (x1, z0, 0, 1, z1 - z0), (x0, z1, 0, -1, z1 - z0) };
                    foreach (var (sx, sz, ax, az, len) in sides)
                    {
                        double ox = az, oz = -ax; if (c.InGrounds(sx + ax * len / 2 + ox * 3, sz + az * len / 2 + oz * 3)) continue;
                        foreach (var a in new[] { 3.6, 4.5, len - 4.4 }) Stand(sx + ax * a - ox * 1.15, sz + az * a - oz * 1.15, ox, oz, 0.1 + 0.25 * Math.Min(u, 1));
                    }
                }
                for (int l = 0; l < Lanes.Length; l++) for (int m = 0; m < 3; m++)
                {
                    double e = Lanes[l] + (m - 1) * 0.12; var cs = new (double x, double z)[] { (x0 + e, z0 + e), (x1 - e, z0 + e), (x1 - e, z1 - e), (x0 + e, z1 - e) };
                    {   /* go round so that inward is the frame's +Z (X along, Y up, Z = X x Y), as the shader takes it */
                        var n0 = c.Dir(cs[0].x, cs[0].z); var a = c.Dir(cs[1].x, cs[1].z) - n0; var zf = a.Cross(n0); var inw = c.Dir(mx, mz) - n0; if (zf.Dot(inw) < 0) cs = new[] { cs[0], cs[3], cs[2], cs[1] };
                    }
                    double P = 0; var sl = new double[4]; for (int k = 0; k < 4; k++) { var (ax, az) = cs[k]; var (bx, bz) = cs[(k + 1) % 4]; sl[k] = Math.Sqrt((bx - ax) * (bx - ax) + (bz - az) * (bz - az)); P += sl[k]; }
                    double S = P / Math.Max(1, Math.Round(P / (Gap / (0.25 + 0.75 * Math.Min(u, 1))))); double p0 = 0;
                    for (int k = 0; k < 4; k++)
                    {
                        var (ax, az) = cs[k]; var (bx, bz) = cs[(k + 1) % 4]; double len = sl[k], ux = (bx - ax) / len, uz = (bz - az) / len;
                        double sh = -1000, pl = -1000;   /* where along this side a shelter and a pillar stand, if they do */
                        foreach (var (kind, ox, oz, _, _) in obs) { double al = (ox - ax) * ux + (oz - az) * uz, off = Math.Abs(-(ox - ax) * uz + (oz - az) * ux); if (off < 2.5 && al > -1 && al < len + 1) { if (kind == StreetView.Shelter) sh = al; else pl = al; } }
                        /* cut where the ground bends, so a stretch is near enough straight */
                        int ns = 1; double h0 = H(ax, az), h1 = H(bx, bz);
                        for (int q = 1; q < 4; q++) { double f = q / 4.0; if (Math.Abs(H(ax + (bx - ax) * f, az + (bz - az) * f) - (h0 + (h1 - h0) * f)) > 0.06) { ns = Math.Max(2, (int)Math.Ceiling(len / 20)); break; } }
                        for (int q = 0; q < ns; q++)
                        {
                            double fa = q / (double)ns, fb = (q + 1) / (double)ns, L = len / ns, sx = ax + (bx - ax) * fa, sz = az + (bz - az) * fa, cx = sx + (bx - ax) / ns / 2, cz = sz + (bz - az) / ns / 2;
                            double dd = Math.Sqrt((cx - ex) * (cx - ex) + (cz - ez) * (cz - ez)) - L / 2; if (dd > Far) continue; int set = dd < Near ? (int)((StreetView.Mix(bh, 7, 7) % Outfits + (l * 3 + m) * 5) % Outfits) : dd < Mid ? Rough : Boxes;
                            var na = c.Dir(sx, sz); var A = na * H(sx, sz); var B = c.Dir(ax + (bx - ax) * fb, az + (bz - az) * fb) * H(ax + (bx - ax) * fb, az + (bz - az) * fb); var d = B - A; double up = d.Dot(na); var X = (d - na * up).Norm(); var Z = X.Cross(na); var at = A - cam;
                            int K = (int)Math.Min(Math.Ceiling(L / S) + 3, Math.Round(P / S)); float slope = (float)(up / L);
                            for (int s = 0; s < K; s++)
                                sets[set].AddRange(new[] { (float)X.X, (float)na.X, (float)Z.X, (float)at.X, (float)X.Y, (float)na.Y, (float)Z.Y, (float)at.Y, (float)X.Z, (float)na.Z, (float)Z.Z, (float)at.Z,
                                    slope, (float)(l * 3 + m + Math.Min(u, 1) * 0.999), (float)(sh - L * q), (float)(pl - L * q), (float)(p0 + L * q + 1024 * s), (float)L, (float)P, salt });
                        }
                        p0 += len;
                    }
                }
            }
        }
        return new() { Body = body.Id, Origin = cam, Sets = sets };
    }
}
