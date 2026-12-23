using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map's "Track on HUD": the place (or the station counter) the player chose is marked in view with its name and distance, or by an arrow at the edge when it is behind them.</summary>
public partial class Hud
{
    void Tracked(World w)
    {
        var id = M.Ui.Tracking; if (id == "") return; D3 at;
        if (id.StartsWith("deck:")) { var k = id[5..].Split('|'); if (k.Length < 2 || w.Site(k[0]) is not { } st) return; var d = w.DefOf(st); D3 local; if (k[1] == "bay") { if (w.Mine(M.P) is not { DockedAt: var dk } sh || dk != st.Id) return; local = w.BayOf(sh).At; } else if (d.Fixtures.FirstOrDefault(f => f.Id == k[1]) is { } fx) local = fx.Box.Center; else return; var (fp, _, fr, _) = w.FramePose(st.Id); at = fp + fr * local; Mark(at, k[1] == "bay" ? "Your ship" : d.Fixtures.First(f => f.Id == k[1]) is var f2 && f2.Room >= 0 ? d.Rooms[f2.Room].Name : "Counter", new Color("f0a640"), true); return; }
        if (w.Targets().FirstOrDefault(t => t.id == id) is not { id: not null } t) return; Mark(w.PosOf(id), t.name, new Color("f0a640"), true);
    }
}
