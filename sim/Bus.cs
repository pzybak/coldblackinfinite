using ColdBlack.Sim.Computer;
namespace ColdBlack.Sim;

/// <summary>Connects a computer's ports to the devices its data cables run to. An unwired port reads zero and ignores writes.</summary>
public partial class ShipBus(World w, Ship s, Computer_ c) : IBus
{
    public static readonly string[] Devices = { "terminal", "power", "life", "doors", "nav", "flight", "alarms", "mfd" };
    /// <summary>Register map shown in the workbench.</summary>
    public const string Map = """
        BUS ADDRESS = port * 256 + register.  r = read, w = write. Port numbers are the stock wiring.
        0 terminal  0 rw char out / next key   1,2 rw cursor x,y   3 rw colour 0-7   4 w clear   5 r keys waiting
        1 power     0-5 rw breaker closed   8-13 r circuit load, 0.1 kW   16-21 r rating, 0.1 kW
                    24 r reactor output   25 r battery %   26 r total load   27 r reactor limit
                    32,33 r slot A,B state: 0 empty 1 idle 2 running 3 jammed 4 purging 5 no power
                    34,35 r slot wear %   36,37 r job progress %   38,39 r pieces left   40,41 w purge a jam
                    42,43 w start recipe n of the module's list (0 stops)   44 rw drive setting 0-3
                    45 r drive wear %   46 rw spare power to the charge   47 r charge %   62 r load shed level
                    48-61 rw load priority of device n: 0 keep, 1 normal, 2 first to go
        2 life      1 r air tank %   2 r water %   3 rw heater on   4 rw oxygen generator on   8 r rooms
                    128+16n.. r room n's name, a letter a register
                    16-23 r room pressure, mATM   32-39 r room temp, 0.1 C   48-55 rw vent open   64-71 r fire %
        3 doors     0-7 rw open   16-23 r pressure difference, mATM   24 rw airlock pump (1 fill, 2 empty)
        4 nav       1 r target km   2 r target m (below 32 km)   3,4 r bearing right/up, 0.1 deg   5 r speed, 0.1 m/s
                    6-8 r velocity right/up/back, 0.1 m/s   9 r supercruise 0-2   10 r docked
                    12-14 r target right/up/back, m   15-17 r same in 0.1 m   18 r target index w select
        5 flight    0 rw throttle   1,2 w strafe right/up   3-5 w pitch/yaw/roll   (all -1000..1000)
                    6 rw flight assist   7 rw autopilot   8 w supercruise toggle   9 rw program has the stick
        6 alarms    0 rw cabin light %   1 rw buzzer   2 r alarm bits: leak fire breaker air cold power gravity
        7 mfd       same as terminal, output only
        255 cpu     0 rw timer ms   1 r clock s   2 r clock ms   3 r random   5 rw memory bank
        KESTREL ROOMS 0 cockpit 1 cabin 2 corridor 3 life support 4 airlock 5 workshop 6 engineering 7 cargo
        KESTREL DOORS 0 cockpit 1 cabin 2 life support 3 inner lock 4 outer lock 5 workshop 6 engineering 7 cargo
        Other hulls number their own: type rooms at the prompt.
        """;
    /// <summary>A room's name as the ship computer prints it: eleven letters at most, the second word cut short.</summary>
    static string Short(string n) { n = n.ToLowerInvariant(); if (n.Length <= 11) return n; var w = n.Split(' '); return w.Length > 1 && w[0].Length < 7 ? $"{w[0]} {w[1][..Math.Min(w[1].Length, 8 - w[0].Length)]}." : n[..10] + "."; }
    static ushort S(double v) => (ushort)(short)Math.Clamp(v, -32768, 32767);
    static ushort U(double v) => (ushort)Math.Clamp(v, 0, 65535);
    static double N(ushort v) => Math.Clamp((short)v / 1000.0, -1, 1);
    string Dv(int port) { if (port >= c.Wiring.Length) return ""; var d = c.Wiring[port]; foreach (var f in s.Faults) if (f.Kind == "data" && f.Target == d) return ""; return d; }   /* a data line cut by a hit is no line at all */

    public ushort In(int port, int r)
    {
        switch (Dv(port))
        {
            case "terminal": return c.Term.In(r);
            case "mfd": return r is 1 or 2 ? s.Mfd.In(r) : (ushort)0;
            case "power":
                if (r < 6) return (ushort)(s.Breakers[r].Closed ? 1 : 0); if (r is >= 8 and < 14) return U(s.Breakers[r - 8].Load * 10); if (r is >= 16 and < 22) return U(s.Breakers[r - 16].Rating * 10);
                double cap = s.Fuel > 0 ? s.ReactorMax * s.Reactor / 100 : 0, tot = s.Breakers.Sum(b => b.Load);
                if (r is >= 32 and < 40) { var sl = s.Slots[r % 2]; return ((r - 32) / 2) switch { 0 => (ushort)sl.State(s.D("slot" + r % 2).Powered), 1 => U(sl.Wear), 2 => sl.Recipe == "" ? (ushort)0 : U(sl.Progress / Items.Recipes.First(x => x.Id == sl.Recipe).Seconds * 100), _ => sl.Recipe == "" ? (ushort)0 : (ushort)Math.Max(0, sl.Repeat) }; }
                if (r is >= 48 and < 62) return r - 48 < s.Prio.Length ? (ushort)s.Prio[r - 48] : (ushort)0;
                return r switch { 24 => U(Math.Min(tot, cap) * 10), 25 => U(s.Battery / s.BatteryMax * 100), 26 => U(tot * 10), 27 => U(cap * 10), 44 => (ushort)s.Tune, 45 => U(s.DriveWear), 46 => (ushort)(s.Boost ? 1 : 0), 47 => s.Jumping == 1 ? U(s.JumpT / JumpDrive.Charge * 100) : (ushort)0, 62 => (ushort)s.ShedLevel, _ => 0 };
            case "life":
                int n = s.Rooms.Length; if (r is >= 16 and < 24) return r - 16 < n ? U(s.P(r - 16) * 1000) : (ushort)0; if (r is >= 32 and < 40) return r - 32 < n ? S(s.Rooms[r - 32].Temp * 10) : (ushort)0; if (r is >= 48 and < 56) return (ushort)(r - 48 < n && s.Rooms[r - 48].Valve > 0.02 ? 1 : 0); if (r is >= 64 and < 72) return r - 64 < n ? U(s.Rooms[r - 64].Fire * 100) : (ushort)0;
                if (r == 8) return (ushort)n; if (r is >= 128 and < 256) { var nm = (r - 128) / 16 < n ? Short(s.Def.Rooms[(r - 128) / 16].Name) : ""; return (ushort)(r % 16 < Math.Min(nm.Length, 11) ? nm[r % 16] : r % 16 < 11 ? ' ' : 0); }
                return r switch { 1 => U(s.Air / s.AirMax * 100), 2 => U(s.Water * 100 / s.WaterMax), 3 => (ushort)(s.D("heater").On ? 1 : 0), 4 => (ushort)(s.D("o2gen").On ? 1 : 0), _ => 0 };
            case "doors":
                if (r < 8) return (ushort)(r < s.DoorOpen.Length && s.DoorOpen[r] ? 1 : 0); if (r is >= 16 and < 24 && r - 16 < s.DoorOpen.Length) { var d = s.Def.Doors[r - 16]; return U(Math.Abs(s.P(d.A) - s.P(d.B)) * 1000); }
                return r == 24 ? (ushort)(s.AirlockPump > 0 ? 1 : s.AirlockPump < 0 ? 2 : 0) : (ushort)0;
            case "nav":
                if (!s.D("sensors").Powered) return 0;
                var t = s.Rot.Inv() * (w.TargetPos(s) - s.Pos); var v = s.Rot.Inv() * (s.Vel - s.RefVel);
                return r switch
                {
                    1 => U(t.Length / 1000), 2 => U(Math.Min(t.Length, 32000)), 3 => S(DMath.Atan2(t.X, -t.Z) * 573), 4 => S(DMath.Atan2(t.Y, Math.Sqrt(t.X * t.X + t.Z * t.Z)) * 573), 5 => S((s.Super == Sc.On ? s.ScSpeed : v.Length) * 10), 6 => S(v.X * 10), 7 => S(v.Y * 10), 8 => S(v.Z * 10),
                    9 => (ushort)s.Super, 10 => (ushort)(s.Dock == DockState.Docked ? 1 : 0), 12 => S(t.X), 13 => S(t.Y), 14 => S(t.Z), 15 => S(t.X * 10), 16 => S(t.Y * 10), 17 => S(t.Z * 10), 18 => (ushort)Math.Max(0, w.Targets().FindIndex(x => x.id == s.Target)), 19 => (ushort)w.Targets().Count, _ => 0
                };
            case "flight": return r switch { 0 => S(s.Throttle * 1000), 6 => (ushort)(s.Assist ? 1 : 0), 7 => (ushort)s.Autopilot, 9 => (ushort)(s.CpuControl ? 1 : 0), _ => 0 };
            case "alarms": return r switch { 0 => (ushort)s.LightLevel, 1 => (ushort)(s.Buzzer ? 1 : 0), 2 => (ushort)s.AlarmBits, _ => 0 };
        }
        return 0;
    }
    public void Out(int port, int r, ushort v)
    {
        switch (Dv(port))
        {
            case "terminal": c.Term.Out(r, v); break;
            case "mfd": s.Mfd.Out(r, v); break;
            case "power":
                if (r < 6) { s.Breakers[r].Closed = v != 0; } else if (r is 40 or 41 && v != 0) s.ClearJam(r - 40, false, w.Now); else if (r is 42 or 43) Start(r - 42, v); else if (r == 44 && v < 4) s.Tune = v; else if (r == 46) s.Boost = v != 0;
                else if (r is >= 48 and < 62 && r - 48 < s.Prio.Length && s.Def.Devices[r - 48].Id != "drive") s.Prio[r - 48] = Math.Min((int)v, 2); break;
            case "life": if (r is >= 48 and < 56 && r - 48 < s.Rooms.Length) s.Rooms[r - 48].Valve = v != 0 ? 1 : 0; else if (r == 3) s.D("heater").On = v != 0; else if (r == 4) s.D("o2gen").On = v != 0; break;
            case "doors": if (!s.D("doors").Powered) break; if (r < s.DoorOpen.Length) { if (v != 0 || r != s.ForcedDoor) s.DoorOpen[r] = v != 0; } else if (r == 24) s.AirlockPump = v == 1 ? 1 : v == 2 && !s.DoorOpen[s.Def.LockIn] && !s.DoorOpen[s.Def.LockOut] ? -1 : 0; break;
            case "nav": if (r == 18) { var l = w.Targets(); if (v < l.Count) s.Target = l[v].id; } break;
            case "flight":
                if (!s.D("flight").Powered) break;
                switch (r)
                {
                    case 0: if (s.CpuControl) s.Throttle = N(v); break; case 1: if (s.CpuControl) s.Strafe.X = N(v); break; case 2: if (s.CpuControl) s.Strafe.Y = N(v); break;
                    case 3: if (s.CpuControl) s.Rates.X = N(v); break; case 4: if (s.CpuControl) s.Rates.Y = N(v); break; case 5: if (s.CpuControl) s.Rates.Z = N(v); break;
                    case 6: s.Assist = v != 0; break; case 7: w.SetAutopilot(s, v); break; case 8: if (v != 0) w.ToggleSuper(s); break; case 9: s.CpuControl = v != 0; s.Throttle = 0; s.Strafe = s.Rates = D3.Zero; break;
                }
                break;
            case "alarms": if (r == 0) s.LightLevel = Math.Min((int)v, 100); else if (r == 1) s.Buzzer = v != 0; break;
        }
    }
}
public partial class ShipBus
{
    /// <summary>The computer starts a module on the n-th recipe of its list, as many as the hold has inputs for (up to 50), or stops it with 0. Only recipes its owner may make.</summary>
    void Start(int slot, ushort n)
    {
        var sl = s.Slots[slot]; if (sl.Module is "" or "medbay") return; if (n == 0) { s.StopJob(slot); return; } if (sl.Recipe != "" || sl.Jam || sl.Purge > 0) return;
        var list = Items.Recipes.Where(x => x.Machine == sl.Module).ToList(); if (n > list.Count) return; var rc = list[n - 1]; if (!rc.Known && !(w.Who(s.Owner)?.Learned.Contains(rc.Id) ?? false)) return;
        int can = rc.In.Min(i => (s.Cargo.GetValueOrDefault(i.id) - s.Sealed.GetValueOrDefault(i.id)) / i.n); if (can < 1 || !s.TakeInputs(rc)) return; sl.Recipe = rc.Id; sl.Progress = 0; sl.Repeat = Math.Min(can, 50);
    }
}
/// <summary>The derelict's bus: its terminal, and the vault door on port 3 where the ship's doors would be.</summary>
public class WreckBus(WreckState k, Computer_ c) : IBus
{
    public ushort In(int port, int r) => port == 0 ? r == 15 ? (ushort)1 : c.Term.In(r) : port == 3 && r == 2 ? (ushort)(k.VaultOpen ? 1 : 0) : (ushort)0;
    public void Out(int port, int r, ushort v) { if (port == 0) c.Term.Out(r, v); else if (port == 3 && r == 2) k.VaultOpen = v != 0; }
}
public partial class WreckState { public string Id = ""; public bool VaultOpen, RecorderTaken; /* when its soft airlock was cut, 0 if never */ public double VentedAt; /* when salvage began */ public double Touched; /* pieces stripped, and for each machine its cut clamps (1 to 8), isolator (16) and removal (32) */ public Dictionary<string, int> Cut = new(); public Dictionary<string, Dictionary<string, int>> Loot = new(); public Computer_ Computer = new(); [System.Text.Json.Serialization.JsonIgnore, Net] public Dictionary<string, Layout> Grids = new(); }
