using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The sensor station's screen and trade planning in flight: how the sensors are worked and what that does, the survey under way, what is near; and from the pilot seat or the station, what the hold fetches at the stations here and along the jump course by the price lists heard, runs worth making, and work taken by radio.</summary>
public partial class Ui
{
    Ship? Aboard => W.RoomOf(P).ship;
    static string ModeWord(ScanMode m) => m switch { ScanMode.Crew => "Active scan", ScanMode.Hand => "Active scan, by hand", ScanMode.Passive => "Passive scan", ScanMode.Bare => "No computer", _ => "No power" };
    /// <summary>The sensor station seated (mockup Sensors), in the terminals' frame: the plot of what is near at the left, as the console's own screen draws it (<see cref="SensorPlot"/>), with its key under it and Trade planning;
    /// at the right an open hail, the contacts nearest first with their distance and a button to target each (and the guns' and a demand's beside it), and at the foot the survey of this system and a detail scan under way. How the sensors are worked and their gain head the frame.</summary>
    public void Sensors() => Term("sensors", "Sensors", () =>
    {
        var s = Aboard; if (s == null) { Ux.Text(_body, "Not aboard a ship.", 16, Ux.Muted); return; } var m = W.ScanOf(s); var near = m == ScanMode.Dark ? new List<Contact>() : W.Contacts(s); bool may = W.May(P, s.Owner); var targets = W.Targets().Select(t => t.id).ToHashSet();
        string Id(Contact c) => c.Kind == "distress" ? W.Finds.FirstOrDefault(f => f.Ship == c.Id)?.Id ?? "" : c.Id;
        var (a, b) = HubBits.Split(_body, 500, 28, 10, 8);
        a.AddChild(new Drawn { CustomMinimumSize = new(500, 470), Live = true, D = d => { var q = Aboard; if (q == null) return; SensorPlot.Plot(d, W, q, W.ScanOf(q), near, new Vector2(250, 240), 225, Ux.Reg, 14, true, Godot.Time.GetTicksMsec() / 1000.0, q.Target); } });
        var key = Ux.Row(a, 18); key.Alignment = BoxContainer.AlignmentMode.Center; foreach (var (k, w) in new[] { ("ship", "ship"), ("find", "signal"), ("station", "station"), ("field", "rocks, wrecks"), ("distress", "distress") })
        { var r = Ux.Row(key, 6); r.AddChild(new Drawn { CustomMinimumSize = new(10, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => SensorPlot.Mark(d, new(5, 5), k, SensorPlot.Of(k), 9) }); Ux.Text(r, w, 13, Ux.Muted); }
        HubBits.Fill(a); var tp = Ux.Btn(a, "Trade planning", Ux.Kind.Secondary, Trades, true, 11, new(18, 11)); tp.SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        var keep = _body; _body = b; try { Hails(s); } finally { _body = keep; }   /* an open hail: client/src/UiHails.cs */
        var hd = Cols(b, 6); Fix(Ux.Caps(hd, "", 9, Ux.Faint, 0.14f), 18); Ux.Caps(hd, "Contacts", 9, Ux.Faint, 0.14f).SizeFlagsHorizontal = SizeFlags.ExpandFill; Fix(Ux.Caps(hd, "Distance", 9, Ux.Faint, 0.14f), 150); hd.AddChild(new Control { CustomMinimumSize = new(118, 0) });
        var list = HubBits.Scroll(b, 6, true); if (near.Count == 0) Ux.Text(list, m == ScanMode.Dark ? "The sensors have no power." : "Nothing in range.", 16, Ux.Muted);
        foreach (var c in near)
        {
            string id = Id(c); bool on = s.Target == id && id != ""; var col = SensorPlot.Of(c.Kind); var card = TermBits.Card(list, on ? TermBits.Look.Picked : TermBits.Look.Faint, null, new(14, 9)); var r = Ux.Row(card, 12);
            var k = c.Kind; r.AddChild(new Drawn { CustomMinimumSize = new(12, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => SensorPlot.Mark(d, new(6, 6), k, col, 10) });
            var nv = Ux.Col(r, 0); nv.SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(nv, c.Name, 17, k is "station" ? Ux.Strong : k is "field" or "wreck" ? Ux.Sub : col, 600);
            Ux.Text(nv, KindName(k) + (Math.Abs(c.Closing) < 1 || c.Dist > 1e8 ? "" : c.Closing > 0 ? $", closing {c.Closing:0} m/s" : $", opening {-c.Closing:0} m/s"), 13, Ux.Muted);
            var dl = Ux.Text(r, Dist(c.Dist), 17, Ux.Body); dl.HorizontalAlignment = HorizontalAlignment.Right; dl.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            var bt = Ux.Btn(r, on ? "Targeted" : "Target", on ? Ux.Kind.Ghost : Ux.Kind.Secondary, () => M.Send(new CShip("target", 0, id)), may && targets.Contains(id) && !on, 10, new(14, 8)); bt.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            if (s.Armed) Gunnery(r, s, c, may); DemandButton(r, s, c, may);   /* client/src/UiArms.cs, client/src/UiHails.cs */
        }
        if (s.Armed && may) { _body = b; try { GunneryFoot(s); } finally { _body = keep; } }
        if (OwnerOf(s) is { } owner && owner.Surveys.FirstOrDefault(x => x.Star == s.SysId) is { } v)
        {
            var card = TermBits.Card(b, TermBits.Look.Faint, null, new(16, 12)); var col = Ux.Col(card, 8); var r = Ux.Row(col, 14); Ux.Caps(r, "Survey of this system", 9, Ux.Muted, 0.16f).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            static string N(int n, string w) => $"{n} {w}{(n == 1 ? "" : "s")}"; Ux.Text(r, $"{N(v.Seen.Count, "world")} scanned · {v.Detail.Count} in detail · {v.Landed.Count} landed · {N(v.Caches, "cache")}", 14, Ux.Body).SizeFlagsHorizontal = SizeFlags.ExpandFill;
            Ux.Text(r, Cr(W.SurveyValue(v)), 16, Ux.Amber, 600);
            if (s.ScanBody >= 0 && s.ScanBody < W.Sys.Bodies.Count)
            {
                var sr = Ux.Row(col, 14); Ux.Caps(sr, "Detail scan · " + W.Sys.Bodies[s.ScanBody].Name, 9, SensorPlot.Green, 0.16f).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                sr.AddChild(new Drawn { CustomMinimumSize = new(0, 10), SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, Live = true, D = d => { var q = Aboard; if (q == null) return; float t = (float)Math.Clamp(q.ScanT / (World.DetailTime * (W.ScanOf(q) == ScanMode.Crew ? 1 : 1.5)), 0, 1); d.DrawRect(new(0, 0, d.Size.X - 48, 6), new("1c2430")); d.DrawRect(new(0, 0, (d.Size.X - 48) * t, 6), SensorPlot.Green); d.DrawString(Ux.Reg, new(d.Size.X - 40, 8), $"{t * 100:0}%", HorizontalAlignment.Left, -1, 14, SensorPlot.Green); } });
            }
            else if (World.Active(m)) Ux.Text(col, "No world scanned is near enough for a detail scan.", 13, Ux.Faint);
        }
    }, () => { var s = Aboard; return s == null ? "-" : $"{(int)(W.Now / 2)}|{W.ScanOf(s)}|{s.Target}|{s.ScanBody}|{s.Lock}|{s.Turret}|{ShipView.HailOn(W, s)?.Id}|{s.Stance}|{s.Due > 0}|{W.Bounties.Count}|{(Aboard is { } q ? string.Join(",", W.Contacts(q).Select(c => c.Id)) : "")}"; },
    top: h => { var s = Aboard; var m = s == null ? ScanMode.Dark : W.ScanOf(s); Ux.Caps(h, ModeWord(m), 20, World.Active(m) ? SensorPlot.Green : m == ScanMode.Passive ? SensorPlot.Cyan : Ux.Bad, 0.1f); Ux.Caps(h, $"Gain {World.Gain(m):0.00}", 16, Ux.Strong, 0.1f); }, brand: "", money: false, sub: Aboard?.Name ?? "");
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
