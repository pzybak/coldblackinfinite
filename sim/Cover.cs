using ColdBlack.Sim.Computer;
namespace ColdBlack.Sim;

/// <summary>Ship insurance from Pell &amp; Okafor: one policy on one ship, wherever she is, bought or renewed at any credit office, a week of cover paid up front.
/// It covers the hull and what is fitted to her (modules, guns, shield, computer) as they were when the policy was bought, never the cargo, and never for more than was paid for her and her parts.</summary>
public class Policy
{
    /// <summary>The ship it covers (her id), her name and hull, and the station where it was bought or last renewed: where she is put back together after a loss.</summary>
    public string Ship = "", Name = "", Model = "kestrel", Station = "";
    /// <summary>What she is insured for, cr, and the premium paid for the term.</summary>
    public int Value, Premium;
    /// <summary>When the cover began and when it ends.</summary>
    public double From, Until;
    /// <summary>What is covered: the gun on each hardpoint, the shield generator, the ship computer's tier and the module in each slot. After a loss, only what was still fitted when she went.</summary>
    public string[] Guns = Array.Empty<string>(), Modules = Array.Empty<string>(); public string ShieldGen = "", Tier = "Basic";
    /// <summary>When she was lost under this policy (-1: not yet), and how.</summary>
    public double Lost = -1; public string Why = "";
    /// <summary>Lost to the police or a navy: the owner's own crime, which the policy does not pay for.</summary>
    public bool Void;
    /// <summary>The excess owed to have her back, cr.</summary>
    public int Excess => (int)Math.Ceiling(Value * World.CoverExcess);
}
/// <summary>A ship of theirs lost: where her wreck lies, for the owner's chart, until it is gone.</summary>
public class Loss { public string Ship = "", Name = "", Sys = "", Find = "", Cause = ""; public double At, Until; public bool Insured, Void; }

public partial class Player
{
    /// <summary>Their insurance policies, one per ship at most.</summary>
    public List<Policy> Policies = new();
    /// <summary>Their ships lost lately, with where the wrecks are.</summary>
    public List<Loss> Losses = new();
    /// <summary>Since when they have been drifting in a suit after losing a ship (-1: not), and the station they last used: where a rescue takes them.</summary>
    public double Adrift = -1; public string LastPort = "";
}
public partial class Ship
{
    /// <summary>What her owner has paid for her and her parts, less what fittings taken off brought back, cr: the most she can be insured for. -1: not known (an old save, or not a player's), and then she counts at list price.</summary>
    public int Paid = -1;
}

public partial class World
{
    // ---- tuning (first guesses for the balance pass)
    /// <summary>A policy's term, s: a week.</summary>
    public const double CoverTerm = 7 * 86400;
    /// <summary>The premium for a term, as a share of the insured value; the excess paid to have her back after a loss.</summary>
    public const double CoverRate = 0.06, CoverExcess = 0.15;
    /// <summary>What a Kestrel counts for: out of production, sold second-hand on credit.</summary>
    public const int KestrelWorth = 30000;
    /// <summary>What search and rescue charge for picking somebody up, cr, taken from what they have.</summary>
    public const int PickupFee = 400;
    /// <summary>How long the wreck of a player's ship lasts, and stays marked on the owner's chart, s.</summary>
    public const double WreckKeep = 6 * 3600;
    /// <summary>How long a rescue takes to come, s: with a lawful station in the system, with only lawless ones, and in the wild. A suit's air lasts about half an hour.</summary>
    public const double RescueLawful = 90, RescueLawless = 300, RescueWild = 900;
    /// <summary>A crewmate's or syndicate mate's ship this near makes the rescue stand by, m, while the suit still has a quarter of its air.</summary>
    public const double FriendNear = 50000;

    /// <summary>What a hull counts for at list price.</summary>
    public static int HullWorth(string model) => HullDef.Of(model) is { Price: > 0 } h ? h.Price : KestrelWorth;
    /// <summary>A hull with these fittings at list price.</summary>
    public static int Worth(string model, IEnumerable<string> guns, string shield, string tier, IEnumerable<string> mods) => HullWorth(model) + guns.Sum(g => Weaponry.Weapon(g)?.Price ?? 0) + (Weaponry.Shield(shield)?.Price ?? 0) + ComputerPrices.Where(x => x.tier == tier).Sum(x => x.price) + mods.Sum(m => Items.Modules.FirstOrDefault(x => x.Id == m)?.Price ?? 0);
    /// <summary>A ship as she is fitted now, at list price.</summary>
    public static int ListValue(Ship s) => Worth(s.Model, s.Guns, s.ShieldGen, s.Computers[0].Cpu.TierName, s.Slots.Select(x => x.Module));
    /// <summary>What she can be insured for: her list price, but never more than was paid for her and her parts.</summary>
    public static int Insurable(Ship s) => s.Paid < 0 ? ListValue(s) : Math.Min(ListValue(s), s.Paid);
    public static int PremiumOf(Ship s) => (int)Math.Ceiling(Insurable(s) * CoverRate);
    /// <summary>The policy a player holds on a ship, if any.</summary>
    public static Policy? PolicyOn(Player p, string ship) => p.Policies.FirstOrDefault(x => x.Ship == ship);
    /// <summary>Whether a policy covers a loss now: in its term and not already used.</summary>
    public bool Covers(Policy x) => x.Lost < 0 && Now <= x.Until;
    /// <summary>Adds to what the owner has paid into her, when that is known.</summary>
    static void Spent(Ship s, int cr) { if (s.Paid >= 0) s.Paid = Math.Max(0, s.Paid + cr); }

    /// <summary>How long after a ship was last hit Pell &amp; Okafor will write cover on her again, s.</summary>
    public const double CoverQuiet = 300;
    /// <summary>Why a player cannot insure this ship of theirs now, or null. She can be anywhere: Pell &amp; Okafor go by her papers, with no surveyor's visit; never while she is under fire.</summary>
    public string? CantInsure(Player p, Ship? s)
    {
        if (s == null || s.Owner != p.Id || s.Destroyed) return "No such ship of yours"; if (s.HitBy != "" && Now - s.HitAt < CoverQuiet) return $"Pell & Okafor write no cover on a ship under fire. Ask again when {s.Name} has been quiet {CoverQuiet / 60:0} minutes";
        return Insurable(s) <= 0 || PremiumOf(s) <= 0 ? $"{s.Name} has no value to insure" : null;
    }
    /// <summary>Buys a week of cover on one of the player's ships, wherever she is, at this station's credit office, or renews it: the term runs on from its end (or from now, if it has lapsed), and what is covered, the value and the station are taken afresh. The station is where she is rebuilt after a loss.</summary>
    void Insure(Player p, string sid, string ship, Func<int, bool> pay)
    {
        var s = Fleet(p).FirstOrDefault(x => x.Id == ship); if (CantInsure(p, s) is { } no) { Tell(p, no); return; }
        int value = Insurable(s!), cost = PremiumOf(s!); if (!pay(cost)) return; s!.Rearm();
        var x = PolicyOn(p, s.Id); bool renew = x != null && x.Lost < 0; if (x == null || x.Lost >= 0) { p.Policies.RemoveAll(o => o.Ship == s.Id); x = new Policy { Ship = s.Id, From = Now }; p.Policies.Add(x); }
        x.Name = s.Name; x.Model = s.Model; x.Station = sid; x.Value = value; x.Premium = cost; x.Until = Math.Max(Now, renew ? x.Until : Now) + CoverTerm; x.Guns = (string[])s.Guns.Clone(); x.ShieldGen = s.ShieldGen; x.Tier = s.Computers[0].Cpu.TierName; x.Modules = s.Slots.Select(o => o.Module).ToArray();
        s.Note(Now, $"Insured by Pell & Okafor for {value:#,0} cr until day {(int)(x.Until / 86400) + 1}"); Tell(p, $"{s.Name} is insured for {value:#,0} cr until day {(int)(x.Until / 86400) + 1}. If she is lost, she is rebuilt here for an excess of {x.Excess:#,0} cr");
    }
    /// <summary>Pays the excess on a policy whose ship was lost, at any credit office: the same ship is put back together, fitted as insured, at the station where the policy was bought or last renewed. The claim closes the policy.</summary>
    void Claim(Player p, string ship, Func<int, bool> pay)
    {
        var x = PolicyOn(p, ship); if (x == null || x.Lost < 0 || Ship_(ship) is { Destroyed: false }) return;
        if (x.Void) { Tell(p, $"Pell & Okafor will not pay: {x.Name} was lost to the law. The policy is void"); return; }
        if (Fleet(p).Count() >= FleetMax) { Tell(p, $"The registry allows one captain {FleetMax} hulls"); return; }
        if (Site(x.Station) == null || !pay(x.Excess)) return;
        var was = SysHere; Enter(StarSystem.SystemOf(x.Station));
        var s = Ship.New($"ship{_nextShip++}", x.Name, x.Model); foreach (var f in s.Faults.ToList()) s.Repair(f); foreach (var b in s.Breakers) b.Closed = true; s.Fuel = s.FuelMax; s.Air = s.AirMax; s.Water = s.WaterMax; s.Battery = s.BatteryMax;
        s.Owner = p.Id; s.Target = x.Station; s.Rearm(); for (int i = 0; i < s.Guns.Length && i < x.Guns.Length; i++) s.Guns[i] = Weaponry.Weapon(x.Guns[i]) is { } w && Weaponry.Fits(w, s.Mounts[i]) ? w.Id : ""; s.ShieldGen = Weaponry.Shield(x.ShieldGen)?.Id ?? "";
        for (int i = 0; i < s.Slots.Length && i < x.Modules.Length; i++) if (Items.Modules.Any(m => m.Id == x.Modules[i])) s.Slots[i] = new() { Module = x.Modules[i] };
        if (ComputerPrices.Any(t => t.tier == x.Tier)) { var c = s.Computers[0]; c.Cpu = new(Tier.Get(x.Tier)); Ship.FlashStock(c, "latticeos.asm"); c.Running = false; Array.Resize(ref c.Wiring, c.Cpu.Tier.Ports); for (int i = 8; i < c.Wiring.Length; i++) c.Wiring[i] ??= ""; }
        s.Paid = x.Value; Ships.Add(s); Moor(s, x.Station); s.Note(Now, $"Rebuilt by Pell & Okafor under policy, excess {x.Excess:#,0} cr"); if (Ship_(p.Flies) is not { Destroyed: false }) p.Flies = s.Id;
        p.Policies.Remove(x); foreach (var l in p.Losses) if (l.Ship == ship) l.Insured = false; Enter(was);
        Tell(p, $"Claim paid. {s.Name} is rebuilt at {Site(x.Station)!.Name}, {(s.Dock == DockState.Docked ? BayOf(s).Name.ToLower() : "in storage below")}");
    }

    /// <summary>A ship of a player's is gone: her wreck goes on the owner's chart, and her policy, if she had one in force, either waits to be claimed (with only what was still fitted, at no more than the value insured) or is void if the law took her.</summary>
    void Lost(Ship s, string cause, Find? wreck, bool law)
    {
        if (Mirror || IsNpc(s) || Who(s.Owner) is not { } o) return; var x = PolicyOn(o, s.Id); bool covered = x != null && Covers(x);
        o.Losses.Add(new Loss { Ship = s.Id, Name = s.Name, Sys = s.SysId, Find = wreck?.Id ?? "", Cause = cause, At = Now, Until = Now + WreckKeep, Insured = covered && !law, Void = covered && law }); if (o.Losses.Count > 8) o.Losses.RemoveAt(0);
        if (x == null || !covered) { if (x != null) o.Policies.Remove(x); Tell(o, $"{s.Name} is lost. She was not insured" + (Fleet(o).Any() ? "" : $". {o.Loan.Lender} will underwrite a replacement Kestrel against your debt at any shipyard")); return; }
        x.Lost = Now; x.Why = cause; if (law) { x.Void = true; Tell(o, $"{s.Name} is lost to the law. Pell & Okafor do not pay for their clients' crimes: the policy is void"); return; }
        s.Rearm(); for (int i = 0; i < x.Guns.Length; i++) if (i >= s.Guns.Length || s.Guns[i] != x.Guns[i]) x.Guns[i] = ""; if (s.ShieldGen != x.ShieldGen) x.ShieldGen = "";
        for (int i = 0; i < x.Modules.Length; i++) if (i >= s.Slots.Length || s.Slots[i].Module != x.Modules[i]) x.Modules[i] = ""; if (Tier.Get(s.Computers[0].Cpu.TierName).Ips < Tier.Get(x.Tier).Ips) x.Tier = s.Computers[0].Cpu.TierName;   /* only what was insured and still aboard is put back */
        x.Value = Math.Min(x.Value, Worth(x.Model, x.Guns, x.ShieldGen, x.Tier, x.Modules)); Tell(o, $"{s.Name} is lost. She was insured: at any credit office, an excess of {x.Excess:#,0} cr has her rebuilt at {Site(x.Station)?.Name ?? "the station of the policy"}");
    }

    /// <summary>The ship is going and this person is aboard. In a working suit they are thrown clear and drift by the wreck on the suit's own air until somebody picks them up; without one they die with her.</summary>
    void Bail(Player p, Ship s, Find raft)
    {
        if (p.Dead) return; var (np, _, nr, _) = FramePose(raft.Id); var wp = s.Pos + s.Rot * (p.Pos + (p.Walking ? p.Up * 0.9 : D3.Zero)); var inv = nr.Inv(); var off = wp - s.Pos; if (off.Length > 20) off = off.Norm() * 20;
        if (p.Rides != "") GetOff(p, true); p.Seated = p.AtTerminal = p.AtSensors = p.Asleep = p.Walking = p.Crouched = p.Boots = false; p.CarriedPlug = ""; p.Rot = (inv * s.Rot * p.View).Norm(); p.Pitch = 0; p.Up = D3.Up;
        p.Frame = raft.Id; p.Pos = inv * (s.Pos + off - np); p.Vel = inv * ((off.Length < 0.5 ? s.Rot * D3.Up : off.Norm()) * _r.Range(1.2, 2.4)); p.SuitHull = Math.Max(5, p.SuitHull - 12); Hurt(p, "torso", 6, "the ship breaking up"); if (p.Dead) return;
        p.Adrift = Now; Tell(p, $"{s.Name} broke up round you. You are adrift in your suit with {p.SuitO2:0}% of its air. The distress beacon is calling");
    }

    /// <summary>How long a rescue takes to reach somebody adrift in a system.</summary>
    double RescueIn(string sys) { var y = Systems.TryGetValue(sys, out var x) ? x.Sys : null; if (y == null) return RescueWild; if (Lawful(y)) return RescueLawful; return y.Sites.Any(o => o.Def == "station") ? RescueLawless : RescueWild; }
    /// <summary>Where a rescue takes somebody: the station they last used if it is in this system, else the nearest one here, else the last one they used wherever it is, else home.</summary>
    string RescueTo(Player p, D3 at)
    {
        string sys = SysOf(p); if (p.LastPort != "" && StarSystem.SystemOf(p.LastPort) == sys && Site(p.LastPort) is { Def: "station" }) return p.LastPort;
        if (Sys.Id == sys && Sys.Sites.Where(s => s.Def == "station" && SiteNow.ContainsKey(s.Id)).MinBy(s => (SiteNow[s.Id].pos - at).Length) is { } n) return n.Id;
        return p.LastPort != "" && Site(p.LastPort) is { Def: "station" } ? p.LastPort : Systems[StarSystem.Home].Sys.Ref("st0");
    }
    /// <summary>Once a second: the station each player is at is remembered; people adrift are picked up when the rescue comes (unless a friend's ship is near and the suit still has air, or they got aboard something themselves); old wrecks come off the chart, and spent policies off the books.</summary>
    void Cover()
    {
        if (Mirror) return; var was = SysHere;
        foreach (var p in People)
        {
            Enter(SysOf(p)); if (StationOf(p) is { } st) p.LastPort = st; p.Losses.RemoveAll(l => Now > l.Until);
            p.Policies.RemoveAll(x => Ship_(x.Ship) is not { Destroyed: false } && (x.Lost < 0 || x.Void && Now - x.Lost > WreckKeep));
            if (p.Adrift < 0) continue; if (p.Dead || p.Walking || StationOf(p) != null || RoomOf(p).room >= 0) { p.Adrift = -1; continue; }
            var (fp, _, fr, _) = FramePose(p.Frame); var at = fp + fr * p.Pos;
            if (p.SuitO2 > 25 && Ships.Any(s => !s.Destroyed && s.SysId == Sys.Id && s.Dock == DockState.Free && (CrewOf(p, s.Owner) || Mates(p.Id, s.Owner)) && (s.Pos - at).Length < FriendNear)) continue;
            if (Now - p.Adrift < RescueIn(Sys.Id)) continue; var to = RescueTo(p, at); int fee = Math.Min(PickupFee, Math.Max(0, p.Credits)); p.Credits -= fee; if (fee > 0) Event("cash", p.Id, 1);
            Enter(StarSystem.SystemOf(to)); ToClinic(p, to); p.Adrift = -1; Tell(p, $"Search and rescue picked you up and brought you to the Saint Clair clinic, {Site(to)!.Name}.{(fee > 0 ? $" {fee} cr for the pickup" : "")}");
        }
        Enter(was);
    }

    /// <summary>The loan officer explains insurance, once: the first time the player's ship carries guns or a shield, or they are somewhere dangerous.</summary>
    void CoverTalk(Player p)
    {
        if (p.Loan.Said.Contains("cover") || p.Dead || Mine(p) is not { } s) return; bool armed = s.Armed || s.ShieldGen != ""; if (!armed && Danger(StarOf(SysOf(p))) < TrapFrontier) return; var d = p.Loan; bool owed = d.Debt > 0;
        Beat(p, "cover", owed ? (armed ? "One more thing, now that you've bolted weapons to my collateral." : "One more thing, now you're out where people shoot first.") : "Me again. Not about money you owe. You don't owe us any. About money you could lose.",
            armed ? "Guns mean somebody will shoot back one day. If they win, the hull's gone" + (owed ? $", and my {d.Debt:#,0} credits with it." : ".") : "Out here the crews wait where ships come out of a jump. If one gets you, the hull's gone" + (owed ? $", and my {d.Debt:#,0} credits with it." : "."),
            "We underwrite ships. Hull and everything fitted to her. Not the cargo, never the cargo. A week of cover costs six in a hundred of what she's worth, paid up front at any credit office.",
            $"Lose her, pay the excess, fifteen in a hundred, and we put the same ship back together where you bought the policy. Lose her to the police or a navy, and the policy is void. We don't pay for crimes.",
            "And wear your suit when it gets loud. A suit's air lasts long enough for somebody to come and fetch you. Shirtsleeves don't.");
    }
}
