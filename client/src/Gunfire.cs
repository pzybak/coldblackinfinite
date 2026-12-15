using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What a shot looks like to everybody near it: the flash at the gun, and sparks, dust or blood where the round stops. Nothing lasts longer than half a second, and all of it stops while the game is paused.</summary>
public static class Gunfire
{
    static StandardMaterial3D? _spark, _dust, _blood, _flare, _smoke; static ImageTexture? _hole;
    static ImageTexture? _dot; static ImageTexture Dot() { const int N = 16; var im = Image.CreateEmpty(N, N, false, Image.Format.Rgba8); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).Length() / (N / 2); im.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp(1 - r * r, 0, 1))); } return ImageTexture.CreateFromImage(im); }
    static StandardMaterial3D Mat(Color c, bool glow) => new() { AlbedoTexture = _dot ??= Dot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoColor = c, BlendMode = glow ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix };
    /// <summary>One shot, in the axes of the place it happened. kind: 0 nothing hit, 1 a wall, 2 a body, 3 the outer hull.</summary>
    public static void Show(Node3D at, Vector3 from, Vector3 to, int kind, bool mine, Vector3 eye)
    {
        var dir = (to - from).Normalized(); var t = at.GetTree();
        if (!mine) { Flash(at, from + dir * 0.55f); var fl = new MeshInstance3D { Mesh = new QuadMesh { Size = new(0.22f, 0.22f), Material = _flare ??= new StandardMaterial3D { AlbedoTexture = _dot ??= Dot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new(1, 0.8f, 0.5f) } }, Position = from + dir * 0.62f, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; at.AddChild(fl); Later(t, fl, 0.035); }
        if (kind == 0) return; var back = to - dir * 0.07f;
        if (kind is 1 or 3)
        {
            var s = Burst(back, -dir, 14, 0.25f, 2.5f, 6, new QuadMesh { Size = new(0.012f, 0.012f), Material = _spark ??= Mat(new("ffd9a0"), true) }, 45); s.Gravity = new(0, -3, 0); at.AddChild(s); Later(t, s, 0.5);
            var d = Burst(back, -dir, 6, 0.45f, 0.3f, 0.9f, new QuadMesh { Size = new(0.07f, 0.07f), Material = _dust ??= Mat(new(0.55f, 0.5f, 0.45f, 0.35f), false) }, 35); d.ColorRamp = Fade(new(1, 1, 1, 0.6f), new(1, 1, 1, 0)); at.AddChild(d); Later(t, d, 0.6);
            // the hole stays a while: a decal, so it lies on whatever the wall really is, padding and all
            var h = new Decal { Size = new(0.024f, 0.16f, 0.024f), TextureAlbedo = _hole ??= Hole(), CullMask = ~(1u << 10), NormalFade = 0.3f }; at.AddChild(h); var side = Mathf.Abs(dir.Y) > 0.9f ? Vector3.Right : Vector3.Up; var y = -dir; var x = side.Cross(y).Normalized(); h.Transform = new Transform3D(new Basis(x, y, x.Cross(y)).Rotated(y, GD.Randf() * 6.28f), to - dir * 0.02f); Later(t, h, 90);
            var g = new OmniLight3D { Position = back, LightColor = new("ffb060"), LightEnergy = 0.8f, OmniRange = 1.2f }; at.AddChild(g); Later(t, g, 0.05);
        }
        else if (to.DistanceTo(eye) > 0.8f) /* not across your own eyes */ { var b = Burst(back, -dir, 10, 0.35f, 0.4f, 1.6f, new QuadMesh { Size = new(0.02f, 0.02f), Material = _blood ??= Mat(new("5a0d08"), false) }, 30); b.ColorRamp = Fade(new(1, 1, 1, 0.9f), new(1, 1, 1, 0)); at.AddChild(b); Later(t, b, 0.5); }
    }
    static CpuParticles3D Burst(Vector3 at, Vector3 dir, int n, float life, float v0, float v1, Mesh m, float spread) => new() { Position = at, Amount = n, Lifetime = life, OneShot = true, Explosiveness = 1, Emitting = true, Direction = dir, Spread = spread, InitialVelocityMin = v0, InitialVelocityMax = v1, Gravity = Vector3.Zero, Mesh = m, LocalCoords = false };
    /// <summary>A dark hole with a scorched ring and a bright rim of bare metal.</summary>
    static ImageTexture Hole() { const int N = 32; var im = Image.CreateEmpty(N, N, false, Image.Format.Rgba8); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).Length() / (N / 2); var c = r < 0.28f ? new Color(0.02f, 0.02f, 0.02f, 1) : r < 0.38f ? new Color(0.55f, 0.5f, 0.45f, 1) : new Color(0.08f, 0.07f, 0.06f, Mathf.Clamp((1 - r) * 1.4f, 0, 0.8f)); im.SetPixel(x, y, c); } return ImageTexture.CreateFromImage(im); }
    static Gradient Fade(Color a, Color b) { var g = new Gradient(); g.SetColor(0, a); g.SetColor(1, b); return g; }
    /// <summary>Frees a node after a while of game time, so it waits while the game is paused.</summary>
    static void Later(SceneTree t, Node n, double sec) => t.CreateTimer(sec, false, false, false).Timeout += () => { if (GodotObject.IsInstanceValid(n)) n.QueueFree(); };
    /// <summary>The light of somebody else's shot: bright, warm, casting shadows, gone in seven hundredths of a second.</summary>
    static void Flash(Node3D at, Vector3 p)
    {
        var l = new OmniLight3D { Position = p, LightColor = new(1, 0.74f, 0.45f), LightEnergy = 9, OmniRange = 11, OmniAttenuation = 1.4f, ShadowEnabled = true }; at.AddChild(l);
        var tw = l.CreateTween(); tw.SetProcessMode(Tween.TweenProcessMode.Idle); tw.TweenProperty(l, "light_energy", 0f, 0.07).SetTrans(Tween.TransitionType.Quad).SetEase(Tween.EaseType.Out); tw.TweenCallback(Callable.From(l.QueueFree));
    }
    /// <summary>A little smoke from a muzzle, in air: it drifts forward and up and thins out within a second.</summary>
    public static void Smoke(Node3D world, Vector3 at, Vector3 dir)
    {
        var s = Burst(at, dir, 7, 0.9f, 0.15f, 0.5f, new QuadMesh { Size = new(0.05f, 0.05f), Material = _smoke ??= Mat(new(0.78f, 0.76f, 0.72f, 0.22f), false) }, 18); s.ColorRamp = Fade(new(1, 1, 1, 0.5f), new(1, 1, 1, 0)); s.ScaleAmountMin = 1; s.ScaleAmountMax = 1.6f; var c = new Curve(); c.AddPoint(new(0, 0.6f)); c.AddPoint(new(1, 2.2f)); s.ScaleAmountCurve = c; s.Gravity = new(0, 0.08f, 0); s.DampingMin = 0.3f; s.DampingMax = 0.5f; world.AddChild(s); Later(world.GetTree(), s, 1.1);
    }
    /// <summary>How close a round passed to a point, for the crack of a near miss.</summary>
    public static float Past(Vector3 from, Vector3 to, Vector3 p) { var d = to - from; float l = d.Length(); if (l < 1e-4f) return (p - from).Length(); float k = Mathf.Clamp((p - from).Dot(d) / (l * l), 0, 1); return (p - (from + d * k)).Length(); }
}
