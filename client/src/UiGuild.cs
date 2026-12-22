using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The cartographers' guild, on the contracts terminal of a station that has a guild desk: the pilot's unsold surveys of uncharted systems, each sold on its own so any can be kept secret, or all at once.</summary>
public partial class Ui
{
    void Guild()
    {
        if (!W.Guild(Sid)) { if (P.Surveys.Count > 0) Para(_body, $"Cartographers' guild: no desk here. {P.Surveys.Count} unsold survey{(P.Surveys.Count > 1 ? "s" : "")} aboard.", Dim, 13); return; }
        Head("Cartographers' guild"); if (P.Surveys.Count == 0) { Para(_body, "No unsold surveys. The guild buys surveys of systems in the wild that nobody has charted; the first to sell one puts their name on it.", Dim, 14); return; }
        var t = Row(); L(t, "System", Dim, 13, true); Num(t, "worlds", 70, Dim, 13); Num(t, "landed", 70, Dim, 13); Num(t, "", 90, Dim, 13); L(t, "", Dim, 13, false, 110);
        foreach (var v in P.Surveys.OrderByDescending(W.SurveyValue).ToList())
        {
            var s = W.Stars.Get(v.Star); if (s == null) continue; bool taken = W.Discovered.TryGetValue(v.Star, out var d); var q = Row();
            L(q, taken ? $"{s.Name}, charted by {d!.By}" : $"{s.Name}, uncharted", taken ? Dim : Ink, 14, true); Num(q, $"{v.Seen.Count}", 70, Ink, 14); Num(q, $"{v.Landed.Count}", 70, Ink, 14); Num(q, Cr(W.SurveyValue(v)), 90, Amber, 14);
            B(q, "Sell", () => M.Send(new CTrade("charts", v.Star)), true, 110);
        }
        var all = Row(); B(all, $"Sell all ({Cr(P.Surveys.Sum(W.SurveyValue))})", () => M.Send(new CTrade("charts", "")), true, 220);
        Para(_body, "A survey not sold stays yours, and secret, until somebody else sells that system first.", Dim, 13);
    }
}
