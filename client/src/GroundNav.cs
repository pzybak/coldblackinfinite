using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The navigation display low over a body: height above the ground straight below, how fast the ship is sinking or climbing and moving across, the slope under her, and the time to the ground at this rate.
/// Only what the ship's own radar altimeter knows; it takes the place of the target page while the ship flies in the body's ground frame.</summary>
public partial class ShipView
{
    void DrawGround(Pen p, Body b, double alt, double vs, double hs, double slope)
    {
        p.R(20, 18, 62, 62, CAmber); p.Ic("planet", 28, 26, 46, new("04080b")); p.T(Type.Bold, b.Name, 98, 48, Pen.Fit(Type.Bold, b.Name, 300, 42), CInk); var (sin, change) = _w.SunOver(b.Id, _w.BodyRot(b.Id, _w.BodyAt).Inv() * (S.Pos - _w.BodyNow[b.Id]).Norm()); p.T(Type.Text, $"ground below, {World.GroundTemp(b, sin):0} °C", 98, 78, 26, CDim);
        string sun = double.IsInfinity(change) ? sin > 0 ? "the sun does not set here" : "the sun does not rise here" : $"{(sin > 0 ? "sunset" : "sunrise")} in {(change >= 172800 ? $"{change / 86400:0.0} days" : change >= 5400 ? $"{change / 3600:0} h" : $"{change / 60:0} min")}";
        bool sinking = vs < -0.3; double eta = sinking ? alt / -vs : -1; bool hot = sinking && (eta < 15 || alt < 60 && vs < -4); var ac = hot ? Blink ? CRed : new Color(CRed, 0.6f) : CInk;
        p.T(Type.Text, "ALTITUDE", 22, 112, 22, CDim, -1, 2); var ds = Dist(Math.Max(0, alt)).Split(' '); if (alt < 1000) ds = new[] { $"{Math.Max(0, alt):0.0}", "m" }; p.T(Type.Bold, ds[0], 20, 196, 92, ac); p.T(Type.Bold, ds[1], 28 + Pen.Len(Type.Bold, ds[0], 92), 196, 38, CAmber);
        // the three smaller numbers along the bottom
        var (vn, vu) = Split(Math.Abs(vs)); var (hn, hu) = Split(hs);
        p.T(Type.Text, sinking ? "SINKING" : vs > 0.3 ? "CLIMBING" : "VERTICAL", 22, 236, 22, CDim, -1, 2); p.T(Type.Bold, $"{vn} {vu}", 22, 276, Pen.Fit(Type.Bold, $"{vn} {vu}", 150, 38), hot ? ac : CInk);
        p.T(Type.Text, "ACROSS", 186, 236, 22, CDim, -1, 2); p.T(Type.Bold, $"{hn} {hu}", 186, 276, Pen.Fit(Type.Bold, $"{hn} {hu}", 140, 38), CInk);
        p.T(Type.Text, "SLOPE", 342, 236, 22, CDim, -1, 2); p.T(Type.Bold, $"{slope:0}°", 342, 276, 38, slope > 20 ? CAmber : CInk);
        var air = _w.AirAt(S); if (air is { } a && eta < 0 && !S.Landed) p.T(Type.Text, $"air {a.p / 1e5:0.00} bar, wind {a.wind.Length:0} m/s", 22, 318, 24, CDim);
        if (air != null && S.Skin > 500) { double part = (S.Skin - 273) / (World.SkinMax - 273); bool bad = part > 0.85; p.T(Type.Bold, $"SKIN {S.Skin - 273:0} °C", 250, 112, 22, bad ? Blink ? CRed : new Color(CRed, 0.6f) : CAmber); }
        p.T(Type.Text, eta < 0 ? S.Landed ? air is { } w ? $"{sun}, wind {w.wind.Length:0} m/s" : sun : "" : eta > 3600 ? "ground in over an hour" : $"ground in {(int)eta / 60}:{(int)eta % 60:00}", 22, 318, 24, hot ? ac : CDim);
        // a tape: height on a scale of tens, with the sink or climb as an arrow beside the mark
        Gear(p, alt, vs);
        float x = 500, y0 = 104, y1 = 318; float Y(double h) => y1 - (float)Math.Clamp(Math.Log10(Math.Max(1, h)) / 5, 0, 1) * (y1 - y0);
        p.Ln(x, y0, x, y1, new Color(CInk, 0.35f), 2); foreach (var (h, l) in new[] { (1.0, "1 m"), (10.0, "10"), (100.0, "100"), (1000.0, "1 km"), (10000.0, "10"), (100000.0, "100") }) { float ty = Y(h); p.Ln(x - 8, ty, x, ty, new Color(CInk, 0.35f), 2); p.T(Type.Text, l, x - 14, ty + 7, 18, CDim, 1); }
        float my = Y(alt + 1); p.P(ac, x + 4, my, x + 22, my - 10, x + 22, my + 10);
        if (Math.Abs(vs) > 0.3) { float len = (float)Math.Min(90, 12 * Math.Log10(1 + Math.Abs(vs) * 3)) * (vs < 0 ? 1 : -1); float ax = x + 46; p.Ln(ax, my, ax, my + len, hot ? ac : CCyan, 4); float tip = my + len; p.P(hot ? ac : CCyan, ax - 8, tip - Math.Sign(len) * 10, ax + 8, tip - Math.Sign(len) * 10, ax, tip + Math.Sign(len) * 2); }
    }
    /// <summary>The gear's state in the top corner: three legs and a word, green when down and locked, amber while moving, red when she is sinking low with it up.</summary>
    void Gear(Pen p, double alt, double vs)
    {
        double g = S.GearT; bool down = g >= 1, up = g <= 0, warn = up && alt < 120 && vs < -0.5; var c = S.Landed || down ? CGreen : up ? warn ? Blink ? CRed : new Color(CRed, 0.5f) : new Color(CInk, 0.5f) : CAmber;
        string w = S.Landed ? "ON THE GROUND" : down ? "DOWN" : up ? "UP" : g > 0.5 == S.Gear ? "LOCKING" : "MOVING";
        p.T(Type.Text, "GEAR", 452, 34, 22, CDim, -1, 2); p.T(Type.Bold, w, 452, 68, Pen.Fit(Type.Bold, w, 136, 30), c);
        for (int i = 0; i < 3; i++) { float lx = 416 + (i == 0 ? 10 : i == 1 ? 0 : 20), ly = i == 0 ? 22 : 48; p.R(lx, ly, 12, 4 + 14 * (float)g, c); }
    }
}
