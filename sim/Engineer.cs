using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>The engine room's numbers: how the jump drive can be tuned and what that costs in wear, how spare power speeds a charge, and how the module machines wear and jam.
/// Every number here is a first guess for the balance pass. Nothing wears at random: the drive wears only from jumps made tuned, a machine only from the pieces it makes.</summary>
public static class EngRoom
{
    /// <summary>The jump drive's settings, chosen at the engineer's console. One holds until it is changed.</summary>
    public static readonly string[] Tunes = { "Standard", "Quick charge", "Lean burn", "Long reach" };
    /// <summary>What each setting does: how much faster the charge runs (1.25: a fifth less time), the fuel a jump burns, the reach, and the wear one jump puts on the drive, in points of 100.</summary>
    public static double ChargeK(int t) => t == 1 ? 1.25 : 1;
    public static double BurnK(int t) => t == 2 ? 0.9 : 1;
    public static double ReachK(int t) => t == 3 ? 1.05 : 1;
    public static double WearPerJump(int t) => t switch { 1 => 4, 2 => 3, 3 => 5, _ => 0 };
    /// <summary>Drive wear at which a jump knocks the drive's coils out of true: a fault on the drive that needs spare parts. Until it is mended the drive runs only on its standard setting, and charges a fifth slower.</summary>
    public const double FaultWear = 60, FaultCharge = 0.8;
    /// <summary>Wear a repaired drive fault leaves (the worst coil replaced, the rest as they were).</summary>
    public const double MendedWear = 40;
    /// <summary>Wear one spare part takes off a drive or a machine, serviced by hand in flight.</summary>
    public const double ServiceStep = 25;
    /// <summary>Spare power routed to a charging drive: at most this much faster, reached with this many kW to spare.</summary>
    public const double BoostMax = 0.25, BoostKw = 10;
    /// <summary>Battery shares below which the load manager sheds first-to-go loads, then normal ones too, and past which it puts every load back whether it fits or not.</summary>
    public const double ShedAt = 0.25, ShedMore = 0.10, RestoreAt = 0.6;
    /// <summary>Loads by priority: 0 never shed, 1 normal, 2 first to go. As a new ship comes: the machines and the suit charger go first, the heater next; gravity is kept, so nobody floats off the deck unless an engineer says so.</summary>
    public static int[] Prio() => StructureDef.ShipDevices.Select(d => d.Id switch { "slot0" or "slot1" or "charger" => 2, "heater" or "shield" => 1, _ => 0 }).ToArray();
    public static readonly string[] PrioName = { "keep", "normal", "first to go" };
    /// <summary>Machine wear: points a piece made puts on a module, the wear below which it never jams, and how long its own controller takes to purge a jam (and the wear that costs).</summary>
    public const double MachineWear = 0.4, JamFrom = 20, PurgeTime = 45, PurgeWear = 1, ClearTime = 1.5;
    /// <summary>Pieces made between jams for a module this worn: never below <see cref="JamFrom"/>, then fewer the more worn it is.</summary>
    public static int JamEvery(double wear) => wear < JamFrom ? int.MaxValue : Math.Max(8, (int)(90 - wear));
}

public partial class Dev
{
    /// <summary>Switched off by the load manager to keep the battery up, or to give a charging drive the power: comes back by itself.</summary>
    public bool Shed;
}

public partial class SlotState
{
    /// <summary>How worn the module is, 0 to 100, from the pieces it has made; pieces made since a jam was last cleared; whether it is jammed now, and seconds of its own purge cycle left.</summary>
    public double Wear; public int Run; public bool Jam; public double Purge;
    /// <summary>Whether its controller purges a jam by itself (slower, and a little wear each time) or waits for a hand or the ship's computer.</summary>
    public bool Auto = true;
    /// <summary>A job waiting to start when this one ends: recipe and how many.</summary>
    public string Next = ""; public int NextN;
    /// <summary>What it is doing, for its screen, the console and the bus: 0 empty, 1 idle, 2 working, 3 jammed, 4 purging, 5 no power.</summary>
    public int State(bool powered) => Module == "" ? 0 : Purge > 0 ? 4 : Jam ? 3 : Recipe == "" ? 1 : powered ? 2 : 5;
    public static readonly string[] States = { "EMPTY", "IDLE", "RUNNING", "JAMMED", "PURGING", "NO POWER" };
}

public partial class Ship
{
    /// <summary>The jump drive's setting (<see cref="EngRoom.Tunes"/>), its wear (0 to 100) and the tuned jumps since it was last serviced.</summary>
    public int Tune; public double DriveWear; public int Tuned;
    /// <summary>Route spare reactor power to the drive while it charges, shedding every load not marked to keep for the length of the charge.</summary>
    public bool Boost;
    /// <summary>Each load's priority for the load manager, by device (<see cref="EngRoom.Prio"/>), and how many loads it has shed now.</summary>
    public int[] Prio = EngRoom.Prio(); public int ShedLevel;
    /// <summary>How fast the charge runs, nominal seconds a second, fixed when it starts: the setting, spare power routed to it, a fault. And the kW routed to it now.</summary>
    public double ChargeRate = 1, Boosting;
    /// <summary>The device the drive is, and whether it has a fault (from wear, or anything else that broke it).</summary>
    [JsonIgnore] public bool DriveFault => Faults.Any(f => f.Kind == "device" && f.Target == DriveName);
    public const string DriveName = "Supercruise drive";
    /// <summary>The setting the drive runs on: standard while it has a fault.</summary>
    [JsonIgnore] public int TuneNow => DriveFault ? 0 : Tune;
    /// <summary>Her drive's reach against an ordinary one, with the setting: what <see cref="JumpDrive.Range"/> and the route planner take.</summary>
    [JsonIgnore] public double Drive => H.Drive * EngRoom.ReachK(TuneNow);
    /// <summary>Fuel a jump burns against the plain sum for her mass, with the setting.</summary>
    [JsonIgnore] public double JumpBurn => EngRoom.BurnK(TuneNow);
    /// <summary>Seconds the drive would take to charge now, without spare power: the setting and any fault.</summary>
    [JsonIgnore] public double ChargeSecs => JumpDrive.Charge / (EngRoom.ChargeK(TuneNow) * (DriveFault ? EngRoom.FaultCharge : 1));
    double Cap => Dock == DockState.Docked ? 60 : Fuel > 0 ? ReactorMax * Reactor / 100 : 0;

    /// <summary>How fast a charge starting now would run: the setting, a fault, and with <see cref="Boost"/> the spare reactor power once the drive takes its own and every load not marked to keep is shed.</summary>
    public double ChargeRateNow(out double boostKw)
    {
        var defs = Def.Devices; double other = 0; int di = -1; for (int i = 0; i < Devs.Length; i++) { if (defs[i].Id == "drive") { di = i; continue; } if (!(Boost && Prio[i] >= 1)) other += Devs[i].Load; }
        double spare = Math.Max(0, Cap - other - (di >= 0 ? defs[di].Work : 0)); boostKw = Boost ? Math.Min(spare, EngRoom.BoostKw) : 0;
        return EngRoom.ChargeK(TuneNow) * (DriveFault ? EngRoom.FaultCharge : 1) * (1 + EngRoom.BoostMax * boostKw / EngRoom.BoostKw);
    }

    /// <summary>The load manager, once a systems step. While more is drawn than the reactor gives and the battery is below <see cref="EngRoom.ShedAt"/>, it sheds one load a step, first-to-go loads before normal ones (and those only below <see cref="EngRoom.ShedMore"/>), the biggest draw first; it puts one back a step once its full draw fits in what the reactor has spare, or the battery is past <see cref="EngRoom.RestoreAt"/>, normal loads first. So one machine of two may run on while the other waits.</summary>
    void Manage(double cap, double total, double now)
    {
        double b = Battery / BatteryMax; var defs = Def.Devices; int Pr(int i) => i < Prio.Length && defs[i].Id != "drive" ? Prio[i] : 0;
        if (total > cap && b < EngRoom.ShedAt)
        {
            int pick = -1; for (int i = 0; i < Devs.Length; i++) { var v = Devs[i]; if (v.Shed || !v.Powered || Pr(i) == 0 || Pr(i) == 1 && b >= EngRoom.ShedMore) continue; if (pick < 0 || Pr(i) > Pr(pick) || Pr(i) == Pr(pick) && v.Load > Devs[pick].Load + 1e-9) pick = i; }
            if (pick >= 0) { Devs[pick].Shed = true; ShedLevel++; Note(now, $"Load manager: battery at {b * 100:0}%, {total:0.0} kW wanted against {cap:0.0} kW. Shed: {defs[pick].Name}"); }
            return;
        }
        int back = -1; for (int i = 0; i < Devs.Length; i++) { if (!Devs[i].Shed) continue; if (Pr(i) == 0) { back = i; break; } if (b <= EngRoom.RestoreAt && defs[i].Work > cap - total - 0.5) continue; if (back < 0 || Pr(i) < Pr(back)) back = i; }
        if (back >= 0) { Devs[back].Shed = false; ShedLevel = Math.Max(0, ShedLevel - 1); Note(now, $"Load manager: restored {defs[back].Name}"); }
    }
    /// <summary>Whether a load is off for a boosted charge: every load not marked to keep, while the drive charges with spare power routed to it.</summary>
    public bool ForCharge(int i) => Boost && Jumping == 1 && i < Prio.Length && Prio[i] > 0 && Def.Devices[i].Id != "drive";

    /// <summary>The module machines, once a systems step: the job's progress on the ship's power, pieces into the hold, wear from each piece, jams when worn (at a count, never at random), purges, and the queued job.</summary>
    void Machines(double dt, double now)
    {
        for (int i = 0; i < 2; i++)
        {
            var s = Slots[i]; if (s.Module is "" or "medbay") continue; bool on = D("slot" + i).Powered; string name = $"{Items.Modules.First(m => m.Id == s.Module).Name} in slot {"AB"[i]}";
            if (s.Purge > 0) { if (on && (s.Purge -= dt) <= 0) { s.Purge = 0; s.Jam = false; s.Run = 0; Note(now, $"{name}: jam purged"); } continue; }
            if (s.Jam) { if (s.Auto && on) { s.Purge = EngRoom.PurgeTime; s.Wear = Math.Min(100, s.Wear + EngRoom.PurgeWear); } continue; }
            if (s.Recipe == "") { if (s.Next != "" && Items.Recipes.FirstOrDefault(x => x.Id == s.Next) is { } nx && TakeInputs(nx)) { s.Recipe = nx.Id; s.Progress = 0; s.Repeat = Math.Max(1, s.NextN); s.Next = ""; s.NextN = 0; } continue; }
            if (!on) continue; var rc = Items.Recipes.First(x => x.Id == s.Recipe); s.Progress += dt; if (s.Progress < rc.Seconds) continue;
            Cargo[rc.Out] = Cargo.GetValueOrDefault(rc.Out) + rc.Count; s.Progress = 0; s.Recipe = --s.Repeat > 0 && TakeInputs(rc) ? s.Recipe : "";
            s.Wear = Math.Min(100, s.Wear + EngRoom.MachineWear); s.Run++;
            if (s.Run >= EngRoom.JamEvery(s.Wear)) { s.Jam = true; Note(now, $"{name} jammed: worn {s.Wear:0}%, {s.Run} pieces since it was last cleared"); }
        }
    }
    /// <summary>Clears a jam at once, as a hand does; or starts the module's purge cycle, as its controller and the ship's computer do.</summary>
    public bool ClearJam(int i, bool hand, double now)
    {
        var s = Slots[i]; if (!s.Jam) return false; if (hand) { s.Jam = false; s.Purge = 0; s.Run = 0; Note(now, $"Slot {"AB"[i]} jam cleared by hand"); return true; }
        if (s.Purge > 0) return false; s.Purge = EngRoom.PurgeTime; s.Wear = Math.Min(100, s.Wear + EngRoom.PurgeWear); return true;
    }
    /// <summary>Stops a module's job: the pieces of the cycle under way go back to the hold, and the queued job is dropped.</summary>
    public void StopJob(int i)
    {
        var s = Slots[i]; if (s.Recipe != "" && Items.Recipes.FirstOrDefault(x => x.Id == s.Recipe) is { } rc) foreach (var (id, n) in rc.In) Cargo[id] = Cargo.GetValueOrDefault(id) + n;
        s.Recipe = ""; s.Progress = 0; s.Repeat = 0; s.Next = ""; s.NextN = 0;
    }
    /// <summary>A jump made: wear on the drive if it was tuned, and once it is worn past <see cref="EngRoom.FaultWear"/>, a fault with its cause.</summary>
    internal void Jumped(double now)
    {
        double wear = EngRoom.WearPerJump(TuneNow); if (wear <= 0) return; DriveWear = Math.Min(100, DriveWear + wear); Tuned++;
        if (DriveWear >= EngRoom.FaultWear && !DriveFault) { int k = Array.FindIndex(Def.Devices, d => d.Id == "drive"); var f = AddFault("device", DriveName, Def.Devices[k].Room, FixPos(k), 1, $"wear: {Tuned} jumps run tuned since the drive was last serviced ({DriveWear:0}% worn). The coils are out of true", now); if (f != null) Devs[k].Health = Math.Min(Devs[k].Health, 60); }
    }
    /// <summary>A spare part's worth of maintenance by hand: on the drive (0) or a module (1, 2).</summary>
    public void Service(int what, double now)
    {
        if (what == 0) { DriveWear = Math.Max(0, DriveWear - EngRoom.ServiceStep); if (DriveWear < 1) Tuned = 0; Note(now, $"Drive serviced: {DriveWear:0}% worn"); }
        else { var s = Slots[what - 1]; s.Wear = Math.Max(0, s.Wear - EngRoom.ServiceStep); Note(now, $"Slot {"AB"[what - 1]} module serviced: {s.Wear:0}% worn"); }
    }
    /// <summary>What the yard takes off: all wear, at a price (<see cref="World.RepairCost"/>).</summary>
    public void Overhaul() { DriveWear = 0; Tuned = 0; foreach (var s in Slots) { s.Wear = 0; s.Jam = false; s.Purge = 0; s.Run = 0; } }
}

public partial class World
{
    /// <summary>The engine room's console and the machines' own controls: tune, boost, prio, auto, mstop, mqueue. Only from aboard, by somebody the owner lets use her, at the console (the engine room) or at the machine (its room).</summary>
    void EngCmd(Player p, CItem c, Ship? ship)
    {
        if (ship == null || !May(p, ship.Owner)) return; int room = RoomOf(p).room;
        bool atConsole = room == ship.Def.Engine; bool AtSlot(int i) => i is 0 or 1 && (room == ship.Def.Fix("slot" + i).Room || atConsole);
        switch (c.What)
        {
            case "tune": if (!atConsole || c.N is < 0 or > 3 || ship.Tune == c.N) return; ship.Tune = c.N; ship.Note(Now, $"{p.Name} set the jump drive to {EngRoom.Tunes[c.N].ToLower()}{(ship.DriveFault && c.N != 0 ? ": it runs standard until its fault is mended" : "")}"); Event("switch", p.Id, 1); break;
            case "boost": if (!atConsole) return; ship.Boost = c.N != 0; Event("switch", p.Id, 1); break;
            case "prio": { if (!atConsole || c.N is < 0 or > 2) return; int i = Array.FindIndex(ship.Def.Devices, d => d.Id == c.Id); if (i < 0 || c.Id == "drive") return; ship.Prio[i] = c.N; Event("switch", p.Id, 1); break; }
            case "auto": if (!AtSlot(c.N)) return; ship.Slots[c.N].Auto = !ship.Slots[c.N].Auto; Event("switch", p.Id, 1); break;
            case "mstop": if (!AtSlot(c.N) || ship.Slots[c.N].Module is "" or "medbay") return; ship.StopJob(c.N); Event("switch", p.Id, 1); break;
            case "mqueue":
                {
                    var a = c.Id.Split(':'); if (a.Length != 2 || !int.TryParse(a[0], out var si) || !AtSlot(si)) return; var s = ship.Slots[si]; var r = Items.Recipes.FirstOrDefault(x => x.Id == a[1] && x.Machine == s.Module); if (r == null) return;
                    if (!r.Known && !p.Learned.Contains(r.Id)) { Tell(p, "You do not know this recipe. Find or buy the blueprint"); return; } s.Next = r.Id; s.NextN = Math.Clamp(c.N, 1, 50); Event("switch", p.Id, 1); break;
                }
        }
    }
    /// <summary>The best price known for a good in a system: its stations' live bids here, or the price lists heard from there; 0 if none is known.</summary>
    public int WorthIn(string sys, string good)
    {
        if (sys == SysHere) return Econ.Stations.Select(st => st.Bid(good)).DefaultIfEmpty(0).Max();
        int best = 0; foreach (var (id, pr) in Prices) if (StarSystem.SystemOf(id) == sys) best = Math.Max(best, pr.Bid(good)); return best;
    }
    /// <summary>What a run of a recipe gains: its output at the best bid known in a system, less what its inputs would fetch here. Null if no price is known for the output there.</summary>
    public int? Margin(string sys, Recipe r)
    {
        int o = WorthIn(sys, r.Out); if (o <= 0) return null; int i = 0; foreach (var (id, n) in r.In) { int v = WorthIn(SysHere, id); if (v <= 0) v = Items.Get(id).Price; i += v * n; } return o * r.Count - i;
    }
}
