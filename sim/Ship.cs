using System.Text.Json.Serialization;
using ColdBlack.Sim.Computer;
namespace ColdBlack.Sim;

public class RoomState { public double Gas, Temp = 20, Valve = 1, Fire; /* how much of the gas is air from outside that nobody can breathe, 0 to 1 */ public double Foul; }
public class Breaker { public double Rating, Heat, Load; public bool Closed = true, Bypass; }
public partial class Dev { public int Circuit; public bool On = true, Cable = true, Powered; public double Health = 100, Load, Work; }
/// <summary>A concrete thing that is broken, where it is, and what caused it. Nothing lands here at random.</summary>
public class Fault
{
    public int Id; public string Kind = "", Target = "", Cause = ""; public int Room; public D3 Pos; public double Sev;
    [JsonIgnore] public string Need => Kind switch { "breach" => "patch", "cable" or "data" => "cable", "duct" => "sealant", _ => "parts" };
    [JsonIgnore] public string Label => Kind switch { "breach" => "Hull breach", "cable" => $"Cut cable: {Target}", "duct" => "Cut air duct", "data" => $"Cut data line: {Target}", _ => $"Damaged: {Target}" };
}
public class Terminal
{
    public const int W = 64, H = 24; public ushort[] Cells = new ushort[W * H]; public int X, Y, Attr; [NoNet] public Queue<ushort> Keys = new(); public int Version, Poke; public ushort[] Front = new ushort[W * H]; // last finished frame, for displays that redraw in a loop
    public void Put(ushort c)
    {
        Version++;
        switch (c)
        {
            case 10: X = 0; Y++; break; case 13: X = 0; break;
            case 8: if (X > 0) X--; else if (Y > 0) { Y--; X = W - 1; } Cells[Y * W + X] = 0; break;
            case 12: Array.Copy(Cells, Front, Cells.Length); Array.Clear(Cells); X = Y = 0; break;
            default: Cells[Y * W + X] = (ushort)(c & 255 | Attr << 8); if (++X >= W) { X = 0; Y++; } break;
        }
        if (Y >= H) { Array.Copy(Cells, W, Cells, 0, W * (H - 1)); Array.Clear(Cells, W * (H - 1), W); Y = H - 1; }
    }
    public ushort In(int reg) => reg switch { 0 => Keys.Count > 0 ? Keys.Dequeue() : (ushort)0, 1 => (ushort)X, 2 => (ushort)Y, 3 => (ushort)Attr, 5 => (ushort)Keys.Count, _ => 0 };
    public void Out(int reg, ushort v)
    {
        switch (reg)
        {
            case 0: Put(v); break; case 1: X = Math.Min((int)v, W - 1); break; case 2: Y = Math.Min((int)v, H - 1); break; case 3: Attr = v & 7; break; case 4: Put(12); break;
            case 6: Poke = v % Cells.Length; break; case 7: Cells[Poke] = (ushort)(v & 0x7FF); Poke = (Poke + 1) % Cells.Length; Version++; break;
        }
    }
    public string Text(bool front = false) { var Cells = front ? Front : this.Cells; return string.Join("\n", Enumerable.Range(0, H).Select(y => new string(Enumerable.Range(0, W).Select(x => (char)(Cells[y * W + x] & 255) is var c && c >= 32 ? c : ' ').ToArray()).TrimEnd())); }
}
/// <summary>A computer: a CPU, its screen, and the data cables plugged into its ports.</summary>
public class Computer_
{
    public string Name = "", Device = ""; [NoNet] public Cpu Cpu = new(); public string[] Wiring = Array.Empty<string>(); public Terminal Term = new(); public string Source = "", Lang = "asm"; public bool Running;
}
public partial class SlotState { public string Module = "", Recipe = ""; public double Progress; public int Repeat; }

public enum DockState { Free, Settling, Lowering, Docked, Raising, /* below, in storage */ Stored, /* on its way back up */ Recall }
public enum Sc { Off, Charging, On }

public partial class Ship
{
    public string Id = "", Name = "", Owner = "", /* which hull: HullDef.Of. Saves from before there was a choice have none, and are Kestrels */ Model = "kestrel"; [NoNet] public D3 Pos, Vel, RefVel, AngVel; [NoNet] public Quat Rot = Quat.Identity;
    public RoomState[] Rooms = Array.Empty<RoomState>(); public bool[] DoorOpen = Array.Empty<bool>(); public Breaker[] Breakers = Array.Empty<Breaker>(); public Dev[] Devs = Array.Empty<Dev>(); public List<Fault> Faults = new(); public int NextFault = 1;
    public double Hull = 100, Fuel = 70, Air = 380, Water = 85, Battery = 2400, Reactor = 100, AirlockPump; /* set while the airlock is meant to be empty: its supply valve is held shut */ public bool LockVented;
    /// <summary>Asked for from outside: open the outer door once the airlock is empty.</summary>
    public bool LockCycle;
    /// <summary>A door someone has just cranked open by hand. Its motor cannot shut it until they let go.</summary>
    [JsonIgnore, Net] public int ForcedDoor = -1; [JsonIgnore] public double ForcedT; public const double ForcedHold = 4;
    /// <summary>What this hull carries: tanks, battery, reactor and hold, from its HullDef.</summary>
    [JsonIgnore] public double AirMax => H.Air; [JsonIgnore] public double BatteryMax => H.Battery; [JsonIgnore] public double ReactorMax => H.Reactor; [JsonIgnore] public double HoldMax => H.Hold; [JsonIgnore] public double FuelMax => H.Fuel; [JsonIgnore] public double WaterMax => H.Water;
    public Computer_[] Computers = Array.Empty<Computer_>(); public SlotState[] Slots = { new(), new() }; public Dictionary<string, int> Cargo = new(); public Layout Grid = new();
    /* air going through each doorway right now, A to B, in room volumes (m³ at 1 atm) a second */ [JsonIgnore, Net] public double[] Flow = new double[8]; [JsonIgnore, Net] public Dictionary<string, int> Sealed = new(); [JsonIgnore, Net] public List<Crate> Crates = new(); public Terminal Mfd = new(); public int LightLevel = 100; /* the spare hull patch in the airlock locker, replaced at every dock */ public bool PatchTaken; [JsonIgnore] public bool Safe; /* debug mode: nothing harms it */ [JsonIgnore, Net] public Threat? Warn; public bool LockerEmpty, /* the drill came with the suit, once */ DrillTaken, Buzzer, Destroyed, BusUp = true;
    // flight
    [NoNet] public double Throttle; [NoNet] public D3 Strafe, Rates; [NoNet] public bool Assist = true, CpuControl; [NoNet] public int Autopilot; public string ApNote = "", Target = ""; [NoNet] public Sc Super; [NoNet] public double ScCharge, ScSpeed; public string ScFrom = ""; public bool ScClear;
    [NoNet] public DockState Dock; [NoNet] public string DockedAt = ""; [NoNet] public double DockT; public bool Cleared; public D3 DockFrom; public Quat DockRot;
    /// <summary>Standing on the ground of a body: the ground frame it stands in (see World.GroundPose), and its place and attitude in that frame. Its world pose is worked out from these every tick, so it turns with the ground.</summary>
    public bool Landed; public string LandedAt = ""; public D3 LandPos; public Quat LandRot = Quat.Identity;
    /// <summary>Landing gear asked for down; how far down it is, 0 to 1 (moves on every copy from Gear); seconds since touching down, for the springs.</summary>
    public bool Gear; [JsonIgnore] public double GearT, LandT = 99;
    /// <summary>Where the set-down autopilot means to land, as a direction from the body's centre in the body's own axes.</summary>
    public D3 LandAim;
    /// <summary>The berth it stands in or is cleared for, who cleared it, and its place in a queue.</summary>
    [NoNet] public int Bay; public string ClearedBy = "", Queued = ""; public double ClearedAt, QueuedAt; [NoNet] public double SeenAt; public bool ToStore; [JsonIgnore, Net] public double Grace;
    public List<string> Log = new(); [NoNet] public double SysAcc; public int AlarmBits;
    [JsonIgnore] public D3 Felt;                        // thrust acceleration in the ship's own axes: what loose objects feel
    [JsonIgnore] public HullDef H => HullDef.Of(Model); [JsonIgnore] public StructureDef Def => H.Def;
    [JsonIgnore] public string Ref = "";                // what speed is measured against

    public static readonly double[] Ratings = { 10, 12, 10, 18, 9, 9 };
    /// <summary>The reactor output one unit of fuel an hour is good for, give or take: a bigger reactor working as hard burns more.</summary>
    public const double FuelKw = 36;
    public Dev D(string id) { var a = Def.Devices; for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return Devs[i]; return Devs[-1]; }   /* no closure: asked many times a tick */
    /// <summary>Gas coming into a room, and how foul it is: the room's foulness becomes the mixture's.</summary>
    static void Mix(RoomState r, double g, double foul) { if (g <= 0) return; double t = r.Gas + g; r.Foul = t > 1e-9 ? (r.Foul * Math.Max(0, r.Gas) + foul * g) / t : foul; r.Gas = t; }
    /// <summary>How much of a room's air can be breathed, as a pressure in atm.</summary>
    public double Good(int room) => room < 0 ? (OutFoul && Dock == DockState.Free ? 0 : ExtP) : Rooms[room].Foul > 0.15 ? 0 : P(room) * (1 - Rooms[room].Foul);   /* past a little of it, the outside air poisons whatever good air is left */
    /// <summary>What pumping the airlock out brings it to: docked, nothing, the old way; on a world, the pressure of its air.</summary>
    [JsonIgnore] public double LockTo => Dock == DockState.Docked ? 0 : ExtP;
    public double P(int room) => room < 0 ? ExtP : Rooms[room].Gas / Def.Rooms[room].Box.Volume;
    /// <summary>The air in the bay it stands in, 0 to 1 atm: pumped down before the lift moves and up again after it, while docked or on the pad.</summary>
    /// <summary>The gate of her bay at a port on the ground (sim/BayGates.cs): 0 shut, 1 opening (the bay pumping down), 2 open, 3 shutting (filling again).</summary>
    public int Gate;
    public double BayP = 1; /* set when it has asked to leave: the bay is being pumped down under it */ public bool Venting; /* how far a docking tube has reached out to it, 0 to 1 */ public double Tube; [JsonIgnore, Net] public bool Held;
    [JsonIgnore] public double ExtP => Dock == DockState.Docked ? BayP : Open;
    /// <summary>On the ground of a world with air fit to breathe: that air, 0 to 1 atm, which comes in through an open airlock. Air nobody can breathe counts as none: the lock keeps it out as it does vacuum. And how warm it is out there, °C.</summary>
    [JsonIgnore, Net] public double Open, OutT = -90; /* whether the air outside, when there is any, cannot be breathed */ [JsonIgnore, Net] public bool OutFoul;
    /// <summary>How hot the skin is, K, and how hard the air pushes on the hull, Pa. Every copy works them out from how she flies.</summary>
    [JsonIgnore] public double Skin = 250, Push;
    /// <summary>What a hole in the hull lets in: the bay's air, but only a tube's air at the airlock, the rest of the hull still being in vacuum.</summary>
    [JsonIgnore] public double Around => Tube > 0 ? 0 : ExtP;
    [JsonIgnore] public bool GravityOn => D("grav").Powered || Dock == DockState.Docked;
    /// <summary>Whether a room has weight. On the ground every room has: the body's own, or the plates' if they are on. The airlock's floor plates cut out when it is pumped down, so nobody is thrown at the outer door when it opens: boots, or float.</summary>
    double[] _openT = Array.Empty<double>();
    /// <summary>A room short of air that is holed or has its air valve shut. The airlock is not one: its own pump and panel see to it.</summary>
    public bool CutOff(int i) => i >= 0 && i != Def.Airlock && P(i) < 0.9 && (Rooms[i].Valve < 0.02 || Faults.Any(f => f.Kind == "breach" && f.Room == i));
    public bool Heavy(int room) => Landed ? room >= 0 : GravityOn && room >= 0 && (room != Def.Airlock || P(room) > 0.3);
    [JsonIgnore] public bool ScReady => D("drive").Powered && Fuel > 0.5;
    public double CargoBulk() => Cargo.Sum(c => Items.Get(c.Key).Bulk * c.Value);
    public void Note(double now, string s) { Log.Add($"{(long)now / 3600:00}:{(long)now / 60 % 60:00}:{(long)now % 60:00}  {s}"); if (Log.Count > 60) Log.RemoveAt(0); }

    /// <summary>A ship as the yard hands it over. The Kestrel comes as the lender found her, tanks part full; a new hull comes full.</summary>
    public static Ship New(string id, string name, string model = "kestrel")
    {
        var s = new Ship { Id = id, Name = name, Model = model }; var d = s.Def; if (model != "kestrel") { s.Fuel = s.FuelMax; s.Air = s.AirMax; s.Water = s.WaterMax; s.Battery = s.BatteryMax; }
        s.Rooms = d.Rooms.Select(r => new RoomState { Gas = r.Box.Volume }).ToArray(); s.DoorOpen = new bool[d.Doors.Count]; s.Breakers = Ratings.Select(r => new Breaker { Rating = r }).ToArray(); s.Devs = d.Devices.Select(x => new Dev { Circuit = x.Circuit }).ToArray();
        s.Computers = new[] { new Computer_ { Name = "Ship computer", Device = "computer", Cpu = new(Tier.Basic), Wiring = new[] { "terminal", "power", "life", "doors", "nav", "flight", "alarms", "mfd" } }, new Computer_ { Name = "Door interlock", Device = "plc", Cpu = new(Tier.Plc), Wiring = new[] { "doors", "life", "", "" } } };
        FlashStock(s.Computers[0], "latticeos.asm"); FlashStock(s.Computers[1], "interlock.lc"); s.Rearm(); s.DrillTaken = s.PatchTaken = true; return s;   /* the locker holds only the suit */
    }
    public static string Asset(string n) { using var st = typeof(Ship).Assembly.GetManifestResourceStream(n)!; return new StreamReader(st).ReadToEnd(); }
    static readonly Dictionary<string, Image> StockCache = new();
    public static void FlashStock(Computer_ c, string asset)
    {
        Image img; lock (StockCache) if (!StockCache.TryGetValue(asset, out img!)) { var src = Asset(asset); StockCache[asset] = img = Assembler.Build(asset.EndsWith(".lc") ? Compiler.ToAsm(src, true) : src); }
        Array.Clear(c.Cpu.Mem); c.Cpu.Load(img.Words, img.Origin); c.Cpu.RomTop = asset == "latticeos.asm" ? 0x1000 : 0; c.Cpu.Reset();
    }

    // ================================================================== systems, ten times a second
    public void Systems(double dt, double now, bool charging)
    {
        var defs = Def.Devices; double V(int i) => Def.Rooms[i].Box.Volume;
        // --- what each device is trying to do
        double avg = Enumerable.Range(0, Rooms.Length).Where(i => P(i) > 0.3).Select(i => Rooms[i].Temp).DefaultIfEmpty(21).Min();
        D("o2gen").Work = Air < AirMax * 0.985 && Water > 0.2 ? 1 : 0; D("recycler").Work = Water < WaterMax * 0.97 ? 1 : 0; D("heater").Work = avg < 20.5 ? 1 : avg < 21.5 ? D("heater").Work : 0; D("charger").Work = charging ? 1 : 0; D("drive").Work = Super != Sc.Off || Jumping > 0 ? 1 : 0;
        ArmsStep(dt);   /* the guns' draw and the shield's charge (sim/Guns.cs) */
        for (int i = 0; i < 2; i++) D("slot" + i).Work = Slots[i].Recipe != "" && !Slots[i].Jam || Slots[i].Purge > 0 || Slots[i].Module == "medbay" && Slots[i].Progress > 0 ? 1 : 0;
        // --- circuits
        foreach (var b in Breakers) b.Load = 0;
        for (int i = 0; i < Devs.Length; i++)
        {
            var v = Devs[i]; var b = Breakers[v.Circuit]; bool hot = (b.Closed || b.Bypass) && BusUp; bool empty = defs[i].Id.StartsWith("slot") && Slots[defs[i].Id[4] - '0'].Module == "" || Unfitted(defs[i].Id);
            v.Powered = hot && v.Cable && v.Health > 20 && v.On && !empty && !v.Shed && !ForCharge(i); v.Load = v.Powered ? defs[i].Idle + (defs[i].Work - defs[i].Idle) * v.Work : 0; b.Load += v.Load;
        }
        for (int i = 0; i < Breakers.Length; i++)
        {
            var b = Breakers[i]; double over = b.Load / b.Rating - 1; b.Heat = Math.Clamp(b.Heat + (over > 0 ? over * 0.7 + 0.04 : -0.15) * dt, 0, 1.2); if (b.Heat < 1) continue;
            if (!b.Bypass) { b.Closed = false; b.Heat = 0.5; Note(now, $"Breaker {i + 1} {StructureDef.Circuits[i]} tripped: {b.Load:0.0} kW on a {b.Rating:0} kW breaker"); }
            else
            {   // nothing to trip, so the biggest load on the wire burns
                int worst = Enumerable.Range(0, Devs.Length).Where(k => Devs[k].Circuit == i).MaxBy(k => Devs[k].Load); b.Heat = 0.3; var dd = defs[worst]; Devs[worst].Health = Math.Max(0, Devs[worst].Health - 55); Rooms[dd.Room].Fire = Math.Max(Rooms[dd.Room].Fire, 0.35);
                AddFault("device", dd.Name, dd.Room, FixPos(worst), 1, $"overload: {b.Load:0.0} kW through bypassed breaker {i + 1}", now);
            }
        }
        // --- supply
        double total = Breakers.Sum(b => b.Load), cap = Fuel > 0 ? ReactorMax * Reactor / 100 : 0; if (Dock == DockState.Docked) cap = 60;
        Boosting = Jumping == 1 && Boost && D("drive").Powered ? Math.Min(Math.Max(0, cap - total), EngRoom.BoostKw * (ChargeRate / (EngRoom.ChargeK(TuneNow) * (DriveFault ? EngRoom.FaultCharge : 1)) - 1) / EngRoom.BoostMax) : 0; total += Boosting; Manage(cap, total, now);   /* spare power into the drive's charge: straight off the reactor to its capacitors, through no breaker */
        if (Dock != DockState.Docked) Fuel = Math.Max(0, Fuel - dt * (Math.Min(total, cap) / FuelKw) / 480);
        Battery = Math.Clamp(Battery + Math.Min(cap - total, 6) * dt, 0, BatteryMax);
        if (Battery <= 0 && total > cap && BusUp) { foreach (var b in Breakers) b.Closed = false; Note(now, $"Main bus undervoltage: {total:0.0} kW wanted, {cap:0.0} kW available. All breakers opened"); }
        BusUp = cap > 0.5 || Battery > 0;
        // --- life support
        if (D("o2gen").Powered && D("o2gen").Work > 0) { Air = Math.Min(AirMax, Air + 0.5 * dt); Water = Math.Max(0, Water - 0.006 * dt); }
        if (D("recycler").Powered) Water = Math.Min(WaterMax, Water + 0.0045 * dt);
        if (ForcedT > 0 && (ForcedT -= dt) <= 0) ForcedDoor = -1; if (AirlockPump >= 0) LockCycle = false;
        int lk = Def.Airlock; if (AirlockPump < 0) LockVented = true; else if (AirlockPump > 0 || DoorOpen[Def.LockIn]) LockVented = false; bool lockShut = LockVented || DoorOpen[Def.LockOut] || Rooms[lk].Foul > 0.02;   /* no air from the tanks into a lock open to the outside, nor into one still full of the outside's air */
        for (int i = 0; i < Rooms.Length; i++)
        {
            var r = Rooms[i]; double p = P(i); bool duct = !(i == lk && lockShut) && !Faults.Any(f => f.Kind == "duct" && f.Room == i);
            if (duct && r.Valve > 0.02 && p < 0.998 && Air > 0) { var f = Math.Min(Math.Min(Air, 4 * r.Valve * dt), (1 - p) * V(i)); Mix(r, f, 0); Air -= f; }
            if (duct && r.Foul > 0 && D("o2gen").Powered) { r.Foul *= DMath.Exp(-dt / 90); if (r.Foul < 1e-4) r.Foul = 0; }   // the scrubbers take out what came in from outside
            foreach (var f in Faults) if (f.Kind == "breach" && f.Room == i) { double g = (Around - p) * Math.Min(1.2 * f.Sev * dt, V(i) * 0.5); if (g > 0) Mix(r, g, OutFoul ? 1 : 0); else r.Gas += g; }
            if (D("heater").Powered && D("heater").Work > 0 && r.Valve > 0.02 && p > 0.2 && r.Temp < 22) r.Temp += 0.12 * dt;
            if (i == Def.Engine && Fuel > 0 && r.Temp < 24) r.Temp += 0.02 * dt;
            double amb = Dock == DockState.Docked ? 19 : OutT; r.Temp += (amb - r.Temp) * dt / (p < 0.1 ? 500 : 3600);
            if (r.Fire > 0)
            {
                if (p < 0.25) { r.Fire = Math.Max(0, r.Fire - 0.6 * dt); } else { r.Fire = Math.Min(1, r.Fire + 0.012 * dt); r.Gas = Math.Max(0, r.Gas - r.Fire * 0.10 * dt); r.Temp = Math.Min(160, r.Temp + r.Fire * 1.2 * dt); }
                for (int k = 0; k < Devs.Length; k++) if (defs[k].Room == i && Devs[k].Health > 0) { var h0 = Devs[k].Health; Devs[k].Health = Math.Max(0, h0 - r.Fire * 0.5 * dt); if (h0 > 20 && Devs[k].Health <= 20) AddFault("device", defs[k].Name, i, FixPos(k), 1, "fire", now); }
            }
        }
        for (int i = 0; i < DoorOpen.Length; i++)
        {   // the door of a room that cannot keep its air shuts itself behind whoever goes through, by its own spring and not the interlock's program, so one hole does not empty the ship
            var d = Def.Doors[i]; if (_openT.Length != DoorOpen.Length) _openT = new double[DoorOpen.Length]; if (!DoorOpen[i] || d.Hole || d.B < 0 || !CutOff(d.A) && !CutOff(d.B)) { _openT[i] = 0; continue; }
            if ((_openT[i] += dt) >= ForcedHold) { DoorOpen[i] = false; _openT[i] = 0; }
        }
        // --- air and heat move through open doors
        for (int i = 0; i < DoorOpen.Length; i++)
        {
            Flow[i] = 0; if (!DoorOpen[i]) continue; var d = Def.Doors[i]; var a = Rooms[d.A]; double va = V(d.A);
            if (d.B < 0) { double g = (ExtP * va - a.Gas) * (1 - DMath.Exp(-4 * dt)); double of = Dock == DockState.Docked || !OutFoul ? 0 : 1; if (g > 0) Mix(a, g, of); else a.Gas += g; if (ExtP > 0.05) a.Foul += (of - a.Foul) * (1 - DMath.Exp(-0.4 * dt)); Flow[i] = -g / dt; continue; }   // through an open door the air outside mixes in, not only what pressure pushes
            var b = Rooms[d.B]; double vb = V(d.B), eq = (a.Gas + b.Gas) / (va + vb), k = 1 - DMath.Exp(-2.5 * dt), m = (a.Gas - eq * va) * k; Flow[i] = m / dt; if (m > 0) { a.Gas -= m; Mix(b, m, a.Foul); } else { b.Gas += m; Mix(a, -m, b.Foul); } if (a.Foul != b.Foul && a.Gas + b.Gas > 1e-6) { double ef = (a.Foul * a.Gas + b.Foul * b.Gas) / (a.Gas + b.Gas), kf = 1 - DMath.Exp(-0.3 * dt); a.Foul += (ef - a.Foul) * kf; b.Foul += (ef - b.Foul) * kf; }
            double t = (a.Temp * va + b.Temp * vb) / (va + vb), kt = 1 - DMath.Exp(-0.25 * dt); a.Temp += (t - a.Temp) * kt; b.Temp += (t - b.Temp) * kt;
            if (a.Fire > 0.6 && b.Fire == 0 && P(d.B) > 0.4) b.Fire = 0.1; if (b.Fire > 0.6 && a.Fire == 0 && P(d.A) > 0.4) a.Fire = 0.1;
        }
        if (AirlockPump != 0)
        {
            var r = Rooms[lk]; double f = 3.2 * dt;
            if (AirlockPump < 0)   // down to the pressure outside, whatever it is, then the outer door may open
            {
                double to = LockTo * V(lk); if (r.Gas < to) Mix(r, Math.Min(f, to - r.Gas), Dock == DockState.Docked || !OutFoul ? 0 : 1); else { f = Math.Min(f, r.Gas - to); r.Gas -= f; Air = Math.Min(AirMax, Air + f * (1 - r.Foul)); }   /* thicker air outside than in: its vent lets it in */
                if (Math.Abs(r.Gas - to) <= 0.01 * V(lk)) { if (r.Gas < 0.05 * V(lk) && to < 0.05 * V(lk)) { r.Gas = 0; r.Foul = 0; } AirlockPump = 0; if (LockCycle) DoorOpen[Def.LockOut] = true; LockCycle = false; }
            }
            else if (r.Foul > 0.02 && r.Gas > 0.03 * V(lk)) { f = Math.Min(f, r.Gas); r.Gas -= f; Air = Math.Min(AirMax, Air + f * (1 - r.Foul)); if (r.Gas <= 0.03 * V(lk)) { r.Gas = 0; r.Foul = 0; } }   // purged of the outside air before it is filled
            else { f = Math.Min(Math.Min(f, Air), Math.Max(0, V(lk) - r.Gas)); Mix(r, f, 0); Air -= f; if (P(lk) > 0.99 || Air <= 0) AirlockPump = 0; }
        }
        Machines(dt, now);
        int bits = 0; if (Faults.Any(f => f.Kind == "breach") || Enumerable.Range(0, Rooms.Length).Any(i => i != lk && P(i) < 0.6)) bits |= 1; if (Rooms.Any(r => r.Fire > 0)) bits |= 2; if (Breakers.Any(b => !b.Closed)) bits |= 4; if (Air < AirMax * 0.15) bits |= 8; if (avg < 8) bits |= 16; if (Battery < BatteryMax * 0.15) bits |= 32; if (!GravityOn) bits |= 64;
        if (bits != AlarmBits) { AlarmBits = bits; foreach (var c in Computers) if (c.Wiring.Contains("alarms")) c.Cpu.Raise(3); }
    }
    public bool TakeInputs(Recipe r)
    {
        if (r.In.Any(x => Cargo.GetValueOrDefault(x.id) - Sealed.GetValueOrDefault(x.id) < x.n)) return false;
        foreach (var (id, n) in r.In) if ((Cargo[id] -= n) <= 0) Cargo.Remove(id); return true;
    }
    D3 FixPos(int dev) { var d = Def.Devices[dev]; if (d.Fixture != "") { var f = Def.Fix(d.Fixture); return f.Box.Closest(f.Box.Center + f.Face * 9) + new D3(0, 0.1, 0); } var b = Def.Rooms[d.Room].Box; return new(b.Max.X - 0.05, 1.6, b.Center.Z); }
    public Fault? AddFault(string kind, string target, int room, D3 pos, double sev, string cause, double now)
    {
        var old = Faults.FirstOrDefault(f => f.Kind == kind && f.Target == target && f.Room == room && kind != "breach"); if (old != null) { old.Sev = Math.Min(2, old.Sev + sev * 0.5); return old; }
        if (Faults.Count > 24) return null; pos = Def.Repairable(room, pos, kind == "breach"); var n = new Fault { Id = NextFault++, Kind = kind, Target = target, Room = room, Pos = pos, Sev = sev, Cause = cause }; Faults.Add(n); Note(now, $"{n.Label} in {Def.Rooms[room].Name}. Cause: {cause}"); return n;
    }
    public void Repair(Fault f)
    {
        Faults.Remove(f); for (int i = 0; i < Devs.Length; i++) if (Def.Devices[i].Name == f.Target) { if (f.Kind == "cable") Devs[i].Cable = true; else if (f.Kind == "device") Devs[i].Health = 100; }
        if (f.Target == "Reactor") Reactor = 100; if (f.Kind == "device" && f.Target == DriveName) DriveWear = Math.Min(DriveWear, EngRoom.MendedWear);
    }
    /// <summary>Something hit the hull at a point. Damage lands on whatever is behind that spot.</summary>
    public void Impact(D3 at, double energy, string cause, double now, ref Rng r)
    {
        if (Safe) return;
        Hull = Math.Max(0, Hull - energy * 22); if (Hull <= 0) return; if (energy < 0.08) return;
        energy = energy < 0.25 ? energy * energy / 0.25 : energy;   // under about 15 m/s a knock mostly dents the plating: what breaks inside grows with the square, so a fumbled docking is not a death sentence
        int room = Enumerable.Range(0, Def.Rooms.Count).MinBy(i => (Def.Rooms[i].Box.Closest(at) - at).LengthSq); var b = Def.Rooms[room].Box; var p = b.Closest(at); var c = b.Center;
        // put the hole on the nearest wall, reachable at chest height; AddFault moves it to open outer wall
        double dx = (p.X - c.X) / b.Size.X, dz = (p.Z - c.Z) / b.Size.Z; if (Math.Abs(dx) >= Math.Abs(dz)) p.X = dx > 0 ? b.Max.X : b.Min.X; else p.Z = dz > 0 ? b.Max.Z : b.Min.Z; p.Y = Math.Clamp(p.Y, 0.5, 1.7);
        if (r.Unit() < energy * 1.4) { int hr = room; var hp = p; double bd = double.MaxValue; for (int i = 0; i < Def.Rooms.Count; i++) foreach (var q in Def.OuterWall(i)) { var d = (q - at).LengthSq; if (d < bd) { bd = d; hr = i; hp = q; } }   /* the hole is where plating meets space: a room walled in by glass or other rooms leaks through its neighbour */
            AddFault("breach", "", hr, hp, Math.Clamp(energy, 0.08, 1.5), cause, now); }
        for (int i = 0; i < Devs.Length; i++)
        {
            if (Def.Devices[i].Room != room) continue; var n = Def.Devices[i].Name;
            if (r.Unit() < energy * 0.5 && Devs[i].Cable) { Devs[i].Cable = false; AddFault("cable", n, room, new(Math.Clamp(FixPos(i).X + 0.1, b.Min.X + 0.05, b.Max.X - 0.05), 1.75, FixPos(i).Z), 1, cause, now); }
            if (r.Unit() < energy * 0.5) { Devs[i].Health = Math.Max(0, Devs[i].Health - energy * 90); if (Devs[i].Health <= 20) AddFault("device", n, room, FixPos(i), 1, cause, now); }
        }
        if (room == Def.Engine && r.Unit() < energy * 0.6) { Reactor = Math.Max(15, Reactor - energy * 70); AddFault("device", "Reactor", room, Def.ReactorFault, 1, cause, now); }
        if (r.Unit() < energy * 0.4) AddFault("duct", $"{Def.Rooms[room].Name} duct", room, new(c.X + b.Size.X * 0.3, b.Max.Y - 0.2, c.Z), 1, cause, now);
        if (energy > 0.8 && r.Unit() < 0.4) Rooms[room].Fire = Math.Max(Rooms[room].Fire, 0.2);
    }
}
