using System.Diagnostics; using ColdBlack.Sim;

/// <summary>Routes across the galaxy (sim/RoutePlan.cs, sim/RoutePlanner.cs, sim/JumpCourse.cs): planned only when asked, in the background and the same as in the foreground, cancelled and superseded; one of six thousand jumps toward the core in seconds and bounded memory; the drive flying a long course a stretch at a time and filling up on the way; and saves holding one, new and old.</summary>
static class RoutePlanTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static double Until(World w, Func<bool> done, double most) { for (double t = 0; t < most; t++) { if (done()) return t; Run(w, 1); } return done() ? most : -1; }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } }
    static void Sit(World w, Player p)
    {
        var s = w.Mine(p)!; var f = s.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); p.Vel = D3.Zero; var v = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z));
        w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.5);
    }
    /// <summary>A star about this far toward the galaxy's core (0 home, 1 the core), in the plane.</summary>
    static Star Core(Galaxy g, double k) { var at = g.Home.Ly + (g.Centre - g.Home.Ly) * k; return g.Near(at with { Y = g.Centre.Y }, 12)[0].s; }
    static RouteAsk Full(HullDef h, string from, string to, bool fewest = false) => new(from, to, h.Mass + h.Fuel * JumpDrive.FuelTonnes, fewest, h.Drive, h.Fuel, h.Fuel);
    static string Sig(Course c) => c.Legs == null ? "none: " + c.Why : string.Join(";", c.Legs.Select(l => $"{l.From.Id}>{l.To.Id}{(l.Refuel ? "+" : "")}")) + "|" + string.Join(",", c.Via);
    /// <summary>Every leg within reach, the fuel never below nothing between fill-ups, every fill-up at a star that sells fuel, and the legs joined end to end.</summary>
    static string? Bad(Galaxy g, Course c, string from, string to)
    {
        var a = c.Ask; double reach = Math.Floor(JumpDrive.Range(a.Mass, a.Drive) * 100) / 100, perLy = JumpDrive.Fuel(a.Mass + Math.Max(0, a.Tank - a.Fuel) * JumpDrive.FuelTonnes, 1) * a.Burn, f = Math.Floor(a.Fuel / JumpDrive.FuelStep) * JumpDrive.FuelStep; var legs = c.Legs!;
        if (legs[0].From.Id != from || legs[^1].To.Id != to) return "the legs do not run from start to end";
        for (int i = 0; i < legs.Count; i++) { var l = legs[i]; if (i > 0 && legs[i - 1].To.Id != l.From.Id) return $"leg {i} does not start where the last ended"; if (l.Ly > reach + 1e-9) return $"leg {i} is {l.Ly:0.00} ly, past the reach {reach:0.00}"; if (l.Refuel) { if (!g.Fuelled(l.From)) return $"fills up at {l.From.Name}, which sells no fuel"; f = a.Tank; } f -= perLy * l.Ly; if (f < -1e-6) return $"runs dry on leg {i}, {l.From.Name} to {l.To.Name}"; }
        return null;
    }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("route planner: nothing is planned unless asked, and a far course costs the drive one stretch, not the galaxy", () =>
        {
            var p = new RoutePlanner(); Is(!p.Busy && p.Done == null && !p.Poll() && p.Version == 0, "a planner nobody asked is doing something");
            var w = World.Create(7, "Tester", false); var s = w.Ships[0]; s.Fuel = s.FuelMax; var far = Core(w.Stars, 0.95); var sw = Stopwatch.StartNew(); s.SetJump(far.Id); var legs = w.RouteOf(s); double ms = sw.Elapsed.TotalMilliseconds;
            Is(legs is { Count: > 0 } && s.JumpVia.Count is > 0 and <= RoutePlan.Ahead && legs[^1].To.Id == s.JumpVia[0], $"the drive planned {legs?.Count} legs with {s.JumpVia.Count} waypoints laid");
            Is(legs!.Sum(l => l.Ly) < RoutePlan.SimMost, $"the drive's stretch is {legs.Sum(l => l.Ly):0} ly"); sw.Restart(); for (int i = 0; i < 60; i++) w.RouteOf(s); double tick = sw.Elapsed.TotalMilliseconds / 60;
            var (left, about) = w.JumpsLeft(s); Console.WriteLine($"        a course {far.Ly.Length:#,0} ly toward the core: the drive's first stretch {legs.Count} jumps in {ms:0} ms (waypoints laid with it), then {tick:0.000} ms a tick; about {left:#,0} jumps to go");
            Is(ms < 3000 * Slow.K && tick < 1 * Slow.K, "too slow for a tick"); Is(about && left > 3000, $"jumps left {left}, about {about}");
        });
        T("route planner: in the background the same as in the foreground, short routes exactly the drive's own, long ones however many threads", () =>
        {
            var g = Galaxy.Of(7); var k = HullDef.Kestrel;
            foreach (var (ly, a) in new[] { (60.0, 0.4), (130.0, 2.0) })
            {
                var to = g.Near(new D3(Math.Cos(a) * ly, 0, Math.Sin(a) * ly), 12)[0].s; var ask = Full(k, StarSystem.Home, to.Id) with { Fuel = 40 }; var pl = new RoutePlanner(); pl.Ask(g, ask); var bg = pl.Wait(TimeSpan.FromSeconds(30 * Slow.K));
                var fg = RoutePlan.Plan(Galaxy.Of(7), ask); var drive = JumpDrive.Route(Galaxy.Of(7), StarSystem.Home, to.Id, ask.Mass, false, k.Drive, k.Fuel, 40);
                Is(bg != null && bg.Legs != null && drive != null && Sig(bg) == Sig(fg) && Sig(bg) == Sig(new Course { Legs = drive }) && bg.Via.Count == 0, $"{ly} ly: background {bg?.Legs?.Count}, foreground {fg.Legs?.Count}, the drive's {drive?.Count}");
            }
            var far = g.Near(new D3(-420, 0, 380), 12)[0].s; var one = RoutePlan.Plan(Galaxy.Of(7), Full(k, StarSystem.Home, far.Id), default, null, 1); var many = new RoutePlanner { Threads = 6 }; many.Ask(g, Full(k, StarSystem.Home, far.Id)); var six = many.Wait(TimeSpan.FromSeconds(60 * Slow.K));
            Is(one.Legs != null && six != null && one.Via.Count > 1 && Sig(one) == Sig(six), $"{far.Ly.Length:0} ly: one thread {one.Legs?.Count} legs through {one.Via.Count} waypoints, six {six?.Legs?.Count} through {six?.Via.Count}"); var bad = Bad(g, six!, StarSystem.Home, far.Id); Is(bad == null, bad ?? "");
            Console.WriteLine($"        {far.Ly.Length:0} ly: {one.Legs!.Count} jumps through {one.Via.Count} waypoints, {one.Stops} fill-ups, alike on one thread and six");
        });
        T("route planner: six thousand jumps toward the core in seconds and bounded memory, every leg flyable on the fuel sold on the way", () =>
        {
            var g = Galaxy.Of(7); var h = HullDef.Pelican; var to = Core(g, 0.98); long most = 0; GC.Collect(); long before = GC.GetTotalMemory(true); var sw = Stopwatch.StartNew();
            var c = RoutePlan.Plan(g, Full(h, StarSystem.Home, to.Id), default, (d, n) => { if (d % 16 == 0) Interlocked.Exchange(ref most, Math.Max(Interlocked.Read(ref most), GC.GetTotalMemory(false))); }, RoutePlan.Threads); double s = sw.Elapsed.TotalSeconds;
            Is(c.Legs != null, "no route: " + c.Why); var bad = Bad(g, c, StarSystem.Home, to.Id); Is(bad == null, bad ?? ""); long heap = Math.Max(most, GC.GetTotalMemory(false)) - before;
            Console.WriteLine($"        a Pelican to {to.Name}, {to.Ly.Length:#,0} ly: {c.Legs!.Count:#,0} jumps, {c.Ly:#,0} ly ({c.Ly / to.Ly.Length:0.00} of the straight line), {c.Stops:#,0} fill-ups, {c.Via.Count} waypoints; {s:0.0} s on {RoutePlan.Threads} threads, heap up to {heap >> 20} MB");
            Is(c.Legs.Count > 6000, $"only {c.Legs.Count} jumps: not the route asked for"); Is(s < 20 * Slow.K, $"took {s:0.0} s"); Is(heap < 1500L << 20, $"the heap grew by {heap >> 20} MB");
        });
        T("route planner: a new ask supersedes the one in hand, and a cancelled plan stops and leaves nothing", () =>
        {
            var g = Galaxy.Of(7); var k = HullDef.Kestrel; var far = Core(g, 0.6); var near = g.Near(new D3(30, 0, 20), 8)[0].s; var p = new RoutePlanner();
            p.Ask(g, Full(k, StarSystem.Home, far.Id)); Is(p.Busy && p.Asked?.To == far.Id, "not planning"); p.Ask(g, Full(k, StarSystem.Home, near.Id)); var got = p.Wait(TimeSpan.FromSeconds(30 * Slow.K));
            Is(got != null && got.Ask.To == near.Id && p.Done == got && !p.Busy, $"superseded: done is {p.Done?.Ask.To}"); Thread.Sleep(50); Is(!p.Poll() && p.Done!.Ask.To == near.Id, "the superseded plan turned up");
            int v = p.Version; p.Ask(g, Full(k, StarSystem.Home, far.Id)); p.Cancel(); Is(!p.Busy && p.Version > v && p.Done!.Ask.To == near.Id && !p.Poll(), "cancelled, yet something changed");
            using var cts = new CancellationTokenSource(); cts.CancelAfter(100); var sw = Stopwatch.StartNew(); bool stopped = false; try { RoutePlan.Plan(Galaxy.Of(7), Full(HullDef.Pelican, StarSystem.Home, Core(g, 0.95).Id), cts.Token, null, 2); } catch (OperationCanceledException) { stopped = true; }
            Is(stopped && sw.ElapsedMilliseconds < 2000 * Slow.K, $"a cancelled plan ran on for {sw.ElapsedMilliseconds} ms, stopped {stopped}");
            p.Ask(g, Full(k, StarSystem.Home, near.Id)); Is(!p.Busy, "the same ask again planned again");
        });
        T("route planner: the jump autopilot flies a long planned course a stretch at a time, filling up at a waypoint and going on to the next", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; Fix(w.Ships[0]); Run(w, 3); Sit(w, p); Is(p.Seated, "could not sit down"); var s = w.Mine(p)!; p.Credits = 50000; s.Cargo.Remove("drill"); s.Cargo["patch"] = 2;   /* the load this course was laid for: a heavier ship stops for fuel before the first leg, then with full tanks jumps past the first waypoint */
            var far = w.Stars.Near(new D3(-420, 0, 380), 12)[0].s; var c = RoutePlan.Plan(w.Stars, RouteAsk.Of(s, far.Id)); Is(c.Legs != null && c.Via.Count >= 2, $"no long course: {c.Why} {c.Via.Count}");
            int k = c.Legs!.FindIndex(l => l.To.Id == c.Via[0]); var before = c.Legs[k].From; w.Submit(p.Id, new CCheat("star " + before.Id)); Run(w, 0.2); Is(s.SysId == before.Id, "the console did not move her");
            w.Submit(p.Id, new CShip("course", 0, far.Id + "|" + string.Join(",", c.Via))); Run(w, 0.1); Is(s.JumpDest == far.Id && s.JumpVia.SequenceEqual(c.Via), $"the course came without its waypoints: {s.JumpVia.Count}");
            var legs = w.RouteOf(s)!; Is(legs.Count >= 1 && legs[^1].To.Id == c.Via[0], "the drive does not make for the first waypoint"); s.Fuel = legs[0].Fuel + 4; int c0 = p.Credits;
            w.Submit(p.Id, new CShip("auto", 5)); double t = Until(w, () => s.SysId == c.Via[0] && s.Jumping == 0, 2400); Is(t >= 0, $"did not reach the waypoint: {s.SysId} '{s.ApNote}' {string.Join(" | ", s.Log.TakeLast(3))}");
            Is(s.JumpVia.Count == 0 || w.RouteOf(s) is { } nx && nx[^1].To.Id == c.Via[1] && s.JumpVia[0] == c.Via[1], $"past the waypoint the drive does not make for the next: {string.Join(",", s.JumpVia.Take(2))}");
            double t2 = Until(w, () => s.SysId != c.Via[0] && s.Jumping == 0, 3600); Is(t2 >= 0 && p.Credits < c0, $"did not fill up and go on: {s.Dock} autopilot {s.Autopilot} fill {s.JumpFill} fuel {s.Fuel:0} '{s.ApNote}' {string.Join(" | ", s.Log.TakeLast(3))}");
            Console.WriteLine($"        to the waypoint {t:0} s, filled up for {c0 - p.Credits} cr and jumped on {t2:0} s later, {s.JumpVia.Count} waypoints left");
        });
        T("route planner: a save holding a course across the galaxy loads and flies, with its waypoints, and an old one without them gets them as it goes", () =>
        {
            var w = World.Create(7, "Tester", false); var s = w.Ships[0]; s.Fuel = s.FuelMax; var far = Core(w.Stars, 0.95); var c = RoutePlan.Plan(w.Stars, RouteAsk.Of(s, far.Id), default, null, RoutePlan.Threads); Is(c.Legs != null, "no course: " + c.Why);
            w.Submit(w.Players[0].Id, new CShip("course", 0, far.Id + "|" + string.Join(",", c.Via))); Run(w, 0.1); var text = w.Save(); var sw = Stopwatch.StartNew(); var back = World.Load(text); var bs = back.Ships[0]; var legs = back.RouteOf(bs); double ms = sw.Elapsed.TotalMilliseconds;
            Is(bs.JumpDest == far.Id && bs.JumpVia.SequenceEqual(c.Via), $"the waypoints did not come back: {bs.JumpVia.Count} of {c.Via.Count}"); Is(legs is { Count: > 0 } && legs[^1].To.Id == c.Via[0], "loaded, the drive does not make for the first waypoint");
            var old = text.Replace("\"JumpVia\":[" + string.Join(",", c.Via.Select(v => $"\"{v}\"")) + "]", "\"JumpVia\":[]"); Is(old != text, "could not make an old save"); sw.Restart(); var ow = World.Load(old); var os = ow.Ships[0]; var ol = ow.RouteOf(os); double oms = sw.Elapsed.TotalMilliseconds;
            Is(os.JumpDest == far.Id && os.JumpVia.Count is > 0 and <= RoutePlan.Ahead && ol is { Count: > 0 }, $"an old save's long course: {os.JumpVia.Count} waypoints laid, {ol?.Count} legs");
            Console.WriteLine($"        loaded and planned the first stretch in {ms:0} ms with {c.Via.Count} waypoints, {oms:0} ms laying them anew for an old save"); Is(ms < 5000 * Slow.K && oms < 5000 * Slow.K, "loading took too long");
        });
    }
}
