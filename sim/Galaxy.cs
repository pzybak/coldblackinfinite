namespace ColdBlack.Sim;

/// <summary>A star on the galaxy chart: its system's id (the first part of every address in it, such as "s1/st0"), its name, where it is in light years from the home star, and the seed its system is built from.
/// The chart's axes are the same as every system's own: a star that lies along +X from here is seen along +X in this system's sky. +Y is galactic north.</summary>
public sealed record Star(string Id, string Name, D3 Ly, ulong Seed)
{
    /// <summary>What sort of star it is.</summary>
    public StarKind Kind { get; init; } = StarKind.Sun;
    /// <summary>Whose space it lies in (<see cref="Galaxy.ClaimAt"/>).</summary>
    public Claim Claim { get; init; } = Claim.Wild;
    /// <summary>Its catalogue name, which every star has and which names its place in the galaxy ("Voskarin KX-B 301-4"); the same as <see cref="Name"/> for a star nobody has named.</summary>
    public string Catalog { get; init; } = "";
    /// <summary>Light years to another star.</summary>
    public double To(Star o) => (o.Ly - Ly).Length;
}

/// <summary>Layer 0 of the galaxy model: the stars, where they are, what they are and whose space they lie in, all from the world's seed. Nothing here is saved.
/// The galaxy is a disc of tens of billions of stars (<see cref="Density"/>), made only where somebody looks: space is cut into cubes of <see cref="Cell"/> light years, and the stars of a cube are rolled from its own hash when something first asks what is there (<see cref="InCell"/>, <see cref="Near(D3, double)"/>). A star's id names its cube, so <see cref="Get"/> finds any star without making the rest.
/// Three stars are fixed: home, which keeps the world's own seed, the first neighbour "s1", which keeps the place, seed and name it had when the galaxy had only two stars, so old saves still find it, and the black hole at the middle (<see cref="Hole"/>).</summary>
public sealed partial class Galaxy
{
    /// <summary>How far, in light years, the first neighbour lies from home: inside the reach of every hull, empty or full (see <see cref="JumpDrive.Range"/>).</summary>
    public const double NearLo = 4, NearHi = 5;
    /// <summary>No star is made closer than this to home or the first neighbour, light years.</summary>
    public const double MinSep = 1.5;
    /// <summary>The side of a cube of space, light years: its stars are made together.</summary>
    public const double Cell = 10;
    /// <summary>The id of the first neighbour, kept from when the galaxy had two stars.</summary>
    public const string Neighbour = "s1";

    public ulong Seed, World;
    /// <summary>The home star, at the chart's origin, and the first neighbour.</summary>
    public Star Home = null!, Next = null!;
    readonly Star[] _fixed;
    readonly Dictionary<long, Star[]> _cells = new();

    Galaxy(ulong world)
    {
        World = world; Seed = Rng.Hash(world, "galaxy"); var r = new Rng(Seed);
        double a = r.Range(0, Math.Tau), d = r.Range(NearLo, NearHi), z = r.Range(-0.15, 0.15); var at = new D3(DMath.Cos(a), z, DMath.Sin(a)).Norm() * d;   /* the first neighbour's place, rolled as it always was */
        var ns = SystemSeed(world, Neighbour);
        Shape(); Lay();
        Home = Fixed(StarSystem.Home, world, D3.Zero); Next = Fixed(Neighbour, ns, at); Hole = MakeHole(world); _fixed = new[] { Home, Next, Hole };
    }
    Star Fixed(string id, ulong seed, D3 at) { var (ix, iy, iz) = CellOf(at); var r = new Rng(Rng.Hash(seed, "system")); StarSystem.Word(ref r); double m = r.Int(350, 1400) / 1000.0; return new(id, NameOf(seed), at, seed) { Kind = StarKind.Rolled(m), Claim = id == StarSystem.Home ? HomeClaim : ClaimAt(at), Catalog = CatalogName(ix, iy, iz, 4095 - (id == StarSystem.Home ? 0 : 1)) }; }

    /// <summary>The chart for a world. Cheap: no star but home and the first neighbour is made until something asks.</summary>
    public static Galaxy Of(ulong world) => new(world);

    /// <summary>The seed a star's system is built from. The home system keeps the world's own, so every world made before there were other stars is unchanged.</summary>
    public static ulong SystemSeed(ulong world, string id) => id == StarSystem.Home ? world : Rng.Hash(world, "star:" + id);
    /// <summary>A rolled system's name without building it: the first word its generator rolls. The home system and the first neighbour are called this.</summary>
    public static string NameOf(ulong systemSeed) { var r = new Rng(Rng.Hash(systemSeed, "system")); return StarSystem.Word(ref r); }

    // ---- cells and ids
    /// <summary>The cube a point lies in.</summary>
    public static (int x, int y, int z) CellOf(D3 p) => ((int)Math.Floor(p.X / Cell), (int)Math.Floor(p.Y / Cell), (int)Math.Floor(p.Z / Cell));
    /// <summary>The range of cube indices the galaxy has: across the disc and up and down out of it.</summary>
    public const int XzCells = 16384, YCells = 256;
    static bool Inside(int x, int y, int z) => x >= -XzCells && x < XzCells && z >= -XzCells && z < XzCells && y >= -YCells && y < YCells;
    static long Key(int x, int y, int z) => (((long)(x + XzCells) << 15 | (long)(z + XzCells)) << 9) | (long)(y + YCells);
    const string B36 = "0123456789abcdefghijklmnopqrstuvwxyz";
    /// <summary>A made star's id: "g" and, in base 36, its cube and its number in it. Short, stable, and free of the characters addresses use ('/', ':', '_', '@', '.', '-').</summary>
    public static string IdOf(int x, int y, int z, int k) { ulong v = (ulong)Key(x, y, z) << 12 | (uint)k; var c = new char[12]; int n = c.Length; do { c[--n] = B36[(int)(v % 36)]; v /= 36; } while (v > 0); c[--n] = 'g'; return new string(c, n, c.Length - n); }
    /// <summary>The cube and number a made star's id names, or null for an id that is not one.</summary>
    public static (int x, int y, int z, int k)? Parse(string id)
    {
        if (id.Length < 2 || id.Length > 12 || id[0] != 'g') return null; ulong v = 0; foreach (var ch in id.AsSpan(1)) { int d = B36.IndexOf(ch); if (d < 0) return null; v = v * 36 + (ulong)d; }
        int k = (int)(v & 4095); v >>= 12; int y = (int)(v & 511) - YCells; v >>= 9; int z = (int)(v & 32767) - XzCells; v >>= 15; if (v >= 32768) return null; int x = (int)v - XzCells; return (x, y, z, k);
    }

    /// <summary>A star by id, made if it has not been: home, the first neighbour, or any made star. Null for an id that names no star.</summary>
    public Star? Get(string id)
    {
        if (id == StarSystem.Home) return Home; if (id == Neighbour) return Next; if (id == ColdBlack.Sim.Hole.Id) return Hole; if (_byId.TryGetValue(id, out var got)) return got; if (Parse(id) is not { } c || !Inside(c.x, c.y, c.z)) return null;
        foreach (var s in InCell(c.x, c.y, c.z)) if (s.Id == id) { if (_byId.Count > 100000) _byId.Clear(); _byId[id] = s; return s; } return null;
    }
    /// <summary>Stars asked for by id, kept without a lock: the drive asks for its route's ends every tick.</summary>
    readonly System.Collections.Concurrent.ConcurrentDictionary<string, Star> _byId = new();
    /// <summary>How many stars a cube was rolled to hold, counting any too close to home or the first neighbour that were never made (their numbers are skipped, so ids stay put). Cheap: no star is made.</summary>
    public int CountIn(int x, int y, int z)
    {
        if (!Inside(x, y, z)) return 0; double lam = Density(new D3((x + 0.5) * Cell, (y + 0.5) * Cell, (z + 0.5) * Cell)) * Cell * Cell * Cell; if (lam < 1e-7) return 0;
        var r = new Rng(Rng.Hash(Seed, (ulong)Key(x, y, z), 0xC0)); return Math.Min(4000, Poisson(ref r, lam));
    }
    static int Poisson(ref Rng r, double lam)
    {
        if (lam < 30) { double l = DMath.Exp(-lam), p = r.Unit(); int k = 0; while (p > l) { p *= r.Unit(); k++; } return k; }
        double g = Math.Sqrt(-2 * DMath.Log(1 - r.Unit())) * DMath.Cos(Math.Tau * r.Unit()); return Math.Max(0, (int)Math.Round(lam + Math.Sqrt(lam) * g));
    }
    /// <summary>The k-th star of a cube, made from its own hash alone: so the first few of a cube can be made without the rest (the chart does this far out). Null where it would have fallen too close to home or the first neighbour.</summary>
    public Star? Make(int x, int y, int z, int k)
    {
        var r = new Rng(Rng.Hash(Seed, (ulong)Key(x, y, z), (ulong)k + 1)); var at = new D3((x + r.Unit()) * Cell, (y + r.Unit()) * Cell, (z + r.Unit()) * Cell);
        if ((at - D3.Zero).Length < MinSep || Next != null && (at - Next.Ly).Length < MinSep || (at - Centre).LengthSq < ColdBlack.Sim.Hole.Clear * ColdBlack.Sim.Hole.Clear) return null;   /* nothing made on top of the black hole at the middle */
        var id = IdOf(x, y, z, k); var seed = SystemSeed(World, id); Shape(at, out double arm, out double core); var kind = StarKind.Roll(ref r, arm, core); var claim = ClaimAt(at); var cat = CatalogName(x, y, z, k);
        return new(id, claim.IsWild ? cat : GivenName(x, y, z, k), at, seed) { Kind = kind, Claim = claim, Catalog = cat };
    }
    /// <summary>Every star in a cube, made once and kept (the cache is let go of past a few hundred thousand cubes; a cube made again is the same).</summary>
    public Star[] InCell(int x, int y, int z)
    {
        long key = Key(x, y, z); lock (_cells) if (_cells.TryGetValue(key, out var have)) return have;
        var l = new List<Star>(); int n = CountIn(x, y, z); for (int k = 0; k < n; k++) if (Make(x, y, z, k) is { } s) l.Add(s);
        foreach (var f in _fixed) if (CellOf(f.Ly) == (x, y, z)) l.Add(f);
        var a = l.ToArray(); lock (_cells) { if (_cells.Count > 300000) _cells.Clear(); _cells[key] = a; } return a;
    }
    /// <summary>Every star within so many light years of a point, nearest first (ties by id).</summary>
    public List<(Star s, double ly)> Near(D3 at, double ly)
    {
        var l = new List<(Star, double)>(); var (x0, y0, z0) = CellOf(at - new D3(ly, ly, ly)); var (x1, y1, z1) = CellOf(at + new D3(ly, ly, ly)); y0 = Math.Max(y0, -YCells); y1 = Math.Min(y1, YCells - 1);
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) foreach (var s in InCell(x, y, z)) { double d = (s.Ly - at).Length; if (d <= ly) l.Add((s, d)); }
        l.Sort((a, b) => a.Item2 != b.Item2 ? a.Item2.CompareTo(b.Item2) : string.CompareOrdinal(a.Item1.Id, b.Item1.Id)); return l;
    }
    /// <summary>Every star within so many light years of a point, in no useful order (but the same every time): for searches that weigh them all anyway.</summary>
    public List<Star> Within(D3 at, double ly)
    {
        var l = new List<Star>(); var (x0, y0, z0) = CellOf(at - new D3(ly, ly, ly)); var (x1, y1, z1) = CellOf(at + new D3(ly, ly, ly)); y0 = Math.Max(y0, -YCells); y1 = Math.Min(y1, YCells - 1); double l2 = ly * ly;
        for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) foreach (var s in InCell(x, y, z)) if ((s.Ly - at).LengthSq <= l2) l.Add(s); return l;
    }
    /// <summary>The stars within so many light years of one, nearest first, not counting itself.</summary>
    public List<(Star s, double ly)> Near(Star from, double ly) { var l = Near(from.Ly, ly); l.RemoveAll(x => x.s.Id == from.Id); return l; }
}

/// <summary>The jump drive's numbers: how far a ship can jump and what it burns, both set by how heavy she is. Deliberately simple and not yet balanced; see docs/galaxy.md. The route planner is in Route.cs.</summary>
public static partial class JumpDrive
{
    /// <summary>The mass the other numbers are quoted for: an empty Kestrel, tonnes.</summary>
    public const double RefMass = 38;
    /// <summary>The longest jump a ship of RefMass can make, light years. Heavier ships jump shorter: the reach goes as the cube root of RefMass over her mass, so a full Pelican still reaches the nearest star.</summary>
    public const double Reach = 9;
    /// <summary>Fuel units a ship of RefMass burns per light year. A ship twice as heavy burns twice as much over the same distance.</summary>
    public const double FuelPerLy = 5;
    /// <summary>What goods weigh, tonnes per unit of hold space, and what a unit of fuel weighs, tonnes.</summary>
    public const double CargoTonnes = 0.25, FuelTonnes = 0.05;
    /// <summary>Seconds the drive takes to charge before it jumps, and seconds spent between the stars.</summary>
    public const double Charge = 12, Transit = 6;
    /// <summary>The pull (m/s²) of any one planet or moon a ship must be clear of before the drive will charge: out of its gravity well. The star's own pull does not count.</summary>
    public const double Well = 0.003;
    /// <summary>A ship comes out of a jump this many of the star's own radii from it (a sun eight times as wide as ours from home, for a star like ours), on the side facing the star she came from, and supercruises out to the worlds from there.</summary>
    public const double ArriveOut = 30;

    /// <summary>Her mass now, tonnes: hull, what is in the hold, and the fuel in her tanks.</summary>
    public static double Mass(Ship s) => s.H.Mass + s.CargoBulk() * CargoTonnes + s.Fuel * FuelTonnes;
    /// <summary>The longest jump, light years, for a ship of this mass.</summary>
    public static double Range(double mass, double drive = 1) => Reach * drive * DMath.Cbrt(RefMass / Math.Max(1, mass));
    /// <summary>Her longest jump now, light years: her mass and her hull's drive.</summary>
    public static double Range(Ship s) => Range(Mass(s), s.Drive);
    /// <summary>Fuel a jump of so many light years burns for her as she is: her mass and her drive's setting.</summary>
    public static double Fuel(Ship s, double ly) => Fuel(Mass(s), ly) * s.JumpBurn;
    /// <summary>Fuel a jump of so many light years burns for a ship of this mass.</summary>
    public static double Fuel(double mass, double ly) => FuelPerLy * ly * mass / RefMass;

    /// <summary>One leg of a route.</summary>
    /// <summary>One jump of a route: from, to, how far, the fuel it burns, and whether she fills her tanks at its start (a station there sells fuel, and what is left would not see her to the next star that does).</summary>
    public sealed record Leg(Star From, Star To, double Ly, double Fuel, bool Refuel = false);
}
