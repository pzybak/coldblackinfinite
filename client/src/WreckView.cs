using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A derelict, from art/wrecks.py. Nothing in it is lit but the terminal's screen and whatever the visitor brings; outside, a beacon flashes on the hull.</summary>
public partial class WreckView : SiteView
{
    StructureDef D = null!; Node3D _door = null!, _rec = null!, _model = null!; Vector3 _shut; TermDraw _t = null!; OmniLight3D _beam = null!; MeshInstance3D _beacon = null!; float _o; readonly List<(Node3D n, Vector3 open, string box)> _lids = new(); readonly List<(Node3D n, Vector3 at, Vector3 axis, float speed)> _drift = new(); GpuParticles3D _arc = null!; Den? _den;
    public override void _Ready()
    {
        D = W.DefOf(Site); int kind = StructureDef.WreckKind(Site.Id); _model = Models.Make("wreck" + kind, this); _door = Models.Part(_model, "vault"); _shut = _door.Position; _rec = Models.Part(_model, "recorder");
        foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.Container))
        {   // a low box has a lid, hinged at the back; a tall one has a door, hinged at its near side
            bool tall = f.Box.Size.Y >= 1.19; var face = f.Face.V(); const float a = 1.5f; _lids.Add((Models.Part(_model, f.Id), tall ? new(0, face.X * a, 0) : Mathf.Abs(face.X) > 0.5f ? new(0, 0, face.X * 1.2f) : new(-face.Z * 1.2f, 0, 0), f.Id));
        }
        if (World.IsGround(Site.Id)) CrashSite.Strew(this, W, Site, D);
        Salvage(); _den = Den.Make(this, W, Site); var r = new Rng(Site.Seed); for (int i = 0; _model.FindChild("drift" + i, true, false) is Node3D n; i++) if (World.IsGround(Site.Id)) n.Visible = false; /* down on the ground nothing drifts */ else _drift.Add((n, n.Position, new Vector3((float)r.Range(-1, 1), (float)r.Range(-1, 1), (float)r.Range(-1, 1.01)).Normalized(), (float)r.Range(0.02, 0.09)));
        var name = Art.Bake("wk" + Site.Name, 1600, 260, p => { var n = Site.Name.Replace("Derelict: ", "").Split(", ")[0].ToUpper();   /* her own name on her hull, not the system she lies in */ var f = kind == 1 ? Type.Serif : Type.Stencil; p.T(f, n, 800, 200, Pen.Fit(f, n, 1560, 200), new(kind switch { 1 => "c9a45c", 2 => "2c2420", _ => "2a2118" }), 0, kind == 1 ? 10 : 0); });
        foreach (var (x, y, z, w) in kind switch { 1 => new[] { (5.45f, 5.1f, -9.5f, 7f), (-5.45f, 5.1f, -9.5f, 7f) }, 2 => new[] { (3.44f, 2.5f, -11.5f, 6f), (-3.44f, 2.5f, -11.5f, 6f) }, _ => new[] { (5.05f, 1.9f, -3.2f, 4.6f), (-5.05f, 1.9f, -3.2f, 4.6f) } }) Art.Put(_model, name, new(x, y, z), x > 0 ? Mathf.Pi / 2 : -Mathf.Pi / 2, w, w * 0.1625f, 0.8f);
        // the terminal, still running off something
        var t = D.Fix("term0").Box; var at = new Vector3((float)t.Center.X, (float)t.Min.Y + 1.16f, (float)t.Min.Z + 0.475f); (_, _t, _) = TermDraw.Make(this, at, Vector3.Back, 1.1f, 0.62f, 0, W.WreckAt(Site.Id)!.Computer.Term, false); _t.Pal = (Color[])_t.Pal.Clone(); _t.Pal[0] = new("ffb347"); Light(at + new Vector3(0, 0.1f, 0.6f), "ffb347", 0.8f, 4.5f);
        var (sp, _) = kind switch { 1 => (new Vector3(-0.8f, 3.2f, 4.6f), new Vector3(0, 5f, -7)), 2 => (new Vector3(0.5f, 2.1f, 4.4f), new Vector3(0, 2.3f, -9.4f)), _ => (new Vector3(-0.6f, 2.35f, -2), new Vector3(-3.4f, 3.5f, 5)) };
        var env = D.Envelope; var top = new Vector3((float)env.Center.X, (float)env.Max.Y + 0.15f, (float)env.Center.Z); _beacon = new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.14f, Height = 0.28f }, Position = top, MaterialOverride = Mats.Glow("ff5a2a", 8), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(_beacon); _beam = Light(top + new Vector3(0, 0.4f, 0), "ff5a2a", 0, 30);   /* the only light outside: a distress beacon on the hull, flashing */
        _arc = new GpuParticles3D { Amount = 26, Lifetime = 1.4f, OneShot = true, Explosiveness = 0.8f, Emitting = false, Position = sp, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, TransformAlign = GpuParticles3D.TransformAlignEnum.YToVelocity, VisibilityAabb = new(new(-4, -4, -4), new(8, 8, 8)), ProcessMaterial = new ParticleProcessMaterial { Direction = Vector3.Down, Spread = 80, InitialVelocityMin = 0.4f, InitialVelocityMax = 2.4f, Gravity = Vector3.Zero, DampingMin = 0.6f, DampingMax = 1.2f, ScaleMin = 0.4f, ScaleMax = 1.2f }, DrawPass1 = new BoxMesh { Size = new(0.008f, 0.035f, 0.008f), Material = Mats.Glow("cfe6ff", 6) } }; AddChild(_arc);
        foreach (var q in D.Rooms) AddChild(new ReflectionProbe { Position = q.Box.Center.V(), Size = q.Box.Size.V() + Vector3.One * 0.25f, Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = new(kind == 1 ? "6a7480" : "5f6468"), AmbientColorEnergy = 0.22f, MaxDistance = 30 });
        // dust that hangs where it was shaken loose
        var e = D.Envelope; var dust = new GpuParticles3D { Amount = 260, Lifetime = 40, Preprocess = 40, Position = e.Center.V(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, VisibilityAabb = new(-e.Size.V() / 2, e.Size.V()), ProcessMaterial = new ParticleProcessMaterial { EmissionShape = ParticleProcessMaterial.EmissionShapeEnum.Box, EmissionBoxExtents = e.Size.V() / 2, Gravity = Vector3.Zero, Spread = 180, InitialVelocityMin = 0.004f, InitialVelocityMax = 0.03f, ScaleMin = 0.5f, ScaleMax = 2 }, DrawPass1 = new BoxMesh { Size = new(0.006f, 0.006f, 0.006f), Material = new StandardMaterial3D { AlbedoColor = new("b8aa98"), Roughness = 1 } } }; AddChild(dust);
    }
    OmniLight3D Light(Vector3 at, string c, float e, float r) { var l = new OmniLight3D { Position = at, LightColor = new(c), LightEnergy = e, OmniRange = r, OmniAttenuation = 1.3f }; AddChild(l); return l; }
    public override void Sync(World w, float dt, Player p)
    {
        Cutting(w, dt, p); _den?.Sync(w, dt, p); T += dt; var k = w.WreckAt(Site.Id)!; _o = Mathf.MoveToward(_o, k.VaultOpen ? 1 : 0, dt); _door.Position = _shut + D.Slide.V() * Mathf.SmoothStep(0, 1, _o); _rec.Visible = !k.RecorderTaken; _t.Poll();
        float s = Mathf.PosMod(T, 5.3f); if (s < 0.1f && !_arc.Emitting) _arc.Restart(); bool on = Mathf.PosMod(T, 2) < 0.18f; _beacon.Visible = on; _beam.LightEnergy = on ? 3 : 0;   /* inside, only the terminal's screen gives light: the rest is the visitor's lamp */
        foreach (var (n, open, box) in _lids) { var to = k.Loot.GetValueOrDefault(box) is not { Count: > 0 } ? open : Vector3.Zero; n.Rotation = n.Rotation.MoveToward(to, dt * 2); }
        foreach (var (n, at, axis, v) in _drift) { n.Basis = new Basis(axis, T * v * 3); n.Position = at + new Vector3(Mathf.Sin(T * v + at.X * 9), Mathf.Sin(T * v * 0.8f + at.Y * 7), Mathf.Sin(T * v * 0.9f + at.Z * 5)) * 0.18f; }
    }
}
