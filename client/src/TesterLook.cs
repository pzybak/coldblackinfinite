using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of the menus that change how somebody looks, of the outfitters' stands and of the lockers aboard; and the pictures on those menus' own tiles (look-icons).</summary>
public partial class Tester
{
    /// <summary>Changing clothes, painting the suit and buying, by clicks and then with a controller: what is chosen on the pages is what the simulation has.</summary>
    async Task LookFlow()
    {
        Button B(string id) => All(M.Ui).OfType<Button>().First(b => b.IsVisibleInTree() && b.Name == id);
        async Task Hit(string id) { var p = B(id).GetGlobalRect().GetCenter(); foreach (var d in new[] { true, false }) { GetViewport().PushInput(new InputEventMouseButton { ButtonIndex = MouseButton.Left, Pressed = d, Position = p, GlobalPosition = p }); await Frames(2); } await Frames(5); }
        async Task Btn(JoyButton b) { foreach (var d in new[] { true, false }) { Godot.Input.ParseInputEvent(new InputEventJoypadButton { ButtonIndex = b, Pressed = d }); await Frames(6); } }
        async Task Trig(JoyAxis a) { foreach (var v in new[] { 1f, 0f }) { Godot.Input.ParseInputEvent(new InputEventJoypadMotion { Axis = a, AxisValue = v }); await Frames(6); } }
        await Shot("look-flow-start", (w, p, s) => { Docked(w, s, p); Stand(p, 34.5, -10); Aim2(p, new(34.5, 1.3, -11.6)); p.Style = new Style(); p.Credits = 2000; }, 20);
        M.Ui.Locker(); await Frames(5); await Click("Clothes"); await Hit("Top1"); Check(M.P.Style[Sty.Top] == 0, "a piece tried on is not worn yet"); Check(Find(M.Ui, "Wear") is not { Disabled: false }, "a piece not owned cannot be worn"); await Click("Undo"); await Hit("TopMain2"); await Click("Wear"); await Frames(10); Check(M.P.Style[Sty.TopMain] == 2, "WEAR changes the colour worn");
        M.Ui.Close(); await Frames(3); Check(!M.Ui.Open && M.Hud.Visible, "closing the locker gives the game back");
        M.Ui.SuitRack(); await Frames(5); await Hit("Bands3"); await Click("Save"); await Frames(10); Check(M.P.Style[Sty.Bands] == 3, "SAVE paints the suit"); await Key_(Key.Escape); await Frames(3); Check(!M.Ui.Open, "Esc closes the suit rack");
        M.Ui.Outfitter(); await Frames(5); var c = M.P.Credits; await Hit("wareTop1"); await Click("Buy"); await Frames(10); Check(M.P.Owned.Contains("Top:1") && M.P.Credits < c, $"BUY takes the price ({c - M.P.Credits}) and gives the piece"); await Click("Wear"); await Frames(10); Check(M.P.Style[Sty.Top] == 1, "WEAR puts on what was bought"); Save("look-flow-bought"); M.Ui.Close(); await Frames(3);
        Pad.On = true; M.Ui.Locker(); await Frames(12); Check(GetViewport().GuiGetFocusOwner() is Button, "a controller has something to press"); await Trig(JoyAxis.TriggerRight); Save("look-flow-pad"); string At() => GetViewport().GuiGetFocusOwner()?.Name.ToString() ?? "nothing"; var seen = new HashSet<string>(); foreach (var b in new[] { JoyButton.DpadRight, JoyButton.DpadRight, JoyButton.DpadDown, JoyButton.DpadDown, JoyButton.DpadDown, JoyButton.DpadLeft }) { await Btn(b); seen.Add(At()); } Check(seen.Count >= 4, "the pad walks the page: " + string.Join(", ", seen)); Save("look-flow-pad2"); await Btn(JoyButton.B); await Frames(4); Check(!M.Ui.Open, "B closes it"); Pad.On = false;
    }
    /// <summary>Docks the ship at a station and stands the player in its halls.</summary>
    static void Put(World w, Player p, Ship s, string st, D3 at, D3 look) { if (s.DockedAt != st) { s.Bay = Free1(w, st); s.Dock = DockState.Docked; s.DockedAt = st; s.BayP = 1; s.Tube = w.DefOf(w.Site(st)!).Tubes ? 1 : 0; s.Pos = w.SiteNow[st].pos + w.BayOf(s).Ship; s.Rot = w.BayOf(s).Rot; } p.Frame = st; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = at; Aim2(p, look); }
    async Task LookShots()
    {
        if (Only == "look-icons") { await LookIcons.Make(this); GetTree().Quit(); return; }
        if (Only == "look-cast") { await CastSheet(); GetTree().Quit(); return; }
        if (Only == "look-flow") { await LookFlow(); GetTree().Quit(); return; }
        if ("look-new".Contains(Only) || Only.StartsWith("look-new")) { M.Ui.NewPilot("Hauler", (_, _) => { }, () => { }); foreach (var pg in new[] { "Head", "Hair", "Body" }) { M.Ui.LookTo(pg, new Style()); await Frames(30); Save("look-new-" + pg.ToLowerInvariant()); } M.Ui.Close(); }
        void Rich(World w, Player p) { p.Style = new Style(); p.Credits = 12480; foreach (var k in new[] { "Top:1", "Top:4", "Top:5", "Hat:2" }) p.Owned.Add(k); foreach (var (n, t, c) in new[] { ("Work", 0, 0), ("Shore leave", 4, 2), ("Yard", 1, 1) }) { p.Style[Sty.Top] = t; p.Style[Sty.TopMain] = c; w.Submit(p.Id, new CStyle("save", "", n)); w.Tick(); } p.Style = new Style(); }
        foreach (var pg in new[] { "Clothes", "Accessories", "Outfits" }) await Shot("look-locker-" + pg.ToLowerInvariant(), (w, p, s) => { Stand(p, -1, -2.4); Aim2(p, new(-2, 1.2, -1.5)); Rich(w, p); }, 20, 30, () => { M.Ui.Locker(); M.Ui.LookTo(pg, null); });
        foreach (var pg in new[] { "Colours", "Markings", "Helmet" }) await Shot("look-rack-" + pg.ToLowerInvariant(), (w, p, s) => { Stand(p, 1.4, 0.2); Aim2(p, new(1.4, 1.2, -0.8)); Rich(w, p); if (pg == "Colours") { w.Submit(p.Id, new CSyn("found", "", "Iron Wake")); w.Tick(); } }, 20, 30, () => { M.Ui.SuitRack(); M.Ui.LookTo(pg, null); });
        for (int i = 0; i < 3; i++) { int t = i; await Shot("look-shop-" + t, (w, p, s) => { Docked(w, s, p); Stand(p, 34.9, -10); Aim2(p, new(34.9, 1.3, -11.6)); Rich(w, p); }, 20, 30, () => M.Ui.Outfitter(t)); }
        await Shot("look-stand", (w, p, s) => { Docked(w, s, p); Stand(p, 33.6, -8.9); Aim2(p, new(34.9, 1.2, -11.6)); }, 40);
        foreach (var (n, i) in new[] { ("st1", 1), ("st2", 2), ("st3", 3), ("st4", 4) }) await Shot("look-at-" + n, (w, p, s) => { if (w.Site("home/" + n) is { } st) Stood(w, p, s, st); }, 50);
        static void Stood(World w, Player p, Ship s, SiteDef st) { var f = w.DefOf(st).Fixtures.First(f => f.Kind == Fx.Outfitter); var c = f.Box.Center; var side = new D3(f.Face.Z, 0, f.Face.X); var e = c + f.Face * 2.6 + side * 0.9; Put(w, p, s, st.Id, new(e.X, f.Box.Min.Y, e.Z), new(c.X, f.Box.Min.Y + 1.2, c.Z)); }
        foreach (var ty in new[] { "Outpost", "City" }) await Shot("look-at-" + ty.ToLowerInvariant(), (w, p, s) => { if (w.Sys.Sites.FirstOrDefault(x => x.Def == "station" && x.Type == ty) is { } st) Stood(w, p, s, st); }, 50, 5);
        await Shot("look-cupboard", (w, p, s) => { Stand(p, -1.0, -2.2); Aim2(p, new(-1.8, 1.3, -1.5)); }, 20);
        GetTree().Quit();
    }
}
