using System.Security.Cryptography; using System.Text; using ColdBlack.Sim;

/// <summary>Hashes of what the world comes to in a few fixed runs: systems built and primed, woken after a day asleep, and bots trading and jumping across several systems.
/// Run it before and after a change meant only to make things faster: the lines must match. `dotnet run -c Release --project tests -- --fingerprint [SEED]`.</summary>
static partial class Career
{
    static string Hash(string s) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(s)))[..16];
    /// <summary>A save with every wreck in it, as saves were made before untouched ones were left out.</summary>
    static string All(World w) { w.SaveAll = true; try { return w.Save(); } finally { w.SaveAll = false; } }
    static string Books(Economy e) => System.Text.Json.JsonSerializer.Serialize(e, new System.Text.Json.JsonSerializerOptions { IncludeFields = true });
    /// <summary>Whose space a place is, worked out as it was before <see cref="Galaxy.ClaimAt"/> stopped making a dictionary for it.</summary>
    static Claim OldClaim(Galaxy g, D3 at)
    {
        if (at.Length > Galaxy.Frontier + 70) return Claim.Wild; var inf = g.Influence(at); if (inf.Count == 0 || inf.Values.Max() < Galaxy.ClaimLeast) return at.Length < Galaxy.Frontier && inf.Values.Sum() >= Galaxy.Fringe ? new(new[] { Claim.Drift }, false) : Claim.Wild;
        var l = inf.OrderByDescending(x => x.Value).ThenBy(x => x.Key, StringComparer.Ordinal).ToList(); double top = l[0].Value;
        var own = l.Where(x => x.Value >= Galaxy.ClaimLeast && x.Value >= top * Galaxy.ContestShare).Take(3).Select(x => x.Key).ToArray(); return new(own, own.Length > 1);
    }
    public static int Fingerprint(ulong seed) { foreach (var (k, v) in Prints(seed, true)) Console.WriteLine($"  {k + ":",-7} {v}"); return 0; }
    /// <summary>The fingerprint lines as (name, hash): built, charts, woken, world and bots, and with <paramref name="claims"/> the check of claims against the old way.</summary>
    public static List<(string, string)> Prints(ulong seed, bool claims = false)
    {
        var o = new List<(string, string)>();
        var w = World.Create(seed, "Bot1", false, true); var stars = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).Take(12).ToList();
        foreach (var s in stars) w.Build(s.Id); o.Add(("built", Hash(string.Concat(stars.Select(s => Books(w.Systems[s.Id].Econ))))));
        o.Add(("charts", Hash(string.Concat(w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).Skip(12).Take(20).Select(s => string.Join(";", w.Chart(s.Id)!.Sites.Where(x => x.Ground == "").Select(x => $"{x.Id} {x.Name} {x.Type} {x.Body} {x.Sma} {x.Faction}")))))));
        w.SetClock(w.Now + 86400); foreach (var s in stars) { w.Rouse(w.Systems[s.Id]); w.Systems[s.Id].Awake = false; } o.Add(("woken", Hash(string.Concat(stars.Select(s => Books(w.Systems[s.Id].Econ))))));
        o.Add(("world", Hash(All(w))));
        if (claims) { var g = w.Stars; int bad = 0, n = 0; foreach (var (r, step) in new[] { (60000.0, 1500.0), (Galaxy.Frontier + 80, (Galaxy.Frontier + 80) / 60) }) for (double x = -r; x <= r; x += step) for (double z = -r; z <= r; z += step) { var at = g.Home.Ly + new D3(x, (x + z) % 40, z); n++; if (!g.ClaimAt(at).Equals(OldClaim(g, at))) bad++; } o.Add(("claims", $"{(bad == 0 ? "same as before" : bad + " differ")} at {n} places")); }
        // bots across four systems, two of them wandering from star to star, as the load test plays them but without the network
        var v = World.Create(seed, "Bot1", false, true); for (int i = 2; i <= 8; i++) v.Join("Bot" + i).Online = true; var sys = new List<string> { StarSystem.Home }; foreach (var (s, _) in v.Stars.Near(v.Stars.Home, 60)) { if (sys.Count >= 4) break; if (Tradeable(v, s.Id)) sys.Add(s.Id); }
        var bots = new List<Bot>(); for (int i = 0; i < v.Players.Count; i++)
        {
            var p = v.Players[i]; p.Admin = true; var id = sys[i % sys.Count]; if (id != StarSystem.Home) v.Submit(p.Id, new CCheat("star " + id)); v.Tick(); var l = Stations(v, id); v.Submit(p.Id, new CCheat("dock " + StarSystem.Local(l[i / sys.Count % l.Count].Id))); v.Submit(p.Id, new CCheat("fill")); v.Tick();
            var ms0 = v.Mine(p)!; p.Credits = 20000; p.Frame = ms0.Id; p.Pos = ms0.Def.Stand; p.Walking = true; p.Seated = false; bots.Add(new Bot(() => v, p.Id, _ => { }) { First = l[(i / sys.Count + 1) % l.Count].Id, Roams = i % 4 == 3 ? 2 : 1, _abroad = i % 4 == 3 ? 1 : 0 });
        }
        var runs = bots.Select(b => b.Play().GetEnumerator()).ToList(); var live = runs.Select(_ => true).ToList(); double end = v.Now + 12 * 60;
        while (v.Now < end) { for (int i = 0; i < runs.Count; i++) if (live[i]) { bots[i].Feed(); live[i] = runs[i].MoveNext(); } v.Events.Clear(); v.Tick(); }
        o.Add(("bots", $"{Hash(All(v))}  ({v.Systems.Count} systems, jumps {bots.Sum(b => b.Jumps)}, trips {bots.Sum(b => b.Trips)})"));
        return o;
    }
}
