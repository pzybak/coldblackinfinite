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

    // ---- seen from outside: a ship lost to the Anchor reddens, dims and slows to a stop at the horizon, as light climbing out of the well says
    readonly List<(Node3D n, Transform3D at, Vector3 down, float t)> _fell = new();
    /// <summary>A ship lost near the Anchor that this player is not aboard: true if it fell in (within its point of no return), and its last picture is left to fade there.</summary>
    bool FellOutside(string id)
    {
        if (W is not { Sys.Hole: true } w || w.Ship_(id) is not { } s || (s.Pos - w.BodyNow[0]).Length > w.Sys.Bodies[0].R * (Hole.NoReturn + 0.05)) return false;
        if (!_ships.TryGetValue(id, out var v)) return false; var n = Models.Make(ShipLook.Of(s.Model).Hull); _world.AddChild(n); n.Transform = v.Transform; _fell.Add((n, v.Transform, (w.FramePose(P.Frame).rot.Inv() * (w.BodyNow[0] - s.Pos).Norm()).V().Normalized(), 0)); return true;   /* where she was last drawn, in the watcher's frame */
    }
    /// <summary>Each frame: each lost ship slides a little toward the hole, slowing as it goes, its light reddening and dimming until it is gone (about 12 s). Kept where it was from the watcher, who is falling round the hole with her.</summary>
    void FellOutsideStep(float dt)
    {
        if (_fell.Count == 0) return; if (_test is { Real: false }) dt = 1 / 60f;
        for (int i = _fell.Count - 1; i >= 0; i--)
        {
            var (n, at, down, t) = _fell[i]; t += dt; if (t > 12 || !IsInstanceValid(n)) { if (IsInstanceValid(n)) n.QueueFree(); _fell.RemoveAt(i); continue; } _fell[i] = (n, at, down, t);
            float k = 1 - Mathf.Exp(-t / 1.2f); n.Transform = at.Translated(down * (14 * k)); float red = Mathf.Clamp(t / 3, 0, 1), dim = Mathf.Clamp((t - 3) / 8.5f, 0, 1);
            void Tint(Node x) { if (x is GeometryInstance3D g) { g.MaterialOverlay = _redM ??= new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = new(0.35f, 0.02f, 0, 0), RenderPriority = 10 }; g.Transparency = dim; } foreach (var c in x.GetChildren()) Tint(c); }
            Tint(n); _redM!.AlbedoColor = new(0.3f * (1 - 0.6f * dim), 0.012f, 0, 0.6f * red);
        }
    }
    StandardMaterial3D? _redM;
}
