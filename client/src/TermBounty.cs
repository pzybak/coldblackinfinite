using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The contracts terminal's bounty pages at a lawful power's station (sim/Bounties.cs). Bounties (mockup TermBounty): what is yours to collect here, the wanted with the power's own warrants and players' private bounties, the standing bounties on pirates and scavengers,
/// and the chosen target: the crime, where the power's stations last read the transponder, where taking them is lawful, and a course there. Post a Bounty (mockup TermPostBounty): find a player (never where they are, only whether they are on),
/// choose the sum, see the fee, how long it runs and what comes back unclaimed, and post it. Crew and syndicate mates are left out, as the sim refuses them.</summary>
public partial class Ui
{
    static readonly int[] BountySteps = { 2000, 5000, 10000, 25000 };
    /// <summary>The target chosen on the Bounties tab, the player chosen on Post a Bounty, the sum chosen there (an index into <see cref="BountySteps"/>), and the words in its search field.</summary>
    internal string _bounty = "", _postFor = "", _postFind = ""; internal int _postStep;
    static readonly Color Private = new("ffb27a");

    public void BountyBoard() => Term("bounties", "Contracts", () =>
    {
        var fac = Civ.Of(W.FactionAt(Sid)); var f = fac.Name; bool wanted = W.Wanted(P, f); var (a, b) = HubBits.Split(_body, 560, 32, 10, 14);
        var mine = P.Rewards.Where(c => c.Faction == f).ToList(); if (mine.Count > 0)
        {
            var r = TermBits.Banner(a, Ux.Good, $"Yours to collect · {mine.Count} kill{(mine.Count == 1 ? "" : "s")}");
            TermBits.Side(TermBits.Pay(r, "Collect", mine.Sum(c => c.Amount), Ux.Kind.Grad, () => M.Send(new CTrade("bounties")), !wanted, $"{fac.Short} pays no bounties to the wanted")); HubBits.Gap(a, 4);
        }
        HubBits.Head(a, "Wanted"); var list = W.Bounties.Where(x => x.Faction == f && x.Amount > 0).OrderByDescending(x => x.Amount).ToList(); if (list.All(x => x.Id != _bounty)) _bounty = list.FirstOrDefault()?.Id ?? "";
        Control? chosen = null; var col = Kept(HubBits.Scroll(a, 10, true), "bounties", () => chosen); if (list.Count == 0) Ux.Text(col, "Nobody.", 16, Ux.Muted);
        foreach (var x in list)
        {
            bool on = x.Id == _bounty; string id = x.Id; var card = TermBits.Card(col, on ? TermBits.Look.Lit : TermBits.Look.Plain, () => { _bounty = id; Refill(); }, new(16, 13)); if (on) chosen = card;
            var r = Ux.Row(card, 14); Ux.Glyph(r, "target", 22, x.Warrant ? Ux.Bad : Private, 1.8f).SizeFlagsVertical = SizeFlags.ShrinkCenter; var v = HubBits.Lines(r, 2);
            Ux.Text(v, x.Name, 17, x.Target == P.Id ? Ux.Bad : on ? Ux.Light : Ux.Strong); Ux.Text(v, x.Warrant ? "Warrant" : $"Private · {Ux.Span(x.Until - W.Now)} left", 13, Ux.Faint); Ux.Money(r, x.Amount, 18, TermBits.Row, 600, "", 14, 5).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        var std = Ux.Row(a, 22); foreach (var (n, v) in new[] { ("Any pirate ship", World.PirateBounty), ("Any scavenger", World.ScavBounty) }) { var r = Ux.Row(std, 5); Ux.Text(r, n, 14, Ux.Muted); Ux.Money(r, v, 14, TermBits.Row, 600, "", 11, 2); }
        // the target chosen
        if (list.FirstOrDefault(x => x.Id == _bounty) is not { } t) return;
        var hd = Ux.Col(b, 2); Ux.Caps(hd, t.Warrant ? "Warrant" : "Private", 10, t.Warrant ? Ux.Bad : Private, 0.16f); Ux.Caps(hd, t.Name, 22, Ux.Strong, 0.06f);
        var rows = Ux.Col(b, 0); var seen = W.Spots.GetValueOrDefault(t.Target + "|" + f);
        if (t.Warrant) TermBits.Line(rows, "Crime", Cap(t.Why), null, 16, 7); else TermBits.Line(rows, "Posted by", t.By == P.Id ? "you" : "a private client", null, 16, 7);
        TermBits.Line(rows, "Last seen", seen != null ? $"{W.StarOf(seen.Star).Name} · {Ux.Ago(W.Now - seen.At)}" : "Not lately", seen != null ? null : Ux.Muted, 16, 7);
        TermBits.Line(rows, "Lawful to take", t.Warrant ? $"in {Power(fac)} space" : "outside lawful space", null, 16, 7);
        HubBits.Fill(b); var ship = W.Mine(P); bool reach = W.RoomOf(P).ship != null || W.ShipAt(P) != null; bool far = seen != null && seen.Star != W.SysHere;
        TermBits.Pay(b, ship?.JumpDest == seen?.Star && far ? "Course set" : "Course to last seen", -1, Ux.Kind.Grad, () => M.Send(new CShip("course", 0, seen!.Star)), far && reach && ship?.JumpDest != seen!.Star, seen == null ? "Not seen lately" : !far ? "Last seen in this system" : "Your ship is not here");
    }, () => BoardSig() + W.Bounties.Count + string.Join(",", W.Bounties.Select(x => x.Amount)) + W.Spots.Count + _bounty + (W.Mine(P)?.JumpDest ?? ""), BoardTabs(1));

    public void PostBounty() => Term("postbounty", "Contracts", () =>
    {
        var fac = Civ.Of(W.FactionAt(Sid)); bool wanted = W.Wanted(P, fac.Name); var (a, b) = HubBits.Split(_body, 520, 32, 10, 14);
        var others = W.Players.Where(q => q.Id != P.Id && !P.Crew.Contains(q.Id) && !q.Crew.Contains(P.Id) && !W.Mates(P.Id, q.Id)).OrderBy(q => q.Name, StringComparer.OrdinalIgnoreCase).ToList(); if (others.All(q => q.Id != _postFor)) _postFor = others.FirstOrDefault()?.Id ?? "";
        var cards = new List<(Control c, string name)>(); void Filter() { foreach (var (c, n) in cards) c.Visible = _postFind == "" || n.Contains(_postFind.Trim(), StringComparison.OrdinalIgnoreCase); }
        Find(a, "Find a player", _postFind, s => { _postFind = s; Filter(); });
        Control? chosen = null; var col = Kept(HubBits.Scroll(a, 10, true), "postbounty", () => chosen); if (others.Count == 0) Ux.Text(col, "Nobody else.", 16, Ux.Muted);
        foreach (var q in others)
        {
            bool on = q.Id == _postFor, have = W.Bounties.Any(x => x.By == P.Id && x.Target == q.Id); string id = q.Id; var card = TermBits.Card(col, on ? TermBits.Look.Lit : TermBits.Look.Plain, () => { _postFor = id; Refill(); }, new(16, 12)); if (on) chosen = card; cards.Add((card, q.Name));
            var r = Ux.Row(card, 14); var dot = new Drawn { CustomMinimumSize = new(8, 8), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => d.DrawCircle(new(4, 4), 4, q.Online ? Ux.Good : Ux.Edge) }; r.AddChild(dot);
            var v = HubBits.Lines(r, 2); Ux.Text(v, q.Name, 17, on ? Ux.Light : Ux.Strong); Ux.Text(v, q.Online ? "online" : "offline", 13, Ux.Faint); if (have) Ux.Text(r, "your bounty stands", 13, Ux.Muted).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        Filter(); if (W.Who(_postFor) is not { } p) return;
        Ux.Caps(b, p.Name, 22, Ux.Strong, 0.06f); HubBits.Head(b, "Bounty"); _postStep = Math.Clamp(_postStep, 0, BountySteps.Length - 1);
        var seg = Ux.Row(b, 6); for (int i = 0; i < BountySteps.Length; i++) { int k = i; Step(seg, Ux.Cr(BountySteps[i]), i == _postStep, () => { _postStep = k; Refill(); }); }
        int n = BountySteps[_postStep], fee = World.Fee(n), cost = n + fee; var rows = Ux.Col(b, 0);
        TermBits.LineMoney(rows, $"{Power(fac)} fee, not refunded", fee); TermBits.Line(rows, "Runs for", $"{World.BountyFor / 86400:0} days", null, 16, 7); TermBits.Line(rows, "Unclaimed, you get back", $"{World.BountyRefund * 100:0}%", null, 16, 7);
        bool stands = W.Bounties.Any(x => x.By == P.Id && x.Target == p.Id); string? no = stands ? $"You already have a bounty on {p.Name}" : wanted ? $"{fac.Name} takes no bounties from the wanted" : W.Bounties.Count(x => x.By == P.Id) >= World.PostsMost ? $"{World.PostsMost} bounties at a time" : P.Credits < cost ? "Not enough credits" : null;
        HubBits.Fill(b); string pid = p.Id; TermBits.Pay(b, "Post", cost, Ux.Kind.Grad, () => M.Send(new CTrade("bounty", pid, n)), no == null, no ?? "");
    }, () => BoardSig() + W.Bounties.Count + W.Players.Count + string.Join(",", W.Players.Select(q => q.Online ? 1 : 0)) + _postFor + _postStep, BoardTabs(2));

    /// <summary>A power's short name as a word before another ("Halcyon fee", "Authority space").</summary>
    static string Power(FactionDef f) => f.Short.StartsWith("the ") ? Cap(f.Short[4..]) : f.Short;
    /// <summary>A search field in a sunken cut box with the magnifier before it; changed runs as the words change, and the field keeps its words when the page refills.</summary>
    static LineEdit Find(Container p, string hint, string text, Action<string> changed)
    {
        var pc = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; pc.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.Inset, Edge = Ux.Edge, ContentMarginLeft = 14, ContentMarginRight = 14 }); p.AddChild(pc);
        var r = Ux.Row(pc, 10); Ux.Glyph(r, "search", 15, Ux.Muted, 2).SizeFlagsVertical = SizeFlags.ShrinkCenter; var e = new LineEdit { Text = text, PlaceholderText = hint, SizeFlagsHorizontal = SizeFlags.ExpandFill, Flat = true, CaretBlink = true };
        e.AddThemeFontOverride("font", Ux.Reg); e.AddThemeFontSizeOverride("font_size", 15); e.AddThemeColorOverride("font_color", Ux.Strong); e.AddThemeColorOverride("font_placeholder_color", Ux.Muted); e.AddThemeColorOverride("caret_color", Ux.Light);
        var none = new StyleBoxEmpty { ContentMarginTop = 9, ContentMarginBottom = 9 }; foreach (var s in new[] { "normal", "focus", "read_only" }) e.AddThemeStyleboxOverride(s, none); r.AddChild(e); e.TextChanged += t => changed(t); return e;
    }
    /// <summary>One of a row of sums to choose from: Titillium, the chosen one lit amber.</summary>
    static Button Step(Container p, string text, bool on, Action pick)
    {
        var b = new Button { Text = text, SizeFlagsHorizontal = SizeFlags.ExpandFill, FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }; b.AddThemeFontOverride("font", Ux.Semi); b.AddThemeFontSizeOverride("font_size", 17);
        CutBox S(Color fill, Color edge) => new() { Fill = fill, Edge = edge, ContentMarginTop = 12, ContentMarginBottom = 12, ContentMarginLeft = 6, ContentMarginRight = 6 };
        var lit = S(Ux.A(Ux.Amber, 0.14f), Ux.A(Ux.Amber, 0.55f)); var off = S(Ux.Seg, Colors.Transparent); foreach (var s in new[] { "normal", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, on ? lit : off); b.AddThemeStyleboxOverride("focus", S(Colors.Transparent, Ux.A(Ux.Light, 0.6f))); b.AddThemeStyleboxOverride("hover", on ? lit : S(new("1b2430"), Colors.Transparent));
        foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, on ? Ux.Light : new Color("c9d3de")); b.Pressed += () => { Ux.Clicked?.Invoke(); pick(); }; p.AddChild(b); return b;
    }
}
