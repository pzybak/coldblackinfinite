namespace ColdBlack.Sim;

/// <summary>A city sealed in from air its people cannot breathe keeps its pavements under glass and its parks under domes (drawn by client/src/StreetView.cs and client/src/DomeView.cs).
/// The air under them is kept at a pressure people breathe; the gallery glass on the kerb is solid, with a lock where each crossing comes over the road.</summary>
public partial class Terrain
{
    /// <summary>How far in from the kerb the gallery glass stands, m; how high its roof is; where along a block's side the locks are, from each end, and their half width.</summary>
    public const double GalleryIn = 0.3, GalleryHigh = 4.8, LockAt = 2.6, LockHalf = 1.25;
    /// <summary>How high a park's dome rises for its radius, and how far in from the pavement its foot stands, m.</summary>
    public const double DomeRise = 0.5, DomeInset = 1.5;

    /// <summary>The four sides of block (i, j) that have a pavement along a road: start corner, the way along, length, and the way out to the road (a unit on the plane). A side facing the port's grounds has none.</summary>
    public static IEnumerable<(double sx, double sz, double ax, double az, double len, double ox, double oz)> Sides(City c, long i, long j)
    {
        var (x0, x1, z0, z1) = BlockAt(i, j);
        foreach (var (sx, sz, ax, az, len) in new[] { (x0, z0, 1.0, 0.0, x1 - x0), (x1, z1, -1.0, 0.0, x1 - x0), (x1, z0, 0.0, 1.0, z1 - z0), (x0, z1, 0.0, -1.0, z1 - z0) })
        {
            double ox = az, oz = -ax, mx = sx + ax * len / 2, mz = sz + az * len / 2; if (c.InGrounds(mx + ox * 3, mz + oz * 3)) continue;
            yield return (sx, sz, ax, az, len, ox, oz);
        }
    }
    /// <summary>Whether block (i, j) is built up enough to have its pavements furnished (and, in a sealed city, glazed). The port's grounds have no pavement, so no gallery fences their lawns off from the streets.</summary>
    public bool Furnished(City c, long i, long j) { if (c.PortBlock(i, j)) return false; var (x0, x1, z0, z1) = BlockAt(i, j); return Density(c, (x0 + x1) / 2, (z0 + z1) / 2) >= 0.05; }
    /// <summary>The gallery glass along the kerbs of block (i, j) of a sealed city, as wall segments on the plane (from, to), the gaps for the locks left out.</summary>
    public void Glass(City c, long i, long j, Action<double, double, double, double> wall)
    {
        if (!c.Sealed || !Furnished(c, i, j)) return;
        foreach (var (sx, sz, ax, az, len, ox, oz) in Sides(c, i, j))
            foreach (var (a, b) in new[] { (GalleryIn, LockAt - LockHalf), (LockAt + LockHalf, len - LockAt - LockHalf), (len - LockAt + LockHalf, len - GalleryIn) })
                if (b > a) wall(sx + ax * a - ox * GalleryIn, sz + az * a - oz * GalleryIn, sx + ax * b - ox * GalleryIn, sz + az * b - oz * GalleryIn);
    }
    /// <summary>How high the glazed link from a park's gallery into its dome is, m, and how high the solid foot of a dome's glass is (above it a ball of a person or a rover cannot reach).</summary>
    public const double LinkHigh = 2.6, DomeFoot = 3.0;
    /// <summary>The stretches of a block's building line, as (side, from, to) along its sides (numbered as <see cref="Sides"/> takes them), where no building fronts the gallery and its back is glazed instead.
    /// In a park the whole line is glazed but for the doorway in the middle of each side into the link to its dome. Empty outside a sealed city.</summary>
    public List<(int k, double a, double b)> Backs(City c, long i, long j)
    {
        var l = new List<(int, double, double)>(); if (!c.Sealed || !Furnished(c, i, j)) return l; var bl = Block(c, i, j); bool park = Dome(c, i, j) != null; int k = -1;
        foreach (var (sx, sz, ax, az, len, ox, oz) in AllSides(i, j))
        {
            k++; { double mx = sx + ax * len / 2, mz = sz + az * len / 2; if (c.InGrounds(mx + ox * 3, mz + oz * 3)) continue; }
            var open = new List<(double a, double b)> { (Pavement, len - Pavement) }; double line = sx * ox + sz * oz - Pavement;
            void Cut(double a, double b) { for (int q = open.Count - 1; q >= 0; q--) { var (u, v) = open[q]; if (b <= u || a >= v) continue; open.RemoveAt(q); if (b < v) open.Insert(q, (b, v)); if (a > u) open.Insert(q, (u, a)); } }
            if (park) { Cut(len / 2 - LockHalf, len / 2 + LockHalf); }
            else foreach (var b in bl)
            {
                if (b.Kind == 6) continue; double face = b.X * ox + b.Z * oz + Math.Abs(ox) * b.A + Math.Abs(oz) * b.B; if (Math.Abs(face - line) > 1.5) continue;
                double mid = (b.X - sx) * ax + (b.Z - sz) * az, half = Math.Abs(ax) * b.A + Math.Abs(az) * b.B; Cut(mid - half + 0.3, mid + half - 0.3);
            }
            foreach (var (a, b) in open) if (b - a > 0.5) l.Add((k, a, b));
        }
        return l;
    }
    /// <summary>The four sides of block (i, j), whether a road runs along them or not, as <see cref="Sides"/> gives them.</summary>
    static (double sx, double sz, double ax, double az, double len, double ox, double oz)[] AllSides(long i, long j)
    {
        var (x0, x1, z0, z1) = BlockAt(i, j); return new[] { (x0, z0, 1.0, 0.0, x1 - x0, 0.0, -1.0), (x1, z1, -1.0, 0.0, x1 - x0, 0.0, 1.0), (x1, z0, 0.0, 1.0, z1 - z0, 1.0, 0.0), (x0, z1, 0.0, -1.0, z1 - z0, -1.0, 0.0) };
    }
    /// <summary>Every wall of glass of block (i, j) of a sealed city, as segments on the plane with their height over the ground: the gallery's on the kerb (with the gaps for its locks) and at its back where no building fronts it,
    /// and in a park the sides of the four links and the solid foot of the dome's glass, with a doorway at each link.</summary>
    public void Walls(City c, long i, long j, Action<double, double, double, double, double> wall)
    {
        if (!c.Sealed || !Furnished(c, i, j)) return; Glass(c, i, j, (xa, za, xb, zb) => wall(xa, za, xb, zb, GalleryHigh)); var sides = AllSides(i, j);
        foreach (var (k, a, b) in Backs(c, i, j)) { var (sx, sz, ax, az, _, ox, oz) = sides[k]; wall(sx + ax * a - ox * Pavement, sz + az * a - oz * Pavement, sx + ax * b - ox * Pavement, sz + az * b - oz * Pavement, GalleryHigh); }
        if (Dome(c, i, j) is not var (cx, cz, r)) return; double g = LockHalf / r;
        foreach (var (sx, sz, ax, az, len, ox, oz) in sides)
        {
            double deep = (sx - cx) * ox + (sz - cz) * oz - Pavement;   /* from the dome's middle out to this side's building line */
            foreach (var e in new[] { -LockHalf, LockHalf }) { double px = cx + ax * e, pz = cz + az * e; wall(px + ox * (r - 0.4), pz + oz * (r - 0.4), px + ox * deep, pz + oz * deep, LinkHigh); }
        }
        for (int q = 0; q < 4; q++)
        {   /* the foot between one doorway and the next, in chords */
            double a0 = q * Math.PI / 2 + g, a1 = (q + 1) * Math.PI / 2 - g; const int N = 10;
            for (int n = 0; n < N; n++) { double u = a0 + (a1 - a0) * n / N, v = a0 + (a1 - a0) * (n + 1) / N; wall(cx + r * DMath.Cos(u), cz + r * DMath.Sin(u), cx + r * DMath.Cos(v), cz + r * DMath.Sin(v), DomeFoot); }
        }
    }
    /// <summary>A park's dome: its middle on the plane and its radius, m; or null if block (i, j) is no park.</summary>
    public (double x, double z, double r)? Dome(City c, long i, long j)
    {
        if (!c.Sealed || !Park(c, i, j)) return null; var (x0, x1, z0, z1) = BlockAt(i, j); double r = Math.Min(x1 - x0, z1 - z0) / 2 - Pavement - DomeInset; return r < 10 ? null : ((x0 + x1) / 2, (z0 + z1) / 2, r);
    }
    /// <summary>Whether a point of a sealed city's plane, so high over its ground, is in its kept air: under a gallery's glass, or under a park's dome.</summary>
    public bool UnderGlass(City c, double x, double z, double up)
    {
        if (!c.Sealed || up < -1) return false; var (into, kind) = Lay(c, x, z); var (i, j) = BlockOf(x, z);
        if (kind == 0 && into > GalleryIn && into < Pavement && up < GalleryHigh && Furnished(c, i, j)) return true;
        if (Dome(c, i, j) is { } d)
        {
            double dx = x - d.x, dz = z - d.z, rho = Math.Sqrt(dx * dx + dz * dz) / d.r; if (rho < 1 && up < DomeRise * d.r * Math.Sqrt(1 - rho * rho)) return true;
            var (x0, x1, z0, z1) = BlockAt(i, j); double hx = (x1 - x0) / 2 - Pavement + 0.1, hz = (z1 - z0) / 2 - Pavement + 0.1;   /* in a link, from the gallery's back to the dome's foot */
            if (up < LinkHigh && (Math.Abs(dz) < LockHalf && Math.Abs(dx) > d.r - 0.5 && Math.Abs(dx) < hx || Math.Abs(dx) < LockHalf && Math.Abs(dz) > d.r - 0.5 && Math.Abs(dz) < hz)) return true;
        }
        return false;
    }
}

public partial class World
{
    /// <summary>Whether somebody is in a sealed city's kept air, where they breathe without a suit (<see cref="Terrain.UnderGlass"/>).</summary>
    public bool SealedAir(Player p) => SealedAt(p.Frame, p.Pos + p.Up * 0.9);
    /// <summary>Whether a point of a ground frame is in a sealed city's kept air.</summary>
    public bool SealedAt(string frame, D3 l)
    {
        var (i, n) = GroundDir(frame, l); if (i < 0) return false; var land = Sys.Bodies[i].Land;
        foreach (var c in land.Cities)
        {
            if (!c.Sealed || !c.Near(n)) continue; var (fp, _, fr, _) = FramePose(frame); double up = (fp + fr * l - BodyNow[i]).Length - land.R - land.Height(n, 1);
            var (x, z) = c.Plane(n); if (land.UnderGlass(c, x, z, up)) return true;
        }
        return false;
    }
    /// <summary>The glass of a sealed city near a point of a ground frame, as boxes in its axes (with <see cref="CityWalls"/>): the galleries', the links' and the domes' (<see cref="Terrain.Walls"/>).</summary>
    void GlassWalls(string frame, City c, double x, double z, double r, Box q)
    {
        var land = c.Land; var (i0, j0) = Terrain.BlockOf(x - r - 20, z - r - 20); var (i1, j1) = Terrain.BlockOf(x + r + 20, z + r + 20);
        for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++) land.Walls(c, i, j, (xa, za, xb, zb, high) =>
        {
            double dx = xb - xa, dz = zb - za, l = Math.Sqrt(dx * dx + dz * dz); if (l < 1e-6) return; double px = -dz / l * 0.06, pz = dx / l * 0.06;
            if (SegDist(x, z, xa, za, xb, zb) > r + 1) return;
            var box = PlaneBox(frame, c, new[] { (xa + px, za + pz), (xa - px, za - pz), (xb + px, zb + pz), (xb - px, zb - pz) }, -0.3, high); if (box.Hits(q)) _near.Add(box);
        });
    }
    static double SegDist(double x, double z, double xa, double za, double xb, double zb) { double dx = xb - xa, dz = zb - za, t = Math.Clamp(((x - xa) * dx + (z - za) * dz) / (dx * dx + dz * dz), 0, 1); double ux = xa + dx * t - x, uz = za + dz * t - z; return Math.Sqrt(ux * ux + uz * uz); }
    /// <summary>A box in a ground frame's axes round points of a city's plane, from h0 to h1 over the ground there.</summary>
    Box PlaneBox(string frame, City c, (double x, double z)[] pts, double h0, double h1)
    {
        var (fp, _, fr, _) = FramePose(frame); var rot = BodyRot(c.Body, BodyAt); var c0 = BodyNow[c.Body]; var inv = fr.Inv(); D3 lo = new(double.MaxValue, double.MaxValue, double.MaxValue), hi = -lo;
        foreach (var (x, z) in pts) { var n = c.Dir(x, z); double g = c.Land.Height(n, 1); foreach (var h in new[] { h0, h1 }) { var l = inv * (c0 + rot * (n * (c.Land.R + g + h)) - fp); lo = new(Math.Min(lo.X, l.X), Math.Min(lo.Y, l.Y), Math.Min(lo.Z, l.Z)); hi = new(Math.Max(hi.X, l.X), Math.Max(hi.Y, l.Y), Math.Max(hi.Z, l.Z)); } }
        return new(lo, hi);
    }
}
