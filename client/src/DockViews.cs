using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>How a station dresses its bays: which models, what light, and what it hangs on the walls.</summary>
public record DockStyle(string Model, string Light, string Tint, float Power = 1, string Shutter = "dock_shutter", string Lift = "dock_lift", Action<BayView>? Signs = null);

/// <summary>One bay with its shaft, doors, lift and pad, in the bay's own axes. Draws its inside only when somebody could see it.</summary>
public partial class BayView : Node3D
{
    const float Drop = (float)StructureDef.ShaftDrop, Pi = Mathf.Pi; public BerthDef B = null!; public int I; public StationView At = null!; public DockStyle Style = null!; public Node3D In = null!, Pad = null!, Flat = null!; public string No => $"{I + 1:00}";
    Node3D _shL = null!, _shR = null!, _lift = null!, _blind = null!; OmniLight3D _warn = null!; readonly List<SpotLight3D> _flood = new(); readonly List<MeshInstance3D> _run = new(); readonly List<Light3D> _keys = new(); ReflectionProbe _probe = null!; int _settle; float _open, _t; Node3D? _hull; string _who = "";
    public override void _Ready()
    {
        Position = B.At.V(); Rotation = new(0, B.Turn * Pi / 2, 0); AddChild(In = new()); AddChild(Pad = new()); In.AddChild(Flat = new Node3D { Transform = Transform.AffineInverse() });
        Models.Make(Style.Model, In); Models.Make($"stores{I % 3}", In); In.AddChild(_shL = new()); In.AddChild(_shR = new()); Models.Make(Style.Shutter, _shR); var l = Models.Make(Style.Shutter, _shL); l.Rotation = new(0, Pi, 0); l.Position = new(0, 0, 2);
        AddChild(_lift = new()); Models.Make(Style.Lift, _lift); var n = Art.Put(_lift, Numeral(No), Vector3.Zero, 0, 5.4f, 3.6f, 0.35f); n.Transform = new Transform3D(new Basis(Vector3.Right, -Pi / 2), new(0, 15.012f, 9.2f));
        _warn = new OmniLight3D { LightColor = new("ff8a1e"), OmniRange = 20, Position = new(0, 9, 1), LightEnergy = 0 }; In.AddChild(_warn);
        foreach (var (x, z) in new[] { (-10.5f, -8f), (-10.5f, 8f), (13.4f, -8f), (13.4f, 8f) }) { var s = new SpotLight3D { LightColor = new(Style.Light), LightEnergy = 13 * Style.Power, SpotRange = 22, SpotAngle = 66, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.7f, LightSize = 0.3f, LightSpecular = 0, ShadowBias = 0.04f, LightVolumetricFogEnergy = 0.8f }; In.AddChild(s); s.Transform = new Transform3D(Basis.LookingAt(new Vector3(x * 0.55f, 0, z * 0.9f) - new Vector3(x, 10.4f, z), Vector3.Up), new(x, 10.4f, z)); if (x > 0) _keys.Add(s); }
        void Omni(float x, float y, float z, string c, float e, float r) => In.AddChild(new OmniLight3D { Position = new(x, y, z), LightColor = new(c), LightEnergy = e * 1.8f, OmniRange = r, OmniAttenuation = 1.1f, LightSpecular = 0, LightVolumetricFogEnergy = 0.5f }); Omni(12.5f, 7.5f, 0, Style.Light, 1.6f * Style.Power, 13); Omni(-9, 7.5f, 0, Style.Light, 1.3f * Style.Power, 13); Omni(-10.4f, 2.1f, -0.4f, "9fd0ff", 0.5f, 3);
        _probe = new ReflectionProbe { Position = new(2, 5.5f, 0), Size = new(28.5f, 11.3f, 32.5f), OriginOffset = new(0, -2, 0.4f), Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new(Style.Tint), AmbientColorEnergy = 0.36f, MaxDistance = 60 }; In.AddChild(_probe);
        // what fills the windows and the door of a bay too far away to be worth drawing
        _blind = new(); AddChild(_blind); var dim = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = new Color(Style.Light) * 0.16f, CullMode = BaseMaterial3D.CullModeEnum.Disabled }; _blind.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(17, 3.4f) }, Position = new(15.7f, 1.7f, 0), Rotation = new(0, Pi / 2, 0), MaterialOverride = dim, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        // the pad: running lights, floodlights, its number on the wall it faces
        for (int i = 0; i < 24; i++) { float a = Mathf.Tau * i / 24; var m = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.35f, 0.3f, 0.35f) }, Position = new(Mathf.Cos(a) * 12.4f, 15.15f, 1 + Mathf.Sin(a) * 15.4f), MaterialOverride = Mats.Glow("ffb347", 8) }; Pad.AddChild(m); _run.Add(m); }
        foreach (var (x, z) in new[] { (-12.4f, -14.4f), (12.4f, 16.4f) }) { var sp = new SpotLight3D { SpotRange = 40, SpotAngle = 52, LightEnergy = 16, LightColor = new("ffe8cc"), LightSpecular = 0 }; Pad.AddChild(sp); _flood.Add(sp); sp.Transform = new Transform3D(Basis.LookingAt(new Vector3(0, 15, 1) - new Vector3(x, 19.2f, z), Vector3.Up), new(x, 19.2f, z)); }
        Style.Signs?.Invoke(this);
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
        bool see = show || outside && _open > 0.01f; In.Visible = see; _blind.Visible = !see; Pad.Visible = outside; _lift.Visible = see || outside; foreach (var l in _keys) l.ShadowEnabled = here; if (see && _settle < 3 && ++_settle == 3) _probe.OriginOffset += new Vector3(0, 0.001f, 0);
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
    static Material Tinted(string mat, string col) { var k = mat + col; if (Made.TryGetValue(k, out var m)) return m; m = (Material)Models.Mat(mat).Duplicate(); ((ShaderMaterial)m).SetShaderParameter("tint", new Color(col)); return Made[k] = m; }
    public static void Dress(Node3D n, Trader t)
    {
        var l = Livery.GetValueOrDefault(t.Company) ?? Livery["Tessaract Shipworks"]; var models = t.Hull == 0 ? new[] { "hull", "gear" } : new[] { "drover" };
        foreach (var name in models) { var m = Models.Make(name, n); foreach (var x in m.FindChildren("*", "MeshInstance3D", true, false)) { var mi = (MeshInstance3D)x; for (int i = 0; i < mi.Mesh.GetSurfaceCount(); i++) { var src = mi.Mesh.SurfaceGetMaterial(i).ResourceName; int c = src switch { "hull_a" or "hull_e" => 0, "hull_b" => 1, "hull_c" => 2, _ => -1 }; if (c >= 0) mi.SetSurfaceOverrideMaterial(i, Tinted(src, l[c])); } } }
        if (t.Hull == 0) { ShipView.Canopy(n); var b = StructureDef.Kestrel.Doors[4].Box; var d = new Node3D { Position = b.Center.V(), Rotation = new(0, Mathf.Pi / 2, 0) }; n.AddChild(d); Models.Make(b.Size.Z > 1.1 ? "door120" : "door100", d); }   // the outer airlock door, shut: the hull has only the hole for it
        var tex = Art.Bake("trader" + t.Name + t.Company, 1600, 420, p => { var ink = new Color("e4dcc6"); p.T(Type.Wide, t.Name.ToUpper(), 20, 230, Pen.Fit(Type.Wide, t.Name.ToUpper(), 1560, 230), ink); p.R(20, 268, 1560, 14, new(l[2])); p.T(Type.Bold, t.Company.ToUpper(), 22, 380, Pen.Fit(Type.Bold, t.Company.ToUpper(), 1500, 84, 4), new Color(ink, 0.85f), -1, 4); });
        foreach (var s in new[] { 1f, -1f }) if (t.Hull == 0) Art.Put(n, tex, new(s * 2.925f, 1.71f, s > 0 ? -3.95f : -0.2f), s * Mathf.Pi / 2, 2.9f, 0.76f, 0.5f); else Art.Put(n, tex, new(s * 2.965f, 3.45f, -0.2f), s * Mathf.Pi / 2, 5.4f, 1.42f, 0.5f);
    }
}
