using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The berth desk (mockup TermBerths): the player's ships wherever they are (the f: blob, <see cref="World.FleetFor"/>), with using one here, bringing one up from storage and paying a ferry pilot to send one here from another station (sim/Ferry.cs);
/// every bay of the station with who is in it, how many wait to land and how many are below; at a ground port, its rovers for hire.</summary>
public partial class Ui
{
    void Berths() => Term("berths", "Berths", () =>
    {
        var (a, b) = HubBits.Split(_body, 560, 32, 10, 10); HubBits.Head(a, "Your ships"); var list = Kept(HubBits.Scroll(a, 10, true), "berths"); var use = W.Mine(P); var queue = W.Queue(Sid);
        foreach (var c in W.FleetFor(P))
        {
            bool using_ = use?.Id == c.Id, here = c.At == Sid; var s = W.Ship_(c.Id); string id = c.Id;
            var card = TermBits.Card(list, using_ ? TermBits.Look.Lit : TermBits.Look.Plain, null, new(16, 14)); var r = Ux.Row(card, 16); TermBits.Hull(r, using_ ? Ux.Light : Ux.Muted, 44, 28);
            var v = HubBits.Lines(r, 2); var nr = Ux.Row(v, 0); Ux.Text(nr, c.Name, 17, Ux.Strong); Ux.Text(nr, $" · {HullDef.Of(c.Model).Name}", 14, Ux.Faint).SizeFlagsVertical = SizeFlags.ShrinkEnd;
            string line; Color col = Ux.Faint; Action<HBoxContainer>? act = null;
            if (c.Ferry is { } f) { line = f.To == Sid ? $"On its way here · arrives in {Ux.Span(f.Eta - W.Now)}" : $"On its way to {W.NameOf(f.To)} · arrives in {Ux.Span(f.Eta - W.Now)}"; col = Ux.Info; }
            else if (here && s != null && s.Dock == DockState.Stored)
            {
                int q = queue.IndexOf(s); line = q >= 0 ? $"Number {q + 1} in the queue" : "In storage below"; col = Ux.Light;
                act = x => Small(x, "Bring it up", () => M.Send(new CTrade(using_ ? "recall" : "fly", id)), q < 0);   /* taking a stored ship to use calls her up too */
            }
            else if (here && s != null)
            {
                var bay = W.BayOf(s).Name.ToLower(); line = s.Dock switch { DockState.Docked => $"In {bay}{(using_ ? " · in use" : "")}", DockState.Recall => $"Coming up to {bay}", _ => $"Moving, {bay}" }; col = Ux.Good;
                if (!using_) act = x => Small(x, "Use this one", () => M.Send(new CTrade("fly", id)));
            }
            else if (c.State == MateState.Docked)
            {
                line = $"At {c.Place}" + (c.Send is { Jumps: > 0 } sq ? $" · {sq.Jumps} jump{(sq.Jumps == 1 ? "" : "s")}" : c.Sys != W.SysHere && c.Sys != "" ? $" · {W.StarOf(c.Sys).Name}" : "");
                if (c.Send != null || c.SendWhy != "") act = x => TermBits.Side(TermBits.Pay(x, "Send here", c.Send?.Price ?? -1, Ux.Kind.Secondary, () => M.Send(new CTrade("send", id)), c.Send != null && c.SendWhy == "", c.SendWhy));
            }
            else line = c.State switch { MateState.Landed => $"Landed at {c.Place}", MateState.Jumping => $"Jumping to {c.Place}", MateState.Cruising => $"In supercruise · {c.Place}", _ => s != null ? $"In flight · {Ux.Dist((s.Pos - W.SiteNow[Sid].pos).Length)} out" : $"In flight · {c.Place}" };
            Ux.Text(v, line, 14, col); act?.Invoke(r);
        }
        // the bays
        HubBits.Head(b, "Bays"); var d = W.DefOf(W.Site(Sid)!); var g = new GridContainer { Columns = 3 }; g.AddThemeConstantOverride("h_separation", 8); g.AddThemeConstantOverride("v_separation", 8); b.AddChild(g);
        for (int i = 0; i < d.Berths.Count; i++)
        {
            var s = W.InBay(Sid, i); var t = W.CallerIn(Sid, i); bool mine = s != null && s.Owner == P.Id;
            var c = TermBits.Card(g, mine ? TermBits.Look.Picked : TermBits.Look.Plain, null, new(14, 14)); c.SizeFlagsHorizontal = SizeFlags.ExpandFill; c.CustomMinimumSize = new(0, 76); if (mine) ((CutBox)c.GetThemeStylebox("panel")).Fill = Ux.A(Ux.Amber, 0.1f);
            var v = Ux.Col(c, 6); Ux.Caps(v, d.Berths[i].Name, 9, Ux.Faint, 0.14f); var who = s != null ? W.Who(s.Owner) : null;
            var (text, col) = mine ? ($"{s!.Name} · yours", Ux.Light) : s != null ? (who?.Name ?? s.Name, who != null && W.Mates(P.Id, who.Id) ? Ux.Info : Ux.Muted) : t != null ? (t.Company, Ux.Muted) : ("Free", TermBits.Off);
            TermBits.Trim(Ux.Text(v, text, 16, col));
        }
        int stored = W.Ships.Count(x => x.Dock == DockState.Stored && x.DockedAt == Sid); var cn = Ux.Row(b, 24); HubBits.Gap(b, 0);
        foreach (var (n, k) in new[] { ("Waiting to land", queue.Count), ("In storage", stored) }) { var r = Ux.Row(cn, 0); Ux.Text(r, n + " ", 15, Ux.Muted); Ux.Text(r, k.ToString(), 15, TermBits.Row, 600); }
        if (W.HiresRovers(Sid)) { BerthOwn(b); BerthHire(b); }
    }, () => P.Flies + string.Join(",", W.Ships.Select(s => $"{s.Dock}{s.Bay}{s.Queued}")) + string.Join(",", W.Econ.Traders.Select(t => t.Port + t.Bay)) + string.Join(",", W.FleetFor(P).Select(c => $"{c.Id}{c.State}{c.At}{c.Bay}{c.Ferry?.To}{c.Send?.Price}{c.SendWhy}{(int)((c.Ferry?.Eta ?? 0) / 60)}")) + (int)(W.Now / 60)
        + (W.BerthedHere(P, Sid) is { } bh ? string.Join(",", Wheels_.Select(k => bh.Cargo.GetValueOrDefault(k))) + W.ParkedHere(P, Sid)?.Id : "") + (W.HiredBy(P) is { } hv ? hv.Id + W.HireDue(hv) + W.HireNear(hv, Sid) : "") + P.Credits / World.HireDeposit);
    /// <summary>A small button at the right of a ship's card.</summary>
    static void Small(HBoxContainer r, string text, Action a, bool on = true) => TermBits.Side(TermBits.Pay(r, text, -1, Ux.Kind.Secondary, a, on));
    static readonly string[] Wheels_ = { "rover", "bike", "hauler" };
    /// <summary>The player's own vehicles at the berth desk: those in the hold of their ship docked here, to be set down outside, and one parked outside, to go back aboard.</summary>
    void BerthOwn(VBoxContainer b)
    {
        if (W.BerthedHere(P, Sid) is not { } s) return; var parked = W.ParkedHere(P, Sid); var has = Wheels_.Where(k => s.Cargo.GetValueOrDefault(k) > 0).ToList(); if (parked == null && has.Count == 0) return;
        bool gate = W.DefOf(W.Site(Sid)!).Gates.Count > 0; HubBits.Gap(b, 10); HubBits.Head(b, "Your vehicles");
        foreach (var k in has) { var r = Ux.Row(TermBits.Card(b, TermBits.Look.Plain, null, new(14, 12)), 14); Ux.Para(r, $"{Items.Get(k).Name} in the hold of {s.Name}. {(gate ? "It is set down by your bay's gate." : "The camp's crane sets it down outside the airlock.")}", 14, Ux.Muted); var kk = k; Small(r, "Bring it out", () => M.Send(new CTrade("setout", kk))); }
        if (parked != null) { var r = Ux.Row(TermBits.Card(b, TermBits.Look.Plain, null, new(14, 12)), 14); Ux.Para(r, $"{Items.Get(parked.Kind).Name} parked outside.", 14, Ux.Good); Small(r, "Load it aboard", () => M.Send(new CTrade("takein")), parked.Tray.Count == 0); }
    }
    /// <summary>The berth desk's rovers for hire on the ground: one to take, or the one out on hire and what it has cost so far.</summary>
    void BerthHire(VBoxContainer b)
    {
        HubBits.Gap(b, 10); HubBits.Head(b, "Rovers for hire"); var c = TermBits.Card(b, TermBits.Look.Plain, null, new(14, 12)); var r = Ux.Row(c, 14); var v = W.HiredBy(P);
        if (v == null) { Ux.Para(r, $"{Cr(World.HireDeposit)} deposit, {Cr(World.HireHour)} an hour started. Handed in at any port or camp on this world.", 14, Ux.Muted); Small(r, "Hire one", () => M.Send(new CTrade("hire")), P.Credits >= World.HireDeposit); return; }
        bool near = W.HireNear(v, Sid); Ux.Para(r, $"Yours since {Math.Max(0, (W.Now - v.HiredAt) / 3600):0.#} h ago, from {W.NameOf(v.HireFrom)}: {Cr(W.HireDue(v))} so far. {(near ? "Parked outside." : "Not parked outside.")}", 14, near ? Ux.Good : Ux.Muted); Small(r, "Hand it in", () => M.Send(new CTrade("handin")), near && v.Tray.Count == 0);
    }
}
