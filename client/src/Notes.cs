using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>For playtesting: a page that goes straight to what needs trying, and notes that keep a picture, where it was, and the world as it was.</summary>
public partial class Ui
{
    public static string NoteDir => ProjectSettings.GlobalizePath("user://playtest"); public string Trying = ""; Image? _pic; string _noteText = "", _facts = "";
    bool MayTest => W.Debug && (!W.Shared || P.Admin);
    /// <summary>The scenario chosen on the Playtest page.</summary>
    int _ptSel; (DateTime at, HashSet<string> ids, int n) _noted = (default, new(), 0);
    /// <summary>The scenarios a note has been written in (each note names its test: see <see cref="TakeNote"/>), and how many notes there are, from playtest/notes.md.</summary>
    (HashSet<string> ids, int n) Noted()
    {
        var f = System.IO.Path.Combine(NoteDir, "notes.md"); if (!System.IO.File.Exists(f)) return (new(), 0); var at = System.IO.File.GetLastWriteTime(f); if (at == _noted.at) return (_noted.ids, _noted.n);
        var t = System.IO.File.ReadAllText(f); var ids = System.Text.RegularExpressions.Regex.Matches(t, @", test ([\w-]+)").Select(m => m.Groups[1].Value).ToHashSet(); int n = t.Split('\n').Count(l => l.StartsWith("## ")); _noted = (at, ids, n); return (ids, n);
    }
    /// <summary>The scenarios in a list that scrolls, how many have a note, the chosen one's description and Start.</summary>
    void Playtest() => Show("playtest", "Playtest", 0, 0, () =>
    {
        _esc = Pause; var all = World.Playtests; _ptSel = Math.Clamp(_ptSel, 0, all.Length - 1); var (noted, notes) = Noted(); var t = all[_ptSel];
        var root = Ux.Row(_body, 0); root.SizeFlagsVertical = SizeFlags.ExpandFill; root.Alignment = BoxContainer.AlignmentMode.Begin;
        var left = Ux.Col(root, 2); left.CustomMinimumSize = new(330, 0); var hr = Ux.Row(left, 8); Section(hr, "Scenarios"); Ux.Spring(hr); Ux.Text(hr, $"{all.Count(x => noted.Contains(x.Id))} of {all.Length} noted", 13, Ux.Muted);
        Ux.Space(left, 4); var box = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; left.AddChild(box);
        var sc = new ScrollContainer { HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled, VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever, FollowFocus = true }; box.AddChild(sc); sc.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var list = Ux.Col(null, 2); list.SizeFlagsHorizontal = SizeFlags.ExpandFill; sc.AddChild(list);
        for (int i = 0; i < all.Length; i++) { int k = i; var b = Pick(list, all[i].Title, i == _ptSel, () => { if (_ptSel == k) Try(all[k]); else { _ptSel = k; Refill(); } }); if (noted.Contains(all[i].Id)) Ticked(b); }
        var fade = new Drawn { MouseFilter = MouseFilterEnum.Ignore, D = d => { int n = 48; for (int i = 0; i < n; i++) d.DrawRect(new(0, d.Size.Y * i / n, d.Size.X, d.Size.Y / n + 0.5f), new Color(Ux.Page, 0.9f * i / (n - 1))); } }; box.AddChild(fade); fade.AnchorLeft = 0; fade.AnchorRight = 1; fade.AnchorTop = fade.AnchorBottom = 1; fade.OffsetTop = -70;
        root.AddChild(new Control { CustomMinimumSize = new(30, 0), MouseFilter = MouseFilterEnum.Ignore }); root.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = MouseFilterEnum.Ignore }); root.AddChild(new Control { CustomMinimumSize = new(30, 0), MouseFilter = MouseFilterEnum.Ignore });
        var right = Ux.Col(root, 14); right.SizeFlagsHorizontal = SizeFlags.ExpandFill; var h = Ux.Caps(right, t.Title, 20, Ux.Strong, 0.05f); h.AutowrapMode = TextServer.AutowrapMode.WordSmart; var p = Ux.Para(right, Binds.Fill(t.Look), Ux.Sz.Row, Ux.Body2);
        var sp = new Control { SizeFlagsVertical = SizeFlags.ExpandFill, MouseFilter = MouseFilterEnum.Ignore }; right.AddChild(sp); var foot = Ux.Row(right, 12);
        var link = new LinkButton { Text = $"Open notes folder · {(notes == 1 ? "1 note" : notes + " notes")}", Underline = LinkButton.UnderlineMode.Always, FocusMode = FocusModeEnum.All, SizeFlagsVertical = SizeFlags.ShrinkCenter }; link.AddThemeFontOverride("font", Ux.Reg); link.AddThemeFontSizeOverride("font_size", Ux.Sz.Small); foreach (var k in new[] { "font_color", "font_focus_color", "font_pressed_color" }) link.AddThemeColorOverride(k, Ux.Muted); link.AddThemeColorOverride("font_hover_color", Ux.Body); link.Pressed += () => { System.IO.Directory.CreateDirectory(NoteDir); OS.ShellOpen(NoteDir); }; foot.AddChild(link);
        Ux.Spring(foot); Act(foot, "Start", () => Try(t));
    });
    /// <summary>Puts the player into a scenario, its task on the screen.</summary>
    void Try(World.Playtest t) { Current = ""; _panel.Visible = false; Close(); Trying = t.Id; M.Send(new CCheat("test " + t.Id)); if (t.Id is "drill" or "extractor" or "harvest" or "salvage") M.Lamp(true); M.Hud.Task(t.Title, t.Look); }
    /// <summary>What the last frame cost: GPU and CPU time, draw calls, triangles, the picture settings and the window's size, for a note about a slow frame.</summary>
    string Cost()
    {
        var c = System.Globalization.CultureInfo.InvariantCulture; var vp = GetViewport(); var r = vp.GetViewportRid(); var st = M.Set;
        return string.Format(c, "GPU {0:0.0} ms, CPU {1:0.0} ms, {2} draw calls, {3:0.0}k triangles, detail {4}, 3D scale {5:0.00}, {6}x{7}", RenderingServer.ViewportGetMeasuredRenderTimeGpu(r), RenderingServer.ViewportGetMeasuredRenderTimeCpu(r) + RenderingServer.GetFrameSetupTimeCpu(),
            RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalDrawCallsInFrame), RenderingServer.GetRenderingInfo(RenderingServer.RenderingInfo.TotalPrimitivesInFrame) / 1000.0, st.Detail, st.Scale, DisplayServer.WindowGetSize().X, DisplayServer.WindowGetSize().Y);
    }
    /// <summary>Takes the picture first, then asks what is the matter.</summary>
    public void TakeNote()
    {
        _pic = GetViewport().GetTexture().GetImage(); var (s, room) = W.RoomOf(P); var at = W.Site(P.Frame)?.Name ?? s?.Name ?? P.Frame; var c = System.Globalization.CultureInfo.InvariantCulture; string N(D3 v) => string.Format(c, "{0:0.00}, {1:0.00}, {2:0.00}", v.X, v.Y, v.Z);
        _facts = $"{at}{(s != null && room >= 0 ? $", {s.Def.Rooms[room].Name}" : "")}. Frame {P.Frame}, position {N(P.Pos)}, looking {N(P.View * D3.Forward)}. Seed {W.Seed}, time {W.Now.ToString("0", c)} s, {Engine.GetFramesPerSecond():0} frames per second ({Cost()}){(Trying != "" ? $", test {Trying}" : "")}{(M.Join?.R is { } r ? $", {r.Ping} ms, {r.Corrections} corrections in {r.Poses}" : "")}{(M.Shared ? $", {W.People.Count()} players" : "")}";
        _noteText = ""; M.Paused = true; Show("jot", "Note", 760, 330, () =>
        {
            Ux.Text(_body, at + ". The picture is already taken.", Ux.Sz.Note, Ux.Muted); Ux.Space(_body, 4);
            var t = new TextEdit { CustomMinimumSize = new(700, 170), PlaceholderText = "What is wrong, or good?", WrapMode = TextEdit.LineWrappingMode.Boundary }; t.AddThemeFontOverride("font", Ux.Reg); t.AddThemeFontSizeOverride("font_size", Ux.Sz.Row); t.AddThemeColorOverride("font_color", Ux.Strong); t.AddThemeColorOverride("caret_color", Ux.Light); t.AddThemeColorOverride("selection_color", Ux.A(Ux.Amber, 0.3f)); t.TextChanged += () => _noteText = t.Text; _body.AddChild(t); t.CallDeferred(Control.MethodName.GrabFocus);
            t.GuiInput += e => { if (e is InputEventKey { Pressed: true } k && (k.Keycode == Key.Escape || k.Keycode is Key.Enter or Key.KpEnter && k.CtrlPressed)) { t.AcceptEvent(); if (k.Keycode == Key.Escape) Close(); else Keep_(); } };
            Ux.Space(_body, 6); var f = (Container)_foot; var ks = Ux.Keys(f, new[] { ("Ctrl Enter", "save"), ("Esc", "cancel") }); ks.SizeFlagsHorizontal = SizeFlags.ExpandFill; ks.Alignment = BoxContainer.AlignmentMode.Begin; Ux.Space(f, 0).CustomMinimumSize = new(12, 0);
            Ux.Btn(f, "Cancel", Ux.Kind.Secondary, Close, true, Ux.Sz.Button, new(18, 10)); Ux.Btn(f, "Save", Ux.Kind.Grad, Keep_, true, Ux.Sz.Button, new(22, 10));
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
