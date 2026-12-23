using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What is behind the main menu: the Kestrel, adrift on the night side of a giant planet as the star comes up. Same sky, planet and ship as in the game.</summary>
public partial class MenuScene : Node3D
{
    public Camera3D Cam = null!; World _w = null!; SpaceView _space = null!; ShipView _ship = null!; Body _b = null!; readonly List<(DirectionalLight3D l, float e)> _lit = new(); ShaderMaterial _glare = null!; float _t; public Vector2 SunUv = new(0.8f, 0.4f); public float Light;
    /// <summary>The shot: system seed, distance in planet radii, camera yaw, pitch, roll, height of the star over the edge, ship x y z, ship yaw, pitch, roll, field of view, thrust. Set CB_MENU to 14 numbers to try another.</summary>
    static float[] K = { 23, 1.9f, 17, -6, -10, 1.3f, 11, -5.5f, -60, -42, 12, 14, 38, 5 };
    public override void _Ready()
    {
        if (OS.GetEnvironment("CB_MENU") is { Length: > 0 } e) K = e.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        _w = World.Create((ulong)K[0], "", false); _b = _w.Sys.Bodies.FirstOrDefault(b => b.Kind == BodyKind.Gas && b.Rings) ?? _w.Sys.Bodies[^1]; var s = _w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; s.Breakers[2].Closed = true; s.Rooms[7].Valve = 1; s.Rooms[7].Gas = 60; s.LightLevel = 100; for (int i = 0; i < 90; i++) _w.Tick();
        _space = new(); AddChild(_space); _space.Setup(_w); _ship = new ShipView { S = s }; AddChild(_ship);
        // Stage lighting for the ship: a hard warm edge from the star's side, and a little cold light on the side that faces us.
        void Lit(Vector3 from, string col, float e, bool sh) { var l = new DirectionalLight3D { LightColor = new(col), LightEnergy = e, ShadowEnabled = sh, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly }; AddChild(l); l.LookAtFromPosition(from, Vector3.Zero, Vector3.Up); _lit.Add((l, e)); } Lit(new(0.5f, 0.75f, -0.75f), "ffcf9c", 4.2f, true); Lit(new(-0.8f, 0.25f, 0.6f), "7f9fc0", 0.3f, false);
        _glare = new ShaderMaterial { Shader = Mats.Sh("glare"), RenderPriority = 5 }; AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(900, 900) }, Position = new(0, 0, -1000), MaterialOverride = _glare, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); _Process(0);
    }
    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.1); _t += dt; float Rd(int i) => Mathf.DegToRad(K[i]); var s = _w.Ships[0];
        // Drawn with the star straight ahead (-Z) and the planet below it. The star clears the edge in the first seconds, then hangs there.
        double rise = 1 - Math.Exp(-_t / 2.2), dist = _b.R * K[1], edge = Math.Asin(1 / K[1]), th = edge + Mathf.DegToRad((float)(-1.0 + (1.0 + K[5]) * rise)) + Math.Sin(_t * 0.02) * 0.004;
        var c = _w.BodyNow[_b.Id]; var sun = (_w.BodyNow[0] - c).Norm(); var up = sun.Perp(); var inv = Quat.Look(sun, up).Inv(); var eye = c - (sun * Math.Cos(th) - up * Math.Sin(th)) * dist;
        var q = new Quaternion(Vector3.Up, Rd(2) + Mathf.Sin(_t * 0.05f) * 0.012f) * new Quaternion(Vector3.Right, Rd(3) + Mathf.Sin(_t * 0.037f + 1) * 0.008f) * new Quaternion(Vector3.Back, Rd(4)); Cam.Transform = new Transform3D(new Basis(q), Vector3.Zero); Cam.Fov = K[12];
        var turn = new Quaternion(Vector3.Up, Rd(9) + _t * 0.006f) * new Quaternion(Vector3.Right, Rd(10) + Mathf.Sin(_t * 0.11f) * 0.02f) * new Quaternion(Vector3.Back, Rd(11) + Mathf.Sin(_t * 0.08f) * 0.03f); _ship.Transform = new Transform3D(new Basis(q * turn), q * (new Vector3(K[6], K[7], K[8]) + new Vector3(Mathf.Sin(_t * 0.06f) * 0.5f, Mathf.Sin(_t * 0.09f) * 0.25f, 0))) * new Transform3D(Basis.Identity, new(0, -1.2f, -3));
        s.Felt = new(0, 0, -K[13] * (1 + 0.05 * Math.Sin(_t * 1.7))); _ship.Sync(_w, dt, ""); _space.Sync(_w, eye, inv, Vector3.Zero, null, dt); _space.Env.AmbientLightEnergy = 0.12f; _space.Env.VolumetricFogEnabled = false;
        var sc = Cam.UnprojectPosition(new Vector3(0, 0, -1000)); var vs = GetViewport().GetVisibleRect().Size; SunUv = sc / vs; Light = Mathf.SmoothStep(0.4f, 4f, _t); _glare.SetShaderParameter(Sn.Of("a"), Light); foreach (var (l, e) in _lit) l.LightEnergy = e * (0.15f + 0.85f * Light);
    }
    /// <summary>Screen goes from black to the scene over this.</summary>
    public float Fade => 1 - Mathf.SmoothStep(0.05f, 1.6f, _t);
}

/// <summary>The name of the game, drawn as stencilled hull lettering. Units: x-height 10, stroke 2.2, baseline at 0, y up.</summary>
public partial class Wordmark : Control
{
    public const string Name_ = "coldblackinfinite"; const float S = 2.2f, G = 0.75f, Gap = 1.8f; float _u = 1, _x; public ShaderMaterial Mat = new() { Shader = Mats.Sh("wordmark") };
    static readonly Dictionary<char, float> W = new() { ['c'] = 8.4f, ['o'] = 9.8f, ['l'] = S, ['d'] = 9.8f, ['b'] = 9.8f, ['a'] = 9.8f, ['k'] = 9, ['i'] = S, ['n'] = 9.4f, ['f'] = 6.1f, ['t'] = 6.1f, ['e'] = 9.8f };
    public static float Units => Name_.Sum(c => W[c]) + Gap * (Name_.Length - 1);
    public override void _Ready() { Material = Mat; MouseFilter = MouseFilterEnum.Ignore; Resized += QueueRedraw; }
    Vector2 P(float x, float y) => new((_x + x) * _u, (14 - y) * _u);
    void Bar(float x0, float y0, float x1, float y1) { var a = P(x0, y1); DrawRect(new(a, P(x1, y0) - a), Colors.White); }
    /// <summary>A stroke through the points with its inner corners rounded off at radius r.</summary>
    void Line(float r, params float[] xy)
    {
        var p = new List<Vector2>(); int n = xy.Length / 2; Vector2 V(int i) => new(xy[i * 2], xy[i * 2 + 1]);
        for (int i = 0; i < n; i++) { if (i == 0 || i == n - 1) { p.Add(V(i)); continue; } var b = V(i); var a = b + (V(i - 1) - b).Normalized() * r; var c = b + (V(i + 1) - b).Normalized() * r; for (int k = 0; k <= 14; k++) { float t = k / 14f; var a1 = a.Lerp(b, 0.58f); var c1 = c.Lerp(b, 0.58f); p.Add(a.BezierInterpolate(a1, c1, c, t)); } }
        DrawPolyline(p.Select(v => P(v.X, v.Y)).ToArray(), Colors.White, S * _u, true);
    }
    public override void _Draw()
    {
        _u = Size.X / Units; _x = 0; const float h = S / 2, t = 10 - h, r = 3.35f;
        foreach (var ch in Name_)
        {
            float w = W[ch], m = w / 2, e = w - h;
            switch (ch)
            {
                case 'c': Line(r, w, t, h, t, h, h, w, h); break;
                case 'o': Line(r, m - G / 2, t, h, t, h, h, m - G / 2, h); Line(r, m + G / 2, t, e, t, e, h, m + G / 2, h); break;
                case 'l': Bar(0, 0, S, 14); break;
                case 'd': Bar(w - S, 0, w, 14); Line(r, w - S - G, t, h, t, h, h, w - S - G, h); break;
                case 'a': Bar(w - S, 0, w, 10); Line(r, w - S - G, t, h, t, h, h, w - S - G, h); break;
                case 'b': Bar(0, 0, S, 14); Line(r, S + G, t, e, t, e, h, S + G, h); break;
                case 'k': Bar(0, 0, S, 14); DrawColoredPolygon(new[] { P(S + G, 5), P(w - 3.1f, 10), P(w, 10), P(S + G + 3.1f, 5), P(w, 0), P(w - 3.1f, 0) }, Colors.White); break;
                case 'i': Bar(0, 0, S, 10); Bar(0, 11.8f, S, 14); break;
                case 'n': Bar(0, 0, S, 10); Line(r, S + G, t, e, t, e, 0); break;
                case 'f': Line(3.6f, w, 14 - h, h, 14 - h, h, 0); Bar(S + G, 10 - S, w, 10); break;
                case 't': Line(3.6f, h, 13, h, h, w, h); Bar(S + G, 10 - S, w, 10); break;
                case 'e': Line(r, w, h, h, h, h, t, e, t, e, 4.4f); Bar(S + G, 4.0f, w, 4.0f + 1.8f); break;
            }
            _x += w + Gap;
        }
    }
}

/// <summary>The menu itself: the same windows as in the game, but laid straight over the scene.</summary>
public partial class Ui
{
    Control _front = null!, _mid = null!; Wordmark _mark = null!; ColorRect _cursor = null!; TextureRect _scrim = null!; Theme _thFront = null!; ColorRect _dim = null!;
    /// <summary>Pages drawn straight over the picture: everything in the main menu, and the pause pages in a game.</summary>
    bool Front => M.W == null || Current is "pause" or "options" or "binds" or "help" or "death" or "host" or "hosting" or "playtest" or "rejoining"; bool InGame => M.W != null; bool List => Current is "main" or "pause" or "death"; float _page, _wide;
    void InitFront(Control mid)
    {
        _mid = mid; _front = new Control { MouseFilter = MouseFilterEnum.Ignore, Visible = false }; AddChild(_front); MoveChild(_front, 0); _front.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        _dim = new ColorRect { Color = new(0, 0, 0, 0.5f), MouseFilter = MouseFilterEnum.Ignore }; _front.AddChild(_dim); _dim.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); _scrim = new TextureRect { MouseFilter = MouseFilterEnum.Ignore, ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, Texture = new GradientTexture2D { Width = 256, Height = 4, Gradient = new Gradient { Colors = new[] { new Color(0, 0, 0, 0.92f), new Color(0, 0, 0, 0.8f), new Color(0, 0, 0, 0) }, Offsets = new[] { 0f, 0.55f, 1f } } } }; _front.AddChild(_scrim); _mark = new Wordmark(); _front.AddChild(_mark); _cursor = new ColorRect { Color = new("d4421f"), MouseFilter = MouseFilterEnum.Ignore, Visible = false }; _front.AddChild(_cursor);
        _thFront = MakeTheme(); _thFront.DefaultFont = Type.Menu; _thFront.DefaultFontSize = 17; var none = new StyleBoxEmpty(); none.SetContentMarginAll(4); none.ContentMarginLeft = 0; _thFront.SetStylebox("panel", "PanelContainer", new StyleBoxEmpty()); foreach (var s in new[] { "normal", "hover", "pressed", "disabled", "focus", "hover_pressed" }) _thFront.SetStylebox(s, "Button", none);
        _thFront.SetFontSize("font_size", "Button", 20); _thFront.SetColor("font_color", "Button", new("a9a596")); _thFront.SetColor("font_color", "LineEdit", Ink); foreach (var s in new[] { "font_hover_color", "font_focus_color", "font_pressed_color", "font_hover_pressed_color" }) _thFront.SetColor(s, "Button", Colors.White);
    }
    void Place()
    {
        var host = InHub ? _hubContent : Front ? _front : _mid; if (_panel.GetParent() != host) _panel.Reparent(host, false); _front.Visible = Front; _dim.Visible = InGame; _mark.Visible = !InGame; M.Hud.Visible = !Front && !InHub; _panel.Theme = InHub ? Ux.Theme : Front ? _thFront : null; _title.AddThemeColorOverride("font_color", Front ? Ink : Amber); _title.AddThemeFontOverride("font", Front ? Type.MenuHead : Type.Bold); _title.AddThemeFontSizeOverride("font_size", Front ? 34 : 32); _scroll.VerticalScrollMode = Front && List ? ScrollContainer.ScrollMode.Disabled : ScrollContainer.ScrollMode.Auto; _cursor.Visible = false; _panel.Modulate = new(1, 1, 1, Front ? 0 : 1); _page = 0; _foot.AddThemeConstantOverride("separation", Front ? 40 : 4); HubPlace(); TermPlace();
    }
    void FirstFocus(string keep = "") { if (!Front && !Pad.On || !Open || keep == "" && Current == "death") return; if (!Front && Views.FirstOrDefault(v => v.IsVisibleInTree()) is { } sv) { sv.GrabFocus(); return; } /* on a screen with squares, the controller starts in them */ /* whatever key was held at the moment of death must not press the button */ var all = Focusable(_panel).ToList(); if (keep == "") keep = Current switch { "new" => "Start game", "confirm" => "No", _ => "" }; (all.FirstOrDefault(c => keep != "" && c is Button b && b.Text == keep) ?? all.FirstOrDefault(c => c is Button { Disabled: false }) ?? all.FirstOrDefault())?.GrabFocus(); }
    static IEnumerable<Control> Focusable(Node n) { foreach (var c in n.GetChildren()) { if (c is Control { FocusMode: FocusModeEnum.All } k && k.IsVisibleInTree()) yield return k; foreach (var d in Focusable(c)) yield return d; } }
    void FrontProcess(float dt)
    {
        if (!Front) { _front.Visible = false; return; } var sz = Size; float L0 = 92; var sc = M.Menu; bool main = List; float ww = Mathf.Min(980, sz.X * 0.62f); _mark.Position = new(L0, sz.Y * 0.105f); _mark.Size = new(ww, ww / Wordmark.Units * 14);
        if (sc != null) { _mark.Mat.SetShaderParameter(Sn.Of("sun"), sc.SunUv); _mark.Mat.SetShaderParameter(Sn.Of("light"), sc.Light); }
        if (main) { _panel.CustomMinimumSize = new(_panel.CustomMinimumSize.X, 0); _panel.ResetSize(); } var ps = _panel.Size; float top = InGame ? sz.Y * 0.105f : _mark.Position.Y + _mark.Size.Y + 46; _panel.Position = new(L0, main ? sz.Y - 84 - ps.Y : top); if (!main && Current is not ("confirm" or "error")) _panel.CustomMinimumSize = new(_panel.CustomMinimumSize.X, sz.Y - top - 60); _page = Mathf.MoveToward(_page, 1, dt * 7); _panel.Modulate = new(1, 1, 1, _page);
        _wide = Mathf.MoveToward(_wide, main ? 0 : 1, dt * 5); _scrim.Modulate = new(1, 1, 1, Mathf.Lerp(0.55f, 1, _wide)); _scrim.Size = new(Mathf.Lerp(760, Mathf.Max(1150, _panel.CustomMinimumSize.X + 420), _wide), sz.Y);
        if (GetViewport().GuiGetFocusOwner() is { } f && _panel.IsAncestorOf(f)) { var r = f.GetGlobalRect(); bool big = r.Size.Y > 44; var to = new Rect2(r.Position.X - (big ? 24 : 12), r.Position.Y + (big ? 9 : 7), big ? 7 : 4, r.Size.Y - (big ? 18 : 14)); if (!_cursor.Visible) { _cursor.Position = to.Position; _cursor.Size = to.Size; _cursor.Visible = true; } float k = 1 - Mathf.Exp(-dt * 26); _cursor.Position = _cursor.Position.Lerp(to.Position, k); _cursor.Size = _cursor.Size.Lerp(to.Size, k); } else _cursor.Visible = false;
    }
    void FrontInput(InputEvent e)
    {
        if (!Open) return; if (!Front) { if (Pad.On && GetViewport().GuiGetFocusOwner() == null && (e.IsActionPressed("ui_down") || e.IsActionPressed("ui_up") || e.IsActionPressed("ui_left") || e.IsActionPressed("ui_right"))) FirstFocus("any"); return; }
        if (e is InputEventKey { Pressed: true, Echo: false, Keycode: Key.F11 }) { M.Set.Full = !M.Set.Full; M.Set.Apply(M); return; }
        if (e.IsActionPressed("ui_cancel") && !List) { GetViewport().SetInputAsHandled(); (_foot.GetChildren().OfType<Button>().LastOrDefault())?.EmitSignal(BaseButton.SignalName.Pressed); }
        else if (Current == "help" && (e.IsActionPressed("ui_down", true) || e.IsActionPressed("ui_up", true))) _scroll.ScrollVertical += e.IsAction("ui_down") ? 70 : -70;
        else if (GetViewport().GuiGetFocusOwner() == null && (e.IsActionPressed("ui_down") || e.IsActionPressed("ui_up"))) FirstFocus("any");
    }
    Button Big(string s, Action a) { var b = B(_body, s, a); b.AddThemeFontOverride("font", Type.MenuHead); b.AddThemeFontSizeOverride("font_size", 34); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; return b; }

    // ---- saves
    readonly Dictionary<string, (System.DateTime at, string who, string where)> _known = new();
    static List<string> Saves() => System.IO.Directory.GetFiles(Main.SaveDir, "*.json").OrderByDescending(System.IO.File.GetLastWriteTime).ToList();
    /// <summary>Who a save is, and how they are doing.</summary>
    (string who, string where) About(string f)
    {
        var at = System.IO.File.GetLastWriteTime(f); if (_known.TryGetValue(f, out var k) && k.at == at) return (k.who, k.where); (string, string) r;
        try { var w = World.Load(System.IO.File.ReadAllText(f)); var p = w.Players.FirstOrDefault(q => q.Key == M.MyKey) ?? w.Players[0]; var s = w.Mine(p); var at_ = s == null ? "No ship" : s.Dock == DockState.Docked && w.Site(s.DockedAt) is { } d ? $"Docked at {d.Name}" : $"Aboard the {s.Name}"; r = (p.Name, $"{at_}, day {(int)(w.Now / 86400) + 1}. {(p.Loan.Debt > 0 ? $"Debt {Cr(p.Loan.Debt)}" : "No debt")}{(w.Permadeath ? ". Permadeath" : "")}{(w.Players.Count > 1 ? $". {w.Players.Count} players" : "")}{(w.Debug ? ". Debug mode" : "")}"); }
        catch (Exception) { r = (System.IO.Path.GetFileNameWithoutExtension(f), "This save could not be read"); }
        _known[f] = (at, r.Item1, r.Item2); return r;
    }
    /// <summary>Something went wrong getting into a game: say what, and offer the way back.</summary>
    public void Failed(string title, Exception e) => Show("error", title, 760, 200, () => { Para(_body, e.Message); B((Container)_foot, "Back", MainMenu); });
    void LoadSave(string f) { var key = M.MyKey; M.Open(System.IO.Path.GetFileNameWithoutExtension(f), () => World.Load(System.IO.File.ReadAllText(f), true, key), f, null, e => Show("error", "This save could not be read", 760, 200, () => { Para(_body, e.Message); B((Container)_foot, "Back", MainMenu); })); }

    public void MainMenu()
    {
        M.ShowMenu(); Show("main", "", 560, 0, () =>
        {
            var saves = Saves(); if (saves.Count > 0) { Big("Continue", () => LoadSave(saves[0])); var (who, where) = About(saves[0]); var l = L(_body, $"{who}. {where}", new("a9a596"), 14); l.CustomMinimumSize = new(0, 40); l.VerticalAlignment = VerticalAlignment.Top; }
            Big("New game", NewGame); if (saves.Count > 0) Big("Load game", LoadGame); Big("Multiplayer", Multi); Big("Settings", () => Options(MainMenu)); Big("Controls", () => Help(MainMenu)); Big("Quit", () => GetTree().Quit());
        });
    }
    void LoadGame() => Show("load", "Load game", 820, 0, () =>
    {
        var saves = Saves(); if (saves.Count == 0) { MainMenu(); return; }
        foreach (var f in saves) { var (who, where) = About(f); var r = Row(); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", -2); r.AddChild(v); var b = B(v, who, () => LoadSave(f)); b.AddThemeFontOverride("font", Type.MenuHead); b.AddThemeFontSizeOverride("font_size", 25); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; L(v, where, new("a9a596"), 14); var d = L(r, System.IO.File.GetLastWriteTime(f).ToString("d MMM, HH:mm"), Dim, 14, false, 150); d.SizeFlagsVertical = SizeFlags.ShrinkCenter; B(r, "Delete", () => Confirm("Delete this save?", $"{who}. {where}. This cannot be undone.", () => { System.IO.File.Delete(f); LoadGame(); }, LoadGame)).SizeFlagsVertical = SizeFlags.ShrinkCenter; _body.AddChild(new Control { CustomMinimumSize = new(0, 14) }); }
        B((Container)_foot, "Back", MainMenu);
    });
    void NewGame()
    {
        var name = "Hauler"; var seed = Roll(); bool perm = false, debug = false; static string Roll() => (Random.Shared.Next(1000000)).ToString(); static ulong Num(string t) => ulong.TryParse(t, out var v) ? v : Rng.Hash(0, t);
        Show("new", "New game", 720, 0, () =>
        {
            Label sys = null!; void Tell() { var s = StarSystem.Generate(Num(seed)); int n = s.Bodies.Count(b => b.Parent == 0), m = s.Bodies.Count(b => b.Parent > 0); sys.Text = $"{s.Name}: {n} planets, {(m == 1 ? "1 moon" : m + " moons")}, {s.Sites.Count(x => x.Def == "station")} stations"; }
            LineEdit In(Container r, string label, string v, Action<string> a) { L(r, label, new("a9a596"), 16, false, 130); var l = new LineEdit { Text = v, CustomMinimumSize = new(270, 0), MaxLength = 24 }; l.AddThemeFontOverride("font", Type.Menu); l.AddThemeFontSizeOverride("font_size", 20); l.TextChanged += t => a(t); r.AddChild(l); return l; }
            In(Row(), "Name", name, t => name = t); _body.AddChild(new Control { CustomMinimumSize = new(0, 6) }); var r2 = Row(); var se = In(r2, "Seed", seed, t => { seed = t; Tell(); }); _body.AddChild(new Control()); B(r2, "Randomize", () => { seed = Roll(); se.Text = seed; Tell(); });
            var r3 = Row(); L(r3, "", null, 16, false, 130); sys = L(r3, "", Ink, 15); Tell(); _body.AddChild(new Control { CustomMinimumSize = new(0, 10) }); Tick(_body, "Permadeath (the save is deleted when you die)", perm, v => perm = v); Tick(_body, "Debug mode (no debt, and ` or F1 opens a console for cheat commands)", debug, v => debug = v); _body.AddChild(new Control { CustomMinimumSize = new(0, 22) });
            Big("Start game", () => { var nm = name.Trim() == "" ? "Hauler" : name.Trim(); var file = string.Concat(nm.Where(char.IsLetterOrDigit)); int i = 1; string path; do path = System.IO.Path.Combine(Main.SaveDir, $"{(file == "" ? "save" : file)}-{i++}.json"); while (System.IO.File.Exists(path)); ulong sd = Num(seed); M.Open($"{nm}, a new life", () => World.Create(sd, nm, perm, debug), path, () => M.SaveNow()); });
            B((Container)_foot, "Back", MainMenu);
        });
    }
}
