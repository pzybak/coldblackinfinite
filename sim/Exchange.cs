namespace ColdBlack.Sim;

/// <summary>The Exchange: customs, then one tall hall on a single axis. Trading post in the middle, a grand stair to the gallery, the lender at the top. art/exchange.py models it to these sizes.</summary>
public partial class StructureDef
{
    static StructureDef? _exchange;
    public static StructureDef Exchange => _exchange ??= MakeExchange();
    /// <summary>Each kind of station has its own layout. Kinds without one yet share the first.</summary>
    public static StructureDef StationOf(string type) => type switch { "Refinery" => Smelter, "Agri-ring" => Gardens, "Foundry" => Works, "Habitat" => Warren, "Outpost" => Outpost, "City" => Port, _ => Exchange };

    /// <summary>Gallery floor, and the edge of the opening it looks over.</summary>
    public const double GalY = 4.8, Well = 8.4;
    static StructureDef MakeExchange()
    {
        var d = new StructureDef { Id = "exchange", Gravity = true, Air = true, Envelope = Box.Of(-20.8, 60.2, -0.2, 14.2, -86.4, 86.4), Clinic = new(29.2, 0.05, -15.9), ClinicYaw = -Math.PI / 2 };
        d.Room("Docks", 8, 16, 0, DockH, -DockZ, DockZ);
        d.Room("Customs", 16.4, 24, 0, 3.6, -5, 5);
        d.Room("Trading hall", 24.4, 52.4, 0, 14, -12, 12);
        d.Room("Clinic", 26, 36, 0, 3.4, -19, -12.4);
        d.Room("Bar", 36, 50, 0, 3.4, 12.4, 20);
        d.Room("Credit office", 52.8, 60, GalY, GalY + 3.4, -5, 5);
        d.Doors.Add(new("Customs", 0, 1, Box.Of(16, 16.4, 0, 3.2, -2, 2), true)); d.Doors.Add(new("Hall", 1, 2, Box.Of(24, 24.4, 0, 3.2, -2.4, 2.4), true));
        d.Doors.Add(new("Clinic", 2, 3, Box.Of(29.5, 31.5, 0, 2.5, -12.4, -12), true)); d.Doors.Add(new("Bar", 2, 4, Box.Of(41, 43, 0, 2.5, 12, 12.4), true)); d.Doors.Add(new("Credit office", 2, 5, Box.Of(52.4, 52.8, GalY, GalY + 2.5, -1, 1), true));
        // eight bays along both sides of the docks, numbered outwards from customs
        foreach (var (w, z) in new[] { (true, 16.2), (false, 37.6), (true, 48.6), (false, 70.0) }) foreach (var q in new[] { -1, 1 }) d.AddBay(new(w ? -8.4 : 32.4, 0, q * z), w ? 0 : 2, 0);
        d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(d.BayCuts()).ToList(), "station"); d.FitBays();
        void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), m));
        void Sides(double x0, double x1, double y0, double y1, double z0, double z1) { S(x0, x1, y0, y1, z0, z1); S(x0, x1, y0, y1, -z1, -z0); }   // the same on both sides of the axis

        // ---- the docks: the berth desk across from customs, moving floors down the middle, a bench under every window
        d.Prop("berths", Fx.Berths, Box.Of(8, 8.9, 0, 1.15, -2.3, 2.3), PX, "Berth desk", 0);
        foreach (var q in new[] { -1, 1 }) foreach (var (a, b) in DockBelts) { double z0 = Math.Min(q * a, q * b), z1 = Math.Max(q * a, q * b); d.Belts.Add(new(Box.Of(10.75, 11.85, -0.1, 0.4, z0, z1), new(0, 0, BeltSpeed))); d.Belts.Add(new(Box.Of(12.15, 13.25, -0.1, 0.4, z0, z1), new(0, 0, -BeltSpeed))); }
        foreach (var b in d.Berths) foreach (var z in new[] { -5.95, 5.95 }) d.Solids.Add(new(b.Place(Box.Of(16.4, 17.1, 0, 0.46, z - 1.6, z + 1.6)), "prop"));
        foreach (var z in DockPlanters) { Sides(8, 8.8, 0, 1.4, z - 1.2, z + 1.2); } Sides(15.2, 16, 0, 1.4, 8.2, 11.2); Sides(15.2, 16, 0, 1.4, 14.6, 17.6);

        // ---- customs: one gate, a glass booth, a belt scanner
        foreach (var z in new[] { -1.15, 0.85 }) S(19.6, 20.4, 0, 2.5, z, z + 0.3);
        S(19.6, 20.4, 2.3, 2.5, -1.15, 1.15); S(19.94, 20.06, 0, 1.1, 1.15, 2.2); S(19.94, 20.06, 0, 1.1, -3.6, -1.15); S(18.6, 21.6, 0, 2.7, 2.2, 5); S(18.2, 21.8, 0, 1.5, -5, -3.6);

        // ---- the hall: columns the whole height, gallery on four sides, balustrades, the members' boxes above
        foreach (var x in Cols) Sides(x - 0.35, x + 0.35, 0, 14, Well - 0.35, Well + 0.35);
        Sides(24.4, 52.4, GalY - 0.4, GalY, Well, 12); S(24.4, 28.4, GalY - 0.4, GalY, -Well, Well); S(48.4, 52.4, GalY - 0.4, GalY, -Well, Well);
        Sides(28.4, 48.4, GalY, GalY + 1.05, Well, Well + 0.1); S(28.3, 28.4, GalY, GalY + 1.05, -Well, Well); S(48.4, 48.5, GalY, GalY + 1.05, -Well, -1.8); S(48.4, 48.5, GalY, GalY + 1.05, 1.8, Well);
        Sides(24.4, 52.4, 9.2, 14, 8.9, 12);
        for (int i = 0; i < Steps; i++) { double x = StairX + i * Tread, y = GalY * (i + 1) / Steps; S(x, x + Tread, 0, y, -1.8, 1.8, "stair"); Sides(x, x + Tread, 0, y + 1.0, 1.8, 1.95); }
        Sides(StairX - 0.32, StairX + 0.04, 0, 1.66, 1.7, 2.06);   // newel posts with their lamps
        // trading post: an eight-sided counter round a core that carries the price board
        const double px = PostX; S(px - 2.2, px + 2.2, 0, 1.1, -0.95, 0.95); S(px - 0.95, px + 0.95, 0, 1.1, -2.2, 2.2); S(px - 1.6, px + 1.6, 0, 1.1, -1.6, 1.6); S(px - 0.55, px + 0.55, 0, 6.6, -0.55, 0.55); S(px - 2.3, px + 2.3, 4.4, 7.4, -2.3, 2.3);
        d.Prop("market", Fx.Market, Box.Of(px - 2.2, px + 2.2, 0, 2.5, -2.2, 2.2), NX, "Commodity market", 2, 0, false);
        d.Prop("board", Fx.Board, Box.Of(39.8, 44.6, 0, 2.8, -12, -11.2), PZ, "Contract board", 2);
        d.Prop("yard", Fx.Shipyard, Box.Of(27.4, 32.2, 0, 2.8, 11.2, 12), NZ, "Shipyard & services", 2);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(33.8, 35.2, 0, 2.2, -12, -11.4), PZ, "Outfitter", 2);
        foreach (var x in new[] { 35.9, 45.9 }) Sides(x - 0.95, x + 0.95, 0, 0.46, 8.0, 8.7);   // benches between the columns
        foreach (var x in new[] { 36.6, 47 }) S(x - 0.4, x + 0.4, 0, 2, -11.9, -11.5); S(35.2, 36, 0, 2, 11.5, 11.9); S(45.6, 46.4, 0, 2, 11.5, 11.9);   // notice cases
        foreach (var x in new[] { 39.2, 45.2 }) S(x - 0.06, x + 0.06, 0, 0.95, -10.9, -9.5);   // ropes either side of the contract desk
        foreach (var x in new[] { 30.9, 35.9, 40.9, 45.9 }) Sides(x - 0.95, x + 0.95, GalY, GalY + 0.46, 11.3, 12);

        // ---- clinic: desk, three beds, stores, the scanner
        S(29.1, 31.9, 0, 1.08, -15.3, -14.6); foreach (var z in new[] { -14.1, -16.1, -18.1 }) { S(26.1, 28.3, 0, 0.8, z - 0.5, z + 0.5); S(26, 26.2, 0, 1.1, z - 0.5, z + 0.5); } S(35.08, 35.62, 0, 1.96, -17.8, -16); S(29, 33, 0, 2.2, -19, -18.5); S(33.9, 35.9, 0, 0.46, -13.1, -12.5);
        d.Prop("clinic", Fx.Clinic, Box.Of(33.5, 35.8, 0, 1.3, -17.6, -16.2), NX, "Medical bay", 3);
        // ---- the bar: counter, back bar, stools, tables, booths
        S(39, 48, 0, 1.12, 17, 17.7); S(38.6, 48.4, 0, 2.8, 19.5, 20); for (int i = 0; i < 7; i++) S(39.7 + i * 1.25 - 0.17, 39.7 + i * 1.25 + 0.17, 0, 0.76, 16.33, 16.67);
        foreach (var (x, z) in new[] { (38.4, 14.1), (37.5, 16.6) }) { S(x - 0.36, x + 0.36, 0, 0.76, z - 0.36, z + 0.36); foreach (var (a, b) in new[] { (-0.75, 0.1), (0.2, 0.75) }) S(x + a - 0.17, x + a + 0.17, 0, 0.47, z + b - 0.17, z + b + 0.17); }
        foreach (var x in Booths) { S(x, x + 0.6, 0, 0.46, 12.4, 13.9); S(x, x + 0.12, 0, 1.25, 12.4, 13.9); S(x + 2.1, x + 2.7, 0, 0.46, 12.4, 13.9); S(x + 2.58, x + 2.7, 0, 1.25, 12.4, 13.9); S(x + 0.95, x + 1.75, 0, 0.75, 12.4, 13.7); }
        S(36, 36.55, 0, 1.9, 18.4, 19.4);
        // ---- credit office: one desk, two low chairs, files to the ceiling
        d.Prop("finance", Fx.Finance, Box.Of(56.4, 57.5, GalY, GalY + 1.2, -1.5, 1.5), NX, "Loan officer", 5); foreach (var z in new[] { -1.25, 0.65 }) { S(55, 55.6, GalY, GalY + 0.44, z, z + 0.6); S(55, 55.1, GalY, GalY + 0.85, z, z + 0.6); }
        Sides(53.6, 59.4, GalY, GalY + 2.5, 4.55, 5); S(59.4, 60, GalY, GalY + 2.7, -1.35, 1.35);

        void Npc(int i, double x, double y, double z, D3 f, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), f, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(9, 9.5, 0, -3.1, PX, 0, "Berth clerk"); Npc(10, 15.5, 0, 19.3, NX, 0, "Waiting passenger"); Npc(11, 9.6, 0, 33.4, PX, 0, "Porter"); Npc(12, 15.5, 0, -19.6, NX, 0, "Shipping agent"); Npc(1, 31.6, 0, 3.4, PX, 2, "Off-shift hauler"); Npc(2, 42.8, 0, 18.15, NZ, 4, "Bartender"); Npc(3, 21.4, 0, -1.9, NX, 1, "Security"); Npc(4, 37.3, 0, 13.6, PX, 4, "Drunk"); Npc(5, 58.2, GalY, 0, NX, 5, "Loan officer");
        Npc(6, 35, 0, 3.3, NZ, 2, "Broker"); Npc(7, 39, GalY, 9.3, NZ, 2, "Clerk on a break"); Npc(8, 30.5, 0, -16.1, PZ, 3, "Nurse");

        // ---- outside: a stepped tower on the block the bay is sunk in, its root below, and the ring
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-26, 62, -8, 14.9, -88, 88); Ext(-16, 62, -22, -8, -42, 42); Ext(62, 74, -22, 14.9, -24, 24); foreach (var b in d.Berths) d.Exterior.Add(new(b.Place(Box.Of(-13, 13, 14.9, 15, -15, 17)), "station_hull"));
        Ext(8.5, 15.5, 14.9, 18.4, -80, 80); Ext(27, 65, 14.9, 48, -18, 18); Ext(31, 61, 48, 86, -14, 14); Ext(35.5, 56.5, 86, 118, -9.5, 9.5); Ext(40, 52, 118, 134, -5, 5); Ext(45, 47, 134, 172, -1, 1);
        Ext(2, 46, -50, -22, -22, 22); Ext(9, 39, -92, -50, -14, 14); Ext(16, 32, -122, -92, -7, 7);
        for (int i = 0; i < 48; i++) { double a = Math.Tau * (i + 0.5) / 48, x = 24 + RingR * DMath.Cos(a), z = RingR * DMath.Sin(a), w = 4 + 7.8 * Math.Abs(DMath.Sin(a)), l = 4 + 7.8 * Math.Abs(DMath.Cos(a)); Ext(x - w, x + w, RingY - 5, RingY + 5, z - l, z + l); }
        Ext(24 - RingR, 24 + RingR, RingY - 2, RingY + 2, -2, 2); Ext(22, 26, RingY - 2, RingY + 2, -RingR, RingR);
        return d;
    }
    /// <summary>The docks: stretches of moving floor and where the planters stand, measured out from customs.</summary>
    public static readonly (double a, double b)[] DockBelts = { (9, 33), (42, 66) }; public static readonly double[] DockPlanters = { 5, 32.4, 64.8 };
    public static readonly double[] Cols = { 28.4, 33.4, 38.4, 43.4, 48.4 }, Booths = { 44.2, 47.1 };
    public const int Steps = 24; public const double Tread = 0.28, StairX = 48.4 - Steps * Tread, PostX = 35, DockZ = 80, DockH = 5.2, BeltSpeed = 1.7, RingR = 118, RingY = -36;
}
