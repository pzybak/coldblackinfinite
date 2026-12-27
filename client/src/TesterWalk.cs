using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>`walk-out`: a film of stills, walked from the docked Kestrel's airlock out across the dock and through its door into the station's hall, for what changes as the view passes from ship to dock to hall (light, shadows, a jump of the eye). Each still is walk-out-NN.png; the player is moved along the way at walking pace, the world left to put them in the right frame.</summary>
    async Task WalkShots()
    {
        if (Only == "" || !"walk-out".Contains(Only)) return; var w = World.Create(7, "Tester", false); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; s.Breakers[2].Closed = true; for (int i = 0; i < 400; i++) w.Tick(); In = default;
        var p = w.Players[0]; Docked(w, s, p); var b = w.BayOf(s); var st = w.DefOf(w.Site(s.DockedAt)!); var lk = s.Def.Doors[s.Def.LockOut].Box; int lockRoom = s.Def.RoomAt(new D3(lk.Center.X, 0.5, lk.Center.Z) * 0.85);
        var hd = st.Doors.First(d => d.B == b.Room); var hall = st.Rooms[hd.A].Box.Center; var hc = hd.Box.Center.With(1, 0.02); var outer = b.Out(lk.Center.With(1, 0.02));
        var lockIn = b.Out(lockRoom >= 0 ? s.Def.Rooms[lockRoom].Box.Center.With(1, 0.02) : lk.Center.With(1, 0.02)); var bayMid = outer + (outer - lockIn).Norm() * 3; var past = hc + (hall.With(1, 0.02) - hc).Norm() * 4;
        var way = new List<D3> { lockIn, outer, bayMid, hc + (bayMid - hc).Norm() * 3, hc, past }; GD.Print($"walk-out: lock room {lockRoom}, way {string.Join(" → ", way.Select(x => $"({x.X:0.0},{x.Y:0.0},{x.Z:0.0})"))}");
        s.DoorOpen[s.Def.LockOut] = true; if (lockRoom >= 0) foreach (var (d, i) in s.Def.Doors.Select((d, i) => (d, i))) if (d.A == lockRoom || d.B == lockRoom) s.DoorOpen[i] = true;
        p.Frame = s.Id; p.Pos = b.In(lockIn); Aim2(p, b.In(outer)); p.Walking = true; p.Up = D3.Up; for (int i = 0; i < 20; i++) w.Tick(); M.Start(w, ""); await Frames(60);
        double along = 0; int n = 0, k = 0; double len = 0; for (int i = 1; i < way.Count; i++) len += (way[i] - way[i - 1]).Length;
        while (along < len)
        {
            along += 1.4 / 60; double a = along; int j = 1; while (j < way.Count - 1 && a > (way[j] - way[j - 1]).Length) { a -= (way[j] - way[j - 1]).Length; j++; } var at = way[j - 1] + (way[j] - way[j - 1]).Norm() * Math.Min(a, (way[j] - way[j - 1]).Length); var to = at + (way[j] - way[j - 1]).Norm() * 5 + new D3(0, 1.5, 0);
            var q = M.P; bool ship = q.Frame == s.Id; q.Pos = ship ? b.In(at) : at; q.Vel = D3.Zero; Aim2(q, ship ? b.In(to) : to); await Frames(1);
            if (System.Environment.GetEnvironmentVariable("CBI_WALKLOG") != null) { if (along > 1.6) break; if (along > 0.9 && GetViewport().GetCamera3D() is { } cm && All(M).OfType<StationView>().FirstOrDefault() is { } sv) GD.Print($"walk {along:0.000} frame {q.Frame} pos {q.Pos} eye(station) {sv.ToLocal(cm.GlobalPosition)} pitch {q.Pitch:0.000} walking {q.Walking} h {q.Height:0.00} up {q.Up} gr {q.Grounded} eye {q.Eye}"); }
            if (++k % 10 == 0) { GetViewport().GetTexture().GetImage().SavePng($"{Dir}/walk-out-{n:00}.png"); GD.Print($"walk-out-{n:00}: {along:0.0} m, frame {q.Frame}"); n++; }
        }
    }
}
