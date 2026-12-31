namespace ColdBlack.Sim;

/// <summary>What sets one kind of ground vehicle apart: its wheels, its motors, its seats, what it carries. A rover is the open four-wheeled runabout with a tray; a bike is a light, fast two-wheeler for one, kept upright by its gyro, with nowhere to put a load;
/// a hauler is a slow six-wheeled truck with a closed cab and a long flatbed, whose tail lift loads freight crates straight from the hold of its owner's ship beside it.
/// Both are a <see cref="Rover"/> in the world, told apart by <see cref="Rover.Kind"/>; a bike's id starts "bk", a hauler's "hl" and a rover's "rv", so a rider's eye can be found from the id they ride alone.</summary>
public record VehicleDef(string Kind, string Name, string IdTag, double HalfBase, double HalfTrack, double Top, double Back, double Push, double Brake, double Step, double Slope, double Range, D3 Eye, int Seats, bool Tray, Box Body, double Seat)
{
    /// <param name="HalfBase">Half the distance between front and back axles, m.</param> <param name="HalfTrack">Half the track, m; for a bike, where its tyres' contact is felt either side.</param>
    /// <param name="Top">Top speed forward, m/s.</param> <param name="Back">In reverse.</param> <param name="Push">The most the motors can do, m/s².</param> <param name="Brake">The brakes.</param>
    /// <param name="Step">The highest step a wheel climbs, m.</param> <param name="Slope">The steepest slope it climbs at speed, degrees; steeper, as far as its tyres hold, only at a crawl (World.Crawl).</param> <param name="Range">Metres a full battery drives.</param>
    /// <param name="Eye">The driver's eye over its middle at the ground, in its axes.</param> <param name="Body">The box round its body, in its axes, for rays and for people walking round it.</param> <param name="Seat">The top of the driver's seat over the ground, m.</param>
    /// <summary>From the driver's place to the passenger's, in its axes: a passenger's own position is the vehicle's moved by this.</summary>
    public D3 Gap { get; init; } = new(0.54, 0, 0);
    /// <summary>The cargo tray or bed: how long it is, where it starts behind the middle and its floor, m. Things go on it one behind the other.</summary>
    public double TrayLength { get; init; } = 0.9; public double TrayFront { get; init; } = 0.72; public double TrayFloor { get; init; } = 0.7;
    /// <summary>Whether the rear wheels steer too, against the front ones, so that it turns in half the circle.</summary>
    public bool FourSteer { get; init; }
    /// <summary>Whether its tail lift loads freight crates from the hold of a ship beside it.</summary>
    public bool Lift { get; init; }
    public static readonly VehicleDef Rover = new("rover", "Ground rover", "rv", 1.2, 0.85, 12, 4, 2.6, 5, 0.45, 32, 60000, new(-0.27, 1.72, 0.2), 2, true, Box.Of(-0.85, 0.85, 0.2, 1.4, -1.5, 1.5), 1.05) { FourSteer = true };
    public static readonly VehicleDef Bike = new("bike", "Ground bike", "bk", 0.72, 0.12, 24, 2, 4.2, 6, 0.3, 26, 90000, new(0, 1.52, 0.18), 1, false, Box.Of(-0.32, 0.32, 0.15, 1.15, -1.1, 1.1), 0.86);
    public static readonly VehicleDef Hauler = new("hauler", "Ground hauler", "hl", 2.0, 1.1, 10, 3, 1.8, 4, 0.5, 24, 120000, new(-0.55, 2.62, -1.75), 2, true, Box.Of(-1.3, 1.3, 0.3, 3.2, -3.1, 3.1), 1.95)
        { Gap = new(1.1, 0, 0), TrayLength = 3.0, TrayFront = -0.15, TrayFloor = 1.2, Lift = true, FourSteer = true };
    /// <summary>What it is called in a sentence: "rover", "bike", "hauler"; capitalised to start one.</summary>
    public string Noun(bool cap = false) => Name.Split(' ')[^1] is var n && cap ? char.ToUpper(n[0]) + n[1..] : n;
    public static readonly VehicleDef[] All = { Rover, Bike, Hauler };
    public static VehicleDef Of(string kind) => kind switch { "bike" => Bike, "hauler" => Hauler, _ => Rover };
    /// <summary>The kind from a vehicle's id.</summary>
    public static VehicleDef OfId(string id) => id.StartsWith("bk") ? Bike : id.StartsWith("hl") ? Hauler : Rover;
    /// <summary>Whether an item is a vehicle that rides in a hold.</summary>
    public static bool IsVehicle(string item) => item is "rover" or "bike" or "hauler";
}
