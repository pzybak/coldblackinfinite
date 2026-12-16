using Godot;
namespace ColdBlack.Client;

/// <summary>A game controller. Each button presses and lets go of the key the keyboard would use for the same thing, chosen by what the player is doing (on foot, floating, in the seat, at a menu), so everything that works from the keyboard works from a pad, holding included. The sticks and triggers are read as they are: moving, looking, throttle.</summary>
public partial class Pad : Node
{
    public Main M = null!;
    /// <summary>The last thing touched was a controller, not the keyboard or mouse: prompts show its buttons.</summary>
    public static bool On; public static int Dev; public static Kind Family;
    public enum Kind { Xbox, PlayStation, Nintendo, Deck }
    enum Ctx { Menu, Ui, Term, Asleep, Seat, Foot, Float, Dead }
    readonly Dictionary<JoyButton, InputEvent> _down = new(); bool _rt, _lt;

    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; InputMap.ActionAddEvent("ui_accept", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 }); /* the engine leaves A out of "accept" */ Input.JoyConnectionChanged += (d, c) => Pick(); Pick(); }
    static void Pick() { var all = Input.GetConnectedJoypads(); Dev = all.Count > 0 ? all[0] : 0; var n = all.Count > 0 ? Input.GetJoyName(Dev).ToLowerInvariant() : ""; Family = n.Contains("steam deck") ? Kind.Deck : n.Contains("ps") || n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("sony") ? Kind.PlayStation : n.Contains("nintendo") || n.Contains("switch") || n.Contains("pro controller") || n.Contains("joy-con") ? Kind.Nintendo : Kind.Xbox; }

    Ctx Now()
    {
        if (M.W == null || !M.Playing) return Ctx.Menu; if (M.Ui.Open) return Ctx.Ui; var p = M.P; if (p.Dead) return Ctx.Dead; if (p.AtTerminal) return Ctx.Term; if (p.Asleep) return Ctx.Asleep;
        return p.Seated ? Ctx.Seat : p.Walking ? Ctx.Foot : Ctx.Float;
    }
    /// <summary>The key a button stands for, here and now; Key.None for nothing. Mouse buttons are returned as negative numbers.</summary>
    static Key Map(Ctx c, JoyButton b, bool layer) => c switch
    {
        Ctx.Menu or Ctx.Ui or Ctx.Term => b switch { JoyButton.B or JoyButton.Start => Key.Escape, JoyButton.Back => Key.Tab, _ => Key.None },
        Ctx.Asleep => b switch { JoyButton.X => Key.F, JoyButton.Start => Key.Escape, _ => Key.None },
        Ctx.Dead => Key.None,
        // Y held is a second layer for the rarer things, and looks round the cockpit with the right stick
        Ctx.Seat when layer => b switch { JoyButton.DpadUp => Key.Z, JoyButton.DpadDown => Key.Key2, JoyButton.DpadLeft => Key.Key3, JoyButton.DpadRight => Key.Key0, JoyButton.B => Key.B, JoyButton.Back => Key.K, _ => Key.None },
        Ctx.Seat => b switch { JoyButton.X => Key.F, JoyButton.Y => Key.Alt, JoyButton.A => Key.Space, JoyButton.B => Key.Ctrl, JoyButton.LeftShoulder => Key.Q, JoyButton.RightShoulder => Key.E, JoyButton.LeftStick => Key.X, JoyButton.RightStick => Key.J, JoyButton.DpadUp => Key.T, JoyButton.DpadDown => Key.Key1, JoyButton.DpadLeft => Key.C, JoyButton.DpadRight => Key.L, JoyButton.Back => Key.Tab, JoyButton.Start => Key.Escape, _ => Key.None },
        _ => b switch { JoyButton.X => Key.F, JoyButton.Y => Key.R, JoyButton.A => Key.Space, JoyButton.B => Key.Ctrl, JoyButton.LeftStick => Key.Shift, JoyButton.RightStick => Key.G, JoyButton.DpadUp => Key.L, JoyButton.DpadDown => Key.X, JoyButton.Back => Key.Tab, JoyButton.Start => Key.Escape,
            JoyButton.LeftShoulder when c == Ctx.Float => Key.Q, JoyButton.RightShoulder when c == Ctx.Float => Key.E, _ => Key.None },
    };

    /// <summary>Marks the events this sends, which must not count as the keyboard being used.</summary>
    const int Mine = -7;
    public override void _Input(InputEvent e)
    {
        if (e.Device == Mine) return;
        if (e is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.3f or < -0.3f }) { if (!On) M.Hud?.QueueRedraw(); On = true; Dev = e.Device; }
        else if (e is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } || e is InputEventMouseMotion mm && mm.Relative.LengthSquared() > 9) On = false;
        if (e is InputEventJoypadButton jb) Button(jb.ButtonIndex, jb.Pressed);
        else if (e is InputEventJoypadMotion { Axis: JoyAxis.TriggerRight or JoyAxis.TriggerLeft } t) Trigger(t.Axis == JoyAxis.TriggerRight, t.AxisValue);
    }
    void Button(JoyButton b, bool down)
    {
        if (!down) { if (_down.Remove(b, out var held)) Send(held, false); return; }
        if (_down.ContainsKey(b)) return; var c = Now();
        if (c is Ctx.Foot or Ctx.Float && b is JoyButton.DpadLeft or JoyButton.DpadRight || c == Ctx.Foot && b is JoyButton.LeftShoulder or JoyButton.RightShoulder) { M.Cycle(b is JoyButton.DpadRight or JoyButton.RightShoulder ? 1 : -1); return; }
        var k = Map(c, b, c == Ctx.Seat && Input.IsJoyButtonPressed(Dev, JoyButton.Y) && b != JoyButton.Y); if (k == Key.None) return;
        var ev = new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true }; _down[b] = ev; Send(ev, true);
    }
    /// <summary>Triggers: on foot the right one is the left mouse button (the thing in hand) and the left one the second action. In the seat they are the throttle, read in <see cref="Throttle"/>.</summary>
    void Trigger(bool right, float v)
    {
        ref bool was = ref right ? ref _rt : ref _lt; bool now = was ? v > 0.35f : v > 0.55f; if (now == was) return; was = now; var c = Now(); var key = right ? (JoyButton)100 : (JoyButton)101;
        if (!now) { if (_down.Remove(key, out var held)) Send(held, false); return; }
        if (c is not (Ctx.Foot or Ctx.Float)) return;
        InputEvent ev = right ? new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = true, Position = M.GetViewport().GetVisibleRect().Size / 2 } : new InputEventKey { Keycode = Key.C, PhysicalKeycode = Key.C, Pressed = true }; _down[key] = ev; Send(ev, true);
    }
    static void Send(InputEvent e, bool down) { var c = (InputEvent)e.Duplicate(); c.Device = Mine; if (c is InputEventKey k) k.Pressed = down; else if (c is InputEventMouseButton m) m.Pressed = down; Input.ParseInputEvent(c); }
    /// <summary>Lets go of everything held, as when the window loses focus or a menu opens over the game.</summary>
    public void Release() { foreach (var e in _down.Values.ToList()) Send(e, false); _down.Clear(); _rt = _lt = false; }

    /// <summary>A stick, with a round dead zone and a curve that gives fine aim near the middle.</summary>
    public static Vector2 Stick(bool right)
    {
        var v = new Vector2(Input.GetJoyAxis(Dev, right ? JoyAxis.RightX : JoyAxis.LeftX), Input.GetJoyAxis(Dev, right ? JoyAxis.RightY : JoyAxis.LeftY)); float l = v.Length(), dz = right ? 0.14f : 0.18f; if (l < dz) return Vector2.Zero;
        float t = Mathf.Min(1, (l - dz) / (1 - dz)); return v / l * (right ? 0.25f * t + 0.75f * t * t * t : t);
    }
    float _hold; /// <summary>How far the right stick turns the view this frame, in radians: faster after it has been held over for a moment, so a full turn does not take forever.</summary>
    public Vector2 Look(float dt, float sens)
    {
        var s = Stick(true); _hold = s.Length() > 0.92f ? Mathf.Min(_hold + dt, 1) : 0; float boost = 1 + 0.8f * Mathf.SmoothStep(0.25f, 0.7f, _hold); return new Vector2(s.X * 3.0f, s.Y * 2.1f) * sens * boost * dt;
    }
    /// <summary>The right trigger opens the throttle and the left closes it, as hard as they are pressed.</summary>
    public static float Throttle() => Input.GetJoyAxis(Dev, JoyAxis.TriggerRight) - Input.GetJoyAxis(Dev, JoyAxis.TriggerLeft);

    /// <summary>What to call a button on the controller in hand.</summary>
    public static string Name(JoyButton b) => (Family, b) switch
    {
        (Kind.PlayStation, JoyButton.A) => "CROSS", (Kind.PlayStation, JoyButton.B) => "CIRCLE", (Kind.PlayStation, JoyButton.X) => "SQUARE", (Kind.PlayStation, JoyButton.Y) => "TRIANGLE",
        (Kind.Nintendo, JoyButton.A) => "B", (Kind.Nintendo, JoyButton.B) => "A", (Kind.Nintendo, JoyButton.X) => "Y", (Kind.Nintendo, JoyButton.Y) => "X",
        (_, JoyButton.A) => "A", (_, JoyButton.B) => "B", (_, JoyButton.X) => "X", (_, JoyButton.Y) => "Y",
        (Kind.Xbox, JoyButton.LeftShoulder) => "LB", (Kind.Xbox, JoyButton.RightShoulder) => "RB", (Kind.Nintendo, JoyButton.LeftShoulder) => "L", (Kind.Nintendo, JoyButton.RightShoulder) => "R", (_, JoyButton.LeftShoulder) => "L1", (_, JoyButton.RightShoulder) => "R1",
        (_, JoyButton.LeftStick) => "L3", (_, JoyButton.RightStick) => "R3",
        (Kind.PlayStation, JoyButton.Back) => "CREATE", (Kind.PlayStation, JoyButton.Start) => "OPTIONS", (Kind.Nintendo, JoyButton.Back) => "−", (Kind.Nintendo, JoyButton.Start) => "+", (_, JoyButton.Back) => "VIEW", (_, JoyButton.Start) => "MENU",
        (_, JoyButton.DpadUp) => "D-UP", (_, JoyButton.DpadDown) => "D-DOWN", (_, JoyButton.DpadLeft) => "D-LEFT", (_, JoyButton.DpadRight) => "D-RIGHT", _ => b.ToString().ToUpperInvariant(),
    };
    public static string Trig(bool right) => Family switch { Kind.Xbox => right ? "RT" : "LT", Kind.Nintendo => right ? "ZR" : "ZL", _ => right ? "R2" : "L2" };
    /// <summary>The name to show for a keyboard key's job: the key itself, or the button that does the same job here when a controller is in use.</summary>
    public string Key_(string key)
    {
        if (!On) return key; var c = Now(); if (key is "LEFT MOUSE") return Trig(true); if (key == "C" && c is Ctx.Foot or Ctx.Float) return Trig(false);
        var k = key switch { "ESC" => Key.Escape, "TAB" => Key.Tab, "SPACE" => Key.Space, "CTRL" => Key.Ctrl, "SHIFT" => Key.Shift, "ALT" => Key.Alt, _ => key.Length == 1 ? (Key)char.ToUpperInvariant(key[0]) : Key.None };
        foreach (var layer in new[] { false, true }) foreach (var b in Enum.GetValues<JoyButton>()) if (b is >= 0 and <= JoyButton.DpadRight && Map(c, b, layer) == k && k != Key.None) return layer ? Name(JoyButton.Y) + " + " + Name(b) : Name(b);
        return key;
    }
}
