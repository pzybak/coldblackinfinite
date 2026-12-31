using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the ground: coming down to the first landable moon from a thousand kilometres to fifty metres, in the seat and from outside. `tools/shots.sh OUT gr-`.</summary>
public partial class Tester
{
    /// <summary>Puts the ship over the first landing target, the sun 24° up behind the pilot's right shoulder, nose along the ground and tipped down by pitch, still against the ground.</summary>
    static void OverMoon(World w, Player p, Ship s, double alt, double pitch, bool seat = true)
    {
        var b = w.FirstLanding()!; int i = b.Id; var c = w.BodyNow[i]; var sun = (w.BodyNow[0] - c).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = (sun * Math.Cos(1.15) + side * Math.Sin(1.15)).Norm();
        var along = (sun - up * sun.Dot(up)).Norm().Cross(up).Norm(); /* across the sun's line, so it falls from the side */ double g = b.Land.Height(w.BodyRot(i, w.Now).Inv() * up);
        s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + up * (b.R + g + alt); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); s.Rot = Quat.Look(along * Math.Cos(pitch) - up * Math.Sin(pitch), up); s.Assist = true; s.Throttle = 0; s.AngVel = D3.Zero; s.Target = w.Sys.Ref(b);
        if (seat) { p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
    }
    void GroundStats(string n) => GD.Print($"   {n}: {GroundView.Built} chunks built, {GroundView.BuildMs / Math.Max(1, GroundView.Built):0.0} ms each on a worker, {GroundView.Shown} shown");
    async Task Grounds()
    {
        foreach (var (n, alt, pitch) in new[] { ("gr-1000km", 1000e3, 0.8), ("gr-450km", 450e3, 0.45), ("gr-300km", 300e3, 0.4), ("gr-50km", 50e3, 0.3), ("gr-5km", 5e3, 0.25), ("gr-500m", 500, 0.2), ("gr-50m", 50, 0.12), ("gr-10m", 10, 0.05) })
        { GroundView.Built = 0; GroundView.BuildMs = 0; await Shot(n, (w, p, s) => OverMoon(w, p, s, alt, pitch), 30); GroundStats(n); }
        // outside, a body falls away from a ship that is holding herself up, so both are put back once the ground is built
        foreach (var (n, alt, from, look) in new[] { ("gr-out", 40.0, new D3(14, 9, 26), new D3(0, -2, 0)), ("gr-high", 3e3, new D3(0, 4, 30), new D3(0, -300, -900)) })
        { void Put(World w, Player p, Ship s) { OverMoon(w, p, s, alt, 0.05, false); Float(p, w, s.Id, from, look); } await Shot(n, Put, 30, 7, () => Put(M.W!, M.P, M.W!.Ships[0])); GroundStats(n); }
        // set down: from outside, on foot by the airlock ladder, and from the seat
        await Shot("gr-landed-out", (w, p, s) => Afoot(w, p, s, new(-15, 0, -24), new(0, 0.3, 1)), 40); GroundStats("gr-landed-out");
        await Shot("gr-landed-foot", (w, p, s) => Afoot(w, p, s, new(9, 0, 4.5), new(2.9, 0.3, 0.1)), 40);
        await Shot("gr-landed-feet", (w, p, s) => Afoot(w, p, s, new(-15, 0, -24), new(-15, -1.6, -27)), 40);
        await Shot("gr-landed-walk", (w, p, s) => Afoot(w, p, s, new(-15, 0, -24), new(-60, -4, -50)), 40);
        await Shot("gr-landed-rock", (w, p, s) => { Afoot(w, p, s, new(-15, 0, -24), new(0, 0, 0)); ByRock(w, p); }, 40); GD.Print($"   {RockView.Count} rocks");
        await Shot("gr-rover-out", (w, p, s) => { Afoot(w, p, s, new(-14, 0, -2), new(-9, 0.8, -12)); Parked(w, p, s, new(-9, 0, -12)); }, 50);
        await Shot("gr-rover-tray", (w, p, s) => { Afoot(w, p, s, new(-10.8, 0, -8.2), new(-9, 0.7, -10.9)); var v = Parked(w, p, s, new(-9, 0, -12)); v.Tray.Add(new Drop { Big = "extractor", Pos = new(0, World.TrayFloor, World.TrayFront + 0.4) }); }, 50);
        await Shot("gr-rover-tray2", (w, p, s) => { Afoot(w, p, s, new(-10.8, 0, -8.2), new(-9, 0.7, -10.9)); var v = Parked(w, p, s, new(-9, 0, -12)); foreach (var (k, ore) in new[] { (0, "ferrite"), (1, "cuprite") }) v.Tray.Add(new Drop { Big = World.Canister, Items = { [ore] = 10 }, Pos = new(0, World.TrayFloor, World.TrayFront + 0.22 + k * 0.44) }); }, 50);
        await Shot("gr-rover-turn", (w, p, s) => { Afoot(w, p, s, new(-13.5, 0, -14), new(-8.5, 0.5, -13)); var v = Parked(w, p, s, new(-9, 0, -12)); var d = Other(w, "Driver", v.Frame, v.Pos, 0, q => { q.Walking = false; q.SuitOn = true; q.Rides = v.Id; q.Rot = v.Rot; q.Grounded = 3; }); v.Rider = d.Id; w.Submit(d.Id, new CInput(new() { X = 1, Z = -1 })); }, 40);
        await Shot("gr-rover-pair", (w, p, s) => { Afoot(w, p, s, new(-5.5, 0, -15.5), new(-9, 1.1, -12)); var v = Parked(w, p, s, new(-9, 0, -12)); var d = Other(w, "Driver", v.Frame, v.Pos, 0, q => { q.Walking = false; q.Rot = v.Rot; q.Grounded = 3; q.Rides = v.Id; q.God = false; }); v.Rider = d.Id; var r = Other(w, "Rider", v.Frame, v.Pos + v.Rot * World.SeatGap, 0, q => { q.Walking = false; q.Rot = v.Rot; q.Grounded = 3; q.Rides = v.Id; q.God = false; }); v.Passenger = r.Id; }, 50);
        await Shot("gr-rover-passenger", (w, p, s) => { Afoot(w, p, s, new(-14, 0, -2), new(-9, 0.8, -12)); var v = Parked(w, p, s, new(-9, 0, -12)); var d = Other(w, "Driver", v.Frame, v.Pos, 0, q => { q.Walking = false; q.Rot = v.Rot; q.Grounded = 3; q.Rides = v.Id; q.God = false; }); v.Rider = d.Id; p.Frame = v.Frame; p.Pos = v.Pos + v.Rot * World.SeatGap; p.Rot = v.Rot; p.Walking = false; p.Grounded = 3; p.Pitch = -0.15; p.Look = 0.45; p.Rides = v.Id; v.Passenger = p.Id; }, 50);
        await Shot("gr-bike-out", (w, p, s) => { Afoot(w, p, s, new(-11.5, 0, -14.5), new(-9, 0.6, -12)); Parked(w, p, s, new(-9, 0, -12), "bike"); Parked(w, p, s, new(-5, 0, -13)); }, 50);
        await Shot("gr-bike-side", (w, p, s) => { Afoot(w, p, s, new(-12.2, 0, -12), new(-9, 0.6, -12)); Parked(w, p, s, new(-9, 0, -12), "bike"); }, 50);
        await Shot("gr-bike-seat", (w, p, s) => { Afoot(w, p, s, new(-14, 0, -2), new(-9, 0.8, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "bike"); p.Frame = v.Frame; p.Pos = v.Pos; p.Rot = v.Rot; p.Walking = false; p.Grounded = 3; p.Pitch = -0.28; p.Look = 0; p.Rides = v.Id; v.Rider = p.Id; }, 50);
        await Shot("gr-bike-ridden", (w, p, s) => { Afoot(w, p, s, new(-12.5, 0, -14), new(-9, 0.9, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "bike"); var d = Other(w, "Rider", v.Frame, v.Pos, 0, q => { q.Walking = false; q.Rot = v.Rot; q.Grounded = 3; q.Rides = v.Id; q.God = false; }); v.Rider = d.Id; }, 50);
        void BaseAt(World w, Player p, Ship s) { w.Modules.Clear(); Module M(string k, D3 at, int turn) { var g = s.LandPos + s.LandRot * at; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = s.LandedAt, Pos = new D3(g.X, 0, g.Z), Turn = turn, At = w.Now, Name = "Tester's base" }; m.Pos = m.Pos.With(1, w.Floor(m.Frame, m.Pos)); w.Modules.Add(m); return m; }
            var c = M("core", new(-14, 0, -16), 1); M("battery", new(-14, 0, -12.5), 1); M("battery", new(-14, 0, -19.5), 1); M("solar", new(-20, 0, -12), 1); M("solar", new(-20, 0, -17), 1); M("solar", new(-20, 0, -22), 1); var ch = M("charger", new(-12.5, 0, -23), 0); ch.Cells = 2; ch.Part = 0.4;
            var hb = M("hab", new(-4, 0, -27), 0); hb.Gas = 46; hb.In = true; hb.LockP = 1; var tk = M("tanks", new(-9, 0, -30), 0); tk.Air = 140; M("icedrill", new(-17.5, 0, -28), 0).Ice = 180; M("melter", new(-14.5, 0, -28.5), 0).Water = 120; M("electrolyser", new(-15, 0, -31.8), 0);
            foreach (var m in w.Modules) if (m.Kind != "solar") m.Charge = m.Def.Store * 0.62; c.Gen = 7.9; c.Draw = 2.1; }
        static (D3 at, D3 look) HabView(World w, double x, double z, double lx, double ly, double lz) { var h = w.Modules.First(m => m.Kind == "hab"); D3 T(double a, double b, double c) => h.Pos + (h.Turn & 3) switch { 0 => new D3(a, b, c), 1 => new D3(c, b, -a), 2 => new D3(-a, b, -c), _ => new D3(-c, b, a) }; return (T(x, 0, z), T(lx, ly, lz)); }
        await Shot("gr-base-ice", (w, p, s) => { Afoot(w, p, s, new(-11.2, 0, -25.2), new(-15.8, 0.9, -29.8)); BaseAt(w, p, s); }, 120);
        await Shot("gr-hab-out", (w, p, s) => { Afoot(w, p, s, new(-6, 0, -10), new(-17, 1.0, -17)); BaseAt(w, p, s); var (at, lk) = HabView(w, 4.5, 7.5, 0, 1.2, 0); p.Pos = at.With(1, w.Floor(p.Frame, at)); Aim2(p, lk); }, 120);
        await Shot("gr-hab-in", (w, p, s) => { Afoot(w, p, s, new(-6, 0, -10), new(-17, 1.0, -17)); BaseAt(w, p, s); var (at, lk) = HabView(w, 1.8, 0.4, -1.8, 0.7, -1.9); p.Pos = at.With(1, w.Floor(p.Frame, at)); p.SuitOn = false; Aim2(p, lk); }, 120);
        await Shot("gr-hab-lock", (w, p, s) => { Afoot(w, p, s, new(-6, 0, -10), new(-17, 1.0, -17)); BaseAt(w, p, s); var h = w.Modules.First(m => m.Kind == "hab"); h.In = false; h.Out = true; h.LockP = 0; var (at, lk) = HabView(w, 0, 1.2, 0, 1.4, 4); p.Pos = at.With(1, w.Floor(p.Frame, at)); Aim2(p, lk); }, 120);
        await Shot("gr-base", (w, p, s) => { Afoot(w, p, s, new(-6, 0, -10), new(-17, 1.0, -17)); BaseAt(w, p, s); }, 120);
        await Shot("gr-base-console", (w, p, s) => { Afoot(w, p, s, new(-6, 0, -10), new(-14, 1.45, -16)); BaseAt(w, p, s); var c = w.Modules[0]; var fr = (c.Turn & 3) switch { 0 => new D3(0, 0, 1), 1 => new D3(1, 0, 0), 2 => new D3(0, 0, -1), _ => new D3(-1, 0, 0) }; p.Pos = (c.Pos + fr * 1.9).With(1, w.Floor(p.Frame, c.Pos + fr * 1.9)); Aim2(p, c.Pos + fr * 0.7 + new D3(0, 1.4, 0)); }, 60);
        await Shot("gr-base-ghost", (w, p, s) => { Afoot(w, p, s, new(-14, 0, -6), new(-14, 0.3, -2)); BaseAt(w, p, s); p.Load = new Drop { Big = "kit_solar", Items = new() { ["kit_solar"] = 1 } }; }, 60);
        await Shot("gr-hauler-out", (w, p, s) => { Afoot(w, p, s, new(-15.5, 0, -19), new(-9, 1.4, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "hauler"); for (int k = 0; k < 5; k++) v.Tray.Add(new Drop { Big = "crate", Items = new() { ["crate"] = 1 }, Pos = new(0, v.Def.TrayFloor, v.Def.TrayFront + 0.21 + k * 0.42) }); }, 50);
        await Shot("gr-hauler-front", (w, p, s) => { Afoot(w, p, s, new(-3.5, 0, -18.5), new(-9, 1.4, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "hauler"); for (int k = 0; k < 5; k++) v.Tray.Add(new Drop { Big = "crate", Items = new() { ["crate"] = 1 }, Pos = new(0, v.Def.TrayFloor, v.Def.TrayFront + 0.21 + k * 0.42) }); }, 50);
        await Shot("gr-hauler-side", (w, p, s) => { Afoot(w, p, s, new(-15, 0, -16), new(-9, 1.4, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "hauler"); for (int k = 0; k < 5; k++) v.Tray.Add(new Drop { Big = "crate", Items = new() { ["crate"] = 1 }, Pos = new(0, v.Def.TrayFloor, v.Def.TrayFront + 0.21 + k * 0.42) }); }, 50);
        await Shot("gr-hauler-cab", (w, p, s) => { Afoot(w, p, s, new(-14, 0, -2), new(-9, 0.8, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "hauler"); p.Frame = v.Frame; p.Pos = v.Pos; p.Rot = v.Rot; p.Walking = false; p.Grounded = 3; p.Pitch = -0.2; p.Look = 0.25; p.Rides = v.Id; v.Rider = p.Id; }, 50);
        await Shot("gr-hauler-back", (w, p, s) => { Afoot(w, p, s, new(-11, 0, -4), new(-9, 1.4, -12)); var v = Parked(w, p, s, new(-9, 0, -12), "hauler"); var d = Other(w, "Driver", v.Frame, v.Pos, 0, q => { q.Walking = false; q.Rot = v.Rot; q.Grounded = 3; q.Rides = v.Id; q.God = false; }); v.Rider = d.Id; for (int k = 0; k < 3; k++) v.Tray.Add(new Drop { Big = "crate", Items = new() { ["crate"] = 1 }, Pos = new(0, v.Def.TrayFloor, v.Def.TrayFront + 0.21 + k * 0.42) }); }, 50);
        await Shot("gr-rover-seat", (w, p, s) => { Afoot(w, p, s, new(-14, 0, -2), new(-9, 0.8, -12)); var v = Parked(w, p, s, new(-9, 0, -12)); p.Frame = v.Frame; p.Pos = v.Pos; p.Rot = v.Rot; p.Walking = false; p.Grounded = 3; p.Pitch = -0.32; p.Look = 0.15; p.Rides = v.Id; v.Rider = p.Id; p.Jobs.Add(new Contract { Id = "x", Kind = "stake", Qty = 1, Site = w.PlacesNear(w.GroundBody(s.LandedAt), w.BodyRot(w.GroundBody(s.LandedAt), w.BodyAt).Inv() * (s.Pos - w.BodyNow[w.GroundBody(s.LandedAt)]).Norm(), 80000)[0].Id, To = w.Sys.Sites.First(x => x.Type == "Outpost").Id, Expires = 1e9 }); }, 50);
        await Shot("gr-landed-seat", (w, p, s) => { OnMoon(w, s); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = -0.12; }, 40);
        foreach (var (tn, past) in new[] { ("day", -0.02), ("edge", 0.004), ("dusk", 0.012), ("night", 0.03) }) await Shot($"gr-terminator-{tn}", (w, p, s) =>
        {   /* flying low across the line between day and night on the first moon, looking back toward the sun: the ground still in the sun stays lit when the eye is in the dark */
            var b = w.FirstLanding()!; int i = b.Id; var c = w.BodyNow[i]; var sun = (w.BodyNow[0] - c).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = (side * Math.Cos(past) - sun * Math.Sin(past)).Norm(); double g = b.Land.Surf(w.BodyRot(i, w.Now).Inv() * up);
            s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + up * (b.R + g + 1500); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); var toSun = (sun - up * sun.Dot(up)).Norm(); s.Rot = Quat.Look(toSun * 0.99 - up * 0.12, up); s.Assist = true; s.Throttle = 0; s.AngVel = D3.Zero; p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = s.Def.Seat; p.Rot = Quat.Identity; p.Pitch = 0;
        }, 40);
        await GroundStars();
    }
    /// <summary>An outpost from its ship, and inside. `tools/shots.sh OUT op-`. Takes whichever outpost has the sun highest.</summary>
    async Task Outposts()
    {
        SiteDef Op(World w) => w.Sys.Sites.First(x => x.Type == "Outpost");
        /// <summary>Waits whole hours until the sun stands high over the outpost, mid-morning.</summary>
        void Noon(World w, Player p) { var st = Op(w); var g = w.Spot(st.Ground)!; var sun = (w.BodyNow[0] - w.BodyNow[g.Body]).Norm(); int h = Enumerable.Range(1, 72).MaxBy(k => (w.BodyRot(g.Body, w.Now + k * 3600) * g.Rot * new D3(0.5, 1, 0).Norm()).Dot(sun)); w.Debug = true; w.Submit(p.Id, new CCheat("time " + h)); w.Tick(); }
        void At(World w, Player p, Ship s, D3 at, D3 look) { var st = Op(w); var r = w.SiteRot(st); foreach (var t in w.Econ.Traders) if (t.Port == st.Id) { t.Port = ""; t.Bay = -1; t.Call = Visit.Away; t.Eta = 1e9; } s.Bay = 0; s.Dock = DockState.Docked; s.DockedAt = st.Id; s.BayP = 1; s.Tube = 0; s.Pos = w.SiteNow[st.Id].pos + r * w.BayOf(s).Ship; s.Rot = r * w.BayOf(s).Rot; p.Frame = st.Id; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = at; Aim2(p, look); }
        void Fly(World w, Player p, Ship s, D3 at, D3 look) { Noon(w, p); var st = Op(w); var r = w.SiteRot(st); var c = w.SiteNow[st.Id].pos; s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + r * at; s.Vel = s.RefVel = w.SurfaceVel(w.GroundOf(st), s.Pos, w.Now); s.Rot = Quat.Look(r * (look - at), r * D3.Up); s.Safe = true; p.Frame = s.Id; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
        await Shot("op-out", (w, p, s) => Fly(w, p, s, new(150, 90, 110), new(0, 4, 0)), 40); await Shot("op-charger", (w, p, s) => { At(w, p, s, new(12, 0.02, -30), new(12, 1, -40)); Noon(w, p); p.Frame = Op(w).Ground; p.Pos = new(3.6, 0.3, -40.5); p.SuitOn = true; Aim2(p, new(0, 0.9, -34.6)); }, 90); await Shot("op-pads", (w, p, s) => Fly(w, p, s, new(60, 80, -70), new(-8, 14, -10)), 40); await Shot("op-hab", (w, p, s) => Fly(w, p, s, new(70, 45, -50), new(22, 0, -4)), 40);
        foreach (var (n, at, look) in new (string, D3, D3)[] { ("op-ready", new(12, 0.02, -9), new(14.5, 1.4, 6)), ("op-lockers", new(11, 0.02, 24), new(16, 1.4, 28)), ("op-mess", new(17.6, 0.02, -6), new(29, 1.4, 2)), ("op-store", new(24.2, 0.02, -4.5), new(29.5, 1.5, -6.5)), ("op-bunk", new(20, 0.02, 12), new(17, 1.0, 18)), ("op-sick", new(20, 0.02, -10.4), new(23, 0.8, -15.5)) })
            await Shot(n, (w, p, s) => At(w, p, s, at, look), 60);
        await Shot("op-lock", (w, p, s) => { At(w, p, s, new(12, 0.02, -34.9), new(12, 1.2, -37.6)); var l = w.Econ.St(Op(w).Id).Lock; l.Out = true; l.In = false; l.P = 0; p.SuitOn = true; }, 60);
        await Shot("op-porch", (w, p, s) => { At(w, p, s, new(12, 0.02, -30), new(12, 1, -40)); Noon(w, p); p.Frame = Op(w).Ground; p.Pos = new(16, 0.3, -50); p.SuitOn = true; Aim2(p, new(12, 1.4, -37)); }, 90);
        await Shot("op-hire", (w, p, s) => { At(w, p, s, new(12, 0.02, -30), new(12, 1, -40)); Noon(w, p); p.Credits = 4000; w.Submit(p.Id, new CTrade("hire")); w.Tick(); if (w.HiredBy(p) is not { } v) return; p.Frame = v.Frame; p.Walking = true; p.SuitOn = true; p.Pos = v.Pos + v.Rot * new D3(-4.5, 0, -5); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, v.Pos + v.Rot * new D3(0, 0.6, 0)); }, 90);
        await Shot("op-hire-desk", (w, p, s) => { At(w, p, s, new(12, 0.02, -30), new(12, 1, -40)); p.Credits = 4000; w.Submit(p.Id, new CTrade("hire")); w.Tick(); if (w.HiredBy(p) is { } v) v.HiredAt -= 2.4 * 3600; }, 20, 7, () => M.Ui.Service("berths", 0));
        await Shot("op-plan", (w, p, s) => At(w, p, s, new(24.2, 0.02, -4.5), new(29.5, 1.5, -6.5)), 20, 7, () => M.Ui.Plan());
        await Shot("op-bay", (w, p, s) => { At(w, p, s, new(0, 0, 0), new(1, 0, 0)); InBay(w, s, p, 13, -9.5, new(-2, 3.4, -2)); }, 60);
    }
    /// <summary>A giant's cloud tops from above, and inside them. `tools/shots.sh OUT giant-`.</summary>
    async Task Giants()
    {
        void In(World w, Player p, Ship s, double alt) { var g = w.Sys.Bodies.First(Air.Giant); int i = g.Id; var c = w.BodyNow[i]; var sun = (w.BodyNow[0] - c).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = (sun * 0.5 + side).Norm(); s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + up * (g.R + alt); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); s.Rot = Quat.Look((sun - up * sun.Dot(up)).Norm() - up * 0.15, up); s.Safe = true; p.Frame = s.Id; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
        await Shot("giant-top", (w, p, s) => In(w, p, s, 20000), 40); await Shot("giant-in", (w, p, s) => In(w, p, s, -30000), 40);
    }
    /// <summary>Things on the ground worth landing for. `tools/shots.sh OUT pl-`.</summary>
    async Task Places()
    {
        static Place Near(World w, Ship s) { int i = w.GroundBody(s.LandedAt); return w.PlacesNear(i, w.BodyRot(i, w.BodyAt).Inv() * (s.Pos - w.BodyNow[i]).Norm(), 80000)[0]; }
        void By(World w, Player p, Ship s, double dist, double ang, double lift)
        {
            OnMoon(w, s); var pl = Near(w, s); var d = w.PlaceDef(pl); var k = d.Rocks[0]; p.Seated = false; p.SuitOn = true; p.Frame = pl.Id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero;
            p.Pos = k.Pos + new D3(Math.Cos(ang), 0, Math.Sin(ang)) * (k.R + dist); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, k.Pos + new D3(0, lift, 0)); w.Charted.Add(pl.Id);
        }
        await Shot("pl-outcrop", (w, p, s) => By(w, p, s, 9, 0.6, 1.5), 40);
        void SeamBase(World w, Player p, Ship s, bool padView, double padAt = 2)
        {
            OnMoon(w, s); var pl = Near(w, s); var f = w.FrameDef(pl.Id).Fixtures.First(x => x.Kind == Fx.Ore); w.Rigs.Add(new Rig { Id = w.Rigs.Count + 1, Owner = p.Id, OwnerName = p.Name, Site = pl.Id, Seam = f.Id, Kind = f.Idx, At = w.Now, Power = 3600 }); w.Charted.Add(pl.Id); w.Modules.Clear();
            var c0 = f.Box.Center + f.Face.With(1, 0).Norm() * 16; Module M(string k, D3 off, int turn) { var at = c0 + off; var sz = ModuleDef.Of(k).Size; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = pl.Id, Pos = at.With(1, w.FootSpan(pl.Id, at, (turn & 1) == 1 ? new D3(sz.Z, sz.Y, sz.X) : sz).hi - 0.05), Turn = turn, At = w.Now, Name = "Seam base" }; w.Modules.Add(m); return m; }
            var dir = (f.Box.Center - c0).With(1, 0).Norm(); int t = Math.Abs(dir.X) > Math.Abs(dir.Z) ? (dir.X > 0 ? 3 : 1) : (dir.Z > 0 ? 2 : 0);
            M("computer", new D3(-dir.Z, 0, dir.X) * 3 - dir * 3.5, t); var si = M("silo", D3.Zero, t); si.Ore["ferrite"] = 140; M("core", new D3(-dir.Z, 0, dir.X) * 5, t); var re = M("reactor", new D3(dir.Z, 0, -dir.X) * 5, t); re.Fuel = World.RodLife * 0.7; M("battery", new D3(-dir.Z, 0, dir.X) * 5 - dir * 4, t).Charge = 30; M("greenhouse", new D3(dir.Z, 0, -dir.X) * 6 - dir * 6, t); M("melter", new D3(-dir.Z, 0, dir.X) * 9 - dir * 6, t).Water = 80; M("refinery", new D3(-dir.Z, 0, dir.X) * 5 + dir * 4, t).Bin["steel"] = 12; M("pad", new D3(-dir.Z, 0, dir.X) * 7 - dir * 15, t).Part = padAt; var dr = M("drone", new D3(dir.Z, 0, -dir.X) * 9 + dir * 2, t); foreach (var m in w.Modules) m.Wear = 0.3; si.Wear = 0.7; dr.Tend = si.Id;
            p.Seated = false; p.SuitOn = true; p.Frame = pl.Id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; var side = new D3(-dir.Z, 0, dir.X); p.Pos = c0 + dir * 6 - side * 13; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, c0 + dir * 7 + new D3(0, 0.6, 0));
            if (padView) { var pc = c0 + side * 7 - dir * 15; p.Pos = pc - dir * 9 - side * 6; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, pc + new D3(0, 0.2, 0)); }
        }
        await Shot("pl-base-silo", (w, p, s) => SeamBase(w, p, s, false), 120);
        await Shot("pl-base-pad", (w, p, s) => SeamBase(w, p, s, true, 0), 120);
        await Shot("pl-base-wear", (w, p, s) => { SeamBase(w, p, s, false); var si = w.Modules.First(m => m.Kind == "silo"); si.Wear = 0.9; var fr = si.Pos + World.Turned(si, new D3(1.5, 0, 4.5)); p.Pos = fr.With(1, w.Floor(p.Frame, fr)); Aim2(p, si.Pos + new D3(0, 1.3, 0)); }, 60);
        await Shot("pl-base-leave", (w, p, s) => { SeamBase(w, p, s, false); var core = w.Modules.First(m => m.Kind == "core"); foreach (var n in new[] { "Tam Ilesco", "Vesna Orr" }) { var q = w.Join(n); w.Connect(q, true); } core.Allow.Add(w.Players[^1].Id); }, 30, 7, () => M.Ui.Service("base", M.W!.Modules.First(m => m.Kind == "core").Id));
        await Shot("pl-base-pc", (w, p, s) => { SeamBase(w, p, s, false); var pc = w.Modules.First(m => m.Kind == "computer"); var fr = pc.Pos + World.Turned(pc, new D3(1.2, 0, 2.6)); p.Pos = fr.With(1, w.Floor(p.Frame, fr)); Aim2(p, pc.Pos + new D3(0, 0.9, 0)); }, 60);
        await Shot("pl-base-term", (w, p, s) => { SeamBase(w, p, s, false); var pc = w.Modules.First(m => m.Kind == "computer"); var fr = pc.Pos + World.Turned(pc, new D3(0, 0, 1.2)); p.Pos = fr.With(1, w.Floor(p.Frame, fr)); Aim2(p, pc.Pos + new D3(0, 1.16, 0)); p.AtTerminal = true; p.TermAt = World.ModuleTerm + pc.Id; foreach (var ch in "stat\nmods\n") World.CompOf(pc).Term.Keys.Enqueue(ch); }, 90);
        await Shot("pl-base-lander", (w, p, s) => SeamBase(w, p, s, true, World.FreightHours - 55 / 3600.0), 60);
        await Shot("pl-base2", (w, p, s) => w.RunTest(p, "base2"), 150);
        await Shot("pl-seam", (w, p, s) => { By(w, p, s, 3, 0.6, 0); var pl = w.PlaceOf(p.Frame)!; var f = w.PlaceDef(pl).Fixtures[0]; var fl = new D3(f.Face.X, 0, f.Face.Z).Norm(); p.Pos = f.Box.Center + fl * 1.3; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, f.Box.Center); }, 40);
        void Crash(World w, Player p, Ship s, D3 at, D3 look, bool inside = false)
        {
            OnMoon(w, s); int i = w.GroundBody(s.LandedAt); var pl = w.PlacesNear(i, w.BodyRot(i, w.BodyAt).Inv() * (s.Pos - w.BodyNow[i]).Norm(), 150000).First(x => x.Kind == "crash"); var d = w.PlaceDef(pl); w.Charted.Add(pl.Id);
            p.Seated = false; p.SuitOn = true; p.Frame = pl.Id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = inside ? at : at.With(1, w.Floor(p.Frame, at)); Aim2(p, look);
        }
        await Shot("pl-crash", (w, p, s) => Crash(w, p, s, new(28, 0, 26), new(0, 1.5, 0)), 60);
        await Shot("pl-crash-scar", (w, p, s) => { Crash(w, p, s, new(28, 0, 26), new(0, 1.5, 0)); var e = w.FrameDef(p.Frame).Envelope; var at = new D3(2.5, 0, e.Max.Z + 80); p.Pos = at.With(1, w.Floor(p.Frame, at)); Aim2(p, new D3(0, e.Min.Y + 1, e.Max.Z)); }, 60);
        await Shot("pl-crash-side", (w, p, s) => Crash(w, p, s, new(-30, 0, -4), new(0, 1.5, 0)), 60);
        await Shot("pl-crash-in", (w, p, s) => { Crash(w, p, s, D3.Zero, D3.Zero, true); var d = w.FrameDef(p.Frame); var r = d.Rooms[0].Box; p.Pos = new D3(r.Center.X, r.Min.Y, r.Center.Z); Aim2(p, new D3(r.Center.X, r.Min.Y + 1.2, r.Max.Z)); }, 60);
        await Shot("pl-above", (w, p, s) => { OnMoon(w, s); var pl = Near(w, s); w.Charted.Add(pl.Id); w.TakeOff(s); var (fp, _, fr, _) = w.FramePose(pl.Id); s.Pos = fp + fr * new D3(0, 260, 420); s.Rot = Quat.Look(fp - s.Pos, fr * D3.Up); s.Vel = s.RefVel = w.SurfaceVel(pl.Body, s.Pos, w.Now); s.Landed = false; s.Target = pl.Id; p.Frame = s.Id; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }, 40);
    }
    /// <summary>Worlds with air, from far out to the ground: a wet one, a dry one and an icy one. `tools/shots.sh OUT air-`.</summary>
    async Task Airs()
    {
        foreach (var (tag, seed, kind) in new[] { ("sea", 1UL, BodyKind.Ocean), ("dry", 1UL, BodyKind.Desert), ("ice", 42UL, BodyKind.Ice) })
        {
            Body B(World w) => w.Sys.Bodies.First(b => b.Landable && b.SurfaceP > 0 && b.Kind == kind);
            void At(World w, Player p, Ship s, double alt, double pitch, double sunUp) { var b = B(w); int i = b.Id; var c = w.BodyNow[i]; var sun = (w.BodyNow[0] - c).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = w.Ashore(i, (sun * Math.Sin(sunUp) + side * Math.Cos(sunUp)).Norm()); var toSun = (sun - up * sun.Dot(up)).Norm(); var along = (toSun + up.Cross(toSun) * 0.9).Norm(); double g = b.Land.Surf(w.BodyRot(i, w.Now).Inv() * up); s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + up * (b.R + g + alt); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); s.Rot = Quat.Look(along * Math.Cos(pitch) - up * Math.Sin(pitch), up); s.Assist = true; s.Throttle = 0; s.AngVel = D3.Zero; s.Target = w.Sys.Ref(b); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = s.Def.Seat; p.Rot = Quat.Identity; p.Pitch = 0; }
            void Down(World w, Player p, Ship s, double sunUp, bool seat, D3 at, D3 look, bool toSun = false)
            {
                var b = B(w); int i = b.Id; var sun = (w.BodyNow[0] - w.BodyNow[i]).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = w.Ashore(i, (sun * Math.Sin(sunUp) + side * Math.Cos(sunUp)).Norm()); if (!w.PutDown(s, i, up, up.Cross(sun))) GD.PrintErr("FAIL  could not set the ship down"); if (seat) { p.Frame = s.Id; p.Walking = p.Seated = true; p.Pos = s.Def.Seat; p.Rot = Quat.Identity; p.Pitch = -0.05; return; }
                p.Seated = false; p.SuitOn = true; p.Frame = s.LandedAt; var g = s.LandPos + s.LandRot * at; p.Pos = new(g.X, 0, g.Z); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; if (toSun) { var (_, _, fr, _) = w.FramePose(p.Frame); var l = fr.Inv() * (w.BodyNow[0] - s.Pos).Norm(); Aim2(p, p.Pos + new D3(0, 1.6, 0) + l * 50); } else Aim2(p, s.LandPos + s.LandRot * look);
            }
            foreach (var (n, alt, pitch, el) in new[] { ("far", 30e6, 1.5, 0.6), ("8000km", 8000e3, 0.95, 0.5), ("400km", 400e3, 0.4, 0.5), ("40km", 40e3, 0.2, 0.5), ("4km", 4e3, 0.12, 0.5), ("300m", 300, 0.08, 0.5) }) await Shot($"air-{tag}-{n}", (w, p, s) => At(w, p, s, alt, pitch, el), 30, seed);
            if (tag == "sea") await Shot("air-sea-water", (w, p, s) => { At(w, p, s, 12, 0.1, 0.35); var b = B(w); int i = b.Id; var c = w.BodyNow[i]; var up0 = (s.Pos - c).Norm(); var sun = (w.BodyNow[0] - c).Norm(); for (double a = 0; a < 1; a += 0.0005) { var u = (up0 * Math.Cos(a) + up0.Cross(sun).Norm() * Math.Sin(a)).Norm(); if (b.Land.Height(w.BodyRot(i, w.Now).Inv() * u, 10) > -40) continue; s.Pos = c + u * (b.R + 12); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); var l = (sun - u * sun.Dot(u)).Norm(); s.Rot = Quat.Look(l - u * 0.12, u); break; } }, 40, seed);
            if (tag == "sea") foreach (var (wn, dz) in new[] { ("wade", 1.5), ("shallows", 0.6), ("shore", -0.4) }) await Shot($"air-sea-{wn}", (w, p, s) =>
            {   /* knee deep off the nearest shore, looking out to sea, then back at the beach */
                { var b0 = B(w); int i0 = b0.Id; var rot = w.BodyRot(i0, w.Now); var sun = (w.BodyNow[0] - w.BodyNow[i0]).Norm(); var n0 = rot.Inv() * w.Ashore(i0, (sun * Math.Sin(0.5) + sun.Cross(D3.Up).Norm() * Math.Cos(0.5)).Norm()); var ax = n0.Perp(); D3 land = n0; bool wet = false;
                  for (int st = 1; st < 40000 && !wet; st++) { var n = (n0 * Math.Cos(st * 100 / b0.R) + ax * Math.Sin(st * 100 / b0.R)).Norm(); if (b0.Land.Height(n, 1) > b0.Land.Sea + 2) land = n; if (b0.Land.Height(n, 30) < b0.Land.Sea - 2) wet = true; }
                  if (!wet) GD.PrintErr("FAIL  no sea found"); p.Seated = false; p.SuitOn = true; p.Frame = World.GroundId(i0, land, 0); p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; }
                var b = B(w); int i = b.Id; var (fp, _, fr, _) = w.FramePose(p.Frame); var c = w.BodyNow[i]; var inv = w.BodyRot(i, w.Now).Inv(); double H(D3 q) => b.Land.Height(inv * (fp + fr * q - c).Norm(), 1);
                for (int r = 20; r < 8000; r += 10) for (int k = 0; k < 48; k++) { double a = k * Math.Tau / 48; var q = new D3(Math.Cos(a) * r, 0, Math.Sin(a) * r); if (H(q) > b.Land.Sea - dz || H(q) < b.Land.Sea - dz - 0.6) continue; var o = new D3(Math.Cos(a), 0, Math.Sin(a)); p.Pos = q.With(1, w.Floor(p.Frame, q)); p.Vel = D3.Zero; Aim2(p, p.Pos + o * (wn == "shore" ? 25 : 60) + new D3(0, wn == "shallows" ? -14 : wn == "shore" ? -4 : 0.6, 0)); return; }
                { var (fq, _, _, _) = w.FramePose(p.Frame); GD.PrintErr($"FAIL  no shore near: landed {(fq - w.BodyNow[i]).Length - b.R:0} m up, ground {H(D3.Zero):0}, at 2 km {H(new(2000, 0, 0)):0} {H(new(0, 0, 2000)):0} {H(new(-2000, 0, 0)):0} {H(new(0, 0, -2000)):0}"); }
            }, 40, seed);
            await Shot($"air-{tag}-burn", (w, p, s) => { At(w, p, s, 45e3, 0.2, 0.5); s.Vel += s.Rot * D3.Forward * 3200; s.Skin = 1400; s.Assist = false; s.Safe = true; p.God = true; Float(p, w, s.Id, new(16, 8, -24), new(0, 1, 0)); }, 6, seed); await Shot($"air-{tag}-night", (w, p, s) => Down(w, p, s, -0.35, false, new(-17, 0, -26), new(0, 1, 1)), 40, seed);
            await Shot($"air-{tag}-out", (w, p, s) => Down(w, p, s, 0.6, false, new(-17, 0, -26), new(0, 1, 1)), 40, seed); await Shot($"air-{tag}-view", (w, p, s) => Down(w, p, s, 0.6, false, new(-17, 0, -26), new(-200, 8, -240)), 40, seed);
            await Shot($"air-{tag}-dusk", (w, p, s) => Down(w, p, s, 0.04, false, new(-17, 0, -26), D3.Zero, true), 40, seed); await Shot($"air-{tag}-seat", (w, p, s) => Down(w, p, s, 0.6, true, D3.Zero, D3.Zero), 40, seed);
            await Shot($"air-{tag}-crash", (w, p, s) =>
            {   /* the crash site nearest the landing, from behind her scar */
                Down(w, p, s, 0.6, false, new(-17, 0, -26), D3.Zero); int i = B(w).Id; var pl = w.PlacesNear(i, w.BodyRot(i, w.BodyAt).Inv() * (s.Pos - w.BodyNow[i]).Norm(), 600000).FirstOrDefault(x => x.Kind == "crash"); if (pl == null) { GD.PrintErr("FAIL  no crash site near"); return; }
                w.PlaceDef(pl); w.Charted.Add(pl.Id); var e = w.FrameDef(pl.Id).Envelope; p.Frame = pl.Id; var at = new D3(9, 0, e.Max.Z + 40); p.Pos = at.With(1, w.Floor(p.Frame, at)); p.Vel = D3.Zero; Aim2(p, new D3(0, e.Min.Y + 2, e.Center.Z));
            }, 60, seed);
        }
    }
    /// <summary>The tester's ship set down on the first landing target, the sun low.</summary>
    static void OnMoon(World w, Ship s) { var b = w.FirstLanding()!; var (up, along) = w.LowSun(b); if (!w.PutDown(s, b.Id, up, along)) GD.PrintErr("FAIL  could not set the ship down"); }
    /// <summary>Moves somebody on the ground to four metres from the biggest boulder within 400 m, looking at it.</summary>
    static void ByRock(World w, Player p)
    {
        int i = w.GroundBody(p.Frame); var b = w.Sys.Bodies[i]; var (fp, _, fr, _) = w.FramePose(p.Frame); var inv = w.BodyRot(i, w.BodyAt).Inv(); var l = new List<Boulder>(); for (int k = Terrain.FirstSolid; k < Terrain.RockClasses.Length; k++) b.Land.Rocks((inv * (fp - w.BodyNow[i])).Norm(), 400, k, l); if (l.Count == 0) { GD.PrintErr("FAIL  no boulders near the landing"); return; }
        var r = l.MaxBy(x => x.Wide); var at = fr.Inv() * (w.BodyNow[i] + w.BodyRot(i, w.BodyAt) * (r.N * (b.R + r.Ground)) - fp); p.Pos = at + new D3(-3, 0, 3).Norm() * (r.Wide + 4); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, at);
    }
    /// <summary>On foot on the ground beside her, at and looking at points given in her axes.</summary>
    /// <summary>A rover parked on the ground beside her, at a point in her landing axes, pointing the way she does.</summary>
    static Rover Parked(World w, Player p, Ship s, D3 at, string kind = "rover")
    {
        var g = s.LandPos + s.LandRot * at; var v = new Rover { Id = VehicleDef.Of(kind).IdTag + "1", Kind = kind, Owner = p.Id, Frame = s.LandedAt, Pos = new D3(g.X, 0, g.Z), Battery = 83 }; v.Pos = v.Pos.With(1, w.Floor(v.Frame, v.Pos)); var f = (s.LandRot * D3.Forward).With(1, 0).Norm(); v.Rot = Quat.Look(f, D3.Up); w.Rovers.RemoveAll(x => x.Id == v.Id); w.Rovers.Add(v); return v;
    }
    static void Afoot(World w, Player p, Ship s, D3 at, D3 look)
    {
        OnMoon(w, s); p.Seated = false; p.SuitOn = true; p.Frame = s.LandedAt; D3 G(D3 q) => s.LandPos + s.LandRot * q; var g = G(at); p.Pos = new(g.X, 0, g.Z); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos));
        p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; Aim2(p, G(look));
    }
}
