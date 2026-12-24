using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Hud : Control
{
    public Aim? Aimed;
    public Main M = null!; public Camera3D Cam = null!; public Quat Inv = Quat.Identity; public D3 EyeW; readonly List<(string t, double at, bool ship)> _msg = new(); string _say = ""; double _sayAt; double _now; static Font F => Type.Text; double _fl = -9; /// <summary>Another quick slot is in hand.</summary>
    public void Flash() => _fl = _now;
    double _washAt = -9; bool _washIn;
    /// <summary>The light changing as the drive takes hold or lets go: a pale wash over the view that fades in half a second.</summary>
    public void Wash(bool into) { _washAt = _now; _washIn = into; }
    static readonly Color Ink = new("d8d2c0"), Dim = new(0.85f, 0.82f, 0.75f, 0.45f), Amber = new("f2a33a"), Red = new("ff4a2c"), Cyan = new("6fc7d8");
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d) => _now += d;
    public void Msg(string t, bool ship = false) { if (_msg.Count > 0 && _msg[^1].t == t && _now - _msg[^1].at < 3) return; _msg.Add((t, _now, ship)); if (_msg.Count > 6) _msg.RemoveAt(0); }
    readonly List<(string who, string t, double at, bool mine, bool syn)> _chat = new(); /// <summary>Somebody said something: name, new line, words. On the syndicate's channel the name is in its colour.</summary>
    /// <summary>What has been said since joining, oldest first.</summary>
    public IReadOnlyList<(string who, string t, double at, bool mine, bool syn)> ChatLog => _chat;
    public void Heard(string t, bool mine, bool syn = false) { int i = t.IndexOf('\n'); _chat.Add((i < 0 ? "" : t[..i], t[(i + 1)..], _now, mine, syn)); if (_chat.Count > 60) _chat.RemoveAt(0); } public void Forget() { _chat.Clear(); _msg.Clear(); _taskAt = -99; _rText = ""; }
    void Chat(float H)
    {
        bool open = M.Ui.Is("chat"); float y = H - (open ? 240 : 222); int n = 0; for (int i = _chat.Count - 1; i >= 0 && n < (open ? 12 : 6); i--)
        {
            var c = _chat[i]; float a = open ? 1 : (float)Math.Clamp(14 - (_now - c.at), 0, 1); if (a <= 0) break; var ls = Wrap(c.who + ": " + c.t, 58); for (int k = ls.Count - 1; k >= 0; k--, n++) { DrawRect(new(20, y - 17, F.GetStringSize(ls[k], HorizontalAlignment.Left, -1, Z(14)).X + 16, 22), new Color(0.02f, 0.025f, 0.03f, 0.55f * a)); T(new(28, y), ls[k], 14, new Color(Ink, a)); if (k == 0) T(new(28, y), c.who, 14, new Color(c.syn ? new Color("6fe39a") : c.mine ? Dim : Amber, a)); y -= 22; }
        }
    }
    /// <summary>Names over the heads of people in plain sight.</summary>
    void Tags() { foreach (var v in M.Seen) { var at = v.Tag; float d = at.DistanceTo(Cam.GlobalPosition), a = Mathf.Clamp((26 - d) / 6, 0, 1); if (!v.Clear || a <= 0 || Cam.IsPositionBehind(at)) continue; var s = Cam.UnprojectPosition(at); int z = d < 8 ? 14 : 12; var w = F.GetStringSize(v.P.Name, HorizontalAlignment.Left, -1, Z(z)).X; T(s - new Vector2(w / 2, 0), v.P.Name, z, new Color(Ink, a * 0.85f)); } }
    string _task = "", _what = ""; double _taskAt = -99; /// <summary>What a playtest wants looked at; on screen for half a minute.</summary>
    public void Task(string t, string what) { _task = t; _what = what; _taskAt = _now; }
    public void Say(string t) { _say = t; _sayAt = _now; }
    string _rWho = "", _rText = ""; double _rAt = -99;
    /// <summary>Somebody on the radio: who, a new line, the words. The words come as they are spoken and stay a while after.</summary>
    /// <summary>The line shown floating: speed and boots, and for the first while spent floating, the bindings as they are now. After that they are on the help page.</summary>
    static string ZeroG(Player p, double v, bool keys)
    {
        static string L(string id) => Binds.Label(id); var move = Pad.On ? "LEFT STICK" : string.Join(" ", new[] { "forward", "left", "back", "right" }.Select(L));
        var state = p.SuitOn ? $"ZERO-G  {v:0.0} m/s    magnetic boots {(p.Boots ? "on" : "off")}" : "ZERO-G";
        if (!keys) return state;
        return p.SuitOn ? $"{state}    {move} move   {L("jump")} / {L("crouch")} up, down   {L("rollleft")} / {L("rollright")} roll   {L("run")} brake   {L("boots")} boots" : $"{state}    push off and grab: {move}, {L("jump")} / {L("crouch")} up and down, {L("rollleft")} / {L("rollright")} roll";
    }
    static double _floated, _floatAt;
    public void Radio(string t) { int i = t.IndexOf('\n'); _rWho = i < 0 ? "" : t[..i]; _rText = t[(i + 1)..]; _rAt = _now; }
    int Spoken => (int)Math.Clamp((_now - _rAt - 0.25) * 30, 0, _rText.Length);
    public bool RadioTalking => _rText != "" && Spoken < _rText.Length && _now - _rAt > 0.2;
    public bool RadioShown => _rText != "" && _now - _rAt < 1.6 + _rText.Length / 15.0;
    /// <summary>The radio box. With a menu open it is drawn by <see cref="RadioOver"/> instead, over the menu and down at the bottom edge, so a voice is never hidden behind a counter.</summary>
    void RadioBox(float W, float H) { if (!M.Ui.Open) RadioBox(this, W, H - 170); }
    public void RadioBox(Control c, float W, float bottom)
    {
        if (!RadioShown) return; var a = (float)Math.Clamp(1.6 + _rText.Length / 15.0 - (_now - _rAt), 0, 1) * (float)Math.Clamp((_now - _rAt) * 5, 0, 1); var ls = Wrap(_rText, 64); float h = 44 + ls.Count * 24, y = bottom - h, w = 700;
        void DrawRect(Rect2 r, Color k) => c.DrawRect(r, k); void T(Vector2 p, string s, int size, Color k) { s = Binds.Fill(s); size = Z(size); c.DrawString(F, p + new Vector2(1, 1), s, HorizontalAlignment.Left, -1, size, new Color(0, 0, 0, k.A * 0.7f)); c.DrawString(F, p, s, HorizontalAlignment.Left, -1, size, k); }
        DrawRect(new(W / 2 - w / 2, y, w, h), new Color(0.02f, 0.03f, 0.035f, 0.62f * a)); DrawRect(new(W / 2 - w / 2, y, 3, h), new Color(Amber, 0.8f * a));
        T(new(W / 2 - w / 2 + 18, y + 22), "RADIO   " + _rWho.ToUpper(), 11, new Color(Amber, 0.85f * a)); int left = Spoken;
        for (int i = 0; i < ls.Count && left > 0; i++) { var l = ls[i]; T(new(W / 2 - w / 2 + 18, y + 48 + i * 24), l[..Math.Min(l.Length, left)], 15, new Color(Ink, a)); left -= l.Length + 1; }
    }
    void T(Vector2 p, string s, int size, Color c, HorizontalAlignment a = HorizontalAlignment.Left, float w = -1) { s = Binds.Fill(s); size = Z(size); DrawString(F, p + new Vector2(1, 1), s, a, w, size, new Color(0, 0, 0, c.A * 0.7f)); DrawString(F, p, s, a, w, size, c); }
    static int Z(int s) => (int)(s * 1.3f);
    void Mid(float y, string s, int size, Color c) { s = Binds.Fill(s); var w = F.GetStringSize(s, HorizontalAlignment.Left, -1, Z(size)).X; T(new((Size.X - w) / 2, y), s, size, c); }
    void Meter(Vector2 p, string n, double v, Color c, float w = 150) { bool low = v < 25; var k = low ? (_now % 0.8 < 0.45 ? Red : new Color(Red, 0.5f)) : c; T(p + new Vector2(0, 10), n, 12, low ? Red : Dim); DrawRect(new(p + new Vector2(64, 2), new(w, 7)), new Color(0, 0, 0, 0.5f)); DrawRect(new(p + new Vector2(64, 2), new(w * (float)Math.Clamp(v / 100, 0, 1), 7)), k); }
    static string Dist(double d) => d < 10000 ? $"{d:0} m" : d < 1e7 ? $"{d / 1000:0.0} km" : d < 2e9 ? $"{d / 1e6:0.0} Mm" : $"{d / StarSystem.AU:0.000} AU"; static string Speed(double v) => v < 10000 ? $"{v:0.0} m/s" : v < 3e7 ? $"{v / 1000:0} km/s" : $"{v / World.C:0.00} c";
    public override void _Draw()
    {
        if (M.W == null || !M.Playing || Cam == null) return; var w = M.W; var p = M.P; float W = Size.X, H = Size.Y; float y = 40;
        { var wa = (float)Math.Clamp(1 - (_now - _washAt) / (_washIn ? 0.7 : 0.45), 0, 1); if (wa > 0) DrawRect(new Rect2(0, 0, W, H), _washIn ? new Color(0.75f, 0.85f, 1f, wa * wa * 0.55f) : new Color(1f, 0.95f, 0.88f, wa * wa * 0.7f)); }
        if (M.Lids.Busy) { RadioBox(W, H); return; }   // coming to: only the voice
        for (int i = _msg.Count - 1, n = 0; i >= 0 && n < 5; i--, n++) { var a = (float)Math.Clamp(8 - (_now - _msg[i].at), 0, 1); if (a <= 0 || _msg[i].ship && M.W!.RoomOf(p).ship != null) continue;   /* aboard, the ship says it on her own screens */ foreach (var line in Wrap(_msg[i].t, 52)) { var tw = F.GetStringSize(line, HorizontalAlignment.Left, -1, Z(14)).X; T(new(W - 28 - tw, y), line, 14, new Color(_msg[i].ship ? Amber : Ink, a)); y += 19; } y += 5; }
        DrawFound(W);
        if (_now - _sayAt < 9 && _say != "") { var ls = Wrap(_say, 76); for (int i = 0; i < ls.Count; i++) Mid(H - 190 + i * 24, ls[i], 17, Ink); }
        if (M.Shared || M.Hosting) { if (!M.Ui.Open || M.Ui.Is("chat")) Chat(H); if (M.Silent) Mid(60, "No answer from the server", 16, Red); } if (p.Asleep && M.Shared) { var (n, of) = M.Sleepers(); Mid(H / 2, $"The night passes when everybody is asleep: {n} of {of}", 16, Ink); Mid(H / 2 + 26, Binds.Label("use") + "  get up", 14, Amber); } if (p.Dead || p.Asleep) return; if (M.Ui.Open && !M.Ui.Is("chat")) return; if (!p.AtTerminal) Tags(); if (_now - _taskAt < 30) { var a = (float)Math.Clamp(30 - (_now - _taskAt), 0, 1); var wl = Wrap(_what, 70).ToList(); DrawRect(new(W / 2 - 250, 124, 500, 40 + 22 * wl.Count), new Color(0, 0, 0, 0.55f * a)); Mid(150, _task, 18, new Color(Amber, a)); int k = 0; foreach (var l in wl) Mid(176 + 22 * k++, l, 14, new Color(Ink, a)); } RadioBox(W, H); var obj = M.Paused ? "" : w.Objective(p); if (obj != "" && !p.AtTerminal && !p.Seated) { y = 40; if (p.Loan.Debt > 0 && p.Loan.Officer != "") { T(new(28, y), p.Loan.Officer.ToUpper() + ", LOAN OFFICER", 10, new Color(Amber, 0.7f)); y += 20; } foreach (var l in Wrap(obj, 46)) { T(new(28, y), l, 14, new Color(Ink, 0.8f)); y += 21; } Tracker(w, p, y + 14); } else if (!p.AtTerminal && !p.Seated) Tracker(w, p, 30);
        if (p.AtTerminal) { Mid(H - 24, (Pad.On ? Pad.Name(JoyButton.B) + " leave    typing needs a keyboard" : p.TermAt.StartsWith("ship") ? "ESC leave    F2 workbench: write, assemble, debug" : "ESC leave"), 13, Dim); return; }
        if (!p.Seated) _seatAt = -1; else if (_seatAt < 0) _seatAt = _now;
        Tracked(w); var (ship, room) = w.RoomOf(p); Air(p, ship, room); Vitals(p, H); if (p.Seated && ship != null) { Seat(W, H); return; }
        Hotbar(p, W, H);
        var c = new Vector2(W, H) / 2; var aim = w.Look(p); Aimed = aim; DrawCircle(c, aim != null ? 3 : 1.8f, aim != null ? Amber : new Color(Ink, 0.6f));
        if (aim != null)
        {
            Mid(H / 2 + 46, aim.Name, 16, Ink); var key = Binds.Label(aim.Tool ? "fire" : "use"); var verb = aim.Use == "" ? "" : aim.Use.StartsWith("hold") ? key + " " + aim.Use : aim.Hold > 0 ? $"hold {key}  {aim.Use}" : $"{key}  {aim.Use}"; if (verb != "") Mid(H / 2 + 68, verb, 14, Amber); if (aim.Alt != "") Mid(H / 2 + (verb == "" ? 68 : 88), aim.Alt, 13, Dim);
            if (aim.Hold is > 0 and < 50 && p.Hold > 0 && p.HoldId == aim.Key) DrawArc(c, 17, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)Math.Min(1, p.Hold / aim.Hold), 40, Amber, 3, true);
        }
        if (p.Hold > 0 && p.HoldId.StartsWith("hand:") && p.InHand is { Length: > 0 } eats && Items.Get(eats).Use != "") DrawArc(c, 17, -Mathf.Pi / 2, -Mathf.Pi / 2 + Mathf.Tau * (float)Math.Min(1, p.Hold / World.UseTime), 40, Amber, 3, true);
        if (!p.Walking && p.Rides == "") { var v = p.Vel.Length; _floated += Math.Clamp(_now - _floatAt, 0, 0.1); Mid(H - 88, ZeroG(p, v, _floated < 45), 13, Dim); } _floatAt = _now;
        if (p.Load is { } ld) Mid(112, ModuleDef.IsKit(ld.Big) && World.IsGround(p.Frame) && M.W!.Siting(p, ld.Big).why is var why ? why == "" ? $"Carrying: {World.NameOf(ld)}    {Binds.Label("alt")} set it up here{(ld.Big == "kit_icedrill" && M.W.Spot(p.Frame) is { } ig ? $"   {M.W.IceIn(ig.Body, (ig.Origin + ig.Rot * p.Pos).Norm()) * 100:0}% ice below" : "")}" : $"Carrying: {World.NameOf(ld)}    {why}" : $"Carrying: {World.NameOf(ld)}    {Binds.Label("alt")} put down", 14, Amber); if (p.CarriedPlug != "") Mid(H / 2 - 40, "cable in hand: plug it into a circuit socket", 13, Cyan);
        if (ship == null && p.Env < 0.1) { foreach (var s in w.Ships) if (!s.Destroyed && (s.Pos - EyeW).Length < 20000) Mark(s.Pos, s.Name, Amber, true); foreach (var s in w.Sys.Sites) if ((w.SiteNow[s.Id].pos - EyeW).Length < 5000) Mark(w.SiteNow[s.Id].pos, s.Name, Cyan, true); }
        if (p.StimT > 0) T(new(28, H - 190), $"STIMS {p.StimT:0} s", 13, Cyan);
    }
    static string Does(string id) { var u = Items.Get(id).Use; return id switch { "drill" => "for ore seams", "torch" => "cuts wrecks", "patch" => "for hull breaches", "cable" => "for cut cables", "sealant" => "for cut ducts", "parts" => "for damaged systems", "icell" => "for extractors", _ => "" } is { Length: > 0 } t ? t : u == "" ? "" : "LEFT MOUSE  " + (u.StartsWith("eat") ? "eat" : u == "drink" ? "drink" : u == "suit" ? "put on" : u.StartsWith("learn") ? "study" : "use"); }
    /// <summary>The first nine squares of the pack. The marked one is in hand.</summary>
    void Hotbar(Player p, float W, float H)
    {
        if (p.Grid.S.Count < 9) return; const float s = 48; float x = W / 2 - s * 4.5f, y = H - s - 18; for (int i = 0; i < 9; i++) { var r = new Rect2(x + i * s, y, s - 4, s - 4); bool f = i == p.Slot && p.Load == null; DrawRect(r, new Color(0.03f, 0.04f, 0.045f, 0.55f)); DrawRect(r, f ? Amber : new Color(Ink, 0.18f), false, f ? 2 : 1); if (p.Grid.S[i] is { } k) SlotView.Item(this, k.Id, k.N, r); DrawString(Type.Bold, r.Position + new Vector2(3, 12), $"{i + 1}", HorizontalAlignment.Left, -1, 12, new Color(Ink, 0.5f)); }
        var a = (float)Math.Clamp((2.4 - (_now - _fl)) * 2, 0, 1); if (a > 0 && p.InHand is { Length: > 0 } h) { var n = Items.Get(h).Name; var d = Does(h); Mid(H - (p.Walking ? 84 : 112), d == "" ? n : $"{n}    {d}", 14, new Color(Ink, a)); }
    }
    /// <summary>Goods the player is watching: how many are aboard, how many are wanted, and where the price is right.</summary>
    void Tracker(World w, Player p, float y)
    {
        foreach (var g in p.Tracked) { int need = w.Needed(p, g), have = w.Have(p, g); DrawTextureRect(ItemArt.Icon(g), new(24, y, 36, 36), false); T(new(68, y + 16), Items.Get(g).Name + (need > 0 ? $"  {have}/{need}" : $"  x{have}"), 13, need > 0 && have >= need ? new("6fe39a") : Ink); var l = need > have ? w.BestSeller(g) is { } b ? $"buy at {w.Site(b.id)!.Name}, {b.price} cr" : Items.Get(g).Info.StartsWith("Salvage") ? "none for sale; strip one from a derelict" : "none for sale that we know of" : need > 0 ? "deliver to " + w.Site(p.Jobs.First(c => c.Good == g).To)!.Name : w.BestBuyer(g) is { } q ? $"sells best at {w.Site(q.id)!.Name}, {q.price} cr" : ""; T(new(68, y + 33), l, 12, Dim); y += 44; }
    }
    static List<string> Wrap(string s, int n) { s = Binds.Fill(s); var r = new List<string>(); foreach (var para in s.Split('\n')) { var l = ""; foreach (var x in para.Split(' ')) { if (l.Length + x.Length + 1 > n && l != "") { r.Add(l); l = x; } else l = l == "" ? x : l + " " + x; } r.Add(l); } return r; }
    double _seatAt = -1;
    /// <summary>For a few seconds after sitting down, the seat's keys along the bottom of the view; the cockpit screens carry no key labels.</summary>
    void Seat(float W, float H)
    {
        var a = (float)Math.Clamp(12 - (_now - _seatAt), 0, 1) * 0.8f; if (a <= 0 || M.Ui.Open) return; static string L(string id) => Binds.Label(id);
        var rows = Pad.On ? new[] { $"{L("stand")} leave seat    {L("map")} map    {L("clearance")} clearance    {L("launch")} launch", $"{L("approach")} autopilot    {L("assist")} assist    {L("cruise")} supercruise    {L("stop")} stop" } : new[] { $"{L("stand")} leave seat    {L("map")} map    {L("clearance")} clearance    {L("launch")} launch    {L("tow")} tow    {L("gear")} gear", $"{L("approach")} go    {L("dockauto")} dock    {L("holdauto")} hold    {L("landauto")} land    {L("assist")} assist    {L("cruise")} supercruise    {L("stop")} stop" };
        float bw = rows.Max(r => F.GetStringSize(Binds.Fill(r), HorizontalAlignment.Left, -1, Z(15)).X) + 40; DrawRect(new Rect2((W - bw) / 2, H - 96, bw, rows.Length * 26 + 16), new Color(0, 0, 0, 0.55f * a));
        for (int i = 0; i < rows.Length; i++) Mid(H - 74 + i * 26, rows[i], 15, new Color(Ink, a));
    }
    void Vitals(Player p, float H)
    {
        float y = H - 110; Meter(new(28, y), "OXYGEN", p.Oxygen, Cyan); Meter(new(28, y + 17), "WATER", p.Water, new("5f9fd8")); Meter(new(28, y + 34), "FOOD", p.Food, new("b9a24c")); Meter(new(28, y + 51), "WARMTH", p.Warmth, new("d88a4a")); if (p.Stamina < p.MaxStamina - 2) Meter(new(28, y + 68), "STAMINA", p.Stamina, Ink);
        if (p.SuitOn) { Meter(new(270, y), "TANK", p.SuitO2, Cyan, 110); Meter(new(270, y + 17), "CELL", p.SuitBattery, Amber, 110); if (p.SuitHull < 99) Meter(new(270, y + 34), "SEAL", p.SuitHull, Ink, 110); }
        bool hurt = new[] { "head", "torso", "arml", "armr", "legl", "legr" }.Any(k => World.Part(p, k) < 99); if (hurt)
        {   // small figure, one shape per body part
            var o = new Vector2(52, H - 205); void B(string k, float x, float yy, float ww, float hh) { var v = World.Part(p, k) / 100; DrawRect(new(o + new Vector2(x, yy), new(ww, hh)), v > 0.99 ? new Color(Ink, 0.35f) : Amber.Lerp(Red, (float)(1 - v)) with { A = v <= 0 ? 0.35f : 0.95f }); }
            B("head", -6, 0, 12, 13); B("torso", -10, 15, 20, 28); B("arml", -17, 15, 5, 27); B("armr", 12, 15, 5, 27); B("legl", -10, 45, 9, 31); B("legr", 1, 45, 9, 31);
        }
    }
    void Air(Player p, Ship? s, int room)
    {
        string suitUp = p.SuitOn ? "" : p.Has("suit") ? "   suit on: {key:suit}" : s != null ? "   a suit is in the airlock locker" : "";   // what to do, not only what is wrong
        bool foul = p.Env >= 0.003 && s == null | room < 0 && M.W!.GroundBody(p.Frame) is >= 0 and var gb && !Sim.Air.Fit(M.W.Sys.Bodies[gb]) && !M.W.SealedAir(p) && M.W.InHab(p.Frame, p.Pos + p.Up * 0.6) == null; if (p.Env < 0.45 || foul) { bool ok = p.SuitOn && p.SuitO2 > 0; Mid(84, ok ? $"{(foul ? "NO BREATHING THIS AIR" : "VACUUM")}   suit oxygen {p.SuitO2 * 18 / 60:0} min" : $"NO AIR   {p.Oxygen * 0.75:0} s of breath" + suitUp, ok ? 14 : 22, ok ? Dim : Red); } else if (s != null && room >= 0) { if (s.Rooms[room].Fire > 0) Mid(84, "FIRE", 22, Red); else if (s.P(room) < 0.8) Mid(84, $"PRESSURE {s.P(room) * 100:0}%" + suitUp, 16, Amber); }
    }
    Vector2? Project(D3 world, bool dir = false) { var d = world - EyeW; var l = d.Length; var v = (Inv * d * (Math.Min(1, 5000 / Math.Max(1, l)))).V(); var at = Cam.Position + v; return Cam.IsPositionBehind(at) ? null : Cam.UnprojectPosition(at); }
    void Mark(D3 pos, string name, Color c, bool dist)
    {
        var d = (pos - EyeW).Length; var q = Project(pos); var mid = Size / 2; if (q is not { } s || !new Rect2(40, 40, Size.X - 80, Size.Y - 80).HasPoint(s)) { var v = Cam.Quaternion.Inverse() * (Inv * (pos - EyeW).Norm()).V(); var e = new Vector2(v.X, -v.Y); e = e.Length() < 0.01f ? Vector2.Down : e.Normalized(); var a = mid + e * Mathf.Min(Size.X, Size.Y) * 0.36f; DrawLine(a, a + e * 16, c, 2, true); DrawLine(a + e * 16, a + e * 8 + e.Orthogonal() * 6, c, 2, true); DrawLine(a + e * 16, a + e * 8 - e.Orthogonal() * 6, c, 2, true); T(a + new Vector2(10, 22), $"{name}  {Dist(d)}", 12, c); return; }
        const float r = 13; foreach (var (x, yy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { var k = s + new Vector2(x, yy) * r; DrawLine(k, k - new Vector2(x * 6, 0), c, 1.5f); DrawLine(k, k - new Vector2(0, yy * 6), c, 1.5f); } T(s + new Vector2(19, -2), name, 13, c); if (dist) T(s + new Vector2(19, 14), Dist(d), 12, new Color(c, 0.75f));
    }
}
