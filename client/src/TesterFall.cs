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
        await FallOutside(false); await FallOutside(true);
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
    /// <summary>A Kestrel with a distress beacon flashing on her back, lost to the Anchor as seen from a second ship 40 m off: she falls away toward the shadow, slows and creeps up to its edge, reddening and dimming, her beacon slowing, until she is gone.
    /// <c>fall-outside-0</c> to <c>-5</c> at 0, 1, 2.5, 5, 8 and 12 s; <c>fall-outside-film</c> (asked for by name only) every 1/24 s for 14 s, as JPEGs.</summary>
    async Task FallOutside(bool film)
    {
        string name = film ? "fall-outside-film" : "fall-outside"; if (Only != "" && !(film ? Only == name : name.Contains(Only) && Only != "fall-outside-film")) return;
        var w = World.Create(7, "Tester", false); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); for (int i = 0; i < 400; i++) w.Tick(); var p = w.Players[0]; FallSet(w, p, s);
        var h = (w.BodyNow[0] - s.Pos).Norm(); var up = w.Sys.Spin - h * w.Sys.Spin.Dot(h); up = up.Norm(); double psi = Main.LostShadow((float)((w.BodyNow[0] - s.Pos).Length / Hole.Rs)), a0 = psi + 0.3;   /* she is seen 17 degrees above the shadow's top edge */
        var u = h * Math.Cos(a0) + up * Math.Sin(a0); var o = Ship.New("ship90", "Watcher", "kestrel"); o.Owner = ""; o.SysId = s.SysId; o.Pos = s.Pos - u * 46; o.Rot = s.Rot; o.Vel = o.RefVel = s.Vel; w.Ships.Add(o); w.Moved(o);
        o.Owner = p.Id; p.Frame = o.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; p.Flies = o.Id; M.Start(w, ""); await Frames(40);
        foreach (var x in w.Ships) x.Vel = x.RefVel = D3.Zero; double am = psi - 0.02; var fwd = h * Math.Cos(am) + up * Math.Sin(am); o.Rot = Quat.Look(fwd, up * Math.Cos(am) - h * Math.Sin(am));   /* looking at the edge, the shadow below */ o.AngVel = D3.Zero; await Frames(20);
        if (M.ShipViewOf(s.Id) is { } sv) { var e = s.Def.Envelope; sv.AddChild(new Blinker { Col = "ff3018", Period = 1.6f, Flash = 0.12f, Twice = true, Energy = 6, Range = 22, Glow = 0.07f, Position = new(0, (float)e.Max.Y + 0.07f, (float)e.Center.Z) }); }   /* her distress beacon, as a ship in trouble shows */ s.Owner = ""; M.Hud.Visible = false; await Frames(10); Save(film ? $"{name}-start" : "fall-outside-0");
        for (int i = 0; i < 20 && !s.Destroyed; i++) await Frames(1); Check(s.Destroyed, "fall-outside: the other ship is lost");
        if (film) { for (int i = 0; i < 24 * 14; i++) { await Frames(i % 2 == 0 ? 3 : 2); var img = GetViewport().GetTexture().GetImage(); img.Resize(1280, 720, Image.Interpolation.Bilinear); img.SaveJpg($"{Dir}/{name}-{i:0000}.jpg", 0.92f); } }
        else { int at = 0; foreach (var (t, n) in new[] { (1f, "fall-outside-1"), (2.5f, "fall-outside-2"), (5f, "fall-outside-3"), (8f, "fall-outside-4"), (12f, "fall-outside-5") }) { int f = (int)(t * 60) - at; await Frames(f); at += f; Save(n); } }
        M.Hud.Visible = true;
    }
}
