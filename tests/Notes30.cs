using ColdBlack.Sim;

/// <summary>What the 30 December playtest notes found.</summary>
static class Notes30Tests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static World Test(string name, out Player p, out Ship s, ulong seed = 7) { var w = World.Create(seed, "T", false, true); p = w.Players[0]; w.Submit(p.Id, new CCheat("test " + name)); w.Tick(); s = w.Mine(p)!; w.Events.Clear(); return w; }
    static World AtCamp(out Player p, out Ship s, out SiteDef camp)
    {
        var w = World.Create(7, "T", false, true); p = w.Players[0]; camp = w.Sys.Sites.First(x => x.Type == "Outpost"); w.Submit(p.Id, new CCheat("dock " + camp.Name)); Run(w, 3); s = w.Mine(p)!;
        var d = w.DefOf(camp); p.Frame = camp.Id; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.SuitOn = true; p.Pos = d.Rooms[0].Box.Center.With(1, d.Rooms[0].Box.Min.Y + 0.05); return w;
    }
    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("set-down: asked for low over a moon's hills and still moving fast, she clears the rises ahead and lands unhurt", () =>
        {
            for (int k = 0; k < 6; k++)
            {
                var w = Test("outcrop", out _, out var s); Run(w, 3); int i = w.Over(s.Pos); var b = w.Sys.Bodies[i]; var up = (s.Pos - w.BodyNow[i]).Norm(); var e = up.Perp(); var f = up.Cross(e); double a = Math.Tau * k / 6; var way = e * Math.Cos(a) + f * Math.Sin(a);
                s.Pos += way * 3000 * (1 + k % 3); up = (s.Pos - w.BodyNow[i]).Norm(); way = (way - up * way.Dot(up)).Norm(); s.Pos = w.BodyNow[i] + up * (b.R + b.Land!.Surf(w.BodyRot(i, w.Now).Inv() * up, 2) + 80); s.Vel = s.RefVel + way * 60; s.Rot = Quat.Look(way, up); s.Hull = 100; w.SetAutopilot(s, 4);
                for (int t = 0; t < 60 * 240 && !s.Landed && !s.Destroyed; t++) { w.Tick(); w.Events.Clear(); } Is(s.Landed && s.Hull > 99.9, $"heading {k}: landed {s.Landed}, hull {s.Hull:0}, autopilot {s.Autopilot} {s.ApNote}; {(w.OverGround(s) is { } g ? $"{g.alt:0} m up, {g.hs:0.0} m/s along" : "")}; {string.Join(" | ", s.Log.TakeLast(4))}");
            }
        });
        T("outcrops: set as the course from low over a moon, the autopilot sets her down beside it", () =>
        {
            var w = Test("outcrop", out _, out var s); Run(w, 3); var id = w.Charted.Where(x => w.PlaceOf(x) is { Kind: "outcrop" }).OrderBy(x => (w.PosOf(x) - s.Pos).Length).FirstOrDefault(); Is(id != null, "none charted from 1,500 m"); s.Target = id!; w.SetAutopilot(s, 4);
            for (int t = 0; t < 60 * 400 && !s.Landed; t++) { w.Tick(); w.Events.Clear(); } Is(s.Landed && (w.PosOf(id!) - s.Pos).Length < 200, $"landed {s.Landed}, {(w.PosOf(id!) - s.Pos).Length:0} m away");
        });
        T("counters: talking to whoever keeps one opens it", () =>
        {
            var w = World.Create(7, "T", false, true); var got = new Dictionary<Fx, int>(); foreach (var st in w.Sys.Sites.Where(x => x.Def == "station")) { var d = w.DefOf(st); foreach (var f in d.Fixtures.Where(f => f.Kind == Fx.Npc)) if (World.Serves(d, f) is { } k) { got[k] = got.GetValueOrDefault(k) + 1; Is(d.Fixtures.Any(x => x.Kind == k), $"{f.Name} at {st.Name} opens {k}, which is not there"); } }
            foreach (var k in new[] { Fx.Market, Fx.Clinic, Fx.Berths, Fx.Finance }) Is(got.GetValueOrDefault(k) > 0, $"nobody opens {k}");
        });
        T("docked: a ship that landed on a world with bad air takes no reading of it into a station", () => { var w = World.Create(7, "T", false, true); var s = w.Ships[0]; s.OutFoul = true; Is(s.Dock == DockState.Docked || s.Good(-1) == 0, "open air read as fit"); s.Dock = DockState.Docked; Is(s.Good(-1) == s.ExtP, "a station's air read as unfit"); });
        T("rovers: brought out of a ship docked at a camp by its crane, from the hold or the berth desk, and loaded again", () =>
        {
            var w = AtCamp(out var p, out var s, out var camp); s.Cargo.Clear(); s.Cargo["rover"] = 1; Is(w.BerthedHere(p, camp.Id) == s && w.ParkedHere(p, camp.Id) == null, "ship not known at the desk");
            w.Submit(p.Id, new CTrade("setout", "rover")); w.Tick(); Is(w.Rovers.Count == 1 && s.Cargo.GetValueOrDefault("rover") == 0 && w.Rovers[0].Frame == camp.Ground, "not set out: " + string.Join(" / ", w.Events.Select(e => e.Text)));
            var v = w.Rovers[0]; Is(w.DefOf(camp).RoomAt(v.Pos + D3.Up * 0.5) < 0 && w.ParkedHere(p, camp.Id) == v, "not where the crane reaches"); w.Submit(p.Id, new CTrade("takein")); w.Tick(); Is(w.Rovers.Count == 0 && s.Cargo.GetValueOrDefault("rover") == 1, "not loaded again");
        });
        T("rovers: turned right round in a few seconds on a small moon, slow or at full speed", () =>
        {
            foreach (var (kind, top) in new[] { ("rover", 2.0), ("rover", 6), ("rover", 12), ("bike", 12) })
            {
                var w = AtCamp(out var p, out var s, out var camp); s.Cargo.Clear(); s.Cargo[kind] = 1; w.Submit(p.Id, new CTrade("setout", kind)); w.Tick(); var v = w.Rovers[0]; int gb = w.GroundBody(camp.Ground); double g = w.GroundG(gb);
                v.Pos += new D3(0, 0, -150); v.Pos = v.Pos.With(1, w.Floor(v.Frame, v.Pos)); p.Frame = v.Frame; p.Pos = v.Pos; p.Rot = v.Rot; p.Vel = (v.Rot * D3.Forward).With(1, 0).Norm() * top; p.Rides = v.Id; v.Rider = p.Id; p.Walking = false; p.Grounded = 3; p.SuitOn = true;
                double turned = 0, t = 0, far = 0, air = 0; var at = p.Pos; var f = (p.Rot * D3.Forward).With(1, 0).Norm();
                for (; t < 20 && turned < Math.PI; t += World.Dt) { double sp = p.Vel.With(1, 0).Length; w.Submit(p.Id, new CInput(new() { X = 1, Z = sp < top ? -1 : 0 })); w.Tick(); var n = (p.Rot * D3.Forward).With(1, 0).Norm(); if (p.Grounded == 0) air += World.Dt; turned += Math.Acos(Math.Clamp(f.Dot(n), -1, 1)); f = n; far = Math.Max(far, (p.Pos - at).With(1, 0).Length); }
                Console.WriteLine($"        {kind}, {top:0} m/s at {g:0.0} m/s²: right round in {t:0.0} s, {far:0} m across, {air:0.0} s of it off the ground"); Is(p.Rides == v.Id && t < 7, $"{t:0.0} s to turn round at {top} m/s");
            }
        });
    }
}
