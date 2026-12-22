using ColdBlack.Sim;

/// <summary>The civilizations layer: factions, standing, law and faction jobs. Run from Program.cs with its own T and Is.</summary>
static class CivTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Do(World w, string line) { w.Submit("p1", new CCheat(line)); w.Tick(); }
    static void Trade(World w, string what, string id = "", int n = 1) { w.Submit("p1", new CTrade(what, id, n)); w.Tick(); }
    /// <summary>A debug game (no debt) with the ship docked at a station.</summary>
    static (World w, Player p, Ship s) Docked(string at = "st0") { var w = World.Create(7, "T", false, true); var p = w.Players[0]; foreach (var l in new[] { "fix", "fill", "dock " + at }) Do(w, l); var s = w.Ships[0]; s.Cargo.Clear(); p.Credits = 20000; Run(w, 0.3); return (w, p, s); }
    static string F(World w, string local) => w.FactionAt("home/" + local);

    public static void Run(Action<string, Action> T, Action<bool, string> Is)
    {
        Console.WriteLine("civilizations");
        T("factions: every station in 100 systems belongs to a faction written by hand, and any other name is a quiet power without law", () =>
        {
            for (ulong sd = 1; sd <= 100; sd++) foreach (var x in StarSystem.Generate(sd).Sites.Where(x => x.Def == "station")) Is(Civ.All.Any(f => f.Name == x.Faction && f.Lawful && f.Jobs.Length > 0), $"seed {sd}: {x.Name} belongs to '{x.Faction}'");
            var odd = Civ.Of("Sons of Nobody"); Is(!odd.Lawful && odd.Jobs.Length == 0 && odd.Name == "Sons of Nobody", "unknown faction"); Is(Civ.Of("The Drift") is { Lawful: false }, "the Drift keeps no law");
            Is(Civ.Step(0) == Standing.Neutral && Civ.Step(Civ.TrustedAt) == Standing.Trusted && Civ.Step(Civ.HonouredAt) == Standing.Honoured && Civ.Step(Civ.DistrustedAt) == Standing.Distrusted && Civ.Step(Civ.HostileAt) == Standing.Hostile, "steps");
        });
        T("standing: an ordinary contract earns no standing; a faction's own job does, and costs a little with its rival; giving one up costs some", () =>
        {
            var (w, p, s) = Docked(); var f0 = F(w, "st0"); var c = new Contract { Id = "home/t1", Kind = "haul", Good = "steel", Qty = 5, From = "home/st0", To = "home/st1", Client = "Ansel Freight", Pay = 900, Title = "Haul test", Expires = w.Now + 90000 }; w.Econ.St("home/st0").Board.Add(c);
            Trade(w, "accept", c.Id); Is(p.Jobs.Count == 1, "accepted"); Do(w, "dock st1"); Trade(w, "deliver", c.Id); Is(p.Jobs.Count == 0 && p.Civic.Rep.Count == 0, $"{f0}: {w.Rep(p, f0)}");
            var fac = Civ.Of(F(w, "st1")); var fj = new Contract { Id = "home/t2", Kind = "supply", Good = "ration", Qty = 2, From = "home/st1", To = "home/st1", Client = fac.Name, Faction = fac.Name, Pay = 300, Title = "Faction test", Expires = w.Now + 90000 }; w.Econ.St("home/st1").Board.Add(fj);
            double was = w.Rep(p, fac.Name), rival = w.Rep(p, fac.Rival); Trade(w, "accept", fj.Id); p.Give("ration", 2); Trade(w, "deliver", fj.Id); Is(w.Rep(p, fac.Name) == was + Civ.FactionJobRep && w.Rep(p, fac.Rival) == rival - Civ.RivalCut, $"{fac.Name} {w.Rep(p, fac.Name)}, rival {fac.Rival} {w.Rep(p, fac.Rival)}"); Is(p.Civic.Last[fac.Name].Contains(fac.Short), "the cause is kept: " + p.Civic.Last[fac.Name]);
            var q = new Contract { Id = "home/t3", Kind = "supply", Good = "ration", Qty = 2, From = "home/st1", To = "home/st1", Client = fac.Name, Faction = fac.Name, Pay = 300, Title = "Faction test 2", Expires = w.Now + 90000 }; w.Econ.St("home/st1").Board.Add(q); Trade(w, "accept", q.Id); was = w.Rep(p, fac.Name); Trade(w, "quit", q.Id); Is(w.Rep(p, fac.Name) == was + Civ.QuitRep, "given up: " + w.Rep(p, fac.Name));
            var j = World.Load(w.Save()).Players[0]; Is(j.Civic.Rep[fac.Name] == p.Civic.Rep[fac.Name] && j.Civic.Last.Count == p.Civic.Last.Count, "standing is saved");
        });
        T("customs: stims docking at an Authority station are seized and fined with the reason; sealed client cargo passes; the Republics keep no customs", () =>
        {
            var (w, p, s) = Docked("st1"); Is(F(w, "st0") == "Concord Authority", "st0 is the Authority's: " + F(w, "st0")); s.Cargo["stim"] = 4; p.Give("stim", 2); w.Events.Clear(); Do(w, "dock st0");
            Is(!s.Cargo.ContainsKey("stim") && !p.Has("stim"), "seized"); Is(p.Civic.Fines.Count == 2 && p.Civic.Fines.All(f => f.Faction == "Concord Authority" && f.Why.Contains("stim") && f.Amount >= Civ.ContrabandLeast), string.Join("; ", p.Civic.Fines.Select(f => $"{f.Amount} {f.Why}")));
            Is(w.Events.Any(e => e.Kind == "radio" && e.Who == p.Id && e.Text.Contains("Fined") && e.Text.Contains("credit office")), "told on the radio"); Is(w.Rep(p, "Concord Authority") == 2 * Civ.ContrabandRep, "standing " + w.Rep(p, "Concord Authority"));
            p.Civic.Fines.Clear(); w.Events.Clear(); var c = new Contract { Id = "home/t4", Kind = "haul", Good = "stim", Qty = 6, From = "home/st1", To = "home/st0", Client = "Saint Clair Biomedical", Pay = 900, Title = "Sealed stims", Expires = w.Now + 90000 }; p.Jobs.Add(c); s.Cargo["stim"] = 6; Do(w, "dock st0");
            Is(s.Cargo.GetValueOrDefault("stim") == 6 && p.Civic.Fines.Count == 0, "client cargo under seal passes"); Is(w.Events.Any(e => e.Kind == "radio" && e.Text.Contains("customs")), "a clean scan is announced");
            p.Jobs.Clear(); p.Give("stim", 3); w.Site("home/st4")!.Faction = "Hollow Republics"; Do(w, "dock st4"); Is(p.Has("stim", 3) && p.Civic.Fines.Count == 0, "no customs in the Republics");
            w.Site("home/st4")!.Faction = "Vanguard Protectorate"; p.Give("spirits", 1); Do(w, "dock st4"); Is(!p.Has("spirits") && p.Civic.Fines.Count == 1 && p.Civic.Fines[0].Why.Contains("dry law") && p.Civic.Fines[0].Amount >= Civ.ContrabandLeast * 1.5, "the dry law: " + string.Join("; ", p.Civic.Fines.Select(f => $"{f.Amount} {f.Why}")));
        });
        T("law: a fine left a day is a warrant; the station refuses clearance and says why; paid at a credit office it clears", () =>
        {
            var (w, p, s) = Docked("st1"); var st = w.Site("home/st0")!; p.Civic.Fines.Add(new Fine { Faction = st.Faction, Why = "a test", Where = st.Name, Amount = 700, At = w.Now });
            Is(!w.Wanted(p, st.Faction) && w.Barred(p, st) == null, "not yet"); p.Civic.Fines[0].At = w.Now - Civ.Grace - 1; Is(w.Wanted(p, st.Faction), "wanted"); var why = w.Barred(p, st); Is(why != null && why.Contains("warrant") && why.Contains("700") && why.Contains("a test"), why ?? "not barred");
            Run(w, 1.2); Is(w.Events.Any(e => e.Kind == "radio" && e.Text.Contains("Warrant issued")), "the warrant is announced"); var c = new Contract { Id = "home/t5", Kind = "supply", Good = "ration", Qty = 1, From = "home/st0", To = "home/st0", Faction = st.Faction, Title = "x", Expires = w.Now + 9e4 }; Is(w.Closed(p, c)!.Contains("wanted"), "no work for the wanted");
            Do(w, "goto st0"); w.Events.Clear(); s.Target = st.Id; w.RequestDock(s); Is(!s.Cleared && s.Queued != st.Id && w.Events.Any(e => e.Text.Contains("clearance refused")), "refused at the dock");
            Do(w, "dock st1"); int cr = p.Credits; Trade(w, "fine", st.Faction); Is(p.Civic.Fines.Count == 0 && p.Credits == cr - 700 && !w.Wanted(p, st.Faction) && w.Barred(p, st) == null, "paid and cleared");
            p.Civic.Rep[st.Faction] = Civ.HostileAt - 1; p.Civic.Last[st.Faction] = "-20 for shooting somebody"; Is(w.Barred(p, st) is { } h && h.Contains("hostile") && h.Contains("shooting somebody"), "hostile is refused with the cause");
            p.Civic.Rep[st.Faction] = Civ.HonouredAt; Is(w.FuelAt(p, st.Id) < World.FuelPrice, "honoured pay less for fuel");
        });
        T("law: a gun fired on a station's concourse is one fine a burst; shooting nobody aboard your own ship is not a crime", () =>
        {
            var (w, p, s) = Docked(); p.Bag.Clear(); p.Give("pistol"); p.Give("rounds", 20); w.Ready(p, "pistol"); p.Mag = 8; p.Walking = true; p.Frame = s.Id; var room = s.Def.Rooms[s.Def.Bridge].Box; p.Pos = new(room.Center.X, room.Min.Y + 0.02, room.Center.Z); p.Rot = Quat.Identity; p.Pitch = 0; Run(w, 0.2);
            void Press() { w.Submit(p.Id, new CInput(new() { Fire = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.35); }
            Press(); Is(p.Mag == 7 && p.Civic.Fines.Count == 0, $"aboard her own ship ({p.Frame}): " + string.Join("; ", p.Civic.Fines.Select(f => f.Why)));
            p.Frame = "home/st0"; p.Pos = w.DefOf(w.Site("home/st0")!).Clinic; Run(w, 0.2); Press(); Press(); Is(p.Civic.Fines.Count == 1 && p.Civic.Fines[0].Why.Contains("firing a weapon") && p.Civic.Fines[0].Amount == Civ.ShotFine, $"{p.Civic.Fines.Count} fines");
        });
        T("faction boards: each station keeps its faction's own jobs beside six ordinary ones, of its faction's kinds, and the ordinary board is the same with or without them", () =>
        {
            var w = World.Create(7, "T", false, true); var b = World.Create(7, "T", false, true); b.Econ.Posts = (_, _, _) => { }; Run(w, 3); Run(b, 3); for (int i = 0; i < 240; i++) { w.Econ.Tick(w.Sys, w.Econ.NextTick); b.Econ.Tick(b.Sys, b.Econ.NextTick); w.Econ.NextTick += 60; b.Econ.NextTick += 60; }
            var kinds = new Dictionary<string, string[]> { ["patrol"] = new[] { "patrol" }, ["clear"] = new[] { "clear" }, ["seized"] = new[] { "haul" }, ["consign"] = new[] { "haul" }, ["insure"] = new[] { "salvage" }, ["requisition"] = new[] { "supply" }, ["relief"] = new[] { "haul" }, ["camp"] = new[] { "supply" }, ["ground"] = new[] { "salvage", "survey" } };
            int fj = 0; foreach (var st in w.Econ.Stations)
            {
                var f = Civ.Of(w.FactionAt(st.Id)); var own = st.Board.Where(c => c.Faction != "" && !c.Abroad).ToList(); fj += own.Count; Is(st.Board.Count(c => c.Faction == "" && !c.Abroad) == 6, $"{st.Id}: {st.Board.Count(c => c.Faction == "" && !c.Abroad)} ordinary");
                Is(own.Count <= World.FactionSlots && own.All(c => c.Faction == f.Name && f.Jobs.Any(k => kinds[k].Contains(c.Kind))), $"{st.Id} ({f.Name}): {string.Join("; ", own.Select(c => c.Kind + " " + c.Title))}");
                Is(st.Board.Where(c => c.Faction == "" && !c.Abroad).Select(c => c.Title).SequenceEqual(b.Econ.St(st.Id).Board.Where(c => !c.Abroad).Select(c => c.Title)), $"{st.Id}: the ordinary board changed");
            }
            Is(fj >= w.Econ.Stations.Count, $"only {fj} faction jobs on {w.Econ.Stations.Count} boards"); Console.WriteLine("        " + string.Join("\n        ", w.Econ.Stations.SelectMany(s => s.Board.Where(c => c.Faction != "")).Take(8).Select(c => $"{c.Pay,6} {c.Title}")));
        });
        T("faction jobs: a patrol logs each place its ship flies past, steers on, and pays on report; a trusted-only bounty is refused to the neutral and done once the squatters are dead", () =>
        {
            var (w, p, s) = Docked(); var f = w.FactionAt("home/st0"); var c = new Contract { Id = "home/t6", Kind = "patrol", Stops = new() { "home/st1", "home/fd0" }, Site = "home/st1", Qty = 2, From = "home/st0", To = "home/st0", Client = f, Faction = f, Pay = 1500, Title = "Patrol test", Expires = w.Now + 90000 }; w.Econ.St("home/st0").Board.Add(c);
            Trade(w, "accept", c.Id); Is(p.Jobs.Contains(c) && s.Target == "home/st1", "accepted, course " + s.Target); Is(w.Objective(p).Contains("log the transponders"), w.Objective(p));
            Do(w, "goto st1"); Run(w, 1.2); Is(c.Qty == 1 && c.Site == "home/fd0" && s.Target == "home/fd0", $"first logged: {c.Qty} {c.Site} course {s.Target}"); Do(w, "goto fd0"); Run(w, 1.2); Is(c.Qty == 0 && w.Done(p, c) && s.Target == "home/st0", "second logged");
            Do(w, "dock st0"); int cr = p.Credits; double rep = w.Rep(p, f); Trade(w, "deliver", c.Id); Is(p.Credits == cr + 1500 && w.Rep(p, f) == rep + Civ.FactionJobRep, $"paid {p.Credits - cr}, standing {w.Rep(p, f)}");
            var den = w.Raiders.First(r => !r.B.Dead).Site; var b = new Contract { Id = "home/t7", Kind = "clear", Site = den, Qty = 3, From = "home/st0", To = "home/st0", Client = f, Faction = f, Needs = (int)Standing.Trusted, Pay = 4000, Title = "Bounty test", Expires = w.Now + 90000 }; w.Econ.St("home/st0").Board.Add(b);
            Trade(w, "accept", b.Id); Is(!p.Jobs.Contains(b), "refused while neutral"); p.Civic.Rep[f] = Civ.TrustedAt; Trade(w, "accept", b.Id); Is(p.Jobs.Contains(b), "taken once trusted"); Run(w, 1.2); Is(b.Qty == w.Raiders.Count(r => r.Site == den && !r.B.Dead) && b.Qty > 0 && !w.Done(p, b), "counts the living: " + b.Qty);
            foreach (var r in w.Raiders.Where(r => r.Site == den)) r.B.Dead = true; Run(w, 1.2); Is(b.Qty == 0 && w.Done(p, b), "cleared"); cr = p.Credits; Trade(w, "deliver", b.Id); Is(p.Credits == cr + 4000, "bounty paid");
        });
        T("law: striking a station hard is fined to the ship's owner; a soft touch is not", () =>
        {
            var (w, p, s) = Docked(); Do(w, "goto st0"); var st = w.Site("home/st0")!; var def = w.DefOf(st); var top = (def.Exterior.Count > 0 ? def.Exterior : def.Solids).MaxBy(b => b.Box.Max.Y)!.Box;
            void Drop(double v) { s.Pos = w.SiteNow[st.Id].pos + new D3(top.Center.X, top.Max.Y + 30, top.Center.Z); s.Vel = w.SiteNow[st.Id].vel + new D3(0, -v, 0); s.AngVel = D3.Zero; s.Assist = false; s.Autopilot = 0; s.Throttle = 0; s.Safe = false; s.Hull = 100; }
            Drop(3); for (int i = 0; i < 60 * 20; i++) w.Tick(); Is(p.Civic.Fines.Count == 0, "a soft touch is fined");
            Drop(14); for (int i = 0; i < 60 * 6 && p.Civic.Fines.Count == 0; i++) w.Tick();
            Is(p.Civic.Fines.Count == 1 && p.Civic.Fines[0].Why.Contains("striking"), "rammed: " + string.Join("; ", p.Civic.Fines.Select(f => f.Why)) + $" hull {s.Hull:0}");
        });
    }
}
