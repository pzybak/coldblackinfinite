using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the galaxy: the star chart from a few light years to the whole disc, a long route, and the sky full of the real neighbouring stars. `tools/shots.sh OUT map-` or `OUT sky-`.</summary>
public partial class Tester
{
    async Task GalaxyShots()
    {
        static void Seat(Player p) { p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
        void Chart(double ly, Func<World, Star?> pick, Func<World, D3>? at = null) { var w = M.W!; M.Ui.Stars(); var s = pick(w); M.Ui.StarSel = s?.Id ?? ""; if (s != null) M.Ui.PlanTo(s.Id, false); M.Ui.MapLy = ly; M.Ui.MapAt = at?.Invoke(w) ?? w.Stars.Home.Ly; M.Ui.Stars(); }
        static Star Toward(World w, double ly, double a) => w.Stars.Near(new D3(Math.Cos(a) * ly, 0, Math.Sin(a) * ly), 12)[0].s;
        await Shot("map-near", (w, p, s) => Seat(p), 90, 7, () => Chart(36, w => Toward(w, 22, 0.8)));
        await Shot("map-120", (w, p, s) => Seat(p), 90, 7, () => Chart(120, w => Toward(w, 45, 2.2)));
        await Shot("map-300", (w, p, s) => Seat(p), 120, 7, () => Chart(300, w => Toward(w, 110, 2.2)));
        await Shot("map-settled", (w, p, s) => Seat(p), 150, 7, () => Chart(800, w => w.Stars.Capitals[3].star));
        await Shot("map-route", (w, p, s) => Seat(p), 150, 7, () => Chart(700, w => Toward(w, 420, 4.0), w => Toward(w, 210, 4.0).Ly));
        await Shot("map-core-route", (w, p, s) => Seat(p), 200, 7, () => Chart(40000, w => { var g = w.Stars; var at = g.Home.Ly + (g.Centre - g.Home.Ly) * 0.95; return g.Near(at with { Y = g.Centre.Y }, 12)[0].s; }, w => w.Stars.Home.Ly + (w.Stars.Centre - w.Stars.Home.Ly) * 0.5));
        await Shot("map-arms", (w, p, s) => Seat(p), 150, 7, () => Chart(9000, w => null));
        await Shot("map-disc", (w, p, s) => Seat(p), 150, 7, () => Chart(120000, w => null, w => w.Stars.Centre with { Y = 0 }));
        static void Out(World w, Ship s) { s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); }
        static D3 Brightest(World w) { var h = w.StarOf(w.SysHere); return w.Stars.Near(h, SpaceView.SkyLy).OrderByDescending(x => x.s.Kind.Lum / (x.ly * x.ly)).First().s.Ly - h.Ly; }
        await Shot("sky-stars", (w, p, s) => { Seat(p); Out(w, s); s.Rot = Quat.Look(Brightest(w).Norm(), D3.Up); }, 40);
        await Shot("sky-core", (w, p, s) => { Seat(p); Out(w, s); s.Rot = Quat.Look((w.Stars.Centre - w.Stars.Home.Ly).Norm() + D3.Up * 0.12, D3.Up); }, 40);
        static Star Charted(World w) { var wild = w.Stars.Near(w.Stars.Home, 200).OrderBy(x => x.ly).Select(x => x.s).Where(x => x.Claim.IsWild).Take(60).ToList(); var shown = wild.FirstOrDefault(x => w.Chart(x.Id)!.Sites.Any(st => st.Def == "station")) ?? wild[0]; foreach (var x in w.Stars.Near(shown, 9).Select(x => x.s).Where(x => x.Claim.IsWild).Take(4).Append(shown)) w.Discovered[x.Id] = new Discovery { By = x == shown ? "Vesna Orr" : "Tam Ilesco", At = w.Now, Seen = { 1, 2 } }; return shown; }
        await Shot("map-charted", (w, p, s) => { Seat(p); Charted(w); }, 120, 7, () => { var w = M.W!; var c = w.Discovered.First(d => d.Value.By == "Vesna Orr").Key; Chart(24, w => w.Stars.Get(c), w => w.Stars.Get(c)!.Ly); });
        await Shot("map-charted-far", (w, p, s) => { Seat(p); Charted(w); }, 120, 7, () => { var w = M.W!; var c = w.Discovered.First(d => d.Value.By == "Vesna Orr").Key; Chart(90, w => w.Stars.Get(c), w => w.Stars.Get(c)!.Ly); });
        await Shot("map-find", (w, p, s) => Seat(p), 120, 7, () => { var w = M.W!; var far = w.Stars.Near(new D3(-8000, 0, 5000), 20)[0].s; M.Ui.Stars(); M.Ui.Found = w.Stars.Find(far.Catalog, D3.Zero); M.Ui.StarSel = far.Id; M.Ui.MapAt = far.Ly; M.Ui.MapLy = 50; M.Ui.Stars(); });
    }
}
