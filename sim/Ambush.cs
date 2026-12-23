namespace ColdBlack.Sim;

/// <summary>Where danger waits: at the arrival point of a jump (every ship comes out close by the star, on the side facing the star she left), more in lawless and wild space and at fuel stops that busy routes are forced through;
/// on the approach to a station out where nobody keeps law; and in lawful space, the police at their stations for those with a warrant or banned goods, and a navy for the gravest crimes.
/// Nothing here interdicts: every wing is met in ordinary flight, and supercruise is always a way out.</summary>
public partial class World
{
    // ---- tuning (first guesses for the balance pass)
    /// <summary>The chance a jump's arrival meets an ambush, by the space: wild, the Drift's, lawful but thinly policed, and a lawful core.</summary>
    public const double TrapWild = 0.10, TrapDrift = 0.14, TrapFrontier = 0.05, TrapCore = 0.02;
    /// <summary>At a fuel stop busy routes are forced through, this many times more.</summary>
    public const double TrapChoke = 2.2;
    /// <summary>After an ambush is rolled at a star, hit or miss, nothing more is rolled there for this long, s, whoever arrives.</summary>
    public const double TrapQuiet = 600;
    /// <summary>The chance of an ambush on dropping out by a station where nobody keeps law.</summary>
    public const double StationTrap = 0.04;
    /// <summary>How near a lawful station the police come out for a ship, m, and the share of approaches with banned goods aboard on which a patrol stops her, before the faction's own customs rate.</summary>
    public const double PoliceReach = 25000, SpotShare = 0.35;
    /// <summary>On arriving in the space of a power holding a murder warrant: the chance its navy is waiting.</summary>
    public const double NavyArrive = 0.25;

    /// <summary>When an ambush was last rolled at each star, while that was less than <see cref="TrapQuiet"/> ago.</summary>
    public Dictionary<string, double> TrapRolled = new();
    readonly Dictionary<string, bool> _choke = new();

    /// <summary>Whether a star is a fuel stop that busy routes are forced through: it sells fuel, at most one other star within a Kestrel's jump does, and settled space is all round it. Worked out from the galaxy alone, so the chart can show it.</summary>
    public bool Choke(Star s)
    {
        if (_choke.TryGetValue(s.Id, out var v)) return v; bool fuel = Stars.Fuelled(s); int others = 0, settled = 0;
        if (fuel) foreach (var (o, _) in Stars.Near(s, JumpDrive.Reach)) if (Stars.Fuelled(o)) others++;
        if (fuel && others <= 1) foreach (var (o, _) in Stars.Near(s, JumpDrive.Reach * 2)) if (!o.Claim.IsWild) settled++;
        if (_choke.Count > 20000) _choke.Clear(); return _choke[s.Id] = fuel && others <= 1 && settled >= 3;
    }
    /// <summary>How dangerous a star's arrival point is, before who is arriving: the chance a lone ship meets an ambush there.</summary>
    public double Danger(Star star)
    {
        double c = star.Claim.IsWild ? TrapWild : star.Claim.Lawless ? TrapDrift : star.Id != StarSystem.Home && Systems.TryGetValue(star.Id, out var x) && x.Sys.Character is Settled.Frontier or Settled.Derelict or Settled.Mining ? TrapFrontier : TrapCore;   /* a system's character is known once it is built: on arriving */
        return Math.Min(0.4, c * (Choke(star) ? TrapChoke : 1));
    }
    /// <summary>The chance that a ship coming out of a jump here meets an ambush: the star's danger, less for a convoy (pirates count the guns) and for an armed ship with her shield up.</summary>
    public double TrapShare(Ship s)
    {
        double c = Danger(StarOf(s.SysId)); if (ConvoyOf(s) is { Ships.Count: > 1 } cv) c /= 1 + 0.6 * (cv.Ships.Count - 1); if (s.Armed && s.Shield > 0) c *= 0.7; return c;
    }
    /// <summary>A player's ship has come out of a jump: once the star is quiet again, the dice for an ambush at the arrival point, and a navy waiting for those wanted for murder in its space.</summary>
    /// <summary>Scavengers only go for a hold worth at least this much: an empty ship is not worth their fuel.</summary>
    public const int ScavFloor = 300;
    internal void Trap(Ship s)
    {
        if (Mirror || Who(s.Owner) is not { } p || Wings.Any(g => g.Mark == s.Id)) return; var star = StarOf(s.SysId); var r = new Rng(Rng.Hash(Rng.Hash(Seed, "trap" + star.Id), (ulong)Math.Round(Now * 60)));
        foreach (var f in star.Claim.Owners) if (Civ.Of(f).Lawful && Murderer(p, f) && r.Unit() < NavyArrive) { var g = Muster("navy", s, r.Range(5000, 8000), f, s.Rot * D3.Forward); if (g != null) g.Why = Crimes(p, f); return; }
        if (TrapRolled.Count > 0 && TrapRolled.Values.Any(t => Now - t >= TrapQuiet)) TrapRolled = TrapRolled.Where(k => Now - k.Value < TrapQuiet).ToDictionary(k => k.Key, k => k.Value);
        if (TrapRolled.ContainsKey(star.Id)) return; TrapRolled[star.Id] = Now;
        if (r.Unit() >= TrapShare(s)) return; bool lawless = star.Claim.IsWild || star.Claim.Lawless;
        Muster(r.Unit() < (lawless ? 0.6 : 0.5) || HoldWorth(s) < ScavFloor ? "pirate" : "scav", s, r.Range(4500, 7500), "", s.Rot * D3.Forward);   /* they lie at the arrival point, toward the star */
    }
    /// <summary>A ship dropped out of supercruise by a station where nobody keeps law: now and then somebody is waiting on the approach.</summary>
    void Approach(Ship s)
    {
        if (Who(s.Owner) is null || s.Ai != null || Wings.Any(g => g.Mark == s.Id) || Nearest(s.Pos, 30000) is not { Def: "station" } st || SpaceLaw(s).faction != "" || Recent(s.Id + "apr" + st.Id, 900)) return;
        var r = new Rng(Rng.Hash(Rng.Hash(Seed, "apr" + s.Id), (ulong)Math.Round(Now * 60))); if (r.Unit() >= StationTrap * (s.Armed && s.Shield > 0 ? 0.7 : 1)) return;
        Muster(r.Chance(55) || HoldWorth(s) < ScavFloor ? "pirate" : "scav", s, r.Range(4000, 6500), "", (SiteNow[st.Id].pos - s.Pos).Norm());
    }
    /// <summary>Whether somebody is wanted by a power for destroying a ship, or counted its enemy: what calls out its navy.</summary>
    public bool Murderer(Player p, string faction) => p.Civic.Fines.Any(f => f.Faction == faction && f.Why.StartsWith("destroying")) || StandingOf(p, faction) == Standing.Hostile;
    string Crimes(Player p, string faction) => p.Civic.Fines.FirstOrDefault(f => f.Faction == faction && f.Why.StartsWith("destroying")) is { } f ? $"You are wanted for {f.Why}." : "Your transponder is listed hostile.";

    /// <summary>Once a second in each running system: every player's ship in flight near a lawful station is looked at by its police. A warrant brings a patrol; banned goods aboard sometimes do; the gravest crimes bring the navy.</summary>
    void Patrols()
    {
        if (Mirror) return;
        foreach (var s in Ships)
        {
            if (s.SysId != SysHere || s.Ai != null || s.Destroyed || s.Dock != DockState.Free || s.Landed || s.Super != Sc.Off || s.Jumping > 0 || Who(s.Owner) is not { } p || Wings.Any(g => g.Mark == s.Id)) continue;
            SiteDef? st = null; double bd = PoliceReach; foreach (var x in Sys.Sites) if (x.Def == "station" && x.Ground == "" && x.Faction != "" && Civ.Of(x.Faction).Lawful && SiteNow.TryGetValue(x.Id, out var sp) && (sp.pos - s.Pos).Length is var d && d < bd) { bd = d; st = x; }
            if (st == null || bd < 3000) continue; var f = Civ.Of(st.Faction); if (Let.TryGetValue(p.Id + "|" + f.Name, out var until) && Now < until) continue;
            var from = (SiteNow[st.Id].pos - s.Pos).Norm();
            if (Murderer(p, f.Name)) { if (!Recent(p.Id + "navy" + f.Name, 1800) && Muster("navy", s, 6000, f.Name, from) is { } nv) nv.Why = Crimes(p, f.Name); break; }
            if (Wanted(p, f.Name)) { if (!Recent(p.Id + "pol" + st.Id, 600) && Muster("police", s, 5000, f.Name, from) is { } pl) pl.Why = $"There is a warrant on your transponder: {Owed(p, f.Name):#,0} credits."; break; }
            bool banned = f.Law.Contraband.Any(c => s.Cargo.GetValueOrDefault(c.good) - s.Sealed.GetValueOrDefault(c.good) > 0);
            if (banned && !Recent(p.Id + "spot" + st.Id, 1800) && new Rng(Rng.Hash(Rng.Hash(Seed, "spot" + s.Id + st.Id), (ulong)Now)).Unit() < f.Law.Scan * SpotShare && Muster("police", s, 5000, f.Name, from) is { } sp2) { sp2.Why = "Routine inspection."; break; }
        }
    }
}
