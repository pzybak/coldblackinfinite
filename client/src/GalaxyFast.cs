using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The galaxy level's heavy parts, made once per view on the worker and only drawn on the main thread: the stars' dot buffer (in light years about the view's middle, so panning and zooming move it with a transform and never refill it), which stars get a name (the brightest one in each patch of screen, so names never pile up), the territories' borders as smooth contours, and each name's shaped text, kept between frames.</summary>
public partial class StarMapView
{
    /// <summary>At most this many names on the screen.</summary>
    const int MaxNames = 160;
    /// <summary>On the worker: the dots' buffer for the multimesh and the stars to name, for a view <paramref name="px"/> pixels a light year about (cx, cz).</summary>
    static void Bake(Frame f, double cx, double cz, double px)
    {
        f.Cx = cx; f.Cz = cz; f.Px = px; int n = Math.Min(f.Dots.Count, Parts * PartN); f.N = n; f.Buf = NextBuf(n * 12); float boost = (float)Math.Clamp(Math.Log2(px / 8), 0, 2.5);
        for (int i = 0; i < n; i++)
        {
            var ly = f.Dots[i].s.Ly; float d = (float)(Mathf.Clamp(f.R0[i] + boost, 0.9f, 7) * 4.4f / px); var c = f.C[i]; int o = i * 12;
            f.Buf[o] = d; f.Buf[o + 3] = (float)(ly.X - cx); f.Buf[o + 5] = d; f.Buf[o + 7] = (float)(ly.Z - cz); f.Buf[o + 8] = c.R; f.Buf[o + 9] = c.G; f.Buf[o + 10] = c.B; f.Buf[o + 11] = c.A;
        }
        if (px < 22) return;   /* names only from this close */
        var order = Enumerable.Range(0, n).Where(i => f.Dots[i].a > 0.5f).OrderByDescending(i => f.R0[i]).ToList(); var names = new List<int>(); var cells = new Dictionary<long, List<Rect2>>();
        static long Key(int x, int y) => (long)x * 1000003 + y;
        foreach (int i in order)
        {
            var s = f.Dots[i].s; float x = (float)((s.Ly.X - cx) * px), y = (float)((s.Ly.Z - cz) * px); var r = new Rect2(x - 4, y - 9, s.Name.Length * 6.8f + 16, 17);   /* the dot and its name, as wide as the name is likely to run */
            int x0 = (int)Math.Floor(r.Position.X / 64), x1 = (int)Math.Floor(r.End.X / 64), y0 = (int)Math.Floor(r.Position.Y / 64), y1 = (int)Math.Floor(r.End.Y / 64); bool free = true;
            for (int gx = x0; gx <= x1 && free; gx++) for (int gy = y0; gy <= y1 && free; gy++) if (cells.TryGetValue(Key(gx, gy), out var l)) foreach (var o in l) if (o.Intersects(r)) { free = false; break; }
            if (!free) continue; names.Add(i); for (int gx = x0; gx <= x1; gx++) for (int gy = y0; gy <= y1; gy++) { if (!cells.TryGetValue(Key(gx, gy), out var l)) cells[Key(gx, gy)] = l = new(); l.Add(r); }
            if (names.Count >= MaxNames * 3) break;
        }
        f.Names = names.ToArray();
    }

    static string[,]? _own; static bool[,]? _cont; static float[,]? _v, _t; static readonly float[][] _bufs = { Array.Empty<float>(), Array.Empty<float>() }; static int _bufAt;
    /// <summary>A worker's grid, kept from the last view when it is the same size (only one worker runs at a time).</summary>
    static T[,] Pooled<T>(ref T[,]? a, int w, int h) { if (a == null || a.GetLength(0) != w || a.GetLength(1) != h) a = new T[w, h]; return a; }
    /// <summary>The dots' buffer: two kept in turn, so the one being handed to the multimesh is never the one a worker fills.</summary>
    static float[] NextBuf(int n) { _bufAt ^= 1; if (_bufs[_bufAt].Length < Parts * PartN * 12) _bufs[_bufAt] = new float[Parts * PartN * 12]; return _bufs[_bufAt]; }
    /// <summary>On the worker: the borders between territories as contour lines (marching squares over each owner's share of the grid, softened twice, so edges run smooth rather than in steps), in light years.</summary>
    static void Borders(Frame f, string[,] own, int gw, int gh)
    {
        var owners = new HashSet<string>(); foreach (var o in own) if (o != "" && o != Claim.Drift) owners.Add(o);
        var v = Pooled(ref _v, gw, gh); var t = Pooled(ref _t, gw, gh);
        foreach (var o in owners)
        {
            for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) v[i, j] = own[i, j] == o ? 1 : 0;
            for (int pass = 0; pass < 2; pass++)
            {
                for (int j = 0; j < gh; j++) for (int i = 0; i < gw; i++) { float s = 0; int c = 0; for (int dj = -1; dj <= 1; dj++) for (int di = -1; di <= 1; di++) { int a = i + di, b = j + dj; if (a < 0 || b < 0 || a >= gw || b >= gh) continue; s += v[a, b]; c++; } t[i, j] = s / c; }
                (v, t) = (t, v);
            }
            var seg = new List<Vector2>(); float sx = (float)((f.X1 - f.X0) / gw), sz = (float)((f.Z1 - f.Z0) / gh);
            Vector2 P(float i, float j) => new((float)(f.X0 + (i + 0.5) * sx), (float)(f.Z0 + (j + 0.5) * sz));
            for (int j = 0; j < gh - 1; j++) for (int i = 0; i < gw - 1; i++)
            {
                float a = v[i, j], b = v[i + 1, j], c = v[i + 1, j + 1], d = v[i, j + 1]; int k = (a >= 0.5f ? 1 : 0) | (b >= 0.5f ? 2 : 0) | (c >= 0.5f ? 4 : 0) | (d >= 0.5f ? 8 : 0); if (k == 0 || k == 15) continue;
                static float X(float p, float q) => Math.Abs(q - p) < 1e-6f ? 0.5f : (0.5f - p) / (q - p);
                Vector2 E(int e) => e switch { 0 => P(i + X(a, b), j), 1 => P(i + 1, j + X(b, c)), 2 => P(i + 1 - X(c, d), j + 1), _ => P(i, j + 1 - X(d, a)) };
                foreach (var (e0, e1) in Cases[k]) { seg.Add(E(e0)); seg.Add(E(e1)); }
            }
            if (seg.Count > 0) f.Edges.Add((Hex(Civ.Of(o).Colour), seg.ToArray()));
        }
    }
    /// <summary>Marching squares: for each corner pattern (top-left 1, top-right 2, bottom-right 4, bottom-left 8), the cell edges its line runs between (0 top, 1 right, 2 bottom, 3 left).</summary>
    static readonly (int, int)[][] Cases = { new (int, int)[0], new[] { (3, 0) }, new[] { (0, 1) }, new[] { (3, 1) }, new[] { (1, 2) }, new[] { (3, 0), (1, 2) }, new[] { (0, 2) }, new[] { (3, 2) }, new[] { (2, 3) }, new[] { (0, 2) }, new[] { (0, 1), (2, 3) }, new[] { (1, 2) }, new[] { (1, 3) }, new[] { (0, 1) }, new[] { (3, 0) }, new (int, int)[0] };

    // ---- on the main thread
    static readonly Dictionary<string, TextLine> Lines = new();
    /// <summary>The dots are kept in four parts, each with the view it was made for: a new view's dots go up one part a frame, so no frame carries the whole upload. Every part is drawn where its own stars truly are, so a view half handed over still shows each star in its place.</summary>
    const int Parts = 4, PartN = 3072; readonly MultiMesh?[] _mmP = new MultiMesh?[Parts]; readonly (double cx, double cz, int n)[] _part = new (double, double, int)[Parts]; Frame? _pending; int _next;
    /// <summary>Starts handing a new view's dots over.</summary>
    void Upload(Frame f) { _pending = f; _next = 0; }
    /// <summary>Hands one part over; called once a frame while one is pending.</summary>
    void UploadStep()
    {
        if (_pending is not { } f) return; int k = _next++; var mm = _mmP[k] ??= new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform2D, UseColors = true, Mesh = new QuadMesh { Size = Vector2.One }, InstanceCount = PartN };
        int n = Math.Clamp(f.N - k * PartN, 0, PartN); _part[k] = (f.Cx, f.Cz, n); mm.VisibleInstanceCount = n; if (n > 0) RenderingServer.MultimeshSetBuffer(mm.GetRid(), f.Buf.AsSpan(k * PartN * 12, PartN * 12));
        if (_next >= Parts) _pending = null; _dirty = true;
    }
    /// <summary>Every dot of the view, a call for each part, placed by a transform from the view it was made for to this one.</summary>
    void Dots(Frame f, double px)
    {
        _dot ??= Dot();
        for (int k = 0; k < Parts; k++) { if (_mmP[k] is not { } mm || _part[k].n == 0) continue; DrawSetTransform(Scr(new D3(_part[k].cx, 0, _part[k].cz)), 0, new Vector2((float)px, (float)px)); DrawMultimesh(mm, _dot); }
        DrawSetTransformMatrix(Transform2D.Identity);
    }
    /// <summary>The chosen stars' names, drawn from shaped text kept between frames; only while the view is near the scale they were chosen for.</summary>
    void Names(Frame f, double px, Star here, string sel, double range)
    {
        if (px < 22 || f.Names.Length == 0 || px / f.Px > 1.6 || f.Px / px > 1.6) return; var ci = GetCanvasItem(); int drawn = 0, made = 0; var hq = Scr(here.Ly); var dark = new Color(MapLook.Page, 0.9f);
        foreach (int i in f.Names)
        {
            var s = f.Dots[i].s; if (s.Id == here.Id || s.Id == sel) continue; var q = Scr(s.Ly); if (q.X < -10 || q.Y < -10 || q.X > Size.X - MapScreen.Side - 40 || q.Y > Size.Y - 96 || q.Y < 92 && q.X < 1000 || q.X < 90 && q.Y < 380 || (q - hq).LengthSquared() < 70 * 70) continue;   /* clear of the chrome, the panel, the key and the YOU label */
            if (!Lines.TryGetValue(s.Name, out var tl)) { if (made >= 6) { _dirty = true; continue; } made++; if (Lines.Count > 4000) Lines.Clear(); tl = new TextLine(); tl.AddString(s.Name, MapLook.Text, 13); Lines[s.Name] = tl; }   /* a few new names shaped a frame, the rest on the next: no hitch when a new view arrives */
            float rr = Mathf.Clamp(f.R0[i] + (float)Math.Clamp(Math.Log2(px / 8), 0, 2.5), 0.9f, 7); var at = new Vector2(Mathf.Round(q.X + rr + 4), Mathf.Round(q.Y + 5 - tl.GetLineAscent()));
            tl.Draw(ci, at + Vector2.One, dark); tl.Draw(ci, at, here.To(s) <= range ? new Color(MapLook.Body2, 0.9f) : new Color(MapLook.Muted, 0.75f)); if (++drawn >= MaxNames) break;
        }
    }
    /// <summary>The nearest star to a point of the screen within 14 pixels: the marks drawn this frame, then the dots of the view.</summary>
    string Near(Vector2 p)
    {
        string b = ""; float d = 14; foreach (var (s, q) in _hits) if ((q - p).Length() is var l && l < d) { d = l; b = s.Id; } if (b != "" || _have is not { } f) return b;
        var at = At(p); double r = d / Px, r2 = r * r, best = r2;
        for (int i = 0; i < f.Dots.Count; i++) { var (s, a) = f.Dots[i]; if (a <= 0.5f) continue; double dx = s.Ly.X - at.X, dz = s.Ly.Z - at.Z, e = dx * dx + dz * dz; if (e < best) { best = e; b = s.Id; } }
        return b;
    }
    /// <summary>The borders, drawn from the worker's contours: a soft line in each owner's colour.</summary>
    void Borders(Frame f)
    {
        foreach (var (c, seg) in f.Edges) { if (_pts.Length < seg.Length) _pts = new Vector2[seg.Length + 1024]; var pts = _pts; for (int i = 0; i < seg.Length; i++) pts[i] = Scr(new D3(seg[i].X, 0, seg[i].Y)); DrawMultiline(pts.AsSpan(0, seg.Length), new Color(c, 0.45f), 1.2f, true); }
    }

    Vector2[] _pts = Array.Empty<Vector2>();
    // ---- the backdrop: the galaxy's band and the Anchor's light, under everything, and faint dust
    static Texture2D? _anchorGlow; static NoiseTexture2D? _dust;
    void Backdrop(double px)
    {
        var hq = Scr(G.Hole.Ly); float r = (float)Math.Clamp(2600 * px, 90, 900);   /* the Anchor's warm light, a few thousand light years across */
        _anchorGlow ??= new GradientTexture2D { Gradient = new Gradient { Colors = new[] { new Color(1f, 0.78f, 0.45f, 0.42f), new Color(0.95f, 0.65f, 0.35f, 0.12f), new Color(0.9f, 0.6f, 0.3f, 0) }, Offsets = new[] { 0f, 0.35f, 1f } }, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 256, Height = 256 };
        if (hq.X + r > 0 && hq.Y + r > 0 && hq.X - r < Size.X && hq.Y - r < Size.Y) DrawTextureRect(_anchorGlow, new Rect2(hq - new Vector2(r, r), new Vector2(r, r) * 2), false);
        _dust ??= new NoiseTexture2D { Width = 512, Height = 512, Seamless = true, Noise = new FastNoiseLite { NoiseType = FastNoiseLite.NoiseTypeEnum.SimplexSmooth, Frequency = 0.004f, FractalOctaves = 5 } };
        double tile = 1800; float a = (float)Math.Clamp(1 - Math.Abs(Math.Log10(U.MapLy / 3000)) / 1.0, 0, 1) * 0.08f; if (a < 0.005f) return;   /* dust about 1,800 ly a tile, seen only at middling scales */
        var o = Scr(new D3(Math.Floor(U.MapAt.X / tile) * tile, 0, Math.Floor(U.MapAt.Z / tile) * tile)); float t = (float)(tile * px); var c = new Color(0.55f, 0.62f, 0.78f, a);
        for (float x = o.X - (float)Math.Ceiling(o.X / t) * t; x < Size.X; x += t) for (float y = o.Y - (float)Math.Ceiling(o.Y / t) * t; y < Size.Y; y += t) DrawTextureRect(_dust, new Rect2(x, y, t + 0.5f, t + 0.5f), false, c);
    }
}
