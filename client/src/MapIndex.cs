using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The names of places in other systems that the map's search can find: stations, worlds, fields and wrecks in every system somebody has been to or charted, in the pilot's own surveys, in systems their contracts and the price lists name, and in the charted systems nearest them.
/// Claimed space holds about a hundred thousand systems and two million places, too many to know at once, so the nearest are taken a few at a time: a system is read once, in a millisecond's work each frame (<see cref="Step"/>), never all at once, and kept by its star.</summary>
public sealed class PlaceIndex
{
    /// <summary>A place: its id, its name, the name in lower case to match on, its kind, and the star it is at and where that is.</summary>
    public readonly record struct Place(string Id, string Name, string Low, string Type, string Star, D3 Ly);
    /// <summary>How many of the charted systems nearest the pilot are read.</summary>
    public const int Nearest = 1200;
    readonly Dictionary<string, Place[]> _by = new(); readonly Queue<string> _todo = new(); readonly HashSet<string> _queued = new(); World? _w; string _near = ""; int _disc = -1, _sys = -1, _jobs = -1, _heard = -1;
    /// <summary>Systems read so far.</summary>
    public int Systems => _by.Count;
    /// <summary>Systems still to read.</summary>
    public int Waiting => _todo.Count;

    /// <summary>Notes what should be known now (when the pilot's system, the charts, the systems built, the contracts or the price lists change), then reads systems off the list for up to ms milliseconds.</summary>
    public void Step(World w, Player p, double ms)
    {
        if (w != _w) { Clear(); _w = w; var g = w.Stars; System.Threading.Tasks.Task.Run(g.WarmNames); }   /* the stars' given names, for the first search */ string here = w.SysOf(p); int jobs = p.Jobs.Count + p.Surveys.Count;
        if (here != _near || w.Discovered.Count != _disc || w.Systems.Count != _sys || jobs != _jobs || w.Prices.Count != _heard) { Want(w, p, here, here != _near); _near = here; _disc = w.Discovered.Count; _sys = w.Systems.Count; _jobs = jobs; _heard = w.Prices.Count; }
        var t = System.Diagnostics.Stopwatch.StartNew(); while (_todo.Count > 0 && t.Elapsed.TotalMilliseconds < ms) { var id = _todo.Dequeue(); _queued.Remove(id); _by[id] = Read(w, id); }
    }
    void Want(World w, Player p, string here, bool moved)
    {
        void Add(string id) { if (id != "" && w.Stars.Get(id) != null && !_by.ContainsKey(id) && _queued.Add(id)) _todo.Enqueue(id); }
        foreach (var id in w.Systems.Keys) Add(id); foreach (var id in w.Discovered.Keys) Add(id); foreach (var v in p.Surveys) Add(v.Star);
        foreach (var c in p.Jobs) foreach (var at in new[] { c.From, c.To, c.Site }) if (at != null && at.IndexOf('/') > 0) Add(StarSystem.SystemOf(at));
        foreach (var k in w.Prices.Keys) if (k.IndexOf('/') > 0) Add(StarSystem.SystemOf(k));
        if (!moved) return; var me = w.StarOf(here); foreach (var s in w.Stars.Within(me.Ly, 45).Where(s => w.ChartedStar(s.Id)).OrderBy(s => (s.Ly - me.Ly).LengthSq).Take(Nearest)) Add(s.Id);
    }
    /// <summary>One system's places: from the system as it stands where it has been built, else from its chart (without camps or cities). A surveyed system nobody has charted gives only the worlds its survey saw.</summary>
    static Place[] Read(World w, string id)
    {
        var star = w.Stars.Get(id)!; var sys = w.Systems.TryGetValue(id, out var x) && x.Sys != null ? x.Sys : StarSystem.Of(star, true); var l = new List<Place>();
        bool open = w.ChartedStar(id); var seen = w.Discovered.TryGetValue(id, out var d) ? d.Seen.ToHashSet() : new HashSet<int>(); foreach (var v in w.People.SelectMany(q => q.Surveys).Where(v => v.Star == id)) seen.UnionWith(v.Seen);
        if (open) foreach (var s in sys.Sites) l.Add(new(s.Id, s.Name, s.Name.ToLowerInvariant(), s.Type, id, star.Ly));
        foreach (var b in sys.Bodies) if (open || seen.Contains(b.Id)) l.Add(new(sys.Ref(b), b.Name, b.Name.ToLowerInvariant(), b.Kind.ToString(), id, star.Ly));
        return l.ToArray();
    }
    /// <summary>One system's places now, read at once if it has not been (a star the search found by name).</summary>
    public Place[] Of(World w, string star) => _by.TryGetValue(star, out var a) ? a : w.Stars.Get(star) == null ? Array.Empty<Place>() : _by[star] = Read(w, star);
    /// <summary>The places outside the system here whose names hold the words (lower case): names that start with them first, then the nearest systems, at most so many.</summary>
    public List<Place> Find(World w, string low, string here, int most)
    {
        var me = w.StarOf(here).Ly; var l = new List<Place>(); foreach (var (star, ps) in _by) if (star != here) foreach (var q in ps) if (q.Low.Contains(low, StringComparison.Ordinal)) l.Add(q);
        return l.OrderBy(q => !q.Low.StartsWith(low, StringComparison.Ordinal)).ThenBy(q => (q.Ly - me).LengthSq).ThenBy(q => q.Name.Length).Take(most).ToList();
    }
    /// <summary>Forgets everything: a new world.</summary>
    public void Clear() { _by.Clear(); _todo.Clear(); _queued.Clear(); _near = ""; _disc = _sys = _jobs = _heard = -1; }
}
