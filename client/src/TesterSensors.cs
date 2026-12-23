using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the sensor station and trade planning: the console on the flight deck of each hull, its back from the deck's door, somebody sitting at it, its screen open in a system nobody has charted, and trade planning from the pilot seat. `tools/shots.sh OUT sens-`.</summary>
public partial class Tester
{
    /// <summary>The ship out in space by home's first station, with a cargo pod and a ship in distress picked up near, so the sensors have something to show.</summary>
    static void Busy(World w, Player p, Ship s)
    {
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Pos = w.SiteNow["home/st0"].pos + new D3(9000, 4000, 12000); s.Vel = s.RefVel = w.SiteNow["home/st0"].vel; s.Rot = Quat.Look(w.BodyNow[0] - s.Pos, D3.Up); w.Moved(s);
        var r = new Rng(9); w.Spawn(s, "pod", ref r); w.Spawn(s, "beacon", ref r); p.Frame = s.Id;
    }
    async Task SensorShots()
    {
        await Shot("sens-console", (w, p, s) => { Busy(w, p, s); Stand(p, -0.45, -6.45); Aim2(p, new(1.25, 0.8, -7.05)); }, 40);
        await Shot("sens-close", (w, p, s) => { Busy(w, p, s); Stand(p, 0.35, -6.75); Aim2(p, new(1.35, 0.95, -7.0)); }, 40);
        await Shot("sens-back", (w, p, s) => { Busy(w, p, s); s.DoorOpen[0] = true; Stand(p, 0.05, -6.3); Aim2(p, new(1.2, 0.7, -6.95)); }, 40);   /* from the flight deck's door: the console's end and back, what a player sees coming in */
        await Shot("sens-seated", (w, p, s) => { Busy(w, p, s); var seat = World.SensorSeat(s)!.Value; Other(w, "Ada", s.Id, seat.at, Math.PI / 2, q => { q.AtSensors = true; q.Rot = seat.rot; }); Other(w, "Brook", s.Id, new(0, 0.02, -7.35), 0, q => q.Seated = true); s.DoorOpen[0] = true; Stand(p, -0.3, -5.5); Aim2(p, new(0.6, 0.9, -7.4)); }, 60);
        foreach (var hull in new[] { "merlin", "pelican" }) await Shot($"sens-{hull}", (w, p, s) => { var n = Swap(w, s, hull); Busy(w, p, n); var o = n.Def.Graft[0].off; Stand(p, -0.45 + o.X, -6.45 + o.Z); Aim2(p, new D3(1.25, 0.8, -7.05) + o); }, 40);
        await Shot("sens-page", (w, p, s) => { w.Debug = true; w.Submit(p.Id, new CCheat("star " + w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild).Id)); w.Tick(); w.Debug = false; s.Target = ""; var sys = w.Sys; int b = Enumerable.Range(1, sys.Bodies.Count - 1).First(i => sys.Bodies[i].Parent == 0); s.Pos = w.BodyNow[b] + new D3(0, 1, 0) * Math.Max(World.ScanLeast, sys.Bodies[b].R * World.ScanRadii) * 1.5; s.Vel = s.RefVel = sys.BodyVel(b, w.Now); w.Moved(s); var r = new Rng(4); w.Spawn(s, "wreck", ref r); w.Spawn(s, "seam", ref r);
            var seat = World.SensorSeat(s)!.Value; p.Frame = s.Id; p.Walking = true; p.Seated = false; p.Pos = seat.at; p.Rot = seat.rot; p.AtSensors = true; Other(w, "Brook", s.Id, new(0, 0.02, -7.35), 0, q => q.Seated = true); }, 400, 7, () => M.Ui.Sensors());
        await Shot("sens-trade", (w, p, s) => { Busy(w, p, s); p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; s.Cargo.Clear(); s.Cargo["steel"] = 12; s.Cargo["chem"] = 8; s.Cargo["ration"] = 4; s.JumpDest = w.Stars.Near(w.Stars.Home, 12).Select(x => x.s).First(x => x.Id != StarSystem.Home && !x.Claim.IsWild).Id; }, 30, 7, () => M.Ui.Trades());
    }
}
