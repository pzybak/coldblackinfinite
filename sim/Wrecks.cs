namespace ColdBlack.Sim;

/// <summary>The derelicts. Each is the remains of a different kind of ship, but all have the same things to find: six containers, a terminal that opens the vault, a flight recorder and three logs. Door 2 is always the vault. All can be entered from +x, where ships are told to wait. art/wrecks.py models them to these sizes.</summary>
public partial class StructureDef
{
    static readonly StructureDef?[] _wrecks = new StructureDef?[3];
    /// <summary>How far, and which way, the vault door moves when it opens.</summary>
    public D3 Slide;
    /// <summary>Where people living in a wreck keep their air: the rooms they sealed, the doorway they closed with a soft airlock, and the plates they welded over the broken windows. Only squatted wrecks have them.</summary>
    public int[] Den = Array.Empty<int>(); public int Seal = -1; public List<Box> Patches = new();
    /// <summary>Two plastic sheets on a frame in the doorway, a pace apart: push through one, it falls shut behind, then the other.</summary>
    void Den_(int door, int[] rooms, params Box[] patches) { Den = rooms; Seal = door; Patches.AddRange(patches); var b = Doors[door].Box; Prop("seal", Fx.Seal, b, D3.Zero, "Soft airlock", rooms[0], 0, false); }
    public static StructureDef Wreck => WreckOf("wk0");
    public static int WreckKind(string id) { if (World.IsGround(id)) return Rng.Hash(7, World.Unraised(id)) % 2 == 0 ? 0 : 2;   /* the liner's decks are climbed in zero-g: lying on the ground with weight, only the hauler and the tanker can be walked through */ var (slot, turn) = World.SlotOf(id); return (int.Parse(slot[2..]) + turn) % 3; }
    public static StructureDef WreckOf(string id) { int k = WreckKind(id); return _wrecks[k] ??= k switch { 1 => MakeLiner(), 2 => MakeTanker(), _ => MakeHauler() }; }
    /// <summary>Everything between an outer box and an inner one, less the openings.</summary>
    void Skin(Box outer, Box inner, List<Box> cuts) { foreach (var b in outer.Minus(inner)) Cut(Solids, b, cuts, "rust"); }
    void Loot(int i, double x0, double x1, double y0, double h, double z0, double z1, D3 face, int room, string name) => Prop("box" + i, Fx.Container, Box.Of(x0, x1, y0, y0 + h, z0, z1), face, name, room, i);
    void Log(int i, double x, double y, double z, int room) => Prop("log" + i, Fx.Log, Box.Of(x, x + 0.35, y, y + 0.12, z, z + 0.35), PY, "Datapad", room, i, false);

    /// <summary>A bulk hauler with a hole blown in her side.</summary>
    static StructureDef MakeHauler()
    {
        var d = new StructureDef { Id = "wreck", Envelope = Box.Of(-7.5, 7.5, -0.8, 5.8, -11.8, 12.6), Slide = new(0, 0, 1.25) };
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
        d.Solids.Add(new(Box.Of(-7.2, -5.2, 1, 3, 4.5, 12.3), "prop")); foreach (var s in new[] { -1, 1 }) d.Solids.Add(new(Box.Of(Math.Min(s * 5, s * 5.6), Math.Max(s * 5, s * 5.6), 1.6, 2.4, 9, 10.4), "prop"));   // the port engine; of the other only its pylon is left
        d.Solids.Add(new(Box.Of(-2.5, 2.5, 4.6, 5.6, 1, 3.4), "prop")); d.Solids.Add(new(Box.Of(-5, 5, 3.2, 3.9, -1.4, -0.2), "prop")); foreach (var s in new[] { -1, 1 }) d.Solids.Add(new(Box.Of(Math.Min(s * 3.6, s * 4.3), Math.Max(s * 3.6, s * 4.3), -0.6, 3.2, -7.4, -6.3), "prop"));
        d.Strip(Plate, 0.2, 1.7, 10, NZ, 0); d.Strip(Plate, -1.6, 1.7, 10, NZ, 0); d.Strip(Plate, -4, 1.9, 3.4, PX, 0); d.Strip(Plate, 2.2, 1.8, 0, PZ, 0); d.Strip(Loom, 4, 1.9, 9.2, NX, 0); d.Strip(Loom, 4.6, 1.6, -4, NX, 4); d.Strip(Lagging, -4, 2, 7.3, PX, 0); d.Strip(Boards, 3, 1.5, -8, NX, 3);
        d.Machine("pump", 3.4, 4, 0.1, 0.8, 1.2, 2.1, NX, 0, new(3.85, 1.6, 2.75)); d.Machine("capacitor", -4, -3.5, 0.1, 0.8, 4.6, 5.3, PX, 0, new(-3.85, 1.7, 6.3)); d.Machine("avionics", -3, -2.5, 0.6, 1.3, -8.2, -7.6, PX, 3); d.Machine("thruster", 5, 5.8, 0.6, 1.4, 1.2, 2, PX, -1, new(5.15, 1.1, 3)); d.Den_(1, new[] { 1, 4, 3, 2 }, Box.Of(-2, 2, 1, 2.2, -11.1, -11.02)); return d;
    }

    /// <summary>A passenger liner that broke in two. The halves still drift side by side, seven metres apart.</summary>
    static StructureDef MakeLiner()
    {
        var d = new StructureDef { Id = "liner", Envelope = Box.Of(-5.6, 6, -2.1, 6.3, -16.4, 21), Slide = new(-1.25, 0, 0) }; const double U = 2.9, L = -1.2;
        d.Room("Saloon", -4.6, 4.6, 0, 2.5, -12, -3.1); d.Room("Passage", -1, 1, U, 5.3, -10.2, -3.1); d.Room("Strongroom", -3.6, -0.2, L, 1.4, 13.3, 17); d.Room("Bridge", -3.4, 3.4, U, 5.4, -15, -10.4); d.Room("Cabin", 1.2, 4.6, U, 5.3, -9, -4.5); d.Room("Hold", -3.8, 5.2, L, 3.4, 4.1, 13.1); d.Room("Engine room", 0.2, 5.2, L, 2.8, 13.3, 17.4);
        d.Doors.Add(new("Broken hold", 5, -1, Box.Of(-3.4, 4.8, -0.8, 3, 3.4, 4.2), true)); d.Doors.Add(new("Broken passage", 1, -1, Box.Of(-0.9, 0.9, 3, 5.2, -3.2, -2.9), true)); d.Doors.Add(new("Vault", 5, 2, Box.Of(-2.4, -1.2, L, 0.9, 13.1, 13.3)));
        d.Doors.Add(new("Bridge hatch", 1, 3, Box.Of(-0.6, 0.6, U, 5, -10.4, -10.2), true)); d.Doors.Add(new("Cabin hatch", 1, 4, Box.Of(1, 1.2, U, 5, -7.4, -6.2), true)); d.Doors.Add(new("Broken saloon", 0, -1, Box.Of(-4, 4, 0.2, 2.3, -3.2, -2.9), true)); d.Doors.Add(new("Engine hatch", 5, 6, Box.Of(2.2, 3.4, L, 0.9, 13.1, 13.3), true)); d.Doors.Add(new("Deck hatch", 0, 1, Box.Of(-0.7, 0.7, 2.5, U, -6, -4.6), true));
        var cuts = d.Doors.Select(x => x.Box).ToList(); cuts.Add(Box.Of(-2.6, 2.6, 3.9, 5, -16.1, -15)); foreach (var s in new[] { -1, 1 }) foreach (var z in WkPorts) cuts.Add(Box.Of(Math.Min(s * 4.6, s * 5.5), Math.Max(s * 4.6, s * 5.5), 0.9, 1.9, z, z + 1.2));
        d.Shell(0.1, cuts, "rust"); d.Skin(Box.Of(-5.4, 5.4, -0.7, 6.1, -16, -3), Box.Of(-4.7, 4.7, -0.1, 5.5, -15.1, -3), cuts); Cut(d.Solids, Box.Of(-4.7, 4.7, -0.1, 5.5, -3.1, -3), cuts, "rust"); d.Skin(Box.Of(-4.4, 5.8, -1.9, 4, 3.5, 18), Box.Of(-3.9, 5.3, -1.3, 3.5, 3.5, 17.5), cuts); Cut(d.Solids, Box.Of(-3.9, 5.3, -1.3, 3.5, 4, 4.1), cuts, "rust");
        void S(double x0, double x1, double y0, double y1, double z0, double z1) => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "prop"));
        d.Loot(0, -3.7, -2.3, L, 1.2, 9, 10.8, PX, 5, "Baggage crate"); d.Loot(1, 3.7, 5.1, L, 1.1, 6, 7.4, NX, 5, "Baggage crate"); d.Loot(2, 4, 5.2, L, 1.1, 15.8, 17.2, NX, 6, "Spares crate"); d.Loot(3, -3.6, -2.7, L, 1.6, 14, 15.3, PX, 2, "Strongbox"); d.Loot(4, -3.6, -2.7, L, 1.2, 15.6, 17, PX, 2, "Armoured case"); d.Loot(5, 3.9, 4.6, U, 1.8, -6.4, -5, NX, 4, "Steward's locker");
        d.Prop("term0", Fx.Terminal, Box.Of(-0.8, 0.8, U, U + 1.5, -14.9, -14.2), PZ, "Vault control terminal", 3); d.Prop("recorder", Fx.Recorder, Box.Of(2.7, 3.4, U + 0.6, U + 1.1, -13, -12.2), NX, "Flight recorder", 3); d.Log(0, 1.6, U, -8.4, 4); d.Log(1, -2.6, U, -13, 3); d.Log(2, -0.4, 0, -8, 0);
        S(3.6, 4.6, U, U + 0.55, -9, -7); foreach (var (x, z) in WkSeats) S(x - 0.6, x + 0.6, 0, 0.76, z - 0.6, z + 0.6); S(-2.4, 2.4, 0, 1.05, -11.6, -11); S(-3.4, -1.2, 0, 2.1, -12, -11.8); S(0.3, 2, L, 1, 15.2, 17.4); S(-0.2, 1.8, L, 0.9, 10.6, 12); S(-1.6, 3, -0.2, 2.4, 18, 20.6); S(-5.4, 5.4, 5.3, 6.1, -17.2, -16); S(-5.4, 5.4, -0.7, 0.4, -17.2, -16);
        d.Strip(Plate, -3.8, 0.9, 5.6, PX, 5); d.Strip(Plate, -3.8, 0.9, 7.4, PX, 5); d.Strip(Plate, 5.2, 1, 5.3, NX, 5); d.Strip(Loom, 5.2, 1.2, 8.2, NX, 5); d.Strip(Loom, -1, 4.1, -8.4, PX, 1); d.Strip(Lagging, 1, 1.2, 13.1, NZ, 5); d.Strip(Boards, -3.4, 4.3, -11.6, PX, 3);
        d.Machine("pump", 4.6, 5.2, L + 0.1, L + 0.8, 9, 9.9, NX, 5, new(5.05, 0.5, 10.8)); d.Machine("capacitor", 0.2, 0.7, L + 0.1, L + 0.8, 13.9, 14.6, PX, 6, new(5.05, 0.5, 14.6), NX); d.Machine("avionics", -3.4, -2.9, U + 0.6, U + 1.3, -13.6, -13, PX, 3); d.Machine("thruster", 5.8, 6.6, 0.4, 1.2, 14, 14.8, PX, -1, new(5.95, 0.9, 15.9)); d.Den_(1, new[] { 1, 4, 3 }, Box.Of(-2.6, 2.6, 3.9, 5, -15.1, -15.02)); return d;
    }
    public static readonly double[] WkPorts = { -11, -9.2, -7.4, -5.6 }; public static readonly (double x, double z)[] WkSeats = { (-2.9, -8.8), (2.9, -8.8), (-2.9, -5.4), (2.9, -5.4) };

    /// <summary>A fuel tanker that burned. Four tanks on a long spine, and one of them burst.</summary>
    static StructureDef MakeTanker()
    {
        var d = new StructureDef { Id = "tanker", Envelope = Box.Of(-8, 8, -2.2, 4.6, -17, 18.2), Slide = new(-1.25, 0, 0) };
        d.Room("Spine", -0.9, 0.9, 0.1, 2.3, -6.9, 6.1); d.Room("Pump room", -3, 3, -0.5, 3, 6.3, 11); d.Room("Strongroom", -2.2, 2.2, 0, 2.4, 11.2, 14.4); d.Room("Bridge", -2.8, 2.8, 0, 2.5, -16, -11.4); d.Room("Galley", -2.8, 2.8, 0, 2.5, -11.2, -7.1);
        d.Doors.Add(new("Burst side", 0, -1, Box.Of(0.9, 1.5, 0.3, 2.1, 0.4, 3.4), true)); d.Doors.Add(new("Galley hatch", 0, 4, Box.Of(-0.6, 0.6, 0.1, 2.1, -7.1, -6.9), true)); d.Doors.Add(new("Vault", 1, 2, Box.Of(-0.6, 0.6, 0, 2.1, 11, 11.2))); d.Doors.Add(new("Bridge hatch", 4, 3, Box.Of(-0.6, 0.6, 0, 2.1, -11.4, -11.2), true)); d.Doors.Add(new("Pump hatch", 0, 1, Box.Of(-0.6, 0.6, 0.1, 2.1, 6.1, 6.3), true));
        var cuts = d.Doors.Select(x => x.Box).Append(Box.Of(-2.2, 2.2, 1.1, 2.1, -16.8, -16)).ToList(); d.Shell(0.1, cuts, "rust"); var way = new List<Box>(cuts) { Box.Of(-1, 1, 0, 2.4, -7, 6.2) };
        d.Skin(Box.Of(-3.4, 3.4, -0.6, 3.1, -16.7, -6.4), Box.Of(-2.9, 2.9, -0.1, 2.6, -16.1, -7), way); d.Skin(Box.Of(-1.4, 1.4, -0.4, 2.8, -6.4, 5.8), Box.Of(-1, 1, 0, 2.4, -6.4, 5.8), cuts); d.Skin(Box.Of(-3.6, 3.6, -1.1, 3.6, 5.8, 15), Box.Of(-3.1, 3.1, -0.6, 3.1, 6.2, 14.5), way);
        void S(double x0, double x1, double y0, double y1, double z0, double z1) => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "prop")); void Tank(double x, double z0, double z1) { foreach (var (a, b) in new[] { (3.0, 1.24), (2.12, 2.12), (1.24, 3.0) }) S(x - a, x + a, 1.2 - b, 1.2 + b, z0, z1); }
        Tank(-4.7, -6, -0.6); Tank(-4.7, 0, 5.4); Tank(4.7, -6, -0.6); S(2, 7.4, -1.6, 3.9, 4.8, 5.4); S(-0.3, 0.3, 3.2, 3.8, -6.4, 5.8); S(-2.4, 2.4, -0.9, 3.3, 15, 17.8);
        d.Loot(0, -3, -1.6, -0.5, 1.1, 8.8, 10.6, PX, 1, "Stores crate"); d.Loot(1, -2.8, -1.6, 0, 1, -8.7, -7.3, PX, 4, "Stores crate"); d.Loot(2, 1.7, 3, -0.5, 1.1, 9.4, 10.8, NX, 1, "Stores crate"); d.Loot(3, -2.2, -1.3, 0, 1.6, 11.8, 13.1, PX, 2, "Strongbox"); d.Loot(4, 1.3, 2.2, 0, 1.2, 12.2, 13.6, NX, 2, "Armoured case"); d.Loot(5, 2.1, 2.8, 0, 1.8, -10.6, -9.2, NX, 4, "Crew locker");
        d.Prop("term0", Fx.Terminal, Box.Of(-0.8, 0.8, 0, 1.5, -15.9, -15.2), PZ, "Vault control terminal", 3); d.Prop("recorder", Fx.Recorder, Box.Of(2.1, 2.8, 0.6, 1.1, -14.2, -13.4), NX, "Flight recorder", 3); d.Log(0, -1, 0, -9.6, 4); d.Log(1, -2.1, 0, -13, 3); d.Log(2, -0.7, 0.1, -3, 0);
        S(-2.8, -2.1, 0, 0.95, -11.1, -9.2); S(-3, -1.8, -0.5, 1.5, 6.4, 8.2); S(1.8, 3, -0.5, 1.5, 6.4, 8.6);
        d.Strip(Plate, -0.9, 1.2, 1.8, PX, 0); d.Strip(Plate, 0.9, 1.2, -4.4, NX, 0); d.Strip(Plate, 3, 2.2, 8.9, NX, 1); d.Strip(Plate, -3, 2.1, 9.6, PX, 1); d.Strip(Loom, -0.9, 1.2, -3.6, PX, 0); d.Strip(Loom, 2.8, 1.5, -8.3, NX, 4); d.Strip(Lagging, 0.9, 1.2, -1.4, NX, 0); d.Strip(Boards, 2.8, 1.85, -12.5, NX, 3);
        d.Machine("pump", 0.87, 1.77, -0.4, 0.3, 6.3, 6.9, PZ, 1, new(-1.1, 1.4, 6.45)); d.Machine("capacitor", -2.8, -2.3, 0.1, 0.8, -12.6, -11.9, PX, 3, new(-2.65, 1.5, -13.6)); d.Machine("avionics", 2.3, 2.8, 0.5, 1.2, -12.8, -12.2, NX, 3); d.Machine("thruster", 3.6, 4.4, 0.8, 1.6, 11, 11.8, PX, -1, new(3.75, 1.2, 12.9)); d.Den_(1, new[] { 4, 3 }, Box.Of(-2.2, 2.2, 1.1, 2.1, -16.1, -16.02)); return d;
    }
}
