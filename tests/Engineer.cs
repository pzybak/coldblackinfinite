using ColdBlack.Sim;

/// <summary>Crew stations, step 4 of docs/coop.md: making things on the way (the module machines through supercruise and jumps, wear, jams, the computer) and the engineer's console (drive tuning, power, wear in hand). <c>sim/Engineer.cs</c>.</summary>
static class EngineerTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    static void Clear(World w, Ship s) { var sun = w.Sys.Bodies[0]; s.Pos = new D3(1.6, 0.05, 0.3).Norm() * 1.7 * StarSystem.AU + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (1.7 * StarSystem.AU)); s.Super = Sc.Off; for (int k = 0; k < 40 && w.InWell(s) != null; k++) { s.Pos = (s.Pos - w.BodyNow[0]) * 1.2 + w.BodyNow[0]; } w.Moved(s); }
    /// <summary>A game with the ship mended and full, out in clear space, her pilot standing in the engine room.</summary>
    static (World w, Player p, Ship s) Out(string model = "kestrel")
    {
        var w = World.Create(7, "T", false, true); var p = w.Players[0]; var s = w.Ships[0]; if (model != "kestrel") { var n = Ship.New(s.Id, HullDef.Of(model).Name, model); n.Owner = s.Owner; n.Pos = s.Pos; n.Rot = s.Rot; n.Vel = s.Vel; n.RefVel = s.RefVel; w.Ships[w.Ships.IndexOf(s)] = n; p.Flies = n.Id; s = n; }
        if (model == "kestrel") { s.Battery = 2400; s.Air = 380; s.Water = 85; }   /* tanks part full, so the oxygen generator is working, as these power budgets were measured */ Fix(s); s.Dock = DockState.Free; s.DockedAt = ""; p.Credits = 20000; p.Frame = s.Id; p.Seated = false; p.Walking = true; p.Up = D3.Up; Stand(p, s, "eng"); Clear(w, s); Run(w, 0.5); w.Events.Clear(); return (w, p, s);
    }
    /// <summary>Stands the player in front of a fixture, looking at it.</summary>
    static void Stand(Player p, Ship s, string fix)
    {
        var f = s.Def.Fix(fix); var c = f.Box.Center; var at = f.Box.Closest(c + f.Face * 9) + f.Face * 0.55; at = new D3(at.X, 0.05, at.Z); p.Pos = at; p.Vel = D3.Zero; p.Crouched = false;
        var eye = at + new D3(0, 1.6, 0); var d = (c - eye).Norm(); p.Rot = Quat.Look(new D3(d.X, 0, d.Z).Norm(), D3.Up); p.Pitch = Math.Asin(Math.Clamp(d.Y, -1, 1));
    }
    static void Hold(World w, Player p, double t) { bool tool = w.Look(p) is { Tool: true }; w.Submit(p.Id, new CInput(new() { Use = !tool, Fire = tool })); Run(w, t); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }
    static string Near(World w) => w.Stars.Near(w.Stars.Home, 7).Select(x => x.s).First(s => s.Id != Galaxy.Neighbour && JumpDrive.Route(w.Stars, StarSystem.Home, s.Id, JumpDrive.Mass(w.Ships[0])) is { Count: 1 }).Id;
    /// <summary>Charges the drive for a star and counts the seconds until she is between the stars; then waits out the transit.</summary>
    static double Jump(World w, Ship s, string to)
    {
        s.Fuel = s.FuelMax; s.JumpDest = to; Run(w, 0.1); w.ToggleJump(s); if (s.Jumping != 1) throw new Exception("would not charge: " + w.CantJump(s)); int n = 0; while (s.Jumping == 1 && n < 60 * 40) { w.Tick(); n++; }
        Run(w, JumpDrive.Transit + 0.5); return n / 60.0;
    }
    static void Machine(World w, Player p, int slot, string recipe, int n) => w.Submit(p.Id, new CItem("machine", $"{slot}:{recipe}", n));

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("engineer: machines run through supercruise and three jumps on the ship's power; the steel is worth more than the ore; the load manager keeps the budget, and an engineer's priorities keep a Kestrel's refinery running", () =>
        {
            (int steel, int parts, double low, double shed, bool black, int oreCost, int steelBid) Trip(string model, bool fab, Action<Ship>? plan = null)
            {
                var (w, p, s) = Out(model); s.Slots[1] = new() { Module = "refinery" }; if (fab) s.Slots[0] = new() { Module = "fabricator" }; s.Cargo.Clear(); s.Cargo["ferrite"] = 60; s.Cargo["wire"] = 12; s.Cargo["steel"] = 12; plan?.Invoke(s);
                var econ = w.Econ; int oreCost = econ.Stations.Where(x => x.Stock.GetValueOrDefault("ferrite") > 8).Min(x => x.Ask("ferrite")), steelBid = econ.Stations.Max(x => x.Bid("steel"));
                p.Learned.Add("parts"); Stand(p, s, "slot1"); Machine(w, p, 1, "steel", 30); if (fab) { Stand(p, s, "slot0"); Machine(w, p, 0, "parts", 12); } Run(w, 0.2); Is(s.Slots[1].Recipe == "steel" && (!fab || s.Slots[0].Recipe == "parts"), $"jobs did not start: {s.Slots[0].Recipe}/{s.Slots[1].Recipe}");
                var to = Near(w); bool black = false; double low = 1; int shed = 0; string here = s.SysId;
                void Watch(double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); black |= !s.BusUp || s.Breakers.Any(b => !b.Closed); low = Math.Min(low, s.Battery / s.BatteryMax); if (s.Devs.Any(d => d.Shed)) shed++; } }
                for (int leg = 0; leg < 3; leg++)
                {
                    var dest = leg % 2 == 0 ? to : here; s.Fuel = s.FuelMax; s.JumpDest = dest; Watch(0.1); w.ToggleJump(s); Is(s.Jumping == 1, "would not charge: " + w.CantJump(s)); Watch(JumpDrive.Charge + JumpDrive.Transit + 0.5); Is(s.SysId == dest, $"leg {leg} did not arrive");
                    w.ToggleSuper(s); Watch(130); Is(s.Super == Sc.On, $"leg {leg}: not in supercruise"); w.ToggleSuper(s); Watch(2);
                }
                Watch(20); int made = 60 / 2 - s.Cargo.GetValueOrDefault("ferrite") / 2 - (s.Slots[1].Recipe != "" ? 1 : 0), parts = s.Cargo.GetValueOrDefault("parts");
                Console.WriteLine($"        {h(model)}{(fab ? " with a fabricator" : "")}{(plan != null ? ", the engineer's priorities" : "")}: {made} steel refined of 30, {parts} parts, battery low {low * 100:0}%, something shed {shed / 60.0:0} s of {s.Log.Count} log lines");
                Is(!black, "the power failed: " + string.Join(" | ", s.Log.TakeLast(4))); Is(low > 0.05, $"the battery ran down to {low * 100:0}%"); return (made, parts, low, shed / 60.0, black, oreCost, steelBid);
            }
            static string h(string m) => HullDef.Of(m).Name;
            var plain = Trip("kestrel", false); var both = Trip("kestrel", true);
            var eng = Trip("kestrel", true, s => { s.Prio[Array.FindIndex(s.Def.Devices, d => d.Id == "grav")] = 2; s.Prio[Array.FindIndex(s.Def.Devices, d => d.Id == "heater")] = 2; s.Prio[Array.FindIndex(s.Def.Devices, d => d.Id == "slot1")] = 1; });
            var pel = Trip("pelican", true);
            Console.WriteLine($"        ferrite asked {plain.oreCost} at best, steel bid {plain.steelBid} at best: two ore at {2 * plain.oreCost} cr make a plate worth {plain.steelBid} cr (first guesses for the balance pass)");
            Is(plain.steelBid > 2 * plain.oreCost + 10, $"refining does not pay at these prices: 2 x {plain.oreCost} against {plain.steelBid}"); Is(plain.steel * plain.steelBid + (60 - 2 * plain.steel) * plain.oreCost > 60 * plain.oreCost + 200, "the refined goods are worth no more than the ore");
            Is(both.shed > 0, $"two machines and the drive on a Kestrel's reactor, and nothing shed"); Is(both.parts > 0 && both.steel > 0, "two machines on a Kestrel: one starved");
            Is(plain.steel >= 29, $"a Kestrel's refinery alone did not finish: {plain.steel}"); Is(eng.steel > both.steel + 5, $"the engineer's priorities did not keep the refinery running beside the fabricator: {eng.steel} against {both.steel}"); Is(pel.steel >= 29 && pel.parts == 24 && pel.shed == 0, $"a Pelican's reactor should carry both machines: {pel.steel} steel, {pel.parts} parts, shed {pel.shed:0} s");
        });
        T("engineer: with every load kept, both machines and the drive in supercruise run a Kestrel's battery flat and the bus fails (what the load manager prevents)", () =>
        {
            var (w, p, s) = Out(); s.Slots[0] = new() { Module = "fabricator" }; s.Slots[1] = new() { Module = "refinery" }; s.Cargo["ferrite"] = 60; s.Cargo["wire"] = 12; s.Cargo["steel"] = 12; for (int i = 0; i < s.Prio.Length; i++) s.Prio[i] = 0;
            p.Learned.Add("parts"); Stand(p, s, "slot1"); Machine(w, p, 1, "steel", 30); Stand(p, s, "slot0"); Machine(w, p, 0, "parts", 12); w.ToggleSuper(s); Run(w, 10); s.Battery = 300; bool fell = false; for (int i = 0; i < 60 * 120 && !fell; i++) { w.Tick(); fell = s.Breakers.All(b => !b.Closed); }
            Is(fell, $"the bus held: {s.Breakers.Sum(b => b.Load):0.0} kW against {s.ReactorMax:0} kW, battery {s.Battery:0}"); Is(s.Log.Any(l => l.Contains("undervoltage")), "no undervoltage in the log");
        });
        T("engineer: nothing runs without power; a jam comes from wear at a count; a hand clears it at once, the module's own purge and the ship's computer more slowly", () =>
        {
            var (w, p, s) = Out(); s.Slots[1] = new() { Module = "refinery", Auto = false }; s.Cargo["ferrite"] = 40; Stand(p, s, "slot1"); Machine(w, p, 1, "steel", 20); Run(w, 0.2);
            s.D("slot1").On = false; Run(w, 0.2); double pr0 = s.Slots[1].Progress; Run(w, 30); Is(s.Cargo.GetValueOrDefault("steel") == 0 && s.Slots[1].Progress == pr0, $"made something unpowered: {s.Cargo.GetValueOrDefault("steel")}"); s.D("slot1").On = true;
            Run(w, 24.5 - pr0); Is(s.Cargo.GetValueOrDefault("steel") == 2 && !s.Slots[1].Jam, $"a new module jammed or stalled: {s.Cargo.GetValueOrDefault("steel")} steel");
            s.Slots[1].Wear = 50; int every = EngRoom.JamEvery(50); s.Slots[1].Run = every - 1; Run(w, 12.2); Is(s.Slots[1].Jam, $"no jam at {every} pieces worn 50%"); Is(s.Log.Any(l => l.Contains("jammed: worn")), "the jam's cause is not logged");
            int made = s.Cargo["steel"]; Run(w, 30); Is(s.Cargo["steel"] == made && s.Slots[1].Jam, "a jammed module went on making");
            Is(w.Look(p)?.Use == "clear the jam", "at the module: " + w.Look(p)); Hold(w, p, EngRoom.ClearTime + 0.3); Is(!s.Slots[1].Jam && s.Slots[1].Run == 0, "the hand did not clear it"); Is(Math.Abs(s.Slots[1].Wear - 50) < 0.5, "clearing by hand wore it");
            s.Slots[1].Run = EngRoom.JamEvery(s.Slots[1].Wear) - 1; Run(w, 12.2); Is(s.Slots[1].Jam, "did not jam again");
            p.AtTerminal = true; p.TermAt = s.Id; w.Submit(p.Id, new CFlash(0, "void tick(){ if (in(256 + 33) == 3) out(256 + 41, 1); } void main(){ background(&tick); }", "lc")); foreach (var ch in "run\n") w.Submit(p.Id, new CKey(ch)); Run(w, 1); p.AtTerminal = false; Is(s.Slots[1].Purge > 0, "the computer's program did not start a purge: " + string.Join("|", w.Events.Where(e => e.Kind == "build").Select(e => e.Text)));
            double wear = s.Slots[1].Wear; Run(w, EngRoom.PurgeTime + 1); Is(!s.Slots[1].Jam, "the purge did not clear it"); Is(wear > 50.3, "a purge costs no wear");
            p.AtTerminal = true; w.Submit(p.Id, new CFlash(0, "", "stock")); Run(w, 0.2); p.AtTerminal = false; s.Slots[1].Auto = true; s.Slots[1].Run = EngRoom.JamEvery(s.Slots[1].Wear) - 1; Run(w, 12.5); Is(s.Slots[1].Purge > 0, "the module's own controller did not purge"); Run(w, EngRoom.PurgeTime + 1); Is(!s.Slots[1].Jam, "still jammed after its purge");
        });
        T("engineer: tuned jumps charge and burn as set, the route planner agrees, and the long-reach setting reaches farther", () =>
        {
            var (w, p, s) = Out(); var to = Near(w); string home = s.SysId; s.Fuel = s.FuelMax; s.JumpDest = to; Run(w, 0.1);
            double mass = JumpDrive.Mass(s), plainFuel = w.RouteOf(s)![0].Fuel, plainReach = JumpDrive.Range(s);
            for (int t = 0; t < 4; t++)
            {
                s.Tune = t; s.Fuel = s.FuelMax; s.JumpDest = s.SysId == home ? to : home; Run(w, 0.1); var leg = w.RouteOf(s)![0]; double fuel = s.Fuel; var plan = JumpDrive.Route(w.Stars, s.SysId, s.JumpDest, JumpDrive.Mass(s), s.JumpFewest, s.Drive, s.FuelMax, s.Fuel, s.JumpBurn)![0];
                Is(Math.Abs(plan.Fuel - leg.Fuel) < 1e-9 && plan.To.Id == leg.To.Id, $"{EngRoom.Tunes[t]}: the chart's plan {plan.Fuel:0.00} is not the drive's {leg.Fuel:0.00}");
                double secs = Jump(w, s, s.JumpDest), want = JumpDrive.Charge / EngRoom.ChargeK(t);
                Is(Math.Abs(secs - want) < 0.05, $"{EngRoom.Tunes[t]}: charged in {secs:0.00} s, wanted {want:0.00}"); Is(Math.Abs(fuel - s.Fuel - leg.Fuel) < 0.05, $"{EngRoom.Tunes[t]}: burned {fuel - s.Fuel:0.00}, planned {leg.Fuel:0.00}");
                Is(Math.Abs(leg.Fuel / (JumpDrive.Fuel(JumpDrive.Mass(s) + 0, leg.Ly) * (mass / mass)) - EngRoom.BurnK(t)) < 0.02, $"{EngRoom.Tunes[t]}: fuel per jump off by {leg.Fuel / JumpDrive.Fuel(JumpDrive.Mass(s), leg.Ly):0.000}");
            }
            s.Tune = 2; s.Fuel = s.FuelMax; s.JumpDest = to == s.SysId ? home : to; Run(w, 0.1); Is(Math.Abs(w.RouteOf(s)![0].Fuel / JumpDrive.Fuel(JumpDrive.Mass(s), w.RouteOf(s)![0].Ly) - 0.9) < 1e-9, "lean burn is not a tenth less fuel");
            s.Tune = 3; Is(Math.Abs(JumpDrive.Range(s) / JumpDrive.Range(JumpDrive.Mass(s), s.H.Drive) - 1.05) < 1e-9, "long reach is not 5% farther");
            var g = w.Stars; var here = g.Get(s.SysId)!; double r0 = JumpDrive.Range(JumpDrive.Mass(s), s.H.Drive), r1 = JumpDrive.Range(s); var edge = g.Near(here, r1).Select(x => x.s).FirstOrDefault(x => here.To(x) > r0 + 0.01 && here.To(x) < Math.Floor(r1 * 100) / 100);
            if (edge != null) { Is(JumpDrive.Route(g, here.Id, edge.Id, JumpDrive.Mass(s), true, s.Drive) is { Count: 1 }, $"long reach does not jump straight to {edge.Name} at {here.To(edge):0.00} ly"); Is(JumpDrive.Route(g, here.Id, edge.Id, JumpDrive.Mass(s), true, s.H.Drive) is not { Count: 1 }, "standard reaches it in one jump too"); }
            else Console.WriteLine("        (no star between the standard and the long reach here)");
            Console.WriteLine($"        standard reach {plainReach:0.00} ly, long {r1:0.00} ly; standard jump {plainFuel:0.0} fuel");
        });
        T("engineer: drive wear accrues from tuned jumps only; past 60% a jump faults the drive with its cause; it runs standard and slower until mended", () =>
        {
            var (w, p, s) = Out(); var to = Near(w); string home = s.SysId; string Next() => s.SysId == home ? to : home;
            for (int i = 0; i < 3; i++) Jump(w, s, Next()); Is(s.DriveWear == 0, $"standard jumps wore the drive: {s.DriveWear}");
            s.Tune = 1; int n = 0; while (!s.DriveFault && n < 30) { Jump(w, s, Next()); n++; }
            Is(s.DriveFault && n == (int)Math.Ceiling(EngRoom.FaultWear / EngRoom.WearPerJump(1)), $"faulted after {n} quick jumps, wear {s.DriveWear}");
            var f = s.Faults.First(x => x.Target == Ship.DriveName); Is(f.Cause.StartsWith("wear:") && f.Cause.Contains("tuned"), "cause: " + f.Cause); Is(s.D("drive").Powered, "a worn drive should still run");
            Is(s.TuneNow == 0 && Math.Abs(s.ChargeSecs - JumpDrive.Charge / EngRoom.FaultCharge) < 1e-9, $"a faulted drive runs {EngRoom.Tunes[s.TuneNow]} in {s.ChargeSecs:0.0} s"); double w0 = s.DriveWear; double secs = Jump(w, s, Next());
            Is(Math.Abs(secs - JumpDrive.Charge / EngRoom.FaultCharge) < 0.05 && s.DriveWear == w0, $"faulted jump: {secs:0.00} s, wear {w0} -> {s.DriveWear}");
            p.Bag["parts"] = 2; Stand(p, s, "drive"); var fault = s.Faults.First(x => x.Target == Ship.DriveName); s.Repair(fault); Is(!s.DriveFault && s.DriveWear == EngRoom.MendedWear && s.TuneNow == 1, $"mended: wear {s.DriveWear}, tune {s.TuneNow}");
        });
        T("engineer: maintenance with spare parts in flight lowers the drive's and the machines' wear; the yard takes off the rest at a price", () =>
        {
            var (w, p, s) = Out(); s.DriveWear = 50; s.Slots[1] = new() { Module = "refinery", Wear = 30 }; p.Bag["parts"] = 3; Stand(p, s, "drive"); Is(w.Ready(p, "parts"), "no parts to hand");
            Is(w.Look(p) is { Use: "service", Tool: true }, "at the drive: " + w.Look(p)); Hold(w, p, 4.3); Is(s.DriveWear == 25 && p.Bag.GetValueOrDefault("parts") == 2, $"drive wear {s.DriveWear}, parts {p.Bag.GetValueOrDefault("parts")}");
            Stand(p, s, "slot1"); Is(w.Look(p) is { Use: "service" }, "at the module: " + w.Look(p)); Hold(w, p, 4.3); Is(s.Slots[1].Wear == 5 && p.Bag.GetValueOrDefault("parts") == 1, $"module wear {s.Slots[1].Wear}");
            int cost = w.RepairCost(s); Is(cost > 0 && s.Faults.Count == 0 && s.Hull >= 100, $"wear alone costs nothing at the yard: {cost}"); s.Overhaul(); Is(s.DriveWear == 0 && s.Slots[1].Wear == 0 && w.RepairCost(s) == 0, "the overhaul left wear");
        });
        T("engineer: spare power routed to a charge speeds it, more with the machines shed for it; without it the charge is as it always was", () =>
        {
            double Charge(bool boost, int prio)
            {
                var (w, p, s) = Out(); s.Slots[0] = new() { Module = "fabricator" }; s.Slots[1] = new() { Module = "refinery" }; s.Cargo["ferrite"] = 60; s.Cargo["wire"] = 12; s.Cargo["steel"] = 12; s.Boost = boost; s.Prio[Array.FindIndex(s.Def.Devices, d => d.Id == "slot0")] = prio; s.Prio[Array.FindIndex(s.Def.Devices, d => d.Id == "slot1")] = prio;
                p.Learned.Add("parts"); Stand(p, s, "slot1"); Machine(w, p, 1, "steel", 30); Stand(p, s, "slot0"); Machine(w, p, 0, "parts", 12); Run(w, 1); bool ran = false; s.Fuel = s.FuelMax; s.JumpDest = Near(w); Run(w, 0.1); w.ToggleJump(s); int n = 0; while (s.Jumping == 1 && n < 60 * 40) { w.Tick(); n++; ran |= s.D("slot1").Powered && s.Slots[1].Recipe != ""; }
                Console.WriteLine($"        boost {boost}, machines {EngRoom.PrioName[prio]}: {n / 60.0:0.00} s{(ran ? ", the refinery ran" : ", the refinery shed")}"); return n / 60.0;
            }
            double plain = Charge(false, 2), kept = Charge(true, 0), shed = Charge(true, 2);
            Is(Math.Abs(plain - JumpDrive.Charge) < 0.05, $"without boost: {plain:0.00} s"); Is(kept <= plain && shed < kept - 0.3, $"shedding the machines did not speed the charge: kept {kept:0.00}, shed {shed:0.00}"); Is(shed >= JumpDrive.Charge / (1 + EngRoom.BoostMax) - 0.05, $"faster than the boost allows: {shed:0.00}");
        });
        T("engineer: the console works only in the engine room, for those the owner lets aboard; settings and wear survive a save", () =>
        {
            var (w, p, s) = Out(); s.Slots[1] = new() { Module = "refinery" }; Stand(p, s, "eng"); Is(w.Look(p)?.Key == "eng" && w.Look(p)?.Use == "use", "at the console: " + w.Look(p));
            w.Submit(p.Id, new CItem("tune", "", 3)); w.Submit(p.Id, new CItem("boost", "", 1)); w.Submit(p.Id, new CItem("prio", "heater", 2)); w.Submit(p.Id, new CItem("prio", "drive", 2)); Run(w, 0.1);
            int heater = Array.FindIndex(s.Def.Devices, d => d.Id == "heater"); Is(s.Tune == 3 && s.Boost && s.Prio[heater] == 2 && s.Prio[Array.FindIndex(s.Def.Devices, d => d.Id == "drive")] == 0, $"tune {s.Tune} boost {s.Boost} heater {s.Prio[heater]}");
            Stand(p, s, "seat"); w.Submit(p.Id, new CItem("tune", "", 1)); Run(w, 0.1); Is(s.Tune == 3, "tuned from the cockpit");
            var x = w.Join("Mallory"); w.Connect(x, true); x.Frame = s.Id; x.Walking = true; x.Up = D3.Up; Stand(x, s, "eng"); w.Submit(x.Id, new CItem("tune", "", 0)); w.Submit(x.Id, new CItem("auto", "", 1)); Run(w, 0.1); Is(s.Tune == 3 && s.Slots[1].Auto, "a stranger aboard changed the engine room");
            w.Submit(p.Id, new CCrew(x.Id, true)); Run(w, 0.1); w.Submit(x.Id, new CItem("tune", "", 2)); Run(w, 0.1); Is(s.Tune == 2, "crew could not tune the drive");
            s.DriveWear = 33; s.Slots[1].Wear = 12; s.Slots[1].Jam = true; var back = World.Load(w.Save()); var b = back.Ships[0];
            Is(b.Tune == 2 && b.Boost && b.Prio[heater] == 2 && b.DriveWear == 33 && b.Slots[1].Wear == 12 && b.Slots[1].Jam, "the save lost the engine room's state");
        });
        T("engineer: every hull's console stands clear in her engine room and is reached from its floor", () =>
        {
            foreach (var h in HullDef.All)
            {
                var (w, p, s) = Out(h.Id); Is(s.Model == h.Id, $"no {h.Id}"); var f = s.Def.Fixtures.First(x => x.Kind == Fx.Engineer); Is(f.Room == s.Def.Engine, $"{h.Name}: the console is not in the engine room"); Stand(p, s, "eng"); Run(w, 0.3);
                Is(w.Look(p)?.Key == "eng", $"{h.Name}: cannot reach the console: {w.Look(p)}"); Is(s.Def.RoomAt(p.Pos) == s.Def.Engine, $"{h.Name}: stood outside the engine room");
            }
        });
    }
}
