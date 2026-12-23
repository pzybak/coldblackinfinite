namespace ColdBlack.Sim;

/// <summary>Atmospheres, worked out from each body's mass, size, temperature and whether it kept any air. What it does to a ship is in <see cref="World.Weather"/> and the rest of Flying.cs.
/// It rolls from a stream of its own, so the systems made before it existed come out with every other number unchanged.</summary>
public static class Air
{
    /// <summary>Gas constant, J/(mol K).</summary>
    public const double Rgas = 8.314462618;
    /// <summary>The thickest (Pa) and hottest (K) air at the ground that a ship can stand in. Past that a world can be flown over but not landed on.</summary>
    public const double LandP = 20e5, LandT = 470;
    /// <summary>Whether people can breathe a world's air: nitrogen and oxygen, neither too thin nor so thick that the nitrogen poisons.</summary>
    public static bool Fit(Body b) => b.Kind == BodyKind.Ocean && b.SurfaceP is > 0.5e5 and < 4e5;
    /// <summary>Heaviest surface gravity, in m/s², of ground that can be landed on at all. What each hull can hold up against is its own (<see cref="HullDef.Lifts"/>).</summary>
    public const double LandG = 18.5;

    /// <summary>Gives every body its air (or none) and decides which may be landed on.</summary>
    public static void Fill(StarSystem s)
    {
        var q = new Rng(Rng.Hash(s.Seed, "air"));
        foreach (var b in s.Bodies)
        {
            double r1 = q.Unit(), r2 = q.Unit(), r3 = q.Unit(); /* always three draws a body, whatever it turns out to be, so one body never shifts another's */
            if (b.Kind == BodyKind.Star) continue; double me = b.Mu / 3.986e14, g = b.SurfaceG, P, M; string gas; uint col; double tau;
            if (!b.Atmosphere) { b.SurfaceT = b.TempK; b.Landable = b.Kind is BodyKind.Rock or BodyKind.Ice && g <= LandG; continue; }
            switch (b.Kind)
            {
                case BodyKind.Gas or BodyKind.IceGiant: P = 1e5; M = 0.0023; gas = b.Kind == BodyKind.Gas ? "hydrogen and helium" : "hydrogen, helium and methane"; col = b.Kind == BodyKind.Gas ? 0xe8c79aU : 0x8fd0e6U; tau = 0.4; break;
                case BodyKind.Ocean: P = 1e5 * DMath.Pow(me, 1.3) * (0.5 + 1.5 * r1); M = 0.029; gas = "nitrogen and oxygen"; col = 0x5a9bffU; tau = 0.35 * DMath.Pow(P / 1e5, 0.55); break;
                case BodyKind.Ice: P = 1e5 * me * (0.3 + 1.3 * r1); M = 0.028; gas = "nitrogen and methane"; col = 0xd89a5aU; tau = 0.5 * DMath.Pow(P / 1e5, 0.55); break;
                default:   // dry rocky worlds: hot ones keep a crushing carbon dioxide blanket, cool ones a thin one
                    bool thick = b.TempK > 320 && r2 < 0.7; P = thick ? 1e5 * me * (20 + 70 * r1) : 1e5 * me * (0.006 + 0.3 * r1 * r1); M = 0.043; gas = thick ? "carbon dioxide, thick" : "carbon dioxide, thin"; col = thick ? 0xe6d29aU : 0xd8935aU; tau = 2.2 * DMath.Pow(P / 1e5, 0.55); break;
            }
            b.SurfaceP = P; b.Molar = M; b.Gas = gas; b.AirCol = col; b.SurfaceT = b.TempK * DMath.Pow(1 + 0.75 * tau, 0.25) * (0.97 + 0.06 * r3); b.ScaleH = Rgas * b.SurfaceT / (M * g); b.Landable = b.Kind is (BodyKind.Desert or BodyKind.Ocean or BodyKind.Ice) && P <= LandP && b.SurfaceT <= LandT && g <= LandG;
        }
    }
    /// <summary>Air density in kg/m³ at a height above the mean radius: an isothermal column, cut off where it falls under a hundredth of a pascal.</summary>
    public static double Density(Body b, double alt) => b.SurfaceP <= 0 || alt > Top(b) ? 0 : b.SurfaceP * b.Molar / (Rgas * b.SurfaceT) * DMath.Exp(-Math.Max(alt, Giant(b) ? -40 * b.ScaleH : 0) / b.ScaleH);
    /// <summary>A gas or ice giant: no surface, only air that gets thicker all the way down. Its radius is the cloud tops.</summary>
    public static bool Giant(Body b) => b.Kind is BodyKind.Gas or BodyKind.IceGiant;
    /// <summary>Height of the top of the atmosphere above the mean radius, or 0 for none.</summary>
    public static double Top(Body b) => b.SurfaceP <= 0 ? 0 : b.ScaleH * DMath.Log(b.SurfaceP / 0.01);
    /// <summary>One line for the map: whether a ship can come down there, and if not, why. With a hull, whether that one can, and if not, which could.</summary>
    public static string Landing(Body b, HullDef h)
    {
        if (!b.Landable || b.SurfaceG <= h.Lifts) return Landing(b); var can = HullDef.All.Where(x => x.Lifts >= b.SurfaceG).Select(x => x.Name).ToList();
        return $"Too heavy for a {h.Name}: gravity {b.SurfaceG:0.0} m/s², and her belly thrusters hold {h.Lifts:0.0}{(can.Count > 0 ? $". A {string.Join(" or a ", can)} could land" : "")}";
    }
    /// <summary>One line for the map: how hot and cold the ground gets, for a body that can be landed on.</summary>
    public static string Ground(Body b) => !b.Landable ? "" : $"Ground {World.GroundTemp(b, 1):0} °C at noon, {World.GroundTemp(b, 0):0} °C at night. A day lasts {(Math.Abs(b.Spin) >= 172800 ? $"{Math.Abs(b.Spin) / 86400:0.0} days" : $"{Math.Abs(b.Spin) / 3600:0} hours")}";
    /// <summary>One line for the map: whether a ship can come down there, and if not, why.</summary>
    public static string Landing(Body b) => b.Kind == BodyKind.Star ? "" : b.Landable ? $"Landable. Surface gravity {b.SurfaceG:0.0} m/s²" : b.Kind is BodyKind.Gas or BodyKind.IceGiant ? "Not landable: no surface" : b.Kind == BodyKind.Lava ? "Not landable: the surface is molten" : b.SurfaceP > LandP ? "Not landable: the air would crush a ship" : b.SurfaceT > LandT ? "Not landable: too hot for a ship to stand on" : $"Not landable: gravity {b.SurfaceG:0.0} m/s² is more than any ship here can hold up";
    /// <summary>One line for the map: the air, or that there is none.</summary>
    public static string Describe(Body b) => b.Kind == BodyKind.Star ? "" : b.SurfaceP <= 0 ? "No atmosphere" : $"Atmosphere of {b.Gas}, {b.SurfaceP / 1e5:0.###} bar{(b.Kind is BodyKind.Gas or BodyKind.IceGiant ? " at the cloud tops" : $" at the surface, {b.SurfaceT - 273.15:0} °C{(Fit(b) ? ". People can breathe it" : "")}")}";
}
