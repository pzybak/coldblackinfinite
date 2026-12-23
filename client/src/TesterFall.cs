using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the fall into the Anchor (<see cref="Fall"/>): the Kestrel past the point of no return, the pilot in the seat, and the sequence held at fixed moments (`fall-00` to `fall-12`, `tools/shots.sh OUT fall-`),
/// `fall-film` for every frame at 24 a second (to make a film of with ffmpeg), and `fall-outside` for a ship lost to it as another ship beside her sees it.</summary>
public partial class Tester
{
    /// <summary>The moments held still for the pictures (s into the fall).</summary>
    static readonly float[] FallAt = { 0.4f, 3, 5.2f, 7.4f, 9.2f, 10.6f, 12.6f, 15, 17.4f, 18.7f, 19.45f, 21, 23.4f };
    async Task FallShots()
    {
        for (int i = 0; i < FallAt.Length; i++) { int k = i; await FallRun($"fall-{k:00}", new[] { FallAt[k] }); }
        if (Only == "fall-film") await FallRun("fall-film", Enumerable.Range(0, (int)(Fall.Len * 24) + 1).Select(i => i / 24f).ToArray(), true);
        await FallOutside();
    }
    /// <summary>A Kestrel at the Anchor just past its point of no return, 2.99 rs out and falling straight in, her nose on the hole and a little above the disc; the pilot in the seat.</summary>
    static void FallSet(World w, Player p, Ship s)
    {
        w.Debug = true; w.Submit(p.Id, new CCheat("star " + Hole.Id)); w.Tick(); p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; s.Target = ""; p.God = true;
        var n = w.Sys.Spin; var x = n.Perp(); var y = n.Cross(x); double e = 0.13, a = 0.6; var flat = x * Math.Cos(a) + y * Math.Sin(a); var dir = (flat * Math.Cos(e) + n * Math.Sin(e)).Norm();
        s.Pos = w.BodyNow[0] + dir * (2.995 * Hole.Rs); s.Vel = s.RefVel = -dir * Math.Sqrt(2 * Hole.Mu / (2 * Hole.Rs)) * 0.5; s.Rot = Quat.Look((-dir + dir.Cross(n).Norm() * 0.1 + n * 0.05).Norm(), n); s.AngVel = D3.Zero; w.Moved(s);
    }
    async Task FallRun(string name, float[] at, bool film = false)
    {
        if (Only != "" && !(film ? name == Only : name.Contains(Only))) return; var w = World.Create(7, "Tester", false); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; }
        for (int i = 0; i < 400; i++) w.Tick(); In = default; var p = w.Players[0]; FallSet(w, p, s); M.Start(w, ""); await Frames(60);
        p.God = false; for (int i = 0; i < 30 && !M.Falling.On; i++) await Frames(1); Check(M.Falling.On, name + ": the fall begins"); Check(p.Dead && s.Destroyed, name + ": ship and pilot lost"); if (!M.Falling.On) return;
        var vr = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vr, true);
        for (int i = 0; i < at.Length; i++)
        {
            M.Falling.Hold = at[i]; await Frames(film ? 2 : 6); double gpu = 0; if (!film) for (int j = 0; j < 8; j++) { await Frames(1); gpu += RenderingServer.ViewportGetMeasuredRenderTimeGpu(vr) / 8; }
            var img = GetViewport().GetTexture().GetImage(); if (film) { img.Resize(1280, 720, Image.Interpolation.Bilinear); img.SaveJpg($"{Dir}/{name}-{i:0000}.jpg", 0.92f); } else { img.SavePng($"{Dir}/{name}.png"); GD.Print($"{name}  t {at[i]:0.0} s  gpu {gpu:0.0} ms  our frame code {M.DrawMs:0.00} ms"); }
        }
        M.Falling.Hold = null; M.Falling.On = false; M.Ui.Current = ""; M.Ui.Close();
    }
    /// <summary>A Kestrel lost to the Anchor seen from a second ship 40 m off: she reddens, dims and slows to a stop toward the horizon.</summary>
    async Task FallOutside()
    {
        if (Only != "" && !"fall-outside".Contains(Only)) return; var w = World.Create(7, "Tester", false); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); for (int i = 0; i < 400; i++) w.Tick(); var p = w.Players[0]; FallSet(w, p, s);
        var o = Ship.New("ship90", "Watcher", "kestrel"); o.Owner = ""; o.SysId = s.SysId; o.Rot = s.Rot; o.Pos = s.Pos + s.Rot * new D3(-26, 6, 34); o.Vel = o.RefVel = s.Vel; w.Ships.Add(o); w.Moved(o);
        o.Owner = p.Id; p.Frame = o.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; p.Flies = o.Id; M.Start(w, ""); await Frames(40);
        foreach (var x in w.Ships) x.Vel = x.RefVel = D3.Zero; var look = (s.Pos - o.Pos).Norm(); o.Rot = Quat.Look(look, w.Sys.Spin); o.AngVel = D3.Zero; await Frames(20); Save("fall-outside-0");
        s.Owner = ""; for (int i = 0; i < 20 && !s.Destroyed; i++) await Frames(1); Check(s.Destroyed, "fall-outside: the other ship is lost"); foreach (var (f, name) in new[] { (90, "fall-outside-1"), (180, "fall-outside-2"), (360, "fall-outside-3") }) { await Frames(f - (name.EndsWith("1") ? 1 : 0)); Save(name); }
    }
}
