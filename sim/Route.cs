namespace ColdBlack.Sim;

/// <summary>The route planner: the chain of jumps from one star to another, over a galaxy whose stars are made only where the search looks.</summary>
public static partial class JumpDrive
{
    /// <summary>The most stars one search may weigh before it gives up and says there is no way: a route across the galaxy is many hundreds of jumps, but a search must never hang the game.</summary>
    public const int MostSearched = 120000;
    /// <summary>Routes longer than this, light years, are planned a little greedily (A* with its estimate weighted by <see cref="Greedy"/>): never more than that share dearer than the best, and far quicker. Shorter ones are the cheapest there is.</summary>
    public const double ExactLy = 60, Greedy = 1.2;
    /// <summary>Past this many light years the weight is <see cref="Greedier"/>. A search that runs out of stars to weigh tries once more with its weight doubled, which finds a way round a thin patch of stars rather than filling it.</summary>
    public const double FarLy = 400, Greedier = 1.5;
    /// <summary>The stars weighed round each end first to find out quickly that one of them is on an island the other cannot reach.</summary>
    public const int IslandLook = 3000;

    /// <summary>The cheapest chain of jumps from one star to another for a ship of this mass, each no longer than her reach: by fuel (and so distance), or with <paramref name="fewest"/> by the number of jumps (ties to less fuel). The mass is taken as it is now for every leg; her reach is rounded down to a hundredth of a light year, so a route stays the same while her mass barely changes.
    /// Empty from a star to itself; null if there is no way, or none found within <see cref="MostSearched"/> stars.</summary>
    /// With a <paramref name="tank"/> (her tanks' size) the route is one she can fly on the fuel she has (<paramref name="fuel"/>) and what she can buy on the way: a star with a station in orbit sells fuel (<see cref="Galaxy.Fuelled"/>), and no stretch between two such stars may burn more than a full tank.
    /// The legs where she must fill up are marked. <paramref name="burn"/> scales the fuel every jump burns: her drive's setting (<see cref="Ship.JumpBurn"/>). Without a tank, fuel is not counted (traders, and jobs sized to one tank).</summary>
    public static List<Leg>? Route(Galaxy g, string from, string to, double mass, bool fewest = false, double drive = 1, double tank = 0, double fuel = 0, double burn = 1)
    {
        var a = g.Get(from); var b = g.Get(to); if (a == null || b == null) return null; if (a.Id == b.Id) return new(); double reach = Math.Floor(Range(mass, drive) * 100) / 100;
        double heavy = mass + Math.Max(0, tank - fuel) * FuelTonnes, perLy = tank > 0 ? Fuel(heavy, 1) * burn : 0, start = Math.Floor(fuel / FuelStep) * FuelStep;   /* counted at her heaviest, full tanks, and her fuel rounded down, so the plan is never too hopeful and is not made again for every drop burned */
        var path = g.Path(a, b, reach, fewest, tank, tank > 0 && g.Fuelled(a) ? tank : start, perLy); return path == null ? null : Legs(g, path, mass, tank, start, perLy, burn);   /* from a star that sells fuel the search starts on full tanks whatever is aboard, so the fuel is left out of what the path is kept by */
    }
    /// <summary>The legs along a chain of stars: each jump's length and fuel, and where she must fill up, given what she has at the start (<paramref name="start"/>) and what each light year burns counted at her heaviest (<paramref name="perLy"/>). A star that sells fuel fills her tanks when what is left would not see her to the next star that does.</summary>
    public static List<Leg> Legs(Galaxy g, IReadOnlyList<Star> path, double mass, double tank, double start, double perLy, double burn)
    {
        var legs = new List<Leg>(Math.Max(0, path.Count - 1)); double f = start;   /* what she has; the first star fills her up if it sells fuel and she needs it */
        for (int i = 1; i < path.Count; i++)
        {
            double ly = path[i - 1].To(path[i]); bool fill = false;
            if (tank > 0 && g.Fuelled(path[i - 1])) { double need = 0; for (int k = i; k < path.Count; k++) { need += perLy * path[k - 1].To(path[k]); if (g.Fuelled(path[k])) break; } if (f < need - 1e-9) { fill = true; f = tank; } }
            f -= perLy * ly; legs.Add(new(path[i - 1], path[i], ly, Fuel(mass, ly) * burn, fill));
        }
        return legs;
    }
    /// <summary>Her fuel is counted in steps of this much when a route is planned for it.</summary>
    public const double FuelStep = 5;
}

public sealed partial class Galaxy
{
    readonly Dictionary<string, Star[]?> _paths = new();
    /// <summary>How many stars the last search weighed: for tests and timings. Each search counts in its own variable and only sets this at the end, so searches on several threads at once never cut each other short.</summary>
    public int Searched;
    /// <summary>The stars of the best chain from a to b with jumps no longer than reach, a and b included; null for none. Kept for a while: the drive asks every tick.</summary>
    /// A search stopped by <paramref name="ct"/> throws <see cref="OperationCanceledException"/> and keeps nothing.
    /// <paramref name="most"/> caps the stars the longest search weighs (<see cref="JumpDrive.MostSearched"/> unless given).
    public Star[]? Path(Star a, Star b, double reach, bool fewest, double tank = 0, double fuel = 0, double perLy = 0, CancellationToken ct = default, int most = JumpDrive.MostSearched)
    {
        var key = $"{a.Id}>{b.Id}>{reach:R}>{fewest}>{tank:R}>{fuel:R}>{perLy:R}{(most != JumpDrive.MostSearched ? ">" + most : "")}"; lock (_paths) if (_paths.TryGetValue(key, out var have)) return have;
        Star[]? Go(int most, double more, out bool gave) => Search(a, b, reach, fewest, most, more, tank, fuel, perLy, out gave, ct);
        int first = Math.Min(4 * JumpDrive.IslandLook, most); var p = Go(first, 1, out bool gaveUp);   /* a short search first: most routes are found in it, and one from an island ends there */
        if (p == null && gaveUp && !(Island(b, reach) is { } ib && !ib.Contains(a.Id))) { if (most > first) p = Go(most, 1, out gaveUp); if (p == null && gaveUp) p = Go(most, 2, out _); }
        lock (_paths) { if (_paths.Count > 1000) _paths.Clear(); _paths[key] = p; } return p;   /* room for every stretch of a route across the galaxy (sim/RoutePlan.cs) */
    }
    /// <summary>The stars reachable from one, if there are only a few (an island); null if the search runs past <see cref="JumpDrive.IslandLook"/> stars, which means the island is big or there is none.</summary>
    HashSet<string>? Island(Star s, double reach)
    {
        var seen = new HashSet<string> { s.Id }; var q = new Queue<Star>(); q.Enqueue(s);
        while (q.TryDequeue(out var x)) foreach (var n in Jumps(x.Ly, reach)) if (seen.Add(n.Id)) { if (seen.Count > JumpDrive.IslandLook) return null; q.Enqueue(n); }
        return seen;
    }
    sealed class Node { public Star S = null!; public double G, F; public Node? Prev; public bool Done; }
    /// <summary>A*: by fuel the cost of a jump is its length (and a hair per jump, so ties go to fewer), the estimate the straight line; by jumps the cost is one a jump (and a hair per light year), the estimate the jumps the straight line needs at full reach. Both estimates never overstate, so short routes are the best there is; long ones weigh the estimate by <see cref="JumpDrive.Greedy"/>.
    /// With <paramref name="perLy"/> (fuel a light year) the search also carries the fuel left: a star with a station fills the tanks to <paramref name="tank"/>, no jump may burn more than is left, and a star may be reached again with more fuel left at a higher cost (the cheaper arrival is no use if it is stranded).</summary>
    Star[]? Search(Star a, Star b, double reach, bool fewest, int most, double more, double tank, double fuel, double perLy, out bool gaveUp, CancellationToken ct = default)
    {
        if (perLy > 0) return Fueled(a, b, reach, fewest, most, more, tank, fuel, perLy, out gaveUp, ct);
        gaveUp = false;
        double eps = 1e-4 / reach, D = (a.Ly - b.Ly).Length, w = D <= JumpDrive.ExactLy ? 1 : (D <= JumpDrive.FarLy ? JumpDrive.Greedy : JumpDrive.Greedier) * more;
        double H(D3 p) { double d = (p - b.Ly).Length; return fewest ? (w > 1 ? d / reach : Math.Ceiling(d / reach - 1e-9)) + eps * d : d; }
        double Cost(double ly) => fewest ? 1 + eps * ly : ly + 1e-6;
        var nodes = new Dictionary<string, Node> { [a.Id] = new Node { S = a } }; var q = new PriorityQueue<Node, (double, double, long)>(); long seq = 0; q.Enqueue(nodes[a.Id], (w * H(a.Ly), H(a.Ly), seq++)); int seen = 0;
        while (q.TryDequeue(out var n, out _))
        {
            if (n.Done) continue; n.Done = true; if (n.S.Id == b.Id) break; if (++seen > most) { gaveUp = true; Searched = seen; return null; } if ((seen & 255) == 0) ct.ThrowIfCancellationRequested();
            foreach (var s in Jumps(n.S.Ly, reach, b))
            {
                if (s.Id == n.S.Id) continue; double ly = (s.Ly - n.S.Ly).Length; double g = n.G + Cost(ly);
                if (nodes.TryGetValue(s.Id, out var o)) { if (o.Done || g >= o.G - 1e-12) continue; o.G = g; o.Prev = n; q.Enqueue(o, (g + w * H(s.Ly), H(s.Ly), seq++)); }
                else { var m = new Node { S = s, G = g, Prev = n }; nodes[s.Id] = m; q.Enqueue(m, (g + w * H(s.Ly), H(s.Ly), seq++)); }
            }
        }
        Searched = seen; if (!nodes.TryGetValue(b.Id, out var end) || !end.Done) return null; var l = new List<Star>(); for (var x = end; x != null; x = x.Prev) l.Add(x.S); l.Reverse(); return l.ToArray();
    }
}
