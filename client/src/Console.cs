using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The debug console. Only opens in a game started with debug mode; the commands themselves live in sim/Cheats.cs.</summary>
public partial class Ui
{
    readonly List<string> _typed = new(); readonly List<(string t, bool mine)> _out = new(); int _back; LineEdit? _line;
    public void ResetConsole() { _out.Clear(); _out.Add(("Type help for the commands. Up and down bring back earlier ones.", false)); }
    public void Console()
    {
        _back = _typed.Count; Show("console", "Debug console", 900, 520, () =>
        {
            foreach (var (t, mine) in _out) Print(t, mine); var l = new LineEdit { SizeFlagsHorizontal = SizeFlags.ExpandFill, PlaceholderText = "command", KeepEditingOnTextSubmit = true }; _line = l; _foot.AddChild(l);
            l.TextSubmitted += s => { l.Clear(); if (s.Trim() == "") return; if (_typed.Count == 0 || _typed[^1] != s) _typed.Add(s); _back = _typed.Count; Reply(s, true); M.Send(new CCheat(s)); };
            l.GuiInput += e =>
            {
                if (e is not InputEventKey { Pressed: true } k) return; if (k.Keycode == Key.Escape || k.PhysicalKeycode is Key.Quoteleft or Key.F1) { l.AcceptEvent(); Close(); return; }
                int d = k.Keycode == Key.Up ? -1 : k.Keycode == Key.Down ? 1 : 0; if (d == 0) return; l.AcceptEvent(); if (_typed.Count == 0) return; _back = Math.Clamp(_back + d, 0, _typed.Count); l.Text = _back < _typed.Count ? _typed[_back] : ""; l.CaretColumn = l.Text.Length;
            };
        }); CallDeferred(nameof(ToPrompt));
    }
    void ToPrompt() { if (Is("console") && _line != null && IsInstanceValid(_line)) _line.GrabFocus(); ToEnd(); }
    async void ToEnd() { for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame); if (Is("console")) _scroll.ScrollVertical = (int)_scroll.GetVScrollBar().MaxValue; }
    void Print(string t, bool mine) { var l = L(_body, mine ? "> " + t : t, mine ? Amber : Ink, 13); l.AddThemeFontOverride("font", Type.Mono); l.AutowrapMode = TextServer.AutowrapMode.WordSmart; l.SizeFlagsHorizontal = SizeFlags.ExpandFill; }
    public void Reply(string t, bool mine = false) { _out.Add((t, mine)); if (_out.Count > 80) _out.RemoveAt(0); if (!Is("console")) return; Print(t, mine); ToEnd(); }
}
