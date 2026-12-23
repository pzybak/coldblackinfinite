namespace ColdBlack.Sim;

/// <summary>Debug-game console commands for the yard's part storage (sim/Parts.cs), sending for a ship (sim/Ferry.cs), insurance from anywhere (sim/Cover.cs), syndicate emblems (sim/Emblems.cs) and direct messages (sim/Comms.cs).</summary>
public partial class World
{
    public static readonly (string use, string what)[] FleetHelp =
    {
        ("parts", "your stored parts, and the slots of the ship in a bay here"), ("parts store SLOT", "take a part off into storage here: module0, module1, gun0.., shield"), ("parts fit SLOT N", "fit stored part N in a slot, swapping"), ("parts sell N", "sell stored part N to the yard here"),
        ("send", "your ships and what sending each here costs"), ("send SHIP", "pay a ferry pilot to bring a ship here (name or id)"), ("send off SHIP", "call a ferry off"), ("insure SHIP", "insure a ship wherever she is, at a credit office"),
        ("emblem [set TEXT|default]", "your syndicate's emblem as text; set it; or the default for its name"), ("dm NAME TEXT", "a direct message to a player online"),
    };
    Ship? ShipNamed(Player p, string n) => Fleet(p).FirstOrDefault(s => s.Id == n) ?? Fleet(p).FirstOrDefault(s => string.Equals(s.Name, n, StringComparison.OrdinalIgnoreCase)) ?? Fleet(p).FirstOrDefault(s => s.Name.StartsWith(n, StringComparison.OrdinalIgnoreCase));
    string FleetCheat(Player p, string[] a, string line)
    {
        string sub = a.Length > 1 ? a[1] : "", rest = string.Join(" ", a.Skip(2)); var ship = ShipAt(p); string Told() => string.Join(" ", Events.Where(e => e.Who == p.Id && e.Kind == "msg").TakeLast(1).Select(e => e.Text));
        switch (a[0])
        {
            case "parts":
                if (sub == "store" && a.Length > 2) { Trade(p, new CTrade("store", a[2])); return Told(); }
                if (sub == "fit" && a.Length > 3 && int.TryParse(a[3], out var fn)) { Trade(p, new CTrade("fitpart", a[2], fn)); return Told(); }
                if (sub == "sell" && a.Length > 2 && int.TryParse(a[2], out var sn)) { Trade(p, new CTrade("sellpart", "", sn)); return Told(); }
                if (sub != "") return "parts, parts store SLOT, parts fit SLOT N, parts sell N";
                return (ship == null ? "No ship of yours in a bay here" : $"{ship.Name}: " + string.Join(", ", SlotsOf(ship).Select(k => $"{k} {(FittedIn(ship, k) is { Length: > 0 } f ? PartInfo(SlotKind(k)!, f).name : "empty")}"))) + "\n" +
                    (p.Parts.Count == 0 ? "Nothing in storage" : string.Join("\n", p.Parts.Select(x => $"{x.Id,3} {PartInfo(x.Kind, x.Item).name} at {NameOf(x.Station)}{(x.Station == StationOf(p) ? " (here)" : "")}")));
            case "send":
                {
                    if (sub == "") return string.Join("\n", FleetFor(p).Select(c => $"{c.Name} ({c.Id}): {(c.Ferry is { } f ? $"ferry to {NameOf(f.To)}, about {Left(Math.Max(0, f.Eta - Now))}{(f.PutIn ? $", putting in: {f.Why}" : "")}" : c.Send is { } q ? $"at {NameOf(q.From)}, {q.Jumps} jumps, {q.Fuel} fuel {q.FuelCost:#,0} + fee {q.Fee:#,0} = {q.Price:#,0} cr, about {Left(q.Time)}{(c.SendWhy != "" ? $" ({c.SendWhy})" : "")}" : c.SendWhy != "" ? c.SendWhy : c.Place)}"));
                    bool off = sub == "off"; var s = ShipNamed(p, off ? rest : string.Join(" ", a.Skip(1))); if (s == null) return "send SHIP, send off SHIP"; Trade(p, new CTrade(off ? "unsend" : "send", s.Id)); return Told();
                }
            case "insure": { var s = ShipNamed(p, string.Join(" ", a.Skip(1))); if (s == null) return "insure SHIP"; Trade(p, new CTrade("insure", s.Id)); return Told(); }
            case "emblem":
                {
                    var y = SynOf(p.Id); if (y == null) return "You are not in a syndicate";
                    if (sub == "set") { var raw = line.Trim(); int at = raw.IndexOf("set", StringComparison.OrdinalIgnoreCase); SetEmblem(p, y, raw[(at + 3)..].Trim()); }
                    else if (sub == "default") SetEmblem(p, y, Emblems.Text(Emblems.Default(y.Name)));
                    return $"{y.Name}: {Emblems.Text(y.Emblem)}";
                }
            case "dm":
                {
                    if (a.Length < 3) return "dm NAME TEXT"; var q = People.FirstOrDefault(x => string.Equals(x.Name, a[1], StringComparison.OrdinalIgnoreCase) || x.Id == a[1]); if (q == null) return $"Nobody called {a[1]} is online";
                    var raw = line.Trim(); int sp = raw.IndexOf(' '); sp = raw.IndexOf(' ', sp + 1); Direct(p, q.Id, raw[(sp + 1)..]); return $"To {q.Name}";
                }
        }
        return "";
    }
}
