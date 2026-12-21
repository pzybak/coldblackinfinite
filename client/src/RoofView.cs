using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What stands on the roofs round the eye (models from art/roof.py): plant rooms, cooling units, masts, gardens (under glass in a sealed city), landing pads, solar arrays, water tanks, by the building's kind, shape, size and its own number.
/// Placed on the top of each building within reach (the top tier of a stepped tower, the narrowed top of a tapering one), kept within its edge and clear of any taller building standing on it, as a tower stands on its podium.</summary>
public partial class RoofView : Node3D
{
    // ---- tuning
    /// <summary>How far off roofs are furnished, m; within Near of the eye what stands on them casts shadows; how far the eye may move before they are placed again.</summary>
    const double Reach = 1800, Near = 260, Slack = 120;
    static readonly (string name, double reach, double ex, double ez)[] Kinds = { ("rf_plant", Reach, 5.0, 2.2), ("rf_cool", Reach, 3.2, 1.3), ("rf_mast", Reach, 1.2, 1.2), ("rf_garden", 700, 5.2, 5.2), ("rf_pad", Reach, 11.7, 9.0), ("rf_solar", 1200, 4.0, 2.7), ("rf_tank", 1200, 1.6, 3.2), ("rf_glasshouse", 900, 5.2, 5.2) };
    /// <summary>Beyond this, m, each model is drawn as its far version (art/roof.py, the same name with _far): a few boxes, the fine parts being smaller than a pixel there. They follow the near ones in the kit.</summary>
    const double FarAt = 300;
    const int Plant = 0, Cool = 1, Mast = 2, Garden = 3, Pad = 4, Solar = 5, Tank = 6, GlassHouse = 7;   /* a garden under glass, where the city is sealed in from its air */
    /// <summary>The roof is cut into cells about this big, m, each holding one thing or nothing.</summary>
    const double Cell = 13;
    /// <summary>By the building's kind, how likely a cell is to hold each model (by index in <see cref="Kinds"/>; masts and pads are placed apart); the rest stays bare.</summary>
    static readonly double[][] Weights =
    {
        new[] { 0.28, 0.34, 0, 0, 0, 0.08, 0.1 },     /* glass towers: plant and cooling */
        new[] { 0.22, 0.3, 0, 0, 0, 0.25, 0.05 },     /* offices: some solar besides */
        new[] { 0.1, 0.05, 0, 0.32, 0, 0.22, 0.14 },  /* flats: gardens, panels, tanks */
        new double[7],                                /* houses: their own pitched roofs */
        new[] { 0.06, 0.2, 0, 0, 0, 0.5, 0.1 },       /* works: rows of panels */
        new[] { 0.14, 0.14, 0, 0.42, 0, 0.1, 0 },     /* podiums: gardens round the tower */
        new double[7],                                /* bridges */
    };

    sealed class Found { public int Body; public D3 Origin; public List<float>[] Near = null!, Far = null!; }
    Instanced _kit = null!; bool _busy, _got; int _body = -1; D3 _origin; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    public static int Count;

    public override void _Ready() => _kit = new Instanced(this, Kinds.Select(k => k.name).Concat(Kinds.Select(k => k.name + "_far")).ToArray());

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var f)) { _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin; _kit.Fill(f.Near, f.Far); }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < Reach + c.Reach * City.Edge) && cam.Length - body.R < 6000 + body.Land.Height(cam.Norm(), 30);
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        bool on = any && _body == body!.Id && _got; Count = _kit.Show(on, on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity);
    }

    /// <summary>Everything on the roofs round the eye, as placements per model. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam)
    {
        var t = body.Land; var near = Kinds.Concat(Kinds).Select(_ => new List<float>()).ToArray(); var far = Kinds.Concat(Kinds).Select(_ => new List<float>()).ToArray();
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > Reach + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm());
            var (i0, j0) = Terrain.BlockOf(ex - Reach, ez - Reach); var (i1, j1) = Terrain.BlockOf(ex + Reach, ez + Reach);
            for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++)
            {
                var bl = t.Block(c, i, j);
                foreach (var b in bl)
                {
                    if (Terrain.BlockOf(b.X, b.Z) != (i, j)) continue;   /* an arcology's, taken on the block its middle is in */
                    double sc = CityView.Form(b) switch { CityView.Block => 1.0, CityView.Stepped => 0.8, CityView.Taper => 0.5, CityView.Drum => 0.68, _ => 0 }; if (sc == 0 || b.Kind is 3 or 6 || b.Kind >= Weights.Length) continue;
                    var nb = c.Dir(b.X, b.Z); var top = nb * (body.R + b.Top) - cam; double d = top.Length; if (d > Reach) continue;
                    var bx = (c.X - nb * c.X.Dot(nb)).Norm(); var bz = nb.Cross(bx); double ha = b.A * sc - 0.8, hb = b.B * sc - 0.8; uint h = b.Look;
                    void Put(int kind, double u, double v, bool turn)
                    {
                        if (kind == Garden && c.Sealed) kind = GlassHouse; var (kx, kz) = turn ? (Kinds[kind].ez, Kinds[kind].ex) : (Kinds[kind].ex, Kinds[kind].ez); if (kx * 2 > ha * 2 || kz * 2 > hb * 2) return;
                        double px = Math.Clamp(u * ha, -ha + kx, ha - kx), pz = Math.Clamp(v * hb, -hb + kz, hb - kz);
                        foreach (var o in bl) if (o.Top > b.Top + 0.5 && Math.Abs(b.X + px - o.X) < o.A + kx && Math.Abs(b.Z + pz - o.Z) < o.B + kz) return;   /* a taller building stands there */
                        var at = top + bx * px + bz * pz; double dd = at.Length; if (dd > Kinds[kind].reach) return; int draw = dd > FarAt ? kind + Kinds.Length : kind;
                        var X = turn ? bz : bx; var Z = turn ? bx : -bz;   /* a right-handed frame: Z = X x Y */ Instanced.Put(dd < Near ? near[draw] : far[draw], X, nb, Z, at);
                    }
                    double R(int k) => Rnd(Mix(h, (uint)k, 31)); bool T(int k) => R(k) < 0.5;
                    if (b.Kind == 0 && ha > 13 && hb > 13 && R(1) < 0.3) { Put(Pad, 0, 0, T(2)); continue; }   /* a tower with a pad has nothing else on top */
                    if (b.High > 60 && b.Kind is 0 or 1 && R(3) < 0.5) Put(Mast, R(4) < 0.5 ? 0.9 : -0.9, R(5) < 0.5 ? 0.9 : -0.9, false);
                    /* the rest of the roof in cells of about Cell m, each holding one thing or nothing, by what the building is */
                    var w = Weights[b.Kind]; int nx = Math.Max(1, (int)(2 * ha / Cell)), nz = Math.Max(1, (int)(2 * hb / Cell));
                    for (int a = 0; a < nx; a++) for (int q = 0; q < nz; q++)
                    {
                        int k = 10 + 2 * (a * 17 + q); double r = R(k), acc = 0; int pick = -1;
                        for (int m = 0; m < w.Length; m++) { acc += w[m]; if (r < acc) { pick = m; break; } }
                        if (pick < 0 || pick == Mast || pick == Pad) continue;
                        double u = nx == 1 ? (R(k + 1) - 0.5) * 0.6 : (a + 0.5) / nx * 2 - 1, v = nz == 1 ? (R(k + 7) - 0.5) * 0.6 : (q + 0.5) / nz * 2 - 1;
                        Put(pick, u, v, b.Kind == 4 ? false : T(k + 1));
                    }
                }
            }
        }
        return new() { Body = body.Id, Origin = cam, Near = near, Far = far };
    }
    static uint Mix(uint a, uint b, uint c) { uint h = a * 0x9E3779B1u ^ b * 0x85EBCA77u ^ c * 0xC2B2AE3Du; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; return h; }
    static double Rnd(uint h) => (h & 0xffffff) / 16777216.0;
}
