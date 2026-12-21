namespace ColdBlack.Sim;

/// <summary>A city's street names and addresses, from its seed. Lines of the grid along Z (x = i·pitch) are Streets, with an Avenue every fifth; lines along X (z = j·pitch) are Ways, with a Boulevard every fifth.
/// So which way a street runs is in its name. A building's number counts along its street, 20 m a pair, even on one side and odd on the other.</summary>
public sealed partial class City
{
    static readonly string[] Heads = { "Ves", "Or", "Cal", "Mir", "Tav", "Sab", "Il", "Cor", "Jun", "Hal", "Ner", "Ost", "Pel", "Quin", "Ros", "Tal", "Ul", "Var", "Wen", "Yar", "Ard", "Bel", "Dor", "Esk", "Fen", "Gal", "Hes", "Kel", "Lor", "Mar", "Nev", "Sel" };
    static readonly string[] Mids = { "", "", "", "a", "e", "i", "o", "an", "en", "ar", "el", "is", "or" };
    static readonly string[] Tails = { "a", "en", "is", "on", "ra", "et", "ia", "um", "ell", "ard", "ine", "ow", "ay", "ith", "ane", "ock" };
    /// <summary>The name of grid line k: along Z (a Street or Avenue) or along X (a Way or Boulevard).</summary>
    public string Line(bool alongZ, long k)
    {
        var r = new Rng(Rng.Hash(Seed, alongZ ? 0x57u : 0xa7u, (ulong)k)); string n = r.Pick(Heads) + r.Pick(Mids) + r.Pick(Tails);
        return n + (alongZ ? (k % 5 == 0 ? " Avenue" : " Street") : (k % 5 == 0 ? " Boulevard" : " Way"));
    }
    /// <summary>The address of a door on the building line at (x, z) on the plane: its number and the street it faces.</summary>
    public string Address(double x, double z)
    {
        const double P = StarSystem.CityPitch; long ki = (long)Math.Round(x / P), kj = (long)Math.Round(z / P); double dx = x - ki * P, dz = z - kj * P;
        if (Math.Abs(dx) < Math.Abs(dz)) return $"{Number(z, dx > 0)} {Line(true, ki)}"; return $"{Number(x, dz > 0)} {Line(false, kj)}";
        static long Number(double along, bool odd) => 2 * (long)Math.Floor(along / 20 + 2000) + (odd ? 1 : 0);
    }
}
