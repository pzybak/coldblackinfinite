using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The system and its planets at true scale: every planet, moon, station, ship and place sits where it really is, at its real distance from what it orbits, at every zoom. Only the markers and their names keep one size on screen, and the names make room for each other with leader lines.
/// From far out it is seen from above the ecliptic; closing on a world the view swings down to look at its globe from the side, and dragging turns it. The view's middle follows whatever is nearest it, so a planet does not slide off the screen as it orbits.
/// The globes are drawn by <see cref="MapGlobe"/>, the markers and names by <see cref="MapMarks"/> over them.</summary>
public partial class MapView : Control
{
    public Ui U = null!; World W => U.M.W!; Player P => U.M.P; StarSystem Sys => W.Sys;
    /// <summary>What the view's middle follows (a body's ref, a site's id, or "" for the star), how far from it the middle is, and metres a pixel.</summary>
    public static string Follow = ""; public static D3 Off; public static double Mpp = 1e9;
    /// <summary>Which way the globe is seen from: the turn about the poles' axis, and the height above the ecliptic (radians) when close to a world.</summary>
    public static double Yaw, Tilt = 0.32;
    /// <summary>Where the view is heading after a jump between levels: the metres a pixel it eases to.</summary>
    static double _goMpp; static World? _for; static string _forSys = "";
    public const double MinMpp = 25;
    // this frame's camera: the middle, the screen's right and up, the way it looks, and how far down it looks (pi/2 is straight down)
    internal D3 C, R, Up_, F; internal double Look; internal Vector2 Mid;
    MapGlobe[] _globes = Array.Empty<MapGlobe>(); internal MapMarks Marks = null!;
    bool _drag; Vector2 _press, _last; double _since; bool _dirty = true;
    static readonly Dictionary<int, D3[]> Orbits = new(); Vector2[] _pts = new Vector2[129], _dash = new Vector2[2800];   /* kept between frames: a new array a path a frame fed the collector */

    public override void _Ready()
    {
        ClipContents = true; MouseFilter = MouseFilterEnum.Stop; FocusMode = FocusModeEnum.Click;
        _globes = Enumerable.Range(0, 6).Select(_ => new MapGlobe { Visible = false, MouseFilter = MouseFilterEnum.Ignore }).ToArray(); foreach (var g in _globes) AddChild(g);
        Marks = new MapMarks { V = this, MouseFilter = MouseFilterEnum.Ignore }; AddChild(Marks); Marks.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
    }
    /// <summary>The middle of the part of the screen the map shows, left of the details panel.</summary>
    internal Vector2 Centre => new((Size.X - MapScreen.Side) / 2, Size.Y / 2);
    /// <summary>The system's extent: the widest planet orbit.</summary>
    double Outer => Sys.Bodies.Where(b => b.Parent == 0).Select(b => b.Sma * (1 + b.Ecc)).DefaultIfEmpty(StarSystem.AU).Max();
    /// <summary>Metres a pixel that fits the whole system on screen.</summary>
    public double Whole => Outer * 1.08 / (Math.Min(Size.X - MapScreen.Side, Size.Y) * 0.47);
    public double MaxMpp => Whole * 1.6;

    // ---- where things are
    /// <summary>A thing's place now, by id: a body's ref, a site, a ground place, or "" for the star.</summary>
    public D3 PosOf(string id) => id == "" ? W.BodyNow[0] : id == "ship" ? (Ship_()?.Pos ?? D3.Zero) : W.PosOf(id);
    internal Ship? Ship_() => W.RoomOf(P).ship ?? W.Mine(P);
    /// <summary>The body the view is closing on: what it follows, or what that orbits.</summary>
    public Body? Focus { get { if (Sys.BodyAt(Follow) is { Kind: not BodyKind.Star } b) return b; if (W.Site(Follow) is { Body: > 0 } s) return Sys.Bodies[s.Body]; if (W.PlaceOf(Follow) is { } pl) return Sys.Bodies[pl.Body]; return null; } }
    /// <summary>How far the view has come down from above the ecliptic toward the side of the globe it is closing on: 0 far out, 1 at the globe.</summary>
    public double Near_ { get { if (Focus is not { } b) return 0; double k = b.R / Mpp; return Math.Clamp(Math.Log(k / 15) / Math.Log(10), 0, 1) is var t ? t * t * (3 - 2 * t) : 0; } }
    /// <summary>The level this view counts as: a moon (5) when the view is on one and its globe is large, else the planet (2), or the system (3).</summary>
    public int Level => Focus is { Parent: > 0 } m && m.R / Mpp > 20 ? 5 : Focus is { } b && (b.R / Mpp > 40 || Mpp * Math.Min(Size.X - MapScreen.Side, Size.Y) < Span(b) * 3) ? 2 : 3;
    /// <summary>How far a planet's own system reaches from it: its moons and the stations round it (for a moon, its planet's), or ten of its radii if it has none.</summary>
    double Span(Body b) { var p = b.Parent > 0 ? Sys.Bodies[b.Parent] : b; double far = p.R * 1.25; foreach (var m in Sys.Bodies) if (m.Parent == p.Id) far = Math.Max(far, (W.BodyNow[m.Id] - W.BodyNow[p.Id]).Length + m.R); foreach (var x in Sys.Sites) if (x.Body == p.Id && x.Ground == "") far = Math.Max(far, (W.SiteNow[x.Id].pos - W.BodyNow[p.Id]).Length); return far; }
    /// <summary>The world in view, or else the one nearest the ship.</summary>
    Body? Here => Focus ?? (Ship_() is { } s ? Nearest(s.Pos) : null);
    /// <summary>The planet the level bar names: the one in view or nearest the ship, or the planet of the moon that is.</summary>
    public Body? Planet => Here is { Parent: > 0 } m ? Sys.Bodies[m.Parent] : Here;
    /// <summary>The moon the level bar's MOON names: the one in view, else the one the ship is by; null when neither is a moon, and the bar has no MOON then.</summary>
    public Body? Moon => Focus is { Parent: > 0 } f ? f : Focus is null or { Parent: 0 } && Ship_() is { } s && Nearest(s.Pos) is { Parent: > 0 } n && (Focus == null || Focus.Id == n.Parent) ? n : null;
    /// <summary>The moon level: its globe filling most of the view, centred on it, its ground places marked, turned by dragging.</summary>
    public void Moon_(Body m) => Planet_(m);
    internal Body? Nearest(D3 p) { Body? best = null; double d = double.MaxValue; foreach (var b in Sys.Bodies) if (b.Kind != BodyKind.Star && (W.BodyNow[b.Id] - p).Length - b.R is var l && l < d && l < Math.Max(b.R * 60, b.Parent == 0 ? 0.08 * StarSystem.AU : 0)) { d = l; best = b; } return best; }

    // ---- the camera
    void Basis()
    {
        Look = Math.PI / 2 + (Tilt - Math.PI / 2) * Near_; double cy = Math.Cos(Yaw), sy = Math.Sin(Yaw), cl = Math.Cos(Look), sl = Math.Sin(Look);
        var flat = new D3(-sy, 0, -cy); R = new D3(cy, 0, -sy); F = flat * cl - D3.Up * sl; Up_ = flat * sl + D3.Up * cl; C = PosOf(Follow) + Off; Mid = Centre;
    }
    /// <summary>Where a point in space falls on the screen.</summary>
    public Vector2 Scr(D3 p) { var d = p - C; return new((float)Math.Clamp(Mid.X + d.Dot(R) / Mpp, -1e6, 1e6), (float)Math.Clamp(Mid.Y - d.Dot(Up_) / Mpp, -1e6, 1e6)); }
    /// <summary>Whether a point is hidden behind a globe from here.</summary>
    internal bool Behind(D3 p, int body)
    {
        var b = Sys.Bodies[body]; var c = W.BodyNow[body]; var d = p - c; double z = d.Dot(F); if (z <= 0) return false; double x = d.Dot(R), y = d.Dot(Up_); return x * x + y * y < b.R * b.R * 0.995;
    }
    /// <summary>Fits the whole system.</summary>
    public void Fit() { Follow = ""; Off = D3.Zero; Mpp = _goMpp = Whole; _for = W; _forSys = W.SysHere; Orbits.Clear(); }
    /// <summary>Eases the view to follow a thing at a scale, from where it is now.</summary>
    public void Go(string follow, double mpp) { var c = C; Follow = follow; Off = c - PosOf(follow); _goMpp = Math.Clamp(mpp, MinMpp, MaxMpp); _dirty = true; }
    /// <summary>The planet level for a body: its globe filling most of the view.</summary>
    public void Planet_(Body b) => Go(Sys.Ref(b), b.R / (Math.Min(Size.X - MapScreen.Side, Size.Y) * 0.4));
    /// <summary>The system level: the whole system, or, from a planet, the planet among its moons and stations.</summary>
    public void System_() => Go("", Whole);
    /// <summary>Opens on what is round the player: the globe they are on or near, else the system.</summary>
    public void Start(int level)
    {
        if (_for != W || _forSys != W.SysHere) Fit(); Basis();
        if (level == 5 && Moon is { } moon) { Follow = Sys.Ref(moon); Off = D3.Zero; Mpp = _goMpp = moon.R / (Math.Min(Size.X - MapScreen.Side, Size.Y) * 0.4); }
        else if (level == 2 && (Planet ?? Sys.Bodies.FirstOrDefault(b => b.Parent == 0)) is { } b) { Follow = Sys.Ref(b); Off = D3.Zero; Mpp = _goMpp = b.R / (Math.Min(Size.X - MapScreen.Side, Size.Y) * 0.4); }
        else if (level == 3 && Mpp < Whole / 20) { var near = Ship_() is { } s ? Nearest(s.Pos) : null; if (near != null) { Follow = Sys.Ref(near); Off = D3.Zero; Mpp = _goMpp = Math.Max(near.R / 20, Mpp); } }
        Basis(); _dirty = true;
    }

    public override void _Process(double d)
    {
        long t0 = MapCost.Start(); if (U.M.W == null || Size.X < 10) return; if (_for != W || _forSys != W.SysHere) Fit(); _since += d; float k = 1 - Mathf.Exp(-(float)U.M.Real * 9);
        if (_goMpp > 0 && Math.Abs(Math.Log(Mpp / _goMpp)) > 1e-3) { Mpp = Math.Exp(Math.Log(Mpp) + (Math.Log(_goMpp) - Math.Log(Mpp)) * k); _dirty = true; }
        if (Focus != null && Near_ > 0.05 && Off.Length > 1e-3 && !_drag) { Off *= 1 - k * Near_; _dirty = true; }   /* close to a world, it comes to the middle */
        if (_dirty || _since > 0.05) { _since = 0; _dirty = false; Basis(); Place(); QueueRedraw(); Marks.QueueRedraw(); }
        MapCost.Add(t0);
    }

    public override void _GuiInput(InputEvent e) { long t0 = MapCost.Start(); Take(e); MapCost.Add(t0); }
    void Take(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } w && w.ButtonIndex is MouseButton.WheelUp or MouseButton.WheelDown) { Wheel(w.ButtonIndex == MouseButton.WheelUp, w.Position); AcceptEvent(); return; }
        if (e is InputEventMouseButton b)
        {
            if (b.ButtonIndex == MouseButton.Left) { if (b.Pressed) { _drag = true; _press = _last = b.Position; if (b.DoubleClick && Marks.Hit(b.Position) is { Length: > 0 } t) U.MapCourse(t); } else { _drag = false; if ((b.Position - _press).Length() < 5) U.MapPick(Marks.Hit(b.Position)); } }
            if (b.ButtonIndex == MouseButton.Right && b.Pressed && Marks.Hit(b.Position) is { Length: > 0 } m) U.MapWaypoint(m);
            AcceptEvent(); return;
        }
        if (e is InputEventMouseMotion mm) { var h = Marks.Hit(mm.Position); if (h != Marks.Hover) { Marks.Hover = h; _dirty = true; } if (_drag && (mm.Position - _press).Length() > 4) { Drag(mm.Position - _last); } _last = mm.Position; }
    }
    /// <summary>Turns the globe when close to one, pans otherwise.</summary>
    public void Drag(Vector2 d)
    {
        double n = Near_; if (n > 0.5) { Yaw -= d.X * 0.006; Tilt = Math.Clamp(Tilt + d.Y * 0.006, -1.45, 1.45); }
        else { Off -= R * (d.X * Mpp) - Up_ * (d.Y * Mpp); Reanchor(); }
        _dirty = true;
    }
    /// <summary>Zooms about a point of the screen; past either end it hands over to the next level.</summary>
    public void Wheel(bool @in, Vector2 at)
    {
        double k = @in ? 1 / 1.25 : 1.25, n = Math.Clamp((_goMpp > 0 ? _goMpp : Mpp) * k, MinMpp, MaxMpp);
        if (!@in && Mpp >= MaxMpp * 0.97) { U.MapLevel(4); return; }
        if (@in && Mpp <= MinMpp * 1.05 && U.StationHere() is { } st && (W.SiteNow[st.Id].pos - C).Length < 60 * Mpp) { U.MapLevel(1); return; }
        if (Near_ < 0.5) { var m = at - Mid; var before = C + R * (m.X * Mpp) - Up_ * (m.Y * Mpp); var after = C + R * (m.X * n) - Up_ * (m.Y * n); Off += before - after; }
        Mpp = _goMpp = n; Basis(); Reanchor(); _dirty = true;
    }
    /// <summary>Has the view follow whatever is nearest its middle (a moon before its planet, a station close in), so it keeps up as they orbit.</summary>
    void Reanchor()
    {
        var c = PosOf(Follow) + Off; string best = ""; double bd = double.MaxValue;
        foreach (var b in Sys.Bodies) if (b.Kind != BodyKind.Star && (W.BodyNow[b.Id] - c).Length is var l && l < Math.Max(b.R * 4, 30 * Mpp) && l < bd) { bd = l; best = Sys.Ref(b); }
        if (Mpp < 400) foreach (var s in Sys.Sites) if (s.Ground == "" && (W.SiteNow[s.Id].pos - c).Length is var l && l < 30 * Mpp && l < bd) { bd = l; best = s.Id; }
        if (best != Follow) { Follow = best; Off = c - PosOf(best); }
    }

    // ---- drawing: the sky, the orbits, the globes; the markers go on top in MapMarks
    static Texture2D? _bg, _glow; MultiMesh? _sky; (ulong, Vector2) _skyFor; static Texture2D? _disc;
    static Texture2D Radial(Color[] cols, float[] at, int size = 128) => new GradientTexture2D { Gradient = new Gradient { Colors = cols, Offsets = at }, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = size, Height = size };
    /// <summary>The faint stars behind, from the system's seed: one multimesh, drawn in one call.</summary>
    void Backdrop(ulong seed)
    {
        _bg ??= new GradientTexture2D { Gradient = new Gradient { Colors = new[] { new Color("0a1018"), new Color("030508") }, Offsets = new[] { 0f, 1f } }, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.3f, 0.5f), FillTo = new(1.05f, 0.5f), Width = 256, Height = 144 };
        DrawTextureRect(_bg, new Rect2(Vector2.Zero, Size), false);
        if (_sky == null || _skyFor != (seed, Size))
        {
            if (_disc == null) { var im = Image.CreateEmpty(16, 16, false, Image.Format.Rgba8); for (int y = 0; y < 16; y++) for (int x = 0; x < 16; x++) { float d = new Vector2(x - 7.5f, y - 7.5f).Length(); im.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp(8 - d, 0, 1))); } _disc = ImageTexture.CreateFromImage(im); }
            _sky ??= new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = 300 }; _skyFor = (seed, Size);
            for (int i = 0; i < 300; i++) { var h = Rng.Hash(seed, (ulong)i); float r = (h >> 44) % 10 < 9 ? 0.5f + (h >> 40) % 7 / 10f : 1 + (h >> 36) % 8 / 10f; _sky.SetInstanceTransform2D(i, new Transform2D(0, new Vector2(r * 2.2f, r * 2.2f), 0, new Vector2(h % 10007 / 10007f * Size.X, (h >> 20) % 10007 / 10007f * Size.Y))); _sky.SetInstanceColor(i, new Color(0.81f, 0.85f, 0.9f, 0.12f + (h >> 50) % 10 / 22f)); }
        }
        DrawMultimesh(_sky, _disc);
    }
    public override void _Draw() { long t0 = MapCost.Start(); if (U.M.W != null && _for == W) Paint(); MapCost.Add(t0); MapCost.Drawn(MapCost.Of(C.X, C.Z, Mpp, U.Sel)); }
    void Paint()
    {
        long pt = MapCost.Start(); Backdrop(Sys.Seed); pt = MapCost.Part("background", pt);
        var box = new Rect2(-200, -200, Size.X + 400, Size.Y + 400); var sel = U.Sel; var foc = Focus; double near = Near_;
        foreach (var b in Sys.Bodies) if (b.Parent >= 0)
        {
            var pc = W.BodyNow[b.Parent]; double rs = b.Sma / Mpp; if (rs < 5 || rs > 3e5) continue; if (near > 0.6 && foc != null && b.Id == foc.Id && b.Parent == 0) continue;   /* the world's own path round the star cuts through its globe close in */
            var q = Scr(pc); if (q.X + rs < -10 || q.X - rs > Size.X + 10 || q.Y + rs < -10 && near < 0.1 || q.Y - rs > Size.Y + 10 && near < 0.1) continue;
            if (!Orbits.TryGetValue(b.Id, out var o)) { double per = Math.Tau * Math.Sqrt(b.Sma * b.Sma * b.Sma / Sys.Bodies[b.Parent].Mu); o = new D3[129]; for (int i = 0; i <= 128; i++) { double t = W.Now + per * i / 128; o[i] = Sys.BodyPos(b.Id, t) - Sys.BodyPos(b.Parent, t); } Orbits[b.Id] = o; }
            if (_pts.Length < o.Length) _pts = new Vector2[o.Length]; var pts = _pts; for (int i = 0; i < o.Length; i++) pts[i] = Scr(pc + o[i]); bool lit = Sys.Ref(b) == sel || foc?.Id == b.Id && near < 0.3;
            DrawPolyline(pts.AsSpan(0, o.Length), lit ? new Color(MapLook.Amber, 0.75f) : MapLook.Orbit, 1, true);
        }
        // stations' and moons' rings round a world close in: dotted, as the mockup draws them
        if (foc != null) foreach (var s in Sys.Sites) if (s.Body == foc.Id && s.Ground == "" && W.SiteNow.TryGetValue(s.Id, out var sv))
        {
            var rel = sv.pos - W.BodyNow[foc.Id]; double rs = rel.Length / Mpp; if (rs < 8 || rs > 2e5) continue; var n = rel.Cross(sv.vel - Sys.BodyVel(foc.Id, W.Now)).Norm(); if (!n.Finite || n.Length < 0.5) n = D3.Up; var e1 = rel.Norm(); var e2 = n.Cross(e1);
            int nd = Math.Clamp((int)(rs * Math.Tau / 7), 48, 1400); if (_dash.Length < nd * 2) _dash = new Vector2[2800]; var dash = _dash; for (int i = 0; i < nd; i++) { double a0 = Math.Tau * i / nd, a1 = a0 + Math.Tau / nd * 0.45; dash[i * 2] = Scr(W.BodyNow[foc.Id] + (e1 * Math.Cos(a0) + e2 * Math.Sin(a0)) * rel.Length); dash[i * 2 + 1] = Scr(W.BodyNow[foc.Id] + (e1 * Math.Cos(a1) + e2 * Math.Sin(a1)) * rel.Length); }
            DrawMultiline(dash.AsSpan(0, nd * 2), s.Id == sel ? new Color(MapLook.Amber, 0.6f) : MapLook.Moon, 1);
        }
        pt = MapCost.Part("orbits", pt);
        // the star's glow, then the globes big enough to show
        var sq = Scr(W.BodyNow[0]); float sr = (float)(Sys.Bodies[0].R / Mpp); _glow ??= Radial(new[] { new Color("fff6e0"), new Color("ffd58a"), new Color(1, 0.67f, 0.27f, 0.22f), new Color(1, 0.59f, 0.2f, 0) }, new[] { 0f, 0.25f, 0.6f, 1f });
        if (box.HasPoint(sq) || sr > 50) { float g = Math.Max(sr * 2.6f, 34); var col = StarMapView.Col(W.StarOf(W.SysHere).Kind).Lerp(Colors.White, 0.5f); DrawTextureRect(_glow, new Rect2(sq - new Vector2(g, g), new Vector2(g, g) * 2), false, col); if (sr > 1) DrawCircle(sq, sr, new Color("fff6e0"), true, -1, true); }
        int gi = 0; foreach (var b in Sys.Bodies.Where(b => b.Kind != BodyKind.Star).OrderByDescending(b => b.R / Mpp))
        {
            float r = (float)(b.R / Mpp); if (r < 2.5f || gi >= _globes.Length) break; var q = Scr(W.BodyNow[b.Id]); if (q.X < -r || q.Y < -r || q.X > Size.X + r || q.Y > Size.Y + r) continue;
            _globes[gi++].Show(this, b, q, r);
        }
        for (; gi < _globes.Length; gi++) _globes[gi].Visible = false;
        pt = MapCost.Part("bodies", pt);
    }
    /// <summary>Works out the markers and their names for this frame (in <see cref="MapMarks"/>).</summary>
    void Place() { long t0 = MapCost.Start(); Marks.Gather(); MapCost.Part("places", t0); }
}
