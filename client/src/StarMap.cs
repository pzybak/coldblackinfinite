using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The galaxy level's details panel: the chosen star (else the course's end, else the star here) by its type, its distance, fuel, pirate reports and first survey; the route to it, planned only when asked, in the background with a bar and a Stop; and setting the course.</summary>
public partial class Ui
{
    public string StarSel = ""; string _starFind = "";
    public void PickStar(string id) { StarSel = id == StarSel ? "" : id; M.Snd.Play("click", 0.35f, 1.15f, true); Chart().Moved(); if (_ms != null) MapS.Panel.Dirty(); }
    /// <summary>Sets the ship's jump course; the drive and the jump autopilot follow it one star at a time. A route already planned to the star goes with it (its waypoints); otherwise it is planned first, in the background, and the course is set when it is done. Empty clears the course.</summary>
    public void Course(string id)
    {
        M.Snd.Play("click", 0.5f, 0.9f, true); if (id == "") { _setOnPlan = ""; M.Send(new CShip("course", 0, "")); if (_ms != null) MapS.Panel.Dirty(); return; }
        StarSel = id; if (ShownCourse(id) is { Legs: not null } c && c.Ask.Fewest == (W.Mine(P)?.JumpFewest ?? false)) SendCourse(c); else { _setOnPlan = id; PlanTo(id, W.Mine(P)?.JumpFewest ?? false); } Chart().Moved(); if (_ms != null) MapS.Panel.Dirty();
    }
    /// <summary>Points the chart at a star, keeping the zoom unless it is too wide to tell stars apart.</summary>
    public void Look(Star s, double ly = 0) { MapAt = s.Ly; if (ly > 0) MapLy = ly; }
    /// <summary>The galaxy view, made once and kept, so a drag or a wheel in hand goes on across the panel's refills.</summary>
    public StarMapView Chart() => _chart != null && IsInstanceValid(_chart) ? _chart : _chart = new StarMapView { U = this };
    /// <summary>On coming to the galaxy level: the chart starts on the star here the first time in a system.</summary>
    public void StarsOpen() { if (MapFor != W.SysHere) { MapFor = W.SysHere; MapAt = W.StarOf(W.SysHere).Ly; MapLy = 60; } }
    /// <summary>The search box: the stars found are marked, the chart goes to the first and chooses it.</summary>
    public void MapFind(string t) { _starFind = t; Found = t.Trim() == "" ? new() : W.Stars.Find(t, MapAt, 8); if (Found.Count > 0) { Look(Found[0], Math.Min(MapLy, 80)); StarSel = Found[0].Id; } else if (t.Trim() != "") M.Hud.Msg($"No star called \"{t}\" on the chart"); Chart().Moved(); MapS.Panel.Dirty(); }

    string StarsSig() { var sh = W.Mine(P); return StarSel + "|" + sh?.JumpDest + (int)(sh?.Fuel ?? 0) + W.SysHere + (int)(sh is { } s ? JumpDrive.Mass(s) : 0) + sh?.JumpFewest + Plans.Version + _setOnPlan + (Plans.Busy ? "busy" : ""); }
    /// <summary>A date on the calendar, for first surveys.</summary>
    static string When(double at) => MapLook.Date(at).Split(" · ")[0];
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, (bool fuel, bool choke)> Facts = new(); Task? _factsJob;
    /// <summary>Whether a star sells fuel and is a busy fuel stop (the same test as <see cref="World.Choke"/>), worked out on a worker the first time: the galaxy lookups behind them can take several milliseconds.</summary>
    (bool fuel, bool choke)? StarFacts(Star s)
    {
        if (Facts.TryGetValue(s.Id, out var f)) return f; if (_factsJob is { IsCompleted: false }) return null; var g = W.Stars;
        _factsJob = Task.Run(() => { bool fuel = g.Fuelled(s); int others = 0, settled = 0; if (fuel) foreach (var (o, _) in g.Near(s, JumpDrive.Reach)) if (g.Fuelled(o)) others++; if (fuel && others <= 1) foreach (var (o, _) in g.Near(s, JumpDrive.Reach * 2)) if (!o.Claim.IsWild) settled++; if (Facts.Count > 20000) Facts.Clear(); Facts[s.Id] = (fuel, fuel && others <= 1 && settled >= 3); });
        return null;
    }
    /// <summary>Whether the galaxy panel has what it needs to be built: until the star's facts are in, the last panel stays up.</summary>
    public bool StarsReady() { var here = W.StarOf(W.SysHere); var ship = W.Mine(P); var id = StarSel != "" ? StarSel : ship is { JumpDest.Length: > 0 } ? ship.JumpDest : here.Id; return W.Stars.Get(id) is not { } to || StarFacts(to) != null; }
    void StarsFill(MapSide side)
    {
        var here = W.StarOf(W.SysHere); var ship = W.Mine(P); var id = StarSel != "" ? StarSel : ship is { JumpDest.Length: > 0 } ? ship.JumpDest : here.Id; if (W.Stars.Get(id) is not { } to) return; bool isHere = to.Id == here.Id;
        long pt = MapCost.Start(); side.Kicker(StarHead(to.Kind)); side.Title(to.Name, 21); side.Gap(16);
        side.Row("Distance", isHere ? "You are here" : $"{here.To(to):#,0.0} ly".Replace(".0 ly", " ly"));
        var facts = StarFacts(to) ?? (W.Stars.Fuelled(to), false); side.Row("Fuel sold", to.Kind.BlackHole ? "None" : facts.fuel ? "Yes" : "No");
        var pr = W.Piracy.TryGetValue(to.Id, out var x) && W.Now - x.At < World.PirateFor ? $"{x.Seen} · last {MapLook.Ago(W.Now - x.At)}" : "None"; side.Row("Pirate reports", pr == "None" && facts.choke ? "None · busy fuel stop" : pr, pr == "None" ? null : MapLook.Bad);
        var mine = P.Surveys.FirstOrDefault(v => v.Star == to.Id); side.Row("First survey", W.Discovered.TryGetValue(to.Id, out var dv) ? $"{dv.By} · {When(dv.At)}" : !to.Claim.IsWild ? "Its claimants" : mine != null ? "Yours, not yet sold" : "Uncharted", W.Discovered.ContainsKey(to.Id) || !to.Claim.IsWild ? null : MapLook.AmberLight);
        foreach (var l in P.Losses.Where(l => l.Sys == to.Id && l.Find != "" && W.Now < l.Until)) side.Row("Your wreck", $"{l.Name} · {World.Left(l.Until - W.Now)} left", MapLook.Amber);
        pt = MapCost.Part("panel facts", pt); var plan = isHere ? null : ShownCourse(to.Id); pt = MapCost.Part("panel course", pt); var route = plan?.Legs; bool planning = Plans.Asked?.To == to.Id, set = ship?.JumpDest == to.Id;
        if (!isHere)
        {
            side.Section("ROUTE"); bool few = ship?.JumpFewest == true; side.Choice("MOST EFFICIENT", "FEWEST JUMPS", few ? 1 : 0, k => { bool f = k == 1; if (ship != null && ship.JumpFewest != f) M.Send(new CShip("routeby", f ? 1 : 0)); PlanTo(to.Id, f); MapS.Panel.Dirty(); });
            double range = ship == null ? JumpDrive.Range(HullDef.Kestrel.Mass) : JumpDrive.Range(ship); double est = Math.Max(1, here.To(to) / Math.Max(0.5, range) * 1.2);
            if (planning) side.Progress(() => { float f = Plans.Steps <= 0 ? 0 : Plans.Step / (float)Plans.Steps; return ("Planning", Plans.Steps <= 1 ? "Laying out the way" : $"{f * est:#,0} of about {est:#,0} jumps", f, MapLook.AmberLight); });
            else if (route != null) { var lines = new List<(string, string, Color)> { ($"{route.Count:#,0} jump{(route.Count == 1 ? "" : "s")}", $"{plan!.Ly:#,0} ly · {plan.Fuel:#,0} fuel", MapLook.AmberLight), ("Fuel stops", plan.Stops == 0 ? "None needed" : $"{plan.Stops:#,0}", MapLook.Body) }; if (ship != null && plan.Fuel > ship.Fuel && plan.Stops == 0) lines.Add(("Fuel aboard", $"{ship.Fuel:0}, not enough", MapLook.Bad)); side.Box(lines.ToArray()); }
            else if (plan != null) side.Box(("No route", $"at {plan.Ask.Mass:0} t: {plan.Why.ToLower()}", MapLook.Bad));
        }
        pt = MapCost.Part("panel route", pt); side.Fill();
        if (!isHere) side.Button(set ? "COURSE SET" : _setOnPlan == to.Id ? "SET WHEN PLANNED" : "SET COURSE", "arrow", true, ship != null && !set && _setOnPlan != to.Id && !planning && !(plan != null && route == null), () => Course(to.Id));
        if (planning) side.Button("STOP PLANNING", "stop", false, true, () => { Plans.Cancel(); _setOnPlan = ""; MapS.Panel.Dirty(); });
        else if (ship is { JumpDest.Length: > 0 } && (set || isHere)) side.Button("CLEAR COURSE", "stop", false, true, () => Course(""));
        else if (!isHere && route == null) side.Button("PLAN ROUTE", "plan", false, ship != null && plan == null, () => { PlanTo(to.Id, ship?.JumpFewest ?? false); MapS.Panel.Dirty(); });
    }
}
