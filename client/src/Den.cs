using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What the people living in a wreck built to keep their air: a soft airlock in one doorway, steel plate welded over the broken windows, and work lamps strung from the ceiling. Only squatted wrecks have one. Once the airlock is cut its sheets hang in rags.</summary>
public partial class Den : Node3D
{
    StructureDef D = null!; string _site = ""; Vector3 _c, _n, _w; float _h, _depth = 1.1f; readonly List<(Node3D pivot, Vector3 plane, float sign)> _leaves = new(); readonly List<MeshInstance3D> _rags = new(); Node3D _sheets = null!, _torn = null!; float _t;
    static StandardMaterial3D? _film, _tape, _tube, _plate, _bead, _lampGlow;
    static StandardMaterial3D Film() => _film ??= new() { AlbedoColor = new(0.55f, 0.6f, 0.62f, 0.1f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, CullMode = BaseMaterial3D.CullModeEnum.Disabled, Roughness = 0.12f, Metallic = 0, MetallicSpecular = 0.9f };
    static StandardMaterial3D Tape() => _tape ??= new() { AlbedoColor = new(0.62f, 0.6f, 0.55f), Roughness = 0.8f };
    static StandardMaterial3D Tube() => _tube ??= new() { AlbedoColor = new(0.7f, 0.71f, 0.72f), Metallic = 0.85f, Roughness = 0.35f };
    static StandardMaterial3D Plate() => _plate ??= new() { AlbedoColor = new(0.46f, 0.45f, 0.42f), Metallic = 0.7f, Roughness = 0.55f };
    static StandardMaterial3D Bead() => _bead ??= new() { AlbedoColor = new(0.2f, 0.17f, 0.15f), Metallic = 0.6f, Roughness = 0.8f };

    public static Den? Make(Node3D parent, World w, SiteDef site)
    {
        if (!w.HasDen(site.Id)) return null; var d = new Den { D = w.DefOf(site), _site = site.Id, Name = "den" }; parent.AddChild(d); d.Build(); return d;
    }
    void Box_(Node3D at, Vector3 c, Vector3 size, Material m, Vector3? rot = null) { var mi = new MeshInstance3D { Mesh = new BoxMesh { Size = size, Material = m }, Position = c }; if (rot is { } r) mi.Rotation = r; at.AddChild(mi); }
    void Build()
    {
        var door = D.Doors[D.Seal].Box; var inner = D.Rooms[D.Den[0]].Box.Center.V(); _c = door.Center.V(); var sz = door.Size.V(); _h = sz.Y;
        // which way through the doorway is into the sealed rooms, and which way is across it
        _n = sz.X < sz.Z ? new Vector3(Mathf.Sign(inner.X - _c.X), 0, 0) : new Vector3(0, 0, Mathf.Sign(inner.Z - _c.Z)); _w = new Vector3(Mathf.Abs(_n.Z), 0, Mathf.Abs(_n.X)); float wide = sz.Dot(_w);
        _sheets = new Node3D(); AddChild(_sheets); _torn = new Node3D { Visible = false }; AddChild(_torn);
        // a box of film a pace deep on the inside of the doorway, on a frame of scaffold tube
        var floor = _c - new Vector3(0, _h / 2, 0); float hw = wide / 2 + 0.05f;
        foreach (float k in new[] { 0.02f, _depth }) foreach (float s in new[] { -1f, 1f }) Box_(_sheets, floor + _n * k + _w * s * hw + Vector3.Up * _h / 2, new Vector3(0.035f, _h, 0.035f), Tube());
        foreach (float k in new[] { 0.02f, _depth }) Box_(_sheets, floor + _n * k + Vector3.Up * _h, (_w * (wide + 0.14f)) + new Vector3(0, 0.035f, 0) + _n * 0.035f, Tube());
        foreach (float s in new[] { -1f, 1f }) Box_(_sheets, floor + _n * _depth / 2 + _w * s * hw + Vector3.Up * _h, _n * _depth + new Vector3(0, 0.035f, 0) + _w * 0.035f, Tube());
        foreach (float s in new[] { -1f, 1f }) Sheet(_sheets, floor + _n * _depth / 2 + _w * s * hw + Vector3.Up * _h / 2, _n * _depth + Vector3.Up * _h, _w);
        Sheet(_sheets, floor + _n * _depth / 2 + Vector3.Up * (_h + 0.01f), _n * _depth + _w * wide * 1.06f, Vector3.Up);
        // each end is two flaps that meet at a taped zip; they swing aside for whoever pushes through
        foreach (float k in new[] { 0.04f, _depth - 0.02f }) foreach (float s in new[] { -1f, 1f })
        {
            var pivot = new Node3D { Position = floor + _n * k + _w * s * hw }; _sheets.AddChild(pivot); var flap = _w * -s * (hw - 0.005f) / 2;
            Sheet(pivot, flap + Vector3.Up * _h / 2, _w * (hw - 0.01f) + Vector3.Up * (_h - 0.02f), _n); Box_(pivot, _w * -s * (hw - 0.02f) + Vector3.Up * _h / 2, new Vector3(0.012f, _h - 0.05f, 0.012f) + _w * 0.012f, Tape());
            _leaves.Add((pivot, floor + _n * k, s));
        }
        // what is left once the film is cut: rags along the top of the frame
        var r = new Rng(Rng.Hash(7, _site)); for (int i = 0; i < 9; i++) { float x = (float)r.Range(-hw + 0.05, hw - 0.05), len = (float)r.Range(0.25, 0.9); var m = new MeshInstance3D { Mesh = new QuadMesh { Size = new(0.08f + (float)r.Range(0, 0.12), len), Material = Film() }, Position = floor + _n * (i % 2 == 0 ? 0.04f : _depth) + _w * x + Vector3.Up * (_h - len / 2) }; m.Basis = Basis.LookingAt(_n, Vector3.Up); _torn.AddChild(m); _rags.Add(m); }
        // plate over the broken windows: three sheets of salvage, lapped and welded round
        foreach (var p in D.Patches)
        {
            var b = p; var c = b.Center.V(); var s = b.Size.V(); var face = s.X < s.Z ? Vector3.Right : s.Y < s.X && s.Y < s.Z ? Vector3.Up : Vector3.Back; var along = face == Vector3.Right ? Vector3.Back : Vector3.Right; float len = s.Dot(along) + 0.16f, tall = (face == Vector3.Up ? s.Dot(Vector3.Back) : s.Y) + 0.14f;
            var up = face == Vector3.Up ? Vector3.Back : Vector3.Up; float each = len / 3 + 0.06f;
            for (int i = 0; i < 3; i++) { var at = c + along * (-len / 2 + each / 2 + i * (len - each) / 2) + face * (0.006f * (i % 2)); Box_(this, at, along * each + up * (tall - 0.04f * (i % 2)) + face * 0.012f, Plate()); }
            foreach (float e in new[] { -1f, 1f }) { Box_(this, c + up * e * tall / 2, along * len + up * 0.025f + face * 0.03f, Bead()); Box_(this, c + along * e * len / 2, up * tall + along * 0.025f + face * 0.03f, Bead()); }
            for (int i = 1; i < 3; i++) Box_(this, c + along * (-len / 2 + i * (len - each) / 2 + (i == 1 ? each / 2 : -each / 2 + each)), up * tall + along * 0.02f + face * 0.028f, Bead());
        }
        // work lamps on cable, one to a room they live in
        foreach (int room in D.Den)
        {
            if (room == D.Doors[2].B) continue; var q = D.Rooms[room].Box; var top = new Vector3((float)q.Center.X, (float)q.Max.Y - 0.35f, (float)q.Center.Z);
            Box_(this, top + new Vector3(0, 0.17f, 0), new Vector3(0.008f, 0.34f, 0.008f), Bead()); var lamp = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.035f, BottomRadius = 0.035f, Height = 0.22f, Material = _lampGlow ??= new StandardMaterial3D { AlbedoColor = new(1, 0.86f, 0.62f), EmissionEnabled = true, Emission = new(1, 0.78f, 0.5f), EmissionEnergyMultiplier = 3 } }, Position = top - new Vector3(0, 0.1f, 0) }; AddChild(lamp);
            AddChild(new OmniLight3D { Position = top - new Vector3(0, 0.25f, 0), LightColor = new(1, 0.8f, 0.58f), LightEnergy = 1.1f, OmniRange = Mathf.Max(3.5f, (float)q.Size.Length * 0.6f), OmniAttenuation = 1.4f, ShadowEnabled = true });
        }
    }
    void Sheet(Node3D at, Vector3 c, Vector3 size, Vector3 normal)
    {
        var a = Mathf.Abs(normal.X) > 0.5f ? new Vector2(size.Z, size.Y) : Mathf.Abs(normal.Y) > 0.5f ? new Vector2(size.X, size.Z) : new Vector2(size.X, size.Y);
        var m = new MeshInstance3D { Mesh = new QuadMesh { Size = a, Material = Film() }, Position = c, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; m.Basis = Mathf.Abs(normal.Y) > 0.5f ? Basis.LookingAt(Vector3.Up, Vector3.Back) : Basis.LookingAt(normal, Vector3.Up); at.AddChild(m);
    }
    public void Sync(World w, float dt, Player me)
    {
        _t += dt; bool cut = w.WreckAt(_site) is { VentedAt: > 0 }; _sheets.Visible = !cut; _torn.Visible = cut;
        if (cut) { float gust = (float)w.DenAir(_site); for (int i = 0; i < _rags.Count; i++) _rags[i].Rotation = new Vector3(0, 0, Mathf.Sin(_t * (3 + i) + i) * (0.08f + gust * 0.9f)); return; }
        // the flaps nearest somebody swing out of their way
        var bodies = new List<Vector3> { me.Pos.V() + Vector3.Up * 0.9f }; foreach (var r in w.Raiders) if (r.Site == _site && !r.B.Dead) bodies.Add(r.B.Pos.V() + Vector3.Up * 0.9f); if (me.Frame != _site) bodies.Clear();
        foreach (var (pivot, plane, s) in _leaves)
        {
            float push = 0; foreach (var b in bodies) { var rel = b - plane; float across = Mathf.Abs(rel.Dot(_w)), along = rel.Dot(_n); if (across < 0.9f && Mathf.Abs(along) < 0.75f) push = Mathf.Max(push, 1 - Mathf.Abs(along) / 0.75f); }
            float to = push * 1.25f * s * (pivot.Position.Dot(_n) > _c.Dot(_n) + 0.5f ? 1 : -1); var yaw = (_n.X != 0 ? 1 : -1) * to; pivot.Rotation = pivot.Rotation.Lerp(new Vector3(0, yaw, 0), Mathf.Min(1, dt * 9));
        }
    }
}
