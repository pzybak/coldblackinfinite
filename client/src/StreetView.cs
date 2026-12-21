using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What stands in a city's streets round the eye (models from art/street.py): lamps along both kerbs, trees between them, bollards at the corners, benches and bins, shelters along the avenues, information pillars at some corners, planters down the avenues' medians.
/// All placed from the grid and the city's seed (<see cref="Place"/>), gathered on a worker thread as the eye moves, drawn as instances. The ground shader lights a pool under each lamp at night from the same rule (<see cref="Lamps"/>).</summary>
public partial class StreetView : Node3D
{
    // ---- tuning
    /// <summary>How far off each model is drawn, m; within Near of the eye they cast shadows, and a tree has its full crown.</summary>
    const double Near = 140, Slack = 50;
    static readonly (string name, double reach)[] Kinds = { ("st_lamp", 750), ("st_tree", Near), ("st_tree_far", 700), ("st_bench", 260), ("st_bollard", 220), ("st_shelter", 400), ("st_pillar", 300), ("st_bin", 200), ("st_planter", 500) };
    const int Lamp = 0, Tree = 1, TreeFar = 2, Bench = 3, Bollard = 4, Shelter = 5, Pillar = 6, Bin = 7, Planter = 8;
    /// <summary>The pavement's width from the kerb to the building line, m (as the ground shader draws it); a lamp's spacing along a kerb, m.</summary>
    public const double Walk = Terrain.Pavement, LampGap = 26;

    sealed class Part { public int Kind; public Transform3D Local; public MultiMeshInstance3D Near = null!, Far = null!; }
    sealed class Found { public int Body; public D3 Origin; public List<float>[] Near = null!, Far = null!; }
    readonly List<Part> _parts = new(); bool _busy, _got; int _body = -1; D3 _origin; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    public static int Count;

    public override void _Ready()
    {
        for (int k = 0; k < Kinds.Length; k++)
        {
            var root = GD.Load<PackedScene>($"res://models/{Kinds[k].name}.glb").Instantiate<Node3D>();
            void Walk_(Node n, Transform3D at) { var here = n is Node3D n3 && n != root ? at * n3.Transform : at; if (n is MeshInstance3D { Mesh: ArrayMesh me }) { for (int i = 0; i < me.GetSurfaceCount(); i++) me.SurfaceSetMaterial(i, Models.Mat(me.SurfaceGetMaterial(i).ResourceName)); var p = new Part { Kind = k, Local = here }; foreach (bool near in new[] { true, false }) { var m = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = me }, CastShadow = near ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, ExtraCullMargin = 50 }; AddChild(m); if (near) p.Near = m; else p.Far = m; } _parts.Add(p); } foreach (var c in n.GetChildren()) Walk_(c, here); }
            Walk_(root, Transform3D.Identity); root.QueueFree();
        }
    }
    /// <summary>The lamps come on as the light goes.</summary>
    public void Light(float night) { if (Models.Mat("glow_street") is BaseMaterial3D m) m.EmissionEnergyMultiplier = 0.15f + 2.6f * night; }

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var f))
        {
            _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin;
            foreach (var p in _parts) { Fill(p.Near.Multimesh, f.Near[p.Kind], p.Local); Fill(p.Far.Multimesh, f.Far[p.Kind], p.Local); }
        }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < 1200 + c.Reach * City.Edge) && cam.Length - body.R < 1500 + body.Land.Height(cam.Norm(), 30); Count = 0;
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got; var tr = on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity;
        foreach (var p in _parts) foreach (var m in new[] { p.Near, p.Far }) { bool vis = on && m.Multimesh.InstanceCount > 0; if (m.Visible != vis) m.Visible = vis; if (vis) { m.Transform = tr; Count += m.Multimesh.InstanceCount; } }
    }
    /// <summary>Instances of one part of a model: each placement times where the part sits in its model.</summary>
    static void Fill(MultiMesh mm, List<float> a, Transform3D local)
    {
        int n = a.Count / 12; mm.InstanceCount = n; if (n == 0) return; var buf = new float[n * 12];
        for (int i = 0; i < n; i++) { int o = i * 12; var t = new Transform3D(new Basis(new Vector3(a[o], a[o + 4], a[o + 8]), new Vector3(a[o + 1], a[o + 5], a[o + 9]), new Vector3(a[o + 2], a[o + 6], a[o + 10])), new Vector3(a[o + 3], a[o + 7], a[o + 11])) * local;
            buf[o] = t.Basis.X.X; buf[o + 1] = t.Basis.Y.X; buf[o + 2] = t.Basis.Z.X; buf[o + 3] = t.Origin.X; buf[o + 4] = t.Basis.X.Y; buf[o + 5] = t.Basis.Y.Y; buf[o + 6] = t.Basis.Z.Y; buf[o + 7] = t.Origin.Y; buf[o + 8] = t.Basis.X.Z; buf[o + 9] = t.Basis.Y.Z; buf[o + 10] = t.Basis.Z.Z; buf[o + 11] = t.Origin.Z; }
        mm.Buffer = buf;
    }

    /// <summary>The lamps along one side of a block: offsets from its first corner, m, for a side so long. Shared with the ground shader's pools of light (client/shaders/ground.gdshader, lamp_pool).</summary>
    public static int Lamps(double len) => Math.Max(1, (int)Math.Floor(len / LampGap));

    /// <summary>Everything in the streets round the eye, as transforms per kind. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam)
    {
        var t = body.Land; var near = Kinds.Select(_ => new List<float>()).ToArray(); var far = Kinds.Select(_ => new List<float>()).ToArray(); const double P = StarSystem.CityPitch; double reach = Kinds.Max(k => k.reach);
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > reach + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm());
            var (i0, j0) = Terrain.BlockOf(ex - reach, ez - reach); var (i1, j1) = Terrain.BlockOf(ex + reach, ez + reach);
            for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++) Place(c, i, j, (kind, x, z, ox, oz) =>
            {
                double dx = x - ex, dz = z - ez, d2 = dx * dx + dz * dz; double r = Kinds[kind].reach; if (d2 > r * r) return;
                var n = c.Dir(x, z); double h = t.Height(n, 1) - (t.Flats.Count > 0 ? t.Sink(n) : 0); if (t.HasSea && h < t.Sea + 0.3) return;
                var at = n * (t.R + h) - cam; var Z = c.X * ox + c.Z * oz; Z = (Z - n * Z.Dot(n)).Norm(); var X = n.Cross(Z);   /* Z out over the road, X along the kerb, Y up */
                bool sh = d2 < Near * Near; if (kind == TreeFar && sh) kind = Tree; (sh ? near : far)[kind].AddRange(new[] { (float)X.X, (float)n.X, (float)Z.X, (float)at.X, (float)X.Y, (float)n.Y, (float)Z.Y, (float)at.Y, (float)X.Z, (float)n.Z, (float)Z.Z, (float)at.Z });
            });
        }
        return new() { Body = body.Id, Origin = cam, Near = near, Far = far };
    }
    static uint Mix(uint a, uint b, uint c) { uint h = a * 0x9E3779B1u ^ b * 0x85EBCA77u ^ c * 0xC2B2AE3Du; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; return h; }
    static double Rnd(uint h) => (h & 0xffffff) / 16777216.0;
    /// <summary>What stands along the four sides of block (i, j) and down the middle of an avenue beside it: put(kind, x, z, and the way out over the road as a unit (ox, oz)).</summary>
    public static void Place(City c, long i, long j, Action<int, double, double, double, double> put)
    {
        var t = c.Land; var (x0, x1, z0, z1) = Terrain.BlockAt(i, j); double u = t.Density(c, (x0 + x1) / 2, (z0 + z1) / 2); if (u < 0.05) return; uint seed = (uint)(c.Seed & 0xffffffff);
        /* the four sides: start corner, the way along, the way out to the road (unit, on the plane), length, the width of that road */
        var sides = new (double sx, double sz, double ax, double az, double len, double road)[] { (x0, z0, 1, 0, x1 - x0, Terrain.LineW(j)), (x1, z1, -1, 0, x1 - x0, Terrain.LineW(j + 1)), (x1, z0, 0, 1, z1 - z0, Terrain.LineW(i + 1)), (x0, z1, 0, -1, z1 - z0, Terrain.LineW(i)) };
        for (int k = 0; k < 4; k++)
        {
            var (sx, sz, ax, az, len, road) = sides[k]; double ox = az, oz = -ax;   /* out to the road: the side's left as it runs round the block one way */
            { double mx = sx + ax * len / 2, mz = sz + az * len / 2; if (c.InGrounds(mx + ox * 3, mz + oz * 3)) continue; }   /* no road beyond this side: inside the port's grounds */
            uint h = Mix(seed, (uint)(i * 4 + k), (uint)j); void At(int kind, double along, double into) => put(kind, sx + ax * along - ox * into, sz + az * along - oz * into, ox, oz);
            int nl = Lamps(len); double gap = len / nl;
            for (int q = 0; q < nl; q++) At(Lamp, gap * (q + 0.5), 0.7);
            bool shelter = road > 20 && Rnd(Mix(h, 1, 0)) < 0.6; double sat = len * 0.5 + gap * 0.5 * (Rnd(Mix(h, 2, 0)) < 0.5 ? -1 : 1);
            if (shelter) At(Shelter, sat, 2.4);
            if (u > 0.12)
                for (int q = 1; q < nl; q++) { double a = gap * q; if (shelter && Math.Abs(a - sat) < 4) continue; if (Rnd(Mix(h, 3, (uint)q)) < 0.85) At(TreeFar, a, 1.6); if (Rnd(Mix(h, 4, (uint)q)) < 0.18) { At(Bench, a + 3.2, 3.3); if (Rnd(Mix(h, 5, (uint)q)) < 0.5) At(Bin, a + 5.0, 3.6); } }
            foreach (var a in new[] { 1.2, 2.6, len - 2.6, len - 1.2 }) At(Bollard, a, 0.45);
            if (Rnd(Mix(h, 6, 0)) < 0.25) At(Pillar, 6.5, 2.6);
            if (road > 20 && k % 2 == 0 && u > 0.2)   /* planters down the avenue's median beyond this side, once per avenue (from the block on its lower side) */
                for (double a = 12; a < len - 12; a += 18) put(Planter, sx + ax * a + ox * (road / 2), sz + az * a + oz * (road / 2), ox, oz);
        }
    }
}
