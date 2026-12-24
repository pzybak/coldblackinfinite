using Godot;
namespace ColdBlack.Client;

/// <summary>Draws the radio box above an open menu, along the bottom edge of the screen, so what the loan officer says at a counter can be read while the counter is open.</summary>
public partial class RadioOver : Control
{
    public Main M = null!;
    public override void _Ready() { SetAnchorsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public override void _Process(double dt) { Position = Vector2.Zero; Size = GetViewportRect().Size; QueueRedraw(); }
    public override void _Draw() { if (M.W != null && M.Ui.Open && !M.Ui.MapOpen && !M.Ui.Front && M.Hud.RadioShown) M.Hud.RadioBox(this, Size.X, Size.Y - 14); }
}
