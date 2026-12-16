using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The cutting torch, as its owner sees it: in view while it is in hand, lit while it runs.</summary>
public partial class Torch : Node3D
{
    const float Small = 0.33f; Node3D _tip = null!; MeshInstance3D _flame = null!, _core = null!; OmniLight3D _light = null!; float _up, _press, _lit, _t;
    /// <summary>Whether a player is cutting right now.</summary>
    public static bool Cuts(Player p) => p.Hold > 0 && p.InHand == "torch" && (p.HoldId.StartsWith("strip") || p.HoldId.StartsWith("clamp")); public static bool Lit(Player p) => Cuts(p) || p.Hold > 0 && p.InHand == "torch" && p.HoldId == "hand:torch";
    public override void _Ready()
    {
        var m = Models.Make("hand_torch", this); _tip = Models.Part(m, "tip"); Scale = Vector3.One * Small; Visible = false; foreach (var g in m.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Layers = 1 << 10; }
        AddChild(new OmniLight3D { Position = new Vector3(-0.5f, 0.7f, 0.5f) * (0.6f / Small), LightEnergy = 0.8f, OmniRange = 2.4f, LightColor = new("e8ecf2"), LightCullMask = 1 << 10 });
        MeshInstance3D Cone(float r, float l, string c, float e, float a) { var q = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.001f, BottomRadius = r, Height = l, RadialSegments = 12 }, MaterialOverride = new StandardMaterial3D { AlbedoColor = new Color(new Color(c), a), EmissionEnabled = true, Emission = new(c), EmissionEnergyMultiplier = e, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Rotation = new(-Mathf.Pi / 2 - 0.3f, 0, 0), Position = new Vector3(0, -0.3f, -0.95f).Normalized() * (l / 2) }; _tip.AddChild(q); return q; }
        _flame = Cone(0.013f, 0.17f, "4f8dff", 3, 0.55f); _core = Cone(0.006f, 0.07f, "dff0ff", 9, 1); _light = new OmniLight3D { LightColor = new("9fc4ff"), OmniRange = 3.2f, LightEnergy = 0, Position = new(0, -0.04f, -0.16f) }; _tip.AddChild(_light);
    }
    public void Move(float dt, bool show, bool on, bool bites)
    {
        _t += dt; _up = Mathf.MoveToward(_up, show || on ? 1 : 0, dt * 3.2f); _press = Mathf.MoveToward(_press, on && bites ? 1 : 0, dt * 5); _lit = Mathf.MoveToward(_lit, on ? 1 : 0, dt * 7); Visible = _up > 0.001f; if (!Visible) return;
        float e = Mathf.SmoothStep(0, 1, _up), p = Mathf.SmoothStep(0, 1, _press); var at = new Vector3(0.25f, -0.22f, -0.5f) + new Vector3(0.1f, -0.5f, 0.25f) * (1 - e) + new Vector3(-0.1f, 0.035f, -0.16f) * p + new Vector3(Mathf.Sin(_t * 1.1f) + Mathf.Sin(_t * 2.9f) * p, Mathf.Sin(_t * 1.7f) + Mathf.Sin(_t * 3.7f) * p, 0) * 0.003f;
        Position = at * Small; Rotation = new(0.2f + 0.05f * p - 0.9f * (1 - e), 0.28f + 0.04f * p, -0.07f); float f = _lit * (0.86f + 0.14f * GD.Randf()); foreach (var q in new[] { _flame, _core }) { q.Visible = _lit > 0.02f; q.Scale = new(0.7f + 0.3f * f, Mathf.Max(0.01f, f), 0.7f + 0.3f * f); } _light.LightEnergy = f * 1.4f;
    }
}

/// <summary>One's own arms: the suit's, or a coverall's sleeves and bare hands.</summary>
public static class Arms
{
    public static void Dress(Node3D n, bool suit)
    {
        if (n.HasMeta("suit") && (bool)n.GetMeta("suit") == suit) return; n.SetMeta("suit", suit);
        foreach (var m in n.FindChildren("*", "MeshInstance3D", true, false).Append(n).OfType<MeshInstance3D>()) for (int i = 0; i < m.Mesh.GetSurfaceCount(); i++) if (Worn(m.Mesh.SurfaceGetMaterial(i), m.Name == "arms") is { } w) m.SetSurfaceOverrideMaterial(i, Models.Mat(suit ? m.Mesh.SurfaceGetMaterial(i).ResourceName : w));
    }
    static string? Worn(Material? m, bool cuffs) => m?.ResourceName switch { "suit_cloth" => "cloth_steel", "paint_signal" or "steel" when cuffs => "cloth_steel", "suit_glove" => "skin_b", _ => null };
}

/// <summary>A big thing held in both hands.</summary>
public partial class Carry : Node3D
{
    const float Small = 0.25f;
    Drop? _d; Node3D? _m; Node3D _hands = null!; public Node3D Hands => _hands; float _up, _t; int _n = -1;
    public override void _Ready() { _hands = Models.Make("carry_hands", this); Visible = false; Scale = Vector3.One * Small; Flat(_hands); AddChild(new OmniLight3D { Position = new Vector3(-0.5f, 0.9f, 0.6f) / Small, LightEnergy = 0.7f, OmniRange = 3f, LightColor = new("e8ecf2"), LightCullMask = 1 << 10 }); }
    public static void Flat(Node n) { foreach (var g in n.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Layers = 1 << 10; } }
    /// <summary>The model of something big, standing on its own origin.</summary>
    public static Node3D Model(Drop d) { if (d.Big != World.Canister) return Models.Make("big_" + d.Big); var n = Models.Make("canister"); var id = d.Items.Keys.FirstOrDefault(); Fill(n, id == "cuprite" ? 1 : id == "rareearth" ? 2 : 0, d.Items.Count > 0); return n; }
    /// <summary>Shows one kind of ore in a canister's window, or none.</summary>
    public static void Fill(Node3D canister, int kind, bool any) { for (int k = 0; k < 3; k++) Models.Part(canister, "ore" + k).Visible = any && k == kind; }
    public void Show(Player p, bool show, float dt)
    {
        _t += dt; if (p.Load != _d || (p.Load?.Items.Values.Sum() ?? -1) != _n) { _d = p.Load; _n = _d?.Items.Values.Sum() ?? -1; _m?.QueueFree(); _m = null; if (_d != null) { _m = Model(_d); AddChild(_m); Flat(_m); if (_d.Big == "thruster") _m.Rotation = new(0, Mathf.Pi, 0); _up = 0; var z = World.SizeOf(_d.Big); float k = 0.62f, w = (float)z.X / 2 * k; _m.Scale = Vector3.One * k; foreach (var (n, q) in new[] { ("right", 1), ("left", -1) }) Models.Part(_hands, n).Position = new(q * (w + 0.012f), (float)z.Y * k * 0.5f, (float)z.Z * k * 0.15f); } }
        Visible = _d != null && show; if (!Visible) return; _up = Mathf.MoveToward(_up, 1, dt * 3.5f); float e = Mathf.SmoothStep(0, 1, _up), sp = (float)p.Vel.Length; var s = World.SizeOf(_d!.Big); Position = new Vector3(0, -0.4f - (float)s.Y * 0.31f - 0.35f * (1 - e), -0.72f - (float)s.Z * 0.2f) + new Vector3(Mathf.Sin(_t * 1.3f), Mathf.Sin(_t * 1.9f) + (p.Walking ? Mathf.Sin(_t * 7) * Mathf.Min(1, sp / 2) : 0), 0) * 0.006f; Position *= Small; Rotation = new(0.12f, 0, 0); Scale = Vector3.One * Small;
    }
}

/// <summary>Anything else from a quick slot, held in the right hand.</summary>
public partial class InHand : Node3D
{
    const float Small = 0.3f; string _id = ""; Node3D? _m; Node3D _glove = null!; public Node3D Glove => _glove; float _up, _t, _eat;
    public override void _Ready() { var h = Models.Make("carry_hands", this); Models.Part(h, "left").Visible = false; _glove = Models.Part(h, "right"); Carry.Flat(h); Visible = false; Scale = Vector3.One * Small; AddChild(new OmniLight3D { Position = new Vector3(-0.5f, 0.7f, 0.5f) / Small, LightEnergy = 0.7f, OmniRange = 2.6f, LightColor = new("e8ecf2"), LightCullMask = 1 << 10 }); }
    /// <summary>How big something is in the hand.</summary>
    public static float Size(string id) => id switch { "suit" => 0.42f, "icell" => 0.34f, "recorder" => 0.3f, _ => 0.13f + 0.035f * (float)Math.Min(4, Items.Get(id).Bulk) };
    public void Show(Player p, bool show, float dt)
    {
        _t += dt; var id = show && p.InHand is not ("drill" or "torch" or "pistol") ? p.InHand : ""; if (id != _id) { _up = Mathf.MoveToward(_up, 0, dt * 9); if (_up <= 0 || _id == "") { _m?.QueueFree(); _m = null; _id = id; if (id != "") { _m = ItemArt.Model(id); AddChild(_m); Carry.Flat(_m); float z = Size(id); _m.Scale = Vector3.One * z; _m.Rotation = new(0, -0.5f, 0); _glove.Position = new(z * 0.5f, z * 0.3f, 0.02f); } } }
        else _up = Mathf.MoveToward(_up, id == "" ? 0 : 1, dt * 5); Visible = _m != null; if (!Visible) return; bool uses = p.Hold > 0 && p.HoldId.StartsWith("hand:");   /* holding F on a door is not using what is in hand */ _eat = Mathf.MoveToward(_eat, uses ? 1 : 0, dt * 4);
        float e = Mathf.SmoothStep(0, 1, _up), u = Mathf.SmoothStep(0, 1, _eat), sp = (float)p.Vel.Length; var at = new Vector3(0.27f, -0.36f, -0.62f) + new Vector3(0.04f, -0.4f, 0.1f) * (1 - e) + new Vector3(-0.15f, 0.09f, -0.06f) * u + new Vector3(Mathf.Sin(_t * 1.2f), Mathf.Sin(_t * 1.8f) + (p.Walking ? Mathf.Sin(_t * 7) * Mathf.Min(1, sp / 2) : 0) + Mathf.Sin(_t * 12) * 2 * u, 0) * 0.004f; Position = at * Small; Rotation = new(0.1f, 0.05f, 0); Scale = Vector3.One * Small;
    }
}

/// <summary>Where the torch meets metal: a white spot, and drops of it flying off.</summary>
public partial class Sparks : Node3D
{
    GpuParticles3D _p = null!; OmniLight3D _l = null!; MeshInstance3D _spot = null!; float _on;
    public static GpuParticles3D Spray(int n, float life, float v, float spread, string c, float glow, Vector3 size, bool once = false) => new() { Amount = n, Lifetime = life, Emitting = false, OneShot = once, Explosiveness = once ? 0.92f : 0, LocalCoords = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TransformAlign = GpuParticles3D.TransformAlignEnum.YToVelocity, VisibilityAabb = new(new(-6, -6, -6), new(12, 12, 12)), DrawPass1 = new BoxMesh { Size = size, Material = Mats.Glow(c, glow) }, ProcessMaterial = new ParticleProcessMaterial { Direction = Vector3.Back, Spread = spread, InitialVelocityMin = v * 0.3f, InitialVelocityMax = v, Gravity = Vector3.Zero, DampingMin = 0.2f, DampingMax = 0.9f, ScaleMin = 0.4f, ScaleMax = 1.3f } };
    public override void _Ready()
    {
        _p = Spray(150, 0.8f, 2.6f, 58, "ffb45a", 7, new(0.003f, 0.016f, 0.003f)); AddChild(_p); _l = new() { LightColor = new("ffd9a8"), OmniRange = 4.5f, LightEnergy = 0, Position = new(0, 0, 0.14f) }; AddChild(_l); _spot = new() { Mesh = new SphereMesh { Radius = 0.016f, Height = 0.032f }, MaterialOverride = Mats.Glow("fff2d8", 9), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(_spot); _spot.Visible = false;
    }
    public void Set(bool on, Vector3 at, Vector3 face, float dt) { _on = Mathf.MoveToward(_on, on ? 1 : 0, dt * 6); if (on) Transform = new(Basis.LookingAt(-face, Mathf.Abs(face.Y) > 0.9f ? Vector3.Right : Vector3.Up), at); _p.Emitting = on; _spot.Visible = on; _l.LightEnergy = _on * (1.6f + 1.8f * GD.Randf()); }
}
