using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public abstract partial class SiteView : Node3D { public SiteDef Site = null!; public World W = null!; public abstract void Sync(World w, float dt, Player p); protected float T; public bool Inside; }

public abstract partial class StationView : SiteView
{
    /// <summary>The view for a kind of station.</summary>
    public static StationView Of(SiteDef s) => s.Type switch { "Refinery" => new SmelterView(), "Agri-ring" => new GardensView(), "Foundry" => new WorksView(), _ => new ExchangeView() };
    public static Action<string, float>? Sound;
    protected StructureDef D = null!; protected Node3D _in = null!, _out = null!; readonly List<(Node3D n, float ph)> _npc = new(); protected readonly List<MeshInstance3D> _blink = new(); protected World _w = null!; public virtual float Haze => 0.012f; protected readonly List<BayView> Bays = new(); protected double Clock_; protected Vector3 Eye_;
    protected string Tint => Site.Type switch { "Refinery" => "ff9a4a", "Agri-ring" => "9fe07a", "Foundry" => "ffb070", _ => "8fd0ff" };
    public override void _Ready() { D = W.DefOf(Site); _w = W; _in = new(); _out = new(); AddChild(_in); AddChild(_out); Interior(); Outside(); var st = Docks(); for (int i = 0; i < D.Berths.Count; i++) { var b = new BayView { B = D.Berths[i], I = i, At = this, Style = st }; AddChild(b); Bays.Add(b); } People(Home); }
    /// <summary>How this station's bays look.</summary>
    protected abstract DockStyle Docks();
    /// <summary>The node a room's people and things hang from, in the station's axes.</summary>
    protected virtual Node3D Home(int room) => Bays.FirstOrDefault(b => b.B.Room == room)?.Flat ?? _in;
    /// <summary>Which bays somebody standing inside could see into from here.</summary>
    protected virtual bool BaySeen(BayView b, Vector3 eye, int room) => room == b.B.Room || (eye - b.B.At.V()).Length() < 45;
    protected abstract void Interior();
    protected void People(Func<int, Node3D> home) { var r = new Rng(Site.Seed); foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.Npc)) { var n = Person(f.Idx, ref r); n.Position = f.Box.Center.V() with { Y = (float)f.Box.Min.Y }; n.Basis = Basis.LookingAt(f.Face.V(), Vector3.Up); home(f.Room).AddChild(n); _npc.Add((n, f.Idx * 1.7f)); } }
    /// <summary>Station people: heavy workwear, hoods and masks. Nobody here shows much skin.</summary>
    static Node3D Person(int i, ref Rng r)
    {
        var n = new Node3D(); var k = new Kit(); var coat = new StandardMaterial3D { AlbedoColor = new Color(new[] { "8a5a1e", "3a4a42", "4a1f2a", "23282c", "4a4230", "2a2a3a" }[i % 6]), Roughness = 0.9f }; var pants = Mats.Get("rubber"); var skin = Mats.Get("skin"); float fw = -1;
        foreach (var s in new[] { -1f, 1f }) { k.Cyl(new(s * 0.1f, 0.1f, 0), new(s * 0.1f, 0.5f, 0.01f), 0.065f, pants, 12, 0.085f); k.Cyl(new(s * 0.1f, 0.5f, 0.01f), new(s * 0.09f, 0.92f, 0), 0.085f, pants, 12, 0.105f); k.B(s * 0.1f - 0.06f, s * 0.1f + 0.06f, 0, 0.11f, -0.17f, 0.09f, "dark"); k.Cyl(new(s * 0.23f, 1.42f, 0), new(s * 0.27f, 1.13f, 0.02f), 0.068f, coat, 12, 0.058f); k.Cyl(new(s * 0.27f, 1.13f, 0.02f), new(s * 0.22f, 0.9f, fw * 0.14f), 0.058f, coat, 12, 0.048f); k.Cyl(new(s * 0.22f, 0.9f, fw * 0.14f), new(s * 0.2f, 0.85f, fw * 0.2f), 0.045f, "rubber", 10, 0.035f); }
        k.Cyl(new(0, 0.84f, 0), new(0, 1.18f, 0), 0.185f, coat, 18, 0.16f); k.Cyl(new(0, 1.18f, 0), new(0, 1.43f, 0), 0.16f, coat, 18, 0.215f); k.Cyl(new(0, 1.43f, 0), new(0, 1.5f, 0), 0.215f, coat, 18, 0.1f); k.Ring(new(0, 0.95f, 0), Vector3.Up, 0.185f, 0.018f, Mats.Get("dark"), 18); k.Cyl(new(0, 1.48f, 0), new(0, 1.56f, 0), 0.055f, skin); k.Cyl(new(0, 1.54f, -0.01f), new(0, 1.68f, 0), 0.075f, skin, 16, 0.092f); k.Cyl(new(0, 1.68f, 0), new(0, 1.75f, 0.01f), 0.092f, skin, 16, 0.055f);
        k.Cyl(new(0, 1.5f, 0.025f), new(0, 1.69f, 0.03f), 0.12f, coat, 16, 0.115f, false); k.Cyl(new(0, 1.69f, 0.03f), new(0, 1.79f, 0.035f), 0.115f, coat, 16, 0.05f); if (i % 3 != 1) { k.B(-0.065f, 0.065f, 1.62f, 1.665f, -0.115f, -0.08f, Mats.Glow(i == 3 ? "ff3b1e" : "46c8d8", 1.4f)); } k.B(-0.05f, 0.05f, 1.53f, 1.6f, -0.12f, -0.07f, "dark"); if (i == 3) { k.B(-0.17f, 0.17f, 1.12f, 1.4f, -0.22f, -0.15f, "dark"); foreach (var s in new[] { -1f, 1f }) k.B(s * 0.24f - 0.07f, s * 0.24f + 0.07f, 1.38f, 1.48f, -0.08f, 0.08f, "dark"); } if (i == 0) { k.B(-0.12f, 0.12f, 1.0f, 1.4f, 0.15f, 0.28f, "hazard"); }
        k.Build(n); return n;
    }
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
        foreach (var (n, ph) in _npc) { n.Scale = new(1, 1 + 0.004f * Mathf.Sin(T * 1.6f + ph), 1); n.Rotation = new(0, n.Rotation.Y, 0.012f * Mathf.Sin(T * 0.5f + ph * 2)); if (near && (n.Position - p.Pos.V()).Length() < 3) { var to = p.Pos.V() - n.Position; float y = Mathf.Atan2(-to.X, -to.Z); n.Rotation = new(0, Mathf.LerpAngle(n.Rotation.Y, y, dt * 3), n.Rotation.Z); } }
        foreach (var m in _blink) m.Visible = Mathf.PosMod(T, 2) < 0.4f;
    }
    /// <summary>What goes on inside, each frame.</summary>
    protected abstract void Busy(float dt, Player p, bool near);
}

public partial class WreckView : SiteView
{
    readonly StructureDef D = StructureDef.Wreck; Node3D _door = null!, _rec = null!; TermDraw _t = null!; OmniLight3D _spark = null!, _tl = null!; float _o; readonly Dictionary<string, Node3D> _lids = new();
    public override void _Ready()
    {
        var k = new Kit(); foreach (var s in D.Solids) if (s.Mat != "prop") k.Box(s.Box, s.Mat); foreach (var r in D.Rooms) { var a = r.Box.Min.V(); var b = r.Box.Max.V(); for (float z = a.Z + 1; z < b.Z; z += 1.8f) foreach (var x in new[] { a.X + 0.05f, b.X - 0.05f }) k.Box(new(x, (a.Y + b.Y) / 2, z), new(0.1f, b.Y - a.Y, 0.14f), "trim"); k.Cyl(new(a.X + 0.2f, b.Y - 0.15f, a.Z), new(a.X + 0.2f, b.Y - 0.15f, b.Z), 0.07f, "pipe"); k.Cyl(new(b.X - 0.2f, b.Y - 0.12f, a.Z), new(b.X - 0.2f, b.Y - 0.12f, b.Z), 0.05f, "copper"); }
        var rr = new Rng(Site.Seed); for (int i = 0; i < 26; i++) { float a = i / 26f * Mathf.Tau, y = 2 + Mathf.Sin(a) * 1.45f, z = 6 + Mathf.Cos(a) * 2.05f, l = (float)rr.Range(0.2, 0.9); k.Cyl(new(4.6f, y, z), new(4.8f + l, y + Mathf.Sin(a) * l * 0.3f, z + Mathf.Cos(a) * l * 0.3f), 0.09f, "rust", 5, 0.01f); } for (int i = 0; i < 5; i++) k.Cable(new(4.4f, 3.3f, 4.4f + i * 0.8f), new(5.8f + i * 0.2f, 2.8f - i * 0.3f, 4 + i), Vector3.Zero, 0.4f, 0.025f, Mats.Get("rubber"));
        foreach (var s in new[] { -1f, 1f }) { k.Cyl(new(s * 6.2f, 2, 4.5f), new(s * 6.2f, 2, 11), 1.1f, "rust", 20); k.Cyl(new(s * 6.2f, 2, 11), new(s * 6.2f, 2, 12.3f), 0.8f, "dark", 20, 1.2f); k.B(s > 0 ? 5 : -6.2f, s > 0 ? 6.2f : -5, 1.6f, 2.4f, 9, 10.4f, "rust"); } k.B(-2.5f, 2.5f, 4.6f, 5.6f, 1, 3.4f, "rust"); k.Cyl(new(-1, 5.6f, 2), new(-1.8f, 8.4f, 1.6f), 0.05f, "steel");
        k.B(-0.8f, 0.8f, 0, 0.8f, -10.9f, -10.2f, "case"); k.B(-0.75f, 0.75f, 0.8f, 1.5f, -10.9f, -10.45f, "dark"); k.B(1.3f, 2.3f, 0, 0.6f, -6.1f, -5.6f, "case"); k.B(2.6f, 4.5f, 0, 0.45f, -6.1f, -5.2f, "case"); k.B(2.65f, 4.45f, 0.45f, 0.58f, -6.05f, -5.25f, "cushion");
        foreach (var f in D.Fixtures) if (f.Kind == Fx.Container) { var b = f.Box; k.Box(new Box(b.Min, new(b.Max.X, b.Max.Y - 0.08, b.Max.Z)), f.Idx is 3 or 4 ? "dark" : "crate"); var n = new Node3D { Position = new((float)b.Center.X, (float)b.Max.Y - 0.04f, (float)b.Center.Z) }; var lk = new Kit(); lk.Box(Vector3.Zero, new((float)b.Size.X + 0.04f, 0.08f, (float)b.Size.Z + 0.04f), "trim"); lk.Build(n); AddChild(n); _lids["box" + f.Idx] = n; } else if (f.Kind == Fx.Log) { k.Box(f.Box, "dark"); k.Box(f.Box.Center.V() + new Vector3(0, 0.063f, 0), new(0.26f, 0.005f, 0.2f), Mats.Glow("46c8d8", 1.8f)); AddChild(new OmniLight3D { Position = f.Box.Center.V() + new Vector3(0, 0.3f, 0), LightColor = new("46c8d8"), LightEnergy = 0.35f, OmniRange = 1.6f }); }
        Art.Put(this, Art.Bake("wk" + Site.Name, 1600, 260, p => { var n = Site.Name.Replace("Derelict: ", "").ToUpper(); p.T(Type.Stencil, n, 800, 200, Pen.Fit(Type.Stencil, n, 1560, 200), new("d8cdb4"), 0); }), new(-5.02f, 1.5f, -3.2f), -Mathf.Pi / 2, 4.6f, 0.75f, 1); k.Build(this); _rec = new Node3D(); AddChild(_rec); var rk = new Kit(); rk.Box(D.Fix("recorder").Box, Mats.Get("hazard") is var hz ? "hazard" : ""); rk.Build(_rec);
        _door = new Node3D(); AddChild(_door); var dk = new Kit(); dk.Box(D.Doors[2].Box, "door"); dk.Build(_door); (_, _t, _) = TermDraw.Make(this, new(0, 1.16f, -10.43f), Vector3.Back, 1.1f, 0.62f, 0, W.Wrecks.First(x => x.Id == Site.Id).Computer.Term, false); _t.Pal = (Color[])_t.Pal.Clone(); _t.Pal[0] = new("ffb347");
        _tl = new OmniLight3D { Position = new(0, 1.3f, -9.8f), LightColor = new("ffb347"), LightEnergy = 0.7f, OmniRange = 4 }; AddChild(_tl); _spark = new OmniLight3D { Position = new(-0.6f, 2.3f, -2), LightColor = new("9fd0ff"), OmniRange = 5 }; AddChild(_spark); AddChild(new OmniLight3D { Position = new(-2.8f, 2.2f, -3.8f), LightColor = new("ff3b1e"), LightEnergy = 0.5f, OmniRange = 4 });
    }
    public override void Sync(World w, float dt, Player p) { T += dt; var k = w.Wrecks.First(x => x.Id == Site.Id); _o = Mathf.MoveToward(_o, k.VaultOpen ? 1 : 0, dt); _door.Position = new(0, 0, _o * 1.25f); _rec.Visible = !k.RecorderTaken; _t.Poll(); float s = Mathf.PosMod(T, 5.3f); _spark.LightEnergy = s < 0.5f && Mathf.Sin(T * 90) > 0.2f ? 3 : 0; foreach (var (id, n) in _lids) { bool open = k.Loot.GetValueOrDefault(id) is not { Count: > 0 }; n.Rotation = new(0, 0, open ? 0.5f : 0); } }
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
