namespace ColdBlack.Sim;

public partial class Ship
{
    /// <summary>The crew of her trip: players who are the owner's crew and have been aboard since she last left a station or the ground. Kept by <see cref="World"/>.</summary>
    public List<string> Hands = new();
    /// <summary>The split the owner has set, by player id: an even share (1) for anybody not named, 0 to <see cref="World.MostShare"/>. It comes into force when she next leaves a station or the ground; until then it is pending (where it differs from <see cref="Split"/>).</summary>
    public Dictionary<string, int> Shares = new();
    /// <summary>The split in force for this trip: what she earns is paid by it. Fixed from <see cref="Shares"/> each time she leaves a station or lifts off, so it cannot be changed just before a sale or a payout.</summary>
    public Dictionary<string, int> Split = new();
    /// <summary>Whether she was out (not docked, not landed) when last looked at: a change from in to out is a departure.</summary>
    public bool Away;
}

public partial class Contract
{
    /// <summary>The ship whose split it was taken under, or empty (taken alone, or before the split was kept); and that split, by player id: it pays by it, to those of it still with her.</summary>
    public string Signed = ""; public Dictionary<string, int> Split = new();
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
    static int ShareOf(Ship s, string id) => Math.Clamp(s.Split.GetValueOrDefault(id, 1), 0, MostShare);
    /// <summary>The split the owner has set that is not in force yet, or null when it is the same as the one in force.</summary>
    public static Dictionary<string, int>? Pending(Ship s) => Same(s.Shares, s.Split) ? null : s.Shares;
    static bool Same(Dictionary<string, int> a, Dictionary<string, int> b) => a.Count == b.Count && a.All(x => b.TryGetValue(x.Key, out var v) && v == x.Value);
    /// <summary>Every tick on the server: a ship that has just left a station or lifted off takes the owner's split into force for the trip, and says so to those aboard if it changed.</summary>
    void Departures()
    {
        foreach (var s in Ships)
        {
            bool away = s.Dock == DockState.Free && !s.Landed && !s.Destroyed; if (away == s.Away) continue; s.Away = away; if (!away || Same(s.Shares, s.Split)) continue;
            s.Split = new(s.Shares); var line = $"Crew shares in force for this trip of {s.Name}: {SplitLine(s, s.Split)}"; foreach (var q in OnShip(s)) Tell(q, line);
        }
    }
    /// <summary>A split as a line: each of the owner and the crew of her trip with their shares.</summary>
    string SplitLine(Ship s, Dictionary<string, int> split) => string.Join(", ", new[] { s.Owner }.Concat(s.Hands.Where(h => h != s.Owner)).Distinct().Select(id => $"{Who(id)?.Name ?? id} {Math.Clamp(split.GetValueOrDefault(id, 1), 0, MostShare)}"));
    /// <summary>The owner and everybody aboard her or of the crew of her trip, to be told of her shares.</summary>
    IEnumerable<Player> OnShip(Ship s) => People.Where(q => q.Id == s.Owner || s.Hands.Contains(q.Id) || RoomOf(q).ship == s).Distinct();
    /// <summary>Pays money earned: split among the party of the ship it was earned with (that ship, or the one the player shares now), or all to the player if they are alone or with no ship.
    /// Each share is rounded down and what is left over goes to the one paid, so the shares add up to the whole.</summary>
    public void Earn(Player p, int amount, string what, Ship? via = null, Contract? job = null)
    {
        if (amount <= 0) return; var s = via ?? CrewShip(p); var party = s == null ? null : Party(s);
        if (job is { Signed.Length: > 0 }) { s = Ship_(job.Signed) ?? s; party = s == null ? null : Party(s).Where(x => job.Split.ContainsKey(x.p.Id)).Select(x => (x.p, Math.Clamp(job.Split[x.p.Id], 0, MostShare))).ToList(); }   /* a contract pays by the split it was accepted under, to those of it still with her */
        int all = party?.Sum(x => x.share) ?? 0;
        if (party == null || party.Count < 2 || all <= 0 || party.All(x => x.p != p)) { p.Credits += amount; Event("cash", p.Id, 1); return; }
        int left = amount; foreach (var (q, share) in party) { if (q == p) continue; int n = (int)((long)amount * share / all); if (n <= 0) continue; q.Credits += n; left -= n; Event("cash", q.Id, 1); Tell(q, $"Crew share from {s!.Name}: {n:#,0} cr of {amount:#,0} cr, {what}"); }
        p.Credits += left; Event("cash", p.Id, 1); Tell(p, $"{amount:#,0} cr shared among {party.Count} aboard {s!.Name}: {left:#,0} cr to you");
    }
    /// <summary>The owner sets a player's share of what her ship earns (the ship she flies). It is pending until she next leaves a station or lifts off; everybody aboard is told.</summary>
    void SetShare(Player p, string id, int n)
    {
        if (Mine(p) is not { } s || Who(id) is not { } q || n is < 0 or > MostShare) return; if (n == 1) s.Shares.Remove(id); else { if (s.Shares.Count >= 64 && !s.Shares.ContainsKey(id)) return; s.Shares[id] = n; }
        var line = $"{p.Name} set {q.Name}'s share of what {s.Name} earns to {n}. In force now: {SplitLine(s, s.Split)}. {(Pending(s) is { } next ? $"From her next departure: {SplitLine(s, next)}" : "Nothing pending")}";
        foreach (var x in OnShip(s)) Tell(x, line);
    }
    /// <summary>When a contract is taken: the split in force on the ship its taker shares, kept with it, so it pays by that split however the shares change later.</summary>
    void Sign(Player p, Contract c, Ship? via = null)
    {
        var s = via != null && (via.Owner == p.Id || CrewOf(p, via.Owner)) ? via : CrewShip(p); c.Split = new(); if (s == null) { c.Signed = ""; return; } c.Signed = s.Id;
        foreach (var (q, share) in Party(s)) c.Split[q.Id] = share; c.Split.TryAdd(p.Id, ShareOf(s, p.Id));
    }
}
