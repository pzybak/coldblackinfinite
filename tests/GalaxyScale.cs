using System.Diagnostics; using ColdBlack.Sim;

/// <summary>The galaxy at scale: stars made cube by cube from the seed, their kinds and names, faction territory, how well connected the stars are for each reach, the route planner against brute force and on long routes, and that home and the first neighbour stay what old saves knew.</summary>
static class GalaxyScaleTests
{
    /// <summary>The stars in a box, every cube of it.</summary>
    static List<Star> Box(Galaxy g, D3 lo, D3 hi) { var l = new List<Star>(); var (x0, y0, z0) = Galaxy.CellOf(lo); var (x1, y1, z1) = Galaxy.CellOf(hi); for (int x = x0; x <= x1; x++) for (int y = y0; y <= y1; y++) for (int z = z0; z <= z1; z++) foreach (var s in g.InCell(x, y, z)) if (s.Ly.X >= lo.X && s.Ly.Y >= lo.Y && s.Ly.Z >= lo.Z && s.Ly.X < hi.X && s.Ly.Y < hi.Y && s.Ly.Z < hi.Z) l.Add(s); return l; }
    /// <summary>Of the stars in the middle of a box, the share not joined to the biggest cluster when every pair within so many light years is joined: the stars stuck on islands.</summary>
    static double Islands(List<Star> all, D3 mid, double inner, double ly)
    {
        var at = all.Select((s, i) => (s, i)).ToDictionary(x => x.s.Id, x => x.i); var up = Enumerable.Range(0, all.Count).ToArray(); int Root(int i) { while (up[i] != i) i = up[i] = up[up[i]]; return i; }
        var grid = all.GroupBy(s => Galaxy.CellOf(s.Ly)).ToDictionary(g => g.Key, g => g.ToList()); int reach = (int)Math.Ceiling(ly / Galaxy.Cell);
        foreach (var s in all) { var (cx, cy, cz) = Galaxy.CellOf(s.Ly); for (int dx = -reach; dx <= reach; dx++) for (int dy = -reach; dy <= reach; dy++) for (int dz = -reach; dz <= reach; dz++) if (grid.TryGetValue((cx + dx, cy + dy, cz + dz), out var l)) foreach (var o in l) if (s.To(o) <= ly) up[Root(at[s.Id])] = Root(at[o.Id]); }
        var mids = all.Where(s => Math.Abs(s.Ly.X - mid.X) < inner && Math.Abs(s.Ly.Y - mid.Y) < inner && Math.Abs(s.Ly.Z - mid.Z) < inner).ToList(); var big = all.GroupBy(s => Root(at[s.Id])).MaxBy(g => g.Count())!.Key;
        return mids.Count(s => Root(at[s.Id]) != big) / (double)Math.Max(1, mids.Count);
    }
    /// <summary>The cheapest route by brute force: Dijkstra over every pair of the given stars, by fuel (or by jumps, ties to fuel).</summary>
    static double Brute(List<Star> all, Star a, Star b, double reach, double mass, bool fewest)
    {
        var best = all.ToDictionary(s => s.Id, _ => (double.MaxValue, double.MaxValue)); best[a.Id] = (0, 0); var done = new HashSet<string>();
        while (true)
        {
            Star? s = null; (double, double) c = (double.MaxValue, double.MaxValue); foreach (var x in all) if (!done.Contains(x.Id) && best[x.Id].CompareTo(c) < 0) { c = best[x.Id]; s = x; } if (s == null || s.Id == b.Id) break; done.Add(s.Id);
            foreach (var o in all) { double ly = s.To(o); if (o.Id == s.Id || ly > reach) continue; var n = fewest ? (c.Item1 + 1, c.Item2 + JumpDrive.Fuel(mass, ly)) : (c.Item1 + JumpDrive.Fuel(mass, ly), c.Item2 + 1); if (n.CompareTo(best[o.Id]) < 0) best[o.Id] = n; }
        }
        return best[b.Id].Item1;
    }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("galaxy at scale: the same stars from the same seed, whatever order the cubes are made in; ids name their cube, and any star is found by id", () =>
        {
            var a = Galaxy.Of(7); var b = Galaxy.Of(7); var r = new Rng(5); var cells = Enumerable.Range(0, 60).Select(_ => ((int)r.Int(-3000, 3000), (int)r.Int(-20, 20), (int)r.Int(-3000, 3000))).ToList(); cells.Add((0, 0, 0)); cells.Add(Galaxy.CellOf(a.Next.Ly));
            foreach (var c in cells) a.InCell(c.Item1, c.Item2, c.Item3); cells.Reverse(); int n = 0;
            foreach (var (x, y, z) in cells) { var p = a.InCell(x, y, z); var q = b.InCell(x, y, z); n += p.Length; Is(p.SequenceEqual(q), $"cube {x},{y},{z} differs"); foreach (var s in p) { Is(b.Get(s.Id) == s, $"{s.Id} not found by id"); Is(Galaxy.CellOf(s.Ly) == (x, y, z), $"{s.Id} outside its cube"); } }
            Is(n > 20, $"only {n} stars in {cells.Count} cubes"); Is(Galaxy.Of(8).InCell(1, 0, 1).Select(s => s.Ly).SequenceEqual(a.InCell(1, 0, 1).Select(s => s.Ly)) == false, "another seed makes the same stars");
            Is(a.Get("g") == null && a.Get("s2") == null && a.Get("gzzzzzzzzzzz") == null && a.Get("nowhere") == null, "an id that names nothing found something");
            foreach (var s in a.InCell(0, 0, 0).Concat(a.InCell(1, 0, 0))) Is(!s.Id.Any(ch => ch is '/' or ':' or '_' or '@' or '.' or '-') && s.Id.Length <= 12, $"id {s.Id} would break an address");
        });
        T("galaxy at scale: asking what is near a place gives exactly the stars within reach, nearest first, from the cubes alone", () =>
        {
            var g = Galaxy.Of(7); var r = new Rng(9);
            for (int k = 0; k < 20; k++)
            {
                var at = new D3(r.Range(-300, 300), r.Range(-60, 60), r.Range(-300, 300)); double ly = r.Range(3, 25); var near = g.Near(at, ly); var all = Box(g, at - new D3(ly + 1, ly + 1, ly + 1), at + new D3(ly + 1, ly + 1, ly + 1)).Where(s => (s.Ly - at).Length <= ly).Select(s => s.Id).OrderBy(x => x).ToList();
                Is(near.Select(x => x.s.Id).OrderBy(x => x).SequenceEqual(all), "near is not the stars within reach"); for (int i = 1; i < near.Count; i++) Is(near[i].ly >= near[i - 1].ly, "not nearest first");
            }
        });
        T("galaxy at scale: a disc of tens of billions with arms, a core and a thin edge; about 0.005 stars a cubic light year round home; kinds mostly red dwarfs; islands at each reach", () =>
        {
            var g = Galaxy.Of(7); double total = g.Total(); Is(total > 1e10 && total < 3e11, $"{total:E2} stars"); Is(Math.Abs(g.Density(D3.Zero) - Galaxy.Local) < 1e-9, "home's density");
            Is(g.Density(g.Centre) >= Galaxy.Most * 0.99 && g.Density(g.Centre + new D3(Galaxy.Edge + 8000, 0, 0)) < g.Density(D3.Zero) * 0.02 && g.Density(new D3(0, 1500, 0)) < g.Density(D3.Zero) * 0.02, "no core, edge or thin disc");
            var R = (g.Centre with { Y = 0 }).Length; double lo = 1, hi = 0; for (int i = 0; i < 360; i++) { double a = i * Math.PI / 180, d = g.Density(g.Centre + new D3(Math.Cos(a) * R, 0, Math.Sin(a) * R) with { Y = 0 }); lo = Math.Min(lo, d); hi = Math.Max(hi, d); } Is(hi > lo * 2, $"no arms: {lo:0.0000} to {hi:0.0000} round home's ring");
            var near = Box(g, new D3(-40, -40, -40), new D3(40, 40, 40)); double dens = near.Count / (80.0 * 80 * 80); Is(Math.Abs(dens - Galaxy.Local) < Galaxy.Local * 0.25, $"{dens:0.0000} stars per cubic ly round home");
            var kinds = near.GroupBy(s => s.Kind.Dwarf ? 'D' : s.Kind.Giant ? 'g' : s.Kind.Letter).ToDictionary(x => x.Key, x => x.Count()); Console.WriteLine("        kinds within 40 ly of home: " + string.Join(" ", kinds.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value}")));
            Is(kinds.GetValueOrDefault('M') > near.Count / 2 && kinds.GetValueOrDefault('G') > 0 && kinds.GetValueOrDefault('D') > 0, "not mostly red dwarfs");
            double kestrel = JumpDrive.Range(HullDef.Kestrel.Mass + HullDef.Kestrel.Hold * JumpDrive.CargoTonnes + HullDef.Kestrel.Fuel * JumpDrive.FuelTonnes); var mid = Box(g, new D3(-30, -30, -30), new D3(30, 30, 30));
            double alone = mid.Count(s => !g.Near(s, kestrel).Any()) / (double)mid.Count; Is(alone < 0.03, $"{alone:P1} of stars have nobody within a full Kestrel's reach"); Console.WriteLine($"        a full Kestrel reaches {kestrel:0.0} ly; {alone:P1} of stars near home have no star within it");
            var arm = Enumerable.Range(0, 3600).Select(i => g.Centre + new D3(Math.Cos(i * Math.Tau / 3600) * R, -g.Centre.Y, Math.Sin(i * Math.Tau / 3600) * R)).MaxBy(p => g.Density(p));
            var gap = Enumerable.Range(0, 3600).Select(i => g.Centre + new D3(Math.Cos(i * Math.Tau / 3600) * R, -g.Centre.Y, Math.Sin(i * Math.Tau / 3600) * R)).MinBy(p => g.Density(p));
            var places = new (string name, D3 at)[] { ("home", D3.Zero), ("in an arm", arm), ("between the arms", gap), ("outer disc", g.Centre + (D3.Zero - g.Centre) with { Y = 0 } * 1.5), ("near the core", g.Centre + (D3.Zero - g.Centre) with { Y = 0 } * 0.12) };
            foreach (var (name, at) in places)
            {
                double side = name == "near the core" ? 30 : 60; var stars = Box(g, at - new D3(side, side, side), at + new D3(side, side, side)); var line = $"        {name,-17} {g.Density(at):0.0000}/ly³, {stars.Count,6} stars: islands";
                foreach (var ly in new[] { 5.0, 6, 8, 10 }) { double f = Islands(stars, at, side / 2, ly); line += $"  {ly:0} ly {f:P1}"; if (name == "home" && ly >= 8) Is(f < 0.02, $"{f:P1} of stars round home cut off at {ly} ly"); }
                Console.WriteLine(line);
            }
        });
        T("galaxy at scale: territory: the old core round home is shared by the three powers there, each power holds its capital, the Drift has gaps, the contested edges exist and the wild lies beyond", () =>
        {
            var g = Galaxy.Of(7); Is(g.Home.Claim == Galaxy.HomeClaim && Galaxy.HomeClaim.Owners.All(o => Civ.Flags.Contains(o)), "home's claim");
            var homeSys = StarSystem.Generate(7); Is(homeSys.Sites.Where(s => s.Def == "station").All(s => Galaxy.HomeClaim.Owners.Contains(s.Faction)), "home's stations are not the core's powers");
            Is(g.ClaimAt(new D3(Galaxy.Frontier + 100, 0, 0)).IsWild && g.ClaimAt(new D3(0, 0, 5000)).IsWild, "the wild is claimed");
            foreach (var (f, s) in g.Capitals) { Is(s.Claim.Owner == f, $"{f}'s capital {s.Name} is {s.Claim.Owner}'s"); Is(s.Kind.Letter is 'F' or 'G' or 'K', $"{f}'s capital is a {s.Kind.Class}"); }
            var r = new Rng(4); var seen = new Dictionary<string, int>(); int contested = 0, drift = 0, wild = 0, n = 0;
            for (int i = 0; i < 4000; i++) { var c = g.ClaimAt(new D3(r.Range(-400, 400), r.Range(-30, 30), r.Range(-400, 400))); n++; if (c.IsWild) wild++; else if (c.Lawless) drift++; else { if (c.Contested) contested++; seen[c.Owner] = seen.GetValueOrDefault(c.Owner) + 1; } }
            Console.WriteLine($"        within 400 ly: {string.Join(", ", seen.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value * 100.0 / n:0}%"))}, contested {contested * 100.0 / n:0}%, the Drift {drift * 100.0 / n:0}%, wild {wild * 100.0 / n:0}%");
            Is(Civ.Flags.All(seen.ContainsKey) && contested > 0 && drift > 0 && wild > 0, "a power with no space, or no contested edge, Drift or wild");
            var star = g.Capitals.First(x => x.faction == "Vanguard Protectorate").star; var sys = StarSystem.Of(star); Is(sys.Name == star.Name && Math.Abs(sys.Bodies[0].TempK - star.Kind.TempK) < 1e-9, "the system does not match its star");
            Is(sys.Sites.Where(s => s.Def == "station").All(s => Galaxy.Owners(star).Contains(s.Faction)) && sys.Sites.First(s => s.Def == "station").Faction == star.Claim.Owner, $"stations not owned by the star's powers: {string.Join(", ", sys.Sites.Where(s => s.Def == "station").Select(s => s.Faction))}");
            var far = g.Near(new D3(2000, 0, 0), 15)[0].s; Is(far.Claim.IsWild && far.Name == far.Catalog && Galaxy.Owners(far).SequenceEqual(new[] { Claim.Drift }), "a wild star is named or owned");
        });
        T("galaxy at scale: any star is found by its catalogue name, settled stars by their given names, and home and the neighbour by theirs", () =>
        {
            var g = Galaxy.Of(7); var r = new Rng(12);
            for (int k = 0; k < 30; k++) { var at = new D3(r.Range(-30000, 30000), r.Range(-100, 100), r.Range(-30000, 30000)); var s = g.Near(at, 40).Select(x => x.s).FirstOrDefault(); if (s == null) continue; var f = g.Find(s.Catalog.ToLowerInvariant(), D3.Zero); Is(f.Count == 1 && f[0].Id == s.Id, $"{s.Catalog} not found: {f.Count}"); Is(g.Find(s.Id, D3.Zero).FirstOrDefault()?.Id == s.Id, "not found by id"); }
            Is(g.Find(g.Home.Name, D3.Zero).First().Id == StarSystem.Home && g.Find(g.Next.Name, D3.Zero).Any(s => s.Id == Galaxy.Neighbour) && g.FromCatalog(g.Next.Catalog) == g.Next, "home or the neighbour not found");
            var named = g.Near(new D3(60, 0, 40), 10).Select(x => x.s).First(s => !s.Claim.IsWild); var sw = Stopwatch.StartNew(); var hit = g.Find(named.Name, D3.Zero); Console.WriteLine($"        the index of given names: {g.Named} stars in claimed space, made in {sw.ElapsedMilliseconds} ms");
            Is(hit.Any(s => s.Id == named.Id), $"{named.Name} not found by its given name"); Is(g.Find(named.Name[..4], named.Ly).Count > 0, "no star found by the start of a name"); Is(g.Find("Qqqqq Zz-Z 1-1", D3.Zero).Count == 0, "a made-up name found a star");
        });
        T("route planner at scale: by fuel and by jumps, the same as brute force over every pair round home, and every leg within reach", () =>
        {
            var g = Galaxy.Of(11); var all = g.Near(D3.Zero, 45).Select(x => x.s).ToList(); var r = new Rng(3); int found = 0, inside = 0, none = 0;
            for (int k = 0; k < 40; k++)
            {
                var a = r.Pick(all); var b = r.Pick(all); if ((a.Ly - b.Ly).Length > 2 * JumpDrive.ExactLy / 3) continue; double mass = r.Range(30, 160), reach = Math.Floor(JumpDrive.Range(mass) * 100) / 100; bool fewest = k % 2 == 1;
                var route = JumpDrive.Route(g, a.Id, b.Id, mass, fewest); double best = Brute(all, a, b, reach, mass, fewest);
                if (route == null) { Is(best == double.MaxValue, $"no route {a.Id} to {b.Id} though there is one"); none++; continue; }
                found++; double got = fewest ? route.Count : route.Sum(l => l.Fuel); Is(got <= best + 1e-6, $"route costs {got:0.00}, brute force {best:0.00}");
                if (route.All(l => l.To.Ly.Length <= 45 && l.From.Ly.Length <= 45)) { inside++; Is(Math.Abs(got - best) < 1e-6, $"route costs {got:0.00}, cheapest is {best:0.00}{(fewest ? " (jumps)" : "")}"); }
                Is(route.All(l => l.Ly <= reach + 1e-9), "a leg longer than the ship can jump"); Is(a == b ? route.Count == 0 : route[0].From.Id == a.Id && route[^1].To.Id == b.Id, "route does not join up"); for (int i = 1; i < route.Count; i++) Is(route[i].From == route[i - 1].To, "legs do not join");
            }
            Is(found > 10 && inside > 5, $"found {found} ({inside} inside), none {none}"); Is(JumpDrive.Route(g, "nowhere", g.Home.Id, 40) == null, "a route from a star that is not there");
            var lonely = Enumerable.Range(0, 400).Select(i => g.Near(new D3(i * 37 % 900 - 450, 900, i * 53 % 900 - 450), 400).Select(x => x.s).FirstOrDefault(s => !g.Near(s, 9).Any())).FirstOrDefault(s => s != null);
            if (lonely != null) { var sw = Stopwatch.StartNew(); Is(JumpDrive.Route(g, StarSystem.Home, lonely.Id, 38) == null && sw.ElapsedMilliseconds < 3000 * Slow.K, $"a route to a star with nobody in reach, or it took {sw.ElapsedMilliseconds} ms"); }
        });
        T("route planner at scale: long routes across hundreds and thousands of light years are found fast, leg by leg within reach", () =>
        {
            var g = Galaxy.Of(7); double mass = HullDef.Kestrel.Mass + HullDef.Kestrel.Fuel * JumpDrive.FuelTonnes, reach = JumpDrive.Range(mass);
            foreach (var ly in new[] { 50.0, 200, 1000, 3000 }) foreach (bool fewest in new[] { false, true })
            {
                var to = g.Near(new D3(ly * 0.6, 0, ly * 0.8), 15)[0].s; var sw = Stopwatch.StartNew(); var route = JumpDrive.Route(g, StarSystem.Home, to.Id, mass, fewest); long ms = sw.ElapsedMilliseconds;
                Is(route != null && route[^1].To.Id == to.Id && route.All(l => l.Ly <= reach), $"no route {ly} ly"); double way = route!.Sum(l => l.Ly);
                Console.WriteLine($"        {ly,5:0} ly by {(fewest ? "jumps" : "fuel ")}: {route.Count,4} jumps, {way:0} ly ({way / to.Ly.Length:0.00} of the straight line), {g.Searched} stars weighed, {ms} ms");
                Is(ms < (ly > 1000 ? 4000 : 1500) * Slow.K, $"{ly} ly took {ms} ms"); sw.Restart(); JumpDrive.Route(g, StarSystem.Home, to.Id, mass * 1.0001, fewest); Is(sw.ElapsedMilliseconds < 5 * Slow.K, "asked again it is planned again");
            }
            var s = Ship.New("x", "Test"); s.JumpDest = g.Near(new D3(120, 0, 0), 10)[0].s.Id; var w = World.Create(7, "Tester", false); w.Ships.Add(s); var byFuel = w.RouteOf(s)!; s.JumpFewest = true; var byJumps = w.RouteOf(s)!;
            Is(byJumps.Count <= byFuel.Count && byFuel.Sum(l => l.Fuel) <= byJumps.Sum(l => l.Fuel) + 1e-9, $"by jumps {byJumps.Count}, by fuel {byFuel.Count}: the choice does nothing");
        });
        T("galaxy at scale: home and the first neighbour are what old saves knew; a ship at a made star is saved and comes back there", () =>
        {
            var want = new (ulong seed, string home, string name, ulong sysSeed, double x, double y, double z)[] { (1, "Calanith", "Kerequay", 12222157277466006459, -0.40218586128123085, 0.01175166764446974, 4.0799051300496885), (2, "Denaeros", "Calelune", 761208526821715584, -1.931027297527831, 0.032197280789615354, 3.7134608279727677), (7, "Ishethane", "Vosaethane", 11592959096738703894, -0.727641633524443, -0.20075522422933695, -4.008872210179925), (42, "Helaerin", "Keraquay", 12788692985042846673, 3.172109860243161, 0.21287297820281945, 2.6524619928263915) };
            foreach (var x in want) { var g = Galaxy.Of(x.seed); Is(g.Home.Name == x.home && g.Next.Id == "s1" && g.Next.Name == x.name && g.Next.Seed == x.sysSeed && g.Next.Ly.Equals(new D3(x.x, x.y, x.z)) && g.Get("s1") == g.Next, $"seed {x.seed}: the neighbour moved"); }
            var s1 = StarSystem.Of(Galaxy.Of(1).Next); Is(s1.Sites.First(s => s.Def == "station").Name == "Denumeth Exchange" && s1.Sites.Where(s => s.Def == "station").Take(4).All(s => s.Faction == "Vanguard Protectorate"), "the neighbour's stations changed hands");
            var w = World.Create(7, "Tester", false, true); var ship = w.Ships[0]; var far = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).First(s => s.Id.StartsWith("g") && s.To(w.Stars.Home) > 12);
            ship.Dock = DockState.Free; ship.DockedAt = ""; w.Submit(w.Players[0].Id, new CCheat("star " + far.Id)); w.Tick(); Is(ship.SysId == far.Id && w.Systems.ContainsKey(far.Id) && ship.Been.Contains(far.Id), $"not at {far.Id}: {ship.SysId}");
            var back = World.Load(w.Save()); Is(back.Ships[0].SysId == far.Id && back.Systems.ContainsKey(far.Id) && back.Systems[far.Id].Sys.Name == far.Name && back.Ships[0].Been.Contains(far.Id), "the save lost the far star");
        });
    }
}
