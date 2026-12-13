using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Works: rooms from art/works.py. Three Kestrels on the line, welders at the middle one, two cranes travelling over all of it.</summary>
public partial class WorksView : HallView
{
    const int Hall = 0, Mess = 1, Draw = 2, Sick = 3, Credit = 4; const float X = (float)StructureDef.WkX, Z = (float)StructureDef.WkZ, Low = (float)StructureDef.WkLow, Keel = (float)StructureDef.WkHull, Rail = 9.32f;
    readonly Node3D[] _crane = new Node3D[2], _trolley = new Node3D[2]; readonly List<(Node3D turn, Node3D upper, Node3D fore, OmniLight3D arc, GpuParticles3D sparks, float side)> _weld = new();
    public override float Haze => 0.005f;
    protected override string[] Rooms => new[] { "works_hall", "works_mess", "works_draw", "works_sick", "works_credit" };
    protected override (string, float, Vector3) Bounce(int i) { var c = D.Rooms[i].Box.Center.V() with { Y = 1.8f }; return i switch { Hall => ("a9b8c2", 0.6f, new(0, 3, 18.5f)), Mess => ("e6dccb", 0.32f, c), Draw => ("d8dcd8", 0.34f, c), Sick => ("d5e4e4", 0.34f, c), _ => ("c8bca8", 0.6f, c) }; }
    static Node3D Under(Node3D child, Node3D to, Vector3 by) { child.GetParent().RemoveChild(child); child.Owner = null; to.AddChild(child); child.Position = by; return child; }
    protected override void Furnish()
    {
        (Night, Bar_, Row_, Rule, Cream, Amber) = (new("080c0f"), new("22303a"), new("121a20"), new("d2602a"), new("e6ecee"), new("ff9a4a")); (Frame_, Edge, NumberInk) = ("paint_slate", "paint_signal", "e6ecee");
        Lights(); Boards(); Signs(); for (int i = 0; i < 4; i++) Door(i, "works_leaf"); foreach (var q in new[] { -1f, 1f }) foreach (var z in new[] { -18.5f, 18.5f }) Arm(Hall, q * (X - 0.1f), 3.9f, z, q * Pi / 2);
        // the line: ribs, then plates, then a ship
        var line = StructureDef.WkLine; Models.Make("works_hull1", _room[Hall]).Position = new(0, Keel, (float)line[0]); Models.Make("works_hull2", _room[Hall]).Position = new(0, Keel, (float)line[1]); var done = Models.Make("hull", _room[Hall]); done.Position = new(0, Keel, (float)line[2]); ShipView.Canopy(done);
        for (int i = 0; i < 2; i++) { _crane[i] = Models.Make("works_crane" + i, _room[Hall]); _trolley[i] = Models.Part(_crane[i], "trolley"); Under(Models.Part(_crane[i], "hook"), _trolley[i], new(0, -1.2f, 0)); }
        foreach (var (x, z) in StructureDef.WkRobots)
        {
            var n = Models.Make("works_robot", _room[Hall]); n.Position = new((float)x, Low, (float)z); var t = Models.Part(n, "turn"); var u = Under(Models.Part(n, "upper"), t, new(0, 0.56f, 0.1f)); var f = Under(Models.Part(n, "fore"), u, new(0, 1.6f, 0));
            var l = new OmniLight3D { Position = new(0, -0.05f, 1.8f), LightColor = new("a8d4ff"), OmniRange = 7, LightEnergy = 0, LightSpecular = 0.3f }; f.AddChild(l); var m = new ParticleProcessMaterial { Direction = Vector3.Down, Spread = 70, InitialVelocityMin = 0.8f, InitialVelocityMax = 2.6f, Gravity = new(0, -7, 0), ScaleMin = 0.5f, ScaleMax = 1.3f };
            var p = new GpuParticles3D { Amount = 40, Lifetime = 0.8f, Position = l.Position, ProcessMaterial = m, DrawPass1 = new BoxMesh { Size = new(0.012f, 0.05f, 0.012f), Material = Mats.Glow("ffc070", 6) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new(-4, -5, -4), new(8, 8, 8)), TransformAlign = GpuParticles3D.TransformAlignEnum.YToVelocity, LocalCoords = false, Emitting = false }; f.AddChild(p); _weld.Add((t, u, f, l, p, x < 0 ? 1 : -1));
        }
    }
    void Lights()
    {
        const string day = "dcebf8", tube = "eef4ff";
        foreach (var z in new[] { -45f, -27, -9, 9, 27, 45 }) { Beam(Hall, 0, 12.6f, z + 4, 0, Low, z - 2, day, 13, 24, 52, true, 0.8f); foreach (var q in new[] { -1f, 1f }) { Omni(Hall, q * 13.9f, 3.9f, z, tube, 2.6f, 11); Omni(Hall, q * 8.5f, Low + 3.4f, z, day, 1.5f, 10); } }
        foreach (var z in new[] { 24f, 31, 38 }) foreach (var q in new[] { -1f, 1f }) Omni(Hall, q * 5.2f, -0.5f, z, tube, 1.6f, 7);
        foreach (var x in TablesX) { Omni(Mess, x, 3.0f, -59.3f, "fff0d8", 1.5f, 6, x == TablesX[1]); Omni(Mess, x, 3.0f, -56, "fff0d8", 0.8f, 4.5f); } Omni(Mess, -10, 2.2f, -65.2f, "ffd8a0", 1.1f, 5);
        foreach (var x in new[] { 4.5f, 9, 13.5f }) { Omni(Draw, x, 3.0f, -62.9f, tube, 2.2f, 7, x == 9); Omni(Draw, x, 3.0f, -57.5f, tube, 1.9f, 6.5f); }
        foreach (var x in new[] { -13.6f, -10.2f, -6.8f }) Omni(Sick, x, 2.7f, 59.4f, "eef8ff", 1.5f, 6.5f, x == -10.2f); Omni(Sick, -10.8f, 2.6f, 63, "eef8ff", 0.9f, 4);
        Omni(Credit, 9.5f, 2.7f, 59, "ffe2b8", 3.6f, 8, true); Omni(Credit, 14.4f, 2.7f, 57.6f, "ffe2b8", 2.6f, 7); Omni(Credit, 9.5f, 2.7f, 62.8f, "ffe2b8", 2.0f, 6); Omni(Credit, 5.4f, 2.7f, 57, "ffe2b8", 2.0f, 6);
    }
    static readonly float[] TablesX = StructureDef.WkTables.Select(x => (float)x).ToArray();
    void Boards()
    {
        const float l = Pi / 2, r = -Pi / 2, d = X - 0.13f; Screen(Hall, new(-d, 1.62f, 23.1f), l, 3.0f, 1.14f, 1040, 395, Prices); Screen(Hall, new(-d, 1.62f, 13.9f), l, 3.0f, 1.14f, 1600, 608, Jobs5); Screen(Hall, new(d, 1.62f, -23.1f), r, 3.0f, 1.14f, 1168, 444, Yard); Screen(Hall, new(d, 1.62f, -13.9f), r, 3.0f, 1.14f, 1500, 570, Berths_);
        Screen(Hall, new(0, 7.2f, -Z + 0.6f), 0, 6.4f, 3.2f, 1640, 820, Movements); Screen(Hall, new(0, 7.2f, Z - 0.6f), Pi, 6.4f, 3.2f, 1640, 820, Movements); Gates(Hall, 3.95f, 3.7f, 0.62f, 2.85f, 3.0f);
    }
    void Prices(Pen p) { Head(p, "PRICES", "PAY / ASK"); var s = St; int i = 0; foreach (var g in s.Target.Keys.Where(x => Items.Get(x).Bulk >= 3).OrderBy(x => Items.Get(x).Name).Take(10)) { float x = i % 2 * p.W / 2, y = 102 + i++ / 2 * 58; p.Tex(ItemArt.Icon(g), x + 10, y + 3, 50, 50); p.T(Type.Bold, Items.Get(g).Name, x + 70, y + 41, Pen.Fit(Type.Bold, Items.Get(g).Name, 220, 36), Cream); p.T(Type.Bold, $"{s.Bid(g)}", x + 400, y + 42, 40, Amber, 1); p.T(Type.Bold, $"{s.Ask(g)}", x + 505, y + 42, 40, new Color(Amber, 0.7f), 1); } }
    static Texture2D Stencil(string t, int w, int h, string col) => Art.Bake($"wkst{t}{w}{h}{col}", w, h, p => { int s = Pen.Fit(Type.Block, t, w - 30, (int)(h * 0.9f), 6); p.T(Type.Block, t, w / 2f, h / 2f + s * 0.34f, s, new(col), 0, 6); });
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2; const string ink = "e6ecee"; float d = X - 0.925f;
        foreach (var (t, x, z, yaw, bg) in new[] { ("PARTS AND METAL", -d, 23.1f, l, "b54d18"), ("CONTRACTS", -d, 13.9f, l, "2c3940"), ("SHIPYARD", d, -23.1f, r, "7a1d14"), ("BERTH DESK", d, -13.9f, r, "2c3940") }) Set(Hall, Art.Plate(t, bg, ink, null, 720, 120), x, 2.41f, z, yaw, 2.0f, 0.33f, 0.25f, 0.7f);
        foreach (var (t, x, z, yaw) in new[] { ("MESS", -14f, -Z + 0.1f, 0f), ("DRAWING OFFICE", 14, -Z + 0.1f, 0), ("SICK BAY", -14, Z - 0.1f, Pi), ("CREDIT OFFICE", 14, Z - 0.1f, Pi) }) Set(Hall, Stencil(t, 1000, 180, ink), x, 4.0f, z, yaw, 2.8f, 0.5f, 0.35f, 0.5f);
        foreach (var q in new[] { -1f, 1f }) { Set(Hall, Art.StationId(Site), 0, 11, q * (Z - 0.06f), q > 0 ? Pi : 0, 9, 2.1f, 0.5f, 0.2f); for (int i = 0; i < 3; i++) Set(Hall, Stencil($"SECTION {i + 1}", 1200, 200, "c2531a"), q * (X - 0.04f), Low + 3.2f, (float)StructureDef.WkLine[i], -q * Pi / 2, 5, 0.83f, 0.5f); foreach (var z in new[] { -28f, 9.6f, 27 }) Set(Hall, Poster((int)Mathf.Abs(z) + (q > 0 ? 1 : 0)), q * (X - 0.04f), 2.1f, z, -q * Pi / 2, 1.2f, 1.8f, 0.3f, 0.15f); }
        Set(Mess, Art.Poster(4), -2.04f, 2.0f, -58, r, 1.1f, 1.65f, 0.3f); Set(Draw, Art.Logo("Tessaract Shipworks", 256, 4.2f, true), 9.3f, 2.6f, -66.35f, 0, 4, 0.95f, 0.2f, 0.2f); Set(Sick, Art.Logo("Saint Clair Biomedical", 200, 5), -11, 2.6f, 64.35f, Pi, 3, 0.6f, 0.1f, 0.2f); Set(Credit, Art.Logo(Site.Companies[0], 200, 4.4f, true), 9.5f, 2.7f, 64.35f, Pi, 2.4f, 0.55f, 0.15f, 0.2f);
    }
    protected override DockStyle Docks() => new("works_bay", "e6eef6", "9aa8b2", 0.95f, "works_shutter", Signs: b =>
    {
        b.Sign(Art.StationId(Site), 0.3f, 7.4f, 15.9f, Pi, 8.5f, 1.98f, 0.5f, 0.2f); b.Sign(Number(b.I + 1, "c2531a"), -8.9f, 6.2f, -15.9f, 0, 4, 4, 0.5f, 0.1f); b.Plaque(Art.Way(Tint, ("walk", "ASSEMBLY HALL", "up")), 15.82f, 3.72f, 0, -Pi / 2, 3.4f, 0.53f, 1.1f);
        b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, Pi / 2, 1.8f, 1.01f, 0.35f); foreach (var z in new[] { -11.9f, 11.9f }) b.Sign(Poster(b.I + (z > 0 ? 3 : 0)), 15.955f, 1.95f, z, -Pi / 2, 1.4f, 2.1f, 0.4f, 0.15f);
    });
    protected override void Outside()
    {
        Models.Make("works_out", _out); Beacons((new(0, -44, 0), "ff3018"), (new(-17, 24, 156), "ff3018"), (new(17, 24, 156), "ff3018"), (new(-17, 24, 66), "ff3018"), (new(17, 24, 66), "ff3018"));
        foreach (var q in new[] { -1f, 1f }) Art.Put(_out, Art.StationId(Site), new(0, 4.8f, q * 67.4f), q > 0 ? 0 : Pi, 12, 2.8f, 0.3f, 1.6f); foreach (var b in D.Berths) Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(b) + 1:00}", Tint), b.Place(new D3(14.3, 17.4, 1)).V(), -Pi / 2 + b.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f);
        foreach (var q in new[] { -1f, 1f }) foreach (var z in new[] { 79f, 123 }) { var s = new SpotLight3D { SpotRange = 60, SpotAngle = 50, LightEnergy = 22, LightColor = new("dcebff"), SpotAttenuation = 0.6f }; _out.AddChild(s); s.LookAtFromPosition(new(q * 14.5f, 17, z), new(0, 0, z + 8), Vector3.Up); }
    }
    protected override void See(Vector3 e, int at, bool[] see) { if (at is < 0 or > Draw) { if (at > Credit || at < 0) see[Hall] = true; } else if (at != Hall) see[Hall] = true; if (at == Hall && e.Z < -18) see[Mess] = see[Draw] = true; }
    protected override bool BaySeen(BayView b, Vector3 eye, int room) { if (room == b.B.Room) return true; var q = b.B.Bay(new D3(eye.X, eye.Y, eye.Z)); double x = q.X - 16.4; return room == Hall && eye.Y > -1 && Math.Abs(q.Z) < 8.5 + x * 0.9; }
    protected override void Motion(float dt, Player p, bool near, Vector3 eye)
    {
        if (!_seen[Hall]) return; float c = (float)(Clock_ % 100000); for (int i = 0; i < 2; i++) { _crane[i].Position = new(0, Rail, i == 0 ? 27 + 14 * Mathf.Sin(c * 0.035f) : -27 + 14 * Mathf.Sin(c * 0.028f + 2)); _trolley[i].Position = new(4.5f * Mathf.Sin(c * 0.05f + i * 2), 0, 0); }
        for (int i = 0; i < _weld.Count; i++)
        {
            var (t, u, f, l, s, side) = _weld[i]; float a = c * 0.22f + i * 1.7f; bool on = Mathf.PosMod(a, 5) < 3.2f; t.Rotation = new(0, side * Pi / 2 + 0.35f * Mathf.Sin(a), 0); u.Rotation = new(on ? 0.45f : 0.15f, 0, 0); f.Rotation = new(-0.2f + 0.2f * Mathf.Sin(a * 1.3f), 0, 0); l.LightEnergy = on ? 3 + 2.5f * Mathf.Sin(T * 61 + i) * Mathf.Sin(T * 37) : 0; if (s.Emitting != on) s.Emitting = on;
        }
    }
}
