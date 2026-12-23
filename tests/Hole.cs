using ColdBlack.Sim;

/// <summary>The Anchor, the black hole at the galaxy's middle: there and the same every time, a safe arrival, a disc that burns and a horizon that swallows, a discovery for the guild, no fuel and routes that cope.</summary>
static class HoleTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Cheat(World w, Player p, string c) { w.Submit(p.Id, new CCheat(c)); w.Tick(); }
    /// <summary>A world with its ship out of the dock and taken to the black hole as a jump would bring her.</summary>
    static (World w, Player p, Ship s) There()
    {
        var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var m in s.Rooms) { m.Valve = 1; m.Temp = 16; } Run(w, 3); s.Dock = DockState.Free; s.DockedAt = ""; Cheat(w, p, "star " + Hole.Id); Cheat(w, p, "fill"); return (w, p, s);
    }
    /// <summary>The ship set at r rs from the hole on a circular orbit in its disc's plane.</summary>
    static void Put(World w, Ship s, double r, bool orbit = true)
    {
        var n = w.Sys.Spin; var x = n.Perp(); s.Pos = w.BodyNow[0] + x * (r * Hole.Rs); s.Vel = s.RefVel = orbit ? n.Cross(x) * Hole.Orbit(r * Hole.Rs) : D3.Zero; s.Super = Sc.Off; s.Skin = 250; w.Moved(s);
    }
    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("the black hole: at the galaxy's middle, the same from the same seed, found by name, catalogue and id, nothing made on top of it, its S-stars and nothing else", () =>
        {
            var a = Galaxy.Of(7); var b = Galaxy.Of(7); var h = a.Hole; Is(h.Id == Hole.Id && h.Ly.Equals(a.Centre) && (h.Ly - a.Home.Ly).Length > 25000, $"not at the middle: {h.Ly} against {a.Centre}");
            Is(b.Hole.Ly.Equals(h.Ly) && b.Hole.Seed == h.Seed && b.Hole.Catalog == h.Catalog, "not the same from the same seed"); Is(h.Kind.BlackHole && h.Kind.Mass == Hole.Suns && h.Claim.IsWild, "not a black hole of four million suns in the wild");
            Is(a.Get(Hole.Id) == h && a.FromCatalog(h.Catalog) == h && a.Find("anchor", a.Home.Ly).Contains(h) && a.Find(h.Catalog, a.Home.Ly).FirstOrDefault() == h, $"not found by id, catalogue ({h.Catalog}) and name");
            var near = a.Near(h.Ly, 8); Is(near.Count > 100 && near[0].s == h && near.Skip(1).All(x => x.ly >= Hole.Clear), $"stars round it: {near.Count}, nearest made {near.Skip(1).FirstOrDefault().ly:0.00} ly");
            var (cx, cy, cz) = Galaxy.CellOf(h.Ly); int skipped = 0, made = 0;
            for (int x = cx - 1; x <= cx + 1; x++) for (int y = cy - 1; y <= cy + 1; y++) for (int z = cz - 1; z <= cz + 1; z++) for (int k = 0; k < a.CountIn(x, y, z); k++) { if (a.Make(x, y, z, k) is { } s) { made++; Is(s.Id == Galaxy.IdOf(x, y, z, k), "a made star moved"); } else skipped++; }
            Is(skipped > 0 && skipped < 60 && made > 5000, $"made {made}, left out {skipped}: only those within {Hole.Clear} ly should go");
            var y1 = StarSystem.Of(h); var y2 = StarSystem.Of(b.Hole); Is(y1.Hole && y1.Bodies.Count == y2.Bodies.Count && y1.Bodies.Zip(y2.Bodies).All(q => q.First.Sma == q.Second.Sma && q.First.Name == q.Second.Name) && y1.Spin.Equals(y2.Spin), "its system is not the same from the same seed");
            Is(y1.Bodies[0].R == Hole.Rs && y1.Bodies[0].Mu == Hole.Mu && y1.Sites.Count == 0 && y1.Bodies.All(x => x.Kind == BodyKind.Star) && y1.Bodies.Count >= 5, $"bodies {y1.Bodies.Count}, sites {y1.Sites.Count}");
            Is(y1.Bodies.Skip(1).All(x => x.Sma * (1 - x.Ecc) >= 349 * Hole.Rs), "an S-star comes in close enough to be torn apart or cross the arrival");
            Console.WriteLine($"        {h.Name} ({h.Catalog}), {(h.Ly - a.Home.Ly).Length:#,0} ly from home; horizon {Hole.Rs:0.000e0} m; {y1.Bodies.Count - 1} S-stars, {string.Join(", ", y1.Bodies.Skip(1).Select(x => $"{x.Name} {x.Sma / Hole.Rs:0} rs e {x.Ecc:0.00}"))}");
        });
        T("the black hole: its pull is Newton's far out and stronger close in, as Paczyński and Wiita have it", () =>
        {
            var y = StarSystem.Of(Galaxy.Of(7).Hole); var pos = y.Positions(0); var at = pos[0] + new D3(1, 0, 0) * (Hole.Arrive * Hole.Rs);
            double g = (y.Gravity(at, pos) - y.Gravity(at, new[] { pos[0] }.Concat(pos.Skip(1).Select(_ => new D3(1e30, 0, 0))).ToArray())).Length; var g0 = y.Gravity(at, pos.Select((q, i) => i == 0 ? q : new D3(1e30, 0, 0)).ToArray()).Length;
            Is(Math.Abs(g0 / (Hole.Mu / Math.Pow(Hole.Arrive * Hole.Rs, 2)) - 1) < 0.012, $"pull at the arrival {g0:0.0} m/s²"); Is(g < g0 * 1e-3, "the S-stars pull harder than the hole there");
            var c = pos[0] + new D3(0, 0, 1) * (4 * Hole.Rs); double g4 = y.Gravity(c, pos.Select((q, i) => i == 0 ? q : new D3(1e30, 0, 0)).ToArray()).Length; Is(Math.Abs(g4 / (Hole.Mu / Math.Pow(3 * Hole.Rs, 2)) - 1) < 1e-9, $"pull at 4 rs {g4:0}");
            Console.WriteLine($"        {g0:0.0} m/s² at the arrival ({Hole.Arrive} rs), orbit {Hole.Orbit(Hole.Arrive * Hole.Rs) / World.C:0.000} c; hull {Hole.Skin(Hole.Arrive):0} K there, {Hole.Skin(12):0} K at 12 rs, {Hole.Skin(3):0} K at 3 rs");
        });
        T("the black hole: a jump arrives at a safe distance on a stable orbit, and she can stay there and jump out again", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.Dock = DockState.Free; s.DockedAt = "";
            var from = w.Stars.Near(w.Stars.Hole, 6).Select(x => x.s).First(x => x.Id != Hole.Id); Cheat(w, p, "star " + from.Id); Cheat(w, p, "fill"); Run(w, 1);
            w.Submit(p.Id, new CShip("course", 0, Hole.Id)); Run(w, 0.2); Is(w.CantJump(s) == null, $"cannot jump to it from {from.Name}: {w.CantJump(s)}"); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 2);
            Is(s.SysId == Hole.Id && w.Sys.Hole, $"did not arrive: {string.Join(" | ", s.Log.TakeLast(2))}"); double r0 = (s.Pos - w.BodyNow[0]).Length / Hole.Rs; Is(Math.Abs(r0 - Hole.Arrive) < 3, $"came out at {r0:0.0} rs");
            Is(s.Log.Any(l => l.Contains("million suns")), "the sensors said nothing about it"); Is(p.Surveys.Any(v => v.Star == Hole.Id), "arriving did not start a survey");
            double lo = r0, hi = r0; for (int i = 0; i < 300; i++) { Run(w, 1); double r = (s.Pos - w.BodyNow[0]).Length / Hole.Rs; lo = Math.Min(lo, r); hi = Math.Max(hi, r); }
            Is(!s.Destroyed && s.Hull >= 99.9 && s.Skin < Hole.Skin(Hole.Arrive) + 5 && hi / lo < 1.03, $"five minutes there: {lo:0.0} to {hi:0.0} rs, hull {s.Hull:0.0}, skin {s.Skin:0} K"); Is(p.Torso >= 99.9 && !p.Dead, "the crew was hurt at the arrival");
            s.JumpDest = from.Id; Run(w, 0.2); Is(w.CantJump(s) == null, $"cannot jump out again: {w.CantJump(s)}");
            Console.WriteLine($"        from {from.Name}, {from.To(w.Stars.Hole):0.0} ly; came out at {r0:0.0} rs and stayed between {lo:0.0} and {hi:0.0} rs for five minutes, hull at {s.Skin:0} K");
        });
        T("the black hole: its disc's heat burns a hull through close in, with warnings first, its light hurts the crew, and its horizon takes a ship whole", () =>
        {
            var (w, p, s) = There(); Put(w, s, 20); Run(w, 30); Is(!s.Destroyed && s.Hull >= 99.9 && s.Skin > 1000 && s.Skin < World.SkinMax, $"at 20 rs: hull {s.Hull:0.0}, skin {s.Skin:0} K");
            Put(w, s, 14); w.Tick(); var said = new List<string>(); for (int i = 0; i < 40 * 60; i++) { w.Tick(); said.AddRange(w.Events.Where(e => e.Kind == "msg").Select(e => e.Text)); w.Events.Clear(); }
            Is(said.Any(t => t.Contains("overheating")) && !s.Destroyed && s.Hull >= 99, $"at 14 rs: warned {said.Any(t => t.Contains("overheating"))}, hull {s.Hull:0.0}, skin {s.Skin:0} K");
            Put(w, s, 8); s.Skin = Hole.Skin(8); double h0 = s.Hull; Run(w, 1); Is(s.Hull < h0 - 3, $"no burn at 8 rs: hull {s.Hull:0.0}, skin {s.Skin:0} K"); double t = 1; while (!s.Destroyed && t < 60) { Run(w, 1); t++; }
            Is(s.Destroyed && s.Log.Any(l => l.Contains("burned up in the accretion disc")), $"not burned up at 8 rs in {t:0} s: {string.Join(" | ", s.Log.TakeLast(2))}");
            (w, p, s) = There(); p.Frame = s.Id; p.Pos = s.Def.Stand; p.Walking = true; Put(w, s, 6); s.Skin = 250; double torso = p.Torso; Run(w, 1); Is(p.Torso < torso, "no radiation at 6 rs");
            (w, p, s) = There(); Put(w, s, 1.05, false); double fall = 0; while (!s.Destroyed && fall < 30) { Run(w, 0.1); fall += 0.1; }
            Is(s.Destroyed && s.Log.Any(l => l.Contains("event horizon")), $"dropped at 1.05 rs: {string.Join(" | ", s.Log.TakeLast(2))}");
            double Low(double r) { (w, p, s) = There(); Put(w, s, r); s.Vel = s.RefVel = s.Vel * 0.98; w.Moved(s); p.God = true; double lo = r; fall = 0; for (int i = 0; i < 1500 && lo > 1.2; i++) { Run(w, 1); lo = Math.Min(lo, (s.Pos - w.BodyNow[0]).Length / Hole.Rs); fall++; } return lo; }
            double out6 = Low(6); Is(out6 > 5, $"2% slow at 6 rs came down to {out6:0.00} rs"); double in29 = Low(2.9); Is(in29 <= 1.2, $"2% slow at 2.9 rs, inside the last stable orbit, still above {in29:0.00} rs after {fall:0} s");
            Console.WriteLine($"        burned up in {t:0} s at 8 rs; 2% slow at 2.9 rs fell through the horizon in {fall:0} s, at 6 rs never below {out6:0.00} rs");
        });
        T("the black hole: supercruise into it warns, and its floor, the last stable orbit, is the point of no return", () =>
        {
            var (w, p, s) = There(); var to = (w.BodyNow[0] - s.Pos).Norm(); s.Rot = Quat.Look(to, D3.Up); s.AngVel = D3.Zero; s.Target = ""; w.ToggleSuper(s); Run(w, 5.5); Is(s.Super == Sc.On, $"supercruise did not start: {s.Super} {string.Join(" | ", s.Log.TakeLast(2))}"); s.Throttle = 1; double t = 0;
            while (!s.Destroyed && s.Super == Sc.On && t < 600) { Run(w, 0.5); t += 0.5; }
            Is(s.Destroyed && s.Log.Any(l => l.Contains("is the point of no return")) && s.Log.Last().Contains("event horizon"), $"after {t:0} s: {s.Super}, {(s.Pos - w.BodyNow[0]).Length / Hole.Rs:0.0} rs, hull {s.Hull:0.0}: {string.Join(" | ", s.Log.TakeLast(3))}");
        });
        T("the black hole: arriving starts a survey, the S-stars are scanned in passing, and the first to sell it charts it, for a fortune", () =>
        {
            var (w, p, s) = There(); Is(p.Surveys.Count == 1 && p.Surveys[0].Star == Hole.Id && !w.ChartedStar(Hole.Id), "no survey started"); int star = 1;
            s.Pos = w.BodyNow[star] + new D3(1, 0, 0) * w.Sys.Bodies[star].R * 6; s.Vel = s.RefVel = w.Sys.BodyVel(star, w.Now); w.Moved(s); Run(w, 1.2); Is(p.Surveys[0].Seen.Contains(star), $"{w.Sys.Bodies[star].Name} not scanned");
            int v0 = w.SurveyValue(p.Surveys[0]); var plain = new Survey { Star = w.Stars.Near(w.Stars.Hole, 6).Select(x => x.s).First(x => x.Id != Hole.Id).Id, Seen = { 1 } }; Is(v0 > 300000 && v0 > w.SurveyValue(plain) * 3, $"worth {v0}, a star beside it {w.SurveyValue(plain)}");
            Cheat(w, p, "star " + StarSystem.Home); Cheat(w, p, "dock " + StarSystem.Home + "/st0"); Run(w, 0.1); int c0 = p.Credits; w.Submit(p.Id, new CTrade("charts", Hole.Id)); Run(w, 0.1);
            Is(p.Credits == c0 + v0 && w.Discovered.TryGetValue(Hole.Id, out var d) && d.By == p.Name && d.Seen.Contains(star) && w.ChartedStar(Hole.Id), "not charted under the seller's name");
            var later = new Survey { Star = Hole.Id }; Is(w.SurveyValue(later) < v0 / 3, "the second survey pays as much as the first"); var back = World.Load(w.Save()); Is(back.Discovered.ContainsKey(Hole.Id), "lost in the save");
            Console.WriteLine($"        first survey with one S-star {v0:#,0} cr; again from somebody else {w.SurveyValue(later):#,0} cr");
        });
        T("the black hole: no fuel there, and routes go to it and away from it on the fuel sold on the way", () =>
        {
            var g = Galaxy.Of(7); var h = g.Hole; Is(!g.Fuelled(h) && !StarSystem.Fuelled(h), "fuel is sold at the black hole");
            var near = g.Near(h, 30).Select(x => x.s).ToList(); var from = near.Last(); var l = JumpDrive.Route(g, from.Id, h.Id, HullDef.Kestrel.Mass + 3, false); Is(l is { Count: > 1 } && l[^1].To == h, $"no route from {from.Name}, {from.To(h):0} ly");
            var sold = near.FirstOrDefault(x => g.Fuelled(x)); Is(sold != null, "no star round the middle sells fuel");
            var tank = JumpDrive.Route(g, sold!.Id, h.Id, HullDef.Kestrel.Mass + 3, false, 1, 100, 100); Is(tank is { Count: > 0 } && tank[^1].To == h, $"no route on fuel from {sold.Name}, {sold.To(h):0} ly");
            var back = JumpDrive.Route(g, h.Id, sold.Id, HullDef.Kestrel.Mass + 3, false, 1, 100, 100); Is(back is { Count: > 0 } && back[0].From == h && !back[0].Refuel, $"no way back on the tank from the black hole: {back?.Count}");
            var stuck = JumpDrive.Route(g, h.Id, sold.Id, HullDef.Kestrel.Mass + 3, false, 1, 100, 0); Is(stuck == null || stuck.Count == 0, "a route from the black hole with empty tanks");
            Console.WriteLine($"        {from.To(h):0} ly to it in {l!.Count} jumps; from {sold.Name} ({sold.To(h):0.0} ly, sells fuel) in {tank!.Count}; back in {back!.Count}");
        });
    }
}
