using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map: one full-screen menu, zoomable from the station's decks to a planet, the system and the galaxy. The level bar at the top left jumps straight to each level (1 to 4) and names what each would show; the layer toggles sit at the left, the details panel at the right, a faint strip of keys along the bottom.
/// The station level draws <see cref="MapDeck"/>, the planet and system levels <see cref="MapView"/>, the galaxy <see cref="StarMapView"/>; only the one in use is in the tree's drawing.</summary>
public partial class MapScreen : Control
{
    /// <summary>The width the details panel and its margin take from the right of the screen.</summary>
    public const float Side = 404;
    public Ui U = null!; public int Level = 3; World W => U.M.W!;
    public MapView Orbit = null!; public StarMapView Stars = null!; public MapDeck Deck = null!; MapChrome _chrome = null!; public MapSide Panel = null!; public LineEdit Find = null!; Control _findBox = null!;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop; Visible = false;
        Orbit = new MapView { U = U }; Deck = new MapDeck { U = U }; Stars = U.Chart();
        foreach (var c in new Control[] { Orbit, Deck, Stars }) { if (c.GetParent() != null) c.GetParent().RemoveChild(c); AddChild(c); c.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); c.Visible = false; }
        _chrome = new MapChrome { S = this }; AddChild(_chrome); _chrome.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        Panel = new MapSide { U = U }; AddChild(Panel); Panel.AnchorLeft = Panel.AnchorRight = 1; Panel.AnchorTop = 0; Panel.AnchorBottom = 1; Panel.OffsetLeft = -Side; Panel.OffsetRight = -24; Panel.OffsetTop = 96; Panel.OffsetBottom = -56;
        _findBox = new Control { Position = new(690, 30), Size = new(300, 38), MouseFilter = MouseFilterEnum.Ignore }; AddChild(_findBox);
        Find = new LineEdit { PlaceholderText = "Find a place or star", Position = new(34, 0), Size = new(196, 38) }; foreach (var s in new[] { "normal", "focus", "read_only" }) Find.AddThemeStyleboxOverride(s, new StyleBoxEmpty()); Find.AddThemeFontOverride("font", MapLook.Text); Find.AddThemeFontSizeOverride("font_size", 15); Find.AddThemeColorOverride("font_color", MapLook.Strong); Find.AddThemeColorOverride("font_placeholder_color", MapLook.Faint); Find.AddThemeColorOverride("caret_color", MapLook.Amber);
        _findBox.AddChild(Find); Find.TextSubmitted += t => { U.MapFind(t); _findBox.QueueRedraw(); }; Find.TextChanged += _ => { U.FindNote = ""; _findBox.QueueRedraw(); };   /* Enter again goes to the next match; Esc or a click away leaves the box */ _findBox.Draw += () => { MapLook.Panel(_findBox, new Rect2(Vector2.Zero, _findBox.Size), 10, new(0.043f, 0.063f, 0.086f, 0.9f), new(0.043f, 0.063f, 0.086f, 0.9f), MapLook.Edge); MapLook.Draw(_findBox, "search", new(19, 19), 15, MapLook.Muted, 2); if (U.FindNote != "") _findBox.DrawString(MapLook.Text, new(_findBox.Size.X - 74, 25), U.FindNote, HorizontalAlignment.Right, 62, 13, MapLook.Muted); };
    }
    /// <summary>Opens the map at a level (1 station, 2 planet, 3 system, 4 galaxy), with the short rise the menus open with.</summary>
    public void Open(int level)
    {
        bool was = Visible; Visible = true; Go(level, !was); if (was) return;
        if (Ux.Instant) { Modulate = Colors.White; Scale = Vector2.One; } else { PivotOffset = Size / 2; Modulate = new Color(1, 1, 1, 0); Scale = new Vector2(1.03f, 1.03f); var t = CreateTween().SetIgnoreTimeScale().SetPauseMode(Tween.TweenPauseMode.Process).SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out); t.TweenProperty(this, "modulate:a", 1f, Ux.OpenTime); t.TweenProperty(this, "scale", Vector2.One, Ux.OpenTime); }
    }
    /// <summary>Whether a level can be shown now: the station only aboard or docked at one with a deck plan.</summary>
    public bool Can(int l) => l switch { 1 => U.StationHere() != null, 2 => Orbit.Planet != null || W.Sys.Bodies.Count > 1, 5 => Orbit.Moon != null, _ => true };
    /// <summary>The levels in the bar's order: by a moon, MOON (5) comes between the station and its planet, and the number keys follow the bar.</summary>
    public int[] Order => Can(5) ? new[] { 1, 5, 2, 3, 4 } : new[] { 1, 2, 3, 4 };
    /// <summary>Goes to a level, as the bar's buttons and the 1 to 4 keys do.</summary>
    public void Go(int level, bool fresh = false)
    {
        if (fresh && level == 2 && Can(5)) level = 5;   /* opened by a moon: the moon's own level */
        if (!Can(level)) return; int from = Level; bool moon = level == 5; if (moon) level = 2; Level = level; U.Current = level == 4 ? "stars" : level == 1 ? "plan" : "nav";
        Orbit.Visible = level is 2 or 3; Stars.Visible = level == 4; Deck.Visible = level == 1; _findBox.Visible = level >= 2;
        if (moon) { if (fresh || from is 1 or 4) Orbit.Start(5); else Orbit.Moon_(Orbit.Moon!); }
        else if (level is 2 or 3) { if (fresh || from is 1 or 4) Orbit.Start(level); else if (level == 2 && Orbit.Planet is { } b) Orbit.Planet_(b); else if (level == 3) Orbit.System_(); }
        if (level == 1) Deck.Start(); if (level == 4) U.StarsOpen();
        Panel.Dirty(); _chrome.QueueRedraw();
    }
    /// <summary>The level now shown: the orbit view counts as planet or system by how close it is.</summary>
    public int Shown => Level is 2 or 3 ? Orbit.Level : Level;

    /// <summary>The HUD (radio, messages, marks) is hidden while the map is open, so nothing of the game's own overlay lies over it.</summary>
    public override void _Notification(int what) { if (what == NotificationVisibilityChanged && U?.M?.Hud is { } h) h.Modulate = Visible ? Colors.Transparent : Colors.White; }
    public override void _Process(double d)
    {
        if (!Visible) return; if (U.M.W == null || U.Current is not ("nav" or "plan" or "stars")) { Visible = false; Find.ReleaseFocus(); return; } if (U.M.Hud is { } hud && hud.Modulate.A > 0) hud.Modulate = Colors.Transparent;
        if (Level is 2 or 3 && (Orbit.Level == 3 ? 3 : 2) != Level) { Level = Orbit.Level == 3 ? 3 : 2; _chrome.QueueRedraw(); Panel.Dirty(); }
        if (Pad.On && !Find.HasFocus()) Stick((float)d);
        _chrome.Tick();
    }
    /// <summary>A controller: the right stick pans (or turns a globe), the triggers zoom, the shoulders change level.</summary>
    void Stick(float dt)
    {
        var s = Pad.Stick(true); float z = Pad.Throttle(); if (s.Length() < 0.05f && Math.Abs(z) < 0.1f) { _zoomAcc = 0; return; }
        if (Level is 2 or 3) { if (s.Length() >= 0.05f) Orbit.Drag(-s * 700 * dt); }
        else if (Level == 4) { if (s.Length() >= 0.05f) { U.MapAt += new D3(s.X, 0, s.Y) * U.MapLy * 0.9 * dt; Stars.Moved(); } }
        else if (Level == 1) Deck.Pan(-s * 700 * dt);
        _zoomAcc += z * dt * 6; while (Math.Abs(_zoomAcc) >= 1) { bool @in = _zoomAcc > 0; _zoomAcc -= Math.Sign(_zoomAcc); var mid = Level is 2 or 3 ? Orbit.Centre : Size / 2; if (Level is 2 or 3) Orbit.Wheel(@in, mid); else if (Level == 4) Stars.Wheel(@in, mid); else Deck.Wheel(@in); }
    }
    float _zoomAcc;
    public override void _UnhandledKeyInput(InputEvent e)
    {
        if (!Visible || e is not InputEventKey { Pressed: true, Echo: false } k) return; var key = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode;
        int l = key switch { Key.Key1 or Key.Kp1 => 1, Key.Key2 or Key.Kp2 => 2, Key.Key3 or Key.Kp3 => 3, Key.Key4 or Key.Kp4 => 4, Key.Key5 or Key.Kp5 => 5, _ => 0 }; var order = Order;
        if (l > 0 && l <= order.Length) { Go(order[l - 1]); GetViewport().SetInputAsHandled(); return; }
        if (key == Key.F) { if (Level == 4) Find.GrabFocus(); else if (Level is 2 or 3) U.MapFindYou(); GetViewport().SetInputAsHandled(); return; }
        if (key == Key.Slash && Level >= 2) { Find.GrabFocus(); GetViewport().SetInputAsHandled(); return; }
        if (key is Key.Pageup or Key.Pagedown && Level == 1) { Deck.Floor(key == Key.Pageup ? 1 : -1); GetViewport().SetInputAsHandled(); }
    }
    public override void _Input(InputEvent e)
    {
        if (!Visible || !Pad.On || e is not InputEventJoypadButton { Pressed: true } jb) return;
        if (jb.ButtonIndex is JoyButton.LeftShoulder or JoyButton.RightShoulder) { var order = Order; int step = jb.ButtonIndex == JoyButton.RightShoulder ? 1 : -1, i = Array.IndexOf(order, Shown) + step; while (i >= 0 && i < order.Length && !Can(order[i])) i += step; if (i >= 0 && i < order.Length) Go(order[i]); GetViewport().SetInputAsHandled(); }
    }
}

/// <summary>The map's fixed parts over the view: the level bar, the layer toggles, the date and credits, and the key strip. It takes the mouse only over its own buttons.</summary>
public partial class MapChrome : Control
{
    public MapScreen S = null!; Ui U => S.U; World W => U.M.W!;
    readonly List<(Rect2 r, int level)> _lv = new(); readonly List<(Rect2 r, string layer, string tip)> _ly = new(); int _hoverLv = -1; string _hoverLy = ""; string _sig = "";
    public override void _Ready() { MouseFilter = MouseFilterEnum.Stop; }
    public override bool _HasPoint(Vector2 p) => _lv.Any(x => x.r.HasPoint(p)) || _ly.Any(x => x.r.HasPoint(p));
    public override string _GetTooltip(Vector2 p) => _ly.FirstOrDefault(x => x.r.HasPoint(p)).tip ?? "";
    /// <summary>Redraws when what it shows changes: the clock's minute, the credits, the names on the bar.</summary>
    public void Tick() { var s = $"{(int)(W.Now / 60)}|{U.M.P.Credits}|{S.Shown}|{Names()}"; if (s != _sig) { _sig = s; QueueRedraw(); } }
    string Names() => string.Join("|", S.Order.Select(Name));
    /// <summary>The real name under each level: the station, the planet, the system, the space it lies in.</summary>
    string Name(int l)
    {
        switch (l)
        {
            case 1: return U.StationHere()?.Name ?? "Not docked";
            case 2: return S.Orbit.Planet?.Name ?? "None near";
            case 5: return S.Orbit.Moon?.Name ?? "";
            case 3: return W.Sys.Name;
            default: var c = W.StarOf(W.SysHere).Claim; return c.IsWild ? "Unclaimed space" : c.Lawless ? "The Drift" : Civ.Of(c.Owners.First()).Short.Replace("the ", "") is var n && n.Length > 0 ? char.ToUpper(n[0]) + n[1..] + " space" : "Settled space";
        }
    }
    static string Head(int l) => l switch { 1 => "STATION", 2 => "PLANET", 3 => "SYSTEM", 5 => "MOON", _ => "GALAXY" };
    static readonly (string layer, string icon, string tip)[][] Layers =
    {
        new[] { ("counters", "counter", "Counters"), ("people", "person", "People"), ("berths", "berth", "Berths"), ("doors", "doors", "Air and doors") },
        new[] { ("cities", "city", "Cities and ports"), ("outcrops", "rock", "Outcrops"), ("wrecks", "wreck", "Wrecks"), ("bases", "station", "Bases"), ("waypoints", "pin", "Waypoints"), ("day", "day", "Day and night") },
        new[] { ("stations", "station", "Stations"), ("prices", "credit", "Prices"), ("rocks", "rock", "Rock clusters and wrecks"), ("syndicate", "syndicate", "Syndicate"), ("waypoints", "pin", "Waypoints"), ("danger", "danger", "Danger") },
        new[] { ("faction", "faction", "Faction space"), ("fuel", "fuel", "Fuel sold"), ("discoveries", "star", "Your discoveries"), ("pirates", "danger", "Pirate reports"), ("gsyndicate", "syndicate", "Syndicate"), ("gwaypoints", "pin", "Waypoints") },
    };
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { int h = _lv.FirstOrDefault(x => x.r.HasPoint(m.Position), (default, -1)).level; string l = _ly.FirstOrDefault(x => x.r.HasPoint(m.Position)).layer ?? ""; if (h != _hoverLv || l != _hoverLy) { _hoverLv = h; _hoverLy = l; QueueRedraw(); } }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } b)
        {
            foreach (var (r, l) in _lv) if (r.HasPoint(b.Position)) { if (S.Can(l)) { U.M.Snd.Play("click", 0.4f, 1.1f, true); S.Go(l); } AcceptEvent(); return; }
            foreach (var (r, l, _) in _ly) if (r.HasPoint(b.Position)) { if (!MapMarks.Hide.Remove(l)) MapMarks.Hide.Add(l); U.M.Snd.Play("click", 0.35f, 1.2f, true); U.MapLayersChanged(); QueueRedraw(); AcceptEvent(); return; }
        }
    }
    public override void _Draw() { long t0 = MapCost.Start(); Draw_(); MapCost.Part("chrome", t0); MapCost.Add(t0); }
    void Draw_()
    {
        if (U.M.W == null) return; _lv.Clear(); _ly.Clear(); int shown = S.Shown;
        // the level bar
        float x = 24, y = 20, h = 53; var order = S.Order; int n = order.Length; var names = order.Select(Name).ToArray(); var ws = new float[n]; for (int i = 0; i < n; i++) ws[i] = Math.Max(n > 4 ? 104 : 120, Math.Max(MapLook.Len(MapLook.Semi, names[i], 15), MapLook.Len(MapLook.Wide(1.4f), Head(order[i]), 9) + 24) + 32);
        float total = ws.Sum() + (n - 1) * 12; var bar = new Rect2(x, y, total, h); MapLook.Panel(this, bar, 18, new(0.039f, 0.055f, 0.078f, 0.88f), new(0.039f, 0.055f, 0.078f, 0.88f), MapLook.Edge);
        float cx = x; for (int i = 0; i < n; i++)
        {
            int l = order[i]; var r = new Rect2(cx, y + 1, ws[i], h - 2); bool on = shown == l, can = S.Can(l), hov = _hoverLv == l && can && !on; _lv.Add((r, l));
            if (on) { var p = MapLook.Cut(r, i == 0 ? 17 : 0); var cols = p.Select(q => new Color(MapLook.Amber, 0.04f).Lerp(new Color(MapLook.Amber, 0.2f), (q.Y - r.Position.Y) / r.Size.Y)).ToArray(); DrawPolygon(i == 0 ? p : new[] { r.Position, new(r.End.X, r.Position.Y), r.End, new(r.Position.X, r.End.Y) }, i == 0 ? cols : new[] { cols[0], cols[0], cols[2], cols[2] }); DrawLine(new(r.Position.X, r.End.Y - 1), new(r.End.X, r.End.Y - 1), MapLook.Amber, 2); }
            else if (hov) DrawRect(r, new Color(1, 1, 1, 0.03f));
            float kx = cx + 16; float kw = MapLook.Key(this, (i + 1).ToString(), kx, y + 19, 10, 4, 13); var hc = on ? MapLook.Amber : can ? MapLook.Faint : MapLook.GoneHead; DrawString(MapLook.Wide(1.4f), new(kx + kw + 6, y + 19), Head(l), HorizontalAlignment.Left, -1, 9, hc);
            var nc = on ? MapLook.AmberLight : can ? MapLook.Body2 : MapLook.Gone; DrawString(MapLook.Semi, new(kx, y + 41), names[i], HorizontalAlignment.Left, -1, 15, nc);
            cx += ws[i]; if (i < n - 1) { DrawString(MapLook.Text, new(cx + 2, y + 32), "›", HorizontalAlignment.Left, -1, 14, MapLook.Edge); cx += 12; }
        }
        // the layer toggles
        var lays = Layers[(shown == 5 ? 2 : shown) - 1]; if (U.M.Alone) lays = lays.Where(l => !l.layer.EndsWith("syndicate") && !l.layer.EndsWith("waypoints")).ToArray(); float ly = 110, lh = lays.Length * 40 + 10; MapLook.Panel(this, new Rect2(24, ly, 50, lh), 10, new(0.039f, 0.055f, 0.078f, 0.8f), new(0.039f, 0.055f, 0.078f, 0.8f), MapLook.Rule);
        for (int i = 0; i < lays.Length; i++) { var (l, ic, tip) = lays[i]; var r = new Rect2(30, ly + 6 + i * 40, 38, 38); bool on = !MapMarks.Hide.Contains(l); _ly.Add((r, l, tip)); if (on) DrawRect(r, new Color(MapLook.Amber, 0.1f)); else if (_hoverLy == l) DrawRect(r, new Color(1, 1, 1, 0.04f)); MapLook.Draw(this, ic, r.GetCenter(), 19, on ? MapLook.Amber : _hoverLy == l ? MapLook.Muted : MapLook.Off); }
        // the date and credits
        var cr = $"{U.M.P.Credits:#,0}"; float cw = MapLook.Len(MapLook.Semi, cr, 24), rx = Size.X - 28 - cw; DrawString(MapLook.Semi, new(rx, 58), cr, HorizontalAlignment.Left, -1, 24, MapLook.Amber); MapLook.Draw(this, "credit", new(rx - 18, 49), 20, MapLook.Amber); var date = MapLook.Date(W.Now); DrawString(MapLook.Text, new(rx - 36 - MapLook.Len(MapLook.Text, date, 15), 54), date, HorizontalAlignment.Left, -1, 15, MapLook.Muted);
        // the key strip
        var keys = (shown == 5 ? 2 : shown) switch { 1 => new[] { ("Wheel", "zoom"), ($"1–{order.Length}", "level"), ("Drag", "pan"), ("PgUp PgDn", "deck"), (Binds.Label("map"), "close") }, 2 => new[] { ("Wheel", "zoom"), ($"1–{order.Length}", "level"), ("Drag", "turn"), ("F", "find"), (Binds.Label("map"), "close") }, _ => new[] { ("Wheel", "zoom"), ($"1–{order.Length}", "level"), ("Drag", "pan"), ("F", "find"), (Binds.Label("map"), "close") } };
        if (Pad.On) keys = new[] { ("R", "pan"), (Pad.Trig(true) + " " + Pad.Trig(false), "zoom"), ("LB RB", "level"), (Pad.Name(JoyButton.B), "close") };
        float tw = keys.Sum(k => MapLook.Len(MapLook.Bold, k.Item1, 12) + 12 + 7 + MapLook.Len(MapLook.Text, k.Item2, 13)) + 26 * (keys.Length - 1), kx2 = (Size.X - tw) / 2, ky = Size.Y - 21; var fade = new Color(1, 1, 1, 0.85f);
        foreach (var (k, what) in keys) { kx2 += MapLook.Key(this, k, kx2, ky, 12) + 7; DrawString(MapLook.Text, new(kx2, ky), what, HorizontalAlignment.Left, -1, 13, MapLook.Faint * fade); kx2 += MapLook.Len(MapLook.Text, what, 13) + 26; }
    }
}
