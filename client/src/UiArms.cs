using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The gunnery side of the sensor station: locking a contact for the turrets and the pilot's sight, and the turrets' fire order. (The yard's weapons counter is now the shipyard's Fitting tab, TermYardFit.cs.)</summary>
public partial class Ui
{
    /// <summary>At the sensor station, the gunnery station too: lock a ship on the contacts list for the turrets and the pilot's sight.</summary>
    void Gunnery(HBoxContainer r, Ship s, Contact c, bool may) { if (c.Kind is not ("ship" or "distress" or "hostile" or "police" or "wanted")) return; bool locked = s.Lock == c.Id; B(r, locked ? "Let go" : "Lock", () => M.Send(new CGun("lock", locked ? "" : c.Id)), may, 90); }
    void GunneryFoot(Ship s) { var r = Row(); L(r, s.Lock != "" && W.Ship_(s.Lock) is { } t ? $"Guns locked on {t.Name}. Turrets {(s.Turret == 0 ? "holding fire" : "firing")}." : "Guns: no lock.", Amber, 15, true); B(r, s.Turret == 0 ? "Turrets: fire" : "Turrets: hold", () => M.Send(new CGun("turret", "", s.Turret == 0 ? 1 : 0)), true, 150); }
}
