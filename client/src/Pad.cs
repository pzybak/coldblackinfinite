using Godot;
namespace ColdBlack.Client;

/// <summary>A game controller. Each button presses and lets go of the key the keyboard would use for the same thing, chosen by what the player is doing (on foot, floating, in the seat, at a menu), so everything that works from the keyboard works from a pad, holding included. The sticks and triggers are read as they are: moving, looking, throttle.</summary>
public partial class Pad : Node
{
    public Main M = null!;
    /// <summary>The last thing touched was a controller, not the keyboard or mouse: prompts show its buttons.</summary>
    public static bool On; public static int Dev; public static Kind Family; /* a binding is being chosen: buttons are not menu keys */ public static bool Quiet;
    public enum Kind { Xbox, PlayStation, Nintendo, Deck }
    enum Ctx { Menu, Ui, Term, Asleep, Seat, Foot, Float, Dead }
    readonly Dictionary<JoyButton, InputEvent> _down = new();

    public override void _Ready() { ProcessMode = ProcessModeEnum.Always; InputMap.ActionAddEvent("ui_accept", new InputEventJoypadButton { ButtonIndex = JoyButton.A, Device = -1 }); /* the engine leaves A out of "accept" */ Input.JoyConnectionChanged += (d, c) => Pick(); Pick(); }
    static void Pick() { var all = Input.GetConnectedJoypads(); Dev = all.Count > 0 ? all[0] : 0; var n = all.Count > 0 ? Input.GetJoyName(Dev).ToLowerInvariant() : ""; Family = n.Contains("steam deck") ? Kind.Deck : n.Contains("ps") || n.Contains("dualsense") || n.Contains("dualshock") || n.Contains("sony") ? Kind.PlayStation : n.Contains("nintendo") || n.Contains("switch") || n.Contains("pro controller") || n.Contains("joy-con") ? Kind.Nintendo : Kind.Xbox; }

    Ctx Now()
    {
        if (M.W == null || !M.Playing) return Ctx.Menu; if (M.Ui.Open) return Ctx.Ui; var p = M.P; if (p.Dead) return Ctx.Dead; if (p.AtTerminal) return Ctx.Term; if (p.Asleep) return Ctx.Asleep;
        return p.Seated ? Ctx.Seat : p.Walking ? Ctx.Foot : Ctx.Float;
    }
    /// <summary>Menus, the ship computer and pausing work on keys: B and the menu button are Esc there, View is Tab. In play, buttons go to <see cref="Binds"/> like any other.</summary>
    static Key Map(Ctx c, JoyButton b) => c switch
    {
        Ctx.Menu or Ctx.Ui or Ctx.Term => b switch { JoyButton.B or JoyButton.Start => Key.Escape, JoyButton.Back => Key.Tab, _ => Key.None },
        Ctx.Dead => Key.None, _ => b == JoyButton.Start ? Key.Escape : Key.None,
    };

    /// <summary>Marks the keys this sends, which must not count as the keyboard being used.</summary>
    const int Mine = -7;
    public override void _Input(InputEvent e)
    {
        if (e.Device == Mine) return;
        if (e is InputEventJoypadButton or InputEventJoypadMotion { AxisValue: > 0.3f or < -0.3f }) { if (!On) M.Hud?.QueueRedraw(); On = true; Dev = e.Device; }
        else if (e is InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } || e is InputEventMouseMotion mm && mm.Relative.LengthSquared() > 9) On = false;
        if (M.Ui != null && M.Ui.InGrid && e is InputEventJoypadMotion { Axis: JoyAxis.LeftX or JoyAxis.LeftY } or InputEventJoypadButton { ButtonIndex: JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight }) { GetViewport().SetInputAsHandled(); if (e is InputEventJoypadMotion) return; }   // the squares move their own cursor
        if (e is InputEventJoypadButton { ButtonIndex: JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight } db) { if (db.Pressed) _dpad.Add(db.ButtonIndex); else _dpad.Remove(db.ButtonIndex); if (db.Pressed && M.Ui != null && M.Ui.InGrid) { _gridDir = DpadDir(); _gridWait = 0.32f; M.Ui.GridMove(Dir(db.ButtonIndex)); } }
        if (e is InputEventJoypadButton jb) { if (jb.Pressed && !Quiet && M.Ui != null && M.Ui.GridButton(jb.ButtonIndex)) { GetViewport().SetInputAsHandled(); return; } Button(jb.ButtonIndex, jb.Pressed); }
    }
    // the cursor in a screen's squares: a step at once, then steps while held
    Vector2 _gridDir; float _gridWait; readonly HashSet<JoyButton> _dpad = new();   /* kept from the events: the engine only knows what a connected pad holds */
    Vector2 DpadDir() => new((_dpad.Contains(JoyButton.DpadRight) ? 1 : 0) - (_dpad.Contains(JoyButton.DpadLeft) ? 1 : 0), (_dpad.Contains(JoyButton.DpadDown) ? 1 : 0) - (_dpad.Contains(JoyButton.DpadUp) ? 1 : 0));
    static Vector2 Dir(JoyButton b) => b switch { JoyButton.DpadUp => Vector2.Up, JoyButton.DpadDown => Vector2.Down, JoyButton.DpadLeft => Vector2.Left, _ => Vector2.Right };
    bool _lt, _rt;   /* the triggers step through the hub's tabs, as Q and E do */
    public override void _Process(double delta)
    {
        if (M.Ui != null) { bool l = Input.GetJoyAxis(Dev, JoyAxis.TriggerLeft) > 0.6f, r = Input.GetJoyAxis(Dev, JoyAxis.TriggerRight) > 0.6f; if (M.Ui.InHub && On) { if (l && !_lt) M.Ui.HubStep(-1); if (r && !_rt) M.Ui.HubStep(1); } else if (M.Ui.Is("look") && On) { if (l && !_lt) M.Ui.LookStep(-1); if (r && !_rt) M.Ui.LookStep(1); } else if (M.Ui.InTerm && On) { if (l && !_lt) M.Ui.TermStep(-1); if (r && !_rt) M.Ui.TermStep(1); } _lt = l; _rt = r; }
        if (M.Ui == null || !M.Ui.InGrid || !On) { _gridDir = Vector2.Zero; return; }
        var d = DpadDir();
        if (d == Vector2.Zero) { var s = Stick(false); if (s.Length() > 0.55f) d = Mathf.Abs(s.X) > Mathf.Abs(s.Y) ? new(Mathf.Sign(s.X), 0) : new(0, Mathf.Sign(s.Y)); }
        if (d == Vector2.Zero) { _gridDir = d; return; } if (d != _gridDir) { _gridDir = d; _gridWait = 0.32f; M.Ui.GridMove(d); return; }
        _gridWait -= (float)delta; if (_gridWait <= 0) { _gridWait = 0.085f; M.Ui.GridMove(d); }
    }
    void Button(JoyButton b, bool down)
    {
        if (!down) { if (_down.Remove(b, out var held)) Send(held, false); return; }
        if (_down.ContainsKey(b) || Quiet) return; var k = Map(Now(), b); if (k == Key.None) return;
        var ev = new InputEventKey { Keycode = k, PhysicalKeycode = k, Pressed = true }; _down[b] = ev; Send(ev, true);
    }
    static void Send(InputEvent e, bool down) { var c = (InputEvent)e.Duplicate(); c.Device = Mine; if (c is InputEventKey k) k.Pressed = down; else if (c is InputEventMouseButton m) m.Pressed = down; Input.ParseInputEvent(c); }
    /// <summary>Lets go of everything held, as when the window loses focus or a menu opens over the game.</summary>
    public void Release() { foreach (var e in _down.Values.ToList()) Send(e, false); _down.Clear(); }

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

    // ---- rumble
    /// <summary>How hard the controller may shake, 0 to 1, from the settings.</summary>
    public static float Strength = 0.8f; static double _joltEnds, _felt; static float _was;
    static double Clock => Time.GetTicksMsec() / 1000.0;
    /// <summary>A short knock: a hit, a shot, the clamps taking the ship. weak is the small motor's buzz, strong the big one's thump.</summary>
    public static void Jolt(float weak, float strong, float secs)
    {
        if (!On || Strength <= 0) return; Input.StartJoyVibration(Dev, Mathf.Clamp(weak * Strength, 0, 1), Mathf.Clamp(strong * Strength, 0, 1), secs); _joltEnds = Clock + secs; _was = -1;
    }
    /// <summary>What is felt all the time, given every frame: the camera's shake as the big motor, a hum (engines, the drill) as the small one.</summary>
    public static void Feel(float shake, float hum)
    {
        if (Clock < _joltEnds) return; float v = (shake + hum) * Strength; if (!On || v < 0.02f) { if (_was > 0) Input.StopJoyVibration(Dev); _was = 0; return; }
        if (Mathf.Abs(v - _was) < 0.03f && _was > 0 && Clock - _felt < 0.2) return; _was = v; _felt = Clock; Input.StartJoyVibration(Dev, Mathf.Clamp(hum * Strength, 0, 1), Mathf.Clamp(shake * 0.8f * Strength, 0, 1), 0.3f);   // renewed while it lasts, so a pause or a closed game lets it die away
    }

    /// <summary>What to call a button on the controller in hand.</summary>
    public static string Name(JoyButton b) => (Family, b) switch
    {
        (Kind.PlayStation, JoyButton.A) => "CROSS", (Kind.PlayStation, JoyButton.B) => "CIRCLE", (Kind.PlayStation, JoyButton.X) => "SQUARE", (Kind.PlayStation, JoyButton.Y) => "TRIANGLE",
        (Kind.Nintendo, JoyButton.A) => "B", (Kind.Nintendo, JoyButton.B) => "A", (Kind.Nintendo, JoyButton.X) => "Y", (Kind.Nintendo, JoyButton.Y) => "X",
        (_, JoyButton.A) => "A", (_, JoyButton.B) => "B", (_, JoyButton.X) => "X", (_, JoyButton.Y) => "Y",
        (Kind.Xbox, JoyButton.LeftShoulder) => "LB", (Kind.Xbox, JoyButton.RightShoulder) => "RB", (Kind.Nintendo, JoyButton.LeftShoulder) => "L", (Kind.Nintendo, JoyButton.RightShoulder) => "R", (_, JoyButton.LeftShoulder) => "L1", (_, JoyButton.RightShoulder) => "R1",
        (_, JoyButton.LeftStick) => "L3", (_, JoyButton.RightStick) => "R3",
        (Kind.PlayStation, JoyButton.Back) => "CREATE", (Kind.PlayStation, JoyButton.Start) => "OPTIONS", (Kind.Nintendo, JoyButton.Back) => "−", (Kind.Nintendo, JoyButton.Start) => "+", (_, JoyButton.Back) => "VIEW", (_, JoyButton.Start) => "MENU",
        (_, JoyButton.DpadUp) => "DPAD\u00a0UP", (_, JoyButton.DpadDown) => "DPAD\u00a0DOWN", (_, JoyButton.DpadLeft) => "DPAD\u00a0LEFT", (_, JoyButton.DpadRight) => "DPAD\u00a0RIGHT", _ => b.ToString().ToUpperInvariant(),
    };
    public static string Trig(bool right) => Family switch { Kind.Xbox => right ? "RT" : "LT", Kind.Nintendo => right ? "ZR" : "ZL", _ => right ? "R2" : "L2" };
}
