using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of generated systems of different kinds: a busy core world, a frontier with one place to dock, a dead system of wrecks, and an empty one with a belt. Each a view from the cockpit and the system map.
/// The world's chart is widened for them, so there are systems of every kind to choose from. `tools/shots.sh OUT sys-`.</summary>
public partial class Tester
{
    /// <summary>The first star on a widened chart whose system is of a kind (and passes a test), the ship moved into it and undocked, the player in her seat.</summary>
    static StarSystem GoTo(World w, Player p, Ship s, Settled kind, Func<StarSystem, bool>? also = null)
    {
        w.Stars = Galaxy.Of(w.Seed, 80); var star = w.Stars.Stars.Skip(2).First(x => StarSystem.Of(x) is var y && y.Character == kind && (also == null || also(y)));
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Target = ""; s.SysId = star.Id; w.Enter(star.Id); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; return w.Sys;
    }
    /// <summary>Puts the ship some way off a site, on the far side from its body so the body stands behind it, looking at it.</summary>
    static void Facing(World w, Ship s, string site, double off, D3 side)
    {
        var x = w.Site(site)!; var (at, v) = w.SiteNow[site]; var back = (at - w.BodyNow[x.Body]).Norm(); s.Pos = at + (back + side).Norm() * off; s.Vel = s.RefVel = v; s.Rot = Quat.Look(at - s.Pos, D3.Up); w.Moved(s);
    }
    async Task Systemss()
    {
        string first = "";
        await Shot("sys-core", (w, p, s) => { var y = GoTo(w, p, s, Settled.Core, y => y.Cities.Count > 0); first = y.Sites.First(x => x.Def == "station" && x.Ground == "").Id; Facing(w, s, first, 2600, new D3(0.4, 0.25, 0)); }, 90);
        await Shot("sys-core-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Core, y => y.Cities.Count > 0); Facing(w, s, y.Sites.First(x => x.Def == "station" && x.Ground == "").Id, 2600, D3.Up); }, 40, 7, () => M.Ui.Nav());
        await Shot("sys-frontier", (w, p, s) => { var y = GoTo(w, p, s, Settled.Frontier, y => y.Sites.Any(x => x.Def == "station" && x.Ground == "")); Facing(w, s, y.Sites.First(x => x.Def == "station" && x.Ground == "").Id, 2200, new D3(-0.3, 0.3, 0.2)); }, 90);
        await Shot("sys-frontier-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Frontier, y => y.Sites.Any(x => x.Def == "station" && x.Ground == "")); Facing(w, s, y.Sites.First(x => x.Def == "station").Id, 2200, D3.Up); }, 40, 7, () => M.Ui.Nav());
        await Shot("sys-derelict", (w, p, s) => { var y = GoTo(w, p, s, Settled.Derelict, y => y.Sites.Any(x => x.Def == "station")); Facing(w, s, y.Sites.First(x => x.Def == "wreck").Id, 220, new D3(0.2, 0.3, 0.5)); }, 90);
        await Shot("sys-derelict-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Derelict, y => y.Sites.Any(x => x.Def == "station")); Facing(w, s, y.Sites.First(x => x.Def == "wreck").Id, 220, D3.Up); }, 40, 7, () => M.Ui.Nav());
        await Shot("sys-belt", (w, p, s) => { var y = GoTo(w, p, s, Settled.Empty, y => y.Sites.Any(x => x.Body == 0)); Facing(w, s, y.Sites.First(x => x.Body == 0).Id, 1800, new D3(0.3, 0.2, 0.4)); }, 90);
        await Shot("sys-belt-map", (w, p, s) => { var y = GoTo(w, p, s, Settled.Empty, y => y.Sites.Any(x => x.Body == 0)); Facing(w, s, y.Sites.First(x => x.Body == 0).Id, 1800, D3.Up); }, 40, 7, () => M.Ui.Nav());
    }
}
