using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Syndicate tab's Treasury page: what it holds and a deposit; paying a member (Treasurers and the owner); the rules, each changed only by whoever may; payouts waiting for a second signature; and the ledger, filtered by in, out or a member.</summary>
public partial class Ui
{
    string _tDeposit = "", _tTo = "", _tAmount = "", _tWhy = "", _tFilter = "all", _tEdit = "";

    void SynTreasury(Container page, SynView v, Syndicate y)
    {
        var (a, b) = HubBits.Split(page, 440, 34, 10, 8); bool owner = y.Owner == P.Id, pay = World.Can(y, P.Id, Perm.Pay), rules = World.Can(y, P.Id, Perm.Rules);
        // what it holds
        var hold = new PanelContainer(); hold.AddThemeStyleboxOverride("panel", new CutBox { Grad = true, Fill = Ux.A(Ux.Amber, 0.1f), Fill2 = Ux.A(Ux.Amber, 0.02f), Edge = Ux.A(Ux.Amber, 0.35f), ContentMarginLeft = 18, ContentMarginRight = 18, ContentMarginTop = 16, ContentMarginBottom = 14 }); a.AddChild(hold);
        var hc = Ux.Col(hold, 2); HubBits.Head(hc, "Treasury"); Ux.Money(hc, y.Treasury, 34, Ux.Light, 600, "", 26, 8);
        var dep = Ux.Row(a, 8); Ux.Field(dep, "Amount", _tDeposit, t => _tDeposit = t, "", t => SynDeposit(), 15, 12); HubBits.Big(dep, "Deposit", Ux.Kind.Secondary, SynDeposit);
        if (pay)
        {   // pay a member
            HubBits.Gap(a, 2); HubBits.Head(a, "Pay a member"); if (y.Members.All(m => m.Id != _tTo)) _tTo = y.Members.FirstOrDefault(m => m.Id != P.Id)?.Id ?? P.Id;
            var r1 = Ux.Row(a, 8); HubBits.Drop(r1, SynName(_tTo), _hub, () => v.Mates.Select(m => (m.Id == P.Id ? "You" : m.Name, Ux.Body, (Action)(() => { _tTo = m.Id; Refill(); }), false)).ToList());
            var amt = Ux.Field(r1, "Amount", _tAmount, t => _tAmount = t, "", null, 15, 12); ((Control)amt.GetParent().GetParent()).CustomMinimumSize = new(140, 0); ((Control)amt.GetParent().GetParent()).SizeFlagsHorizontal = SizeFlags.Fill;
            var r2 = Ux.Row(a, 8); Ux.Field(r2, "Why (shown in the ledger)", _tWhy, t => _tWhy = t, "", t => SynPay(), 15, 80); HubBits.Big(r2, "Pay", Ux.Kind.Grad, SynPay);
        }
        // the rules
        HubBits.Gap(a, 2); HubBits.Head(a, "Rules"); var rl = Ux.Col(a, 0);
        SynRule(rl, "cosign", "Second signature over", y.CoSign, owner); SynRule(rl, "limit", "A Treasurer pays a day, at most", y.DayLimit, owner); SynRule(rl, "reserve", "Always keep", y.Reserve, rules);
        var sup = SynRuleRow(rl, "Pay bases' supplies"); Ux.Text(sup, y.Supplies ? "Yes" : "No", 15, new Color("e1e7ee")); if (rules) Ux.IconBtn(sup, "edit", "Change", () => M.Send(new CSyn("supplies", "", "", y.Supplies ? 0 : 1)), Ux.Kind.Ghost, 22);
        // waiting for a second signature
        if (y.Payouts.Count > 0) HubBits.Head(b, "Waiting for a second signature");
        foreach (var w in y.Payouts)
        {
            var box = Ux.Item(b, true, null, Ux.Info, new(14, 10)); var r = Ux.Row(box, 12); var t = HubBits.Lines(r, 1); var top = Ux.Row(t, 4); Ux.Money(top, w.Amount, 16, Ux.Strong, 600, "", 12, 2); Ux.Text(top, $"to {SynName(w.To)}", 16, Ux.Strong);
            var why = new List<string> { $"Asked by {SynName(w.By)}" }; if (w.Why != "") why.Add(w.Why); if (w.Amount > y.CoSign) why.Add("over the second-signature line"); if (w.To == w.By) why.Add("to themselves"); if (w.Needs == "owner") why.Add("for the owner"); why.Add($"{Ux.Span(w.Until - W.Now)} left");
            var wl = Ux.Text(t, string.Join(" · ", why), 13, Ux.Muted); wl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; wl.CustomMinimumSize = new(1, 0);
            bool sign = owner || pay && P.Id != w.By && P.Id != w.To && w.Needs != "owner"; bool refuse = owner || P.Id == w.By || pay;
            if (sign) HubBits.Small(r, "Sign", Ux.Kind.Grad, () => M.Send(new CSyn("approve", "", "", w.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            if (refuse) HubBits.Small(r, P.Id == w.By && !owner ? "Withdraw" : "Refuse", Ux.Kind.Danger, () => M.Send(new CSyn("deny", "", "", w.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        // the ledger
        if (y.Payouts.Count > 0) HubBits.Gap(b, 0); var lh = Ux.Row(b, 4); HubBits.Head(lh, "Ledger"); Ux.Spring(lh);
        foreach (var (id, name) in new[] { ("all", "All"), ("in", "In"), ("out", "Out") }) SynFilterBtn(lh, name, _tFilter == id, () => { _tFilter = id; Refill(); });
        Button? mb = null; mb = SynFilterBtn(lh, (y.Members.Any(m => m.Id == _tFilter) ? SynName(_tFilter) : "Member") + " ▾", y.Members.Any(m => m.Id == _tFilter), () => HubBits.Menu(_hub, mb!, v.Mates.Select(m => (m.Id == P.Id ? "You" : m.Name, Ux.Body, (Action)(() => { _tFilter = m.Id; Refill(); }), false)).ToList(), 190));
        var list = HubBits.Scroll(b, 0, true);
        foreach (var e in Enumerable.Reverse(y.Ledger).Where(e => _tFilter switch { "all" => true, "in" => e.Amount > 0, "out" => e.Amount < 0, var id => e.By == id || e.To == id }))
        {
            var row = Ux.Row(list, 10); var bx = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = 7, ContentMarginBottom = 7 };
            var pc = new PanelContainer(); pc.AddThemeStyleboxOverride("panel", bx); list.AddChild(pc); row.Reparent(pc, false);
            bool today = Math.Floor(e.At / 86400) == Math.Floor(W.Now / 86400); var tm = Ux.Text(row, today ? Ux.Date(e.At)[^5..] : Ux.Day(e.At), 13, Ux.Faint); tm.CustomMinimumSize = new(90, 0); tm.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var (title, sub) = SynLedgerLine(e); var t = Ux.Col(row, 0); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(t, title, 15, new Color("e1e7ee")); if (sub != "") { var sl = Ux.Text(t, sub, 13, Ux.Muted); sl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; sl.CustomMinimumSize = new(1, 0); }
            var amt = Ux.Text(row, e.Amount > 0 ? $"+ {Ux.Cr(e.Amount)}" : e.Amount < 0 ? $"\u2212 {Ux.Cr(-e.Amount)}" : "", 15, e.Amount > 0 ? Ux.Good : Ux.Bad); amt.CustomMinimumSize = new(90, 0); amt.HorizontalAlignment = HorizontalAlignment.Right; amt.SizeFlagsVertical = SizeFlags.ShrinkBegin;
            var bal = Ux.Text(row, e.Amount != 0 ? Ux.Cr(e.Balance) : "", 15, Ux.Muted); bal.CustomMinimumSize = new(90, 0); bal.HorizontalAlignment = HorizontalAlignment.Right; bal.SizeFlagsVertical = SizeFlags.ShrinkBegin;
        }
    }
    /// <summary>A member's name by id, "you" for this player.</summary>
    string SynName(string id) => id == P.Id ? "You" : Syn.Mates.FirstOrDefault(m => m.Id == id)?.Name ?? W.Who(id)?.Name ?? "?";
    /// <summary>A ledger line's two lines of words.</summary>
    static (string, string) SynLedgerLine(SynEntry e)
    {
        string Cap(string s) => s == "" ? s : char.ToUpper(s[0]) + s[1..]; string Dot(string a, string b) => a == "" ? b : b == "" ? a : $"{a} · {b}"; string pair = e.ToName != "" ? $"{e.ByName} \u2192 {e.ToName}" : e.ByName;
        return e.Kind switch
        {
            "deposit" => ("Deposit", Dot(e.ByName, e.Note)), "pay" => ("Paid out", Dot(pair, e.Note)), "request" => ("Payout asked", Dot(pair, e.Note)), "denied" => ("Payout refused", Dot(pair, e.Note)),
            "sales" => ("Freight hand: sold", Cap(e.Note)), "supplies" => ("Bases' supplies", Cap(e.Note)), "rule" => ("Rule", Dot(e.ByName, e.Note)), "base" => ("Base", Cap(e.Note)), "dissolve" => ("Dissolved", Cap(e.Note)), _ => (Cap(e.Kind), Cap(e.Note)),
        };
    }
    Button SynFilterBtn(Container p, string text, bool on, Action a)
    {
        var b = Ux.Btn(p, text, Ux.Kind.Ghost, a, true, 9, new(9, 5), 0.12f); var lit = new StyleBoxFlat { BgColor = Ux.A(Ux.Amber, 0.14f), ContentMarginLeft = 9, ContentMarginRight = 9, ContentMarginTop = 5, ContentMarginBottom = 5 };
        if (on) foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, lit); foreach (var s in new[] { "font_color", "font_focus_color" }) b.AddThemeColorOverride(s, on ? Ux.Light : Ux.Muted); b.AddThemeColorOverride("font_hover_color", on ? Ux.Light : Ux.Body); return b;
    }
    /// <summary>A rule's row: its name, then what is put in it.</summary>
    HBoxContainer SynRuleRow(Container p, string name)
    {
        var pc = new PanelContainer(); var bx = new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = 6, ContentMarginBottom = 6 }; pc.AddThemeStyleboxOverride("panel", bx); p.AddChild(pc); pc.CustomMinimumSize = new(0, 36);
        var r = Ux.Row(pc, 8); Ux.Text(r, name, 15, Ux.Muted).SizeFlagsHorizontal = SizeFlags.ExpandFill; return r;
    }
    /// <summary>A sum rule, its pencil opening a field for whoever may change it.</summary>
    void SynRule(Container p, string key, string name, long v, bool may)
    {
        var r = SynRuleRow(p, name);
        if (_tEdit == key && may)
        {
            var e = new LineEdit { Text = Ux.Cr(v), CustomMinimumSize = new(120, 0), Alignment = HorizontalAlignment.Right, SelectAllOnFocus = true }; e.AddThemeFontSizeOverride("font_size", 15); r.AddChild(e); e.CallDeferred(Control.MethodName.GrabFocus);
            e.TextSubmitted += t => { long n = HubBits.Num(t); _tEdit = ""; if (n >= 0) M.Send(new CSyn(key, "", "", (int)Math.Min(n, 1_000_000_000))); Refill(); }; e.FocusExited += () => { if (_tEdit == key) { _tEdit = ""; CallDeferred(nameof(Refill)); } }; return;
        }
        Ux.Money(r, v, 15, new Color("e1e7ee"), 400, "", 12, 6); if (may) Ux.IconBtn(r, "edit", "Change", () => { _tEdit = key; Refill(); }, Ux.Kind.Ghost, 22);
    }
    void SynDeposit() { long n = HubBits.Num(_tDeposit); if (n <= 0) return; M.Send(new CSyn("deposit", "", "", (int)Math.Min(n, int.MaxValue))); _tDeposit = ""; Refill(); }
    void SynPay() { long n = HubBits.Num(_tAmount); if (n <= 0 || _tTo == "") return; M.Send(new CSyn("payout", _tTo, _tWhy.Trim(), (int)Math.Min(n, int.MaxValue))); _tAmount = _tWhy = ""; Refill(); }
}
