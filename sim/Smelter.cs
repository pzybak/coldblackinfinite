namespace ColdBlack.Sim;

/// <summary>The Smelter: one tall hall with the furnace standing in a pit in the middle. A ring of catwalk at deck level joins four bays, one to a side; bridges cross the pit to the hearth; stairs go down to the casting floor and up to the charging deck. art/smelter.py models it to these sizes.</summary>
public partial class StructureDef
{
    static StructureDef? _smelter;
    public static StructureDef Smelter => _smelter ??= MakeSmelter();
    /// <summary>Half the hall's width, the pit's edge, the hearth platform's edge, half the furnace; the casting floor, the charging deck and the roof.</summary>
    public const double SmH = 21, SmPit = 15, SmHearth = 8.6, SmVat = 5.4, SmLow = -6, SmTop = 5.5, SmRoof = 20;
    static StructureDef MakeSmelter()
    {
        const double H = SmH, P = SmPit, Q = SmHearth, V = SmVat, L = SmLow, U = SmTop; var d = new StructureDef { Id = "smelter", Gravity = true, Air = true, Envelope = Box.Of(-49.8, 49.8, L - 0.2, SmRoof + 0.2, -49.8, 49.8), Clinic = new(-24, 0.05, 21.4), ClinicYaw = Math.PI };
        d.Room("Furnace hall", -H, H, L, SmRoof, -H, H);
        d.Room("Canteen", H + 0.4, 35.4, 0, 3.4, 16.8, 26.8); d.Room("Burns ward", -31.4, -H - 0.4, 0, 3.2, 16.8, 25.8); d.Room("Credit office", -31.4, -H - 0.4, 0, 3.0, -25, -16.8); d.Room("Wash house", H + 0.4, 35.4, 0, 4.6, -26.8, -16.8);
        d.Doors.Add(new("Canteen", 0, 1, Box.Of(H, H + 0.4, 0, 2.5, 17.4, 19.4), true)); d.Doors.Add(new("Burns ward", 0, 2, Box.Of(-H - 0.4, -H, 0, 2.5, 17.4, 19.4), true)); d.Doors.Add(new("Credit office", 0, 3, Box.Of(-H - 0.4, -H, 0, 2.5, -19.4, -17.4), true)); d.Doors.Add(new("Wash house", 0, 4, Box.Of(H, H + 0.4, 0, 2.5, -19.4, -17.4), true));
        const double off = H + 16.4; d.AddBay(new(-off, 0, 0), 0, 0); d.AddBay(new(0, 0, -off), 3, 0); d.AddBay(new(off, 0, 0), 2, 0); d.AddBay(new(0, 0, off), 1, 0);
        d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(d.BayCuts()).ToList(), "station"); d.FitBays();
        void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), m));
        void Four(double x0, double x1, double y0, double y1, double z0, double z1) { foreach (var a in new[] { -1, 1 }) foreach (var b in new[] { -1, 1 }) S(Math.Min(a * x0, a * x1), Math.Max(a * x0, a * x1), y0, y1, Math.Min(b * z0, b * z1), Math.Max(b * z0, b * z1)); }   // the same in each corner
        // ---- decks: the ring, the hearth platform round the furnace, four bridges, the charging deck above
        S(-H, H, -0.3, 0, P, H, "deck"); S(-H, H, -0.3, 0, -H, -P, "deck"); S(P, H, -0.3, 0, -P, P, "deck"); S(-H, -P, -0.3, 0, -P, P, "deck");
        S(-Q, Q, -0.3, 0, -Q, Q, "deck"); foreach (var s in new[] { -1, 1 }) { S(-1.5, 1.5, -0.3, 0, Math.Min(s * Q, s * P), Math.Max(s * Q, s * P), "deck"); S(Math.Min(s * Q, s * P), Math.Max(s * Q, s * P), -0.3, 0, -1.5, 1.5, "deck"); }
        S(-Q, Q, U - 0.25, U, V, Q, "deck"); S(-Q, Q, U - 0.25, U, -Q, -V, "deck"); S(V, Q, U - 0.25, U, -V, V, "deck"); S(-Q, -V, U - 0.25, U, -V, V, "deck");
        // ---- the furnace, from the casting floor to the roof: eight-sided, then the hood and its duct
        const double f = 0.4142; S(-V, V, L, 13.6, -V * f, V * f); S(-V * f, V * f, L, 13.6, -V, V); S(-V * 0.72, V * 0.72, L, 13.6, -V * 0.72, V * 0.72); S(-3.4, 3.4, 13.6, SmRoof, -3.4, 3.4);
        // ---- rails: 1.1 m, open at the bridges and the stairs
        const double R = 1.1, t = 0.08; foreach (var s in new[] { -1, 1 })
        {
            double a = s * P, b = s * (P + t), lo = Math.Min(a, b), hi = Math.Max(a, b); void RingZ(double x0, double x1) => S(x0, x1, 0, R, lo, hi); void RingX(double z0, double z1) => S(lo, hi, 0, R, z0, z1);
            if (s > 0) { RingZ(-P, -1.5); RingZ(1.5, 13.2); RingZ(14.8, P); } else { RingZ(1.5, P); RingZ(-13.2, -1.5); RingZ(-P, -14.8); } RingX(-P, -1.5); RingX(1.5, P);   // the pit's edge
            foreach (var q in new[] { -1, 1 }) { double w0 = Math.Min(q * 1.5, q * 1.42), w1 = Math.Max(q * 1.5, q * 1.42), l0 = Math.Min(s * Q, s * P), l1 = Math.Max(s * Q, s * P); S(w0, w1, 0, R, l0, l1); S(l0, l1, 0, R, w0, w1); }   // the bridges
            double e0 = Math.Min(s * Q, s * (Q - t)), e1 = Math.Max(s * Q, s * (Q - t)); if (s > 0) { S(1.5, 7.2, 0, R, e0, e1); S(-Q, -1.5, 0, R, e0, e1); S(e0, e1, 0, R, 1.5, 7.2); S(e0, e1, 0, R, -Q, -1.5); } else { S(1.5, Q, 0, R, e0, e1); S(-Q, -1.5, 0, R, e0, e1); S(e0, e1, 0, R, 1.5, Q); S(e0, e1, 0, R, -Q, -1.5); }   // the hearth
            if (s > 0) { S(-Q, 0.3, U, U + R, e0, e1); S(UpEnd, Q, U, U + R, e0, e1); } else S(-Q, Q, U, U + R, e0, e1); S(e0, e1, U, U + R, -Q, Q);   // the charging deck
        }
        // ---- stairs down to the casting floor, in two corners of the pit
        for (int i = 0; i < SmSteps; i++) { double z = P - i * SmTread, y = -(i + 1) * -L / SmSteps; S(13.2, 14.8, y - 0.1, y, z - SmTread, z, "stair"); S(-14.8, -13.2, y - 0.1, y, -z, -z + SmTread, "stair"); foreach (var x in new[] { 13.12, 14.8 }) { S(x, x + 0.08, y, y + 1.2, z - SmTread, z); S(-x - 0.08, -x, y, y + 1.2, -z, -z + SmTread); } }
        // ---- the stair up to the charging deck, hung off the corner of the hearth platform
        S(Q, 10, -0.3, 0, 7.2, 9.95, "deck"); S(7.2, Q, -0.3, 0, Q, 9.95, "deck"); S(Q, 10, 0, R, 7.2, 7.28); S(9.92, 10, 0, R, 7.2, 9.95); S(Q, 10, 0, R, 9.95, 10.03);
        for (int i = 0; i < UpSteps; i++) { double x = Q - i * SmTread, y = U * (i + 1) / UpSteps; S(x - SmTread, x, y - 0.1, y, Q + 0.05, 9.95, "stair"); S(x - SmTread, x, y, y + 1.2, 9.95, 10.03); if (x < 7.2) S(x - SmTread, x, Math.Max(R, y), y + 1.2, Q - 0.03, Q + 0.05); }
        S(0.3, UpEnd, U - 0.25, U, Q, 9.95, "deck"); S(0.3, UpEnd, U, U + R, 9.95, 10.03); S(0.22, 0.3, U, U + R, Q, 10.03);
        // ---- columns: under the pit's edge, and against the walls all the way up
        Four(P - 0.1, P + 0.5, L, -0.3, P - 0.1, P + 0.5); Four(P + 0.05, P + 0.45, L, -0.3, 4.8, 5.2); Four(4.8, 5.2, L, -0.3, P + 0.05, P + 0.45); Four(H - 0.5, H, L, SmRoof, 16.05, 16.65); Four(16.05, 16.65, L, SmRoof, H - 0.5, H); Four(H - 0.7, H, L, SmRoof, H - 0.7, H); Four(9.9, 10.5, L, -0.3, H - 0.5, H); Four(H - 0.5, H, L, -0.3, 9.9, 10.5);
        // ---- counters, one in each corner of the ring
        d.Prop("market", Fx.Market, Box.Of(16.8, 20.2, 0, 2.8, H - 0.9, H), NZ, "Commodity market", 0); d.Prop("board", Fx.Board, Box.Of(-20.2, -16.8, 0, 2.8, H - 0.9, H), NZ, "Contract board", 0);
        d.Prop("yard", Fx.Shipyard, Box.Of(16.8, 20.2, 0, 2.8, -H, -H + 0.9), PZ, "Shipyard & services", 0); d.Prop("berths", Fx.Berths, Box.Of(-20.2, -16.8, 0, 2.8, -H, -H + 0.9), PZ, "Berth desk", 0);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(14.2, 15.6, 0, 2.2, -H, -H + 0.6), PZ, "Outfitter", 0);
        foreach (var (x, z) in new[] { (11.2, 20.3), (-11.2, 20.3), (11.2, -20.3), (-11.2, -20.3) }) { S(x - 1.1, x + 1.1, 0, 0.46, Math.Min(z, z + Math.Sign(z) * 0.7), Math.Max(z, z + Math.Sign(z) * 0.7)); S(Math.Min(z, z + Math.Sign(z) * 0.7), Math.Max(z, z + Math.Sign(z) * 0.7), 0, 0.46, x - 1.1, x + 1.1); }   // benches against the bay walls
        // ---- the casting floor: the spout and its runner, a line of moulds, the slag trench, ingots, pumps
        S(-0.5, 0.5, L, L + 1.5, V, 10.9); S(MouldX0, MouldX1, L, L + 0.95, 11, 12.8); d.Hot.Add(Box.Of(-0.4, 0.4, L + 1.2, L + 2.2, V, 11)); d.Hot.Add(Box.Of(MouldX0, MouldX1, L + 0.7, L + 1.6, 11.1, 12.7));
        d.Hot.Add(Box.Of(-6, 6, L - 0.1, L + 0.5, -12.4, -10.4)); foreach (var z in new[] { -12.6, -10.4 }) S(-6.2, 6.2, L, L + 0.5, z, z + 0.2); foreach (var x in new[] { -6.2, 6.0 }) S(x, x + 0.2, L, L + 0.5, -12.4, -10.4);
        foreach (var b in SmIngots) S(b.Min.X, b.Max.X, L, L + b.Max.Y, b.Min.Z, b.Max.Z); foreach (var z in SmPumps) { S(-20.2, -17.4, L, L + 1.9, z - 1.1, z + 1.1); }
        S(10.4, 12.4, L, L + 2.3, -5, -1.5);   // the casting pulpit
        // ---- canteen: a hatch and a hot counter, three long tables, the urn
        S(24, 33, 0, 1.06, 24.2, 24.9); S(23.6, 33.4, 0, 3.4, 26.3, 26.8); foreach (var x in new[] { 24.6, 28.4, 32.2 }) { S(x - 0.42, x + 0.42, 0, 0.76, 18.2, 21.8); foreach (var q in new[] { -1, 1 }) S(x + q * 0.78 - 0.16, x + q * 0.78 + 0.16, 0, 0.45, 18.2, 21.8); }
        S(34.7, 35.4, 0, 2, 22.4, 23.8);
        // ---- burns ward: two beds, a cold bath, the scanner
        foreach (var x in new[] { -25.2, -27.8 }) S(x - 0.5, x + 0.5, 0, 0.8, 23.6, 25.8); S(-31.4, -30.2, 0, 0.75, 19.4, 22); S(-24.1, -21.5, 0, 2.2, 25.3, 25.8);
        d.Prop("clinic", Fx.Clinic, Box.Of(-31.3, -29.1, 0, 1.3, 23.6, 25), PX, "Medical bay", 2); S(-30.6, -28.2, 0, 1.05, 17, 17.7);
        // ---- credit office: a grille between you and the money
        d.Prop("finance", Fx.Finance, Box.Of(-27.4, -26.4, 0, 2.6, -22, -19.8), PX, "Loan officer", 3); S(-27.2, -26.6, 0, 3, -25, -22); S(-27.2, -26.6, 0, 3, -19.8, -16.8); S(-31.4, -30.8, 0, 2.2, -24.6, -17.2); S(-24.6, -22, 0, 0.46, -25, -24.4);
        // ---- wash house: benches under hoisted clothes, a row of showers
        foreach (var z in new[] { -20.2, -23.4 }) S(23.2, 31.6, 0, 0.46, z - 0.35, z + 0.35); for (int i = 0; i < 5; i++) S(33.8, 35.4, 0, 2.2, -26.8 + i * 2.2, -26.68 + i * 2.2); S(22.4, 32.4, 0, 1.0, -26.8, -26.2); S(26.5, 32.5, 0, 1.95, -17.35, -16.8);

        void Npc(int i, double x, double y, double z, D3 face, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), face, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(1, 6.2, 0, -7.2, NX, 0, "Furnace hand"); Npc(2, 28.5, 0, 25.6, NZ, 1, "Cook"); Npc(3, -15.8, 0, -11.6, NX, 0, "Security"); Npc(4, 33.4, 0, 19.6, NX, 1, "Drunk"); Npc(5, -29.4, 0, -20.9, PX, 3, "Loan officer"); Npc(6, 16.2, 0, 8.8, PX, 0, "Ore buyer");
        Npc(7, -7.4, L, 10.2, PZ, 0, "Caster"); Npc(8, -26.5, 0, 21.4, PZ, 2, "Nurse"); Npc(9, -15.6, 0, -20.5, PZ, 0, "Berth clerk"); Npc(10, 24.4, 0, -25.2, PZ, 4, "Furnace hand, off shift"); Npc(11, -8.1, U, 3, PX, 0, "Charger");

        // ---- outside: a cross of bays, the hall standing out of the middle with a chimney at each corner, ore silos hanging below
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-54, 54, -9, 14.9, -19, 19); Ext(-19, 19, -9, 14.9, -54, 54); Ext(-37, 37, -9, 8, -29, 29); Ext(-23, 23, 8, 23, -23, 23); foreach (var b in d.Berths) d.Exterior.Add(new(b.Place(Box.Of(-13, 13, 14.9, 15, -15, 17)), "station_hull"));
        foreach (var x in new[] { -1, 1 }) foreach (var z in new[] { -1, 1 }) { Ext(x * SmStack - 3.2, x * SmStack + 3.2, 8, 92, z * SmStack - 3.2, z * SmStack + 3.2); Ext(x * 18 - 9, x * 18 + 9, -44, -9, z * 18 - 9, z * 18 + 9); }
        Ext(-5, 5, -70, -9, -5, 5); Ext(-112, -54, -14, -2, -4, 4); Ext(-130, -108, -26, 6, -14, 14); Ext(54, 118, -10, -4, -22, 22);
        return d;
    }
    public const int SmSteps = 24, UpSteps = 24; public const double SmTread = 0.28, UpEnd = SmHearth - UpSteps * SmTread + 0.001, MouldX0 = -12.5, MouldX1 = 10.5, SmStack = 26;
    /// <summary>Finished metal stacked on the casting floor, as high as Max.Y above it.</summary>
    public static readonly Box[] SmIngots = { Box.Of(17, 19.8, 0, 1.5, 2, 6.4), Box.Of(17, 19.8, 0, 0.9, 7.4, 9.4), Box.Of(17, 19.8, 0, 1.2, -9.4, -5), Box.Of(5.6, 8.8, 0, 1.2, 17.4, 19.8), Box.Of(-9.4, -5.4, 0, 1.5, 17.4, 19.8) };
    public static readonly double[] SmPumps = { -7.4, -3.2, 3.2 };
    /// <summary>Places that burn whoever stands in them.</summary>
    public List<Box> Hot = new();
}
