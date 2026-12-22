namespace ColdBlack.Sim;

/// <summary>A hull that can be bought: how it flies, what it carries, what it costs, and the deck plan inside it. Thrusts are accelerations in m/s², per axis of the ship.</summary>
public sealed class HullDef
{
    public string Id = "", Name = "", Kind = "", Maker = "Tessaract Shipworks", Mark = "", Blurb = ""; public int Price;
    /// <summary>Tonnes, empty. Shown at the shipyard.</summary>
    public double Mass;
    /// <summary>How far her jump drive reaches against an ordinary one at the same mass (<see cref="JumpDrive.Range"/>): a hauler carries a bigger drive, so a full hold still gets her out of home's neighbourhood.</summary>
    public double Drive = 1;
    /// <summary>The speed flight assist holds, and the thrust forward, in reverse, sideways, up (belly thrusters) and down.</summary>
    public double Cap, Fwd, Back, Side, Up, Down;
    /// <summary>Cargo space, air tank, water tank, fuel tank, battery (kJ) and reactor (kW).</summary>
    public double Hold, Air, Water, Fuel, Battery, Reactor;
    /// <summary>Fuel burned for the same work, against the Kestrel's: a heavier hull pushes more mass about.</summary>
    public double Burn = 1;
    /// <summary>Spheres round the hull for collisions, in the ship's axes, and boxes other ships bump into.</summary>
    public (D3 p, double r)[] Spheres = Array.Empty<(D3, double)>(); public Box[] Outline = Array.Empty<Box>();
    /// <summary>Where the landing gear's feet touch the ground when it is down, in the ship's axes: a nose leg and two mains, or four legs. Taken from the gear models.</summary>
    public D3[] Feet = Array.Empty<D3>();
    /// <summary>What the air pulls on, m², when she moves sideways, up or down, and along her length: each side of the outline times how blunt it is.</summary>
    public D3 DragArea { get { if (_drag.X > 0) return _drag; double x = Outline.Max(b => b.Max.X) - Outline.Min(b => b.Min.X), y = Outline.Max(b => b.Max.Y) - Outline.Min(b => b.Min.Y), z = Outline.Max(b => b.Max.Z) - Outline.Min(b => b.Min.Z); return _drag = new(y * z * 0.9, x * z, x * y * 0.3); } }
    D3 _drag; Func<StructureDef> _make = null!; StructureDef? _def;
    public StructureDef Def => _def ??= _make();
    /// <summary>The heaviest surface gravity it can hold itself up against with a margin to spare.</summary>
    public double Lifts => Up / 1.5;

    /// <summary>The starter ship. Its numbers are the ones the rest of the game was tuned with.</summary>
    public static readonly HullDef Kestrel = new()
    {
        Id = "kestrel", Name = "Kestrel", Kind = "light freighter", Mark = "TSW-4", Price = 0 /* out of production: sold second-hand, on credit */, Mass = 38, Cap = World.Cap, Fwd = World.AccFwd, Back = World.AccBack, Side = World.AccSide, Up = World.AccSide, Down = World.AccSide,
        Hold = 160, Air = 500, Water = 100, Fuel = 100, Battery = 3000, Reactor = 36, _make = () => StructureDef.Kestrel,
        Spheres = new (D3, double)[] { (new(0, 1.1, -8), 1.9), (new(0, 1.2, -4), 2.9), (new(0, 1.2, 0), 2.9), (new(0, 1.2, 4), 2.9), (new(0, 1.2, 8), 2.9), (new(0, 1.2, 11), 2.4), (new(-4.5, 1.1, 8.5), 1.5), (new(4.5, 1.1, 8.5), 1.5) },
        Outline = StructureDef.Outline[0], Feet = new D3[] { new(0, -1.3, -7.45), new(-2.2, -1.3, 9.45), new(2.2, -1.3, 9.45) },
        Blurb = "One deck, eight rooms, two module slots. Twenty years in service and still the most common hull in the system.",
    };
    /// <summary>The light prospector: small, quick, a modest hold, lift enough for moons and middling worlds. The cheap step up from the Kestrel.</summary>
    public static readonly HullDef Merlin = new()
    {
        Id = "merlin", Name = "Merlin", Kind = "light prospector", Mark = "TSW-2", Price = 26000, Mass = 24, Cap = 250, Fwd = 28, Back = 16, Side = 12, Up = 15, Down = 12,
        Hold = 90, Air = 380, Water = 80, Fuel = 90, Battery = 2400, Reactor = 30, Burn = 0.8, _make = () => StructureDef.Merlin,
        Spheres = new (D3, double)[] { (new(0, 1.1, -5.8), 1.9), (new(0, 1.2, -2.2), 2.6), (new(0, 1.2, 1), 2.9), (new(0, 1.2, 4.6), 2.9), (new(0, 1.2, 8.2), 2.4), (new(0, 1.2, 10.2), 2.1) },
        Outline = new[] { Box.Of(-3.45, 3.45, -0.55, 2.95, -7.75, 11.05) }, Feet = new D3[] { new(0, -1.3, -5.45), new(-1.9, -1.3, 8.5), new(1.9, -1.3, 8.5) },
        Blurb = "A prospector's cabin with an engine behind it. Quick on her feet, light on the fuel, and she will sit down on a moon or a small world without complaint. Holds about half a Kestrel's cargo; both module bays are in the hold.",
    };
    /// <summary>The heavy lander: slow and broad, with belly thrusters that will hold her up on a heavy world, and twice the Kestrel's hold.</summary>
    public static readonly HullDef Pelican = new()
    {
        Id = "pelican", Name = "Pelican", Kind = "heavy lander", Mark = "TSW-7", Price = 140000, Mass = 110, Cap = 180, Fwd = 14, Back = 10, Side = 6, Up = 28, Down = 8,
        Hold = 400, Air = 900, Water = 200, Fuel = 220, Drive = 1.15, Battery = 6000, Reactor = 60, Burn = 2, _make = () => StructureDef.Pelican,
        Spheres = new (D3, double)[] { (new(0, 1.1, -10.5), 1.9), (new(0, 1.2, -6), 2.9), (new(0, 1.2, -1.5), 3.6), (new(0, 1.2, 3), 3.6), (new(0, 1.2, 7.5), 3.9), (new(0, 1.2, 11.5), 3.9), (new(0, 1.2, 14), 2.6) },
        Outline = new[] { Box.Of(-4.15, 4.15, -0.55, 2.95, -12.45, 15) }, Feet = new D3[] { new(-2.55, -1.3, -6.55), new(2.55, -1.3, -6.55), new(3.25, -1.3, 11.7), new(-3.25, -1.3, 11.7) },
        Blurb = "Two bunks, a mess, a workshop, and a hold twice the size of a Kestrel's. Her belly thrusters will hold her up where a Kestrel falls out of the sky. She is slow, she is thirsty, and she will carry anything.",
    };
    public static readonly List<HullDef> All = new() { Kestrel, Merlin, Pelican };
    public static HullDef Of(string id) { if (id is "kestrel" or "") return Kestrel; foreach (var h in All) if (h.Id == id) return h; return Kestrel; }   /* no closure: every ship asks every tick */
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
