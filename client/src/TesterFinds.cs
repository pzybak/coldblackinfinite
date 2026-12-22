using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of things found on the way, from the pilot's seat: a ship in distress, a cargo pod adrift with the signal card, a drifting wreck, a rich seam. `tools/shots.sh OUT find-`.</summary>
public partial class Tester
{
    /// <summary>A find of a kind picked up near the ship in the home system, the ship undocked beside it and the player in her seat.</summary>
    static Find Found(World w, Player p, Ship s, string kind, ulong seed = 5)
    {
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0;
        var r = new Rng(seed); var f = w.Spawn(s, kind, ref r)!; s.Target = f.Id; return f;
    }
    async Task Finds()
    {
        Blinker.Steady = true;   /* the find lights held on, so a picture does not catch them between flashes */
        await Shot("find-beacon", (w, p, s) => { var f = Found(w, p, s, "beacon"); var b = w.Ship_(f.Ship)!; var (at, v) = (b.Pos, b.Vel); var sun = (w.BodyNow[0] - at).Norm(); s.Pos = at + (sun * 0.8 + new D3(0.3, 0.35, 0.5)).Norm() * 60; s.Vel = s.RefVel = v; s.Rot = Quat.Look(at - s.Pos, D3.Up); w.Moved(s); }, 30);
        await Shot("find-pod", (w, p, s) => { var f = Found(w, p, s, "pod"); Facing(w, s, f.Id, 22, new D3(0.3, 0.4, 0.2)); }, 30, 7, () => M.Hud.Found(4, "Cargo pod"));
        await Shot("find-wreck", (w, p, s) => { var f = Found(w, p, s, "wreck"); Facing(w, s, f.Id, 140, new D3(0.5, 0.3, 0.1)); }, 30);
        await Shot("find-seam", (w, p, s) => { var f = Found(w, p, s, "seam"); Facing(w, s, f.Id, 160, new D3(0.2, 0.3, 0.4)); }, 30);
        await Shot("find-pod-far", (w, p, s) => { var f = Found(w, p, s, "pod"); Facing(w, s, f.Id, 450, new D3(0.3, 0.4, 0.2)); s.Target = ""; s.Rot = s.Rot * Quat.Axis(D3.Up, 0.12) * Quat.Axis(new D3(1, 0, 0), -0.06); }, 30);   /* looked at a little to one side, so the marks on the glass do not cover its light */
        await Shot("find-beacon-far", (w, p, s) => { var f = Found(w, p, s, "beacon"); var b = w.Ship_(f.Ship)!; var sun = (w.BodyNow[0] - b.Pos).Norm(); s.Pos = b.Pos + (sun * 0.6 + new D3(0.3, 0.5, 0.5)).Norm() * 1500; s.Vel = s.RefVel = b.Vel; s.Rot = Quat.Look(b.Pos - s.Pos, D3.Up) * Quat.Axis(D3.Up, 0.12) * Quat.Axis(new D3(1, 0, 0), -0.06); s.Target = ""; w.Moved(s); }, 30);
        await Shot("find-beacon-lit", (w, p, s) => { var f = Found(w, p, s, "beacon"); var b = w.Ship_(f.Ship)!; var sun = (w.BodyNow[0] - b.Pos).Norm(); s.Pos = b.Pos + (sun * -0.3 + new D3(0.2, 0.8, 0.4)).Norm() * 45; s.Vel = s.RefVel = b.Vel; s.Rot = Quat.Look(b.Pos - s.Pos, D3.Up); w.Moved(s); }, 30);
        await Shot("find-cache", (w, p, s) => { var f = Found(w, p, s, "cache"); Facing(w, s, f.Id, 16, new D3(0.3, 0.3, 0.2)); }, 30);
        Blinker.Steady = false;
    }
}
