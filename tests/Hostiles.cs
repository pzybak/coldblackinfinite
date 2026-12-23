using ColdBlack.Sim; using ColdBlack.Net;

/// <summary>Computer ships that fight (<c>sim/Wings.cs</c>, <c>sim/Dogfight.cs</c>, <c>sim/Ambush.cs</c>): each tier does what it is for (scavengers come at a ship and run early, pirates hail before they fight, police stop and fine, navies are deadly),
/// supercruise is always a way out and never broken, a careful pilot seldom loses her ship, ambushes wait where ships must arrive, and all of it survives a save and the wire and stays cheap.</summary>
static class HostileTests
{
    /// <summary>The sim's source folder, looked for upward from the test build; null when the build is outside the repository.</summary>
    static string? Sims() { for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent) if (File.Exists(Path.Combine(d.FullName, "sim", "Wings.cs"))) return Path.Combine(d.FullName, "sim"); return null; }
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    /// <summary>Out in clear space round the star, the ship mended, the player in the pilot seat, nothing in the hold.</summary>
    public static (World w, Player p, Ship s) Out(ulong seed = 7)
    {
        var w = World.Create(seed, "T", false, true); var p = w.Players[0]; var s = w.Ships[0]; Fix(s); s.Dock = DockState.Free; s.DockedAt = ""; p.Credits = 5000; p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; s.Assist = true; s.Cargo.Clear(); Clear(w, s); Run(w, 0.5); w.Events.Clear(); return (w, p, s);
    }
    static void Clear(World w, Ship s)
    {
        var sun = w.Sys.Bodies[0]; s.Pos = new D3(1.6, 0.05, 0.3).Norm() * 1.7 * StarSystem.AU + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (1.7 * StarSystem.AU)); s.Super = Sc.Off; s.Autopilot = 0; s.AngVel = D3.Zero;
        for (int k = 0; k < 40 && w.InWell(s) != null; k++) { s.Pos = (s.Pos - w.BodyNow[0]) * 1.2 + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (s.Pos - w.BodyNow[0]).Length); } w.Moved(s);
    }
    static void Arm(World w, Ship s) { w.Submit(w.Players[0].Id, new CCheat("arm")); w.Tick(); s.Shield = Weaponry.Shield("shield")!.Max; }
    static string Radio(World w) => string.Join(" | ", w.Events.Where(e => e.Kind == "radio").Select(e => e.Text.Replace("\n", ": ")));
    static int Hits(World w, string id) => w.Events.Count(e => e.Kind == "hit" && e.Who == id);
    static bool Hittable(Ship t) => !t.Destroyed && t.Dock == DockState.Free && t.Super == Sc.Off;
    static int HoldWorth(Ship s) => s.Cargo.Sum(kv => kv.Value * Items.Get(kv.Key).Price);
    static double TrapBase(Star x) => x.Claim.IsWild ? World.TrapWild : x.Claim.Lawless ? World.TrapDrift : World.TrapCore;
    /// <summary>So far from home's first station, moving with it, the player in the seat.</summary>
    static (World w, Player p, Ship s) Station(double dist, ulong seed = 7)
    {
        var (w, p, s) = Out(seed); var st = w.Sys.Ref("st0"); var (at, v) = w.SiteNow[st]; s.Pos = at + new D3(0.3, 0.1, 1).Norm() * dist; s.Vel = s.RefVel = v; s.Rot = Quat.Look((at - s.Pos).Norm(), D3.Up); w.Moved(s); Run(w, 0.2); w.Events.Clear(); return (w, p, s);
    }
    /// <summary>A friend's armed, shielded ship beside this one.</summary>
    static (Player q, Ship t) Friend(World w, Ship s, double dist)
    {
        var q = w.Join("Rhea"); w.Connect(q, true); var t = Ship.New("ship99", "Rhea's Kestrel", "kestrel"); foreach (var f in t.Faults.ToList()) t.Repair(f); foreach (var b in t.Breakers) b.Closed = true; t.Owner = q.Id; t.SysId = s.SysId; t.Pos = s.Pos + s.Rot * new D3(dist, 0, 0); t.Rot = s.Rot; t.Vel = t.RefVel = s.Vel;
        t.Rearm(); t.Guns[0] = t.Guns[1] = "autocannon"; t.ShieldGen = "shield"; t.Shield = 120; w.Ships.Add(t); q.Frame = t.Id; q.Walking = true; q.Pos = new(0, 0.05, -3.4); return (q, t);
    }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("hostiles: scavengers come at a ship and fire while they demand cargo; dumped cargo sends them off with it; hurt, they run early and are gone by supercruise", () =>
        {
            var (w, p, s) = Out(); s.Cargo["electronics"] = 6; var g = w.Muster("scav", s, 4000, size: 1)!; var sc = w.Ship_(g.Ships[0])!;
            Is(sc.Role == "scav" && sc.Flag == "" && sc.Ai != null && sc.Owner.StartsWith(World.Npc) && sc.Armed, $"{sc.Name}: {sc.Role} {sc.Flag} {string.Join(",", sc.Guns)}");
            for (int k = 0; k < 600 && !g.Open; k++) Run(w, 0.1); Is(g.Open && Radio(w).Contains("Dump your cargo"), "no demand: " + Radio(w)); Is(w.Contacts(s).Any(c => c.Id == sc.Id && c.Kind == "hostile"), "not hostile on the contacts list");
            Run(w, 10); Is(w.Events.Any(e => e.Kind == "gun" && e.Who == sc.Id), "the scavenger did not fire while it demanded"); double hull = s.Hull;
            w.Submit(p.Id, new CShip("dock")); Run(w, 0.2); var pod = w.FindAt(g.Pod); Is(pod != null && w.Lying(pod.Id).Count > 0 && s.Cargo.GetValueOrDefault("electronics") < 6, $"dumped: {s.Cargo.GetValueOrDefault("electronics")} electronics left, pod {g.Pod}");
            Is(s.Cargo.GetValueOrDefault("electronics") >= 4, $"dumped more than asked ({g.Demand} cr): {6 - s.Cargo.GetValueOrDefault("electronics")}"); w.Events.Clear(); Run(w, 40);
            Is(!w.Ships.Contains(sc) && !w.Wings.Contains(g), $"still here: stage {g.Stage}, mode {sc.Ai.Mode}, super {sc.Super}"); Is(Hits(w, s.Id) < 3, $"fired on after being paid: {Hits(w, s.Id)}"); Is(pod == null || w.Lying(pod!.Id).Count == 0, "they left the crates");
            // an empty-holded unarmed ship: they shoot; hurt a little, they run
            var (w2, p2, s2) = Out(); var g2 = w2.Muster("scav", s2, 3000, size: 1)!; var b = w2.Ship_(g2.Ships[0])!; Run(w2, 45); Is(g2.Stage == Wing.Fight && Hits(w2, s2.Id) > 0, $"stage {g2.Stage}, {Hits(w2, s2.Id)} hits");
            Is(b.Ai!.Nerve > 30 && b.Hull - b.Ai.Nerve < 25, $"runs at {b.Ai.Nerve:0} of {b.Hull:0}: not early"); b.Hull = b.Ai.Nerve - 1; w2.Events.Clear(); Run(w2, 2); Is(b.Ai.Mode == Moves.Flee && b.Stance == Stances.Running, "did not run");
            Run(w2, 40); Is(!w2.Ships.Contains(b), $"still here running: super {b.Super}, lock {w2.MassLock(b)}"); Is(Radio(w2).Contains("Not worth dying"), "said nothing: " + Radio(w2));
            // armed and shielded with a friend: they keep away
            var (w3, p3, s3) = Out(); Arm(w3, s3); var (q, t) = Friend(w3, s3, 300); var g3 = w3.Muster("scav", s3, 4000)!; Run(w3, 40); Is(!w3.Wings.Contains(g3) || g3.Stage == Wing.Leave, $"two armed ships: stage {g3.Stage}"); Is(Hits(w3, s3.Id) == 0, "they fired on a guarded ship");
        });
        T("hostiles: a pirate crew hails before it fires and holds fire until the time runs out; credits or cargo sent across send it away; refused, it attacks", () =>
        {
            var (w, p, s) = Out(); s.Cargo["electronics"] = 12; int c0 = p.Credits; var g = w.Muster("pirate", s, 5000, size: 3)!; Is(g.Ships.Count == 3 && g.Ships.All(id => w.Ship_(id)!.ShieldGen != ""), "a crew of three with shields");
            for (int k = 0; k < 600 && !g.Open; k++) Run(w, 0.1); Is(g.Open && g.Demand >= World.DemandLeast && Radio(w).Contains("cargo hatch"), $"no demand: {Radio(w)}"); var lead = w.Ship_(g.Ships[0])!;
            Is(lead.Demand == g.Demand && lead.Due > w.Now && lead.TakesCredits && lead.Stance == Stances.Hailing, $"the lead ship does not carry the demand: {lead.Demand} {lead.Due}"); Run(w, World.PirateWait - 4);
            Is(Hits(w, s.Id) == 0 && g.Open, $"fired during the hail: {Hits(w, s.Id)} hits, stage {g.Stage}"); w.Submit(p.Id, new CHail("pay")); Run(w, 0.2); Is(p.Credits == c0 - g.Demand && g.Stage == Wing.Leave, $"paid: {c0 - p.Credits} of {g.Demand}, stage {g.Stage}");
            Run(w, 40); Is(!w.Wings.Contains(g) && Hits(w, s.Id) == 0 && s.Cargo["electronics"] == 12, $"after paying: {w.Wings.Contains(g)}, {Hits(w, s.Id)} hits");
            // cargo out of the hatch, by the clearance key
            var (w2, p2, s2) = Out(); s2.Cargo["electronics"] = 12; var g2 = w2.Muster("pirate", s2, 5000)!; for (int k = 0; k < 600 && !g2.Open; k++) Run(w2, 0.1); int cr = p2.Credits; w2.Submit(p2.Id, new CShip("dock")); Run(w2, 0.2);
            Is(p2.Credits == cr && s2.Cargo["electronics"] < 12 && (12 - s2.Cargo["electronics"]) * 210 >= g2.Demand && g2.Stage == Wing.Scoop, $"dumped {12 - s2.Cargo.GetValueOrDefault("electronics")} for {g2.Demand}, stage {g2.Stage}"); Run(w2, 40); Is(!w2.Wings.Contains(g2) && Hits(w2, s2.Id) == 0, "did not take it and go");
            // refused: when time runs out, they fight
            var (w3, p3, s3) = Out(); s3.Cargo["electronics"] = 12; var g3 = w3.Muster("pirate", s3, 5000)!; for (int k = 0; k < 600 && !g3.Open; k++) Run(w3, 0.1); Run(w3, World.PirateWait + 25);
            Is(g3.Stage == Wing.Fight && Hits(w3, s3.Id) > 3 && s3.Hull < 100, $"stage {g3.Stage}, {Hits(w3, s3.Id)} hits, hull {s3.Hull:0}"); Is(Radio(w3).Contains("Time's up"), "said nothing on opening fire");
            Is(w3.Contacts(s3).Count(c => c.Kind == "hostile") == g3.Ships.Count, "contacts do not read hostile");
            // too little to bother with
            var (w4, p4, s4) = Out(); p4.Credits = 100; var g4 = w4.Muster("pirate", s4, 4000)!; Run(w4, 40); Is(g4.Stage == Wing.Leave || !w4.Wings.Contains(g4), $"stayed for nothing: stage {g4.Stage}"); Is(Hits(w4, s4.Id) == 0, "shot a ship with nothing");
        });
        T("hostiles: police near a lawful station stop a wanted ship; held still, the fine comes out of the account, the warrant is lifted and banned goods are seized; running is fined and fired on", () =>
        {
            var (w, p, s) = Station(20000); var st = w.Sys.Sites.First(x => x.Id == w.Sys.Ref("st0")); var fac = st.Faction; var law = Civ.Of(fac).Law; string? banned = law.Contraband.Select(c => c.good).FirstOrDefault();
            p.Credits = 3000; p.Civic.Fines.Add(new Fine { Faction = fac, Why = "test", Where = st.Name, Amount = 700, At = w.Now - Civ.Grace - 10, Told = true }); if (banned != null) s.Cargo[banned] = 3; Is(w.Wanted(p, fac), "not wanted");
            Run(w, 1.5); var g = w.Wings.FirstOrDefault(x => x.Mark == s.Id); Is(g != null && g.Kind == "police" && g.Faction == fac, $"no patrol came for a wanted ship: {string.Join(",", w.Wings.Select(x => x.Kind))}");
            var cop = w.Ship_(g!.Ships[0])!; Is(cop.Flag == fac && cop.Name.Contains("Patrol") && w.Contacts(s).Any(c => c.Id == cop.Id && c.Kind == "police"), $"{cop.Name} under {cop.Flag}");
            for (int k = 0; k < 600 && !g.Open; k++) Run(w, 0.1); Is(g.Open && Radio(w).Contains("hold position for inspection") && Radio(w).Contains("warrant"), "no order to stop: " + Radio(w));
            Run(w, World.HoldFor + 4); Is(!p.Civic.Fines.Any(f => f.Faction == fac) && p.Credits == 3000 - 700 - (banned != null ? p.Civic.Fines.Sum(f => 0) : 0) - (banned != null ? (int)Math.Round(Math.Max(Civ.ContrabandLeast, (int)(Civ.ContrabandTimes * Items.Get(banned).Price * 3)) * law.Fines) : 0), $"fines left: {string.Join("; ", p.Civic.Fines.Select(f => f.Why + " " + f.Amount))}, credits {p.Credits}");
            Is(banned == null || !s.Cargo.ContainsKey(banned), "banned goods not seized"); Is(Hits(w, s.Id) == 0 && g.Stage == Wing.Leave, $"stage {g.Stage}"); Is(Radio(w).Contains("You may go"), "not let go: " + Radio(w)); Run(w, 30); Is(!w.Wings.Any(x => x.Mark == s.Id), "stopped again at once");
            // running: fined for it and fired on; a chase follows her to where she drops out
            var (w2, p2, s2) = Station(20000); p2.Civic.Fines.Add(new Fine { Faction = fac, Why = "test", Where = st.Name, Amount = 700, At = w2.Now - Civ.Grace - 10, Told = true }); Run(w2, 1.5); var g2 = w2.Wings.First(x => x.Mark == s2.Id); s2.Throttle = 0.3;   /* not stopping */
            for (int k = 0; k < 600 && !g2.Open; k++) Run(w2, 0.1); var ids = g2.Ships.ToList(); Run(w2, World.PoliceWait + 1);
            Is(g2.Stage == Wing.Fight && p2.Civic.Fines.Any(f => f.Why.Contains("failing to stop")), $"stage {g2.Stage}; {string.Join("; ", p2.Civic.Fines.Select(f => f.Why))}"); Run(w2, 15); Is(w2.Events.Any(e => e.Kind == "gun" && ids.Contains(e.Who)), $"not fired on: {string.Join(" ", g2.Ships.Select(id => w2.Ship_(id)).Where(x => x != null).Select(x => $"{x!.Ai!.Mode}/{(x.Pos - s2.Pos).Length:0}/t{x.Turret}/{x.Stance}"))} she {s2.Super} {(s2.Vel - s2.RefVel).Length:0} m/s; {Radio(w2)}");
            s2.Rot = Quat.Look((s2.Pos - w2.SiteNow[st.Id].pos).Norm(), D3.Up); w2.Submit(p2.Id, new CShip("super")); Run(w2, 6); Is(s2.Super == Sc.On && !s2.Destroyed, $"she did not get away: {s2.Super} hull {s2.Hull:0} {string.Join("; ", s2.Log.TakeLast(3))}"); Run(w2, 10); Is(g2.Stage == Wing.Chase && !w2.Ships.Any(x => x.Wing == g2.Id), $"chase: stage {g2.Stage}"); w2.Events.Clear();
            w2.Submit(p2.Id, new CShip("super")); Run(w2, 20); Is(g2.Stage == Wing.Fight && w2.Ships.Count(x => x.Wing == g2.Id) > 0 && w2.Ships.Where(x => x.Wing == g2.Id).All(x => (x.Pos - s2.Pos).Length < 9000), $"did not come out by her: stage {g2.Stage}, {Radio(w2)}");
        });
        T("hostiles: a navy flight comes for a ship wanted for murder, and is deadly; surrender pays the fines and lets her go", () =>
        {
            var (w, p, s) = Station(22000); var st = w.Sys.Sites.First(x => x.Id == w.Sys.Ref("st0")); var fac = st.Faction; p.Credits = 40000;
            p.Civic.Fines.Add(new Fine { Faction = fac, Why = "destroying Rhea's ship Kestrel", Where = st.Name, Amount = 15000, At = w.Now - 60 }); Run(w, 1.5); var g = w.Wings.FirstOrDefault(x => x.Mark == s.Id);
            Is(g != null && g.Kind == "navy" && g.Ships.All(id => w.Ship_(id)!.Model == "pelican" && w.Ship_(id)!.ShieldGen == "shield2"), $"no navy: {g?.Kind}"); for (int k = 0; k < 600 && !g!.Open; k++) Run(w, 0.1); s.Throttle = 0.5;   /* not stopping */
            Is(Radio(w).Contains("wanted for destroying"), "no word of the crime: " + Radio(w)); Run(w, World.PoliceWait + 20); Is(s.Hull < 60 || s.Destroyed, $"a navy flight barely hurt an unshielded Kestrel in 20 s: hull {s.Hull:0}");
            var (w2, p2, s2) = Station(22000); p2.Credits = 40000; p2.Civic.Fines.Add(new Fine { Faction = fac, Why = "destroying Rhea's ship Kestrel", Where = st.Name, Amount = 15000, At = w2.Now - 60 }); Run(w2, 1.5); var g2 = w2.Wings.First(x => x.Mark == s2.Id); s2.Throttle = 0.3;   /* not stopping */
            for (int k = 0; k < 600 && !g2.Open; k++) Run(w2, 0.1); w2.Submit(p2.Id, new CShip("dock")); Run(w2, World.HoldFor + 3); Is(!p2.Civic.Fines.Any() && p2.Credits == 40000 - 15000 && Hits(w2, s2.Id) == 0, $"surrender: {p2.Credits}, {p2.Civic.Fines.Count} fines, {Hits(w2, s2.Id)} hits");
        });
        T("hostiles: supercruise is the way out and nobody breaks it: a ship under fire charges and goes; a crew that follows comes out near her once, then she outruns it", () =>
        {
            var (w, p, s) = Out(); s.Cargo["electronics"] = 12; Arm(w, s); s.ShieldGen = "shield2"; s.Shield = 260; var g = w.Muster("pirate", s, 1500, size: 3)!; g.Follows = 1; for (int k = 0; k < 600 && !g.Open; k++) Run(w, 0.1); w.Submit(p.Id, new CHail("refuse")); Run(w, 8);
            Is(g.Stage == Wing.Fight && Hits(w, s.Id) > 0, $"stage {g.Stage}"); w.Submit(p.Id, new CShip("super")); w.Tick(); double charge = 0; int n = 0; while (s.Super == Sc.Charging && n++ < 600) { w.Tick(); charge = Math.Max(charge, s.ScCharge); }
            Is(s.Super == Sc.On && !s.Destroyed && n < 320, $"under fire the charge went {charge:0.00} and the drive is {s.Super} after {n} ticks: {string.Join("; ", w.Events.Where(e => e.Kind == "msg").Select(e => e.Text).TakeLast(3))}; {string.Join("; ", s.Log.TakeLast(3))}, dead {p.Dead} seated {p.Seated}"); Run(w, 12); Is(g.Stage == Wing.Chase && w.Ships.All(x => x.Wing != g.Id), $"stage {g.Stage}, she is {s.Super}, {string.Join("; ", s.Log.TakeLast(4))}, {Radio(w)}");
            w.Submit(p.Id, new CShip("super")); Run(w, 20); Is(g.Stage == Wing.Fight && Radio(w).Contains("lost us"), $"they did not follow her: stage {g.Stage}"); Run(w, 3);
            w.Submit(p.Id, new CShip("super")); Run(w, 12); Is(g.Stage == Wing.Leave || !w.Wings.Contains(g), $"followed twice: stage {g.Stage}, follows {g.Follows}"); w.Submit(p.Id, new CShip("super")); w.Events.Clear(); Run(w, 25); Is(Hits(w, s.Id) == 0 && !w.Ships.Any(x => x.Ai != null), "they came again");
            var simDir = Sims(); var src = simDir == null ? "" : string.Join("\n", new[] { "Wings.cs", "Dogfight.cs", "Ambush.cs" }.Select(f => File.ReadAllText(Path.Combine(simDir, f)))); if (simDir == null) Console.WriteLine("        (sim sources not found from this build folder: the source check skipped)");
            Is(!System.Text.RegularExpressions.Regex.IsMatch(src, @"Drop\(\s*(mark|m|t)\b|(mark|m)\.Super\s*=|(mark|m)\.ScCharge\s*="), "a wing touches its mark's drive");
        });
        T("hostiles: the computer pilot flies with a player's controls, hits what it aims at, and the police called to a pirate attack drive the pirates off", () =>
        {
            var (w, p, s) = Out(); var g = w.Muster("pirate", s, 2500, size: 1)!; var x = w.Ship_(g.Ships[0])!; var fl = new List<double>(); double worst = 0;
            for (int k = 0; k < 60 * 50; k++) { w.Tick(); if (x.Destroyed) break; worst = Math.Max(worst, Math.Max(Math.Abs(x.Throttle), Math.Max(x.Strafe.Length / Math.Sqrt(2), Math.Max(Math.Abs(x.Rates.X), Math.Max(Math.Abs(x.Rates.Y), Math.Abs(x.Rates.Z)))))); if (!x.Assist || x.Autopilot != 0) worst = 99; }
            Is(worst <= 1.0001, $"controls beyond a player's: {worst}"); Is(x.AngVel.Length <= 2.5 + 1e-9 && (x.Vel - x.RefVel).Length <= x.H.Cap * 1.3, $"spin {x.AngVel.Length:0.00}, speed {(x.Vel - x.RefVel).Length:0}");
            Is(g.Stage == Wing.Fight && Hits(w, s.Id) > 15, $"a lone pirate in a fight hit {Hits(w, s.Id)} times in 50 s (stage {g.Stage})");
            // lawful space: a patrol comes, and the pirates go
            var (w2, p2, s2) = Station(45000); s2.Cargo["electronics"] = 10; var g2 = w2.Muster("pirate", s2, 3000)!; for (int k = 0; k < 600 && !g2.Open; k++) Run(w2, 0.1); w2.Submit(p2.Id, new CHail("refuse")); Run(w2, 2);
            Is(g2.Called && w2.Wings.Any(c => c.Against == g2.Id), "nobody called the police"); Run(w2, 90); Is(w2.Wings.Any(c => c.Against == g2.Id && c.Ships.Count > 0) || !w2.Wings.Contains(g2), "the patrol never came");
            Is(!w2.Wings.Contains(g2) || g2.Stage == Wing.Leave, $"pirates still fighting with the patrol there: stage {g2.Stage}; {Radio(w2)}");
        });
        T("hostiles: the same fight in the same world goes the same way every time, and a save made mid-fight carries on exactly as the world it came from", () =>
        {
            string Fight() { var (w, p, s) = Out(); s.Cargo["electronics"] = 12; Arm(w, s); var g = w.Muster("pirate", s, 3000)!; Run(w, 20); w.Submit(p.Id, new CHail("refuse")); Run(w, 25); return $"{s.Hull:R} {s.Shield:R} " + string.Join(" ", g.Ships.Select(id => w.Ship_(id)).Where(x => x != null).Select(x => $"{x!.Hull:R} {x.Pos.X:R}")); }
            var a = Fight(); var b = Fight(); Is(a == b, $"two runs differ:\n {a}\n {b}");
            var (wa, pa, sa) = Out(); sa.Cargo["electronics"] = 12; Arm(wa, sa); var ga = wa.Muster("pirate", sa, 2500, size: 3)!; Run(wa, 15); wa.Submit(pa.Id, new CHail("refuse")); Run(wa, 6);
            Is(ga.Stage == Wing.Fight && wa.Shots.Count > 0, $"no fight to save: stage {ga.Stage}"); var wb = World.Load(wa.Save()); wb.Players[0].Online = true; var sb = wb.Ship_(sa.Id)!;
            Is(wb.Wings.Count == wa.Wings.Count && wb.Ships.Count(x => x.Ai != null) == wa.Ships.Count(x => x.Ai != null), "the wings were not saved");
            for (int i = 0; i < 600; i++) { wa.Tick(); wb.Tick(); }
            string St(World w) => string.Join(" ", w.Ships.Where(x => x.Ai != null || x.Id == sa.Id).Select(x => $"{x.Id}:{x.Hull:R}/{x.Shield:R}/{x.Pos.X:R}/{x.Ai?.Mode}"));
            Is(St(wa) == St(wb), $"apart after a load:\n {St(wa)}\n {St(wb)}");
        });
        T("network: a client sees the wing, its hail and its demand, its contacts read hostile, and its answer goes through as a command", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); var r = lan.Add("Trader"); lan.Run(4); Is(r.Stage == Replica.Step.Playing, "not playing");
            var p = w.Who(r.Me)!; var s = w.Mine(p)!; Fix(s); if (s.Dock != DockState.Free) { s.Dock = DockState.Free; s.DockedAt = ""; } Clear(w, s); p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; p.Credits = 5000; s.Cargo["electronics"] = 10;
            var g = w.Muster("pirate", s, 3000)!; for (int k = 0; k < 600 && !g.Open; k++) lan.Run(0.1); lan.Run(0.5); var rl = r.W.Ship_(g.Ships[0]);
            Is(rl != null && rl.Role == "pirate" && rl.Stance == Stances.Hailing && rl.Demand == g.Demand && rl.Foe == s.Id && rl.TakesCredits, $"the client's copy: {rl?.Role} {rl?.Stance} {rl?.Demand}"); Is(r.W.Events.Any(e => e.Kind == "radio" && e.Text.Contains("cargo hatch")), "no hail heard");
            var mine = r.W.Ship_(s.Id)!; Is(r.W.Contacts(mine).Count(c => c.Kind == "hostile") == g.Ships.Count, "the client's contacts do not read hostile"); Is(rl!.Ai == null, "the client has the computer pilot's mind");
            r.Send(new CHail("pay")); lan.Run(1); Is(p.Credits == 5000 - g.Demand && g.Stage == Wing.Leave, $"paid {5000 - p.Credits}, stage {g.Stage}");
        });
        T("hostile commands: answers to hails from strangers, from out of the seat, or with nonsense change nothing and never go below nothing", () =>
        {
            var (w, p, s) = Out(); s.Cargo["electronics"] = 10; var g = w.Muster("pirate", s, 2500)!; for (int k = 0; k < 600 && !g.Open; k++) Run(w, 0.1);
            var m = w.Join("Mallory"); w.Connect(m, true); m.Frame = s.Id; m.Walking = true; m.Pos = new(0, 0.05, -3.4); m.Credits = 9000; foreach (var x in new[] { "pay", "dump", "submit", "refuse", "", "nonsense" }) foreach (var id in new[] { "", g.Id, "w999", "nonsense" }) w.Submit(m.Id, new CHail(x, id)); Run(w, 0.2);
            Is(g.Open && m.Credits == 9000 && s.Cargo["electronics"] == 10, "a stranger answered"); p.Seated = false; w.Submit(p.Id, new CHail("pay")); Run(w, 0.2); Is(g.Open && p.Credits == 5000, "answered out of the seat"); p.Seated = true;
            p.Credits = 10; w.Submit(p.Id, new CHail("pay")); w.Submit(p.Id, new CHail("submit", "w999")); Run(w, 0.2); Is(g.Open && p.Credits == 10, $"paid with nothing: {p.Credits}");
            s.Cargo.Clear(); w.Submit(p.Id, new CHail("dump")); Run(w, 0.2); Is(g.Open && w.Finds.Count == 0, "dumped an empty hold");
        });
        T("ambushes: lie at arrival points, more in wild and lawless space and at fuel stops busy routes funnel through, less for convoys and armed ships; met pirates are on the chart", () =>
        {
            var (w, p, s) = Out(); var home = w.Stars.Home; var all = w.Stars.Near(home, 400).Select(x => x.s).ToList(); var near = all.Take(3000).ToList();
            var wild = all.FirstOrDefault(x => x.Claim.IsWild); var drift = all.FirstOrDefault(x => x.Claim.Lawless); var choke = near.FirstOrDefault(x => w.Choke(x)); var core = home;
            Is(wild != null && drift != null, "no wild or Drift star near home"); Is(w.Danger(drift!) > w.Danger(wild!) && w.Danger(wild!) > w.Danger(core) && w.Danger(core) > 0, $"danger: Drift {w.Danger(drift!):0.000}, wild {w.Danger(wild!):0.000}, home {w.Danger(core):0.000}");
            Console.WriteLine($"        danger: home {w.Danger(core):0.000}, wild {w.Danger(wild!):0.000}, the Drift {w.Danger(drift!):0.000}; {near.Count(x => w.Choke(x))} chokepoints of the {near.Count} stars nearest home{(choke != null ? $", e.g. {choke.Name} at {w.Danger(choke):0.000}" : "")}");
            Is(choke == null || w.Danger(choke) > TrapBase(choke) * 1.5, "a chokepoint is no more dangerous");
            double lone = w.TrapShare(s); s.Rearm(); s.Guns[0] = "autocannon"; s.ShieldGen = "shield"; s.Shield = 100; Is(w.TrapShare(s) < lone, "an armed ship is no safer");
            // arrivals in the Drift: about one in seven met
            int met = 0, tries = 0; w.Submit(p.Id, new CCheat("star " + drift!.Id)); w.Tick(); s.Shield = 0; s.ShieldGen = "";
            for (int i = 0; i < 300; i++) { w.Now += World.TrapQuiet + 1; foreach (var g in w.Wings.ToList()) { foreach (var id in g.Ships) w.Ships.RemoveAll(x => x.Id == id); w.Wings.Remove(g); } int n = w.Wings.Count; w.Trap(s); tries++; if (w.Wings.Count > n) met++; }
            Is(met > tries * w.Danger(drift) * 0.5 && met < tries * w.Danger(drift) * 1.6 + 3, $"{met} ambushes in {tries} arrivals at {w.Danger(drift):0.000}"); Is(w.Piracy.TryGetValue(drift.Id, out var sg) && sg.Seen == met, "not on the chart");
            int again = w.Wings.Count; w.Trap(s); Is(w.Wings.Count == again, "rolled again at once");
        });
        T("ambushes: a careful pilot (pays what is asked when she can, stops for the police, and otherwise runs in supercruise at once) seldom loses her ship", () =>
        {
            var tiers = new[] { "scav", "scav", "scav", "pirate", "pirate", "pirate", "pirate", "pirate", "police", "navy" }; int n = 0, lost = 0, hurt = 0, paid = 0, ran = 0; var why = new List<string>(); object l = new();
            Parallel.For(0, 4, part =>
            {
                for (int i = part; i < 48; i += 4)
                {
                    var r = new Rng(Rng.Hash(91, (ulong)i)); var kind = tiers[r.Int(0, tiers.Length - 1)]; var (w, p, s) = kind is "police" or "navy" ? Station(22000, (ulong)(7 + i % 3)) : Out((ulong)(7 + i % 3)); p.Credits = (int)r.Int(0, 3) * 1500;
                    if (r.Chance(50)) s.Cargo["electronics"] = (int)r.Int(2, 14); if (r.Chance(40)) Arm(w, s); if (kind == "navy") p.Civic.Fines.Add(new Fine { Faction = w.SpaceLaw(s).faction, Why = "destroying a ship", Amount = 15000, At = w.Now - 60 });
                    var g = kind is "police" or "navy" ? null : w.Muster(kind, s, r.Range(3500, 7000)); bool fled = false, payed = false;
                    for (int k = 0; k < 1500 && !s.Destroyed; k++)
                    {
                        Run(w, 0.1); g ??= w.Wings.FirstOrDefault(x => x.Mark == s.Id); if (g == null) continue; if (!w.Wings.Contains(g) && !w.Ships.Any(x => x.Ai != null && Hittable(x))) break;
                        bool shot = w.Events.Any(e => e.Kind == "hit" && e.Who == s.Id); w.Events.Clear();
                        if (g.Open && !fled && !payed) { if (g.Law) { if (kind == "police" || p.Credits >= w.Owed(p, g.Faction)) { w.Submit(p.Id, new CShip("dock")); payed = true; } } else if (g.Kind == "pirate" && (p.Credits >= g.Demand || HoldWorth(s) >= g.Demand) || g.Kind == "scav" && HoldWorth(s) >= g.Demand) { w.Submit(p.Id, new CShip("dock")); payed = true; } }
                        if (!payed && (shot || g.Open && !g.Law) || g.Stage == Wing.Fight && !payed) { if (s.Super == Sc.Off) { if (!fled) s.Rot = Quat.Look((s.Pos - w.Ship_(g.Ships.FirstOrDefault() ?? "")?.Pos ?? s.Pos + s.Rot * D3.Forward).Norm() is var aw && aw.Length > 0.5 ? aw : s.Rot * D3.Forward, D3.Up); w.Submit(p.Id, new CShip("super")); fled = true; } }
                        if (s.Super == Sc.On && k % 150 == 149) w.Submit(p.Id, new CShip("super"));   /* drop out after a while, and see if they follow */
                    }
                    lock (l) { n++; if (s.Destroyed) { lost++; why.Add($"{kind} #{i}: {s.Log.LastOrDefault()}"); } if (s.Hull < 50) hurt++; if (payed) paid++; if (fled) ran++; }
                }
            });
            Console.WriteLine($"        careful: {n} encounters, {lost} ships lost, {hurt} more than half hurt, {paid} paid or stopped, {ran} ran"); foreach (var x in why) Console.WriteLine("          " + x);
            Is(lost <= n * 0.05, $"{lost} of {n} careful pilots lost their ships");
            // and for comparison, a stubborn one: never pays or stops, fights if armed, and runs only once the hull is below half
            int n2 = 0, lost2 = 0, ran2 = 0; Parallel.For(0, 4, part =>
            {
                for (int i = part; i < 24; i += 4)
                {
                    var r = new Rng(Rng.Hash(92, (ulong)i)); var kind = new[] { "scav", "pirate", "pirate", "police" }[r.Int(0, 3)]; var (w, p, s) = kind == "police" ? Station(22000, (ulong)(7 + i % 3)) : Out((ulong)(7 + i % 3)); s.Cargo["electronics"] = 8; if (r.Chance(50)) Arm(w, s); s.Throttle = 0.4;
                    if (kind == "police") p.Civic.Fines.Add(new Fine { Faction = w.SpaceLaw(s).faction, Why = "test", Amount = 700, At = w.Now - Civ.Grace - 10, Told = true }); var g = kind == "police" ? null : w.Muster(kind, s, r.Range(3000, 5000)); bool fled = false;
                    for (int k = 0; k < 1500 && !s.Destroyed; k++)
                    {
                        Run(w, 0.1); g ??= w.Wings.FirstOrDefault(x => x.Mark == s.Id); if (g == null) continue; if (!w.Wings.Contains(g) && !w.Ships.Any(x => x.Ai != null && Hittable(x))) break;
                        var foe = g.Ships.Select(id => w.Ship_(id)).FirstOrDefault(x => x != null && Hittable(x)); if (foe != null && s.Super == Sc.Off && !fled) { s.Rot = Quat.Look((foe.Pos - s.Pos).Norm(), D3.Up); s.Lock = foe.Id; p.In = new MoveInput { Fire = (foe.Pos - s.Pos).Length < 1500 }; }
                        if (s.Hull < 50 && !fled) { p.In = default; s.Rot = Quat.Look((s.Pos - (foe?.Pos ?? s.Pos - s.Rot * D3.Forward)).Norm(), D3.Up); w.Submit(p.Id, new CShip("super")); fled = true; }
                        if (fled && s.Super == Sc.Off && k % 50 == 0) w.Submit(p.Id, new CShip("super"));
                    }
                    lock (l) { n2++; if (s.Destroyed) lost2++; if (fled) ran2++; }
                }
            });
            Console.WriteLine($"        stubborn: {n2} encounters, {lost2} ships lost, {ran2} ran at half hull");
        });
    }
}
