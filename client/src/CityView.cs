using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The buildings of the cities round the eye, the same ones the server collides with (<see cref="Terrain.Block"/>), arcologies among them (sim/CityArcology.cs): gathered on a worker thread out to <see cref="Reach"/>, again once the eye has moved a good part of the near reach,
/// and drawn as instances of one box stretched to each building, its faces drawn by client/shaders/city.gdshader. Those near the eye cast shadows; the rest do not.</summary>
public partial class CityView : Node3D
{
    // ---- tuning
    /// <summary>How far off buildings are drawn, m (within the ground's true-distance range, so the air's haze lies over them right), and how near they cast shadows.</summary>
    public const double Reach = 19000, Shadows = 1600;
    /// <summary>How far the eye may move before the buildings are gathered again, m.</summary>
    const double Slack = 220;

    /// <summary>The shapes buildings are made in: a plain block, a tower set back once as it rises, one tapering with its corners cut, a many-sided drum, the mast on a megatower, and a block cut in slices that the shader turns as it rises.</summary>
    const int Forms = 6; public const int Block = 0, Stepped = 1, Taper = 2, Drum = 3, Spire = 4, Twist = 5;
    sealed class Found { public int Body; public D3 Origin; public float[][] Near = null!, Far = null!; public float Sealed; }
    readonly MultiMeshInstance3D[] _near = new MultiMeshInstance3D[Forms], _far = new MultiMeshInstance3D[Forms]; ShaderMaterial _mat = null!; bool _busy; int _body = -1; D3 _origin; Found? _got; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    static ArrayMesh[]? _shapes;
    /// <summary>Gathers under way, for pictures that wait for the ground; buildings drawn.</summary>
    public int Busy => _busy ? 1 : 0; public static int Count;

    public override void _Ready()
    {
        _shapes ??= Shapes(); _mat = new ShaderMaterial { Shader = Mats.Sh("city") };
        for (int f = 0; f < Forms; f++) foreach (var (set, sh) in new[] { (_near, true), (_far, false) }) { var m = set[f] = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = _shapes[f] }, MaterialOverride = _mat, CastShadow = sh ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; AddChild(m); }
    }
    /// <summary>Light from the sky where there is air, and how dark it is: the windows light up at dusk.</summary>
    public void Light(Vector3 sky, float night) { _mat.SetShaderParameter(Sn.Of("sky_light"), sky); _mat.SetShaderParameter(Sn.Of("eye_sun"), SpaceView.EyeSun); _mat.SetShaderParameter(Sn.Of("night"), night); }

    /// <summary>Takes in what was gathered, asks for more where the eye has gone, and places the buildings.</summary>
    /// <param name="cam">the eye in the body's axes, from its centre</param><param name="rel">the body's centre and</param><param name="rot">turn in frame axes, as drawn</param>
    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var f)) { _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = f; _body = f.Body; _origin = f.Origin; for (int k = 0; k < Forms; k++) { Fill(_near[k].Multimesh, f.Near[k], f.Near[k].Length / 20); Fill(_far[k].Multimesh, f.Far[k], f.Far[k].Length / 20); } _mat.SetShaderParameter(Sn.Of("sealed"), f.Sealed); }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < Reach + c.Reach * City.Edge); Count = 0;
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got != null; var tr = on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity;
        foreach (var m in _near.Concat(_far)) { bool vis = on && m.Multimesh.InstanceCount > 0; if (m.Visible != vis) m.Visible = vis; if (vis) { m.Transform = tr; Count += m.Multimesh.InstanceCount; } }
    }
    static void Fill(MultiMesh mm, float[] a, int n) { mm.InstanceCount = n; if (n > 0) mm.Buffer = a; }

    /// <summary>The buildings round the eye, as instance buffers: those near enough to cast shadows, and the rest. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam)
    {
        var t = body.Land; var near = Enumerable.Range(0, Forms).Select(_ => new List<float>()).ToArray(); var far = Enumerable.Range(0, Forms).Select(_ => new List<float>()).ToArray(); float seal = 0;
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > Reach + c.Reach * City.Edge) continue; seal = c.Sealed ? 1 : 0; var (ex, ez) = c.Plane(cam.Norm()); double lim = c.Reach * City.Edge;
            double x0 = Math.Max(-lim, ex - Reach), x1 = Math.Min(lim, ex + Reach), z0 = Math.Max(-lim, ez - Reach), z1 = Math.Min(lim, ez + Reach); if (x0 > x1 || z0 > z1) continue;
            var (i0, j0) = Terrain.BlockOf(x0, z0); var (i1, j1) = Terrain.BlockOf(x1, z1); for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++) { var bl = t.Block(c, i, j); if (bl.Length == 0) continue; var fr = Frontable(bl); bool arc = t.ArcologyAt(c, i, j) != null; for (int bk = 0; bk < bl.Length; bk++)
            {
                var b = bl[bk]; if (Terrain.BlockOf(b.X, b.Z) != (i, j)) continue;   /* a part of an arcology over this block, drawn from the block its middle is in */
                var nb = c.Dir(b.X, b.Z); var bx = (c.X - nb * c.X.Dot(nb)).Norm(); var bz = nb.Cross(bx); var at = nb * (body.R + b.Base) - cam; double d = at.Length; if (d > Reach) continue;
                var (x, y, z) = (bx * b.A, nb * b.High, bz * b.B); bool part = arc && b.Kind != 5; var col = part ? ArcColour(b) : Colour(b, c.Sealed); col.A = Form(b) == Twist ? 0.5f : fr[bk] ? 1f : part ? 0.92f : 0.95f; bool sh = d < Shadows + b.High; int form = Form(b);
                (sh ? near : far)[form].AddRange(new[] { (float)x.X, (float)y.X, (float)z.X, (float)at.X, (float)x.Y, (float)y.Y, (float)z.Y, (float)at.Y, (float)x.Z, (float)y.Z, (float)z.Z, (float)at.Z, col.R, col.G, col.B, col.A, (float)b.A, (float)b.B, (float)b.High, b.Kind + (b.Look % 997) / 997f });
                if (b.High > 1.4 * c.Tall && b.Kind == 0) { double sh2 = b.High * 0.1, sw = Math.Min(b.A, b.B) * 0.05; var top = at + nb * b.High; var (sx, sy, sz) = (bx * sw, nb * sh2, bz * sw); (sh ? near : far)[Spire].AddRange(new[] { (float)sx.X, (float)sy.X, (float)sz.X, (float)top.X, (float)sx.Y, (float)sy.Y, (float)sz.Y, (float)top.Y, (float)sx.Z, (float)sy.Z, (float)sz.Z, (float)top.Z, 0.7f, 0.72f, 0.75f, 0.95f, (float)sw, (float)sw, (float)sh2, 7 + (b.Look % 997) / 997f }); }
            } }
        }
        return new() { Body = body.Id, Origin = cam, Near = near.Select(x => x.ToArray()).ToArray(), Far = far.Select(x => x.ToArray()).ToArray(), Sealed = seal };
    }
    /// <summary>Which buildings of a block have their ground storey modelled near the eye (client/src/FrontView.cs): plain and stepped blocks of every kind but houses and bridges, and not towers standing in a podium (the podium is the street front).</summary>
    public static bool[] Frontable(Building[] bl)
    {
        bool pod = bl.Any(b => b.Kind == 5); var r = new bool[bl.Length];
        for (int i = 0; i < bl.Length; i++) { var b = bl[i]; int f = Form(b); r[i] = (f == Block || f == Stepped) && b.Kind is 0 or 1 or 2 or 4 or 5 && !(pod && b.Kind != 5); }
        return r;
    }
    /// <summary>Where the modelled ground floors are: buildings that can take them whose footing is within r of this point (in the world) are drawn without their own ground storey.</summary>
    public void Front(Vector3 at, float r) { _mat.SetShaderParameter(Sn.Of("front_c"), at); _mat.SetShaderParameter(Sn.Of("front_r"), r); }
    /// <summary>A building's own colour, sRGB, from its kind and number: glass towers in steel greys, offices in concrete, flats and houses in plaster and brick, works in painted sheet, podiums in stone. Sealed cities are panelled in pale composites.</summary>
    static Color Colour(Building b, bool shut)
    {
        Color[] glass = { new("6c7a86"), new("4e5c6a"), new("7c8a8c"), new("5a6470"), new("8a8f96") }, concrete = { new("d8dbd8"), new("c4c8c8"), new("e2ded4"), new("b8bec2") }, plaster = { new("dcd8cc"), new("c8ccc4"), new("b4bcbc"), new("e4e0d4"), new("a8b4b0"), new("cfc8b8") },
            sheet = { new("8a9298"), new("6e7c78"), new("7c8490"), new("9a948a") }, stone = { new("c8c4b8"), new("b0b4b4"), new("d4d0c4") }, panel = { new("d0d4d8"), new("c0c6cc"), new("dcdedc"), new("b0b8be") }, bridge = { new("9aa4ac") };
        if (b.Kind == 6) return bridge[0];
        uint k = b.Look >> 8; var set = shut && b.Kind != 0 ? panel : b.Kind switch { 0 => glass, 1 => concrete, 2 or 3 => plaster, 4 => sheet, _ => stone }; return set[k % (uint)set.Length];
    }
    /// <summary>The colour of a part of an arcology above its deck: pale ceramic, the same all through one arcology (its parts share the high digits of their number).</summary>
    static Color ArcColour(Building b) { Color[] set = { new("e6e4de"), new("d4dce0"), new("dcd6cc"), new("c8d2d4") }; return set[(b.Look >> 20) % (uint)set.Length]; }
    /// <summary>Which shape a building is made in, from its kind and number: glass towers in every shape, offices plain or stepped, the rest plain blocks.</summary>
    public static int Form(Building b) { uint q = b.Look % 100; return b.Kind switch { 0 => q < 14 ? Block : q < 30 ? Stepped : q < 55 ? Taper : q < 75 ? Drum : Twist, 1 => q < 55 ? Block : q < 80 ? Stepped : Taper, _ => Block }; }
    /// <summary>The shapes, each within -1 to 1 across and 0 to 1 up, flat faced so the shader can lay out floors and windows on each face.</summary>
    static ArrayMesh[] Shapes()
    {
        static (double, double)[] Ring(int n, double cut) { if (n == 4) return new[] { (1.0, 1.0), (-1.0, 1.0), (-1.0, -1.0), (1.0, -1.0) }; if (n == 8) { double c = 1 - cut; return new (double, double)[] { (1, c), (c, 1), (-c, 1), (-1, c), (-1, -c), (-c, -1), (c, -1), (1, -c) }; } return Enumerable.Range(0, n).Select(i => (Math.Cos(i * Math.Tau / n), Math.Sin(i * Math.Tau / n))).ToArray(); }
        return new[] { Prism(Ring(4, 0), (0, 1, 1, 1)), Prism(Ring(4, 0), (0, 0.66, 1, 1), (0.66, 1, 0.8, 0.8)), Prism(Ring(8, 0.3), (0, 0.15, 1, 1), (0.15, 1, 1, 0.58)), Prism(Ring(16, 0), (0, 1, 1, 1)), Prism(Ring(8, 0.3), (0, 1, 1, 0.08)), Prism(Ring(4, 0), Enumerable.Range(0, 16).Select(i => (i / 16.0, (i + 1) / 16.0, 1.0, 1.0)).ToArray()) };
    }
    /// <summary>A shape from tiers stacked up: each from y0 to y1, its outline scaled from s0 at the bottom to s1 at the top, with a flat roof on each and a flat underside.</summary>
    static ArrayMesh Prism((double x, double z)[] ring, params (double y0, double y1, double s0, double s1)[] tiers)
    {
        var v = new List<Vector3>(); var n = new List<Vector3>(); var idx = new List<int>(); int k = ring.Length;
        foreach (var (y0, y1, s0, s1) in tiers)
        {
            if (y1 <= y0) continue;
            for (int i = 0; i < k; i++)
            {
                var (ax, az) = ring[i]; var (bx, bz) = ring[(i + 1) % k]; var a0 = new Vector3((float)(ax * s0), (float)y0, (float)(az * s0)); var b0 = new Vector3((float)(bx * s0), (float)y0, (float)(bz * s0)); var a1 = new Vector3((float)(ax * s1), (float)y1, (float)(az * s1)); var b1 = new Vector3((float)(bx * s1), (float)y1, (float)(bz * s1));
                var nn = (b0 - a0).Cross(a1 - a0).Normalized(); if (nn.Dot(new Vector3((float)(ax + bx), 0, (float)(az + bz))) < 0) nn = -nn; int st = v.Count; v.AddRange(new[] { a0, b0, b1, a1 }); for (int q = 0; q < 4; q++) n.Add(nn);
                var tri = new[] { st, st + 1, st + 2, st, st + 2, st + 3 }; if ((b0 - a0).Cross(b1 - a0).Dot(nn) < 0) tri = new[] { st, st + 2, st + 1, st, st + 3, st + 2 }; idx.AddRange(tri);
            }
            if (y1 < 0.999 && s1 == tiers.First(q => q.y0 >= y1 - 1e-9 && q.y1 > y1).s0) continue;   /* no roof where the next tier carries straight on */
            int c = v.Count; v.Add(new(0, (float)y1, 0)); n.Add(Vector3.Up); for (int i = 0; i < k; i++) { v.Add(new((float)(ring[i].x * s1), (float)y1, (float)(ring[i].z * s1))); n.Add(Vector3.Up); }
            for (int i = 0; i < k; i++) { int a = c + 1 + i, b = c + 1 + (i + 1) % k; var t = new[] { c, a, b }; if ((v[a] - v[c]).Cross(v[b] - v[c]).Dot(Vector3.Up) < 0) t = new[] { c, b, a }; idx.AddRange(t); }
        }
        { int c = v.Count; var (y0, _, s0, _) = tiers[0]; for (int i = 0; i < k; i++) { v.Add(new((float)(ring[i].x * s0), (float)y0, (float)(ring[i].z * s0))); n.Add(Vector3.Down); }   /* a soffit underneath, seen where a deck spans a street */
            for (int i = 1; i < k - 1; i++) { var t = new[] { c, c + i, c + i + 1 }; if ((v[t[1]] - v[c]).Cross(v[t[2]] - v[c]).Dot(Vector3.Down) < 0) t = new[] { c, c + i + 1, c + i }; idx.AddRange(t); } }
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Mesh.ArrayType.Normal] = n.ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
