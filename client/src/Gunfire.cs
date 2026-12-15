using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What a shot looks like to everybody near it: the flash at the gun, and sparks, dust or blood where the round stops. Nothing lasts longer than half a second, and all of it stops while the game is paused.</summary>
public static class Gunfire
{
    static StandardMaterial3D? _spark, _dust, _blood; static ImageTexture? _hole;
    static ImageTexture? _dot; static ImageTexture Dot() { const int N = 16; var im = Image.CreateEmpty(N, N, false, Image.Format.Rgba8); for (int y = 0; y < N; y++) for (int x = 0; x < N; x++) { float r = new Vector2(x - N / 2 + 0.5f, y - N / 2 + 0.5f).Length() / (N / 2); im.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp(1 - r * r, 0, 1))); } return ImageTexture.CreateFromImage(im); }
    static StandardMaterial3D Mat(Color c, bool glow) => new() { AlbedoTexture = _dot ??= Dot(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, VertexColorUseAsAlbedo = true, AlbedoColor = c, BlendMode = glow ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix };
    /// <summary>One shot, in the axes of the place it happened. kind: 0 nothing hit, 1 a wall, 2 a body, 3 the outer hull.</summary>
    public static void Show(Node3D at, Vector3 from, Vector3 to, int kind, bool mine, Vector3 eye)
    {
        var dir = (to - from).Normalized(); var t = at.GetTree();
        if (!mine) { var l = new OmniLight3D { Position = from + dir * 0.55f, LightColor = new("ffc070"), LightEnergy = 3, OmniRange = 5 }; at.AddChild(l); Later(t, l, 0.06); }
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
    /// <summary>How close a round passed to a point, for the crack of a near miss.</summary>
    public static float Past(Vector3 from, Vector3 to, Vector3 p) { var d = to - from; float l = d.Length(); if (l < 1e-4f) return (p - from).Length(); float k = Mathf.Clamp((p - from).Dot(d) / (l * l), 0, 1); return (p - (from + d * k)).Length(); }
}
