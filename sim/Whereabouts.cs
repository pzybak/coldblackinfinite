namespace ColdBlack.Sim;

public partial class World
{
    /// <summary>Where a place is, in words a contract can show: the world it orbits or stands on, and its system ("orbiting Saberook II · Saberook system", "on Ishethane IIa · Ishethane system", "moon of Caleisil I · Caleisil system"). Empty for an id that names nowhere.</summary>
    public string WhereIs(string id)
    {
        if (id == "") return ""; string sys = SysOf(id); var c = sys == Sys.Id ? Sys : Chart(sys); if (c == null) return ""; string star = $"{StarOf(sys).Name} system";
        if (c.BodyAt(id) is { } b) return b.Parent > 0 && b.Parent < c.Bodies.Count ? $"moon of {c.Bodies[b.Parent].Name} · {star}" : star;
        int at; bool on; if (Site(id) is { } s) { at = s.Body; on = s.Ground != ""; } else if (PlaceOf(id) is { } p) { at = p.Body; on = true; } else return star;
        if (at < 0 || at >= c.Bodies.Count || c.Bodies[at].Parent < 0) return $"orbiting the star · {star}";
        return $"{(on ? "on" : "orbiting")} {c.Bodies[at].Name} · {star}";
    }
}
