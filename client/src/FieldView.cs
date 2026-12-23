using System.Threading.Tasks; using ColdBlack.Sim; using Godot;
namespace ColdBlack.Client;

/// <summary>A cluster of rocks. The meshes are sampled from the same outline the collision uses (sim/Rocks.cs), finer near the ore. Seams lose one lump for every piece drilled.</summary>
public partial class FieldView : SiteView
{
    /// <summary>An outcrop on a body's ground: no stones drifting round it, and what the drill throws up falls.</summary>
    public bool Ground;
    sealed class Seam { public Node3D N = null!; public Node3D[] Lump = null!; public int Max, Left; public Fixture F = null!; }
    readonly Dictionary<string, Seam> _ore = new(); readonly List<(Node3D n, Vector3 axis, float v)> _turn = new(); StructureDef D = null!; GpuParticles3D _chips = null!, _dust = null!; OmniLight3D _spark = null!; float _on; readonly StandardMaterial3D[] _bits = new StandardMaterial3D[3]; int _kind = -1;
    static readonly (string a, string b)[] Tones = { ("6a625a", "57534f"), ("5b5c5e", "6c675f"), ("73604f", "54493f"), ("4b4a4a", "5f6164"), ("6a675a", "4d4b43") };
    public override void _Ready()
    {
        D = W.DefOf(Site); var rk = D.Rocks;  var data = new (Vector3[] v, Vector3[] n, Color[] c, int[] i)[rk.Count]; Parallel.For(0, rk.Count, i => data[i] = Shape(rk[i]));
        var stones = Models.Make("stones"); var stone = Enumerable.Range(0, 4).Select(i => Models.Part(stones, $"stone{i}")).Select(n => n as MeshInstance3D ?? n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First()).Select(m => m.Mesh).ToArray(); stones.QueueFree();
        for (int i = 0; i < rk.Count; i++)
        {
            var r = rk[i]; var d = data[i]; var a = new Godot.Collections.Array(); a.Resize((int)Mesh.ArrayType.Max); a[(int)Mesh.ArrayType.Vertex] = d.v; a[(int)Mesh.ArrayType.Normal] = d.n; a[(int)Mesh.ArrayType.Color] = d.c; a[(int)Mesh.ArrayType.Index] = d.i; var am = new ArrayMesh(); am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a);
            var mat = new ShaderMaterial { Shader = Mats.Sh("asteroid") }; foreach (var t in new[] { "rock", "slab" }) foreach (var k in new[] { "col", "nrm", "orm" }) mat.SetShaderParameter($"{t}_{k}", GD.Load<Texture2D>($"res://textures/{t}_{k}.jpg")); var (ta, tb) = Tones[(r.Seed / 7 + i) % Tones.Length]; Color c1 = new(ta), c2 = new(tb); if (Ground && W.PlaceOf(Site.Id) is { } pl) { var land = W.Sys.Bodies[pl.Body].Land; var g = GroundView.Paint(land.At(pl.N, 0), 0.4, -0.5, land, pl.N); c1 = g * 1.05f; c2 = g * 0.85f; c1.A = c2.A = 1; mat.SetShaderParameter(Sn.Of("reach"), 2.6f); }   /* the bedrock under the soil: the soil's colour, darker and unweathered */ mat.SetShaderParameter(Sn.Of("tone"), c1); mat.SetShaderParameter(Sn.Of("tone2"), c2); mat.SetShaderParameter(Sn.Of("shift"), r.Seed % 977 * 0.37f);
            var here = D.Fixtures.Where(f => f.Room == i).ToList(); var sm = new Vector4[8]; for (int k = 0; k < Math.Min(8, here.Count); k++) { var q = (here[k].Box.Center - r.Pos).V(); sm[k] = new(q.X, q.Y, q.Z, here[k].Idx); } mat.SetShaderParameter(Sn.Of("seams"), sm); mat.SetShaderParameter(Sn.Of("count"), Math.Min(8, here.Count));
            AddChild(new MeshInstance3D { Mesh = am, Position = r.Pos.V(), MaterialOverride = mat }); Litter(r, stone);
        }
        foreach (var f in D.Fixtures)
        {
            var up = f.Face.V(); var rg = new Rng(Rng.Hash((ulong)f.Idx, f.Id)); var x = up.Cross(Mathf.Abs(up.Y) < 0.9f ? Vector3.Up : Vector3.Right).Normalized().Rotated(up, (float)rg.Range(0, 6)); var n = Models.Make($"ore{f.Idx}", this); n.Transform = new(new Basis(x, up, x.Cross(up)).Scaled(Vector3.One * (float)rg.Range(1.0, 1.16)), (f.Box.Center - f.Face * 0.22).V());
            var s = new Seam { N = n, F = f, Max = World.OreMax(f), Lump = Enumerable.Range(0, 12).Select(i => Models.Part(n, $"lump{i}")).ToArray(), Left = Left(W, f) }; foreach (var g in n.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.VisibilityRangeEnd = 220; } for (int i = 0; i < 12; i++) s.Lump[i].Visible = i < s.Left; _ore[f.Id] = s;
        }
        for (int i = 0; i < 3; i++) _bits[i] = new() { AlbedoColor = new(new[] { "5a3a2a", "7a3424", "a58cc4" }[i]), Roughness = 0.6f, Metallic = i == 2 ? 0 : 0.5f };
        _chips = Puff(90, 1.1f, 3.4f, 34, new BoxMesh { Size = new(0.024f, 0.014f, 0.034f), Material = _bits[0] }, 0.35f, 1.5f);
        var fade = new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.95f, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } };
        _dust = Puff(26, 1.8f, 0.9f, 60, new QuadMesh { Size = new(0.5f, 0.5f), Material = new StandardMaterial3D { AlbedoColor = new("8a7c6e", 0.16f), AlbedoTexture = fade, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, ProximityFadeEnabled = true, ProximityFadeDistance = 0.3f, Roughness = 1, VertexColorUseAsAlbedo = true } }, 0.6f, 2.2f);
        _spark = new OmniLight3D { LightColor = new("ffd9a0"), LightEnergy = 0, OmniRange = 2.2f }; AddChild(_spark); FindLights.Pod(this, Site);
    }
    int Left(World w, Fixture f) => World.OreMax(f) - w.Mined.GetValueOrDefault(Site.Id + f.Id);
    /// <summary>Nothing out here has weight, so chips and dust just keep going.</summary>
    GpuParticles3D Puff(int n, float life, float v, float spread, Mesh mesh, float lo, float hi)
    {
        var ramp = new GradientTexture1D { Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.7f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 0.5f, 1f } } }; var p = new GpuParticles3D { Amount = n, Lifetime = life, Emitting = false, LocalCoords = false, DrawPass1 = mesh, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new(-5, -5, -5), new(10, 10, 10)), ProcessMaterial = new ParticleProcessMaterial { Direction = Vector3.Up, Spread = spread, InitialVelocityMin = v * 0.25f, InitialVelocityMax = v, Gravity = Ground ? new Vector3(0, -(float)W.Sys.Bodies[W.PlaceOf(Site.Id)!.Body].SurfaceG, 0) : Vector3.Zero, DampingMin = 0.1f, DampingMax = 0.5f, ScaleMin = lo, ScaleMax = hi, AngularVelocityMin = -400, AngularVelocityMax = 400, AngleMin = 0, AngleMax = 360, EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.05f, ColorRamp = ramp } }; AddChild(p); return p;
    }
    /// <summary>Stones lying on a rock and drifting round it.</summary>
    void Litter(Rock r, Mesh[] stone)
    {
        var g = new Rng(Rng.Hash((ulong)r.Seed, "litter")); D3 Dir() { while (true) { var v = new D3(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)); if (v.Length is > 0.1 and < 1) return v.Norm(); } }
        for (int k = 0; k < 4; k++)
        {
            int n = (int)(r.R * r.R * 0.09); var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = stone[k], InstanceCount = n };
            for (int i = 0; i < n; i++) { D3 d = Dir(); for (int q = 0; q < 5; q++) { r.Surface(d, out var low); if (low > 0.45) break; d = Dir(); } float z = 0.08f + 0.34f * Mathf.Pow((float)g.Unit(), 3); var b = new Basis(new Quaternion(Dir().V(), (float)g.Range(0, 6))).Scaled(new(z, z, z)); mm.SetInstanceTransform(i, new(b, (d * (r.Surface(d) - z * 0.06)).V())); }
            AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Models.Mat("rock_broken"), Position = r.Pos.V(), VisibilityRangeEnd = 160 + (float)r.R });
        }
        if (Ground) return; var drift = new Node3D { Position = r.Pos.V() }; AddChild(drift); _turn.Add((drift, Dir().V(), (float)g.Range(-0.004, 0.004)));
        for (int k = 0; k < 2; k++) { int n = 34; var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = stone[k], InstanceCount = n }; for (int i = 0; i < n; i++) { float z = 0.05f + 0.2f * Mathf.Pow((float)g.Unit(), 2); mm.SetInstanceTransform(i, new(new Basis(new Quaternion(Dir().V(), (float)g.Range(0, 6))).Scaled(new(z, z, z)), (Dir() * (r.R + 3 + 34 * g.Unit() * g.Unit())).V())); } drift.AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = Models.Mat("rock_broken"), VisibilityRangeEnd = 190 }); }
    }
    /// <summary>The rock as patches of 8 x 8 squares, split until they are fine enough: about a metre, down to 14 cm round a seam. Skirts hide the joints between sizes.</summary>
    static (Vector3[], Vector3[], Color[], int[]) Shape(Rock r)
    {
        const int N = 8; var vs = new List<Vector3>(); var ns = new List<Vector3>(); var cs = new List<Color>(); var ix = new List<int>(); var pt = new Vector3[N + 3, N + 3]; var lo = new float[N + 3, N + 3]; D3[] fx = { new(1, 0, 0), new(-1, 0, 0), new(0, 1, 0), new(0, -1, 0), new(0, 0, 1), new(0, 0, -1) };
        void Cell(D3 f, D3 a, D3 b, double u, double v, double s)
        {
            D3 At(double x, double y) => (f + a * DMath.Tan(x * Math.PI / 4) + b * DMath.Tan(y * Math.PI / 4)).Norm(); var mid = At(u + s / 2, v + s / 2); double near = 99; foreach (var m in r.Seams) near = Math.Min(near, (mid - m).Length * r.R - s * r.R * 0.6);
            double size = s * Math.PI / 4 * r.R / N, want = Math.Min(0.95, 0.14 + Math.Max(0, near - 1.9) * 0.13); if (size > want && s > 0.005) { double h = s / 2; Cell(f, a, b, u, v, h); Cell(f, a, b, u + h, v, h); Cell(f, a, b, u, v + h, h); Cell(f, a, b, u + h, v + h, h); return; }
            for (int i = 0; i < N + 3; i++) for (int j = 0; j < N + 3; j++) { var d = At(u + s * (i - 1) / N, v + s * (j - 1) / N); pt[i, j] = (d * r.Surface(d, out var l)).V(); lo[i, j] = (float)l; }
            int o = vs.Count; for (int i = 1; i <= N + 1; i++) for (int j = 1; j <= N + 1; j++) { vs.Add(pt[i, j]); ns.Add((pt[i + 1, j] - pt[i - 1, j]).Cross(pt[i, j + 1] - pt[i, j - 1]).Normalized()); cs.Add(new(lo[i, j], 0, 0)); }
            int K(int i, int j) => o + i * (N + 1) + j; void Q(int p, int q, int t, int w) { ix.Add(p); ix.Add(t); ix.Add(q); ix.Add(p); ix.Add(w); ix.Add(t); }
            for (int i = 0; i < N; i++) for (int j = 0; j < N; j++) Q(K(i, j), K(i + 1, j), K(i + 1, j + 1), K(i, j + 1));
            float deep = (float)size * 0.6f; void Skirt(Func<int, int> e) { int q = vs.Count; for (int i = 0; i <= N; i++) { int k = e(i); vs.Add(vs[k] * (1 - deep / vs[k].Length())); ns.Add(ns[k]); cs.Add(cs[k]); } for (int i = 0; i < N; i++) Q(e(i), q + i, q + i + 1, e(i + 1)); }
            Skirt(i => K(i, 0)); Skirt(i => K(N - i, N)); Skirt(i => K(0, N - i)); Skirt(i => K(N, i));
        }
        foreach (var f in fx) { var a = f.Perp(); var b = f.Cross(a); foreach (var (u, v) in new[] { (-1.0, -1.0), (0, -1), (-1, 0), (0, 0) }) Cell(f, a, b, u, v, 1); }
        return (vs.ToArray(), ns.ToArray(), cs.ToArray(), ix.ToArray());
    }
    public override void Sync(World w, float dt, Player p)
    {
        foreach (var (n, a, v) in _turn) n.Rotate(a, v * dt); Machines(w, dt, p);
        foreach (var (id, s) in _ore)
        {
            int left = Left(w, s.F); if (left == s.Left) continue; if (left > s.Left || s.Left - left > 1) for (int i = 0; i < 12; i++) s.Lump[i].Visible = i < left;
            else { var l = s.Lump[left]; var t = CreateTween().SetParallel(); var to = s.N.Transform.AffineInverse() * (p.Frame == Site.Id ? p.Eye.V() : s.N.Position); t.TweenProperty(l, "position", l.Position.Lerp(to, 0.75f), 0.5).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In); t.TweenProperty(l, "scale", Vector3.One * 0.15f, 0.5).SetEase(Tween.EaseType.In); t.TweenProperty(l, "rotation", new Vector3(2, 1, 1.4f), 0.5); t.Chain().TweenCallback(Callable.From(() => l.Visible = false)); }
            s.Left = left;
        }
        bool on = p.Hold > 0 && p.Load == null && p.HoldId.StartsWith("ore") && p.Frame == Site.Id && _ore.ContainsKey(p.HoldId); _on = Mathf.MoveToward(_on, on ? 1 : 0, dt * 4);
        if (on) { var s = _ore[p.HoldId]; var o = p.Eye; var d = p.View * D3.Forward; double c = d.Dot(s.F.Face), q = Math.Abs(c) < 0.1 ? 1.5 : (s.F.Box.Center - o).Dot(s.F.Face) / c; var at = (o + d * Math.Clamp(q, 0.6, Player.Reach)).V(); var b = Basis.LookingAt(-s.F.Face.V(), s.F.Face.Perp().V()) * new Basis(Vector3.Right, -Mathf.Pi / 2); foreach (var x in new Node3D[] { _chips, _dust }) x.Transform = new(b, at); _spark.Position = at + s.F.Face.V() * 0.15f; if (_kind != s.F.Idx) { _kind = s.F.Idx; ((BoxMesh)_chips.DrawPass1).Material = _bits[_kind]; } }
        _chips.Emitting = on; _dust.Emitting = on; _spark.LightEnergy = _on * (0.25f + 0.5f * GD.Randf());
    }
}
