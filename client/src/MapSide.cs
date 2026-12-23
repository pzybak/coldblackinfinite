using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map's details panel at the right: a chamfered panel with an amber corner mark and faint scan lines, holding a column of small parts (a kicker, a title, rows of facts, sections, lists, chips, buttons).
/// It is filled by <see cref="Ui.MapFill"/> and filled again only when <see cref="Ui.MapSig"/> changes, checked a few times a second, so a frame with nothing new costs nothing.</summary>
public partial class MapSide : Control
{
    public Ui U = null!; VBoxContainer _v = null!; VBoxContainer _foot = null!; ScrollContainer _sc = null!; string _sig = "\u0001"; double _t; bool _dirty = true;
    /// <summary>Asks for the panel to be built again: on the next frame, not this one, so the rebuild never lands in the frame that draws what was clicked.</summary>
    public void Dirty() { _dirty = true; _hold = 1; } int _hold;
    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Stop; ClipContents = true;
        var col = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; col.AddThemeConstantOverride("separation", 0); AddChild(col); col.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); col.OffsetLeft = 26; col.OffsetRight = -26; col.OffsetTop = 24; col.OffsetBottom = -24;
        _sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever, SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass }; col.AddChild(_sc);   /* the facts scroll if they ever run long; the buttons stay at the bottom */
        _v = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore, SizeFlagsHorizontal = SizeFlags.ExpandFill }; _v.AddThemeConstantOverride("separation", 0); _sc.AddChild(_v);
        _foot = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; _foot.AddThemeConstantOverride("separation", 8); col.AddChild(_foot);
    }
    public override void _Process(double d)
    {
        if (!IsVisibleInTree() || U.M.W == null) return; _t += d; if (_hold > 0) { _hold--; return; } if (U.MapS.Shown == 4 && !U.StarsReady()) return; if (!_dirty && _t < 0.15) return; _t = 0; long t0 = MapCost.Start(); var s = U.MapSig(); bool now = s != _sig || _dirty; _dirty = false; MapCost.Part("side list check", t0); if (!now) return; _sig = s;
        long rt = MapCost.Start(); foreach (var c in _v.GetChildren().Concat(_foot.GetChildren())) { c.GetParent().RemoveChild(c); c.QueueFree(); } U.MapFill(this); MapCost.Part("side list", rt); MapCost.Add(rt);
    }
    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size); Ux.Panel(this, r);
    }

    // ---- the parts
    static LabelSettings Ls(Font f, int size, Color c) => new() { Font = f, FontSize = size, FontColor = c };
    Label Text(string s, Font f, int size, Color c, bool wrap = false) { var l = new Label { Text = s, LabelSettings = Ls(f, size, c), MouseFilter = MouseFilterEnum.Ignore }; if (wrap) l.AutowrapMode = TextServer.AutowrapMode.WordSmart; _v.AddChild(l); return l; }
    public void Gap(float h) => _v.AddChild(new Control { CustomMinimumSize = new(0, h), MouseFilter = MouseFilterEnum.Ignore });
    /// <summary>The small Michroma line over the title: what the thing is.</summary>
    public void Kicker(string s) { Text(s.ToUpperInvariant(), MapLook.Wide(1.6f), 10, MapLook.Muted); Gap(4); }
    /// <summary>The name, in Michroma capitals; long names wrap.</summary>
    public void Title(string s, int size = 23) { var l = Text(s.ToUpperInvariant(), MapLook.Wide(size * 0.06f), size, MapLook.Strong, true); l.LabelSettings.LineSpacing = 2; }
    public void Sub(string s) { Gap(4); Text(s, MapLook.Text, 15, MapLook.Muted, true); }
    /// <summary>A section's heading, with the space above it the mockups give.</summary>
    public void Section(string s) { Gap(16); Text(s.ToUpperInvariant(), MapLook.Wide(1.6f), 10, MapLook.Muted); Gap(8); }
    /// <summary>A fact: its name left, its value right, a faint rule under it.</summary>
    public void Row(string k, string v, Color? c = null) => _v.AddChild(new MapRow { K = k, V = v, C = c ?? MapLook.Value });
    public void Rows() => Gap(16);
    /// <summary>A line in a list: an icon, a name and a faint second line; clicking it chooses it.</summary>
    public void Item(string icon, Color ic, string title, string sub, Action? click = null, bool lit = false) => _v.AddChild(new MapItem { Icon = icon, IC = ic, T = title, S = sub, Click = click, Lit = lit });
    /// <summary>A row of small chamfered chips that wrap.</summary>
    public void Chips(IEnumerable<string> words) { var f = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore }; f.AddThemeConstantOverride("h_separation", 6); f.AddThemeConstantOverride("v_separation", 6); foreach (var w in words) f.AddChild(new MapChip { T = w }); _v.AddChild(f); }
    /// <summary>One of two choices, the chosen one lit amber.</summary>
    public void Choice(string a, string b, int which, Action<int> pick)
    {
        var h = new HBoxContainer { MouseFilter = MouseFilterEnum.Ignore }; h.AddThemeConstantOverride("separation", 4); _v.AddChild(h);
        for (int i = 0; i < 2; i++) { int k = i; h.AddChild(new MapButton { Text = i == 0 ? a : b, Lit = which == i, Small = true, CustomMinimumSize = new(0, 34), SizeFlagsHorizontal = SizeFlags.ExpandFill, Pressed = () => pick(k) }); }
    }
    /// <summary>A box with a line and a bar that fills: kept live by <paramref name="now"/>, read every frame.</summary>
    public void Progress(Func<(string left, string right, float frac, Color lc)> now) { Gap(10); _v.AddChild(new MapProgress { Now = now }); }
    /// <summary>A plain box with lines in it, as the route's summary.</summary>
    public void Box(params (string left, string right, Color lc)[] lines) { Gap(10); _v.AddChild(new MapProgress { Now = null, Lines = lines }); }
    /// <summary>Pushes what follows to the bottom.</summary>
    public void Fill() { }
    public MapButton Button(string text, string icon, bool primary, bool on, Action act) { var b = new MapButton { Text = text, IconName = icon, Primary = primary, Off = !on, Pressed = act, CustomMinimumSize = new(0, 38) }; _foot.AddChild(b); return b; }
    /// <summary>A grid of goods' icons to choose one from, for the prices layer.</summary>
    public void Goods(IEnumerable<string> ids, string chosen, Action<string> pick)
    {
        var g = new HFlowContainer { MouseFilter = MouseFilterEnum.Ignore }; g.AddThemeConstantOverride("h_separation", 4); g.AddThemeConstantOverride("v_separation", 4); _v.AddChild(g);
        foreach (var id in ids) { var k = id; g.AddChild(new MapGood { Id = id, On = id == chosen, Pressed = () => pick(k), TooltipText = Items.Get(id).Name, CustomMinimumSize = new(30, 30) }); }
    }
}

/// <summary>A fact in the panel: name left, value right, a rule under.</summary>
public partial class MapRow : Control
{
    public string K = "", V = ""; public Color C;
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(0, 36); }
    public override void _Draw()
    {
        DrawString(MapLook.Text, new(0, 23), K, HorizontalAlignment.Left, -1, 15, MapLook.Muted); float w = MapLook.Len(MapLook.Text, V, 15); var v = V; while (w > Size.X - MapLook.Len(MapLook.Text, K, 15) - 16 && v.Length > 4) { v = v[..^2] + "…"; w = MapLook.Len(MapLook.Text, v, 15); }
        DrawString(MapLook.Text, new(Size.X - w, 23), v, HorizontalAlignment.Left, -1, 15, C); DrawLine(new(0, Size.Y - 0.5f), new(Size.X, Size.Y - 0.5f), MapLook.RuleSoft, 1);
    }
}

/// <summary>A line in a panel list: icon, name and a faint second line.</summary>
public partial class MapItem : Control
{
    public string Icon = "", T = "", S = ""; public Color IC; public Action? Click; public bool Lit; bool _hov;
    public override void _Ready() { CustomMinimumSize = new(0, S == "" ? 34 : 57); MouseFilter = Click == null ? MouseFilterEnum.Ignore : MouseFilterEnum.Stop; if (Click != null) { MouseDefaultCursorShape = CursorShape.PointingHand; FocusMode = FocusModeEnum.All; } MouseEntered += () => { _hov = true; QueueRedraw(); }; MouseExited += () => { _hov = false; QueueRedraw(); }; FocusEntered += QueueRedraw; FocusExited += QueueRedraw; }
    public override void _GuiInput(InputEvent e) { if (Click != null && (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept"))) { Click(); AcceptEvent(); } }
    public override void _Draw()
    {
        if (_hov || HasFocus()) DrawRect(new Rect2(-8, 0, Size.X + 16, Size.Y - 4), new Color(1, 1, 1, 0.035f)); if (Icon != "") MapLook.Draw(this, Icon, new(9, 21), 16, IC, 1.8f);
        DrawString(MapLook.Text, new(30, 22), T, HorizontalAlignment.Left, Size.X - 30, 15, Lit ? MapLook.AmberLight : MapLook.Strong); if (S != "") DrawString(MapLook.Text, new(30, 43), S, HorizontalAlignment.Left, Size.X - 30, 13, MapLook.Faint);
    }
}

/// <summary>A small chamfered chip with a word in it.</summary>
public partial class MapChip : Control
{
    public string T = "";
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(MapLook.Len(MapLook.Text, T, 14) + 20, 30); }
    public override void _Draw() { MapLook.Panel(this, new Rect2(Vector2.Zero, Size), 10, MapLook.Chip, MapLook.Chip); DrawString(MapLook.Text, new(10, 20), T, HorizontalAlignment.Left, -1, 14, MapLook.Body2); }
}

/// <summary>The route box: a line of words and, while a plan runs, a bar that fills, redrawn every frame from what it is given.</summary>
public partial class MapProgress : Control
{
    public Func<(string left, string right, float frac, Color lc)>? Now; public (string left, string right, Color lc)[] Lines = Array.Empty<(string, string, Color)>();
    public override void _Ready() { MouseFilter = MouseFilterEnum.Ignore; CustomMinimumSize = new(0, Now != null ? 58 : 20 + 26 * Lines.Length); }
    public override void _Process(double d) { if (Now != null) QueueRedraw(); }
    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size); MapLook.Panel(this, r, 10, new Color(MapLook.Amber, 0.05f), new Color(MapLook.Amber, 0.05f), MapLook.Rule);
        if (Now != null) { var (a, b, f, lc) = Now(); DrawString(MapLook.Text, new(14, 27), a, HorizontalAlignment.Left, -1, 15, lc); DrawString(MapLook.Text, new(Size.X - 14 - MapLook.Len(MapLook.Text, b, 15), 27), b, HorizontalAlignment.Left, -1, 15, MapLook.Muted); var bar = new Rect2(14, 39, Size.X - 28, 5); DrawRect(bar, MapLook.Chip); if (f > 0) { var fr = new Rect2(bar.Position, new Vector2(bar.Size.X * Math.Clamp(f, 0, 1), 5)); DrawRect(fr.Grow(2), new Color(MapLook.Amber, 0.15f)); DrawPolygon(new[] { fr.Position, new(fr.End.X, fr.Position.Y), fr.End, new(fr.Position.X, fr.End.Y) }, new[] { MapLook.BtnBot, MapLook.AmberLight, MapLook.AmberLight, MapLook.BtnBot }); } return; }
        for (int i = 0; i < Lines.Length; i++) { var (a, b, lc) = Lines[i]; float y = 27 + i * 26; DrawString(MapLook.Text, new(14, y), a, HorizontalAlignment.Left, -1, 15, lc); DrawString(MapLook.Text, new(Size.X - 14 - MapLook.Len(MapLook.Text, b, 15), y), b, HorizontalAlignment.Left, -1, 15, MapLook.Muted); }
    }
}

/// <summary>A good's icon to choose, for the prices layer.</summary>
public partial class MapGood : Control
{
    public string Id = ""; public bool On; public Action? Pressed; bool _hov;
    public override void _Ready() { MouseDefaultCursorShape = CursorShape.PointingHand; FocusMode = FocusModeEnum.All; MouseEntered += () => { _hov = true; QueueRedraw(); }; MouseExited += () => { _hov = false; QueueRedraw(); }; }
    public override void _GuiInput(InputEvent e) { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left } || e.IsActionPressed("ui_accept")) { Pressed?.Invoke(); AcceptEvent(); } }
    public override void _Draw() { var r = new Rect2(Vector2.Zero, Size); MapLook.Panel(this, r, 6, On ? new Color(MapLook.Amber, 0.18f) : MapLook.Dark, On ? new Color(MapLook.Amber, 0.18f) : MapLook.Dark, On ? MapLook.Amber : _hov || HasFocus() ? MapLook.Edge : null); DrawTextureRect(ItemArt.Icon(Id), r.Grow(-3), false); }
}
