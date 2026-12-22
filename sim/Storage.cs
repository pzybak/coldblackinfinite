using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

public class Stack { public string Id = ""; public int N; }

/// <summary>Where things sit in a container. The item counts stay the truth; this remembers which square each stack is in.</summary>
public class Layout
{
    public List<Stack?> S = new();
    public static int Limit(string id) { var i = Items.Get(id); return i.Heavy || id is "suit" or "drill" or "torch" or "recorder" ? 1 : Math.Clamp((int)(32 / i.Bulk), 1, 64); }
    /// <summary>Make the squares agree with the counts after anything was added or removed elsewhere.</summary>
    public void Fix(Dictionary<string, int> d, int slots)
    {
        while (S.Count < slots) S.Add(null); while (S.Count > slots && S[^1] == null) S.RemoveAt(S.Count - 1);
        for (int i = 0; i < S.Count; i++) if (S[i] is { } s && (s.N <= 0 || !d.ContainsKey(s.Id))) S[i] = null;
        foreach (var (id, want) in d)
        {
            int have = 0; foreach (var s in S) if (s?.Id == id) have += s.N; if (have == want) continue; int lim = Limit(id);
            for (int i = S.Count - 1; i >= 0 && have > want; i--) if (S[i] is { } s && s.Id == id) { int k = Math.Min(s.N, have - want); have -= k; if ((s.N -= k) <= 0) S[i] = null; }
            foreach (var s in S) if (have < want && s?.Id == id && s.N < lim) { int k = Math.Min(lim - s.N, want - have); s.N += k; have += k; }
            for (int i = 0; have < want; i++) { if (i == S.Count) S.Add(null); if (S[i] != null) continue; int k = Math.Min(lim, want - have); S[i] = new() { Id = id, N = k }; have += k; }
        }
    }
    public void Sort(Dictionary<string, int> d, int slots) { S.Clear(); var ids = d.Keys.OrderBy(k => Array.FindIndex(Items.List, x => x.Id == k)).ToList(); foreach (var id in ids) { int n = d[id], lim = Limit(id); while (n > 0) { int k = Math.Min(n, lim); S.Add(new() { Id = id, N = k }); n -= k; } } Fix(d, slots); }
}
/// <summary>A station's price list as last heard.</summary>
public class Bulletin { public double At; public bool Live; /* who brought it from another system: a trader's name, or "a pilot"; empty for one heard here */ public string Via = ""; public Dictionary<string, int[]> P = new(); public int Ask(string g) => P.TryGetValue(g, out var v) ? v[0] : 0; public int Bid(string g) => P.TryGetValue(g, out var v) ? v[1] : 0; public int Stock(string g) => P.TryGetValue(g, out var v) ? v[2] : 0; }

public partial class World
{
    public const int PackSlots = 36, HoldSlots = 54, BoxSlots = 18;
    public record struct Container(Dictionary<string, int> Items, Layout Grid, double Max, int Slots) { public double Used() { double b = 0; foreach (var (id, n) in Items) b += Sim.Items.Get(id).Bulk * n; return b; } }
    /// <summary>A container this player can reach right now: "pack", "hold" from the cargo room, or "box3" on a derelict within arm's length.</summary>
    public Container? Store(Player p, string name)
    {
        if (name == "pack") return new(p.Bag, p.Grid, Player.BagMax, PackSlots);
        if (name == "hold") { var (s, room) = RoomOf(p); return s != null && room == s.Def.HoldRoom && May(p, s.Owner) ? new(s.Cargo, s.Grid, s.HoldMax, HoldSlots) : null; }
        if (name.StartsWith("box") && Wrecks.FirstOrDefault(w => w.Id == p.Frame) is { } k && k.Loot.TryGetValue(name, out var loot) && FrameDef(p.Frame).Fixtures.FirstOrDefault(f => f.Id == name) is { } fx && (fx.Box.Closest(p.Eye) - p.Eye).Length < 3) { if (!k.Grids.TryGetValue(name, out var g)) k.Grids[name] = g = new(); return new(loot, g, 999, BoxSlots); }
        return null;
    }
    void Tidy() { foreach (var s in Ships) Load(s); foreach (var p in Players) p.Grid.Fix(p.Bag, PackSlots); foreach (var s in Ships) s.Grid.Fix(s.Cargo, HoldSlots); foreach (var w in Wrecks) foreach (var (id, g) in w.Grids) g.Fix(w.Loot[id], BoxSlots); }
    static void Add(Dictionary<string, int> d, string id, int n) { var v = d.GetValueOrDefault(id) + n; if (v <= 0) d.Remove(id); else d[id] = v; }

    void SlotCmd(Player p, CSlot c)
    {
        Tidy(); if (Store(p, c.From) is not { } a) return; if (c.To == "sort") { a.Grid.Sort(a.Items, a.Slots); return; }
        if (c.I < 0 || c.I >= a.Grid.S.Count || a.Grid.S[c.I] is not { } s) return; int n = Math.Clamp(c.N, 1, s.N); var id = s.Id;
        if (Items.Get(id).Heavy && c.To != "hold") { if (Unstow(p, a.Items, id)) { Take(a.Grid, c.I, 1); if (c.To == "ground") PutDown(p); } return; }
        if (c.To == "ground") { Take(a.Grid, c.I, n); Add(a.Items, id, -n); Lay(new() { Id = _nextDrop++, Frame = p.Frame, Pos = p.Walking ? p.Pos + p.Up * 0.2 + p.Rot * D3.Forward * 0.5 : p.Pos, Items = new() { [id] = n }, Expires = Now + 86400 }); Event("use", p.Id, 1); return; }
        if (Store(p, c.To) is not { } b) return; bool same = ReferenceEquals(a.Items, b.Items); var t = c.J >= 0 && c.J < b.Grid.S.Count ? b.Grid.S[c.J] : null; if (c.J >= b.Grid.S.Count || same && c.J == c.I) return;
        if (t != null && t.Id != id)
        {   // trade places, but only whole stacks
            if (n != s.N) return; if (!same) { double da = Items.Get(t.Id).Bulk * t.N - Items.Get(id).Bulk * n; if (a.Used() + da > a.Max + 1e-6 || b.Used() - da > b.Max + 1e-6) { Tell(p, "No room to swap those"); return; } Add(a.Items, id, -n); Add(b.Items, id, n); Add(b.Items, t.Id, -t.N); Add(a.Items, t.Id, t.N); }
            a.Grid.S[c.I] = t; b.Grid.S[c.J] = s; Tidy(); Event("pick", p.Id, 0.4); return;
        }
        if (!same) n = Math.Min(n, (int)((b.Max - b.Used()) / Items.Get(id).Bulk + 1e-6)); if (c.J >= 0) n = Math.Min(n, Layout.Limit(id) - (t?.N ?? 0)); if (n < 1) { if (!same) Tell(p, "No room"); return; }
        if (c.J < 0 && same) return; Take(a.Grid, c.I, n); if (!same) { Add(a.Items, id, -n); Add(b.Items, id, n); } if (c.J >= 0) { if (t != null) t.N += n; else b.Grid.S[c.J] = new() { Id = id, N = n }; } Tidy(); Event("pick", p.Id, 0.4);
    }
    static void Take(Layout g, int i, int n) { if ((g.S[i]!.N -= n) <= 0) g.S[i] = null; }

    // ================================================================== what the player knows about the market
    public Dictionary<string, Bulletin> Prices = new(); public HashSet<string> Charted = new(); double _nextNews; int _scan;
    /// <summary>Every station broadcasts its price list on the hour. A powered radio hears all of them; a docked ship reads the live board.</summary>
    void News()
    {
        bool hour = Now >= _nextNews; if (hour) _nextNews = (Math.Floor(Now / 3600) + 1) * 3600; bool radio = hour && (Prices.Count == 0 || Ships.Any(s => s.Owner != "" && !s.Destroyed && s.D("sensors").Powered));
        foreach (var st in Econ.Stations) { bool live = People.Any(p => StationOf(p) == st.Id); if (Prices.TryGetValue(st.Id, out var o)) o.Live = live; if (!live && !radio) continue; var b = new Bulletin { At = Now, Live = live }; foreach (var g in st.Target.Keys) b.P[g] = new[] { st.Ask(g), st.Bid(g), (int)st.Stock[g] }; Prices[st.Id] = b; }
    }
    void Scan() { if (++_scan % 60 == 30) { ScanGround(); GroundWork(); } if (_scan % 60 != 0) return; Each(Survey); }
    /// <summary>Sites in the system being worked on that a ship has come near enough to see are charted.</summary>
    void Survey() { foreach (var x in Sys.Sites) if (!Charted.Contains(x.Id) && Ships.Any(s => !s.Destroyed && (s.Pos - SiteNow[x.Id].pos).Length < 80000)) { Charted.Add(x.Id); if (x.Def == "field") { var o = Ores(x.Id); foreach (var s in Ships.Where(s => (s.Pos - SiteNow[x.Id].pos).Length < 80000)) Say(s, $"Surveyed {x.Name}: " + string.Join(", ", o.Where(k => k.Value > 0).Select(k => $"{k.Value} {Items.Get(k.Key).Name.ToLower()}"))); } } }
    /// <summary>Ore still in a rock cluster.</summary>
    public Dictionary<string, int> Ores(string field) => Ores(field, false);
    /// <summary>The same, or what lies deeper than a hand drill reaches.</summary>
    public Dictionary<string, int> Ores(string field, bool deep) { var d = new Dictionary<string, int>(); foreach (var f in FrameDef(field).Fixtures.Where(f => f.Kind == Fx.Ore)) d[OreIds[f.Idx]] = d.GetValueOrDefault(OreIds[f.Idx]) + (deep ? DeepLeft(field, f) : TopLeft(field, f)); return d; }
    public (string id, int price)? BestBuyer(string g) => Prices.Where(p => p.Value.Bid(g) > 0 && StarSystem.SystemOf(p.Key) == SysHere).OrderByDescending(p => p.Value.Bid(g)).Select(p => ((string, int)?)(p.Key, p.Value.Bid(g))).FirstOrDefault();
    public (string id, int price)? BestSeller(string g) => Prices.Where(p => p.Value.Stock(g) > 0 && StarSystem.SystemOf(p.Key) == SysHere).OrderBy(p => p.Value.Ask(g)).Select(p => ((string, int)?)(p.Key, p.Value.Ask(g))).FirstOrDefault();
    /// <summary>How many of a good the player's contracts still call for, and how many are on board.</summary>
    public int Needed(Player p, string g) => p.Jobs.Where(c => c.Kind == "supply" && c.Good == g).Sum(c => c.Qty);
    public int Have(Player p, string g) => p.Bag.GetValueOrDefault(g) + (Mine(p)?.Cargo.GetValueOrDefault(g) ?? 0);
}
