using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Ui
{
    public string StarSel = ""; string _starFind = "";
    public void PickStar(string id) { StarSel = id == StarSel ? "" : id; M.Snd.Play("click", 0.35f, 1.15f, true); Refill(); }
    /// <summary>Sets the ship's jump course; the drive and the jump autopilot follow it one star at a time. A route already planned to the star goes with it (its waypoints); otherwise it is planned first, in the background, and the course is set when it is done. Empty clears the course.</summary>
    public void Course(string id)
    {
        M.Snd.Play("click", 0.5f, 0.9f, true); if (id == "") { _setOnPlan = ""; M.Send(new CShip("course", 0, "")); Refill(); return; }
        StarSel = id; if (ShownCourse(id) is { Legs: not null } c && c.Ask.Fewest == (W.Mine(P)?.JumpFewest ?? false)) SendCourse(c); else { _setOnPlan = id; PlanTo(id, W.Mine(P)?.JumpFewest ?? false); } Refill();
    }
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
            var h = Row(); h.AddThemeConstantOverride("separation", 18); float tall = vs.Y - 190; var view = _chart != null && GodotObject.IsInstanceValid(_chart) ? _chart : _chart = new StarMapView { U = this }; view.GetParent()?.RemoveChild(view); view.SizeFlagsHorizontal = SizeFlags.ExpandFill; view.CustomMinimumSize = new(400, tall); h.AddChild(view);   /* the same chart across the side list's rebuilds: a drag or a wheel in hand goes on */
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
            var pl = Row(side); L(pl, "Plan by", Dim, 14); Choice(pl, "Least fuel", ship?.JumpFewest == false, () => { M.Send(new CShip("routeby", 0)); PlanTo(StarSel, false); Refill(); }); Choice(pl, "Fewest jumps", ship?.JumpFewest == true, () => { M.Send(new CShip("routeby", 1)); PlanTo(StarSel, true); Refill(); });
            if (StarSel != "" && StarSel != here.Id && W.Stars.Get(StarSel) is { } to)
            {
                Head(to.Name, side); bool been = ship?.Been.Contains(to.Id) == true || to.Id == StarSystem.Home; Para(side, $"{to.Kind.Class} star, {to.Catalog}. {here.To(to):#,0.0} ly from here, in {Owners(to.Claim)}.{(been ? " Visited." : "")}", Dim, 13); Para(side, ChartLine(to), W.ChartedStar(to.Id) ? Dim : Amber, 13); if (PirateLine(to) is { Length: > 0 } pt) Para(side, pt, Red, 13); if (WreckLines(to) is { Length: > 0 } wt) Para(side, wt, Amber, 13); ChartSites(side, to);
                var plan = ShownCourse(to.Id); var route = plan?.Legs;
                if (Plans.Asked?.To == to.Id) { var prow = Row(side); _planLine = L(prow, PlanText(), Dim, 14, true); B(prow, "Stop", () => { Plans.Cancel(); _setOnPlan = ""; Refill(); }, true, 80); }
                else if (plan == null) Para(side, "No route plotted. Plan it by least fuel or fewest jumps, or set the jump course.", Dim, 14);
                else if (route == null) Para(side, $"No route at {plan.Ask.Mass:0} t: {plan.Why.ToLower()}. No chain of stars each within reach, with fuel sold close enough on the way, gets there. A lighter ship jumps further and burns less: sell cargo, or carry less fuel.", Red, 14);
                if (route != null)
                {
                    var t = Row(side); L(t, "Jump", Dim, 13, true); Num(t, "ly", 60, Dim, 13); Num(t, "fuel", 60, Dim, 13);
                    for (int i = 0; i < route.Count; i++) { if (i >= 14 && i < route.Count - 1) { if (i == 14) L(side, $"... {route.Count - 15:#,0} more jumps", Dim, 13); continue; } var l = route[i]; var q = Row(side); L(q, $"{(l.Refuel ? "Fill up at " : "")}{l.From.Name} to {l.To.Name}", l.Refuel ? Green : Ink, 14, true); Num(q, $"{l.Ly:0.00}", 60, Ink, 14); Num(q, $"{l.Fuel:0}", 60, Ink, 14); }
                    var tq = Row(side); L(tq, $"{route.Count:#,0} jump{(route.Count > 1 ? "s" : "")}{(plan!.Ask.Fewest ? ", fewest" : ", least fuel")}", Amber, 15, true); Num(tq, $"{plan.Ly:#,0.00}", 60, Amber, 15); Num(tq, $"{plan.Fuel:#,0}", 60, Amber, 15);
                    if (ship != null && plan.Fuel > ship.Fuel) Para(side, route.Count > 1 ? $"Not enough fuel aboard for the whole route: fill up {plan.Stops:#,0} time{(plan.Stops == 1 ? "" : "s")} at stations on the way." : "Not enough fuel aboard for this jump.", Red, 14);
                }
                PingButton(Row(side), to.Id); var r = Row(side); B(r, ship?.JumpDest == to.Id ? "Course is set" : _setOnPlan == to.Id ? "Set when plotted" : "Set jump course", () => Course(to.Id), ship != null && ship.JumpDest != to.Id && _setOnPlan != to.Id && !(plan != null && route == null), 170); if (ship is { JumpDest.Length: > 0 }) B(r, "Clear course", () => Course(""), true, 140); B(r, "Show", () => { Look(to); Refill(); });
            }
            else if (ship is { JumpDest.Length: > 0 } && W.Stars.Get(ship.JumpDest) is { } dest) { Head("Course", side); var (jl, ab) = W.JumpsLeft(ship); Para(side, $"Set for {dest.Name}, {here.To(dest):#,0.0} ly{(jl > 0 ? $", {(ab ? "about " : "")}{jl:#,0} jump{(jl == 1 ? "" : "s")}" : "")}.", Ink, 15); if (Plans.Asked?.To == dest.Id) _planLine = Para(side, PlanText(), Dim, 14); var r = Row(side); B(r, "Clear course", () => Course(""), true, 140); B(r, "Show", () => { Look(dest); PickStar(dest.Id); }); }
            Para(side, $"The drive will not charge inside a planet's gravity well: climb out until the pull of every planet and moon is under {JumpDrive.Well * 1000:0} mm/s². It charges for {JumpDrive.Charge:0} s, and the ship comes out close by the other system's star.", Dim, 13);
            Head("Stars in reach", side); foreach (var (s, ly) in W.Stars.Near(here, range).Take(24)) { var q = Row(side); var n = B(q, s.Name, () => PickStar(s.Id)); n.Alignment = HorizontalAlignment.Left; n.SizeFlagsHorizontal = SizeFlags.ExpandFill; Num(q, s.Kind.Class, 70, Dim, 13); Num(q, $"{ly:0.0} ly", 70, Ink, 14); Num(q, $"{JumpDrive.Fuel(mass, ly):0} fuel", 80, Ink, 14); }
            Done(); if (!InStation) B((Container)_foot, "System map", Nav); Keys_("Wheel to zoom, drag to move, shift and wheel to move the plane. Click a star to choose it, double-click to set the course");
        }, () => { var sh = W.Mine(P); return StarSel + "|" + sh?.JumpDest + (int)(sh?.Fuel ?? 0) + W.SysHere + (int)(sh is { } s ? JumpDrive.Mass(s) : 0) + sh?.JumpFewest + Plans.Version + _starFind; });
    }
}
