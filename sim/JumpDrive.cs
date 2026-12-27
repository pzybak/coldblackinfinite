namespace ColdBlack.Sim;

public partial class Ship
{
    /// <summary>The star system she is in: her position is measured from its star.</summary>
    public string SysId = StarSystem.Home;
    /// <summary>The star the pilot has laid a course for on the galaxy chart, at the end of however many jumps; empty for none.</summary>
    public string JumpDest = "";
    /// <summary>The jump drive: 0 idle, 1 charging, 2 between the stars; seconds into that; and the star this jump goes to.</summary>
    public int Jumping; public double JumpT; public string JumpHop = "";
    /// <summary>How the navigation computer plans her jump course: false for the least fuel, true for the fewest jumps.</summary>
    public bool JumpFewest;
    /// <summary>The stars her navigation computer has logged arriving at, oldest first: the chart marks them as visited.</summary>
    public List<string> Been = new();
}

/// <summary>The jump drive: the only way between the stars. It charges for <see cref="JumpDrive.Charge"/> seconds, only clear of every planet's and moon's gravity well, then takes the ship to the next star on her course for fuel set by her mass and the distance (<see cref="JumpDrive"/>).
/// She comes out close by the other system's star, on the side facing the star she left, and supercruises out to its worlds from there.</summary>
public partial class World
{
    /// <summary>The jumps from where a ship is to her course's end, worked out for her mass now; null when there is no course or no way.</summary>
    /// A long course is planned only as far as its next waypoint (<see cref="NextStop"/>): the legs are that stretch's.
    public List<JumpDrive.Leg>? RouteOf(Ship s)
    {
        if (s.JumpDest == "") return null; if (ConvoyOf(s) is { } cv) return ConvoyRoute(cv, s); var to = NextStop(s);
        if (Stars.Get(s.SysId) is { } a && Stars.Get(to) is { } b && a.To(b) > RoutePlan.SimMost) return null;   /* never a search across the galaxy in a tick */
        return JumpDrive.Route(Stars, s.SysId, to, JumpDrive.Mass(s), s.JumpFewest, s.Drive, s.FuelMax, s.Fuel, s.JumpBurn);
    }
    /// <summary>The planet or moon pulling hardest on her, if that pull is over <see cref="JumpDrive.Well"/>: she is still in its gravity well. Needs her system entered.</summary>
    public (string name, double pull, int body)? InWell(Ship s, D3[]? at = null)
    {
        at ??= BodyNow; (string, double, int)? worst = null; for (int i = 0; i < Sys.Bodies.Count; i++) { var b = Sys.Bodies[i]; if (b.Kind == BodyKind.Star) continue; double g = b.Mu / Math.Max(1, (at[i] - s.Pos).LengthSq); if (g > JumpDrive.Well && (worst == null || g > worst.Value.Item2)) worst = (b.Name, g, i); }
        return worst;
    }
    /// <summary>Why the drive cannot jump to the next star on her course now, or null if it can.</summary>
    public string? CantJump(Ship s)
    {
        if (s.JumpDest == "") return "No course laid in. Choose a star on the galaxy chart"; if (s.JumpDest == s.SysId) return "Already in that system";
        var legs = RouteOf(s); string there = Stars.Get(s.JumpDest)?.Name ?? "That star";
        if (legs == null || legs.Count == 0) return Stars.Get(s.SysId) is { } h && Stars.Get(NextStop(s)) is { } nx && h.To(nx) <= RoutePlan.SimMost && JumpDrive.Route(Stars, s.SysId, nx.Id, JumpDrive.Mass(s), s.JumpFewest, s.Drive) is { Count: > 0 } ? $"No way to {there} on the fuel aboard and what is sold on the way" : $"{there} is beyond reach at {JumpDrive.Mass(s):0} t";
        if (legs[0].Refuel && s.Fuel < s.FuelMax - JumpDrive.FuelStep) return $"Fill the tanks here first: the stars ahead sell no fuel for {legs.TakeWhile((l, i) => i == 0 || !l.Refuel).Sum(l => l.Ly):0} ly";
        if (s.Dock != DockState.Free) return "Not while docked"; if (s.Landed) return "Not on the ground"; if (!s.D("drive").Powered) return "The drive has no power";
        if (s.Fuel < legs[0].Fuel + 0.5) return $"Not enough fuel: {legs[0].Fuel:0} needed for {legs[0].Ly:0.0} ly";
        if (InWell(s) is { } w) return $"Inside the gravity well of {w.name}: {w.pull:0.000} m/s², less than {JumpDrive.Well} needed"; return null;
    }
    /// <summary>The pilot's jump switch: starts the drive charging for the next star on her course, or stops it.</summary>
    public void ToggleJump(Ship s)
    {
        if (Mirror || s.Jumping == 2) return; if (s.Jumping == 1) { s.Jumping = 0; s.JumpT = 0; Say(s, "Jump cancelled"); return; }
        if (CantJump(s) is { } why) { Say(s, "Jump drive: " + why); return; } var leg = RouteOf(s)![0]; s.ChargeRate = s.ChargeRateNow(out _); s.Jumping = 1; s.JumpT = 0; s.JumpHop = leg.To.Id; Say(s, $"Jump drive charging for {leg.To.Name}, {leg.Ly:0.0} ly, {leg.Fuel:0} fuel{(s.ChargeRate != 1 ? $", {JumpDrive.Charge / s.ChargeRate:0.0} s" : "")}");
    }
    /// <summary>A tick of the drive. True while she is between the stars: nothing else moves her then.</summary>
    bool JumpStep(Ship s, double dt)
    {
        s.JumpT += s.Jumping == 1 ? dt * s.ChargeRate : dt; if (Mirror) return s.Jumping == 2;   /* the charge counts in nominal seconds, at the rate fixed when it began (sim/Engineer.cs) */
        if (s.Jumping == 1)
        {
            if (CantJump(s) is { } why) { s.Jumping = 0; s.JumpT = 0; Say(s, "Jump aborted: " + why); return false; } if (s.JumpT < JumpDrive.Charge) return false;
            if (ConvoyOf(s) is { Ships.Count: > 1 }) { s.JumpT = JumpDrive.Charge; return false; }   /* charged: the convoy jumps together (ConvoyStep) */
            Leap(s, 0); return true;
        }
        if (s.JumpT < JumpDrive.Transit) return true;
        s.Jumping = 0; s.JumpT = 0; Event("jump", s.Id, 0); Say(s, $"Arrived in the {Sys.Name} system. {(s.JumpDest == s.SysId ? "Course complete" : JumpsLeft(s) is var (jl, ab) ? $"{(ab ? "About " : "")}{jl} jump{(jl == 1 ? "" : "s")} to go" : "")}"); _arrived.Add(s);   /* only a real jump: the console's star does not roll for finds (sim/Finds.cs, at the end of the tick) */ if (s.JumpDest == s.SysId) { s.SetJump(""); CourseOn(s); } return false;
    }
    /// <summary>The moment of the jump, the drive charged: the fuel burned and the ship gone to the next star, in her place in a convoy's formation.</summary>
    void Leap(Ship s, int slot, JumpDrive.Leg? leg = null)
    {
        leg ??= RouteOf(s)![0]; s.Fuel = Math.Max(0, s.Fuel - leg.Fuel); s.Jumping = 2; s.JumpT = 0; s.JumpHop = leg.To.Id; s.Super = Sc.Off; s.ScCharge = s.ScSpeed = 0; s.Target = ""; s.Cleared = false; s.Queued = ""; Event("jump", s.Id, 1);
        s.Note(Now, $"Jumped from {StarOf(s.SysId).Name} to {leg.To.Name}, {leg.Ly:0.0} ly, {leg.Fuel:0} fuel"); s.Jumped(Now); Out(s, StarOf(s.SysId), leg.To, slot);
    }
    /// <summary>Takes a ship to another system: <see cref="JumpDrive.ArriveOut"/> of its star's radii out from it, on the side facing the star she left, clear of every planet's well, on a circular orbit round the star and facing it.</summary>
    void Out(Ship s, Star from, Star to, int slot = 0)
    {
        s.SysId = to.Id; if (!s.Been.Contains(to.Id)) s.Been.Add(to.Id); _grav.Remove(s.Id); Enter(to.Id); var pos = Sys.Positions(Now); var sun = Sys.Bodies[0];
        var dir = (from.Ly - to.Ly).Norm(); if (dir.LengthSq < 0.5) dir = D3.Right; dir = (dir + new D3(0, 0.08, 0)).Norm(); s.Pos = dir * sun.R * (Sys.Hole ? Hole.Arrive : JumpDrive.ArriveOut);   /* the black hole: further out, by its horizon's radius (sim/Hole.cs) */
        for (int k = 0; k < 40 && InWell(s, pos) != null; k++) s.Pos *= 1.15;   /* a world close in to its star: out past its well */
        var t = dir.Cross(D3.Up).Norm(); s.Pos += Formation(slot, t, t.Cross(dir).Norm(), dir); s.Vel = s.RefVel = t * (Sys.Hole ? Hole.Orbit(s.Pos.Length) : Math.Sqrt(sun.Mu / s.Pos.Length)); s.Rot = Quat.Look(-s.Pos, D3.Up); s.AngVel = D3.Zero; s.Throttle = 0; s.Strafe = s.Rates = D3.Zero; Arrived(s);
    }

    /// <summary>The autopilot's jump: out of the gravity well in supercruise, the drive charged, the jump made; again at each star until the course's end.</summary>
    void JumpPilot(Ship s, double dt)
    {
        void Turn(Quat to) { var e = (s.Rot.Inv() * to).ToVec() * 1.5; s.Rates = new(Math.Clamp(e.X / 0.9, -1, 1), Math.Clamp(e.Y / 0.55, -1, 1), Math.Clamp(e.Z / 1.5, -1, 1)); }
        void Stop(string why) { s.Autopilot = 0; s.Throttle = 0; s.ApNote = ""; Say(s, "Autopilot: " + why); }
        if (s.Jumping == 2) { s.ApNote = "Between the stars"; return; } if (ConvoyOf(s) is { } cv && LeadOf(cv) is { } lead && lead != s) s.SetJump(lead.JumpDest);   /* the convoy's course is the leader's */
        if (s.JumpDest == "" && s.Jumping == 0 && s.Target != "" && ConvoyOf(s) == null) { SetAutopilot(s, Site(s.Target)?.Def == "station" ? 2 : 1); return; }   /* the last jump made, with somewhere to go in this system (CourseOn): on to it, and in to dock */
        if (s.JumpDest == "" || s.JumpDest == s.SysId) { Stop(s.JumpDest == "" && s.Jumping == 0 ? "course complete" : "already there"); return; }
        var legs = RouteOf(s); if (legs == null || legs.Count == 0) { Stop(CantJump(s) ?? $"{Stars.Get(s.JumpDest)?.Name ?? "that star"} is beyond reach"); return; }
        if (FillFirst(s, legs)) return;
        var aim = (legs[0].To.Ly - StarOf(s.SysId).Ly).Norm(); var up = s.Rot * D3.Up; var well = InWell(s);
        if (well == null)
        {
            Turn(Quat.Look(aim, up)); s.ApNote = s.Jumping == 1 ? s.JumpT >= JumpDrive.Charge && ConvoyOf(s) != null ? "Charged: waiting for the convoy" : "Jump drive charging" : "Clear of the wells";
            if (s.Super == Sc.On) s.Throttle = 0; if (s.Jumping == 0) { if (CantJump(s) is { } why) Stop(why); else ToggleJump(s); } return;
        }
        var dir = ((s.Pos - BodyNow[well.Value.body]).Norm() + aim * 0.3).Norm(); double off = DMath.Acos(Math.Clamp((s.Rot * D3.Forward).Dot(dir), -1, 1)); Turn(Quat.Look(dir, up));
        if (s.Super == Sc.On) { s.Throttle = off < 0.25 ? 1 : 0.05; s.ApNote = $"Climbing out of the gravity well of {well.Value.name}"; return; }
        if (s.Super == Sc.Charging) { s.ApNote = "Supercruise charging"; return; }
        if (Lock(s, 1.3) is { } lk)
        {
            var n = Nearest(s.Pos, 5200); var away = n != null && GroundOf(n) < 0 ? (s.Pos - SiteNow[n.Id].pos).Norm() : (s.Pos - BodyNow[Enumerable.Range(0, Sys.Bodies.Count).MinBy(i => (BodyNow[i] - s.Pos).Length - Sys.Bodies[i].R)]).Norm();
            _apVel = away * s.H.Cap; s.ApNote = $"Clearing mass lock: {lk.name}"; return;
        }
        s.ApNote = "Aligning"; if (off < 0.1) { if (s.ScReady) ToggleSuper(s); else Stop("supercruise drive unavailable"); }
    }

    /// <summary>The console's "star": the ship at once where a jump to that star would bring her, without the fuel or the wait.</summary>
    string StarCheat(Ship s, string id)
    {
        var to = Stars.Find(id, StarOf(s.SysId).Ly, 1).FirstOrDefault(); if (to == null) return "star ID or NAME, such as: " + string.Join(", ", Stars.Near(StarOf(s.SysId), 8).Take(6).Select(x => $"{x.s.Id} {x.s.Name}"));
        if (to.Id == s.SysId) return "Already there"; if (s.Dock != DockState.Free) { s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; } s.Landed = false; s.Jumping = 0; s.JumpT = 0; Out(s, StarOf(s.SysId), to); return $"In the {to.Name} system";
    }
}
