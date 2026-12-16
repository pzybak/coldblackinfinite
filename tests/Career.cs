using System.Diagnostics; using ColdBlack.Sim;

/// <summary>Players who mean business, for days on end: they dock, sell, take contracts, trade where the margin is, keep fed and fuelled, pay the loan, and fly the docking autopilot between stations. Everything goes through the commands a person's client sends.
/// It watches what a short test cannot: trips that never end, prices that run away, money from nowhere, saves that do not come back the same, a world that slows down or fills up; and with several of them, ships competing for the same bays, queues and contract boards.
/// `dotnet run -c Release --project tests --career DAYS [SEED] [BOTS]`</summary>
static class Career
{
    public static int Run(double days, ulong seed, int count = 1)
    {
        var w = World.Create(seed, "Bot1", false); for (int i = 2; i <= count; i++) w.Join("Bot" + i).Online = true; var issues = new List<string>(); var sw = Stopwatch.StartNew();
        string Day() => $"day {w.Now / 86400:0.00}"; void Bad(string x) { var line = $"{Day()}: {x}"; if (issues.Count < 400) issues.Add(line); Console.WriteLine("  ISSUE " + line); }
        var bots = w.Players.Select(p => new Bot(() => w, p.Id, Bad)).ToList(); var startPrices = w.Econ.Stations.ToDictionary(x => x.Id, x => Items.List.Where(i => x.Target.ContainsKey(i.Id)).ToDictionary(i => i.Id, i => x.Mid(i.Id)));
        var runs = bots.Select(b => b.Play().GetEnumerator()).ToList(); var live = runs.Select(_ => true).ToList(); int day = -1;
        while (w.Now < days * 86400 && live.Any(x => x))
        {
            for (int i = 0; i < runs.Count; i++) if (live[i]) { bots[i].Feed(); live[i] = runs[i].MoveNext(); }
            w.Tick();
            if ((int)(w.Now / 86400) != day && bots.All(b => b.Between))   // once a day, with nobody in the middle of a stop: the summary, the save, the economy
            {
                day = (int)(w.Now / 86400); var json = w.Save(); var back = World.Load(json); if (back.Save() != json) Bad("save does not round-trip"); else w = back;   // carry on from the loaded copy, as after a restart
                foreach (var b in bots) b.Check(); Prices(w, startPrices, Bad); var rate = w.Now / sw.Elapsed.TotalSeconds;
                Console.WriteLine($"  {Day()}  save {json.Length / 1024} KB  events {w.Events.Count}  ships {w.Ships.Count}  drops {w.Drops.Count}  traders {w.Econ.Traders.Count}  {rate:0}x real time"); foreach (var b in bots) Console.WriteLine("    " + b.Line());
            }
        }
        Console.WriteLine($"\n  {Day()}, {sw.Elapsed.TotalMinutes:0.0} min"); foreach (var b in bots) Console.WriteLine("    " + b.Line() + "\n      visits: " + string.Join(", ", b.Visits.Select(v => $"{w.Site(v.Key)?.Name} {v.Value}")));
        Console.WriteLine($"  {issues.Count} issues"); foreach (var g in issues.GroupBy(i => i[(i.IndexOf(':') + 2)..].Split(':')[0]).OrderByDescending(g => g.Count()).Take(30)) Console.WriteLine($"    {g.Count(),4} x {g.First()}");
        return issues.Count == 0 ? 0 : 1;
    }

    /// <summary>One player. <see cref="Play"/> yields once for every tick it waits through, so several can share a world.</summary>
    sealed class Bot
    {
        readonly Func<World> _w; readonly string _id; readonly Action<string> _bad; public Bot(Func<World> w, string id, Action<string> bad) { _w = w; _id = id; _bad = bad; }
        World W => _w(); Player P => W.Players.First(x => x.Id == _id); Ship S => W.Ships.First(x => x.Owner == _id && !x.Destroyed);
        public int Trips, Stuck, Jobs, Waits; public long Supplied, Earned, Traded; public double Flying, Longest, Queued; public bool Between; string _at = ""; public readonly Dictionary<string, int> Visits = new();
        void Bad(string x) => _bad($"{P.Name}: {x}");
        public void Feed() { var p = P; if (p.Food < 30 && p.Bag.GetValueOrDefault("ration") > 0) W.Submit(_id, new CItem("use", "ration")); if (p.Water < 30 && p.Bag.GetValueOrDefault("water") > 0) W.Submit(_id, new CItem("use", "water")); }
        public string Line() => $"{P.Name,-5} credits {P.Credits,7}  debt {P.Loan.Debt,6:0}  missed {P.Loan.Missed}  trips {Trips,4}  mean {(Trips > 0 ? Flying / Trips : 0),4:0} s  longest {Longest,5:0} s  waited for a bay {Queued,5:0} s  jobs {Jobs,3} ({Earned} cr, goods {Supplied})  trade {Traded}  stuck {Stuck}";
        IEnumerable<bool> Wait(double sec) { for (int i = 0; i < sec * 60; i++) yield return true; }
        IEnumerable<bool> Say(Cmd c) { W.Submit(_id, c); yield return true; }
        string Here => S.DockedAt; int Room(string g) => (int)Math.Floor((Ship.HoldMax - S.CargoBulk()) / Items.Get(g).Bulk); StationState St(string id) => W.Econ.St(id);

        public IEnumerable<bool> Play()
        {
            // the opening, as the first hour leaves it: heater on its own circuit, gravity, the leak patched, the hold's valve open, in the pilot seat
            { var s = S; s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var f in s.Faults.ToList()) s.Repair(f); foreach (var r in s.Rooms) r.Valve = 1; } foreach (var x in Wait(3)) yield return x;
            { var p = P; var f = S.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); var v = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); W.Submit(_id, new CInput(new() { Use = true })); }
            foreach (var x in Wait(0.1)) yield return x; W.Submit(_id, new CInput(default)); foreach (var x in Wait(0.5)) yield return x; if (!P.Seated) { Bad("could not sit down"); yield break; }
            bool ok = false; foreach (var x in Fly(W.Econ.Stations[0].Id, r => ok = r)) yield return x; if (!ok) yield break;
            while (!P.Dead)
            {
                var st = St(Here);
                foreach (var c in P.Jobs.Where(c => c.To == Here).ToList()) { int pay = c.Pay; foreach (var x in Say(new CTrade("deliver", c.Id))) yield return x; if (!P.Jobs.Contains(c)) { Jobs++; Earned += pay; } }
                foreach (var (g, n) in S.Cargo.ToList()) if (n > 0 && st.Bid(g) > 0 && !P.Jobs.Any(c => c.Good == g)) { long c0 = P.Credits; foreach (var x in Say(new CTrade("sell", g, n, true))) yield return x; Traded += P.Credits - c0; }
                foreach (var x in Say(new CTrade("fuel"))) yield return x; if (S.Hull < 90 || S.Faults.Count > 0) foreach (var x in Say(new CTrade("repair"))) yield return x;
                if (P.Bag.GetValueOrDefault("ration") < 3 && st.Stock.GetValueOrDefault("ration") > 0) foreach (var x in Say(new CTrade("buy", "ration", 4, false))) yield return x;
                if (P.Bag.GetValueOrDefault("water") < 3 && st.Stock.GetValueOrDefault("water") > 0) foreach (var x in Say(new CTrade("buy", "water", 4, false))) yield return x;
                var loan = P.Loan; if (loan.Debt > 0 && (loan.NextDue - W.Now < 8 * 3600 || loan.Arrears > 0) && P.Credits >= loan.Payment + 300) foreach (var x in Say(new CTrade("pay", "", loan.Payment))) yield return x;
                if (P.Loan.Debt > 0 && P.Credits > 20000) foreach (var x in Say(new CTrade("pay", "", P.Credits - 8000))) yield return x;   // spare money goes on the debt
                // hauls from here, best pay per bulk first
                foreach (var c in st.Board.Where(c => c.Kind == "haul" && c.To != Here).OrderByDescending(c => c.Pay / Math.Max(1, Items.Get(c.Good).Bulk * c.Qty)).ToList()) if (P.Jobs.Count < 5 && S.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty <= Ship.HoldMax) foreach (var x in Say(new CTrade("accept", c.Id))) yield return x;
                // supply work. Buying the goods at the counter that wants them must not work.
                if (st.Board.FirstOrDefault(c => c.Kind == "supply" && st.Stock.GetValueOrDefault(c.Good) >= 1) is { } sc) { int had = S.Cargo.GetValueOrDefault(sc.Good); foreach (var x in Say(new CTrade("buy", sc.Good, 1, true))) yield return x; if (S.Cargo.GetValueOrDefault(sc.Good) > had) Bad($"{Here} sold {sc.Good} while asking to be supplied with it"); }
                foreach (var c in st.Board.Where(c => c.Kind == "supply" && W.Econ.Stations.Any(o => o.Id != Here && o.Stock.GetValueOrDefault(c.Good) >= c.Qty * 2)).ToList()) if (P.Jobs.Count < 5) foreach (var x in Say(new CTrade("accept", c.Id))) yield return x;
                foreach (var c in P.Jobs.Where(c => c.Kind == "supply" && c.To != Here).ToList()) { int need = c.Qty - S.Cargo.GetValueOrDefault(c.Good) - P.Bag.GetValueOrDefault(c.Good); if (need > 0 && st.Stock.GetValueOrDefault(c.Good) >= need && Room(c.Good) >= need) { long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", c.Good, need, true))) yield return x; Supplied += c0 - P.Credits; } }
                bool Ready(Contract c) => c.Kind != "supply" || S.Cargo.GetValueOrDefault(c.Good) + P.Bag.GetValueOrDefault(c.Good) >= c.Qty;
                // where to: a contract that can be finished, then a place that sells what a supply job needs, else wherever the best trade goes
                string? dest = P.Jobs.Where(c => c.To != Here && Ready(c)).OrderBy(c => c.Expires).FirstOrDefault()?.To ?? P.Jobs.Where(c => !Ready(c)).Select(c => W.Econ.Stations.Where(o => o.Id != c.To && o.Stock.GetValueOrDefault(c.Good) >= c.Qty).OrderBy(o => o.BuyCost(c.Good, c.Qty)).FirstOrDefault()?.Id).FirstOrDefault(x => x != null && x != Here);
                int Can(string g) => Math.Min(Math.Min((int)st.Stock[g], Room(g)), st.Afford(g, 999, Math.Max(0, P.Credits - P.Loan.Payment))); string? good = null, to = dest; double best = 0;
                foreach (var o in W.Econ.Stations) if (o.Id != Here && (dest == null || o.Id == dest))
                    foreach (var g in st.Stock.Keys) { if (st.Stock[g] < 1 || o.Bid(g) <= 0 || !Items.Get(g).Freight || P.Jobs.Any(c => c.Good == g)) continue; int n = Can(g); if (n < 1) continue; double gain = o.SellValue(g, n) - st.BuyCost(g, n); if (gain > best) { best = gain; good = g; to = o.Id; } }
                dest = to ?? W.Econ.Stations.Where(o => o.Id != Here).ElementAt(Trips % (W.Econ.Stations.Count - 1)).Id;   // nothing worth carrying: go and look somewhere else
                if (good != null && best > 200) { int n = Can(good); long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", good, n, true))) yield return x; Traded += P.Credits - c0; }
                Check(); Between = true; yield return true; Between = false;
                foreach (var x in Fly(dest, r => ok = r)) yield return x;
                if (!ok) { if (P.Dead || S.Destroyed) yield break; var near = W.Econ.Stations.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!; Bad("trying the nearest station instead: " + near.Id); foreach (var x in Fly(near.Id, r => ok = r)) yield return x; if (!ok) yield break; }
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
                if (s.Dock == DockState.Free && s.Autopilot == 0 && s.Super != Sc.On) { W.Submit(_id, new CShip("target", 0, to)); W.Submit(_id, new CShip("auto", 2)); }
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
            if (s.CargoBulk() > Ship.HoldMax + 1e-6) Bad($"hold over full: {s.CargoBulk():0.0} of {Ship.HoldMax}"); foreach (var (g, n) in s.Cargo) if (n < 0) Bad($"negative cargo {g} {n}"); foreach (var (g, n) in p.Bag) if (n < 0) Bad($"negative pack {g} {n}");
            if (double.IsNaN(s.Pos.X) || double.IsNaN(s.Vel.X)) Bad("ship position is NaN"); if (s.Fuel < 0 || s.Fuel > 100.01) Bad($"fuel {s.Fuel}");
            foreach (var st in w.Econ.Stations) foreach (var (g, n) in st.Stock) if (n < 0 || double.IsNaN(n)) _bad($"{st.Id} stock {g} {n}");
            foreach (var st in w.Econ.Stations) if (st.Board.Count == 0) _bad($"{st.Id} has no contracts");
            if (p.Food < 10 || p.Water < 10) Bad($"hungry or thirsty: food {p.Food:0} water {p.Water:0}");
        }
    }

    /// <summary>Prices may move, but not run off to the edges and stay there.</summary>
    static void Prices(World w, Dictionary<string, Dictionary<string, double>> start, Action<string> bad)
    {
        var top = new List<string>(); var low = new List<string>(); int all = 0;
        foreach (var st in w.Econ.Stations) foreach (var (g, m0) in start[st.Id]) { all++; double m = st.Mid(g), basep = Items.Get(g).Price; if (m >= basep * 3.15) top.Add($"{st.Id[5..]} {g}"); else if (m <= basep * 0.41) low.Add($"{st.Id[5..]} {g}"); }
        if (top.Count > all / 10) bad($"{top.Count} of {all} prices at the ceiling: {string.Join(", ", top.Take(12))}"); if (low.Count > all / 10) bad($"{low.Count} of {all} prices at the floor: {string.Join(", ", low.Take(12))}");
    }
}
