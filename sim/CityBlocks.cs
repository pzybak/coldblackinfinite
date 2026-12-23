using System.Collections.Concurrent;
namespace ColdBlack.Sim;

/// <summary>A building in a city: its middle on the city's plane (X, Z), its half widths along the city's axes (A across, B along Z), the height above the mean radius of its footing (sunk below the lowest ground under it) and of its roof.
/// Kind is what it is built as (see <see cref="Terrain.Kinds"/>), Look picks the details of its face.</summary>
public readonly record struct Building(double X, double Z, double A, double B, double Base, double Top, int Kind, uint Look)
{
    public double High => Top - Base;
}

/// <summary>The buildings of the cities on a body. The ground is laid out in square blocks between streets, every fifth street an avenue; each block is built up according to how far into the city it is,
/// from towers on podiums in the heart, through blocks of flats and offices, to low houses and sheds at the edge, with a park here and there. The ground under a city is smoother than the land round it: it was graded.</summary>
public sealed partial class Terrain
{
    public readonly List<City> Cities = new();
    /// <summary>The widths of a street and of an avenue, m.</summary>
    public const double Street = 16, Avenue = 30;
    /// <summary>The pavement's width from the kerb to where buildings may stand, m (the ground shader draws it so).</summary>
    public const double Pavement = 4.5;
    /// <summary>What a building is built as: glass tower, concrete offices, flats, houses, sheds and works, the low podium under a tower.</summary>
    public static readonly string[] Kinds = { "glass", "offices", "flats", "houses", "works", "podium", "bridge" };
    /// <summary>The width of the street along grid line k, m: every fifth an avenue.</summary>
    public static double LineW(long k) => k % 5 == 0 ? Avenue : Street;

    /// <summary>How built up a point on a city's plane is, 0 to 1: dense in the middle, thinning out to nothing along a ragged edge, with towns along the way.</summary>
    public double Density(City c, double x, double z)
    {
        double R = c.Reach, r = Math.Sqrt(x * x + z * z) / R; if (r > City.Edge) return 0;
        double wob = Noise(x / (R * 0.9), 0.5, z / (R * 0.9), 610) * 0.6 + Noise(x / (R * 0.33), 1.5, z / (R * 0.33), 611) * 0.3, d = 1 - r / (0.9 + wob);
        return Math.Clamp(d * 1.2, 0, 1);
    }
    /// <summary>How built up the ground is at a direction from the centre: 0 outside every city.</summary>
    public double Urban(D3 n) { double u = 0; foreach (var c in Cities) if (c.Near(n)) { var (x, z) = c.Plane(n); u = Math.Max(u, Density(c, x, z)); } return u; }
    /// <summary>A block's corners on the plane: between the middle lines of its streets, less half of each.</summary>
    public static (double x0, double x1, double z0, double z1) BlockAt(long i, long j) { const double P = StarSystem.CityPitch; return (i * P + LineW(i) / 2, (i + 1) * P - LineW(i + 1) / 2, j * P + LineW(j) / 2, (j + 1) * P - LineW(j + 1) / 2); }
    /// <summary>The block a point on the plane is in, or the street beside it.</summary>
    public static (long i, long j) BlockOf(double x, double z) => ((long)Math.Floor(x / StarSystem.CityPitch), (long)Math.Floor(z / StarSystem.CityPitch));

    readonly ConcurrentDictionary<(int, long, long), Building[]> _blocks = new();
    static readonly Building[] None = Array.Empty<Building>();
    /// <summary>The buildings on one block of a city. The same everywhere; kept for a while once worked out.</summary>
    public Building[] Block(City c, long i, long j)
    {
        int ci = Cities.IndexOf(c); if (_blocks.TryGetValue((ci, i, j), out var got)) return got; if (_blocks.Count > 40000) _blocks.Clear();
        var b = Build(c, i, j); _blocks[(ci, i, j)] = b; return b;
    }
    /// <summary>The share of blocks left as parks, by the city's density there.</summary>
    static double ParkShare(double d) => d > 0.8 ? 0.03 : 0.06;
    /// <summary>Whether block (i, j) of a city is a park: inside the city, not the port's, and picked by the same first draw of its own numbers that <see cref="Build"/> makes. In a sealed city each park is under a dome (client/src/DomeView.cs).</summary>
    public bool Park(City c, long i, long j)
    {
        var (x0, x1, z0, z1) = BlockAt(i, j); double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, d = Density(c, cx, cz); if (d < 0.04 || c.PortBlock(i, j) || ArcologyAt(c, i, j) != null) return false;
        return new Rng(Rng.Hash(c.Seed, (ulong)i, (ulong)j)).Unit() < ParkShare(d);
    }
    Building[] Build(City c, long i, long j)
    {
        var (x0, x1, z0, z1) = BlockAt(i, j); x0 += Pavement; x1 -= Pavement; z0 += Pavement; z1 -= Pavement;   /* buildings stand behind the pavement */
        double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2, d = Density(c, cx, cz); if (d < 0.04) return None;
        if (c.PortBlock(i, j)) return None; if (ArcologyAt(c, i, j) is { } arc) return ArcParts(arc, i, j); double cap = c.PortCap(cx, cz);   // the port's grounds; low near it
        var r = new Rng(Rng.Hash(c.Seed, (ulong)i, (ulong)j)); if (r.Unit() < ParkShare(d)) return None;   // a park
        // the ground under the block, on a three by three grid: buildings stand on the lowest of it under them, and none goes into the sea or onto a slope
        var g = new double[3, 3]; for (int a = 0; a < 3; a++) for (int e = 0; e < 3; e++) g[a, e] = Height(c.Dir(x0 + (x1 - x0) * a / 2, z0 + (z1 - z0) * e / 2), 2);
        double G(double x, double z) { double u = Math.Clamp((x - x0) / (x1 - x0) * 2, 0, 2), v = Math.Clamp((z - z0) / (z1 - z0) * 2, 0, 2); int a = Math.Min(1, (int)u), e = Math.Min(1, (int)v); u -= a; v -= e; return (g[a, e] * (1 - u) + g[a + 1, e] * u) * (1 - v) + (g[a, e + 1] * (1 - u) + g[a + 1, e + 1] * u) * v; }
        double lift = Math.Clamp(DMath.Pow(9.81 / Math.Max(1, c.G), 0.6), 0.5, 2.2), sea = HasSea ? Sea + 1.5 : double.NegativeInfinity; var l = new List<Building>(4);
        void Put(double bx, double bz, double a, double bb, double h, int kind)
        {
            h = Math.Min(h, cap); double lo = double.MaxValue, hi = double.MinValue; foreach (var (u, v) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1), (0, 0) }) { double q = G(bx + u * a, bz + v * bb); lo = Math.Min(lo, q); hi = Math.Max(hi, q); }
            if (lo < sea || hi - lo > Math.Max(4, Math.Min(a, bb) * 0.5)) return; l.Add(new(bx, bz, a, bb, lo - 2.5, hi + h, kind, (uint)r.Next()));
        }
        double w = x1 - x0, dd = z1 - z0;
        if (d > 0.68)
        {   // the heart: one or two towers on a podium that fills the block
            Put(cx, cz, w / 2 - 0.5, dd / 2 - 0.5, r.Range(7, 13), 5);
            if (d > 0.85 && cap > c.Tall * 2.5 && r.Chance(14)) { double half = r.Range(22, 30); Put(cx, cz, half, half * r.Range(0.85, 1.15), c.Tall * r.Range(1.6, 2.5), 0); return l.ToArray(); }   // a megatower: a district in one building, standing over all the rest
            int n = r.Chance(55) ? 1 : 2, before = l.Count;
            for (int k = 0; k < n; k++) { double tx = n == 1 ? cx : x0 + w * (k + 0.5) / 2, half = n == 1 ? r.Range(15, 26) : r.Range(11, 18), h = c.Tall * (0.3 + 0.7 * DMath.Pow((d - 0.68) / 0.32, 1.3)) * r.Range(0.45, 1.0); Put(tx + r.Range(-4, 4), cz + r.Range(-6, 6), half, half * r.Range(0.7, 1.25), Math.Max(24, h), r.Chance(65) ? 0 : 1); }
            if (n == 2 && l.Count == before + 2 && r.Chance(60))
            {   // a sky bridge between the pair, well up
                var (a, b) = (l[^2], l[^1]); double y = Math.Min(a.Top, b.Top) - r.Range(0.25, 0.55) * Math.Min(a.High, b.High), x0b = a.X + a.A, x1b = b.X - b.A;
                if (x1b - x0b > 4 && y > Math.Max(a.Base, b.Base) + 30) l.Add(new((x0b + x1b) / 2, (Math.Max(a.Z - a.B, b.Z - b.B) + Math.Min(a.Z + a.B, b.Z + b.B)) / 2, (x1b - x0b) / 2 + 0.5, 3.2, y, y + 5, 6, (uint)r.Next()));
            }
        }
        else if (d > 0.4)
        {   // blocks of flats and offices round a yard, four to a block
            for (int a = 0; a < 2; a++) for (int e = 0; e < 2; e++) { if (r.Chance(8)) continue; double lx0 = x0 + w * a / 2, lz0 = z0 + dd * e / 2; Put(lx0 + w / 4, lz0 + dd / 4, w / 4 - r.Range(2, 6), dd / 4 - r.Range(2, 6), Math.Clamp(c.Tall * 0.22 * r.Range(0.5, 1.2) * (0.5 + d), 10, 70) * Math.Min(1, lift), r.Chance(40) ? 1 : 2); }
        }
        else if (d > 0.16)
        {   // houses and small flats, nine to a block, some lots empty
            for (int a = 0; a < 3; a++) for (int e = 0; e < 3; e++) { if (r.Chance(22)) continue; double lx = x0 + w * (a + 0.5) / 3, lz = z0 + dd * (e + 0.5) / 3; Put(lx + r.Range(-3, 3), lz + r.Range(-3, 3), r.Range(6, 12), r.Range(6, 12), r.Range(5, 13), r.Chance(70) ? 3 : 2); }
        }
        else
        {   // sheds, depots and works at the edge, far apart
            for (int a = 0; a < 2; a++) for (int e = 0; e < 2; e++) { if (r.Chance(45)) continue; double lx = x0 + w * (a + 0.5) / 2, lz = z0 + dd * (e + 0.5) / 2; Put(lx, lz, r.Range(12, w / 4 - 2), r.Range(10, dd / 4 - 2), r.Range(6, 14), 4); }
        }
        return l.ToArray();
    }

    /// <summary>The highest roof a ball of radius r coming straight down at unit direction n would land on, as the height of the ball's lowest point above the mean radius; minus infinity where there is no building.</summary>
    public double BuildingAt(D3 n, double r = 0)
    {
        double top = double.NegativeInfinity; if (Cities.Count == 0) return top;
        foreach (var c in Cities)
        {
            if (!c.Near(n, r + 60)) continue; var (x, z) = c.Plane(n); var (i, j) = BlockOf(x, z);
            for (long a = i - 1; a <= i + 1; a++) for (long e = j - 1; e <= j + 1; e++)
            {
                if (a != i || e != j) { var (bx0, bx1, bz0, bz1) = BlockAt(a, e); if (x < bx0 - r || x > bx1 + r || z < bz0 - r || z > bz1 + r) continue; }
                foreach (var b in Block(c, a, e)) if (Math.Abs(x - b.X) < b.A + r && Math.Abs(z - b.Z) < b.B + r && b.Top > top) top = b.Top;
            }
        }
        return top;
    }
    /// <summary>How tall the tallest building that could be near unit direction n is, m over the ground: none outside a city.</summary>
    public double Tallest(D3 n) { double t = 0; foreach (var c in Cities) if (c.Near(n, 200)) t = Math.Max(t, Math.Max(c.Tall * 2.6, c.Tall >= ArcFrom ? ArcHigh(c) + ArcClear + 20 : 0) + 20); return t; }   // megatowers stand up to two and a half times the common height, arcologies higher
    /// <summary>Every building whose footprint comes within reach of a point on a city's plane.</summary>
    public void BuildingsNear(City c, double x, double z, double reach, List<Building> into)
    {
        var (i0, j0) = BlockOf(x - reach, z - reach); var (i1, j1) = BlockOf(x + reach, z + reach);
        for (long a = i0; a <= i1; a++) for (long e = j0; e <= j1; e++) foreach (var b in Block(c, a, e)) if (Math.Abs(x - b.X) < b.A + reach && Math.Abs(z - b.Z) < b.B + reach) into.Add(b);
    }
}
