using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Exchange: the rooms are models from art/exchange.py; this adds the light, the living displays, the signs, the doors and the cameras that watch you.</summary>
public partial class ExchangeView : StationView
{
    const int Dock = 0, Customs = 1, Hall = 2, Clinic = 3, Bar = 4, Office = 5; const float Gal = (float)StructureDef.GalY, Px = (float)StructureDef.PostX, Pi = Mathf.Pi;
    static readonly string[] Model = { "exch_docks", "exch_customs", "exch_hall", "exch_clinic", "exch_bar", "exch_office" };
    readonly Node3D[] _room = new Node3D[6]; readonly bool[] _seen = new bool[6]; readonly ReflectionProbe[] _probe = new ReflectionProbe[6]; readonly int[] _settle = new int[6];
    readonly List<(Live l, int room)> _screens = new(); readonly List<(Node3D head, MeshInstance3D led, Vector3 fwd, int room)> _cams = new(); Node3D _eye = null!;
    readonly List<(Node3D l, Node3D r, Vector3 at, int a, int b)> _doors = new(); readonly float[] _open = new float[3]; readonly List<SubViewport> _feeds = new(); readonly List<int> _feedCam = new(); float _tick; int _turn; readonly List<ShaderMaterial> _tape = new(); string _who = "";
    public override float Haze => 0.005f;

    // ---------------------------------------------------------------- inside
    protected override void Interior()
    {
        for (int i = 0; i < 6; i++) { _in.AddChild(_room[i] = new Node3D()); Models.Make(Model[i], _room[i]); _seen[i] = true; }
       
        Lights(); Displays(); Signs(); Doors(); Cameras();
        for (int i = 0; i < 6; i++)
        {   // what the polished surfaces reflect; also the light that has bounced about
            var b = D.Rooms[i].Box; var (tint, e, y) = i switch { Dock => ("ead9bb", 0.34f, 2.2f), Customs => ("e8d8bd", 0.26f, 1.7f), Hall => ("ead9bb", 0.34f, 3.2f), Clinic => ("dcefe8", 0.34f, 1.7f), Bar => ("ff9a58", 0.16f, 1.7f), _ => ("ffd9a8", 0.28f, Gal + 1.7f) };
            var c = b.Center.V(); var at = new Vector3(i == Hall ? 30 : c.X, y, i == Hall ? 4 : c.Z + 0.4f); var p = new ReflectionProbe { Position = c, Size = b.Size.V() + new Vector3(0.5f, 0.3f, 0.5f), OriginOffset = at - c, Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new(tint), AmbientColorEnergy = e, MaxDistance = 60, EnableShadows = i == Hall }; _room[i].AddChild(p); _probe[i] = p; if (i == Dock) Halls(p);
        }
    }
    void Omni(int room, float x, float y, float z, string c, float e, float r, bool sh = false) => _room[room].AddChild(new OmniLight3D { Position = new(x, y, z), LightColor = new(c), LightEnergy = e * (room switch { Bar => 2.1f, Office => 2.0f, _ => 1 }), OmniRange = r, OmniAttenuation = 1.1f, ShadowEnabled = sh, LightSize = 0.1f, LightSpecular = room is Office ? 0.12f : room == Bar ? 0.03f : 0, LightVolumetricFogEnergy = 0.5f });
    void Beam(int room, float x, float y, float z, float tx, float ty, float tz, string c, float e, float r, float angle, bool sh, float size = 0.3f) { var s = new SpotLight3D { LightColor = new(c), LightEnergy = e, SpotRange = r, SpotAngle = angle, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.7f, ShadowEnabled = sh, LightSize = size, LightSpecular = 0, ShadowBias = 0.04f, LightVolumetricFogEnergy = 0.8f }; _room[room].AddChild(s); var at = new Vector3(x, y, z); var to = new Vector3(tx, ty, tz); s.LookAtFromPosition(at, to, Mathf.Abs((to - at).Normalized().Y) > 0.98f ? Vector3.Forward : Vector3.Up); }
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
    Live Screen(int room, Vector3 at, float yaw, float w, float h, int px, int py, Action<Pen> draw) { var l = Live.Make(_room[room], new Transform3D(new Basis(Vector3.Up, yaw), at), w, h, px, py, draw); _screens.Add((l, room)); return l; }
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
        void Strip(Vector3 c, float yaw, float len, float from) { var m = new ShaderMaterial { Shader = Mats.Sh("ticker") }; m.SetShaderParameter("tex", vp.GetTexture()); m.SetShaderParameter("metres", len); m.SetShaderParameter("turns", len / 17.07f); m.SetShaderParameter("start", from); _tape.Add(m); _room[Hall].AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(len, 0.4f) }, Transform = new Transform3D(new Basis(Vector3.Up, yaw), c), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        const float y = Gal - 0.2f, e = 8.4f - 0.06f; Strip(new(38.4f, y, -e), 0, 19.9f, 0); Strip(new(38.4f, y, e), Pi, 19.9f, 0.3f); Strip(new(28.46f, y, 0), Pi / 2, 16.6f, 0.6f); foreach (var s in new[] { -1f, 1f }) Strip(new(48.34f, y, s * 5.17f), -Pi / 2, 6.3f, s * 0.2f);
    }
    StationState St => _w.Econ.St(Site.Id);
    static readonly Color Amber = new("ffb347"), Cream = new("f3e3c4"), Up = new("6fe39a"), Down = new("ff7a5a"), Night = new("070b12"), Sky = new("8fc8f0");
    static readonly string[] Roman = { "I", "II" };
    void Head(Pen p, string t, string right = "") { p.R(0, 0, p.W, p.H, Night); p.R(0, 0, p.W, 92, new("15243a")); p.T(Type.Bold, t, 26, 67, 62, Cream, -1, 4); if (right != "") p.T(Type.Text, right, p.W - 26, 64, 42, new Color(Cream, 0.7f), 1, 2); p.R(0, 92, p.W, 4, new("c9974a")); }
    /// <summary>Prices, one good to a line. The arrow compares with what the good is normally worth.</summary>
    void Board(Pen p, int page)
    {
        Head(p, "PRICES", "PAY / ASK"); var s = St; int i = 0; foreach (var g in s.Target.Keys.Where(x => Items.Get(x).Bulk >= 3).OrderBy(x => Items.Get(x).Name).Skip(page * 8).Take(8))
        { float y = 112 + i++ * 97; double r = s.Mid(g) / Items.Get(g).Price; var c = r > 1.15 ? Up : r < 0.85 ? Down : Amber; if (i % 2 == 0) p.R(0, y - 4, p.W, 97, new Color(1, 1, 1, 0.025f)); p.Tex(ItemArt.Icon(g), 14, y + 6, 78, 78); p.T(Type.Bold, Items.Get(g).Name, 106, y + 62, Pen.Fit(Type.Bold, Items.Get(g).Name, 250, 50), Cream); p.T(Type.Bold, $"{s.Bid(g)}", 486, y + 64, 60, c, 1); p.T(Type.Bold, $"{s.Ask(g)}", 628, y + 64, 60, new Color(c, 0.75f), 1); float m = 655, q = y + 44; if (r > 1.15) p.P(c, m - 13, q + 10, m + 13, q + 10, m, q - 14); else if (r < 0.85) p.P(c, m - 13, q - 10, m + 13, q - 10, m, q + 14); else p.R(m - 10, q - 2, 20, 5, c); }
    }
    void Wanted(Pen p) { Head(p, "IN DEMAND", "today"); var s = St; int i = 0; foreach (var g in s.Used.Keys.Where(x => Items.Get(x).Bulk >= 3).OrderBy(s.Ratio).Take(4)) { float y = 112 + i++ * 196; p.R(16, y, p.W - 32, 182, new("0f1826")); p.Tex(ItemArt.Icon(g), 30, y + 18, 146, 146); p.T(Type.Bold, Items.Get(g).Name, 196, y + 74, Pen.Fit(Type.Bold, Items.Get(g).Name, 440, 62), Cream); p.T(Type.Bold, $"{s.Bid(g)}", 196, y + 152, 78, Amber); p.T(Type.Text, "credits paid per unit", 350, y + 146, 36, new Color(Cream, 0.6f)); } }
    string Place(string id) => _w.Site(id)?.Name ?? "";
    void Traffic(Pen p) { Head(p, "DUE IN", Clock()); int i = 0; foreach (var t in _w.Econ.Traders.Where(t => t.To == Site.Id && t.Eta > _w.Now).OrderBy(t => t.Eta).Take(6)) { float y = 112 + i++ * 130; p.R(16, y, p.W - 32, 118, new("0f1826")); p.T(Type.Bold, t.Name, 34, y + 52, Pen.Fit(Type.Bold, t.Name, 420, 48), Cream); p.T(Type.Text, t.Qty > 0 && Items.Has(t.Good) ? $"{t.Qty} {Items.Get(t.Good).Name.ToLower()}" : "in ballast", 34, y + 98, 38, new Color(Cream, 0.65f)); p.T(Type.Bold, $"{Math.Max(1, (int)((t.Eta - _w.Now) / 60))} min", p.W - 36, y + 78, 58, Amber, 1); } if (i == 0) p.T(Type.Bold, "NO TRAFFIC", p.W / 2, 480, 70, Amber, 0, 4); }
    string Clock() { int m = (int)(_w.Now / 60) % 1440; return $"{m / 60:00}:{m % 60:00}"; }
    /// <summary>The big board over the entrance: every ship on its way here or leaving.</summary>
    void Movements(Pen p)
    {
        p.R(0, 0, p.W, p.H, Night); p.R(0, 0, p.W, 100, new("15243a")); p.T(Type.Bold, "SHIP MOVEMENTS", 40, 74, 72, Cream, -1, 6); p.T(Type.Bold, Clock(), p.W - 40, 76, 80, Amber, 1, 4); var h = new Color(Cream, 0.5f); foreach (var (t, x) in new[] { ("Due", 40f), ("Ship", 220), ("From", 660), ("To", 980), ("Cargo", 1300) }) p.T(Type.Text, t, x, 146, 36, h, -1, 2); p.R(0, 158, p.W, 3, new("c9974a"));
        int i = 0; foreach (var t in _w.Econ.Traders.Where(t => t.Eta > _w.Now && (t.To == Site.Id || t.From == Site.Id)).OrderBy(t => t.Eta).Take(9))
        { float y = 166 + i++ * 72; bool inb = t.To == Site.Id; var c = inb ? Amber : Sky; if (i % 2 == 0) p.R(0, y, p.W, 72, new Color(1, 1, 1, 0.03f)); int m = (int)(t.Eta / 60) % 1440; p.T(Type.Bold, $"{m / 60:00}:{m % 60:00}", 40, y + 53, 52, c); p.T(Type.Bold, t.Name, 220, y + 53, Pen.Fit(Type.Bold, t.Name, 410, 48), Cream); foreach (var (id, x) in new[] { (t.From, 660f), (t.To, 980) }) p.T(Type.Bold, id == Site.Id ? "Here" : Place(id), x, y + 53, Pen.Fit(Type.Bold, Place(id), 300, 46), id == Site.Id ? c : Cream); var g = t.Qty > 0 && Items.Has(t.Good) ? Items.Get(t.Good).Name : "Empty"; p.T(Type.Text, g, 1300, y + 53, Pen.Fit(Type.Text, g, 310, 44), new Color(Cream, 0.8f)); }
        if (i == 0) p.T(Type.Bold, "NO MOVEMENTS", p.W / 2, 480, 90, Amber, 0, 6);
    }
    void Jobs5(Pen p) { p.R(0, 0, p.W, p.H, Night); int i = 0; foreach (var c in St.Board.Take(5)) { float y = 8 + i++ * 90; p.R(14, y, p.W - 28, 80, new("0e1a2b")); p.Tex(ItemArt.Icon(c.Good != "" && Items.Has(c.Good) ? c.Good : "recorder"), 24, y + 5, 70, 70); p.T(Type.Bold, c.Title, 116, y + 56, Pen.Fit(Type.Bold, c.Title, p.W - 420, 50), Cream); p.T(Type.Bold, $"{c.Pay:#,0} cr", p.W - 34, y + 58, 52, Amber, 1); } if (i == 0) p.T(Type.Bold, "NOTHING POSTED", p.W / 2, 250, 70, Amber, 0, 4); }
    void Tape(Pen p) { p.R(0, 0, p.W, p.H, Colors.Black); var s = St; float x = 30; foreach (var g in s.Target.Keys.Where(k => Items.Get(k).Bulk >= 3).OrderBy(k => Items.Get(k).Name)) { double r = s.Mid(g) / Items.Get(g).Price; var c = r > 1.15 ? Up : r < 0.85 ? Down : Amber; string n = Items.Get(g).Name.ToUpper(), v = $"{s.Bid(g)}"; float w = Pen.Len(Type.Bold, n, 78, 3) + Pen.Len(Type.Bold, v, 78, 3) + 110; if (x + w > 4080) break; p.T(Type.Bold, n, x, 76, 78, Cream, -1, 3); x += Pen.Len(Type.Bold, n, 78, 3) + 24; p.T(Type.Bold, v, x, 76, 78, c, -1, 3); x += Pen.Len(Type.Bold, v, 78, 3) + 86; } }
    /// <summary>Customs knows who you are.</summary>
    void Logged(Pen p)
    {
        Head(p, "CONCORD AUTHORITY", Clock()); var sh = _w.Ships.FirstOrDefault(s => s.Owner == _w.Players[0].Id && s.Dock == DockState.Docked && s.DockedAt == Site.Id); p.T(Type.Text, "Admitted", 30, 158, 40, new Color(Cream, 0.6f)); p.T(Type.Bold, _who == "" ? "Nobody" : _who, 30, 236, Pen.Fit(Type.Bold, _who == "" ? "Nobody" : _who, 620, 88), Cream); p.T(Type.Text, "Ship", 30, 300, 40, new Color(Cream, 0.6f)); p.T(Type.Bold, sh == null ? "None in berth" : sh.Name, 30, 366, 66, Amber); p.T(Type.Text, "Transponder, face and gait on file.", 30, 450, 42, new Color(Cream, 0.75f));
        float cx = 830, cy = 290; p.Ring(cx, cy, 130, new("c9974a"), 5); for (int i = 0; i < 24; i++) { float a = Mathf.Tau * i / 24; p.Ln(cx + Mathf.Cos(a) * 116, cy + Mathf.Sin(a) * 116, cx + Mathf.Cos(a) * 130, cy + Mathf.Sin(a) * 130, new("c9974a"), 4); } p.O(cx, cy - 34, 38, Sky); p.O(cx, cy + 78, 70, Sky); p.R(cx - 80, cy + 78, 160, 90, Night); p.T(Type.Text, "match 99.2%", cx, 468, 36, Up, 0);
    }

    // ---------------------------------------------------------------- signs
    static Texture2D Cut(string t, int w = 1600, int h = 200, float track = 14, string col = "e2b25c") => Art.Bake($"cut{t}{w}{h}{col}", w, h, p => { int s = Pen.Fit(Type.Serif, t, w - 40, (int)(h * 0.92f), track); p.T(Type.Serif, t, w / 2f, h / 2f + s * 0.31f, s, new(col), 0, track); });
    void Set(int room, Texture2D t, float x, float y, float z, float yaw, float w, float h, float worn = 0, float glow = 0) => Art.Put(_room[room], t, new(x, y, z), yaw, w, h, worn, glow);
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi;   // the way each wall faces: l looks along +x
        Gates(); Screen(Dock, new(8.125f, 2.43f, 0), l, 4.5f, 1.8f, 1500, 600, Berths_); foreach (var q in new[] { -1f, 1f }) Screen(Dock, new(12, 3.15f, q * 79.9f), q > 0 ? b : f, 4.9f, 2.6f, 1640, 870, Movements); Set(Dock, Cut("CUSTOMS AND EXCHANGE", 2200, 180, 20), 15.94f, 3.93f, 0, r, 5.2f, 0.425f, 0, 0.6f); Set(Dock, Cut("BERTH DESK", 1400, 180, 20), 8.06f, 3.93f, 0, l, 3.2f, 0.41f, 0, 0.6f);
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
    /// <summary>A sign on its own thin board.</summary>
    void Plaque(int room, Texture2D t, float x, float y, float z, float yaw, float w, float h, float glow) { var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), new(x, y, z)) }; k.Box(new(0, 0, -0.04f), new(w + 0.08f, h + 0.08f, 0.07f), Models.Mat("glass_dark")); k.Build(_room[room]); Art.Put(_room[room], t, new(x, y, z), yaw, w, h, 0, glow); }
    void Hanging(Texture2D front, Texture2D back, float x, float y, float z, float w, float h, float h2) { var k = new Kit(); var br = Mats.Get("copper"); k.Box(new(x, y, z), new(0.07f, h + 0.08f, w + 0.08f), Models.Mat("glass_dark")); foreach (var q in new[] { -0.6f, 0.6f }) k.Cyl(new(x, y + h / 2, z + q), new(x, 4.4f, z + q), 0.012f, br); k.Build(_room[Hall]); Set(Hall, front, x - 0.037f, y, z, -Pi / 2, w, h, 0, 1.0f); Set(Hall, back, x + 0.037f, y, z, Pi / 2, w, h2, 0, 1.0f); }

    /// <summary>A board hung across the docks on two rods.</summary>
    void Hang(int room, Texture2D t, float x, float y, float z, float yaw, float w, float h) { var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), new(x, y, z)) }; k.Box(new(0, 0, -0.035f), new(w + 0.08f, h + 0.08f, 0.06f), Models.Mat("glass_dark")); foreach (var q in new[] { -w / 2 + 0.2f, w / 2 - 0.2f }) k.Cyl(new(q, h / 2, -0.03f), new(q, 5.15f - y, -0.03f), 0.012f, Models.Mat("brass")); k.Build(_room[room]); Set(room, t, x, y, z, yaw, w, h, 0, 1.0f); }
    /// <summary>Over each bay's door what is in it; standing out from the wall beside it, its number, to be read from the far end.</summary>
    void Gates()
    {
        foreach (var b in D.Belts)
        {
            var c = b.Box.Center.V(); float w = (float)b.Box.Size.X, l = (float)b.Box.Size.Z; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool fwd = b.Vel.Z > 0; void V(float u, float v) { st.SetUV(new(u * w, v * l)); st.SetNormal(Vector3.Up); float s = fwd ? 1 : -1; st.AddVertex(new(c.X + (u - 0.5f) * w * s, 0.004f, c.Z + (v - 0.5f) * l * s)); }
            foreach (var (u, v) in new[] { (0f, 0f), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) }) V(u, v); var m = new ShaderMaterial { Shader = Mats.Sh("belt") }; m.SetShaderParameter("speed", (float)StructureDef.BeltSpeed); m.SetShaderParameter("grime", GD.Load<Texture2D>("res://textures/grime_col.jpg")); _room[Dock].AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        foreach (var b in D.Berths)
        {
            int i = D.Berths.IndexOf(b); float yaw = Pi / 2 + b.Turn * Pi / 2; var at = b.Place(new D3(16.4 + 0.045, 3.93, 0)).V(); Screen(Dock, at, yaw, 3.9f, 0.8f, 1400, 287, p => Gate(p, i));
            var c = b.Place(new D3(16.4 + 0.62, 3.0, 2.75)).V(); var k = new Kit(); k.Box(c, new(0.94f, 0.94f, 0.09f), Models.Mat("paint_navy")); k.Box(c, new(0.98f, 0.98f, 0.05f), Models.Mat("brass")); k.Cyl(b.Place(new D3(16.4, 3.0, 2.75)).V(), c, 0.03f, Models.Mat("brass")); k.Build(_room[Dock]); foreach (var q in new[] { 0f, Pi }) Set(Dock, Number(i + 1), c.X, c.Y, c.Z + (q == 0 ? 0.05f : -0.05f), q, 0.84f, 0.84f, 0, 0.9f);
        }
    }
    static Texture2D Number(int n) => Art.Bake($"gate{n}", 400, 400, p => p.T(Type.Block, $"{n:00}", 200, 318, 340, new("f0e2b8"), 0, 4));
    /// <summary>What a bay is doing, in a few words.</summary>
    (string who, string what, Color c) State(int i)
    {
        var s = _w.InBay(Site.Id, i); if (s != null) return (s.Name, s.Dock switch { DockState.Free => "Cleared to land", DockState.Settling or DockState.Lowering => "Coming down", DockState.Recall => "Coming up from storage", DockState.Raising => "Leaving", _ => "In berth" }, s.Dock == DockState.Docked ? Up : Amber); var t = _w.CallerIn(Site.Id, i); if (t == null) return ("", "Free", new Color(Cream, 0.55f)); int m = Math.Max(1, (int)((t.Leaves - _w.Now) / 60));
        return (t.Name, t.Call switch { Visit.Inbound => "Cleared to land", Visit.Lowering => "Coming down", Visit.Raising or Visit.Outbound => "Leaving", _ => t.Port == t.From && t.Leaves > _w.Now ? $"Leaves in {m} min" : "Unloading" }, t.Call == Visit.Berthed ? Sky : Amber);
    }
    void Gate(Pen p, int i) { var (who, what, c) = State(i); p.R(0, 0, p.W, p.H, Night); p.R(0, 0, 270, p.H, new("15243a")); p.T(Type.Block, $"{i + 1:00}", 135, 235, 260, Cream, 0, 4); if (who == "") p.T(Type.Bold, "FREE", 320, 190, 150, c, -1, 6); else { p.T(Type.Bold, who, 320, 130, Pen.Fit(Type.Bold, who, 1040, 120), Cream); p.T(Type.Text, what, 322, 230, 78, c); } }
    /// <summary>The board behind the berth desk: all the bays at once.</summary>
    void Berths_(Pen p)
    {
        p.R(0, 0, p.W, p.H, Night); int n = D.Berths.Count, rows = (n + 1) / 2; float h = p.H / rows; for (int i = 0; i < n; i++) { var (who, what, c) = State(i); float x = i % 2 == 0 ? 0 : p.W / 2, y = i / 2 * h; p.R(x + 8, y + 8, p.W / 2 - 16, h - 16, new("0f1a2b")); p.R(x + 8, y + 8, 130, h - 16, new("1b3050")); p.T(Type.Block, $"{i + 1:00}", x + 73, y + h / 2 + 42, 118, Cream, 0, 2); p.T(Type.Bold, who == "" ? "Free" : who, x + 160, y + h / 2 + (who == "" ? 22 : 0), Pen.Fit(Type.Bold, who == "" ? "Free" : who, 560, 60), who == "" ? c : Cream); if (who != "") p.T(Type.Text, what, x + 160, y + h / 2 + 48, 42, c); }
    }
    /// <summary>The docks are too long for one reflection: three more along them.</summary>
    void Halls(ReflectionProbe p) { p.Size = new(8.5f, 5.5f, 41); foreach (var z in new[] { -60f, 60f }) { var q = (ReflectionProbe)p.Duplicate(); q.Position = new(12, 2.6f, z); q.Size = new(8.5f, 5.5f, 80); _room[Dock].AddChild(q); } }

    // ---------------------------------------------------------------- the bays
    protected override DockStyle Docks() => new("exch_bay", "e6ecf2", "b9c2cc", Signs: b =>
    {
        const float l = Pi / 2, r = -Pi / 2; b.Sign(Art.StationId(Site), 5.4f, 6.9f, -15.955f, 0, 10.5f, 2.45f, 0.2f, 0.25f); b.Sign(Art.Bay(b.No, Tint), -6.6f, 6.1f, -15.955f, 0, 6.0f, 3.86f, 0.15f); b.Sign(Art.Logo(b.I % 2 == 0 ? "Concord Authority" : Site.Companies[b.I / 2 % 3], 200, 5, true), 2, 6.4f, 15.955f, Pi, 9, 1.8f, 0.15f); b.Sign(Art.Logo("Ansel Freight", 256, 4.2f, true), -11.955f, 4.9f, 5.95f, l, 4.2f, 1.0f, 0.4f);
        b.Plaque(Art.Way(Tint, ("walk", "CUSTOMS AND EXCHANGE", b.B.Turn == 0 == b.B.At.Z > 0 ? "right" : "left")), 15.82f, 3.98f, 0, r, 3.9f, 0.61f, 1.1f); b.Sign(Art.Caution("MIND THE STEP", "Liability is yours.", "warn"), 5.2f, 0.7f, 2.012f, 0, 0.8f, 0.45f, 0.2f); b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, l, 1.8f, 1.01f, 0.2f); b.Sign(Art.Plate("BERTH CONTROL", "15243a", "f0e2b8", null, 512), -9.58f, 2.65f, -0.4f, l, 1.5f, 0.21f);
        foreach (var z in new[] { -11.9f, 11.9f }) b.Sign(Poster(b.I + (z > 0 ? 3 : 0)), 15.955f, 1.95f, z, r, 1.4f, 2.1f, 0.25f);
    });
    protected override Node3D Home(int room) => room < 6 ? _room[room] : base.Home(room);
    protected override bool BaySeen(BayView b, Vector3 eye, int room)
    {
        if (room == b.B.Room) return true; var door = b.B.Place(new D3(16.4, 0, 0)).V(); float dz = Mathf.Abs(eye.Z - door.Z); if (room == Dock) return dz < 34; if (room == Customs) return eye.X < 18.5f && dz < 22;
        return room > Office && Bays[room - 6].B.Turn != b.B.Turn && dz < 24;   // across the docks, through two windows
    }

    // ---------------------------------------------------------------- doors that open by themselves
    void Doors()
    {
        foreach (var (i, b, room, name) in new[] { (0, D.Doors[2].Box, Clinic, "exch_leaf_clinic"), (1, D.Doors[3].Box, Bar, "exch_leaf"), (2, D.Doors[4].Box, Office, "exch_leaf") })
        {
            bool x = b.Size.X > b.Size.Z; var n = new Node3D { Position = new((float)b.Center.X, (float)b.Min.Y, (float)b.Center.Z), Rotation = new(0, x ? 0 : Pi / 2, 0) }; _in.AddChild(n); var l = Models.Make(name, n); var r = Models.Make(name, n); r.Rotation = new(0, Pi, 0); _doors.Add((l, r, n.Position, Hall, room)); Leaves(i, 0);
        }
    }
    void Leaves(int i, float o) { var (l, r, _, _, _) = _doors[i]; l.Position = new(-0.5f - o * 0.97f, 0, 0); r.Position = new(0.5f + o * 0.97f, 0, 0); }

    // ---------------------------------------------------------------- cameras
    void Cameras()
    {
        void Arm(int room, float x, float y, float z, float yaw) { var n = Models.Make("camera", _room[room]); var at = new Transform3D(new Basis(Vector3.Up, yaw), Vector3.Zero); n.Transform = at with { Origin = new Vector3(x, y, z) + at.Basis * new Vector3(0, 0, -0.28f) }; var h = Models.Part(n, "head"); foreach (var part in n.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)part).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; var led = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.008f, Height = 0.016f }, Position = new(0.03f, 0.03f, -0.152f), MaterialOverride = Mats.Glow("ff2a16", 6), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; h.AddChild(led); _cams.Add((h, led, at.Basis * Vector3.Forward, room)); }
        void Dome(int room, float x, float y, float z) { var n = Models.Make("camdome", _room[room]); n.Position = new(x, y, z); n.AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.012f, Height = 0.024f }, Position = new(0.04f, -0.135f, 0.02f), MaterialOverride = Mats.Glow("ff2a16", 5), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
        // yaw 0 looks along -z, so the wall it hangs from is behind it at +z
        foreach (var x in new[] { 28.4f, 38.4f, 48.4f }) { Arm(Hall, x, 6.9f, -8.08f, Pi); Arm(Hall, x, 6.9f, 8.08f, 0); } foreach (var x in new[] { 33.4f, 43.4f }) { Arm(Hall, x, 3.55f, -8.08f, Pi); Arm(Hall, x, 3.55f, 8.08f, 0); } Arm(Hall, 52.32f, 8.35f, -2.2f, Pi / 2); Arm(Hall, 52.32f, 8.35f, 2.2f, Pi / 2);
        Arm(Customs, 16.5f, 3.0f, -3.4f, -Pi / 2); Arm(Customs, 16.5f, 3.0f, 3.4f, -Pi / 2); Arm(Customs, 23.9f, 3.0f, -3.4f, Pi / 2); Arm(Customs, 23.9f, 3.0f, 3.4f, Pi / 2); Arm(Dock, 15.9f, 4.0f, 6.2f, Pi / 2); Arm(Dock, 15.9f, 4.0f, -6.2f, Pi / 2); foreach (var z in new[] { -62f, -30f, 30f, 62f }) Arm(Dock, 8.1f, 3.95f, z, -Pi / 2); Arm(Clinic, 35.94f, 2.9f, -12.8f, Pi / 2); Arm(Office, 59.9f, Gal + 3.0f, 3.2f, Pi / 2); Arm(Bar, 49.9f, 2.9f, 19.0f, Pi / 2);
        foreach (var (x, z) in new[] { (30.9f, -10.9f), (40.9f, -10.9f), (30.9f, 10.9f), (40.9f, 10.9f), (50.4f, -5f), (50.4f, 5f) }) { Dome(Hall, x, 4.37f, z); Dome(Hall, x < 50 ? x : 26.4f, 9.17f, z < 0 ? -10.9f : 10.9f); }
        _eye = Models.Make("exch_eye", _room[Hall]); _eye.Position = new(52.4f - 0.2f, Gal + 6.2f, 0); _eye.Rotation = new(0, -Pi / 2, 0);
        // the officer's monitors show what four of them see
        foreach (int i in new[] { 0, 7, 15, 14 }) { var vp = new SubViewport { Size = new(384, 288), RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, HandleInputLocally = false }; var c = new Camera3D { Fov = 72, Near = 0.2f, Far = 60 }; vp.AddChild(c); _in.AddChild(vp); _feeds.Add(vp); _feedCam.Add(i); }
        for (int i = 0; i < 12; i++) { var m = new ShaderMaterial { Shader = Mats.Sh("screen") }; m.SetShaderParameter("tex", _feeds[(i * 5 + i / 4) % 4].GetTexture()); m.SetShaderParameter("gain", 0.9f); _room[Customs].AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(0.53f, 0.36f) }, Position = new(19.18f + i % 4 * 0.62f, 1.215f + i / 4 * 0.44f, 4.815f), Rotation = new(0, Pi, 0), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); }
    }

    // ---------------------------------------------------------------- outside
    protected override void Outside()
    {
        Models.Make("exch_out", _out); Beacons((new(46, 173, 0), "ff3018"), (new(24, -152, 0), "ff3018"), (new(24, -36, 123), "ff3018"), (new(24, -36, -123), "ff3018"), (new(147, -36, 0), "ff3018"), (new(-99, -36, 0), "ff3018"));
        foreach (var (z, yaw) in new[] { (19.03f, 0f), (-19.03f, Pi) }) Art.Put(_out, Art.StationId(Site), new(46, 41, z), yaw, 25, 5.83f, 0, 1.5f); Art.Put(_out, Art.StationId(Site), new(25.9f, 41, 0), -Pi / 2, 25, 5.83f, 0, 1.5f); foreach (var b in D.Berths) { var at = b.Place(new D3(16.85, 16.25, 1)).V(); Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(b) + 1:00}", Tint), at, -Pi / 2 + b.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f); } Art.Put(_out, Art.Logo("Concord Authority", 200, 5, true), new(25.9f, 24, 0), -Pi / 2, 24, 4.8f, 0, 1.1f);
        foreach (var (x, z, tx) in new[] { (20f, -20f, 46f), (20, 20, 46) }) { var s = new SpotLight3D { SpotRange = 120, SpotAngle = 34, LightEnergy = 26, LightColor = new("ffdca8"), SpotAttenuation = 0.6f }; _out.AddChild(s); s.LookAtFromPosition(new(x, 17, z), new(tx, 70, 0), Vector3.Up); }
    }

    // ---------------------------------------------------------------- each frame
    /// <summary>Which rooms can be seen from where the eye is. The others are not drawn at all.</summary>
    void Look(Vector3 e)
    {
        int at = D.RoomAt(new(e.X, e.Y, e.Z)); var see = new bool[6]; if (at is < 0 or > 5) at = Dock; see[at] = true;
        bool line = e.Y < Gal && Mathf.Abs(e.Z) < 2.6f + (e.X - 24.4f) * 0.62f; if (at is Dock or Customs) { see[Dock] = see[Customs] = true; see[Hall] = at == Customs || Mathf.Abs(e.Z) < 5.5f; } if (at == Hall) { see[Customs] = e.Y < Gal; see[Dock] = line; }
        for (int i = 0; i < 3; i++) if (_open[i] > 0.001f) { if (see[Hall]) see[_doors[i].b] = true; if (at == _doors[i].b) see[Hall] = true; }
        for (int i = 0; i < 6; i++) { if (_seen[i] != see[i]) { _seen[i] = see[i]; _room[i].Visible = see[i]; } if (see[i] && _settle[i] < 3 && ++_settle[i] == 3) _probe[i].OriginOffset += new Vector3(0, 0.001f, 0); }
    }
    protected override void Busy(float dt, Player p, bool near)
    {
        if (!_in.Visible) return; _who = p.Name; var eye = Eye_; Look(eye);
        for (int i = 0; i < 3; i++) { var d = eye - new Vector3(0, 1.6f, 0) - _doors[i].at; float want = near && Mathf.Abs(d.Y) < 1.5f && new Vector2(d.X, d.Z).Length() < 2.9f ? 1 : 0, o = Mathf.MoveToward(_open[i], want, dt * 2.6f); if (o != _open[i]) { if (_open[i] == 0) Sound?.Invoke("door", 0.5f); _open[i] = o; Leaves(i, Mathf.SmoothStep(0, 1, o)); } }
        // every camera in the room turns to follow whoever is in it, as far as its arm allows
        if (near) foreach (var (head, led, fwd, room) in _cams) if (_seen[room])
        {
            var par = head.GetParent<Node3D>(); var to = par.Transform.Basis.Inverse() * (eye - par.Position); bool sees = to.Length() < 26 && to.Z < 0.3f * to.Length(); float yaw = sees ? Mathf.Clamp(Mathf.Atan2(-to.X, -to.Z), -1.5f, 1.5f) : 0.7f * Mathf.Sin(T * 0.25f + par.Position.X), pitch = sees ? Mathf.Clamp(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), -1.2f, 0.4f) : -0.35f;
            var r = head.Rotation; var n = new Vector3(Mathf.MoveToward(r.X, pitch, dt * 0.9f), Mathf.MoveToward(r.Y, yaw, dt * 1.1f), 0); if ((n - r).LengthSquared() > 1e-6f) head.Rotation = n; led.Visible = sees || Mathf.PosMod(T + par.Position.X, 2) < 1.6f;
        }
        if (near && _seen[Hall]) { var ball = _eye.GetChild(0) as Node3D; var to = _eye.Transform.Basis.Inverse() * (eye - _eye.Position); if (ball != null && to.Z > 0.5f) { var n = new Vector3(Mathf.Clamp(-Mathf.Atan2(to.Y, to.Z), -0.4f, 0.4f), Mathf.Clamp(Mathf.Atan2(to.X, to.Z), -0.45f, 0.45f), 0); n = ball.Rotation.MoveToward(n, dt * 0.35f); if ((n - ball.Rotation).LengthSquared() > 1e-6f) ball.Rotation = n; } }
        // screens change once a second, one of them a frame; the security pictures once every few seconds
        if ((_tick += dt) > 0.12f) { _tick = 0; _turn++; var (l, room) = _screens[_turn % _screens.Count]; if (_seen[room]) l.Refresh(); if (near && _seen[Customs] && eye.X > 14 && eye.X < 25 && _turn % 5 == 0) { int i = _turn / 5 % _feeds.Count; var h = _cams[_feedCam[i]].head; _feeds[i].GetChild<Camera3D>(0).GlobalTransform = new Transform3D(h.GlobalBasis.Orthonormalized(), h.GlobalPosition + h.GlobalBasis * new Vector3(0, 0, -0.25f)); _feeds[i].RenderTargetUpdateMode = SubViewport.UpdateMode.Once; } }
    }
}
