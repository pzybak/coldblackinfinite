using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The shipyard terminal, its Service tab (mockup TermYard): the ship in a bay here seen from above with her damage marked, her hull, fuel, air and water, the list of what is broken, and the services with their costs on the buttons.
/// Fitting is in TermYardFit.cs, Hulls in TermYardHulls.cs.</summary>
public partial class Ui
{
    List<TermTab> YardTabs(int on) => new() { new("Service", on == 0, Yard), new("Fitting", on == 1, YardFit), new("Hulls", on == 2, YardHulls) };
    string YardSig() => Bag() + Hold() + (W.ShipAt(P) is { } s ? $"{s.Slots[0].Module}{s.Slots[1].Module}{(int)s.Fuel}{(int)s.Air}{(int)s.Water}{s.Faults.Count}{s.Computers[0].Cpu.TierName}{(int)s.Hull}{string.Join(",", s.Guns)}{s.ShieldGen}{s.Bay}" : "" + W.Ships.Count + W.Ships.Count(x => x.Dock == DockState.Free))
        + P.Loan.Debt + P.Credits + P.Flies + P.Parts.Count + string.Join(",", P.Parts.Select(x => x.Id)) + _slot + _fitPick + _hull;

    void Yard() => Term("yard", "Shipyard", () =>
    {
        var s = W.ShipAt(P); if (s == null) { YardNoShip(); return; }
        var (a, b) = HubBits.Split(_body, 680, 32, 14, 10);
        var hd = Ux.Row(a, 12); Ux.Caps(hd, s.Name, 20, Ux.Strong, 0.06f); Ux.Text(hd, W.BayOf(s).Name, 15, Ux.Muted);
        ShipPlan(a, s); HubBits.Fill(a);
        var gs = Ux.Row(a, 18); TermBits.Gauge(gs, "Hull", s.Hull / 100, s.Hull >= 90 ? Ux.Good : s.Hull >= 50 ? Ux.Hot : Ux.Bad); TermBits.Gauge(gs, "Fuel", s.Fuel / s.FuelMax, Ux.Amber); TermBits.Gauge(gs, "Air", s.Air / s.AirMax, Ux.Info); TermBits.Gauge(gs, "Water", s.Water / s.WaterMax, Ux.Info);
        // what is broken
        HubBits.Head(b, "Damage"); var list = Kept(HubBits.Scroll(b, 0, true), "damage");
        foreach (var f in s.Faults)
        {
            var pc = new PanelContainer(); pc.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = 12, ContentMarginBottom = 12 }); list.AddChild(pc);
            var r = Ux.Row(pc, 14); var v = HubBits.Lines(r, 2); TermBits.Trim(Ux.Text(v, f.Label, 16, TermBits.Row)); Ux.Text(v, f.Room >= 0 && f.Room < s.Def.Rooms.Count ? s.Def.Rooms[f.Room].Name : "", 13, Ux.Faint);
            var col = FaultCol(f); r.AddChild(new Drawn { CustomMinimumSize = new(10, 10), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => d.DrawCircle(new(5, 5), 5, col) });
        }
        // the services, their costs on the buttons
        int u = (int)Math.Ceiling(s.FuelMax - s.Fuel), fc = u * W.FuelAt(P, Sid), rc = W.YardCost(P, s, Sid); bool topUp = u > 0 || s.Air < s.AirMax - 0.5 || s.Water < s.WaterMax - 0.5;
        var two = Ux.Row(b, 8); TermBits.Pay(two, "Fill up", u > 0 ? fc : -1, Ux.Kind.Secondary, () => M.Send(new CTrade("fuel")), topUp); TermBits.Pay(two, "Repair", rc, Ux.Kind.Secondary, () => M.Send(new CTrade("repair")), rc > 0);
        var both = Ux.Row(b, 0); TermBits.Pay(both, "Both", fc + rc, Ux.Kind.Grad, () => { M.Send(new CTrade("fuel")); M.Send(new CTrade("repair")); }, u > 0 && rc > 0);
    }, YardSig, YardTabs(0));

    /// <summary>A fault's colour on the plan and in the list: a breach or a broken machine red, a cut line orange.</summary>
    static Color FaultCol(Fault f) => f.Kind is "cable" or "duct" or "data" ? Ux.Hot : Ux.Bad;
    /// <summary>The ship from above, nose to the left: her outline, each room with its name, and a dot where each fault is.</summary>
    void ShipPlan(VBoxContainer p, Ship s)
    {
        var rooms = s.Def.Rooms; if (rooms.Count == 0) return; double z0 = rooms.Min(r => r.Box.Min.Z), z1 = rooms.Max(r => r.Box.Max.Z), x0 = rooms.Min(r => r.Box.Min.X), x1 = rooms.Max(r => r.Box.Max.X);
        const float W_ = 680, H_ = 300; float k = (float)Math.Min((W_ - 120) / (z1 - z0), (H_ - 60) / (x1 - x0)); float L = (float)(z1 - z0) * k, B = (float)(x1 - x0) * k, ox = (W_ - L) / 2 + 10, oy = (H_ - B) / 2;
        Vector2 At(double z, double x) => new(ox + (float)(z - z0) * k, oy + (float)(x - x0) * k);
        var faults = s.Faults.Select(f => (at: At(f.Pos.Z, f.Pos.X), c: FaultCol(f))).ToList(); var names = rooms.Select(r => (r.Name, a: At(r.Box.Min.Z, r.Box.Min.X), b: At(r.Box.Max.Z, r.Box.Max.X))).ToList();
        p.AddChild(new Drawn { CustomMinimumSize = new(W_, H_), D = d =>
        {
            float l = ox - 34, r = ox + L + 26, t = oy - 12, bt = oy + B + 12, mid = (t + bt) / 2, nose = Mathf.Min(70, L * 0.16f);
            var hull = new List<Vector2>(); for (int i = 0; i <= 16; i++) { float an = Mathf.Pi / 2 + Mathf.Pi * i / 16; hull.Add(new(l + nose + Mathf.Cos(an) * nose, mid - Mathf.Sin(an) * (bt - t) / 2)); }
            hull.Reverse(); hull.InsertRange(0, new Vector2[] { new(r - 30, t), new(r, t + 22), new(r, bt - 22), new(r - 30, bt) }); var loop = hull.Append(new(r - 30, t)).ToArray();
            d.DrawColoredPolygon(hull.ToArray(), new("101820")); d.DrawPolyline(loop, new("4a5a6c"), 1.6f, true);
            foreach (var (n, a, b) in names) { var rc = new Rect2(a, b - a); if (rc.Size.X < 6 || rc.Size.Y < 6) continue; d.DrawRect(rc, Ux.Line, false, 1); if (Ux.Reg.GetStringSize(n, HorizontalAlignment.Left, -1, 12).X < rc.Size.X - 6 && rc.Size.Y > 26) d.DrawString(Ux.Reg, new(rc.Position.X, rc.End.Y - 8), n, HorizontalAlignment.Center, rc.Size.X, 12, Ux.Faint); }
            foreach (var (at, c) in faults) { d.DrawCircle(at, 11, Ux.A(c, 0.18f)); d.DrawCircle(at, 5, c); }
        } });
    }
    /// <summary>No ship of the player's in a bay here: where she is, and what the yard can do about it (a replacement on the debt, a tow).</summary>
    void YardNoShip()
    {
        var v = Ux.Col(_body, 14); v.CustomMinimumSize = new(680, 0); v.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; var mine = W.Ships.FirstOrDefault(x => x.Owner == P.Id && !x.Destroyed);
        if (mine == null)
        {
            if (P.Policies.FirstOrDefault(x => x.Lost >= 0 && !x.Void) is { } cl) Ux.Para(v, $"Pell & Okafor hold a policy on {cl.Name}. At the credit office, the excess of {Cr(cl.Excess)} has her rebuilt at {W.Site(cl.Station)?.Name ?? cl.Station}.", 16, Ux.Good);
            Ux.Para(v, "Your ship is gone. Pell & Okafor will underwrite a replacement Kestrel against your existing debt.", 16, Ux.Body); var r = Ux.Row(v, 0); TermBits.Pay(r, "Issue a replacement", World.NewShipFee, Ux.Kind.Grad, () => M.Send(new CTrade("newship")), true, "", 10, " onto the debt").SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        }
        else if (mine.Dock == DockState.Stored && mine.DockedAt == Sid) Ux.Para(v, "Your ship is in storage below. Ask for it at the berth desk.", 16, Ux.Body);
        else if (mine.Dock == DockState.Free) { Ux.Para(v, $"Your ship is adrift, {(mine.Pos - W.SiteNow[Sid].pos).Length / 1000:#,0} km out. Ansel Freight can bring it in.", 16, Ux.Body); var r = Ux.Row(v, 0); TermBits.Pay(r, "Tow it here", World.RescueFee, Ux.Kind.Grad, () => M.Send(new CTrade("rescue")), true, "", 10, " onto the debt").SizeFlagsHorizontal = SizeFlags.ShrinkBegin; }
        else Ux.Para(v, $"Your ship is berthed at {W.Site(mine.DockedAt)?.Name}.", 16, Ux.Body);
    }
}
