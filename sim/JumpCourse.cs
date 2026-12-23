namespace ColdBlack.Sim;

public partial class Ship
{
    /// <summary>The waypoints of her jump course still ahead, in order (stars that sell fuel, about <see cref="RoutePlan.Stride"/> apart): a long course is flown one stretch at a time, the drive planning only the stretch to the first of these. Empty for a course short enough to plan whole.</summary>
    public List<string> JumpVia = new();
    /// <summary>Lays a jump course for a star (empty for none), through these waypoints if given; any old ones go.</summary>
    public void SetJump(string dest, IEnumerable<string>? via = null) { if (dest != JumpDest || via != null) { JumpVia.Clear(); if (via != null) JumpVia.AddRange(via.Take(RoutePlan.MostVia)); } JumpDest = dest; }
}

/// <summary>Long jump courses: the drive plans the stretch to the next waypoint and no further, so a course across the galaxy costs no more a tick than one to the next star. Waypoints come with the course from the star chart's planner (<see cref="RoutePlan"/>); a course laid without them is given a few at a time from where she is.</summary>
public partial class World
{
    readonly HashSet<string> _noVia = new();
    /// <summary>The star her drive is making for now: the first waypoint of her course, or its end. Waypoints she has reached are dropped; past the last, if the end is still far, a few more are laid; far off her course, they are laid again from where she is.</summary>
    public string NextStop(Ship s)
    {
        if (s.JumpDest == "") return ""; var via = s.JumpVia; int k = via.IndexOf(s.SysId); if (k >= 0) via.RemoveRange(0, k + 1);
        while (via.Count > 0 && (Stars.Get(via[0]) == null || via[0] == s.JumpDest)) via.RemoveAt(0);
        if (Stars.Get(s.SysId) is not { } here || Stars.Get(s.JumpDest) is not { } dest) return s.JumpDest;
        if (via.Count > 0 && here.To(Stars.Get(via[0])!) > RoutePlan.Astray) via.Clear();   /* she has left her course: laid again from here */
        var end = via.Count > 0 ? Stars.Get(via[^1]) ?? here : here;
        if (via.Count < 2 && end.To(dest) > RoutePlan.LongLy)
        {
            double mass = JumpDrive.Mass(s), reach = Math.Floor(JumpDrive.Range(mass, s.Drive) * 100) / 100, per = JumpDrive.Fuel(mass + Math.Max(0, s.FuelMax - s.Fuel) * JumpDrive.FuelTonnes, 1) * s.JumpBurn, tankLy = s.FuelMax > 0 && per > 0 ? s.FuelMax / per : 0;
            var key = $"{end.Id}>{dest.Id}>{reach:R}>{Math.Floor(tankLy * 10)}";
            if (!_noVia.Contains(key)) { var more = RoutePlan.Waypoints(Stars, end.Ly, dest, reach, tankLy, RoutePlan.Ahead); if (more.Count == 0) { if (_noVia.Count > 100) _noVia.Clear(); _noVia.Add(key); } foreach (var w in more) if (w.Id != end.Id && !via.Contains(w.Id)) via.Add(w.Id); }
        }
        return via.Count > 0 ? via[0] : s.JumpDest;
    }
    /// <summary>The jumps left to her course's end: exact when the drive has planned it whole, otherwise the stretch it has planned and an estimate for the rest (about); 0 with no way.</summary>
    public (int jumps, bool about) JumpsLeft(Ship s)
    {
        var legs = RouteOf(s); if (legs == null) return (0, false); if (s.JumpVia.Count == 0) return (legs.Count, false);
        double ly = 0; Star? at = Stars.Get(s.JumpVia[0]); foreach (var id in s.JumpVia.Skip(1).Append(s.JumpDest)) if (Stars.Get(id) is { } x) { if (at != null) ly += at.To(x); at = x; }
        return (legs.Count + (int)Math.Ceiling(ly / Math.Max(0.5, JumpDrive.Range(s) * (s.JumpFewest ? 0.8 : 0.7))), true);
    }
    /// <summary>Waypoints sent with a course: the ids of real stars only (checked by their form, not made), at most <see cref="RoutePlan.MostVia"/>.</summary>
    public static List<string>? ViaOf(string list)
    {
        if (list == "") return null; var l = new List<string>(); foreach (var id in list.Split(',')) { if (l.Count >= RoutePlan.MostVia) break; if (id is StarSystem.Home or Galaxy.Neighbour || Galaxy.Parse(id) != null) l.Add(id); } return l;
    }
}
