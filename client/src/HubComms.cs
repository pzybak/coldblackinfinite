using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Comms tab: the syndicate's channel, the open channel (everybody on the server) and direct messages, as sub-tabs; what was said with the time it was sent; the line to say something; and at the right who is on the channel, online or not, with a button to message each one online directly. Nothing here is kept: the lines are those heard since joining (<see cref="Talk"/>).</summary>
public partial class Ui
{
    public readonly Talk Talk = new();
    /// <summary>The sub-tab shown (<see cref="Talk"/>'s channels) and the player a direct conversation is with.</summary>
    int _ch = -1; string _dmWith = "", _draft = "";
    static readonly Color TalkText = new("e1e7ee");
    static readonly string[] NameCols = { "9fd18a", "7fb8e0", "c79bf0", "e8a0b4", "8fd6d0", "d8c98a", "a8b8ff" };
    /// <summary>A name's colour in the log, the same for the same player every time: by the order players first came into this game, else by the name.</summary>
    Color NameCol(string key)
    {
        int i = 0; foreach (var p in W.Players) { if (World.IsRaider(p) || p.Id == P.Id) continue; if (p.Id == key || p.Name == key) return new(NameCols[i % NameCols.Length]); i++; }
        uint h = 2166136261; foreach (var c in key) h = (h ^ c) * 16777619; return new(NameCols[h % (uint)NameCols.Length]);
    }
    /// <summary>The clock part of the calendar: "06:40".</summary>
    static string Clock(double at) => Ux.Date(at)[^5..];

    public void Comms() => Show("comms", "Comms", 0, 0, CommsFill, () => $"{_ch}|{_dmWith}|{Syn.Syn?.Id}");
    /// <summary>Opens Comms on a direct conversation.</summary>
    public void CommsTo(string id) { _ch = Talk.Direct; _dmWith = id; Talk.Unread.Remove(id); Comms(); }

    /// <summary>Everybody the open channel reaches, as far as this game knows: online first. A dedicated server's client knows the players online from its roster.</summary>
    List<(string id, string name, bool on)> Everyone()
    {
        var on = Seats().Select(s => s.Id).ToHashSet(); var l = new List<(string id, string name, bool on)>(); foreach (var s in Seats()) l.Add((s.Id, s.Name, true));
        foreach (var p in W.Players) if (!World.IsRaider(p) && !on.Contains(p.Id) && p.Name != "") l.Add((p.Id, p.Name, M.Remote ? false : p.Online));
        var order = W.Players.Select((q, i) => (q.Id, i)).ToDictionary(x => x.Id, x => x.i); return l.OrderByDescending(x => x.id == P.Id).ThenByDescending(x => x.on).ThenBy(x => order.GetValueOrDefault(x.id, 9999)).ThenBy(x => x.name).ToList();
    }
    /// <summary>Who the channel shown reaches: the syndicate's members, or everybody.</summary>
    List<(string id, string name, bool on)> Reach() => _ch == Talk.Syndicate && Syn.Syn != null ? Syn.Mates.Select(m => (m.Id, m.Name, m.Id == P.Id || m.Online)).OrderByDescending(x => x.Item1 == P.Id).ThenByDescending(x => x.Item3).ToList() : Everyone();

    void CommsFill()
    {
        UxIcons2.Add(); bool syn = Syn.Syn != null; if (_ch < 0 || _ch == Talk.Syndicate && !syn) _ch = syn ? Talk.Syndicate : Talk.Everyone;
        if (_ch == Talk.Direct && _dmWith == "") _dmWith = Talk.Lines.LastOrDefault(l => l.Ch == Talk.Direct).With ?? ""; if (_ch == Talk.Direct && _dmWith == "") _dmWith = Everyone().FirstOrDefault(x => x.on && x.id != P.Id).id ?? "";
        var root = Ux.Col(_body, 18); root.CustomMinimumSize = new(0, HubNoKeys); root.SizeFlagsVertical = SizeFlags.ExpandFill;
        // the sub-tabs, whose badge keeps up by itself
        var subs = new LiveCol { Sig = () => $"{_ch}|{Talk.UnreadAll}" }; subs.Fill = v =>
        {
            var tabs = new List<(string, int)>(); var chs = new List<int>(); if (syn) { tabs.Add(("Syndicate", 0)); chs.Add(Talk.Syndicate); } tabs.Add(("Global", 0)); chs.Add(Talk.Everyone); tabs.Add(("Direct", Talk.UnreadAll)); chs.Add(Talk.Direct);
            Ux.SubTabs(v, tabs, chs.IndexOf(_ch), i => { _ch = chs[i]; Comms(); }, 11, true).AddThemeConstantOverride("separation", 8);
        }; root.AddChild(subs);
        var split = Ux.Row(root, 0); split.SizeFlagsVertical = SizeFlags.ExpandFill; split.Alignment = BoxContainer.AlignmentMode.Begin;
        var left = Ux.Col(split, 12); left.SizeFlagsHorizontal = SizeFlags.ExpandFill; split.AddChild(new Control { CustomMinimumSize = new(32, 0) });
        split.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = MouseFilterEnum.Ignore }); split.AddChild(new Control { CustomMinimumSize = new(27, 0) });
        // what was said, kept scrolled to the newest
        int ch = _ch; string with = _dmWith; var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; left.AddChild(sc);
        var log = new LiveCol { Sig = () => $"{Talk.Count}", SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ExpandFill }; log.AddThemeConstantOverride("separation", 12); sc.AddChild(log);
        log.Fill = v =>
        {
            v.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore });
            foreach (var l in Talk.Lines.Where(l => l.Ch == ch && (ch != Talk.Direct || l.With == with)).TakeLast(120)) TalkRow(v, l);
            if (ch == Talk.Direct && with != "") Talk.Unread.Remove(with);
        };
        var vb = sc.GetVScrollBar(); vb.Changed += () => sc.ScrollVertical = (int)vb.MaxValue;
        // the line to say something
        var them = _ch == Talk.Direct ? Everyone().FirstOrDefault(x => x.id == _dmWith) : default; bool can = _ch != Talk.Direct || them.on && them.id != P.Id;
        string hint = _ch == Talk.Syndicate ? $"Message {Syn.Syn!.Name}" : _ch == Talk.Direct ? them.name != null ? $"Message {them.name}" : "Message" : "Message everyone";
        void Send(string t)
        {
            t = t.Trim(); if (t == "" || !can) return; if (_ch == Talk.Syndicate) M.Send(new CSyn("say", "", t)); else if (_ch == Talk.Direct) M.Send(new CTell(_dmWith, t)); else M.Send(new CSay(t));
            _draft = ""; if (_say_ is { } f && IsInstanceValid(f)) { f.Text = ""; f.GrabFocus(); }
        }
        var field = Ux.Field(left, hint, _draft, t => _draft = t, "Send", Send, Ux.Sz.Row, World.MaxChat); field.Editable = can; _say_ = field;
        // who is on the channel
        var side = new LiveCol { Sig = () => string.Join("|", Reach().Select(x => $"{x.id}{x.on}")) + $"|{Talk.Count}|{_dmWith}", CustomMinimumSize = new(260, 0) }; side.AddThemeConstantOverride("separation", 10); split.AddChild(side);
        side.Fill = v =>
        {
            var all = Reach(); Ux.Caps(v, $"Online · {all.Count(x => x.on)} of {all.Count}", 11, Ux.Muted, 0.16f);
            var list = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, SizeFlagsVertical = SizeFlags.ExpandFill }; v.AddChild(list); var lv = Ux.Col(list, 10); lv.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            foreach (var (id, name, on) in all)
            {
                bool me = id == P.Id, chosen = _ch == Talk.Direct && id == _dmWith; var r = Ux.Row(lv, 10); r.CustomMinimumSize = new(0, 30);
                r.AddChild(new Drawn { CustomMinimumSize = new(8, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => d.DrawCircle(new(4, 4), 4, on ? Ux.Good : Ux.Edge) });
                var n = Ux.Text(r, me ? "You" : name, 16, me ? Ux.Light : chosen ? Ux.Light : on ? Ux.Strong : Ux.Faint); n.SizeFlagsHorizontal = SizeFlags.ExpandFill; n.ClipText = true; n.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; n.CustomMinimumSize = new(1, 0);
                int un = Talk.Unread.GetValueOrDefault(id); if (un > 0 && !chosen && _ch == Talk.Direct) { var bd = Ux.Text(r, un.ToString(), 12, Ux.Ink, 700); var sb = new StyleBoxFlat { BgColor = Ux.Info }; sb.ContentMarginLeft = sb.ContentMarginRight = 6; bd.AddThemeStyleboxOverride("normal", sb); bd.SizeFlagsVertical = SizeFlags.ShrinkCenter; }
                if (on && !me) CxBtn(r, "chat", "Direct message", () => CommsTo(id), true, Ux.Well, Ux.Body, 30, 2f);
            }
        };
    }
    LineEdit? _say_;
    /// <summary>One line of the log: the speaker's name right-aligned in their colour, the words, and the time it was sent; or the syndicate's own notice with a pin.</summary>
    void TalkRow(Container v, TalkLine l)
    {
        var r = Ux.Row(v, 14); r.Alignment = BoxContainer.AlignmentMode.Begin;
        if (l.Notice)
        {
            r.AddThemeConstantOverride("separation", 10); Ux.Glyph(r, "pin", 15, Ux.Info, 2); var t = Ux.Text(r, l.Text, 15, Ux.Muted); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.AutowrapMode = TextServer.AutowrapMode.WordSmart; t.CustomMinimumSize = new(1, 0);
            Ux.Text(r, Clock(l.At), 13, Ux.Faint); return;
        }
        var who = Ux.Text(r, l.Mine ? "You" : l.Who, 15, l.Mine ? Ux.Light : NameCol(l.With != "" ? l.With : l.Who), 600); who.CustomMinimumSize = new(110, 0); who.HorizontalAlignment = HorizontalAlignment.Right; who.VerticalAlignment = VerticalAlignment.Top; who.ClipText = true; who.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; who.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        var w = Ux.Text(r, l.Text, 17, TalkText); w.SizeFlagsHorizontal = SizeFlags.ExpandFill; w.AutowrapMode = TextServer.AutowrapMode.WordSmart; w.CustomMinimumSize = new(1, 0); w.VerticalAlignment = VerticalAlignment.Top;
        var tm = Ux.Text(r, Clock(l.At), 13, Ux.Faint); tm.SizeFlagsVertical = SizeFlags.ShrinkBegin; tm.CustomMinimumSize = new(0, 24);
    }
}

/// <summary>A column that fills itself again whenever what it shows has changed (checked five times a second), so a part of a page can keep up without the page being built again: the field being typed in keeps its words and focus.</summary>
public partial class LiveCol : VBoxContainer
{
    public Func<string> Sig = () => ""; public Action<VBoxContainer>? Fill; string _was = "\0"; double _t;
    public override void _Ready() => Again();
    public override void _Process(double d) { if ((_t += d) < 0.2) return; _t = 0; Again(); }
    void Again() { if (Fill == null) return; string s; try { s = Sig(); } catch { return; } if (s == _was) return; _was = s; foreach (var c in GetChildren()) { RemoveChild(c); c.QueueFree(); } Fill?.Invoke(this); }
}
