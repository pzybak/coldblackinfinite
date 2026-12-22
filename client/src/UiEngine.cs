using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The engine room's controls, opened at the engineer's console, and a module machine's, opened at the machine. Their screens in the world (<see cref="EngScreens"/>) show the same state without any controls on them.</summary>
public partial class Ui
{
    /// <summary>The engineer's console: the jump drive's setting and spare power for its charge, each load's priority for the load manager, and the machines' purges.</summary>
    void Engineer() => Show("engineer", "Engineer's console", 900, 720, () =>
    {
        var s = W.RoomOf(P).ship; if (s == null) return; var defs = s.Def.Devices;
        Head("Jump drive"); Para(_body, $"Worn {s.DriveWear:0}%{(s.Tuned > 0 ? $", {s.Tuned} jump{(s.Tuned == 1 ? "" : "s")} run tuned since its last service" : "")}. Standard jumps wear nothing; tuned ones do, and at {EngRoom.FaultWear:0}% a jump knocks the coils out of true. Spare parts in hand at the drive take {EngRoom.ServiceStep:0} points off a part at a time.", Ink);
        if (s.DriveFault) Para(_body, "A fault on the drive: it runs only on its standard setting, a fifth slower, until the fault is repaired with spare parts.", Red);
        foreach (var (t, what) in new[] { (0, $"charge {JumpDrive.Charge:0} s, the fuel the planner shows, no wear"), (1, $"charge {JumpDrive.Charge / EngRoom.ChargeK(1):0.0} s; {EngRoom.WearPerJump(1):0}% wear a jump"), (2, $"a tenth less fuel a jump; {EngRoom.WearPerJump(2):0}% wear a jump"), (3, $"reach {(EngRoom.ReachK(3) - 1) * 100:0}% farther; {EngRoom.WearPerJump(3):0}% wear a jump") })
        { var r = Row(); B(r, (s.Tune == t ? "> " : "") + EngRoom.Tunes[t], () => M.Send(new CItem("tune", "", t)), s.Tune != t, 170); L(r, what, s.Tune == t ? Amber : Dim, 14, true).SizeFlagsVertical = SizeFlags.ShrinkCenter; }
        { var r = Row(); double rate = s.ChargeRateNow(out var kw); B(r, s.Boost ? "Spare power to the charge: on" : "Spare power to the charge: off", () => M.Send(new CItem("boost", "", s.Boost ? 0 : 1)), true, 300); L(r, s.Boost ? $"a charge now: {JumpDrive.Charge / rate:0.0} s, {kw:0.0} kW spare. Every load not marked keep is off while it charges" : $"a charge now: {s.ChargeSecs:0.0} s", Dim, 14, true).SizeFlagsVertical = SizeFlags.ShrinkCenter; }
        Sep(); double cap = s.Dock == DockState.Docked ? 60 : s.Fuel > 0 ? s.ReactorMax * s.Reactor / 100 : 0, tot = s.Breakers.Sum(b => b.Load) + s.Boosting;
        Head("Power"); Para(_body, $"Reactor {Math.Min(tot, cap):0.0} of {cap:0} kW, battery {s.Battery / s.BatteryMax * 100:0}%, {tot:0.0} kW drawn{(s.Boosting > 0 ? $", {s.Boosting:0.0} of it into the charge" : "")}. When more is drawn than the reactor gives and the battery falls below {EngRoom.ShedAt * 100:0}%, the load manager switches loads off one at a time, first-to-go before normal, and puts each back when it fits.", Ink);
        var h = Row(); L(h, "Load", Dim, 13, true); Num(h, "kW", 60, Dim, 13); L(h, "", Dim, 13, false, 110); L(h, "Priority", Dim, 13, false, 330);
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i]; var v = s.Devs[i]; int k = i; var r = Row(); string st = !v.On ? "switched off" : v.Shed ? "shed" : s.ForCharge(i) ? "off for the charge" : !v.Powered ? "no power" : "";
            L(r, d.Name, v.Powered ? Ink : Dim, 14, true); Num(r, v.Load.ToString("0.0"), 60, v.Powered ? Ink : Dim, 14); L(r, st, v.Shed || s.ForCharge(i) ? Amber : Dim, 13, false, 110);
            if (d.Id == "drive") { L(r, "always kept", Dim, 13, false, 330); continue; }
            for (int pr = 0; pr < 3; pr++) { int q = pr; B(r, (s.Prio[i] == pr ? "> " : "") + EngRoom.PrioName[pr], () => M.Send(new CItem("prio", d.Id, q)), s.Prio[k] != pr, 104); }
        }
        if (s.Slots.Any(x => x.Module is not ("" or "medbay")))
        {
            Sep(); Head("Machines");
            for (int i = 0; i < 2; i++) { var sl = s.Slots[i]; if (sl.Module is "" or "medbay") continue; int k = i; var r = Row(); L(r, $"Slot {"AB"[i]}: {Items.Modules.First(m => m.Id == sl.Module).Name}, {SlotState.States[sl.State(s.D("slot" + i).Powered)].ToLower()}, worn {sl.Wear:0}%", Ink, 14, true).SizeFlagsVertical = SizeFlags.ShrinkCenter; B(r, sl.Auto ? "Purges its own jams" : "Waits for a hand", () => M.Send(new CItem("auto", "", k)), true, 210); }
            Para(_body, $"Worn past {EngRoom.JamFrom:0}% a machine jams, more often the more worn it is. Its controller purges a jam in {EngRoom.PurgeTime:0} s at a little wear; a hand at the machine clears it at once. Spare parts in hand at a machine take {EngRoom.ServiceStep:0} points of wear off a part at a time.", Dim, 13);
        }
        Done();
    }, () => { var s = W.RoomOf(P).ship; return s == null ? "" : $"{s.Tune}{s.Boost}{(int)s.DriveWear}{s.DriveFault}{string.Join("", s.Prio)}{string.Join("", s.Devs.Select(d => (d.Powered ? 1 : 0) + (d.Shed ? 2 : 0)))}{(int)(s.Battery / s.BatteryMax * 50)}{(int)s.Boosting}{string.Join("", s.Slots.Select(x => x.State(true) + "" + x.Auto + (int)x.Wear))}"; });

    /// <summary>A module machine's controls: what it is doing, its wear, the jobs it can make and what each is worth where the ship is bound, a job queued behind the one running, and stopping.</summary>
    void Machine(int slot) => Show("machine", "", 820, 600, () =>
    {
        var s = W.RoomOf(P).ship; if (s == null || s.Slots[slot].Module == "") return; var sl = s.Slots[slot]; bool on = s.D("slot" + slot).Powered; int st = sl.State(on);
        L(_body, Items.Modules.First(m => m.Id == sl.Module).Name, Amber, 20); Para(_body, "Takes materials from the hold and puts the results back there. It runs on the ship's power through supercruise and the jumps.");
        if (sl.Recipe != "") { var rc = Items.Recipes.First(r => r.Id == sl.Recipe); L(_body, $"Making {Name(rc.Out)}: {sl.Progress / rc.Seconds * 100:0}%, {sl.Repeat} batch(es) left{(st is 3 or 4 or 5 ? "   " + SlotState.States[st] : s.D("slot" + slot).Shed ? "   SHED" : "")}", st == 2 ? Green : Red); }
        else if (st is 3 or 4) L(_body, SlotState.States[st], Red);
        if (sl.Next != "") L(_body, $"Next: {Name(Items.Recipes.First(r => r.Id == sl.Next).Out)}, {sl.NextN} batch(es)", Ink, 14);
        { var r = Row(); L(r, $"Worn {sl.Wear:0}%{(sl.Wear >= EngRoom.JamFrom ? $", jams after about {EngRoom.JamEvery(sl.Wear)} pieces" : "")}", Dim, 14, true).SizeFlagsVertical = SizeFlags.ShrinkCenter; B(r, sl.Auto ? "Purges its own jams" : "Waits for a hand", () => M.Send(new CItem("auto", "", slot)), true, 210); B(r, "Stop", () => M.Send(new CItem("mstop", "", slot)), sl.Recipe != "" || sl.Next != "", 90); }
        var bound = s.JumpDest != "" && s.JumpDest != s.SysId ? s.JumpDest : W.SysHere; string there = bound == W.SysHere ? "here" : $"in {W.StarOf(bound).Name}"; Sep();
        foreach (var rc in Items.Recipes.Where(r => r.Machine == sl.Module))
        {
            bool known = rc.Known || P.Learned.Contains(rc.Id); int can = rc.In.Min(i => s.Cargo.GetValueOrDefault(i.id) / i.n); bool busy = sl.Recipe != "" || st is 3 or 4;
            Recipe_(_body, rc, id => s.Cargo.GetValueOrDefault(id), r =>
            {
                var gain = W.Margin(bound, rc); L(r, gain is { } g ? $"{(g >= 0 ? "+" : "")}{g} cr a run {there}" : $"no prices heard {there}", gain is > 0 ? Green : Dim, 13, false, 170).SizeFlagsVertical = SizeFlags.ShrinkCenter;
                if (!busy) { B(r, "Make 1", () => M.Send(new CItem("machine", $"{slot}:{rc.Id}")), known && can > 0); B(r, $"All ({can})", () => M.Send(new CItem("machine", $"{slot}:{rc.Id}", can)), known && can > 1); }
                else B(r, $"Next, all ({Math.Max(1, can)})", () => M.Send(new CItem("mqueue", $"{slot}:{rc.Id}", Math.Max(1, can))), known);
            }, known);
        }
        Para(_body, "What a run gains is its output at the best bid heard where the ship is bound (the live market here, the last price lists heard from another system), less what its inputs fetch here.", Dim, 13); Done();
    }, () => { var s = W.RoomOf(P).ship; if (s == null) return ""; var sl = s.Slots[slot]; return sl.Recipe + sl.Next + (int)(sl.Progress * 2) + sl.State(s.D("slot" + slot).Powered) + sl.Auto + (int)sl.Wear + s.D("slot" + slot).Shed + s.JumpDest + string.Join(",", s.Cargo.Values); });
}
