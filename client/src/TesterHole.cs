using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the Anchor, the black hole at the galaxy's middle: as a jump brings a ship in, close in with the disc and the bent sky, from a star beside it, the core from across the bulge, and on the chart. `tools/shots.sh OUT hole-`.</summary>
public partial class Tester
{
    async Task HoleShots()
    {
        static void Seat(Player p) { p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
        static void Go(World w, Player p, string star) { w.Debug = true; w.Submit(p.Id, new CCheat("star " + star)); w.Tick(); Seat(p); w.Ships[0].Target = ""; }
        // r rs from the hole, e radians above the disc's plane, a round from the side the disc's gas comes toward her; looking at it, a little off to one side
        static void Near(World w, Player p, Ship s, double r, double e, double a = 0.6, double off = 0.06)
        {
            Go(w, p, Hole.Id); var n = w.Sys.Spin; var x = n.Perp(); var y = n.Cross(x); var flat = x * Math.Cos(a) + y * Math.Sin(a); var dir = (flat * Math.Cos(e) + n * Math.Sin(e)).Norm();
            s.Pos = w.BodyNow[0] + dir * (r * Hole.Rs); s.Vel = s.RefVel = n.Cross(dir).Norm() * Hole.Orbit(r * Hole.Rs); var look = (-dir + dir.Cross(n).Norm() * off).Norm(); s.Rot = Quat.Look(look, n); s.AngVel = D3.Zero; p.God = true; w.Moved(s);
        }
        await Shot("hole-arrive", (w, p, s) => Go(w, p, Hole.Id), 40);
        await Shot("hole-close", (w, p, s) => Near(w, p, s, 24, 0.16), 40);
        await Shot("hole-edge", (w, p, s) => Near(w, p, s, 30, 0.045, 0.6, 0.0), 40);
        await Shot("hole-above", (w, p, s) => Near(w, p, s, 40, 0.75, 1.4, 0.0), 40);
        await Shot("hole-neighbour", (w, p, s) => { var from = w.Stars.Near(w.Stars.Hole, 6).Select(x => x.s).Where(x => x.Id != Hole.Id).OrderByDescending(x => x.To(w.Stars.Hole)).First(); Go(w, p, from.Id); s.Rot = Quat.Look((w.Stars.Hole.Ly - from.Ly).Norm(), D3.Up); s.AngVel = D3.Zero; }, 40);
        await Shot("hole-far", (w, p, s) => { var from = w.Stars.Near(w.Stars.Centre + (w.Stars.Home.Ly - w.Stars.Centre).Norm() * 900 + new D3(0, 40, 0), 6)[0].s; Go(w, p, from.Id); s.Rot = Quat.Look((w.Stars.Centre - from.Ly).Norm(), D3.Up); s.AngVel = D3.Zero; }, 40);
        await Shot("hole-chart", (w, p, s) => Seat(p), 120, 7, () => { var w = M.W!; M.Ui.Stars(); M.Ui.StarSel = Hole.Id; M.Ui.MapAt = w.Stars.Hole.Ly; M.Ui.MapLy = 40; M.Ui.Stars(); });
        await Shot("hole-chart-wide", (w, p, s) => Seat(p), 120, 7, () => { var w = M.W!; M.Ui.Stars(); M.Ui.StarSel = ""; M.Ui.MapAt = w.Stars.Hole.Ly; M.Ui.MapLy = 1500; M.Ui.Stars(); });
    }
}
