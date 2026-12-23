using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of a ship fight with the playtest's target drone: firing from the pilot seat, the drone's shield taking rounds, rounds on a bare hull, and inside a ship being hit;
/// and with computer-flown ships: a pirate crew's attack seen from the seat, a patrol's hail, and a crew on the sensor station's screen. `tools/shots.sh OUT cbt-`.</summary>
public partial class Tester
{
    /// <summary>The playtest's set-up: armed, out from the station, the drone ahead; then the drone brought to the given range and the guns locked on it.</summary>
    static Ship Fight(World w, Player p, Ship s, double dist, bool shield = true)
    {
        w.Debug = true; w.Submit(p.Id, new CCheat("test combat")); w.Tick(); w.Debug = false; var d = w.Ships.First(World.IsNpc); d.Pos = s.Pos + s.Rot * new D3(dist * 0.12, -dist * 0.1, -dist); d.Vel = s.Vel; w.Moved(d);
        s.Lock = d.Id; if (!shield) { s.ShieldGen = ""; s.Shield = 0; } return d;
    }
    /// <summary>A hostiles playtest's set-up, its crew brought in ahead of the ship at the given range, spread a little, facing her.</summary>
    static Wing Crew(World w, Player p, Ship s, string test, double dist)
    {
        w.Debug = true; w.Submit(p.Id, new CCheat("test " + test)); w.Tick(); w.Debug = false; var g = w.Wings.First(x => x.Mark == s.Id); int i = 0;
        foreach (var x in w.Ships.Where(x => x.Wing == g.Id)) { x.Pos = s.Pos + s.Rot * new D3((i - 1) * dist * 0.09, dist * (0.04 + 0.03 * i), -dist * (1 + 0.15 * i)); x.Rot = Quat.Look((s.Pos - x.Pos).Norm(), s.Rot * D3.Up); x.Vel = s.Vel; w.Moved(x); i++; }
        return g;
    }
    async Task CombatShots()
    {
        await Shot("cbt-fire", (w, p, s) => { var d = Fight(w, p, s, 450); s.Rot = Quat.Look(d.Pos - s.Pos, s.Rot * D3.Up); In = new() { Fire = true }; }, 50); In = default;
        await Shot("cbt-rockets", (w, p, s) => { var d = Fight(w, p, s, 450); s.Rot = Quat.Look(d.Pos - s.Pos, s.Rot * D3.Up); In = new() { Alt = true }; }, 70); In = default;
        await Shot("cbt-shield", (w, p, s) => { var d = Fight(w, p, s, 160); d.Pos = s.Pos + s.Rot * new D3(20, 30, -160); s.Turret = 1; p.Seated = false; Float(p, w, d.Id, new(-24, 8, 22), new(0, 1, 0)); }, 60);
        await Shot("cbt-hull", (w, p, s) => { var d = Fight(w, p, s, 160, false); d.Lock = s.Id; d.Turret = 1; s.Turret = 0; p.Seated = false; Float(p, w, s.Id, new(16, 7, -16), new(0, 1, 2)); }, 60);
        await Shot("cbt-pirates", (w, p, s) => { var g = Crew(w, p, s, "pirates", 420); g.Stage = Wing.Fight; foreach (var x in w.Ships.Where(x => x.Wing == g.Id)) { x.Stance = Stances.Hostile; x.Foe = s.Id; if (x.Ai != null) x.Ai.Mode = Moves.Run; } }, 30);
        await Shot("cbt-police", (w, p, s) => { Crew(w, p, s, "police", 900); s.Throttle = 0.25; s.Vel = s.RefVel + s.Rot * D3.Forward * (0.25 * s.H.Cap); }, 60);   /* still under way, so the patrol is still waiting for her to stop */
        await Shot("cbt-scope", (w, p, s) => { Crew(w, p, s, "pirates", 1800); p.Seated = false; Stand(p, 0.35, -6.75); Aim2(p, new(1.35, 0.95, -7.0)); }, 90);
        await Shot("cbt-inside", (w, p, s) => { var d = Fight(w, p, s, 140, false); d.Lock = s.Id; d.Turret = 1; s.Turret = 0; s.Hull = 75; p.Seated = false; Stand(p, -0.9, -1.6); Aim2(p, new(1.2, 1, -4.6)); }, 90);
    }
}
