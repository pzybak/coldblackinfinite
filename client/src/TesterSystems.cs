using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of generated systems of different kinds: a busy core world, a frontier with one place to dock, a dead system of wrecks, and a mining system with a belt. Each a view from the cockpit and the system map.
/// Each is the nearest star to home of its kind. `tools/shots.sh OUT sys-`.</summary>
public partial class Tester
{
    /// <summary>The first star on a widened chart whose system is of a kind (and passes a test), the ship moved into it and undocked, the player in her seat.</summary>
    static StarSystem GoTo(World w, Player p, Ship s, Settled kind, Func<StarSystem, bool>? also = null)
    {
        var star = w.Stars.Near(w.Stars.Home, 120).OrderBy(x => x.ly).Select(x => x.s).Where(x => x.Id is not (StarSystem.Home or Galaxy.Neighbour)).First(x => StarSystem.Of(x) is var y && y.Character == kind && (also == null || also(y)));
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Target = ""; s.SysId = star.Id; w.Enter(star.Id); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; return w.Sys;
    }
    /// <summary>Puts the ship some way off a site, on the far side from its body and the sunlit side of the site, looking at it.</summary>
    static void Facing(World w, Ship s, string site, double off, D3 side)
    {
        var x = w.Site(site)!; var (at, v) = w.SiteNow[site]; at += w.SiteRot(x) * w.DefOf(x).Envelope.Center; var back = ((at - w.BodyNow[x.Body]).Norm() + (w.BodyNow[0] - at).Norm() * 1.2).Norm();   /* off the body, and towards the sun so the near side is lit */ s.Pos = at + (back + side).Norm() * off; s.Vel = s.RefVel = v; s.Rot = Quat.Look(at - s.Pos, D3.Up); w.Moved(s);
    }
    /// <summary>The first site of a kind on the day side of its body, out of its shadow.</summary>
    static string Lit(World w, StarSystem y, string def) => y.Sites.Where(x => x.Def == def).OrderByDescending(x => (w.SiteNow[x.Id].pos - w.BodyNow[x.Body]).Norm().Dot((w.BodyNow[0] - w.BodyNow[x.Body]).Norm())).First().Id;
    async Task Systemss()
    {
        string first = "";
        await Shot("sys-core", (w, p, s) => { var y = GoTo(w, p, s, Settled.Core, y => y.Cities.Count > 0); first = y.Sites.First(x => x.Def == "station" && x.Ground == "").Id; Facing(w, s, first, 1100, new D3(0.4, 0.25, 0)); }, 20);
        await Shot("sys-core-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Core, y => y.Cities.Count > 0); Facing(w, s, y.Sites.First(x => x.Def == "station" && x.Ground == "").Id, 2600, D3.Up); }, 40, 7, () => M.Ui.Nav());
        await Shot("sys-frontier", (w, p, s) => { var y = GoTo(w, p, s, Settled.Frontier, y => y.Sites.Any(x => x.Def == "station" && x.Ground == "")); Facing(w, s, y.Sites.First(x => x.Def == "station" && x.Ground == "").Id, 900, new D3(-0.3, 0.3, 0.2)); }, 20);
        await Shot("sys-frontier-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Frontier, y => y.Sites.Any(x => x.Def == "station" && x.Ground == "")); Facing(w, s, y.Sites.First(x => x.Def == "station").Id, 2200, D3.Up); }, 40, 7, () => M.Ui.Nav());
        for (int k = 0; k < 2; k++) { int turn = k; await Shot(k == 0 ? "sys-rings-ahead" : "sys-rings-turned", (w, p, s) => { var star = w.Stars.Near(w.Stars.Home, 120).OrderBy(x => x.ly).Select(x => x.s).First(x => x.Id != StarSystem.Home && StarSystem.Of(x).Bodies.Any(b => b.Rings)); s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Target = ""; s.SysId = star.Id; w.Enter(star.Id); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0;
            var g = w.Sys.Bodies.First(b => b.Rings); var at = w.BodyNow[g.Id]; var side = (w.BodyNow[0] - at).Norm().Cross(D3.Up).Norm(); s.Pos = at + ((w.BodyNow[0] - at).Norm() + side).Norm() * g.R * 5; s.Vel = s.RefVel = D3.Zero; s.Rot = Quat.Axis(D3.Up, turn * 0.45) * Quat.Look(at - s.Pos, D3.Up); w.Moved(s); }, 30); }   /* a ringed world from far off, then with the ship turned: the rings must stay with the world, not turn with the view */
        await Shot("sys-derelict", (w, p, s) => { var y = GoTo(w, p, s, Settled.Derelict, y => y.Sites.Any(x => x.Def == "station")); Facing(w, s, y.Sites.First(x => x.Def == "station").Id, 1100, new D3(0.2, 0.3, 0.5));   /* its one station, a Drift den, over the world its wrecks circle (a wreck near a heavy world drifts out of frame in the frames a shot takes) */ }, 20);
        await Shot("sys-derelict-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Derelict, y => y.Sites.Any(x => x.Def == "station")); Facing(w, s, Lit(w, y, "wreck"), 220, D3.Up); }, 40, 7, () => M.Ui.Nav());
        await Shot("sys-belt", (w, p, s) => { var y = GoTo(w, p, s, Settled.Mining, y => y.Sites.Any(x => x.Body == 0)); Facing(w, s, y.Sites.First(x => x.Body == 0).Id, 1800, new D3(0.3, 0.2, 0.4)); }, 20);
        await Shot("sys-belt-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Mining, y => y.Sites.Any(x => x.Body == 0)); Facing(w, s, y.Sites.First(x => x.Body == 0).Id, 1800, D3.Up); }, 40, 7, () => M.Ui.Nav());
    }
}
