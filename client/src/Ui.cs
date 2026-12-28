using Godot; using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Client;

/// <summary>All windows. Each is a function that fills a container; it is run again whenever the data it shows changes.</summary>
public partial class Ui : Control
{
    public Main M = null!; public string Current = ""; public bool Open => Current != ""; public bool Is(string s) => Current == s; Theme _th = null!; PanelContainer _panel = null!; ScrollContainer _scroll = null!; VBoxContainer _body = null!; Label _title = null!; TextureRect _logo = null!; Control _foot = null!; Action? _fill; Func<string>? _sig; string _last = ""; double _t;
    static readonly Color Ink = new("d8d2c0"), Dim = new("8b8677"), Amber = new("f2a33a"), Red = new("ff5a3c"), Green = new("7fd09a"), Violet = new("a79bff"); World W => M.W!; Player P => M.P;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _th = MakeTheme(); Theme = _th; var mid = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore }; AddChild(mid); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _panel = new PanelContainer { Visible = false }; mid.AddChild(_panel); InitGrid(); InitFront(mid); InitMulti(); InitHub(); InitTerm(); InitLook();
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); _panel.AddChild(v); var hd = new HBoxContainer(); hd.AddThemeConstantOverride("separation", 16); v.AddChild(hd); _logo = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new(202, 48), TextureFilter = TextureFilterEnum.LinearWithMipmaps }; hd.AddChild(_logo); _title = new Label { SizeFlagsVertical = SizeFlags.ShrinkCenter }; _title.AddThemeFontOverride("font", Type.Bold); _title.AddThemeFontSizeOverride("font_size", 32); _title.AddThemeColorOverride("font_color", Amber); hd.AddChild(_title); _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; v.AddChild(_scroll); _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _body.AddThemeConstantOverride("separation", 4); _scroll.AddChild(_body); _foot = new HBoxContainer(); v.AddChild(_foot);
    }
    static Theme MakeTheme()
    {
        var t = new Theme { DefaultFont = Type.Text, DefaultFontSize = 19 }; StyleBoxFlat B(string bg, float a, string? border = null, int pad = 8) { var s = new StyleBoxFlat { BgColor = new Color(new Color(bg), a) }; s.SetContentMarginAll(pad); if (border != null) { s.BorderColor = new(border); s.SetBorderWidthAll(1); } return s; }
        t.SetStylebox("panel", "PanelContainer", B("0b0d0e", 0.95f, "4a3a20", 22)); t.SetStylebox("normal", "Button", B("1c1f20", 1, null, 7)); t.SetStylebox("hover", "Button", B("3a2c14", 1, "f2a33a", 7)); t.SetStylebox("pressed", "Button", B("f2a33a", 0.4f, "f2a33a", 7)); t.SetStylebox("disabled", "Button", B("121415", 1, null, 7)); t.SetStylebox("focus", "Button", B("000000", 0, "8a6428", 7)); t.SetColor("font_color", "Button", Ink); t.SetColor("font_hover_color", "Button", new("ffe0b0")); t.SetColor("font_disabled_color", "Button", new("55524a")); t.SetColor("font_color", "Label", Ink);
        foreach (var c in new[] { "LineEdit", "TextEdit", "CodeEdit" }) { t.SetStylebox("normal", c, B("050707", 1, "33301f", 8)); t.SetStylebox("focus", c, B("050707", 1, "8a6428", 8)); t.SetColor("font_color", c, new("a8e6c0")); t.SetFont("font", c, Type.Mono); t.SetFontSize("font_size", c, 15); } t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new("33301f"), Thickness = 1 }); StyleBoxFlat Tr(string c) { var s = new StyleBoxFlat { BgColor = new(c) }; s.ContentMarginTop = s.ContentMarginBottom = 2; return s; } t.SetStylebox("slider", "HSlider", Tr("3b3a33")); t.SetStylebox("grabber_area", "HSlider", Tr("a9a596")); t.SetStylebox("grabber_area_highlight", "HSlider", Tr("f2a33a")); foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(g, "HSlider", Art.Bake("grab", 8, 24, p => p.R(0, 0, 8, 24, Ink))); return t;
    }
    void Show(string id, string title, float w, float h, Action fill, Func<string>? sig = null, string? brand = null) { Held = null; _logo.Visible = brand != null; if (brand != null) _logo.Texture = Art.Logo(brand); Current = id; Place(); _fill = fill; _sig = sig; _title.Text = title; _title.Visible = title != ""; _panel.CustomMinimumSize = new(w, h); _esc = null; _panel.Visible = true; _panel.ResetSize(); HubFit(); MenuFit(); _scroll.ScrollVertical = 0; M.Capture(false); Refill(); if (Front || Pad.On) CallDeferred(nameof(FirstFocus), ""); }
    void Refill() { var keep = Front && GetViewport().GuiGetFocusOwner() is Button fb && _panel.IsAncestorOf(fb) ? fb.Text : ""; if (keep != "") CallDeferred(nameof(FirstFocus), keep); if (GetViewport().GuiGetFocusOwner() is SlotView fv && _panel.IsAncestorOf(fv)) CallDeferred(nameof(Refocus), fv.Store); var over = Views.Where(v => v.Hover >= 0).Select(v => (v.Store, v.Hover)).ToList(); _live.Clear(); int s = _scroll.ScrollVertical; foreach (var c in _body.GetChildren()) { _body.RemoveChild(c); c.QueueFree(); } foreach (var c in _foot.GetChildren()) { _foot.RemoveChild(c); c.QueueFree(); } _last = _sig?.Invoke() ?? ""; _keys.Clear(); long rt = MapCost.Start(); _fill?.Invoke(); MapCost.Part("side list", rt); HubAfter(); TermAfter(); LookAfter(); MenuAfter(); foreach (var v in Views) foreach (var (st, i) in over) if (v.Store == st) v.Hover = i; CallDeferred(nameof(Rescroll), s); }
    void Rescroll(int s) => _scroll.ScrollVertical = s;
    public void Close() { _say.Visible = false; if (Current == "death" && M.W != null && P.Dead || Current == "main") return; if (M.W != null && P.AtSensors && Current is "sensors" or "trades") { M.Send(new CSensor("leave")); P.AtSensors = false; }   /* closing the station's screen is getting up from it */ Current = ""; Held = null; _panel.Visible = false; _hub.Visible = false; _term.Visible = false; _look.Visible = _rig.On = false; _front.Visible = Front; M.Hud.Visible = true; M.Paused = false; if (M.Playing) M.Capture(true); }
    public override void _Process(double d) { long t0 = MapCost.Start(); if (M.W != null && M.Playing) Places.Step(M.W, M.P, Current is "stars" or "nav" ? 3 : 0.7); Process(d); if (Current is "stars" or "nav") MapCost.Add(t0); }
    void Process(double d) { PlanTick(); HubProcess(); TermProcess(); d = M.Real; FrontProcess((float)d); LookTick((float)d); MultiProcess((float)d); CheckHeld(); if (Pad.On && Open && _panel.Visible && GetViewport().GuiGetFocusOwner() == null) Focusable(_panel).FirstOrDefault(c => c is Button { Disabled: false })?.GrabFocus(); /* a controller needs somewhere to start */ foreach (var q in _live) if (IsInstanceValid(q)) q.QueueRedraw(); if (!Open || _sig == null || M.W == null) return; if ((_t += d) < 0.15) return; _t = 0; long st = MapCost.Start(); bool changed = _sig() != _last; MapCost.Part("side list check", st); if (changed) Refill(); }

    // ---- small parts ----
    Label L(Container p, string s, Color? c = null, int size = 15, bool grow = false, float w = 0) { var l = new Label { Text = Binds.Fill(s) }; if (c != null) l.AddThemeColorOverride("font_color", c.Value); l.AddThemeFontSizeOverride("font_size", (int)(size * (Front ? 1.18f : 1.22f))); if (grow) l.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (w > 0) l.CustomMinimumSize = new(w, 0); p.AddChild(l); return l; }
    Label Para(Container p, string s, Color? c = null, int size = 14) { var l = L(p, s, c ?? Dim, size); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = SizeFlags.ExpandFill; return l; }
    /// <summary>One choice out of a row; the chosen one is lit.</summary>
    void Choice(Container p, string s, bool chosen, Action a) { var b = B(p, s, a); if (chosen) foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(c, Amber); }
    Button B(Container p, string s, Action a, bool on = true, float w = 0) { var b = new Button { Text = s, Disabled = !on, CustomMinimumSize = new(Front ? 0 : w, 0), FocusMode = Front || Pad.On ? FocusModeEnum.All : FocusModeEnum.None }; if (Front) b.MouseEntered += () => b.GrabFocus(); b.Pressed += () => { M.Snd.Play("click", 0.5f, 1, true); a(); }; p.AddChild(b); return b; }
    HBoxContainer Row(Container? p = null) { var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", Front ? 24 : 10); (p ?? _body).AddChild(h); return h; } void Sep() => _body.AddChild(new HSeparator()); void Head(string s, Container? p = null) { var l = L(p ?? _body, s, Amber, 16); l.CustomMinimumSize = new(0, 30); l.VerticalAlignment = VerticalAlignment.Bottom; }
    void Tick(Container p, string t, bool v, Action<bool> a) { Button b = null!; b = B(p, t, () => { v = !v; b.Icon = Box_(v); a(v); }); b.Icon = Box_(v); b.Alignment = HorizontalAlignment.Left; }
    static Texture2D Box_(bool on) => Art.Bake("tick" + on, 22, 22, p => { p.Box(2, 2, 18, 18, Amber, 2); if (on) p.R(6, 6, 10, 10, Amber); });
    static string Cr(double v) => $"{v:#,0} cr"; static string Name(string id) => Items.Get(id).Name; string Bag() => string.Join(",", P.Bag.Select(x => x.Key + x.Value)) + P.Credits; string Hold() => W.ShipAt(P) is { } s ? string.Join(",", s.Cargo.Select(x => x.Key + x.Value)) : "-"; void Done() { if (!InHub) B((Container)_foot, "Close", Close, true, 110); }

    // ---- menus ----
    /// <summary>While a binding is being chosen, the next key, mouse button or controller button is it.</summary>
    public override void _Input(InputEvent e)
    {
        if (_cap is not { } c || Current != "binds") return;
        if (c.slot == 2)
        {
            if (e is InputEventKey { Pressed: true, Keycode: Key.Escape } || e is InputEventJoypadButton { Pressed: true, ButtonIndex: JoyButton.Start }) { GetViewport().SetInputAsHandled(); _cap = null; Pad.Quiet = false; Refill(); return; }
            if (e is not InputEventJoypadButton { Pressed: true } jb) { if (e is InputEventJoypadButton or InputEventKey) GetViewport().SetInputAsHandled(); return; }
            GetViewport().SetInputAsHandled(); var j = Binds.Get(c.id); bool layer = j.Ctx != Binds.Ctx.Foot && c.id != "look" && jb.ButtonIndex != Binds.LayerButton && Input.IsJoyButtonPressed(Pad.Dev, Binds.LayerButton);
            if (jb.ButtonIndex == Binds.LayerButton && j.Ctx != Binds.Ctx.Foot && c.id != "look" && Binds.Get(c.id).Ctx == Binds.Ctx.Seat) return;   // the second-layer button on its own: wait for the one it goes with
            Bound((layer ? "Y+" : "") + jb.ButtonIndex); return;
        }
        if (e is InputEventJoypadButton) { GetViewport().SetInputAsHandled(); return; }
        if (e is InputEventKey { Pressed: true, Echo: false } k)
        {
            GetViewport().SetInputAsHandled(); var key = k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode; if (key == Key.KpEnter) key = Key.Enter;
            if (key == Key.Escape) { _cap = null; Refill(); return; } if (key is Key.Backspace or Key.Delete) { Bound(""); return; }
            if (Binds.Kept.Contains(key)) { _cap = null; _said = $"{Binds.Say(key.ToString())} is kept by the game."; Refill(); return; }
            Bound(key.ToString()); return;
        }
        if (e is InputEventMouseButton { Pressed: true } m && m.ButtonIndex is not (MouseButton.WheelUp or MouseButton.WheelDown or MouseButton.WheelLeft or MouseButton.WheelRight)) { GetViewport().SetInputAsHandled(); Bound("Mouse:" + m.ButtonIndex); }
    }
    public void Note(string t) => Show("note", "", 620, 360, () => { Para(_body, t, Ink, 16); Done(); });

    // ---- machines ----
    /* Machine(slot) and the engineer's console are in UiEngine.cs */

    // ---- station services ----
    public void Service(string id, int v)
    {
        if (id == "hold") { HoldUi(); return; } if (id == "sensors") { Sensors(); return; } if (id == "wardrobe") { Locker(); return; } if (id == "suitrack") { SuitRack(); return; } if (id == "loot") { Loot(v); return; } if (id == "machine") { Machine(v); return; } if (id == "engineer") { Engineer(); return; } if (id == "base") { BaseLeave(v); return; } if (W.Refused(P) && id is "shipyard") { Show("refused", "Service refused", 560, 200, () => { Para(_body, $"{P.Loan.Lender} has flagged your account. Pay the arrears of {Cr(P.Loan.Arrears)} at the credit office.", Ink); Done(); }); return; }
        switch (id) { case "market": Market(false); break; case "board": Board(); break; case "finance": Finance(); break; case "shipyard": Yard(); break; case "berths": Berths(); break; case "outfitter": Outfitter(); break; case "clinic": Show("clinic", "Clinic", 560, 260, () => { int c = (int)(600 - P.Head - P.Torso - P.ArmL - P.ArmR - P.LegL - P.LegR) / 4; Para(_body, c <= 0 ? "You are in one piece. We are as surprised as you are." : $"Full treatment: {Cr(Math.Min(c, P.Credits))}.", Ink); B(_body, "Treat everything", () => M.Send(new CTrade("heal")), c > 0); Done(); }, Bag, "Saint Clair Biomedical"); break; }
    }
    string Sid => W.StationOf(P) ?? P.Loan.Station;

    /* the workbench is in TermBench.cs */
}
