using System.Text.Json;
namespace ColdBlack.Sim;

/// <summary>Forgetting systems nobody has been in for a while, and leaving untouched wrecks out of saves.
/// <list type="bullet">
/// <item>A wreck nobody has changed (<see cref="Fresh"/>) is the one its seed makes. A save leaves it out, and loading makes it again; a forgotten system lets it go too.</item>
/// <item>A system asleep longer than <see cref="ForgetAfter"/> with nothing of anybody's in it (no ship, person, rover, base, rig, drop or job, no site renewed) lets go of its stars, worlds, sites and caches (<see cref="Forget"/>).
/// Its books stay, since they are what it is: they are still read by its neighbours' traders and saved. Entered again (<see cref="Remember"/>), its worlds are made from the seed and its untouched wrecks put back, and where its sites stood when it fell asleep. Nothing reads them in between but the chart, which is the same without them.</item>
/// </list></summary>
public partial class World
{
    /// <summary>How long a system sleeps before it is forgotten, s.</summary>
    public double ForgetAfter = 3600;
    /// <summary>How many systems have been forgotten, and remembered: for tests and the load test.</summary>
    public int Forgot, Remembered;
    /// <summary>Saves every wreck, untouched or not: for the fingerprint, which compares saves with those from before untouched ones were left out.</summary>
    public bool SaveAll;
    long _forgetTick;

    /// <summary>Whether a wreck is the one its seed makes: nothing taken, cut, opened or run in it. Its parts are written out and compared with a new one's.</summary>
    bool Fresh(WreckState k)
    {
        if (k.Touched > 0 || k.Cut.Count > 0 || k.RecorderTaken || k.VaultOpen || k.VentedAt > 0 || k.Boat != "") return false;
        var site = IsGround(k.Id) ? PlaceOf(k.Id)?.Site : Site(k.Id); if (site == null) return false;
        if (!_fresh.TryGetValue(k.Id, out var h)) { if (_fresh.Count > 4000) _fresh.Clear(); _fresh[k.Id] = h = Hash(JsonSerializer.SerializeToUtf8Bytes(NewWreck(site), Json)); }
        return Hash(JsonSerializer.SerializeToUtf8Bytes(k, Json)) == h;
    }
    readonly Dictionary<string, (ulong, int)> _fresh = new();
    static (ulong, int) Hash(byte[] b) { ulong h = 14695981039346656037; foreach (var x in b) { h ^= x; h *= 1099511628211; } return (h, b.Length); }
    /// <summary>The wrecks a save holds: those somebody has changed.</summary>
    List<WreckState> Kept()
    {
        if (SaveAll) return Wrecks; var was = _here; var l = new List<WreckState>();
        try { foreach (var k in Wrecks) { if (!Systems.TryGetValue(SysOf(k.Id), out var x) || x.Forgotten) { l.Add(k); continue; } _here = x; if (!Fresh(k)) l.Add(k); } }   /* one still held by a forgotten system was changed */
        finally { _here = was; }
        return l;
    }
    /// <summary>After loading: home's untouched wrecks, left out of the save, made again (other systems' are made as they are built).</summary>
    void Refill() { foreach (var s in Systems[StarSystem.Home].Sys.Sites) if (s.Def == "wreck" && WreckAt(s.Id) == null) Wrecks.Add(NewWreck(s)); }

    /// <summary>Whether anything of anybody's is in a system, or anything there was changed in a way only its sites hold.</summary>
    bool Occupied(string id)
    {
        string pre = id + "/"; bool In(string frame) => frame != "" && SysOf(frame) == id;
        return Ships.Any(s => s.SysId == id) || People.Any(p => SysOf(p) == id) || Rovers.Any(r => In(r.Frame)) || Modules.Any(m => In(m.Frame)) || Rigs.Any(r => In(r.Site)) || Drops.Any(d => In(d.Frame))
            || Players.Any(p => p.Jobs.Any(c => In(c.To) || In(c.From) || In(c.Site))) || Turns.Keys.Any(k => k.StartsWith(pre)) || _ahead.ContainsKey(id) || Finds.Any(f => f.Sys == id);
    }
    /// <summary>Once a game minute: systems asleep longer than <see cref="ForgetAfter"/> with nothing in them are forgotten.</summary>
    void Forget()
    {
        if (Mirror || ++_forgetTick % 3600 != 0) return;
        foreach (var x in Systems.Values) if (!x.Awake && !x.Forgotten && x.Id != StarSystem.Home && x != _here && Now - x.Slept > ForgetAfter && !Occupied(x.Id)) Forget(x);
    }
    /// <summary>Lets go of a sleeping system's worlds, sites, caches and untouched wrecks. Its books stay.</summary>
    internal void Forget(SysState x)
    {
        var was = _here; _here = x;
        try
        {
            Wrecks.RemoveAll(k => SysOf(k.Id) == x.Id && Fresh(k));
            x.Stood = new(); foreach (var s in x.Sys.Sites) if (SiteNow.Remove(s.Id, out var a)) { SiteNext.Remove(s.Id, out var b); x.Stood.Add((s.Id, a, b)); }
            foreach (var k in _places.Keys.Where(k => GroundSys(k) == x.Id).ToList()) _places.Remove(k); foreach (var k in _fresh.Keys.Where(k => SysOf(k) == x.Id).ToList()) _fresh.Remove(k);
            x.Drop(); x.Forgotten = true; Forgot++;
        }
        finally { _here = was; }
    }
    /// <summary>A forgotten system entered again: its worlds made from the seed (on a worker, if a ship charging for it began them), its untouched wrecks and where its sites stood put back.</summary>
    internal void Remember(SysState x)
    {
        if (!x.Forgotten) return; x.Forgotten = false; Remembered++; _charts.Remove(x.Id);
        if (x._sys == null && _ahead.TryGetValue(x.Id, out var a) && a.Remake != null) try { x._sys = a.Remake.Result; } catch (AggregateException) { }
        var was = _here; _here = x;
        try
        {
            foreach (var (id, now, next) in x.Stood ?? new()) { SiteNow[id] = now; SiteNext[id] = next; } x.Stood = null;
            foreach (var s in x.Sys.Sites) if (s.Def == "wreck" && WreckAt(s.Id) == null) Wrecks.Add(NewWreck(s));
        }
        finally { _here = was; }
    }
}
