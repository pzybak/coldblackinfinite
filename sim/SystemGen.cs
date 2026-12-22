namespace ColdBlack.Sim;

/// <summary>What kind of place a generated system is, by how it was settled: what its stations make and need, and what there is to do there.</summary>
public enum Settled
{
    /// <summary>A busy old world: a big city where there is air, a station of every kind, few wrecks.</summary>
    Core,
    /// <summary>Refineries and foundries: buys ore and food, sells metal, parts and machines.</summary>
    Industrial,
    /// <summary>Camps on the moons, a smelter and a warren: sells ore, needs food, water and parts.</summary>
    Mining,
    /// <summary>Farm rings and a garden world: sells food, textiles and wine, needs machines and chemicals.</summary>
    Farming,
    /// <summary>One camp or one station, and unclaimed ground and rock round it.</summary>
    Frontier,
    /// <summary>Given up: wrecks to strip, perhaps a scavengers' den, nobody's law.</summary>
    Derelict,
    /// <summary>Nobody ever came: rocks, ore and nothing else.</summary>
    Empty,
}

public partial class StarSystem
{
    /// <summary>The star this system is built round. Home's is read back from its star after the fact.</summary>
    public StarKind Sun = null!;
    /// <summary>What kind of place it is. Home counts as a core world.</summary>
    public Settled Character = Settled.Core;
    /// <summary>The powers that own it, strongest first; empty for nobody's.</summary>
    public string[] Owners = Array.Empty<string>();
    /// <summary>How many wrecks and rock clusters it started with: renewal keeps that many going (and more with more players), so an empty system does not fill with wrecks and a dead one does not run out.</summary>
    public int WrecksAtStart = 3, FieldsAtStart = 3;
    /// <summary>How many sites of a kind ("wk" or "fd") renewal keeps something left in, for the number the world as a whole wants (<see cref="World.SlotsWanted"/>, three and more with more players).</summary>
    public int Wanted(string kind, int world) => Id == Home ? world : Math.Max(0, world - 3 + (kind == "wk" ? WrecksAtStart : FieldsAtStart));

    /// <summary>Home's star as a <see cref="StarKind"/>: mass, radius and temperature read off the body.</summary>
    static StarKind KindFrom(Body sun) { double m = sun.Mu / (G * 1.989e30), rad = sun.R / 6.957e8; return new(ClassOf(sun.TempK), m, Math.Pow(m, 3.5), sun.TempK, rad); }
    /// <summary>The spectral class of a star by its surface temperature.</summary>
    public static char ClassOf(double t) => t >= 10000 ? 'B' : t >= 7500 ? 'A' : t >= 6000 ? 'F' : t >= 5200 ? 'G' : t >= 3700 ? 'K' : 'M';

    /// <summary>A system other than home, built round its star: worlds placed by the star's kind, then who settled it and how (<see cref="Settled"/>), then its stations, camps, cities, wrecks, rocks and odd places.
    /// Each stage rolls from a stream of its own, so changing one leaves the others where they were. The system's name is the first roll of the "system" stream, as the chart reads it (<see cref="Galaxy.NameOf"/>).</summary>
    public static StarSystem Generated(ulong seed, string id, StarKind kind, string[] owners)
    {
        var r = new Rng(Rng.Hash(seed, "system")); var s = new StarSystem { Id = id, Seed = seed, Name = Word(ref r), Sun = kind, Owners = owners };
        var belts = Worlds(s, kind, ref r); Air.Fill(s);
        var q = new Rng(Rng.Hash(seed, "settled")); s.Character = CharacterOf(s, owners, id == "s1", ref q);
        Settle(s, belts);
        foreach (var x in s.Sites) if (x.Ground != "") x.Ground = World.InSystem(x.Ground, id); foreach (var c in s.Cities) c.SysId = id;
        return s;
    }

    // =================================================================== worlds

    /// <summary>The star, its planets and their moons, and where any belt of rubble lies (in AU). Red dwarfs keep a few worlds packed in close; stars like the sun five to eight spread out as home's are; hot white stars a few, far out.
    /// Giants form past the snow line and gather moons, some of them big enough to hold air; now and then a giant sits close in, and the rubble where the giants start is left as a belt.</summary>
    static List<double> Worlds(StarSystem s, StarKind k, ref Rng r)
    {
        double hz = Math.Sqrt(k.Lum), snow = 2.7 * hz; var star = new Body { Id = 0, Name = s.Name, Kind = BodyKind.Star, R = 6.957e8 * k.Radius, Mu = G * 1.989e30 * k.Mass, TempK = k.TempK, Spin = r.Int(400, 900) * 3600, Seed = (int)r.Int(0, 99999) }; s.Bodies.Add(star);
        var belts = new List<double>(); int n; double sma, lo, hi;
        switch (k.Class)
        {
            case 'M': n = (int)r.Int(3, 6); sma = hz * r.Range(0.25, 0.45); lo = 1.35; hi = 1.75; break;
            case 'A' or 'B' or 'O': n = (int)r.Int(3, 6); sma = hz * r.Range(0.25, 0.4); lo = 1.45; hi = 1.85; break;
            default: n = (int)r.Int(4, 8); sma = hz * r.Range(0.28, 0.42); lo = 1.48; hi = 2.05; break;
        }
        bool hotGiant = k.Class is 'F' or 'G' or 'K' && r.Chance(10), beltTried = false; int made = 0;
        while (made < n && sma < 90)
        {
            if (!beltTried && sma > snow * 0.7) { beltTried = true; if (r.Chance(45)) { belts.Add(sma); sma *= r.Range(lo, hi); continue; } }   /* rubble that never made a world, where the giants start */
            bool giant = sma > snow * 0.8 && r.Chance(70) || made == 0 && hotGiant; double me = giant ? r.Int(15, 400) : r.Int(8, 400) / 100.0;
            double re = giant ? (me > 60 ? r.Int(90, 115) / 10.0 : r.Int(35, 50) / 10.0) : Math.Pow(me, 0.28);
            double teq = 278 * Math.Pow(k.Lum, 0.25) / Math.Sqrt(sma); bool atm = giant || me > 0.35 && teq < 700;
            if (!giant && k.Class == 'M' && sma < hz * 0.7 && r.Chance(35)) atm = false;   /* a red dwarf's flares stripped it */
            var kind = giant ? (me > 60 ? BodyKind.Gas : BodyKind.IceGiant) : teq > 700 ? BodyKind.Lava : teq < 210 ? BodyKind.Ice : atm && me > 0.6 && teq is > 245 and < 310 ? BodyKind.Ocean : atm ? BodyKind.Desert : BodyKind.Rock;
            var b = Planet(ref r, s, kind, me, re, 0, sma * AU, $"{s.Name} {Roman(made + 1)}"); b.TempK = teq; b.Atmosphere = atm; b.Rings = giant && r.Chance(55) || !giant && me > 1.2 && r.Chance(6); s.Bodies.Add(b);
            Moons(s, b, giant, me, teq, sma, ref r); made++; sma *= r.Range(lo, hi);
        }
        if (k.Companion > 0)
        {   // a dim second star far out: it lights nothing, but it hangs in every sky of the system
            var c = StarKind.Main('M', k.Companion); double a = Math.Max(sma * 1.6, 60 * Math.Max(1, hz));
            var b = Planet(ref r, s, BodyKind.Star, 0, 0, 0, a * AU, $"{s.Name} B"); b.R = 6.957e8 * c.Radius; b.Mu = G * 1.989e30 * c.Mass; b.TempK = c.TempK; b.Spin = r.Int(400, 900) * 3600; b.Ecc = 0; s.Bodies.Add(b);
        }
        return belts;
    }
    /// <summary>A planet's moons: two to five round a gas giant, one to three round an ice giant, perhaps one or two round a big rocky world. Some giants' moons are big: cold ones keep a nitrogen sky, warm ones an air of their own.</summary>
    static void Moons(StarSystem s, Body b, bool giant, double me, double teq, double sma, ref Rng r)
    {
        int moons = b.Kind == BodyKind.Gas ? (int)r.Int(2, 5) : b.Kind == BodyKind.IceGiant ? (int)r.Int(1, 3) : me > 0.3 && r.Chance(40) ? (me > 2 && r.Chance(25) ? 2 : 1) : 0;
        double hill = sma * AU * Math.Cbrt(b.Mu / (3 * s.Bodies[0].Mu));
        for (int k = 0; k < moons; k++)
        {
            bool big = giant && r.Chance(18); double mm = big ? r.Range(0.03, 0.25) : r.Int(2, 40) / 1000.0, ms = Math.Min(b.R * (giant ? 6 : 28) * (1 + k * 0.8), hill * (0.12 + 0.08 * k)); if (ms < b.R * 4) break;
            bool atm = big && (teq < 210 || mm > 0.1 && teq < 340); var kind = teq > 700 ? BodyKind.Lava : teq < 210 ? BodyKind.Ice : atm && teq is > 245 and < 310 ? BodyKind.Ocean : atm ? BodyKind.Desert : BodyKind.Rock;
            if (kind == BodyKind.Lava) atm = false;
            var mo = Planet(ref r, s, kind, mm, Math.Pow(mm, 0.3), b.Id, ms, $"{b.Name}{(char)('a' + k)}"); mo.TempK = teq; mo.Atmosphere = atm; s.Bodies.Add(mo);
        }
    }

    // =================================================================== who came

    /// <summary>How a system was settled, from who owns it and what it has: breathable worlds draw people and farms, airless moons and bright stars draw miners, giants draw industry; red dwarfs stay frontier.
    /// The owners lean it their way: the Authority builds cores, the Charter industry, the Republics camps and frontiers, the Protectorate forts and foundries. A system nobody owns is dead or empty; the first neighbour is always lived in.</summary>
    static Settled CharacterOf(StarSystem s, string[] owners, bool near, ref Rng r)
    {
        var k = s.Sun; bool fit = s.Bodies.Any(b => b.Landable && Air.Fit(b)), air = s.Bodies.Any(b => b.Landable && b.SurfaceP > 0 && !Air.Giant(b) && Habitable(b) > 0.25);
        int rocks = s.Bodies.Count(b => b.Landable && b.SurfaceP <= 0), giants = s.Bodies.Count(Air.Giant);
        if (owners.Length == 0) return r.Chance(45) ? Settled.Derelict : Settled.Empty;
        double bright = k.Class is 'A' or 'B' or 'O' ? 1.4 : 1, red = k.Class == 'M' ? 1.5 : 1;
        var w = new Dictionary<Settled, double>
        {
            [Settled.Core] = (fit ? 30 : air ? 10 : 3) * (k.Class is 'G' or 'K' ? 1.3 : bright > 1 ? 0.4 : 1),
            [Settled.Industrial] = 12 + giants * 2.5,
            [Settled.Mining] = (6 + rocks * 2.5) * bright,
            [Settled.Farming] = fit ? 24 : air ? 8 : 3,
            [Settled.Frontier] = near ? 0 : 15 * red,
            [Settled.Derelict] = near ? 0 : 5,
        };
        void Lean(Settled c, double f) => w[c] *= f;
        switch (owners[0])
        {
            case "Concord Authority": Lean(Settled.Core, 1.6); Lean(Settled.Frontier, 0.6); break;
            case "Halcyon Charter": Lean(Settled.Industrial, 1.6); Lean(Settled.Farming, 1.2); break;
            case "Hollow Republics": Lean(Settled.Frontier, 1.6); Lean(Settled.Mining, 1.4); Lean(Settled.Core, 0.6); break;
            case "Vanguard Protectorate": Lean(Settled.Industrial, 1.3); Lean(Settled.Frontier, 1.3); Lean(Settled.Farming, 0.7); break;
        }
        double sum = w.Values.Sum(), x = r.Unit() * sum; foreach (var (c, v) in w) { x -= v; if (x < 0) return c; } return Settled.Industrial;
    }
}
