using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pirates on the star chart: a red ring round each star where pirates or scavengers have been met in the last few days, as pilots' reports came in.</summary>
public partial class StarMapView
{
    static readonly Color PirateC = new("ff5a3c");
    void PirateStars()
    {
        var box = new Rect2(-20, -20, Size.X + 40, Size.Y + 40);
        foreach (var (id, x) in W.Piracy) if (W.Now - x.At < World.PirateFor && G.Get(id) is { } s && box.HasPoint(Scr(s.Ly))) { var q = Scr(s.Ly); float a = (float)Math.Clamp(1 - (W.Now - x.At) / World.PirateFor, 0.35, 1); DrawArc(q, 11, 0, Mathf.Tau, 24, new Color(PirateC, a), 2, true); if (U.MapLy < 400) T(Type.Text, x.Kind == "pirate" ? "pirates" : "scavengers", q.X + 14, q.Y + 26, 11, new Color(PirateC, a)); }
    }
}

public partial class Ui
{
    /// <summary>What the chart knows of pirates at a star: reports met there, and whether busy routes funnel through it for fuel.</summary>
    string PirateLine(Star s)
    {
        var t = W.Piracy.TryGetValue(s.Id, out var x) && W.Now - x.At < World.PirateFor ? $"{(x.Kind == "pirate" ? "Pirates" : "Scavengers")} met here {(x.Seen == 1 ? "once" : $"{x.Seen} times")}{(x.Players > 0 ? $", {(x.Players == x.Seen ? "all" : x.Players.ToString())} of them players' ships" : "")}, last {Ago(W.Now - x.At)} ago." : "";
        if (W.Choke(s)) t += (t == "" ? "" : " ") + "A fuel stop busy routes funnel through: crews lie in wait at stars like this.";
        return t;
    }
    static string Ago(double sec) => sec < 120 ? $"{sec:0} seconds" : sec < 7200 ? $"{sec / 60:0} minutes" : sec < 172800 ? $"{sec / 3600:0} hours" : $"{sec / 86400:0} days";
}
