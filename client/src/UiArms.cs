using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The shipyard's weapons counter: a gun for each hardpoint of the hull, a shield generator, each fitted over the old one for its price less half of what the old one cost, or taken off for half.</summary>
public partial class Ui
{
    void YardArms(Ship s)
    {
        s.Rearm(); var ms = s.Mounts; Head("Weapons and shields");
        Para(_body, $"{s.H.Name}: {string.Join(", ", ms.Select((m, i) => $"{m.Name.ToLower()} ({(m.Size == "M" ? "medium" : "small")}): {Weaponry.Weapon(s.Guns[i])?.Name ?? "empty"}"))}. Shield: {s.Shielding?.Name ?? "none"}.", Ink);
        foreach (var w in Weaponry.Weapons)
        {
            var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v); L(v, $"{w.Name} ({(w.Size == "M" ? "medium" : "small")})"); L(v, w.Info, Dim, 12); L(r, Cr(w.Price), Amber, 15, false, 100);
            for (int i = 0; i < ms.Length; i++) { int k = i; if (!Weaponry.Fits(w, ms[i])) continue; var old = Weaponry.Weapon(s.Guns[i]); int cost = w.Price - (old?.Price ?? 0) / 2; B(r, ms[i].Name.Split(' ')[0], () => M.Send(new CTrade("weapon", w.Id, k)), old != w && P.Credits >= cost); }
        }
        foreach (var sd in Weaponry.Shields) { var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", 0); r.AddChild(v); L(v, sd.Name); L(v, sd.Info, Dim, 12); L(r, Cr(sd.Price), Amber, 15, false, 100); int cost = sd.Price - (s.Shielding?.Price ?? 0) / 2; B(r, "Fit", () => M.Send(new CTrade("shield", sd.Id)), s.Shielding != sd && P.Credits >= cost); }
        if (s.Armed || s.ShieldGen != "") { var r = Row(); L(r, "Take off", null, 15, true); for (int i = 0; i < ms.Length; i++) { int k = i; if (Weaponry.Weapon(s.Guns[i]) is { } g) B(r, $"{g.Name}, {ms[i].Name.ToLower()} (+{Cr(g.Price / 2)})", () => M.Send(new CTrade("weapon", "", k))); } if (s.Shielding is { } sh) B(r, $"{sh.Name} (+{Cr(sh.Price / 2)})", () => M.Send(new CTrade("shield", ""))); }
        Para(_body, "Fixed guns fire along the sight from the pilot seat; turrets work from the sensor station or, less well, by the ship computer. Guns plug into the BRIDGE circuit; the shield generator into DRIVE. Cannon shells and rockets are sold at markets and fed from the hold.", Dim, 12);
    }
    /// <summary>At the sensor station, the gunnery station too: lock a ship on the contacts list for the turrets and the pilot's sight.</summary>
    void Gunnery(HBoxContainer r, Ship s, Contact c, bool may) { if (c.Kind is not ("ship" or "distress" or "hostile" or "police" or "wanted")) return; bool locked = s.Lock == c.Id; B(r, locked ? "Let go" : "Lock", () => M.Send(new CGun("lock", locked ? "" : c.Id)), may, 90); }
    void GunneryFoot(Ship s) { var r = Row(); L(r, s.Lock != "" && W.Ship_(s.Lock) is { } t ? $"Guns locked on {t.Name}. Turrets {(s.Turret == 0 ? "holding fire" : "firing")}." : "Guns: no lock.", Amber, 15, true); B(r, s.Turret == 0 ? "Turrets: fire" : "Turrets: hold", () => M.Send(new CGun("turret", "", s.Turret == 0 ? 1 : 0)), true, 150); }
}
