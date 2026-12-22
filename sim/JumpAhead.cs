using System.Text.Json;
namespace ColdBlack.Sim;

/// <summary>Work done ahead for the system a ship is charging her jump drive to reach, so that arriving costs nobody else on the server a hitch.
/// The drive charges for <see cref="JumpDrive.Charge"/> seconds, and the tick she jumps on (and so the tick her destination wakes on) is known from the start.
/// <list type="bullet">
/// <item>A system nobody has built yet is made on a worker thread: the system from its star, its first ten hours of economy (<see cref="Primer"/>, which reads nothing but the system) and the stars within its boards' reach. When she jumps the result is taken (waited for if it is not ready) and used only if it was made for the same minute; otherwise the system is made then, as it always was.</item>
/// <item>A system asleep is caught up a few of its five-minute steps a tick (<see cref="CatchUp"/>), with the clock set to the moment it will wake. What those steps read outside the system is noted first and must be the same when it wakes: how many of its traders are in other systems' books, which systems are built, and the supply jobs people hold to its stations. Traders it sends to other stars are held and sent on when it wakes; one bound for a system not built stops the steps there. Its landings and news need nothing else, and the boards it marks as no longer read are marked again on waking. The rest is done when she arrives.
/// The books as they were before are kept: they are what a save holds, and they are put back if the system wakes at any other moment than foreseen, if anything noted has changed, or if a trader from another star has been sent in for a time already stepped past.</item>
/// </list>
/// Either way the system comes out exactly as if all of it had been done on the tick she arrived (tests "work done ahead …").</summary>
public partial class World
{
    sealed class Forth
    {
        public string Id = ""; public double Jump, Wake; public long Seen;
        /// <summary>For a system not built: the worker's result.</summary>
        public Task<Made_>? Make;
        /// <summary>For a sleeping one: its books before any step was taken, the steps' progress, and whether a step that reaches outside the system is next.</summary>
        /// <summary>A forgotten system's worlds, made again on a worker.</summary>
        public Task<StarSystem>? Remake;
        public string? Books; public bool Skipped, Stopped, Spoiled; public double Done = double.NegativeInfinity; public int Steps; public string Read = "";
        /// <summary>Traders sent to other stars by the steps, with where to.</summary>
        public readonly List<(string to, Transit v)> Sent = new();
        public Task<List<(Star, List<JumpDrive.Leg>)>[]>? Reach;
    }
    /// <summary>A system made ahead: the system, its economy primed from <see cref="T0"/>, and the stars within reach of its boards for a light freighter full and empty.</summary>
    internal sealed record Made_(StarSystem Sys, Economy Econ, double T0, List<(Star, List<JumpDrive.Leg>)>[] Reach);
    readonly Dictionary<string, Forth> _ahead = new(); long _aheadTick; Forth? _stepping;
    /// <summary>Whether work is done ahead at all (off only to test that it changes nothing), and how many times work done ahead was used.</summary>
    public bool Foresee = true; public int Foreseen;
    /// <summary>How many of a sleeping system's catch-up steps are taken ahead in a tick.</summary>
    public const int AheadSteps = 2;
    /// <summary>Whether work is under way ahead for a system: for tests and the load test.</summary>
    public bool Forwarded(string id) => _ahead.ContainsKey(id);
    public int AheadSteps_(string id) => _ahead.TryGetValue(id, out var a) ? a.Steps : 0;

    /// <summary>Once a tick, after systems wake: for each ship charging her drive, work on the system she will jump to.</summary>
    void Forward()
    {
        if (Mirror || !Foresee) return; _aheadTick++;
        foreach (var s in Ships)
        {
            if (s.Destroyed || s.Jumping != 1 || s.JumpHop == "" || !Ticking(s.SysId) || Stars.Get(s.JumpHop) is not { } star) continue;
            double j = s.JumpT, n = Now; while (true) { j += Dt * s.ChargeRate; if (j >= JumpDrive.Charge) break; n += Dt; }   /* the tick the charge completes on, by the same sums the drive does */
            var id = star.Id; if (Systems.TryGetValue(id, out var x) && (x.Awake || n + Dt - x.Slept <= 60)) continue;
            if (_ahead.TryGetValue(id, out var a))
            {
                if (a.Jump == n) { a.Seen = _aheadTick; continue; }
                Undo(a); _ahead.Remove(id);   /* charged again, or by another ship: begun afresh for her time */
            }
            a = _ahead[id] = new Forth { Id = id, Jump = n, Wake = n + Dt, Seen = _aheadTick }; var g = Stars; double t0 = PrimeFrom(n);
            if (x == null) a.Make = Task.Run(() => { var sys = StarSystem.Of(star); foreach (var b in sys.Bodies) if (b.Kind != BodyKind.Star) _ = b.Land; return new Made_(sys, Primer(sys, t0), t0, Reach(g, star)); });   /* the ground of every world worked out too, as a ship coming near would */
            else { if (x.Forgotten && x._sys == null) a.Remake = Task.Run(() => StarSystem.Of(star)); a.Books = JsonSerializer.Serialize(x.Econ, Json); a.Read = Reads(id); if (!_within.ContainsKey((id, Light(true), FarTrade.Jumps)) || !_within.ContainsKey((id, Light(false), FarTrade.Jumps))) a.Reach = Task.Run(() => Reach(g, star)); }
        }
        foreach (var a in _ahead.Values.ToList())
        {
            if (a.Seen != _aheadTick) { Undo(a); _ahead.Remove(a.Id); continue; }   /* nobody charging for it any more */
            if (a.Remake != null) { if (!a.Remake.IsCompleted) continue; if (Systems.TryGetValue(a.Id, out var f) && f._sys == null && a.Remake.IsCompletedSuccessfully) f._sys = a.Remake.Result; }   /* its worlds first */
            if (a.Books != null && !a.Stopped) { if (a.Spoiled || a.Read != Reads(a.Id)) { Undo(a); _ahead.Remove(a.Id); continue; } Step(a); }   /* what it read has changed: begun again next tick */
        }
    }
    /// <summary>The stars within two jumps for a light freighter full and empty: what the boards of a system ask first.</summary>
    static List<(Star, List<JumpDrive.Leg>)>[] Reach(Galaxy g, Star star) => new[] { WithinOf(g, star, Light(true), FarTrade.Jumps), WithinOf(g, star, Light(false), FarTrade.Jumps) };
    /// <summary>Reaches being worked out on workers for systems just built (<see cref="Reaching"/>).</summary>
    readonly Dictionary<string, Task<List<(Star, List<JumpDrive.Leg>)>[]>> _reaching = new();
    /// <summary>For a system just built whose boards' reach is not known: worked out on a worker, so its first minute does not plan dozens of routes at once. Taken (and waited for) the first time it is asked.</summary>
    void Reaching(string id) { if (Mirror || _reaching.ContainsKey(id) || _within.ContainsKey((id, Light(true), FarTrade.Jumps)) && _within.ContainsKey((id, Light(false), FarTrade.Jumps)) || Stars.Get(id) is not { } star) return; var g = Stars; _reaching[id] = Task.Run(() => Reach(g, star)); }
    void Keep(Star star, List<(Star, List<JumpDrive.Leg>)>[] r) { Keep(star.Id, Light(true), FarTrade.Jumps, r[0]); Keep(star.Id, Light(false), FarTrade.Jumps, r[1]); }

    /// <summary>What a catch-up step reads outside its system: how many of its traders are in other systems' books, which systems are built, and the supply jobs people hold to its stations.</summary>
    string Reads(string id) => $"{AwayElsewhere(id)}|{SysVer}|{string.Join(",", Players.SelectMany(p => p.Jobs).Where(c => c.Kind == "supply" && StarSystem.SystemOf(c.To) == id).Select(c => c.Id + ">" + c.To + ":" + c.Good))}";
    /// <summary>A few steps of a sleeping system's catch-up, run as they would be on waking: the clock set to then.</summary>
    void Step(Forth a)
    {
        var x = Systems[a.Id]; var e = x.Econ; var was = _here; double now = Now; _here = x; Now = a.Wake; _stepping = a;
        try
        {
            if (!a.Skipped) { Skip(e, a.Wake - x.Slept, a.Wake); a.Skipped = true; } Hooks();
            for (int k = 0; k < AheadSteps && e.NextTick + CoarseMin * 60 <= a.Wake - Replay; k++)
            {
                if (!Within_(x, e.NextTick)) { a.Stopped = true; break; }
                e.Tick(Sys, e.NextTick, CoarseMin); a.Done = e.NextTick; e.NextTick += CoarseMin * 60; a.Steps++;
            }
        }
        finally { _here = was; Now = now; _stepping = null; }
    }
    /// <summary>Whether a long catch-up step at time t can be taken ahead: no trader due then to jump for a system not built (building it would change the world outside).</summary>
    bool Within_(SysState x, double t)
    {
        foreach (var tr in x.Econ.Traders) if (t >= tr.Eta && tr.To == "" && !Systems.ContainsKey(StarSystem.SystemOf(tr.Abroad))) return false;
        return true;
    }
    /// <summary>Puts a sleeping system's books back as they were before any step was taken ahead.</summary>
    void Undo(Forth a) { if (a.Books != null && a.Skipped && Systems.TryGetValue(a.Id, out var x)) x.Econ = Books(a.Books); a.Sent.Clear(); }
    static Economy Books(string json) => JsonSerializer.Deserialize<Economy>(json, Json)!;
    /// <summary>On waking: whether the catch-up was begun ahead and goes on from there. It does only if it wakes on the tick foreseen and no trader from another star has since been sent in for a time already stepped past; otherwise its books are put back.</summary>
    bool Resume(SysState x)
    {
        if (!_ahead.Remove(x.Id, out var a) || a.Books == null) return false; if (a.Reach is { } r) try { Keep(StarOf(x.Id), r.Result); } catch (AggregateException) { }
        if (a.Wake == Now && !a.Spoiled && a.Read == Reads(x.Id)) { if (a.Skipped) Foreseen++; foreach (var (to, v) in a.Sent) SystemFor(to).Econ.Inbound.Add(v); return a.Skipped; }
        Undo(a); return false;
    }
    /// <summary>What a save holds of a system: its books, as they were before any of its catch-up was done ahead.</summary>
    Economy Untouched(SysState x) => _ahead.TryGetValue(x.Id, out var a) && a.Books != null && a.Skipped ? Books(a.Books) : x.Econ;
    /// <summary>A system made ahead for its jump, if one was begun: waited for if the worker is not done. Null if there is none or it failed.</summary>
    Made_? Made(string id)
    {
        if (!_ahead.Remove(id, out var a) || a.Make == null) return null;
        try { var m = a.Make.Result; Keep(StarOf(id), m.Reach); Foreseen++; return m; } catch (AggregateException) { return null; }
    }
}
