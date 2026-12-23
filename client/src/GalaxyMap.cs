using Godot; using ColdBlack.Sim; using System.Threading.Tasks;
namespace ColdBlack.Client;

/// <summary>The star chart seen from above the galactic plane, from the whole disc down to a few light years.
/// It shows a cube of space: the stars within half the view's width above and below the chart's plane (the plane of the system you are in, until moved). Where there are too many stars to draw one by one, it draws their true density from the galaxy's own generator as a glow (filtered, never averaged flat); zooming in, the stars themselves come in by their rank in each cube as the glow gives way, until every star is drawn at about a hundred light years across. Faction space is shaded, borders lit.
/// The heavy part (glow, territory and which stars to draw) is worked out on a worker thread whenever the view moves; meanwhile the last one is drawn where it belongs.</summary>
public partial class StarMapView : Control
{
    public Ui U = null!; World W => U.M.W!; Galaxy G => W.Stars;
    static readonly Color Ink = new("e9e1cf"), Dim = new(0.91f, 0.88f, 0.81f, 0.55f), Amber = new("ffae3d"), Cyan = new("6fdcf0"), Violet = new("a79bff"), Green = new("7fd09a");
    /// <summary>The most stars drawn one by one; where a view would hold more, the first ones of each cube are drawn and the glow holds the rest.</summary>
    public const int Budget = 7000;
    /// <summary>Views wider than this (light years) draw no single stars; below <see cref="StarsFull"/> the stars are at full share.</summary>
    public const double StarsFrom = 420, StarsFull = 260, TerritoryTo = 3000;
    const int GlowW = 256;
    /// <summary>Stars per square light year that make the glow about half as bright as it gets: about a column through the disc at home.</summary>
    const double GlowAt = 5;

    /// <summary>What a worker made for one view: the glow and territory images over a rectangle of the chart, and the stars to draw with how much of each.</summary>
    sealed class Frame { public double X0, Z0, X1, Z1, Ly, Y; public Image? Glow, Terr; public ImageTexture? GlowT, TerrT; public readonly List<(Star s, float a)> Dots = new(); public float[] R0 = Array.Empty<float>(); public Color[] C = Array.Empty<Color>(); public double Share; public int Cells; }
    static Frame? _have; static Task<Frame>? _job; static (double x, double y, double z, double ly, Vector2 size) _asked; bool _dirty = true; double _since; Vector2 _down; bool _drag, _moved; string _hover = "";
    readonly List<(Star s, Vector2 at)> _hits = new(); MultiMesh? _mm; float[] _buf = Array.Empty<float>(); readonly List<int> _shown = new(); static Texture2D? _dot; RouteLines? _lines;
    /// <summary>A star's dot: a hard core in a soft glow, a quarter of the quad across.</summary>
    static Texture2D Dot() { var g = new Gradient(); g.Offsets = new[] { 0f, 0.22f, 0.3f, 1f }; g.Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.18f), new Color(1, 1, 1, 0) }; return new GradientTexture2D { Gradient = g, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 64, Height = 64 }; }

    public override void _Ready() { ClipContents = true; FocusMode = FocusModeEnum.Click; }
    double Px => Math.Min(Size.X, Size.Y) / U.MapLy;
    Vector2 Scr(D3 ly) => Size / 2 + new Vector2((float)((ly.X - U.MapAt.X) * Px), (float)((ly.Z - U.MapAt.Z) * Px));
    D3 At(Vector2 p) => new(U.MapAt.X + (p.X - Size.X / 2) / Px, U.MapAt.Y, U.MapAt.Z + (p.Y - Size.Y / 2) / Px);

    public override void _Process(double d) { long t0 = MapCost.Start(); Process(d); MapCost.Add(t0); }
    void Process(double d)
    {
        if (U.M.W == null || Size.X < 10) return; _since += d;
        var want = (U.MapAt.X, U.MapAt.Y, U.MapAt.Z, U.MapLy, Size);
        if (_job is { IsCompleted: true } j) { long t0 = MapCost.Start(); _job = null; if (j.IsCompletedSuccessfully) { var f = j.Result; if (f.Glow != null) f.GlowT = ImageTexture.CreateFromImage(f.Glow); if (f.Terr != null) f.TerrT = ImageTexture.CreateFromImage(f.Terr); _have = f; _dirty = true; } MapCost.Part("glow textures", t0); }
        if (_job == null && want != _asked) { _asked = want; var g = G; double x = want.X, y = want.Y, z = want.Z, ly = want.MapLy; var size = Size; _job = Task.Run(() => Make(g, x, y, z, ly, size)); }
        if (_dirty || _since > 0.25) { _dirty = false; _since = 0; QueueRedraw(); }
    }

    static readonly (int, int)[] Sides = { (1, 0), (-1, 0), (0, 1), (0, -1) };
    /// <summary>The worker: glow, territory and stars for a view, over a rectangle a little wider than it, so panning shows something at once.</summary>
    static Frame Make(Galaxy g, double cx, double cy, double cz, double ly, Vector2 size)
    {
        double px = Math.Min(size.X, size.Y) / ly, hw = size.X / px / 2 * 1.3, hh = size.Y / px / 2 * 1.3, half = Math.Min(ly / 2, 2600);
        var f = new Frame { X0 = cx - hw, X1 = cx + hw, Z0 = cz - hh, Z1 = cz + hh, Ly = ly, Y = cy };
        // which stars: every cube in view (and the slab), the first share of each
        if (ly <= StarsFrom)
        {
            double vw = size.X / px / 2 + 2, vh = size.Y / px / 2 + 2; var (x0, y0, z0) = Galaxy.CellOf(new D3(cx - vw, cy - half, cz - vh)); var (x1, y1, z1) = Galaxy.CellOf(new D3(cx + vw, cy + half, cz + vh));
            y0 = Math.Max(y0, -Galaxy.YCells); y1 = Math.Min(y1, Galaxy.YCells - 1); var cells = new List<(int, int, int, int)>(); long all = 0;
            for (int x = x0; x <= x1; x++) for (int z = z0; z <= z1; z++) for (int y = y0; y <= y1; y++) { int n = g.CountIn(x, y, z); if (n > 0) { cells.Add((x, y, z, n)); all += n; } }
            double ramp = Math.Clamp((StarsFrom - ly) / (StarsFrom - StarsFull), 0, 1); f.Share = Math.Min(1, Budget / Math.Max(1.0, all)) * ramp * ramp * (3 - 2 * ramp); f.Cells = cells.Count;
            foreach (var (x, y, z, n) in cells)
            {
                if (f.Share >= 0.999) { foreach (var s in g.InCell(x, y, z)) if (Math.Abs(s.Ly.Y - cy) <= half) f.Dots.Add((s, 1)); continue; }
                double m = f.Share * n; for (int k = 0; k < m; k++) if (g.Make(x, y, z, k) is { } s && Math.Abs(s.Ly.Y - cy) <= half) f.Dots.Add((s, (float)Math.Clamp(m - k, 0, 1)));
            }
        }
        f.R0 = new float[f.Dots.Count]; f.C = new Color[f.Dots.Count]; for (int i = 0; i < f.Dots.Count; i++) { var (s, a) = f.Dots[i]; f.R0[i] = 1.1f + 0.45f * (float)Math.Log10(Math.Max(s.Kind.Lum, 1e-4)); f.C[i] = new Color(Col(s.Kind), a); }   /* each dot's size before the zoom's boost, and colour: worked out here, not every frame */
        // the glow: stars per square light year through the slab, on a log scale, less the share drawn one by one
        int gw = GlowW, gh = Math.Max(8, (int)(GlowW * hh / hw)); var img = Image.CreateEmpty(gw, gh, false, Image.Format.Rgbaf); int steps = (int)Math.Clamp(Math.Ceiling(2 * Math.Min(half, 2500) / 150), 4, 28); float left = (float)(1 - f.Share);
        var own = ly <= TerritoryTo ? new string[gw, gh] : null; var cont = ly <= TerritoryTo ? new bool[gw, gh] : null;
        for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++)
        {
            double x = f.X0 + (i + 0.5) / gw * (f.X1 - f.X0), z = f.Z0 + (j + 0.5) / gh * (f.Z1 - f.Z0); double sig = g.Column(x, z, cy, half, steps);
            float v = (float)(1 - Math.Exp(-Math.Pow(sig / GlowAt, 0.8))) * 0.75f * left;   /* soft to saturation: arms and gaps still show at the whole disc's scale */
            g.Shape(new D3(x, g.Centre.Y, z), out double arm, out double core); var c = new Color(1f, 0.86f, 0.70f).Lerp(new Color(0.70f, 0.82f, 1f), (float)arm * 0.6f).Lerp(new Color(1f, 0.78f, 0.45f), (float)core);
            img.SetPixel(i, j, new Color(c.R * v, c.G * v, c.B * v, 1));
            if (own != null) { var cl = g.ClaimAt(new D3(x, cy, z)); own[i, j] = cl.Owner; cont![i, j] = cl.Contested; }
        }
        f.Glow = img;
        if (own != null)
        {
            var t = Image.CreateEmpty(gw, gh, false, Image.Format.Rgba8);
            for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++)
            {
                var o = own[i, j]; if (o == "") { t.SetPixel(i, j, new Color(0, 0, 0, 0)); continue; } bool edge = false; foreach (var (di, dj) in Sides) { int a = i + di, b = j + dj; if (a >= 0 && b >= 0 && a < gw && b < gh && own[a, b] != o) edge = true; }
                var c = Hex(Civ.Of(o).Colour); float al = o == Claim.Drift ? 0.05f : cont![i, j] ? 0.11f : 0.075f; if (edge) al = 0.42f; t.SetPixel(i, j, new Color(c, al));
            }
            f.Terr = t;
        }
        return f;
    }
    static Color Hex(uint c) => new(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f);
    public static Color Col(StarKind k) => Hex(k.Colour);
    public static Texture2D Pin => _dot ??= Dot();

    public override void _GuiInput(InputEvent e) { long t0 = MapCost.Start(); Take(e); MapCost.Add(t0); }
    void Take(InputEvent e)
    {
        if (e is InputEventMouseButton { Pressed: true } w && (w.ButtonIndex == MouseButton.WheelUp || w.ButtonIndex == MouseButton.WheelDown))
        {
            bool up = w.ButtonIndex == MouseButton.WheelUp;
            if (w.ShiftPressed) U.MapAt += new D3(0, (up ? 1 : -1) * Math.Max(5, U.MapLy / 8), 0);
            else { var at = At(w.Position); U.MapLy = Math.Clamp(U.MapLy * (up ? 1 / 1.25 : 1.25), 6, 140000); var now = At(w.Position); U.MapAt += new D3(at.X - now.X, 0, at.Z - now.Z); }
            _dirty = true; AcceptEvent(); return;
        }
        if (e is InputEventMouseButton b)
        {
            if (b.Pressed) { _down = b.Position; _drag = true; _moved = false; if (b.ButtonIndex == MouseButton.Left && b.DoubleClick && Near(b.Position) is var id && id != "") { U.Course(id); _drag = false; } }
            else { if (_drag && !_moved && b.ButtonIndex == MouseButton.Left && Near(b.Position) is var id && id != "") U.PickStar(id); _drag = false; }
            AcceptEvent(); return;
        }
        if (e is InputEventMouseMotion m)
        {
            if (_drag && (m.Position - _down).Length() > 4) _moved = true; if (_drag && _moved) { var d = m.Relative / (float)Px; U.MapAt -= new D3(d.X, 0, d.Y); _dirty = true; }
            var h = Near(m.Position); if (h != _hover) { _hover = h; _dirty = true; }
        }
    }
    string Near(Vector2 p) { string b = ""; float d = 14; foreach (var (s, q) in _hits) if ((q - p).Length() is var l && l < d) { d = l; b = s.Id; } return b; }
    void T(Font f, string s, float x, float y, int z, Color c, int a = -1) { float w = Pen.Len(f, s, z); if (a > 0) x -= w; if (a == 0) x -= w / 2; DrawString(f, new(x + 1, y + 1), s, HorizontalAlignment.Left, -1, z, new Color(0, 0, 0, 0.85f)); DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, z, c); }

    public override void _Draw() { long t0 = MapCost.Start(); Paint(); MapCost.Add(t0); if (U.M.W != null) MapCost.Drawn(MapCost.Of(U.MapAt.X, U.MapAt.Z, U.MapLy, U.StarSel)); }
    void Paint()
    {
        if (U.M.W == null) return; DrawRect(new(Vector2.Zero, Size), new("05070a")); var here = W.StarOf(W.SysHere); var ship = W.Mine(U.M.P); double mass = ship == null ? HullDef.Kestrel.Mass : JumpDrive.Mass(ship), range = ship == null ? JumpDrive.Range(mass) : JumpDrive.Range(ship), px = Px; _hits.Clear();
        var f = _have; double half = Math.Min(U.MapLy / 2, 2600); long pt = MapCost.Start();
        if (f != null)
        {
            var r = new Rect2(Scr(new D3(f.X0, 0, f.Z0)), Scr(new D3(f.X1, 0, f.Z1)) - Scr(new D3(f.X0, 0, f.Z0)));
            if (f.GlowT != null) DrawTextureRect(f.GlowT, r, false); if (f.TerrT != null) DrawTextureRect(f.TerrT, r, false, new Color(1, 1, 1, 1));
        }
        pt = MapCost.Part("glow", pt);
        // the stars, one by one
        var been = new HashSet<string>(ship?.Been ?? new()) { StarSystem.Home, W.SysHere }; var known = W.Prices.Keys.Select(StarSystem.SystemOf).Where(k => k != "").ToHashSet(); var sel = U.StarSel != "" ? U.StarSel : ship?.JumpDest ?? "";
        float boost = (float)Math.Clamp(Math.Log2(px / 8), 0, 2.5); bool names = px >= 22, near = px >= 34;
        if (f != null)   /* one buffer for every dot on screen, handed over in one call */
        {
            _mm ??= new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, Mesh = new QuadMesh { Size = Vector2.One } }; _dot ??= Dot(); if (_mm.InstanceCount < f.Dots.Count) { _mm.InstanceCount = f.Dots.Count + 512; _buf = new float[_mm.InstanceCount * 12]; }
            int n = 0; _shown.Clear(); double mx = Size.X / 2 - U.MapAt.X * px, mz = Size.Y / 2 - U.MapAt.Z * px; float w0 = Size.X + 20, h0 = Size.Y + 20;
            for (int i = 0; i < f.Dots.Count; i++)
            {
                var ly = f.Dots[i].s.Ly; float qx = (float)(mx + ly.X * px), qy = (float)(mz + ly.Z * px); if (qx < -20 || qy < -20 || qx > w0 || qy > h0) continue; _shown.Add(i);
                float d = Mathf.Clamp(f.R0[i] + boost, 0.9f, 7) * 4.4f; var c = f.C[i]; int o = n++ * 12; _buf[o] = d; _buf[o + 1] = 0; _buf[o + 2] = 0; _buf[o + 3] = qx; _buf[o + 4] = 0; _buf[o + 5] = d; _buf[o + 6] = 0; _buf[o + 7] = qy; _buf[o + 8] = c.R; _buf[o + 9] = c.G; _buf[o + 10] = c.B; _buf[o + 11] = c.A;
            }
            _mm.VisibleInstanceCount = n; if (n > 0) { RenderingServer.MultimeshSetBuffer(_mm.GetRid(), _buf); DrawMultimesh(_mm, _dot); }
            pt = MapCost.Part("star dots", pt);
            foreach (int i in _shown)
            {
                var (s, a) = f.Dots[i]; var q = Scr(s.Ly); float rr = Mathf.Clamp(f.R0[i] + boost, 0.9f, 7);
                if (a > 0.5f) _hits.Add((s, q));
                if (names && a > 0.5f && s.Id != here.Id) { double ly = here.To(s); T(Type.Text, s.Name, q.X + rr + 4, q.Y + 5, 13, ly <= range ? Ink : new Color(Ink, 0.6f)); if (near && ly <= range * 3) T(Type.Text, $"{ly:0.0} ly, {JumpDrive.Fuel(mass, ly) * (ship?.JumpBurn ?? 1):0} fuel", q.X + rr + 4, q.Y + 20, 11, Dim); }
                if (been.Contains(s.Id)) DrawArc(q, rr + 4, 0, Mathf.Tau, 24, Green, 1.5f, true); else if (known.Contains(s.Id)) DrawArc(q, rr + 4, 0, Mathf.Tau, 24, new Color(Green, 0.45f), 1, true);
                if (s.Claim.IsWild && W.Discovered.TryGetValue(s.Id, out var dv))   /* a wild star somebody has charted: a small diamond, and close in the discoverer's name */
                {
                    float k = rr + 6.5f; DrawPolyline(new[] { q + new Vector2(0, -k), q + new Vector2(k, 0), q + new Vector2(0, k), q + new Vector2(-k, 0), q + new Vector2(0, -k) }, new Color(Violet, 0.55f), 1, true);
                    if (near && a > 0.5f && s.Id != here.Id) T(Type.Text, $"charted by {dv.By}", q.X + rr + 4, q.Y - 9, 11, new Color(Violet, 0.85f));   /* above the name: the distance and the route's sum go below */
                }
            }
        }
        pt = MapCost.Part("stars", pt);
        // the drive's reach round here
        var hq = Scr(here.Ly); if (range * px > 3) { DrawArc(hq, (float)(range * px), 0, Mathf.Tau, 128, new Color(Cyan, 0.55f), 1.5f, true); if (range * px > 60) T(Type.Text, $"reach {range:0.0} ly at {mass:0} t", hq.X + (float)(range * px) * 0.71f + 6, hq.Y - (float)(range * px) * 0.71f, 13, Cyan); }
        // the route
        if (sel != "" && sel != here.Id && U.ShownCourse(sel) is { Legs.Count: > 0 } course) { if (_lines?.Course != course) _lines = new RouteLines(course); _lines.Draw(this, Size / 2, U.MapAt, px, new Rect2(-40, -40, Size.X + 80, Size.Y + 80), (fo, t, x, y, z, c) => T(fo, t, x, y, z, c)); }   /* built once a course, drawn as far as it shows */
        pt = MapCost.Part("route", pt);
        // landmarks: here, home, the capitals, the chosen star, the course, the search
        void Mark(Star s, string label, Color c, float r)
        {
            var q = Scr(s.Ly); if (q.X < -40 || q.Y < -40 || q.X > Size.X + 40 || q.Y > Size.Y + 40) return; DrawCircle(q, r, Col(s.Kind)); DrawArc(q, r + 3, 0, Mathf.Tau, 32, c, 1.5f, true); _hits.Add((s, q));
            if (label != "") T(Type.Bold, label, q.X + r + 6, q.Y - 4, 14, c);
        }
        foreach (var (fac, s) in G.Capitals) Mark(s, U.MapLy > 2500 ? "" : U.MapLy > 40 ? $"{s.Name}, capital of {Civ.Of(fac).Short.Replace("the ", "The ")}" : s.Name, Hex(Civ.Of(fac).Colour).Lightened(0.35f), 3);
        if (U.MapLy > 2000) { float sr = (float)(Galaxy.Frontier * px); DrawArc(Scr(G.Home.Ly), Math.Max(sr, 6), 0, Mathf.Tau, 64, new Color(Ink, 0.6f), 1.5f, true); T(Type.Text, "settled space", Scr(G.Home.Ly).X, Scr(G.Home.Ly).Y + Math.Max(sr, 6) + 16, 13, Ink, 0); }
        Mark(G.Hole, U.MapLy > 60000 ? "" : U.MapLy > 40 ? $"the {G.Hole.Name}, black hole" : $"the {G.Hole.Name}", new Color(Ink, 0.85f), 3);   /* the black hole at the middle (sim/Hole.cs) */
        foreach (var s in U.Found) Mark(s, s.Name, Violet, 3);
        if (here.Id != StarSystem.Home) Mark(G.Home, U.MapLy > 2000 ? "" : G.Home.Name + " (home)", Ink, 3);
        Mark(here, U.MapLy > 2000 ? "" : here.Name + ", you are here", Cyan, 4);
        if (ship is { JumpDest.Length: > 0 } && G.Get(ship.JumpDest) is { } dest) { Mark(dest, "", Violet, 4); DrawArc(Scr(dest.Ly), 12, 0, Mathf.Tau, 40, Violet, 2, true); }
        if (sel != "" && G.Get(sel) is { } ss) { var q = Scr(ss.Ly); DrawArc(q, 9, 0, Mathf.Tau, 40, Amber, 2, true); if (!names || f?.Dots.All(x => x.s.Id != ss.Id) != false) T(Type.Bold, ss.Name, q.X + 12, q.Y + 16, 14, Amber); if (ss.Claim.IsWild && W.Discovered.TryGetValue(ss.Id, out var sd) && !near) T(Type.Text, $"charted by {sd.By}", q.X + 12, q.Y - 6, 12, Violet); }
        if (_hover != "" && G.Get(_hover) is { } hv) { var q = Scr(hv.Ly); DrawArc(q, 8, 0, Mathf.Tau, 32, new Color(Ink, 0.7f), 1.5f, true); T(Type.Bold, hv.Name, q.X + 12, q.Y - 10, 14, Ink); T(Type.Text, $"{(hv.Kind.BlackHole ? "black hole" : hv.Kind.Class)}, {here.To(hv):0.0} ly", q.X + 12, q.Y + 6, 12, Dim); }
        pt = MapCost.Part("landmarks", pt);
        // the scale, the plane, the centre
        double nice = new[] { 1.0, 2, 5, 10, 20, 50, 100, 200, 500, 1000, 2000, 5000, 10000, 20000, 50000 }.LastOrDefault(v => v * px <= 160, 1); float bl = (float)(nice * px);
        DrawLine(new(18, Size.Y - 22), new(18 + bl, Size.Y - 22), Ink, 2); DrawLine(new(18, Size.Y - 27), new(18, Size.Y - 17), Ink, 2); DrawLine(new(18 + bl, Size.Y - 27), new(18 + bl, Size.Y - 17), Ink, 2); T(Type.Text, $"{nice:#,0} ly", 18 + bl + 8, Size.Y - 17, 13, Ink);
        double up = U.MapAt.Y - G.Centre.Y; T(Type.Text, half >= 2500 ? "Looking down through the whole disc" : $"Stars from {up - half:#,0} to {up + half:#,0} ly above the galactic plane", 16, 26, 13, Dim);
        if (f is { Share: > 0 and < 0.999 }) T(Type.Text, $"{f.Dots.Count:#,0} of the brightest-ranked stars drawn; the glow is the rest", 16, 44, 12, Dim);
        SynStars(); PirateStars(); WreckStars(); var cq = Scr(G.Centre); if (cq.X > 0 && cq.Y > 0 && cq.X < Size.X && cq.Y < Size.Y) { if (U.MapLy > 60000) T(Type.Bold, "Galactic core", cq.X, cq.Y - 12, 14, new Color(Ink, 0.8f), 0); }
        else if (U.MapLy < 30000) { var dir = (cq - Size / 2).Normalized(); var e = Size / 2 + dir * (Mathf.Min(Size.X, Size.Y) / 2 - 30); T(Type.Text, "to the core", e.X, e.Y, 12, Dim, 0); }
    }
}

public partial class Ui
{
    /// <summary>The chart's view: the point at its middle (its Y is the plane shown), and how many light years its shorter side spans.</summary>
    public D3 MapAt; public double MapLy = 60; public string MapFor = "";
    /// <summary>Stars the last search found, marked on the chart.</summary>
    public List<Star> Found = new();
}

