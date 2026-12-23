using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>The numbers of trade between the stars: contracts to other systems, news carried by ships, traders that jump. Named first guesses, not balanced (see docs/galaxy.md).</summary>
public static class FarTrade
{
    /// <summary>The most jumps a board sends work, for a Kestrel with a full hold; and how many of its jobs go to other systems.</summary>
    public const int Jumps = 2, Slots = 2;
    /// <summary>What a contract to another system pays for each jump on top of the work, credits, and how many times the fuel for the way there it pays (there and back).</summary>
    public const int JumpPay = 1800; public const double FuelBack = 2;
    /// <summary>Hours a contract allows for each jump on top of the time it would allow at home: the climb out of the wells, the charge, and the supercruise out from the arrival point by the next star to its stations.</summary>
    public const double JumpHours = 10;
    /// <summary>News older than this is not passed on, seconds; news of stars further than this is not kept, light years.</summary>
    public const double NewsAge = 30 * 86400, NewsLy = 20;
    /// <summary>The chance in a hundred that a trader with no reason to go home looks at the next star at all; how many of a system's own traders may be away at once; the most jumps a trader makes in one run.</summary>
    public const int TraderLook = 15, TradersAway = 3, TraderJumps = 1;
    /// <summary>What a run to another star must clear over its fuel before a trader makes it, credits.</summary>
    public const double TraderGain = 2500;
    /// <summary>A trader's seconds from casting off to the jump, for each jump, and in from the edge of the next system to its port.</summary>
    public const double OutTime = 1800, JumpTime = 600, InTime = 2400;
    /// <summary>What a trader without news of a star guesses it pays for a good, as a share of the good's list price, at a station that uses it.</summary>
    public const double Guess = 0.9;
}

/// <summary>A trader between the stars: where it comes from, where it is going, when it arrives, and the price lists it carries.</summary>
public class Transit { public Trader T = new(); public string From = "", To = ""; public double Arrive; public Dictionary<string, Bulletin> News = new(); }

public partial class Trader
{
    /// <summary>The station in another system it is leaving for (its <see cref="To"/> is empty while it climbs out to jump), and the system it belongs to ("" for one that has never left).</summary>
    public string Abroad = "", Home = "";
}

public partial class Contract
{
    /// <summary>Whether it sends somebody to another system than the board it was posted on.</summary>
    [JsonIgnore] public bool Abroad => Kind == "explore" || From.IndexOf('/') > 0 && To.IndexOf('/') > 0 && StarSystem.SystemOf(From) != StarSystem.SystemOf(To);
    /// <summary>The other system it sends somebody to: where it is handed in, or for a guild survey the wild system to survey.</summary>
    [JsonIgnore] public string FarSys => Kind == "explore" ? Site : StarSystem.SystemOf(To);
}

public partial class Economy
{
    /// <summary>News: the last price list heard here of each station in another system, brought by traders and pilots. Never live.</summary>
    public Dictionary<string, Bulletin> Heard = new();
    /// <summary>Traders on their way here from other systems, and the goods they have brought in and taken out to other systems, units.</summary>
    public List<Transit> Inbound = new(); public double Imported, Exported;
    /// <summary>Numbers the contracts to other systems. Made from their own rolls, so the ordinary board is the same with or without them.</summary>
    public int NextFar = 1;
    /// <summary>Set by the world, which knows the other stars: a trader's choice to go to another star; one leaving; arrivals and news once a minute; contracts to other systems.</summary>
    [JsonIgnore] public Func<StarSystem, Trader, StationState, double, bool>? Abroad; [JsonIgnore] public Action<Economy, Trader, double>? Gone; [JsonIgnore] public Action<Economy, StarSystem, double>? Landing; [JsonIgnore] public Action<StarSystem, StationState, double>? Far;
    /// <summary>Whether a kind of station uses a good: what a trader without news guesses a far station will buy.</summary>
    public static bool Uses(string type, string g) => Use.TryGetValue(type, out var u) && u.Any(x => x.g == g);
    /// <summary>What a kind of station makes, most first: what its market sells, as the chart tells it.</summary>
    public static string[] Makes(string type) => Make.TryGetValue(type, out var m) ? m.OrderByDescending(x => x.perHour).Select(x => x.g).ToArray() : Array.Empty<string>();

}

/// <summary>Trade between the stars: contracts to stations in other systems, price lists that travel with ships, and traders that jump.
/// A system that sleeps is never ticked, so everything here happens in the ticks of a running one: traders leave from it and land in it, and those bound for a sleeping one wait in its <see cref="Economy.Inbound"/> until it wakes.</summary>
public partial class World
{
    /// <summary>Systems worked out from the chart for their names and stations only, never run: for addresses in systems nobody has been to.</summary>
    readonly Dictionary<string, StarSystem> _charts = new();
    /// <summary>A system's stations and bodies without running it: the running one if it is built, else made from its star and kept.</summary>
    /// <summary>How many systems are kept as charts only.</summary>
    public int ChartCount => _charts.Count;
    /// <summary>A system's stations and bodies without running it: the running one if it is built, else made from its star for the chart (without camps and cities, which need its worlds' ground worked out) and kept.</summary>
    public StarSystem? Chart(string id) { if (Systems.TryGetValue(id, out var x) && !x.Forgotten) return x.Sys; if (_charts.TryGetValue(id, out var c)) return c; var star = Stars?.Get(id); return star == null ? null : _charts[id] = StarSystem.Of(star, true); }
    /// <summary>A place in a system nobody may have built, by its address: from the chart, and if the chart leaves it out (a camp or a city), from the whole system made from its star, kept in the chart's stead.</summary>
    public SiteDef? ChartSite(string sys, string id)
    {
        var c = Chart(sys); if (c == null) return null; var s = c.Sites.FirstOrDefault(x => x.Id == id); if (s != null || !c.Light) return s;
        c = _charts[sys] = StarSystem.Of(Stars.Get(sys)!); return c.Sites.FirstOrDefault(x => x.Id == id);
    }

    /// <summary>Gives the system being worked on the world's hooks into its economy.</summary>
    void Hooks() { var e = Econ; e.Ground ??= GroundJob; e.Posts ??= Posts; e.Camp ??= (s, r, c) => s.Type == "City" && r.Chance(55) && CityJob(s, r, c) || CampJob(s, r, c); e.Abroad ??= TraderOut; e.Gone ??= TraderGone; e.Landing ??= Landing; e.Far ??= FarPosts; }

    // ---- where other systems lie
    /// <summary>A light freighter's mass, empty and with a full hold: what a board reckons its far work by.</summary>
    static double Light(bool full) => HullDef.Kestrel.Mass + (full ? HullDef.Kestrel.Hold * JumpDrive.CargoTonnes : 0) + HullDef.Kestrel.Fuel * JumpDrive.FuelTonnes;
    /// <summary>The other systems within so many jumps for a ship of this mass, with the route to each, nearest first.</summary>
    /// <param name="only">if given, only stars it passes are planned for (the rest are left out before any route is worked out)</param>
    public List<(Star star, List<JumpDrive.Leg> legs)> Within(string from, double mass, int jumps, Func<Star, bool>? only = null)
    {
        if (only == null && _within.TryGetValue((from, mass, jumps), out var kept)) return kept.ToList();
        if (only == null && _reaching.Remove(from, out var job)) { try { Keep(StarOf(from), job.Result); } catch (AggregateException) { } return Within(from, mass, jumps); }   /* worked out on a worker when the system was built */
        var l = WithinOf(Stars, StarOf(from), mass, jumps, only); if (only == null) Keep(from, mass, jumps, l); return l;
    }
    void Keep(string from, double mass, int jumps, List<(Star, List<JumpDrive.Leg>)> l) { if (_within.Count > 4000) _within.Clear(); _within[(from, mass, jumps)] = l.ToList(); }
    /// <summary>The same from the galaxy alone, for a worker thread.</summary>
    static List<(Star star, List<JumpDrive.Leg> legs)> WithinOf(Galaxy g, Star a, double mass, int jumps, Func<Star, bool>? only = null)
    {
        var l = new List<(Star, List<JumpDrive.Leg>)>(); double reach = JumpDrive.Range(mass) * jumps;
        foreach (var (s, _) in g.Near(a, reach)) if ((only == null || only(s)) && JumpDrive.Route(g, a.Id, s.Id, mass) is { Count: > 0 } r && r.Count <= jumps) l.Add((s, r)); return l;
    }
    /// <summary>The stars within so many jumps of a star for a mass, kept: the galaxy never changes, and boards ask every minute.</summary>
    readonly Dictionary<(string, double, int), List<(Star, List<JumpDrive.Leg>)>> _within = new();
    /// <summary>The jumps and fuel from where a ship is to a contract's system, for her mass with its cargo aboard; null with no ship, no way, or a contract in her own system.</summary>
    public (int jumps, double fuel)? JumpsFor(Ship? s, Contract c)
    {
        if (s == null || c.FarSys is var to && (to == "" || to == s.SysId)) return null; double m = JumpDrive.Mass(s);
        if (c.Kind == "haul" && s.Cargo.GetValueOrDefault(c.Good) < c.Qty) m += Items.Get(c.Good).Bulk * c.Qty * JumpDrive.CargoTonnes;   /* still to be loaded */
        var r = JumpDrive.Route(Stars, s.SysId, to, m); return r == null ? null : (r.Count, r.Sum(x => x.Fuel));
    }
    /// <summary>"Orrin Ring, in Velka": a place, with its system's name when that is not the system being worked on.</summary>
    public string FarName(string id) => StarSystem.SystemOf(id) is var k && k != "" && k != SysHere ? $"{NameOf(id)}, in {StarOf(k).Name}" : NameOf(id);

    // ---- contracts to other systems
    /// <summary>Keeps <see cref="FarTrade.Slots"/> jobs on a board, in orbit or on the ground (a city port or a camp), that go to orbital stations in other systems within <see cref="FarTrade.Jumps"/> jumps: long hauls of what it makes, sealed dispatches, and supply runs for shortages heard of in the news. A faction with stations at both ends posts some as its own. A guild desk also keeps survey work to the wild (sim/GuildJobs.cs).</summary>
    void FarPosts(StarSystem sys, StationState s, double now)
    {
        if (Mirror || Site(s.Id) is not { } site || site.Companies.Length == 0) return; var e = Econ;
        for (int tries = 0; tries < 4 && s.Board.Count(c => c.Abroad && c.Kind != "explore") < FarTrade.Slots; tries++)
        {
            int n = e.NextFar++; var r = new Rng(Rng.Hash(Seed, s.Id + "/x" + n)); var c = new Contract { Id = sys.Ref($"x{n}"), From = s.Id, Client = r.Pick(site.Companies) };
            if (FarJob(sys, site, s, ref r, c, now)) s.Board.Add(c);
        }
        GuildPosts(sys, s, now);
    }
    bool FarJob(StarSystem sys, SiteDef site, StationState s, ref Rng r, Contract c, double now)
    {
        int roll = (int)r.Int(0, 99); string kind = roll < 50 ? "haul" : roll < 75 ? "dispatch" : "supply"; var stars = Within(sys.Id, Light(kind != "dispatch"), FarTrade.Jumps); stars.RemoveAll(x => JumpDrive.Fuel(Light(true), x.legs.Sum(l => l.Ly)) > HullDef.Kestrel.Fuel * 0.95); if (stars.Count == 0) return false;   /* on one tank with a full hold (a courier may carry trade goods too): a star on the way may have nowhere to fill up */
        var (star, legs) = stars[(int)r.Int(0, stars.Count - 1)]; var far = Chart(star.Id); if (far == null) return false; var orbit = far.Sites.Where(x => x.Def == "station" && x.Ground == "").ToList(); if (orbit.Count == 0) return false;
        double ly = legs.Sum(x => x.Ly); int jumps = legs.Count; SiteDef to; string good; int q, pay;
        switch (kind)
        {
            case "haul":
                {   // what this place makes, to a station there that uses it
                    var goods = s.Made.Keys.Where(g => Items.Get(g).Freight && s.Ratio(g) > 0.5).ToList(); if (goods.Count == 0) return false; good = r.Pick(goods); var it = Items.Get(good);
                    var users = orbit.Where(x => Economy.Uses(x.Type, good)).ToList(); to = r.Pick(users.Count > 0 ? users : orbit); int size = (int)r.Int(0, 9); q = (int)Math.Min(size < 4 ? r.Int(10, 20) : size < 8 ? r.Int(20, 30) : r.Int(30, 40), HullDef.Kestrel.Hold / it.Bulk);
                    pay = (int)(700 + q * (30 + it.Price * 0.22) + r.Int(0, 400)); c.Title = $"Long haul: {q}x {it.Name} to {to.Name}, in {star.Name}"; break;
                }
            case "dispatch":
                {   // sealed papers, by hand, to the contracts desk there
                    to = r.Pick(orbit); good = "parcel"; q = 1; pay = (int)(600 + r.Int(0, 300)); c.Title = $"Dispatch: sealed papers to {to.Name}, in {star.Name}"; break;
                }
            default:
                {   // a shortage there, as the last news told it, of something sold here
                    var heard = Econ.Heard.Where(h => StarSystem.SystemOf(h.Key) == star.Id && now - h.Value.At < 2 * 86400 && orbit.Any(o => o.Id == h.Key))
                        .SelectMany(h => h.Value.P.Keys.Where(g => Items.Has(g) && Items.Get(g).Price >= 20 && h.Value.Ask(g) >= Items.Get(g).Price * 1.3 && s.Target.ContainsKey(g) && s.Ratio(g) >= 0.8).Select(g => (h.Key, g))).ToList();
                    if (heard.Count == 0) return false; var (id, g0) = heard[(int)r.Int(0, heard.Count - 1)]; to = orbit.First(o => o.Id == id); good = g0; var it = Items.Get(good);
                    q = (int)Math.Min(r.Int(6, 16), HullDef.Kestrel.Hold / it.Bulk); pay = (int)(Econ.Heard[id].Ask(good) * q * 1.15); c.Title = $"Supply {q}x {it.Name} to {to.Name}, in {star.Name}"; break;
                }
        }
        double fuel = JumpDrive.Fuel(Light(kind != "dispatch"), ly); c.Kind = kind; c.Good = good; c.To = to.Id; c.Qty = q; c.Pay = pay + FarTrade.JumpPay * jumps + (int)(fuel * FuelPrice * FarTrade.FuelBack);
        c.Expires = now + (kind == "dispatch" ? r.Int(8, 16) : r.Int(30, 60)) * 3600 + jumps * FarTrade.JumpHours * 3600;
        var f = Civ.Of(site.Faction); if (f.Lawful && f.Jobs.Length > 0 && to.Faction == f.Name && r.Chance(40)) { c.Faction = f.Name; c.Client = f.Name; c.Pay = (int)(c.Pay * 1.2); c.Title = $"For {f.Short}: {c.Title[..1].ToLower()}{c.Title[1..]}"; }   // the same power at both ends: its own work
        c.Title += jumps == 1 ? ", one jump" : $", {jumps} jumps"; return true;
    }
    /// <summary>Where accepting a job points the ship: the jump course to its system, or the course to its place here.</summary>
    bool CourseFor(Ship? ship, string go, string sid)
    {
        if (ship == null || go == "") return false; var sys = StarSystem.SystemOf(go);
        if (sys != "" && sys != ship.SysId) { if (Stars.Get(sys) == null) return false; ship.SetJump(sys); return true; }
        if (ship.Target != "" && ship.Target != sid) return false; ship.Target = go; ship.Cleared = false; return true;
    }
    /// <summary>At the end of a jump course: with a job to a station in this system, the course is laid for it.</summary>
    void CourseOn(Ship s)
    {
        if (s.JumpDest != "" || s.Ferry != null || Who(s.Owner) is not { } p) return; var c = p.Jobs.Where(c => StarSystem.SystemOf(c.To) == s.SysId && Site(c.To) != null).MinBy(c => c.Expires); if (c == null) return;
        s.Target = c.To; s.Cleared = false; Say(s, $"Course laid for {NameOf(c.To)}: {c.Title}");
    }

    // ---- traders between the stars
    /// <summary>A trader that has just sold up at a port weighs a run to another star already built (somebody has been there): always home again if it is abroad, otherwise now and then, if the run would clear its fuel by <see cref="FarTrade.TraderGain"/> at the prices last heard (or a guess where none are). True if it goes.</summary>
    bool TraderOut(StarSystem sys, Trader t, StationState here, double now)
    {
        if (Mirror) return false; var e = Econ; bool homeward = t.Home != "" && t.Home != sys.Id;
        if (!homeward && (!Looks(sys.Id, t, now) || Away(sys.Id) >= FarTrade.TradersAway)) return false;
        double mass = (t.Hull == 1 ? HullDef.Pelican.Mass : HullDef.Kestrel.Mass) + t.Hold * JumpDrive.CargoTonnes; string? good = null, dest = null; int qty = 0; double best = FarTrade.TraderGain;
        HashSet<string>? wanted = null; foreach (var (star, legs) in Within(sys.Id, mass, FarTrade.TraderJumps, s => !(homeward && s.Id != t.Home || !Systems.ContainsKey(s.Id))))
        {
            var far = Chart(star.Id);   /* only to systems already built: traders never make the server hold a system nobody has been to */ if (far == null) continue; double cost = JumpDrive.Fuel(mass, legs.Sum(x => x.Ly)) * FuelPrice;
            foreach (var st in far.Sites.Where(x => x.Def == "station" && x.Ground == ""))
            {
                var news = e.Heard.GetValueOrDefault(st.Id); if (news != null && now - news.At > FarTrade.NewsAge) news = null;
                foreach (var g in here.Stock.Keys)
                {
                    if (!Items.Get(g).Freight || here.Ratio(g) < 0.6 || (wanted ??= here.Wanted(Players.SelectMany(p => p.Jobs))).Contains(g)) continue; double p = news != null ? news.Bid(g) : Economy.Uses(st.Type, g) ? Items.Get(g).Price * FarTrade.Guess : 0; if (p <= 0) continue;
                    int q = (int)Math.Min(Math.Min(t.Hold * 4 / Items.Get(g).Bulk, here.Stock[g] * 0.4), t.Credits / here.Ask(g)); if (q < 1) continue; double gain = (p - here.Ask(g)) * q - cost; if (gain > best) { best = gain; good = g; dest = st.Id; qty = q; }
                }
                if (homeward && dest == null) dest = st.Id;   /* home, empty if nothing pays */
            }
        }
        if (dest == null) return false;
        if (good != null) { t.Credits -= here.BuyCost(good, qty); here.Stock[good] -= qty; t.Good = good; t.Qty = qty; } else { t.Good = ""; t.Qty = 0; }
        if (t.Home == "") t.Home = sys.Id; t.Abroad = dest; t.To = ""; t.Leaves = now + 600; t.Eta = now + FarTrade.OutTime; return true;
    }
    /// <summary>Whether a trader that has sold up in a system looks at the next star this time: <see cref="FarTrade.TraderLook"/> in a hundred, from its own roll. Only one that looks, or one abroad, reads anything outside its system.</summary>
    bool Looks(string sys, Trader t, double now) => new Rng(Rng.Hash(Seed, $"{t.Name}/{sys}/{now:0}")).Chance(FarTrade.TraderLook);
    /// <summary>How many of a system's own traders are away from it or on their way.</summary>
    int Away(string sys) => Systems.Values.Sum(x => x.Econ.Traders.Count(t => t.Home == sys && (x.Id != sys || t.To == "")) + x.Econ.Inbound.Count(v => v.T.Home == sys)) + (_stepping?.Sent.Count(v => v.v.T.Home == sys) ?? 0);   /* and those sent off in a catch-up being done ahead, not yet in their inbound lists */
    /// <summary>The part of <see cref="Away"/> that is kept in other systems' books.</summary>
    int AwayElsewhere(string sys) => Systems.Values.Where(x => x.Id != sys).Sum(x => x.Econ.Traders.Count(t => t.Home == sys) + x.Econ.Inbound.Count(v => v.T.Home == sys));
    /// <summary>A trader out of the wells jumps: it leaves this system's books for the inbound list of the system it is bound for, with this system's prices and what news was heard here.</summary>
    void TraderGone(Economy e, Trader t, double now)
    {
        var to = StarSystem.SystemOf(t.Abroad); var from = SysHere; double mass = (t.Hull == 1 ? HullDef.Pelican.Mass : HullDef.Kestrel.Mass) + t.Hold * JumpDrive.CargoTonnes; var legs = JumpDrive.Route(Stars, from, to, mass);
        var v = new Transit { T = t, From = from, To = t.Abroad, Arrive = now + (legs?.Count ?? 1) * FarTrade.JumpTime + FarTrade.InTime }; t.Credits -= JumpDrive.Fuel(mass, legs?.Sum(x => x.Ly) ?? 5) * FuelPrice;
        foreach (var st in e.Stations) v.News[st.Id] = Board(st, now, t.Name); foreach (var (k, b) in e.Heard) if (now - b.At < FarTrade.NewsAge) v.News[k] = b;
        e.Exported += t.Qty; if (_stepping != null) _stepping.Sent.Add((to, v)); else { SystemFor(to).Econ.Inbound.Add(v); if (_ahead.TryGetValue(to, out var f) && v.Arrive <= f.Done) f.Spoiled = true; }   /* a catch-up done ahead sends it on when the system wakes; one done ahead there has stepped past its arrival */
    }
    /// <summary>A station's price list as a bulletin: what news is made of.</summary>
    static Bulletin Board(StationState st, double now, string via) { var b = new Bulletin { At = now, Via = via }; foreach (var g in st.Target.Keys) b.P[g] = new[] { st.Ask(g), st.Bid(g), (int)st.Stock[g] }; return b; }
    /// <summary>Once a minute in a running system: traders due in from other stars arrive at their port with their goods and their news, and anyone docked here swaps what they know of other systems with the station's terminal.</summary>
    void Landing(Economy e, StarSystem sys, double now)
    {
        if (Mirror) return;
        foreach (var v in e.Inbound.Where(v => v.Arrive <= now).OrderBy(v => v.Arrive).ToList())
        {
            e.Inbound.Remove(v); Learn(e.Heard, v.News, sys.Id); var t = v.T; var port = e.Stations.FirstOrDefault(x => x.Id == v.To) ?? e.Stations[(int)(Rng.Hash(Seed, t.Name) % (ulong)e.Stations.Count)];
            t.Abroad = ""; t.From = t.To = port.Id; t.Eta = now + 60; t.Leaves = now; t.Call = Visit.Away; t.Port = ""; t.Bay = -1; t.Wait = 0; e.Imported += t.Qty; e.Traders.Add(t);
        }
        if (_stepping != null) return;   /* ahead of waking: nobody is docked there, and the boards are marked again in the minute steps on waking */
        foreach (var p in People) if (StationOf(p) is { } sid && StarSystem.SystemOf(sid) == sys.Id) { Learn(e.Heard, Prices, sys.Id); Learn(Prices, e.Heard, sys.Id); }
        foreach (var (k, b) in Prices) if (b.Live && StarSystem.SystemOf(k) != sys.Id && !People.Any(p => StationOf(p) == k)) b.Live = false;   /* a board read live is only live while somebody stands at it */
    }
    /// <summary>Takes in news of other systems that is newer than what is known, near enough to matter, and young enough to pass on.</summary>
    void Learn(Dictionary<string, Bulletin> known, Dictionary<string, Bulletin> news, string here)
    {
        foreach (var (k, b) in news)
        {
            var sys = StarSystem.SystemOf(k); if (sys == here || sys == "" || Stars.Get(sys) is not { } star || star.To(StarOf(here)) > FarTrade.NewsLy || Now - b.At > FarTrade.NewsAge) continue;
            if (!known.TryGetValue(k, out var o) || o.At < b.At) known[k] = new Bulletin { At = b.At, Via = b.Via == "" ? "a pilot" : b.Via, P = b.P };
        }
    }
}
