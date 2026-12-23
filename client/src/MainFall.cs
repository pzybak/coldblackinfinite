using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Main
{
    readonly Fall _fall = new();
    /// <summary>The fall into the Anchor playing on this screen (<see cref="Fall"/>), for the pictures.</summary>
    public Fall Falling => _fall;
    /// <summary>Lost to the Anchor: the ship past its point of no return, and this player aboard her when she went.</summary>
    bool FellIn() => W != null && P.Dead && W.Sys.Hole && P.Cause.Contains("event horizon");
    /// <summary>At this player's death: if it was the fall into the Anchor, its sequence begins (the death screen waits for its end) and true; else false.</summary>
    bool FallBegin()
    {
        if (!FellIn()) return false; var w = W!; var (fp, _, fr, _) = w.FramePose(P.Frame); var at = w.Ship_(P.Frame)?.Pos ?? fp; var inv = fr.Inv(); var hole = w.BodyNow[0];
        _fall.Begin(_cam.Transform, (inv * (at - hole).Norm()).V(), (inv * w.Sys.Spin).V(), (float)((at - hole).Length / w.Sys.Bodies[0].R), Set.FallSeen); Hud.Visible = false; Snd.FallScore(true); return true;
    }
    /// <summary>Each frame: the sequence moves on, and at its end hands over to the death screen.</summary>
    void FallStep(float dt) { if (_fall.On && _fall.Step(_test is { Real: false } ? 1 / 60f : dt)) FallEnd(false); }
    void FallEnd(bool cut)
    {
        _fall.On = false; if (cut) Snd.FallScore(false); Hud.Visible = true; if (!Set.FallSeen && _test == null) { Set.FallSeen = true; Set.Apply(this); } if (W != null && P.Dead) Ui.Death();
    }
    /// <summary>A key while the fall plays: Esc (or Start) cuts a later viewing short after <see cref="Fall.SkipAfter"/>; nothing else does anything. True while it plays.</summary>
    bool FallKey(Key key, InputEvent e) { if (!_fall.On) return false; if ((key == Key.Escape || e is InputEventJoypadButton { ButtonIndex: JoyButton.Start }) && _fall.Skip()) FallEnd(true); return true; }

}
