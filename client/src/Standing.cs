using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Standing in words and colours, and the fines block of the credit office. The hub's Factions tab is HubFactions.cs.</summary>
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
    // the Factions tab of the hub: HubFactions.cs
}
