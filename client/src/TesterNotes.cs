using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures for looking into playtest notes: `at` stands where an F8 note was written, and the rest repeat what the 27 December notes raised.</summary>
public partial class Tester
{
    async Task NoteShots()
    {
        // CBI_AT="0.20,-0.02,-5.76,-0.06,-0.96,-0.27;..." tools/shots.sh OUT at-: the position and the look of notes made aboard the Kestrel, copied from notes.md
        int k = 0; foreach (var at in (System.Environment.GetEnvironmentVariable("CBI_AT") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var n = at.Split(',').Select(x => double.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray(); await Shot("at-" + k++, (w, p, s) => { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(n[0], 0.02, n[2]); Aim2(p, p.Eye + new D3(n[3], n[4], n[5])); });
        }
        // at-dock-N: the note about the trim by the side window, docked, with the eye moved 4 mm a step: what jumps between the pictures pops in play
        for (int i = 0; i < 5; i++) { int n = i; await Shot("at-dock-" + n, (w, p, s) => { Docked(w, s, p); p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(-0.63 + n * 0.004, 0.02, -6.89 + n * 0.004); Aim2(p, p.Eye + new D3(-0.5, -0.5, -0.45)); }); }
        // nt-low-STATION-N: coming down into a bay, as from the flight deck on 27 December: a hole in the shaft's wall, a wall drawn black until the ship was down
        await Notes30();
        // nt-snap-NAME: the world of a playtest note, seen as it was left (`CBI_SNAPS=DIR` holds the notes' JSON files; CBI_OPEN=map or pack opens that page over it)
        if (System.Environment.GetEnvironmentVariable("CBI_SNAPS") is { Length: > 0 } dir) foreach (var f in System.IO.Directory.GetFiles(dir, "*.json").Order()) await Shot("nt-snap-" + System.IO.Path.GetFileNameWithoutExtension(f), (w, p, s) => { }, 60, 7, () => { M.Ui.HudJob = ""; var sw = World.Load(System.IO.File.ReadAllText(f)); M.Start(sw, ""); if (sw.Players[0].Jobs.Count > 0) M.Ui.HudJob = sw.Players[0].Jobs[0].Id; if (Env("CBI_OPEN", "") == "map") M.Ui.Nav(); else if (Env("CBI_OPEN", "") == "pack") M.Ui.Pack(); });
        // nt-4-*: what the later 27 December notes raised. Decks with their counters, the title, the hit mark, coming down on a moon with its landing spot, and the ground redrawn for a moving sun with no hole in it
        foreach (var st in new[] { "st0", "st1", "st2", "st3", "st4" }) await Shot("nt-4-deck-" + st, (w, p, s) => { p.Frame = "home/" + st; p.Walking = true; p.Up = D3.Up; var f = w.DefOf(w.Site("home/" + st)!).Fixtures.First(x => x.Kind == Fx.Board); p.Pos = f.Box.Center with { Y = f.Box.Min.Y } + f.Face * 2; }, 40, 7, () => M.Ui.Plan());
        await Shot("nt-4-title", (w, p, s) => { p.Loan.Debt = 0; p.Loan.Released = w.Now; }, 30, 7, () => M.Ui.Title());
        foreach (int kind in new[] { 0, 2 }) await Shot("nt-4-hit-" + kind, (w, p, s) => { p.Frame = s.Id; Stand(p, 0.3, -1.9); }, 30, 7, () => { M.Hud.Struck(kind); M.Hud.SetProcess(false); });
        M.Hud.SetProcess(true); await Shot("nt-4-spot", (w, p, s) => { var b = w.FirstLanding()!; var c = w.BodyNow[b.Id]; var sun = (w.BodyNow[0] - c).Norm(); var up = (sun.Perp() + sun * 0.3).Norm(); Pilot_(p, s); s.Pos = c + up * (b.R + 2500); w.Moved(s); s.Assist = true; s.Vel = s.RefVel = w.SurfaceVel(b.Id, s.Pos, w.Now); s.Rot = Quat.Look(up.Perp() - up * 0.9, up); w.SetAutopilot(s, 4); p.Pitch = -0.35; }, 200);
        await Shot("nt-4-sun", (w, p, s) => { var b = w.FirstLanding()!; var c = w.BodyNow[b.Id]; var sun = (w.BodyNow[0] - c).Norm(); var up = (sun.Perp() + sun * 0.3).Norm(); Pilot_(p, s); s.Pos = c + up * (b.R + 1500); w.Moved(s); s.Assist = true; s.Vel = s.RefVel = w.SurfaceVel(b.Id, s.Pos, w.Now); p.Pitch = -0.15; }, 200, 7, () => { GroundView.Holes = GroundView.Redrawn = 0; GroundView.Watch = true; });
        if (GroundView.Watch) { GroundView.Watch = false; GD.Print($"nt-4-sun {(GroundView.Holes == 0 && GroundView.Redrawn > 50 ? "ok" : "FAILED")}: {GroundView.Holes} holes in {GroundView.Redrawn} chunks redrawn"); }
        // nt-5-*: the opening's airless hold: its door and gauge with and without a suit, the hole from inside, and the wheel to open afterwards
        void Holed(World w, Player p, Ship s) { w.Towed(s); s.D("heater").Circuit = 1; s.Breakers[2].Closed = true; foreach (var t in new[] { "power" }) p.Loan.Shown.Add(t); foreach (var t in new[] { "wake", "eng", "grav" }) p.Loan.Said.Add(t); p.Frame = s.Id; }
        await Shot("nt-5-door", (w, p, s) => { Holed(w, p, s); Stand(p, 0.2, 5.9); Aim2(p, new(0.5, 1.35, 7)); });
        await Shot("nt-5-suited", (w, p, s) => { Holed(w, p, s); p.SuitOn = true; Stand(p, 0.35, 6.1); Aim2(p, new(0.62, 1.25, 7)); });
        await Shot("nt-5-hold", (w, p, s) => { Holed(w, p, s); p.SuitOn = true; s.Rooms[7].Gas = 25; Stand(p, 0.6, 8.6); Aim2(p, new(2.4, 1.2, 10.4)); });
        await Shot("nt-5-wheel", (w, p, s) => { Holed(w, p, s); foreach (var f in s.Faults.ToList()) s.Repair(f); Stand(p, -1.35, 1.0); Aim2(p, new(-2.33, 1.6, 0.9)); });
        // nt-4-bay-N: the lamp over the door out of each station's bay, seen from inside the bay
        foreach (var st in new[] { "st0", "st1", "st2", "st3", "st4" }) await Shot("nt-4-bay-" + st, (w, p, s) => { s.Dock = DockState.Docked; s.DockedAt = "home/" + st; s.Bay = Free1(w, "home/" + st); s.Pos = w.SiteNow["home/" + st].pos + w.BayOf(s).Ship; s.Rot = w.BayOf(s).Rot; p.Frame = "home/" + st; InBay(w, s, p, 10.5, 1.5, new D3(16.2, 3.6, 0)); });
        // nt-fall: down to a moon by the set-down autopilot in one go, a small picture every quarter second, for ground that blinks or goes dark on the way
        if ("nt-fall".Contains(Only) && Only.Length > 3)
        {
            _falling = true; await Shot("nt-fall", (w, p, s) => { var b = w.FirstLanding()!; var c = w.BodyNow[b.Id]; var sun = (w.BodyNow[0] - c).Norm(); var up = (sun.Perp() + sun * 0.3).Norm(); Pilot_(p, s); s.Pos = c + up * (b.R + 9000); w.Moved(s); s.Assist = true; s.Vel = s.RefVel = w.SurfaceVel(b.Id, s.Pos, w.Now); s.Rot = Quat.Look(up.Perp() - up * 0.5, up); w.SetAutopilot(s, 4); }, 60, 7, () => _ = Down_());
            while (_falling) await Frames(1);
        }
        await Shot("nt-plan", (w, p, s) => { Docked(w, s, p); p.Frame = "home/st0"; p.Walking = true; p.Up = D3.Up; p.Pos = new(12, 0.02, 3); }, 40, 7, () => M.Ui.Plan());
        // the mouse let go of with its key, then taken back with a click that must not also fire
        await Shot("nt-mouse", (w, p, s) => { p.Frame = s.Id; Stand(p, 0.3, -1.9); }, 30, 7, () =>
        {
            void Key_() { foreach (var d in new[] { true, false }) M._UnhandledInput(new InputEventKey { PhysicalKeycode = Key.F9, Keycode = Key.F9, Pressed = d }); }
            Key_(); bool a = M.Loose; M._UnhandledInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true }); bool b = M.Loose; Key_(); bool c = M.Loose; Key_(); bool e = M.Loose; Key_(); GD.Print($"nt-mouse {(a && !b && c && !e && M.Loose ? "ok" : "FAILED")}");
        });
        // nt-way-STATION-N: down each hall to its bays, and close by the ways between rooms: no black windows, no gaps in the walls
        foreach (var (n, at, to) in new[] { ("st0-a", new D3(12, 0.02, -78), new D3(12, 1.6, 0)), ("st0-b", new D3(22, 0.02, 1.8), new D3(12, 1.6, -7)), ("st1-a", new D3(0, 0.02, 20), new D3(0, 2, -20)), ("st2-a", new D3(-20, 0.02, 30), new D3(-20, 2, -20)), ("st3-a", new D3(0, 0.02, 40), new D3(0, 2, -20)),
            ("st4-a", new D3(15.5, 0.02, -23.5), new D3(15.5, 1.6, 20)), ("st4-b", new D3(-15.6, 0.02, 24.8), new D3(5, 1.6, 28)), ("st4-c", new D3(-11.8, 0.02, 4.1), new D3(-14, 1.2, 4.9)), ("st4-d", new D3(-2.1, 0.02, -23.8), new D3(-1.4, 1.2, -26)), ("st4-e", new D3(14.2, 0.02, -19.6), new D3(12, 1.2, -18)), ("st4-f", new D3(-14.2, 0.02, -3), new D3(-12, 1.2, -4)), ("st4-g", new D3(14.4, 0.02, 7.9), new D3(12, 1.5, 7)) })
            await Shot("nt-way-" + n, (w, p, s) => { p.Frame = "home/" + n[..3]; p.Walking = true; p.Up = D3.Up; p.Pos = at; Aim2(p, to); });
        foreach (var st in new[] { "st4", "st0", "st1", "st2", "st3" }) for (int i = 0; i < 4; i++) { int n = i; if (st != "st4" && n is 1 or 3) continue; await Shot($"nt-low-{st}-{n}", (w, p, s) => { var site = w.SiteNow["home/" + st]; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(n < 2 ? 0.8 : 0, 0.02, -7.26); Aim2(p, p.Eye + (n < 2 ? new D3(0.93, -0.1, -0.3) : new D3(0, 0.08, -1))); s.DockedAt = "home/" + st; s.Bay = 0; s.Dock = n == 3 ? DockState.Docked : DockState.Lowering; s.DockT = new[] { 3, 6.5, 11, 12 }[n]; s.Pos = site.pos; }, 40); }
        // nt-gauge-HULL: the display over the cycle control, close, on each hull; -out: the outer door's gauge
        foreach (var h in new[] { "kestrel", "merlin", "pelican" }) foreach (var pump in new[] { false, true }) await Shot($"nt-gauge-{h}{(pump ? "-pump" : "")}", (w, p, s) => { if (h != "kestrel") s = Swap(w, s, h); if (pump) { s.AirlockPump = -1; s.Rooms[s.Def.Airlock].Gas *= 3; } var c = s.Def.Fixtures.First(f => f.Kind == Fx.AirlockPanel); Float(p, w, s.Id, c.Box.Center + c.Face * 0.7 + D3.Up * 0.3, c.Box.Center + D3.Up * 0.3); }, 25);
        // nt-beacon-K: a derelict's beacon, held on; nt-hull-STATION: its outer hull beside a bay, for holes
        foreach (var (wk, at, look) in new[] { (0, new D3(5, 8, 8), new D3(0.1, 5.8, 2.2)), (1, new D3(5, 9, 3), new D3(0.4, 6.4, -3.4)), (2, new D3(5, 7, 13), new D3(0, 3.9, 6.4)) }) { Blinker.Steady = true; await Shot($"nt-beacon-{wk}", (w, p, s) => { s.Pos = w.SiteNow["home/wk" + wk].pos + new D3(3000, 0, 0); Float(p, w, "home/wk" + wk, at, look); }, 30); Blinker.Steady = false; }
        foreach (var st in new[] { "st1", "st2", "st3", "st4" }) foreach (var (v, off) in new[] { ("a", new D3(-34, 22, -40)), ("b", new D3(-20, 6, 45)) }) await Shot($"nt-hull-{st}-{v}", (w, p, s) => { var d = w.DefOf(w.Site("home/" + st)!); var b = d.Berths[0]; s.Pos = w.SiteNow["home/" + st].pos + new D3(3000, 0, 0); Float(p, w, "home/" + st, b.Place(off), b.Place(new D3(12, 6, 0))); }, 30);
        // nt-descent-STATION-SECOND: the whole way down in one go, from the pad, as it is played
        foreach (var st in new[] { "st4", "st1", "st2" }) if (Only.Contains(st) || Only == "nt-descent") { await Shot($"nt-descent-{st}-00", (w, p, s) => { var site = w.SiteNow["home/" + st]; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(0.73, 0.02, -7.28); Aim2(p, p.Eye + new D3(0.25, 0.05, -1)); s.DockedAt = "home/" + st; s.Bay = 4 % w.DefOf(w.Site("home/" + st)!).Berths.Count; s.Dock = DockState.Lowering; s.DockT = 0; s.Pos = site.pos; }, 20); for (int i = 1; i < 9; i++) { double to = M.W!.Now + 1.8; for (int g = 0; g < 600 && M.W.Now < to; g++) await Frames(1); Save($"nt-descent-{st}-{i:00}"); } }
        foreach (var (n, x, y, z, a, b, c) in new[] { ("in", 1.49, 0.02, 0.64, -0.94, -0.32, 0.14), ("panel", 1.5, 0.02, -0.4, 0.06, -0.12, 0.99), ("out", 1.3, 0.02, -0.2, 0.9, -0.2, 0.75), ("corr", -0.4, 0.02, 0.6, 0.94, -0.25, -0.6) }) await Shot("nt-lock-" + n, (w, p, s) => { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(x, y, z); Aim2(p, p.Eye + new D3(a, b, c)); });
        void Seat(World w, Player p, Ship s, double yaw, double pitch) { p.Frame = s.Id; p.Walking = p.Seated = true; p.Up = D3.Up; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Axis(D3.Up, yaw); p.Pitch = pitch; s.Target = "home/st0"; s.Pos = w.SiteNow["home/st0"].pos + new D3(300, 200, 2500); s.Vel = s.RefVel = w.SiteNow["home/st0"].vel; }
        D3 St(World w, Ship s) => (w.SiteNow["home/st0"].pos - s.Pos).Norm();
        await Shot("nt-glass-ahead", (w, p, s) => { Seat(w, p, s, 0, 0); s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.08); s.Vel += St(w, s) * 40; }, 60);
        await Shot("nt-glass-side", (w, p, s) => { Seat(w, p, s, 0, 0); s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.62); }, 60);
        await Shot("nt-glass-behind", (w, p, s) => { Seat(w, p, s, 0, 0); s.Rot = Quat.Look(-St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.4); }, 60);
        await Shot("nt-glass-stand", (w, p, s) => { Seat(w, p, s, 0, 0); p.Seated = false; p.Pos = new(-0.24, 0.02, -6.49); p.Pitch = -0.1; s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, -0.5); }, 60);
        await Shot("nt-glass-jump", (w, p, s) => { Seat(w, p, s, 0, 0); s.Target = ""; var here = w.StarOf(s.SysId); var to = w.Stars.Near(here, 8).First().s; s.SetJump(to.Id); s.Rot = Quat.Look((to.Ly - here.Ly).Norm(), D3.Up) * Quat.Axis(D3.Up, 0.1); }, 60);
        foreach (var h in new[] { "merlin", "pelican" }) await Shot("nt-glass-" + h, (w, p, s) => { s = Swap(w, s, h); s.Dock = DockState.Free; Seat(w, p, s, 0, 0); p.Pos = p.Pos with { Z = s.Def.Rooms[s.Def.Bridge].Box.Min.Z + 1.55 }; s.Rot = Quat.Look(St(w, s), D3.Up) * Quat.Axis(D3.Up, 0.45); }, 60);
        await Shot("nt-toasts", (w, p, s) => { p.Frame = s.Id; Stand(p, 0.3, -1.9); }, 30, 7, () => { M.Hud.Msg("Saved"); M.Hud.Msg("Note saved"); M.Hud.Msg("Breaker 3 tripped", true); });
        const string said = "Marek Mellis, loan officer\nSomething holed your hold on the way out. Small, but you're losing air. And the yard put your lights on the wrong breaker.";
        await Shot("nt-radio-foot", (w, p, s) => { p.Frame = s.Id; Stand(p, 0.3, -1.9); p.Torso = 45; p.ArmL = 80; p.Head = 70; M.Hud.Msg("Saved"); M.Hud.Msg("Note saved"); }, 200, 7, () => M.Hud.Radio(said));
        await Shot("nt-radio-seat", (w, p, s) => Seat(w, p, s, 0, 0), 200, 7, () => M.Hud.Radio(said));
        // the pages after a window has been in the middle of the screen, with their slide running as it does in play
        foreach (var page in new[] { "help", "settings0" }) await Shot("nt-menu-" + page, (w, p, s) => { p.Frame = s.Id; Stand(p, 0.2, -1.9); }, 40, 7, async () => { Ux.Instant = false; M.Ui.TakeNote(); await Frames(8); M.Ui.Close(); M.Ui.Pause(); M.Ui.MenuGo(page); }); Ux.Instant = true;
    }
    static void Pilot_(Player p, Ship s) { p.Frame = s.Id; p.Walking = p.Seated = true; p.Up = D3.Up; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; }
    bool _falling;
    /// <summary>Films a descent from the seat and counts the ground that turns from lit to black between one frame and the next: shadows and holes that pop in. The worst frames are kept, with the one before. With CBI_SNAPS, from the first note's world there, CBI_ON seconds later.</summary>
    async Task Down_()
    {
        _falling = true; if (System.Environment.GetEnvironmentVariable("CBI_SNAPS") is { Length: > 0 } dir) { var fw = World.Load(System.IO.File.ReadAllText(System.IO.Directory.GetFiles(dir, "*.json").Order().First())); int on = int.TryParse(System.Environment.GetEnvironmentVariable("CBI_ON"), out var oo) ? oo : 0; for (int i = 0; i < on * 60; i++) fw.Tick(); M.Start(fw, ""); await Frames(60); if (on > 0) for (int i = 0; i < 250 && GroundView.Busy > 20; i++) await Frames(1); }
        var clock = System.Diagnostics.Stopwatch.StartNew(); double next = 0; int k = 0, kept = 0; long total = 0; int worst = 0; float[]? was = null; Image? prev = null; GroundView.Holes = 0;
        while (clock.Elapsed.TotalSeconds < 25)
        {
            await Frames(1); var im = GetViewport().GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); int W = im.GetWidth(), H = im.GetHeight(), nx = W / 5, ny = H * 45 / 100 / 5; var data = im.GetData(); var now = new float[nx * ny]; int pop = 0;
            for (int y = 0; y < ny; y++) for (int x = 0; x < nx; x++) { int o = (y * 5 * W + x * 5) * 3; float v = Math.Max(data[o], Math.Max(data[o + 1], data[o + 2])) / 255f; now[y * nx + x] = v; if (was != null && was[y * nx + x] > 0.25f && v < 0.13f) pop++; }
            total += pop; worst = Math.Max(worst, pop); if (pop > 8 && kept++ < 8 && prev != null) { prev.SavePng($"{Dir}/pop-{k:0000}-a.png"); im.SavePng($"{Dir}/pop-{k:0000}-b.png"); GD.Print($"fall frame {k}: {pop} points turned black, waiting for {GroundView.Busy}"); }
            if (clock.Elapsed.TotalSeconds > next) { next += 3; im.SaveJpg($"{Dir}/fall-{k:0000}.jpg", 0.85f); } was = now; prev = im; k++;
        }
        GD.Print($"fall: {total} points turned black in {k} frames, at worst {worst} in one"); _falling = false;
    }
}
