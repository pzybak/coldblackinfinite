using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of what the 30 December playtest notes raised: `nt-6-*`.</summary>
public partial class Tester
{
    async Task Notes30()
    {
        await Lowered(false); await Lowered(true); await Shafts(); await Loaded();
        // the counters and consoles that still had the old look, and the berth desk of a camp with a rover in the hold
        await Shot("nt-6-ui-engine", (w, p, s) => { Working(w, s); p.Frame = s.Id; Stand(p, -0.4, 4.9); }, 30, 7, () => M.Ui.Service("engineer", 0)); await Shot("nt-6-ui-refinery", (w, p, s) => { Working(w, s, false, true); p.Frame = s.Id; Stand(p, 0.3, 8.3); }, 30, 7, () => M.Ui.Service("machine", 1)); await Shot("nt-6-ui-fab", (w, p, s) => { Working(w, s, false); p.Frame = s.Id; Stand(p, 1.3, 2.2); }, 30, 7, () => M.Ui.Service("machine", 0));
        await Shot("nt-6-ui-berths", (w, p, s) => { var c = w.Sys.Sites.First(x => x.Type == "Outpost"); Put(w, p, s, c.Id, w.DefOf(c).Rooms[0].Box.Center.With(1, w.DefOf(c).Rooms[0].Box.Min.Y + 0.05), default); s.Cargo.Clear(); s.Cargo["rover"] = 1; }, 30, 7, () => M.Ui.Service("berths", 0));
        await Shot("nt-6-ui-clinic", (w, p, s) => { p.Frame = "home/st0"; p.Walking = true; p.Up = D3.Up; p.Pos = w.DefOf(w.Site("home/st0")!).Rooms[0].Box.Center; p.ArmL = 42; p.Head = 81; }, 30, 7, () => M.Ui.Service("clinic", 0));
    }
    /// <summary>Coming down through a camp's roof, held at several heights: the ground must not show inside her. Looking ahead from the cockpit, or aft and down along the cabin.</summary>
    async Task Lowered(bool aft)
    {
        string name = "nt-6-lower" + (aft ? "-aft" : "-fore"); if (Only != "" && !name.Contains(Only)) return; var w = World.Create(974199, "Tester", false, true); var p = w.Players[0]; var s = w.Ships[0]; w.Submit(p.Id, new CCheat("test outpost")); w.Tick(); var op = w.Sys.Sites.First(x => x.Type == "Outpost");
        s.DockedAt = op.Id; s.Bay = 0; s.Dock = DockState.Lowering; s.DockT = 0; s.Autopilot = 0; p.Seated = false; p.Walking = true; if (aft) { Stand(p, 0, -5.6); Aim2(p, new(0, 0.2, 2)); } else { Stand(p, 0, -6.6); Aim2(p, new(0.6, 0.9, -12)); }
        M.Start(w, ""); for (int i = 0; i < 40 || i < 400 && GroundView.Busy > 0; i++) { s.Dock = DockState.Lowering; s.DockT = 0; await Frames(1); }
        foreach (var t in new[] { 0.0, 3, 5, 6.5, 8, 10, 12, 13.8 }) { for (int i = 0; i < 6; i++) { s.Dock = DockState.Lowering; s.DockT = t; s.BayP = 0; await Frames(1); } GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{name}-{t * 10:000}.png"); if (aft && GetViewport().GetCamera3D() is { } c) Through(name + " " + t, c.GlobalPosition, new Vector3(0.1f, -0.75f, 1).Normalized(), 4); }
    }
    /// <summary>A save opened behind the loading screen (the first note's in CBI_SNAPS): seen the moment the screen has gone, and three seconds on. The two should look alike.</summary>
    async Task Loaded()
    {
        if (Only != "nt-6-load" || System.Environment.GetEnvironmentVariable("CBI_SNAPS") is not { Length: > 0 } dir) return; var f = System.IO.Directory.GetFiles(dir, "*.json").Order().First(); M.Open("Notes", () => World.Load(System.IO.File.ReadAllText(f)), "");
        for (int i = 0; i < 3000 && (i < 30 || M.Curtain.Up); i++) await Frames(1); Save("nt-6-load-a"); await Frames(180); Save("nt-6-load-b");
    }
    /// <summary>A ship held part way down the shaft at one place of every kind: nothing but the ship herself may cross her cabin.</summary>
    async Task Shafts()
    {
        if (Only != "" && !"nt-6-shafts".Contains(Only)) return; var kinds = World.Create(974199, "Tester", false, true).Sys.Sites; var seen = new HashSet<string>(); int bad = 0;
        foreach (var id in kinds.Select(x => x.Id).ToList())
        {
            var w = World.Create(974199, "Tester", false, true); var st = w.Site(id)!; if (w.DefOf(st) is not { Berths.Count: > 0 } d || d.Tubes || !seen.Add(st.Type)) continue; var p = w.Players[0]; var s = w.Ships[0];
            s.DockedAt = id; s.Bay = 0; s.Dock = DockState.Lowering; s.DockT = 3; s.Autopilot = 0; p.Seated = false; p.Walking = true; Stand(p, 0, -5.6); M.Start(w, "");
            foreach (var t in new[] { 2.6, 3.6, 4.4, 5 }) { for (int i = 0; i < 12; i++) { s.Dock = DockState.Lowering; s.DockT = t; s.BayP = 0; await Frames(1); } if (GetViewport().GetCamera3D() is { } c) bad += Through($"nt-6-shafts {st.Type} {t}", c.GlobalPosition + Vector3.Up * 0.6f, Vector3.Down, 2.1f, true); }
            GetViewport().GetTexture().GetImage().SavePng($"{Dir}/nt-6-shafts-{st.Type}.png");
        }
        GD.Print($"nt-6-shafts {(bad == 0 && seen.Count > 2 ? "ok" : "FAILED")}: {bad} surfaces across the cabin at {seen.Count} kinds of place");
    }
    /// <summary>Prints every surface drawn along a line, nearest first, or only those that are no part of a ship; says how many.</summary>
    int Through(string what, Vector3 o, Vector3 dir, float far, bool strange = false)
    {
        var l = new List<(float d, string n)>(); foreach (var mi in All(GetTree().Root).OfType<MeshInstance3D>().Where(m => m.IsVisibleInTree() && m.Mesh != null && !(strange && Aboard(m))))
        {
            var g = mi.GlobalTransform; if ((g * mi.GetAabb()).Grow(0.01f).IntersectsSegment(o, o + dir * far) == null) continue; var f = mi.Mesh.GetFaces();
            for (int i = 0; i + 2 < f.Length; i += 3) { var h = Geometry3D.RayIntersectsTriangle(o, dir, g * f[i], g * f[i + 1], g * f[i + 2]); if (h.VariantType != Variant.Type.Nil && (h.AsVector3() - o).Length() < far) l.Add(((h.AsVector3() - o).Length(), $"{mi.GetPath()} {mi.Mesh.ResourceName} at {h.AsVector3()}")); }
        }
        foreach (var (d, n) in l.OrderBy(x => x.d).Take(6)) GD.Print($"{what}: {d:0.00} m {n}"); return l.Count;
    }
    static bool Aboard(Node n) { for (var q = n; q != null; q = q.GetParent()) if (q is ShipView or PeopleView or Camera3D) return true; return false; }
}
