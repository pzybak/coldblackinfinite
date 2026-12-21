using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Street signs (art/street.py, st_sign): one at a corner of every crossing, its two blades along the two streets, each with the name of the street it runs along (<see cref="City.Line"/>), so an address can be found on foot.
/// The posts are drawn as instances out to <see cref="Reach"/>; the names are real text on the signs within <see cref="Read"/> of the eye.</summary>
public partial class SignView : Node3D
{
    // ---- tuning
    /// <summary>How far off signs stand, m; within Read of the eye their names are written on them; how far the eye may move before they are placed again.</summary>
    const double Reach = 320, Read = 90, Slack = 15;
    /// <summary>How far the post stands in from both kerbs, m; the heights of the blades' middles, along the model's X and Z (as art/street.py builds them).</summary>
    const double In = 1.5, LowY = 2.75, HighY = 3.07;

    Instanced _kit = null!; readonly Node3D _root = new(); readonly List<Label3D> _labels = new(); int _body = -1; D3 _origin; bool _got;
    public static int Count;

    public override void _Ready() { _kit = new Instanced(this, new[] { "st_sign" }); AddChild(_root); }
    static string Short(string n) => n.Replace(" Boulevard", " Blvd").Replace(" Avenue", " Ave").Replace(" Street", " St").ToUpperInvariant();

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < Reach + c.Reach * City.Edge) && cam.Length - body.R < 400 + body.Land.Height(cam.Norm(), 30);
        if (any && (_body != body!.Id || (_origin - cam).Length > Slack)) Gather(body, cam);
        bool on = any && _body == body!.Id && _got; var tr = on ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity;
        Count = _kit.Show(on, tr); _root.Visible = on; if (on) _root.Transform = tr;
    }

    /// <summary>Places the signs round the eye and writes the names on the near ones. Few enough to do here.</summary>
    void Gather(Body body, D3 cam)
    {
        var t = body.Land; var near = new List<float>(); var far = new List<float>(); int used = 0; const double P = StarSystem.CityPitch;
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > Reach + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm());
            var (i0, j0) = Terrain.BlockOf(ex - Reach, ez - Reach); var (i1, j1) = Terrain.BlockOf(ex + Reach, ez + Reach);
            for (long i = i0; i <= i1 + 1; i++) for (long j = j0; j <= j1 + 1; j++)
            {
                var (x0, _, z0, _) = Terrain.BlockAt(i, j); double x = x0 + In, z = z0 + In, dx = x - ex, dz = z - ez, d = Math.Sqrt(dx * dx + dz * dz); if (d > Reach) continue;
                if (t.Density(c, x0 + 40, z0 + 40) < 0.05 || c.PortBlock(i, j) || c.InGrounds(i * P, z0 + 6) || c.InGrounds(x0 + 6, j * P)) continue;
                var n = c.Dir(x, z); double h = t.Height(n, 1) - (t.Flats.Count > 0 ? t.Sink(n) : 0); if (t.HasSea && h < t.Sea + 0.3) continue;
                D3 Flat(D3 v) => (v - n * v.Dot(n)).Norm(); D3 u = Flat(c.X), v = Flat(c.Z); bool rh = u.Cross(n).Dot(v) > 0; var X = rh ? u : v; var Z = X.Cross(n); var at = n * (t.R + h) - cam;
                Instanced.Put(d < 140 ? near : far, X, n, Z, at);
                if (d > Read) continue;
                /* the blade along u names the Way (the line z = j·P), the one along v the Street (x = i·P); which is lower depends on which way round the frame had to go */
                foreach (var (dir, y, name) in new[] { (u, rh ? LowY : HighY, c.Line(false, j)), (v, rh ? HighY : LowY, c.Line(true, i)) })
                    foreach (int side in new[] { 1, -1 })
                    {
                        if (used == _labels.Count) { var nl = new Label3D { Font = Type.Bold, FontSize = 64, PixelSize = 0.0027f, Modulate = new Color(0.93f, 0.95f, 0.97f), OutlineSize = 0, Shaded = false, DoubleSided = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _root.AddChild(nl); _labels.Add(nl); }
                        var l = _labels[used++]; l.Text = Short(name); var rd = dir * side; var face = rd.Cross(n); l.Transform = new Transform3D(new Basis(rd.V(), n.V(), face.V()), (at + dir * 0.86 + n * y + face * 0.024).V()); l.Visible = true;
                    }
            }
        }
        for (int k = used; k < _labels.Count; k++) _labels[k].Visible = false;
        _kit.Fill(new[] { near }, new[] { far }); _body = body.Id; _origin = cam; _got = true;
    }
}
