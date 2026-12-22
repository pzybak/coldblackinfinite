using ColdBlack.Sim;

/// <summary>The sensor station (<c>sim/Sensors.cs</c>) and trade planning in flight (<c>sim/TradePlan.cs</c>): gain and reach only while the station is worked and powered, an operator better than the pilot by hand and both better than the ship computer, nothing farmed; radio jobs by the desk's rules.</summary>
static class SensorsTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    /// <summary>Out in clear space over the ecliptic, on a circular orbit round the star, the ship mended, the player in the pilot seat.</summary>
    static (World w, Player p, Ship s) Out(bool debug = true)
    {
        var w = World.Create(7, "T", false, debug); var p = w.Players[0]; var s = w.Ships[0]; Fix(s); s.Dock = DockState.Free; s.DockedAt = ""; p.Credits = 20000; p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; Clear(w, s); Run(w, 0.5); w.Events.Clear(); return (w, p, s);
    }
    static void Clear(World w, Ship s)
    {
        var sun = w.Sys.Bodies[0]; s.Pos = new D3(1.6, 0.05, 0.3).Norm() * 1.7 * StarSystem.AU + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (1.7 * StarSystem.AU)); s.Super = Sc.Off; s.Autopilot = 0;
        for (int k = 0; k < 40 && w.InWell(s) != null; k++) { s.Pos = (s.Pos - w.BodyNow[0]) * 1.2 + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (s.Pos - w.BodyNow[0]).Length); } w.Moved(s);
    }
    /// <summary>Walks up to the sensor station, looks at it and sits down at it with the use key, as a player does.</summary>
    static bool Man(World w, Player p, Ship s)
    {
        var fx = s.Def.Fixtures.First(f => f.Kind == Fx.Sensors); var seat = World.SensorSeat(s)!.Value; p.Seated = p.AtSensors = false; p.Walking = true; p.Frame = s.Id; p.Pos = seat.at + fx.Face * 0.35; p.Vel = D3.Zero; p.Up = D3.Up;
        var c = fx.Box.Center + new D3(0, 0.3, 0); var eye = p.Pos + D3.Up * (p.Height - 0.13); var to = c - eye; p.Rot = Quat.Look(new D3(to.X, 0, to.Z), D3.Up); p.Pitch = Math.Atan2(to.Y, Math.Sqrt(to.X * to.X + to.Z * to.Z));
        if (w.Look(p)?.Key != "sensors") return false; w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); return p.AtSensors;
    }
    /// <summary>A second person aboard, awake: somebody to fly.</summary>
    static Player Mate(World w, Player p, Ship s, string name = "Bo") { var q = w.Join(name); w.Connect(q, true); p.Crew.Add(q.Id); q.Frame = s.Id; q.Walking = true; q.Pos = new(0, 0.05, -3.2); q.Vel = D3.Zero; q.Up = D3.Up; q.Rot = Quat.Identity; return q; }
    static Player Stranger(World w, Ship s, string name = "Mallory") { var q = w.Join(name); w.Connect(q, true); q.Frame = s.Id; q.Walking = true; q.Pos = new(0, 0.05, -3.4); q.Vel = D3.Zero; q.Up = D3.Up; q.Rot = Quat.Identity; return q; }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("sensor station: the gain is the computer's passive scan alone, by hand only with the ship stopped, an operator's with somebody else aboard, and only while the station is worked and powered", () =>
        {
            var (w, p, s) = Out(); double bare = w.FindChance(s) / w.SensorGain(s);
            Is(w.ScanOf(s) == ScanMode.Passive && Math.Abs(w.SensorGain(s) - World.PassiveGain) < 1e-9, $"from the pilot seat: {w.ScanOf(s)} {w.SensorGain(s)}");
            Is(Man(w, p, s), "could not sit at the station: " + w.Look(p)?.Key); Is(!p.Seated && w.OperatorOf(s) == p, "not its operator");
            Is(w.ScanOf(s) == ScanMode.Hand && Math.Abs(w.FindChance(s) - bare * World.HandGain) < 1e-9, $"alone at the station, stopped: {w.ScanOf(s)}");
            s.Vel = s.RefVel + new D3(0, 0, 200); Is(w.ScanOf(s) == ScanMode.Passive, $"alone at the station under way: {w.ScanOf(s)}"); s.Vel = s.RefVel; s.Autopilot = 3; Is(w.ScanOf(s) == ScanMode.Passive, "alone at the station on the autopilot"); s.Autopilot = 0;
            var q = Mate(w, p, s); s.Vel = s.RefVel + new D3(0, 0, 200); Is(w.ScanOf(s) == ScanMode.Crew && Math.Abs(w.FindChance(s) - Math.Min(0.75, bare * World.CrewGain)) < 1e-9, $"with a pilot aboard, under way: {w.ScanOf(s)}"); s.Vel = s.RefVel;
            Is(w.WorldReach(s) == World.OperatorReach, "reach"); q.Asleep = true; Is(w.ScanOf(s) == ScanMode.Hand, "a sleeper does not fly"); q.Asleep = false;
            s.D("sensors").On = false; Run(w, 0.2); Is(w.ScanOf(s) == ScanMode.Dark && w.SensorGain(s) == 1 && w.WorldReach(s) == 1, $"sensors off: {w.ScanOf(s)}"); s.D("sensors").On = true; Run(w, 0.2);
            s.D("computer").On = false; w.Submit(p.Id, new CSensor("leave")); Run(w, 0.1); Is(!p.AtSensors && w.ScanOf(s) == ScanMode.Bare, $"left, computer off: {w.ScanOf(s)}"); s.D("computer").On = true; Run(w, 0.2);
            Is(Man(w, p, s), "could not sit again"); Is(!Man(w, q, s) && !q.AtSensors, "two at one station"); p.Pos += new D3(0, 0, 1.5); Run(w, 0.1); Is(!p.AtSensors, "still its operator after walking off");
            var m = Stranger(w, s); Is(!Man(w, m, s), "somebody else's crew worked the sensors");
            Console.WriteLine($"        chance here: bare {bare:0.000}, passive {bare * World.PassiveGain:0.000}, by hand {bare * World.HandGain:0.000}, operator {Math.Min(0.75, bare * World.CrewGain):0.000}");
        });
        T("sensor station: an operator finds about half as many again at arrivals, further out, and a better look later reconsiders the same roll once, never a new one", () =>
        {
            var (w, p, s) = Out(false); var q = Mate(w, p, s); double passive = w.FindChance(s); Is(Man(w, p, s), "could not sit"); double crew = w.FindChance(s); int hits = 0, n = 400, far = 0;
            for (int i = 0; i < n; i++) { w.Now += World.Quiet + 1; Clear(w, s); int was = w.Finds.Count; w.Sensed(s); if (w.Finds.Count == was) continue; hits++; var f = w.Finds[^1]; double d = (w.SiteNow[f.Id].pos - s.Pos).Length; Is(d < World.FindFar * World.CrewGain * 1.2, $"{d / 1e6:0} thousand km off"); if (d > World.FindFar) far++; w.Lose(f); }
            double share = hits / (double)n; Is(Math.Abs(share - crew) < 0.08 && crew > passive * 1.25, $"{share:0.00} of arrivals for a chance of {crew:0.00} (passive {passive:0.00})"); Is(far > hits / 8, $"only {far} of {hits} further than a bare set reaches");
            // the roll made on arriving with nobody at the station, looked at again once somebody sits down: as often as the operator's own chance, and only once
            w.Submit(p.Id, new CSensor("leave")); Run(w, 0.1); int late = 0, again = 0; n = 300;
            for (int i = 0; i < n; i++)
            {
                w.Now += World.Quiet + 1; Clear(w, s); int was = w.Finds.Count; p.AtSensors = false; w.Sensed(s); if (w.Finds.Count > was) { late++; w.Lose(w.Finds[^1]); continue; }
                p.AtSensors = true; p.Pos = World.SensorSeat(s)!.Value.at; Run(w, 1.05); if (w.Finds.Count > was) { late++; w.Lose(w.Finds[^1]); }
                p.AtSensors = false; Run(w, 1.05); p.AtSensors = true; Run(w, 2.1); again += w.Finds.Count - was; foreach (var f in w.Finds.Skip(was).ToList()) w.Lose(f); p.AtSensors = false;
            }
            Is(Math.Abs(late / (double)n - crew) < 0.08, $"{late} of {n} found with a late look, for a chance of {crew:0.00}"); Is(again == 0, $"{again} more found by sitting down again");
            Is(World.Load(w.Save()).FindLook.Count == w.FindLook.Count, "the looks are not saved");
            Console.WriteLine($"        operator: {hits} of 400 arrivals ({share:P0}, chance {crew:P0}, passive {passive:P0}), {far} further than {World.FindFar / 1e9:0.0} million km; a late look found {late} of {n}");
        });
        T("sensor station: in an uncharted system an operator scans worlds from further away, takes detail scans the guild pays for once, and picks out a data cache from afar", () =>
        {
            var (w, p, s) = Out(); var wild = w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild); w.Submit(p.Id, new CCheat("star " + wild.Id)); Run(w, 0.1); Clear(w, s); p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat;
            var sys = w.Sys; int world = Enumerable.Range(1, sys.Bodies.Count - 1).FirstOrDefault(i => sys.Bodies[i].Parent == 0); Is(world > 0, "no worlds"); var v = p.Surveys.First(x => x.Star == wild.Id); double reach = Math.Max(World.ScanLeast, sys.Bodies[world].R * World.ScanRadii);
            void Near(double k) { s.Pos = w.BodyNow[world] + new D3(0, 1, 0) * reach * k; s.Vel = s.RefVel = w.Sys.BodyVel(world, w.Now); w.Moved(s); }
            Near(1.6); Run(w, 2.1); Is(!v.Seen.Contains(world), "scanned from 1.6 times the reach from the pilot seat");
            var q = Mate(w, p, s); Is(Man(w, p, s), "could not sit"); Near(1.6); Run(w, 2.1); Is(v.Seen.Contains(world), $"the operator did not scan it from 1.6 times the reach ({w.ScanOf(s)})");
            int was = w.SurveyValue(v); w.Events.Clear(); Near(1.6); Run(w, World.DetailTime + 3); Is(v.Detail.Contains(world) && w.Events.Any(e => e.Kind == "discover" && e.V == 6), $"no detail scan: {s.ScanBody} {s.ScanT:0}"); int more = w.SurveyValue(v); Is(more > was, $"the detail scan adds nothing: {was} to {more}");
            Run(w, World.DetailTime + 3); Is(v.Detail.Count(i => i == world) == 1 && w.SurveyValue(v) == more, "the same world detailed twice");
            var d = new Discovery(); d.Detail.Add(world); w.Discovered[wild.Id] = d; Is(w.SurveyValue(new Survey { Star = wild.Id, Detail = { world } }) < w.SurveyValue(new Survey { Star = wild.Id }) + World.DetailPay / 2, "a detail scan the guild has bought pays again"); w.Discovered.Remove(wild.Id);
            var r = new Rng(3); var f = w.Spawn(s, "cache", ref r)!; var (at, vel) = w.SiteNow[f.Id]; s.Pos = at + new D3(World.CacheFar * 0.7, 0, 0); s.Vel = s.RefVel = vel; w.Moved(s); int c0 = v.Caches; Run(w, 2.2); Is(v.Caches == c0 + 1, $"the operator did not pick out the cache from {World.CacheFar * 0.7 / 1000:0} km");
            var f2 = w.Spawn(s, "cache", ref r)!; (at, vel) = w.SiteNow[f2.Id]; w.Submit(p.Id, new CSensor("leave")); Run(w, 0.1); s.Pos = at + new D3(World.CacheFar * 0.7, 0, 0); s.Vel = s.RefVel = vel; w.Moved(s); Run(w, 2.2); Is(v.Caches == c0 + 1, "read from afar with nobody at the station");
            Console.WriteLine($"        {sys.Bodies[world].Name} scanned from {reach * 1.6 / 1e6:0.0} thousand km by the operator; survey {was} cr, with its detail scan {more} cr");
        });
        T("trade planning: a job taken by radio follows the desk's rules and limits, needs the radio, the ship's own crew and the same system, and comes out the same as one taken at the desk", () =>
        {
            var (w, p, s) = Out(); var jobs = w.RadioJobs(p); Is(jobs.Count > 0 && jobs.All(j => World.RadioKinds.Contains(j.C.Kind) && StarSystem.SystemOf(j.St) == w.SysHere), $"heard {jobs.Count} jobs");
            var j0 = jobs.First(j => w.RadioRefusal(p, j.C, j.St) == null && j.C.Faction == "");
            // the same job at the desk and by radio
            var desk = World.Load(w.Save()); var dp = desk.Players[0]; var ds = desk.Ships[0]; desk.Submit(dp.Id, new CCheat("dock " + j0.St)); Run(desk, 0.1); Is(desk.StationOf(dp) == j0.St, "not docked for the desk"); desk.Submit(dp.Id, new CTrade("accept", j0.C.Id)); Run(desk, 0.05);
            s.Target = ""; w.Submit(p.Id, new CSensor("accept", j0.C.Id)); Run(w, 0.05); Is(p.Jobs.Count == 1 && w.Econ.St(j0.St).Board.All(c => c.Id != j0.C.Id), "not taken by radio");
            var a = dp.Jobs.Single(); var b = p.Jobs.Single(); Is(a.Id == b.Id && a.Pay == b.Pay && a.Expires == b.Expires && a.Title == b.Title && p.Tracked.SequenceEqual(dp.Tracked), $"desk and radio differ: {a.Expires} {b.Expires}");
            // the rules
            string? Try(Player who, Func<RadioJob, bool> pick) { var j = w.RadioJobs(p).FirstOrDefault(pick); if (j == null) return "none"; int n = who.Jobs.Count; w.Submit(who.Id, new CSensor("accept", j.C.Id)); Run(w, 0.05); return who.Jobs.Count > n ? null : w.RadioRefusal(who, j.C, j.St) ?? "refused"; }
            p.Seated = false; p.Pos = new(0, 0.05, -4); Is(Try(p, j => true) != null, "taken away from the radio"); p.Seated = true; p.Pos = s.Def.Seat;
            s.D("sensors").On = false; Run(w, 0.2); Is(Try(p, j => true) != null, "taken with the radio off"); s.D("sensors").On = true; Run(w, 0.2);
            p.Loan.Missed = 2; Is(Try(p, j => true) is { } r1 && r1.Contains("refused"), "taken while the lender refuses service"); p.Loan.Missed = 0;
            var fac = w.Econ.Stations.SelectMany(st => st.Board).FirstOrDefault(c => World.RadioKinds.Contains(c.Kind) && c.Faction != ""); if (fac != null) { int need = fac.Needs; fac.Needs = 4; Is(Try(p, j => j.C == fac) != null, "a faction job taken without the standing"); fac.Needs = need; }
            var haul = w.Econ.Stations.SelectMany(st => st.Board).FirstOrDefault(c => c.Kind == "haul"); if (haul != null) { int n = p.Jobs.Count; w.Submit(p.Id, new CSensor("accept", haul.Id)); Run(w, 0.05); Is(p.Jobs.Count == n && s.Cargo.GetValueOrDefault(haul.Good) == 0, "a haul loaded by radio"); }
            while (p.Jobs.Count < 5 && Try(p, j => w.RadioRefusal(p, j.C, j.St) == null) == null) { } Is(p.Jobs.Count == 5, $"only {p.Jobs.Count} jobs"); Is(Try(p, j => true) != null && p.Jobs.Count == 5, "a sixth job");
            foreach (var c in p.Jobs.ToList()) w.Submit(p.Id, new CTrade("quit", c.Id)); Run(w, 0.05);
            // not your ship, not this system
            var m = Stranger(w, s); m.AtSensors = true; m.Pos = World.SensorSeat(s)!.Value.at; Is(Try(m, j => true) != null && m.Jobs.Count == 0, "a stranger took work on somebody else's radio");
            var mate = Mate(w, p, s, "Cy"); mate.AtSensors = true; mate.Pos = World.SensorSeat(s)!.Value.at; m.AtSensors = false; Is(Try(mate, j => w.RadioRefusal(mate, j.C, j.St) == null) == null && mate.Jobs.Count == 1, "crew could not take work at the sensor station"); mate.AtSensors = false;
            var home = w.RadioJobs(p).First(j => w.RadioRefusal(p, j.C, j.St) == null).C.Id; var wild = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).First(x => x.Id != StarSystem.Home && !x.Claim.IsWild); w.Submit(p.Id, new CCheat("star " + wild.Id)); Run(w, 0.1); p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat;
            w.Submit(p.Id, new CSensor("accept", home)); Run(w, 0.05); Is(p.Jobs.Count == 0, "a home job taken by radio from another system");
            // nonsense from anybody
            var g = new Rng(5); var who = new[] { p, m, mate }; foreach (var x in who) x.AtSensors = g.Chance(50); for (int i = 0; i < 600; i++) { var x = who[g.Int(0, 2)]; w.Submit(x.Id, new CSensor(g.Pick(new[] { "accept", "leave", "", "scan", "accept\0" }), g.Pick(new[] { "", home, "nonsense", "home/st0", j0.C.Id }))); if (i % 20 == 0) Run(w, 0.05); }
            Run(w, 0.1); Is(m.Jobs.Count == 0, "the stranger got work"); Console.WriteLine($"        {jobs.Count} jobs heard by radio at home; {j0.C.Title}");
        });
        T("trade planning: the stations here and along the jump course, what the hold fetches at each by the lists heard, and runs that make money", () =>
        {
            var (w, p, s) = Out(); s.Cargo.Clear(); s.Cargo["steel"] = 10; s.Cargo["wire"] = 6; var hold = w.Saleable(p, s); var stops = w.Stops(s); var here = stops.Where(x => x.Jumps == 0).ToList();
            Is(here.Count == w.Sys.Sites.Count(x => x.Def == "station") && here.All(x => x.Prices != null), $"stations here: {here.Count}"); int best = here.Max(x => World.Worth(hold, x.Prices)); Is(best > 0 && best == here.Max(x => 10 * x.Prices!.Bid("steel") + 6 * x.Prices!.Bid("wire")), "worth");
            var next = w.Stars.Near(w.Stars.Home, 12).Select(x => x.s).First(x => x.Id != StarSystem.Home && !x.Claim.IsWild && JumpDrive.Route(w.Stars, StarSystem.Home, x.Id, JumpDrive.Mass(s)) is { Count: >= 1 }); s.JumpDest = next.Id; stops = w.Stops(s);
            Is(stops.Any(x => x.Star == next.Id && x.Jumps >= 1), $"nothing along the course to {next.Name}"); var deals = w.Deals(s, stops); Is(deals.All(d => d.Margin > 0 && d.Units > 0 && d.Sell.Prices!.Bid(d.Good) - d.Buy.Prices!.Ask(d.Good) == d.Margin && (d.Sell.Jumps < 0 || d.Sell.Jumps >= d.Buy.Jumps)), "a deal that loses money or goes backwards");
            s.Cargo["steel"] = 999; Is(w.Deals(s, stops).Count == 0 || w.Deals(s, stops).All(d => d.Units * Items.Get(d.Good).Bulk <= Math.Max(0, s.HoldMax - s.CargoBulk()) + 1e-6), "a deal bigger than the hold");
            Console.WriteLine($"        hold worth {best:#,0} cr at best here; {stops.Count} stops with {next.Name} on the course; {deals.Count} deals, best {(deals.Count > 0 ? $"{deals[0].Good} {deals[0].Margin} cr a unit" : "none")}");
        });
    }
}
