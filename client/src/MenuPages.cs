using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The title screen and the pause menu, and the pages of the title screen: New game, Load game. Built in the menus' frame (MenuFrame.cs).</summary>
public partial class Ui
{
    // ---- saves
    readonly Dictionary<string, (DateTime at, string who, string where, string sys)> _known = new();
    static List<string> Saves() => System.IO.Directory.GetFiles(Main.SaveDir, "*.json").OrderByDescending(System.IO.File.GetLastWriteTime).ToList();
    /// <summary>Who a save is, how they are doing, and the system they are in. Read once per change of the file.</summary>
    (string who, string where, string sys) About(string f)
    {
        var at = System.IO.File.GetLastWriteTime(f); if (_known.TryGetValue(f, out var k) && k.at == at) return (k.who, k.where, k.sys); (string, string, string) r;
        try
        {
            var w = World.Load(System.IO.File.ReadAllText(f)); var p = w.Players.FirstOrDefault(q => q.Key == M.MyKey) ?? w.Players[0]; var s = w.Mine(p); var at_ = s == null ? "No ship" : s.Dock == DockState.Docked && w.Site(s.DockedAt) is { } d ? $"Docked at {d.Name}" : $"Aboard the {s.Name}";
            r = (p.Name, $"{at_}, day {(int)(w.Now / 86400) + 1}{(p.Loan.Debt > 0 ? $" · Debt {Ux.Cr(p.Loan.Debt)}" : "")}{(w.Permadeath ? " · Permadeath" : "")}{(w.Players.Count > 1 ? $" · {w.Players.Count} players" : "")}{(w.Debug ? " · Debug mode" : "")}", w.Chart(w.SysOf(p))?.Name ?? w.Sys.Name);
        }
        catch (Exception) { r = (System.IO.Path.GetFileNameWithoutExtension(f), "This save could not be read", ""); }
        _known[f] = (at, r.Item1, r.Item2, r.Item3); return r;
    }
    /// <summary>Something went wrong getting into a game: say what, and offer the way back.</summary>
    public void Failed(string title, Exception e) => Show("error", title, 760, 200, () => { _esc = MainMenu; Section(_body, title); Ux.Space(_body, 14); Ux.Para(_body, e.Message, Ux.Sz.Row, Ux.Body2); });
    void LoadSave(string f) { var key = M.MyKey; M.Open(System.IO.Path.GetFileNameWithoutExtension(f), () => World.Load(System.IO.File.ReadAllText(f), true, key), f, null, e => Failed("This save could not be read", e)); }

    // ---- the title screen
    /// <summary>The title screen: the wordmark, and the items under it (MenuFrame.cs builds them).</summary>
    public void MainMenu() { M.ShowMenu(); Show("main", "", 0, 0, () => { }); }
    void LoadGame() => Show("load", "Load game", 0, 0, () =>
    {
        _esc = MainMenu; var saves = Saves(); if (saves.Count == 0) { MainMenu(); return; } Section(_body, "Load game"); Ux.Space(_body, 8); var list = Ux.Col(_body, 2);
        foreach (var f in saves)
        {
            var (who, where, sys) = About(f); var r = Ux.Row(list, 12); Pick(r, who, false, () => LoadSave(f), sys == "" ? where : $"{sys} · {where}");
            var d = Ux.Text(r, System.IO.File.GetLastWriteTime(f).ToString("d MMM, HH:mm"), Ux.Sz.Small, Ux.Faint); d.CustomMinimumSize = new(100, 0); d.HorizontalAlignment = HorizontalAlignment.Right;
            Ux.IconBtn(r, "trash", "Delete", () => Confirm("Delete this save?", $"{who}. {where}. This cannot be undone.", () => { System.IO.File.Delete(f); LoadGame(); }, LoadGame), Ux.Kind.Ghost).FocusMode = FocusModeEnum.All;
        }
    });
    void NewGame()
    {
        Style? look = null; var name = "Hauler"; var seed = Roll(); bool perm = false, debug = false; static string Roll() => (Random.Shared.Next(1000000)).ToString(); static ulong Num(string t) => ulong.TryParse(t, out var v) ? v : Rng.Hash(0, t);
        string Tell() { var s = StarSystem.Generate(Num(seed)); int n = s.Bodies.Count(b => b.Parent == 0), m = s.Bodies.Count(b => b.Parent > 0); return $"{s.Name}: {n} planets, {(m == 1 ? "1 moon" : m + " moons")}, {s.Sites.Count(x => x.Def == "station")} stations"; }
        void Next() { if (debug) Start(); else M.Ui.NewPilot(name, (n, s) => { name = n; look = s; Start(); }, NewGame); }
        void Start() { var nm = name.Trim() == "" ? "Hauler" : name.Trim(); var file = string.Concat(nm.Where(char.IsLetterOrDigit)); int i = 1; string path; do path = System.IO.Path.Combine(Main.SaveDir, $"{(file == "" ? "save" : file)}-{i++}.json"); while (System.IO.File.Exists(path)); ulong sd = Num(seed); M.Open($"{nm}, a new life", () => { var w = World.Create(sd, nm, perm, debug); if (look != null) w.Players[0].Style = look; return w; }, path, () => M.SaveNow()); }
        Show("new", "New game", 0, 0, () =>
        {
            _esc = MainMenu; Section(_body, "New game"); Ux.Space(_body, 6); var rows = Ux.Col(_body, 0);
            Fld(SetRow(rows, "Name", "", 330, 12), "Hauler", name, t => name = t, 24).TextSubmitted += _ => Next();
            Label sys = null!; var sr = SetRow(rows, "Seed", Tell(), 420, 12); sys = (Label)((Container)((Container)sr.GetParent()).GetChild(0)).GetChild(1); LineEdit se = null!; se = Fld(sr, "", seed, t => { seed = t; sys.Text = Tell(); }, 24); Act(sr, "Randomize", () => { seed = Roll(); se.Text = seed; sys.Text = Tell(); }, Ux.Kind.Secondary, true, false);
            Sw(SetRow(rows, "Permadeath", "The save is deleted when you die"), perm, v => perm = v); Sw(SetRow(rows, "Debug mode", "A sound ship, no debt and no tutorial; ` or F1 opens a console"), debug, v => debug = v);
            Act((Container)_foot, "Start game", Next);
        });
    }

    // ---- in a game
    /// <summary>Esc in a game: the column of the pause menu over the blurred game, the save at the bottom left.</summary>
    public void Pause() { M.Paused = true; Show("pause", M.Shared ? "Menu" : "Paused", 0, 0, () => { }); }
    public void Death() => Show("death", "You died", 0, 0, () => { });
    /// <summary>Yes or no, about something that cannot be undone. In the menus it takes the page area, with the column left as it was.</summary>
    public void Confirm(string t, string text, Action yes, Action? no = null)
    {
        _confirmFront = Front; void Yes() { Current = ""; _panel.Visible = false; yes(); if (!Open && M.Playing) M.Capture(true); } void No() { if (no != null) no(); else Close(); }
        if (!_confirmFront) { Show("confirm", t, 520, 190, () => { Para(_body, text, Ink); B((Container)_foot, "Yes", Yes, true, 110); B((Container)_foot, "No", No, true, 110); }); return; }
        Show("confirm", t, 0, 0, () => { _esc = No; Section(_body, t); Ux.Space(_body, 14); Ux.Para(_body, text, Ux.Sz.Row, Ux.Body2); Ux.Space(_body, 22); var r = Ux.Row(_body, 10); Act(r, "Yes", Yes, Ux.Kind.Grad, true, false); Act(r, "No", No, Ux.Kind.Secondary, true, false); });
    }
}

public static partial class Ux
{
    /// <summary>Empty room of a given height in a column.</summary>
    public static Control Space(Container p, float h) { var c = new Control { CustomMinimumSize = new(0, h), MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddChild(c); return c; }
}
