namespace ColdBlack.Sim;

/// <summary>The Gardens: four glass-roofed halls in a ring, each growing something else, round a court with a pool and one great tree. Six bays open off the outside of the ring; the rooms are in the middle, between the halls and the court. art/gardens.py models it to these sizes.</summary>
public partial class StructureDef
{
    static StructureDef? _gardens;
    public static StructureDef Gardens => _gardens ??= MakeGardens();
    /// <summary>Outside of the ring across and along; its inside likewise; the court's half width; the height of the halls, the court and the court's gallery.</summary>
    public const double GaX = 22, GaZ = 33.4, GaIx = 12.4, GaIz = 23.8, GaC = 12, GaH = 7.6, GaDome = 17, GaGal = 4.6, GaRail = 9.8;
    /// <summary>Where the beds run along the long halls.</summary>
    public static readonly (double a, double b)[] GaBeds = { (-31.2, -18.4), (-15.2, -2.6), (2.6, 15.2), (18.4, 31.2) };
    static StructureDef MakeGardens()
    {
        const double X = GaX, Z = GaZ, I = GaIx, J = GaIz, C = GaC, G = GaGal, R = GaRail; var d = new StructureDef { Id = "gardens", Gravity = true, Air = true, Envelope = Box.Of(-50.6, 50.6, -0.2, GaDome + 0.2, -62, 62), Clinic = new(4, 0.05, -18), ClinicYaw = Math.PI };
        d.Room("West hall, grain", -X, -I, 0, GaH, -Z, Z); d.Room("North hall, rice", -C, C, 0, GaH, -Z, -J); d.Room("East hall, vines", I, X, 0, GaH, -Z, Z); d.Room("South hall, nursery", -C, C, 0, GaH, J, Z); d.Room("Court", -C, C, 0, GaDome, -C, C);
        d.Room("Seed library", -C, -0.2, 0, 3.8, -J + 0.4, -C - 0.4); d.Room("Infirmary", 0.2, C, 0, 3.4, -J + 0.4, -C - 0.4); d.Room("Tea house", -C, -0.2, 0, 3.4, C + 0.4, J - 0.4); d.Room("Credit office", 0.2, C, 0, 3.4, C + 0.4, J - 0.4);
        void D(string n, int a, int b, double x0, double x1, double h, double z0, double z1) => d.Doors.Add(new(n, a, b, Box.Of(x0, x1, 0, h, z0, z1), true));
        foreach (var (s, r, q) in new[] { (-1, 0, 0), (1, 2, 0) }) { double a = Math.Min(s * C, s * I), b = Math.Max(s * C, s * I); D("Arch", r, 1, a, b, 4.6, -32.4, -24.8); D("Arch", r, 3, a, b, 4.6, 24.8, 32.4); D("Court", r, 4, a, b, 3.2, -1.6, 1.6); }
        D("Seed library", 1, 5, -7, -5, 2.5, -J, -J + 0.4); D("Infirmary", 1, 6, 5, 7, 2.5, -J, -J + 0.4); D("Tea house", 3, 7, -7, -5, 2.5, J - 0.4, J); D("Credit office", 3, 8, 5, 7, 2.5, J - 0.4, J);
        D("Seed library", 4, 5, -7, -5, 2.5, -C - 0.4, -C); D("Tea house", 4, 7, -7, -5, 2.5, C, C + 0.4);
        foreach (var z in new[] { -16.2, 16.2 }) d.AddBay(new(-X - 16.4, 0, z), 0, 0); foreach (var z in new[] { -16.2, 16.2 }) d.AddBay(new(X + 16.4, 0, z), 2, 2); d.AddBay(new(0, 0, -Z - 16.4), 3, 1); d.AddBay(new(0, 0, Z + 16.4), 1, 3);
        d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(d.BayCuts()).ToList(), "station"); d.FitBays();
        void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(Math.Min(x0, x1), Math.Max(x0, x1), y0, y1, Math.Min(z0, z1), Math.Max(z0, z1)), m));
        // ---- the long halls: beds down the middle, a path each side; grain to the west, vines on trellis to the east
        foreach (var s in new[] { -1, 1 }) foreach (var (a, b) in GaBeds) { S(s * 17.4, s * 14.8, 0, 0.7, a, b); if (s > 0) foreach (var x in new[] { 15.4, 16.8 }) S(x - 0.3, x + 0.3, 0.7, 2.6, a + 0.3, b - 0.3); }
        // ---- rice in shallow water to the north, seedlings in racks to the south
        foreach (var q in new[] { -1, 1 }) { S(q * 2.6, q * 10.8, 0, 0.5, -29.2, -26.4); S(q * 2.6, q * 10.8, 0, 2.3, 26.6, 28.0); S(q * 2.6, q * 10.8, 0, 2.3, 28.6, 29.6); }
        // ---- counters
        d.Prop("board", Fx.Board, Box.Of(-I - 0.8, -I, 0, 2.6, 6.2, 9.6), NX, "Contract board", 0); d.Prop("yard", Fx.Shipyard, Box.Of(I, I + 0.8, 0, 2.6, -9.6, -6.2), PX, "Shipyard & services", 2); d.Prop("berths", Fx.Berths, Box.Of(-1.7, 1.7, 0, 2.6, -J - 0.8, -J), NZ, "Berth desk", 1);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(-I - 0.6, -I, 0, 2.2, 2.6, 4), NX, "Outfitter", 0);
        foreach (var (x, z) in new[] { (-I - 0.6, -6.5), (-I - 0.6, 20.2), (-I - 0.6, -20.2), (I, 6.0), (I, 20.2), (I, -20.2) }) S(x, x + 0.6, 0, 0.46, z - 1.2, z + 1.2);   // benches along the inside walls
        S(-1.7, 1.7, 0, 1.0, J, J + 0.9);   // a potting bench
        // ---- the court: the pool with the tree on its island, planted corners, a gallery round the walls and its stair
        S(-5.2, 5.2, 0, 1, -2.15, 2.15); S(-2.15, 2.15, 0, 1, -5.2, 5.2); S(-3.7, 3.7, 0, 1, -3.7, 3.7); S(-4.5, 4.5, 0, 1, -2.95, 2.95); S(-2.95, 2.95, 0, 1, -4.5, 4.5); S(-0.75, 0.75, 1, 6.5, -0.75, 0.75);
        S(-C, C, G - 0.3, G, -C, -R, "deck"); S(-C, C, G - 0.3, G, R, C, "deck"); S(-C, -R, G - 0.3, G, -R, R, "deck"); S(R, C, G - 0.3, G, -R, R, "deck");
        const double h = 1.1, t = 0.08; S(-R, R, G, G + h, -R, -R + t); S(-R, -R + t, G, G + h, -R, R); S(R - t, R, G, G + h, -R, R); S(-R, GaStair1, G, G + h, R - t, R); S(GaLand, R, G, G + h, R - t, R);
        for (int i = 0; i < GaSteps; i++) { double x = GaStair0 + i * 0.28, y = G * (i + 1) / GaSteps; S(x, x + 0.28, y - 0.1, y, 8.2, R, "stair"); S(x, x + 0.28, y, y + 1.1, 8.12, 8.2); S(x, x + 0.28, y, y + 1.1, R, R + t); }
        S(GaStair1, GaLand, G - 0.3, G, 8.2, R, "deck"); S(GaStair1, GaLand, G, G + h, 8.12, 8.2); S(GaLand, GaLand + t, G, G + h, 8.12, R);
        foreach (var a in new[] { -1, 1 }) foreach (var b in new[] { -1, 1 }) { S(a * 9.5, a * 9.9, 0, G - 0.3, b * 9.5, b * 9.9); if (b < 0) S(a * 7.4, a * 9.3, 0, 0.6, b * 6.6, b * 9.3); }   // posts under the gallery's corners, planters
        S(7.4, 9.3, 0, 0.6, 5.2, 7.4); S(-9.3, -7.4, 0, 0.6, 5.2, 7.4);
        // ---- seed library: drawers floor to ceiling, the counter where the crop is sold
        d.Prop("market", Fx.Market, Box.Of(-8, -4, 0, 1.1, -18.2, -17.3), PZ, "Commodity market", 5); S(-C, -C + 0.6, 0, 3, -23, -12.8); S(-0.8, -0.2, 0, 3, -23, -12.8); S(-11, -8.6, 0, 1.0, -21.6, -20.6); S(-4.1, -2.6, 0, 0.8, -19.6, -18.3); S(-11, -9.5, 0, 0.8, -15.5, -14.8);
        // ---- infirmary: two couches among the herbs, the press
        foreach (var z in new[] { -20.6, -17.6 }) S(9.6, 11.8, 0, 0.75, z - 0.5, z + 0.5); S(0.2, 0.8, 0, 2.3, -22.4, -18.6); S(3, 9, 0, 0.95, -13.2, -12.4); d.Prop("clinic", Fx.Clinic, Box.Of(0.3, 1.5, 0, 1.4, -16.8, -14.4), PX, "Medical bay", 6);
        // ---- tea house: low tables on a raised floor of planks, the counter
        S(-11, -7.6, 0, 1.05, 19.6, 20.3); S(-C, -7.2, 0, 2.6, 22.6, 23.4); foreach (var (x, z) in GaTea) { S(x - 0.45, x + 0.45, 0, 0.5, z - 0.45, z + 0.45); foreach (var q in new[] { -1, 1 }) S(x - 0.28, x + 0.28, 0, 0.32, z + q * 0.95 - 0.26, z + q * 0.95 + 0.26); }
        // ---- credit office
        d.Prop("finance", Fx.Finance, Box.Of(6.8, 9.2, 0, 1.2, 16, 17), PZ, "Loan officer", 8); S(0.2, 0.8, 0, 2.4, 13, 19); foreach (var x in new[] { 6.6, 8.8 }) S(x, x + 0.6, 0, 0.46, 18.3, 18.9); S(11.2, C, 0, 2.4, 13, 22);

        void Npc(int i, double x, double y, double z, D3 face, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), face, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(1, -18.3, 0, 12.4, PX, 0, "Grower"); Npc(2, -9.4, 0, 20.9, NZ, 7, "Tea keeper"); Npc(3, -13.4, 0, -3.4, NX, 0, "Security"); Npc(4, 6.6, 0, -7.0, NX, 4, "Man asleep on his feet"); Npc(5, 8, 0, 15.2, PZ, 8, "Loan officer");
        Npc(6, -6, 0, -19.2, PZ, 5, "Seed keeper"); Npc(7, 18.3, 0, 22.8, NX, 2, "Picker"); Npc(8, 6.6, 0, -19.4, PX, 6, "Herbalist"); Npc(9, 2.7, 0, -24.15, NZ, 1, "Berth clerk"); Npc(10, -8.2, 0, 24.2, PZ, 3, "Nurseryman"); Npc(11, -10.9, G, -4, PX, 4, "Visitor");

        // ---- outside: the bays like petals round the glass ring, a dome over the court, mirrors spread below to catch the sun
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-54, -X - 0.4, -8, 14.9, -Z, Z); Ext(X + 0.4, 54, -8, 14.9, -Z, Z); Ext(-18, 18, -8, 14.9, -65, -Z - 0.4); Ext(-18, 18, -8, 14.9, Z + 0.4, 65); Ext(-X - 0.4, X + 0.4, -14, 10.5, -Z - 0.4, Z + 0.4); Ext(-11, 11, 10.5, 21, -11, 11); Ext(-6, 6, 21, 25.5, -6, 6); foreach (var b in d.Berths) d.Exterior.Add(new(b.Place(Box.Of(-13, 13, 14.9, 15, -15, 17)), "station_hull"));
        Ext(-9, 9, -62, -14, -9, 9); for (int k = 0; k < 8; k++) { double a = Math.Tau * (k + 0.5) / 8; for (int j = 0; j < 5; j++) { double r = 34 + j * 22, y = -50 + j * 5.5, w = 11 + j * 1.6; Ext(DMath.Cos(a) * r - w, DMath.Cos(a) * r + w, y - 4, y + 4, DMath.Sin(a) * r - w, DMath.Sin(a) * r + w); } }
        return d;
    }
    public const int GaSteps = 23; public const double GaStair0 = -2.4, GaStair1 = GaStair0 + GaSteps * 0.28, GaLand = GaStair1 + 1.6;
    public static readonly (double x, double z)[] GaTea = { (-2.6, 14.6), (-2.6, 18), (-2.6, 21.4), (-9.6, 14.6), (-10.4, 17.5) };
}
