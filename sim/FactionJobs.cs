namespace ColdBlack.Sim;

public partial class Contract
{
    /// <summary>The faction that posted it as its own work, or empty for an ordinary contract. Its jobs count for more standing, and some need standing to take (<see cref="Needs"/>, a <see cref="Standing"/>).</summary>
    public string Faction = ""; public int Needs;
    /// <summary>A patrol's places still to fly past, in order; <see cref="Site"/> is the next of them.</summary>
    public List<string> Stops = new();
}

public partial class Economy
{
    /// <summary>Numbers the faction jobs. They are made from rolls of their own, so the ordinary board comes out the same whether they are there or not.</summary>
    public int NextFaction = 1;
    /// <summary>Posts a station's faction's own work beside the ordinary board: set by the world, which knows the factions and the ground.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public Action<StarSystem, StationState, double>? Posts;
}

/// <summary>Faction jobs: each faction posts work of its own on its stations' boards, built from the work the game already has (hauls, supply, recorders, ground work, camp lifts) and two kinds of its own: patrols that log transponders at places, and bounties on the squatters in a wreck.</summary>
public partial class World
{
    /// <summary>How many of its own jobs a faction keeps on each of its boards.</summary>
    public const int FactionSlots = 2;
    /// <summary>The places of the same system as an address: where a board's work can send somebody.</summary>
    IEnumerable<SiteDef> SitesOf(string id) { var sys = StarSystem.SystemOf(id); return Sys.Sites.Where(x => StarSystem.SystemOf(x.Id) == sys); }

    void Posts(StarSystem sys, StationState s, double now)
    {
        if (Site(s.Id) is not { } site) return; var f = Civ.Of(site.Faction); if (f.Jobs.Length == 0) return;
        for (int tries = 0; tries < 6 && s.Board.Count(c => c.Faction != "" && !c.Abroad) < FactionSlots; tries++)
        {
            int n = Econ.NextFaction++; var r = new Rng(Rng.Hash(Seed, s.Id + "/f" + n)); var c = new Contract { Id = sys.Ref($"f{n}"), From = s.Id, Faction = f.Name, Client = f.Name, Expires = now + r.Int(20, 60) * 3600 };
            if (FactionJob(f, site, s, r.Pick(f.Jobs), ref r, c)) s.Board.Add(c);
        }
    }
    bool FactionJob(FactionDef f, SiteDef site, StationState s, string kind, ref Rng r, Contract c)
    {
        var orbit = SitesOf(site.Id).Where(x => x.Def == "station" && x.Ground == "" && x.Id != site.Id).ToList(); string Up(string t) => char.ToUpper(t[0]) + t[1..];
        switch (kind)
        {
            case "patrol":
                {   // fly past two to four places and log the transponders there, then report back
                    var places = SitesOf(site.Id).Where(x => x.Ground == "" && x.Id != site.Id && x.Def is "station" or "field" or "wreck" && !IsFind(x.Id)).ToList(); if (places.Count < 2) return false; int k = (int)r.Int(2, Math.Min(4, places.Count));
                    for (int i = places.Count - 1; i > 0; i--) { int j = (int)r.Int(0, i); (places[i], places[j]) = (places[j], places[i]); }
                    c.Kind = "patrol"; c.Stops = places.Take(k).Select(x => x.Id).ToList(); c.Site = c.Stops[0]; c.Qty = k; c.To = site.Id; c.Pay = (int)(600 + k * 450 + r.Int(0, 300));
                    c.Title = $"Patrol for {f.Short}: log transponders at {string.Join(", ", c.Stops.Take(k - 1).Select(NameOf))} and {NameOf(c.Stops[^1])}"; return true;
                }
            case "clear":
                {   // a bounty on the people living in a wreck: they are Drift, and the law wants them gone. Only for the trusted
                    var dens = Raiders.Where(x => !x.B.Dead && Site(x.Site) is { Def: "wreck", Ground: "" } && StarSystem.SystemOf(x.Site) == StarSystem.SystemOf(site.Id)).GroupBy(x => x.Site).ToList(); if (dens.Count == 0) return false; var d = dens[(int)r.Int(0, dens.Count - 1)];
                    c.Kind = "clear"; c.Site = d.Key; c.Qty = d.Count(); c.To = site.Id; c.Needs = (int)Standing.Trusted; c.Pay = (int)(2500 + c.Qty * 1200 + r.Int(0, 500)); c.Title = $"Bounty for {f.Short}: clear the squatters out of {NameOf(d.Key)[10..]}"; return true;
                }
            case "seized": case "consign":
                {   // goods under seal: evidence to the faction's own store, or a company consignment between its stations
                    if (orbit.Count == 0) return false; var own = orbit.Where(x => x.Faction == f.Name).ToList(); var to = r.Pick(own.Count > 0 && r.Chance(70) ? own : orbit);
                    var goods = s.Stock.Where(g => Items.Get(g.Key).Freight && g.Value >= 8).Select(g => g.Key).ToList(); if (goods.Count == 0) return false; var good = r.Pick(goods); var it = Items.Get(good);
                    bool big = kind == "consign" && r.Chance(40); c.Kind = "haul"; c.Good = good; c.To = to.Id; c.Qty = (int)Math.Max(1, Math.Min(big ? r.Int(26, 40) : r.Int(8, 20), HullDef.Kestrel.Hold / it.Bulk)); c.Needs = big ? (int)Standing.Trusted : 0;
                    c.Pay = (int)((700 + c.Qty * (30 + it.Price * 0.22)) * (big ? 1.6 : 1.2) + r.Int(0, 300)); c.Title = kind == "seized" ? $"Seized goods for {f.Short}: {c.Qty}x {it.Name} under seal to {to.Name}" : $"{(big ? "Charter bulk consignment" : "Charter consignment")}: {c.Qty}x {it.Name} to {to.Name}"; return true;
                }
            case "insure":
                {   // the underwriters want the recorder of a wreck
                    var wrecks = SitesOf(site.Id).Where(x => x.Def == "wreck" && x.Ground == "" && !IsFind(x.Id)).ToList(); if (wrecks.Count == 0) return false; var w = r.Pick(wrecks);
                    c.Kind = "salvage"; c.Site = w.Id; c.To = site.Id; c.Pay = (int)(r.Int(32, 52) * 100); c.Title = $"Charter underwriters: recover the flight recorder from {w.Name[10..]}"; return true;
                }
            case "requisition":
                {   // the Protectorate wants arms and parts; the Charter's companies what they are shortest of
                    var want = f.Name == "Vanguard Protectorate" ? new List<string> { "arms", "rounds", "machine", "parts", "steel" } : s.Used.Keys.Where(g => Items.Get(g).Price >= 20).OrderBy(s.Ratio).Take(4).ToList(); if (want.Count == 0) return false; var good = r.Pick(want); var it = Items.Get(good);
                    c.Kind = "supply"; c.Good = good; c.To = site.Id; c.Qty = good == "rounds" ? (int)r.Int(8, 16) * 10 : (int)r.Int(4, 12); c.Pay = (int)(Math.Max(s.Mid(good), it.Price) * c.Qty * 1.5 + 300); c.Title = $"{(f.Name == "Vanguard Protectorate" ? "Protectorate requisition" : "Company requisition")}: {c.Qty}x {it.Name} to {site.Name}"; return true;
                }
            case "relief": case "camp":
                {   // the camps on the moons: a bulk lift down, or a small supply run carried down by hand
                    if (site.Ground != "") return false; var camps = SitesOf(site.Id).Where(x => x.Type == "Outpost").ToList(); if (camps.Count == 0) return false; var camp = r.Pick(camps); var cs = Econ.St(camp.Id);
                    var needs = Economy.CampNeeds.Where(g => cs.Used.ContainsKey(g)).OrderBy(cs.Ratio).ToList(); if (needs.Count == 0) return false; var good = needs[(int)r.Int(0, Math.Min(1, needs.Count - 1))]; var it = Items.Get(good); double heavy = GroundPay(Sys.Bodies[camp.Body]);
                    if (kind == "relief") { c.Kind = "haul"; c.Camp = true; c.Good = good; c.To = camp.Id; c.Qty = (int)Math.Ceiling(Economy.LiftLeast / it.Bulk * r.Range(1, 2)); c.Pay = (int)((700 + it.Bulk * c.Qty * 18) * heavy + r.Int(0, 300)); c.Title = $"Bulk lift for {f.Short}, relief: {c.Qty}x {it.Name} down to {camp.Name}"; return true; }
                    c.Kind = "supply"; c.Good = good; c.To = camp.Id; c.Qty = (int)r.Int(6, 14); c.Pay = (int)(it.Price * c.Qty * 1.4 + 400 * heavy); c.Title = $"Camp supply for {f.Short}: {c.Qty}x {it.Name} to {camp.Name}, on {Sys.Bodies[camp.Body].Name}"; return true;
                }
            case "ground":
                {   // charting or a recorder on a body's ground, for the Republics' prospectors
                    if (!GroundJob(site, r, c)) return false; c.Title = $"For {f.Short}: {c.Title[..1].ToLower()}{c.Title[1..]}"; return true;
                }
        }
        return false;
    }

    /// <summary>Patrols log a place when their pilot's ship comes within range of it, and steer on to the next; bounties count the squatters still alive.</summary>
    void FactionWork()
    {
        if (Mirror) return;
        foreach (var p in People) foreach (var c in p.Jobs)
        {
            if (c.Kind == "clear") c.Qty = Raiders.Count(x => x.Site == c.Site && !x.B.Dead);
            if (c.Kind != "patrol" || c.Stops.Count == 0 || Mine(p) is not { } s) continue;
            var hit = c.Stops.FirstOrDefault(id => SiteNow.TryGetValue(id, out var at) && (at.pos - s.Pos).Length < Civ.PatrolRange); if (hit == null) continue;
            c.Stops.Remove(hit); c.Qty = c.Stops.Count; c.Site = c.Stops.FirstOrDefault() ?? ""; var next = c.Qty > 0 ? c.Site : c.To; if (s.Target == hit) { s.Target = next; s.Cleared = false; }
            Event("radio", p.Id, 0, $"{Civ.Of(c.Faction).Name} registry\nTransponders at {NameOf(hit)} logged. {(c.Qty > 0 ? $"{c.Qty} to go; next {NameOf(c.Site)}." : $"Patrol complete: report to {NameOf(c.To)}.")}");
        }
    }

    /// <summary>What is left to do on a patrol or a bounty, for the objective line and the contracts page; null for any other kind.</summary>
    public string? FactionTodo(Contract c) => c.Kind switch
    {
        "patrol" => c.Qty > 0 ? $"Fly within {Civ.PatrolRange / 1000:0} km of {string.Join(", ", c.Stops.Select(NameOf))} to log the transponders" : $"Report the patrol to {NameOf(c.To)}",
        "clear" => c.Qty > 0 ? $"{c.Qty} squatter{(c.Qty == 1 ? "" : "s")} still living in {NameOf(c.Site)}" : $"Claim the bounty at {NameOf(c.To)}",
        _ => null
    };
}
