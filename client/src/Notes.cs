using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>For playtesting: a page that goes straight to what needs trying, and notes that keep a picture, where it was, and the world as it was.</summary>
public partial class Ui
{
    public static string NoteDir => ProjectSettings.GlobalizePath("user://playtest"); public string Trying = ""; Image? _pic; string _noteText = "", _facts = "";
    bool MayTest => W.Debug && (!W.Shared || P.Admin);
    void Playtest() => Show("playtest", "Playtest", 1020, 0, () =>
    {
        Para(_body, "Each of these puts you there with everything you need. F8 writes a note at any time, with a picture and the state of the game.", Ink); Space(6);
        foreach (var t in World.Playtests) { var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", -2); r.AddChild(v); var b = B(v, t.Title, () => { Current = ""; _panel.Visible = false; Close(); Trying = t.Id; M.Send(new CCheat("test " + t.Id)); if (t.Id is "drill" or "extractor" or "harvest" or "salvage") M.Lamp(true); M.Hud.Task(t.Title, t.Look); }); b.AddThemeFontOverride("font", Type.MenuHead); b.AddThemeFontSizeOverride("font_size", 23); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; Para(v, t.Look, Soft, 13); }
        Space(8); int n = System.IO.Directory.Exists(NoteDir) ? System.IO.Directory.GetFiles(NoteDir, "*.png").Length : 0; if (n > 0) Line($"Open the folder with your {(n == 1 ? "note" : n + " notes")}", () => OS.ShellOpen(NoteDir)); B((Container)_foot, "Back", Pause);
    });
    /// <summary>Takes the picture first, then asks what is the matter.</summary>
    public void TakeNote()
    {
        _pic = GetViewport().GetTexture().GetImage(); var (s, room) = W.RoomOf(P); var at = W.Site(P.Frame)?.Name ?? s?.Name ?? P.Frame; var c = System.Globalization.CultureInfo.InvariantCulture; string N(D3 v) => string.Format(c, "{0:0.00}, {1:0.00}, {2:0.00}", v.X, v.Y, v.Z);
        _facts = $"{at}{(s != null && room >= 0 ? $", {s.Def.Rooms[room].Name}" : "")}. Frame {P.Frame}, position {N(P.Pos)}, looking {N(P.View * D3.Forward)}. Seed {W.Seed}, time {W.Now.ToString("0", c)} s, {Engine.GetFramesPerSecond():0} frames per second{(Trying != "" ? $", test {Trying}" : "")}{(M.Join?.R is { } r ? $", {r.Ping} ms, {r.Corrections} corrections in {r.Poses}" : "")}{(M.Shared ? $", {W.People.Count()} players" : "")}";
        _noteText = ""; M.Paused = true; Show("jot", "Note", 760, 330, () =>
        {
            Para(_body, at + ". The picture is already taken.", Dim); var t = new TextEdit { CustomMinimumSize = new(700, 170), PlaceholderText = "What is wrong, or good?", WrapMode = TextEdit.LineWrappingMode.Boundary }; t.AddThemeFontOverride("font", Type.Text); t.AddThemeFontSizeOverride("font_size", 18); t.AddThemeColorOverride("font_color", Ink); t.TextChanged += () => _noteText = t.Text; _body.AddChild(t); t.CallDeferred(Control.MethodName.GrabFocus);
            t.GuiInput += e => { if (e is InputEventKey { Pressed: true } k && (k.Keycode == Key.Escape || k.Keycode is Key.Enter or Key.KpEnter && k.CtrlPressed)) { t.AcceptEvent(); if (k.Keycode == Key.Escape) Close(); else Keep_(); } }; B((Container)_foot, "Save (Ctrl Enter)", Keep_, true, 170); B((Container)_foot, "Cancel", Close, true, 110);
        });
    }
    void Keep_()
    {
        try
        {
            System.IO.Directory.CreateDirectory(NoteDir); var name = DateTime.Now.ToString("yyyy-MM-dd_HHmmss"); _pic!.SavePng(System.IO.Path.Combine(NoteDir, name + ".png")); if (!M.Remote) System.IO.File.WriteAllText(System.IO.Path.Combine(NoteDir, name + ".json"), W.Save());
            System.IO.File.AppendAllText(System.IO.Path.Combine(NoteDir, "notes.md"), $"## {name}\n{(_noteText.Trim() == "" ? "(no text)" : _noteText.Trim())}\n\n{_facts}\n\n![]({name}.png)\n\n"); Close(); M.Hud.Msg("Note saved");
        }
        catch (Exception e) { Close(); M.Hud.Msg("The note could not be saved: " + e.Message); }
    }
}
