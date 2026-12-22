namespace ColdBlack.Sim;

/// <summary>Ground machines in every system: rovers, extractors and bases work in any star's system exactly as at home.
/// While their system sleeps they keep going the cheap way they always have: an extractor's work is worked out from when it was last touched, a base works itself out once a minute under the sun where it truly stands, a parked rover charges and a hired one is fetched when its deposit runs out.
/// Only what needs somebody there stops: a base computer's program, and the people in wrecks.</summary>
public partial class World
{
    /// <summary>Bodies of a sleeping system where they are now, worked out once for each moment they are wanted.</summary>
    sealed class SleepClock { public double At = double.NaN; public D3[] Bodies = Array.Empty<D3>(); }

    /// <summary>Does something in the system a ground frame (or site, or ship) is in. A sleeping system's bodies stand where they were when it fell asleep; for the time of this its clock is set to now, so the sun over a base is where it truly is, then put back, so ships left drifting there still keep their place by what they were near.</summary>
    void Daylit(string frame, Action a)
    {
        var id = SysOf(frame); if (id == SysHere && _here.Awake || Mirror) { a(); return; }
        var was = _here; var x = Build(id); _here = x; D3[]? keep = null; double at = 0;
        if (!x.Awake && x.BodyAt != Now) { var c = x.Bag<SleepClock>("sleepclock"); if (c.At != Now) { c.Bodies = x.Sys.Positions(Now); c.At = Now; } keep = x.BodyNow; at = x.BodyAt; x.BodyNow = c.Bodies; x.BodyAt = Now; }
        try { a(); } finally { if (keep != null) { x.BodyNow = keep; x.BodyAt = at; } _here = was; }
    }
    /// <summary>Does something in the system a frame is in, with that system's clock as it stands, then goes back.</summary>
    T InSysOf<T>(string frame, Func<T> f) { var was = _here; Enter(SysOf(frame)); try { return f(); } finally { _here = was; } }
    void InSysOf(string frame, Action a) => InSysOf(frame, () => { a(); return 0; });

    // ---- tuning: how long a sleeping system's ground keeps working
    /// <summary>The longest a sleeping system's ground machines work on with nobody in it, seconds: a week, so a player's bases keep going while they are away at other stars (the user's call). They work by the same rules as awake, a minute at a time; past the week they stand still and the time is left out.
    /// They can make no more asleep than awake: the freight hand does not call while its system sleeps (frozen prices could pay more than live ones) and sells what it holds when somebody comes, and what a base makes is bounded by its own machines and stores.</summary>
    public const double GroundAwake = 7 * 86400;
    /// <summary>Whether a frame's system has slept longer than its ground machines keep working.</summary>
    public bool Stilled(string frame) => !Mirror && Systems.TryGetValue(SysOf(frame), out var x) && !x.Awake && Now - x.Slept > GroundAwake;
    /// <summary>The moment the ground machines of a frame's system have worked up to: now, or when they stood still in a long sleep.</summary>
    public double GroundNow(string frame) => !Mirror && Systems.TryGetValue(SysOf(frame), out var x) && !x.Awake ? Math.Min(Now, x.Slept + GroundAwake) : Now;
    /// <summary>A system about to wake: its extractors' work is written down up to when they stood still, so the rest of a long sleep is left out.</summary>
    void Rested(SysState x) { if (Mirror || Now - x.Slept <= GroundAwake) return; foreach (var r in Rigs) if (SysOf(r.Site) == x.Id) Settle(r); }

    /// <summary>Works out a base up to now in its own system, whether or not anybody is in that system (<see cref="RunBaseHere"/>); in a system asleep longer than <see cref="GroundAwake"/> it stands still and the time is dropped.</summary>
    public void RunBase(Module core) { if (Stilled(core.Frame)) { core.At = Now; return; } Daylit(core.Frame, () => RunBaseHere(core)); }
    /// <summary>An extractor's work written into the books, in its own system.</summary>
    RigNow SettleIn(Rig r) => InSysOf(r.Site, () => Settle(r));

    /// <summary>Once a tick, at its end: the ground machines of every system, sleeping or not. (Hab locks run every tick everywhere, base computers only where somebody is: see the tick.) All of this is cheap enough to keep going everywhere.</summary>
    void Grounds() { var was = _here; if (_scan % 60 == 29 && !Mirror) { Charge(1); Hires(); } Rounds(); Bases(); _here = was; }
}

public partial class World
{
    /// <summary>The key a slot's turns are saved under: home's slots by themselves ("wk0"), as they always were; another system's with its id ("s1/wk0").</summary>
    string TurnKey(string slot) => SysHere == StarSystem.Home ? slot : Sys.Ref(slot);
    /// <summary>The current system's slots and how many times each has been replaced.</summary>
    IEnumerable<(string slot, int turn)> TurnsHere() { foreach (var (k, t) in Turns) { var sys = StarSystem.SystemOf(k); if (sys == "" ? SysHere == StarSystem.Home : sys == SysHere) yield return (StarSystem.Local(k), t); } }
}

public partial class World
{
    /// <summary>Where a base's freight hand would sell so much of a good, and what it would pay: the station of the base's own system (the current one) that pays best, at that station's price for the lot, less the hand's cut (it pays <see cref="FreightSells"/> of what a good is worth where a station pays its usual price). Null where no station there buys it.</summary>
    public (string station, int pay)? FreightOffer(string good, int n) { var best = Econ.Stations.Where(s => s.Target.ContainsKey(good)).Select(s => ((string?)s.Id, v: s.SellValue(good, n))).DefaultIfEmpty().MaxBy(x => x.v); return best.Item1 == null ? null : (best.Item1, (int)(best.v * FreightSells / 0.94)); }
    /// <summary>What the freight hand charges for so much of a good it brings, and where it buys it: the station of the base's own system (the current one) that sells the lot cheapest from its shelves, at that station's price, plus its cut (<see cref="FreightBuys"/> of what the good costs there before the station's margin). At list price plus its cut where no station there has that many.</summary>
    public (string? station, int cost) FreightPrice(string good, int n) { var best = Econ.Stations.Where(s => s.Target.ContainsKey(good) && s.Stock.GetValueOrDefault(good) >= n).Select(s => ((string?)s.Id, v: s.BuyCost(good, n))).DefaultIfEmpty().MinBy(x => x.Item1 == null ? long.MaxValue : x.v); return best.Item1 == null ? (null, (int)(Items.Get(good).Price * FreightBuys * n)) : (best.Item1, (int)(best.v * FreightBuys / 1.04)); }
    /// <summary>The freight hand buys so much of a good for a base, as many as the owner's credits run to (up to n), from the station's shelves. How many it bought and what they cost.</summary>
    (int n, int cost) BuyFreight(string good, int n, int credits)
    {
        for (; n > 0; n--) { var (st, c) = FreightPrice(good, n); if (c > credits) continue; if (st != null) Econ.St(st).Stock[good] -= n; return (n, c); }
        return (0, 0);
    }
    /// <summary>The freight hand sells so much of a good at the best station of the base's system, which takes it into its stock; at list price, less its cut, where none buys it. What it paid.</summary>
    int SellFreight(string good, int n) { if (FreightOffer(good, n) is not var (st, pay)) return (int)(Items.Get(good).Price * FreightSells * n); var s = Econ.St(st); s.Stock[good] = s.Stock.GetValueOrDefault(good) + n; return pay; }
}
