using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The domes over the parks of a city sealed in from its air (art/street.py, st_dome): a geodesic half sphere of glass stretched over each park block inside its pavements, seen from far off as a sealed city's mark, with a glazed link from the gallery on each side into a doorway in it.
/// Gathered on a worker thread from <see cref="Terrain.Dome"/> (where the sim keeps their air) as the eye moves, drawn as instances like the street furniture.</summary>
public partial class DomeView : Node3D
{
    // ---- tuning
    /// <summary>How far off domes are drawn, m; within Near of the eye they cast shadows; how far the eye may move before they are placed again; how high a dome rises for its radius.</summary>
    const double Reach = 9000, Near = 500, Slack = 300, Rise = Terrain.DomeRise;

    sealed class Found { public int Body; public D3 Origin; public List<float>[] Near = null!, Far = null!; }
    Instanced _kit = null!; bool _busy, _got; int _body = -1; D3 _origin; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    public static int Count;

    public override void _Ready() => _kit = new Instanced(this, new[] { "st_dome", "st_dome_link" });

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var f)) { _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin; _kit.Fill(f.Near, f.Far); }
        bool any = body != null && body.Land.Cities.Any(c => c.Sealed && (cam - c.C * body.R).Length < Reach + c.Reach * City.Edge) && cam.Length - body.R < 12000 + body.Land.Height(cam.Norm(), 30);
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got; Count = _kit.Show(on, on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity);
    }

    /// <summary>A dome over every park of a sealed city round the eye. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam)
    {
        var t = body.Land; var near = new[] { new List<float>(), new List<float>() }; var far = new[] { new List<float>(), new List<float>() };
        foreach (var c in t.Cities)
        {
            if (!c.Sealed || (cam - c.C * body.R).Length > Reach + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm());
            var (i0, j0) = Terrain.BlockOf(ex - Reach, ez - Reach); var (i1, j1) = Terrain.BlockOf(ex + Reach, ez + Reach);
            for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++)
            {
                if (t.Dome(c, i, j) is not var (cx, cz, r)) continue;
                var n = c.Dir(cx, cz); double h = t.Height(n, 1) - (t.Flats.Count > 0 ? t.Sink(n) : 0); if (t.HasSea && h < t.Sea + 0.5) continue;
                var at = n * (t.R + h - 0.3) - cam; double d = at.Length; if (d > Reach) continue;
                var X = (c.X - n * c.X.Dot(n)).Norm(); var Z = X.Cross(n);   /* a right-handed frame: Z = X x Y */
                Instanced.Put(d < Near ? near[0] : far[0], X * r, n * (r * Rise), Z * r, at);
                var (x0, x1, z0, z1) = Terrain.BlockAt(i, j); double hx = (x1 - x0) / 2 - Terrain.Pavement, hz = (z1 - z0) / 2 - Terrain.Pavement;
                foreach (var (o, deep) in new[] { (X, hx), (-X, hx), (Z, hz), (-Z, hz) })
                {   /* a link from the gallery's back on each side in to the dome's doorway (art/street.py, st_dome_link): Z in from the building line, X across, Y up */
                    var lz = -o; var lx = n.Cross(lz); var p = at + n * 0.3 + o * deep; Instanced.Put(d < Near ? near[1] : far[1], lx, n, lz * (deep - r + 0.3), p);
                }
            }
        }
        return new() { Body = body.Id, Origin = cam, Near = near, Far = far };
    }
}
