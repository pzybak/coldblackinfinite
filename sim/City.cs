namespace ColdBlack.Sim;

/// <summary>A city on a world with air: hundreds of thousands to millions of people, a spaceport at its edge, kilometres of streets and buildings. Everything about it comes from the system's seed; nothing is stored or sent.
/// The city is laid out on a flat plane touching the body at its middle (a gnomonic projection, true to within centimetres over a city), in its own axes: X across, Z from the middle out towards the port.
/// Its buildings are worked out a block at a time (<see cref="Terrain.Block"/>) by the server, every client and the pictures alike.</summary>
public sealed partial class City
{
    /// <summary>The port's site id, the city's name, and the body it stands on.</summary>
    public string Id = "", Name = ""; public int Body; public ulong Seed;
    /// <summary>The system it is in, whose id its ground frames carry.</summary>
    public string SysId = StarSystem.Home;
    /// <summary>Its middle (unit direction, body axes) and its two level axes there (body axes): X across, Z towards the port.</summary>
    public D3 C, X, Z;
    /// <summary>People living in it; how far the built-up area reaches from the middle (m); how tall its tallest towers stand (m).</summary>
    public double Pop, Reach, Tall;
    /// <summary>The weight at its ground, m/s²: towers stand taller where it is light.</summary>
    public double G = 9.81;
    /// <summary>Whether its people live sealed in from air they cannot breathe.</summary>
    public bool Sealed;
    /// <summary>How far out from the middle the port stands, along Z.</summary>
    public double PortZ;
    /// <summary>The ground it stands on.</summary>
    public Terrain Land = null!;
    /// <summary>A rough answer to how far the built-up area can reach, as a multiple of Reach: nothing is built beyond.</summary>
    public const double Edge = 1.4;
    /// <summary>The size of the patch of ground a district frame covers, m: people in the city are measured from the middle of the one they are in, so its streets run along their axes.</summary>
    public const double District = 1000;

    /// <summary>The direction from the body's centre of a point on the city's plane.</summary>
    public D3 Dir(double x, double z) => (C * Land.R + X * x + Z * z).Norm();
    /// <summary>Where a direction from the body's centre meets the city's plane.</summary>
    public (double x, double z) Plane(D3 n) { double d = n.Dot(C); if (d <= 1e-6) return (1e12, 1e12); var p = n * (Land.R / d); return (p.Dot(X), p.Dot(Z)); }
    /// <summary>Whether a direction is within the city's furthest reach, with some metres to spare.</summary>
    public bool Near(D3 n, double pad = 0) { double r = Reach * Edge + pad; return (n - C).LengthSq * Land.R * Land.R < r * r; }
    /// <summary>The ground frame of the district a point on the plane is in: its middle, with the city's axes.</summary>
    public string Frame(double x, double z) { double cx = Math.Round(x / District) * District, cz = Math.Round(z / District) * District; return World.InSystem(World.GroundId(Body, Dir(cx, cz), -Z), SysId); }
    /// <summary>A people-and-buildings figure for the map.</summary>
    public string People => Pop >= 1e6 ? $"{Pop / 1e6:0.0} million people" : $"{Math.Round(Pop / 1000) * 1000:#,0} people";
    /// <summary>How busy its port's trade is next to an orbital station's: it grows with the square root of the people.</summary>
    public double Trade => Math.Clamp(Math.Sqrt(Pop / 250e3), 0.6, 4);
}

public partial class StarSystem
{
    /// <summary>Cities, rebuilt from the seed: one on each world chosen, the first the capital.</summary>
    public readonly List<City> Cities = new();
    public City? CityOf(string siteId) { foreach (var c in Cities) if (c.Id == siteId) return c; return null; }
    /// <summary>How well people could live on a body, 0 to 1: warmth, air to breathe or not, and weight.</summary>
    public static double Habitable(Body b) { double t = b.SurfaceT - 273.15, ht = DMath.Exp(-Sq((t - 15) / 55)), hg = DMath.Exp(-Sq((b.SurfaceG - 9.8) / 8)); return ht * hg * (Air.Fit(b) ? 1 : 0.45); static double Sq(double x) => x * x; }
    /// <summary>Cities on the worlds with air: the capital on the home world if it can be landed on, else on the best world that can; a second, smaller one on a world people can breathe on. A roll of their own, so nothing else in a system moves.</summary>
    static void PlaceCities(StarSystem s, ulong seed)
    {
        var r = new Rng(Rng.Hash(seed, "cities")); var home = s.Bodies.Where(b => b.Parent == 0 && b.Kind != BodyKind.Star).OrderBy(b => Math.Abs(b.TempK - 280)).FirstOrDefault();
        var worlds = s.Bodies.Where(b => b.Landable && b.SurfaceP > 0 && !Air.Giant(b)).OrderByDescending(b => b == home ? 9 : Habitable(b)).ToList(); if (worlds.Count == 0) return;
        var cap = worlds[0]; var plan = new List<(Body b, double pop)> { (cap, DMath.Pow(10, 4.7 + 2.5 * Habitable(cap)) * r.Range(0.7, 1.3)) };
        if (Air.Fit(cap)) plan.Add((cap, plan[0].pop * r.Range(0.15, 0.4)));
        else if (worlds.Skip(1).FirstOrDefault(b => Habitable(b) > 0.2) is { } w2) plan.Add((w2, DMath.Pow(10, 4.7 + 2.5 * Habitable(w2)) * r.Range(0.3, 0.7)));
        string[] factions = { s.Sites.FirstOrDefault(x => Local(x.Id) == "st0")?.Faction ?? "", s.Sites.FirstOrDefault(x => Local(x.Id) == "st1")?.Faction ?? "" };
        for (int k = 0; k < plan.Count; k++)
        {
            var (b, pop) = plan[k]; Found(s, b, pop, k, factions[k % 2], null, ref r);
        }
    }
    /// <summary>Founds a city of so many people on a body, as city k of its system, if there is somewhere for it: the city, its port's site, and the ground levelled under the port.
    /// Named after its system and then a word in a power's manner (<see cref="Naming.City"/>), or in the old neutral syllables for none.</summary>
    static City? Found(StarSystem s, Body b, double pop, int k, string faction, string? culture, ref Rng r)
    {
        var land = b.Land; double reach = 700 * DMath.Pow(pop / 1e4, 0.38); if (Spot(s, b, land, reach, ref r) is not var (c, zax, portZ)) return null;
        var city = new City { Id = s.Ref($"ct{k}"), Body = b.Id, Seed = r.Next(), C = c, Z = zax, X = c.Cross(zax), Pop = pop, Reach = reach, Sealed = !Air.Fit(b), PortZ = portZ, Land = land, G = b.SurfaceG };
        city.Tall = Math.Clamp((25 + 45 * DMath.Log10(pop / 1e4)) * Math.Clamp(DMath.Pow(9.81 / b.SurfaceG, 0.6), 0.5, 2.2) * (city.Sealed ? 0.6 : 1), 18, 420); var word = culture == null ? Word(ref r) : Naming.City(culture, ref r); city.Name = $"{s.Name} {word}"; for (int i = 2; s.Sites.Any(x => x.Name == $"{city.Name} Port"); i++) city.Name = $"{s.Name} {word} {i}";   /* after its system, unique in the galaxy, with its founders' word */
        var port = city.Dir(City.PortX, portZ); var id = World.GroundId(b.Id, port, -zax); double hb = 0; int n = 0; foreach (var (u, v) in Ring) { hb += land.Height(city.Dir(City.PortX + u * PortFlat, portZ + v * PortFlat), 4); n++; } land.Flats.Add((Unpack(id), PortFlat, hb / n));
        land.Cities.Add(city); s.Cities.Add(city);
        s.Sites.Add(new SiteDef { Id = city.Id, Name = $"{city.Name} Port", Type = "City", Def = "station", Body = b.Id, Seed = city.Seed, Ground = id, Faction = faction, Companies = new[] { r.Pick(Companies), r.Pick(Companies), "Sunfall Power" } }); return city;
    }
    /// <summary>Radius of the ground levelled for a city's port, m.</summary>
    public const double PortFlat = 110;
    /// <summary>Where on a body a city of a given reach would stand: low, dry, gentle ground, on a coast where there is a sea, clear of the camps; and which way from its middle its port goes. Null if there is nowhere.</summary>
    static (D3 c, D3 z, double portZ)? Spot(StarSystem s, Body b, Terrain land, double reach, ref Rng r)
    {
        var camps = s.Sites.Where(x => x.Type == "Outpost" && x.Body == b.Id).Select(x => Unpack(x.Ground)).Concat(land.Cities.Select(x => x.C)).ToList(); (D3, D3, double)? best = null; double score = double.MaxValue;
        for (int t = 0; t < 90; t++)
        {
            double lat = DMath.Asin(r.Range(-0.75, 0.75)), lon = r.Range(-Math.PI, Math.PI); var n = new D3(DMath.Cos(lat) * DMath.Sin(lon), DMath.Sin(lat), DMath.Cos(lat) * DMath.Cos(lon));
            if (camps.Any(q => (q - n).Length * b.R < reach * City.Edge * 2 + 8000)) continue; double h0 = land.Height(n, 30); if (land.HasSea && h0 < land.Sea + 6) continue;
            var e1 = n.Perp(); var e2 = n.Cross(e1); int dry = 0, all = 0; double lo = h0, hi = h0;
            foreach (var f in new[] { 0.35, 0.7, 1.0 }) for (int a = 0; a < 12; a++) { var m = (n * b.R + (e1 * DMath.Cos(a * Math.PI / 6) + e2 * DMath.Sin(a * Math.PI / 6)) * reach * f).Norm(); double h = land.Height(m, 30); all++; if (land.HasSea && h < land.Sea + 2) continue; dry++; lo = Math.Min(lo, h); hi = Math.Max(hi, h); }
            double land_ = dry / (double)all, sc = (hi - lo) / Math.Max(reach, 1) * 400 + Math.Max(0, h0 - (land.HasSea ? land.Sea : lo) - 80) * 0.05;
            if (land.HasSea) { if (land_ < 0.5) continue; sc += land_ > 0.95 ? 30 : 0; }   /* a coast, with land round most of it */
            if (sc >= score) continue;
            for (int a = 0; a < 12; a++)   // the port: out along one of twelve ways, on the flattest dry ground there
            {
                var dir = e1 * DMath.Cos(a * Math.PI / 6) + e2 * DMath.Sin(a * Math.PI / 6); double pz = Math.Max(240, Math.Round(reach * 0.6 / CityPitch) * CityPitch); double plo = double.MaxValue, phi = double.MinValue; bool wet = false;
                foreach (var (u, v) in Ring) { var m = (n * b.R + dir * (pz + v * PortFlat * 1.6) + n.Cross(dir) * u * PortFlat * 1.6).Norm(); double h = land.Height(m, 4); if (land.HasSea && h < land.Sea + 4) wet = true; plo = Math.Min(plo, h); phi = Math.Max(phi, h); }
                if (wet || phi - plo > 25) continue; double ps = sc + (phi - plo) * 0.5; if (ps < score) { score = ps; best = (n, dir.Norm(), pz); }
            }
        }
        return best;
    }
    /// <summary>The city's street grid: a block and its street, m. See <see cref="Terrain.Block"/>.</summary>
    public const double CityPitch = 120;
}
