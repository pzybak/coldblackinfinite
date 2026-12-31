using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The engine room's controls, opened at the engineer's console, and a module machine's, opened at the machine, in the terminals' frame. Their screens in the world (<see cref="EngScreens"/>) show the same state without any controls on them.</summary>
public partial class Ui
{
    static Color WearInk(double w) => w >= EngRoom.FaultWear ? Ux.Bad : w >= EngRoom.JamFrom ? Ux.Hot : Ux.Good;
    /// <summary>A figure with its name in small capitals over it, and what it is part of after it.</summary>
    static void Reading_(Container p, string name, string val, string of = "", Color? c = null)
    {
        var v = Ux.Col(p, 0); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Caps(v, name, 9, Ux.Faint, 0.14f); var r = Ux.Row(v, 5); Ux.Text(r, val, 22, c ?? Ux.Strong, 600); if (of != "") { var l = Ux.Text(r, of, 14, Ux.Muted); l.SizeFlagsVertical = SizeFlags.ShrinkEnd; }
    }
    /// <summary>How worn something is: the word, a bar and the figure.</summary>
    static void Worn(Container p, double wear) { var r = Ux.Row(p, 12); Ux.Caps(r, "Wear", 9, Ux.Faint, 0.14f).SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Bar(r, () => (float)wear / 100, 6, WearInk(wear)); Ux.Text(r, $"{wear:0}%", 15, WearInk(wear), 600); }

    /// <summary>The engineer's console: at the left the jump drive, its settings a card each, spare power for its charge and its wear; at the right the reactor and battery, every load with what it draws and its priority for the load manager, and the module machines with their wear.</summary>
    void Engineer() => Term("engineer", "Engineer's console", () =>
    {
        var s = Aboard; if (s == null) { Ux.Text(_body, "Not aboard a ship.", 16, Ux.Muted); return; } var defs = s.Def.Devices; var (a, b) = HubBits.Split(_body, 440, 28, 10, 8);
        HubBits.Head(a, "Jump drive");
        if (s.DriveFault) Ux.Para(TermBits.Card(a, TermBits.Look.Plain), "Fault on the drive. It runs only on its standard setting, a fifth slower, until it is repaired with spare parts.", 14, Ux.Bad);
        foreach (var (t, what) in new[] { (0, $"{JumpDrive.Charge:0} s to charge, no wear"), (1, $"{JumpDrive.Charge / EngRoom.ChargeK(1):0.0} s to charge, {EngRoom.WearPerJump(1):0}% wear a jump"), (2, $"A tenth less fuel, {EngRoom.WearPerJump(2):0}% wear a jump"), (3, $"Reaches {(EngRoom.ReachK(3) - 1) * 100:0}% farther, {EngRoom.WearPerJump(3):0}% wear a jump") })
        {
            bool on = s.Tune == t; int k = t; var v = Ux.Col(TermBits.Card(a, on ? TermBits.Look.Lit : TermBits.Look.Faint, on ? null : () => M.Send(new CItem("tune", "", k)), new(14, 9)), 0);
            Ux.Text(v, char.ToUpper(EngRoom.Tunes[t][0]) + EngRoom.Tunes[t][1..], 17, on ? Ux.Light : TermBits.Row, 600); Ux.Text(v, what, 14, on ? Ux.Body2 : Ux.Muted);
        }
        HubBits.Gap(a, 2); double rate = s.ChargeRateNow(out var kw); Ux.Toggle(a, "Spare power to the charge", s.Boost, x => M.Send(new CItem("boost", "", x ? 1 : 0)));
        Ux.Para(a, s.Boost ? $"Charges in {JumpDrive.Charge / rate:0.0} s on {kw:0.0} kW spare. Every load not marked keep is off meanwhile." : $"Charges in {s.ChargeSecs:0.0} s.", 14);
        HubBits.Fill(a); Worn(a, s.DriveWear); Ux.Para(a, $"{(s.Tuned > 0 ? $"{s.Tuned} jump{(s.Tuned == 1 ? "" : "s")} run tuned since its service. " : "")}At {EngRoom.FaultWear:0}% a jump can knock the coils out of true. Each spare part used at the drive takes off {EngRoom.ServiceStep:0} points.", 14);

        double cap = s.Dock == DockState.Docked ? 60 : s.Fuel > 0 ? s.ReactorMax * s.Reactor / 100 : 0, tot = s.Breakers.Sum(x => x.Load) + s.Boosting; HubBits.Head(b, "Power");
        var fg = Ux.Row(TermBits.Card(b, TermBits.Look.Plain, null, new(16, 9)), 16); Reading_(fg, "Reactor", $"{Math.Min(tot, cap):0.0}", $"of {cap:0} kW"); Reading_(fg, "Drawn", $"{tot:0.0}", "kW", tot > cap ? Ux.Hot : null); Reading_(fg, "Battery", $"{s.Battery / s.BatteryMax * 100:0}", "%", s.Battery / s.BatteryMax < EngRoom.ShedAt ? Ux.Bad : null); if (s.Boosting > 0) Reading_(fg, "To the charge", $"{s.Boosting:0.0}", "kW", Ux.Light);
        Ux.Para(b, $"Short of power with the battery under {EngRoom.ShedAt * 100:0}%, loads are switched off one at a time, those marked first before normal ones, and put back when they fit.", 14);
        var list = HubBits.Scroll(b, 3, true); var names = EngRoom.PrioName.Select(x => char.ToUpper(x[0]) + x[1..]).ToArray();
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i]; var v = s.Devs[i]; string st = !v.On ? "Switched off" : v.Shed ? "Shed" : s.ForCharge(i) ? "Off for the charge" : !v.Powered ? "No power" : "";
            var r = Ux.Row(TermBits.Card(list, TermBits.Look.Faint, null, new(14, 4)), 12); Ux.Text(r, d.Name, 16, v.Powered ? TermBits.Row : Ux.Faint).SizeFlagsHorizontal = SizeFlags.ExpandFill; if (st != "") Ux.Text(r, st, 14, v.Shed || s.ForCharge(i) ? Ux.Light : Ux.Faint);
            var n = Ux.Text(r, $"{v.Load:0.0} kW", 15, v.Powered ? Ux.Body : Ux.Faint); n.CustomMinimumSize = new(64, 0); n.HorizontalAlignment = HorizontalAlignment.Right;
            if (d.Id == "drive") { var k = Ux.Text(r, "Always kept", 14, Ux.Muted); k.CustomMinimumSize = new(296, 30); k.HorizontalAlignment = HorizontalAlignment.Center; k.VerticalAlignment = VerticalAlignment.Center; } else Ux.Segments(r, names, s.Prio[i], q => M.Send(new CItem("prio", d.Id, q)), 96, 9);
        }
        if (!s.Slots.Any(x => x.Module is not ("" or "medbay"))) return; HubBits.Head(b, "Machines");
        for (int i = 0; i < 2; i++)
        {
            var sl = s.Slots[i]; if (sl.Module is "" or "medbay") continue; int k = i; var r = Ux.Row(TermBits.Card(b, TermBits.Look.Faint, null, new(14, 7)), 14); var nm = Ux.Col(r, 0); nm.CustomMinimumSize = new(230, 0); Ux.Text(nm, Items.Modules.First(m => m.Id == sl.Module).Name, 16, TermBits.Row, 600);
            var state = SlotState.States[sl.State(s.D("slot" + i).Powered)]; Ux.Text(nm, $"Slot {"AB"[i]} · {state.ToLower()}", 14, sl.Jam ? Ux.Bad : Ux.Muted); var w = Ux.Col(r, 0); w.SizeFlagsHorizontal = SizeFlags.ExpandFill; w.SizeFlagsVertical = SizeFlags.ShrinkCenter; Worn(w, sl.Wear); Ux.Toggle(r, "Purge jams", sl.Auto, x => M.Send(new CItem("auto", "", k))).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        }
    }, () => { var s = W.RoomOf(P).ship; return s == null ? "" : $"{s.Tune}{s.Boost}{(int)s.DriveWear}{s.DriveFault}{string.Join("", s.Prio)}{string.Join("", s.Devs.Select(d => (d.Powered ? 1 : 0) + (d.Shed ? 2 : 0)))}{(int)(s.Battery / s.BatteryMax * 50)}{(int)s.Boosting}{string.Join("", s.Slots.Select(x => x.State(true) + "" + x.Auto + (int)x.Wear))}"; }, brand: "", money: false, sub: Aboard?.Name ?? "", glyph: "gear");

    /// <summary>A module machine's controls: at the left what it is doing, what comes next, its wear and stopping it; at the right the jobs it can make, what each takes and what it is worth where the ship is bound.</summary>
    void Machine(int slot) => Term("machine", Aboard?.Slots[slot].Module is { Length: > 0 } mod ? Items.Modules.First(m => m.Id == mod).Name : "Machine", () =>
    {
        var s = Aboard; if (s == null || s.Slots[slot].Module == "") return; var sl = s.Slots[slot]; bool on = s.D("slot" + slot).Powered; int st = sl.State(on); var (a, b) = HubBits.Split(_body, 330, 28, 10, 8);
        HubBits.Head(a, "At work"); var card = Ux.Col(TermBits.Card(a, sl.Recipe != "" && st == 2 ? TermBits.Look.Lit : TermBits.Look.Plain, null, new(16, 12)), 6);
        if (sl.Recipe != "")
        {
            var rc = Items.Recipes.First(r => r.Id == sl.Recipe); Ux.Text(card, Name(rc.Out), 20, Ux.Strong, 600); Ux.Bar(card, () => (float)(sl.Progress / rc.Seconds), 6); Ux.Text(card, sl.Repeat == 1 ? "Last batch" : $"{sl.Repeat} batches left", 14, Ux.Body2);
            string bad = st is 3 or 4 or 5 ? SlotState.States[st] : s.D("slot" + slot).Shed ? "Shed" : ""; if (bad != "") Ux.Text(card, char.ToUpper(bad[0]) + bad[1..].ToLower(), 15, Ux.Bad, 600);
        }
        else Ux.Text(card, st is 3 or 4 ? char.ToUpper(SlotState.States[st][0]) + SlotState.States[st][1..].ToLower() : "Idle", 18, st is 3 or 4 ? Ux.Bad : Ux.Muted);
        if (sl.Next != "") { var nr = Ux.Row(a, 8); Ux.Caps(nr, "Next", 9, Ux.Faint, 0.14f).SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Text(nr, $"{Name(Items.Recipes.First(r => r.Id == sl.Next).Out)}, {sl.NextN} batch{(sl.NextN == 1 ? "" : "es")}", 15, Ux.Body); }
        if (sl.Recipe != "" || sl.Next != "") Ux.Btn(a, "Stop", Ux.Kind.Secondary, () => M.Send(new CItem("mstop", "", slot)), true, 10, new(16, 9)).SizeFlagsHorizontal = SizeFlags.ShrinkBegin;
        HubBits.Fill(a); Worn(a, sl.Wear); if (sl.Wear >= EngRoom.JamFrom) Ux.Para(a, $"Jams after about {EngRoom.JamEvery(sl.Wear)} pieces.", 14, Ux.Hot); Ux.Toggle(a, "Purge its own jams", sl.Auto, x => M.Send(new CItem("auto", "", slot)));
        Ux.Para(a, $"Past {EngRoom.JamFrom:0}% wear it jams, more often the more worn it is. A purge takes {EngRoom.PurgeTime:0} s and wears it a little; a hand clears a jam at once. Each spare part used at it takes off {EngRoom.ServiceStep:0} points.", 14);
        var bound = s.JumpDest != "" && s.JumpDest != s.SysId ? s.JumpDest : W.SysHere; string there = bound == W.SysHere ? "here" : $"in {W.StarOf(bound).Name}"; HubBits.Head(b, "Make"); var list = HubBits.Scroll(b, 6, true);
        foreach (var rc in Items.Recipes.Where(r => r.Machine == sl.Module))
        {
            bool known = rc.Known || P.Learned.Contains(rc.Id); int can = rc.In.Min(i => s.Cargo.GetValueOrDefault(i.id) / i.n); bool busy = sl.Recipe != "" || st is 3 or 4; var r = Ux.Row(TermBits.Card(list, sl.Recipe == rc.Id ? TermBits.Look.Picked : TermBits.Look.Faint, null, new(14, 9)), 12);
            var v = Ux.Col(r, 0); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(v, Name(rc.Out) + (rc.Count > 1 ? $" × {rc.Count}" : ""), 17, known ? TermBits.Row : Ux.Faint, 600); var ins = Ux.Row(v, 10);
            foreach (var (id, n) in rc.In) { int have = s.Cargo.GetValueOrDefault(id); Ux.Text(ins, $"{Name(id)} {have}/{n}", 14, have >= n ? Ux.Good : Ux.Muted); }
            var gain = W.Margin(bound, rc); var gl = Ux.Text(r, !known ? "Not learned" : gain is { } g ? $"{(g >= 0 ? "+" : "−")}{Cr(Math.Abs(g))} {there}" : $"No prices {there}", 15, known && gain is > 0 ? Ux.Good : Ux.Muted); gl.SizeFlagsVertical = SizeFlags.ShrinkCenter; if (!known) continue;
            void Do(string text, Action go, bool ok) => Ux.Btn(r, text, Ux.Kind.Secondary, go, ok, 10, new(14, 8)).SizeFlagsVertical = SizeFlags.ShrinkCenter;
            if (!busy) { Do("Make 1", () => M.Send(new CItem("machine", $"{slot}:{rc.Id}")), can > 0); Do($"All {can}", () => M.Send(new CItem("machine", $"{slot}:{rc.Id}", can)), can > 1); } else Do($"Queue {Math.Max(1, can)}", () => M.Send(new CItem("mqueue", $"{slot}:{rc.Id}", Math.Max(1, can))), true);
        }
        Ux.Para(b, "Materials come from the hold and what is made goes back there. The gain is for one batch, at the best bid heard less what the materials would fetch here.", 14);
    }, () => { var s = W.RoomOf(P).ship; if (s == null) return ""; var sl = s.Slots[slot]; return sl.Recipe + sl.Next + (int)(sl.Progress * 2) + sl.State(s.D("slot" + slot).Powered) + sl.Auto + (int)sl.Wear + s.D("slot" + slot).Shed + s.JumpDest + string.Join(",", s.Cargo.Values); }, brand: "", money: false, sub: Aboard is { } sh ? $"{sh.Name} · Slot {"AB"[slot]}" : "", glyph: "gear");
}
