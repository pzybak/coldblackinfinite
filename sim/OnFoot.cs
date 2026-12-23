namespace ColdBlack.Sim;

/// <summary>On foot on a body's ground: feet on the Terrain heights, the slope a person can climb, the ladder up to a landed ship's airlock, and moving between the ground's frame and a landed ship's.
/// Near a landed ship (within ShipReach of her outline) people are in her frame, so her doors, hull and fittings work as they do in space; further out they are in a ground frame.</summary>
public partial class World
{
    /// <summary>Steepest ground a person can walk up, degrees.</summary>
    public const double WalkSlope = 35;
    /// <summary>People within this of a ship's outline (m) are measured in her frame; they go back to the ground's frame beyond GroundReach.</summary>
    public const double ShipReach = 6, GroundReach = 8;

    /// <summary>Takes back the part of a step that goes up ground steeper than WalkSlope.</summary>
    D3 Steep(Player p, D3 mv)
    {
        var run = new D3(mv.X, 0, mv.Z); if (run.Length < 1e-6) return mv; mv = RoundRocks(p, mv, run); run = new(mv.X, 0, mv.Z); double l = run.Length; if (l < 1e-6) return mv; double f0 = Floor(p.Frame, p.Pos, false), f1 = Floor(p.Frame, p.Pos + run, false);
        if (f1 - f0 <= l * DMath.Tan(WalkSlope * Math.PI / 180) || f1 < p.Pos.Y - 0.05) return mv; p.Vel = new(0, p.Vel.Y, 0); return new(0, mv.Y, 0);
    }
    /// <summary>The highest rock a person can step onto without jumping, m, and how near its side they can stand.</summary>
    public const double StepUp = 0.35, RockGap = 0.3;
    /// <summary>A step against a boulder too high to step onto goes round it instead.</summary>
    D3 RoundRocks(Player p, D3 mv, D3 run)
    {
        if (RockBy(p, p.Pos + run + run.Norm() * RockGap) is not { } m) return mv; var to = new D3(m.X - p.Pos.X, 0, m.Z - p.Pos.Z); if (to.Length < 1e-3) return mv; to = to.Norm(); double into = run.Dot(to); if (into <= 0) return mv;
        var side = run - to * into; double v = Math.Max(0, p.Vel.Dot(to)); p.Vel -= to * v; if (side.Length > 1e-6 && RockBy(p, p.Pos + side + side.Norm() * RockGap * 0.5) == null) return new(side.X, mv.Y, side.Z); p.Vel = new(0, p.Vel.Y, 0); return new(0, mv.Y, 0);
    }
    /// <summary>The middle, in somebody's frame, of a rock at a point there that stands more than a step over their feet. Null if there is none.</summary>
    D3? RockBy(Player p, D3 l)
    {
        if (PlaceRockBy(p, l) is { } pr) return pr; int i = GroundBody(p.Frame); if (i < 0) return null; var (fp, _, fr, _) = FramePose(p.Frame); var b = Sys.Bodies[i]; var rot = BodyRot(i, BodyAt); var w = rot.Inv() * (fp + fr * l - BodyNow[i]);
        if (b.Land.RockAt(w.Norm()) is not { } k || k.top + b.R - w.Length < StepUp) return null; return fr.Inv() * (BodyNow[i] + rot * (k.rock.N * (b.R + k.rock.Ground)) - fp);
    }
    /// <summary>Feet on the ground: never below it, landing hurts as on a deck, and walking down a slope follows it rather than leaving it at every step.</summary>
    void Underfoot(Player p, double vu)
    {
        double fl = Floor(p.Frame, p.Pos); if (!double.IsFinite(fl)) return;
        if (p.Pos.Y <= fl) { double v = -p.Vel.Y; if (v > 8) { Hurt(p, "legl", (v - 8) * 9, "a fall"); Hurt(p, "legr", (v - 8) * 9, "a fall"); } p.Pos = p.Pos.With(1, fl); if (p.Vel.Y < 0) p.Vel = p.Vel.With(1, 0); p.Grounded = 6; }
        else if (p.Grounded > 0 && vu <= 0.01 && p.Pos.Y - fl < 0.3) { p.Pos = p.Pos.With(1, fl); p.Vel = p.Vel.With(1, 0); p.Grounded = 6; }
    }
    /// <summary>The ladder that hangs from a landed ship's outer airlock sill: somebody under the door and facing it climbs while walking at it, climbs down while backing off, and otherwise hangs on. Their speed up it, or null when they are not on it.</summary>
    double? Ladder(Player p, MoveInput i)
    {
        if (Ship_(p.Frame) is not { Landed: true } s) return null; var d = s.Def.Doors[s.Def.LockOut].Box; int ax = d.Size.X < d.Size.Z ? 0 : 2, other = 2 - ax; double side = Math.Sign(d.Center[ax]);
        double out_ = (p.Pos[ax] - d.Center[ax]) * side; bool along = Math.Abs(p.Pos[other] - d.Center[other]) < d.Size[other] / 2 + 0.25, facing = (p.Rot * D3.Forward)[ax] * side < -0.5;
        if (!along || !facing || out_ <= 0 || out_ > 1.1 || p.Pos.Y >= d.Min.Y + 0.05 || i.Z >= -0.3 && p.Pos.Y - Floor(p.Frame, p.Pos) < 0.05) return null; return i.Z < -0.3 ? 1.4 : i.Z > 0.3 ? -1.4 : 0;
    }
    /// <summary>Where the ladder under a landed ship's outer airlock door hangs, in her axes: its foot and top. For drawing.</summary>
    public static (D3 top, D3 outward) LadderAt(Ship s) { var d = s.Def.Doors[s.Def.LockOut].Box; int ax = d.Size.X < d.Size.Z ? 0 : 2; var n = D3.Zero.With(ax, Math.Sign(d.Center[ax])); return (new D3(d.Center.X, d.Min.Y, d.Center.Z) + n * (d.Size[ax] / 2 + 0.05), n); }
    /// <summary>How far a point (world) is outside a ship's outline.</summary>
    static double EnvGap(Ship s, D3 wp) { var l = s.Rot.Inv() * (wp - s.Pos); return (l - s.Def.Envelope.Closest(l)).Length; }
    /// <summary>Moves people between a ground frame and the frame of a landed ship (one flying low is left alone: her frame has no weight outside her). True when it has dealt with them, so nothing else moves them to another frame.</summary>
    bool GroundFrames(Player p)
    {
        if (IsGround(p.Frame))
        {
            var (fp, _, fr, _) = FramePose(p.Frame); var wp = fp + fr * (p.Pos + p.Up * (p.Walking ? 0.9 : 0)); if (IntoOutpost(p, wp)) return true;
            foreach (var s in Ships) if (s.Landed && !s.Destroyed && (s.Pos - wp).LengthSq < 90 * 90 && EnvGap(s, wp) < ShipReach) { Carry(p, s.Id); return true; }
            if ((long)Math.Round(Now / Dt) % 30 == 13 && CityFrame(p.Frame, p.Pos) is { } cf) { if (cf != p.Frame) Carry(p, cf); return true; }   /* in a city: in the frame of the district, along its streets */
            if ((long)Math.Round(Now / Dt) % 30 == 7 && Spot(p.Frame) is { } pg) { var inv = BodyRot(pg.Body, BodyAt).Inv(); var n = inv * (wp - BodyNow[pg.Body]).Norm(); foreach (var pl in PlacesNear(pg.Body, n, 400)) { if ((pl.N - n).Length * Sys.Bodies[pg.Body].R > ReachOf(pl)) continue; if (pl.Id != p.Frame) Carry(p, pl.Id); return true; } }   /* near a place, in its frame, so its seams and machines are there to use */
            if (new D3(p.Pos.X, 0, p.Pos.Z).Length > 1500 && Spot(p.Frame) is { } g && CityFrame(p.Frame, p.Pos) == null) { var inv = BodyRot(g.Body, BodyAt).Inv(); Carry(p, InSystem(GroundId(g.Body, inv * (wp - BodyNow[g.Body]), inv * (fr * D3.Forward)), Sys.Id)); }   /* a fresh frame where they are, so numbers stay small */
            return true;
        }
        if (Ship_(p.Frame) is { Landed: true } ls) { var (fp, _, fr, _) = FramePose(p.Frame); if (EnvGap(ls, fp + fr * (p.Pos + p.Up * (p.Walking ? 0.9 : 0))) > GroundReach) Carry(p, ls.LandedAt); return true; }
        return false;
    }
    /// <summary>Puts somebody in another frame where they are, moving as they were. Somebody walking stays on their feet, upright in the new frame, looking the same way.</summary>
    public void Carry(Player p, string to)
    {
        if (to == p.Frame || to == "") return; var (fp, fv, fr, fa) = FramePose(p.Frame); var (np, nv, nr, na) = FramePose(to); var inv = nr.Inv(); var wp = fp + fr * p.Pos; var wv = fv + fr * (p.Vel + fa.Cross(p.Pos));
        if (p.Walking && !p.Up.Equals(D3.Up)) { p.Pos += p.Up * 0.9; wp += fr * (p.Up * 0.9); p.Rot = p.View; p.Pitch = 0; p.Walking = false; }
        var look = inv * (fr * (p.View * D3.Forward)); p.Pos = inv * (wp - np); p.Vel = inv * (wv - nv) - na.Cross(p.Pos); p.Frame = to;
        if (p.Walking) { var flat = new D3(look.X, 0, look.Z); if (flat.Length < 0.05) flat = inv * (fr * (p.Rot * D3.Forward)) with { Y = 0 }; p.Rot = Quat.Look(flat, D3.Up); p.Pitch = DMath.Asin(Math.Clamp(look.Y, -0.99, 0.99)); p.Up = D3.Up; }
        else p.Rot = (inv * fr * p.Rot).Norm();
    }
}
