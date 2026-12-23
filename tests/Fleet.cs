using ColdBlack.Sim; using ColdBlack.Net; using System.Text.Json.Nodes;

/// <summary>A captain's fleet away from them (<c>sim/Parts.cs</c>, <c>sim/Ferry.cs</c>, <c>sim/Cover.cs</c>, <c>sim/FleetView.cs</c>): parts kept in a station's stores and fitted where they are kept, a ship sent for flying herself in by the autopilots,
/// insurance on a ship wherever she is, and all of it surviving a save, hostile commands and the wire.</summary>
static class FleetTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; s.Hull = 100; }
    static void Do(World w, Player p, string line) { w.Submit(p.Id, new CCheat(line)); w.Tick(); }
    static void Trade(World w, Player p, string what, string id = "", int n = 1) { w.Submit(p.Id, new CTrade(what, id, n)); w.Tick(); }
    static string Told(World w, Player p) => string.Join(" | ", w.Events.Where(e => e.Who == p.Id && e.Kind is "msg" or "cheat").Select(e => e.Text.Replace("\n", ": ")));
    /// <summary>A debug game, the Kestrel mended and in a bay at a station with a shipyard, the player in the station with money.</summary>
    static (World w, Player p, Ship k, string st) Yard()
    {
        var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var k = w.Mine(p)!; Fix(k); var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && w.Shipyard(x.Id)).Id;
        Do(w, p, "dock " + StarSystem.Local(st)); w.ToClinic(p, st); p.Credits = 200000; Run(w, 0.5); w.Events.Clear(); return (w, p, k, st);
    }
    /// <summary>Another orbital station in the system.</summary>
    static string Other(World w, params string[] not) => w.Sys.Sites.Where(x => x.Def == "station" && x.Ground == "" && !not.Contains(x.Id)).OrderBy(x => x.Id, StringComparer.Ordinal).First().Id;
    /// <summary>Runs until the ship's ferry is over, at most so many seconds; the seconds it took.</summary>
    static double Ferry(World w, Ship s, double most) { double t0 = w.Now; while (s.Ferry != null && w.Now - t0 < most && !s.Destroyed) { for (int i = 0; i < 600; i++) w.Tick(); w.Events.RemoveAll(e => e.Kind != "msg"); } return w.Now - t0; }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("send here: a ship at another station in the system flies herself in by the docking autopilot, the fuel and fee paid up front", () =>
        {
            var (w, p, k, st) = Yard(); var to = Other(w, st); w.ToClinic(p, to); w.Events.Clear(); var q = w.QuoteSend(p, k, out var why);
            Is(q != null && why == "" && q.Jumps == 0 && q.From == st && q.To == to && q.Price == q.Fee + q.FuelCost && q.Fee == World.FerryBase, $"the quote: {why} {q?.Price} {q?.Fee} {q?.FuelCost}");
            int c0 = p.Credits; Trade(w, p, "send", k.Id); Is(k.Ferry != null && p.Credits == c0 - q!.Price, "not sent: " + Told(w, p)); double t = Ferry(w, k, 3 * 3600);
            Is(k.Ferry == null && k.DockedAt == to && k.Dock is DockState.Docked or DockState.Stored, $"she did not arrive in {t:0} s: {k.Dock} at {k.DockedAt}, {k.ApNote} | {Told(w, p)}"); Console.WriteLine($"        in the system: {t:0} s, reckoned {q.Time:0}");
            Is(k.Fuel < k.FuelMax && Told(w, p).Contains("keys at the berth desk"), "no fuel burned, or the owner not told: " + Told(w, p));
        });
        T("send here: across the stars the jump autopilot takes her through each jump and she docks here", () =>
        {
            var (w, p, k, st) = Yard(); Do(w, p, "star " + Galaxy.Neighbour); p.Frame = k.Id; p.Pos = k.Def.Stand; Do(w, p, "dock"); var from = k.DockedAt; w.ToClinic(p, st); Run(w, 2);
            Is(k.SysId == Galaxy.Neighbour && k.Dock is DockState.Docked or DockState.Stored, $"set-up: {k.SysId} {k.Dock} {string.Join(" | ", w.Events.Select(e => e.Text))}"); var q = w.QuoteSend(p, k, out var why);
            Is(q != null && why == "" && q.Jumps >= 1 && q.Fee == World.FerryBase + World.FerryJump * q.Jumps, $"the quote: {why} {q?.Jumps}"); int c0 = p.Credits; Trade(w, p, "send", k.Id); Is(p.Credits == c0 - q!.Price, "not paid");
            double t = Ferry(w, k, 6 * 3600); Is(k.Ferry == null && k.DockedAt == st, $"she did not arrive in {t:0} s: {k.SysId} {k.Dock} {k.DockedAt} {k.ApNote} | {Told(w, p)}"); Console.WriteLine($"        {q.Jumps} jumps: {t:0} s, reckoned {q.Time:0}, price {q.Price} ({q.Fuel} fuel)");
            Is(k.Been.Contains(StarSystem.Home) && k.Log.Any(l => l.Contains("Jumped")), "no jump in her log");
        });
        T("send here: refused with the reason for a ship already here, out in space, held by the lender, badly hurt, without the money, or bound for a station that will not clear her", () =>
        {
            var (w, p, k, st) = Yard(); var to = Other(w, st); string Why() { w.QuoteSend(p, k, out var y); return y; }
            Is(Why().Contains("here already"), "here: " + Why()); w.ToClinic(p, to);
            k.Hull = 30; Is(Why().Contains("hull"), "hull: " + Why()); k.Hull = 100;
            p.Credits = 10; Is(Why().StartsWith("Not enough credits"), "money: " + Why()); int c0 = p.Credits; Trade(w, p, "send", k.Id); Is(k.Ferry == null && p.Credits == c0, "sent without the money"); p.Credits = 200000;
            p.Loan.Debt = 5000; p.Loan.Payment = 500; p.Loan.Missed = 3; p.Loan.Arrears = 1500; Is(w.Clamped(k) && Why().Contains("clamps"), "clamped: " + Why()); p.Loan.Debt = 0; p.Loan.Missed = 0; p.Loan.Arrears = 0;
            var f = w.FactionAt(to); if (Civ.Of(f).Lawful) { p.Civic.Rep[f] = -100; Is(Why().Contains("clearance refused"), "barred: " + Why()); p.Civic.Rep[f] = 0; }
            if (w.Sys.Sites.FirstOrDefault(x => x.Def == "station" && x.Ground != "") is { } port) { w.ToClinic(p, port.Id); Is(Why().Contains("orbit"), "a ground port: " + Why()); w.ToClinic(p, to); }
            Is(Why() == "", "should be fine now: " + Why()); Trade(w, p, "send", k.Id); Is(k.Ferry != null && Why().Contains("on her way"), "twice: " + Why());
            Trade(w, p, "send", "ship999"); Trade(w, p, "send", ""); Trade(w, p, "unsend", "ship999"); Trade(w, p, "store", "gun0"); Is(k.Ferry != null, "nonsense commands broke the ferry");
        });
        T("send here: from storage she comes up first; called off in the bay the fee comes back; hit hard on the way she puts in elsewhere; her owner away stops her", () =>
        {
            var (w, p, k, st) = Yard(); Trade(w, p, "buyship", "merlin"); for (int i = 0; i < 120 && k.Dock != DockState.Stored; i++) Run(w, 1); Is(k.Dock == DockState.Stored && w.Fleet(p).Count() == 2, $"set-up: the Kestrel {k.Dock}"); var to = Other(w, st); w.ToClinic(p, to); w.Events.Clear();
            int c0 = p.Credits; Trade(w, p, "send", k.Id); var f = k.Ferry!; Trade(w, p, "unsend", k.Id); Is(k.Ferry == null && p.Credits == c0 - f.Price + f.Fee && Told(w, p).Contains("refunded"), "called off: " + Told(w, p));
            Trade(w, p, "send", k.Id); Run(w, 40); Is(k.Ferry != null && k.Dock != DockState.Stored, $"not up from storage: {k.Dock}");
            for (int i = 0; i < 400 && k.Dock != DockState.Free; i++) Run(w, 1); Run(w, 1.1); Is(k.Dock == DockState.Free && k.Ferry!.Left, $"not launched: {k.Dock}"); c0 = p.Credits; Trade(w, p, "unsend", k.Id); Is(p.Credits == c0 && k.Ferry?.PutIn == true, "called off once away: refunded, or not putting in");
            double t = Ferry(w, k, 3600); Is(k.Ferry == null && k.Dock is DockState.Docked or DockState.Stored, $"called off, she did not put in: {k.Dock} {k.DockedAt}");
            var back = k.DockedAt; w.ToClinic(p, to == back ? st : to); var dest = p.Frame; w.Events.Clear(); Trade(w, p, "send", k.Id); for (int i = 0; i < 400 && k.Dock != DockState.Free; i++) Run(w, 1); Run(w, 20);
            k.Hull = 20; k.HitAt = w.Now; Run(w, 2); Is(k.Ferry?.PutIn == true && Told(w, p).Contains("under fire") && Told(w, p).Contains("putting in"), "hit: " + Told(w, p)); Ferry(w, k, 3600);
            Is(k.Ferry == null && k.Dock is DockState.Docked or DockState.Stored && Told(w, p).Contains("left her there"), $"hit, she did not put in: {k.Dock} {k.DockedAt} | {Told(w, p)}");
            Fix(k); w.ToClinic(p, k.DockedAt == st ? to : st); dest = p.Frame; Trade(w, p, "send", k.Id); for (int i = 0; i < 400 && k.Dock != DockState.Free; i++) Run(w, 1); Run(w, 10); w.Connect(p, false); Run(w, 600); w.Connect(p, true);
            Is(k.Ferry != null && k.Dock == DockState.Free, $"her owner away, the ferry went on: {k.Dock} {k.DockedAt}"); Ferry(w, k, 3600); Is(k.Ferry == null && k.DockedAt == dest, $"back again, she did not arrive: {k.DockedAt}");
        });
        T("send here: the station she is bound for refuses her on the way, and the pilot puts her in at one that will have her", () =>
        {
            var (w, p, k, st) = Yard(); var to = w.Sys.Sites.Where(x => x.Def == "station" && x.Ground == "" && x.Id != st && Civ.Of(x.Faction).Lawful && x.Faction != w.FactionAt(st)).Select(x => x.Id).FirstOrDefault();
            if (to == null) { Console.WriteLine("        (no lawful station of another faction here: skipped)"); return; } w.ToClinic(p, to); w.Events.Clear(); Trade(w, p, "send", k.Id); for (int i = 0; i < 400 && k.Dock != DockState.Free; i++) Run(w, 1); Run(w, 5);
            p.Civic.Rep[w.FactionAt(to)] = -100; Run(w, 2); Is(k.Ferry?.PutIn == true && k.Ferry.To != to && Told(w, p).Contains("putting in"), "not put in elsewhere: " + Told(w, p)); Ferry(w, k, 3600);
            Is(k.Ferry == null && k.DockedAt != to && k.Dock is DockState.Docked or DockState.Stored, $"refused, she did not put in elsewhere: {k.DockedAt} {k.Dock}");
        });
        T("send here: survives a save, and the fleet card tells a game where each ship is and what sending for her costs", () =>
        {
            var (w, p, k, st) = Yard(); var to = Other(w, st); w.ToClinic(p, to); var c = w.FleetFor(p).Single(); Is(c.Id == k.Id && c.At == st && c.Send != null && c.SendWhy == "" && c.Value > 0 && c.Premium > 0, $"card: {c.At} {c.SendWhy}");
            Trade(w, p, "send", k.Id); Run(w, 3); var w2 = World.Load(w.Save()); var k2 = w2.Ship_(k.Id)!; Is(k2.Ferry is { } f && f.To == to && f.Price == k.Ferry!.Price, "the ferry was not saved"); Ferry(w2, k2, 3600); Is(k2.DockedAt == to && k2.Ferry == null, "loaded, she did not arrive");
            Is(w.FleetFor(p).Single().Ferry != null && w.FleetFor(p).Single().Send == null, "a ferrying ship's card");
        });
        T("stored parts: taken off into the stores here, fitted back swapping, kept where left, sold where kept; refused with the reason", () =>
        {
            var (w, p, k, st) = Yard(); var to = Other(w, st); string Told1() { var t = Told(w, p); w.Events.Clear(); return t; }
            Trade(w, p, "module", "refinery", 0); Trade(w, p, "weapon", "pulselaser", 0); Trade(w, p, "shield", "shield"); int paid = k.Paid; Is(k.Slots[0].Module == "refinery" && k.Guns[0] == "pulselaser" && k.ShieldGen == "shield", "set-up"); k.Slots[0].Wear = 12; w.Events.Clear();
            Trade(w, p, "store", "module0"); Trade(w, p, "store", "gun0"); Trade(w, p, "store", "shield");
            Is(k.Slots[0].Module == "" && k.Guns[0] == "" && k.ShieldGen == "" && p.Parts.Count == 3 && p.Parts.All(x => x.Station == st) && k.Paid == paid - 4100 - 7200 - 9000, $"stored: {p.Parts.Count} paid {paid} -> {k.Paid} | {Told1()}");
            Is(p.Parts.First(x => x.Kind == "module").Wear == 12, "the module's wear was lost"); Trade(w, p, "store", "module0"); Is(Told1().Contains("Nothing is fitted"), "an empty slot");
            var lz = p.Parts.First(x => x.Kind == "gun"); Trade(w, p, "fitpart", "module1", lz.Id); Is(Told1().Contains("does not go") && k.Slots[1].Module == "", "a gun in a module slot");
            if (Weaponry.MountsOf(k.Model).Length > 2) { Trade(w, p, "weapon", "turret", 2); var tur = k.Guns[2]; Trade(w, p, "store", "gun2"); var tp = p.Parts.First(x => x.Item == "turret"); Trade(w, p, "fitpart", "gun0", tp.Id); Is(Told1().Contains("medium hardpoint") && k.Guns[0] == "", "a turret on a small mount"); Trade(w, p, "fitpart", "gun2", tp.Id); Is(k.Guns[2] == "turret", "the turret back"); }
            Trade(w, p, "fitpart", "gun1", lz.Id); Is(k.Guns[1] == "pulselaser" && p.Parts.All(x => x.Id != lz.Id), "fitted from storage to another hardpoint"); Trade(w, p, "weapon", "autocannon", 0); var lz2 = p.Parts.Count;
            Trade(w, p, "store", "gun1"); var back = p.Parts.Last(); Trade(w, p, "fitpart", "gun0", back.Id); Is(k.Guns[0] == "pulselaser" && p.Parts.Any(x => x.Item == "autocannon" && x.Station == st) && p.Parts.Count == lz2 + 1, "a swap: the autocannon should be in storage, the laser fitted");
            var mod = p.Parts.First(x => x.Kind == "module"); k.Slots[1] = new() { Module = "refinery" }; Trade(w, p, "fitpart", "module0", mod.Id); Is(Told1().Contains("already") && k.Slots[0].Module == "", "two refineries"); k.Slots[1] = new();
            k.Slots[0] = new() { Module = "fabricator", Recipe = "parts" }; Trade(w, p, "store", "module0"); Is(Told1().Contains("working"), "a working module taken off"); k.Slots[0] = new();
            Trade(w, p, "fitpart", "module0", mod.Id); Is(k.Slots[0].Module == "refinery" && k.Slots[0].Wear == 12, "the refinery back, with its wear");
            p.Loan.Debt = 5000; p.Loan.Payment = 500; p.Loan.Missed = 3; p.Loan.Arrears = 1500; Trade(w, p, "store", "module0"); Is(k.Slots[0].Module == "refinery", "stripped a clamped ship"); p.Loan.Debt = 0; p.Loan.Missed = 0; p.Loan.Arrears = 0; w.Events.Clear();
            var sh = p.Parts.First(x => x.Kind == "shield"); Do(w, p, "dock " + StarSystem.Local(to)); w.ToClinic(p, to); Run(w, 1); w.Events.Clear(); Trade(w, p, "fitpart", "shield", sh.Id); Is(k.ShieldGen == "" && Told1().Contains("kept at"), "fitted a part kept elsewhere");
            int c0 = p.Credits; Trade(w, p, "sellpart", "", sh.Id); Is(p.Credits == c0 && p.Parts.Contains(sh), "sold a part kept elsewhere"); Trade(w, p, "store", "module0"); Is(p.Parts.Last().Station == to, "a part taken off here is kept here");
            Do(w, p, "dock " + StarSystem.Local(st)); w.ToClinic(p, st); Run(w, 1); c0 = p.Credits; Trade(w, p, "sellpart", "", sh.Id); Is(p.Credits == c0 + 4500 && !p.Parts.Contains(sh), "sold where kept, for half");
            while (p.Parts.Count < World.PartsMost) p.Parts.Add(new() { Id = p.NextPart++, Kind = "gun", Item = "autocannon", Station = st }); w.Events.Clear(); Trade(w, p, "store", "gun0"); Is(Told1().Contains("keep") && k.Guns[0] != "", "past the most parts");
            var w2 = World.Load(w.Save()); var p2 = w2.Players[0]; Is(p2.Parts.Count == p.Parts.Count && p2.NextPart == p.NextPart && p2.Parts.Any(x => x.Station == to && x.Kind == "module"), "stored parts were not saved");
        });
        T("insurance from anywhere: a ship stored at another station or another star is insured from here, never under fire; she is rebuilt here", () =>
        {
            var (w, p, k, st) = Yard(); var to = Other(w, st); w.ToClinic(p, to); w.Events.Clear(); int c0 = p.Credits; Trade(w, p, "insure", k.Id); var x = World.PolicyOn(p, k.Id);
            Is(x != null && x.Station == to && p.Credits == c0 - World.PremiumOf(k) && x.Until > w.Now + World.CoverTerm - 5, "not insured from another station: " + Told(w, p));
            Do(w, p, "star " + Galaxy.Neighbour); w.ToClinic(p, to); Run(w, 1); double until = x!.Until; Trade(w, p, "insure", k.Id); Is(x.Until > until + World.CoverTerm - 5, "not renewed with her at another star: " + Told(w, p));
            k.HitBy = "someone"; k.HitAt = w.Now; w.Events.Clear(); until = x.Until; Trade(w, p, "insure", k.Id); Is(x.Until == until && Told(w, p).Contains("under fire"), "insured under fire: " + Told(w, p));
            Trade(w, p, "insure", "ship999"); Is(p.Policies.Count == 1, "a ship that is not theirs");
        });
        T("fleet commands from somebody hostile: nothing breaks, nothing of anybody else's moves", () =>
        {
            var (w, p, k, st) = Yard(); var m = w.Join("Mallory"); w.Connect(m, true); w.ToClinic(m, Other(w, st)); m.Credits = 100000; Trade(w, p, "weapon", "pulselaser", 0); Trade(w, p, "store", "gun0"); w.Events.Clear();
            var faults = new List<string>(); w.Fault = (q, cmd, e) => faults.Add($"{cmd}: {e.GetType().Name} {e.StackTrace?.Split('\n')[0]}"); var g = new Rng(5); int c0 = p.Credits; var parts = p.Parts.Count;
            string[] whats = { "store", "fitpart", "sellpart", "send", "unsend", "insure", "claim" }; string[] ids = { "", k.Id, "ship999", "module0", "module9", "gun0", "gun-1", "gun99", "shield", "shieldx", "module", "gun", new string('x', 3000), "home/st0" }; int[] ns = { int.MinValue, -1, 0, 1, 2, p.Parts[0].Id, 999, int.MaxValue };
            for (int i = 0; i < 3000; i++) { w.Submit(m.Id, new CTrade(whats[g.Int(0, whats.Length - 1)], ids[g.Int(0, ids.Length - 1)], ns[g.Int(0, ns.Length - 1)])); if (i % 50 == 0) w.Submit(m.Id, new CTell(ids[g.Int(0, ids.Length - 1)], ids[g.Int(0, ids.Length - 1)])); if (i % 4 == 0) { w.Tick(); w.Events.Clear(); } }
            Run(w, 1); Is(faults.Count == 0, string.Join("\n        ", faults.Take(5))); Is(p.Credits == c0 && p.Parts.Count == parts && k.Ferry == null && k.DockedAt == st && p.Policies.Count == 0, "Mallory touched somebody else's things");
        });
        T("fleet over the network: a game is told of its ships at other stars, their stored parts and the ferries, and sends the commands", () =>
        {
            var n = new Lan(World.Empty(7, false, true)); var ra = n.Add("Ada"); n.Run(2); var a = n.W.Who(ra.Me)!; a.Admin = true; var k = n.W.Mine(a)!; Fix(k); var st = n.W.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && n.W.Shipyard(x.Id)).Id; var to = Other(n.W, st);
            ra.Send(new CCheat("dock " + StarSystem.Local(st))); n.Run(0.5); n.W.ToClinic(a, to); a.Credits = 100000; n.Run(3); var c = ra.W.FleetFor(ra.P).FirstOrDefault();
            Is(c != null && c.Id == k.Id && c.At == st && c.Send != null && c.Send.Price > 0, $"the fleet card did not reach the game: {c?.At} {c?.SendWhy}"); ra.Send(new CTrade("send", k.Id)); n.Run(3);
            Is(ra.W.FleetFor(ra.P).FirstOrDefault()?.Ferry?.To == to, "the ferry did not reach the game"); a.Parts.Add(new() { Id = 1, Kind = "gun", Item = "autocannon", Station = st }); n.Run(1); Is(ra.P.Parts.Count == 1 && ra.P.Parts[0].Station == st, "stored parts did not reach the game");
        });
    }
}
