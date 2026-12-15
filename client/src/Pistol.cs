using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The pistol, as its owner sees it: raised in both hands, kicking back with each shot, lowered and turned to reload. The count of rounds left glows on the back of the slide, so nothing about it needs to be on the screen.</summary>
public partial class Pistol : Node3D
{
    const float Small = Drill.Small; Node3D _slide = null!; Label3D _count = null!; OmniLight3D _flash = null!; float _up, _kick, _slideBack, _reload, _t, _flashT; int _shown = -1;
    public override void _Ready()
    {
        var m = Models.Make("hand_pistol", this); _slide = Models.Part(m, "slide"); Scale = Vector3.One * Small; Visible = false; foreach (var g in m.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Layers = 1 << 10; }
        _count = new Label3D { Font = Type.Bold, FontSize = 48, PixelSize = 0.00028f, Modulate = new("ffb347"), OutlineSize = 0, Shaded = false, DoubleSided = false, Layers = 1 << 10, Position = Models.Part(m, "readout").Position + new Vector3(0, 0, 0.0018f), Rotation = new(0, 0, 0) }; m.AddChild(_count);
        _flash = new OmniLight3D { LightColor = new("ffc070"), OmniRange = 5 / Small, LightEnergy = 0, Position = new(0, 0.02f, -0.22f) }; AddChild(_flash);   // in the gun's own units, which are drawn at Small
        AddChild(new OmniLight3D { Position = new Vector3(-0.5f, 0.7f, 0.5f) * (0.55f / Small), LightEnergy = 0.8f, OmniRange = 2.4f, LightColor = new("e8ecf2"), LightCullMask = 1 << 10 });
    }
    /// <summary>The owner fired: the gun jumps, the slide runs back, and the muzzle lights the room for a moment. Returns how hard to shake the view.</summary>
    public float Kick() { _kick = 1; _slideBack = 1; _flashT = 0.05f; return 0.12f; }
    public void Move(float dt, bool show, Player p)
    {
        _t += dt; _up = Mathf.MoveToward(_up, show ? 1 : 0, dt * 4.5f); Visible = _up > 0.001f; _flashT = Mathf.Max(0, _flashT - dt); _flash.LightEnergy = _flashT > 0 ? 3.5f : 0; if (!Visible) return;
        _kick = Mathf.MoveToward(_kick, 0, dt * 7); _slideBack = Mathf.MoveToward(_slideBack, 0, dt * 14); _reload = Mathf.MoveToward(_reload, p.Reload > 0 ? 1 : 0, dt * 5);
        if (p.Mag != _shown) { _shown = p.Mag; _count.Text = p.Mag.ToString(); _count.Modulate = p.Mag == 0 ? new("d8492f") : new("ffb347"); }
        float e = Mathf.SmoothStep(0, 1, _up), k = _kick * _kick, r = Mathf.SmoothStep(0, 1, _reload), sp = (float)p.Vel.Length; var at = new Vector3(0.16f, -0.22f, -0.5f) + new Vector3(0.08f, -0.45f, 0.2f) * (1 - e) + new Vector3(0, 0.02f, 0.06f) * k + new Vector3(0.02f, -0.1f, 0.06f) * r;
        at += new Vector3(Mathf.Sin(_t * 1.1f), Mathf.Sin(_t * 1.7f) + (p.Walking ? Mathf.Sin(_t * 7) * Mathf.Min(1, sp / 2) : 0), 0) * 0.003f;
        Position = at * Small; Rotation = new(-0.02f + 0.22f * k - 0.9f * (1 - e) + 0.5f * r, 0.03f, -0.35f * r); Scale = Vector3.One * Small; _slide.Position = new Vector3(0, 0.016f, 0.03f * _slideBack);
    }
}
