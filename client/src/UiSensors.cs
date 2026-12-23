using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The sensor station's screen and trade planning in flight: how the sensors are worked and what that does, the survey under way, what is near; and from the pilot seat or the station, what the hold fetches at the stations here and along the jump course by the price lists heard, runs worth making, and work taken by radio.</summary>
public partial class Ui
{
    Ship? Aboard => W.RoomOf(P).ship;
    static string ModeWord(ScanMode m) => m switch { ScanMode.Crew => "Active scan", ScanMode.Hand => "Active scan, by hand", ScanMode.Passive => "Passive scan by the ship computer", ScanMode.Bare => "No ship computer to run them", _ => "No power to the sensors" };
    public void Sensors() => Show("sensors", "Sensor station", 1060, 760, () =>
    {
        var s = Aboard; if (s == null) { Para(_body, "Not aboard a ship.", Ink, 16); return; } var m = W.ScanOf(s);
        var top = Row(); L(top, ModeWord(m), World.Active(m) ? Green : m == ScanMode.Passive ? Ink : Red, 22, true); L(top, $"gain {World.Gain(m):0.00}", Amber, 20);
        Para(_body, m switch
        {
            ScanMode.Crew => $"Somebody else aboard flies while the sensors are worked here: about half as many things again are picked up at each stop, and further out. Where nobody has charted, worlds are scanned from {World.OperatorReach:0.#} times as far, a detail scan is taken of each, and lost probes are picked out from {World.CacheFar / 1000:0} km.",
            ScanMode.Hand => $"Worked by hand with the ship stopped: a little less than with somebody else aboard to fly. Where nobody has charted, worlds are scanned from {World.HandReach:0.#} times as far, detail scans take half again as long, and lost probes are picked out from {World.CacheFar / 1000:0} km.",
            ScanMode.Passive => "Nobody works the station while she is under way, so the ship computer listens alone. Worked from here, by hand with the ship stopped or while somebody else flies, the sensors find more.",
            _ => "The sensors pick up only what a bare set does."
        }, Dim, 14);
        if (OwnerOf(s) is { } owner && owner.Surveys.FirstOrDefault(x => x.Star == s.SysId) is { } v)
        {
            Head("Survey of this system"); var r = Row(); L(r, $"{v.Seen.Count} world{(v.Seen.Count == 1 ? "" : "s")} scanned, {v.Detail.Count} in detail, {v.Landed.Count} surveyed on the ground, {v.Caches} probe cache{(v.Caches == 1 ? "" : "s")} read", Ink, 15, true); L(r, Cr(W.SurveyValue(v)), Amber, 16);
            if (s.ScanBody >= 0 && s.ScanBody < W.Sys.Bodies.Count) { float t = (float)Math.Clamp(s.ScanT / (World.DetailTime * (m == ScanMode.Crew ? 1 : 1.5)), 0, 1); Draw_(_body, 700, 26, x => { x.T(Type.Text, $"Detail scan of {W.Sys.Bodies[s.ScanBody].Name}", 0, 18, 18, Green); x.R(360, 9, 300, 8, new("1c2022")); x.R(360, 9, 300 * t, 8, Green); }); }
            else if (World.Active(m)) Para(_body, "No world scanned is near enough for a detail scan.", Dim, 13);
        }
        Hails(s);   /* an open hail and the answers to it: client/src/UiHails.cs */
        Head("Contacts"); var near = m == ScanMode.Dark ? new List<Contact>() : W.Contacts(s); if (near.Count == 0) Para(_body, "Nothing in range.", Dim, 14);
        bool may = W.May(P, s.Owner); var targets = W.Targets().Select(t => t.id).ToHashSet();
        foreach (var c in near)
        {
            var r = Row(); L(r, c.Name, c.Kind is "distress" or "hostile" ? Red : c.Kind is "find" or "wanted" ? Amber : c.Kind == "police" ? Violet : Ink, 15, true); L(r, KindName(c.Kind), Dim, 14, false, 130); Num(r, Dist(c.Dist), 130, Ink, 15); Num(r, Math.Abs(c.Closing) < 1 || c.Dist > 1e8 ? "" : c.Closing > 0 ? $"closing {c.Closing:0} m/s" : $"opening {-c.Closing:0} m/s", 190, Dim, 13);
            string id = c.Kind == "distress" ? W.Finds.FirstOrDefault(f => f.Ship == c.Id)?.Id ?? "" : c.Id; bool on = may && targets.Contains(id); B(r, s.Target == id && id != "" ? "Targeted" : "Target", () => M.Send(new CShip("target", 0, id)), on && s.Target != id, 110); if (s.Armed) Gunnery(r, s, c, may);   /* client/src/UiArms.cs */ DemandButton(r, s, c, may);   /* client/src/UiHails.cs */
        }
        if (s.Armed && may) GunneryFoot(s);
        B((Container)_foot, "Trade planning", Trades, true, 180); B((Container)_foot, "Leave the station", Close, true, 190);
    }, () => { var s = Aboard; return s == null ? "-" : $"{(int)W.Now}|{W.ScanOf(s)}|{s.Target}|{s.ScanBody}|{s.Lock}|{s.Turret}|{ShipView.HailOn(W, s)?.Id}|{s.Stance}|{s.Due > 0}|{W.Bounties.Count}"; });
    Player? OwnerOf(Ship s) => W.Who(s.Owner);
    static string KindName(string k) => k switch { "distress" => "distress call", "find" => "signal", "ship" => "ship", "hostile" => "hostile ship", "wanted" => "wanted ship", "police" => "patrol", "station" => "station", "wreck" => "wreck", "field" => "rock field", _ => k };
    static string Dist(double d) => d < 10000 ? $"{d:0} m" : d < 1e7 ? $"{d / 1000:0.0} km" : d < 2e9 ? $"{d / 1e6:0.0} thousand km" : $"{d / StarSystem.AU:0.00} AU";

    /// <summary>Trade planning: what the hold fetches where, runs the price lists suggest, and work by radio.</summary>
    public void Trades() => Show("trades", "Trade planning", 1240, 800, () =>
    {
        var s = Aboard; if (s == null) { Para(_body, "Not aboard a ship.", Ink, 16); return; } var stops = W.Stops(s); var hold = W.Saleable(P, s); bool may = W.May(P, s.Owner);
        var top = Row(); L(top, Cr(P.Credits), Amber, 22, true); L(top, $"Hold {s.CargoBulk():0} of {s.HoldMax:0}", Dim, 16); if (P.AtSensors) B(top, "Sensors", Sensors, true, 120);
        Para(_body, hold.Count == 0 ? "Nothing in the hold to sell." : "In the hold: " + string.Join(", ", hold.OrderByDescending(x => x.Value).Select(x => $"{x.Value} {Name(x.Key).ToLower()}")) + ".", Ink, 15);
        Head("What the hold fetches, by the price lists heard"); var here = stops.Where(x => x.Jumps == 0 && x.Prices != null).Select(x => World.Worth(hold, x.Prices)).DefaultIfEmpty(0).Max();
        var h = Row(); L(h, "Station", Dim, 13, true); L(h, "", Dim, 13, false, 170); Num(h, "heard", 90, Dim, 13); Num(h, "fetches", 100, Dim, 13); Num(h, "against here", 110, Dim, 13); L(h, "", Dim, 13, false, 130);
        foreach (var x in stops)
        {
            var st = W.Site(x.Site); if (st == null) continue; var r = Row(); var name = st.Name + (st.Ground != "" ? " (ground)" : ""); L(r, name, x.Prices == null ? Dim : Ink, 15, true); L(r, x.Jumps == 0 ? "here" : $"{W.StarOf(x.Star).Name}, {(x.Jumps < 0 ? "off the course" : $"{x.Jumps} jump{(x.Jumps == 1 ? "" : "s")}")}", Dim, 13, false, 170);
            if (x.Prices == null) { Num(r, "nothing", 90, Dim, 13); Num(r, "", 100); Num(r, "", 110); }
            else { int v = World.Worth(hold, x.Prices), d = v - here; Num(r, x.Prices.Live ? "live" : World.Left(W.Now - x.Prices.At) + " old", 90, Dim, 13); Num(r, hold.Count == 0 ? "" : Cr(v), 100, Ink, 15); Num(r, hold.Count == 0 || x.Jumps == 0 ? "" : (d >= 0 ? "+" : "") + Cr(d), 110, d > 0 ? Green : Dim, 14); }
            B(r, "Set course", () => Go(s, x), may, 130);
        }
        Head("Runs the lists suggest"); var deals = W.Deals(s, stops); if (deals.Count == 0) Para(_body, "Nothing heard is cheaper here or on the course than it sells for further on, or the hold is full.", Dim, 14);
        foreach (var d in deals)
        {
            var r = Row(); Icon(r, d.Good, 1, 36); var a = W.Site(d.Buy.Site)!.Name; var b = W.Site(d.Sell.Site)!.Name;
            L(r, $"{Name(d.Good)}: buy at {a} for {d.Buy.Prices!.Ask(d.Good)}, sell at {b}{(d.Sell.Star != d.Buy.Star ? $" in {W.StarOf(d.Sell.Star).Name}" : "")} for {d.Sell.Prices!.Bid(d.Good)}", Ink, 14, true).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            Num(r, $"{d.Units} units", 90, Dim, 13); Num(r, "+" + Cr((long)d.Margin * d.Units), 110, Green, 15); B(r, "Go to buy", () => Go(s, d.Buy), may, 130);
        }
        Head("Work by radio from this system's stations"); var jobs = W.RadioJobs(P); if (jobs.Count == 0) Para(_body, s.D("sensors").Powered ? "No work on offer that can be taken by radio." : "The radio has no power.", Dim, 14);
        foreach (var j in jobs.OrderBy(j => j.C.Kind).ThenByDescending(j => j.C.Pay))
        {
            var r = Row(); var no = W.RadioRefusal(P, j.C, j.St); var c = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; r.AddChild(c); L(c, j.C.Title, no == null ? Ink : Dim, 14).AutowrapMode = TextServer.AutowrapMode.WordSmart;
            L(c, $"{W.Site(j.St)?.Name ?? j.St}{(j.C.Faction != "" ? $", for {Civ.Of(j.C.Faction).Short}" : "")}{(no != null ? $". {no}" : "")}", no == null ? Dim : Red, 12);
            L(r, j.C.Limit > 0 ? World.Left(j.C.Limit) : World.Left(j.C.Expires - W.Now), Dim, 13, false, 80).SizeFlagsVertical = SizeFlags.ShrinkCenter; L(r, Cr(j.C.Pay), Amber, 15, false, 100).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            B(r, "Accept", () => M.Send(new CSensor("accept", j.C.Id)), no == null, 110);
        }
        if (P.AtSensors) B((Container)_foot, "Sensors", Sensors, true, 140); B((Container)_foot, P.AtSensors ? "Leave the station" : "Close", Close, true, 190);
    }, () => { var s = Aboard; return s == null ? "-" : $"{(int)(W.Now / 5)}|{P.Jobs.Count}|{Hold()}|{W.Prices.Count}|{s.JumpDest}|{s.Target}|{W.RadioJobs(P).Count}|{P.Credits}"; });
    /// <summary>Lays the course for a station: the target if it is in this system, the jump course to its star if not.</summary>
    void Go(Ship s, Stop x) { if (x.Star == s.SysId) M.Send(new CShip("target", 0, x.Site)); else M.Send(new CShip("course", 0, x.Star)); M.Snd.Play("click", 0.5f, 1, true); }
}
