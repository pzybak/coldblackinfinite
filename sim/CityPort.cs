namespace ColdBlack.Sim;

/// <summary>How a city's port sits in its streets. It has grounds of its own, two blocks wide and two deep, with the streets round them and none through them. The avenue down the middle of the city is carried on into the grounds to a forecourt before the hall's street door. Buildings near the port are kept low, so that ships can come down to its pads over them.</summary>
public sealed partial class City
{
    /// <summary>Where the port's own origin stands across the city's plane: its street door opens onto the avenue down the middle (grid line 0).</summary>
    public const double PortX = -StructureDef.PtLockX;
    /// <summary>The grid line across Z that the port stands on.</summary>
    public long PortJ => (long)Math.Round(PortZ / StarSystem.CityPitch);
    /// <summary>Whether block (i, j) is part of the port's grounds: no buildings and no streets there.</summary>
    public bool PortBlock(long i, long j) => (i == -1 || i == 0) && (j == PortJ - 1 || j == PortJ);
    /// <summary>The port's grounds on the plane, inside the streets round them.</summary>
    public (double x0, double x1, double z0, double z1) Grounds { get { const double P = StarSystem.CityPitch; long j = PortJ; return (-P + Terrain.LineW(-1) / 2, P - Terrain.LineW(1) / 2, (j - 1) * P + Terrain.LineW(j - 1) / 2, (j + 1) * P - Terrain.LineW(j + 1) / 2); } }
    public bool InGrounds(double x, double z) { var (x0, x1, z0, z1) = Grounds; return x > x0 && x < x1 && z > z0 && z < z1; }
    /// <summary>The paved forecourt: between the hangar's end and the hall's street door, where the avenue ends.</summary>
    public (double x0, double x1, double z0, double z1) Forecourt => (-Terrain.Avenue / 2 - 6, Terrain.Avenue / 2 + 6, PortZ - StructureDef.PtZ - 14, PortZ + StructureDef.PtS - 0.6);
    /// <summary>How tall a building may stand near the port, m over its ground: low beside it, rising with distance, so the way down to the pads stays open.</summary>
    public double PortCap(double x, double z) { double dx = x - PortX, dz = z - PortZ, d = Math.Sqrt(dx * dx + dz * dz); return 16 + Math.Max(0, d - 150) * 0.32; }
}

public partial class Terrain
{
    /// <summary>What a city's ground is at a point on its plane: how far into its block the point is from the street's edge (below zero on a street, m), and which ground it is: 0 a common block or street, 1 the port's lawns, 2 its forecourt.</summary>
    public static (double into, int kind) Lay(City c, double x, double z)
    {
        const double P = StarSystem.CityPitch;
        if (c.InGrounds(x, z))
        {
            var (fx0, fx1, fz0, fz1) = c.Forecourt; if (x > fx0 && x < fx1 && z > fz0 && z < fz1) return (Math.Min(Math.Min(x - fx0, fx1 - x), Math.Min(z - fz0, fz1 - z)), 2);
            double ax = Math.Abs(x) - Avenue / 2; if (z <= fz0 && ax < 0) return (ax, 0);   // the avenue, carried on to the forecourt
            var (gx0, gx1, gz0, gz1) = c.Grounds; double e = Math.Min(Math.Min(x - gx0, gx1 - x), Math.Min(z - gz0, gz1 - z)); if (z <= fz0) e = Math.Min(e, ax); return (e, 1);
        }
        long i = (long)Math.Round(x / P), j = (long)Math.Round(z / P); double dx = Math.Abs(x - i * P) - LineW(i) / 2, dz = Math.Abs(z - j * P) - LineW(j) / 2;
        return (Math.Min(dx, dz), 0);
    }
}
