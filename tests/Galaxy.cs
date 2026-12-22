using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>More than one star: the chart, the jump drive's numbers, the route planner, systems that sleep and catch up, saves and the network across systems, and a trade run to the next star and back.</summary>
static class GalaxyTests
{
    static World New(ulong seed = 7) => World.Create(seed, "Tester", false);
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    /// <summary>Ticks until something holds, a second at a time, for at most so long. The seconds it took, or -1.</summary>
    static double Until(World w, Func<bool> done, double most) { for (double t = 0; t < most; t++) { if (done()) return t; Run(w, 1); } return done() ? most : -1; }
    static void Quiet(World w) { Fix(w.Ships[0]); Run(w, 3); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } }
    static void Sit(World w, Player p)
    {
        var s = w.Mine(p)!; var f = s.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); p.Vel = D3.Zero; var v = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z));
        w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.5);
    }
    /// <summary>Puts a ship far out over the ecliptic, clear of every well, standing still.</summary>
    static void Clear(World w, Ship s) { s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("galaxy: the chart is the same every time, home in the middle and the neighbour a few light years off", () =>
        {
            for (ulong sd = 1; sd <= 40; sd++)
            {
                var a = Galaxy.Of(sd); var b = Galaxy.Of(sd); Is(a.Stars.Count == Galaxy.Count && a.Stars.Select(x => x.Name + x.Ly).SequenceEqual(b.Stars.Select(x => x.Name + x.Ly)), "not the same twice");
                Is(a.Home.Id == StarSystem.Home && a.Home.Ly.Equals(D3.Zero) && a.Home.Seed == sd, "home is not the world's own system"); double d = a.Stars[1].To(a.Home); Is(d >= Galaxy.NearLo - 1e-9 && d <= Galaxy.NearHi + 1e-9, $"neighbour {d:0.00} ly off");
                Is(a.Stars[1].Name == StarSystem.Of(a.Stars[1]).Name, "the chart's name is not the system's");
            }
            var big = Galaxy.Of(7, 400); Is(big.Stars.Count == 400 && big.Stars.Select(s => s.Id).Distinct().Count() == 400, "ids clash"); double least = double.MaxValue; foreach (var s in big.Stars) foreach (var o in big.Stars) if (s != o) least = Math.Min(least, s.To(o)); Is(least >= Galaxy.MinSep * 0.99, $"two stars {least:0.00} ly apart");
        });
        T("jump drive: range and fuel follow the mass and the distance", () =>
        {
            Is(Math.Abs(JumpDrive.Range(JumpDrive.RefMass) - JumpDrive.Reach) < 1e-9, "reach at the reference mass"); Is(JumpDrive.Range(80) < JumpDrive.Range(40) && JumpDrive.Range(40) < JumpDrive.Range(20), "heavier should jump shorter");
            Is(Math.Abs(JumpDrive.Fuel(JumpDrive.RefMass, 2) - 2 * JumpDrive.FuelPerLy) < 1e-9, "fuel per light year"); Is(Math.Abs(JumpDrive.Fuel(76, 3) - 2 * JumpDrive.Fuel(38, 3)) < 1e-9 && JumpDrive.Fuel(38, 4) > JumpDrive.Fuel(38, 2), "fuel should grow with mass and distance");
            var s = Ship.New("x", "Test"); double m0 = JumpDrive.Mass(s); s.Cargo["steel"] = 10; Is(Math.Abs(JumpDrive.Mass(s) - m0 - 10 * Items.Get("steel").Bulk * JumpDrive.CargoTonnes) < 1e-9, "cargo does not weigh"); s.Fuel -= 20; Is(JumpDrive.Mass(s) < m0 + 10, "fuel does not weigh");
            foreach (var h in HullDef.All) { double full = h.Mass + h.Hold * JumpDrive.CargoTonnes + h.Fuel * JumpDrive.FuelTonnes; Is(JumpDrive.Range(full) >= Galaxy.NearHi, $"a full {h.Name} cannot reach the nearest star: {JumpDrive.Range(full):0.0} ly"); Is(JumpDrive.Fuel(full, Galaxy.NearHi) < h.Fuel, $"a full {h.Name} cannot carry the fuel for it"); }
        });
        T("route planner: the cheapest chain of jumps within reach, on four hundred stars", () =>
        {
            var g = Galaxy.Of(11, 400); var r = new Rng(3); int found = 0, none = 0;
            for (int k = 0; k < 60; k++)
            {
                var a = r.Pick(g.Stars); var b = r.Pick(g.Stars); double mass = r.Range(30, 200), reach = JumpDrive.Range(mass); var route = JumpDrive.Route(g, a.Id, b.Id, mass);
                // the same answer by brute force: Bellman-Ford over every pair
                var best = g.Stars.ToDictionary(s => s, s => double.MaxValue); best[a] = 0; for (int it = 0; it < g.Stars.Count; it++) { bool moved = false; foreach (var s in g.Stars) if (best[s] < double.MaxValue) foreach (var o in g.Stars) { double ly = s.To(o); if (o == s || ly > reach) continue; double c = best[s] + JumpDrive.Fuel(mass, ly); if (c < best[o] - 1e-9) { best[o] = c; moved = true; } } if (!moved) break; }
                if (best[b] == double.MaxValue) { Is(route == null, "a route where there is none"); none++; continue; }
                Is(route != null, $"no route {a.Id} to {b.Id} though there is one"); found++; Is(Math.Abs(route!.Sum(l => l.Fuel) - best[b]) < 1e-6, $"route costs {route.Sum(l => l.Fuel):0.00}, cheapest is {best[b]:0.00}");
                Is(route.All(l => l.Ly <= reach + 1e-9), "a leg longer than the ship can jump"); Is(a == b ? route.Count == 0 : route[0].From == a && route[^1].To == b, "route does not join up"); for (int i = 1; i < route.Count; i++) Is(route[i].From == route[i - 1].To, "legs do not join");
            }
            Is(found > 10 && none > 0, $"found {found}, none {none}: the sample should hold both"); Is(JumpDrive.Route(g, "nowhere", g.Home.Id, 40) == null, "a route from a star that is not there");
        });
        T("neighbour system: its own addresses, ground and stations, owned by the same powers, trading at its own prices", () =>
        {
            var w = New(); var n = w.SystemFor("s1"); var s = n.Sys; Is(s.Sites.All(x => x.Id.StartsWith("s1/")), "an address outside the system"); Is(s.Sites.Where(x => x.Ground != "").All(x => x.Ground.StartsWith("@s1:") && World.GroundSys(x.Ground) == "s1"), "a ground id without its system");
            Is(s.Sites.Where(x => x.Def == "station").All(x => StarSystem.Factions.Contains(x.Faction)), "a station owned by nobody known"); Is(n.Econ.Stations.Count == s.Sites.Count(x => x.Def == "station"), "a station without books");
            var home = w.Econ.Stations.SelectMany(x => x.Target.Keys.Select(g => (g, x.Mid(g)))).GroupBy(x => x.g).ToDictionary(x => x.Key, x => x.Average(y => y.Item2)); var there = n.Econ.Stations.SelectMany(x => x.Target.Keys.Select(g => (g, x.Mid(g)))).GroupBy(x => x.g).ToDictionary(x => x.Key, x => x.Average(y => y.Item2));
            Is(home.Keys.Intersect(there.Keys).Count(g => Math.Abs(home[g] - there[g]) > 1) > 5, "prices the same in both systems");
            var g0 = s.Sites.First(x => x.Ground != "").Ground; Is(w.Spot(g0) == null, "another system's ground found from home"); w.Enter("s1"); Is(w.Spot(g0) != null, "its own ground not found"); var hg = w.Systems[StarSystem.Home].Sys.Sites.First(x => x.Ground != "").Ground; Is(w.Spot(hg) == null, "home's ground found from the neighbour"); w.Enter(StarSystem.Home);
        });
        T("jump: out of the wells, charge, jump, come out by the main world with the fuel burned; the empty system sleeps, and catches up on the way back", () =>
        {
            var w = New(); Quiet(w); var p = w.Players[0]; var s = w.Mine(p)!; s.Fuel = s.FuelMax; s.JumpDest = "s1"; w.ToggleJump(s); Is(s.Jumping == 0, "charged inside a gravity well");
            Clear(w, s); Run(w, 0.1); var econ = w.Econ; double tick0 = econ.NextTick, fuel = s.Fuel, mass = JumpDrive.Mass(s), ly = w.Stars.Get("s1")!.To(w.Stars.Home); w.ToggleJump(s); Is(s.Jumping == 1, "would not charge: " + string.Join(" | ", s.Log.TakeLast(2)));
            Run(w, JumpDrive.Charge + 0.5); Is(s.SysId == "s1" && s.Jumping == 2, $"not between the stars: {s.SysId} {s.Jumping}"); Is(Math.Abs(fuel - s.Fuel - JumpDrive.Fuel(mass, ly)) < 0.05, $"burned {fuel - s.Fuel:0.00}, wanted {JumpDrive.Fuel(mass, ly):0.00}");
            Run(w, JumpDrive.Transit + 0.5); Is(s.Jumping == 0 && s.JumpDest == "", "still jumping"); Is(w.SysOf(p) == "s1" && w.Sys.Id == "s1", "the pilot did not come too"); Is(w.InWell(s) == null, "came out inside a well");
            var dir = (w.Stars.Home.Ly - w.Stars.Get("s1")!.Ly).Norm(); var mw = w.Sys.Sites.First(x => StarSystem.Local(x.Id) == "st0").Body; while (w.Sys.Bodies[mw].Parent > 0) mw = w.Sys.Bodies[mw].Parent; var rel = s.Pos - w.BodyNow[mw]; double wr = Math.Sqrt(w.Sys.Bodies[mw].Mu / JumpDrive.Well);
            Is(rel.Length < wr * 3 && rel.Norm().Dot(dir) > 0.9, $"came out {rel.Length / 1e6:0} Mm from the main world (well {wr / 1e6:0} Mm), facing {rel.Norm().Dot(dir):0.00}"); Is((s.Vel - w.Sys.BodyVel(mw, w.Now)).Length < 50, "not moving with the main world"); Is(!w.Systems[StarSystem.Home].Awake, "home still running with nobody in it");
            Run(w, 300); Is(econ.NextTick == tick0 || econ.NextTick <= tick0 + 60, "home's economy ran while asleep"); Is(w.Systems["s1"].Econ.NextTick > w.Now - 61, "the neighbour's economy is not running");
            var st = econ.Stations[0]; var before = st.Stock.ToDictionary(k => k.Key, k => k.Value); w.SetClock(w.Now + 30 * 3600);   /* a day and more away */
            s.JumpDest = StarSystem.Home; s.Fuel = s.FuelMax; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); Is(s.SysId == StarSystem.Home && s.Jumping == 0, "did not get home");
            Is(w.Systems[StarSystem.Home].Awake && !w.Systems["s1"].Awake, "the wrong system asleep"); Is(econ.NextTick > w.Now - 61, $"home's economy did not catch up: next tick {econ.NextTick:0}, now {w.Now:0}"); Is(st.Stock.Any(k => Math.Abs(k.Value - before[k.Key]) > 1), "the shelves did not move while home slept");
        });
        T("traffic control: coming up on a station at the next star, its power's control hails the ship, even a power already heard at home", () =>
        {
            var w = New(); Quiet(w); var p = w.Players[0]; Sit(w, p); var s = w.Mine(p)!; s.Fuel = s.FuelMax; s.JumpDest = "s1"; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); Is(s.SysId == "s1", "did not jump");
            var st = w.Systems["s1"].Sys.Sites.First(x => x.Def == "station" && x.Ground == ""); var (at, v) = w.SiteNow[st.Id]; s.Pos = at + new D3(30000, 4000, 0); s.Vel = s.RefVel = v; w.Moved(s); p.Space = StarSystem.Home + "/" + st.Faction;
            var heard = new List<string>(); for (int i = 0; i < 60 * 3; i++) { w.Tick(); heard.AddRange(w.Events.Where(e => e.Kind == "radio" && e.Who == p.Id).Select(e => e.Text)); w.Events.Clear(); }
            Is(heard.Any(h => h.StartsWith(st.Name + " control")), $"no hail from {st.Name} ({st.Faction}): {string.Join(" | ", heard)}");
        });
        T("sleeping is no shortcut: goods dumped on a station recover no faster while its system sleeps than while it is awake", () =>
        {
            const double away = 36 * 3600; var (good, gapAwake) = (default(string), 0.0); double gapAsleep = 0;
            foreach (bool sleep in new[] { false, true })
            {
                var w = New(); Quiet(w); var p = w.Players[0]; var s = w.Mine(p)!; var econ = w.Econ; var st = econ.Stations.First(x => x.Used.Count > 0); good ??= st.Used.Keys.First(); st.Stock[good] = st.Target[good] * 40;   /* a player has flooded it, more than a day and a half can clear */
                if (!sleep) { double end = w.Now + away; while (econ.NextTick <= end) { econ.Tick(w.Sys, econ.NextTick); econ.NextTick += 60; } gapAwake = st.Stock[good] - st.Target[good]; continue; }
                s.Fuel = s.FuelMax; s.JumpDest = "s1"; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); Is(!w.Systems[StarSystem.Home].Awake, "home is not asleep");
                w.SetClock(w.Now + away - JumpDrive.Charge - JumpDrive.Transit - 1); s.JumpDest = StarSystem.Home; s.Fuel = s.FuelMax; Clear(w, s); Run(w, 0.1); var sw = System.Diagnostics.Stopwatch.StartNew(); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); Is(w.Systems[StarSystem.Home].Awake, "home did not wake");
                gapAsleep = st.Stock[good] - st.Target[good]; Console.WriteLine($"        {good}: {gapAwake:0} over its usual level after {away / 3600:0} h awake, {gapAsleep:0} after the same asleep; the jump home and catch-up took {sw.ElapsedMilliseconds} ms");
            }
            Is(gapAwake > 0, "the glut cleared awake: flood it more"); Is(gapAsleep >= gapAwake * 0.97, $"the sleeping station shed its glut faster: {gapAsleep:0} left asleep, {gapAwake:0} awake");
        });
        T("sleeping costs nothing: a system with nobody in it is not ticked", () =>
        {
            var w = New(); Quiet(w); var s = w.Ships[0]; s.Fuel = s.FuelMax; s.JumpDest = "s1"; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); Is(s.SysId == "s1", "did not jump");
            var home = w.Systems[StarSystem.Home]; var b0 = home.BodyNow[1]; var traders = string.Join(",", home.Econ.Traders.Select(t => t.Call + t.To)); Run(w, 120); Is(home.BodyNow[1].Equals(b0), "home's planets moved while it slept"); Is(string.Join(",", home.Econ.Traders.Select(t => t.Call + t.To)) == traders, "home's traders moved while it slept");
        });
        T("saves: a ship and its crew in another system come back there, with that system's books", () =>
        {
            var w = New(); Quiet(w); var s = w.Ships[0]; s.Fuel = s.FuelMax; s.JumpDest = "s1"; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); Run(w, 5);
            var json = w.Save(); var v = World.Load(json); var t = v.Ships[0]; Is(t.SysId == "s1" && v.Systems.ContainsKey("s1"), "the ship is not in the neighbour after loading"); Is(v.SysOf(v.Players[0]) == "s1", "the pilot is not");
            var a = w.Systems["s1"].Econ.Stations[0]; var b = v.Systems["s1"].Econ.Stations[0]; Is(a.Id == b.Id && a.Stock.All(x => Math.Abs(b.Stock[x.Key] - x.Value) < 1e-9), "the neighbour's books changed"); Is((t.Pos - s.Pos).Length < 1, "the ship moved");
            v.Tick(); Is(v.Sys.Id == "s1", "the loaded game does not show the system the player is in"); Is(v.Save() is var again && World.Load(again).Save() == again, "a second load is not the same");
            var old = World.Load(json.Replace("\"Systems\":", "\"Gone\":")); Is(old.Ships[0].SysId == "s1" && old.Systems.ContainsKey("s1"), "a ship's system was not built from the ship alone");
        });
        T("network: a client in another system is told about that system only, and follows its ship through the jump", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); var r = lan.Add("Far"); var q = lan.Add("Near"); lan.Run(4); Is(r.Stage == Replica.Step.Playing && q.Stage == Replica.Step.Playing, "not playing");
            var p = w.Who(r.Me)!; var s = w.Mine(p)!; Fix(s); s.Fuel = s.FuelMax; s.JumpDest = "s1"; if (s.Dock != DockState.Free) { s.Dock = DockState.Free; s.DockedAt = ""; } Clear(w, s); lan.Run(0.2); w.ToggleJump(s); lan.Run(JumpDrive.Charge + JumpDrive.Transit + 3);
            Is(s.SysId == "s1", $"did not jump: {string.Join(" | ", s.Log.TakeLast(2))}"); var rs = r.W.Ship_(s.Id); Is(rs != null && rs.SysId == "s1", "the client did not hear where its ship went"); Is(r.W.Sys.Id == "s1", "the client is not showing the neighbour");
            Is(r.W.Ships.All(x => x.SysId == "s1"), "the client was told about ships in another system"); Is(q.W.Ships.All(x => x.SysId == StarSystem.Home) && q.W.Sys.Id == StarSystem.Home, "the client at home was told about the neighbour");
            var gap = rs!.Pos - (s.Pos + s.Vel * (r.W.Now - w.Now)); Is(gap.Length < 50, $"the client has its ship {gap.Length:0} m from where the server's will be when the client's clock is");   /* the client runs a step or two ahead, and she moves at tens of km/s round the star */
        });
        T("cross-system trade: autopilot out of the well and through the jump, dock at the neighbour, sell, buy, and back home", () =>
        {
            var w = New(); Quiet(w); var p = w.Players[0]; Sit(w, p); Is(p.Seated, "could not sit down"); var s = w.Mine(p)!; s.Fuel = s.FuelMax; s.Cargo["electronics"] = 20;
            w.Submit(p.Id, new CShip("course", 0, "s1")); w.Submit(p.Id, new CShip("auto", 5)); double t = Until(w, () => s.SysId == "s1" && s.Jumping == 0, 1500); Is(t >= 0, $"no jump: '{s.ApNote}' {s.Super} {string.Join(" | ", s.Log.TakeLast(3))}");
            var st = w.Systems["s1"].Sys.Sites.First(x => x.Def == "station" && x.Ground == ""); w.Submit(p.Id, new CShip("target", 0, st.Id)); w.Submit(p.Id, new CShip("auto", 2));
            double d = Until(w, () => s.Dock == DockState.Docked && s.DockedAt == st.Id && s.BayP >= 1, 2400); Is(d >= 0, $"not docked at {st.Name}: {s.Dock} '{s.ApNote}' {string.Join(" | ", s.Log.TakeLast(3))}");
            int c0 = p.Credits; w.Submit(p.Id, new CTrade("sell", "electronics", 20, true)); Run(w, 0.2); Is(p.Credits > c0 && !s.Cargo.ContainsKey("electronics"), "could not sell at the neighbour"); var books = w.EconOf(st.Id).St(st.Id);
            var good = books.Stock.Where(x => x.Value >= 5 && Items.Get(x.Key).Freight).Select(x => x.Key).First(); w.Submit(p.Id, new CTrade("buy", good, 5, true)); w.Submit(p.Id, new CTrade("fuel")); Run(w, 0.2); Is(s.Cargo.GetValueOrDefault(good) == 5, "could not buy at the neighbour"); Is(s.Fuel > s.FuelMax - 1, "no fuel sold");
            w.Submit(p.Id, new CShip("launch")); Is(Until(w, () => s.Dock == DockState.Free, 120) >= 0, "never got off the pad"); w.Submit(p.Id, new CShip("course", 0, StarSystem.Home)); w.Submit(p.Id, new CShip("auto", 5));
            Is(Until(w, () => s.SysId == StarSystem.Home && s.Jumping == 0, 1500) >= 0, $"no jump home: '{s.ApNote}' {string.Join(" | ", s.Log.TakeLast(3))}"); var hm = w.Sys.Sites.First(x => x.Id == w.Sys.Ref("st0")); w.Submit(p.Id, new CShip("target", 0, hm.Id)); w.Submit(p.Id, new CShip("auto", 2));
            Is(Until(w, () => s.Dock == DockState.Docked && s.DockedAt == hm.Id, 2400) >= 0, $"not docked at home: {s.Dock} '{s.ApNote}'"); Is(s.Cargo.GetValueOrDefault(good) == 5 && !p.Dead && s.Hull > 90, "lost something on the way");
        });
    }
}
