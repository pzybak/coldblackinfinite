using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Ui
{
    public string StarSel = ""; string _starFind = "";
    public void PickStar(string id) { StarSel = id == StarSel ? "" : id; M.Snd.Play("click", 0.35f, 1.15f, true); Refill(); }
    /// <summary>Sets the ship's jump course; the drive and the jump autopilot follow it one star at a time.</summary>
    public void Course(string id) { M.Send(new CShip("course", 0, id)); StarSel = id; M.Snd.Play("click", 0.5f, 0.9f, true); Refill(); }
    /// <summary>Points the chart at a star, keeping the zoom unless it is too wide to tell stars apart.</summary>
    public void Look(Star s, double ly = 0) { MapAt = s.Ly; if (ly > 0) MapLy = ly; }
    static string Owners(Claim c) => c.IsWild ? "unclaimed space" : c.Lawless ? "lawless space, the Drift's" : string.Join(" and ", c.Owners.Select(o => Civ.Of(o).Short.Replace("the ", "the "))) + (c.Contested ? " (contested)" : " space");
    /// <summary>The star chart: where the drive can reach, what each jump burns, the route to any star, and a search through the whole galaxy.</summary>
    public void Stars()
    {
        if (MapFor != W.SysHere) { MapFor = W.SysHere; MapAt = W.StarOf(W.SysHere).Ly; MapLy = 60; }
        var vs = GetViewportRect().Size; Show("stars", "Star chart", vs.X - 60, vs.Y - 50, () =>
        {
            var here = W.StarOf(W.SysHere); var ship = W.Mine(P); double mass = ship == null ? HullDef.Kestrel.Mass : JumpDrive.Mass(ship), range = ship == null ? JumpDrive.Range(mass) : JumpDrive.Range(ship);
            var h = Row(); h.AddThemeConstantOverride("separation", 18); float tall = vs.Y - 190; h.AddChild(new StarMapView { U = this, SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(400, tall) });
            var sc = new ScrollContainer { CustomMinimumSize = new(456, tall), HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; h.AddChild(sc); var side = new VBoxContainer { CustomMinimumSize = new(440, 0) }; side.AddThemeConstantOverride("separation", 5); sc.AddChild(side);
            L(side, $"{here.Name} system", Ink, 26); Para(side, $"{here.Kind.Class} star, catalogued {here.Catalog}. In {Owners(here.Claim)}.", Dim, 13); if (PirateLine(here) is { Length: > 0 } ph) Para(side, ph, Red, 13); if (WreckLines(here) is { Length: > 0 } wh) Para(side, wh, Amber, 13);
            Para(side, ship == null ? "You have no ship." : $"{ship.Name}, {mass:0} t with her fuel and what is in the hold. The jump drive reaches {range:0.0} ly at that mass and burns {JumpDrive.Fuel(mass, 1) * ship.JumpBurn:0.0} fuel a light year. {ship.Fuel:0} of {ship.FuelMax:0} fuel aboard.", Dim, 14);
            // search and view
            var fr = Row(side); var fe = new LineEdit { Text = _starFind, PlaceholderText = "Star name or catalogue name", SizeFlagsHorizontal = SizeFlags.ExpandFill }; fr.AddChild(fe);
            void Search(string t) { _starFind = t; Found = W.Stars.Find(t, MapAt, 8); if (Found.Count > 0) { Look(Found[0], Math.Min(MapLy, 80)); StarSel = Found[0].Id; } Refill(); }
            fe.TextSubmitted += Search; B(fr, "Find", () => Search(fe.Text), true, 70);
            if (_starFind != "") { if (Found.Count == 0) Para(side, $"No star called \"{_starFind}\" on the chart. Given names are known in claimed space; catalogue names anywhere.", Dim, 13); else foreach (var s in Found) { var q = Row(side); var n = B(q, $"{s.Name}  {s.Kind.Class}", () => { Look(s); PickStar(s.Id); }); n.Alignment = HorizontalAlignment.Left; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; Num(q, $"{here.To(s):#,0.0} ly", 100, Dim, 13); } }
            var vr = Row(side); B(vr, "Here", () => { Look(here, 60); Refill(); }); B(vr, "Settled space", () => { Look(here, 700); Refill(); }); B(vr, "Galaxy", () => { MapAt = W.Stars.Centre with { Y = here.Ly.Y }; MapLy = 120000; Refill(); });
            var pr = Row(side); B(pr, "Plane up", () => { MapAt += new D3(0, Math.Max(5, MapLy / 4), 0); Refill(); }); B(pr, "Plane down", () => { MapAt -= new D3(0, Math.Max(5, MapLy / 4), 0); Refill(); });
            // the route
            var pl = Row(side); L(pl, "Plan by", Dim, 14); Choice(pl, "Least fuel", ship?.JumpFewest == false, () => { M.Send(new CShip("routeby", 0)); }); Choice(pl, "Fewest jumps", ship?.JumpFewest == true, () => { M.Send(new CShip("routeby", 1)); });
            if (StarSel != "" && StarSel != here.Id && W.Stars.Get(StarSel) is { } to)
            {
                Head(to.Name, side); bool been = ship?.Been.Contains(to.Id) == true || to.Id == StarSystem.Home; Para(side, $"{to.Kind.Class} star, {to.Catalog}. {here.To(to):#,0.0} ly from here, in {Owners(to.Claim)}.{(been ? " Visited." : "")}", Dim, 13); Para(side, ChartLine(to), W.ChartedStar(to.Id) ? Dim : Amber, 13); if (PirateLine(to) is { Length: > 0 } pt) Para(side, pt, Red, 13); if (WreckLines(to) is { Length: > 0 } wt) Para(side, wt, Amber, 13); ChartSites(side, to);
                var route = RouteTo(to.Id, out bool ready);
                if (!ready) Para(side, "Plotting the route...", Dim, 14);
                else if (route == null) Para(side, $"No route at {mass:0} t: no chain of stars each within {range:0.0} ly reaches it, or it is further than the navigation computer can plot. A lighter ship jumps further: sell cargo, or carry less fuel.", Red, 14);
                else
                {
                    var t = Row(side); L(t, "Jump", Dim, 13, true); Num(t, "ly", 60, Dim, 13); Num(t, "fuel", 60, Dim, 13); int shown = 0;
                    foreach (var l in route) { if (++shown > 14 && shown < route.Count) continue; if (shown == route.Count && route.Count > 15) L(side, $"... {route.Count - 15} more jumps", Dim, 13); var q = Row(side); L(q, $"{(l.Refuel ? "Fill up at " : "")}{l.From.Name} to {l.To.Name}", l.Refuel ? Green : Ink, 14, true); Num(q, $"{l.Ly:0.00}", 60, Ink, 14); Num(q, $"{l.Fuel:0}", 60, Ink, 14); }
                    double all = route.Sum(l => l.Fuel); var tq = Row(side); L(tq, $"{route.Count} jump{(route.Count > 1 ? "s" : "")}", Amber, 15, true); Num(tq, $"{route.Sum(l => l.Ly):#,0.00}", 60, Amber, 15); Num(tq, $"{all:#,0}", 60, Amber, 15);
                    if (ship != null && all > ship.Fuel) Para(side, route.Count > 1 ? "Not enough fuel aboard for the whole route: refuel at a station on the way." : "Not enough fuel aboard for this jump.", Red, 14);
                }
                PingButton(Row(side), to.Id); var r = Row(side); B(r, ship?.JumpDest == to.Id ? "Course is set" : "Set jump course", () => Course(to.Id), ship != null && route != null && ship.JumpDest != to.Id, 170); if (ship is { JumpDest.Length: > 0 }) B(r, "Clear course", () => Course(""), true, 140); B(r, "Show", () => { Look(to); Refill(); });
            }
            else if (ship is { JumpDest.Length: > 0 } && W.Stars.Get(ship.JumpDest) is { } dest) { Head("Course", side); Para(side, $"Set for {dest.Name}, {here.To(dest):#,0.0} ly.", Ink, 15); var r = Row(side); B(r, "Clear course", () => Course(""), true, 140); B(r, "Show", () => { Look(dest); PickStar(dest.Id); }); }
            Para(side, $"The drive will not charge inside a planet's gravity well: climb out until the pull of every planet and moon is under {JumpDrive.Well * 1000:0} mm/s². It charges for {JumpDrive.Charge:0} s, and the ship comes out close by the other system's star.", Dim, 13);
            Head("Stars in reach", side); foreach (var (s, ly) in W.Stars.Near(here, range).Take(24)) { var q = Row(side); var n = B(q, s.Name, () => PickStar(s.Id)); n.Alignment = HorizontalAlignment.Left; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; Num(q, s.Kind.Class, 70, Dim, 13); Num(q, $"{ly:0.0} ly", 70, Ink, 14); Num(q, $"{JumpDrive.Fuel(mass, ly):0} fuel", 80, Ink, 14); }
            Done(); if (!InStation) B((Container)_foot, "System map", Nav); Keys_("Wheel to zoom, drag to move, shift and wheel to move the plane. Click a star for the route, double-click to set the course");
        }, () => { var sh = W.Mine(P); RouteTo(StarSel == "" ? W.SysHere : StarSel, out bool rd); return StarSel + "|" + sh?.JumpDest + (int)(sh?.Fuel ?? 0) + W.SysHere + (int)(sh is { } s ? JumpDrive.Mass(s) : 0) + sh?.JumpFewest + rd + _starFind; });
    }
}
