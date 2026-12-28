using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A person on their own in a small lit scene with nothing behind them, for the menus that change how somebody looks and for the pictures on their tiles. Give it a look and a way to frame it; it turns and zooms by hand.</summary>
public partial class LookRig : Node
{
    /// <summary>What the picture shows: how many metres are in its height, the height of its middle, and how far round the person stands (0 faces the camera).</summary>
    public readonly record struct View(float Tall, float Mid, float Yaw);
    public static readonly View Full = new(2.04f, 0.92f, 0.32f), Bust = new(0.8f, 1.52f, 0.45f), Suit = new(2.08f, 0.93f, 0.32f), Back = new(2.08f, 0.93f, 3.45f), Helm = new(0.86f, 1.6f, 0.75f);
    /// <summary>The name on a suit that gives no other. Set before Wear.</summary>
    public string Called = ""; public readonly SubViewport Vp; readonly Camera3D _cam; readonly Node3D _turn = new(); Figure? _plain, _suit; Style? _built; View _v = Full, _to = Full; float _yaw, _zoom = 1, _t; bool _on;
    public LookRig()
    {
        ProcessMode = ProcessModeEnum.Always; Vp = new SubViewport { OwnWorld3D = true, TransparentBg = true, Msaa3D = Viewport.Msaa.Msaa4X, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Size = new(610, 900) }; AddChild(Vp);
        var env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = Colors.Black, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("a3a9b4"), AmbientLightEnergy = 0.5f, TonemapMode = Godot.Environment.ToneMapper.Filmic, TonemapWhite = 3 };
        Vp.AddChild(new WorldEnvironment { Environment = env }); _cam = new Camera3D { Fov = 22, Current = true, Near = 0.1f, Far = 30 }; Vp.AddChild(_cam); Vp.AddChild(_turn);
        void Sun(float yaw, float pitch, string c, float e, bool shadow = false) { var l = new DirectionalLight3D { LightColor = new(c), LightEnergy = e, ShadowEnabled = shadow, DirectionalShadowMaxDistance = 12, ShadowBlur = 1.5f }; l.Rotation = new(-pitch, yaw, 0); Vp.AddChild(l); }
        Sun(-0.75f, 0.62f, "fff0dc", 1.1f, true); Sun(0.95f, 0.2f, "b9cdf0", 0.35f); Sun(2.6f, 0.5f, "a9c4ff", 1.1f);   /* the camera looks along -z: a key light from the upper left, a cool fill from the right, a rim from behind */
    }
    /// <summary>Whether it draws. While it does not, it costs nothing.</summary>
    public bool On { get => _on; set { _on = value; Vp.RenderTargetUpdateMode = value ? SubViewport.UpdateMode.Always : SubViewport.UpdateMode.Disabled; } }
    /// <summary>Puts a look on the person, in the clothes worn aboard or in the pressure suit, with a syndicate's emblem if there is one.</summary>
    public void Wear(Style s, bool suit, Texture2D? emblem = null)
    {
        if (_built == null || !Figure.SameBuild(_built, s)) { _plain?.Root.QueueFree(); _suit?.Root.QueueFree(); _plain = _suit = null; _built = s.Copy(); }
        var f = suit ? _suit ??= new Figure(_turn, true, s, Called) : _plain ??= new Figure(_turn, false, s); f.Wear(s); if (suit) f.Emblem(emblem); if (_suit != null) _suit.Root.Visible = suit; if (_plain != null) _plain.Root.Visible = !suit; Stand(f);
    }
    /// <summary>Hides or shows the head of the clothed figure, for pictures of clothes alone.</summary>
    public void Heads(bool on) => _plain?.ShowHead(on);
    void Stand(Figure f)
    {
        float breath = Mathf.Sin(_t * 1.6f); f.Root.Scale = Vector3.One * f.Size; f.Hips.Position = new(0, f.Sole + f.Up + f.Low, 0); f.Hips.Rotation = Vector3.Zero; f.Head.Rotation = new(0.012f * breath, 0, 0);
        for (int i = 0; i < 2; i++) { float q = i == 0 ? -1 : 1; f.Thigh[i].Rotation = new(0, 0, q * 0.035f); f.Shin[i].Rotation = new(-0.04f, 0, 0); f.Arm[i].Rotation = new(0.05f + 0.012f * breath, 0, q * 0.06f); f.Fore[i].Rotation = new(0.2f, 0, 0); } f.Pose();
    }
    /// <summary>Frames it another way: at once, or gliding there.</summary>
    public void Frame(View v, bool now = false) { if (v != _to) { _yaw = 0; _zoom = 1; } _to = v; if (now) { _v = v; Aim(); } }
    public void Turn(float by) => _yaw += by;
    public void Zoom(float by) => _zoom = Mathf.Clamp(_zoom * Mathf.Exp(-by), 0.4f, 1.15f);
    void Aim()
    {
        float tall = _v.Tall * _zoom, mid = Mathf.Lerp(Mathf.Max(_v.Mid, 1.45f), _v.Mid, Mathf.Clamp((_zoom - 0.4f) / 0.6f, 0, 1)); _cam.Position = new(0, mid, tall / 2 / Mathf.Tan(Mathf.DegToRad(11))); _turn.Rotation = new(0, Mathf.Pi - _v.Yaw - _yaw, 0);
    }
    public override void _Process(double d)
    {
        if (!On) return; float dt = Mathf.Min((float)d, 0.05f); _t += dt; float k = Ux.Instant ? 1 : 1 - Mathf.Exp(-dt * 9); _v = new(Mathf.Lerp(_v.Tall, _to.Tall, k), Mathf.Lerp(_v.Mid, _to.Mid, k), Mathf.Lerp(_v.Yaw, _to.Yaw, k)); Aim();
        if ((_suit is { } s && s.Root.Visible ? s : _plain) is { } f) Stand(f);
    }
}
