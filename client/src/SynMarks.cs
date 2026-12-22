using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The syndicate on the star chart: where each member is, as their ships' transponders report it, and the stars members have marked.</summary>
public partial class StarMapView
{
    static readonly Color SynC = new("6fe39a");
    void SynStars()
    {
        var v = W.SynFor(U.M.P); if (v.Syn == null) return; var box = new Rect2(-20, -20, Size.X + 40, Size.Y + 40);
        foreach (var g in v.Syn.Pings) if (g.Place == "" && G.Get(g.Sys) is { } s && box.HasPoint(Scr(s.Ly))) { var q = Scr(s.Ly); DrawArc(q, 15, 0, Mathf.Tau, 4, SynC, 2, true); T(Type.Text, $"marked by {g.By}", q.X - 18, q.Y + 24, 11, SynC, 1); }
        foreach (var grp in v.Mates.Where(m => m.Id != U.M.P.Id && m.Sys != "").GroupBy(m => m.Sys))
        {
            if (G.Get(grp.Key) is not { } s) continue; var q = Scr(s.Ly); if (!box.HasPoint(q)) continue; bool on = grp.Any(m => m.Online); DrawCircle(q + new Vector2(-10, -10), 4, on ? SynC : new Color(SynC, 0.4f));
            T(Type.Text, string.Join(", ", grp.Select(m => m.Name)), q.X - 16, q.Y - 16, 12, on ? SynC : new Color(SynC, 0.5f), 1);
        }
    }
}

/// <summary>The syndicate on the system map: members in this system where the network reports them, and the places members have marked here.</summary>
public partial class MapView
{
    void SynMarks()
    {
        var v = W.SynFor(U.M.P); if (v.Syn == null) return; var c = new Color("6fe39a");
        foreach (var g in v.Syn.Pings) if (g.Sys == W.SysHere && _at.TryGetValue(g.Place, out var q)) { DrawArc(q, 24, 0, Mathf.Tau, 4, c, 2, true); T(Type.Text, $"marked by {g.By}", q.X, q.Y + 40, 14, c, 0); }
        foreach (var m in v.Mates) if (m.Id != U.M.P.Id && m.Sys == W.SysHere && m.State != MateState.Jumping && m.Pos.Length > 0)
            {
                var q = _at.TryGetValue(m.PlaceId, out var at) && W.Site(m.PlaceId) != null ? at + new Vector2(20, -20) : Scr(On(m.Pos, TopNear(m.Pos))); DrawCircle(q, 6, m.Online ? c : new Color(c, 0.4f)); DrawArc(q, 9, 0, Mathf.Tau, 24, c, 1.5f, true);
                T(Type.Bold, m.Name, q.X + 12, q.Y + 5, 15, m.Online ? c : new Color(c, 0.5f));
            }
    }
}
