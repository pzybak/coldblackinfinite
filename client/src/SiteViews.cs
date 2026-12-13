using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public abstract partial class SiteView : Node3D { public SiteDef Site = null!; public World W = null!; public abstract void Sync(World w, float dt, Player p); protected float T; public bool Inside; }

public abstract partial class StationView : SiteView
{
    /// <summary>The view for a kind of station.</summary>
    public static StationView Of(SiteDef s) => s.Type switch { "Refinery" => new SmelterView(), "Agri-ring" => new GardensView(), "Foundry" => new WorksView(), _ => new ExchangeView() };
    public static Action<string, float>? Sound;
    protected StructureDef D = null!; protected Node3D _in = null!, _out = null!; readonly List<(Person n, int room)> _npc = new(); protected readonly List<MeshInstance3D> _blink = new(); protected World _w = null!; public virtual float Haze => 0.012f; protected readonly List<BayView> Bays = new(); protected double Clock_; protected Vector3 Eye_;
    protected string Tint => Site.Type switch { "Refinery" => "ff9a4a", "Agri-ring" => "9fe07a", "Foundry" => "ffb070", _ => "8fd0ff" };
    public override void _Ready() { D = W.DefOf(Site); _w = W; _in = new(); _out = new(); AddChild(_in); AddChild(_out); Interior(); Outside(); var st = Docks(); for (int i = 0; i < D.Berths.Count; i++) { var b = new BayView { B = D.Berths[i], I = i, At = this, Style = st }; AddChild(b); Bays.Add(b); } People(Home); }
    /// <summary>How this station's bays look.</summary>
    protected abstract DockStyle Docks();
    /// <summary>The node a room's people and things hang from, in the station's axes.</summary>
    protected virtual Node3D Home(int room) => Bays.FirstOrDefault(b => b.B.Room == room)?.Flat ?? _in;
    /// <summary>Which bays somebody standing inside could see into from here.</summary>
    protected virtual bool BaySeen(BayView b, Vector3 eye, int room) => room == b.B.Room || (eye - b.B.At.V()).Length() < 45;
    void People(Func<int, Node3D> home) { foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.Npc)) { var n = Person.Make(Person.Wears(f.Name, Site.Type), Rng.Hash(Site.Seed, f.Id), f.Name); n.Position = f.Box.Center.V() with { Y = (float)f.Box.Min.Y }; n.Basis = Basis.LookingAt(f.Face.V(), Vector3.Up).Scaled(n.Scale); home(f.Room).AddChild(n); _npc.Add((n, f.Room)); } }
    protected abstract void Interior();
    protected Texture2D Poster(int i) => Art.Poster((int)((Site.Seed + (ulong)i * 3) % 8));
    protected static Texture2D Neon() => Art.Bake("neon", 1400, 420, p => { var pk = new Color("ff4f8a"); var am = new Color("ffc46a"); for (int i = 5; i >= 0; i--) { float a = i == 0 ? 1 : 0.035f; p.Ring(210, 210, 160, new Color(pk, a), 9 + i * 9); var f = Type.Neon; float w = Pen.Len(f, "The Low Tithe", 158); if (i > 0) p.DrawStringOutline(f, new(430, 265), "The Low Tithe", HorizontalAlignment.Left, -1, 158, i * 9, new Color(pk, a)); else p.DrawString(f, new(430, 265), "The Low Tithe", HorizontalAlignment.Left, -1, 158, new("ffd9e6")); } p.Ic("glass", 112, 112, 200, am); p.R(432, 322, 900, 7, am); });
    // ---- public displays, fed from the live economy
    protected void Yard(Pen p) { var b = Art.Of("Tessaract Shipworks"); p.R(0, 0, p.W, p.H, new(b.Bg)); Art.Lockup(p, b, 50, 60, 900, 150, true); p.T(Type.Bold, "Fuel, air, water, hull, modules", 56, 320, 58, new(b.Fg)); p.T(Type.Text, "Parts fitted while you argue about the bill.", 56, 385, 42, new Color(new Color(b.Fg), 0.8f)); }
    /// <summary>Red lights at the far ends, so the size can be read in the dark.</summary>
    protected void Beacons(params (Vector3 p, string c)[] at) { foreach (var (p, c) in at) { var m = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.9f, Height = 1.8f }, Position = p, MaterialOverride = Mats.Glow(c, 14) }; _out.AddChild(m); _blink.Add(m); } }
    protected abstract void Outside();
    public override void Sync(World w, float dt, Player p)
    {
        T += dt; _w = w; Clock_ += dt; Clock_ = Math.Abs(w.Now - Clock_) > 0.5 ? w.Now : Clock_ + (w.Now - Clock_) * Math.Min(1, dt * 4);
        bool at = p.Frame == Site.Id && D.Envelope.Grow(1).Has(p.Pos); var mine = p.Frame == Site.Id ? null : w.Ship_(p.Frame) is { } ps && ps.DockedAt == Site.Id && ps.Dock is not (DockState.Free or DockState.Stored) ? ps : null; Inside = at || mine is { Dock: DockState.Docked }; _in.Visible = Inside; _out.Visible = !Inside; var cam = GetViewport().GetCamera3D(); Eye_ = cam != null ? ToLocal(cam.GlobalPosition) : p.Eye.V(); int room = Inside ? D.RoomAt(new(Eye_.X, Eye_.Y, Eye_.Z)) : -1; if (mine != null) room = w.BayOf(mine).Room;
        foreach (var b in Bays) b.Sync(w, dt, Clock_, Inside && BaySeen(b, Eye_, room) || mine != null && mine.Bay == b.I && mine.Dock != DockState.Settling, !Inside, room == b.B.Room); Folk(dt, p, at); Busy(dt, p, at);
    }
    void Folk(float dt, Player p, bool near)
    {
        if (Inside) foreach (var (n, _) in _npc) if (n.IsVisibleInTree()) n.Move(dt, near ? Eye_ : null);
        foreach (var m in _blink) m.Visible = Mathf.PosMod(T, 2) < 0.4f;
    }
    /// <summary>What goes on inside, each frame.</summary>
    protected abstract void Busy(float dt, Player p, bool near);
}


public partial class FieldView : SiteView
{
    readonly Dictionary<string, Node3D> _ore = new(); StructureDef D = null!;
    public override void _Ready()
    {
        D = W.DefOf(Site); var mat = new ShaderMaterial { Shader = Mats.Sh("rock") };
        foreach (var r in D.Rocks)
        {   // the collision shape is the sphere; bumps stay close to it
            var noise = new FastNoiseLite { Seed = r.Seed, Frequency = 0.9f, FractalOctaves = 4 }; var src = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 72, Rings = 40 }.GetMeshArrays(); var v = src[(int)Mesh.ArrayType.Vertex].AsVector3Array(); for (int i = 0; i < v.Length; i++) { var d = v[i].Normalized(); float q = noise.GetNoise3Dv(d * 1.4f); v[i] = d * ((float)r.R * (1 + q * 0.07f)); } src[(int)Mesh.ArrayType.Vertex] = v; var am = new ArrayMesh(); am.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, src); var st = new SurfaceTool(); st.CreateFrom(am, 0); st.GenerateNormals(); AddChild(new MeshInstance3D { Mesh = st.Commit(), Position = r.Pos.V(), MaterialOverride = mat });
        }
        foreach (var f in D.Fixtures)
        {
            var n = new Node3D { Position = f.Box.Center.V() }; AddChild(n); var k = new Kit(); var rg = new Rng(Rng.Hash((ulong)f.Idx, f.Id)); var (col, e) = f.Idx switch { 0 => ("d0662e", 0.9f), 1 => ("2fd0a0", 1.4f), _ => ("a56cff", 2.2f) }; var m = new StandardMaterial3D { AlbedoColor = new(col), Metallic = 0.6f, Roughness = 0.25f, EmissionEnabled = true, Emission = new(col), EmissionEnergyMultiplier = e }; var up = f.Face.V(); var x = f.Face.Perp().V(); var y = up.Cross(x);
            for (int i = 0; i < 11; i++) { var o = x * (float)rg.Range(-0.7, 0.7) + y * (float)rg.Range(-0.7, 0.7); var d = (up + x * (float)rg.Range(-0.5, 0.5) + y * (float)rg.Range(-0.5, 0.5)).Normalized(); k.Cyl(o - up * 0.9f, o + d * (float)rg.Range(0.35, 0.95), (float)rg.Range(0.09, 0.2), m, 6, 0.02f); } k.Build(n); n.AddChild(new OmniLight3D { LightColor = new(col), LightEnergy = e, OmniRange = 5, Position = up * 0.9f }); _ore[f.Id] = n;
        }
    }
    public override void Sync(World w, float dt, Player p) { if (Engine.GetProcessFrames() % 10 == 0) foreach (var f in D.Fixtures) { int left = World.OreMax(f) - w.Mined.GetValueOrDefault(Site.Id + f.Id); _ore[f.Id].Visible = left > 0; _ore[f.Id].Scale = Vector3.One * (0.5f + 0.5f * left / World.OreMax(f)); } }
}
