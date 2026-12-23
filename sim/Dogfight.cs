namespace ColdBlack.Sim;

/// <summary>What a computer pilot is doing, how well she does it, and when she gives up. Saved with her ship, so a fight loaded from a save goes on the same.</summary>
public class Brain
{
    /// <summary>Her manoeuvre (<see cref="Moves"/>) and seconds in it; how good she is, 0 to 1 (aim, how hard she turns, how soon she breaks off a run); the hull she runs at; how long her attack runs last; seconds in supercruise on the way out.</summary>
    public int Mode; public double T, Skill = 0.5, Nerve = 40, Run = 10, Cruise;
    /// <summary>A direction kept through a manoeuvre (a heading away, a point to fly to), her aim's wander, the next jink and when.</summary>
    public D3 Off, Err, Jink; public double JinkAt, ErrAt;
    /// <summary>Seconds left of the burst she is firing (below zero: of the pause after it), and how long that pause is.</summary>
    public double Burst, Gap;
    /// <summary>The triggers she pulls this tick: the fixed guns and the rockets.</summary>
    public bool Fire, Alt;
    public Rng R;
}
/// <summary>A computer pilot's manoeuvres: closing, an attack run, extending away to turn and come again, jinking under fire, running (into supercruise and gone), holding off a ship she has hailed, leaving in peace, flying to a point, and drifting with nothing to do.</summary>
public static class Moves { public const int Close = 0, Run = 1, Extend = 2, Evade = 3, Flee = 4, Hold = 5, Leave = 6, Go = 7, Idle = 8; }

/// <summary>The dogfighting pilot: flies a ship with the same controls a person has (stick, throttle, strafe, flight assist on), so the real flight model, thrusts and turn rates bind her as they do a player.
/// Cheap enough for many: a handful of vector sums a tick, no searches. Every random choice is from her own <see cref="Brain.R"/>, so it is the same on every run and after a load.</summary>
public partial class World
{
    /// <summary>Under this many metres an attack run breaks away, for the best pilot; worse ones come closer.</summary>
    public const double BreakAt = 240;
    /// <summary>One tick of a computer pilot, at the end of the tick with the guns: sets her controls and her triggers for the next.</summary>
    void Dogfight(Ship s)
    {
        var a = s.Ai!; a.T += Dt; a.Fire = a.Alt = false; s.Turret = 0;
        if (s.Dock != DockState.Free || s.Landed || s.Jumping > 0 || !s.D("flight").Powered) return; s.Autopilot = 0; s.CpuControl = false; s.Assist = true;
        var foe = Ship_(s.Foe); if (foe != null && (foe.Destroyed || foe.SysId != s.SysId)) foe = null;
        if (a.Mode is Moves.Flee or Moves.Leave) { Away(s, a, foe); return; }
        if (s.Super == Sc.Charging) { s.Super = Sc.Off; s.ScCharge = 0; } else if (s.Super == Sc.On) { ToggleSuper(s); return; }
        if (a.Mode == Moves.Go) { var to0 = a.Off - s.Pos; double d0 = to0.Length; Steer(s, d0 > 1 ? to0 / d0 : s.Rot * D3.Forward); Go(s, (d0 > 1 ? to0 / d0 : D3.Zero) * Math.Min(s.H.Cap, d0 * 0.2) + (foe?.Vel ?? s.RefVel) - s.RefVel); return; }
        if (foe == null || !Hittable(foe)) { Go(s, D3.Zero); s.Rates = D3.Zero; return; }
        var to = foe.Pos - s.Pos; double d = Math.Max(1, to.Length); var dir = to / d; var fv = foe.Vel - s.RefVel;
        if (s.Hull < a.Nerve && a.Mode != Moves.Hold) { a.Mode = Moves.Flee; a.T = 0; a.Off = (-dir + dir.Perp().Norm() * a.R.Range(-0.5, 0.5)).Norm(); s.Stance = Stances.Running; return; }
        var w = Primary(s); double speed = w?.Speed ?? 1200, range = w?.Range ?? 2000; var lead = speed > 0 ? Lead(s.Pos, s.Vel, foe, speed) : dir;
        if (Now >= a.ErrAt) { a.ErrAt = Now + a.R.Range(0.6, 1.4); var p = dir.Perp().Norm(); var q = dir.Cross(p); double ang = a.R.Range(0, Math.Tau), m = (1 - a.Skill) * 0.035 * a.R.Unit(); a.Err = (p * DMath.Cos(ang) + q * DMath.Sin(ang)) * m; }
        var aim = (lead + a.Err).Norm(); var nose = s.Rot * D3.Forward; double off = DMath.Acos(Math.Clamp(nose.Dot(lead), -1, 1)), tol = 0.012 + (1 - a.Skill) * 0.035 + DMath.Atan2(7, d);
        bool hit = Now - s.HitAt < 0.25 && s.HitBy != ""; a.Burst -= Dt; if (a.Burst < -a.Gap) { a.Burst = a.R.Range(1.2, 2.2); a.Gap = a.R.Range(0.6, 1.4) * (1.6 - a.Skill); } bool burst = a.Burst > 0;   /* guns fire in bursts, a worse pilot pausing longer between them */
        switch (a.Mode)
        {
            case Moves.Hold:
                {
                    if (a.Off.LengthSq < 1) { var p = dir.Perp().Norm(); var q = dir.Cross(p); double ang = a.R.Range(0, Math.Tau); a.Off = (-dir * 0.8 + (p * DMath.Cos(ang) + q * DMath.Sin(ang)) * 0.6).Norm() * a.R.Range(1200, 1800); }
                    var goal = foe.Pos + a.Off - s.Pos; Steer(s, dir); Go(s, fv + (goal * 0.2).ClampLen(120)); return;
                }
            case Moves.Idle: Go(s, fv); Steer(s, dir); return;
            case Moves.Close:
                Steer(s, d > range ? dir : aim); Go(s, fv + dir * Math.Min(s.H.Cap, 60 + d * 0.06)); if (d < range * 0.9) Switch(a, Moves.Run); break;
            case Moves.Run:
                {
                    Steer(s, aim, 0.7 + 0.5 * a.Skill); Go(s, fv + dir * Math.Clamp((d - 250) * 0.12, 15, 110));
                    if (d < range && off < tol && burst) a.Fire = true; if (d is > 300 and < 1700 && off < tol * 1.5 && a.R.Unit() < 0.02) a.Alt = true;
                    if (d < BreakAt + 120 * (1 - a.Skill) || a.T > a.Run) { var p = dir.Perp().Norm(); var q = dir.Cross(p); double ang = a.R.Range(0, Math.Tau); Switch(a, Moves.Extend); a.Off = (-dir * 0.5 + (p * DMath.Cos(ang) + q * DMath.Sin(ang))).Norm(); }
                    else if (d > range * 1.15) Switch(a, Moves.Close);
                    else if (hit && a.T > 1.2 && a.R.Unit() < 0.01 + 0.025 * a.Skill) Evade(a, dir);
                    break;
                }
            case Moves.Extend:
                Steer(s, a.Off); Go(s, a.Off * s.H.Cap); if (d > 1300 + 600 * a.Skill || a.T > 7) { Switch(a, Moves.Run); a.Run = a.R.Range(7, 13); } break;
            case Moves.Evade:
                {
                    if (Now >= a.JinkAt) { a.JinkAt = Now + a.R.Range(0.4, 0.8); var p = dir.Perp().Norm(); var q = dir.Cross(p); double ang = a.R.Range(0, Math.Tau); a.Jink = p * DMath.Cos(ang) + q * DMath.Sin(ang); }
                    Steer(s, (aim + a.Jink * 0.6).Norm()); Go(s, fv + a.Jink * s.H.Cap * 0.7 + dir * 30); if (off < tol && burst) a.Fire = true; if (a.T > 2.4) Switch(a, Moves.Run); break;
                }
        }
        s.Lock = foe.Id; s.Turret = burst ? 1 : 0;   /* the turret works whatever she is flying */
    }
    static void Switch(Brain a, int mode) { a.Mode = mode; a.T = 0; }
    static void Evade(Brain a, D3 dir) { Switch(a, Moves.Evade); a.JinkAt = 0; }
    /// <summary>The gun she aims by: the first fixed gun that is not a rocket pod, else the rocket pod; null with no fixed gun.</summary>
    static WeaponDef? Primary(Ship s) { WeaponDef? best = null; for (int i = 0; i < s.Guns.Length; i++) if (s.Gun(i) is { Turret: false } w) { if (w.Kind != "rocket") return w; best ??= w; } return best; }
    /// <summary>Running or leaving: away from the foe (or the way chosen), the drive into supercruise once she is clear of anything that locks it, and gone a couple of seconds after.</summary>
    void Away(Ship s, Brain a, Ship? foe)
    {
        if (a.Off.LengthSq < 0.5) a.Off = foe != null ? (s.Pos - foe.Pos).Norm() : s.Rot * D3.Forward; var f = s.Rot * D3.Forward;
        if (s.Super == Sc.On) { a.Cruise += Dt; s.Throttle = 1; Steer(s, a.Off); return; } if (s.Super == Sc.Charging) { Steer(s, a.Off); return; }
        if (a.Mode == Moves.Flee && foe != null && Now - s.HitAt < 1 && Now >= a.JinkAt) { a.JinkAt = Now + a.R.Range(0.5, 0.9); a.Jink = a.Off.Perp().Norm() * a.R.Range(-1, 1) + a.Off.Cross(a.Off.Perp().Norm()) * a.R.Range(-1, 1); }
        Steer(s, (a.Off + (a.Mode == Moves.Flee ? a.Jink * 0.3 : D3.Zero)).Norm()); Go(s, a.Off * s.H.Cap); s.Stance = a.Mode == Moves.Flee ? Stances.Running : Stances.Leaving;
        if (a.T > 1.2 && f.Dot(a.Off) > 0.8 && s.ScReady && Lock(s) == null) ToggleSuper(s);
        if (a.T > 25 && s.Super == Sc.Off && Lock(s) != null) a.Off = (a.Off + s.Rot * D3.Up * 0.5).Norm();   /* still locked by something: climb off it */
    }
    /// <summary>Turns the nose toward a direction as a pilot does: roll the target over the canopy and pull, with each axis turning as fast as it can and still stop on the mark.</summary>
    static void Steer(Ship s, D3 dir, double agility = 1)
    {
        var f = s.Rot * D3.Forward; double c = Math.Clamp(f.Dot(dir), -1, 1); var up = s.Rot * D3.Up;
        if (c < 0.97) { var side = dir - f * c; if (side.Length > 1e-4) { side = side.Norm(); up = side * c - f * Math.Sqrt(Math.Max(0, 1 - c * c)); } }   /* where the ship's up would be after a pure pull toward it */
        var e = (s.Rot.Inv() * Quat.Look(dir, up)).ToVec(); double k = 1.3 * agility;
        static double W(double e, double k, double max) => Math.Clamp(Math.Sign(e) * Math.Sqrt(2 * k * Math.Abs(e)), -max, max) / max;
        s.Rates = new(W(e.X, k, 0.9), W(e.Y, k * 0.6, 0.55), W(e.Z, k, 1.5));
    }
    /// <summary>Sets the throttle and the strafe so flight assist flies her at this velocity, against her own frame.</summary>
    static void Go(Ship s, D3 v) { var lv = s.Rot.Inv() * v; s.Throttle = Math.Clamp(-lv.Z / s.H.Cap, -1, 1); s.Strafe = new(Math.Clamp(lv.X / 45, -1, 1), Math.Clamp(lv.Y / 45, -1, 1), 0); }
}
