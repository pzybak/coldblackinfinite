using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The sensors' plot of what is near, drawn the same on the station's own screen (<see cref="ShipView"/>'s scope, 600 x 352) and at full size when seated at it (<see cref="Ui.Sensors"/>):
/// the ship in the middle, nose up, rings on a log scale out to the sensors' reach with their distances, ships as squares and places as dots, each in its kind's colour, with its short name beside it.</summary>
public static class SensorPlot
{
    public static readonly Color Ink = new("d6dde6"), Dim = new("8f9cad"), Faint = new("6f7c8d"), Amber = new("f0a640"), Cyan = new("6fdcf0"), Green = new("6fe39a"), Red = new("ff5a3c"), Violet = new("a79bff");
    /// <summary>A contact's colour: distress and hostiles red, finds amber, ships cyan, patrols violet, stations white, the rest (rocks, wrecks) grey.</summary>
    public static Color Of(string kind) => kind switch { "distress" or "hostile" => Red, "find" or "wanted" => Amber, "ship" => Cyan, "police" => Violet, "station" => Ink, _ => Faint };
    /// <summary>Ships are drawn as squares, places as dots.</summary>
    public static bool Boxed(string kind) => kind is "ship" or "distress" or "hostile" or "police" or "wanted";
    /// <summary>A contact's mark: a square outline for a ship, a filled dot for a place.</summary>
    public static void Mark(CanvasItem c, Vector2 q, string kind, Color col, float s = 10) { if (Boxed(kind)) c.DrawRect(new(q - Vector2.One * s / 2, Vector2.One * s), col, false, 2); else c.DrawCircle(q, s / 2, col, true, -1, true); }
    /// <summary>The name without its kind before it: "Calonith-85" for "Rock cluster Calonith-85".</summary>
    public static string Short(string n) { foreach (var p in new[] { "Rock cluster ", "Rich seam ", "Derelict: ", "Distress: ", "Hauler ", "Patrol " }) if (n.StartsWith(p)) return p is "Derelict: " or "Distress: " ? n[p.Length..].Split(", ")[0] : n[p.Length..]; return n; }   /* "Derelict: Fair Copy, Caleisil" is "Fair Copy" here: the plot is always of the system one is in */
    /// <summary>The sensors' reach in this mode, which the outer ring stands for (m).</summary>
    public static double Reach(ScanMode m) => World.ShipRange * World.Gain(m) * World.PlaceTimes;
    static string Dist(double d) => d < 10000 ? $"{d:0} m" : d < 1e7 ? $"{d / 1000:0} km" : d < 3e10 ? $"{d / 1e6:0.#} million km" : $"{d / StarSystem.AU:0.0} AU";

    /// <summary>Draws the plot round o, r pixels to the outer ring. labels: the contacts' short names beside them, and the rings' distances; t: seconds, for the sweep and a distress call's blink.</summary>
    public static void Plot(CanvasItem c, World w, Ship s, ScanMode m, List<Contact> near, Vector2 o, float r, Font f, int size, bool labels, double t, string picked = "")
    {
        c.DrawCircle(o, r, new Color(Green, 0.025f), true, -1, true); c.DrawArc(o, r, 0, Mathf.Tau, 96, new Color(Ink, 0.24f), 1.5f, true);
        foreach (var k in new[] { 0.66f, 0.33f }) c.DrawArc(o, r * k, 0, Mathf.Tau, 72, new Color(Ink, 0.12f), 1, true);
        c.DrawLine(o - new Vector2(0, r), o + new Vector2(0, r), new Color(Ink, 0.09f), 1); c.DrawLine(o - new Vector2(r, 0), o + new Vector2(r, 0), new Color(Ink, 0.09f), 1);
        if (m != ScanMode.Dark) { float a0 = (float)(t * Mathf.Tau / 6 % Mathf.Tau) - Mathf.Pi / 2; for (int i = 0; i < 12; i++) { float a = a0 - i * 0.05f; c.DrawColoredPolygon(new[] { o, o + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r, o + new Vector2(Mathf.Cos(a - 0.05f), Mathf.Sin(a - 0.05f)) * r }, new Color(Green, 0.09f * (1 - i / 12f))); } }   /* the sweep */
        double reach = Reach(m), lr = Math.Log10(reach / 100);
        if (labels) foreach (var k in new[] { 1f, 0.66f, 0.33f }) c.DrawString(f, o + new Vector2(8, r * k - 6), Dist(100 * Math.Pow(10, k * lr)), HorizontalAlignment.Left, -1, size - 2, Faint);
        c.DrawColoredPolygon(new[] { o + new Vector2(0, -r * 0.055f), o + new Vector2(-r * 0.038f, r * 0.04f), o + new Vector2(r * 0.038f, r * 0.04f) }, Amber);
        var inv = s.Rot.Inv();
        foreach (var x in near)
        {
            var at = Boxed(x.Kind) ? w.Ship_(x.Id)?.Pos : w.SiteNow.TryGetValue(x.Id, out var sp) ? sp.pos : null; if (at is not { } a) continue; var d = inv * (a - s.Pos); var flat = new Vector2((float)d.X, (float)d.Z); if (flat.Length() < 1e-3f) flat = new(0, -1);
            float k = (float)Math.Clamp(Math.Log10(Math.Max(100, x.Dist) / 100) / lr, 0.05, 1) * r; var q = o + flat.Normalized() * k; var col = Of(x.Kind); if (x.Kind == "distress" && t % 1 > 0.5) col = new Color(col, 0.5f);
            bool on = x.Id == picked; if (on) c.DrawArc(q, r * 0.05f, 0, Mathf.Tau, 24, Amber, 1.5f, true); Mark(c, q, x.Kind, col, Math.Max(7, r * 0.024f));
            if (labels) { var n = Short(x.Name); float tw = f.GetStringSize(n, HorizontalAlignment.Left, -1, size).X; bool left = q.X > o.X + r * 0.3f; c.DrawString(f, q + new Vector2(left ? -tw - 12 : 12, size * 0.35f), n, HorizontalAlignment.Left, -1, size, on ? Amber : new Color(col, 0.9f)); }
        }
    }
}
