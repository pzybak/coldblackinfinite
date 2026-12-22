namespace ColdBlack.Sim;

public partial class Ship
{
    /// <summary>The crew of her trip: players who are the owner's crew and have been aboard since she last left a station or the ground. Kept by <see cref="World"/>.</summary>
    public List<string> Hands = new();
    /// <summary>The owner's shares of what she earns, by player id: an even share (1) for anybody not named. 0 to <see cref="World.MostShare"/>.</summary>
    public Dictionary<string, int> Shares = new();
}

/// <summary>Crew pay: contract pay and sales made with a ship are split among the people with her, the owner and the crew of her trip, by shares the owner sets (even unless she says otherwise).
/// A share only goes to somebody who is aboard, or was aboard since she last set out and is still near her; nothing is paid twice, and the shares add up to the whole.</summary>
public partial class World
{
    public const int MostShare = 10;
    /// <summary>How near her the crew of her trip must be to share what she earns while they are off her (at a station's desk, or walking a city from her landing), metres.</summary>
    public const double CrewReach = 20000;

    /// <summary>Twice a second: who is aboard which ship. A ship out in space keeps as her crew only those aboard; docked or on the ground she keeps those who came with her as well, while they walk about.</summary>
    void Crews()
    {
        var on = new Dictionary<string, Ship>(); foreach (var q in People) { if (q.Dead) continue; Enter(SysOf(q)); if (RoomOf(q).ship is { Destroyed: false } s && CrewOf(q, s.Owner)) on[q.Id] = s; }
        foreach (var s in Ships)
        {
            if (s.Destroyed || s.Owner == "") { s.Hands.Clear(); continue; } bool away = s.Dock == DockState.Free && !s.Landed;
            s.Hands.RemoveAll(h => on.TryGetValue(h, out var x) ? x != s : away || Who(h) is not { } q || !CrewOf(q, s.Owner));
            foreach (var (id, x) in on) if (x == s && !s.Hands.Contains(id)) s.Hands.Add(id);
        }
    }
    /// <summary>Whether a player is with a ship now, to share what she earns: aboard her, or the owner or one of the crew of her trip and near her in her system.</summary>
    bool With(Player q, Ship s)
    {
        if (!q.Online || q.Dead || s.Destroyed) return false; if (RoomOf(q).ship == s) return q.Id == s.Owner || CrewOf(q, s.Owner);
        if (q.Id != s.Owner && !(s.Hands.Contains(q.Id) && CrewOf(q, s.Owner)) || SysOf(q) != s.SysId || s.SysId != SysHere || q.Frame == "") return false;
        var (fp, _, fr, _) = FramePose(q.Frame); return (fp + fr * q.Pos - s.Pos).LengthSq < CrewReach * CrewReach;
    }
    /// <summary>The ship whose earnings a player shares now: the one they are aboard, else the one whose trip they are crew of, else their own if they are near her.</summary>
    public Ship? CrewShip(Player p)
    {
        if (RoomOf(p).ship is { } a && (a.Owner == p.Id || CrewOf(p, a.Owner))) return a;
        foreach (var s in Ships) if (s.Hands.Contains(p.Id) && With(p, s)) return s;
        return Mine(p) is { } m && With(p, m) ? m : null;
    }
    /// <summary>Who shares what a ship earns now, and their shares: the owner and the crew of her trip who are with her.</summary>
    public List<(Player p, int share)> Party(Ship s)
    {
        var l = new List<(Player, int)>(); if (Who(s.Owner) is { } o && With(o, s)) l.Add((o, ShareOf(s, o.Id)));
        foreach (var h in s.Hands) if (h != s.Owner && Who(h) is { } q && With(q, s)) l.Add((q, ShareOf(s, h))); return l;
    }
    static int ShareOf(Ship s, string id) => Math.Clamp(s.Shares.GetValueOrDefault(id, 1), 0, MostShare);
    /// <summary>Pays money earned: split among the party of the ship it was earned with (that ship, or the one the player shares now), or all to the player if they are alone or with no ship.
    /// Each share is rounded down and what is left over goes to the one paid, so the shares add up to the whole.</summary>
    public void Earn(Player p, int amount, string what, Ship? via = null)
    {
        if (amount <= 0) return; var s = via ?? CrewShip(p); var party = s == null ? null : Party(s); int all = party?.Sum(x => x.share) ?? 0;
        if (party == null || party.Count < 2 || all <= 0 || party.All(x => x.p != p)) { p.Credits += amount; Event("cash", p.Id, 1); return; }
        int left = amount; foreach (var (q, share) in party) { if (q == p) continue; int n = (int)((long)amount * share / all); if (n <= 0) continue; q.Credits += n; left -= n; Event("cash", q.Id, 1); Tell(q, $"Crew share from {s!.Name}: {n:#,0} cr of {amount:#,0} cr, {what}"); }
        p.Credits += left; Event("cash", p.Id, 1); Tell(p, $"{amount:#,0} cr shared among {party.Count} aboard {s!.Name}: {left:#,0} cr to you");
    }
    /// <summary>The owner sets a player's share of what her ship earns (the ship she flies).</summary>
    void SetShare(Player p, string id, int n)
    {
        if (Mine(p) is not { } s || Who(id) is not { } q || n is < 0 or > MostShare) return; if (n == 1) s.Shares.Remove(id); else { if (s.Shares.Count >= 64 && !s.Shares.ContainsKey(id)) return; s.Shares[id] = n; }
        Tell(p, $"{q.Name}: {n} share{(n == 1 ? "" : "s")} of what {s.Name} earns");
    }
}
