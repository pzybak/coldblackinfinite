using ColdBlack.Sim;

/// <summary>Falling into the Anchor (<c>sim/Fall.cs</c>): past the last stable orbit a ship is lost, on the same tick every time from the same start; supercruise is caught at that floor; nobody aboard lives, in a suit or out on the hull, and nobody is rescued;
/// an insured ship is paid for as any other loss; and all of it survives a save.</summary>
static class FallTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Do(World w, Player p, string c) { w.Submit(p.Id, new CCheat(c)); w.Tick(); }
    static void Trade(World w, Player p, string what, string id = "", int n = 1) { w.Submit(p.Id, new CTrade(what, id, n)); w.Tick(); }
    /// <summary>A debug game with money, insured or not at home's first station, two more aboard in suits (one inside, one out on the hull), taken to the Anchor; the pilot suited in the seat.</summary>
    static (World w, Player p, Ship s, Player q, Player r) Aboard(bool insure)
    {
        var w = World.Create(7, "T", false, true); var p = w.Players[0]; foreach (var l in new[] { "fix", "fill", "dock st0" }) Do(w, p, l); var s = w.Ships[0]; p.Credits = 100000; Run(w, 1.2); if (insure) Trade(w, p, "insure", s.Id);
        Player Crew(string name) { var c = w.Join(name); w.Connect(c, true); p.Crew.Add(c.Id); c.Frame = s.Id; c.Walking = true; c.Up = D3.Up; c.Rot = Quat.Identity; c.Vel = D3.Zero; c.SuitOn = true; c.SuitO2 = 100; c.SuitHull = 100; return c; }
        var q = Crew("Quill"); var r = Crew("Rook"); s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; Do(w, p, "star " + Hole.Id); Do(w, p, "fill");
        p.Frame = q.Frame = r.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = s.Def.Seat; p.SuitOn = true; p.SuitO2 = 100; p.SuitHull = 100; q.Pos = new(0, 0.05, -3.4); r.Walking = false; r.Pos = new(0, 2, 40); Run(w, 0.2);
        return (w, p, s, q, r);
    }
    /// <summary>The ship r rs from the hole above its disc, falling straight in at a fifth of the speed of light, her hull cool.</summary>
    static void Drop(World w, Ship s, double r)
    {
        var n = w.Sys.Spin; var dir = (n.Perp() + n * 0.2).Norm(); s.Pos = w.BodyNow[0] + dir * (r * Hole.Rs); s.Vel = s.RefVel = -dir * World.C * 0.2; s.Super = Sc.Off; s.Skin = 250; w.Moved(s);
    }
    static double Until(World w, Ship s, double max) { double t = 0; while (!s.Destroyed && t < max) { w.Tick(); w.Events.Clear(); t += World.Dt; } return t; }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("falling into the black hole: past the last stable orbit a ship falling in is lost there and then, on the same tick every time from the same start; one orbiting inside it, or climbing out, is not", () =>
        {
            Is(Hole.NoReturn == Hole.DiscIn && !Hole.Past(new D3(3.2 * Hole.Rs, 0, 0), new D3(-1e7, 0, 0)), "past it outside the last stable orbit");
            foreach (var rr in new[] { 1.2, 2.0, 2.6, 2.99 }) { var at = new D3(rr * Hole.Rs, 0, 0); var orbit = new D3(0, 0, Hole.Orbit(at.X)); Is(!Hole.Past(at, orbit + new D3(-1e3, 0, 0)) && Hole.Past(at, new D3(-1e7, 0, 0)) && !Hole.Past(at, new D3(1e7, 0, 0)), $"at {rr} rs: a circular orbit, a plunge and a climb told wrong"); }
            (World, Ship, Player, double) Fall() { var (w, p, s, _, _) = Aboard(false); Drop(w, s, 3.02); double t = Until(w, s, 5); return (w, s, p, t); }
            var (w1, s1, p1, t1) = Fall(); var (w2, s2, p2, t2) = Fall(); double r1 = (s1.Pos - w1.BodyNow[0]).Length / Hole.Rs;
            Is(s1.Destroyed && r1 < Hole.NoReturn && r1 > 2.9 && s1.Log.Any(l => l.Contains("fell through the event horizon")) && s1.Hull > 0, $"after {t1:0.00} s at {r1:0.000} rs: destroyed {s1.Destroyed}, hull {s1.Hull:0}: {string.Join(" | ", s1.Log.TakeLast(2))}");
            Is(t1 == t2 && w1.Now == w2.Now && s1.Pos.Equals(s2.Pos) && w1.Save() == w2.Save(), $"not the same twice: {t1} s against {t2} s");
            var (w3, _, s3, _, _) = Aboard(false); var n = w3.Sys.Spin; var x = n.Perp(); s3.Pos = w3.BodyNow[0] + x * (2.9 * Hole.Rs); s3.Vel = s3.RefVel = n.Cross(x) * Hole.Orbit(2.9 * Hole.Rs); s3.Skin = 250; w3.Moved(s3); Run(w3, 0.5);
            Is(!s3.Destroyed || !s3.Log.Last().Contains("event horizon"), "lost to the horizon from a circular orbit at 2.9 rs");
            var (w4, p4, s4, _, _) = Aboard(false); Drop(w4, s4, 0.995); w4.Tick(); Is(s4.Destroyed && p4.Dead && p4.Cause.Contains("event horizon"), "a ship inside the horizon was not lost to it");
            Console.WriteLine($"        lost {t1:0.00} s after being dropped at 3.02 rs, at {r1:0.000} rs, hull still {s1.Hull:0}");
        });
        T("falling into the black hole: supercruise straight at it keeps the disc's light off the hull, warns, and is caught at its floor, the point of no return: the ship is lost to the horizon, not burned", () =>
        {
            var (w, p, s, _, _) = Aboard(false); s.Target = ""; var to = (w.BodyNow[0] - s.Pos).Norm(); s.Rot = Quat.Look(to, D3.Up); s.AngVel = D3.Zero; p.God = true; Run(w, 0.1); w.ToggleSuper(s); Run(w, 5.5); Is(s.Super == Sc.On, $"supercruise did not start: {s.Super}");
            s.Throttle = 1; double t = 0, low = 1e9; while (s.Super == Sc.On && t < 900) { Run(w, 0.5); t += 0.5; low = Math.Min(low, (s.Pos - w.BodyNow[0]).Length / Hole.Rs); if (low < 60) p.God = false; }
            Is(s.Destroyed && s.Log.Any(l => l.Contains("is the point of no return")) && s.Log.Any(l => l.Contains("Drive overwhelmed")) && s.Hull > 99 && s.Log.Last().Contains("event horizon") && p.Dead, $"after {t:0} s, down to {low:0.00} rs: {s.Super}, destroyed {s.Destroyed}: {string.Join(" | ", s.Log.TakeLast(2))}");
        });
        T("falling into the black hole: nobody aboard lives, suited, inside the hull or out on it; no wreck is left and no rescue comes from beyond the horizon", () =>
        {
            var (w, p, s, q, r) = Aboard(false); Is(!w.InShipEnvelope(r) && w.InShipEnvelope(q) && r.SuitOn && q.SuitOn && p.SuitOn, "the crew not set up as meant");
            int finds = w.Finds.Count; Drop(w, s, 3.01); Until(w, s, 5); Is(s.Destroyed, "not lost");
            foreach (var c in new[] { p, q, r }) Is(c.Dead && c.Cause.Contains("your ship fell through the event horizon of the Anchor") && c.Adrift < 0, $"{c.Name}: dead {c.Dead}, adrift {c.Adrift}, {c.Cause}");
            Is(p.Losses.Count == 1 && p.Losses[0].Find == "" && w.Finds.Count == finds, $"a wreck was left: {p.Losses.FirstOrDefault()?.Find}, finds {finds} to {w.Finds.Count}");
            Run(w, World.RescueWild + 30); Is(new[] { p, q, r }.All(c => c.Dead && c.Frame == s.Id), "somebody was rescued from beyond the horizon");
        });
        T("falling into the black hole: an insured ship is paid for, as any loss not to the law; an uninsured one is not; and the loss, the dead and the policy survive a save, with a respawn and a claim after it", () =>
        {
            var (w, p, s, _, _) = Aboard(true); var x = World.PolicyOn(p, s.Id); Is(x != null && w.Covers(x), "not insured"); Drop(w, s, 3.01); var said = new List<string>(); while (!s.Destroyed && said.Count < 1e5) { w.Tick(); said.AddRange(w.Events.Where(e => e.Who == p.Id).Select(e => e.Text)); w.Events.Clear(); }
            Is(p.Losses.Count == 1 && p.Losses[0].Insured && !p.Losses[0].Void && x!.Lost >= 0 && !x.Void && said.Any(t => t.Contains("She was insured")), $"insured {p.Losses.FirstOrDefault()?.Insured}, void {x?.Void}, said {string.Join(" | ", said.TakeLast(3))}");
            var (u, up, us, _, _) = Aboard(false); Drop(u, us, 3.01); Until(u, us, 5); Is(up.Losses.Count == 1 && !up.Losses[0].Insured && World.PolicyOn(up, us.Id) == null, "an uninsured ship was paid for");
            var v = World.Load(w.Save()); var vp = v.Players[0]; var vs = v.Ship_(s.Id)!; var vx = World.PolicyOn(vp, s.Id);
            Is(vs.Destroyed && vp.Dead && vp.Cause == p.Cause && v.Players.Where(c => c.Name is "Quill" or "Rook").All(c => c.Dead) && vp.Losses.Count == 1 && vp.Losses[0].Insured && vp.Losses[0].Cause.Contains("event horizon") && vx != null && vx.Lost >= 0, "the loss did not survive the save");
            v.Submit(vp.Id, new CRespawn()); for (int i = 0; i < 10; i++) v.Tick(); Is(!vp.Dead && v.StationOf(vp) != null, $"no respawn after the save: dead {vp.Dead}, at {vp.Frame}");
            if (v.StationOf(vp) != StarSystem.Home + "/st0") { Do(v, vp, "star " + StarSystem.Home); Do(v, vp, "dock " + StarSystem.Home + "/st0"); v.ToClinic(vp, StarSystem.Home + "/st0"); }
            int c0 = vp.Credits; Trade(v, vp, "claim", s.Id); Is(v.Fleet(vp).Any(z => !z.Destroyed) && vp.Credits == c0 - vx!.Excess, $"the claim after the save: fleet {v.Fleet(vp).Count()}, paid {c0 - vp.Credits} of {vx?.Excess}");
        });
    }
}
