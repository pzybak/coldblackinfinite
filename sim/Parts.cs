namespace ColdBlack.Sim;

/// <summary>A part taken off a ship and kept in a station's stores for its owner: a number of its own, what kind it is (<see cref="World.PartKinds"/>), which module, gun or shield, the station it is kept at, what was paid for it (moved off the ship's own sum, and back onto whichever ship it is fitted to), a module's wear, and when it was put away.</summary>
public class StoredPart { public int Id; public string Kind = "", Item = "", Station = ""; public int Paid; public double Wear, At; }

public partial class Player
{
    /// <summary>Parts of theirs kept in stations' stores, wherever they are. Kept for custom ships later.</summary>
    public List<StoredPart> Parts = new(); public int NextPart = 1;
}

/// <summary>Part storage at stations' yards: a fitted module, gun or shield taken off a docked ship into the stores of the station she is at, and any part kept there fitted to a docked ship, swapping with what is in the slot.
/// Parts stay where they were left: a part kept at one station is fitted only there. A slot is named by a key: "module0" and "module1" (A and B), "gun0" up to the last hardpoint, "shield". The ship's computer is not a part. See docs/fleet.md.</summary>
public partial class World
{
    /// <summary>The kinds of part the stores keep.</summary>
    public static readonly string[] PartKinds = { "module", "gun", "shield" };
    /// <summary>The most parts one captain keeps in stores, every station together.</summary>
    public const int PartsMost = 40;
    /// <summary>What kind of part goes in a slot, or null for a key that names no slot.</summary>
    public static string? SlotKind(string slot) => slot == "shield" ? "shield" : slot.StartsWith("module") ? "module" : slot.StartsWith("gun") ? "gun" : null;
    /// <summary>The slot's number: 0 or 1 for a module slot, the hardpoint for a gun, 0 for the shield; -1 if the key names no slot of this ship.</summary>
    public static int SlotIndex(Ship s, string slot)
    {
        var k = SlotKind(slot); if (k == "shield") return 0; if (k == null || !int.TryParse(slot[k.Length..], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out var i)) return -1;
        return k == "module" ? (i < s.Slots.Length ? i : -1) : i < Weaponry.MountsOf(s.Model).Length ? i : -1;
    }
    /// <summary>Every slot key of a ship's hull, modules first, then guns by hardpoint, then the shield.</summary>
    public static IEnumerable<string> SlotsOf(Ship s) { for (int i = 0; i < s.Slots.Length; i++) yield return "module" + i; for (int i = 0; i < Weaponry.MountsOf(s.Model).Length; i++) yield return "gun" + i; yield return "shield"; }
    /// <summary>What is fitted in a slot ("" if nothing), or null for no such slot.</summary>
    public static string? FittedIn(Ship s, string slot)
    {
        int i = SlotIndex(s, slot); if (i < 0) return null; s.Rearm();
        return SlotKind(slot) switch { "module" => s.Slots[i].Module, "gun" => s.Guns[i], _ => s.ShieldGen };
    }
    /// <summary>A part's name and list price, or ("", 0) for something that is not one of its kind.</summary>
    public static (string name, int price) PartInfo(string kind, string item) => kind switch
    {
        "module" => Items.Modules.FirstOrDefault(m => m.Id == item) is { } m ? (m.Name, m.Price) : ("", 0),
        "gun" => Weaponry.Weapon(item) is { } w ? (w.Name, w.Price) : ("", 0), "shield" => Weaponry.Shield(item) is { } d ? (d.Name, d.Price) : ("", 0), _ => ("", 0),
    };
    /// <summary>A player's parts kept at one station.</summary>
    public static IEnumerable<StoredPart> PartsAt(Player p, string sid) => p.Parts.Where(x => x.Station == sid);

    /// <summary>Why this part cannot come off this ship into the stores here, or null if it can.</summary>
    public string? CantStore(Player p, Ship? s, string slot)
    {
        var sid = StationOf(p); if (sid == null) return "Parts are stored at a station's yard"; if (s == null || s.Owner != p.Id || s.Destroyed || s.Dock != DockState.Docked || s.DockedAt != sid) return "No ship of yours is in a bay here";
        var item = FittedIn(s, slot); if (item == null) return "She has no such slot"; if (item == "") return "Nothing is fitted there";
        if (Clamped(s)) return $"{p.Loan.Lender} holds her as security. Nothing comes off her"; if (s.Ferry != null) return $"{s.Name} is promised to a ferry pilot";
        if (SlotKind(slot) == "module" && s.Slots[SlotIndex(s, slot)] is { } sl && (sl.Recipe != "" || sl.Progress > 0)) return $"The {PartInfo("module", item).name.ToLower()} is working. Stop it first";
        return p.Parts.Count >= PartsMost ? $"The yards keep {PartsMost} parts for one captain. Fit or sell one first" : null;
    }
    /// <summary>Why this stored part cannot be fitted to this ship in this slot, or null if it can.</summary>
    public string? CantFitPart(Player p, Ship? s, string slot, int part)
    {
        var sid = StationOf(p); if (sid == null) return "Parts are fitted at a station's yard"; if (s == null || s.Owner != p.Id || s.Destroyed || s.Dock != DockState.Docked || s.DockedAt != sid) return "No ship of yours is in a bay here";
        var x = p.Parts.FirstOrDefault(o => o.Id == part); if (x == null) return "No such part in your storage"; var (name, _) = PartInfo(x.Kind, x.Item);
        if (x.Station != sid) return $"The {name.ToLower()} is kept at {NameOf(x.Station)}. Parts are fitted where they are kept";
        var old = FittedIn(s, slot); if (old == null) return "She has no such slot"; var kind = SlotKind(slot)!; if (kind != x.Kind) return $"A {name.ToLower()} does not go in a {(kind == "module" ? "module slot" : kind == "gun" ? "hardpoint" : "shield mount")}";
        if (Clamped(s)) return $"{p.Loan.Lender} holds her as security. Her fitting cannot change"; if (s.Ferry != null) return $"{s.Name} is promised to a ferry pilot";
        int i = SlotIndex(s, slot);
        if (kind == "gun" && Weaponry.Weapon(x.Item) is { } w && !Weaponry.Fits(w, Weaponry.MountsOf(s.Model)[i])) return $"A {name.ToLower()} needs a medium hardpoint";
        if (kind == "module") { if (s.Slots.Where((o, k) => k != i).Any(o => o.Module == x.Item)) return $"She has a {name.ToLower()} already"; if (s.Slots[i] is { } sl && (sl.Recipe != "" || sl.Progress > 0)) return $"The {PartInfo("module", sl.Module).name.ToLower()} in that slot is working. Stop it first"; }
        return null;
    }
    /// <summary>Takes a part off the ship into the stores here. What was paid for it goes with it.</summary>
    void StorePart(Player p, Ship? s, string slot)
    {
        if (CantStore(p, s, slot) is { } no) { Tell(p, no); return; } var x = TakeOff(p, s!, slot); Tell(p, $"{PartInfo(x.Kind, x.Item).name} taken off {s!.Name} and stored at {NameOf(x.Station)}");
    }
    /// <summary>Empties a slot into a new stored part at the ship's station.</summary>
    StoredPart TakeOff(Player p, Ship s, string slot)
    {
        var kind = SlotKind(slot)!; int i = SlotIndex(s, slot); var item = FittedIn(s, slot)!; int v = PartInfo(kind, item).price; if (s.Paid >= 0) v = Math.Min(v, s.Paid); var x = new StoredPart { Id = p.NextPart++, Kind = kind, Item = item, Station = s.DockedAt, Paid = v, At = Now };
        if (kind == "module") { x.Wear = s.Slots[i].Wear; s.Slots[i] = new(); } else if (kind == "gun") { s.Guns[i] = ""; s.Cool[i] = 0; } else { s.ShieldGen = ""; s.Shield = 0; }
        Spent(s, -v); p.Parts.Add(x); s.Note(Now, $"{PartInfo(kind, item).name} taken off into storage"); return x;
    }
    /// <summary>Fits a stored part to the ship, swapping: whatever was in the slot goes into the stores here in its place.</summary>
    void FitPart(Player p, Ship? s, string slot, int part)
    {
        if (CantFitPart(p, s, slot, part) is { } no) { Tell(p, no); return; } var x = p.Parts.First(o => o.Id == part); var kind = x.Kind; int i = SlotIndex(s!, slot);
        var old = FittedIn(s!, slot) is { Length: > 0 } ? TakeOff(p, s!, slot) : null; p.Parts.Remove(x);
        if (kind == "module") s!.Slots[i] = new() { Module = x.Item, Wear = x.Wear }; else if (kind == "gun") { s!.Guns[i] = x.Item; s.Cool[i] = 0; } else { s!.ShieldGen = x.Item; s.Shield = 0; s.ShieldQuiet = 99; }
        Spent(s, x.Paid); var name = PartInfo(kind, x.Item).name; s.Note(Now, $"{name} fitted from storage");
        Tell(p, old == null ? $"{name} fitted to {s.Name}" : $"{name} fitted to {s.Name}. The {PartInfo(old.Kind, old.Item).name.ToLower()} is stored here");
    }
    /// <summary>Sells a stored part back to the yard where it is kept, for half its list price, as a part taken off a ship is.</summary>
    void SellPart(Player p, int part)
    {
        var sid = StationOf(p); var x = p.Parts.FirstOrDefault(o => o.Id == part); if (x == null) { Tell(p, "No such part in your storage"); return; } var (name, price) = PartInfo(x.Kind, x.Item);
        if (x.Station != sid) { Tell(p, $"The {name.ToLower()} is kept at {NameOf(x.Station)}. It is sold where it is kept"); return; }
        p.Parts.Remove(x); p.Credits += price / 2; Event("cash", p.Id, 1); Tell(p, $"{name} sold to the yard for {price / 2:#,0} cr");
    }
}
