using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Smelter: rooms from art/smelter.py. The furnace lights the place from below; ladles ride round it and the moulds creep past the spout.</summary>
public partial class SmelterView : HallView
{
    const int Hall = 0, Canteen = 1, Ward = 2, Office = 3, Wash = 4; const float H = (float)StructureDef.SmH, Low = (float)StructureDef.SmLow, Top = (float)StructureDef.SmTop; Node3D _chain = null!; readonly Node3D[] _ladle = new Node3D[2]; readonly List<(OmniLight3D l, float e, float ph)> _fire = new(); GpuParticles3D _sparks = null!, _smoke = null!;
    public override float Haze => 0.0075f;
    protected override string[] Rooms => new[] { "smelt_hall", "smelt_canteen", "smelt_ward", "smelt_office", "smelt_wash" };
    protected override (string, float, Vector3) Bounce(int i) { var c = D.Rooms[i].Box.Center.V(); return i switch { Hall => ("bfa488", 0.62f, new(12, 2.5f, 11)), Canteen => ("e8d6a8", 0.3f, c with { Y = 1.8f }), Ward => ("dfe8d8", 0.32f, c with { Y = 1.7f }), Office => ("c8a878", 0.34f, new(-24, 1.7f, -21)), _ => ("cfdcd0", 0.3f, c with { Y = 2 }) }; }
    protected override void Furnish()
    {
        (Night, Bar_, Row_, Rule, Cream, Amber) = (new("0c0805"), new("3a2212"), new("1a110a"), new("b8741f"), new("f2dfc0"), new("ffa63a")); (Frame_, Edge, NumberInk) = ("plate", "paint_ochre", "ffcf8a");
        Lights(); Boards(); Signs(); for (int i = 0; i < 4; i++) Door(i, i == 1 ? "exch_leaf_clinic" : "smelt_leaf");   // the burns ward keeps a clinic door, pale on its tiled side
        foreach (var q in new[] { -1f, 1f }) { Arm(Hall, q * 20.6f, 4.6f, 13, q * Pi / 2); Arm(Hall, q * 20.6f, 4.6f, -13, q * Pi / 2); } Arm(Office, -31.3f + 4.4f, 2.6f, -17.2f, 0); Arm(Canteen, 35.3f, 2.9f, 17.2f, Pi / 2);
        _chain = Models.Make("smelt_chain", _room[Hall]); for (int i = 0; i < 2; i++) { _ladle[i] = Models.Make("smelt_ladle", _room[Hall]); _ladle[i].AddChild(new OmniLight3D { Position = new(0, -2.2f, 0), LightColor = new("ff7a2a"), LightEnergy = 3, OmniRange = 8, LightSpecular = 0 }); }
        _sparks = Sparks(new(0, Low + 1.2f, 11.4f), 70, 1.1f, new(0, 1, 0.3f), 3.2f, 0.018f, "ffb050", 6); _smoke = Steam(new(0, Low + 0.6f, -11.4f), new(5.5f, 0.1f, 0.8f), 16); Steam(new(0, Low + 1.6f, 11.8f), new(3, 0.1f, 0.5f), 10);
    }
    void Fire(float x, float y, float z, string c, float e, float r, bool sh = false) { var l = new OmniLight3D { Position = new(x, y, z), LightColor = new(c), LightEnergy = e, OmniRange = r, OmniAttenuation = 1.0f, ShadowEnabled = sh, LightSize = 0.4f, LightSpecular = 0.25f, LightVolumetricFogEnergy = 0.8f }; _room[Hall].AddChild(l); _fire.Add((l, e, x * 1.3f + z)); }
    void Lights()
    {
        const string fire = "ff8438", lamp = "ffd29a", tube = "fff0cf";
        // fire: the four hearth doors, the stream, the slag, the charging doors above
        for (int k = 0; k < 4; k++) { float a = Mathf.Tau * (k + 0.5f) / 4; Fire(Mathf.Cos(a) * 6.3f, 1.3f, Mathf.Sin(a) * 6.3f, fire, 7, 13, true); a = Mathf.Tau * k / 4; Fire(Mathf.Cos(a) * 6.2f, Top + 1.3f, Mathf.Sin(a) * 6.2f, fire, 3.5f, 8); }
        Fire(0, Low + 2.4f, 12.6f, "ff9a48", 11, 17, true); Fire(-5, Low + 1.8f, 12, fire, 3, 8); Fire(0, Low + 1.2f, 7.5f, fire, 4, 7); foreach (var x in new[] { -4f, 0, 4 }) Fire(x, Low + 1.4f, -11.4f, "ff5a1e", 3.2f, 8);
        // lamps under the steel band, shades up in the trusses
        foreach (var q in new[] { -1f, 1f }) foreach (var x in new[] { -18f, -11f, 11, 18 }) { Omni(Hall, x, 3.5f, q * (H - 1.2f), lamp, 2.6f, 8); Omni(Hall, q * (H - 1.2f), 3.5f, x, lamp, 2.6f, 8); Omni(Hall, x * 0.8f, 8, q * (H - 2.5f), lamp, 1.6f, 9); Omni(Hall, q * (H - 2.5f), 8, x * 0.8f, lamp, 1.6f, 9); } foreach (var q in new[] { -1f, 1f }) { Omni(Hall, 0, 3.0f, q * (H - 2.2f), lamp, 1.1f, 6); Omni(Hall, q * (H - 2.2f), 3.0f, 0, lamp, 1.1f, 6); }
        foreach (var a in new[] { -1f, 1f }) foreach (var b in new[] { -1f, 1f }) { Beam(Hall, a * 17.4f, 14, b * 17.4f, a * 17.4f, 0, b * 17.4f, "dfe6e0", 16, 22, 44, true, 0.6f); Beam(Hall, a * 12, 14, b * 12, a * 12, Low, b * 12, "ffe2b4", 7, 24, 42, false); Omni(Hall, a * 18.5f, Low + 4, b * 18.5f, "ffb478", 2.4f, 10); }
        foreach (var (x, z) in new[] { (19f, 0f), (-19, 0), (0, -19) }) Omni(Hall, x, Low + 4.2f, z, "ffb478", 2.2f, 11); Omni(Hall, 11.4f, Low + 1.6f, -3.2f, "ffb347", 0.7f, 3.5f); Omni(Hall, 0, 11, 0, "c8b8a0", 2.4f, 26);
        foreach (var x in new[] { 24.6f, 28.4f, 32.2f }) Omni(Canteen, x, 2.5f, 20, tube, 1.7f, 6, x == 28.4f); Omni(Canteen, 27.2f, 1.4f, 24.1f, "ff8a40", 0.8f, 2.6f); Omni(Canteen, 28.5f, 2.9f, 25.5f, tube, 1.1f, 5); Omni(Canteen, 34.3f, 1.4f, 23.1f, "9fd0ff", 0.6f, 2.6f);
        foreach (var z in new[] { 19f, 22.4f }) foreach (var x in new[] { -28.3f, -24.5f }) Omni(Ward, x, 2.7f, z, "eefff4", 1.25f, 5.5f, x < -26); Omni(Ward, -29.8f, 1.5f, 24.2f, "b8ffe6", 0.5f, 2.4f);
        Omni(Office, -29.2f, 2.5f, -20.9f, "ffdca0", 3.0f, 6, true); Omni(Office, -24, 2.5f, -20.9f, "ffdca0", 3.4f, 7, true); Omni(Office, -27, 1.4f, -20.2f, "ffc070", 0.5f, 1.8f);
        foreach (var z in new[] { -19.4f, -22f, -24.8f }) foreach (var x in new[] { 25.7f, 31f }) Omni(Wash, x, 4, z, "f2ffe8", 1.25f, 6, z == -22);
    }
    GpuParticles3D Sparks(Vector3 at, int n, float life, Vector3 dir, float v, float size, string col, float glow)
    {
        var m = new ParticleProcessMaterial { Direction = dir, Spread = 38, InitialVelocityMin = v * 0.4f, InitialVelocityMax = v, Gravity = new(0, -7, 0), ScaleMin = 0.5f, ScaleMax = 1.4f, EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.2f }; var mat = Mats.Glow(col, glow);
        var p = new GpuParticles3D { Amount = n, Lifetime = life, Position = at, ProcessMaterial = m, DrawPass1 = new BoxMesh { Size = new(size, size, size * 3), Material = mat }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new(-6, -4, -6), new(12, 10, 12)), TransformAlign = GpuParticles3D.TransformAlignEnum.YToVelocity }; _room[Hall].AddChild(p); return p;
    }
    GpuParticles3D Steam(Vector3 at, Vector3 box, int n)
    {
        var g = new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.95f, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } }; var fade = new GradientTexture1D { Gradient = new Gradient { Colors = new[] { new Color("ff9a5a") with { A = 0 }, new Color("c07a50") with { A = 0.16f }, new Color("5a4a40") with { A = 0 } }, Offsets = new[] { 0f, 0.25f, 1f } } };
        var m = new ParticleProcessMaterial { Direction = Vector3.Up, Spread = 10, InitialVelocityMin = 0.5f, InitialVelocityMax = 1.1f, Gravity = Vector3.Zero, ScaleMin = 2, ScaleMax = 4.5f, ColorRamp = fade, EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, AngleMin = 0, AngleMax = 360 };
        var mat = new StandardMaterial3D { AlbedoTexture = g, VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, ProximityFadeEnabled = true, ProximityFadeDistance = 1, DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 0.5f, DistanceFadeMaxDistance = 3 };
        var p = new GpuParticles3D { Amount = n, Lifetime = 7, Preprocess = 7, Position = at, ProcessMaterial = m, DrawPass1 = new QuadMesh { Size = Vector2.One, Material = mat }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new(-9, -2, -4), new(18, 14, 8)) }; _room[Hall].AddChild(p); return p;
    }

    void Boards()
    {
        // a board over each counter's shelf, and a big one on every wall above the bay
        Screen(Hall, new(18.5f, 1.72f, H - 0.17f), Pi, 3.0f, 1.28f, 1400, 597, p => Board2(p)); Screen(Hall, new(-18.5f, 1.72f, H - 0.17f), Pi, 3.0f, 1.28f, 1460, 623, Jobs5); Screen(Hall, new(18.5f, 1.72f, -H + 0.17f), 0, 3.0f, 1.28f, 1040, 444, Yard); Screen(Hall, new(-18.5f, 1.72f, -H + 0.17f), 0, 3.0f, 1.28f, 1500, 640, Berths_);
        Screen(Hall, new(H - 0.3f, 7.9f, 0), -Pi / 2, 6.4f, 3.2f, 1640, 820, Movements); Screen(Hall, new(-H + 0.3f, 7.9f, 0), Pi / 2, 6.4f, 3.2f, 1640, 820, Tonnage); Gates(Hall, 3.92f, 3.7f, 0.62f, 2.85f, 3.0f);
    }
    /// <summary>Two columns of prices, for a wide low board.</summary>
    void Board2(Pen p)
    {
        Head(p, "PRICES", "PAY / ASK"); var s = St; int i = 0; foreach (var g in s.Target.Keys.Where(x => Items.Get(x).Freight).OrderBy(x => Items.Get(x).Name).Take(14))
        { float x = i % 2 * p.W / 2, y = 104 + i / 2 * 69; i++; double r = s.Mid(g) / Items.Get(g).Price; var c = r > 1.15 ? Up : r < 0.85 ? Down : Amber; if (i / 2 % 2 == 0) p.R(x, y, p.W / 2, 69, new Color(1, 1, 1, 0.025f)); p.Tex(ItemArt.Icon(g), x + 14, y + 4, 60, 60); p.T(Type.Bold, Items.Get(g).Name, x + 88, y + 50, Pen.Fit(Type.Bold, Items.Get(g).Name, 300, 44), Cream); p.T(Type.Bold, $"{s.Bid(g)}", x + 520, y + 52, 50, c, 1); p.T(Type.Bold, $"{s.Ask(g)}", x + 660, y + 52, 50, new Color(c, 0.7f), 1); }
    }
    /// <summary>What the furnace eats and what it makes, as bars against what the yard would like to hold.</summary>
    void Tonnage(Pen p)
    {
        Head(p, "YARD STOCK", Clock()); var s = St; int i = 0; foreach (var g in s.Target.Keys.Where(x => Items.Get(x).Freight).OrderByDescending(x => s.Target[x]).Take(8)) { float y = 116 + i++ * 86; float f = Mathf.Clamp((float)s.Ratio(g), 0, 2) / 2; bool made = s.Made.ContainsKey(g); p.Tex(ItemArt.Icon(g), 30, y + 4, 72, 72); p.T(Type.Bold, Items.Get(g).Name, 120, y + 56, Pen.Fit(Type.Bold, Items.Get(g).Name, 330, 50), Cream); p.R(480, y + 18, 900, 44, new(1, 1, 1, 0.06f)); p.R(480, y + 18, 900 * f, 44, made ? Amber : Sky); p.R(928, y + 10, 4, 60, new Color(Cream, 0.6f)); p.T(Type.Bold, $"{s.Stock.GetValueOrDefault(g):0}", p.W - 40, y + 58, 54, Cream, 1); }
    }
    static Texture2D Stencil(string t, int w, int h, string col) => Art.Bake($"smst{t}{w}{h}{col}", w, h, p => { int s = Pen.Fit(Type.Block, t, w - 30, (int)(h * 0.9f), 6); p.T(Type.Block, t, w / 2f, h / 2f + s * 0.34f, s, new(col), 0, 6); });
    void Over(string t, float x, float z, float yaw, string bg, string fg, float w = 3.3f) { var d = new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)); Set(Hall, Art.Plate(t, bg, fg, null, 720, 120), x, 2.6f, z, yaw, w * 0.9f, w * 0.15f, 0.25f, 0.7f); }
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi; const string ink = "e8d9bd"; float k = H - 0.925f;
        Over("METAL BOUGHT AND SOLD", 18.5f, k, b, "5a3a12", "ffe2ac"); Over("CONTRACTS", -18.5f, k, b, "2b3020", "ffe2ac", 3.0f); Over("SHIPYARD", 18.5f, -k, f, "6e1a12", "fff0dc", 3.0f); Over("BERTH DESK", -18.5f, -k, f, "20303a", "ffe2ac", 3.0f);
        foreach (var (x, z, yaw, t) in new[] { (H, 18.4f, r, "CANTEEN"), (-H, 18.4f, l, "BURNS WARD"), (-H, -18.4f, l, "CREDIT OFFICE"), (H, -18.4f, r, "WASH HOUSE") }) { float d = x > 0 ? -0.09f : 0.09f; Set(Hall, Stencil(t, 1000, 180, ink), x + d, 3.92f, z, yaw, 2.6f, 0.47f, 0.35f, 0.5f); }
        // names and numbers painted straight on the sheeting
        Set(Hall, Art.StationId(Site), 0, 11.9f, H - 0.045f, b, 9.5f, 2.2f, 0.5f, 0.25f); Set(Hall, Art.StationId(Site), 0, 11.9f, -H + 0.045f, f, 9.5f, 2.2f, 0.5f, 0.25f); Set(Hall, Art.Logo("Orecore Extraction", 256, 4.2f, true), 0, 8.4f, H - 0.045f, b, 6, 1.43f, 0.5f, 0.15f); Set(Hall, Art.Logo("Halden Metals", 256, 4.2f, true), 0, 8.4f, -H + 0.045f, f, 6, 1.43f, 0.5f, 0.15f);
        foreach (var (x, z, yaw) in new[] { (12.2f, H - 0.04f, b), (-12.2f, H - 0.04f, b), (12.2f, -H + 0.04f, f), (-12.2f, -H + 0.04f, f) }) Set(Hall, Art.Caution("HOT METAL OVERHEAD", "Ladles do not stop for people.", "warn"), x, 2.0f, z, yaw, 1.9f, 1.07f, 0.35f); foreach (var (x, z, yaw, i) in new[] { (H - 0.04f, 12.2f, r, 0), (H - 0.04f, -12.2f, r, 1), (-H + 0.04f, 12.2f, l, 2), (-H + 0.04f, -12.2f, l, 5) }) Set(Hall, Poster(i), x, 2.0f, z, yaw, 1.3f, 1.95f, 0.35f, 0.15f);
        // directions, hung over the two corners people come out of
        Post(new(12.2f, 3.0f, 16.9f), b, ("market", "METAL", "left"), ("glass", "CANTEEN", "left"), ("dock", "BAY 04", "right")); Post(new(-12.2f, 3.0f, 16.9f), b, ("board", "CONTRACTS", "right"), ("med", "BURNS WARD", "right"), ("dock", "BAY 04", "left")); Post(new(12.2f, 3.0f, -16.9f), f, ("wrench", "SHIPYARD", "right"), ("walk", "WASH HOUSE", "right"), ("dock", "BAY 02", "left")); Post(new(-12.2f, 3.0f, -16.9f), f, ("dock", "BERTH DESK", "left"), ("coin", "CREDIT", "left"), ("dock", "BAY 02", "right"));
        // the rooms
        Set(Canteen, Stencil("THE COLD SHUT", 1400, 220, "c8642a"), 28.4f, 2.75f, 26.48f, b, 4.6f, 0.72f, 0.2f, 0.6f); Set(Canteen, Menu(), 21.43f, 2.0f, 22.6f, l, 2.0f, 1.5f, 0.15f, 0.3f); Set(Canteen, Poster(4), 35.37f, 2.0f, 19.6f, r, 1.1f, 1.65f, 0.3f, 0.1f); Set(Canteen, Poster(6), 28.4f, 2.35f, 16.83f, f, 1.1f, 1.65f, 0.3f, 0.1f);
        Set(Ward, Art.Logo("Saint Clair Biomedical", 200, 5), -26.4f, 2.65f, 25.77f, b, 3, 0.6f, 0.1f, 0.2f); Set(Ward, Art.Poster(1), -31.37f, 1.9f, 18.2f, l, 0.9f, 1.35f, 0.15f); Set(Ward, Art.Caution("COLD WATER FIRST", "Then shout.", "drop"), -31.37f, 1.75f, 20.7f, l, 1.3f, 0.73f, 0.15f);
        Set(Office, Art.Logo(Site.Companies[0], 200, 4.4f, true), -24.2f, 2.35f, -16.83f, b, 2.4f, 0.55f, 0.15f, 0.2f); Set(Office, Art.Poster(3), -21.43f, 1.8f, -22.4f, r, 0.9f, 1.35f, 0.2f); Set(Office, Art.Plate("PAY HERE", "20281a", "e8d9bd", null, 384), -26.38f, 2.6f, -20.9f, l, 1.3f, 0.24f, 0.2f);
        Set(Wash, Stencil("DAY SHIFT", 900, 160, "3d5f5c"), 29.5f, 2.45f, -16.83f, b, 2.6f, 0.46f, 0.35f); Set(Wash, Art.Caution("WASH BEFORE YOU EAT", "The dust is in everything else already.", "drop"), 21.43f, 1.75f, -22, l, 1.5f, 0.84f, 0.25f);
    }
    static Texture2D Menu() => Art.Bake("coldshutmenu", 800, 600, p => { p.R(0, 0, 800, 600, new("14100c")); p.Box(12, 12, 776, 576, new("5a3a1c"), 5); p.T(Type.Bold, "TODAY", 400, 96, 74, new("f2dfc0"), 0, 8); int i = 0; foreach (var (a, c) in new[] { ("Stew, brown", "4"), ("Stew, red", "4"), ("Beans and bread", "3"), ("Greens, when the ship is in", "6"), ("Tea, endless", "1"), ("Something stronger, after shift", "9") }) { float y = 178 + i++ * 70; p.T(Type.Text, a, 50, y, 46, new("e8c88a")); p.T(Type.Bold, c, 750, y, 50, new("ffa63a"), 1); } });
    void Post(Vector3 at, float yaw, params (string, string, string)[] rows) { float w = 2.2f, h = w * 160 / 1024 * rows.Length; var t = Art.Way(Tint, rows); var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), at) }; k.Box(new(0, 0, -0.035f), new(w + 0.08f, h + 0.08f, 0.06f), Models.Mat("plate")); foreach (var q in new[] { -0.9f, 0.9f }) k.Cyl(new(q, h / 2, -0.03f), new(q, 16, -0.03f), 0.014f, Models.Mat("iron")); k.Build(_room[Hall]); Set(Hall, t, at.X, at.Y, at.Z, yaw, w, h, 0.15f, 0.9f); }

    protected override DockStyle Docks() => new("smelt_bay", "ffe0b8", "a88a6c", 0.85f, "smelt_shutter", Signs: b =>
    {
        const float l = Pi / 2, r = -Pi / 2; b.Sign(Art.StationId(Site), 4.8f, 6.0f, -15.955f, 0, 8.5f, 1.98f, 0.5f, 0.2f); b.Sign(Number(b.I + 1, "c98a2b"), -2.6f, 7.6f, -15.955f, 0, 5.2f, 5.2f, 0.55f, 0.1f); b.Sign(Art.Logo(b.I % 2 == 0 ? "Orecore Extraction" : "Halden Metals", 256, 4.2f, true), 2, 6.0f, 15.955f, Pi, 8, 1.9f, 0.5f, 0.15f);
        b.Plaque(Art.Way(Tint, ("walk", "FURNACE HALL", "up")), 15.82f, 3.72f, 0, r, 3.4f, 0.53f, 1.1f); b.Sign(Art.Caution("MIND THE STEP", "Liability is yours.", "warn"), 5.2f, 0.7f, 2.012f, 0, 0.8f, 0.45f, 0.35f); b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, l, 1.8f, 1.01f, 0.35f); b.Sign(Art.Plate("BERTH CONTROL", "3a2212", "f2dfc0", null, 512), -9.58f, 2.65f, -0.4f, l, 1.5f, 0.21f, 0.2f);
        foreach (var z in new[] { -11.9f, 11.9f }) b.Sign(Poster(b.I + (z > 0 ? 3 : 0)), 15.955f, 1.95f, z, r, 1.4f, 2.1f, 0.4f, 0.15f);
    });
    protected override void Outside()
    {
        Models.Make("smelt_out", _out); foreach (var x in new[] { -26f, 26f }) foreach (var z in new[] { -26f, 26f }) Beacons((new(x, 91.5f, z), "ff3018")); Beacons((new(0, -71, 0), "ff3018"), (new(-131, 7, 0), "ff3018"), (new(119, -6, 0), "ff3018"));
        foreach (var (x, z, yaw) in new[] { (0f, 54.3f, 0f), (0, -54.3f, Pi), (54.3f, 0, Pi / 2), (-54.3f, 0, -Pi / 2) }) Art.Put(_out, Art.StationId(Site), new(x, 4, z), yaw, 26, 6.07f, 0.3f, 1.6f); foreach (var b in D.Berths) Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(b) + 1:00}", Tint), b.Place(new D3(13.4 + 0.9, 17.4, 1)).V(), -Pi / 2 + b.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f);
        foreach (var x in new[] { -26f, 26f }) foreach (var z in new[] { -26f, 26f }) _out.AddChild(new OmniLight3D { Position = new(x, 93, z), LightColor = new("ff6a2a"), LightEnergy = 7, OmniRange = 16, LightSpecular = 0 }); _out.AddChild(new OmniLight3D { Position = new(0, 46, 0), LightColor = new("ff6a2a"), LightEnergy = 14, OmniRange = 34, LightSpecular = 0 });
        foreach (var (x, z) in new[] { (48f, 48f), (-48, -48) }) { var s = new SpotLight3D { SpotRange = 130, SpotAngle = 34, LightEnergy = 30, LightColor = new("ffc890"), SpotAttenuation = 0.6f }; _out.AddChild(s); s.LookAtFromPosition(new(x, 16, z), new(x * 0.3f, 50, z * 0.3f), Vector3.Up); }
    }

    protected override void See(Vector3 e, int at, bool[] see) { if (at < 0 || at > Wash) see[Hall] = true; }
    protected override bool BaySeen(BayView b, Vector3 eye, int room)
    {
        if (room == b.B.Room) return true; var q = b.B.Bay(new D3(eye.X, eye.Y, eye.Z)); double x = q.X - 16.4, z = Math.Abs(q.Z); if (room == Hall) return eye.Y > -1 && eye.Y < Top + 2.5f && x < 33 && z < 8.5 + x * 0.9; return false;
    }
    protected override void Motion(float dt, Player p, bool near, Vector3 eye)
    {
        if (!_seen[Hall]) return; foreach (var (l, e, ph) in _fire) l.LightEnergy = e * (0.86f + 0.1f * Mathf.Sin(T * 5.1f + ph) + 0.06f * Mathf.Sin(T * 13.7f + ph * 2.3f));
        _chain.Position = new(-(float)(Clock_ * 0.12 % 0.92), 0, 0); for (int i = 0; i < 2; i++) { float a = (float)(Clock_ * 0.035 % Math.Tau) + i * 2.6f; _ladle[i].Position = new(Mathf.Cos(a) * 11.5f, 13, Mathf.Sin(a) * 11.5f); _ladle[i].Rotation = new(0.02f * Mathf.Sin(T * 1.1f + i), -a + Pi / 2, 0.02f * Mathf.Sin(T * 0.9f)); }
    }
}
