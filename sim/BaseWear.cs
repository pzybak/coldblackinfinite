namespace ColdBlack.Sim;

/// <summary>Wear: every module of a running base wears a little each day, and once past half worn it does less of whatever it does (a solar array gives less, a drill digs slower, a reactor's most is lower).
/// Spare parts mend a module by hand; a maintenance drone keeps a whole base mended by itself, using steel plate from the refinery's bins.</summary>
public partial class World
{
    // ---- tuning
    /// <summary>Wear a running module takes a day (so about seven weeks from new to worn out); from how worn it starts to work worse; the least it works at when worn out.</summary>
    public const double WearDay = 0.02, WornFrom = 0.5, WornLeast = 0.2;
    /// <summary>What one spare parts mends by hand; what a drone mends an hour; what one steel plate lets it mend.</summary>
    public const double MendParts = 0.5, DroneMend = 0.5 / 24, DroneSteel = 0.25;

    /// <summary>How well a module works for its wear, from 1 down to <see cref="WornLeast"/>.</summary>
    public static double Eff(Module m) => 1 - Math.Clamp((m.Wear - WornFrom) / (1 - WornFrom), 0, 1) * (1 - WornLeast);
    /// <summary>A module's wear in words, for what it says when looked at.</summary>
    public static string Worn(Module m) => m.Wear < 0.15 ? "" : m.Wear < WornFrom ? "showing wear" : $"worn, working at {Eff(m) * 100:0}%";

    /// <summary>A base's modules wear by the seconds it ran.</summary>
    static void Age(List<Module> b, double dt) { foreach (var m in b) if (m.On) m.Wear = Math.Min(1, m.Wear + WearDay * dt / 86400); }
    /// <summary>Whether a drone has a module to mend and steel to mend it with (or some mending in hand).</summary>
    public static bool Mending(List<Module> b, Module d) => b.Any(m => m.Wear >= 0.05) && (d.Part > 0 || b.Any(m => m.Kind == "refinery" && m.Bin.GetValueOrDefault("steel") > 0));
    /// <summary>A drone's work for h hours: the most worn module mended, a steel plate taken from the bins whenever what it has in hand runs out.</summary>
    static void Mend(List<Module> b, Module d, double h)
    {
        double left = DroneMend * h;
        while (left > 1e-9 && b.Where(m => m.Wear >= 0.01).MaxBy(m => m.Wear) is { } m)
        {
            if (d.Part <= 1e-9) { var bin = b.FirstOrDefault(x => x.Kind == "refinery" && x.Bin.GetValueOrDefault("steel") > 0); if (bin == null) break; if (--bin.Bin["steel"] == 0) bin.Bin.Remove("steel"); d.Part += DroneSteel; }
            double k = Math.Min(left, Math.Min(d.Part, m.Wear)); m.Wear -= k; d.Part -= k; left -= k; d.Tend = m.Id;
        }
    }
    /// <summary>Mending a module by hand with spare parts, for <see cref="ModuleAim"/> and <see cref="DoModule"/>.</summary>
    Aim? MendAim(Player p, Module m, string part, string key) => p.InHand == "parts" && m.Wear >= 0.05 && part != "base" ? new(key, $"{m.Def.Name}  {Worn(m)}", "mend with spare parts", 2.0, "", Tool: true) : null;
    bool DoMend(Player p, Module m, string part) { if (p.InHand != "parts" || !p.Has("parts") || m.Wear < 0.05 || part == "base") return false; p.Give("parts", -1); m.Wear = Math.Max(0, m.Wear - MendParts); Event("clunk", p.Id, 1); return true; }
}
