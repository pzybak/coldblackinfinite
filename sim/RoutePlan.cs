namespace ColdBlack.Sim;

/// <summary>What a route is asked for: from and to, and the ship as she is (mass, how her plan is weighed, her drive, tanks, fuel aboard and burn), as <see cref="JumpDrive.Route"/> takes them; and any waypoints already laid, to plan through rather than lay again.</summary>
public sealed record RouteAsk(string From, string To, double Mass, bool Fewest = false, double Drive = 1, double Tank = 0, double Fuel = 0, double Burn = 1)
{
    /// <summary>Waypoints to go through, in order (her course's own, <see cref="Ship.JumpVia"/>); more are laid past the last if it is still far from the end.</summary>
    public IReadOnlyList<string> Via { get; init; } = Array.Empty<string>();
    /// <summary>A ship's ask for a route to a star, as she is now.</summary>
    public static RouteAsk Of(Ship s, string to, bool? fewest = null) => new(s.SysId, to, JumpDrive.Mass(s), fewest ?? s.JumpFewest, s.Drive, s.FuelMax, s.Fuel, s.JumpBurn);
    /// <summary>What tells one plan from another: the ends, the reach and fuel rounded as the planner rounds them, the weighing, and the waypoints.</summary>
    public string Key => $"{From}>{To}>{Math.Floor(JumpDrive.Range(Mass, Drive) * 100)}>{Fewest}>{Tank}>{Math.Floor(Fuel / JumpDrive.FuelStep)}>{Burn}>{string.Join(",", Via)}";
}

/// <summary>A planned route: every leg from start to end with its fuel stops, the waypoints it was planned through (sent with the course, so the ship's drive plans only the stretch it is on), and its totals; or, with no <see cref="Legs"/>, why there is none.</summary>
public sealed class Course
{
    public RouteAsk Ask = null!;
    /// <summary>The jumps, in order; null when there is no way.</summary>
    public List<JumpDrive.Leg>? Legs;
    /// <summary>The waypoints between the ends, in order: stars that sell fuel about <see cref="RoutePlan.Stride"/> apart. Empty for a route short enough to plan in one go.</summary>
    public List<string> Via = new();
    /// <summary>Light years and fuel over the whole route, and the stops to fill up.</summary>
    public double Ly, Fuel; public int Stops;
    /// <summary>Why there is no route, when there is none.</summary>
    public string Why = "";
    /// <summary>How long planning took, milliseconds.</summary>
    public double Ms;
}

/// <summary>Routes across the galaxy, planned in two levels so that one of thirty thousand light years takes a second or two and little memory.
/// Up to <see cref="LongLy"/> a route is one search over the stars (<see cref="JumpDrive.Route"/>), exactly as the drive plans it. Further, a coarse way is found first over cubes of space <see cref="Sector"/> light years on a side, weighed by how many stars a jump would have to choose from there (from the galaxy's own density, no star made), and straightened.
/// Waypoints are laid along it every <see cref="Stride"/> light years, each the star nearest the way that sells fuel. The stretches between waypoints are then planned with the ordinary search, side by side on several threads: from a star that sells fuel a stretch does not depend on the fuel she arrives with, so each is planned alone and the answer is the same however the work was split. A stretch that fails is mended by moving its waypoint or dropping it.
/// The ship's drive gets the waypoints with the course and plans only the stretch to the next one, with the fuel she really has, as she goes.</summary>
public static class RoutePlan
{
    /// <summary>Routes up to this, light years, are planned in one search; longer ones through waypoints.</summary>
    public const double LongLy = 150;
    /// <summary>About this far apart, light years, along the way are the waypoints laid.</summary>
    public const double Stride = 120;
    /// <summary>The side of a cube of the coarse way, light years.</summary>
    public const double Sector = 40;
    /// <summary>How much a thin patch of stars weighs against going through it: a step costs its length times 1 + Thin / (stars a jump has to choose from there).</summary>
    public const double Thin = 2;
    /// <summary>About this share of stars sell fuel where nobody claims the space (more where somebody does): the coarse way counts on it to keep a ship that must fill up often where stars that sell fuel are close enough.</summary>
    public const double FuelShare = 0.14;
    /// <summary>The coarse way's estimate is weighted by this: a little greedy, much quicker.</summary>
    public const double CoarseGreedy = 1.25;
    /// <summary>The most cubes the coarse search may weigh before it gives up and takes the straight line.</summary>
    public const int CoarseMost = 300000;
    /// <summary>How many waypoints the drive lays at a time for a course that came without them (an old save, a job, the console).</summary>
    public const int Ahead = 4;
    /// <summary>A ship further than this, light years, from her next waypoint has left her course: the waypoints are laid again from where she is.</summary>
    public const double Astray = 3 * Stride;
    /// <summary>The drive never plans a stretch longer than this, light years, in one go: past it the course has no way.</summary>
    public const double SimMost = 400;
    /// <summary>The most stars the search for one stretch may weigh: a stretch is short, so one that needs more has no way, and saying so must not take long.</summary>
    public const int SegMost = 8000;
    /// <summary>The most waypoints a course may carry.</summary>
    public const int MostVia = 2000;
    /// <summary>Threads to plan stretches on: half the machine's, at most six.</summary>
    public static int Threads => Math.Clamp(Environment.ProcessorCount / 2, 1, 6);

    /// <summary>The way from a to b over cubes of space: points from a to b, a and b included, along which there are stars enough for a ship of this reach to jump from one to the next, and with <paramref name="tankLy"/> (how far a full tank takes her) stars that sell fuel close enough. Straight where it can be; round thin space where that is cheaper. Made from the density alone.</summary>
    public static List<D3> Coarse(Galaxy g, D3 a, D3 b, double reach, double tankLy = 0, CancellationToken ct = default)
    {
        double vol = 4.0 / 3 * Math.PI * reach * reach * reach, fvol = tankLy > 0 ? FuelShare * 4.0 / 3 * Math.PI * tankLy * tankLy * tankLy : double.MaxValue; var mul = new Dictionary<long, double>();
        static long Key(int x, int y, int z) => ((long)(x + 8192) << 28) | ((long)(z + 8192) << 14) | (long)(y + 8192);
        static (int, int, int) Cell(D3 p) => ((int)Math.Floor(p.X / Sector), (int)Math.Floor(p.Y / Sector), (int)Math.Floor(p.Z / Sector));
        static D3 Mid(int x, int y, int z) => new((x + 0.5) * Sector, (y + 0.5) * Sector, (z + 0.5) * Sector);
        double Mul(int x, int y, int z) { long k = Key(x, y, z); if (mul.TryGetValue(k, out var m)) return m; double d = g.Density(Mid(x, y, z)); m = 1 + Thin / Math.Max(d * Math.Min(vol, fvol), 0.02); mul[k] = m; return m; }
        double MulAt(D3 p) { var (x, y, z) = Cell(p); return Mul(x, y, z); }
        var (ax, ay, az) = Cell(a); var (bx, by, bz) = Cell(b); long goal = Key(bx, by, bz), start = Key(ax, ay, az);
        var best = new Dictionary<long, (double g, long prev, int x, int y, int z)> { [start] = (0, -1, ax, ay, az) }; var done = new HashSet<long>(); var q = new PriorityQueue<long, (double, long)>(); long seq = 0; q.Enqueue(start, (0, seq++)); bool found = start == goal; int seen = 0;
        while (!found && q.TryDequeue(out var k, out _))
        {
            if (!done.Add(k)) continue; if (k == goal) { found = true; break; } if (++seen > CoarseMost) break; if ((seen & 1023) == 0) ct.ThrowIfCancellationRequested();
            var n = best[k]; double mk = Mul(n.x, n.y, n.z);
            for (int dx = -1; dx <= 1; dx++) for (int dy = -1; dy <= 1; dy++) for (int dz = -1; dz <= 1; dz++)
            {
                if (dx == 0 && dy == 0 && dz == 0) continue; int x = n.x + dx, y = n.y + dy, z = n.z + dz; long nk = Key(x, y, z); if (done.Contains(nk)) continue;
                double step = Sector * Math.Sqrt(dx * dx + dy * dy + dz * dz), gg = n.g + step * (mk + Mul(x, y, z)) / 2;
                if (best.TryGetValue(nk, out var o) && o.g <= gg) continue; best[nk] = (gg, k, x, y, z); q.Enqueue(nk, (gg + CoarseGreedy * (Mid(x, y, z) - b).Length, seq++));
            }
        }
        if (!found) return new() { a, b };
        var cells = new List<D3>(); for (long k = goal; k != -1; k = best[k].prev) { var c = best[k]; cells.Add(Mid(c.x, c.y, c.z)); } cells.Reverse(); cells[0] = a; cells[^1] = b;
        // straightened: from each corner, on to the furthest cell (within a few) the straight line to which crosses no thinner space than the way it cuts off
        var outp = new List<D3> { a }; int i = 0;
        while (i < cells.Count - 1)
        {
            int j = i + 1; double worst = Math.Max(MulAt(cells[i]), MulAt(cells[j]));
            for (int c = i + 2; c < cells.Count && c <= i + 24; c++)
            {
                worst = Math.Max(worst, MulAt(cells[c])); double lim = worst * 1.02 + 0.02, len = (cells[c] - cells[i]).Length; bool clear = true;
                for (double t = Sector / 2; t < len; t += Sector / 2) if (MulAt(cells[i] + (cells[c] - cells[i]) * (t / len)) > lim) { clear = false; break; }
                if (!clear) break; j = c;
            }
            outp.Add(cells[j]); i = j;
        }
        return outp;
    }

    /// <summary>The waypoints from a point to a star: along the coarse way, evenly about <see cref="Stride"/> apart, each the star nearest the way (one that sells fuel when fuel is counted: with <paramref name="tankLy"/>, how far a full tank takes her). The first <paramref name="most"/> only, if given. Empty when the way is no longer than <see cref="LongLy"/>.</summary>
    public static List<Star> Waypoints(Galaxy g, D3 from, Star to, double reach, double tankLy, int most = int.MaxValue, int threads = 1, CancellationToken ct = default)
    {
        var way = Coarse(g, from, to.Ly, reach, tankLy, ct); bool fuel = tankLy > 0; double all = 0; for (int i = 1; i < way.Count; i++) all += (way[i] - way[i - 1]).Length; if (all <= LongLy) return new();
        int n = (int)Math.Ceiling(all / Stride); double step = all / n; var at = new List<D3>(); int seg = 1; double into = 0;
        for (int k = 1; k < n && at.Count < most; k++)
        {
            double d = k * step; while (seg < way.Count - 1 && into + (way[seg] - way[seg - 1]).Length < d) { into += (way[seg] - way[seg - 1]).Length; seg++; }
            double l = (way[seg] - way[seg - 1]).Length; at.Add(way[seg - 1] + (way[seg] - way[seg - 1]) * (l > 0 ? (d - into) / l : 0));
        }
        var got = new Star?[at.Count];
        if (threads > 1 && at.Count > 4) Parallel.For(0, at.Count, new ParallelOptions { MaxDegreeOfParallelism = threads, CancellationToken = ct }, k => got[k] = Snap(g, at[k], fuel));
        else for (int k = 0; k < at.Count; k++) { ct.ThrowIfCancellationRequested(); got[k] = Snap(g, at[k], fuel); }
        var l2 = new List<Star>(); foreach (var s in got) if (s != null && s.Id != to.Id && (l2.Count == 0 || l2[^1].Id != s.Id)) l2.Add(s); return l2;
    }
    /// <summary>The star nearest a point (that sells fuel, when <paramref name="fuel"/>), within 20 ly, not one of <paramref name="not"/>; null if none.</summary>
    public static Star? Snap(Galaxy g, D3 p, bool fuel, ICollection<string>? not = null)
    {
        foreach (var r in new[] { 2.5, 5, 10, 20 }) { int tries = 0; foreach (var (s, _) in g.Near(p, r)) { if (not != null && not.Contains(s.Id)) continue; if (!fuel || g.Fuelled(s)) return s; if (++tries > 40) break; } }
        return null;
    }

    /// <summary>Plans a route: in one search when short, through waypoints when long (see <see cref="RoutePlan"/>). Pure: the same ask gives the same course on any thread and with any <paramref name="threads"/>. <paramref name="progress"/> hears stretches done and stretches in all, from whichever thread did one.
    /// Throws <see cref="OperationCanceledException"/> if <paramref name="ct"/> is cancelled.</summary>
    public static Course Plan(Galaxy g, RouteAsk ask, CancellationToken ct = default, Action<int, int>? progress = null, int threads = 1)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew(); var c = new Course { Ask = ask }; var a = g.Get(ask.From); var b = g.Get(ask.To);
        Course End() { c.Ms = sw.Elapsed.TotalMilliseconds; if (c.Legs != null) { foreach (var l in c.Legs) { c.Ly += l.Ly; c.Fuel += l.Fuel; if (l.Refuel) c.Stops++; } } return c; }
        if (a == null || b == null) { c.Why = "No such star"; return End(); } if (a.Id == b.Id) { c.Legs = new(); return End(); }
        double reach = Math.Floor(JumpDrive.Range(ask.Mass, ask.Drive) * 100) / 100, tank = ask.Tank, heavy = ask.Mass + Math.Max(0, tank - ask.Fuel) * JumpDrive.FuelTonnes, perLy = tank > 0 ? JumpDrive.Fuel(heavy, 1) * ask.Burn : 0, start = Math.Floor(ask.Fuel / JumpDrive.FuelStep) * JumpDrive.FuelStep;
        var via = new List<Star>(); foreach (var id in ask.Via) if (g.Get(id) is { } s && s.Id != a.Id && s.Id != b.Id && (via.Count == 0 || via[^1].Id != s.Id)) via.Add(s);
        if (via.Count == 0 && a.To(b) <= LongLy) { progress?.Invoke(0, 1); c.Legs = JumpDrive.Route(g, a.Id, b.Id, ask.Mass, ask.Fewest, ask.Drive, tank, ask.Fuel, ask.Burn); if (c.Legs == null) c.Why = "No chain of stars within reach"; progress?.Invoke(1, 1); return End(); }
        var last = via.Count > 0 ? via[^1] : a; if (last.To(b) > LongLy) via.AddRange(Waypoints(g, last.Ly, b, reach, tank > 0 ? tank / perLy : 0, MostVia, threads, ct));
        var pts = new List<Star> { a }; pts.AddRange(via); pts.Add(b);
        Star[]? Seg(int i) => g.Path(pts[i], pts[i + 1], reach, ask.Fewest, tank, i == 0 ? (tank > 0 && g.Fuelled(a) ? tank : start) : tank > 0 ? tank : start, perLy, ct, i == 0 ? JumpDrive.MostSearched : SegMost);   /* past the first, each stretch starts at a star that sells fuel: on full tanks */
        int n = pts.Count - 1, doneN = 0; var paths = new List<Star[]?>(new Star[]?[n]); progress?.Invoke(0, n);
        if (threads > 1 && n > 1) Parallel.For(0, n, new ParallelOptions { MaxDegreeOfParallelism = threads, CancellationToken = ct }, i => { paths[i] = Seg(i); progress?.Invoke(Interlocked.Increment(ref doneN), n); });
        else for (int i = 0; i < n; i++) { paths[i] = Seg(i); progress?.Invoke(++doneN, n); }
        // mend the stretches that failed, in order: move the waypoint at their end to another star near it, or drop it and plan on to the next
        for (int i = 0; i < paths.Count; i++)
        {
            if (paths[i] != null) continue; bool fixd = false;
            if (i + 1 < pts.Count - 1)
            {
                var tried = new HashSet<string> { pts[i + 1].Id };
                for (int k = 0; k < 3 && !fixd; k++)
                {
                    if (Snap(g, pts[i + 1].Ly, tank > 0, tried) is not { } alt) break; tried.Add(alt.Id); var old = pts[i + 1]; pts[i + 1] = alt; var p1 = Seg(i); var p2 = p1 == null ? null : Seg(i + 1);
                    if (p1 != null && p2 != null) { paths[i] = p1; paths[i + 1] = p2; fixd = true; } else pts[i + 1] = old;
                }
                if (!fixd) { var old = pts[i + 1]; pts.RemoveAt(i + 1); var p = Seg(i); if (p != null) { paths.RemoveAt(i + 1); paths[i] = p; fixd = true; } else pts.Insert(i + 1, old); }
            }
            else if (i > 0) { var old = pts[i]; pts.RemoveAt(i); var p = Seg(i - 1); if (p != null) { paths.RemoveAt(i); paths[i - 1] = p; fixd = true; i--; } else pts.Insert(i, old); }
            if (!fixd) { c.Why = $"No way on from {pts[i].Name}"; return End(); }
        }
        var full = new List<Star>(paths[0]!); for (int i = 1; i < paths.Count; i++) for (int k = 1; k < paths[i]!.Length; k++) full.Add(paths[i]![k]);
        c.Legs = JumpDrive.Legs(g, full, ask.Mass, tank, start, perLy, ask.Burn); c.Via = pts.Skip(1).Take(pts.Count - 2).Select(s => s.Id).ToList(); return End();
    }
}
