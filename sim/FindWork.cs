namespace ColdBlack.Sim;

/// <summary>Doing something with what was found: a ship in distress helped or her crew taken off, a cargo pod's marked crates returned or kept, a data cache read into the survey.</summary>
public partial class World
{
    // ---- tuning (first guesses for the balance pass)
    /// <summary>How near a ship in distress must be to pass anything across, m, and how closely her speed must be matched, m/s.</summary>
    public const double HailReach = 2000, HailMatch = 25;
    /// <summary>How far a distress call reaches a ship coming near, m; how near a ship's sensors must pass a probe to read its cache, m.</summary>
    public const double CallReach = 40000, CacheReach = 3000;
    /// <summary>Standing for helping a ship in distress, and for bringing her crew in.</summary>
    public const double AidRep = 3, PassageRep = 2;
    /// <summary>How long passengers wait to be set down, s.</summary>
    public const double PassageTime = 4 * 3600;
    /// <summary>Marked cargo: what its owners pay to have it back (a share of its worth, and a little more), how long they wait, s, and what keeping it costs where their law holds.</summary>
    public const double ReturnShare = 0.3, ReturnTime = 6 * 3600, TheftTimes = 1.5, TheftRep = -4; public const int TheftLeast = 300;
    /// <summary>What a lost probe's data cache adds to the guild's pay for a survey, before distance.</summary>
    public const int CachePay = 150;

    /// <summary>The pilot asks for clearance with a ship in distress as the target: the hail. Within reach and with her speed matched, what she needs is passed across and paid for, or her crew come aboard. True if the target was a ship in distress.</summary>
    bool Hailed(Ship s)
    {
        if (FindAt(s.Target) is not { Kind: "beacon" } f) return false; var b = Ship_(f.Ship); bool quiet = Recent(s.Id + "hail", 4);
        if (f.Done || b == null) { if (!quiet) Say(s, $"{f.Site.Name}: nobody answers"); return true; }
        double d = (b.Pos - s.Pos).Length, dv = (b.Vel - s.Vel).Length;
        if (d > HailReach) { if (!quiet) Say(s, $"Hailing the {b.Name}: {Km(d)} off. Come within {HailReach / 1000:0} km to pass anything across"); return true; }
        if (dv > HailMatch) { if (!quiet) Say(s, $"Hailing the {b.Name}: match her speed first, {dv:0} m/s apart"); return true; }
        if (Who(s.Owner) is { } p) Aid(s, p, f, b); return true;
    }
    /// <summary>What she needs, from the tanks, the hold or the owner's pack, paid for with standing besides; or, when that is not aboard or her drive is gone, her crew taken off as passengers to the next station.</summary>
    void Aid(Ship s, Player p, Find f, Ship b)
    {
        string say(string t) => $"{b.Name}\n{t}";
        bool has = f.Need switch { "evac" => false, "fuel" => s.Fuel >= f.Qty + 1, "air" => s.Air - f.Qty >= s.AirMax * 0.25, _ => s.Cargo.GetValueOrDefault(f.Need) + p.Bag.GetValueOrDefault(f.Need) >= f.Qty };
        if (has)
        {
            switch (f.Need) { case "fuel": s.Fuel -= f.Qty; b.Fuel += f.Qty; break; case "air": s.Air -= f.Qty; b.Air = Math.Min(b.AirMax, b.Air + f.Qty); break; default: { int a = Math.Min(f.Qty, s.Cargo.GetValueOrDefault(f.Need)); if (a > 0) AddCargo(s, f.Need, -a); if (f.Qty > a) p.Give(f.Need, a - f.Qty); Tidy(); break; } }
            f.Done = true; f.Gone = Now + 15; s.Note(Now, $"Gave {NeedName(f)} to the {b.Name}, in distress"); b.Note(Now, $"{NeedName(f)} from the {s.Name}. Under way");
            foreach (var q in People) if (q.Frame == s.Id || q == p) Event("radio", q.Id, 0, say($"That's it across. You've saved our skins. {f.Pay:#,0} on its way, and we'll tell {(f.Faction == "" ? "anybody who asks" : Civ.Of(f.Faction).Short)} who stopped. Lighting the drive now."));
            Earn(p, f.Pay, $"help for the {b.Name}, in distress", s); Repute(p, f.Faction, AidRep, $"helping the {b.Name}, in distress"); return;
        }
        var st = Sys.Sites.Where(x => x.Def == "station" && x.Ground == "").MinBy(x => (SiteNow[x.Id].pos - s.Pos).Length) ?? Sys.Sites.FirstOrDefault(x => x.Def == "station");
        if (st == null) { if (!Recent(s.Id + "sit", 30)) foreach (var q in People) if (q.Frame == s.Id || q == p) Event("radio", q.Id, 0, say($"You've no {NeedName(f)} to spare, and there's nowhere near to take us. We'll sit tight. Somebody will come.")); return; }
        int crew = f.Need == "evac" ? f.Qty : 2, pay = f.Need == "evac" ? f.Pay : 300 + crew * 120;
        p.Jobs.Add(new Contract { Id = $"{f.Sys}/fj{_nextFind++}", Kind = "passage", To = st.Id, Client = st.Companies.FirstOrDefault() ?? "", Faction = f.Faction, Qty = crew, Pay = pay, Expires = Now + PassageTime, Title = $"Passage: the crew of the {b.Name}, {crew} of them, to the next station you dock at" }); Sign(p, p.Jobs[^1], s);
        f.Done = true; b.Note(Now, $"Abandoned. Her crew went across to the {s.Name}"); s.Note(Now, $"Took the crew of the {b.Name} aboard");
        foreach (var q in People) if (q.Frame == s.Id || q == p) Event("radio", q.Id, 0, say(f.Need == "evac" ? $"Coming across now, all {crew} of us. Set us down anywhere with a bar and we'll pay {pay:#,0} for the ride." : $"No {NeedName(f)} aboard? Then take us off her. {crew} of us, coming across. {pay:#,0} for the ride to wherever you dock next."));
    }
    /// <summary>Docked at any station: passengers taken off a ship in distress go ashore and pay.</summary>
    void Disembark(Ship s, SiteDef st)
    {
        if (Mirror || Who(s.Owner) is not { } p) return;
        foreach (var c in p.Jobs.Where(c => c.Kind == "passage").ToList()) { p.Jobs.Remove(c); Say(s, $"The {c.Qty} you took off a ship in distress go ashore at {st.Name}. {c.Pay:#,0} cr for the passage"); Earn(p, c.Pay, "passage for a crew in distress", s, c); Repute(p, c.Faction, PassageRep, "bringing in a crew in distress"); }
    }
    /// <summary>A job from a find given up or run out: passengers find another way, at no cost; marked cargo not returned has been kept, which is theft where its owner's law holds. False for any other job.</summary>
    bool FindQuit(Player p, Contract c, string why)
    {
        if (c.Kind == "passage") { p.Jobs.Remove(c); Tell(p, $"{(why == "" ? "You told them to find another way" : "They gave up waiting")}: {c.Title}"); return true; }
        if (c.Kind != "return") return false; p.Jobs.Remove(c); var st = Site(c.To); var name = Items.Has(c.Good) ? Items.Get(c.Good).Name.ToLower() : c.Good;
        if (st != null && Civ.Of(st.Faction).Lawful) Book(p, st, $"keeping {c.Qty} {name} marked by {st.Name}", Math.Max(TheftLeast, (int)((Items.Has(c.Good) ? Items.Get(c.Good).Price : 0) * c.Qty * TheftTimes)), TheftRep);
        else Tell(p, $"Nobody's law reaches that far: the {name} is yours"); return true;
    }
    /// <summary>A crate with an owner's mark taken up: a job to return it, which pays a finder's share; kept past the time, it is theft.</summary>
    void Claimed(Player p, Drop d)
    {
        var mark = d.Mark; d.Mark = ""; if (Site(mark) is not { } st || d.Items.Count == 0) return; var (good, n) = d.Items.First(); if (!Items.Has(good)) return; int reward = 100 + (int)(Items.Get(good).Price * n * ReturnShare); var name = Items.Get(good).Name.ToLower();
        var c = p.Jobs.FirstOrDefault(x => x.Kind == "return" && x.To == mark && x.Good == good);
        if (c != null) { c.Qty += n; c.Pay += reward; } else { c = new Contract { Id = $"{StarSystem.SystemOf(mark)}/fj{_nextFind++}", Kind = "return", To = mark, Good = good, Qty = n, Pay = reward, Client = st.Companies.FirstOrDefault() ?? "", Faction = st.Faction, Expires = Now + ReturnTime }; p.Jobs.Add(c); Sign(p, c); }
        c.Title = $"Return marked cargo: {c.Qty} {name} to {st.Name}"; Tell(p, $"The crate carries the owner's mark of {st.Name}. They pay {c.Pay:#,0} cr to have it back within {Left(c.Expires - Now)}; kept, it is theft under {Civ.Of(st.Faction).Short} law");
    }

    /// <summary>A ship in distress calls whoever comes near, once to each ship.</summary>
    void Calls(Find f, D3 at)
    {
        if (Ship_(f.Ship) is not { } b) return;
        foreach (var s in Ships)
        {
            if (s.SysId != f.Sys || s.Destroyed || Distressed(s) || Who(s.Owner) is null || (s.Pos - at).Length > CallReach || f.Told.Contains(s.Id)) continue; f.Told.Add(s.Id);
            string line = f.Need switch { "fuel" => $"Our tanks are dry. {f.Qty} units of fuel would see us to a station. We can pay {f.Pay:#,0}. Come alongside and hail us.", "air" => $"Our oxygen plant has failed and the tanks are nearly out. {f.Qty} units of air would keep us breathing till we're in. {f.Pay:#,0} for it. Come alongside and hail us.",
                "evac" => $"Our drive's burned out and there's no fixing it out here. {f.Qty} of us aboard. Take us off her and we'll pay {f.Pay:#,0} for the passage.", _ => $"We need {NeedName(f)} to get her going again. {f.Pay:#,0} if you have it. Come alongside and hail us." };
            foreach (var q in People) if ((q.Frame == s.Id || q.Id == s.Owner) && q.Listening) Event("radio", q.Id, 0, $"{b.Name}, distress call\n{line}");
        }
    }
    /// <summary>A lost probe's data cache is read by the sensors of a ship passing close: once for each pilot, into their survey of the system if nobody has charted it.</summary>
    void ReadCache(Find f, D3 at)
    {
        foreach (var s in Ships)
        {
            if (s.SysId != f.Sys || s.Destroyed || Who(s.Owner) is not { } p || f.Read.Contains(p.Id) || (s.Pos - at).Length > (Active(ScanOf(s)) ? CacheFar : CacheReach) || !s.D("sensors").Powered) continue;   /* an active scan picks a cache out from far off */ f.Read.Add(p.Id);
            if (ChartedStar(f.Sys) && !Surveying(p, f.Sys)) { Say(s, $"Sensors: {f.Site.Name} read. Nothing in it the guild has not got"); continue; }
            SurveyOf(p, f.Sys).Caches++; Say(s, $"Sensors: {f.Site.Name} read. Its survey data goes to the guild with yours"); foreach (var q in People) if (q.Frame == s.Id || q == p) Event("signal", q.Id, 1, f.Site.Name);
        }
    }

    /// <summary>The console's "find": something of a kind picked up near the ship now, as if she had just come out of a jump.</summary>
    string FindCheat(Ship s, string kind)
    {
        if (kind is not ("beacon" or "wreck" or "pod" or "seam" or "cache")) return "find beacon|wreck|pod|seam|cache"; if (s.Dock != DockState.Free || s.Landed) return "Undock first";
        var was = SysHere; Enter(s.SysId); try { var r = new Rng(Rng.Hash(Seed, "findcheat" + _nextFind)); var f = Spawn(s, kind, ref r); if (f == null) return "Nowhere clear near here"; Report(s, f); return $"{f.Site.Name}, {Km((SiteNow[f.Id].pos - s.Pos).Length)} off"; } finally { Enter(was); }
    }
}
