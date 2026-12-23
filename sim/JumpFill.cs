namespace ColdBlack.Sim;

public partial class Ship
{
    /// <summary>The jump autopilot's stop for fuel: 0 none, 1 flying in to dock at <see cref="Target"/>, 2 filled up and leaving, to take up the course again once clear of the station.</summary>
    public int JumpFill;
}

/// <summary>The jump autopilot fills the tanks where its course says to (<see cref="JumpDrive.Leg.Refuel"/>): it docks at the nearest station that will have her, buys fuel with her owner's credits as the pilot would at the desk, launches, and goes on with the course.</summary>
public partial class World
{
    /// <summary>Whether the jump autopilot must stop for fuel before this leg, and if so starts it: true when it has handed over to the docking autopilot (or stopped because it cannot).</summary>
    bool FillFirst(Ship s, List<JumpDrive.Leg> legs)
    {
        if (!legs[0].Refuel || s.Fuel >= s.FuelMax - JumpDrive.FuelStep || s.Dock != DockState.Free) return false;
        var p = Who(s.Owner); var st = Sys.Sites.Where(x => x.Def == "station" && x.Ground == "" && Barred(p, x) == null).MinBy(x => (SiteNow[x.Id].pos - s.Pos).LengthSq);
        if (st == null) { s.Autopilot = 0; s.Throttle = 0; s.ApNote = ""; Say(s, "Autopilot: the course fills up here, but no station here will have her"); return true; }
        s.Target = st.Id; s.Cleared = false; s.JumpFill = 1; SetAutopilot(s, 2); Say(s, $"Autopilot: filling the tanks at {st.Name} before the jump to {legs[0].To.Name}"); return true;
    }
    /// <summary>Once a tick in each running system, on the server: a ship docked for the jump autopilot buys her fuel and launches; once clear of the station she takes up the course again. A pilot who takes the controls in between ends it.</summary>
    void JumpFills()
    {
        if (Mirror) return;
        foreach (var s in Ships)
        {
            if (s.JumpFill == 0 || s.SysId != Sys.Id) continue;
            if (s.JumpFill == 1 && s.Dock == DockState.Free && s.Autopilot != 2) { s.JumpFill = 0; continue; }   /* the pilot took over, or docking was refused */
            if (s.JumpFill == 1 && s.Dock == DockState.Docked && !s.Venting)
            {
                var p = Who(s.Owner); var sid = s.DockedAt; if (p == null || Site(sid) == null) { s.JumpFill = 0; continue; }
                int fp = FuelAt(p, sid), u = Math.Min((int)Math.Ceiling(s.FuelMax - s.Fuel), s.Ferry != null ? int.MaxValue : p.Credits / Math.Max(1, fp));   /* a ferry's fuel was paid for when she was sent for */
                if (u > 0) { if (s.Ferry == null) { p.Credits -= u * fp; Event("cash", p.Id, 1); } s.Fuel = Math.Min(s.FuelMax, s.Fuel + u); } s.Air = s.AirMax; s.Water = s.WaterMax;
                if (s.Fuel < s.FuelMax - JumpDrive.FuelStep) { s.JumpFill = 0; s.Autopilot = 0; Say(s, $"Autopilot: not enough credits to fill the tanks at {Site(sid)!.Name}. The course is held"); continue; }
                Say(s, $"Autopilot: {u} fuel bought at {Site(sid)!.Name} for {u * fp:#,0} cr. Launching"); s.JumpFill = 2; Launch(s); continue;
            }
            if (s.JumpFill == 2 && s.Dock == DockState.Free) { s.JumpFill = 0; SetAutopilot(s, 5); }
        }
    }
}
