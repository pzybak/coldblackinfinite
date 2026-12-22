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

    /// <summary>Works out a base up to now in its own system, whether or not anybody is in that system (<see cref="RunBaseHere"/>).</summary>
    public void RunBase(Module core) => Daylit(core.Frame, () => RunBaseHere(core));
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
