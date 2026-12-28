using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The full-screen pages that change how somebody looks, as in the approved mockups: a new pilot before the opening, the clothes locker aboard, and painting the pressure suit. The person stands in the middle (<see cref="LookRig"/>), the pages are a column at the left, the choices a panel at the right.
/// Nothing is sent until WEAR or SAVE. A piece that is not owned can be tried on but not worn.</summary>
public partial class Ui
{
    enum Lk { New, Locker, Rack }
    static readonly string[][] LkPages = { new[] { "Head", "Hair", "Body", "Clothes", "Accessories" }, new[] { "Head", "Hair", "Body", "Clothes", "Accessories", "Outfits" }, new[] { "Colours", "Markings", "Helmet" } };
    Lk _lkMode; string _lkPage = "Head"; Sty _lkPart = Sty.Top; Style _lk = new(), _lkWas = new(); string _lkName = ""; Action<string, Style>? _lkStart; Action? _lkBack; int _lkRename = -1;
    Control _look = null!, _lkStage = null!, _lkBox = null!; ColorRect _lkBlur = null!; ShaderMaterial _lkMat = null!; TextureRect _lkPic = null!; VBoxContainer _lkNav = null!; HBoxContainer _lkBtns = null!, _lkKeys = null!; LookRig _rig = null!; TextureRect _lkFoot = null!; Control _lkFrame = null!; bool _lkDrag, _lkPad; string _lkFocus = "";
    bool InLook => Current == "look";

    void InitLook()
    {
        HubBits.Icons();         _rig = new LookRig(); AddChild(_rig); _look = new Control { Visible = false, MouseFilter = MouseFilterEnum.Stop }; AddChild(_look); MoveChild(_look, 0); _look.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _look.Theme = Ux.Theme;
        _lkMat = new ShaderMaterial { Shader = Mats.Sh("look_back") }; _lkBlur = new ColorRect { Material = _lkMat, MouseFilter = MouseFilterEnum.Ignore }; _look.AddChild(_lkBlur); _lkBlur.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _lkStage = new Control { Size = new(1600, 900), MouseFilter = MouseFilterEnum.Ignore }; _look.AddChild(_lkStage);
        _lkPic = new TextureRect { Position = new(250, 0), Size = new(970, 900), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.Drag, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = _rig.Vp.GetTexture(), Material = new CanvasItemMaterial { BlendMode = CanvasItemMaterial.BlendModeEnum.PremultAlpha } }; _lkStage.AddChild(_lkPic);
        _lkPic.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) _lkDrag = mb.Pressed; else if (e is InputEventMouseMotion mm && _lkDrag) _rig.Turn(mm.Relative.X * 0.009f);
            else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp }) _rig.Zoom(0.12f); else if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelDown }) _rig.Zoom(-0.12f);
        };
        _lkFoot = new TextureRect { MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = new GradientTexture2D { Width = 4, Height = 128, FillFrom = new(0, 0), FillTo = new(0, 1), Gradient = new Gradient { Offsets = new[] { 0f, 1f }, Colors = new[] { new Color("04060900"), new Color("040609f2") } } } }; _lkStage.AddChild(_lkFoot);   /* over the person too: they fade into the dark at the foot */
        _lkNav = Ux.Col(null, 4); _lkNav.Alignment = BoxContainer.AlignmentMode.Center; _lkStage.AddChild(_lkNav); _lkNav.Position = new(90, 0); _lkNav.Size = new(340, 900);
        _lkFrame = new Drawn { MouseFilter = MouseFilterEnum.Stop, D = d => { Ux.Box(d.GetCanvasItem(), new(Vector2.Zero, d.Size), new CutBox { Fill = Ux.Top, Fill2 = Ux.Bottom, Grad = true, Edge = Ux.Edge, Diag = true, Scan = true, CutTL = Ux.BigCut, CutBR = Ux.BigCut }); d.DrawRect(new(d.Size.X - 40, d.Size.Y - 2, 40, 2), Ux.Amber); } }; _lkStage.AddChild(_lkFrame);
        _lkBox = new Control { MouseFilter = MouseFilterEnum.Ignore }; _lkFrame.AddChild(_lkBox); _lkBtns = Ux.Row(null, 10); _lkBtns.Alignment = BoxContainer.AlignmentMode.End; _lkStage.AddChild(_lkBtns); _lkKeys = Ux.Row(null, 26); _lkStage.AddChild(_lkKeys); _lkKeys.Position = new(112, 850);
    }

    // ---- opening
    /// <summary>Making a new pilot: start is given the name and the look when it is done, back goes to the page before.</summary>
    public void NewPilot(string name, Action<string, Style> start, Action back) { _lkName = name; _lkStart = start; _lkBack = back; LkOpen(Lk.New, Styles.Random((ulong)Random.Shared.NextInt64())); }
    /// <summary>The clothes locker aboard.</summary>
    public void Locker() => LkOpen(Lk.Locker, P.Style);
    /// <summary>Painting the suit, at the suit locker.</summary>
    public void SuitRack() => LkOpen(Lk.Rack, P.Style);
    void LkOpen(Lk mode, Style s) { _lkMode = mode; _lkWas = s.Copy(); _lk = s.Copy(); _lkRename = -1; LkGo(LkPages[(int)mode][0], true); }
    void LkGo(string page, bool open = false)
    {
        _lkPage = page; _lkRename = -1; if (!open && !InLook) return; Show("look", "", 0, 0, LkFill, () => M.W == null ? "" : $"{string.Join(",", P.Owned.OrderBy(x => x))}|{string.Join(",", P.Outfits.Select(o => o.Name + string.Join(".", o.N)))}|{Pad.On}"); _rig.Frame(LkView(), open);
    }
    LookRig.View LkView() => _lkMode == Lk.Rack ? _lkPage switch { "Markings" => LookRig.Back, "Helmet" => LookRig.Helm, _ => LookRig.Suit } : _lkPage is "Head" or "Hair" or "Accessories" ? LookRig.Bust : LookRig.Full;
    /// <summary>The panel's height on each page; the longest is 700, and shorter ones stand in the middle.</summary>
    float LkTall() => _lkMode == Lk.Rack ? _lkPage switch { "Markings" => 600, "Helmet" => 520, _ => 700 } : _lkPage switch { "Body" => 290, "Outfits" => 540, _ => 700 };

    /// <summary>Called from <see cref="Place"/>: puts the window's panel into these pages' frame, or takes these pages away.</summary>
    void LookPlace()
    {
        bool on = InLook, was = _look.Visible; _look.Visible = on; if (!on) { if (was && !InTerm) _rig.On = false; _lkDrag = false; return; }
        if (_panel.GetParent() != _lkBox) _panel.Reparent(_lkBox, false); _panel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); _panel.Theme = Ux.Theme; _body.SizeFlagsVertical = SizeFlags.ExpandFill; M.Hud.Visible = false; ((Control)_title.GetParent()).Visible = false; _rig.On = true; _rig.Heads(true);
        float h = LkTall(), top = h >= 700 ? 70 : (900 - h - 70) / 2; bool moved = !was || _lkFrame.Size.Y != h; _lkFrame.Position = new(1040, top); _lkFrame.Size = new(480, h); _lkFrame.QueueRedraw(); _lkBox.Position = new(34, 32); _lkBox.Size = new(412, h - 60); _lkBtns.Position = new(1040, top + h + 26); _lkBtns.Size = new(480, 0);
        if (!was || moved && !Ux.Instant) { var c = _lkFrame; var at = c.Position; if (Ux.Instant) c.Modulate = Colors.White; else { c.Modulate = new(1, 1, 1, 0); c.Position = at + new Vector2(12, 0); var t = c.CreateTween().SetIgnoreTimeScale().SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out); t.SetPauseMode(Tween.TweenPauseMode.Process); t.TweenProperty(c, "modulate:a", 1f, 0.2f); t.TweenProperty(c, "position", at, 0.2f); } }
        LookTick(0);
    }
    /// <summary>After the page has filled: the panel takes the frame's room.</summary>
    void LookAfter() { if (!InLook) return; _foot.Visible = false; ((Control)_title.GetParent()).Visible = false; _panel.CustomMinimumSize = _lkBox.Size; _panel.Size = _lkBox.Size; _panel.Position = Vector2.Zero; }
    void LookTick(float dt)
    {
        if (!InLook) return; _lkStage.Position = (Size - new Vector2(1600, 900)) / 2; _lkPic.Position = new(250, -_lkStage.Position.Y); _lkPic.Size = new(970, 900 + 2 * _lkStage.Position.Y); _lkFoot.Position = new(-_lkStage.Position.X, 770 + _lkStage.Position.Y); _lkFoot.Size = new(Size.X, 130); var px = (_lkPic.Size * GetViewport().GetScreenTransform().Scale.X).Round(); var want = new Vector2I(Math.Clamp((int)px.X, 64, 3880), Math.Clamp((int)px.Y, 64, 3600)); if (_rig.Vp.Size != want) _rig.Vp.Size = want;
        if (Pad.On) { var s = Pad.Stick(true); _rig.Turn(s.X * dt * 2.6f); _rig.Zoom(-s.Y * dt * 1.2f); }
        if (_lkPad != Pad.On || _lkKeys.GetChildCount() == 0)
        {
            _lkPad = Pad.On; foreach (var c in _lkKeys.GetChildren()) { _lkKeys.RemoveChild(c); c.QueueFree(); }
            foreach (var (k, t) in Pad.On ? new[] { ("RIGHT STICK", "Turn and zoom"), (Pad.Trig(false) + " " + Pad.Trig(true), "Page"), (Pad.Name(JoyButton.B), "Back") } : new[] { ("Drag", "Turn"), ("Scroll", "Zoom"), ("Esc", "Back") }) { var r = Ux.Row(_lkKeys, 8); Ux.KeyCap(r, k, 13).AddThemeColorOverride("font_color", Ux.Sub); Ux.Text(r, t, 14, Ux.Muted); }
        }
    }
    /// <summary>To the page before or after (a controller's triggers).</summary>
    public bool LookStep(int d) { if (!InLook) return false; var l = LkPages[(int)_lkMode]; M.Snd.Play("click", 0.35f, 1.2f, true); LkGo(l[(Array.IndexOf(l, _lkPage) + d + l.Length) % l.Length]); return true; }
    /// <summary>Esc: back to the game, or to the page this was opened from.</summary>
    bool LookInput(InputEvent e)
    {
        if (!InLook) return false; if (!e.IsActionPressed("ui_cancel")) return false; GetViewport().SetInputAsHandled(); Ux.Clicked?.Invoke(); if (_lkRename >= 0) { _lkRename = -1; Refill(); return true; } if (_lkMode == Lk.New) _lkBack?.Invoke(); else Close(); return true;
    }

    /// <summary>For the test pictures: a page, and a look to show on it.</summary>
    public void LookTo(string page, Style? s) { if (s != null) { _lk = s.Copy(); _lkWas = s.Copy(); } LkGo(page); }

    // ---- the parts of a page
    /// <summary>Changes one choice: the person changes at once, and the page is drawn again.</summary>
    void LkSet(Sty k, int n) { _lk[k] = n; LkFocused(); Refill(); }
    void LkFocused() { _lkFocus = GetViewport().GuiGetFocusOwner() is { } f && _look.IsAncestorOf(f) ? f.Name.ToString() : ""; }
    void LkDress()
    {
        _rig.Called = M.W != null ? P.Name : ""; _rig.Wear(_lk, _lkMode == Lk.Rack, _lkMode == Lk.Rack && M.W != null && W.SynFor(P).Syn is { } y ? EmblemArt.Tex(y.Emblem, 256, true) : null);
    }
    bool LkOwns(Sty k, int n) => M.W != null ? Styles.Owns(P, k, n) : Styles.Piece(k, n) == null;
    /// <summary>The name of a choice for a heading; if it is not owned yet, how to come by it.</summary>
    string LkSay(Sty k)
    {
        int n = _lk[k]; var name = Styles.Names[k][n]; return LkOwns(k, n) || Styles.Piece(k, n) is not { } x ? name : $"{name}: {(x.Price > 0 ? $"outfitters, {Ux.Cr(x.Price)} cr" : char.ToLower(x.Need[0]) + x.Need[1..])}";
    }
    static HBoxContainer LkCap(Container p, string s, string right = "") { var r = Ux.Row(p, 8); var l = Ux.Caps(r, s, 10); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (right != "") Ux.Text(r, right, 14, Ux.Sub); return r; }
    static void LkGap(Container p, float h = 6) => p.AddChild(new Control { CustomMinimumSize = new(0, h), MouseFilter = MouseFilterEnum.Ignore });
    static FocusModeEnum LkFm => Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None;
    static StyleBox[] LkBoxes(bool on) { var b = new CutBox { Fill = on ? Ux.Seg.Lerp(Ux.Amber, 0.13f) : Ux.Seg, Edge = on ? Ux.Seg.Lerp(Ux.Amber, 0.7f) : Ux.Line, Diag = true }; return new StyleBox[] { b, b.With(x => { x.Fill = on ? x.Fill : new("1b2430"); x.Edge = on ? x.Edge : Ux.Edge; }) }; }
    /// <summary>A tile with a picture (or a word), lit when it is the one chosen, dim with a padlock when it is not owned.</summary>
    Button LkTile(Container p, string name, Texture2D? pic, float w, float h, bool on, bool locked, Action pick, string id)
    {
        var b = new Button { Name = id, CustomMinimumSize = new(w, h), TooltipText = pic != null ? name : "", FocusMode = LkFm, MouseDefaultCursorShape = CursorShape.PointingHand, ClipContents = true }; var bx = LkBoxes(on); foreach (var s in new[] { "normal", "disabled" }) b.AddThemeStyleboxOverride(s, bx[0]); foreach (var s in new[] { "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, bx[1]); b.AddThemeStyleboxOverride("focus", new StyleBoxEmpty());
        if (pic == null) { b.Text = name; b.AddThemeFontOverride("font", Ux.Reg); b.AddThemeFontSizeOverride("font_size", 15); foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, on ? Ux.Light : Ux.Sub); }
        else b.AddChild(new Drawn { Position = new(1, 1), Size = new(w - 2, h - 2), D = d => { float k = Math.Min((w - 2) / pic.GetWidth(), (h - 2) / pic.GetHeight()); var z = pic.GetSize() * k; d.DrawTextureRect(pic, new(((new Vector2(w - 2, h - 2) - z) / 2).Round(), z), false, new Color(1, 1, 1, locked ? 0.38f : 1)); } });
        if (locked) b.AddChild(new GlyphRect { Glyph = "lock", Col = Ux.Sub, Stroke = 2.2f, Position = new(w - 21, 8), Size = new(14, 14) }); b.Pressed += () => { Ux.Clicked?.Invoke(); pick(); }; p.AddChild(b); return b;
    }
    /// <summary>Tiles for every value of a choice, four across; first is the word for the value 0 where that is "none".</summary>
    void LkTiles(Container p, Sty k, float w = 97, float h = 97)
    {
        var g = new GridContainer { Columns = 4 }; g.AddThemeConstantOverride("h_separation", 8); g.AddThemeConstantOverride("v_separation", 8); p.AddChild(g);
        for (int i = 0; i < Styles.Choices(k); i++) { int n = i; var name = Styles.Names[k][i]; LkTile(g, name, LookIcons.Of(k, i), w, h, _lk[k] == i, !LkOwns(k, i), () => LkSet(k, n), $"{k}{n}"); }
    }
    /// <summary>Colours to pick from, the chosen one ringed.</summary>
    void LkSwatches(Container p, Sty k, Color[] cols, Action<int>? pick = null)
    {
        var m = new MarginContainer(); foreach (var s in new[] { "margin_left", "margin_top", "margin_bottom" }) m.AddThemeConstantOverride(s, 4); p.AddChild(m); var g = new HFlowContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(0, 32) }; g.AddThemeConstantOverride("h_separation", 9); g.AddThemeConstantOverride("v_separation", 9); m.AddChild(g); m.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        for (int i = 0; i < cols.Length; i++)
        {
            int n = i; bool on = _lk[k] == i, locked = !LkOwns(k, i); var col = cols[i]; var b = new Button { Name = $"{k}{i}", CustomMinimumSize = new(32, 32), TooltipText = Styles.Names[k][i], FocusMode = LkFm, MouseDefaultCursorShape = CursorShape.PointingHand }; foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" }) b.AddThemeStyleboxOverride(s, new StyleBoxEmpty());
            b.AddChild(new Drawn { Size = new(32, 32), D = d => { d.DrawRect(new(0, 0, 32, 32), new Color(col, locked ? 0.45f : 1)); if (on) d.DrawRect(new(-4, -4, 40, 40), Ux.Light, false, 2); else d.DrawRect(new(0.5f, 0.5f, 31, 31), Ux.Edge, false, 1); if (locked) Ux.Icon(d, "lock", new(9, 9, 14, 14), Ux.Strong, 2.2f); } }); b.Pressed += () => { Ux.Clicked?.Invoke(); if (pick != null) pick(n); else LkSet(k, n); }; g.AddChild(b);
        }
    }
    /// <summary>A choice of a few words, side by side.</summary>
    void LkSeg(Container p, Sty k)
    {
        var s = Ux.Segments(p, Styles.Names[k], _lk[k], n => LkSet(k, n)); s.AddThemeConstantOverride("separation", 5); int i = 0; foreach (var b in s.GetChildren().OfType<Button>()) { int n = i++; b.Name = $"{k}{n}"; b.CustomMinimumSize = new(0, 37); if (!LkOwns(k, n)) { b.AddThemeColorOverride("font_color", _lk[k] == n ? Ux.A(Ux.Light, 0.7f) : Ux.Faint); var g = new GlyphRect { Glyph = "lock", Col = Ux.Muted, Stroke = 2.2f, Size = new(11, 11) }; b.AddChild(g); g.SetAnchorsAndOffsetsPreset(LayoutPreset.TopRight); g.Position = new(b.Size.X - 16, 5); g.OffsetLeft = -16; g.OffsetRight = -5; g.OffsetTop = 5; g.OffsetBottom = 16; } }
    }
    /// <summary>A slider from 0 to 100, its value said in words. The person follows it while it moves.</summary>
    void LkSlide(Container p, string name, Sty k, Func<int, string> say)
    {
        var r = Ux.Row(p, 12); Ux.Text(r, name, 15, Ux.Sub).CustomMinimumSize = new(74, 0); var s = Ux.Slider(r, 0, 100, _lk[k], v => { _lk[k] = (int)v; LkDress(); LkButtons(); }, v => say((int)v), 0, 1); s.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (s.GetChild(1) is Label l) { l.AddThemeFontSizeOverride("font_size", 15); l.CustomMinimumSize = new(62, 0); } if (s.GetChild(0) is Control c) { c.Name = k.ToString(); c.FocusMode = LkFm; }
    }
    static void LkRule(Container p) { LkGap(p, 0); Ux.Rule(p, Ux.Soft); LkGap(p, 0); }
    void LkToggle(Container p, string name, Sty k) { var r = Ux.Row(p, 14); Ux.Text(r, name, 16, Ux.Body).SizeFlagsHorizontal = SizeFlags.ExpandFill; Sw(r, _lk[k] == 1, v => { _lk[k] = v ? 1 : 0; LkDress(); LkButtons(); }).Name = k.ToString(); }

    // ---- the pages
    void LkFill()
    {
        LkDress(); LkNavFill(); LkButtons(); var p = Ux.Col(_body, 14); p.SizeFlagsVertical = SizeFlags.ExpandFill;
        switch (_lkPage)
        {
            case "Head": LkCap(p, "Head"); LkTiles(p, Sty.Head); LkGap(p); LkCap(p, "Skin"); LkSwatches(p, Sty.Skin, Figure.SkinTones); LkCap(p, "Eyes"); LkSwatches(p, Sty.Eyes, Figure.EyeColours); LkSlide(p, "Age", Sty.Age, v => (18 + v * 0.47).ToString("0")); break;
            case "Hair": LkCap(p, "Hair", LkSay(Sty.Hair)); LkTiles(p, Sty.Hair); LkGap(p); LkCap(p, "Colour", LkSay(Sty.HairColour)); LkSwatches(p, Sty.HairColour, Figure.HairColours); LkSlide(p, "Grey", Sty.Grey, v => v == 0 ? "None" : v + "%"); LkGap(p); LkCap(p, "Beard"); LkSeg(p, Sty.Beard); LkCap(p, "Brows"); LkSeg(p, Sty.Brows); break;
            case "Body": LkCap(p, "Shape"); LkSeg(p, Sty.Shape); LkGap(p); LkCap(p, "Build"); LkSlide(p, "Height", Sty.Height, v => $"{1.79f * Figure.Tallness(v):0.00} m"); string Much(int v) => v < 25 ? "Light" : v < 65 ? "Medium" : "Heavy"; LkSlide(p, "Weight", Sty.Weight, Much); LkSlide(p, "Muscle", Sty.Muscle, v => v < 25 ? "Lean" : v < 65 ? "Medium" : "Strong"); break;
            case "Clothes": LkClothes(p); break;
            case "Accessories": LkCap(p, "On the head", LkSay(Sty.Hat)); LkTiles(p, Sty.Hat); LkGap(p); LkCap(p, "On the face", LkSay(Sty.Face)); LkTiles(p, Sty.Face); LkGap(p); LkCap(p, "Round the neck", LkSay(Sty.Neck)); LkTiles(p, Sty.Neck); if (_lk[Sty.Neck] == 1) LkSwatches(p, Sty.NeckMain, Figure.Cloths); break;
            case "Outfits": LkOutfits(p); break;
            case "Colours":
                LkCap(p, "Suit", LkSay(Sty.Suit)); LkSwatches(p, Sty.Suit, Figure.Paints); LkCap(p, "Hard parts", LkSay(Sty.Hard)); LkSwatches(p, Sty.Hard, Figure.Paints); LkCap(p, "Arm bands", LkSay(Sty.Bands)); LkSwatches(p, Sty.Bands, Figure.Bands); LkCap(p, "Visor", LkSay(Sty.Visor)); LkSeg(p, Sty.Visor); LkRule(p);
                if (W.SynFor(P).Syn is { } y) { LkCap(p, "Syndicate emblem"); var r = Ux.Row(p, 12); EmblemArt.View(r, () => y.Emblem, 40); Ux.Text(r, y.Name, 17, Ux.Strong); LkToggle(p, "On the chest", Sty.EmblemChest); LkToggle(p, "On the pack", Sty.EmblemPack); } LkToggle(p, "Name on the back", Sty.NameBack); break;
            case "Markings":
                LkCap(p, "Words"); LkField(p, "Name", _lk.Label, 220, Styles.LongestLabel, t => { _lk.Label = Styles.Label(t); }, P.Name.ToUpperInvariant()); LkField(p, "Number", _lk[Sty.Number] == 0 ? "" : _lk[Sty.Number].ToString("00"), 90, 2, t => { _lk[Sty.Number] = int.TryParse(t, out int n) ? Math.Clamp(n, 0, 99) : 0; }, "");
                LkGap(p); LkCap(p, "Shoulder stripes", LkSay(Sty.Stripes)); LkSeg(p, Sty.Stripes); LkCap(p, "Colour", LkSay(Sty.StripesColour)); LkSwatches(p, Sty.StripesColour, Figure.StripeColours); LkGap(p); LkCap(p, "Oxygen tank", LkSay(Sty.Tank)); LkSwatches(p, Sty.Tank, Figure.Tanks); LkGap(p); LkCap(p, "Reflective tape"); LkSeg(p, Sty.Tape); break;
            case "Helmet": LkCap(p, "Shell", LkSay(Sty.Shell)); LkSwatches(p, Sty.Shell, Figure.Paints); LkGap(p); LkCap(p, "Stripe", LkSay(Sty.Crest)); LkSeg(p, Sty.Crest); LkCap(p, "Stripe colour", LkSay(Sty.CrestColour)); LkSwatches(p, Sty.CrestColour, Figure.Bands); LkGap(p); LkCap(p, "Lamps"); LkSeg(p, Sty.Lamps); LkCap(p, "Lamp colour"); LkSeg(p, Sty.LampColour); break;
        }
        if (_lkFocus != "") { var f = _lkFocus; _lkFocus = ""; Callable.From(() => { if (InLook) Focusable(_look).FirstOrDefault(c => c.Name == f)?.GrabFocus(); }).CallDeferred(); }
    }
    void LkClothes(Container p)
    {
        var parts = new[] { Sty.Top, Sty.Legs, Sty.Boots, Sty.Gear }; var s = Ux.Segments(p, new[] { "Top", "Legs", "Boots", "Gear" }, Array.IndexOf(parts, _lkPart), i => { _lkPart = parts[i]; LkFocused(); Refill(); }); s.AddThemeConstantOverride("separation", 5); int k = 0; foreach (var b in s.GetChildren().OfType<Button>()) { b.CustomMinimumSize = new(0, 37); b.Name = "part" + k++; }
        LkGap(p); bool gear = _lkPart == Sty.Gear, room = Figure.GearOn(_lk[Sty.Top]) != ""; LkCap(p, _lkPart.ToString(), gear && !room ? $"No room on the {Styles.Names[Sty.Top][_lk[Sty.Top]].ToLowerInvariant()}" : LkSay(_lkPart)); LkTiles(p, _lkPart, 97, 108); if (gear && !room && p.GetChild(p.GetChildCount() - 1) is GridContainer g) { g.Modulate = new(1, 1, 1, 0.35f); foreach (var b in g.GetChildren().OfType<Button>()) b.Disabled = true; }
        LkRule(p); LkCap(p, "Colours of this piece"); void Row(string n, Sty c, Color[] cols) { var r = Ux.Row(p, 12); Ux.Text(r, n, 15, Ux.Sub).CustomMinimumSize = new(56, 0); LkSwatches(r, c, cols); }
        switch (_lkPart) { case Sty.Top: Row("Main", Sty.TopMain, Figure.Cloths); Row("Straps", Sty.TopStraps, Figure.Straps); break; case Sty.Legs: Row("Main", Sty.LegsMain, Figure.Cloths); Row("Straps", Sty.LegsStraps, Figure.Straps); break; case Sty.Boots: Row("Main", Sty.BootsMain, Figure.Straps); break; default: Row("Main", Sty.GearMain, Figure.Straps); break; }
    }
    void LkField(Container p, string name, string v, float w, int max, Action<string> set, string hint)
    {
        var r = Ux.Row(p, 14); Ux.Text(r, name, 16, Ux.Body).SizeFlagsHorizontal = SizeFlags.ExpandFill; var e = Fld(r, hint, v, t => { set(t); LkDress(); LkButtons(); }, max, w); e.Name = "field" + name; e.AddThemeFontSizeOverride("font_size", 17);
    }
    void LkOutfits(Container p)
    {
        LkCap(p, "Saved outfits"); var list = P.Outfits.Count > 5 ? HubBits.Scroll(p, 14, true) : Ux.Col(p, 14); for (int i = 0; i < P.Outfits.Count; i++)
        {
            int n = i; var o = P.Outfits[i]; var look = Styles.Dressed(_lk, o); bool on = look.Same(_lk); var b = new PanelContainer { CustomMinimumSize = new(0, 85) }; b.AddThemeStyleboxOverride("panel", new CutBox { Fill = on ? Ux.Seg.Lerp(Ux.Amber, 0.12f) : new("12181f"), Edge = on ? Ux.Seg.Lerp(Ux.Amber, 0.55f) : Ux.Line, Diag = true, ContentMarginLeft = 12, ContentMarginRight = 8, ContentMarginTop = 8, ContentMarginBottom = 8 }); list.AddChild(b);
            if (_lkRename != n) { var hit = new Button { Name = "outfit" + n, Flat = true, FocusMode = LkFm, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = "" }; foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" }) hit.AddThemeStyleboxOverride(s, new StyleBoxEmpty()); hit.Pressed += () => { Ux.Clicked?.Invoke(); _lk = Styles.Dressed(_lk, P.Outfits[n]); LkFocused(); Refill(); }; b.AddChild(hit); }
            var r = Ux.Row(b, 14); r.MouseFilter = MouseFilterEnum.Ignore; if (LookIcons.Of(Sty.Top, look[Sty.Top]) is { } pic) r.AddChild(new TextureRect { Texture = pic, CustomMinimumSize = new(62, 69), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, MouseFilter = MouseFilterEnum.Ignore });
            if (_lkRename == n) { void Done_(string t) { _lkRename = -1; if (t.Trim() != "" && t != o.Name) M.Send(new CStyle("rename", "", t.Trim(), n)); Refill(); } var e = Fld(r, "", o.Name, _ => { }, 24); e.TextSubmitted += Done_; ((Control)e.GetParent().GetParent()).SizeFlagsVertical = SizeFlags.ShrinkCenter; Callable.From(() => { if (IsInstanceValid(e)) { e.GrabFocus(); e.SelectAll(); } }).CallDeferred(); }
            else Ux.Text(r, o.Name, 18, on ? Ux.Light : new("e1e7ee")).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Ux.IconBtn(r, "edit", "Rename", () => { _lkRename = _lkRename == n ? -1 : n; Refill(); }, Ux.Kind.Ghost, 40).Name = "rename" + n; Ux.IconBtn(r, "trash", "Delete", () => { M.Send(new CStyle("drop", N: n)); }, Ux.Kind.Ghost, 40).Name = "drop" + n;
        }
        LkGap(p); var sv = Ux.Btn(p, "Save what I'm wearing", Ux.Kind.Secondary, () => { if (!_lk.Same(_lkWas)) LkWear(); M.Send(new CStyle("save")); }, P.Outfits.Count < Styles.MostOutfits && Styles.Check(P, _lk) == null, 11, new(14, 14), 0.12f); HubBits.Rim(sv); sv.Name = "saveoutfit";
    }

    // ---- the column and the buttons
    void LkNavFill()
    {
        foreach (var c in _lkNav.GetChildren()) { _lkNav.RemoveChild(c); c.QueueFree(); } var hm = new MarginContainer(); hm.AddThemeConstantOverride("margin_left", 22); hm.AddThemeConstantOverride("margin_bottom", 2); _lkNav.AddChild(hm); Ux.Caps(hm, _lkMode switch { Lk.New => "New pilot", Lk.Locker => "Locker", _ => "Suit rack" }, 12, Ux.Amber, 0.3f);
        _lkNav.AddChild(new Drawn { CustomMinimumSize = new(0, 21), D = d => d.DrawTextureRect(LkFade, new(22, 0, d.Size.X - 44, 1), false) });
        if (_lkMode == Lk.New)
        {
            var m = new MarginContainer(); foreach (var (s, v) in new[] { ("margin_left", 22), ("margin_right", 22), ("margin_bottom", 22) }) m.AddThemeConstantOverride(s, v); _lkNav.AddChild(m); var c = Ux.Col(m, 6); Ux.Text(c, "Name", 14, Ux.Sub); var r = Ux.Row(c, 0); var e = Fld(r, "Hauler", _lkName, t => _lkName = t, 24); e.Name = "pilotname"; e.AddThemeFontSizeOverride("font_size", 18);
        }
        foreach (var pg in LkPages[(int)_lkMode]) { var it = new MenuItem(pg) { Lit = pg == _lkPage, Name = "nav" + pg, FocusMode = LkFm }; it.Pressed += () => { Ux.Clicked?.Invoke(); _lkFocus = "nav" + pg; LkGo(pg); }; _lkNav.AddChild(it); }
    }
    static GradientTexture2D? _lkFade; static GradientTexture2D LkFade => _lkFade ??= new GradientTexture2D { Width = 256, Height = 1, Gradient = new Gradient { Colors = new[] { Ux.Edge, new Color(Ux.Edge, 0) }, Offsets = new[] { 0f, 1f } } };
    string _lkBtnKey = "";
    void LkButtons()
    {
        bool last = _lkPage == LkPages[0][^1], changed = !_lk.Same(_lkWas), may = M.W == null || Styles.Check(P, _lk) == null; var key = $"{_lkMode}{_lkPage}{changed}{may}{Pad.On}"; if (key == _lkBtnKey && _lkBtns.GetChildCount() > 0) return; _lkBtnKey = key; var f = GetViewport().GuiGetFocusOwner() is { } o && _lkBtns.IsAncestorOf(o) ? o.Name.ToString() : ""; if (f != "") _lkFocus = f;
        foreach (var c in _lkBtns.GetChildren()) { _lkBtns.RemoveChild(c); c.QueueFree(); }
        void Big(string t, bool main, Action a, bool on) { var b = Ux.Btn(_lkBtns, t, main ? Ux.Kind.Grad : Ux.Kind.Secondary, a, on, 12, new(30, 14), 0.16f); if (!main) HubBits.Rim(b); else if (on) HubBits.Glow(b); b.Name = main ? "main" : "other"; }
        if (_lkMode == Lk.New) { Big("Random", false, () => { _lk = Styles.Random((ulong)Random.Shared.NextInt64()); LkFocused(); Refill(); }, true); if (last) Big("Start", true, () => _lkStart?.Invoke(_lkName, _lk.Copy()), true); else Big("Next", true, () => { _lkFocus = "main"; LookStep(1); }, true); }
        else { Big("Undo", false, () => { _lk = _lkWas.Copy(); Refill(); }, changed); Big(_lkMode == Lk.Rack ? "Save" : "Wear", true, LkWear, changed && may); }
    }
    void LkWear() { if (Styles.Check(P, _lk) is { } no) { M.Hud.Msg(no); return; } M.Send(new CStyle("set", "", Styles.Text(_lk))); _lkWas = _lk.Copy(); M.Snd.Play("suit", 0.4f, 1.1f, true); Refill(); }
}
