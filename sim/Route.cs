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
    public static List<Leg>? Route(Galaxy g, string from, string to, double mass, bool fewest = false)
    {
        var a = g.Get(from); var b = g.Get(to); if (a == null || b == null) return null; if (a.Id == b.Id) return new(); double reach = Math.Floor(Range(mass) * 100) / 100;
        var path = g.Path(a, b, reach, fewest); if (path == null) return null; var legs = new List<Leg>();
        for (int i = 1; i < path.Length; i++) { double ly = path[i - 1].To(path[i]); legs.Add(new(path[i - 1], path[i], ly, Fuel(mass, ly))); } return legs;
    }
}

public sealed partial class Galaxy
{
    readonly Dictionary<string, Star[]?> _paths = new();
    /// <summary>How many stars the last search weighed: for tests and timings.</summary>
    public int Searched;
    /// <summary>The stars of the best chain from a to b with jumps no longer than reach, a and b included; null for none. Kept for a while: the drive asks every tick.</summary>
    public Star[]? Path(Star a, Star b, double reach, bool fewest)
    {
        var key = $"{a.Id}>{b.Id}>{reach:R}>{fewest}"; lock (_paths) if (_paths.TryGetValue(key, out var have)) return have;
        var p = Search(a, b, reach, fewest, 4 * JumpDrive.IslandLook, 1, out bool gaveUp);   /* a short search first: most routes are found in it, and one from an island ends there */
        if (p == null && gaveUp && !(Island(b, reach) is { } ib && !ib.Contains(a.Id))) { p = Search(a, b, reach, fewest, JumpDrive.MostSearched, 1, out gaveUp); if (p == null && gaveUp) p = Search(a, b, reach, fewest, JumpDrive.MostSearched, 2, out _); }
        lock (_paths) { if (_paths.Count > 200) _paths.Clear(); _paths[key] = p; } return p;
    }
    /// <summary>The stars reachable from one, if there are only a few (an island); null if the search runs past <see cref="JumpDrive.IslandLook"/> stars, which means the island is big or there is none.</summary>
    HashSet<string>? Island(Star s, double reach)
    {
        var seen = new HashSet<string> { s.Id }; var q = new Queue<Star>(); q.Enqueue(s);
        while (q.TryDequeue(out var x)) foreach (var n in Within(x.Ly, reach)) if (seen.Add(n.Id)) { if (seen.Count > JumpDrive.IslandLook) return null; q.Enqueue(n); }
        return seen;
    }
    sealed class Node { public Star S = null!; public double G; public Node? Prev; public bool Done; }
    /// <summary>A*: by fuel the cost of a jump is its length (and a hair per jump, so ties go to fewer), the estimate the straight line; by jumps the cost is one a jump (and a hair per light year), the estimate the jumps the straight line needs at full reach. Both estimates never overstate, so short routes are the best there is; long ones weigh the estimate by <see cref="JumpDrive.Greedy"/>.</summary>
    Star[]? Search(Star a, Star b, double reach, bool fewest, int most, double more, out bool gaveUp)
    {
        gaveUp = false;
        double eps = 1e-4 / reach, D = (a.Ly - b.Ly).Length, w = D <= JumpDrive.ExactLy ? 1 : (D <= JumpDrive.FarLy ? JumpDrive.Greedy : JumpDrive.Greedier) * more;
        double H(D3 p) { double d = (p - b.Ly).Length; return fewest ? (w > 1 ? d / reach : Math.Ceiling(d / reach - 1e-9)) + eps * d : d; }
        double Cost(double ly) => fewest ? 1 + eps * ly : ly + 1e-6;
        var nodes = new Dictionary<string, Node> { [a.Id] = new Node { S = a } }; var q = new PriorityQueue<Node, (double, double, long)>(); long seq = 0; q.Enqueue(nodes[a.Id], (w * H(a.Ly), H(a.Ly), seq++)); Searched = 0;
        while (q.TryDequeue(out var n, out _))
        {
            if (n.Done) continue; n.Done = true; if (n.S.Id == b.Id) break; if (++Searched > most) { gaveUp = true; return null; }
            foreach (var s in Within(n.S.Ly, reach))
            {
                if (s.Id == n.S.Id) continue; double ly = (s.Ly - n.S.Ly).Length; double g = n.G + Cost(ly);
                if (nodes.TryGetValue(s.Id, out var o)) { if (o.Done || g >= o.G - 1e-12) continue; o.G = g; o.Prev = n; q.Enqueue(o, (g + w * H(s.Ly), H(s.Ly), seq++)); }
                else { var m = new Node { S = s, G = g, Prev = n }; nodes[s.Id] = m; q.Enqueue(m, (g + w * H(s.Ly), H(s.Ly), seq++)); }
            }
        }
        if (!nodes.TryGetValue(b.Id, out var end) || !end.Done) return null; var l = new List<Star>(); for (var x = end; x != null; x = x.Prev) l.Add(x.S); l.Reverse(); return l.ToArray();
    }
}
