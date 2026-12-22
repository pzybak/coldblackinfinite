using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The star chart seen from above the galactic plane: every star near enough to matter, how far the drive reaches at the ship's mass now, and the route to the chosen star.</summary>
public partial class StarMapView : Control
{
    public Ui U = null!; World W => U.M.W!; readonly Dictionary<string, Vector2> _at = new(); string _hover = ""; static readonly Dictionary<string, Color> Cols = new();
    static readonly Color Ink = new("e9e1cf"), Dim = new(0.91f, 0.88f, 0.81f, 0.5f), Amber = new("ffae3d"), Cyan = new("6fdcf0"), Violet = new("a79bff");
    public override void _Ready() => ClipContents = true;
    public override void _Process(double d) => QueueRedraw();
    static Color Col(Star s) { if (!Cols.TryGetValue(s.Id, out var c)) Cols[s.Id] = c = SpaceView.StarCol(StarSystem.Of(s).Bodies[0].TempK); return c; }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left, Pressed: true } b) { var id = Near(b.Position); if (id != "") { if (b.DoubleClick) U.Course(id); else U.PickStar(id); } AcceptEvent(); }
        if (e is InputEventMouseMotion m) _hover = Near(m.Position);
    }
    string Near(Vector2 p) { var b = ""; float d = 24; foreach (var (id, q) in _at) if ((q - p).Length() is var l && l < d) { d = l; b = id; } return b; }
    void T(Font f, string s, float x, float y, int z, Color c, int a = -1) { float w = Pen.Len(f, s, z); if (a > 0) x -= w; if (a == 0) x -= w / 2; DrawString(f, new(x + 1, y + 1), s, HorizontalAlignment.Left, -1, z, new Color(0, 0, 0, 0.8f)); DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, z, c); }
    public override void _Draw()
    {
        if (U.M.W == null) return; DrawRect(new(Vector2.Zero, Size), new("06090c")); var here = W.StarOf(W.SysHere); var ship = W.Mine(U.M.P); double mass = ship == null ? HullDef.Kestrel.Mass : JumpDrive.Mass(ship), range = JumpDrive.Range(mass);
        var shown = W.Stars.Near(here, Math.Max(range * 2.5, 12)).Select(x => x.s).Prepend(here).ToList(); double fit = Math.Max(range * 1.15, shown.Max(s => Flat(s.Ly - here.Ly).Length) * 1.15 + 0.5); float px = (float)(Math.Min(Size.X, Size.Y) * 0.45 / fit);
        Vector2 Scr(D3 ly) { var f = Flat(ly - here.Ly); return Size / 2 + new Vector2((float)f.X, (float)f.Z) * px; }
        // light-year rings, and the drive's reach
        for (int k = 1; k <= fit; k++) DrawArc(Size / 2, k * px, 0, Mathf.Tau, 96, new Color(Ink, k % 5 == 0 ? 0.1f : 0.04f), 1, true);
        DrawArc(Size / 2, (float)range * px, 0, Mathf.Tau, 128, new Color(Cyan, 0.55f), 2, true); T(Type.Text, $"reach {range:0.0} ly at {mass:0} t", Size.X / 2 + (float)range * px * 0.71f + 6, Size.Y / 2 - (float)range * px * 0.71f, 15, Cyan);
        var sel = U.StarSel != "" ? U.StarSel : ship?.JumpDest ?? ""; var route = sel == "" ? null : JumpDrive.Route(W.Stars, here.Id, sel, mass);
        if (route != null) foreach (var l in route) DrawDashedLine(Scr(l.From.Ly), Scr(l.To.Ly), new Color(Amber, 0.85f), 2, 8, true, true);
        _at.Clear(); foreach (var s in shown)
        {
            var q = Scr(s.Ly); _at[s.Id] = q; var c = Col(s); double ly = here.To(s); bool far = ly > range && s != here; float r = s == here ? 9 : 7;
            DrawCircle(q, r * 2.2f, new Color(c, 0.12f), true, -1, true); DrawCircle(q, r, far ? new Color(c, 0.45f) : c, true, -1, true);
            if (s.Id == sel || s.Id == _hover) DrawArc(q, r + 6, 0, Mathf.Tau, 40, s.Id == sel ? Amber : new Color(Ink, 0.5f), 2, true); if (ship?.JumpDest == s.Id) DrawArc(q, r + 11, 0, Mathf.Tau, 40, Violet, 2, true);
            T(Type.Bold, s.Name, q.X, q.Y + r + 20, 17, s == here ? Cyan : far ? new Color(Ink, 0.5f) : Ink, 0); T(Type.Text, s == here ? "you are here" : $"{ly:0.0} ly, {JumpDrive.Fuel(mass, ly):0} fuel", q.X, q.Y + r + 38, 14, s == here ? Cyan : Dim, 0);
        }
        T(Type.Text, "Seen from above the galactic plane. Click a star for the route, double-click to set the course", Size.X - 16, Size.Y - 16, 16, Dim, 1);
    }
    static D3 Flat(D3 p) => new(p.X, 0, p.Z);
}

public partial class Ui
{
    public string StarSel = "";
    public void PickStar(string id) { StarSel = id == StarSel ? "" : id; Refill(); }
    /// <summary>Sets the ship's jump course; the drive and the jump autopilot follow it one star at a time.</summary>
    public void Course(string id) { M.Send(new CShip("course", 0, id)); StarSel = id; Refill(); }
    /// <summary>The star chart: where the drive can reach, what each jump burns, and the cheapest route to a star further off.</summary>
    public void Stars()
    {
        var vs = GetViewportRect().Size; Show("stars", "Star chart", vs.X - 60, vs.Y - 50, () =>
        {
            var here = W.StarOf(W.SysHere); var ship = W.Mine(P); double mass = ship == null ? HullDef.Kestrel.Mass : JumpDrive.Mass(ship), range = JumpDrive.Range(mass);
            var h = Row(); h.AddThemeConstantOverride("separation", 18); float tall = vs.Y - 190; h.AddChild(new StarMapView { U = this, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(400, tall) });
            var sc = new ScrollContainer { CustomMinimumSize = new(456, tall), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; h.AddChild(sc); var side = new VBoxContainer { CustomMinimumSize = new(440, 0) }; side.AddThemeConstantOverride("separation", 5); sc.AddChild(side);
            L(side, $"{here.Name} system", Ink, 26); Para(side, ship == null ? "You have no ship." : $"{ship.Name}, {mass:0} t with her fuel and what is in the hold. The jump drive reaches {range:0.0} ly at that mass and burns {JumpDrive.Fuel(mass, 1):0.0} fuel a light year. {ship.Fuel:0} of {ship.FuelMax:0} fuel aboard.", Dim, 14);
            Para(side, $"The drive will not charge inside a planet's gravity well: climb out until the pull of every planet and moon is under {JumpDrive.Well * 1000:0} mm/s². It charges for {JumpDrive.Charge:0} s, and the ship comes out just outside the gravity well of the other system's main world.", Dim, 14);
            if (StarSel != "" && StarSel != here.Id && W.Stars.Get(StarSel) is { } to)
            {
                Head("Route to " + to.Name, side); var route = JumpDrive.Route(W.Stars, here.Id, to.Id, mass);
                if (route == null) Para(side, $"Out of reach at {mass:0} t. A lighter ship jumps further: sell cargo, or carry less fuel.", Red, 14);
                else
                {
                    var t = Row(side); L(t, "Jump", Dim, 13, true); Num(t, "ly", 60, Dim, 13); Num(t, "fuel", 60, Dim, 13);
                    foreach (var l in route) { var q = Row(side); L(q, $"{l.From.Name} to {l.To.Name}", Ink, 15, true); Num(q, $"{l.Ly:0.00}", 60, Ink, 15); Num(q, $"{l.Fuel:0}", 60, ship != null && l.Fuel > ship.Fuel ? Red : Ink, 15); }
                    double all = route.Sum(l => l.Fuel); var tq = Row(side); L(tq, $"{route.Count} jump{(route.Count > 1 ? "s" : "")}", Amber, 15, true); Num(tq, $"{route.Sum(l => l.Ly):0.00}", 60, Amber, 15); Num(tq, $"{all:0}", 60, Amber, 15);
                    if (ship != null && all > ship.Fuel) Para(side, route.Count > 1 ? "Not enough fuel aboard for the whole route: refuel at a station on the way." : "Not enough fuel aboard for this jump.", Red, 14);
                }
                var r = Row(side); B(r, ship?.JumpDest == to.Id ? "Course is set" : "Set jump course", () => Course(to.Id), ship != null && route != null && ship.JumpDest != to.Id, 170); if (ship is { JumpDest.Length: > 0 }) B(r, "Clear course", () => Course(""), true, 140);
            }
            else if (ship is { JumpDest.Length: > 0 } && W.Stars.Get(ship.JumpDest) is { } dest) { Head("Course", side); Para(side, $"Set for {dest.Name}, {here.To(dest):0.0} ly.", Ink, 15); B(Row(side), "Clear course", () => Course(""), true, 140); }
            Head("Stars", side); foreach (var (s, ly) in W.Stars.Near(here, 60).Take(40)) { var q = Row(side); var n = B(q, s.Name, () => PickStar(s.Id)); n.Alignment = HorizontalAlignment.Left; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; Num(q, $"{ly:0.0} ly", 70, ly > range ? Dim : Ink, 14); Num(q, $"{JumpDrive.Fuel(mass, ly):0} fuel", 80, ly > range ? Dim : Ink, 14); }
            Done(); if (!InStation) B((Container)_foot, "System map", Nav); Keys_("A jump course is followed one star at a time, by the jump drive or the jump autopilot");
        }, () => StarSel + "|" + W.Mine(P)?.JumpDest + (int)(W.Mine(P)?.Fuel ?? 0) + W.SysHere + (int)(W.Mine(P) is { } sh ? JumpDrive.Mass(sh) : 0));
    }
}
