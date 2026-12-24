using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The cartographers' guild desk (mockup TermGuild), on the contracts terminal of a station that has one (<see cref="World.Guild"/>): the pilot's unsold surveys with a box to tick on each, the worlds seen and landed on and what each pays
/// (one somebody else charted first greyed, with who, and paying less), SELL for those ticked; the chosen system's worlds, landings, whether it sells fuel and its first survey; and how many systems the pilot has claimed.</summary>
public partial class Ui
{
    /// <summary>The survey chosen, and the boxes the player has ticked or cleared (a survey nobody has charted starts ticked, one charted by somebody else clear).</summary>
    internal string _survey = ""; internal readonly Dictionary<string, bool> _sell = new();

    public void GuildDesk() => Term("guild", "Contracts", () =>   /* the contracts terminal's title on every tab, so the tabs never move */
    {
        var vs = P.Surveys.Where(v => W.Stars.Get(v.Star) != null).OrderByDescending(W.SurveyValue).ToList(); if (vs.All(v => v.Star != _survey)) _survey = vs.FirstOrDefault()?.Star ?? "";
        bool Taken(Survey v) => W.Discovered.ContainsKey(v.Star); bool Ticked(Survey v) => _sell.TryGetValue(v.Star, out var t) ? t : !Taken(v);
        var (a, b) = HubBits.Split(_body, 600, 32, 4, 14);
        var hd = Cols(a, 6); foreach (var (t, w) in new[] { ("", 26), ("Surveys", 0), ("Worlds", 70), ("Landed", 70), ("Pays", 90) }) Fix(Ux.Caps(hd, t, 9, Ux.Faint, 0.14f), w); Ux.Rule(a);
        Control? chosen = null; var list = Kept(HubBits.Scroll(a, 0, true), "guild", () => chosen); if (vs.Count == 0) Ux.Text(list, "No unsold surveys.", 16, Ux.Muted);
        foreach (var v in vs)
        {
            bool on = v.Star == _survey, taken = Taken(v), tick = Ticked(v); string id = v.Star; var s = W.Stars.Get(v.Star)!;
            var c = TermBits.Card(list, on ? TermBits.Look.Lit : TermBits.Look.Faint, () => { _survey = id; Refill(); }, new(12, 10)); if (!on) ((CutBox)c.GetThemeStylebox("panel")).Edge = Colors.Transparent; else chosen = c;
            c.GuiInput += e => { if (e.IsActionPressed("ui_accept")) { _sell[id] = !tick; Refill(); c.AcceptEvent(); } };
            var r = Cols(c, 0); var box = new Control { CustomMinimumSize = new(26, 18), MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.PointingHand, SizeFlagsVertical = SizeFlags.ShrinkCenter }; r.AddChild(box);
            TermBits.Check(box, tick); box.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Ux.Clicked?.Invoke(); _sell[id] = !tick; Refill(); box.AcceptEvent(); } };
            var nv = Ux.Col(r, 0); nv.SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(nv, s.Name, 16, taken ? Ux.Faint : on ? Ux.Light : TermBits.Row); Ux.Text(nv, StarType(s) + (taken ? $" · charted by {W.Discovered[v.Star].By}" : ""), 13, Ux.Faint);
            Fix(Ux.Text(r, v.Seen.Count.ToString(), 15, TermBits.Row), 70); Fix(Ux.Text(r, v.Landed.Count.ToString(), 15, TermBits.Row), 70);
            var pay = Ux.Money(r, W.SurveyValue(v), 16, taken ? Ux.Muted : TermBits.Row, 600, "", 12, 4); pay.CustomMinimumSize = new(90, 0); pay.Alignment = BoxContainer.AlignmentMode.End; pay.SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
        var sell = vs.Where(Ticked).ToList(); HubBits.Gap(a, 10);
        TermBits.Pay(a, $"Sell {sell.Count}", sell.Sum(W.SurveyValue), Ux.Kind.Grad, () => { foreach (var v in sell) { _sell.Remove(v.Star); M.Send(new CTrade("charts", v.Star)); } }, sell.Count > 0 && !W.Refused(P), W.Refused(P) ? $"Service refused. {P.Loan.Lender} has flagged this account" : "Nothing ticked");
        // the system chosen
        if (vs.FirstOrDefault(v => v.Star == _survey) is { } sv)
        {
            var star = W.Stars.Get(sv.Star)!; var hv = Ux.Col(b, 2); Ux.Caps(hv, star.Kind.BlackHole ? StarType(star) : StarType(star) + " star", 10, Ux.Muted, 0.16f); Ux.Caps(hv, star.Name, 21, Ux.Strong, 0.05f);
            var rows = Ux.Col(b, 0); int worlds = Math.Max(sv.Seen.Count, StarSystem.Sketch(star).Bodies.Count - 1); W.Discovered.TryGetValue(sv.Star, out var d);
            TermBits.Line(rows, "Worlds seen", $"{sv.Seen.Count} of {worlds}", null, 16, 7); TermBits.Line(rows, "Landed on", sv.Landed.Count.ToString(), null, 16, 7); TermBits.Line(rows, "Fuel sold", W.Stars.Fuelled(star) ? "Yes" : "No", null, 16, 7);
            TermBits.Line(rows, "First survey", d != null ? $"{d.By} · {Ux.Day(d.At)}" : "Uncharted", d != null ? null : Ux.Light, 16, 7);
        }
        HubBits.Fill(b); var cl = Ux.Row(b, 8); Ux.Text(cl, "Systems claimed:", 15, Ux.Muted).SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(cl, W.Discovered.Values.Count(x => x.By == P.Name).ToString(), 15, TermBits.Row);
    }, () => BoardSig() + P.Surveys.Count + W.Discovered.Count + _survey + string.Join(",", _sell.Select(x => x.Key + x.Value)), BoardTabs(3));
    /// <summary>"M-type", from the star's class; a white dwarf or the black hole by name.</summary>
    static string StarType(Star s) => s.Kind.BlackHole ? "Black hole" : s.Kind.Dwarf ? "White dwarf" : $"{s.Kind.Letter}-type";
}
