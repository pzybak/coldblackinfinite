using ColdBlack.Sim; using System.Diagnostics;

/// <summary>Generated star systems: a few hundred built the way the galaxy builds them, with statistics on what they are like, checks that each is sound and has something to do, that every station's books make sense, and how long one takes to build.</summary>
static class SystemGenTests
{
    /// <summary>A sample of stars of a world's galaxy, spread from home out past the frontier into wild space: one near a point at each distance out to 450 ly, in a direction of its own.</summary>
    public static IEnumerable<Star> Stars(int n, ulong world = 7)
    {
        var g = Galaxy.Of(world); var seen = new HashSet<string> { StarSystem.Home, Galaxy.Neighbour }; var r = new Rng(9);
        for (int i = 0; i < n; i++) { double d = 450.0 * (i + 0.5) / n, a = r.Unit() * 2 * Math.PI; var at = g.Home.Ly + new D3(Math.Cos(a) * d, 0, Math.Sin(a) * d); if (g.Near(at, 15).OrderBy(x => x.ly).Select(x => x.s).FirstOrDefault(x => seen.Add(x.Id)) is { } st) yield return st; }
    }
    /// <summary>The systems of <see cref="Stars"/>, built the way the world builds them.</summary>
    public static IEnumerable<StarSystem> Sample(int n, ulong world = 7) => Stars(n, world).Select(s => StarSystem.Of(s));

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("systems: four hundred generated systems are sound, varied, and each has something to do", () =>
        {
            var stars = Stars(400).ToList(); int N = stars.Count; var sw = Stopwatch.StartNew(); var all = stars.Select(s => StarSystem.Of(s)).ToList(); double build = sw.Elapsed.TotalMilliseconds / N;
            Console.WriteLine($"        {N} stars: wild {stars.Count(x => x.Claim.IsWild) * 100.0 / N:0}%, the Drift's {stars.Count(x => x.Claim.Lawless) * 100.0 / N:0}%, contested {stars.Count(x => x.Claim.Contested) * 100.0 / N:0}%, the rest one power's");
            foreach (var (lab, f) in new (string, Func<Star, bool>)[] { ("claimed", x => !x.Claim.IsWild && !x.Claim.Lawless), ("the Drift's", x => x.Claim.Lawless), ("wild", x => x.Claim.IsWild), ("red dwarf", x => x.Kind.Letter == 'M' && !x.Kind.Giant) })
            { var sub = all.Where((_, i) => f(stars[i])).ToList(); if (sub.Count > 0) Console.WriteLine($"        {lab} ({sub.Count}): {string.Join(", ", sub.GroupBy(s => s.Character).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count() * 100.0 / sub.Count:0}%"))}; a station {sub.Count(s => s.Sites.Any(x => x.Def == "station")) * 100.0 / sub.Count:0}%"); }
            var chars = all.GroupBy(s => s.Character).OrderBy(g => g.Key).Select(g => $"{g.Key} {g.Count() * 100.0 / N:0}%"); var cls = all.GroupBy(s => s.Sun.Giant ? "giant" : s.Sun.Letter.ToString()).OrderBy(g => "OBAFGKMDg".IndexOf(g.Key[0])).Select(g => $"{g.Key} {g.Count() * 100.0 / N:0}%");
            Console.WriteLine($"        characters: {string.Join(", ", chars)}"); Console.WriteLine($"        stars: {string.Join(", ", cls)}; {all.Count(s => s.Bodies.Count(b => b.Kind == BodyKind.Star) > 1) * 100.0 / N:0}% with a companion");
            double P(Func<StarSystem, bool> f) => all.Count(f) * 100.0 / N; double Avg(Func<StarSystem, double> f) => all.Average(f);
            Console.WriteLine($"        per system: {Avg(s => s.Bodies.Count(b => b.Parent == 0 && b.Kind != BodyKind.Star)):0.0} planets, {Avg(s => s.Bodies.Count(b => b.Parent > 0)):0.0} moons, {Avg(s => s.Sites.Count(x => x.Def == "station")):0.0} stations ({Avg(s => s.Sites.Count(x => x.Def == "station" && x.Ground == "")):0.0} in orbit), {Avg(s => s.Sites.Count(x => x.Def == "wreck")):0.0} wrecks, {Avg(s => s.Sites.Count(x => x.Def == "field")):0.0} rock clusters, {Avg(s => s.Cities.Count):0.00} cities");
            Console.WriteLine($"        with a station to dock at {P(s => s.Sites.Any(x => x.Def == "station")):0}%, in orbit {P(s => s.Sites.Any(x => x.Def == "station" && x.Ground == "")):0}%; a city {P(s => s.Cities.Count > 0):0}%; a belt {P(s => s.Sites.Any(x => x.Def == "field" && x.Body == 0)):0}%; rich seams {P(s => s.Sites.Any(x => x.Type == StarSystem.RichField)):0}%; a ringed world {P(s => s.Bodies.Any(b => b.Rings)):0}%; a world to land on {P(s => s.Bodies.Any(b => b.Landable)):0}%; air to breathe {P(s => s.Bodies.Any(b => b.Landable && Air.Fit(b))):0}%");
            Console.WriteLine($"        something to do: trade or jobs {P(s => s.Sites.Any(x => x.Def == "station")):0}%, salvage {P(s => s.Sites.Any(x => x.Def == "wreck")):0}%, ore in rock {P(s => s.Sites.Any(x => x.Def == "field")):0}%, ground to work {P(s => s.Bodies.Any(b => b.Landable)):0}%; none of these {P(s => !s.Sites.Any() && !s.Bodies.Any(b => b.Landable)):0}%");
            foreach (var g in StarSystem.Rare) Console.WriteLine($"        {Items.Get(g).Name}: made in {P(s => s.Sites.Any(x => x.Extra.Any(e => e.g == g && e.make > 0))):0}% of systems, wanted in {P(s => s.Sites.Any(x => x.Extra.Any(e => e.g == g && e.use > 0))):0}%");
            // ---- each system sound
            foreach (var s in all)
            {
                string w = $"{s.Id} ({s.Character}, {s.Sun.Class})"; Is(s.Sites.Select(x => x.Id).Distinct().Count() == s.Sites.Count && s.Sites.All(x => x.Id.StartsWith(s.Id + "/")), $"{w}: site ids clash or are not its own");
                Is(s.Sites.Where(x => x.Def == "station").Select(x => x.Name).Distinct().Count() == s.Sites.Count(x => x.Def == "station"), $"{w}: two stations of one name");
                foreach (var b in s.Bodies) Is(b.R > 1e5 && b.Mu > 0 && s.BodyPos(b.Id, 1e6).Finite && (b.Parent < 0 || b.Sma > s.Bodies[b.Parent].R * 2), $"{w}: {b.Name} is not sound");
                foreach (var x in s.Sites) { Is(x.Body >= 0 && x.Body < s.Bodies.Count && x.Name != "", $"{w}: {x.Id}"); Is(x.Ground == "" || x.Ground.StartsWith("@" + s.Id + ":"), $"{w}: {x.Id} ground id {x.Ground}"); }
                Is(s.Sites.Where(x => x.Def == "wreck").All(x => x.Name.StartsWith("Derelict: ")), $"{w}: a wreck not named as one");
                foreach (var x in s.Sites.Where(x => x.Ground == "")) for (double t = 0; t < 4e6; t += 1e6) foreach (var b in s.Bodies) Is((s.SitePos(x, t) - s.BodyPos(b.Id, t)).Length > b.R * 1.2, $"{w}: {x.Name} inside {b.Name}");
                foreach (var x in s.Sites.Where(x => x.Def == "station")) Is(s.Owners.Contains(x.Faction) || x.Faction == "The Drift" && s.Character == Settled.Derelict, $"{w}: {x.Name} belongs to '{x.Faction}'");
                if (s.Character is not (Settled.Derelict or Settled.Empty)) Is(s.Sites.Any(x => x.Def == "station"), $"{w}: settled, and nowhere to dock");
                Is(s.Sites.Any() || s.Bodies.Any(b => b.Landable), $"{w}: nothing at all to do");
            }
            Is(Enum.GetValues<Settled>().All(c => all.Count(s => s.Character == c) >= N / 50), "a kind of system hardly ever made");
            // ---- the books
            sw.Restart(); var econ = all.Select(s => (s, e: Economy.Create(s))).ToList(); double books = sw.Elapsed.TotalMilliseconds / N;
            var made = new HashSet<string>(); var used = new HashSet<string>();
            foreach (var (s, e) in econ)
            {
                Is(e.Stations.Count == s.Sites.Count(x => x.Def == "station") && e.Traders.Count == Economy.TradersFor(s), $"{s.Id}: books do not match the stations");
                foreach (var st in e.Stations)
                {
                    foreach (var (g, v) in st.Made) { made.Add(g); Is(double.IsFinite(v) && v > 0, $"{st.Id} makes {g} at {v}"); } foreach (var (g, v) in st.Used) { used.Add(g); Is(double.IsFinite(v) && v > 0, $"{st.Id} uses {g} at {v}"); }
                    foreach (var g in st.Target.Keys) { Is(st.Target[g] > 0 && st.Stock[g] >= 0, $"{st.Id} {g}: target {st.Target[g]}, stock {st.Stock[g]}"); double p = Items.Get(g).Price; Is(st.Ask(g) >= p * 0.4 && st.Ask(g) <= p * 3.4 + 1 && st.Bid(g) <= st.Ask(g), $"{st.Id} {g}: ask {st.Ask(g)} bid {st.Bid(g)} for a good worth {p}"); }
                }
            }
            var stray = made.Where(g => !used.Contains(g) && Items.Get(g).Use == "" && !Economy.Kinds.Any(k => Economy.MakesOf(k).Any(x => x.g == g))).ToList(); Is(stray.Count == 0, "made, and used nowhere: " + string.Join(", ", stray));
            var nobody = used.Where(g => !made.Contains(g)).ToList(); Is(nobody.Count == 0, "used, and made nowhere: " + string.Join(", ", nobody));
            foreach (var g in StarSystem.Rare) Is(made.Contains(g) && used.Contains(g), $"{g}: not both made and used somewhere");
            sw.Restart(); for (int i = 0; i < 40; i++) StarSystem.Generate(7, StarSystem.Home); double home = sw.Elapsed.TotalMilliseconds / 40;
            Console.WriteLine($"        build: {build:0.0} ms a system (home {home:0.0} ms), its books {books:0.00} ms");
            Is(build < 60 * Slow.K, $"a system takes {build:0} ms to build");
        });
        T("systems: every kind of generated system runs a day of trade, its boards full and its prices sane", () =>
        {
            foreach (var c in Enum.GetValues<Settled>())
            {
                var s = Sample(400).First(x => x.Character == c && (c is Settled.Empty || x.Sites.Any(y => y.Def == "station"))); var e = Economy.Create(s); int moves = 0;
                for (int i = 0; i < 60 * 24; i++) { e.Tick(s, i * 60); moves += e.Traders.Count(t => t.Qty > 0); }
                foreach (var st in e.Stations) { Is(st.Board.Count >= 6, $"{c} {st.Id}: {st.Board.Count} jobs posted"); foreach (var (g, v) in st.Stock) Is(double.IsFinite(v) && v >= 0, $"{c} {st.Id} {g} {v}"); foreach (var j in st.Board) Is(j.Pay > 0 && j.Title != "" && (j.To == "" || s.Sites.Any(x => x.Id == j.To)), $"{c} {st.Id}: {j.Title} pays {j.Pay}"); }
                Console.WriteLine($"        {c} ({s.Id}, {s.Sun.Class} star): {e.Stations.Count} stations, {e.Traders.Count} traders, {moves / 1440.0:0.0} loads moving, jobs: {string.Join(", ", e.Stations.SelectMany(x => x.Board).GroupBy(j => j.Kind).Select(g => $"{g.Count()} {g.Key}"))}");
            }
        });
        T("systems: a generated neighbour can be built, entered and saved in a running world", () =>
        {
            var w = World.Create(7, "Tester", false); var id = w.Stars.Near(w.Stars.Home, 25).OrderBy(x => x.ly).Select(x => x.s).First(x => x.Id != Galaxy.Neighbour && StarSystem.Of(x).Sites.Count(y => y.Def == "station") > 1).Id;
            var n = w.SystemFor(id); Is(n.Econ.Stations.Count > 1, $"{id} ({n.Sys.Character}) has {n.Econ.Stations.Count} stations");
            w.Enter(id); for (int i = 0; i < 120; i++) w.Tick(); w.Look(); var back = World.Load(w.Save()); Is(back.SystemFor(id).Econ.Stations.Count == n.Econ.Stations.Count, "the neighbour's books were not saved");
        });
        T("systems: a save made when the neighbour was built differently still loads: a ship docked at a station it no longer has is moored at one it has", () =>
        {
            var w = World.Create(7, "Tester", false, true); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); foreach (var b in s.Breakers) b.Closed = true; void Run(double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
            void Do(string c) { w.Submit(w.Players[0].Id, new CCheat(c)); w.Tick(); }
            Do("goto " + StarSystem.Local(w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "").Id)); if (s.Dock != DockState.Free) { s.Dock = DockState.Free; s.DockedAt = ""; }
            s.Fuel = s.FuelMax; s.JumpDest = "s1"; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); Run(0.1); w.ToggleJump(s); Run(JumpDrive.Charge + JumpDrive.Transit + 1); Is(s.SysId == "s1", "did not jump");
            var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == ""); Do("dock " + st.Name); Is(s.DockedAt == st.Id, $"not docked at {st.Name}: {s.Dock} {s.DockedAt}");
            var json = w.Save().Replace($"\"{st.Id}\"", "\"s1/st97\""); var v = World.Load(json); var t = v.Ships[0]; v.Tick();
            Is(t.SysId == "s1" && t.Dock != DockState.Free && v.Site(t.DockedAt) != null, $"the ship is at '{t.DockedAt}' ({t.Dock})"); Is(v.Players.All(p => v.Site(p.Frame) != null || v.Ship_(p.Frame) != null || World.IsGround(p.Frame)), "somebody stands nowhere");
            Is(v.SystemFor("s1").Econ.Stations.All(x => v.Site(x.Id) != null), "books for a station that is not there"); for (int i = 0; i < 120; i++) v.Tick();
        });
    }
}
