namespace ColdBlack.Sim;

/// <summary>A hull that can be bought: how it flies, what it carries, what it costs, and the deck plan inside it. Thrusts are accelerations in m/s², per axis of the ship.</summary>
public sealed class HullDef
{
    public string Id = "", Name = "", Kind = "", Maker = "Tessaract Shipworks", Mark = "", Blurb = ""; public int Price;
    /// <summary>Tonnes, empty. Shown at the shipyard.</summary>
    public double Mass;
    /// <summary>The speed flight assist holds, and the thrust forward, in reverse, sideways, up (belly thrusters) and down.</summary>
    public double Cap, Fwd, Back, Side, Up, Down;
    /// <summary>Cargo space, air tank, water tank, fuel tank, battery (kJ) and reactor (kW).</summary>
    public double Hold, Air, Water, Fuel, Battery, Reactor;
    /// <summary>Fuel burned for the same work, against the Kestrel's: a heavier hull pushes more mass about.</summary>
    public double Burn = 1;
    /// <summary>Spheres round the hull for collisions, in the ship's axes, and boxes other ships bump into.</summary>
    public (D3 p, double r)[] Spheres = Array.Empty<(D3, double)>(); public Box[] Outline = Array.Empty<Box>();
    Func<StructureDef> _make = null!; StructureDef? _def;
    public StructureDef Def => _def ??= _make();
    /// <summary>The heaviest surface gravity it can hold itself up against with a margin to spare.</summary>
    public double Lifts => Up / 1.5;

    /// <summary>The starter ship. Its numbers are the ones the rest of the game was tuned with.</summary>
    public static readonly HullDef Kestrel = new()
    {
        Id = "kestrel", Name = "Kestrel", Kind = "light freighter", Mark = "TSW-4", Price = 0 /* out of production: sold second-hand, on credit */, Mass = 38, Cap = World.Cap, Fwd = World.AccFwd, Back = World.AccBack, Side = World.AccSide, Up = World.AccSide, Down = World.AccSide,
        Hold = 160, Air = 500, Water = 100, Fuel = 100, Battery = 3000, Reactor = 36, _make = () => StructureDef.Kestrel,
        Spheres = new (D3, double)[] { (new(0, 1.1, -8), 1.9), (new(0, 1.2, -4), 2.9), (new(0, 1.2, 0), 2.9), (new(0, 1.2, 4), 2.9), (new(0, 1.2, 8), 2.9), (new(0, 1.2, 11), 2.4), (new(-4.5, 1.1, 8.5), 1.5), (new(4.5, 1.1, 8.5), 1.5) },
        Outline = StructureDef.Outline[0],
        Blurb = "One deck, eight rooms, two module slots. Twenty years in service and still the most common hull in the system.",
    };
    public static readonly List<HullDef> All = new() { Kestrel };
    public static HullDef Of(string id) => id switch { "kestrel" or "" => Kestrel, _ => All.FirstOrDefault(h => h.Id == id) ?? Kestrel };
}

public partial class StructureDef
{
    /// <summary>Ships only: which room and which doors do which job. The defaults are the Kestrel's, whose numbering the ship computer's manual and the tutorial use.</summary>
    public int Bridge = 0, Airlock = 4, HoldRoom = 7, Engine = 6, LockIn = 3, LockOut = 4;
    /// <summary>Ships only: where the pilot sits (feet), where standing up from the seat puts you, and where a medical bay in each module slot lays somebody down.</summary>
    public D3 Seat = new(0, 0, -7.35), Stand = new(0.75, 0.05, -7.2); public D3[] Beds = { new(1.35, 0.05, 2.2), new(0.8, 0.05, 8.3) };
    /// <summary>Ships only: where damage to the reactor shows, in reach of its access panel.</summary>
    public D3 ReactorFault = new(0.93, 1.2, 4.6);
    /// <summary>Ships only: how far out the hull is at the outer airlock door, where a docking tube seals.</summary>
    public double PortX = 2.9;
    /// <summary>The inside of a docking tube that reaches this ship, in a bay's axes.</summary>
    public Box TubeTo => Box.Of(PortX, 16, -0.3, 3.5, -1.5, 1.5);
    public IEnumerable<Box> TubeWallsTo => TubeWalls.Select(b => Box.Of(PortX, b.Max.X, b.Min.Y, b.Max.Y, b.Min.Z, b.Max.Z));
    /// <summary>Every electrical load, with the room it is in. The Kestrel's list is ShipDevices.</summary>
    public DeviceDef[] Devices = ShipDevices;
    /// <summary>The same loads as the Kestrel, each in whatever room its fixture stands in here; those with no fixture in hub.</summary>
    DeviceDef[] Wire(int hub) => ShipDevices.Select(x => x with { Room = x.Fixture != "" ? Fix(x.Fixture).Room : hub }).ToArray();
}
