namespace ColdBlack.Sim;

/// <summary>A rock lying on a body's ground. N is its direction from the body's centre (body axes), Ground the height of the ground under it; A, B and C are its half sizes along its own two level axes and up, Yaw how it is turned, and Mid how far its middle stands over the ground. Look picks its shape; Fresh, Mare and Tone colour it.</summary>
public readonly record struct Boulder(D3 N, double Ground, double A, double B, double C, double Yaw, double Mid, int Look, double Fresh, double Mare)
{
    /// <summary>The rock's level axes: along A, and along B.</summary>
    public (D3 a, D3 b) Axes() { var e1 = N.Perp(); var e2 = N.Cross(e1); return (e1 * DMath.Cos(Yaw) + e2 * DMath.Sin(Yaw), e2 * DMath.Cos(Yaw) - e1 * DMath.Sin(Yaw)); }
    public double Wide => Math.Max(A, B);
    /// <summary>Height of its highest point above the mean radius.</summary>
    public double Top => Ground + Mid + C;
}

/// <summary>Loose rock on the ground, from pebbles to boulders of several metres, worked out from the body's seed like the ground itself: the same rocks for the server, every client and the pictures, with nothing stored or sent.
/// Each size class has a grid of cells on the six faces of a cube round the body, and a cell holds one rock or none. Rocks are few on old ground and crowd round young craters, which threw them out.
/// Pebbles and stones are only drawn; classes from FirstSolid up are solid to feet, landing gear and hulls.</summary>
public sealed partial class Terrain
{
    // ---- tuning: each class's cell (m), smallest and largest width (m), and how many cells in a hundred hold a rock on old ground
    public static readonly (double cell, double min, double max, double share)[] RockClasses = { (0.8, 0.05, 0.2, 0.5), (4, 0.2, 0.6, 0.35), (20, 0.6, 2.4, 0.16), (110, 2.4, 7, 0.10) };
    /// <summary>The first class that is solid.</summary>
    public const int FirstSolid = 2;
    /// <summary>No rock's top stands further than this over the ground under it, m.</summary>
    public const double RockHigh = 5;

    static readonly (D3 n, D3 u, D3 v)[] Cube = { (D3.Right, D3.Up, new(0, 0, 1)), (-D3.Right, new(0, 0, 1), D3.Up), (D3.Up, new(0, 0, 1), D3.Right), (-D3.Up, D3.Right, new(0, 0, 1)), (new(0, 0, 1), D3.Right, D3.Up), (new(0, 0, -1), D3.Up, D3.Right) };

    /// <summary>Adds the rocks of a class whose middles lie within reach metres of the ground at unit direction n.</summary>
    public void Rocks(D3 n, double reach, int cls, List<Boulder> into)
    {
        var (cell, min, max, share) = RockClasses[cls]; long cells = (long)Math.Ceiling(R * Math.PI / 2 / cell); double far2 = reach * reach / (R * R), pad = (reach * 1.5 / R + 1e-12) * 4 / Math.PI; ulong seed = Rng.Hash(_seed, (ulong)cls + 500);   /* a cube's cells shrink to 1 / 1.41 of their size at worst, so reach spans at most that many more */
        for (int f = 0; f < 6; f++)
        {
            var (fn, fu, fv) = Cube[f]; double z = n.Dot(fn); if (z < 0.5) continue; double a = DMath.Atan(n.Dot(fu) / z) * 4 / Math.PI, b = DMath.Atan(n.Dot(fv) / z) * 4 / Math.PI; if (Math.Abs(a) > 1 + pad || Math.Abs(b) > 1 + pad) continue;
            long x0 = Cell(a - pad), x1 = Cell(a + pad), y0 = Cell(b - pad), y1 = Cell(b + pad); long Cell(double q) => Math.Clamp((long)Math.Floor((q + 1) / 2 * cells), 0, cells - 1);
            for (long x = x0; x <= x1; x++) for (long y = y0; y <= y1; y++)
            {
                ulong h = Hash(x, y, f, seed); double roll = U(h, 0); if (roll > 0.9) continue; double ca = -1 + 2 * (x + 0.1 + 0.8 * U(h, 13)) / cells, cb = -1 + 2 * (y + 0.1 + 0.8 * U(h, 26)) / cells;
                var d = (fn + fu * DMath.Tan(ca * Math.PI / 4) + fv * DMath.Tan(cb * Math.PI / 4)).Norm(); if ((d - n).LengthSq > far2 || Flats.Count > 0 && Levelled(d) || Cities.Count > 0 && Urban(d) > 0.03) continue;
                var s = At(d); var p = d * R; double clump = Noise(p.X / 90, p.Y / 90, p.Z / 90, 300UL + (ulong)cls); if (roll > Math.Min(0.9, share * Math.Max(0.15, 1 + 2.5 * clump) * (1 - 0.3 * s.Mare) + s.Fresh * 0.8)) continue;
                ulong g = Hash(y, x, f, seed ^ 0x5bd1e995UL); double q = U(g, 0), w = min * DMath.Pow(max / min, q * q) / 2 /* most are near the small end */, c = w * (0.5 + 0.35 * U(g, 13));
                into.Add(new(d, s.H, w, w * (0.65 + 0.35 * U(g, 26)), c, U(g, 39) * Math.Tau, c * (0.45 * U(h, 39) - 0.05), (int)(g >> 52 & 0xFF), s.Fresh, s.Mare));
            }
        }
    }
    [ThreadStatic] static List<Boulder>? _rocks;
    /// <summary>The solid rock whose top is highest where a ball of radius r, coming straight down at unit direction n, would touch; and that height, as the height above the mean radius of the ball's lowest point. Null if there is only ground there.</summary>
    public (Boulder rock, double top)? RockAt(D3 n, double r = 0)
    {
        var l = _rocks ??= new(); (Boulder, double)? best = null; double bt = double.MinValue;
        for (int k = FirstSolid; k < RockClasses.Length; k++)
        {
            l.Clear(); Rocks(n, RockClasses[k].max / 2 + r, k, l);
            foreach (var s in l)
            {
                var (a, b) = s.Axes(); var d = (n - s.N) * R; double x = d.Dot(a), y = d.Dot(b), e = Math.Sqrt(x * x / (s.A * s.A) + y * y / (s.B * s.B)), off = 0, top;
                if (e > 0.9) { if (r <= 0 && e >= 1) continue; if (r > 0) { off = Math.Sqrt(x * x + y * y) * (1 - 0.9 / e); if (off >= r) continue; e = 0.9; } }   /* beside it: the ball's side meets the rock's shoulder */
                top = s.Ground + s.Mid + s.C * Math.Sqrt(1 - e * e) - (r - Math.Sqrt(Math.Max(0, r * r - off * off))); if (top > bt) { bt = top; best = (s, top); }
            }
        }
        return best;
    }
    /// <summary>What stops something coming straight down at unit direction n, as height above the mean radius: the ground, or a solid rock on it. For a ball, give its radius; the answer is for its lowest point.</summary>
    public double Solid(D3 n, double r = 0) { double h = Height(n); if (RockAt(n, r) is { } k && k.top > h) h = k.top; return Cities.Count > 0 ? Math.Max(h, BuildingAt(n, r)) : h; }
    /// <summary>How high the tallest solid rock within reach stands over its ground, or 0: what somebody choosing a landing spot wants to know.</summary>
    public double Rubble(D3 n, double reach) { var l = new List<Boulder>(); for (int k = FirstSolid; k < RockClasses.Length; k++) Rocks(n, reach + RockClasses[k].max / 2, k, l); double m = 0; foreach (var s in l) m = Math.Max(m, s.Top - s.Ground); return m; }
}
