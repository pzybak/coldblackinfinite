using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Exchange: the rooms are models from art/exchange.py; this adds the light, the living displays, the signs, the doors and the cameras that watch you.</summary>
public partial class ExchangeView : HallView
{
    const int Dock = 0, Customs = 1, Hall = 2, Clinic = 3, Bar = 4, Office = 5; const float Gal = (float)StructureDef.GalY, Px = (float)StructureDef.PostX;
    protected override string[] Rooms => new[] { "exch_docks", "exch_customs", "exch_hall", "exch_clinic", "exch_bar", "exch_office" };
    Node3D _eye = null!; readonly List<SubViewport> _feeds = new(); readonly List<int> _feedCam = new(); readonly List<ShaderMaterial> _tape = new();
    public override float Haze => 0.005f;

    // ---------------------------------------------------------------- inside
    protected override void Furnish() { Lights(); Displays(); Signs(); foreach (var (i, leaf) in new[] { (2, "exch_leaf_clinic"), (3, "exch_leaf"), (4, "exch_leaf") }) Door(i, leaf); Cameras(); }
    protected override float Boost(int room) => room switch { Bar => 2.8f, Office => 2, _ => 1 };
    protected override float Gloss(int room) => room switch { Office => 0.12f, _ => 0 };
    /// <summary>What the polished surfaces reflect.</summary>
    protected override (string, float, Vector3) Bounce(int i) { var c = D.Rooms[i].Box.Center.V(); var (tint, e, y) = i switch { Dock => ("ead9bb", 0.34f, 2.2f), Customs => ("e8d8bd", 0.26f, 1.7f), Hall => ("ead9bb", 0.34f, 3.2f), Clinic => ("dcefe8", 0.34f, 1.7f), Bar => ("ff9a58", 0.16f, 1.7f), _ => ("ffd9a8", 0.28f, Gal + 1.7f) }; return (tint, e, new(i == Hall ? 30 : c.X, y, i == Hall ? 4 : c.Z + 0.4f)); }
    void Lights()
    {
        const string warm = "ffe2bd", day = "fff0da";
        // the docks: one long band of daylight, and warm globes on every rib
        for (float z = -75; z <= 75; z += 10) Omni(Dock, 12, 4.3f, z, day, 1.5f, 8.5f, Mathf.Abs(z) < 30 && z % 20 == 5); foreach (var z in new[] { 3f, 13.3f, 26.9f, 40, 51.5f, 67.1f, 79.3f }) foreach (var q in new[] { -1f, 1f }) foreach (var x in new[] { 9.1f, 14.9f }) Omni(Dock, x, 4.2f, q * z, warm, 0.5f, 3.6f);
        Omni(Customs, 18.2f, 3.2f, 0, day, 1.5f, 6.5f, true); Omni(Customs, 22.4f, 3.2f, 0, day, 1.5f, 6.5f, true); Omni(Customs, 20, 2.1f, 0, "7fe0a0", 0.35f, 2.5f);
        // the hall: daylight that is not daylight, falling from the lay-light; warm pools under the gallery
        foreach (var x in new[] { 31.5f, 38.4f, 45.3f }) foreach (var z in new[] { -3.4f, 3.4f }) Beam(Hall, x, 13.2f, z, x, 0, z * 1.5f, day, 8.5f, 19, 52, true, 0.8f); Omni(Hall, 38.4f, 10.5f, 0, day, 1.8f, 17);
        foreach (var x in new[] { 26.4f, 31, 36, 41, 46, 50.6f }) foreach (var z in new[] { -10.2f, 10.2f }) { Omni(Hall, x, 3.7f, z, warm, 1.15f, 6.2f); Omni(Hall, x, 8.5f, z, warm, 0.9f, 6); } foreach (var x in new[] { 26.4f, 50.4f }) { Omni(Hall, x, 3.7f, 0, warm, 1.1f, 7); Omni(Hall, x, 3.7f, 5.4f, warm, 0.8f, 5); Omni(Hall, x, 3.7f, -5.4f, warm, 0.8f, 5); }
        foreach (var z in new[] { -3.6f, 3.6f }) Beam(Hall, 45.5f, 7.6f, z, 52.4f, 11, 0, day, 4, 12, 30, false); Omni(Hall, Px, 3.9f, 0, warm, 0.9f, 5.5f);
        foreach (var (x, z) in new[] { (28f, -17.4f), (28, -14.6f), (31, -17.2f), (31, -13.8f), (34.4f, -17f), (34.4f, -14.2f) }) Omni(Clinic, x, 3.1f, z, "e6fff6", 0.75f, 4.6f, x == 31);
        Omni(Bar, 45.55f, 1.9f, 13.1f, "ffb268", 0.9f, 3.4f, true); Omni(Bar, 48.45f, 1.9f, 13.1f, "ffb268", 0.9f, 3.4f, true); foreach (var x in new[] { 40.5f, 43.5f, 46.5f }) Omni(Bar, x, 2, 17.2f, "ffc98a", 0.9f, 3.6f, x == 43.5f); Omni(Bar, 43.5f, 1.8f, 19.2f, "ffab58", 1.0f, 5.5f); Omni(Bar, 37.6f, 1.4f, 18.9f, "ff4f8a", 0.9f, 3.4f); Omni(Bar, 38.2f, 1.3f, 14.2f, "ff9a3e", 0.5f, 2.6f); Omni(Bar, 37.6f, 1.3f, 16.6f, "ff9a3e", 0.5f, 2.6f); Omni(Bar, 42, 2.9f, 14.6f, "ffbe85", 0.5f, 5);
        Omni(Office, 56.6f, Gal + 2.4f, 0, "ffd9a0", 1.7f, 6.5f, true); Omni(Office, 56.9f, Gal + 1.05f, -0.9f, "ffc880", 0.5f, 2.2f); foreach (var z in new[] { -3.5f, 3.5f }) Omni(Office, 56.4f, Gal + 2.9f, z, "ffd9a0", 0.6f, 4.5f);
    }

    // ---------------------------------------------------------------- displays
    void Displays()
    {
        // the price board: eight faces, four things to say
        var faces = new Action<Pen>[] { p => Board(p, 0), Wanted, p => Board(p, 1), Traffic }; var l = new Live[4]; float w = 2 * 2.2f * Mathf.Tan(Pi / 8) - 0.1f;
        for (int k = 0; k < 8; k++)
        {
            float a = Pi * k / 4 + Pi; var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)); var t = new Transform3D(new Basis(Vector3.Up, Mathf.Atan2(d.X, d.Z)), new Vector3(Px, 5.9f, 0) + d * 2.175f);
            if (k < 4) l[k] = Screen(Hall, t.Origin, Mathf.Atan2(d.X, d.Z), w, 2.26f, 688, 900, faces[k]); else _room[Hall].AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(w, 2.26f) }, Transform = t, MaterialOverride = l[k - 4].Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        Screen(Hall, new(24.53f, Gal + 4.55f, 0), Pi / 2, 8.2f, 4.1f, 1640, 820, Movements); Screen(Hall, new(42.2f, 1.86f, -11.82f), 0, 4.5f, 1.42f, 1460, 460, Jobs5); Screen(Hall, new(29.1f, 1.86f, 11.845f), Pi, 3.2f, 1.42f, 1040, 460, Yard);
        Screen(Customs, new(20, 2.42f, -4.955f), 0, 2.7f, 1.35f, 1000, 500, Logged); Screen(Customs, new(19.568f, 2.4f, 0), -Pi / 2, 1.38f, 0.13f, 680, 64, p => { p.R(0, 0, p.W, p.H, new("04140a")); p.T(Type.Bold, "WALK THROUGH", p.W / 2, 50, 52, new("58e08a"), 0, 8); });
        // the ticker that runs round the gallery
        var vp = new SubViewport { Size = new(4096, 96), Disable3D = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Once }; var pen = new Pen { D = Tape, Size = new(4096, 96) }; vp.AddChild(pen); _room[Hall].AddChild(vp); _screens.Add((new Live { Vp = vp, Pen = pen, Mat = new ShaderMaterial { Shader = Mats.Sh("ticker") } }, Hall));
        void Strip(Vector3 c, float yaw, float len, float from) { var m = new ShaderMaterial { Shader = Mats.Sh("ticker") }; m.SetShaderParameter(Sn.Of("tex"), vp.GetTexture()); m.SetShaderParameter(Sn.Of("metres"), len); m.SetShaderParameter(Sn.Of("turns"), len / 17.07f); m.SetShaderParameter(Sn.Of("start"), from); _tape.Add(m); _room[Hall].AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(len, 0.4f) }, Transform = new Transform3D(new Basis(Vector3.Up, yaw), c), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        const float y = Gal - 0.2f, e = 8.4f - 0.06f; Strip(new(38.4f, y, -e), 0, 19.9f, 0); Strip(new(38.4f, y, e), Pi, 19.9f, 0.3f); Strip(new(28.46f, y, 0), Pi / 2, 16.6f, 0.6f); foreach (var s in new[] { -1f, 1f }) Strip(new(48.34f, y, s * 5.17f), -Pi / 2, 6.3f, s * 0.2f);
    }
    void Tape(Pen p) { p.R(0, 0, p.W, p.H, Colors.Black); var s = St; float x = 30; foreach (var g in s.Target.Keys.Where(k => Items.Get(k).Freight).OrderBy(k => Items.Get(k).Name)) { double r = s.Mid(g) / Items.Get(g).Price; var c = r > 1.15 ? Up : r < 0.85 ? Down : Amber; string n = Items.Get(g).Name.ToUpper(), v = $"{s.Bid(g)}"; float w = Pen.Len(Type.Bold, n, 78, 3) + Pen.Len(Type.Bold, v, 78, 3) + 110; if (x + w > 4080) break; p.T(Type.Bold, n, x, 76, 78, Cream, -1, 3); x += Pen.Len(Type.Bold, n, 78, 3) + 24; p.T(Type.Bold, v, x, 76, 78, c, -1, 3); x += Pen.Len(Type.Bold, v, 78, 3) + 86; } }
    /// <summary>Customs knows who you are.</summary>
    void Logged(Pen p)
    {
        Head(p, (Site.Faction == "" ? "CUSTOMS" : Site.Faction).ToUpper(), Clock()); var sh = _w.Ships.FirstOrDefault(s => s.Owner == Local.Of(_w).Id && s.Dock == DockState.Docked && s.DockedAt == Site.Id); p.T(Type.Text, "Admitted", 30, 158, 40, new Color(Cream, 0.6f)); p.T(Type.Bold, _who == "" ? "Nobody" : _who, 30, 236, Pen.Fit(Type.Bold, _who == "" ? "Nobody" : _who, 620, 88), Cream); p.T(Type.Text, "Ship", 30, 300, 40, new Color(Cream, 0.6f)); p.T(Type.Bold, sh == null ? "None in berth" : sh.Name, 30, 366, 66, Amber); var me = Local.Of(_w); bool wanted = _who != "" && _w.Wanted(me, Site.Faction); var sg = _who == "" ? Standing.Neutral : _w.StandingOf(me, Site.Faction); int owed = _who == "" ? 0 : _w.Owed(me, Site.Faction);
        p.T(Type.Text, "Transponder, face and gait on file.", 30, 450, 42, new Color(Cream, 0.75f)); if (_who != "") p.T(Type.Bold, wanted ? "WARRANT OUTSTANDING" : owed > 0 ? $"FINES DUE  {owed:#,0} CR" : $"STANDING  {Civ.Word(sg).ToUpper()}", 30, 486, 34, wanted || owed > 0 || sg < Standing.Neutral ? new Color("ff5a3c") : sg > Standing.Neutral ? Up : new Color(Cream, 0.75f), -1, 2);
        float cx = 830, cy = 290; p.Ring(cx, cy, 130, new("c9974a"), 5); for (int i = 0; i < 24; i++) { float a = Mathf.Tau * i / 24; p.Ln(cx + Mathf.Cos(a) * 116, cy + Mathf.Sin(a) * 116, cx + Mathf.Cos(a) * 130, cy + Mathf.Sin(a) * 130, new("c9974a"), 4); } p.O(cx, cy - 34, 38, Sky); p.O(cx, cy + 78, 70, Sky); p.R(cx - 80, cy + 78, 160, 90, Night); p.T(Type.Text, "match 99.2%", cx, 468, 36, Up, 0);
    }

    // ---------------------------------------------------------------- signs
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi;   // the way each wall faces: l looks along +x
        Gates(Dock, 3.93f); Screen(Dock, new(8.125f, 2.43f, 0), l, 4.5f, 1.8f, 1500, 600, Berths_); foreach (var q in new[] { -1f, 1f }) Screen(Dock, new(12, 3.15f, q * 79.9f), q > 0 ? b : f, 4.9f, 2.6f, 1640, 870, Movements); Set(Dock, Cut("CUSTOMS AND EXCHANGE", 2200, 180, 20), 15.94f, 3.93f, 0, r, 5.2f, 0.425f, 0, 0.6f); Set(Dock, Cut("BERTH DESK", 1400, 180, 20), 8.06f, 3.93f, 0, l, 3.2f, 0.41f, 0, 0.6f);
        foreach (var (pn, z, e) in new[] { (0, 25.6f, true), (1, -25.6f, true), (2, 12.9f, true), (3, -12.9f, true), (5, 56.0f, true), (6, -56.0f, true), (2, 34.8f + 1.9f, false), (4, 29.2f, false), (5, -29.2f, false), (6, 60.6f, false), (0, -60.6f, false) }) { if (e && Mathf.Abs(z) < 20) continue; Set(Dock, pn == 4 ? Art.Poster(4) : Poster(pn), e ? 15.96f : 8.04f, 1.95f, z, e ? r : l, 1.2f, 1.8f, 0, 0.25f); }
        foreach (var q in new[] { -1f, 1f }) { Hang(Dock, Art.Way(Tint, ("walk", "CUSTOMS", "up")), 12, 4.15f, q * 24.6f, q > 0 ? f : b, 2.6f, 0.41f); Hang(Dock, Art.Way(Tint, ("walk", "CUSTOMS", "up")), 12, 4.15f, q * 57.8f, q > 0 ? f : b, 2.6f, 0.41f); Hang(Dock, Art.Way(Tint, ("dock", q > 0 ? "BAYS 04 06 08" : "BAYS 03 05 07", "up")), 12, 4.15f, q * 24.5f, q > 0 ? b : f, 2.6f, 0.41f); }
        // customs
        Set(Customs, Cut("Declare everything"), 23.91f, 3.42f, 0, r, 2.6f, 0.3f); Set(Customs, Art.Poster(4), 17.35f, 2.2f, 4.97f, b, 1.1f, 1.65f); Set(Customs, Art.Poster(4), 23.0f, 2.2f, 4.97f, b, 1.1f, 1.65f); Set(Customs, Art.Poster(4), 23.0f, 2.2f, -4.97f, f, 1.1f, 1.65f); Set(Customs, Art.Plate("OFFICER ON DUTY", "15243a", "f0e2b8", null, 512), 20.1f, 2.575f, 2.15f, b, 1.5f, 0.21f);
        // the hall
        var name = Site.Name; Set(Hall, Cut(name.ToUpper(), 2200, 200, 26), 24.48f, Gal + 7.75f, 0, l, 9, 0.82f, 0, 0.5f); Set(Hall, Cut("CREDIT OFFICE", 1600, 170, 22), 52.28f, Gal + 2.65f, 0, r, 2.4f, 0.255f);
        Set(Hall, Cut("CLINIC", 900, 180, 20), 30.5f, 2.625f, -11.91f, f, 1.15f, 0.23f); Set(Hall, Art.Logo("Saint Clair Biomedical", 160, 5, false), 30.5f, 3.3f, -11.97f, f, 2.4f, 0.48f); Set(Hall, Neon(), 42, 3.28f, 11.93f, b, 2.9f, 0.87f, 0, 2.6f);
        Set(Hall, Art.Fascia("exboard", "board", "CONTRACTS", "Signed work, dated and paid", "15243a", "f0e2b8"), 42.2f, 2.96f, -11.115f, f, 3.7f, 0.58f, 0, 0.9f); Set(Hall, Art.Fascia("yard", "wrench", "SHIPYARD", "Tessaract service point", "b5281e", "fff4e6"), 29.8f, 2.96f, 11.115f, b, 3.7f, 0.58f, 0, 0.9f);
        var dirs = new[] { ("market", "PRICES", "up"), ("board", "CONTRACTS", "left"), ("wrench", "SHIPYARD", "right"), ("coin", "CREDIT, UPSTAIRS", "up") }; var ret = new[] { ("dock", "THE DOCKS", "up"), ("med", "CLINIC", "right"), ("glass", "THE LOW TITHE", "left") };
        Hanging(Art.Way(Tint, dirs), Art.Way(Tint, ret), 26.6f, 3.72f, 0, 1.55f, 0.97f, 0.727f);
        foreach (var (i, x, z) in new[] { (3, 36.6f, -1f), (4, 47f, -1), (5, 35.6f, 1), (6, 46f, 1) }) Set(Hall, i == 4 ? Art.Poster(4) : Poster(i), x, 1.95f, z * 11.9f, z < 0 ? f : b, 1.3f, 1.95f, 0, 0.3f);
        // brass plates on the office doors upstairs: the people who own the place
        int n = 0; foreach (var z in new[] { -1f, 1f }) foreach (var x in new[] { 33.4f, 43.4f }) { var who = n < 3 ? Site.Companies[n] : "Gatewright Consortium"; n++; Set(Hall, Art.Plate(who.ToUpper(), "8a6a34", "15120c", null, 640), x, Gal + 1.98f, z * 11.975f, z < 0 ? f : b, 0.86f, 0.1f); }
        Set(Hall, Art.Logo("Concord Authority", 200, 5, true), 26.4f, 3.98f, -11.965f, f, 1.8f, 0.36f);
        foreach (var z in new[] { -5.4f, 5.4f }) Set(Hall, Cut("MEMBERS", 1000, 170, 24), 52.3f, 2.68f, z, r, 1.3f, 0.22f);
        // clinic, bar, office
        Set(Clinic, Art.Logo("Saint Clair Biomedical", 200, 5), 31, 2.78f, -18.975f, f, 3.2f, 0.64f); Set(Clinic, Art.Poster(1), 35.975f, 1.6f, -14.6f, r, 0.9f, 1.35f);
        Set(Bar, Neon(), 36.02f, 2.35f, 15.4f, l, 3.2f, 0.96f, 0, 2.4f); Set(Bar, Art.Poster(2), 49.97f, 2.0f, 15.4f, r, 1.0f, 1.5f, 0.2f, 0.2f); Set(Bar, Poster(5), 49.97f, 2.0f, 17.6f, r, 1.0f, 1.5f, 0.2f);
        Set(Office, Art.Logo(Site.Companies[0], 200, 4.4f, true), 52.83f, Gal + 2.92f, 0, l, 2.2f, 0.5f);
    }
    void Hanging(Texture2D front, Texture2D back, float x, float y, float z, float w, float h, float h2) { var k = new Kit(); var br = Mats.Get("copper"); k.Box(new(x, y, z), new(0.07f, h + 0.08f, w + 0.08f), Models.Mat("glass_dark")); foreach (var q in new[] { -0.6f, 0.6f }) k.Cyl(new(x, y + h / 2, z + q), new(x, 4.4f, z + q), 0.012f, br); k.Build(_room[Hall]); Set(Hall, front, x - 0.037f, y, z, -Pi / 2, w, h, 0, 1.0f); Set(Hall, back, x + 0.037f, y, z, Pi / 2, w, h2, 0, 1.0f); }

    /// <summary>The docks are too long for one reflection: three more along them.</summary>
    protected override void Reflect(int room, ReflectionProbe p) { p.EnableShadows = room == Hall; if (room != Dock) return; p.Size = new(8.5f, 5.5f, 41); foreach (var z in new[] { -60f, 60f }) { var q = (ReflectionProbe)p.Duplicate(); q.Position = new(12, 2.6f, z); q.Size = new(8.5f, 5.5f, 80); _room[Dock].AddChild(q); } }

    // ---------------------------------------------------------------- the bays
    protected override DockStyle Docks() => new("exch_bay", "e6ecf2", "b9c2cc", Signs: b =>
    {
        const float l = Pi / 2, r = -Pi / 2; b.Sign(Art.StationId(Site), 5.4f, 6.9f, -15.955f, 0, 10.5f, 2.45f, 0.2f, 0.25f); b.Sign(Art.Bay(b.No, Tint), -6.6f, 6.1f, -15.955f, 0, 6.0f, 3.86f, 0.15f); b.Sign(Art.Logo(b.I % 2 == 0 ? "Concord Authority" : Site.Companies[b.I / 2 % 3], 200, 5, true), 2, 6.4f, 15.955f, Pi, 9, 1.8f, 0.15f); b.Sign(Art.Logo("Ansel Freight", 256, 4.2f, true), -11.955f, 4.9f, 5.95f, l, 4.2f, 1.0f, 0.4f);
        b.Plaque(Art.Way(Tint, ("walk", "CUSTOMS AND EXCHANGE", b.B.Turn == 0 == b.B.At.Z > 0 ? "right" : "left")), 15.82f, 3.98f, 0, r, 3.9f, 0.61f, 1.1f); b.Sign(Art.Caution("MIND THE STEP", "Liability is yours.", "warn"), 5.2f, 0.7f, 2.012f, 0, 0.8f, 0.45f, 0.2f); b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, l, 1.8f, 1.01f, 0.2f); b.Sign(Art.Plate("BERTH CONTROL", "15243a", "f0e2b8", null, 512), -9.58f, 2.65f, -0.4f, l, 1.5f, 0.21f);
        foreach (var z in new[] { -11.9f, 11.9f }) b.Sign(Poster(b.I + (z > 0 ? 3 : 0)), 15.955f, 1.95f, z, r, 1.4f, 2.1f, 0.25f);
    });
    protected override bool BaySeen(BayView b, Vector3 eye, int room)
    {
        if (room == b.B.Room) return true; var door = b.B.Place(new D3(16.4, 0, 0)).V(); float dz = Mathf.Abs(eye.Z - door.Z); if (room == Dock) return dz < 34; if (room == Customs) return eye.X < 18.5f && dz < 22;
        return room > Office && Bays[room - 6].B.Turn != b.B.Turn && dz < 24;   // across the docks, through two windows
    }

    // ---------------------------------------------------------------- cameras
    void Cameras()
    {
        void Dome(int room, float x, float y, float z) { var n = Models.Make("camdome", _room[room]); n.Position = new(x, y, z); n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.012f, Height = 0.024f }, Position = new(0.04f, -0.135f, 0.02f), MaterialOverride = Mats.Glow("ff2a16", 5), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        // yaw 0 looks along -z, so the wall it hangs from is behind it at +z
        foreach (var x in new[] { 28.4f, 38.4f, 48.4f }) { Arm(Hall, x, 6.9f, -8.08f, Pi); Arm(Hall, x, 6.9f, 8.08f, 0); } foreach (var x in new[] { 33.4f, 43.4f }) { Arm(Hall, x, 3.55f, -8.08f, Pi); Arm(Hall, x, 3.55f, 8.08f, 0); } Arm(Hall, 52.32f, 8.35f, -2.2f, Pi / 2); Arm(Hall, 52.32f, 8.35f, 2.2f, Pi / 2);
        Arm(Customs, 16.5f, 3.0f, -3.4f, -Pi / 2); Arm(Customs, 16.5f, 3.0f, 3.4f, -Pi / 2); Arm(Customs, 23.9f, 3.0f, -3.4f, Pi / 2); Arm(Customs, 23.9f, 3.0f, 3.4f, Pi / 2); Arm(Dock, 15.9f, 4.0f, 6.2f, Pi / 2); Arm(Dock, 15.9f, 4.0f, -6.2f, Pi / 2); foreach (var z in new[] { -62f, -30f, 30f, 62f }) Arm(Dock, 8.1f, 3.95f, z, -Pi / 2); Arm(Clinic, 35.94f, 2.9f, -12.8f, Pi / 2); Arm(Office, 59.9f, Gal + 3.0f, 3.2f, Pi / 2); Arm(Bar, 49.9f, 2.9f, 19.0f, Pi / 2);
        foreach (var (x, z) in new[] { (30.9f, -10.9f), (40.9f, -10.9f), (30.9f, 10.9f), (40.9f, 10.9f), (50.4f, -5f), (50.4f, 5f) }) { Dome(Hall, x, 4.37f, z); Dome(Hall, x < 50 ? x : 26.4f, 9.17f, z < 0 ? -10.9f : 10.9f); }
        _eye = Models.Make("exch_eye", _room[Hall]); _eye.Position = new(52.4f - 0.2f, Gal + 6.2f, 0); _eye.Rotation = new(0, -Pi / 2, 0);
        // the officer's monitors show what four of them see
        foreach (int i in new[] { 0, 7, 15, 14 }) { var vp = new SubViewport { Size = new(384, 288), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false }; var c = new Camera3D { Fov = 72, Near = 0.2f, Far = 60 }; vp.AddChild(c); _in.AddChild(vp); _feeds.Add(vp); _feedCam.Add(i); }
        for (int i = 0; i < 12; i++) { var m = new ShaderMaterial { Shader = Mats.Sh("screen") }; m.SetShaderParameter(Sn.Of("tex"), _feeds[(i * 5 + i / 4) % 4].GetTexture()); m.SetShaderParameter(Sn.Of("gain"), 0.9f); _room[Customs].AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(0.53f, 0.36f) }, Position = new(19.18f + i % 4 * 0.62f, 1.215f + i / 4 * 0.44f, 4.815f), Rotation = new(0, Pi, 0), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
    }

    // ---------------------------------------------------------------- outside
    protected override void Outside()
    {
        Models.Make("exch_out", _out); Beacons((new(46, 173, 0), "ff3018"), (new(24, -152, 0), "ff3018"), (new(24, -36, 123), "ff3018"), (new(24, -36, -123), "ff3018"), (new(147, -36, 0), "ff3018"), (new(-99, -36, 0), "ff3018"));
        foreach (var (z, yaw) in new[] { (19.03f, 0f), (-19.03f, Pi) }) Art.Put(_out, Art.StationId(Site), new(46, 41, z), yaw, 25, 5.83f, 0, 1.5f); Art.Put(_out, Art.StationId(Site), new(25.9f, 41, 0), -Pi / 2, 25, 5.83f, 0, 1.5f); foreach (var b in D.Berths) { var at = b.Place(new D3(16.85, 16.25, 1)).V(); Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(b) + 1:00}", Tint), at, -Pi / 2 + b.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f); } Art.Put(_out, Art.Logo("Concord Authority", 200, 5, true), new(25.9f, 24, 0), -Pi / 2, 24, 4.8f, 0, 1.1f);
        foreach (var (x, z, tx) in new[] { (20f, -20f, 46f), (20, 20, 46) }) { var s = new SpotLight3D { SpotRange = 120, SpotAngle = 34, LightEnergy = 26, LightColor = new("ffdca8"), SpotAttenuation = 0.6f }; _out.AddChild(s); s.LookAtFromPosition(new(x, 17, z), new(tx, 70, 0), Vector3.Up); }
    }

    // ---------------------------------------------------------------- each frame
    protected override void See(Vector3 e, int at, bool[] see)
    {
        if (at is < 0 or > 5) see[at = Dock] = true; bool line = e.Y < Gal && Mathf.Abs(e.Z) < 2.6f + (e.X - 24.4f) * 0.62f;
        if (at is Dock or Customs) { see[Dock] = see[Customs] = true; see[Hall] = at == Customs || Mathf.Abs(e.Z) < 5.5f; } if (at == Hall) { see[Customs] = e.Y < Gal; see[Dock] = line; }
    }
    /// <summary>The security pictures change once every few seconds.</summary>
    protected override void Live_(float dt, Player p, bool near, Vector3 eye)
    {
        if (!near || !_seen[Customs] || eye.X <= 14 || eye.X >= 25 || _turn % 5 != 0) return; int i = _turn / 5 % _feeds.Count; var h = _cams[_feedCam[i]].head; _feeds[i].GetChild<Camera3D>(0).GlobalTransform = new Transform3D(h.GlobalBasis.Orthonormalized(), h.GlobalPosition + h.GlobalBasis * new Vector3(0, 0, -0.25f)); _feeds[i].RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
    protected override void Motion(float dt, Player p, bool near, Vector3 eye)
    {
        if (!near || !_seen[Hall]) return; var ball = _eye.GetChild(0) as Node3D; var to = _eye.Transform.Basis.Inverse() * (eye - _eye.Position); if (ball == null || to.Z <= 0.5f) return;
        var n = new Vector3(Mathf.Clamp(-Mathf.Atan2(to.Y, to.Z), -0.4f, 0.4f), Mathf.Clamp(Mathf.Atan2(to.X, to.Z), -0.45f, 0.45f), 0); n = ball.Rotation.MoveToward(n, dt * 0.35f); if ((n - ball.Rotation).LengthSquared() > 1e-6f) ball.Rotation = n;
    }
}
