using Godot;
namespace ColdBlack.Client;

/// <summary>An icon from <see cref="Ux.Icons"/> as a control, tinted.</summary>
public partial class GlyphRect : Control
{
    public string Glyph = ""; public Color Col = Colors.White; public float Stroke = 2;
    public GlyphRect() { MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    public override void _Draw() { if (Glyph != "") Ux.Icon(this, Glyph, new(Vector2.Zero, Size), Col, Stroke); }
}

/// <summary>A control drawn by a function, redrawn when asked or every frame if Live.</summary>
public partial class Drawn : Control
{
    public Action<Drawn>? D; public bool Live;
    public Drawn() { MouseFilter = MouseFilterEnum.Ignore; TextureFilter = TextureFilterEnum.LinearWithMipmaps; }
    public override void _Draw() => D?.Invoke(this); public override void _Process(double d) { if (Live) QueueRedraw(); }
}

/// <summary>An on/off switch with its words beside it.</summary>
public partial class Switch : Button
{
    public bool On; public float W = 38, H = 20;
    public override void _Draw()
    {
        float y = (Size.Y - H) / 2, k = H - 6; DrawRect(new(0, y, W, H), On ? Ux.A(Ux.Amber, 0.25f) : Ux.Well); DrawRect(new(0.5f, y + 0.5f, W - 1, H - 1), On ? Ux.Amber : Ux.Edge, false, 1);
        DrawRect(new(On ? W - 3 - k : 3, y + 3, k, k), On ? (W > 40 ? Ux.Light : Ux.Amber) : Ux.Faint); if (HasFocus()) DrawRect(new(-2, y - 2, W + 4, H + 4), Ux.A(Ux.Amber, 0.6f), false, 1);
    }
}

/// <summary>Ready-made controls in the house style. Each adds itself to a parent container and returns itself.</summary>
public static partial class Ux
{
    /// <summary>Played on every press: set by the windows to their click sound.</summary>
    public static Action? Clicked;
    /// <summary>Whether buttons take the keyboard focus: with a controller, so it has somewhere to be.</summary>
    public static Func<bool> Focusing = () => false;
    public enum Kind { Primary, Grad, Secondary, Danger, Ghost }

    static T Add<T>(Container? p, T c) where T : Node { p?.AddChild(c); return c; }
    /// <summary>Text in Titillium at a weight (400, 600, 700).</summary>
    public static Label Text(Container? p, string s, int size = Sz.Text, Color? c = null, int weight = 400)
    {
        var l = new Label { Text = s, VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore }; l.AddThemeFontOverride("font", Weight(weight)); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", c ?? Body); return Add(p, l);
    }
    /// <summary>Text that wraps to the width it is given.</summary>
    public static Label Para(Container? p, string s, int size = Sz.Note, Color? c = null) { var l = Text(null, s, size, c ?? Muted); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return Add(p, l); }   /* wrapping before it goes in: added as one long line, it stretched the page */
    /// <summary>Michroma, upper case and letter-spaced: section labels (11, muted, 0.16 em), headings, tabs.</summary>
    public static Label Caps(Container? p, string s, int size = Sz.Label, Color? c = null, float track = 0.16f)
    {
        var l = new Label { Text = s.ToUpperInvariant(), VerticalAlignment = VerticalAlignment.Center, MouseFilter = Control.MouseFilterEnum.Ignore }; l.AddThemeFontOverride("font", Wide(size, track)); l.AddThemeFontSizeOverride("font_size", size); l.AddThemeColorOverride("font_color", c ?? Muted); return Add(p, l);
    }
    /// <summary>An icon as a control, size pixels square.</summary>
    public static GlyphRect Glyph(Container? p, string name, float size, Color c, float stroke = 2) => Add(p, new GlyphRect { Glyph = name, Col = c, Stroke = stroke, CustomMinimumSize = new(size, size) });
    /// <summary>A row with no gap set: gap pixels between its children, centred on each other.</summary>
    public static HBoxContainer Row(Container? p, int gap = 8) { var h = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Begin }; h.AddThemeConstantOverride("separation", gap); return Add(p, h); }
    public static VBoxContainer Col(Container? p, int gap = 8) { var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", gap); return Add(p, v); }
    /// <summary>Fills the rest of a row.</summary>
    public static Control Spring(Container p) => Add(p, new Control { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore });
    /// <summary>An icon and words: "◷ 17h 40m".</summary>
    public static HBoxContainer IconText(Container? p, string icon, string s, int size, Color c, float isize = 0, int gap = 6, int weight = 400, float stroke = 2)
    { var r = Row(p, gap); Glyph(r, icon, isize > 0 ? isize : size * 0.9f, c, stroke); Text(r, s, size, c, weight); return r; }
    /// <summary>A sum with the credit sign before it.</summary>
    public static HBoxContainer Money(Container? p, double v, int size, Color c, int weight = 600, string after = "", float isize = 0, int gap = 6) => IconText(p, "credit", Cr(v) + after, size, c, isize > 0 ? isize : Mathf.Round(size * 0.85f), gap, weight, 2);
    /// <summary>A name on the left and its value on the right.</summary>
    public static HBoxContainer Pair(Container? p, string name, string value, Color? vc = null, int size = Sz.Row)
    { var r = Row(p, 8); Text(r, name, size, Body).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; Text(r, value, size, vc ?? Body, 600); return r; }
    /// <summary>A 1 px line across.</summary>
    public static ColorRect Rule(Container? p, Color? c = null) => Add(p, new ColorRect { Color = c ?? Line, CustomMinimumSize = new(0, 1), MouseFilter = Control.MouseFilterEnum.Ignore });

    // ---- buttons
    static readonly Dictionary<string, CutBox> Boxes = new();
    /// <summary>A button's box in one state.</summary>
    static CutBox BtnBox(Kind k, string state, Vector2 pad)
    {
        var key = $"{k}{state}{pad}"; if (Boxes.TryGetValue(key, out var b)) return b; b = new CutBox { ContentMarginLeft = pad.X, ContentMarginRight = pad.X, ContentMarginTop = pad.Y, ContentMarginBottom = pad.Y };
        switch (k)
        {
            case Kind.Primary: b.Fill = state == "hover" ? Light : state == "pressed" ? BtnBottom : Amber; b.Glow = state == "disabled" ? Colors.Transparent : Amber; b.GlowR = 10; if (state == "disabled") b.Fill = A(Amber, 0.14f); break;
            case Kind.Grad: b.Grad = true; b.Fill = state == "hover" ? Light : BtnTop; b.Fill2 = state == "pressed" ? new("b8731c") : BtnBottom; if (state == "disabled") { b.Fill = A(BtnTop, 0.3f); b.Fill2 = A(BtnBottom, 0.3f); } break;
            case Kind.Secondary: b.Fill = state == "hover" ? new("243040") : state == "pressed" ? new("2c3a4c") : Well; if (state == "disabled") b.Fill = A(Well, 0.5f); break;
            case Kind.Danger: b.Fill = state == "hover" ? A(Bad, 0.08f) : state == "pressed" ? A(Bad, 0.16f) : Colors.Transparent; b.Edge = state == "disabled" ? A(BadEdge, 0.5f) : BadEdge; break;
            case Kind.Ghost: b.Fill = state == "hover" ? A(Colors.White, 0.04f) : Colors.Transparent; break;
        }
        if (state == "focus") { b.Fill = Colors.Transparent; b.Glow = Colors.Transparent; b.Grad = false; b.Edge = A(Light, 0.8f); }
        return Boxes[key] = b;
    }
    /// <summary>Gives a button the boxes and colours of a kind.</summary>
    public static void Style(Button b, Kind k, Vector2 pad)
    {
        foreach (var s in new[] { "normal", "hover", "pressed", "disabled", "focus", "hover_pressed" }) b.AddThemeStyleboxOverride(s, BtnBox(k, s == "hover_pressed" ? "pressed" : s, pad));
        Color ink = k is Kind.Primary or Kind.Grad ? (k == Kind.Grad ? BtnInk : Ink) : k == Kind.Danger ? Bad : Body;
        foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" }) b.AddThemeColorOverride(s, ink);
        b.AddThemeColorOverride("font_disabled_color", k == Kind.Primary || k == Kind.Grad ? A(Light, 0.45f) : A(ink, 0.4f)); b.AddThemeColorOverride("icon_disabled_color", A(ink, 0.4f));
    }
    /// <summary>A Michroma button: Primary (amber, lit), Grad (the amber gradient), Secondary (dark), Danger (red rim), Ghost (bare).</summary>
    public static Button Btn(Container? p, string text, Kind k, Action a, bool on = true, int size = Sz.Button, Vector2? pad = null, float track = 0.14f)
    {
        var b = new Button { Text = text.ToUpperInvariant(), Disabled = !on, FocusMode = Focusing() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        b.AddThemeFontOverride("font", Wide(size, track)); b.AddThemeFontSizeOverride("font_size", size); Style(b, k, pad ?? new(14, 10)); b.Pressed += () => { Clicked?.Invoke(); a(); }; return Add(p, b);
    }
    /// <summary>A square button with an icon (34 px, as beside a member or a waypoint).</summary>
    public static Button IconBtn(Container? p, string icon, string tip, Action a, Kind k = Kind.Secondary, float size = 34, bool on = true)
    {
        var b = new Button { TooltipText = tip, Disabled = !on, CustomMinimumSize = new(size, size), FocusMode = Focusing() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter };
        Style(b, k, Vector2.Zero); var g = new GlyphRect { Glyph = icon, Col = k == Kind.Danger ? Bad : Body, CustomMinimumSize = new(size / 2, size / 2) }; b.AddChild(g); g.Position = new Vector2(size / 4, size / 4); g.Size = new(size / 2, size / 2);
        b.Pressed += () => { Clicked?.Invoke(); a(); }; return Add(p, b);
    }

    // ---- small marks
    /// <summary>A rank or kind in a thin box: OWNER, TREASURER, LOAN.</summary>
    public static Label Chip(Container? p, string s, Color c, int size = Sz.Chip)
    {
        var l = Caps(p, s, size, c, 0.14f); var sb = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = A(c, 0.5f) }; sb.SetBorderWidthAll(1); sb.ContentMarginLeft = sb.ContentMarginRight = 6; sb.ContentMarginTop = sb.ContentMarginBottom = 1; l.AddThemeStyleboxOverride("normal", sb); l.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return l;
    }
    /// <summary>A key in a thin box, for the key strips: "Q", "SHIFT".</summary>
    public static Label KeyCap(Container? p, string key, int size = Sz.Small)
    {
        var l = Text(p, key, size, Muted, 700); var sb = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Edge }; sb.SetBorderWidthAll(1); sb.ContentMarginLeft = sb.ContentMarginRight = 6; l.AddThemeStyleboxOverride("normal", sb); l.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return l;
    }
    /// <summary>The faint strip of key hints, right-aligned: each a key in a box and what it does.</summary>
    public static HBoxContainer Keys(Container? p, IEnumerable<(string key, string what)> keys)
    {
        var r = Row(p, 22); r.Alignment = BoxContainer.AlignmentMode.End; foreach (var (k, w) in keys) { var q = Row(r, 7); if (k != "") KeyCap(q, k); Text(q, w, Sz.Small, Faint); } return r;
    }
    /// <summary>A bar filled to a fraction, with a soft glow on the filled part.</summary>
    public static Drawn Bar(Container? p, Func<float> f, float h = 6, Color? c = null, Color? back = null)
    {
        var col = c ?? Amber; return Add(p, new Drawn { CustomMinimumSize = new(0, h), SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, Live = true, D = d => { d.DrawRect(new(0, 0, d.Size.X, h), back ?? Well); float w = d.Size.X * Mathf.Clamp(f(), 0, 1); if (w <= 0) return; for (int i = 3; i >= 1; i--) d.DrawRect(new(-i * 1.5f, -i * 1.5f, w + i * 3, h + i * 3), A(col, 0.07f)); d.DrawRect(new(0, 0, w, h), col); } });
    }

    // ---- choosing
    /// <summary>A plain list row in a cut box, lit amber when chosen; fill it with what it shows. Clicking it calls pick.</summary>
    public static PanelContainer Item(Container? p, bool chosen, Action? pick = null, Color? tint = null, Vector2? pad = null)
    {
        var pc = new PanelContainer { MouseFilter = pick == null ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = pick == null ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand }; var q = pad ?? new(16, 14);
        var t = tint ?? Amber; var b = new CutBox { Fill = chosen ? A(t, tint == null ? 0.1f : 0.06f) : RowFill, Edge = chosen ? A(t, tint == null ? 0.55f : 0.35f) : RowEdge, ContentMarginLeft = q.X, ContentMarginRight = q.X, ContentMarginTop = q.Y, ContentMarginBottom = q.Y };
        if (chosen && tint == null) { b.Grad = b.Across = true; b.Fill = A(Amber, 0.16f); b.Fill2 = A(Amber, 0.04f); }
        pc.AddThemeStyleboxOverride("panel", b); if (pick != null) pc.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Clicked?.Invoke(); pick(); } }; return Add(p, pc);
    }
    /// <summary>A sunken square with something in it: a client's logo, an emblem.</summary>
    public static PanelContainer Tile(Container? p, float size, Color? edge = null)
    {
        var pc = new PanelContainer { CustomMinimumSize = new(size, size), MouseFilter = Control.MouseFilterEnum.Ignore, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter }; var b = new CutBox { Fill = Inset, Edge = edge ?? Line, Diag = true, EdgeW = 1 }; pc.AddThemeStyleboxOverride("panel", b); return Add(p, pc);
    }
    /// <summary>Boxed tabs inside a page (Overview, Treasury, Settings; Syndicate, Global, Direct), the chosen one lit amber. A badge above zero shows beside a name.</summary>
    public static HBoxContainer SubTabs(Container? p, IList<(string name, int badge)> tabs, int chosen, Action<int> pick, int size = Sz.Button, bool boxed = false)
    {
        var r = Row(p, 4); for (int i = 0; i < tabs.Count; i++)
        {
            int n = i; var b = Btn(r, tabs[i].name, Kind.Ghost, () => pick(n), true, size, new(14, 8));
            var on = new CutBox { Fill = A(Amber, 0.14f), Edge = A(Amber, 0.55f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 8, ContentMarginBottom = 8 }; var off = new CutBox { Fill = boxed ? Seg : Colors.Transparent, Edge = boxed ? Soft : Colors.Transparent, ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 8, ContentMarginBottom = 8 };
            foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, i == chosen ? on : s == "normal" ? off : off.With(x => x.Fill = A(Colors.White, 0.04f)));
            foreach (var s in new[] { "font_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, i == chosen ? Light : Muted); b.AddThemeColorOverride("font_hover_color", i == chosen ? Light : Body);
            if (tabs[i].badge > 0) { var badge = Text(null, tabs[i].badge.ToString(), 12, Ink, 700); var sb = new StyleBoxFlat { BgColor = Info }; sb.ContentMarginLeft = sb.ContentMarginRight = 5; badge.AddThemeStyleboxOverride("normal", sb); b.AddChild(badge); b.Text += "     "; badge.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.CenterRight); badge.Position = new(badge.Position.X - 12, badge.Position.Y); }
        }
        return r;
    }
    /// <summary>One choice out of a few, side by side (LOW MEDIUM HIGH), the chosen one lit. w is each segment's width, or 0 to fit the words.</summary>
    public static HBoxContainer Segments(Container? p, IList<string> opts, int chosen, Action<int> pick, float w = 0, int size = Sz.Button)
    {
        var r = Row(p, 4); for (int i = 0; i < opts.Count; i++)
        {
            int n = i; var b = Btn(r, opts[i], Kind.Ghost, () => pick(n), true, size, new(4, 8), 0.12f); if (w > 0) b.CustomMinimumSize = new(w, 0); else b.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill;
            var on = new CutBox { Fill = A(Amber, 0.14f), Edge = A(Amber, 0.55f), ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 8, ContentMarginBottom = 8 }; var off = new CutBox { Fill = Seg, ContentMarginLeft = 4, ContentMarginRight = 4, ContentMarginTop = 8, ContentMarginBottom = 8 };
            foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, i == chosen ? on : s == "normal" ? off : off.With(x => x.Fill = new("1b2430")));
            foreach (var s in new[] { "font_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, i == chosen ? Light : Muted); b.AddThemeColorOverride("font_hover_color", i == chosen ? Light : Body);
        }
        return r;
    }
    /// <summary>A switch and its words. big is the settings size (52x26), otherwise 38x20.</summary>
    public static Switch Toggle(Container? p, string text, bool on, Action<bool> set, bool big = false)
    {
        var b = new Switch { On = on, Text = text, W = big ? 52 : 38, H = big ? 26 : 20, Flat = true, Alignment = HorizontalAlignment.Left, FocusMode = Focusing() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        var e = new StyleBoxEmpty { ContentMarginLeft = (big ? 52 : 38) + 10 }; foreach (var s in new[] { "normal", "hover", "pressed", "focus", "hover_pressed", "disabled" }) b.AddThemeStyleboxOverride(s, e);
        b.AddThemeFontOverride("font", Reg); b.AddThemeFontSizeOverride("font_size", big ? Sz.Row : Sz.Note); foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, Body);
        b.Pressed += () => { Clicked?.Invoke(); b.On = !b.On; b.QueueRedraw(); set(b.On); }; return Add(p, b);
    }
    /// <summary>A slider with its value written at the right, in the amber of the settings page.</summary>
    public static HBoxContainer Slider(Container? p, double lo, double hi, double v, Action<double> set, Func<double, string> say, float w = 330, double step = 0)
    {
        var r = Row(p, 14); r.CustomMinimumSize = new(w, 0); var s = new HSlider { MinValue = lo, MaxValue = hi, Step = step > 0 ? step : (hi - lo) / 100, Value = v, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, FocusMode = Focusing() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None };
        StyleBoxFlat T(Color c) { var b = new StyleBoxFlat { BgColor = c }; b.ContentMarginTop = b.ContentMarginBottom = 2; return b; } s.AddThemeStyleboxOverride("slider", T(new("1c2430"))); s.AddThemeStyleboxOverride("grabber_area", T(Amber)); s.AddThemeStyleboxOverride("grabber_area_highlight", T(Light));
        foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) s.AddThemeIconOverride(g, Grabber); r.AddChild(s); var l = Text(r, say(v), Sz.Text, Body2); l.CustomMinimumSize = new(46, 0); l.HorizontalAlignment = HorizontalAlignment.Right;
        s.ValueChanged += x => { l.Text = say(x); set(x); }; return r;
    }
    static Texture2D? _grab; static Texture2D Grabber { get { if (_grab != null) return _grab; var i = Image.CreateEmpty(4, 16, false, Image.Format.Rgba8); i.Fill(Light); return _grab = ImageTexture.CreateFromImage(i); } }
    /// <summary>A text field in a sunken cut box, with an optional button inside it at the right (SEND).</summary>
    public static LineEdit Field(Container? p, string hint, string text, Action<string> changed, string button = "", Action<string>? send = null, int size = Sz.Row, int max = 200)
    {
        var pc = new PanelContainer { SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; pc.AddThemeStyleboxOverride("panel", new CutBox { Fill = Inset, Edge = Edge, ContentMarginLeft = 18, ContentMarginRight = 6, ContentMarginTop = 6, ContentMarginBottom = 6 }); Add(p, pc);
        var r = Row(pc, 12); var e = new LineEdit { Text = text, PlaceholderText = hint, MaxLength = max, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, Flat = true, CaretBlink = true };
        e.AddThemeFontOverride("font", Reg); e.AddThemeFontSizeOverride("font_size", size); e.AddThemeColorOverride("font_color", Strong); e.AddThemeColorOverride("font_placeholder_color", Muted); e.AddThemeColorOverride("caret_color", Light); e.AddThemeColorOverride("selection_color", A(Amber, 0.3f));
        var none = new StyleBoxEmpty { ContentMarginTop = 6, ContentMarginBottom = 6 }; foreach (var s in new[] { "normal", "focus", "read_only" }) e.AddThemeStyleboxOverride(s, none); r.AddChild(e); e.TextChanged += t => changed(t);
        if (button != "" && send != null) { Btn(r, button, Kind.Primary, () => send(e.Text), true, 11, new(18, 12)); e.TextSubmitted += t => send(t); } else if (send != null) e.TextSubmitted += t => send(t);
        return e;
    }

    // ---- motion
    /// <summary>The open transition: the control rises 10 px and fades in, from 98.5% of its size, over 160 ms.</summary>
    public static void Rise(Control c)
    {
        if (Instant) { c.Modulate = Colors.White; c.Scale = Vector2.One; return; } var at = c.Position; c.PivotOffset = c.Size / 2; c.Modulate = new(1, 1, 1, 0); c.Scale = new(0.985f, 0.985f); c.Position = at + new Vector2(0, 10);
        var t = c.CreateTween().SetIgnoreTimeScale().SetPauseMode(Tween.TweenPauseMode.Process).SetParallel().SetTrans(Tween.TransitionType.Cubic).SetEase(Tween.EaseType.Out); t.SetProcessMode(Tween.TweenProcessMode.Idle); t.SetPauseMode(Tween.TweenPauseMode.Process);
        t.TweenProperty(c, "modulate:a", 1f, OpenTime); t.TweenProperty(c, "scale", Vector2.One, OpenTime); t.TweenProperty(c, "position", at, OpenTime);
    }

    // ---- a theme for plain controls placed inside the new frames
    static Godot.Theme? _theme;
    /// <summary>Plain Godot controls in the house style: Titillium labels, dark cut buttons, sunken fields, slim scroll bars.</summary>
    public static Godot.Theme Theme
    {
        get
        {
            if (_theme != null) return _theme; var t = new Godot.Theme { DefaultFont = Reg, DefaultFontSize = Sz.Text }; var pad = new Vector2(12, 7);
            foreach (var s in new[] { "normal", "hover", "pressed", "disabled", "focus" }) t.SetStylebox(s, "Button", BtnBox(Kind.Secondary, s, pad)); t.SetFont("font", "Button", Semi); t.SetFontSize("font_size", "Button", 16);
            t.SetColor("font_color", "Button", Body); t.SetColor("font_hover_color", "Button", Strong); t.SetColor("font_pressed_color", "Button", Light); t.SetColor("font_focus_color", "Button", Body); t.SetColor("font_disabled_color", "Button", A(Body, 0.35f)); t.SetColor("font_color", "Label", Body);
            foreach (var c in new[] { "LineEdit", "TextEdit" }) { t.SetStylebox("normal", c, new CutBox { Fill = Inset, Edge = Edge, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 6, ContentMarginBottom = 6 }); t.SetStylebox("focus", c, new CutBox { Fill = Colors.Transparent, Edge = A(Light, 0.7f) }); t.SetColor("font_color", c, Strong); t.SetColor("font_placeholder_color", c, Muted); t.SetFont("font", c, Reg); t.SetFontSize("font_size", c, 16); }
            t.SetStylebox("separator", "HSeparator", new StyleBoxLine { Color = Line, Thickness = 1 }); t.SetConstant("separation", "HSeparator", 12);
            StyleBoxFlat F(Color c, int m = 0) { var b = new StyleBoxFlat { BgColor = c }; b.SetContentMarginAll(m); return b; } t.SetStylebox("scroll", "VScrollBar", F(A(Colors.White, 0.02f), 3)); foreach (var s in new[] { "grabber", "grabber_highlight", "grabber_pressed" }) t.SetStylebox(s, "VScrollBar", F(s == "grabber" ? Edge : Faint, 3));
            t.SetStylebox("slider", "HSlider", F(new("1c2430"))); t.SetStylebox("grabber_area", "HSlider", F(Amber)); t.SetStylebox("grabber_area_highlight", "HSlider", F(Light)); foreach (var g in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) t.SetIcon(g, "HSlider", Grabber);
            t.SetColor("font_color", "TooltipLabel", Body); t.SetFont("font", "TooltipLabel", Reg); t.SetFontSize("font_size", "TooltipLabel", 15); t.SetStylebox("panel", "TooltipPanel", new CutBox { Fill = Pop, Edge = Edge, CutTL = 6, CutBR = 6, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 6, ContentMarginBottom = 6 });
            return _theme = t;
        }
    }
}
