using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub: what Tab opens. A flat panel over the blurred game with a tab for each part (Pack, Contracts, Syndicate, Fleet, Comms, Factions, Codex), the date and the player's credits at the top right and a faint strip of keys along the bottom. Q and E (a controller's triggers) step through the tabs. Each tab is an ordinary window (<see cref="Show"/>) whose page is put into the panel.</summary>
public partial class Ui
{
    /// <summary>The tabs in order: the window each opens, and its name.</summary>
    public static readonly (string id, string name)[] HubTabs = { ("pack", "Pack"), ("contracts", "Contracts"), ("syndicate", "Syndicate"), ("fleet", "Fleet"), ("comms", "Comms"), ("factions", "Factions"), ("codex", "Codex") };
    /// <summary>Whether the window open now is one of the hub's tabs.</summary>
    public bool InHub => IsHub(Current); static bool IsHub(string id) => HubTabs.Any(t => t.id == id);
    Control _hub = null!; Drawn _hubFrame = null!; Control _hubContent = null!; ColorRect _hubBack = null!; HBoxContainer _hubNav = null!, _hubKeys = null!; Label _hubDate = null!, _hubCr = null!; readonly List<(string k, string v)> _keys = new(); ShaderMaterial _hubMat = null!;
    /// <summary>The panel's insides: 40 px in from the sides, below the tab bar, above the key strip.</summary>
    static readonly Rect2 HubInner = new(40, 96, 1180, 538); const float HubNoKeys = 572;

    void InitHub()
    {
        Ux.Clicked = () => M.Snd.Play("click", 0.5f, 1, true); Ux.Focusing = () => Pad.On;
        _hub = new Control { Visible = false, MouseFilter = MouseFilterEnum.Ignore }; AddChild(_hub); MoveChild(_hub, 0); _hub.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _hubMat = new ShaderMaterial { Shader = Mats.Sh("hub_back") }; _hubBack = new ColorRect { Material = _hubMat, MouseFilter = MouseFilterEnum.Ignore }; _hub.AddChild(_hubBack); _hubBack.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _hubFrame = new Drawn { D = d => { Ux.Panel(d, new(Vector2.Zero, Ux.HubSize)); d.DrawRect(new(40, 72, 1180, 1), Ux.Line); }, MouseFilter = MouseFilterEnum.Stop }; _hub.AddChild(_hubFrame); _hubFrame.SetAnchorsPreset(LayoutPreset.Center); _hubFrame.Size = Ux.HubSize;
        var head = new HBoxContainer { Position = new(40, 26), Size = new(1180, 47) }; head.AddThemeConstantOverride("separation", 24); _hubFrame.AddChild(head);
        _hubNav = Ux.Row(head, 2); Ux.Spring(head); var right = Ux.Row(head, 20); _hubNav.SizeFlagsVertical = SizeFlags.Fill;
        _hubDate = Ux.Text(right, "", Ux.Sz.Note, Ux.Muted); var cr = Ux.Money(right, 0, Ux.Sz.Money, Ux.Amber, 600, "", 22, 8); _hubCr = (Label)cr.GetChild(1); ((GlyphRect)cr.GetChild(0)).Stroke = 1.8f; _hubCr.AddThemeColorOverride("font_shadow_color", Ux.A(Ux.Amber, 0.16f)); _hubCr.AddThemeConstantOverride("shadow_outline_size", 7); _hubCr.AddThemeConstantOverride("shadow_offset_x", 0); _hubCr.AddThemeConstantOverride("shadow_offset_y", 0);
        _hubContent = new Control { Position = HubInner.Position, Size = HubInner.Size, MouseFilter = MouseFilterEnum.Ignore }; _hubFrame.AddChild(_hubContent);
        _hubKeys = new HBoxContainer { Position = new(40, 656), Size = new(1180, 22), Alignment = BoxContainer.AlignmentMode.End, MouseFilter = MouseFilterEnum.Ignore }; _hubFrame.AddChild(_hubKeys);
    }
    /// <summary>The tab bar, with the open tab lit.</summary>
    void HubNav()
    {
        foreach (var c in _hubNav.GetChildren()) { _hubNav.RemoveChild(c); c.QueueFree(); }
        Label Cap(string k) { var l = Ux.KeyCap(_hubNav, k, 13); var sb = (StyleBoxFlat)l.GetThemeStylebox("normal"); sb.ContentMarginLeft = sb.ContentMarginRight = 7; return l; }
        Cap(Pad.On ? Pad.Trig(false) : "Q"); _hubNav.AddChild(new Control { CustomMinimumSize = new(8, 0) });
        foreach (var (id, name) in HubTabs)
        {
            bool on = id == Current; var b = new Button { Text = name.ToUpperInvariant(), FocusMode = FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand, CustomMinimumSize = new(0, 47) }; b.AddThemeFontOverride("font", Ux.Wide(Ux.Sz.Tab)); b.AddThemeFontSizeOverride("font_size", Ux.Sz.Tab);
            var off = new StyleBoxEmpty { ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 14, ContentMarginBottom = 14 }; var lit = new CutBox { CutTL = 0, CutBR = 0, Grad = true, Fill = Ux.A(Ux.Amber, 0), Fill2 = Ux.A(Ux.Amber, 0.16f), Under = Ux.Amber, UnderW = 2, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 14, ContentMarginBottom = 14 };
            foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" }) b.AddThemeStyleboxOverride(s, on ? lit : s == "focus" ? new StyleBoxEmpty() : off);
            foreach (var s in new[] { "font_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, on ? Ux.Light : Ux.Muted); b.AddThemeColorOverride("font_hover_color", on ? Ux.Light : Ux.Body);
            if (on) { b.AddThemeColorOverride("font_shadow_color", Ux.A(Ux.Amber, 0.22f)); b.AddThemeConstantOverride("shadow_outline_size", 6); b.AddThemeConstantOverride("shadow_offset_x", 0); b.AddThemeConstantOverride("shadow_offset_y", 0); }
            b.Pressed += () => { if (id != Current) { Ux.Clicked?.Invoke(); HubGo(id); } }; _hubNav.AddChild(b);
        }
        _hubNav.AddChild(new Control { CustomMinimumSize = new(8, 0) }); Cap(Pad.On ? Pad.Trig(true) : "E");
    }
    /// <summary>Opens a tab of the hub.</summary>
    public void HubGo(string id)
    {
        switch (id) { case "pack": Pack(); break; case "contracts": Contracts(); break; case "syndicate": Syndicate(); break; case "fleet": Fleet(); break; case "comms": Comms(); break; case "factions": Factions(); break; case "codex": Codex(); break; }
    }
    /// <summary>The tab to the left (-1) or right (+1), round the ends.</summary>
    public void HubStep(int d) { if (!InHub) return; int i = Array.FindIndex(HubTabs, t => t.id == Current); M.Snd.Play("click", 0.35f, 1.2f, true); HubGo(HubTabs[(i + d + HubTabs.Length) % HubTabs.Length].id); }
    /// <summary>Q and E in the hub. Returns false for any other key.</summary>
    public bool HubKey(Key k) { if (!InHub) return false; if (k == Key.Q) HubStep(-1); else if (k == Key.E) HubStep(1); else return false; return true; }
    /// <summary>A key bound to one of the hub's tabs, pressed while the hub is open: closes it on that tab, or goes to that tab.</summary>
    public bool HubHit(List<string> hits)
    {
        if (!InHub) return false; var to = hits.Contains("contracts") ? "contracts" : hits.Contains("syndicate") ? "syndicate" : ""; if (to == "") return false;
        if (to == Current) Close(); else HubGo(to); return true;
    }
    /// <summary>Puts the window's panel into the hub (or takes it back out), and opens the hub with its transition.</summary>
    void HubPlace()
    {
        bool on = InHub, was = _hub.Visible; _hub.Visible = on; if (!on) { _panel.RemoveThemeStyleboxOverride("panel"); _body.SizeFlagsVertical = SizeFlags.Fill; return; }
        if (_panel.GetParent() != _hubContent) _panel.Reparent(_hubContent, false); _panel.AddThemeStyleboxOverride("panel", new StyleBoxEmpty()); _panel.Theme = Ux.Theme; _body.SizeFlagsVertical = SizeFlags.ExpandFill; M.Hud.Visible = false; HubNav(); HubTop();
        _hubFrame.Position = (Size - Ux.HubSize) / 2; if (!was) { Ux.Rise(_hubFrame); if (Ux.Instant) _hubMat.SetShaderParameter("fade", 1f); else { _hubMat.SetShaderParameter("fade", 0f); var t = CreateTween(); t.TweenMethod(Callable.From<float>(f => _hubMat.SetShaderParameter("fade", f)), 0f, 1f, Ux.OpenTime); } }
    }
    /// <summary>After Show has sized the panel: the hub decides its size, and the title is not shown.</summary>
    void HubFit() { ((Control)_title.GetParent()).Visible = !InHub; if (!InHub) return; _title.Visible = false; _logo.Visible = false; }
    /// <summary>Keys for the strip at the bottom of the hub, set by a tab as it fills.</summary>
    void HubKeys(params (string k, string v)[] keys) => _keys.AddRange(keys);
    /// <summary>After a tab has filled: its keys into the strip, the room the page has, the footer only if it has buttons.</summary>
    void HubAfter()
    {
        if (!InHub) { _foot.Visible = true; return; } foreach (var c in _hubKeys.GetChildren()) { _hubKeys.RemoveChild(c); c.QueueFree(); }
        if (_keys.Count > 0) Ux.Keys(_hubKeys, _keys).SizeFlagsHorizontal = SizeFlags.ExpandFill; var sz = new Vector2(HubInner.Size.X, _keys.Count > 0 ? HubInner.Size.Y : HubNoKeys); _hubContent.Size = sz; _panel.CustomMinimumSize = sz; _panel.Size = sz; _panel.Position = Vector2.Zero;
        _foot.Visible = _foot.GetChildCount() > 0;
    }
    /// <summary>The date and the credits at the top right, kept current.</summary>
    void HubTop() { if (M.W == null) return; var d = Ux.Date(W.Now); if (_hubDate.Text != d) _hubDate.Text = d; var c = Ux.Cr(P.Credits); if (_hubCr.Text != c) _hubCr.Text = c; }
    void HubProcess() { if (_hub.Visible && InHub) { HubTop(); _hubFrame.Position = _hubFrame.Position with { X = (Size.X - Ux.HubSize.X) / 2 }; } }
    /// <summary>A page split in two, as most tabs are: a column of a set width, a 1 px line with 36 px either side, and the rest.</summary>
    (VBoxContainer left, VBoxContainer right) HubSplit(float lw, int lgap, int rgap)
    {
        var root = new HBoxContainer { SizeFlagsVertical = SizeFlags.ExpandFill, SizeFlagsHorizontal = SizeFlags.ExpandFill }; root.AddThemeConstantOverride("separation", 0); _body.AddChild(root);
        var l = Ux.Col(root, lgap); l.CustomMinimumSize = new(lw, 0); root.AddChild(new Control { CustomMinimumSize = new(36, 0) }); root.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = MouseFilterEnum.Ignore }); root.AddChild(new Control { CustomMinimumSize = new(35, 0) });
        var r = Ux.Col(root, rgap); r.SizeFlagsHorizontal = SizeFlags.ExpandFill; return (l, r);
    }

    // ---- tabs still showing their old pages, inside the new frame
    /// <summary>Fleet: the convoy and the crew's shares, as they were on the syndicate page.</summary>
    public void Fleet() => Show("fleet", "Fleet", 0, 0, () => { ConvoyPart(Syn); SharesPart(); HubKeys((Binds.Label("followauto"), "follow the leader"), (Binds.Label("jumpauto"), "jump autopilot")); },
        () => { var v = Syn; return $"{v.Convoy?.Ships.Count}{v.Convoy?.Held}{v.Convoy?.Count:0}{v.ConvoyAsks.Count}|{(int)(W.Now / 60)}|{string.Join(",", W.Mine(P)?.Hands ?? new())}{string.Join(",", W.Mine(P)?.Shares.Select(x => x.Key + x.Value) ?? Array.Empty<string>())}"; });
    /// <summary>Comms: what has been said, and lines to say something to everybody or to the syndicate.</summary>
    public void Comms() => Show("comms", "Comms", 0, 0, () =>
    {
        foreach (var c in M.Hud.ChatLog.TakeLast(14)) L(_body, (c.syn ? "[syndicate] " : "") + (c.who == "" ? c.t : $"{c.who}: {c.t}"), c.mine ? Ux.Light : Ux.Body, 13);
        if (!(M.Shared || M.Hosting)) return; Space(8); string say = "", syn = "";
        Ux.Field(_body, "Say something to everybody here", "", t => say = t, "Send", t => { if (t.Trim() != "") M.Send(new CSay(t.Trim())); Comms(); });
        if (Syn.Syn != null) { Space(4); Ux.Field(_body, $"Say something on the {Syn.Syn.Name} channel", "", t => syn = t, "Send", t => { if (t.Trim() != "") M.Send(new CSyn("say", "", t.Trim())); Comms(); }); }
    }, () => $"{M.Hud.ChatLog.Count}{M.Hud.ChatLog.LastOrDefault().at}");
    /// <summary>Codex: for now, the reference pages of the controls window.</summary>
    public void Codex() => Show("codex", "Codex", 0, 0, HelpBody);
}
