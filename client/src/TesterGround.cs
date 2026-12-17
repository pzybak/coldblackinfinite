using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the ground: coming down to the first landable moon from a thousand kilometres to fifty metres, in the seat and from outside. `tools/shots.sh OUT gr-`.</summary>
public partial class Tester
{
    /// <summary>Puts the ship over the first landing target, the sun 24° up behind the pilot's right shoulder, nose along the ground and tipped down by pitch, still against the ground.</summary>
    static void OverMoon(World w, Player p, Ship s, double alt, double pitch, bool seat = true)
    {
        var b = w.FirstLanding()!; int i = b.Id; var c = w.BodyNow[i]; var sun = (w.BodyNow[0] - c).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = (sun * Math.Cos(1.15) + side * Math.Sin(1.15)).Norm();
        var along = (sun - up * sun.Dot(up)).Norm().Cross(up).Norm(); /* across the sun's line, so it falls from the side */ double g = b.Land.Height(w.BodyRot(i, w.Now).Inv() * up);
        s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = c + up * (b.R + g + alt); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); s.Rot = Quat.Look(along * Math.Cos(pitch) - up * Math.Sin(pitch), up); s.Assist = true; s.Throttle = 0; s.AngVel = D3.Zero; s.Target = w.Sys.Ref(b);
        if (seat) { p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
    }
    void GroundStats(string n) => GD.Print($"   {n}: {GroundView.Built} chunks built, {GroundView.BuildMs / Math.Max(1, GroundView.Built):0.0} ms each on a worker, {GroundView.Shown} shown");
    async Task Grounds()
    {
        foreach (var (n, alt, pitch) in new[] { ("gr-1000km", 1000e3, 0.8), ("gr-450km", 450e3, 0.45), ("gr-300km", 300e3, 0.4), ("gr-50km", 50e3, 0.3), ("gr-5km", 5e3, 0.25), ("gr-500m", 500, 0.2), ("gr-50m", 50, 0.12), ("gr-10m", 10, 0.05) })
        { GroundView.Built = 0; GroundView.BuildMs = 0; await Shot(n, (w, p, s) => OverMoon(w, p, s, alt, pitch), 30); GroundStats(n); }
        // outside, a body falls away from a ship that is holding herself up, so both are put back once the ground is built
        foreach (var (n, alt, from, look) in new[] { ("gr-out", 40.0, new D3(14, 9, 26), new D3(0, -2, 0)), ("gr-high", 3e3, new D3(0, 4, 30), new D3(0, -300, -900)) })
        { void Put(World w, Player p, Ship s) { OverMoon(w, p, s, alt, 0.05, false); Float(p, w, s.Id, from, look); } await Shot(n, Put, 30, 7, () => Put(M.W!, M.P, M.W!.Ships[0])); GroundStats(n); }
        // set down: from outside, on foot by the airlock ladder, and from the seat
        await Shot("gr-landed-out", (w, p, s) => Afoot(w, p, s, new(-15, 0, -24), new(0, 0.3, 1)), 40); GroundStats("gr-landed-out");
        await Shot("gr-landed-foot", (w, p, s) => Afoot(w, p, s, new(9, 0, 4.5), new(2.9, 0.3, 0.1)), 40);
        await Shot("gr-landed-feet", (w, p, s) => Afoot(w, p, s, new(-15, 0, -24), new(-15, -1.6, -27)), 40);
        await Shot("gr-landed-walk", (w, p, s) => Afoot(w, p, s, new(-15, 0, -24), new(-60, -4, -50)), 40);
        await Shot("gr-landed-rock", (w, p, s) => { Afoot(w, p, s, new(-15, 0, -24), new(0, 0, 0)); ByRock(w, p); }, 40); GD.Print($"   {RockView.Count} rocks");
        await Shot("gr-landed-seat", (w, p, s) => { OnMoon(w, s); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = -0.12; }, 40);
    }
    /// <summary>The tester's ship set down on the first landing target, the sun low.</summary>
    static void OnMoon(World w, Ship s) { var b = w.FirstLanding()!; var (up, along) = w.LowSun(b); if (!w.PutDown(s, b.Id, up, along)) GD.PrintErr("FAIL  could not set the ship down"); }
    /// <summary>Moves somebody on the ground to four metres from the biggest boulder within 400 m, looking at it.</summary>
    static void ByRock(World w, Player p)
    {
        int i = w.GroundBody(p.Frame); var b = w.Sys.Bodies[i]; var (fp, _, fr, _) = w.FramePose(p.Frame); var inv = w.BodyRot(i, w.BodyAt).Inv(); var l = new List<Boulder>(); for (int k = Terrain.FirstSolid; k < Terrain.RockClasses.Length; k++) b.Land.Rocks((inv * (fp - w.BodyNow[i])).Norm(), 400, k, l); if (l.Count == 0) { GD.PrintErr("FAIL  no boulders near the landing"); return; }
        var r = l.MaxBy(x => x.Wide); var at = fr.Inv() * (w.BodyNow[i] + w.BodyRot(i, w.BodyAt) * (r.N * (b.R + r.Ground)) - fp); p.Pos = at + new D3(-3, 0, 3).Norm() * (r.Wide + 4); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, at);
    }
    /// <summary>On foot on the ground beside her, at and looking at points given in her axes.</summary>
    static void Afoot(World w, Player p, Ship s, D3 at, D3 look)
    {
        OnMoon(w, s); p.Seated = false; p.SuitOn = true; p.Frame = s.LandedAt; D3 G(D3 q) => s.LandPos + s.LandRot * q; var g = G(at); p.Pos = new(g.X, 0, g.Z); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos));
        p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; Aim2(p, G(look));
    }
}
