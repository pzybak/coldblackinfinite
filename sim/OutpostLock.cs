namespace ColdBlack.Sim;

/// <summary>An outpost's airlock: how full it is, which of its doors stands open, and which way it is cycling (+1 filling to open the inner door, -1 pumping out to open the outer one).</summary>
public class LockState { public double P = 1; public bool In = true, Out; public int Goal; }

public partial class StationState { /// <summary>The airlock onto the ground, for a station that has one.</summary>
    public LockState Lock = new(); }

public partial class StructureDef { /// <summary>For a station on the ground: the airlock room out onto it, and its inner and outer doors. -1 where there is none.</summary>
    public int OutLock = -1, OutIn = -1, OutOut = -1; }

/// <summary>Walking out of an outpost onto its moon and back. Inside the outpost people are in its frame; outside they are in the ground frame it stands in (the same axes),
/// where its walls, tanks and shut outer door stand in the way. Stepping through the open outer door changes frame; the lock cycles when somebody walks up to its outer door.</summary>
public partial class World
{
    /// <summary>Seconds to fill or empty the lock.</summary>
    public const double LockTime = 8;
    /// <summary>The station a frame is, if it has an airlock onto the ground.</summary>
    public LockState? LockOf(string frame) => Site(frame) is { Def: "station" } s && DefOf(s).OutLock >= 0 ? Econ.Stations.FirstOrDefault(x => x.Id == s.Id)?.Lock : null;
    /// <summary>The outpost that stands in a ground frame, if one does.</summary>
    SiteDef? OutpostIn(string ground) { if (ground == "" || ground[0] != '@') return null; foreach (var s in Sys.Sites) if (s.Ground == ground) return s; return null; }
    /// <summary>Whether one of a station's doors is an airlock door, and if so whether it is open.</summary>
    bool? LockDoor(string frame, int i) { var d = FrameDef(frame); if (d.OutLock < 0 || i != d.OutIn && i != d.OutOut || LockOf(frame) is not { } l) return null; return i == d.OutIn ? l.In : l.Out; }
    /// <summary>Somebody at an airlock door asks for it: the inner door means fill the lock and open it, the outer one means pump out and open that.</summary>
    void AskLock(string frame, int door) { if (LockOf(frame) is not { } l) return; int g = door == FrameDef(frame).OutIn ? 1 : -1; if ((g > 0 ? l.In : l.Out) || l.Goal == g) return; l.Goal = g; Event("pump", frame, 1); }
    /// <summary>What a station airlock's panel would do: +1 fill and open the inner door, -1 pump out and open the outer, null for nothing now. Panel 0 is inside the lock and goes whichever way the lock is not; panel 1, beside the inner door, only brings it back to the inside.</summary>
    int? LockGoal(string frame, int panel) { if (LockOf(frame) is not { } l || l.Goal != 0) return null; if (panel == 1) return l.In ? null : 1; return l.In || !l.Out && l.P >= 0.5 ? -1 : 1; }
    Aim LockPanel(Player p, string key, string frame, int panel)
    {
        var l = LockOf(frame)!; var g = LockGoal(frame, panel); string state = $"Airlock  {l.P * 100:0}% atm{(l.Goal < 0 ? ", pumping out" : l.Goal > 0 ? ", filling" : l.Out ? ", outer door open" : l.In ? ", inner door open" : "")}";
        return new(key, state, g is null ? "" : g < 0 ? "pump out and open the outer door" : "fill and open the inner door", 0, g < 0 && !SuitWorks(p) ? "vacuum outside: you have no suit on" : "");
    }
    /// <summary>Runs every outpost's airlock: one door shuts, the air goes in or out, the other door opens.</summary>
    void Locks(double dt)
    {
        foreach (var s in Sys.Sites)
        {
            if (s.Ground == "" || LockOf(s.Id) is not { } l) continue; var d = DefOf(s);
            if (l.Goal == 0 && !l.Out && AtOuter(s, d)) { l.Goal = -1; Event("pump", s.Id, 1); }   // somebody at the outer door
            if (l.Goal > 0) { l.Out = false; l.P = Math.Min(1, l.P + dt / LockTime); if (l.P >= 1) { l.In = true; l.Goal = 0; Event("door", s.Id, 1); } }
            else if (l.Goal < 0) { l.In = false; l.P = Math.Max(0, l.P - dt / LockTime); if (l.P <= 0) { l.Out = true; l.Goal = 0; Event("door", s.Id, 1); } }
        }
    }
    /// <summary>Whether somebody alive stands just outside an outpost's outer door.</summary>
    bool AtOuter(SiteDef s, StructureDef d) { var box = Box.Of(-1.2, 1.2, -0.5, 2.6, 0, 1.6); foreach (var p in People) if (!p.Dead && p.Frame == s.Ground && box.Has(Rel(d, p.Pos))) return true; return false; }
    /// <summary>A point in an outpost's axes measured from the middle of the outside of its outer door, with z pointing away from the building.</summary>
    static D3 Rel(StructureDef d, D3 l) { var b = d.Doors[d.OutOut].Box; return new D3(l.X - b.Center.X, l.Y - b.Min.Y, b.Min.Z - l.Z); }
    /// <summary>The air in an outpost frame where somebody stands, or null where it is the station's own: the lock's, or none outside its rooms.</summary>
    double? OutpostAir(Player p) { if (Site(p.Frame) is not { Def: "station" } s || DefOf(s).OutLock < 0) return null; var d = DefOf(s); int r = d.RoomAt(p.Pos + p.Up * 0.6); return r == d.OutLock ? LockOf(s.Id)!.P : r < 0 ? (GroundBody(s.Ground) is >= 0 and var gb && Air.Fit(Sys.Bodies[gb]) ? 1 : 0) : null; }   /* out of its rooms (in a gate) it is the outside air */
    /// <summary>Out through the open outer door: into the ground frame the outpost stands in. True when it moved them.</summary>
    bool OutOfOutpost(Player p)
    {
        if (Site(p.Frame) is not { Ground: not "" } s || DefOf(s) is not { OutLock: >= 0 } d || d.RoomAt(p.Pos + p.Up * 0.6) >= 0) return false; var r = Rel(d, p.Pos); if (r.Z < 0.3 || Math.Abs(r.X) > 3) return false; Carry(p, s.Ground); return true;
    }
    /// <summary>From the ground into an outpost, through its open outer door; and anybody on the ground near one is put in its frame's axes, so its walls are where they stand. True when it moved them.</summary>
    bool IntoOutpost(Player p, D3 wp)
    {
        foreach (var s in Sys.Sites)
        {
            if (s.Ground == "" || DefOf(s) is not { OutLock: >= 0 } d) continue; var (fp, _, fr, _) = FramePose(s.Id); var l = fr.Inv() * (wp - fp); if (l.With(1, 0).Length > 300) continue;
            if (p.Frame != s.Ground) { Carry(p, s.Ground); return true; }
            var r = Rel(d, p.Pos); if (LockOf(s.Id)!.Out && r.Z < 0.05 && Math.Abs(r.X) < d.Doors[d.OutOut].Box.Size.X / 2 && r.Y < 1) { Carry(p, s.Id); return true; }
            return IntoGate(p, s, d);
        }
        return false;
    }
    /// <summary>Standing on the ground outside an outpost: its outside, and its outer door when that is shut, are solid.</summary>
    void OutpostWalls(string ground, D3 at, double r)
    {
        if (OutpostIn(ground) is not { } s) return; var d = DefOf(s); var q = Box.At(at, r * 2, r * 2, r * 2); foreach (var b in d.Exterior) if (b.Box.Hits(q)) _near.Add(b.Box);
        if (d.OutOut >= 0 && LockOf(s.Id) is { Out: false } && d.Doors[d.OutOut].Box.Hits(q)) _near.Add(d.Doors[d.OutOut].Box);
        foreach (var g in d.Gates) if (!DoorIsOpen(s.Id, g) && d.Doors[g].Box.Hits(q)) _near.Add(d.Doors[g].Box);   /* a shut gate */
    }
}
