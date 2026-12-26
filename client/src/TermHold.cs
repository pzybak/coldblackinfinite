using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The cargo hold's screen (mockup TermHold), in the terminals' frame: the hold's squares at the left and the pack's at the right, each under its bulk gauge;
/// between them Take, Take half and Stow move the picked stack across; under the pack a card tells what the picked stack is, its bulk, what this station pays for it and the best price heard.
/// A square is picked with a click or the controller's cursor; a double click, a drag, a right click or the controller's buttons move it. The header shows what the hold would fetch at the station docked at.</summary>
public partial class Ui
{
    /// <summary>The square picked on the hold's screen: "hold" or "pack" and its index.</summary>
    public (string store, int i) Picked = ("hold", 0);

    void HoldUi() { Picked = ("hold", 0); Term("hold", "Cargo hold", HoldPage, () => $"{Hold()}|{Bag()}|{Picked.store}|{W.StationOf(P)}", top: HoldWorth, brand: "", accent: Ux.Amber, money: false, sub: HoldSub(), glyph: "cargo"); }
    string HoldSub() { var s = Aboard; var st = W.StationOf(P); return (s?.Name ?? "") + (st != null && W.Site(st) is { } x ? " · Docked at " + x.Name : ""); }
    /// <summary>What the hold would fetch at the station docked at, by its board; nothing when not docked.</summary>
    void HoldWorth(HBoxContainer h)
    {
        var s = Aboard; var st = W.StationOf(P); if (s == null || st == null || !W.Prices.TryGetValue(st, out var b)) return;
        var v = Ux.Col(h, 0); Ux.Caps(v, "Hold worth here", 9, Ux.Muted, 0.16f).HorizontalAlignment = HorizontalAlignment.Right; var m = Ux.Money(v, World.Worth(W.Saleable(P, s), b), 24, Ux.Amber, 600, "", 18); m.Alignment = BoxContainer.AlignmentMode.End;
    }
    void HoldPage()
    {
        bool inPack = Picked.store == "pack"; var main = Ux.Row(_body, 36); main.SizeFlagsVertical = SizeFlags.ExpandFill;
        var a = Ux.Col(main, 10); a.CustomMinimumSize = new(560, 0); HoldHead(a, "hold", "Hold", " bulk", true); a.AddChild(new SlotView { U = this, Store = "hold", Sel = true, Cols = 9 });
        var mid = Ux.Col(main, 10); mid.CustomMinimumSize = new(150, 0); mid.Alignment = BoxContainer.AlignmentMode.Center;
        HoldBtn(mid, "Take", "arrow", true, !inPack, () => Across(false)); HoldBtn(mid, "Take half", "", false, false, () => Across(true)); HoldBtn(mid, "Stow", "back", false, inPack, () => Across(false));
        var b = Ux.Col(main, 10); b.SizeFlagsHorizontal = SizeFlags.ExpandFill; HoldHead(b, "pack", "Your pack", "", false); b.AddChild(new SlotView { U = this, Store = "pack", Sel = true, Cols = 6 });
        HubBits.Fill(b); b.AddChild(new Drawn { CustomMinimumSize = new(0, 112), Live = true, D = PickCard });
        var foot = Ux.Row(_body, 18); Ux.Btn(foot, "Close", Ux.Kind.Secondary, Close, true, 10, new(22, 10)); Ux.Spring(foot);
        string mv = inPack ? "stow" : "take";
        Ux.Keys(foot, Pad.On ? new[] { (Pad.Name(JoyButton.A), mv), (Pad.Name(JoyButton.X), mv + " half"), (Pad.Name(JoyButton.Y), "drop"), (Pad.Name(JoyButton.LeftShoulder) + " " + Pad.Name(JoyButton.RightShoulder), "hold or pack"), (Pad.Name(JoyButton.B), "close") }
            : new[] { ("Double-click", mv), ("Right-click", mv + " half"), ("Drag", "move"), ("Q", "drop"), ("Esc", "close") });
    }
    /// <summary>A store's name, its bulk gauge (amber, full or not) and what it holds of its most; the hold's has Sort.</summary>
    void HoldHead(Container p, string store, string name, string unit, bool lit)
    {
        var r = Ux.Row(p, 14); Ux.Caps(r, name, 11, lit ? new Color("e1e7ee") : Ux.Muted, 0.16f);
        Ux.Bar(r, () => M.W != null && W.Store(P, store) is { } c && c.Max > 0 ? (float)Math.Min(1, c.Used() / c.Max) : 0, 6);
        var c = W.Store(P, store); Ux.Text(r, c is { } x ? $"{x.Used():0.#} / {x.Max:0}{unit}" : "", 16, Ux.Sub);
        if (store == "hold") Ux.Btn(r, "Sort", Ux.Kind.Secondary, () => M.Send(new CSlot(store, 0, "sort")), true, 10, new(12, 8));
    }
    /// <summary>One of the buttons between the stores, lit amber when it is the move the picked stack wants.</summary>
    static void HoldBtn(Container p, string text, string icon, bool after, bool lit, Action a)
    {
        var b = Ux.Btn(p, text, Ux.Kind.Secondary, a, true, 10, new(0, 12)); b.SizeFlagsHorizontal = SizeFlags.Fill;
        if (icon != "")
        {   /* the arrow beside the word, both centred, as the mockup has it: a Button's own icon sits at its edge */
            var row = Ux.Row(null, 8); row.Alignment = BoxContainer.AlignmentMode.Center; row.MouseFilter = MouseFilterEnum.Ignore; b.AddChild(row); row.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); var ink = lit ? Ux.Light : Ux.Body;
            if (!after) Ux.Glyph(row, icon, 16, ink, 2.2f); Ux.Caps(row, b.Text, 10, ink, 0.14f); if (after) Ux.Glyph(row, icon, 16, ink, 2.2f); b.Text = ""; b.CustomMinimumSize = new(0, 40);
        }
        if (!lit) return; var on = new CutBox { Fill = Ux.A(Ux.Amber, 0.14f), Edge = Ux.A(Ux.Amber, 0.55f), ContentMarginTop = 12, ContentMarginBottom = 12 };
        foreach (var s in new[] { "normal", "hover", "pressed", "hover_pressed" }) b.AddThemeStyleboxOverride(s, s == "normal" ? on : on.With(x => x.Fill = Ux.A(Ux.Amber, 0.22f)));
        foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color", "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color" }) b.AddThemeColorOverride(s, Ux.Light);
    }
    /// <summary>The picked stack, if there is one.</summary>
    Stack? PickedStack => M.W != null && Grid(Picked.store) is { } g && Picked.i < g.S.Count ? g.S[Picked.i] : null;
    /// <summary>Moves the picked stack, or half of it, to the other store.</summary>
    void Across(bool half) { if (PickedStack is not { } s) return; var (st, i) = Picked; M.Send(new CSlot(st, i, st == "pack" ? "hold" : "pack", -1, half ? (s.N + 1) / 2 : s.N)); M.Snd.Play("click", 0.3f, 1.2f, true); }
    void DropPicked() { if (PickedStack != null) M.Send(new CSlot(Picked.store, Picked.i, "ground")); }
    /// <summary>The card under the pack: where the picked stack is, its name and count, its bulk, this station's price for it and the best heard.</summary>
    void PickCard(Drawn d)
    {
        if (M.W == null) return; float w = d.Size.X, h = d.Size.Y; Ux.Box(d.GetCanvasItem(), new(0, 0, w, h), new CutBox { Fill = Ux.A(Ux.Amber, 0.07f), Edge = Ux.A(Ux.Amber, 0.35f) });
        var cap = Ux.Wide(9, 0.16f); d.DrawString(cap, new(16, 24), (Picked.store == "pack" ? "SELECTED · IN YOUR PACK" : "SELECTED · IN THE HOLD"), HorizontalAlignment.Left, -1, 9, Ux.Amber);
        if (PickedStack is not { } s) { d.DrawString(Ux.Reg, new(16, 56), "Nothing picked. Choose a square.", HorizontalAlignment.Left, -1, 17, Ux.Faint); return; }
        var it = Items.Get(s.Id); var nm = Fit(Ux.Semi, 20, it.Name, w - 90); d.DrawString(Ux.Semi, new(16, 54), nm, HorizontalAlignment.Left, -1, 20, Ux.Strong); d.DrawString(Ux.Reg, new(22 + Ux.Semi.GetStringSize(nm, HorizontalAlignment.Left, -1, 20).X, 54), $"× {s.N}", HorizontalAlignment.Left, -1, 20, Ux.Muted);
        var st = W.StationOf(P); int bid = st != null && W.Prices.TryGetValue(st, out var b) ? b.Bid(s.Id) : 0; var best = W.BestBuyer(s.Id);
        float cw = (w - 32) / 3; var cols = new[] { ("Bulk", $"{it.Bulk * s.N:0.#}", new Color("e1e7ee")), ("Sells here for", bid > 0 ? $"{bid} each" : st == null ? "Not docked" : "Not bought here", bid > 0 ? new Color("e1e7ee") : Ux.Faint), ("Best price", best is { } x ? $"{x.price} · {W.Site(x.id)?.Name}" : "None heard", best != null ? SensorPlot.Green : Ux.Faint) };
        for (int k = 0; k < 3; k++) { var (l, v, c) = cols[k]; float x0 = 16 + k * cw; d.DrawString(Ux.Reg, new(x0, 80), l, HorizontalAlignment.Left, -1, 13, Ux.Faint); d.DrawString(Ux.Reg, new(x0, 101), Fit(Ux.Reg, 17, v, cw - 8), HorizontalAlignment.Left, -1, 17, c); }
    }
    /// <summary>Text cut to a width with an ellipsis.</summary>
    static string Fit(Font f, int size, string s, float w) { if (f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X <= w) return s; while (s.Length > 1 && f.GetStringSize(s + "…", HorizontalAlignment.Left, -1, size).X > w) s = s[..^1]; return s.TrimEnd() + "…"; }

    // ---- the picking itself, from the squares (client/src/Grid.cs)
    public void SelDown(SlotView v, int i, bool half, bool across)
    {
        _downV = null; if (i < 0) return; if (Held != null) { Place(v, i, Held.Value.n); return; } Picked = (v.Store, i); _downV = v; _downI = i; M.Snd.Play("click", 0.2f, 1.4f, true);
        if (half) Across(true); else if (across) Across(false);
    }
    /// <summary>The mouse moved off the square it went down on with the button held: that is a drag of the whole stack.</summary>
    public void SelDrag(SlotView v, int i) { if (Held != null || _downV != v || i == _downI || Grid(v.Store) is not { } g || _downI < 0 || _downI >= g.S.Count || g.S[_downI] is not { } s) return; Held = (v.Store, _downI, s.Id, s.N); }
    public void SelUp() { if (Held != null && _downV != null && _downV.Hit(GetGlobalMousePosition() - _downV.GlobalPosition) == _downI) { Held = null; _downV = null; return; } SlotUp(); }
    /// <summary>A controller button on the hold's squares: A takes or stows the stack, X half of it, Y drops it, the shoulders jump to the hold or the pack. B closes as anywhere.</summary>
    bool SelButton(SlotView v, JoyButton b)
    {
        switch (b)
        {
            case JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight: return true;
            case JoyButton.A: Across(false); return true;
            case JoyButton.X: Across(true); return true;
            case JoyButton.Y: DropPicked(); return true;
            case JoyButton.LeftShoulder or JoyButton.RightShoulder: if (Views.FirstOrDefault(o => o.Sel && o.Store == (b == JoyButton.LeftShoulder ? "hold" : "pack")) is { } to && to != v) to.GrabFocus(); return true;
        }
        return false;
    }
    /// <summary>After a refill: the controller's cursor goes back into the squares of the store it was in.</summary>
    void Refocus(string store) { if (Views.FirstOrDefault(v => v.Store == store && v.IsVisibleInTree()) is { } v && GetViewport().GuiGetFocusOwner() is not SlotView) { int h = v.Hover; Moving = true; v.GrabFocus(); Moving = false; if (h >= 0) Hover(v, h); else Entered(v); } }
}
