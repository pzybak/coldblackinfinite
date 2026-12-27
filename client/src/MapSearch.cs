using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map's search box: finds places in this system (stations, planets, moons, outposts, cities, fields, wrecks), places in the other systems the pilot could know of (<see cref="PlaceIndex"/>), and stars anywhere, by any part of the name. A place in another system selects its star on the galaxy chart, whose panel names the place. Enter again with the same words goes to the next match; the box shows which match of how many.</summary>
public partial class Ui
{
    List<(string id, string name, bool star, string at)> _hits = new(); string _hitsFor = ""; int _hitAt;
    /// <summary>The places in other systems the search knows of.</summary>
    public readonly PlaceIndex Places = new();
    /// <summary>The note at the right of the search box: "2 of 5", or "None".</summary>
    public string FindNote = "";

    /// <summary>The name of the place the search has chosen at a star in another system (the star panel says what was found there), or empty.</summary>
    public string FoundAt(string star) => _hits.Count > 0 && _hitAt < _hits.Count && _hits[_hitAt].at == star && star != "" ? _hits[_hitAt].name : "";
    public void MapFind(string t)
    {
        t = t.Trim(); _starFind = t; if (t == "") { _hits.Clear(); _hitsFor = ""; FindNote = ""; Found = new(); return; }
        if (!t.Equals(_hitsFor, StringComparison.OrdinalIgnoreCase)) { _hits = Hits(t); _hitsFor = t; _hitAt = 0; } else if (_hits.Count > 0) _hitAt = (_hitAt + 1) % _hits.Count;
        FindNote = _hits.Count == 0 ? "None" : _hits.Count == 1 ? "" : $"{_hitAt + 1} of {_hits.Count}"; Found = _hits.Where(h => h.star).Select(h => W.Stars.Get(h.id)).OfType<Star>().ToList();
        if (_hits.Count == 0) return; var (id, _, star, at) = _hits[_hitAt]; if (at != "") { star = true; id = at; }   /* a place in another system: its star, on the galaxy chart */
        if (star) { if (MapS.Level != 4) MapS.Go(4); if (W.Stars.Get(id) is { } s) { Look(s, Math.Min(MapLy, 80)); StarSel = s.Id; } Chart().Moved(); MapS.Panel.Dirty(); return; }
        if (MapS.Level is 1 or 4) MapS.Go(3); var o = MapS.Orbit;
        if (W.Sys.BodyAt(id) is { } b) o.Planet_(b);
        else { int bi = W.Site(id)?.Body ?? W.PlaceOf(id)?.Body ?? 0; var pb = W.Sys.Bodies[Math.Clamp(bi, 0, W.Sys.Bodies.Count - 1)]; o.Go(id, Math.Max(MapView.MinMpp * 8, pb.R / 120)); }
        Sel = id; M.Snd.Play("click", 0.35f, 1.15f, true); MapS.Panel.Dirty();
    }
    /// <summary>Everything the words name: places here first (names that start with the words before names that hold them), then stars, nearest first. A place in another system ("Ishethane IIa", "Narothane Exchange") finds its star by the leading words.</summary>
    List<(string id, string name, bool star, string at)> Hits(string t)
    {
        var l = new List<(string id, string name, bool star, string at)>(); var seen = new HashSet<string>(); var low = t.ToLowerInvariant();
        foreach (var x in W.Targets().Where(x => x.name.Contains(t, StringComparison.OrdinalIgnoreCase)).OrderBy(x => !x.name.StartsWith(t, StringComparison.OrdinalIgnoreCase)).ThenBy(x => x.name.Length)) if (seen.Add(x.id)) l.Add((x.id, x.name, false, ""));
        var stars = W.Stars.Find(t, MapAt, 8); var words = t.Split(' ', StringSplitOptions.RemoveEmptyEntries); bool lead = false;
        for (int n = words.Length - 1; stars.Count == 0 && n >= 1; n--) { stars = W.Stars.Find(string.Join(' ', words.Take(n)), MapAt, 3); lead = true; }
        if (lead) foreach (var s in stars) if (W.ChartedStar(s.Id)) foreach (var q in Places.Of(W, s.Id)) if (q.Low.Contains(low, StringComparison.Ordinal) && seen.Add(q.Id)) l.Add((q.Id, q.Name, false, q.Star));   /* "Caleisil Ib": a world of a star named by the leading words, anywhere in claimed space */
        if (t.Length >= 3) foreach (var q in Places.Find(W, low, W.SysOf(P), 40)) if (seen.Add(q.Id)) l.Add((q.Id, q.Name, false, q.Star));
        foreach (var s in stars) if (seen.Add(s.Id)) l.Add((s.Id, s.Name, true, ""));
        return l;
    }
}
