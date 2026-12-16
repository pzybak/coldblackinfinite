using System.Diagnostics; using ColdBlack.Sim;

/// <summary>A player who means business, for days on end: docks, sells, takes contracts, trades where the margin is, keeps fed and fuelled, pays the loan, and flies the autopilot between stations. Everything goes through the commands a person's client sends.
/// It watches what a short test cannot: trips that never end, prices that run away, money from nowhere, saves that do not come back the same, a world that slows down or fills up.
/// `dotnet run -c Release --project tests --career DAYS [SEED]`</summary>
static class Career
{
    public static int Run(double days, ulong seed)
    {
        var w = World.Create(seed, "Bot", false); var p = w.Players[0]; var s = w.Ships[0]; var issues = new List<string>(); var sw = Stopwatch.StartNew();
        string Day() => $"day {w.Now / 86400:0.00}"; void Bad(string x) { var line = $"{Day()}: {x}"; if (issues.Count < 400) issues.Add(line); Console.WriteLine("  ISSUE " + line); }
        void Tick(double sec) { for (int i = 0; i < sec * 60; i++) { if (p.Food < 30) Use("ration"); if (p.Water < 30) Use("water"); w.Tick(); } }
        void Use(string id) { if (p.Bag.GetValueOrDefault(id) > 0) w.Submit(p.Id, new CItem("use", id)); }
        void Say(CTrade t) { w.Submit(p.Id, t); w.Tick(); }

        // the opening, as the first hour leaves it: heater on its own circuit, gravity, the leak patched, the hold's valve open, in the pilot seat
        s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var f in s.Faults.ToList()) s.Repair(f); foreach (var r in s.Rooms) r.Valve = 1; Tick(3);
        { var f = s.Def.Fix("seat"); p.Pos = new(0.8, 0.05, -6.8); var v = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); w.Submit(p.Id, new CInput(new() { Use = true })); Tick(0.1); w.Submit(p.Id, new CInput(default)); Tick(0.5); } if (!p.Seated) { Bad("could not sit down"); return 1; }

        int trips = 0, stuck = 0, jobsDone = 0; long supplied = 0; double flying = 0, longest = 0; long earnedJobs = 0, traded = 0; var tripTimes = new List<double>(); string at = "";
        var visits = new Dictionary<string, int>(); var startPrices = w.Econ.Stations.ToDictionary(x => x.Id, x => Items.List.Where(i => x.Target.ContainsKey(i.Id)).ToDictionary(i => i.Id, i => x.Mid(i.Id)));
        int day = -1; long lastCredits = p.Credits; double lastDebt = p.Loan.Debt;

        bool Fly(string to)
        {
            // launch, if docked, then the docking autopilot all the way in
            if (s.Dock == DockState.Docked) { w.Submit(p.Id, new CShip("launch")); for (int i = 0; i < 60 * 60 && s.Dock != DockState.Free; i++) Tick(1 / 60.0); if (s.Dock != DockState.Free) { Bad($"never got off the pad at {at}: {s.Dock} {s.ApNote} {string.Join(" | ", s.Log.TakeLast(3))}"); return false; } }
            w.Submit(p.Id, new CShip("target", 0, to)); w.Submit(p.Id, new CShip("auto", 2)); double t = 0; int engaged = 0; var was = s.Super;
            while (t < 1800 && !(s.Dock == DockState.Docked && s.DockedAt == to && s.BayP >= 1) && !p.Dead && !s.Destroyed)
            {
                Tick(1); t++; if (s.Super == Sc.On && was != Sc.On) engaged++; was = s.Super;
                if (s.Dock == DockState.Free && s.Autopilot == 0 && s.Super != Sc.On) { w.Submit(p.Id, new CShip("target", 0, to)); w.Submit(p.Id, new CShip("auto", 2)); }   // a person would ask again
            }
            flying += t; trips++; tripTimes.Add(t); longest = Math.Max(longest, t);
            if (engaged > 3) Bad($"{at} to {to}: supercruise engaged {engaged} times");
            if (p.Dead || s.Destroyed) { Bad($"{at} to {to}: {(p.Dead ? "died, " + p.Cause : "ship destroyed")}"); return false; }
            if (!(s.Dock == DockState.Docked && s.DockedAt == to)) { stuck++; Bad($"{at} to {to}: not docked after {t:0} s: {s.Dock} ap {s.Autopilot} '{s.ApNote}' super {s.Super} fuel {s.Fuel:0} queue {s.Queued} {string.Join(" | ", s.Log.TakeLast(3))}"); return false; }
            at = to; visits[to] = visits.GetValueOrDefault(to) + 1; return true;
        }
        string Here() => s.DockedAt;
        int Room(string g) => (int)Math.Floor((Ship.HoldMax - s.CargoBulk()) / Items.Get(g).Bulk);
        StationState St(string id) => w.Econ.St(id);

        // it starts beside the first station
        if (!Fly(w.Econ.Stations[0].Id)) return Report(); at = Here();
        while (w.Now < days * 86400 && !p.Dead)
        {
            var st = St(Here()); long before = p.Credits;
            // contracts due here
            foreach (var c in p.Jobs.Where(c => c.To == Here()).ToList()) { int pay = c.Pay; Say(new CTrade("deliver", c.Id)); if (!p.Jobs.Contains(c)) { jobsDone++; earnedJobs += pay; } }
            // sell what is not someone else's
            foreach (var (g, n) in s.Cargo.ToList()) if (n > 0 && st.Bid(g) > 0 && !p.Jobs.Any(c => c.Good == g)) { long c0 = p.Credits; Say(new CTrade("sell", g, n, true)); traded += p.Credits - c0; }
            // fuel, repairs, food and water, the loan
            Say(new CTrade("fuel")); if (s.Hull < 90 || s.Faults.Count > 0) Say(new CTrade("repair"));
            if (p.Bag.GetValueOrDefault("ration") < 3 && st.Stock.GetValueOrDefault("ration") > 0) Say(new CTrade("buy", "ration", 4, false)); if (p.Bag.GetValueOrDefault("water") < 3 && st.Stock.GetValueOrDefault("water") > 0) Say(new CTrade("buy", "water", 4, false));
            if (p.Loan.Debt > 0 && (p.Loan.NextDue - w.Now < 8 * 3600 || p.Loan.Arrears > 0) && p.Credits >= p.Loan.Payment + 300) Say(new CTrade("pay", "", p.Loan.Payment));
            if (p.Loan.Debt > 0 && p.Credits > 20000) Say(new CTrade("pay", "", p.Credits - 8000));   // spare money goes on the debt
            // hauls from here, best pay per bulk first
            foreach (var c in st.Board.Where(c => c.Kind == "haul" && c.To != Here() && St(c.To) != null).OrderByDescending(c => c.Pay / Math.Max(1, Items.Get(c.Good).Bulk * c.Qty)).ToList()) if (p.Jobs.Count < 5 && s.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty <= Ship.HoldMax) Say(new CTrade("accept", c.Id));
            // supply work: a station short of something pays to have it brought. Buying it at its own counter must not pay.
            if (st.Board.FirstOrDefault(c => c.Kind == "supply" && st.Stock.GetValueOrDefault(c.Good) >= 1) is { } sc) { int had = s.Cargo.GetValueOrDefault(sc.Good); Say(new CTrade("buy", sc.Good, 1, true)); if (s.Cargo.GetValueOrDefault(sc.Good) > had) Bad($"{Here()} sold {sc.Good} while asking to be supplied with it"); }
            foreach (var c in st.Board.Where(c => c.Kind == "supply" && w.Econ.Stations.Any(o => o.Id != Here() && o.Stock.GetValueOrDefault(c.Good) >= c.Qty * 2)).ToList()) if (p.Jobs.Count < 5) Say(new CTrade("accept", c.Id));
            foreach (var c in p.Jobs.Where(c => c.Kind == "supply" && c.To != Here()).ToList()) { int need = c.Qty - s.Cargo.GetValueOrDefault(c.Good) - p.Bag.GetValueOrDefault(c.Good); if (need > 0 && st.Stock.GetValueOrDefault(c.Good) >= need && Room(c.Good) >= need) { long c0 = p.Credits; Say(new CTrade("buy", c.Good, need, true)); supplied += c0 - p.Credits; } }
            bool Ready(Contract c) => c.Kind != "supply" || s.Cargo.GetValueOrDefault(c.Good) + p.Bag.GetValueOrDefault(c.Good) >= c.Qty;
            // where to: a contract that can be finished, then a place that sells what a supply job needs, else wherever the best trade goes
            string? dest = p.Jobs.Where(c => c.To != Here() && Ready(c)).OrderBy(c => c.Expires).FirstOrDefault()?.To ?? p.Jobs.Where(c => !Ready(c)).Select(c => w.Econ.Stations.Where(o => o.Id != c.To && o.Stock.GetValueOrDefault(c.Good) >= c.Qty).OrderBy(o => o.BuyCost(c.Good, c.Qty)).FirstOrDefault()?.Id).FirstOrDefault(x => x != null && x != Here()); string? good = null; double best = 0;
            int Can(string g) => Math.Min(Math.Min((int)st.Stock[g], Room(g)), st.Afford(g, 999, Math.Max(0, p.Credits - p.Loan.Payment)));
            string? to = dest; foreach (var o in w.Econ.Stations) if (o.Id != Here() && (dest == null || o.Id == dest))
                foreach (var g in st.Stock.Keys) { if (st.Stock[g] < 1 || o.Bid(g) <= 0 || !Items.Get(g).Freight || p.Jobs.Any(c => c.Good == g)) continue; int n = Can(g); if (n < 1) continue; double gain = o.SellValue(g, n) - st.BuyCost(g, n); if (gain > best) { best = gain; good = g; to = o.Id; } }
            dest = to ?? w.Econ.Stations.Where(o => o.Id != Here()).ElementAt(trips % (w.Econ.Stations.Count - 1)).Id;   // nothing worth carrying: go and look somewhere else
            if (good != null && best > 200) { int n = Can(good); long c0 = p.Credits; Say(new CTrade("buy", good, n, true)); traded += p.Credits - c0; }
            // the books for this stop, then go
            Check(w, p, s, Bad); if (!Fly(dest)) { if (p.Dead || s.Destroyed) break; var near = w.Econ.Stations.MinBy(o => (w.SiteNow[o.Id].pos - s.Pos).Length)!; Bad("trying the nearest station instead: " + near.Id); if (!Fly(near.Id)) break; }
            // once a day: the summary, the save, the economy
            if ((int)(w.Now / 86400) != day)
            {
                day = (int)(w.Now / 86400); var json = w.Save(); var back = World.Load(json); if (back.Save() != json) Bad("save does not round-trip"); else { w = back; p = w.Players[0]; s = w.Ships.First(x => x.Owner == p.Id && !x.Destroyed); }   // and carry on from the loaded copy, as after a restart
                Prices(w, startPrices, Bad); var rate = w.Now / sw.Elapsed.TotalSeconds;
                Console.WriteLine($"  {Day()}  credits {p.Credits,7}  debt {p.Loan.Debt,7:0}  missed {p.Loan.Missed}  trips {trips,4}  mean trip {(trips > 0 ? flying / trips : 0),5:0} s  longest {longest,5:0} s  jobs {jobsDone,3} ({earnedJobs} cr, goods for them {supplied})  trade {traded} cr  stuck {stuck}  events {w.Events.Count}  ships {w.Ships.Count}  drops {w.Drops.Count}  save {json.Length / 1024} KB  {rate:0}x real time");
                lastCredits = p.Credits; lastDebt = p.Loan.Debt;
            }
        }
        return Report();
        int Report()
        {
            Console.WriteLine($"\n  {Day()}: {trips} trips, {jobsDone} contracts ({earnedJobs} cr), trade net {traded} cr, credits {p.Credits}, debt {p.Loan.Debt:0}, {stuck} trips stuck, {sw.Elapsed.TotalMinutes:0.0} min");
            Console.WriteLine($"  visits: {string.Join(", ", visits.Select(v => $"{w.Site(v.Key)?.Name} {v.Value}"))}");
            Console.WriteLine($"  {issues.Count} issues"); foreach (var g in issues.GroupBy(i => i[(i.IndexOf(':') + 2)..].Split(':')[0]).OrderByDescending(g => g.Count()).Take(30)) Console.WriteLine($"    {g.Count(),4} x {g.First()}");
            return issues.Count == 0 ? 0 : 1;
        }
    }

    /// <summary>Things that must always hold.</summary>
    static void Check(World w, Player p, Ship s, Action<string> bad)
    {
        if (p.Credits < 0) bad($"credits {p.Credits}"); if (double.IsNaN(p.Loan.Debt) || p.Loan.Debt < 0) bad($"debt {p.Loan.Debt}");
        if (s.CargoBulk() > Ship.HoldMax + 1e-6) bad($"hold over full: {s.CargoBulk():0.0} of {Ship.HoldMax}"); foreach (var (g, n) in s.Cargo) if (n < 0) bad($"negative cargo {g} {n}"); foreach (var (g, n) in p.Bag) if (n < 0) bad($"negative pack {g} {n}");
        if (double.IsNaN(s.Pos.X) || double.IsNaN(s.Vel.X)) bad("ship position is NaN"); if (s.Fuel < 0 || s.Fuel > 100.01) bad($"fuel {s.Fuel}");
        foreach (var st in w.Econ.Stations) foreach (var (g, n) in st.Stock) if (n < 0 || double.IsNaN(n)) bad($"{st.Id} stock {g} {n}");
        foreach (var st in w.Econ.Stations) if (st.Board.Count == 0) bad($"{st.Id} has no contracts");
        if (p.Food < 10 || p.Water < 10) bad($"hungry or thirsty: food {p.Food:0} water {p.Water:0}");
    }
    /// <summary>Prices may move, but not run off to the edges and stay there.</summary>
    static void Prices(World w, Dictionary<string, Dictionary<string, double>> start, Action<string> bad)
    {
        var top = new List<string>(); var low = new List<string>(); int all = 0;
        foreach (var st in w.Econ.Stations) foreach (var (g, m0) in start[st.Id]) { all++; double m = st.Mid(g), basep = Items.Get(g).Price; if (m >= basep * 3.15) top.Add($"{st.Id[5..]} {g}"); else if (m <= basep * 0.41) low.Add($"{st.Id[5..]} {g}"); }
        if (top.Count > all / 10) bad($"{top.Count} of {all} prices at the ceiling: {string.Join(", ", top.Take(12))}"); if (low.Count > all / 10) bad($"{low.Count} of {all} prices at the floor: {string.Join(", ", low.Take(12))}");
    }
}
