using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Codex tab: the in-world reference, used like a web browser that can only open the Codex. Tabs along the top (the player opens more with +; they are kept between sessions), back, forward and home, a plain search bar and a bookmark button, then the page: a title, the text with its links, a contents box, and an infobox at the right. Pages come from <see cref="CodexBook"/>; the home page and search results are in HubCodexHome.cs.</summary>
public partial class Ui
{
    CodexState? _cx; CodexState Cx => _cx ??= CodexState.Load();
    /// <summary>Puts the Codex back as new (the screenshot tour).</summary>
    public void CodexReset(CodexState s) { _cx = s; }
    public CodexState CodexNow => Cx;
    ScrollContainer? _cxScroll; readonly List<(string name, Control at)> _cxHeads = new();
    static readonly Color CxBar = new("141b24"), CxBarEdge = new("2c3a4b"), CxBox = new("10161e"), CxHead = new("18212c"), CxOff = new("5a6878"), CxText = new("e1e7ee");

    public void Codex() => Show("codex", "Codex", 0, 0, CodexFill, () => Cx.Ver.ToString());

    // ---- going places
    /// <summary>Opens a page in the tab in front (keeping the way back), or in a new tab behind it.</summary>
    public void CodexGo(string page, bool newTab = false)
    {
        var s = Cx; if (newTab) { if (s.Tabs.Count < MaxTabs) s.Tabs.Add(new CodexTab { Page = page }); Seen(page); s.Save(); return; }
        var t = s.Tab; if (t.Page == page) return; t.Back.Add(t.Page); if (t.Back.Count > 50) t.Back.RemoveAt(0); t.Fwd.Clear(); t.Page = page; Seen(page); s.Save();
    }
    const int MaxTabs = 5;
    void Seen(string page) { if (page == "home" || page.StartsWith('?')) return; var r = Cx.Recent; r.Remove(page); r.Insert(0, page); if (r.Count > 8) r.RemoveAt(r.Count - 1); }
    void CodexStep(int d)
    {
        var t = Cx.Tab; var from = d < 0 ? t.Back : t.Fwd; var to = d < 0 ? t.Fwd : t.Back; if (from.Count == 0) return;
        to.Add(t.Page); t.Page = from[^1]; from.RemoveAt(from.Count - 1); Cx.Save();
    }
    /// <summary>A search: straight to the page whose name it is, else the list of pages that match.</summary>
    void CodexSearch(string q)
    {
        q = q.Trim(); if (q == "") return; var p = CodexBook.Find(q); if (p != null && (string.Equals(p.Title, q, StringComparison.OrdinalIgnoreCase) || p.Also.Any(a => string.Equals(a, q, StringComparison.OrdinalIgnoreCase)))) CodexGo(p.Id); else CodexGo("?" + q);
    }
    /// <summary>A tab's name: the page's title.</summary>
    static string TabName(string page) => page == "home" ? "Codex home" : page.StartsWith('?') ? page[1..] : CodexBook.Pages.TryGetValue(page, out var p) ? p.Title : page;
    /// <summary>A link: a page title or other name, opened here, or in a new tab with Ctrl held or the middle button.</summary>
    void Follow(string target, bool newTab = false)
    {
        var p = CodexBook.Find(target); var id = target.StartsWith("area-") || target == "home" ? target : p?.Id; if (id == null) return;
        Ux.Clicked?.Invoke(); CodexGo(id, newTab || Input.IsKeyPressed(Key.Ctrl));
    }

    void CodexFill()
    {
        UxIcons2.Add(); var s = Cx; var root = Ux.Col(_body, 0); root.CustomMinimumSize = new(0, HubNoKeys); root.SizeFlagsVertical = SizeFlags.ExpandFill;
        // the tabs
        var tabs = Ux.Row(root, 4); tabs.Alignment = BoxContainer.AlignmentMode.Begin; tabs.AddChild(new Control { CustomMinimumSize = new(0, 0) }); float tw = Math.Min(210, (HubInner.Size.X - 4 - 38) / Math.Max(1, s.Tabs.Count) - 4);
        for (int i = 0; i < s.Tabs.Count; i++) CxTab(tabs, i, tw);
        if (s.Tabs.Count < MaxTabs) { var plus = CxBtn(tabs, "plus", "New tab", () => { s.Tabs.Add(new CodexTab()); s.On = s.Tabs.Count - 1; s.Save(); }, true, Colors.Transparent, Ux.Muted, 34, 2.4f); plus.SizeFlagsVertical = SizeFlags.ShrinkEnd; }
        // back, forward, home, search, bookmark
        var bar = new PanelContainer(); var bb = new StyleBoxFlat { BgColor = CxBar, BorderColor = CxBarEdge, BorderWidthTop = 1, BorderWidthBottom = 1, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 10, ContentMarginBottom = 10 }; bar.AddThemeStyleboxOverride("panel", bb); root.AddChild(bar);
        var nav = Ux.Row(bar, 8); var t = s.Tab;
        CxBtn(nav, "back", "Back", () => CodexStep(-1), t.Back.Count > 0); CxBtn(nav, "fwd", "Forward", () => CodexStep(1), t.Fwd.Count > 0); CxBtn(nav, "home", "Codex home", () => CodexGo("home"), true);
        var field = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; field.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.Inset, Edge = Ux.Edge, ContentMarginLeft = 12, ContentMarginRight = 12 }); nav.AddChild(field);
        var fr = Ux.Row(field, 10); Ux.Glyph(fr, "search", 15, Ux.Muted, 2);
        var q = new LineEdit { PlaceholderText = "Search the codex", Text = t.Page.StartsWith('?') ? t.Page[1..] : "", SizeFlagsHorizontal = SizeFlags.ExpandFill, Flat = true, CaretBlink = true, MaxLength = 80 };
        q.AddThemeFontOverride("font", Ux.Reg); q.AddThemeFontSizeOverride("font_size", 15); q.AddThemeColorOverride("font_color", Ux.Strong); q.AddThemeColorOverride("font_placeholder_color", Ux.Muted); q.AddThemeColorOverride("caret_color", Ux.Light); q.AddThemeColorOverride("selection_color", Ux.A(Ux.Amber, 0.3f));
        var none = new StyleBoxEmpty { ContentMarginTop = 7, ContentMarginBottom = 7 }; foreach (var st in new[] { "normal", "focus", "read_only" }) q.AddThemeStyleboxOverride(st, none); q.TextSubmitted += x => CodexSearch(x); fr.AddChild(q);
        bool page = t.Page != "home" && !t.Page.StartsWith('?'), marked = s.Marks.Contains(t.Page);
        CxBtn(nav, marked ? "marked" : "mark", marked ? "Remove bookmark" : "Bookmark", () => { if (!s.Marks.Remove(t.Page)) s.Marks.Insert(0, t.Page); s.Save(); }, page, Ux.Well, marked ? Ux.Amber : Ux.Body, 32, 1.6f);
        // the page
        var art = new PanelContainer { SizeFlagsVertical = SizeFlags.ExpandFill }; art.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = new(6 / 255f, 9 / 255f, 13 / 255f, 0.6f) }); root.AddChild(art);
        art.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true } mb && mb.ButtonIndex is MouseButton.Xbutton1 or MouseButton.Xbutton2) { CodexStep(mb.ButtonIndex == MouseButton.Xbutton1 ? -1 : 1); art.AcceptEvent(); } };
        var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; art.AddChild(sc); _cxScroll = sc; _cxHeads.Clear();
        var m = new MarginContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; m.AddThemeConstantOverride("margin_left", 26); m.AddThemeConstantOverride("margin_right", 26); m.AddThemeConstantOverride("margin_top", 22); m.AddThemeConstantOverride("margin_bottom", 22); sc.AddChild(m);
        if (t.Page == "home") CodexHome(m); else if (t.Page.StartsWith('?')) CodexResults(m, t.Page[1..]); else if (CodexBook.Pages.TryGetValue(t.Page, out var cp)) CodexPageView(m, cp); else CodexResults(m, TabName(t.Page));
    }

    /// <summary>One tab along the top: its page's name and a cross to close it. The middle button closes it too.</summary>
    void CxTab(HBoxContainer row, int i, float w)
    {
        var s = Cx; bool on = i == Math.Clamp(s.On, 0, s.Tabs.Count - 1); var page = s.Tabs[i].Page;
        var pc = new PanelContainer { CustomMinimumSize = new(w, 0), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, TooltipText = TabName(page) };
        pc.AddThemeStyleboxOverride("panel", new CutBox { Fill = on ? CxBar : Ux.A(Colors.White, 0.03f), Under = on ? Ux.Amber : Colors.Transparent, UnderW = 2, ContentMarginLeft = 14, ContentMarginRight = 10, ContentMarginTop = 9, ContentMarginBottom = 9 }); row.AddChild(pc);
        var r = Ux.Row(pc, 10); Ux.Glyph(r, page == "home" ? "home" : page.StartsWith('?') ? "search" : "doc", 14, on ? Ux.Strong : Ux.Muted, 2);
        var l = Ux.Text(r, TabName(page), 15, on ? Ux.Strong : Ux.Muted); l.SizeFlagsHorizontal = SizeFlags.ExpandFill; l.ClipText = true; l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.CustomMinimumSize = new(1, 0);
        void Close() { if (s.Tabs.Count == 1) { s.Tabs[0] = new CodexTab(); s.On = 0; } else { s.Tabs.RemoveAt(i); if (s.On >= i && s.On > 0) s.On--; } s.Save(); }
        var x = CxBtn(r, "x", "Close tab", Close, true, Colors.Transparent, Ux.Muted, 20, 2.6f); x.CustomMinimumSize = new(20, 20);
        pc.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true } mb) { if (mb.ButtonIndex == MouseButton.Left && !on) { Ux.Clicked?.Invoke(); s.On = i; s.Save(); } else if (mb.ButtonIndex == MouseButton.Middle) { Ux.Clicked?.Invoke(); Close(); } } };
    }
    /// <summary>A small square button with an icon, dimmed when it can do nothing.</summary>
    Button CxBtn(Container p, string icon, string tip, Action a, bool on, Color? fill = null, Color? ink = null, float size = 32, float stroke = 2.2f)
    {
        var b = new Button { TooltipText = tip, Disabled = !on, CustomMinimumSize = new(size, size), FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, MouseDefaultCursorShape = on ? CursorShape.PointingHand : CursorShape.Arrow, SizeFlagsVertical = SizeFlags.ShrinkCenter };
        var f = fill ?? Ux.Well; foreach (var st in new[] { "normal", "disabled" }) b.AddThemeStyleboxOverride(st, new CutBox { Fill = f, CutTL = f.A > 0 ? Ux.ItemCut : 0, CutBR = f.A > 0 ? Ux.ItemCut : 0 });
        foreach (var st in new[] { "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(st, new CutBox { Fill = f.A > 0 ? new("243040") : Ux.A(Colors.White, 0.05f) }); b.AddThemeStyleboxOverride("focus", new CutBox { Edge = Ux.A(Ux.Light, 0.8f) });
        var g = new GlyphRect { Glyph = icon, Col = on ? ink ?? Ux.Body : CxOff, Stroke = stroke, Position = new(size / 2 - 7.5f, size / 2 - 7.5f), Size = new(15, 15) }; if (size <= 20) { g.Position = new(4.5f, 4.5f); g.Size = new(11, 11); } b.AddChild(g);
        b.Pressed += () => { Ux.Clicked?.Invoke(); a(); }; p.AddChild(b); return b;
    }

    // ---- a page
    /// <summary>A page: title and rule, the text with the contents box after the lead, and the infobox at the right.</summary>
    void CodexPageView(Container m, CodexPage p)
    {
        var row = Ux.Row(m, 30); row.Alignment = BoxContainer.AlignmentMode.Begin; var main = Ux.Col(row, 12); main.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        CxTitle(main, p.Title);
        var secs = p.Sections.ToList(); bool contents = secs.Count >= 3, placed = false; var list = new List<string>();
        void Lists() { if (list.Count == 0) return; CxPara(main, "[ul bullet=•]" + string.Join("\n", list.Select(Bb)) + "[/ul]", true); list.Clear(); }
        foreach (var (kind, text) in p.Blocks)
        {
            if (kind == 2) { list.Add(text); continue; } Lists();
            if (kind == 1) { if (contents && !placed) { CxContents(main, secs); placed = true; } var h = Ux.Caps(main, text, 15, Ux.Strong, 0.08f); _cxHeads.Add((text, h)); continue; }
            CxPara(main, Bb(text), true);
        }
        Lists(); if (contents && !placed) CxContents(main, secs);
        if (p.Info.Count > 0 || p.Pic != "") InfoBox(row, p);
    }
    void CxTitle(Container main, string title)
    {
        var tv = Ux.Col(main, 10); Ux.Caps(tv, title, 26, Ux.Strong, 0.06f).AutowrapMode = TextServer.AutowrapMode.WordSmart; Ux.Rule(tv);
    }
    /// <summary>A paragraph in the Codex's type, its links live.</summary>
    RichTextLabel CxPara(Container p, string bbcode, bool wrap, int size = 17, Color? col = null)
    {
        var r = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = wrap ? TextServer.AutowrapMode.WordSmart : TextServer.AutowrapMode.Off, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Pass, Text = bbcode };
        r.AddThemeFontOverride("normal_font", Ux.Reg); r.AddThemeFontOverride("bold_font", Ux.Bold); r.AddThemeFontSizeOverride("normal_font_size", size); r.AddThemeFontSizeOverride("bold_font_size", size); r.AddThemeColorOverride("default_color", col ?? Ux.Body2); r.AddThemeConstantOverride("line_separation", -1);
        r.MetaClicked += meta => Follow(meta.AsString()); r.MetaHoverStarted += _ => r.MouseDefaultCursorShape = CursorShape.PointingHand; r.MetaHoverEnded += _ => r.MouseDefaultCursorShape = CursorShape.Arrow;
        p.AddChild(r); return r;
    }
    /// <summary>The Codex's markup as BBCode: **bold** in the strong colour, [[page|words]] as links (plain words where no page has that name).</summary>
    static string Bb(string s)
    {
        var sb = new System.Text.StringBuilder(); bool bold = false; int at = 0;
        foreach (System.Text.RegularExpressions.Match m in System.Text.RegularExpressions.Regex.Matches(s, @"\[\[([^\]|]*)\|?([^\]]*)\]\]|\*\*"))
        {
            sb.Append(s[at..m.Index].Replace("[", "[lb]")); at = m.Index + m.Length;
            if (m.Value == "**") { sb.Append(bold ? "[/color][/b]" : $"[b][color=#{Ux.Strong.ToHtml(false)}]"); bold = !bold; continue; }
            var target = m.Groups[1].Value; var words = (m.Groups[2].Value != "" ? m.Groups[2].Value : target).Replace("[", "[lb]");
            sb.Append(CodexBook.Find(target) is { } p ? $"[url={p.Id}][color=#{Ux.Info.ToHtml(false)}]{words}[/color][/url]" : words);
        }
        sb.Append(s[at..].Replace("[", "[lb]")); if (bold) sb.Append("[/color][/b]"); return sb.ToString();
    }
    /// <summary>The contents box: each section, numbered, jumping to it.</summary>
    void CxContents(Container main, List<string> secs)
    {
        var box = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ShrinkBegin }; box.AddThemeStyleboxOverride("panel", new CutBox { Fill = CxBox, Edge = Ux.Line, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 10, ContentMarginBottom = 10 }); main.AddChild(box);
        var v = Ux.Col(box, 4); Ux.Caps(v, "Contents", 10, Ux.Muted, 0.14f).CustomMinimumSize = new(0, 16);
        for (int i = 0; i < secs.Count; i++) { var name = secs[i]; CxLink(v, $"{i + 1}  {name}", () => { var h = _cxHeads.FirstOrDefault(x => x.name == name).at; if (h != null && _cxScroll != null) _cxScroll.ScrollVertical = (int)(h.GlobalPosition.Y - _cxScroll.GetChild<Control>(0).GlobalPosition.Y) - 8; }, 15); }
    }
    /// <summary>Blue words that act on a click: a link outside the running text.</summary>
    Button CxLink(Container p, string text, Action a, int size = 15, Action? middle = null)
    {
        var b = new Button { Text = text, Flat = true, Alignment = HorizontalAlignment.Left, FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, SizeFlagsHorizontal = SizeFlags.ShrinkBegin };
        b.AddThemeFontOverride("font", Ux.Reg); b.AddThemeFontSizeOverride("font_size", size); var e = new StyleBoxEmpty(); foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(st, e); b.AddThemeStyleboxOverride("focus", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.A(Ux.Light, 0.7f), BorderWidthBottom = 1 });
        foreach (var st in new[] { "font_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(st, Ux.Info); b.AddThemeColorOverride("font_hover_color", new("a8d2f0")); b.AddThemeColorOverride("font_hover_pressed_color", new("a8d2f0"));
        b.Pressed += () => { Ux.Clicked?.Invoke(); a(); }; if (middle != null) b.GuiInput += ev => { if (ev is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Middle }) { Ux.Clicked?.Invoke(); middle(); } };
        p.AddChild(b); return b;
    }
    /// <summary>A link to a page by its id, by its title; Ctrl or the middle button opens it in a new tab.</summary>
    Button CxPageLink(Container p, string id, int size = 15, string? words = null) => CxLink(p, words ?? TabName(id), () => Follow(id), size, () => Follow(id, true));

    /// <summary>The infobox: a picture over the page's name, then its facts in rows.</summary>
    void InfoBox(HBoxContainer row, CodexPage p)
    {
        var box = new PanelContainer { CustomMinimumSize = new(250, 0), SizeFlagsVertical = SizeFlags.ShrinkBegin }; box.AddThemeStyleboxOverride("panel", new CutBox { Fill = CxBox, Edge = Ux.Line }); row.AddChild(box);
        var v = Ux.Col(box, 0); var tex = CxPic(p.Pic); string pic = p.Pic;
        v.AddChild(new Drawn { CustomMinimumSize = new(250, 120), D = d =>
        {
            var c = new Vector2(125, 66); for (int i = 24; i >= 1; i--) d.DrawCircle(c, 82f * i / 24, Ux.A(Ux.Amber, 0.18f / 24 * (1 - (float)i / 25) * 2.2f));
            if (tex != null) { var sz = pic.StartsWith("item:") ? new Vector2(104, 104) : pic == "drive" ? new Vector2(150, 90) : pic.StartsWith("mark:") ? new Vector2(76, 76) : new Vector2(64, 64); d.DrawTextureRect(tex, new(new Vector2(125, 60) - sz / 2, sz), false, pic.StartsWith("icon:") ? Ux.Amber : Colors.White); }
        } });
        var hp = new PanelContainer(); hp.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = CxHead, ContentMarginLeft = 10, ContentMarginRight = 10, ContentMarginTop = 10, ContentMarginBottom = 10 }); v.AddChild(hp);
        var hl = Ux.Caps(hp, p.Title, 11, Ux.Strong, 0.12f); hl.HorizontalAlignment = HorizontalAlignment.Center; hl.AutowrapMode = TextServer.AutowrapMode.WordSmart; hl.CustomMinimumSize = new(1, 0);
        foreach (var (k, val) in p.Info)
        {
            v.AddChild(new ColorRect { Color = Ux.Soft, CustomMinimumSize = new(0, 1), MouseFilter = MouseFilterEnum.Ignore }); var mc = new MarginContainer(); foreach (var (side, n) in new[] { ("left", 12), ("right", 12), ("top", 7), ("bottom", 7) }) mc.AddThemeConstantOverride("margin_" + side, n); v.AddChild(mc);
            var r = Ux.Row(mc, 10); Ux.Text(r, k, 14, Ux.Muted).SizeFlagsVertical = SizeFlags.ShrinkBegin; var rv = CxPara(r, $"[right]{Bb(val)}[/right]", true, 14, CxText); rv.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        }
    }
    static readonly Dictionary<string, Texture2D?> CxPics = new();
    /// <summary>The infobox's picture: a thing's own icon, a faction's mark, a line icon, or the drawing of the jump drive.</summary>
    static Texture2D? CxPic(string pic)
    {
        if (pic == "") return null; if (CxPics.TryGetValue(pic, out var t)) return t;
        if (pic.StartsWith("item:") && Items.Has(pic[5..])) t = ItemArt.Icon(pic[5..]);
        else if (pic.StartsWith("mark:")) t = Mark(pic[5..]);
        else if (pic.StartsWith("icon:") && Ux.Icons.ContainsKey(pic[5..])) t = Ux.Glyph(pic[5..], 1.4f);
        else if (pic == "drive") { var img = new Image(); img.LoadSvgFromString("<svg xmlns='http://www.w3.org/2000/svg' width='150' height='90' viewBox='0 0 150 90'><ellipse cx='75' cy='45' rx='58' ry='22' fill='none' stroke='#4a5a6c' stroke-width='2'/><ellipse cx='75' cy='45' rx='36' ry='13' fill='none' stroke='#f0a640' stroke-width='2'/><circle cx='75' cy='45' r='7' fill='#ffc477'/><path d='M17 45h20M113 45h20' stroke='#4a5a6c' stroke-width='2'/></svg>", 2); img.GenerateMipmaps(); t = ImageTexture.CreateFromImage(img); }
        return CxPics[pic] = t;
    }
    /// <summary>A faction's or company's mark alone, baked into a texture, in its own colours.</summary>
    public static Texture2D Mark(string name)
    {
        var b = name == "The Drift" ? new Art.Brand(name, "THE DRIFT", "", "1b1c1f", "8f9cad", "6f7c8d", () => Type.Bold) : Art.Of(name); var bg = new Color(b.Bg); var fg = new Color(b.Fg); var main = bg.Luminance > fg.Luminance ? bg : fg; var acc = new Color(b.Accent);
        return Art.Bake("mark" + name, 128, 128, p => Art.Mark(p, b, 8, 8, 112, main, acc));
    }
}
