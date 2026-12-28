namespace ColdBlack.Sim;

/// <summary>The Warren: a residential block that was filled until nothing more would fit. Four lanes run round it, with the bays opening off them; alleys a person wide lead through to a light well in the middle, where the flats climb thirty metres and two galleries and a footbridge can be walked. art/warren.py models it to these sizes.</summary>
public partial class StructureDef
{
    static StructureDef? _warren;
    public static StructureDef Warren => _warren ??= MakeWarren();
    /// <summary>Half the block's width and length, the light well's half size, the two galleries, the roof of the well, and how wide a gallery is.</summary>
    public const double WaX = 18, WaZ = 30, WaWX = 7, WaWZ = 12, WaG1 = 3.4, WaG2 = 6.8, WaTop = 30, WaGal = 1.6, WaLane = 13;
    public const int WaSteps = 14; public const double WaTread = 0.28;
    static StructureDef MakeWarren()
    {
        const double X = WaX, Z = WaZ, A = WaWX, B = WaWZ, U = WaG1, V = WaG2, L = WaLane, G = WaGal, E = 24.6; var d = new StructureDef { Id = "warren", Tubes = true, Gravity = true, Air = true, Envelope = Box.Of(-46.8, 46.8, -0.2, WaTop + 0.2, -58.8, 58.8), Clinic = new(-11.3, 0.05, -3.6), ClinicYaw = Math.PI / 2 };
        d.Room("Light well", -A, A, 0, WaTop, -B, B); d.Room("East lane", L, X, 0, 9, -E, E); d.Room("West lane", -X, -L, 0, 9, -E, E); d.Room("North lane", -X, X, 0, 7, -Z, -25); d.Room("South lane", -X, X, 0, 7, 25, Z);
        d.Room("East alley", 7.4, 12.6, 0, 3, -5, -3.2); d.Room("West alley", -12.6, -7.4, 0, 3, 3.2, 5); d.Room("North alley", -3, -1.2, 0, 3.1, -E, -12.4); d.Room("South alley", 1.2, 3, 0, 3.1, 12.4, E);
        d.Room("Noodle bar", 7.4, 12.6, 0, 3, 1, 9); d.Room("Clinic", -12.6, -7.4, 0, 2.8, -9, -2); d.Room("Pawnshop", -12.6, -6.6, 0, 2.8, 13.4, 20.6); d.Room("Repair shop", 2.8, 12.6, 0, 3.4, -23, -14.6); d.Room("Flat", 7.4, 12.6, U, 5.8, 3, 8.4); d.Room("Cage homes", -12.6, -7.4, V, 9.2, -6, 4);
        void Way(string n, int a, int b, double x0, double x1, double y0, double y1, double z0, double z1) => d.Doors.Add(new(n, a, b, Box.Of(x0, x1, y0, y1, z0, z1), true));
        foreach (var s in new[] { 1, -1 }) foreach (var q in new[] { -1, 1 }) Way(s > 0 ? "East lane" : "West lane", s > 0 ? 1 : 2, q < 0 ? 3 : 4, Math.Min(s * 13.5, s * 17.5), Math.Max(s * 13.5, s * 17.5), 0, 3.6, Math.Min(q * E, q * 25), Math.Max(q * E, q * 25));
        Way("East alley", 0, 5, A, 7.4, 0, 2.7, -4.95, -3.25); Way("East alley", 5, 1, 12.6, L, 0, 2.7, -4.95, -3.25); Way("West alley", 0, 6, -7.4, -A, 0, 2.7, 3.25, 4.95); Way("West alley", 6, 2, -L, -12.6, 0, 2.7, 3.25, 4.95);
        Way("North alley", 0, 7, -2.95, -1.25, 0, 2.7, -12.4, -B); Way("North alley", 7, 3, -2.95, -1.25, 0, 2.7, -25, -E); Way("South alley", 0, 8, 1.25, 2.95, 0, 2.7, B, 12.4); Way("South alley", 8, 4, 1.25, 2.95, 0, 2.7, E, 25);
        Way("Noodle bar", 0, 9, A, 7.4, 0, 2.4, 2, 4); Way("Noodle bar", 9, 1, 12.6, L, 0, 2.4, 2, 4); Way("Clinic", 2, 10, -L, -12.6, 0, 2.3, -4.3, -2.9); Way("Pawnshop", 2, 11, -L, -12.6, 0, 2.3, 16.3, 17.7); Way("Repair shop", 1, 12, 12.6, L, 0, 2.8, -20.4, -17.6); Way("Flat", 0, 13, A, 7.4, U, U + 2.3, 3.6, 5); Way("Cage homes", 0, 14, -7.4, -A, V, V + 2.3, -1.4, 0);
        d.AddBay(new(X + 16.4, 0, -16.2), 2, 1); d.AddBay(new(X + 16.4, 0, 16.2), 2, 1); d.AddBay(new(-X - 16.4, 0, -16.2), 0, 2); d.AddBay(new(-X - 16.4, 0, 16.2), 0, 2); d.AddBay(new(0, 0, -Z - 16.4), 3, 3); d.AddBay(new(0, 0, Z + 16.4), 1, 4);
        // a hatch from the noodle kitchen onto the lane, and the flat's one window over it
        Box hatch = Box.Of(12.6, L, 1.05, 2.3, 6, 8.6), pane = Box.Of(12.6, L, 4.3, 5.4, 5.2, 7);
        d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(d.BayCuts()).Append(hatch).Append(pane).ToList(), "station"); d.FitBays(); d.Glass.Add(new(Box.Of(12.78, 12.82, 4.3, 5.4, 5.2, 7), "glass"));
        void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), m));
        // ---- the well: two galleries. The lower one goes all the way round, the upper one along both sides with a bridge between
        const double g = A - G, R = 1.1, t = 0.07;
        foreach (var s in new[] { -1, 1 }) { double a = Math.Min(s * g, s * A), b = Math.Max(s * g, s * A); S(a, b, U - 0.2, U, -B, B, "deck"); S(a, b, V - 0.2, V, -B, B, "deck"); S(-g, g, U - 0.2, U, Math.Min(s * (B - G), s * B), Math.Max(s * (B - G), s * B), "deck"); }
        S(-g, g, V - 0.2, V, -0.8, 0.8, "deck");
        void RailX(double x, double y, double z0, double z1) => S(Math.Min(x, x + Math.Sign(x) * t), Math.Max(x, x + Math.Sign(x) * t), y, y + R, z0, z1); void RailZ(double z, double y, double x0, double x1) => S(x0, x1, y, y + R, Math.Min(z, z + Math.Sign(z) * t), Math.Max(z, z + Math.Sign(z) * t));
        // up from the court against the west gallery, up again against the east one
        const double run = WaSteps * WaTread, rise = U / WaSteps, w = 1.2, foot = 10, foot2 = -8; double top = foot - run, top2 = foot2 + run;
        for (int i = 0; i < WaSteps; i++) { double z = foot - i * WaTread, y = (i + 1) * rise; S(-g, -g + w, y - 0.1, y, z - WaTread, z, "stair"); S(-g + w, -g + w + t, y, y + R, z - WaTread, z); if (y > 0.9) S(-g - t, -g, Math.Min(y, U), U + R, z - WaTread, z); z = foot2 + i * WaTread; S(g - w, g, U + y - 0.1, U + y, z, z + WaTread, "stair"); S(g - w - t, g - w, U + y, U + y + R, z, z + WaTread); if (y > 0.9) S(g, g + t, Math.Min(U + y, V), V + R, z, z + WaTread); }
        S(-g, -g + w, U - 0.2, U, top - 1.3, top, "deck"); S(-g + w, -g + w + t, U, U + R, top - 1.3, top); S(-g, -g + w, U, U + R, top - 1.3 - t, top - 1.3); S(g - w, g, U - 0.2, U, foot2 - 1.3, foot2, "deck"); S(g - w - t, g - w, U, U + R, foot2 - 1.3, foot2); S(g - w, g, U, U + R, foot2 - 1.3 - t, foot2 - 1.3);
        S(g - w, g, V - 0.2, V, top2, top2 + 1.3, "deck"); S(g - w - t, g - w, V, V + R, top2, top2 + 1.3); S(g - w, g, V, V + R, top2 + 1.3, top2 + 1.3 + t);
        RailX(-g, U, -(B - G), top - 1.3); RailX(-g, U, foot - 0.9, B - G); RailX(g, U, -(B - G), foot2 - 1.3); RailX(g, U, foot2, B - G); RailZ(-(B - G), U, -g, g); RailZ(B - G, U, -g, g);
        RailX(-g, V, -B, -0.8); RailX(-g, V, 0.8, B); RailX(g, V, -B, foot2 + 0.9); RailX(g, V, top2 + 1.3, -0.8); RailX(g, V, 0.8, B); foreach (var q in new[] { -0.8, 0.8 }) RailZ(q, V, -g, g);
        // ---- in the court: the first module of the station, kept as a shrine and the residents' office; the standpipes; a games table
        S(-1.9, 1.9, 0, 3.2, 2.4, 6); d.Prop("board", Fx.Board, Box.Of(-1.5, 1.5, 0.7, 2.5, 6, 6.2), PZ, "Contract board", 0); S(-1.2, 1.2, 0, 0.8, 1.9, 2.4);
        S(2.9, 5, 0, 1.2, 8.6, 9.9); S(-3.4, -2.4, 0, 0.74, -7.5, -6.5); foreach (var (x, z) in new[] { (-4.0, -7.0), (-1.8, -7.0), (-2.9, -8.1) }) S(x - 0.18, x + 0.18, 0, 0.45, z - 0.18, z + 0.18); S(3.2, 4.1, 0, 1.6, -11.9, -11.2);
        // ---- east lane: the market counter, stalls on both sides
        d.Prop("market", Fx.Market, Box.Of(L, L + 0.9, 0, 2.6, 10.6, 14.4), PX, "Commodity market", 1); foreach (var (z0, z1) in WaStallsE) S(L, L + 1.1, 0, 2.5, z0, z1); foreach (var (z0, z1) in WaStallsE2) S(X - 1.0, X, 0, 2.5, z0, z1);
        // ---- west lane: the berth desk behind its window, machines and shutters
        d.Prop("berths", Fx.Berths, Box.Of(-L - 0.9, -L, 0, 2.6, -15.4, -11.6), NX, "Berth desk", 2); foreach (var (z0, z1) in WaStallsW) S(-L - 1.0, -L, 0, 2.5, z0, z1); foreach (var (z0, z1) in WaStallsW2) S(-X, -X + 1.0, 0, 2.5, z0, z1);
        // ---- north and south lanes
        S(5.6, 12.4, 0, 2.2, -25.9, -25); S(-12.4, -6, 0, 1.15, -25.8, -25); foreach (var s in new[] { -1, 1 }) { S(Math.Min(s * 9.6, s * 13), Math.Max(s * 9.6, s * 13), 0, 2.2, -Z, -Z + 0.9); S(Math.Min(s * 9.6, s * 13), Math.Max(s * 9.6, s * 13), 0, 2.2, Z - 0.9, Z); } S(-11.4, -5.6, 0, 2.2, 25, 25.9); S(6, 12.4, 0, 1.1, 25, 25.9);
        // ---- noodle bar: the counter across it, stools, the range, the hatch shelf
        S(7.9, 12.1, 0, 1.06, 5, 5.7); for (int i = 0; i < 5; i++) { double x = 8.4 + i * 0.8; S(x - 0.17, x + 0.17, 0, 0.66, 4.45, 4.79); } S(7.4, 12.6, 0, 0.92, 8.2, 9); S(7.4, 12.6, 1.9, 3, 8.0, 9); S(7.4, 7.9, 0, 2.1, 5, 8.2);
        S(-7, -6.2, 0, 1.5, -11.6, -7.4); S(-7, -6.25, 0, 1.2, -2.6, 1.6); S(6.2, 7, 0, 1.3, -11.4, -6.4); S(6.25, 7, 0, 1.4, 4.8, 8); S(6.3, 7, 0, 1.1, -2.2, 0.8);   // what is stacked along the walls of the court
        // ---- clinic: the chair, its stand of tools, cabinets with jars
        d.Prop("clinic", Fx.Clinic, Box.Of(-8.5, -7.5, 0, 1.35, -5.2, -3.6), NX, "Medical bay", 10); S(-10.6, -9.6, 0, 0.75, -7.4, -5.6); S(-10.4, -9.8, 0.7, 1.5, -7.5, -7.0); S(-12.6, -7.4, 0, 2.1, -9, -8.5); S(-12.6, -12.1, 0, 0.46, -7.6, -5.2);
        // ---- pawnshop: bars between you and the goods
        d.Prop("finance", Fx.Finance, Box.Of(-10, -9.1, 0, 2.6, 15.8, 18.2), NX, "Loan officer", 11); S(-9.9, -9.3, 0, 2.8, 13.4, 15.8); S(-9.9, -9.3, 0, 2.8, 18.2, 20.6); S(-7.2, -6.6, 0, 2.4, 13.4, 20.6); S(-12.6, -11.9, 0, 1.9, 13.4, 15.6); S(-12.6, -11.9, 0, 1.9, 18.6, 20.6);
        // ---- repair shop
        d.Prop("yard", Fx.Shipyard, Box.Of(7.2, 8.1, 0, 1.15, -20.6, -17.4), PX, "Shipyard & services", 12); S(2.8, 3.6, 0, 2.4, -23, -14.6); S(3.6, 12.6, 0, 1.0, -23, -22.2); S(3.6, 12.6, 0, 1.0, -15.4, -14.6); S(7.3, 8.0, 0, 1.15, -17.4, -16.4); S(4.8, 6, 0, 0.9, -18.8, -16.6);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(-11.6, -10.2, 0, 2.2, 20, 20.6), NZ, "Outfitter", 11);
        // ---- the flat: everything a family owns in fourteen square metres
        S(9.8, 12.6, U, U + 0.9, 7.4, 8.4); S(7.4, 9.4, U, U + 0.92, 7.7, 8.4); S(11.8, 12.6, U, U + 0.75, 3, 4.6); S(7.9, 9.4, U, U + 2.1, 3, 3.5); S(9.6, 10.6, U, U + 0.42, 5.4, 6.2);
        // ---- cage homes: bunks behind wire, three high, along both walls
        S(-12.6, -11.5, V, V + 2.3, -6, 4); S(-8.5, -7.4, V, V + 2.3, -6, -2); S(-8.5, -7.4, V, V + 2.3, 0.6, 4);

        void Npc(int i, double x, double y, double z, D3 face, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), face, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(1, 14.5, 0, -10.2, PX, 1, "Stallkeeper"); Npc(2, 9.6, 0, 6.2, NZ, 9, "Cook"); Npc(3, -16.8, 0, -8.4, PX, 2, "Block warden"); Npc(4, 11.6, 0, 1.5, PZ, 9, "Drunk"); Npc(5, -8.2, 0, 17, NX, 11, "Loan officer"); Npc(6, 16.5, 0, 4.9, PX, 1, "Customer");
        Npc(7, -9.1, 0, -6.4, NX, 10, "Dentist"); Npc(8, -4.3, 0, -5.4, PX, 0, "Tile player"); Npc(9, -14.4, 0, -16.2, NX, 2, "Berth clerk"); Npc(10, 5.6, 0, -19, PX, 12, "Repairer"); Npc(11, 4.2, 0, 10.9, NZ, 0, "Water carrier"); Npc(12, 6.55, U, 8.8, NX, 0, "Neighbour"); Npc(13, 10.6, U, 4.2, NX, 13, "Tenant"); Npc(14, -10.2, V, 1.5, NZ, 14, "Lodger"); Npc(15, -6.3, 0, 26.6, PZ, 4, "Off-shift hauler");
        Npc(16, 6.5, V, 8.6, NX, 0, "Man asleep on his feet"); Npc(17, 8.4, 0, -26.6, NZ, 3, "Scrap sorter"); Npc(18, -3.2, 0, 3.2, NX, 0, "Shrine keeper");

        // ---- outside: the first frame is still there, and the housing has grown through, over and under it
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-50, 50, -11, 14.9, -34, 34); Ext(-18, 18, -11, 14.9, -62, 62); foreach (var b in d.Berths) Ext_(b); Ext(-WaTowerX, WaTowerX, 14.9, WaTowerY, -WaTowerZ, WaTowerZ); Ext(-12, 12, WaTowerY, WaTowerY + 16, -16, 16); Ext(-34, 34, WaRoot, -11, -28, 28); Ext(-8, 8, WaRoot - 34, WaRoot, -8, 8);
        void Ext_(BerthDef b) => d.Exterior.Add(new(b.Place(Box.Of(-13, 13, 14.9, 15, -15, 17)), "station_hull"));
        return d;
    }
    /// <summary>The tower outside, over the light well, and how far the block hangs below.</summary>
    public const double WaTowerX = 20, WaTowerZ = 28, WaTowerY = 66, WaRoot = -46;
    /// <summary>Stalls and shutters along the lanes, from z to z: inner and outer side of the east lane, then of the west.</summary>
    public static readonly (double z0, double z1)[] WaStallsE = { (-16.8, -12.4), (-9.6, -6), (19.4, 23.6) }, WaStallsE2 = { (-6.6, -2), (1.2, 6.8) }, WaStallsW = { (-23.6, -19.2), (-1, 2), (6.4, 10.4), (19.6, 23.4) }, WaStallsW2 = { (-6.4, -1.2), (1.8, 6.6) };
}
