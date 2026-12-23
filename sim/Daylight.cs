namespace ColdBlack.Sim;

/// <summary>Day and night on a body's ground: how high the sun stands, when it rises or sets, and how hot or cold the ground is for it.</summary>
public partial class World
{
    /// <summary>How cold airless ground gets by the end of a long night, as a part of its noon temperature (both in kelvin). The Moon's: about 95 K against 390 K.</summary>
    public const double NightPart = 0.25;

    /// <summary>The ground's temperature in °C, with the sun at this sine of its height. Without air, bare ground gives back what it gets at once (a fourth-root law); noon under an overhead sun is √2 times the body's mean; what little heat the soil keeps holds the night up.</summary>
    public static double GroundTemp(Body b, double sinSun)
    {
        if (b.SurfaceP > 0) return b.SurfaceT - 273.15 + 45 / (1 + b.SurfaceP / 3e4) * Math.Max(-0.5, sinSun) /* air carries the day's heat round to the night: the thicker, the less they differ */; double noon = b.TempK * Math.Sqrt(2); return noon * DMath.Pow(Math.Max(0, sinSun) + DMath.Pow(NightPart, 4), 0.25) - 273.15;
    }
    /// <summary>The sun over a place on body i: n is its direction from the body's centre in the body's own axes. The sine of the sun's height over the level horizon, and the seconds until it sets (or, when it is down, rises); infinity where it does neither.</summary>
    public (double sin, double change) SunOver(int i, D3 n)
    {
        var b = Sys.Bodies[i]; var s = BodyRot(i, BodyAt).Inv() * (BodyNow[0] - BodyNow[i]).Norm(); double sin = n.Dot(s); double flat = Math.Sqrt(Math.Max(0, (1 - n.Y * n.Y) * (1 - s.Y * s.Y))); if (flat < 1e-6) return (sin, double.PositiveInfinity);
        double c = -n.Y * s.Y / flat; if (c <= -1 || c >= 1) return (sin, double.PositiveInfinity); double half = DMath.Acos(c), past = DMath.Atan2(n.X, n.Z) - DMath.Atan2(s.X, s.Z); if (b.Spin < 0) past = -past; past = Math.IEEERemainder(past, Math.Tau);   /* how far round the place has turned since its noon */
        double to = sin > 0 ? half - past : Math.Tau - half - past; if (to >= Math.Tau) to -= Math.Tau; return (sin, Math.Max(0, to) / Math.Tau * Math.Abs(b.Spin));
    }
    /// <summary>What somebody on a body's ground stands in, °C: the ground's own heat at this hour. -120, the cold of open space, when they are not on one.</summary>
    public double OutsideTemp(Player p)
    {
        int i = GroundBody(p.Frame); if (i < 0) return -120; var (fp, _, fr, _) = FramePose(p.Frame); var n = BodyRot(i, BodyAt).Inv() * (fp + fr * p.Pos - BodyNow[i]).Norm(); return GroundTemp(Sys.Bodies[i], SunOver(i, n).sin);
    }
}
