namespace ColdBlack.Sim;

/// <summary>The console's syndicate command, so every syndicate, treasury, base and crew-share verb can be tried in a debug game before the screens for them are drawn.</summary>
public partial class World
{
    public static readonly (string use, string what)[] SynHelp =
    {
        ("syn", "your syndicate: owner, roles, settings, treasury, waiting payouts, bases"), ("syn ledger [N]", "the last N lines of the ledger (default 20)"), ("syn bases", "the syndicate's bases and those offered"), ("syn split", "your ship's crew shares: in force and pending"),
        ("syn mate NAME", "a stand-in player, online, who joins your syndicate"), ("syn as NAME VERB ...", "do a syndicate verb as another player"), ("syn away NAME DAYS", "make a player offline and gone that many days"),
        ("syn VERB ...", "any verb, as the Syndicate page sends it: found NAME, invite P, accept Y, leave, remove P, role P treasurer 1|0, level invite|remove|bases|baseout|marks|stock 0|1|2, heir P, owner P, dissolve yes, deposit N [WHY], payout P N [WHY], approve N, deny N, limit N, cosign N, reserve N, supplies 1|0, hand CORE, takebase CORE, nobase CORE, baseout CORE P, basefor 1|0, ping PLACE, waypoint PLACE, unmark N, pay P N, convoy, cinvite P, cjoin C, cleave"),
    };
    /// <summary>Runs one syndicate console line for a player; returns what to print.</summary>
    string SynCheat(Player p, string line)
    {
        var a = line.Trim().Split(' ', StringSplitOptions.RemoveEmptyEntries).Skip(1).ToList(); if (a.Count == 0) return SynSummary(p);
        Player? Find(string s) => Players.FirstOrDefault(q => q.Id == s) ?? Players.FirstOrDefault(q => string.Equals(q.Name, s, StringComparison.OrdinalIgnoreCase));
        string verb = a[0].ToLowerInvariant(); var y = SynOf(p.Id);
        switch (verb)
        {
            case "help": return string.Join("\n", SynHelp.Select(h => $"{h.use,-24}{h.what}"));
            case "ledger": { if (y == null) return "Not in a syndicate"; int n = a.Count > 1 && int.TryParse(a[1], out var k) ? Math.Clamp(k, 1, LedgerMost) : 20; return string.Join("\n", y.Ledger.TakeLast(n).Select(e => $"{e.Id,4} {e.At / 3600:0.0}h {e.Kind,-8} {e.ByName,-10} {e.ToName,-10} {e.Amount,10:#,0} {e.Balance,12:#,0}  {e.Note}")); }
            case "bases": { if (y == null) return "Not in a syndicate"; var l = SynBases(y); return l.Count == 0 ? "No syndicate bases" : string.Join("\n", l.Select(b => $"{b.Id,4} {b.Name} on {b.Body}, {b.SysName}: {b.Modules} modules, {b.Rigs} extractors, {b.Kwh:0}/{b.Max:0} kWh, from {b.FromName}{(b.Offered ? " (offered)" : "")}")); }
            case "split": { if (Mine(p) is not { } s) return "You have no ship"; return $"In force: {SplitLine(s, s.Split)}\nPending: {(Pending(s) is { } next ? SplitLine(s, next) : "nothing")}"; }
            case "mate":
                {
                    if (y == null) return "Found a syndicate first"; var name = string.Join(" ", a.Skip(1)); if (name == "") return "syn mate NAME"; var q = Find(name) ?? Join(name); if (!q.Online) Connect(q, true);
                    if (SynOf(q.Id) == null) { if (!y.Asked.Contains(q.Id)) y.Asked.Add(q.Id); SynCmd(q, new CSyn("accept", y.Id)); } return SynOf(q.Id) == y ? $"{q.Name} ({q.Id}) is in {y.Name}" : $"{q.Name} could not join";
                }
            case "as": { if (a.Count < 3 || Find(a[1]) is not { } q) return "syn as NAME VERB ..."; return SynVerb(q, a.Skip(2).ToList(), Find); }
            case "away": { if (a.Count < 3 || Find(a[1]) is not { } q || !double.TryParse(a[2], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) || q == p) return "syn away NAME DAYS (not yourself)"; Connect(q, false); q.Left = Now - Math.Clamp(d, 0, 3650) * 86400; return $"{q.Name} has been gone {d:0.#} days"; }
        }
        return SynVerb(p, a, Find);
    }
    /// <summary>Turns console words into the command the Syndicate page would send, and submits it as that player.</summary>
    string SynVerb(Player p, List<string> a, Func<string, Player?> find)
    {
        string verb = a[0].ToLowerInvariant(); var rest = a.Skip(1).ToList(); string id = "", s = ""; int n = 0; bool hasN = false;
        if (verb is "ping" or "waypoint" or "course" or "start" or "accept" or "decline" or "cjoin" or "cdecline" or "level" or "role") { if (rest.Count > 0) { if (verb is "level") s = rest[0]; else id = find(rest[0])?.Id ?? rest[0]; rest.RemoveAt(0); } }
        if (verb == "role" && rest.Count > 0) { s = rest[0].ToLowerInvariant(); rest.RemoveAt(0); }
        var words = new List<string>();
        foreach (var w in rest) { if (!hasN && int.TryParse(w, out var k)) { n = k; hasN = true; } else if (id == "" && verb is not ("found" or "say" or "dissolve") && find(w) is { } q) id = q.Id; else words.Add(w); }
        if (verb is "role" && !hasN) n = 1; if (s == "") s = string.Join(" ", words);
        var y0 = SynOf(p.Id); long t0 = y0?.Treasury ?? 0; int l0 = y0?.Ledger.Count ?? 0;
        SynCmd(p, new CSyn(verb, id, s, n)); var y = SynOf(p.Id);
        return $"{p.Name}: {verb} {id} {s} {(hasN ? n : "")}".TrimEnd() + (y == null ? "" : $"  (treasury {y.Treasury:#,0} cr{(y.Ledger.Count != l0 || y.Treasury != t0 ? $"; ledger: {y.Ledger.LastOrDefault()?.Note}" : "")})");
    }
    string SynSummary(Player p)
    {
        if (SynOf(p.Id) is not { } y) return "Not in a syndicate. syn found NAME, or syn help";
        var l = new List<string> { $"{y.Name} ({y.Id}), owner {Who(y.Owner)?.Name}{(y.Heir != "" ? $", heir {Who(y.Heir)?.Name}" : "")}, {y.Members.Count} members" };
        foreach (var m in y.Members) l.Add($"  {Who(m.Id)?.Name,-14} {m.Id,-5} {(m.Id == y.Owner ? "owner" : m.Roles.Count == 0 ? "member" : string.Join(",", m.Roles)),-12} {(Who(m.Id)?.Online == true ? "online" : "offline")}  may: {string.Join(", ", Perms(PermsOf(y, m.Id)))}");
        l.Add("Settings: " + string.Join("; ", Settings.Select(x => $"{x.key} {Level.Name(y.Levels.GetValueOrDefault(x.key, x.start))}")));
        l.Add($"Treasury {y.Treasury:#,0} cr; Treasurers {y.DayLimit:#,0} cr a day each, second signature over {y.CoSign:#,0} cr, reserve {y.Reserve:#,0} cr, supplies {(y.Supplies ? "paid" : "not paid")}");
        foreach (var x in y.Payouts) l.Add($"  waiting #{x.Id}: {Who(x.By)?.Name} to {Who(x.To)?.Name} {x.Amount:#,0} cr, needs {(x.Needs == "owner" ? "the owner" : "the owner or another Treasurer")}{(x.Why == "" ? "" : $" ({x.Why})")}");
        l.Add($"Bases {SynBases(y).Count(b => !b.Offered)} of {SynBaseCap(y)}, offered {y.Offers.Count}"); return string.Join("\n", l);
    }
    static IEnumerable<string> Perms(int f) { if ((f & Perm.Invite) != 0) yield return "invite"; if ((f & Perm.Remove) != 0) yield return "remove"; if ((f & Perm.Pay) != 0) yield return "pay"; if ((f & Perm.Rules) != 0) yield return "rules"; if ((f & Perm.Bases) != 0) yield return "bases"; if ((f & Perm.BaseOut) != 0) yield return "baseout"; if ((f & Perm.Marks) != 0) yield return "marks"; if ((f & Perm.Stock) != 0) yield return "stock"; if ((f & Perm.Roles) != 0) yield return "roles"; }
}
