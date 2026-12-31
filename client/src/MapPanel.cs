using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Opening the map, and what its details panel says at the planet and system levels: one thing at a time (the chosen place, else the world in view), its facts once each, what is there, and what can be done.</summary>
public partial class Ui
{
    /// <summary>The place chosen on the map, and the good the prices layer shows.</summary>
    public string Sel = "", Good = "";
    /// <summary>What the HUD marks for the player: a place's id, or a counter in a station ("deck:" station "|" fixture).</summary>
    public string Tracking = "";
    MapScreen? _ms;
    public MapScreen MapS { get { if (_ms == null || !IsInstanceValid(_ms)) { _ms = new MapScreen { U = this }; AddChild(_ms); } return _ms; } }
    /// <summary>Whether the map is on the screen: the HUD and the radio box stay off it.</summary>
    public bool MapOpen => _ms != null && IsInstanceValid(_ms) && _ms.Visible;
    public static string Far(double d) => MapLook.Far(d);
    string Age(Bulletin b) => b.Live ? "live" : (W.Now - b.At) / 60 is var m && m < 60 ? $"{m:0} min old" : $"{(W.Now - b.At) / 3600:0.0} h old";
    /// <summary>Text column of fixed width, right-aligned.</summary>
    void Num(Container r, string s, float w, Color? c = null, int z = 15) => L(r, s, c, z, false, w).HorizontalAlignment = HorizontalAlignment.Right;

    /// <summary>The map key: the station's decks inside one, else the planet or the system round the player.</summary>
    public void Nav() => OpenMap(0);
    /// <summary>The map at the station level (the system's, outside a station).</summary>
    public void Plan() => OpenMap(StationHere() != null ? 1 : 0);
    /// <summary>The map at the galaxy level.</summary>
    public void Stars() => OpenMap(4);
    void OpenMap(int level)
    {
        if (M.W == null) return; Held = null; _panel.Visible = false; _fill = null; _sig = null; _say.Visible = false;
        if (level == 0 && !InStation && MapS.Orbit.Ship_() is { Destroyed: false } low && W.Over(low.Pos) is >= 0 and var ov && (low.Pos - W.BodyNow[ov]).Length - W.Sys.Bodies[ov].R < 60000 && W.Charted.Any(c => W.PlaceOf(c) is { } q && q.Body == ov && (W.PosOf(c) - low.Pos).Length < 200000)) Sel = "ship";   /* low over the ground: what is charted near her, to pick from */
        if (level == 0) level = InStation ? 1 : MapS.Orbit.Ship_() is { } s && MapS.Orbit.Nearest(s.Pos) is { } b && (W.BodyNow[b.Id] - s.Pos).Length < b.R * 12 || W.GroundBody(P.Frame) >= 0 ? 2 : 3;
        if (level == 4 && MapFor != W.SysHere) { MapFor = W.SysHere; MapAt = W.StarOf(W.SysHere).Ly; MapLy = 60; }
        M.Capture(false); MapS.Open(level);
    }
    public void MapLevel(int l) => MapS.Go(l);
    /// <summary>The station whose decks the station level shows: the one the player walks in, or where their ship is docked.</summary>
    public SiteDef? StationHere()
    {
        if (W.Site(P.Frame) is { Def: "station" } s && W.DefOf(s).Rooms.Count > 0) return s;
        return W.Mine(P) is { Dock: DockState.Docked } sh && W.Site(sh.DockedAt) is { Def: "station" } d && d.Ground == "" && W.DefOf(d).Rooms.Count > 0 ? d : null;
    }
    public void MapPick(string id) { if (id == Sel) return; Sel = id; if (id != "") M.Snd.Play("click", 0.35f, 1.15f, true); MapS.Panel.Dirty(); }
    public void MapCourse(string id) { if (id == "ship" || id.StartsWith("mate:")) return; Target(id); }
    public void MapWaypoint(string id) { if (Syn.Syn == null || id == "ship" || id.StartsWith("mate:")) return; M.Send(new CSyn("ping", id)); M.Hud.Msg("Marked for the syndicate"); M.Snd.Play("click", 0.4f, 1.3f, true); }
    public void MapLayersChanged() { if (MapMarks.Hide.Contains("prices")) Good = ""; MapS.Panel.Dirty(); }
    /// <summary>Whether the player has a contract to or at a place: a small amber dot over its marker.</summary>
    public bool MapJobs(string id) { foreach (var c in P.Jobs) if (c.To == id || c.Site == id) return true; return false; }
    /// <summary>F at the planet and system levels: the view comes back to the player.</summary>
    public void MapFindYou() { var o = MapS.Orbit; if (o.Ship_() is not { } s) return; var b = o.Nearest(s.Pos); o.Go(s.Dock == DockState.Docked ? s.DockedAt : b != null ? Sys_(b) : "", Math.Max(MapView.MinMpp * 8, b != null ? b.R / 120 : MapView.Mpp)); Sel = "ship"; MapS.Panel.Dirty(); }
    string Sys_(Body b) => W.Sys.Ref(b);
    public void Pick(string id) => MapPick(id == Sel ? "" : id);
    public void Target(string id) { if (P.Seated) { M.Send(new CShip("target", 0, id)); Sel = id; M.Snd.Play("click", 0.5f, 0.9f, true); MapS.Panel.Dirty(); } else { M.Hud.Msg("Sit in the pilot seat to set a course"); M.Snd.Play("deny", 0.5f, 1, true); } }
    /// <summary>Marks a place on the HUD, or clears the mark if it is the one marked.</summary>
    public void Track(string id) { Tracking = Tracking == id ? "" : id; M.Snd.Play("click", 0.45f, 1.05f, true); MapS.Panel.Dirty(); }

    /// <summary>What the panel shows, as a string: when it changes, the panel is filled again.</summary>
    public string MapSig()
    {
        var sh = W.Mine(P); var lv = MapS.Shown; string common = $"{lv}|{Sel}|{Good}|{Tracking}|{sh?.Target}|{P.Seated}|{string.Join(",", MapMarks.Hide)}";
        if (lv == 4) return common + StarsSig() + FoundAt(StarSel); if (lv == 1) return common + DeckSig();
        return common + MapS.Orbit.Focus?.Id + "|" + (int)(W.Now / 60) + "|" + P.Jobs.Count + "|" + string.Join(",", W.Prices.Select(p => (int)(p.Value.At / 60))) + "|" + W.Charted.Count;
    }
    /// <summary>Fills the panel for the level shown.</summary>
    public void MapFill(MapSide s) { switch (MapS.Shown) { case 4: StarsFill(s); return; case 1: DeckFill(s); return; } OrbitFill(s); }

    // ---- the planet and system levels
    void OrbitFill(MapSide s)
    {
        var o = MapS.Orbit; string id = Sel; if (id == "" || id != "ship" && !id.StartsWith("mate:") && W.Targets().All(t => t.id != id) && W.PlaceOf(id) == null) id = o.Focus is { } fb ? Sys_(fb) : W.Sys.Ref(W.Sys.Bodies[0]);
        var ship = W.Mine(P);
        if (id == "ship" && ship != null) { YouFill(s, ship); return; }
        if (id.StartsWith("mate:")) { MateFill(s, id[5..]); return; }
        if (W.Sys.BodyAt(id) is { } b) { BodyFill(s, b, ship); return; }
        if (W.PlaceOf(id) is { } pl) { PlaceFill(s, pl, ship); return; }
        if (W.Site(id) is { } st) { SiteFill(s, st, ship); return; }
    }
    void Buttons(MapSide s, string id, bool second = true, string alt = "", Action? altDo = null)
    {
        s.Fill(); var ship = W.Mine(P); bool set = ship?.Target == id;
        s.Button(set ? "COURSE SET" : "SET COURSE", "arrow", true, P.Seated && !set, () => Target(id));
        if (alt != "") s.Button(alt, "zoom", false, true, altDo!); else if (second) s.Button(Tracking == id ? "TRACKED ON HUD" : "TRACK ON HUD", "track", false, true, () => Track(id));
    }
    static string KindWord(BodyKind k) => k switch { BodyKind.Gas => "Gas giant", BodyKind.IceGiant => "Ice giant", BodyKind.Ocean => "Ocean world", BodyKind.Lava => "Molten", BodyKind.Ice => "Icy", BodyKind.Desert => "Desert", _ => "Rocky" };
    static string StarHead(StarKind k) => k.BlackHole ? "BLACK HOLE" : k.Dwarf ? "WHITE DWARF" : $"{k.Letter}-TYPE {(k.Giant ? "GIANT" : "STAR")}";
    void BodyFill(MapSide s, Body b, Ship? ship)
    {
        var sys = W.Sys; var hull = ship?.H ?? HullDef.Kestrel;
        if (b.Kind == BodyKind.Star) { var k = W.StarOf(W.SysHere).Kind; s.Kicker(StarHead(k)); s.Title(b.Name); s.Sub($"{sys.Bodies.Count(x => x.Parent == 0)} worlds · {sys.Sites.Count(x => x.Def == "station")} stations"); s.Gap(16); s.Row("Class", k.Class); s.Row("Temperature", $"{k.TempK:#,0} K"); s.Row("Light", $"{k.Lum:0.###} suns"); s.Fill(); return; }
        int moons = sys.Bodies.Count(x => x.Parent == b.Id); s.Kicker(b.Parent > 0 ? $"MOON · {sys.Bodies[b.Parent].Name}" : moons > 0 ? $"PLANET · {moons} MOON{(moons == 1 ? "" : "S")}" : "PLANET"); s.Title(b.Name);
        s.Sub(b.Parent == 0 ? $"{KindWord(b.Kind)} · {b.Sma / StarSystem.AU:0.0#} AU" : $"{KindWord(b.Kind)} · {Far(b.Sma)}"); s.Gap(16);
        s.Row("Gravity", $"{b.SurfaceG / 9.81:0.00} g");
        s.Row("Air", b.SurfaceP <= 0 ? "None" : Air.Giant(b) ? char.ToUpper(b.Gas[0]) + b.Gas[1..] : $"{(b.SurfaceP < 0.3e5 ? "Thin" : b.SurfaceP > 3e5 ? "Thick" : "Dense")}, {(Air.Fit(b) ? "breathable" : "not breathable")}");
        if (b.Landable) s.Row("Ground", $"{World.GroundTemp(b, 0):0} to {World.GroundTemp(b, 1):0} °C".Replace("-", "−")); else if (!Air.Giant(b)) s.Row("Ground", $"{b.SurfaceT - 273.15:0} °C".Replace("-", "−"));
        if (!Air.Giant(b)) s.Row("Day", Math.Abs(b.Spin) >= 172800 ? $"{Math.Abs(b.Spin) / 86400:0.0} days" : $"{Math.Abs(b.Spin) / 3600:0} h");
        bool can = b.Landable && b.SurfaceG <= hull.Lifts; s.Row("Landing", can ? "Your ship can land" : b.Landable ? $"Too heavy for a {hull.Name}" : Air.Landing(b).Replace("Not landable: ", "No: "), can ? MapLook.Value : MapLook.Muted);
        // what is there
        var here = sys.Sites.Where(x => x.Body == b.Id && x.Def == "station").ToList(); int outc = 0, wr = 0; foreach (var c in W.Charted) if (W.PlaceOf(c) is { } pl && pl.Body == b.Id) { if (pl.Kind == "crash") wr++; else outc++; }
        if (here.Count > 0 || outc + wr > 0) s.Section("HERE");
        foreach (var x in here.Take(5)) { bool ground = x.Ground != ""; var city = ground ? sys.Cities.FirstOrDefault(c => c.Id == x.Id) : null; string sub = city != null ? $"City · {city.People.Replace(" people", "")}" : x.Type + (W.Prices.TryGetValue(x.Id, out var bl) ? $" · prices {MapLook.Ago(W.Now - bl.At).Replace(" ago", " old")}" : ""); s.Item(city != null ? "city" : "station", city != null ? MapLook.Info : MapLook.Good, city?.Name ?? x.Name, sub, () => MapPick(x.Id)); }
        if (outc + wr > 0) s.Item("rock", MapLook.Body2, string.Join(", ", new[] { outc > 0 ? $"{outc} outcrop{(outc == 1 ? "" : "s")}" : "", wr > 0 ? $"{wr} wreck{(wr == 1 ? "" : "s")}" : "" }.Where(t => t != "")), "charted on the ground", () => MapS.Orbit.Planet_(b));
        if (ship != null && outc + wr > 0) Around(s, b, ship.Pos, "NEAREST YOUR SHIP", 5);
        Buttons(s, sys.Ref(b), alt: b.Parent > 0 && MapS.Shown != 5 ? "OPEN MOON" : MapS.Shown == 3 ? "OPEN PLANET" : "", altDo: () => { MapS.Orbit.Planet_(b); Sel = sys.Ref(b); });
    }
    void SiteFill(MapSide s, SiteDef st, Ship? ship)
    {
        var sys = W.Sys; bool ground = st.Ground != ""; var city = ground ? sys.Cities.FirstOrDefault(c => c.Id == st.Id) : null; var pos = W.SiteNow.TryGetValue(st.Id, out var sv) ? sv.pos : W.PosOf(st.Id); double away = ship == null ? 0 : (pos - ship.Pos).Length;
        string kind = st.Def switch { "station" => ground ? city != null ? "CITY PORT" : "BASE" : "STATION", "field" => "ROCK CLUSTER", "wreck" => World.IsFind(st.Id) ? st.Type : "DERELICT", _ => st.Type };
        s.Kicker(kind + (st.Faction != "" ? " · " + Civ.Of(st.Faction).Name : "")); s.Title(st.Def == "field" ? st.Name.Replace("Rock cluster ", "") : st.Name); s.Sub(st.Def == "station" ? $"{st.Type} · {Far(away)}" : Far(away)); s.Gap(12);
        if (st.Body > 0) { var b = sys.Bodies[st.Body]; if (ground) s.Row("On", city != null ? $"{b.Name}, {city.People}" : b.Name); else s.Row("Orbits", $"{b.Name}, {Far((pos - W.BodyNow[b.Id]).Length - b.R)}"); }
        if (st.Def == "station")
        {
            var f = Civ.Of(st.Faction); var step = st.Faction == "" ? Standing.Neutral : W.StandingOf(P, st.Faction);
            s.Row("Docking", step == Standing.Hostile ? "Refused" : "Allowed", step == Standing.Hostile ? MapLook.Bad : null);
            s.Row("Customs", f.Law.Scan <= 0 ? "None" : step <= Standing.Distrusted ? $"Always · you are {step}" : step >= Standing.Trusted ? $"{(f.Law.TrustedScan <= 0 ? "Waived" : "Light")} · you are {step}" : "Random checks");
            s.Row("Prices", W.Prices.TryGetValue(st.Id, out var bl) ? bl.Live ? "Live" : $"Updated {MapLook.Ago(W.Now - bl.At)}" : "Not heard");
            if (Good != "" && bl != null && bl.P.ContainsKey(Good)) { s.Row($"{Items.Get(Good).Name}: pays", $"{bl.Bid(Good)}"); s.Row($"{Items.Get(Good).Name}: asks", bl.Stock(Good) > 0 ? $"{bl.Ask(Good)} · {bl.Stock(Good)} in stock" : "None in stock"); }
            var fx = W.DefOf(st).Fixtures.Select(x => x.Kind).ToHashSet(); var chips = new List<string>(); foreach (var (k, w) in new[] { (Fx.Market, "Market"), (Fx.Board, "Contracts"), (Fx.Shipyard, "Shipyard"), (Fx.Finance, "Credit office"), (Fx.Berths, "Berths"), (Fx.Clinic, "Clinic"), (Fx.Outfitter, "Outfitter") }) if (fx.Contains(k)) chips.Add(w);
            if (chips.Count > 0) { s.Section("SERVICES"); s.Chips(chips); }
        }
        else if (st.Def == "field")
        {
            if (!W.Charted.Contains(st.Id)) s.Row("Survey", "Not surveyed", MapLook.AmberLight); else { var deep = W.Ores(st.Id, true); foreach (var (g, n) in W.Ores(st.Id)) s.Row(Items.Get(g).Name, $"{n} · {deep.GetValueOrDefault(g)} below", n > 0 ? null : MapLook.Muted); }
        }
        Buttons(s, st.Id);
    }
    void PlaceFill(MapSide s, Place pl, Ship? ship)
    {
        var b = W.Sys.Bodies[pl.Body]; var pos = W.PosOf(pl.Id); var cities = W.Sys.Sites.Where(x => x.Body == b.Id && x.Ground != "" && x.Def == "station").ToList(); var near = cities.OrderBy(x => (W.PosOf(x.Id) - pos).Length).FirstOrDefault();
        s.Kicker(pl.Kind == "crash" ? "CRASH SITE" : "OUTCROP"); s.Title(pl.Name.Replace("Outcrop ", "").Replace("Derelict: ", "")); s.Sub(near != null ? $"{b.Name} · {Far(Arc(b, pos, W.PosOf(near.Id)))} from {W.Sys.Cities.FirstOrDefault(c => c.Id == near.Id)?.Name ?? near.Name}" : b.Name); s.Gap(12);
        var (sin, change) = W.SunOver(b.Id, pl.N); s.Row("Now", double.IsInfinity(change) ? (sin > 0 ? "Day, the sun never sets" : "Night, the sun never rises") : $"{(sin > 0 ? "Day" : "Night")}, {Span(change)} to {(sin > 0 ? "sunset" : "sunrise")}");
        s.Row("Temperature", $"{World.GroundTemp(b, sin):0} °C".Replace("-", "−"));
        if (pl.Kind == "crash") s.Row("Recorder", W.Wrecks.FirstOrDefault(k => k.Id == pl.Id) is { RecorderTaken: true } ? "Taken" : "Aboard"); else { var deep = W.Ores(pl.Id, true); foreach (var (g, n) in W.Ores(pl.Id)) s.Row(Items.Get(g).Name, $"{n} · {deep.GetValueOrDefault(g)} below", n > 0 ? null : MapLook.Muted); }
        var others = W.Charted.Select(W.PlaceOf).Where(x => x != null && x.Body == b.Id && x.Id != pl.Id).Select(x => (x: x!, d: Arc(b, pos, W.PosOf(x!.Id)))).OrderBy(x => x.d).Take(4).ToList();
        if (others.Count > 0) { s.Section("NEARBY"); foreach (var (x, d) in others) s.Item(x.Kind == "crash" ? "wreck" : "rock", x.Kind == "crash" ? MapLook.Amber : MapLook.Body2, x.Name, Far(d), () => MapPick(x.Id)); }
        Buttons(s, pl.Id);
    }
    /// <summary>The charted outcrops and wrecks of a world nearest a point, each a line to pick: from low over the ground they all lie under the ship's own marker on the globe.</summary>
    bool Around(MapSide s, Body b, D3 at, string head, int most)
    {
        var l = W.Charted.Select(W.PlaceOf).Where(x => x != null && x.Body == b.Id).Select(x => (x: x!, d: Arc(b, at, W.PosOf(x!.Id)))).Where(x => x.d < 200000).OrderBy(x => x.d).Take(most).ToList(); if (l.Count == 0) return false;
        s.Section(head); foreach (var (x, d) in l) s.Item(x.Kind == "crash" ? "wreck" : "rock", x.Kind == "crash" ? MapLook.Amber : MapLook.Body2, x.Name, Far(d), () => MapPick(x.Id)); return true;
    }
    static double Arc(Body b, D3 a, D3 c) => b.R * Math.Acos(Math.Clamp((a - c).Length / 2 / b.R, 0, 1) is var h ? 1 - 2 * h * h : 1);
    static string Span(double sec) => sec < 3600 ? $"{sec / 60:0} min" : sec < 172800 ? $"{sec / 3600:0} h" : $"{sec / 86400:0} days";
    void YouFill(MapSide s, Ship ship)
    {
        s.Kicker("YOUR SHIP · " + ship.H.Name); s.Title(ship.Name); var near = MapS.Orbit.Nearest(ship.Pos); s.Sub(ship.Dock == DockState.Docked && W.Site(ship.DockedAt) is { } d ? $"Docked at {d.Name}" : near != null ? $"Near {near.Name}" : W.Sys.Name); s.Gap(12);
        s.Row("Speed", $"{(ship.Vel - ship.RefVel).Length:#,0} m/s"); s.Row("Fuel", $"{ship.Fuel:0} of {ship.FuelMax:0}"); if (ship.Target != "") s.Row("Course", W.NameOf(ship.Target)); if (near != null) Around(s, near, ship.Pos, "NEAR YOU", 8); s.Fill();
    }
    void MateFill(MapSide s, string id)
    {
        var m = Syn.Mates.FirstOrDefault(x => x.Id == id); if (m == null) return; s.Kicker("SYNDICATE"); s.Title(m.Name); s.Sub(m.Online ? "Online" : "Offline"); s.Gap(12); if (m.ShipName != "") s.Row("Ship", m.ShipName); if (m.Place != "") s.Row(MateState.Say(m.State) is var w && w.Length > 0 ? char.ToUpper(w[0]) + w[1..] : "At", m.Place); s.Fill();
    }
}
