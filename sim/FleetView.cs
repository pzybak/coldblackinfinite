namespace ColdBlack.Sim;

/// <summary>What a player's game is told of one of their ships wherever she is, for the berth desk, the credit office and the fleet page: a game is only sent whole the ships in its own system.
/// Her id, name and hull; her system and the station she is at (empty out in space); where she is (<see cref="MateState"/>) and the place's name; her bay (-1 in storage or away); her hull and fuel; what she can be insured for and the week's premium;
/// whether the lender holds her clamps; the ferry bringing her, if any; and what sending for her to where the player is would cost, or why it cannot be done.</summary>
public class ShipCard
{
    public string Id = "", Name = "", Model = "", Sys = "", At = "", Place = ""; public int State, Bay = -1, Value, Premium; public double Hull, Fuel, FuelMax; public bool Clamped;
    public Ferry? Ferry; public SendQuote? Send; public string SendWhy = "";
}

public partial class World
{
    /// <summary>On a copy: what the server said about the player's ships.</summary>
    public List<ShipCard> FleetSeen = new();
    /// <summary>Every ship of the player's, wherever she is; on a copy, what the server said.</summary>
    public List<ShipCard> FleetFor(Player p) => Mirror ? FleetSeen : Fleet(p).Select(s => CardOf(p, s)).ToList();
    /// <summary>Quotes for sending for a ship, kept a while: a course through the stars is not worked out every second.</summary>
    readonly Dictionary<string, (string key, double at, SendQuote? q, string why)> _quotes = new();
    /// <summary>How long a quote is kept, s, while nothing it depends on changes.</summary>
    public const double QuoteKeep = 20;
    ShipCard CardOf(Player p, Ship s)
    {
        var c = new ShipCard { Id = s.Id, Name = s.Name, Model = s.Model, Sys = s.SysId, Hull = s.Hull, Fuel = s.Fuel, FuelMax = s.FuelMax, Value = Insurable(s), Premium = PremiumOf(s), Clamped = Clamped(s), Ferry = s.Ferry };
        if (s.Jumping == 2) { c.State = MateState.Jumping; c.Place = StarOf(s.JumpHop).Name; }
        else if (s.Landed) { c.State = MateState.Landed; c.Place = GroundName(s.LandedAt); }
        else if (s.Dock != DockState.Free && s.DockedAt != "") { c.State = MateState.Docked; c.At = s.DockedAt; c.Place = Site(s.DockedAt)?.Name ?? ""; c.Bay = s.Dock == DockState.Docked ? s.Bay : -1; }
        else { c.State = s.Super == Sc.On ? MateState.Cruising : MateState.Flying; c.Place = StarOf(s.SysId).Name; }
        if (s.Ferry == null && StationOf(p) is { } here && s.Dock is DockState.Docked or DockState.Stored && s.DockedAt != here)
        {
            var key = $"{here}|{s.DockedAt}|{(int)s.Fuel}|{(int)s.Hull}|{(int)s.CargoBulk()}|{p.Credits}|{s.Dock}";
            if (!_quotes.TryGetValue(s.Id, out var k) || k.key != key || Now - k.at > QuoteKeep) _quotes[s.Id] = k = (key, Now, QuoteSend(p, s, out var why), why);
            c.Send = k.q; c.SendWhy = k.why;
        }
        return c;
    }
}
