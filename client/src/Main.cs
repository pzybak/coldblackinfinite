using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Runs the local server, gathers input, and draws the latest state. It never changes the game except by submitting commands.</summary>
public partial class Main : Node3D
{
    public World? W; public Player P => Local.Of(W!); public static string Me => Local.Id; public Sfx Snd = null!; public Hud Hud = null!; public Ui Ui = null!; public Wake Lids = null!; public Loading Curtain = null!; public Pad Pad = null!; /* pictures: wake up as a new player does */ public static bool WakeNow; public Settings Set = Settings.Load();
    Camera3D _cam = null!; string _camFrame = ""; /* the frame the camera was last put in */ SpotLight3D _lamp = null!; readonly ShipsHeard _heard = new(); readonly Drill _drill = new(); readonly Pistol _pistol = new(); readonly List<(GameEvent e, float t)> _unheard = new(); bool _click, _clickWas; ulong _startFrame; Pistol.Spring _punch; int _magWas; float _gunCool; readonly Torch _torch = new(); readonly Carry _carry = new(); readonly InHand _inHand = new(); OmniLight3D _fill = null!; SpaceView? _space; GroundView? _ground; AirView? _air; readonly Dictionary<string, ShipView> _ships = new(); readonly Dictionary<string, SiteView> _sites = new(); Node3D _world = null!; ShaderMaterial _post = null!; ColorRect _postRect = null!;
    double _acc; Vector2 _look; public Vector2 Stick; public Vector2 Free; public double Throttle; float _sleep, _hurt, _bob, _shake, _term; string _savePath = ""; /* the file this game saves to, or "" (a joined game) */ public string SavePath => _savePath; double _autosave; public bool Playing, Paused; public MenuScene? Menu; Tester? _test;
    class Snap { public string Frame = ""; public D3 Eye; public Quat View; public Dictionary<string, (D3 p, Quat r)> Rel = new(); } Snap _a = new(), _b = new();
    public static string SaveDir => ProjectSettings.GlobalizePath("user://saves"); public static string CodeDir => ProjectSettings.GlobalizePath("user://code");

    public override void _Ready()
    {
        AddChild(new Art()); ItemArt.Warm(); System.IO.Directory.CreateDirectory(SaveDir); System.IO.Directory.CreateDirectory(CodeDir); _world = new(); AddChild(_world); _cam = new Camera3D { Near = 0.04f, Far = 260000, Fov = Set.Fov }; AddChild(_cam); _cam.MakeCurrent();
        _lamp = new SpotLight3D { SpotRange = 28, SpotAngle = 40, SpotAngleAttenuation = 1.1f, LightEnergy = 5.5f, LightColor = new("f2f0e4"), ShadowEnabled = true, Position = new(0.16f, -0.12f, 0), Visible = false, LightVolumetricFogEnergy = 0.7f }; _cam.AddChild(_lamp); _fill = new OmniLight3D { OmniRange = 2.6f, LightEnergy = 0.05f, LightColor = new("8fb0c0") }; _cam.AddChild(_fill); _cam.AddChild(_torch); _cam.AddChild(_carry); _cam.AddChild(_inHand); _cam.AddChild(_drill); _cam.AddChild(_pistol); foreach (var l in new Light3D[] { _lamp, _fill }) l.LightCullMask &= ~(1u << 10); Snd = new(); _pistol.Cue = c => { if (c == "tink") Snd.Play("tink" + GD.RandRange(0, 2), 0.35f, 1, bus: "Guns"); else Snd.Play(c, c == "magdrop" ? 0.45f : 0.8f, 1, bus: "Guns"); }; StationView.Sound = (n, v) => Snd.Play(n, v); AddChild(Snd);
        var pl = new CanvasLayer { Layer = 1 }; AddChild(pl); _post = new ShaderMaterial { Shader = Mats.Sh("post") }; _postRect = new ColorRect { Material = _post, MouseFilter = Control.MouseFilterEnum.Ignore }; _postRect.SetAnchorsPreset(Control.LayoutPreset.FullRect); pl.AddChild(_postRect);
        var hl = new CanvasLayer { Layer = 2 }; AddChild(hl); Lids = new Wake(); hl.AddChild(Lids); Hud = new Hud { M = this }; hl.AddChild(Hud); Ui = new Ui { M = this }; hl.AddChild(Ui); hl.AddChild(new RadioOver { M = this }); hl.AddChild(new FocusRing()); var cl = new CanvasLayer { Layer = 3 }; AddChild(cl); Curtain = new Loading(); cl.AddChild(Curtain); Pad = new Pad { M = this }; AddChild(Pad); Set.Apply(this); GetTree().AutoAcceptQuit = false;
        var args = OS.GetCmdlineUserArgs(); if (args.Length > 0 && args[0] == "--tour") { _test = new Tester { M = this, Dir = args.Length > 1 ? args[1] : "/tmp", Only = args.Length > 2 ? args[2] : "" }; AddChild(_test); return; } Ui.MainMenu();
    }
    public override void _Notification(int what) { if (what == NotificationWMCloseRequest) { StopHosting(); SaveNow(); Drop(); GetTree().Quit(); } }

    /// <summary>Puts the menu scene up, unless it already is.</summary>
    public void ShowMenu() { if (Menu != null || W != null) return; Menu = new MenuScene { Cam = _cam }; _world.AddChild(Menu); Snd.Quiet(); }
    public void Start(World w, string path, string me = "")
    {
        _startFrame = Engine.GetProcessFrames();
        if (me != "") Local.Id = me;
        else
        {   // whoever of the people in this save sits here; a permadeath game others still live in gets somebody new
            if (w.Players.Count == 0) w.Connect(w.Join(Set.Name, Id.Id), true); Local.Id = (w.Players.FirstOrDefault(p => p.Online) ?? w.Players[0]).Id; if (w.Permadeath && w.Who(Local.Id) is { Dead: true } gone && w.Players.Count > 1) { gone.Key = ""; w.Connect(gone, false); var p = w.Join(gone.Name, Id.Id); w.Connect(p, true); Local.Id = p.Id; }
        }
        w.Viewer = Local.Id; w.Look(); _shown = w.SysHere; Menu = null; _cam.Fov = Set.Fov;
                foreach (var c in _world.GetChildren()) c.QueueFree(); _ships.Clear(); _sites.Clear(); _people.Clear(); _fly = null; W = w; _savePath = path; _space = new(); _world.AddChild(_space); _space.Setup(w); _ground = new(); _world.AddChild(_ground); _ground.Setup(w, _space); _air = new(); _world.AddChild(_air); _air.Setup(w, _space, _ground); Playing = true; Paused = false; _acc = 0; _a = _b = Take(); _slot = P.Slot; Throttle = 0; Stick = Free = default; _sleep = 1; _autosave = 60; W.Events.Clear(); Hud.Forget(); Ui.Talk.Clear(); Ui.Trying = ""; Ui.ResetConsole(); Ui.Current = ""; Ui.Close(); Set.Apply(this); Capture(true);
                Lids.T = WakeNow || !P.Loan.Said.Contains("wake") && P.Loan.Shown.Count == 0 && P.Loan.Debt > 0 && !P.Seated ? 0 : -1; WakeNow = false;   // somebody new comes to in the cold
        ShipView.CabinTint = new(Settings.Tints[Set.Tint].col); _radio.Clear(); _warmT = 0; _warmN = 0; _smooth = _most = _bare = 0;
    }
    public void SaveNow() { if (W == null || _savePath == "" || !Playing) return; if (W.Permadeath && P.Dead && W.Players.Count == 1) { System.IO.File.Delete(_savePath); return; } var t = _savePath + ".tmp"; System.IO.File.WriteAllText(t, W.Save()); System.IO.File.Move(t, _savePath, true); }
    public void Leave() { StopHosting(); SaveNow(); Drop(); W = null; Clear(); Ui.MainMenu(); }
    public void Send(Cmd c) { if (Remote) Join!.R!.Send(c); else W?.Submit(Me, c); }
    /// <summary>The mouse has been let go of with its key, so it can leave the window while the game runs on. A click in the window or the key again takes it back; `_took` keeps that click from also firing what is in the hand.</summary>
    public bool Loose; bool _took;
    void Free_(bool on) { Capture(!on); Loose = on; if (on) { Stick = default; Hud.Msg($"Mouse free. Click, or {Binds.Label("mouse")}, to look round again"); } else _took = true; }
    bool Took() { if (_took && Input.GetMouseButtonMask() == 0) _took = false; return _took || Loose; }
    public void Capture(bool on) { Loose &= !on; SetMouse(on); }
    void SetMouse(bool on) => Input.MouseMode = on && _test == null ? Input.MouseModeEnum.Captured : Input.MouseModeEnum.Visible;

    /// <summary>How far off places on the ground are drawn, m.</summary>
    const double PlaceSeen = 5000;
    Snap Take()
    {
        var s = new Snap { Frame = P.Frame, Eye = Remote ? P.Eye + Join!.R!.Slip : P.Eye, View = P.View }; var (fp, _, fr, _) = W!.FramePose(P.Frame); var inv = fr.Inv(); var eye = fp + fr * P.Eye;
        bool fell = FellIn(); foreach (var x in W.Ships) if ((!x.Destroyed || fell && x.Id == P.Frame) /* lost to the Anchor, she is still round the crew while they fall */ && x.SysId == W.SysHere && (x.Dock != DockState.Stored || x.Id == P.Frame) /* in storage, out of sight */ && (x.Pos - eye).Length < 60000) s.Rel[x.Id] = (inv * (x.Pos - fp), inv * x.Rot); foreach (var x in W.Sys.Sites) { var p = W.SiteNow[x.Id].pos; if ((p - eye).Length < 60000) s.Rel[x.Id] = (inv * (p - fp), inv * W.SiteRot(x)); } foreach (var x in W.PlacesAround(eye, PlaceSeen)) { var (pp, _, pr, _) = W.FramePose(x.Id); if ((pp - eye).Length < PlaceSeen) s.Rel[x.Id] = (inv * (pp - fp), inv * pr); } return s;
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (W == null || !Playing) return; if (e is InputEventMouseMotion m && !Ui.Open && (Input.MouseMode == Input.MouseModeEnum.Captured || _test != null))
        {
            var d = m.Relative * 0.0022f * Set.Sens; if (Set.InvertY) d.Y = -d.Y; if (P.Seated) { if (Looking) Free = new(Mathf.Clamp(Free.X - d.X, -2.2f, 2.2f), Mathf.Clamp(Free.Y - d.Y, -1, 1.2f)); else Stick = (Stick + d * 1.1f).LimitLength(1); } else if (!P.AtTerminal) _look -= d;
        }
        if (Loose && !Ui.Open && e is InputEventMouseButton { Pressed: true } lb) { if (lb.ButtonIndex is MouseButton.Left or MouseButton.Right or MouseButton.Middle) Free_(false); return; }
        if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.WheelUp or MouseButton.WheelDown } wh && !Ui.Open && !P.Seated && !P.AtTerminal && !P.Dead) { Cycle(wh.ButtonIndex == MouseButton.WheelUp ? -1 : 1); return; }
        bool pad = e is InputEventJoypadButton; if (e is not (InputEventKey { Pressed: true } or InputEventMouseButton { Pressed: true } or InputEventJoypadButton { Pressed: true })) return; var k = e as InputEventKey;
        if (P.AtTerminal) { if (k != null) { TermKey(k); GetViewport().SetInputAsHandled(); } return; }
        if (k is { Echo: true } || pad && Ui.Open) return; var c = P.Seated ? Binds.Ctx.Seat : Binds.Ctx.Foot; var hits = Binds.Hits(e, c); var key = k == null ? Key.None : k.PhysicalKeycode != Key.None ? k.PhysicalKeycode : k.Keycode; if (FallKey(key, e)) return;
        if (hits.Contains("note") && !Ui.Is("jot") && !Ui.Is("chat")) { Ui.TakeNote(); return; } if (P.Asleep && !Ui.Open && hits.Contains("use")) { Send(new CItem("wake")); _fUsed = true; return; }
        if (Ui.Open) { if (k != null && Ui.HubKey(key)) return; if (k != null && Ui.TermKey(key)) return; if (k != null && Ui.SlotKey(key)) return; if (Ui.HubHit(hits)) return; if (key == Key.Escape || hits.Contains("pack") || hits.Any(h => h is "map" or "map_s" or "stars") && Ui.Current is "nav" or "plan" or "stars" || hits.Contains("contracts") && Ui.Current == "contracts" || hits.Contains("trades") && Ui.Current == "trades") Ui.Close(); return; } if (P.Dead) return;
        if (key == Key.Escape) { Ui.Pause(); return; } if (key is Key.Quoteleft or Key.F1 && W.Debug) { Ui.Console(); return; }
        foreach (var h in hits) Do(h, pad);
    }
    /// <summary>One job, asked for by a key, mouse button or controller button.</summary>
    void Do(string job, bool pad)
    {
        switch (job)
        {
            case "pack": Ui.HubGo(Ui.HubTabs.Any(t => t.id == Ui.HubLast) ? Ui.HubLast : "pack"); break; case "chat" when Shared || Hosting: Ui.Chat(); break; case "players" when Shared || Hosting: Ui.Players(); break; case "syndicate" when !Alone: Ui.Syndicate(); break; case "synchat" when Shared || Hosting: Ui.SynChat(); break; case "map" or "map_s": if (Ui.InStation) Ui.Plan(); else Ui.Nav(); break; case "contracts": Ui.Contracts(); break; case "stars": Ui.Stars(); break; case "trades": Ui.Trades(); break;
            case "save": if (Remote) Hud.Msg("The server saves this game"); else { SaveNow(); Hud.Msg("Saved"); } break; case "full": Set.Full = !Set.Full; Set.Apply(this); break;
            case "mouse": Free_(!Loose); break;
            case "lamp": _lamp.Visible = !_lamp.Visible; Send(new CItem("lamp", "", _lamp.Visible ? 1 : 0)); Snd.Play("switch", 0.5f, 1.2f); break; case "suit": Send(new CItem("suit")); break; case "reload": Send(new CItem("reload")); break; case "boots": Send(new CItem("boots")); break;
            case var s when s.StartsWith("slot"): Hold(s[4] - '1'); break; case "next": Cycle(1); break; case "prev": Cycle(-1); break;
            case "rollleft" or "rollright" when pad && P.Walking: Cycle(job == "rollright" ? 1 : -1); break;   // on the floor the shoulder buttons choose what is in hand
            case "stand": Send(new CShip("stand")); Free = Stick = default; _fUsed = true; break; case "assist": Send(new CShip("assist")); Snd.Play("click"); break; case "cruise": Send(new CShip("super")); break; case "stop": Throttle = 0; break;
            case "clearance": Send(new CShip("dock")); break; case "launch": Send(new CShip("launch")); break; case "approach": Auto(1); break; case "dockauto": Auto(2); break; case "holdauto": Auto(3); break; case "landauto": Auto(4); break; case "jumpauto": Auto(5); break; case "followauto": Auto(6); break; case "jumpdrive": Send(new CShip("jump")); Snd.Play("click"); break; case "gear": Send(new CShip("gear")); Snd.Play("click"); break; case "autooff": Auto(0); break;
            case "lock": Send(new CGun("ahead")); Snd.Play("click"); break; case "turret": if (W!.RoomOf(P).ship is { } ts) { Send(new CGun("turret", "", ts.Turret == 0 ? 1 : 0)); Snd.Play("click"); } break;
            case "tow": Ui.Confirm("Call for a tow?", $"Ansel Freight will deliver the ship to the nearest station. {World.RescueFee} cr is added to your debt.", () => Send(new CShip("tow"))); break;
        }
    }
    /// <summary>Where the eyes go to use a terminal: in front of its screen, whichever ship or wreck it is in.</summary>
    (Vector3 at, Vector3 face) TermView(World w, string frame)
    {
        if (frame.StartsWith(World.ModuleTerm) && w.TermModule(P) is { } bm) { var r = new Basis(Vector3.Up, bm.Turn * Mathf.Pi / 2); return (bm.Pos.V() + r * new Vector3(0, 1.16f, 0.35f), r * Vector3.Back); }   /* a base computer: its screen, in the ground frame the player stands in */
        var def = frame.StartsWith("ship") ? w.Ship_(frame)?.Def ?? StructureDef.Kestrel : w.Site(frame) is { } site ? w.DefOf(site) : null; var f = def?.Fixtures.FirstOrDefault(x => x.Kind == Fx.Terminal && x.Idx == P.TermIdx) ?? def?.Fixtures.FirstOrDefault(x => x.Kind == Fx.Terminal);
        if (f == null) return (new Vector3(0, 1.16f, -10.43f), Vector3.Back); var c = f.Box.Center; var face = f.Face.V(); return (new Vector3((float)c.X, (float)f.Box.Min.Y + 1.16f, (float)c.Z) + (frame.StartsWith("ship") ? Vector3.Zero : face * 0.12f), face);
    }
    Sc _scWas; string _scShip = ""; float _fovKick; float _eyeH = -1; Vector3 _setP, _setEye; Quaternion _setQ = Quaternion.Identity, _setView = Quaternion.Identity; float _setT; string _setFrame = ""; bool _setWalk; D3 _setUp;
    int _slot; bool _stale, _fUsed; /* F that stood up or woke is not also "use" until it is let go */ /// <summary>Takes a quick slot in hand.</summary>
    /// <summary>The next or previous quick slot.</summary>
    public int Slot => _slot;
    public void Cycle(int d) { if (W == null || P.Seated || P.AtTerminal || P.Dead || Ui.Open) return; Hold(_slot < 0 ? (d > 0 ? 0 : 8) : (_slot + d + 9) % 9); }
    void Hold(int i) { if (i == _slot) i = -1; /* the same number again puts it away */ Snd.Play("click", 0.25f, 1.4f, true); _slot = i; Hud.Flash(); }
    /// <summary>The mouse looks round the cockpit: when asked to, and while the autopilot is flying somewhere, so a nudge cannot switch it off.</summary>
    bool Looking => Binds.Held("look", true) || P.Seated && W!.RoomOf(P).ship is { Autopilot: 1 or 2 };
    public void Auto(int m) { Throttle = 0; Stick = default; Send(new CShip("auto", m)); Snd.Play("click"); }
    void TermKey(InputEventKey k)
    {
        if (Ui.Open) { if (k.Keycode == Key.F2 || k.Keycode == Key.Escape) Ui.Close(); else Ui.BenchKey(k); return; } if (k.Keycode == Key.Escape) { Send(new CLeaveTerminal()); return; } if (k.Keycode == Key.F2) { if (P.TermAt.StartsWith("ship") || P.TermAt.StartsWith(World.ModuleTerm)) Ui.Workbench(); else Hud.Msg("No service port on this one. Use what it gives you"); return; }
        ushort c = k.Keycode is Key.Enter or Key.KpEnter ? (ushort)10 : k.Keycode == Key.Backspace ? (ushort)8 : k.Unicode is >= 32 and < 127 ? (ushort)k.Unicode : (ushort)0; if (c != 0) { Send(new CKey(c)); Snd.Play("key", 0.5f); }
    }

    MoveInput Gather()
    {
        if (Curtain.On) { _look = default; return default; }   // nothing to steer with until there is something to see
        static float K(string a, string b) => Binds.Axis(a, b); var l = _look; _look = default; if (!Binds.Held("use") && !Binds.Held("stand", true)) _fUsed = false; bool took = Took(), click = Binds.Held("fire") && !took || !Ui.Open && Input.GetJoyAxis(Pad.Dev, JoyAxis.TriggerRight) > 0.5f; if (P.Seated && !Ui.Open && !Binds.Held("look", true)) { _stale = true; _click = false; return new MoveInput { Fire = Binds.Held("guns", true) && !(took && Input.GetMouseButtonMask() != 0), Alt = Binds.Held("rockets", true) && !(took && Input.GetMouseButtonMask() != 0) }; }   /* the trigger in the seat works the ship's guns */ if (Ui.Open || P.AtTerminal || P.Seated) { _stale = true; _click = false; return default; } _stale &= click; _click = click && !_stale; /* a click that began in a menu is not for the world */ bool fl = !P.Walking;
        var ls = Pad.Stick(false); var mi = new MoveInput(Math.Clamp(K("left", "right") + ls.X, -1, 1), fl ? K("crouch", "jump") : 0, Math.Clamp(K("forward", "back") + ls.Y, -1, 1), fl ? K("rollleft", "rollright") : 0, l.X, l.Y, Binds.Held("run"), fl ? Binds.Held("run") : Binds.Held("crouch"), Binds.Held("jump"), Binds.Held("use") && !_fUsed, Binds.Held("alt") || Input.GetJoyAxis(Pad.Dev, JoyAxis.TriggerLeft) > 0.5f, click && !_stale, _slot < 0 ? 10 : _slot + 1);
        if (Lids.Busy) { float look = Lids.T < Wake.Look ? 0 : Mathf.Clamp((Lids.T - Wake.Look) / 2.5f, 0, 1) * 0.6f; mi = new MoveInput(0, 0, 0, 0, mi.LookX * look, mi.LookY * look, false, false, false, false, false); }   // waking: the eyes first, then the head, then the body
        return mi;
    }
    void FlyInput(float dt)
    {
        static float K(string a, string b) => Binds.Axis(a, b, true); static float J(JoyAxis a) { var v = Input.GetJoyAxis(Pad.Dev, a); return Mathf.Abs(v) < 0.12f ? 0 : v; }
        bool ui = Ui.Open; var ship = W!.RoomOf(P).ship; if (!ui) { Throttle = Math.Clamp(Throttle + (K("throttledown", "throttleup") + Pad.Throttle()) * dt * 0.7, ship is { Super: Sc.On } ? 0 : -0.5, 1); } Stick = Stick.MoveToward(Vector2.Zero, dt * (0.35f + Stick.Length() * 0.5f)); if (!Looking) Free = Free.Lerp(Vector2.Zero, Mathf.Min(1, dt * 6));
        static float C(float v) => Mathf.Sign(v) * v * v; float jx = J(JoyAxis.LeftX), jy = J(JoyAxis.LeftY), jr = Looking ? 0 : J(JoyAxis.RightX), jp = Looking ? 0 : J(JoyAxis.RightY) * (Set.InvertY ? -1 : 1), mx = C(Stick.X), my = C(Stick.Y), keyYaw = ui ? 0 : K("yawright", "yawleft"), yaw = keyYaw, roll = 0; if (Set.MouseRoll) roll = -mx; else { yaw -= mx; roll = ui ? 0 : K("rollright_s", "rollleft_s"); }
        if (ship is { Autopilot: > 0 }) Throttle = 0; var f = new CFly(Throttle, ui ? 0 : Mathf.Clamp(K("strafeleft", "straferight") + jx, -1, 1), ui ? 0 : Mathf.Clamp(K("down", "up") - jy, -1, 1), Mathf.Clamp(-my - jp, -1, 1), Mathf.Clamp(yaw - jr, -1, 1), Mathf.Clamp(roll, -1, 1));   /* a controller flies as most space games do: the right stick points the nose, the left slides the ship about, the bumpers roll, the triggers set the throttle */ if (Remote) _fly = f; else Send(f);
    }

    public void Advance(double dt) { if (Remote) { AdvanceRemote(dt); return; } _acc += dt; int n = 0; while (_acc >= World.Dt && n++ < 8) { Srv?.Before(); if (_test is not { Real: false }) Send(new CInput(Gather())); else _test.Input(); W!.Tick(); Srv?.After(); _acc -= World.Dt; _a = _b; _b = Take(); Events(); } if (n >= 8) _acc = 0; }
    public override void _Process(double delta)
    {
        // paused alone, everything stands still: the engine's own clock drives the shaders, particles and tweens
        delta = Tick_(); bool still = Stopped && Playing && W != null; if (still != _still) { _still = still; Engine.TimeScale = still ? 0 : 1; Snd.Hold(still); _fresh = true; }
        Network((float)Math.Min(delta, 0.5)); if (W == null || !Playing) { _post.SetShaderParameter(Sn.Of("fade"), Menu?.Fade ?? 0); foreach (var n in new[] { "hurt", "blur", "suffocate", "cold", "visor" }) _post.SetShaderParameter(n, 0f); Snd.Quiet(); return; } var dt = (float)Math.Min(delta, 0.1);
        if (!Stopped && !Ui.Open && !Curtain.On) { var pl = Pad.Look(dt, Set.PadSens); if (Set.InvertY) pl.Y = -pl.Y; if (P.Seated) { if (Looking) Free = new(Mathf.Clamp(Free.X - pl.X, -2.2f, 2.2f), Mathf.Clamp(Free.Y - pl.Y, -1, 1.2f)); } else if (!P.AtTerminal && !P.Dead) _look -= pl; }   // the right stick, every frame
        if (!Stopped) { if (!Holding) { if (P.Seated && _test is not { Real: false }) FlyInput(dt); long a0 = GC.GetAllocatedBytesForCurrentThread(), t1 = System.Diagnostics.Stopwatch.GetTimestamp(); Advance(dt); TickMs = System.Diagnostics.Stopwatch.GetElapsedTime(t1).TotalMilliseconds; TickAlloc = GC.GetAllocatedBytesForCurrentThread() - a0; } if (!Curtain.On) Lids.Step(dt); } Warm(dt); if (W == null) return; if (!Stopped && (_autosave -= dt) < 0) { _autosave = 120; SaveNow(); }
        if (Stopped) { if (!_fresh) return; _fresh = false; dt = 0; _cam.Fov = Set.Fov; }
        long d0 = GC.GetAllocatedBytesForCurrentThread(); var t0 = System.Diagnostics.Stopwatch.GetTimestamp(); Draw(dt); DrawMs = System.Diagnostics.Stopwatch.GetElapsedTime(t0).TotalMilliseconds; DrawAlloc = GC.GetAllocatedBytesForCurrentThread() - d0;
    }
    /// <summary>Alone, the world waits behind the loading screen; with others it cannot.</summary>
    bool Holding => Curtain.On && !Remote;
    float _warmT; int _warmN, _smooth, _most, _bare;
    /// <summary>Behind the loading screen, the first frames build the ship and the place and compile what they need; it lifts once a dozen frames in a row come quickly, or after twelve seconds whatever happens.</summary>
    void Warm(float dt)
    {
        GroundView.Rush = Curtain.On; if (!Curtain.On || !Playing || W == null) return; _warmT += dt; _warmN++; _smooth = dt < 0.07f ? _smooth + 1 : 0; int left = _warmN < 6 ? 1 : GroundView.Busy; if (left > 0) _most = Math.Max(_most, left); else _bare++; if (left > 0) _bare = 0;
        Curtain.Step(_warmN < 8 ? "Building the ship" : left > 0 ? "Shaping the ground" : "Warming up", left > 0 ? 0.55f + 0.35f * (1 - left / (float)Math.Max(1, _most)) : 0.9f + 0.1f * Mathf.Min(1, _smooth / 12f));
        if (_warmN > 20 && _smooth >= 12 && _bare > 10 || _warmT > 20) { Curtain.End(); if (System.Environment.GetEnvironmentVariable("CBI_WARM") != null) GD.Print($"warm {_warmT:0.0} s, {_most} pieces of ground, {GroundView.Busy} left"); }   /* the ground under her too, to its last piece: a moon was seen being put together */
    }
    /// <summary>Puts the loading screen up, makes or reads the world away from the screen's thread, and starts it.</summary>
    public async void Open(string what, Func<World> make, string path, Action? after = null, Action<Exception>? fail = null)
    {
        if (Curtain.On) return; Curtain.Begin(what); Curtain.Step("Getting ready", 0.05f); fail ??= e => Ui.Failed("This game could not be started", e); for (int i = 0; i < 2; i++) await ToSignal(GetTree(), SceneTree.SignalName.ProcessFrame);   // drawn before the work starts
        World w; try { Curtain.Step(path == "" ? "Charting the system" : "Reading the save", 0.2f); w = await System.Threading.Tasks.Task.Run(make); } catch (Exception e) { Curtain.End(); GD.PushError(e.ToString()); fail?.Invoke(e); return; }
        Curtain.Step("Building the ship", 0.45f); try { Start(w, path); after?.Invoke(); } catch (Exception e) { GD.PushError(e.ToString()); Curtain.End(); W = null; Clear(); fail(e); }
    }
    bool _still, _fresh; long _at; /// <summary>Seconds since the last frame, whether or not the game stands still. Menus run on this.</summary>
    public double Real; double Tick_() { var n = System.Diagnostics.Stopwatch.GetTimestamp(); Real = _at == 0 ? 0 : (n - _at) / (double)System.Diagnostics.Stopwatch.Frequency; _at = n; return Engine.TimeScale == 1 ? GetProcessDeltaTime() : Real; }
    /// <summary>A setting changed, so a paused picture has to be drawn again.</summary>
    public void Freshen() => _fresh = true;
    public double DrawMs;
    /// <summary>The last frame's time and allocation in the world's ticks and in our drawing: for the frame-time tests (`tools/shots.sh OUT perf-`).</summary>
    public double TickMs; public long TickAlloc, DrawAlloc;
    void Events()
    {
        foreach (var e in W!.Events)
        {
            if (e.Kind == "burst") { if (_sites.TryGetValue(e.Who, out var bv) && bv is WreckView wv) wv.Burst((int)e.V, e.Text); if (P.Frame == e.Who) { _shake = Mathf.Max(_shake, 0.7f); Snd.Play("boom", 0.6f, 1.6f); Snd.Play("spray", 0.9f, 0.8f); } continue; }
            if (Combat(e)) continue;   /* ship guns, hits and losses: client/src/MainGuns.cs */ if (e.Kind == "shot") { Heard(e); continue; } if (e.Who != Me && e.Kind is not ("crash" or "boom" or "docked" or "door" or "pump") && !(e.Kind == "vented" && e.Who == P.Frame) && !(e.Kind is "land" or "gear" or "liftoff" or "touch" && W.RoomOf(P).ship?.Id == e.Who)) continue;
            switch (e.Kind)
            {
                case "title": Ui.Title(); Snd.Play("cash", 0.8f, 0.8f, true); break; case "signal": Hud.Found(e.V == 0 ? 4 : 5, e.Text); Snd.Play("discover", 0.4f, e.V == 0 ? 0.75f : 1.1f, true); break; case "discover": Hud.Found((int)e.V, e.Text); Snd.Play("discover", e.V == 0 ? 0.55f : 0.35f, e.V == 0 ? 1 : 1.25f, true); break; case "charted": Hud.Found(3, e.Text); Snd.Play("discover", 0.6f, 0.9f, true); break; case "term": Snd.Play("cash", 0.6f, 1, true); break; case "radio": _radio.Enqueue(e.Text); break; case "slot": _slot = (int)e.V; Hud.Flash(); break; case "msg" when e.Text.Contains(" now counts you "): break;   /* the standing pop-up says it (client/src/HudPops.cs) */ case "msg": Hud.Msg(e.Text, e.V > 0); if (e.V > 0 && W.RoomOf(P).ship is { } rs && _ships.TryGetValue(rs.Id, out var rv)) { if (rv.Radio.Count == 0 || rv.Radio[^1] != e.Text) rv.Radio.Add(e.Text); rv.RadioAt = W.Now; if (rv.Radio.Count > 12) rv.Radio.RemoveAt(0); } Snd.Play("msg", 0.5f, 1, true); break; case "chat": Hud.Heard(e.Text, e.V > 0, e.V is 2 or -1); if (e.V is 0 or -1) Snd.Play("msg", 0.4f, 1.2f, true);  Ui.Talk.Chat(e, W.Now, W.SynFor(P).Syn?.Name); break; case "dm": Ui.Talk.Dm(e, W.Now); if (e.V == 0) { var dm = e.Text.Split('\n', 3); if (dm.Length == 3) Hud.Heard($"{dm[1]}\n{dm[2]}", false); Snd.Play("msg", 0.4f, 1.2f, true); } break; case "ui": Ui.Service(e.Text, (int)e.V); break; case "log": Ui.Note(e.Text); break; case "cheat": Ui.Reply(e.Text); break; case "talk": Hud.Say(e.Text); Snd.Play("msg", 0.3f, 0.7f, true); break; case "build": Ui.BuildResult(e.Text, e.V > 0); Snd.Play(e.V > 0 ? "msg" : "deny", 0.6f, 1, true); break;
                case "hurt": _hurt = Mathf.Max(_hurt, 0.4f + (float)e.V * 0.6f); Pad.Jolt(0.4f, 0.5f + (float)e.V * 0.5f, 0.25f); _punch.V += new Vector3(GD.Randf() * 2 - 1, GD.Randf() * 2 - 1, GD.Randf() * 2 - 1) * (1.5f + (float)e.V * 2.5f);   /* a hit throws the head */ Snd.Play("hurt", 0.9f); break; case "death": if (FallBegin()) break; /* lost to the Anchor: its fall first (MainFall.cs) */ Ui.Death(); Snd.Play("hurt", 1, 0.6f); break; case "wake": _sleep = 1; Hud.Msg(e.V == 8 ? "Eight hours pass" : $"{e.V:0} hours pass"); break; case "crash": _shake = Mathf.Max(_shake, (float)e.V); Snd.Play("crash", 0.3f + 0.7f * (float)e.V); break; case "boom": if (FellIn()) break; _shake = 1; Snd.Play("boom"); break;
                case "rover_on": case "rover_off": case "rover_out": Snd.Play("clunk", 0.55f, 1.15f); break; case "rover_bump": Snd.Play("thud", 0.35f + 0.65f * (float)e.V); Snd.Play("clunk", 0.4f * (float)e.V, 0.8f); _shake = Mathf.Max(_shake, 0.12f + 0.35f * (float)e.V); Pad.Jolt(0.3f, 0.6f * (float)e.V, 0.2f); break;
                case "jettison": if (W.RoomOf(P).ship?.Id == e.Who) { Snd.Play("clunk", 0.8f, 0.7f); Snd.Play("trip", 0.5f, 0.6f); Pad.Jolt(0.15f, 0.3f, 0.15f); } break;   /* cargo put out of the hatch, to pay a hail */
                case "clunk": Snd.Play("clunk", 0.9f); Pad.Jolt(0.2f, 0.45f, 0.18f); break; case "docked": Snd.Play("clunk", 0.9f); if (W.RoomOf(P).ship?.Id == e.Who) { _shake = Mathf.Max(_shake, 0.12f); Pad.Jolt(0.2f, 0.45f, 0.18f); } break; case "touch": Snd.Play("clunk", 1f, 0.7f); Snd.Play("thud", 0.6f); _shake = Mathf.Max(_shake, 0.3f); _punch.V += new Vector3(-0.9f, 0, (GD.Randf() * 2 - 1) * 0.3f); Pad.Jolt(0.4f, 0.7f, 0.25f); break; case "land": Snd.Play("clunk", 0.5f + 0.5f * (float)e.V, 0.6f); _shake = Mathf.Max(_shake, 0.1f + 0.25f * (float)e.V); Pad.Jolt(0.3f, 0.5f, 0.2f); break; case "gear": Snd.Play("clunk", 0.45f, e.V > 0 ? 0.8f : 1.1f); break; case "liftoff": Snd.Play("clunk", 0.35f, 1.3f); break; case "vented": Snd.Play("crash", 0.5f, 0.7f); Snd.Play("spray", 1, 0.45f); _shake = Mathf.Max(_shake, 0.4f); break; case "switch": Snd.Play("switch", 0.9f); break; case "pump": Snd.Play("spray", 0.5f, 0.6f); break; case "pick" or "craft": Snd.Play("pick", 0.8f); break; case "use": Snd.Play("pick", 0.7f, 0.7f); break; case "cash": Snd.Play("cash", 0.7f, 1, true); break; case "suit": Snd.Play("suit", 0.8f); break; case "boots": Snd.Play("clunk", 0.7f, e.V > 0 ? 1 : 1.3f); break; case "extinguish": Snd.Play("spray"); break; case "dry": Snd.Play("dry", 0.9f); break; case "repair": Snd.Play("repair"); break;
            }
        }
        W.Events.Clear();
    }

    readonly HashSet<string> _faulty = new();
    void Draw(float dt)
    {
        FallStep(dt); Restar(); var w = W!; float t = (float)(_acc / World.Dt); if (_a.Frame != _b.Frame) t = 1; var (fp, _, fr, _) = w.FramePose(_b.Frame); var inv = fr.Inv(); var eye = D3.Lerp(_a.Frame == _b.Frame ? _a.Eye : _b.Eye, _b.Eye, t); var view = P.View.Q();
        if (P.Rides != "") view = (P.Rot * Quat.Axis(D3.Up, P.Look + _look.X) * Quat.Axis(D3.Right, Math.Clamp(P.Pitch + _look.Y, -1.3, 1.2))).Q(); else if (!P.Seated && !P.AtTerminal) view = P.Walking ? new Quaternion(P.Up.V(), _look.X) * view * new Quaternion(Vector3.Right, _look.Y) : view * new Quaternion(Vector3.Up, _look.X) * new Quaternion(Vector3.Right, _look.Y);
        // boots taking hold of a surface, or letting go, or a floor coming back: the body is moved at once, and the eyes follow it over a moment
        if (_b.Frame == _setFrame && (P.Walking != _setWalk || P.Up.Dot(_setUp) < 0.94)) { _setT = 1; _setP = _setEye - _b.Eye.V(); _setQ = _setView * view.Inverse(); }
        _setFrame = _b.Frame; _setWalk = P.Walking; _setUp = P.Up; var settle = Vector3.Zero;
        if (_setT > 0) { _setT = Mathf.Max(0, _setT - dt / 0.5f); float k = Mathf.SmoothStep(0, 1, _setT); eye = _b.Eye; settle = _setP * k; view = Quaternion.Identity.Slerp(_setQ, k) * view; }
        // crouching and standing: the body changes height at once, the eyes sink or rise to it over a moment
        { float want = (float)(P.Height - 0.13); if (!P.Walking || P.Seated || _eyeH < 0) _eyeH = want; else _eyeH = Mathf.Lerp(_eyeH, want, 1 - Mathf.Exp(-dt * 11)); settle += P.Up.V() * (_eyeH - want); }
        _setEye = eye.V() + settle; _setView = view;
        (D3 p, Quat r) Rel(string id) { var b = _b.Rel[id]; if (_a.Frame != _b.Frame || !_a.Rel.TryGetValue(id, out var a)) return b; return (D3.Lerp(a.p, b.p, t), Quat.Slerp(a.r, b.r, t)); }
        if (_b.Frame != _camFrame) { _camFrame = _b.Frame; _cam.Transform = new Transform3D(new Basis(view.Normalized()), eye.V()); }   /* the frame the eye goes by has just changed (out of the ship into the station): the views below ask the camera where the eye is, and it still stands where it was put last frame, in the old frame's measure; from there no room was seen and the station drew black for a frame */
        var (ship, room) = w.RoomOf(P); bool built = false; foreach (var id in _b.Rel.OrderBy(x => (x.Value.p - _b.Eye).LengthSq).Select(x => x.Key))
        {
            var (p, r) = Rel(id); if (w.Ship_(id) is { } s) { if (!_ships.TryGetValue(id, out var v) || v.S != s) { if (built && s != ship && id != P.Frame) continue; /* one a frame: each takes a moment */ built = true; v?.QueueFree(); v = new ShipView { S = s }; _world.AddChild(v); _ships[id] = v; } v.Transform = new Transform3D(new Basis(r.Q()), p.V()); v.Manned = P.Seated && s == ship; v.Stick = v.Manned ? Stick : Vector2.Zero; if (s == ship) v.Order = w.Objective(P); if (v.Due(dt, s == ship || id == P.Frame) is > 0 and var owed) v.Sync(w, owed, s == ship ? P.CarriedPlug : ""); }
            else { var d = w.Site(id) ?? w.PlaceOf(id)!.Site; if (!_sites.TryGetValue(id, out var v)) { v = d.Def switch { "station" => StationView.Of(d), "wreck" => new WreckView(), "outcrop" => new FieldView { Ground = true }, _ => new FieldView() }; v.Site = d; v.W = w; _world.AddChild(v); _sites[id] = v; } v.Transform = new Transform3D(new Basis(r.Q()), p.V()); try { v.Sync(w, dt, P); } catch (Exception e) { if (_faulty.Add(id)) GD.PushError($"{v.GetType().Name} {id}: {e}"); } /* once in the log, and the eyes go on moving */ }
        }
        foreach (var id in _ships.Keys.Where(k => !_b.Rel.ContainsKey(k)).ToList()) { _ships[id].QueueFree(); _ships.Remove(id); } foreach (var id in _sites.Keys.Where(k => !_b.Rel.ContainsKey(k)).ToList()) { _sites[id].QueueFree(); _sites.Remove(id); }
        GroundEar.Begin(Snd, w, P, _cam.GlobalPosition, (P.Seated ? 1 : (float)P.Env) * Lids.Ears, Set.Ambience * 2);   /* how base machines and extractors outside reach the ear */
        Dropped(w); Others(w, dt); Rovers(w, dt); Modules_(w, dt); Bolts(dt);
        // --- camera: eyes, terminal close-up, cockpit head movement, shake
        _term = Mathf.MoveToward(_term, P.AtTerminal && !Ui.Is("workbench") ? 1 : P.AtTerminal ? 1 : 0, dt * 3); var cp = eye.V() + settle; float sp = (float)P.Vel.Length; if (P.Walking && !P.Seated && P.Grounded > 0 && Set.Bob) { _bob += dt * sp * 3.6f; cp += P.Up.V() * Mathf.Sin(_bob) * 0.018f * Mathf.Min(1, sp / 3); } var q = view;
        if (P.Seated) q = view * new Quaternion(Vector3.Up, Free.X) * new Quaternion(Vector3.Right, Free.Y); if (P.Rides != "" && P.Grounded > 0) cp += new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f) * Mathf.Min(0.006f, sp * 0.0005f);   /* the seat shakes over the ground */ if (P.Seated && ship != null) { var a = ship.Felt.V(); cp += -a * 0.0022f; float rum = Mathf.Min(0.004f, a.Length() * 0.00016f) + (ship.Super == Sc.On ? 0.0012f : ship.Super == Sc.Charging ? (float)ship.ScCharge * 0.003f : 0); cp += new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, 0) * rum; }
        if (_term > 0 && (P.AtTerminal || _termFrom != null)) { if (P.AtTerminal) _termFrom = P.TermAt; var berth = P.Frame != _termFrom && w.Ship_(_termFrom!) is { Dock: DockState.Docked } ts ? w.BayOf(ts) : null; var (tp, tf) = TermView(w, _termFrom!); if (berth != null) { tp = berth.Out(new D3(tp.X, tp.Y, tp.Z)).V(); tf = berth.OutDir(new D3(tf.X, tf.Y, tf.Z)).V(); } float e = Mathf.SmoothStep(0, 1, _term); cp = cp.Lerp(tp + tf * 0.62f, e); q = q.Slerp(new Quaternion(Basis.LookingAt(-tf, Vector3.Up)), e); if (_term <= 0.01f) _termFrom = null; }
        foreach (var arm in new Node3D[] { _drill, _torch, _carry.Hands, _inHand.Glove, _pistol }) Arms.Dress(arm, P.SuitOn); bool hands = !P.Seated && P.Rides == "" && !P.AtTerminal && !P.Dead && !P.Asleep; _shake = Mathf.Max(_shake, _drill.Move(dt, hands && P.InHand == "drill", hands && Drill.Turns(P), P.HoldId.StartsWith("ore"))); _torch.Move(dt, hands && P.InHand == "torch", hands && Torch.Lit(P), Torch.Cuts(P)); _carry.Show(P, hands, dt); _inHand.Show(P, hands, dt); Gun(dt, hands); _shake = Mathf.MoveToward(_shake, 0, dt * 1.2f);
        // recoil: the view jumps up and a little aside, overshoots and settles in about a quarter of a second; it does not move the aim
        _fovKick = Mathf.Lerp(_fovKick, 0, 1 - Mathf.Exp(-dt * 3.5f)); _cam.Fov = Set.Fov + _fovKick;
        _punch.Step(Vector3.Zero, 170, 0.72f, Anim(dt)); var pk = _punch.X; q *= new Quaternion(Vector3.Right, pk.X * 0.6f) * new Quaternion(Vector3.Up, pk.Y * 0.6f) * new Quaternion(Vector3.Back, pk.Z * 0.6f); cp += q * new Vector3(0, 0, Mathf.Max(0, pk.X) * 0.15f); if (_shake > 0) { cp += new Vector3(GD.Randf() - 0.5f, GD.Randf() - 0.5f, GD.Randf() - 0.5f) * _shake * 0.12f; } if (Paused) Pad.Feel(0, 0); else Pad.Feel(Mathf.Min(1, _shake), ship is { Dock: DockState.Free } && P.Seated ? Mathf.Abs((float)ship.Throttle) * 0.08f + (ship.Super == Sc.On ? 0.05f : 0) : 0); /* the engines hum in the hands */ _cam.Transform = new Transform3D(new Basis(q.Normalized()), cp); if (_fall.On) { _cam.Transform = _fall.Camera(_fall.T); cp = _cam.Transform.Origin; } /* falling into the Anchor: the eye is held where it was (Fall.cs) */ _cam.Fov = Mathf.Lerp(_cam.Fov, ship is { Super: Sc.On } && P.Seated ? Set.Fov + 7 : Set.Fov, dt * 3);
        bool station = _sites.Values.Any(s => s is StationView { Inside: true }); bool inside = station || ship != null && room >= 0; _space!.Indoors = station && !OpenToSky(w); { float sd = inside ? 40 : 260; if (_space.Sun.DirectionalShadowMaxDistance != sd) _space.Sun.DirectionalShadowMaxDistance = sd; }   /* indoors the sun's shadows come through windows from close by: a short reach gives texels six times finer, and no acne flickering on lit walls as they pass from one cascade to the next */ var eyeW = fp + fr * eye; _space.Sync(w, eyeW, inv, cp, ship ?? w.Ships.FirstOrDefault(s => s.Id == P.Frame), dt); _ground!.Sync(w, _b.Frame, fp, fr, eye, cp, t); var craft = ship ?? w.Ships.FirstOrDefault(s => s.Id == P.Frame); _air!.Sync(w, eyeW, inv, cp, ship, !inside, dt); Weathering(craft, ship != null && room >= 0, dt);
        bool air = P.Env > 0.3; float fog = inside && air ? station ? _sites.Values.OfType<StationView>().First(s => s.Inside).Haze : ship != null && ship.Rooms.Any(r => r.Fire > 0) ? 0.09f : 0.014f : 0; if (P.Wind.Length > 4) { fog = 0.35f; _space.Env.VolumetricFogDensity = Mathf.Max(_space.Env.VolumetricFogDensity, 0.12f); }  /* the moisture in the air flashes to mist */ _space.Env.VolumetricFogDensity = Mathf.Lerp(_space.Env.VolumetricFogDensity, fog, dt * 3); _space.Env.SsrEnabled = Set.Detail == 2 && station && _sites.Values.OfType<StationView>().First(s => s.Inside).Wet; _space.Env.VolumetricFogEnabled = Set.Fog && Set.Detail > 0 && _space.Env.VolumetricFogDensity > 0.001f; { var sl = _air.SkyLight; float sk = Mathf.Max(sl.X, Mathf.Max(sl.Y, sl.Z)); bool day = !inside && sk > 0.02f; _space.Env.AmbientLightColor = _space.Env.AmbientLightColor.Lerp(day ? new Color(sl.X / sk, sl.Y / sk, sl.Z / sk).LinearToSrgb() : new("8fa3b0"), Mathf.Min(1, dt * 4)); _space.Env.AmbientLightEnergy = Mathf.Lerp(_space.Env.AmbientLightEnergy, station ? 0.8f : inside ? 0.3f + sk * 0.25f : day ? sk : 0.4f, dt * 2); } bool lit = _lamp.Visible && !station; _fill.OmniRange = lit ? 8 : 2.6f; _fill.LightEnergy = lit ? 0.5f : inside && !station ? 0.05f : 0.02f;   /* a lamp on a near wall lights the rest of the room */
        _space.FallSync(_fall.On ? _fall : null, _cam.Transform, inv); if (_fall.On && _ships.TryGetValue(P.Frame, out var fv)) fv.Failing(_fall.Power(_fall.T)); FellOutsideStep(dt);
        // --- body shows on the glass
        _hurt = Mathf.MoveToward(_hurt, 0, dt * 0.8f); _sleep = Mathf.MoveToward(_sleep, P.Asleep || P.Blackout > 0 ? 1 : 0, dt * (P.Blackout > 0 ? 4 : 0.7f)); _post.SetShaderParameter(Sn.Of("hurt"), Mathf.Max(_hurt, P.Torso < 25 ? 0.25f : 0)); _post.SetShaderParameter(Sn.Of("blur"), P.StimT > 0 ? 0 : Mathf.Clamp((65 - (float)P.Head) / 65f, 0, 1) * 0.8f); _post.SetShaderParameter(Sn.Of("suffocate"), Mathf.Clamp((60 - (float)P.Oxygen) / 60f, 0, 1)); _post.SetShaderParameter(Sn.Of("cold"), Mathf.Clamp((45 - (float)P.Warmth) / 45f, 0, 1)); _post.SetShaderParameter(Sn.Of("fade"), P.Dead ? _fall.On ? _fall.Fade(_fall.T) : 0.75f : _sleep); _post.SetShaderParameter(Sn.Of("visor"), P.SuitOn ? 1f : 0f);
        Sounds(ship, room, station); Hud.Cam = _cam; Hud.Inv = inv; Hud.EyeW = eyeW; Hud.QueueRedraw(); if (_shot) Hud.QueueRedraw();
    }
    /// <summary>Standing in a camp's or a port's airlock while its outer door is open, or anywhere in one with a view over the ground: the sun is out there and lights what is seen.</summary>
    bool OpenToSky(World w) => w.Site(P.Frame) is { Ground: not "" } st && w.DefOf(st) is { OutLock: >= 0 } d && (st.Type == "Outpost" || d.RoomAt(P.Eye) == d.OutLock);
    /// <summary>The pistol in first person. The kick and the bang come at the click, not when the server has answered; where the round went comes from the server.</summary>
    void Gun(float dt, bool hands)
    {
        if (_unheard.Count > 0) { var l = _unheard.ToList(); _unheard.Clear(); foreach (var (e, t) in l) if (t > dt) { int n = _unheard.Count; Heard(e); if (_unheard.Count > n) _unheard[^1] = (e, t - dt); } } bool held = hands && P.InHand == "pistol"; var (gs, groom) = W!.RoomOf(P); bool grav = gs != null ? gs.GravityOn && groom >= 0 : W.InStation(P), air = P.Env > 0.3;
        _pistol.Move(Anim(dt), held, P, air, grav ? _cam.Basis.Inverse() * -P.Up.V() : Vector3.Zero); Snd.Room(Volume(), (float)P.Env); _gunCool -= dt; bool click = _click || _test is { Real: false } tt && tt.In.Fire && Engine.GetProcessFrames() - _startFrame > 40;   /* pictures fire once the first slow frames are over */ bool press = click && !_clickWas; _clickWas = click;
        if (press && held && Math.Max(_magWas, P.Mag) > 0 && P.Reload <= 0 && _gunCool <= 0) { _pistol.Kick((float)W.Trace(P, P.Frame, P.Eye, P.View * D3.Forward).dist); Snd.Gun(true, 0, !air); Pad.Jolt(0.6f, 0.3f, 0.09f); _punch.V += new Vector3(1.15f + GD.Randf() * 0.25f, (GD.Randf() * 2 - 1) * 0.35f, (GD.Randf() * 2 - 1) * 0.5f); _gunCool = (float)World.ShotGap; } _magWas = P.Mag;
    }
    /// <summary>Pictures are taken a few frames a second; the gun and the recoil step a sixtieth each frame there, so a picture N frames after a shot shows N/60 s after it.</summary>
    float Anim(float dt) => _test is { Real: false } && dt > 0 ? 1 / 60f : dt;
    /// <summary>The volume of the room the listener is in, for the echo of shots. Outside any room, a big number.</summary>
    float Volume()
    {
        var (s, r) = W!.RoomOf(P); Box? b = s != null && r >= 0 && r < s.Def.Rooms.Count ? s.Def.Rooms[r].Box : null;
        if (b == null && W.Site(P.Frame) is { } site) { var d = W.DefOf(site); int i = d.RoomAt(P.Eye); if (i >= 0 && i < d.Rooms.Count) b = d.Rooms[i].Box; }
        if (b is not { } x) return 20000; var z = x.Max - x.Min; return (float)(z.X * z.Y * z.Z);
    }
    /// <summary>A shot somewhere near: what it hit, and how loud it was from here.</summary>
    void Heard(GameEvent e)
    {
        var f = e.Text.Split(' '); if (f.Length < 7) return; float F(int i) => float.Parse(f[i], System.Globalization.CultureInfo.InvariantCulture); var o = new Vector3(F(1), F(2), F(3)); var end = new Vector3(F(4), F(5), F(6)); bool mine = f[0] == Me; int kind = (int)e.V;
        Node3D? at = _ships.TryGetValue(e.Who, out var s) ? s : _sites.TryGetValue(e.Who, out var v) ? v : null; if (at == null || W == null) { if (_unheard.Count < 16) _unheard.Add((e, 0.5f)); return; } var (fp, _, fr, _) = W.FramePose(e.Who); var (mp, _, mr, _) = W.FramePose(P.Frame); var me = (fr.Inv() * (mp + mr * P.Eye - fp)).V(); Gunfire.Show(at, o, end, kind, mine, me);
        float d = me.DistanceTo(o), di = me.DistanceTo(end); if (mine && kind == 2) Hud.Struck(f.Length > 8 ? 2 : f[7] == "head" ? 1 : 0); if (!mine) Snd.Gun(false, d, P.Env < 0.3); if (!mine && kind != 2 && Gunfire.Past(o, end, me) < 1.3f) Snd.Play("snap", 0.8f);
        if (kind is 1 or 3) Snd.Play("ping", Mathf.Clamp(0.8f / (1 + di * 0.3f), 0.01f, 0.6f)); else if (kind == 2 && f.Length > 7 && di > 0.6f) Snd.Play("thud", Mathf.Clamp(0.8f / (1 + di * 0.3f), 0.01f, 0.6f));
    }
    readonly Dictionary<int, Node3D> _drops = new();
    /// <summary>Things lying about, drawn with their own models.</summary>
    void Dropped(World w)
    {
        var live = w.Drops.Select(d => d.Id).ToHashSet(); foreach (var (id, n) in _drops.ToList()) if (!IsInstanceValid(n) || !live.Contains(id)) { if (IsInstanceValid(n)) n.QueueFree(); _drops.Remove(id); }
        foreach (var d in w.Drops) { if (_drops.ContainsKey(d.Id)) continue; Node3D? at = Holder(d.Frame); if (at == null) continue; if (d.Big != "") { var b = Carry.Model(d); b.Position = d.Pos.V(); b.Rotation = new(0, (float)d.Turn + Mathf.Pi, 0); at.AddChild(b); _drops[d.Id] = b; continue; } var n = new Node3D { Position = d.Pos.V() - new Vector3(0, 0.2f, 0) }; at.AddChild(n); _drops[d.Id] = n; int i = 0; foreach (var g in d.Items.Keys.Take(4)) { var m = ItemArt.Model(g); float z = 0.24f + 0.05f * (float)Math.Min(5, Items.Get(g).Bulk); m.Scale = Vector3.One * z; m.Position = i == 0 ? Vector3.Zero : new Vector3(Mathf.Cos(i * 2.1f), 0, Mathf.Sin(i * 2.1f)) * 0.36f; m.Rotation = new(0, d.Id * 1.3f + i, 0); n.AddChild(m); i++; } }
    }
    string? _termFrom; readonly bool _shot = false;
    void Sounds(Ship? s, int room, bool station)
    {
        if (_fall.On) { Snd.Quiet(); return; } /* the fall has its own score */ bool live = s != null && room >= 0; float amb = Set.Ambience * 2; Snd.Air((P.Seated ? 1 : (float)P.Env) * Lids.Ears); Snd.Loop("murmur", Hud.RadioTalking ? 0.2f : 0); Snd.Loop("static", 0);   /* the synthesised hiss under the radio grated; silent until there is a recorded one */ if (_radioWas && !Hud.RadioShown) Snd.Play("squelch", 0.35f, 0.9f, true); _radioWas = Hud.RadioShown; if (_radio.Count > 0 && !Curtain.Up && !Hud.RadioShown) { Hud.Radio(_radio.Dequeue()); Snd.Play("squelch", 0.45f, 1, true); } Breath(); Snd.Loop("hum", live && s!.BusUp && s.Breakers.Any(b => b.Closed) ? 0.05f * amb : 0, 1, 1.2f); Snd.Loop("vent", live && s!.D("o2gen").Powered ? 0.035f * amb : 0, 1, 1.2f);   /* the fan itself is in ShipSound, at its place */ Snd.Loop("station", station && !live ? 0.06f * amb : 0, 1, 1.5f); Snd.Loop("crowd", station && !live ? Crowd() * amb : 0, 1, 1.5f); { float muff = P.Seated || live ? 0.3f : 1; Snd.Loop("city", PeopleView.Traffic * 0.1f * muff * amb); Snd.Loop("street", PeopleView.Walkers * 0.07f * muff * amb); }   /* a city about one: its traffic, and people on the pavement */ Snd.Loop("engine", 0);   /* one's own drive is in ShipSound, in the engine room */ Snd.Loop("warp", live && s!.Super == Sc.On ? 0.16f * amb : 0, 0.9f + 0.3f * (float)(s == null ? 0 : Math.Min(1, s.ScSpeed / 1e10)));
        float hiss = 0, fire = 0, dt = (float)GetProcessDeltaTime(); if (live) fire = s!.Rooms.Max(r => (float)r.Fire); Snd.Aboard.Tick(s, s != null ? _ships.GetValueOrDefault(s.Id) : null, room, P, (P.Seated ? 1 : (float)P.Env) * Lids.Ears, amb, dt); _heard.Tick(Snd, W!, P, _ships, _cam.GlobalPosition, (float)P.Env * Lids.Ears, dt);   /* breaches, the airlock pump and the machines sound at their places */ float gale = (float)P.Wind.Length; if (gale > 0.5f) { hiss = Mathf.Max(hiss, Mathf.Min(0.75f, gale * 0.05f)); _shake = Mathf.Max(_shake, Mathf.Min(0.45f, gale * 0.02f)); } Snd.Loop("hiss", hiss); Snd.Loop("fire", fire * 0.8f); int bits = live ? s!.AlarmBits & 3 : 0; if ((bits & ~_bits) != 0) _ring = 8; _bits = bits; _ring = Math.Max(0, _ring - GetProcessDeltaTime()); Snd.Loop("alarm", live && (_ring > 0 && bits != 0 || s!.Buzzer || P.Seated && s.Warn != null || P.Env < 0.6 && !(P.SuitOn && P.SuitO2 > 0)) ? 0.1f : 0);   /* and for as long as the room around you cannot keep you alive */
        bool dr = Drill.Turns(P); Snd.Loop("drill", dr || P.Hold > 0 && P.HoldId is "recorder" ? P.HoldId.StartsWith("hand") ? 0.11f : 0.25f : _sites.GetValueOrDefault(P.Frame) is FieldView fv ? fv.Hum : 0); Snd.Loop("torch", Torch.Cuts(P) ? 0.28f : Torch.Lit(P) ? 0.1f : 0); Snd.Loop("jet", P.Thrusting ? 0.12f : 0); Snd.Loop("breath", P.Dead ? 0 : P.Oxygen < 50 ? 0.5f : 0, 1.45f);
        // into supercruise and out of it: a kick you feel and hear, so nobody has to read a screen to know which side they are on
        var scNow = s?.Super ?? Sc.Off; if (s != null && s.Id == _scShip && (scNow == Sc.On) != (_scWas == Sc.On) && (P.Seated || W.RoomOf(P).ship == s)) { bool into = scNow == Sc.On; if (!into && !P.Seated) _shake = Mathf.Max(_shake, 0.45f); Snd.Play(into ? "boom" : "thud", into ? 0.55f : 0.9f); _fovKick = into ? 14 : -9; _punch.V += into ? new Vector3(-0.6f, 0, 0) : new Vector3(1.4f, (GD.Randf() * 2 - 1) * 0.4f, (GD.Randf() * 2 - 1) * 0.6f); Pad.Jolt(into ? 0.3f : 0.6f, into ? 0.4f : 0.9f, into ? 0.3f : 0.45f); Hud.Wash(into); } _scWas = scNow; _scShip = s?.Id ?? "";
        if (s != null && s.Super == Sc.Charging && s.ScCharge < 0.03 && !_chg) { _chg = true; Snd.Play("charge", 0.7f); } if (s == null || s.Super != Sc.Charging) _chg = false;
        JumpSounds(s, live, amb); HoleSound(s, amb);
    }
    /// <summary>How loud the people about the player are: each within 22 m adds a little, the nearest most, and a crowded hall tops out.</summary>
    float Crowd()
    {
        var ear = _cam.GlobalPosition; float n = 0; foreach (var x in Person.All) { if (!IsInstanceValid(x) || !x.IsVisibleInTree()) continue; float d = x.GlobalPosition.DistanceTo(ear); if (d < 22) n += 1 - d / 22; }
        return 0.1f * Mathf.Clamp(n / 4, 0, 1) * Mathf.Clamp((float)P.Env * 1.5f, 0, 1);
    }
    /// <summary>Wind heard and felt: the roar along the hull of a ship in air, and the wind round somebody standing in it.</summary>
    void Weathering(Ship? s, bool aboard, float dt)
    {
        bool still = s == null || s.Landed || s.Destroyed; float push = still ? 0 : (float)s!.Push, roar = Mathf.Clamp(Mathf.Sqrt(push) / 110, 0, 1), air = (float)Math.Min(1, P.Env), blow = aboard || W!.GroundBody(P.Frame) < 0 ? 0 : Mathf.Clamp(_air!.Wind / 22, 0, 1) * Mathf.Min(1, air * 3 + 0.15f);
        float outer = aboard && still && s != null ? Mathf.Clamp(_air!.Wind / 22, 0, 1) * 0.18f : 0; _gust += dt; float g = 0.8f + 0.2f * Mathf.Sin(_gust * 0.83f) * Mathf.Sin(_gust * 1.91f); Snd.Loop("wind", Mathf.Max(roar * 0.85f, (blow * 0.5f + outer) * g), 0.7f + 0.7f * Mathf.Max(roar, blow * g * 0.6f)); if (aboard && roar > 0.15f) _shake = Mathf.Max(_shake, (roar - 0.15f) * 0.16f);
    }
    float _gust;
    /// <summary>In a cold room with no helmet on, breath shows.</summary>
    void Breath()
    {
        if ((_breath -= GetProcessDeltaTime()) > 0 || P.SuitOn || P.Dead || P.Seated) return; _breath = 3.4 + GD.Randf() * 0.8; if (!W!.Breathable(P, out _, out var temp) || temp > 9) return;
        if (_cam.GetParent() is Node3D world) Gunfire.Smoke(world, _cam.Transform * new Vector3(0, -0.09f, -0.26f), _cam.Basis * new Vector3(0, -0.2f, -1).Normalized());
    }
    double _breath = 2; bool _radioWas; /* radio lines wait for the one before, and for the loading screen to lift */ readonly Queue<string> _radio = new(); public int RadioWaiting => _radio.Count;
    int _bits; double _ring; bool _chg; public void Lamp(bool on) => _lamp.Visible = on;
}

/// <summary>Which of the players in the world sits at this screen.</summary>
public static class Local { public static string Id = "p1"; public static Player Of(World w) { foreach (var p in w.Players) if (p.Id == Id) return p; return w.Players[0]; } }

public class Settings
{
    /// <summary>The player's changes to the controls: job to keys (two at most, split by |) and job to controller button.</summary>
    public Dictionary<string, string> Keys = new(), Pads = new();
    /// <summary>Whether this machine has shown the fall into the Anchor through once: after that it may be cut short (<see cref="Fall.SkipAfter"/>).</summary>
    public bool FallSeen;
    public float Rumble = 0.8f, PadSens = 1, Sens = 1, Vol = 0.8f, Ambience = 0.5f, Fov = 78; public string Name = "", HostName = "", HostPass = ""; public int HostMax = 8, HostPort = Net.Protocol.Port; public bool HostShown = true; public List<KnownServer> Servers = new(); public List<string> Banned = new(); public bool InvertY, MouseRoll = true, Bob = true, Full, Fog = true; public int Tint; /* 2 high, 1 medium, 0 low */ public int Detail = 2; public float Scale = 1; static string Path => ProjectSettings.GlobalizePath("user://settings.json");
    public static readonly (string name, string col)[] Tints = { ("Sodium", "ffcf98"), ("Neutral", "fff3e2"), ("Cold", "bcd8ff"), ("Green", "c4ffcf"), ("Rose", "ffb3c6") };
    /// <summary>How much work the graphics card is given. High is how the game is meant to look.</summary>
    public void Picture(Viewport v)
    {
        Detail = Math.Clamp(Detail, 0, 2); Scale = Mathf.Clamp(Scale, 0.5f, 1); SpaceView.Detail = Detail; v.Msaa3D = Detail switch { 2 => Viewport.Msaa.Msaa4X, 1 => Viewport.Msaa.Msaa2X, _ => Viewport.Msaa.Disabled }; v.Scaling3DMode = Scale < 1 ? Viewport.Scaling3DModeEnum.Fsr : Viewport.Scaling3DModeEnum.Bilinear; v.Scaling3DScale = Scale;
        var q = Detail switch { 2 => RenderingServer.ShadowQuality.SoftMedium, 1 => RenderingServer.ShadowQuality.SoftVeryLow, _ => RenderingServer.ShadowQuality.Hard }; RenderingServer.PositionalSoftShadowFilterSetQuality(q); RenderingServer.DirectionalSoftShadowFilterSetQuality(q); RenderingServer.ViewportSetMeasureRenderTime(v.GetViewportRid(), true);   /* the F8 note says what a frame cost */
    }
    public static Settings Load() { Settings s; try { s = System.Text.Json.JsonSerializer.Deserialize<Settings>(System.IO.File.ReadAllText(Path), World.Json) ?? new(); } catch { s = new(); } Binds.Load(s); return s; }
    public void Apply(Main m) { Pad.Strength = Rumble; try { System.IO.File.WriteAllText(Path, System.Text.Json.JsonSerializer.Serialize(this, World.Json)); } catch (System.IO.IOException) { } AudioServer.SetBusVolumeDb(0, Mathf.LinearToDb(Mathf.Max(0.0001f, Vol))); Picture(m.GetViewport()); m.Freshen(); ShipView.CabinTint = new(Tints[Math.Clamp(Tint, 0, Tints.Length - 1)].col); if (DisplayServer.GetName() != "headless") DisplayServer.WindowSetMode(Full ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed); }
}
