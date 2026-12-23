using ColdBlack.Sim;

/// <summary>Rovers and bikes across the rough ground of airless moons: driven a few kilometres each way from a landed ship, as a person drives (at the goal, backing off and round what stops it), counting the spells it gets nowhere.</summary>
static class RoughDriveTests
{
    static readonly bool Talk = Environment.GetEnvironmentVariable("ROUGH_LOG") == "1";
    /// <summary>One drive from a landed ship on the seed's first landing (an airless moon), out along a heading for so many metres. Returns the spells of getting nowhere (each over 30 s with less than 25 m gained), a line about the drive, and whether it ended wedged: neither on nor back.</summary>
    public static (List<double> spells, string line, bool trapped) Go(ulong seed, string kind, double heading, double far)
    {
        var w = World.Create(seed, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("test landed")); w.Tick(); var s = w.Ships.First(x => x.Owner == p.Id); var b = w.FirstLanding()!;
        s.Cargo[kind] = 1; p.Seated = false; p.SuitOn = true; p.God = true;   /* the suit's air would run out on a long drive */ var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; for (int k = 0; k < 18; k++) { w.Tick(); w.Events.Clear(); }
        w.Submit(p.Id, new CItem("take", kind)); w.Tick(); var v = w.Rovers[0];
        p.Frame = v.Frame; p.Walking = false; p.Pos = v.Pos; p.Rot = v.Rot; p.Vel = D3.Zero; p.Up = D3.Up; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id;
        D3 World_() { var (fp, _, fr, _) = w.FramePose(p.Frame); return fp + fr * p.Pos; }
        var c = w.BodyNow[b.Id]; var inv = w.BodyRot(b.Id, w.Now).Inv(); var up0 = (World_() - c).Norm(); var east = up0.Cross(D3.Up).Norm(); var north = east.Cross(up0).Norm(); var dir = east * Math.Cos(heading) + north * Math.Sin(heading);
        var goal = inv * (World_() - c + dir * far);   /* on the body, in its axes */
        { var (fp0, _, fr0, _) = w.FramePose(p.Frame); var dl = (fr0.Inv() * dir).With(1, 0).Norm(); var at = p.Pos + dl * 60; p.Pos = at.With(1, w.Floor(p.Frame, at)); p.Rot = Quat.Look(dl, D3.Up); w.Tick(); }   /* clear of the ship, facing the way */
        D3 Goal() => w.BodyRot(b.Id, w.Now) * goal + w.BodyNow[b.Id];
        var spells = new List<double>(); double t = 0, mark = 0, best = 1e18, back = 0, round = 0; int tries = 0; const double dt = World.Dt; var trail = new Queue<D3>(); bool trapped = false; string why = ""; D3? via = null; var vd = v.Def; List<D3>? route = null; bool replan = false; int plans = 0, noway = 0, lastPlan = 0; double backX = 0, sunk = 0;
        D3 Local(D3 wp) { var (fp, _, fr, _) = w.FramePose(p.Frame); return fr.Inv() * (wp - fp); }
        D3 OnBody(D3 local) { var (fp, _, fr, _) = w.FramePose(p.Frame); return w.BodyRot(b.Id, w.Now).Inv() * (fp + fr * local - w.BodyNow[b.Id]); }
        D3 FromBody(D3 m) => Local(w.BodyRot(b.Id, w.Now) * m + w.BodyNow[b.Id]);
        double Left() => (Local(Goal()) - p.Pos).With(1, 0).Length;
        best = Left(); double start = best;
        while (t < far / 2 + 900)
        {
            var aim = (Local(Goal()) - p.Pos).With(1, 0); double d = aim.Length; if (d < 15) break;
            if (d < best - 25) { if (t - mark > 30) spells.Add(t - mark); best = d; mark = t; tries = 0; lastPlan = 0; }
            if (t - mark > 400) { var pr = Probe(w, p).Split(' '); trapped = pr[0] != "-" && pr[6] != "-"; if (Talk) { var f0 = (p.Rot * D3.Forward).With(1, 0).Norm(); double h0 = w.Floor(p.Frame, p.Pos); Console.WriteLine("      along it: " + string.Join(" ", Enumerable.Range(-12, 25).Select(z => $"{w.Floor(p.Frame, p.Pos + f0 * (z * 0.5)) - h0:0.00}")) + " | no rocks: " + string.Join(" ", Enumerable.Range(-12, 25).Select(z => $"{w.Floor(p.Frame, p.Pos + f0 * (z * 0.5), false) - h0:0.00}"))); } why = $"{pr[0]} ahead, {pr[6]} behind: {(trapped ? "WEDGED" : "lost")}, open {Ways(w, p, vd)}"; spells.Add(t - mark); break; }
            if (route == null || route.Count == 0 || replan) { replan = false; plans++; double steep = Math.Atan(World.RoverGrip) * 180 / Math.PI * 0.9; route = (Plan(w, p, vd, Local(Goal()), 300, vd.Slope * 0.85) ?? Plan(w, p, vd, Local(Goal()), 300, steep))?.Select(OnBody).ToList();   /* a way it drives at speed, else one it crawls up in places */
                if (route == null) { noway++; route = new() { OnBody(p.Pos + (Local(Goal()) - p.Pos).With(1, 0).Norm() * 40) }; } }   /* no way seen: on at the goal a little, and look again */
            if (route is { Count: > 0 }) { var lr = (FromBody(route[0]) - p.Pos).With(1, 0); var fw0 = (p.Rot * D3.Forward).With(1, 0).Norm(); if (lr.Length < 6 || lr.Length < 15 && lr.Norm().Dot(fw0) < 0.3) route.RemoveAt(0); else aim = lr; }   /* along the way it planned; a point passed close by, too sharp to turn back to, is passed */
            if (t - mark > 45 * (lastPlan + 1) && via == null) { lastPlan++; replan = true; }   /* getting nowhere along it: look again */
            if (via is { } vm) { var lv = (FromBody(vm) - p.Pos).With(1, 0); if ((round -= dt) <= 0 || lv.Length < 4) { via = null; replan = true; } else aim = lv; }
            var fw = (p.Rot * D3.Forward).With(1, 0).Norm(); var rt = fw.Cross(D3.Up); double sp = p.Vel.Dot(fw);
            var go = aim.Norm(); double ang = Math.Atan2(go.Dot(rt), go.Dot(fw)); MoveInput i;
            if (back > 0) { back -= dt; i = new() { Z = 1, X = backX }; }   /* backed round, so its nose comes to the way it means to go */
            else { double want = Math.Abs(ang) > 0.5 ? 2 : Math.Min(vd.Top, 9); i = new() { X = Math.Clamp(ang * 2.5, -1, 1), Z = sp < want ? -1 : 0, Jump = sp > want + 2 }; }
            if ((int)(t * 60) % 60 == 0 && back <= 0) { trail.Enqueue(OnBody(p.Pos)); while (trail.Count > 4) trail.Dequeue(); }
            if (back <= 0 && trail.Count == 4 && (trail.Peek() - trail.Last()).Length < 2)
            {   // nowhere in three seconds: back off, and make for the way that looks open furthest and nearest the goal's way, as a driver who looks about
                trail.Clear(); tries++; back = 1; var gd = (Local(Goal()) - p.Pos).With(1, 0).Norm(); double bestScore = -1; D3 pick = p.Pos;
                for (int a = 0; a < 24; a++) { var wy = Quat.Axis(D3.Up, a * Math.PI / 12) * D3.Forward; double r = Reach(w, p, vd, wy, 80); double sc = r * (1.3 + wy.Dot(gd)) * (0.5 + new Rng((ulong)(tries * 31 + a)).Int(0, 100) / 100.0 * Math.Min(1, tries / 6.0)); if (sc > bestScore) { bestScore = sc; pick = p.Pos + wy * Math.Max(8, r * 0.8); } }
                via = OnBody(pick); round = 6 + Math.Min(tries, 10); var pk = (pick - p.Pos).Norm(); backX = -Math.Sign(Math.Atan2(pk.Dot(rt), pk.Dot(fw))); back = Math.Abs(pk.Dot(fw)) < 0.7 || pk.Dot(fw) < 0 ? 2.5 : 1; if (Talk) Console.WriteLine($"      {t:0} s, {d:0} m left: {w.RoverAhead(p) ?? "nothing"} ahead, speed {sp:0.0}, grounded {p.Grounded}, off to {(pick - p.Pos).Length:0} m at {Math.Atan2((pick - p.Pos).Norm().Dot(rt), (pick - p.Pos).Norm().Dot(fw)) * 180 / Math.PI:0}° (goal at {Math.Atan2(gd.Dot(rt), gd.Dot(fw)) * 180 / Math.PI:0}°) blocks {Probe(w, p)}");
            }
            if (Talk && (int)(t * 60) % 1200 == 0) Console.WriteLine($"      .. {t:0} s {d:0} m left, speed {sp:0.0}, tilt {(p.Rot * D3.Forward).Y:0.00}, route {route?.Count}, via {via != null}, back {back:0.0}, input {i.Z} {i.X:0.0}");
            w.Submit(p.Id, new CInput(i)); w.Tick(); w.Events.Clear(); t += dt;
            if (p.Rides != v.Id) { trapped = true; why = "out of the seat"; break; }
            if (p.Grounded > 0 && w.Floor(p.Frame, p.Pos) - Math.Max(p.Pos.Y, w.Floor(p.Frame, p.Pos, false)) is var under && under > sunk) { sunk = under; if (Talk && under > vd.Body.Min.Y + 0.15) Console.WriteLine($"      {t:0} s: a boulder {under:0.00} m into it (the ground itself {w.Floor(p.Frame, p.Pos, false) - p.Pos.Y:0.00})"); }   /* a boulder between the wheels no higher than the belly: the ground itself it rides over */
        }
        return (spells, $"{kind} seed {seed} on {b.Name} heading {heading * 180 / Math.PI:0}: {start - Left():0} of {start:0} m in {t:0} s, {plans} plans{(noway > 0 ? $" ({noway} with no way)" : "")}, {spells.Count} spells{(spells.Count > 0 ? $" (longest {spells.Max():0} s)" : "")}{(why != "" ? $", STUCK ({why})" : "")}, a boulder at most {sunk:0.00} m into it", trapped);
    }

    /// <summary>A way over the ground from where the vehicle is towards a point (in its frame), at most so far along the line: a search over four-metre squares in a band round the line, never up or down a slope steeper than so many degrees, rocks included.
    /// Points every twelve metres or so, in its frame; null if there is none in the band.</summary>
    static List<D3>? Plan(World w, Player p, VehicleDef k, D3 goal, double most, double deg)
    {
        const double C = 4; string f = p.Frame; var o = p.Pos; var flat = (goal - o).With(1, 0); double L = Math.Min(flat.Length, most); if (L < 12) return new() { goal }; var u = flat.Norm(); var vv = u.Cross(D3.Up); int n = (int)Math.Ceiling(L / C), wide = (int)Math.Ceiling(Math.Max(80, L / 3) / C), lo = -10; double lim = Math.Tan(deg * Math.PI / 180);
        var hs = new Dictionary<(int, int), double>(); D3 At(int i, int j) => o + u * (i * C) + vv * (j * C); double H(int i, int j) { if (!hs.TryGetValue((i, j), out var h)) hs[(i, j)] = h = w.Floor(f, At(i, j)); return h; }
        var best = new Dictionary<(int, int), double> { [(0, 0)] = 0 }; var from = new Dictionary<(int, int), (int, int)>(); var q = new PriorityQueue<(int, int), double>(); q.Enqueue((0, 0), L); (int, int)? end = null; int seen = 0;
        while (q.Count > 0 && seen < 200000)
        {
            var c = q.Dequeue(); seen++; if (c.Item1 >= n) { end = c; break; } double h0 = H(c.Item1, c.Item2); if (!double.IsFinite(h0)) continue;
            for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++)
            {
                if (di == 0 && dj == 0) continue; var e = (c.Item1 + di, c.Item2 + dj); if (e.Item1 < lo || Math.Abs(e.Item2) > wide) continue; double run = C * Math.Sqrt(di * di + dj * dj), h1 = H(e.Item1, e.Item2), hm = w.Floor(f, (At(c.Item1, c.Item2) + At(e.Item1, e.Item2)) / 2); if (!double.IsFinite(h1 + hm)) continue;
                if (Math.Abs(hm - h0) > lim * run / 2 || Math.Abs(h1 - hm) > lim * run / 2) continue; double g = best[c] + run; if (best.TryGetValue(e, out var old) && old <= g) continue; best[e] = g; from[e] = c; q.Enqueue(e, g + 1.3 * (n - e.Item1) * C);
            }
        }
        if (end == null) return null; var path = new List<(int, int)>(); for (var c = end.Value; c != (0, 0); c = from[c]) path.Add(c); path.Reverse();
        var pts = new List<D3>(); for (int i = 2; i < path.Count; i += 3) pts.Add(At(path[i].Item1, path[i].Item2)); pts.Add(At(path[^1].Item1, path[^1].Item2)); return pts;
    }
    /// <summary>What stops the vehicle going half a metre each of twelve ways from the way it faces, as if turned to face it: for reports.</summary>
    static string Probe(World w, Player p) { var r0 = p.Rot; var o = new List<string>(); for (int a = 0; a < 12; a++) { p.Rot = Quat.Axis(D3.Up, a * Math.PI / 6) * r0; o.Add(w.RoverAhead(p) ?? "-"); } p.Rot = r0; return string.Join(" ", o); }
    /// <summary>How far a vehicle could drive straight from where it is along a way, up to so far, by the rule it drives by: no rise or fall over a metre steeper than it climbs (a little under, as a driver keeps), no step taller than it climbs.</summary>
    static double Reach(World w, Player p, VehicleDef k, D3 dir, double most)
    {
        double lim = Math.Tan(k.Slope * 0.9 * Math.PI / 180), h = w.Floor(p.Frame, p.Pos), r = 0; for (; r < most; r += 1) { double h2 = w.Floor(p.Frame, p.Pos + dir * (r + 1)); if (!double.IsFinite(h2) || Math.Abs(h2 - h) > Math.Max(lim, k.Step)) break; h = h2; } return r;
    }
    /// <summary>For a report: how far the ground looks drivable each of twelve ways from where it is, m.</summary>
    static string Ways(World w, Player p, VehicleDef k) => string.Join("/", Enumerable.Range(0, 12).Select(a => Reach(w, p, k, Quat.Axis(D3.Up, a * Math.PI / 6) * D3.Forward, 40).ToString("0")));

    /// <summary>How steep the ground of the seed's first landing is: the share of two-metre runs steeper than each angle, over random spots, rocks left out.</summary>
    public static string Steep(ulong seed)
    {
        var w = World.Create(seed, "Tester", false, true); var b = w.FirstLanding()!; var r = new Rng(seed); var deg = new[] { 15, 20, 26, 32, 40 }; var cnt = new int[deg.Length]; int n = 0;
        for (int i = 0; i < 20000; i++) { var d = new D3(r.Int(-1000, 1000), r.Int(-1000, 1000), r.Int(-1000, 1000)).Norm(); var e = d.Perp(); double h0 = b.Land.Height(d), h1 = b.Land.Height((d * b.R + e * 2).Norm()); double a = Math.Atan2(Math.Abs(h1 - h0), 2) * 180 / Math.PI; n++; for (int k = 0; k < deg.Length; k++) if (a > deg[k]) cnt[k]++; }
        return $"{b.Name} (relief {b.Land.Relief:0} m, g {b.SurfaceG:0.00}): " + string.Join(", ", deg.Select((x, k) => $">{x}° {100.0 * cnt[k] / n:0.0}%"));
    }
    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("rough moons: a rover driven across a slope steeper than its tyres hold will not steer round to face down it (or up it), where it could go neither way", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("test landed")); w.Tick(); var s = w.Ships.First(x => x.Owner == p.Id); s.Cargo["rover"] = 1; p.Seated = false; p.SuitOn = true; p.God = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; for (int k = 0; k < 18; k++) w.Tick();
            w.Submit(p.Id, new CItem("take", "rover")); w.Tick(); var v = w.Rovers[0]; var vd = v.Def; double lim = Math.Max(Math.Tan(vd.Slope * Math.PI / 180), World.RoverGrip); string f = v.Frame;
            double Fall(D3 at, D3 d) => Math.Abs(w.Floor(f, at + d * vd.HalfBase, false) - w.Floor(f, at - d * vd.HalfBase, false)) / (2 * vd.HalfBase);
            (D3 at, D3 across, D3 down)? spot = null; var r = new Rng(3); for (int i = 0; i < 200000 && spot == null; i++) { var at = new D3(r.Int(-600, 600), 0, r.Int(-600, 600)); at = at.With(1, w.Floor(f, at, false)); if ((at - v.Pos).Length < 60) continue;
                for (int a = 0; a < 12; a++) { var d = Quat.Axis(D3.Up, a * Math.PI / 12) * D3.Forward; var c = d.Cross(D3.Up); if (Fall(at, c) < 0.15 && w.Floor(f, at, true) - at.Y < 0.05 && new[] { -4.0, -2, 0, 2, 4 }.All(u => new[] { -3.0, 0, 3 }.All(q => Fall(at + c * u + d * q, d) > lim + 0.05))) { spot = (at, c, d); break; } } }
            Is(spot != null, "no slope that steep near the landing"); var (p0, cr, _) = spot!.Value;
            p.Frame = f; p.Walking = false; p.Pos = p0; p.Rot = Quat.Look(cr, D3.Up); p.Vel = D3.Zero; p.Up = D3.Up; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id; double worst = 0;
            double Face() { var fw = (p.Rot * D3.Forward).With(1, 0).Norm(); return Fall(p.Pos, fw); }
            for (int i = 0; i < 60 * 4; i++) { w.Submit(p.Id, new CInput(new() { Z = (p.Vel.With(1, 0).Length < 1 ? -1 : 0), X = 1 })   /* round either way, it comes to face down the slope or up it */); w.Tick(); w.Events.Clear(); worst = Math.Max(worst, Face()); }
            Is(worst < lim + 0.03, $"turned to face a slope of {Math.Atan(worst) * 180 / Math.PI:0}°, steeper than the {Math.Atan(lim) * 180 / Math.PI:0}° its tyres hold");
        });
        T("rough moons: a bike crawled at a creep onto a boulder never sinks onto it a hair at a time past its belly, and one left sat high on a boulder by that creep in an older game drives off it", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("test landed")); w.Tick(); var s = w.Ships.First(x => x.Owner == p.Id); s.Cargo["bike"] = 1; p.Seated = false; p.SuitOn = true; p.God = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; for (int k = 0; k < 18; k++) w.Tick();
            w.Submit(p.Id, new CItem("take", "bike")); w.Tick(); var v = w.Rovers[0]; var vd = v.Def; string f = v.Frame; double belly = vd.Body.Min.Y + 0.1;
            double Rock(D3 at) => w.Floor(f, at) - w.Floor(f, at, false);
            double In() { var fw = (p.Rot * D3.Forward).With(1, 0).Norm(); var rt = fw.Cross(D3.Up); double m = 0; foreach (var q in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) }) m += w.Floor(f, p.Pos + rt * (q.Item1 * vd.HalfTrack) + fw * (q.Item2 * vd.HalfBase)); return w.Floor(f, p.Pos) - Math.Max(w.Floor(f, p.Pos, false), m / 4); }
            D3? rock = null; var r = new Rng(5); for (int i = 0; i < 400000 && rock == null; i++) { var at = new D3(r.Int(-800, 800) * 0.5, 0, r.Int(-800, 800) * 0.5); if ((at - v.Pos).With(1, 0).Length < 40 || Rock(at) < 0.6) continue; at = at.With(1, w.Floor(f, at, false));
                if (new[] { -4.0, -2, 2, 4 }.All(u => Math.Abs(w.Floor(f, at + new D3(u, 0, 0), false) - at.Y) < 0.6 && Math.Abs(w.Floor(f, at + new D3(0, 0, u), false) - at.Y) < 0.6)) rock = at; }
            Is(rock != null, "no boulder on gentle ground near the landing"); var c = rock!.Value;
            void Seat(D3 at, D3 face) { p.Frame = f; p.Walking = false; p.Pos = at.With(1, w.Floor(f, at)); p.Rot = Quat.Look(face, D3.Up); p.Vel = D3.Zero; p.Up = D3.Up; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id; w.Tick(); w.Events.Clear(); }
            double worst = 0; foreach (var a in new[] { 0.0, 1.6, 3.1, 4.7 })
            {   // at a creep from two metres off, the throttle feathered to a few centimetres a second, straight at it and steering a little about
                var d = Quat.Axis(D3.Up, a) * D3.Forward; Seat(c - d * 2, d);
                for (int i = 0; i < 60 * 70; i++) { double sp = p.Vel.With(1, 0).Length; w.Submit(p.Id, new CInput(new() { Z = sp < 0.03 ? -1 : 0, X = Math.Sin(i / 90.0) * 0.6 })); w.Tick(); w.Events.Clear(); worst = Math.Max(worst, In()); }
            }
            Console.WriteLine($"        a boulder {Rock(c):0.00} m high: at a creep, at most {worst:0.00} m into the bike (its belly {belly:0.00} m)");
            Is(worst <= belly + 0.15 + 0.02, $"crept {worst:0.00} m onto a boulder, past its belly's {belly:0.00} m");
            void Perched()
            {   // where that creep left seed 7's career bike, 0.7 m up into it on a boulder on a steep bank: an older game's save may hold one so
                f = "@3_1767188_4358649_5383"; var at = new D3(278.983, 0, 384.514); var fw = new D3(0.205, 0, 0.979).Norm(); var rt = fw.Cross(D3.Up); double m = 0; foreach (var q in new[] { (-1, 1), (1, 1), (-1, -1), (1, -1) }) m += w.Floor(f, at + rt * (q.Item1 * vd.HalfTrack) + fw * (q.Item2 * vd.HalfBase));
                p.Frame = v.Frame = f; p.Walking = false; p.Pos = v.Pos = at.With(1, m / 4); p.Rot = v.Rot = Quat.Look(fw, D3.Up); p.Vel = D3.Zero; p.Up = D3.Up; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id; w.Tick(); w.Events.Clear();
            }
            double deep = 0, off = 0; foreach (var z in new[] { -1.0, 1 }) { Perched(); deep = In(); var p0 = p.Pos; for (int i = 0; i < 60 * 4; i++) { w.Submit(p.Id, new CInput(new() { Z = z })); w.Tick(); w.Events.Clear(); } off = Math.Max(off, (p.Pos - p0).With(1, 0).Length); }
            Console.WriteLine($"        left {deep:0.00} m up into it by an older game: drove {off:0.0} m off it");
            Is(deep > belly + 0.2 && off > 1.5, $"left {deep:0.00} m onto the boulder, it got only {off:0.0} m off it");
        });
        T("rough moons: a rover and a bike driven 2 km two ways across the first landing of three seeds, by a driver who plans a way and goes round what stops it, are never wedged where they can go neither on nor back, never ride over a boulder higher than their bellies, and mostly get there", () =>
        {
            int wedged = 0, n = 0; double made = 0, all = 0, worst = 0, deep = 0;
            foreach (ulong seed in new ulong[] { 1, 3, 7 }) foreach (var kind in new[] { "rover", "bike" }) foreach (double hd in new[] { 0.3, 3.5 })
            {
                var (sp, line, wd) = Go(seed, kind, hd, 2000); n++; if (wd) wedged++; if (sp.Count > 0) worst = Math.Max(worst, sp.Max()); Console.WriteLine("        " + line);
                var m = System.Text.RegularExpressions.Regex.Match(line, @": (-?\d+) of (\d+) m"); made += double.Parse(m.Groups[1].Value); all += double.Parse(m.Groups[2].Value); deep = Math.Max(deep, double.Parse(System.Text.RegularExpressions.Regex.Match(line, @"at most ([\d.]+) m into it").Groups[1].Value));
            }
            Console.WriteLine($"        {n} drives, {made / all * 100:0}% of the way made, {wedged} wedged, longest spell getting nowhere {worst:0} s"); Is(wedged == 0, $"{wedged} of {n} drives wedged"); Is(deep <= VehicleDef.Rover.Body.Min.Y + 0.3, $"a boulder {deep:0.00} m into a vehicle: through the belly"); Is(made > all * 0.95 && worst < 300, $"only {made / all * 100:0}% of the way made, longest spell getting nowhere {worst:0} s");
        });
    }
}
