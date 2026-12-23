using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>A price on a player's ship. A lawful power posts one on somebody it holds a warrant on (a share of the unpaid fines, less what it has paid out already); a player posts one at a station of a lawful power, which holds the money in escrow and pays it out.</summary>
public class Bounty
{
    /// <summary>Its id ("bN"); the player it is on and their name; the power that pays it; who posted it ("" for the power's own, on a warrant); the station it was posted at; and why.</summary>
    public string Id = "", Target = "", Name = "", Faction = "", By = "", Station = "", Why = "";
    /// <summary>What is left of it to pay, cr; on a warrant, what the power has paid out on it already.</summary>
    public int Amount, Paid;
    /// <summary>When it was posted and when it runs out.</summary>
    public double At, Until;
    [JsonIgnore] public bool Warrant => By == "";
}
/// <summary>A bounty earned and not yet collected: collected at the bounty board of any station of the power that pays it.</summary>
public class Reward { public string Faction = "", Why = "", Bounty = ""; public int Amount; public double At; }
/// <summary>Where a power's stations last read a player's transponder: the star, and when.</summary>
public class Spot { public string Star = ""; public double At; }

public partial class Player
{
    /// <summary>Bounties earned and not yet collected.</summary>
    public List<Reward> Rewards = new();
    /// <summary>A new pilot's protection from other players' guns and demands: seconds of play left, 0 for none. Ends at once if they go for somebody else's ship themselves.</summary>
    public double Fresh;
}
public partial class Ship
{
    /// <summary>When this ship last hit another player's ship: her sensors' mark as hostile to that ship lasts a while after.</summary>
    [NoNet] public double Aggro;
}
public partial class SaveData { public List<Bounty>? Bounties; public int NextBounty = 1; public Dictionary<string, Spot>? Spots; public Dictionary<string, double>? Hunted; }

/// <summary>Bounties: on players a lawful power holds a warrant on, on players other players put a price on, and the standing ones on pirates and scavengers. Every bounty is claimed by destroying the ship (or, on a warrant, by disabling her so the police take her in)
/// and collected at a station of the power that pays it. No kill pays as much as it cost the ship's owner, so a hunter and a target in league never come out ahead (<see cref="LossOf"/>).</summary>
public partial class World
{
    public List<Bounty> Bounties = new(); int _nextBounty = 1;
    /// <summary>Where each power last read the transponder of each player with a price on them, by "player|faction".</summary>
    public Dictionary<string, Spot> Spots = new();
    /// <summary>When each hunter last claimed on each target, by "hunter|target", while that was less than <see cref="BountyAgain"/> ago.</summary>
    public Dictionary<string, double> Hunted = new();

    // ---- tuning (first guesses for the balance pass)
    /// <summary>A power posts a bounty on somebody once it holds a warrant for at least this much, or a fine for destroying a ship; the bounty is this share of what is owed, within these bounds, less what it has paid out already.</summary>
    public const int WarrantBountyAt = 3000, WarrantBountyLeast = 1000, WarrantBountyMost = 25000; public const double WarrantBountyShare = 0.5;
    /// <summary>A player's bounty: at least this, at most this; the station takes this share as its fee (at least <see cref="BountyFeeLeast"/>), never refunded; it runs this long, and then this share of what is left is refunded.</summary>
    public const int BountyLeast = 2000, BountyMost = 1000000, BountyFeeLeast = 200, PostsMost = 5; public const double BountyFee = 0.1, BountyFor = 7 * 86400, BountyRefund = 0.75;
    /// <summary>The most one kill pays, as a share of what it cost the target (<see cref="LossOf"/>): under one, so a hunter and target in league always come out poorer.</summary>
    public const double BountyCap = 0.8;
    /// <summary>A hunter claims on the same target at most once in this long, s; a claim not collected is gone after this long.</summary>
    public const double BountyAgain = 86400, ClaimKeep = 30 * 86400;
    /// <summary>Below this hull a wanted ship hit by a hunter in the space of the power that wants her is disabled, and its police come to take her in.</summary>
    public const double CaptureHull = 25;
    /// <summary>How long a ship that hit a player's ship reads hostile to her afterwards, s.</summary>
    public const double AggroFor = 60;

    /// <summary>Whether players' ships may fight at all on this server.</summary>
    public bool PvpOn => Rules.Protect != Protection.PvE;
    /// <summary>Why one player may not go for another's ship here, or null if they may: the server spares players' ships, or an absent player's, or keeps the peace in lawful space; or the other is a new pilot still under protection.</summary>
    public string? NoFight(Player a, Player v, Ship t)
    {
        if (Rules.Protect == Protection.PvE) return "This server spares players' ships from one another";
        if (Rules.Protect == Protection.OfflineSafe && !v.Online) return $"{v.Name} is away, and this server keeps the absent safe";
        if (!Rules.LawfulPvP && SpaceLaw(t).faction != "") return "This server keeps the peace between players in lawful space";
        if (v.Fresh > 0) return $"{v.Name} is a new pilot, spared other players for {Math.Ceiling(v.Fresh / 60):0} more minutes";
        return null;
    }
    /// <summary>Whether a power puts its own bounty on somebody: it holds a warrant on them for at least <see cref="WarrantBountyAt"/>, or a fine for destroying a ship of that much, and players' ships may fight here at all.</summary>
    public bool WarrantDue(Player p, string f) => PvpOn && Civ.Of(f).Lawful && Owed(p, f) >= WarrantBountyAt && (Wanted(p, f) || p.Civic.Fines.Any(x => x.Faction == f && x.Why.StartsWith("destroying")));
    /// <summary>The open bounties on a player.</summary>
    public IEnumerable<Bounty> BountiesOn(string player) => Bounties.Where(b => b.Target == player && b.Amount > 0);
    /// <summary>Whether a player has a price on them: what the sensors mark as wanted.</summary>
    public bool Priced(string player) { foreach (var b in Bounties) if (b.Target == player && b.Amount > 0) return true; return false; }
    /// <summary>A power's own bounty on a player it holds a warrant on, if it has posted one.</summary>
    public Bounty? WarrantOn(Player v, string faction) => faction == "" ? null : Bounties.FirstOrDefault(b => b.Target == v.Id && b.Warrant && b.Faction == faction);
    /// <summary>What losing this ship (already destroyed) cost her owner: with a policy that pays, its excess and premium; without, her worth, but never more than the replacement Kestrel the yard issues to anyone left with no ship. A bounty never pays more for one kill than this.</summary>
    public int LossOf(Player o, Ship t)
    {
        var x = PolicyOn(o, t.Id); if (x != null && x.Lost == Now && !x.Void) return x.Excess + x.Premium;
        int v = Insurable(t); return Fleet(o).Any() ? v : Math.Min(v, NewShipFee);
    }

    // ================================================================== claims
    /// <summary>A player's ship destroyed by another player: the open bounties on her owner are claimed for the hunter, oldest first, up to most of what the loss cost the owner (<see cref="LossOf"/>, <see cref="BountyCap"/>).
    /// Never for one's own crew or syndicate, never on a bounty one posted oneself, and once a day at most on the same target.</summary>
    void Hunt(string by, Ship t)
    {
        if (Mirror || Who(by) is not { } h || Who(t.Owner) is not { } v || h == v || h.Crew.Contains(v.Id) || v.Crew.Contains(h.Id) || Mates(h.Id, v.Id)) return;
        var open = Bounties.Where(b => b.Target == v.Id && b.By != h.Id && b.Amount > 0 && Now < b.Until).OrderBy(b => b.At).ThenBy(b => b.Id).ToList(); if (open.Count == 0) return;
        var key = h.Id + "|" + v.Id; if (Hunted.TryGetValue(key, out var last) && Now - last < BountyAgain) { Tell(h, $"You claimed on {v.Name} less than a day ago: no bounty for this one"); return; }
        int cap = (int)(LossOf(v, t) * BountyCap), got = 0; Hunted[key] = Now;
        foreach (var b in open) { int take = Math.Min(b.Amount, cap - got); if (take <= 0) break; Award(h, b, take, $"{v.Name}'s ship {t.Name}"); got += take; }
        if (got > 0) Event("radio", h.Id, 0, $"Bounty claimed\n{Cr(got)} credits for {v.Name}'s ship {t.Name}. Collect it at the bounty board of a station of {string.Join(" or ", open.Where(b => h.Rewards.Any(c => c.Bounty == b.Id)).Select(b => Civ.Of(b.Faction).Short).Distinct())}.");
    }
    /// <summary>Part of a bounty goes to a hunter as a claim. A player's bounty spent to nothing is closed and its poster told; a power's own goes on counting against what it has paid.</summary>
    void Award(Player h, Bounty b, int take, string what)
    {
        b.Amount -= take; if (b.Warrant) b.Paid += take; h.Rewards.Add(new Reward { Faction = b.Faction, Amount = take, Why = what, Bounty = b.Id, At = Now });
        if (!b.Warrant && b.Amount <= 0) { Bounties.Remove(b); if (Who(b.By) is { } by) Tell(by, $"Your bounty on {b.Name} has been claimed in full"); }
        else if (!b.Warrant && Who(b.By) is { } by) Tell(by, $"{Cr(take)} cr of your bounty on {b.Name} has been claimed. {Cr(b.Amount)} cr of it stands");
    }
    /// <summary>A hunter's fire has left a ship wanted by the power whose space she is in barely holding together: its police come to take her in. Held still for them, she is searched and her fines taken, and the hunter has a claim on the power's bounty, up to what the police took (<see cref="Captured"/>).</summary>
    void Capture(string by, Ship t)
    {
        if (Mirror || t.Hull >= CaptureHull || t.Hull <= 0 || Who(by) is not { } h || Who(t.Owner) is not { } v || h == v) return; var f = SpaceLaw(t).faction; if (WarrantOn(v, f) is null) return;
        if (Wings.Any(g => g.Mark == t.Id && g.Law) || Recent(t.Id + "capture", 300)) return;
        if (Muster("police", t, ChaseNear, f, (Ship_(h.Flies)?.Pos ?? t.Pos + t.Rot * D3.Forward) - t.Pos) is not { } g) return; g.Why = "There is a bounty on your transponder. Cut your drive and be taken in."; g.Hunter = h.Id;
        Event("radio", h.Id, 0, $"{Civ.Of(f).Name}\nWe have {v.Name}'s ship disabled on your report. A patrol is coming to take her in. Hold your fire.");
    }
    /// <summary>A wanted ship held still for the police a hunter called: the hunter's claim on the power's bounty, up to what the police took from her owner, and the power charges her owner what it pays,
    /// so being taken in by a friend never costs less than paying the fines at a credit office.</summary>
    void Captured(Wing g, Player v, Ship s, int took)
    {
        if (Who(g.Hunter) is not { } h || h == v || WarrantOn(v, g.Faction) is not { } b) return; int take = Math.Min(b.Amount, took); if (take <= 0) return;
        int cash = Math.Min(v.Credits, take); v.Credits -= cash; if (cash > 0) Event("cash", v.Id, 1); if (take > cash) v.Civic.Fines.Add(new Fine { Faction = g.Faction, Why = "the cost of being taken in on a bounty", Where = StarOf(g.Sys).Name, Amount = take - cash, At = Now });
        Tell(v, $"{Civ.Of(g.Faction).Name} charges you the {Cr(take)} cr bounty paid for taking you in");
        Award(h, b, take, $"{v.Name}, taken in by {Civ.Of(g.Faction).Short}'s patrol"); Event("radio", h.Id, 0, $"{Civ.Of(g.Faction).Name}\n{v.Name} is in custody. Bounty of {Cr(take)} credits: collect it at any {Civ.Of(g.Faction).Short} station's bounty board.");
    }

    // ================================================================== at the board
    /// <summary>Posts a bounty on another player at this station, whose power holds the money in escrow: never on oneself, one's crew or syndicate, never below the least or by the wanted, one at a time on each target, five at most; the fee is never refunded.</summary>
    void PostBounty(Player p, string sid, string target, int amount, Func<int, bool> pay)
    {
        var f = Civ.Of(FactionAt(sid)); if (!f.Lawful) { Tell(p, "No bounty board here: no law answers for this station"); return; }
        if (!PvpOn) { Tell(p, "This server spares players' ships from one another: there are no bounties on players"); return; }
        var v = Who(target); if (v == null) return; if (v == p) { Tell(p, "No bounty on yourself"); return; }
        if (p.Crew.Contains(v.Id) || v.Crew.Contains(p.Id) || Mates(p.Id, v.Id)) { Tell(p, "No bounty on your own crew or syndicate"); return; }
        if (amount < BountyLeast || amount > BountyMost) { Tell(p, $"A bounty is {Cr(BountyLeast)} to {Cr(BountyMost)} cr"); return; }
        if (Wanted(p, f.Name)) { Tell(p, $"{f.Name} takes no bounties from the wanted"); return; }
        if (Bounties.Any(b => b.By == p.Id && b.Target == v.Id)) { Tell(p, $"You already have a bounty on {v.Name}"); return; } if (Bounties.Count(b => b.By == p.Id) >= PostsMost) { Tell(p, $"{PostsMost} bounties at a time"); return; }
        int fee = Fee(amount); if (!pay(amount + fee)) return;
        var nb = new Bounty { Id = $"b{_nextBounty++}", Target = v.Id, Name = v.Name, Faction = f.Name, By = p.Id, Station = sid, Why = "posted by a private client", Amount = amount, At = Now, Until = Now + BountyFor }; Bounties.Add(nb);
        Tell(p, $"Bounty of {Cr(amount)} cr posted on {v.Name}, held by {f.Name} until day {(int)(nb.Until / 86400) + 1}. Fee {Cr(fee)} cr");
        Event("radio", v.Id, 0, $"{f.Name}\nA private bounty of {Cr(amount)} credits has been posted on your transponder at {f.Short} stations.");
    }
    /// <summary>The station's fee on a bounty of this much.</summary>
    public static int Fee(int amount) => Math.Max(BountyFeeLeast, (int)Math.Ceiling(amount * BountyFee));
    /// <summary>Collects every claim this station's power pays. The wanted collect nothing from the power that wants them.</summary>
    void Collect(Player p, string sid)
    {
        var f = FactionAt(sid); var due = p.Rewards.Where(c => c.Faction == f).ToList(); if (due.Count == 0) { Tell(p, "No bounties of theirs to collect here"); return; }
        if (Wanted(p, f)) { Tell(p, $"{f} pays no bounties to the wanted. Pay your fines first"); return; }
        int sum = due.Sum(c => c.Amount); foreach (var c in due) p.Rewards.Remove(c); p.Credits += sum; Event("cash", p.Id, 1); Tell(p, $"Bounties collected: {Cr(sum)} cr from {f}");
    }

    // ================================================================== once a second
    /// <summary>The powers' own bounties posted on the wanted, kept to their fines, and withdrawn once they are paid; players' bounties run out with part of the escrow refunded; old claims lapse; new pilots' protection runs down; ships stop reading hostile a while after the shooting.</summary>
    void Hunts()
    {
        if (Mirror) return;
        foreach (var p in Players)
        {
            if (p.Online && p.Fresh > 0) { p.Fresh = Math.Max(0, p.Fresh - 1); if (p.Fresh <= 0 && PvpOn) Tell(p, "Your new pilot's protection has ended. Other players may now go for your ship"); }
            if (p.Rewards.Count > 0) p.Rewards.RemoveAll(c => Now - c.At > ClaimKeep);
            foreach (var f in p.Civic.Fines.Select(x => x.Faction).Distinct().ToList())
            {
                int owed = Owed(p, f), amt = Math.Clamp((int)Math.Round(owed * WarrantBountyShare / 100) * 100, WarrantBountyLeast, WarrantBountyMost); bool due = WarrantDue(p, f);
                var b = WarrantOn(p, f); if (!due) continue;
                if (b == null) { Bounties.Add(new Bounty { Id = $"b{_nextBounty++}", Target = p.Id, Name = p.Name, Faction = f, Why = p.Civic.Fines.Where(x => x.Faction == f).OrderByDescending(x => x.Amount).First().Why, Amount = amt, At = Now, Until = double.MaxValue }); Event("radio", p.Id, 0, $"{Civ.Of(f).Name}\nA bounty of {Cr(amt)} credits is posted on your transponder for your unpaid fines. Hunters may now take you anywhere in {Civ.Of(f).Short}'s space."); }
                else b.Amount = Math.Max(0, amt - b.Paid);
            }
        }
        foreach (var b in Bounties.ToList())
        {
            var v = Who(b.Target); if (v != null) b.Name = v.Name;
            if (b.Warrant) { if (v == null || !WarrantDue(v, b.Faction)) Bounties.Remove(b); continue; }
            if (v == null || Now >= b.Until) { Bounties.Remove(b); int back = (int)(b.Amount * BountyRefund); if (Who(b.By) is { } by && back > 0) { by.Credits += back; Event("cash", by.Id, 1); Tell(by, $"Your bounty on {b.Name} has run out unclaimed. {Cr(back)} cr of the {Cr(b.Amount)} cr held is refunded"); } }
        }
        if (Hunted.Count > 0 && Hunted.Values.Any(t => Now - t >= BountyAgain)) Hunted = Hunted.Where(x => Now - x.Value < BountyAgain).ToDictionary(x => x.Key, x => x.Value);
        if (Spots.Count > 0 && Spots.Keys.Any(k => !Priced(k[..k.IndexOf('|')]))) Spots = Spots.Where(x => Priced(x.Key[..x.Key.IndexOf('|')])).ToDictionary(x => x.Key, x => x.Value);
        foreach (var s in Ships) if (s.Ai == null && s.Stance == Stances.Hostile && Now - s.Aggro > AggroFor && !Wings.Any(g => g.Kind == "player" && g.Ships.Contains(s.Id))) { s.Foe = ""; s.Stance = Stances.None; }
    }
    /// <summary>Once a second in each running system: lawful stations read the transponders of ships with a price on their owners, in flight within hail or berthed there, for the bounty boards' "last seen".</summary>
    void Sightings()
    {
        if (Mirror || Bounties.Count == 0) return;
        foreach (var s in Ships)
        {
            if (s.SysId != SysHere || s.Ai != null || s.Destroyed || s.Jumping > 0 || Who(s.Owner) is not { } p || !Priced(p.Id)) continue; string f = "";
            if (s.Dock != DockState.Free) f = Site(s.DockedAt) is { Def: "station" } d && Civ.Of(d.Faction).Lawful ? d.Faction : "";
            else if (s.Super == Sc.Off) { double bd = Civ.HailRange; foreach (var x in Sys.Sites) if (x.Def == "station" && x.Faction != "" && Civ.Of(x.Faction).Lawful && SiteNow.TryGetValue(x.Id, out var sp) && (sp.pos - s.Pos).Length is var dd && dd < bd) { bd = dd; f = x.Faction; } }
            if (f == "") continue; var k = p.Id + "|" + f; if (!Spots.TryGetValue(k, out var o) || o.Star != s.SysId || Now - o.At > 600) Spots[k] = new Spot { Star = s.SysId, At = Now };
        }
    }
}
