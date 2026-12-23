namespace ColdBlack.Sim;

/// <summary>A ship's gun as the yard sells it. Size: S for a small hardpoint, M for a medium one (which also takes a small gun on an adapter). Kind: kinetic (rounds with travel time, from the hold), energy (hitscan, drawn from the ship's circuits), rocket (unguided, from the hold) or pd (point defence: shoots down rockets near the ship).
/// Rate in shots a second, Speed of the round in m/s against the ship that fired it (0: hitscan), Range in m, Damage a hit does, Kw drawn while it fires, Ammo the hold item one shot uses, Spread its scatter in radians.</summary>
public record WeaponDef(string Id, string Name, string Size, string Kind, bool Turret, double Rate, double Speed, double Range, double Damage, double Kw, string Ammo, double Spread, int Price, string Info);
/// <summary>A shield generator: what it holds, what it gains back a second once it has had Delay seconds without a hit, what it draws while up (Idle) and while it recharges (Kw).</summary>
public record ShieldDef(string Id, string Name, double Max, double Regen, double Idle, double Kw, double Delay, int Price, string Info);
/// <summary>A hardpoint on a hull: its size, where it sits and which way a fixed gun on it points, in the ship's axes. A turret on it covers the half of the sky its Up faces.</summary>
public record Mount(string Name, string Size, D3 Pos, D3 Dir, D3 Up);

/// <summary>Ship weapons and shields: what there is, where each hull carries them, and how much hull each can lose. Every number is a first guess for the balance pass.</summary>
public static class Weaponry
{
    public static readonly WeaponDef[] Weapons =
    {
        new("autocannon", "Autocannon", "S", "kinetic", false, 6, 1200, 2400, 6, 0, "shells", 0.0025, 4800, "A fixed 20 mm cannon, six rounds a second. Feeds from cannon shells in the hold."),
        new("pulselaser", "Pulse laser", "S", "energy", false, 3, 0, 1800, 7, 2.6, "", 0.0012, 7200, "A fixed laser, three pulses a second, no ammunition. Draws 2.6 kW from the circuit its weapons plug is on while it fires."),
        new("rocketpod", "Rocket pod", "S", "rocket", false, 1.5, 160, 3500, 45, 0, "rockets", 0.008, 5600, "Fires unguided rockets from the hold straight ahead. Slow to arrive, and each one hits hard."),
        new("turret", "Turret cannon", "M", "kinetic", true, 5, 1100, 2200, 5, 0, "shells", 0.003, 14000, "A twin cannon on a turret that tracks the locked target. Worked from the sensor and gunnery station, or by the ship's computer, less well."),
        new("pointdef", "Point defence", "M", "pd", true, 4, 0, 800, 0, 1.5, "", 0, 9000, "Tracks rockets coming at the ship and shoots them down, about one in two. Draws 1.5 kW while it fires."),
    };
    public static readonly ShieldDef[] Shields =
    {
        new("shield", "Light shield", 120, 10, 1, 6, 4, 9000, "Holds 120 points of damage and takes back 10 a second after four quiet seconds. 1 kW up, 6 kW while it recharges."),
        new("shield2", "Heavy shield", 260, 14, 1.8, 10, 5, 24000, "Holds 260 points and takes back 14 a second after five quiet seconds. 1.8 kW up, 10 kW while it recharges: more than a Kestrel's circuits like."),
    };
    public static WeaponDef? Weapon(string id) { foreach (var w in Weapons) if (w.Id == id) return w; return null; }
    public static ShieldDef? Shield(string id) { foreach (var s in Shields) if (s.Id == id) return s; return null; }

    static readonly D3 F = D3.Forward, U = D3.Up;
    /// <summary>The hardpoints of each hull. The Kestrel has a gun on the nose of each engine pod and a turret ring on her back; the Merlin two guns under her chin; the Pelican two guns by the nose and turret rings above and below.</summary>
    static readonly Dictionary<string, Mount[]> Points = new()
    {
        ["kestrel"] = new Mount[] { new("Port pod gun", "S", new(-4.5, 0.4, 4.2), F, U), new("Starboard pod gun", "S", new(4.5, 0.4, 4.2), F, U), new("Dorsal turret", "M", new(0, 3.05, 1.6), F, U) },
        ["merlin"] = new Mount[] { new("Port chin gun", "S", new(-1.55, -0.2, -5.1), F, U), new("Starboard chin gun", "S", new(1.55, -0.2, -5.1), F, U) },
        ["pelican"] = new Mount[] { new("Port nose gun", "S", new(-2.3, 0.1, -9.0), F, U), new("Starboard nose gun", "S", new(2.3, 0.1, -9.0), F, U), new("Dorsal turret", "M", new(0, 3.05, 1.0), F, U), new("Ventral turret", "M", new(0, -0.62, 5.0), F, new(0, -1, 0)) },
    };
    public static Mount[] MountsOf(string hull) => Points.TryGetValue(hull is "" ? "kestrel" : hull, out var m) ? m : Points["kestrel"];
    /// <summary>Whether a weapon fits a hardpoint: a small gun anywhere, a medium one only on a medium mount.</summary>
    public static bool Fits(WeaponDef w, Mount m) => w.Size == "S" || m.Size == "M";
    /// <summary>Damage the hull takes from nothing to gone, by hull: what its plating and frame stand.</summary>
    public static double ArmourOf(string hull) => hull switch { "merlin" => 360, "pelican" => 900, _ => 500 };
    /// <summary>How the shield and the plating take each kind: a shield turns energy worse than rounds; plating stops rounds worse than heat.</summary>
    public static double ShieldTakes(string kind) => kind switch { "energy" => 1.25, "kinetic" => 0.8, _ => 1 };
    public static double HullTakes(string kind) => kind switch { "energy" => 0.8, "kinetic" => 1.1, _ => 1 };
    /// <summary>The chance one hit that reaches the plating goes on into what is behind it, by kind, and how deep it can reach, m.</summary>
    public static double Pierce(string kind) => kind switch { "rocket" => 1, "kinetic" => 0.22, "energy" => 0.12, _ => 0 };
    public static double Reach(string kind) => kind switch { "rocket" => 5, "kinetic" => 3.5, _ => 2.2 };
    /// <summary>Rockets: thrust for so long at so much, how long they fly, how near a hull sets them off and how far the blast reaches.</summary>
    public const double RocketBurn = 2, RocketAcc = 260, RocketLife = 7, RocketFuse = 5, RocketBlast = 8;
    /// <summary>Fixed guns are bore-sighted to cross at this range ahead, m.</summary>
    public const double Converge = 600;
    /// <summary>A turret's scatter worked from the gunnery station, and by the ship's computer alone.</summary>
    public const double GunnerSpread = 0.003, ComputerSpread = 0.014;
    /// <summary>Point defence: its chance to stop a rocket with each burst.</summary>
    public const double PdKill = 0.5;
    /// <summary>A shield with no power behind it is gone in this many seconds.</summary>
    public const double ShieldFade = 4;
}
