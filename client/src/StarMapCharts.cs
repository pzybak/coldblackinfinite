using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What the chart knows of a star: a faction's own space is charted; a wild star is known only by its light and whether it sells fuel until somebody sells the guild a survey of it, and then by who did.</summary>
public partial class Ui
{
    string ChartLine(Star s)
    {
        string fuel = W.Stars.Fuelled(s) ? "Sells fuel." : "No fuel sold."; var mine = P.Surveys.FirstOrDefault(v => v.Star == s.Id);
        if (W.Discovered.TryGetValue(s.Id, out var d)) return $"Charted by {d.By}, {d.Seen.Count} world{(d.Seen.Count == 1 ? "" : "s")} known, {d.Landed.Count} surveyed on the ground. {fuel}";
        if (!s.Claim.IsWild) return $"Charted by its claimants. {fuel}";
        return mine != null ? $"Uncharted: your survey, {mine.Seen.Count} world{(mine.Seen.Count == 1 ? "" : "s")} scanned, not yet sold. {fuel}" : $"Uncharted. Nothing is known of it but its light. {fuel}";
    }
    /// <summary>A charted system's stations and what their markets trade in, from the chart (never run), with the age of any price list heard from them. An uncharted one shows nothing here.</summary>
    void ChartSites(Container side, Star s)
    {
        if (W.ChartedSites(s.Id) is not { } sts) return; if (sts.Count == 0) { Para(side, "No stations charted.", Dim, 13); return; }
        foreach (var st in sts.Take(8))
        {
            var heard = W.Prices.GetValueOrDefault(st.Id); string what = Economy.Makes(st.Type) is { Length: > 0 } t ? string.Join(", ", t.Take(5).Select(g => Items.Get(g).Name.ToLower())) : "";
            Para(side, $"{st.Name}: {st.Type.ToLower()}{(st.Faction != "" ? $", {Civ.Of(st.Faction).Short}" : "")}{(what != "" ? $". Sells {what}" : "")}{(heard != null ? $". Prices heard {World.Left(W.Now - heard.At)} ago" : "")}.", Ink, 13);
        }
        if (sts.Count > 8) Para(side, $"... and {sts.Count - 8} more.", Dim, 13);
    }
}
