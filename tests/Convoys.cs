using ColdBlack.Sim;

/// <summary>Convoys: a course planned for the worst ship, a shared jump after a countdown, arrival together in formation, fill-ups that the whole convoy waits for, a member who holds it up and is dropped, and the follow autopilot.</summary>
static class ConvoyTests
{
    static World New(ulong seed = 7) => World.Create(seed, "Ada", false);
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } }
    /// <summary>A second (third...) player, online, in a ship of the given hull, crew of the first both ways.</summary>
    static (Player p, Ship s) Mate(World w, string name, string model)
    {
        var a = w.Players[0]; var p = w.Join(name); w.Connect(p, true); var old = w.Mine(p)!; var s = old;
        if (model != "kestrel") { s = Ship.New(old.Id, HullDef.Of(model).Name, model); s.Owner = p.Id; s.Pos = old.Pos; s.Rot = old.Rot; s.Vel = old.Vel; s.RefVel = old.RefVel; w.Ships[w.Ships.IndexOf(old)] = s; p.Flies = s.Id; }
        Fix(s); s.Fuel = s.FuelMax; a.Crew.Add(p.Id); p.Crew.Add(a.Id); p.Credits = 50000; return (p, s);
    }
    /// <summary>Puts the ships side by side far out over the ecliptic, clear of every well, standing still.</summary>
    static void Clear(World w, params Ship[] ships) { for (int i = 0; i < ships.Length; i++) { var s = ships[i]; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU + new D3(i * 3000, 0, 0); s.Vel = s.RefVel = D3.Zero; s.Super = Sc.Off; s.Dock = DockState.Free; s.Landed = false; w.Moved(s); } }
    /// <summary>A star 18 to 26 ly from home that a convoy with these ships reaches in more than one jump, with a fill-up on the way past the first star.</summary>
    static string Far(World w, Ship lead)
    {
        var cv = w.ConvoyOf(lead)!; foreach (var (st, _) in w.Stars.Near(w.Stars.Home, 26).Where(x => x.s.Ly.Length is > 18 and < 26).OrderBy(x => x.s.Id))
        { lead.JumpDest = st.Id; var legs = w.ConvoyRoute(cv, lead); if (legs is { Count: >= 3 } && legs.Skip(1).Any(l => l.Refuel) && !legs[0].Refuel) return st.Id; }
        lead.JumpDest = ""; return "";
    }
    /// <summary>Runs the convoy on the jump autopilot until every ship is at the course's end. Checks at every tick that no ship changes system without the rest. The seconds it took, or -1.</summary>
    static double Through(World w, List<Ship> ships, string to, double most, Action<bool, string> Is, out int jumps)
    {
        jumps = 0; var at = ships.Select(s => s.SysId).ToList(); foreach (var s in ships) w.SetAutopilot(s, 5);
        for (int t = 0; t < most * 60; t++)
        {
            w.Tick(); w.Events.Clear(); var now = ships.Select(s => s.SysId).ToList(); if (!now.SequenceEqual(at)) { Is(now.Distinct().Count() == 1, $"jumped apart: {string.Join(", ", now)} at {t / 60.0:0} s"); at = now; jumps++; }
            foreach (var s in ships) if (s.Autopilot == 0 && s.SysId != to && s.JumpFill == 0 && s.Jumping == 0) { var lead = ships[0]; Is(false, $"{s.Name} stopped short in {s.SysId}: '{string.Join(" | ", s.Log.TakeLast(3))}'"); }
            if (ships.All(s => s.SysId == to && s.Jumping == 0)) return t / 60.0;
        }
        return -1;
    }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("convoy: the course is planned for the worst ship, the shortest reach and the smallest tank", () =>
        {
            var w = New(); var a = w.Players[0]; var k = w.Mine(a)!; Fix(k); k.Fuel = k.FuelMax; var (b, pel) = Mate(w, "Bob", "pelican"); Clear(w, k, pel);
            w.Submit(a.Id, new CSyn("convoy")); Run(w, 0.1); w.Submit(a.Id, new CSyn("cinvite", b.Id)); Run(w, 0.1); var cv = w.ConvoyOf(k)!; Is(cv != null && cv.Asked.Contains(b.Id), "not asked");
            w.Submit(b.Id, new CSyn("cjoin", cv!.Id)); Run(w, 0.1); Is(w.ConvoyOf(pel) == cv && cv.Ships.Count == 2, "did not join");
            var dest = Far(w, k); Is(dest != "", "no star with a fill-up on the way"); Run(w, 0.1); Is(pel.JumpDest == dest, "the member's course is not the leader's");
            var legs = w.RouteOf(k)!; double reach = Math.Min(JumpDrive.Range(k), JumpDrive.Range(pel)); Is(legs.All(l => l.Ly <= reach + 1e-6), $"a leg past the Pelican's reach of {reach:0.00} ly: {legs.Max(l => l.Ly):0.00}");
            var solo = JumpDrive.Route(w.Stars, k.SysId, dest, JumpDrive.Mass(k), false, k.H.Drive, k.FuelMax, k.Fuel)!; Is(legs.Count >= solo.Count, "the convoy's course is shorter than the Kestrel's own");
            var mine = w.RouteOf(pel)!; Is(mine.Select(l => l.To.Id).SequenceEqual(legs.Select(l => l.To.Id)) && mine[0].Fuel > legs[0].Fuel, "the Pelican's legs are not the same stars, with her own fuel");
            double perLy = JumpDrive.Fuel(JumpDrive.Mass(pel) + 0, 1), f = pel.Fuel; foreach (var l in mine) { if (l.Refuel) f = pel.FuelMax; f -= JumpDrive.Fuel(pel.H.Mass + pel.FuelMax * JumpDrive.FuelTonnes, l.Ly); Is(f > -1e-6, $"the Pelican runs dry before {l.To.Name}"); }
            Console.WriteLine($"        {legs.Count} jumps to {w.Stars.Get(dest)!.Name} (the Kestrel alone: {solo.Count}), fill-ups at {string.Join(", ", legs.Where(l => l.Refuel).Select(l => l.From.Name))}");
        });
        T("convoy: two ships, a Kestrel and a Pelican, over several jumps with a fuel stop, jump together and arrive together in formation", () =>
        {
            var w = New(); var a = w.Players[0]; var k = w.Mine(a)!; Fix(k); k.Fuel = k.FuelMax; a.Credits = 50000; var (b, pel) = Mate(w, "Bob", "pelican"); Clear(w, k, pel);
            w.Submit(a.Id, new CSyn("convoy")); Run(w, 0.1); w.Submit(a.Id, new CSyn("cinvite", b.Id)); Run(w, 0.1); w.Submit(b.Id, new CSyn("cjoin", w.ConvoyOf(k)!.Id)); Run(w, 0.1);
            var dest = Far(w, k); Is(dest != "", "no star"); Run(w, 0.1); int n = w.RouteOf(k)!.Count; var ships = new List<Ship> { k, pel }; double t = Through(w, ships, dest, 7200, Is, out int jumps);
            Is(t >= 0, $"not there: {string.Join("; ", ships.Select(s => $"{s.Name} in {s.SysId} '{s.ApNote}' {string.Join(" | ", s.Log.TakeLast(2))}"))}"); Is(jumps == n, $"{jumps} jumps for a course of {n}");
            Is(ships.All(s => s.Log.Any(l => l.Contains("fuel bought"))), "somebody did not fill up on the way");
        });
        T("convoy: three ships of three hulls arrive together, spaced apart, and the countdown waits for the last drive", () =>
        {
            var w = New(); var a = w.Players[0]; var k = w.Mine(a)!; Fix(k); k.Fuel = k.FuelMax; a.Credits = 50000; var (b, pel) = Mate(w, "Bob", "pelican"); var (c, mer) = Mate(w, "Cy", "merlin"); Clear(w, k, pel, mer);
            w.Submit(a.Id, new CSyn("convoy")); Run(w, 0.1); var cv = w.ConvoyOf(k)!; foreach (var q in new[] { b, c }) { w.Submit(a.Id, new CSyn("cinvite", q.Id)); Run(w, 0.1); w.Submit(q.Id, new CSyn("cjoin", cv.Id)); Run(w, 0.1); } Is(cv.Ships.Count == 3, "not three");
            var dest = Far(w, k); Is(dest != "", "no star"); Run(w, 0.1);
            w.ToggleJump(k); w.ToggleJump(pel); Run(w, JumpDrive.Charge + 2); Is(k.SysId == StarSystem.Home && k.Jumping == 1 && k.JumpT >= JumpDrive.Charge, "the leader jumped without the convoy"); Is(cv.Held.Contains("Cy"), "not holding for the third: " + cv.Held);
            w.ToggleJump(mer); Run(w, JumpDrive.Charge - 0.5); Is(k.SysId == StarSystem.Home, "jumped before the last drive charged"); Run(w, 1 + World.Countdown); Is(new[] { k, pel, mer }.All(s => s.Jumping == 2 && s.SysId != StarSystem.Home), "did not all go"); Run(w, JumpDrive.Transit + 0.5);
            var ps = new[] { k, pel, mer }.Select(s => s.Pos).ToList(); double near = double.MaxValue, far = 0; for (int i = 0; i < 3; i++) for (int j = i + 1; j < 3; j++) { near = Math.Min(near, (ps[i] - ps[j]).Length); far = Math.Max(far, (ps[i] - ps[j]).Length); }
            Is(near > World.Spacing * 0.5 && far < 10000, $"formation: closest {near:0} m, furthest {far:0} m: {string.Join("; ", new[] { k, pel, mer }.Select(s => $"{s.Name} {s.SysId} {s.Pos} {s.Jumping}"))}"); Is(new[] { k, pel, mer }.All(s => w.InWell(s) == null), "came out in a well");
            var ships = new List<Ship> { k, pel, mer }; int n = w.RouteOf(k)!.Count; double t = Through(w, ships, dest, 7200, Is, out int jumps); Is(t >= 0, $"not there: {string.Join("; ", ships.Select(s => $"{s.Name} in {s.SysId} '{s.ApNote}'"))}"); Is(jumps == n, $"{jumps} jumps for {n}");
        });
        T("convoy: a member who cancels holds the convoy with a radio line; the leader drops her and the rest jump", () =>
        {
            var w = New(); var a = w.Players[0]; var k = w.Mine(a)!; Fix(k); k.Fuel = k.FuelMax; var (b, pel) = Mate(w, "Bob", "pelican"); var (c, mer) = Mate(w, "Cy", "merlin"); Clear(w, k, pel, mer);
            w.Submit(a.Id, new CSyn("convoy")); Run(w, 0.1); var cv = w.ConvoyOf(k)!; foreach (var q in new[] { b, c }) { w.Submit(a.Id, new CSyn("cinvite", q.Id)); Run(w, 0.1); w.Submit(q.Id, new CSyn("cjoin", cv.Id)); Run(w, 0.1); }
            k.JumpDest = "s1"; Run(w, 0.1); foreach (var s in new[] { k, pel, mer }) w.ToggleJump(s); Run(w, JumpDrive.Charge + 1); Is(cv.Count > 0, "no countdown with every drive charged"); w.ToggleJump(mer); Run(w, World.Countdown + 1);
            Is(k.SysId == StarSystem.Home && pel.SysId == StarSystem.Home, "jumped without her"); Is(k.Log.Any(l => l.Contains("holding") && l.Contains("Cy")), "no radio line: " + string.Join(" | ", k.Log.TakeLast(3)));
            w.Submit(b.Id, new CSyn("cdrop", c.Id)); Run(w, 0.1); Is(cv.Ships.Count == 3, "a member dropped somebody"); w.Submit(a.Id, new CSyn("cdrop", c.Id)); Run(w, 0.1); Is(cv.Ships.Count == 2 && w.ConvoyOf(mer) == null && mer.Follow == "", "not dropped");
            Run(w, World.Countdown + 1); Is(k.SysId == "s1" && pel.SysId == "s1" && mer.SysId == StarSystem.Home, $"the rest did not go: {k.SysId} {pel.SysId} {mer.SysId}"); Run(w, JumpDrive.Transit + 1);
            w.Submit(a.Id, new CSyn("cleave")); Run(w, 0.1); Is(cv.Lead == b.Id && w.LeadOf(cv) == pel, "the next ship does not lead"); w.Submit(b.Id, new CSyn("cleave")); Run(w, 0.1); Is(w.Convoys.Count == 0, "an empty convoy is left");
        });
        T("follow autopilot: a member keeps loose formation on the leader, into supercruise and out again", () =>
        {
            var w = New(); var a = w.Players[0]; var k = w.Mine(a)!; Fix(k); var (b, mer) = Mate(w, "Bob", "merlin"); var st = w.Site("home/st2")!; var (sp, sv) = w.SiteNow[st.Id];
            k.Pos = sp + new D3(0, 30000, 0); mer.Pos = k.Pos + new D3(3000, 0, 2000); k.Vel = k.RefVel = mer.Vel = mer.RefVel = sv; w.Moved(k); w.Moved(mer);
            w.Submit(a.Id, new CSyn("convoy")); Run(w, 0.1); w.Submit(a.Id, new CSyn("cinvite", b.Id)); Run(w, 0.1); w.Submit(b.Id, new CSyn("cjoin", w.ConvoyOf(k)!.Id)); Run(w, 0.1);
            w.SetAutopilot(mer, 6); Run(w, 60); double d = (mer.Pos - k.Pos).Length; Is(d < 600 && (mer.Vel - k.Vel).Length < 3, $"not in formation after a minute: {d:0} m, {(mer.Vel - k.Vel).Length:0.0} m/s, '{mer.ApNote}'");
            k.Target = "home/st0"; w.SetAutopilot(k, 1); double t = 0; for (; t < 300 && !(k.Super == Sc.On && mer.Super == Sc.On); t++) Run(w, 1); Is(mer.Super == Sc.On, $"did not follow into supercruise: leader {k.Super} '{k.ApNote}', follower '{mer.ApNote}'");
            Run(w, 20); Is((mer.Pos - k.Pos).Length < 5000, $"lost in supercruise: {(mer.Pos - k.Pos).Length / 1000:0} km");
            for (t = 0; t < 1200 && k.Super != Sc.Off; t++) Run(w, 1); Run(w, 30); Is(mer.Super == Sc.Off && (mer.Pos - k.Pos).Length < 3000, $"not with the leader after the drop: {mer.Super}, {(mer.Pos - k.Pos).Length:0} m, '{mer.ApNote}'");
        });
    }
}
