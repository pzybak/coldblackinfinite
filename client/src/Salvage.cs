using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What can be taken off a wreck, from art/salvage.py.</summary>
public partial class WreckView
{
    sealed class Cuttable { public Node3D N = null!; public Node3D[] Bit = null!; public Fixture F = null!; public int Left; }
    readonly List<Cuttable> _strips = new(); readonly List<(Node3D whole, Node3D cut, Fixture f)> _clamps = new(); readonly List<(Node3D n, Fixture f)> _parts = new(), _valves = new(); Sparks _sparks = null!;
    static Transform3D Wall(Vector3 at, Vector3 face) { var z = face.Normalized(); return new(new Basis(Vector3.Up.Cross(z), Vector3.Up, z), at); }
    void Salvage()
    {
        foreach (var f in D.Fixtures)
        {
            var face = f.Face.V(); var c = f.Box.Center.V(); Node3D Put(string model, Vector3 at) { var n = Models.Make(model, this); n.Transform = Wall(at, face); return n; }
            switch (f.Kind)
            {
                case Fx.Strip: { var n = Put("strip" + f.Idx, c - face * 0.13f); int all = f.Idx == 3 ? 2 : 6, max = W.StripMax(Site.Id, f), left = W.StripLeft(Site.Id, f); var b = Enumerable.Range(0, all).Select(i => Models.Part(n, "piece" + i)).ToArray(); for (int i = 0; i < all; i++) b[i].Visible = i < left; _strips.Add(new() { N = n, Bit = b, F = f, Left = left }); break; }
                case Fx.Part: { var at = new Vector3(c.X, (float)f.Box.Min.Y, c.Z); Put("mount_" + D.Parts[f.Idx], at); _parts.Add((Put("big_" + D.Parts[f.Idx], at), f)); break; }
                case Fx.Clamp: { var n = Put("clamp", c); if (f.Idx % 4 >= 2) n.RotateObjectLocal(Vector3.Back, Mathf.Pi); _clamps.Add((Models.Part(n, "whole"), Models.Part(n, "cut"), f)); break; }
                case Fx.Isolator: { var n = Put("isolator", c); _valves.Add((Models.Part(n, "handle"), f)); var t = Art.Bake("iso" + f.Name, 420, 90, p => { p.R(0, 0, 420, 90, new("c9c3b0")); p.T(Type.Bold, f.Name.ToUpper(), 210, 66, Pen.Fit(Type.Bold, f.Name.ToUpper(), 390, 62), new("1c1a17"), 0); }); Art.Put(n, t, new(0, -0.235f, -0.1f), 0, 0.3f, 0.064f, 0.12f); break; }
            }
        }
        _sparks = new(); AddChild(_sparks);
    }
    void Cutting(World w, float dt, Player p)
    {
        foreach (var s in _strips)
        {
            int left = w.StripLeft(Site.Id, s.F); if (left == s.Left) continue; for (int i = 0; i < s.Bit.Length; i++) if (i > left || left > s.Left) s.Bit[i].Visible = i < left;
            if (left < s.Left && left < s.Bit.Length) { var l = s.Bit[left]; var to = p.Frame == Site.Id ? s.N.Transform.AffineInverse() * p.Eye.V() : new Vector3(0, 0, 1); var at = l.Position; var t = CreateTween().SetParallel(); t.TweenProperty(l, "position", at.Lerp(to, 0.7f), 0.7).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.In); t.TweenProperty(l, "scale", Vector3.One * 0.12f, 0.7).SetEase(Tween.EaseType.In); t.TweenProperty(l, "rotation", new Vector3(1.1f, 0.6f, 0.4f), 0.7); t.Chain().TweenCallback(Callable.From(() => { l.Visible = false; l.Position = at; l.Scale = Vector3.One; l.Rotation = Vector3.Zero; })); } s.Left = left;
        }
        foreach (var (a, b, f) in _clamps) { bool cut = w.ClampCut(Site.Id, f.Idx / 4, f.Idx % 4); a.Visible = !cut; b.Visible = cut; } foreach (var (n, f) in _parts) n.Visible = !w.PartGone(Site.Id, f.Idx); foreach (var (n, f) in _valves) n.Rotation = new(0, 0, Mathf.MoveToward(n.Rotation.Z, w.IsolatorShut(Site.Id, f.Idx) ? -Mathf.Pi / 2 : 0, dt * 4));
        bool on = Torch.Cuts(p) && p.Frame == Site.Id; Vector3 hit = default, face = Vector3.Back; if (on) { var f = D.Fix(p.HoldId); var o = p.Eye; var d = p.View * D3.Forward; var t = f.Box.Ray(o, d); on = t < 4; hit = (o + d * t).V(); face = f.Face.V(); } _sparks.Set(on, hit, face, dt);
    }
    /// <summary>A machine that was still live lets go.</summary>
    public void Burst(int part, string item)
    {
        var f = D.Fix("part" + part); var (c, g, n) = item switch { "capacitor" => ("bfe0ff", 12f, 160), "pump" => ("dff4ff", 1.2f, 260), _ => ("ff9a3c", 9f, 220) }; var q = Sparks.Spray(n, item == "pump" ? 2.6f : 1.3f, 5, 75, c, g, item == "pump" ? new(0.03f, 0.03f, 0.03f) : new(0.01f, 0.07f, 0.01f), true); AddChild(q); q.Transform = Wall(f.Box.Center.V() + f.Face.V() * 0.35f, f.Face.V()); q.Emitting = true;
        var l = new OmniLight3D { LightColor = new(c), LightEnergy = 14, OmniRange = 9, Position = q.Position }; AddChild(l); var t = CreateTween(); t.TweenProperty(l, "light_energy", 0, 0.5); t.TweenInterval(3); t.TweenCallback(Callable.From(() => { l.QueueFree(); q.QueueFree(); }));
    }
}

/// <summary>Extractors standing on a cluster's seams.</summary>
public partial class FieldView
{
    sealed class Machine { public Node3D N = null!, Bit = null!, Cell = null!; public Node3D[] Can = null!; public MeshInstance3D Lamp = null!; public OmniLight3D Glow = null!; public GpuParticles3D Dust = null!; public Label3D[] Line = null!; public MeshInstance3D[] Bar = null!; public float Spin; public RigState Was = (RigState)(-1); public int[] Had = { -1, -1, -1, -1 }; public double Next; }
    readonly Dictionary<int, Machine> _rigs = new();
    /// <summary>How loud the nearest running one is, through the soles of the suit.</summary>
    public float Hum;
    static readonly string[] Lamps = { "58e08a", "6b6f70", "ff4a2c", "ffb347", "ffb347", "6fc7d8" };
    Machine Build(Rig r)
    {
        var f = D.Fix(r.Seam); var (at, x, y, z) = World.Stand(f); var n = Models.Make("extractor", this); n.Transform = new(new Basis(x.V(), y.V(), z.V()), at.V()); var m = new Machine { N = n, Bit = Models.Part(n, "bit"), Cell = Models.Part(n, "cell"), Can = new Node3D[4], Line = new Label3D[3], Bar = new MeshInstance3D[2] }; var l = Models.Part(n, "lamp"); m.Lamp = l as MeshInstance3D ?? l.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>().First();
        for (int i = 0; i < 4; i++) { var c = Models.Make("canister", n); c.Position = new(-0.6f + i * 0.4f, 0.365f, 0.62f); c.Scale = new(0.94f, 0.94f, 0.94f); m.Can[i] = c; } m.Glow = new() { Position = new(-0.2f, 1.95f, 0.1f), OmniRange = 3.4f, LightEnergy = 0.7f }; n.AddChild(m.Glow);
        for (int i = 0; i < 3; i++) { m.Line[i] = new() { Font = i == 0 ? Type.Bold : Type.Text, FontSize = i == 0 ? 60 : 42, PixelSize = 0.0009f, Position = new(-0.21f, 1.395f - i * 0.055f, 0.3085f), HorizontalAlignment = HorizontalAlignment.Left, Shaded = false, DoubleSided = false, OutlineSize = 0, Modulate = new("9fe8c0"), VisibilityRangeEnd = 14 }; n.AddChild(m.Line[i]); }
        for (int i = 0; i < 2; i++) { MeshInstance3D Q(string c, float w, float zz) { var q = new MeshInstance3D { Mesh = new QuadMesh { Size = new(1, 0.016f) }, Scale = new(w, 1, 1), Position = new(-0.21f + w / 2, 1.232f - i * 0.034f, zz), MaterialOverride = new StandardMaterial3D { AlbedoColor = new(c), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded } }; n.AddChild(q); return q; } Q("16241e", 0.42f, 0.308f); m.Bar[i] = Q(i == 0 ? "9fe8c0" : "ffb347", 0.42f, 0.3085f); }
        m.Dust = Puff(40, 2.4f, 0.8f, 70, new QuadMesh { Size = new(0.4f, 0.4f), Material = ((QuadMesh)_dust.DrawPass1).Material }, 0.5f, 1.8f); m.Dust.Transform = new(n.Transform.Basis, at.V() - z.V() * 0.36f); return m;
    }
    void Machines(World w, float dt, Player p)
    {
        Hum = 0; var here = w.RigsAt(Site.Id); RigsGone(here); foreach (var id in _rigs.Keys.ToList()) if (here.All(r => r.Id != id)) { _rigs[id].N.QueueFree(); _rigs[id].Dust.QueueFree(); _rigs.Remove(id); }
        foreach (var r in here)
        {
            if (!_rigs.TryGetValue(r.Id, out var m)) _rigs[r.Id] = m = Build(r); var n = w.Read(r); bool run = n.State == RigState.Running; m.Spin = Mathf.MoveToward(m.Spin, run ? 1 : 0, dt); m.Bit.RotateY(-m.Spin * dt * 9); m.Dust.Emitting = run; if (Ground) RigHum(r.Id, m.N, m.Spin, dt); float far = p.Frame == Site.Id ? (p.Pos.V() - m.N.Position).Length() : 99; if (far < 5) Hum = Mathf.Max(Hum, m.Spin * 0.07f * (1 - far / 5));
            if (n.State != m.Was) { m.Was = n.State; var c = Lamps[(int)n.State]; m.Lamp.MaterialOverride = Mats.Glow(c, n.State == RigState.Off ? 0.2f : 3); m.Glow.LightColor = new(c); m.Glow.Visible = n.State != RigState.Off; } m.Cell.Visible = n.Power > 0;
            for (int i = 0; i < 4; i++) { int c = w.InCan(r, i, n); if (c != m.Had[i]) { Carry.Fill(m.Can[i], r.Kind, c > 0); m.Had[i] = c; } }
            if (w.Now < m.Next && run) continue; m.Next = w.Now + 0.5; var o = Items.Get(r.Kind switch { 1 => "cuprite", 2 => "rareearth", _ => "ferrite" }).Name; m.Line[0].Text = n.State switch { RigState.Running => "RUNNING", RigState.Off => "OFF", RigState.NoPower => "NO POWER", RigState.Full => "RACK FULL", RigState.WorkedOut => "WORKED OUT", _ => "WAITING" }; m.Line[0].Modulate = new(n.State == RigState.Off ? "9fb0a8" : Lamps[(int)n.State]); m.Line[1].Text = $"{o}  {n.Left} below"; m.Line[2].Text = $"Rack {n.Ore}/{World.Rack}    Cell {n.Power / 3600:0.0} h";
            void Set(int i, double v) { float f = 0.42f * (float)Math.Clamp(v, 0.004, 1); m.Bar[i].Scale = new(f, 1, 1); m.Bar[i].Position = m.Bar[i].Position with { X = -0.21f + f / 2 }; } Set(0, (n.Ore + n.Part) / World.Rack); Set(1, n.Power / World.CellLife);
        }
    }
}
