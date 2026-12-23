namespace ColdBlack.Sim;

/// <summary>One star system as the world runs it: the system built from its seed, where its bodies are now, its economy, and whether anybody is in it.
/// A system nobody is in sleeps: nothing in it is ticked, and when somebody comes it catches up in one step (<see cref="World.Rouse"/>).</summary>
public sealed class SysState
{
    public string Id = ""; public Economy Econ = new();
    /// <summary>Its stars, worlds and sites. A forgotten system (<see cref="World.Forget"/>) has let them go: asked for anyway, they are made again from the seed, which comes out the same.</summary>
    public StarSystem Sys { get => _sys ??= StarSystem.Of(Star!); set => _sys = value; }
    internal StarSystem? _sys; internal Star? Star;
    /// <summary>Let go of by <see cref="World.Forget"/>: its wrecks nobody touched and where its sites stood are put back when it is entered (<see cref="World.Remember"/>).</summary>
    internal bool Forgotten; internal List<(string id, (D3, D3) now, (D3, D3) next)>? Stood;
    internal void Drop() { _sys = null; Cells.Clear(); lock (_bag) _bag.Clear(); Targets = null; TargetsFor = -1; }
    public D3[] BodyNow = Array.Empty<D3>(), BodyNext = Array.Empty<D3>(); public double BodyAt;
    /// <summary>Whether it ran this tick, and when it last did if it is asleep.</summary>
    public bool Awake = true; public double Slept;
    internal List<(string, string, string)>? Targets; internal int TargetsFor = -1;
    /// <summary>Caches of things worked out from this system's bodies, kept apart from every other system's.</summary>
    internal readonly Dictionary<(int, int, long, long), Place?> Cells = new();
    readonly Dictionary<string, object> _bag = new();
    internal T Bag<T>(string k) where T : new() { lock (_bag) { if (!_bag.TryGetValue(k, out var o)) _bag[k] = o = new T(); return (T)o; } }
}
/// <summary>What is saved of a system other than home: its books, and when it last ran. Everything else in it comes from the seed, or is saved with the things it belongs to (ships, wrecks, people).</summary>
public class SysSave { public string Id = ""; public Economy Econ = new(); public double Slept; }

public partial class StarSystem
{
    /// <summary>The powers that own stations, as the generator names them. Systems other than home take theirs from this list by name.</summary>
    public static string[] Factions => Civ.Flags;
    /// <summary>A system from its star. Home and the first neighbour, made before there was a galaxy, roll their own stars and are built as they always were: the neighbour's ground ids carry its id and its stations keep the owners it always had, the powers shuffled by its seed.
    /// Any other is built round its star's kind and claim (<see cref="Generated"/>).</summary>
    /// <param name="chart">for the chart only, without camps or cities (<see cref="Generated"/>); home and the first neighbour are always whole</param>
    public static StarSystem Of(Star star, bool chart = false)
    {
        if (star.Id is not (Home or Galaxy.Neighbour)) return Generated(star.Seed, star.Id, star, chart);
        var s = Generate(star.Seed, star.Id); if (star.Id == Home) return s;
        foreach (var x in s.Sites) if (x.Ground != "") x.Ground = World.InSystem(x.Ground, s.Id); foreach (var c in s.Cities) c.SysId = s.Id;
        var r = new Rng(Rng.Hash(star.Seed, "powers")); var f = Factions.ToArray(); for (int i = f.Length - 1; i > 0; i--) { int j = (int)r.Int(0, i); (f[i], f[j]) = (f[j], f[i]); }
        foreach (var x in s.Sites) if (Array.IndexOf(Factions, x.Faction) is >= 0 and var k) x.Faction = f[k];
        return s;
    }
}

public partial class World
{
    /// <summary>The stars of this world. Built from the seed; never saved.</summary>
    public Galaxy Stars = null!;
    /// <summary>Every system the world has built so far, home first. Others are built when something first goes there.</summary>
    public readonly Dictionary<string, SysState> Systems = new();
    /// <summary>Counts every system built or let go, so work done ahead can tell whether the set has changed under it.</summary>
    internal int SysVer;
    SysState _here = null!;
    /// <summary>The system being worked on now. Between ticks it is the viewer's; during a tick, the system of whatever is being moved. Everything that reads bodies, sites or the economy by number reads this one.</summary>
    public StarSystem Sys => _here.Sys;
    public Economy Econ { get => _here.Econ; set => _here.Econ = value; }
    public D3[] BodyNow { get => _here.BodyNow; set => _here.BodyNow = value; }
    public D3[] BodyNext { get => _here.BodyNext; set => _here.BodyNext = value; }
    /// <summary>The time BodyNow is for: the clock, except while people move at the end of a tick, when the bodies have already moved on.</summary>
    public double BodyAt { get => _here.BodyAt; set => _here.BodyAt = value; }
    List<(string, string, string)>? _targets { get => _here.Targets; set => _here.Targets = value; }
    int _targetsFor { get => _here.TargetsFor; set => _here.TargetsFor = value; }
    /// <summary>The id of the system being worked on now.</summary>
    public string SysHere => _here.Id;
    /// <summary>Whose system the world shows between ticks: the player at this machine. Empty: the first person online.</summary>
    public string Viewer = "";

    void Begin(ulong seed) { Stars = Galaxy.Of(seed); _here = Systems[StarSystem.Home] = new SysState { Id = StarSystem.Home, Sys = StarSystem.Generate(seed) }; }

    /// <summary>Works on a system from now on: its bodies, sites and economy are the ones read. Builds it if it has not been yet.</summary>
    public void Enter(string id) { if (_here.Id != id) { _here = Build(id); if (_here.Forgotten) Remember(_here); } }
    /// <summary>Back to the viewer's system.</summary>
    public void Look() => Enter(ViewSys());
    string ViewSys() { var p = Viewer == "" ? People.FirstOrDefault() : Who(Viewer); return p == null ? SysHere : SysOf(p); }

    /// <summary>On a copy: the one system it is told about is the viewer's, and it alone runs.</summary>
    void Seen() { Enter(ViewSys()); foreach (var x in Systems.Values) x.Awake = x == _here; }
    /// <summary>A system by id, built if it has not been: for a copy filling in what the server says about it.</summary>
    public SysState SystemFor(string id) => Build(id);

    // ---- which system a thing is in
    /// <summary>The system a ground id is in: the part after '@' and before ':', or home for an id without one.</summary>
    public static string GroundSys(string id) { int c = id.IndexOf(':'), u = id.IndexOf('_'); return c > 1 && (u < 0 || c < u) ? id[1..c] : StarSystem.Home; }
    /// <summary>A ground id made out in a system: home's carry none, so every id made before there were other systems still means the same.</summary>
    public static string InSystem(string ground, string sys) => sys == StarSystem.Home || ground.Length < 2 || ground[0] != '@' || ground.IndexOf(':') > 0 ? ground : "@" + sys + ":" + ground[1..];
    /// <summary>The system a frame is in: a ship's, a site's, or a ground frame's.</summary>
    public string SysOf(string frame)
    {
        if (frame == "") return StarSystem.Home; if (IsGround(frame)) return GroundSys(frame); if (frame.IndexOf('/') > 0) return StarSystem.SystemOf(frame);
        return Ship_(frame)?.SysId ?? StarSystem.Home;
    }
    public string SysOf(Player p) => SysOf(p.Frame);
    public string SysOf(Ship s) => s.SysId;
    /// <summary>The star a system belongs to on the chart.</summary>
    public Star StarOf(string sys) => Stars.Get(sys) ?? Stars.Home;
    /// <summary>Whether a system is running this tick.</summary>
    public bool Ticking(string sys) => Systems.TryGetValue(sys, out var x) && x.Awake;
    /// <summary>The economy a station's books are kept in.</summary>
    public Economy EconOf(string site) => Systems.TryGetValue(StarSystem.SystemOf(site), out var x) ? x.Econ : Econ;
    /// <summary>The systems running this tick.</summary>
    public IEnumerable<SysState> Running => Systems.Values.Where(x => x.Awake);

    /// <summary>A system, built and its clock set if it has not been: its wrecks lived in and its economy run through the hours before anyone came, the same way a new world's is.</summary>
    internal SysState Build(string id, Economy? books = null, double slept = double.NaN)
    {
        if (Systems.TryGetValue(id, out var x)) return x; var star = Stars.Get(id); if (star == null) return Systems[StarSystem.Home];
        var made = Mirror || books != null ? null : Made(id); _charts.Remove(id); SysVer++;
        x = Systems[id] = new SysState { Id = id, Sys = made?.Sys ?? StarSystem.Of(star), Star = star, Awake = false, Slept = double.IsNaN(slept) ? Now : slept }; var was = _here; _here = x;
        try
        {
            if (!Mirror) { Replace(); Reaching(id); } Clock(x);
            if (Mirror) { Econ = Economy.Create(Sys); foreach (var s in Sys.Sites) if (s.Def == "wreck" && WreckAt(s.Id) == null) Wrecks.Add(NewWreck(s)); }
            else
            {
                Econ = books ?? (made != null && made.T0 == PrimeFrom(Now) && !TurnsHere().Any() ? Primed(made.Econ) : Prime(Sys)); foreach (var s in Sys.Sites.Where(s => s.Def == "station")) if (Econ.Stations.All(e => e.Id != s.Id)) Econ.Open(s, Sys.CityOf(s.Id)?.Trade ?? 1);
                foreach (var s in Sys.Sites) if (s.Def == "wreck" && WreckAt(s.Id) == null) { Wrecks.Add(NewWreck(s)); if (books == null) Occupy(s); }   /* from a save: one left out was untouched (see Fresh), and whoever lived in it is in the save */
                if (books == null) Traffic(true);
            }
        }
        finally { _here = was; }
        return x;
    }
    /// <summary>A new economy for a system, run through the ten hours before now so its shelves are stocked and its traders under way, as a new world's is.</summary>
    internal Economy Prime(StarSystem sys) => Primed(Primer(sys, PrimeFrom(Now)));
    /// <summary>When the ten hours of a new system's economy begin, for a system built at a time.</summary>
    static double PrimeFrom(double now) => Math.Floor(now / 60) * 60 - 36000;
    /// <summary>The ten hours themselves, from the system alone (no hooks into the world are set yet), so a worker can run them ahead (<see cref="Forward"/>).</summary>
    static Economy Primer(StarSystem sys, double t0)
    {
        var e = Economy.Create(sys); foreach (var t in e.Traders) t.Eta = t.Leaves = t0 + e.R.Int(0, 3600);
        for (int i = 0; i < 600; i++) e.Tick(sys, t0 + i * 60); e.NextTick = t0 + 36000; return e;
    }
    Economy Primed(Economy e) { while (e.NextTick < Now) e.NextTick += 60; foreach (var t in e.Traders) t.Eta = Math.Max(Now, t.Eta); return e; }
    /// <summary>Where a system's bodies and sites are now and a tick from now.</summary>
    void Clock(SysState x)
    {
        var was = _here; _here = x; x.BodyNow = x.Sys.Positions(Now); x.BodyAt = Now; x.BodyNext = x.Sys.Positions(Now + Dt);
        foreach (var s in x.Sys.Sites) { SiteNow[s.Id] = SiteAt(s, Now); SiteNext[s.Id] = SiteAt(s, Now + Dt); } _here = was;
    }

    // ---- sleeping and waking
    readonly HashSet<string> _want = new();
    /// <summary>Once a tick, before anything moves: a system somebody has come into wakes and catches up; one everybody has left goes to sleep. With nobody online anywhere, home keeps running as it always has.</summary>
    void Wake()
    {
        _want.Clear(); if (Mirror) _want.Add(ViewSys()); else { foreach (var p in People) _want.Add(SysOf(p)); _want.UnionWith(_ferrySys); /* a ferry flies as if a player were aboard (sim/Ferry.cs) */ } if (_want.Count == 0) _want.Add(StarSystem.Home);
        foreach (var id in _want) Build(id);
        foreach (var x in Systems.Values.ToList()) { bool w = _want.Contains(x.Id);   /* waking one may build another: a trader bound there */ if (w && !x.Awake) Rouse(x); else if (!w && x.Awake) { x.Awake = false; x.Slept = Now; } }
    }

    // ---- tuning: catching up
    /// <summary>On waking, a sleeping system's economy is run again by its own rules: the last Replay seconds minute by minute, the Coarse seconds before that in steps of CoarseMin minutes; anything older than both is left out, its timetables moved on, so a system that slept long has recovered less than one kept awake, never more.</summary>
    public const double Replay = 2 * 3600, Coarse = 22 * 3600; public const int CoarseMin = 5;
    /// <summary>A system that has slept catches up in one step, the way an extractor works out what it dug from when it was last looked at: its clock, the ships left in it, and its economy.</summary>
    internal void Rouse(SysState x)
    {
        if (x.Forgotten) Remember(x); var was = _here; _here = x; double gone = Now - x.Slept; Rested(x); x.Awake = true;
        try
        {
            // ships left drifting keep their place by whatever they were near: the site, or the body
            var drift = new List<(Ship s, string site, int body, D3 rel)>(); foreach (var s in Ships) if (s.SysId == x.Id && !s.Destroyed && s.Dock == DockState.Free && !s.Landed && s.Jumping != 2 /* just come in: already where she belongs */) { var n = Nearest(s.Pos, 40000); if (n != null) drift.Add((s, n.Id, -1, s.Pos - SiteNow[n.Id].pos)); else { int b = Escort(s); drift.Add((s, "", b, s.Pos - BodyNow[b])); } }
            Clock(x);
            foreach (var (s, site, body, rel) in drift) { var (p, v) = site != "" ? SiteNow[site] : (BodyNow[body], Sys.BodyVel(body, Now)); s.Pos = p + rel; s.Vel = s.RefVel = v; _grav.Remove(s.Id); if (s.Jumping == 1) { s.Jumping = 0; s.JumpT = 0; } }
            foreach (var s in Ships) if (s.SysId == x.Id && s.Dock != DockState.Free && Site(s.DockedAt) != null) Seat(s);
            if (!Mirror && gone > 60) { CatchUp(x, gone); Traffic(true); News(); }
        }
        finally { _here = was; }
    }
    /// <summary>The economy's missing time, run again by the rules it would have run by awake (see <see cref="Replay"/>): there is no shortcut that settles shelves faster than trade and production would, so leaving a system to sleep after selling into it gains nothing.</summary>
    /// <remarks>Part of it may have been done already, while a ship charged her drive to come here (<see cref="Forward"/>): then it goes on from there.</remarks>
    void CatchUp(SysState x, double gone)
    {
        bool begun = Resume(x); var e = x.Econ; if (!begun) Skip(e, gone, Now);
        Hooks();
        while (e.NextTick + CoarseMin * 60 <= Now - Replay) { e.Tick(Sys, e.NextTick, CoarseMin); e.NextTick += CoarseMin * 60; }
        while (e.NextTick <= Now) { e.Tick(Sys, e.NextTick); e.NextTick += 60; }
    }
    /// <summary>The oldest time of a catch-up to <paramref name="now"/> is left out: nothing moves in it, trade or recovery. Only the trader timers move on.</summary>
    static void Skip(Economy e, double gone, double now)
    {
        double skip = Math.Floor(Math.Max(0, Math.Min(gone, now - e.NextTick) - Replay - Coarse) / 60) * 60;
        if (skip > 0) { foreach (var t in e.Traders) { t.Eta += skip; t.Leaves += skip; t.CallT += skip; t.WaitT += skip; } e.NextTick += skip; }
    }

    // ---- the parts of a tick that go system by system
    /// <summary>Where every running system's bodies and sites will be at the end of this tick. A sleeping system's sites keep where they were.</summary>
    Dictionary<string, (D3 pos, D3 vel)>? _siteSpare;
    void Ahead()
    {
        var next = _siteSpare != null && _siteSpare != SiteNow ? _siteSpare : new Dictionary<string, (D3 pos, D3 vel)>(SiteNow.Count); next.Clear(); foreach (var (k, v) in SiteNow) next[k] = v; _siteSpare = SiteNow; SiteNext = next;   /* last tick's table is used again, not made anew */
        foreach (var x in Running) { _here = x; BodyNext = Sys.Positions(Now + Dt); foreach (var s in Sys.Sites) SiteNext[s.Id] = SiteAt(s, Now + Dt); }
    }
    /// <summary>Does something once in every running system, then goes back to the one it was in.</summary>
    void Each(Action a) { var was = _here; foreach (var x in Running.ToList()) { _here = x; a(); } _here = was; }
    /// <summary>Every running system's clock moves on to the end of the tick.</summary>
    void Onward() { foreach (var x in Running) { x.BodyNow = x.BodyNext; x.BodyAt = Now + Dt; } SiteNow = SiteNext; }

    // ---- saving
    List<SysSave> SaveSystems() => Systems.Values.Where(x => x.Id != StarSystem.Home).Select(x => new SysSave { Id = x.Id, Econ = Untouched(x), Slept = x.Awake ? Now : x.Slept }).ToList();
    /// <summary>Builds the systems a save has books for, and any a ship or person is in.</summary>
    void Unpack(List<SysSave>? l)
    {
        foreach (var s in l ?? new()) if (Stars.Get(s.Id) != null) Build(s.Id, s.Econ, s.Slept);
        foreach (var s in Ships) Build(s.SysId); foreach (var p in Players) Build(SysOf(p));
    }
}
