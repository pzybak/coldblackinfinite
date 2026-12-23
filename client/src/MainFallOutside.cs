using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>
/// A ship lost to the Anchor as a watcher outside sees her: drawing only, the sim has already decided she is gone.
/// She falls away toward the shadow, quickly at first, then seems to slow and creep up to its edge without ever crossing it, as light climbing out of the well takes longer and longer.
/// That light reddens and dims together, over about the hole's rs/c (some 40 s for the Anchor) pressed into about 13 s: her own lit hull, detail and all, multiplied down toward deep red and then black.
/// Any blinking light on her blinks slower and slower until it stops. Near the edge her picture flattens along the rim, and a faint second picture shows on the far side of the ring.
/// She ends as a frozen red smudge pressed onto the shadow's edge, and then nothing.
/// </summary>
public partial class Main
{
    /// <summary>How long, as the watcher sees it, from her loss until her light is gone.</summary>
    public const float LostFor = 13.5f;
    sealed class Lost { public Node3D V = null!; public Node3D? Echo; public MeshInstance3D Smudge = null!; public Vector3 Dir0, Hole0; public float D0, T, Psi; public Basis Rot; public StandardMaterial3D Shade = null!, EchoShade = null!; public List<Blinker> Blink = new(); }
    readonly List<Lost> _lost = new();
    /// <summary>For the pictures: a ship's view as drawn now, if any.</summary>
    public Node3D? ShipViewOf(string id) => _ships.TryGetValue(id, out var v) ? v : null;

    /// <summary>A ship lost near the Anchor that this player is not aboard: true if she fell in (inside its point of no return). Her view is kept, taken from the live ships, and left to fall as the watcher sees it.</summary>
    bool FellOutside(string id)
    {
        if (W is not { Sys.Hole: true } w || w.Ship_(id) is not { } s || (s.Pos - w.BodyNow[0]).Length > w.Sys.Bodies[0].R * (Hole.NoReturn + 0.05)) return false;
        if (!_ships.Remove(id, out var v) || !IsInstanceValid(v)) return false;   /* where she was last drawn, in the watcher's frame */
        var l = new Lost { V = v, Rot = v.Transform.Basis.Orthonormalized(), Shade = Mul(), EchoShade = new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, NoDepthTest = false, CullMode = BaseMaterial3D.CullModeEnum.Disabled } }; var off = v.Transform.Origin - _cam.Transform.Origin; l.D0 = Mathf.Max(off.Length(), 1); l.Dir0 = off / l.D0; l.Hole0 = HoleDir(); l.Psi = LostShadow((float)((w.BodyNow[0] - w.FramePose(P.Frame).pos).Length / w.Sys.Bodies[0].R));   /* the watcher falls too, but not far in her few seconds */
        Overlay(v, l.Shade, l.Blink); var e = Models.Make(ShipLook.Of(s.Model).Hull); _world.AddChild(e); e.Visible = false; Glow(e, l.EchoShade); l.Echo = e; _world.AddChild(l.Smudge = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = Soft(), AlbedoColor = Colors.Black, CullMode = BaseMaterial3D.CullModeEnum.Disabled }, Visible = false }); _lost.Add(l); return true;
    }
    static StandardMaterial3D Mul() => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BlendMode = BaseMaterial3D.BlendModeEnum.Mul, AlbedoColor = Colors.White, RenderPriority = 10 };
    /// <summary>Every surface of a view multiplied by one colour (her light as it reaches the watcher), and her blinking lights listed, which are shaded on their own.</summary>
    static void Overlay(Node n, StandardMaterial3D m, List<Blinker>? blink) { if (n is Blinker b) { blink?.Add(b); return; } if (n is GeometryInstance3D g and not Label3D) { g.MaterialOverlay = m; g.Layers |= LostLayer; } foreach (var c in n.GetChildren()) Overlay(c, m, blink); }
    /// <summary>The render layer a lost ship's view is put on, so the disc's light bent round to the watcher's side can light her alone.</summary>
    const uint LostLayer = 1u << 11;
    DirectionalLight3D? _lostFill;
    static Texture2D? _soft;
    static Texture2D Soft() => _soft ??= new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(1, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.3f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0, 0.25f, 1 } } };
    /// <summary>The second picture is only light: every surface drawn as a faint glow, added to what lies behind.</summary>
    static void Glow(Node n, StandardMaterial3D m) { if (n is GeometryInstance3D g) { g.MaterialOverride = m; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } foreach (var c in n.GetChildren()) Glow(c, m); }
    /// <summary>The hole from the eye, in the frame's axes.</summary>
    Vector3 HoleDir() { var (fp, _, fr, _) = W!.FramePose(P.Frame); var eye = fp + fr * new D3(_cam.Transform.Origin.X, _cam.Transform.Origin.Y, _cam.Transform.Origin.Z); return (fr.Inv() * (W.BodyNow[0] - eye)).V().Normalized(); }

    /// <summary>The shadow's radius on the sky, radians, seen from rw horizon radii out, exactly as the lens draws it: the same steps along the same path of light as client/shaders/hole.gdshader, the edge found by halving.
    /// (Near the true sin ψ = (3√3/2)·√(1 − 1/r)/r, a few degrees more at 3 rs, from the shader's coarse steps.)</summary>
    public static float LostShadow(float rw)
    {
        double lens = Math.Max(40, Hole.DiscOut * 1.4);
        bool Lost(double th) { double x = -rw, y = 0, vx = Math.Cos(th), vy = Math.Sin(th), hz = x * vy - y * vx, h2 = hz * hz; for (int i = 0; i < 360; i++) { double r = Math.Sqrt(x * x + y * y); if (r < 1) return true; if (r > lens * 1.01 && x * vx + y * vy > 0) return false; double dt = Math.Clamp(0.11 * (r - 0.85), 0.012, 6), k = -1.5 * h2 / Math.Pow(r, 5), ax = k * x, ay = k * y, xn = x + vx * dt + 0.5 * ax * dt * dt, yn = y + vy * dt + 0.5 * ay * dt * dt, rn = Math.Max(Math.Sqrt(xn * xn + yn * yn), 0.5), kn = -1.5 * h2 / Math.Pow(rn, 5); vx += 0.5 * (ax + kn * xn) * dt; vy += 0.5 * (ay + kn * yn) * dt; x = xn; y = yn; } return true; }
        double lo = 0, hi = Math.PI / 2 + 0.6; for (int i = 0; i < 24; i++) { double m = (lo + hi) / 2; if (Lost(m)) lo = m; else hi = m; } return (float)lo;
    }
    /// <summary>How much of her light still reaches the watcher, as a frequency ratio: 1 as she was, falling smoothly toward 0, slowly for the first second while she is still near, then as if exponentially.</summary>
    public static float LostShift(float t) { float u = Mathf.Max(t - 0.6f, 0); return Mathf.Exp(-(Mathf.Sqrt(u * u + 1) - 1) / 4.5f); }
    /// <summary>How far she still is from the shadow's edge, as a share of where she began: 1, falling away quickly at first (she is accelerating), then creeping, never quite 0.</summary>
    public static float LostLeft(float t) => 1 / (1 + t * t / 4f);
    /// <summary>The colour her light is multiplied by at a frequency ratio g: brightness as g^1.2, the blue going first, then the green, so white turns orange, then deep red, then dark.</summary>
    public static Color LostTint(float g) { float i = Mathf.Pow(g, 1.2f); return new(i, i * Mathf.Pow(g, 1.3f), i * Mathf.Pow(g, 2.8f)); }

    /// <summary>Each frame: each lost ship falls toward the shadow's edge, its picture slowing, flattening, reddening and dimming until it is gone.</summary>
    void FellOutsideStep(float dt)
    {
        if (_lostFill != null) _lostFill.Visible = _lost.Count > 0; if (_lost.Count == 0) return; if (_test is { Real: false }) dt = 1 / 60f;
        if (_lostFill == null) { _lostFill = new DirectionalLight3D { LightCullMask = LostLayer, LightColor = new("ffd2a0"), LightEnergy = 1.1f, ShadowEnabled = false, LightSpecular = 0.3f }; _world.AddChild(_lostFill); }   /* the disc is bent all round the sky this close: its light reaches her watcher's side too */ Vector3 cam = _cam.Transform.Origin, h = W is { Sys.Hole: true } ? HoleDir() : _lost[0].Hole0;
        for (int i = _lost.Count - 1; i >= 0; i--)
        {
            var l = _lost[i]; float psi = l.Psi; l.T += dt; if (l.T > LostFor || !IsInstanceValid(l.V)) { if (IsInstanceValid(l.V)) l.V.QueueFree(); l.Smudge.QueueFree(); if (l.Echo != null && IsInstanceValid(l.Echo)) l.Echo.QueueFree(); _lost.RemoveAt(i); continue; }
            float g = LostShift(l.T), left = LostLeft(l.T); var tint = LostTint(g); float end = Mathf.Clamp((LostFor - l.T) / 1.5f, 0, 1); tint = new(tint.R * end, tint.G * end, tint.B * end); l.V.Visible = tint.R > 0.004f;   /* the last of it gone */
            float th0 = l.Dir0.AngleTo(h); bool rim = th0 > psi + 0.01f; float the = rim ? psi + 0.004f : th0, th = the + (th0 - the) * left;   /* seen against the sky she presses onto the edge; already over the shadow she only shrinks into it */
            var side = (l.Dir0 - h * l.Dir0.Dot(h)); side = side.LengthSquared() > 1e-8f ? side.Normalized() : h.Cross(Vector3.Up).Normalized(); var dir = h * Mathf.Cos(th) + side * Mathf.Sin(th);
            float d = l.D0 * (1 + 12 * (1 - left)); float q = rim ? 1 - left : 0;   /* away down the well; near the edge the lens flattens her along the rim */
            var tan = dir.Cross(side).Normalized(); var rad = tan.Cross(dir).Normalized(); l.V.Transform = new Transform3D(Squash(rad, tan, 1 - 0.8f * q * q, 1 + 1.6f * q * q) * l.Rot, cam + dir * d);
            if (i == 0) { var to = (l.V.Transform.Origin - cam).Normalized(); _lostFill!.LookAtFromPosition(Vector3.Zero, (to - h * 0.4f).Normalized(), Mathf.Abs(to.Y) > 0.95f ? Vector3.Right : Vector3.Up); }
            { float k = rim ? Mathf.Clamp(q * 1.4f - 0.3f, 0, 1) : 0, wide = d * 0.03f * (0.4f + q), high = d * 0.007f; l.Smudge.Visible = k > 0.01f && tint.R > 0.004f;   /* the last light, smeared along the rim: a soft red glow where she is pressed onto the edge */
              l.Smudge.Transform = new Transform3D(new Basis(tan * wide, rad * high, dir), cam + dir * (d * 0.98f)); if (l.Smudge.MaterialOverride is StandardMaterial3D sm) sm.AlbedoColor = new(Mathf.Sqrt(tint.R) * 6 * k * end, tint.G * 6 * k, tint.B * 6 * k); }
            l.Shade.AlbedoColor = tint; foreach (var b in l.Blink) if (IsInstanceValid(b)) { b.Rate = g; b.Fade = tint.R; b.Tint = new(1, tint.G / Mathf.Max(tint.R, 1e-4f), tint.B / Mathf.Max(tint.R, 1e-4f)); }
            if (l.Echo is { } e && IsInstanceValid(e))   /* the second picture: light that went round the far side, faint, on the ring opposite her, smeared thinner */
            {
                float k = Mathf.Clamp((q - 0.35f) / 0.4f, 0, 1); e.Visible = rim && k > 0.01f; var dir2 = h * Mathf.Cos(psi + 0.002f) - side * Mathf.Sin(psi + 0.002f); var tan2 = dir2.Cross(side).Normalized(); var rad2 = tan2.Cross(dir2).Normalized();
                e.Transform = new Transform3D(Squash(rad2, tan2, 0.12f, 2.6f) * l.Rot, cam + dir2 * d); l.EchoShade.AlbedoColor = new(tint.R * 0.05f * k, tint.G * 0.05f * k, tint.B * 0.05f * k);
            }
        }
    }
    /// <summary>A scale along two directions at right angles (the rest left as it is).</summary>
    static Basis Squash(Vector3 a, Vector3 b, float ka, float kb) { Basis Outer(Vector3 v, float k) => new(new Vector3(1 + (k - 1) * v.X * v.X, (k - 1) * v.X * v.Y, (k - 1) * v.X * v.Z), new Vector3((k - 1) * v.Y * v.X, 1 + (k - 1) * v.Y * v.Y, (k - 1) * v.Y * v.Z), new Vector3((k - 1) * v.Z * v.X, (k - 1) * v.Z * v.Y, 1 + (k - 1) * v.Z * v.Z)); return Outer(a, ka) * Outer(b, kb); }
}
