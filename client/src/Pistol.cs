using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The pistol as its owner sees it, held in both hands.
/// A shot throws the gun back and flips the muzzle on springs: sideways settles faster than the climb, and it overshoots a little before settling. The slide runs back and home and throws a case out to the right; on the last round it stays open.
/// The muzzle flashes and lights the room for a few hundredths of a second; in air a little smoke hangs.
/// The gun lags behind turns of the head, bobs with walking and moves with breathing.
/// Reloading: the support hand lets go, the empty magazine drops (or floats off, without gravity), the hand brings a new one up into the grip and goes back, and the slide closes. Each moment calls Cue for its sound.
/// The rounds left glow on the back of the slide, so nothing about it needs to be on the screen.</summary>
public partial class Pistol : Node3D
{
    const float Small = Drill.Small; static readonly Vector3 Muzzle = new(0, 0.016f, -0.166f), Port = new(0.016f, 0.036f, -0.03f), Rest = new(0.15f, -0.205f, -0.5f);
    /// <summary>Called at the moments a sound belongs to: "magout", "magdrop", "magin", "slide", "tink".</summary>
    public Action<string>? Cue;
    /// <summary>For pictures: hold the reload at this many seconds in, and have the gun already up.</summary>
    public static float? Pin; public static bool Raised;
    Node3D _m = null!, _slide = null!, _mag = null!, _left = null!; Vector3 _magAt, _leftAt; Label3D _count = null!; OmniLight3D? _light; MeshInstance3D _flash = null!;
    /// <summary>A damped spring, stepped in pieces of at most 1/240 s so a long frame cannot throw it off.</summary>
    public struct Spring { public Vector3 X, V; public void Step(Vector3 to, float k, float damp, float dt) { dt = Mathf.Min(dt, 0.1f); float c = 2 * damp * Mathf.Sqrt(k); while (dt > 0) { float h = Mathf.Min(dt, 1 / 240f); V += ((to - X) * k - V * c) * h; X += V * h; dt -= h; } } }
    Spring _pos, _rot; float _up, _t, _step, _flashT = 9, _slideT = 9, _rt = -1; int _shown = -1; bool _air, _grav; float _clear = 9; Basis _last = Basis.Identity; Vector3 _down = Vector3.Down;
    readonly List<(Node3D n, Vector3 v, Vector3 w, float t)> _cases = new(); readonly List<(string cue, float t)> _later = new(); readonly HashSet<string> _done = new();
    static StandardMaterial3D? _brass, _star;
    public override void _Ready()
    {
        _m = Models.Make("hand_pistol", this); _slide = Models.Part(_m, "slide"); _mag = Models.Part(_m, "mag"); _left = Models.Part(_m, "arml"); _magAt = _mag.Position; _leftAt = _left.Position; Scale = Vector3.One * Small; Visible = false;
        foreach (var g in _m.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Layers = 1 << 10; }
        _count = new Label3D { Font = Type.Bold, FontSize = 48, PixelSize = 0.00028f, Modulate = new("ffb347"), OutlineSize = 0, Shaded = false, DoubleSided = false, Layers = 1 << 10, Position = Models.Part(_m, "readout").Position + new Vector3(0, 0, 0.0018f) }; _m.AddChild(_count);
        AddChild(new OmniLight3D { Position = new Vector3(-0.5f, 0.7f, 0.5f) * (0.55f / Small), LightEnergy = 0.8f, OmniRange = 2.4f, LightColor = new("e8ecf2"), LightCullMask = 1 << 10 });
        _flash = new MeshInstance3D { Mesh = new QuadMesh { Size = new(0.13f, 0.13f), Material = _star ??= new StandardMaterial3D { AlbedoTexture = Star(), ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new(1, 0.86f, 0.62f), CullMode = BaseMaterial3D.CullModeEnum.Disabled } }, Position = Muzzle + new Vector3(0, 0, -0.012f), Layers = 1 << 10, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; _m.AddChild(_flash);
        // the muzzle light hangs off the camera where a full-size gun's muzzle would be, so it lights the room and not only the small gun drawn close to the eye
        _light = new OmniLight3D { LightColor = new(1, 0.74f, 0.45f), OmniRange = 11, OmniAttenuation = 1.4f, LightEnergy = 0, ShadowEnabled = true, Visible = false }; GetParent().CallDeferred(Node.MethodName.AddChild, _light);
    }

    /// <summary>The owner fired. clear: how far the way ahead is open, so the light of the shot stays on this side of a wall close in front.</summary>
    public void Kick(float clear = 9)
    {
        float R() => GD.Randf() * 2 - 1; _clear = clear;
        _pos.V += new Vector3(R() * 0.05f, 0.12f, 1.05f); _rot.V += new Vector3(5.2f + R() * 0.6f, R() * 1.1f, R() * 1.8f); _slideT = 0; _flashT = 0; _flash.RotationDegrees = new(0, 0, GD.Randf() * 360); _flash.Scale = Vector3.One * (0.8f + GD.Randf() * 0.5f) * (_air ? 1 : 0.6f);
        var c = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 0.0048f, BottomRadius = 0.0048f, Height = 0.019f, RadialSegments = 10, Rings = 1, Material = _brass ??= new StandardMaterial3D { AlbedoColor = new(0.8f, 0.6f, 0.3f), Metallic = 1, Roughness = 0.32f } }, Layers = 1 << 10, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        GetParent().AddChild(c); c.Transform = Transform * new Transform3D(new Basis(Vector3.Right, Mathf.Pi / 2), Port);
        _cases.Add((c, Basis.Orthonormalized() * new Vector3(1.3f + R() * 0.25f, 1.25f + R() * 0.3f, 0.35f + R() * 0.2f) * Small, new Vector3(R() * 25, R() * 8, 18 + R() * 8), 0));
        Flash(0); _flash.Visible = true;   // lit in the same frame as the shot
        if (_air && _grav) _later.Add(("tink", 0.42f + GD.Randf() * 0.25f));
        var cam = GetParent<Node3D>(); if (_air && cam.GetParent() is Node3D world) Gunfire.Smoke(world, cam.Transform * MuzzleAt(), cam.Basis * new Vector3(0, 0, -1));
    }
    /// <summary>Where a full-size gun's muzzle would be, in the camera's axes.</summary>
    Vector3 MuzzleAt() => Transform * Muzzle / Small;
    /// <summary>Called every frame. down: the way things fall, in the camera's axes, or zero without gravity.</summary>
    public void Move(float dt, bool show, Player p, bool air, Vector3 down)
    {
        _t += dt; _air = air; _grav = down != Vector3.Zero; _down = down; _up = Raised && show ? 1 : Mathf.MoveToward(_up, show ? 1 : 0, dt * 4.5f); Visible = _up > 0.001f;
        Cases(dt); Flash(dt); if (!Visible) { _rt = -1; _done.Clear(); return; }
        for (int i = _later.Count - 1; i >= 0; i--) { var (c, t) = _later[i]; if ((t -= dt) <= 0) { Cue?.Invoke(c); _later.RemoveAt(i); } else _later[i] = (c, t); }
        if (p.Mag != _shown) { _shown = p.Mag; _count.Text = p.Mag.ToString(); _count.Modulate = p.Mag == 0 ? new("d8492f") : new("ffb347"); }
        // the head turns, the gun follows a moment later
        var cam = GetParent<Node3D>().GlobalBasis.Orthonormalized(); var d = (_last.Inverse() * cam).GetEuler(); _last = cam; var turn = dt > 0 ? new Vector3(d.X, d.Y, 0) / dt : Vector3.Zero;
        var lag = new Vector3(Mathf.Clamp(-turn.X * 0.012f, -0.09f, 0.09f), Mathf.Clamp(-turn.Y * 0.014f, -0.11f, 0.11f), Mathf.Clamp(-turn.Y * 0.01f, -0.08f, 0.08f));
        float sp = (float)p.Vel.Length, walk = p.Walking ? Mathf.Min(1, sp / 2.2f) : 0; _step = Mathf.PosMod(_step + dt * (5.5f + sp * 0.8f), Mathf.Tau * 2); float b = _step;   /* the stride's phase gathered a frame at a time: time since starting times the speed would leap with every change of speed */
        var bob = new Vector3(Mathf.Sin(b) * 0.009f, -Mathf.Abs(Mathf.Cos(b)) * 0.007f, 0) * walk + new Vector3(Mathf.Sin(_t * 0.9f) * 0.002f, Mathf.Sin(_t * 1.6f) * 0.0018f, 0) + (p.Walking ? Vector3.Zero : new Vector3(Mathf.Sin(_t * 0.43f), Mathf.Sin(_t * 0.31f + 1), 0) * 0.006f);
        Reload(dt, p, out var rp, out var rr);
        _pos.Step(new Vector3(-lag.Y * 0.06f, lag.X * 0.05f, 0) + rp, 380, 0.55f, dt); _rot.Step(lag + rr, 190, 0.6f, dt);
        float e = Mathf.SmoothStep(0, 1, _up); var at = Rest + new Vector3(0.08f, -0.45f, 0.2f) * (1 - e) + bob + _pos.X;
        Position = at * Small; Rotation = new Vector3(-0.02f + _rot.X.X - 0.9f * (1 - e) + Mathf.Sin(_t * 1.6f) * 0.004f + Mathf.Cos(b) * 0.012f * walk, 0.03f + _rot.X.Y, _rot.X.Z + Mathf.Sin(b * 0.5f) * 0.015f * walk); Scale = Vector3.One * Small;
        // the slide: back in 25 ms, home by 70 ms, or held open when the magazine is empty
        _slideT += dt; bool open = p.Mag == 0 && (_rt < 0 || _rt < 2.0f); float s = _slideT < 0.025f ? _slideT / 0.025f : _slideT < 0.07f ? 1 - (_slideT - 0.025f) / 0.045f : 0; if (open && _slideT >= 0.025f) s = 1;
        _slide.Position = new Vector3(0, 0.016f, 0.031f * s);
    }
    /// <summary>The reload, as a function of time since it began: the pose it adds to the gun, and where the support hand and the magazine are.</summary>
    void Reload(float dt, Player p, out Vector3 pos, out Vector3 rot)
    {
        pos = rot = Vector3.Zero; float T = (float)World.ReloadTime;
        if (Pin is { } pin) _rt = pin;
        else if (p.Reload > 0) { float want = T - (float)p.Reload; _rt = _rt < 0 || Mathf.Abs(_rt + dt - want) > 0.15f ? want : _rt + dt; }
        else if (_rt >= 0) { _rt += dt; if (_rt > T + 0.4f || _rt < 1.9f) { _rt = -1; _done.Clear(); } }
        if (_rt < 0) { _left.Position = _leftAt; _left.Rotation = Vector3.Zero; _mag.Position = _magAt; _mag.Rotation = Vector3.Zero; _mag.Visible = true; return; }
        float r = _rt; float S(float a, float b2) => Mathf.SmoothStep(0, 1, Mathf.Clamp((r - a) / (b2 - a), 0, 1));
        void Once(string c, float at) { if (r >= at && _done.Add(c)) Cue?.Invoke(c); }
        float tilt = S(0, 0.24f) * (1 - S(2.08f, 2.4f)); pos = new Vector3(-0.065f, 0.085f, 0.1f) * tilt; rot = new Vector3(0.45f, 0.22f, -0.72f) * tilt;
        // the support hand: off, down out of sight, back with a magazine, up into the grip, home
        Vector3 off = new(-0.07f, -0.05f, 0.04f), low = new(-0.06f, -0.38f, 0.16f), under = new(0.055f, -0.1f, 0.018f), seat = under + new Vector3(0, 0.07f, -0.0127f);
        var h = Vector3.Zero.Lerp(off, S(0, 0.14f)).Lerp(low, S(0.16f, 0.5f)).Lerp(under, S(0.85f, 1.3f)).Lerp(seat, S(1.38f, 1.52f)).Lerp(Vector3.Zero, S(1.62f, 1.95f));
        float away = S(0, 0.14f) * (1 - S(1.62f, 1.95f)), hold = S(0.85f, 1.3f) * (1 - S(1.62f, 1.95f)); _left.Position = _leftAt + h; _left.Rotation = new Vector3(0.5f, 0.25f, 0.9f) * away * (1 - hold) + new Vector3(-0.2f, 0, 0.35f) * hold;
        // the magazine: out at 0.18 s, falling or floating; the new one rides in the hand and seats at 1.52 s
        Once("magout", 0.17f);
        if (r < 0.85f)
        {
            float u = Mathf.Max(0, r - 0.18f); var fall = _grav ? new Vector3(0, -0.6f * u - 4.9f * u * u, 0.05f * u) : new Vector3(-0.03f, -0.22f, 0.06f) * u; _mag.Position = _magAt + fall; _mag.Rotation = new Vector3(u * (_grav ? 2.2f : 0.7f), 0, u * (_grav ? -1.4f : 0.4f)); _mag.Visible = r < (_grav ? 0.55f : 0.84f);
            if (_air && _grav) Once("magdrop", 0.62f);
        }
        else { _mag.Visible = true; _mag.Rotation = Vector3.Zero; _mag.Position = r >= 1.52f ? _magAt : _magAt + h - seat; if (r >= 1.52f && _done.Add("magin")) { Cue?.Invoke("magin"); _pos.V += new Vector3(0, 0.25f, 0); _rot.V += new Vector3(-1.2f, 0, 0); } }
        if (r >= 2.0f && _done.Add("slide")) { Cue?.Invoke("slide"); _slideT = 0.025f; _pos.V += new Vector3(0, 0, -0.4f); _rot.V += new Vector3(-1.6f, 0, 0.8f); }
    }
    void Flash(float dt)
    {
        _flashT += dt; float f = Mathf.Clamp(1 - _flashT / 0.07f, 0, 1); _flash.Visible = _flashT < 0.032f; if (_light == null) return; _light.Visible = f > 0; if (f <= 0) return;
        var mz = MuzzleAt(); float l = mz.Length(), at = Mathf.Clamp(_clear - 0.3f, 0.12f, l), gap = _clear - at; _light.Position = mz * (at / l) + new Vector3(0, 0.03f, 0); _light.LightEnergy = 4.5f * Mathf.Clamp(gap / 1.2f, 0.12f, 1) * f * f * (_air ? 1 : 0.7f);   /* close to a wall it is dimmer, or the wall would only be white */
    }
    void Cases(float dt)
    {
        for (int i = _cases.Count - 1; i >= 0; i--)
        {
            var (n, v, w, t) = _cases[i]; t += dt; if (t > 0.7f || !IsInstanceValid(n)) { if (IsInstanceValid(n)) n.QueueFree(); _cases.RemoveAt(i); continue; }
            v += _down * 9.8f * Small * dt; n.Position += v * dt; n.Rotate(w.Normalized(), w.Length() * dt); _cases[i] = (n, v, w, t);
        }
    }
    /// <summary>A muzzle flash seen from behind: a hot core with six uneven petals.</summary>
    static ImageTexture Star()
    {
        const int N = 64; var im = Image.CreateEmpty(N, N, false, Image.Format.Rgba8); var rng = new Random(4); var spike = Enumerable.Range(0, 6).Select(_ => (a: rng.NextDouble() * Math.Tau, w: 0.5 + rng.NextDouble() * 0.6)).ToArray();
        for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
        {
            float dx = (x - N / 2 + 0.5f) / (N / 2), dy = (y - N / 2 + 0.5f) / (N / 2), r = Mathf.Sqrt(dx * dx + dy * dy), a = Mathf.Atan2(dy, dx); float s = 0;
            foreach (var (sa, sw) in spike) { float da = Mathf.Abs(Mathf.Wrap(a - (float)sa, -Mathf.Pi, Mathf.Pi)); s = Mathf.Max(s, Mathf.Pow(Mathf.Max(0, 1 - da / 0.32f), 3) * Mathf.Clamp(1 - r / (float)sw, 0, 1)); }
            float core = Mathf.Exp(-r * r * 22), v = Mathf.Clamp(core + s * 0.85f, 0, 1); im.SetPixel(x, y, new Color(1, 0.75f + 0.25f * core, 0.45f + 0.55f * core, v));
        }
        return ImageTexture.CreateFromImage(im);
    }
}
