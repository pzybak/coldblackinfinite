using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Contracts tab: the contracts held, with the loan pinned at the top, and the chosen one in detail: its client, the way there, pay, time, cargo and standing in a row of tiles, and Set course, Track on HUD, Abandon.</summary>
public partial class Ui
{
    /// <summary>The contract shown in detail: its id, or "loan".</summary>
    string _pick = "";
    /// <summary>The contract the HUD shows in short, picked with Track on HUD; empty for none.</summary>
    public string HudJob = "";
    const string Teal = "6fd0c0";
    /// <summary>A kind of job, as one word over its title.</summary>
    static string KindWord(Contract c) => c.Kind switch { "salvage" => "Recovery", "haul" or "freight" => "Haul", "supply" => "Supply", "survey" => "Survey", "explore" => "Exploration", "patrol" => "Patrol", "clear" => "Bounty", "assay" => "Assay", "stake" => "Claim", "courier" => "Courier", "pickup" => "Pickup", "passage" => "Passage", "return" => "Return", "rover" => "Rover hire", _ => c.Kind.Length > 0 ? char.ToUpper(c.Kind[0]) + c.Kind[1..] : "Contract" };
    /// <summary>A contract's title without where it goes (that is said once, under it) and without its client (whose logo is beside it): "Haul 14 spirits".</summary>
    public string ShortTitle(Contract c)
    {
        var t = c.Title; int colon = t.IndexOf(": "); if (colon > 0 && t.StartsWith("For ")) { t = t[(colon + 2)..]; t = char.ToUpper(t[0]) + t[1..]; colon = t.IndexOf(": "); }
        int from = colon > 0 ? colon + 2 : 0, cut = t.Length; foreach (var w in new[] { " to ", " from ", " at ", " in ", ", ", " down to ", " up to " }) { int k = t.IndexOf(w, from, StringComparison.Ordinal); if (k > 0 && k < cut) cut = k; }
        t = t[..cut]; foreach (var n in new[] { c.To, c.Site }.Where(x => x != "").Select(W.NameOf)) if (t.EndsWith(" for " + n)) t = t[..^(n.Length + 5)];
        return System.Text.RegularExpressions.Regex.Replace(t, @"(\d+)x (\w)", m => m.Groups[1].Value + " " + char.ToLowerInvariant(m.Groups[2].Value[0]));
    }
    /// <summary>Where a contract takes you next: the wreck or ground to work first, else where it is handed in.</summary>
    string Next(Contract c) => c.Kind is "salvage" or "survey" or "patrol" or "clear" or "assay" or "stake" && !W.Done(P, c) ? c.Site : c.To;
    /// <summary>The client's logo in a sunken square.</summary>
    void Logo(Container p, string client, float size, float mark)
    {
        var t = Ux.Tile(p, size); var b = Art.Of(client); Color L(string h) { var c = new Color(h); return c; } var bg = L(b.Bg); var fg = L(b.Fg); var main = bg.Luminance > fg.Luminance ? bg : fg; var acc = L(b.Accent);
        var pen = new Pen { CustomMinimumSize = new(size, size), MouseFilter = MouseFilterEnum.Ignore, TextureFilter = TextureFilterEnum.LinearWithMipmaps, D = q => Art.Mark(q, b, (size - mark) / 2, (size - mark) / 2, mark, main, acc) }; t.AddChild(pen); t.TooltipText = client; t.MouseFilter = MouseFilterEnum.Pass;
    }
    /// <summary>Jumps for your ship to the contract's system and the fuel they burn, or null in this system.</summary>
    (int n, double ly, double fuel)? Far_(Contract c) { var k = c.FarSys; if (k == "" || k == W.SysHere || c.Kind == "explore" && W.SysHere == c.Site) return null; var j = W.JumpsFor(W.Mine(P), c); double ly = W.StarOf(W.SysHere).To(W.StarOf(k)); return j is { } q ? (q.jumps, ly, q.fuel) : (0, ly, 0); }
    /// <summary>How much of the work is done, 0 to 1, as far as can be counted.</summary>
    double Progress(Contract c) => W.Done(P, c) ? 1 : c.Kind switch { "supply" => c.Qty > 0 ? Math.Min(1, (double)W.Have(P, c.Good) / c.Qty) : 0, "survey" or "assay" => c.Qty + c.Got > 0 ? (double)c.Got / Math.Max(1, c.Qty + (c.Kind == "survey" ? c.Got : 0)) : 0, "freight" => c.Qty > 0 ? (double)c.Got / c.Qty : 0, _ => c.Loaded ? 0.5 : 0 };

    public void Contracts() => Show("contracts", "Contracts", 0, 0, () =>
    {
        var jobs = P.Jobs.OrderBy(c => c.Expires).ToList(); bool loan = P.Loan.Debt > 0; if (_pick == "loan" && !loan || _pick != "loan" && jobs.All(c => c.Id != _pick)) _pick = jobs.FirstOrDefault()?.Id ?? (loan ? "loan" : "");
        var (a, b) = HubSplit(520, 12, 22);
        var head = Ux.Row(a, 4); Ux.Caps(head, $"Held {jobs.Count} / 5"); Ux.Spring(head); for (int i = 0; i < 5; i++) { bool on = i < jobs.Count; head.AddChild(new Drawn { CustomMinimumSize = new(26, 6), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => { if (on) d.DrawRect(new(-2, -2, 30, 10), Ux.A(Ux.Amber, 0.15f)); d.DrawRect(new(0, 0, 26, 6), on ? Ux.Amber : Ux.Soft); } }); }
        if (loan)
        {   // the loan, pinned
            var l = P.Loan; var box = Ux.Item(a, true, () => { _pick = "loan"; Refill(); }, new Color(Teal)); if (_pick == "loan") ((CutBox)box.GetThemeStylebox("panel")).Edge = Ux.A(new Color(Teal), 0.7f); var r = Ux.Row(box, 16); Logo(r, l.Lender, 48, 30);
            var v = Ux.Col(r, 0); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; var t = Ux.Row(v, 10); Ux.Text(t, "Repay the loan", 18, Ux.Strong, 600); Ux.Chip(t, "Loan", new Color(Teal)); Ux.Text(v, $"{Ux.Cr(l.Debt)} owed · {Payments(l)}", 15, Ux.Muted);
            var rt = Ux.Col(r, 2); rt.Alignment = BoxContainer.AlignmentMode.Center; var due = Ux.Money(rt, l.Payment, 18, l.Missed > 0 ? Ux.Bad : Ux.Hot, 600, " due", 15); due.Alignment = BoxContainer.AlignmentMode.End; var tm = Ux.IconText(rt, "clock", Ux.Span(l.NextDue - W.Now), 15, Ux.Body, 14); tm.Alignment = BoxContainer.AlignmentMode.End;
        }
        foreach (var c in jobs)
        {
            bool on = c.Id == _pick; var box = Ux.Item(a, on, () => { _pick = c.Id; Refill(); }); var r = Ux.Row(box, 16); Logo(r, c.Client, 48, 30);
            var v = Ux.Col(r, 0); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; var t = Ux.Text(v, ShortTitle(c), 18, Ux.Strong, 600); t.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; t.CustomMinimumSize = new(1, 0);
            var far = Far_(c); Ux.Text(v, $"{W.NameOf(Next(c))} · {(far is { } f ? f.n > 0 ? $"{f.n} jump{(f.n == 1 ? "" : "s")}" : W.StarOf(c.FarSys).Name : "this system")}", 15, Ux.Muted).TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis;
            var rt = Ux.Col(r, 2); double left = c.Expires - W.Now; Ux.Money(rt, c.Pay, 18, Ux.Amber, 600, "", 15).Alignment = BoxContainer.AlignmentMode.End; Ux.IconText(rt, "clock", Ux.Span(left), 15, left < 6 * 3600 ? Ux.Bad : on ? Ux.Body : Ux.Muted, 14).Alignment = BoxContainer.AlignmentMode.End;
        }
        if (_pick == "loan") LoanDetail(b); else if (jobs.FirstOrDefault(c => c.Id == _pick) is { } pc) Detail(b, pc);
    }, () => Bag() + Hold() + (int)(W.Now / 10) + _pick + P.Loan.Debt + P.Loan.Missed + string.Join(",", P.Tracked) + string.Join(",", W.Ships.Where(s => s.Owner == P.Id).Select(s => s.Target + s.Dock + s.JumpDest)) + string.Join(",", P.Jobs.Select(c => c.Id + c.Got + c.Loaded)));
    /// <summary>"2 of 30 payments" for the starter loan (48,000 owed at the start), "12 payments left" for a financed ship.</summary>
    static string Payments(Loan l) { int left = (int)Math.Ceiling(l.Debt / Math.Max(1, l.Payment)); if (!l.Starter) return $"{left} payment{(left == 1 ? "" : "s")} left"; int all = (int)Math.Ceiling(new Loan().Debt / Math.Max(1, l.Payment)); return $"{Math.Max(0, all - left)} of {all} payments"; }

    /// <summary>The chosen contract: client and kind, the way there, the four tiles, how far along it is, and what to do.</summary>
    void Detail(VBoxContainer b, Contract c)
    {
        var ship = W.Mine(P); string? here = W.StationOf(P); bool reach = W.RoomOf(P).ship != null || W.ShipAt(P) != null; string next = Next(c); var far = Far_(c);
        var hd = Ux.Row(b, 20); Logo(hd, c.Client, 76, 48); var hv = Ux.Col(hd, 4); hv.SizeFlagsHorizontal = SizeFlags.ExpandFill; hv.SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Caps(hv, $"{KindWord(c)} · {c.Client}", 11, Ux.Info);
        var title = Ux.Text(hv, ShortTitle(c), Ux.Sz.Title, Ux.Strong, 600); title.AutowrapMode = TextServer.AutowrapMode.WordSmart; title.CustomMinimumSize = new(1, 0);
        var way = Ux.Col(b, 8); var line = Ux.Row(way, 12); Ux.Text(line, here != null ? W.NameOf(here) : ship != null && W.RoomOf(P).ship == ship && ship.Dock == DockState.Docked ? W.NameOf(ship.DockedAt) : W.StarOf(W.SysHere).Name, 16, Ux.Strong, 600);
        int dots = far?.n ?? 0; line.AddChild(new Drawn { SizeFlagsHorizontal = SizeFlags.ExpandFill, CustomMinimumSize = new(40, 12), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => { float w = d.Size.X, y = d.Size.Y / 2; d.DrawLine(new(0, y), new(w, y), Ux.Amber, 1); for (int i = 1; i <= dots; i++) { float x = w * i / (dots + 1); var q = new[] { new Vector2(x, y - 7), new(x + 7, y), new(x, y + 7), new(x - 7, y), new(x, y - 7) }; d.DrawColoredPolygon(q[..4], Ux.Seg); d.DrawPolyline(q, Ux.Amber, 2, true); } } });
        Ux.Text(line, W.NameOf(next), 16, Ux.Strong, 600);
        if (W.WhereIs(next) is { Length: > 0 } there) Ux.Text(way, $"{W.NameOf(next)}: {there}", 15, Ux.Info);   /* which world and which system, so a wreck is never just a name */
        if (next != c.To && c.To != "") Ux.Text(way, $"Then hand in at {W.NameOf(c.To)}{(c.To != c.From ? ", " + W.WhereIs(c.To) : "")}", 15, Ux.Info);   /* the second leg, so where the job came from is never lost */
        Ux.Text(way, far is { } f ? (f.n > 0 ? $"{f.n} jump{(f.n == 1 ? "" : "s")} · {f.ly:0.0} ly · {f.fuel:0} fuel" : $"{W.StarOf(c.FarSys).Name} · {f.ly:0.0} ly · beyond your ship's reach") : ship == null ? "this system" : $"this system · {Ux.Dist((W.PosOf(next) - ship.Pos).Length)}", 15, Ux.Muted); if (c.From != "" && c.From != next) Ux.Text(way, $"Posted at {W.NameOf(c.From)}, {W.WhereIs(c.From)}", 15, Ux.Muted);
        var tb = Ux.Col(b, 12); var tiles = new GridContainer { Columns = 4 }; tiles.AddThemeConstantOverride("h_separation", 10); tb.AddChild(tiles); double left = c.Expires - W.Now;
        string cargo = c.Kind == "salvage" ? "1 unit" : c.Good != "" && c.Qty > 0 && c.Kind is not ("assay" or "survey") ? $"{c.Qty} unit{(c.Qty == 1 ? "" : "s")}" : c.Kind == "passage" ? $"{c.Qty} aboard" : "—";
        Tile(tiles, "credit", "Pay", Ux.Cr(c.Pay), Ux.Amber); Tile(tiles, "clock", "Time left", Ux.Span(left), left < 6 * 3600 ? Ux.Bad : Ux.Strong); Tile(tiles, "cargo", "Cargo", cargo, cargo == "—" ? Ux.Faint : Ux.Strong);
        Tile(tiles, "standing", c.Faction != "" ? $"Standing with {Civ.Of(c.Faction).Short}" : "Standing", c.Faction != "" ? $"+{Civ.FactionJobRep:0}" : "—", c.Faction != "" ? Ux.Good : Ux.Faint);
        Ux.Bar(tb, () => M.W == null || !P.Jobs.Contains(c) ? 0 : (float)Progress(c), 4); b.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill });
        var acts = Ux.Row(b, 12); bool farGo = far != null; bool set = farGo ? ship?.JumpDest == c.FarSys : ship?.Target == next; var pad = new Vector2(24, 16);
        var go = Ux.Btn(acts, set ? "Course set" : "Set course", Ux.Kind.Primary, () => M.Send(farGo ? new CShip("course", 0, c.FarSys) : new CShip("target", 0, next)), reach && !set && here != next && (farGo || c.Kind != "explore"), 12, pad); go.CustomMinimumSize = new(0, 50);
        bool tracked = HudJob == c.Id; var tr = Ux.Btn(acts, tracked ? "On HUD" : "Track on HUD", Ux.Kind.Secondary, () => { HudJob = tracked ? "" : c.Id; Contracts(); }, true, 12, pad);   /* one contract shown on the HUD, in short (client/src/HudLook.cs) */ tr.CustomMinimumSize = new(0, 50); if (tracked) foreach (var s in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) tr.AddThemeColorOverride(s, Ux.Light);
        Ux.Spring(acts); var (cost, back) = W.QuitCost(P, c);
        Ux.Btn(acts, "Abandon", Ux.Kind.Danger, () => Confirm("Abandon this contract?", back ? $"The cargo goes back to {c.Client}. They charge {Cr(cost)}." : c.Kind == "haul" ? $"You pay {Cr(cost)} for the cargo and keep it. Back at {W.FarName(c.From)} they would take it back for a small fee." : $"{c.Client} charges {Cr(cost)}.", () => { M.Send(new CTrade("quit", c.Id)); Contracts(); }, Contracts), true, 12, pad).CustomMinimumSize = new(0, 50);
    }
    /// <summary>A stat tile: icon and value, its name on hover.</summary>
    static void Tile(Container p, string icon, string name, string v, Color c)
    {
        var pc = new PanelContainer { TooltipText = name, SizeFlagsHorizontal = SizeFlags.ExpandFill }; var sb = new StyleBoxFlat { BgColor = Ux.A(Colors.White, 0.03f), BorderColor = Ux.Line }; sb.SetBorderWidthAll(1); sb.ContentMarginLeft = sb.ContentMarginRight = 12; sb.ContentMarginTop = sb.ContentMarginBottom = 14; pc.AddThemeStyleboxOverride("panel", sb); p.AddChild(pc);
        var r = Ux.Row(pc, 10); Ux.Glyph(r, icon, 24, c, 1.8f); Ux.Text(r, v, 21, c, 600);
    }
    /// <summary>The loan, chosen: its lender, what is due and when, and the way to the lender's office.</summary>
    void LoanDetail(VBoxContainer b)
    {
        var l = P.Loan; var hd = Ux.Row(b, 20); Logo(hd, l.Lender, 76, 48); var hv = Ux.Col(hd, 4); hv.SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Caps(hv, $"Loan · {l.Lender}", 11, new Color(Teal)); Ux.Text(hv, "Repay the loan", Ux.Sz.Title, Ux.Strong, 600);
        Ux.Text(b, l.Standing, 15, l.Missed > 0 ? Ux.Bad : Ux.Muted);
        var tiles = new GridContainer { Columns = 4 }; tiles.AddThemeConstantOverride("h_separation", 10); b.AddChild(tiles); Tile(tiles, "credit", "Due", Ux.Cr(l.Payment), l.Missed > 0 ? Ux.Bad : Ux.Hot); Tile(tiles, "clock", "Time left", Ux.Span(l.NextDue - W.Now), Ux.Strong); Tile(tiles, "credit", "Owed", Ux.Cr(l.Debt), Ux.Strong);
        b.AddChild(new Control { SizeFlagsVertical = SizeFlags.ExpandFill }); var ship = W.Mine(P); bool reach = W.RoomOf(P).ship != null || W.ShipAt(P) != null; bool near = l.Station != "" && StarSystem.SystemOf(l.Station) == W.SysHere && W.StationOf(P) != l.Station;
        var acts = Ux.Row(b, 12); Ux.Btn(acts, near && ship?.Target == l.Station ? "Course set" : "Set course", Ux.Kind.Primary, () => M.Send(new CShip("target", 0, l.Station)), reach && near && ship?.Target != l.Station, 12, new(24, 16)).CustomMinimumSize = new(0, 50);
    }
}
