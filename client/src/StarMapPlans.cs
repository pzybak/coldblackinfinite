using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The star chart's routes: planned only when asked (the plan buttons, "Set jump course" or a double-click), never on choosing a star, in the background by <see cref="RoutePlanner"/>, with the progress in the side list's own line and a way to stop it. The ship's own course is planned through its waypoints to be shown whenever it is not already.</summary>
public partial class Ui
{
    /// <summary>The chart's route planner: one plan at a time, a new ask superseding the last.</summary>
    public readonly RoutePlanner Plans = new();
    StarMapView? _chart; Label? _planLine; string _setOnPlan = "", _shownFor = "";

    /// <summary>What a route to a star is asked as, for the ship as she is (a Kestrel with full tanks for nobody's ship); with <paramref name="course"/>, through the waypoints her own course to it already has.</summary>
    RouteAsk AskFor(string to, bool? fewest = null, bool course = false)
    {
        var ship = W.Mine(P); var k = HullDef.Kestrel; var a = ship != null ? RouteAsk.Of(ship, to, fewest) : new RouteAsk(W.SysHere, to, k.Mass + k.Fuel * JumpDrive.FuelTonnes, fewest ?? false, k.Drive, k.Fuel, k.Fuel);
        return course && ship is { JumpVia.Count: > 0 } && ship.JumpDest == to ? a with { Via = ship.JumpVia.ToList() } : a;
    }
    /// <summary>Plans the route to a star in the background, superseding any plan in hand. Nothing for no star or this one.</summary>
    public void PlanTo(string to, bool fewest) { if (to == "" || to == W.SysHere || W.Stars.Get(to) == null) return; Plans.Ask(W.Stars, AskFor(to, fewest)); }
    /// <summary>The finished plan from here to a star, if there is one: what the chart and the side list show.</summary>
    public Course? ShownCourse(string to) => Plans.Done is { } d && d.Ask.From == W.SysHere && d.Ask.To == to ? d : null;
    /// <summary>Sets the course for a finished plan: the star and the waypoints it was planned through.</summary>
    void SendCourse(Course c) { _setOnPlan = ""; M.Send(new CShip("course", 0, c.Via.Count == 0 ? c.Ask.To : c.Ask.To + "|" + string.Join(",", c.Via))); }
    /// <summary>The progress line of the plan in hand.</summary>
    string PlanText() => Plans.Steps <= 1 ? "Plotting the route..." : $"Plotting the route... {Plans.Step:#,0} of {Plans.Steps:#,0} stretches{(_setOnPlan != "" ? ". The course is set when it is done" : "")}";

    /// <summary>Once a frame: takes a finished plan (setting the course if that was asked), moves the progress line on, and with the chart open has the ship's own course planned to be shown if it is not.</summary>
    void PlanTick()
    {
        if (M.W == null) return;
        if (Plans.Poll() && Plans.Done is { } d) { if (_setOnPlan == d.Ask.To && d.Ask.From == W.SysHere && d.Legs != null) SendCourse(d); else if (_setOnPlan == d.Ask.To) _setOnPlan = ""; if (_ms != null) MapS.Panel.Dirty(); }
        if (_planLine != null && GodotObject.IsInstanceValid(_planLine) && Plans.Busy) { var t = PlanText(); if (_planLine.Text != t) _planLine.Text = t; }
        if (Current != "stars" || Plans.Busy || W.Mine(P) is not { JumpDest.Length: > 0 } s || s.JumpDest == W.SysHere || StarSel != "" && StarSel != s.JumpDest) return;
        if (ShownCourse(s.JumpDest) != null) return; var a = AskFor(s.JumpDest, course: true); if (_shownFor == a.Key) return; _shownFor = a.Key; Plans.Ask(W.Stars, a);   /* the course she has, through its own waypoints: once for each place and plan */
    }
}
