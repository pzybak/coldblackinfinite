namespace ColdBlack.Sim;

/// <summary>A star on the galaxy chart: its system's id (the first part of every address in it, such as "s1/st0"), its name, where it is in light years from the home star, and the seed its system is built from.
/// The chart's axes are the same as every system's own: a star that lies along +X from here is seen along +X in this system's sky.</summary>
public sealed record Star(string Id, string Name, D3 Ly, ulong Seed)
{
    /// <summary>Light years to another star.</summary>
    public double To(Star o) => (o.Ly - Ly).Length;
}

/// <summary>Layer 0 of the galaxy model: the stars, where they are and what they are called, all from the world's seed. Nothing here is saved; a system is only built (<see cref="StarSystem.Generate"/>) when something needs it.</summary>
public sealed class Galaxy
{
    /// <summary>Stars in a world for now: the home system and one neighbour. The chart, the planner and the jump drive work for any number.</summary>
    public const int Count = 2;
    /// <summary>How far, in light years, the first neighbour lies from home: inside the reach of every hull, empty or full (see <see cref="JumpDrive.Range"/>).</summary>
    public const double NearLo = 4, NearHi = 5;
    /// <summary>The closest two stars may lie, and the average room each star has round it on the chart, in light years.</summary>
    public const double MinSep = 2, Spacing = 5;

    public readonly List<Star> Stars = new(); public ulong Seed;
    readonly Dictionary<string, Star> _by = new();
    public Star? Get(string id) => _by.GetValueOrDefault(id);
    public Star Home => Stars[0];

    /// <summary>The seed a star's system is built from. The home system keeps the world's own, so every world made before there were other stars is unchanged.</summary>
    public static ulong SystemSeed(ulong world, string id) => id == StarSystem.Home ? world : Rng.Hash(world, "star:" + id);
    /// <summary>A system's name without building it: the first word its generator rolls.</summary>
    public static string NameOf(ulong systemSeed) { var r = new Rng(Rng.Hash(systemSeed, "system")); return StarSystem.Word(ref r); }

    /// <summary>The chart for a world: home at the middle, the first neighbour a few light years off, the rest scattered through a flat disc about <see cref="Spacing"/> apart.</summary>
    public static Galaxy Of(ulong world, int n = Count)
    {
        var g = new Galaxy { Seed = Rng.Hash(world, "galaxy") }; var r = new Rng(g.Seed); double disc = Spacing * Math.Sqrt(Math.Max(1, n) / Math.PI) * 1.2;
        g.Add(new(StarSystem.Home, NameOf(world), D3.Zero, world));
        for (int i = 1; i < n; i++)
        {
            string id = "s" + i; D3 at = D3.Zero;
            for (int k = 0; k < 400; k++)
            {
                if (i == 1) { double a = r.Range(0, Math.Tau), d = r.Range(NearLo, NearHi), z = r.Range(-0.15, 0.15); at = new D3(Math.Cos(a), z, Math.Sin(a)).Norm() * d; }
                else { double a = r.Range(0, Math.Tau), d = disc * Math.Sqrt(r.Unit()); at = new(Math.Cos(a) * d, r.Range(-1, 1) * Spacing * 0.2, Math.Sin(a) * d); }
                if (g.Stars.All(s => (s.Ly - at).Length >= MinSep)) break;
            }
            var seed = SystemSeed(world, id); g.Add(new(id, NameOf(seed), at, seed));
        }
        return g;
    }
    void Add(Star s) { Stars.Add(s); _by[s.Id] = s; }
    /// <summary>The stars within so many light years of one, nearest first, not counting itself.</summary>
    public IEnumerable<(Star s, double ly)> Near(Star from, double ly) => Stars.Where(s => s != from).Select(s => (s, from.To(s))).Where(x => x.Item2 <= ly).OrderBy(x => x.Item2);
}

/// <summary>The jump drive's numbers: how far a ship can jump and what it burns, both set by how heavy she is. Deliberately simple and not yet balanced; see docs/galaxy.md.</summary>
public static class JumpDrive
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
    /// <summary>A ship comes out of a jump this many times the radius of the gravity well (<see cref="Well"/>) of the world the system's main station is at, on the side facing the star she came from: a short supercruise from the station, and the drive free to charge again at once.</summary>
    public const double ArriveOut = 1.15;

    /// <summary>Her mass now, tonnes: hull, what is in the hold, and the fuel in her tanks.</summary>
    public static double Mass(Ship s) => s.H.Mass + s.CargoBulk() * CargoTonnes + s.Fuel * FuelTonnes;
    /// <summary>The longest jump, light years, for a ship of this mass.</summary>
    public static double Range(double mass) => Reach * Math.Cbrt(RefMass / Math.Max(1, mass));
    /// <summary>Fuel a jump of so many light years burns for a ship of this mass.</summary>
    public static double Fuel(double mass, double ly) => FuelPerLy * ly * mass / RefMass;

    /// <summary>One leg of a route.</summary>
    public sealed record Leg(Star From, Star To, double Ly, double Fuel);
    /// <summary>The cheapest chain of jumps from one star to another for a ship of this mass, each no longer than her reach: Dijkstra over the stars, weighing each leg by its fuel (ties to fewer jumps). The mass is taken as it is now for every leg. Null if there is no way.</summary>
    public static List<Leg>? Route(Galaxy g, string from, string to, double mass)
    {
        var a = g.Get(from); var b = g.Get(to); if (a == null || b == null) return null; if (a == b) return new(); double reach = Range(mass);
        var cost = new Dictionary<Star, (double fuel, int jumps)> { [a] = (0, 0) }; var prev = new Dictionary<Star, Star>(); var done = new HashSet<Star>(); var q = new PriorityQueue<Star, (double, int)>(); q.Enqueue(a, (0, 0));
        while (q.TryDequeue(out var s, out var c))
        {
            if (!done.Add(s)) continue; if (s == b) break;
            foreach (var n in g.Stars)
            {
                if (done.Contains(n)) continue; double ly = s.To(n); if (ly > reach) continue; var nc = (c.Item1 + Fuel(mass, ly), c.Item2 + 1);
                if (!cost.TryGetValue(n, out var old) || nc.Item1 < old.fuel - 1e-9 || Math.Abs(nc.Item1 - old.fuel) <= 1e-9 && nc.Item2 < old.jumps) { cost[n] = nc; prev[n] = s; q.Enqueue(n, nc); }
            }
        }
        if (!prev.ContainsKey(b)) return null; var legs = new List<Leg>(); for (var x = b; x != a; x = prev[x]) { var p = prev[x]; double ly = p.To(x); legs.Add(new(p, x, ly, Fuel(mass, ly))); } legs.Reverse(); return legs;
    }
}
