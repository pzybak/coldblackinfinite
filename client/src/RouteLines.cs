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
        Course = c; _legs = c.Legs ?? new(); int n = _legs.Count; if (n == 0) return; var x = new double[n + 1]; var z = new double[n + 1]; x[0] = _legs[0].From.Ly.X; z[0] = _legs[0].From.Ly.Z; for (int i = 0; i < n; i++) { x[i + 1] = _legs[i].To.Ly.X; z[i + 1] = _legs[i].To.Ly.Z; } _lv.Add((x, z, 0));
        for (double t = 2; _lv[^1].x.Length > 48 && t < 1e5; t *= 3)
        {
            var (px, pz, _) = _lv[^1]; var kx = new List<double> { px[0] }; var kz = new List<double> { pz[0] };
            for (int i = 1; i < px.Length - 1; i++) { double dx = px[i] - kx[^1], dz = pz[i] - kz[^1]; if (dx * dx + dz * dz >= t * t) { kx.Add(px[i]); kz.Add(pz[i]); } }
            kx.Add(px[^1]); kz.Add(pz[^1]); _lv.Add((kx.ToArray(), kz.ToArray(), t));
        }
    }
    /// <summary>The points at each level, finest first: for tests and timings.</summary>
    public IEnumerable<int> Levels => _lv.Select(l => l.x.Length);

    /// <summary>Draws it on <paramref name="ci"/> (from inside its _Draw) for a view whose middle <paramref name="mid"/> shows the chart point <paramref name="at"/>, at <paramref name="px"/> pixels a light year, clipped to <paramref name="box"/>; <paramref name="text"/> draws a label (font, text, x, y, size, colour).</summary>
    public void Draw(CanvasItem ci, Vector2 mid, D3 at, double px, Rect2 box, Action<Font, string, float, float, int, Color> text)
    {
        if (_lv.Count == 0) return; int k = 0; while (k + 1 < _lv.Count && _lv[k + 1].tol * px <= 0.75) k++; var (xs, zs, _) = _lv[k];
        Vector2 Q(double x, double z) => new((float)(mid.X + (x - at.X) * px), (float)(mid.Y + (z - at.Z) * px));
        var run = new List<Vector2>(); var col = new Color(Line, 0.85f); Vector2 a = Q(xs[0], zs[0]);
        for (int i = 1; i < xs.Length; i++)
        {
            var b = Q(xs[i], zs[i]); bool on = box.Intersects(new Rect2(new Vector2(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y)), new Vector2(Math.Abs(a.X - b.X), Math.Abs(a.Y - b.Y))), true);
            if (on) { if (run.Count == 0) run.Add(a); run.Add(b); } else if (run.Count > 0) { ci.DrawPolyline(run.ToArray(), col, 1.6f, true); run.Clear(); }
            a = b;
        }
        if (run.Count > 1) ci.DrawPolyline(run.ToArray(), col, 1.6f, true);
        var lastF = new Vector2(-1e6f, -1e6f); if (k == 0) foreach (var l in _legs)   /* every leg at full detail: dots, distances and fuel stops where they have room */
        {
            var p = Q(l.From.Ly.X, l.From.Ly.Z); var q = Q(l.To.Ly.X, l.To.Ly.Z); float len = (q - p).Length(); if (len < 6 && !l.Refuel || !box.HasPoint(p) && !box.HasPoint(q)) continue;
            if (len > 6) ci.DrawCircle(q, 2, Line);
            if (l.Refuel && Fuel_ && (p - lastF).Length() >= 28) { lastF = p; var kk = new Vector2[] { p + new Vector2(0, -5), p + new Vector2(5, 0), p + new Vector2(0, 5), p + new Vector2(-5, 0), p + new Vector2(0, -5) }; ci.DrawColoredPolygon(kk[..4], new Color(0.02f, 0.03f, 0.04f)); ci.DrawPolyline(kk, Fuel, 1.4f, true); }   /* a diamond where she fills her tanks */
        }
        else if (Fuel_) { var last = new Vector2(-1e6f, -1e6f); foreach (var l in _legs) if (l.Refuel) { var p = Q(l.From.Ly.X, l.From.Ly.Z); if (!box.HasPoint(p) || (p - last).Length() < 28) continue; last = p; var k2 = new Vector2[] { p + new Vector2(0, -5), p + new Vector2(5, 0), p + new Vector2(0, 5), p + new Vector2(-5, 0), p + new Vector2(0, -5) }; ci.DrawColoredPolygon(k2[..4], new Color(0.02f, 0.03f, 0.04f)); ci.DrawPolyline(k2, Fuel, 1.4f, true); } }   /* fuel stops at any scale, a few pixels apart at least */
    }
}
