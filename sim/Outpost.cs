namespace ColdBlack.Sim;

/// <summary>An outpost: a mining camp on the ground of a moon. Two bays under pads on the roof, a ready room along their doors, a mess hall with the store and the contract board, a bunkroom and a sick bay. Low and long, half sunk in the regolith that was bulldozed over it against the cold and the dust. art/outpost.py models it to these sizes.</summary>
public partial class StructureDef
{
    static StructureDef? _outpost;
    public static StructureDef Outpost => _outpost ??= MakeOutpost();
    /// <summary>The ready room's x, the mess hall's far wall, half the length of the block, and how high the hab's rooms are.</summary>
    public const double OpReady = 8, OpMess = 30, OpZ = 34, OpH = 3.6;
    /// <summary>Where the airlock onto the ground stands across the ready room's south end, and how long it is.</summary>
    public const double OpLockX = 12, OpLockLen = 3.2;
    static StructureDef MakeOutpost()
    {
        const double R = OpReady, M = OpMess, Z = OpZ, H = OpH;
        var d = new StructureDef { Id = "outpost", Gravity = true, Air = true, Envelope = Box.Of(-20.6, M + 0.2, -0.2, 11.6, -Z - OpLockLen - 0.6, Z + 0.2), Clinic = new(19.6, 0.05, -13.2), ClinicYaw = Math.PI / 2 };
        d.Room("Ready room", R, R + 8, 0, 4.2, -Z, Z);
        d.Room("Mess hall", R + 8.4, M, 0, H, -9, 9);
        d.Room("Bunkroom", R + 8.4, M - 4, 0, 2.8, 9.4, 19);
        d.Room("Sick bay", R + 8.4, M - 6, 0, 2.8, -17, -9.4);
        void Way(string n, int a, int b, Box at) => d.Doors.Add(new(n, a, b, at, true));
        Way("Mess hall", 0, 1, Box.Of(R + 8, R + 8.4, 0, 2.6, -1.6, 1.6)); Way("Bunkroom", 1, 2, Box.Of(19.2, 20.6, 0, 2.2, 9, 9.4)); Way("Sick bay", 1, 3, Box.Of(19.2, 20.6, 0, 2.2, -9.4, -9));
        // two bays west of the ready room, doors onto it, the shafts up through the roof to the pads
        foreach (var q in new[] { -1, 1 }) d.AddBay(new(R - 16.4, 0, q * 16.8), 0, 0);
        // the airlock out onto the ground, off the south end of the ready room: room 6, doors 5 (inner) and 6 (outer)
        d.OutLock = d.Rooms.Count; d.Room("Airlock", OpLockX - 1.6, OpLockX + 1.6, 0, 2.6, -Z - 0.4 - OpLockLen, -Z - 0.4);
        d.OutIn = d.Doors.Count; d.Doors.Add(new("Inner airlock", 0, d.OutLock, Box.Of(OpLockX - 0.8, OpLockX + 0.8, 0, 2.2, -Z - 0.4, -Z)));
        d.OutOut = d.Doors.Count; d.Doors.Add(new("Outer airlock", d.OutLock, -1, Box.Of(OpLockX - 0.8, OpLockX + 0.8, 0, 2.2, -Z - OpLockLen - 0.6, -Z - OpLockLen - 0.4)));
        d.Prop("lockpanel", Fx.AirlockPanel, Box.Of(OpLockX + 1.5, OpLockX + 1.6, 1.25, 1.95, -Z - 2.35, -Z - 1.65), NX, "Airlock control", d.OutLock, 0, false);   // on the gauge inside the lock: pump out or fill
        d.Prop("lockcall", Fx.AirlockPanel, Box.Of(OpLockX + 1.3, OpLockX + 1.7, 1.15, 1.65, -Z, -Z + 0.06), PZ, "Airlock control", 0, 1, false);   // beside the inner door: fill it and open
        // a window from the mess over the ground outside
        Box view = Box.Of(M, M + 0.4, 1.0, 2.4, -6, 6);
        d.Shell(0.2, d.Doors.Select(x => x.Box).Concat(d.BayCuts()).Append(view).ToList(), "station"); d.FitBays(); d.Glass.Add(new(Box.Of(M + 0.18, M + 0.22, 1.0, 2.4, -6, 6), "glass"));
        void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => d.Solids.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), m));

        // ---- the ready room: suit lockers along the outer wall, the berth desk, benches to sit on to get boots on and off
        d.Prop("berths", Fx.Berths, Box.Of(R + 5.6, R + 6.4, 0, 1.15, 3.2, 6.2), NX, "Berth desk", 0);
        foreach (var z in OpLockers) S(R + 7.3, R + 8, 0, 2.1, z - 1.2, z + 1.2);
        foreach (var z in new[] { -24.0, -10.0, 10.0, 24.0 }) S(R + 5.6, R + 6.2, 0, 0.46, z - 1.4, z + 1.4); foreach (var z in new[] { 4.7, -4.9 }) S(R + 5.95, R + 6.0, 1.15, 1.57, z - 0.32, z + 0.32); foreach (var z in new[] { -2.2, 9.0, 29.5 }) S(R, R + 0.22, 1.2, 1.75, z - 0.2, z + 0.2);
        d.Prop("yard", Fx.Shipyard, Box.Of(R + 5.6, R + 6.4, 0, 1.15, -6.4, -3.4), NX, "Fuel & repairs", 0);
        d.Prop("outfitter", Fx.Outfitter, Box.Of(R + 8.4, R + 9, 0, 2.2, 7, 8.4), PX, "Outfitter", 1);
        // ---- the mess: the store's counter and shelves at the north end, the board by the door, two long tables, the galley
        d.Prop("market", Fx.Market, Box.Of(M - 2.6, M - 1.8, 0, 1.1, -8.6, -3.0), NX, "Camp store", 1); S(M - 0.4, M, 0, 2.4, -9, -2.6); S(M - 2.25, M - 2.2, 1.1, 1.52, -6.12, -5.48);
        d.Prop("board", Fx.Board, Box.Of(R + 8.4, R + 8.6, 0.8, 2.4, 3, 6), PX, "Contract board", 1);
        foreach (var z in new[] { -1.0, 3.6 }) { S(19.5, 26.5, 0, 0.75, z - 0.45, z + 0.45); foreach (var q in new[] { -0.85, 0.85 }) S(19.5, 26.5, 0, 0.45, z + q - 0.18, z + q + 0.18); }
        S(22.5, M - 0.8, 0, 0.92, 8.36, 9); S(24.9, 26.5, 1.9, 2.3, 8.3, 9); S(23.24, 23.56, 0.92, 1.47, 8.54, 8.86); S(M - 0.8, M, 0, 1.9, 2, 9);
        // ---- bunkroom: three rows of bunks two high, a locker each
        foreach (var (z, i) in OpBunks) S(17.2 + i * 2.1, 19.0 + i * 2.1, 0, 1.9, z - 0.5, z + 0.5); S(24.8, M - 4, 0, 2.1, 9.4, 19);
        // ---- sick bay: two beds, the scanner, a cabinet
        foreach (var z in new[] { -11.8, -15.0 }) { S(21.6, 23.8, 0, 0.75, z - 0.5, z + 0.5); S(23.6, 23.8, 0.75, 1.0, z - 0.5, z + 0.5); } S(M - 6.6, M - 6, 0, 2, -17, -12.6);
        d.Prop("clinic", Fx.Clinic, Box.Of(17.2, 18.6, 0, 1.3, -16.8, -15.2), PX, "Medical bay", 3);

        void Npc(int i, double x, double y, double z, D3 f, int room, string n) => d.Prop($"npc{i}", Fx.Npc, Box.Of(x - 0.3, x + 0.3, y, y + 1.8, z - 0.3, z + 0.3), f, n, room, i);
        var (hand, hr, hf) = d.Dockside(); Npc(0, hand.X, 0, hand.Z, hf, hr, "Dockhand"); Npc(1, R + 7.2, 0, 4.7, NX, 0, "Berth clerk"); Npc(2, M - 1.05, 0, -5.8, NX, 1, "Storekeeper"); Npc(3, 27.4, 0, -0.4, NX, 1, "Driller off shift");
        Npc(4, 25.8, 0, 7.8, PZ, 1, "Cook"); Npc(5, R + 7.2, 0, -4.9, NX, 0, "Mechanic"); Npc(6, 27.4, 0, 4.8, NX, 1, "Surveyor"); Npc(7, 20.4, 0, -13.2, PZ, 3, "Medic"); Npc(8, R + 4.2, 0, -22, NX, 0, "Driller suiting up");

        // ---- outside: the hangar over both bays with the pads on its roof, the hab sunk to its shoulders, tanks and a mast
        void Ext(double x0, double x1, double y0, double y1, double z0, double z1) => d.Exterior.Add(new(Box.Of(x0, x1, y0, y1, z0, z1), "station_hull"));
        Ext(-21.4, R + 0.2, -4, 14.9, -Z - 0.6, Z + 0.6); Ext(R, R + 8.8, -4, 4.8, -Z - 0.6, Z + 0.6); Ext(R + 8.4, M + 0.6, -4, 4.2, -17.6, 19.6);
        // the regolith banked against the hab and the ready room, as three steps down from the wall, too tall to climb: (wall, outward direction, along from, along to, height); the banks either side of the airlock's porch last
        foreach (var (at, dir, a, b, h, o) in new (double, int, double, double, double, double)[] { (M + 0.6, 1, -17.6, -6.8, 3.2, 4.5), (M + 0.6, 1, 6.8, 19.6, 3.2, 4.5), (-17.6, -2, R + 8.8, M + 0.6, 3.2, 4.5), (19.6, 2, R + 8.8, M + 0.6, 3.2, 4.5),
            (-Z - 0.6, -2, R, OpLockX - 1.8, 3.6, 4.5), (-Z - 0.6, -2, OpLockX + 1.8, R + 8.8, 3.6, 4.5), (Z + 0.6, 2, R, R + 8.8, 3.6, 4.5), (OpLockX - 1.8, -1, -Z - OpLockLen - 0.8, -Z - 0.6, 2.0, 2.6), (OpLockX + 1.8, 1, -Z - OpLockLen - 0.8, -Z - 0.6, 2.0, 2.6) })
            for (int k = 0; k < 3; k++) { double u0 = o * k / 3, u1 = o * (k + 1) / 3, top = h * (0.85 - 0.35 * k) - 0.3 * k / 2; int sg = Math.Sign(dir); double w0 = at + sg * u0, w1 = at + sg * u1; if (Math.Abs(dir) == 1) Ext(Math.Min(w0, w1), Math.Max(w0, w1), -1, top, a, b); else Ext(a, b, -1, top, Math.Min(w0, w1), Math.Max(w0, w1)); } foreach (var b in d.Berths) d.Exterior.Add(new(b.Place(Box.Of(-13, 13, 14.9, 15, -15, 17)), "station_hull"));
        { double x = OpLockX, z0 = -Z - OpLockLen - 0.6; Ext(x - 1.8, x - 0.8, -4, 2.8, z0, -Z); Ext(x + 0.8, x + 1.8, -4, 2.8, z0, -Z); Ext(x - 0.8, x + 0.8, 2.2, 2.8, z0, -Z); Ext(x - 1.2, x + 1.2, -0.6, 0, z0 - 1.4, z0); S(x - 1.2, x + 1.2, -0.6, 0, z0 - 1.4, z0, "floor"); }   // the lock's walls from outside, leaving the door, and a concrete apron to step out onto
        foreach (var z in OpTanks) Ext(M + 3, M + 9, 0, 6, z - 3, z + 3); Ext(R + 17.8, R + 19.2, -0.6, OpMast, 21.8, 23.2);
        return d;
    }
    /// <summary>Where the suit lockers stand along the ready room, where the tanks stand outside the mess, how tall the mast is.</summary>
    public static readonly double[] OpLockers = { -30, -26.8, -19, -15.8, 15.8, 19, 26.8, 30 }, OpTanks = { -16, -9.5, 9.5, 16 };
    /// <summary>Bunks: the row (z) and the place along it; the bunkroom door is where the second of the near row would be.</summary>
    public static readonly (double z, int i)[] OpBunks = { (10.4, 0), (10.4, 2), (18.0, 0), (18.0, 1), (18.0, 2) }; public const double OpMast = 38;
}

public partial class StarSystem
{
    /// <summary>Radius of the ground levelled for an outpost, m: flat under the block and its pads, easing back into the land beyond.</summary>
    public const double OutpostFlat = 70;
    /// <summary>Camps on the ground: up to two, on airless moons first, each on the flattest of several places on its body. A roll of their own, so the rest of a system stays where it was.</summary>
    static void Outposts(StarSystem s, ulong seed)
    {
        var r = new Rng(Rng.Hash(seed, "outposts")); var all = s.Bodies.Where(b => b.Landable).OrderBy(b => b.Parent > 0 ? 0 : 1).ThenBy(b => b.SurfaceP > 0 ? 1 : 0).ThenBy(b => b.Id).ToList();
        var moons = all.Where(b => b.Parent > 0 && b.SurfaceP <= 0).ToList(); var pick = new List<Body>(); while (pick.Count < 2 && moons.Count > 0) { var b = r.Pick(moons); moons.Remove(b); pick.Add(b); }
        foreach (var b in all) if (pick.Count < 2 && !pick.Contains(b)) pick.Add(b);
        var owner = s.Sites.FirstOrDefault(x => x.Def == "station" && Local(x.Id) == "st1")?.Faction ?? "";
        string[] trade = { "Orecore Extraction", "Halden Metals" }; string[] what = { "Camp", "Diggings", "Claim", "Pit" };
        for (int k = 0; k < pick.Count; k++)
        {
            var b = pick[k]; var id = CampSpot(b, ref r); Word(ref r);   /* the old made-up name, still rolled: a camp is named after its world */
            s.Sites.Add(new SiteDef { Id = s.Ref($"op{k}"), Name = s.Fresh($"{b.Name} {r.Pick(what)}"), Type = "Outpost", Def = "station", Body = b.Id, Seed = r.Next(), Ground = id, Faction = owner, Companies = new[] { trade[k % 2], "Sunfall Power" } });
        }
    }
    /// <summary>Where a camp stands on a body: the flattest of 32 places tried, above any sea; the ground there is levelled for it. Its ground id (home's form).</summary>
    static string CampSpot(Body b, ref Rng r)
    {
        var land = b.Land; D3 best = D3.Up; double score = double.MaxValue, hb = 0;
        for (int t = 0; t < 32; t++)
        {
            double lat = DMath.Asin(r.Range(-0.8, 0.8)), lon = r.Range(-Math.PI, Math.PI); var n = new D3(DMath.Cos(lat) * DMath.Sin(lon), DMath.Sin(lat), DMath.Cos(lat) * DMath.Cos(lon)); var e1 = n.Perp(); var e2 = n.Cross(e1);
            double lo = double.MaxValue, hi = double.MinValue, sum = 0; int c = 0;
            foreach (var (u, v) in Ring) { var m = (n * b.R + (e1 * u + e2 * v) * OutpostFlat).Norm(); double h = land.Height(m, 4); lo = Math.Min(lo, h); hi = Math.Max(hi, h); sum += h; c++; }
            if (land.HasSea && lo < land.Sea + 4) continue; double sc = hi - lo; if (sc < score) { score = sc; best = n; hb = sum / c; }
        }
        var id = World.GroundId(b.Id, best, r.Range(0, Math.Tau)); land.Flats.Add((Unpack(id), OutpostFlat, hb)); return id;
    }
    /// <summary>Points round a spot and across it, as multiples of a radius: the ground an outpost would stand on.</summary>
    static readonly (double, double)[] Ring = Enumerable.Range(0, 12).Select(i => (DMath.Cos(i * Math.PI / 6), DMath.Sin(i * Math.PI / 6))).Concat(Enumerable.Range(0, 6).Select(i => (0.5 * DMath.Cos(i * Math.PI / 3), 0.5 * DMath.Sin(i * Math.PI / 3)))).Append((0.0, 0.0)).ToArray();
    /// <summary>The unit direction a ground id stands at, in its body's axes.</summary>
    public static D3 Unpack(string id) { var f = id[1..].Split('_'); double lat = (long.Parse(f[1]) - 1600000) * 1e-6, lon = (long.Parse(f[2]) - 3200000) * 1e-6; return new(DMath.Cos(lat) * DMath.Sin(lon), DMath.Sin(lat), DMath.Cos(lat) * DMath.Cos(lon)); }
}

public partial class World
{
    /// <summary>Where a site is and how it moves at time t: along its orbit, or turning with the ground it stands on.</summary>
    public (D3 pos, D3 vel) SiteAt(SiteDef s, double t)
    {
        if (s.Ground == "" || Spot(s.Ground) is not { } g) return (Sys.SitePos(s, t), Sys.SiteVel(s, t));
        var p = Sys.BodyPos(g.Body, t) + BodyRot(g.Body, t) * g.Origin; return (p, SurfaceVel(g.Body, p, t));
    }
    /// <summary>The body whose ground a site stands on, or -1 for one in orbit.</summary>
    public int GroundOf(SiteDef s) => s.Ground != "" && Spot(s.Ground) is { } g ? g.Body : -1;
}
