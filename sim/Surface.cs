namespace ColdBlack.Sim;

/// <summary>Flying near the ground of a body: how low supercruise goes and how fast, the body's turning surface as the frame flight assist holds to, and collisions with the ground under the hull. Air is in Flying.cs.</summary>
public partial class World
{
    // ---- tuning: getting down. Supercruise speed over a body is (height above its floor) × ScRate, never under ScLow; under the floor it drops out.
    /// <summary>Height above a solid body's mean radius at which supercruise drops out. Over a body with air it is where the air is down to ThinAir, if that is higher.</summary>
    public const double ScFloor = 25000;
    /// <summary>Supercruise speed per metre of height above the floor, per second; the old rule was a fifth.</summary>
    public const double ScRate = 0.2;
    /// <summary>Slowest supercruise ever gets near a body, m/s.</summary>
    public const double ScLow = 1200;
    /// <summary>Below this height over a landable body, flight assist holds the ship still against the turning ground instead of a falling frame.</summary>
    public const double GroundFrame = 60000;

    /// <summary>How a body is turned at a time: its tilt, then its spin. Ground directions are in these axes.</summary>
    public Quat BodyRot(int i, double t) { var b = Sys.Bodies[i]; return Quat.Axis(D3.Right, b.Tilt) * Quat.Axis(D3.Up, t % b.Spin / b.Spin * 2 * Math.PI); }
    /// <summary>Velocity of the ground (or the air, or the frame turning with the body) at a point, at a time.</summary>
    public D3 SurfaceVel(int i, D3 pos, double t) { var b = Sys.Bodies[i]; var w = Quat.Axis(D3.Right, b.Tilt) * D3.Up * (2 * Math.PI / b.Spin); return Sys.BodyVel(i, t) + w.Cross(pos - Sys.BodyPos(i, t)); }
    /// <summary>How high a body's ground frame reaches: GroundFrame, or if its air pushes the drive's floor higher, past the 1.3 floors the autopilot climbs to before it starts the drive, so flight assist holds her up all the way there (a Pelican on Umborin III's 17 m/s² stopped climbing where the frame ended and fell with it).</summary>
    public static double FrameTop(Body b) => Math.Max(GroundFrame, Floor0(b) * 1.4);
    static double Floor0(Body b) => b.SurfaceP <= 0 ? ScFloor : b.Landable ? Math.Max(ScFloor, b.ScaleH * DMath.Log(Math.Max(1, b.SurfaceP / ThinAir))) : Math.Max(ScFloor, Air.Top(b));
    /// <summary>The landable body whose ground frame a point is in, or -1.</summary>
    public int Over(D3 pos) { for (int i = 1; i < Sys.Bodies.Count; i++) { var b = Sys.Bodies[i]; if (b.Landable && (BodyNow[i] - pos).Length - b.R < FrameTop(b)) return i; } return -1; }
    /// <summary>How close to a body supercruise may go, above its mean radius.</summary>
    public double ScFloorOf(int i) { var b = Sys.Bodies[i]; return b.Kind == BodyKind.Star ? b.R * (i == 0 && Sys.Hole ? Hole.Floor : 0.12) : Floor0(b); }
    /// <summary>Fastest supercruise allowed at a height above a body's floor.</summary>
    static double ScLimit(Body b, double above) => b.Kind == BodyKind.Star ? Math.Max(30000, above / 5) : Math.Max(ScLow, above * ScRate);
    /// <summary>Radius of what a ship would hit under a point: the ground there for a landable body, the sphere for anything else.</summary>
    double GroundR(int i, D3 pos) { var b = Sys.Bodies[i]; if (!b.Landable) return b.R; var d = pos - BodyNow[i]; return d.Length - b.R > b.Land.Relief * 3 ? b.R : b.R + b.Land.Surf(BodyRot(i, Now).Inv() * d.Norm(), 20); }

    /// <summary>What flight assist adds, in the ship's axes, to hold the ship up against the body under it in the ground frame; nothing elsewhere.</summary>
    D3 Hold(Ship s)
    {
        int i = Over(s.Pos); if (i < 0 || Nearest(s.Pos, 40000) is { Ground: "" }) return D3.Zero;   /* a station in space holds nothing up; one standing on the ground does not change the gravity */ var d = s.Pos - BodyNow[i]; double l = d.Length, g = Sys.Bodies[i].Mu / (l * l); var up = d / l;
        var v = s.Vel - Sys.BodyVel(i, Now); var vh = v - up * v.Dot(up); double carried = Math.Clamp(vh.LengthSq / l / g, 0, 1);   /* moving sideways round the body is part of an orbit: that much of gravity needs no holding up, and holding it anyway lifts her */
        return s.Rot.Inv() * (up * (g * (1 - carried)));
    }
    /// <summary>The first place to try landing, always without air: the home planet's moon if it can be landed on, otherwise the landable moon nearest home, otherwise any landable body nearest home (which may be the home planet itself).
    /// Moons first because they are small and light: a first landing should not be on a world near the limit of what the Kestrel can hold up.</summary>
    public Body? FirstLanding()
    {
        var home = Sys.Bodies[Site(Sys.Ref("st0"))!.Body]; var land = Sys.Bodies.Where(b => b.Landable && b.SurfaceP <= 0).ToList(); if (land.Count == 0) return null; double Far(Body b) => Math.Abs((b.Parent == 0 ? b.Sma : Sys.Bodies[b.Parent].Sma) - home.Sma);
        return land.FirstOrDefault(b => b.Parent == home.Id) ?? land.Where(b => b.Parent > 0).MinBy(Far) ?? land.MinBy(Far);
    }

    /// <summary>What a pilot's instruments say over a landable body: height above the ground below (of the feet, as far as the gear is down), vertical and ground speed, and the slope under the ship in degrees. Null away from one.</summary>
    public (Body body, double alt, double vs, double hs, double slope)? OverGround(Ship s)
    {
        int i = Over(s.Pos); if (i < 0) return null; var b = Sys.Bodies[i]; var d = s.Pos - BodyNow[i]; var up = d.Norm(); var n = BodyRot(i, Now).Inv() * up; double alt = d.Length - b.R - b.Land.Surf(n, 2) + (s.H.Feet.Length > 0 ? s.H.Feet[0].Y * s.GearT : 0);   /* with the gear down, the height of the feet */
        var v = s.Super == Sc.On ? s.Rot * D3.Forward * s.ScSpeed : s.Vel - SurfaceVel(i, s.Pos, Now); double vs = v.Dot(up); double slope = b.Land.Wet(n) ? 0 : DMath.Acos(Math.Clamp(b.Land.Normal(n, Math.Clamp(alt * 0.05, 4, 400), 2).Dot(n), -1, 1)) * 180 / Math.PI;
        return (b, alt, vs, (v - up * vs).Length, slope);
    }

    /// <summary>The ground under each hull sphere, with the same push, bounce, damage and injuries as a station wall. Returns after destroying the ship if it comes to that.</summary>
    void Ground(Ship s, int i)
    {
        var b = Sys.Bodies[i]; var c = BodyNext[i]; var sd = s.Pos - c; double sl = sd.Length; if (sl - b.R > b.Land.Relief + 16) return; var inv = BodyRot(i, Now + Dt).Inv();
        if (sl - b.R - b.Land.Surf(inv * (sd / sl), 64) > b.Land.Finer(64) + 30 + Terrain.RockHigh + b.Land.Tallest(inv * (sd / sl))) return;   /* one coarse look under the middle of the ship first: a hull is at most about 30 m long and slopes are not cliffs */ PlaceHits(s, i, inv * (sd / sl)); if (s.Destroyed) return; var gv = SurfaceVel(i, s.Pos, Now + Dt);
        double deepest = 0; D3 wn = D3.Zero, wp = D3.Zero, up = D3.Zero; bool gear = s.GearT >= 1 && s.H.Feet.Length > 0, foot = false; double sole = gear ? s.H.Feet[0].Y + GearClear : 0;
        foreach (var (hp, h0) in s.H.Spheres)
        {   /* with the gear down the hull stands clear of the ground on it: the spheres stop at the belly, GearClear over the feet */
            double hr = gear ? Math.Min(h0, hp.Y - sole) : h0; if (hr <= 0) continue;
            var d = s.Pos + s.Rot * hp - c; double l = d.Length; var n = inv * (d / l); double pen = b.R + Math.Max(b.Land.Solid(n, hr), b.Land.Sea) + hr - l; if (pen <= deepest) continue;
            deepest = pen; up = d / l; wp = hp; wn = BodyRot(i, Now + Dt) * b.Land.Normal(n, Math.Max(1, hr)); foot = false;
        }
        if (gear) foreach (var f in s.H.Feet)
        {
            var d = s.Pos + s.Rot * f - c; double l = d.Length; var n = inv * (d / l); double pen = b.R + Math.Max(b.Land.Solid(n), b.Land.Sea) - l; if (pen <= deepest) continue;
            deepest = pen; up = d / l; wp = f; wn = BodyRot(i, Now + Dt) * b.Land.Normal(n, 1); foot = true;
        }
        if (deepest <= 0) return; bool wet = b.Land.Wet(inv * (s.Pos + s.Rot * wp - c).Norm()); if (wet) wn = up; string what = wet ? "sea" : "ground"; if (foot && TryLand(s, i, gv)) return; double worst = -(s.Vel - gv).Dot(wn); s.Pos += up * deepest; _grav.Remove(s.Id);
        if (worst <= 0) return; var vt = s.Vel - gv + wn * worst; s.Vel += wn * (worst * (wet ? 1 : 1.25)) - vt.Norm() * Math.Min(vt.Length, wet ? vt.Length * 0.03 + worst * 0.4 : worst * 0.4);   /* a bounce, and the ground drags along the hull */
        if (wet) s.AngVel = s.AngVel * 0.95 + s.Rot.Inv() * (s.Rot * D3.Up).Cross(up) * 0.05;   /* she floats, and comes level */
        else s.AngVel += new D3(_r.Range(-1, 1), _r.Range(-1, 1), _r.Range(-1, 1)) * Math.Min(1.2, worst * 0.03);
        if (worst > 2.5) { var e = worst * worst / 900; var from = s.Rot.Inv() * -wn; s.Impact(wp + from * 2, e, $"struck the {what} of {b.Name} at {worst:0.0} m/s", Now, ref _r); Event("crash", s.Id, Math.Min(1, worst / 25)); foreach (var p in Aboard(s)) if (worst > 9) { Hurt(p, "torso", (worst - 9) * 2.2, "a crash"); Hurt(p, "head", (worst - 9) * 1.2, "a crash"); } if (s.Hull <= 0) Destroy(s, $"flew into the {what} of {b.Name} at {worst:0} m/s", true); }
    }
}
