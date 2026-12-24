using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map's search box: finds places in this system (stations, planets, moons, outposts, cities, fields, wrecks) and stars anywhere, by any part of the name. Enter again with the same words goes to the next match; the box shows which match of how many.</summary>
public partial class Ui
{
    List<(string id, string name, bool star)> _hits = new(); string _hitsFor = ""; int _hitAt;
    /// <summary>The note at the right of the search box: "2 of 5", or "None".</summary>
    public string FindNote = "";

    public void MapFind(string t)
    {
        t = t.Trim(); _starFind = t; if (t == "") { _hits.Clear(); _hitsFor = ""; FindNote = ""; Found = new(); return; }
        if (!t.Equals(_hitsFor, StringComparison.OrdinalIgnoreCase)) { _hits = Hits(t); _hitsFor = t; _hitAt = 0; } else if (_hits.Count > 0) _hitAt = (_hitAt + 1) % _hits.Count;
        FindNote = _hits.Count == 0 ? "None" : _hits.Count == 1 ? "" : $"{_hitAt + 1} of {_hits.Count}"; Found = _hits.Where(h => h.star).Select(h => W.Stars.Get(h.id)).OfType<Star>().ToList();
        if (_hits.Count == 0) return; var (id, _, star) = _hits[_hitAt];
        if (star) { if (MapS.Level != 4) MapS.Go(4); if (W.Stars.Get(id) is { } s) { Look(s, Math.Min(MapLy, 80)); StarSel = s.Id; } Chart().Moved(); MapS.Panel.Dirty(); return; }
        if (MapS.Level is 1 or 4) MapS.Go(3); var o = MapS.Orbit;
        if (W.Sys.BodyAt(id) is { } b) o.Planet_(b);
        else { int bi = W.Site(id)?.Body ?? W.PlaceOf(id)?.Body ?? 0; var pb = W.Sys.Bodies[Math.Clamp(bi, 0, W.Sys.Bodies.Count - 1)]; o.Go(id, Math.Max(MapView.MinMpp * 8, pb.R / 120)); }
        Sel = id; M.Snd.Play("click", 0.35f, 1.15f, true); MapS.Panel.Dirty();
    }
    /// <summary>Everything the words name: places here first (names that start with the words before names that hold them), then stars, nearest first. A place in another system ("Ishethane IIa", "Narothane Exchange") finds its star by the leading words.</summary>
    List<(string id, string name, bool star)> Hits(string t)
    {
        var l = new List<(string id, string name, bool star)>(); var seen = new HashSet<string>();
        foreach (var x in W.Targets().Where(x => x.name.Contains(t, StringComparison.OrdinalIgnoreCase)).OrderBy(x => !x.name.StartsWith(t, StringComparison.OrdinalIgnoreCase)).ThenBy(x => x.name.Length)) if (seen.Add(x.id)) l.Add((x.id, x.name, false));
        var stars = W.Stars.Find(t, MapAt, 8); var words = t.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (int n = words.Length - 1; stars.Count == 0 && n >= 1; n--) stars = W.Stars.Find(string.Join(' ', words.Take(n)), MapAt, 3);
        foreach (var s in stars) if (seen.Add(s.Id)) l.Add((s.Id, s.Name, true));
        return l;
    }
}
