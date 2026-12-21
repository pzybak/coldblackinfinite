using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What stands in a city's streets round the eye (models from art/street.py): lamps along both kerbs, trees between them, bollards at the corners, benches and bins, shelters along the avenues, information pillars at some corners, planters down the avenues' medians.
/// All placed from the grid and the city's seed (<see cref="Place"/>), gathered on a worker thread as the eye moves, drawn as instances. The ground shader lights a pool under each lamp at night from the same rule (<see cref="Lamps"/>).</summary>
public partial class StreetView : Node3D
{
    // ---- tuning
    /// <summary>How far off each model is drawn, m; within Near of the eye they cast shadows, and a tree has its full crown.</summary>
    const double Near = 140, Slack = 50;
    static readonly (string name, double reach)[] Kinds = { ("st_lamp", 750), ("st_tree", Near), ("st_tree_far", 700), ("st_bench", 260), ("st_bollard", 220), ("st_shelter", 400), ("st_pillar", 300), ("st_bin", 200), ("st_planter", 500), ("st_gallery", 900), ("st_gallery_door", 400), ("st_gallery_end", 700), ("st_gallery_back", 700) };
    public const int Lamp = 0, Tree = 1, TreeFar = 2, Bench = 3, Bollard = 4, Shelter = 5, Pillar = 6, Bin = 7, Planter = 8, Gallery = 9, GalleryDoor = 10, GalleryEnd = 11, GalleryBack = 12;
    /// <summary>A sealed city's gallery bay is so long, m (art/street.py, GL); its glass stands where the sim's does (<see cref="Terrain.Glass"/>).</summary>
    const double Bay = 6.5, GalleryIn = Terrain.GalleryIn;
    /// <summary>The pavement's width from the kerb to the building line, m (as the ground shader draws it); a lamp's spacing along a kerb, m.</summary>
    public const double Walk = Terrain.Pavement, LampGap = 26;

    sealed class Found { public int Body; public D3 Origin; public List<float>[] Near = null!, Far = null!; }
    Instanced _kit = null!; bool _busy, _got; int _body = -1; D3 _origin; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    public static int Count;

    public override void _Ready() => _kit = new Instanced(this, Kinds.Select(k => k.name).ToArray());
    /// <summary>The lamps come on as the light goes.</summary>
    public void Light(float night) { if (Models.Mat("glow_street") is BaseMaterial3D m) m.EmissionEnergyMultiplier = 0.15f + 2.6f * night; }

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var f))
        {
            _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin;
            _kit.Fill(f.Near, f.Far);
        }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < 1200 + c.Reach * City.Edge) && cam.Length - body.R < 1500 + body.Land.Height(cam.Norm(), 30); Count = 0;
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got; var tr = on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity;
        Count = _kit.Show(on, tr);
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
            for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++) Place(c, i, j, (kind, x, z, ox, oz, sx) =>
            {
                double dx = x - ex, dz = z - ez, d2 = dx * dx + dz * dz; double r = Kinds[kind].reach; if (d2 > r * r) return;
                var n = c.Dir(x, z); double h = t.Height(n, 1) - (t.Flats.Count > 0 ? t.Sink(n) : 0); if (t.HasSea && h < t.Sea + 0.3) return;
                var at = n * (t.R + h) - cam; var Z = c.X * ox + c.Z * oz; Z = (Z - n * Z.Dot(n)).Norm(); var X = n.Cross(Z);   /* Z out over the road, X along the kerb, Y up */
                bool sh = d2 < Near * Near; if (kind == TreeFar && sh) kind = Tree; Instanced.Put((sh ? near : far)[kind], X * sx, n, Z, at);
            });
        }
        return new() { Body = body.Id, Origin = cam, Near = near, Far = far };
    }
    public static uint Mix(uint a, uint b, uint c) { uint h = a * 0x9E3779B1u ^ b * 0x85EBCA77u ^ c * 0xC2B2AE3Du; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; return h; }
    static double Rnd(uint h) => (h & 0xffffff) / 16777216.0;
    /// <summary>What stands along the four sides of block (i, j) and down the middle of an avenue beside it: put(kind, x, z, the way out over the road as a unit (ox, oz), and a stretch along the kerb).
    /// In a city sealed in from its air the pavements are under glass instead (art/street.py, gallery): a gallery down each side, closed at its end corner by an end wall, with a lock wherever a crossing comes over the road and glass at its back where no building fronts it; no lamps, trees, shelters or planters out in the air.</summary>
    public static void Place(City c, long i, long j, Action<int, double, double, double, double, double> put)
    {
        var t = c.Land; var (x0, x1, z0, z1) = Terrain.BlockAt(i, j); double u = t.Density(c, (x0 + x1) / 2, (z0 + z1) / 2); if (u < 0.05) return; uint seed = (uint)(c.Seed & 0xffffffff);
        /* the four sides: start corner, the way along, the way out to the road (unit, on the plane), length, the width of that road */
        var backs = c.Sealed ? t.Backs(c, i, j) : null;
        var sides = new (double sx, double sz, double ax, double az, double len, double road)[] { (x0, z0, 1, 0, x1 - x0, Terrain.LineW(j)), (x1, z1, -1, 0, x1 - x0, Terrain.LineW(j + 1)), (x1, z0, 0, 1, z1 - z0, Terrain.LineW(i + 1)), (x0, z1, 0, -1, z1 - z0, Terrain.LineW(i)) };
        for (int k = 0; k < 4; k++)
        {
            var (sx, sz, ax, az, len, road) = sides[k]; double ox = az, oz = -ax;   /* out to the road: the side's left as it runs round the block one way */
            { double mx = sx + ax * len / 2, mz = sz + az * len / 2; if (c.InGrounds(mx + ox * 3, mz + oz * 3)) continue; }   /* no road beyond this side: inside the port's grounds */
            uint h = Mix(seed, (uint)(i * 4 + k), (uint)j); void At(int kind, double along, double into, double st = 1) => put(kind, sx + ax * along - ox * into, sz + az * along - oz * into, ox, oz, st);
            int nl = Lamps(len); double gap = len / nl;
            if (c.Sealed)
            {   /* from the far side of the corner square it starts at, to its own end corner, which it closes */
                double run = len - Walk - GalleryIn; int m = Math.Max(1, (int)Math.Round(run / Bay)); double seg = run / m;
                for (int q = 0; q < m; q++) At(Gallery, Walk + seg * (q + 1), GalleryIn, seg / Bay);
                At(GalleryEnd, len - GalleryIn, GalleryIn); At(GalleryDoor, len - Terrain.LockAt, GalleryIn);   /* the end wall carries the lock at LockAt along the next side */
                foreach (var (bk, ba, bb) in backs!) if (bk == k) { int mb = Math.Max(1, (int)Math.Round((bb - ba) / Bay)); double sb = (bb - ba) / mb; for (int q = 0; q < mb; q++) At(GalleryBack, ba + sb * (q + 1), GalleryIn, sb / Bay); }   /* glass at its back where no building fronts it (Terrain.Backs) */
                for (int q = 1; q < nl; q++) { double a = gap * q; if (Rnd(Mix(h, 4, (uint)q)) < 0.18) { At(Bench, a + 3.2, 3.3); if (Rnd(Mix(h, 5, (uint)q)) < 0.5) At(Bin, a + 5.0, 3.6); } }
                foreach (var a in new[] { 1.2, 2.6, len - 2.6, len - 1.2 }) At(Bollard, a, 0.45);
                if (Rnd(Mix(h, 6, 0)) < 0.25) At(Pillar, 6.5, 2.6);
                continue;
            }
            for (int q = 0; q < nl; q++) At(Lamp, gap * (q + 0.5), 0.7);
            bool shelter = road > 20 && Rnd(Mix(h, 1, 0)) < 0.6; double sat = len * 0.5 + gap * 0.5 * (Rnd(Mix(h, 2, 0)) < 0.5 ? -1 : 1);
            if (shelter) At(Shelter, sat, 2.4);
            if (u > 0.12)
                for (int q = 1; q < nl; q++) { double a = gap * q; if (shelter && Math.Abs(a - sat) < 4) continue; if (Rnd(Mix(h, 3, (uint)q)) < 0.85) At(TreeFar, a, 1.6); if (Rnd(Mix(h, 4, (uint)q)) < 0.18) { At(Bench, a + 3.2, 3.3); if (Rnd(Mix(h, 5, (uint)q)) < 0.5) At(Bin, a + 5.0, 3.6); } }
            foreach (var a in new[] { 1.2, 2.6, len - 2.6, len - 1.2 }) At(Bollard, a, 0.45);
            if (Rnd(Mix(h, 6, 0)) < 0.25) At(Pillar, 6.5, 2.6);
            if (road > 20 && k % 2 == 0 && u > 0.2)   /* planters down the avenue's median beyond this side, once per avenue (from the block on its lower side) */
                for (double a = 12; a < len - 12; a += 18) put(Planter, sx + ax * a + ox * (road / 2), sz + az * a + oz * (road / 2), ox, oz, 1);
        }
    }
}
