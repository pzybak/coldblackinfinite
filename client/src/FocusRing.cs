using Godot;
namespace ColdBlack.Client;

/// <summary>While a controller is in use, an amber cut-corner rim with a soft glow round whatever has the focus, in every menu, hub tab, terminal and map, sliding to the next thing as the focus moves. Each control's own focus look is too faint to find from a sofa.</summary>
public partial class FocusRing : Control
{
    Rect2 _r; float _a, _t; Control? _was;
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double d)
    {
        float dt = (float)d; _t += dt; var f = GetViewport().GuiGetFocusOwner(); bool on = Pad.On && f != null && f.IsVisibleInTree() && f.GetGlobalRect().Size.X > 2;
        if (on) { var g = f!.GetGlobalRect(); if (_a < 0.05f || f != _was && (g.GetCenter() - _r.GetCenter()).Length() > 900) _r = g; else _r = new Rect2(_r.Position.Lerp(g.Position, 1 - Mathf.Exp(-dt * 28)), _r.Size.Lerp(g.Size, 1 - Mathf.Exp(-dt * 28))); _was = f; }
        float a = Mathf.MoveToward(_a, on ? 1 : 0, dt * 8); if (a > 0 || _a > 0) QueueRedraw(); _a = a;
    }
    public override void _Draw()
    {
        if (_a <= 0) return; float pulse = 0.8f + 0.2f * Mathf.Sin(_t * 4);
        var r = _r.Grow(3); float c = Ux.ItemCut; Vector2 a = r.Position, b = r.End;
        var loop = new[] { new Vector2(a.X + c, a.Y), new Vector2(b.X, a.Y), new Vector2(b.X, b.Y - c), new Vector2(b.X - c, b.Y), new Vector2(a.X, b.Y), new Vector2(a.X, a.Y + c), new Vector2(a.X + c, a.Y) };
        for (int i = 4; i >= 1; i--) DrawPolyline(Grown(loop, r, i * 2), Ux.A(Ux.Amber, 0.07f * _a * (5 - i)), 2, true);   /* the glow, outward */
        DrawPolyline(loop, Ux.A(Ux.Light, _a * pulse), 2, true);
    }
    /// <summary>The outline pushed out by g px from the rect's middle.</summary>
    static Vector2[] Grown(Vector2[] l, Rect2 r, float g) { var o = new Vector2[l.Length]; var m = r.GetCenter(); for (int i = 0; i < l.Length; i++) { var d = l[i] - m; o[i] = l[i] + new Vector2(Mathf.Sign(d.X), Mathf.Sign(d.Y)) * g; } return o; }
}
