using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The syndicate page: the roster with where everybody is, invitations, ranks, sharing ships and bases, a course to a member, a new player's start beside a member, the convoy, and the crew's shares of what the ship earns.</summary>
public partial class Ui
{
    string _synName = ""; bool _sayToSyn;
    SynView Syn => W.SynFor(P);
    /// <summary>Opens the chat line for the syndicate's own channel.</summary>
    public void SynChat() { if (Syn.Syn == null) { M.Hud.Msg("You are not in a syndicate"); return; } Chat(); _sayToSyn = true; _say.PlaceholderText = $"Say something on the {Syn.Syn.Name} channel"; }
    void SendSay(string t) { if (t.Trim() == "") return; if (_sayToSyn) M.Send(new CSyn("say", "", t.Trim())); else M.Send(new CSay(t.Trim())); }
    static string Where(Mate m) => m.State == 0 ? (m.Place == "" ? "" : $"last seen at {m.Place}") : $"{MateState.Say(m.State)} {m.Place}{(m.State == MateState.Jumping ? "" : $", {m.SysName}")}";

    public void Syndicate() => Show("syndicate", Syn.Syn?.Name ?? "Syndicate", 980, 600, () =>
    {
        var v = Syn; var y = v.Syn; var me = y?.Members.FirstOrDefault(m => m.Id == P.Id); int rank = me?.Rank ?? -1;
        foreach (var a in v.Asks) { var r = Row(); L(r, $"{a.By} invites you to join {a.Name}", Amber, 16, true); B(r, "Join", () => M.Send(new CSyn("accept", a.Id)), y == null, 90); B(r, "Decline", () => M.Send(new CSyn("decline", a.Id)), true, 90); }
        if (v.Starts.Count > 0) { Head("Where to start"); Para(_body, "Your tow has not let you go yet. It can be re-routed to a station where somebody from the syndicate is, and your loan is held there instead.", Dim); foreach (var s in v.Starts) { var r = Row(); L(r, $"{s.Name}, where {s.By} is", Ink, 15, true); B(r, "Start there", () => Confirm("Start there?", $"The tow lets you go short of {s.Name}. You can choose this only once.", () => M.Send(new CSyn("start", s.Id)), Syndicate), true, 130); } }
        if (y == null)
        {
            Para(_body, "A syndicate is a lasting group: its members see where each other are, talk on their own channel, mark places on each other's charts, and may share ships and bases.", Dim); var r = Row(); var f = Field(r, "Name", _synName, t => _synName = t, 320, 32); f.TextSubmitted += t => M.Send(new CSyn("found", "", t)); B(r, "Found a syndicate", () => M.Send(new CSyn("found", "", _synName)), true, 190);
        }
        else
        {
            Para(_body, $"You are its {Rank.Name(rank)}. Founded {(W.Now - y.Founded) / 3600:0} h ago. {y.Members.Count} member{(y.Members.Count == 1 ? "" : "s")}.", Dim);
            Head("Roster"); foreach (var m in v.Mates)
            {
                var r = Row(); var dot = new ColorRect { Color = m.Online ? Green : new Color(Dim, 0.6f), CustomMinimumSize = new(8, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter }; r.AddChild(dot); bool self = m.Id == P.Id;
                L(r, m.Name + (self ? " (you)" : ""), self ? Amber : Ink, 16, false, 170); L(r, Rank.Name(m.Rank), Dim, 13, false, 70); L(r, Where(m) + (m.Lets ? ". Lets the syndicate aboard" : ""), Dim, 13, true); if (self) continue;
                B(r, "Course", () => M.Send(new CSyn("course", m.Id)), m.State != MateState.Jumping, 80);
                if (rank == Rank.Founder) B(r, m.Rank == Rank.Officer ? "Make member" : "Make officer", () => M.Send(new CSyn("rank", m.Id, "", m.Rank == Rank.Officer ? Rank.Member : Rank.Officer)), true, 130);
                if (rank > m.Rank && rank >= Rank.Officer) B(r, "Remove", () => Confirm("Remove from the syndicate?", $"{m.Name} will no longer see the roster or the channel.", () => M.Send(new CSyn("remove", m.Id)), Syndicate), true, 80);
            }
            if (y.Pings.Count > 0) { Head("Marked on the chart"); foreach (var g in y.Pings) L(_body, $"{g.Name}{(g.Place == "" ? "" : $", {W.StarOf(g.Sys).Name}")}, by {g.By}, {Math.Max(0, (g.Until - W.Now) / 60):0} min left", Ink, 14); }
            if (rank >= Rank.Officer) { var others = Seats().Where(s => s.Id != P.Id && y.Members.All(m => m.Id != s.Id)).ToList(); if (others.Count > 0) { Head("Invite"); var r = Row(); foreach (var s in others.Take(8)) B(r, y.Asked.Contains(s.Id) ? $"{s.Name}: asked" : s.Name, () => M.Send(new CSyn("invite", s.Id)), !y.Asked.Contains(s.Id)); } }
            Head("Sharing"); Tick(_body, "Members may come aboard and use my ships, rovers and machines, and build at my bases", P.SynCrew, on => M.Send(new CSyn("share", "", "", on ? 1 : 0)));
        }
        ConvoyPart(v); SharesPart(); Space(6);
        if (y != null) B((Container)_foot, "Leave the syndicate", () => Confirm("Leave the syndicate?", rank == Rank.Founder && y.Members.Count > 1 ? "The longest-standing officer becomes the founder." : "You can be invited back.", () => M.Send(new CSyn("leave")), Syndicate), true, 200);
        Done(); Keys_("Mark a place for the syndicate from the map or the star chart");
    }, () => { var v = Syn; return $"{v.Syn?.Name}|{string.Join(",", v.Mates.Select(m => $"{m.Id}{m.Rank}{m.Online}{m.State}{m.Place}{m.Lets}"))}|{v.Asks.Count}{v.Starts.Count}{v.Syn?.Pings.Count}{v.Syn?.Asked.Count}|{v.Convoy?.Ships.Count}{v.Convoy?.Held}{v.ConvoyAsks.Count}|{P.SynCrew}|{(int)(W.Now / 60)}|{string.Join(",", W.Mine(P)?.Hands ?? new())}{string.Join(",", W.Mine(P)?.Shares.Select(x => x.Key + x.Value) ?? Array.Empty<string>())}"; });

    void ConvoyPart(SynView v)
    {
        var mine = W.Mine(P); var cv = v.Convoy; Head("Convoy");
        foreach (var a in v.ConvoyAsks) { var r = Row(); L(r, $"{a.Name} asks you to bring your ship into their convoy", Amber, 15, true); B(r, "Join", () => M.Send(new CSyn("cjoin", a.Id)), cv == null && mine != null, 90); B(r, "Decline", () => M.Send(new CSyn("cdecline", a.Id)), true, 90); }
        if (cv == null) { Para(_body, "Ships in a convoy jump together: the leader's jump course is everybody's, planned for the shortest reach and the smallest tank, and they come out side by side.", Dim); B(_body, "Form a convoy, my ship leading", () => M.Send(new CSyn("convoy")), mine != null).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; return; }
        bool lead = cv.Lead == P.Id; var dest = W.LeadOf(cv) is { JumpDest.Length: > 0 } ls ? W.Stars.Get(ls.JumpDest)?.Name : null;
        Para(_body, $"{(lead ? "You lead" : $"Led by {W.Who(cv.Lead)?.Name ?? "?"}")}. {(dest == null ? "No course set yet." : $"Bound for {dest}.")}{(cv.Count >= 0 ? $" Jumping in {Math.Ceiling(cv.Count):0}." : cv.Held != "" ? $" Holding: {cv.Held}." : "")}", Ink, 15);
        for (int i = 0; i < cv.Ships.Count; i++) { var id = cv.Ships[i]; var s = W.Ship_(id); var r = Row(); L(r, $"{i + 1}.", Dim, 14, false, 30); L(r, s == null ? "a ship out of sight" : $"{W.Who(s.Owner)?.Name}'s {s.Name}", Ink, 15, true); if (s != null) L(r, s.Jumping == 1 ? s.JumpT >= JumpDrive.Charge ? "charged" : "charging" : s.Jumping == 2 ? "between the stars" : "", Dim, 13, false, 120); if (lead && i > 0) B(r, "Drop", () => M.Send(new CSyn("cdrop", id)), true, 70); }
        if (lead) { var mates = v.Mates.Where(m => m.Id != P.Id && !cv.Asked.Contains(m.Id)).Select(m => (m.Id, m.Name)).Concat(Seats().Where(s => P.Crew.Contains(s.Id)).Select(s => (s.Id, s.Name))).DistinctBy(x => x.Id).Where(x => W.Who(x.Id) is not { } q || W.Mine(q) is not { } qs || !cv.Ships.Contains(qs.Id)).Take(8).ToList(); if (mates.Count > 0) { var r = Row(); L(r, "Ask", Dim, 14); foreach (var (id, n) in mates) B(r, n, () => M.Send(new CSyn("cinvite", id))); } }
        B(_body, "Leave the convoy", () => M.Send(new CSyn("cleave")), true).SizeFlagsHorizontal = SizeFlags.ShrinkBegin; Para(_body, $"In the pilot seat, {Binds.Label("followauto")} keeps formation on the leader and {Binds.Label("jumpauto")} flies the course with the others.", Dim, 13);
    }
    /// <summary>The crew of the ship's trip and their shares of what she earns, which the owner sets.</summary>
    void SharesPart()
    {
        var s = W.Mine(P); if (s == null) return; var who = s.Hands.Select(id => W.Who(id)).Where(q => q != null).ToList(); Head($"Crew shares, {s.Name}");
        if (who.Count == 0) { Para(_body, "Nobody else aboard. Contract pay and sales from the hold are split among the crew aboard, by the shares you set here.", Dim); return; }
        int all = (s.Shares.GetValueOrDefault(P.Id, 1)) + who.Sum(q => s.Shares.GetValueOrDefault(q!.Id, 1));
        foreach (var q in who.Prepend(P)) { var id = q!.Id; int n = Math.Clamp(s.Shares.GetValueOrDefault(id, 1), 0, World.MostShare); var r = Row(); L(r, q == P ? $"{q.Name} (you)" : q.Name, Ink, 15, true); L(r, all > 0 ? $"{n * 100 / all}%" : "", Dim, 14, false, 60); B(r, "-", () => M.Send(new CSyn("pay", id, "", n - 1)), n > 0, 40); L(r, $"{n}", Amber, 16, false, 30).HorizontalAlignment = HorizontalAlignment.Center; B(r, "+", () => M.Send(new CSyn("pay", id, "", n + 1)), n < World.MostShare, 40); }
    }
    /// <summary>A button that marks a place (or a star) on every member's chart.</summary>
    void PingButton(Container r, string id) { if (Syn.Syn != null) B(r, "Mark for the syndicate", () => { M.Send(new CSyn("ping", id)); M.Hud.Msg("Marked for the syndicate"); }, true, 200); }
}
