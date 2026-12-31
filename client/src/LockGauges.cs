using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The instruments of the airlock, all real things on the wall: a narrow gauge over the panel of each airlock door and of the hold's, comparing the air on this side with the air beyond, and the big pressure display over the cycle control inside.</summary>
public partial class ShipView
{
    static readonly Color GBack = new("070b10"), GRim = new("33404e"), GText = new("eef2f6"), GMute = new("8f9cad"), GOk = new("6fe39a"), GWait = new("ffae3d"), GBad = new("ff4a2c"), GAir = new("7fd4ff");
    /// <summary>A screen in a dark metal housing with four screws, standing off the wall. at is the point on the wall behind its middle, n the way it faces.</summary>
    internal static Live Housed(Node3D home, Vector3 at, Vector3 n, float w, float h, int px, Action<Pen> draw)
    {
        var box = new Node3D { Position = at, Rotation = new(0, Mathf.Atan2(n.X, n.Z), 0) }; home.AddChild(box); const float r = 0.007f, deep = 0.024f; float x = w / 2, y = h / 2; var k = new Kit(); var m = Models.Mat("paint_dark");
        k.B(-x - r, x + r, -y - r, y + r, -0.01f, deep - 0.005f, m); foreach (var q in new[] { -1f, 1f }) { k.B(q * (x + r / 2) - r / 2, q * (x + r / 2) + r / 2, -y - r, y + r, deep - 0.005f, deep, m); k.B(-x, x, q * (y + r / 2) - r / 2, q * (y + r / 2) + r / 2, deep - 0.005f, deep, m); foreach (var u in new[] { -1f, 1f }) k.Cyl(new(q * (x + r / 2), u * (y + r / 2), deep), new(q * (x + r / 2), u * (y + r / 2), deep + 0.0012f), 0.0026f, Models.Mat("steel"), 8); }
        k.Build(box, false); var l = Live.Make(box, new Transform3D(Basis.Identity, new(0, 0, deep - 0.004f)), w, h, px, Mathf.RoundToInt(px * h / w), draw); return l;
    }
    void LockGauges()
    {
        foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.DoorPanel && (f.Idx == D.LockIn || f.Idx == D.LockOut || D.Doors[f.Idx].A == D.HoldRoom || D.Doors[f.Idx].B == D.HoldRoom))) { int di = f.Idx, rm = f.Room; var n = f.Face.V(); _gauges.Add(Housed(f.Room >= 0 ? _rooms[f.Room] : this, f.Box.Center.V() - n * 0.02f + Vector3.Up * 0.262f, n, 0.106f, 0.212f, 260, p => DoorGauge(p, di, rm))); }
        if (D.Fixtures.FirstOrDefault(f => f.Kind == Fx.AirlockPanel) is { } c) { var n = c.Face.V(); var mid = c.Box.Center.V(); float half = (float)Math.Abs(c.Box.Size.X * c.Face.X + c.Box.Size.Z * c.Face.Z) / 2; _gauges.Add(Housed(_rooms[D.Airlock], mid - n * (half - 0.014f) + Vector3.Up * 0.395f, n, 0.32f, 0.17f, 640, p => Pressure(p, S.P(D.Airlock), Pumping, S.P(D.Airlock) > 0.02 && S.Rooms[D.Airlock].Foul > 0.05))); }
    }
    static void Chip(Pen p, float x, float y, float w, float h, float k, Color fill, Color rim)
    {
        p.P(fill, x + k, y, x + w, y, x + w, y + h - k, x + w - k, y + h, x, y + h, x, y + k); var q = new[] { new Vector2(x + k, y), new(x + w, y), new(x + w, y + h - k), new(x + w - k, y + h), new(x, y + h), new(x, y + k), new(x + k, y) }; p.DrawPolyline(q, rim, 2, true);
    }
    static bool Beat => Time.GetTicksMsec() / 400 % 2 == 0;
    /// <summary>What the pump is doing, or nothing.</summary>
    string Pumping => S.AirlockPump == 0 ? "" : S.AirlockPump > 0 ? S.Rooms[D.Airlock].Foul > 0.02 ? "PURGING" : "FILLING" : S.LockTo < 0.05 ? "EMPTYING" : "EQUALISING";
    /// <summary>Two columns side by side, this side of the door and beyond it: level with each other, it may be opened.</summary>
    void DoorGauge(Pen p, int door, int room)
    {
        var d = D.Doors[door]; int other = d.A == room ? d.B : d.A; double here = S.P(room), there = S.P(other); float W = p.W, H = p.H; bool risk = Math.Abs(here - there) > 0.15, pump = Pumping != "" && (room == D.Airlock || other == D.Airlock);
        var (st, c) = pump ? (Pumping, GWait) : risk ? (door == D.LockIn || door == D.LockOut ? "DO NOT OPEN" : there < 0.45 ? "NO AIR" : "UNEQUAL", GBad) : there > 0.05 && S.Good(other) < 0.45 ? ("UNFIT AIR", GWait) : ("EQUAL", GOk);
        p.R(0, 0, W, H, GBack); p.T(Type.Wide, door == D.LockOut ? "OUTER" : door == D.LockIn ? "INNER" : "HOLD", W / 2, 38, 24, GText, 0, 2);
        for (int i = 0; i < 2; i++)
        {
            double v = i == 0 ? here : there; float x = i == 0 ? 24 : W / 2 + 10, w = W / 2 - 34, top = 66, bot = H - 182, f = Mathf.Clamp((float)v / 1.1f, 0, 1);
            p.R(x, top, w, bot - top, new Color(GRim, 0.35f)); float y = bot - (bot - top) * f; p.R(x, y, w, bot - y, new Color(risk && !pump ? GBad : GAir, 0.8f)); p.R(x, y - 2, w, 4, GText); for (int t = 1; t < 4; t++) p.R(x, bot - (bot - top) * t / 4.4f, 12, 2, new Color(GText, 0.45f));
            p.T(Type.MenuHead, $"{v:0.00}", x + w / 2, bot + 46, 44, GText, 0); p.T(Type.MenuHead, i == 0 ? "HERE" : "BEYOND", x + w / 2, bot + 78, 24, GMute, 0, 1);
        }
        bool full = risk && !pump && Beat; Chip(p, 12, H - 84, W - 24, 70, 16, new Color(c, full ? 0.95f : 0.2f), c); p.T(Type.MenuHead, st, W / 2, H - 37, Pen.Fit(Type.MenuHead, st, W - 48, 38), full ? GBack : c, 0);
    }
    /// <summary>The airlock's own pressure, large, with what the pump is doing and what the air is.</summary>
    internal static void Pressure(Pen p, double v, string pump, bool foul)
    {
        bool thin = v < 0.45; float W = p.W, H = p.H; var c = pump != "" || foul ? GWait : thin ? GBad : GOk;
        string st = pump != "" ? pump : v < 0.02 ? "VACUUM" : foul ? "OUTSIDE AIR" : thin ? "LOW PRESSURE" : "PRESSURISED";
        p.R(0, 0, W, H, GBack); p.R(0, 0, 10, H, c); p.T(Type.Wide, "AIRLOCK PRESSURE", 36, 48, 22, GMute, -1, 2);
        p.T(Type.MenuHead, $"{v * 100:0}", 34, 170, 116, GText); p.T(Type.MenuHead, "% atm", 44 + Pen.Len(Type.MenuHead, $"{v * 100:0}", 116), 170, 38, GMute);
        Chip(p, 356, 92, W - 382, 84, 20, new Color(c, pump != "" && Beat ? 0.4f : 0.18f), c); p.T(Type.MenuHead, st, 356 + (W - 382) / 2, 147, Pen.Fit(Type.MenuHead, st, W - 416, 40), c, 0);
        float x = 36, w = W - 62, y = 218, h = 46; p.R(x, y, w, h, new Color(GRim, 0.35f)); p.R(x, y, w * Mathf.Clamp((float)v, 0, 1), h, new Color(foul ? GWait : GAir, 0.85f)); for (int i = 1; i < 20; i++) p.R(x + w * i / 20 - 2, y, 4, h, GBack);
        p.T(Type.MenuHead, "0", x, H - 22, 26, GMute); p.T(Type.MenuHead, "50", x + w / 2, H - 22, 26, GMute, 0); p.T(Type.MenuHead, "100", x + w, H - 22, 26, GMute, 1);
    }
}
