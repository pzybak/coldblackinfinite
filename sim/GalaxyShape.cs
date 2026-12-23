namespace ColdBlack.Sim;

/// <summary>The shape of the galaxy: a barred-free disc with spiral arms, a dense old bulge at the middle and a thinning edge, about as big as ours. Home lies <see cref="R0"/> from the middle, a little above the plane, at the edge of an arm, where the stars are about as thick as round the Sun.</summary>
public sealed partial class Galaxy
{
    /// <summary>Home's distance from the galaxy's middle, the disc's scale length (the stars thin by e over it), its scale height near home (it flares further out), and where the disc's edge falls, all light years.</summary>
    public const double R0 = 26000, Rd = 9000, Hz = 300, Edge = 50000;
    /// <summary>Stars per cubic light year round home (the Sun's neighbourhood has about 0.004 to 0.005), and the most anywhere, deep in the core: a cap so that a jump there still has a few hundred stars to choose from, not thousands.</summary>
    public const double Local = 0.005, Most = 0.25;
    /// <summary>How far home lies above the galactic plane, light years.</summary>
    public const double Above = 55;
    /// <summary>Spiral arms, and the angle they wind at.</summary>
    public const int Arms = 4; public const double Pitch = 12 * Math.PI / 180;
    /// <summary>The disc's density between the arms and the extra deep in one, as shares: the arms stand out by about two and a half to one, as in the old stars of real spirals (the young bright ones gather in them more).</summary>
    public const double ArmLow = 0.65, ArmHigh = 1.0;
    /// <summary>The bulge's scale, light years, and how much denser it is at the middle than the disc would be.</summary>
    public const double Bulge = 1500, BulgeTimes = 5;

    /// <summary>The galaxy's middle on the chart (home is the origin), and the turn of its arms.</summary>
    public D3 Centre; public double ArmPhase; double _norm;
    void Shape()
    {
        var r = new Rng(Rng.Hash(Seed, "shape")); double a = r.Range(0, Math.Tau); Centre = new(DMath.Cos(a) * R0, -Above, DMath.Sin(a) * R0);
        double th = DMath.Atan2(-Centre.Z, -Centre.X); ArmPhase = th - (r.Chance(50) ? 0.22 : -0.22);   /* home on the edge of an arm, as the Sun is on the Orion spur */
        _norm = 1; _norm = Local / Raw(D3.Zero, out _, out _);
    }
    /// <summary>How deep in a spiral arm a place in the plane lies, 0 to 1.</summary>
    public double ArmAt(double R, double theta) { double psi = theta - DMath.Log(Math.Max(R, 100) / R0) / DMath.Tan(Pitch) - ArmPhase; return DMath.Pow(0.5 + 0.5 * DMath.Cos(Arms * psi), 6); }
    /// <summary>Stars per cubic light year, before the cap; and how deep in an arm and in the bulge the place is.</summary>
    double Raw(D3 p, out double arm, out double core)
    {
        var q = p - Centre; double R = Math.Sqrt(q.X * q.X + q.Z * q.Z), h = q.Y, hz = Hz * (1 + 0.6 * Math.Max(0, R - R0) / R0);
        double disc = DMath.Exp(-R / Rd - Math.Abs(h) / hz); if (R > Edge) disc *= DMath.Exp(-DMath.Pow((R - Edge) / 2500, 2));
        arm = ArmAt(R, DMath.Atan2(q.Z, q.X)); double inner = Math.Clamp((R - 3000) / 3000, 0, 1); disc *= 1 + inner * (ArmLow + ArmHigh * arm - 1);
        double rb = Math.Sqrt(R * R + h * h / 0.36), bulge = BulgeTimes * DMath.Exp(-rb / Bulge); core = bulge / (bulge + disc + 1e-30); arm *= inner;
        return _norm * (disc + bulge);
    }
    /// <summary>Stars per cubic light year at a place on the chart.</summary>
    public double Density(D3 p) => Math.Min(Most, Raw(p, out _, out _));
    /// <summary>The same, with how deep in an arm (0 to 1) and in the old bulge (0 to 1) it is: young bright stars gather in the arms, giants in the core.</summary>
    public double Shape(D3 p, out double arm, out double core) => Math.Min(Most, Raw(p, out arm, out core));

    /// <summary>About how many stars the galaxy holds, summed from <see cref="Density"/> over rings and heights (not by making them).</summary>
    public double Total()
    {
        double n = 0; const double dr = 250, dh = 25;
        for (double R = dr / 2; R < Edge + 10000; R += dr)
        {
            for (int k = 0; k < 24; k++)
            {
                double a = (k + 0.5) / 24 * Math.Tau, ring = R * dr * Math.Tau / 24; for (double h = -3000 + dh / 2; h < 3000; h += dh) n += Density(Centre + new D3(DMath.Cos(a) * R, h, DMath.Sin(a) * R)) * ring * dh;
            }
        }
        return n;
    }
    /// <summary>Stars per square light year looking straight down through the disc at a place, within <paramref name="half"/> light years above and below <paramref name="y"/>: what the chart's glow shows where stars are too many to draw one by one.</summary>
    public double Column(double x, double z, double y, double half, int steps = 8)
    {
        double lo = Math.Max(y - half, Centre.Y - 2500), hi = Math.Min(y + half, Centre.Y + 2500); if (hi <= lo) return 0; double dy = (hi - lo) / steps, n = 0;
        for (int i = 0; i < steps; i++) n += Density(new D3(x, lo + (i + 0.5) * dy, z)); return n * dy;
    }
}
