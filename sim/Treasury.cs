namespace ColdBlack.Sim;

/// <summary>One line of a syndicate's ledger: when, what kind (<see cref="World.LedgerKinds"/>), who did it, who it was for, how much moved and what the treasury held after, and why.</summary>
public class SynEntry { public int Id; public double At; public string Kind = "", By = "", ByName = "", To = "", ToName = "", Note = ""; public long Amount, Balance; }
/// <summary>A payout waiting for a second signature: who asked, who it is for, how much and why, until when it waits, and whether only the owner may sign it ("owner") or the owner or another Treasurer ("").</summary>
public class Payout { public int Id; public string By = "", To = "", Why = "", Needs = ""; public long Amount; public double At, Until; }
/// <summary>A payout a Treasurer made, counted against their limit for a day.</summary>
public class SynSpend { public string By = ""; public double At; public long Amount; }

/// <summary>A syndicate's treasury: members deposit, syndicate bases' freight sales come in and their supplies go out, Treasurers pay members within the owner's limits, and every movement is on a ledger every member reads.
/// Money only moves from one account to another (a player's credits and the treasury), checked so it can never go below nothing or past what a player can hold, so none is made or lost.</summary>
public partial class World
{
    /// <summary>A new syndicate's limits: what a Treasurer may pay out in a day on their own, and the payout over which a second signature is needed.</summary>
    public const int DayLimitStart = 20000, CoSignStart = 10000;
    /// <summary>The most a treasury holds; ledger lines kept; payouts waiting at once; how long one waits for a signature, seconds.</summary>
    public const long TreasuryMost = 2_000_000_000; public const int LedgerMost = 200, PayoutsMost = 8; public const double PayoutWait = 86400;
    public static readonly string[] LedgerKinds = { "deposit", "pay", "request", "denied", "sales", "supplies", "rule", "base", "dissolve" };

    /// <summary>Writes a line on the ledger.</summary>
    void Entry(Syndicate y, string kind, string by, string to, long amount, string note)
    {
        y.Ledger.Add(new() { Id = y.NextEntry++, At = Now, Kind = kind, By = by, ByName = Who(by)?.Name ?? "", To = to, ToName = Who(to)?.Name ?? "", Amount = amount, Balance = y.Treasury, Note = note });
        if (y.Ledger.Count > LedgerMost) y.Ledger.RemoveRange(0, y.Ledger.Count - LedgerMost);
    }
    static string Why(string s) => new string((s ?? "").Where(c => !char.IsControl(c)).Take(80).ToArray()).Trim();
    /// <summary>What a member has paid out on their own in the last day.</summary>
    static long SpentToday(Syndicate y, string id, double now) => y.Spent.Where(x => x.By == id && x.At > now - 86400).Sum(x => x.Amount);
    static string Cr(long n) => $"{n:#,0} cr";

    void TreasuryCmd(Player p, Syndicate? y, CSyn c)
    {
        if (y == null) return; long n = c.N;
        switch (c.What)
        {
            case "deposit":
                {
                    if (n <= 0) return; if (n > p.Credits) { Tell(p, "You do not have that much"); return; } if (y.Treasury + n > TreasuryMost) { Tell(p, "The treasury cannot hold that much"); return; }
                    p.Credits -= (int)n; y.Treasury += n; y.Given[p.Id] = y.Given.GetValueOrDefault(p.Id) + n; Event("cash", p.Id, 1); Entry(y, "deposit", p.Id, "", n, Why(c.S));
                    SynRadio(y, $"{p.Name} put {Cr(n)} in the treasury{(Why(c.S) is { Length: > 0 } w ? $": {w}" : "")}. It holds {Cr(y.Treasury)}"); break;
                }
            case "payout": PayOut(p, y, c.Id, n, Why(c.S)); break;
            case "approve": Approve(p, y, c.N); break;
            case "deny":
                {
                    if (y.Payouts.FirstOrDefault(a => a.Id == c.N) is not { } a || !(p.Id == y.Owner || p.Id == a.By || Can(y, p.Id, Perm.Pay))) return; y.Payouts.Remove(a);
                    Entry(y, "denied", p.Id, a.To, a.Amount, a.By == p.Id ? "withdrawn" : $"refused, asked by {Who(a.By)?.Name}"); SynTell(y, Perm.Pay, $"{p.Name} {(a.By == p.Id ? "withdrew" : "refused")} the payout of {Cr(a.Amount)} to {Who(a.To)?.Name}"); break;
                }
            case "limit": case "cosign":
                {
                    if (y.Owner != p.Id || n < 0 || n > 1_000_000_000) return; if (c.What == "limit") y.DayLimit = (int)n; else y.CoSign = (int)n;
                    Entry(y, "rule", p.Id, "", 0, c.What == "limit" ? $"Treasurers may pay out {Cr(n)} a day on their own" : $"payouts over {Cr(n)} need a second signature"); SynTell(y, Perm.Pay, y.Ledger[^1].Note); break;
                }
            case "reserve":
                {
                    if (!Can(y, p.Id, Perm.Rules) || n < 0 || n > TreasuryMost) return; y.Reserve = (int)Math.Min(n, int.MaxValue); Entry(y, "rule", p.Id, "", 0, $"Treasurers' payouts leave at least {Cr(y.Reserve)} in the treasury"); SynTell(y, Perm.Pay, y.Ledger[^1].Note); break;
                }
            case "supplies":
                {
                    if (!Can(y, p.Id, Perm.Rules)) return; y.Supplies = c.N != 0; Entry(y, "rule", p.Id, "", 0, y.Supplies ? "the freight hand's supplies for syndicate bases are paid from the treasury" : "the treasury pays for no supplies"); SynTell(y, Perm.Bases | Perm.Pay, y.Ledger[^1].Note); break;
                }
        }
    }
    /// <summary>A payout to a member. The owner pays at once. A Treasurer pays at once within the limits; past them, or to themselves, it waits for a second signature (<see cref="Approve"/>).</summary>
    void PayOut(Player p, Syndicate y, string to, long n, string why)
    {
        if (!Can(y, p.Id, Perm.Pay) || n <= 0 || y.Members.All(m => m.Id != to) || Who(to) is not { } q) return; if (n > y.Treasury) { Tell(p, $"The treasury holds {Cr(y.Treasury)}"); return; } if ((long)q.Credits + n > int.MaxValue) { Tell(p, $"{q.Name} cannot hold that much"); return; }
        if (p.Id == y.Owner) { Move(y, p.Id, "", q, n, why); return; }
        bool self = to == p.Id, big = n > y.CoSign, over = SpentToday(y, p.Id, Now) + n > y.DayLimit, low = y.Treasury - n < y.Reserve;
        if (!self && !big && !over && !low) { Move(y, p.Id, "", q, n, why); return; }
        if (y.Payouts.Count >= PayoutsMost) { Tell(p, "Too many payouts are waiting for a signature"); return; }
        var a = new Payout { Id = y.NextEntry, By = p.Id, To = to, Amount = n, Why = why, At = Now, Until = Now + PayoutWait, Needs = over || low ? "owner" : "" }; y.Payouts.Add(a);
        string because = string.Join(", ", new[] { self ? "it is to yourself" : "", big ? $"it is over {Cr(y.CoSign)}" : "", over ? $"it passes your {Cr(y.DayLimit)} a day" : "", low ? $"it leaves less than the {Cr(y.Reserve)} reserve" : "" }.Where(x => x != ""));
        Entry(y, "request", p.Id, to, n, $"{why}{(why == "" ? "" : "; ")}waits for {(a.Needs == "owner" ? "the owner" : "the owner or another Treasurer")}: {because}");
        SynTell(y, Perm.Pay, $"{p.Name} asks to pay {Cr(n)} to {q.Name}{(why == "" ? "" : $" ({why})")}. It needs {(a.Needs == "owner" ? "the owner's" : "a second")} signature"); Tell(p, $"The payout waits for a second signature: {because}");
    }
    /// <summary>A second signature on a waiting payout: the owner's always; another Treasurer's (not the one who asked, nor the one paid) when it is within the asker's limit and the reserve. Everything is checked again before the money moves.</summary>
    void Approve(Player p, Syndicate y, int id)
    {
        if (y.Payouts.FirstOrDefault(a => a.Id == id) is not { } a) return; bool owner = p.Id == y.Owner;
        if (!owner && (!Can(y, p.Id, Perm.Pay) || p.Id == a.By || p.Id == a.To || a.Needs == "owner" || SpentToday(y, a.By, Now) + a.Amount > y.DayLimit || y.Treasury - a.Amount < y.Reserve)) return;
        if (y.Members.All(m => m.Id != a.To) || Who(a.To) is not { } q || a.Amount > y.Treasury || (long)q.Credits + a.Amount > int.MaxValue || !Can(y, a.By, Perm.Pay) && a.By != y.Owner) { y.Payouts.Remove(a); Entry(y, "denied", p.Id, a.To, a.Amount, "could no longer be paid"); return; }
        y.Payouts.Remove(a); Move(y, a.By, p.Id, q, a.Amount, a.Why);
    }
    /// <summary>Moves money from the treasury to a member, on the ledger, counted against the payer's limit (not the owner's).</summary>
    void Move(Syndicate y, string by, string signed, Player q, long n, string why)
    {
        y.Treasury -= n; q.Credits += (int)n; y.Given[q.Id] = y.Given.GetValueOrDefault(q.Id) - n; if (by != y.Owner) y.Spent.Add(new() { By = by, At = Now, Amount = n }); Event("cash", q.Id, 1);
        Entry(y, "pay", by, q.Id, -n, why + (signed != "" && signed != by ? $"{(why == "" ? "" : "; ")}signed by {Who(signed)?.Name}" : ""));
        SynTell(y, Perm.Pay, $"{Who(by)?.Name} paid {Cr(n)} to {q.Name}{(why == "" ? "" : $" ({why})")}. The treasury holds {Cr(y.Treasury)}"); Tell(q, $"{y.Name} paid you {Cr(n)} from the treasury{(why == "" ? "" : $": {why}")}");
    }
    /// <summary>Money a syndicate base earned goes into the treasury (up to what it can hold), on the ledger.</summary>
    long SynEarn(Syndicate y, long n, string note) { n = Math.Clamp(n, 0, TreasuryMost - y.Treasury); if (n <= 0) return 0; y.Treasury += n; Entry(y, "sales", "", "", n, note); return n; }
    /// <summary>What the treasury will spend on a syndicate base's supplies now: nothing unless its rules allow it.</summary>
    public long SupplyBudget(Syndicate y) => y.Supplies ? y.Treasury : 0;
    /// <summary>Supplies for a syndicate base paid from the treasury, on the ledger.</summary>
    void SynSpend(Syndicate y, long n, string note) { if (n <= 0) return; y.Treasury -= n; Entry(y, "supplies", "", "", -n, note); }

    /// <summary>Ends a syndicate. The treasury is split among the members by what each put in less what each was paid (members who are owed nothing by that count share evenly if nobody is); what rounding leaves goes to the owner.
    /// Each syndicate base goes back to the member who built or handed it over, if still a member, else to the owner; extractors on no base go to the owner.</summary>
    void Dissolve(Syndicate y, string why)
    {
        foreach (var core in Modules.Where(m => m.Kind == "core" && m.Owner == y.Id).ToList()) RunBase(core); foreach (var r in Rigs.Where(r => r.Owner == y.Id).ToList()) SettleIn(r);
        var ms = y.Members.OrderBy(m => m.Since).ThenBy(m => m.Id, StringComparer.Ordinal).ToList(); var w = ms.Select(m => Math.Max(0, y.Given.GetValueOrDefault(m.Id))).ToList(); long all = w.Sum(); if (all <= 0) { w = ms.Select(_ => 1L).ToList(); all = ms.Count; }
        long left = y.Treasury; var boss = Who(y.Owner) ?? Who(ms[0].Id);
        for (int i = 0; i < ms.Count; i++) { if (Who(ms[i].Id) is not { } q || q == boss) continue; long share = (long)((Int128)y.Treasury * w[i] / all); share = Math.Min(share, int.MaxValue - (long)q.Credits); if (share <= 0) continue; q.Credits += (int)share; left -= share; Event("cash", q.Id, 1); Tell(q, $"{y.Name} is dissolved: {Cr(share)} from the treasury is yours"); }
        if (boss != null && left > 0) { long f = Math.Min(left, int.MaxValue - (long)boss.Credits); boss.Credits += (int)f; left -= f; Event("cash", boss.Id, 1); Tell(boss, $"{y.Name} is dissolved: {Cr(f)} from the treasury is yours"); }
        y.Treasury = left; Entry(y, "dissolve", y.Owner, "", 0, why);
        foreach (var core in Modules.Where(m => m.Kind == "core" && m.Owner == y.Id).ToList()) { var to = y.Members.Any(m => m.Id == core.From) ? core.From : boss?.Id ?? ms[0].Id; GiveBase(core, to); }
        foreach (var r in Rigs.Where(r => r.Owner == y.Id)) { r.Owner = boss?.Id ?? ms[0].Id; r.OwnerName = OwnerNameOf(r.Owner); }
        foreach (var m in Modules.Where(m => m.Owner == y.Id)) { m.Owner = boss?.Id ?? ms[0].Id; m.OwnerName = OwnerNameOf(m.Owner); }   /* modules joined to no core */
        foreach (var m in ms) if (Who(m.Id) is { } q) { q.SynFound = false; if (q.Online) Event("chat", q.Id, -1, $"{y.Name}\n{why}. The syndicate is no more"); }
        Syndicates.Remove(y); Resyn();
    }
}
