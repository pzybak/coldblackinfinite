namespace ColdBlack.Sim;

/// <summary>The follow autopilot (mode 6): keeps loose formation on another ship, <see cref="Ship.Follow"/> (a convoy's leader, whoever's she is, or a syndicate mate's ship).
/// Out of supercruise it flies to its place beside her and matches her; when she goes into supercruise it follows her in and rides in formation in her bubble, dropping out when she does. When her jump autopilot starts it hands over to the jump autopilot.</summary>
public partial class World
{
    /// <summary>Where a ship keeps station on the one she follows, in that ship's axes: abreast on alternate sides, a little above and behind, by her place in the convoy.</summary>
    static D3 Station(int slot, double gap) { int r = Math.Max(1, (slot + 1) / 2); return new D3((slot % 2 == 1 ? 1 : -1) * r * gap, r * gap * 0.15, r * gap * 0.6); }
    public const double FollowGap = 120, CruiseGap = 900;

    void FollowPilot(Ship s, double dt)
    {
        void Turn(Quat to) { var e = (s.Rot.Inv() * to).ToVec() * 1.5; s.Rates = new(Math.Clamp(e.X / 0.9, -1, 1), Math.Clamp(e.Y / 0.55, -1, 1), Math.Clamp(e.Z / 1.5, -1, 1)); }
        void Stop(string why) { s.Autopilot = 0; s.Throttle = 0; s.ApNote = ""; Say(s, "Autopilot: " + why); }
        var l = Ship_(s.Follow); if (l == null || l == s || l.Destroyed) { Stop("nobody to follow"); return; }
        var up = s.Rot * D3.Up; if (l.SysId != s.SysId || l.Jumping == 2) { s.ApNote = $"Waiting: {l.Name} is in another system"; if (s.Super == Sc.On) ToggleSuper(s); return; }
        if (ConvoyOf(s) is { } cv && LeadOf(cv) == l && (l.Jumping == 1 || l.Autopilot == 5) && s.JumpDest != "") { SetAutopilot(s, 5); Say(s, $"Autopilot: {l.Name} is making for the jump. Following the jump course"); return; }
        if (l.Dock != DockState.Free || l.Landed) { s.ApNote = $"Holding: {l.Name} is {(l.Landed ? "on the ground" : "docked")}"; if (s.Super == Sc.On) ToggleSuper(s); return; }
        int slot = Math.Max(1, SlotOf(s)); var lp = Ships.IndexOf(l) < Ships.IndexOf(s) ? l.Pos - l.Vel * Dt : l.Pos; /* she has moved this tick already: back to the same moment, or the whole orbit's pace of a tick (hundreds of metres) is an error */ var goal = lp + l.Rot * Station(slot, FollowGap); var to = goal - s.Pos; double dist = to.Length;
        if (l.Super == Sc.On)
        {
            if (s.Super == Sc.On) { Turn(l.Rot); s.Throttle = l.Throttle; s.ApNote = $"In formation on {l.Name}, supercruise"; return; }   /* riding in her bubble: see Tether */
            if (s.Super == Sc.Charging) { Turn(l.Rot); s.ApNote = "Supercruise charging"; return; }
            if (Lock(s, 1.3) is { } lk) { var n = Nearest(s.Pos, 5200); _apVel = (n != null && GroundOf(n) < 0 ? (s.Pos - SiteNow[n.Id].pos).Norm() : (l.Rot * D3.Forward)) * s.H.Cap; Turn(l.Rot); s.ApNote = $"Clearing mass lock: {lk.name}"; return; }
            Turn(l.Rot); double off = DMath.Acos(Math.Clamp((s.Rot * D3.Forward).Dot(l.Rot * D3.Forward), -1, 1)); s.ApNote = $"Following {l.Name} into supercruise"; if (off < 0.15 && s.ScReady) ToggleSuper(s); return;
        }
        if (s.Super == Sc.On) { Turn(Quat.Look(to, up)); if (dist < 30000) { ToggleSuper(s); s.Vel = l.Vel; s.RefVel = l.RefVel; } else s.Throttle = dist > 2e6 ? 1 : 0.1; s.ApNote = $"Supercruise to {l.Name}"; return; }
        if (s.Super == Sc.Charging) { Turn(Quat.Look(to, up)); s.ApNote = "Supercruise charging"; return; }
        if (dist > 60000)
        {
            if (Lock(s, 1.3) is { } lk) { var n = Nearest(s.Pos, 5200); _apVel = (n != null && GroundOf(n) < 0 ? (s.Pos - SiteNow[n.Id].pos).Norm() : to.Norm()) * s.H.Cap; s.ApNote = $"Clearing mass lock: {lk.name}"; return; }
            Turn(Quat.Look(to, up)); double off = DMath.Acos(Math.Clamp((s.Rot * D3.Forward).Dot(to.Norm()), -1, 1)); s.ApNote = $"Aligning on {l.Name}"; if (off < 0.1) { if (s.ScReady) ToggleSuper(s); else Stop("supercruise drive unavailable"); } return;
        }
        double v = Math.Min(s.H.Cap, Math.Sqrt(2 * 4 * Math.Max(0, dist - 2))); _apVel = l.Vel - s.RefVel + (dist > 1 ? to / dist * v : D3.Zero);
        Turn(dist > 3000 ? Quat.Look(to, up) : l.Rot); s.ApNote = dist < FollowGap * 2 ? $"In formation on {l.Name}" : $"Closing on {l.Name}, {(dist > 2000 ? $"{dist / 1000:0.0} km" : $"{dist:0} m")}";
    }
    /// <summary>After everything has moved: a ship following another in supercruise rides in formation in her bubble, so she is never lost or overtaken however the other turns.</summary>
    void Tether()
    {
        foreach (var s in Ships)
        {
            if (s.Autopilot != 6 || s.Super != Sc.On || s.Destroyed || Ship_(s.Follow) is not { Super: Sc.On } l || l.SysId != s.SysId || !Ticking(s.SysId)) continue;
            s.Pos = l.Pos + l.Rot * Station(Math.Max(1, SlotOf(s)), CruiseGap); s.Rot = l.Rot; s.AngVel = D3.Zero; s.ScSpeed = l.ScSpeed; s.Vel = l.Vel; s.RefVel = l.RefVel; _grav.Remove(s.Id);
        }
    }
}
