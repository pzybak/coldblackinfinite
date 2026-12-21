using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>A city: from the street, from low over it, from high up, by day, at dusk and at night. `tools/shots.sh OUT ct-`. Seed 5 has a city of millions on a world people can breathe on.</summary>
    async Task Cities()
    {
        const ulong Seed = 5; City C(World w) => w.Sys.Cities[0];
        /// <summary>Whole hours on, until the sun stands at about the height wanted over the city (radians; under nothing is night).</summary>
        void Sun(World w, Player p, double el) { var c = C(w); var sun = (w.BodyNow[0] - w.BodyNow[c.Body]).Norm(); int h = Enumerable.Range(1, 96).MinBy(k => Math.Abs(Math.Asin((w.BodyRot(c.Body, w.Now + k * 3600) * c.C).Dot(sun)) - el)); w.Debug = true; w.Submit(p.Id, new CCheat("time " + h)); w.Tick(); }
        /// <summary>A point on the city's plane, so far over the ground, in the world.</summary>
        D3 World_(World w, double x, double z, double up) { var c = C(w); var n = c.Dir(x, z); return w.BodyNow[c.Body] + w.BodyRot(c.Body, w.Now) * (n * (c.Land.R + c.Land.Height(n) + up)); }
        void Afoot(World w, Player p, Ship s, double x, double z, double lx, double lz, double el)
        {
            Sun(w, p, el); var c = C(w); s.Dock = DockState.Free; s.Pos = World_(w, 0, 0, 4000); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); s.Safe = true;
            var id = c.Frame(x, z); var g = w.Spot(id)!; D3 L(double a, double b, double up) { var n = c.Dir(a, b); return g.Rot.Inv() * (n * (c.Land.R + c.Land.Height(n) + up) - g.Origin); }
            p.Frame = id; p.Seated = false; p.SuitOn = true; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = L(x, z, 0); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Aim2(p, L(lx, lz, 1.7));
        }
        void Fly(World w, Player p, Ship s, double x, double z, double up, double lx, double lz, double el)
        {
            Sun(w, p, el); var c = C(w); s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = World_(w, x, z, up); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); var at = World_(w, lx, lz, 0); var upW = (s.Pos - w.BodyNow[c.Body]).Norm();
            s.Rot = Quat.Look(at - s.Pos, upW); s.Safe = true; p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; p.Rot = Quat.Identity; p.Pitch = 0;
        }
        await Shot("ct-street", (w, p, s) => Afoot(w, p, s, 4, -700, 0, -2000, 0.6), 60, Seed);
        await Shot("ct-corner", (w, p, s) => Afoot(w, p, s, 128, -350, 600, -520, 0.4), 60, Seed);
        await Shot("ct-low", (w, p, s) => Fly(w, p, s, 900, 1800, 260, 0, 0, 0.5), 60, Seed);
        await Shot("ct-high", (w, p, s) => Fly(w, p, s, 9000, 14000, 3500, 0, 0, 0.45), 60, Seed);
        await Shot("ct-dusk", (w, p, s) => Fly(w, p, s, 900, 1800, 260, 0, 0, 0.02), 60, Seed);
        await Shot("ct-night", (w, p, s) => Fly(w, p, s, 3000, 6000, 900, 0, 0, -0.3), 60, Seed);
        await Shot("ct-street-night", (w, p, s) => Afoot(w, p, s, 4, -700, 0, -2000, -0.3), 60, Seed);
    }
}
