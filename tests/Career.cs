using System.Diagnostics; using ColdBlack.Sim;

/// <summary>Players who mean business, for days on end: they dock, sell, take contracts, trade where the margin is, keep fed and fuelled, pay the loan, and fly the docking autopilot between stations. Everything goes through the commands a person's client sends.
/// It watches what a short test cannot: trips that never end, prices that run away, money from nowhere, saves that do not come back the same, a world that slows down or fills up; and with several of them, ships competing for the same bays, queues and contract boards.
/// `dotnet run -c Release --project tests --career DAYS [SEED] [BOTS]`</summary>
static partial class Career
{
    public static int Run(double days, ulong seed, int count = 1)
    {
        var w = World.Create(seed, "Bot1", false); for (int i = 2; i <= count; i++) w.Join("Bot" + i).Online = true; var issues = new List<string>(); var sw = Stopwatch.StartNew(); if (int.TryParse(Environment.GetEnvironmentVariable("CAREER_CREDITS"), out var rich)) foreach (var p in w.Players) p.Credits = rich;   /* a richer start, to reach the vehicles sooner */
        var ring = new Queue<(double t, string json)>(); int dumps = 0; var dumpDir = Environment.GetEnvironmentVariable("CAREER_DUMP") ?? Path.Combine(Path.GetTempPath(), "career");
        string Day() => $"day {w.Now / 86400:0.00}"; void Bad(string x) { var line = $"{Day()}: {x}"; if (issues.Count < 400) issues.Add(line); Console.WriteLine("  ISSUE " + line);
            if ((x.Contains(": hull ") || x.Contains(" stuck (")) && dumps < 6 && ring.FirstOrDefault(r => r.t < w.Now - 40).json is { } before) { Directory.CreateDirectory(dumpDir); var f = Path.Combine(dumpDir, $"hit{++dumps}.json"); File.WriteAllText(f, before); Console.WriteLine($"  saved the world from before it: --replay {f}"); } }
        var bots = w.Players.Select(p => new Bot(() => w, p.Id, Bad)).ToList(); var startPrices = Books(w).Stations.ToDictionary(x => x.Id, x => Items.List.Where(i => x.Target.ContainsKey(i.Id)).ToDictionary(i => i.Id, i => x.Mid(i.Id)));
        var runs = bots.Select(b => b.Play().GetEnumerator()).ToList(); var ids = w.Players.Select(p => p.Id).ToList(); var live = runs.Select(_ => true).ToList(); int day = -1;
        while (w.Now < days * 86400 && live.Any(x => x))
        {
            for (int i = 0; i < runs.Count; i++) if (live[i]) { try { w.Viewer = ids[i]; w.Look();   /* each bot sees its own system, as its own client would */ bots[i].Feed(); live[i] = runs[i].MoveNext(); } catch (Exception ex) { Bad($"Bot{i + 1} threw: {ex.GetType().Name}: {ex.Message} at {ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); live[i] = false; } }   /* a bug in the bot or in the sim it calls: noted, and that bot stops */
            w.Viewer = ""; w.Look();
            if ((long)(w.Now / 20) != (long)((w.Now - World.Dt) / 20)) { ring.Enqueue((w.Now, w.Save())); while (ring.Count > 5) ring.Dequeue(); }
            try { w.Tick(); } catch (Exception ex) { Bad($"the world threw: {ex.GetType().Name}: {ex.Message} at {ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); break; }
            foreach (var e in w.Events) if (e.Kind == "msg") foreach (var b in bots) b.Heard(e); w.Events.Clear();   // as the host does, each tick
            if ((int)(w.Now / 86400) != day && bots.All(b => b.Between))   // once a day, with nobody in the middle of a stop: the summary, the save, the economy
            {
                day = (int)(w.Now / 86400); var json = w.Save(); var back = World.Load(json); var again = back.Save(); if (count > 1) { json = again; again = World.Load(again).Save(); }   /* loading sends joined players offline: compare a loaded game with itself */ if (again != json) { var dir = Path.Combine(Path.GetTempPath(), "career"); Directory.CreateDirectory(dir); File.WriteAllText(Path.Combine(dir, "a.json"), json); File.WriteAllText(Path.Combine(dir, "b.json"), again); Bad($"save does not round-trip: both in {dir}"); } else if (count == 1) w = back;   // carry on from the loaded copy, as after a restart
                foreach (var b in bots) b.Check(); foreach (var st in Books(w).Stations) if (st.Board.Count == 0 && w.Now > 3600) Bad($"{st.Id} has no contracts"); Prices(w, startPrices, Bad); var rate = w.Now / sw.Elapsed.TotalSeconds;
                Console.WriteLine($"  {Day()}  save {json.Length / 1024} KB  events {w.Events.Count}  ships {w.Ships.Count}  drops {w.Drops.Count}  traders {Books(w).Traders.Count}  {rate:0}x real time"); foreach (var b in bots) Console.WriteLine("    " + b.Line());
            }
        }
        Console.WriteLine($"\n  {Day()}, {sw.Elapsed.TotalMinutes:0.0} min"); foreach (var b in bots) Console.WriteLine("    " + b.Line() + "\n      visits: " + string.Join(", ", b.Visits.Select(v => $"{w.Site(v.Key)?.Name} {v.Value}")));
        Console.WriteLine($"  {issues.Count} issues"); foreach (var g in issues.GroupBy(i => i[(i.IndexOf(':') + 2)..].Split(':')[0]).OrderByDescending(g => g.Count()).Take(30)) Console.WriteLine($"    {g.Count(),4} x {g.First()}");
        return issues.Count == 0 ? 0 : 1;
    }

    /// <summary>One player. <see cref="Play"/> yields once for every tick it waits through, so several can share a world.</summary>
    sealed partial class Bot
    {
        readonly Func<World> _w; readonly string _id; readonly Action<string> _bad; public Bot(Func<World> w, string id, Action<string> bad) { _w = w; _id = id; _bad = bad; }
        World W => _w(); Player P => W.Players.First(x => x.Id == _id); Ship S => W.Mine(P) ?? W.Ships.Last(x => x.Owner == _id);   /* a wreck, once destroyed, so the bot can see it is */
        public int Trips, Stuck, Jobs, Waits; public long Supplied, Earned, Traded; public double Flying, Longest, Queued; public bool Between; string _at = ""; double _debt = -1; bool _gasp; double _hull = 100; readonly List<string> _said = new(); public void Heard(GameEvent e) { if (e.Who != _id) return; _said.Add(e.Text); if (_said.Count > 20) _said.RemoveAt(0); } public readonly Dictionary<string, int> Visits = new();
        void Bad(string x) => _bad($"{P.Name}: {x}");
        public void Feed() { var p = P; { var s0 = S; if (s0.Hull < _hull - 0.5) { var near = W.Ships.Where(x => x != s0 && !x.Destroyed).Select(x => (x, d: (x.Pos - s0.Pos).Length)).OrderBy(x => x.d).FirstOrDefault(); Bad($"hull {_hull:0} to {s0.Hull:0}: {s0.Dock} {s0.DockedAt} ap {s0.Autopilot} speed {(s0.Vel - s0.RefVel).Length:0.0} | nearest ship {near.x?.Id} {near.d:0} m {near.x?.Dock} | site {W.Sys.Sites.MinBy(x => (W.SiteNow[x.Id].pos - s0.Pos).Length)!.Id} {W.Sys.Sites.Min(x => (W.SiteNow[x.Id].pos - s0.Pos).Length):0} m | faults [{string.Join(",", s0.Faults.Select(f => f.Kind + f.Room + " " + f.Cause))}] | {string.Join(" | ", _said.TakeLast(4))}"); } _hull = s0.Hull; } if (p.Oxygen < 60 && !_gasp) { _gasp = true; var s = S; Bad($"short of breath: oxygen {p.Oxygen:0} frame {p.Frame} seated {p.Seated} suit {p.SuitOn} | ship {s.Dock} at {s.DockedAt} hull {s.Hull:0} air tank {s.Air:0} bayP {s.BayP:0.00} tube {s.Tube:0.00} around {s.Around:0.00} faults [{string.Join(",", s.Faults.Select(f => f.ToString()))}] rooms [{string.Join(" ", s.Rooms.Select(r => r.Gas.ToString("0.0")))}] | {string.Join(" | ", _said.TakeLast(6))}"); } else if (p.Oxygen > 90) _gasp = false; if (p.Food < 30 && p.Bag.GetValueOrDefault("ration") > 0) W.Submit(_id, new CItem("use", "ration")); if (p.Water < 30 && p.Bag.GetValueOrDefault("water") > 0) W.Submit(_id, new CItem("use", "water")); SuitUp(); Hails(); }
        readonly HashSet<string> _answered = new();
        /// <summary>A careful pilot: answers a hail once, the way the clearance key would (pays or dumps what pirates ask, stops for the police).</summary>
        void Hails() { if (!P.Seated) return; foreach (var g in W.Wings) if (g.Mark == S.Id && g.Open && _answered.Add(g.Id)) { _said.Add($"hailed by {g.Name}"); W.Submit(_id, new CShip("dock")); } }
        /// <summary>Whether the police have her stopped, so the autopilot must not be started again.</summary>
        public bool Stopped => W.Wings.Any(g => g.Mark == S.Id && g.Law && g.Stage == Wing.Hailing);
        public string Line() => $"{P.Name,-5} credits {P.Credits,7}  debt {P.Loan.Debt,6:0}  missed {P.Loan.Missed}  trips {Trips,4}  mean {(Trips > 0 ? Flying / Trips : 0),4:0} s  longest {Longest,5:0} s  waited for a bay {Queued,5:0} s  jobs {Jobs,3} ({Earned} cr, goods {Supplied})  trade {Traded}  stuck {Stuck}" + StarsLine() + GroundLine();
        IEnumerable<bool> Wait(double sec) { for (int i = 0; i < sec * 60; i++) yield return true; }
        IEnumerable<bool> Say(Cmd c) { W.Submit(_id, c); yield return true; }
        /// <summary>Whether the bot goes to a place: not the ports of cities, down on worlds with air its ship cannot fly in.</summary>
        bool Go(string id) => W.Site(id)?.Type != "City" || S.Model == "pelican" && W.SystemFor(StarSystem.SystemOf(id)).Sys is var cs && cs.CityOf(id) is { } c && cs.Bodies[c.Body].SurfaceG < S.H.Lifts * 0.85;   /* not where her belly thrusters barely hold her up: the autopilot cannot take her up from there (docs/status.md, still open) */
        /// <summary>Flush enough for a Pelican: no new contracts, so the hold is empty and the jobs done when it gets the chance to buy one.</summary>
        bool Saving => S.Model != "pelican" && P.Loan.Debt <= 0 && P.Credits >= HullDef.All.First(h => h.Id == "pelican").Price + 40000;
        List<StationState> Stops => W.SystemFor(S.SysId).Econ.Stations.Where(o => Go(o.Id)).ToList();
        string Here => S.DockedAt; int Room(string g) => (int)Math.Floor((S.HoldMax - S.CargoBulk()) / Items.Get(g).Bulk); StationState St(string id) => W.EconOf(id).St(id);

        public IEnumerable<bool> Play()
        {
            // the opening, as the first hour leaves it: heater on its own circuit, gravity, the leak patched, the hold's valve open, in the pilot seat
            { var s = S; s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var f in s.Faults.ToList()) s.Repair(f); foreach (var r in s.Rooms) r.Valve = 1; } foreach (var x in Wait(3)) yield return x;
            { var p = P; var f = S.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); var v = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); W.Submit(_id, new CInput(new() { Use = true })); }
            foreach (var x in Wait(0.1)) yield return x; W.Submit(_id, new CInput(default)); foreach (var x in Wait(0.5)) yield return x; if (!P.Seated) { Bad($"could not sit down: frame {P.Frame} ship {S.Id} dock {S.Dock} asleep {P.Asleep} dead {P.Dead} walking {P.Walking} look {W.Look(P)?.Key}"); yield break; }
            bool ok = false; foreach (var x in Fly(First ?? Books(W).Stations[0].Id, r => ok = r)) yield return x; if (!ok) yield break;
            while (!P.Dead)
            {
                var st = St(Here);
                foreach (var c in P.Jobs.Where(c => c.To == Here).ToList()) { int pay = c.Pay; foreach (var x in Say(new CTrade("deliver", c.Id))) yield return x; if (!P.Jobs.Contains(c)) { Jobs++; Earned += pay; } }
                foreach (var (g, n) in S.Cargo.ToList()) if (n > 0 && st.Bid(g) > 0 && !P.Jobs.Any(c => c.Good == g) && !VehicleDef.IsVehicle(g)) { long c0 = P.Credits; foreach (var x in Say(new CTrade("sell", g, n, true))) yield return x; Traded += P.Credits - c0; }
                foreach (var x in Say(new CTrade("fuel"))) yield return x; if (S.Hull < 90 || S.Faults.Count > 0) foreach (var x in Say(new CTrade("repair"))) yield return x;
                if (P.Bag.GetValueOrDefault("ration") < 3 && st.Stock.GetValueOrDefault("ration") > 0) foreach (var x in Say(new CTrade("buy", "ration", 4, false))) yield return x;
                if (P.Bag.GetValueOrDefault("water") < 3 && st.Stock.GetValueOrDefault("water") > 0) foreach (var x in Say(new CTrade("buy", "water", 4, false))) yield return x;
                var loan = P.Loan; if (loan.Debt > 0 && (loan.NextDue - W.Now < 8 * 3600 || loan.Arrears > 0) && P.Credits >= loan.Payment + 300) foreach (var x in Say(new CTrade("pay", "", loan.Payment))) yield return x;
                if (P.Loan.Debt > 0 && P.Credits > 20000) foreach (var x in Say(new CTrade("pay", "", P.Credits - 8000))) yield return x;   // spare money goes on the debt
                foreach (var x in Ground()) yield return x; if (P.Dead || S.Destroyed) yield break;   // work on the ground, by rover, bike or hauler
                foreach (var x in Abroad()) yield return x; if (P.Dead || S.Destroyed) yield break;   // now and then a run to the next star and back
                if (S.Dock != DockState.Docked) { var near = Stops.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!; Bad("after the ground work, not docked: trying " + near.Id); foreach (var x in Fly(near.Id, r => ok = r)) yield return x; if (!ok) yield break; continue; }
                st = St(Here); if (S.Fuel < S.FuelMax - 1) foreach (var x in Say(new CTrade("fuel"))) yield return x;   /* the set-down and the hop back burn fuel too */
                // hauls from here, best pay per bulk first
                foreach (var c in st.Board.Where(c => c.Kind == "haul" && c.Faction == "" && !c.Abroad && c.To != Here && Go(c.To) && !Saving).OrderByDescending(c => c.Pay / Math.Max(1, Items.Get(c.Good).Bulk * c.Qty)).ToList()) if (P.Jobs.Count < 5 && S.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty <= S.HoldMax) foreach (var x in Say(new CTrade("accept", c.Id))) yield return x;
                // supply work. Buying the goods at the counter that wants them must not work.
                if (st.Board.FirstOrDefault(c => c.Kind == "supply" && c.Faction == "" && c.To == Here && st.Stock.GetValueOrDefault(c.Good) >= 1) is { } sc) { int had = S.Cargo.GetValueOrDefault(sc.Good); foreach (var x in Say(new CTrade("buy", sc.Good, 1, true))) yield return x; if (S.Cargo.GetValueOrDefault(sc.Good) > had) Bad($"{Here} sold {sc.Good} while asking to be supplied with it"); }
                foreach (var c in st.Board.Where(c => c.Kind == "supply" && c.Faction == "" && !c.Abroad && Go(c.To) && !Saving && Stops.Any(o => o.Id != Here && o.Stock.GetValueOrDefault(c.Good) >= c.Qty * 2)).ToList()) if (P.Jobs.Count < 5) foreach (var x in Say(new CTrade("accept", c.Id))) yield return x;
                foreach (var c in P.Jobs.Where(c => c.Kind == "supply" && c.To != Here).ToList()) { int need = c.Qty - S.Cargo.GetValueOrDefault(c.Good) - P.Bag.GetValueOrDefault(c.Good); if (need > 0 && st.Stock.GetValueOrDefault(c.Good) >= need && Room(c.Good) >= need) { long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", c.Good, need, true))) yield return x; Supplied += c0 - P.Credits; } }
                bool Ready(Contract c) => c.Kind != "supply" || S.Cargo.GetValueOrDefault(c.Good) + P.Bag.GetValueOrDefault(c.Good) >= c.Qty;
                // where to: a contract that can be finished, then a place that sells what a supply job needs, else wherever the best trade goes
                string? dest = P.Jobs.Where(c => c.To != Here && Ready(c) && !c.Abroad).OrderBy(c => c.Expires).FirstOrDefault()?.To ?? P.Jobs.Where(c => !Ready(c) && !c.Abroad).Select(c => Stops.Where(o => o.Id != c.To && o.Stock.GetValueOrDefault(c.Good) >= c.Qty).OrderBy(o => o.BuyCost(c.Good, c.Qty)).FirstOrDefault()?.Id).FirstOrDefault(x => x != null && x != Here);
                int Can(string g) => Math.Min(Math.Min((int)st.Stock[g], Room(g)), st.Afford(g, 999, Math.Max(0, P.Credits - P.Loan.Payment - (P.Loan.Debt > 0 ? 0 : 5000)))   /* once free of the loan, fuel money kept back */); string? good = null, to = dest; double best = 0;
                foreach (var o in Stops) if (o.Id != Here && (dest == null || o.Id == dest))
                    foreach (var g in st.Stock.Keys) { if (st.Stock[g] < 1 || o.Bid(g) <= 0 || !Items.Get(g).Freight || P.Jobs.Any(c => c.Good == g)) continue; int n = Can(g); if (n < 1) continue; double gain = o.SellValue(g, n) - st.BuyCost(g, n); if (gain > best) { best = gain; good = g; to = o.Id; } }
                dest = to ?? Stops.Where(o => o.Id != Here).ElementAt(Trips % (Stops.Count - 1)).Id;   // nothing worth carrying: go and look somewhere else
                if (good == null && CampWanted() is { } cw) dest = cw;   /* flush and free: a camp, for work on the ground */
                if (good != null && best > 200) { int n = Can(good); long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", good, n, true))) yield return x; Traded += P.Credits - c0; }
                Check(); Between = true; foreach (var x in Fly(dest, r => ok = r)) yield return x; Between = false;
                if (!ok) { if (P.Dead || S.Destroyed) yield break; var near = Stops.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!; Bad("trying the nearest station instead: " + near.Id); foreach (var x in Fly(near.Id, r => ok = r)) yield return x; if (!ok) yield break; }
            }
        }
        /// <summary>Launch, if docked, then the docking autopilot all the way in, asking again when it gives up, as a person would.</summary>
        IEnumerable<bool> Fly(string to, Action<bool> done)
        {
            if (S.Dock == DockState.Docked)
            {
                W.Submit(_id, new CShip("launch")); for (int i = 0; i < 60 * 90 && S.Dock != DockState.Free; i++) yield return true;
                if (S.Dock != DockState.Free) { Bad($"never got off the pad at {_at}: {S.Dock} held {S.Held} venting {S.Venting} {string.Join(" | ", S.Log.TakeLast(3))}"); done(false); yield break; }
            }
            W.Submit(_id, new CShip("target", 0, to)); W.Submit(_id, new CShip("auto", 2)); double t = 0, waited = 0; int engaged = 0; var was = S.Super;
            while (t < 2400 && !(S.Dock == DockState.Docked && S.DockedAt == to && S.BayP >= 1) && !P.Dead && !S.Destroyed)
            {
                for (int i = 0; i < 60; i++) yield return true; t++; var s = S; if (s.Super == Sc.On && was != Sc.On) engaged++; was = s.Super; if (s.Queued != "") waited++;
                if (s.Dock == DockState.Free && s.Autopilot == 0 && s.Super != Sc.On && !Stopped) { W.Submit(_id, new CShip("target", 0, to)); W.Submit(_id, new CShip("auto", 2)); }
            }
            Flying += t; Trips++; Longest = Math.Max(Longest, t); Queued += waited;
            if (engaged > 3) Bad($"{_at} to {to}: supercruise engaged {engaged} times");
            if (P.Dead || S.Destroyed) { Bad($"{_at} to {to}: {(P.Dead ? "died, " + P.Cause : "ship destroyed")}"); done(false); yield break; }
            if (!(S.Dock == DockState.Docked && S.DockedAt == to)) { Stuck++; var s = S; Bad($"{_at} to {to}: not docked after {t:0} s: {s.Dock} ap {s.Autopilot} '{s.ApNote}' super {s.Super} fuel {s.Fuel:0} queue '{s.Queued}' bay {s.Bay} {string.Join(" | ", s.Log.TakeLast(3))}"); done(false); yield break; }
            _at = to; Visits[to] = Visits.GetValueOrDefault(to) + 1; done(true);
        }
        /// <summary>Things that must always hold.</summary>
        public void Check()
        {
            var p = P; var s = S; var w = W;
            if (p.Credits < 0) Bad($"credits {p.Credits}"); if (double.IsNaN(p.Loan.Debt) || p.Loan.Debt < 0) Bad($"debt {p.Loan.Debt}");
            if (s.CargoBulk() > s.HoldMax + 1e-6) Bad($"hold over full: {s.CargoBulk():0.0} of {s.HoldMax}"); foreach (var (g, n) in s.Cargo) if (n < 0) Bad($"negative cargo {g} {n}"); foreach (var (g, n) in p.Bag) if (n < 0) Bad($"negative pack {g} {n}");
            if (double.IsNaN(s.Pos.X) || double.IsNaN(s.Vel.X)) Bad("ship position is NaN"); if (s.Fuel < 0 || s.Fuel > s.FuelMax + 0.01) Bad($"fuel {s.Fuel} of {s.FuelMax}");
            foreach (var st in w.Systems.Values.SelectMany(x => x.Econ.Stations)) foreach (var (g, n) in st.Stock) if (n < 0 || double.IsNaN(n)) _bad($"{st.Id} stock {g} {n}");
            if (_debt >= 0 && p.Loan.Debt > _debt + 1) Bad($"debt rose {p.Loan.Debt - _debt:0}: {string.Join(" | ", _said.TakeLast(3))}"); _debt = p.Loan.Debt;
            if (p.Food < 10 || p.Water < 10) Bad($"hungry or thirsty: food {p.Food:0} water {p.Water:0}");
            CheckGround();
        }
    }

    /// <summary>A dedicated server stops and starts again at any moment of a second player's trip: docked, venting, launching, flying, in supercruise, queued, settling, lowering, pumping up.
    /// Each time they come back after a while away, they must be alive and breathing two minutes later, and if they are aboard a ship in space, able to sit down and fly in.</summary>
    public static List<string> Restarts(ulong seed = 7, double every = 12)
    {
        var bad = new List<string>(); var w = World.Create(seed, "Host", false); var q = w.Join("Pal"); w.Connect(q, true); string id = q.Id;
        var host = new Bot(() => w, w.Players[0].Id, x => { }); var pal = new Bot(() => w, id, x => bad.Add("setup: " + x));
        var shots = new List<(string json, string state)>(); var play = pal.Play().GetEnumerator(); var hp = host.Play().GetEnumerator(); double next = 0;
        Ship S(World v) => v.Ships.First(x => x.Owner == id && !x.Destroyed);
        while (w.Now < 2400 && bad.Count == 0)
        {
            pal.Feed(); play.MoveNext(); hp.MoveNext(); w.Tick(); w.Events.Clear();
            if (w.Now >= next && w.Now > 200) { next = w.Now + every; var s = S(w); shots.Add((w.Save(), $"t {w.Now:0} {s.Dock} venting {s.Venting} bayP {s.BayP:0.00} tube {s.Tube:0.00} super {s.Super} ap {s.Autopilot} '{s.ApNote}' queue '{s.Queued}' seated {w.Who(id)!.Seated}")); }
        }
        foreach (var (json, state) in shots)
        {
            var v = World.Load(json, false); var p = v.Who(id)!; for (int i = 0; i < 60 * 30; i++) v.Tick();   // the server comes back up; they are a while reconnecting
            v.Connect(p, true); for (int i = 0; i < 60 * 120; i++) { v.Tick(); if (p.Dead) break; } v.Events.Clear();
            if (p.Dead) { bad.Add($"{state}: died after reconnecting: {p.Cause}"); continue; }
            if (p.Oxygen < 90) { bad.Add($"{state}: short of breath after reconnecting: oxygen {p.Oxygen:0} env {p.Env:0.00} frame {p.Frame}"); continue; }
            var s = S(v); if (s.Dock != DockState.Free || p.Frame != s.Id) continue;
            // aboard, adrift where the server stopped: sit, and ask for the dock again
            var f = s.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); p.Vel = D3.Zero; var d = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(d.X, 0, d.Z), D3.Up); p.Pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z));
            v.Submit(id, new CInput(new() { Use = true })); for (int i = 0; i < 6; i++) v.Tick(); v.Submit(id, new CInput(default)); for (int i = 0; i < 30; i++) v.Tick();
            if (!p.Seated) { bad.Add($"{state}: could not sit down again"); continue; }
            string to = s.Target != "" && v.Econ.Stations.Any(x => x.Id == s.Target) ? s.Target : v.Econ.Stations[1].Id; v.Submit(id, new CShip("target", 0, to)); v.Submit(id, new CShip("auto", 2));
            double t = 0; while (t < 1500 && !(s.Dock == DockState.Docked && s.DockedAt == to && s.BayP >= 1) && !p.Dead) { for (int i = 0; i < 60; i++) v.Tick(); v.Events.Clear(); t++; if (s.Dock == DockState.Free && s.Autopilot == 0 && s.Super != Sc.On) { v.Submit(id, new CShip("target", 0, to)); v.Submit(id, new CShip("auto", 2)); } }
            if (!(s.Dock == DockState.Docked && s.DockedAt == to)) bad.Add($"{state}: flying on after reconnecting, not docked at {to} after {t:0} s: {s.Dock} '{s.ApNote}' {(p.Dead ? p.Cause : "")}, target was {s.Target}, {(v.SiteNow[to].pos - s.Pos).Length / 1000:0} km off");
        }
        if (shots.Count < 1800 / every) bad.Add($"only {shots.Count} moments to restart at");
        Console.WriteLine($"  restarted at {shots.Count} moments: " + string.Join(", ", shots.GroupBy(x => string.Join(" ", x.state.Split(' ').Skip(2).Take(3)) + (x.state.Contains("super On") ? " super" : "") + (x.state.Contains("seated True") ? "" : " standing")).Select(g => $"{g.Key} x{g.Count()}")));
        return bad;
    }

    /// <summary>A saved moment from a career run, played on for a while with every pilot back in their seat and their autopilot asked again for where it was going. Reports every knock. Seconds, not minutes, to try a change against.</summary>
    public static int Replay(string file, double secs)
    {
        var w = World.Load(File.ReadAllText(file)); foreach (var p in w.Players) w.Connect(p, true); int knocks = 0;
        var aims = w.Players.Select(p => (p, s: w.Ships.First(x => x.Owner == p.Id && !x.Destroyed))).Where(x => x.s.Dock == DockState.Free && x.p.Frame == x.s.Id).ToList();
        foreach (var (p, s) in aims) { var f = s.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); p.Vel = D3.Zero; var d = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(d.X, 0, d.Z), D3.Up); p.Pitch = Math.Atan2(d.Y, Math.Sqrt(d.X * d.X + d.Z * d.Z)); w.Submit(p.Id, new CInput(new() { Use = true })); }
        for (int i = 0; i < 6; i++) w.Tick(); foreach (var (p, s) in aims) w.Submit(p.Id, new CInput(default)); for (int i = 0; i < 30; i++) w.Tick();
        foreach (var (p, s) in aims) if (s.Target != "") { w.Submit(p.Id, new CShip("target", 0, s.Target)); w.Submit(p.Id, new CShip("auto", 2)); }
        var hull = w.Ships.ToDictionary(s => s.Id, s => s.Hull);
        for (int i = 0; i < secs * 60; i++)
        {
            w.Tick(); foreach (var e in w.Events) if (e.Kind == "crash") { var s = w.Ships.First(x => x.Id == e.Who); knocks++; Console.WriteLine($"  t+{i / 60.0:0.0} s  {s.Name} {s.Id}  hull {hull[s.Id]:0} to {s.Hull:0}  '{s.ApNote}'  {s.Faults.LastOrDefault()?.Cause}"); } w.Events.Clear();
            foreach (var s in w.Ships) hull[s.Id] = s.Hull;
        }
        Console.WriteLine($"{knocks} knocks in {secs} s"); foreach (var (p, s) in aims) Console.WriteLine($"  {p.Name}: {s.Dock} at '{s.DockedAt}' '{s.ApNote}'"); return knocks == 0 ? 0 : 1;
    }

    /// <summary>Prices may move, but not run off to the edges and stay there.</summary>
    static void Prices(World w, Dictionary<string, Dictionary<string, double>> start, Action<string> bad)
    {
        var top = new List<string>(); var low = new List<string>(); int all = 0;
        foreach (var st in Books(w).Stations) foreach (var (g, m0) in start[st.Id]) { all++; double m = st.Mid(g), basep = Items.Get(g).Price; if (m >= basep * 3.15) top.Add($"{st.Id[5..]} {g}"); else if (m <= basep * 0.41) low.Add($"{st.Id[5..]} {g}"); }
        if (top.Count > all / 10) bad($"{top.Count} of {all} prices at the ceiling: {string.Join(", ", top.Take(12))}"); if (low.Count > all / 10) bad($"{low.Count} of {all} prices at the floor: {string.Join(", ", low.Take(12))}");
    }
}
