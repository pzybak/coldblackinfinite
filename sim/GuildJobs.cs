namespace ColdBlack.Sim;

public partial class Contract
{
    /// <summary>A guild survey: how many worlds of its system to set down on, besides the <see cref="Qty"/> to scan.</summary>
    public int Land;
}

/// <summary>The cartographers' guild's survey contracts: a guild desk keeps one job on its board to an uncharted wild system within <see cref="FarTrade.Jumps"/> jumps, to scan so many of its worlds, or to set down on one too. Its <see cref="Contract.Site"/> is that star; it is handed in at any guild desk, and the survey made there goes to the guild with it, charting the system under the pilot's name if nobody has yet.</summary>
public partial class World
{
    public const string GuildName = "Cartographers' Guild";
    /// <summary>What a survey job pays over what the guild would pay for the same survey unasked, before the jumps and the fuel.</summary>
    public const double GuildJobTimes = 2;

    /// <summary>A guild desk's survey work: lapsed jobs to systems somebody has charted since are taken down, and one is kept up if there is an uncharted wild system near enough to go to and come back from on one tank.</summary>
    void GuildPosts(StarSystem sys, StationState s, double now)
    {
        if (!Guild(s.Id)) return; s.Board.RemoveAll(c => c.Kind == "explore" && ChartedStar(c.Site)); if (s.Board.Any(c => c.Kind == "explore")) return;
        int n = Econ.NextFar++; var r = new Rng(Rng.Hash(Seed, s.Id + "/g" + n)); double m = Light(false);
        var wild = Within(sys.Id, m, FarTrade.Jumps).Where(x => x.star.Claim.IsWild && !ChartedStar(x.star.Id) && 2 * JumpDrive.Fuel(m, x.legs.Sum(l => l.Ly)) <= HullDef.Kestrel.Fuel * 0.95 && !Players.Any(p => p.Jobs.Any(c => c.Kind == "explore" && c.Site == x.star.Id))).ToList(); if (wild.Count == 0) return;   /* there and back on what she carries: the wild sells no fuel */
        var (star, legs) = wild[(int)r.Int(0, wild.Count - 1)]; var far = Chart(star.Id); if (far == null || far.Bodies.Count < 2) return; int worlds = far.Bodies.Count - 1; bool land = far.Bodies.Any(b => b.Landable) && r.Chance(35);
        var c = new Contract { Id = sys.Ref($"x{n}"), Kind = "explore", From = s.Id, To = s.Id, Site = star.Id, Client = GuildName, Qty = (int)Math.Min(worlds, r.Int(2, 4)), Land = land ? 1 : 0 }; double ly = legs.Sum(l => l.Ly), fuel = JumpDrive.Fuel(m, ly);
        c.Pay = (int)(((ChartPay + c.Qty * WorldPay + c.Land * LandPay) * GuildJobTimes * (1 + (star.Ly - Stars.Home.Ly).Length * PayPerLy) + FarTrade.JumpPay * legs.Count + fuel * FuelPrice * FarTrade.FuelBack) / 10) * 10;
        c.Expires = now + r.Int(30, 60) * 3600 + legs.Count * FarTrade.JumpHours * 3600; c.Title = $"Guild survey: scan {c.Qty} worlds{(land ? " and set down on one" : "")} in {star.Name}, uncharted, {(legs.Count == 1 ? "one jump" : $"{legs.Count} jumps")}"; s.Board.Add(c);
    }
    /// <summary>What this pilot's unsold survey of a star holds: worlds scanned, worlds set down on.</summary>
    public (int seen, int landed) Surveyed(Player p, string star) => p.Surveys.FirstOrDefault(v => v.Star == star) is { } v ? (v.Seen.Count, v.Landed.Count) : (0, 0);
    /// <summary>Whether a guild survey job is done: the pilot holds a survey of its system with enough worlds scanned and set down on.</summary>
    public bool Explored(Player p, Contract c) { var (seen, landed) = Surveyed(p, c.Site); return seen >= c.Qty && landed >= c.Land; }
    /// <summary>Whether a job can be handed in at this station: its own desk, or any guild desk for a guild survey.</summary>
    public bool HandsInAt(Contract c, string sid) => c.To == sid || c.Kind == "passage" || c.Kind == "explore" && Guild(sid);
    /// <summary>What is left to do of a guild survey, for the objective and the contracts page.</summary>
    public string ExploreTodo(Player p, Contract c)
    {
        var (seen, landed) = Surveyed(p, c.Site); var name = StarOf(c.Site).Name; if (Explored(p, c)) return $"Hand the survey of {name} in at any cartographers' guild desk";
        return $"In {name}: {(seen < c.Qty ? $"scan {c.Qty - seen} more world{(c.Qty - seen == 1 ? "" : "s")} by passing close" : "")}{(seen < c.Qty && landed < c.Land ? ", and " : "")}{(landed < c.Land ? "set down on one of its worlds" : "")}";
    }
    /// <summary>Hands a guild survey job in: the survey goes to the guild with it, charting the system under the pilot's name if nobody has. False, with the reason told, if it is not done.</summary>
    bool HandInSurvey(Player p, Contract c)
    {
        if (!Explored(p, c)) { Tell(p, ExploreTodo(p, c)); return false; } var v = p.Surveys.First(x => x.Star == c.Site); p.Surveys.Remove(v);
        if (Record(p, v)) Event("charted", p.Id, 0, StarOf(v.Star).Name); return true;
    }
    /// <summary>Puts a survey on everyone's chart: the first to sell or hand in a system charts it under their name. True if this one was the first.</summary>
    bool Record(Player p, Survey v)
    {
        bool first = !Discovered.TryGetValue(v.Star, out var d); if (first) Discovered[v.Star] = d = new Discovery { By = SynOf(p.Id) is { } sy ? $"{p.Name} of {sy.Name}" : p.Name, At = Now }; if (first) Deed(p, "charted");   /* the syndicate is credited with the person */
        foreach (var i in v.Seen) if (!d!.Seen.Contains(i)) d.Seen.Add(i); foreach (var i in v.Landed) if (!d!.Landed.Contains(i)) d.Landed.Add(i); foreach (var i in v.Detail) if (!d!.Detail.Contains(i)) d.Detail.Add(i); return first;
    }
    /// <summary>The stations the chart shows in a system: all of them once it is charted (a faction's own, or a wild one somebody has sold), none while it is uncharted (null), whose only known fact is whether it sells fuel.</summary>
    public List<SiteDef>? ChartedSites(string star) => ChartedStar(star) && Chart(star) is { } sys ? sys.Sites.Where(x => x.Def == "station").ToList() : null;
    /// <summary>Whether this pilot is on a guild survey of a system: then it is surveyed as they go, charted or not.</summary>
    bool Surveying(Player p, string star) => p.Jobs.Any(c => c.Kind == "explore" && c.Site == star);
}
