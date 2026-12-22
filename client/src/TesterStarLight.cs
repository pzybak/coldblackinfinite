using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of how stars of different kinds light their systems: for a red dwarf, a K, G, F and A star, a hot B star, a giant, a white dwarf and a star with a companion, the nearest to home of each,
/// a station from the cockpit, the star itself, and on foot beside the ship on the first world she can land on; and for a binary its companion; and on a world with air under a red dwarf, a G and an A star, its sky by day and at dusk. `tools/shots.sh OUT star-`.</summary>
public partial class Tester
{
    /// <summary>The kinds pictured: a tag and a test on the star and its system.</summary>
    static readonly (string tag, Func<Star, StarSystem, bool> ok)[] StarKinds =
    {
        ("m", (x, y) => x.Kind.Letter == 'M' && !x.Kind.Giant), ("k", (x, y) => x.Kind.Letter == 'K' && !x.Kind.Giant), ("g", (x, y) => x.Kind.Letter == 'G' && !x.Kind.Giant), ("f", (x, y) => x.Kind.Letter == 'F'),
        ("a", (x, y) => x.Kind.Letter == 'A'), ("b", (x, y) => x.Kind.Letter is 'B' or 'O'), ("giant", (x, y) => x.Kind.Giant), ("wd", (x, y) => x.Kind.Dwarf), ("binary", (x, y) => y.Bodies.Skip(1).Any(b => b.Kind == BodyKind.Star)),
    };
    static readonly Dictionary<string, string> _starFor = new();
    /// <summary>The nearest star to home that passes a test and has a station in orbit and a world to land on (and air on it, if asked), the ship moved there, undocked, the player in her seat.</summary>
    static StarSystem ToStar(World w, Player p, Ship s, string tag, Func<Star, StarSystem, bool> ok, bool air = false)
    {
        string key = tag + (air ? "+air" : "");
        if (!_starFor.TryGetValue(key, out var id))
        {
            var star = w.Stars.Near(w.Stars.Home, 400).OrderBy(x => x.ly).Select(x => x.s).Where(x => x.Id is not (StarSystem.Home or Galaxy.Neighbour)).FirstOrDefault(x => StarSystem.Of(x) is var y && ok(x, y) && y.Sites.Any(q => q.Def == "station" && q.Ground == "") && y.Bodies.Any(b => b.Landable && (!air || b.SurfaceP > 0 && !Air.Giant(b))));
            if (star == null) { GD.PrintErr($"FAIL  no star for {key}"); return w.Sys; } _starFor[key] = id = star.Id; GD.Print($"   {key}: {star.Name} {star.Kind.Class} {star.Kind.TempK:0} K, {star.Kind.Lum:0.###} suns");
        }
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Target = ""; s.SysId = id; w.Enter(id); p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; return w.Sys;
    }
    /// <summary>Set down on a world of this system (the first with air if asked, else the first she can land on) with the sun this high, on foot beside her looking at her, or out toward the sun's side of the sky.</summary>
    static void StarFoot(World w, Player p, Ship s, bool air, double sunUp, bool sky)
    {
        var b = w.Sys.Bodies.Where(x => x.Landable && (!air || x.SurfaceP > 0 && !Air.Giant(x))).OrderBy(x => x.Parent == 0 ? 0 : 1).ThenByDescending(x => x.Parent == 0 ? 1 : (w.BodyNow[x.Id] - w.BodyNow[x.Parent]).Norm().Dot((w.BodyNow[0] - w.BodyNow[x.Parent]).Norm())).First();   /* a planet before a moon, and a moon on its planet's sunward side, out of its shadow */ int i = b.Id; var sun = (w.BodyNow[0] - w.BodyNow[i]).Norm(); var side = sun.Cross(D3.Up).Norm(); var up = w.Ashore(i, (sun * Math.Sin(sunUp) + side * Math.Cos(sunUp)).Norm());
        if (!w.PutDown(s, i, up, up.Cross(sun))) GD.PrintErr("FAIL  could not set the ship down"); p.Seated = false; p.SuitOn = true; p.Frame = s.LandedAt; var g = s.LandPos + s.LandRot * new D3(-17, 0, -26); p.Pos = new(g.X, 0, g.Z); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero;
        if (sky) { var (_, _, fr, _) = w.FramePose(p.Frame); var l = fr.Inv() * (w.BodyNow[0] - s.Pos).Norm(); var flat = new D3(l.X, 0, l.Z).Norm(); var across = flat.Cross(D3.Up); Aim2(p, p.Pos + new D3(0, 1.6 + 12, 0) + (flat * 0.55 + across * 0.85).Norm() * 60); } else Aim2(p, s.LandPos + s.LandRot * new D3(0, 1.5, 0));
    }
    /// <summary>The orbital station most on the day side of its body.</summary>
    static string DayStation(World w, StarSystem y) => y.Sites.Where(x => x.Def == "station" && x.Ground == "").OrderByDescending(x => (w.SiteNow[x.Id].pos - w.BodyNow[x.Body]).Norm().Dot((w.BodyNow[0] - w.BodyNow[x.Body]).Norm())).First().Id;
    async Task StarShots()
    {
        foreach (var (tag, ok) in StarKinds)
        {
            await Shot($"star-{tag}-ship", (w, p, s) => { var y = ToStar(w, p, s, tag, ok); Facing(w, s, DayStation(w, y), 900, new D3(0.4, 0.25, 0)); }, 30);
            await Shot($"star-{tag}-sun", (w, p, s) => { var y = ToStar(w, p, s, tag, ok); var x = y.Sites.First(q => q.Id == DayStation(w, y)); var b = w.Sys.Bodies[x.Body]; var d = (w.BodyNow[0] - w.BodyNow[b.Id]).Norm(); s.Pos = w.BodyNow[b.Id] + d * (b.R * 8 + 4e7); s.Vel = s.RefVel = w.SiteNow[x.Id].vel; var u = d.Cross(D3.Up).Norm(); s.Rot = Quat.Look((d * 0.95 + u * 0.2 - D3.Up * 0.22).Norm(), D3.Up); w.Moved(s); }, 30);   /* out from the station's world toward the star, clear of it, the star a little off to one side */
            if (tag == "binary") await Shot($"star-{tag}-two", (w, p, s) => { var y = ToStar(w, p, s, tag, ok); var x = y.Sites.First(q => q.Id == DayStation(w, y)); var b = w.Sys.Bodies[x.Body]; var two = y.Bodies.Skip(1).First(q => q.Kind == BodyKind.Star); var d = (w.BodyNow[two.Id] - w.BodyNow[b.Id]).Norm(); s.Pos = w.BodyNow[b.Id] + d * (b.R * 8 + 4e7); s.Vel = s.RefVel = w.SiteNow[x.Id].vel; var u = d.Cross(D3.Up).Norm(); s.Rot = Quat.Look((d * 0.95 + u * 0.2 - D3.Up * 0.22).Norm(), D3.Up); w.Moved(s); }, 30);   /* the companion: a bright point of its own colour */
            await Shot($"star-{tag}-foot", (w, p, s) => { ToStar(w, p, s, tag, ok); StarFoot(w, p, s, false, 0.5, false); }, 60);
        }
        foreach (var (tag, ok) in StarKinds.Where(x => x.tag is "m" or "g" or "a"))
        {
            await Shot($"star-{tag}-air-day", (w, p, s) => { ToStar(w, p, s, tag, ok, true); StarFoot(w, p, s, true, 0.6, true); }, 60);
            await Shot($"star-{tag}-air-dusk", (w, p, s) => { ToStar(w, p, s, tag, ok, true); StarFoot(w, p, s, true, 0.05, true); }, 60);
        }
    }
}
