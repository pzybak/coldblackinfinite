namespace ColdBlack.Sim;

/// <summary>A city's spaceport: a hangar of four bays under pads on its roof, a long concourse along their doors with the berth desk and the fuel and repairs desk, and a tall terminal hall off it,
/// glazed onto the city, with the port market and the contract board. A clinic and a bar open off the hall, and an airlock out of its south wall onto the street: the air outside is never at the hall's pressure, and on most worlds it cannot be breathed.</summary>
public partial class StructureDef
{
    static StructureDef? _port;
    public static StructureDef Port => _port ??= MakePort();
    /// <summary>The concourse's two walls and half its length; the hall's far wall, its south and north walls, and its height.</summary>
    public const double PtC0 = 8, PtC1 = 18, PtZ = 67, PtX = 48, PtS = -24, PtN = 18, PtH = 9;
    /// <summary>Where the street airlock stands across the hall's south wall, and how long it is.</summary>
    public const double PtLockX = 33, PtLockLen = 4;
    /// <summary>The bays' places along the concourse.</summary>
    public static readonly double[] PtBays = { -50.4, -16.8, 16.8, 50.4 };
    static StructureDef MakePort()
    {
        const double C0 = PtC0, C1 = PtC1, Z = PtZ, X = PtX, S = PtS, N = PtN, H = PtH, LX = PtLockX, L0 = S - 0.4 - PtLockLen, L1 = S - 0.4;
        var d = new StructureDef { Id = "port", Gravity = true, Air = true, Envelope = Box.Of(-26.5, X + 0.2, -0.2, 11.6, -Z - 0.6, Z + 0.6)   /* every bay, and the ways out through their gates */, Clinic = new(25.2, 0.05, 25.2), ClinicYaw = Math.PI };
        d.Room("Concourse", C0, C1, 0, 6, -Z, Z);
        d.Room("Terminal hall", C1 + 0.4, X, 0, H, S, N);
        d.Room("Clinic", C1 + 0.4, 32, 0, 3.4, N + 0.4, 32);
        d.Room("Bar", 32.4, X, 0, 3.8, N + 0.4, 32);
        void Way(string n, int a, int b, Box at) => d.Doors.Add(new(n, a, b, at, true));
        Way("Terminal hall", 0, 1, Box.Of(C1, C1 + 0.4, 0, 4.2, 9, 15)); Way("Terminal hall", 0, 1, Box.Of(C1, C1 + 0.4, 0, 4.2, -15, -9)); Way("Clinic", 1, 2, Box.Of(23.6, 26.4, 0, 2.6, N, N + 0.4)); Way("Bar", 1, 3, Box.Of(38, 41.2, 0, 2.8, N, N + 0.4));
        foreach (var z in PtBays) d.AddBay(new(C0 - 16.4, 0, z), 0, 0);
        // the airlock onto the street, through the hall's south wall: room 8, doors 8 (inner) and 9 (outer)
        d.OutLock = d.Rooms.Count; d.Room("Street airlock", LX - 1.8, LX + 1.8, 0, 3, L0, L1);
        d.OutIn = d.Doors.Count; d.Doors.Add(new("Inner airlock", 1, d.OutLock, Box.Of(LX - 1, LX + 1, 0, 2.6, L1, S)));
        d.OutOut = d.Doors.Count; d.Doors.Add(new("Outer airlock", d.OutLock, -1, Box.Of(LX - 1, LX + 1, 0, 2.6, L0 - 0.2, L0)));
        d.Prop("lockpanel", Fx.AirlockPanel, Box.Of(LX + 1.7, LX + 1.8, 1.25, 1.95, L0 + 1.65, L0 + 2.35), NX, "Airlock control", d.OutLock, 0, false);
        d.Prop("lockcall", Fx.AirlockPanel, Box.Of(LX + 1.4, LX + 1.8, 1.15, 1.65, S, S + 0.06), PZ, "Airlock control", 1, 1, false);
        // tall windows: the hall onto the street either side of the lock, and its east wall onto the city
        Box[] views = { Box.Of(20, 30.4, 1, 7.4, S - 0.4, S), Box.Of(35.6, 46, 1, 7.4, S - 0.4, S), Box.Of(X, X + 0.4, 1, 8, -20, 14) };
        d.AddGates(); d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(d.BayCuts()).Concat(views).ToList(), "station"); d.FitBays();
        foreach (var v in views) d.Glass.Add(new(v.Size.X < v.Size.Z ? Box.Of(v.Center.X - 0.02, v.Center.X + 0.02, v.Min.Y, v.Max.Y, v.Min.Z, v.Max.Z) : Box.Of(v.Min.X, v.Max.X, v.Min.Y, v.Max.Y, v.Center.Z - 0.02, v.Center.Z + 0.02), "glass"));
        void Sd(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), m));

        // ---- the concourse: the berth desk and the fuel and repairs desk against the hall wall, benches down the middle, a departures board over the openings
        d.Prop("berths", Fx.Berths, Box.Of(C1 - 2.4, C1 - 1.6, 0, 1.15, 3, 6), NX, "Berth desk", 0);
        d.Prop("yard", Fx.Shipyard, Box.Of(C1 - 2.4, C1 - 1.6, 0, 1.15, -6, -3), NX, "Fuel & repairs", 0);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(23, 24.4, 0, 2.2, N - 0.6, N), NZ, "Outfitter", 1);
        foreach (var z in new[] { -36.0, -26.0, 26.0, 36.0, -60.0, 60.0 }) Sd(12.2, 13.8, 0, 0.46, z - 2.4, z + 2.4);
        foreach (var z in new[] { -33.6, 0.0, 33.6 }) Sd(C1 - 0.5, C1, 0, 2.2, z - 1.2, z + 1.2);   // lockers for baggage against the hall wall
        // ---- the hall: the market counter and its shelves on the east wall, the board on the north wall, rows of seats, a planter, customs by the lock
        d.Prop("market", Fx.Market, Box.Of(X - 2.4, X - 1.6, 0, 1.1, -12.4, -6.4), NX, "Port market", 1); Sd(X - 0.5, X, 0, 2.6, -13, -6); Sd(X - 2.25, X - 2.2, 1.1, 1.52, -9.7, -9.1);
        d.Prop("board", Fx.Board, Box.Of(26, 30, 0.8, 2.6, N - 0.2, N), NZ, "Contract board", 1);
        foreach (var x in new[] { 24.0, 29.0, 34.0 }) foreach (var z in new[] { -4.0, 4.0 }) { Sd(x - 1.8, x + 1.8, 0, 0.45, z - 0.3, z + 0.3); Sd(x - 1.8, x + 1.8, 0.45, 0.95, z + (z < 0 ? -0.35 : 0.25), z + (z < 0 ? -0.25 : 0.35)); }
        Sd(39.4, 42.6, 0, 0.9, -1.6, 1.6);   // the planter round the hall's tree
        Sd(LX + 2.6, LX + 4.4, 0, 1.1, S + 1.0, S + 1.8);   // the customs desk beside the lock
        foreach (var x in new[] { LX - 1.2, LX + 1.2 }) Sd(x - 0.08, x + 0.08, 0, 2.56, S + 0.6, S + 0.8);   // the gate of light before the lock
        // ---- clinic and bar
        d.Prop("clinic", Fx.Clinic, Box.Of(19.2, 20.6, 0, 1.3, 28.6, 30.2), PX, "Medical bay", 2);
        foreach (var z in new[] { 21.4, 25.0 }) { Sd(28.6, 30.8, 0, 0.75, z - 0.5, z + 0.5); Sd(30.6, 30.8, 0.75, 1.0, z - 0.5, z + 0.5); } Sd(C1 + 0.4, C1 + 1.0, 0, 2, 19, 23);
        Sd(X - 3.4, X - 2.6, 0, 1.1, 21, 30.2); Sd(X - 0.5, X, 0, 2.4, 20, 31.6);   // the bar counter and the shelves behind it
        foreach (var (x, z) in new[] { (35.6, 22.4), (35.6, 28.0), (40.0, 25.2) }) Sd(x - 0.45, x + 0.45, 0, 0.75, z - 0.45, z + 0.45);

        void Npc(int i, double x, double y, double z, D3 f, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), f, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(1, C1 - 0.8, 0, 4.5, NX, 0, "Berth clerk"); Npc(2, X - 1.05, 0, -9.4, NX, 1, "Market trader"); Npc(3, 29, 0, -2.6, PZ, 1, "Traveller waiting");
        Npc(4, X - 1.8, 0, 26.0, NX, 3, "Barkeep"); Npc(5, C1 - 0.8, 0, -4.5, NX, 0, "Fuel clerk"); Npc(6, 36.6, 0, 25.2, NX, 3, "Stevedore off shift"); Npc(7, 23.4, 0, 28.4, PX, 2, "Doctor"); Npc(8, LX + 3.5, 0, S + 2.4, NZ, 1, "Customs officer");
        Npc(9, 12.4, 0, -40, PX, 0, "Pilot between ships"); Npc(10, 41, 0, 4.2, NZ, 1, "Courier");

        // ---- outside: the hangar with the pads on its roof, the concourse along it, the hall standing taller, the low wing of clinic and bar, and the porch round the street lock
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        foreach (var h in d.GatedHangar(-21.4, C0 + 0.2, -4, 14.9, -Z - 0.4, Z + 0.4)) d.Exterior.Add(new(h, "station_hull")); Ext(C0, C1 + 0.6, -4, 6.6, -Z - 0.4, Z + 0.4); Ext(C1 + 0.2, X + 0.6, -4, H + 0.6, S - 0.6, N + 0.6); Ext(C1 + 0.2, X + 0.6, -4, 4.6, N, 32.6);
        Ext(LX - 2.2, LX - 1, -4, 3.4, L0 - 0.4, S - 0.4); Ext(LX + 1, LX + 2.2, -4, 3.4, L0 - 0.4, S - 0.4); Ext(LX - 1, LX + 1, 2.6, 3.4, L0 - 0.4, S - 0.4);
        return d;
    }
}
