using System.Globalization;
namespace ColdBlack.Sim;

/// <summary>A place on a body's ground that landed ships and people on foot are measured from: its origin on the ground, Y straight up, -Z along a heading, all turning with the body. Origin and axes are in the body's own axes.</summary>
public sealed record GroundSpot(int Body, D3 Origin, Quat Rot);

/// <summary>Landing gear, ground frames, setting down, standing on the ground and taking off again.</summary>
public partial class World
{
    // ---- tuning: setting down. A touchdown on the feet slower than these, on ground flatter than LandSlope, with the ship level with the ground to within LandTilt, lands her; anything worse is a collision.
    /// <summary>Fastest sink rate (m/s) and slide across the ground (m/s) a touchdown can take.</summary>
    public const double LandSink = 2, LandSlide = 1;
    /// <summary>Steepest ground (degrees) the feet can stand on, and how far from level with it (degrees) the ship may come down.</summary>
    public const double LandSlope = 15, LandTilt = 12;
    /// <summary>Seconds the gear takes to come down or go up; the height over the ground (m) under which it comes down by itself when sinking.</summary>
    public const double GearTime = 3, GearAuto = 200;
    /// <summary>How far over the feet the belly is when the gear is down, m: ground higher than that between the legs touches the hull.</summary>
    public const double GearClear = 0.7;
    /// <summary>How far the springs in the legs give under her weight, m.</summary>
    public const double SagRest = 0.08;
    /// <summary>The set-down autopilot looks this far round (m) for the flattest ground, and comes down at this fraction of its height a second, never faster than SetDownFast and at SetDownSlow under 20 m.</summary>
    public const double SetDownLook = 300, SetDownRate = 0.05, SetDownFast = 500, SetDownSlow = 1.2;
    /// <summary>With a charted place as the target and this near (m), the set-down lands beside it, crossing at up to SetDownAcross (m/s).</summary>
    public const double SetDownTo = 40000, SetDownAcross = 160;

    // ------------------------------------------------------------------ ground frames
    readonly Dictionary<string, GroundSpot?> _spots = new();
    /// <summary>Whether a frame id names a place on a body's ground ("@body_latitude_longitude_heading": latitude and longitude in microradians, heading in milliradians, each with an offset so no number is negative, since ids elsewhere are split at '-' and '/'). The id is the whole of it: nothing about a ground frame is stored or sent.</summary>
    const long LatOff = 1600000, LonOff = 3200000, YawOff = 3200;
    /// <summary>A fifth number, if there is one, raises the origin off the ground: centimetres, offset like the others. A wreck lying on the ground has its own origin in its middle, so its frame stands that far up.</summary>
    const long HOff = 100000;
    public static string Raised(string id, double h) => FormattableString.Invariant($"{id}_{(long)Math.Round(h * 100) + HOff}");
    /// <summary>A ground id without its height.</summary>
    public static string Unraised(string id) { int k = 0; for (int i = 0; i < id.Length; i++) if (id[i] == '_' && ++k == 4) return id[..i]; return id; }
    public static bool IsGround(string id) => id.Length > 1 && id[0] == '@';
    /// <summary>The ground frame an id names, or null if it names none.</summary>
    public GroundSpot? Spot(string id)
    {
        if (!IsGround(id) || GroundSys(id) != Sys.Id) return null; /* another system's ground means nothing here */ if (_spots.TryGetValue(id, out var g)) return g; var f = id[1..].Split('_'); if (f[0].IndexOf(':') is >= 0 and var cc) f[0] = f[0][(cc + 1)..]; static bool L(string s, out long v) => long.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v);
        long hc = HOff; if (f.Length == 5 && L(f[4], out hc)) f = f[..4];
        if (f.Length == 4 && int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int i) && i > 0 && i < Sys.Bodies.Count && Sys.Bodies[i].Landable && L(f[1], out var la) && L(f[2], out var lo) && L(f[3], out var ya))
        { double lat = (la - LatOff) * 1e-6, lon = (lo - LonOff) * 1e-6; var n = new D3(DMath.Cos(lat) * DMath.Sin(lon), DMath.Sin(lat), DMath.Cos(lat) * DMath.Cos(lon)); var b = Sys.Bodies[i]; g = new(i, n * (b.R + b.Land.Height(n) + (hc - HOff) * 0.01), Tangent(n, (ya - YawOff) * 1e-3)); }
        if (_spots.Count > 4096) _spots.Clear(); return _spots[id] = g;
    }
    /// <summary>Axes on the ground at a direction from the body's centre: Y up, -Z north turned by a heading.</summary>
    static Quat Tangent(D3 n, double yaw) { var north = D3.Up - n * n.Y; if (north.Length < 1e-6) north = D3.Forward - n * n.Dot(D3.Forward); return (Quat.Look(north.Norm(), n) * Quat.Axis(D3.Up, yaw)).Norm(); }
    /// <summary>The id of the ground frame at a direction from body i's centre (in its own axes), headed so that -Z points along heading (also in its axes).</summary>
    public static string GroundId(int i, D3 n, D3 heading)
    {
        n = n.Norm(); var l = Tangent(n, 0).Inv() * heading; return GroundId(i, n, l.X * l.X + l.Z * l.Z < 1e-9 ? 0 : DMath.Atan2(-l.X, -l.Z));
    }
    /// <summary>The same, headed by an angle (radians) from north.</summary>
    public static string GroundId(int i, D3 n, double yaw)
    {
        n = n.Norm(); return FormattableString.Invariant($"@{i}_{(long)Math.Round(DMath.Asin(Math.Clamp(n.Y, -1, 1)) * 1e6) + LatOff}_{(long)Math.Round(DMath.Atan2(n.X, n.Z) * 1e6) + LonOff}_{(long)Math.Round(yaw * 1e3) + YawOff}");
    }
    /// <summary>Where a ground frame is and how it moves, now or at the end of this tick: the same four things FramePose gives for a ship or a site. Its turn is the body's spin, in its own axes.</summary>
    public (D3 pos, D3 vel, Quat rot, D3 ang) GroundPose(GroundSpot g, bool next = false)
    {
        double t = next ? Now + Dt : BodyAt; var c = (next ? BodyNext : BodyNow)[g.Body]; var r = BodyRot(g.Body, t); var fr = (r * g.Rot).Norm(); var fp = c + r * g.Origin; var b = Sys.Bodies[g.Body];
        return (fp, SurfaceVel(g.Body, fp, t), fr, fr.Inv() * (Quat.Axis(D3.Right, b.Tilt) * D3.Up * (2 * Math.PI / b.Spin)));
    }
    /// <summary>The landable body whose ground a frame is on or near: the body of a ground frame, the one a landed ship stands on, or -1.</summary>
    public int GroundBody(string frame) => Spot(frame) is { } g ? g.Body : Ship_(frame) is { Landed: true } s && Spot(s.LandedAt) is { } h ? h.Body : -1;
    /// <summary>Height of the ground (and of any solid rock on it, unless rocks is false), along the frame's Y, under a point in the frame (a ground frame, or a landed ship's), relative to that point's frame Y.</summary>
    public double Floor(string frame, D3 l, bool rocks = true)
    {
        int i = GroundBody(frame); if (i < 0) return double.NegativeInfinity; var (fp, _, fr, _) = FramePose(frame); var b = Sys.Bodies[i]; var w = fp + fr * l - BodyNow[i]; double r = w.Length; var up = w / r;
        var n = BodyRot(i, BodyAt).Inv() * up; double above = r - b.R - (rocks ? b.Land.Solid(n) : b.Land.Height(n)); above = Math.Min(above, r - b.R - b.Land.Sea + Wade); double y = l.Y - above / Math.Max(0.5, (fr * D3.Up).Dot(up)); return rocks ? Math.Max(Math.Max(y, PlaceRocks(frame, l)), Modules.Count > 0 ? HabFloor(frame, l) : double.NegativeInfinity) : y;
    }
    /// <summary>How deep somebody stands in water too deep to stand in: they tread it, head and shoulders out, m.</summary>
    public const double Wade = 1.3;
    /// <summary>The weight of a body's surface, m/s², at the ground.</summary>
    public double GroundG(int i) => Sys.Bodies[i].SurfaceG;

    // ------------------------------------------------------------------ the gear
    /// <summary>Gear up or down at the pilot's word. It needs the flight controls' power, and it will not come up with her weight on it.</summary>
    public void ToggleGear(Ship s)
    {
        if (Mirror) return; if (s.Landed) { Say(s, "Gear: weight on the legs. Lift off first"); return; } if (!s.D("flight").Powered) { Say(s, "Gear: no power to the flight controls"); return; }
        s.Gear = !s.Gear; Event("gear", s.Id, s.Gear ? 1 : 0);
    }
    /// <summary>Moves the gear toward what was asked, and lowers it by itself low over the ground when she is sinking.</summary>
    void Legs(Ship s, double dt)
    {
        if (s.Landed) { s.Gear = true; s.GearT = 1; return; } if (s.D("flight").Powered) s.GearT = Math.Clamp(s.GearT + (s.Gear ? dt : -dt) / GearTime, 0, 1);
        if (!Mirror && !s.Gear && s.Super == Sc.Off && (_scan + IdNum(s.Id)) % 10 == 0 && s.D("flight").Powered && OverGround(s) is { alt: < GearAuto, vs: < -0.3, hs: < 40 }) { s.Gear = true; Say(s, "Gear coming down"); }
    }
    static int IdNum(string id) { int n = 0; foreach (var ch in id) if (char.IsAsciiDigit(ch)) n = n * 10 + ch - 48; return n; }
    /// <summary>How far the gear's springs are pressed in, m: they settle with a small bounce after touchdown.</summary>
    public static double Sag(Ship s) => !s.Landed ? 0 : s.LandT > 6 ? SagRest : SagRest * (1 - DMath.Exp(-4 * s.LandT) * DMath.Cos(9 * s.LandT));

    // ------------------------------------------------------------------ touching down
    /// <summary>A foot has touched: lands her if the touchdown is gentle, square and on flat enough ground, settling her on the ground under her feet. False if it is a collision instead.</summary>
    bool TryLand(Ship s, int i, D3 gv)
    {
        var b = Sys.Bodies[i]; var feet = s.H.Feet; if (feet.Length < 3 || s.Super != Sc.Off) return false; var c = BodyNext[i]; var rot = BodyRot(i, Now + Dt); var inv = rot.Inv(); var up = (s.Pos - c).Norm(); var v = s.Vel - gv; if (b.Land.HasSea) foreach (var f in feet) if (b.Land.Wet(inv * (s.Pos + s.Rot * f - c).Norm())) return false; double sink = -v.Dot(up), slide = (v + up * sink).Length;
        if (sink > LandSink || sink < -0.5 || slide > LandSlide || s.AngVel.Length > 0.35) return false;
        var pts = new D3[feet.Length]; for (int k = 0; k < feet.Length; k++) { var n = inv * (s.Pos + s.Rot * feet[k] - c).Norm(); pts[k] = c + rot * (n * (b.R + b.Land.Solid(n))); }
        var nrm = (feet.Length >= 4 ? (pts[2] - pts[0]).Cross(pts[3] - pts[1]) : (pts[1] - pts[0]).Cross(pts[2] - pts[0])).Norm(); if (nrm.Dot(up) < 0) nrm = -nrm; var sup = s.Rot * D3.Up;
        static double Deg(double cos) => DMath.Acos(Math.Clamp(cos, -1, 1)) * 180 / Math.PI; if (Deg(nrm.Dot(up)) > LandSlope || Deg(nrm.Dot(sup)) > LandTilt) { Refused(s); return false; }
        // settle: turn her square to the ground under the feet, and set the feet on it
        var q = (Quat.FromTo(sup, nrm) * s.Rot).Norm(); D3 fc = D3.Zero, pc = D3.Zero; for (int k = 0; k < feet.Length; k++) { fc += feet[k]; pc += pts[k]; } fc /= feet.Length; pc /= feet.Length; var pos = s.Pos - nrm * nrm.Dot(s.Pos + q * fc - pc);
        if (Proud(s, i, pos, q, c, inv) > BellyGive) { if (!Mirror && Now - _rough.GetValueOrDefault(s.Id, -99) > 6) { _rough[s.Id] = Now; Say(s, "Gear: a ridge under the hull. She will not sit here, move a few metres"); } Refused(s); return false; }
        var id = InSystem(GroundId(i, inv * (pos - c), inv * (q * D3.Forward)), Sys.Id); var g = Spot(id)!; var fr = (rot * g.Rot).Norm(); var fp = c + rot * g.Origin;
        s.LandedAt = id; s.LandPos = fr.Inv() * (pos - fp); s.LandRot = (fr.Inv() * q).Norm(); s.Landed = true; s.LandT = 0; s.Push = 0; s.Open = b.SurfaceP / 101325; s.OutFoul = !Air.Fit(b); s.Gear = true; s.GearT = 1; s.Autopilot = 0; s.CpuControl = false; s.Throttle = 0; s.Strafe = s.Rates = s.AngVel = D3.Zero; s.Super = Sc.Off; s.ScCharge = 0;
        Sit(s, 0); Event("land", s.Id, Math.Clamp(sink / LandSink, 0.1, 1)); Say(s, $"Down on {b.Name}"); return true;
    }
    readonly Dictionary<string, double> _rough = new();   /* when each pilot was last told the ground is too rough */
    /// <summary>A touchdown on ground she cannot stand on: under the autopilot, after a few tries, another spot is picked some way off, each time in another direction.</summary>
    void Refused(Ship s)
    {
        if (Mirror || s.Autopilot != 4) return; int n = _refused[s.Id] = _refused.GetValueOrDefault(s.Id) + 1; if (n % 4 != 0) return; int i = Over(s.Pos); if (i < 0) return;
        var up = (s.Pos - BodyNow[i]).Norm(); var e = up.Perp(); double a = n * 0.6; (s.LandAim, _) = Flattest(i, s.Pos + (e * DMath.Cos(a) + up.Cross(e) * DMath.Sin(a)) * 150); Say(s, "Set-down: too rough here. Trying another spot");
    }
    readonly HashSet<string> _slid = new();   /* ships that began their set-down moving fast: they choose again once slowed */
    readonly Dictionary<string, int> _refused = new();   /* touchdowns turned down, by ship: only the autopilot's next guess hangs on it */
    /// <summary>The flattest ground near a position, looking wider when all of it close by is too steep or broken to stand on.</summary>
    (D3 dir, double slope) Flattest(int i, D3 pos)
    {
        (D3, double) best = default; double least = double.MaxValue; foreach (var look in new[] { SetDownLook, SetDownLook * 3, SetDownLook * 8 }) { var f = FlatSpot(i, pos, look); double sc = f.slope + Hummock(Sys.Bodies[i], f.dir, 9) * 12; if (sc < least) { least = sc; best = f; } if (sc < 9) break; }
        return best;
    }
    /// <summary>How far ground or rock between the legs may press up into the belly of a ship standing on them, m: less than the depth of her floor, so nothing shows inside.</summary>
    public const double BellyGive = 0.3;
    /// <summary>How far the ground would stand up past the belly of a ship on her gear in a pose, m (below nought: clear of it).</summary>
    double Proud(Ship s, int i, D3 pos, Quat q, D3 c, Quat inv)
    {
        var b = Sys.Bodies[i]; double sole = s.H.Feet[0].Y + GearClear, worst = double.NegativeInfinity;
        foreach (var (hp, hr) in s.H.Spheres) foreach (var (x, z) in new[] { (0.0, 0.0), (0.75, 0), (-0.75, 0), (0, 0.75), (0, -0.75) })
        {
            var d = pos + q * new D3(hp.X + x * hr, Math.Max(sole, hp.Y - hr * (x == 0 && z == 0 ? 1 : 0.66)), hp.Z + z * hr) - c; double l = d.Length; worst = Math.Max(worst, b.R + b.Land.Solid(inv * (d / l)) - l);
        }
        return worst;
    }
    /// <summary>How far the ground within r metres of a direction stands over the plane of its slope there, m: a ridge or a hummock the feet would straddle.</summary>
    static double Hummock(Body b, D3 n, double r)
    {
        var e1 = n.Perp(); var e2 = n.Cross(e1); double h0 = b.Land.Height(n), worst = 0; double H(double x, double z) => b.Land.Height((n * b.R + e1 * x + e2 * z).Norm());
        foreach (var f in new[] { 0.35, 0.7, 1.0 }) for (int k = 0; k < 4; k++) { double a = Math.PI * k / 4, x = DMath.Cos(a) * r * f, z = DMath.Sin(a) * r * f; worst = Math.Max(worst, Math.Abs((H(x, z) + H(-x, -z)) / 2 - h0)); }
        return worst;
    }
    /// <summary>A landed ship's pose for the end of this tick, from where she stands in her ground frame. She costs nothing more to keep.</summary>
    void Sit(Ship s, double dt)
    {
        if (Spot(s.LandedAt) is not { } g) { s.Landed = false; return; } { var gb = Sys.Bodies[g.Body]; s.Open = gb.SurfaceP / 101325; s.OutFoul = !Air.Fit(gb); s.OutT = gb.SurfaceP > 0 ? gb.SurfaceT - 273.15 : -90; s.Skin += (gb.SurfaceT - s.Skin) * Math.Min(1, dt / 60); } var (fp, fv, fr, _) = GroundPose(g, true); s.LandT += dt;
        s.Pos = fp + fr * (s.LandPos - s.LandRot * D3.Up * Sag(s)); s.Rot = (fr * s.LandRot).Norm(); s.Vel = s.RefVel = fv; s.AngVel = s.Felt = D3.Zero; s.Warn = null; s.Ref = Sys.Bodies[g.Body].Name; s.D("flight").Work = 0; _grav.Remove(s.Id);
    }
    /// <summary>A tick standing on the ground: she stays put unless the pilot lifts her (thrust up, the launch key, or an autopilot other than setting down).</summary>
    void OnGround(Ship s, double dt)
    {
        Legs(s, dt); s.Super = Sc.Off; s.ScCharge = 0; bool lift = s.D("flight").Powered && s.Fuel > 0 && (s.Strafe.Y > 0.3 || s.Autopilot is > 0 and not 4); if (s.Autopilot == 4) s.Autopilot = 0;
        if (lift) { TakeOff(s); return; } Sit(s, dt);
    }
    /// <summary>Leaves the ground: she rises off her feet with the ground's motion, and anyone standing outside her stays on the ground.</summary>
    public void TakeOff(Ship s)
    {
        if (!s.Landed) return; Sit(s, 0); var up = s.Rot * D3.Up; s.Landed = false; s.Open = 0; s.OutFoul = false; s.OutT = -90; s.Pos += up * 0.15; s.Vel = s.RefVel + up * 1.5; s.Throttle = 0; s.Grace = Now + 2; _grav.Remove(s.Id);
        var at = s.LandedAt; foreach (var p in People.Where(p => p.Frame == s.Id && !InShipEnvelope(p)).ToList()) Carry(p, at); Event("liftoff", s.Id, 1); Say(s, "Lifting off");
    }

    /// <summary>Sets a ship straight down, gear and all, on the flattest ground near a direction (world axes) from body i's centre, nose along a heading. For playtests and tests. False if she would not stand there.</summary>
    public bool PutDown(Ship s, int i, D3 up, D3 along)
    {
        var b = Sys.Bodies[i]; up = Ashore(i, up.Norm()); var (aim, _) = FlatSpot(i, BodyNow[i] + up * b.R, 3000); var rot = BodyRot(i, Now + Dt); var c = BodyNext[i]; var n = rot * b.Land.Normal(aim, 10, 1); up = rot * aim;
        s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.ScCharge = 0; s.Autopilot = 0; s.Landed = false; s.Gear = true; s.GearT = 1; s.Rot = Quat.Look(along - n * along.Dot(n), n); D3 fc = D3.Zero; foreach (var f in s.H.Feet) fc += f; fc /= Math.Max(1, s.H.Feet.Length);
        s.Pos = c + up * (b.R + b.Land.Height(aim) - 0.01) - s.Rot * fc; s.Vel = s.RefVel = SurfaceVel(i, s.Pos, Now + Dt); s.AngVel = s.Felt = s.Strafe = s.Rates = D3.Zero; s.Throttle = 0; _grav.Remove(s.Id); return TryLand(s, i, s.Vel);
    }

    // ------------------------------------------------------------------ the set-down autopilot (mode 4)
    /// <summary>The body whose ground the ship's target is: a world that can be landed on, or a place on one (an outcrop, a wreck) that is not a station with pads. -1 for anything else.</summary>
    public int GroundTarget(Ship s) => s.Target == "" || Site(s.Target) != null ? -1 : PlaceOf(s.Target) is { } pl ? pl.Body : Sys.BodyAt(s.Target) is { Landable: true } b ? b.Id : -1;
    /// <summary>Asked to land on the target: which autopilot takes it from here. 4 once she is low over it (near it, for a place), 2 to be flown there first and then set down, 0 with the reason told if she cannot.</summary>
    int LandOn(Ship s, int i)
    {
        var b = Sys.Bodies[i]; var pl = PlaceOf(s.Target); string n = pl?.Name ?? b.Name; if (s.Landed && Over(s.Pos) == i && (pl == null || (BodyRot(i, Now) * pl.N - (s.Pos - BodyNow[i]).Norm()).Length * b.R < 2000)) { Say(s, $"Autopilot: already down {(pl == null ? "on" : "by")} {n}"); return 0; }
        if (b.SurfaceG > s.H.Lifts) { Say(s, $"Autopilot: {b.Name} pulls {b.SurfaceG:0.0} m/s². Her belly thrusters hold {s.H.Lifts:0.0}"); return 0; }
        if (s.Super == Sc.Off && Over(s.Pos) == i && (pl == null || (BodyRot(i, Now) * pl.N - (s.Pos - BodyNow[i]).Norm()).Length * b.R < SetDownTo)) return 4;
        Say(s, $"Autopilot: flying to {n}, then setting her down"); return 2;
    }
    /// <summary>Starts the set-down: picks the flattest ground within SetDownLook of the point below and lowers the gear.</summary>
    void StartSetDown(Ship s)
    {
        if (s.Landed) { s.Autopilot = 0; Say(s, "Set-down: already on the ground"); return; } int i = Over(s.Pos);
        if (i < 0) { s.Autopilot = 0; Say(s, $"Set-down: no ground below. Come within about {GroundFrame / 1000:0} km of a body you can land on"); return; }
        var b = Sys.Bodies[i]; if (b.SurfaceG > s.H.Lifts) { s.Autopilot = 0; Say(s, $"Set-down: {b.Name} pulls {b.SurfaceG:0.0} m/s². Her belly thrusters hold {s.H.Lifts:0.0}"); return; }
        var to = PlaceOf(s.Target) is { } tp && tp.Body == i && (BodyRot(i, Now) * tp.N - (s.Pos - BodyNow[i]).Norm()).Length * b.R < SetDownTo ? tp : null; var (aim, slope) = to != null ? FlatSpot(i, FramePose(to.Id).pos, 160) : Flattest(i, s.Pos); if (b.Land.Wet(aim)) { s.Autopilot = 0; Say(s, $"Set-down: nothing but water within {SetDownLook:0} m"); return; } s.LandAim = aim; s.Gear = true; var c = BodyNow[i]; var below = (s.Pos - c).Norm(); double far = (BodyRot(i, Now) * aim - below).Length * b.R;
        var drift = s.Vel - s.RefVel; drift -= below * drift.Dot(below); _refused.Remove(s.Id); if (drift.Length > 30) _slid.Add(s.Id); else _slid.Remove(s.Id); Say(s, to == null && drift.Length > 30 ? $"Set-down: slowing from {drift.Length:#,0} m/s first, then down onto flat ground. Hands off till she is down" : to != null ? $"Set-down: ground picked beside {to.Name}, {far / 1000:0.0} km off, {slope:0}° slope" : $"Set-down: ground picked {far:0} m off, {slope:0}° slope");
    }
    /// <summary>The flattest ground near the point under a position: six rings out to look, the slope at the scale of a hull and of a foot, with a little against distance. A direction in the body's axes, and its slope in degrees.</summary>
    /// <summary>How far from any building a ship sets down in a city, m.</summary>
    public const double CityClear = 18;
    public (D3 dir, double slope) FlatSpot(int i, D3 pos, double look = SetDownLook)
    {
        var b = Sys.Bodies[i]; var inv = BodyRot(i, Now).Inv(); var n0 = inv * (pos - BodyNow[i]).Norm(); var e1 = n0.Perp(); var e2 = n0.Cross(e1); var best = n0; double bs = double.MaxValue, bsl = 90; var keep = PlacesNear(i, n0, look + PlaceKeep + 40).Select(q => (q.N, PlaceKeep + PlaceDef(q).Envelope.Size.X / 2)).ToList();
        foreach (var st in Sys.Sites) if (st.Ground != "" && st.Type != "City" && Spot(st.Ground) is { } sg && sg.Body == i) { var sn = (inv * (SiteNow[st.Id].pos - BodyNow[i])).Norm(); double sr = PlaceKeep + DefOf(st).Envelope.Size.Length / 2; if ((sn - n0).Length * b.R < look + sr + 40) keep.Add((sn, sr)); }   /* and clear of a camp: off its roof pad, the point under her is the camp itself */
        var at = new List<D3>(); for (double r = 0, step = look / 6; r <= look; r += step) for (int k = 0, m = r == 0 ? 1 : 12; k < m; k++) { double a = Math.Tau * k / m; at.Add((n0 * b.R + (e1 * DMath.Cos(a) + e2 * DMath.Sin(a)) * r).Norm()); }
        var city = b.Land.Cities.Count > 0 ? CityAt(i, n0) : null; if (city != null)
        {   // in a city the open ground is where the streets cross, so those are looked at too
            const double P = StarSystem.CityPitch; var (cx, cz) = city.Plane(n0); long ci = (long)Math.Round(cx / P), cj = (long)Math.Round(cz / P); int span = (int)Math.Ceiling(look / P);
            for (long a = ci - span; a <= ci + span; a++) for (long e = cj - span; e <= cj + span; e++) at.Add(city.Dir(a * P, e * P));
        }
        foreach (var n in at)
        {
            double r = (n - n0).Length * b.R; if (r > look * 1.5 || city != null && city.Plane(n) is var (px, pz) && city.InGrounds(px, pz)) continue;   /* never in a port's grounds */ if (b.Land.HasSea && b.Land.Height(n) < b.Land.Sea + 1 || keep.Any(q => (q.N - n).Length * b.R < q.Item2) || b.Land.Cities.Count > 0 && b.Land.BuildingAt(n, CityClear) > double.NegativeInfinity) continue;   /* in a city: a street or a yard, room for the hull clear of the walls, never a roof */ double sl = 0;
            foreach (var e in new[] { 10.0, 3.0 }) sl = Math.Max(sl, DMath.Acos(Math.Clamp(b.Land.Normal(n, e, 1).Dot(n), -1, 1)) * 180 / Math.PI);
            double sc = sl + r * 1.2 / look; if (sc >= bs) continue; sc += (b.Land.Rubble(n, 12) + Hummock(b, n, 9)) * 6; /* a metre of boulder or ridge where the hull would stand is as bad as six degrees */ if (sc < bs) { bs = sc; best = n; bsl = sl; }
        }
        return (best, bsl);
    }
    /// <summary>The slowing (m/s²) the set-down counts on when it looks how far she will slide.</summary>
    const double SlideBrake = 4;
    /// <summary>One tick of the set-down: across to the spot at a height of at least 60 m, then straight down, slowing with height, square to the ground and keeping her heading.</summary>
    void SetDown(Ship s)
    {
        int i = Over(s.Pos); if (i < 0 || s.H.Feet.Length == 0) { s.Autopilot = 0; Say(s, "Set-down: lost the ground"); return; } if (s.Super == Sc.On) { ToggleSuper(s); return; } s.Super = Sc.Off;
        s.Gear = true; var b = Sys.Bodies[i]; var c = BodyNow[i]; var rot = BodyRot(i, Now); var up = (s.Pos - c).Norm(); var aim = rot * s.LandAim; double r = (s.Pos - c).Length;
        var spot = c + aim * (b.R + b.Land.Height(s.LandAim)); var off = spot - s.Pos; var flat = off - up * off.Dot(up); double d = flat.Length;
        var slide = s.Vel - s.RefVel; slide -= up * slide.Dot(up); if (d > SetDownLook * 2 && slide.Length < 30 && _slid.Remove(s.Id) && !(PlaceOf(s.Target) is { } tp && tp.Body == i && (tp.N - s.LandAim).Length * b.R < SetDownLook * 2)) { (s.LandAim, var sl) = Flattest(i, s.Pos); if (b.Land.Wet(s.LandAim)) { s.Autopilot = 0; Say(s, "Set-down: nothing but water below. Holding"); s.Autopilot = 3; return; } aim = rot * s.LandAim; spot = c + aim * (b.R + b.Land.Height(s.LandAim)); off = spot - s.Pos; flat = off - up * off.Dot(up); d = flat.Length; Say(s, $"Set-down: slowed. Landing spot picked {d:0} m off, {sl:0}° slope"); }   /* from orbit she overshoots the first pick while she sheds speed: choose again under her once she has stopped sliding */
        double floor = b.R + b.Land.Surf(rot.Inv() * up, 2), slid = slide.Length, need = 0; var go = slid > 8 ? slide / slid : D3.Zero;
        if (slid > 8) for (int k = 1; k <= 12; k++)
        {   /* sliding: the ground all the way to where she can stop, and how fast she must climb to be over each part of it when she gets there */
            double at = (slid * slid / (2 * SlideBrake) + 60) * k / 12, top = b.R + b.Land.Surf(rot.Inv() * (s.Pos + go * at - c).Norm(), 2); need = Math.Max(need, (top + 45 - (r + s.H.Feet[0].Y)) / Math.Max(1, at / slid));
        }
        if (d > 60) foreach (var ahead in new[] { 60.0, 150, 300 }) floor = Math.Max(floor, b.R + b.Land.Surf(rot.Inv() * (s.Pos + flat / d * Math.Min(ahead, d) - c).Norm(), 2));   /* crossing to the spot: over the rise on the way, not into it */
        if (b.Land.Cities.Count > 0 && d > 15) foreach (var ahead in new[] { 0.0, 150, 300 }) { var q = (s.Pos + flat / d * Math.Min(ahead, d) - c).Norm(); floor = Math.Max(floor, b.R + b.Land.BuildingAt(rot.Inv() * q, 90)); }   /* over a city: over the roofs on the way, not between them */
        double alt = r - Math.Max(floor, (spot - c).Length) + s.H.Feet[0].Y;
        double Down(double h) => h <= 20 ? SetDownSlow : Math.Max(SetDownSlow, Math.Min(Math.Min(h * SetDownRate, Math.Sqrt(6 * h)), b.SurfaceP > 0 ? SetDownAir : SetDownFast));
        double hold = Math.Clamp(d * 0.06, 60, 500); /* a long way across goes higher and faster */ double vs = d > 15 ? alt > hold ? -Down(alt - hold) : (hold - alt) * 0.5 : -Down(alt); double vh = d < 0.3 ? 0 : Math.Min(Math.Max(25, Math.Min(SetDownAcross, d * 0.05)), Math.Sqrt(2 * 1.0 * d));
        if (d > 60 && alt < hold * 0.5) vh *= Math.Max(0.15, alt / (hold * 0.5));   /* low: up first */ if (vs > 0) vs = Math.Min(vs, 60);
        var hz = d < 0.3 ? D3.Zero : flat / d * vh; if (slid > 30) { vs = Math.Max(vs, Math.Min(need, 120)); double give = need > slide.Length * 0.05 + 3 ? 2 : 5; var dv = hz - slide; if (dv.Length > give) hz = slide + dv.Norm() * give; }   /* fast: the brake takes only its share of the thrust, or none is left to climb with */
        _apVel = hz + up * vs;
        var fwd = s.Rot * D3.Forward; fwd -= up * fwd.Dot(up); if (fwd.Length < 0.1) fwd = up.Perp(); var e = (s.Rot.Inv() * Quat.Look(fwd, up)).ToVec() * 1.5; s.Rates = new(Math.Clamp(e.X / 0.9, -1, 1), Math.Clamp(e.Y / 0.55, -1, 1), Math.Clamp(e.Z / 1.5, -1, 1));
        s.ApNote = slide.Length > 30 && d > SetDownLook * 2 && PlaceOf(s.Target) is null ? $"Slowing down, {slide.Length:#,0} m/s" : d > 15 ? $"To the landing spot, {(d < 2000 ? $"{d:0} m" : $"{d / 1000:0.0} km")}" : alt > 20 ? $"Going down, {(alt < 2000 ? $"{alt:0} m" : $"{alt / 1000:0.0} km")}" : "Touching down";
    }
}

public partial class StructureDef
{
    /// <summary>What a ground frame holds: nothing built. The ground itself is Terrain heights, not boxes, and reaches everywhere.</summary>
    public static readonly StructureDef Ground = new() { Id = "ground", Envelope = Box.Of(-1e7, 1e7, -1e7, 1e7, -1e7, 1e7) };
}
