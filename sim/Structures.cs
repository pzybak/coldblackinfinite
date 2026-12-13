namespace ColdBlack.Sim;

public enum Fx
{
    Bunk, PilotSeat, Terminal, Plc, Reactor, Battery, O2Gen, Heater, Recycler, GravGen, Drive, Galley, Locker, Charger, Slot, Hold,
    Breaker, Plug, Socket, Valve, AirlockPanel, DoorPanel,
    Container, Log, Recorder, Ore,
    Market, Board, Finance, Shipyard, Clinic, Npc
}
/// <summary>Something in the world a player can look at and use. Face = direction its front points.</summary>
public record Fixture(string Id, Fx Kind, int Idx, Box Box, D3 Face, string Name, int Room);
public record RoomDef(string Name, Box Box);
/// <summary>Door between two rooms (-1 = outside). Hole doors have no leaf and cannot be closed.</summary>
public record DoorDef(string Name, int A, int B, Box Box, bool Hole = false);
public record Solid(Box Box, string Mat);
public record Rock(D3 Pos, double R, int Seed);

public partial class StructureDef
{
    public string Id = "";
    public List<RoomDef> Rooms = new(); public List<DoorDef> Doors = new(); public List<Fixture> Fixtures = new();
    /// <summary>Interior shell and furniture. Exterior = solid blocks seen from outside, used only for collisions out there.</summary>
    public List<Solid> Solids = new(), Exterior = new();
    public List<Solid> Glass = new(); public List<Rock> Rocks = new();
    public Box Envelope; public bool Gravity, Air;
    /// <summary>Stations: where the clinic discharges people, and which way they face.</summary>
    public D3 Clinic; public double ClinicYaw;

    public int RoomAt(D3 p) { for (int i = 0; i < Rooms.Count; i++) if (Rooms[i].Box.Grow(0.11).Has(p)) return i; for (int i = 0; i < Doors.Count; i++) if (Doors[i].Box.Has(p)) return Math.Max(Doors[i].A, Doors[i].B); return -1; }
    public Fixture Fix(string id) => Fixtures.First(f => f.Id == id);

    void Room(string n, double x0, double x1, double y0, double y1, double z0, double z1) => Rooms.Add(new(n, Box.Of(x0, x1, y0, y1, z0, z1)));
    void Prop(string id, Fx k, Box b, D3 face, string name, int room, int idx = 0, bool solid = true) { Fixtures.Add(new(id, k, idx, b, face, name, room)); if (solid) Solids.Add(new(b, "prop")); }
    /// <summary>Six wall slabs round every room, with door and window openings cut out.</summary>
    void Shell(double t, List<Box> cuts, string mat)
    {
        foreach (var r in Rooms)
        {
            var b = r.Box; var g = b.Grow(t);
            var slabs = new (Box, string)[] {
                (new Box(g.Min, new(b.Min.X, g.Max.Y, g.Max.Z)), mat), (new Box(new(b.Max.X, g.Min.Y, g.Min.Z), g.Max), mat),
                (new Box(new(b.Min.X, g.Min.Y, g.Min.Z), new(b.Max.X, b.Min.Y, g.Max.Z)), "floor"), (new Box(new(b.Min.X, b.Max.Y, g.Min.Z), new(b.Max.X, g.Max.Y, g.Max.Z)), "ceiling"),
                (new Box(new(b.Min.X, b.Min.Y, g.Min.Z), new(b.Max.X, b.Max.Y, b.Min.Z)), mat), (new Box(new(b.Min.X, b.Min.Y, b.Max.Z), new(b.Max.X, b.Max.Y, g.Max.Z)), mat) };
            foreach (var (s, m) in slabs) Cut(Solids, s, cuts, m);
        }
    }
    static void Cut(List<Solid> into, Box s, List<Box> cuts, string mat)
    {
        IEnumerable<Box> parts = new[] { s }; foreach (var c in cuts) parts = parts.SelectMany(p => p.Minus(c)).ToList();
        into.AddRange(parts.Where(p => p.Volume > 1e-6).Select(p => new Solid(p, mat)));
    }

    // =================================================================== the starter ship
    static readonly D3 PX = new(1, 0, 0), NX = new(-1, 0, 0), PZ = new(0, 0, 1), NZ = new(0, 0, -1), PY = new(0, 1, 0);
    /// <summary>Where docked ships sit relative to the station origin.</summary>
    public static readonly D3 Berth = new(0, 1.3, 0);
    /// <summary>Height of the bottom edge of the cockpit glass.</summary>
    public const double Sill = 0.62;
    public const double PadY = 15, ShaftDrop = 15;
    public static readonly string[] Circuits = { "BRIDGE", "LIFE", "HAB", "DRIVE", "AUX", "SPARE" };

    static StructureDef? _kestrel, _station, _wreck;
    public static StructureDef Kestrel => _kestrel ??= MakeKestrel();
    public static StructureDef Station => _station ??= MakeStation();
    public static StructureDef Wreck => _wreck ??= MakeWreck();

    static StructureDef MakeKestrel()
    {
        var d = new StructureDef { Id = "kestrel", Gravity = true, Envelope = Box.Of(-2.95, 2.95, -0.55, 2.95, -9.95, 12.55) };
        d.Room("Cockpit", -1.6, 1.6, 0, 2.3, -9, -6.2);
        d.Room("Cabin", -2.4, 2.4, 0, 2.4, -6, -1.2);
        d.Room("Corridor", -0.7, 0.7, 0, 2.4, -1, 3);
        d.Room("Life support", -2.4, -0.9, 0, 2.4, -1, 3);
        d.Room("Airlock", 0.9, 2.4, 0, 2.4, -1, 1.2);
        d.Room("Workshop", 0.9, 2.4, 0, 2.4, 1.4, 3);
        d.Room("Engineering", -2.4, 2.4, 0, 2.4, 3.2, 7);
        d.Room("Cargo hold", -2.4, 2.4, 0, 2.4, 7.2, 12);
        double w = 0.5, h = 2.05;
        d.Doors.Add(new("Cockpit", 0, 1, Box.Of(-w, w, 0, h, -6.2, -6)));
        d.Doors.Add(new("Cabin", 1, 2, Box.Of(-w, w, 0, h, -1.2, -1)));
        d.Doors.Add(new("Life support", 2, 3, Box.Of(-0.9, -0.7, 0, h, 0.5, 1.5)));
        d.Doors.Add(new("Inner airlock", 2, 4, Box.Of(0.7, 0.9, 0, h, -0.4, 0.6)));
        d.Doors.Add(new("Outer airlock", 4, -1, Box.Of(2.4, 2.9, 0, h, -0.5, 0.7)));
        d.Doors.Add(new("Workshop", 2, 5, Box.Of(0.7, 0.9, 0, h, 1.7, 2.7)));
        d.Doors.Add(new("Engineering", 2, 6, Box.Of(-w, w, 0, h, 3, 3.2)));
        d.Doors.Add(new("Cargo hold", 6, 7, Box.Of(-w, w, 0, h, 7, 7.2)));
        var port = Box.Of(-2.9, -2.4, 1.15, 1.75, -4.2, -3.2);
        var cuts = d.Doors.Select(x => x.Box).Append(port).ToList();
        d.Shell(0.1, cuts, "wall");
        // the cockpit is glass from the sill up: the slabs stay for collision, the client draws the canopy
        var bubble = Box.Of(-1.7, 1.7, Sill, 2.45, -9.1, -6.2); d.Solids = d.Solids.SelectMany(s => !s.Box.Hits(bubble) ? new[] { s } : s.Box.Minus(bubble).Where(b => b.Volume > 1e-6).Select(b => new Solid(b, s.Mat)).Append(new(new(new(Math.Max(s.Box.Min.X, bubble.Min.X), Math.Max(s.Box.Min.Y, bubble.Min.Y), Math.Max(s.Box.Min.Z, bubble.Min.Z)), new(Math.Min(s.Box.Max.X, bubble.Max.X), Math.Min(s.Box.Max.Y, bubble.Max.Y), Math.Min(s.Box.Max.Z, bubble.Max.Z))), "canopy"))).ToList();
        d.Glass.Add(new(Box.Of(-2.62, -2.56, 1.15, 1.75, -4.2, -3.2), "glass"));
        // outer hull plating, solid boxes
        void Hull(Box b) => Cut(d.Solids, b, cuts, "hull");
        Hull(Box.Of(-2.9, 2.9, -0.5, -0.1, -6.1, 12.5)); Hull(Box.Of(-2.9, 2.9, 2.5, 2.9, -6.1, 12.5));
        Hull(Box.Of(-2.9, -2.5, -0.1, 2.5, -6.1, 12.5)); Hull(Box.Of(2.5, 2.9, -0.1, 2.5, -6.1, 12.5));
        Hull(Box.Of(-2.5, 2.5, -0.1, 2.5, 12.1, 12.5)); Hull(Box.Of(-2.5, -1.7, -0.1, 2.5, -6.5, -6.1)); Hull(Box.Of(1.7, 2.5, -0.1, 2.5, -6.5, -6.1));
        Hull(Box.Of(-1.85, 1.85, -0.5, -0.1, -8.6, -6.1)); Hull(Box.Of(-1.85, -1.7, -0.1, Sill, -8.6, -6.1)); Hull(Box.Of(1.7, 1.85, -0.1, Sill, -8.6, -6.1)); d.Solids.Add(new(Box.Of(-1.1, 1.1, -0.5, Sill, -9.9, -9.1), "canopy"));
        foreach (var s in new[] { -1, 1 })
        {   // engine pods and the pylons that carry them
            double a = s * 2.9, b = s * 3.6, c = s * 5.4;
            Hull(Box.Of(Math.Min(a, b), Math.Max(a, b), 0.7, 1.5, 6.5, 10.5)); Hull(Box.Of(Math.Min(b, c), Math.Max(b, c), 0.1, 2.1, 4.6, 13));
        }

        // cockpit
        d.Prop("seat", Fx.PilotSeat, Box.Of(-0.35, 0.35, 0, 1.1, -7.7, -7.0), PZ, "Pilot seat", 0);
        d.Solids.Add(new(Box.Of(-1.6, 1.6, 0, 1.0, -9, -8.0), "prop")); foreach (var s in new[] { -1, 1 }) d.Solids.Add(new(Box.Of(Math.Min(s * 0.62, s * 1.6), Math.Max(s * 0.62, s * 1.6), 0, 0.6, -8.0, -7.6), "prop"));
        // cabin
        d.Prop("bunk", Fx.Bunk, Box.Of(-2.4, -1.5, 0, 0.6, -5.9, -3.9), PX, "Bunk", 1);
        d.Prop("galley", Fx.Galley, Box.Of(1.75, 2.4, 0, 1.3, -5.9, -4.5), NX, "Galley", 1);
        d.Prop("term0", Fx.Terminal, Box.Of(1.7, 2.4, 0, 1.5, -3.6, -2.4), NX, "Ship computer", 1, 0);
        d.Prop("plc1", Fx.Plc, Box.Of(-2.4, -2.25, 1.2, 1.6, -2.4, -1.9), PX, "Door interlock PLC", 1, 1);
        // life support
        d.Prop("o2gen", Fx.O2Gen, Box.Of(-2.4, -1.75, 0, 1.6, -0.9, 0.1), PX, "Oxygen generator", 3);
        d.Prop("recycler", Fx.Recycler, Box.Of(-2.4, -1.75, 0, 1.2, 2.0, 2.9), PX, "Water recycler", 3);
        d.Prop("heater", Fx.Heater, Box.Of(-1.6, -1.0, 0, 0.9, 2.55, 2.95), NZ, "Heater", 3);
        for (int i = 0; i < 8; i++) d.Prop($"valve{i}", Fx.Valve, Box.At(new(-2.33, 1.25 + (i / 4) * 0.42, 0.45 + (3 - i % 4) * 0.4), 0.14, 0.26, 0.26), PX, $"{d.Rooms[i].Name} air valve", 3, i, false);
        // airlock
        d.Prop("locker", Fx.Locker, Box.Of(1.0, 1.8, 0, 2, -0.98, -0.62), PZ, "Suit locker", 4);
        d.Prop("charger", Fx.Charger, Box.Of(1.9, 2.35, 1.0, 1.5, -0.98, -0.85), PZ, "Suit charging port", 4, 0, false);
        d.Prop("lockpanel", Fx.AirlockPanel, Box.Of(1.4, 1.75, 1.2, 1.6, 1.12, 1.2), NZ, "Airlock control", 4, 0, false);
        // workshop
        d.Prop("slot0", Fx.Slot, Box.Of(1.75, 2.4, 0, 1.7, 1.5, 2.9), NX, "Module slot A", 5, 0);
        // engineering
        d.Prop("reactor", Fx.Reactor, Box.Of(0.95, 2.35, 0, 2.1, 3.9, 5.3), NX, "Reactor", 6);
        d.Prop("battery", Fx.Battery, Box.Of(1.6, 2.4, 0, 1.1, 5.7, 6.9), NX, "Battery bank", 6);
        d.Prop("grav", Fx.GravGen, Box.Of(0.65, 1.5, 0, 0.8, 6.25, 6.95), NZ, "Gravity generator", 6);
        d.Prop("drive", Fx.Drive, Box.Of(-2.4, -0.75, 0, 1.2, 6.5, 7), NZ, "Supercruise drive", 6);
        for (int i = 0; i < 6; i++)
        {
            d.Prop($"brk{i}", Fx.Breaker, Box.At(new(-2.34, 1.86, 3.65 + (5 - i) * 0.44), 0.12, 0.24, 0.16), PX, $"Breaker {i + 1}: {Circuits[i]}", 6, i, false);
            d.Prop($"sock{i}", Fx.Socket, Box.At(new(-2.35, 1.52, 3.65 + (5 - i) * 0.44), 0.1, 0.16, 0.2), PX, $"{Circuits[i]} circuit socket", 6, i, false);
        }
        for (int i = 0; i < ShipDevices.Length; i++) d.Prop($"plug{i}", Fx.Plug, Box.At(new(-2.35, 0.95 - (i / 7) * 0.3, 3.5 + (6 - i % 7) * 0.4), 0.1, 0.16, 0.2), PX, ShipDevices[i].Name, 6, i, false);
        // hold
        d.Stow = Box.Of(-1.1, 1.1, 0, 1.8, 10.6, 12); d.Prop("hold", Fx.Hold, Box.Of(-2.4, -2.2, 1.0, 1.6, 7.6, 8.4), PX, "Cargo manifest", 7, 0, false);
        d.Prop("slot1", Fx.Slot, Box.Of(1.5, 2.4, 0, 1.7, 7.4, 9.2), NX, "Module slot B", 7, 1);
        d.Clutter.AddRange(new[] { Box.Of(-2.4, -1.5, 1.55, 2.05, -5.9, -4.4), Box.Of(2.05, 2.4, 1.4, 2.05, -5.9, -4.5), Box.Of(-2.4, -2.33, 0.46, 2.15, 3.28, 6.17), Box.Of(-2.4, -2.2, 0.9, 2.0, 0.2, 1.95), Box.Of(-2.4, -1.78, 0, 2.4, -0.9, 0.1), Box.Of(-2.4, -0.7, 0, 1.2, 6.5, 7), Box.Of(-2.2, -0.95, 0.9, 2.4, 2.85, 3) });
        // everything that stands out from a wall is solid too. art/build.sh reports models that outgrow these.
        void Wall(double x0, double x1, double y0, double y1, double z0, double z1) => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "prop"));
        foreach (var s in new[] { -1, 1 }) { void Side(double a, double b, double y0, double y1, double z0, double z1) => Wall(Math.Min(s * a, s * b), Math.Max(s * a, s * b), y0, y1, z0, z1); Side(1.45, 1.6, 0, 0.64, -7.6, -6.2); Side(1.36, 1.6, 0.64, 2.3, -6.5, -6.2); Side(0.28, 0.45, 0, 0.56, -7.8, -7.2); Side(1.09, 1.15, 0, 1.8, 10.5, 12); Side(0.78, 1.02, 0.55, 0.98, -8, -7.56); }
        Wall(-0.2, 0.2, 1.1, 1.36, -7.15, -6.98); Wall(0.7, 1.36, 0, 0.62, -6.34, -6.2);
        Wall(-2.4, -1.76, 0, 2.1, -1.74, -1.2); Wall(-2.4, -2.0, 1.52, 2.06, -5.94, -4.32); Wall(-2.4, -1.5, 0, 1.5, -6, -5.93); Wall(2.05, 2.4, 1.42, 2.06, -5.94, -4.5); Wall(1.28, 1.64, 0, 0.49, -3.18, -2.82);
        Wall(-2.4, -2.28, 0.95, 2.05, 0.1, 2.0); Wall(-2.4, -2.06, 1.2, 2.2, 2.05, 2.9); Wall(-2.4, -2.0, 1.6, 2.2, -0.9, 0.1); Wall(1.9, 2.35, 0.55, 1.5, -1, -0.88); Wall(0.96, 1.75, 1.1, 1.9, 2.9, 3); Wall(-2.4, -2.22, 0.5, 1.0, 9.72, 9.88);
        for (int i = 0; i < d.Doors.Count; i++)
        {   // a control pad each side of every door
            var b = d.Doors[i].Box; bool alongX = b.Size.X > b.Size.Z && i != 4; var c = b.Center;
            if (alongX) { d.Prop($"door{i}a", Fx.DoorPanel, Box.At(new(c.X + 0.62, 1.2, b.Min.Z - 0.02), 0.12, 0.2, 0.05), NZ, d.Doors[i].Name + " door", d.Doors[i].A, i, false); d.Prop($"door{i}b", Fx.DoorPanel, Box.At(new(c.X + 0.62, 1.2, b.Max.Z + 0.02), 0.12, 0.2, 0.05), PZ, d.Doors[i].Name + " door", d.Doors[i].B, i, false); }
            else { double hz = b.Size.Z / 2 + 0.12; d.Prop($"door{i}a", Fx.DoorPanel, Box.At(new(b.Min.X - 0.02, 1.2, c.Z + hz), 0.05, 0.2, 0.12), NX, d.Doors[i].Name + " door", d.Doors[i].A, i, false); d.Prop($"door{i}b", Fx.DoorPanel, Box.At(new(b.Max.X + 0.02, 1.2, c.Z + hz), 0.05, 0.2, 0.12), PX, d.Doors[i].Name + " door", d.Doors[i].B, i, false); }
        }
        return d;
    }

    /// <summary>Every electrical load on the ship: id, label, idle kW, working kW, home circuit, room it sits in, fixture it belongs to.</summary>
    public record DeviceDef(string Id, string Name, double Idle, double Work, int Circuit, int Room, string Fixture);
    public static readonly DeviceDef[] ShipDevices =
    {
        new("flight", "Flight controls", 1.5, 5, 0, 0, "seat"), new("sensors", "Sensors & radio", 1.5, 1.5, 0, 0, "seat"), new("computer", "Ship computer", 1, 1, 0, 1, "term0"),
        new("o2gen", "Oxygen generator", 0.3, 4, 1, 3, "o2gen"), new("recycler", "Water recycler", 0.2, 1.5, 1, 3, "recycler"), new("heater", "Heater", 0.2, 5, 1, 3, "heater"),
        new("grav", "Gravity generator", 6, 6, 2, 6, "grav"), new("lights", "Lighting", 1, 1, 2, 2, ""), new("doors", "Doors", 0.4, 0.4, 2, 2, ""), new("plc", "Door interlock PLC", 0.1, 0.1, 2, 1, "plc1"),
        new("drive", "Supercruise drive", 0.5, 15, 3, 6, "drive"), new("charger", "Suit charger", 0.1, 4, 4, 4, "charger"),
        new("slot0", "Module slot A", 0.1, 8, 4, 5, "slot0"), new("slot1", "Module slot B", 0.1, 8, 5, 7, "slot1"),
    };

    // =================================================================== stations
    static StructureDef MakeStation()
    {
        var d = new StructureDef { Id = "station", Gravity = true, Air = true, Clinic = new(49, 0.05, -4), ClinicYaw = Math.PI / 2, Envelope = Box.Of(-12.2, 52.2, -0.2, 11.2, -16.2, 16.2) };
        d.Room("Docking bay", -12, 16, 0, 11, -16, 16);
        d.Room("Concourse", 16.4, 44, 0, 5, -8, 8);
        d.Room("Clinic", 44.4, 52, 0, 3.2, -8, -0.2);
        d.Room("Finance office", 44.4, 52, 0, 3.2, 0.2, 8);
        d.Room("Bar", 22, 38, 0, 3.4, 8.4, 16);
        d.Doors.Add(new("Bay", 0, 1, Box.Of(16, 16.4, 0, 3.2, -2, 2), true));
        d.Doors.Add(new("Clinic", 1, 2, Box.Of(44, 44.4, 0, 2.5, -5, -3), true));
        d.Doors.Add(new("Finance", 1, 3, Box.Of(44, 44.4, 0, 2.5, 3, 5), true));
        d.Doors.Add(new("Bar", 1, 4, Box.Of(28, 31, 0, 2.6, 8, 8.4), true));
        var shaft = Box.Of(-9, 9, 11, 11.4, -13, 15);
        d.Shell(0.2, d.Doors.Select(x => x.Box).Append(shaft).ToList(), "station");
        d.Solids.Add(new(Box.Of(-9.4, 9.4, 11.2, 11.4, -13.4, 15.4), "shaft"));
        d.Solids.Add(new(Box.Of(3, 6, 0, 1.3, -2, 2), "grate"));
        for (int i = 0; i < 4; i++) d.Solids.Add(new(Box.Of(6 + i * 0.4, 6.4 + i * 0.4, 0, 1.3 - 0.325 * (i + 1) + 0.0001, -1.2, 1.2), "grate"));
        void Crate(double x, double z, double s, double h) => d.Solids.Add(new(Box.Of(x - s / 2, x + s / 2, 0, h, z - s / 2, z + s / 2), "crate"));
        Crate(12, -12, 2.4, 2.4); Crate(14.2, -12.2, 1.6, 1.4); Crate(12.4, -9.4, 1.8, 1.8); Crate(13.5, 12.5, 2.6, 2.4); Crate(10.6, 13.4, 1.8, 1.2); Crate(-10, -13, 2.6, 2.2); Crate(-10.4, 12, 2.2, 3);
        // concourse terminals
        d.Prop("market", Fx.Market, Box.Of(20, 23, 0, 2.3, -8, -7.2), PZ, "Commodity market", 1);
        d.Prop("board", Fx.Board, Box.Of(26, 29, 0, 2.3, -8, -7.2), PZ, "Contract board", 1);
        d.Prop("yard", Fx.Shipyard, Box.Of(32, 35, 0, 2.3, -8, -7.2), PZ, "Shipyard & services", 1);
        d.Prop("finance", Fx.Finance, Box.Of(47, 50, 0, 1.2, 5.2, 6), NZ, "Loan officer", 3);
        d.Prop("clinic", Fx.Clinic, Box.Of(50.6, 51.8, 0, 1.4, -5.4, -3.2), NX, "Medical bay", 2);
        d.Solids.Add(new(Box.Of(45, 46.2, 0, 0.7, -7.8, -5.6), "prop")); d.Solids.Add(new(Box.Of(47, 48.2, 0, 0.7, -7.8, -5.6), "prop"));
        d.Solids.Add(new(Box.Of(24, 35, 0, 1.15, 13.2, 14), "prop"));
        foreach (var x in new[] { 24.0, 33, 36 }) d.Solids.Add(new(Box.Of(x, x + 1.1, 0, 0.8, 10, 11.1), "prop"));
        foreach (var x in new[] { 22.0, 30, 38 }) foreach (var z in new[] { -2.6, 2.6 }) d.Solids.Add(new(Box.Of(x - 0.35, x + 0.35, 0, 5, z - 0.35, z + 0.35), "pillar"));
        void Npc(int i, double x, double z, D3 f, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, 0, 1.8, z - 0.3, z + 0.3), f, n, room, i);
        Npc(0, 10, 4.6, NX, 0, "Dockhand"); Npc(1, 25, 2.2, NX, 1, "Off-shift hauler"); Npc(2, 29.5, 14.6, NZ, 4, "Bartender"); Npc(3, 36.2, -4.5, NX, 1, "Security"); Npc(4, 26.5, 12.6, PZ, 4, "Drunk"); Npc(5, 48.4, 6.9, NZ, 3, "Loan officer");
        // what the outside looks like, and what ships hit
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-34, 74, -22, 14.9, -34, 34); Ext(-14, 14, 14.9, 15, -18, 20); Ext(44, 66, 14.9, 70, -16, 16); Ext(50, 60, 70, 112, -5, 5); Ext(74, 130, -10, 4, -12, 12);
        Ext(-50, -34, -14, 8, -22, 22); Ext(0, 48, -70, -22, -18, 18); Ext(12, 36, -130, -70, -9, 9); Ext(130, 140, -50, 44, -26, 26); Ext(20, 30, 14.9, 24, -34, -12); Ext(20, 36, 14.9, 21, 16, 34);
        return d;
    }

    // =================================================================== derelicts
    static StructureDef MakeWreck()
    {
        var d = new StructureDef { Id = "wreck", Envelope = Box.Of(-5.2, 5.2, -0.7, 5, -11.8, 10.8) };
        d.Room("Hold", -4, 4, 0, 4, 0, 10); d.Room("Spine", -1, 1, 0, 2.6, -6.2, -0.2); d.Room("Vault", -4.6, -1.2, 0, 2.6, -6.2, -1.4); d.Room("Bridge", -3, 3, 0, 2.6, -11, -6.4); d.Room("Crew bunks", 1.2, 4.6, 0, 2.6, -6.2, -1.4);
        d.Doors.Add(new("Torn hull", 0, -1, Box.Of(4, 5.2, 0.6, 3.4, 4, 8), true));
        d.Doors.Add(new("Spine hatch", 0, 1, Box.Of(-0.6, 0.6, 0, 2.1, -0.2, 0), true));
        d.Doors.Add(new("Vault", 1, 2, Box.Of(-1.2, -1, 0, 2.1, -4.4, -3.2)));
        d.Doors.Add(new("Bridge hatch", 1, 3, Box.Of(-0.6, 0.6, 0, 2.1, -6.4, -6.2), true));
        d.Doors.Add(new("Bunk hatch", 1, 4, Box.Of(1, 1.2, 0, 2.1, -4.4, -3.2), true));
        var cuts = d.Doors.Select(x => x.Box).Append(Box.Of(-2, 2, 1, 2.2, -11.8, -11)).ToList();
        d.Shell(0.1, cuts, "rust");
        foreach (var b in new[] { Box.Of(-5, 5, -0.6, -0.1, -0.2, 10.6), Box.Of(-5, 5, 4.1, 4.6, -0.2, 10.6), Box.Of(-5, -4.1, -0.1, 4.1, -0.2, 10.6), Box.Of(4.1, 5, -0.1, 4.1, -0.2, 10.6), Box.Of(-4.1, 4.1, -0.1, 4.1, 10.1, 10.6),
            Box.Of(-5, 5, -0.6, -0.1, -6.3, -0.2), Box.Of(-5, 5, 2.7, 3.2, -6.3, -0.1), Box.Of(-5, -4.7, -0.1, 2.7, -6.3, -0.2), Box.Of(4.7, 5, -0.1, 2.7, -6.3, -0.2), Box.Of(-3.6, 3.6, -0.6, -0.1, -11.6, -6.3), Box.Of(-3.6, 3.6, 2.7, 3.2, -11.6, -6.3), Box.Of(-3.6, -3.1, -0.1, 2.7, -11.6, -6.3), Box.Of(3.1, 3.6, -0.1, 2.7, -11.6, -6.3), Box.Of(-3.1, 3.1, -0.1, 2.7, -11.6, -11.1) })
            Cut(d.Solids, b, cuts, "rust");
        d.Prop("box0", Fx.Container, Box.Of(-3.8, -2.4, 0, 1.1, 7.8, 9.6), PX, "Cargo crate", 0, 0); d.Prop("box1", Fx.Container, Box.Of(-3.8, -2.6, 0, 1, 1, 2.4), PX, "Cargo crate", 0, 1);
        d.Prop("box2", Fx.Container, Box.Of(1.2, 2.6, 0, 1.1, 8.4, 9.8), NZ, "Cargo crate", 0, 2); d.Prop("box3", Fx.Container, Box.Of(-4.5, -3.6, 0, 1.6, -5.9, -4.6), PX, "Strongbox", 2, 3);
        d.Prop("box4", Fx.Container, Box.Of(-4.5, -3.6, 0, 1.2, -3, -1.6), PX, "Armoured case", 2, 4); d.Prop("box5", Fx.Container, Box.Of(3.8, 4.5, 0, 1.8, -3, -1.6), NX, "Crew locker", 4, 5);
        d.Prop("term0", Fx.Terminal, Box.Of(-0.8, 0.8, 0, 1.5, -10.9, -10.2), PZ, "Vault control terminal", 3, 0);
        d.Prop("recorder", Fx.Recorder, Box.Of(2.2, 2.9, 0.6, 1.1, -10.4, -9.6), NX, "Flight recorder", 3, 0);
        d.Prop("log0", Fx.Log, Box.Of(1.4, 1.75, 0.0, 0.12, -5.4, -5.05), PY, "Datapad", 4, 0, false); d.Prop("log1", Fx.Log, Box.Of(-2.6, -2.25, 0, 0.12, -9, -8.65), PY, "Datapad", 3, 1, false); d.Prop("log2", Fx.Log, Box.Of(0.2, 0.55, 0, 0.12, 3, 3.35), PY, "Datapad", 0, 2, false);
        d.Solids.Add(new(Box.Of(1.3, 2.3, 0, 0.6, -6.1, -5.6), "prop")); d.Solids.Add(new(Box.Of(2.6, 4.5, 0, 0.6, -6.1, -5.2), "prop"));
        return d;
    }

    /// <summary>A drifting cluster of rocks with ore seams on them, all from one seed.</summary>
    public static StructureDef Field(ulong seed)
    {
        var d = new StructureDef { Id = "field" }; var r = new Rng(Rng.Hash(seed, "field")); double ext = 0;
        for (int i = 0; i < 9; i++)
        {
            var dir = new D3(r.Int(-100, 100), r.Int(-45, 45), r.Int(-100, 100)).Norm(); if (dir.Length < 0.5) dir = D3.Right;
            double R = r.Int(14, 46); var p = i == 0 ? D3.Zero : dir * r.Int(160, 900); d.Rocks.Add(new(p, R, (int)r.Int(0, 99999))); ext = Math.Max(ext, p.Length + R);
            int n = (int)r.Int(3, 6);
            for (int k = 0; k < n; k++)
            {
                var nd = new D3(r.Int(-100, 100), r.Int(-100, 100), r.Int(-100, 100)).Norm(); if (nd.Length < 0.5) nd = D3.Up;
                d.Fixtures.Add(new($"ore{i}_{k}", Fx.Ore, r.Chance(22) ? 2 : r.Chance(40) ? 1 : 0, Box.At(p + nd * R, 1.7, 1.7, 1.7), nd, "", i));
            }
        }
        d.Envelope = Box.At(D3.Zero, ext * 2, ext * 2, ext * 2); return d;
    }
}
