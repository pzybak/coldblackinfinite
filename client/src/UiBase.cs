using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A base core's console: who may come onto the base. Anyone else is warned on coming near, and fined for trespass where a faction's law holds (sim/Trespass.cs).</summary>
public partial class Ui
{
    void BaseLeave(int id) => Show("base", "Base core", 760, 480, () =>
    {
        if (W.Modules.FirstOrDefault(m => m.Id == id && m.Kind == "core") is not { } core) { Para(_body, "The console has no base to show.", Dim, 14); Done(); return; }
        L(_body, core.Name, Amber, 20); var law = W.LawOn(core.Frame);
        Para(_body, law == "" ? "Nobody's law holds on this ground. Anyone without leave who comes near is warned off, and nothing more." : $"{Civ.Of(law).Name} law holds on this ground. Anyone without leave who comes near is warned off, and fined for trespass if they stay.", Dim, 14);
        var seen = new HashSet<string>(); Head("Leave to come onto the base");
        foreach (var (pid, name) in Seats().Select(s => (s.Id, s.Name)).Concat(core.Allow.Select(a => (a, W.Who(a)?.Name ?? a))))
        {
            if (pid == P.Id || !seen.Add(pid)) continue; var r = Row(); L(r, name, Ink, 16, true);
            if (P.Crew.Contains(pid)) { L(r, "crew: always", Green, 14, false, 190); continue; }
            bool on = core.Allow.Contains(pid); L(r, on ? "has leave" : "no leave", on ? Green : Dim, 14, false, 90); B(r, on ? "Take back" : "Give leave", () => M.Send(new CItem("leave", $"{core.Id}:{pid}", on ? 0 : 1)), true, 110);
        }
        if (seen.Count == 0) Para(_body, "Nobody else is here to give leave to.", Dim, 14);
        Para(_body, "Your crew have leave on every base and claim of yours. Leave given here also opens your claims round extractors.", Dim, 13); Done();
    }, () => (W.Modules.FirstOrDefault(m => m.Id == id) is { } c ? string.Join(",", c.Allow) : "") + "|" + string.Join(",", Seats().Select(s => s.Id)) + string.Join(",", P.Crew));
}
