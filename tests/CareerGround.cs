using ColdBlack.Sim;

/// <summary>The career bot on the ground: camp work by a hired rover or one of its own, and, once it flies a Pelican, freight and parcels in a city by hauler, rover or bike.
/// Driving goes through the same input a person's client sends (throttle, steering, brake, use, the second use); only walking between the ship, the vehicle and a door is a step, as the bot's opening puts it in its seat.</summary>
static partial class Career
{
    /// <summary>One go at work on the ground, set up at once in a debug game: the camp ("camp" by a hired rover, "rover" or "bike" by one of its own) or a city's port ("hauler", "cityrover", "citybike", in a Pelican).
    /// Seconds rather than the hours a career takes to get there; `dotnet run -c Release --project tests -- --ground WHAT [SEED]`.</summary>
    public static List<string> Trial(string what, ulong seed = 7)
    {
        var w = World.Create(seed, "Bot1", false, true); var p = w.Players[0]; var bad = new List<string>(); var bot = new Bot(() => w, p.Id, x => { bad.Add(x); Console.WriteLine("  ISSUE " + x); });
        void Do(string c) { w.Submit(p.Id, new CCheat(c)); w.Tick(); }
        if (what is "lift" or "land")
        {   // a Pelican up from each city's port to the first station, or down to each from it, by the docking autopilot
            w.Submit(p.Id, new CCheat("newship pelican")); w.Tick();
            foreach (var c in w.Sys.Cities)
            {
                var cs = w.Sys.Sites.First(x => x.Id == c.Id); var to = w.Sys.Sites.First(x => x.Def == "station" && w.Sys.CityOf(x.Id) == null); if (what == "land") (cs, to) = (to, cs);
                Do("dock " + cs.Name); Do("fix"); Do("fill"); for (int i = 0; i < 120; i++) w.Tick();
                bool ok = false; int engaged = 0; var was = Sc.Off; var fly = bot.Lift(cs.Id, to.Id, r => ok = r).GetEnumerator(); double stop = w.Now + 3600; while (w.Now < stop && !p.Dead && fly.MoveNext()) { bot.Feed(); w.Tick(); var sh = w.Mine(p)!; if (sh.Super == Sc.On && was != Sc.On) engaged++; was = sh.Super; if (Environment.GetEnvironmentVariable("CAREER_GROUND_LOG") == "1" && (int)(w.Now * 60) % 1800 == 0 && sh.Dock == DockState.Free) { var bc = w.BodyNow[c.Body]; var upv = (sh.Pos - bc).Norm(); var rv = sh.Vel - sh.RefVel; Console.WriteLine($"    {w.Now:0} s alt {(sh.Pos - bc).Length - w.Sys.Bodies[c.Body].R:0} m (floor {w.ScFloorOf(c.Body):0}) up {rv.Dot(upv):0.0} across {(rv - upv * rv.Dot(upv)).Length:0.0} m/s '{sh.ApNote}' super {sh.Super} sc {sh.ScSpeed:0} fwd-up {(sh.Rot * D3.Forward).Dot(upv):0.00} thr {sh.Throttle:0.00} fuel {sh.Fuel:0} nose-up {(sh.Rot * D3.Forward).Dot(upv):0.00} belly {(sh.Rot * D3.Up).Dot(upv):0.00} lifts {sh.H.Lifts:0.0}"); } foreach (var e in w.Events) if (e.Kind == "msg") bot.Heard(e); w.Events.Clear(); }
                Console.WriteLine($"  {cs.Name} to {to.Name} ({w.Sys.Bodies[c.Body].Name}, g {w.Sys.Bodies[c.Body].SurfaceG:0.0}): {(ok ? "docked" : "not docked")}, supercruise engaged {engaged} times"); if (p.Dead) { bad.Add("died, " + p.Cause); break; }
                if (engaged > 2) bad.Add($"{cs.Name} to {to.Name}: supercruise engaged {engaged} times, the drive fluttering in and out");   /* once is the trip; a second after a drop near the target can be fair */
            }
            return bad;
        }
        bool city = what is "hauler" or "cityrover" or "citybike"; var site = city ? (w.Sys.Cities.Count > 0 ? w.Sys.Sites.First(x => x.Id == w.Sys.Cities.MaxBy(c => c.Reach)!.Id) : null)   /* the biggest, where freight goes far enough to want a vehicle */ : w.Sys.Sites.First(x => x.Type == "Outpost"); if (site == null) { bad.Add("no city in this system"); return bad; }
        if (city) Do("newship pelican"); Do("dock " + site.Name); Do("fix"); Do("fill"); for (int i = 0; i < 120; i++) w.Tick(); p.Credits = 30000; p.Loan.Debt = 0; var s = w.Mine(p)!; s.Cargo.Clear();
        string? veh = what switch { "rover" or "cityrover" => "rover", "bike" or "citybike" => "bike", "hauler" => "hauler", _ => null }; if (veh != null) s.Cargo[veh] = 1;
        bot.NoBuy = what == "camp"; var run = bot.Try(what).GetEnumerator(); double end = w.Now + 4 * 3600;
        while (w.Now < end && !p.Dead) { bot.Feed(); if (!run.MoveNext()) break; w.Tick(); foreach (var e in w.Events) if (e.Kind == "msg") bot.Heard(e); w.Events.Clear(); }
        if (w.Now >= end) bad.Add($"{what}: still going after four hours"); if (p.Dead) bad.Add($"{what}: died, {p.Cause}");
        Console.WriteLine($"  {what} at {site.Name}: {bot.Line()}"); return bad;
    }
    /// <summary>A drive picked up from a world the career saved (`CAREER_DUMP`, on a vehicle stuck or sunk): the bot, in the seat, drives on to its ship ("ship"), to the place of its job on the ground ("job") or there and back to the ship ("round"), and says how it went.
    /// `dotnet run -c Release --project tests -- --drive FILE [ship|job|round]`; with `CAREER_GROUND_LOG=1` it tells the drive.</summary>
    public static List<string> DriveOn(string file, string to)
    {
        var w = World.Load(File.ReadAllText(file)); var p = w.Players[0]; var bad = new List<string>(); var bot = new Bot(() => w, p.Id, x => { bad.Add(x); Console.WriteLine("  ISSUE " + x); });
        bool ok = false; var run = bot.On(to, r => ok = r).GetEnumerator(); double end = w.Now + 3600; while (w.Now < end && !p.Dead && run.MoveNext()) { bot.Feed(); w.Tick(); foreach (var e in w.Events) if (e.Kind == "msg") bot.Heard(e); w.Events.Clear(); }
        Console.WriteLine($"  {(ok ? "got there" : "did not get there")}: {bot.GroundLine()}"); if (!ok && bad.Count == 0) bad.Add("did not get there"); return bad;
    }
    /// <summary>A rover set down by the far end of a camp's hangar, the way to its goal through the hangar: the bot's map shows the camp's buildings, so it plans round them rather than into them (day 0.74 of a career on seed 7, where it backed off and round 76 times). Returns the bumps on the way, or -1 if it never got there.</summary>
    public static int PastCamp(ulong seed)
    {
        var w = World.Create(seed, "Bot1", false, true); var p = w.Players[0]; var camp = w.Sys.Sites.First(x => x.Type == "Outpost"); w.Submit(p.Id, new CCheat("dock " + camp.Name)); w.Tick();
        var at = new D3(-5.4, 0, -36.5); at = at.With(1, w.Floor(camp.Ground, at)); var v = new Rover { Id = "rv9", Owner = p.Id, Frame = camp.Ground, Pos = at, Rot = Quat.Look(new D3(1, 0, 0.3), D3.Up), Battery = 90 }; w.Rovers.Add(v);
        p.Seated = p.AtTerminal = false; p.SuitOn = true; p.Frame = v.Frame; p.Pos = v.Pos; p.Rot = v.Rot; p.Vel = D3.Zero; p.Walking = false; p.Up = D3.Up; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id;
        var goal = new D3(-40, 0, 110); var bot = new Bot(() => w, p.Id, x => Console.WriteLine("  ISSUE " + x)); bool ok = false;
        var run = bot.DriveTo(v.Id, goal, r => ok = r).GetEnumerator(); double end = w.Now + 600; while (w.Now < end && run.MoveNext()) { w.Tick(); w.Events.Clear(); }
        return ok ? bot.Bumps : -1;
    }
    sealed partial class Bot
    {
        /// <summary>For <see cref="PastCamp"/>: in the seat of a vehicle, to a point of its frame.</summary>
        public IEnumerable<bool> DriveTo(string vid, D3 goal, Action<bool> done) { _vid = vid; var m = MarkAt(V!.Frame, goal); return Drive(() => WorldAt(m), 8, "past the camp", done); }
        /// <summary>For <see cref="DriveOn"/>: on from where the career left it, in the seat of its vehicle.</summary>
        public IEnumerable<bool> On(string to, Action<bool> done)
        {
            _vid = P.Rides; if (V == null) { Bad("not in a vehicle"); done(false); yield break; } var job = P.Jobs.FirstOrDefault(c => W.PlaceOf(c.Site) != null);
            bool ok = true; if (to is "job" or "round" && job != null) { var pl = W.PlaceOf(job.Site)!; foreach (var x in Drive(() => WorldAt(MarkDir(pl.Body, pl.N)), 45, $"on to {pl.Name}", r => ok = r)) yield return x; if (to == "job" || !ok) { done(ok); yield break; } }
            foreach (var x in Drive(() => S.Pos, 4, "on to the ship", done, () => S.Landed && V is { } hv && Gap(S, W.RoverPose(hv).pos) < World.RoverLoad - 2)) yield return x;
        }
        /// <summary>For a trial of hiring: never buys a vehicle of its own.</summary>
        public bool NoBuy;
        public int Bumps; public int Drives, GroundJobs, Hires, Failed, NoWay; public double Driven; public long GroundEarned;
        /// <summary>When the bot next looks for work on the ground: not in its first hours, and a while after each go.</summary>
        double _groundNext = 2 * 3600;
        static readonly bool Talk = Environment.GetEnvironmentVariable("CAREER_GROUND_LOG") == "1";
        void Log(string x) { if (Talk) Console.WriteLine($"      {_id} {W.Now / 86400:0.000}: {x}"); }
        public string GroundLine() => Drives == 0 && Hires == 0 ? "" : $"  ground: {GroundJobs} jobs ({GroundEarned} cr), {Drives} drives, {Driven / 1000:0.0} km, {Hires} hires, {Failed} failed{(NoWay > 0 ? $", {NoWay} with no way there" : "")}";

        string _vid = ""; Rover? V => W.Rovers.FirstOrDefault(v => v.Id == _vid);
        /// <summary>A point fixed to a body's ground, in the body's axes.</summary>
        readonly record struct Mark(int Body, D3 L);
        D3 WorldOf(string f, D3 at) { var (fp, _, fr, _) = W.FramePose(f); return fp + fr * at; }
        D3 Into(string f, D3 wp) { var (fp, _, fr, _) = W.FramePose(f); return fr.Inv() * (wp - fp); }
        Mark MarkAt(string f, D3 at) { int b = W.GroundBody(f); if (b < 0 && W.Site(f) is { Ground: not "" } gs) b = W.GroundBody(gs.Ground);   /* a port's bay floor: the body it stands on */ return new(b, W.BodyRot(b, W.Now).Inv() * (WorldOf(f, at) - W.BodyNow[b])); }
        Mark MarkDir(int b, D3 n) { var bd = W.Sys.Bodies[b]; return new(b, n * (bd.R + bd.Land.Height(n))); }
        static double Gap(Ship s, D3 wp) { var l = s.Rot.Inv() * (wp - s.Pos); return (l - s.Def.Envelope.Closest(l)).Length; }
        D3 WorldAt(Mark m) => W.BodyNow[m.Body] + W.BodyRot(m.Body, W.Now) * m.L;

        /// <summary>A step on foot to a point of a frame, standing on its floor.</summary>
        void Walk(string frame, D3 at) { var p = P; p.Seated = p.AtTerminal = p.Crouched = false; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Frame = frame; var h = W.Floor(frame, at); p.Pos = double.IsFinite(h) && Math.Abs(h - at.Y) < 20 ? at.With(1, h) : at; }
        void Face(D3 wp) { var p = P; var aim = Into(p.Frame, wp) - p.Eye; if (aim.Length < 1e-6) return; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z).Length < 1e-6 ? D3.Forward : new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(Math.Clamp(aim.Norm().Y, -1, 1)); }
        IEnumerable<bool> Press(MoveInput i, double secs = 0.2) { W.Submit(_id, new CInput(i)); foreach (var x in Wait(secs)) yield return x; W.Submit(_id, new CInput(default)); foreach (var x in Wait(0.1)) yield return x; }
        string Said(int n = 3) => string.Join(" | ", _said.TakeLast(n));

        /// <summary>Beside a parked vehicle, at a point in its axes, looking at another.</summary>
        IEnumerable<bool> Beside(D3 off, D3 look) { var v = V!; Walk(v.Frame, v.Pos + v.Rot * off); foreach (var x in Wait(0.3)) yield return x; v = V!; var (vp, vr) = W.RoverPose(v); Face(vp + vr * look); }
        D3 SideOff(Rover v, double side, double z = 0) => new(side * (v.Def.Body.Max.X + 1.5), 0, z);
        D3 SideLook(Rover v, double z = 0) => new(0, Math.Min(1.2, v.Def.Body.Max.Y * 0.6), z);
        /// <summary>Into the driver's seat, from whichever side lets them see it.</summary>
        IEnumerable<bool> GetIn(Action<bool> done)
        {
            foreach (var side in new[] { -1.0, 1, -1.4, 1.4 })
            {
                var v = V; if (v == null) break; foreach (var x in Beside(SideOff(v, side), SideLook(v))) yield return x;
                if (W.Look(P)?.Key != "rover" + v.Id) continue; foreach (var x in Press(new() { Use = true })) yield return x; if (P.Rides == v.Id && v.Rider == _id) { done(true); yield break; }
            }
            Bad($"could not get into {_vid}: look {W.Look(P)?.Key} '{W.Look(P)?.Use}' | {Said()}"); done(false);
        }
        /// <summary>Brakes to a stop, then out of the seat.</summary>
        IEnumerable<bool> GetOut(Action<bool> done)
        {
            foreach (var x in Stop()) yield return x; foreach (var x in Press(new() { Use = true })) yield return x; foreach (var x in Wait(0.3)) yield return x;
            if (P.Rides != "" || !P.Walking) { Bad($"could not get out of {_vid}: rides '{P.Rides}' speed {P.Vel.Length:0.00} | {Said()}"); done(false); yield break; } done(true);
        }
        IEnumerable<bool> Stop() { for (int i = 0; i < 60 * 40 && P.Vel.With(1, 0).Length > 0.05; i++) { W.Submit(_id, new CInput(new() { Jump = true })); yield return true; } W.Submit(_id, new CInput(default)); yield return true; }

        /// <summary>Drives towards a point, steering as a person would: throttle and wheel, slower into a bend, the brake to come in; backing off and round anything it runs into. Reports a vehicle that gets nowhere, sinks into the ground or runs flat.</summary>
        /// <param name="open">Open ground: a way planned over it, and round what it runs into. In a city's streets or a bay it keeps to the line it is given, and backs off and tries again.</param>
        IEnumerable<bool> Drive(Func<D3> to, double arrive, string what, Action<bool> done, Func<bool>? there = null, bool open = true)
        {
            Drives++; Bumps = 0; double safe = 4, hurt = P.Torso, t = 0, best = 1e18, planned = 1e18, bestAt = 0, back = 0, round = 0, max = 0, lean = 0; int bumps = 0, stalls = 0, plans = 0; Mark? via = null; List<Mark>? route = null; bool sunk = false; const double dt = World.Dt; var trail = new Queue<D3>();
            { var p0 = P; max = (Into(p0.Frame, to()) - p0.Pos).With(1, 0).Length / (Math.Min(9, V!.Def.Top) * 0.3) + 300; }
            while (true)
            {
                var p = P; var v = V; if (v == null || p.Rides != v.Id || v.Rider != _id) { Bad($"{what}: out of the vehicle {_vid} while driving: rides '{p.Rides}' dead {p.Dead} | {Said()}"); done(false); yield break; }
                var k = v.Def; var fw = (p.Rot * D3.Forward).With(1, 0); fw = fw.Length > 1e-6 ? fw.Norm() : D3.Forward; var rt = fw.Cross(D3.Up); double sp = p.Vel.Dot(fw);
                var aim = (Into(p.Frame, to()) - p.Pos).With(1, 0); double d = aim.Length;
                if (d < arrive || there != null && there()) { foreach (var x in Stop()) yield return x; if (hurt - P.Torso > 25) Bad($"{what}: hurt driving with care: torso {hurt:0} to {P.Torso:0}"); Log($"{what}: there in {t:0} s, {bumps} bumps, battery {V?.Battery:0}%, torso {hurt:0} to {P.Torso:0}"); done(true); yield break; }
                if (d < best - 8) { if (d < best - 100) stalls = 0; best = d; bestAt = t; if (best < planned - 300) plans = 0; }   /* well on from where it last planned: free to plan afresh, as near a camp, whose buildings a map from kilometres off does not show */
                if (t > max || t - bestAt > 900) { Failed++; Bad($"{what}: {k.Noun()} stuck ({W.RoverAhead(p) ?? "nothing"} ahead, {Open(p, k)}) {d:0} m short after {t:0} s ({bumps} bumps, nearest {best:0} m) on {W.Sys.Bodies[W.GroundBody(p.Frame)].Name} frame {p.Frame} battery {v.Battery:0}%"); foreach (var x in Stop()) yield return x; done(false); yield break; }
                if (v.Battery <= 0) { Failed++; Bad($"{what}: {k.Noun()} battery flat {d:0} m short, after {t:0} s"); done(false); yield break; }
                if (route != null && route.Count > 1 && via == null) { var lr = (Into(p.Frame, WorldAt(route[0])) - p.Pos).With(1, 0); if (lr.Length < 15) route.RemoveAt(0); else aim = lr; }   /* along the way it planned */
                if (open && route == null && plans < 4 && (t == 0 || stalls >= 6)) { plans++; planned = d; route = Plan(p, k, to(), arrive); stalls = 0; if (route == null && t == 0 && !_cut) { NoWay++; Log($"{what}: no way there for a {k.Noun()} that it can see from the map: not tried"); done(false); yield break; } }   /* as a driver who looks at the map first */
                if (via is { } vm) { var lv = (Into(p.Frame, WorldAt(vm)) - p.Pos).With(1, 0); if ((round -= dt) <= 0 || lv.Length < 8) via = null; else aim = lv; }   /* round something: to a point off to one side first */
                double dl = aim.Length; aim = dl > 1e-6 ? aim / dl : fw; if ((int)(t * 60) % 6 == 0) { safe = Safe(p, k); lean = open ? Lean(p, k, aim) : 0; }
                var go = Quat.Axis(D3.Up, lean) * aim; double ang = Math.Atan2(go.Dot(rt), go.Dot(fw)); MoveInput i;
                if (back > 0) { back -= dt; i = new() { Z = 1, X = -Math.Sign(ang) }; }   /* backed round so its nose comes to the way on: in a street, and on open ground stopped nose up or down a bank as steep as its tyres hold, where straight back and on again only meets the bank again */
                else { double want = Math.Min(Math.Min(Math.Min(k.Top, 9), safe), 2 + dl * 0.25); if (Math.Abs(ang) > 0.5) want = Math.Min(want, 3.5); i = new() { X = Math.Clamp(ang * 2.5, -1, 1), Z = sp < want ? -1 : 0, Jump = sp > want + 2 }; }
                if ((int)(t * 60) % 60 == 0 && back <= 0) { trail.Enqueue(MarkAt(p.Frame, p.Pos).L); while (trail.Count > 10) trail.Dequeue(); }   /* where it was each second, going forward */
                if (back <= 0 && trail.Count == 10 && (trail.Peek() - trail.Last()).Length < 3)
                {   // getting nowhere: back off, and go round by a point off to one side, further round each time
                    if (stalls >= 5) route = null;   /* the plan is no good from here: plan again */
                    bumps++; Bumps++; int nb = ++stalls; trail.Clear(); back = open ? 1.5 : 3; double turn = (nb % 2 == 0 ? 1 : -1) * (50 + 20 * ((nb - 1) / 2 % 3)) * Math.PI / 180, far = Math.Min(800, 60 * (1 + (nb - 1) / 2));
                    if (open) { via = MarkAt(p.Frame, p.Pos + Quat.Axis(D3.Up, turn) * aim * far); round = 20 + far / 4; }
                }
                double torso0 = p.Torso, was = p.Vel.With(1, 0).Length; int g0 = p.Grounded; var vel0 = p.Vel;
                W.Submit(_id, new CInput(i)); yield return true; t += dt; Driven += p.Vel.With(1, 0).Length * dt;
                if (P.Torso < torso0 - 0.01) Log($"  HURT {torso0 - P.Torso:0.0}: grounded {g0} to {P.Grounded}, vy {vel0.Y:0.00} to {P.Vel.Y:0.00}, speed {was:0.0} to {P.Vel.With(1, 0).Length:0.0}, g {W.Sys.Bodies[W.GroundBody(P.Frame)].SurfaceG:0.00}");
                if ((int)(t * 60) % 60 == 0)
                {
                    p = P; var h = W.Floor(p.Frame, p.Pos); if ((int)t % 30 == 0) Log($"  {what}: {d:0} m to go, {sp:0.0} m/s, lean {lean:0.0} safe {safe:0.0} via {via != null}, {bumps} bumps, battery {v.Battery:0}%"); if (double.IsNaN(p.Pos.X) || double.IsNaN(p.Vel.X)) { Bad($"{what}: vehicle position NaN"); done(false); yield break; }
                    if (!sunk && p.Grounded > 0 && double.IsFinite(h) && p.Pos.Y < h - 0.75) { sunk = true; var f2 = (p.Rot * D3.Forward).With(1, 0).Norm(); var r2 = f2.Cross(D3.Up); string ws = string.Join(" ", new[] { (-1, 1), (1, 1), (-1, -1), (1, -1), (0, 0), (0, 1), (0, -1) }.Select(q => (W.Floor(p.Frame, p.Pos + r2 * (q.Item1 * k.HalfTrack) + f2 * (q.Item2 * k.HalfBase)) - p.Pos.Y).ToString("0.00")));
                        Bad($"{what}: {k.Noun()} {h - p.Pos.Y:0.00} m into the ground at {p.Frame} {p.Pos} speed {sp:0.0} grounded {p.Grounded}; the ground under its wheels and middle {ws}, without boulders {W.Floor(p.Frame, p.Pos, false) - p.Pos.Y:0.00} in the middle"); }
                }
            }
        }
        /// <summary>A way across the ground to a point, as a driver would pick it from the map: a search over ten-metre squares round the straight line, never up or down a slope too steep for the vehicle, a little against climbing.
        /// Points about every sixty metres along it, to the goal itself; null if the ground near the line leaves no way.</summary>
        List<Mark>? Plan(Player p, VehicleDef k, D3 goalWorld, double arrive) { _cut = false; return Plan(p, k, goalWorld, arrive, k.Slope * 0.7) ?? Plan(p, k, goalWorld, arrive, k.Slope - 3); }
        /// <summary>Whether the last search gave up for its size rather than for want of a way.</summary>
        bool _cut;   /* with room to spare on the slopes, else as steep as it climbs */
        List<Mark>? Plan(Player p, VehicleDef k, D3 goalWorld, double arrive, double deg)
        {
            const double C = 10; string f = p.Frame; var o = p.Pos; var gl = Into(f, goalWorld); var flat = (gl - o).With(1, 0); double L = flat.Length; if (L < 60) return new() { MarkAt(f, gl) };
            var u = flat / L; var vv = u.Cross(D3.Up); int n = (int)Math.Ceiling(L / C), wide = (int)Math.Ceiling(Math.Clamp(L / 4, 300, 1500) / C), lo = -20; double lim = Math.Tan(deg * Math.PI / 180);
            var hs = new Dictionary<(int, int), double>(); D3 At(int i, int j) => o + u * (i * C) + vv * (j * C);
            double H(int i, int j) { if (!hs.TryGetValue((i, j), out var h)) { h = W.Floor(f, At(i, j), false); hs[(i, j)] = h; } return h; }
            double Mid(int i, int j, int i2, int j2) => W.Floor(f, (At(i, j) + At(i2, j2)) / 2, false);
            var camps = W.Sys.Sites.Where(x => x.Type == "Outpost" && x.Ground != "" && x.Ground != f && W.Spot(x.Ground) != null && (WorldOf(x.Ground, D3.Zero) - WorldOf(f, o)).Length < L + 400).Select(x => x.Ground).ToList();
            bool Wall(D3 at, double r) { if (W.Walled(f, at, r)) return true; foreach (var g in camps) { var l = Into(g, WorldOf(f, at)); if (l.With(1, 0).Length < 150 && W.Walled(g, l, r)) return true; } return false; }   /* a camp's buildings, on the map from kilometres off too: driving, they stand in its own ground's frame */
            var built = new Dictionary<(int, int), bool>(); bool Built(int i, int j) { if (!built.TryGetValue((i, j), out var b)) built[(i, j)] = b = (At(i, j) - gl).With(1, 0).Length > 15 && Wall(At(i, j).With(1, H(i, j)), 4); return b; }
            var half = new Dictionary<(int, int), bool>(); bool Between(int i, int j, int i2, int j2) { var k = (i + i2, j + j2); if (!half.TryGetValue(k, out var b)) { var m = (At(i, j) + At(i2, j2)) / 2; half[k] = b = (m - gl).With(1, 0).Length > 15 && Wall(m.With(1, W.Floor(f, m, false)), 3); } return b; }   /* nor the corner of one between two squares */   /* the buildings on the map: a camp's hangar and banks, never in the way of where it is going */
            var best = new Dictionary<(int, int), double> { [(0, 0)] = 0 }; var from = new Dictionary<(int, int), (int, int)>(); var q = new PriorityQueue<(int, int), double>(); q.Enqueue((0, 0), L); var goal = (n, 0); int seen = 0;
            while (q.Count > 0 && seen < 300000)
            {
                var c = q.Dequeue(); seen++; if (c == goal || (At(c.Item1, c.Item2) - gl).With(1, 0).Length < Math.Max(arrive, C)) { goal = c; break; }
                double h0 = H(c.Item1, c.Item2); if (!double.IsFinite(h0)) continue;
                for (int di = -1; di <= 1; di++) for (int dj = -1; dj <= 1; dj++)
                {
                    if (di == 0 && dj == 0) continue; var e = (c.Item1 + di, c.Item2 + dj); if (e.Item1 < lo || e.Item1 > n - lo || Math.Abs(e.Item2) > wide) continue;
                    double run = C * Math.Sqrt(di * di + dj * dj), h1 = H(e.Item1, e.Item2), hm = Mid(c.Item1, c.Item2, e.Item1, e.Item2); if (!double.IsFinite(h1 + hm) || Built(e.Item1, e.Item2) || Between(c.Item1, c.Item2, e.Item1, e.Item2)) continue;
                    double lc = Math.Max(Math.Abs(c.Item1), Math.Abs(c.Item2)) <= 2 ? Math.Max(lim, 0.8) : lim; if (Math.Abs(hm - h0) > lc * run / 2 || Math.Abs(h1 - hm) > lc * run / 2) continue;   /* off the steep patch it may have come to a stop on at a crawl, as steep as its tyres hold: else no way out of it at all */
                    double g = best[c] + run + Math.Max(0, h1 - h0) * 2; if (best.TryGetValue(e, out var old) && old <= g) continue; best[e] = g; from[e] = c; q.Enqueue(e, g + 1.5 * (At(e.Item1, e.Item2) - gl).With(1, 0).Length);   /* weighted towards the goal: a good way soon, not the best one late */
                }
            }
            if (!from.ContainsKey(goal) && goal != (0, 0)) { _cut |= seen >= 300000; Log($"  no way found over the ground under {deg:0} degrees: {seen} squares looked at"); return null; }
            var path = new List<(int, int)>(); for (var c = goal; c != (0, 0); c = from[c]) path.Add(c); path.Reverse();
            bool Corner(int i) => i > 0 && i + 1 < path.Count && (path[i + 1].Item1 - path[i].Item1, path[i + 1].Item2 - path[i].Item2) != (path[i].Item1 - path[i - 1].Item1, path[i].Item2 - path[i - 1].Item2) && Enumerable.Range(-2, 5).Any(a => Enumerable.Range(-2, 5).Any(b => built.GetValueOrDefault((path[i].Item1 + a, path[i].Item2 + b))));   /* a turn beside a building: kept, so it does not cut the corner through it */
            bool walls = built.Values.Any(x => x); D3 Pt(int i) => i < 0 ? o : At(path[i].Item1, path[i].Item2);
            bool Clear(int a, int b) { var pa = Pt(a); var pb = Pt(b); int m = (int)Math.Ceiling((pb - pa).With(1, 0).Length / 2); for (int j = 1; j < m; j++) { var q = pa + (pb - pa) * ((double)j / m); if ((q - gl).With(1, 0).Length > 15 && Wall(q.With(1, W.Floor(f, q, false)), 2.5)) return false; } return true; }   /* the straight line it will drive from one point to the next, clear of the buildings */
            var marks = new List<Mark>(); for (int i = 0, last = -1; i < path.Count; i++) if (i - last >= 6 || Corner(i) || walls && i + 1 < path.Count && !Clear(last, i + 1)) { last = i; marks.Add(MarkAt(f, At(path[i].Item1, path[i].Item2).With(1, H(path[i].Item1, path[i].Item2)))); } marks.Add(MarkAt(f, gl)); Log($"  a way over the ground: {path.Count * C / 1000:0.0} km for {L / 1000:0.0} km straight, {seen} squares looked at"); return marks;
        }
        /// <summary>For a report: how far the ground lets it go each way round from where it is, before a slope or a step too much for it, m (north first).</summary>
        string Open(Player p, VehicleDef k)
        {
            var o = new List<string>(); double lim = Math.Tan(k.Slope * Math.PI / 180);
            for (int a = 0; a < 12; a++) { var dir = Quat.Axis(D3.Up, a * Math.PI / 6) * D3.Forward; double h = W.Floor(p.Frame, p.Pos), r = 0; for (; r < 400; r += 2) { double h2 = W.Floor(p.Frame, p.Pos + dir * (r + 2)); if (!double.IsFinite(h2) || Math.Abs(h2 - h) > Math.Max(k.Step, 2 * lim)) break; h = h2; } o.Add($"{r:0}"); }
            return "open " + string.Join("/", o);
        }
        /// <summary>Which way off the line to the goal looks drivable, as a driver sees the ground ahead: the least turn whose next twenty metres neither climb nor fall too steeply.</summary>
        double Lean(Player p, VehicleDef k, D3 aim)
        {
            double lim = Math.Tan(k.Slope * 0.75 * Math.PI / 180);
            foreach (var a in new[] { 0, 0.35, -0.35, 0.7, -0.7, 1.05, -1.05, 1.4, -1.4 })
            {
                var dir = Quat.Axis(D3.Up, a) * aim; double h = W.Floor(p.Frame, p.Pos); bool fine = double.IsFinite(h); if (!fine) return 0;
                for (int r = 2; r <= 20 && fine; r += 2) { double h2 = W.Floor(p.Frame, p.Pos + dir * r); if (!double.IsFinite(h2)) return 0; fine = Math.Abs(h2 - h) / 2 < lim; h = h2; }   /* every two metres: a small crater's wall is no wider */
                if (fine) return a;   /* nor fall away so steeply it could not climb back */
            }
            return 0;
        }

        /// <summary>How fast a careful driver takes the ground ahead: slow enough over a crest that the wheels stay on it (v² under the weight over the crest's curvature), and slow towards a bank too steep to climb.</summary>
        double Safe(Player p, VehicleDef k)
        {
            var f = (p.Rot * D3.Forward).With(1, 0); if (f.Length < 1e-3) return 4; f = f.Norm(); int gb = W.GroundBody(p.Frame); double g = gb >= 0 ? W.Sys.Bodies[gb].SurfaceG : 9.81, v = k.Top;
            var h = new double[9]; for (int i = 0; i < 9; i++) { h[i] = W.Floor(p.Frame, p.Pos + f * (i * 4)); if (!double.IsFinite(h[i])) return v; }
            for (int i = 1; i < 8; i++) { double kappa = -(h[i + 1] - 2 * h[i] + h[i - 1]) / 16; if (kappa > 1e-4) v = Math.Min(v, Math.Sqrt(g / kappa) * 0.8); if ((h[i] - h[i - 1]) / 4 > Math.Tan(k.Slope * Math.PI / 180) * 0.9) v = Math.Min(v, 3 + i); }
            return Math.Max(3, v);
        }
        /// <summary>Into the ship and onto the pilot's seat (a step), and sit down through the seat itself.</summary>
        IEnumerable<bool> Sit()
        {
            var s = S; var p = P; if (p.Seated && p.Frame == s.Id) yield break; if (p.Rides != "") Bad($"stepping aboard while riding {p.Rides}");
            p.Seated = p.AtTerminal = p.Crouched = false; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Frame = s.Id; p.Pos = s.Def.Stand; foreach (var x in Wait(0.3)) yield return x;
            var f = S.Def.Fix("seat"); var c = f.Box.Center; p = P; if (p.Frame == S.Id) { var v = c - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); } else Face(WorldOf(S.Id, c));
            foreach (var x in Press(new() { Use = true })) yield return x; foreach (var x in Wait(0.4)) yield return x;
            if (!P.Seated) { Bad($"could not sit down again aboard {S.Name}: frame {P.Frame} look {W.Look(P)?.Key} | {Said()}"); P.Frame = S.Id; P.Pos = S.Def.Seat; P.Seated = true; }
        }
        /// <summary>Into the ship's hold, standing (a step).</summary>
        IEnumerable<bool> InHold() { var s = S; var p = P; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Seated = p.AtTerminal = p.Crouched = false; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Frame = s.Id; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; foreach (var x in Wait(0.3)) yield return x; }
        /// <summary>The suit from the airlock locker, put on there, and canisters of air for a long drive.</summary>
        IEnumerable<bool> Suit()
        {
            if (!P.SuitOn && !P.Has("suit"))
            {
                var s = S; var f = s.Def.Fix("locker"); var p = P; p.Seated = false; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Frame = s.Id; var flat = f.Face.With(1, 0).Norm(); p.Pos = (f.Box.Center + flat * 1.0).With(1, s.Def.Rooms[f.Room].Box.Min.Y + 0.05); foreach (var x in Wait(0.3)) yield return x;
                p = P; if (p.Frame == S.Id) { var v = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); } else Face(WorldOf(S.Id, f.Box.Center));
                foreach (var x in Press(new() { Use = true }, 1.2)) yield return x;   /* held, as the locker asks */
                if (!P.SuitOn && !P.Has("suit")) Bad($"no suit from the locker: look {W.Look(P)?.Key} '{W.Look(P)?.Use}' | {Said()}");
            }
            if (!P.SuitOn && P.Has("suit")) foreach (var x in Say(new CItem("suit"))) yield return x;
            if (!P.Has("drill") && S.Cargo.GetValueOrDefault("drill") > 0) { var s = S; var p = P; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Seated = false; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Frame = s.Id; p.Pos = new D3(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); foreach (var x in Wait(0.3)) yield return x; foreach (var x in Say(new CItem("take", "drill"))) yield return x; }   /* the drill is kept in the hold */
            if (!P.SuitOn) yield break; P.Boots = false;
        }
        IEnumerable<bool> Stock() { var st = St(Here); foreach (var (g, n) in new[] { ("o2can", 3), ("cell", 3), ("water", 6), ("ration", 4) }) if (P.Bag.GetValueOrDefault(g) < n && st.Stock.GetValueOrDefault(g) >= 1) foreach (var x in Say(new CTrade("buy", g, n - P.Bag.GetValueOrDefault(g), false))) yield return x; }   /* hours out there: water above all */
        /// <summary>Breathing and keeping warm out there: a fresh canister when the suit runs low.</summary>
        void SuitUp() { var p = P; if (!p.SuitOn) return; if (p.SuitO2 < 30 && p.Bag.GetValueOrDefault("o2can") > 0) W.Submit(_id, new CItem("use", "o2can")); if (p.SuitBattery < 30 && p.Bag.GetValueOrDefault("cell") > 0) W.Submit(_id, new CItem("use", "cell")); }

        /// <summary>For a trial: up from one place to another by the docking autopilot, as the career flies.</summary>
        public IEnumerable<bool> Lift(string from, string to, Action<bool> done) { _at = from; foreach (var x in Sit()) yield return x; foreach (var x in Fly(to, done)) yield return x; }
        /// <summary>A trial: seated, the right work on the board, then the ground work.</summary>
        public IEnumerable<bool> Try(string what)
        {
            foreach (var x in Sit()) yield return x; _groundNext = 0; var st = St(Here);
            if (what == "hop")
            {   // down by a place on the ground, as the set-down autopilot takes a ship to the job's place, and back up to the camp
                for (int k = 0; k < 300 && !st.Board.Any(c => c.Kind == "stake" && W.PlaceOf(c.Site) is { } pl && Km(Here, pl) > 6); k++) { st.Board.Clear(); W.Econ.NextTick = W.Now; yield return true; }
                var job = st.Board.First(c => c.Kind == "stake" && W.PlaceOf(c.Site) is { } pl && Km(Here, pl) > 6); string camp = Here; foreach (var x in Say(new CTrade("accept", job.Id))) yield return x;
                bool down = false; foreach (var x in SetDown(r => down = r, job.Site)) yield return x;
                Log($"set down {(S.Pos - W.SiteNow[camp].pos).Length:0} m from the camp, landed {S.Landed} | {string.Join(" | ", S.Log.TakeLast(2))}");
                foreach (var x in Back(camp, job)) yield return x; Log($"back: {S.Dock} at {S.DockedAt}, hull {S.Hull:0}"); yield break;
            }
            if (what is "camp" or "rover" or "bike") for (int k = 0; k < 300 && !st.Board.Any(c => c.Kind == "stake" && W.PlaceOf(c.Site) is { } pl && Km(Here, pl) < 10); k++) { st.Board.Clear(); W.Econ.NextTick = W.Now; yield return true; }
            if (what is "hauler" or "cityrover" or "citybike") { string kind = what == "hauler" ? "freight" : "courier"; for (int k = 0; k < 300 && !st.Board.Any(c => c.Kind == kind && (what != "hauler" || c.Qty >= 2)); k++) { st.Board.Clear(); W.Econ.NextTick = W.Now; yield return true; } }
            Log("the board: " + string.Join(", ", st.Board.Select(c => c.Title))); foreach (var x in Ground()) yield return x;
        }
        /// <summary>At a stop: work on the ground if there is any to be had and the bot can pay for the vehicle.</summary>
        IEnumerable<bool> Ground()
        {
            if (S.SysId != StarSystem.Home) yield break; foreach (var x in Pelican()) yield return x;
            if (W.Now < _groundNext || P.Dead || S.Dock != DockState.Docked || W.Site(Here) is not { } site) yield break;
            if (site.Type == "Outpost") foreach (var x in Camp()) yield return x;
            else if (site.Type == "City") foreach (var x in Town()) yield return x;
            if (P.Rides != "" || !P.Seated) { Bad($"after the ground work, not in the seat: rides '{P.Rides}' frame {P.Frame}"); foreach (var x in Sit()) yield return x; }
        }
        /// <summary>Things that must hold of the bot's vehicles, between stops: each one somewhere real, none below the ground, its battery in bounds; and every crate the bot carries for a freight job is still in its hold, on a vehicle or in its arms.</summary>
        void CheckGround()
        {
            foreach (var v in W.Rovers.Where(v => v.Owner == _id))
            {
                if (double.IsNaN(v.Pos.X) || double.IsNaN(v.Pos.Y)) Bad($"vehicle {v.Id} position is NaN"); if (v.Battery < 0 || v.Battery > 100.01) Bad($"vehicle {v.Id} battery {v.Battery}");
                if (v.Rider == "" && W.GroundBody(v.Frame) >= 0) { double g = W.Floor(v.Frame, v.Pos); if (double.IsFinite(g) && v.Pos.Y < g - 1) Bad($"vehicle {v.Id} parked {g - v.Pos.Y:0.0} m under the ground"); }
            }
            int owed = P.Jobs.Where(c => c.Kind == "freight").Sum(c => c.Qty - c.Got), held = W.Ships.Where(x => x.Owner == _id && !x.Destroyed).Sum(x => x.Cargo.GetValueOrDefault("crate")) + W.Rovers.Where(v => v.Owner == _id).Sum(v => v.Tray.Count(d => d.Big == "crate")) + (P.Load is { Big: "crate" } ? 1 : 0);
            if (held < owed) Bad($"crates lost: {owed} owed on freight jobs, {held} in hand, hold and trays");
        }
        /// <summary>A Pelican, once the loan is paid and the bot can buy one with money to spare: a ship that can come down to a city's port, for the city work. Bought standing in the station, so the old ship goes below; then aboard the new one.</summary>
        IEnumerable<bool> Pelican()
        {
            var h = HullDef.All.First(x => x.Id == "pelican"); if (S.Model == h.Id || P.Loan.Debt > 0 || P.Credits < h.Price + 40000 || P.Jobs.Count > 0 || S.Cargo.Any(c => c.Value > 0 && !VehicleDef.IsVehicle(c.Key)) || W.Fleet(P).Count() >= World.FleetMax || W.Site(Here)?.Def != "station") yield break;
            var old = S; long c0 = P.Credits; var p = P; p.Seated = p.AtTerminal = false; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Frame = Here; p.Pos = W.DefOf(W.Site(Here)!).Clinic; p.Rot = Quat.Identity;   /* a step out into the station */
            foreach (var x in Wait(0.5)) yield return x; foreach (var x in Say(new CTrade("buyship", h.Id))) yield return x;
            if (S.Model != h.Id) { Bad($"could not buy a Pelican at {Here} with {c0} cr: {Said()}"); foreach (var x in Sit()) yield return x; yield break; }
            if (c0 - P.Credits != h.Price) Bad($"a Pelican cost {c0 - P.Credits}, not {h.Price}");
            if (S.Dock == DockState.Stored) foreach (var x in Say(new CTrade("recall", S.Id))) yield return x;
            if (S.Dock != DockState.Docked) { Bad($"the new Pelican at {Here} is not in a bay: {S.Dock} | {Said()}"); P.Flies = old.Id; foreach (var x in Sit()) yield return x; yield break; }
            Log($"bought a Pelican at {Here}; the {old.Name} is {old.Dock}"); foreach (var x in Sit()) yield return x;
        }
        /// <summary>A camp to go and work at, when the bot is flush enough and has not been on the ground for a while.</summary>
        string? CampWanted() => W.Now < _groundNext || P.Jobs.Count > 0 || P.Credits < World.HireDeposit + 2500 ? null : Stops.Where(o => W.Site(o.Id)?.Type == "Outpost" && o.Id != Here).OrderBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length).FirstOrDefault()?.Id;

        /// <summary>Kilometres from a camp to a place.</summary>
        double Km(string camp, Place pl) { var a = MarkAt(W.Site(camp)!.Ground, Into(W.Site(camp)!.Ground, W.SiteNow[camp].pos)); return a.Body != pl.Body ? 1e9 : (a.L - MarkDir(pl.Body, pl.N).L).Length / 1000; }
        /// <summary>Camp work: a claim to stake or samples to dig, by a rover of its own (out of the hold of the ship set down beside the camp) or one hired at the berth desk.</summary>
        IEnumerable<bool> Camp()
        {
            string camp = Here; var st = St(camp); _groundNext = W.Now + 4 * 3600;
            string kind = S.Cargo.GetValueOrDefault("rover") > 0 ? "rover" : S.Cargo.GetValueOrDefault("bike") > 0 ? "bike" : "";
            if (kind == "" && !NoBuy && P.Credits > Items.Get("rover").Price * 2 + 6000 && st.Stock.GetValueOrDefault("rover") >= 1 && Room("rover") >= 1) { long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", "rover", 1, true))) yield return x; if (S.Cargo.GetValueOrDefault("rover") > 0) { kind = "rover"; Log($"bought a rover at {camp} for {c0 - P.Credits}"); } }
            bool own = kind != ""; double reach = own ? Math.Min(15, VehicleDef.Of(kind).Range * 0.4 / 1000) : 12;   /* an hour or two out, not a day */
            if (!own && (P.Credits < World.HireDeposit + 1500 || W.HiredBy(P) != null)) yield break;
            bool drill = P.Has("drill") || S.Cargo.GetValueOrDefault("drill") > 0;
            var job = st.Board.Where(c => (c.Kind == "stake" || c.Kind == "assay" && drill && kind != "bike") && W.PlaceOf(c.Site) is { } pl && Km(camp, pl) < reach).OrderBy(c => W.PlaceOf(c.Site) is { } pl ? Km(camp, pl) : 1e9).FirstOrDefault();
            if (job == null || P.Jobs.Count >= 5) { Log($"no camp work in reach at {camp}: {string.Join(", ", st.Board.Select(c => $"{c.Kind} {(W.PlaceOf(c.Site) is { } pl ? Km(camp, pl) : -1):0} km"))}"); yield break; }
            foreach (var x in Say(new CTrade("accept", job.Id))) yield return x; if (!P.Jobs.Contains(job)) { Bad($"could not take {job.Title} | {Said()}"); yield break; }
            var place = W.PlaceOf(job.Site)!; Log($"{job.Kind} at {place.Name}, {Km(camp, place):0.0} km, by {(own ? "its own " + kind : "a hired rover")}"); foreach (var x in Stock()) yield return x;
            bool ok = false; Mark home;
            if (own)
            {   // off the roof pad and down on the ground beside the camp, then the vehicle out of the hold
                foreach (var x in SetDown(r => ok = r)) yield return x; if (!ok) { foreach (var x in Back(camp, job)) yield return x; yield break; }
                foreach (var x in Suit()) yield return x; foreach (var x in InHold()) yield return x; var had = W.Rovers.Select(v => v.Id).ToHashSet(); foreach (var x in Say(new CItem("take", kind))) yield return x;
                var nv = W.Rovers.FirstOrDefault(v => !had.Contains(v.Id) && v.Owner == _id); if (nv == null) { Failed++; Bad($"the {kind} would not come out of the hold beside {camp}: {Said()}"); foreach (var x in Back(camp, job)) yield return x; yield break; }
                _vid = nv.Id; home = MarkAt(nv.Frame, nv.Pos);
            }
            else
            {
                long c0 = P.Credits; foreach (var x in Say(new CTrade("hire"))) yield return x; var hv = W.HiredBy(P);
                if (hv == null) { Log($"no hire at {camp}: {Said(1)}"); foreach (var x in Say(new CTrade("quit", job.Id))) yield return x; yield break; }
                Hires++; if (c0 - P.Credits != World.HireDeposit) Bad($"hire took {c0 - P.Credits} cr, not the deposit"); _vid = hv.Id; home = MarkAt(hv.Frame, hv.Pos); foreach (var x in Suit()) yield return x;
            }
            foreach (var x in GetIn(r => ok = r)) yield return x;
            if (ok && own && V is { } ov) { var (vp, _) = W.RoverPose(ov); var gf = Into(ov.Frame, vp) - Into(ov.Frame, S.Pos); var outw = gf.With(1, 0).Length > 1e-3 ? gf.With(1, 0).Norm() : D3.Forward; var lead = MarkAt(ov.Frame, ov.Pos + outw * 25); foreach (var x in Drive(() => WorldAt(lead), 6, $"{camp}: out from beside the ship", r => { }, null, false)) yield return x; }   /* away from her side first: the way may lie past her */
            if (ok) foreach (var x in Drive(() => WorldAt(MarkDir(place.Body, place.N)), 45, $"{camp} to {place.Name}", r => ok = r)) yield return x;
            if (ok) foreach (var x in GetOut(r => ok = r)) yield return x;
            if (ok) foreach (var x in Work(job, place)) yield return x;
            bool done = W.Done(P, job); if (ok && !done) Bad($"{job.Kind} at {place.Name} not done there: frame {P.Frame} got {job.Got}/{job.Qty} | {Said()}");
            if (P.Rides == "" && V != null) foreach (var x in GetIn(r => ok = r)) yield return x;
            bool back = false; if (P.Rides == _vid && V != null) foreach (var x in Drive(() => WorldAt(home), own ? 4 : 30, $"{place.Name} back to {camp}", r => back = r, own ? () => S.Landed && V is { } hv && Gap(S, W.RoverPose(hv).pos) < World.RoverLoad - 2 : null)) yield return x;
            if (P.Rides != "") foreach (var x in GetOut(r => { })) yield return x;
            if (own)
            {
                if (back) { foreach (var x in Beside(SideOff(V!, -1), SideLook(V!))) yield return x; foreach (var x in Press(new() { Alt = true })) yield return x; }
                if (back && (V != null || S.Cargo.GetValueOrDefault(kind) < 1)) { Failed++; Bad($"the {kind} would not go back into the hold: look {W.Look(P)?.Key} '{W.Look(P)?.Alt}' | {Said()}"); }
                if (V != null) { Log($"left the {kind} {_vid} on the ground"); }
                foreach (var x in Sit()) yield return x; foreach (var x in Back(camp, done ? null : job)) yield return x; if (!S.Docked()) yield break;
            }
            else
            {
                foreach (var x in Sit()) yield return x; var hv = W.HiredBy(P);
                if (hv != null) { long c0 = P.Credits; int due = W.HireDue(hv); foreach (var x in Say(new CTrade("handin"))) yield return x; if (W.HiredBy(P) == null) { if (P.Credits - c0 != World.HireDeposit - due) Bad($"handed in: {P.Credits - c0} cr back, not {World.HireDeposit - due}"); } else if (back) Bad($"could not hand the rover in at {camp}: {Said(1)}"); }
                if (!done) foreach (var x in Say(new CTrade("quit", job.Id))) yield return x;
            }
            if (done && P.Jobs.Contains(job)) { int pay = job.Pay; long c0 = P.Credits; foreach (var x in Say(new CTrade("deliver", job.Id))) yield return x; if (P.Jobs.Contains(job)) Bad($"{job.Kind} done but not paid at {camp}: {Said(1)}"); else { GroundJobs++; GroundEarned += pay; if (P.Credits - c0 != pay) Bad($"{job.Kind} paid {P.Credits - c0}, not {pay}"); } }
            _vid = "";
        }
        /// <summary>What the job asks for, once there on foot: a claim stakes itself under their feet; samples are dug with the drill at the seams of the right ore.</summary>
        IEnumerable<bool> Work(Contract job, Place place)
        {
            foreach (var x in Wait(2.5)) yield return x; if (job.Kind != "assay") yield break;
            var p = P; if (p.Frame != place.Id) { Bad($"out of the rover by {place.Name} but not in its frame: {p.Frame}"); yield break; } var def = W.PlaceDef(place); if (!W.Ready(p, "drill")) { Bad("no drill to dig samples with"); yield break; }
            foreach (var f in def.Fixtures.Where(x => x.Kind == Fx.Ore && World.OreIds[x.Idx] == job.Good).ToList())
            {
                if (job.Got >= job.Qty) break; var flat = new D3(f.Face.X, 0, f.Face.Z); if (flat.Length < 0.1) continue; Walk(place.Id, f.Box.Center + flat.Norm() * 1.1); foreach (var x in Wait(0.3)) yield return x; Face(WorldOf(place.Id, f.Box.Center));
                for (int k = 0; k < 8 && job.Got < job.Qty && W.Look(P)?.Key == f.Id; k++) foreach (var x in Press(new() { Fire = true }, 2.6)) yield return x;
            }
            W.Ready(P, ""); if (job.Got < job.Qty) Log($"dug {job.Got} of {job.Qty} {job.Good} at {place.Name}");
        }
        /// <summary>Off a camp's roof pad, and the set-down autopilot puts her on the ground near by.</summary>
        IEnumerable<bool> SetDown(Action<bool> done, string? near = null)
        {
            W.Submit(_id, new CShip("target", 0, near ?? Here)); W.Submit(_id, new CShip("launch"));   /* the camp, not the job's place: the set-down would take her beside that */ for (int i = 0; i < 60 * 90 && S.Dock != DockState.Free; i++) yield return true;
            if (S.Dock != DockState.Free) { Bad($"never got off the pad at {Here}: {S.Dock} | {Said()}"); done(false); yield break; }
            foreach (var x in Wait(4)) yield return x; W.Submit(_id, new CShip("auto", 4)); int i2 = 0; for (; i2 < 60 * 400 && !S.Landed && !S.Destroyed && !P.Dead; i2++) { if (i2 % 600 == 599 && S.Autopilot == 0) W.Submit(_id, new CShip("auto", 4)); yield return true; }
            if (!S.Landed) { Failed++; var ws = W.SiteNow[Here].pos; Bad($"the set-down autopilot did not land beside the camp in {i2 / 60} s: ap {S.Autopilot} '{S.ApNote}' hull {S.Hull:0}, {(S.Pos - ws).Length:0} m from the camp, {(S.Vel - S.RefVel).Length:0.0} m/s | {Said()}"); done(false); yield break; }
            Log($"landed by the camp in {i2 / 60} s"); done(true);
        }
        /// <summary>Back up off the ground, if down on it, and docked at the camp again; a job not done is given up.</summary>
        IEnumerable<bool> Back(string camp, Contract? quit)
        {
            if (S.Landed) { W.Submit(_id, new CShip("launch")); foreach (var x in Wait(6)) yield return x; }
            if (S.Dock != DockState.Docked || S.DockedAt != camp) { bool ok = false; foreach (var x in Fly(camp, r => ok = r)) yield return x; if (!ok) yield break; }
            if (quit != null && P.Jobs.Contains(quit)) foreach (var x in Say(new CTrade("quit", quit.Id))) yield return x;
        }

        /// <summary>Where a point of the world is on a city's plane.</summary>
        (double x, double z) PlaneAt(City c, D3 wp) => c.Plane(W.BodyRot(c.Body, W.Now).Inv() * (wp - W.BodyNow[c.Body]).Norm());
        Mark OnPlane(City c, double x, double z) => MarkDir(c.Body, c.Dir(x, z));
        static double Line(double v) => Math.Round(v / StarSystem.CityPitch) * StarSystem.CityPitch;
        /// <summary>Along the middles of the streets from a point on one to a point on another, as a driver would: the shortest way by the crossings, never turned round in the street, and not through the port's grounds.
        /// The start may go either way along its street, or only the way given (+1 or -1 along it).</summary>
        static List<(double x, double z)> Streets(City c, (double x, double z) a, (double x, double z) b, int head = 0)
        {
            const double Pi = StarSystem.CityPitch; bool OnX(double v) => Math.Abs(v - Line(v)) < 1;   /* on a street that runs along z (x on a grid line) */
            bool Open((double x, double z) u, (double x, double z) v) => !c.InGrounds((u.x + v.x) / 2, (u.z + v.z) / 2);
            (int, int)[] dirs = { (1, 0), (-1, 0), (0, 1), (0, -1) }; bool az = OnX(a.x);   /* a runs along z if its x is on a line */
            var dist = new Dictionary<(long, long, int), double>(); var from = new Dictionary<(long, long, int), (long, long, int)>(); var q = new PriorityQueue<(long, long, int), double>();
            foreach (int sgn in head == 0 ? new[] { 1, -1 } : new[] { head })
            {   // the first crossing along a's street, each way it may go
                long i = az ? (long)Math.Round(a.x / Pi) : (long)(sgn > 0 ? Math.Floor(a.x / Pi + 1 - 1e-6) : Math.Ceiling(a.x / Pi - 1 + 1e-6)), j = az ? (long)(sgn > 0 ? Math.Floor(a.z / Pi + 1 - 1e-6) : Math.Ceiling(a.z / Pi - 1 + 1e-6)) : (long)Math.Round(a.z / Pi);
                int d = az ? (sgn > 0 ? 2 : 3) : (sgn > 0 ? 0 : 1); var k = (i, j, d); double cost = Math.Abs(i * Pi - a.x) + Math.Abs(j * Pi - a.z);
                if (Open(a, (i * Pi, j * Pi)) && cost < dist.GetValueOrDefault(k, 1e18)) { dist[k] = cost; q.Enqueue(k, cost); }
            }
            double best = 1e18; (long, long, int)? end = null; long lo = (long)Math.Min(a.x, b.x) / (long)Pi - 4, hi = (long)Math.Max(a.x, b.x) / (long)Pi + 4, lo2 = (long)Math.Min(a.z, b.z) / (long)Pi - 4, hi2 = (long)Math.Max(a.z, b.z) / (long)Pi + 4;
            while (q.TryDequeue(out var k, out double dk))
            {
                if (dk > dist[k] + 1e-9 || dk >= best) continue; var (i, j, h) = k; var at = (i * Pi, j * Pi);
                bool bz = Math.Abs(b.x - i * Pi) < 1, bx = Math.Abs(b.z - j * Pi) < 1;   /* b on this crossing's street along z, or along x */
                if (bz || bx) { int bd = bz ? (b.z > j * Pi ? 2 : 3) : (b.x > i * Pi ? 0 : 1); if ((bd ^ 1) != h && Open(at, b)) { double t = dk + Math.Abs(b.x - i * Pi) + Math.Abs(b.z - j * Pi); if (t < best) { best = t; end = k; } } }
                for (int d = 0; d < 4; d++)
                {
                    if ((d ^ 1) == h) continue; var (ox, oz) = dirs[d]; long ni = i + ox, nj = j + oz; if (ni < lo || ni > hi || nj < lo2 || nj > hi2) continue; var nk = (ni, nj, d);
                    if (!Open(at, (ni * Pi, nj * Pi))) continue; double nd = dk + Pi; if (nd < dist.GetValueOrDefault(nk, 1e18)) { dist[nk] = nd; from[nk] = k; q.Enqueue(nk, nd); }
                }
            }
            var r = new List<(double x, double z)>(); if (end is not { } e) { r.Add(b); return r; }
            for (var k = e; ; k = from[k]) { r.Insert(0, (k.Item1 * Pi, k.Item2 * Pi)); if (!from.ContainsKey(k)) break; }
            r.Add(b); return r;
        }
        /// <summary>Drives a list of points on a city's plane in turn.</summary>
        IEnumerable<bool> Along(City c, List<(double x, double z)> pts, string what, Action<bool> done)
        {
            var k = V!.Def; double turn = Math.Max(7, 2 * k.HalfBase / Math.Tan(0.55 / (1 + 3.5 / 6)));   /* where it starts round a corner, as tight as it turns at a crawl */
            for (int i = 0; i < pts.Count; i++)
            {
                var (x, z) = pts[i]; bool ok = false; double near = 7;
                if (i > 0 && i < pts.Count - 1) { var (ax, az) = pts[i - 1]; var (bx, bz) = pts[i + 1]; double u = Math.Atan2(x - ax, z - az), w = Math.Atan2(bx - x, bz - z), dd = Math.Abs(Math.IEEERemainder(w - u, Math.Tau)); if (dd > 0.6) near = turn; }
                foreach (var y in Drive(() => WorldAt(OnPlane(c, x, z)), i == pts.Count - 1 ? 2.5 : near, $"{what} ({i + 1} of {pts.Count})", r => ok = r, null, false)) yield return y; if (!ok) { done(false); yield break; }
            }
            done(true);
        }
        /// <summary>City work, for a ship that can come down to a city's port: bulk freight by hauler, freight by rover, parcels by bike or rover; the vehicle out of the hold, through the streets to the door, and back into the hold.</summary>
        IEnumerable<bool> Town()
        {
            string port = Here; var site = W.Site(port)!; if (W.Sys.CityOf(port) is not { } city) yield break; var st = St(port); _groundNext = W.Now + 3 * 3600; const double Pi = StarSystem.CityPitch;
            string? kind = new[] { "hauler", "rover", "bike" }.FirstOrDefault(k => S.Cargo.GetValueOrDefault(k) > 0);
            if (kind == null && !NoBuy)
            {
                string? want = st.Board.Any(c => c.Kind == "freight" && c.Qty > 2) && P.Credits > Items.Get("hauler").Price + 20000 ? "hauler" : P.Credits > Items.Get("bike").Price + 8000 ? "bike" : null;
                if (want != null && st.Stock.GetValueOrDefault(want) >= 1 && Room(want) >= 1) { long c0 = P.Credits; foreach (var x in Say(new CTrade("buy", want, 1, true))) yield return x; if (S.Cargo.GetValueOrDefault(want) > 0) { kind = want; Log($"bought a {want} at {port} for {c0 - P.Credits}"); } }
            }
            if (kind == null || P.Jobs.Count >= 5) yield break;
            bool Fits(Contract c) => c.Kind != "freight" || S.HoldMax - S.CargoBulk() >= Items.Get("crate").Bulk * c.Qty - 1e-6;
            var job = (kind switch { "hauler" => st.Board.Where(c => c.Kind == "freight" && c.Qty > 2).Concat(st.Board.Where(c => c.Kind == "freight")), "rover" => st.Board.Where(c => c.Kind == "freight" && c.Qty <= 2).Concat(st.Board.Where(c => c.Kind is "courier" or "pickup")), _ => st.Board.Where(c => c.Kind is "courier" or "pickup") }).FirstOrDefault(c => Fits(c) && W.Door(c) != null);
            if (job == null) { Log($"no city work for a {kind} at {port}: {string.Join(", ", st.Board.Select(c => c.Kind + (c.Kind == "freight" ? " " + c.Qty : "")))}"); yield break; }
            int crates0 = S.Cargo.GetValueOrDefault("crate"); foreach (var x in Say(new CTrade("accept", job.Id))) yield return x; if (!P.Jobs.Contains(job)) { Bad($"could not take {job.Title} | {Said()}"); yield break; }
            if (job.Kind == "freight" && S.Cargo.GetValueOrDefault("crate") != crates0 + job.Qty) Bad($"took {job.Title} but {S.Cargo.GetValueOrDefault("crate") - crates0} crates came aboard");
            var (_, dx, dz) = W.Door(job)!.Value; Log($"{job.Kind} by {kind}: {job.Title}"); foreach (var x in Stock()) yield return x; foreach (var x in Suit()) yield return x; long cr0 = P.Credits;   /* paid as it pulls up, if the door is near enough the road */
            // the vehicle out of the hold
            foreach (var x in InHold()) yield return x; var had = W.Rovers.Select(v => v.Id).ToHashSet(); foreach (var x in Say(new CItem("take", kind))) yield return x;
            var nv = W.Rovers.FirstOrDefault(v => !had.Contains(v.Id) && v.Owner == _id); if (nv == null) { Failed++; Bad($"the {kind} would not come out of the hold at {port}: {Said()}"); foreach (var x in Sit()) yield return x; foreach (var x in Say(new CTrade("quit", job.Id))) yield return x; yield break; }
            _vid = nv.Id; var home = MarkAt(nv.Frame == port ? site.Ground : nv.Frame, nv.Frame == port ? Into(site.Ground, WorldOf(port, nv.Pos)) : nv.Pos); bool bay = nv.Frame == port, ok = true; Log($"the {kind} is out {(bay ? "on the bay floor" : "outside the gate")}");
            if (job.Kind == "freight")
            {   // the crates onto it: the lift, or by hand from the hold
                if (VehicleDef.Of(kind).Lift) { foreach (var x in Beside(SideOff(V!, -1, 0.5), SideLook(V!, 0.5))) yield return x; foreach (var x in Press(new() { Alt = true })) yield return x; }
                else for (int n = 0; n < job.Qty; n++) { foreach (var x in InHold()) yield return x; foreach (var x in Say(new CItem("take", "crate"))) yield return x; if (P.Load is not { Big: "crate" }) break; foreach (var x in Beside(new(V!.Def.Body.Max.X + 1.3, 0, 1.2), new(0, 0.9, 1.2))) yield return x; foreach (var x in Press(new() { Use = true })) yield return x; }
                if (V!.Tray.Count(d => d.Big == "crate") != job.Qty) { ok = false; Failed++; Bad($"{job.Qty} crates to load, {V!.Tray.Count} on the {kind}, {S.Cargo.GetValueOrDefault("crate")} left in the hold, {(P.Load != null ? "one in hand" : "none in hand")} | {Said()}"); }
            }
            if (ok) foreach (var x in GetIn(r => ok = r)) yield return x;
            var bayDef = bay ? W.DefOf(site).Berths[S.Bay] : null; var lawn = new List<(double, double)>();
            if (ok && bay) foreach (var l in new[] { new D3(-12.5, 0, 5.95), new D3(-40, 0, 5.95) }) { lawn.Add(PlaneAt(city, WorldOf(port, bayDef!.Place(l)))); }
            if (ok && bay) foreach (var x in Along(city, lawn, $"{port}: out of the bay", r => ok = r)) yield return x;
            // out of the port's grounds onto the street round them, along the streets, and up to the kerb by the door
            var (gx0, gx1, gz0, gz1) = city.Grounds; var at = PlaneAt(city, W.RoverPose(V!).pos); var exits = new (double x, double z)[] { (-Pi, at.z), (Pi, at.z), (at.x, Line(gz0)), (at.x, Line(gz1)) };
            bool ns = Math.Abs(dx - Line(dx)) < Math.Abs(dz - Line(dz)); var street = ns ? (Line(dx), dz) : (dx, Line(dz)); double lw = Terrain.LineW((long)Math.Round((ns ? dx : dz) / Pi)) / 2 - Math.Max(VehicleDef.Of(kind).Body.Max.X, VehicleDef.Of(kind).HalfTrack) - 0.8; var kerb = ns ? (Line(dx) + Math.Sign(dx - Line(dx)) * lw, dz) : (dx, Line(dz) + Math.Sign(dz - Line(dz)) * lw);   /* on the road by the kerb: in a sealed city the pavement is under glass */
            var exit = exits.MinBy(e => Math.Abs(e.x - at.x) + Math.Abs(e.z - at.z));   /* the nearest edge of the lawns: the port's buildings stand in the middle */ var way = new List<(double x, double z)> { exit }; way.AddRange(Streets(city, exit, street));
            var prev = way.Count > 1 ? way[^2] : at; double sg = Math.Sign(ns ? street.Item2 - prev.z : street.Item1 - prev.x); if (sg == 0) sg = 1;   /* the last leg runs along the door's street: drawn in to the kerb lane on it, not turned across it */
            double lead = Math.Min(25, Math.Max(0, Math.Abs(ns ? dz - prev.z : dx - prev.x) - 8)); way[^1] = ns ? (kerb.Item1, dz - sg * lead) : (dx - sg * lead, kerb.Item2); way.Add(kerb);
            Log($"from {at.x:0},{at.z:0} out by {exit.x:0},{exit.z:0} to the door at {dx:0},{dz:0} ({way.Count} legs)");
            if (ok) foreach (var x in Along(city, way, $"{port} to {city.Address(dx, dz)}", r => ok = r)) yield return x;
            int pay = job.Pay; foreach (var x in Wait(2.5)) yield return x;
            string df = city.Frame(dx, dz); var dl = Into(df, WorldAt(OnPlane(city, dx + (ns ? Math.Sign(Line(dx) - dx) : 0), dz + (ns ? 0 : Math.Sign(Line(dz) - dz))))) + D3.Up * 0.1;   /* a step out from the door */
            if (ok) foreach (var x in GetOut(r => ok = r)) yield return x;
            if (ok && job.Kind != "freight") { Walk(df, dl); foreach (var x in Wait(1.6)) yield return x; }   /* the parcel to the door, on foot */
            if (ok && job.Kind == "freight")
            {   // each crate off the bed into the arms, and carried to the door
                for (int n = 0; ok && n < job.Qty && P.Jobs.Contains(job); n++)
                {
                    foreach (var sd in new[] { -1.0, 1.0 }) { if (P.Load != null) break; foreach (var x in Beside(new(sd * (V!.Def.Body.Max.X + 1.3), 0, 1.2), new(0, Math.Min(1.4, V!.Def.TrayFloor + 0.3), 1.2))) yield return x; foreach (var x in Press(new() { Alt = true })) yield return x; }   /* from the road side if the kerb side is under glass */
                    if (P.Load is not { Big: "crate" }) { Bad($"crate {n + 1} of {job.Qty} would not come off the {kind}: look {W.Look(P)?.Key} '{W.Look(P)?.Alt}', {V!.Tray.Count} on it | {Said()}"); ok = false; break; }
                    int got = job.Got; Walk(df, dl); foreach (var x in Wait(1.6)) yield return x; if (P.Load != null || job.Got != got + 1 && P.Jobs.Contains(job)) { Bad($"crate {n + 1} of {job.Qty} not signed for at {city.Address(dx, dz)}: got {job.Got}, in hand {P.Load?.Big}"); ok = false; }
                }
            }
            bool paid = !P.Jobs.Contains(job) && job.Kind != "pickup" || job.Kind == "pickup" && job.Got == 1; if (ok && !paid) Bad($"{job.Kind} not done at {city.Address(dx, dz)}: frame {P.Frame}, {(W.Towards(P, job) ?? "?")} off | {Said()}");
            if (paid && job.Kind != "pickup") { GroundJobs++; GroundEarned += pay; if (P.Credits - cr0 != pay) Bad($"{job.Kind} paid {P.Credits - cr0}, not {pay}"); }
            // back the way it came, and into the hold
            if (P.Rides == "" && V != null) foreach (var x in GetIn(r => { })) yield return x;
            bool back = P.Rides == _vid && V != null; var ret = new List<(double x, double z)>(); ret.AddRange(Streets(city, street, exit, (int)sg));   /* on out to the next crossing, rather than turned round in the street */ if (bay) { lawn.Reverse(); ret.AddRange(lawn); }
            if (back) foreach (var x in Along(city, ret, $"{city.Address(dx, dz)} back to {port}", r => back = r)) yield return x;
            if (back) foreach (var x in Drive(() => WorldAt(home), 3, $"{port}: to where the {kind} came out", r => back = r, () => V is { } hv && Gap(S, W.RoverPose(hv).pos) < World.RoverLoad - 2 && !bay, false)) yield return x;
            if (P.Rides != "") foreach (var x in GetOut(r => { })) yield return x;
            if (V != null) { foreach (var x in Beside(SideOff(V!, -1), SideLook(V!))) yield return x; foreach (var x in Press(new() { Alt = true })) yield return x; }
            if (V != null || S.Cargo.GetValueOrDefault(kind) < 1) { Failed++; Bad($"the {kind} did not go back into the hold at {port}{(back ? "" : " (it never got back)")}: look {W.Look(P)?.Key} '{W.Look(P)?.Alt}' | {Said()}"); }
            foreach (var x in Sit()) yield return x;
            if (job.Kind == "pickup" && P.Jobs.Contains(job)) { foreach (var x in Say(new CTrade("deliver", job.Id))) yield return x; if (!P.Jobs.Contains(job)) { GroundJobs++; GroundEarned += pay; } else if (job.Got == 1) Bad($"pickup not paid at the desk: {Said(1)}"); }
            if (P.Jobs.Contains(job)) foreach (var x in Say(new CTrade("quit", job.Id))) yield return x;
            if (S.Cargo.GetValueOrDefault("crate") > 0 && !P.Jobs.Any(c => c.Kind == "freight")) Log($"{S.Cargo["crate"]} crates left in the hold");
            _vid = "";
        }
    }
}

static class ShipX { public static bool Docked(this Ship s) => s.Dock == DockState.Docked; }
