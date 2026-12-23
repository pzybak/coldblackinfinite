using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A planned route drawn on a chart seen from above the galactic plane. Built once per course: the line through its stars at several levels of detail (each dropping points closer than its tolerance to the last one kept), so a route of thousands of jumps is a few hundred points at the scale of the whole disc.
/// Each frame it draws the level fine enough for the scale as polylines through the part on screen only; and, where legs are long enough on screen to tell apart, a dot at each star, each leg's distance and fuel, and a ring where she fills up. Only the course and a view are needed, so any chart can draw one.</summary>
public sealed class RouteLines
{
    public readonly Course Course; readonly List<JumpDrive.Leg> _legs; readonly List<(double[] x, double[] z, double tol)> _lv = new();
    public static readonly Color Line = new("f0a640"), Fuel = new("f0a640");
    /// <summary>Whether the stars where she fills up are marked (the map's fuel layer).</summary>
    public bool Fuel_ = true;
    public RouteLines(Course c)
    {
        Course = c; _legs = c.Legs ?? new(); int n = _legs.Count; if (n == 0) return; var rf = _legs.Where(l => l.Refuel).ToList(); _fx = rf.Select(l => l.From.Ly.X).ToArray(); _fz = rf.Select(l => l.From.Ly.Z).ToArray(); var x = new double[n + 1]; var z = new double[n + 1]; x[0] = _legs[0].From.Ly.X; z[0] = _legs[0].From.Ly.Z; for (int i = 0; i < n; i++) { x[i + 1] = _legs[i].To.Ly.X; z[i + 1] = _legs[i].To.Ly.Z; } _lv.Add((x, z, 0));
        for (double t = 2; _lv[^1].x.Length > 48 && t < 1e5; t *= 3)
        {
            var (px, pz, _) = _lv[^1]; var kx = new List<double> { px[0] }; var kz = new List<double> { pz[0] };
            for (int i = 1; i < px.Length - 1; i++) { double dx = px[i] - kx[^1], dz = pz[i] - kz[^1]; if (dx * dx + dz * dz >= t * t) { kx.Add(px[i]); kz.Add(pz[i]); } }
            kx.Add(px[^1]); kz.Add(pz[^1]); _lv.Add((kx.ToArray(), kz.ToArray(), t));
        }
    }
    readonly double[] _fx = Array.Empty<double>(), _fz = Array.Empty<double>(); static Texture2D? _diamond;
    /// <summary>The fuel stop's mark: an amber diamond outline on a dark fill, 14 pixels across.</summary>
    static Texture2D Diamond()
    {
        var img = Image.CreateEmpty(28, 28, false, Image.Format.Rgba8); var dark = new Color(0.02f, 0.03f, 0.04f);
        for (int y = 0; y < 28; y++) for (int x = 0; x < 28; x++) { float d = Math.Abs(x - 13.5f) + Math.Abs(y - 13.5f); float edge = 1 - Math.Clamp(Math.Abs(d - 10) - 1.4f, 0, 1); var c = d < 10 ? dark : new Color(dark, 0); c = c.Lerp(Fuel, edge); if (d > 11.4f) c.A *= edge; img.SetPixel(x, y, c); }
        return ImageTexture.CreateFromImage(img);
    }
    /// <summary>The points at each level, finest first: for tests and timings.</summary>
    public IEnumerable<int> Levels => _lv.Select(l => l.x.Length);

    /// <summary>Draws it on <paramref name="ci"/> (from inside its _Draw) for a view whose middle <paramref name="mid"/> shows the chart point <paramref name="at"/>, at <paramref name="px"/> pixels a light year, clipped to <paramref name="box"/>; <paramref name="text"/> draws a label (font, text, x, y, size, colour).</summary>
    public void Draw(CanvasItem ci, Vector2 mid, D3 at, double px, Rect2 box, Action<Font, string, float, float, int, Color> text)
    {
        if (_lv.Count == 0) return; int k = 0; while (k + 1 < _lv.Count && _lv[k + 1].tol * px <= 2) k++;   /* points closer than two pixels add nothing to the line but cost to draw */ var (xs, zs, _) = _lv[k];
        Vector2 Q(double x, double z) => new((float)(mid.X + (x - at.X) * px), (float)(mid.Y + (z - at.Z) * px));
        var run = new List<Vector2>(); var col = new Color(Line, 0.85f); Vector2 a = Q(xs[0], zs[0]);
        for (int i = 1; i < xs.Length; i++)
        {
            var b = Q(xs[i], zs[i]); bool on = box.Intersects(new Rect2(new Vector2(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Vector2(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y))), true);
            if (on) { if (run.Count == 0) run.Add(a); run.Add(b); } else if (run.Count > 0) { ci.DrawPolyline(run.ToArray(), col, 1.6f, true); run.Clear(); }
            a = b;
        }
        if (run.Count > 1) ci.DrawPolyline(run.ToArray(), col, 1.6f, true);
        if (k == 0) for (int i = 0; i < _legs.Count; i++)   /* every leg at full detail: a dot at each star where the legs are long enough to tell apart */
        {
            var p = Q(xs[i], zs[i]); var q = Q(xs[i + 1], zs[i + 1]); if ((q - p).LengthSquared() < 36 || !box.HasPoint(q)) continue; ci.DrawTextureRect(StarMapView.Pin, new Rect2(q - new Vector2(5, 5), new Vector2(10, 10)), false, Line);
        }
        if (Fuel_) { var last = new Vector2(-1e6f, -1e6f); _diamond ??= Diamond(); for (int i = 0; i < _fx.Length; i++) { var p = Q(_fx[i], _fz[i]); if (!box.HasPoint(p) || (p - last).LengthSquared() < 28 * 28) continue; last = p; ci.DrawTextureRect(_diamond, new Rect2(p - new Vector2(7, 7), new Vector2(14, 14)), false); } }   /* fuel stops, a few pixels apart at least: one small picture each */
    }
}
