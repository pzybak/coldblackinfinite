using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The factions page: what each power thinks of you and why, what that opens or closes, and the fines you owe. Reached from the contracts page.</summary>
public partial class Ui
{
    static Color StepCol(Standing s) => s switch { Standing.Hostile => Red, Standing.Distrusted => Amber, Standing.Trusted or Standing.Honoured => Green, _ => Ink };
    /// <summary>The factions of the system you are in, and any other you have dealings with.</summary>
    IEnumerable<FactionDef> Known() => W.Sys.Sites.Select(s => s.Faction).Concat(P.Civic.Rep.Keys).Concat(P.Civic.Fines.Select(f => f.Faction)).Where(n => n != "").Distinct().Select(Civ.Of).Where(f => f.Lawful);
    /// <summary>What a standing means with a faction, in a line.</summary>
    static string Means(FactionDef f, Standing s, bool wanted)
    {
        var l = new List<string>(); var law = f.Law; if (s == Standing.Hostile) l.Add("its stations refuse you docking");
        if (wanted) l.Add(law.BarsWanted ? "a warrant: its stations refuse you docking and its boards give you no work" : "a warrant: its boards give you no work");
        if (s != Standing.Hostile && !wanted) l.Add(s >= Standing.Trusted ? "its trusted-only jobs are open to you" : "its trusted-only jobs are closed to you");
        var rate = Civ.Rate(s); if (rate != 1) l.Add($"fuel and repairs at {rate * 100:0}% of the list price");
        l.Add(law.Scan <= 0 ? "no customs" : $"customs scan your hold {(wanted || s <= Standing.Distrusted ? 1 : s >= Standing.Trusted ? law.TrustedScan : law.Scan) * 100:0}% of the time");
        return char.ToUpper(l[0][0]) + string.Join("; ", l)[1..] + ".";
    }
    public void Factions() => Show("factions", "Standing", 1060, 700, () =>
    {
        Para(_body, "What each power's stations read off your transponder. Work for a faction raises it; crimes in its space lower it.", Dim, 14);
        foreach (var f in Known())
        {
            Sep(); var s = W.StandingOf(P, f.Name); double rep = W.Rep(P, f.Name); bool wanted = W.Wanted(P, f.Name); var r = Row(); r.CustomMinimumSize = new(0, 54);
            r.AddChild(new TextureRect { Texture = Art.Logo(f.Name), CustomMinimumSize = new(190, 45), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, TextureFilter = TextureFilterEnum.LinearWithMipmaps, SizeFlagsVertical = SizeFlags.ShrinkCenter });
            var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter }; v.AddThemeConstantOverride("separation", -2); r.AddChild(v); L(v, f.Values, Ink, 15); L(v, Means(f, s, wanted), wanted || s == Standing.Hostile ? Red : Dim, 13);
            if (P.Civic.Last.TryGetValue(f.Name, out var why)) L(v, "Last: " + why, Dim, 12);
            var c = new VBoxContainer { CustomMinimumSize = new(190, 0), SizeFlagsVertical = SizeFlags.ShrinkCenter }; r.AddChild(c); L(c, wanted ? "WANTED" : Civ.Word(s).ToUpper(), wanted ? Red : StepCol(s), 18);
            Draw_(c, 180, 14, x => { x.R(0, 5, 180, 4, new("1c2022")); x.R(89, 1, 2, 12, Dim); float at = (float)((rep - Civ.Least) / (Civ.Most - Civ.Least)) * 180; x.R(Math.Min(90, at), 5, Math.Abs(at - 90), 4, StepCol(s)); }, false);
            if (W.Owed(P, f.Name) > 0) Para(_body, $"Fines owed: {Cr(W.Owed(P, f.Name))}. Pay at a credit office.", Red, 14);
        }
        Done();
    }, () => string.Join(",", P.Civic.Rep.Select(x => $"{x.Key}{x.Value:0}")) + P.Civic.Fines.Count + (int)(W.Now / 600));
    /// <summary>The fines block at a credit office: each faction's fines, why and where, and a button to pay them.</summary>
    void Fines(Container into)
    {
        if (P.Civic.Fines.Count == 0) return; into.AddChild(new HSeparator()); L(into, "Fines", Amber, 16);
        foreach (var g in P.Civic.Fines.GroupBy(f => f.Faction))
        {
            int sum = g.Sum(f => f.Amount); bool wanted = W.Wanted(P, g.Key); var r = Row(into); L(r, $"{g.Key}{(wanted ? ", warrant issued" : "")}", wanted ? Red : Ink, 15, true); B(r, $"Pay {Cr(sum)}", () => M.Send(new CTrade("fine", g.Key)), P.Credits >= sum);
            foreach (var f in g) Para(into, $"{Cr(f.Amount)} for {f.Why}, at {f.Where}{(wanted ? "" : $", due in {World.Left(Math.Max(0, f.At + Civ.Grace - W.Now))}")}", Dim, 13);
        }
    }
}
