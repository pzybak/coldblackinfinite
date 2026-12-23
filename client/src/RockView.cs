using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The loose rocks on the ground round the eye, the same ones the server collides with (<see cref="Terrain.Rocks"/>). Each size class is gathered on a worker thread out to its own reach, and again once the eye has moved a good part of it;
/// drawn as instances of a few rock shapes, placed from doubles every frame like the ground's chunks.</summary>
public partial class RockView : Node3D
{
    // ---- tuning
    /// <summary>How far off each class is drawn, m, at full picture detail.</summary>
    static readonly double[] Reach = { 18, 80, 420, 2200 };
    /// <summary>Shapes to a class, and the part of its reach the eye may move before a class is gathered again.</summary>
    const int Shapes = 4; const double Slack = 0.15;
    /// <summary>Rocks within this part of their class's reach get the full shape, the rest one with a sixteenth of the triangles.</summary>
    const double Fine = 0.22; const int Sets = Shapes * 2;

    sealed class Batch { public int Body = -1; public D3 Origin, Sun; public bool Busy; public readonly MultiMeshInstance3D[] M = new MultiMeshInstance3D[Sets]; }
    sealed class Found { public int Body; public D3 Origin, Sun; public float[][] Data = null!; }
    ShaderMaterial _mat = null!; /* light from the sky, where there is air */ public void Light(Vector3 sky) { _mat.SetShaderParameter(Sn.Of("sky_light"), sky); _mat.SetShaderParameter(Sn.Of("eye_sun"), SpaceView.EyeSun); }
    readonly Batch[] _b = new Batch[Terrain.RockClasses.Length]; readonly System.Collections.Concurrent.ConcurrentQueue<(int cls, Found? f)> _done = new(); static ArrayMesh[,]? _shapes;
    /// <summary>Classes being gathered, for pictures that wait for the ground; rocks drawn.</summary>
    public int Busy => _b.Count(b => b is { Busy: true }); public static int Count;

    public override void _Ready()
    {
        _shapes ??= MakeShapes(); var mat = _mat = new ShaderMaterial { Shader = Mats.Sh("rock") };
        for (int c = 0; c < _b.Length; c++) { _b[c] = new(); for (int k = 0; k < Sets; k++) { var m = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, UseColors = true, UseCustomData = true, Mesh = _shapes[c, k] }, MaterialOverride = mat, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.On }; _b[c].M[k] = m; AddChild(m); } }
    }
    /// <summary>Takes in what was gathered, asks for more where the eye has gone, and places every class.</summary>
    /// <param name="cam">the eye in the body's axes, from its centre</param><param name="rel">the body's centre and</param><param name="rot">turn in frame axes, as drawn</param>
    public void Sync(Body? body, D3 cam, D3 sun, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var d)) { var b = _b[d.cls]; b.Busy = false; if (d.f == null || body == null || d.f.Body != body.Id) continue; b.Body = d.f.Body; b.Origin = d.f.Origin; b.Sun = d.f.Sun; for (int k = 0; k < Sets; k++) { var a = d.f.Data[k]; var mm = b.M[k].Multimesh; mm.InstanceCount = a.Length / 20; if (a.Length > 0) mm.Buffer = a; } }
        Count = 0; double r = cam.Length, alt = body == null ? double.MaxValue : r - body.R - body.Land.Height(cam / r, 30), detail = SpaceView.Detail switch { 2 => 1, 1 => 0.8, _ => 0.6 };
        for (int c = 0; c < _b.Length; c++)
        {
            var b = _b[c]; double reach = Reach[c] * detail; bool want = body != null && alt < reach, on = want && b.Body == body!.Id;
            if (want && !b.Busy && (!on || (b.Origin - cam).Length > reach * Slack || (b.Sun - sun).Length > GroundView.SunDrift)) { b.Busy = true; int cls = c; var bd = body!; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, cam, sun, cls, reach); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue((cls, f)); }); }
            foreach (var m in b.M) { bool vis = on && m.Multimesh.InstanceCount > 0; if (m.Visible != vis) m.Visible = vis; if (vis) { m.Transform = new(new Basis(rot.Q()), (rel + rot * b.Origin).V()); Count += m.Multimesh.InstanceCount; } }
        }
    }

    /// <summary>The rocks of a class round the eye, as instance buffers, one for each shape. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam, D3 sun, int cls, double reach)
    {
        var t = body.Land; var l = new List<Boulder>(); t.Rocks(cam.Norm(), reach * (1 + Slack), cls, l); var data = new List<float>[Sets]; for (int k = 0; k < Sets; k++) data[k] = new(); var shade = new Dictionary<(long, long, long), float>(); double grid = Math.Max(1.5, Terrain.RockClasses[cls].cell * 0.25);
        foreach (var r in l)
        {
            var (a, b) = r.Axes(); var p = r.N * (t.R + r.Ground); var at = p + r.N * r.Mid - cam; var n = t.Normal(r.N, 2, 1); var key = ((long)Math.Floor(p.X / grid), (long)Math.Floor(p.Y / grid), (long)Math.Floor(p.Z / grid));
            if (!shade.TryGetValue(key, out var lit)) shade[key] = lit = GroundView.Shade(t, p + r.N * 0.05, r.N, n, sun, 1, 60);
            var col = GroundView.Paint(new() { H = r.Ground, Mare = r.Mare, Fresh = r.Fresh }, 1 - n.Dot(r.N), 0, t, r.N); if (t.Sea > r.Ground) continue; var (x, y, z) = (a * r.A, r.N * r.C, b * -r.B);   /* -b keeps the axes right-handed: a, up, -b */
            data[r.Look % Shapes + (at.Length < reach * (Fine + Slack) ? 0 : Shapes)].AddRange(new[] { (float)x.X, (float)y.X, (float)z.X, (float)at.X, (float)x.Y, (float)y.Y, (float)z.Y, (float)at.Y, (float)x.Z, (float)y.Z, (float)z.Z, (float)at.Z, col.R, col.G, col.B, 1, lit, (float)reach, (r.Look >> 2) / 63f, 0 });
        }
        return new() { Body = body.Id, Origin = cam, Sun = sun, Data = data.Select(d => d.ToArray()).ToArray() };
    }

    // ------------------------------------------------------------------ shapes
    /// <summary>Broken rock: a ball cut by random flat faces, its edges worn, filling about the unit ball that <see cref="Terrain.RockAt"/> takes it for. Pebbles get few triangles, boulders many.</summary>
    static ArrayMesh[,] MakeShapes()
    {
        var o = new ArrayMesh[Terrain.RockClasses.Length, Sets]; for (int c = 0; c < o.GetLength(0); c++) for (int k = 0; k < Sets; k++) o[c, k] = Make(new Rng(Rng.Hash(77, (ulong)(k % Shapes * 10 + c))), k < Shapes ? Math.Min(c + 1, 4) : Math.Max(Math.Min(c + 1, 4) - 2, c == 0 ? 0 : 1)); return o;
    }
    static ArrayMesh Make(Rng g, int fine)
    {
        double ph = (1 + Math.Sqrt(5)) / 2; var v = new List<D3>(); foreach (var (x, y) in new[] { (-1.0, ph), (1, ph), (-1, -ph), (1, -ph) }) { v.Add(new(x, y, 0)); v.Add(new(0, x, y)); v.Add(new(y, 0, x)); } v = v.Select(p => p.Norm()).ToList(); var f = new List<(int a, int b, int c)>();
        double edge = v.Skip(1).Min(p => (p - v[0]).Length) * 1.01; for (int i = 0; i < 12; i++) for (int j = i + 1; j < 12; j++) for (int k = j + 1; k < 12; k++) if ((v[i] - v[j]).Length < edge && (v[j] - v[k]).Length < edge && (v[i] - v[k]).Length < edge) f.Add((i, j, k));
        for (int s = 0; s < fine; s++) { var mid = new Dictionary<(int, int), int>(); int M(int a, int b) { var key = a < b ? (a, b) : (b, a); if (!mid.TryGetValue(key, out int m)) { m = v.Count; v.Add((v[a] + v[b]).Norm()); mid[key] = m; } return m; } var nf = new List<(int, int, int)>(); foreach (var (a, b, c) in f) { int x = M(a, b), y = M(b, c), z = M(c, a); nf.Add((a, x, z)); nf.Add((b, y, x)); nf.Add((c, z, y)); nf.Add((x, y, z)); } f = nf; }
        var cuts = new (D3 n, double d)[13]; for (int i = 0; i < cuts.Length; i++) cuts[i] = (new D3(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)).Norm(), i < 5 ? g.Range(0.5, 0.68) : g.Range(0.68, 0.92)); D3 w1 = new(g.Range(0, 6), g.Range(0, 6), g.Range(0, 6)), w2 = new(g.Range(0, 6), g.Range(0, 6), g.Range(0, 6));
        for (int i = 0; i < v.Count; i++) { var n = v[i]; double r = 1.12; foreach (var (cn, cd) in cuts) { double q = n.Dot(cn); if (q < 0.2) continue; double hit = cd / q, h = Math.Clamp(0.5 + (r - hit) / 0.05, 0, 1); r = r + (hit - r) * h - 0.0125 * h * (1 - h); }
            r += 0.035 * (DMath.Sin(n.X * 5 + w1.X) * DMath.Sin(n.Y * 5 + w1.Y) * DMath.Sin(n.Z * 5 + w1.Z)) + 0.018 * (DMath.Sin(n.X * 13 + w2.X) * DMath.Sin(n.Y * 12 + w2.Y) + DMath.Sin(n.Z * 14 + w2.Z) * DMath.Sin(n.X * 11 + w2.Y)); v[i] = n * (r * 1.12); }   /* a soft minimum over the cuts, so the edges are worn */
        var nrm = new D3[v.Count]; var idx = new List<int>(); foreach (var (a, b, c) in f) { var n = (v[b] - v[a]).Cross(v[c] - v[a]); bool outw = n.Dot(v[a]) > 0; if (!outw) n = -n; nrm[a] += n; nrm[b] += n; nrm[c] += n; idx.AddRange(outw ? new[] { a, c, b } : new[] { a, b, c }); }   /* Godot's front faces turn clockwise */
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = v.Select(p => p.V()).ToArray(); arr[(int)Mesh.ArrayType.Normal] = nrm.Select(p => p.Norm().V()).ToArray(); arr[(int)Mesh.ArrayType.Index] = idx.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); return m;
    }
}
