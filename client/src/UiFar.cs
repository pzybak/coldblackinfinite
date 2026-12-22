using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The menu's view of other systems: what a job to another star means for your ship, and the price lists the station's terminal has heard from other systems, with their age.</summary>
public partial class Ui
{
    /// <summary>"In Velka, 1 jump for your ship, about 31 fuel": the destination's system, jumps and fuel by the route planner for your ship's mass (with the job's cargo, if still to be loaded). Empty for a job in this system.</summary>
    string Jumps(Contract c, Ship? ship, bool named = false)
    {
        var k = StarSystem.SystemOf(c.To); if (k == "" || k == W.SysHere) return ""; var star = W.StarOf(k).Name; var j = W.JumpsFor(ship ?? W.Mine(P), c);
        if (j == null) return W.Mine(P) == null ? $"In {star}" : $"In {star}: beyond your ship's reach as she is"; var (n, fuel) = j.Value; var s = ship ?? W.Mine(P)!;
        return $"{(named ? "" : $"In {star}, ")}{n} jump{(n == 1 ? "" : "s")}, about {fuel:0} fuel{(fuel > s.FuelMax ? ", more than her tanks hold" : fuel > s.Fuel ? $", {s.Fuel:0} aboard" : "")}";
    }
    /// <summary>The price lists heard of stations in other systems, oldest news last: per system, its age and who brought it, and for each good the best price heard there against this counter's.</summary>
    public void MarketNews(bool pocket) => Show("news", $"Other systems, {W.Site(Sid)!.Name}", 1240, 780, () =>
    {
        var st = W.Econ.St(Sid); var top = Row(); B(top, "Back to the market", () => Market(pocket)); Para(_body, "The last price lists heard here from other systems: brought by traders and pilots, never live.", Dim, 14);
        var far = W.Prices.Where(x => StarSystem.SystemOf(x.Key) is var k && k != "" && k != W.SysHere && W.Site(x.Key) != null).GroupBy(x => StarSystem.SystemOf(x.Key)).OrderBy(g => W.StarOf(g.Key).Ly.Length).ToList();
        if (far.Count == 0) { Para(_body, "Nothing heard from any other system yet.", Ink, 16); return; }
        foreach (var sys in far)
        {
            Sep(); var star = W.StarOf(sys.Key); var newest = sys.Max(x => x.Value.At); var route = W.Mine(P) is { } sh ? JumpDrive.Route(W.Stars, sh.SysId, sys.Key, JumpDrive.Mass(sh), sh.JumpFewest, sh.H.Drive, sh.FuelMax, sh.Fuel) : null;
            L(_body, $"{star.Name}, {W.StarOf(W.SysHere).To(star):0.0} ly{(route != null ? $", {route.Count} jump{(route.Count == 1 ? "" : "s")}, about {route.Sum(l => l.Fuel):0} fuel for your ship as she is" : "")}", Amber, 18);
            var by = sys.Select(x => x.Value.Via).Distinct().ToList(); var ships = by.Where(v => v != "" && v != "a pilot").OrderBy(v => v).ToList(); if (by.Contains("") || by.Contains("a pilot")) ships.Add("pilots");
            Para(_body, $"Newest news {World.Left(W.Now - newest)} old, oldest {World.Left(W.Now - sys.Min(x => x.Value.At))}. Brought by {(ships.Count > 1 ? string.Join(", ", ships.Take(ships.Count - 1)) + " and " + ships[^1] : ships.FirstOrDefault() ?? "pilots")}.", Dim, 13);
            var h = Row(); L(h, "", null, 13, false, 44); L(h, "Goods", Dim, 13, true); foreach (var (t, w) in new[] { ("here buy", 80), ("here sell", 80), ("there buy", 80), ("there sell", 80) }) Num(h, t, w, Dim, 13); L(h, "where", Dim, 13, false, 330);
            foreach (var g in st.Target.Keys.Where(g => Items.Get(g).Freight).OrderBy(Name))
            {
                var sell = sys.Where(x => x.Value.Bid(g) > 0).MaxBy(x => x.Value.Bid(g)); var buy = sys.Where(x => x.Value.Stock(g) > 0).MinBy(x => x.Value.Ask(g)); if (sell.Value == null && buy.Value == null) continue;
                int ask = st.Ask(g), bid = st.Bid(g), tb = buy.Value?.Ask(g) ?? 0, ts = sell.Value?.Bid(g) ?? 0; var r = Row(); Icon(r, g, 1, 44); L(r, Name(g), null, 15, true).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                Num(r, ask.ToString(), 80, ts > ask ? Green : Ink); Num(r, bid > 0 ? bid.ToString() : "", 80, tb > 0 && tb < bid ? Green : Ink); Num(r, tb > 0 ? tb.ToString() : "", 80); Num(r, ts > 0 ? ts.ToString() : "", 80, ts > ask ? Green : Ink);
                L(r, string.Join(", ", new[] { buy.Key, sell.Key }.Where(x => x != null).Distinct().Select(x => $"{W.Site(x!)!.Name} ({World.Left(W.Now - W.Prices[x!].At)} old)")), Dim, 13, false, 330);
            }
        }
    }, () => (int)(W.Now / 60) + "|" + W.Prices.Count);
}
