using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The credit office's Insurance tab (mockup TermCover): every ship of the player's wherever she is (the f: blob, <see cref="World.FleetFor"/>), insured or not, her value and what a rebuild would cost, and a week's cover bought or renewed from here (sim/Cover.cs, docs/fleet.md);
/// ships lost under a policy with the excess to pay for the rebuild; on the right what the cover is.</summary>
public partial class Ui
{
    public void Cover() => Term("cover", "Credit office", () =>
    {
        var (a, b) = HubBits.Split(_body, 775, 32, 10, 12); HubBits.Head(a, "Your ships"); var list = Kept(HubBits.Scroll(a, 10, true), "cover"); bool refused = W.Refused(P);
        foreach (var c in W.FleetFor(P))
        {
            var x = World.PolicyOn(P, c.Id); bool live = x != null && W.Covers(x); string id = c.Id;
            var card = TermBits.Card(list, TermBits.Look.Plain, null, new(16, 14)); var r = Ux.Row(card, 16); var v = HubBits.Lines(r, 3);
            ShipName(v, c.Name, c.Model); Ux.Text(v, live ? $"Insured · {CoverLeft(x!.Until - W.Now)} left" : x != null && x.Lost < 0 ? "Cover lapsed" : "Not insured", 14, live ? Ux.Good : Ux.Bad);
            Ux.Text(v, $"Value: {Ux.Cr(c.Value)}" + (live ? $" · Cost to rebuild: {Ux.Cr(x!.Excess)}" + (x.Station != Sid ? $" · at {W.NameOf(x.Station)}" : "") : ""), 13, Ux.Faint);
            TermBits.Side(TermBits.Pay(r, live ? "Renew a week" : "Insure a week", c.Premium, live ? Ux.Kind.Secondary : Ux.Kind.Grad, () => M.Send(new CTrade("insure", id)), !refused && P.Credits >= c.Premium, refused ? $"Service refused. {P.Loan.Lender} has flagged this account" : "Not enough credits"));
        }
        foreach (var x in P.Policies.Where(x => x.Lost >= 0).ToList())
        {   // lost under a policy: the rebuild, for the excess
            string id = x.Ship; var card = TermBits.Card(list, TermBits.Look.Plain, null, new(16, 14)); card.TooltipText = Fitted(x); card.MouseFilter = MouseFilterEnum.Pass; var r = Ux.Row(card, 16); var v = HubBits.Lines(r, 3);
            ShipName(v, x.Name, x.Model); Ux.Text(v, x.Void ? "Lost to the law · void" : $"Lost · {Ux.Ago(W.Now - x.Lost)}", 14, Ux.Bad); Ux.Text(v, $"Value: {Ux.Cr(x.Value)} · Cost to rebuild: {Ux.Cr(x.Excess)}" + (x.Station != Sid ? $" · at {W.NameOf(x.Station)}" : ""), 13, Ux.Faint);
            if (!x.Void) TermBits.Side(TermBits.Pay(r, "Rebuild", x.Excess, Ux.Kind.Grad, () => M.Send(new CTrade("claim", id)), P.Credits >= x.Excess && W.Fleet(P).Count() < World.FleetMax, P.Credits < x.Excess ? "Not enough credits" : $"Up to {World.FleetMax} hulls to a captain"));
        }
        HubBits.Head(b, "Cover"); var t = Ux.Col(b, 10);
        foreach (var s in new[] { "The hull and everything fitted to her. Never the cargo.", $"[b]{World.CoverRate * 100:0}%[/b] of her value buys a week.", $"If she is lost, pay [b]{World.CoverExcess * 100:0}%[/b] at any credit office and she is rebuilt where the policy was bought." }) Rich(t, s, 15);
    }, () => CreditSig() + string.Join(",", P.Policies.Select(x => x.Ship + x.Until + x.Lost)) + string.Join(",", W.FleetFor(P).Select(c => c.Id + c.Value + c.Premium)), CreditTabs(1));
    /// <summary>Time left on a policy: "4d 6h" from a day up, else as everywhere ("17h 40m").</summary>
    static string CoverLeft(double s) => s >= 86400 ? $"{(int)(s / 86400)}d {(int)(s % 86400 / 3600)}h" : Ux.Span(s);
    /// <summary>A ship's name with her hull after it, faint and smaller.</summary>
    static void ShipName(VBoxContainer v, string name, string model) { var nr = Ux.Row(v, 0); Ux.Text(nr, name, 17, Ux.Strong); Ux.Text(nr, $" · {HullDef.Of(model).Name}", 14, Ux.Faint).SizeFlagsVertical = SizeFlags.ShrinkEnd; }
    /// <summary>A wrapping paragraph with [b]bold[/b] words in the strong colour.</summary>
    static RichTextLabel Rich(Container p, string bb, int size, Color? col = null)
    {
        var r = new RichTextLabel { BbcodeEnabled = true, FitContent = true, ScrollActive = false, AutowrapMode = TextServer.AutowrapMode.WordSmart, SizeFlagsHorizontal = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore, Text = bb.Replace("[b]", $"[b][color=#{Ux.Strong.ToHtml(false)}]").Replace("[/b]", "[/color][/b]") };
        r.AddThemeFontOverride("normal_font", Ux.Reg); r.AddThemeFontOverride("bold_font", Ux.Bold); r.AddThemeFontSizeOverride("normal_font_size", size); r.AddThemeFontSizeOverride("bold_font_size", size); r.AddThemeColorOverride("default_color", col ?? new Color("c9d3de")); r.AddThemeConstantOverride("line_separation", 1);
        p.AddChild(r); return r;
    }

    /// <summary>The credit office's Fines tab (no mockup; in the style of the others): each lawful power's fines, why and where, and paying them.</summary>
    public void FinesPage() => Term("fines", "Credit office", () =>
    {
        HubBits.Head(_body, "Fines"); var list = Kept(HubBits.Scroll(_body, 10, true), "fines"); if (P.Civic.Fines.Count == 0) { Ux.Text(list, "No fines.", 16, Ux.Muted); return; }
        foreach (var g in P.Civic.Fines.GroupBy(f => f.Faction))
        {
            int sum = g.Sum(f => f.Amount); bool wanted = W.Wanted(P, g.Key); string fac = g.Key; var card = TermBits.Card(list, TermBits.Look.Plain, null, new(16, 14)); var r = Ux.Row(card, 16);
            TermLogo(r, fac, TermTints.GetValueOrDefault(fac, Ux.Muted), 40, 24); var v = HubBits.Lines(r, 3); var nr = Ux.Row(v, 10); Ux.Text(nr, fac, 17, Ux.Strong); if (wanted) Ux.Chip(nr, "Warrant", Ux.Bad);
            foreach (var f in g) Ux.Text(v, $"{Ux.Cr(f.Amount)} · {f.Why} · {f.Where}" + (wanted ? "" : $" · due in {Ux.Span(f.At + Civ.Grace - W.Now)}"), 13, Ux.Faint);
            TermBits.Side(TermBits.Pay(r, "Pay", sum, Ux.Kind.Grad, () => M.Send(new CTrade("fine", fac)), P.Credits >= sum, "Not enough credits"));
        }
    }, CreditSig, CreditTabs(2));
}
