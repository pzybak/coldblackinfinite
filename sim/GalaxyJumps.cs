using System.Collections.Concurrent;
namespace ColdBlack.Sim;

/// <summary>The stars the route planner weighs as next jumps. Where space is thick (towards the core a cube can hold hundreds of stars, and a jump has hundreds to choose from), it weighs only the first <see cref="SearchCell"/> of each cube, made one by one from the cube's own hash (<see cref="Make"/>), so a route through the core makes a few stars a cube rather than all of them.
/// A cube with no more than that is weighed whole, in the same order as <see cref="InCell"/>, so routes through ordinary space are what they always were. The end of a search is always weighed, wherever it falls in its cube.</summary>
public sealed partial class Galaxy
{
    /// <summary>The most stars of one cube the route planner weighs as next jumps: about 85 within a Kestrel's reach where cubes are fuller than this.</summary>
    public const int SearchCell = 32;
    /// <summary>The planner's stars per cube are let go of past this many in all, so a route across the galaxy holds bounded memory.</summary>
    public const int SearchKeep = 800000;
    readonly ConcurrentDictionary<long, Star[]> _firsts = new(); int _firstN;

    /// <summary>The stars of a cube the planner weighs: all of them up to <see cref="SearchCell"/>, else its first <see cref="SearchCell"/>.</summary>
    public Star[] Firsts(int x, int y, int z)
    {
        if (!Inside(x, y, z)) return Array.Empty<Star>(); long key = Key(x, y, z); if (_firsts.TryGetValue(key, out var have)) return have;
        int n = CountIn(x, y, z); Star[] a;
        if (n <= SearchCell) a = InCell(x, y, z);
        else { var l = new List<Star>(SearchCell + 2); for (int k = 0; k < SearchCell; k++) if (Make(x, y, z, k) is { } s) l.Add(s); foreach (var f in _fixed) if (CellOf(f.Ly) == (x, y, z)) l.Add(f); a = l.ToArray(); }
        if (Interlocked.Add(ref _firstN, a.Length) > SearchKeep) { _firsts.Clear(); Interlocked.Exchange(ref _firstN, a.Length); } _firsts[key] = a; return a;
    }
    /// <summary>The stars the planner weighs as jumps from a point: those of <see cref="Firsts"/> within so many light years, and <paramref name="end"/> too if it is within them.</summary>
    public List<Star> Jumps(D3 at, double ly, Star? end = null)
    {
        var l = new List<Star>(); var (x0, y0, z0) = CellOf(at - new D3(ly, ly, ly)); var (x1, y1, z1) = CellOf(at + new D3(ly, ly, ly)); y0 = Math.Max(y0, -YCells); y1 = Math.Min(y1, YCells - 1); double l2 = ly * ly; bool hasEnd = end == null || (end.Ly - at).LengthSq > l2;
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) foreach (var s in Firsts(x, y, z)) if ((s.Ly - at).LengthSq <= l2) { l.Add(s); if (!hasEnd && s.Id == end!.Id) hasEnd = true; }
        if (!hasEnd) l.Add(end!); return l;
    }
}
