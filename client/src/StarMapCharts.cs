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
}
