namespace ColdBlack.Sim;

/// <summary>The Works: one long hall with the assembly line sunk down its middle and a street of steel deck along each side. Three Kestrels stand on the line, each further along than the last. Three bays open off each street; offices and the mess are at the two ends. art/works.py models it to these sizes.</summary>
public partial class StructureDef
{
    static StructureDef? _works;
    public static StructureDef Works => _works ??= MakeWorks();
    /// <summary>Half the hall's width and length, the line's edge, the end decks' edge, the line's floor, the roof; how high the hulls stand (their own zero) and where along the hall.</summary>
    public const double WkX = 17, WkZ = 54, WkPit = 11, WkEnd = 47, WkLow = -5, WkRoof = 16, WkHull = -2.1; public static readonly double[] WkLine = { -34.4, -1.4, 31.6 };
    public const int WkSteps = 18; public const double WkBridge = 18.5;
    /// <summary>Robot welders beside the middle hull.</summary>
    public static readonly (double x, double z)[] WkRobots = { (-5.6, -8.6), (-5.6, -3.8), (-5.6, 1.0), (5.6, -8.6), (5.6, -3.8), (5.6, 1.0) };
    static StructureDef MakeWorks()
    {
        const double X = WkX, Z = WkZ, P = WkPit, E = WkEnd, L = WkLow, Y = WkHull; var d = new StructureDef { Id = "works", Gravity = true, Air = true, Envelope = Box.Of(-45.8, 45.8, L - 0.2, WkRoof + 0.2, -66.6, 64.6), Clinic = new(-8, 0.05, 59), ClinicYaw = 0 };
        d.Room("Assembly hall", -X, X, L, WkRoof, -Z, Z); d.Room("Mess", -16.6, -2, 0, 3.6, -66.4, -Z - 0.4); d.Room("Drawing office", 2, 16.6, 0, 3.6, -66.4, -Z - 0.4); d.Room("Sick bay", -16.6, -4, 0, 3.2, Z + 0.4, 64.4); d.Room("Credit office", 4, 16.6, 0, 3.2, Z + 0.4, 64.4);
        d.Doors.Add(new("Mess", 0, 1, Box.Of(-15, -13, 0, 2.5, -Z - 0.4, -Z), true)); d.Doors.Add(new("Drawing office", 0, 2, Box.Of(13, 15, 0, 2.5, -Z - 0.4, -Z), true)); d.Doors.Add(new("Sick bay", 0, 3, Box.Of(-15, -13, 0, 2.5, Z, Z + 0.4), true)); d.Doors.Add(new("Credit office", 0, 4, Box.Of(13, 15, 0, 2.5, Z, Z + 0.4), true));
        foreach (var s in new[] { -1, 1 }) foreach (var z in new[] { -37.0, 0, 37 }) d.AddBay(new(s * (X + 16.4), 0, z), s < 0 ? 0 : 2, 0);
        var view = new[] { Box.Of(3.5, 11.5, 0.95, 3.1, -Z - 0.4, -Z), Box.Of(-11.5, -3.5, 0.95, 3.1, -Z - 0.4, -Z) }; d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(view).Concat(d.BayCuts()).ToList(), "station"); d.FitBays(); foreach (var v in view) d.Glass.Add(new(Box.Of(v.Min.X, v.Max.X, v.Min.Y, v.Max.Y, -Z - 0.26, -Z - 0.14), "glass"));
        void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(Math.Min(x0, x1), Math.Max(x0, x1), y0, y1, Math.Min(z0, z1), Math.Max(z0, z1)), m));
        // ---- the streets, the end decks, two bridges over the line; rails along every edge
        const double R = 1.1, t = 0.08, B = WkBridge, st0 = 8.9, st1 = 10.5;
        foreach (var s in new[] { -1, 1 })
        {
            S(s * P, s * X, -0.3, 0, -Z, Z, "deck"); S(-P, P, -0.3, 0, s * E, s * Z, "deck"); S(-P, P, -0.3, 0, s * B - 1.5, s * B + 1.5, "deck");
            foreach (var (a, b) in new[] { (-E, -B - 1.5), (-B + 1.5, B - 1.5), (B + 1.5, E) }) S(s * P, s * (P - t), 0, R, a, b); foreach (var q in new[] { -1, 1 }) { double z = s * B + q * 1.5; S(-P, P, 0, R, z - (q > 0 ? t : 0), z + (q < 0 ? t : 0)); }
            S(-s * P, s * st0, 0, R, s * E, s * (E - t)); S(s * st1, s * P, 0, R, s * E, s * (E - t));
            for (int i = 0; i < WkSteps; i++) { double z = E - i * 0.28, y = L * (i + 1) / WkSteps; S(s * st0, s * st1, y - 0.1, y, s * z, s * (z - 0.28), "stair"); foreach (var x in new[] { st0 - t, st1 }) S(s * x, s * (x + t), y, y + 1.2, s * z, s * (z - 0.28)); }
        }
        // ---- the line: hulls on their cradles, robots, what waits to go into them
        for (int k = 0; k < 3; k++)
        {
            double c = WkLine[k]; foreach (var z in new[] { -4.5, 1.5, 7.5 }) foreach (var x in new[] { -2.0, 2.0 }) S(x - 0.25, x + 0.25, L, Y - 0.5, c + z - 0.25, c + z + 0.25);
            S(-2.95, 2.95, Y - 0.55, Y + 2.95, c - (k == 0 ? 6.7 : 9.95), c + 12.6); if (k == 2) S(-5.4, 5.4, Y + 0.1, Y + 2.1, c + 4.6, c + 13);
        }
        foreach (var s in new[] { -1, 1 }) foreach (var z in WkPosts) S(s * 11.0, s * 11.4, L, 8.4, z - 0.2, z + 0.2); foreach (var z in WkHoops) foreach (var s in new[] { -1, 1 }) S(s * 5.92, s * 6.08, L, 1.4, WkLine[2] + z - 0.08, WkLine[2] + z + 0.08);
        foreach (var (x, z) in WkRobots) S(x - 0.6, x + 0.6, L, L + 1.9, z - 0.6, z + 0.6);
        S(-10, -7.8, L, L + 2.1, -39, -31); S(7.4, 9.6, L, L + 2.0, -42.6, -38.4); S(7.4, 9.6, L, L + 2.0, -34.6, -30.4); S(-9.8, -7.6, L, L + 1.5, 24, 29); S(-9.8, -7.6, L, L + 1.1, 33, 36); S(7.6, 9.8, L, L + 1.3, 24, 28); S(-10.8, -9.9, L, L + 1.1, -9, -7); S(9.9, 10.8, L, L + 1.1, 3, 5); S(-10.8, -9.9, L, L + 1.1, 9, 11);
        foreach (var z in new[] { -52.0, 52 }) S(-2.2, 2.2, 0, 0.46, z - 0.3, z + 0.3);   // benches on the end decks
        // ---- counters, on the walls between the bays; lockers, machines and benches opposite
        d.Prop("market", Fx.Market, Box.Of(-X, -X + 0.9, 0, 2.6, 21.4, 24.8), PX, "Commodity market", 0); d.Prop("board", Fx.Board, Box.Of(-X, -X + 0.9, 0, 2.6, 12.2, 15.6), PX, "Contract board", 0); d.Prop("yard", Fx.Shipyard, Box.Of(X - 0.9, X, 0, 2.6, -24.8, -21.4), NX, "Shipyard & services", 0); d.Prop("berths", Fx.Berths, Box.Of(X - 0.9, X, 0, 2.6, -15.6, -12.2), NX, "Berth desk", 0);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(-X, -X + 0.6, 0, 2.2, 8, 9.4), PX, "Outfitter", 0);
        S(-X, -X + 0.6, 0, 2.0, -25, -20.2); S(-X, -X + 0.6, 0, 0.46, -17.4, -14.6); S(-X, -X + 0.8, 0, 2.0, -13.4, -11.2); S(X - 0.6, X, 0, 0.46, 12.4, 15.2); S(X - 0.8, X, 0, 2.0, 16.6, 18.8); S(X - 0.6, X, 0, 1.0, 20.4, 24.6);
        // ---- the mess: three long tables, the counter, the hatch
        foreach (var x in WkTables) { S(x - 0.42, x + 0.42, 0, 0.76, -61.4, -57.2); foreach (var q in new[] { -0.78, 0.78 }) S(x + q - 0.16, x + q + 0.16, 0, 0.45, -61.4, -57.2); } S(-14.6, -5, 0, 1.06, -64.6, -63.9); S(-15, -4.6, 0, 1.0, -66.4, -65.9); S(-2.7, -2, 0, 2.0, -64, -62.6);
        // ---- the drawing office: boards, a model hull on a plinth, plan chests
        foreach (var x in WkBoards) S(x - 0.9, x + 0.9, 0, 1.15, -63.4, -62.4); S(7, 10.6, 0, 1.25, -60.2, -58.2); S(2.6, 16, 0, 1.0, -66.4, -65.6); S(16, 16.6, 0, 2.3, -64, -58);
        // ---- sick bay
        foreach (var x in new[] { -12.2, -9.4 }) S(x - 0.5, x + 0.5, 0, 0.75, 62.2, 64.4); d.Prop("clinic", Fx.Clinic, Box.Of(-5.2, -4, 0, 1.4, 56.6, 59.2), NX, "Medical bay", 3); S(-7.4, -4.2, 0, 2.1, 63.8, 64.4); S(-11.6, -8.4, 0, 1.0, Z + 0.4, Z + 1.0);
        // ---- credit office
        d.Prop("finance", Fx.Finance, Box.Of(8, 11, 0, 1.2, 59.4, 60.3), NZ, "Loan officer", 4); S(4, 16.6, 0, 2.3, 63.8, 64.4); foreach (var x in new[] { 8.2, 10.2 }) S(x, x + 0.6, 0, 0.46, 57.4, 58.0); S(4, 4.6, 0, 0.46, 55.6, 58.6);

        void Npc(int i, double x, double y, double z, D3 face, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), face, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(1, -12.2, 0, 9.6, PX, 0, "Line foreman"); Npc(2, -9.6, 0, -65.05, PZ, 1, "Cook"); Npc(3, 16.4, 0, -27, NX, 0, "Security"); Npc(4, 7.4, L, -1.4, NX, 0, "Fitter"); Npc(5, 9.5, 0, 61.4, NZ, 4, "Loan officer");
        Npc(6, -6.6, L, -25.8, PX, 0, "Plater"); Npc(7, 12.1, 0, 24.5, NX, 0, "Buyer with a clipboard"); Npc(8, -7.2, 0, 61, NX, 3, "Medic"); Npc(9, 16.2, 0, -11.2, NX, 0, "Berth clerk"); Npc(10, 12.4, 0, -61.2, NZ, 2, "Draughtsman"); Npc(11, 8.3, L, 33.4, NX, 0, "Painter");

        // ---- outside: the hall with a saw-toothed roof, the bays standing off it on trusses, a slipway with something far bigger on it
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-X - 0.8, X + 0.8, -10, 20, -Z - 0.8, Z + 0.8); foreach (var s in new[] { -1, 1 }) foreach (var z in new[] { -37, 0, 37 }) Ext(Math.Min(s * 17.4, s * 50.6), Math.Max(s * 17.4, s * 50.6), -8, 14.9, z - 17.4, z + 17.4); Ext(-X, X, -8, 8, -68, -Z); Ext(-X, X, -8, 8, Z, 66); foreach (var b in d.Berths) d.Exterior.Add(new(b.Place(Box.Of(-13, 13, 14.9, 15, -15, 17)), "station_hull"));
        Ext(-11, 11, -12, 12, 80, 150); foreach (var s in new[] { -1, 1 }) { Ext(s < 0 ? -19 : 15, s < 0 ? -15 : 19, -18, 22, 66, 156); } Ext(-19, 19, 20, 24, 104, 112); Ext(-15, 15, -18, -14, 66, 156); Ext(-5, 5, -40, -10, -20, 20);
        return d;
    }
    /// <summary>Columns that carry the crane rails; hoops of light round the finished hull.</summary>
    public static readonly double[] WkPosts = { -41, -32.5, -23.5, -13.5, -4.5, 4.5, 13.5, 23.5, 32.5, 41 }, WkHoops = { -9, -4.5, 0, 14 };
    public static readonly double[] WkTables = { -11.6, -8.2, -4.8 }, WkBoards = { 4, 7.4, 10.8 };
}
