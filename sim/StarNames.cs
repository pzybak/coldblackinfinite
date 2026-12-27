using System.Text.RegularExpressions;
namespace ColdBlack.Sim;

/// <summary>Star names, and finding a star by its name anywhere in the galaxy.
/// Every star has a catalogue name that spells out where it is: its sector (a column of space <see cref="Sector"/> cubes across, named by three syllables) and its cube and number in that sector, "Voskarin KX-B 301-4". Reading one back gives the star's id, so any star is found by its catalogue name without making any other.
/// Stars in claimed space also have a given name, rolled from their seed, and those are found through an index of claimed space made the first time somebody searches (<see cref="Find"/>).</summary>
public sealed partial class Galaxy
{
    /// <summary>A sector's side, in cubes (so 1,000 ly); and how many sectors there are each way.</summary>
    public const int Sector = 100, Sectors = 328;
    static readonly string[] Syl = { "ka", "vo", "ri", "thal", "mor", "is", "en", "dra", "sul", "ve", "ora", "kel", "nym", "pha", "zar", "tu", "lio", "an", "bre", "cor", "dus", "el", "fa", "gor", "hy", "ix", "jo", "lum", "mae", "nor", "oph", "pra", "qua", "ros", "sca", "tem", "ul", "vex", "wen", "xa", "yor", "zen", "aud", "bel", "cy", "dio", "ept", "fen" };
    const long Names = 48 * 48 * 48;
    long Mul => (long)(Rng.Hash(Seed, "sectors") % 50000) * 6 + 1;   /* odd and not a multiple of 3, so it shuffles all 48³ names */
    static long FloorDiv(long a, long b) => a >= 0 ? a / b : -((-a + b - 1) / b);
    static string Cap(string s) => char.ToUpperInvariant(s[0]) + s[1..];

    /// <summary>The name of the sector a cube is in.</summary>
    public string SectorName(int x, int z) { long sx = FloorDiv(x, Sector) + Sectors / 2, sz = FloorDiv(z, Sector) + Sectors / 2, p = (sx * Sectors + sz) * Mul % Names; return Cap(Syl[p / 2304] + Syl[p / 48 % 48] + Syl[p % 48]); }
    /// <summary>A star's catalogue name from its cube and number.</summary>
    public string CatalogName(int x, int y, int z, int k)
    {
        long ox = x - FloorDiv(x, Sector) * Sector, oz = z - FloorDiv(z, Sector) * Sector, n = ox * Sector + oz; char L(long v) => (char)('A' + v);
        return $"{SectorName(x, z)} {L(n / 676)}{L(n / 26 % 26)}-{L(n % 26)} {y + YCells}-{k}";
    }
    static readonly Regex CatRx = new(@"^\s*([a-z]+)\s+([a-z])([a-z])-([a-z])\s+(\d+)-(\d+)\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    /// <summary>The star a catalogue name names, if there is one.</summary>
    public Star? FromCatalog(string name)
    {
        var m = CatRx.Match(name); if (!m.Success) return null; long inv = Inverse(Mul, Names);
        foreach (var p in Syllables(m.Groups[1].Value.ToLowerInvariant(), 0, 3))
        {
            long s = p * inv % Names, sx = s / Sectors - Sectors / 2, sz = s % Sectors - Sectors / 2; if (s >= (long)Sectors * Sectors) continue;
            int n = (m.Groups[2].Value.ToUpperInvariant()[0] - 'A') * 676 + (m.Groups[3].Value.ToUpperInvariant()[0] - 'A') * 26 + (m.Groups[4].Value.ToUpperInvariant()[0] - 'A'); if (n >= Sector * Sector) continue;
            if (!int.TryParse(m.Groups[5].Value, out int y) || !int.TryParse(m.Groups[6].Value, out int k)) continue; int x = (int)(sx * Sector + n / Sector), z = (int)(sz * Sector + n % Sector); y -= YCells;
            if (k >= ColdBlack.Sim.Hole.CatalogNo) { foreach (var f in _fixed) if (f.Catalog.Equals(name.Trim(), StringComparison.OrdinalIgnoreCase)) return f; continue; }
            if (Inside(x, y, z) && Get(IdOf(x, y, z, k)) is { } star) return star;
        }
        return null;
    }
    /// <summary>The ways a word splits into so many syllables, as the shuffled number they spell.</summary>
    static IEnumerable<long> Syllables(string w, long acc, int left)
    {
        if (left == 0) { if (w.Length == 0) yield return acc; yield break; }
        for (int i = 0; i < Syl.Length; i++) if (w.StartsWith(Syl[i], StringComparison.Ordinal)) foreach (var v in Syllables(w[Syl[i].Length..], acc * 48 + i, left - 1)) yield return v;
    }
    static long Inverse(long a, long m) { long t = 0, nt = 1, r = m, nr = a % m; while (nr != 0) { long q = r / nr; (t, nt) = (nt, t - q * nt); (r, nr) = (nr, r - q * nr); } return t < 0 ? t + m : t; }

    static readonly string[] PA = { "Ker", "Vos", "Tal", "Mor", "Ish", "Cal", "Den", "Ori", "Sab", "Hel", "Nar", "Umb", "Ast", "Bel", "Cor", "Dra", "Esk", "Fal", "Gal", "Hal", "Ith", "Jor", "Kael", "Lor", "Mir", "Nev", "Ost", "Pel", "Quel", "Rav", "Sel", "Tor", "Ul", "Var", "Wyr", "Zar" };
    static readonly string[] PB = { "a", "o", "i", "u", "ae", "e", "ei", "ou" };
    static readonly string[] PC = { "rin", "dax", "meth", "lune", "sk", "thane", "vex", "ros", "quay", "nith", "mar", "dun", "vel", "kesh", "lor", "phis", "tor", "ven", "gard", "sil", "wen", "mund", "rath", "zon", "bel", "cairn", "dell", "fell", "holm", "more", "nyx", "pell", "rook", "stead", "tarn", "wick" };
    /// <summary>A given name for a star in claimed space, from its seed.</summary>
    public static string ProperName(ulong seed) { var r = new Rng(Rng.Hash(seed, "name")); return r.Pick(PA) + r.Pick(PB) + r.Pick(PC); }

    /// <summary>The claimed-space cubes, made on first use: given names, lowercased, to the ids of the stars that bear them.</summary>
    Dictionary<string, List<string>>? _names; readonly object _nameLock = new();
    /// <summary>How many stars the index of given names holds, once made.</summary>
    public int Named => _names?.Sum(x => x.Value.Count) ?? 0;
    Dictionary<string, List<string>> NameIndex()
    {
        lock (_nameLock)
        {
            if (_names != null) return _names; var d = new Dictionary<string, List<string>>(); var seen = new HashSet<long>();
            void Add(Star s) { if (s.Claim.IsWild && s != Home && s != Next) return; var k = s.Name.ToLowerInvariant(); if (!d.TryGetValue(k, out var l)) d[k] = l = new(); if (!l.Contains(s.Id)) l.Add(s.Id); }
            foreach (var h in Holdings)
            {
                var (x0, y0, z0) = CellOf(h.At - new D3(h.Reach, h.Reach, h.Reach)); var (x1, y1, z1) = CellOf(h.At + new D3(h.Reach, h.Reach, h.Reach));
                for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = Math.Max(y0, -YCells); y <= Math.Min(y1, YCells - 1); y++)
                {
                    if (!seen.Add(Key(x, y, z))) continue; var c = new D3((x + 0.5) * Cell, (y + 0.5) * Cell, (z + 0.5) * Cell); if ((c - h.At).Length > h.Reach + Cell) continue;
                    int n = CountIn(x, y, z); for (int k = 0; k < n; k++) if (Make(x, y, z, k) is { } s) Add(s);
                }
            }
            Add(Home); Add(Next); return _names = d;
        }
    }
    /// <summary>Makes the index of given names now, if it is not made yet: about half a second, so a client does it on a worker when a game starts rather than on the first search.</summary>
    public void WarmNames() => NameIndex();
    /// <summary>Stars whose name, catalogue name or id is the text, or (for given names) starts with it: nearest to a place first, at most so many. Finds any star in the galaxy by its catalogue name or id, and any in claimed space by its given name.</summary>
    public List<Star> Find(string text, D3 near, int most = 20)
    {
        var l = new List<Star>(); var t = text.Trim(); if (t.Length == 0) return l;
        if (Get(t) is { } byId) l.Add(byId); if (FromCatalog(t) is { } byCat && !l.Contains(byCat)) l.Add(byCat); if (l.Count > 0) return l;
        if (t.Length >= 3 && (Hole.Name.StartsWith(t, StringComparison.OrdinalIgnoreCase) || ("the " + Hole.Name).Equals(t, StringComparison.OrdinalIgnoreCase) || t.Equals("black hole", StringComparison.OrdinalIgnoreCase) || t.Equals("galactic core", StringComparison.OrdinalIgnoreCase))) l.Add(Hole);   /* everybody knows the black hole's name */
        var lo = t.ToLowerInvariant(); var idx = NameIndex(); var ids = idx.TryGetValue(lo, out var exact) ? exact.ToList() : new List<string>();
        if (ids.Count < most) foreach (var (k, v) in idx) if (k != lo && k.StartsWith(lo, StringComparison.Ordinal)) ids.AddRange(v);
        foreach (var id in ids) if (Get(id) is { } s) l.Add(s);
        return l.OrderBy(s => !s.Name.Equals(t, StringComparison.OrdinalIgnoreCase)).ThenBy(s => (s.Ly - near).Length).Take(most).ToList();
    }
}
