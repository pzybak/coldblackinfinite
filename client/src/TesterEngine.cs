using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the engine room's console and the module machines at work in flight. `tools/shots.sh OUT eng-`.</summary>
public partial class Tester
{
    /// <summary>The ship out in clear space with a refinery in slot B and a fabricator in slot A at work, her drive tuned and worn, the drive charging with spare power routed to it.</summary>
    static void Working(World w, Ship s, bool charge = true, bool jam = false)
    {
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) r.Temp = 19; s.Fuel = s.FuelMax;
        s.Slots[0] = new() { Module = "fabricator", Recipe = "parts", Progress = 6, Repeat = 9, Wear = 12 }; s.Slots[1] = new() { Module = "refinery", Recipe = "steel", Progress = 7.5, Repeat = 23, Wear = jam ? 47 : 31, Next = "wire", NextN = 10, Jam = jam, Auto = !jam };
        s.Cargo["ferrite"] = 46; s.Cargo["cuprite"] = 20; s.Cargo["steel"] = 9; s.Cargo["wire"] = 9; s.Tune = 1; s.DriveWear = 34; s.Tuned = 8; s.Boost = true; s.Battery = s.BatteryMax * 0.7;
        for (int i = 0; i < 60; i++) w.Tick(); if (charge) { s.JumpDest = "s1"; w.Tick(); w.ToggleJump(s); for (int i = 0; i < 60 * 4; i++) w.Tick(); }
    }
    async Task Engines()
    {
        await Shot("eng-console", (w, p, s) => { Working(w, s); p.Frame = s.Id; Stand(p, -0.4, 4.9); Aim2(p, new(-1.15, 1.15, 3.2)); }, 40);
        await Shot("eng-console2", (w, p, s) => { Working(w, s); p.Frame = s.Id; Stand(p, -1.1, 4.0); Aim2(p, new(-1.13, 1.36, 3.2)); }, 40);
        await Shot("eng-console3", (w, p, s) => { Working(w, s, false); s.Tune = 3; s.DriveWear = 62; s.AddFault("device", Ship.DriveName, s.Def.Engine, new(-1.5, 0.8, 6.4), 1, "wear: 15 jumps run tuned since the drive was last serviced (62% worn). The coils are out of true", w.Now); p.Frame = s.Id; Stand(p, -1.1, 4.0); Aim2(p, new(-1.13, 1.36, 3.2)); }, 40);
        await Shot("eng-refinery", (w, p, s) => { Working(w, s, false); w.ToggleSuper(s); p.Frame = s.Id; Stand(p, 0.3, 8.3); Aim2(p, new(2.0, 1.25, 8.3)); }, 40);
        await Shot("eng-jam", (w, p, s) => { Working(w, s, false, true); p.Frame = s.Id; Stand(p, 0.9, 8.0); Aim2(p, new(2.2, 1.5, 8.3)); }, 40);
        await Shot("eng-fab", (w, p, s) => { Working(w, s, false); p.Frame = s.Id; Stand(p, 1.3, 2.2); s.DoorOpen[5] = true; Aim2(p, new(2.3, 1.45, 2.2)); }, 40);
        foreach (var h in new[] { "merlin", "pelican" }) await Shot($"eng-{h}", (w, p, s) => { s = Swap(w, s, h); Working(w, s); p.Frame = s.Id; Stand(p, -0.4, 4.9); Aim2(p, new(-1.15, 1.15, 3.2)); }, 40);
    }
}
