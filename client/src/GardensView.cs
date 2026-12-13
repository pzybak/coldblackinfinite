using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Gardens: rooms from art/gardens.py, with the crops set out over the beds here. Mirrors below the station turn sunlight up into milky glass, so the light is soft and comes from everywhere above.</summary>
public partial class GardensView : HallView
{
    const int West = 0, North = 1, East = 2, South = 3, Court = 4, Seeds = 5, Infirmary = 6, Tea = 7, Credit = 8; const float Hx = (float)StructureDef.GaX, Hz = (float)StructureDef.GaZ, Ix = (float)StructureDef.GaIx, Iz = (float)StructureDef.GaIz, C = (float)StructureDef.GaC, Gal = (float)StructureDef.GaGal; const string Day = "e6efd8", Grow = "ffe6d2";
    public override float Haze => 0.011f;
    protected override string[] Rooms => new[] { "gard_west", "gard_north", "gard_east", "gard_south", "gard_court", "gard_seed", "gard_clinic", "gard_tea", "gard_credit" };
    protected override (string, float, Vector3) Bounce(int i) { var c = D.Rooms[i].Box.Center.V(); return i switch { West => ("d8ddb8", 0.5f, new(-19, 2.2f, 2)), East => ("cfdcb8", 0.5f, new(19, 2.4f, 2)), North or South => ("d2dcc0", 0.5f, c with { Y = 3 }), Court => ("c6d6b4", 0.5f, new(6.5f, 3, 0.5f)), Seeds => ("c9a878", 0.3f, c with { Y = 1.7f }), Infirmary => ("dce6d0", 0.4f, c with { Y = 1.7f }), Tea => ("d9b07a", 0.28f, c with { Y = 1.6f }), _ => ("c8b890", 0.32f, c with { Y = 1.7f }) }; }
    protected override void Furnish()
    {
        (Night, Bar_, Row_, Rule, Cream, Amber) = (new("0d1a14"), new("23402f"), new("15281e"), new("7fa58c"), new("eef0da"), new("e9c860")); (Frame_, Edge, NumberInk) = ("paint_fern", "iron_white", "eef0da");
        Models.Make("gard_tree", _room[Court]); Crops(); Lights(); Boards(); Signs(); for (int i = 6; i < 12; i++) Door(i, "gard_leaf");
        Arm(West, -Ix - 0.02f, 4.1f, 14, Pi / 2); Arm(East, Ix + 0.02f, 4.1f, -14, -Pi / 2); Arm(North, 9, 4.1f, -Iz, 0); Arm(Court, -11.9f, 3.6f, 6.8f, -Pi / 2); Arm(Credit, 0.25f, 2.9f, 20.6f, -Pi / 2);
        foreach (var (room, x, z) in new[] { (North, -6.7f, -27.8f), (North, 6.7f, -27.8f), (West, -16.1f, 9f), (West, -16.1f, -25f), (East, 16.1f, 9f), (East, 16.1f, -25f) }) Mist(room, new(x, 4.3f, z), room == North ? new(3.6f, 0.05f, 1) : new(0.8f, 0.05f, 5));
    }
    /// <summary>One plant many times over.</summary>
    void Field(int room, string plant, List<Transform3D> at)
    {
        var src = Models.Make(plant, this); foreach (var c in src.FindChildren("*", "MeshInstance3D", true, false)) { var mi = (MeshInstance3D)c; var mesh = mi.Mesh; for (int k = 0; k < mesh.GetSurfaceCount(); k++) if (mi.GetSurfaceOverrideMaterial(k) is { } o) { mesh = mesh == mi.Mesh ? (Mesh)mesh.Duplicate() : mesh; mesh.SurfaceSetMaterial(k, o); } var mm = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = mesh, InstanceCount = at.Count }; for (int i = 0; i < at.Count; i++) mm.SetInstanceTransform(i, at[i]); _room[room].AddChild(new MultiMeshInstance3D { Multimesh = mm, MaterialOverride = mi.MaterialOverride }); } src.QueueFree();
    }
    void Crops()
    {
        var r = new Random(7); float R(float a, float b) => a + (float)r.NextDouble() * (b - a); Transform3D T3(float x, float y, float z, float s, float yaw) => new(new Basis(Vector3.Up, yaw).Scaled(Vector3.One * s), new(x, y, z));
        foreach (var (a, b) in StructureDef.GaBeds)
        {
            var l = new List<Transform3D>(); bool cab = a > 10; float dx = cab ? 0.48f : 0.42f; for (float x = -17.1f + dx / 2; x < -15; x += dx) for (float z = (float)a + 0.4f; z < b - 0.3f; z += dx) l.Add(T3(x + R(-0.06f, 0.06f), 0.58f, z + R(-0.06f, 0.06f), cab ? R(1.0f, 1.5f) : R(0.85f, 1.1f), R(0, 6.28f))); Field(West, cab ? "pl_cabbage" : "pl_wheat", l);
            l = new(); foreach (var x in new[] { 15.4f, 16.8f }) for (float z = (float)a + 0.75f; z < b - 0.5f; z += 0.92f) l.Add(T3(x, 0.6f, z, R(0.92f, 1.04f), r.Next(2) * Pi + R(-0.1f, 0.1f))); Field(East, "pl_vine", l);
        }
        foreach (var q in new[] { -1, 1 })
        {
            var l = new List<Transform3D>(); for (float x = 2.95f; x < 10.6f; x += 0.3f) for (float z = -28.85f; z < -26.7f; z += 0.3f) l.Add(T3(q * x + R(-0.03f, 0.03f), 0.22f, z + R(-0.03f, 0.03f), R(0.85f, 1.2f), R(0, 6.28f))); Field(North, "pl_rice", l);
            l = new(); foreach (var y in new[] { 0.37f, 1.02f, 1.67f }) for (int i = 0; i < 8; i++) { float x = q * (2.6f + (i + 0.5f) * 1.025f); foreach (var z in new[] { 26.97f, 27.63f, 29.1f }) if (r.NextDouble() < 0.9) l.Add(T3(x, y, z, R(0.9f, 1.25f), r.Next(2) * Pi)); } Field(South, "pl_sprout", l);
        }
    }
    void Mist(int room, Vector3 at, Vector3 box)
    {
        var g = new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.95f, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } }; var fade = new GradientTexture1D { Gradient = new Gradient { Colors = new[] { new Color("e8f0e0") with { A = 0 }, new Color("e8f0e0") with { A = 0.11f }, new Color("e8f0e0") with { A = 0 } }, Offsets = new[] { 0f, 0.3f, 1f } } };
        var m = new ParticleProcessMaterial { Direction = Vector3.Down, Spread = 25, InitialVelocityMin = 0.15f, InitialVelocityMax = 0.4f, Gravity = Vector3.Zero, ScaleMin = 1.2f, ScaleMax = 3, ColorRamp = fade, EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, AngleMin = 0, AngleMax = 360 };
        var mat = new StandardMaterial3D { AlbedoTexture = g, VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, ProximityFadeEnabled = true, ProximityFadeDistance = 0.8f, DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 0.5f, DistanceFadeMaxDistance = 3 };
        _room[room].AddChild(new GpuParticles3D { Amount = 18, Lifetime = 8, Preprocess = 8, Position = at, ProcessMaterial = m, DrawPass1 = new QuadMesh { Size = Vector2.One, Material = mat }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new(-6, -5, -7), new(12, 7, 14)) });
    }
    void Lights()
    {
        // daylight through the roofs: broad and soft, one shaft in three casting shadows
        foreach (var (room, q) in new[] { (West, -1f), (East, 1f) })
        {
            for (int i = 0; i < 6; i++) { float z = -27.5f + i * 11; Beam(room, q * 17.2f, 7.2f, z, q * 17.2f, 0, z + 0.5f, Day, 5.5f, 11, 62, i % 2 == 0, 1.4f); Omni(room, q * 18.2f, 4.6f, z, Day, 1.5f, 8.5f); }
            foreach (var (a, b) in StructureDef.GaBeds) foreach (var k in new[] { 0.28f, 0.72f }) Omni(room, q * 16.1f, 3.1f, (float)(a + (b - a) * k), Grow, 2.0f, 4.6f);
        }
        foreach (var (room, z) in new[] { (North, -28.6f), (South, 28.6f) }) { foreach (var x in new[] { -6.5f, 6.5f }) { Beam(room, x, 7.2f, z, x, 0, z + 0.4f, Day, 6, 11, 62, true, 1.4f); Omni(room, x, 3.0f, z + (room == North ? 0.8f : 0), Grow, 1.6f, 5); } Omni(room, 0, 4.4f, z, Day, 2.0f, 9); }
        foreach (var q in new[] { -1, 1 }) foreach (var y in new[] { 0.75f, 1.4f, 2.0f }) Omni(South, q * 6.7f, y, 28.3f, Grow, 0.7f, 2.6f);
        // the court: one tall pour of light through the tree, and what comes back off the walls
        Beam(Court, 3.5f, 16, -3, -1.5f, 0, 1.5f, "f3f0d0", 26, 24, 46, true, 0.9f); Beam(Court, -4, 15.5f, 4, 1, 0, -2, Day, 10, 22, 50, false); foreach (var x in new[] { -7.5f, 7.5f }) foreach (var z in new[] { -7.5f, 7.5f }) { Omni(Court, x, 7.5f, z, Day, 1.7f, 9.5f); Omni(Court, x * 1.15f, 3.4f, z * 1.15f, "ffdca8", 0.9f, 5); } Omni(Court, 0, 12.5f, 0, Day, 2.2f, 13); foreach (var (x, z) in new[] { (2.5f, 2.5f), (-2.8f, 1.5f), (0.5f, -3f) }) Omni(Court, x, 4.4f, z, "ffc878", 0.8f, 4.5f);
        foreach (var (x, z) in new[] { (-8f, -17.8f), (-4, -17.8f), (-9.8f, -21.1f), (-3.2f, -21), (-3.2f, -14.4f), (-9.6f, -14.4f) }) Omni(Seeds, x, 2.1f, z, "ffd49a", 1.5f, 5, x == -8f || z == -21);
        foreach (var (x, z) in new[] { (6f, -21.5f), (6, -16), (2.6f, -18.6f) }) Omni(Infirmary, x, 2.4f, z, "fff0cc", 1.9f, 6, z == -16); Omni(Infirmary, 10.7f, 2.4f, -19.1f, "f4ffe6", 1.0f, 4); Omni(Infirmary, 1.1f, 1.5f, -15.6f, "c4ffe0", 0.5f, 2.2f); Omni(Infirmary, 6, 2.4f, -13.6f, "fff0cc", 0.9f, 4);
        foreach (var (x, z) in StructureDef.GaTea) Omni(Tea, (float)x, 1.75f, (float)z, "ffc47a", 1.5f, 4.6f, z == 18); Omni(Tea, -9.4f, 2.5f, 20.9f, "ffc47a", 1.5f, 4.5f); Omni(Tea, -5.8f, 2.6f, 17.4f, "ffcf98", 0.9f, 6); Omni(Tea, -0.9f, 2, 18, "ffe0a8", 0.6f, 4);
        foreach (var (x, z) in new[] { (8f, 16.5f), (4, 15), (4, 20.5f), (9.6f, 20.5f) }) Omni(Credit, x, 2.1f, z, "ffdca6", 1.6f, 5.2f, x == 4f);
    }
    void Boards()
    {
        Screen(West, new(-Ix - 0.07f, 1.68f, 7.9f), -Pi / 2, 3.0f, 1.14f, 1460, 555, Jobs5); Screen(East, new(Ix + 0.07f, 1.68f, -7.9f), Pi / 2, 3.0f, 1.14f, 1040, 395, Yard); Screen(North, new(0, 1.68f, -Iz - 0.07f), Pi, 3.0f, 1.14f, 1500, 570, Berths_);
        Screen(Seeds, new(-10.3f, 2.0f, -12.43f), Pi, 1.3f, 1.69f, 680, 884, p => Board(p, 0)); Screen(Seeds, new(-3.4f, 2.0f, -12.43f), Pi, 1.3f, 1.69f, 680, 884, p => Board(p, 1));
        Screen(West, new(-Ix - 0.04f, 3.0f, -4.2f), -Pi / 2, 2.6f, 1.3f, 1640, 820, Movements); Screen(East, new(Ix + 0.04f, 3.0f, 10.6f), Pi / 2, 2.6f, 1.3f, 1640, 820, Movements); Gates(West, 3.98f, 3.2f, 0.62f, 2.9f, 3.0f, b => Hall(b.Turn));
    }
    /// <summary>The hall that bays facing this way open from.</summary>
    static int Hall(int turn) => turn switch { 0 => West, 2 => East, 3 => North, _ => South };
    static Texture2D Painted(string t, int w, int h, string col) => Art.Bake($"gard{t}{w}{h}{col}", w, h, p => { int s = Pen.Fit(Type.Serif, t, w - 30, (int)(h * 0.9f), 4); p.T(Type.Serif, t, w / 2f, h / 2f + s * 0.31f, s, new(col), 0, 4); });
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi; const string ink = "eef0da", green = "14301e";
        Set(West, Painted("Contracts", 900, 110, ink), -Ix - 0.815f, 2.45f, 7.9f, r, 2.4f, 0.29f, 0.15f, 0.5f); Set(East, Painted("Shipyard", 900, 110, "8c1d14"), Ix + 0.815f, 2.45f, -7.9f, l, 2.4f, 0.29f, 0.15f, 0.3f); Set(North, Painted("Berth desk", 900, 110, green), 0, 2.45f, -Iz - 0.815f, b, 2.4f, 0.29f, 0.15f, 0.3f);
        // lettering on the limewash over each door
        foreach (var (x, n) in new[] { (-6f, "Seed library"), (6f, "Infirmary") }) Set(North, Painted(n, 1000, 160, green), x, 3.1f, -Iz - 0.035f, b, 3.0f, 0.48f, 0.08f); foreach (var (x, n) in new[] { (-6f, "The Long Steep"), (6f, "Credit") }) Set(South, Painted(n, 1000, 160, green), x, 3.1f, Iz + 0.035f, f, 3.0f, 0.48f, 0.08f);
        Set(Court, Painted("Seed library", 1000, 160, green), -6, 3.1f, -C + 0.035f, f, 3.0f, 0.48f, 0.08f); Set(Court, Painted("The Long Steep", 1000, 160, green), -6, 3.1f, C - 0.035f, b, 3.0f, 0.48f, 0.08f); foreach (var (room, q) in new[] { (West, -1f), (East, 1f) }) { Set(room, Painted("The Court", 1000, 160, green), q * (Ix + 0.035f), 3.85f, 0, -q * -l, 3.4f, 0.54f, 0.08f); foreach (var z in new[] { -28.6f, 28.6f }) Set(room, Painted(z < 0 ? "Rice hall" : "Nursery", 1000, 160, green), q * (Ix + 0.035f), 4.98f, z, q * l, 2.4f, 0.38f, 0.08f); Set(room, Art.StationId(Site, true), q * (Ix + 0.035f), 3.6f, q * 12, q * l, 4.2f, 0.98f, 0.35f); }
        foreach (var (room, x, z, yaw, i) in new[] { (West, -Ix - 0.035f, -12f, r, 0), (East, Ix + 0.035f, 2.9f, l, 1), (North, -2.9f, -Iz - 0.035f, b, 2), (South, 2.9f, Iz + 0.035f, f, 3) }) Set(room, Poster(i), x, 1.85f, z, yaw, 1.1f, 1.65f, 0.35f, 0.05f);
        Way(North, new(0, 3.5f, -25.6f), b, ("leaf", "SEEDS AND CROPS", "right"), ("med", "INFIRMARY", "left")); Way(South, new(0, 3.5f, 25.6f), f, ("glass", "TEA HOUSE", "left"), ("coin", "CREDIT", "right")); Way(West, new(-13.7f, 3.5f, -12.6f), f, ("dock", "BAY 01", "right"), ("dock", "BAY 05", "left")); Way(East, new(13.7f, 3.5f, 12.6f), b, ("dock", "BAY 04", "right"), ("dock", "BAY 06", "left"));
        Set(Infirmary, Art.Logo("Saint Clair Biomedical", 200, 5), 10.6f, 2.5f, -12.43f, b, 2.2f, 0.44f, 0.1f, 0.15f); Set(Infirmary, Art.Caution("ASK BEFORE YOU CHEW", "Some of it is for burns.", "leaf"), 11.965f, 1.9f, -15.2f, r, 1.2f, 0.67f, 0.15f);
        Set(Tea, Painted("The Long Steep", 1200, 180, "e6cf9c"), -9.6f, 2.95f, 23.35f, b, 3.2f, 0.48f, 0.1f, 0.5f); Set(Tea, Menu(), -11.965f, 1.9f, 17.6f, l, 1.2f, 1.5f, 0.1f, 0.15f); Set(Credit, Art.Logo(Site.Companies[0], 200, 4.4f, true), 8, 2.65f, 12.45f, f, 2.6f, 0.59f, 0.1f, 0.2f); Set(Credit, Art.Poster(3), 2.6f, 1.95f, 12.44f, f, 0.95f, 1.42f, 0.15f);
        Set(Seeds, Art.Plate("EVERYTHING HERE GROWS", "24402f", "eef0da", null, 512), -6, 2.75f, -23.36f, f, 2.2f, 0.31f, 0.1f);
    }
    static Texture2D Menu() => Art.Bake("steepmenu", 640, 800, p => { p.R(0, 0, 640, 800, new("e9dfc2")); p.T(Type.Serif, "Teas", 320, 110, 90, new("24402f"), 0, 4); int i = 0; foreach (var (a, c) in new[] { ("Smoke leaf", "2"), ("Rice and salt", "2"), ("Fig skin", "3"), ("Court mint", "3"), ("The long one", "5"), ("Cake, when asked", "4") }) { float y = 220 + i++ * 88; p.T(Type.Text, a, 60, y, 50, new("2c4636")); p.T(Type.Bold, c, 580, y, 52, new("8a5a20"), 1); p.R(60, y + 20, 520, 2, new(new Color("24402f"), 0.3f)); } });
    void Way(int room, Vector3 at, float yaw, params (string, string, string)[] rows) { float w = 2.4f, h = w * 160 / 1024 * rows.Length; var t = Art.Way(Tint, rows); var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), at) }; k.Box(new(0, 0, -0.035f), new(w + 0.08f, h + 0.08f, 0.06f), Models.Mat("paint_fern")); foreach (var q in new[] { -1.0f, 1.0f }) k.Cyl(new(q, h / 2, -0.03f), new(q, 7.0f - at.Y, -0.03f), 0.012f, Models.Mat("iron_white")); k.Build(_room[room]); Set(room, t, at.X, at.Y, at.Z, yaw, w, h, 0.05f, 0.8f); }

    protected override DockStyle Docks() => new("gard_bay", "f4f0dc", "a8b09a", 1.0f, "gard_shutter", Signs: b =>
    {
        const float l = Pi / 2, r = -Pi / 2; b.Sign(Art.StationId(Site, true), 4.8f, 5.6f, -15.955f, 0, 8.5f, 1.98f, 0.4f, 0.05f); b.Sign(Number(b.I + 1, "2c4636"), -11.94f, 7.0f, -10.5f, l, 4.6f, 4.6f, 0.4f); b.Sign(Number(b.I + 1, "2c4636"), -2.6f, 5.4f, 15.955f, Pi, 2.8f, 2.8f, 0.4f);
        b.Plaque(Art.Way(Tint, ("leaf", b.I switch { 0 or 1 => "GRAIN HALL", 2 or 3 => "VINE HALL", 4 => "RICE HALL", _ => "NURSERY" }, "up")), 15.82f, 3.72f, 0, r, 3.4f, 0.53f, 1.1f); b.Sign(Art.Caution("CLEAN YOUR BOOTS", "Blight travels on soles.", "leaf"), 15.955f, 1.9f, -10.6f, r, 1.5f, 0.84f, 0.3f); b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, l, 1.8f, 1.01f, 0.35f); b.Sign(Art.Plate("BERTH CONTROL", "23402f", "eef0da", null, 512), -9.58f, 2.65f, -0.4f, l, 1.5f, 0.21f, 0.2f);
        b.Sign(Poster(b.I + 2), 15.955f, 1.95f, 11.9f, r, 1.4f, 2.1f, 0.4f, 0.1f);
    });
    protected override void Outside()
    {
        Models.Make("gard_out", _out); foreach (var x in new[] { -54f, 54f }) foreach (var z in new[] { -33f, 33f }) Beacons((new(x, 15.6f, z), "ff3018")); Beacons((new(0, -62.5f, 0), "ff3018"), (new(0, 25.4f, 0), "9fe07a")); for (int k = 0; k < 8; k++) { float a = Mathf.Tau * (k + 0.5f) / 8; Beacons((new(Mathf.Cos(a) * 127, -29, Mathf.Sin(a) * 127), k % 2 == 0 ? "ff3018" : "9fe07a")); }
        foreach (var (x, z, yaw) in new[] { (0f, 65.55f, 0f), (0, -65.55f, Pi), (54.55f, 0, Pi / 2), (-54.55f, 0, -Pi / 2) }) Art.Put(_out, Art.StationId(Site, true), new(x, 4, z), yaw, 26, 6.07f, 0.3f, 0.5f); foreach (var b in D.Berths) Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(b) + 1:00}", Tint), b.Place(new D3(13.4 + 0.9, 17.4, 1)).V(), -Pi / 2 + b.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f);
        foreach (var x in new[] { -17f, 17f }) foreach (var z in new[] { -24f, 0, 24f }) _out.AddChild(new OmniLight3D { Position = new(x, 13, z), LightColor = new("cfe8c0"), LightEnergy = 4, OmniRange = 16, LightSpecular = 0 }); _out.AddChild(new OmniLight3D { Position = new(0, 22, 0), LightColor = new("d8f0c4"), LightEnergy = 9, OmniRange = 30, LightSpecular = 0 }); _out.AddChild(new OmniLight3D { Position = new(0, -22, 0), LightColor = new("f0ecd0"), LightEnergy = 12, OmniRange = 46, LightSpecular = 0.3f });
        foreach (var (x, z) in new[] { (70f, 80f), (-70, -80) }) { var s = new SpotLight3D { SpotRange = 170, SpotAngle = 40, LightEnergy = 26, LightColor = new("f2f0da"), SpotAttenuation = 0.6f }; _out.AddChild(s); s.LookAtFromPosition(new(x, 40, z), Vector3.Zero, Vector3.Up); }
    }
    protected override void See(Vector3 e, int at, bool[] see)
    {
        if (at > Court) { if (at >= _room.Length) { var b = Bays[at - _room.Length].B; see[Hall(b.Turn)] = true; } return; }
        if (at < 0) { for (int i = 0; i <= Court; i++) see[i] = true; return; }
        if (at is West or East) { see[North] |= e.Z < 12; see[South] |= e.Z > -12; see[Court] = Mathf.Abs(e.Z) < 26; see[West + East - at] = Mathf.Abs(e.Z) < 5 || Mathf.Abs(e.Z) > 22; }
        else if (at is North or South) see[West] = see[East] = true; else see[West] = see[East] = true;
    }
    protected override bool BaySeen(BayView b, Vector3 eye, int room)
    {
        if (room == b.B.Room) return true; if (room != Hall(b.B.Turn)) return false; var q = b.B.Bay(new D3(eye.X, eye.Y, eye.Z)); double x = q.X - 16.4, z = Math.Abs(q.Z); return x < 10 && z < 8.5 + x * 2.5;
    }
}
