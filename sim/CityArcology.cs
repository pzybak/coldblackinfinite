using System.Collections.Concurrent;
namespace ColdBlack.Sim;

/// <summary>An arcology: a district built as one building, three blocks by three, standing on a pier in each block with the streets running on under its deck.
/// I, J is its first block; Ground the height of its lowest footing (as <see cref="Building.Base"/>), Deck the height of the deck's underside, Top the height of its crown, all above the body's mean radius.
/// Shape is how it rises: 0 in setbacks to a crown, 1 as four towers joined near the top round a taller one in the middle.</summary>
public readonly record struct Arcology(long I, long J, double Ground, double Deck, double Top, int Shape, uint Look)
{
    public double High => Top - Deck;
}

public sealed partial class Terrain
{
    /// <summary>An arcology's width in blocks, and the clear height under its deck over the street, m.</summary>
    public const int ArcSpan = 3, ArcEvery = 9; public const double ArcClear = 30;
    /// <summary>The least common height of a city that builds arcologies, m: only big cities do.</summary>
    public const double ArcFrom = 60;
    readonly ConcurrentDictionary<(int, long, long), Arcology?> _arcs = new();
    /// <summary>The arcology block (i, j) of a city is part of, if any. There is at most one in each square of <see cref="ArcEvery"/> blocks, set somewhere inside it so that two are never side by side. The same everywhere; kept once worked out.</summary>
    public Arcology? ArcologyAt(City c, long i, long j)
    {
        long si = (long)Math.Floor(i / (double)ArcEvery), sj = (long)Math.Floor(j / (double)ArcEvery); ulong h = Rng.Hash(c.Seed, (ulong)si * 31 + 7, (ulong)sj * 17 + 3);
        long ai = Inner(si * ArcEvery + 1, h % 5), aj = Inner(sj * ArcEvery + 1, h / 5 % 5); if (i < ai || i >= ai + ArcSpan || j < aj || j >= aj + ArcSpan) return null; int ci = Cities.IndexOf(c);
        if (_arcs.TryGetValue((ci, ai, aj), out var got)) return got; if (_arcs.Count > 20000) _arcs.Clear(); var a = MakeArc(c, ai, aj, h); _arcs[(ci, ai, aj)] = a; return a;
    }
    /// <summary>The first block of an arcology from `from`, about `pick` blocks on: one whose two inner street lines are not avenues, so the flyers' lanes over the avenues (client/src/TrafficView.cs) never run into it.</summary>
    static long Inner(long from, ulong pick) { for (int o = 0; o < 5; o++) { long a = from + (long)((pick + (ulong)o) % 5); if (((a + 1) % 5 + 5) % 5 != 0 && ((a + 2) % 5 + 5) % 5 != 0) return a; } return from; }
    /// <summary>How high a city's arcologies stand over their deck, m: four times its common height, within reason.</summary>
    public static double ArcHigh(City c) => Math.Clamp(c.Tall * 4, 280, 1400);
    /// <summary>Whether an arcology stands on the nine blocks from (ai, aj): only in the dense heart of a big city, away from the port, on level dry ground, and then about one site in two.</summary>
    Arcology? MakeArc(City c, long ai, long aj, ulong seed)
    {
        if (c.Tall < ArcFrom) return null; var r = new Rng(seed); if (!r.Chance(45)) return null; const double P = StarSystem.CityPitch; double H = ArcHigh(c);
        for (long i = ai; i < ai + ArcSpan; i++) for (long j = aj; j < aj + ArcSpan; j++)
        {
            var (x0, x1, z0, z1) = BlockAt(i, j); double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2; if (c.PortBlock(i, j) || Density(c, cx, cz) < 0.74 || c.PortCap(cx, cz) < H * 1.2) return null;
        }
        double lo = double.MaxValue, hi = double.MinValue, sea = HasSea ? Sea + 1.5 : double.NegativeInfinity;
        for (int a = 0; a <= 6; a++) for (int e = 0; e <= 6; e++) { double h = Height(c.Dir((ai + a * 0.5) * P, (aj + e * 0.5) * P), 2); lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
        if (lo < sea || hi - lo > 9) return null;
        return new Arcology(ai, aj, lo - 2.5, hi + ArcClear, hi + ArcClear + H, r.Chance(50) ? 0 : 1, (uint)r.Next());
    }
    /// <summary>An arcology's outline on the city's plane: from the building line of its first blocks to that of its last.</summary>
    public static (double x0, double x1, double z0, double z1) ArcOutline(Arcology a) { var (x0, _, z0, _) = BlockAt(a.I, a.J); var (_, x1, _, z1) = BlockAt(a.I + ArcSpan - 1, a.J + ArcSpan - 1); return (x0 + Pavement, x1 - Pavement, z0 + Pavement, z1 - Pavement); }
    /// <summary>The parts of an arcology on one of its blocks: the pier under that block, and every part of the building above the deck, which stands over all nine blocks and is listed on each of them,
    /// so that whatever looks only at a block finds what is over it. Drawers take each part once, on the block its middle is in.</summary>
    static Building[] ArcParts(Arcology a, long i, long j)
    {
        var l = new List<Building>(12); var (x0, x1, z0, z1) = BlockAt(i, j); var (X0, X1, Z0, Z1) = ArcOutline(a); double cx = (X0 + X1) / 2, cz = (Z0 + Z1) / 2, S = (X1 - X0) / 2, D = a.Deck, H = a.High; uint k = a.Look;
        /* a number whose top twelve bits are the arcology's own (its parts are coloured alike), and whose last two digits pick the shape it is drawn in (client/src/CityView.cs Form): under 14 a plain block, 55 to 74 a drum */
        uint L(int n, bool drum = false) { uint h = (k & 0xFFF00000u) | (1000 + (uint)(Rng.Hash(k, (ulong)n, 5) % 1000000)); return h - h % 100 + (uint)(drum ? 60 : 5); }
        void Part(double x, double z, double half, double half2, double b, double t, int kind, int n, bool drum = false) => l.Add(new(x, z, half, half2, b, t, kind, L(n, drum)));
        l.Add(new((x0 + x1) / 2, (z0 + z1) / 2, (x1 - x0) / 2 - Pavement, (z1 - z0) / 2 - Pavement, a.Ground, D + 1, 5, L(100 + (int)((i - a.I) * 3 + j - a.J))));   /* the pier: a podium filling its block up to the deck */
        Part(cx, cz, S, S, D, D + H * 0.14, 1, 1);   /* the deck, over the whole of it */
        if (a.Shape == 0)
        {   /* in setbacks, dwellings and offices by turns, to a glass crown */
            Part(cx, cz, S * 0.82, S * 0.82, D + H * 0.14, D + H * 0.34, 2, 2); Part(cx, cz, S * 0.64, S * 0.64, D + H * 0.34, D + H * 0.52, 0, 3); Part(cx, cz, S * 0.47, S * 0.47, D + H * 0.52, D + H * 0.7, 2, 4);
            Part(cx, cz, S * 0.3, S * 0.3, D + H * 0.5, D + H, 0, 5, true);
        }
        else
        {   /* four towers at the corners, a band of floors spanning them near the top, and a taller drum in the middle */
            double t = S * 0.27, o = S - t; foreach (var (u, v, n) in new[] { (-1, -1, 2), (1, -1, 3), (-1, 1, 4), (1, 1, 5) }) Part(cx + u * o, cz + v * o, t, t, D + H * 0.14, D + H * 0.78, 0, n);
            Part(cx, cz, S, S, D + H * 0.74, D + H * 0.84, 1, 6); Part(cx, cz, S * 0.26, S * 0.26, D + H * 0.14, D + H, 0, 7, true);
        }
        return l.ToArray();
    }
}
