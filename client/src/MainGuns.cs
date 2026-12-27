using System.Globalization; using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Ship fights as the client sees them, drawn from the server's events (sim/Guns.cs): muzzle flashes, tracers and laser pulses, rockets with their flame, sparks where a round strikes the plating, the shield lighting up round a hit, point defence, and a ship going up.
/// Everything is drawn in the axes of the ship it belongs to, so it moves with her. Nothing is heard through vacuum: aboard, the guns and the hits come through the frame.</summary>
public partial class Main
{
    sealed class Bolt { public Node3D N = null!; public ShipView From = null!; public Vector3 At, Dir; public float T, Life, Speed, Acc, Burn; public int Shot; public StandardMaterial3D? Fade; public float Glow; }
    readonly List<Bolt> _bolts = new(); readonly Dictionary<string, (MeshInstance3D m, ShaderMaterial s)> _shields = new(); readonly Dictionary<string, float> _shieldAge = new();
    static StandardMaterial3D? _flashM, _tracerM, _flameM, _sparkM, _smokeM, _fireM, _rocketM; static ImageTexture? _blob;
    static ImageTexture Blob() { const int N = 32; var im = Image.CreateEmpty(N, N, false, Image.Format.Rgba8); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).Length() / (N / 2); im.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp(1 - r, 0, 1) * Mathf.Clamp(1 - r, 0, 1))); } return ImageTexture.CreateFromImage(im); }
    static StandardMaterial3D Add(Color c, bool bill = true) => new() { AlbedoTexture = bill ? _blob ??= Blob() : null, AlbedoColor = c, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = bill ? BaseMaterial3D.BillboardModeEnum.Particles : BaseMaterial3D.BillboardModeEnum.Disabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = bill, NoDepthTest = false };
    static float Fl(string[] f, int i) => i < f.Length && float.TryParse(f[i], NumberStyles.Float, CultureInfo.InvariantCulture, out var v) ? v : 0;
    bool AboardOf(string ship) => W!.RoomOf(P).ship?.Id == ship || P.Frame == ship;

    /// <summary>A gun, rocket, hit, point-defence, dry or loss event: drawn, and heard aboard. False for anything else, and for the loss of one's own ship, which is shaken and heard as it always was.</summary>
    bool Combat(GameEvent e)
    {
        switch (e.Kind)
        {
            case "gun": case "rocket": Fired(e); return true; case "hit": StruckFx(e); return true; case "pd": Defended(e); return true;
            case "dry": if (AboardOf(e.Who)) Snd.Play("dry", 0.7f, 0.55f); return true;
            case "boom": if (AboardOf(e.Who)) return false; if (FellOutside(e.Who)) return true; if (_ships.TryGetValue(e.Who, out var v) && IsInstanceValid(v)) Explode(v); return true;
        }
        return false;
    }
    void Fired(GameEvent e)
    {
        if (!_ships.TryGetValue(e.Who, out var v) || !IsInstanceValid(v)) return; var f = e.Text.Split(' '); var ms = Weaponry.MountsOf(v.S.Model); int i = (int)e.V; if (i < 0 || i >= ms.Length) return;
        var dir = new Vector3(Fl(f, 0), Fl(f, 1), Fl(f, 2)).Normalized(); float len = Fl(f, 3), speed = Fl(f, 4); int shot = (int)Fl(f, 5); var at = ms[i].Pos.V() + dir * Muzzle(i < v.S.Guns.Length ? v.S.Guns[i] : "") + ms[i].Up.V() * (ms[i].Size == "M" ? 0.55f : -0.22f); bool rocket = e.Kind == "rocket", laser = !rocket && speed <= 0, aboard = AboardOf(e.Who);
        var fl = new OmniLight3D { Position = at, LightColor = laser ? new("9fd8ff") : new("ffb35a"), LightEnergy = laser ? 3 : 6, OmniRange = laser ? 6 : 9 }; v.AddChild(fl); Gone(fl, 0.05f);
        var flash = new MeshInstance3D { Mesh = new QuadMesh { Size = new(laser ? 0.5f : 1.1f, laser ? 0.5f : 1.1f), Material = Add(laser ? new("9fd8ff") : new("ffc27a")) }, Position = at, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; v.AddChild(flash); Gone(flash, 0.04f);
        if (laser)
        {
            var m = new StandardMaterial3D { AlbedoColor = new(0.55f, 0.8f, 1, 1), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
            var beam = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.07f, Height = len, RadialSegments = 6, Rings = 1, Material = m }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; beam.Transform = new Transform3D(Along(dir), at + dir * len / 2); v.AddChild(beam);
            _bolts.Add(new Bolt { N = beam, From = v, Life = 0.14f, Fade = m, Glow = 1 }); if (aboard) Snd.At(v, ms[i].Pos.V(), "laser", 0.7f, 1, true); return;
        }
        Node3D n;
        if (rocket)
        {
            n = new Node3D(); var k = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.07f, BottomRadius = 0.09f, Height = 1.1f, RadialSegments = 8, Material = _rocketM ??= new StandardMaterial3D { AlbedoColor = new("3a3d40"), Metallic = 0.6f, Roughness = 0.5f } } }; k.Rotation = new(Mathf.Pi / 2, 0, 0); n.AddChild(k);
            n.AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(1.4f, 1.4f), Material = _flameM ??= Add(new("ffb04a")) }, Position = new(0, 0, 0.9f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); n.AddChild(new OmniLight3D { LightColor = new("ff9a3a"), LightEnergy = 4, OmniRange = 14, Position = new(0, 0, 1.1f) });
            n.AddChild(new CpuParticles3D { Amount = 60, Lifetime = 1.6f, LocalCoords = false, Position = new(0, 0, 0.9f), Direction = Vector3.Back, Spread = 6, InitialVelocityMin = 2, InitialVelocityMax = 4, Gravity = Vector3.Zero, ScaleAmountMin = 0.8f, ScaleAmountMax = 1.6f, Mesh = new QuadMesh { Size = new(0.6f, 0.6f), Material = _smokeM ??= new StandardMaterial3D { AlbedoTexture = _blob ??= Blob(), AlbedoColor = new(0.7f, 0.68f, 0.65f, 0.25f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true } }, ColorRamp = Ramp(new(1, 1, 1, 0.8f), new(1, 1, 1, 0)) });
            if (aboard) Snd.At(v, ms[i].Pos.V(), "rocket", 0.9f, 1, true);
        }
        else
        {
            n = new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.22f, 0.22f, 14), Material = _tracerM ??= new StandardMaterial3D { AlbedoColor = new(1, 0.7f, 0.35f, 1), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add } }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
            if (aboard) { Snd.At(v, ms[i].Pos.V(), "cannon", 0.8f, 1, true); _shake = Mathf.Max(_shake, 0.05f); }
        }
        n.Transform = new Transform3D(Basis.LookingAt(dir, Mathf.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up), at); v.AddChild(n);
        _bolts.Add(new Bolt { N = n, From = v, At = at, Dir = dir, Speed = speed, Life = rocket ? (float)Weaponry.RocketLife : len / Math.Max(1, speed), Acc = rocket ? (float)Weaponry.RocketAcc : 0, Burn = rocket ? (float)Weaponry.RocketBurn : 0, Shot = shot });
    }
    static float Muzzle(string gun) => gun switch { "autocannon" => 2.45f, "pulselaser" => 1.32f, "rocketpod" => 0.8f, "turret" => 2.1f, "pointdef" => 1.05f, _ => 1.1f };
    static Basis Along(Vector3 d) { var up = d; var side = Mathf.Abs(d.Y) > 0.95f ? Vector3.Right : Vector3.Up; var x = side.Cross(up).Normalized(); return new Basis(x, up, x.Cross(up)); }
    static Gradient Ramp(Color a, Color b) { var g = new Gradient(); g.SetColor(0, a); g.SetColor(1, b); return g; }
    void Gone(Node n, float sec) => GetTree().CreateTimer(sec, false, false, false).Timeout += () => { if (IsInstanceValid(n)) n.QueueFree(); };
    void Drop(int shot) { if (shot <= 0) return; foreach (var b in _bolts) if (b.Shot == shot) b.Life = 0; }

    /// <summary>Where a round or rocket struck: the shield lights up round the point, or sparks and a flash come off the plating. Aboard the ship struck, it is heard and felt through the frame.</summary>
    void StruckFx(GameEvent e)
    {
        var f = e.Text.Split(' '); if (f.Length < 6) return; Drop((int)Fl(f, 5)); if (f.Length > 6 && f[6] == Me && e.Who != W!.RoomOf(P).ship?.Id) Hud.Struck(f[3] == "shield" ? 0 : 1, f[3] == "shield"); if (!_ships.TryGetValue(e.Who, out var v) || !IsInstanceValid(v)) return; var at = new Vector3(Fl(f, 0), Fl(f, 1), Fl(f, 2)); string where = f[3], kind = f[4]; bool aboard = AboardOf(e.Who), big = kind == "rocket";
        if (where is "shield" or "broke") Shimmer(v, at, where == "broke" ? 1.6f : big ? 1.3f : 0.8f);
        if (where is "hull" or "broke")
        {
            var c = v.S.Def.Rooms.Count > 0 ? (World.Bubble(v.S.H).c).V() : Vector3.Zero; var n = (at - c).Normalized();
            v.AddChild(Burst(at + n * 0.2f, n, big ? 60 : 22, big ? 0.9f : 0.6f, big ? 6 : 3, big ? 18 : 10, new QuadMesh { Size = new(0.14f, 0.14f), Material = _sparkM ??= Add(new("ffd49a")) }, 50)); var fq = new MeshInstance3D { Mesh = new QuadMesh { Size = new(big ? 9 : 2.6f, big ? 9 : 2.6f), Material = _flashM ??= Add(new("ffc890")) }, Position = at + n * 0.4f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; v.AddChild(fq); Gone(fq, big ? 0.12f : 0.05f); var lt = new OmniLight3D { Position = at + n * 0.6f, LightColor = new("ffb060"), LightEnergy = big ? 14 : 4, OmniRange = big ? 24 : 7 }; v.AddChild(lt); Gone(lt, big ? 0.18f : 0.06f);
            if (big) { var fb = Burst(at + n * 0.5f, n, 26, 1.2f, 2, 6, new QuadMesh { Size = new(1.6f, 1.6f), Material = _fireM ??= Add(new("ff8a3a")) }, 70); fb.ColorRamp = Ramp(new(1, 0.9f, 0.6f, 1), new(0.3f, 0.05f, 0, 0)); v.AddChild(fb); }
        }
        if (!aboard) return; bool hull = where != "shield";
        if (hull && W.RoomOf(P).ship?.Id == e.Who) { var c = World.Bubble(v.S.H).c.V(); var n = (at - c).Normalized(); var ins = at - n * 0.45f; if (P.Frame == e.Who && (P.Pos.V() - ins).Length() < 14)   /* a round through the plating near you: sparks off the inside of the wall, the lights jumping */
            { v.AddChild(Burst(ins, -n, big ? 50 : 16, 0.7f, 2, big ? 9 : 5, new QuadMesh { Size = new(0.05f, 0.05f), Material = _sparkM ??= Add(new("ffd49a")) }, 40)); var il = new OmniLight3D { Position = ins - n * 0.3f, LightColor = new("ffc070"), LightEnergy = big ? 6 : 2.5f, OmniRange = big ? 7 : 4 }; v.AddChild(il); Gone(il, 0.07f); } } float k = Mathf.Clamp((float)e.V / 20, 0.2f, 1);
        Snd.At(v, at, hull ? "hullhit" : "shieldhit", hull ? 0.6f + 0.4f * k : 0.5f, big ? 0.75f : 1, true); if (hull) { _shake = Mathf.Max(_shake, big ? 0.8f : 0.18f + 0.2f * k); Pad.Jolt(big ? 0.7f : 0.25f, 0.6f, big ? 0.4f : 0.15f); } else _shake = Mathf.Max(_shake, 0.06f);
    }
    /// <summary>The shield bubble lights up round a point struck, for a moment.</summary>
    void Shimmer(ShipView v, Vector3 at, float strength)
    {
        var (c, ex) = World.Bubble(v.S.H); var e = ex.V();
        if (!_shields.TryGetValue(v.S.Id, out var sh) || !IsInstanceValid(sh.m)) { var s = new ShaderMaterial { Shader = Mats.Sh("shield") }; var m = new MeshInstance3D { Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 48, Rings = 24, Material = s }, Position = c.V(), Scale = e, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; v.AddChild(m); _shields[v.S.Id] = sh = (m, s); }
        var u = (at - c.V()) / e; sh.s.SetShaderParameter("hit", u.Normalized()); sh.s.SetShaderParameter("strength", AboardOf(v.S.Id) ? strength * 0.3f : strength);   /* from inside, one's own shield is a glimmer, not a wall */ sh.s.SetShaderParameter("age", 0f); sh.m.Visible = true; _shieldAge[v.S.Id] = 0;
    }
    /// <summary>Point defence: a short burst towards the rocket, and the rocket gone in a flash if it was stopped.</summary>
    void Defended(GameEvent e)
    {
        if (!_ships.TryGetValue(e.Who, out var v) || !IsInstanceValid(v)) return; var f = e.Text.Split(' '); var ms = Weaponry.MountsOf(v.S.Model); int i = (int)e.V; if (i < 0 || i >= ms.Length || f.Length < 5) return;
        var to = new Vector3(Fl(f, 0), Fl(f, 1), Fl(f, 2)); var from = ms[i].Pos.V(); var d = to - from; float len = d.Length(); if (len < 1) return; var dir = d / len;
        var m = new StandardMaterial3D { AlbedoColor = new(1, 0.7f, 0.35f, 0.8f), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add };
        var line = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.03f, BottomRadius = 0.03f, Height = len, RadialSegments = 4, Rings = 1, Material = m }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; line.Transform = new Transform3D(Along(dir), from + d / 2); v.AddChild(line); _bolts.Add(new Bolt { N = line, From = v, Life = 0.1f, Fade = m, Glow = 0.8f });
        if (AboardOf(e.Who)) Snd.At(v, from, "cannon", 0.4f, 1.6f, true); if (Fl(f, 4) < 1) return; Drop((int)Fl(f, 3));
        var b = Burst(to, Vector3.Up, 30, 0.8f, 2, 8, new QuadMesh { Size = new(1.2f, 1.2f), Material = _fireM ??= Add(new("ff8a3a")) }, 180); b.ColorRamp = Ramp(new(1, 0.9f, 0.6f, 1), new(0.3f, 0.05f, 0, 0)); v.AddChild(b);
    }
    /// <summary>A ship going up: a flash seen for kilometres, a fireball and a spray of burning pieces, left where she was as the view of her goes.</summary>
    void Explode(ShipView v)
    {
        var at = v.GlobalTransform; var n = new Node3D(); _world.AddChild(n); n.GlobalTransform = at; var c = World.Bubble(v.S.H).c.V();
        var l = new OmniLight3D { Position = c, LightColor = new("ffb060"), LightEnergy = 40, OmniRange = 300 }; n.AddChild(l); var tw = l.CreateTween(); tw.TweenProperty(l, "light_energy", 0f, 1.2);
        var fb = Burst(c, Vector3.Up, 90, 2.4f, 4, 22, new QuadMesh { Size = new(5, 5), Material = _fireM ??= Add(new("ff8a3a")) }, 180); fb.ColorRamp = Ramp(new(1, 0.9f, 0.6f, 1), new(0.3f, 0.05f, 0, 0)); n.AddChild(fb);
        var bits = Burst(c, Vector3.Up, 140, 3.5f, 10, 45, new QuadMesh { Size = new(0.35f, 0.35f), Material = _sparkM ??= Add(new("ffd49a")) }, 180); n.AddChild(bits); var sm = Burst(c, Vector3.Up, 40, 5, 1, 5, new QuadMesh { Size = new(7, 7), Material = _smokeM ?? Add(new(0.3f, 0.3f, 0.3f, 0.3f)) }, 180); sm.ColorRamp = Ramp(new(1, 1, 1, 0.5f), new(1, 1, 1, 0)); n.AddChild(sm);
        Gone(n, 6);
    }
    static CpuParticles3D Burst(Vector3 at, Vector3 dir, int n, float life, float v0, float v1, Mesh m, float spread) => new() { Position = at, Amount = n, Lifetime = life, OneShot = true, Explosiveness = 0.95f, Emitting = true, Direction = dir, Spread = spread, InitialVelocityMin = v0, InitialVelocityMax = v1, Gravity = Vector3.Zero, Mesh = m, LocalCoords = true, ScaleAmountMin = 0.5f, ScaleAmountMax = 1.2f };

    /// <summary>Once a frame: rounds and rockets fly on, pulses fade, shields settle. Stands still while the game is paused.</summary>
    void Bolts(float dt)
    {
        var cam = GetViewport().GetCamera3D()?.GlobalPosition ?? Vector3.Zero;
        for (int i = _bolts.Count - 1; i >= 0; i--)
        {
            var b = _bolts[i]; b.T += dt; if (b.T >= b.Life || !IsInstanceValid(b.From) || !IsInstanceValid(b.N)) { if (IsInstanceValid(b.N)) b.N.QueueFree(); _bolts.RemoveAt(i); continue; }
            if (b.Fade != null) { b.Fade.AlbedoColor = new(b.Fade.AlbedoColor, b.Glow * (1 - b.T / b.Life)); continue; }
            float burn = Mathf.Min(b.T, b.Burn), s = b.Speed * b.T + 0.5f * b.Acc * burn * burn + b.Acc * b.Burn * Mathf.Max(0, b.T - b.Burn); b.N.Position = b.At + b.Dir * s;
            float far = b.N.GlobalPosition.DistanceTo(cam), k = Mathf.Max(1, far * 0.0016f / 0.22f); if (b.Acc == 0) b.N.Scale = new(k, k, Mathf.Max(1, far * 0.012f / 14));   /* a round's tracer is never thinner than a pixel or two, however far it is */
        }
        foreach (var id in _shieldAge.Keys.ToList()) { float a = _shieldAge[id] += dt; if (!_shields.TryGetValue(id, out var sh) || !IsInstanceValid(sh.m)) { _shieldAge.Remove(id); _shields.Remove(id); continue; } sh.s.SetShaderParameter("age", a); if (a > 1.6f) { sh.m.Visible = false; _shieldAge.Remove(id); } }
    }
}
