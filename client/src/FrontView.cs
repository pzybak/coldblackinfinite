using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The ground floors of the buildings round the eye, modelled (art/front.py): shopfronts, cafes, lobbies, arcades, service walls and loading docks under towers, podiums, offices and works; doors, windows and corner shops under flats.
/// Every face of every building that can take them (<see cref="CityView.Frontable"/>) within <see cref="Reach"/> is cut into bays of about 6 m, and each bay gets a module by the building's kind, whether the face is on a street, and the building's own number.
/// The city shader leaves out the plain ground storey of exactly those buildings (the same distance from the same point: <see cref="CityView.Front"/>), so the modules stand in its place.</summary>
public partial class FrontView : Node3D
{
    // ---- tuning
    /// <summary>How far off the ground floors are modelled, m; within Near of the eye they cast shadows. Slack: how far the eye may move before they are placed again.</summary>
    public const double Reach = 280, Near = 90, Slack = 40;
    static readonly string[] Names = { "fr_shop_a", "fr_shop_b", "fr_cafe", "fr_lobby", "fr_arcade", "fr_service", "fr_dock", "fr_home_door", "fr_home_win", "fr_home_shop" };
    const int ShopA = 0, ShopB = 1, Cafe = 2, Lobby = 3, Arcade = 4, Service = 5, Dock = 6, HomeDoor = 7, HomeWin = 8, HomeShop = 9;
    /// <summary>A module's width along the face as modelled, m.</summary>
    const double Bay = 6;

    /// <summary>Within this of the eye the shops' names are written on their signs, m (beyond, letters would be a pixel high).</summary>
    const double Read = 120;
    /// <summary>A sign to write: which module, where its middle is and which way it faces (gathered coordinates), the bay's own number.</summary>
    readonly record struct Sign(int Kind, D3 At, D3 X, D3 Up, D3 Out, uint H);
    sealed class Found { public int Body; public D3 Origin; public List<float>[] Near = null!, Far = null!; public List<Sign> Signs = new(); }
    readonly List<Label3D> _labels = new();
    Instanced _kit = null!; bool _busy, _got; int _body = -1; D3 _origin; readonly System.Collections.Concurrent.ConcurrentQueue<Found?> _done = new();
    /// <summary>Whether ground floors are placed and drawn now, round <see cref="Node3D.GlobalPosition"/>.</summary>
    public bool Live { get; private set; }
    public static int Count;

    public override void _Ready() => _kit = new Instanced(this, Names);
    /// <summary>Shops are lit by day and brighter by night; homes light up as it gets dark; signs glow.</summary>
    public void Light(float night)
    {
        void E(string m, float e) { if (Models.Mat(m) is BaseMaterial3D b) b.EmissionEnergyMultiplier = e; }
        E("glow_shop", 0.7f + 1.3f * night); E("glow_lobby", 0.7f + 1.3f * night); E("glow_home", 0.03f + 1.3f * night); E("shop_wall", 0.16f + 0.1f * night); E("home_wall", 0.02f + 0.22f * night); E("shop_floor", 0.12f + 0.08f * night); E("shop_wood", 0.12f + 0.08f * night); E("lobby_stone", 0.16f + 0.1f * night); foreach (var s in new[] { "sign_a", "sign_b", "sign_c", "sign_d" }) E(s, 0.5f + 2.0f * night);
    }

    public void Sync(Body? body, D3 cam, D3 rel, Quat rot)
    {
        while (_done.TryDequeue(out var f)) { _busy = false; if (f == null || body == null || f.Body != body.Id) continue; _got = true; _body = f.Body; _origin = f.Origin; _kit.Fill(f.Near, f.Far); Write(f.Signs); }
        bool any = body != null && body.Land.Cities.Any(c => (cam - c.C * body.R).Length < Reach + 400 + c.Reach * City.Edge) && cam.Length - body.R < 900 + body.Land.Height(cam.Norm(), 30);
        if (any && !_busy && (_body != body!.Id || (_origin - cam).Length > Slack)) { _busy = true; var bd = body; var at = cam; System.Threading.Tasks.Task.Run(() => { Found? f = null; try { f = Gather(bd, at); } catch (Exception e) { GD.PrintErr(e); } _done.Enqueue(f); }); }
        Live = any && _body == body!.Id && _got; var tr = Live ? new Transform3D(new Basis(rot.Q()), (rel + rot * _origin).V()) : Transform3D.Identity; Transform = tr;
        Count = _kit.Show(Live, Transform3D.Identity);
    }

    /// <summary>The ground floors round the eye, as placements per module. Runs on a worker.</summary>
    static Found Gather(Body body, D3 cam)
    {
        var t = body.Land; var near = Names.Select(_ => new List<float>()).ToArray(); var far = Names.Select(_ => new List<float>()).ToArray(); var signs = new List<Sign>();
        foreach (var c in t.Cities)
        {
            if ((cam - c.C * body.R).Length > Reach + 400 + c.Reach * City.Edge) continue; var (ex, ez) = c.Plane(cam.Norm());
            var (i0, j0) = Terrain.BlockOf(ex - Reach - 150, ez - Reach - 150); var (i1, j1) = Terrain.BlockOf(ex + Reach + 150, ez + Reach + 150);
            for (long i = i0; i <= i1; i++) for (long j = j0; j <= j1; j++)
            {
                var bl = t.Block(c, i, j); if (bl.Length == 0) continue; var ok = CityView.Frontable(bl); var (x0, x1, z0, z1) = Terrain.BlockAt(i, j); x0 += Terrain.Pavement; x1 -= Terrain.Pavement; z0 += Terrain.Pavement; z1 -= Terrain.Pavement;
                for (int k = 0; k < bl.Length; k++)
                {
                    if (!ok[k]) continue; var b = bl[k]; var nb = c.Dir(b.X, b.Z); var at = nb * (body.R + b.Base) - cam; double d = at.Length; if (d >= Reach) continue;   /* the same test as the city shader's, from the same point */
                    var bx = (c.X - nb * c.X.Dot(nb)).Norm(); var bz = nb.Cross(bx); var foot = at + nb * 2.5;
                    /* the four faces: the way out (on the plane's axes), the half length along, the half depth to the face, whether a street runs past it */
                    var faces = new (double ox, double oz, double half, double deep, bool street)[] { (1, 0, b.B, b.A, x1 - (b.X + b.A) < 8), (-1, 0, b.B, b.A, (b.X - b.A) - x0 < 8), (0, 1, b.A, b.B, z1 - (b.Z + b.B) < 8), (0, -1, b.A, b.B, (b.Z - b.B) - z0 < 8) };
                    for (int f = 0; f < 4; f++)
                    {
                        var (ox, oz, half, deep, street) = faces[f]; var O = bx * ox + bz * oz; var X = nb.Cross(O);   /* X along the face, Y up, Z out */
                        int n = Math.Max(1, (int)Math.Round(half * 2 / Bay)); double w = half * 2 / n; uint h = Mix(b.Look, (uint)f, 77); bool arcade = b.Kind == 5 && street && Rnd(Mix(h, 1, 0)) < 0.3;
                        for (int q = 0; q < n; q++)
                        {
                            int kind = Pick(b.Kind, street, arcade, q, n, Mix(h, 2, (uint)q)); double along = -half + w * (q + 0.5); var p = foot + O * deep + X * along;
                            double dq = p.Length; if (dq > Reach + 40) continue; Instanced.Put(dq < Near ? near[kind] : far[kind], X * (w / Bay), nb, O, p);
                            if (dq < Read && SignAt(kind) is var (sy, sz, _, _)) signs.Add(new(kind, p + nb * sy + O * (sz + 0.006), X, nb, O, Mix(h, 3, (uint)q)));
                        }
                    }
                }
            }
        }
        return new() { Body = body.Id, Origin = cam, Near = near, Far = far, Signs = signs };
    }
    /// <summary>Where a module's sign is (as art/front.py builds it): the height of its middle, how far out its face is, its width and height, m; null for a module without one.</summary>
    static (double y, double z, double w, double h)? SignAt(int kind) => kind switch { ShopA or ShopB or Cafe => (4.45, 0.09, 4.8, 0.6), Lobby => (5.55, 0.09, 2.3, 0.4), Arcade => (4.6, -2.56, 3.8, 0.5), HomeShop => (3.425, 0.09, 4.2, 0.45), _ => null };
    /// <summary>Writes the names on the signs near the eye: each in its sign's light, in one of a few faces, sized to fit.</summary>
    void Write(List<Sign> signs)
    {
        int used = 0;
        foreach (var s in signs)
        {
            if (used == _labels.Count) { var nl = new Label3D { FontSize = 64, OutlineSize = 0, Shaded = false, DoubleSided = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(nl); _labels.Add(nl); }
            var l = _labels[used++]; var (_, _, w, h) = SignAt(s.Kind)!.Value; int trade = s.Kind switch { ShopA => 0, ShopB => 1, Cafe => 2, Lobby => 3, HomeShop => 4, _ => (int)(s.H % 3) };
            var text = ShopNames.Of(trade, s.H).ToUpperInvariant(); var font = ((s.H >> 8) % 4) switch { 0 => Type.Wide, 1 => Type.Bold, 2 => Type.Block, _ => trade == 2 ? Type.Serif : Type.Bold };
            double wide = font == Type.Wide ? 0.82 : font == Type.Bold || font == Type.Block ? 0.46 : 0.5; float px = (float)Math.Min(h * 0.62 / 64, w * 0.78 / (text.Length * wide * 64));
            l.Text = text; l.Font = font; l.PixelSize = px; l.Modulate = (s.Kind switch { ShopA or HomeShop => new Color("58e4ff"), ShopB => new Color("ff5aa0"), Lobby => new Color("e8f4ff"), _ => new Color("ffae48") }) * 1.15f;
            double tw = text.Length * wide * 64 * px, shift = Math.Max(0, tw / 2 - (w / 2 - 0.7));   /* clear of the mark at the sign's left end */
            l.Transform = new Transform3D(new Basis(s.X.Norm().V(), s.Up.V(), s.Out.V()), (s.At + s.X.Norm() * shift).V()); l.Visible = true;
        }
        for (int k = used; k < _labels.Count; k++) _labels[k].Visible = false;
    }
    /// <summary>Which module a bay gets: q of n along a face of a building of this kind, on a street or not, the face an arcade or not.</summary>
    static int Pick(int kind, bool street, bool arcade, int q, int n, uint h)
    {
        double u = Rnd(h); bool mid = q == n / 2;
        switch (kind)
        {
            case 2: if (mid) return HomeDoor; if (street && u < 0.22) return HomeShop; return HomeWin;   /* flats */
            case 4: return u < 0.45 ? Dock : Service;   /* works */
            default:   /* towers, offices, podiums */
                if (!street) return u < 0.2 ? ShopA : Service;
                if (mid && (kind != 5 || u < 0.75)) return Lobby; if (arcade) return Arcade;
                return u < 0.3 ? ShopA : u < 0.55 ? ShopB : u < 0.72 ? Cafe : u < 0.85 ? Lobby : Service;
        }
    }
    static uint Mix(uint a, uint b, uint c) { uint h = a * 0x9E3779B1u ^ b * 0x85EBCA77u ^ c * 0xC2B2AE3Du; h ^= h >> 15; h *= 0x2C1B3C6Du; h ^= h >> 12; return h; }
    static double Rnd(uint h) => (h & 0xffffff) / 16777216.0;
}
