using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The bounty board, on the contracts terminal of a lawful power's station (<c>sim/Bounties.cs</c>): bounties earned and waiting to be collected here, the bounties the power pays out (its own on the wanted, and those players posted with it), each with where its stations last read the target's transponder,
/// the standing bounties on pirates, and posting a bounty on another player with the money held by the power.</summary>
public partial class Ui
{
    static readonly int[] BountySteps = { 2000, 5000, 10000, 25000 };
    /// <summary>A line on the contracts page that opens the board, where there is one.</summary>
    void BountyLink() { if (Civ.Of(W.FactionAt(Sid)).Lawful) B((Container)_foot, P.Rewards.Any(c => c.Faction == W.FactionAt(Sid)) ? "Bounty board (to collect)" : "Bounty board", BountyBoard, true, 220); }
    public void BountyBoard() => Show("bounties", $"Bounty board, {W.Site(Sid)!.Name}", 1100, 720, () =>
    {
        var fac = Civ.Of(W.FactionAt(Sid)); if (!fac.Lawful) { Para(_body, "No bounty board here: no law answers for this station.", Ink, 15); Done(); return; } var f = fac.Name; bool wanted = W.Wanted(P, f);
        var top = Row(); L(top, $"{f} bounty board", Amber, 18, true); L(top, Cr(P.Credits), Amber, 18); B(top, "Contracts", Board, true, 130);
        Head("Yours to collect"); var mine = P.Rewards.Where(c => c.Faction == f).ToList(); var elsewhere = P.Rewards.Where(c => c.Faction != f).ToList();
        if (mine.Count == 0) Para(_body, "Nothing to collect here.", Dim, 14);
        foreach (var c in mine) { var r = Row(); L(r, $"For {c.Why}", Ink, 14, true); L(r, $"{World.Left(World.ClaimKeep - (W.Now - c.At))} to collect", Dim, 13, false, 150); L(r, Cr(c.Amount), Amber, 15, false, 100); }
        if (mine.Count > 0) { var r = Row(); if (wanted) L(r, $"{fac.Short} pays no bounties to the wanted. Pay your fines at a credit office first.", Red, 14, true); else L(r, "", null, 14, true); B(r, $"Collect {Cr(mine.Sum(c => c.Amount))}", () => M.Send(new CTrade("bounties")), !wanted, 220); }
        if (elsewhere.Count > 0) Para(_body, "Collected elsewhere: " + string.Join(", ", elsewhere.GroupBy(c => c.Faction).Select(g => $"{Cr(g.Sum(c => c.Amount))} at {Civ.Of(g.Key).Short} stations")) + ".", Dim, 13);
        Head("Wanted"); var list = W.Bounties.Where(b => b.Faction == f && b.Amount > 0).OrderByDescending(b => b.Amount).ToList();
        if (list.Count == 0) Para(_body, $"{fac.Short} has no price on anybody.", Dim, 14);
        foreach (var b in list)
        {
            var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v); bool me = b.Target == P.Id;
            L(v, b.Name + (me ? "  (you)" : b.By == P.Id ? "  (posted by you)" : ""), me ? Red : Ink, 17, true);
            L(v, (b.Warrant ? $"{char.ToUpper(fac.Short[0])}{fac.Short[1..]}'s own, on a warrant for {b.Why}. Stands while the warrant does. Lawful to take in {fac.Short}'s space." : $"Posted by a private client. Runs {World.Left(b.Until - W.Now)} more.") + " Paid for destroying the ship" + (b.Warrant ? ", or disabling her for the police to take in." : "."), Dim, 12);
            L(v, W.Spots.TryGetValue(b.Target + "|" + f, out var sp) ? $"Last read by {fac.Short}'s stations at {W.StarOf(sp.Star).Name}, {Ago(W.Now - sp.At)} ago." : $"Not read by {fac.Short}'s stations lately.", Ink, 13);
            L(r, Cr(b.Amount), Amber, 16, false, 110).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        Para(_body, $"Standing bounties in {fac.Short}'s space: {Cr(World.PirateBounty)} for a pirate ship destroyed, {Cr(World.ScavBounty)} for a scavenger. One kill pays at most {World.BountyCap * 100:0}% of what losing the ship cost its owner; the rest of a bounty stands. A hunter is paid once a day on the same target, never on crew or syndicate mates.", Dim, 13);
        Head("Post a bounty");
        if (!W.PvpOn) Para(_body, "This server spares players' ships from one another: there are no bounties on players.", Dim, 14);
        else
        {
            Para(_body, $"{fac.Name} holds the money and pays it to whoever destroys the ship. Its fee, {World.BountyFee * 100:0}% (at least {Cr(World.BountyFeeLeast)}), is not refunded. Unclaimed after {World.BountyFor / 86400:0} days, {World.BountyRefund * 100:0}% of what is left comes back.", Dim, 13);
            if (wanted) Para(_body, $"{fac.Short} takes no bounties from the wanted.", Red, 14);
            var others = W.Players.Where(q => q.Id != P.Id && !P.Crew.Contains(q.Id) && !q.Crew.Contains(P.Id) && !W.Mates(P.Id, q.Id)).OrderBy(q => q.Name).ToList(); if (others.Count == 0) Para(_body, "Nobody else to post on.", Dim, 14);
            foreach (var q in others)
            {
                var r = Row(); bool have = W.Bounties.Any(b => b.By == P.Id && b.Target == q.Id); L(r, q.Name, Ink, 15, true).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                if (have) { L(r, "your bounty stands", Dim, 13, false, 200); continue; }
                foreach (var n in BountySteps) { int cost = n + World.Fee(n); B(r, Cr(n), () => Confirm("Post a bounty?", $"{Cr(n)} on {q.Name}, held by {fac.Name}, and a fee of {Cr(World.Fee(n))}: {Cr(cost)} in all.", () => { M.Send(new CTrade("bounty", q.Id, n)); BountyBoard(); }, BountyBoard), !wanted && P.Credits >= cost && W.Bounties.Count(b => b.By == P.Id) < World.PostsMost, 110); }
            }
        }
        Done();
    }, () => $"{P.Credits}|{P.Rewards.Count}|{W.Bounties.Count}|{string.Join(",", W.Bounties.Select(b => b.Amount))}|{W.Spots.Count}|{(int)(W.Now / 60)}|{P.Civic.Fines.Count}");
}
