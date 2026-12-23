namespace ColdBlack.Sim;

/// <summary>Flying in air: wind and weather, drag on each side of the hull, the heat of coming in fast, and the pressure that crushes a ship that goes too deep.</summary>
public partial class World
{
    // ---- tuning
    /// <summary>Supercruise drops out of an atmosphere where its pressure is this, Pa: thin enough that there is nothing to feel yet.</summary>
    public const double ThinAir = 20;
    /// <summary>The hottest the skin can get, K, before it starts to burn through, and the hull it then loses a second for every 100 K over.</summary>
    public const double SkinMax = 1500, SkinBurn = 3;
    /// <summary>Pressure outside, Pa, past which the hull starts to buckle.</summary>
    public const double CrushP = 25e5;
    /// <summary>How fast the set-down autopilot may sink through air, m/s.</summary>
    public const double SetDownAir = 700;

    /// <summary>The body whose air a point is in, or -1.</summary>
    public int AirOver(D3 pos) { for (int i = 1; i < Sys.Bodies.Count; i++) { var b = Sys.Bodies[i]; if (b.SurfaceP > 0 && (BodyNow[i] - pos).Length - b.R < Air.Top(b)) return i; } return -1; }
    /// <summary>The weather at a place (n: its direction in the body's own axes) and height: the wind over the ground in the body's axes, m/s, and how rough it is there now, 0 (still) to 1 (a storm).
    /// Worked out from the clock, so every machine has the same: patches of weather a thousand kilometres or so across drift round the body, and the air gusts every few seconds.</summary>
    public (D3 wind, double storm) Weather(int i, D3 n, double alt, double t)
    {
        var b = Sys.Bodies[i]; if (b.SurfaceP <= 0) return (D3.Zero, 0); double sd = b.Seed * 0.37, h = t / 3600;
        double a = DMath.Sin(n.X * 7 + h * 0.31 + sd) + DMath.Sin(n.Z * 9 - h * 0.23 + sd * 1.7) + DMath.Sin(n.Y * 11 + h * 0.17 + sd * 2.3), c = DMath.Sin((n.X + n.Z) * 19 - h * 0.7 + sd) * DMath.Sin(n.Y * 23 + h * 0.5); double storm = Math.Clamp((a / 3 + 0.35 * c) * 0.6 + 0.4, 0, 1); storm *= storm;
        double basic = Math.Clamp(7 * DMath.Pow(b.SurfaceP / 1e5, -0.35), 1, 22), v = basic * (0.35 + 1.5 * storm) * (1 + Math.Min(Math.Max(alt, 0) / b.ScaleH, 2)) * (1 + (0.12 + 0.3 * storm) * DMath.Sin(t * 0.83 + n.X * 4e4) * DMath.Sin(t * 1.91 + n.Z * 4e4));
        var east = D3.Up.Cross(n); if (east.Length < 1e-6) return (D3.Zero, storm); east = east.Norm(); var north = n.Cross(east); double dir = 0.9 * DMath.Sin(n.Y * 8 + h * 0.2 + sd) + 0.4 * DMath.Sin(n.X * 13 - h * 0.4) + (n.Y > 0 ? 0 : 0.5);
        return ((east * DMath.Cos(dir) + north * DMath.Sin(dir)) * v, storm);
    }
    /// <summary>The air round a ship: the body, its density there in kg/m³, pressure in Pa, the ship's velocity through it, and the weather. Null out of any.</summary>
    public (Body body, double rho, double p, D3 through, D3 wind, double storm)? AirAt(Ship s)
    {
        int i = AirOver(s.Pos); if (i < 0) return null; var b = Sys.Bodies[i]; var d = s.Pos - BodyNow[i]; double alt = d.Length - b.R; var rot = BodyRot(i, Now); var (wl, storm) = Weather(i, rot.Inv() * d.Norm(), alt, Now); var w = rot * wl; double rho = Air.Density(b, alt);
        return (b, rho, rho * Air.Rgas * b.SurfaceT / b.Molar, s.Vel - SurfaceVel(i, s.Pos, Now) - w, w, storm);
    }
    /// <summary>What the air does to a ship in one tick: the pull of drag, as an acceleration in world axes, with the skin's heat and the hull's strain brought up to date. Nose first she slips through it; belly or side first it stops her.</summary>
    D3 AirDrag(Ship s, double dt)
    {
        if (AirAt(s) is not { rho: > 0 } a) { s.Push = 0; if (!Sys.Hole) s.Skin += (250 - s.Skin) * Math.Min(1, dt / 12); return D3.Zero; }   /* by the black hole its disc keeps the hull hot (sim/Hole.cs) */
        double v = a.through.Length, rho = a.rho; s.Push = 0.5 * rho * v * v; var l = s.Rot.Inv() * a.through; var area = s.H.DragArea; double m = s.H.Mass * 1250; /* cargo and fuel aboard */ D3 pull = D3.Zero;
        for (int k = 0; k < 3; k++) { double c = 0.5 * rho * v * area[k] / m * dt; pull = pull.With(k, -l[k] * (c / (1 + c)) / dt); }   /* worked out as at the end of the tick, so thick air stops her instead of throwing her back */
        // the skin goes to whichever is cooler: the air squeezed to a stop against it, or the balance between the heat coming in and what glows away again
        double ta = a.body.SurfaceT, stop = ta + v * v / 2000, flux = 1.7e-4 * Math.Sqrt(rho / 3) * v * v * v, glow = DMath.Pow(flux / (0.85 * 5.67e-8) + ta * ta * ta * ta, 0.25); s.Skin += (Math.Min(stop, glow) - s.Skin) * Math.Min(1, dt / 5);
        if (!Mirror && !s.Safe)
        {
            double burn = Math.Max(0, s.Skin - SkinMax) / 100 * SkinBurn, crush = Math.Max(0, a.p / CrushP - 1) * 4; bool tell = (_scan + IdNum(s.Id)) % 300 == 0;
            if (tell && s.Skin > SkinMax * 0.85) Say(s, s.Skin > SkinMax ? "Hull burning through. Slow down!" : "Hull overheating. Slow down or climb"); else if (tell && a.p > CrushP * 0.8) Say(s, crush > 0 ? "Hull buckling under the pressure. Climb!" : "Outside pressure near the hull's limit");
            if (burn + crush > 0) { s.Hull = Math.Max(0, s.Hull - (burn + crush) * dt); if (s.Hull <= 0) Destroy(s, burn > crush ? $"burned up in the air of {a.body.Name}" : $"was crushed by the air of {a.body.Name}", true); }
        }
        return s.Rot * pull;
    }
    /// <summary>Drag on a ship in the air she is in now, as an acceleration. Zero out of any air.</summary>
    public D3 DragOf(Ship s) { double skin = s.Skin, push = s.Push, hull = s.Hull; bool safe = s.Safe; s.Safe = true; var d = AirDrag(s, Dt); s.Skin = skin; s.Push = push; s.Hull = hull; s.Safe = safe; return d; }

    /// <summary>A world with air that a hull can land on: the nearest to home, those with seas and air fit to breathe first. Null if the system has none.</summary>
    public Body? FirstAir(HullDef h) { var home = Sys.Bodies[Site(Sys.Ref("st0"))!.Body]; return Sys.Bodies.Where(b => b.Landable && b.SurfaceP > 0 && b.SurfaceG <= h.Lifts).OrderBy(b => Air.Fit(b) ? 0 : 1).ThenBy(b => Math.Abs(b.Sma - home.Sma)).FirstOrDefault(); }
    /// <summary>Dry, fairly level ground nearest a direction (world axes) from body i's centre: where she will not come down in the sea. The same direction if there is no sea, or no land within about a third of the way round.</summary>
    public D3 Ashore(int i, D3 up)
    {
        var b = Sys.Bodies[i]; if (!b.Land.HasSea) return up; var rot = BodyRot(i, Now + Dt); var n0 = rot.Inv() * up; var e1 = n0.Perp(); var e2 = n0.Cross(e1); int k = 0;
        for (double a = 0; a < 1.1; a += 0.004) { double turn = k++ * 2.399963; var n = (n0 * DMath.Cos(a) + (e1 * DMath.Cos(turn) + e2 * DMath.Sin(turn)) * DMath.Sin(a)).Norm(); if (b.Land.Height(n, 30) > 25 && b.Land.Normal(n, 200, 60).Dot(n) > 0.995) return rot * n; } return up;
    }
}
