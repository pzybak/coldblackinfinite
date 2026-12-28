using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>An item in the menus' left column, in Michroma. Lit amber (a soft band fading to the right and a bar at its left) when it is the page showing, or, where it follows, while it is under the pointer or in focus.</summary>
public partial class MenuItem : Button
{
    /// <summary>Lit: the page it opened is showing. Follow: lit while in focus (the title screen and the pause list, where nothing is open yet). Faint: the items set apart at the bottom (Quit, Save and quit).</summary>
    public bool Lit, Follow, Faint;
    public MenuItem(string text, bool faint = false)
    {
        Text = text.ToUpperInvariant(); Faint = faint; FocusMode = FocusModeEnum.All; Alignment = HorizontalAlignment.Left; MouseDefaultCursorShape = CursorShape.PointingHand; AddThemeFontOverride("font", Ux.Wide(14, 0.14f)); AddThemeFontSizeOverride("font_size", 14);
        var e = new StyleBoxEmpty { ContentMarginLeft = 22, ContentMarginRight = 22, ContentMarginTop = 13, ContentMarginBottom = 13 }; foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus", "disabled" }) AddThemeStyleboxOverride(s, e);
        AddThemeConstantOverride("shadow_offset_x", 0); AddThemeConstantOverride("shadow_offset_y", 0); FocusEntered += Restyle; FocusExited += Restyle; MouseEntered += () => { if (IsVisibleInTree()) GrabFocus(); };
    }
    public override void _Ready() => Restyle();
    bool On => Lit || Follow && HasFocus();
    /// <summary>Sets the colours for lit, plain or faint, and redraws the band.</summary>
    public void Restyle()
    {
        var c = On ? Ux.Light : Faint ? Ux.Faint : Ux.Body2; var near = On ? Ux.Light : Faint ? Ux.Body2 : Ux.Strong; foreach (var s in new[] { "font_color", "font_pressed_color", "font_disabled_color" }) AddThemeColorOverride(s, c); foreach (var s in new[] { "font_hover_color", "font_focus_color", "font_hover_pressed_color" }) AddThemeColorOverride(s, near);
        AddThemeColorOverride("font_shadow_color", On ? Ux.A(Ux.Amber, 0.3f) : Colors.Transparent); AddThemeConstantOverride("shadow_outline_size", On ? 7 : 0); QueueRedraw();
    }
    public override void _Draw()
    {
        if (!On) return; var r = new Rect2(Vector2.Zero, Size); Ux.Box(GetCanvasItem(), r, new CutBox { Grad = true, Across = true, Fill = Ux.A(Ux.Amber, 0.2f), Fill2 = Ux.A(Ux.Amber, 0), CutTL = Ux.ItemCut, CutBR = Ux.ItemCut });
        DrawColoredPolygon(new Vector2[] { new(0, Ux.ItemCut), new(3, Ux.ItemCut - 3), new(3, Size.Y), new(0, Size.Y) }, Ux.Amber);
    }
}

/// <summary>The frame of the menus (the title screen, the pause menu and every page they open): a column of Michroma items at the left over the game, the selected one lit amber, and the open page to its right. Each page is an ordinary window (<see cref="Show"/>); its panel is put into the frame's page area, as the hub does with its tabs.</summary>
public partial class Ui
{
    Control _front = null!, _mid = null!, _colRoot = null!, _menuArea = null!; VBoxContainer _col = null!, _menuSaved = null!; HBoxContainer _menuStrip = null!; ColorRect _menuBlur = null!; TextureRect _menuShade = null!; ShaderMaterial _menuMat = null!; Wordmark _mark = null!;
    /// <summary>What Esc (a controller's B) does on the page showing; null where Esc closes the menu (the pause list) or does nothing (the title screen).</summary>
    Action? _esc; string _lit = "", _placed = "", _colKey = "", _colMode = ""; bool _confirmFront; double _savedAt;
    /// <summary>The pages drawn in the frame.</summary>
    static readonly HashSet<string> MenuPages = new() { "main", "pause", "options", "binds", "help", "death", "host", "hosting", "players", "playtest", "rejoining", "new", "load", "multi", "joining", "lost", "error" };
    public bool Front => !InLook && (M.W == null || MenuPages.Contains(Current) || Current == "confirm" && _confirmFront); bool InGame => M.W != null;
    /// <summary>Which column shows: the title screen's, the pause menu's, the settings' categories, or the death screen.</summary>
    string Mode => Current == "confirm" && _colMode != "" ? _colMode : Current is "options" or "binds" ? "settings" : Current == "death" ? "death" : InGame ? "pause" : "title";
    /// <summary>Where the open page goes, on the 1600x900 canvas (from the mockups).</summary>
    Rect2 Area() => Mode switch { "settings" => new(560, 170, 760, Size.Y - 260), "title" => new(720, 120, 760, Size.Y - 210), _ => new(560, 120, 820, Size.Y - 210) };
    float ColWidth => Mode switch { "title" => 520, "settings" => 360, _ => Current is "pause" or "death" ? 440 : 360 };

    void InitFront(Control mid)
    {
        _mid = mid; _front = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false }; AddChild(_front); MoveChild(_front, 0); _front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _menuMat = new ShaderMaterial { Shader = Mats.Sh("menu_back") }; _menuBlur = new ColorRect { Material = _menuMat, MouseFilter = MouseFilterEnum.Ignore }; _front.AddChild(_menuBlur); _menuBlur.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        var dark = new Color(4 / 255f, 6 / 255f, 9 / 255f); _menuShade = new TextureRect { MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, Texture = new GradientTexture2D { Width = 256, Height = 4, Gradient = new Gradient { Colors = new[] { new Color(dark, 0.94f), new Color(dark, 0.75f), new Color(dark, 0.35f) }, Offsets = new[] { 0f, 0.4f, 1f } } } }; _front.AddChild(_menuShade); _menuShade.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _colRoot = new Control { MouseFilter = MouseFilterEnum.Ignore, Position = new(140, 0) }; _front.AddChild(_colRoot); _col = Ux.Col(null, 4); _col.Alignment = BoxContainer.AlignmentMode.Center; _colRoot.AddChild(_col); _col.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _mark = new Wordmark { CustomMinimumSize = new(478, 478 / Wordmark.Units * 14) };
        _menuArea = new Control { MouseFilter = MouseFilterEnum.Ignore }; _front.AddChild(_menuArea);
        _menuStrip = Ux.Row(null, 7); _front.AddChild(_menuStrip); _menuStrip.MouseFilter = MouseFilterEnum.Stop; _menuStrip.MouseDefaultCursorShape = CursorShape.PointingHand; _menuStrip.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Ux.Clicked?.Invoke(); _esc?.Invoke(); } };
        _menuSaved = Ux.Col(null, 3); _front.AddChild(_menuSaved);
    }
    /// <summary>Called from <see cref="Place"/>: puts the page into the frame, builds the column for it, and slides in what is new.</summary>
    void MenuPlace()
    {
        bool on = Front, was = _front.Visible; _front.Visible = on; if (!on) return;
        _menuBlur.Visible = InGame; _panel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); _panel.Theme = Ux.Theme; _body.SizeFlagsVertical = SizeFlags.ExpandFill; _scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Auto; var ft = (HBoxContainer)_foot; ft.Alignment = BoxContainer.AlignmentMode.End; ft.AddThemeConstantOverride("separation", 12);
        if (_panel.GetParent() != _menuArea) _panel.Reparent(_menuArea, false); var a = Area(); _menuArea.Position = a.Position; _menuArea.Size = a.Size;
        if (Current != "confirm") _lit = LitOf(Current); var mode = Mode; Column(); if (!was || mode != _colMode) { _colMode = mode; Slide(_col); if (!was && InGame) Fade(); }
        if (Current != _placed) { _placed = Current; Slide(_panel); }
    }
    /// <summary>After Show has sized the panel: in the frame it takes the page area, without the old title.</summary>
    void MenuFit() { if (!Front) return; ((Control)_title.GetParent()).Visible = false; var a = Area(); _panel.CustomMinimumSize = a.Size; _panel.Position = Vector2.Zero; _panel.Size = a.Size; }
    /// <summary>After a page has filled: the footer shows only if it has something in it.</summary>
    void MenuAfter() { if (!Front) return; _foot.Visible = _foot.GetChildCount() > 0; _menuStrip.Visible = Mode == "settings"; }
    /// <summary>The blurred game fades in under the menu.</summary>
    void Fade() { if (Ux.Instant) { _menuMat.SetShaderParameter("fade", 1f); return; } _menuMat.SetShaderParameter("fade", 0f); var t = CreateTween().SetIgnoreTimeScale().SetPauseMode(Tween.TweenPauseMode.Process); t.SetPauseMode(Tween.TweenPauseMode.Process); t.TweenMethod(Callable.From<float>(f => _menuMat.SetShaderParameter("fade", f)), 0f, 1f, 0.2f); }
    /// <summary>The open window's panel, for the tests.</summary>
    public Control PagePanel => _panel;
    /// <summary>The menus' open transition: from 12 px to the left and transparent, over 200 ms. It ends at the corner of what holds it, never where the panel was before: the same panel is also the window in the middle of the screen, and the slide used to carry it back there.</summary>
    static void Slide(Control c)
    {
        var at = Vector2.Zero; if (Ux.Instant) { c.Modulate = Colors.White; c.Position = at; return; } c.Modulate = new(1, 1, 1, 0); c.Position = at - new Vector2(12, 0);
        var t = c.CreateTween().SetIgnoreTimeScale().SetPauseMode(Tween.TweenPauseMode.Process).SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out); t.SetPauseMode(Tween.TweenPauseMode.Process); t.TweenProperty(c, "modulate:a", 1f, 0.2f); t.TweenProperty(c, "position", at, 0.2f);
    }
    /// <summary>The column item that a page belongs to, lit while it shows.</summary>
    string LitOf(string id) => id switch { "multi" or "joining" or "lost" or "rejoining" => "multi", "hosting" => "host", "options" or "binds" => "set" + _setCat, "main" or "pause" or "death" or "error" => "", _ => id };

    // ---- the column
    /// <summary>Everything the column depends on, so it is built again only when one of them changes.</summary>
    string ColKey() => $"{Mode}|{Current is "main" or "pause" or "death"}|{_lit}|{Pad.On}|{(InGame ? $"{M.Hosting}{M.Remote}{MayTest}{P.Dead}{M.Shared}" : _titleSaves)}";
    /// <summary>Builds the column for the page showing: the title screen's items under the wordmark, the pause menu's, the settings' categories, or the death screen's.</summary>
    void Column(bool force = true)
    {
        var key = ColKey(); if (!force && key == _colKey) return; _colKey = key; var had = GetViewport().GuiGetFocusOwner() is MenuItem fm && _col.IsAncestorOf(fm) ? fm.Text : "";
        _mark.GetParent()?.RemoveChild(_mark); foreach (var c in _col.GetChildren()) { _col.RemoveChild(c); c.QueueFree(); } _colRoot.Size = new(ColWidth, Size.Y); _menuSaved.Visible = false;
        bool list = Current is "main" or "pause" or "death";
        MenuItem It(string id, string text, Action a, bool faint = false) { var b = new MenuItem(text, faint) { Lit = id != "" && id == _lit, Follow = list }; b.Pressed += () => { Ux.Clicked?.Invoke(); a(); }; _col.AddChild(b); return b; }
        void Head(string s) { var l = Ux.Caps(_col, s, 12, Ux.Amber, 0.3f); var m = new MarginContainer(); m.AddThemeConstantOverride("margin_left", 22); m.AddThemeConstantOverride("margin_bottom", 6); _col.RemoveChild(l); m.AddChild(l); _col.AddChild(m); Rule(0, 18, Ux.Edge); }
        void Rule(int top, int below, Color c) { var r = new Drawn { CustomMinimumSize = new(0, 1 + top + below), D = d => { float w = d.Size.X - 44; for (int i = 0; i < 24; i++) d.DrawRect(new(22 + w * i / 24, top, w / 24 + 0.5f, 1), Ux.A(c, 1 - i / 24f)); } }; _col.AddChild(r); }
        switch (Mode)
        {
            case "title":
                var saves = TitleSaves(); var mm = new MarginContainer(); foreach (var (k, v) in new[] { ("margin_left", 22), ("margin_bottom", 6) }) mm.AddThemeConstantOverride(k, v); mm.AddChild(_mark); _col.AddChild(mm); _mark.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
                _col.AddChild(new Drawn { CustomMinimumSize = new(0, 2 + 8 + 34), D = d => { for (int i = 4; i >= 1; i--) d.DrawRect(new(22 - i * 2, 8 - i * 2, 120 + i * 4, 2 + i * 4), Ux.A(Ux.Amber, 0.05f)); d.DrawRect(new(22, 8, 120, 2), Ux.Amber); } });
                if (saves.Count > 0) { var f = saves[0]; It("continue", "Continue", () => LoadSave(f)); var ab = About(f); var l = Ux.Text(null, $"{ab.who} · {ab.sys} · {Ux.Ago((DateTime.Now - System.IO.File.GetLastWriteTime(f)).TotalSeconds)}", Ux.Sz.Small, Ux.Muted); var lm = new MarginContainer(); lm.AddThemeConstantOverride("margin_left", 25); lm.AddThemeConstantOverride("margin_bottom", 8); lm.AddChild(l); _col.AddChild(lm); }
                It("new", "New game", NewGame); if (saves.Count > 0) It("load", "Load game", LoadGame); It("multi", "Multiplayer", Multi); It("set", "Settings", () => Options(MainMenu)); It("help", "Controls", () => Help(MainMenu)); Rule(14, 14, Ux.Line); It("quit", "Quit", () => GetTree().Quit(), true);
                break;
            case "settings":
                Head("Settings"); string[] cats = { "Graphics", "Audio", "Controls", "Gameplay" }; for (int i = 0; i < cats.Length; i++) { int k = i; It("set" + i, cats[i], () => { _setCat = k; Options(_setBack); }); }
                break;
            case "death":
                Head("You died"); var cause = Ux.Para(_col, $"You {P.Cause}.".Replace("You killed", "You were killed").Replace("You your ship", "You were aboard when your ship"), Ux.Sz.Row, Ux.Body); var why = Ux.Para(_col, W.Permadeath ? (M.Remote ? "Permadeath is on here. Join again to start over as somebody new." : W.Players.Count > 1 ? "Permadeath is on. Load this game again to start over as somebody new." : "Permadeath is on. This save will be deleted.") : "You will respawn at a clinic. Items you were carrying stay where you died for 24 hours.", Ux.Sz.Small, Ux.Muted);
                foreach (var l in new[] { cause, why }) { var m = new MarginContainer(); m.AddThemeConstantOverride("margin_left", 22); m.AddThemeConstantOverride("margin_right", 22); m.AddThemeConstantOverride("margin_bottom", 10); _col.RemoveChild(l); m.AddChild(l); _col.AddChild(m); }
                if (W.Permadeath) It("", "Main menu", () => { Current = ""; M.Leave(); }); else It("", "Respawn", () => { M.Send(new CRespawn()); Current = ""; Close(); });
                break;
            default:
                Head(M.Shared ? "Menu" : "Paused"); bool alive = !P.Dead;
                It("", "Resume", Close); if (Pad.On && alive) { It("nav", "Map", Nav); It("contracts", "Contracts", Contracts); }
                It("set", "Settings", () => Options(Pause)); It("help", "Controls", () => Help(Pause)); if (!M.Remote) It("host", M.Hosting ? "Hosting" : "Open to other players", HostPage); if (M.Remote || M.Hosting) It("players", "Players", Players); if (MayTest) It("playtest", "Playtest", Playtest);
                if (Current == "pause")
                {
                    Rule(14, 14, Ux.Line); if (M.Remote) It("", "Disconnect", () => { Current = ""; M.Paused = false; M.Leave(); }, true); else { It("", "Save and exit to menu", () => { Current = ""; M.Paused = false; M.Leave(); }, true); It("", "Save and quit", () => { M.StopHosting(); M.SaveNow(); GetTree().Quit(); }, true); }
                    _menuSaved.Visible = true; Saved(true);
                }
                break;
        }
        if (had != "") FirstFocus(had);
    }
    List<string>? _titleList; string _titleSaves = "";
    /// <summary>The saves for the title screen, read when it is built (not every frame).</summary>
    List<string> TitleSaves() { _titleList = Saves(); _titleSaves = _titleList.Count.ToString(); return _titleList; }
    /// <summary>The save and when it was last written, at the bottom left of the pause menu.</summary>
    void Saved(bool fill)
    {
        if (fill) { foreach (var c in _menuSaved.GetChildren()) { _menuSaved.RemoveChild(c); c.QueueFree(); } Ux.Text(_menuSaved, $"{P.Name} · {W.Chart(W.SysOf(P))?.Name ?? W.Sys.Name}", Ux.Sz.Small, Ux.Muted); Ux.Text(_menuSaved, "", Ux.Sz.Small, Ux.Faint); _savedAt = -1; }
        if (_menuSaved.GetChildCount() < 2 || _menuSaved.GetChild(1) is not Label l) return; var f = M.SavePath; l.Text = M.Remote || f == "" || !System.IO.File.Exists(f) ? "" : $"Saved {Ux.Ago((DateTime.Now - System.IO.File.GetLastWriteTime(f)).TotalSeconds)}"; l.Visible = l.Text != "";
    }

    // ---- every frame, keys
    void FrontProcess(float dt)
    {
        if (!Front) { if (_front.Visible) _front.Visible = false; return; }
        _colRoot.Size = new(ColWidth, Size.Y); _menuSaved.Position = new(162, Size.Y - 50 - _menuSaved.Size.Y); _menuStrip.Position = new((Size.X - _menuStrip.Size.X) / 2, Size.Y - 16 - _menuStrip.Size.Y);
        if (_menuStrip.Visible) { var k = Pad.On ? Pad.Name(JoyButton.B) : "Esc"; if (_menuStrip.GetChildCount() == 0 || ((Label)_menuStrip.GetChild(0)).Text != k) { foreach (var c in _menuStrip.GetChildren()) { _menuStrip.RemoveChild(c); c.QueueFree(); } var cap = Ux.KeyCap(_menuStrip, k, 12); Ux.Text(_menuStrip, "back", 13, Ux.Faint); } }
        if (M.Menu is { } sc) { _mark.Mat.SetShaderParameter(Sn.Of("sun"), sc.SunUv); _mark.Mat.SetShaderParameter(Sn.Of("light"), sc.Light); }
        if (Open) Column(false); if (_menuSaved.Visible && (_savedAt += dt) > 1) { _savedAt = 0; Saved(false); }
        if (Open && Pad.On && GetViewport().GuiGetFocusOwner() == null) FirstFocus("any");
    }
    void FrontInput(InputEvent e)
    {
        if (!Open || LookInput(e)) return; if (!Front) { if (Pad.On && GetViewport().GuiGetFocusOwner() == null && (e.IsActionPressed("ui_down") || e.IsActionPressed("ui_up") || e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right"))) FirstFocus("any"); return; }
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 }) { M.Set.Full = !M.Set.Full; M.Set.Apply(M); if (Current == "options") Refill(); return; }
        if (Current == "help" && (e.IsActionPressed("ui_down", true) || e.IsActionPressed("ui_up", true))) { GetViewport().SetInputAsHandled(); _scroll.ScrollVertical += e.IsAction("ui_down") ? 70 : -70; return; } /* the controls page has nothing to choose: the D-pad reads down it */
        if (e.IsActionPressed("ui_cancel") && _esc != null) { GetViewport().SetInputAsHandled(); Ux.Clicked?.Invoke(); _esc(); }
        else if (GetViewport().GuiGetFocusOwner() == null && (e.IsActionPressed("ui_down") || e.IsActionPressed("ui_up"))) { GetViewport().SetInputAsHandled(); FirstFocus("any"); }
    }
    /// <summary>Where the keyboard or controller starts on a page: the column's first item on a list, otherwise the page's first control (the column's lit item if it has none). keep names a button to go back to after the page is built again.</summary>
    void FirstFocus(string keep = "")
    {
        if (!Open) return;
        if (!Front)
        {
            if (!Pad.On) return; if (Views.FirstOrDefault(v => v.IsVisibleInTree()) is { } sv) { sv.GrabFocus(); return; } /* on a screen with squares, the controller starts in them */
            var al = Focusable(_panel).ToList(); if (keep == "") keep = Current == "confirm" ? "No" : ""; (al.FirstOrDefault(c => keep != "" && c is Button b && b.Text == keep) ?? al.FirstOrDefault(c => c is Button { Disabled: false }) ?? al.FirstOrDefault())?.GrabFocus(); return;
        }
        if (keep == "" && Current == "death") return; /* whatever key was held at the moment of death must not press the button */
        var col = Focusable(_col).OfType<MenuItem>().ToList(); var page = Focusable(_panel).ToList();
        if (keep != "" && keep != "any") { if ((col.Concat(page).FirstOrDefault(c => c is Button b && b.Text == keep)) is { } k) { k.GrabFocus(); return; } }
        if (Current is "main" or "pause" or "death") { col.FirstOrDefault()?.GrabFocus(); return; }
        if (Current == "help") return; /* nothing to choose there: the D-pad scrolls it (FrontInput) */
        if (keep == "" && !Pad.On) return; /* with the mouse, nothing on a page is in focus until the keyboard is used */
        var first = Current == "confirm" ? page.FirstOrDefault(c => c is Button b && b.Text == "NO") : null; (first ?? page.FirstOrDefault(c => c is Button { Disabled: false } or LineEdit or Slider) ?? col.FirstOrDefault(c => c.Lit) ?? col.FirstOrDefault())?.GrabFocus();
    }
    static IEnumerable<Control> Focusable(Node n) { foreach (var c in n.GetChildren()) { if (c is Control { FocusMode: FocusModeEnum.All } k && k.IsVisibleInTree()) yield return k; foreach (var d in Focusable(c)) yield return d; } }
    /// <summary>Places the panel: into the hub, the menus' frame, or the middle of the screen as a plain window.</summary>
    void Place()
    {
        var host = InHub ? _hubContent : Front ? _menuArea : _mid; if (_panel.GetParent() != host) _panel.Reparent(host, false); M.Hud.Visible = !Front && !InHub;
        _panel.Theme = InHub || Front || Current == "jot" ? Ux.Theme : null; _title.AddThemeColorOverride("font_color", Current == "jot" ? Ux.Muted : Amber); _title.AddThemeFontOverride("font", Current == "jot" ? Ux.Wide(12, 0.16f) : Type.Bold); _title.AddThemeFontSizeOverride("font_size", Current == "jot" ? 12 : 32);
        _scroll.VerticalScrollMode = ScrollContainer.ScrollMode.Auto; var ft = (HBoxContainer)_foot; ft.Alignment = Current == "jot" ? BoxContainer.AlignmentMode.End : BoxContainer.AlignmentMode.Begin; ft.AddThemeConstantOverride("separation", Current == "jot" ? 10 : 4); _panel.Modulate = Colors.White;
        HubPlace(); TermPlace(); LookPlace(); MenuPlace(); if (!Front) _placed = ""; if (Current == "jot") _panel.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.Top, Fill2 = Ux.Bottom, Grad = true, Edge = Ux.Edge, Diag = true, Scan = true, CutTL = Ux.BigCut, CutBR = Ux.BigCut, ContentMarginLeft = 30, ContentMarginRight = 30, ContentMarginTop = 24, ContentMarginBottom = 24 });
    }

    // ---- parts of the pages
    /// <summary>A page's section label, as at the top of each page: Michroma 10, muted.</summary>
    Label Section(Container p, string s) => Ux.Caps(p, s, 10, Ux.Muted, 0.16f);
    /// <summary>A row of a settings page: its name (and a faint line under it) at the left, what sets it at the right in a box w wide, a faint line below.</summary>
    HBoxContainer SetRow(Container p, string name, string sub = "", float w = 330, int pad = 13)
    {
        var pc = new PanelContainer(); var sb = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = pad, ContentMarginBottom = pad }; pc.AddThemeStyleboxOverride("panel", sb); p.AddChild(pc);
        var r = Ux.Row(pc, 20); var l = Ux.Col(r, 2); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.Alignment = BoxContainer.AlignmentMode.Center; var nl = Ux.Text(l, name, Ux.Sz.Row, new("e1e7ee")); nl.AutowrapMode = TextServer.AutowrapMode.WordSmart; if (sub != "") Ux.Text(l, sub, 13, Ux.Faint).AutowrapMode = TextServer.AutowrapMode.WordSmart;
        var right = Ux.Row(r, 4); right.CustomMinimumSize = new(w, 0); right.Alignment = BoxContainer.AlignmentMode.End; right.SizeFlagsVertical = SizeFlags.ShrinkCenter; return right;
    }
    /// <summary>LOW MEDIUM HIGH in a settings row, filling its box.</summary>
    void Seg(HBoxContainer right, IList<string> opts, int chosen, Action<int> pick, int size = Ux.Sz.Button) { var s = Ux.Segments(right, opts, chosen, i => { pick(i); Refill(); }, 0, size); s.SizeFlagsHorizontal = SizeFlags.ExpandFill; }
    /// <summary>The big square switch at the right of a settings row.</summary>
    Switch Sw(HBoxContainer right, bool on, Action<bool> set) { var s = Ux.Toggle(right, "", on, set, true); s.AddThemeStyleboxOverride("normal", new StyleBoxEmpty { ContentMarginLeft = 52 }); foreach (var k in new[] { "hover", "pressed", "focus", "hover_pressed", "disabled" }) s.AddThemeStyleboxOverride(k, new StyleBoxEmpty { ContentMarginLeft = 52 }); s.CustomMinimumSize = new(52, 26); return s; }
    /// <summary>A slider filling a settings row's box, its value at the right.</summary>
    void Sl(HBoxContainer right, double lo, double hi, double v, Action<double> set, Func<double, string> say, double step = 0) { var s = Ux.Slider(right, lo, hi, v, set, say, 330, step); s.SizeFlagsHorizontal = SizeFlags.ExpandFill; }
    /// <summary>A text field filling a settings row's box (or w wide).</summary>
    LineEdit Fld(HBoxContainer right, string hint, string text, Action<string> changed, int max = 60, float w = 0, bool secret = false)
    {
        var e = Ux.Field(right, hint, text, changed, "", null, Ux.Sz.Text, max); e.Secret = secret; var pc = (PanelContainer)e.GetParent().GetParent(); pc.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.Inset, Edge = Ux.Edge, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 2, ContentMarginBottom = 2 });
        if (w > 0) { pc.SizeFlagsHorizontal = SizeFlags.ShrinkEnd; pc.CustomMinimumSize = new(w, 0); } e.FocusMode = FocusModeEnum.All; return e;
    }
    /// <summary>A Michroma button that the keyboard can reach too (a page's main action: START, CONNECT).</summary>
    Button Act(Container p, string text, Action a, Ux.Kind k = Ux.Kind.Grad, bool on = true, bool big = true)
    { var b = Ux.Btn(p, text, k, a, on, big ? 13 : Ux.Sz.Button, big ? new(30, 14) : new(16, 10), big ? 0.16f : 0.14f); b.FocusMode = FocusModeEnum.All; return b; }
    /// <summary>A row of a list (scenarios, saves, servers) that lights amber when chosen. sub is a second, smaller line under the name.</summary>
    Button Pick(Container p, string text, bool chosen, Action a, string sub = "")
    {
        var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand, SizeFlagsHorizontal = SizeFlags.ExpandFill, ClipText = true, CustomMinimumSize = new(0, sub == "" ? 0 : 60) };
        b.AddThemeFontOverride("font", Ux.Reg); b.AddThemeFontSizeOverride("font_size", sub == "" ? Ux.Sz.Text : Ux.Sz.Row); float t = sub == "" ? 9 : 9, bot = sub == "" ? 9 : 31;
        CutBox Box(Color f, Color f2, Color e, bool g = false) => new() { Fill = f, Fill2 = f2, Grad = g, Across = g, Edge = e, ContentMarginLeft = 14, ContentMarginRight = 40, ContentMarginTop = t, ContentMarginBottom = bot };
        var on = Box(Ux.A(Ux.Amber, 0.12f), Ux.A(Ux.Amber, 0.03f), Ux.A(Ux.Amber, 0.5f), true); var off = Box(Colors.Transparent, Colors.Transparent, Colors.Transparent); var over = Box(Ux.A(Colors.White, 0.03f), Colors.Transparent, Ux.Soft);
        b.AddThemeStyleboxOverride("normal", chosen ? on : off); b.AddThemeStyleboxOverride("hover", chosen ? on : over); b.AddThemeStyleboxOverride("pressed", chosen ? on : over); b.AddThemeStyleboxOverride("hover_pressed", chosen ? on : over); b.AddThemeStyleboxOverride("focus", new CutBox { Edge = Ux.A(Ux.Light, 0.5f) });
        foreach (var s in new[] { "font_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, chosen ? Ux.Light : Ux.Body2); b.AddThemeColorOverride("font_hover_color", chosen ? Ux.Light : Ux.Strong);
        if (sub != "") { var l = Ux.Text(null, sub, Ux.Sz.Small, Ux.Muted); l.ClipText = true; b.AddChild(l); l.SetAnchorsAndOffsetsPreset(LayoutPreset.TopWide); l.OffsetLeft = 14; l.OffsetRight = -14; l.OffsetTop = 32; l.OffsetBottom = 52; }
        b.Pressed += () => { Ux.Clicked?.Invoke(); a(); }; p.AddChild(b); return b;
    }
    /// <summary>A green tick at the right end of a list row: a scenario the player has written a note for.</summary>
    static void Ticked(Button b) { var d = new Drawn { D = d => { float s = d.Size.X / 24; d.DrawPolyline(new Vector2[] { new(5 * s, 12 * s), new(10 * s, 17 * s), new(19 * s, 7 * s) }, Ux.Good, 3 * s, true); } }; b.AddChild(d); d.AnchorLeft = d.AnchorRight = 1; d.AnchorTop = d.AnchorBottom = 0.5f; d.OffsetLeft = -28; d.OffsetRight = -14; d.OffsetTop = -7; d.OffsetBottom = 7; }
}

public partial class Ui
{
    /// <summary>For the screenshot tour: opens a page of the menus by name (settings0 to settings3 for the categories).</summary>
    public void MenuGo(string page)
    {
        Action back = M.W == null ? MainMenu : Pause; if (page.StartsWith("settings")) { _setCat = page[^1] - '0'; Options(back); return; }
        switch (page) { case "new": NewGame(); break; case "load": LoadGame(); break; case "multi": Multi(); break; case "help": Help(back); break; case "host": HostPage(); break; case "players": Players(); break; case "playtest": Playtest(); break; }
    }
    /// <summary>For the screenshot tour: the scenario chosen on the Playtest page.</summary>
    public int PlaytestPick { set => _ptSel = value; }
}
