using Godot; using ColdBlack.Sim; using System.Collections.Concurrent;
namespace ColdBlack.Client;

/// <summary>The ground of a landable body, once the eye is low over it: a cube split into a quadtree of chunks on each face and bent into a sphere, finer near the eye.
/// Each chunk is a mesh built on a worker thread from <see cref="Terrain"/>, the same heights the server collides with, with skirts hanging from its edges to hide cracks between levels.
/// Chunks are placed relative to the eye from doubles every frame, so single precision holds up at any distance. Far off, the whole body is drawn by chunks scaled in toward the eye to fit the depth range, as <see cref="SpaceView"/> does with spheres;
/// further still, the sphere takes over, wearing a map baked from the same heights and colours, so the hand-over does not show.</summary>
public partial class GroundView : Node3D
{
    // ---- tuning
    /// <summary>Quads along a chunk's edge.</summary>
    public const int Seg = 32;
    /// <summary>A chunk splits in four when the eye is nearer than this many of its own widths: higher is finer and costlier. Set from the picture detail.</summary>
    public static double SplitK = 2.2;
    /// <summary>Chunks take over from the far sphere below this height, as a fraction of the body's radius, and give it back above Leave.</summary>
    public const double Take = 0.3, Leave = 0.36;
    /// <summary>Far ground is drawn scaled toward the eye so that it ends within this distance; other bodies are pushed out to just beyond it.</summary>
    public const double FarFit = 215000, Behind = 232000;
    /// <summary>Ground within this of the eye (by a chunk's far edge) is drawn at its true distance; beyond, distances are squeezed evenly so the horizon ends at FarFit.</summary>
    public const double Near = 20000;
    /// <summary>The finest chunk's vertex spacing, metres.</summary>
    public const double Finest = 0.8;
    /// <summary>Most finished chunks handed to the renderer in one frame, and most built at once.</summary>
    public const int ApplyPerFrame = 6; static readonly int Workers = Math.Clamp(System.Environment.ProcessorCount - 2, 1, 6);
    /// <summary>Size of the baked map the far sphere and the far chunks wear.</summary>
    public const int MapW = 2048, MapH = 1024;
    /// <summary>A chunk is rebuilt when the sun has moved this far (radians) across its sky since its shadows were worked out.</summary>
    public const double SunDrift = 0.006;

    World _w = null!; SpaceView _space = null!; int _body = -1; Terrain _t = null!; Patch[] _roots = Array.Empty<Patch>(); ShaderMaterial _mat = null!; readonly Dictionary<int, ShaderMaterial> _mats = new();
    readonly ConcurrentQueue<Job> _done = new(); readonly List<Patch> _want = new(); int _running; ulong _frame; readonly Stack<Chunk> _pool = new(); readonly List<Patch> _live = new();
    readonly Dictionary<int, (Image a, Image n)?> _maps = new(); readonly ConcurrentQueue<(int id, Image a, Image n)> _baked = new();
    D3 _relA, _relB; Quat _rotA, _rotB; double _tick = -1; string _frameId = ""; D3 _sunL;
    /// <summary>Chunks waiting to be built or being built, for pictures that wait until the ground has settled.</summary>
    /// <summary>Behind the loading screen: ground is put up as fast as it is built.</summary>
    public static bool Rush;
    public static int Busy; public static double BuildMs, LastBuildMs; public static int Built, Shown;
    /// <summary>For the check in TesterNotes.cs: every chunk redrawn all the time as if the sun raced, and the times one that should be in view was hidden as the frame was drawn.</summary>
    public static bool Watch; public static int Holes, Redrawn;

    sealed class Patch { public int Face, Level; public long X, Y; public Patch[]? Kids; public D3 Mid; public double Size; public Chunk? Mesh; public Job? Job; public ulong Seen, Wanted, Split; public D3 Sun; public D3 Origin; }
    /// <summary>A render layer only the ground is on, for decals that mark the ground and nothing standing on it (the scar behind a crashed ship).</summary>
    public const uint Layer = 1u << 1;
    sealed class Chunk { public MeshInstance3D M = null!; public ArrayMesh A = null!; public float K = -1; }
    sealed class Job { public Patch P = null!; public D3 Sun; public volatile bool Cancel; public Vector3[] V = null!, N = null!; public Color[] C = null!; public Vector2[] Uv = null!, Uv2 = null!; public byte[] L = null!; public float[] Pl = null!; public Vector3[]? WV, WN; public Vector2[]? WUv, WUv2; public D3 Origin; public double Ms; }

    /// <summary>How far distances past Near are squeezed now, for the air that is drawn over the ground.</summary>
    public double Squeeze = 1;
    /// <summary>The light the air gives the ground: the sky's own, and the cloud shadow already taken off the sun at the eye, which the ground puts back to lay its own.</summary>
    public void Light(Body? b, Vector3 sky, float shade, D3 sun, float hours)
    {
        _rocks.Light(sky); _sky = sky; if (_body < 0 || _mat == null) return; bool mine = b?.Id == _body; if (_seas.TryGetValue(_body, out var sm)) { sm.SetShaderParameter(Sn.Of("sky_light"), mine ? sky : Vector3.Zero); sm.SetShaderParameter(Sn.Of("eye_shade"), mine ? shade : 1); sm.SetShaderParameter(Sn.Of("sun_body"), sun.V()); sm.SetShaderParameter(Sn.Of("hours"), hours); sm.SetShaderParameter(Sn.Of("secs"), (float)(_w.Now % 3600)); } _mat.SetShaderParameter(Sn.Of("sky_light"), mine ? sky : Vector3.Zero); _mat.SetShaderParameter(Sn.Of("eye_shade"), mine ? shade : 1); _mat.SetShaderParameter(Sn.Of("sun_body"), sun.V()); _mat.SetShaderParameter(Sn.Of("hours"), hours); _mat.SetShaderParameter(Sn.Of("secs"), (float)(_w.Now % 3600));
    }
    readonly RockView _rocks = new(); readonly CityView _city = new(); readonly TrafficView _traffic = new(); readonly StreetView _street = new(); readonly FrontView _front = new(); readonly RoofView _roof = new(); readonly DomeView _domes = new(); readonly PeopleView _people = new(); readonly SignView _signs = new(); Vector3 _sky;
    public void Setup(World w, SpaceView space) { _w = w; _space = space; AddChild(_rocks); AddChild(_city); AddChild(_traffic); AddChild(_street); AddChild(_front); AddChild(_roof); AddChild(_domes); AddChild(_people); AddChild(_signs); }

    /// <summary>Picks the body, keeps the quadtree right for the eye, starts builds, takes in finished ones and places every chunk.</summary>
    /// <param name="frame">the frame everything is drawn in, and its</param><param name="fp">position and</param><param name="fr">rotation at the latest tick</param><param name="eye">the eye in frame axes, as drawn</param><param name="cp">the camera as drawn</param><param name="t">how far between the last two ticks this frame is drawn</param>
    public void Sync(World w, string frame, D3 fp, Quat fr, D3 eye, Vector3 cp, float t)
    {
        _w = w; _frame++; var inv = fr.Inv(); var eyeW = fp + fr * eye; SplitK = SpaceView.Detail switch { 2 => 2.2, 1 => 1.8, _ => 1.4 };
        foreach (var b in w.Sys.Bodies) if (b.Landable && !_maps.ContainsKey(b.Id) && (w.BodyNow[b.Id] - eyeW).Length < b.R * 120) { _maps[b.Id] = null; var bb = b; System.Threading.Tasks.Task.Run(() => { var (a, n) = Bake(bb); _baked.Enqueue((bb.Id, a, n)); }); }
        while (_baked.TryDequeue(out var m)) { _maps[m.id] = (m.a, m.n); var at = ImageTexture.CreateFromImage(m.a); var nt = ImageTexture.CreateFromImage(m.n); _space.Map(m.id, at, nt); Mat(m.id).SetShaderParameter(Sn.Of("albedo_map"), at); Mat(m.id).SetShaderParameter(Sn.Of("normal_map"), nt); Mat(m.id).SetShaderParameter(Sn.Of("has_map"), true); }
        // the body: the nearest landable one low enough, kept until the eye is clearly away
        int want = _body; if (_body >= 0 && ((w.BodyNow[_body] - eyeW).Length - w.Sys.Bodies[_body].R) > w.Sys.Bodies[_body].R * Leave) want = -1;
        if (want < 0) foreach (var b in w.Sys.Bodies) if (b.Landable && (w.BodyNow[b.Id] - eyeW).Length - b.R < b.R * Take) want = b.Id;
        if (want != _body) Switch(want);
        if (_body < 0) { _space.Under = -1; _space.Behind = 0; Busy = 0; _rocks.Sync(null, D3.Up, D3.Up, D3.Zero, Quat.Identity); _city.Sync(null, D3.Up, D3.Zero, Quat.Identity); _traffic.Sync(null, D3.Up, D3.Zero, Quat.Identity, 0); _people.Sync(null, D3.Up, D3.Zero, Quat.Identity, 0); _signs.Sync(null, D3.Up, D3.Zero, Quat.Identity); _street.Sync(null, D3.Up, D3.Zero, Quat.Identity); _front.Sync(null, D3.Up, D3.Zero, Quat.Identity); _roof.Sync(null, D3.Up, D3.Zero, Quat.Identity); _domes.Sync(null, D3.Up, D3.Zero, Quat.Identity); _city.Front(Vector3.Zero, 0); return; }
        var body = w.Sys.Bodies[_body];
        // where the body is, in frame axes, between the last two ticks: the ground near a moving ship must not step at the tick rate
        if (w.Now != _tick || _frameId != frame) { _relA = _tick < 0 ? inv * (w.BodyNow[_body] - fp) : _relB; _rotA = _tick < 0 ? inv * w.BodyRot(_body, w.Now) : _rotB; _relB = inv * (w.BodyNow[_body] - fp); _rotB = inv * w.BodyRot(_body, w.Now); if (w.Now - _tick > World.Dt * 1.5 || _tick < 0 || _frameId != frame) { _relA = _relB; _rotA = _rotB; } _tick = w.Now; _frameId = frame; }
        var rel = D3.Lerp(_relA, _relB, t); var rot = Quat.Slerp(_rotA, _rotB, t); var toBody = rot.Inv(); var camL = toBody * (eye - rel); _sunL = (w.BodyRot(_body, w.Now).Inv() * (w.BodyNow[0] - w.BodyNow[_body])).Norm();
        // the quadtree
        _want.Clear(); foreach (var r in _roots) Walk(r, camL, true);
        bool ready = _roots.All(r => r.Mesh != null); _space.Under = ready ? _body : -1;
        foreach (var p in _want.OrderBy(p => p.Level).ThenBy(p => (p.Mid - camL).Length / p.Size)) { if (_running >= (Rush ? 160 : Workers)) break; Start(p); }
        _rocks.Sync(body, camL, _sunL, rel, rot); _city.Sync(body, camL, rel, rot); { _traffic.Parked.Clear(); var key = new System.Text.StringBuilder(); foreach (var sh in _w.Ships) if (sh.Landed && !sh.Destroyed && _w.Spot(sh.LandedAt) is { } sg && sg.Body == body.Id) { var e = sh.Def.Envelope; double r = Math.Max(Math.Max(-e.Min.X, e.Max.X), Math.Max(-e.Min.Z, e.Max.Z)); _traffic.Parked.Add(((sg.Origin + sg.Rot * sh.LandPos).Norm(), r)); key.Append(sh.Id).Append((int)sh.LandPos.X).Append(','); } _traffic.ParkedKey = key.ToString(); }
        _traffic.Sync(body, camL, rel, rot, _w.Now); _people.Sync(body, camL, rel, rot, _w.Now); _signs.Sync(body, camL, rel, rot); _street.Sync(body, camL, rel, rot); _front.Sync(body, camL, rel, rot); _roof.Sync(body, camL, rel, rot); _domes.Sync(body, camL, rel, rot); _city.Front(_front.GlobalPosition, _front.Live ? (float)FrontView.Reach : 0); { float nt = (float)Math.Clamp((0.1 - camL.Norm().Dot(_sunL)) / 0.2, 0, 1); _city.Light(_sky, nt); _traffic.Light(_sky, nt); _people.Light(_sky, nt); _street.Light(nt); _front.Light(nt); } Busy = _want.Count + _running + _rocks.Busy + _city.Busy;
        for (int k = 0; k < (Rush ? 160 : ApplyPerFrame) && _done.TryDequeue(out var j); k++) Apply(j);
        if (Watch) Holes += Missing();
        // scale: the far ground is pulled in toward the eye so that it ends inside the depth range, and everything else in the sky is pushed out behind it
        double dc = camL.Length, rin = body.R - _t.Relief, far = Math.Sqrt(Math.Max(0, dc * dc - rin * rin)) + Math.Sqrt(Math.Max(0, DMath.Pow(body.R + _t.Relief, 2) - rin * rin)); double squeeze = far > FarFit ? (FarFit - Near) / (far - Near) : 1; Squeeze = squeeze;
        _space.Behind = ready ? (float)Behind : 0; var cpd = new D3(cp.X, cp.Y, cp.Z); Shown = 0; _mat.SetShaderParameter(Sn.Of("near"), (float)Near); _mat.SetShaderParameter(Sn.Of("squeeze"), (float)squeeze); _mat.SetShaderParameter(Sn.Of("eye_sun"), SpaceView.EyeSun); _mat.SetShaderParameter(Sn.Of("night"), (float)Math.Clamp((0.1 - camL.Norm().Dot(_sunL)) / 0.2, 0, 1)); if (_seas.TryGetValue(_body, out var sea)) { sea.SetShaderParameter(Sn.Of("near"), (float)Near); sea.SetShaderParameter(Sn.Of("squeeze"), (float)squeeze); sea.SetShaderParameter(Sn.Of("eye_sun"), SpaceView.EyeSun); }
        foreach (var p in _live) if (p.Mesh != null && p.Mesh.M.Visible)
        {   /* each chunk placed by its own factor, from its far edge, and the shader moves each vertex to the same squeeze: true size within Near, so things standing on the ground are not hidden behind ground drawn nearer than it is */
            Shown++; var at = rel + rot * p.Origin; double dmax = (at - cpd).Length + p.Size * 0.75, k2 = dmax <= Near || squeeze >= 1 ? 1 : (Near + (dmax - Near) * squeeze) / dmax; var dp = cpd + (at - cpd) * k2;
            p.Mesh.M.Transform = new Transform3D(new Basis(rot.Q()).Scaled(Vector3.One * (float)k2), dp.V()); if (p.Mesh.K != (float)k2) { p.Mesh.K = (float)k2; p.Mesh.M.SetInstanceShaderParameter("scale", p.Mesh.K); p.Mesh.M.ExtraCullMargin = k2 < 1 ? (float)(p.Size * k2) : 0; }
        }
        // let go of chunks nobody has needed for a while
        if (_frame % 30 == 0) foreach (var p in _live.Where(p => _frame - p.Seen > 120).ToList()) { if (p.Job != null) { p.Job.Cancel = true; p.Job = null; } p.Mesh!.M.Visible = false; _pool.Push(p.Mesh); p.Mesh = null; _live.Remove(p); }
    }

    ShaderMaterial Mat(int id) { if (!_mats.TryGetValue(id, out var m)) { m = new ShaderMaterial { Shader = Mats.Sh("ground") }; var b = _w.Sys.Bodies[id]; Ports(m, b.Land); double texel = b.R * Math.PI / MapH; m.SetShaderParameter(Sn.Of("map_from"), (float)(texel * Seg * SplitK * 0.7)); m.SetShaderParameter(Sn.Of("map_full"), (float)(texel * Seg * SplitK * 1.6)); _mats[id] = m; if (b.Land.HasSea) _seas[id] = SeaMat(b); if (b.SurfaceP > 0) { var o = AirView.Of(b); m.SetShaderParameter(Sn.Of("worn"), 1f); m.SetShaderParameter(Sn.Of("sand"), b.Kind == BodyKind.Desert ? 1f : 0f); m.SetShaderParameter(Sn.Of("sea"), b.Land.HasSea); m.SetShaderParameter(Sn.Of("cover"), (float)o.Cover); m.SetShaderParameter(Sn.Of("cloud_h"), (float)o.CloudH); m.SetShaderParameter(Sn.Of("radius"), (float)(b.R / 1000)); m.SetShaderParameter(Sn.Of("seed"), b.Seed % 1000 * 0.37f); } } return m; }

    void Switch(int body)
    {
        foreach (var r in _roots) Drop(r); foreach (var p in _live.ToList()) Drop(p); _live.Clear(); _roots = Array.Empty<Patch>(); _body = body; _tick = -1; if (body < 0) return;
        var b = _w.Sys.Bodies[body]; _t = b.Land; _mat = Mat(body); _roots = Enumerable.Range(0, 6).Select(f => NewPatch(f, 0, 0, 0)).ToArray();
    }
    Patch NewPatch(int f, int level, long x, long y) { double n = 1L << level, a = -1 + 2 * (x + 0.5) / n, c = -1 + 2 * (y + 0.5) / n; var d = Dir(f, a, c); var size = _t.R * Math.PI / 2 / n; return new Patch { Face = f, Level = level, X = x, Y = y, Size = size, Mid = d * (_t.R + _t.Surf(d, size / 4)) }; }

    /// <summary>Shows a patch or its four children, never neither: a patch stays up until all its children are built.</summary>
    void Walk(Patch p, D3 cam, bool show)
    {
        p.Seen = _frame; double dist = Math.Max(0, (cam - p.Mid).Length - p.Size * 0.75); bool split = p.Level < 24 && p.Size / Seg > Finest && dist < p.Size * SplitK;
        if (p.Mesh == null) Need(p);
        if (split)
        {
            p.Kids ??= new[] { NewPatch(p.Face, p.Level + 1, p.X * 2, p.Y * 2), NewPatch(p.Face, p.Level + 1, p.X * 2 + 1, p.Y * 2), NewPatch(p.Face, p.Level + 1, p.X * 2, p.Y * 2 + 1), NewPatch(p.Face, p.Level + 1, p.X * 2 + 1, p.Y * 2 + 1) };
            p.Split = _frame; bool kids = p.Kids.All(k => k.Mesh != null); Show(p, show && !kids); foreach (var k in p.Kids) Walk(k, cam, show && kids);
        }
        else { Show(p, show); if (show && p.Mesh != null && (Watch || (p.Sun - _sunL).Length > SunDrift)) Need(p); if (p.Kids != null) { foreach (var k in p.Kids) Hide(k); if (_frame - p.Split > 240) { foreach (var k in p.Kids) Drop(k); p.Kids = null; } } }
    }
    int Missing() { int n = 0; bool Leaf(Patch p) { if (p.Mesh is { M.Visible: true }) return true; if (p.Kids == null || p.Kids.Any(k => k.Mesh == null)) return false; foreach (var k in p.Kids) if (!Leaf(k)) n++; return true; } foreach (var r in _roots) if (!Leaf(r)) n++; return n; }
    void Hide(Patch p) { Show(p, false); if (p.Kids != null) foreach (var k in p.Kids) Hide(k); }
    void Show(Patch p, bool on) { if (p.Mesh != null && p.Mesh.M.Visible != on) p.Mesh.M.Visible = on; }
    void Need(Patch p) { if (p.Job == null && p.Wanted != _frame) { p.Wanted = _frame; _want.Add(p); } }
    /// <summary>Gives a patch's mesh back to the pool, and its children's.</summary>
    void Drop(Patch p) { if (p.Job != null) { p.Job.Cancel = true; p.Job = null; } if (p.Mesh != null) { p.Mesh.M.Visible = false; _pool.Push(p.Mesh); p.Mesh = null; _live.Remove(p); } if (p.Kids != null) { foreach (var k in p.Kids) Drop(k); p.Kids = null; } }

    void Start(Patch p)
    {
        var j = new Job { P = p, Sun = _sunL }; p.Job = j; _running++; var t = _t; var ld = (p.Face, p.Level, p.X, p.Y, p.Size);
        System.Threading.Tasks.Task.Run(() => { try { if (!j.Cancel) Build(j, t, ld.Face, ld.Level, ld.X, ld.Y, ld.Size); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(j); });
    }
    void Apply(Job j)
    {
        _running--; var p = j.P; if (p.Job != j) return; p.Job = null; if (j.Cancel || j.V == null) return; BuildMs += j.Ms; LastBuildMs = j.Ms; Built++; if (Watch && p.Mesh != null) Redrawn++;
        var c = p.Mesh ?? (_pool.Count > 0 ? _pool.Pop() : null); if (c == null) { c = new Chunk { A = new ArrayMesh() }; c.M = new MeshInstance3D { Mesh = c.A, CastShadow = GeometryInstance3D.ShadowCastingSetting.On, Layers = 1 | Layer }; AddChild(c.M); }
        c.A.ClearSurfaces(); var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = j.V; arr[(int)Mesh.ArrayType.Normal] = j.N; arr[(int)Mesh.ArrayType.Color] = j.C; arr[(int)Mesh.ArrayType.TexUV] = j.Uv; arr[(int)Mesh.ArrayType.TexUV2] = j.Uv2; arr[(int)Mesh.ArrayType.Custom0] = j.L; arr[(int)Mesh.ArrayType.Custom1] = j.Pl; arr[(int)Mesh.ArrayType.Index] = Index;
        c.A.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr, null, null, (Mesh.ArrayFormat)((long)Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Mesh.ArrayFormat.FormatCustom0Shift | (long)Mesh.ArrayCustomFormat.RgFloat << (int)Mesh.ArrayFormat.FormatCustom1Shift)); c.A.SurfaceSetMaterial(0, _mat); AddSea(c, j); if (p.Mesh == null) { c.M.Visible = false; _live.Add(p); }   /* one redrawn for the sun having moved stays in view: hidden, it left a black hole in the ground for a frame */ p.Mesh = c; p.Sun = j.Sun; p.Origin = j.Origin; static float M(double q) => (float)(q - Math.Floor(q / 64) * 64); c.M.SetInstanceShaderParameter("base", new Vector3(M(j.Origin.X), M(j.Origin.Y), M(j.Origin.Z)));
    }

    // ------------------------------------------------------------------ building a chunk, on a worker thread
    static readonly (D3 n, D3 u, D3 v)[] Faces = { (D3.Right, D3.Up, new(0, 0, 1)), (-D3.Right, new(0, 0, 1), D3.Up), (D3.Up, new(0, 0, 1), D3.Right), (-D3.Up, D3.Right, new(0, 0, 1)), (new(0, 0, 1), D3.Right, D3.Up), (new(0, 0, -1), D3.Up, D3.Right) };
    /// <summary>Unit direction at face coordinates a, b in [-1, 1]; the tangent warp spreads the cube's cells evenly over the sphere.</summary>
    static D3 Dir(int f, double a, double b) { var (n, u, v) = Faces[f]; return (n + u * DMath.Tan(a * Math.PI / 4) + v * DMath.Tan(b * Math.PI / 4)).Norm(); }
    static readonly int[] Index = MakeIndex();
    const int G = Seg + 1, Rim = 4 * Seg;
    static int[] MakeIndex()
    {
        var l = new List<int>(); for (int i = 0; i < Seg; i++) for (int j = 0; j < Seg; j++) { int a = i * G + j, b = a + G, c = a + 1, d = b + 1; l.AddRange(new[] { a, c, b, b, c, d }); }
        var ring = Ring(); for (int k = 0; k < Rim; k++) { int a = ring[k], b = ring[(k + 1) % Rim], c = G * G + k, d = G * G + (k + 1) % Rim; l.AddRange(new[] { a, b, c, b, d, c }); }
        return l.ToArray();
    }
    /// <summary>The edge vertices in order round the chunk, for the skirt.</summary>
    static int[] Ring() { var r = new List<int>(); for (int j = 0; j < Seg; j++) r.Add(j); for (int i = 0; i < Seg; i++) r.Add(i * G + Seg); for (int j = Seg; j > 0; j--) r.Add(Seg * G + j); for (int i = Seg; i > 0; i--) r.Add(i * G); return r.ToArray(); }
    static readonly int[] RingIdx = Ring();

    static void Build(Job j, Terrain t, int f, int level, long x, long y, double size)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); double n = 1L << level, a0 = -1 + 2 * x / n, b0 = -1 + 2 * y / n, ext = 2 / n, sp = size / Seg; int W = Seg + 3; var pos = new D3[W * W]; var dir = new D3[W * W]; var spot = new Terrain.Spot[W * W];
        for (int i = 0; i < W; i++) for (int k = 0; k < W; k++) { if (j.Cancel) return; var d = Dir(f, a0 + ext * (i - 1) / Seg, b0 + ext * (k - 1) / Seg); var s = t.At(d, sp); int q = i * W + k; dir[q] = d; spot[q] = s; }
        bool water = Wet(t, spot, dir, size);   /* near water: the sea bed at its own depth, and the sea a surface of its own over it */
        for (int q = 0; q < W * W; q++) pos[q] = dir[q] * (t.R + (water ? spot[q].H : Math.Max(spot[q].H, t.Sea)) - (t.Flats.Count > 0 ? t.Sink(dir[q]) : 0));
        var origin = pos[(Seg / 2 + 1) * W + Seg / 2 + 1]; j.Origin = origin; int nv = G * G + Rim; var V = new Vector3[nv]; var N = new Vector3[nv]; var C = new Color[nv]; var U = new Vector2[nv]; var U2 = new Vector2[nv]; var L = new byte[nv * 4]; var Pl = new float[nv * 2];
        for (int i = 0; i < G; i++) for (int k = 0; k < G; k++)
        {
            if (j.Cancel) return; int q = (i + 1) * W + k + 1, v = i * G + k; var d = dir[q]; var nn = (pos[q + W] - pos[q - W]).Cross(pos[q + 1] - pos[q - 1]).Norm(); if (nn.Dot(d) < 0) nn = -nn;
            V[v] = (pos[q] - origin).V(); N[v] = nn.V(); C[v] = Paint(spot[q], 1 - nn.Dot(d), t.Tone(d, sp), t, d, t.Cities.Count > 0 ? -1 : sp); if (t.Cities.Count > 0) Town(t, d, L, Pl, v);   /* the streets are drawn by the shader, from where the vertex is on its city's grid */ if (water) C[v] = SeaBed(C[v], spot[q].H - t.Sea); U[v] = new((float)d.X, (float)d.Y); U2[v] = new((float)d.Z, i % 2 == 0 && k % 2 == 0 ? Shade(t, pos[q], d, nn, j.Sun, sp, size) : 0);
        }
        // shadows were worked out at every other vertex; the rest take the mean of their worked-out neighbours
        for (int i = 0; i < G; i++) for (int k = 0; k < G; k++) { if (i % 2 == 0 && k % 2 == 0) continue; float a = 0; int c = 0; for (int di = -1; di <= 1; di++) for (int dk = -1; dk <= 1; dk++) { int ii = i + di, kk = k + dk; if (ii < 0 || kk < 0 || ii >= G || kk >= G || ii % 2 != 0 || kk % 2 != 0) continue; a += U2[ii * G + kk].Y; c++; } U2[i * G + k].Y = c > 0 ? a / c : 1; }
        double skirt = sp * 4 + 2; for (int k = 0; k < Rim; k++) { int e = RingIdx[k], v = G * G + k; var d = new D3(U[e].X, U[e].Y, U2[e].X); V[v] = V[e] - (d * skirt).V(); N[v] = N[e]; C[v] = C[e]; U[v] = U[e]; U2[v] = U2[e]; for (int b = 0; b < 4; b++) L[v * 4 + b] = L[e * 4 + b]; Pl[v * 2] = Pl[e * 2]; Pl[v * 2 + 1] = Pl[e * 2 + 1]; }
        if (water) SeaSurface(j, t, dir, W, origin); j.V = V; j.N = N; j.C = C; j.Uv = U; j.Uv2 = U2; j.L = L; j.Pl = Pl; j.Ms = sw.Elapsed.TotalMilliseconds;
    }
    /// <summary>How much of the sun a point of ground sees, 0 to 1: steps toward the sun in growing strides, each against coarser ground, keeping the lowest angle above it. The sun is half a degree wide, so the edge is that soft.</summary>
    public static float Shade(Terrain t, D3 p, D3 up, D3 n, D3 sun, double sp, double size)
    {
        double el = up.Dot(sun); if (el < -0.03) return 0; if (el > 0.75) return 1; double low = 1, top = t.R + t.Peak, step = sp * 0.75, reach = Math.Min(t.R * 0.15, Math.Max(size * 60, 20000));
        for (double s = step; s < reach; s *= 1.45)
        {
            var q = p + sun * s; double ql = q.Length; if (ql > top) break; double h = t.Height(q / ql, Math.Max(sp, s * 0.08)); low = Math.Min(low, (ql - t.R - h) / s); if (low < -0.006) return 0;
        }
        return (float)Math.Clamp(0.5 + low / 0.0093, 0, 1);
    }

    // ------------------------------------------------------------------ colour, shared by the chunks and the baked map
    /// <summary>The ground's colour in sRGB: highland grey, darker smoother basalt in the flooded basins, bright fresh ejecta round young craters, a little darker and browner on steep slopes where rock shows through, and patches of soil of differing age.</summary>
    public static Color Paint(Terrain.Spot s, double slope, double tone, Terrain t, D3 n, double sp = 1e9)
    {
        if (t.Cities.Count > 0 && sp >= 0) { var c = Paint(s, slope, tone, t, n, -1); return c.A < 0.5 ? c : Streets(c, t, n, sp, out _, out _); }   /* sp under nought: the land's own colour, under the city */
        if (t.Worn != null) return Weathered(s, slope, tone, t, n); bool icy = t.Icy;
        float r, g, b; if (icy) { r = 0.72f; g = 0.75f; b = 0.79f; } else { r = 0.40f; g = 0.386f; b = 0.367f; }
        float m = (float)s.Mare; if (m > 0) { var (mr, mg, mb) = icy ? (0.47f, 0.52f, 0.57f) : (0.25f, 0.247f, 0.241f); r += (mr - r) * m; g += (mg - g) * m; b += (mb - b) * m; }
        float fr = (float)Math.Min(1, s.Fresh) * 0.8f; if (fr > 0) { var (cr, cg, cb) = icy ? (0.93f, 0.95f, 0.97f) : (0.58f, 0.57f, 0.55f); r += (cr - r) * fr; g += (cg - g) * fr; b += (cb - b) * fr; }
        float st = (float)Math.Clamp((slope - 0.1) / 0.45, 0, 1); float k = 1 - 0.2f * st + 0.06f * (float)tone; return new(r * k * (1 + 0.03f * st), g * k, b * k * (1 - 0.04f * st));
    }
    /// <summary>The same where there is air. Dry worlds: rust and tan sand, darker in the basins, bare rock on slopes. Icy ones: old ice stained by what falls out of the haze. Wet ones: beaches, dull green and brown lowland, rock, and snow where it is cold enough. Alpha: under a half is sea, by a two hundredth a metre.</summary>
    static Color Weathered(Terrain.Spot s, double slope, double tone, Terrain t, D3 n)
    {
        static Color C(float r, float g, float b) => new(r, g, b); float st = (float)Math.Clamp((slope - 0.04) / 0.16, 0, 1), m = (float)s.Mare, k = 1 + 0.07f * (float)tone; Color c;
        if (t.Worn == BodyKind.Desert) { float v = (float)(t.Hue * 0.5 + 0.5); var sand = C(0.60f, 0.40f, 0.25f).Lerp(C(0.66f, 0.54f, 0.38f), v); c = sand.Lerp(C(0.38f, 0.27f, 0.21f), m * 0.75f).Lerp(C(0.40f, 0.29f, 0.23f), st * 0.85f); }
        else if (t.Worn == BodyKind.Ice) { float hi = (float)Math.Clamp((s.H - 800) / 2500, 0, 1); c = C(0.66f, 0.64f, 0.60f).Lerp(C(0.40f, 0.39f, 0.38f), m * 0.7f).Lerp(C(0.52f, 0.45f, 0.37f), (float)Math.Clamp(tone * 1.2, 0, 0.6)).Lerp(C(0.84f, 0.86f, 0.88f), hi * 0.8f).Lerp(C(0.46f, 0.47f, 0.49f), st * 0.7f); }
        else
        {
            double h = s.H - t.Sea, cold = t.Warm - h * 0.0065 - 38 * n.Y * n.Y + 12 + tone * 2; var low = C(0.30f, 0.31f, 0.21f).Lerp(C(0.48f, 0.42f, 0.31f), (float)Math.Clamp(0.45 + tone * 1.3 + t.Hue * 0.3 + h * 0.0003, 0, 1)); float up = (float)Math.Clamp((h - 900) / 1800, 0, 1), beach = (float)Math.Clamp(1 - (h - 4) / 22, 0, 1), snow = (float)Math.Clamp(-cold / 5, 0, 1) * (1 - st * 0.8f);
            c = low.Lerp(C(0.42f, 0.39f, 0.35f), up).Lerp(C(0.36f, 0.34f, 0.32f), st).Lerp(C(0.62f, 0.56f, 0.44f), beach * (1 - st)).Lerp(C(0.86f, 0.88f, 0.90f), snow); if (h < 0) { c = C(0.46f, 0.44f, 0.36f); k = 1; if (cold < -8) { c = C(0.80f, 0.84f, 0.88f); return new(c.R, c.G, c.B, 0.56f); } /* the sea is frozen over there */ }
        }
        float fr = (float)Math.Min(1, s.Fresh) * 0.5f; c = c.Lerp(C(0.7f, 0.66f, 0.6f), fr * 0.5f); return new(c.R * k, c.G * k, c.B * k, t.HasSea ? (float)Math.Clamp(0.5 + (s.H - t.Sea) / 200, 0, 1) : 1);
    }
    /// <summary>What a chunk's vertex carries for the shader to draw a city's ground with: how built up it is, which of its body's cities it is in, and where it is on that city's plane (m).</summary>
    static void Town(Terrain t, D3 n, byte[] L, float[] Pl, int v)
    {
        for (int k = 0; k < t.Cities.Count; k++)
        {
            var city = t.Cities[k]; if (!city.Near(n, 500)) continue; var (x, z) = city.Plane(n); double u = t.Density(city, x, z); if (u <= 0 && !city.Near(n)) continue;
            L[v * 4] = (byte)(Math.Clamp(u, 0, 1) * 255); L[v * 4 + 2] = (byte)k; Pl[v * 2] = (float)x; Pl[v * 2 + 1] = (float)z; return;
        }
    }
    /// <summary>The port's grounds and forecourt of each of a body's cities (x0, x1, z0, z1 on its plane), for the ground shader.</summary>
    static void Ports(ShaderMaterial m, Terrain t)
    {
        var g = new Vector4[2]; var f = new Vector4[2]; for (int k = 0; k < Math.Min(2, t.Cities.Count); k++) { var c = t.Cities[k]; var (a, b, d, e) = c.Grounds; g[k] = new((float)a, (float)b, (float)d, (float)e); (a, b, d, e) = c.Forecourt; f[k] = new((float)a, (float)b, (float)d, (float)e); }
        m.SetShaderParameter(Sn.Of("port_g"), g); m.SetShaderParameter(Sn.Of("port_f"), f);
    }
    /// <summary>A city's ground over the land's own colour: asphalt streets, pavements along them, paved or planted yards, fading out where the city thins. Close enough to see them (vertex spacing sp, m), the streets are drawn; further off, their mean.
    /// Also says how built up the spot is and whether it is street, for the lights at night.</summary>
    public static Color Streets(Color c, Terrain t, D3 n, double sp, out float urban, out float street)
    {
        urban = 0; street = 0; foreach (var city in t.Cities)
        {
            if (!city.Near(n)) continue; var (x, z) = city.Plane(n); double u = t.Density(city, x, z); if (u <= 0) continue; const double P = StarSystem.CityPitch; urban = (float)u;
            var (into, kind) = Terrain.Lay(city, x, z);
            var asphalt = new Color(0.21f, 0.21f, 0.22f); var pave = new Color(0.55f, 0.54f, 0.51f); var yard = kind == 1 ? new Color(0.25f, 0.34f, 0.18f) : kind == 2 ? new Color(0.62f, 0.61f, 0.58f) : u > 0.55 ? new Color(0.47f, 0.46f, 0.43f) : new Color(0.29f, 0.33f, 0.22f); Color tc;
            if (sp > 6) { tc = asphalt.Lerp(pave, 0.45f).Lerp(yard, 0.3f); street = 0.4f; }
            else if (into < 0) { tc = asphalt; street = 1; }
            else if (into < 4.5) tc = into < 0.25 ? new Color(0.62f, 0.61f, 0.58f) : pave; else tc = yard;
            c = c.Lerp(tc, (float)Math.Clamp(u * 5, 0, 1)) with { A = c.A }; break;
        }
        return c;
    }
    /// <summary>The far sphere's maps: colour (sRGB) and the ground's normal in the body's axes, one texel per step of longitude and latitude, from heights at the texel's own scale.</summary>
    internal static (Image a, Image n) Bake(Body b, int mw = MapW, int mh = MapH)
    {
        var t = b.Land; double texel = b.R * Math.PI / mh; var h = new double[mw * mh]; var sp = new Terrain.Spot[mw * mh]; var tone = new double[mw * mh];
        D3 At(int x, int y) => At2(x, y);
        D3 At2(double x, double y) { double th = (y + 0.5) / mh * Math.PI, ph = ((x + 0.5) / mw - 0.5) * 2 * Math.PI; return new(DMath.Sin(th) * DMath.Sin(ph), DMath.Cos(th), DMath.Sin(th) * DMath.Cos(ph)); }
        System.Threading.Tasks.Parallel.For(0, mh, y => { for (int x = 0; x < mw; x++) { var d = At(x, y); var s = t.At(d, texel * 2.5); sp[y * mw + x] = s; h[y * mw + x] = Math.Max(s.H, t.Sea); tone[y * mw + x] = t.Tone(d, texel); } });
        var ca = new byte[mw * mh * 4]; var cn = new byte[mw * mh * 4];
        System.Threading.Tasks.Parallel.For(0, mh, y =>
        {
            for (int x = 0; x < mw; x++)
            {
                D3 P(int i, int k) { k = Math.Clamp(k, 0, mh - 1); i = (i + mw) % mw; return At(i, k) * (b.R + h[k * mw + i]); }
                var d = At(x, y); var nn = (P(x + 1, y) - P(x - 1, y)).Cross(P(x, y + 1) - P(x, y - 1)).Norm(); if (nn.Dot(d) < 0) nn = -nn; if (!nn.Finite || nn.Length < 0.5) nn = d;
                var c = Paint(sp[y * mw + x], 1 - nn.Dot(d), tone[y * mw + x], t, d); int q = (y * mw + x) * 4, qa = q; double ub = 0; if (t.Cities.Count > 0) foreach (var (du, dv) in new[] { (0.0, 0.0), (0.35, 0.0), (-0.35, 0.0), (0.0, 0.35), (0.0, -0.35) }) ub = Math.Max(ub, t.Urban(At2(x + du, y + dv))); cn[q + 3] = (byte)Math.Clamp(Math.Sqrt(ub) * 255, 0, 255);
                ca[qa + 3] = (byte)Math.Clamp(c.A * 255 + 0.5, 0, 255); ca[qa] = (byte)Math.Clamp(c.R * 255 + 0.5, 0, 255); ca[qa + 1] = (byte)Math.Clamp(c.G * 255 + 0.5, 0, 255); ca[qa + 2] = (byte)Math.Clamp(c.B * 255 + 0.5, 0, 255);
                cn[q] = (byte)Math.Clamp((nn.X * 0.5 + 0.5) * 255 + 0.5, 0, 255); cn[q + 1] = (byte)Math.Clamp((nn.Y * 0.5 + 0.5) * 255 + 0.5, 0, 255); cn[q + 2] = (byte)Math.Clamp((nn.Z * 0.5 + 0.5) * 255 + 0.5, 0, 255);
            }
        });
        var ia = Image.CreateFromData(mw, mh, false, Image.Format.Rgba8, ca); var inn = Image.CreateFromData(mw, mh, false, Image.Format.Rgba8, cn); ia.GenerateMipmaps(); inn.GenerateMipmaps(); return (ia, inn);
    }
}
