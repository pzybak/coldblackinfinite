namespace ColdBlack.Sim;

/// <summary>What kind of star a generated system has: its spectral class (O B A F G K M), mass in suns, luminosity in suns, surface temperature in kelvin and radius in suns,
/// and the mass in suns of a far companion star (0 for none). The system's worlds are built round it (<see cref="StarSystem.Generate"/>).</summary>
public sealed record StarKind(char Class, double Mass, double Lum, double TempK, double Radius, double Companion = 0)
{
    /// <summary>A star of a class, its mass picked from that class's range: luminosity, temperature and radius follow from the mass by the usual main-sequence rules.</summary>
    public static StarKind Of(char cls, ref Rng r, double companion = 0)
    {
        var (lo, hi) = cls switch { 'M' => (0.12, 0.55), 'K' => (0.6, 0.86), 'G' => (0.86, 1.12), 'F' => (1.12, 1.5), 'A' => (1.6, 2.6), _ => (3.0, 4.2) };
        double m = lo + (hi - lo) * r.Unit(); return Main(cls, m, companion);
    }
    /// <summary>A main-sequence star of a given mass: luminosity goes as M^2.3 for small red dwarfs, M^4 for stars like the sun, 1.4 M^3.5 for heavy ones; radius as M^0.8; temperature from both.</summary>
    public static StarKind Main(char cls, double m, double companion = 0)
    {
        double lum = m < 0.43 ? 0.23 * Math.Pow(m, 2.3) : m < 2 ? Math.Pow(m, 4) : 1.4 * Math.Pow(m, 3.5), rad = Math.Pow(m, 0.8), t = 5772 * Math.Pow(lum / (rad * rad), 0.25);
        return new(cls, m, lum, t, rad, companion);
    }
    /// <summary>A stand-in until the galaxy gives each star its kind: drawn from the system's seed, red dwarfs commonest, hot white stars rare; one in five has a dim companion far out.</summary>
    public static StarKind Roll(ulong seed)
    {
        var r = new Rng(Rng.Hash(seed, "starkind")); int x = (int)r.Int(0, 99); char c = x < 36 ? 'M' : x < 58 ? 'K' : x < 76 ? 'G' : x < 89 ? 'F' : x < 97 ? 'A' : 'B';
        return Of(c, ref r, r.Chance(20) ? 0.1 + 0.3 * r.Unit() : 0);
    }
}

public partial class StarSystem
{
    // ---- what a system is built from, besides its seed: the two seams the galaxy fills in. Everything inside a system follows from these.

    /// <summary>The kind of star at a point on the chart. A stand-in drawn from the star's seed (<see cref="StarKind.Roll"/>) until the galaxy has star data of its own; swap the body for it.</summary>
    public static StarKind KindOf(Star star) => StarKind.Roll(star.Seed);

    /// <summary>The powers that own the stations round a star, strongest first; empty for a star nobody claims. A stand-in until the galaxy has territory:
    /// one star in six is unclaimed, and the rest belong to the four governments shuffled by the star's seed (the first neighbour is always claimed).</summary>
    public static string[] OwnersOf(Star star) => OwnersRoll(star.Seed, star.Id == "s1");
    /// <summary>The stand-in for <see cref="OwnersOf"/>, from a system's seed.</summary>
    public static string[] OwnersRoll(ulong seed, bool claimed = false)
    {
        var r = new Rng(Rng.Hash(seed, "powers")); var f = Factions.ToArray(); for (int i = f.Length - 1; i > 0; i--) { int j = (int)r.Int(0, i); (f[i], f[j]) = (f[j], f[i]); }
        return !claimed && r.Chance(17) ? Array.Empty<string>() : r.Chance(55) ? f[..2] : f[..1];
    }
}
