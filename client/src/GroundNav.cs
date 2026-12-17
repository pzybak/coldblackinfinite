using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The navigation display low over a body: height above the ground straight below, how fast the ship is sinking or climbing and moving across, the slope under her, and the time to the ground at this rate.
/// Only what the ship's own radar altimeter knows; it takes the place of the target page while the ship flies in the body's ground frame.</summary>
public partial class ShipView
{
    void DrawGround(Pen p, Body b, double alt, double vs, double hs, double slope)
    {
        p.R(20, 18, 62, 62, CAmber); p.Ic("planet", 28, 26, 46, new("04080b")); p.T(Type.Bold, b.Name, 98, 48, Pen.Fit(Type.Bold, b.Name, 300, 42), CInk); p.T(Type.Text, "ground below", 98, 78, 26, CDim);
        bool sinking = vs < -0.3; double eta = sinking ? alt / -vs : -1; bool hot = sinking && (eta < 15 || alt < 60 && vs < -4); var ac = hot ? Blink ? CRed : new Color(CRed, 0.6f) : CInk;
        p.T(Type.Text, "ALTITUDE", 22, 112, 22, CDim, -1, 2); var ds = Dist(Math.Max(0, alt)).Split(' '); if (alt < 1000) ds = new[] { $"{Math.Max(0, alt):0.0}", "m" }; p.T(Type.Bold, ds[0], 20, 196, 92, ac); p.T(Type.Bold, ds[1], 28 + Pen.Len(Type.Bold, ds[0], 92), 196, 38, CAmber);
        // the three smaller numbers along the bottom
        var (vn, vu) = Split(Math.Abs(vs)); var (hn, hu) = Split(hs);
        p.T(Type.Text, sinking ? "SINKING" : vs > 0.3 ? "CLIMBING" : "VERTICAL", 22, 236, 22, CDim, -1, 2); p.T(Type.Bold, $"{vn} {vu}", 22, 276, Pen.Fit(Type.Bold, $"{vn} {vu}", 150, 38), hot ? ac : CInk);
        p.T(Type.Text, "ACROSS", 186, 236, 22, CDim, -1, 2); p.T(Type.Bold, $"{hn} {hu}", 186, 276, Pen.Fit(Type.Bold, $"{hn} {hu}", 140, 38), CInk);
        p.T(Type.Text, "SLOPE", 342, 236, 22, CDim, -1, 2); p.T(Type.Bold, $"{slope:0}°", 342, 276, 38, slope > 20 ? CAmber : CInk);
        p.T(Type.Text, eta < 0 ? "" : eta > 3600 ? "ground in over an hour" : $"ground in {(int)eta / 60}:{(int)eta % 60:00}", 22, 318, 24, hot ? ac : CDim);
        // a tape: height on a scale of tens, with the sink or climb as an arrow beside the mark
        float x = 500, y0 = 34, y1 = 318; float Y(double h) => y1 - (float)Math.Clamp(Math.Log10(Math.Max(1, h)) / 5, 0, 1) * (y1 - y0);
        p.Ln(x, y0, x, y1, new Color(CInk, 0.35f), 2); foreach (var (h, l) in new[] { (1.0, "1 m"), (10.0, "10"), (100.0, "100"), (1000.0, "1 km"), (10000.0, "10"), (100000.0, "100") }) { float ty = Y(h); p.Ln(x - 8, ty, x, ty, new Color(CInk, 0.35f), 2); p.T(Type.Text, l, x - 14, ty + 7, 18, CDim, 1); }
        float my = Y(alt); p.P(ac, x + 4, my, x + 22, my - 10, x + 22, my + 10);
        if (Math.Abs(vs) > 0.3) { float len = (float)Math.Min(90, 12 * Math.Log10(1 + Math.Abs(vs) * 3)) * (vs < 0 ? 1 : -1); float ax = x + 46; p.Ln(ax, my, ax, my + len, hot ? ac : CCyan, 4); float tip = my + len; p.P(hot ? ac : CCyan, ax - 8, tip - Math.Sign(len) * 10, ax + 8, tip - Math.Sign(len) * 10, ax, tip + Math.Sign(len) * 2); }
    }
}
