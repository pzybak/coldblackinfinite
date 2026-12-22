using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The sensor station on the flight deck, starboard behind the pilot: a pedestal console with its stool, and a screen showing only what the sensors know (how they are worked, what is near, a detail scan under way). The guns will be worked from here too.</summary>
public partial class ShipView
{
    Live? _scope; Fixture? _sensFx;
    void SensorConsole()
    {
        _sensFx = StructureDef.Kestrel.Fixtures.FirstOrDefault(f => f.Kind == Fx.Sensors); if (_sensFx == null) return; var b = _sensFx.Box; float x0 = (float)b.Min.X, x1 = (float)b.Max.X, z0 = (float)b.Min.Z, z1 = (float)b.Max.Z, top = (float)b.Max.Y;
        var k = new Kit(); Material M(string n) => Models.Mat(n);
        k.B(x0 + 0.06f, x1 - 0.02f, 0, 0.07f, z0 + 0.04f, z1 - 0.04f, M("rubber"));   // kick plinth
        k.B(x0 + 0.08f, x1, 0.07f, top - 0.2f, z0 + 0.02f, z1 - 0.02f, M("paint_dark"));   // the pedestal
        k.B(x0 + 0.075f, x0 + 0.085f, 0.18f, top - 0.32f, z0 + 0.12f, z1 - 0.12f, M("steel_dark"));   // its service hatch
        foreach (var z in new[] { z0 + 0.18f, z1 - 0.18f }) k.Cyl(new(x0 + 0.072f, 0.5f, z), new(x0 + 0.072f, 0.56f, z), 0.008f, M("steel"), 8);
        k.B(x0, x1, top - 0.2f, top - 0.16f, z0, z1, M("steel_dark"));   // the desk, its lip proud of the pedestal
        k.B(x0 + 0.02f, x0 + 0.17f, top - 0.16f, top - 0.145f, z0 + 0.16f, z1 - 0.16f, M("plastic"));   // keys and trackball well
        k.Cyl(new(x0 + 0.1f, top - 0.145f, (z0 + z1) / 2), new(x0 + 0.1f, top - 0.13f, (z0 + z1) / 2), 0.028f, M("rubber"), 12);
        k.B(x1 - 0.12f, x1, top - 0.16f, top + 0.02f, z0 + 0.02f, z1 - 0.02f, M("paint_dark"));   // the screen's housing, raked back
        k.B(x0 + 0.17f, x1 - 0.1f, top - 0.16f, top - 0.12f, z0 + 0.03f, z1 - 0.03f, M("paint_dark"));
        // the stool: a post on a foot, a padded seat
        if (World.SensorSeat(StructureDef.Kestrel) is { } seat)
        {
            var s = seat.at.V(); k.Cyl(new(s.X, 0, s.Z), new(s.X, 0.025f, s.Z), 0.2f, M("steel_dark"), 16); k.Cyl(new(s.X, 0.025f, s.Z), new(s.X, 0.47f, s.Z), 0.028f, M("steel"), 10);
            k.Cyl(new(s.X, 0.47f, s.Z), new(s.X, 0.5f, s.Z), 0.17f, M("seat_trim"), 18); k.Cyl(new(s.X, 0.5f, s.Z), new(s.X, 0.56f, s.Z), 0.17f, M("seat"), 18, 0.15f);
        }
        k.Build(K(0));
        // the screen, raked back towards the operator's eyes
        var c = new Vector3(x1 - 0.13f, top + 0.06f, (z0 + z1) / 2); var face = new Vector3(-1, 0.55f, 0).Normalized(); var bs = Basis.LookingAt(-face, Vector3.Up);
        _scope = Live.Make(K(0), new Transform3D(bs, c + face * 0.003f), 0.5f, 0.293f, 600, 352, DrawScope);
        var frame = new Kit(); frame.At = new Transform3D(bs, c - face * 0.025f); frame.B(-0.27f, 0.27f, -0.165f, 0.165f, -0.02f, 0.02f, M("paint_dark")); frame.Build(K(0), false);
        K(0).AddChild(new OmniLight3D { Position = c + face * 0.35f, LightColor = new("6fdcf0"), LightEnergy = 0.08f, OmniRange = 1.2f });
        Led(K(0), new(x0 + 0.004f, top - 0.18f, z1 - 0.1f), 0.014f).MaterialOverride = Mats.Glow("58e08a", 2);
    }
    void SyncSensors(int q)
    {
        if (_scope == null) return; _scope.Power(S.D("sensors").Powered ? 1 : 0); if (q == 2) _scope.Refresh();
    }
    /// <summary>The station's screen, 600 x 352: how the sensors are worked, a plot of what is near round the ship seen from above, the nearest contacts, and a detail scan under way.</summary>
    void DrawScope(Pen p)
    {
        p.R(0, 0, p.W, p.H, new("04080b")); if (_w == null) return; var m = _w.ScanOf(S); var (word, col) = m switch { ScanMode.Crew => ("ACTIVE SCAN", CGreen), ScanMode.Hand => ("ACTIVE SCAN, BY HAND", CGreen), ScanMode.Passive => ("PASSIVE SCAN", CCyan), ScanMode.Bare => ("NO COMPUTER", CAmber), _ => ("NO POWER", CRed) };
        p.T(Type.Text, "SENSORS", 16, 30, 20, CDim, -1, 3); p.T(Type.Bold, word, 128, 31, 24, col); p.T(Type.Bold, $"GAIN {World.Gain(m):0.00}", 584, 31, 22, CInk, 1); p.R(16, 42, 568, 2, new Color(col, 0.5f));
        // the plot: the ship at its middle, nose up the screen, distance on a log scale out to the sensors' range
        float cx = 150, cy = 196, r = 132; p.Ring(cx, cy, r, new Color(CInk, 0.22f), 2); p.Ring(cx, cy, r * 0.66f, new Color(CInk, 0.12f), 1.5f); p.Ring(cx, cy, r * 0.33f, new Color(CInk, 0.12f), 1.5f); p.Ln(cx, cy - r, cx, cy + r, new Color(CInk, 0.1f), 1.5f); p.Ln(cx - r, cy, cx + r, cy, new Color(CInk, 0.1f), 1.5f);
        p.P(CAmber, cx, cy - 8, cx - 6, cy + 6, cx + 6, cy + 6); var near = m == ScanMode.Dark ? new List<Contact>() : _w.Contacts(S, 12); double reach = World.ShipRange * World.Gain(m) * World.PlaceTimes, lr = Math.Log10(reach / 100); var inv = S.Rot.Inv();
        foreach (var x in near)
        {
            var at = x.Kind is "ship" or "distress" ? _w.Ship_(x.Id)?.Pos : _w.SiteNow.TryGetValue(x.Id, out var sp) ? sp.pos : null; if (at is not { } a) continue; var d = inv * (a - S.Pos); var flat = new Vector2((float)d.X, (float)d.Z); if (flat.Length() < 1e-3f) flat = new(0, -1);
            float k = (float)Math.Clamp(Math.Log10(Math.Max(100, x.Dist) / 100) / lr, 0.05, 1) * r; var q = new Vector2(cx, cy) + flat.Normalized() * k; var c = x.Kind switch { "distress" => Blink ? CRed : new Color(CRed, 0.5f), "find" => CAmber, "ship" => CCyan, "station" => CInk, _ => CDim };
            if (x.Kind is "ship" or "distress") p.Box(q.X - 5, q.Y - 5, 10, 10, c, 2); else p.O(q.X, q.Y, x.Kind == "find" ? 5 : 3.5f, c);
        }
        // the nearest, by name
        float y = 76; foreach (var x in near.Take(6)) { var c = x.Kind switch { "distress" => CRed, "find" => CAmber, "ship" => CCyan, _ => CInk }; p.T(Type.Bold, x.Name, 300, y, Pen.Fit(Type.Bold, x.Name, 190, 20), c); p.T(Type.Text, Dist(x.Dist), 584, y, 20, CInk, 1); p.T(Type.Text, KindWord(x.Kind) + (Math.Abs(x.Closing) > 1 && x.Dist < 1e8 ? x.Closing > 0 ? $", closing {x.Closing:0} m/s" : $", opening {-x.Closing:0} m/s" : ""), 300, y + 20, 16, CDim); y += 44; }
        if (near.Count == 0) p.T(Type.Text, m == ScanMode.Dark ? "" : "Nothing in range", 300, 90, 20, CDim);
        if (S.ScanBody >= 0 && S.ScanBody < _w.Sys.Bodies.Count) { float t = (float)Math.Clamp(S.ScanT / (World.DetailTime * (m == ScanMode.Crew ? 1 : 1.5)), 0, 1); p.R(300, 316, 284, 10, new Color(CInk, 0.1f)); p.R(300, 316, 284 * t, 10, CGreen); p.T(Type.Text, $"DETAIL SCAN  {_w.Sys.Bodies[S.ScanBody].Name.ToUpper()}", 300, 308, Pen.Fit(Type.Text, $"DETAIL SCAN  {_w.Sys.Bodies[S.ScanBody].Name.ToUpper()}", 284, 17), CGreen); }
    }
    static string KindWord(string k) => k switch { "distress" => "distress call", "find" => "signal", "ship" => "ship", "station" => "station", "wreck" => "wreck", "field" => "rock field", _ => k };
}
