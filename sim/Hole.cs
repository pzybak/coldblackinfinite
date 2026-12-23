namespace ColdBlack.Sim;

/// <summary>The Anchor: the supermassive black hole at the galaxy's middle, in the spirit of Sagittarius A*. About four million suns inside a horizon 0.079 AU in radius, a hot disc of gas round it, and a handful of stars on tight, fast orbits close in.
/// It is a real destination: a fixed star of the chart at <see cref="Galaxy.Centre"/>, reached by the jump drive like any other. Nothing lives there: no stations, no fuel. Getting there is the achievement, and the first to sell its survey to the cartographers' guild charts it.
/// Everything here is in metres and seconds except where it says "rs": radii of the event horizon (<see cref="Hole.Rs"/>).</summary>
public static partial class Hole
{
    /// <summary>The black hole's id on the chart (the first part of every address there, "anchor/b0"), its name, and its catalogue number in its cube (home has 4095, the first neighbour 4094).</summary>
    public const string Id = "anchor", Name = "Anchor"; public const int CatalogNo = 4093;
    /// <summary>Its mass in suns: Sagittarius A* has about 4.1 million.</summary>
    public const double Suns = 4.0e6;
    /// <summary>Its pull, G times its mass (m³/s²), and the radius of its event horizon, 2GM/c² (about 1.18 × 10¹⁰ m, 17 suns' radii, 0.079 AU).</summary>
    public const double Mu = StarSystem.G * 1.989e30 * Suns, Rs = 2 * Mu / (World.C * World.C);
    /// <summary>How far out a jump brings a ship, in rs (200: 2.4 × 10¹² m, 15.8 AU). There the pull is about 95 m/s², a circular orbit is 4% of the speed of light, the disc's heat warms the hull to about 390 K and the shadow is a degree and a half across.</summary>
    public const double Arrive = 200;
    /// <summary>The disc of gas: its inner edge, the last stable circular orbit (3 rs), and its outer edge as drawn (rs). Its light in suns, about what Sagittarius A* puts out (100 to 300), and the colour it is drawn in (K).</summary>
    public const double DiscIn = 3, DiscOut = 28, Lum = 160, TempK = 5200;
    /// <summary>How far in supercruise may go, above the horizon, in rs: it drops a ship out at the last stable orbit (3 rs), where the disc's heat burns through any hull in a second or two.</summary>
    public const double Floor = 2;
    /// <summary>Inside this (rs) the disc's hard light reaches through the hull and hurts the crew, more the closer (<see cref="RadDose"/> a second at half the distance, times three).</summary>
    public const double RadR = 8, RadDose = 1.5;
    /// <summary>No made star lies within this many light years of the black hole (in the core they are a few hundred to a jump).</summary>
    public const double Clear = 2;
    /// <summary>The disc's axis leans this far from galactic north (radians), toward a side set by the seed.</summary>
    public const double Lean = 14 * Math.PI / 180;
    /// <summary>What the guild pays for it on top of a system's chart pay, before the bonus for distance from home (so about 400,000 cr for the first survey).</summary>
    public const int Pay = 2500;

    /// <summary>The temperature (K) a hull comes to at r rs from the hole in the light of its disc: the disc's flux (its light over 4πr²) against what glows away again, with space at 250 K, as the drag of the air works out a hull in it (sim/Flying.cs). 1500 K, where plating starts to burn (<see cref="World.SkinMax"/>), falls at about 12 rs; the arrival point is about 390 K.</summary>
    public static double Skin(double r) { double m = Math.Max(r, 1) * Rs, flux = Lum * 3.828e26 / (4 * Math.PI * m * m); return DMath.Pow(flux / (0.85 * 5.67e-8) + 250.0 * 250 * 250 * 250, 0.25); }
    /// <summary>The speed of a circular orbit at m metres from the hole, under its pull (<see cref="StarSystem.Gravity"/>): √(GMr)/(r − rs). Inside 3 rs no circular orbit is stable.</summary>
    public static double Orbit(double m) => Math.Sqrt(Mu * m) / Math.Max(m - Rs, Rs * 0.02);
    /// <summary>Radiation dose (units of harm a second) at r rs: nothing outside <see cref="RadR"/>.</summary>
    public static double Dose(double r) => r >= RadR ? 0 : RadDose * (RadR * RadR / (r * r) - 1) / 3;
    /// <summary>The kind the chart and the client see: a "SMBH" of four million suns, its radius the horizon's, its light and colour the disc's.</summary>
    public static readonly StarKind Kind = new("SMBH", Suns, Rs / 6.957e8, TempK, Lum);

    /// <summary>The system at the middle of the galaxy: the black hole and the S-stars round it, and nothing else. Its disc's axis comes from the seed. Never settled, so no stations, camps, cities, wrecks or rocks.</summary>
    public static StarSystem System(ulong seed, Star star, bool chart = false)
    {
        var r = new Rng(Rng.Hash(seed, "hole")); var s = new StarSystem { Id = star.Id, Seed = seed, Name = star.Name, Sun = star.Kind, Owners = Array.Empty<string>(), Character = Settled.Empty, WrecksAtStart = 0, FieldsAtStart = 0, Hole = true, Light = chart };
        s.Bodies.Add(new Body { Id = 0, Name = star.Name, Kind = BodyKind.Star, R = Rs, Mu = Mu, TempK = TempK, Spin = 3600, Seed = (int)r.Int(0, 99999) });
        double az = r.Range(0, Math.Tau); s.Spin = new D3(DMath.Sin(Lean) * DMath.Cos(az), DMath.Cos(Lean), DMath.Sin(Lean) * DMath.Sin(az)).Norm();
        // the S-stars: hot young stars on tight, steep orbits, every way up, none close enough to be torn apart (a sun-like star would be at about 10 rs) or to cross the arrival
        int[] nos = { 2, 14, 29, 38, 55, 62 };
        foreach (var no in nos)
        {
            double m = r.Chance(70) ? r.Range(3, 15) : r.Range(0.9, 2.5), a = r.Range(700, 4000), e = r.Range(0.25, 0.85); if (a * (1 - e) < 350) e = 1 - 350 / a; var k = StarKind.Main(m);
            s.Bodies.Add(new Body { Id = s.Bodies.Count, Parent = 0, Name = $"{star.Name} S{no}", Kind = BodyKind.Star, R = 6.957e8 * k.Radius, Mu = StarSystem.G * 1.989e30 * m, TempK = k.TempK, Sma = a * Rs, Ecc = e, Incl = DMath.Acos(r.Range(-1, 1)), Lan = r.Range(0, Math.Tau), Argp = r.Range(0, Math.Tau), M0 = r.Range(0, Math.Tau), Spin = r.Int(20, 200) * 3600, Seed = (int)r.Int(0, 99999) });
        }
        return s;
    }
}

public partial class StarSystem
{
    /// <summary>The system at the galaxy's middle: body 0 is a black hole (<see cref="ColdBlack.Sim.Hole"/>), not a star. Its pull follows it close in (<see cref="Gravity"/>), its disc heats hulls and its horizon swallows them (<see cref="World.HoleStep"/>).</summary>
    public bool Hole;
    /// <summary>The axis of the black hole's disc, in the system's axes; the gas goes round it anticlockwise seen from its tip.</summary>
    public D3 Spin = D3.Up;
}

public sealed partial class Galaxy
{
    /// <summary>The black hole at the galaxy's middle (<see cref="ColdBlack.Sim.Hole"/>): a fixed star like home and the first neighbour.</summary>
    public Star Hole = null!;
    Star MakeHole(ulong world) { var (x, y, z) = CellOf(Centre); return new(ColdBlack.Sim.Hole.Id, ColdBlack.Sim.Hole.Name, Centre, SystemSeed(world, ColdBlack.Sim.Hole.Id)) { Kind = ColdBlack.Sim.Hole.Kind, Claim = Claim.Wild, Catalog = CatalogName(x, y, z, ColdBlack.Sim.Hole.CatalogNo) }; }
}

public partial class World
{
    /// <summary>A tick of the black hole on a ship in its system, under way or in supercruise: the disc's light heats the hull (burning it past <see cref="SkinMax"/>, with warnings first), its hard light inside <see cref="Hole.RadR"/> hurts the crew, and past the point of no return (<see cref="Hole.Past"/>) or the horizon she is lost with everybody aboard (<see cref="Fell"/>).</summary>
    internal void HoleStep(Ship s, double dt)
    {
        var bh = Sys.Bodies[0]; double r = (s.Pos - BodyNow[0]).Length / bh.R; bool tell = (_scan + IdNum(s.Id)) % 300 == 0;
        if (r < 1 || Hole.Past(s.Pos - BodyNow[0], s.Vel - Sys.BodyVel(0, Now))) { if (!Mirror && !s.Safe) { Fell(s); return; } if (r < 1) return; }   /* past the point of no return, lost (sim/Fall.cs); a ship kept safe is put back out by the collision with it (Collide) */
        if (s.Super == Sc.On) { if (tell && r < 15 && !Mirror && !s.Safe) Say(s, $"Supercruise toward the {bh.Name}: its floor, {Hole.NoReturn:0} horizon radii out, is the point of no return"); return; }   /* the drive's bubble keeps the disc's light off the hull; dropping out puts her in it */
        s.Skin += (Hole.Skin(r) - s.Skin) * Math.Min(1, dt / 5); if (Mirror || s.Safe) return;
        if (tell && s.Skin > SkinMax * 0.85) Say(s, s.Skin > SkinMax ? $"Hull burning through in the light of the {bh.Name}'s disc. Turn away!" : $"Hull overheating: the {bh.Name}'s disc is too close. Get clear");
        if (s.Skin > SkinMax) { s.Hull = Math.Max(0, s.Hull - (s.Skin - SkinMax) / 100 * SkinBurn * dt); if (s.Hull <= 0) { Destroy(s, $"burned up in the accretion disc of the {bh.Name}", true); return; } }
        double dose = Hole.Dose(r); if (dose <= 0) return; if (tell) Say(s, "Radiation alarm: hard light from the disc is coming through the hull");
        foreach (var p in Aboard(s)) Hurt(p, "torso", dose * dt, $"radiation from the {bh.Name}'s disc");
    }
    /// <summary>What a ship's sensors say on arriving at the black hole: what it is, and where its heat starts to burn.</summary>
    void HoleHello(Ship s)
    {
        double burn = Hole.Rs * 12 / StarSystem.AU; Say(s, $"Sensors: the {Hole.Name}, a black hole of {Hole.Suns / 1e6:0.0} million suns, {(s.Pos - BodyNow[0]).Length / StarSystem.AU:0.0} AU off. Event horizon {2 * Hole.Rs / StarSystem.AU:0.00} AU across. The disc's heat burns a hull inside about {burn:0.0} AU");
    }
}
