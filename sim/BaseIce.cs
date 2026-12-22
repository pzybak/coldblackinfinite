namespace ColdBlack.Sim;

/// <summary>Air and water from the ground: ice lies under some ground (from the body's seed: more towards the poles and on cold worlds, in patches), an ice drill digs it into its hopper, a melter makes water of it, and an electrolyser splits water into air for the base's tanks.
/// The melter has a tap to drink from. Each of them works only while the base has the power for it (<see cref="World.RunBase"/>).</summary>
public partial class World
{
    // ---- tuning
    /// <summary>Ice a drill digs, kg an hour on the richest ground; what its hopper holds, kg. Ice a melter melts, kg an hour; what it holds of water, kg. Water an electrolyser splits, kg an hour, and the air a kg makes, m³.</summary>
    public const double DrillRate = 30, HopperKg = 300, MeltRate = 40, MelterKg = 200, LyseRate = 16, AirPerKg = 0.62;
    /// <summary>A drink from the tap: water from the melter, kg, and what it does for thirst.</summary>
    public const double TapKg = 0.5, TapDrink = 35;

    /// <summary>How much ice lies under the ground at direction n on body i, 0 to 1: none on hot or molten worlds, more towards the poles and on icy worlds, in patches some kilometres across.</summary>
    public double IceIn(int i, D3 n)
    {
        var b = Sys.Bodies[i]; if (b.Kind is BodyKind.Lava or BodyKind.Gas or BodyKind.IceGiant or BodyKind.Star || b.Land == null) return 0; double cold = b.Kind == BodyKind.Ice ? 1 : Math.Clamp((280 - b.TempK) / 160, 0, 1); if (cold <= 0) return 0;
        double lat = Math.Abs(n.Y), polar = Math.Clamp((lat - 0.5) / 0.4, 0, 1); double k = b.R / 2500; double patch = Math.Clamp(0.5 + 1.4 * b.Land.Noise(n.X * k, n.Y * k, n.Z * k, 71) + 0.5 * b.Land.Noise(n.X * k * 4, n.Y * k * 4, n.Z * k * 4, 72), 0, 1);
        double r = cold * (b.Kind == BodyKind.Ice ? 0.5 + 0.5 * patch : patch * patch * (0.35 + 0.65 * polar)); return r < 0.05 ? 0 : Math.Min(1, r);
    }
    /// <summary>The ice under a module where it stands.</summary>
    public double IceUnder(Module m) => Spot(m.Frame) is { } g ? IceIn(g.Body, (g.Origin + g.Rot * m.Pos).Norm()) : 0;
    /// <summary>A base's ice in its drills' hoppers, and its water in its melters, kg.</summary>
    public static (double ice, double water) WetOf(List<Module> b) => (b.Where(m => m.Kind == "icedrill").Sum(m => m.Ice), b.Where(m => m.Kind == "melter").Sum(m => m.Water));
    /// <summary>Takes up to kg of ice (or water) from a base's hoppers (or melters). What it got.</summary>
    static double TakeIce(List<Module> b, double kg) { double got = 0; foreach (var m in b.Where(m => m.Kind == "icedrill")) { double k = Math.Min(kg - got, m.Ice); m.Ice -= k; got += k; } return got; }
    static double TakeWater(List<Module> b, double kg) { double got = 0; foreach (var m in b.Where(m => m.Kind == "melter")) { double k = Math.Min(kg - got, m.Water); m.Water -= k; got += k; } return got; }

    /// <summary>The power each of a base's machines wants this minute, kW above its idle draw, for those that have work to do.</summary>
    List<(Module m, double kw)> Wanting(List<Module> b)
    {
        var (ice, water) = WetOf(b); var (air, amax) = AirOf(b); var l = new List<(Module, double)>();
        foreach (var m in b) { double kw = m.Def.Work - m.Def.Idle; if (Busy(b, m, ice, water, air, amax) && kw > 0) l.Add((m, kw)); }
        return l;
    }
    /// <summary>Whether a module has work to do: switched on, and the cells, ice, water, room or ore it needs there. The client hears its machines by this too.</summary>
    public bool Busy(List<Module> b, Module m, double ice, double water, double air, double amax) => m.On && m.Kind switch { "charger" => m.Cells < RackCells, "icedrill" => m.Ice < HopperKg - 0.01 && IceUnder(m) > 0, "melter" => ice > 0.01 && m.Water < MelterKg - 0.01, "electrolyser" => water > 0.01 && air < amax - 0.01, "greenhouse" => water > 0.01 && m.Crop < CropMax, "refinery" => Refining(b, m), "drone" => Mending(b, m), _ => false };
    /// <summary>What a base's machines make in dt seconds when they run at the share run (0 to 1) of full power: cells, ice, water and air, in that order, so ice dug this minute can be melted in it.</summary>
    void Work(List<Module> b, List<(Module m, double kw)> busy, double run, double dt)
    {
        double h = run * dt / 3600; if (h <= 0) return;
        foreach (var (m, _) in busy) switch (m.Kind)
        {
            case "charger": m.Part += (m.Def.Work - m.Def.Idle) * h * Eff(m) / CellKwh; while (m.Part >= 1 && m.Cells < RackCells) { m.Part -= 1; m.Cells++; } if (m.Cells >= RackCells) m.Part = 0; break;
            case "icedrill": m.Ice = Math.Min(HopperKg, m.Ice + DrillRate * IceUnder(m) * h * Eff(m)); break;
            case "drone": Mend(b, m, h * Eff(m)); break;
        }
        foreach (var (m, _) in busy) if (m.Kind == "melter") m.Water += TakeIce(b, Math.Min(MeltRate * h * Eff(m), MelterKg - m.Water));
        foreach (var (m, _) in busy) if (m.Kind == "greenhouse") Grow(b, m, h * Eff(m)); else if (m.Kind == "refinery") Refine(b, m, h * Eff(m));
        foreach (var (m, _) in busy) if (m.Kind == "electrolyser") { var (air, amax) = AirOf(b); double kg = TakeWater(b, Math.Min(LyseRate * h * Eff(m), Math.Max(0, amax - air) / AirPerKg)); Draw_(b, -kg * AirPerKg); }
    }
}
