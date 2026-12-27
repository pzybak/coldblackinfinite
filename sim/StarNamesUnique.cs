using System.Collections.Concurrent;
namespace ColdBlack.Sim;

/// <summary>Given names for the stars of claimed space, no two alike anywhere in the galaxy, so that every place named after its star (stations, fields, wrecks, worlds) is unique too.
/// The cubes that claimed space reaches are put in order once per galaxy (<see cref="Ranks"/>): a star's number in claimed space is how many stars the cubes before its own were rolled to hold, plus its number in its cube. That number is turned into a name by a shuffle of all the names three or four syllables spell (nearly 800,000 of them, for about a hundred thousand claimed stars), one to one, so no two numbers give the same name.
/// A name that is a word in the home system's or the first neighbour's own names, or a fixed star's, is passed over for one from past the end of the numbers, which no other star can have.</summary>
public sealed partial class Galaxy
{
    static readonly string[] PM = { "l", "r", "v", "n", "st", "th", "d", "m", "s", "k", "z", "sh", "nd", "rv", "lv", "ph", "t", "g", "b", "dr", "x", "sk", "rn", "lm" };
    static readonly string[] PV = { "a", "e", "i", "o", "u" };
    static readonly long Short = (long)PA.Length * PB.Length * PC.Length, Spelt = Short + (long)PA.Length * PV.Length * PM.Length * PV.Length * PC.Length;
    /// <summary>The numbering of claimed space for one galaxy: where each cube's stars start, how many numbers there are, and the words not to be used.</summary>
    sealed record Numbering(Dictionary<long, long> From, long Count, HashSet<string> Taken, long Mul);
    static readonly ConcurrentDictionary<ulong, Numbering> _numbering = new();
    Numbering Ranks() => _numbering.GetOrAdd(World, _ => Number());
    Numbering Number()
    {
        var keys = new SortedSet<long>(); var cells = new List<(int x, int y, int z)>();
        foreach (var h in Holdings)
        {
            var (x0, y0, z0) = CellOf(h.At - new D3(h.Reach, h.Reach, h.Reach)); var (x1, y1, z1) = CellOf(h.At + new D3(h.Reach, h.Reach, h.Reach));
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = Math.Max(y0, -YCells); y <= Math.Min(y1, YCells - 1); y++)
            { var c = new D3((x + 0.5) * Cell, (y + 0.5) * Cell, (z + 0.5) * Cell); if ((c - h.At).Length > h.Reach + Cell) continue; if (keys.Add(Key(x, y, z))) cells.Add((x, y, z)); }
        }
        var count = cells.ToDictionary(c => Key(c.x, c.y, c.z), c => (long)CountIn(c.x, c.y, c.z)); var from = new Dictionary<long, long>(); long n = 0; foreach (var k in keys) { from[k] = n; n += count[k]; }
        var taken = new HashSet<string>(StringComparer.OrdinalIgnoreCase); void Words(string s) { foreach (var w in s.Split(' ', ':', ',', '-', '\'', '.')) if (w.Length >= 3) taken.Add(w); }
        foreach (var f in _fixed) Words(f.Name);
        foreach (var sys in new[] { StarSystem.Generate(World), Next != null ? StarSystem.Of(Next) : null }) if (sys != null) { foreach (var x in sys.Sites) Words(x.Name); foreach (var b in sys.Bodies) Words(b.Name); }
        long mul = (long)(Rng.Hash(Seed, "given names") % 100000) * 6 + 1; while (Gcd(mul, Spelt) != 1) mul += 6; return new(from, n, taken, mul);
    }
    static long Gcd(long a, long b) { while (b != 0) (a, b) = (b, a % b); return a; }
    /// <summary>The name a number spells: three syllables for the first few thousand of the shuffled numbers, four for the rest.</summary>
    static string Spell(long p)
    {
        if (p < Short) return PA[p / (PB.Length * PC.Length)] + PB[p / PC.Length % PB.Length] + PC[p % PC.Length]; p -= Short;
        long c = p % PC.Length; p /= PC.Length; long b2 = p % PV.Length; p /= PV.Length; long m = p % PM.Length; p /= PM.Length; long b = p % PV.Length; p /= PV.Length; return PA[p] + PV[b] + PM[m] + PV[b2] + PC[c];   /* plain vowels about the middle: "Galodrune", not "Galoudrilune" */
    }
    /// <summary>The given name of the k-th star of a cube in claimed space: unique in the galaxy.</summary>
    public string GivenName(int x, int y, int z, int k)
    {
        var nb = Ranks(); long u = nb.From.TryGetValue(Key(x, y, z), out var f) ? f + k : nb.Count + (long)(Rng.Hash(Seed, (ulong)Key(x, y, z), (ulong)k) % (ulong)Math.Max(1, Spelt / 4));   /* a claimed star outside every reach cannot be: the reaches are the claims */
        for (long v = u; ; v += nb.Count + 1) { var name = Spell(v % Spelt * nb.Mul % Spelt); if (!nb.Taken.Contains(name)) return name; }
    }
}
