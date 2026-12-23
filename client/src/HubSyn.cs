using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Syndicate tab: before joining, the invitations and founding one; in one, its emblem and name over three pages, Overview (members, waypoints, bases, sharing), Treasury and Settings (the owner's), and the emblem editor.
/// Every action shows only to somebody who may take it.</summary>
public partial class Ui
{
    /// <summary>The page shown: overview, treasury, settings or emblem.</summary>
    string _synPage = "overview";
    /// <summary>The member action buttons by member id, for the screenshots to open a menu.</summary>
    readonly Dictionary<string, Button> _synMore = new();
    /// <summary>Colours of waypoint pins, by the place of whoever set it in the roster.</summary>
    static readonly Color[] PinCols = { new("7fb8e0"), new("9fd18a"), new("f0a640"), new("c04a8a"), new("5fd0c0"), new("e8c46a"), new("e0605a"), new("b3bfcd") };

    public void Syndicate() => Show("syndicate", "Syndicate", 0, 0, SynFill, SynSig);
    /// <summary>Opens a page of the Syndicate tab.</summary>
    public void SynGo(string page) { _synPage = page; Syndicate(); }
    void SynFill()
    {
        HubBits.Icons(); HubBits.Shut(); _synMore.Clear(); var v = Syn; var y = v.Syn;
        if (_synPage == "emblem") { SynEmblem(); return; }
        if (y == null) { SynNone(v); return; }
        if (_synPage == "settings" && y.Owner != P.Id) _synPage = "overview";
        var page = Ux.Col(_body, 14); page.SizeFlagsVertical = SizeFlags.ExpandFill; SynHead(page, y);
        switch (_synPage) { case "treasury": SynTreasury(page, v, y); break; case "settings": SynSettings(page, v, y); break; default: SynOverview(page, v, y); break; }
    }
    /// <summary>What changes the page: anything shown on it.</summary>
    string SynSig()
    {
        var v = Syn; var y = v.Syn; if (_synPage == "emblem") return $"emblem|{y?.Id}|{World.Can(y ?? new(), P.Id, Perm.Emblem)}"; var s = $"{_synPage}|{string.Join(",", v.Asks.Select(a => a.Id))}|{string.Join(",", v.Starts.Select(a => a.Id))}|{v.ConvoyAsks.Count}"; if (y == null) return s + string.Join(",", W.SynCards().Select(c => c.Id + Emblems.Text(c.Emblem)));
        s += $"|{y.Name}{y.Owner}{y.Heir}{Emblems.Text(y.Emblem)}|{string.Join(",", v.Mates.Select(m => $"{m.Id}{m.Rank}{m.Perms}{string.Join("", m.Roles)}{m.Online}{m.State}{m.Place}{m.Sys}"))}|{string.Join(",", y.Levels.Select(l => l.Key + l.Value))}|{P.SynCrew}";
        if (_synPage == "treasury") return s + $"|{y.Treasury}{y.DayLimit}{y.CoSign}{y.Reserve}{y.Supplies}|{string.Join(",", y.Payouts.Select(a => a.Id))}|{y.Ledger.LastOrDefault()?.Id}|{(int)(W.Now / 3600)}";
        return s + $"|{string.Join(",", y.Pings.Select(g => g.Id))}|{string.Join(",", v.Bases.Select(b => $"{b.Id}{b.Offered}{b.Kwh > 0}{b.Modules}{b.Rigs}"))}|{string.Join(",", y.Offers.Select(o => o.Core))}|{y.Asked.Count}|{(int)(W.Now / 60)}|{W.RoomOf(P).ship != null || W.ShipAt(P) != null}";
    }
    /// <summary>The emblem, name, members and founding day, and the page tabs.</summary>
    void SynHead(Container page, Syndicate y)
    {
        var h = Ux.Row(page, 16); bool may = World.Can(y, P.Id, Perm.Emblem); var t = EmblemArt.Tile(h, () => Syn.Syn?.Emblem, 52, 34);
        if (may) { t.MouseFilter = MouseFilterEnum.Stop; t.MouseDefaultCursorShape = CursorShape.PointingHand; t.TooltipText = "Emblem"; t.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Ux.Clicked?.Invoke(); SynEdit(y.Emblem, _synPage); } }; }
        var n = Ux.Col(h, 1); n.SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Caps(n, y.Name, 20, Ux.Strong, 0.08f); Ux.Text(n, $"{y.Members.Count} member{(y.Members.Count == 1 ? "" : "s")} · since {Ux.Day(y.Founded)}", 14, Ux.Muted);
        Ux.Spring(h); var tabs = new List<(string, int)> { ("Overview", 0), ("Treasury", 0) }; if (y.Owner == P.Id) tabs.Add(("Settings", 0)); string[] ids = { "overview", "treasury", "settings" };
        var st = Ux.SubTabs(h, tabs, Array.IndexOf(ids, _synPage), i => SynGo(ids[i])); st.SizeFlagsVertical = SizeFlags.ShrinkCenter;
    }

    // ---- overview
    void SynOverview(Container page, SynView v, Syndicate y)
    {
        var (a, b) = HubBits.Split(page, 540, 34, 8, 8); bool owner = y.Owner == P.Id; bool reach = W.RoomOf(P).ship != null || W.ShipAt(P) != null;
        SynStarts(a, v); HubBits.Head(a, "Members"); var list = HubBits.Scroll(a, 8);
        foreach (var m in v.Mates) SynMember(list, y, m, owner);
        var foot = Ux.Row(a, 10); if (World.Can(y, P.Id, Perm.Invite)) { Button? inv = null; var who = Seats().Where(s => s.Id != P.Id && y.Members.All(m => m.Id != s.Id) && !y.Asked.Contains(s.Id)).ToList(); inv = HubBits.Big(foot, "Invite", Ux.Kind.Secondary, () => HubBits.Menu(_hub, inv!, who.Select(s => (s.Name, Ux.Body, (Action)(() => M.Send(new CSyn("invite", s.Id))), false)).ToList(), 210, true), who.Count > 0); }
        Ux.Spring(foot); HubBits.Big(foot, "Leave syndicate", Ux.Kind.Danger, () => Confirm("Leave the syndicate?", owner && y.Members.Count > 1 ? "The heir, else the longest-standing Treasurer, becomes the owner." : y.Members.Count == 1 ? "You are its last member: the syndicate ends." : "You can be invited back.", () => M.Send(new CSyn("leave")), Syndicate));
        // waypoints
        var hd = Ux.Row(b, 8); HubBits.Head(hd, "Waypoints"); Ux.Spring(hd); Ux.Text(hd, $"{y.Pings.Count(g => g.Keep)} of {World.WaypointsMost}", 13, Ux.Faint);
        var right = HubBits.Scroll(b, 8);
        foreach (var g in y.Pings.OrderByDescending(g => g.Keep).ThenBy(g => g.Id))
        {
            var box = Ux.Item(right, false, null, null, new(12, 8)); var r = Ux.Row(box, 12); int who = v.Mates.FindIndex(m => m.Name == g.By); Ux.Glyph(r, "pin", 17, PinCols[(who < 0 ? PinCols.Length - 1 : who) % PinCols.Length]);
            var t = HubBits.Lines(r); Ux.Text(t, g.Name, 16, Ux.Strong, 600); string place = g.Place == "" ? W.StarOf(g.Sys).Name : W.NameOf(g.Place); if (place == g.Name) place = W.StarOf(g.Sys).Name; Ux.Text(t, $"{place} · {(g.By == P.Name ? "you" : g.By)}", 13, Ux.Muted);
            if (!g.Keep) Ux.Text(r, Ux.Span(g.Until - W.Now), 14, Ux.Muted);
            bool here = g.Place != "" && g.Sys == W.SysHere; Ux.IconBtn(r, "course", "Set course", () => M.Send(here ? new CShip("target", 0, g.Place) : new CShip("course", 0, g.Sys)), Ux.Kind.Secondary, 34, reach && (here || g.Sys != W.SysHere));
            if (g.By == P.Name || World.Can(y, P.Id, Perm.Marks)) { var del = Ux.IconBtn(r, "trash", "Delete waypoint", () => M.Send(new CSyn("unmark", "", "", g.Id)), Ux.Kind.Danger); }
        }
        // bases
        if (v.Bases.Count > 0) { HubBits.Gap(right, 0); HubBits.Head(right, "Bases"); }
        foreach (var sb in v.Bases.OrderBy(x => x.Offered).ThenBy(x => x.Name))
        {
            var box = Ux.Item(right, false, null, null, new(12, 8)); var r = Ux.Row(box, 12); Ux.Glyph(r, "base", 17, PinCols[1]); var t = HubBits.Lines(r); var nm = Ux.Row(t, 8); Ux.Text(nm, sb.Name, 16, Ux.Strong, 600);
            Ux.Chip(nm, sb.Offered ? "Offered" : "Syndicate", sb.Offered ? Ux.Info : Ux.Amber, 9); string body = sb.Body != "" ? sb.Body : sb.SysName;
            if (sb.Offered)
            {
                double until = y.Offers.FirstOrDefault(o => o.Core == sb.Id)?.Until ?? W.Now; Ux.Text(t, $"{body} · from {sb.FromName} · {Ux.Span(until - W.Now)} left", 13, Ux.Muted);
                if (World.Can(y, P.Id, Perm.Bases)) HubBits.Small(r, "Take in", Ux.Kind.Grad, () => M.Send(new CSyn("takebase", "", "", sb.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                if (World.Can(y, P.Id, Perm.Bases) || sb.From == P.Id) HubBits.Small(r, "Refuse", Ux.Kind.Danger, () => M.Send(new CSyn("nobase", "", "", sb.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            }
            else
            {
                Ux.Text(t, $"{body} · {sb.Rigs} extractor{(sb.Rigs == 1 ? "" : "s")}, {sb.Modules} module{(sb.Modules == 1 ? "" : "s")}", 13, Ux.Muted); Ux.Text(r, sb.Kwh > 0 ? "running" : "stopped", 14, sb.Kwh > 0 ? Ux.Good : Ux.Faint);
                if (World.Can(y, P.Id, Perm.BaseOut)) { Button? more = null; more = Ux.IconBtn(r, "more", "Give out", () => HubBits.Menu(_hub, more!, v.Mates.Select(m => ($"Give to {(m.Id == P.Id ? "you" : m.Name)}", Ux.Body, (Action)(() => M.Send(new CSyn("baseout", m.Id, "", sb.Id))), false)).ToList())); }
            }
        }
        // sharing
        HubBits.Gap(b, 0); HubBits.Head(b, "Sharing"); var sh = Ux.Row(b, 24);
        Ux.Toggle(sh, "Members may board my ships", P.SynCrew, on => M.Send(new CSyn("share", "", "", on ? 1 : 0)));
        var mine = W.Modules.Where(m => m.Kind == "core" && m.Owner == P.Id).ToList(); var offered = v.Bases.Where(x => x.Offered && x.From == P.Id).ToList();
        var off = Ux.Toggle(sh, "Offer my base", offered.Count > 0, on => { if (on) foreach (var c in mine) M.Send(new CSyn("hand", "", "", c.Id)); else foreach (var o in offered) M.Send(new CSyn("nobase", "", "", o.Id)); });
        if (mine.Count == 0 && offered.Count == 0) { off.Disabled = true; off.Modulate = new(1, 1, 1, 0.45f); }
        HubKeys((Pad.On ? Binds.Label("map_s") : Binds.Label("map"), "set a waypoint on the map"));
    }
    /// <summary>A member's row: online dot, name and chips, where they are, and a course and the actions this player may take on them.</summary>
    void SynMember(Container list, Syndicate y, Mate m, bool owner)
    {
        bool self = m.Id == P.Id; var box = Ux.Item(list, false, null, null, new(14, 10)); var r = Ux.Row(box, 14); HubBits.Dot(r, m.Online);
        var t = HubBits.Lines(r); var nm = Ux.Row(t, 8); Ux.Text(nm, self ? "You" : m.Name, 17, self ? Ux.Light : m.Online ? Ux.Strong : Ux.Sub, 600);
        if (y.Owner == m.Id) Ux.Chip(nm, "Owner", Ux.Light, 9); if (m.Roles.Contains("treasurer")) Ux.Chip(nm, "Treasurer", Ux.Info, 9); if (y.Heir == m.Id) { var hc = Ux.Chip(nm, "Heir", Ux.Sub, 9); ((StyleBoxFlat)hc.GetThemeStylebox("normal")).BorderColor = Ux.Edge; }
        string icon = !m.Online ? "station" : m.State is MateState.Flying or MateState.Cruising or MateState.Jumping or MateState.Docked or MateState.Landed ? "ship" : m.State == MateState.Ground ? "base" : "station";
        Ux.IconText(t, icon, SynWhere(m), 14, Ux.Muted, 13, 6);
        if (self) return;
        var acts = Ux.Row(r, 6); if (m.Online && m.State != MateState.Jumping) Ux.IconBtn(acts, "course", "Set course", () => M.Send(new CSyn("course", m.Id)), Ux.Kind.Secondary, 34, W.RoomOf(P).ship != null || W.ShipAt(P) != null);
        var items = SynMemberMenu(y, m, owner); if (items.Count == 0) return; Button? more = null; more = Ux.IconBtn(acts, "more", "Member actions", () => HubBits.Menu(_hub, more!, SynMemberMenu(y, m, owner))); _synMore[m.Id] = more;
    }
    /// <summary>What this player may do to a member: roles, heir and the owner's place for the owner; removing for whoever the settings let.</summary>
    List<(string, Color, Action, bool)> SynMemberMenu(Syndicate y, Mate m, bool owner)
    {
        var l = new List<(string, Color, Action, bool)>(); if (m.Id == y.Owner) return l; bool tr = m.Roles.Contains("treasurer");
        if (owner)
        {
            l.Add((tr ? "No longer Treasurer" : "Make Treasurer", Ux.Body, () => M.Send(new CSyn("role", m.Id, "treasurer", tr ? 0 : 1)), false));
            if (y.Heir != m.Id) l.Add(("Name as heir", Ux.Body, () => M.Send(new CSyn("heir", m.Id)), false));
            l.Add(("Hand over ownership", Ux.Body, () => Confirm("Hand over ownership?", $"{m.Name} becomes the owner. You stay a member.", () => M.Send(new CSyn("owner", m.Id)), Syndicate), false));
        }
        if (World.Can(y, P.Id, Perm.Remove) && (m.Roles.Count == 0 || owner)) l.Add(("Remove from syndicate", Ux.Bad, () => Confirm("Remove from the syndicate?", $"{m.Name} will no longer see the roster or the channel.", () => M.Send(new CSyn("remove", m.Id)), Syndicate), l.Count > 0));
        return l;
    }
    /// <summary>Opens a member's action menu, as if its button were pressed (for the screenshots).</summary>
    public void SynMenuFor(string id) { if (_synMore.TryGetValue(id, out var b) && IsInstanceValid(b)) b.EmitSignal(BaseButton.SignalName.Pressed); }
    /// <summary>Where a member is, as the network knows it: "Flying near Narothane Exchange", "Last seen at Talonith Exchange · 2 days ago".</summary>
    string SynWhere(Mate m)
    {
        if (!m.Online || m.State == 0) { var q = W.Who(m.Id); string ago = q != null && q.Left != -1 && !q.Online ? $" · {Ux.Ago(W.Now - q.Left)}" : ""; return m.Place == "" ? (ago == "" ? "Away" : "Away" + ago) : $"Last seen at {m.Place}{ago}"; }
        var s = MateState.Say(m.State); s = char.ToUpper(s[0]) + s[1..]; return $"{s} {m.Place}{(m.State != MateState.Jumping && m.Sys != "" && m.Sys != W.SysHere ? $", {m.SysName}" : "")}";
    }
    /// <summary>Stations a new player may still have the tow let them go at, beside a member: once, early.</summary>
    void SynStarts(Container a, SynView v)
    {
        if (v.Starts.Count == 0) return; HubBits.Head(a, "Where to start");
        foreach (var s in v.Starts) { var box = Ux.Item(a, false, null, null, new(14, 10)); var r = Ux.Row(box, 14); var t = HubBits.Lines(r); Ux.Text(t, s.Name, 16, Ux.Strong, 600); Ux.Text(t, s.By, 13, Ux.Muted); HubBits.Small(r, "Start there", Ux.Kind.Grad, () => Confirm("Start there?", $"The tow lets you go short of {s.Name}. You can choose this only once.", () => M.Send(new CSyn("start", s.Id)), Syndicate)).SizeFlagsVertical = SizeFlags.ShrinkCenter; }
        HubBits.Gap(a, 6);
    }

    // ---- not in a syndicate
    /// <summary>The emblem a new syndicate is founded with, if the player made one; else the one its name gives.</summary>
    Emblem? _foundEmblem;
    /// <summary>Sets the name typed for a new syndicate (for the screenshots).</summary>
    public string FoundName { set => _synName = value; }
    void SynNone(SynView v)
    {
        var (a, b) = HubBits.Split(_body, 560, 34, 10, 12);
        Ux.Caps(a, "No syndicate", 20, Ux.Strong, 0.08f).CustomMinimumSize = new(0, 30); SynStarts(a, v);
        if (v.Asks.Count > 0) HubBits.Head(a, "Invitations"); var list = HubBits.Scroll(a, 10);
        foreach (var ask in v.Asks)
        {
            var box = Ux.Item(list, false, null, null, new(14, 12)); ((CutBox)box.GetThemeStylebox("panel")).Fill = Ux.A(Colors.White, 0.03f); ((CutBox)box.GetThemeStylebox("panel")).Edge = Ux.Line; var r = Ux.Row(box, 14);
            var em = ask.Emblem is { Layers.Count: > 0 } ae ? ae : EmblemArt.Of(W, null, ask.Id, ask.Name); EmblemArt.Tile(r, () => em, 56, 44);
            var t = HubBits.Lines(r, 1); Ux.Caps(t, ask.Name, 14, Ux.Strong, 0.06f); if (ask.Members > 0) Ux.Text(t, $"{ask.Members} member{(ask.Members == 1 ? "" : "s")} · since {Ux.Day(ask.Founded)}", 14, Ux.Muted); if (ask.By != "") Ux.Text(t, $"Invited by {ask.By}", 13, Ux.Faint);
            HubBits.Small(r, "Join", Ux.Kind.Grad, () => M.Send(new CSyn("accept", ask.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter; HubBits.Small(r, "Decline", Ux.Kind.Danger, () => M.Send(new CSyn("decline", ask.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        HubBits.Head(b, "Found a syndicate"); var row = Ux.Row(b, 16); EmblemArt.Tile(row, () => _foundEmblem ?? Emblems.Default(World.SynName(_synName)), 96, 76, true);
        var c = Ux.Col(row, 8); c.SizeFlagsHorizontal = SizeFlags.ExpandFill; var f = Ux.Field(c, "Name", _synName, t => _synName = t, "", t => SynFound(), 16, 32);
        HubBits.Big(c, "Edit emblem", Ux.Kind.Secondary, () => SynEdit(_foundEmblem ?? Emblems.Default(World.SynName(_synName)), "found")).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        HubBits.Fill(b); HubBits.Big(b, "Found", Ux.Kind.Grad, SynFound).SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }
    /// <summary>Founds the syndicate under the name typed, with the emblem made for it if one was.</summary>
    void SynFound()
    {
        var name = World.SynName(_synName); if (name.Length < 2) { M.Hud.Msg("A syndicate needs a name"); return; } M.Send(new CSyn("found", "", name));
        if (_foundEmblem != null && Emblems.Check(_foundEmblem) == null && Emblems.Text(_foundEmblem) != Emblems.Text(Emblems.Default(name))) M.Send(new CSyn("emblem", "", Emblems.Text(_foundEmblem))); _foundEmblem = null; _synPage = "overview";
    }
}
