using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Factions tab: each lawful power with its mark, the step of your standing and a bar, and marks for fines owed and a warrant; the chosen one at the right with its name as a heading, the step and number, the bar across all five steps, what your standing opens and closes there, and the fines you owe it.</summary>
public partial class Ui
{
    string _fac = "";
    /// <summary>A step's colour on the new pages.</summary>
    static Color StepInk(Standing s) => s switch { Standing.Hostile => Ux.Bad, Standing.Distrusted => Ux.Hot, Standing.Trusted => Ux.Good, Standing.Honoured => new("9fe0bd"), _ => Ux.Sub };
    /// <summary>Where a standing sits on a bar of a given width, -100 at the left.</summary>
    static float At(double rep, float w) => w * (float)((Math.Clamp(rep, Civ.Least, Civ.Most) - Civ.Least) / (Civ.Most - Civ.Least));

    /// <summary>Opens Factions with a power chosen.</summary>
    public void Factions(string pick) { _fac = pick; Factions(); }
    public void Factions() => Show("factions", "Factions", 0, 0, () =>
    {
        UxIcons2.Add(); var all = Civ.All.Where(f => f.Lawful).ToList(); if (all.All(f => f.Name != _fac)) _fac = all.FirstOrDefault(f => f.Name == W.FactionAt(W.StationOf(P) ?? ""))?.Name ?? all.FirstOrDefault(f => W.Owed(P, f.Name) > 0)?.Name ?? all[0].Name;
        var (a, b) = HubSplit(470, 10, 20); b.GetParent<HBoxContainer>().CustomMinimumSize = new(0, HubNoKeys);
        foreach (var f in all)
        {
            bool on = f.Name == _fac; double rep = W.Rep(P, f.Name); var st = W.StandingOf(P, f.Name); var col = StepInk(st);
            var box = Ux.Item(a, on, () => { _fac = f.Name; Refill(); }, null, new(14, 12)); if (!on) ((CutBox)box.GetThemeStylebox("panel")).Edge = Ux.Soft; var r = Ux.Row(box, 14); Logo(r, f.Name, 46, 28);
            var v = Ux.Col(r, 6); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; v.SizeFlagsVertical = SizeFlags.ShrinkCenter; var t = Ux.Row(v, 8); Ux.Text(t, f.Name, 17, Ux.Strong, 600).SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Caps(t, Civ.Word(st), 9, col, 0.14f);
            v.AddChild(new Drawn { CustomMinimumSize = new(0, 5), SizeFlagsHorizontal = SizeFlags.ExpandFill, D = d => { float w = d.Size.X, m = w / 2, x = At(rep, w); d.DrawRect(new(0, 0, w, 5), Ux.Well); d.DrawRect(new(m, -2, 1, 9), Ux.Edge); d.DrawRect(new(Math.Min(m, x), 0, Math.Abs(x - m), 5), col); } });
            var marks = Ux.Row(r, 6); marks.CustomMinimumSize = new(44, 0); marks.Alignment = BoxContainer.AlignmentMode.End;
            if (W.Owed(P, f.Name) > 0) { var g = Ux.Glyph(marks, "warn", 18, Ux.Hot, 2); g.MouseFilter = MouseFilterEnum.Pass; g.TooltipText = "Fines owed"; }
            if (W.Wanted(P, f.Name)) { var g = Ux.Glyph(marks, "ban", 18, Ux.Bad, 2); g.MouseFilter = MouseFilterEnum.Pass; g.TooltipText = "Warrant"; }
        }
        FactionDetail(b, Civ.Of(_fac));
    }, () => _fac + string.Join(",", P.Civic.Rep.Select(x => $"{x.Key}{x.Value:0}")) + "|" + string.Join(",", P.Civic.Fines.Select(f => $"{f.Faction}{f.Amount}{W.Wanted(P, f.Faction)}")) + (int)(W.Now / 60));

    void FactionDetail(VBoxContainer b, FactionDef f)
    {
        double rep = W.Rep(P, f.Name); var st = W.StandingOf(P, f.Name); var col = StepInk(st); bool wanted = W.Wanted(P, f.Name);
        var hd = Ux.Row(b, 20); Logo(hd, f.Name, 76, 46); Ux.Caps(hd, f.Name, 24, Ux.Strong, 0.08f);
        var sv = Ux.Col(b, 8); var line = Ux.Row(sv, 0); Ux.Text(line, Civ.Word(st), 22, col, 600); Ux.Text(line, $" · {rep:0}", 16, Ux.Muted).SizeFlagsVertical = SizeFlags.ShrinkEnd;
        float[] ticks = { At(Civ.HostileAt, 1), At(Civ.DistrustedAt, 1), At(Civ.TrustedAt, 1), At(Civ.HonouredAt, 1) };
        sv.AddChild(new Drawn { CustomMinimumSize = new(0, 10), SizeFlagsHorizontal = SizeFlags.ExpandFill, D = d =>
        {
            float w = d.Size.X, m = w / 2, x = At(rep, w); d.DrawRect(new(0, 0, w, 10), Ux.Well); d.DrawRect(new(0, -3, 1, 16), Ux.Edge);
            for (int i = 3; i >= 1; i--) d.DrawRect(new(Math.Min(m, x) - i * 1.5f, -i * 1.5f, Math.Abs(x - m) + i * 3, 10 + i * 3), Ux.A(col, 0.07f)); d.DrawRect(new(Math.Min(m, x), 0, Math.Abs(x - m), 10), col);
            foreach (var k in ticks) d.DrawRect(new(Mathf.Round(k * w), -3, 1, 16), new("4a5a6c"));
        } });
        var steps = new Drawn { CustomMinimumSize = new(0, 14), SizeFlagsHorizontal = SizeFlags.ExpandFill }; var fw = Ux.Wide(9, 0.12f); sv.AddChild(steps);
        steps.D = d =>
        {
            float w = d.Size.X; var cells = new (Standing s, float x0, float x1, HorizontalAlignment al)[] { (Standing.Hostile, 0, 0.25f, HorizontalAlignment.Left), (Standing.Distrusted, 0.25f, 0.425f, HorizontalAlignment.Left), (Standing.Neutral, 0.425f, 0.575f, HorizontalAlignment.Center), (Standing.Trusted, 0.575f, 0.75f, HorizontalAlignment.Right), (Standing.Honoured, 0.75f, 1, HorizontalAlignment.Right) };
            foreach (var (s, x0, x1, al) in cells) d.DrawString(fw, new(x0 * w, fw.GetAscent(9)), Civ.Word(s).ToUpperInvariant(), al, (x1 - x0) * w, 9, s == st ? col : Ux.Faint);
        };
        var grid = new GridContainer { Columns = 2 }; grid.AddThemeConstantOverride("h_separation", 10); grid.AddThemeConstantOverride("v_separation", 10); b.AddChild(grid);
        foreach (var (text, icon, c) in Perks(f, st, wanted))
        {
            var pc = Ux.Item(grid, false, null, null, new(14, 12)); pc.SizeFlagsHorizontal = SizeFlags.ExpandFill; ((CutBox)pc.GetThemeStylebox("panel")).Fill = Ux.A(Colors.White, 0.03f); ((CutBox)pc.GetThemeStylebox("panel")).Edge = Ux.Line;
            var r = Ux.Row(pc, 12); Ux.Glyph(r, icon, 22, c, 1.8f); Ux.Text(r, text, 16, TalkText);
        }
        var fines = P.Civic.Fines.Where(x => x.Faction == f.Name).OrderBy(x => x.At).ToList(); if (fines.Count == 0) return;
        var fv = Ux.Col(b, 8); Ux.Caps(fv, "Fines owed", 10, Ux.Muted, 0.16f);
        foreach (var fi in fines)
        {
            bool late = W.Now - fi.At >= Civ.Grace; var pc = Ux.Item(fv, false, null, null, new(14, 12)); var bx = (CutBox)pc.GetThemeStylebox("panel"); bx.Fill = Ux.A(Ux.Hot, 0.06f); bx.Edge = Ux.A(late ? Ux.Bad : Ux.Hot, 0.35f);
            var r = Ux.Row(pc, 14); var why = fi.Why.Length > 0 ? char.ToUpper(fi.Why[0]) + fi.Why[1..] : fi.Why; var t = Ux.Text(r, fi.Where != "" ? $"{why} · {fi.Where}" : why, 16, TalkText); t.SizeFlagsHorizontal = SizeFlags.ExpandFill; t.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; t.CustomMinimumSize = new(1, 0);
            Ux.Money(r, fi.Amount, 18, Ux.Hot, 600, "", 15, 5);
            if (late) { var g = Ux.Glyph(r, "ban", 15, Ux.Bad, 2); g.MouseFilter = MouseFilterEnum.Pass; g.TooltipText = "Warrant"; } else Ux.IconText(r, "clock", Ux.Span(fi.At + Civ.Grace - W.Now), 15, Ux.Muted, 13, 5);
        }
    }
    /// <summary>What your standing opens and closes with a faction, each as a tile: docking, customs, the price of fuel and repairs, and its trusted-only work.</summary>
    static List<(string text, string icon, Color c)> Perks(FactionDef f, Standing s, bool wanted)
    {
        var l = new List<(string, string, Color)>(); var law = f.Law;
        bool barred = s == Standing.Hostile || wanted && law.BarsWanted; l.Add(barred ? ("Docking refused", "perk-no", Ux.Bad) : ("Docking allowed", "perk-ok", Ux.Good));
        double scan = law.Scan <= 0 ? 0 : wanted || s <= Standing.Distrusted ? 1 : s >= Standing.Trusted ? law.TrustedScan : law.Scan;
        l.Add(law.Scan <= 0 ? ("No customs", "perk-customs", Ux.Good) : scan <= 0 ? ("No customs spot checks", "perk-customs", Ux.Good) : scan >= 1 ? ("Every hold scanned", "perk-customs", Ux.Hot) : ($"Holds spot-checked, {scan * 100:0}%", "perk-customs", Ux.Muted));
        var rate = Civ.Rate(s); l.Add(($"Fuel and repairs at {rate * 100:0}%", "perk-fuel", rate < 1 ? Ux.Good : rate > 1 ? Ux.Hot : Ux.Muted));
        l.Add(wanted ? ("No work while wanted", "perk-jobs", Ux.Bad) : s >= Standing.Trusted ? ("Trusted-only jobs open", "perk-jobs", Ux.Good) : ("Trusted-only jobs closed", "perk-jobs", Ux.Muted));
        return l;
    }
}
