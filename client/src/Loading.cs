using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What stands in front of the game while it gets ready: the wordmark where the menu has it, what is being done and how far along it is, and a line overheard from the world. It goes once the first frames run smoothly, so nobody watches a ship's models load in.</summary>
public partial class Loading : Control
{
    public static readonly Color Bg = new(0.01f, 0.012f, 0.016f);
    static readonly Color Ink = new("d8d2c0"), Soft = new("a9a596"), Dim = new(0.66f, 0.64f, 0.58f), Rust = new("d0452a");
    /// <summary>Things heard, posted and found around the system.</summary>
    static readonly string[] Lines =
    {
        "Pell & Okafor Credit. Your ship, our terms. Fixed rates for operators in good standing.",
        "Traffic advisory: debris reported on the inbound lanes. A patched hull is still a hull.",
        "Impounded vessels are auctioned after thirty days. Owners may bid.",
        "Saint Clair Biomedical. The body is the first ship you will ever own.",
        "Written on tape inside a locker door: HEATER ON ITS OWN CIRCUIT. ALWAYS.",
        "Ansel Freight. Every tow insured. Terms apply.",
        "A breaker trips for a reason. Find the reason before you find the bypass.",
        "Station notice: suits beyond the yellow line. No exceptions, no refunds.",
        "Overheard at the Exchange: rare earth is up again. It is always up again.",
        "Nobody has a map of the Warren that stays right for more than a week.",
        "A derelict with its lights on is not a derelict.",
        "Lattice Systems. LatticeOS 1.3, on every ship that matters and most that don't.",
        "Halden Metals is hiring. Bring your own suit.",
        "Sunfall Power keeps the lights on so you never have to think about it.",
        "Kessler-Vance Arms. Fewer rounds. Better outcomes.",
        "Gatewright Consortium: building the way out.",
        "Recorded in a flight log: day nine, still no word from the yard about the heater.",
        "Payment reminder: a missed payment is a fee. Two are a refusal. Three are a clamp.",
    };
    Wordmark _mark = null!; Button _cancel = null!; float _a, _p, _shown; bool _on; /* what Cancel does, if this can be called off */ public Action? Cancel; string _what = "", _step = ""; int _line; double _lineAt;
    /// <summary>On screen, or still fading.</summary>
    public bool Up => _on || _a > 0.01f;
    /// <summary>Up and not yet told to go: the world should wait.</summary>
    public bool On => _on;
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Stop; Visible = false; ProcessMode = ProcessModeEnum.Always;
        _mark = new Wordmark(); AddChild(_mark); _mark.Mat.SetShaderParameter(Sn.Of("light"), 0.55f); _mark.Mat.SetShaderParameter(Sn.Of("sun"), new Vector2(0.86f, 0.2f)); _line = (int)(GD.Randi() % Lines.Length);
        _cancel = new Button { Text = "Cancel", Flat = true, Visible = false, FocusMode = FocusModeEnum.None }; _cancel.AddThemeFontOverride("font", Type.Menu); _cancel.AddThemeFontSizeOverride("font_size", 18); _cancel.AddThemeColorOverride("font_color", Soft); _cancel.Pressed += () => Cancel?.Invoke(); AddChild(_cancel);
    }
    /// <summary>Keys go nowhere while it is up: nothing under it may open a menu or pause the game unseen. Esc calls a join off.</summary>
    public override void _Input(InputEvent e) { if (!_on || e is not InputEventKey k) return; GetViewport().SetInputAsHandled(); if (k.Pressed && !k.Echo && k.Keycode == Key.Escape) Cancel?.Invoke(); }
    /// <summary>Covers everything at once, saying what for.</summary>
    public void Begin(string what, Action? cancel = null) { Cancel = cancel; _on = true; _a = 1; _p = 0; _shown = 0; _what = what; _step = ""; Visible = true; _last = Time.GetTicksUsec(); GetViewport()?.GuiReleaseFocus(); _lineAt = 0; _line = (_line + 1) % Lines.Length; QueueRedraw(); }
    public void Step(string step, float progress) { _step = step; _p = Mathf.Max(_p, progress); QueueRedraw(); }
    public void End() { _on = false; _p = 1; Cancel = null; }
    ulong _last;
    public override void _Process(double _)
    {
        // on the wall clock: a paused game stops the engine's, and this must still fade
        var now = Time.GetTicksUsec(); double dt = Math.Min((now - _last) / 1e6, 0.1); _last = now;
        if (!Visible) return; _a = _on ? 1 : Mathf.MoveToward(_a, 0, (float)dt * 2.2f); _shown = Mathf.MoveToward(_shown, _p, (float)dt * 1.6f); _lineAt += dt; if (_lineAt > 9) { _lineAt = 0; _line = (_line + 1) % Lines.Length; }
        if (!Up) Visible = false; Modulate = new Color(1, 1, 1, _a); QueueRedraw();
    }
    public override void _Draw()
    {
        var sz = Size; DrawRect(new(Vector2.Zero, sz), Bg); float L0 = 92, ww = Mathf.Min(980, sz.X * 0.62f); _mark.Position = new(L0, sz.Y * 0.105f); _mark.Size = new(ww, ww / Wordmark.Units * 14);
        var line = Lines[_line]; float la = (float)Math.Clamp(Math.Min(_lineAt, 9 - _lineAt) * 1.5, 0, 1); float y = sz.Y * 0.62f;
        foreach (var l in Wrap(line, 62)) { DrawString(Type.Menu, new(L0, y), l, HorizontalAlignment.Left, -1, 22, new Color(Soft, 0.85f * la)); y += 32; }
        float by = sz.Y - 96, bw = Mathf.Min(520, sz.X * 0.36f);
        DrawString(Type.Menu, new(L0, by - 44), _what, HorizontalAlignment.Left, -1, 20, Ink);
        DrawString(Type.Mono, new(L0, by - 16), _step, HorizontalAlignment.Left, -1, 14, Dim);
        _cancel.Visible = _on && Cancel != null; _cancel.Position = new(sz.X - 92 - _cancel.Size.X, by - 30);
        DrawRect(new(L0, by, bw, 2), new Color(1, 1, 1, 0.08f)); DrawRect(new(L0, by, bw * Mathf.Clamp(_shown, 0, 1), 2), Rust);
    }
    static List<string> Wrap(string s, int n) { var l = new List<string>(); var cur = ""; foreach (var w in s.Split(' ')) { if (cur.Length + w.Length + 1 > n && cur != "") { l.Add(cur); cur = w; } else cur = cur == "" ? w : cur + " " + w; } if (cur != "") l.Add(cur); return l; }
}
