using ColdBlack.Sim; using ColdBlack.Net;

/// <summary>Players lying in wait and bounties (<c>sim/Holdups.cs</c>, <c>sim/Bounties.cs</c>): a player hails another with the same demand, countdown and answers a pirate crew uses, the law answers in faction space and not in the wild, the server's rules spare players' ships where they say,
/// bounties are posted, listed, claimed, collected and run out, no kill pays a hunter and target in league more than it cost them, and all of it survives a save, hostile commands and the wire.</summary>
static class BountyTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    static void Do(World w, Player p, string line) { w.Submit(p.Id, new CCheat(line)); w.Tick(); }
    static void Trade(World w, Player p, string what, string id = "", int n = 1) { w.Submit(p.Id, new CTrade(what, id, n)); w.Tick(); }
    static void Hail(World w, Player p, string what, string id = "", int n = 0) { w.Submit(p.Id, new CHail(what, id, n)); Run(w, 0.2); }
    static void Trigger(World w, Player p, bool fire = true) => w.Submit(p.Id, new CInput(new() { Fire = fire }));
    static string Told(World w, Player p) => string.Join(" | ", w.Events.Where(e => e.Who == p.Id && e.Kind is "msg" or "radio").Select(e => e.Text.Replace("\n", ": ")));
    /// <summary>Another player with their own ship, mended and in its pilot seat, so far ahead of this one (or where the game put her, with no ship given).</summary>
    static (Player q, Ship t) Other(World w, Ship? s, double dist, string name = "Rhea")
    {
        var q = w.Join(name); w.Connect(q, true); var t = w.Fleet(q).First(); Fix(t); t.Dock = DockState.Free; t.DockedAt = ""; t.Cargo.Clear(); t.Assist = true;
        if (s != null) { t.SysId = s.SysId; t.Pos = s.Pos + s.Rot * new D3(0, 0, -dist); t.Rot = s.Rot; t.Vel = t.Vel = s.Vel; t.RefVel = s.RefVel; t.AngVel = D3.Zero; w.Moved(t); }
        q.Frame = t.Id; q.Walking = true; q.Seated = true; q.Pos = t.Def.Seat; q.Vel = D3.Zero; q.Up = D3.Up; q.Credits = 5000; q.SuitOn = true; q.SuitO2 = q.SuitHull = 100; return (q, t);
    }
    /// <summary>The hunter's ship so far astern of the other's, nose on her, guns and shells aboard.</summary>
    static void Behind(World w, Player p, Ship s, Ship t, double dist)
    {
        s.Rot = t.Rot; s.Pos = t.Pos - t.Rot * new D3(0, 0, -dist); s.Vel = t.Vel; s.RefVel = t.RefVel; s.AngVel = D3.Zero; s.Assist = false; t.Assist = false; t.Throttle = 0; w.Moved(s);
        s.Rearm(); s.Guns[0] = s.Guns[1] = "autocannon"; s.Cargo["shells"] = 600; s.Grid.Fix(s.Cargo, World.HoldSlots); Run(w, 0.2);
    }
    /// <summary>Out near home's first station, so far off, moving with it.</summary>
    static void NearStation(World w, Ship s, double dist) { var (at, v) = w.SiteNow[w.Sys.Ref("st0")]; s.Pos = at + new D3(0.3, 0.1, 1).Norm() * dist; s.Vel = s.RefVel = v; s.Rot = Quat.Look((at - s.Pos).Norm(), D3.Up); w.Moved(s); }
    static Star Wild(World w) => w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild);
    static string Home(World w) => w.Sys.Sites.First(x => x.Id == w.Sys.Ref("st0")).Faction;

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("pvp: a player lying in wait off a star's arrival point sees a ship come out of a jump and hails her with the pirates' demand, panel and countdown; credits sent go to the hailer; ignored, the fight is the hailer's, reads hostile, goes on the chart and books nothing in the wild", () =>
        {
            var (w, p, s) = HostileTests.Out(); w.Rules.Protect = Protection.PvP; var wild = Wild(w); w.TrapRolled[wild.Id] = w.Now + 1e7; int c0 = p.Credits;
            Do(w, p, "star " + wild.Id); var arrive = s.Pos; var orbit = s.Vel; Run(w, 0.3);
            var (q, t) = Other(w, null, 0); t.Cargo["electronics"] = 10; s.Pos = arrive + s.Rot * new D3(2500, 0, 0); s.Vel = s.RefVel = orbit; w.Moved(s);   /* holding off the arrival point */
            Do(w, q, "star " + wild.Id); Run(w, 0.3); w.Events.Clear();
            Is(t.SysId == wild.Id && (t.Pos - s.Pos).Length < World.DemandReach && w.SpaceLaw(t).faction == "", $"she came out {(t.Pos - s.Pos).Length:0} m off, in {t.SysId}");
            Is(w.Contacts(s).Any(c => c.Id == t.Id && c.Kind == "ship"), "the sensors do not show her arriving");
            Hail(w, p, "demand", t.Id, 2000); var g = w.WingsOn(t).FirstOrDefault();
            Is(g is { Kind: "player", Open: true, Demand: 2000 } && s.Demand == 2000 && s.Foe == t.Id && s.Stance == Stances.Hailing && s.TakesCredits && Math.Abs(s.Due - (w.Now + World.PirateWait)) < 0.5, $"no demand: {g?.Kind} {s.Demand} {s.Stance}; {Told(w, p)}");
            Is(w.Ships.FirstOrDefault(x => x.Foe == t.Id && x.Due > 0 && x.Stance == Stances.Hailing && !x.Destroyed) == s, "the mark's panel would not show the hail");
            Is(Told(w, q).Contains("cargo hatch") && Told(w, q).Contains("transponder reads T"), "the mark heard nothing: " + Told(w, q)); Is(p.Civic.Fines.Count == 0, "booked in the wild"); Is(w.Piracy.TryGetValue(wild.Id, out var sg) && sg.Players == 1, "not on the chart");
            Hail(w, q, "pay"); Is(q.Credits == 3000 && p.Credits == c0 + 2000 && !w.Wings.Contains(g!) && s.Demand == 0 && s.Stance == Stances.None, $"paid: {q.Credits}, the hailer has {p.Credits - c0}, stance {s.Stance}");
            // again, and ignored: the countdown runs out and it is the hailer's call
            Run(w, 21); w.Events.Clear(); Hail(w, p, "demand", t.Id, 1500); var g2 = w.WingsOn(t).First(); Run(w, World.PirateWait + 1);
            Is(g2.Stage == Wing.Fight && s.Stance == Stances.Hostile && s.Demand == 0 && Told(w, p).Contains("Time's up"), $"stage {g2.Stage}, stance {s.Stance}: {Told(w, p)}"); Is(w.Contacts(t).Any(c => c.Id == s.Id && c.Kind == "hostile"), "she does not read the hailer as hostile");
            Is(!w.Events.Any(e => e.Kind == "gun"), "somebody fired by themselves"); Hail(w, q, "pay"); Is(q.Credits == 3000 - 1500 && !w.Wings.Contains(g2), $"could not pay once it was a fight: {q.Credits}");
            // and fought
            Run(w, 21); Hail(w, p, "demand", t.Id, 1500); Hail(w, q, "refuse"); Is(w.WingsOn(t).FirstOrDefault()?.Stage == Wing.Fight && Told(w, p).Contains("refused"), "refusing did not tell the hailer");
            Behind(w, p, s, t, 500); t.Hull = 3; Trigger(w, p); Run(w, 2); Trigger(w, p, false); Run(w, 0.3);
            Is(t.Destroyed && p.Civic.Fines.Count == 0, $"the kill: destroyed {t.Destroyed}, fines {p.Civic.Fines.Count}"); Is(!w.Wings.Any(x => x.Kind == "player"), "the demand outlived her");
        });
        T("pvp in faction space: a demand there is extortion, booked by the law; cargo put out of the hatch lies for the hailer to pick up; firing on her is assault", () =>
        {
            var (w, p, s) = HostileTests.Out(); w.Rules.Protect = Protection.PvP; NearStation(w, s, 20000); Run(w, 0.3); var (q, t) = Other(w, s, 3000); t.Cargo["electronics"] = 12; Run(w, 0.3); w.Events.Clear(); var f = Home(w);
            Is(w.SpaceLaw(t).faction == f && Civ.Of(f).Lawful, "not lawful space"); Hail(w, p, "demand", t.Id, 1200);
            Is(p.Civic.Fines.Count == 1 && p.Civic.Fines[0].Faction == f && p.Civic.Fines[0].Why.StartsWith("demanding cargo") && p.Civic.Fines[0].Amount == (int)Math.Round(World.ExtortFine * Civ.Of(f).Law.Fines), $"fines: {string.Join("; ", p.Civic.Fines.Select(x => x.Why))}");
            w.Submit(q.Id, new CShip("dock")); Run(w, 0.3); var pod = w.Finds.FirstOrDefault(x => x.Site?.Name == $"Jettisoned: {t.Name}");
            Is(pod != null && t.Cargo.GetValueOrDefault("electronics") < 12 && (12 - t.Cargo.GetValueOrDefault("electronics")) * Items.Get("electronics").Price >= 1200, $"dumped {12 - t.Cargo.GetValueOrDefault("electronics")}");
            Is(s.Target == pod!.Id && !w.Wings.Any(x => x.Kind == "player") && s.Demand == 0 && Told(w, p).Contains("crates"), $"the hailer was not shown the crates: target {s.Target}; {Told(w, p)}"); Is(w.Lying(pod.Id).Count > 0, "no crates");
            Behind(w, p, s, t, 500); Trigger(w, p); Run(w, 1); Trigger(w, p, false); Run(w, 0.3); Is(t.Hull < 100 && p.Civic.Fines.Any(x => x.Why.StartsWith("firing on")), $"hull {t.Hull:0}, fines {string.Join("; ", p.Civic.Fines.Select(x => x.Why))}");
            Is(w.Contacts(t).Any(c => c.Id == s.Id && c.Kind == "hostile"), "the shooter does not read hostile"); Run(w, World.AggroFor + 2); Is(s.Stance == Stances.None && s.Foe == "", "she reads hostile long after the shooting");
        });
        T("pvp server rules: a protected server, one that keeps the peace in lawful space, an absent player on one that keeps the absent safe, and a new pilot are spared demands, guns and bounties; going for somebody ends one's own protection", () =>
        {
            var (w, p, s) = HostileTests.Out(); var (q, t) = Other(w, s, 3000); Run(w, 0.2);
            Hail(w, p, "demand", t.Id, 1000); Is(!w.Wings.Any() && Told(w, p).Contains("spares players' ships"), "a PvE server let a demand through: " + Told(w, p)); w.ToClinic(p, "home/st0"); p.Credits = 50000; Trade(w, p, "bounty", q.Id, 5000); Is(w.Bounties.Count == 0 && p.Credits == 50000, "a bounty on a player on a PvE server");
            w.Players[0].Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; w.Events.Clear();
            w.Rules.Protect = Protection.OfflineSafe; w.Connect(q, false); Hail(w, p, "demand", t.Id, 1000); Is(!w.Wings.Any() && Told(w, p).Contains("away"), "an absent player hailed: " + Told(w, p)); w.Connect(q, true); q.Frame = t.Id; q.Seated = true; q.Pos = t.Def.Seat;
            w.Rules.Protect = Protection.PvP; w.Rules.LawfulPvP = false; Is(w.SpaceLaw(t).faction != "", "home is not lawful"); w.Events.Clear(); Hail(w, p, "demand", t.Id, 1000); Is(!w.Wings.Any() && Told(w, p).Contains("lawful space"), "hailed in lawful space with the peace kept: " + Told(w, p));
            Behind(w, p, s, t, 500); Trigger(w, p); Run(w, 1); Trigger(w, p, false); Run(w, 0.2); Is(t.Hull == 100 && p.Civic.Fines.Count == 0, $"guns in lawful space with the peace kept: hull {t.Hull:0}");
            w.Rules.LawfulPvP = true; q.Fresh = 600; w.Events.Clear(); Hail(w, p, "demand", t.Id, 1000); Is(!w.Wings.Any() && Told(w, p).Contains("new pilot"), "a new pilot hailed: " + Told(w, p));
            Trigger(w, p); Run(w, 1); Trigger(w, p, false); Run(w, 0.2); Is(t.Hull == 100, "a new pilot's ship hurt"); Run(w, 25); Hail(w, q, "demand", s.Id, 1000); Is(q.Fresh == 0 && w.WingsOn(s).Any(x => x.Kind == "player"), $"a new pilot's own demand: fresh {q.Fresh}, {Told(w, q)}");
            var w2 = World.Empty(7, false); var a = w2.Join("Ada"); Is(a.Fresh == w2.Rules.Fresh * 3600 && a.Fresh > 0, $"a new pilot's protection: {a.Fresh}"); w2.Connect(a, true); Run(w2, 3.1); Is(a.Fresh >= w2.Rules.Fresh * 3600 - 4 && a.Fresh <= w2.Rules.Fresh * 3600 - 2, $"protection did not run down with play: {a.Fresh}");
            w2.Connect(a, false); double f0 = a.Fresh; Run(w2, 3); Is(a.Fresh == f0, "protection ran down while away"); w2.Rules.Fresh = 0; Is(w2.Join("Bo").Fresh == 0, "protection with none set");
        });
        T("bounties: posted at a station with the money held and a fee (not on oneself, crew or a syndicate mate, not under the least), listed with where the power last read the target, marked on sensors, claimed by destroying her, collected only at the power's stations, run out with part refunded", () =>
        {
            var (w, p, s) = HostileTests.Out(); w.Rules.Protect = Protection.PvP; NearStation(w, s, 40000); var (q, t) = Other(w, s, 2000); var f = Home(w);
            var r = w.Join("Ines"); w.Connect(r, true); w.ToClinic(r, "home/st0"); r.Credits = 50000; var m = w.Join("Moss"); w.Connect(m, true);
            Trade(w, r, "bounty", r.Id, 5000); Trade(w, r, "bounty", q.Id, 500); Trade(w, r, "bounty", q.Id, 2000000); r.Crew.Add(m.Id); Trade(w, r, "bounty", m.Id, 5000); r.Crew.Clear();
            w.Submit(r.Id, new CSyn("found", "", "Ines Co")); w.Tick(); w.Submit(r.Id, new CSyn("invite", m.Id)); w.Tick(); w.Submit(m.Id, new CSyn("accept", w.SynOf(r.Id)!.Id)); w.Tick(); Trade(w, r, "bounty", m.Id, 5000);
            Is(w.Bounties.Count == 0 && r.Credits == 50000, $"refused bounties went up: {string.Join(", ", w.Bounties.Select(b => b.Name + " " + b.Amount))}, credits {r.Credits}");
            w.Events.Clear(); Trade(w, r, "bounty", q.Id, 5000); var b = w.Bounties.SingleOrDefault();
            Is(b != null && b.Target == q.Id && b.Faction == f && b.By == r.Id && b.Amount == 5000 && r.Credits == 50000 - 5000 - World.Fee(5000) && World.Fee(5000) == 500 && b.Until > w.Now + World.BountyFor - 5, $"posted: {b?.Amount} with {b?.Faction}, paid {50000 - r.Credits}");
            Is(Told(w, q).Contains("bounty"), "the target was not told"); Trade(w, r, "bounty", q.Id, 3000); Is(w.Bounties.Count == 1, "two bounties from one poster on one target");
            Run(w, 2.2); Is(w.Spots.TryGetValue(q.Id + "|" + f, out var sp) && sp.Star == "home", "the power's stations did not read her transponder"); Is(w.Contacts(s).Any(c => c.Id == t.Id && c.Kind == "wanted"), "the sensors do not mark her wanted");
            Is(!w.Spots.ContainsKey(p.Id + "|" + f), "a transponder with no price on it was logged");
            // claimed: she is an uninsured starter Kestrel and has no other ship, so the kill is worth to her what the yard's replacement costs
            int cr = p.Credits; w.Sink(t, "test fire", p.Id, s); Is(t.Destroyed && p.Rewards.Count == 1 && p.Rewards[0].Amount == 5000 && p.Rewards[0].Faction == f && !w.Bounties.Contains(b!) && p.Credits == cr, $"claims: {string.Join(", ", p.Rewards.Select(x => x.Amount))}");
            Is(Told(w, r).Contains("claimed in full"), "the poster was not told");
            var other = w.Sys.Sites.FirstOrDefault(x => x.Def == "station" && x.Ground == "" && x.Faction != f && Civ.Of(x.Faction).Lawful); if (other != null) { w.ToClinic(p, other.Id); Trade(w, p, "bounties"); Is(p.Credits == cr && p.Rewards.Count == 1, "collected from another power"); }
            w.ToClinic(p, "home/st0"); Trade(w, p, "bounties"); Is(p.Credits == cr + 5000 && p.Rewards.Count == 0, $"not collected: {p.Credits - cr}");
            // run out: three quarters of what is left comes back
            Trade(w, r, "bounty", q.Id, 8000); int rc = r.Credits; w.Now += World.BountyFor + 1; Run(w, 1.2); Is(!w.Bounties.Any(x => x.By == r.Id) && r.Credits == rc + 6000 && Told(w, r).Contains("run out"), $"expired: {w.Bounties.Count} left, refunded {r.Credits - rc}");
            var v = World.Load(w.Save()); Is(v.Players.First(x => x.Id == r.Id).Credits == r.Credits && v.Bounties.Count == w.Bounties.Count && v.Bounties.All(x => x.Warrant && x.Target == p.Id), "the save differs");
        });
        T("bounties: a power posts its own on a player it holds a warrant on; firing on her in its space is no crime; a hunter's fire that disables her brings its police to take her in, and the claim is what they took; paid fines withdraw it; a pirate's bounty is collected the same way", () =>
        {
            var (w, p, s) = HostileTests.Out(); w.Rules.Protect = Protection.PvP; NearStation(w, s, 20000); var (q, t) = Other(w, s, 600); var f = Home(w); q.Credits = 20000;
            q.Civic.Fines.Add(new Fine { Faction = f, Why = "test", Where = "home", Amount = 8000, At = w.Now - Civ.Grace - 10, Told = true }); w.Let[q.Id + "|" + f] = w.Now + 1e6; Run(w, 1.2); var b = w.WarrantOn(q, f);
            Is(b != null && b.Amount == 4000 && b.Warrant && b.Faction == f, $"the power's own bounty: {b?.Amount}"); Is(w.Contacts(s).Any(c => c.Id == t.Id && c.Kind == "wanted"), "not marked wanted");
            Behind(w, p, s, t, 500); t.Hull = 40; Trigger(w, p); for (int k = 0; k < 400 && t.Hull >= World.CaptureHull; k++) w.Tick(); Trigger(w, p, false); Run(w, 0.3);
            Is(t.Hull < World.CaptureHull && !t.Destroyed && p.Civic.Fines.Count == 0, $"firing on the wanted: hull {t.Hull:0}, fines {string.Join("; ", p.Civic.Fines.Select(x => x.Why))}");
            var g = w.Wings.FirstOrDefault(x => x.Mark == t.Id && x.Law); Is(g != null && g.Hunter == p.Id, "no patrol came to take her in"); for (int k = 0; k < 900 && !g!.Open; k++) Run(w, 0.1); Is(g!.Open, $"the patrol never hailed: stage {g.Stage}");
            Hail(w, q, "submit"); Run(w, 8); Is(q.Civic.Fines.Count == 0 && q.Credits == 20000 - 8000 - 4000, $"not taken in (or not charged the bounty): fines {q.Civic.Fines.Count}, credits {q.Credits}");
            Is(p.Rewards.Count == 1 && p.Rewards[0].Amount == 4000 && p.Rewards[0].Faction == f, $"the hunter's claim: {string.Join(", ", p.Rewards.Select(x => x.Amount))}"); Run(w, 1.2); Is(w.WarrantOn(q, f) == null, "the bounty stands after the fines are paid");
            // a pirate destroyed in the power's space: the standing bounty, collected at its board
            var pg = w.Muster("pirate", s, 3000, size: 1)!; var pi = w.Ship_(pg.Ships[0])!; int cr = p.Credits; w.Sink(pi, "test", p.Id, s);
            Is(p.Rewards.Count == 2 && p.Rewards[1].Amount == World.PirateBounty && p.Rewards[1].Faction == f && p.Credits == cr, $"pirate bounty: {string.Join(", ", p.Rewards.Select(x => x.Amount))}, credits {p.Credits - cr}");
            p.Civic.Fines.Add(new Fine { Faction = f, Why = "test", Where = "home", Amount = 100, At = w.Now - Civ.Grace - 10, Told = true }); w.ToClinic(p, "home/st0"); Trade(w, p, "bounties"); Is(p.Rewards.Count == 2 && p.Credits == cr, "paid out to the wanted");
            p.Civic.Fines.Clear(); Trade(w, p, "bounties"); Is(p.Rewards.Count == 0 && p.Credits == cr + 4000 + World.PirateBounty, $"collected {p.Credits - cr}");
        });
        T("bounties: no kill pays a hunter and target in league more than it cost the target, insured or not, however many bounties are out; syndicate mates and a second kill within a day pay nothing", () =>
        {
            int cases = 0, worst = int.MinValue; var lines = new List<string>();
            for (int i = 0; i < 24; i++)
            {
                var rg = new Rng(Rng.Hash(77, (ulong)i)); var w = World.Create(7, "Hunter", false, true); w.Rules.Protect = Protection.PvP; var h = w.Players[0]; var hs = w.Ships[0];
                var (q, t) = Other(w, null, 0, "Target"); foreach (var l in new[] { "fix", "fill", "dock st0" }) Do(w, q, l); q.Credits = 200000; q.Frame = t.Id; Run(w, 0.3);
                if (rg.Chance(50)) Trade(w, q, "weapon", "autocannon", 0); if (rg.Chance(40)) Trade(w, q, "shield", "shield"); if (rg.Chance(30)) Trade(w, q, "upgrade", "Standard"); bool spare = rg.Chance(25); if (spare) { var sp = Ship.New("ship" + (800 + i), "Spare", "kestrel"); sp.Owner = q.Id; sp.Paid = World.KestrelWorth; sp.SysId = t.SysId; sp.Pos = t.Pos + new D3(0, 0, 60000); w.Ships.Add(sp); w.Moved(sp); }
                var lost = t;
                int Worth() => h.Credits + h.Rewards.Sum(x => x.Amount) + q.Credits - (int)Math.Ceiling(q.Loan.Debt) + w.Fleet(q).Sum(World.Insurable);
                int before = Worth(); bool insured = rg.Chance(60); if (insured) Trade(w, q, "insure", lost.Id); if (insured && rg.Chance(40)) Trade(w, q, "weapon", "", 0);   /* a gun sold back after insuring */
                var r = w.Join("Poster"); w.Connect(r, true); w.ToClinic(r, "home/st0"); r.Credits = 3000000; int n = (int)rg.Int(1, 3); for (int k = 0; k < n; k++) { var poster = k == 0 ? r : w.Join("Poster" + k); if (k > 0) { w.Connect(poster, true); w.ToClinic(poster, "home/st0"); poster.Credits = 3000000; } Trade(w, poster, "bounty", q.Id, (int)rg.Int(World.BountyLeast, 400000)); }
                if (rg.Chance(30)) { q.Civic.Fines.Add(new Fine { Faction = Home(w), Why = "destroying a ship", Where = "home", Amount = 15000, At = w.Now - 10 }); Run(w, 1.1); }
                Is(w.Bounties.Count(b => b.Target == q.Id) >= n, $"case {i}: the bounties did not go up");
                lost.Dock = DockState.Free; lost.DockedAt = ""; NearStation(w, lost, 30000); w.Sink(lost, "fire from the hunter", h.Id, hs);
                if (insured && World.PolicyOn(q, lost.Id) is { Lost: >= 0 }) { w.ToClinic(q, "home/st0"); Trade(w, q, "claim", lost.Id); } else if (!w.Fleet(q).Any()) { w.ToClinic(q, "home/st0"); Trade(w, q, "newship"); }
                q.Civic.Fines.Clear(); int gain = Worth() - before; cases++; worst = Math.Max(worst, gain);
                lines.Add($"case {i}: {(insured ? "insured" : "uninsured")}{(spare ? ", a second ship" : "")}, {n} bounties, claimed {h.Rewards.Sum(x => x.Amount)}, pair {(gain >= 0 ? "+" : "")}{gain}"); Is(gain < 0, lines[^1]);
                Is(h.Rewards.Sum(x => x.Amount) > 0, $"case {i}: nothing claimed at all");
                // a second kill inside the day: nothing more
                if (w.Fleet(q).FirstOrDefault() is { } again) { int had = h.Rewards.Sum(x => x.Amount); again.Dock = DockState.Free; again.DockedAt = ""; NearStation(w, again, 30000); w.Sink(again, "fire", h.Id, hs); Is(h.Rewards.Sum(x => x.Amount) == had, $"case {i}: a second kill within the day paid"); }
            }
            Console.WriteLine($"        {cases} kills in league: the pair at best {worst} cr"); foreach (var l in lines.Take(6)) Console.WriteLine("          " + l);
            // syndicate mates and crew claim nothing
            var (w2, p2, s2) = HostileTests.Out(); w2.Rules.Protect = Protection.PvP; var (q2, t2) = Other(w2, s2, 1000); var r2 = w2.Join("Poster"); w2.Connect(r2, true); w2.ToClinic(r2, "home/st0"); r2.Credits = 100000; Trade(w2, r2, "bounty", q2.Id, 9000);
            w2.Submit(p2.Id, new CSyn("found", "", "Hunters")); w2.Tick(); w2.Submit(p2.Id, new CSyn("invite", q2.Id)); w2.Tick(); w2.Submit(q2.Id, new CSyn("accept", w2.SynOf(p2.Id)!.Id)); w2.Tick();
            w2.Sink(t2, "fire", p2.Id, s2); Is(p2.Rewards.Count == 0 && w2.Bounties.Single().Amount == 9000, "a syndicate mate claimed");
            var (q3, t3) = Other(w2, s2, 1500, "Crewman"); Trade(w2, r2, "bounty", q3.Id, 9000); q3.Crew.Add(p2.Id); w2.Sink(t3, "fire", p2.Id, s2); Is(p2.Rewards.Count == 0, "crew claimed");
        });
        T("pvp and bounties: demands, bounties, claims and sightings survive a save and load, and carry on exactly as the world they came from", () =>
        {
            var (w, p, s) = HostileTests.Out(); w.Rules.Protect = Protection.PvP; w.Rules.LawfulPvP = false; w.Rules.Fresh = 3; var wild = Wild(w); w.TrapRolled[wild.Id] = w.Now + 1e7; Do(w, p, "star " + wild.Id); var (q, t) = Other(w, s, 3000); t.Cargo["electronics"] = 8;
            var r = w.Join("Ines"); w.Connect(r, true); w.ToClinic(r, "home/st0"); r.Credits = 50000; Trade(w, r, "bounty", q.Id, 6000); p.Rewards.Add(new Reward { Faction = Home(w), Amount = 400, Why = "test", At = w.Now }); q.Fresh = 0; p.Fresh = 0;
            Hail(w, p, "demand", t.Id, 900); w.Spots[q.Id + "|" + Home(w)] = new Spot { Star = "home", At = w.Now - 50 }; Run(w, 3);
            var v = World.Load(w.Save()); foreach (var x in v.Players) x.Online = w.Who(x.Id)!.Online;
            Is(v.Rules.LawfulPvP == false && v.Rules.Fresh == 3 && v.Bounties.Count == 1 && v.Bounties[0].Amount == 6000 && v.Players[0].Rewards.Count == 1 && v.Spots.Count == 1 && v.Wings.Count(x => x.Kind == "player") == 1, "lost in the save");
            for (int i = 0; i < 600; i++) { w.Tick(); v.Tick(); } string St(World x) => $"{x.Wings.Count}|{x.Ship_(s.Id)!.Stance}|{x.Ship_(s.Id)!.Due:R}|{x.Players[0].Credits}|{x.Bounties.Count}|{string.Join(",", x.Players.Select(o => o.Fresh))}";
            Is(St(w) == St(v), $"apart after a load: {St(w)} / {St(v)}");
        });
        T("hostile commands: demands and bounties from strangers, out of the seat, at nobody, for nothing or for everything, or at a mate, change nothing and never go below nothing", () =>
        {
            var (w, p, s) = HostileTests.Out(); w.Rules.Protect = Protection.PvP; var (q, t) = Other(w, s, 3000); var m = w.Join("Mallory"); w.Connect(m, true); m.Frame = s.Id; m.Walking = true; m.Pos = new(0, 0.05, -3.4); m.Credits = 9000; Run(w, 0.2);
            foreach (var what in new[] { "demand", "let", "pay", "nonsense", "" }) foreach (var id in new[] { "", t.Id, s.Id, "ship999", "nonsense", "p1" }) foreach (var n in new[] { int.MinValue, -1, 0, 50, 1000, int.MaxValue }) w.Submit(m.Id, new CHail(what, id, n)); Run(w, 0.2);
            Is(!w.Wings.Any() && m.Credits == 9000, "a stranger aboard made a demand"); p.Seated = false; Hail(w, p, "demand", t.Id, 1000); Is(!w.Wings.Any(), "a demand from out of the seat"); p.Seated = true;
            foreach (var n in new[] { int.MinValue, -5, 0, 99, World.DemandMostP + 1 }) Hail(w, p, "demand", t.Id, n); Hail(w, p, "demand", s.Id, 1000); Is(!w.Wings.Any(), "a demand for nothing, everything, or of herself");
            t.Pos = s.Pos + new D3(0, 0, World.DemandReach + 500); w.Moved(t); Hail(w, p, "demand", t.Id, 1000); Is(!w.Wings.Any(), "a demand from beyond hail");
            w.ToClinic(m, "home/st0"); foreach (var id in new[] { "", "nonsense", m.Id, q.Id, "p999" }) foreach (var n in new[] { int.MinValue, -1, 0, 1999, World.BountyMost + 1, int.MaxValue }) Trade(w, m, "bounty", id, n); Trade(w, m, "bounties", "nonsense", -4);
            Is(w.Bounties.Count == 0 && m.Credits == 9000, $"a bounty that should not be: {w.Bounties.Count}, {m.Credits}"); m.Credits = 2100; Trade(w, m, "bounty", q.Id, 2000); Is(w.Bounties.Count == 0 && m.Credits == 2100, "a bounty with the fee unpaid");
            m.Rewards.Add(new Reward { Faction = "nobody", Amount = 900, At = w.Now }); Trade(w, m, "bounties"); Is(m.Credits == 2100 && m.Rewards.Count == 1, "collected another power's claim here");
        });
        T("network: a client sees another player's demand on its panel and pays it as a command; the bounty board's list and the wanted mark reach it", () =>
        {
            var w = World.Empty(7, false); w.Rules.Protect = Protection.PvP; w.Rules.Fresh = 0; var lan = new Lan(w); var ra = lan.Add("Ada"); var rb = lan.Add("Bea"); lan.Run(4); Is(ra.Stage == Replica.Step.Playing && rb.Stage == Replica.Step.Playing, "not playing");
            var a = w.Who(ra.Me)!; var b = w.Who(rb.Me)!; var sa = w.Mine(a)!; var sb = w.Mine(b)!; foreach (var (pp, ss) in new[] { (a, sa), (b, sb) }) { Fix(ss); ss.Dock = DockState.Free; ss.DockedAt = ""; pp.Frame = ss.Id; pp.Seated = true; pp.Walking = true; pp.Pos = ss.Def.Seat; }
            sb.Pos = sa.Pos + sa.Rot * new D3(0, 0, -3000); sb.Vel = sa.Vel; sb.RefVel = sa.RefVel; w.Moved(sb); b.Credits = 4000; lan.Run(1);
            ra.Send(new CHail("demand", sb.Id, 1500)); lan.Run(1); var lead = rb.W.Ships.FirstOrDefault(x => x.Foe == sb.Id && x.Due > 0 && x.Stance == Stances.Hailing && !x.Destroyed);
            Is(lead != null && lead.Id == sa.Id && lead.Demand == 1500 && lead.TakesCredits, $"the client's panel: {lead?.Name} {lead?.Demand}"); Is(rb.W.Events.Any(e => e.Kind == "radio" && e.Text.Contains("cargo hatch")), "the hail was not heard");
            int ac = a.Credits; rb.Send(new CHail("pay")); lan.Run(1); Is(b.Credits == 2500 && a.Credits == ac + 1500, $"paid {4000 - b.Credits}, got {a.Credits - ac}");
            var c = w.Join("Cy"); w.Connect(c, true); w.ToClinic(c, w.Sys.Ref("st0")); c.Credits = 20000; w.Submit(c.Id, new CTrade("bounty", b.Id, 4000)); lan.Run(2);
            Is(ra.W.Bounties.Count == 1 && ra.W.Bounties[0].Target == b.Id && ra.W.Bounties[0].Amount == 4000, "the client has no bounty list"); var mine = ra.W.Ship_(sa.Id)!; Is(ra.W.Contacts(mine).Any(x => x.Id == sb.Id && x.Kind == "wanted"), "the client's sensors do not mark her wanted");
        });
    }
}
