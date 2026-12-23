using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The syndicate on the star chart: where each member is, as their ships' transponders report it, and the stars members have marked.</summary>
public partial class StarMapView
{
    static readonly Color SynC = new("6fe39a");
    void SynStars()
    {
        var v = W.SynFor(U.M.P); if (v.Syn == null) return; var box = new Rect2(-20, -20, Size.X + 40, Size.Y + 40);
        if (!MapMarks.Hide.Contains("gwaypoints")) foreach (var g in v.Syn.Pings) if (g.Place == "" && G.Get(g.Sys) is { } s && box.HasPoint(Scr(s.Ly))) { var q = Scr(s.Ly); MapLook.Draw(this, "pin", q + new Vector2(0, -14), 18, MapLook.Info, 1.6f); MapLook.Say(this, MapLook.Text, g.Name != "" ? g.Name : s.Name, q.X + 12, q.Y - 10, 12, MapLook.Info); }
        if (!MapMarks.Hide.Contains("gsyndicate")) foreach (var grp in v.Mates.Where(m => m.Id != U.M.P.Id && m.Sys != "").GroupBy(m => m.Sys))
        {
            if (G.Get(grp.Key) is not { } s) continue; var q = Scr(s.Ly); if (!box.HasPoint(q)) continue; bool on = grp.Any(m => m.Online); DrawCircle(q + new Vector2(-10, -10), 4, on ? MapLook.Info : new Color(MapLook.Info, 0.4f));
            MapLook.Say(this, MapLook.Text, string.Join(", ", grp.Select(m => m.Name)), q.X - 16, q.Y - 12, 12, on ? MapLook.Info : new Color(MapLook.Info, 0.5f), 1);
        }
    }
}
