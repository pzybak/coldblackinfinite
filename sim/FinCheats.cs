namespace ColdBlack.Sim;

/// <summary>Debug-game console commands for ship financing (sim/Financing.cs): what is owed and the record, an offer, a financed hull, missed payments and a supervised run, so each can be tried alone.</summary>
public partial class World
{
    string FinCheat(Player p, string[] a)
    {
        var d = p.Loan; var r = p.Record; string sub = a.Length > 1 ? a[1] : "", arg = a.Length > 2 ? a[2] : "";
        string Terms(FinanceOffer o) => $"{o.Hull}: price {o.Price:#,0}, down {o.Down:#,0} ({o.DownPercent}%), owed {o.Owed:#,0} (charge {o.ChargePercent:0.#}%), {o.Payment:#,0} every 24 h for {o.Term}";
        switch (sub)
        {
            case "": case "record":
                if (sub == "record" && a.Length > 4 && int.TryParse(a[2], out var c) && int.TryParse(a[3], out var m) && int.TryParse(a[4], out var f)) { r.Clean = r.Paid = Math.Clamp(c, 0, 99); r.Missed = Math.Clamp(m, 0, 99); r.Fled = Math.Clamp(f, 0, 99); }
                return $"Loan: {(d.Debt <= 0 ? "none" : $"{Math.Ceiling(d.Debt):#,0} owed to {d.Lender}, {d.Payment:#,0} due in {Left(d.NextDue - Now)}, arrears {Math.Ceiling(d.Arrears):#,0}, {d.Standing}{(d.Starter ? ", starter" : $", security {Ship_(d.Ship)?.Name ?? d.Ship}")}{(Frozen(p) ? ", frozen" : "")}")}\n" +
                    $"Record: {r.Paid} paid off, {r.Clean} clean, {r.Missed} missed, {r.Fled} fled (score {Score(r)})\n" + string.Join("\n", HullDef.All.Where(h => h.Price > 0).Select(h => Terms(Offer(r, h)))) +
                    (p.Run is { } run ? $"\nSupervised run: {run.Pay:#,0} to {NameOf(run.To)}, {Left(run.Expires - Now)} left" : "");
            case "offer": return OfferFor(p, arg) is { } o ? Terms(o) + (CantFinance(p, arg) is { } nn ? $"\nNot now: {nn}" : "") : "fin offer HULL (merlin, pelican)";
            case "buy": { if (CantFinance(p, arg) is { } no) return no; Trade(p, new CTrade("finance", arg)); return d.Debt > 0 ? $"Financed. {Math.Ceiling(d.Debt):#,0} owed, {d.Payment:#,0} a day" : "Not financed"; }
            case "miss":
                {
                    if (d.Debt <= 0) return "No loan to miss payments on. fin buy HULL, or debt N"; if (!int.TryParse(arg, out var n) || n < 1) return "fin miss N"; n = Math.Min(n, 30);
                    for (int i = 0; i < n; i++) { d.Missed++; d.Late++; r.Missed++; d.Arrears += d.Payment; d.Debt += d.Payment * 0.1; } return $"{n} missed. {d.Standing}, arrears {Math.Ceiling(d.Arrears):#,0}";
                }
            case "run": { if (RunOfferFor(p, out var why) is not { } ro) return why; Trade(p, new CTrade("supervised")); return $"Supervised run: {ro.Qty} {ro.Good} to {NameOf(ro.To)} for {ro.Pay:#,0}"; }
        }
        return "fin, fin offer HULL, fin buy HULL, fin miss N, fin run, fin record CLEAN MISSED FLED";
    }
}
