namespace ColdBlack.Sim;

public enum BodyKind { Star, Rock, Desert, Ocean, Ice, Lava, Gas, IceGiant }

public class Body
{
    public int Id, Parent = -1; public string Name = ""; public BodyKind Kind;
    public double R, Mu;                         // radius m, GM
    public double Sma, Ecc, Incl, Lan, Argp, M0; // orbit about Parent
    public double Spin, Tilt, TempK; public bool Rings, Atmosphere; public int Seed;
    /// <summary>The air, worked out from the physics above by <see cref="Air.Fill"/>: pressure at the mean radius in pascals, scale height in metres, surface temperature in kelvin, mean molar mass in kg/mol, what it is made of, and its colour seen from space (0xRRGGBB). All zero and "none" for an airless body.</summary>
    public double SurfaceP, ScaleH, SurfaceT, Molar; public string Gas = "none"; public uint AirCol;
    /// <summary>Whether a ship may come down on it for now: solid, light enough for some hull's belly thrusters, and without air that would crush or cook her (<see cref="Air"/>). Which hulls can is <see cref="HullDef.Lifts"/>.</summary>
    public bool Landable;
    /// <summary>The ground, for solid bodies. Built on first use; the same every time.</summary>
    public Terrain Land => _land ??= new Terrain(this); Terrain? _land;
    /// <summary>Surface gravity in m/s².</summary>
    public double SurfaceG => Mu / (R * R);
}
/// <summary>Where a station, wreck or asteroid field rides: a circular orbit, computed from the clock like the planets.</summary>
public partial class SiteDef
{
    public string Id = "", Name = "", Type = "", Def = ""; public int Body; public double Sma, Incl, Lan, M0; public ulong Seed;
    public string[] Companies = Array.Empty<string>(); public string Faction = "";
    /// <summary>For a site that stands on a body's ground (an outpost), the id of the ground frame it stands in; empty for one in orbit.</summary>
    public string Ground = "";
}

/// <summary>Layer 1 of the galaxy model: everything here is rebuilt from the seed and never saved.</summary>
public partial class StarSystem
{
    public const double G = 6.6743e-11, AU = 1.495978707e11;
    public string Id = Home, Name = ""; public ulong Seed; public List<Body> Bodies = new(); public List<SiteDef> Sites = new();
    /// <summary>Made for the chart only (<see cref="World.Chart"/>): its camps and cities are left out. Never run.</summary>
    public bool Light;

    // ---- addresses: every place is "system/place", such as "home/st0" or "home/b3", so it means one thing in the whole galaxy ----
    public const string Home = "home";
    /// <summary>The full address of something in this system. The only place addresses are put together.</summary>
    public string Ref(string local) => Id + "/" + local;
    public string Ref(Body b) => Ref("b" + b.Id);
    public static string SystemOf(string id) => id.IndexOf('/') is >= 0 and var i ? id[..i] : "";
    public static string Local(string id) => id[(id.IndexOf('/') + 1)..];
    /// <summary>The star, planet or moon at an address, or null if it is something else or in another system.</summary>
    public Body? BodyAt(string id) => SystemOf(id) == Id && Local(id) is ['b', .. var n] && int.TryParse(n, out var i) && i >= 0 && i < Bodies.Count ? Bodies[i] : null;

    static readonly string[] A = { "Ker", "Vos", "Tal", "Mor", "Ish", "Cal", "Den", "Ori", "Sab", "Hel", "Nar", "Umb" }, B = { "a", "o", "i", "u", "ae", "e" }, C = { "rin", "dax", "meth", "lune", "sk", "thane", "vex", "ros", "quay", "nith" };
    public static string Word(ref Rng r) => r.Pick(A) + r.Pick(B) + r.Pick(C);
    public static readonly string[] Companies = { "Orecore Extraction", "Halden Metals", "Tessaract Shipworks", "Kessler-Vance Arms", "Saint Clair Biomedical", "Lattice Systems", "Ansel Freight", "Gatewright Consortium", "Pell & Okafor Credit", "Sunfall Power" };

    /// <summary>A system from its seed. <paramref name="star"/>, for a star of the galaxy (<see cref="Galaxy"/>), gives its name and its kind (<see cref="Star.Kind"/>: mass, radius, temperature, luminosity), and its <see cref="Star.Claim"/> says whose space it is in: the system is built round them (<see cref="Generated"/>). Without one (home, the first neighbour) the generator rolls its own star and builds the system as it always has, to the last number; the address only labels it.</summary>
    public static StarSystem Generate(ulong seed, string id = Home, Star? star = null)
    {
        if (star != null) return Generated(seed, id, star);
        var r = new Rng(Rng.Hash(seed, "system")); var s = new StarSystem { Id = id, Seed = seed, Name = Word(ref r) };
        // star: mass in thousandths of a sun; luminosity ~ M^3.5, radius ~ M^0.8
        double m = r.Int(350, 1400) / 1000.0, lum = DMath.Pow(m, 3.5), tStar = 5772 * DMath.Pow(m, 0.54), rad = 6.957e8 * DMath.Pow(m, 0.8);
        s.Bodies.Add(new() { Id = 0, Name = s.Name, Kind = BodyKind.Star, R = rad, Mu = G * 1.989e30 * m, TempK = tStar, Spin = r.Int(400, 900) * 3600, Seed = (int)r.Int(0, 99999) });
        int n = (int)r.Int(5, 8); double hz = Math.Sqrt(lum), sma = hz * r.Int(280, 420) / 1000.0, snow = 2.7 * hz;
        for (int i = 0; i < n; i++)
        {
            bool giant = sma > snow * 0.8 && r.Chance(70); double me = giant ? r.Int(15, 400) : r.Int(8, 400) / 100.0;
            double re = giant ? (me > 60 ? r.Int(90, 115) / 10.0 : r.Int(35, 50) / 10.0) : DMath.Pow(me, 0.28);
            double teq = 278 * DMath.Pow(lum, 0.25) / Math.Sqrt(sma); bool atm = giant || (me > 0.35 && teq < 700);
            var kind = giant ? (me > 60 ? BodyKind.Gas : BodyKind.IceGiant) : teq > 700 ? BodyKind.Lava : teq < 210 ? BodyKind.Ice : atm && me > 0.6 && teq is > 245 and < 310 ? BodyKind.Ocean : atm ? BodyKind.Desert : BodyKind.Rock;
            var b = Planet(ref r, s, kind, me, re, 0, sma * AU, $"{s.Name} {Roman(i + 1)}"); b.TempK = teq; b.Atmosphere = atm; b.Rings = giant && r.Chance(55); s.Bodies.Add(b); int pid = b.Id;
            int moons = giant ? (int)r.Int(1, 3) : r.Chance(45) ? 1 : 0;
            for (int k = 0; k < moons; k++)
            {
                double mm = r.Int(2, 40) / 1000.0, hill = sma * AU * DMath.Cbrt(b.Mu / (3 * s.Bodies[0].Mu)), ms = Math.Min(b.R * (giant ? 7 : 28) * (1 + k * 0.9), hill * (0.2 + 0.1 * k));
                var mo = Planet(ref r, s, teq < 200 ? BodyKind.Ice : BodyKind.Rock, mm, DMath.Pow(mm, 0.3), pid, ms, $"{b.Name}{(char)('a' + k)}"); mo.TempK = teq; s.Bodies.Add(mo);
            }
            sma *= r.Int(148, 205) / 100.0;
        }
        // sites: stations where there is a reason for one, then wrecks and rock clusters
        var planets = s.Bodies.Where(b => b.Parent == 0).ToList(); var home = planets.OrderBy(b => Math.Abs(b.TempK - 280)).First();
        var types = new[] { "Trade hub", "Refinery", "Agri-ring", "Foundry" }; var order = planets.Where(b => b != home).OrderBy(b => Math.Abs(b.Sma - home.Sma)).Take(3).ToList(); order.Insert(0, home);
        var factions = new[] { "Concord Authority", "Halcyon Charter", "Hollow Republics", "Vanguard Protectorate" }; int owner = (int)r.Int(0, 2);
        var comp = Companies.ToList(); for (int i = comp.Count - 1; i > 0; i--) { int j = (int)r.Int(0, i); (comp[i], comp[j]) = (comp[j], comp[i]); }
        for (int i = 0; i < 4; i++)
        {
            var b = order[i % order.Count]; string[] suffix = { "Exchange", "Smelter", "Gardens", "Works" };
            string w = Word(ref r); s.Sites.Add(Site(ref r, s.Ref($"st{i}"), $"{w} {suffix[i]}", types[i], "station", b, r.Int(14, 22) / 10.0)); var st = s.Sites[^1]; st.Faction = factions[i == 0 ? 0 : owner]; st.Companies = new[] { comp[i], comp[i + 4], comp[(i + 8) % 10] };
        }
        /* home and the first neighbour keep the stations' names they were always given (their words are kept from every other star's name, Galaxy.GivenName); the neighbour's wrecks and fields are after its star, as every other system's are, or it would share home's wrecks */
        string[] ships = { "Patient Margin", "Ninth Invoice", "Low Tithe", "Saint of Ballast", "Quiet Collateral", "Iron Remittance" };
        for (int i = 0; i < 3; i++) { var b = i == 0 ? home : r.Pick(planets); var ship = ships[(i * 2 + (int)r.Int(0, 1)) % 6]; s.Sites.Add(Site(ref r, s.Ref($"wk{i}"), id != Galaxy.Neighbour ? $"Derelict: {ship}" : s.Wreck("Derelict", Array.IndexOf(Naming.Lost, ship)), "Derelict", "wreck", b, r.Int(24, 33) / 10.0)); }
        for (int i = 0; i < 3; i++) { var b = i == 0 ? home : r.Pick(planets); string w = Word(ref r); s.Sites.Add(Site(ref r, s.Ref($"fd{i}"), s.Numbered($"Rock cluster {(id != Galaxy.Neighbour ? w : s.Name)}", r.Int(10, 99)), "Asteroids", "field", b, r.Int(36, 45) / 10.0)); }
        // the Warren has a roll of its own, so systems made before there was one keep everything else where it was
        { var q = new Rng(Rng.Hash(seed, "warren")); var b = order[^1]; string ww = Word(ref q); var st = Site(ref q, s.Ref("st4"), $"{ww} Warren", "Habitat", "station", b, q.Int(14, 22) / 10.0); double gap = Math.Abs((st.Sma - s.Sites.Where(x => x.Body == b.Id).Select(x => x.Sma).DefaultIfEmpty(0).MinBy(x => Math.Abs(x - st.Sma))) / b.R); if (gap < 0.02) st.Sma += b.R * 0.05; st.Faction = factions[2]; st.Companies = new[] { comp[3], comp[6], comp[9] }; s.Sites.Insert(4, st); }
        Air.Fill(s); Outposts(s, seed); PlaceCities(s, seed); s.Sun = KindFrom(s.Bodies[0]); return s;
    }
    public static readonly string[] Lost = { "Patient Margin", "Ninth Invoice", "Low Tithe", "Saint of Ballast", "Quiet Collateral", "Iron Remittance", "Second Mortgage", "Fair Copy", "Widow's Portion", "Net Thirty", "Honest Weight", "Cold Comfort", "Late Amendment", "Paid in Kind", "Long Division", "Small Print", "Good Faith", "Final Draft", "Kindly Remit", "Tare Weight", "Plain Tobacco", "Without Prejudice", "Salt and Iron", "Further Notice" };
    /// <summary>A wreck ("wk") or rock cluster ("fd") that was not there at the start: the same one every time for the same system, slot and turn.</summary>
    public SiteDef Wander(string kind, int slot, int turn, string local)
    {
        if (turn == 0 && Sites.FirstOrDefault(s => Local(s.Id) == local) is { } first) return first; var r = new Rng(Rng.Hash(Seed, $"{kind}{slot}-{turn}")); var planets = Bodies.Where(b => b.Parent == 0 && b.Kind != BodyKind.Star).ToList(); var b = r.Pick(planets); bool wreck = kind == "wk";
        string name; if (wreck) name = Wreck("Derelict", (slot * 7 + turn * 5 + (int)r.Int(0, 2)) % Lost.Length, Ref(local)); else { Word(ref r); name = Numbered($"Rock cluster {Name}", r.Int(10, 99), Ref(local)); }   /* the old word still rolled, so nothing after it moves */
        var s = Site(ref r, Ref(local), name, wreck ? "Derelict" : "Asteroids", wreck ? "wreck" : "field", b, (wreck ? r.Int(24, 33) : r.Int(36, 45)) / 10.0);
        for (int k = 0; k < 40 && Sites.Any(o => o.Body == b.Id && o.Id != s.Id && Math.Abs(o.Sma - s.Sma) < b.R * 0.02); k++) s.Sma += b.R * 0.023; return s;
    }
    static SiteDef Site(ref Rng r, string id, string name, string type, string def, Body b, double radii) => new() { Id = id, Name = name, Type = type, Def = def, Body = b.Id, Sma = b.R * radii, Incl = r.Int(-250, 250) / 1000.0, Lan = r.Int(0, 6283) / 1000.0, M0 = r.Int(0, 6283) / 1000.0, Seed = r.Next() };
    static Body Planet(ref Rng r, StarSystem s, BodyKind k, double me, double re, int parent, double sma, string name) => new()
    {
        Id = s.Bodies.Count, Parent = parent, Name = name, Kind = k, R = re * 6.371e6, Mu = 3.986e14 * me, Sma = sma, Ecc = r.Int(0, 60) / 1000.0, Incl = r.Int(-40, 40) / 1000.0,
        Lan = r.Int(0, 6283) / 1000.0, Argp = r.Int(0, 6283) / 1000.0, M0 = r.Int(0, 6283) / 1000.0, Spin = r.Int(9, 60) * 3600, Tilt = r.Int(0, 500) / 1000.0, Seed = (int)r.Int(0, 99999)
    };
    static string Roman(int n) => new[] { "", "I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX" }[n];

    // ---- clockwork: position from the time alone ----
    static D3 Orbit(double mu, double sma, double ecc, double incl, double lan, double argp, double m0, double t)
    {
        double M = (m0 + Math.Sqrt(mu / (sma * sma * sma)) * t) % (2 * Math.PI), E = M; for (int i = 0; i < 6; i++) E -= (E - ecc * DMath.Sin(E) - M) / (1 - ecc * DMath.Cos(E));
        double x = sma * (DMath.Cos(E) - ecc), y = sma * Math.Sqrt(1 - ecc * ecc) * DMath.Sin(E);
        double ca = DMath.Cos(argp), sa = DMath.Sin(argp), xp = x * ca - y * sa, yp = x * sa + y * ca, ci = DMath.Cos(incl), si = DMath.Sin(incl), cl = DMath.Cos(lan), sl = DMath.Sin(lan);
        return new(xp * cl - yp * ci * sl, yp * si, -(xp * sl + yp * ci * cl));
    }
    public D3 BodyPos(int id, double t)
    {
        var b = Bodies[id]; if (b.Parent < 0) return D3.Zero;
        return BodyPos(b.Parent, t) + Orbit(Bodies[b.Parent].Mu, b.Sma, b.Ecc, b.Incl, b.Lan, b.Argp, b.M0, t);
    }
    public D3 BodyVel(int id, double t) => id == 0 ? D3.Zero : (BodyPos(id, t + 0.5) - BodyPos(id, t - 0.5));
    public D3 SitePos(SiteDef s, double t) => BodyPos(s.Body, t) + SiteRel(s, t);
    D3 SiteRel(SiteDef s, double t) => Orbit(Bodies[s.Body].Mu, s.Sma, 0, s.Incl, s.Lan, 0, s.M0, t);
    public D3 SiteVel(SiteDef s, double t) => BodyVel(s.Body, t) + (SiteRel(s, t + 0.05) - SiteRel(s, t - 0.05)) / 0.1;

    /// <summary>The pull of a black hole at body 0 toward it along d (from the point to the hole): GM/(r − rs)², Paczyński and Wiita's stand-in for Einstein's, so close in there is a last stable orbit (3 rs) and inside it a ship falls in. Far out it is Newton's.</summary>
    D3 HolePull(D3 d) { double l = d.Length, q = Math.Max(l - Bodies[0].R, Bodies[0].R * 0.02); return d * (Bodies[0].Mu / (q * q * Math.Max(l, 1))); }
    /// <summary>Gravity from every body, given their positions at this instant.</summary>
    public D3 Gravity(D3 p, D3[] pos)
    {
        var a = D3.Zero;
        for (int i = 0; i < Bodies.Count; i++) { var d = pos[i] - p; if (i == 0 && Hole) { a += HolePull(d); continue; } var r2 = Math.Max(d.LengthSq, Bodies[i].R * Bodies[i].R * 0.25); a += d * (Bodies[i].Mu / (r2 * Math.Sqrt(r2))); }
        return a;
    }
    public D3[] Positions(double t) { var p = new D3[Bodies.Count]; for (int i = 0; i < p.Length; i++) { var b = Bodies[i]; p[i] = b.Parent < 0 ? D3.Zero : p[b.Parent] + Orbit(Bodies[b.Parent].Mu, b.Sma, b.Ecc, b.Incl, b.Lan, b.Argp, b.M0, t); } return p; }
}
