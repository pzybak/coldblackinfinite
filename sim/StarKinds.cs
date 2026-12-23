namespace ColdBlack.Sim;

/// <summary>What sort of star a star is: its spectral class ("G2 V", "K4 III", "DA"), and its mass, radius and luminosity in suns and its surface temperature in kelvin.
/// A system's generator builds its star and planets from these (<see cref="StarSystem.Generate"/> given a <see cref="Star"/>); the chart and the sky draw it by its temperature and luminosity.</summary>
public sealed record StarKind(string Class, double Mass, double Radius, double TempK, double Lum)
{
    /// <summary>The class letter: O B A F G K M, or D for a white dwarf.</summary>
    public char Letter => Class[0];
    /// <summary>A giant (luminosity class III): swollen, cool and bright.</summary>
    public bool Giant => Class.EndsWith("III");
    /// <summary>A white dwarf: the small hot ember of a dead star.</summary>
    public bool Dwarf => Letter == 'D';
    /// <summary>The black hole at the galaxy's middle (<see cref="Hole"/>), not a star at all.</summary>
    public bool BlackHole => Class == "SMBH";
    /// <summary>What the chart calls it: "G2 V star", or "Supermassive black hole".</summary>
    public string Called => BlackHole ? "Supermassive black hole" : Class + " star";
    /// <summary>Its colour as the eye sees it, 0xRRGGBB, from its temperature.</summary>
    public uint Colour => Blackbody(TempK);

    /// <summary>A star like ours, for anything that needs one.</summary>
    public static readonly StarKind Sun = Rolled(1);
    /// <summary>The kind of a star whose system rolled its own mass, as the home system and the first neighbour do: the generator's own rules (luminosity as mass to the 3.5, temperature 5772 K times mass to the 0.54, radius as mass to the 0.8).</summary>
    public static StarKind Rolled(double m) { double t = 5772 * DMath.Pow(m, 0.54); return new(Spectral(t) + " V", m, DMath.Pow(m, 0.8), t, DMath.Pow(m, 3.5)); }

    /// <summary>The main sequence: mass, temperature, radius, luminosity, in suns and kelvin. Between the rows it is read off on a log scale.</summary>
    static readonly double[,] Seq =
    {
        { 0.08, 2600, 0.10, 0.0004 }, { 0.2, 3200, 0.22, 0.005 }, { 0.5, 3800, 0.50, 0.045 }, { 0.7, 4450, 0.70, 0.16 }, { 0.85, 5150, 0.82, 0.42 }, { 1.0, 5772, 1.0, 1.0 },
        { 1.3, 6500, 1.3, 2.6 }, { 1.7, 7300, 1.6, 6.5 }, { 2.2, 9000, 1.9, 20 }, { 3.0, 11000, 2.4, 60 }, { 6.0, 16500, 3.6, 800 }, { 16, 30000, 7, 30000 }, { 40, 42000, 12, 300000 },
    };
    /// <summary>A main-sequence star of this mass, in suns.</summary>
    public static StarKind Main(double m)
    {
        int n = Seq.GetLength(0); m = Math.Clamp(m, Seq[0, 0], Seq[n - 1, 0]); int i = 0; while (i < n - 2 && m > Seq[i + 1, 0]) i++;
        double f = DMath.Log(m / Seq[i, 0]) / DMath.Log(Seq[i + 1, 0] / Seq[i, 0]); double L(int c) => DMath.Exp(DMath.Log(Seq[i, c]) * (1 - f) + DMath.Log(Seq[i + 1, c]) * f);
        double t = L(1); return new(Spectral(t) + " V", m, L(2), t, L(3));
    }
    /// <summary>A giant of this mass, temperature and radius: luminosity from its size and heat.</summary>
    public static StarKind GiantOf(double m, double t, double r) => new(Spectral(t) + " III", m, r, t, r * r * DMath.Pow(t / 5772, 4));
    /// <summary>A white dwarf of this mass and temperature, about the size of a world.</summary>
    public static StarKind DwarfOf(double m, double t) { double r = 0.0125 / DMath.Cbrt(m / 0.6); return new(t > 12000 ? "DA" : t > 7500 ? "DB" : "DC", m, r, t, r * r * DMath.Pow(t / 5772, 4)); }

    /// <summary>The shares of the kinds, per thousand stars: mostly small red stars, as in the real sky, with a few bright ones. Bright young stars (O, B, A) gather in the spiral arms, giants in the old core.</summary>
    public const int PerM = 620, PerK = 150, PerG = 90, PerF = 50, PerA = 20, PerB = 5, PerWd = 55, PerGiant = 10;
    /// <summary>The kind of a star from a roll of its own. <paramref name="arm"/> (0 to 1) is how deep in a spiral arm it lies, <paramref name="core"/> (0 to 1) how deep in the old bulge.</summary>
    public static StarKind Roll(ref Rng r, double arm, double core)
    {
        double young = 0.4 + 1.6 * arm, old = 1 + 3 * core; double[] w = { PerM, PerK, PerG, PerF, PerA * young / old, PerB * young / old, 0.2 * young / old, PerWd * old, PerGiant * old };
        double x = r.Unit() * w.Sum(); int k = 0; while (k < w.Length - 1 && x >= w[k]) x -= w[k++]; double u = r.Unit();
        return k switch
        {
            0 => Main(0.08 + 0.34 * u * u), 1 => Main(0.43 + 0.45 * u), 2 => Main(0.88 + 0.22 * u), 3 => Main(1.1 + 0.5 * u), 4 => Main(1.6 + 1.2 * u), 5 => Main(2.8 + 13 * u * u), 6 => Main(16 + 24 * u),
            7 => DwarfOf(0.5 + 0.5 * u, 5000 + 20000 * r.Unit() * r.Unit()), _ => GiantOf(1 + 2 * u, 3500 + 1300 * r.Unit(), 8 + 40 * r.Unit()),
        };
    }

    /// <summary>The class letter and tenth for a temperature, hottest first: 5772 K is "G2".</summary>
    public static string Spectral(double t)
    {
        (char c, double hi, double lo)[] b = { ('O', 52000, 30000), ('B', 30000, 10000), ('A', 10000, 7500), ('F', 7500, 6000), ('G', 6000, 5200), ('K', 5200, 3700), ('M', 3700, 2300) };
        foreach (var (c, hi, lo) in b) if (t >= lo || c == 'M') return c + ((int)Math.Clamp((hi - t) / (hi - lo) * 10, 0, 9)).ToString(); return "M9";
    }
    /// <summary>The colour of a glowing body at this temperature, 0xRRGGBB, scaled so its brightest channel is full.</summary>
    public static uint Blackbody(double t)
    {
        double k = Math.Clamp(t, 1000, 40000) / 100, r, g, b;
        r = k <= 66 ? 255 : 329.7 * DMath.Pow(k - 60, -0.1332); g = k <= 66 ? 99.47 * DMath.Log(k) - 161.12 : 288.12 * DMath.Pow(k - 60, -0.0755); b = k >= 66 ? 255 : k <= 19 ? 0 : 138.52 * DMath.Log(k - 10) - 305.04;
        double m = Math.Max(r, Math.Max(g, b)) / 255; uint C(double v) => (uint)Math.Clamp(v / m, 0, 255); return C(r) << 16 | C(g) << 8 | C(b);
    }
}
