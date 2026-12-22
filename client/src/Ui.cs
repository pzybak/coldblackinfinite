using Godot; using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Client;

/// <summary>All windows. Each is a function that fills a container; it is run again whenever the data it shows changes.</summary>
public partial class Ui : Control
{
    public Main M = null!; public string Current = ""; public bool Open => Current != ""; public bool Is(string s) => Current == s; Theme _th = null!; PanelContainer _panel = null!; ScrollContainer _scroll = null!; VBoxContainer _body = null!; Label _title = null!; TextureRect _logo = null!; Control _foot = null!; Action? _fill; Func<string>? _sig; string _last = ""; double _t;
    static readonly Color Ink = new("d8d2c0"), Dim = new("8b8677"), Amber = new("f2a33a"), Red = new("ff5a3c"), Green = new("7fd09a"); World W => M.W!; Player P => M.P;

    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; _th = MakeTheme(); Theme = _th; var mid = new CenterContainer { MouseFilter = MouseFilterEnum.Ignore }; AddChild(mid); mid.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _panel = new PanelContainer { Visible = false }; mid.AddChild(_panel); InitGrid(); InitFront(mid); InitMulti();
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 10); _panel.AddChild(v); var hd = new HBoxContainer(); hd.AddThemeConstantOverride("separation", 16); v.AddChild(hd); _logo = new TextureRect { ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new(202, 48), TextureFilter = TextureFilterEnum.LinearWithMipmaps }; hd.AddChild(_logo); _title = new Label { SizeFlagsVertical = SizeFlags.ShrinkCenter }; _title.AddThemeFontOverride("font", Type.Bold); _title.AddThemeFontSizeOverride("font_size", 32); _title.AddThemeColorOverride("font_color", Amber); hd.AddChild(_title); _scroll = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; v.AddChild(_scroll); _body = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; _body.AddThemeConstantOverride("separation", 4); _scroll.AddChild(_body); _foot = new HBoxContainer(); v.AddChild(_foot);
    }
    static Theme MakeTheme()
    {
        var t = new Theme { DefaultFont = Type.Text, DefaultFontSize = 19 }; StyleBoxFlat B(string bg, float a, string? border = null, int pad = 8) { var s = new StyleBoxFlat { BgColor = new Color(new Color(bg), a) }; s.SetContentMarginAll(pad); if (border != null) { s.BorderColor = new(border); s.SetBorderWidthAll(1); } return s; }
        t.SetStylebox("panel", "PanelContainer", B("0b0d0e", 0.95f, "4a3a20", 22)); t.SetStylebox("normal", "Button", B("1c1f20", 1, null, 7)); t.SetStylebox("hover", "Button", B("3a2c14", 1, "f2a33a", 7)); t.SetStylebox("pressed", "Button", B("f2a33a", 0.4f, "f2a33a", 7)); t.SetStylebox("disabled", "Button", B("121415", 1, null, 7)); t.SetStylebox("focus", "Button", B("000000", 0, "8a6428", 7)); t.SetColor("font_color", "Button", Ink); t.SetColor("font_hover_color", "Button", new("ffe0b0")); t.SetColor("font_disabled_color", "Button", new("55524a")); t.SetColor("font_color", "Label", Ink);
        foreach (var c in new[] { "LineEdit", "TextEdit", "CodeEdit" }) { t.SetStylebox("normal", c, B("050707", 1, "33301f", 8)); t.SetStylebox("focus", c, B("050707", 1, "8a6428", 8)); t.SetColor("font_color", c, new("a8e6c0")); t.SetFont("font", c, Type.Mono); t.SetFontSize("font_size", c, 15); } t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = new("33301f"), Thickness = 1 }); StyleBoxFlat Tr(string c) { var s = new StyleBoxFlat { BgColor = new(c) }; s.ContentMarginTop = s.ContentMarginBottom = 2; return s; } t.SetStylebox("slider", "HSlider", Tr("3b3a33")); t.SetStylebox("grabber_area", "HSlider", Tr("a9a596")); t.SetStylebox("grabber_area_highlight", "HSlider", Tr("f2a33a")); foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(g, "HSlider", Art.Bake("grab", 8, 24, p => p.R(0, 0, 8, 24, Ink))); return t;
    }
    void Show(string id, string title, float w, float h, Action fill, Func<string>? sig = null, string? brand = null) { Held = null; _logo.Visible = brand != null; if (brand != null) _logo.Texture = Art.Logo(brand); Current = id; Place(); _fill = fill; _sig = sig; _title.Text = title; _title.Visible = title != ""; _panel.CustomMinimumSize = new(w, h); _panel.Visible = true; _panel.ResetSize(); _scroll.ScrollVertical = 0; M.Capture(false); Refill(); if (Front || Pad.On) CallDeferred(nameof(FirstFocus), ""); }
    void Refill() { var keep = Front && GetViewport().GuiGetFocusOwner() is Button fb && _panel.IsAncestorOf(fb) ? fb.Text : ""; if (keep != "") CallDeferred(nameof(FirstFocus), keep); var over = Views.Where(v => v.Hover >= 0).Select(v => (v.Store, v.Hover)).ToList(); _live.Clear(); int s = _scroll.ScrollVertical; foreach (var c in _body.GetChildren()) { _body.RemoveChild(c); c.QueueFree(); } foreach (var c in _foot.GetChildren()) { _foot.RemoveChild(c); c.QueueFree(); } _last = _sig?.Invoke() ?? ""; _fill?.Invoke(); foreach (var v in Views) foreach (var (st, i) in over) if (v.Store == st) v.Hover = i; CallDeferred(nameof(Rescroll), s); }
    void Rescroll(int s) => _scroll.ScrollVertical = s;
    public void Close() { _say.Visible = false; if (Current == "death" && M.W != null && P.Dead || Current == "main") return; Current = ""; Held = null; _panel.Visible = false; _front.Visible = Front; M.Hud.Visible = true; M.Paused = false; if (M.Playing) M.Capture(true); }
    public override void _Process(double d) { d = M.Real; FrontProcess((float)d); MultiProcess((float)d); CheckHeld(); if (Pad.On && Open && _panel.Visible && GetViewport().GuiGetFocusOwner() == null) Focusable(_panel).FirstOrDefault(c => c is Button { Disabled: false })?.GrabFocus(); /* a controller needs somewhere to start */ foreach (var q in _live) if (IsInstanceValid(q)) q.QueueRedraw(); if (!Open || _sig == null || M.W == null) return; if ((_t += d) < 0.15) return; _t = 0; if (_sig() != _last) Refill(); }

    // ---- small parts ----
    Label L(Container p, string s, Color? c = null, int size = 15, bool grow = false, float w = 0) { var l = new Label { Text = Binds.Fill(s) }; if (c != null) l.AddThemeColorOverride("font_color", c.Value); l.AddThemeFontSizeOverride("font_size", (int)(size * (Front ? 1.18f : 1.22f))); if (grow) l.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (w > 0) l.CustomMinimumSize = new(w, 0); p.AddChild(l); return l; }
    Label Para(Container p, string s, Color? c = null, int size = 14) { var l = L(p, s, c ?? Dim, size); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = SizeFlags.ExpandFill; return l; }
    /// <summary>One choice out of a row; the chosen one is lit.</summary>
    void Choice(Container p, string s, bool chosen, Action a) { var b = B(p, s, a); if (chosen) foreach (var c in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(c, Amber); }
    Button B(Container p, string s, Action a, bool on = true, float w = 0) { var b = new Button { Text = s, Disabled = !on, CustomMinimumSize = new(Front ? 0 : w, 0), FocusMode = Front || Pad.On ? FocusModeEnum.All : FocusModeEnum.None }; if (Front) b.MouseEntered += () => b.GrabFocus(); b.Pressed += () => { M.Snd.Play("click", 0.5f, 1, true); a(); }; p.AddChild(b); return b; }
    HBoxContainer Row(Container? p = null) { var h = new HBoxContainer(); h.AddThemeConstantOverride("separation", Front ? 24 : 10); (p ?? _body).AddChild(h); return h; } void Sep() => _body.AddChild(new HSeparator()); void Head(string s, Container? p = null) { var l = L(p ?? _body, s, Amber, 16); l.CustomMinimumSize = new(0, 30); l.VerticalAlignment = VerticalAlignment.Bottom; }
    void Tick(Container p, string t, bool v, Action<bool> a) { Button b = null!; b = B(p, t, () => { v = !v; b.Icon = Box_(v); a(v); }); b.Icon = Box_(v); b.Alignment = HorizontalAlignment.Left; }
    static Texture2D Box_(bool on) => Art.Bake("tick" + on, 22, 22, p => { p.Box(2, 2, 18, 18, Amber, 2); if (on) p.R(6, 6, 10, 10, Amber); });
    static string Cr(double v) => $"{v:#,0} cr"; static string Name(string id) => Items.Get(id).Name; string Bag() => string.Join(",", P.Bag.Select(x => x.Key + x.Value)) + P.Credits; string Hold() => W.ShipAt(P) is { } s ? string.Join(",", s.Cargo.Select(x => x.Key + x.Value)) : "-"; void Done() => B((Container)_foot, "Close", Close, true, 110);

    // ---- menus ----
    public void Pause() { M.Paused = true; Show("pause", M.Shared ? "Menu" : "Paused", 560, 0, () => { _body.AddChild(new Control { CustomMinimumSize = new(0, 18) }); Big("Resume", Close); if (Pad.On && M.W != null && !P.Dead) { Big("Map", Nav); Big("Contracts", Contracts); } if (MayTest) Big("Playtest", Playtest); if (M.Remote || M.Hosting) Big("Players", Players); if (!M.Remote) Big(M.Hosting ? "Hosting" : "Open to other players", HostPage); Big("Settings", () => Options(Pause)); Big("Controls", () => Help(Pause)); if (M.Remote) Big("Disconnect", () => { Current = ""; M.Paused = false; M.Leave(); }); else { Big("Save and exit to menu", () => { Current = ""; M.Paused = false; M.Leave(); }); Big("Save and quit", () => { M.StopHosting(); M.SaveNow(); GetTree().Quit(); }); } }); }
    public void Confirm(string t, string text, Action yes, Action? no = null) => Show("confirm", t, 520, 190, () => { Para(_body, text, Ink); B((Container)_foot, "Yes", () => { Current = ""; _panel.Visible = false; yes(); if (!Open && M.Playing) M.Capture(true); }, true, 110); B((Container)_foot, "No", () => { if (no != null) no(); else Close(); }, true, 110); });
    void Options(Action back) => Show("options", "Settings", Front ? 720 : 600, 560, () =>
    {
        var s = M.Set; void Sl(string n, float lo, float hi, float v, Action<float> a) { var r = Row(); L(r, n, null, 15, false, 200); var val = new Label { Text = $"{v:0.##}", CustomMinimumSize = new(50, 0) }; var sl = new HSlider { MinValue = lo, MaxValue = hi, Step = (hi - lo) / 40, Value = v, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = Front ? FocusModeEnum.All : FocusModeEnum.None }; sl.ValueChanged += x => { a((float)x); val.Text = $"{x:0.##}"; s.Apply(M); }; r.AddChild(sl); r.AddChild(val); } void Ck(string n, bool v, Action<bool> a) => Tick(_body, n, v, x => { a(x); s.Apply(M); });
        Sl("Mouse sensitivity", 0.2f, 3, s.Sens, v => s.Sens = v); Sl("Stick look speed", 0.3f, 2.5f, s.PadSens, v => s.PadSens = v); Sl("Controller rumble", 0, 1, s.Rumble, v => s.Rumble = v); Sl("Master volume", 0, 1, s.Vol, v => s.Vol = v); Sl("Ambient volume", 0, 1, s.Ambience, v => s.Ambience = v); Sl("Field of view", 60, 100, s.Fov, v => s.Fov = v); Ck("Invert vertical look", s.InvertY, v => s.InvertY = v); Ck("Mouse X rolls ship (off: yaws)", s.MouseRoll, v => s.MouseRoll = v); Ck("Head bob", s.Bob, v => s.Bob = v); Ck("Volumetric fog", s.Fog, v => s.Fog = v); Ck("Fullscreen (F11)", s.Full, v => s.Full = v); var g = Row(); L(g, "Graphics", null, 15, false, 200); foreach (var (n, d) in new[] { ("Low", 0), ("Medium", 1), ("High", 2) }) Choice(g, n, s.Detail == d, () => { s.Detail = d; s.Apply(M); Refill(); }); Sl("3D resolution", 0.5f, 1, s.Scale, v => s.Scale = v); var t = Row(); L(t, "Cabin lighting", null, 15, false, 200); for (int i = 0; i < Settings.Tints.Length; i++) { int k = i; Choice(t, Settings.Tints[i].name, s.Tint == i, () => { s.Tint = k; s.Apply(M); Refill(); }); }
        B((Container)_foot, "Change controls", () => Rebind(() => Options(back)), true, 200); B((Container)_foot, "Back", back, true, 110);
    });
    public void Help() => Help(Close);
    void Help(Action back) => Show("help", "Controls", Front ? 1020 : 860, 620, () =>
    {
        foreach (var (h, rows) in Keys()) Table(h, rows);
        if (Pad.On) Para(_body, "The pack and the ship computer still need the mouse and keyboard.", Dim);
        Table("Pack and hold", new() { ("click", "pick up, then put down"), ("right-click", "take half, then place one"), ("SHIFT-click", "send a stack across"), ("1 to 9", "move to a quick slot"), ("E", "use"), ("Q", "drop"), ("T", "track its price") });
        Table("Rover", new() { ("drag out of the hold", "drive it down beside a landed ship"), (Binds.Label("use"), "get in; get out"), ($"{Binds.Label("forward")} {Binds.Label("back")}", "drive; reverse"), ($"{Binds.Label("left")} {Binds.Label("right")}", "steer"), (Binds.Label("jump"), "brake"), (Binds.Label("alt"), "beside a landed ship: load it into her hold") });
        Table("With others", new() { (Binds.Label("chat"), "chat"), (Binds.Label("players"), "who is here; lend your ship"), ("ESC, Open", "let others into your game") });
        Para(_body, "The game does not pause while others are in it. You can walk into a ship that is docked with its doors open, but only its owner and their crew can use what is aboard.", Dim);
        Head("Ship computer"); Para(_body, "Type at the prompt; help lists the commands. F2 opens the workbench, where you write assembly or LC for this computer and the door PLC.", Ink);
        Head("Ship maintenance"); Para(_body, "Every failure has a cause, and the ship log records it.\nBreakers trip when a circuit carries more than its rating. Move a load by pulling its plug and putting it in another socket.\nA room with its valve shut gets no air. A room with a leak needs a hull patch first.\nAirlock: shut both doors and use the panel to pump air out or in. From outside, use the outer door to cycle it.\nStand by the charging port in the airlock to refill the suit.\nThe airlock locker holds one emergency hull patch, replaced whenever you dock.", Ink);
        Head("Playtest notes"); Para(_body, $"{Binds.Label("note")} takes a picture and lets you write down what is wrong. They are kept in the playtest folder beside your saves.", Ink);
        if (M.W is { Debug: true }) { Head("Debug mode"); Para(_body, "` or F1 opens the console. Type help there for the commands.", Ink); }
        B((Container)_foot, "Change controls", () => Rebind(() => Help(back)), true, 200); B((Container)_foot, "Back", back, true, 110);
    });
    /// <summary>Keys on the left, what they do on the right, two pairs to a row so a group reads at a glance.</summary>
    void Table(string head, List<(string key, string what)> rows)
    {
        Head(head); var g = new GridContainer { Columns = 4 }; g.AddThemeConstantOverride("h_separation", 14); g.AddThemeConstantOverride("v_separation", 3); _body.AddChild(g);
        float kw = Front ? 150 : 120, tw = Front ? 300 : 250;
        foreach (var (k, t) in rows) { var a = L(g, k, Amber, 15, false, kw); a.HorizontalAlignment = HorizontalAlignment.Right; L(g, t, Ink, 15, false, tw); }
    }
    /// <summary>The controls as they are bound now, for the keyboard or for the controller in hand.</summary>
    static IEnumerable<(string, List<(string, string)>)> Keys()
    {
        List<(string, string)> List(string g) => Binds.All.Where(j => j.Group == g && !j.Id.StartsWith("slot")).Select(j => (j, l: Binds.Label(j.Id))).Where(x => x.l != "(unbound)" && (!Pad.On || x.j.Id is "fire" or "alt" || Binds.PadOf(x.j.Id) != "")).Select(x => (x.l, x.j.Name.ToLowerInvariant())).ToList();
        if (Pad.On) yield return ("Controller", new() { ("left stick", "walk; seated, strafe and lift"), ("right stick", "look; seated, steer"), ($"{Pad.Name(JoyButton.LeftShoulder)} {Pad.Name(JoyButton.RightShoulder)}", "roll in the seat"), ($"{Pad.Trig(true)} {Pad.Trig(false)}", "throttle in the seat"), (Pad.Name(JoyButton.Start), "menu, map, contracts"), ($"hold {Pad.Name(Binds.LayerButton)}", $"for jobs marked {Pad.Name(Binds.LayerButton)} +"), ("D-pad", "move in menus"), (Pad.Name(JoyButton.A), "choose"), (Pad.Name(JoyButton.B), "back") });
        else yield return ("Mouse", new() { ("mouse", "look; in the seat, steer"), ("wheel, 1 to 9", "choose what is in your hand") });
        foreach (var g in new[] { "On foot", "Pilot seat", "Everywhere" }) yield return (g, List(g));
    }
    // ---- changing the controls
    (string id, int slot)? _cap; string _said = "";
    /// <summary>Every job, with its two keyboard or mouse bindings and its controller button. Choose one, then press what should do it.</summary>
    void Rebind(Action back) => Show("binds", "Change controls", Front ? 1020 : 900, 640, () =>
    {
        Para(_body, _cap is { } c ? (c.slot == 2 ? $"Press a controller button for \u201c{Binds.Get(c.id).Name}\u201d. In the pilot seat, hold {Pad.Name(Binds.LayerButton)} with it for a second job. {Pad.Name(JoyButton.Start)} or ESC cancels." : $"Press a key or mouse button for \u201c{Binds.Get(c.id).Name}\u201d. ESC cancels, BACKSPACE clears.") : _said != "" ? _said : "Choose a binding, then press what should do it. Keys used in two places are swapped. The sticks and triggers stay where they are; ESC, F1 and F2 are kept by the game.", _cap != null || _said != "" ? Amber : Dim, 15);
        foreach (var g in Binds.All.GroupBy(j => j.Group))
        {
            Head(g.Key); var hr = Row(); L(hr, "", Dim, 13, true); foreach (var (t, w) in new[] { ("key", 150), ("second key", 150), ("controller", 170) }) { var hl = L(hr, t, Dim, 13); hl.CustomMinimumSize = new(w, 0); hl.HorizontalAlignment = HorizontalAlignment.Center; }
            foreach (var j in g)
            {
                var r = Row(); L(r, j.Name, Ink, 15, true); var keys = Binds.KeysOf(j.Id);
                for (int i = 0; i < 3; i++) { int slot = i; if (slot == 2 && Binds.Fixed(j.Id) is { } fx) { var tl = L(r, fx, Dim, 15); tl.CustomMinimumSize = new(170, 0); tl.HorizontalAlignment = HorizontalAlignment.Center; continue; } var now = slot == 2 ? Binds.SayPad(Binds.PadOf(j.Id)) : slot < keys.Length ? Binds.Say(keys[slot]) : ""; bool on = _cap is { } k && k.id == j.Id && k.slot == slot; var b = B(r, on ? "press\u2026" : now == "" ? "\u2014" : now, () => { _cap = (j.Id, slot); _said = ""; Pad.Quiet = slot == 2; Refill(); }, true, slot == 2 ? 170 : 150); b.CustomMinimumSize = new(slot == 2 ? 170 : 150, 0); b.FocusMode = FocusModeEnum.All; b.ClipText = true; }
            }
        }
        B((Container)_foot, "Reset all to default", () => M.Ui.Confirm("Reset the controls?", "Every key and button goes back to how the game came.", () => { Binds.Reset(); M.Set.Apply(M); _said = "Back to the defaults."; Rebind(back); }, () => Rebind(back)), true, 220); B((Container)_foot, "Back", () => { _cap = null; _said = ""; Pad.Quiet = false; back(); }, true, 110);
    });
    void Bound(string to) { if (_cap is not { } c) return; _cap = null; Pad.Quiet = false; var swapped = Binds.Bind(c.id, c.slot, to); var n = Binds.Get(c.id).Name; _said = to == "" ? $"\u201c{n}\u201d cleared." : $"\u201c{n}\u201d is now {(c.slot == 2 ? Binds.SayPad(to) : Binds.Say(to))}." + (swapped == "" ? "" : " " + swapped); M.Set.Apply(M); Refill(); }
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
    public void Death() => Show("death", "You died", 760, 0, () => { Para(_body, $"You {P.Cause}.".Replace("You killed", "You were killed").Replace("You your ship", "You were aboard when your ship"), Ink, 16); if (W.Permadeath) { Para(_body, M.Remote ? "Permadeath is on here. Join again to start over as somebody new." : W.Players.Count > 1 ? "Permadeath is on. Load this game again to start over as somebody new." : "Permadeath is on. This save will be deleted."); B((Container)_foot, "Main menu", () => { Current = ""; M.Leave(); }); } else { Para(_body, "You will respawn at a clinic. Items you were carrying stay where you died for 24 hours."); B((Container)_foot, "Respawn", () => { M.Send(new CRespawn()); Current = ""; Close(); }, true, 220); } });
    public void Note(string t) => Show("note", "", 620, 360, () => { Para(_body, t, Ink, 16); Done(); });

    // ---- machines ----
    void Machine(int slot) => Show("machine", "", 760, 560, () =>
    {
        var s = W.RoomOf(P).ship; if (s == null || s.Slots[slot].Module == "") return; var sl = s.Slots[slot]; L(_body, Items.Modules.First(m => m.Id == sl.Module).Name, Amber, 20); Para(_body, "Takes materials from the hold and puts the results back there."); if (sl.Recipe != "") { var rc = Items.Recipes.First(r => r.Id == sl.Recipe); L(_body, $"Making {Name(rc.Out)}: {sl.Progress / rc.Seconds * 100:0}%, {sl.Repeat} batch(es) left{(s.D("slot" + slot).Powered ? "" : "   NO POWER")}", s.D("slot" + slot).Powered ? Green : Red); } Sep();
        foreach (var rc in Items.Recipes.Where(r => r.Machine == sl.Module)) { bool known = rc.Known || P.Learned.Contains(rc.Id); int can = rc.In.Min(i => s.Cargo.GetValueOrDefault(i.id) / i.n); Recipe_(_body, rc, id => s.Cargo.GetValueOrDefault(id), r => { B(r, "Make 1", () => M.Send(new CItem("machine", $"{slot}:{rc.Id}")), known && can > 0 && sl.Recipe == ""); B(r, $"All ({can})", () => M.Send(new CItem("machine", $"{slot}:{rc.Id}", can)), known && can > 1 && sl.Recipe == ""); }, known); } Done();
    }, () => { var s = W.RoomOf(P).ship; return s == null ? "" : s.Slots[slot].Recipe + (int)(s.Slots[slot].Progress * 2) + s.D("slot" + slot).Powered + string.Join(",", s.Cargo.Values); });

    // ---- station services ----
    public void Service(string id, int v)
    {
        if (id == "hold") { HoldUi(); return; } if (id == "loot") { Loot(v); return; } if (id == "machine") { Machine(v); return; } if (W.Refused(P) && id is "market" or "shipyard" && W.Refused(P)) { Show("refused", "Service refused", 560, 200, () => { Para(_body, $"{P.Loan.Lender} has flagged your account. Pay the arrears of {Cr(P.Loan.Arrears)} at the credit office.", Ink); Done(); }); return; }
        switch (id) { case "market": Market(false); break; case "board": Board(); break; case "finance": Finance(); break; case "shipyard": Yard(); break; case "berths": Berths(); break; case "clinic": Show("clinic", "Clinic", 560, 260, () => { int c = (int)(600 - P.Head - P.Torso - P.ArmL - P.ArmR - P.LegL - P.LegR) / 4; Para(_body, c <= 0 ? "You are in one piece. We are as surprised as you are." : $"Full treatment: {Cr(Math.Min(c, P.Credits))}.", Ink); B(_body, "Treat everything", () => M.Send(new CTrade("heal")), c > 0); Done(); }, Bag, "Saint Clair Biomedical"); break; }
    }
    string Sid => W.StationOf(P) ?? P.Loan.Station;
    void Market(bool pocket) => Show("market", $"Market, {W.Site(Sid)!.Name}", 1240, 780, () =>
    {
        var st = W.Econ.St(Sid); var ship = W.ShipAt(P); var top = Row(); L(top, Cr(P.Credits), Amber, 22, true); B(top, "Trade with the hold", () => Market(false), pocket); B(top, "Trade with your pack", () => Market(true), !pocket);
        Draw_(_body, 400, 24, x => { if (M.W == null) return; var sh = W.ShipAt(P); if (!pocket && sh == null) { x.T(Type.Text, "No ship docked", 0, 18, 19, Red); return; } double u = pocket ? P.Bulk() : sh!.CargoBulk(), mx = pocket ? Player.BagMax : sh!.HoldMax; x.T(Type.Text, pocket ? "Pack" : "Hold", 0, 18, 19, Dim); x.R(50, 8, 700, 8, new("1c2022")); x.R(50, 8, 700 * (float)Math.Min(1, u / mx), 8, u > mx * 0.95 ? Red : Amber); x.T(Type.Text, $"{u:0.#} / {mx:0}", 765, 18, 19, Dim); });
        var h = Row(); L(h, "", null, 13, false, 44); L(h, "Goods", Dim, 13, true); foreach (var (t, w) in new[] { ("have", 50), ("buy", 70), ("sell", 70), ("stock", 90) }) Num(h, t, w, Dim, 13); L(h, "best price elsewhere", Dim, 13, false, 250); L(h, "", null, 13, false, 296);
        foreach (var g in st.Target.Keys.OrderBy(g => Items.Get(g).Use != "" || !Items.Get(g).Freight != pocket).ThenBy(Name))
        {
            int have = pocket ? P.Bag.GetValueOrDefault(g) : ship?.Cargo.GetValueOrDefault(g) ?? 0, ask = st.Ask(g), bid = st.Bid(g), stock = (int)st.Stock[g]; var r = Row(); Icon(r, g, 1, 44); int spare = W.Spare(P, ship, g, !pocket); L(r, Name(g) + (have > spare ? $"  ({have - spare} sealed)" : ""), have > 0 ? Amber : null, 16, true).SizeFlagsVertical = SizeFlags.ShrinkCenter; var rel = st.Mid(g) / Items.Get(g).Price; Num(r, have > 0 ? have.ToString() : "", 50, Amber); Num(r, ask.ToString(), 70, rel < 0.8 ? Green : Ink); Num(r, bid.ToString(), 70, rel > 1.25 ? Green : Ink);
            Draw_(r, 90, 30, x => { float f = (float)Math.Min(1, st.Ratio(g) / 2); x.R(24, 22, 66, 4, new("1c2022")); x.R(24, 22, 66 * f, 4, f < 0.25f ? Red : new Color("7d8a8f")); x.T(Type.Text, stock.ToString(), 90, 16, 18, Dim, 1); }, false).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var els = W.Prices.Where(p => p.Key != Sid && p.Value.Bid(g) > 0).OrderByDescending(p => p.Value.Bid(g)).Select(p => (n: W.Site(p.Key)!.Name, b: p.Value.Bid(g))).FirstOrDefault(); int gain = els.b - ask; L(r, els.n == null ? "" : $"{els.b}  {els.n}" + (gain > 0 && stock > 0 ? $"  +{gain}" : ""), gain > 0 && stock > 0 ? Green : Dim, 14, false, 250);
            bool can = (pocket || ship != null) && !st.Wants(g, W.Players.SelectMany(x => x.Jobs)); B(r, "Buy 1", () => M.Send(new CTrade("buy", g, 1, !pocket)), can && stock > 0 && P.Credits >= ask, 62); B(r, "10", () => M.Send(new CTrade("buy", g, 10, !pocket)), can && stock > 0 && P.Credits >= ask, 40).TooltipText = $"{Math.Min(10, stock)} for {st.BuyCost(g, Math.Min(10, stock)):#,0} cr: each one bought raises the price"; B(r, "Sell 1", () => M.Send(new CTrade("sell", g, 1, !pocket)), spare > 0, 62); B(r, "All", () => M.Send(new CTrade("sell", g, spare, !pocket)), spare > 0, 44).TooltipText = $"{spare} for {st.SellValue(g, spare):#,0} cr: each one sold lowers the price"; var tb = B(r, "", () => M.Send(new CItem("track", g)), true, 34); tb.Icon = Art.Glyph("pin"); tb.AddThemeConstantOverride("icon_max_width", 18); tb.TooltipText = "Track"; tb.Modulate = P.Tracked.Contains(g) ? Amber : new Color(1, 1, 1, 0.5f); foreach (var c in r.GetChildren()) ((Control)c).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        Done();
    }, () => Bag() + Hold() + string.Join(",", P.Tracked) + (int)(W.Now / 60), "Ansel Freight");
    HBoxContainer Line(Contract c, string sub, Color? col = null)
        {
            var r = Row(); r.CustomMinimumSize = new(0, 58); if (c.Good != "" && Items.Has(c.Good)) Icon(r, c.Good, c.Qty, 52); else Icon(r, "recorder", 1, 52); r.AddChild(new TextureRect { Texture = Art.Logo(c.Client), CustomMinimumSize = new(151, 36), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; v.AddThemeConstantOverride("separation", -4); r.AddChild(v); L(v, c.Title, Ink, 16); L(v, sub, col ?? Dim, 13); return r;
        }
        void Cells(HBoxContainer r, string time, bool hot, int pay) { L(r, time, hot ? Amber : Dim, 14, false, 70).SizeFlagsVertical = SizeFlags.ShrinkCenter; L(r, Cr(pay), Amber, 16, false, 100).SizeFlagsVertical = SizeFlags.ShrinkCenter; } static void Mid(Button b) => b.SizeFlagsVertical = SizeFlags.ShrinkCenter;
    /// <summary>Contracts the player holds, from anywhere: what is left to do, where, and by when.</summary>
    public void Contracts() => Show("contracts", "Contracts", 1180, 680, () =>
    {
        var ship = W.Mine(P); string? here = W.StationOf(P); bool reach = W.RoomOf(P).ship != null || W.ShipAt(P) != null;
        if (P.Jobs.Count == 0) Para(_body, "You have no contracts. Stations post work at the contracts desk on the concourse.", Dim, 16);
        else L(_body, $"{P.Jobs.Count} of 5 held, {Cr(P.Jobs.Sum(c => c.Pay))} on delivery", Dim, 15);
        foreach (var c in P.Jobs.OrderBy(c => c.Expires).ToList())
        {
            Sep(); bool got = W.Done(P, c); string next = c.Kind is "salvage" or "survey" && !got ? c.Site : c.To; double left = c.Expires - W.Now, away = ship == null ? 0 : (W.PosOf(next) - ship.Pos).Length;
            string todo = got ? here == c.To ? "Hand in at the contracts desk here" : $"Take it to {W.Site(c.To)!.Name}" : c.Kind == "salvage" ? $"Recover the recorder from {W.NameOf(c.Site)}" : c.Kind == "survey" ? $"Chart {c.Qty} more places on {W.NameOf(c.Site)}: fly low over it" : $"You have {W.Have(P, c.Good)} of {c.Qty}{(W.BestSeller(c.Good) is { } b ? $". {W.Site(b.id)!.Name} sells it at {b.price} cr" : "")}";
            var r = Line(c, todo + (ship == null || here == next ? "" : $", {Far(away)} away"), got && here == c.To ? Green : null); Cells(r, World.Left(left), left < 7200, c.Pay);
            bool set = ship?.Target == next; Mid(B(r, set ? "Course set" : "Set course", () => M.Send(new CShip("target", 0, next)), reach && !set && here != next, 110));
            var (cost, back) = W.QuitCost(P, c); Mid(B(r, "Give up", () => Confirm("Give up this contract?", back ? $"The cargo goes back to {c.Client}. They charge {Cr(cost)}." : c.Kind == "haul" ? $"You pay {Cr(cost)} for the cargo and keep it. Back at {W.Site(c.From)!.Name} they would take it back for a small fee." : $"{c.Client} charges {Cr(cost)}.", () => { M.Send(new CTrade("quit", c.Id)); Contracts(); }, Contracts), true, 90));
        }
        Done(); Keys_($"{Binds.Label("contracts")} or Esc close");
    }, () => Bag() + Hold() + (int)(W.Now / 10) + string.Join(",", W.Ships.Where(s => s.Owner == P.Id).Select(s => s.Target + s.Dock)) + string.Join(",", P.Jobs.Select(c => c.Id)));
    void Board() => Show("board", $"Contracts, {W.Site(Sid)!.Name}", 1180, 780, () =>
    {
        var ship = W.ShipAt(P); double used = ship?.CargoBulk() ?? 0, free = (ship?.HoldMax ?? 0) - used; var here = W.SiteNow[Sid].pos;
        if (ship != null) Draw_(_body, 1100, 26, x => { x.T(Type.Text, "Hold", 0, 18, 19, Dim); x.R(50, 8, 820, 8, new("1c2022")); x.R(50, 8, 820 * (float)Math.Min(1, used / ship!.HoldMax), 8, Amber); x.T(Type.Text, $"{free:0} of {ship.HoldMax:0} space free", 885, 18, 19, Dim); }); else Para(_body, "Your ship is not docked here, so haulage cannot be loaded.", Red, 14);
        string Way(string id) => Far((W.PosOf(id) - here).Length);
        if (P.Jobs.Count > 0)
        {
            Head($"Yours, {P.Jobs.Count} of 5"); foreach (var c in P.Jobs.OrderBy(c => c.To != Sid).ThenBy(c => c.Expires).ToList())
            {
                int have = c.Kind == "salvage" ? W.Have(P, "recorder") : c.Kind == "survey" ? (c.Qty <= 0 ? 1 : 0) : W.Have(P, c.Good), want = c.Kind is "salvage" or "survey" ? 1 : c.Qty; bool at = c.To == Sid; var r = Line(c, have >= want ? at ? "Ready to hand in" : c.Kind == "haul" ? $"Aboard, {Way(c.To)} to go" : $"Ready, hand in at {W.Site(c.To)!.Name}" : c.Kind == "salvage" ? "Recorder not recovered yet" : c.Kind == "survey" ? $"{c.Qty} more to chart" : $"You have {have} of {want}", have >= want && at ? Green : null);
                Cells(r, World.Left(c.Expires - W.Now), c.Expires - W.Now < 7200, c.Pay); if (at) Mid(B(r, "Hand in", () => M.Send(new CTrade("deliver", c.Id)), have >= want, 90)); var (cost, back) = W.QuitCost(P, c); Mid(B(r, "Give up", () => Confirm("Give up this contract?", back ? $"The cargo goes back to {c.Client}. They charge {Cr(cost)}." : c.Kind == "haul" ? $"You pay {Cr(cost)} for the cargo and keep it. Back at {W.Site(c.From)!.Name} they would take it back for a small fee." : $"{c.Client} charges {Cr(cost)}.", () => { M.Send(new CTrade("quit", c.Id)); Board(); }, Board), true, 90));
            }
            Sep();
        }
        if (W.Refused(P)) { Para(_body, $"{P.Loan.Lender} has flagged your account: no new contracts until the arrears of {Cr(P.Loan.Arrears)} are paid at the credit office. You can still hand in work.", Red, 15); Done(); return; }
        Head("Open"); foreach (var c in W.Econ.St(Sid).Board.OrderBy(c => c.Kind switch { "haul" => 0, "supply" => 1, _ => 2 }).ThenByDescending(c => c.Pay).ToList())
        {
            double size = c.Good == "" ? 0 : Items.Get(c.Good).Bulk * c.Qty; bool fits = c.Kind != "haul" || ship != null && size <= free + 1e-6; var r = Line(c, c.Kind switch { "haul" => $"{Way(c.To)} away. Takes {size:0} space{(ship != null && !fits ? ", which does not fit" : "")}{(c.Limit > 0 ? ". The clock starts at pickup" : "")}", "supply" => W.Econ.St(Sid).Target.ContainsKey(c.Good) ? $"Bring your own. Buying it here costs {Cr(W.Econ.St(Sid).Ask(c.Good) * c.Qty)}" : "Nobody here sells one. Strip one from a derelict, or bring one from another station", "survey" => $"{Way(c.Site)} away. Fly low over {W.NameOf(c.Site)} and let the sensors chart what they see", _ => $"{Way(c.Site)} away. Needs a suit{(World.IsGround(c.Site) ? $", and a ship that can land on {W.Sys.Bodies[W.PlaceOf(c.Site)!.Body].Name}" : "")}" }, ship != null && !fits ? Red : null);
            Cells(r, c.Limit > 0 ? World.Left(c.Limit) : World.Left(c.Expires - W.Now), c.Limit > 0, c.Pay); Mid(B(r, "Accept", () => M.Send(new CTrade("accept", c.Id)), P.Jobs.Count < 5 && fits, 90));
        }
        Done();
    }, () => Bag() + Hold() + (int)(W.Now / 60) + W.Refused(P) + string.Join(",", P.Jobs.Select(c => c.Id)) + string.Join(",", W.Econ.St(Sid).Board.Select(c => c.Id)));
    /// <summary>The berth desk: every bay, the queue, and your own ship.</summary>
    void Berths() => Show("berths", $"Berths, {W.Site(Sid)!.Name}", 760, 620, () =>
    {
        var mine = W.Ships.Where(x => x.Owner == P.Id && !x.Destroyed).ToList(); foreach (var s in mine)
        {
            bool here = s.DockedAt == Sid && s.Dock != DockState.Free, using_ = W.Mine(P) == s; var r = Row(); L(r, $"{s.Name}  ({s.H.Name}{(using_ && mine.Count > 1 ? ", in use" : "")})", null, 18, true); int q = W.Queue(Sid).IndexOf(s);
            if (here && !using_) B(r, "Use this one", () => M.Send(new CTrade("fly", s.Id)));
            if (here && s.Dock == DockState.Stored) { L(r, q >= 0 ? $"Number {q + 1} in the queue" : "In storage", Amber, 15); if (using_) B(r, "Bring it up", () => M.Send(new CTrade("recall", s.Id)), q < 0); }
            else L(r, !here ? s.Dock == DockState.Free ? $"In flight, {(s.Pos - W.SiteNow[Sid].pos).Length / 1000:#,0} km away" : $"At {W.Site(s.DockedAt)?.Name}" : s.Dock switch { DockState.Docked => $"In {W.BayOf(s).Name.ToLower()}", DockState.Recall => $"Coming up to {W.BayOf(s).Name.ToLower()}", _ => $"Moving, {W.BayOf(s).Name.ToLower()}" }, here ? Green : Dim, 15);
        }
        if (mine.Count == 0) Para(_body, "You have no ship. The shipyard can arrange one.", Ink); Sep(); Head("Bays"); var d = W.DefOf(W.Site(Sid)!);
        for (int i = 0; i < d.Berths.Count; i++) { var r = Row(); L(r, d.Berths[i].Name, Amber, 16, false, 90); var s = W.InBay(Sid, i); var t = W.CallerIn(Sid, i); L(r, s != null ? s.Name : t != null ? t.Name : "Free", s == null && t == null ? Dim : Ink, 16, true); L(r, s != null ? s.Owner == P.Id ? "Yours" : W.Players.FirstOrDefault(p => p.Id == s.Owner)?.Name ?? "" : t?.Company ?? "", Dim, 14); }
        if (W.HiresRovers(Sid)) Hire_(); int stored = W.Ships.Count(x => x.Dock == DockState.Stored && x.DockedAt == Sid); Para(_body, $"{(W.Queue(Sid).Count is > 0 and var n ? $"{n} waiting to land. " : "")}{(stored > 0 ? $"{stored} in storage. " : "")}When the bays fill up, ships nobody is using go below. A ship with somebody aboard is never moved.", Dim, 12); Done();
    }, () => P.Flies + string.Join(",", W.Ships.Select(s => $"{s.Dock}{s.Bay}{s.Queued}")) + string.Join(",", W.Econ.Traders.Select(t => t.Port + t.Bay)) + (W.HiredBy(P) is { } hv ? hv.Id + W.HireDue(hv) + W.HireNear(hv, Sid) : "") + P.Credits / World.HireDeposit, "Concord Authority");
    /// <summary>The berth desk's rovers for hire on the ground: one to take, or the one out on hire and what it has cost so far.</summary>
    void Hire_()
    {
        Sep(); Head("Rovers for hire"); var r = Row(); var v = W.HiredBy(P);
        if (v == null) { L(r, $"{Cr(World.HireDeposit)} deposit, {Cr(World.HireHour)} an hour started. Handed in at any port or camp on this world.", Ink, 14, true); B(r, "Hire one", () => M.Send(new CTrade("hire")), P.Credits >= World.HireDeposit); return; }
        bool near = W.HireNear(v, Sid); L(r, $"Yours since {Math.Max(0, (W.Now - v.HiredAt) / 3600):0.#} h ago, from {W.NameOf(v.HireFrom)}: {Cr(W.HireDue(v))} so far. {(near ? "Parked outside." : "Not parked outside.")}", near ? Green : Dim, 14, true); B(r, "Hand it in", () => M.Send(new CTrade("handin")), near && v.Tray.Count == 0);
    }
    /// <summary>The yard's new hulls: what each does, what it costs, and a button to buy it once the loan is paid.</summary>
    void Hulls()
    {
        Head("New hulls"); bool clear = P.Loan.Debt <= 0; int owned = W.Fleet(P).Count();
        foreach (var h in HullDef.All.Where(x => x.Price > 0))
        {
            var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v);
            L(v, $"{h.Mark} {h.Name}, {h.Kind}", null, 17, true); L(v, $"Hold {h.Hold:0}   thrust {h.Fwd:0} m/s² ahead, {h.Up:0} lift (lands up to {h.Lifts:0} m/s²)   top {h.Cap:0} m/s   fuel {h.Fuel:0}   battery {h.Battery / 1000:0.#} MJ   {h.Mass:0} t", Dim, 12); L(v, h.Blurb, Ink, 12);
            L(r, Cr(h.Price), Amber, 15, false, 110); B(r, "Buy", () => M.Send(new CTrade("buyship", h.Id)), clear && P.Credits >= h.Price && owned < World.FleetMax);
        }
        Para(_body, !clear ? $"New hulls are sold to clear accounts only. Your balance with {P.Loan.Lender} stands at {Cr(P.Loan.Debt)}." : $"A new hull comes up to a free bay here. The ship you are using goes below to storage, and the berth desk will bring either back. Up to {World.FleetMax} hulls to a captain.", Dim, 12);
    }
    void Yard() => Show("yard", W.Site(Sid)!.Name, 900, 700, () =>
    {
        L(_body, Cr(P.Credits), Amber, 18); Hulls(); var s = W.ShipAt(P); if (s == null)
        {
            var mine = W.Ships.FirstOrDefault(x => x.Owner == P.Id && !x.Destroyed); if (mine == null) { Para(_body, "Your ship is gone. Pell & Okafor will underwrite a replacement Kestrel against your existing debt.", Ink); B(_body, $"Issue a replacement ({Cr(World.NewShipFee)} onto the debt)", () => M.Send(new CTrade("newship"))); } else if (mine.Dock == DockState.Stored && mine.DockedAt == Sid) Para(_body, "Your ship is in storage below. Ask for it at the berth desk.", Ink); else if (mine.Dock == DockState.Free) { Para(_body, $"Your ship is adrift, {(mine.Pos - W.SiteNow[Sid].pos).Length / 1000:#,0} km out. Ansel Freight can bring it in.", Ink); B(_body, $"Tow it here ({Cr(World.RescueFee)} onto the debt)", () => M.Send(new CTrade("rescue"))); } else Para(_body, $"Your ship is berthed at {W.Site(mine.DockedAt)?.Name}.", Ink); Done(); return;
        }
        Head("Service"); var f = Row(); int u = (int)Math.Ceiling(s.FuelMax - s.Fuel); L(f, $"Fuel {s.Fuel / s.FuelMax * 100:0}%, air {s.Air / s.AirMax * 100:0}%, water {s.Water / s.WaterMax * 100:0}%", null, 15, true); B(f, u > 0 ? $"Fill up ({Cr(u * World.FuelPrice)})" : "Top up air and water", () => M.Send(new CTrade("fuel"))); var rp = Row(); int rc = W.RepairCost(s); L(rp, $"Hull {s.Hull:0}%, {s.Faults.Count} fault(s)", null, 15, true); B(rp, rc > 0 ? $"Repair everything ({Cr(rc)})" : "Nothing to repair", () => M.Send(new CTrade("repair")), rc > 0);
        Head("Modules"); string Where(int i) => s.Def.Rooms[s.Def.Fix("slot" + i).Room].Name.ToLower(); Para(_body, $"Slot A ({Where(0)}): {Mod(0)}     Slot B ({Where(1)}): {Mod(1)}", Ink); foreach (var m in Items.Modules) { var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v); L(v, m.Name); L(v, m.Info, Dim, 12); L(r, Cr(m.Price), Amber, 15, false, 100); bool own = s.Slots.Any(x => x.Module == m.Id); B(r, "Fit in A", () => M.Send(new CTrade("module", m.Id, 0)), !own && P.Credits >= m.Price); B(r, "Fit in B", () => M.Send(new CTrade("module", m.Id, 1)), !own && P.Credits >= m.Price); } Para(_body, "Fitting over an old module trades it in for half its price. Put 8 kW loads on a circuit that can carry them: a tripped AUX breaker means the suit charger is sharing.", Dim, 12);
        Head("Ship computer"); Para(_body, $"Fitted: {s.Computers[0].Cpu.Tier.Name}, {s.Computers[0].Cpu.Tier.Ips / 1000}k instructions/s, {s.Computers[0].Cpu.Tier.Words / 1024}K words. Replacing it wipes loaded programs; your source files are yours.", Ink); foreach (var (t, pr) in World.ComputerPrices) { var tt = Tier.Get(t); var r = Row(); L(r, $"{t}: {tt.Ips / 1000}k/s, {tt.Words / 1024}K, {tt.Ports} ports", null, 15, true); L(r, Cr(pr), Amber, 15, false, 100); B(r, "Fit", () => M.Send(new CTrade("upgrade", t)), P.Credits >= pr && tt.Ips > s.Computers[0].Cpu.Tier.Ips); } Done(); string Mod(int i) => Items.Modules.FirstOrDefault(m => m.Id == s.Slots[i].Module)?.Name ?? "empty";
    }, () => Bag() + Hold() + (W.ShipAt(P) is { } s ? $"{s.Slots[0].Module}{s.Slots[1].Module}{(int)s.Fuel}{s.Faults.Count}{s.Computers[0].Cpu.TierName}{(int)s.Hull}" : "" + W.Ships.Count + W.Ships.Count(x => x.Dock == DockState.Free)) + P.Loan.Debt + P.Credits + P.Flies, "Tessaract Shipworks");

    // ---- workbench: editor, assembler, compiler, debugger, wiring ----
    int _comp; string _lang = "lc", _src = "", _file = "program.lc", _result = ""; bool _ok; CodeEdit? _edit; Label? _regs, _res; string _tab = "code"; int _mem = 0x1400;
    const string Sample = "// Runs on the ship computer. Load it, leave with ESC, type: run\n// The register map is on the Bus tab.\n\nvoid watch() {\n    // called ten times a second in the background\n    if (in(6*256 + 2) & 1) out(6*256 + 1, 1);   // leak: sound the buzzer\n    else out(6*256 + 1, 0);\n}\n\nvoid main() {\n    print(\"battery \"); printn(in(1*256 + 25)); print(\" %\\n\");\n    background(&watch);\n}\n";
    public void Workbench() { if (_src == "") _src = Sample; Bench(); }
    void Bench() => Show("workbench", "Workbench", 1240, 800, () =>
    {
        var cs = Comps(); if (cs.Length == 0) { Close(); return; } if (_comp >= cs.Length) _comp = 0; var c = cs[_comp]; bool based = c.Device == "base"; var t = Row(); for (int i = 0; i < cs.Length; i++) { int k = i; B(t, $"{cs[i].Name} ({cs[i].Cpu.Tier.Name})", () => { Keep(); _comp = k; Bench(); }, _comp != i); } L(t, "", null, 15, true); foreach (var (id, n) in new[] { ("code", "Code"), ("debug", "Debugger"), ("bus", "Bus") }) B(t, n, () => { Keep(); _tab = id; Bench(); }, _tab != id); _edit = null; _regs = null; _res = null;
        if (_tab == "code")
        {
            var f = Row(); L(f, "File", Dim); var fn = new LineEdit { Text = _file, CustomMinimumSize = new(200, 0) }; fn.TextChanged += x => _file = x; f.AddChild(fn); B(f, "Open", () => { try { _src = System.IO.File.ReadAllText(Path(_file)); _lang = _file.EndsWith(".asm") ? "asm" : "lc"; BuildResult("Opened", true); Bench(); } catch (Exception e) { BuildResult(e.Message, false); } }); B(f, "Save", () => { Keep(); System.IO.File.WriteAllText(Path(_file), _src); BuildResult("Saved to " + Path(_file), true); }); foreach (var x in System.IO.Directory.GetFiles(Main.CodeDir).Select(System.IO.Path.GetFileName).Take(5)) B(f, x!, () => { _file = x!; _src = System.IO.File.ReadAllText(Path(x!)); _lang = x!.EndsWith(".asm") ? "asm" : "lc"; Bench(); }); L(f, "", null, 15, true); B(f, "Stock source", () => { _src = Ship.Asset(_comp == 0 ? "latticeos.asm" : "interlock.lc"); _lang = _comp == 0 ? "asm" : "lc"; _file = _comp == 0 ? "my-os.asm" : "my-interlock.lc"; Bench(); });
            _edit = new CodeEdit { Text = _src, CustomMinimumSize = new(0, 520), GuttersDrawLineNumbers = true, SizeFlagsHorizontal = SizeFlags.ExpandFill, IndentUseSpaces = true, IndentAutomatic = true, SyntaxHighlighter = Hl() }; _edit.AddThemeFontSizeOverride("font_size", 15); _body.AddChild(_edit); var b = Row(); B(b, "LC", () => { Keep(); _lang = "lc"; Bench(); }, _lang != "lc"); B(b, "Assembly", () => { Keep(); _lang = "asm"; Bench(); }, _lang != "asm"); B(b, "Build and load", () => { Keep(); M.Send(new CFlash(_comp, _src, _lang)); }); B(b, "Restore stock firmware", () => M.Send(new CFlash(_comp, "", "stock"))); _res = L(b, _result, _ok ? Green : Red, 14, true); Para(_body, _comp == 0 ? "LC loads as a program at 0x1400: type run at the prompt. Assembly with .org 0 replaces the whole operating system." : "A PLC has no operating system. What you load here is all it runs, from power-on.", Dim, 12);
        }
        else if (_tab == "debug") { var b = Row(); B(b, "Pause", () => M.Send(new CDebug(_comp, "pause"))); B(b, "Step", () => M.Send(new CDebug(_comp, "step"))); B(b, "Run", () => M.Send(new CDebug(_comp, "run"))); B(b, "Reset", () => M.Send(new CDebug(_comp, "reset"))); L(b, "  Breakpoint", Dim); var bp = new LineEdit { PlaceholderText = "0x1400", CustomMinimumSize = new(110, 0) }; b.AddChild(bp); B(b, "Toggle", () => { if (Hex(bp.Text) is { } v) M.Send(new CDebug(_comp, "break", v)); }); L(b, "  Memory", Dim); var mm = new LineEdit { Text = $"0x{_mem:X4}", CustomMinimumSize = new(110, 0) }; mm.TextChanged += x => { if (Hex(x) is { } v) _mem = v; }; b.AddChild(mm); _regs = L(_body, "", new("a8e6c0"), 12); _regs.AddThemeFontOverride("font", Type.Mono); }
        else if (based) { Head("Data bus"); Para(_body, "A base computer's ports are wired to its base for good. A program flashed here is the whole machine: main() starts at power-up, in place of the stock shell, and Stock puts the shell back."); Head("Registers"); L(_body, BaseBus.Map, new("a8e6c0"), 11).AddThemeFontOverride("font", Type.Mono); } 
        else { Head("Data cables"); Para(_body, "A program can only reach what its ports are wired to."); for (int i = 0; i < Math.Min(8, c.Wiring.Length); i++) { var r = Row(); L(r, $"port {i}", Dim, 14, false, 70); for (int d = 0; d <= ShipBus.Devices.Length; d++) { int pi = i, di = d; var n = d < ShipBus.Devices.Length ? ShipBus.Devices[d] : "nothing"; B(r, n, () => M.Send(new CDebug(_comp, "wire", pi << 8 | di)), (c.Wiring[i] == "" ? "nothing" : c.Wiring[i]) != n); } } Head("Registers"); L(_body, ShipBus.Map, new("a8e6c0"), 11).AddThemeFontOverride("font", Type.Mono); Head("Instructions"); L(_body, "mov ld st push pop  add adc sub sbc mul div mod sdiv neg  and or xor not shl shr sar  cmp tst\njmp jz jnz jc jnc jn jnn jl jge jg jle call ret  in out  int iret ei di  ldsp stsp  nop wait halt\nmov r0, 5    ld r1, [r0+2]    st [label], r1    in r0, 0x0119    out 0x0000, r0    .org .word .asciz .space .equ", new("a8e6c0"), 11).AddThemeFontOverride("font", Type.Mono); } Done();
    }, () => _tab == "bus" ? string.Join(",", Comps() is { Length: > 0 } cs && _comp < cs.Length ? cs[_comp].Wiring : Array.Empty<string>()) : _tab);
    /// <summary>The computers the workbench reaches from here: the base computer the player is at, or the ship they are in.</summary>
    Computer_[] Comps() => W.TermModule(P) is { } bm ? new[] { World.CompOf(bm) } : W.RoomOf(P).ship?.Computers ?? Array.Empty<Computer_>();
    static int? Hex(string s) { try { return s.StartsWith("0x") ? Convert.ToInt32(s[2..], 16) & 0xFFFF : int.Parse(s) & 0xFFFF; } catch { return null; } } static string Path(string f) => System.IO.Path.Combine(Main.CodeDir, System.IO.Path.GetFileName(f.Trim()) is { Length: > 0 } n ? n : "program.lc"); void Keep() { if (_edit != null && IsInstanceValid(_edit)) _src = _edit.Text; }
    public void BuildResult(string t, bool ok) { _result = t; _ok = ok; if (_res != null && IsInstanceValid(_res)) { _res.Text = t; _res.AddThemeColorOverride("font_color", ok ? Green : Red); } }
    static CodeHighlighter Hl() { var h = new CodeHighlighter { NumberColor = new("ffb347"), SymbolColor = new("8b8677"), FunctionColor = new("8fd0ff"), MemberVariableColor = new("a8e6c0") }; foreach (var k in "int void if else while for return break continue irq".Split(' ').Concat(Enum.GetNames<Op>().Select(x => x.ToLower()))) h.AddKeywordColor(k, new("f27a5a")); h.AddColorRegion("//", "", new("5f6f66"), true); h.AddColorRegion(";", "", new("5f6f66"), true); h.AddColorRegion("\"", "\"", new("d8c27a")); return h; }
    public override void _PhysicsProcess(double d)
    {
        if (_regs == null || !IsInstanceValid(_regs) || Current != "workbench" || M.W == null || Comps() is not { Length: > 0 } cs || _comp >= cs.Length) return; var c = cs[_comp].Cpu; var b = new System.Text.StringBuilder(); b.AppendLine($"{(c.Fault != null ? "FAULT: " + c.Fault : c.Halted ? "HALTED" : c.Paused ? "PAUSED" : c.Waiting ? "waiting for an interrupt" : "running")}    {c.Cycles:#,0} instructions    breakpoints: {(c.Breaks.Count == 0 ? "none" : string.Join(" ", c.Breaks.Select(x => $"{x:X4}")))}\n"); b.AppendLine(string.Join("  ", Enumerable.Range(0, 8).Select(i => $"R{i} {c.R[i]:X4}"))); b.AppendLine($"PC {c.PC:X4}  SP {c.SP:X4}  {(c.Z ? 'Z' : '-')}{(c.C ? 'C' : '-')}{(c.N ? 'N' : '-')}{(c.V ? 'V' : '-')}  interrupts {(c.IE ? "on" : "off")}\n"); ushort a = c.PC; for (int i = 0; i < 12; i++) { var (t, n) = Assembler.Disasm(c.Read, a); b.AppendLine($"{(i == 0 ? "►" : " ")} {a:X4}  {t}"); a += (ushort)n; } b.AppendLine(); for (int r = 0; r < 8; r++) { b.Append($"{(ushort)(_mem + r * 8):X4}: "); for (int i = 0; i < 8; i++) b.Append($" {c.Read((ushort)(_mem + r * 8 + i)):X4}"); b.Append("   "); for (int i = 0; i < 8; i++) { var ch = c.Read((ushort)(_mem + r * 8 + i)); b.Append(ch is >= 32 and < 127 ? (char)ch : '.'); } b.AppendLine(); } _regs.Text = b.ToString();
    }
}
