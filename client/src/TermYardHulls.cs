using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The shipyard's Hulls tab (mockup TermYardHulls): the hulls the yard sells, and the chosen one's hold, mass and whether she lands, with the real financing terms for this player's credit record (sim/Financing.cs, docs/financing.md). Buy outright, or finance with a down payment.</summary>
public partial class Ui
{
    /// <summary>The hull chosen on the Hulls tab.</summary>
    internal string _hull = "";

    internal void YardHulls() => Term("yardhulls", "Shipyard", () =>
    {
        var all = HullDef.All.ToList(); if (all.All(h => h.Id != _hull)) _hull = all.FirstOrDefault(h => h.Price > 0)?.Id ?? all[0].Id; var (a, b) = HubBits.Split(_body, 500, 32, 10, 14);
        HubBits.Head(a, "For sale"); var list = Kept(HubBits.Scroll(a, 10, true), "hulls");
        foreach (var h in all)
        {
            bool on = h.Id == _hull; string id = h.Id; var c = TermBits.Card(list, on ? TermBits.Look.Lit : TermBits.Look.Plain, () => { _hull = id; Refill(); }, new(16, 14)); var r = Ux.Row(c, 16);
            TermBits.Hull(r, on ? Ux.Light : Ux.Muted, 52, 30); var v = HubBits.Lines(r, 2); Ux.Text(v, h.Name, 17, on ? Ux.Light : Ux.Strong); Ux.Text(v, Cap(h.Kind), 13, Ux.Faint);
            if (h.Price > 0) Ux.Money(r, h.Price, 17, TermBits.Row, 600, "", 13, 5); else Ux.Text(r, "second-hand only", 17, Ux.Faint, 600);
        }
        var hull = HullDef.Of(_hull); var hd = Ux.Col(b, 2); Ux.Caps(hd, $"{hull.Kind} · {hull.Mark}", 10, Ux.Muted, 0.16f); Ux.Caps(hd, hull.Name, 24, Ux.Strong, 0.06f);
        var g = new GridContainer { Columns = 2 }; g.AddThemeConstantOverride("h_separation", 28); g.AddThemeConstantOverride("v_separation", 0); b.AddChild(g);
        foreach (var (n, val) in new[] { ("Hold", $"{hull.Hold:0}"), ("Mass", $"{hull.Mass:0} t"), ("Lands on worlds", hull.Feet.Length > 0 ? "yes" : "no") })
        {
            var pc = new PanelContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; pc.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = 7, ContentMarginBottom = 7 }); g.AddChild(pc);
            var r = Ux.Row(pc, 0); Ux.Text(r, n, 16, Ux.Muted).SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(r, val, 16, TermBits.Row);
        }
        if (hull.Price <= 0) return;
        // the terms this player would get
        var o = W.OfferFor(P, hull.Id)!; int score = World.Score(P.Record); var fb = new PanelContainer(); fb.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.A(Ux.Info, 0.05f), Edge = Ux.Line, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 14, ContentMarginBottom = 14 }); b.AddChild(fb);
        var fv = Ux.Col(fb, 10); var fh = Ux.Row(fv, 8); Ux.Caps(fh, "Finance", 10, Ux.Muted, 0.16f); Ux.Spring(fh); if (score != 0) Ux.Text(fh, score > 0 ? "terms from your good record" : "terms from your record", 13, score > 0 ? Ux.Good : Ux.Hot);
        var fr = Ux.Row(fv, 10); VBoxContainer Term_(string t) { var c = Ux.Col(fr, 0); c.SizeFlagsHorizontal = SizeFlags.ExpandFill; c.SizeFlagsStretchRatio = 1; Ux.Text(c, t, 13, Ux.Muted); return c; }
        Ux.Money(Term_("Down payment"), o.Down, 20, Ux.Strong, 600, "", 14, 5); var then = Ux.Money(Term_("Then"), o.Payment, 20, Ux.Strong, 600, "", 14, 5); Ux.Text(then, "/ 24 h", 14, Ux.Muted).SizeFlagsVertical = SizeFlags.ShrinkEnd; Ux.Text(Term_("For"), $"{o.Term} days", 20, Ux.Strong, 600);
        HubBits.Fill(b);
        // buy outright, or finance
        int owned = W.Fleet(P).Count(); string? cant = P.Loan.Debt > 0 ? $"New hulls are sold to clear accounts only. Your balance with {P.Loan.Lender} stands at {Cr(P.Loan.Debt)}" : owned >= World.FleetMax ? $"Up to {World.FleetMax} hulls to a captain" : P.Credits < hull.Price ? "Not enough credits" : null;
        var f = Ux.Row(b, 8); TermBits.Pay(f, "Buy", hull.Price, Ux.Kind.Secondary, () => M.Send(new CTrade("buyship", hull.Id)), cant == null, cant ?? "");
        var no = W.CantFinance(P, hull.Id); TermBits.Pay(f, "Finance", o.Down, Ux.Kind.Grad, () => M.Send(new CTrade("finance", hull.Id)), no == null, no ?? "", 10, " down");
    }, YardSig, YardTabs(2));

    static string Cap(string s) => s.Length == 0 ? s : char.ToUpperInvariant(s[0]) + s[1..];
}
