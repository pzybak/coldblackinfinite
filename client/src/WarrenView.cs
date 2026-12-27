using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Warren: rooms from art/warren.py. Nobody planned the lighting; it is whatever the shops hung out, over floors that never dry.</summary>
public partial class WarrenView : HallView
{
    const int Well = 0, East = 1, West = 2, North = 3, South = 4, AE = 5, AW = 6, AN = 7, AS = 8, Noodle = 9, Clinic = 10, Pawn = 11, Repair = 12, Flat = 13, Cages = 14; const float G1 = (float)StructureDef.WaG1, G2 = (float)StructureDef.WaG2, L = (float)StructureDef.WaLane, OX = (float)StructureDef.WaX, OZ = (float)StructureDef.WaZ, WX = (float)StructureDef.WaWX, WZ = (float)StructureDef.WaWZ;
    const string Rose = "ff3f86", Teal = "29e0d0", Gold = "ffb13a", Red = "ff3a26", Blue = "4f8cff", Lime = "a8ff5a", Violet = "a35cff", Tubes = "dcffe9", Sodium = "ffab4a"; readonly List<(OmniLight3D l, float e, float ph, float k)> _buzz = new(); readonly List<(Box b, int a, int c)> _gap = new();
    public override float Haze => 0.016f; public override bool Wet => true;
    protected override string[] Rooms => new[] { "warr_well", "warr_east", "warr_west", "warr_north", "warr_south", "warr_ae", "warr_aw", "warr_an", "warr_as", "warr_noodle", "warr_clinic", "warr_pawn", "warr_repair", "warr_home", "warr_cages" };
    protected override float Gloss(int room) => room <= AS ? 0.18f : 0;
    protected override (string, float, Vector3) Bounce(int i) { var c = D.Rooms[i].Box.Center.V(); float y = (float)D.Rooms[i].Box.Min.Y + 1.6f; return i switch { Well => ("6f8a92", 0.3f, new(1, 2.2f, -4)), East => ("8a6f86", 0.24f, c with { Y = 2.2f }), West => ("6a8a80", 0.24f, c with { Y = 2.2f }), North => ("7a8078", 0.2f, c with { Y = 2 }), South => ("8a7460", 0.2f, c with { Y = 2 }), <= AS => ("7f8f84", 0.2f, c with { Y = y }), Noodle => ("d8b080", 0.3f, new(10, 1.6f, 3.2f)), Clinic => ("bfd8cc", 0.32f, c with { Y = y }), Pawn => ("a8a070", 0.26f, new(-11.2f, 1.6f, 17)), Repair => ("a8b0a0", 0.28f, new(9.6f, 1.7f, -19)), Flat => ("d0b088", 0.3f, new(9.4f, y, 4.8f)), _ => ("8a9a90", 0.2f, c with { Y = y }) }; }
    protected override void Furnish()
    {
        (Night, Bar_, Row_, Rule, Cream, Amber) = (new("07080c"), new("4a0e14"), new("150d14"), new("ff3f86"), new("f4ead6"), new("ffc04a")); (Frame_, Edge, NumberInk) = ("plate", "paint_lacquer", "ffd08a");
        foreach (int i in new[] { 14, 15, 17, 18 }) Door(i, "warr_leaf"); for (int i = 0; i < 14; i++) Gap(D.Doors[i].Box, D.Doors[i].A, D.Doors[i].B); Gap(D.Doors[16].Box, 1, Repair); Gap(Box.Of(12.6, 13, 1.05, 2.3, 6, 8.6), Noodle, East); Gap(Box.Of(12.6, 13, 4.3, 5.4, 5.2, 7), Flat, East);
        Lights(); Boards(); Signs(); Air(); Arm(Well, 5.3f, 3.1f, -11.4f, Pi); Arm(Pawn, -10.6f, 2.5f, 20.4f, 0); Arm(East, 13.2f, 3.2f, 16.4f, -Pi / 2); Arm(West, -13.2f, 3.2f, -17.4f, Pi / 2);
    }
    protected override IEnumerable<Box> Openings => new[] { Box.Of(12.6, 13, 1.05, 2.3, 6, 8.6), Box.Of(12.6, 13, 4.3, 5.4, 5.2, 7) };
    void Gap(Box b, int a, int c) => _gap.Add((b, a, c));
    OmniLight3D Glow(int room, float x, float y, float z, string c, float e, float r, float flick = 0) { Omni(room, x, y, z, c, e, r); var l = (OmniLight3D)_room[room].GetChild(_room[room].GetChildCount() - 1); if (flick > 0) _buzz.Add((l, l.LightEnergy, x * 2.1f + z * 0.7f, flick)); return l; }

    // ---------------------------------------------------------------- light
    void Lights()
    {
        // the well: a little grey from the lamps in its roof, then whatever the galleries burn
        foreach (var (x, z) in new[] { (-2.6f, -7f), (2.6f, 0f), (-2.6f, 7f) }) Beam(Well, x, 28, z, x * 0.7f, 0, z, "8fb4c8", 15, 34, 20, z == 0, 0.8f);
        foreach (var (x, y, z, c, e) in new[] { (-5.9f, 2.9f, -8.5f, Tubes, 1.5f), (5.9f, 2.9f, -8.8f, Gold, 1.7f), (-5.9f, 2.9f, 1f, Teal, 1.5f), (5.9f, 2.9f, 0.4f, Tubes, 1.4f), (5.9f, 2.9f, 6.4f, Gold, 1.6f), (-3.4f, 2.9f, 11.2f, Rose, 1.4f), (2.6f, 2.9f, -11.2f, Tubes, 1.3f), (-5.9f, 6.2f, -6f, Gold, 1.5f), (5.9f, 6.2f, -9f, Tubes, 1.3f), (-5.9f, 6.2f, 4f, Rose, 1.3f), (5.9f, 6.2f, 6.5f, Gold, 1.5f), (0, 6f, 11f, Teal, 1.2f), (0, 6f, -11f, Gold, 1.3f) }) Glow(Well, x, y, z, c, e, 5.5f);
        foreach (var (x, y, z, c, e) in new[] { (-4.4f, 10.4f, -6f, Rose, 2.8f), (4.4f, 11.5f, 5f, Teal, 2.8f), (-4.4f, 14.5f, 5f, Gold, 2.6f), (4.4f, 16f, -5f, Rose, 2.4f), (0f, 20f, 8f, Blue, 2.6f), (0f, 24f, -6f, Teal, 2.4f) }) Glow(Well, x, y, z, c, e, 9);
        foreach (var (x, z) in new[] { (-1.5f, 1.7f), (1.5f, 1.7f) }) Glow(Well, x, 2.2f, z, "ff4a22", 1.6f, 4.5f); Glow(Well, 0, 1.25f, 1.6f, "ff9a3a", 1.1f, 2.8f, 0.25f); Glow(Well, 0, 1.9f, 7.1f, "ffd0a0", 1.2f, 4.5f); Glow(Well, -2.9f, 2.5f, -7, "fff0cf", 1.6f, 4); Glow(Well, 4, 2.5f, 9.4f, Tubes, 1.0f, 3.8f);
        // lanes: sodium lamps, tubes under the awnings
        foreach (var z in new[] { -22.6f, -11, -1.4f, 9.4f, 18.2f }) foreach (var q in new[] { -1f, 1f }) Glow(q > 0 ? East : West, q * 14.35f, 3.7f, z, Sodium, 2.5f, 7.5f, z == -11 ? 0.8f : 0);
        foreach (var (z, x) in new[] { (-14.6f, 14f), (-7.8f, 14), (21.5f, 14), (-4.3f, 17), (4, 17) }) Glow(East, x, 2.2f, z, Tubes, 1.4f, 4.2f); foreach (var (z, x) in new[] { (8.4f, 14f), (-3.8f, 17), (-21.4f, 14.2f) }) Glow(West, -x, 2.2f, z, Tubes, 1.4f, 4.2f); Glow(East, 14.1f, 2.1f, 12.5f, "ffe0b0", 1.5f, 4); Glow(West, -14.1f, 2.1f, -13.5f, "ffe0b0", 1.5f, 4); Glow(East, 13.7f, 1.9f, 7.3f, Gold, 1.6f, 4.5f);
        foreach (var x in new[] { -8f, 0.4f, 8f }) { Glow(North, x, 3.8f, -27.5f, Tubes, 2.0f, 7, x > 1 ? 0.7f : 0); Glow(South, x, 3.8f, 27.5f, x < 0 ? Sodium : Tubes, 2.0f, 7); } Glow(North, 11.3f, 1.6f, -28.6f, Teal, 1.1f, 3.6f); Glow(South, 11.3f, 2.2f, 28.6f, Tubes, 1.3f, 4); Glow(South, -8.5f, 2.2f, 26, Tubes, 1.3f, 4); Glow(North, -15.5f, 3.4f, -27.5f, Rose, 1.4f, 6); Glow(South, 15.5f, 3.4f, 27.5f, Rose, 1.4f, 6); Glow(South, -15.5f, 3.4f, 27.5f, Teal, 1.2f, 6); Glow(North, 15.5f, 3.4f, -27.5f, Sodium, 1.5f, 6);
        // alleys
        Glow(AE, 10, 2.45f, -4.1f, "c8ffd8", 1.5f, 4.6f, 0.5f); Glow(AW, -10, 2.45f, 4.1f, "ffe0a8", 1.5f, 4.6f); foreach (var (z, c, f) in new[] { (-22.6f, Tubes, 0f), (-18.5f, "c8ffd8", 0.7f), (-14.4f, Sodium, 0f) }) Glow(AN, -2.1f, 2.5f, z, c, 1.3f, 4.2f, f); foreach (var (z, c, f) in new[] { (14.4f, Rose, 0f), (18.5f, Tubes, 0.6f), (22.6f, "c8ffd8", 0f) }) Glow(AS, 2.1f, 2.5f, z, c, 1.3f, 4.2f, f);
        // rooms
        foreach (var x in new[] { 8.6f, 11.4f }) Omni(Noodle, x, 2.1f, 5.3f, "ff7038", 1.0f, 3.2f); Omni(Noodle, 10, 1.75f, 8.1f, "fff0d0", 2.0f, 5, true); Omni(Noodle, 10, 2.6f, 2.6f, "ffd8a0", 1.8f, 5); Omni(Noodle, 9.8f, 1.9f, 1.5f, "58c8ff", 0.6f, 2.4f);
        Omni(Clinic, -10, 2.4f, -7.2f, "eafff6", 2.2f, 5, true); Omni(Clinic, -10, 2.4f, -4, "eafff6", 1.9f, 5); Omni(Clinic, -10, 1.8f, -6.3f, "eafff6", 1.0f, 2); Omni(Pawn, -11.3f, 2.4f, 15.2f, "d8ffd8", 1.5f, 4.5f); Omni(Pawn, -11.3f, 2.4f, 18.8f, "d8ffd8", 1.5f, 4.5f, true); Omni(Pawn, -8.2f, 2.05f, 15.2f, "ffce88", 1.6f, 4); Omni(Pawn, -8.2f, 2.05f, 18.8f, "ffce88", 1.6f, 4);
        foreach (var z in new[] { -20.6f, -17 }) foreach (var x in new[] { 5.4f, 10.4f }) Omni(Repair, x, 2.75f, z, "eefff4", 1.9f, 5.5f, x > 6 && z < -18); foreach (var (x, z) in new[] { (7.4f, -22.6f), (9.2f, -22.6f), (7.4f, -15f), (9.2f, -15f) }) Omni(Repair, x, 1.5f, z, "ffc070", 0.7f, 2);
        Omni(Flat, 10.1f, G1 + 2.1f, 5.6f, "ffe2b4", 2.2f, 5, true); Omni(Flat, 11.8f, G1 + 1, 3.7f, "6aa8ff", 0.8f, 2.4f); Omni(Flat, 7.8f, G1 + 1.6f, 6.5f, "ff8a3a", 0.5f, 1.6f); Glow(Cages, -10, G2 + 2.1f, -4, "c8ffd8", 2.2f, 5f, 0.5f); Glow(Cages, -10, G2 + 2.1f, 2, "ffe0a8", 2.0f, 5f);
    }

    // ---------------------------------------------------------------- signs
    /// <summary>Characters bent out of glass tube: an outline, the halo round it, nothing behind.</summary>
    static Texture2D Tube(string t, string col, bool tall = false) => Art.Bake($"tube{t}{col}{tall}", tall ? 300 : 280 * Math.Max(1, t.Length) + 40, tall ? 280 * t.Length + 40 : 320, p =>
    {
        bool zh = t[0] > 0x2000; var f = zh ? Type.Sign : Type.Neon; var c = new Color(col); int s = zh ? 250 : Pen.Fit(Type.Neon, t, p.W - 70, 250); for (int k = 5; k >= 0; k--) { var d = k == 0 ? c.Lerp(Colors.White, 0.55f) : new Color(c, 0.07f); int o = k == 0 ? 15 : 20 + k * 12; if (zh) for (int i = 0; i < t.Length; i++) p.DrawStringOutline(f, tall ? new(25, 245 + i * 280) : new(35 + i * 280, 255), t[i].ToString(), HorizontalAlignment.Left, -1, s, o, d); else if (k > 0) p.DrawStringOutline(f, new((p.W - Pen.Len(f, t, s)) / 2, 160 + s * 0.35f), t, HorizontalAlignment.Left, -1, s, o, d); else p.T(f, t, p.W / 2, 160 + s * 0.35f, s, d, 0); }
        if (zh) for (int i = 0; i < t.Length; i++) p.DrawString(f, tall ? new(25, 245 + i * 280) : new(35 + i * 280, 255), t[i].ToString(), HorizontalAlignment.Left, -1, s, new Color(c.R * 0.3f, c.G * 0.3f, c.B * 0.3f, 0.9f));
    });
    /// <summary>A lit plastic box with the trade painted on it, across or down, and what it is in plain letters.</summary>
    static Texture2D Lit(string t, string en, string bg, string fg, bool tall = false) => Art.Bake($"lit{t}{en}{bg}{tall}", tall ? 320 : 300 * t.Length + (en == "" ? 60 : Math.Max(420, en.Length * 62)), tall ? 280 * t.Length + (en == "" ? 60 : 130) : 320, p =>
    {
        var g = new Color(fg); p.R(0, 0, p.W, p.H, new(bg)); p.Box(12, 12, p.W - 24, p.H - 24, g, 7); for (int i = 0; i < t.Length; i++) p.DrawString(Type.Sign, tall ? new(40, 260 + i * 280) : new(40 + i * 290, 252), t[i].ToString(), HorizontalAlignment.Left, -1, 240, g);
        if (en == "") return; if (tall) p.T(Type.Bold, en, 160, p.H - 44, Pen.Fit(Type.Bold, en, 270, 84), g, 0); else { float x = 60 + t.Length * 290; p.T(Type.Block, en, x, 218, Pen.Fit(Type.Block, en, p.W - x - 40, 170, 4), g, -1, 4); }
    });
    /// <summary>A sign that stands out across a lane on two irons, the same on both faces. side: +1 if it comes off a wall facing +x (or +z).</summary>
    void Blade(int room, bool alongZ, float wall, int side, float s, float y, float w, float h, Texture2D t, string col, float glow = 1.5f, float e = 1.4f, bool tube = false, float flick = 0)
    {
        float c = wall + side * (0.3f + w / 2); var at = alongZ ? new Vector3(c, y, s) : new Vector3(s, y, c); var k = new Kit(); var size = alongZ ? new Vector3(w + 0.08f, h + 0.08f, 0.16f) : new Vector3(0.16f, h + 0.08f, w + 0.08f); if (!tube) k.Box(at, size, Models.Mat("plate")); else k.Box(at, alongZ ? new(w, h, 0.03f) : new(0.03f, h, w), Models.Mat("glass_dark"));
        foreach (var q in new[] { h * 0.36f, -h * 0.36f }) { var a = alongZ ? new Vector3(wall, y + q, s) : new Vector3(s, y + q, wall); k.Cyl(a, at with { Y = y + q }, 0.018f, Models.Mat("iron")); } k.Build(_room[room]); float d = tube ? 0.02f : 0.085f;
        foreach (var q in new[] { 0f, Pi }) { float a = q + (alongZ ? 0 : Pi / 2); Art.Put(_room[room], t, at + new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * d, a, w, h, tube ? 0 : 0.12f, glow, flick); }
        if (e > 0) Glow(room, at.X, y - h * 0.25f, at.Z + (alongZ ? 0.5f : 0), col, e, 5.5f, flick);
    }
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi;
        // the east lane
        Blade(East, true, L, 1, -12.0f, 4.6f, 0.75f, 2.0f, Lit("電器", "PARTS", "0f3a78", "e8f4ff", true), Blue); Blade(East, true, OX, -1, -10.4f, 5.4f, 0.7f, 2.4f, Tube("麻雀館", Rose, true), Rose, 2.6f, 1.6f, true); Blade(East, true, L, 1, -17.0f, 4.4f, 1.5f, 0.75f, Lit("維修", "REPAIRS", "b8400e", "fff0d8"), Sodium, 1.3f); Blade(East, true, OX, -1, -1.7f, 4.5f, 0.8f, 2.1f, Lit("理髮", "BARBER", "d8e8e0", "a01818", true), "ffe0e0", 1.0f, 1.2f);
        Blade(East, true, L, 1, 1.4f, 4.7f, 0.95f, 1.0f, Tube("麵", Gold, true), Gold, 3f, 2.0f, true); Blade(East, true, L, 1, 9.3f, 4.4f, 1.7f, 0.8f, Lit("粥麵", "NINE BOWLS", "8c1410", "ffd87a"), Red, 1.4f, 1.6f); Blade(East, true, OX, -1, 7.3f, 5.2f, 0.75f, 2.5f, Lit("五金店", "TOOLS", "c89a10", "1a1208", true), Gold, 1.1f, 1.2f); Blade(East, true, OX, -1, 18.6f, 5.6f, 0.9f, 1.9f, Tube("旅館", Teal, true), Teal, 2.6f, 1.6f, true); Blade(East, true, L, 1, 18.6f, 4.5f, 0.75f, 2.1f, Lit("魚蛋", "FISH BALLS", "0e6a5c", "fff4d0", true), Teal, 1.1f, 1.2f); Blade(East, true, OX, -1, -21.6f, 5f, 1.5f, 0.72f, Lit("出租", "ROOMS", "3a1458", "f0d8ff"), Violet, 1.4f);
        // the west lane
        Blade(West, true, -L, -1, -5.2f, 4.5f, 0.8f, 2.2f, Lit("牙醫", "DENTIST", "e6f0ea", "b01c1c", true), "ffdede", 1.0f, 1.3f); Blade(West, true, -L, -1, 18.6f, 4.8f, 1.0f, 1.05f, Tube("押", Red, true), Red, 3f, 2.0f, true); Blade(West, true, -L, -1, 15.2f, 4.4f, 1.6f, 0.75f, Lit("當押", "MERCY PAWN", "0c5a34", "ffe28a"), Lime, 1.1f, 1.1f); Blade(West, true, -OX, 1, -8f, 5f, 0.75f, 2.0f, Lit("藥房", "PHARMACY", "0e7a4a", "f2fff4", true), Lime, 1.3f, 1.3f); Blade(West, true, -OX, 1, 0.4f, 5.4f, 0.9f, 1.9f, Tube("冰室", Blue, true), Blue, 2.8f, 1.6f, true);
        Blade(West, true, -L, -1, -18.2f, 4.4f, 1.6f, 0.75f, Lit("泊位", "BERTHS", "10344a", "ffd08a"), Gold, 1.3f); Blade(West, true, -L, -1, 11.4f, 5.3f, 0.75f, 2.5f, Lit("士多店", "STORE", "b81c14", "fff0c0", true), Red, 1.1f, 1.3f); Blade(West, true, -OX, 1, 8.6f, 4.8f, 1.5f, 0.72f, Lit("鎖鐘", "KEYS CUT", "cfa418", "1c1406"), Gold, 1.1f, 1.0f); Blade(West, true, -OX, 1, 21.8f, 5.2f, 0.8f, 2.4f, Tube("麻雀館", Rose, true), Rose, 2.4f, 1.5f, true, 0.6f); Blade(West, true, -OX, 1, -22f, 5.2f, 0.75f, 2.0f, Lit("五金", "METAL", "3a3f46", "ffd08a", true), Gold, 1.0f, 0.9f);
        // cross lanes: signs hang across the way
        Blade(North, false, -25, -1, 3.6f, 4.5f, 1.5f, 0.72f, Lit("收買", "SCRAP", "6a3010", "ffe6b0"), Sodium, 1.2f); Blade(North, false, -OZ, 1, -6.6f, 4.6f, 0.75f, 1.9f, Lit("五金", "BOLTS", "14484a", "e8fff8", true), Teal, 1.2f); Blade(North, false, -25, -1, -8.6f, 4.6f, 0.9f, 1.8f, Tube("酒", Violet, true), Violet, 2.6f, 1.6f, true); Blade(North, false, -OZ, 1, 7.4f, 4.7f, 0.75f, 1.9f, Lit("全日", "ALL NIGHT", "c01a50", "ffffff", true), Rose, 1.3f);
        Blade(South, false, 25, 1, -3.6f, 4.5f, 1.5f, 0.72f, Lit("有售", "SPARES", "16406e", "f0f6ff"), Blue, 1.2f); Blade(South, false, OZ, -1, 7.4f, 4.6f, 0.75f, 1.9f, Lit("酒飯", "HOT FOOD", "c8480c", "fff0d0", true), Gold, 1.2f); Blade(South, false, 25, 1, 4.6f, 4.7f, 0.9f, 1.8f, Tube("平安", Gold, true), Gold, 2.6f, 1.6f, true); Blade(South, false, OZ, -1, -7.4f, 4.6f, 0.75f, 1.9f, Lit("旅館", "BUNKS", "3a1458", "f0d8ff", true), Violet, 1.3f);
        // the counters and the stalls say what they are
        Fascia(East, Lit("市場", "BUY AND SELL", "7c150f", "ffd87a"), L + 0.925f, 2.45f, 12.5f, l, 1.6f); Fascia(West, Lit("泊位", "BERTH DESK", "12403e", "ffd87a"), -L - 0.925f, 2.45f, -13.5f, r, 1.5f);
        foreach (var (z, t) in new[] { (-14.6f, Lit("電器", "LAST YEAR'S NEW", "123a6a", "eaf6ff")), (-7.8f, Lit("士多", "GREENS", "1c5a2c", "fff4c0")), (21.5f, Lit("魚蛋", "STEAMED ALL DAY", "8c1410", "ffe08a")) }) Band(East, t, L, 1, z, l); foreach (var (z, t) in new[] { (-4.3f, Lit("理髮", "CUT AND SHAVE", "7a2438", "fff0e8")), (4f, Lit("五金", "BOLTS BY WEIGHT", "a87a10", "1a1208")) }) Band(East, t, OX, -1, z, r);
        foreach (var (z, t) in new[] { (8.4f, Lit("士多", "GREENS AND EGGS", "1c5a2c", "fff4c0")), (-21.4f, Lit("冰", "COLD DRINKS", "10508a", "ffffff")) }) Band(West, t, -L, -1, z, r); Band(West, Lit("飯", "TWO DISHES AND RICE", "b84a0c", "fff4d8"), -OX, 1, -3.8f, l);
        // over the doors
        Put_(East, Lit("小心", "REPAIRS WHILE YOU WAIT", "1c2a30", "ffcf7a"), L + 0.19f, 3.02f, -19, l, 2.7f); Put_(West, Lit("牙醫", "SECOND CLASS LICENCE", "e6f0ea", "b01c1c"), -L - 0.19f, 2.62f, -3.6f, r, 1.7f); Put_(West, Lit("押", "MERCY PAWN", "0c5a34", "ffe28a"), -L - 0.19f, 2.62f, 17, r, 1.6f); Put_(Well, Lit("粥麵", "NINE BOWLS", "8c1410", "ffd87a"), WX - 0.08f, 2.72f, 3, r, 1.9f);
        foreach (var (room, x, y, z, yaw, t) in new[] { (Well, WX - 0.08f, 2.9f, -4.1f, r, "EAST LANE"), (Well, -WX + 0.08f, 2.9f, 4.1f, l, "WEST LANE"), (Well, -2.1f, 2.9f, -WZ + 0.08f, f, "NORTH LANE"), (Well, 2.1f, 2.9f, WZ - 0.08f, b, "SOUTH LANE"), (East, L + 0.08f, 2.92f, -4.1f, l, "THE WELL"), (West, -L - 0.08f, 2.92f, 4.1f, r, "THE WELL"), (North, -2.1f, 2.92f, -25.08f, b, "THE WELL"), (South, 2.1f, 2.92f, 25.08f, f, "THE WELL") }) Set(room, Art.Plate(t, "0e3a38", "ffd87a", "walk", 512), x, y, z, yaw, 1.45f, 0.2f, 0.25f, 0.8f);
        // the shrine and the board
        Set(Well, Tube("平安", Gold), 0, 2.72f, 2.58f, b, 1.5f, 0.8f, 0, 2.4f); Set(Well, Lit("街坊", "RESIDENTS' OFFICE", "5a0c08", "ffd87a"), 0, 2.66f, 6.13f, f, 1.5f, 0.27f, 0.2f, 1.0f);
        // up the well: a big one on each wall, for whoever looks up
        Big(Tube("城寨", Rose, true), -5.35f, 13.4f, -3.4f, l, 2.0f, 3.8f, Rose); Big(Lit("福樓", "BLOCK 3", "0e5a52", "ffe6a0", true), 5.35f, 13.6f, 5.6f, r, 1.6f, 3.4f, Teal); Big(Tube("麻雀館", Violet, true), 5.35f, 15, -6.4f, r, 1.7f, 4.6f, Violet); Big(Lit("旅館", "BUNKS 3 CR", "a0143c", "ffffff", true), -5.35f, 16.4f, 6, l, 1.6f, 3.3f, Rose); Big(Tube("茶", Lime), 0, 17.8f, -10.6f, f, 2.4f, 2.4f, Lime);
        // boards tied along the galleries' rails, and more hung beneath them
        void Rail(Texture2D t, int side, float z, float y, float h) { float w = h * t.GetWidth() / t.GetHeight(); Plaque(Well, t, side * 5.28f, y, z, -side * Pi / 2, w, h, 1.25f); }
        Rail(Lit("茶", "HOT WATER", "0e5a52", "fff0c8"), 1, -5.4f, G1 + 0.6f, 0.62f); Rail(Lit("鎖", "KEYS", "cfa418", "1c1406"), 1, 1.0f, G1 + 0.6f, 0.6f); Rail(Lit("內科", "DOCTOR, RETIRED", "e6f0ea", "14406a"), 1, 5.6f, G1 + 0.6f, 0.55f); Rail(Lit("出租", "HALF A FLOOR", "a0143c", "ffffff"), 1, -9.2f, G1 + 0.6f, 0.5f);
        Rail(Lit("牙醫", "NO WAITING", "b01c1c", "fff4e8"), -1, -8.2f, G1 + 0.6f, 0.6f); Rail(Lit("福", "BETTER LUCK", "7c150f", "ffd87a"), -1, -3.2f, G1 + 0.6f, 0.62f); Rail(Lit("理髮", "THIRD FLOOR BARBER", "14484a", "ffe8d0"), -1, 1.4f, G1 + 0.6f, 0.5f);
        Rail(Lit("旅館", "SLEEP HERE", "3a1458", "f0d8ff"), 1, 5.4f, G2 + 0.6f, 0.62f); Rail(Lit("電器", "WE FIX FANS", "123a6a", "eaf6ff"), 1, -10f, G2 + 0.6f, 0.5f); Rail(Lit("酒", "UPSTAIRS", "c01a50", "fff0f4"), -1, 4.6f, G2 + 0.6f, 0.62f); Rail(Lit("藥房", "POWDERS", "0e7a4a", "f2fff4"), -1, -5.5f, G2 + 0.6f, 0.58f); Rail(Lit("麻雀", "TABLES", "b8400e", "fff0d8"), -1, 9.2f, G2 + 0.6f, 0.6f);
        foreach (var (z, t, c) in new[] { (-9.6f, Tube("酒", Violet), Violet), (9.2f, Tube("冰", Blue), Blue) }) Blade(Well, true, WX, -1, z, 2.62f, 0.62f, 0.62f, t, c, 2.6f, 1.1f, true); foreach (var (z, t, c) in new[] { (-6.2f, Tube("藥", Lime), Lime), (2.4f, Tube("飯", Gold), Gold) }) Blade(Well, true, -WX, 1, z, 2.62f, 0.62f, 0.62f, t, c, 2.6f, 1.1f, true);
        Set(Well, Art.StationId(Site), 0, 5.5f, -WZ + 0.045f, f, 6.2f, 1.45f, 0.45f, 0.5f); foreach (var (x, y, z, yaw, i) in new[] { (-WX + 0.06f, 1.7f, -10.6f, l, 1), (WX - 0.06f, 1.7f, 10.6f, r, 4), (-WX + 0.06f, G1 + 1.6f, -8.6f, l, 6) }) Set(Well, Poster(i), x, y, z, yaw, 0.9f, 1.35f, 0.75f, 0.06f);
        // corners: which way is which
        Way_(East, 15.5f, -24.55f, f, ("dock", "NORTH LANE", "up")); Way_(East, 15.5f, 24.55f, b, ("dock", "SOUTH LANE", "up")); Way_(West, -15.5f, -24.55f, f, ("dock", "NORTH LANE", "up")); Way_(West, -15.5f, 24.55f, b, ("dock", "SOUTH LANE", "up"));
        // rooms
        Set(Noodle, Menu(), 7.43f, 2.45f, 6.6f, l, 2.4f, 0.75f, 0.2f, 0.6f); Set(Noodle, Tube("麵", Gold), 11.7f, 2.2f, 1.05f, f, 0.8f, 0.8f, 0, 2.2f); Set(Clinic, Chart(), -7.43f, 1.8f, -6.6f, r, 1.5f, 1.0f, 0.25f, 0.1f); Set(Clinic, Art.Poster(1), -12.57f, 1.75f, -6.4f, l, 0.8f, 1.2f, 0.2f); Set(Clinic, Art.Caution("PAY BEFORE GAS", "You will not remember agreeing.", "coin"), -8.9f, 1.75f, -2.04f, b, 1.1f, 0.62f, 0.2f);
        Set(Pawn, Art.Plate("ALL GOODS HELD 30 DAYS", "0c3a22", "ffe28a", null, 640), -10.12f, 2.66f, 17, r, 2.2f, 0.24f, 0.2f, 0.5f); Set(Pawn, Tube("押", Red), -10.06f, 2.2f, 14.4f, r, 0.7f, 0.7f, 0, 2.2f); Set(Repair, Art.Caution("IF IT SPARKS IT WORKS", "Stand back until it stops.", "bolt"), 12.57f, 1.9f, -21.6f, r, 1.3f, 0.73f, 0.3f); Set(Flat, Art.Poster(5), 7.43f, G1 + 1.55f, 5.6f, l, 0.6f, 0.9f, 0.1f); Set(Cages, Art.Caution("ONE BUNK ONE PERSON", "Count yourself.", "bed"), -10, G2 + 1.75f, 3.97f, b, 1.0f, 0.56f, 0.4f);
        // walls nobody owns get used: bills, numbers, warnings
        ulong k = Site.Seed; float N(float a, float c) { k = k * 6364136223846793005UL + 1442695040888963407UL; return a + (c - a) * ((k >> 40) & 0xffff) / 65536f; }
        foreach (var (room, z0, z1, x, yaw) in new[] { (East, 14.6f, 17.4f, L + 0.03f, l), (East, -23.6f, -21f, L + 0.03f, l), (West, 10.8f, 15.6f, -L - 0.03f, r), (West, -10.8f, -5f, -L - 0.03f, r) }) for (float z = z0; z < z1; z += N(0.4f, 0.75f)) { float w = N(0.28f, 0.5f); Set(room, Bill((int)N(0, 8)), x, N(1.35f, 2.2f), z, yaw, w, w * 1.4f, N(0.2f, 0.9f), 0.03f); }
        foreach (var (room, x0, x1, z, yaw) in new[] { (North, 3.2f, 5.4f, -25.03f, b), (North, -5.8f, -3.2f, -25.03f, b), (South, -5.2f, 1f, 25.03f, f) }) for (float x = x0; x < x1; x += N(0.4f, 0.75f)) { float w = N(0.28f, 0.5f); Set(room, Bill((int)N(0, 8)), x, N(1.35f, 2.2f), z, yaw, w, w * 1.4f, N(0.2f, 0.9f), 0.03f); }
    }
    void Fascia(int room, Texture2D t, float x, float y, float z, float yaw, float w) { Set(room, t, x, y, z, yaw, w, w * t.GetHeight() / t.GetWidth(), 0.15f, 1.1f); }
    void Put_(int room, Texture2D t, float x, float y, float z, float yaw, float w) => Plaque(room, t, x, y, z, yaw, w, w * t.GetHeight() / t.GetWidth(), 1.2f);
    /// <summary>The board above a stall's awning.</summary>
    void Band(int room, Texture2D t, float wall, int side, float z, float yaw) { float h = 0.42f, w = h * t.GetWidth() / t.GetHeight(); Plaque(room, t, wall + side * 0.28f, 3.05f, z, yaw, w, h, 1.1f); }
    void Big(Texture2D t, float x, float y, float z, float yaw, float w, float h, string col) { Plaque(Well, t, x, y, z, yaw, w, h, 1.9f); }
    void Way_(int room, float x, float z, float yaw, params (string, string, string)[] rows) => Plaque(room, Art.Way(Tint, rows), x, 4.2f, z + (yaw == 0 ? 0.2f : -0.2f), yaw, 2.6f, 0.41f, 1.0f);
    static Texture2D Menu() => Art.Bake("ninebowls", 1280, 400, p => { p.R(0, 0, 1280, 400, new("5a0c08")); p.Box(10, 10, 1260, 380, new("ffd87a"), 5); int i = 0; foreach (var (a, c) in new[] { ("Noodles, plain", "2"), ("Noodles, with", "4"), ("Broth, old", "3"), ("Broth, very old", "5"), ("Congee", "2"), ("Dumplings, six", "4"), ("Egg, real", "9"), ("Tea", "1") }) { float x = i / 4 * 620 + 50, y = 88 + i % 4 * 84; i++; p.T(Type.Text, a, x, y, 60, new("ffe9b8")); p.T(Type.Bold, c, x + 540, y, 62, new("ffd87a"), 1); } });
    static Texture2D Chart() => Art.Bake("teethprices", 960, 640, p => { p.R(0, 0, 960, 640, new("e4ebe2")); p.R(0, 0, 960, 110, new("a01c1c")); p.T(Type.Sign, "牙醫", 30, 84, 78, new("fff0e0")); p.T(Type.Bold, "PRICE PER TOOTH", 930, 82, 74, new("fff0e0"), 1, 3); int i = 0; foreach (var (a, c) in new[] { ("Out", "15"), ("Out, quietly", "40"), ("In, steel", "60"), ("In, somebody's", "25"), ("Everything else", "ask") }) { float y = 205 + i++ * 92; p.T(Type.Text, a, 50, y, 70, new("1c2a26")); p.T(Type.Bold, c, 910, y, 74, new("a01c1c"), 1); p.R(50, y + 18, 860, 3, new(0, 0, 0, 0.2f)); } });
    /// <summary>Handbills.</summary>
    static Texture2D Bill(int i) => Art.Bake("bill" + i, 300, 420, p =>
    {
        var (bg, fg, zh, a, b) = new[] { ("d8c48a", "8c1410", "出租", "HALF A BED", "Days only. Must not snore."), ("e0ddd0", "10344a", "鎖", "LOCKED OUT?", "Ask for Pell, any hour."), ("c8563a", "fff0d0", "麻雀", "FOURTH PLAYER", "Wanted. Bring money."), ("b8c8a8", "1c3a1c", "水", "WATER CUT", "Floors 9 to 14, until told."), ("d8d4c0", "222222", "安", "HAVE YOU SEEN", "A grey cat. Reward."), ("e8c040", "1c1406", "電", "LIVE WIRES", "These are not washing lines."), ("a8b8c8", "14284a", "診", "PAIN?", "Stairs behind the pump."), ("cfa0a0", "4a0e14", "福", "BLOCK MEETING", "Again. About the pipes.") }[i % 8]; var c = new Color(fg); p.R(0, 0, 300, 420, new(bg)); int s = zh.Length > 1 ? 130 : 180; p.T(Type.Sign, zh, 150, 60 + s * 0.82f, s, c, 0); p.T(Type.Bold, a, 150, 280, Pen.Fit(Type.Bold, a, 270, 60), c, 0); p.Wrap(Type.Text, b, 18, 330, 268, 36, c);
    });

    void Boards()
    {
        Screen(East, new(L + 0.125f, 1.68f, 12.5f), Pi / 2, 3.1f, 1.14f, 1400, 515, Prices); Screen(West, new(-L - 0.125f, 1.68f, -13.5f), -Pi / 2, 3.1f, 1.14f, 1500, 552, Berths_); Screen(Well, new(0, 1.68f, 6.135f), 0, 2.75f, 1.17f, 1460, 623, Jobs5); Screen(Repair, new(3.72f, 2.85f, -19), Pi / 2, 2.3f, 0.98f, 1040, 444, Yard);
        Frame(Well, 0, 11.6f, 10.45f, 6.2f, 3.1f); Screen(Well, new(0, 11.6f, 10.4f), Pi, 6.2f, 3.1f, 1640, 820, Movements); Gates(East, 4.05f, 3.7f, 0.5f, 2.75f, 2.35f, b => D.Berths.IndexOf(b) switch { 0 or 1 => East, 2 or 3 => West, 4 => North, _ => South });
    }
    void Frame(int room, float x, float y, float z, float w, float h) { var k = new Kit(); k.Box(new(x, y, z + 0.12f), new(w + 0.3f, h + 0.3f, 0.2f), Models.Mat("plate")); foreach (var q in new[] { -w * 0.4f, w * 0.4f }) { k.Cyl(new(x + q, y + h / 2, z + 0.1f), new(x + q, y + h / 2 + 0.9f, 12), 0.04f, Models.Mat("iron")); k.Cyl(new(x + q, y - h / 2, z + 0.1f), new(x + q, y - h / 2, 12), 0.04f, Models.Mat("iron")); } k.Build(_room[room]); Glow(Well, x, y - 0.4f, z - 1.6f, "ffb0a0", 1.6f, 6); }
    void Prices(Pen p)
    {
        p.R(0, 0, p.W, p.H, Night); var s = St; int i = 0; foreach (var g in s.Target.Keys.Where(x => Items.Get(x).Freight).OrderBy(x => Items.Get(x).Name).Take(14))
        { float x = i % 2 * p.W / 2, y = 8 + i / 2 * 72; i++; double r = s.Mid(g) / Items.Get(g).Price; var c = r > 1.15 ? Up : r < 0.85 ? Down : Amber; if (i / 2 % 2 == 0) p.R(x, y, p.W / 2, 70, new Color(1, 1, 1, 0.03f)); p.Tex(ItemArt.Icon(g), x + 14, y + 4, 62, 62); p.T(Type.Bold, Items.Get(g).Name, x + 88, y + 52, Pen.Fit(Type.Bold, Items.Get(g).Name, 300, 46), Cream); p.T(Type.Bold, $"{s.Bid(g)}", x + 520, y + 54, 52, c, 1); p.T(Type.Bold, $"{s.Ask(g)}", x + 660, y + 54, 52, new Color(c, 0.7f), 1); }
    }

    // ---------------------------------------------------------------- steam and drips
    void Air()
    {
        Steam(Noodle, new(9, 1.45f, 8.6f), new(0.9f, 0.05f, 0.15f), 12, 0.5f, "fff0d8", 0.12f); Steam(East, new(13.5f, 1.7f, 21.5f), new(1.4f, 0.1f, 0.2f), 14, 0.7f, "fff0e0", 0.14f, true); Steam(East, new(13.4f, 2.3f, 7.4f), new(0.1f, 0.1f, 1), 10, 0.8f, "ffd8b0", 0.1f); Steam(West, new(-17.5f, 1.7f, -3.8f), new(0.2f, 0.1f, 1.8f), 14, 0.7f, "e8fff0", 0.13f); Steam(South, new(11.3f, 1.7f, 29.5f), new(1.2f, 0.1f, 0.2f), 12, 0.7f, "ffe8d0", 0.13f);
        Steam(Well, new(0, 1.35f, 2.1f), new(0.08f, 0.02f, 0.08f), 12, 0.22f, "d8d0c8", 0.2f); Steam(Well, new(-3, 0.1f, -2), new(2.5f, 0.1f, 5), 12, 1.6f, "a8c0c8", 0.05f); Steam(West, new(-15, 0.1f, 16), new(1, 0.05f, 1), 8, 1.2f, "c8d8d0", 0.09f); Steam(North, new(0, 0.1f, -28), new(6, 0.05f, 1), 12, 1.4f, "c0d0c8", 0.07f);
        Drip(Well, new(0, 24, 0), new(4.5f, 0, 9.5f), 26, 2.1f); Drip(East, new(15.5f, 8, 0), new(1.6f, 0, 22), 14, 1.2f); Drip(West, new(-15.5f, 8, 0), new(1.6f, 0, 22), 14, 1.2f); Drip(North, new(0, 6.2f, -27.5f), new(15, 0, 1.6f), 9, 1.05f);
    }
    static GradientTexture2D? _puff;
    void Steam(int room, Vector3 at, Vector3 box, int n, float size, string col, float a, bool turn = false)
    {
        _puff ??= new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.95f, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } }; var c = new Color(col); var fade = new GradientTexture1D { Gradient = new Gradient { Colors = new[] { c with { A = 0 }, c with { A = a }, c with { A = 0 } }, Offsets = new[] { 0f, 0.25f, 1f } } }; if (turn) box = new(box.Z, box.Y, box.X);
        var m = new ParticleProcessMaterial { Direction = Vector3.Up, Spread = 12, InitialVelocityMin = 0.15f, InitialVelocityMax = 0.4f, Gravity = Vector3.Zero, ScaleMin = size * 0.7f, ScaleMax = size * 1.8f, ColorRamp = fade, EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box, AngleMin = 0, AngleMax = 360 };
        var mat = new StandardMaterial3D { AlbedoTexture = _puff, VertexColorUseAsAlbedo = true, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, ProximityFadeEnabled = true, ProximityFadeDistance = 0.4f, DistanceFadeMode = BaseMaterial3D.DistanceFadeModeEnum.PixelAlpha, DistanceFadeMinDistance = 0.4f, DistanceFadeMaxDistance = 1.6f };
        _room[room].AddChild(new GpuParticles3D { Amount = n, Lifetime = 4, Preprocess = 4, Position = at, ProcessMaterial = m, DrawPass1 = new QuadMesh { Size = Vector2.One, Material = mat }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new Vector3(-2, -1, -2) - box, new Vector3(4, 5, 4) + box * 2) });
    }
    void Drip(int room, Vector3 at, Vector3 box, int n, float life)
    {
        var m = new ParticleProcessMaterial { Direction = Vector3.Down, Spread = 0, InitialVelocityMin = 0.1f, InitialVelocityMax = 0.4f, Gravity = new(0, -9.8f, 0), EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = box }; var mat = new StandardMaterial3D { AlbedoColor = new(0.75f, 0.85f, 0.9f, 0.35f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.1f, MetallicSpecular = 1 };
        _room[room].AddChild(new GpuParticles3D { Amount = n, Lifetime = life, Preprocess = life, Randomness = 1, Position = at, ProcessMaterial = m, DrawPass1 = new BoxMesh { Size = new(0.006f, 0.14f, 0.006f), Material = mat }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(new Vector3(0, -at.Y, 0) - box, new Vector3(0, at.Y, 0) + box * 2) });
    }

    // ---------------------------------------------------------------- bays and the outside
    protected override DockStyle Docks() => new("warr_bay", "dfe8d8", "7f948c", 0.62f, "warr_shutter", Signs: b =>
    {
        const float l = Pi / 2, r = -Pi / 2; b.Sign(Art.StationId(Site), 4.8f, 6.0f, -15.955f, 0, 8.5f, 1.98f, 0.6f, 0.2f); b.Sign(Number(b.I + 1, "d8452a"), -2.6f, 7.6f, -15.955f, 0, 5.2f, 5.2f, 0.6f, 0.1f); string[] zh = { "東街", "東南", "西街", "西南", "北街", "南街" }; b.Plaque(Tube(zh[b.I % 6], b.I % 2 == 0 ? Rose : Teal), 9.5f, 6.4f, 15.86f, Pi, 4.4f, 2.4f, 2.4f); b.In.AddChild(new OmniLight3D { Position = new(9, 6, 13.6f), LightColor = new(b.I % 2 == 0 ? Rose : Teal), LightEnergy = 3, OmniRange = 11, LightSpecular = 0.4f }); b.Sign(Art.Logo("Halden Metals", 256, 4.2f, true), 0.4f, 6.0f, 15.955f, Pi, 6.4f, 1.5f, 0.6f, 0.12f);
        b.Plaque(Art.Way(Tint, ("walk", b.I < 4 ? b.I < 2 ? "EAST LANE" : "WEST LANE" : b.I == 4 ? "NORTH LANE" : "SOUTH LANE", "up")), 15.82f, 3.72f, 0, r, 3.4f, 0.53f, 1.1f); b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, l, 1.8f, 1.01f, 0.35f); b.Sign(Art.Plate("BERTH CONTROL", "3a1212", "f2dfc0", null, 512), -9.58f, 2.65f, -0.4f, l, 1.5f, 0.21f, 0.2f);
        foreach (var z in new[] { -11.9f, 11.9f }) b.Sign(Poster(b.I + (z > 0 ? 3 : 0)), 15.955f, 1.95f, z, r, 1.4f, 2.1f, 0.6f, 0.15f);
    });
    protected override void Outside()
    {
        Models.Make("warr_out", _out); foreach (var x in new[] { -25f, 25f }) foreach (var z in new[] { -30.6f, 30.6f }) Beacons((new(x, 60.6f, z), "ff3018")); Beacons((new(0, 89, 0), "ff3018"), (new(0, -82, 0), "ff3018"), (new(51, 2, 34), "ff3018"), (new(-51, 2, -34), "ff3018"));
        foreach (var (x, z, yaw) in new[] { (0f, 63.4f, 0f), (0, -63.4f, Pi), (51.4f, 0, Pi / 2), (-51.4f, 0, -Pi / 2) }) Art.Put(_out, Art.StationId(Site), new(x, 4, z), yaw, 26, 6.07f, 0.3f, 1.6f); foreach (var b in D.Berths) Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(b) + 1:00}", Tint), b.Place(new D3(13.4 + 0.9, 17.4, 1)).V(), -Pi / 2 + b.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f);
        void Sky_(string t, string c, float x, float y, float z, float yaw, float w) { var at = new Vector3(x, y, z); float h = w * t.Length * 0.93f; Plate_(at, yaw, w, h); Art.Put(_out, Tube(t, c, true), at + new Vector3(Mathf.Sin(yaw), 0, Mathf.Cos(yaw)) * 0.3f, yaw, w, h, 0, 3.4f); _out.AddChild(new OmniLight3D { Position = at + new Vector3(Mathf.Sin(yaw), -0.2f, Mathf.Cos(yaw)) * 4, LightColor = new(c), LightEnergy = 16, OmniRange = 22, LightSpecular = 0 }); }
        void Plate_(Vector3 at, float yaw, float w, float h) { var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), at) }; k.Box(new(0, 0, 0), new(w + 0.8f, h + 0.8f, 0.4f), Models.Mat("hull_trim")); foreach (var q in new[] { -0.3f, 0.3f }) k.Cyl(new(q * w, h * 0.3f, 0), new(q * w, h * 0.3f, -6), 0.2f, Models.Mat("hull_trim")); k.Build(_out); }
        Sky_("城寨", Rose, -9, 40, 33.2f, 0, 8); Sky_("旅館", Teal, 12, 46, 33.2f, 0, 5); Sky_("麻雀館", Gold, 25.8f, 38, 10, Pi / 2, 6); Sky_("福", Red, 25.8f, 50, -12, Pi / 2, 8); Sky_("城寨", Teal, 8, 40, -33.2f, Pi, 8); Sky_("茶", Lime, -12, 48, -33.2f, Pi, 6); Sky_("酒飯", Rose, -25.8f, 42, -8, -Pi / 2, 7); Sky_("藥房", Blue, -25.8f, 36, 14, -Pi / 2, 5);
        foreach (var (x, z) in new[] { (46f, 31f), (-46, -31), (-46, 31), (46, -31) }) { var s = new SpotLight3D { SpotRange = 120, SpotAngle = 30, LightEnergy = 16, LightColor = new("ffb070"), SpotAttenuation = 0.6f }; _out.AddChild(s); s.LookAtFromPosition(new(x, 16, z), new(x * 0.25f, 46, z * 0.25f), Vector3.Up); }
    }

    // ---------------------------------------------------------------- what can be seen from where
    /// <summary>Follows sight through the open ways, in plan: each one narrows the view to what its edges let past.</summary>
    protected override void See(Vector3 e, int at, bool[] see)
    {
        if (at < 0) { foreach (var (b, a, c) in _gap) if (b.Grow(0.1).Has(new(e.X, e.Y, e.Z))) { see[a] = see[c] = true; Through(e, a, c, 0, Pi, see, 0); Through(e, c, a, 0, Pi, see, 0); return; } for (int i = 0; i < see.Length; i++) see[i] = i <= South; return; }   /* in a doorway: both ways */
        if (at >= see.Length) { int b = at - see.Length; at = b switch { 0 or 1 => East, 2 or 3 => West, 4 => North, _ => South }; see[at] = true; } Through(e, at, -1, 0, Pi, see, 0);
    }
    void Through(Vector3 e, int room, int from, float mid, float half, bool[] see, int depth)
    {
        if (depth > 4) return; foreach (var (b, a, c) in _gap)
        {
            int to = a == room ? c : c == room ? a : -1; if (to < 0 || to == from) continue; float m = mid, h = half; var ctr = b.Center; if (!(e.X > b.Min.X - 0.6 && e.X < b.Max.X + 0.6 && e.Z > b.Min.Z - 0.6 && e.Z < b.Max.Z + 0.6))
            {
                float c0 = Mathf.Atan2((float)ctr.Z - e.Z, (float)ctr.X - e.X), lo = 0, hi = 0; foreach (var x in new[] { b.Min.X, b.Max.X }) foreach (var z in new[] { b.Min.Z, b.Max.Z }) { float d = Mathf.AngleDifference(c0, Mathf.Atan2((float)z - e.Z, (float)x - e.X)); lo = Mathf.Min(lo, d); hi = Mathf.Max(hi, d); }
                float q = half >= Pi ? 0 : Mathf.AngleDifference(mid, c0), p0 = half >= Pi ? lo : Mathf.Max(q + lo, -half), p1 = half >= Pi ? hi : Mathf.Min(q + hi, half); if (p1 <= p0) continue; m = (half >= Pi ? c0 : mid) + (p0 + p1) / 2; h = (p1 - p0) / 2;
            }
            see[to] = true; Through(e, to, room, m, h, see, depth + 1);
        }
    }
    protected override bool BaySeen(BayView b, Vector3 eye, int room) { if (room == b.B.Room) return true; int lane = b.I switch { 0 or 1 => East, 2 or 3 => West, 4 => North, _ => South }; return _seen[lane]; }   /* its windows must never be black while their lane is in view, from however far or however flat an angle */
    protected override void Motion(float dt, Player p, bool near, Vector3 eye)
    {
        // failing tubes: mostly on, now and then not
        foreach (var (l, e, ph, k) in _buzz) { float n = Mathf.Sin(T * 1.3f + ph) * Mathf.Sin(T * 0.37f + ph * 3); bool off = n > 0.62f && Mathf.Sin(T * 47 + ph) > 0; l.LightEnergy = e * (off ? 1 - k : 0.95f + 0.05f * Mathf.Sin(T * 9 + ph)); }
    }
}
