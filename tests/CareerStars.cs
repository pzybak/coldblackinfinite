using ColdBlack.Sim;

static partial class Career
{
    /// <summary>Home's books, whichever system the world is looking at between ticks.</summary>
    static Economy Books(World w) => w.Systems[StarSystem.Home].Econ;

    sealed partial class Bot
    {
        int _abroad = 6;
        /// <summary>Every dozen trips or so, a run to the next star: buy what sells better there, jump, dock, sell, buy what sells better at home, jump back and dock. Picks up the way home if a run broke off abroad.</summary>
        IEnumerable<bool> Abroad()
        {
            bool ok = false;
            if (S.SysId == StarSystem.Home)
            {
                if (Trips < _abroad || Saving || P.Jobs.Count > 0 || S.Dock != DockState.Docked || P.Credits < 2000) yield break; _abroad = Trips + 12;
                var far = W.Stars.Near(W.Stars.Home, 99).First().s; var there = W.SystemFor(far.Id).Econ.Stations.Where(o => Go(o.Id)).ToList(); if (there.Count == 0) { Bad($"no station to go to at {far.Name}"); yield break; }
                var (good, to) = Best(St(Here), there); if (good != null) foreach (var x in Buy(good)) yield return x;
                foreach (var x in Jump(far.Id, r => ok = r)) yield return x; if (!ok) yield break;
                to ??= there.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!.Id; foreach (var x in Fly(to, r => ok = r)) yield return x; if (!ok) yield break; Abroads++;
            }
            if (S.Dock != DockState.Docked) yield break;
            foreach (var (g, n) in S.Cargo.ToList()) if (n > 0 && St(Here).Bid(g) > 0 && !VehicleDef.IsVehicle(g)) { long c0 = P.Credits; foreach (var x in Say(new CTrade("sell", g, n, true))) yield return x; Traded += P.Credits - c0; }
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
            while (t < 1800 && !(S.SysId == star && S.Jumping == 0) && !P.Dead && !S.Destroyed) { for (int i = 0; i < 60; i++) yield return true; t++; if (S.Autopilot == 0 && S.SysId != star && S.Jumping == 0 && t % 30 == 0) { W.Submit(_id, new CShip("course", 0, star)); W.Submit(_id, new CShip("auto", 5)); } }
            if (S.SysId != star) { var s = S; Bad($"{W.Stars.Get(from)?.Name} to {W.Stars.Get(star)?.Name}: no jump after {t:0} s: ap {s.Autopilot} '{s.ApNote}' super {s.Super} fuel {s.Fuel:0} well {W.InWell(s)?.name} {string.Join(" | ", s.Log.TakeLast(3))}"); done(false); yield break; }
            Jumps++; JumpFuel += fuel - S.Fuel; JumpTime += t; done(true);
        }
        public int Jumps, Abroads; public double JumpFuel, JumpTime;
        string StarsLine() => Jumps == 0 ? "" : $"  jumps {Jumps} (runs {Abroads}, {JumpTime / Jumps:0} s and {JumpFuel / Jumps:0.0} fuel each)";
    }
}
