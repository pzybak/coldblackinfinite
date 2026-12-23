using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What a policy puts back and where a lost ship's wreck is, for the chart. The credit office's Insurance tab is TermCover.cs.</summary>
public partial class Ui
{
    /// <summary>What a policy puts back: the guns, shield, modules and computer it covers.</summary>
    static string Fitted(Policy x) { var l = x.Guns.Where(g => g != "").Select(g => Weaponry.Weapon(g)?.Name ?? g).Concat(x.ShieldGen != "" ? new[] { Weaponry.Shield(x.ShieldGen)?.Name ?? x.ShieldGen } : Array.Empty<string>()).Concat(x.Modules.Where(m => m != "").Select(m => Items.Modules.FirstOrDefault(o => o.Id == m)?.Name ?? m)).ToList(); if (x.Tier != "Basic") l.Add($"{x.Tier} computer"); return l.Count == 0 ? "the bare hull" : $"the hull, {string.Join(", ", l).ToLowerInvariant()}"; }
    /// <summary>Where a lost ship's wreck is and how long it will last.</summary>
    string WreckLine(Loss l) => $"The wreck of {l.Name} drifts in the {W.Stars.Get(l.Sys)?.Name ?? l.Sys} system{(l.Sys == W.SysHere && l.Find != "" && W.Site(l.Find) is { } f ? $", listed as {f.Name}" : "")}, lost {Ago(W.Now - l.At)} ago. {(l.Find == "" ? "Nothing of her is left." : $"Whatever is left of her hold is anybody's for {World.Left(l.Until - W.Now)} more.")}";
    /// <summary>The player's wrecks at a star, for the chart's star panel.</summary>
    string WreckLines(Star s) => string.Join(" ", P.Losses.Where(l => l.Sys == s.Id && l.Find != "").Select(WreckLine));
}

public partial class StarMapView
{
    static readonly Color WreckC = new("f2a33a");
    /// <summary>Stars where a ship of the player's was lost and her wreck still drifts: an amber cross, so they can go back for the cargo if they dare.</summary>
    void WreckStars()
    {
        var box = new Rect2(-20, -20, Size.X + 40, Size.Y + 40);
        foreach (var l in U.M.P.Losses) if (l.Find != "" && W.Now < l.Until && G.Get(l.Sys) is { } s && box.HasPoint(Scr(s.Ly))) { var q = Scr(s.Ly); DrawLine(q + new Vector2(-7, -7), q + new Vector2(7, 7), WreckC, 2, true); DrawLine(q + new Vector2(-7, 7), q + new Vector2(7, -7), WreckC, 2, true); if (U.MapLy < 400) MapLook.Say(this, MapLook.Text, l.Name, q.X + 12, q.Y - 10, 12, WreckC); }
    }
}
