using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map at each level, to set beside the approved mockups: `tools/shots.sh OUT map-`.</summary>
public partial class Tester
{
    async Task MapShots()
    {
        static Body Home(World w) => w.Sys.Bodies.Where(b => b.Landable && w.Sys.Sites.Any(x => x.Body == b.Id && x.Ground == "")).DefaultIfEmpty(w.Sys.Bodies.First(b => b.Landable)).First();
        static void Near(World w, Player p, Ship s, double k) { var b = Home(w); var c = w.BodyNow[b.Id]; var sun = (w.BodyNow[0] - c).Norm(); s.Dock = DockState.Free; s.DockedAt = ""; s.Pos = c + (sun * 0.6 + new D3(0.3, 0.25, 0.7)).Norm() * b.R * k; s.Vel = s.RefVel = Sys_(w).BodyVel(b.Id, w.Now); w.Moved(s); p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; }
        static StarSystem Sys_(World w) => w.Sys;
        static void Chart(World w) { var b = Home(w); var rot = w.BodyRot(b.Id, w.BodyAt); var sun = rot.Inv() * (w.BodyNow[0] - w.BodyNow[b.Id]).Norm(); var e1 = sun.Perp(); var e2 = sun.Cross(e1); int n = 0; for (int i = 0; i < 24 && n < 6; i++) { double a = i * 2.4, r = 0.25 + 0.6 * ((i * 7) % 10) / 10.0; var d = (sun + e1 * Math.Cos(a) * r * 2 + e2 * Math.Sin(a) * r * 2).Norm(); var got = w.PlacesNear(b.Id, d, 30000); if (got.Count > 0 && w.Charted.Add(got[0].Id)) n++; } }
        await Shot("map-station", (w, p, s) => { Docked(w, s, p); Stand(p, 31.9, -1); Aim2(p, new(35, 1.6, 0)); }, 30, 7, () => { M.Ui.Plan(); var site = M.W!.Site("home/st0")!; var f = M.W.DefOf(site).Fixtures.FirstOrDefault(x => x.Kind == Fx.Shipyard); if (f != null) M.Ui.Sel = "deck:" + f.Id; });
        foreach (var lv in new[] { 0, 2, 3 }) { int L = lv; await Shot(L == 0 ? "map-moon" : L == 2 ? "map-moon-planet" : "map-moon-system", (w, p, s) => { var b = w.Sys.Bodies.First(x => x.Parent > 0 && x.Landable); var c = w.BodyNow[b.Id]; var sun = (w.BodyNow[0] - c).Norm(); s.Dock = DockState.Free; s.DockedAt = ""; s.Pos = c + (sun * 0.6 + new D3(0.3, 0.25, 0.7)).Norm() * b.R * 1.3; s.Vel = s.RefVel = Sys_(w).BodyVel(b.Id, w.Now); w.Moved(s); p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; }, 240, 7, () => { M.Ui.Nav(); if (L > 0) M.Ui.MapLevel(L); }); }   /* the map from beside a moon: opened on the moon's own level, then its planet and the system */
        await Shot("map-planet", (w, p, s) => { Near(w, p, s, 6); Chart(w); }, 240, 7, () => { var w = M.W!; M.Ui.Nav(); M.Ui.MapLevel(2); var o = M.Ui.MapS.Orbit; var b = Home(w); M.Ui.Sel = w.Charted.Where(x => w.PlaceOf(x) != null && !o.Behind(w.PosOf(x), b.Id)).OrderBy(x => (o.Scr(w.PosOf(x)) - o.Centre).Length()).FirstOrDefault() ?? ""; });
        await Shot("map-system", (w, p, s) => { Near(w, p, s, 30); Chart(w); }, 40, 7, () => { M.Ui.Nav(); M.Ui.MapLevel(3); M.Ui.MapS.Orbit.Fit(); M.Ui.Sel = M.W!.Sys.Ref(Home(M.W)); });
        await Shot("map-find", (w, p, s) => { Near(w, p, s, 30); }, 40, 7, () => { var w = M.W!; M.Ui.Nav(); M.Ui.MapLevel(3); var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == ""); var q = st.Name.Split(' ')[^1]; M.Ui.MapS.Find.Text = q; M.Ui.MapFind(q); Check(M.Ui.Sel != "", "map search finds a place by part of its name: " + q); });   /* a station by the last word of its name */
        await Shot("map-system-near", (w, p, s) => { Near(w, p, s, 30); }, 40, 7, () => { var w = M.W!; M.Ui.Nav(); M.Ui.MapLevel(3); var b = Home(w); double far = w.Sys.Sites.Where(x => x.Body == b.Id && x.Ground == "").Select(x => (w.SiteNow[x.Id].pos - w.BodyNow[b.Id]).Length).DefaultIfEmpty(b.R * 4).Max(); M.Ui.MapS.Orbit.Go(w.Sys.Ref(b), far / 240); M.Ui.Sel = w.Sys.Sites.First(x => x.Body == b.Id && x.Def == "station" && x.Ground == "").Id; });
        await Shot("map-galaxy", (w, p, s) => { Seat(p); s.Fuel = s.FuelMax; }, 40, 7, () => { var w = M.W!; var g = w.Stars; var to = g.Near((g.Home.Ly + (g.Hole.Ly - g.Home.Ly).Norm() * 6000) with { Y = g.Home.Ly.Y }, 12)[0].s; M.Ui.Stars(); M.Ui.StarSel = to.Id; M.Ui.PlanTo(to.Id, false); M.Ui.MapLy = 9000; M.Ui.MapAt = (g.Home.Ly + to.Ly) * 0.5; });
        await Shot("map-galaxy-near", (w, p, s) => { Seat(p); s.Fuel = s.FuelMax; }, 40, 7, () => { var w = M.W!; var to = w.Stars.Near(new D3(Math.Cos(4.0) * 640, 0, Math.Sin(4.0) * 640), 12)[0].s; M.Ui.Stars(); M.Ui.StarSel = to.Id; M.Ui.PlanTo(to.Id, false); M.Ui.MapLy = 900; M.Ui.MapAt = (w.Stars.Home.Ly + to.Ly) * 0.5; });
        await Shot("map-galaxy-whole", (w, p, s) => { Seat(p); }, 40, 7, () => { var w = M.W!; M.Ui.StarSel = ""; M.Ui.Stars(); M.Ui.MapLy = 70000; M.Ui.MapAt = (w.Stars.Home.Ly + w.Stars.Hole.Ly) * 0.5; });
        await Shot("map-galaxy-names", (w, p, s) => { Seat(p); }, 40, 7, () => { var w = M.W!; M.Ui.StarSel = ""; M.Ui.Stars(); M.Ui.MapLy = 36; M.Ui.MapAt = w.Stars.Home.Ly; });
        await Shot("map-system-danger", (w, p, s) => { Near(w, p, s, 30); MapMarks.Hide.Remove("danger"); }, 40, 7, () => { M.Ui.Nav(); M.Ui.MapLevel(3); M.Ui.MapS.Orbit.Fit(); });
        MapMarks.Hide.Add("danger");
    }
}
