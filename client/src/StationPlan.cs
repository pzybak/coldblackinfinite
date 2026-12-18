using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The deck plan of the station somebody is walking through, from above: every room, the doors between them, the counters, where your ship is berthed,
/// the people about, and you. Rooms on other floors are drawn faintly under the floor you are on.</summary>
public partial class PlanView : Control
{
    public Ui U = null!;
    static readonly Color Ink = new("e9e1cf"), Dim = new(0.91f, 0.88f, 0.81f, 0.5f), Amber = new("ffae3d"), Cyan = new("6fc7d8");
    static readonly HashSet<Fx> Counters = new() { Fx.Market, Fx.Board, Fx.Finance, Fx.Shipyard, Fx.Clinic, Fx.Berths };
    public override void _Ready() => ClipContents = true;
    public override void _Process(double d) => QueueRedraw();
    readonly List<Rect2> _taken = new();
    /// <summary>A label centred at a point, unless it would land on one already drawn.</summary>
    bool Label(Font f, string s, Vector2 at, int z, Color c) { float w = Pen.Len(f, s, z); var r = new Rect2(at.X - w / 2 - 2, at.Y - z * 0.65f, w + 4, z * 1.3f); if (_taken.Any(t => t.Intersects(r))) return false; _taken.Add(r); T(f, s, at, z, c); return true; }
    void T(Font f, string s, Vector2 at, int z, Color c) { float w = Pen.Len(f, s, z); var q = at - new Vector2(w / 2, -z * 0.35f); DrawString(f, q + new Vector2(1, 1), s, HorizontalAlignment.Left, -1, z, new Color(0, 0, 0, 0.8f)); DrawString(f, q, s, HorizontalAlignment.Left, -1, z, c); }
    /// <summary>Whether a room is on the floor of somebody standing at height y: its floor is below their feet and its ceiling above them.</summary>
    static bool OnFloor(Box b, double y) => b.Min.Y <= y + 0.6 && b.Max.Y > y + 0.6;
    public override void _Draw()
    {
        DrawRect(new(Vector2.Zero, Size), new("06090c")); var w = U.M.W; if (w == null) return; var p = U.M.P; if (w.Site(p.Frame) is not { Def: "station" } site) return; var d = w.DefOf(site); if (d.Rooms.Count == 0) return;
        double x0 = d.Rooms.Min(r => r.Box.Min.X), x1 = d.Rooms.Max(r => r.Box.Max.X), z0 = d.Rooms.Min(r => r.Box.Min.Z), z1 = d.Rooms.Max(r => r.Box.Max.Z);
        bool turn = (z1 - z0 > x1 - x0) == (Size.X > Size.Y); double wx = turn ? z1 - z0 : x1 - x0, wz = turn ? x1 - x0 : z1 - z0;   /* the long way along the screen's long side */
        float px = (float)Math.Min((Size.X - 60) / wx, (Size.Y - 60) / wz); double cx = (x0 + x1) / 2, cz = (z0 + z1) / 2;
        Vector2 S(double x, double z) => turn ? new(Size.X / 2 + (float)((z - cz) * px), Size.Y / 2 - (float)((x - cx) * px)) : new(Size.X / 2 + (float)((x - cx) * px), Size.Y / 2 + (float)((z - cz) * px));
        Rect2 R(Box b) { var a = S(b.Min.X, b.Min.Z); var c = S(b.Max.X, b.Max.Z); return new(new Vector2(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y)), (a - c).Abs()); } _taken.Clear();
        double y = p.Pos.Y; int here = d.RoomAt(p.Pos); var mine = w.Ships.FirstOrDefault(s => s.Owner == p.Id && !s.Destroyed && s.Dock == DockState.Docked && s.DockedAt == site.Id); int bay = mine == null ? -1 : w.BayOf(mine).Room;
        // other floors first, faint, then this one
        for (int i = 0; i < d.Rooms.Count; i++) if (!OnFloor(d.Rooms[i].Box, y)) DrawRect(R(d.Rooms[i].Box), new Color(Dim, 0.18f), false, 1);
        for (int i = 0; i < d.Rooms.Count; i++) if (OnFloor(d.Rooms[i].Box, y)) { var r = R(d.Rooms[i].Box); DrawRect(r, i == here ? new("1d2b31") : new("121a1f")); DrawRect(r, i == bay ? Amber : new("4b5a60"), false, i == bay ? 2.5f : 1.2f); }
        foreach (var o in d.Doors) if (OnFloor(o.Box, y)) { var r = R(o.Box); r = r.Grow(1.5f); DrawRect(r, new("2f4046")); }
        { var q = S(p.Pos.X, p.Pos.Z); var f = p.Rot * D3.Forward; var fs = S(p.Pos.X + f.X, p.Pos.Z + f.Z) - q; float a = fs.Angle(); _taken.Add(new(q - new Vector2(14, 14), new(28, 28))); DrawCircle(q, 13, new Color(Cyan, 0.18f), true, -1, true); DrawColoredPolygon(new[] { q + Vector2.FromAngle(a) * 11, q + Vector2.FromAngle(a + 2.5f) * 8, q + Vector2.FromAngle(a - 2.5f) * 8 }, Cyan); Label(Type.Bold, "You", q + new Vector2(0, 22), 13, Cyan); }
        var counters = new List<(string, Vector2)>(); foreach (var f in d.Fixtures) if (Counters.Contains(f.Kind) && f.Box.Min.Y <= y + 1.6 && f.Box.Max.Y > y) { var c = f.Box.Center; var q = S(c.X, c.Z); DrawCircle(q, 5, Amber, true, -1, true); _taken.Add(new(q - new Vector2(6, 6), new(12, 12))); counters.Add((f.Name, q)); }
        foreach (var (n, q) in counters) foreach (var dy in new[] { 14f, -14f, 28f, -28f }) if (Label(Type.Bold, n, q + new Vector2(0, dy), 13, Amber)) break;
        foreach (var o in w.People.Where(o => o != p && o.Frame == site.Id && !o.Dead)) { var q = S(o.Pos.X, o.Pos.Z); DrawCircle(q, 4, Ink, true, -1, true); Label(Type.Text, o.Name, q + new Vector2(0, -12), 12, Ink); }
        // room names where they fit; long thin halls get theirs only if there is room
        for (int i = 0; i < d.Rooms.Count; i++) { var b = d.Rooms[i].Box; if (!OnFloor(b, y)) continue; var r = R(b); string n = i == bay ? $"{d.Rooms[i].Name}: {mine!.Name}" : d.Rooms[i].Name; int z = 15; float len = Pen.Len(Type.Text, n, z); if (len > r.Size.X - 8) { z = 12; len = Pen.Len(Type.Text, n, z); } if (len > r.Size.X - 4 || r.Size.Y < 16) continue; var at = r.GetCenter() - new Vector2(0, Math.Min(r.Size.Y * 0.3f, 14)); if (!Label(Type.Text, n, at, z, i == bay ? Amber : i == here ? Ink : Dim)) Label(Type.Text, n, at + new Vector2(0, Math.Min(r.Size.Y * 0.3f, 14) * 2), z, i == bay ? Amber : i == here ? Ink : Dim); }
        // scale bar
        { double want = 120 / px, unit = Math.Pow(10, Math.Floor(Math.Log10(want))); foreach (var k in new[] { 5.0, 2 }) if (unit * k <= want) { unit *= k; break; } float bw = (float)(unit * px); DrawLine(new(20, Size.Y - 20), new(20 + bw, Size.Y - 20), Dim, 2); DrawString(Type.Text, new(26 + bw, Size.Y - 14), $"{unit:0} m", HorizontalAlignment.Left, -1, 14, Dim); }
    }
}

public partial class Ui
{
    /// <summary>Whether the player is on foot inside a station, where the map key opens the deck plan first.</summary>
    public bool InStation => W.Site(P.Frame) is { Def: "station" } && W.DefOf(W.Site(P.Frame)!).Rooms.Count > 0;
    /// <summary>The deck plan of the station the player is in, with a way across to the system map.</summary>
    public void Plan()
    {
        if (!InStation) { Nav(); return; } var vs = GetViewportRect().Size; var site = W.Site(P.Frame)!;
        Show("plan", $"{site.Name}, deck plan", vs.X - 60, vs.Y - 50, () =>
        {
            _body.AddChild(new PlanView { U = this, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(400, vs.Y - 200) });
            Done(); B((Container)_foot, "System map", Nav); Keys_("You are the cyan arrow. Counters are marked in amber, and the bay your ship is in is outlined");
        });
    }
}
