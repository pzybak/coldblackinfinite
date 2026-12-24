using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>The menus, a picture of each page, to lay beside the approved mockups: the title screen and its pages, then the pause menu and its pages in a game. `tools/shots.sh OUT menu-`.</summary>
    async Task MenuShots()
    {
        bool Want(string n) => Only == "" || n.Contains(Only); async Task Wait(double s) => await ToSignal(GetTree().CreateTimer(s, true, false, true), SceneTreeTimer.SignalName.Timeout);
        if (new[] { "menu-title", "menu-new", "menu-load", "menu-multi", "menu-title-settings", "menu-title-controls" }.Any(Want))
        {
            var made = new List<string>(); foreach (var (n, t) in new[] { ("Hauler", 120), ("Tester Vale", 86400 * 3) }) { var w = World.Create(7, n, n.EndsWith("Vale")); if (n == "Hauler") Docked(w, w.Ships[0], w.Players[0]); for (int i = 0; i < 30; i++) w.Tick(); var f = System.IO.Path.Combine(Main.SaveDir, $"zz{n.GetHashCode():x}.json"); System.IO.File.WriteAllText(f, w.Save()); System.IO.File.SetLastWriteTime(f, System.DateTime.Now.AddSeconds(-t)); made.Add(f); }
            try
            {
                M.Ui.MainMenu(); for (int i = 0; i < 400 && (M.Menu == null || M.Menu.Fade > 0.01f || M.Menu.Light < 0.99f); i++) await Frames(1); await Wait(1); if (Want("menu-title")) Save("menu-title");
                foreach (var (b, n) in new[] { ("New game", "menu-new"), ("Load game", "menu-load"), ("Multiplayer", "menu-multi"), ("Settings", "menu-title-settings"), ("Controls", "menu-title-controls") })
                {
                    if (!Want(n)) continue; await Click(b); await Frames(30); Save(n);
                    if (n == "menu-load") { var del = All(M.Ui).OfType<Button>().First(x => x.TooltipText == "Delete" && x.IsVisibleInTree()); del.EmitSignal(BaseButton.SignalName.Pressed); await Frames(30); Save("menu-load-delete"); await Click("No"); await Frames(10); }
                    await Key_(Key.Escape); await Frames(10); Check(M.Ui.Is("main"), $"Esc goes back from {n} to the title screen");
                }
            }
            finally { foreach (var f in made) System.IO.File.Delete(f); }
            M.Ui.Current = "";
        }
        static void Aboard(World w, Player p, Ship s) { Docked(w, s, p); Stand(p, 42.2, -10.3); }
        await Shot("menu-pause", Aboard, 20, 7, () => M.Ui.Pause());
        await Shot("menu-pause-pad", Aboard, 20, 7, () => { Pad.On = true; M.Ui.Pause(); });   /* the focus ring a controller sees */
        Pad.On = false;
        if (Want("menu-pad-"))
        {   /* Settings and Controls reached from the pause menu with a controller, as on a Steam Deck */
            async Task Btn(JoyButton b) { Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = true }); await Frames(4); Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = false }); await Frames(12); }
            Ux.Instant = false;   /* with the transitions, which once froze at their first frame under the pause's time scale of 0 */
            foreach (var (item, n) in new[] { ("SETTINGS", "menu-pad-settings"), ("CONTROLS", "menu-pad-controls") })
            {
                await Shot(n + "-start", Aboard, 20, 7, () => { }); M.Ui.Close(); await Frames(5); await Btn(JoyButton.Start); await Frames(20);
                for (int i = 0; i < 8 && (GetViewport().GuiGetFocusOwner() as Button)?.Text != item; i++) await Btn(JoyButton.DpadDown);
                GD.Print($"focus on {(GetViewport().GuiGetFocusOwner() as Button)?.Text}"); await Btn(JoyButton.A); await Frames(40); Save(n); Check(Engine.TimeScale == 0 && M.Ui.Current is "options" or "help" && M.Ui.PagePanel.Modulate.A > 0.95f, $"{item} opens from the paused menu with a controller and its page shows");
            }
            Pad.On = false; Ux.Instant = true;
        }
        for (int i = 0; i < 4; i++) { int k = i; await Shot("menu-settings-" + new[] { "graphics", "audio", "controls", "gameplay" }[i], Aboard, 20, 7, () => { M.Ui.Pause(); M.Ui.MenuGo("settings" + k); }); }
        await Shot("menu-controls", Aboard, 20, 7, () => { M.Ui.Pause(); M.Ui.MenuGo("help"); });
        await Shot("menu-host", Aboard, 20, 7, () => { M.Ui.Pause(); M.Ui.MenuGo("host"); });
        if (Want("menu-playtest"))
        {   // three scenarios with a note, as in the mockup; the player's own notes are put back afterwards
            var f = System.IO.Path.Combine(Ui.NoteDir, "notes.md"); var old = System.IO.File.Exists(f) ? System.IO.File.ReadAllText(f) : null; System.IO.Directory.CreateDirectory(Ui.NoteDir);
            System.IO.File.WriteAllText(f, string.Concat(new[] { "drill", "extractor", "dock", "drill" }.Select((t, i) => $"## 2026-12-23_0{i}0000\nfine\n\nSomewhere. Frame x, seed 7, time 0 s, 60 frames per second, test {t}\n\n")));
            try { await Shot("menu-playtest", (w, p, s) => { w.Debug = true; Aboard(w, p, s); }, 20, 7, () => { M.Ui.Pause(); M.Ui.PlaytestPick = 0; M.Ui.MenuGo("playtest"); }); }
            finally { if (old != null) System.IO.File.WriteAllText(f, old); else System.IO.File.Delete(f); }
        }
        await Shot("menu-note", Aboard, 20, 7, () => M.Ui.TakeNote());
        await Shot("menu-death", (w, p, s) => { Aboard(w, p, s); p.Cause = "ran out of air"; }, 20, 7, () => M.Ui.Death());
        if (Want("menu-hosting") || Want("menu-players"))
        {
            M.Set.HostPort = 27999; M.Set.HostShown = false;
            await Shot("menu-hosting", Aboard, 20, 7, () => { M.HostGame(); M.Ui.Pause(); M.Ui.MenuGo("host"); }); M.StopHosting();
            await Shot("menu-players", Aboard, 20, 7, () => { M.HostGame(); M.Ui.Pause(); M.Ui.MenuGo("players"); }); M.StopHosting();
        }
    }
}
