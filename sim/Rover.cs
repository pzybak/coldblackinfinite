namespace ColdBlack.Sim;

/// <summary>A small open ground vehicle: four wheels, two seats side by side (the driver's on the left), a battery. It rides in a ship's hold as cargo; taken out of the hold of a landed ship it is set down on the ground beside her, and driven back beside her it is loaded again.
/// Parked, it stands still in a ground frame. Driven, its driver's own position is its position, so the driver's side predicts it like any other movement of theirs.</summary>
public partial class Rover
{
    public string Id = "", Owner = "", OwnerName = "", Frame = "", Rider = ""; /// <summary>"rover" or "bike" (<see cref="VehicleDef"/>).</summary>
    public string Kind = "rover"; [System.Text.Json.Serialization.JsonIgnore] public VehicleDef Def => VehicleDef.Of(Kind);
    /// <summary>Who sits in the seat beside the driver's, if anyone.</summary>
    public string Passenger = ""; /// <summary>Where its wheels meet the ground, in its frame, and how it stands.</summary>
    public D3 Pos; public Quat Rot = Quat.Identity; /// <summary>Charge left, %.</summary>
    public double Battery = 100;
    /// <summary>What is strapped down on the cargo tray over the back wheels: things too big for a pack, each where it rests in the rover's axes (Pos), front first.</summary>
    public List<Drop> Tray = new();
}

public partial class World
{
    // ---- tuning
    /// <summary>The grip of the tyres (times the weight). The rest of how each kind drives is in <see cref="VehicleDef"/>.</summary>
    public const double RoverGrip = 0.9;
    /// <summary>The hardest a vehicle can turn at speed however light it is, m/s²: its cleated tyres dig into loose ground. On grip alone a rover on a small moon needed a circle 200 m across at full speed.</summary>
    public const double RoverCorner = 8;
    /// <summary>What a turn as hard as the tyres hold takes off the speed, m/s², over what the motors give: on full lock it slows until it comes round. Only above <see cref="RoverBrisk"/>, m/s: below that it needs its run for the next rise (a bike was left in a crater without it).</summary>
    public const double RoverScrub = 5, RoverBrisk = 9;
    /// <summary>How fast (m/s) a vehicle climbs ground steeper than its <see cref="VehicleDef"/> Slope: only at a crawl, and no steeper than its tyres hold (<see cref="RoverGrip"/>, 42°).</summary>
    public const double Crawl = 1.2;
    /// <summary>The rover's driver's eye over its middle at the ground, in its axes.</summary>
    public static D3 RoverEye => VehicleDef.Rover.Eye;
    /// <summary>From the driver's place to the passenger's, in the rover's axes: a passenger's own position is the rover's moved by this, so their eye is as a driver's would be there.</summary>
    public static D3 SeatGap => VehicleDef.Rover.Gap;
    /// <summary>How near (m) a rover must stand to a ship's outline to be loaded into her hold.</summary>
    public const double RoverLoad = 9;
    /// <summary>Minutes a parked rover takes to charge from empty on a lead from a landed ship of its owner's beside it.</summary>
    public const double RoverCharge = 30;
    /// <summary>The cargo tray: how long it is along the rover, m, where it starts and its floor (art/rover.py). Things go on it one behind the other.</summary>
    public const double TrayLength = 0.9, TrayFront = 0.72, TrayFloor = 0.7;   /* the rover's: each kind's are in VehicleDef */
    /// <summary>Whether something this big goes on the rover's tray beside what is there.</summary>
    public static bool TrayFits(Rover v, Drop d) => v.Def.Tray && v.Tray.Sum(x => SizeOf(x.Big).Z) + SizeOf(d.Big).Z <= v.Def.TrayLength + 0.02;

    public List<Rover> Rovers = new(); int _nextRover = 1;
    public Rover? RoverOf(Player p) => p.Rides == "" ? null : Rovers.FirstOrDefault(v => v.Id == p.Rides);
    Rover? RoverKey(string key) => Rovers.FirstOrDefault(v => "rover" + v.Id == key);
    /// <summary>Where a rover is and how it stands, in the world: its driver's place while it is driven.</summary>
    public (D3 pos, Quat rot) RoverPose(Rover v) { string f = v.Frame; D3 at = v.Pos; Quat r = v.Rot; if (v.Rider != "" && Who(v.Rider) is { Frame.Length: > 0 } d && d.Rides == v.Id) { f = d.Frame; at = d.Pos; r = d.Rot; } var (fp, _, fr, _) = FramePose(f); return (fp + fr * at, (fr * r).Norm()); }
    /// <summary>What a parked vehicle takes up for people walking round it: boxes in its frame's axes, each round a slice of its body no longer than it is wide, so a long one standing askew is not one big square.</summary>
    bool _aiming;
    static IEnumerable<Box> RoverBoxes(Rover v)
    {
        var bx = v.Def.Body; double len = bx.Max.Z - bx.Min.Z, wide = bx.Max.X - bx.Min.X; int n = Math.Max(1, (int)Math.Ceiling(len / wide));
        for (int k = 0; k < n; k++)
        {
            double z0 = bx.Min.Z + 0.05 + (len - 0.1) * k / n, z1 = bx.Min.Z + 0.05 + (len - 0.1) * (k + 1) / n; var lo = new D3(1e9, 1e9, 1e9); var hi = -lo;
            foreach (var x in new[] { bx.Min.X + 0.05, bx.Max.X - 0.05 }) foreach (var z in new[] { z0, z1 }) foreach (var y in new[] { 0.3, bx.Max.Y - 0.2 }) { var c = v.Pos + v.Rot * new D3(x, y, z); lo = new(Math.Min(lo.X, c.X), Math.Min(lo.Y, c.Y), Math.Min(lo.Z, c.Z)); hi = new(Math.Max(hi.X, c.X), Math.Max(hi.Y, c.Y), Math.Max(hi.Z, c.Z)); }
            yield return Box.Of(lo.X, hi.X, lo.Y, hi.Y, lo.Z, hi.Z);
        }
    }
    /// <summary>How far along a ray (in somebody's frame) it meets a rover, or infinity.</summary>
    double RoverRay(string frame, D3 o, D3 d, Rover v)
    {
        var (fp, _, fr, _) = FramePose(frame); var (vp, vr) = RoverPose(v); var inv = vr.Inv(); var lo = inv * (fp + fr * o - vp); var ld = inv * (fr * d); if (lo.Length > 8) return double.PositiveInfinity; return v.Def.Body.Ray(lo, ld);
    }

    /// <summary>One step of driving: the motors, the brakes and the steering, as much as the tyres can hold on this world's weight; then the wheels follow the ground, or the rover flies off a crest and comes down again.</summary>
    void Drive(Player p, MoveInput i, double dt)
    {
        if (RoverOf(p) is not { } v) { if (!Mirror) GetOff(p, true); return; }
        if (v.Rider != p.Id) { p.Look = Math.Clamp(p.Look + i.LookX, -2.6, 2.6); p.Pitch = Math.Clamp(p.Pitch + i.LookY, -1.3, 1.2); if (v.Passenger == p.Id) Ride(p, v); else if (!Mirror) GetOff(p, true); return; }
        p.Look = Math.Clamp(p.Look + i.LookX, -2.6, 2.6); p.Pitch = Math.Clamp(p.Pitch + i.LookY, -1.3, 1.2); p.Walking = false; p.Up = D3.Up; p.Crouched = false;
        int gb = GroundBody(p.Frame); double g = gb >= 0 ? GroundG(gb) : 9.81, grip = RoverGrip * g; var k = v.Def;
        var f = (p.Rot * D3.Forward).With(1, 0); f = f.Length < 1e-3 ? D3.Forward : f.Norm(); var right = f.Cross(D3.Up); double sp = p.Vel.Dot(f), side = p.Vel.Dot(right), vy = p.Vel.Y; bool down = p.Grounded > 0;
        double th = v.Battery > 0 ? Math.Clamp(-i.Z, -1, 1) : 0, steer = Math.Clamp(-i.X, -1, 1); var rot0 = p.Rot;
        if (down)
        {
            double a; if (i.Jump) a = -Math.Sign(sp) * Math.Min(grip, k.Brake);
            else if (th != 0 && (Math.Sign(th) == Math.Sign(sp) || Math.Abs(sp) < 0.3)) a = th * Math.Min(grip, k.Push) * (sp > k.Top || sp < -k.Back ? 0 : 1);
            else a = th * Math.Min(grip, k.Brake);   // against the way it is going: the brakes
            if (Math.Abs(sp) > (sp > 0 ? k.Top : k.Back) + 0.5) a -= Math.Sign(sp) * Math.Min(grip, k.Brake);   /* the motors hold it to its top speed down a hill */
            double slope = (p.Rot * D3.Forward).Y; bool go = th != 0 && !i.Jump; a -= g * slope; if (!go) a -= Math.Sign(sp) * 0.15; double was = sp; sp += a * dt;
            if (Math.Abs(g * slope) < grip && (was != 0 && (!go || Math.Sign(th) != Math.Sign(was)) && Math.Sign(sp) != Math.Sign(was) || was == 0 && !go)) sp = 0;   /* brakes and rolling bring it to a stop and hold it there, unless the slope is too steep for the tyres */
            if (slope * Math.Sign(sp) > DMath.Sin(k.Slope * Math.PI / 180) && Math.Abs(sp) > Crawl) sp -= Math.Sign(sp) * Math.Min(Math.Abs(sp) - Crawl, k.Brake * dt);   /* climbing steeper than it climbs at speed: down to its lowest gear, at a crawl, as far as the tyres hold. A dip it rolled or jumped into it can always climb out of */
            double yaw = sp * DMath.Tan(steer * 0.55 / (1 + Math.Abs(sp) / 6)) / (k.FourSteer ? k.HalfBase : 2 * k.HalfBase), corner = Math.Max(grip, RoverCorner); if (Math.Abs(sp * yaw) > corner) { yaw = Math.Sign(yaw) * corner / Math.Max(0.1, Math.Abs(sp)); if (Math.Abs(sp) > RoverBrisk) sp -= Math.Sign(sp) * RoverScrub * dt; }   /* round a bend only as fast as the tyres hold */
            side -= Math.Sign(side) * Math.Min(Math.Abs(side), grip * dt); rot0 = p.Rot; p.Rot = (Quat.Axis(D3.Up, yaw * dt) * p.Rot).Norm(); f = (p.Rot * D3.Forward).With(1, 0).Norm(); right = f.Cross(D3.Up);
            if (yaw != 0 && TurnTraps(p, k, rot0, f, right)) { p.Rot = rot0; f = (p.Rot * D3.Forward).With(1, 0).Norm(); right = f.Cross(D3.Up); }   /* not round to face up or down a slope steeper than the tyres hold: there it could neither climb nor, past the brink, go down (day 1.10 of a career on seed 7) */
        }
        var mv = (f * sp + right * side) * dt; var to = p.Pos + new D3(mv.X, 0, mv.Z);
        if (mv.LengthSq > 1e-12 && RoverBlocked(p, v, to, f, right, down, true) is { } why)
        {   // into something: it stops dead, and does not leap up off the ground at the speed it was climbing. A bank too steep to climb stops it without a crash
            if (Math.Abs(sp) > 2) { Event("rover_bump", p.Id, Math.Min(1, Math.Abs(sp) / (why == "slope" ? 20 : 10))); if (Math.Abs(sp) > 9 && why != "slope") Hurt(p, "torso", (Math.Abs(sp) - 9) * 6, "a rover crash"); } sp = side = 0; to = p.Pos; if (down) vy = 0; p.Rot = rot0; f = (p.Rot * D3.Forward).With(1, 0).Norm(); right = f.Cross(D3.Up);   /* nor does it turn into what stopped it */
        }
        var (hfl, hfr, hrl, hrr) = Wheels(p.Frame, to, f, right, k); double ground = (hfl + hfr + hrl + hrr) / 4, y = p.Pos.Y;
        if (down && ground < y + vy * dt - g * dt * dt / 2 - 0.03 && vy >= -0.5) { vy -= g * dt; y += vy * dt; p.Grounded = 0; }   /* the ground falls away faster than it falls: off a crest */
        else if (down) { double lim = Math.Abs(sp) * 0.8 + 0.5; vy = Math.Clamp((ground - y) / dt, -lim, lim); y = ground; p.Grounded = 3; }
        else { vy -= g * dt; y += vy * dt; if (y <= ground) { var (o1, o2, o3, o4) = Wheels(p.Frame, p.Pos, f, right, k); double hit = (ground - (o1 + o2 + o3 + o4) / 4) / dt - vy;   /* how fast it comes down onto the ground, not how fast it falls: onto a slope falling away as fast is no landing at all */
            if (hit > 7) Hurt(p, "torso", (hit - 7) * 5, "a rover landing"); if (hit > 2) Event("rover_bump", p.Id, Math.Min(1, hit / 8)); y = ground; vy = 0; p.Grounded = 3; } }
        p.Pos = new(to.X, y, to.Z); p.Vel = f * sp + right * side + D3.Up * vy;
        if (p.Grounded > 0)
        {   // sit on the four wheels
            var fw = (f * (2 * k.HalfBase) + D3.Up * ((hfl + hfr - hrl - hrr) / 2)).Norm(); var sw = k.Seats == 1 ? right : (right * (2 * k.HalfTrack) + D3.Up * ((hfr + hrr - hfl - hrl) / 2)).Norm();   /* a bike's gyro keeps it upright across a slope */ var up = sw.Cross(fw).Norm();
            p.Rot = Quat.Slerp(p.Rot, Quat.Look(fw, up), Math.Min(1, 14 * dt));
        }
        if (!Mirror) v.Battery = Math.Max(0, v.Battery - Math.Abs(sp) * dt * 100 / k.Range); RiderFrames(p); v.Frame = p.Frame; v.Pos = p.Pos; v.Rot = p.Rot;
    }
    /// <summary>How steep the ground under the wheels is nose to tail, as a gradient: the wheels' heights in the order <see cref="Wheels"/> gives them.</summary>
    static double Pitch(VehicleDef k, double fl, double fr, double rl, double rr) => Math.Abs(((fl + fr) - (rl + rr)) / 2 / (2 * k.HalfBase));
    /// <summary>How far a boulder between the wheels stands up into the vehicle, m, over the ground its wheels are on (or the bare ground, if higher): more than its belly's height off the ground and it would be sitting on the rock.</summary>
    double Belly(string frame, D3 c, D3 f, D3 right, VehicleDef k) { var (a, b, e, d) = Wheels(frame, c, f, right, k); return Floor(frame, c) - Math.Max(Floor(frame, c, false), (a + b + e + d) / 4); }
    /// <summary>The ground under each wheel (frame Y): front left, front right, rear left, rear right.</summary>
    (double, double, double, double) Wheels(string frame, D3 c, D3 f, D3 right, VehicleDef k, bool rocks = true)
    {
        double H(double x, double z) { var q = c + f * z + right * x; var h = Floor(frame, q, rocks); return double.IsFinite(h) ? h : c.Y; }
        return (H(-k.HalfTrack, k.HalfBase), H(k.HalfTrack, k.HalfBase), H(-k.HalfTrack, -k.HalfBase), H(k.HalfTrack, -k.HalfBase));
    }
    /// <summary>Whether a turn would leave a vehicle facing up or down a slope steeper than its tyres hold, and steeper than it faced before, or sat deeper on a boulder than its belly clears.</summary>
    bool TurnTraps(Player p, VehicleDef k, Quat was, D3 f, D3 right)
    {
        double lim = Math.Max(DMath.Tan(k.Slope * Math.PI / 180), RoverGrip), belly = k.Body.Min.Y + 0.1; var f0 = (was * D3.Forward).With(1, 0).Norm(); var r0 = f0.Cross(D3.Up);
        double in1 = Belly(p.Frame, p.Pos, f, right, k); if (in1 > belly && in1 > Belly(p.Frame, p.Pos, f0, r0, k) + 1e-9) return true;   /* nor round so its wheels come off a boulder under it and its belly down onto it: the driving's rock rule, for a turn */
        var (a1, b1, c1, d1) = Wheels(p.Frame, p.Pos, f, right, k, false); double t1 = Pitch(k, a1, b1, c1, d1); if (t1 <= lim) return false;
        var (a0, b0, c0, d0) = Wheels(p.Frame, p.Pos, f0, r0, k, false); return t1 > Pitch(k, a0, b0, c0, d0) + 1e-5;
    }
    /// <summary>What stops the vehicle somebody drives from going on half a metre the way it faces, or null: for the career bot's reports.</summary>
    public string? RoverAhead(Player p, double ahead = 0.5) { if (RoverOf(p) is not { } v) return null; var f = (p.Rot * D3.Forward).With(1, 0); if (f.Length < 1e-3) return null; f = f.Norm(); return RoverBlocked(p, v, p.Pos + f * ahead, f, f.Cross(D3.Up), p.Grounded > 0, true); }
    /// <summary>Whether a building stands within so many metres of a point of a frame (a camp's hangar, hab and banked regolith, a city's walls), as a map shows them: for a driver planning a way across the ground.</summary>
    public bool Walled(string frame, D3 at, double r) { GatherAt(frame, at, r + 1); foreach (var b in _near) if ((b.Max.Y > at.Y + 0.5 || b.Max.Y > at.Y - 0.5 && b.Max.Y - b.Min.Y > 2.5) && b.Min.Y < at.Y + 2.2 && b.Grow(r).Has(new D3(at.X, Math.Clamp(at.Y + 0.75, b.Min.Y, b.Max.Y), at.Z))) return true; return false; }   /* the floor there may be its roof */
    /// <summary>Why a rover cannot go to a point of its frame: a wall, a ship, another rover, a step or a slope too steep, water. Null if it can.</summary>
    /// <param name="away">Driving: a wall, a ship or another vehicle it is already too near stops it only going nearer, so it can always back off.</param>
    string? RoverBlocked(Player p, Rover v, D3 to, D3 f, D3 right, bool down = true, bool away = false)
    {
        var k = v.Def; var (a0, b0, c0, d0) = Wheels(p.Frame, p.Pos, f, right, k); var (a1, b1, c1, d1) = Wheels(p.Frame, to, f, right, k); double run = new D3(to.X - p.Pos.X, 0, to.Z - p.Pos.Z).Length;
        double over = down ? 0 : Math.Max(0, p.Pos.Y - (a0 + b0 + c0 + d0) / 4);   /* in the air off a crest: only ground rising past its wheels stops it, not the slope under them */
        if (Math.Max(Math.Max(a1 - a0, b1 - b0), Math.Max(c1 - c0, d1 - d0)) > over + k.Step * Math.Max(1, run * 4)) return "step";
        if (down && run > 1e-9)
        {   // the slope it stands on, nose to tail the way it goes, after the move against before: it may not climb onto one steeper than the tyres hold, nor go over the brink of one, such as a small young crater's wall, that it could not climb back up.
            // Getting less steep is always allowed, so a vehicle set down or landed on a steep slope can still drive off it, and between the walls of a dip narrower than its wheels it can still go either way
            var (e0, f0, g0, h0) = Wheels(p.Frame, p.Pos, f, right, k, false); var (e1, f1, g1, h1) = Wheels(p.Frame, to, f, right, k, false);   /* the ground's own slope: a boulder it rolls over or off is a step, not a slope */
            double lim = Math.Max(DMath.Tan(k.Slope * Math.PI / 180), RoverGrip);
            double t0 = Pitch(k, e0, f0, g0, h0), t1 = Pitch(k, e1, f1, g1, h1); if (t1 > lim && t1 > t0 + 1e-5) return "slope";
        }
        { double mid = Floor(p.Frame, to), bare = Floor(p.Frame, to, false), here = Floor(p.Frame, p.Pos), lim = k.Body.Min.Y + 0.1, in1 = mid - Math.Max(bare, (a1 + b1 + c1 + d1) / 4), in0 = Belly(p.Frame, p.Pos, f, right, k);
          if (double.IsFinite(mid) && mid > bare + 0.05 && in1 > lim && in1 > in0 + 1e-9 && (mid > here + 1e-3 || in1 > lim + 0.15) && !(in0 > lim + 0.15 && run > 1e-9 && Belly(p.Frame, to + (to - p.Pos).With(1, 0) / run * k.HalfBase, f, right, k) < in0)) return "rock"; }   /* a boulder between the wheels higher than the belly, measured from the ground the wheels will be on, in the air too (it comes down onto them): onto a higher one it may not go, nor, going downhill with a boulder's top under it, sink much onto it (the ground itself it rides over). Further off one it may always go, and never deeper by a hair at a time: a slow crawl that let it sink a millimetre a tick left a bike perched on a boulder 0.7 m into its belly, unable to go either way (seed 7's bike trial). One already deeper on a boulder than driving would ever take it (left there by that creep in an older game) may drive off it any way the boulder is lower half a wheelbase on */
        int gb = GroundBody(p.Frame); var (fp, _, fr, _) = FramePose(p.Frame); var wp = fp + fr * to;
        if (gb >= 0 && Sys.Bodies[gb].Land is { HasSea: true } land && land.Height(BodyRot(gb, BodyAt).Inv() * (wp - BodyNow[gb]).Norm()) < land.Sea + 0.3) return "water";
        GatherAt(p.Frame, to, 4); double zl = k.Body.Max.Z - 0.2, wd = Math.Max(k.HalfTrack, k.Body.Max.X); foreach (var z in new[] { -zl, 0.0, zl }) { var c = to + f * z + D3.Up * 0.75; var cw = p.Pos + f * z + D3.Up * 0.75; foreach (var b in _near) if (b.Max.Y > to.Y + k.Step && b.Min.Y < to.Y + 2.2 && b.Grow(wd).Has(c) && !(away && (b.Closest(c) - c).Length > (b.Closest(cw) - cw).Length)) return "wall"; }   /* a floor under the wheels, or a ceiling over the driver, is no wall */
        foreach (var s in Ships) if ((s.Landed || s.Dock == DockState.Docked) && !s.Destroyed && (s.Pos - wp).LengthSq < 80 * 80) foreach (var z in new[] { -zl, 0.0, zl }) { double gap = EnvGap(s, fp + fr * (to + f * z + D3.Up * 0.75)); if (gap < wd && !(away && gap > EnvGap(s, fp + fr * (p.Pos + f * z + D3.Up * 0.75)))) return "ship"; }
        foreach (var o in Rovers) if (o != v && o.Rider == "" && RoverPose(o).pos is var op && (op - wp).Length < 3.2 && (op - wp).Dot(fr * f) > 0) return "rover";
        return null;
    }
    /// <summary>A passenger goes where the rover goes, in its driver's frame (or the one it is parked in), in the seat beside the driver's.</summary>
    void Ride(Player p, Rover v)
    {
        string f = v.Rider != "" && Who(v.Rider) is { Frame.Length: > 0 } d && d.Rides == v.Id ? d.Frame : v.Frame; if (p.Frame != f) Carry(p, f);
        var (wp, wr) = RoverPose(v); var (fp, _, fr, _) = FramePose(f); var inv = fr.Inv(); p.Rot = (inv * wr).Norm(); p.Pos = inv * (wp - fp) + p.Rot * v.Def.Gap; p.Vel = v.Rider != "" && Who(v.Rider) is { } dr ? dr.Vel : D3.Zero;
        p.Walking = false; p.Up = D3.Up; p.Crouched = false; p.Grounded = 3;
    }
    /// <summary>Keeps a driver in a frame whose numbers stay small, and in the frame of the ground an outpost stands on when near one (its walls are there) or of a place when at one (its rocks are there). Never into a ship's frame: a rover is not walked aboard.</summary>
    void RiderFrames(Player p)
    {
        var (fp, _, fr, _) = FramePose(p.Frame); var wp = fp + fr * p.Pos;
        foreach (var s in Sys.Sites)
        {
            if (s.Ground == "" || DefOf(s) is not { OutLock: >= 0 } d) continue; var (sp, _, sr, _) = FramePose(s.Id); if ((sr.Inv() * (wp - sp)).With(1, 0).Length > 300) continue;
            if (p.Frame == s.Id) { OutOfGate(p); return; }   /* in the port's own frame, in a bay: out onto the ground past its gate */
            if (p.Frame != s.Ground) Carry(p, s.Ground); else IntoGate(p, s, d); return;
        }
        if ((long)Math.Round(Now / Dt) % 30 == 13 && CityFrame(p.Frame, p.Pos) is { } cf) { if (cf != p.Frame) Carry(p, cf); return; }
        if ((long)Math.Round(Now / Dt) % 30 == 11 && Spot(p.Frame) is { } pg) { var n = BodyRot(pg.Body, BodyAt).Inv() * (wp - BodyNow[pg.Body]).Norm(); foreach (var pl in PlacesNear(pg.Body, n, 400)) { if ((pl.N - n).Length * Sys.Bodies[pg.Body].R > ReachOf(pl)) continue; if (pl.Id != p.Frame) Carry(p, pl.Id); return; } }
        if (new D3(p.Pos.X, 0, p.Pos.Z).Length > 1500 && Spot(p.Frame) is { } g && CityFrame(p.Frame, p.Pos) == null) { var inv = BodyRot(g.Body, BodyAt).Inv(); Carry(p, InSystem(GroundId(g.Body, inv * (wp - BodyNow[g.Body]), inv * (fr * D3.Forward)), Sys.Id)); }
    }

    /// <summary>Into the driver's seat of a parked rover of theirs, or else into the seat beside it, parked or driven at a walk.</summary>
    void GetOn(Player p, string key)
    {
        if (RoverKey(key) is not { } v || p.Load != null || p.Seated || v.Rider == p.Id || v.Passenger == p.Id) return;
        if (v.Rider == "" && May(p, v.Owner)) { Carry(p, v.Frame); p.Walking = false; p.Pos = v.Pos; p.Rot = v.Rot; p.Vel = D3.Zero; p.Up = D3.Up; p.Pitch = 0; p.Look = 0; p.Grounded = 3; p.Crouched = false; p.AtTerminal = false; p.Rides = v.Id; v.Rider = p.Id; Event("rover_on", p.Id, 1); return; }
        if (v.Passenger != "" || v.Def.Seats < 2) return; if (v.Rider != "" && Who(v.Rider) is { } d && d.Vel.With(1, 0).Length > 2.5) { Tell(p, "Too fast to climb in"); return; }   /* into the seat beside the driver's */
        p.Walking = false; p.Vel = D3.Zero; p.Up = D3.Up; p.Pitch = 0; p.Look = 0; p.Grounded = 3; p.Crouched = false; p.AtTerminal = false; p.Rides = v.Id; v.Passenger = p.Id; Ride(p, v); Event("rover_on", p.Id, 1);
    }
    /// <summary>Out of the seat, onto the ground beside it: the driver on the left if there is room there, else on the right, the passenger the other way about. Not while it is going faster than a walk, unless they are dead or it has gone.</summary>
    void GetOff(Player p, bool anyway = false)
    {
        var v = RoverOf(p); if (v == null) { p.Rides = ""; if (!p.Walking) { p.Walking = true; p.Up = D3.Up; p.Rot = Quat.Look((p.Rot * D3.Forward).With(1, 0) is var l && l.Length > 1e-3 ? l.Norm() : D3.Forward, D3.Up); } return; }
        if (!anyway && p.Vel.With(1, 0).Length > 2.5) { Tell(p, "Too fast to get out"); return; } bool pass = v.Passenger == p.Id;
        var f = (p.Rot * D3.Forward).With(1, 0); f = f.Length < 1e-3 ? D3.Forward : f.Norm(); var right = f.Cross(D3.Up); var look = p.View * D3.Forward; var bw = v.Def.Body.Max.X; double near = pass ? bw - v.Def.Gap.X + 1.0 : -(bw + 0.75), far = pass ? -(bw + v.Def.Gap.X + 0.75) : bw + 0.75; var at = p.Pos + right * near;   /* out of the driver's side, or the passenger's */
        foreach (var sd in new[] { near, far, near + Math.Sign(near) * 0.8, far + Math.Sign(far) * 0.8 }) { var q = p.Pos + right * sd; var h = Floor(p.Frame, q); if (!double.IsFinite(h)) continue; q = q.With(1, h); GatherAt(p.Frame, q, 3); if (!Blocked(Body(q, D3.Up, 1.75))) { at = q; break; } }
        if (pass) v.Passenger = ""; else { v.Frame = p.Frame; v.Pos = p.Pos; v.Rot = p.Rot; v.Rider = ""; } p.Rides = ""; p.Pos = at; p.Vel = D3.Zero; p.Up = D3.Up; p.Walking = true; p.Grounded = 6; p.Look = 0;
        var flat = look.With(1, 0); p.Rot = Quat.Look(flat.Length < 0.05 ? f : flat.Norm(), D3.Up); p.Pitch = DMath.Asin(Math.Clamp(look.Y, -0.99, 0.99)); Event("rover_off", p.Id, 1);
    }
    /// <summary>Out of the hold of a landed ship onto the ground beside her: by the airlock if there is room, else round her. True if it went.</summary>
    bool Deploy(Player p, Dictionary<string, int> from, string kind = "rover")
    {
        var s = RoomOf(p).ship; return s != null && ReferenceEquals(from, s.Cargo) && SetOut(p, s, kind);
    }
    /// <summary>A vehicle out of a ship's hold: beside her on the ground, down onto a gated bay's floor, or by the crane of a camp whose bays have no gate to where its outer door is. True if it went.</summary>
    bool SetOut(Player p, Ship s, string kind)
    {
        var from = s.Cargo; if (from.GetValueOrDefault(kind) < 1) return false; var K = VehicleDef.Of(kind); string nm = K.Noun(), Nm = K.Noun(true);
        if (s.Dock == DockState.Docked && Site(s.DockedAt) is { Ground.Length: > 0 } camp && DefOf(camp).Gates.Count == 0)
        {
            if (HireSpot(camp, K) is not var (cat, cface)) { Tell(p, $"No room outside {camp.Name} to set the {nm} down"); return false; }
            Rovers.Add(new Rover { Id = $"{K.IdTag}{_nextRover++}", Kind = kind, Owner = s.Owner, OwnerName = Who(s.Owner)?.Name ?? "", Frame = camp.Ground, Pos = cat, Rot = Quat.Look(cface, D3.Up) }); Add(from, kind, -1); Tell(p, $"{Nm} lifted out by the camp's crane. It stands outside the airlock"); Event("rover_out", p.Id, 1); return true;
        }
        if (s.Dock == DockState.Docked && K.Body.Max.Y > TallInBay && GateOut(s, K) is var (oat, oface))
        {   // too tall for the bay's fittings: her crane sets it down on the grounds outside the bay's gate
            var ov = new Rover { Id = $"{K.IdTag}{_nextRover++}", Kind = kind, Owner = s.Owner, OwnerName = Who(s.Owner)?.Name ?? "", Frame = Site(s.DockedAt)!.Ground, Pos = oat, Rot = Quat.Look(oface, D3.Up) };
            if (RoverBlocked(new Player { Frame = ov.Frame, Pos = oat }, ov, oat + oface * 0.01, oface, oface.Cross(D3.Up)) is { } why) { Tell(p, $"No room outside the gate to set the {nm} down ({why})"); return false; }
            Rovers.Add(ov); Add(from, kind, -1); Tell(p, $"{Nm} set down outside the gate of {BayOf(s).Name.ToLower()}"); Event("rover_out", p.Id, 1); return true;
        }
        if (s.Dock == DockState.Docked && GateDeploy(s) is var (gat, gface))
        {   // down her ramp onto the floor of the bay, facing its gate
            var gv = new Rover { Id = $"{K.IdTag}{_nextRover++}", Kind = kind, Owner = s.Owner, OwnerName = Who(s.Owner)?.Name ?? "", Frame = s.DockedAt, Pos = gat, Rot = Quat.Look(gface, D3.Up) };
            if (RoverBlocked(new Player { Frame = s.DockedAt, Pos = gat }, gv, gat + gface * 0.01, gface, gface.Cross(D3.Up)) is { } why) { Tell(p, $"No room on the bay floor to set the {nm} down ({why})"); return false; }
            Rovers.Add(gv); Add(from, kind, -1); Tell(p, $"{Nm} driven down onto the floor of {BayOf(s).Name.ToLower()}"); Event("rover_out", p.Id, 1); return true;
        }
        if (!s.Landed) { Tell(p, $"The {nm} goes out with the ship on the ground, or docked in a bay with a gate"); return false; }
        var e = s.Def.Envelope; var (_, outward) = LadderAt(s); var sides = new List<D3> { outward, -outward, new D3(0, 0, 1), new D3(0, 0, -1) }; var (gp, _, gr, _) = FramePose(s.LandedAt); var ginv = gr.Inv(); var fwd = (ginv * (s.Rot * D3.Forward)).With(1, 0).Norm();
        foreach (var n in sides) foreach (var along in new[] { 0.0, 3, -3 })
        {
            var tan = new D3(-n.Z, 0, n.X); var l = e.Center.With(1, e.Min.Y) + n * (Math.Abs(n.X) * e.Size.X / 2 + Math.Abs(n.Z) * e.Size.Z / 2 + 3.2) + tan * along; var at = ginv * (s.Pos + s.Rot * l - gp); var hd = Math.Abs(n.X) > 0.5 ? fwd : fwd.Cross(D3.Up);
            var h = Floor(s.LandedAt, at); if (!double.IsFinite(h)) continue; at = at.With(1, h); var right = hd.Cross(D3.Up); var (a, b, c, d) = Wheels(s.LandedAt, at, hd, right, K); if (Math.Max(Math.Max(a, b), Math.Max(c, d)) - Math.Min(Math.Min(a, b), Math.Min(c, d)) > 0.8 || Belly(s.LandedAt, at, hd, right, K) > K.Body.Min.Y + 0.1) continue;   /* nor sat on a boulder */
            var probe = new Player { Frame = s.LandedAt, Pos = at }; var v = new Rover { Id = $"{K.IdTag}{_nextRover++}", Kind = kind, Owner = s.Owner, OwnerName = Who(s.Owner)?.Name ?? "", Frame = s.LandedAt, Pos = at.With(1, (a + b + c + d) / 4), Rot = Quat.Look(hd, D3.Up) };
            if (RoverBlocked(probe, v, at + hd * 0.01, hd, right) is not null) continue; Rovers.Add(v); Add(from, kind, -1); Tell(p, $"{Nm} driven down onto the ground beside {s.Name}"); Event("rover_out", p.Id, 1); return true;
        }
        Tell(p, $"No level ground beside the ship to set the {nm} down on"); return false;
    }
    /// <summary>A parked rover driven up beside a landed ship goes into her hold, if there is room.</summary>
    void LoadRover(Player p, Rover v)
    {
        if (v.Rider != "" || !May(p, v.Owner)) return; if (v.Passenger != "") { Tell(p, "Somebody is sitting in it"); return; } if (v.HireFrom != "") { Tell(p, $"A hired rover stays on this world. Hand it in at the berth desk of {NameOf(v.HireFrom)} or any port or camp here"); return; } if (v.Tray.Count > 0) { Tell(p, "Take what is on the tray off first"); return; } var (vp, _) = RoverPose(v); var s = Ships.Where(x => (x.Landed || x.Dock == DockState.Docked) && !x.Destroyed && May(p, x.Owner) && Reaches(x, v)).MinBy(x => EnvGap(x, vp)); if (s == null) { Tell(p, "Drive it up beside a landed or docked ship of yours to load it"); return; }
        if (s.HoldMax - s.CargoBulk() < Items.Get(v.Kind).Bulk) { Tell(p, $"No room in the hold of {s.Name}"); return; } Rovers.Remove(v); AddCargo(s, v.Kind, 1); Tidy(); Tell(p, $"{v.Def.Noun(true)} loaded into the hold of {s.Name}"); Event("rover_out", p.Id, 0.8);
    }
    /// <summary>What a parked rover is near enough to charge from, by name: a landed ship of its owner's (or one they share with) within loading distance, or the charging posts of an outpost (within <see cref="RoverPost"/> of it). Null for nothing, or when it is full.</summary>
    public string? Charger(Rover v)
    {
        if (v.Rider != "" || v.Battery >= 100) return null; var (vp, _) = RoverPose(v); var o = Who(v.Owner);
        if (Ships.FirstOrDefault(x => (x.Landed || x.Dock == DockState.Docked) && !x.Destroyed && x.SysId == SysHere && (x.Owner == v.Owner || o != null && May(o, x.Owner)) && (x.Pos - vp).LengthSq < 80 * 80 && EnvGap(x, vp) < RoverLoad) is { } s) return s.Name;
        foreach (var st in Sys.Sites) { if (st.Type != "Outpost" || st.Ground != v.Frame) continue; var (sp, _, sr, _) = FramePose(st.Id); if ((sr.Inv() * (vp - sp)).With(1, 0).Length < RoverPost) return st.Name; }
        return null;
    }
    /// <summary>How near the middle of an outpost a parked rover charges from its posts, m.</summary>
    public const double RoverPost = 90;
    /// <summary>Parked rovers beside a landed ship of their owner's, or at an outpost, take charge, seconds at a time.</summary>
    void Charge(double dt) { foreach (var v in Rovers) if (!Stilled(v.Frame) && InSysOf(v.Frame, () => Charger(v)) != null) v.Battery = Math.Min(100, v.Battery + dt * 100 / (RoverCharge * 60)); }
    /// <summary>What is carried in both hands goes on the tray of a parked rover, behind what is there, if there is room.</summary>
    void OnTray(Player p, Rover v)
    {
        if (p.Load is not { } d || v.Rider != "" || !May(p, v.Owner)) return; if (!TrayFits(v, d)) { Tell(p, "No room on the tray"); return; }
        double z = v.Def.TrayFront + v.Tray.Sum(x => SizeOf(x.Big).Z) + SizeOf(d.Big).Z / 2; p.Load = null; d.Frame = ""; d.Pos = new(0, v.Def.TrayFloor, z); d.Turn = 0; v.Tray.Add(d); Event("clunk", p.Id, 0.6);
    }
    /// <summary>The last thing put on a parked rover's tray comes off into both hands.</summary>
    void OffTray(Player p, Rover v)
    {
        if (p.Load != null || p.Seated || v.Rider != "" || v.Tray.Count == 0 || !May(p, v.Owner)) return; var d = v.Tray[^1]; v.Tray.RemoveAt(v.Tray.Count - 1); p.Load = d; Event("pick", p.Id, 1);
    }
    /// <summary>What a rover offers to somebody looking at it.</summary>
    Aim RoverAim(Player p, string key)
    {
        if (RoverKey(key) is not { } v) return new(key, "", ""); var (vp, _) = RoverPose(v); bool near = Ships.Any(x => (x.Landed || x.Dock == DockState.Docked) && !x.Destroyed && May(p, x.Owner) && Reaches(x, v));
        string name = $"{(v.HireFrom != "" ? "Hired rover" : v.Def.Name)}  battery {v.Battery:0}%" + (Charger(v) is { } ch ? $", charging from {ch}" : "") + (v.Tray.Count > 0 ? $"  on the {(v.Def.Lift ? "bed" : "tray")}: " + (v.Tray.All(d => d.Big == "crate") && v.Tray.Count > 1 ? $"{v.Tray.Count} freight crates" : string.Join(", ", v.Tray.Select(d => NameOf(d).ToLower()))) : "");
        bool seat = v.Passenger == "" && v.Def.Seats > 1; if (v.Rider != "") return seat && p.Load == null ? new(key, name, $"ride with {Who(v.Rider)?.Name ?? "the driver"}") : new(key, name, "");
        if (p.Load == null && !May(p, v.Owner)) return seat ? new(key, name, "sit in it") : new(key, name, "");
        if (p.Load is { } l) return TrayFits(v, l) ? new(key, name, "put it on the tray") : new(key, name, "", 0, v.Def.Tray ? "no room on the tray" : "nowhere to put it");
        return new(key, name, v.Def.Seats == 1 ? "ride" : "drive", 0, LiftFrom(p, v) is { } ls ? $"{{key:alt}} load the crates from the hold of {ls.Name}" : v.Tray.Count > 0 ? $"{{key:alt}} take the {NameOf(v.Tray[^1]).ToLower()} off the tray" : near && v.HireFrom == "" ? "{key:alt} load into the hold" : "");
    }
}
