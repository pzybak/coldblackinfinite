namespace ColdBlack.Sim;

/// <summary>The ground of a solid body: how high it stands above the mean radius in any direction, built from the body's seed alone.
/// The server uses it for collisions and every client builds its meshes from it, so no ground is ever sent over the network.
/// Directions are unit vectors in the body's own turning axes (see <see cref="World.BodyRot"/>). Plain doubles and integer hashes, no tables, so it is the same everywhere and safe on any thread.
/// Made of: a few great basins (some flooded flat and dark, like lunar maria), craters in size classes from tens of kilometres down to a few metres, ridged hills, and fine noise.</summary>
public sealed partial class Terrain
{
    /// <summary>What the ground is like at one spot: height above the mean radius in metres, and what the client needs to colour it.</summary>
    public struct Spot { public double H; /* 0 to 1: flooded basin floor, dark smooth basalt */ public double Mare; /* 0 to 1: inside or on the bright ejecta of a young crater */ public double Fresh; }

    // ---- tuning: the shapes of things
    /// <summary>Number of crater size classes, and how much smaller each is than the one before.</summary>
    public const int Classes = 13; public const double Step = 0.46;
    /// <summary>The smallest crater radius in metres, and the shortest wavelength of the fine noise. Nothing finer exists in the ground.</summary>
    public const double FinestCrater = 4, FinestNoise = 3;
    /// <summary>Roughness of the fine noise: its amplitude as a fraction of its wavelength, in the highlands and on the flooded plains.</summary>
    public const double Rough = 0.0042, RoughMare = 0.0016;

    public readonly double R; public readonly bool Icy;
    /// <summary>No point of the ground is further than this from the mean radius, above or below. Anything higher than R + Relief is clear of the ground without asking.</summary>
    public readonly double Relief;
    /// <summary>A closer guess at the highest ground: sampled, plus everything finer than the sampling could add. For drawing (where a sun ray clears all ground), not for collisions.</summary>
    public readonly double Peak;
    readonly ulong _seed; readonly double _top; /* radius of the largest crater class's cells */ readonly double[] _cell = new double[Classes];
    readonly (D3 c, double ang, double depth, double rim, bool flood)[] _basins;
    readonly double _wave0; readonly int _octaves;

    public Terrain(Body b) : this(b.R, Rng.Hash((ulong)b.Seed, (ulong)b.Id + 1000), b.Kind == BodyKind.Ice) { }
    public Terrain(double r, ulong seed, bool icy = false)
    {
        R = r; _seed = seed; Icy = icy; var g = new Rng(Rng.Hash(seed, "basins"));
        // the largest ordinary craters are a few percent of the body, at most about 60 km across the rim
        double big = Math.Min(R * 0.04, 60000); _top = big / 0.3; for (int k = 0; k < Classes; k++) _cell[k] = _top * Math.Pow(Step, k);
        int nb = (int)g.Int(2, 5); _basins = new (D3, double, double, double, bool)[nb];
        for (int i = 0; i < nb; i++) { var c = new D3(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)).Norm(); double ang = g.Range(0.12, 0.34), depth = Math.Min(R * 0.003, 6000) * g.Range(0.6, 1.0); _basins[i] = (c, ang, depth, depth * g.Range(0.25, 0.45), g.Chance(70)); }
        _wave0 = Math.Min(R * 0.06, 90000); _octaves = 0; for (double w = _wave0; w >= FinestNoise; w *= 0.5) _octaves++;
        double relief = 0; foreach (var x in _basins) relief = Math.Max(relief, x.depth + x.rim); for (int k = 0; k < Classes; k++) { var (d, rim) = Bowl(_cell[k] * 0.3, 0); relief += d + rim; } relief += _wave0 * Rough * 2.2 + 400 * Rough * 2.6 * 2;
        Relief = relief;
        var q = new Rng(seed); double top = -1e9; for (int i = 0; i < 3000; i++) top = Math.Max(top, Height(new D3(q.Range(-1, 1), q.Range(-1, 1), q.Range(-1, 1)).Norm(), 2000)); Peak = Math.Min(Relief, top + Finer(2000) + 200);
    }

    /// <summary>Height above the mean radius in metres, straight down the unit direction n. Collisions ask with detail 0.</summary>
    public double Height(D3 n, double detail = 0) => At(n, detail).H;
    /// <summary>The ground at unit direction n. Detail is the size in metres of the smallest thing wanted: a distant mesh asks for less and gets it faster.</summary>
    public Spot At(D3 n, double detail = 0)
    {
        double h = 0, mare = 0, fresh = 0; var p = n * R;
        // great basins: shallow bowls hundreds of kilometres across; most were flooded flat with dark lava long after they formed
        foreach (var (c, ang, depth, rim, flood) in _basins)
        {
            double d = (n - c).Length / ang; if (d >= 1.6) continue; double s = d < 1 ? Math.Max(0, (d - 0.55) / 0.45) : 0, bowl = d < 1 ? rim - (depth + rim) * (1 - s * s) : rim * Sq(1 - (d - 1) / 0.6);
            h += bowl; if (flood) mare = Math.Max(mare, Smooth(0.98, 0.7, d));
        }
        if (mare > 0) h = h * (1 - mare) + (-0.55 * _basinDepthAt(n)) * mare;   // the lava sets level, below the old rim
        // hills and fine roughness: ridged at the largest wavelengths, plain noise below; the flooded plains are smoother but wrinkled
        double w = _wave0; for (int o = 0; o < _octaves && w >= Math.Max(FinestNoise, detail * 2); o++, w *= 0.5)
        {
            double v = Noise(p.X / w, p.Y / w, p.Z / w, (ulong)o); double amp = w * (Rough + (RoughMare - Rough) * mare) * (w < 400 ? 2.6 : 1);   /* metre-scale ground is rougher: regolith over rubble */
            if (o < 3) { double rr = 1 - Math.Abs(v) * 1.6; v = rr * rr * Math.Sign(rr) - 0.3; }
            if (w < 2000 && w > 200 && mare > 0) amp += w * 0.004 * mare * Math.Max(0, Noise(p.X / w * 0.5, p.Y / w * 0.5, p.Z / w * 0.5, 99UL) - 0.15);   // wrinkle ridges on the plains
            h += v * amp;
        }
        // craters by size class, each class in a 3D grid of cells over the body; a crater only reaches half a cell from its centre, so the eight cells round a point are all that can touch it
        for (int k = 0; k < Classes; k++)
        {
            double L = _cell[k]; if (L * 0.3 < Math.Max(detail, FinestCrater)) break; ulong cs = Rng.Hash(_seed, (ulong)k + 7);
            double qx = p.X / L - 0.5, qy = p.Y / L - 0.5, qz = p.Z / L - 0.5; long ix = (long)Math.Floor(qx), iy = (long)Math.Floor(qy), iz = (long)Math.Floor(qz);
            // the flooded plains are younger: the big craters that pocked the highlands are under the lava, the small ones came later
            int keep = (int)(220 * (1 - mare * Math.Clamp((L - 3000) / 30000, 0, 0.85)));
            for (int c = 0; c < 8; c++)
            {
                long cx = ix + (c & 1), cy = iy + (c >> 1 & 1), cz = iz + (c >> 2); double ax = cx * L, ay = cy * L, az = cz * L;
                // only a cell the surface passes through can hold a crater
                double nx = ax > 0 ? ax : ax + L < 0 ? ax + L : 0, ny = ay > 0 ? ay : ay + L < 0 ? ay + L : 0, nz = az > 0 ? az : az + L < 0 ? az + L : 0, fx = Math.Max(Math.Abs(ax), Math.Abs(ax + L)), fy = Math.Max(Math.Abs(ay), Math.Abs(ay + L)), fz = Math.Max(Math.Abs(az), Math.Abs(az + L));
                if (nx * nx + ny * ny + nz * nz > R * R || fx * fx + fy * fy + fz * fz < R * R) continue;
                ulong hh = Hash(cx, cy, cz, cs); if ((int)(hh & 255) >= keep) continue;
                double ox = ax + U(hh, 8) * L, oy = ay + U(hh, 21) * L, oz = az + U(hh, 34) * L; double f = R / Math.Sqrt(ox * ox + oy * oy + oz * oz); ox *= f; oy *= f; oz *= f;
                double dx = p.X - ox, dy = p.Y - oy, dz = p.Z - oz, d2 = dx * dx + dy * dy + dz * dz; if (d2 >= L * L * 0.2304) continue;   // beyond the reach of the largest crater this class can have
                if (ox < ax || ox >= ax + L || oy < ay || oy >= ay + L || oz < az || oz >= az + L) continue;   // its spot on the surface has to lie in its own cell
                double hr = ((hh >> 47) & 255) / 256.0, r = L * (0.07 + 0.23 * hr * hr); if (d2 >= r * r * 2.56) continue;
                double d = Math.Sqrt(d2) / r, age = ((hh >> 55) & 255) / 256.0; var (depth, rim) = Bowl(r, age); double peak = r > 18000 ? depth * 0.55 * Math.Min(1, (r - 18000) / 15000) : 0, fl = Math.Clamp((r - 3000) / 25000, 0, 1) * 0.5;
                if (d < 1) { double s = Math.Max(0, (d - fl) / (1 - fl)); h += rim - (depth + rim) * (1 - s * s) + peak * Math.Exp(-d * d * 40); } else h += rim * Sq(1 - (d - 1) / 0.6);
                double young = Math.Max(0, 1 - age * 3.5); if (young > 0) fresh = Math.Max(fresh, young * young * Smooth(1.6, 0.9, d));
            }
        }
        return new() { H = h, Mare = mare, Fresh = fresh };
    }
    double _basinDepthAt(D3 n) { double m = 0; foreach (var (c, ang, depth, _, flood) in _basins) if (flood && (n - c).Length < ang) m = Math.Max(m, depth); return m; }
    /// <summary>Depth below the old ground and rim height of a crater of radius r: deep bowls when small, shallow flat floors when large; age wears both down.</summary>
    static (double depth, double rim) Bowl(double r, double age) { double t = Math.Clamp((r - 3000) / 25000, 0, 1), wear = 1 - 0.6 * age; return (r * (0.33 - 0.24 * t) * wear, r * (0.075 - 0.045 * t) * (1 - 0.75 * age)); }

    /// <summary>Patchiness of the surface's brightness, about -1 to 1, for drawing only: soil of slightly different age and make-up in patches from kilometres down to metres.</summary>
    public double Tone(D3 n, double detail = 0) { var p = n * R; double t = 0, a = 1; for (double w = 30000; w >= 6 && w >= detail * 2; w *= 0.25, a *= 0.75) t += Noise(p.X / w, p.Y / w, p.Z / w, 200UL + (ulong)w) * a; return t; }
    /// <summary>How far the full ground can stand above or below what <see cref="At"/> gives at this detail: everything finer, added up as if it all lined up.</summary>
    public double Finer(double detail)
    {
        double b = 0; for (int k = 0; k < Classes; k++) { double r = _cell[k] * 0.3; if (r < Math.Max(detail, FinestCrater) && r >= FinestCrater) { var (d, rim) = Bowl(r, 0); b += (d + rim) * 2; } }
        for (double w = _wave0; w >= FinestNoise; w *= 0.5) if (w < detail * 2) b += w * (Rough * (w < 400 ? 2.6 : 1) + 0.004); return b;
    }
    /// <summary>The ground's outward normal at unit direction n, from heights a step of about e metres apart.</summary>
    public D3 Normal(D3 n, double e = 1, double detail = 0)
    {
        var t1 = n.Perp(); var t2 = n.Cross(t1); double a = e / R; var n1 = (n + t1 * a).Norm(); var n2 = (n + t2 * a).Norm();
        var p0 = n * (R + Height(n, detail)); var p1 = n1 * (R + Height(n1, detail)); var p2 = n2 * (R + Height(n2, detail)); var nn = (p1 - p0).Cross(p2 - p0).Norm(); return nn.Dot(n) < 0 ? -nn : nn;
    }

    // ---- noise: gradient noise on an integer lattice, hashed with the body's seed
    static double Sq(double x) => x * x;
    static double Smooth(double a, double b, double x) { double t = Math.Clamp((x - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }
    static double U(ulong h, int shift) => ((h >> shift) & 0x1FFF) / 8192.0;
    static ulong Hash(long x, long y, long z, ulong s)
    {
        ulong h = s + (ulong)x * 0x9E3779B97F4A7C15UL; h ^= h >> 29; h = (h + (ulong)y) * 0xBF58476D1CE4E5B9UL; h ^= h >> 31; h = (h + (ulong)z) * 0x94D049BB133111EBUL; h ^= h >> 32; h *= 0xD6E8FEB86659FD93UL; return h ^ (h >> 29);
    }
    static readonly double[] Gx = { 1, -1, 1, -1, 1, -1, 1, -1, 0, 0, 0, 0, 1, -1, 0, 0 }, Gy = { 1, 1, -1, -1, 0, 0, 0, 0, 1, -1, 1, -1, 1, 1, -1, -1 }, Gz = { 0, 0, 0, 0, 1, 1, -1, -1, 1, 1, -1, -1, 0, 0, 1, -1 };
    double Noise(double x, double y, double z, ulong oct)
    {
        uint s = (uint)(_seed ^ _seed >> 32) + (uint)oct * 0x9E3779B9u; double fx = Math.Floor(x), fy = Math.Floor(y), fz = Math.Floor(z); uint ix = (uint)(long)fx, iy = (uint)(long)fy, iz = (uint)(long)fz; x -= fx; y -= fy; z -= fz;
        double u = x * x * x * (x * (x * 6 - 15) + 10), v = y * y * y * (y * (y * 6 - 15) + 10), w = z * z * z * (z * (z * 6 - 15) + 10);
        uint hx0 = ix * 0x8da6b343u, hx1 = hx0 + 0x8da6b343u, hy0 = iy * 0xd8163841u, hy1 = hy0 + 0xd8163841u, hz0 = iz * 0xcb1ab31fu ^ s, hz1 = (iz + 1) * 0xcb1ab31fu ^ s;
        double g000 = G(hx0 ^ hy0 ^ hz0, x, y, z), g100 = G(hx1 ^ hy0 ^ hz0, x - 1, y, z), g010 = G(hx0 ^ hy1 ^ hz0, x, y - 1, z), g110 = G(hx1 ^ hy1 ^ hz0, x - 1, y - 1, z), g001 = G(hx0 ^ hy0 ^ hz1, x, y, z - 1), g101 = G(hx1 ^ hy0 ^ hz1, x - 1, y, z - 1), g011 = G(hx0 ^ hy1 ^ hz1, x, y - 1, z - 1), g111 = G(hx1 ^ hy1 ^ hz1, x - 1, y - 1, z - 1);
        double x0 = g000 + u * (g100 - g000), x1 = g010 + u * (g110 - g010), x2 = g001 + u * (g101 - g001), x3 = g011 + u * (g111 - g011), y0 = x0 + v * (x1 - x0), y1 = x2 + v * (x3 - x2); return (y0 + w * (y1 - y0)) * 0.5;
    }
    static double G(uint h, double x, double y, double z) { h ^= h >> 15; h *= 0x2c1b3c6du; h ^= h >> 12; h *= 0x297a2d39u; int i = (int)(h >> 28); return Gx[i] * x + Gy[i] * y + Gz[i] * z; }
}
