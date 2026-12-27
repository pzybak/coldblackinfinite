using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>Trade and contracts across systems: long hauls and dispatches to another star, news of prices carried by ships, traders between the stars, and that a sleeping system cannot be played for profit.</summary>
static class AbroadTests
{
    static World New(ulong seed = 7) => World.Create(seed, "Tester", false);
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Quiet(World w) { var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } Run(w, 3); }
    /// <summary>Puts a ship far out over the ecliptic, clear of every well, standing still.</summary>
    static void Clear(World w, Ship s) { s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); }
    /// <summary>Jumps the first ship (and her crew) to another star by hand, out of any well first.</summary>
    static void Jump(World w, string to) { var s = w.Ships[0]; if (w.Players[0].Frame != s.Id && w.Debug) { w.Submit(w.Players[0].Id, new CCheat("goto " + StarSystem.Local(w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "").Id))); w.Tick(); } if (s.Dock != DockState.Free) { s.Dock = DockState.Free; s.DockedAt = ""; } s.JumpDest = to; for (int leg = 0; leg < 6 && s.SysId != to; leg++) { s.Fuel = s.FuelMax; s.JumpDest = to; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 1); } }   /* leg by leg, as many as the course has */

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        static World Debug() { var w = World.Create(7, "Tester", false, true); Quiet(w); return w; }
        static void Do(World w, string c) { w.Submit(w.Players[0].Id, new CCheat(c)); w.Tick(); }
        static string Name(World w, string id) => w.Site(id)!.Name;
        T("contracts say where a place is: the world a wreck orbits and its system, a moon's planet, a camp's world, and a station in another system by its own star", () =>
        {
            var w = New(); var wk = w.Sys.Sites.First(x => x.Def == "wreck" && !World.IsFind(x.Id)); var star = w.StarOf(w.SysHere).Name; var at = w.WhereIs(wk.Id);
            Is(at == (w.Sys.Bodies[wk.Body].Parent < 0 ? $"orbiting the star · {star} system" : $"orbiting {w.Sys.Bodies[wk.Body].Name} · {star} system"), "a wreck: " + at);
            var moon = w.Sys.Bodies.First(b => b.Parent > 0); Is(w.WhereIs(w.Sys.Ref(moon)) == $"moon of {w.Sys.Bodies[moon.Parent].Name} · {star} system", "a moon: " + w.WhereIs(w.Sys.Ref(moon)));
            if (w.Sys.Sites.FirstOrDefault(x => x.Ground != "") is { } camp) Is(w.WhereIs(camp.Id).StartsWith("on " + w.Sys.Bodies[camp.Body].Name), "on the ground: " + w.WhereIs(camp.Id));
            var far = w.Stars.Within(w.Stars.Home.Ly, 25).First(x => x.Id != w.SysHere && !x.Claim.IsWild); var fs = w.Chart(far.Id)!.Sites.First(x => x.Def == "station"); Is(w.WhereIs(fs.Id).EndsWith($"· {far.Name} system"), "another system: " + w.WhereIs(fs.Id));
            Is(w.WhereIs("") == "", "nowhere names nothing");
        });
        T("abroad: boards in orbit and on the ground (city ports, camps) keep jobs to the next star beside their own, priced for the jumps, with time for them, and the ordinary board unchanged", () =>
        {
            var w = New(); Quiet(w); Run(w, 61); int far = 0, ground = 0;
            foreach (var st in w.Econ.Stations)
            {
                var site = w.Site(st.Id)!; Is(st.Board.Count(c => c.Faction == "" && !c.Abroad) == 6, $"{site.Name}: ordinary board is not six");
                var jobs = st.Board.Where(c => c.Abroad && c.Kind != "explore").ToList(); Is(jobs.Count == FarTrade.Slots, $"{site.Name}{(site.Ground != "" ? ", on the ground," : "")}: {jobs.Count} far jobs"); if (site.Ground != "") ground += jobs.Count;
                foreach (var c in jobs)
                {
                    far++; var to = w.Site(c.To); Is(to != null && to.Def == "station" && to.Ground == "", $"{c.Title}: not to an orbital station"); var sys = StarSystem.SystemOf(c.To); var legs = JumpDrive.Route(w.Stars, StarSystem.Home, sys, HullDef.Kestrel.Mass + (c.Kind == "dispatch" ? 0 : HullDef.Kestrel.Hold * JumpDrive.CargoTonnes) + HullDef.Kestrel.Fuel * JumpDrive.FuelTonnes);   /* as the board reckons it: a dispatch for an empty hold */
                    Is(legs != null && legs.Count is >= 1 and <= FarTrade.Jumps, $"{c.Title}: {legs?.Count} jumps"); Is(c.Expires - w.Now >= legs!.Count * FarTrade.JumpHours * 3600 + 7 * 3600, $"{c.Title}: {(c.Expires - w.Now) / 3600:0} h is not time for the jumps");
                    Is(c.Pay >= FarTrade.JumpPay * legs.Count + 600, $"{c.Title}: pays {c.Pay}"); Is(c.Kind is "haul" or "dispatch" or "supply", c.Kind); Is(c.Title.Contains(w.StarOf(sys).Name) && c.Title.Contains("jump"), $"title: {c.Title}");
                    if (c.Kind == "haul") Is(Items.Get(c.Good).Bulk * c.Qty <= HullDef.Kestrel.Hold, $"{c.Title}: does not fit a Kestrel");
                }
            }
            Is(far >= 4 && ground >= 2, $"only {far} far jobs, {ground} of them from the ground");
            var plain = New(); Quiet(plain); Run(plain, 61); var a = string.Join("|", w.Econ.Stations.SelectMany(x => x.Board.Where(c => !c.Abroad).Select(c => c.Title))); Is(a == string.Join("|", plain.Econ.Stations.SelectMany(x => x.Board.Where(c => !c.Abroad).Select(c => c.Title))), "boards not the same twice");
        });
        T("abroad: a long haul to the next star sets the jump course on accepting; on arrival the course is laid for the station; delivered there it pays", () =>
        {
            var w = Debug(); var p = w.Players[0]; Do(w, "dock " + Name(w, w.Sys.Ref("st0"))); var s = w.Mine(p)!; s.Cargo.Clear(); var st = w.Econ.St(w.Sys.Ref("st0"));
            for (int k = 0; k < 400 && !st.Board.Any(c => c.Abroad && c.Kind == "haul" && c.Faction == ""); k++) { st.Board.RemoveAll(c => c.Abroad); w.Econ.NextTick = w.Now; w.Tick(); }
            var job = st.Board.First(c => c.Abroad && c.Kind == "haul" && c.Faction == ""); var sys = StarSystem.SystemOf(job.To); w.Submit(p.Id, new CTrade("accept", job.Id)); w.Tick();
            Is(p.Jobs.Contains(job) && s.Cargo.GetValueOrDefault(job.Good) == job.Qty, "not taken and loaded"); Is(s.JumpDest == sys && s.Target != job.To, $"jump course '{s.JumpDest}', target '{s.Target}'");
            var est = w.JumpsFor(s, job); Is(est is { jumps: >= 1 and <= FarTrade.Jumps } && est.Value.fuel > 0 && est.Value.fuel < s.Fuel * est.Value.jumps, $"estimate {est}"); Is(w.Job(p)!.Contains(w.StarOf(sys).Name), "objective does not name the system: " + w.Job(p));
            Jump(w, sys); Is(s.SysId == sys && s.Target == job.To, $"after the jump: in {s.SysId}, course for '{s.Target}': {string.Join(" | ", s.Log.TakeLast(4))} jobs {p.Jobs.Count} jumping {s.Jumping} dest '{s.JumpDest}' to {job.To} frame {p.Frame} awake {w.Ticking(sys)} {w.SysOf(p)}"); Do(w, "dock " + Name(w, job.To)); Is(s.DockedAt == job.To, "not docked there");
            int c0 = p.Credits; var books = w.EconOf(job.To).St(job.To); double had = books.Stock.GetValueOrDefault(job.Good); w.Submit(p.Id, new CTrade("deliver", job.Id)); w.Tick();
            Is(!p.Jobs.Contains(job) && p.Credits == c0 + job.Pay, $"paid {p.Credits - c0} of {job.Pay}"); Is(!s.Cargo.ContainsKey(job.Good) && books.Stock[job.Good] >= had + job.Qty - 1, "the goods did not go to the station's books");
        });
        T("abroad: a dispatch carries sealed papers to the next star and is handed in at its desk; given up, the papers go back", () =>
        {
            var w = Debug(); var p = w.Players[0]; Do(w, "dock " + Name(w, w.Sys.Ref("st0"))); var st = w.Econ.St(w.Sys.Ref("st0"));
            Contract Get() { for (int k = 0; k < 400 && !st.Board.Any(c => c.Abroad && c.Kind == "dispatch"); k++) { st.Board.RemoveAll(c => c.Abroad); w.Econ.NextTick = w.Now; w.Tick(); } return st.Board.First(c => c.Abroad && c.Kind == "dispatch"); }
            var q = Get(); w.Submit(p.Id, new CTrade("accept", q.Id)); w.Tick(); Is(p.Has("parcel"), "no papers"); w.Submit(p.Id, new CTrade("quit", q.Id)); w.Tick(); Is(!p.Has("parcel") && !p.Jobs.Contains(q), "the papers stayed");
            var job = Get(); w.Submit(p.Id, new CTrade("accept", job.Id)); w.Tick(); Is(w.Done(p, job), "not ready with the papers aboard"); Jump(w, StarSystem.SystemOf(job.To)); Do(w, "dock " + Name(w, job.To));
            int c0 = p.Credits; w.Submit(p.Id, new CTrade("deliver", job.Id)); w.Tick(); Is(p.Credits == c0 + job.Pay && !p.Has("parcel"), $"dispatch paid {p.Credits - c0}");
        });
        T("abroad: no profit from sleep in contracts: a job held runs out on the clock while its system sleeps, cannot be handed in a moment late, and a board's lapsed work is gone when its system wakes", () =>
        {
            var w = Debug(); var p = w.Players[0]; Do(w, "dock " + Name(w, w.Sys.Ref("st0"))); var st = w.Econ.St(w.Sys.Ref("st0")); var job = st.Board.First(c => c.Abroad && c.Kind == "dispatch" || c.Abroad && c.Kind == "haul");
            w.Submit(p.Id, new CTrade("accept", job.Id)); w.Tick(); var sys = StarSystem.SystemOf(job.To); Is(!w.Ticking(sys), "its system is running with nobody in it"); int c0 = p.Credits;
            w.SetClock(job.Expires + 30); Run(w, 61); Is(!p.Jobs.Contains(job), "a job still held past its time while its system slept"); Is(p.Credits < c0 || p.Loan.Debt > 0, "nothing charged for it");
            var j2 = st.Board.First(c => c.Abroad && c.Kind is "dispatch" or "haul" && c.Faction == "" && c.Kind != "haul" || c.Abroad && c.Kind == "haul" && c.Faction == "" && w.Mine(p)!.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty <= w.Mine(p)!.HoldMax);
            w.Submit(p.Id, new CTrade("accept", j2.Id)); w.Tick(); Is(p.Jobs.Contains(j2), "second job not taken"); Jump(w, StarSystem.SystemOf(j2.To)); Do(w, "dock " + Name(w, j2.To)); j2.Expires = w.Now - 1; int c1 = p.Credits;
            w.Submit(p.Id, new CTrade("deliver", j2.Id)); w.Tick(); Is(!p.Jobs.Contains(j2) && p.Credits <= c1, $"handed in after it ran out: {p.Credits - c1}");
            var far = w.EconOf(j2.To).St(j2.To); var lapse = far.Board.First(); double ends = lapse.Expires; Jump(w, StarSystem.Home); Is(!w.Systems[StarSystem.SystemOf(j2.To)].Awake, "not asleep"); w.SetClock(ends + 3600);
            Jump(w, StarSystem.SystemOf(j2.To)); Run(w, 2); Is(!far.Board.Contains(lapse) && far.Board.All(c => c.Expires > w.Now), "lapsed work still on the board after waking");
        });
        T("abroad: news travels with ships: docking at the next star tells its terminal what you heard at home, and you learn there what its traders brought, never live", () =>
        {
            var w = Debug(); var p = w.Players[0]; Do(w, "dock " + Name(w, w.Sys.Ref("st0"))); Run(w, 61); var home = w.Econ.Stations.Select(x => x.Id).ToList(); Is(home.All(w.Prices.ContainsKey), "home's prices not heard at home");
            var s1 = w.SystemFor("s1"); var fake = new Bulletin { At = w.Now - 3600, Via = "Margin Call" }; fake.P["steel"] = new[] { 99, 88, 7 }; s1.Econ.Heard["s2/st0"] = fake;   /* news of a star the world does not have is not taken in */
            Jump(w, "s1"); var dest = s1.Sys.Sites.First(x => x.Def == "station" && x.Ground == ""); Do(w, "dock " + dest.Name); double at = w.Now; Run(w, 61);
            Is(home.All(s1.Econ.Heard.ContainsKey), "the terminal at the next star did not hear home's prices from the pilot"); Is(s1.Econ.Heard.Values.All(b => b.At < at && !b.Live), "news there is live or from the future");
            Is(!w.Prices.ContainsKey("s2/st0"), "learned news of a star that is not there");
            Is(w.Prices.Where(x => StarSystem.SystemOf(x.Key) == StarSystem.Home).All(x => !x.Value.Live), "home's prices still read live from the next star");
            Is(w.BestSeller("steel") is not { } bs || StarSystem.SystemOf(bs.id) == "s1", "best seller names a station in another system");
        });
        T("abroad: traders jump between the stars and back, carrying news; none is lost or doubled, nor are their goods, through sleep, waking and a save", () =>
        {
            var w = New(); Quiet(w); var home = w.Econ; var s1 = w.SystemFor("s1").Econ; int count = home.Traders.Count + s1.Traders.Count;
            double Held() => w.Systems.Values.Sum(x => x.Econ.Inbound.Sum(v => v.T.Qty)); int All() => w.Systems.Values.Sum(x => x.Econ.Traders.Count + x.Econ.Inbound.Count);
            void Books(string when) { Is(All() == count, $"{when}: {All()} traders, wanted {count}"); double ex = w.Systems.Values.Sum(x => x.Econ.Exported), im = w.Systems.Values.Sum(x => x.Econ.Imported); Is(Math.Abs(ex - im - Held()) < 1e-6, $"{when}: out {ex}, in {im}, between the stars {Held()}"); var names = w.Systems.Values.SelectMany(x => x.Econ.Traders.Select(t => x.Id + t.Name + t.Home).Concat(x.Econ.Inbound.Select(v => "in" + v.T.Name + v.T.Home))).ToList(); Is(names.Distinct().Count() == names.Count, $"{when}: a trader twice"); }
            var t = home.Traders[0]; var st = home.St(t.From == "" ? home.Stations[0].Id : t.From); var good = st.Stock.Where(x => Items.Get(x.Key).Freight && x.Value > 20).MaxBy(x => x.Value).Key;
            /* send one abroad by hand, as the economy would: loaded, cast off, out of the wells */ int q = 10; st.Stock[good] -= q; t.Good = good; t.Qty = q; t.Home = StarSystem.Home; t.Abroad = s1.Stations.First().Id; t.To = ""; t.Eta = w.Now;
            home.NextTick = w.Now; Run(w, 2); Is(!home.Traders.Contains(t) && s1.Inbound.Any(v => v.T == t), "the trader did not leave"); Books("on its way");
            var v0 = s1.Inbound.First(v => v.T == t); Is(v0.News.Keys.Any(k => StarSystem.SystemOf(k) == StarSystem.Home), "it carries no news of home"); Is(!w.Systems["s1"].Awake, "the next star awake");
            w.SetClock(v0.Arrive + 600); Run(w, 1); Books("arrived while asleep"); Is(s1.Inbound.Contains(v0), "landed in a sleeping system");
            var back = World.Load(w.Save()); Is(back.Systems["s1"].Econ.Inbound.Count == s1.Inbound.Count && back.Systems["s1"].Econ.Inbound.Sum(v => v.T.Qty) == s1.Inbound.Sum(v => v.T.Qty), "the save lost a trader between the stars");
            double before = s1.St(v0.To).Stock.GetValueOrDefault(good); Jump(w, "s1"); Books("woken"); Is(!s1.Inbound.Contains(v0) && (s1.Traders.Contains(t) || home.Inbound.Any(v => v.T == t)), "the trader did not land on waking"); Is(s1.Heard.Keys.Any(k => StarSystem.SystemOf(k) == StarSystem.Home), "no news of home at the next star");
            Is(s1.Imported >= q, "not counted in");
            int trips = 0; for (int h = 0; h < 48; h++) { w.SetClock(w.Now + 3600); Run(w, 0.2); trips = w.Systems.Values.Sum(x => (int)x.Econ.Imported); } Books("two days on");
            Is(w.Systems.Values.Sum(x => x.Econ.Traders.Count(r => r.Home == StarSystem.Home && x.Id != StarSystem.Home)) + s1.Inbound.Count(v => v.T.Home == StarSystem.Home) + home.Inbound.Count(v => v.T.Home == "s1") <= 2 * FarTrade.TradersAway + 1, "too many traders away");
            Console.WriteLine($"        moved between the stars: {home.Exported + s1.Exported:0} out, {home.Imported + s1.Imported:0} in; heard at home of {home.Heard.Count} stations there");
        });
        T("abroad: buying a station out and leaving it to sleep refills it no faster than staying", () =>
        {
            const double away = 30 * 3600; double awake = 0, asleep = 0; string sid = "home/st1", good = "";
            foreach (bool sleep in new[] { false, true })
            {
                var w = New(); Quiet(w); var st = w.Econ.St(sid); good = good != "" ? good : st.Made.Keys.Where(g => Items.Get(g).Freight).MaxBy(g => st.Made[g])!; st.Stock[good] = 0;   /* a player bought every one */
                w.Econ.Abroad = (_, _, _, _) => false;   /* trade with the next star is trade, not a gain from sleep: kept out of both runs, as the awake run never wakes the neighbour */
                if (!sleep) { double end = w.Now + away; while (w.Econ.NextTick <= end) { w.Econ.Tick(w.Sys, w.Econ.NextTick); w.Econ.NextTick += 60; } awake = st.Stock[good]; continue; }
                Jump(w, "s1"); w.Systems["s1"].Econ.Traders.Clear();
                w.SetClock(w.Now + away - 2 * (JumpDrive.Charge + JumpDrive.Transit + 1)); Jump(w, StarSystem.Home); asleep = st.Stock[good];
            }
            Console.WriteLine($"        {good} at {sid}: {awake:0} after {away / 3600:0} h awake, {asleep:0} asleep"); Is(asleep <= awake * 1.05 + 2, $"refilled faster asleep: {asleep:0} against {awake:0}");
        });
        T("abroad: the client is told the jobs to other stars and can name their places; protocol bumped", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); var r = lan.Add("Far"); lan.Run(4); var p = w.Who(r.Me)!; var s = w.Mine(p)!; var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "");
            w.Submit(p.Id, new CCheat("")); if (s.Dock == DockState.Free) { } lan.Run(1); var cs = r.W.SystemFor(StarSystem.Home);
            var job = w.Econ.Stations.SelectMany(x => x.Board).First(c => c.Abroad); Is(r.W.Site(job.To)?.Name == w.Site(job.To)!.Name, "the client cannot name a station at the next star"); Is(Protocol.Version >= 14, "protocol not bumped");
        });
        T("abroad: the career bot takes a contract to the next star off the board, jumps, delivers it there and comes home", () => { var bad = Career.Far(7); Is(bad.Count == 0, string.Join("; ", bad.Take(4))); });
    }
}
