using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>Ground work in another star's system: rovers, extractors, bases and rover hire on the neighbour's worlds, a base left asleep giving no more than one kept awake, saves, and the network.</summary>
static class GroundSysTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } }
    /// <summary>A debug world whose player's ship is set down on the neighbour's first landable moon, the player in the seat.</summary>
    static World Down(out Ship s, out Player p, out Body b)
    {
        var w = World.Create(7, "Tester", false, true); p = w.Players[0]; s = w.Mine(p)!; Fix(s); s.SysId = "s1"; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); Run(w, 0.1);
        w.Submit(p.Id, new CCheat("test landed")); w.Tick(); w.Events.Clear(); w.Enter("s1"); b = w.FirstLanding()!; return w;
    }
    /// <summary>An outcrop with a seam near where she stands, in the neighbour's system.</summary>
    static (Place pl, Fixture f) Outcrop(World w, Ship s, Body b) { var g = w.Spot(s.LandedAt)!; var pl = w.PlacesNear(b.Id, g.Origin.Norm(), 40000).First(x => x.Kind == "outcrop" && w.FrameDef(x.Id).Fixtures.Any(f => f.Kind == Fx.Ore)); return (pl, w.FrameDef(pl.Id).Fixtures.First(f => f.Kind == Fx.Ore)); }
    static Module Put(World w, Player p, string frame, string kind, D3 at) { var m = new Module { Id = w.NextModule++, Kind = kind, Owner = p.Id, OwnerName = p.Name, Frame = frame, Pos = at.With(1, w.Floor(frame, at)), At = w.Now }; w.Modules.Add(m); return m; }
    static void Aim(Player p, D3 at) { var v = at - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); }
    static string Said(World w) => string.Join(" / ", w.Events.Where(e => e.Kind == "msg").Select(e => e.Text));

    /// <summary>A base of every kind of module that makes or stores something, round an outcrop with an extractor on its seam; the owner's credits ready for the freight hand.</summary>
    static (Module core, Rig rig) Works(World w, Player p, Place pl, Fixture f)
    {
        var c = f.Box.Center + new D3(8, 0, 8); Module M(string k, double x, double z) => Put(w, p, pl.Id, k, c + new D3(x, 0, z));
        var core = M("core", 0, 0); core.At = w.Now; M("battery", 4, 0).Charge = 30; M("solar", 8, 0); M("solar", 8, 5); M("charger", -4, 0); M("reactor", 0, 5).Fuel = World.RodLife * 0.5;   /* above the reorder level: no rod is bought, so credits compare */ M("silo", -4, 5); M("refinery", -8, 5); var pad = M("pad", 0, -10); pad.Part = World.FreightHours - 2;
        M("icedrill", 4, 5); M("melter", 4, 10); M("tanks", 0, 10); M("electrolyser", -4, 10); M("greenhouse", -9, 10).Crop = 0; M("drone", 8, 10);
        var rig = new Rig { Id = 900, Owner = p.Id, OwnerName = p.Name, Site = pl.Id, Seam = f.Id, Kind = f.Idx, At = w.Now, Power = World.CellLife }; w.Rigs.Add(rig); p.Credits = 20000; return (core, rig);
    }
    /// <summary>Everything a base and its extractor have made or kept, in one line of numbers.</summary>
    static double[] Tally(World w, Module core, Player p)
    {
        var b = w.BaseOf(core); var r = w.Rigs.First(x => x.Id == 900); w.Enter(World.GroundSys(r.Site)); var n = w.Read(r);
        return new[] { w.Stored(b).kwh, b.Where(m => m.Kind == "charger").Sum(m => m.Cells + m.Part), b.Sum(m => m.Bin.Values.Sum() + m.Ore.Values.Sum()), n.Ore + w.Mined.Values.Sum(), p.Credits, b.Sum(m => m.Crop + m.Air + m.Ice + m.Water), b.Sum(m => m.Fuel), -b.Sum(m => m.Wear) };
    }
    static readonly string[] TallyNames = { "stored kWh", "cells charged", "goods and ore", "ore dug", "credits", "crops, air, ice, water", "rod left", "less wear" };

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("ground in every system: on the neighbour's moon a rover comes out of the hold and charges beside her, kits set down make a base that runs, and an extractor anchored on a seam is fed by it", () =>
        {
            var w = Down(out var s, out var p, out var b); Is(s.Landed && World.GroundSys(s.LandedAt) == "s1" && w.SysOf(p) == "s1", $"not down in the neighbour: landed {s.Landed} at {s.LandedAt}, player in {w.SysOf(p)}");
            s.Cargo["rover"] = 1; p.Seated = false; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); w.Submit(p.Id, new CItem("take", "rover")); w.Tick();
            Is(w.Rovers.Count == 1 && World.GroundSys(w.Rovers[0].Frame) == "s1", $"no rover out: {Said(w)}"); var v = w.Rovers[0]; w.Events.Clear(); v.Battery = 40; Run(w, 60); double charged = v.Battery; Is(charged > 42.5 && charged < 44, $"did not charge beside her as at home: {charged:0.0}%");
            // a base core, battery and charger set down by hand beside her
            p.SuitOn = true; p.Slot = -1; var gp = w.FramePose(s.LandedAt); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var g0 = gp.rot.Inv() * (s.Pos - side * (s.Def.Envelope.Max.X + 16) - gp.pos); var fw = (gp.rot.Inv() * -side).With(1, 0).Norm(); var across = new D3(-fw.Z, 0, fw.X);
            Module? Kit(string kit, D3 from) { int n = w.Modules.Count; for (int k = 0; k < 8 && w.Modules.Count == n; k++) { p.Load = new Drop { Big = kit, Items = new() { [kit] = 1 } }; p.Frame = s.LandedAt; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; var at = from + across * (k * 3.0); p.Pos = at.With(1, w.Floor(p.Frame, at)); p.Rot = Quat.Look(fw, D3.Up); p.Pitch = 0; Run(w, 0.3); w.Submit(p.Id, new CInput(new() { Alt = true })); w.Tick(); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); } return w.Modules.Count > n ? w.Modules[^1] : null; }
            var core = Kit("kit_core", g0); Is(core != null && World.GroundSys(core.Frame) == "s1", $"no core set down: {Said(w)}"); var bat = Kit("kit_battery", core!.Pos - fw * 1.5 + across * 3); var chg = Kit("kit_charger", core.Pos - fw * 1.5 - across * 4);
            Is(bat != null && chg != null && w.BaseOf(core).Count == 3, $"base of {w.BaseOf(core).Count}"); bat!.Charge = 30; chg!.Cells = 0; chg.Part = 0; Run(w, 125); Is(chg.Part > 0.008 && w.Now - core.At < 61, $"the base did not run: charger {chg.Part:0.000}, last worked out {w.Now - core.At:0} s ago");
            // an extractor anchored on a seam near her, and a base beside it that feeds it
            var (pl, f) = Outcrop(w, s, b); Is(World.GroundSys(pl.Id) == "s1", "the outcrop is not in the neighbour's system"); var flat = new D3(f.Face.X, 0, f.Face.Z).Norm(); p.Frame = pl.Id; p.Pos = f.Box.Center + flat * 1.1; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); p.Load = null; Run(w, 0.5); Aim(p, f.Box.Center);
            p.Load = new() { Big = "extractor", Items = new() { ["extractor"] = 1 } }; w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 3); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); var r = w.RigOn(pl.Id, f.Id); Is(r != null && p.Load == null, $"not anchored: looking at {w.Look(p)?.Key}, {Said(w)}");
            var c2 = Put(w, p, pl.Id, "core", f.Box.Center + new D3(6, 0, 6)); c2.At = w.Now - 600; Put(w, p, pl.Id, "battery", f.Box.Center + new D3(9, 0, 6)).Charge = 40; w.RunBase(c2); Is(r!.Power > World.CellLife * 0.99, $"the base did not feed the extractor: {r.Power:0} s");
            w.Now += 900; Is(w.Read(r).Ore > 0 && w.Read(r).State == RigState.Running, $"the extractor does not dig: {w.Read(r)}"); Console.WriteLine($"        on {b.Name} in the neighbour's system: rover charged to {charged:0.0}% in a minute, base charger {chg.Part * 100:0.0}%, extractor dug {w.Read(r).Ore} in 15 min");
        });
        T("ground in every system: a base and its extractor left asleep in the neighbour's system make what they would have awake for the first week, then stand still: never more; it wakes without a jump", () =>
        {
            var w = Down(out var s, out var p, out var b); var (pl, f) = Outcrop(w, s, b); var (core, rig) = Works(w, p, pl, f); Is(w.BaseOf(core).Count == 15, $"base of {w.BaseOf(core).Count}: " + string.Join(", ", w.Modules.Where(m => !w.BaseOf(core).Contains(m)).Select(m => $"{m.Kind} at {m.Pos}")) + $" left out; core at {core.Pos}"); int cid = core.Id;
            w.ToClinic(p, w.Systems[StarSystem.Home].Sys.Ref("st0")); Run(w, 0.1); Is(!w.Systems["s1"].Awake && w.SysOf(p) == StarSystem.Home, "the neighbour is still awake with nobody in it");
            var json = w.Save(); var A = World.Load(json); var B = World.Load(json); Is(B.Modules.Count == w.Modules.Count && B.Modules.All(m => World.GroundSys(m.Frame) == "s1") && B.Rigs.Any(x => x.Id == 900 && World.GroundSys(x.Site) == "s1"), "the neighbour's ground is not in the save");
            var q = A.Join("Other"); A.Connect(q, true); var qs = A.Mine(q)!; Fix(qs); qs.SysId = "s1"; qs.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; qs.Vel = qs.RefVel = D3.Zero; A.Moved(qs); Run(A, 0.1); Run(B, 0.1);
            Is(A.Systems["s1"].Awake && !B.Systems["s1"].Awake, "the two worlds do not differ in the one way they should");
            Module Core(World x) => x.Modules.First(m => m.Id == cid); Player Me(World x) => x.Players.First(z => z.Id == p.Id); double lo = 1e9, hi = -1;
            void Pass(int h) { for (int m = 0; m < h * 60; m++) { foreach (var x in new[] { A, B }) { x.Now += 60 - World.Dt; x.Tick(); x.Events.Clear(); } lo = Math.Min(lo, Core(B).Gen); hi = Math.Max(hi, Core(B).Gen); } }
            string Line(double[] a, double[] z) => string.Join(", ", TallyNames.Select((n, i) => $"{n} {a[i]:0.##} / {z[i]:0.##}"));
            Pass(20); var a = Tally(A, Core(A), Me(A)); var z = Tally(B, Core(B), Me(B)); Console.WriteLine($"        20 h, awake / asleep: {Line(a, z)}; power in {lo:0.0} to {hi:0.0} kW");
            foreach (int i in new[] { 0, 1, 3, 5, 7 }) Is(Math.Abs(z[i] - a[i]) <= 1e-6 * Math.Max(1, Math.Abs(a[i])), $"asleep for 20 h made {z[i]} {TallyNames[i]} against {a[i]} awake");
            Is(z[4] <= a[4] && z[6] <= a[6] + 1e-6, $"asleep the freight hand paid or brought more: {z[4]} cr, rod {z[6]:0} against {a[4]} cr, rod {a[6]:0} awake");   /* it waits for somebody to come, holding what it would have sold */
            Is(Me(A).Credits != 20000 && a[3] > 0, "the base made and sold nothing: the test proves nothing");
            int H = (int)(World.GroundAwake / 3600); Pass(H - 20 + 1); var z25 = Tally(B, Core(B), Me(B)); Pass(11); a = Tally(A, Core(A), Me(A)); z = Tally(B, Core(B), Me(B)); Console.WriteLine($"        {H + 12} h, awake / asleep: {Line(a, z)}");
            foreach (int i in new[] { 0, 1, 3, 4, 5 }) Is(z[i] <= a[i] + 1e-6 * Math.Max(1, Math.Abs(a[i])), $"asleep made more {TallyNames[i]}: {z[i]} against {a[i]} awake");   /* goods held for the freight hand, a rod not burnt and wear not taken while it stood still are a wait or a pause, not gain */
            Is(z[7] == z25[7] && z[7] > a[7], $"the ground kept working past {World.GroundAwake / 3600:0} h asleep: wear {-z25[7]:0.000} at {H + 1} h, {-z[7]:0.000} at {H + 12} h, {-a[7]:0.000} awake");
            Me(B).Frame = s.Id; Me(B).Pos = new(0, 0, -7.35); Run(B, 61); Run(A, 61); Is(B.Systems["s1"].Awake, "the neighbour did not wake"); Is(Me(B).Credits > 20000 && Tally(B, Core(B), Me(B))[2] == 0, $"the freight hand did not call once the neighbour woke: {Me(B).Credits} cr"); var z2 = Tally(B, Core(B), Me(B)); var a2 = Tally(A, Core(A), Me(A));
            foreach (int i in new[] { 0, 1, 3, 4, 5 }) Is(z2[i] <= a2[i] + 1e-6 * Math.Max(1, Math.Abs(a2[i])), $"waking made more {TallyNames[i]}: {z2[i]} against {a2[i]}");
            var again = World.Load(B.Save()); Is(again.Save() == World.Load(again.Save()).Save() && again.Modules.Count == B.Modules.Count && again.Rigs.Count == B.Rigs.Count, "the neighbour's ground does not load the same twice");
        });
        T("ground in every system: a rover hired at a camp on the neighbour's ground, handed in there, and fetched while its system sleeps", () =>
        {
            SiteDef? site = null; World w = null!; foreach (ulong seed in new ulong[] { 7, 5, 3, 11, 13, 2, 9 }) { w = World.Create(seed, "T", false, true); site = w.SystemFor("s1").Sys.Sites.FirstOrDefault(x => x.Type == "Outpost" && w.HiresRovers(x.Id)); if (site != null) break; }
            Is(site != null, "no camp in any neighbour"); var p = w.Players[0]; var d = w.DefOf(site!); p.Frame = site!.Id; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.SuitOn = true; p.Pos = d.Rooms[0].Box.Center.With(1, d.Rooms[0].Box.Min.Y + 0.05); p.Credits = 5000; Run(w, 0.2);
            Is(w.SysOf(p) == "s1" && w.StationOf(p) == site.Id, $"not at {site.Name}: in {w.SysOf(p)}"); w.Submit(p.Id, new CTrade("hire")); w.Tick(); var v = w.HiredBy(p); Is(v != null && v.Frame == site.Ground && World.GroundSys(v.Frame) == "s1" && p.Credits == 5000 - World.HireDeposit, $"not hired: {p.Credits} cr; {Said(w)}");
            Is(w.HireNear(v!, site.Id), "not set down by the camp"); v!.HiredAt = w.Now - 1.5 * 3600; w.Submit(p.Id, new CTrade("handin")); w.Tick(); Is(w.HiredBy(p) == null && p.Credits == 5000 - 2 * World.HireHour, $"not handed in: {p.Credits} cr; {Said(w)}");
            w.Submit(p.Id, new CTrade("hire")); w.Tick(); v = w.HiredBy(p)!; v.Tray.Add(new Drop { Big = "extractor", Pos = new(0, World.TrayFloor, World.TrayFront + 0.4) }); int drops = w.Drops.Count;
            w.ToClinic(p, w.Systems[StarSystem.Home].Sys.Ref("st0")); Run(w, 0.2); Is(!w.Systems["s1"].Awake, "the neighbour is awake with nobody in it"); v.HiredAt = w.Now - World.HireDeposit / World.HireHour * 3600 - 1; Run(w, 2);
            Is(w.HiredBy(p) == null && w.Drops.Count == drops + 1 && World.GroundSys(w.Drops[^1].Frame) == "s1", $"not fetched while asleep: {w.HiredBy(p) != null}, {w.Drops.Count - drops} set down");
        });
        T("ground in every system: a mined-out rock field in the neighbour's system gives way to a new one while somebody is there, kept in a save; its wrecks have their squatters", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Mine(p)!; Fix(s); var n = w.SystemFor("s1"); Is(w.Raiders.Any(r => StarSystem.SystemOf(r.Site) == "s1"), "nobody lives in the neighbour's wrecks");
            var fd = n.Sys.Sites.First(x => World.SlotOf(x.Id) == ("fd0", 0)); foreach (var f in w.DefOf(fd).Fixtures.Where(f => f.Kind == Fx.Ore)) w.Mined[fd.Id + f.Id] = World.OreMax(f);
            s.SysId = "s1"; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); Run(w, 62);
            Is(w.Turns.GetValueOrDefault("s1/fd0") == 1 && n.Sys.Sites.Any(x => x.Id == "s1/fd0-1") && n.Sys.Sites.All(x => x.Id != fd.Id), $"not renewed: turns {string.Join(", ", w.Turns.Select(t => $"{t.Key} {t.Value}"))}");
            Is(!w.Turns.ContainsKey("fd0") && w.Systems[StarSystem.Home].Sys.Sites.Any(x => x.Id == "home/fd0"), "home's field was renewed instead");
            Run(w, 30 * 60); var jobs = n.Econ.Stations.Where(x => w.Site(x.Id)!.Ground != "").SelectMany(x => x.Board).GroupBy(c => c.Kind).ToDictionary(g => g.Key, g => g.Count()); Console.WriteLine("        jobs on the neighbour's ground boards after half an hour: " + string.Join(", ", jobs.Select(j => $"{j.Value} {j.Key}")));
            Is(jobs.Keys.Any(k => k is "assay" or "stake" or "salvage" or "courier" or "freight" or "pickup"), "no ground jobs on the neighbour's camp and city boards");
            var v = World.Load(w.Save()); Is(v.Systems["s1"].Sys.Sites.Any(x => x.Id == "s1/fd0-1") && v.Systems[StarSystem.Home].Sys.Sites.Any(x => x.Id == "home/fd0"), "the renewed field is not in the save");
        });
        T("ground in every system: the server tells each client of the bases, rovers and extractors in its own system only", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); var r = lan.Add("Far"); var q = lan.Add("Near"); lan.Run(4); Is(r.Stage == Replica.Step.Playing && q.Stage == Replica.Step.Playing, "not playing");
            int n = 0; foreach (var (who, sys) in new[] { (w.Who(r.Me)!, "s1"), (w.Who(q.Me)!, StarSystem.Home) })
            {
                w.Enter(sys); var b = w.FirstLanding()!; var n0 = new D3(0.3, 0.5, 0.8).Norm(); var pl = w.PlacesNear(b.Id, n0, 400000).First(x => x.Kind == "outcrop" && w.FrameDef(x.Id).Fixtures.Any(f => f.Kind == Fx.Ore)); var f = w.FrameDef(pl.Id).Fixtures.First(x => x.Kind == Fx.Ore);
                who.Frame = pl.Id; who.Walking = true; who.Seated = false; who.SuitOn = true; who.God = true; who.Up = D3.Up; who.Vel = D3.Zero; who.Pos = (f.Box.Center + new D3(3, 0, 3)).With(1, w.Floor(pl.Id, f.Box.Center + new D3(3, 0, 3)));
                Put(w, who, pl.Id, "core", f.Box.Center + new D3(10, 0, 10)); Put(w, who, pl.Id, "battery", f.Box.Center + new D3(14, 0, 10)); var at = f.Box.Center + new D3(-10, 0, -10); w.Rovers.Add(new Rover { Id = $"rv{90 + n++}", Owner = who.Id, OwnerName = who.Name, Frame = pl.Id, Pos = at.With(1, w.Floor(pl.Id, at)) });
                w.Rigs.Add(new Rig { Id = 900 + n, Owner = who.Id, OwnerName = who.Name, Site = pl.Id, Seam = f.Id, Kind = f.Idx, At = w.Now });
            }
            w.Look(); lan.Run(3);
            foreach (var (c, sys) in new[] { (r, "s1"), (q, StarSystem.Home) })
            {
                Is(c.W.Modules.Count == 2 && c.W.Modules.All(m => World.GroundSys(m.Frame) == sys), $"{sys}: told of modules {string.Join(", ", c.W.Modules.Select(m => m.Frame))}");
                Is(c.W.Rovers.Count == 1 && c.W.Rovers.All(m => World.GroundSys(m.Frame) == sys), $"{sys}: told of rovers {string.Join(", ", c.W.Rovers.Select(m => m.Frame))}");
                Is(c.W.Rigs.Count == 1 && c.W.Rigs.All(m => World.GroundSys(m.Site) == sys), $"{sys}: told of extractors {string.Join(", ", c.W.Rigs.Select(m => m.Site))}");
            }
        });
    }
}
