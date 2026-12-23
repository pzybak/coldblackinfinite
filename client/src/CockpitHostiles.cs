using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Computer-flown ships on the collimated sight: brackets round pirates, scavengers, patrols and navy ships the sensors hold, red for those after this ship, violet for the law;
/// and while a hail is open on this ship, who hailed, what they ask and how long is left, as the radio heard it.</summary>
public partial class ShipView
{
    /// <summary>The lead ship of a wing whose hail is open on this ship, if any.</summary>
    internal static Ship? HailOn(World w, Ship s) => w.Ships.FirstOrDefault(x => x.Foe == s.Id && x.Due > 0 && x.Stance == Stances.Hailing && !x.Destroyed);
    /// <summary>What a hail asks, in the words the radio used: an order to stop, or a sum in cargo or credits.</summary>
    internal static string HailAsk(Ship lead) => lead.Role switch { "police" => "STOP FOR INSPECTION", "navy" => "STOP AND SURRENDER", _ => $"{lead.Demand:#,0} CR IN CARGO{(lead.TakesCredits ? " OR CREDITS" : "")}" };
    static Color RoleColor(Ship x, Ship me) => x.Role is "police" or "navy" ? (x.Foe == me.Id && x.Stance == Stances.Hostile ? CRed : CViolet) : x.Role is "pirate" or "scav" ? CRed : CCyan;
    void Hostiles(Pen p, Func<D3, Vector2?> at, Func<Vector2, bool> on, Quat inv)
    {
        if (!S.D("sensors").Powered) return;
        foreach (var x in _w.Ships)
        {
            if (x.Role == "" || x.Destroyed || x.Super == Sc.On || x.Id == S.Lock || x.SysId != S.SysId) continue; var to = x.Pos - S.Pos; double d = to.Length; if (d > 15000) continue;
            if (at(inv * to.Norm()) is not { } q || !on(q)) continue; var c = RoleColor(x, S); float r = 16;
            foreach (var (sx, sy) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { p.Ln(q.X + sx * r, q.Y + sy * r, q.X + sx * r * 0.45f, q.Y + sy * r, c, 2.5f); p.Ln(q.X + sx * r, q.Y + sy * r, q.X + sx * r, q.Y + sy * r * 0.45f, c, 2.5f); }
            bool flip = q.X > p.W - 300; p.T(Type.Bold, x.Name, q.X + (flip ? -24 : 24), q.Y - 2, 20, c, flip ? 1 : -1); p.T(Type.Text, Dist(d), q.X + (flip ? -24 : 24), q.Y + 20, 18, new Color(c, 0.8f), flip ? 1 : -1);
        }
        if (HailOn(_w, S) is { } lead)
        {
            string a = $"HAIL: {lead.Name.ToUpper()}", b = $"{HailAsk(lead)}, {Math.Max(0, lead.Due - _w.Now):0} S"; var c = lead.Role is "police" or "navy" ? CViolet : CRed;
            float bw = Math.Max(Pen.Len(Type.Bold, a, 34), Pen.Len(Type.Bold, b, 28)) + 48, x = p.W / 2 - bw / 2, y = p.H - 236;   /* above the lock warning, low on the glass where the eye already is */ p.R(x, y, bw, 84, new Color("0a0c0e", 0.55f)); p.R(x, y, 6, 84, c);
            p.T(Type.Bold, a, p.W / 2, y + 38, 34, c, 0); p.T(Type.Bold, b, p.W / 2, y + 72, 28, CInk, 0);
        }
    }
}
