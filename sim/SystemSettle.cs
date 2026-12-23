namespace ColdBlack.Sim;

public partial class StarSystem
{
    /// <summary>The orbital stations a generated system is to have (type, and whether it is a lone one out at the edge), and its camps: the first rolls of <see cref="Settle"/>, apart so the route planner can ask whether a star sells fuel without building it (<see cref="Fuelled"/>).</summary>
    static (List<(string type, bool edge)> plan, List<string> comp, int camps) Plan(StarSystem s, ref Rng r)
    {
        var c = s.Character;
        var comp = Companies.ToList(); for (int i = comp.Count - 1; i > 0; i--) { int j = (int)r.Int(0, i); (comp[i], comp[j]) = (comp[j], comp[i]); }

        // ---- orbital stations
        var plan = new List<(string type, bool edge)>(); void P(string t, bool e = false) => plan.Add((t, e));
        switch (c)
        {
            case Settled.Core: P("Trade hub"); P("Foundry"); P("Agri-ring"); P("Refinery"); P("Habitat"); if (r.Chance(50)) P(r.Chance(50) ? "Trade hub" : "Foundry"); break;
            case Settled.Industrial: P("Refinery"); P("Foundry"); P("Trade hub"); P("Refinery"); if (r.Chance(50)) P("Habitat"); if (r.Chance(40)) P("Foundry"); break;
            case Settled.Mining: P("Refinery"); P("Habitat"); if (r.Chance(60)) P("Trade hub"); break;
            case Settled.Farming: P("Agri-ring"); P("Trade hub"); P("Agri-ring"); if (r.Chance(50)) P("Habitat"); break;
            case Settled.Frontier: if (r.Chance(45)) P(r.Chance(55) ? "Habitat" : "Trade hub"); break;
            case Settled.Derelict: if (r.Chance(65)) P("Habitat"); break;
        }
        int camps = c switch { Settled.Core => 2, Settled.Industrial => (int)r.Int(2, 3), Settled.Mining => (int)r.Int(3, 4), Settled.Farming => 1, Settled.Frontier => 1, _ => 0 };
        if (c == Settled.Frontier && plan.Count == 0 && !s.Bodies.Any(b => b.Landable)) P("Habitat");   /* nowhere to land: the one place there is, is in orbit */
        if (c is Settled.Core or Settled.Industrial or Settled.Mining or Settled.Frontier && r.Chance(22)) P(r.Chance(60) ? "Habitat" : "Trade hub", true);   // a lone station out at the edge
        return (plan, comp, camps);
    }
    /// <summary>Stations, camps, cities, wrecks and rocks for a generated system, by its character (<see cref="Settled"/>). Stations go where their work is: the exchange over the main world, farms over the mildest,
    /// smelters over the world with most moons to mine, foundries beside the smelters. Camps go on airless moons first, cities on worlds with air. Then the points of interest (<see cref="Oddities"/>).</summary>
    static void Settle(StarSystem s, List<double> belts, bool chart = false)
    {
        var c = s.Character; var r = new Rng(Rng.Hash(s.Seed, "stations")); var planets = s.Bodies.Where(b => b.Parent == 0 && b.Kind != BodyKind.Star).ToList();
        string own0 = s.Owners.FirstOrDefault() ?? "", own1 = s.Owners.Length > 1 ? s.Owners[1] : own0;
        var (plan, comp, camps) = Plan(s, ref r); var ground = s.Bodies.Where(b => b.Landable).ToList();
        var air = s.Bodies.Where(b => b.Landable && b.SurfaceP > 0 && !Air.Giant(b)).OrderByDescending(Habitable).ToList();
        var main = air.FirstOrDefault(b => b.Parent == 0 && Habitable(b) > 0.2) ?? planets.Where(b => !Air.Giant(b)).OrderBy(b => Math.Abs(b.TempK - 285)).FirstOrDefault() ?? planets[0];
        var hosts = new List<Body>(); int n = 0;
        foreach (var (type, edge) in plan)
        {
            var host = edge ? planets.MaxBy(b => b.Sma)! : Host(s, type, main, planets, hosts, ref r); bool drift = c == Settled.Derelict; string fac = drift ? "The Drift" : n == 0 || s.Owners.Length < 2 || !r.Chance(35) ? own0 : own1;
            if (edge && s.Bodies.Where(b => b.Parent == host.Id).MaxBy(b => b.Sma) is { } far && r.Chance(50)) host = far;
            string name = edge ? Naming.Edge(fac, ref r) : Naming.Station(fac, type, ref r); if (s.Sites.Any(x => x.Name == name)) name += $" {Roman(2)}";
            var st = Site(ref r, s.Ref($"st{n}"), name, type, "station", host, r.Int(14, 22) / 10.0); Clear(s, st, host); st.Faction = fac;
            st.Companies = new[] { Naming.CompanyFor(type) ?? comp[n % 10], comp[(n + 3) % 10], comp[(n + 6) % 10] }.Distinct().ToArray(); st.Extra = Leaning(s, c, type, host, drift);
            s.Sites.Add(st); hosts.Add(host); n++;
        }

        // ---- wrecks and rock clusters, and any belt
        Oddities(s, belts, main);

        if (chart) return;   /* a chart leaves out what stands on the ground */
        // ---- camps on the ground: airless moons first, then airless worlds, then worlds with air
        var q = new Rng(Rng.Hash(s.Seed, "outposts")); var pick = ground.Where(b => b.SurfaceP <= 0).OrderBy(b => b.Parent > 0 ? 0 : 1).ThenBy(_ => q.Next()).Concat(ground.Where(b => b.SurfaceP > 0).OrderBy(_ => q.Next())).Take(camps).ToList();
        string[] trade = { "Orecore Extraction", "Halden Metals" };
        for (int k = 0; k < pick.Count; k++)
        {
            var b = pick[k]; var id = CampSpot(b, ref q); string fac = s.Owners.Length > 1 && q.Chance(50) ? own1 : own0;
            s.Sites.Add(new SiteDef { Id = s.Ref($"op{k}"), Name = Naming.Camp(fac, ref q), Type = "Outpost", Def = "station", Body = b.Id, Seed = q.Next(), Ground = id, Faction = fac, Companies = new[] { trade[k % 2], "Sunfall Power" }, Extra = Leaning(s, c, "Outpost", b, false) });
        }

        // ---- cities on the worlds with air: big in the core and on farm worlds, a sealed town in a mining system, a small one on the frontier
        double scale = c switch { Settled.Core => 2.5, Settled.Farming => 1.5, Settled.Industrial => 1, Settled.Mining => 0.35, Settled.Frontier => 0.12, _ => 0 };
        if (scale > 0 && air.Count > 0 && (c != Settled.Frontier || Habitable(air[0]) > 0.3))
        {
            var t = new Rng(Rng.Hash(s.Seed, "cities")); var cap = air[0]; var towns = new List<(Body b, double pop, string fac)> { (cap, DMath.Pow(10, 4.7 + 2.5 * Habitable(cap)) * t.Range(0.7, 1.3) * scale, own0) };
            if (c is Settled.Core or Settled.Farming or Settled.Industrial)
            {
                if (Air.Fit(cap)) towns.Add((cap, towns[0].pop * t.Range(0.15, 0.4), own1));
                else if (air.Skip(1).FirstOrDefault(b => Habitable(b) > 0.2) is { } w2) towns.Add((w2, DMath.Pow(10, 4.7 + 2.5 * Habitable(w2)) * t.Range(0.3, 0.7) * scale, own1));
            }
            for (int k = 0; k < towns.Count; k++) if (Found(s, towns[k].b, towns[k].pop, k, towns[k].fac, towns[k].fac, ref t) is { } city) { var site = s.Sites[^1]; site.Extra = Leaning(s, c, "City", towns[k].b, false); }
        }
    }

    /// <summary>The body a kind of station goes over: the exchange over the main world (a second one nearby), farms over the mildest world, smelters over the world with most to mine round it, foundries beside a smelter, warrens anywhere, giants first. No more than three stations over one body.</summary>
    static Body Host(StarSystem s, string type, Body main, List<Body> planets, List<Body> hosts, ref Rng r)
    {
        int Moons(Body b) => s.Bodies.Count(m => m.Parent == b.Id && m.Landable);
        var jit = new double[s.Bodies.Count]; for (int i = 0; i < jit.Length; i++) jit[i] = r.Unit(); var refinery = s.Sites.FirstOrDefault(x => x.Type == "Refinery") is { } rf ? s.Bodies[rf.Body] : null;
        Body pick = type switch
        {
            "Trade hub" => s.Sites.Any(x => x.Type == "Trade hub" && x.Body == main.Id) ? planets.Where(b => b != main).MinBy(b => Math.Abs(DMath.Log(b.Sma / main.Sma))) ?? main : main,
            "Agri-ring" => planets.OrderBy(b => Math.Abs(b.TempK - 290) + (Air.Giant(b) ? 40 : 0) + (hosts.Contains(b) ? 25 : 0)).First(),
            "Refinery" => planets.OrderByDescending(b => Moons(b) * 2 + (Air.Giant(b) ? 2 : 0) + (b.Landable ? 1 : 0) - hosts.Count(h => h == b) * 2 + jit[b.Id]).First(),
            "Foundry" => refinery ?? main,
            _ => r.Chance(50) && planets.Where(Air.Giant).ToList() is { Count: > 0 } g ? r.Pick(g) : r.Pick(planets),
        };
        if (hosts.Count(h => h == pick) >= 3) pick = planets.Where(b => hosts.Count(h => h == b) < 3).MinBy(b => Math.Abs(DMath.Log(b.Sma / pick.Sma))) ?? pick;
        return pick;
    }
    /// <summary>Moves a site out along its orbit's size until it keeps clear of every other one round the same body (a twentieth of the body's radius between any two) and of the body's moons' orbits.</summary>
    static void Clear(StarSystem s, SiteDef x, Body b)
    {
        bool Near() => s.Sites.Any(o => o.Body == b.Id && o.Ground == "" && o != x && Math.Abs(o.Sma - x.Sma) < b.R * 0.05) || s.Bodies.Any(m => m.Parent == b.Id && Math.Abs(m.Sma - x.Sma) < m.R * 4 + 20000);
        for (int k = 0; k < 60 && Near(); k++) x.Sma += b.R * 0.053;
    }
}
