using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>A city: from the street, from low over it, from high up, by day, at dusk and at night. `tools/shots.sh OUT ct-`. Seed 5 has a city of millions on a world people can breathe on.</summary>
    async Task Cities()
    {
        const ulong Seed = 5; City C(World w) => w.Sys.Cities[0];
        /// <summary>Whole hours on, until the sun stands at about the height wanted over the city (radians; under nothing is night).</summary>
        void Sun(World w, Player p, double el) { var c = C(w); var sun = (w.BodyNow[0] - w.BodyNow[c.Body]).Norm(); int h = Enumerable.Range(1, 96).MinBy(k => Math.Abs(Math.Asin((w.BodyRot(c.Body, w.Now + k * 3600) * c.C).Dot(sun)) - el)); w.Debug = true; w.Submit(p.Id, new CCheat("time " + h)); w.Tick(); }
        /// <summary>A point on the city's plane, so far over the ground, in the world.</summary>
        D3 World_(World w, double x, double z, double up) { var c = C(w); var n = c.Dir(x, z); return w.BodyNow[c.Body] + w.BodyRot(c.Body, w.Now) * (n * (c.Land.R + c.Land.Height(n) + up)); }
        /// <summary>A spot on the pavement of the first block out from the middle that has a building of this kind.</summary>
        (double x, double z) Find(World w, int kind) { var c = C(w); for (long i = 1; i < 120; i++) for (long j = -2; j <= 2; j++) { var bl = c.Land.Block(c, i, j); if (bl.Any(b => b.Kind == kind)) { var (x0, _, z0, z1) = Terrain.BlockAt(i, j); return (x0 + 2, (z0 + z1) / 2 - 20); } } return (0, 0); }
        /// <summary>The outline of the arcology nearest the middle of the city.</summary>
        (double x0, double x1, double z0, double z1) Arc(World w) { var c = C(w); return Enumerable.Range(-40, 81).SelectMany(a => Enumerable.Range(-40, 81).Select(b => (a, b))).OrderBy(q => q.a * q.a + q.b * q.b).Select(q => c.Land.ArcologyAt(c, q.a, q.b)).First(a => a != null) is { } ar ? Terrain.ArcOutline(ar) : default; }
        void Afoot(World w, Player p, Ship s, double x, double z, double lx, double lz, double el)
        {
            Sun(w, p, el); var c = C(w); s.Dock = DockState.Free; s.Pos = World_(w, 0, 0, 4000); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); s.Safe = true;
            var id = c.Frame(x, z); var g = w.Spot(id)!; D3 L(double a, double b, double up) { var n = c.Dir(a, b); return g.Rot.Inv() * (n * (c.Land.R + c.Land.Height(n) + up) - g.Origin); }
            p.Frame = id; p.Seated = false; p.SuitOn = true; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = L(x, z, 0); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, L(lx, lz, 1.7));
        }
        void Fly(World w, Player p, Ship s, double x, double z, double up, double lx, double lz, double el)
        {
            Sun(w, p, el); var c = C(w); s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = World_(w, x, z, up); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); var at = World_(w, lx, lz, 0); var upW = (s.Pos - w.BodyNow[c.Body]).Norm();
            s.Rot = Quat.Look(at - s.Pos, upW); s.Safe = true; p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; p.Rot = Quat.Identity; p.Pitch = 0;
        }
        SiteDef Port(World w) => w.Sys.Sites.First(x => x.Id == C(w).Id);
        void In(World w, Player p, Ship s, D3 at, D3 look, double el = 0.5)
        {
            Sun(w, p, el); var st = Port(w); var r = w.SiteRot(st); foreach (var t in w.Econ.Traders) if (t.Port == st.Id) { t.Port = ""; t.Bay = -1; t.Call = Visit.Away; t.Eta = 1e9; }
            s.Bay = 0; s.Dock = DockState.Docked; s.DockedAt = st.Id; s.BayP = 1; s.Tube = 0; s.Pos = w.SiteNow[st.Id].pos + r * w.BayOf(s).Ship; s.Rot = r * w.BayOf(s).Rot;
            p.Frame = st.Id; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = at; Aim2(p, look);
        }
        void Near(World w, Player p, Ship s, D3 at, D3 look, double el = 0.45) { Sun(w, p, el); var st = Port(w); var r = w.SiteRot(st); var c = w.SiteNow[st.Id].pos; s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + r * at; s.Vel = s.RefVel = w.SurfaceVel(C(w).Body, s.Pos, w.Now); s.Rot = Quat.Look(r * (look - at), r * D3.Up); s.Safe = true; p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; p.Rot = Quat.Identity; p.Pitch = 0; }
        /// <summary>A rover of the player's own in bay 1 or on the grounds outside its gate (port axes, which the ground frame there shares), and the player at its wheel or standing by.</summary>
        Rover Rover_(World w, Player p, Ship s, bool inside, D3 at, D3 face, bool drive)
        {
            var st = Port(w); var f = inside ? st.Id : st.Ground; if (!inside) at = at.With(1, w.Floor(f, at)); var v = new Rover { Id = "rv1", Owner = p.Id, OwnerName = p.Name, Frame = f, Pos = at, Rot = Quat.Look(face, D3.Up), Battery = 77 }; w.Rovers.Clear(); w.Rovers.Add(v); s.Owner = p.Id;
            if (drive) { p.Frame = f; p.Pos = at; p.Rot = v.Rot; p.Walking = false; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id; p.Pitch = -0.05; p.Look = 0; } return v;
        }
        await Shot("pt-gate-drive", (w, p, s) => { In(w, p, s, new(-4, 0.02, -35), new(-20.4, 1.8, -44.45)); Rover_(w, p, s, true, new(-14, 0, -44.45), new(-1, 0, 0), true); }, 300, Seed);
        await Shot("pt-gate-out", (w, p, s) => { In(w, p, s, new(-4, 0.02, -35), new(-20.4, 1.8, -44.45)); Rover_(w, p, s, false, new(-34, 0, -40), new(1, 0, 0.3), false); var st = Port(w); p.Frame = st.Ground; p.Walking = true; p.Pos = new D3(-48, 0, -26); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, new(-21, 3, -44)); }, 60, Seed);
        await Shot("pt-hire", (w, p, s) => { In(w, p, s, new(-4, 0.02, -35), new(-20.4, 1.8, -44.45)); p.Credits = 4000; p.Loan.Debt = 0; p.Loan.Arrears = 0; p.Loan.Missed = 0; w.Submit(p.Id, new CTrade("hire")); w.Tick(); if (w.HiredBy(p) is not { } v) return; p.Frame = v.Frame; p.Walking = true; p.Pos = v.Pos + v.Rot * new D3(-5, 0, -7); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, v.Pos + v.Rot * new D3(0, 0.8, 4)); }, 60, Seed);
        await Shot("pt-hauler", (w, p, s) => { In(w, p, s, new(-4, 0.02, -35), new(-20.4, 1.8, -44.45)); s.Owner = p.Id; s.Cargo["hauler"] = 1; s.Cargo["crate"] = 4; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); w.Submit(p.Id, new CItem("take", "hauler")); w.Tick(); if (w.Rovers.FirstOrDefault(x => x.Kind == "hauler") is not { } v) return; typeof(World).GetMethod("LiftLoad", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(w, new object[] { p, v, s }); p.Frame = v.Frame; p.Walking = true; p.Pos = v.Pos + v.Rot * new D3(-6, 0, -6); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, v.Pos + v.Rot * new D3(0, 1.4, 0.5)); }, 60, Seed);
        await Shot("pt-gate-back", (w, p, s) => { In(w, p, s, new(-4, 0.02, -35), new(-20.4, 1.8, -44.45)); Rover_(w, p, s, false, new(-29.5, 0, -44.45), new(1, 0, 0), true); }, 300, Seed);
        await Shot("pt-concourse", (w, p, s) => In(w, p, s, new(15.5, 0.02, -28), new(11, 1.6, 10)), 60, Seed);
        await Shot("pt-hall", (w, p, s) => In(w, p, s, new(21, 0.02, 14), new(40, 3, -14)), 60, Seed);
        await Shot("pt-hall-city", (w, p, s) => In(w, p, s, new(30, 0.02, 10), new(36, 2.2, -30)), 60, Seed);
        await Shot("pt-bar", (w, p, s) => In(w, p, s, new(34, 0.02, 20), new(46, 1.2, 29)), 60, Seed);
        await Shot("pt-clinic", (w, p, s) => In(w, p, s, new(25, 0.02, 20), new(29, 1, 28)), 60, Seed);
        await Shot("pt-night", (w, p, s) => In(w, p, s, new(21, 0.02, 14), new(40, 3, -14), -0.3), 60, Seed);
        await Shot("pt-out", (w, p, s) => Near(w, p, s, new(160, 90, -140), new(10, 5, 0)), 60, Seed);
        await Shot("pt-above", (w, p, s) => Near(w, p, s, new(10, 380, -330), new(20, 0, -40)), 60, Seed);
        await Shot("pt-far", (w, p, s) => Near(w, p, s, new(200, 700, 1200), new(0, 0, -4000)), 60, Seed);
        await Shot("pt-far-low", (w, p, s) => Near(w, p, s, new(200, 150, 400), new(0, 0, -4000)), 60, Seed);
        foreach (var (tn, fr) in new[] { ("a", 60), ("b", 90), ("c", 120) }) await Shot($"pt-turn-{tn}", (w, p, s) => Near(w, p, s, new(48, 14, -78), new(33, 0, -122)), fr, Seed);
        await Shot("pt-avenue", (w, p, s) => Near(w, p, s, new(33, 40, -420), new(33, 8, -30)), 60, Seed);
        await Shot("pt-street", (w, p, s) => Near(w, p, s, new(40, 3, -75), new(33, 4, -24)), 60, Seed);
        foreach (var (n, back) in new[] { ("ct-bodies", false), ("ct-bodies-back", true) }) await Shot(n, (w, p, s) => { Docked(w, s, p); Stand(p, 25.6, 1.2); Aim2(p, new(28, 1.0, 1.2)); }, 40, 7, () => { var v = M.FindChildren("*", "", true, false).OfType<ExchangeView>().First(); for (int i = 0; i < 2; i++) { var r = PeopleView.Row(0.62f, 11 + (uint)i * 90); v.AddChild(r); r.Position = new(28.6f + i * 1.1f, 0.02f, 1.2f + i * 0.3f); r.Rotation = new(0, back ? -Mathf.Pi / 2 : Mathf.Pi / 2, 0); } });
        await Shot("ct-street", (w, p, s) => Afoot(w, p, s, 4, -700, 0, -2000, 0.6), 60, Seed);
        await Shot("ct-corner", (w, p, s) => Afoot(w, p, s, 128, -350, 600, -520, 0.4), 60, Seed);
        /* a bench on the pavement, from the road side: the n-th found going out from the port */
        (double x, double z, double ox, double oz) Bench(World w, int nth) { var c = C(w); var all = new List<(double, double, double, double)>(); for (long i = 1; i < 8 && all.Count <= nth; i++) for (long j = -5; j <= -2; j++) StreetView.Place(c, i, j, (k, x, z, ox, oz, _) => { if (k == StreetView.Bench) all.Add((x, z, ox, oz)); }); return all[Math.Min(nth, all.Count - 1)]; }
        foreach (var (nm, nth) in new[] { ("ct-bench", 0), ("ct-bench2", 3), ("ct-bench3", 7) }) await Shot(nm, (w, p, s) => { var (x, z, ox, oz) = Bench(w, nth); Afoot(w, p, s, x + ox * 3.2 + oz * 1.5, z + oz * 3.2 - ox * 1.5, x - ox * 0.5, z - oz * 0.5, 0.5); }, 60, Seed);
        await Shot("ct-sign", (w, p, s) => Afoot(w, p, s, 124, -356, 129.5, -350.5, 0.5), 60, Seed);
        await Shot("ct-parked", (w, p, s) => { Afoot(w, p, s, 15, -640, 2, -700, 0.5); var c = C(w); var id = c.Frame(2, -700); var g = w.Spot(id)!; var n = c.Dir(2, -700); double lift = -s.H.Feet.Min(f => f.Y);
            s.Dock = DockState.Free; s.DockedAt = ""; s.Landed = true; s.LandedAt = id; s.LandRot = Quat.Identity; s.LandPos = g.Rot.Inv() * (n * (c.Land.R + c.Land.Height(n) + lift) - g.Origin); w.Tick(); }, 120, Seed);
        await Shot("ct-low", (w, p, s) => Fly(w, p, s, 900, 1800, 260, 0, 0, 0.5), 60, Seed);
        /* seed 1's capital is sealed in from foul air */
        await Shot("ct-sealed-street", (w, p, s) => Afoot(w, p, s, 4, -700, 0, -2000, 0.6), 60, 1);
        await Shot("ct-sealed-front", (w, p, s) => Afoot(w, p, s, 127, -340, 160, -322, 0.5), 60, 1);
        await Shot("ct-sealed-in", (w, p, s) => Afoot(w, p, s, 130.5, -345, 131, -300, 0.5), 60, 1);
        await Shot("ct-sealed-night", (w, p, s) => Afoot(w, p, s, 4, -700, 0, -2000, -0.3), 60, 1);
        await Shot("ct-freight", (w, p, s) => { var (x, z) = Find(w, 2); Afoot(w, p, s, x + 1.5, z - 7, x - 4.5, z + 1, 0.5); var c = C(w); var g = w.Spot(p.Frame)!; D3 L(double a, double b) { var n = c.Dir(a, b); var l = g.Rot.Inv() * (n * (c.Land.R + c.Land.Height(n)) - g.Origin); return l.With(1, w.Floor(p.Frame, l)); }
            var v = new Rover { Id = "rv1", Owner = p.Id, Frame = p.Frame, Pos = L(x - 4.5, z), Battery = 64 }; v.Rot = Quat.Look((L(x - 4.5, z + 5) - v.Pos).With(1, 0).Norm(), D3.Up); for (int k = 0; k < 2; k++) v.Tray.Add(new Drop { Big = "crate", Pos = new(0, World.TrayFloor, World.TrayFront + 0.21 + k * 0.42) }); w.Rovers.Clear(); w.Rovers.Add(v); p.Load = new Drop { Big = "crate" }; }, 60, Seed);
        await Shot("ct-sealed-roof", (w, p, s) => { var (x, z) = Find(w, 2); Fly(w, p, s, x - 40, z - 40, 70, x + 120, z + 120, 0.6); }, 60, 1);
        (long, long) Park(World w) { var c = C(w); return Enumerable.Range(1, 30).SelectMany(a => Enumerable.Range(-30, 61).Select(b => ((long)a, (long)b))).First(q => c.Land.Dome(c, q.Item1, q.Item2) != null && Terrain.Sides(c, q.Item1, q.Item2).Count() == 4); }
        await Shot("ct-sealed-link", (w, p, s) => { var c = C(w); var (pi, pj) = Park(w); var (cx, cz, r) = c.Land.Dome(c, pi, pj)!.Value; var (_, _, z0, _) = Terrain.BlockAt(pi, pj); Afoot(w, p, s, cx + 2.6, z0 + 1.6, cx - 1, cz, 0.5); }, 60, 1);
        await Shot("ct-sealed-link-in", (w, p, s) => { var c = C(w); var (pi, pj) = Park(w); var (cx, cz, r) = c.Land.Dome(c, pi, pj)!.Value; Afoot(w, p, s, cx + 1, cz - r + 8, cx, cz - r - 20, 0.5); }, 60, 1);
        await Shot("ct-sealed-back", (w, p, s) => { var c = C(w); var (yi, yj, ya, yb) = Enumerable.Range(1, 20).SelectMany(i => Enumerable.Range(-20, 30).Select(j => ((long)i, (long)j))).Where(q => c.Land.Dome(c, q.Item1, q.Item2) == null).SelectMany(q => c.Land.Backs(c, q.Item1, q.Item2).Where(b => b.k == 0 && b.b - b.a > 12).Select(b => (q.Item1, q.Item2, b.a, b.b))).First(); var (x0, _, z0, _) = Terrain.BlockAt(yi, yj); Afoot(w, p, s, x0 + ya - 3, z0 + 1.2, x0 + (ya + yb) / 2, z0 + 12, 0.5); }, 60, 1);
        await Shot("ct-sealed-dome", (w, p, s) => { var c = C(w); var (pi, pj) = Enumerable.Range(1, 30).SelectMany(a => Enumerable.Range(-30, 61).Select(b => ((long)a, (long)b))).First(q => c.Land.Park(c, q.Item1, q.Item2)); var (x0, x1, z0, z1) = Terrain.BlockAt(pi, pj); Fly(w, p, s, x0 - 160, z0 - 160, 90, (x0 + x1) / 2, (z0 + z1) / 2, 0.5); }, 60, 1);
        await Shot("ct-sealed-lock", (w, p, s) => { var (x0, x1, z0, z1) = Terrain.BlockAt(1, -3); Afoot(w, p, s, x1 - Terrain.LockAt - 3, z0 - 5.5, x1 - Terrain.LockAt, z0 + 1, 0.5); }, 60, 1);
        await Shot("ct-sealed-lock-night", (w, p, s) => { var (x0, x1, z0, z1) = Terrain.BlockAt(1, -3); Afoot(w, p, s, x1 - Terrain.LockAt - 3, z0 - 5.5, x1 - Terrain.LockAt, z0 + 1, -0.3); }, 60, 1);
        await Shot("ct-sealed-low", (w, p, s) => Fly(w, p, s, 900, 1800, 260, 0, 0, 0.5), 60, 1);
        foreach (var (sd, nm) in new[] { (Seed, "ct-arc"), (1ul, "ct-sealed-arc") })
        {
            await Shot(nm, (w, p, s) => { var (x0, x1, z0, z1) = Arc(w); Fly(w, p, s, x1 + 700, z1 + 500, 380, (x0 + x1) / 2, (z0 + z1) / 2, 0.5); }, 60, sd);
            await Shot(nm + "-under", (w, p, s) => { var (x0, x1, z0, z1) = Arc(w); double x = Math.Round((x0 + (x1 - x0) / 3) / StarSystem.CityPitch) * StarSystem.CityPitch + 4; Afoot(w, p, s, x, z0 - 40, x, z0 + 120, 0.5); }, 60, sd);
            await Shot(nm + "-night", (w, p, s) => { var (x0, x1, z0, z1) = Arc(w); Fly(w, p, s, x1 + 700, z1 + 500, 380, (x0 + x1) / 2, (z0 + z1) / 2, -0.3); }, 60, sd);
        }
        await Shot("ct-high", (w, p, s) => Fly(w, p, s, 9000, 14000, 3500, 0, 0, 0.45), 60, Seed);
        await Shot("ct-dusk", (w, p, s) => Fly(w, p, s, 900, 1800, 260, 0, 0, 0.02), 60, Seed);
        await Shot("ct-night", (w, p, s) => Fly(w, p, s, 3000, 6000, 900, 0, 0, -0.3), 60, Seed);
        await Shot("ct-street-night", (w, p, s) => Afoot(w, p, s, 4, -700, 0, -2000, -0.3), 60, Seed);
        await Shot("ct-corner-night", (w, p, s) => Afoot(w, p, s, 128, -350, 600, -520, -0.3), 60, Seed);
        await Shot("ct-front", (w, p, s) => Afoot(w, p, s, 127, -340, 160, -322, 0.5), 60, Seed);
        await Shot("ct-front-night", (w, p, s) => Afoot(w, p, s, 127, -340, 160, -322, -0.3), 60, Seed);
        foreach (var (nm, kind) in new[] { ("ct-flats", 2), ("ct-works", 4) }) foreach (var (tn, el) in new[] { ("", 0.5), ("-night", -0.3) })
            await Shot(nm + tn, (w, p, s) => { var (x, z) = Find(w, kind); Afoot(w, p, s, x, z, x + 14, z + 30, el); }, 60, Seed);
        foreach (var (nm, kind, up) in new[] { ("ct-roof", 2, 70.0), ("ct-roof-works", 4, 50.0), ("ct-roof-offices", 1, 130.0) })
            await Shot(nm, (w, p, s) => { var (x, z) = Find(w, kind); Fly(w, p, s, x - 40, z - 40, up, x + 120, z + 120, 0.6); }, 60, Seed);
    }
}
