using Godot; namespace ColdBlack.Client;

/// <summary>The hand drill, as its owner sees it: raised when there is ore in reach, pressed home when it turns. It is drawn small and close so it does not poke into the rock.</summary>
public partial class Drill : Node3D
{
    const float Small = 0.55f; Node3D _bit = null!; float _up, _press, _rev, _t;
    public override void _Ready()
    {
        var m = Models.Make("hand_drill", this); _bit = Models.Part(m, "bit"); Scale = Vector3.One * Small; Visible = false; foreach (var g in m.FindChildren("*", "GeometryInstance3D", true, false).OfType<GeometryInstance3D>()) { g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Layers = 1 << 10; }
        AddChild(new OmniLight3D { Position = new(-0.5f, 0.7f, 0.5f), LightEnergy = 0.8f, OmniRange = 2.4f, LightColor = new("e8ecf2"), LightCullMask = 1 << 10 });
    }
    /// <summary>How hard the view should shake.</summary>
    public float Move(float dt, bool show, bool on)
    {
        _t += dt; _up = Mathf.MoveToward(_up, show || on ? 1 : 0, dt * 3.2f); _press = Mathf.MoveToward(_press, on ? 1 : 0, dt * 5); _rev = Mathf.Lerp(_rev, on ? 1 : 0, 1 - Mathf.Exp(-dt * (on ? 9 : 3))); Visible = _up > 0.001f; if (!Visible) return 0;
        float e = Mathf.SmoothStep(0, 1, _up), p = Mathf.SmoothStep(0, 1, _press), j = _rev * 0.0035f; var at = new Vector3(0.27f, -0.27f, -0.52f) + new Vector3(0.1f, -0.5f, 0.25f) * (1 - e) + new Vector3(-0.075f, 0.045f, -0.09f) * p + new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, (GD.Randf() - 0.5f) * 2) * j; at += new Vector3(Mathf.Sin(_t * 1.1f), Mathf.Sin(_t * 1.7f), 0) * 0.003f;
        Position = at * Small; Rotation = new(0.2f + 0.04f * p - 0.9f * (1 - e), 0.24f + 0.02f * p, -0.07f); Scale = Vector3.One * Small; _bit.RotateZ(-_rev * dt * 34); return _rev * 0.012f;
    }
}
