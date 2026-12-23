using ColdBlack.Sim;

static partial class Career
{
    /// <summary>Home's books, whichever system the world is looking at between ticks.</summary>
    static Economy Books(World w) => w.Systems[StarSystem.Home].Econ;

    sealed partial class Bot
    {
        internal int _abroad = 6;
        /// <summary>Every dozen trips or so, a run to the next star: buy what sells better there, jump, dock, sell, buy what sells better at home, jump back and dock. Picks up the way home if a run broke off abroad.</summary>
        IEnumerable<bool> Abroad()
        {
            bool ok = false; if (Roams != 0) { if (Roams == 2) foreach (var x in Roam()) yield return x; yield break; }   /* the load test's players: stay in their own system, or wander from star to star */
            if (S.SysId == StarSystem.Home)
            {
                if (Trips < _abroad || Saving || P.Jobs.Count > 0 || S.Dock != DockState.Docked || P.Credits < 2000) yield break; _abroad = Trips + 12;
                var job = St(Here).Board.Where(c => c.Abroad && c.Kind is "haul" or "dispatch" && W.Closed(P, c) == null && Go(c.To) && (c.Kind != "haul" || Room(c.Good) >= c.Qty)).MaxBy(c => c.Pay);   /* work to the other star, if the board has any */
                if (job != null) { foreach (var x in Say(new CTrade("accept", job.Id))) yield return x; if (!P.Jobs.Contains(job)) { Bad($"could not take {job.Title}"); job = null; } else if (S.JumpDest != StarSystem.SystemOf(job.To)) Bad($"taking {job.Title} laid no jump course: '{S.JumpDest}'"); }
                var far = job != null ? W.StarOf(StarSystem.SystemOf(job.To)) : W.Stars.Near(W.Stars.Home, 99).First().s; var there = W.SystemFor(far.Id).Econ.Stations.Where(o => Go(o.Id)).ToList(); if (there.Count == 0) { Bad($"no station to go to at {far.Name}"); yield break; }
                var (good, to) = Best(St(Here), there); if (job != null) to = job.To; if (good != null) foreach (var x in Buy(good)) yield return x;
                if (S.Fuel < S.FuelMax - 1) foreach (var x in Say(new CTrade("fuel"))) yield return x;   /* filled up first: the next star with anywhere to dock may be at the edge of the drive's reach */
                foreach (var x in Jump(far.Id, r => ok = r)) yield return x; if (!ok) yield break;
                to ??= there.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!.Id; foreach (var x in Fly(to, r => ok = r)) yield return x; if (!ok) yield break; Abroads++;
            }
            if (S.Dock != DockState.Docked) yield break;
            foreach (var c in P.Jobs.Where(c => c.To == Here).ToList()) { int pay = c.Pay; foreach (var x in Say(new CTrade("deliver", c.Id))) yield return x; if (P.Jobs.Contains(c)) Bad($"{c.Title}: not paid at {Here}"); else { Jobs++; Earned += pay; FarJobs++; } }
            foreach (var c in P.Jobs.Where(c => c.Abroad && StarSystem.SystemOf(c.To) == S.SysId).ToList()) Bad($"{c.Title}: in its system and not delivered");
            foreach (var (g, n) in S.Cargo.ToList()) if (n > 0 && St(Here).Bid(g) > 0 && !VehicleDef.IsVehicle(g) && !P.Jobs.Any(c => c.Good == g)) { long c0 = P.Credits; foreach (var x in Say(new CTrade("sell", g, n, true))) yield return x; Traded += P.Credits - c0; }
            foreach (var x in Say(new CTrade("fuel"))) yield return x;
            var homes = Books(W).Stations.Where(o => Go(o.Id)).ToList(); var (back, at) = Best(St(Here), homes); if (back != null) foreach (var x in Buy(back)) yield return x;
            foreach (var x in Jump(StarSystem.Home, r => ok = r)) yield return x; if (!ok) yield break;
            at ??= homes.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!.Id; foreach (var x in Fly(at, r => ok = r)) yield return x;
        }
        /// <summary>The good bought here that sells for the most more at one of those stations, and where.</summary>
        (string? good, string? to) Best(StationState st, List<StationState> at)
        {
            string? good = null, to = null; double best = 400; int cash = Math.Max(0, P.Credits - P.Loan.Payment - 1500);
            foreach (var o in at) foreach (var g in st.Stock.Keys) { if (st.Stock[g] < 1 || o.Bid(g) <= 0 || !Items.Get(g).Freight) continue; int n = Math.Min(Math.Min((int)st.Stock[g], Room(g)), st.Afford(g, 999, cash)); if (n < 1) continue; double gain = o.SellValue(g, n) - st.BuyCost(g, n); if (gain > best) { best = gain; good = g; to = o.Id; } }
            return (good, to);
        }
        IEnumerable<bool> Buy(string g) { var st = St(Here); int n = Math.Min(Math.Min((int)st.Stock[g], Room(g)), st.Afford(g, 999, Math.Max(0, P.Credits - P.Loan.Payment - 1500))); long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", g, n, true))) yield return x; Traded += P.Credits - c0; }
        /// <summary>Off the pad, then the jump autopilot: out of the wells, charge, jump, and on until the course is run.</summary>
        IEnumerable<bool> Jump(string star, Action<bool> done)
        {
            var from = S.SysId; double fuel = S.Fuel;
            if (S.Dock == DockState.Docked) { W.Submit(_id, new CShip("launch")); for (int i = 0; i < 60 * 90 && S.Dock != DockState.Free; i++) yield return true; if (S.Dock != DockState.Free) { Bad($"never got off the pad at {_at} to jump"); done(false); yield break; } }
            W.Submit(_id, new CShip("course", 0, star)); W.Submit(_id, new CShip("auto", 5)); double t = 0;
            while (t < 1800 && !(S.SysId == star && S.Jumping == 0) && !P.Dead && !S.Destroyed) { for (int i = 0; i < 60; i++) yield return true; t++; if (S.Autopilot == 0 && S.SysId != star && S.Jumping == 0 && t % 30 == 0 && !Stopped) { W.Submit(_id, new CShip("course", 0, star)); W.Submit(_id, new CShip("auto", 5)); } }
            if (S.SysId != star) { var s = S; Bad($"{W.Stars.Get(from)?.Name} to {W.Stars.Get(star)?.Name}: no jump after {t:0} s: ap {s.Autopilot} '{s.ApNote}' super {s.Super} fuel {s.Fuel:0} well {W.InWell(s)?.name} {string.Join(" | ", s.Log.TakeLast(3))}"); done(false); yield break; }
            Jumps++; JumpFuel += fuel - S.Fuel; JumpTime += t; done(true);
        }
        public int Jumps, Abroads, FarJobs; public double JumpFuel, JumpTime;
        string StarsLine() => Jumps == 0 ? "" : $"  jumps {Jumps} (runs {Abroads}, contracts {FarJobs}, {JumpTime / Jumps:0} s and {JumpFuel / Jumps:0.0} fuel each)";
    }

    /// <summary>One run in seconds: from home's first station, a contract to the other star taken off the board, the jump, the station there, the delivery, and home again.</summary>
    public static List<string> Far(ulong seed = 7)
    {
        var w = World.Create(seed, "Bot1", false, true); var p = w.Players[0]; var bad = new List<string>(); var bot = new Bot(() => w, p.Id, x => { bad.Add(x); Console.WriteLine("  ISSUE " + x); });
        void Do(string c) { w.Submit(p.Id, new CCheat(c)); w.Tick(); } Do("dock " + w.Sys.Sites.First(x => x.Id == w.Sys.Ref("st0")).Name); Do("fix"); Do("fill"); for (int i = 0; i < 120; i++) w.Tick(); p.Credits = 30000; p.Loan.Debt = 0; w.Mine(p)!.Cargo.Clear();
        var st = w.Econ.St(w.Sys.Ref("st0")); if (!st.Board.Any(c => c.Abroad && c.Kind is "haul" or "dispatch")) bad.Add("no contract to the other star on the board"); bot._abroad = 0;
        var run = bot.FarRun().GetEnumerator(); double end = w.Now + 3 * 3600;
        while (w.Now < end && !p.Dead) { bot.Feed(); if (!run.MoveNext()) break; w.Tick(); foreach (var e in w.Events) if (e.Kind == "msg") bot.Heard(e); w.Events.Clear(); }
        if (w.Now >= end) bad.Add("still going after three hours"); if (bot.FarJobs != 1) bad.Add($"{bot.FarJobs} contracts to the other star done"); if (w.Mine(p)!.SysId != StarSystem.Home) bad.Add("not back home");
        Console.WriteLine("  " + bot.Line()); return bad;
    }
    sealed partial class Bot { public IEnumerable<bool> FarRun() { foreach (var x in Sit()) yield return x; foreach (var x in Abroad()) yield return x; } }
}
