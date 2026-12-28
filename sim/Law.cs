namespace ColdBlack.Sim;

/// <summary>A fine one faction has written against somebody: what for, where, how much and when. Unpaid for <see cref="Civ.Grace"/> it is a warrant.</summary>
public class Fine { public string Faction = "", Why = "", Where = ""; public int Amount; public double At; /* the warrant has been announced */ public bool Told; }

/// <summary>What the factions think of somebody, and what they have against them.</summary>
public class Civic
{
    /// <summary>Standing by faction name, -100 to 100; missing is 0.</summary>
    public Dictionary<string, double> Rep = new(); public List<Fine> Fines = new();
    /// <summary>The last thing that changed their standing with each faction, so every change can be traced to a cause.</summary>
    public Dictionary<string, string> Last = new();
}

public partial class Player
{
    /// <summary>Standing with each faction, and fines.</summary>
    public Civic Civic = new();
    /// <summary>The faction whose space their ship was last hailed in, so traffic control speaks once on the way in. Null until first looked at.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public string? Space;
}

/// <summary>Reputation and law: standing earned by work and lost by crimes, fines, warrants, customs, and what each opens or closes.</summary>
public partial class World
{
    public double Rep(Player p, string faction) => p.Civic.Rep.GetValueOrDefault(faction);
    public Standing StandingOf(Player p, string faction) => Civ.Step(Rep(p, faction));
    /// <summary>The faction whose station this is, or empty.</summary>
    public string FactionAt(string site) => Site(site)?.Faction ?? "";
    /// <summary>Changes somebody's standing with a faction, keeping the cause. Says so when it crosses into another step.</summary>
    public void Repute(Player p, string faction, double d, string why)
    {
        if (Mirror || faction == "" || d == 0 || !Civ.Of(faction).Lawful) return; var was = StandingOf(p, faction); p.Civic.Rep[faction] = Math.Clamp(Rep(p, faction) + d, Civ.Least, Civ.Most); p.Civic.Last[faction] = $"{(d > 0 ? "+" : "")}{d:0} for {why}";
        var now = StandingOf(p, faction); if (now != was) Tell(p, $"{faction} now counts you {Civ.Word(now).ToLower()} ({why})");
    }
    /// <summary>Unpaid fines with a faction, in credits.</summary>
    public int Owed(Player p, string faction) => p.Civic.Fines.Where(f => f.Faction == faction).Sum(f => f.Amount);
    /// <summary>Whether a faction holds a warrant: a fine of theirs left unpaid past the grace.</summary>
    public bool Wanted(Player p, string faction) => p.Civic.Fines.Any(f => f.Faction == faction && Now - f.At >= Civ.Grace);

    /// <summary>The station whose law holds where somebody stands: the station itself, or the one their ship is berthed at.</summary>
    public SiteDef? Jurisdiction(string frame) => Site(frame) is { Def: "station" } st ? st : Ship_(frame) is { Dock: not DockState.Free } s ? Site(s.DockedAt) : null;
    /// <summary>Writes a fine, takes the standing it costs and tells them why, where, how much and what happens if it is not paid.</summary>
    void Book(Player p, SiteDef at, string why, int amount, double rep) => Book(p, at.Faction, at.Name, $"{at.Name} security", why, amount, rep);
    /// <summary>The same anywhere a faction's law holds, a station or its ground: the fine is written where it happened and announced by whoever speaks for the law there.</summary>
    void Book(Player p, string faction, string where, string speaker, string why, int amount, double rep)
    {
        var f = Civ.Of(faction); if (Mirror || IsRaider(p) || !f.Lawful) return; amount = Math.Max(1, (int)Math.Round(amount * f.Law.Fines));
        p.Civic.Fines.Add(new Fine { Faction = f.Name, Why = why, Where = where, Amount = amount, At = Now }); Repute(p, f.Name, rep, why);
        Event("radio", p.Id, 0, $"{speaker}, {f.Name}\nFined {amount:#,0} cr for {why}. Pay at any credit office within {Civ.Grace / 3600:0} hours, or a warrant goes out on your transponder{(f.Law.BarsWanted ? $" and {f.Short} stations refuse you docking" : "")}.");
    }
    /// <summary>Pays a faction's fines (all of them with none named) at a credit office. Clears any warrant.</summary>
    void PayFines(Player p, string faction)
    {
        var due = p.Civic.Fines.Where(f => faction == "" || f.Faction == faction).ToList(); int sum = due.Sum(f => f.Amount); if (sum <= 0) return;
        if (p.Credits < sum) { Tell(p, $"Not enough credits ({sum:#,0} needed)"); return; } p.Credits -= sum; foreach (var f in due) p.Civic.Fines.Remove(f); Event("cash", p.Id, 1);
        Tell(p, $"Fines paid: {sum:#,0} cr to {string.Join(" and ", due.Select(f => f.Faction).Distinct())}. Your record with them is clear");
    }

    // ---- what standing opens and closes
    /// <summary>Why a station will not give a ship docking clearance, or null if it will: its faction counts her owner hostile, or holds a warrant and turns the wanted away.</summary>
    public string? Barred(Player? p, SiteDef st)
    {
        if (p == null || st.Def != "station") return null; var f = Civ.Of(st.Faction); if (!f.Lawful) return null;
        if (StandingOf(p, f.Name) == Standing.Hostile) return $"{st.Name} control: clearance refused. {f.Name} counts this transponder hostile ({p.Civic.Last.GetValueOrDefault(f.Name, "")}). Work for them elsewhere to mend it.";
        if (f.Law.BarsWanted && Wanted(p, f.Name)) { var w = p.Civic.Fines.Where(x => x.Faction == f.Name).OrderBy(x => x.At).First(); return $"{st.Name} control: clearance refused. {f.Name} holds a warrant on this transponder: {Owed(p, f.Name):#,0} cr of unpaid fines, the first for {w.Why} at {w.Where}. Pay them at a credit office outside {f.Short}'s space."; }
        return null;
    }
    /// <summary>What a station charges for fuel by the unit and for repairs, by the owner's standing with its faction.</summary>
    public double YardRate(Player p, string sid) => Civ.Of(FactionAt(sid)).Lawful ? Civ.Rate(StandingOf(p, FactionAt(sid))) : 1;
    public int FuelAt(Player p, string sid) => Math.Max(1, (int)Math.Round(FuelPrice * YardRate(p, sid)));
    public int YardCost(Player p, Ship s, string sid) => (int)Math.Round(RepairCost(s) * YardRate(p, sid));
    /// <summary>Why a contract on a faction's board is closed to somebody, or null if they may take it.</summary>
    public string? Closed(Player p, Contract c)
    {
        if (c.Faction == "") return null; if (Wanted(p, c.Faction)) return $"{c.Faction} does not give work to the wanted. Pay your fines first";
        var s = StandingOf(p, c.Faction); return (int)s < c.Needs ? $"{c.Faction} offers this only to {Civ.Word((Standing)c.Needs).ToLower()} transponders. Yours reads {Civ.Word(s).ToLower()}" : null;
    }

    // ---- standing earned and lost by work
    /// <summary>A faction's own job paid: standing with it, and a little less with its rival. Ordinary contracts are the companies' business and earn none.</summary>
    void Earned(Player p, Contract c)
    {
        Deed(p, "jobs");
        var f = c.Faction; if (f == "") return; Repute(p, f, Civ.FactionJobRep, $"work done for {Civ.Of(f).Short}");
        if (Civ.Of(f).Rival is { Length: > 0 } rival) Repute(p, rival, -Civ.RivalCut, $"working for {Civ.Of(f).Short}");
    }
    /// <summary>A faction job given up or let run out costs standing with that faction.</summary>
    void Dropped(Player p, Contract c) { if (c.Faction != "") Repute(p, c.Faction, Civ.QuitRep, $"a job for {Civ.Of(c.Faction).Short} left undone"); }

    // ---- crimes the simulation sees
    /// <summary>Customs on docking: a lawful faction with customs scans the hold and the packs of everyone aboard, always for the distrusted and the wanted. Banned goods are seized and fined; client cargo under seal is on its client's papers and passes.</summary>
    void Customs(Ship s, SiteDef st)
    {
        var owner = Who(s.Owner); var f = Civ.Of(st.Faction); if (Mirror || owner == null || f.Law.Scan <= 0) return; var step = StandingOf(owner, f.Name);
        double chance = Wanted(owner, f.Name) || step <= Standing.Distrusted ? 1 : step >= Standing.Trusted ? f.Law.TrustedScan : f.Law.Scan; if (Rng.Hash((ulong)(Now * 10), s.Id) % 1000 >= chance * 1000) return;
        var crew = Aboard(s).Where(p => !IsRaider(p)).ToList(); if (!crew.Contains(owner)) crew.Add(owner); var st0 = Econ.St(st.Id); var found = new List<string>();
        foreach (var (g, why) in f.Law.Contraband)
        {
            int hold = Math.Max(0, s.Cargo.GetValueOrDefault(g) - SealedOf(owner, g)); if (hold > 0) { AddCargo(s, g, -hold); Book(owner, st, $"{hold} {Items.Get(g).Name.ToLower()} in the hold of {s.Name} ({why})", Math.Max(Civ.ContrabandLeast, (int)(Civ.ContrabandTimes * st0.Mid(g) * hold)), Civ.ContrabandRep); found.Add(g); }
            foreach (var p in crew) if (p.Bag.GetValueOrDefault(g) is > 0 and var n) { p.Give(g, -n); Book(p, st, $"{n} {Items.Get(g).Name.ToLower()} carried aboard ({why})", Math.Max(Civ.ContrabandLeast, (int)(Civ.ContrabandTimes * st0.Mid(g) * n)), Civ.ContrabandRep); found.Add(g); }
        }
        if (found.Count == 0 && f.Cleared.Length > 0) foreach (var p in crew) if (p.Online && p.Listening) Event("radio", p.Id, 0, $"{st.Name} customs, {f.Name}\n{f.Cleared[(int)(Rng.Hash((ulong)Now, st.Id) % (ulong)f.Cleared.Length)]}");
        if (found.Count > 0) Tidy();
    }
    readonly Dictionary<string, double> _lastCrime = new();
    /// <summary>Whether this crime by this person was booked within the last so many seconds: one burst of fire or one scrape along a wall is one fine.</summary>
    bool Recent(string key, double within) { if (_lastCrime.TryGetValue(key, out var t) && Now - t < within) return true; _lastCrime[key] = Now; return false; }
    /// <summary>A gun fired aboard a station, where it is heard on the concourse. Aboard one's own ship it is nobody's business but the ship's.</summary>
    void Fired(Player p) { if (Mirror || IsRaider(p) || Site(p.Frame) is not { Def: "station" } st || Recent(p.Id + "shot", 60)) return; Book(p, st, $"firing a weapon aboard {st.Name}", Civ.ShotFine, Civ.ShotRep); }
    /// <summary>A person shot aboard a station, or a ship berthed at one.</summary>
    void Assaulted(Player who, Player hit, string frame) { if (Mirror || IsRaider(who) || IsRaider(hit) || Jurisdiction(frame) is not { } st || Recent(who.Id + "hit" + hit.Id, 60)) return; Book(who, st, $"shooting {hit.Name} aboard {st.Name}", Civ.AssaultFine, Civ.AssaultRep); }
    /// <summary>A ship striking a station hard. The owner answers for it.</summary>
    void Rammed(Ship s, SiteDef st, double speed) { if (Mirror || st.Def != "station" || speed <= Civ.RamSpeed || Who(s.Owner) is not { } p || Recent(s.Id + "ram", 10)) return; Book(p, st, $"striking {st.Name} at {speed:0} m/s", Civ.RamFine + (int)(Civ.RamPerMs * speed), Civ.RamRep); }

    // ---- people on the radio, once a second
    void Civics()
    {
        if (Mirror) return;
        foreach (var p in People)
        {
            foreach (var f in p.Civic.Fines) if (!f.Told && Now - f.At >= Civ.Grace) { f.Told = true; var fd = Civ.Of(f.Faction); Event("radio", p.Id, 0, $"{fd.Name}\nWarrant issued on your transponder for an unpaid fine of {f.Amount:#,0} cr ({f.Why}).{(fd.Law.BarsWanted ? $" {char.ToUpper(fd.Short[0])}{fd.Short[1..]} stations will refuse you docking until it is paid." : "")}"); }
            if (Mine(p) is not { } s || p.Frame != s.Id && !(s.Dock != DockState.Free && p.Frame == s.DockedAt)) continue; Enter(s.SysId);   /* the stations of the system she is in */
            var near = s.Dock != DockState.Free ? Site(s.DockedAt) : Nearest(s.Pos, Civ.HailRange) is { Def: "station" } n ? n : null; if (near == null || near.Faction == "") continue;
            var space = s.SysId + "/" + near.Faction;   /* the same power's space at another star is another space, with its own traffic control */
            if (p.Space == null || s.Dock != DockState.Free) { p.Space = space; continue; }   // nothing said at the start, or while berthed
            if (p.Space == space) continue; p.Space = space; var fac = Civ.Of(near.Faction); if (fac.Hails.Length == 0 || !p.Listening) continue;
            var line = fac.Hails[(int)(Rng.Hash((ulong)(Now / 60), p.Id) % (ulong)fac.Hails.Length)]; var st = StandingOf(p, fac.Name); if (st != Standing.Neutral) line += $" Transponder reads {Civ.Word(st).ToLower()}."; if (Wanted(p, fac.Name)) line += " There is a warrant on it.";
            Event("radio", p.Id, 0, $"{near.Name} control\n{line}");
        }
        Enter(StarSystem.Home);
    }

    /// <summary>What a station's security officer says: their faction's law, and what they make of your transponder.</summary>
    string Security(Player p, SiteDef site, Rng r)
    {
        var f = Civ.Of(site.Faction); if (f.Security.Length == 0) return $"This is {site.Faction} jurisdiction. Keep the arms trade in the crates.";
        if (Wanted(p, f.Name)) return $"There's a warrant on your transponder. {Owed(p, f.Name):#,0} credits. The credit office takes payment; I'd go there before I went anywhere else.";
        if (Owed(p, f.Name) > 0) return $"You owe {f.Short} {Owed(p, f.Name):#,0} credits in fines. Pay before the day is out.";
        var s = StandingOf(p, f.Name); if (s >= Standing.Trusted && r.Chance(40)) return s == Standing.Honoured ? "Your transponder reads honoured. I'm to help you with anything you need." : "Your transponder reads trusted here. That opens doors. Not all of them.";
        if (s <= Standing.Distrusted && r.Chance(50)) return "Your transponder reads distrusted. I'll be watching you, and so will customs.";
        return r.Pick(f.Security);
    }
}
