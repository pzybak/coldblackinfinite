using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Settings (Graphics, Audio, Controls with the key bindings, Gameplay) and the Controls page with the help tables. Only in the Esc menu and on the title screen.</summary>
public partial class Ui
{
    /// <summary>The settings' category showing (0 Graphics, 1 Audio, 2 Controls, 3 Gameplay), and where Esc goes from them.</summary>
    int _setCat; Action _setBack = () => { };
    /// <summary>Settings, on the category last shown. The Controls category is the "binds" page, so a key pressed there can be caught for a binding.</summary>
    void Options(Action back)
    {
        _setBack = back; string[] cats = { "Graphics", "Audio", "Controls", "Gameplay" };
        Show(_setCat == 2 ? "binds" : "options", "Settings", 0, 0, () =>
        {
            _esc = () => { _cap = null; _said = ""; Pad.Quiet = false; back(); }; var s = M.Set; void Ap() => s.Apply(M); string Pc(double v) => $"{v * 100:0}%"; string Nm(double v) => $"{v:0.00}";
            Section(_body, cats[_setCat]); Ux.Space(_body, 8); var c = Ux.Col(_body, 0);
            switch (_setCat)
            {
                case 0:
                    Seg(SetRow(c, "Quality"), new[] { "Low", "Medium", "High" }, s.Detail, i => { s.Detail = i; Ap(); }); Sw(SetRow(c, "Volumetric fog"), s.Fog, v => { s.Fog = v; Ap(); });
                    Sl(SetRow(c, "Field of view"), 60, 100, s.Fov, v => { s.Fov = (float)v; Ap(); }, v => $"{v:0}°", 1); Sw(SetRow(c, "Head bob"), s.Bob, v => { s.Bob = v; Ap(); });
                    Seg(SetRow(c, "Cabin lighting", "", 420), Settings.Tints.Select(t => t.name).ToList(), s.Tint, i => { s.Tint = i; Ap(); }, Ux.Sz.Chip);
                    Sl(SetRow(c, "3D resolution"), 0.5, 1, s.Scale, v => { s.Scale = (float)v; Ap(); }, Pc, 0.025); Sw(SetRow(c, "Fullscreen"), s.Full, v => { s.Full = v; Ap(); });
                    break;
                case 1: Sl(SetRow(c, "Master volume"), 0, 1, s.Vol, v => { s.Vol = (float)v; Ap(); }, Pc, 0.01); Sl(SetRow(c, "Ambient volume"), 0, 1, s.Ambience, v => { s.Ambience = (float)v; Ap(); }, Pc, 0.01); break;
                case 2:
                    Sl(SetRow(c, "Mouse sensitivity"), 0.2, 3, s.Sens, v => { s.Sens = (float)v; Ap(); }, Nm, 0.05); Sw(SetRow(c, "Invert vertical look"), s.InvertY, v => { s.InvertY = v; Ap(); });
                    Sl(SetRow(c, "Stick look speed"), 0.3, 2.5, s.PadSens, v => { s.PadSens = (float)v; Ap(); }, Nm, 0.05); Sl(SetRow(c, "Controller rumble"), 0, 1, s.Rumble, v => { s.Rumble = (float)v; Ap(); }, Pc, 0.05);
                    Bindings(c, () => Options(back)); break;
                default: Sw(SetRow(c, "Mouse X rolls the ship", "Off: it turns the nose"), s.MouseRoll, v => { s.MouseRoll = v; Ap(); }); break;
            }
        });
    }
    // ---- changing the controls
    (string id, int slot)? _cap; string _said = "";
    /// <summary>Every job, with its two keyboard or mouse bindings and its controller button. Choose one, then press what should do it.</summary>
    void Bindings(VBoxContainer c, Action again)
    {
        Ux.Space(c, 26); var top = Ux.Row(c, 16);
        var say = Ux.Para(top, _cap is { } k0 ? (k0.slot == 2 ? $"Press a controller button for \u201c{Binds.Get(k0.id).Name}\u201d. In the pilot seat, hold {Pad.Name(Binds.LayerButton)} with it for a second job. {Pad.Name(JoyButton.Start)} or ESC cancels." : $"Press a key or mouse button for \u201c{Binds.Get(k0.id).Name}\u201d. ESC cancels, BACKSPACE clears.") : _said != "" ? _said : "Choose a binding, then press what should do it. Keys used in two places are swapped. The sticks and triggers stay where they are; ESC, F1 and F2 are kept by the game.", Ux.Sz.Small, _cap != null || _said != "" ? Ux.Light : Ux.Muted);
        Act(top, "Reset all to default", () => Confirm("Reset the controls?", "Every key and button goes back to how the game came.", () => { Binds.Reset(); M.Set.Apply(M); _said = "Back to the defaults."; again(); }, again), Ux.Kind.Secondary, true, false).SizeFlagsVertical = SizeFlags.ShrinkCenter;
        foreach (var g in Binds.All.GroupBy(j => j.Group))
        {
            Ux.Space(c, 18); var hr = Ux.Row(c, 6); Section(hr, g.Key).SizeFlagsHorizontal = SizeFlags.ExpandFill; foreach (var (t, w) in new[] { ("key", 120), ("second key", 120), ("controller", 140) }) { var hl = Ux.Caps(hr, t, Ux.Sz.Chip, Ux.Faint, 0.14f); hl.CustomMinimumSize = new(w, 0); hl.HorizontalAlignment = HorizontalAlignment.Center; }
            foreach (var j in g)
            {
                var r = SetRow(c, j.Name, "", 392, 5); r.AddThemeConstantOverride("separation", 6); var keys = Binds.KeysOf(j.Id);
                for (int i = 0; i < 3; i++)
                {
                    int slot = i; float w = slot == 2 ? 140 : 120; if (slot == 2 && Binds.Fixed(j.Id) is { } fx) { var tl = Ux.Text(r, fx, Ux.Sz.Small, Ux.Faint); tl.CustomMinimumSize = new(w, 0); tl.HorizontalAlignment = HorizontalAlignment.Center; continue; }
                    var now = slot == 2 ? Binds.SayPad(Binds.PadOf(j.Id)) : slot < keys.Length ? Binds.Say(keys[slot]) : ""; bool on = _cap is { } k && k.id == j.Id && k.slot == slot;
                    var b = new Button { Text = on ? "press\u2026" : now == "" ? "\u2014" : now, CustomMinimumSize = new(w, 30), FocusMode = FocusModeEnum.All, MouseDefaultCursorShape = CursorShape.PointingHand, ClipText = true }; Ux.Style(b, Ux.Kind.Secondary, new(6, 4)); b.AddThemeFontOverride("font", Ux.Semi); b.AddThemeFontSizeOverride("font_size", Ux.Sz.Small);
                    if (on) { var lit = new CutBox { Fill = Ux.A(Ux.Amber, 0.14f), Edge = Ux.A(Ux.Amber, 0.55f), ContentMarginLeft = 6, ContentMarginRight = 6 }; foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(st, lit); foreach (var st in new[] { "font_color", "font_hover_color", "font_focus_color", "font_pressed_color" }) b.AddThemeColorOverride(st, Ux.Light); }
                    else if (now == "") foreach (var st in new[] { "font_color", "font_focus_color" }) b.AddThemeColorOverride(st, Ux.Faint);
                    b.Pressed += () => { Ux.Clicked?.Invoke(); _cap = (j.Id, slot); _said = ""; Pad.Quiet = slot == 2; Refill(); }; r.AddChild(b);
                }
            }
        }
    }
    void Bound(string to) { if (_cap is not { } c) return; _cap = null; Pad.Quiet = false; var swapped = Binds.Bind(c.id, c.slot, to); var n = Binds.Get(c.id).Name; _said = to == "" ? $"\u201c{n}\u201d cleared." : $"\u201c{n}\u201d is now {(c.slot == 2 ? Binds.SayPad(to) : Binds.Say(to))}." + (swapped == "" ? "" : " " + swapped); M.Set.Apply(M); Refill(); }

    // ---- the controls, to read
    public void Help() => Help(Close);
    void Help(Action back) => Show("help", "Controls", 0, 0, () => { _esc = back; Section(_body, "Controls"); HelpBody(); });
    /// <summary>The controls page's tables and notes.</summary>
    void HelpBody()
    {
        foreach (var (h, rows) in Keys()) Table(h, rows);
        if (Pad.On) { Ux.Space(_body, 10); Ux.Para(_body, "The pack and the ship computer still need the mouse and keyboard.", Ux.Sz.Note, Ux.Muted); }
        Table("Pack and hold", new() { ("click", "pick up, then put down"), ("right-click", "take half, then place one"), ("SHIFT-click", "send a stack across"), ("1 to 9", "move to a quick slot"), ("F", "use"), ("Q", "drop, in a hold or a container"), ("drag out of the window", "drop"), ("Q E", "the hub\u2019s tabs") });
        Table("Rover", new() { ("drag out of the hold", "drive it down beside a landed ship"), (Binds.Label("use"), "get in; get out"), ($"{Binds.Label("forward")} {Binds.Label("back")}", "drive; reverse"), ($"{Binds.Label("left")} {Binds.Label("right")}", "steer"), (Binds.Label("jump"), "brake"), (Binds.Label("alt"), "beside a landed ship: load it into her hold") });
        Table("Things found on the way", new() { ("sensors, after a jump", "sometimes something near: a ship in distress, a wreck, a cargo pod, a rich seam, a lost probe; target it and fly there, or fly on"), (Binds.Label("clearance"), "alongside a ship in distress, speed matched: hail her and pass across what she needs, or take her crew aboard"), (Binds.Label("use"), "a pod's crate: lift it, and stow it in the hold; one with an owner's mark is theirs to have back") });
        Table("Sensors and trade planning", new() { (Binds.Label("use"), "at the sensor station, starboard on the flight deck: sit and work the sensors; worked while somebody else flies, or alone with the ship stopped, they find more at each stop and scan uncharted worlds from further"), (Binds.Label("trades"), "in the pilot seat: trade planning, what the hold fetches here and along the jump course, and work taken by radio"), ("ESC", "get up from the station") });
        Table("Ship weapons", new() { (Binds.Label("guns"), "in the seat: fire the fixed guns along the sight; the ring ahead of a locked ship is where to aim"), (Binds.Label("rockets"), "in the seat: fire rockets straight ahead"), (Binds.Label("lock"), "lock the ship nearest the nose for the turrets and the sight, or let go"), (Binds.Label("turret"), "turrets fire on the lock, or hold fire"), ("sensor station", "lock any contact; worked from here the turrets are far more accurate than the ship computer on its own"), ("shipyard", "guns, turrets, rockets and shields are fitted at the yard; cannon shells and rockets are bought at markets and fed from the hold") });
        Table("Hails, pirates and the police", new() { (Binds.Label("clearance"), "when a ship hails with a demand: give them what they ask, credits if they take them, or cargo put out of the hatch to the value; when the police order you to stop: cut the drive and hold still to be searched"), ("sensor station", "the same answers, and refusing; who hailed, what they ask and how long is left"), ("supercruise", "the way out: charge and go, and nobody can pull you out of it; a crew may follow to where you drop out, so drop out by a station"), ("running from the police", "a fine for failing to stop, and they open fire") });
        Table("Engine room", new() { (Binds.Label("use"), "the engineer's console: the jump drive's setting, spare power for a charge, each load's priority"), (Binds.Label("use"), "a module machine: its jobs, a job to follow, stopping it; on a jammed one, clear the jam"), ($"{Binds.Label("fire")}, spare parts in hand", "service the drive or a machine: a part takes a quarter of its wear off") });
        if (M.Alone) Table("With others", new() { ("ESC, Open", "let others into your game: chat, lending your ship and syndicates come with them") }); else Table("With others", new() { (Binds.Label("chat"), "chat"), (Binds.Label("players"), "who is here; lend your ship"), (Binds.Label("syndicate"), "syndicate: roster, convoy, crew shares"), (Binds.Label("synchat"), "talk on the syndicate's channel"), ("ESC, Open", "let others into your game") });
        Ux.Space(_body, 8); if (!M.Alone) Ux.Para(_body, "The game does not pause while others are in it. You can walk into a ship that is docked with its doors open, but only its owner and their crew can use what is aboard.", Ux.Sz.Note, Ux.Muted);
        Notes("Ship computer", "Type at the prompt; help lists the commands. F2 opens the workbench, where you write assembly or LC for this computer and the door PLC.");
        Notes("Ship maintenance", "Every failure has a cause, and the ship log records it.\nBreakers trip when a circuit carries more than its rating. Move a load by pulling its plug and putting it in another socket.\nA room with its valve shut gets no air. A room with a leak needs a hull patch first.\nAirlock: shut both doors and use the panel to pump air out or in. From outside, use the outer door to cycle it.\nStand by the charging port in the airlock to refill the suit.\nSpare hull patches, cable and parts are kept in the hold.");
        Notes("Playtest notes", $"{Binds.Label("note")} takes a picture and lets you write down what is wrong. They are kept in the playtest folder beside your saves.");
        if (M.W is { Debug: true }) Notes("Debug mode", "` or F1 opens the console. Type help there for the commands.");
    }
    /// <summary>A section of the controls page in words.</summary>
    void Notes(string head, string text) { Ux.Space(_body, 20); Section(_body, head); Ux.Space(_body, 4); Ux.Para(_body, Binds.Fill(text), Ux.Sz.Note, Ux.Body2); }
    /// <summary>Keys on the left, what they do on the right, two pairs to a row so a group reads at a glance.</summary>
    void Table(string head, List<(string key, string what)> rows)
    {
        Ux.Space(_body, 20); Section(_body, head); Ux.Space(_body, 4); var g = new GridContainer { Columns = 4 }; g.AddThemeConstantOverride("h_separation", 14); g.AddThemeConstantOverride("v_separation", 6); _body.AddChild(g);
        foreach (var (k, t) in rows)
        {
            var a = Ux.Text(g, Binds.Fill(k), Ux.Sz.Note, Ux.Light, 600); a.CustomMinimumSize = new(120, 0); a.HorizontalAlignment = HorizontalAlignment.Right; a.AutowrapMode = TextServer.AutowrapMode.WordSmart; a.VerticalAlignment = VerticalAlignment.Top; a.SizeFlagsVertical = SizeFlags.Fill;
            var b = Ux.Text(g, Binds.Fill(t), Ux.Sz.Note, Ux.Body2); b.CustomMinimumSize = new(230, 0); b.AutowrapMode = TextServer.AutowrapMode.WordSmart; b.VerticalAlignment = VerticalAlignment.Top; b.SizeFlagsVertical = SizeFlags.Fill;
        }
    }
    /// <summary>The controls as they are bound now, for the keyboard or for the controller in hand.</summary>
    static IEnumerable<(string, List<(string, string)>)> Keys()
    {
        List<(string, string)> List(string g) => Binds.All.Where(j => j.Group == g && !j.Id.StartsWith("slot")).Select(j => (j, l: Binds.Label(j.Id))).Where(x => x.l != "(unbound)" && (!Pad.On || x.j.Id is "fire" or "alt" || Binds.PadOf(x.j.Id) != "")).Select(x => (x.l, x.j.Name.ToLowerInvariant())).ToList();
        if (Pad.On) yield return ("Controller", new() { ("left stick", "walk; seated, strafe and lift"), ("right stick", "look; seated, steer"), ($"{Pad.Name(JoyButton.LeftShoulder)} {Pad.Name(JoyButton.RightShoulder)}", "roll in the seat"), ($"{Pad.Trig(true)} {Pad.Trig(false)}", "throttle in the seat"), (Pad.Name(JoyButton.Start), "menu, map, contracts"), ($"hold {Pad.Name(Binds.LayerButton)}", $"for jobs marked {Pad.Name(Binds.LayerButton)} +"), ("D-pad", "move in menus"), (Pad.Name(JoyButton.A), "choose"), (Pad.Name(JoyButton.B), "back") });
        else yield return ("Mouse", new() { ("mouse", "look; in the seat, steer"), ("wheel, 1 to 9", "choose what is in your hand") });
        foreach (var g in new[] { "On foot", "Pilot seat", "Everywhere" }) yield return (g, List(g));
    }
}
