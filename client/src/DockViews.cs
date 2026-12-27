using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>How a station dresses its bays: which models, what light, and what it hangs on the walls.</summary>
public record DockStyle(string Model, string Light, string Tint, float Power = 1, string Shutter = "dock_shutter", string Lift = "dock_lift", Action<BayView>? Signs = null);

/// <summary>One bay with its shaft, doors, lift and pad, in the bay's own axes. Draws its inside only when somebody could see it.</summary>
public partial class BayView : Node3D
{
    const float Drop = (float)StructureDef.ShaftDrop, Pi = Mathf.Pi; public BerthDef B = null!; public int I; /// <summary>Set while something lets the bay be seen from outside besides its roof: a gate open in its wall.</summary>
    public bool Peek; public StationView At = null!; public DockStyle Style = null!; public Node3D In = null!, Pad = null!, Flat = null!; public string No => $"{I + 1:00}";
    Node3D _shL = null!, _shR = null!, _lift = null!, _blind = null!; OmniLight3D _warn = null!; readonly List<SpotLight3D> _flood = new(); readonly List<MeshInstance3D> _run = new(); readonly List<Light3D> _keys = new(); ReflectionProbe _probe = null!; int _settle; float _open, _t; Node3D? _hull; string _who = "";
    public override void _Ready()
    {
        Position = B.At.V(); Rotation = new(0, B.Turn * Pi / 2, 0); AddChild(In = new()); AddChild(Pad = new()); In.AddChild(Flat = new Node3D { Transform = Transform.AffineInverse() });
        Models.Make(Style.Model, In); Models.Make($"stores{I % 3}", In); In.AddChild(_shL = new()); In.AddChild(_shR = new()); Models.Make(Style.Shutter, _shR); var l = Models.Make(Style.Shutter, _shL); l.Rotation = new(0, Pi, 0); l.Position = new(0, 0, 2);
        AddChild(_lift = new()); Models.Make(Style.Lift, _lift); var n = Art.Put(_lift, Numeral(No), Vector3.Zero, 0, 5.4f, 3.6f, 0.35f); n.Transform = new Transform3D(new Basis(Vector3.Right, -Pi / 2), new(0, 15.012f, 9.2f));
        _warn = new OmniLight3D { LightColor = new("ff8a1e"), OmniRange = 20, Position = new(0, 9, 1), LightEnergy = 0 }; In.AddChild(_warn);
        foreach (var (x, z) in new[] { (-10.5f, -8f), (-10.5f, 8f), (13.4f, -8f), (13.4f, 8f) }) { var s = new SpotLight3D { LightColor = new(Style.Light), LightEnergy = 13 * Style.Power, SpotRange = 22, SpotAngle = 66, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.7f, LightSize = 0.3f, LightSpecular = 0, ShadowBias = 0.04f, LightVolumetricFogEnergy = 0.8f }; In.AddChild(s); s.Transform = new Transform3D(Basis.LookingAt(new Vector3(x * 0.55f, 0, z * 0.9f) - new Vector3(x, 10.4f, z), Vector3.Up), new(x, 10.4f, z)); if (x > 0) _keys.Add(s); }
        void Omni(float x, float y, float z, string c, float e, float r) => In.AddChild(new OmniLight3D { Position = new(x, y, z), LightColor = new(c), LightEnergy = e * 1.8f, OmniRange = r, OmniAttenuation = 1.1f, LightSpecular = 0, LightVolumetricFogEnergy = 0.5f }); Omni(12.5f, 7.5f, 0, Style.Light, 1.6f * Style.Power, 13); Omni(-9, 7.5f, 0, Style.Light, 1.3f * Style.Power, 13); Omni(-10.4f, 2.1f, -0.4f, "9fd0ff", 0.5f, 3);
        _probe = new ReflectionProbe { Position = new(2.75f, 5.5f, 0), Size = new(30, 11.3f, 32.5f),   /* to x 17.75, over the sill of the door to the hall (x 16.4) */ OriginOffset = new(0, -2, 0.4f), Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new(Style.Tint), AmbientColorEnergy = 0.36f, MaxDistance = 60 }; In.AddChild(_probe);
        // what fills the windows and the door of a bay too far away to be worth drawing
        _blind = new(); AddChild(_blind); var dim = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(Style.Light) * 0.16f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; _blind.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(17, 3.4f) }, Position = new(15.7f, 1.7f, 0), Rotation = new(0, Pi / 2, 0), MaterialOverride = dim, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // the pad: running lights, floodlights, its number on the wall it faces
        for (int i = 0; i < 24; i++) { float a = Mathf.Tau * i / 24; var m = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.35f, 0.3f, 0.35f) }, Position = new(Mathf.Cos(a) * 12.4f, 15.15f, 1 + Mathf.Sin(a) * 15.4f), MaterialOverride = Mats.Glow("ffb347", 8) }; Pad.AddChild(m); _run.Add(m); }
        foreach (var (x, z) in new[] { (-12.4f, -14.4f), (12.4f, 16.4f) }) { var sp = new SpotLight3D { SpotRange = 40, SpotAngle = 52, LightEnergy = 16, LightColor = new("ffe8cc"), LightSpecular = 0 }; Pad.AddChild(sp); _flood.Add(sp); sp.Transform = new Transform3D(Basis.LookingAt(new Vector3(0, 15, 1) - new Vector3(x, 19.2f, z), Vector3.Up), new(x, 19.2f, z)); }
        Style.Signs?.Invoke(this); PressureDoor(); Shaft();
    }
    Node3D _shaft = null!;
    /// <summary>The walls of the lift shaft between the pad and the bay's ceiling, with a lamp in every panel, so nobody going down sees through the station; the ceiling's edge under the shutters' slot. The Exchange's and the smelter's outer hulls carry walls of their own there: these then stand behind them.</summary>
    void Shaft()
    {
        AddChild(_shaft = new()); var k = new Kit(); float o = Style.Model is "exch_bay" or "smelt_bay" ? 0.34f : 0.02f; const float X0 = -9, X1 = 9, Z0 = -13, Z1 = 15, Y0 = 11.45f, Y1 = 14.92f, T = 0.2f; var wall = Models.Mat("paint_grey"); var rib = Models.Mat("paint_dark"); var lamp = Mats.Glow(Style.Light, 1.6f);
        foreach (var (x, q) in new[] { (X0 - o, -1f), (X1 + o, 1f) }) { void W(float d0, float d1, float y0, float y1, float a, float b, Material m) => k.B(Mathf.Min(x + q * d0, x + q * d1), Mathf.Max(x + q * d0, x + q * d1), y0, y1, a, b, m); Side(W, Z0 - o, Z1 + o); }
        foreach (var (z, q) in new[] { (Z0 - o, -1f), (Z1 + o, 1f) }) { void W(float d0, float d1, float y0, float y1, float a, float b, Material m) => k.B(a, b, y0, y1, Mathf.Min(z + q * d0, z + q * d1), Mathf.Max(z + q * d0, z + q * d1), m); Side(W, X0 - o, X1 + o); }
        void Side(Action<float, float, float, float, float, float, Material> w, float a, float b)
        {
            w(0.03f, T, Y0, Y1, a - T, b + T, wall); w(0.02f, T, 10.98f, 11.15f, a - T, b + T, rib);   /* the wall; the lip under the slot the shutters slide in */
            int n = Mathf.RoundToInt((b - a) / 3); float e = (b - a) / n; for (int i = 0; i <= n; i++) w(0, 0.05f, Y0, Y1, Mathf.Max(a, a + i * e - 0.06f), Mathf.Min(b, a + i * e + 0.06f), rib); w(0.012f, 0.05f, 12.9f, 13.02f, a, b, rib);
            for (int i = 0; i < n; i += 2) w(0.022f, 0.04f, 13.5f, 13.6f, a + i * e + 0.7f, a + (i + 1) * e - 0.7f, lamp);
        }
        k.Build(_shaft);
    }
    // the bay door: shut whenever the bay is not at pressure, with a lamp each side saying why
    Node3D _dL = null!, _dR = null!; MeshInstance3D[] _lamps = null!; CpuParticles3D _fog = null!; float _door = 1, _air = 1; int _di = -1; bool _red;
    void PressureDoor()
    {
        AddChild(_dL = new()); AddChild(_dR = new()); const float X = 16.2f, W = 2.04f, H = 3.24f, T = 0.26f;
        foreach (var (n, q) in new[] { (_dL, -1f), (_dR, 1f) })
        {
            var k = new Kit(); float e = q * W / 2;   // each leaf in the doorway's axes, its meeting edge at z 0
            k.B(X - T / 2, X + T / 2, 0, H, Mathf.Min(0, q * W), Mathf.Max(0, q * W), Models.Mat("paint_grey"));
            foreach (var f in new[] { -1f, 1f }) { float x = X + f * (T / 2 + 0.006f); k.B(x - 0.006f, x + 0.006f, 0.08f, 0.5f, Mathf.Min(0, q * W) + 0.05f, Mathf.Max(0, q * W) - 0.05f, Models.Mat("hazard")); k.B(x - 0.008f, x + 0.008f, 1.35f, 1.95f, Mathf.Min(e, q * 0.12f) + q * 0.0f, Mathf.Max(e, q * 0.12f), Models.Mat("paint_dark")); }   // kick plate stripes, a dark push band
            k.B(X - T / 2 - 0.02f, X + T / 2 + 0.02f, 0, H, q * 0.05f - 0.03f, q * 0.05f + 0.03f, Models.Mat("rubber"));   // the seal where they meet
            k.Build(n);
        }
        _lamps = new MeshInstance3D[2]; for (int i = 0; i < 2; i++) { float f = i == 0 ? -1 : 1; _lamps[i] = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.09f, BottomRadius = 0.11f, Height = 0.16f }, Position = new(16.2f + f * 0.32f, i == 0 ? Style.Model == "exch_bay" ? 4.6f : 4.3f : 3.55f, 0), Rotation = new(0, 0, f * Pi / 2), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(_lamps[i]);
            var at = _lamps[i].Position; void Part(Mesh m, float x, Vector3 r) => AddChild(new MeshInstance3D { Mesh = m, Position = new(16.2f + f * x, at.Y, 0), Rotation = r, MaterialOverride = Models.Mat("rubber"), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });   /* its housing: a plate on the wall and a collar round the lens, or it is a dot of light stuck to nothing */
            Part(new BoxMesh { Size = new(0.14f, 0.36f, 0.62f) }, 0.19f, Vector3.Zero); Part(new TorusMesh { InnerRadius = 0.11f, OuterRadius = 0.17f, Rings = 24, RingSegments = 10 }, 0.27f, new(0, 0, Pi / 2)); }
        /* the bay side's lamp is over the way sign that hangs above the door: lower, it stuck through the sign as a green dot */
        _fog = new CpuParticles3D { Emitting = false, Amount = 220, Lifetime = 4f, Position = new(2, 10.4f, 1), EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new(8, 0.2f, 11), Direction = Vector3.Down, Spread = 50, InitialVelocityMin = 1.2f, InitialVelocityMax = 3.5f, Gravity = new(0, -0.4f, 0), DampingMin = 0.6f, DampingMax = 1.2f, ScaleAmountMin = 5, ScaleAmountMax = 10,
            Mesh = new QuadMesh { Size = new(1, 1), Material = new StandardMaterial3D { BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.PerPixel, AlbedoColor = new(0.86f, 0.89f, 0.9f, 0.1f), VertexColorUseAsAlbedo = true, Roughness = 1, ProximityFadeEnabled = true, ProximityFadeDistance = 0.6f, AlbedoTexture = new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.95f, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } } } }, ColorRamp = new Gradient { Colors = new[] { new Color(1, 1, 1, 0), new Color(1, 1, 1, 1), new Color(1, 1, 1, 0) }, Offsets = new[] { 0, 0.2f, 1f } } };
        In.AddChild(_fog);
        if (!At.D_.Tubes) return;
        // a docking tube: ribbed bellows on a frame, run out from the door to the ship's airlock
        In.AddChild(_tube = new Node3D { Position = new(16, 0, 0) }); var tk = new Kit(); float L = (float)(StructureDef.TubeIn.Max.X - StructureDef.TubeIn.Min.X), z = 1.56f, top = 3.56f;
        tk.B(-L, 0, top - 0.04f, top + 0.04f, -z, z, Models.Mat("vinyl")); foreach (var q in new[] { -1f, 1f }) tk.B(-L, 0, 0, top, q * z - 0.04f, q * z + 0.04f, Models.Mat("vinyl"));   // the skin, a coated fabric
        for (float x = -0.25f; x > -L; x -= 0.55f) { foreach (var q in new[] { -1f, 1f }) tk.B(x - 0.05f, x + 0.05f, 0, top + 0.08f, q * (z + 0.06f) - 0.04f, q * (z + 0.06f) + 0.04f, Models.Mat("paint_grey")); tk.B(x - 0.05f, x + 0.05f, top + 0.06f, top + 0.14f, -z - 0.1f, z + 0.1f, Models.Mat("paint_grey")); foreach (var q in new[] { -1f, 1f }) tk.B(x - 0.03f, x + 0.03f, 0.05f, top - 0.04f, q * (z - 0.07f) - 0.03f, q * (z - 0.07f) + 0.03f, Models.Mat("paint_dark")); tk.B(x - 0.03f, x + 0.03f, top - 0.1f, top - 0.04f, -z + 0.04f, z - 0.04f, Models.Mat("paint_dark")); }   // its hoops, and the ribs that hold its shape inside
        foreach (var q in new[] { -1f, 1f }) tk.B(-L - 0.12f, -L, 0, top + 0.12f, q * z - 0.12f, q * z + 0.12f, Models.Mat("hazard")); tk.B(-L - 0.12f, -L, top - 0.12f, top + 0.12f, -z - 0.12f, z + 0.12f, Models.Mat("hazard"));   // the collar that seals on the hull: a frame, open in the middle
        tk.Build(_tube); foreach (var f in new[] { 0.25f, 0.75f }) _tube.AddChild(new OmniLight3D { Position = new(-L * f, top - 0.5f, 0), LightColor = new("ffe2b8"), LightEnergy = 2.2f, OmniRange = 6, LightSpecular = 0.2f });
        // where the tube meets the station: a bulkhead collar round its mouth, so no gap shows between the tube and the doorway
        var ck = new Kit(); const float cx = 15.84f, ct = 0.1f, cw = 3.1f, ch = 4.7f; foreach (var q in new[] { -1f, 1f }) ck.B(cx - ct, cx + ct, 0, ch, q > 0 ? z + 0.02f : -cw, q > 0 ? cw : -z - 0.02f, Models.Mat("paint_dark")); ck.B(cx - ct, cx + ct, top + 0.02f, ch, -z - 0.02f, z + 0.02f, Models.Mat("paint_dark"));
        foreach (var q in new[] { -1f, 1f }) ck.B(cx - ct - 0.05f, cx - ct, 0, top + 0.1f, q * z - 0.08f, q * z + 0.08f, Models.Mat("rubber")); ck.B(cx - ct - 0.05f, cx - ct, top - 0.04f, top + 0.1f, -z - 0.08f, z + 0.08f, Models.Mat("rubber")); ck.Build(In);
        _tube.AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(L - 1, 0.05f, 0.12f) }, Position = new(-L / 2, top - 0.05f, 0), MaterialOverride = Mats.Glow("ffe2b8", 1.4f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
    }
    Node3D? _tube;
    void Pressure(World w, float dt, bool see, bool here)
    {
        var st = At.Site.Id; if (_di < 0) _di = w.DefOf(At.Site).Doors.FindIndex(d => d.B == B.Room); double air = w.BayAir(st, I); bool open = w.DoorIsOpen(st, _di);
        if (_tube != null) { float reach = w.InBay(st, I) is { Dock: DockState.Docked } sh ? (float)sh.Tube : 0; float full = w.InBay(st, I) is { } sb ? (float)((16 - sb.Def.PortX) / (StructureDef.TubeIn.Max.X - StructureDef.TubeIn.Min.X)) : 1; _tube.Scale = new(Mathf.Lerp(0.07f, full, Mathf.SmoothStep(0, 1, reach)), 1, 1);   /* it stops at the hull, wherever this hull's outer door is */   /* stowed, it is folded up against the collar, a metre deep; it runs out from there */ air = open ? 1 : 0; }   // its bays are never filled: the lamp only says whether the door may open
        float was = _door; _door = Mathf.MoveToward(_door, open ? 1 : 0, dt * 0.7f); if (was != _door && (was == 0 || was == 1) && here) StationView.Sound?.Invoke("door", 0.9f);
        float o = Mathf.SmoothStep(0, 1, _door) * 2.0f; _dL.Position = new(0, 0, -o); _dR.Position = new(0, 0, o);
        bool red = air < 0.98; if (red != _red || _lamps[0].MaterialOverride == null) { _red = red; foreach (var l in _lamps) l.MaterialOverride = Mats.Glow(red ? "ff3a1c" : "3fd06a", red ? 5 : 1.6f); }
        if (red) foreach (var l in _lamps) l.Visible = Mathf.PosMod(_t, 1.1f) < 0.7f; else foreach (var l in _lamps) l.Visible = true;
        // the air going out takes its water with it as fog; coming back in, it pours from the vents
        float d = (float)(air - _air) / Mathf.Max(dt, 1e-3f); _air = (float)air; _fog.Emitting = see && Mathf.Abs(d) > 0.01f && air is > 0.02 and < 0.97; if (_fog.Emitting) _fog.Direction = d > 0 ? Vector3.Down : Vector3.Up;
        _warn.LightEnergy = Mathf.Max(_warn.LightEnergy, red && air > 0.01 && air < 0.98 ? 3 * Mathf.Max(0, Mathf.Sin(_t * 3)) : 0);
    }
    public static Texture2D Numeral(string n) => Art.Bake("padno" + n, 900, 600, p => p.T(Type.Block, n, 450, 520, 560, new("d8d2bf"), 0, 10));
    public void Sign(Texture2D t, float x, float y, float z, float yaw, float w, float h, float worn = 0, float glow = 0) => Art.Put(In, t, new(x, y, z), yaw, w, h, worn, glow);
    public void Plaque(Texture2D t, float x, float y, float z, float yaw, float w, float h, float glow) { var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), new(x, y, z)) }; k.Box(new(0, 0, -0.04f), new(w + 0.08f, h + 0.08f, 0.07f), Models.Mat("glass_dark")); k.Build(In); Sign(t, x, y, z, yaw, w, h, 0, glow); }

    /// <summary>show: somebody could see the inside. outside: the pad is in view. eye is in the station's axes.</summary>
    public void Sync(World w, float dt, double now, bool show, bool outside, bool here)
    {
        _t += dt; var id = At.Site.Id; var s = w.InBay(id, I); if (s is { Dock: DockState.Free }) s = null; var t = s == null ? w.CallerIn(id, I) : null; float down = 0; bool busy = false; double drop = 0;
        if (s != null && s.Dock is not (DockState.Settling or DockState.Recall)) { var sv = At.GetParent().GetChildren().OfType<ShipView>().FirstOrDefault(v => v.S == s && !v.IsQueuedForDeletion()); down = sv != null ? At.ToLocal(sv.GlobalPosition).Y - (float)B.Pad.Y : -Drop; busy = s.Dock is DockState.Lowering or DockState.Raising; }
        else if (s is { Dock: DockState.Recall }) { down = -Drop + Drop * Mathf.Clamp((float)s.DockT / 12, 0, 1); busy = s.DockT < 12; if (busy) down = Mathf.Max(down, -Drop); }
        else if (t is { Call: Visit.Lowering or Visit.Raising or Visit.Berthed }) { down = (float)(w.CallerPose(t, now).pos.Y - B.Pad.Y); busy = t.Call != Visit.Berthed; }
        down = Mathf.Clamp(down, -Drop, 0); drop = -down / Drop; _lift.Position = new(0, down + (down < -14.9f ? 0.012f : 0), 0); foreach (var l in _flood) l.LightEnergy = 16 * Mathf.Clamp(1 + down / 8, 0, 1);
        _open = Mathf.MoveToward(_open, busy && drop < 0.8 ? 1 : 0, dt * 0.5f); if (busy) _open = Mathf.Max(_open, drop < 0.85 ? 1 : 0); _shL.Position = new(-_open * 9.2f, 0, 0); _shR.Position = new(_open * 9.2f, 0, 0); _warn.LightEnergy = busy ? 5 * Mathf.Max(0, Mathf.Sin(_t * 5)) : 0;
        bool see = show || outside && (_open > 0.01f || Peek); In.Visible = see; _blind.Visible = !see; Pad.Visible = outside; _lift.Visible = _shaft.Visible = see || outside; foreach (var l in _keys) l.ShadowEnabled = see;   /* while the dock can be seen at all, not only from inside it: stepping out into the hall switched them off in view */ if (see && _settle < 3 && ++_settle == 3) _probe.OriginOffset += new Vector3(0, 0.001f, 0);
        Pressure(w, dt, see, here);
        if (Pad.Visible) for (int i = 0; i < _run.Count; i++) _run[i].Visible = Mathf.PosMod(_t * 14 - i, 24) < 16;
        // a trader's ship, if one is calling
        var want = t == null ? "" : t.Name; if (want != _who) { _who = want; _hull?.QueueFree(); _hull = null; if (t != null) { At.AddChild(_hull = new Node3D()); Traders.Dress(_hull, t); } }
        if (_hull != null && t != null) { var (p, r) = w.CallerPose(t, now); _hull.Transform = new Transform3D(new Basis(r.Q()), p.V()); _hull.Visible = t.Call == Visit.Berthed ? see : see || outside; }
    }
}

/// <summary>Ships that belong to somebody else: a hull in the owner's colours with its name on the side.</summary>
public static class Traders
{
    static readonly Dictionary<string, string[]> Livery = new()
    {   // main plates, second plates, stripe
        ["Orecore Extraction"] = new[] { "6b5a3a", "3a3630", "c98a2b" }, ["Halden Metals"] = new[] { "565b5e", "2c3034", "a8b0b4" }, ["Tessaract Shipworks"] = new[] { "8f8b7d", "5c605b", "8c4420" }, ["Kessler-Vance Arms"] = new[] { "3b4038", "23261f", "8a2a1c" }, ["Saint Clair Biomedical"] = new[] { "a9b3ae", "5f7f7c", "2f6f6a" },
        ["Lattice Systems"] = new[] { "44525f", "1f2a36", "4f93b0" }, ["Ansel Freight"] = new[] { "7a6a4c", "4b3a28", "b4511f" }, ["Gatewright Consortium"] = new[] { "2b3240", "191d26", "b98a3e" }, ["Pell & Okafor Credit"] = new[] { "21382e", "15221c", "c9b27a" }, ["Sunfall Power"] = new[] { "9a8a5a", "56492c", "c9a227" },
    };
    static readonly Dictionary<string, Material> Made = new();
    static Material Tinted(string mat, string col) { var k = mat + col; if (Made.TryGetValue(k, out var m)) return m; m = (Material)Models.Mat(mat).Duplicate(); ((ShaderMaterial)m).SetShaderParameter(Sn.Of("tint"), new Color(col)); return Made[k] = m; }
    public static void Dress(Node3D n, Trader t)
    {
        var l = Livery.GetValueOrDefault(t.Company) ?? Livery["Tessaract Shipworks"]; var models = t.Hull == 0 ? new[] { "hull", "gear" } : new[] { "drover" };
        foreach (var name in models) { var m = Models.Make(name, n); foreach (var x in m.FindChildren("*", "MeshInstance3D", true, false)) { var mi = (MeshInstance3D)x; for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++) { var src = mi.Mesh.SurfaceGetMaterial(i).ResourceName; int c = src switch { "hull_a" or "hull_e" => 0, "hull_b" => 1, "hull_c" => 2, _ => -1 }; if (c >= 0) mi.SetSurfaceOverrideMaterial(i, Tinted(src, l[c])); } } }
        if (t.Hull == 0) { ShipView.Canopy(n); var b = StructureDef.Kestrel.Doors[4].Box; var d = new Node3D { Position = b.Center.V(), Rotation = new(0, Mathf.Pi / 2, 0) }; n.AddChild(d); Models.Make(b.Size.Z > 1.1 ? "door120" : "door100", d); }   // the outer airlock door, shut: the hull has only the hole for it
        var tex = Art.Bake("trader2" + t.Name + t.Company, 1600, 420, p => { var ink = new Color("e4dcc6"); p.T(Type.Wide, t.Name.ToUpper(), 20, 230, Pen.Fit(Type.Wide, t.Name.ToUpper(), 1560, 230), ink); p.R(20, 268, 1560, 14, new(l[2])); var line = $"{t.Company.ToUpper()}   REG. {Civ.Registry(t).ToUpper()}"; p.T(Type.Bold, line, 22, 380, Pen.Fit(Type.Bold, line, 1500, 84, 4), new Color(ink, 0.85f), -1, 4); });
        foreach (var s in new[] { 1f, -1f }) if (t.Hull == 0) Art.Put(n, tex, new(s * 2.925f, 1.71f, s > 0 ? -3.95f : -0.2f), s * Mathf.Pi / 2, 2.9f, 0.76f, 0.5f); else Art.Put(n, tex, new(s * 2.965f, 3.45f, -0.2f), s * Mathf.Pi / 2, 5.4f, 1.42f, 0.5f);
    }
}
