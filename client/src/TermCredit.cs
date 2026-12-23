using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The credit office (mockups TermCredit, TermFinRecord): its Financing tab. While a loan is owed (the starter loan or a financed ship's), what is owed and on which ship, the payment, when it is next due, any arrears and the standing, PAY and PAY IT ALL OFF;
/// for the starter loan its ten terms, for a financed ship the credit record. With the clamps locked, the supervised run on offer in their place (sim/Financing.cs). With nothing owed, the credit record and the terms it would get on a new loan.
/// Insurance is TermCover.cs, Fines TermFines.cs.</summary>
public partial class Ui
{
    List<TermTab> CreditTabs(int on) => new() { new("Financing", on == 0, Finance), new("Insurance", on == 1, Cover), new("Fines", on == 2, FinesPage) };
    string CreditSig() => $"{P.Credits}|{P.Loan.Debt}|{P.Loan.Missed}|{P.Loan.Arrears}|{P.Loan.Shown.Count}|{(int)(W.Now / 60)}|{P.Civic.Fines.Count}|{P.Record.Paid}{P.Record.Missed}{P.Record.Fled}|{P.Run?.Job}|{P.Jobs.Count}";

    void Finance() => Term("finance", "Credit office", () =>
    {
        var d = P.Loan; if (d.Debt <= 0) { FinRecord(); return; }
        var (a, b) = HubBits.Split(_body, 440, 32, 14, 8);
        // what is owed, and on which ship
        var owe = Ux.Col(a, 2); Ux.Money(owe, Math.Ceiling(d.Debt), 40, Ux.Strong, 600, "", 30, 8); var on = d.Starter ? W.Mine(P) : W.Ship_(d.Ship); Ux.Text(owe, on != null ? $"owed on the {on.Name}" : "owed", 15, Ux.Muted);
        var rows = Ux.Col(a, 0); TermBits.LineMoney(rows, "Payment", d.Payment, " every 24 h"); TermBits.Line(rows, "Next due", "in " + Ux.Span(d.NextDue - W.Now));
        if (d.Arrears > 0) TermBits.LineMoney(rows, "Arrears", Math.Ceiling(d.Arrears), "", Ux.Bad); TermBits.Line(rows, "Standing", LoanWord(d), d.Missed > 0 ? Ux.Bad : Ux.Good);
        if (W.Refused(P)) { HubBits.Gap(a, 2); Ux.Para(a, "Sales at the market go to the arrears first.", 14, Ux.Muted); }
        HubBits.Fill(a);
        int due = (int)Math.Ceiling(d.Arrears > 0 ? d.Arrears : Math.Min(d.Payment, d.Debt)), all = (int)Math.Ceiling(d.Debt), pay = Math.Min(due, P.Credits);
        var acts = Ux.Col(a, 8); TermBits.Pay(acts, "Pay", Math.Max(pay, 0), Ux.Kind.Grad, () => M.Send(new CTrade("pay", "", pay)), pay > 0, "Not enough credits", 10, "", false);
        TermBits.Pay(acts, "Pay it all off", -1, Ux.Kind.Secondary, () => M.Send(new CTrade("pay", "", all)), P.Credits >= all, $"{Cr(all)} owed");
        // the right: the run that opens the clamps, the terms of the starter loan, or the record
        if (d.Missed >= 3 && (P.Run != null || W.Fleet(P).Any(W.Clamped))) SupervisedRun(b);
        else if (d.Starter) LoanTerms(b, d);
        else { HubBits.Head(b, "Credit record"); RecordRows(b); }
    }, CreditSig, CreditTabs(0));
    /// <summary>The loan's standing in a word.</summary>
    static string LoanWord(Loan d) => d.Missed switch { 0 => "Good", 1 => "Overdue", 2 => "Delinquent", _ => "Default" };
    /// <summary>The starter loan's ten terms in two columns, ticked when met; how each is met shows on hover.</summary>
    void LoanTerms(VBoxContainer b, Loan d)
    {
        UxIcons2.Add(); var h = Ux.Row(b, 8); HubBits.Head(h, "Terms of the loan"); Ux.Spring(h); Ux.Text(h, $"{d.Shown.Count} of {World.Terms.Length} met", 15, Ux.Muted);
        var al = Ux.Row(b, 0); Ux.Text(al, "Each one met the first time takes ", 15, Ux.Muted); Ux.Money(al, World.Allowance, 15, Ux.Muted, 400, "", 12, 2); Ux.Text(al, " off the debt.", 15, Ux.Muted);
        var g = new GridContainer { Columns = 2 }; g.AddThemeConstantOverride("h_separation", 24); g.AddThemeConstantOverride("v_separation", 0); b.AddChild(g);
        foreach (var t in World.Terms)
        {
            bool ok = d.Shown.Contains(t.Id); var r = Ux.Row(g, 12); r.SizeFlagsHorizontal = SizeFlags.ExpandFill; r.CustomMinimumSize = new(0, 38); r.TooltipText = t.How; r.MouseFilter = MouseFilterEnum.Pass;
            if (ok) Ux.Glyph(r, "perk-ok", 18, Ux.Good, 2.4f).SizeFlagsVertical = SizeFlags.ShrinkCenter; else TermBits.Check(r, false, null, true);
            Ux.Text(r, t.Name, 16, ok ? Ux.Faint : TermBits.Row).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
    }
    /// <summary>The credit record as rows: loans paid off, payments missed, and its rating.</summary>
    void RecordRows(VBoxContainer p)
    {
        var r = P.Record; int k = World.Score(r); var rows = Ux.Col(p, 0); TermBits.Line(rows, "Loans paid off", r.Paid.ToString()); TermBits.Line(rows, "Payments missed", r.Missed.ToString(), r.Missed > 0 ? Ux.Bad : null);
        bool none = r.Paid == 0 && r.Missed == 0 && r.Fled == 0; TermBits.Line(rows, "Rating", none ? "None" : k >= 3 ? "Excellent" : k > 0 ? "Good" : k == 0 ? "Fair" : "Poor", none ? Ux.Muted : k > 0 ? Ux.Good : k == 0 ? TermBits.Row : Ux.Bad);
    }
    /// <summary>Nothing owed (mockup TermFinRecord): the credit record, and the down payment and finance charge it would get on a new loan.</summary>
    void FinRecord()
    {
        var (a, b) = HubBits.Split(_body, 440, 32, 14, 12); Ux.Text(a, "Nothing owed", 30, Ux.Good, 600); HubBits.Head(a, "Credit record"); RecordRows(a);
        if (P.Loan.Released >= 0 && W.Mine(P) != null) { HubBits.Fill(a); TermBits.Pay(a, "Read the title", -1, Ux.Kind.Secondary, Title); }
        HubBits.Head(b, "Current loan pre-approval"); if (HullDef.All.FirstOrDefault(h => h.Price > 0) is not { } hull) return; var o = World.Offer(P.Record, hull);
        var g = new GridContainer { Columns = 2 }; g.AddThemeConstantOverride("h_separation", 10); b.AddChild(g);
        foreach (var (n, v) in new[] { ("Down payment", $"{o.DownPercent}%"), ("Finance charge", $"{o.ChargePercent:0.#}%") }) { var c = TermBits.Card(g, TermBits.Look.Plain, null, new(16, 14)); c.SizeFlagsHorizontal = SizeFlags.ExpandFill; var v2 = Ux.Col(c, 2); Ux.Text(v2, n, 13, Ux.Muted); Ux.Text(v2, v, 24, Ux.Strong, 600); }
    }
    /// <summary>The clamps locked (no mockup; in the style of the others): the supervised run the lender offers, or the one under way, or why there is none.</summary>
    void SupervisedRun(VBoxContainer b)
    {
        HubBits.Head(b, "Supervised run"); var rows = Ux.Col(b, 0);
        if (P.Run is { } run)
        {
            var job = P.Jobs.FirstOrDefault(c => c.Id == run.Job); if (job != null) TermBits.Line(rows, "Cargo", $"{job.Qty} {Items.Get(job.Good).Name.ToLower()}");
            TermBits.Line(rows, "To", W.NameOf(run.To)); TermBits.Line(rows, "Time left", Ux.Span(run.Expires - W.Now), run.Expires - W.Now < 1800 ? Ux.Bad : null); TermBits.LineMoney(rows, "Pays to the arrears", run.Pay); return;
        }
        var o = W.RunOfferFor(P, out var why);
        if (o == null) { Ux.Para(b, why + ".", 15, Ux.Muted); return; }
        TermBits.Line(rows, "Cargo", $"{o.Qty} {Items.Get(o.Good).Name.ToLower()}"); TermBits.Line(rows, "To", W.NameOf(o.To)); TermBits.Line(rows, "Time", Ux.Span(o.Time)); TermBits.LineMoney(rows, "Pays to the arrears", o.Pay);
        HubBits.Fill(b); TermBits.Pay(b, "Take the run", -1, Ux.Kind.Grad, () => M.Send(new CTrade("supervised")));
    }
}
