using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The system seen from above its ecliptic. The planets' orbits are drawn evenly spaced so the inner ones have room; around each planet the scale is true.
/// Sites too close to their planet to tell apart are spread around it.</summary>
public partial class MapView : Control
{
    public Ui U = null!; static double _px; static D3 _c; static World? _for; static string _forSys = ""; static bool _moved; static readonly Dictionary<int, D3[]> Orbits = new(); static readonly Color Ink = new("e9e1cf"), Dim = new(0.91f, 0.88f, 0.81f, 0.5f), Amber = new("ffae3d"), Cyan = new("6fdcf0"), Green = new("6fe39a"), Red = new("ff5a3c"); World W => U.M.W!; bool _drag; Vector2 _press; readonly Dictionary<string, Vector2> _at = new(); string _hover = "";
    Ship? S => W.RoomOf(U.M.P).ship ?? W.Mine(U.M.P);
    public override void _Ready() { ClipContents = true; Resized += () => { if (_for != W || _forSys != W.SysHere || !_moved) Fit(); }; }
    public override void _Process(double d) { long t0 = MapCost.Start(); QueueRedraw(); MapCost.Add(t0); }
    void Fit() { if (Size.X < 10) return; _for = W; _forSys = W.SysHere; _moved = false; Orbits.Clear(); _out = W.Sys.Bodies.Where(b => b.Parent == 0).Max(b => b.Sma); _rings = W.Sys.Bodies.Where(b => b.Parent == 0).Select(b => b.Sma).Append(0).Order().ToArray(); double r = W.Sys.Sites.Max(s => Warp(W.SiteNow[s.Id].pos).Length); _c = D3.Zero; _px = Math.Min(Size.X, Size.Y) * 0.43 / r; }
    static D3 Flat(D3 p) => new(p.X, 0, p.Z); static double _out = 1; static double[] _rings = { 0, 1 }; static D3 Warp(D3 p) { p = Flat(p); double l = p.Length; if (l < 1) return p; int k = 1; while (k < _rings.Length - 1 && l > _rings[k]) k++; double f = k - 1 + (l - _rings[k - 1]) / (_rings[k] - _rings[k - 1]); return p * (_out * f / (_rings.Length - 1) / l); }
    /// <summary>Place on the chart of something that belongs to a planet, or to none.</summary>
    D3 On(D3 p, int top) => top <= 0 ? Warp(p) : Warp(W.BodyNow[top]) + Flat(p - W.BodyNow[top]); int TopNear(D3 p) { int b = -1; double d = 4e9; foreach (var x in W.Sys.Bodies) if (x.Parent == 0 && (W.BodyNow[x.Id] - p).Length is var l && l < d) { d = l; b = x.Id; } return b; }
    Vector2 Scr(D3 p) => new((float)Math.Clamp(Size.X / 2 + (p.X - _c.X) * _px, -1e6, 1e6), (float)Math.Clamp(Size.Y / 2 + (p.Z - _c.Z) * _px, -1e6, 1e6));
    public void Focus(D3 p, double range) { _c = On(p, TopNear(p)); _px = Math.Min(Size.X, Size.Y) * 0.4 / range; _moved = true; }
    public void Whole() => Fit();
    public override void _GuiInput(InputEvent e) { long t0 = MapCost.Start(); Take(e); MapCost.Add(t0); }
    void Take(InputEvent e)
    {
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown && b.Pressed) { double k = b.ButtonIndex == MouseButton.WheelUp ? 1.35 : 1 / 1.35, n = Math.Clamp(_px * k, 1e-11, 2e-4); var m = b.Position - Size / 2; _c += new D3(m.X / _px - m.X / n, 0, m.Y / _px - m.Y / n); _px = n; _moved = true; }
            if (b.ButtonIndex == MouseButton.Left) { if (b.Pressed) { _drag = true; _press = b.Position; if (b.DoubleClick && Near(b.Position) is { Length: > 0 } t) U.Target(t); } else { _drag = false; if ((b.Position - _press).Length() < 5) U.Pick(Near(b.Position)); } } AcceptEvent();
        }
        if (e is InputEventMouseMotion mm) { _hover = Near(mm.Position); if (_drag && (mm.Position - _press).Length() > 4) { _moved = true; _c -= new D3(mm.Relative.X / _px, 0, mm.Relative.Y / _px); } }
    }
    string Near(Vector2 p) { var b = ""; float d = 24; foreach (var (id, q) in _at) if ((q - p).Length() is var l && l < d) { d = l; b = id; } return b; }
    int Top(int b) { while (b != 0 && W.Sys.Bodies[b].Parent > 0) b = W.Sys.Bodies[b].Parent; return b; }
    static Color Col(BodyKind k) => k.ToString() switch { "Star" => new("ffe2a0"), "Gas" => new("d8a56a"), "IceGiant" => new("7fb8d8"), "Ocean" => new("4f8fd0"), "Lava" => new("d8552f"), "Ice" => new("c8dde8"), _ => new("9a8f82") };
    void T(Font f, string s, float x, float y, int z, Color c, int a = -1) { float w = Pen.Len(f, s, z); if (a > 0) x -= w; if (a == 0) x -= w / 2; DrawString(f, new(x + 1, y + 1), s, HorizontalAlignment.Left, -1, z, new Color(0, 0, 0, 0.8f)); DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, z, c); }
    MultiMesh? _sky; (ulong, Vector2) _skyFor; static Texture2D? _disc;
    /// <summary>The faint stars behind the system, made from its seed: one multimesh, built when the system or the size changes, drawn in one call (they were 260 calls a frame).</summary>
    void Backdrop(ulong seed)
    {
        if (_sky == null || _skyFor != (seed, Size))
        {
            if (_disc == null) { var im = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8); for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float d = new Vector2(x - 7.5f, y - 7.5f).Length(); im.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp(8 - d, 0, 1))); } _disc = ImageTexture.CreateFromImage(im); }
            _sky ??= new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = 260 }; _skyFor = (seed, Size);
            for (int i = 0; i < 260; i++) { var h = Rng.Hash(seed, (ulong)i); float r = 0.6f + (h >> 40) % 10 / 12f; _sky.SetInstanceTransform2D(i, new Transform2D(0, new Vector2(r * 2, r * 2), 0, new Vector2(h % 10007 / 10007f * Size.X, (h >> 20) % 10007 / 10007f * Size.Y))); _sky.SetInstanceColor(i, new Color(1, 1, 1, 0.08f + (h >> 50) % 10 / 60f)); }
        }
        DrawMultimesh(_sky, _disc);
    }
    readonly List<Rect2> _taken = new();
    /// <summary>Two-line label in the first free spot beside its marker.</summary>
    void Label(string a, string b, Vector2 q, float r, Color ca, Color cb)
    {
        float w = Math.Max(Pen.Len(Type.Bold, a, 18), Pen.Len(Type.Text, b, 16)), h = b == "" ? 18 : 34; Rect2 best = default; int al = -1; float bad = 1e9f;
        foreach (var (p, x) in new[] { (new Vector2(r + 7, -h / 2), -1), (new(-r - 7 - w, -h / 2), 1), (new(-w / 2, r + 5), 0), (new(-w / 2, -r - 5 - h), 0), (new(r + 2, r - 2), -1), (new(-r - 2 - w, r - 2), 1), (new(r + 2, -r - h + 2), -1), (new(-r - 2 - w, -r - h + 2), 1), (new(r + 30, 14), -1), (new(-r - 30 - w, 14), 1), (new(-w / 2, r + 34), 0) }) { var k = new Rect2(q + p, new(w, h)); float o = _taken.Sum(t => t.Intersects(k) ? t.Intersection(k).Area : 0) + (k.Position.X < 4 || k.End.X > Size.X - 4 ? 9999 : 0); if (o < bad) { bad = o; best = k; al = x; } if (o <= 0) break; }
        _taken.Add(best); float tx = al < 0 ? best.Position.X : al > 0 ? best.End.X : best.GetCenter().X; T(Type.Bold, a, tx, best.Position.Y + 15, 18, ca, al); if (b != "") T(Type.Text, b, tx, best.Position.Y + 31, 16, cb, al);
    }
    public override void _Draw() { long t0 = MapCost.Start(); Paint(); MapCost.Add(t0); MapCost.Drawn(MapCost.Of(_c.X, _c.Z, _px, U.Sel)); }
    void Paint()
    {
        if (U.M.W == null) return; if (_for != W || _forSys != W.SysHere) Fit(); if (_for != W) return; long pt = MapCost.Start(); var sys = W.Sys; DrawRect(new(Vector2.Zero, Size), new("06090c")); var sun = Scr(D3.Zero);
        Backdrop(sys.Seed);
        pt = MapCost.Part("background", pt);
        // orbits
        foreach (var b in sys.Bodies) if (b.Parent >= 0)
            {
                if (b.Parent > 0 && b.Sma * _px < 14 || b.Parent == 0 && _px * _out > 2e5 || b.Sma * _px > 4e5) continue; if (!Orbits.TryGetValue(b.Id, out var o)) { double per = Math.Tau * Math.Sqrt(b.Sma * b.Sma * b.Sma / sys.Bodies[b.Parent].Mu); o = new D3[161]; for (int i = 0; i <= 160; i++) { double t = W.Now + per * i / 160; o[i] = sys.BodyPos(b.Id, t) - sys.BodyPos(b.Parent, t); } Orbits[b.Id] = o; }
                int tp = Top(b.Parent); DrawPolyline(o.Select(x => Scr(b.Parent == 0 ? Warp(x) : On(W.BodyNow[b.Parent] + x, tp))).ToArray(), new Color(Col(b.Kind), 0.28f), 1.2f, true);
            }
        pt = MapCost.Part("orbits", pt);
        _at.Clear(); _taken.Clear(); var names = new List<(string n, Vector2 q, float r)>(); foreach (var b in sys.Bodies.OrderByDescending(b => b.R))
        {
            bool moon = b.Parent > 0; if (moon && b.Sma * _px < 14) continue; var q = Scr(On(W.BodyNow[b.Id], moon ? Top(b.Id) : -1)); float r = Math.Max((float)(b.R * _px), b.Id == 0 ? 11 : moon ? 3.5f : 6.5f); if (q.X < -r || q.Y < -r || q.X > Size.X + r || q.Y > Size.Y + r) continue; var c = Col(b.Kind); if (b.Id == 0) for (int i = 5; i > 0; i--) DrawCircle(q, r + i * 7, new Color(c, 0.05f)); DrawCircle(q, r, c, true, -1, true); if (b.Id != 0) { var d = (sun - q).Normalized(); DrawArc(q, r * 0.96f, d.Angle() + Mathf.Pi / 2, d.Angle() + Mathf.Pi * 1.5f, 24, new Color(0, 0, 0, 0.35f), Math.Max(1, r * 0.5f)); } if (b.Rings) DrawArc(q, r * 1.8f, 0, Mathf.Tau, 48, new Color(c, 0.5f), 1.5f, true); _at[sys.Ref(b)] = q; names.Add((b.Name.ToUpper(), q, r));
        }
        pt = MapCost.Part("bodies", pt);
        // sites, spread around their planet while it is too small on screen to tell them apart
        const float fan = 44; foreach (var g in sys.Sites.GroupBy(s => Top(s.Body)))
        {
            var pc = Scr(Warp(W.BodyNow[g.Key])); int gk = g.Key; Vector2 SP(SiteDef s) => Scr(On(W.SiteNow[s.Id].pos, gk)); var tight = g.Where(s => (SP(s) - pc).Length() < fan).OrderBy(s => (W.SiteNow[s.Id].pos - W.BodyNow[g.Key]) is var d ? Math.Atan2(d.Z, d.X) : 0).ToList(); foreach (var s in g) { int i = tight.IndexOf(s); if (i >= 0) { float a = -Mathf.Pi / 2 + 0.6f * (g.Key % 3) + Mathf.Tau * i / tight.Count; var v = Vector2.FromAngle(a) * fan; DrawLine(pc, pc + v, new Color(Ink, 0.12f), 1, true); _at[s.Id] = pc + v; } else _at[s.Id] = SP(s); }
        }
        var ship = S; var sp = ship == null ? Vector2.Zero : Scr(On(ship.Pos, TopNear(ship.Pos))); if (ship != null && ship.Dock == DockState.Docked && _at.TryGetValue(ship.DockedAt, out var dq)) sp = dq; else if (ship != null && W.Nearest(ship.Pos, 1e6) is { } nr && _at.TryGetValue(nr.Id, out var nq) && ((nq - sp).Length() < 26 || (sp - Scr(Warp(W.BodyNow[Top(nr.Body)]))).Length() < fan)) sp = nq + new Vector2(-16, 12);   /* beside a place only when it would be drawn on top of it anyway, or when places close to a planet are fanned out around it */
        if (ship != null && ship.Target != "" && _at.TryGetValue(ship.Target, out var tq)) { DrawDashedLine(sp, tq, new Color(Amber, 0.7f), 1.8f, 8, true, true); }
        foreach (var q in _at.Where(a => sys.BodyAt(a.Key) == null).Select(a => a.Value)) _taken.Add(new(q - new Vector2(17, 17), new(34, 34))); if (ship != null) _taken.Add(new(sp - new Vector2(12, 12), new(24, 24)));
        var bids = U.Good == "" ? null : W.Prices.Where(p => p.Value.Bid(U.Good) > 0).ToDictionary(p => p.Key, p => p.Value); int lo = bids is { Count: > 0 } ? bids.Min(b => b.Value.Bid(U.Good)) : 0, hi = bids is { Count: > 0 } ? bids.Max(b => b.Value.Bid(U.Good)) : 0;
        foreach (var s in sys.Sites)
        {
            var q = _at[s.Id]; if (q.X < -50 || q.Y < -50 || q.X > Size.X + 50 || q.Y > Size.Y + 50) continue; var (ic, c) = s.Def switch { "station" => (Art.Stations[s.Type].icon, new Color(Art.Stations[s.Type].tint)), "wreck" => ("wreck", new Color("b0a79a")), "beacon" => ("radio", new Color("e0a040")), "pod" => ("crate", new Color("b0a79a")), "cache" => ("eye", new Color("8fc4d0")), _ => ("rock", new Color("c39a6a")) }; string sub = s.Def == "station" ? s.Type : s.Def == "wreck" ? (World.IsFind(s.Id) ? s.Type : "Derelict") : s.Def is "beacon" or "pod" or "cache" ? s.Type : W.Charted.Contains(s.Id) ? "Surveyed" : "Not surveyed"; var sc = Dim; bool mute = false;
            if (U.Good != "") { if (s.Def == "station" && bids!.TryGetValue(s.Id, out var bl)) { float k = hi == lo ? 1 : (bl.Bid(U.Good) - lo) / (float)(hi - lo); c = Red.Lerp(Green, k); sub = $"pays {bl.Bid(U.Good)}" + (bl.Stock(U.Good) > 0 ? $"  sells {bl.Ask(U.Good)}" : ""); sc = c; } else if (s.Def == "field" && W.Charted.Contains(s.Id) && W.Ores(s.Id).GetValueOrDefault(U.Good) is > 0 and var left) { c = Green; sub = $"{left} to mine"; sc = c; } else mute = true; } if (mute) c = new Color(c, 0.25f);
            float r = s.Def == "station" ? 15 : 12; DrawCircle(q, r, mute ? new Color("0c1216") : new Color(c, 1), true, -1, true); DrawTextureRect(Art.Glyph(ic), new(q - new Vector2(r * 0.66f, r * 0.66f), new(r * 1.32f, r * 1.32f)), false, mute ? c : new("06090c")); if (U.Sel == s.Id || _hover == s.Id) DrawArc(q, r + 5, 0, Mathf.Tau, 40, U.Sel == s.Id ? Amber : new Color(Ink, 0.5f), 2, true); if (ship?.Target == s.Id) foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { var k = q + new Vector2(x, y) * (r + 10); DrawLine(k, k - new Vector2(x * 7, 0), Amber, 2); DrawLine(k, k - new Vector2(0, y * 7), Amber, 2); }
            Label(s.Name.Replace("Derelict: ", ""), sub, q, r, mute ? new Color(Ink, 0.3f) : Ink, mute ? new Color(Ink, 0.25f) : sc);
            int job = Local.Of(W).Jobs.Count(a => a.To == s.Id || a.Site == s.Id); if (job > 0) { var j = q + new Vector2(0, -r - 11); DrawCircle(j, 9, Amber, true, -1, true); DrawTextureRect(Art.Glyph("board"), new(j - new Vector2(6, 6), new(12, 12)), false, new("06090c")); }
        }
        if (ship != null) { var f = ship.Rot * D3.Forward; float a = Mathf.Atan2((float)f.Z, (float)f.X); if (ship.Dock == DockState.Docked) DrawArc(sp, 21, 0, Mathf.Tau, 40, Cyan, 2, true); else if (Math.Abs(sp.X) < 1e5 && Math.Abs(sp.Y) < 1e5) DrawColoredPolygon(new[] { sp + Vector2.FromAngle(a) * 13, sp + Vector2.FromAngle(a + 2.5f) * 10, sp + Vector2.FromAngle(a - 2.5f) * 10 }, Cyan); Label(ship.Name.ToUpper() + (ship.Dock == DockState.Docked ? ", docked" : ""), "", sp, 15, Cyan, Cyan); }
        pt = MapCost.Part("places", pt);
        foreach (var (n, q, r) in names) { var b = new Rect2(q.X - Pen.Len(Type.Bold, n, 15) / 2, q.Y + r + 5, Pen.Len(Type.Bold, n, 15), 16); if (_taken.Any(t => t.Intersects(b))) continue; _taken.Add(b); T(Type.Bold, n, q.X, q.Y + r + 18, 15, new Color(Ink, 0.55f), 0); }
        SynMarks(); pt = MapCost.Part("names", pt);
        // scale bar
        if (130 / _px < 4e9) { double want = 130 / _px, unit = Math.Pow(10, Math.Floor(Math.Log10(want))); foreach (var k in new[] { 5.0, 2 }) if (unit * k <= want) { unit *= k; break; } float bw = (float)(unit * _px); DrawLine(new(20, Size.Y - 20), new(20 + bw, Size.Y - 20), Dim, 2); T(Type.Text, Ui.Far(unit), 20, Size.Y - 28, 16, Dim); } else T(Type.Text, "Orbits are drawn evenly spaced. Distances are in the list", 20, Size.Y - 16, 16, Dim); T(Type.Text, "Wheel zoom   Drag pan   Click select   Double-click set course", Size.X - 16, Size.Y - 16, 16, Dim, 1);
    }
}

public partial class Ui
{
    public string Sel = "", Good = ""; MapView? _map; public static string Far(double d) => d < 1e7 ? $"{d / 1000:#,0} km" : d < 2e9 ? $"{d / 1e6:#,0} Mm" : $"{d / StarSystem.AU:0.###} AU";
    public void Pick(string id) { Sel = id == Sel ? "" : id; if (id != "") M.Snd.Play("click", 0.35f, 1.15f, true); Refill(); } public void Target(string id) { if (P.Seated) { M.Send(new CShip("target", 0, id)); Sel = id; M.Snd.Play("click", 0.5f, 0.9f, true); Refill(); } else { M.Hud.Msg("Sit in the pilot seat to set a course"); M.Snd.Play("deny", 0.5f, 1, true); } }
    string Age(Bulletin b) => b.Live ? "live" : (W.Now - b.At) / 60 is var m && m < 60 ? $"{m:0} min old" : $"{(W.Now - b.At) / 3600:0.0} h old";
    /// <summary>Text column of fixed width, right-aligned.</summary>
    void Num(Container r, string s, float w, Color? c = null, int z = 15) => L(r, s, c, z, false, w).HorizontalAlignment = HorizontalAlignment.Right;
    ScrollContainer? _sideSc;
    public void Nav()
    {
        var vs = GetViewportRect().Size; Show("nav", $"{W.Sys.Name} system", vs.X - 60, vs.Y - 50, () =>
        {
            var h = Row(); h.AddThemeConstantOverride("separation", 18); float tall = vs.Y - 190; _map = new MapView { U = this, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(400, tall) }; h.AddChild(_map);
            int keep = _sideSc != null && GodotObject.IsInstanceValid(_sideSc) ? _sideSc.ScrollVertical : 0; var sc = _sideSc = new ScrollContainer { CustomMinimumSize = new(456, tall), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; h.AddChild(sc); Callable.From(() => sc.ScrollVertical = keep).CallDeferred();   /* the page fits the screen; only this list scrolls, and keeps its place as it refreshes */
            var side = new VBoxContainer { CustomMinimumSize = new(440, 0) }; side.AddThemeConstantOverride("separation", 5); sc.AddChild(side); var ship = W.Ships.FirstOrDefault(s => s.Owner == P.Id && !s.Destroyed);
            // what to look for
            var g = new GridContainer { Columns = 10 }; g.AddThemeConstantOverride("h_separation", 3); g.AddThemeConstantOverride("v_separation", 3); L(side, "Show prices for", Dim, 14); side.AddChild(g); var goods = W.Prices.Values.SelectMany(b => b.P.Keys).Concat(new[] { "ferrite", "cuprite", "rareearth" }).Distinct().OrderBy(x => Array.FindIndex(Items.List, i => i.Id == x)).ToList();
            foreach (var id in goods) { var k = id; var b = new Button { Icon = ItemArt.Icon(id), ExpandIcon = true, CustomMinimumSize = new(41, 41), TooltipText = Name(id), FocusMode = FocusModeEnum.None }; foreach (var st in new[] { "normal", "hover", "pressed" }) { var sb = new StyleBoxFlat { BgColor = new(id == Good ? "4a3512" : "12171a"), BorderColor = new(id == Good ? "f2a33a" : P.Tracked.Contains(id) ? "8a6428" : "12171a") }; sb.SetBorderWidthAll(id == Good || st == "hover" ? 2 : 1); sb.SetContentMarginAll(2); b.AddThemeStyleboxOverride(st, sb); } b.Pressed += () => { Good = Good == k ? "" : k; if (Good != "") Sel = ""; M.Snd.Play("click", 0.4f, 1, true); CallDeferred(nameof(Again)); }; g.AddChild(b); }
            side.AddChild(new HSeparator()); if (Good != "")
            {
                var r = Row(side); Icon(r, Good, 1, 56); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", -4); r.AddChild(v); L(v, Name(Good), Ink, 22); L(v, $"{Items.Get(Good).Bulk:0.#} bulk, usually {Items.Get(Good).Price} cr, you have {W.Have(P, Good)}", Dim, 14); B(r, P.Tracked.Contains(Good) ? "Untrack" : "Track", () => M.Send(new CItem("track", Good))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                var t = Row(side); L(t, "Station", Dim, 13, true); Num(t, "pays", 44, Dim, 13); Num(t, "asks", 44, Dim, 13); Num(t, "stock", 50, Dim, 13); Num(t, "heard", 74, Dim, 13); var bb = W.BestBuyer(Good); var bs = W.BestSeller(Good);
                foreach (var (id, b) in W.Prices.Where(p => p.Value.P.ContainsKey(Good)).OrderByDescending(p => p.Value.Bid(Good))) { var q = Row(side); var n = B(q, W.Site(id)!.Name, () => Pick(id)); n.SizeFlagsHorizontal = SizeFlags.ExpandFill; n.Alignment = HorizontalAlignment.Left; n.ClipText = true; bool st = b.Stock(Good) > 0; Num(q, $"{b.Bid(Good)}", 44, bb?.id == id ? Green : Ink); Num(q, st ? $"{b.Ask(Good)}" : "-", 44, bs?.id == id ? Green : Ink); Num(q, st ? $"{b.Stock(Good)}" : "none", 50, Dim); Num(q, Age(b), 74, Dim, 13); }
                if (bb is { } x && bs is { } y && x.price > y.price) { double per = Items.Get(Good).Bulk; int fit = Math.Min((int)((W.Mine(P)?.HoldMax ?? HullDef.Kestrel.Hold) / per), W.Prices[y.id].Stock(Good)); Para(side, $"Buying at {W.Site(y.id)!.Name} and selling at {W.Site(x.id)!.Name} makes {x.price - y.price} cr each, {(W.SiteNow[x.id].pos - W.SiteNow[y.id].pos).Length / StarSystem.AU:0.00} AU apart. They have {fit} that would fit an empty hold. Prices slide as you trade.", Ink, 14); }
                if (Good is "ferrite" or "cuprite" or "rareearth") { Head("Rock clusters", side); foreach (var s in W.Sys.Sites.Where(s => s.Def == "field")) { var q = Row(side); L(q, s.Name, Ink, 15, true); bool ch = W.Charted.Contains(s.Id); L(q, ch ? $"{W.Ores(s.Id).GetValueOrDefault(Good)} at the surface, {W.Ores(s.Id, true).GetValueOrDefault(Good)} below" : "not surveyed", ch ? Ink : Dim); } }
            }
            else if (Sel != "" && W.Targets().FirstOrDefault(t => t.id == Sel) is { id: not null } t)
            {
                var s = W.Site(Sel); L(side, t.name, Ink, 26); Para(side, (s?.Def == "station" ? $"{s.Type}, {s.Faction}. {string.Join(", ", s.Companies)}." : W.Sys.BodyAt(Sel) is { } bd ? $"{bd.Kind switch { BodyKind.Gas => "Gas giant", BodyKind.IceGiant => "Ice giant", var kk => kk.ToString() }}, {bd.R / 1000:#,0} km radius, {bd.TempK - 273:0} °C" : t.type) + "", Dim, 15); if (W.Sys.BodyAt(Sel) is { Kind: not BodyKind.Star } lb) Para(side, $"{Air.Describe(lb)}. {Air.Landing(lb, ship?.H ?? HullDef.Kestrel)}.{(lb.Landable ? $" {Air.Ground(lb)}." : "")}", lb.Landable && lb.SurfaceG <= (ship?.H ?? HullDef.Kestrel).Lifts ? Green : Dim, 14); if (ship != null) L(side, Far((W.PosOf(Sel) - ship.Pos).Length) + " from the ship", Ink, 16);
                var r = Row(side); B(r, ship?.Target == Sel ? "Course is set" : "Set course", () => Target(Sel), P.Seated && ship?.Target != Sel, 130); B(r, "Zoom to", () => _map!.Focus(W.PosOf(Sel), W.Sys.BodyAt(Sel) is { } zb ? zb.R * 12 : W.PlaceOf(Sel) is { } zp ? W.Sys.Bodies[zp.Body].R * 0.2 : (W.PosOf(Sel) - W.BodyNow[s!.Body]).Length * 1.5)); if (!P.Seated) L(r, "From the pilot seat", Dim, 13).SizeFlagsVertical = SizeFlags.ShrinkCenter; PingButton(Row(side), Sel);
                foreach (var c in P.Jobs.Where(a => a.To == Sel || a.Site == Sel)) Para(side, $"Contract: {c.Title}. {Cr(c.Pay)}, {(c.Expires - W.Now) / 3600:0} h left", Amber, 14);
                if (W.Sys.BodyAt(Sel) is { Landable: true } cb) { var on = W.Charted.Select(W.PlaceOf).Where(x => x != null && x.Body == cb.Id).ToList(); Head("Charted on the ground", side); if (on.Count == 0) Para(side, $"Nothing yet. Fly lower than {World.ScanHigh / 1000:0} km and the sensors chart what lies within {World.ScanReach / 1000:0} km.", Dim, 14); foreach (var x in on.OrderBy(x => ship == null ? 0 : (W.PosOf(x!.Id) - ship.Pos).Length)) { var q = Row(side); var n = B(q, x!.Name, () => Pick(x.Id)); n.Alignment = HorizontalAlignment.Left; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (ship != null) Num(q, Far((W.PosOf(x.Id) - ship.Pos).Length), 90, Dim, 14); } }
                if (W.PlaceOf(Sel) is { Kind: "crash" } pc) Para(side, $"On {W.Sys.Bodies[pc.Body].Name}. A ship that came down: plating, cable and machines to cut out, whatever her crew left, and her flight recorder{(W.Wrecks.FirstOrDefault(k => k.Id == Sel) is { RecorderTaken: true } ? ", already taken" : "")}.", Dim, 14); else if (W.PlaceOf(Sel) is { } pl) { L(side, $"On {W.Sys.Bodies[pl.Body].Name}. Ore in the open rock, for a hand drill or an extractor", Dim, 14); foreach (var (id, n) in W.Ores(Sel)) { var q = Row(side); Icon(q, id, 1, 36); L(q, Name(id), Ink, 15, true); L(q, $"{n} at the surface, {W.Ores(Sel, true).GetValueOrDefault(id)} below", n > 0 ? Ink : Dim); } }
                if (s?.Def == "field") { if (!W.Charted.Contains(Sel)) Para(side, "Not surveyed. Fly within 80 km and the sensors will count the ore.", Ink); else foreach (var (id, n) in W.Ores(Sel)) { var q = Row(side); Icon(q, id, 1, 36); L(q, Name(id), Ink, 15, true); L(q, $"{n} at the surface, {W.Ores(Sel, true).GetValueOrDefault(id)} below", n > 0 ? Ink : Dim); } }
                if (s?.Def == "station" && W.Prices.TryGetValue(Sel, out var b)) { var q0 = Row(side); L(q0, $"Price list, {Age(b)}", Amber, 16, true); Num(q0, "pays", 60, Dim, 13); Num(q0, "asks", 60, Dim, 13); Num(q0, "stock", 50, Dim, 13); foreach (var id in b.P.Keys.Where(x => Items.Get(x).Freight).OrderByDescending(x => b.Bid(x) / (double)Items.Get(x).Price)) { var q = Row(side); Icon(q, id, 1, 28); double rel = b.Bid(id) / (double)Items.Get(id).Price; L(q, Name(id), Ink, 14, true); Num(q, $"{b.Bid(id)}", 60, rel > 1.25 ? Green : rel < 0.75 ? Red : Ink, 14); Num(q, b.Stock(id) > 0 ? $"{b.Ask(id)}" : "-", 60, Ink, 14); Num(q, $"{b.Stock(id)}", 50, Dim, 14); } }
            }
            else
            {
                if (P.Tracked.Count > 0) { Head("Tracked goods", side); foreach (var id in P.Tracked) { var q = Row(side); Icon(q, id, 1, 36); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", -6); q.AddChild(v); int need = W.Needed(P, id); L(v, Name(id) + (need > 0 ? $"  {W.Have(P, id)}/{need}" : $"  x{W.Have(P, id)}"), Ink, 15); L(v, (W.BestSeller(id) is { } bs ? $"buy {bs.price} {W.Site(bs.id)!.Name}" : "none for sale") + (W.BestBuyer(id) is { } bb ? $", sell {bb.price} {W.Site(bb.id)!.Name}" : ""), Dim, 13); } }
                Head("Places", side); foreach (var x in W.Sys.Sites.OrderBy(x => ship == null ? 0 : (W.SiteNow[x.Id].pos - ship.Pos).Length)) { var q = Row(side); var n = B(q, x.Name, () => Pick(x.Id)); n.Icon = Art.Glyph(x.Def switch { "station" => Art.Stations[x.Type].icon, "wreck" => "wreck", "beacon" => "radio", "pod" => "crate", "cache" => "eye", _ => "rock" }); n.AddThemeConstantOverride("icon_max_width", 18); n.Alignment = HorizontalAlignment.Left; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (ship != null) Num(q, Far((W.SiteNow[x.Id].pos - ship.Pos).Length), 90, Dim, 14); }
                if (ship != null) { Head("Ship log", side); foreach (var l in ship.Log.AsEnumerable().Reverse().Take(5)) Para(side, l, Dim, 13); }
            }
            Done(); if (InStation) B((Container)_foot, "Deck plan", Plan); B((Container)_foot, "Whole system", () => _map!.Whole()); B((Container)_foot, "Star chart", Stars); Keys_("Prices are what each station last broadcast. They go out on the hour, if the ship's radio has power");
        }, () => Sel + "|" + Good + string.Join(",", P.Tracked) + P.Jobs.Count + string.Join(",", W.Prices.Select(p => (int)(p.Value.At / 60))) + W.Mine(P)?.Target + (int)(W.Now / 60));
    }
    void Again() => Refill();
}
