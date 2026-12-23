using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Ship insurance at the credit office (<c>sim/Cover.cs</c>): what a policy covers and costs, each of the player's ships with its cover, a button to insure or renew one berthed here, and claims on ships lost.</summary>
public partial class Ui
{
    public void Cover() => Show("cover", "Ship insurance", 980, 640, () =>
    {
        var top = Row(); L(top, Cr(P.Credits), Amber, 18, true); B(top, "Account", Finance, true, 120);
        Para(_body, $"Pell & Okafor insure a ship's hull and everything fitted to her: modules, guns, shield and computer. Never the cargo. A week of cover costs {World.CoverRate * 100:0}% of what she is insured for, paid now. She is insured for what she and her parts cost you, and never for more than her list price.", Ink, 14);
        Para(_body, $"If she is lost, pay the excess, {World.CoverExcess * 100:0}% of her insured value, at any credit office, and she is rebuilt at the station where the policy was bought or last renewed, fitted as insured: what was insured and still aboard when she went. A claim closes the policy. A ship lost to the police or a navy is the owner's own doing, and the policy is void.", Dim, 13);
        Para(_body, "Renewing runs on from the end of the term, and takes her fittings, her value and this station afresh. A surveyor must see her: she has to be berthed or stored here.", Dim, 13);
        Head("Your ships"); var fleet = W.Fleet(P).ToList(); if (fleet.Count == 0) Para(_body, "You have no ship.", Dim, 14);
        foreach (var s in fleet)
        {
            var x = World.PolicyOn(P, s.Id); bool here = s.DockedAt == Sid && s.Dock != DockState.Free, live = x != null && W.Covers(x); int prem = World.PremiumOf(s), value = World.Insurable(s); var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v);
            L(v, $"{s.Name}  ({s.H.Name})", null, 17, true);
            L(v, live ? $"Insured for {Cr(x!.Value)} until day {(int)(x.Until / 86400) + 1}, {World.Left(x.Until - W.Now)} left. Rebuilt at {W.Site(x.Station)?.Name ?? x.Station} for {Cr(x.Excess)}." : x != null ? "Cover lapsed." : "Not insured.", live ? Green : Red, 13);
            L(v, $"Worth {Cr(value)} to insure{(value < World.ListValue(s) ? $" (list {Cr(World.ListValue(s))}, more than she cost you)" : "")}. {(here ? "Berthed here." : s.Dock == DockState.Free ? "In flight." : $"At {W.Site(s.DockedAt)?.Name}.")}", Dim, 12);
            L(r, Cr(prem), Amber, 15, false, 100); Mid(B(r, live ? "Renew a week" : "Insure a week", () => M.Send(new CTrade("insure", s.Id)), here && P.Credits >= prem && !W.Refused(P), 150));
        }
        var lost = P.Policies.Where(x => x.Lost >= 0).ToList(); if (lost.Count > 0) Head("Claims");
        foreach (var x in lost)
        {
            var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v); L(v, $"{x.Name}, lost {Ago(W.Now - x.Lost)} ago", null, 17, true); L(v, x.Why == "" ? "" : char.ToUpper(x.Why[0]) + x.Why[1..] + ".", Dim, 12);
            if (x.Void) { L(v, "Void: she was lost to the law.", Red, 13); continue; }
            L(v, $"Rebuilt at {W.Site(x.Station)?.Name ?? x.Station}, fitted as insured: {Fitted(x)}. Insured value {Cr(x.Value)}.", Ink, 13); L(r, Cr(x.Excess), Amber, 15, false, 100); Mid(B(r, "Pay the excess", () => M.Send(new CTrade("claim", x.Ship)), P.Credits >= x.Excess && W.Fleet(P).Count() < World.FleetMax, 150));
        }
        if (P.Losses.Count > 0) { Head("Wrecks"); foreach (var l in P.Losses) Para(_body, WreckLine(l), Ink, 13); }
        Done();
    }, () => $"{P.Credits}{(int)(W.Now / 60)}{string.Join(",", P.Policies.Select(x => x.Ship + x.Until + x.Lost))}{P.Losses.Count}{string.Join(",", W.Fleet(P).Select(s => s.Id + s.Dock + s.DockedAt + World.Insurable(s)))}", "Pell & Okafor Credit");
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
