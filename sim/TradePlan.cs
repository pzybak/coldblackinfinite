using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>A job on the board of a station in this system, as the radio hears it: the station, and the contract.</summary>
public class RadioJob { public string St = ""; public Contract C = new(); }
/// <summary>A station the trade plan looks at: its star, its id, how many jumps along the jump course it lies (0 in this system, -1 off the course), and the last price list heard from it, if any.</summary>
public record Stop(string Star, string Site, int Jumps, Bulletin? Prices);
/// <summary>A run the price lists suggest: buy a good where it was offered, sell where it was wanted, how much a unit makes, and how many units the hold and the stock allow.</summary>
public record Deal(string Good, Stop Buy, Stop Sell, int Margin, int Units);

/// <summary>Trade planning in flight, from the pilot seat or the sensor station: what the price lists heard say the hold would fetch at each station here and along the jump course, runs worth making, and contracts taken by radio from the stations of this system.
/// A radio job follows the same rules as at the desk (the limit of five, faction standing and law, a lender's refusal) and is only work that needs nothing handed over: cargo is loaded and papers are given at the desk.</summary>
public partial class World
{
    /// <summary>Work that can be taken by radio: nothing to load or hand over at the desk.</summary>
    public static readonly HashSet<string> RadioKinds = new() { "supply", "salvage", "survey", "stake", "assay", "patrol", "clear", "explore", "pickup" };
    /// <summary>On a client: the radio jobs the server last said this player can hear.</summary>
    [JsonIgnore] public List<RadioJob> RadioHeard = new();
    /// <summary>The ship whose radio this player is at: the pilot seat or the sensor station of the ship they are in.</summary>
    public Ship? RadioOf(Player p) => (p.Seated || p.AtSensors) && !p.Dead && RoomOf(p).ship is { } s ? s : null;

    /// <summary>The jobs on the boards of this system's stations that could be taken by radio, while the player is at a radio.</summary>
    public List<RadioJob> RadioJobs(Player p)
    {
        if (Mirror) return RadioHeard; var l = new List<RadioJob>(); if (RadioOf(p) is not { } s || s.SysId != SysHere) return l;
        foreach (var x in Sys.Sites) { if (x.Def != "station" || Econ.Stations.FirstOrDefault(t => t.Id == x.Id) is not { } st) continue; foreach (var c in st.Board) if (RadioKinds.Contains(c.Kind)) l.Add(new RadioJob { St = x.Id, C = c }); }
        return l;
    }
    /// <summary>Why this player cannot take this job from that station by radio now, or null if they can.</summary>
    public string? RadioRefusal(Player p, Contract c, string station)
    {
        var s = RoomOf(p).ship; if (s == null) return "Not aboard a ship"; if (!p.Seated && !p.AtSensors) return "The radio is at the pilot seat and the sensor station";
        if (!Mirror && !May(p, s.Owner)) return "Not your ship's radio";   /* a client does not know the owner's crew: the server decides */ if (!s.D("sensors").Powered) return "The radio has no power";
        if (StarSystem.SystemOf(station) != s.SysId || s.Jumping == 2) return "Out of radio range";
        if (!RadioKinds.Contains(c.Kind)) return c.Kind is "haul" or "freight" ? "The cargo is loaded at the desk" : c.Kind is "courier" or "dispatch" ? "The papers are handed over at the desk" : "Taken at the desk";
        if (Refused(p)) return $"Service refused. {p.Loan.Lender} has flagged this account"; if (Closed(p, c) is { } shut) return shut; if (p.Jobs.Count >= 5) return "Five contracts is the limit"; return null;
    }
    /// <summary>Takes a job by radio, by the same rules as at the desk.</summary>
    void RadioAccept(Player p, string id)
    {
        if (RadioOf(p) is not { } s) return; foreach (var x in Sys.Sites)
        {
            if (x.Def != "station" || Econ.Stations.FirstOrDefault(t => t.Id == x.Id) is not { } st || st.Board.FirstOrDefault(c => c.Id == id) is not { } c) continue;
            if (RadioRefusal(p, c, x.Id) is { } no) { Tell(p, no); return; } Took(p, st, c, s, x.Id, $"Accepted by radio from {x.Name}"); return;
        }
        Tell(p, "That job is no longer on offer");
    }
    /// <summary>A job taken, at the desk or by radio: onto the player's list, with its parcel, its goods tracked, and the course laid for it where the ship has none or is bound for that station.</summary>
    void Took(Player p, StationState st, Contract c, Ship? ship, string sid, string said)
    {
        st.Board.Remove(c); p.Jobs.Add(c); Sign(p, c, ship); if (c.Limit > 0) c.Expires = Now + c.Limit; if (c.Kind is "courier" or "dispatch") p.Give("parcel"); if (c.Kind == "supply" && !p.Tracked.Contains(c.Good)) ItemCmd(p, new CItem("track", c.Good), ship); if (IsGround(c.Site)) Charted.Add(c.Site); /* the client says where she came down */
        var go = c.Kind == "explore" ? c.Site + "/" : c.Abroad || c.Kind == "haul" ? c.To : c.Kind is "salvage" or "survey" or "stake" or "assay" or "patrol" or "clear" ? c.Site : ""; bool set = CourseFor(ship, go, sid); Tell(p, $"{said}: {c.Title}{(set ? c.Abroad ? $". Jump course set for {StarOf(c.FarSys).Name}" : ". Course set" : "")}"); Tidy();
    }

    /// <summary>The stations the plan looks at: those of this system, those of each star along the jump course, then those of the nearest other systems a price list has been heard from.</summary>
    public List<Stop> Stops(Ship s, int others = 6)
    {
        var l = new List<Stop>(); var seen = new HashSet<string>(); void Add(string star, string sid, int j) { if (seen.Add(sid)) l.Add(new(star, sid, j, Prices.GetValueOrDefault(sid))); }
        if (s.SysId == SysHere) foreach (var x in Sys.Sites) if (x.Def == "station") Add(Sys.Id, x.Id, 0);
        var route = RouteOf(s); if (route != null) for (int i = 0; i < route.Count; i++) foreach (var x in ChartedSites(route[i].To.Id) ?? new()) Add(route[i].To.Id, x.Id, i + 1);
        var here = StarOf(s.SysId); foreach (var g in Prices.Keys.Where(k => !seen.Contains(k) && StarSystem.SystemOf(k) is var y && y != "" && y != s.SysId && Site(k) != null).GroupBy(StarSystem.SystemOf).OrderBy(g => here.To(StarOf(g.Key))).Take(others)) foreach (var k in g) Add(g.Key, k, -1);
        return l;
    }
    /// <summary>What may be sold from the hold: the player's own goods, not a client's sealed cargo.</summary>
    public Dictionary<string, int> Saleable(Player p, Ship s) { var d = new Dictionary<string, int>(); foreach (var (g, n) in s.Cargo) { if (!Items.Has(g)) continue; int k = Math.Min(n, Math.Max(0, n - SealedOf(p, g))); if (k > 0) d[g] = k; } return d; }
    /// <summary>What the hold would fetch at a station by its last price list heard, and per good the bid there.</summary>
    public static int Worth(Dictionary<string, int> hold, Bulletin? b) => b == null ? 0 : hold.Sum(x => b.Bid(x.Key) * x.Value);
    /// <summary>The best runs the price lists suggest, buying at a station here or on the course and selling further on or here: by what a hold of it makes, as the hold is now.</summary>
    public List<Deal> Deals(Ship s, List<Stop> stops, int most = 6)
    {
        var l = new List<Deal>(); double room = s.HoldMax - s.CargoBulk();
        foreach (var a in stops.Where(x => x.Jumps >= 0 && x.Prices != null)) foreach (var (g, v) in a.Prices!.P)
        {
            if (!Items.Has(g) || !Items.Get(g).Freight || v[2] <= 0 || v[0] <= 0) continue; var it = Items.Get(g); int units = Math.Min(v[2], (int)(room / it.Bulk + 1e-6)); if (units <= 0) continue;
            var b = stops.Where(x => x.Site != a.Site && x.Prices != null && x.Prices.Bid(g) > v[0] && (x.Jumps < 0 || x.Jumps >= a.Jumps)).MaxBy(x => x.Prices!.Bid(g)); if (b == null) continue;
            l.Add(new(g, a, b, b.Prices!.Bid(g) - v[0], units));
        }
        return l.OrderByDescending(d => (long)d.Margin * d.Units).Take(most).ToList();
    }
}
