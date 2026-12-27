namespace ColdBlack.Sim;

/// <summary>One thing the lender wants to see an operator do. How says where to go and what to press.</summary>
public record Term(string Id, string Name, string How);

/// <summary>The first hours of the game. The loan has ten terms, each a basic skill. Showing one takes something off the debt, in any order. When the debt is paid the ship is the player's, they may name it, and nobody tells them what to do any more.</summary>
public partial class World
{
    public const int Allowance = 2400;
    /// <summary>Whether the hold has air, or its valve is open to let it in.</summary>
    static bool HoldAired(Ship s) => s.Rooms[s.Def.HoldRoom].Valve > 0.5 || s.P(s.Def.HoldRoom) > 0.9;
    public static readonly Term[] Terms =
    {
        new("power", "Restore gravity", "In Engineering, move the HEATER plug off the HAB circuit and reset breaker 3."),
        new("hull", "Seal a leak", "Suit on, from the airlock locker. Force the holed room's door, take a hull patch in hand and hold {key:fire} on the hole. Then open the room's air valve in Life support: the term is met once the hold has air."),
        new("dock", "Dock at a station", "Sit in the pilot seat. {key:map} opens the map, {key:dockauto} flies to the station and docks, {key:approach} only flies there."),
        new("fuel", "Refuel", "Fill up at the shipyard desk. It sells air and water along with the fuel."),
        new("job", "Complete a contract", "Take one at the contracts desk. {key:contracts} shows your contracts from anywhere."),
        new("pay", "Make a payment", "Pay at the credit office of any station."),
        new("trade", "Trade between stations", "Buy goods at one station's market and sell them at another. {key:map} shows what every station pays."),
        new("make", "Make something", "TAB lists what you can make by hand, and from what. Markets sell the materials."),
        new("mine", "Mine ore", "The airlock locker has a suit, and the hold a hand drill. At a rock cluster, float out with the drill in hand and hold {key:fire} on a seam."),
        new("salvage", "Salvage a derelict", "Markets sell a cutting torch. Take it to a derelict and cut away plating, cable or boards."),
    };

    /// <summary>The player has done one of the things in the terms.</summary>
    void Showed(Player p, string id)
    {
        var d = p.Loan; if (d.Debt <= 0 || !d.Starter || !d.Shown.Add(id)) return;   /* a financed ship's loan has no terms */ double cut = Math.Clamp(d.Debt - d.Payment, 0, Allowance); d.Debt -= cut;  // the last payment is always made at a desk
        Say(p, $"{Approve(id)} That's {d.Shown.Count} of {Terms.Length}{(cut > 0 ? $", and {cut:#,0} off what you owe" : "")}."); Tell(p, $"Term met: {Terms.First(t => t.Id == id).Name.ToLower()}. {d.Shown.Count} of {Terms.Length}"); Event("term", p.Id, 1);
    }
    /// <summary>The terms that show in the state of the ship.</summary>
    void Inspect()
    {
        foreach (var p in People)
        {
            var d = p.Loan; if (d.Debt <= 0 || !d.Starter || d.Shown.Contains("power") && d.Shown.Contains("hull") && d.Shown.Contains("dock")) continue; var s = Mine(p); if (s == null) continue;
            if (s.GravityOn) Showed(p, "power"); if (!s.Faults.Any(f => f.Kind == "breach") && HoldAired(s)) Showed(p, "hull"); if (s.Dock == DockState.Docked && s.BayP >= 1) Showed(p, "dock");
        }
    }
    /// <summary>What to try next, or null when every term is met.</summary>
    Term? Lesson(Player p) => p.Loan.Debt <= 0 || !p.Loan.Starter ? null : Terms.FirstOrDefault(t => !p.Loan.Shown.Contains(t.Id));
    /// <summary>The debt has just been paid off. It goes on the credit record, clean if no payment was missed on it.</summary>
    void Release(Player p) { p.Record.Paid++; if (p.Loan.Late == 0) p.Record.Clean++; p.Loan.Late = 0; bool first = p.Loan.Released < 0; if (first) p.Loan.Released = Now; p.Loan.Bought.Clear(); p.Loan.Missed = 0; p.Loan.Arrears = 0; Tell(p, $"{p.Loan.Lender}: paid in full. The ship is yours"); if (first) Event("title", p.Id, 1); }
    /// <summary>Only an owner names a ship, at a station, and only with nothing owed on it: not the security for a loan still owed.</summary>
    public bool MayName(Player p) => StationOf(p) != null && (ShipAt(p) ?? Mine(p)) is { } s && (p.Loan.Debt <= 0 || !Pledged(p, s));
    void Rename(Player p, string name) { if (!MayName(p) || string.IsNullOrWhiteSpace(name)) return; var s = (ShipAt(p) ?? Mine(p))!; var n = Clean(name); if (n == s.Name) return; s.Note(Now, $"Renamed from {s.Name} to {n}"); s.Name = n; Tell(p, $"Registered as the {n}"); }
}
