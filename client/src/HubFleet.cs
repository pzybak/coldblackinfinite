using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hub's Fleet tab: the crew of the ship's trip with their shares of what she earns (the owner raises and lowers them; a change waits for her next departure), the player's ships wherever they are,
/// and the convoy: where it is bound, each ship's drive, and asking any player's ship in, leaving or disbanding.</summary>
public partial class Ui
{
    /// <summary>The colours of the shares bar, a member each.</summary>
    static readonly Color[] ShareCols = { new("f0a640"), new("7fb8e0"), new("9fd18a"), new("c04a8a"), new("5fd0c0"), new("e8c46a"), new("e0605a"), new("b3bfcd") };

    public void Fleet() => Show("fleet", "Fleet", 0, 0, () =>
    {
        HubBits.Icons(); HubBits.Shut(); var (a, b) = HubBits.Split(_body, 520, 36, 12, 14); FleetCrew(a); FleetShips(a); FleetConvoy(b, Syn);
        HubKeys((Binds.Label("followauto"), "follow the leader"), (Binds.Label("jumpauto"), "jump autopilot"));
    }, FleetSig);
    string FleetSig()
    {
        var v = Syn; var s = W.CrewShip(P) ?? W.Mine(P); var cv = v.Convoy;
        return $"{s?.Id}{s?.Away}|{string.Join(",", s?.Hands ?? new())}|{string.Join(",", s?.Shares.Select(x => x.Key + x.Value) ?? Array.Empty<string>())}|{string.Join(",", s?.Split.Select(x => x.Key + x.Value) ?? Array.Empty<string>())}|{string.Join(",", W.FleetFor(P).Select(c => $"{c.Id}{c.State}{c.Place}{c.Bay}{(int)c.Hull}{c.Ferry?.To}"))}"
            + $"|{cv?.Lead}{string.Join(",", cv?.Ships ?? new())}{cv?.Held}{(int)Math.Ceiling(cv?.Count ?? -1)}{(cv == null ? "" : W.LeadOf(cv)?.JumpDest)}|{string.Join(",", cv?.Ships.Select(id => W.Ship_(id) is { } x ? $"{x.Jumping}{(int)(x.JumpT * 4)}{x.Dock}" : "") ?? Array.Empty<string>())}|{string.Join(",", v.ConvoyAsks.Select(x => x.Id))}|{(int)(W.Now / 60)}";
    }
    /// <summary>A hull's name with her own: Kestrel "Iron Duck".</summary>
    static string Called(string model, string name) => $"{HullDef.Of(model).Name} \u201c{name}\u201d";

    /// <summary>The crew of the trip of the ship this player shares (or their own), each with the share in force and the one waiting for her next departure.</summary>
    void FleetCrew(VBoxContainer a)
    {
        var s = W.CrewShip(P) ?? W.Mine(P); var hd = Ux.Row(a, 8); HubBits.Head(hd, s == null ? "Crew" : $"Crew · {Called(s.Model, s.Name)}"); if (s == null) return;
        Ux.Spring(hd); if (s.Away && s.Dock == DockState.Free) Ux.IconText(hd, "padlock", "locked since departure", 14, Ux.Good, 13, 6, 400, 2.2f);
        bool own = s.Owner == P.Id; var ids = new[] { s.Owner }.Concat(s.Hands.Where(h => h != s.Owner)).Distinct().ToList(); var pending = World.Pending(s);
        int Of(Dictionary<string, int> d, string id) => Math.Clamp(d.GetValueOrDefault(id, 1), 0, World.MostShare); int now = ids.Sum(id => Of(s.Split, id)), next = pending == null ? 0 : ids.Sum(id => Of(pending, id));
        string Pc(int n, int all) => all > 0 ? $"{Math.Round(100.0 * n / all):0}%" : "0%";
        foreach (var id in ids)
        {
            var q = W.Who(id); bool self = id == P.Id; var box = Ux.Item(a, false, null, null, new(14, 12)); var r = Ux.Row(box, 14); HubBits.Dot(r, q?.Online ?? false);
            var t = HubBits.Lines(r); Ux.Text(t, self ? "You" : q?.Name ?? "?", 18, self ? Ux.Light : Ux.Strong, 600); Ux.Text(t, FleetSeat(s, q), 14, Ux.Muted);
            var right = Ux.Col(r, 0); right.SizeFlagsVertical = SizeFlags.ShrinkCenter; var nl = Ux.Text(right, Pc(Of(s.Split, id), now), 22, Ux.Amber, 600); nl.HorizontalAlignment = HorizontalAlignment.Right;
            if (pending != null && Pc(Of(pending, id), next) != Pc(Of(s.Split, id), now)) { var pl = Ux.Text(right, $"\u2192 {Pc(Of(pending, id), next)} next trip", 13, Ux.Hot); pl.HorizontalAlignment = HorizontalAlignment.Right; }
            if (!own) continue; int n = Of(s.Shares, id); var pm = Ux.Col(r, 4); pm.SizeFlagsVertical = SizeFlags.ShrinkCenter;
            foreach (var (sign, d) in new[] { ("+", 1), ("\u2212", -1) }) { var bt = Ux.Btn(pm, sign, Ux.Kind.Secondary, () => M.Send(new CSyn("pay", id, "", n + d)), d > 0 ? n < World.MostShare : n > 0, 14, Vector2.Zero, 0); bt.CustomMinimumSize = new(30, 22); bt.AddThemeFontOverride("font", Ux.Reg); }
        }
        var bar = new Drawn { CustomMinimumSize = new(0, 10), SizeFlagsHorizontal = SizeFlags.ExpandFill };
        var shares = ids.Select(id => Of(s.Split, id)).ToList(); bar.D = d => { float x = 0, w = d.Size.X - 2 * Math.Max(0, shares.Count(z => z > 0) - 1); int all = Math.Max(1, shares.Sum()); for (int i = 0; i < shares.Count; i++) { if (shares[i] <= 0) continue; float bw = w * shares[i] / all; d.DrawRect(new(x, 0, bw, 10), ShareCols[i % ShareCols.Length]); x += bw + 2; } };
        HubBits.Gap(a, 0); a.AddChild(bar);
    }
    /// <summary>Where somebody is aboard her: the pilot seat, the sensor station, a room's name, or the station she is at.</summary>
    string FleetSeat(Ship s, Player? q)
    {
        if (q == null) return ""; var (on, room) = W.RoomOf(q); string where = on != s ? (W.StationOf(q) is { } st ? W.NameOf(st) : "away from her") : q.Seated ? "Pilot seat" : q.AtSensors ? "Sensor station" : room >= 0 && room < s.Def.Rooms.Count ? s.Def.Rooms[room].Name : "Aboard";
        return q.Id == s.Owner ? $"{where} · owner" : where;
    }
    /// <summary>Every ship of the player's, wherever she is, as the server tells it.</summary>
    void FleetShips(VBoxContainer a)
    {
        var l = W.FleetFor(P); if (l.Count == 0) return; HubBits.Gap(a, 6); var hd = Ux.Row(a, 8); HubBits.Head(hd, "Ships"); Ux.Spring(hd); Ux.Text(hd, $"{l.Count}", 13, Ux.Faint); var list = HubBits.Scroll(a, 8);
        foreach (var c in l)
        {
            bool cur = c.Id == W.Mine(P)?.Id; var box = Ux.Item(list, cur, null, null, new(14, 10)); var r = Ux.Row(box, 12); Ux.Glyph(r, "ship", 17, cur ? Ux.Light : Ux.Sub);
            var t = HubBits.Lines(r); Ux.Text(t, Called(c.Model, c.Name), 16, Ux.Strong, 600); string sys = c.Sys != "" && c.Sys != W.SysHere && c.State != MateState.Jumping ? $", {W.StarOf(c.Sys).Name}" : "";
            string where = c.Ferry is { } f ? $"On her way to {W.NameOf(f.To)} · {Ux.Span(f.Eta - W.Now)}" : c.State switch { MateState.Docked => c.Bay >= 0 ? $"In bay {c.Bay + 1} at {c.Place}{sys}" : $"In storage at {c.Place}{sys}", MateState.Landed => $"Landed at {c.Place}{sys}", MateState.Jumping => $"Bound for {c.Place}", MateState.Cruising => $"In supercruise, {c.Place}", _ => $"Flying, {c.Place}" };
            Ux.Text(t, where, 13, Ux.Muted); if (c.Clamped) Ux.Glyph(r, "lock", 15, Ux.Bad).TooltipText = "Clamped"; Ux.Text(r, $"{c.Hull:0}%", 14, c.Hull < 50 ? Ux.Bad : Ux.Muted).TooltipText = "Hull";
        }
    }
    /// <summary>The convoy: its course, its ships and their drives; asking a ship in, leaving or disbanding. Not in one: invitations, and forming one.</summary>
    void FleetConvoy(VBoxContainer b, SynView v)
    {
        var cv = v.Convoy; var mine = W.Mine(P); var hd = Ux.Row(b, 8); HubBits.Head(hd, "Convoy"); Ux.Spring(hd);
        if (cv == null)
        {
            foreach (var ask in v.ConvoyAsks)
            {
                var box = Ux.Item(b, false, null, null, new(14, 12)); var r = Ux.Row(box, 14); Ux.Glyph(r, "ship", 17, Ux.Sub); var t = HubBits.Lines(r); Ux.Text(t, ask.By, 16, Ux.Strong, 600); Ux.Text(t, ask.Name, 13, Ux.Muted);
                HubBits.Small(r, "Join", Ux.Kind.Grad, () => M.Send(new CSyn("cjoin", ask.Id)), mine != null).SizeFlagsVertical = SizeFlags.ShrinkCenter; HubBits.Small(r, "Decline", Ux.Kind.Danger, () => M.Send(new CSyn("cdecline", ask.Id))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            }
            HubBits.Fill(b); var f = Ux.Row(b, 10); HubBits.Big(f, "Form a convoy", Ux.Kind.Secondary, () => M.Send(new CSyn("convoy")), mine != null).CustomMinimumSize = new(0, 46); return;
        }
        bool lead = cv.Lead == P.Id; Ux.Text(hd, $"{(lead ? "You lead" : $"Led by {W.Who(cv.Lead)?.Name ?? "?"}")} · {cv.Ships.Count} ship{(cv.Ships.Count == 1 ? "" : "s")}", 15, Ux.Sub);
        // where it is bound
        var ls = W.LeadOf(cv); string dest = ls is { JumpDest.Length: > 0 } ? W.StarOf(ls.JumpDest).Name : ""; var legs = mine != null && dest != "" ? W.ConvoyRoute(cv, mine) : null;
        var card = Ux.Item(b, true, null, Ux.Amber, new(18, 16)); var cr = Ux.Row(card, 18); Ux.Glyph(cr, "aim", 28, Ux.Light, 1.6f); var ct = HubBits.Lines(cr); Ux.Text(ct, dest == "" ? "\u2014" : dest, 20, dest == "" ? Ux.Muted : Ux.Strong, 600);
        var sub = new List<string>(); if (legs != null) sub.Add($"{legs.Count} jump{(legs.Count == 1 ? "" : "s")}"); if (cv.Held != "") sub.Add(cv.Held); if (sub.Count > 0) { var sl = Ux.Text(ct, string.Join(" · ", sub), 15, Ux.Muted); sl.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; sl.CustomMinimumSize = new(1, 0); }
        var jc = Ux.Col(cr, 0); jc.SizeFlagsVertical = SizeFlags.ShrinkCenter; var jl = Ux.Caps(jc, "Jump in", 10, Ux.Muted, 0.14f); jl.HorizontalAlignment = HorizontalAlignment.Right;
        var jn = Ux.Text(jc, cv.Count >= 0 ? $"{Math.Ceiling(cv.Count):0}" : "\u2014", 30, Ux.Light, 700); jn.HorizontalAlignment = HorizontalAlignment.Right; jn.AddThemeColorOverride("font_shadow_color", Ux.A(Ux.Amber, 0.25f)); jn.AddThemeConstantOverride("shadow_outline_size", 8); jn.AddThemeConstantOverride("shadow_offset_x", 0); jn.AddThemeConstantOverride("shadow_offset_y", 0);
        // the ships
        var own = v.Syn; var list = HubBits.Scroll(b, 0);
        for (int i = 0; i < cv.Ships.Count; i++)
        {
            var s = W.Ship_(cv.Ships[i]); var pc = new PanelContainer(); pc.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = new("1c2530"), BorderWidthBottom = 1, ContentMarginTop = 6, ContentMarginBottom = 6, ContentMarginLeft = 2, ContentMarginRight = 2 }); list.AddChild(pc);
            var r = Ux.Row(pc, 14); var n = Ux.Text(r, $"{i + 1}", 16, Ux.Faint); n.CustomMinimumSize = new(16, 0);
            var t = HubBits.Lines(r); Ux.Text(t, s == null ? "Out of sight" : Called(s.Model, s.Name), 16, Ux.Strong, 600);
            if (s != null)
            {
                var wr = Ux.Row(t, 8); Ux.Text(wr, s.Owner == P.Id ? "you" : W.Who(s.Owner)?.Name ?? "?", 14, Ux.Muted);
                if (W.SynCardOf(s.Owner) is { } card2) { bool ours = own != null && card2.Id == own.Id; Ux.Chip(wr, card2.Name, ours ? Ux.Amber : Ux.Info, 8); } else if (own != null && own.Members.Any(m => m.Id == s.Owner)) Ux.Chip(wr, own.Name, Ux.Amber, 8);
            }
            float charge = s == null ? 0 : s.Jumping == 1 ? (float)Math.Min(1, s.JumpT / JumpDrive.Charge) : s.Jumping == 2 ? 1 : 0;
            string state = s == null ? "" : s.Jumping == 1 ? (charge >= 1 ? "charged" : "charging") : s.Jumping == 2 ? "jumping" : s.Dock != DockState.Free ? "docked" : s.Landed ? "landed" : "";
            var col = state is "charged" or "jumping" ? Ux.Good : state == "charging" ? Ux.Amber : Ux.Muted;
            var bar = Ux.Bar(r, () => charge, 5, col, Ux.Well); bar.CustomMinimumSize = new(130, 5); bar.SizeFlagsHorizontal = SizeFlags.ShrinkEnd;
            var sl = Ux.Text(r, state, 14, col); sl.CustomMinimumSize = new(74, 0); sl.HorizontalAlignment = HorizontalAlignment.Right;
        }
        // asking in, leaving
        var f2 = Ux.Row(b, 10);
        if (lead) { Button? inv = null; var who = Seats().Where(x => x.Id != P.Id && !cv.Asked.Contains(x.Id) && (W.Who(x.Id) is not { } q || W.Mine(q) is not { } qs || !cv.Ships.Contains(qs.Id))).ToList(); inv = HubBits.Big(f2, "Invite a ship", Ux.Kind.Secondary, () => HubBits.Menu(_hub, inv!, who.Select(x => (x.Name, Ux.Body, (Action)(() => M.Send(new CSyn("cinvite", x.Id))), false)).ToList(), 210, true), who.Count > 0 && cv.Ships.Count < World.ConvoyMost); inv.CustomMinimumSize = new(0, 46); }
        Ux.Spring(f2);
        if (lead) HubBits.Big(f2, "Disband", Ux.Kind.Danger, () => Confirm("Disband the convoy?", "Every ship's course is her own again.", () => { foreach (var id in cv.Ships.Skip(1).ToList()) M.Send(new CSyn("cdrop", id)); M.Send(new CSyn("cleave")); }, Fleet)).CustomMinimumSize = new(0, 46);
        else HubBits.Big(f2, "Leave", Ux.Kind.Danger, () => M.Send(new CSyn("cleave"))).CustomMinimumSize = new(0, 46);
    }
}
