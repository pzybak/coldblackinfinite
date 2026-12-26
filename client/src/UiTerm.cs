using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>One tab of a station terminal: its name, whether it is the page shown, what opens it, and whether it stands a little apart from the others (the market's OTHER SYSTEMS).</summary>
public record TermTab(string Name, bool On, Action Open, bool Apart = false);

/// <summary>The shared frame of every station terminal (market, shipyard, berths, credit office, guild, contracts): the cut-corner panel over the blurred game, with the station's faction logo, its accent and the station's name at the top left, then the terminal's title in Michroma, its tabs, and the player's credits at the top right.
/// A terminal is an ordinary window: <see cref="Term"/> opens it, its fill builds the page into <c>_body</c> (1180 by 567 pixels, under the header) and its signature refills it, as <see cref="Show"/> does. See docs/ui.md.</summary>
public partial class Ui
{
    /// <summary>What the open terminal shows in its header.</summary>
    sealed class TermSpec { public string Id = "", Title = "", Brand = ""; public Color Accent; public IList<TermTab> Tabs = Array.Empty<TermTab>(); public Action<HBoxContainer>? Top; public bool Money = true; public string? Sub; public string Glyph = ""; }
    TermSpec? _termSpec; Control _term = null!; Drawn _termFrame = null!; Control _termContent = null!; ShaderMaterial _termMat = null!; HBoxContainer _termHead = null!; Label? _termCr;
    /// <summary>Whether the window open now is a station terminal.</summary>
    public bool InTerm => _termSpec != null && _termSpec.Id == Current && Current != "";
    /// <summary>The page's room inside the frame: 40 px in from the sides, under the header's line, 26 px above the foot.</summary>
    public static readonly Rect2 TermInner = new(40, 107, 1180, 567);
    /// <summary>Each lawful power's tint on its stations' terminals (from the mockups); stations of nobody's are slate.</summary>
    public static readonly Dictionary<string, Color> TermTints = new() { ["Concord Authority"] = new("e8c46a"), ["Halcyon Charter"] = new("7fb8e0"), ["Hollow Republics"] = new("9fd18a"), ["Vanguard Protectorate"] = new("e0605a"), ["The Drift"] = new("8f9cad") };

    void InitTerm()
    {
        _term = new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore }; AddChild(_term); MoveChild(_term, 0); _term.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _termMat = new ShaderMaterial { Shader = Mats.Sh("hub_back") }; var back = new ColorRect { Material = _termMat, MouseFilter = MouseFilterEnum.Ignore }; _term.AddChild(back); back.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _termFrame = new Drawn { MouseFilter = MouseFilterEnum.Stop, D = d => TermPanel(d, new(Vector2.Zero, Ux.HubSize), _termSpec?.Accent ?? Ux.Info) }; _term.AddChild(_termFrame); _termFrame.Size = Ux.HubSize;
        _termHead = new HBoxContainer { Position = new(40, 24), Size = new(1180, 48) }; _termHead.AddThemeConstantOverride("separation", 16); _termFrame.AddChild(_termHead);
        _termContent = new Control { Position = TermInner.Position, Size = TermInner.Size, MouseFilter = MouseFilterEnum.Ignore }; _termFrame.AddChild(_termContent);
    }
    /// <summary>The terminal's panel: the big cut box with its rim, gradient and scan lines, the line under the header, and the marks at two corners in the station's accent.</summary>
    static void TermPanel(CanvasItem c, Rect2 r, Color accent)
    {
        Ux.Box(c.GetCanvasItem(), r, new CutBox { Fill = Ux.Top, Fill2 = Ux.Bottom, Grad = true, Edge = Ux.Edge, Diag = true, Scan = true, CutTL = Ux.BigCut, CutBR = Ux.BigCut });
        float x = r.Position.X, y = r.Position.Y; c.DrawRect(new(x + Ux.BigCut, y, 40 - Ux.BigCut, 2), accent); c.DrawRect(new(x, y + Ux.BigCut, 2, 40 - Ux.BigCut), accent); c.DrawRect(new(r.End.X - 40, r.End.Y - 2, 40, 2), accent);
        c.DrawRect(new(x + 40, y + 88, r.Size.X - 80, 1), Ux.Line);
    }

    /// <summary>Opens a station terminal. id is the window's id (one per page: a tab is its own window); title the terminal's name ("Market", "Shipyard"); fill builds the page into <c>_body</c>; sig is the change signature that refills it;
    /// tabs are the terminal's pages, the shown one On; top adds things to the header before the credits (the market's hold gauge); brand and accent set the logo and its tint when they are not the station's faction's (the guild's desk).</summary>
    void Term(string id, string title, Action fill, Func<string>? sig = null, IList<TermTab>? tabs = null, Action<HBoxContainer>? top = null, string? brand = null, Color? accent = null, bool money = true, string? sub = null, string glyph = "")
    {
        var fac = brand ?? (M.W != null ? W.FactionAt(Sid) : ""); _termSpec = new TermSpec { Id = id, Title = title, Brand = fac, Accent = accent ?? TermTints.GetValueOrDefault(fac, Ux.Muted), Tabs = tabs ?? Array.Empty<TermTab>(), Top = top, Money = money, Sub = sub, Glyph = glyph };
        Show(id, title, 0, 0, () => { HubBits.Shut(); fill(); }, sig);
    }
    /// <summary>After Place: puts the window's panel into the terminal's frame (or takes it out), and opens the frame with its transition.</summary>
    void TermPlace()
    {
        bool on = InTerm, was = _term.Visible; _term.Visible = on; if (!on) return;
        if (_panel.GetParent() != _termContent) _panel.Reparent(_termContent, false); _panel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); _panel.Theme = Ux.Theme; _body.SizeFlagsVertical = SizeFlags.ExpandFill; M.Hud.Visible = false;
        ((Control)_title.GetParent()).Visible = false; TermHead(); _termFrame.QueueRedraw(); _termFrame.Position = (Size - Ux.HubSize) / 2;
        if (!was) { Ux.Rise(_termFrame); if (Ux.Instant) _termMat.SetShaderParameter("fade", 1f); else { _termMat.SetShaderParameter("fade", 0f); var t = CreateTween().SetIgnoreTimeScale().SetPauseMode(Tween.TweenPauseMode.Process); t.TweenMethod(Callable.From<float>(f => _termMat.SetShaderParameter("fade", f)), 0f, 1f, Ux.OpenTime); } }
    }
    /// <summary>The header: the logo in its tile, the station's name over the title, the tabs, whatever the page adds, and the credits.</summary>
    void TermHead()
    {
        var sp = _termSpec!; foreach (var c in _termHead.GetChildren()) { _termHead.RemoveChild(c); c.QueueFree(); }
        if (sp.Glyph != "") { var gt = Ux.Tile(_termHead, 48); var g = Ux.Glyph(gt, sp.Glyph, 28, sp.Accent, 1.6f); g.SizeFlagsHorizontal = SizeFlags.ShrinkCenter; } else TermLogo(_termHead, sp.Brand, sp.Accent, 48, 30);   /* a machine of the ship's own (the hold, the workbench) shows what it is, not a faction */
        var names = Ux.Col(_termHead, 2); names.SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Caps(names, sp.Sub ?? (M.W != null ? W.Site(Sid)?.Name ?? "" : ""), 10, sp.Accent, 0.16f); Ux.Caps(names, sp.Title, 22, Ux.Strong, 0.08f);
        if (sp.Tabs.Count > 0)
        {   /* 30 px after the title, as the mockups have it: the row's 16 and 14 more */
            _termHead.AddChild(new Control { CustomMinimumSize = new(14, 0), MouseFilter = MouseFilterEnum.Ignore }); var tabs = Ux.Row(_termHead, 4); tabs.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            foreach (var t in sp.Tabs) { if (t.Apart) tabs.AddChild(new Control { CustomMinimumSize = new(4, 0), MouseFilter = MouseFilterEnum.Ignore }); TermTabBtn(tabs, t); }
        }
        Ux.Spring(_termHead); var right = Ux.Row(_termHead, 18); right.SizeFlagsVertical = SizeFlags.ShrinkCenter; sp.Top?.Invoke(right);
        if (!sp.Money) { _termCr = null; return; }   /* a ship's own station (the sensors) shows no account */
        var cr = Ux.Money(right, M.W != null ? P.Credits : 0, Ux.Sz.Money, Ux.Amber, 600, "", 22, 8); _termCr = (Label)cr.GetChild(1); ((GlyphRect)cr.GetChild(0)).Stroke = 1.8f;
        _termCr.AddThemeColorOverride("font_shadow_color", Ux.A(Ux.Amber, 0.16f)); _termCr.AddThemeConstantOverride("shadow_outline_size", 7); _termCr.AddThemeConstantOverride("shadow_offset_x", 0); _termCr.AddThemeConstantOverride("shadow_offset_y", 0);
    }
    /// <summary>A terminal tab: Michroma 10 in a small cut box, lit amber when it is the page shown.</summary>
    static Button TermTabBtn(Container p, TermTab t)
    {
        var b = Ux.Btn(p, t.Name, Ux.Kind.Ghost, () => { if (!t.On) t.Open(); }, true, 10, new(16, 9), 0.12f);
        var on = new CutBox { Fill = Ux.A(Ux.Amber, 0.14f), Edge = Ux.A(Ux.Amber, 0.55f), ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 9, ContentMarginBottom = 9 }; var off = new CutBox { Fill = Ux.Seg, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 9, ContentMarginBottom = 9 };
        foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, t.On ? on : s == "normal" ? off : off.With(x => x.Fill = new("1b2430")));
        foreach (var s in new[] { "font_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, t.On ? Ux.Light : Ux.Muted); b.AddThemeColorOverride("font_hover_color", t.On ? Ux.Light : Ux.Body); return b;
    }
    /// <summary>A faction's or company's mark in a sunken cut tile, drawn in a tint.</summary>
    public static PanelContainer TermLogo(Container p, string brand, Color tint, float size, float mark)
    {
        var t = Ux.Tile(p, size); if (brand == "") return t; var b = Art.Of(brand);
        t.AddChild(new Pen { CustomMinimumSize = new(size, size), MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, D = q => Art.Mark(q, b, (size - mark) / 2, (size - mark) / 2, mark, tint, Ux.A(tint, 0.55f)) }); t.TooltipText = brand; t.MouseFilter = MouseFilterEnum.Pass; return t;
    }
    /// <summary>After a terminal page has filled: the panel takes the frame's whole room, and the header is drawn again (tabs and gauges follow the page).</summary>
    void TermAfter()
    {
        if (!InTerm) return; TermHead(); _foot.Visible = false; ((Control)_title.GetParent()).Visible = false; _termContent.Size = TermInner.Size; _panel.CustomMinimumSize = TermInner.Size; _panel.Size = TermInner.Size; _panel.Position = Vector2.Zero;
    }
    void TermProcess() { if (!_term.Visible || !InTerm || M.W == null) return; _termFrame.Position = (Size - Ux.HubSize) / 2; var c = Ux.Cr(P.Credits); if (_termCr != null && IsInstanceValid(_termCr) && _termCr.Text != c) _termCr.Text = c; }
    /// <summary>Q and E (a controller's triggers) step through a terminal's tabs. Returns false when no terminal is open or for another key.</summary>
    public bool TermKey(Key k) { if (!InTerm) return false; bool tabs = _termSpec!.Tabs.Count > 1;   /* without tabs Q is the hold's drop */
        if (k == Key.Q && tabs) TermStep(-1); else if (k == Key.E && tabs) TermStep(1); else return TermPageKey(k); return true; }
    /// <summary>The tab to the left (-1) or right (+1) of the one shown, round the ends.</summary>
    public void TermStep(int d)
    {
        if (!InTerm || _termSpec!.Tabs.Count < 2) return; var tabs = _termSpec.Tabs; int i = Math.Max(0, tabs.ToList().FindIndex(t => t.On)); M.Snd.Play("click", 0.35f, 1.2f, true); tabs[(i + d + tabs.Count) % tabs.Count].Open();
    }
    readonly Dictionary<string, int> _termScroll = new();
    /// <summary>A list made by <see cref="HubBits.Scroll"/> that keeps where it was scrolled to when its page is filled again (a pick on a long list refills the page): remembered by key. Before it has been scrolled, show (the chosen row) is brought to the middle.</summary>
    VBoxContainer Kept(VBoxContainer list, string key, Func<Control?>? show = null)
    {
        if (list.GetParent() is not ScrollContainer sc) return list; var bar = sc.GetVScrollBar(); bool had = _termScroll.TryGetValue(key, out int want); bool done = !had && show == null;
        bar.Changed += () => { if (done) return; if (!had) { if (bar.MaxValue <= bar.Page + 1) return; done = true; if (show?.Invoke() is { } c && IsInstanceValid(c)) Callable.From(() => { if (IsInstanceValid(c) && IsInstanceValid(sc)) sc.ScrollVertical = (int)Math.Max(0, c.Position.Y - (sc.Size.Y - c.Size.Y) / 2); }).CallDeferred();   /* the chosen row in the middle, clear of the fade at the foot */ return; } if (bar.MaxValue - bar.Page >= want - 1) { sc.ScrollVertical = want; done = true; } };
        bar.ValueChanged += v => { if (done) _termScroll[key] = (int)v; }; return list;
    }
    /// <summary>A key for the page itself: T tracks the market's chosen good.</summary>
    bool TermPageKey(Key k) { if (k == Key.T && Current == "market" && _good != "") { M.Send(new CItem("track", _good)); return true; } return false; }
}
