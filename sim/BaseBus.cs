using ColdBlack.Sim.Computer;
namespace ColdBlack.Sim;

public partial class World
{
    /// <summary>What a player's TermAt says when they stand at a base computer: this and the module's number.</summary>
    public const string ModuleTerm = "bm";
    /// <summary>A base computer's own computer, made with the stock firmware the first time it is wanted.</summary>
    public static Computer_ CompOf(Module m) { if (m.Comp != null) return m.Comp; var c = m.Comp = new Computer_ { Name = "Base computer", Device = "base", Cpu = new(Tier.Basic), Wiring = new[] { "terminal", "power", "life", "modules", "goods" } }; Ship.FlashStock(c, "basecore.lc"); return c; }
    /// <summary>The base computer somebody is at, if they are at one.</summary>
    public Module? TermModule(Player p) => p.AtTerminal && p.TermAt.StartsWith(ModuleTerm) && int.TryParse(p.TermAt[ModuleTerm.Length..], out int id) ? Modules.FirstOrDefault(m => m.Id == id && m.Kind == "computer") : null;
    /// <summary>Each tick, on the server: every base computer runs while its base has power and its owner is in the world.</summary>
    void BaseCpus()
    {
        if (Mirror) return;
        foreach (var m in Modules) { if (m.Kind != "computer" || GroundSys(m.Frame) != SysHere) continue; var c = CompOf(m); var core = CoreOf(m); var b = core != null ? BaseOf(core) : new List<Module> { m }; RunCpu(c, m.On && core != null && Awake(m.Owner) && Stored(b).kwh > 0, new BaseBus(this, b, m)); }
    }
}

/// <summary>A base computer's bus: its terminal, and the base it stands in (power, air and water, each module, its goods). The wiring is fixed: a base computer has no cables to move.</summary>
public class BaseBus(World w, List<Module> b, Module me) : IBus
{
    /// <summary>Kinds of module as the bus numbers them (register 3:64+n).</summary>
    public static readonly string[] Kinds = { "", "core", "battery", "solar", "charger", "hab", "tanks", "icedrill", "melter", "electrolyser", "reactor", "silo", "greenhouse", "refinery", "pad", "drone", "computer" };
    /// <summary>Register map shown in the workbench.</summary>
    public const string Map = """
        BUS ADDRESS = port * 256 + register.  r = read, w = write. A base computer's wiring is fixed.
        0 terminal  0 rw char out / next key   1,2 rw cursor x,y   3 rw colour 0-7   4 w clear   5 r keys waiting
        1 power     0 r stored, 0.1 kWh   1 r capacity, kWh   2 r making, 0.1 kW   3 r using, 0.1 kW
                    4 r sun on the arrays %   5 r reactor fuel, 0.1 days at full power   6 r extractors fed
        2 life      0 r air in the tanks, m3   1 r tanks hold, m3   2 r water, kg   3 r ice, kg
                    4 r hab room pressure, mATM   5 r hab staleness %   6 r greens ripe   7 r habs
        3 modules   0 r how many   64+n r kind of module n (1 core 2 battery 3 solar 4 charger 5 hab 6 tanks
                    7 ice drill 8 melter 9 electrolyser 10 reactor 11 silo 12 greenhouse 13 refinery 14 pad 15 drone
                    16 computer)   128+n rw switched on   192+n r wear %
        4 goods     0 r ore in the silos   1 r silos hold   2 r goods in the refinery bins   3 r minutes to the freight call
                    4 w 1: call the freight hand now   5 r credits from the last call, /10
        255 cpu     0 rw timer ms   1 r clock s   2 r clock ms   3 r random
        """;
    static ushort U(double v) => (ushort)Math.Clamp(v, 0, 65535);
    Module? Core => b.FirstOrDefault(m => m.Kind == "core");
    Module? Pad => b.FirstOrDefault(m => m.Kind == "pad");
    public ushort In(int port, int r)
    {
        switch (port)
        {
            case 0: return me.Comp!.Term.In(r);
            case 1:
                {
                    var (kwh, max) = w.Stored(b); double sun = w.Spot(me.Frame) is { } g ? Math.Max(0, w.SunOver(g.Body, (g.Origin + g.Rot * me.Pos).Norm()).sin) : 0;
                    return r switch { 0 => U(kwh * 10), 1 => U(max), 2 => U((Core?.Gen ?? 0) * 10), 3 => U((Core?.Draw ?? 0) * 10), 4 => U(sun * 100), 5 => U(b.Where(m => m.Kind == "reactor").Sum(m => m.Fuel) / 8640), 6 => (ushort)w.RigsOn(b).Count, _ => 0 };
                }
            case 2:
                {
                    var (air, amax) = World.AirOf(b); var (ice, water) = World.WetOf(b); var hab = b.FirstOrDefault(m => m.Kind == "hab");
                    return r switch { 0 => U(air), 1 => U(amax), 2 => U(water), 3 => U(ice), 4 => hab == null ? (ushort)0 : U(World.RoomP(hab) * 1000), 5 => hab == null ? (ushort)0 : U(hab.Stale * 100), 6 => U(b.Where(m => m.Kind == "greenhouse").Sum(m => Math.Floor(m.Crop))), 7 => (ushort)b.Count(m => m.Kind == "hab"), _ => 0 };
                }
            case 3:
                if (r == 0) return (ushort)b.Count; int n = r & 63; if (n >= b.Count) return 0; var mod = b[n];
                return (r >> 6) switch { 1 => (ushort)Math.Max(0, Array.IndexOf(Kinds, mod.Kind)), 2 => (ushort)(mod.On ? 1 : 0), 3 => U(mod.Wear * 100), _ => 0 };
            case 4:
                return r switch { 0 => U(b.Where(m => m.Kind == "silo").Sum(m => m.Ore.Values.Sum())), 1 => U(b.Count(m => m.Kind == "silo") * World.SiloHolds), 2 => U(b.Where(m => m.Kind == "refinery").Sum(m => m.Bin.Values.Sum())), 3 => Pad is { } p ? U((World.FreightHours - p.Part) * 60) : (ushort)0, 5 => U((Pad?.Gen ?? 0) / 10), _ => 0 };
        }
        return 0;
    }
    public void Out(int port, int r, ushort v)
    {
        if (port == 0) me.Comp!.Term.Out(r, v);
        else if (port == 3 && r >= 128 && r < 192 && r - 128 < b.Count && b[r - 128] is var m && m.Kind is not ("core" or "computer")) m.On = v != 0;   /* everything but the core and the computer itself can be switched */
        else if (port == 4 && r == 4 && v == 1 && Pad is { } p) p.Part = Math.Max(p.Part, World.FreightHours);   /* the call is made at the base's next minute */
    }
}
