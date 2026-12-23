using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The markers on the system map and their names, over the globes. Markers sit at the true places; they and the names keep one size on screen. Each name tries the spots beside its marker, then further out on a leader line, and goes where it covers nothing already placed (it keeps last frame's spot while that stays free, so names do not jump about); a name with nowhere to go is left off until there is room.
/// Things closer to their world than a marker's width are not drawn until the view is close enough to tell them apart.</summary>
public partial class MapMarks : Control
{
    public MapView V = null!; public string Hover = ""; World W => V.U.M.W!; Ui U => V.U;
    public enum K { Star, Body, Station, Base, City, Field, Wreck, Thing, Outcrop, Crash, You, Mate, Mark }
    public struct Mk { public string Id, Name; public Vector2 Q; public K Kind; public float R; public int Pri; public Color Ink; public Body? B; public float Ang; public bool Off; public Rect2 Label; public Vector2 Elbow; public bool Lead, Shown; public float Size_; }
    public readonly List<Mk> All = new(); readonly List<Rect2> _taken = new(); static readonly Dictionary<string, int> Pref = new();
    Rect2 _view;

    /// <summary>Which layers are shown, by name; all on to start.</summary>
    public static readonly HashSet<string> Hide = new() { "prices", "danger" };
    static bool On(string layer) => !Hide.Contains(layer);

    // ---- what is on the map this frame
    public void Gather()
    {
        All.Clear(); var v = V; var sys = W.Sys; var foc = v.Focus; float globe = foc == null ? 0 : (float)(foc.R / MapView.Mpp); _view = new Rect2(0, 0, Size.X - MapScreen.Side - 24, Size.Y);
        bool In(Vector2 q, float pad = 30) => q.X > -pad && q.Y > -pad && q.X < Size.X + pad && q.Y < Size.Y + pad;
        bool Hid(D3 p) { if (foc != null && globe > 3 && v.Behind(p, foc.Id)) return true; return false; }
        var sel = U.Sel;
        // the star and the worlds
        foreach (var b in sys.Bodies)
        {
            var p = W.BodyNow[b.Id]; var q = v.Scr(p); float r = (float)(b.R / MapView.Mpp); if (!In(q, r + 30)) continue; if (b.Parent > 0 && (v.Scr(W.BodyNow[b.Parent]) - q).Length() < 8 + (float)(sys.Bodies[b.Parent].R / MapView.Mpp) && Sys(b) != sel) continue; if (b.Kind != BodyKind.Star && foc != null && foc.Id != b.Id && Hid(p)) continue;
            All.Add(new Mk { Id = Sys(b), Name = b.Name, Q = q, Kind = b.Kind == BodyKind.Star ? K.Star : K.Body, R = Math.Max(r, b.Kind == BodyKind.Star ? 9 : b.Parent > 0 ? 3.5f : 5), Pri = b.Kind == BodyKind.Star ? 5 : b.Parent == 0 ? 20 : 12, B = b, Ink = MapLook.Body });
        }
        // places in orbit, on the ground, and found on the ground
        foreach (var s in sys.Sites)
        {
            if (!W.SiteNow.TryGetValue(s.Id, out var sv)) continue; var p = sv.pos; var q = v.Scr(p); if (!In(q)) continue; bool ground = s.Ground != "";
            var kind = s.Def switch { "station" => ground ? s.Type == "City" ? K.City : K.Base : K.Station, "field" => K.Field, "wreck" => K.Wreck, _ => K.Thing };
            if (kind is K.Station or K.Base && !On("stations") && !On("bases") || kind is K.City && !On("cities") || kind is K.Field && !On("rocks") || kind is K.Wreck && !On("rocks") && !On("wrecks")) continue;
            if (ground) { if (s.Body != foc?.Id || globe < 30 || Hid(p)) continue; }
            else { if (s.Body > 0 && (v.Scr(W.BodyNow[s.Body]) - q).Length() < 9 + (float)(sys.Bodies[s.Body].R / MapView.Mpp) && s.Id != sel) continue; if (Hid(p)) continue; }
            All.Add(new Mk { Id = s.Id, Name = s.Name.Replace("Derelict: ", "Derelict: "), Q = q, Kind = kind, R = 6, Pri = s.Id == sel ? 100 : kind is K.Station or K.City ? 16 : 10, Ink = MapLook.Body });
        }
        if (foc != null && globe >= 30 && (On("outcrops") || On("wrecks"))) foreach (var id in W.Charted) if (W.PlaceOf(id) is { } pl && pl.Body == foc.Id)
        {
            bool crash = pl.Kind == "crash"; if (crash ? !On("wrecks") : !On("outcrops")) continue; var p = W.PosOf(id); if (Hid(p)) continue; var q = v.Scr(p); if (!In(q)) continue;
            All.Add(new Mk { Id = id, Name = pl.Name, Q = q, Kind = crash ? K.Crash : K.Outcrop, R = 7, Pri = id == sel ? 100 : 9, Ink = MapLook.Body });
        }
        // you, your syndicate, its waypoints
        var ship = v.Ship_(); if (ship != null && !ship.Destroyed)
        {
            var q = v.Scr(ship.Pos); var f = ship.Rot * D3.Forward; var fs = v.Scr(ship.Pos + f * MapView.Mpp * 20) - q; bool docked = ship.Dock == DockState.Docked;
            All.Add(new Mk { Id = "ship", Name = "YOU", Q = docked && All.FirstOrDefault(m => m.Id == ship.DockedAt) is { Id: not null } dm ? dm.Q + new Vector2(-18, 14) : q, Kind = K.You, R = 16, Pri = 90, Ang = fs.LengthSquared() > 0.01f ? fs.Angle() : -Mathf.Pi / 2, Ink = MapLook.AmberLight });
        }
        var syn = W.SynFor(U.M.P); if (syn.Syn != null)
        {
            if (On("syndicate")) foreach (var m in syn.Mates) if (m.Id != U.M.P.Id && m.Sys == W.SysHere && m.State != MateState.Jumping && m.Pos.Length > 0) { var q = v.Scr(m.Pos); if (In(q) && !Hid(m.Pos)) All.Add(new Mk { Id = "mate:" + m.Id, Name = m.Name, Q = q, Kind = K.Mate, R = 6, Pri = 30, Ink = MapLook.Info, Size_ = 12, B = null }); }
            if (On("waypoints")) foreach (var g in syn.Syn.Pings) if (g.Sys == W.SysHere && g.Place != "" && All.FirstOrDefault(x => x.Id == g.Place) is { Id: not null } at) All.Add(new Mk { Id = g.Place, Name = g.Name != "" ? g.Name : "Waypoint", Q = at.Q + new Vector2(0, -16), Kind = K.Mark, R = 7, Pri = 40, Ink = MapLook.Info, Size_ = 12 });
        }
        Arrange();
    }
    string Sys(Body b) => W.Sys.Ref(b);
    /// <summary>Lays the names out: biggest first, each in the first free spot, last frame's spot tried first.</summary>
    void Arrange()
    {
        _taken.Clear(); _taken.Add(new Rect2(Size.X - MapScreen.Side - 20, 0, MapScreen.Side + 20, Size.Y)); _taken.Add(new Rect2(0, 0, 700, 92)); _taken.Add(new Rect2(0, 100, 84, 280)); _taken.Add(new Rect2(0, Size.Y - 44, Size.X, 44)); _taken.Add(new Rect2(80, Size.Y - 90, 140, 48));
        for (int i = 0; i < All.Count; i++) { var m = All[i]; float rr = m.Kind == K.Star ? Math.Max(m.R, 24) : m.R; if (m.Kind is not K.Body || m.R < 12) _taken.Add(new Rect2(m.Q - new Vector2(rr, rr), new Vector2(rr, rr) * 2)); }   /* the sun's glow is kept clear of names too */
        var order = Enumerable.Range(0, All.Count).OrderByDescending(i => All[i].Id == U.Sel ? 1000 : All[i].Pri).ToList();
        foreach (int i in order)
        {
            var m = All[i]; if (m.Kind == K.You) { m.Label = new Rect2(m.Q + new Vector2(m.R + 6, -8), new Vector2(MapLook.Len(MapLook.Wide(1.5f), "YOU", 10) + 2, 14)); m.Shown = true; _taken.Add(m.Label); All[i] = m; continue; }
            if (m.Kind == K.Body && m.B != null && m.B.R / MapView.Mpp > 60) { m.Shown = false; All[i] = m; continue; }
            bool sel = m.Id == U.Sel; var f = m.Kind is K.Mate or K.Mark ? MapLook.Text : MapLook.Semi; int z = sel ? 16 : m.Size_ > 0 ? (int)m.Size_ : 14; float w = MapLook.Len(f, m.Name, z) + 2, h = z + 4;
            int pick = -1; Rect2 best = default; Vector2 elbow = default; bool lead = false; int want = Pref.GetValueOrDefault(m.Id, -1);
            for (int k = -1; k < Spots; k++)
            {
                int c = k < 0 ? want : k; if (c < 0 || k >= 0 && c == want) continue; var (r, e, l) = Spot(c, m.Q, m.R, w, h); if (!_view.Encloses(r)) continue; bool free = true; var rg = r.Grow(4); foreach (var t in _taken) if (t.Intersects(rg)) { free = false; break; }   /* a little air round every name */
                if (free) { pick = c; best = r; elbow = e; lead = l; break; }
            }
            if (pick < 0) { m.Shown = false; All[i] = m; continue; }
            Pref[m.Id] = pick; m.Shown = true; m.Label = best; m.Elbow = elbow; m.Lead = lead; _taken.Add(best); All[i] = m;
        }
    }
    const int Spots = 8 + 8 * 3;
    static readonly Vector2[] Dirs = { new(1, -1), new(-1, -1), new(1, 1), new(-1, 1), new(1, 0), new(-1, 0), new(0.4f, -1), new(-0.4f, 1) };
    /// <summary>Spot c for a name of w by h beside a marker of radius r at q: the first eight right beside it, the rest out on a leader line at three lengths in eight directions.</summary>
    static (Rect2, Vector2, bool) Spot(int c, Vector2 q, float r, float w, float h)
    {
        if (c < 8) return c switch { 0 => (new Rect2(q.X + r + 6, q.Y - h / 2, w, h), q, false), 1 => (new Rect2(q.X - r - 6 - w, q.Y - h / 2, w, h), q, false), 2 => (new Rect2(q.X - w / 2, q.Y + r + 3, w, h), q, false), 3 => (new Rect2(q.X - w / 2, q.Y - r - 3 - h, w, h), q, false), 4 => (new Rect2(q.X + r + 3, q.Y - r - h + 2, w, h), q, false), 5 => (new Rect2(q.X - r - 3 - w, q.Y - r - h + 2, w, h), q, false), 6 => (new Rect2(q.X + r + 3, q.Y + r - 2, w, h), q, false), _ => (new Rect2(q.X - r - 3 - w, q.Y + r - 2, w, h), q, false) };
        c -= 8; var d = Dirs[c % 8].Normalized(); float len = r + 34 + c / 8 * 36; var e = q + d * len; bool right = d.X >= 0; float tx = right ? e.X + 10 : e.X - 10 - w; return (new Rect2(tx, e.Y - h / 2, w, h), e, true);
    }
    /// <summary>What is under a point of the screen: a marker or its name.</summary>
    public string Hit(Vector2 p)
    {
        string b = ""; float d = 15; foreach (var m in All) { float l = (m.Q - p).Length() - Math.Max(0, m.R - 8); if (l < d) { d = l; b = m.Id; } }
        if (b == "") foreach (var m in All) if (m.Shown && m.Label.Grow(2).HasPoint(p)) return m.Id; return b;
    }

    // ---- drawing
    static readonly Dictionary<string, Texture2D> Dots = new(); static Texture2D? _halo;
    /// <summary>A small lit ball for a world too small to show its globe, in its kind's colours.</summary>
    static Texture2D Dot(Color hi, Color lo) { var k = hi.ToHtml() + lo.ToHtml(); if (Dots.TryGetValue(k, out var t)) return t; var im = Image.CreateEmpty(32, 32, false, Image.Format.Rgba8); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { var p = new Vector2(x + 0.5f, y + 0.5f) / 16 - Vector2.One; float r = p.Length(); float g = Mathf.Clamp((p - new Vector2(-0.3f, -0.3f)).Length() / 1.3f, 0, 1); var c = hi.Lerp(lo, g); c.A = Mathf.Clamp((1 - r) * 16, 0, 1); im.SetPixel(x, y, c); } return Dots[k] = ImageTexture.CreateFromImage(im); }
    static (Color, Color) Tone(BodyKind k) => k switch { BodyKind.Gas => (new("efd6ac"), new("3a2c1e")), BodyKind.IceGiant or BodyKind.Ice => (new("cdeaf2"), new("1e3440")), BodyKind.Lava => (new("f0a070"), new("3a1a12")), BodyKind.Ocean => (new("a8c8ec"), new("1a2c48")), _ => (new("c9d4e0"), new("28323e")) };
    public override void _Draw()
    {
        if (U.M.W == null) return; long pt = MapCost.Start(); var ship = V.Ship_(); var sel = U.Sel;
        // the course: a dashed amber line from the ship to her target
        if (ship != null && ship.Target != "" && All.FirstOrDefault(m => m.Id == "ship") is { Id: not null } me && All.FirstOrDefault(m => m.Id == ship.Target) is { Id: not null } to) DrawDashedLine(me.Q, to.Q, MapLook.Amber, 1.8f, 8, true, true);
        foreach (var m in All) if (m.Shown && m.Lead) { var a = m.Q + (m.Elbow - m.Q).Normalized() * (m.R + 2); bool right = m.Elbow.X <= m.Label.Position.X; DrawPolyline(new[] { a, m.Elbow, m.Elbow + new Vector2(right ? 6 : -6, 0) }, MapLook.Lead, 1, true); }
        _halo ??= MapView_Radial(); int dz = On("danger") && V.Level == 3 ? DangerTier() : -1;
        foreach (var m in All)
        {
            var q = m.Q; bool on = m.Id == sel, hov = m.Id == Hover && !on; var c = MapLook.Good;
            if (dz >= 0 && m.Kind is K.Station or K.Base or K.City or K.Field or K.Wreck or K.Thing or K.Outcrop or K.Crash) { int t = Math.Max(0, dz - (m.Kind is K.Station or K.City or K.Base ? 1 : 0)); DrawTextureRect(_soft ??= new GradientTexture2D { Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 0.5f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } }, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 64, Height = 64 }, new Rect2(q - new Vector2(18, 18), new Vector2(36, 36)), false, Tiers[t]); }   /* the danger layer: a tint under each place by its tier */
            switch (m.Kind)
            {
                case K.Star: break;
                case K.Body: if (m.R <= 6 || m.B != null && m.B.R / MapView.Mpp < 2.5) { var (hi, lo) = Tone(m.B!.Kind); float r = m.B.Parent > 0 ? 4 : 6; DrawTextureRect(Dot(hi, lo), new Rect2(q - new Vector2(r, r), new Vector2(r, r) * 2), false); if (m.B.Rings) DrawArc(q, r * 1.9f, 0, Mathf.Tau, 32, new Color(hi, 0.45f), 1, true); } break;
                case K.Station: { c = PriceTint(m.Id) ?? MapLook.Good; DrawColoredPolygon(new[] { q + new Vector2(0, -5), q + new Vector2(5, 0), q + new Vector2(0, 5), q + new Vector2(-5, 0) }, c); break; }
                case K.Base: { c = MapLook.Info; var hx = new Vector2[6]; for (int i = 0; i < 6; i++) hx[i] = q + Vector2.FromAngle(Mathf.Pi / 6 + i * Mathf.Pi / 3) * 5.5f; DrawColoredPolygon(hx, c); break; }
                case K.City: { var ct = PriceTint(m.Id) ?? MapLook.AmberLight; DrawCircle(q, 13, new Color(MapLook.Amber, 0.12f), true, -1, true); for (int i = 0; i < 14; i++) { var h = Rng.Hash((ulong)m.Id.GetHashCode(), (ulong)i); DrawCircle(q + new Vector2((h % 200) / 10f - 10, (h >> 10) % 200 / 10f - 10) * 1.2f, 0.9f, new Color(MapLook.AmberLight, 0.75f)); } MapLook.Draw(this, "city", q, 13, ct); break; }
                case K.Field: MapLook.Draw(this, "rock", q, 14, MapLook.Body2); break;
                case K.Outcrop: MapLook.Draw(this, "rock", q, 14, on ? MapLook.AmberLight : MapLook.Body); break;
                case K.Wreck or K.Crash: MapLook.Draw(this, "wreck", q, 13, MapLook.Amber, 2); break;
                case K.Thing: DrawArc(q, 4, 0, Mathf.Tau, 16, MapLook.Body2, 1.4f, true); break;
                case K.Mate: { DrawPolygon(new[] { q + new Vector2(7, 0), q + new Vector2(-4, -3.5f), q + new Vector2(-2, 0) }, new[] { MapLook.Info }); DrawPolygon(new[] { q + new Vector2(7, 0), q + new Vector2(-2, 0), q + new Vector2(-4, 3.5f) }, new[] { MapLook.Info }); break; }
                case K.Mark: MapLook.Draw(this, "pin", q, 18, MapLook.Info, 1.6f); break;
                case K.You:
                {
                    DrawArc(q, 16, 0, Mathf.Tau, 40, new Color(MapLook.AmberLight, 0.5f), 1, true); var a = float.IsFinite(m.Ang) ? m.Ang : -Mathf.Pi / 2; var tip = q + Vector2.FromAngle(a) * 9; var l = q + Vector2.FromAngle(a + 2.6f) * 8; var r = q + Vector2.FromAngle(a - 2.6f) * 8; var back = q - Vector2.FromAngle(a) * 3;
                    if (float.IsFinite(q.X) && float.IsFinite(q.Y) && float.IsFinite(a) && new Rect2(-60, -60, Size.X + 120, Size.Y + 120).HasPoint(q)) { DrawPolygon(new[] { tip, l, back }, new[] { MapLook.AmberLight }); DrawPolygon(new[] { tip, back, r }, new[] { MapLook.AmberLight }); DrawPolyline(new[] { tip, l, back, r, tip }, MapLook.BtnInk, 1, true); } break;
                }
            }
            if (on) { DrawTextureRect(_halo, new Rect2(q - new Vector2(22, 22), new Vector2(44, 44)), false); DrawArc(q, Math.Max(11, m.Kind == K.Body && m.B != null ? (float)(m.B.R / MapView.Mpp) + 4 : 11), 0, Mathf.Tau, 48, MapLook.Amber, 1.4f, true); }
            else if (hov) DrawArc(q, Math.Max(10, m.Kind == K.Body && m.B != null ? (float)(m.B.R / MapView.Mpp) + 4 : 10), 0, Mathf.Tau, 40, new Color(MapLook.Body, 0.45f), 1, true);
            if (U.MapJobs(m.Id)) { var j = q + new Vector2(0, -m.R - 8); DrawCircle(j, 3, MapLook.Amber, true, -1, true); }
        }
        // names
        foreach (var m in All) if (m.Shown)
        {
            var r = m.Label; bool on = m.Id == U.Sel;
            if (m.Kind == K.You) { DrawString(MapLook.Wide(1.5f), new(r.Position.X, r.Position.Y + 12), "YOU", HorizontalAlignment.Left, -1, 10, MapLook.AmberLight); continue; }
            var f = m.Kind is K.Mate or K.Mark ? MapLook.Text : MapLook.Semi; int z = on ? 16 : m.Size_ > 0 ? (int)m.Size_ : 14; var ink = on ? MapLook.AmberLight : m.Id == Hover ? MapLook.Strong : m.Ink; if (PriceTint(m.Id) is { } pc && U.Good != "") ink = on ? ink : pc;
            MapLook.Say(this, f, m.Name, r.Position.X + 1, r.Position.Y + z - 1, z, ink);
        }
        Edges(); Scale(); MapCost.Part("names", pt); MapCost.Add(pt);
    }
    static Texture2D MapView_Radial() => new GradientTexture2D { Gradient = new Gradient { Colors = new[] { new Color(MapLook.Amber, 0.3f), new Color(MapLook.Amber, 0) }, Offsets = new[] { 0f, 1f } }, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 64, Height = 64 };
    /// <summary>For the prices layer with a good chosen: a station's marker from red to green by what it pays for it, among those heard.</summary>
    Color? PriceTint(string id)
    {
        if (!On("prices") || !W.Prices.TryGetValue(id, out var b)) return null;
        if (U.Good == "") { double age = b.Live ? 0 : W.Now - b.At; return age < 900 ? MapLook.Good : age < 3 * 3600 ? MapLook.AmberLight : MapLook.Muted; }   /* the prices layer: how fresh each place's prices are */
        if (b.Bid(U.Good) <= 0) return null; int lo = int.MaxValue, hi = 0; foreach (var x in W.Prices.Values) { int v = x.Bid(U.Good); if (v <= 0) continue; lo = Math.Min(lo, v); hi = Math.Max(hi, v); }
        float k = hi == lo ? 1 : (b.Bid(U.Good) - lo) / (float)(hi - lo); return MapLook.Bad.Lerp(MapLook.Good, k);
    }
    /// <summary>Arrows at the edge for you, the chosen place and the course's end when they are off the screen: the name only.</summary>
    void Edges()
    {
        var ship = V.Ship_(); var want = new List<(string id, string name, D3 p, Color c)>(); if (ship != null && !ship.Destroyed) want.Add(("ship", "YOU", ship.Pos, MapLook.AmberLight));
        foreach (var id in new[] { U.Sel, ship?.Target ?? "" }) if (id != "" && !want.Any(x => x.id == id) && W.Targets().FirstOrDefault(t => t.id == id) is { id: not null } t) want.Add((id, t.name, W.PosOf(id), id == U.Sel ? MapLook.AmberLight : MapLook.Body));
        if (V.Focus is { } fb && V.Near_ > 0.5) foreach (var s in W.Sys.Sites) if (s.Body == fb.Id && s.Ground == "" && s.Def == "station" && !want.Any(x => x.id == s.Id)) want.Add((s.Id, s.Name, W.SiteNow[s.Id].pos, MapLook.Body));
        var box = new Rect2(110, 110, _view.Size.X - 140, _view.Size.Y - 190); var mid = V.Centre;
        foreach (var (id, name, p, c) in want)
        {
            var q = V.Scr(p); if (box.HasPoint(q) && !(V.Focus is { } f && V.Behind(p, f.Id))) continue; if (box.HasPoint(q)) continue; var d = (q - mid); if (d.LengthSquared() < 1) continue; d = d.Normalized();
            float t = Math.Min(d.X != 0 ? (d.X > 0 ? box.End.X - mid.X : box.Position.X - mid.X) / d.X : 1e9f, d.Y != 0 ? (d.Y > 0 ? box.End.Y - mid.Y : box.Position.Y - mid.Y) / d.Y : 1e9f); var e = mid + d * t;
            var o = d.Orthogonal(); var ac = id == "ship" ? MapLook.AmberLight : MapLook.Good; DrawPolygon(new[] { e + d * 9, e - d * 5 + o * 6, e - d * 2 }, new[] { ac }); DrawPolygon(new[] { e + d * 9, e - d * 2, e - d * 5 - o * 6 }, new[] { ac });
            var f2 = id == "ship" ? MapLook.Wide(1.5f) : MapLook.Semi; int z = id == "ship" ? 10 : 13; float w = MapLook.Len(f2, name, z); var at = e - d * 18 + new Vector2(d.X > 0.3f ? -w : d.X < -0.3f ? 0 : -w / 2, d.Y > 0.3f ? -2 : 14);
            if (id == "ship") DrawString(f2, at, name, HorizontalAlignment.Left, -1, z, c); else MapLook.Say(this, f2, name, at.X, at.Y, z, c);
        }
    }
    /// <summary>The scale bar, bottom left: a round length under 120 pixels.</summary>
    static Texture2D? _soft;
    static readonly Color[] Tiers = { MapLook.Good, MapLook.Amber, MapLook.Bad }; static readonly string[] TierNames = { "low", "raised", "high" };
    /// <summary>This system's danger tier, 0 to 2: the chance of an ambush at its arrival point, one tier up while pirates have been reported here. Stations and settlements count a tier lower: they are guarded.</summary>
    int DangerTier() { var st = W.StarOf(W.SysHere); double d = W.Danger(st); int t = d < 0.03 ? 0 : d < 0.09 ? 1 : 2; if (W.Piracy.TryGetValue(st.Id, out var x) && W.Now - x.At < World.PirateFor) t = Math.Min(2, t + 1); return t; }
    /// <summary>The danger layer's key, beside the scale.</summary>
    void DangerKey() { float x = 240, y = Size.Y - 57; DrawString(MapLook.Text, new(x, y), "danger", HorizontalAlignment.Left, -1, 12, MapLook.Muted); x += MapLook.Len(MapLook.Text, "danger", 12) + 12; for (int i = 0; i < 3; i++) { DrawCircle(new(x + 5, y - 4), 5, new Color(Tiers[i], 0.6f)); DrawString(MapLook.Text, new(x + 14, y), TierNames[i], HorizontalAlignment.Left, -1, 12, MapLook.Muted); x += 24 + MapLook.Len(MapLook.Text, TierNames[i], 12) + 12; } }
    void Scale()
    {
        if (On("danger") && V.Level == 3) DangerKey();
        double want = 110 * MapView.Mpp, unit = Math.Pow(10, Math.Floor(Math.Log10(want))); foreach (var k in new[] { 5.0, 2 }) if (unit * k <= want) { unit *= k; break; }
        if (unit >= 0.5 * StarSystem.AU) unit = Math.Max(1, Math.Floor(want / StarSystem.AU)) * StarSystem.AU; float w = (float)(unit / MapView.Mpp), x = 96, y = Size.Y - 64;
        DrawLine(new(x, y), new(x + w, y), MapLook.Muted, 1); DrawLine(new(x, y - 5), new(x, y + 5), MapLook.Muted, 1); DrawLine(new(x + w, y - 5), new(x + w, y + 5), MapLook.Muted, 1);
        MapLook.Say(this, MapLook.Text, unit >= 0.5 * StarSystem.AU ? $"{unit / StarSystem.AU:0} AU" : MapLook.Far(unit), x + w / 2, y - 12, 12, MapLook.Muted, 0);
    }
}
