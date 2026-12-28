using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A station with its own halls: the rooms are models; this gives them light, living boards, signs, doors that open by themselves and cameras that watch. Rooms are numbered as in the layout, with the bays after them.</summary>
public abstract partial class HallView : StationView
{
    protected const float Pi = Mathf.Pi; protected Node3D[] _room = null!; protected bool[] _seen = null!; ReflectionProbe[] _probe = null!; int _warm;
    protected readonly List<(Live l, int room)> _screens = new(); protected readonly List<(Node3D head, MeshInstance3D led, Vector3 fwd, int room)> _cams = new();
    protected readonly List<(Node3D l, Node3D r, Vector3 at, int a, int b, float w)> _doors = new(); readonly List<float> _open = new(); float _tick; protected int _turn; protected string _who = "";

    /// <summary>The model of each room, in the layout's order.</summary>
    protected abstract string[] Rooms { get; }
    /// <summary>Light that has bounced about a room: its colour, its strength, and where the room's reflections are taken from.</summary>
    protected abstract (string tint, float power, Vector3 eye) Bounce(int room);
    /// <summary>Lights, boards, signs, doors, cameras.</summary>
    protected abstract void Furnish();
    /// <summary>Marks the rooms that can be seen from where the eye is. Its own is marked already; doors that stand open are followed afterwards.</summary>
    protected abstract void See(Vector3 e, int at, bool[] see);
    protected virtual float Boost(int room) => 1;
    protected virtual float Gloss(int room) => 0;
    protected virtual void Reflect(int room, ReflectionProbe p) { }
    /// <summary>Ways between two rooms that are not doors in the layout: hatches, windows.</summary>
    protected virtual IEnumerable<Box> Openings => Array.Empty<Box>();
    protected virtual void Live_(float dt, Player p, bool near, Vector3 eye) { }
    protected override void Interior()
    {
        int n = Rooms.Length; _room = new Node3D[n]; _seen = new bool[n]; _probe = new ReflectionProbe[n]; for (int i = 0; i < n; i++) { _in.AddChild(_room[i] = new Node3D()); Models.Make(Rooms[i], _room[i]); _seen[i] = true; }
        try { Furnish(); Outfitters(); } catch (Exception e) { GD.PushError($"{GetType().Name} at {Site.Name}: {e}"); }   /* a fault in the dressing must not take the halls, the hull and the bays with it */ Linings.Build(_in, D, n, Openings);
        for (int i = 0; i < n; i++)
        {
            var b = D.Rooms[i].Box; foreach (var d in D.Doors) if (d.A == i || d.B == i) b = new(new(Math.Min(b.Min.X, d.Box.Min.X), Math.Min(b.Min.Y, d.Box.Min.Y), Math.Min(b.Min.Z, d.Box.Min.Z)), new(Math.Max(b.Max.X, d.Box.Max.X), Math.Max(b.Max.Y, d.Box.Max.Y), Math.Max(b.Max.Z, d.Box.Max.Z)));   /* over the sill of each of its doors, so no strip of floor between two rooms is left out of both */ var (tint, e, at) = Bounce(i); var c = b.Center.V(); var p = new ReflectionProbe { Position = c, Size = b.Size.V() + new Vector3(0.5f, 0.3f, 0.5f), OriginOffset = at - c, Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new(tint), AmbientColorEnergy = e, MaxDistance = 60 }; Reflect(i, p); _in.AddChild(p); _probe[i] = p;   /* not in the room: a probe hidden with its room let its light go, and caught it again a few frames after the room came into view */
        }
    }
    readonly List<int> _idx = new();
    /// <summary>How open a door is made to stand by something other than people coming near it (an airlock's own state), or null to open for whoever comes.</summary>
    protected virtual float? Held(int door) => null;
    protected override Node3D Home(int room) => room < _room.Length ? _room[room] : base.Home(room);
    /// <summary>Two leaves that part when somebody comes near. index is the door's place in the layout; a and b are the rooms it joins.</summary>
    protected void Door(int index, string leaf)
    {
        var d = D.Doors[index]; var b = d.Box; bool x = b.Size.X > b.Size.Z; float w = (float)Math.Max(b.Size.X, b.Size.Z) / 2; var n = new Node3D { Position = new((float)b.Center.X, (float)b.Min.Y, (float)b.Center.Z), Rotation = new(0, x ? 0 : Pi / 2, 0) }; _in.AddChild(n);
        var l = Models.Make(leaf, n); var r = Models.Make(leaf, n); r.Rotation = new(0, Pi, 0); _doors.Add((l, r, n.Position, d.A, d.B, w)); _idx.Add(index); _open.Add(0); Leaves(_doors.Count - 1, 0);
    }
    void Leaves(int i, float o) { var (l, r, _, _, _, w) = _doors[i]; l.Position = new(-w / 2 - o * w * 0.97f, 0, 0); r.Position = new(w / 2 + o * w * 0.97f, 0, 0); }
    /// <summary>A camera on an arm. At yaw 0 it looks along -z, so the wall it hangs from is behind it at +z.</summary>
    protected void Arm(int room, float x, float y, float z, float yaw) { var n = Models.Make("camera", _room[room]); var at = new Transform3D(new Basis(Vector3.Up, yaw), Vector3.Zero); n.Transform = at with { Origin = new Vector3(x, y, z) + at.Basis * new Vector3(0, 0, -0.28f) }; var h = Models.Part(n, "head"); foreach (var part in n.FindChildren("*", "MeshInstance3D", true, false)) ((MeshInstance3D)part).CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; var led = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.008f, Height = 0.016f }, Position = new(0.03f, 0.03f, -0.152f), MaterialOverride = Mats.Glow("ff2a16", 6), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; h.AddChild(led); _cams.Add((h, led, at.Basis * Vector3.Forward, room)); }
    void Look(Vector3 e)
    {
        int n = _room.Length, at = D.RoomAt(new(e.X, e.Y, e.Z)); var see = new bool[n]; if (at >= 0 && at < n) see[at] = true; See(e, at, see);
        for (int i = 0; i < _doors.Count; i++) if (_open[i] > 0.001f) { var d = _doors[i]; if (d.a < 0 || d.b < 0 || d.a >= n || d.b >= n) continue; if (see[d.a]) see[d.b] = true; else if (at == d.b) see[d.a] = true; }
        foreach (var d in D.Doors) if (d.A >= 0 && d.B >= 0 && d.A < n && d.B < n && (at == d.A || at == d.B) && d.Box.Grow(4).Has(new(e.X, e.Y, e.Z))) see[d.A] = see[d.B] = true;   /* the room beyond a door is drawn, lit, before one gets to it, not as it opens */
        if (_warm < 4) { if (++_warm == 3) foreach (var pr in _probe) pr.OriginOffset += new Vector3(0, 0.001f, 0); Array.Fill(see, true); }   /* the first frames inside: every room drawn while the probes take their light, once, so none of them takes it again in view */
        for (int i = 0; i < n; i++) if (_seen[i] != see[i]) { _seen[i] = see[i]; _room[i].Visible = see[i]; }
    }
    protected override void Busy(float dt, Player p, bool near)
    {
        if (!_in.Visible) { _warm = 0; return; } _who = p.Name; var eye = Eye_; Look(eye);
        for (int i = 0; i < _doors.Count; i++) { var d = eye - new Vector3(0, 1.6f, 0) - _doors[i].at; float want = Held(_idx[i]) ?? (near && Mathf.Abs(d.Y) < 1.5f && new Vector2(d.X, d.Z).Length() < 2.9f ? 1 : 0), o = Mathf.MoveToward(_open[i], want, dt * 2.6f); if (o != _open[i]) { if (_open[i] == 0) Sound?.Invoke("door", 0.5f); _open[i] = o; Leaves(i, Mathf.SmoothStep(0, 1, o)); } }
        // every camera in the room turns to follow whoever is in it, as far as its arm allows
        if (near) foreach (var (head, led, fwd, room) in _cams) if (_seen[room])
        {
            var par = head.GetParent<Node3D>(); var to = par.Transform.Basis.Inverse() * (eye - par.Position); bool sees = to.Length() < 26 && to.Z < 0.3f * to.Length(); float yaw = sees ? Mathf.Clamp(Mathf.Atan2(-to.X, -to.Z), -1.5f, 1.5f) : 0.7f * Mathf.Sin(T * 0.25f + par.Position.X), pitch = sees ? Mathf.Clamp(Mathf.Atan2(to.Y, new Vector2(to.X, to.Z).Length()), -1.2f, 0.4f) : -0.35f;
            var r = head.Rotation; var n = new Vector3(Mathf.MoveToward(r.X, pitch, dt * 0.9f), Mathf.MoveToward(r.Y, yaw, dt * 1.1f), 0); if ((n - r).LengthSquared() > 1e-6f) head.Rotation = n; led.Visible = sees || Mathf.PosMod(T + par.Position.X, 2) < 1.6f;
        }
        // boards change about once a second, one of them at a time
        Gates_(dt); if ((_tick += dt) > 0.12f) { _tick = 0; _turn++; var (l, room) = _screens[_turn % _screens.Count]; if (_seen[room]) l.Refresh(); Live_(dt, p, near, eye); }
        Motion(dt, p, near, eye);
    }
    protected virtual void Motion(float dt, Player p, bool near, Vector3 eye) { }

    protected void Omni(int room, float x, float y, float z, string c, float e, float r, bool sh = false) => _room[room].AddChild(new OmniLight3D { Position = new(x, y, z), LightColor = new(c), LightEnergy = e * Boost(room), OmniRange = r, OmniAttenuation = 1.1f, ShadowEnabled = sh, LightSize = 0.1f, LightSpecular = Gloss(room), LightVolumetricFogEnergy = 0.5f });
    protected void Beam(int room, float x, float y, float z, float tx, float ty, float tz, string c, float e, float r, float angle, bool sh, float size = 0.3f) { var s = new SpotLight3D { LightColor = new(c), LightEnergy = e, SpotRange = r, SpotAngle = angle, SpotAngleAttenuation = 0.7f, SpotAttenuation = 0.7f, ShadowEnabled = sh, LightSize = size, LightSpecular = 0, ShadowBias = 0.04f, LightVolumetricFogEnergy = 0.8f }; _room[room].AddChild(s); var at = new Vector3(x, y, z); var to = new Vector3(tx, ty, tz); s.LookAtFromPosition(at, to, Mathf.Abs((to - at).Normalized().Y) > 0.98f ? Vector3.Forward : Vector3.Up); }
    protected Live Screen(int room, Vector3 at, float yaw, float w, float h, int px, int py, Action<Pen> draw) { var l = Live.Make(_room[room], new Transform3D(new Basis(Vector3.Up, yaw), at), w, h, px, py, draw); _screens.Add((l, room)); return l; }
    protected StationState St => _w.Econ.St(Site.Id);
    protected static readonly Color Up = new("6fe39a"), Down = new("ff7a5a"), Sky = new("8fc8f0");
    /// <summary>The colours of a station's boards: ground, heading bar, row, rule, ink, and the colour for numbers.</summary>
    protected Color Night = new("070b12"), Bar_ = new("15243a"), Row_ = new("0f1826"), Rule = new("c9974a"), Cream = new("f3e3c4"), Amber = new("ffb347"); protected string Frame_ = "paint_navy", Edge = "brass", NumberInk = "f0e2b8";
    protected void Head(Pen p, string t, string right = "") { p.R(0, 0, p.W, p.H, Night); p.R(0, 0, p.W, 92, Bar_); p.T(Type.Bold, t, 26, 67, 62, Cream, -1, 4); if (right != "") p.T(Type.Text, right, p.W - 26, 64, 42, new Color(Cream, 0.7f), 1, 2); p.R(0, 92, p.W, 4, Rule); }
    /// <summary>Prices, one good to a line. The arrow compares with what the good is normally worth.</summary>
    protected void Board(Pen p, int page)
    {
        Head(p, "PRICES", "PAY / ASK"); var s = St; int i = 0; foreach (var g in s.Target.Keys.Where(x => Items.Get(x).Freight).OrderBy(x => Items.Get(x).Name).Skip(page * 8).Take(8))
        { float y = 112 + i++ * 97; double r = s.Mid(g) / Items.Get(g).Price; var c = r > 1.15 ? Up : r < 0.85 ? Down : Amber; if (i % 2 == 0) p.R(0, y - 4, p.W, 97, new Color(1, 1, 1, 0.025f)); p.Tex(ItemArt.Icon(g), 14, y + 6, 78, 78); p.T(Type.Bold, Items.Get(g).Name, 106, y + 62, Pen.Fit(Type.Bold, Items.Get(g).Name, 250, 50), Cream); p.T(Type.Bold, $"{s.Bid(g)}", 486, y + 64, 60, c, 1); p.T(Type.Bold, $"{s.Ask(g)}", 628, y + 64, 60, new Color(c, 0.75f), 1); float m = 655, q = y + 44; if (r > 1.15) p.P(c, m - 13, q + 10, m + 13, q + 10, m, q - 14); else if (r < 0.85) p.P(c, m - 13, q - 10, m + 13, q - 10, m, q + 14); else p.R(m - 10, q - 2, 20, 5, c); }
    }
    protected void Wanted(Pen p) { Head(p, "IN DEMAND", "today"); var s = St; int i = 0; foreach (var g in s.Used.Keys.Where(x => Items.Get(x).Freight).OrderBy(s.Ratio).Take(4)) { float y = 112 + i++ * 196; p.R(16, y, p.W - 32, 182, Row_); p.Tex(ItemArt.Icon(g), 30, y + 18, 146, 146); p.T(Type.Bold, Items.Get(g).Name, 196, y + 74, Pen.Fit(Type.Bold, Items.Get(g).Name, 440, 62), Cream); p.T(Type.Bold, $"{s.Bid(g)}", 196, y + 152, 78, Amber); p.T(Type.Text, "credits paid per unit", 350, y + 146, 36, new Color(Cream, 0.6f)); } }
    protected string Place(string id) => StarSystem.SystemOf(id) is var k && k != "" && k != _w.SysHere && _w.Stars.Get(k) is { } star ? $"{_w.Site(id)?.Name}, {star.Name}" : _w.Site(id)?.Name ?? "";
    protected void Traffic(Pen p) { Head(p, "DUE IN", Clock()); int i = 0; foreach (var t in _w.Econ.Traders.Where(t => t.To == Site.Id && t.Eta > _w.Now).OrderBy(t => t.Eta).Take(6)) { float y = 112 + i++ * 130; p.R(16, y, p.W - 32, 118, Row_); p.T(Type.Bold, t.Name, 34, y + 52, Pen.Fit(Type.Bold, t.Name, 420, 48), Cream); p.T(Type.Text, t.Qty > 0 && Items.Has(t.Good) ? $"{t.Qty} {Items.Get(t.Good).Name.ToLower()}" : "in ballast", 34, y + 98, 38, new Color(Cream, 0.65f)); p.T(Type.Bold, $"{Math.Max(1, (int)((t.Eta - _w.Now) / 60))} min", p.W - 36, y + 78, 58, Amber, 1); } if (i == 0) p.T(Type.Bold, "NO TRAFFIC", p.W / 2, 480, 70, Amber, 0, 4); }
    protected string Clock() { int m = (int)(_w.Now / 60) % 1440; return $"{m / 60:00}:{m % 60:00}"; }
    /// <summary>The big board over the entrance: every ship on its way here or leaving.</summary>
    protected void Movements(Pen p)
    {
        p.R(0, 0, p.W, p.H, Night); p.R(0, 0, p.W, 100, Bar_); p.T(Type.Bold, "SHIP MOVEMENTS", 40, 74, 72, Cream, -1, 6); p.T(Type.Bold, Clock(), p.W - 40, 76, 80, Amber, 1, 4); var h = new Color(Cream, 0.5f); foreach (var (t, x) in new[] { ("Due", 40f), ("Ship", 220), ("From", 660), ("To", 980), ("Cargo", 1300) }) p.T(Type.Text, t, x, 146, 36, h, -1, 2); p.R(0, 158, p.W, 3, Rule);
        int i = 0; foreach (var t in _w.Econ.Traders.Where(t => t.Eta > _w.Now && (t.To == Site.Id || t.From == Site.Id)).OrderBy(t => t.Eta).Take(9))
        { float y = 166 + i++ * 72; bool inb = t.To == Site.Id; var c = inb ? Amber : Sky; if (i % 2 == 0) p.R(0, y, p.W, 72, new Color(1, 1, 1, 0.03f)); int m = (int)(t.Eta / 60) % 1440; p.T(Type.Bold, $"{m / 60:00}:{m % 60:00}", 40, y + 53, 52, c); p.T(Type.Bold, t.Name, 220, y + 53, Pen.Fit(Type.Bold, t.Name, 410, 48), Cream); foreach (var (id, x) in new[] { (t.From, 660f), (t.To == "" ? t.Abroad : t.To, 980) }) p.T(Type.Bold, id == Site.Id ? "Here" : Place(id), x, y + 53, Pen.Fit(Type.Bold, Place(id), 300, 46), id == Site.Id ? c : Cream); var g = t.Qty > 0 && Items.Has(t.Good) ? Items.Get(t.Good).Name : "Empty"; p.T(Type.Text, g, 1300, y + 53, Pen.Fit(Type.Text, g, 310, 44), new Color(Cream, 0.8f)); }
        if (i == 0) p.T(Type.Bold, "NO MOVEMENTS", p.W / 2, 480, 90, Amber, 0, 6);
    }
    protected void Jobs5(Pen p) { p.R(0, 0, p.W, p.H, Night); int i = 0; foreach (var c in St.Board.Take(5)) { float y = 8 + i++ * 90; p.R(14, y, p.W - 28, 80, Row_); p.Tex(ItemArt.Icon(c.Good != "" && Items.Has(c.Good) ? c.Good : "recorder"), 24, y + 5, 70, 70); p.T(Type.Bold, c.Title, 116, y + 56, Pen.Fit(Type.Bold, c.Title, p.W - 420, 50), Cream); p.T(Type.Bold, $"{c.Pay:#,0} cr", p.W - 34, y + 58, 52, Amber, 1); if (c.Abroad) p.T(Type.Text, $"{_w.StarOf(StarSystem.SystemOf(c.To)).Name.ToUpper()} SYSTEM", p.W - 34, y + 22, 26, Cream, 1, 2); } if (i == 0) p.T(Type.Bold, "NOTHING POSTED", p.W / 2, 250, 70, Amber, 0, 4); }
    protected static Texture2D Cut(string t, int w = 1600, int h = 200, float track = 14, string col = "e2b25c") => Art.Bake($"cut{t}{w}{h}{col}", w, h, p => { int s = Pen.Fit(Type.Serif, t, w - 40, (int)(h * 0.92f), track); p.T(Type.Serif, t, w / 2f, h / 2f + s * 0.31f, s, new(col), 0, track); });
    protected void Set(int room, Texture2D t, float x, float y, float z, float yaw, float w, float h, float worn = 0, float glow = 0) => Art.Put(_room[room], t, new(x, y, z), yaw, w, h, worn, glow);
    /// <summary>A sign on its own thin board.</summary>
    protected void Plaque(int room, Texture2D t, float x, float y, float z, float yaw, float w, float h, float glow) { var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), new(x, y, z)) }; k.Box(new(0, 0, -0.04f), new(w + 0.08f, h + 0.08f, 0.07f), Models.Mat("glass_dark")); k.Build(_room[room]); Art.Put(_room[room], t, new(x, y, z), yaw, w, h, 0, glow); }
    /// <summary>A board hung across the docks on two rods.</summary>
    protected void Hang(int room, Texture2D t, float x, float y, float z, float yaw, float w, float h) { var k = new Kit { At = new Transform3D(new Basis(Vector3.Up, yaw), new(x, y, z)) }; k.Box(new(0, 0, -0.035f), new(w + 0.08f, h + 0.08f, 0.06f), Models.Mat("glass_dark")); foreach (var q in new[] { -w / 2 + 0.2f, w / 2 - 0.2f }) k.Cyl(new(q, h / 2, -0.03f), new(q, 5.15f - y, -0.03f), 0.012f, Models.Mat("brass")); k.Build(_room[room]); Set(room, t, x, y, z, yaw, w, h, 0, 1.0f); }
    /// <summary>Over each bay's door what is in it; standing out from the wall beside it, its number, to be read from the far end.</summary>
    protected void Gates(int room, float y, float w = 3.9f, float out_ = 0.62f, float ny = 3.0f, float nz = 2.75f, Func<BerthDef, int>? of = null)
    {
        foreach (var b in D.Belts)
        {
            var c = b.Box.Center.V(); float bw = (float)b.Box.Size.X, l = (float)b.Box.Size.Z; var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool fwd = b.Vel.Z > 0; void V(float u, float v) { st.SetUV(new(u * bw, v * l)); st.SetNormal(Vector3.Up); float s = fwd ? 1 : -1; st.AddVertex(new(c.X + (u - 0.5f) * bw * s, (float)b.Box.Min.Y + 0.104f, c.Z + (v - 0.5f) * l * s)); }
            foreach (var (u, v) in new[] { (0f, 0f), (1, 0), (1, 1), (0, 0), (1, 1), (0, 1) }) V(u, v); var m = new ShaderMaterial { Shader = Mats.Sh("belt") }; m.SetShaderParameter(Sn.Of("speed"), (float)StructureDef.BeltSpeed); m.SetShaderParameter(Sn.Of("grime"), GD.Load<Texture2D>("res://textures/grime_col.jpg")); _room[room].AddChild(new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        }
        foreach (var b in D.Berths)
        {
            if (of != null) room = of(b); int i = D.Berths.IndexOf(b); float yaw = Pi / 2 + b.Turn * Pi / 2; var at = b.Place(new D3(16.4, y, 0)).V(); _gates.Add((Panel(room, at, yaw, w, w * 0.205f, 1400, 287, p => Gate(p, i)), i, "", 1));
            var c = b.Place(new D3(16.4 + out_, ny, nz)).V(); var k = new Kit(); bool ax = b.Turn % 2 == 0; k.Box(c, ax ? new(0.94f, 0.94f, 0.09f) : new(0.09f, 0.94f, 0.94f), Models.Mat(Frame_)); k.Box(c, ax ? new(0.98f, 0.98f, 0.05f) : new(0.05f, 0.98f, 0.98f), Models.Mat(Edge)); k.Cyl(b.Place(new D3(16.4, ny, nz)).V(), c, 0.03f, Models.Mat(Edge)); k.Build(_room[room]); foreach (var q in new[] { 0f, Pi }) { float a = q + (b.Turn % 2 == 0 ? 0 : Pi / 2); Set(room, Number(i + 1, NumberInk), c.X + Mathf.Sin(a) * 0.05f, c.Y, c.Z + Mathf.Cos(a) * 0.05f, a, 0.84f, 0.84f, 0, 0.9f); }
        }
    }
    /// <summary>A display in its own case, standing off the wall on a bracket, so it reads as a thing that was hung there and lit, not as paint.</summary>
    protected Live Panel(int room, Vector3 wall, float yaw, float w, float h, int px, int py, Action<Pen> draw)
    {
        var bs = new Basis(Vector3.Up, yaw); var k = new Kit { At = new Transform3D(bs, wall) }; const float d = 0.13f, rim = 0.07f;
        k.Box(new(0, 0, 0.03f), new(w * 0.5f, h * 0.55f, 0.06f), Models.Mat("paint_dark"));   // the bracket
        k.Box(new(0, 0, 0.06f + d / 2), new(w + rim * 2, h + rim * 2, d), Models.Mat("paint_dark"));   // the case
        foreach (var (cx, cy, sx, sy) in new[] { (0f, h / 2 + rim / 2, w + rim * 2, rim), (0f, -h / 2 - rim / 2, w + rim * 2, rim), (-w / 2 - rim / 2, 0f, rim, h), (w / 2 + rim / 2, 0f, rim, h) }) k.Box(new(cx, cy, 0.06f + d + 0.006f), new(sx, sy, 0.012f), Models.Mat(Frame_));   // the bezel
        k.Build(_room[room]); var led = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.022f, 0.022f, 0.01f) }, MaterialOverride = Mats.Glow("5fe08a", 2.2f), Position = wall + bs * new Vector3(w / 2 + rim / 2, -h / 2 - rim / 2, 0.06f + d + 0.014f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _room[room].AddChild(led);
        return Screen(room, wall + bs * new Vector3(0, 0, 0.06f + d + 0.002f), yaw, w, h, px, py, draw);
    }
    /// <summary>The berth displays, and what each showed last: a change redraws one at once, lighting it again from the top down.</summary>
    readonly List<(Live l, int i, string was, float t)> _gates = new();
    void Gates_(float dt)
    {
        for (int g = 0; g < _gates.Count; g++)
        {
            var (l, i, was, t) = _gates[g]; var (who, what, _) = State(i); var now = who + "|" + what;
            if (now != was) { if (was != "" && Kind(now) != Kind(was)) { t = 0; l.Mat.SetShaderParameter(Sn.Of("wipe"), 0f); } l.Refresh(); was = now; }
            else if (t < 1) { t = Mathf.Min(1, t + dt / 0.8f); l.Mat.SetShaderParameter(Sn.Of("wipe"), t); }
            _gates[g] = (l, i, was, t);
        }
    }
    static string Kind(string s) => new(s.Where(c => !char.IsDigit(c) && c != '.').ToArray());   // what a display says, without its readings
    protected static Texture2D Number(int n, string ink) => Art.Bake($"gate{n}{ink}", 400, 400, p => p.T(Type.Block, $"{n:00}", 200, 318, 340, new(ink), 0, 4));
    /// <summary>What a bay is doing, in a few words.</summary>
    protected (string who, string what, Color c) State(int i)
    {
        var s = _w.InBay(Site.Id, i); if (s != null) return (s.Name, s.Dock switch { DockState.Free => "Cleared to land", DockState.Settling or DockState.Lowering => "Coming down", DockState.Recall => "Coming up from storage", DockState.Raising => "Leaving", _ => D.Tubes ? (s.Venting ? (s.Held ? "Held: person in tube" : s.BayP > 0 ? $"Emptying tube  {s.BayP:0.0} atm" : "Drawing tube in") : s.Tube < 1 ? "Running tube out" : s.BayP < 1 ? $"Filling tube  {s.BayP:0.0} atm" : "In berth") : s.Venting ? (s.Held ? "Vent held: person in bay" : $"Pumping down  {s.BayP:0.0} atm") : s.BayP < 1 ? $"Pressurising  {s.BayP:0.0} atm" : "In berth" }, s.Dock == DockState.Docked && s.BayP >= 1 && !s.Venting ? Up : s.Held ? Down : Amber); var t = _w.CallerIn(Site.Id, i); if (t == null) return ("", "Free", new Color(Cream, 0.55f)); int m = Math.Max(1, (int)((t.Leaves - _w.Now) / 60));
        return (t.Name, t.Call switch { Visit.Inbound => "Cleared to land", Visit.Lowering => "Coming down", Visit.Raising or Visit.Outbound => "Leaving", _ => t.Port == t.From && t.Leaves > _w.Now ? $"Leaves in {m} min" : "Unloading" }, t.Call == Visit.Berthed ? Sky : Amber);
    }
    protected void Gate(Pen p, int i) { var (who, what, c) = State(i); p.R(0, 0, p.W, p.H, Night); p.R(0, 0, 270, p.H, Bar_); p.T(Type.Block, $"{i + 1:00}", 135, 235, 260, Cream, 0, 4); if (who == "") p.T(Type.Bold, "FREE", 320, 190, 150, c, -1, 6); else { p.T(Type.Bold, who, 320, 130, Pen.Fit(Type.Bold, who, 1040, 120), Cream); p.T(Type.Text, what, 322, 230, 78, c); } }
    /// <summary>The board behind the berth desk: all the bays at once.</summary>
    protected void Berths_(Pen p)
    {
        p.R(0, 0, p.W, p.H, Night); int n = D.Berths.Count, rows = (n + 1) / 2; float h = p.H / rows; for (int i = 0; i < n; i++) { var (who, what, c) = State(i); float x = i % 2 == 0 ? 0 : p.W / 2, y = i / 2 * h; p.R(x + 8, y + 8, p.W / 2 - 16, h - 16, Row_); p.R(x + 8, y + 8, 130, h - 16, Bar_); p.T(Type.Block, $"{i + 1:00}", x + 73, y + h / 2 + 42, 118, Cream, 0, 2); p.T(Type.Bold, who == "" ? "Free" : who, x + 160, y + h / 2 + (who == "" ? 22 : 0), Pen.Fit(Type.Bold, who == "" ? "Free" : who, 560, 60), who == "" ? c : Cream); if (who != "") p.T(Type.Text, what, x + 160, y + h / 2 + 48, 42, c); }
    }
}
