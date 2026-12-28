using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The station level: the decks of the station the player is in (or docked at), from above, one deck at a time (PgUp and PgDn, or the deck list at the left). Each counter is marked where it stands with its icon and what it is for (market, contracts, credit office, shipyard, medical bay, berth desk), the rooms named round them, the doors between them, the people about, you, and the way to a chosen counter through the doors.
/// Other decks' rooms show as faint dashed outlines. Wheel zooms, drag pans; zooming out past the whole deck goes up to the system.</summary>
public partial class MapDeck : Control
{
    public Ui U = null!; World W => U.M.W!; Player P => U.M.P;
    static readonly HashSet<Fx> Counters = new() { Fx.Market, Fx.Board, Fx.Finance, Fx.Shipyard, Fx.Clinic, Fx.Berths, Fx.Outfitter };
    public static readonly Color Room = new("0f1720"), Wall = new("2a3646"), Lit = new("231c10"), Bar = new("4f9a7c");
    /// <summary>The deck shown (0 the lowest), the zoom over the fitted view, and the pan, in pixels.</summary>
    public int Deck_; float _zoom = 1; Vector2 _pan; bool _drag; Vector2 _press; readonly List<(Rect2 r, int deck)> _decks = new();
    string _for = ""; readonly List<(Rect2 r, string id)> _marks = new();
    /// <summary>What a counter is for, in a word or two, and its icon: a hall's own name (the Grain hall) does not say that the contracts are in it.</summary>
    public static (string name, string icon) Job(Fixture f) => f.Kind switch { Fx.Market => ("Market", "cargo"), Fx.Board => ("Contracts", "contract"), Fx.Finance => ("Credit office", "credit"), Fx.Outfitter => ("Outfitter", "person"), Fx.Shipyard => (f.Name.StartsWith("Fuel") ? "Fuel & repairs" : "Shipyard & fuel", "fuel"), Fx.Clinic => ("Medical bay", "plus"), _ => ("Berth desk", "ship") };
    // this frame's mapping from the station's floor to the screen
    float _px; double _cx, _cz; bool _turn; Vector2 _mid;
    public override void _Ready() { ClipContents = true; MouseFilter = MouseFilterEnum.Stop; }
    public SiteDef? Site => U.StationHere();
    StructureDef? Def => Site is { } s ? W.DefOf(s) : null;
    /// <summary>The floors: the distinct heights rooms stand at, lowest first.</summary>
    public List<double> Floors() { var d = Def; if (d == null) return new(); var l = new List<double>(); foreach (var r in d.Rooms.OrderBy(r => r.Box.Min.Y)) if (l.Count == 0 || r.Box.Min.Y - l[^1] > 1.5) l.Add(r.Box.Min.Y); return l; }
    public int FloorOf(double y) { var f = Floors(); int best = 0; for (int i = 0; i < f.Count; i++) if (f[i] <= y + 0.6) best = i; return best; }
    bool On(Box b, int deck) { var f = Floors(); if (f.Count == 0) return true; double lo = f[deck], hi = deck + 1 < f.Count ? f[deck + 1] : double.MaxValue; return b.Min.Y >= lo - 0.6 && b.Min.Y < hi - 0.6 || b.Min.Y <= lo + 0.6 && b.Max.Y > lo + 0.6; }
    /// <summary>Where the player is in the station, or their ship's bay when they are not in it.</summary>
    public (D3 at, bool inside) Me() { var s = Site; if (s != null && P.Frame == s.Id) return (P.Pos, true); var sh = W.Mine(P); if (sh != null && s != null && sh.DockedAt == s.Id && Def is { } d) { var bay = W.BayOf(sh); return (bay.At, false); } return (D3.Zero, false); }
    /// <summary>On opening: the deck the player is on, the whole deck in view.</summary>
    public void Start() { var s = Site; if (s == null) return; if (_for != s.Id) { _for = s.Id; } Deck_ = FloorOf(Me().at.Y); _zoom = 1; _pan = Vector2.Zero; QueueRedraw(); }
    public void Floor(int step) { int n = Floors().Count; Deck_ = Math.Clamp(Deck_ + step, 0, Math.Max(0, n - 1)); U.MapS.Panel.Dirty(); QueueRedraw(); }
    public void Pan(Vector2 d) { _pan += d; QueueRedraw(); }
    public void Wheel(bool @in, Vector2? at = null)
    {
        if (!@in && _zoom <= 1.001f) { var s = Site; U.MapLevel(3); if (s != null) U.MapS.Orbit.Go(s.Id, MapView.MinMpp * 4); return; }
        float k = @in ? 1.2f : 1 / 1.2f, n = Math.Clamp(_zoom * k, 1, 6); var p = at ?? _mid; _pan = p - _mid - (p - _mid - _pan) * (n / _zoom); _zoom = n; if (_zoom <= 1.001f) _pan = Vector2.Zero; QueueRedraw();
    }
    public override void _Process(double d) { if (IsVisibleInTree()) QueueRedraw(); }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } w && w.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { Wheel(w.ButtonIndex == MouseButton.WheelUp, w.Position); AcceptEvent(); return; }
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b)
        {
            if (b.Pressed) { foreach (var (r, k) in _decks) if (r.HasPoint(b.Position)) { Deck_ = k; U.MapS.Panel.Dirty(); AcceptEvent(); return; } _drag = true; _press = b.Position; }
            else { _drag = false; if ((b.Position - _press).Length() < 5) U.MapPick(HitRoom(b.Position)); }
            AcceptEvent(); return;
        }
        if (e is InputEventMouseMotion m && _drag && (m.Position - _press).Length() > 4) { _pan += m.Relative; QueueRedraw(); }
    }
    /// <summary>The counter of the room under a point, as the panel's way list names it ("deck:" and the fixture), or nothing.</summary>
    string HitRoom(Vector2 p)
    {
        foreach (var (r, id) in _marks) if (r.HasPoint(p)) return id;
        var d = Def; if (d == null) return ""; for (int i = 0; i < d.Rooms.Count; i++) if (On(d.Rooms[i].Box, Deck_) && R(d.Rooms[i].Box).HasPoint(p)) { var f = d.Fixtures.FirstOrDefault(x => x.Room == i && Counters.Contains(x.Kind)); if (f != null) return "deck:" + f.Id; if (W.Mine(P) is { } sh && sh.DockedAt == Site!.Id && W.BayOf(sh).Room == i) return "deck:bay"; }
        return "";
    }
    Vector2 S(double x, double z) => _turn ? _mid + _pan + new Vector2((float)((z - _cz) * _px), -(float)((x - _cx) * _px)) : _mid + _pan + new Vector2((float)((x - _cx) * _px), (float)((z - _cz) * _px));
    Rect2 R(Box b) { var a = S(b.Min.X, b.Min.Z); var c = S(b.Max.X, b.Max.Z); return new(new Vector2(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y)), (a - c).Abs()); }
    /// <summary>The way from one point of the station to another through its doors, room by room (a breadth-first walk), as points to draw and its length in metres.</summary>
    public (List<D3> pts, double len) Way(D3 from, D3 to)
    {
        var d = Def!; int a = d.RoomAt(from), b = d.RoomAt(to); var pts = new List<D3> { from }; if (a < 0 || b < 0 || a == b) { pts.Add(to); return (pts, (to - from).Length); }
        var prev = new Dictionary<int, (int room, int door)> { [a] = (-1, -1) }; var q = new Queue<int>(); q.Enqueue(a);
        while (q.Count > 0) { int r = q.Dequeue(); if (r == b) break; for (int i = 0; i < d.Doors.Count; i++) { var o = d.Doors[i]; int n = o.A == r ? o.B : o.B == r ? o.A : -2; if (n < 0 || prev.ContainsKey(n)) continue; prev[n] = (r, i); q.Enqueue(n); } }
        if (!prev.ContainsKey(b)) { pts.Add(to); return (pts, (to - from).Length); }
        var doors = new List<D3>(); for (int r = b; prev[r].room >= 0; r = prev[r].room) doors.Add(d.Doors[prev[r].door].Box.Center); doors.Reverse(); pts.AddRange(doors); pts.Add(to);
        double len = 0; for (int i = 1; i < pts.Count; i++) len += (pts[i] - pts[i - 1]).Length; return (pts, len);
    }
    /// <summary>Where a "deck:" choice is: a counter's middle, or the bay the ship is in.</summary>
    public D3? Spot(string sel) { var d = Def; if (d == null || !sel.StartsWith("deck:")) return null; var id = sel[5..]; if (id == "bay") return W.Mine(P) is { } sh ? W.BayOf(sh).At : null; return d.Fixtures.FirstOrDefault(x => x.Id == id)?.Box.Center; }

    public override void _Draw() { long t0 = MapCost.Start(); Draw_(); MapCost.Part("deck", t0); MapCost.Add(t0); }
    void Draw_()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), MapLook.Page); var d = Def; var site = Site; _decks.Clear(); if (d == null || site == null || d.Rooms.Count == 0) return;
        double x0 = d.Rooms.Min(r => r.Box.Min.X), x1 = d.Rooms.Max(r => r.Box.Max.X), z0 = d.Rooms.Min(r => r.Box.Min.Z), z1 = d.Rooms.Max(r => r.Box.Max.Z); var area = new Vector2(Size.X - MapScreen.Side - 140, Size.Y - 220); _mid = new Vector2(100 + area.X / 2, 110 + area.Y / 2);
        _turn = (z1 - z0 > x1 - x0) == (area.X > area.Y); double wx = _turn ? z1 - z0 : x1 - x0, wz = _turn ? x1 - x0 : z1 - z0; _px = (float)Math.Min(area.X / wx, area.Y / wz) * _zoom; _cx = (x0 + x1) / 2; _cz = (z0 + z1) / 2;
        bool L(string l) => !MapMarks.Hide.Contains(l); var sel = U.Sel; var selAt = Spot(sel); var (me, inside) = Me(); var mine = W.Mine(P); int bay = mine != null && mine.DockedAt == site.Id ? W.BayOf(mine).Room : -1;
        // other decks, faint and dashed
        for (int i = 0; i < d.Rooms.Count; i++) if (!On(d.Rooms[i].Box, Deck_)) Dashed(R(d.Rooms[i].Box), new Color(MapLook.Edge, 0.7f));
        // this deck's rooms, doors cut through their walls
        int selRoom = selAt is { } sa ? d.RoomAt(sa) : -1;
        for (int i = 0; i < d.Rooms.Count; i++) if (On(d.Rooms[i].Box, Deck_)) { var r = R(d.Rooms[i].Box); bool lit = i == selRoom; DrawRect(r, lit ? Lit : Room); DrawRect(r.Grow(-0.5f), lit ? MapLook.Amber : Wall, false, lit ? 1.5f : 1); }
        foreach (var o in d.Doors) if (On(o.Box, Deck_)) { var r = R(o.Box).Grow(1); DrawRect(r, Room); if (L("doors")) DrawRect(r, new Color(MapLook.Info, 0.25f)); }
        for (int i = 0; i < d.Rooms.Count; i++) if (i == selRoom && On(d.Rooms[i].Box, Deck_)) DrawRect(R(d.Rooms[i].Box).Grow(-0.5f), MapLook.Amber, false, 1.5f);
        // counters, the ship's bay, the people
        if (L("berths") && bay >= 0 && On(d.Rooms[bay].Box, Deck_)) { var r = R(d.Rooms[bay].Box); MapLook.Draw(this, "berth", r.Position + new Vector2(18, 18), 18, MapLook.AmberLight); }
        if (L("people")) { foreach (var f in d.Fixtures) if (f.Kind == Fx.Npc && On(f.Box, Deck_)) DrawCircle(S(f.Box.Center.X, f.Box.Center.Z), 4.5f, new("8f9cad"), true, -1, true); foreach (var o in W.People) if (o != P && o.Frame == site.Id && !o.Dead && FloorOf(o.Pos.Y) == Deck_) { var q = S(o.Pos.X, o.Pos.Z); DrawCircle(q, 5, MapLook.Info, true, -1, true); MapLook.Say(this, MapLook.Text, o.Name, q.X + 10, q.Y - 6, 12, MapLook.Info); } }
        // the way to the chosen counter
        if (selAt is { } to && inside) { var (pts, _) = Way(me, to); var line = new List<Vector2>(); foreach (var p in pts) line.Add(S(p.X, p.Z)); for (int i = 1; i < line.Count; i++) { var a = line[i - 1]; var b = line[i]; var mid = new Vector2(b.X, a.Y); DrawDashedLine(a, mid, MapLook.Amber, 1.6f, 6, true, true); DrawDashedLine(mid, b, MapLook.Amber, 1.6f, 6, true, true); } }
        // the counters where they stand, each by what it is for; then the rooms' names where they still fit
        _marks.Clear(); var taken = new List<Rect2>(); if (inside && FloorOf(me.Y) == Deck_) { var q = S(me.X, me.Z); taken.Add(new Rect2(q - new Vector2(46, 9), new(58, 18))); }
        if (L("counters")) foreach (var f in d.Fixtures) if (Counters.Contains(f.Kind) && On(f.Box, Deck_)) { var q = S(f.Box.Center.X, f.Box.Center.Z); var tile = new Rect2(q - new Vector2(12, 12), new(24, 24)); taken.Add(tile); _marks.Add((tile.Grow(3), "deck:" + f.Id)); }
        if (L("counters")) foreach (var f in d.Fixtures) if (Counters.Contains(f.Kind) && On(f.Box, Deck_))
        {
            var q = S(f.Box.Center.X, f.Box.Center.Z); bool lit = sel == "deck:" + f.Id; var (n, ic) = Job(f); var c = lit ? MapLook.AmberLight : MapLook.Good; var tile = new Rect2(q - new Vector2(12, 12), new(24, 24));
            DrawRect(tile, MapLook.Page); DrawRect(tile, new Color(c, 0.16f)); DrawRect(tile, c, false, 1.3f); MapLook.Draw(this, ic, q, 16, c);
            float w = MapLook.Len(MapLook.Semi, n, 13); foreach (var at in new[] { new Vector2(q.X - w / 2, q.Y + 27), new(q.X - w / 2, q.Y - 18), new(q.X + 18, q.Y + 5), new(q.X - 18 - w, q.Y + 5), new(q.X - w / 2, q.Y + 43), new(q.X - w / 2, q.Y - 34) })
            { var r = new Rect2(at.X - 3, at.Y - 12, w + 6, 16); if (taken.Any(t => t.Intersects(r))) continue; taken.Add(r); _marks.Add((r, "deck:" + f.Id)); DrawRect(r, new Color(MapLook.Page, 0.75f)); DrawString(MapLook.Semi, at, n, HorizontalAlignment.Left, -1, 13, lit ? MapLook.AmberLight : MapLook.Strong); break; }
        }
        for (int i = 0; i < d.Rooms.Count; i++) if (On(d.Rooms[i].Box, Deck_))
        {
            var r = R(d.Rooms[i].Box); var f = MapLook.Wide(3); var t = d.Rooms[i].Name.ToUpperInvariant(); int z = 12; float w = MapLook.Len(f, t, z); if (w > r.Size.X - 8) { f = MapLook.Wide(1); z = 10; w = MapLook.Len(f, t, z); } if (w > r.Size.X - 8 || r.Size.Y < 18) continue;
            foreach (var dy in new[] { 0f, -20, 20, -40, 40, -60, 60 }) { var at = r.GetCenter() + new Vector2(-w / 2, 5 + dy); var q = new Rect2(at.X - 3, at.Y - 12, w + 6, 16); if (q.Position.Y < r.Position.Y || q.End.Y > r.End.Y || taken.Any(k => k.Intersects(q))) continue; taken.Add(q); DrawString(f, at, t, HorizontalAlignment.Left, -1, z, i == bay || i == selRoom ? MapLook.AmberLight : new Color(MapLook.Muted, 0.8f)); break; }
        }
        // you
        if (inside && FloorOf(me.Y) == Deck_) { var q = S(me.X, me.Z); var fw = P.Rot * D3.Forward; var fs = S(me.X + fw.X, me.Z + fw.Z) - q; float a = fs.Angle(); DrawColoredPolygon(new[] { q + Vector2.FromAngle(a) * 9, q + Vector2.FromAngle(a + 2.5f) * 7, q - Vector2.FromAngle(a) * 2, q + Vector2.FromAngle(a - 2.5f) * 7 }, MapLook.AmberLight); var t = "YOU"; var f = MapLook.Wide(1.5f); DrawString(f, new(q.X - 14 - MapLook.Len(f, t, 10), q.Y + 4), t, HorizontalAlignment.Left, -1, 10, MapLook.AmberLight); }
        // the deck list at the left, under the layer toggles
        var fl = Floors(); if (fl.Count > 1) { float h = 30 + fl.Count * 36, y0 = 405; MapLook.Panel(this, new Rect2(24, y0, 50, h), 10, new(0.039f, 0.055f, 0.078f, 0.8f), new(0.039f, 0.055f, 0.078f, 0.8f), MapLook.Rule); DrawString(MapLook.Wide(1.2f), new(30, y0 + 17), "DECK", HorizontalAlignment.Left, -1, 9, MapLook.Faint); for (int i = fl.Count - 1, k = 0; i >= 0; i--, k++) { var r = new Rect2(30, y0 + 24 + k * 36, 38, 34); _decks.Add((r, i)); if (i == Deck_) { DrawRect(r, new Color(MapLook.Amber, 0.12f)); DrawLine(r.Position, new(r.Position.X, r.End.Y), MapLook.Amber, 2); } var s = $"{i + 1}"; DrawString(MapLook.Semi, new(r.GetCenter().X - MapLook.Len(MapLook.Semi, s, 15) / 2, r.GetCenter().Y + 6), s, HorizontalAlignment.Left, -1, 15, i == Deck_ ? MapLook.AmberLight : MapLook.Body2); } }
        // scale bar
        { double want = 110 / _px, unit = Math.Pow(10, Math.Floor(Math.Log10(want))); foreach (var k in new[] { 5.0, 2 }) if (unit * k <= want) { unit *= k; break; } float bw = (float)(unit * _px), bx = 96, by = Size.Y - 64; DrawLine(new(bx, by), new(bx + bw, by), MapLook.Muted, 1); DrawLine(new(bx, by - 5), new(bx, by + 5), MapLook.Muted, 1); DrawLine(new(bx + bw, by - 5), new(bx + bw, by + 5), MapLook.Muted, 1); MapLook.Say(this, MapLook.Text, $"{unit:0} m", bx + bw / 2, by - 12, 12, MapLook.Muted, 0); }
    }
    void Dashed(Rect2 r, Color c) { var p = new[] { r.Position, new Vector2(r.End.X, r.Position.Y), r.End, new Vector2(r.Position.X, r.End.Y) }; for (int i = 0; i < 4; i++) DrawDashedLine(p[i], p[(i + 1) % 4], c, 1, 4); }
}

/// <summary>The station level's details panel: the station, your ship's bay, your standing, and the way to each counter.</summary>
public partial class Ui
{
    string DeckSig() => $"{P.Frame}|{MapS.Deck.Deck_}|{(int)(P.Pos.X / 3)},{(int)(P.Pos.Z / 3)}|{W.Mine(P)?.Dock}|{(int)(W.Now / 60)}";
    void DeckFill(MapSide s)
    {
        var dk = MapS.Deck; var site = dk.Site; if (site == null) return; var d = W.DefOf(site); var (me, inside) = dk.Me(); var mine = W.Mine(P); bool docked = mine != null && mine.DockedAt == site.Id && mine.Dock == DockState.Docked;
        s.Kicker("STATION" + (site.Faction != "" ? " · " + Civ.Of(site.Faction).Name : "")); s.Title(site.Name); s.Sub(site.Type + (site.Body > 0 ? $" · orbiting {W.Sys.Bodies[site.Body].Name}" : "")); s.Gap(16);
        if (docked) { var bay = W.BayOf(mine!); s.Row("Your ship", $"{bay.Name}, deck {dk.FloorOf(bay.At.Y) + 1}"); }
        if (site.Faction != "") s.Row("Standing", W.StandingOf(P, site.Faction).ToString());
        s.Row("People aboard", $"{d.Fixtures.Count(f => f.Kind == Fx.Npc) + W.People.Count(o => o.Frame == site.Id && !o.Dead)}");
        var ways = new List<(string id, string icon, string name, int deck, double m)>();
        foreach (var f in d.Fixtures.Where(f => f.Kind is Fx.Market or Fx.Board or Fx.Finance or Fx.Shipyard or Fx.Clinic or Fx.Berths or Fx.Outfitter)) { var (n, ic) = MapDeck.Job(f); if (ways.Any(w => w.name == n)) continue; ways.Add(("deck:" + f.Id, ic, n, dk.FloorOf(f.Box.Center.Y), inside ? dk.Way(me, f.Box.Center).len : -1)); }
        if (docked) { var bay = W.BayOf(mine!); ways.Add(("deck:bay", "berth", "Your ship", dk.FloorOf(bay.At.Y), inside ? dk.Way(me, bay.At).len : -1)); }
        if (ways.Count > 0) { s.Section("SHOW THE WAY"); foreach (var w in ways.OrderBy(w => w.icon == "berth" ? 1 : 0).ThenBy(w => w.m).Take(7)) s.Item(w.icon, w.icon == "berth" ? MapLook.AmberLight : MapLook.Good, w.name, w.m >= 0 ? $"deck {w.deck + 1} · {w.m:0} m" : $"deck {w.deck + 1}", () => { MapPick(w.id); MapS.Deck.Deck_ = w.deck; }, Sel == w.id); }
        s.Fill(); var tid = Sel.StartsWith("deck:") ? "deck:" + site.Id + "|" + Sel[5..] : ""; s.Button(tid != "" && Tracking == tid ? "TRACKED ON HUD" : "TRACK ON HUD", "track", false, tid != "", () => Track(tid));
    }
}
