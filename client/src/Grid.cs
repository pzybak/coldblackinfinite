using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>One container drawn as squares. Which square holds what lives in the simulation; this only draws it and turns clicks into commands.</summary>
public partial class SlotView : Control
{
    public Ui U = null!; public string Store = ""; public int Cols = 9, Hover = -1; bool Pack => Store == "pack" && !Sel;
    /// <summary>The cargo hold's way (mockup TermHold): a click or the controller's cursor picks a square, which the screen's buttons then move; squares of Sq pixels, the pack's in plain order.</summary>
    public bool Sel; public float Sq = 52;
    /// <summary>In the hub the pack has bigger cut squares, with QUICK SLOTS named over its bottom row.</summary>
    bool Big => Pack && U.InHub; float S => Sel ? Sq : Big ? 68 : 58; float G => Sel || Big ? 8 : 4; float Gap => Big ? 43 : 12;
    World.Container? C => U.M.W is { } w ? w.Store(U.M.P, Store) : null; public int Count => C is { } c ? Math.Max(c.Slots, c.Grid.S.Count) : 0;
    public override void _Ready() { FocusMode = FocusModeEnum.All; FocusEntered += () => U.Entered(this); if (Sel) AddThemeStyleboxOverride("focus", new StyleBoxEmpty());   /* the picked square shows where the cursor is */ FocusExited += () => { if (!U.Moving) Hover = -1; }; int rows = (Count + Cols - 1) / Cols; CustomMinimumSize = new(Cols * (S + G) - G, rows * (S + G) - G + (Pack ? Gap - G : 0)); SizeFlagsHorizontal = SizeFlags.ShrinkBegin; MouseExited += () => Hover = -1; U.Views.Add(this); }
    public override void _ExitTree() => U.Views.Remove(this);
    /// <summary>The pack shows its first nine squares, the quick slots, as a separate bottom row.</summary>
    public Rect2 At(int i) { int r = i / Cols, rows = (Count + Cols - 1) / Cols; float y = r * (S + G); if (Pack) y = r == 0 ? (rows - 1) * (S + G) - G + Gap : (r - 1) * (S + G); return new(i % Cols * (S + G), y, S, S); }
    public int Hit(Vector2 p) { for (int i = 0; i < Count; i++) if (At(i).HasPoint(p)) return i; return -1; }
    public override void _Process(double d) => QueueRedraw();
    public override void _GuiInput(InputEvent e)
    {
        if (Sel) { SelInput(e); return; } if (e is InputEventMouseMotion m) Hover = Hit(m.Position);
        if (e is InputEventMouseButton b && b.ButtonIndex is MouseButton.Left or MouseButton.Right) { var mb = (InputEventMouseButton)e; if (mb.Pressed) U.SlotDown(this, Hit(mb.Position), mb.ButtonIndex == MouseButton.Right, mb.ShiftPressed); else U.SlotUp(); AcceptEvent(); }
    }
    public override void _Draw()
    {
        if (C is not { } c) return; if (Sel) { SelDraw(c); return; } if (Big) { BigDraw(c); return; } for (int i = 0; i < Count; i++)
        {
            var r = At(i); var s = i < c.Grid.S.Count ? c.Grid.S[i] : null; int n = s?.N ?? 0; if (U.Held is { } h && h.from == Store && h.i == i) n -= h.n; DrawRect(r, new Color("0a0d0f")); DrawRect(new(r.Position, new(S, 2)), new Color(0, 0, 0, 0.6f)); DrawRect(r.Grow(-0.5f), i == Hover ? new("f2a33a") : new Color("3a3d3c"), false, i == Hover ? 2 : 1);
            if (Pack && i < 9) DrawString(Type.Bold, r.Position + new Vector2(4, 14), $"{i + 1}", HorizontalAlignment.Left, -1, 13, new Color(0.85f, 0.82f, 0.75f, 0.4f)); if (s != null && n > 0) Item(this, s.Id, n, r, U.M.P.Tracked.Contains(s.Id));
        }
    }
    static readonly CutBox Empty = new() { Fill = Ux.SlotEmpty, Edge = Ux.SlotEmptyEdge }, Full = new() { Fill = Ux.SlotFull, Edge = Ux.SlotFullEdge }, Held_ = new() { Fill = Ux.A(Ux.Amber, 0.12f), Edge = Ux.A(Ux.Amber, 0.8f), Glow = Ux.Amber, GlowR = 10 }, Over = new() { Fill = Ux.A(Ux.Amber, 0.06f), Edge = Ux.A(Ux.Light, 0.7f) };
    void SelInput(InputEvent e)
    {
        if (e is InputEventMouseMotion m) { Hover = Hit(m.Position); if ((m.ButtonMask & MouseButtonMask.Left) != 0) U.SelDrag(this, Hover); }
        else if (e is InputEventMouseButton b && b.ButtonIndex is MouseButton.Left or MouseButton.Right) { if (b.Pressed) U.SelDown(this, Hit(b.Position), b.ButtonIndex == MouseButton.Right, b.DoubleClick || b.ShiftPressed); else U.SelUp(); AcceptEvent(); }
    }
    static readonly CutBox SelEmpty = new() { Fill = Ux.Inset, Edge = new("1c2430") }, SelFull = new() { Fill = Ux.Seg, Edge = Ux.Line };
    /// <summary>The hold's squares: dark when empty, the picked one lit amber with a glow, quick slot numbers on the pack's first nine.</summary>
    void SelDraw(World.Container c)
    {
        var ci = GetCanvasItem(); var pk = U.Picked;
        for (int i = 0; i < Count; i++)
        {
            var r = At(i); var s = i < c.Grid.S.Count ? c.Grid.S[i] : null; int n = s?.N ?? 0; if (U.Held is { } h && h.from == Store && h.i == i) n -= h.n; bool full = s != null && n > 0, on = pk.store == Store && pk.i == i;
            Ux.Box(ci, r, on ? Held_ : i == Hover && !Pad.On ? Over : full ? SelFull : SelEmpty); if (full) { DrawTextureRect(ItemArt.Icon(s!.Id), r.Grow(-8), false); if (U.M.P.Tracked.Contains(s.Id)) DrawTextureRect(Art.Glyph("pin"), new(r.Position + new Vector2(r.Size.X - 16, 4), new(12, 12)), false, Ux.Amber); }
            if (Store == "pack" && i < 9) DrawString(Ux.Bold, r.Position + new Vector2(8, 14), $"{i + 1}", HorizontalAlignment.Left, -1, 11, on ? Ux.Light : Ux.Faint);
            if (full && n > 1) { var t = n.ToString(); var at = r.End - new Vector2(Ux.Bold.GetStringSize(t, HorizontalAlignment.Left, -1, 14).X + 6, 5); DrawString(Ux.Bold, at + new Vector2(1, 1), t, HorizontalAlignment.Left, -1, 14, new Color(0, 0, 0, 0.8f)); DrawString(Ux.Bold, at, t, HorizontalAlignment.Left, -1, 14, Ux.Strong); }
        }
    }
    /// <summary>The hub's pack: cut squares, the one in hand lit amber, quick slot numbers in the corner, counts in Titillium.</summary>
    void BigDraw(World.Container c)
    {
        var p = U.M.P; var ci = GetCanvasItem(); DrawString(Ux.Wide(Ux.Sz.Label, 0.16f), new(0, 3 * (S + G) - G + 30), "QUICK SLOTS", HorizontalAlignment.Left, -1, Ux.Sz.Label, Ux.Muted);
        for (int i = 0; i < Count; i++)
        {
            var r = At(i); var s = i < c.Grid.S.Count ? c.Grid.S[i] : null; int n = s?.N ?? 0; if (U.Held is { } h && h.from == Store && h.i == i) n -= h.n; bool held = i < 9 && i == p.Slot && p.Load == null && s != null;
            Ux.Box(ci, r, held ? Held_ : i == Hover ? Over : s != null && n > 0 ? Full : Empty); if (s != null && n > 0) { DrawTextureRect(ItemArt.Icon(s.Id), r.Grow(-9), false); if (p.Tracked.Contains(s.Id)) DrawTextureRect(Art.Glyph("pin"), new(r.Position + new Vector2(r.Size.X - 18, 4), new(13, 13)), false, Ux.Amber); }
            if (i < 9) DrawString(Ux.Bold, r.Position + new Vector2(12, 16), $"{i + 1}", HorizontalAlignment.Left, -1, 13, held ? Ux.Light : Ux.Faint);
            if (n > 1) { var t = n.ToString(); var at = r.End - new Vector2(Ux.Bold.GetStringSize(t, HorizontalAlignment.Left, -1, 14).X + 7, 6); DrawString(Ux.Bold, at + new Vector2(1, 1), t, HorizontalAlignment.Left, -1, 14, new Color(0, 0, 0, 0.8f)); DrawString(Ux.Bold, at, t, HorizontalAlignment.Left, -1, 14, Ux.Strong); }
        }
    }
    public static void Item(Control c, string id, int n, Rect2 r, bool pin = false) { c.DrawTextureRect(ItemArt.Icon(id), r.Grow(-3), false); if (pin) c.DrawTextureRect(Art.Glyph("pin"), new(r.Position + new Vector2(r.Size.X - 17, 3), new(14, 14)), false, new("f2a33a")); if (n > 1) { var t = n.ToString(); var p = r.End - new Vector2(Pen.Len(Type.Bold, t, 20) + 4, 4); c.DrawString(Type.Bold, p + new Vector2(1.5f, 1.5f), t, HorizontalAlignment.Left, -1, 20, Colors.Black); c.DrawString(Type.Bold, p, t, HorizontalAlignment.Left, -1, 20, Colors.White); } }
}

public partial class Ui
{
    public (string from, int i, string id, int n)? Held; public readonly List<SlotView> Views = new(); SlotView? _downV; int _downI = -1; Pen _over = null!;
    void InitGrid() { _over = new Pen { D = Overlay, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 50 }; AddChild(_over); _over.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); }
    /// <summary>Where the open window is on screen: outside it, a held stack is dropped.</summary>
    Rect2 Window_() => InHub ? _hubFrame.GetGlobalRect() : _panel.GetGlobalRect();
    Layout? Grid(string s) => M.W != null ? W.Store(P, s)?.Grid : null;
    string Other(string s) => s == "pack" ? Views.FirstOrDefault(v => v.Store != "pack")?.Store ?? "" : "pack";
    public void SlotDown(SlotView v, int i, bool right, bool shift)
    {
        _downV = null; if (i < 0) return; if (Held is { } h) { Place(v, i, right ? 1 : h.n); return; } if (Grid(v.Store) is not { } g || i >= g.S.Count || g.S[i] is not { } s) return;
        if (shift) { if (Other(v.Store) is { Length: > 0 } o) M.Send(new CSlot(v.Store, i, o)); else if (v.Store == "pack") { int to = Enumerable.Range(i < 9 ? 9 : 0, i < 9 ? 27 : 9).FirstOrDefault(k => g.S[k] == null, -1); if (to >= 0) M.Send(new CSlot("pack", i, "pack", to)); } return; }
        Held = (v.Store, i, s.Id, right ? (s.N + 1) / 2 : s.N); _downV = v; _downI = i; M.Snd.Play("click", 0.25f, 1.3f, true);
    }
    public void SlotUp()
    {   // released somewhere else: that was a drag
        if (Held == null || _downV == null) return; var m = GetGlobalMousePosition(); foreach (var v in Views) { int j = v.Hit(m - v.GlobalPosition); if (j < 0) continue; if (v != _downV || j != _downI) Place(v, j, Held.Value.n); _downV = null; return; } if (!Window_().HasPoint(m)) DropHeld(); _downV = null;
    }
    void Place(SlotView v, int j, int n) { var h = Held!.Value; if (v.Store == h.from && j == h.i) { Held = n >= h.n ? null : h with { n = h.n - n }; return; } M.Send(new CSlot(h.from, h.i, v.Store, j, n)); Held = n >= h.n ? null : h with { n = h.n - n }; }
    void DropHeld() { if (Held is { } h) { M.Send(new CSlot(h.from, h.i, "ground", -1, h.n)); Held = null; } }
    public override void _UnhandledInput(InputEvent e) { FrontInput(e); if (Held != null && e is InputEventMouseButton { Pressed: true } && !Window_().HasPoint(GetGlobalMousePosition())) { DropHeld(); AcceptEvent(); } }
    /// <summary>Keys that act on the square under the mouse. Returns false if the key means nothing here.</summary>
    public bool SlotKey(Key k)
    {
        var v = Views.FirstOrDefault(v => v.Hover >= 0); if (v == null || Grid(v.Store) is not { } g || v.Hover >= g.S.Count || g.S[v.Hover] is not { } s) return false;
        if (k is >= Key.Key1 and <= Key.Key9) M.Send(new CSlot(v.Store, v.Hover, "pack", (int)(k - Key.Key1))); else if (k == Key.Q) M.Send(new CSlot(v.Store, v.Hover, "ground")); else if (k == Key.T) M.Send(new CItem("track", s.Id)); else if (k == Key.F && v.Store == "pack" && Items.Get(s.Id).Use != "") M.Send(new CItem("use", s.Id)); else return false; return true;
    }
    // ---- the controller's cursor: it lives in whichever squares have the focus, and leaves them for the screen's buttons at their edge
    public bool Moving; Vector2 _focusAt;
    SlotView? Cur => GetViewport().GuiGetFocusOwner() as SlotView;
    public bool InGrid => Open && Cur is { } v && v.IsVisibleInTree();
    Vector2 Centre(SlotView v, int i) => v.GlobalPosition + v.At(i).GetCenter();
    /// <summary>Focus came to a set of squares: the cursor starts on the one nearest where it was before.</summary>
    public void Entered(SlotView v) { if (Moving) return; int best = 0; float d = float.MaxValue; for (int i = 0; i < v.Count; i++) { float q = Centre(v, i).DistanceSquaredTo(_focusAt); if (q < d) { d = q; best = i; } } Hover(v, best); }
    void Hover(SlotView v, int i) { foreach (var o in Views) o.Hover = -1; v.Hover = i; _focusAt = Centre(v, i); if (v.Sel) Picked = (v.Store, i); }
    /// <summary>Moves the cursor one square in a direction on the screen, into the next container if it is there, or off to the nearest button.</summary>
    public void GridMove(Vector2 d)
    {
        if (Cur is not { } v) return; if (v.Hover < 0) { Hover(v, 0); return; } var from = Centre(v, v.Hover); SlotView? bv = null; int bi = -1; float bs = float.MaxValue;
        foreach (var o in Views) { if (!o.IsVisibleInTree()) continue; for (int i = 0; i < o.Count; i++) { var r = Centre(o, i) - from; float along = r.Dot(d); if (along < 8) continue; float s = along + Mathf.Abs(r.Cross(d)) * 3; if (s < bs) { bs = s; bv = o; bi = i; } } }
        if (bv != null) { if (bv != v) { Moving = true; bv.GrabFocus(); Moving = false; } Hover(bv, bi); M.Snd.Play("click", 0.12f, 1.6f, true); return; }
        var side = Mathf.Abs(d.X) > Mathf.Abs(d.Y) ? (d.X > 0 ? Side.Right : Side.Left) : (d.Y > 0 ? Side.Bottom : Side.Top); var next = v.FindValidFocusNeighbor(side); if (next != null && next is not SlotView) { v.Hover = -1; next.GrabFocus(); }
    }
    /// <summary>A controller button while the cursor is in the squares. Returns false if it means nothing here, so it does what it would anywhere.</summary>
    public bool GridButton(JoyButton b)
    {
        if (!InGrid || Cur is not { } v) return false; if (v.Sel) return SelButton(v, b); if (b is JoyButton.DpadUp or JoyButton.DpadDown or JoyButton.DpadLeft or JoyButton.DpadRight) return true;   // moved in Pad, with repeats
        if (v.Hover < 0) { if (b is JoyButton.A or JoyButton.X or JoyButton.Y) { Hover(v, 0); return true; } return false; }
        switch (b)
        {
            case JoyButton.A: SlotDown(v, v.Hover, false, false); return true;
            case JoyButton.X: SlotDown(v, v.Hover, true, false); return true;
            case JoyButton.Y: if (Held == null) SlotDown(v, v.Hover, false, true); return true;
            case JoyButton.RightShoulder: SlotKey(Key.F); return true;
            case JoyButton.LeftShoulder: if (Held != null) DropHeld(); else SlotKey(Key.Q); return true;
            case JoyButton.RightStick: SlotKey(Key.T); return true;
            case JoyButton.B: if (Held == null) return false; Held = null; return true;   // puts it back; with nothing held, B closes as anywhere
        }
        return false;
    }
    /// <summary>Where the held stack and the notes on a square are drawn from: the cursor's square, or the mouse.</summary>
    Vector2 Pointer(Pen p) => Pad.On && Cur is { Hover: >= 0 } v ? v.GlobalPosition + v.At(v.Hover).End - p.GlobalPosition - new Vector2(14, 14) : p.GetLocalMousePosition();
    void PadKeys(Pen p)
    {
        if (!Pad.On || !InGrid || InHub || InTerm) return; var t = $"{Pad.Name(JoyButton.A)} take, put   {Pad.Name(JoyButton.X)} half, one   {Pad.Name(JoyButton.Y)} send across   {Pad.Name(JoyButton.RightShoulder)} use   {Pad.Name(JoyButton.LeftShoulder)} drop   {Pad.Name(JoyButton.RightStick)} track price   {Pad.Name(JoyButton.B)} {(Held != null ? "put back" : "close")}";
        var r = _panel.GetGlobalRect(); var at = r.Position - p.GlobalPosition; p.R(at.X, at.Y + r.Size.Y + 6, r.Size.X, 30, new Color("0b0e10") with { A = 0.9f }); p.T(Type.Text, t, at.X + r.Size.X / 2, at.Y + r.Size.Y + 27, 16, new("d8d2bf"), 0);
    }
    void CheckHeld() { _over.QueueRedraw(); if (Held is not { } h) return; var s = Grid(h.from) is { } g && h.i < g.S.Count ? g.S[h.i] : null; if (!Open || s == null || s.Id != h.id) Held = null; else if (s.N < h.n) Held = h with { n = s.N }; }
    void Overlay(Pen p)
    {
        if (!Open || M.W == null) return; PadKeys(p); var m = Pointer(p); if (Held is { } h) { SlotView.Item(p, h.id, h.n, new(m - new Vector2(32, 32), new(64, 64))); return; }
        var v = Views.FirstOrDefault(v => v.Hover >= 0 && v.IsVisibleInTree()); if (v == null || Grid(v.Store) is not { } g || v.Hover >= g.S.Count || g.S[v.Hover] is not { } s) return; if (v.Sel) return; var it = Items.Get(s.Id); if (InHub) { HubTip(p, m, it, s.N); return; } var l = new List<(string t, Color c, int z)> { (it.Name, Ink, 24) }; if (it.Info != "") l.Add((Binds.Fill(it.Info), Dim, 18)); l.Add(($"{it.Bulk:0.#} bulk each, {it.Bulk * s.N:0.#} here", Dim, 18)); if (it.Heavy) l.Add(("Too big for a pack. Carried in both hands", Dim, 18)); if (W.BestBuyer(s.Id) is { } b) l.Add(($"Best price {b.price} cr at {W.Site(b.id)!.Name}", Amber, 18)); if (it.Use != "" && v.Store == "pack") l.Add((it.Use.StartsWith("learn") ? "E  study" : s.Id == "suit" ? "E  wear" : "E  use", Green, 18));
        float w = l.Max(x => Pen.Len(x.z > 20 ? Type.Bold : Type.Text, x.t, x.z)) + 24, hh = l.Sum(x => x.z * 1.25f) + 18; var at = m + new Vector2(20, 14); if (at.X + w > p.W) at.X = m.X - w - 12; if (at.Y + hh > p.H) at.Y = p.H - hh; p.R(at.X, at.Y, w, hh, new Color("0b0e10") with { A = 0.97f }); p.Box(at.X, at.Y, w, hh, new("6b5328"), 1); float y = at.Y + 8; foreach (var (t, c, z) in l) { y += z * 1.2f; p.T(z > 20 ? Type.Bold : Type.Text, t, at.X + 12, y - 3, z, c); }
    }

    /// <summary>The note on a square in the hub: the item's name, what it is, its bulk. No prices: they differ everywhere.</summary>
    void HubTip(Pen p, Vector2 m, Item it, int n)
    {
        var info = it.Info != "" ? Binds.Fill(it.Info) : ""; var lines = info == "" ? new List<string>() : WrapTo(info, Ux.Reg, 15, 320); string bulk = $"{it.Bulk:0.#}" + (n > 1 ? $"  ·  {it.Bulk * n:0.#} here" : "") + (it.Heavy ? "  ·  carried in both hands" : "");
        float w = Math.Max(Ux.Semi.GetStringSize(it.Name, HorizontalAlignment.Left, -1, 18).X, lines.Select(x => Ux.Reg.GetStringSize(x, HorizontalAlignment.Left, -1, 15).X).DefaultIfEmpty(0).Max()); w = Math.Max(w, Ux.Reg.GetStringSize(bulk, HorizontalAlignment.Left, -1, 15).X + 20) + 28; float h = 36 + lines.Count * 20 + 26;
        var at = m + new Vector2(20, 14); if (at.X + w > p.W) at.X = m.X - w - 12; if (at.Y + h > p.H) at.Y = p.H - h; Ux.Box(p.GetCanvasItem(), new(at, new(w, h)), new CutBox { Fill = Ux.Pop, Edge = Ux.Edge, Diag = true }); float y = at.Y + 28;
        p.DrawString(Ux.Semi, new(at.X + 14, y), it.Name, HorizontalAlignment.Left, -1, 18, Ux.Strong); foreach (var x in lines) { y += 20; p.DrawString(Ux.Reg, new(at.X + 14, y), x, HorizontalAlignment.Left, -1, 15, Ux.Muted); }
        y += 24; Ux.Icon(p, "bulk", new(at.X + 14, y - 13, 14, 14), Ux.Sub); p.DrawString(Ux.Reg, new(at.X + 34, y), bulk, HorizontalAlignment.Left, -1, 15, Ux.Sub);
    }
    static List<string> WrapTo(string s, Font f, int size, float w) { var r = new List<string>(); var l = ""; foreach (var x in s.Split(' ')) { var k = l == "" ? x : l + " " + x; if (f.GetStringSize(k, HorizontalAlignment.Left, -1, size).X > w && l != "") { r.Add(l); l = x; } else l = k; } if (l != "") r.Add(l); return r; }

    // ---- parts ----
    Pen Draw_(Container p, float w, float h, Action<Pen> d, bool live = true) { var q = new Pen { CustomMinimumSize = new(w, h), MouseFilter = MouseFilterEnum.Ignore, D = d }; p.AddChild(q); if (live) _live.Add(q); return q; } readonly List<Pen> _live = new();
    void Icon(Container p, string id, int n = 1, float s = 44, bool dim = false) { var q = Draw_(p, s, s, x => { x.Modulate = dim ? new(1, 1, 1, 0.4f) : Colors.White; SlotView.Item(x, id, n, new(0, 0, s, s)); }, false); q.TooltipText = Name(id); q.MouseFilter = MouseFilterEnum.Pass; q.SizeFlagsVertical = SizeFlags.ShrinkCenter; }
    VBoxContainer Store(Container p, string store, string title, bool all = false)
    {
        var v = new VBoxContainer(); v.AddThemeConstantOverride("separation", 6); p.AddChild(v); var r = Row(v); L(r, title, Amber, 18, true); if (all) B(r, "Take everything", () => { int n = Grid(store)?.S.Count ?? 0; for (int i = 0; i < n; i++) M.Send(new CSlot(store, i, "pack")); }); B(r, "Sort", () => M.Send(new CSlot(store, 0, "sort")));
        if (store[0] != 'b') Draw_(v, 554, 22, x => { if (M.W == null || W.Store(P, store) is not { } c) return; float f = (float)Math.Min(1, c.Used() / c.Max); x.R(0, 8, x.W - 110, 8, new("1c2022")); x.R(0, 8, (x.W - 110) * f, 8, f > 0.95f ? Red : Amber); x.T(Type.Text, $"{c.Used():0.#} / {c.Max:0}", x.W, 18, 18, Dim, 1); }); v.AddChild(new SlotView { U = this, Store = store }); return v;
    }
    void Keys_(string s) { if (InHub) { _keys.Add(("", s)); return; } var l = L((Container)_foot, s, Dim, 14, true); l.HorizontalAlignment = HorizontalAlignment.Right; l.SizeFlagsVertical = SizeFlags.ShrinkCenter; } const string SlotHelp = "Right-click half   Shift-click move across   1-9 quick slot   Q drop   T track price";
    void Recipe_(Container p, Recipe rc, Func<string, int> have, Action<Container> buttons, bool known = true) { var r = Row(p); r.CustomMinimumSize = new(0, 50); bool f = true; foreach (var (id, n) in rc.In) { if (!f) L(r, "+", Dim, 18).SizeFlagsVertical = SizeFlags.ShrinkCenter; f = false; Icon(r, id, n, 44, have(id) < n); } var a = new TextureRect { Texture = Art.Glyph("right"), CustomMinimumSize = new(22, 22), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, Modulate = Dim }; r.AddChild(a); Icon(r, rc.Out, rc.Count, 50, !known); L(r, known ? Name(rc.Out) : Name(rc.Out) + " (blueprint needed)", known ? Ink : Dim, 15, true).SizeFlagsVertical = SizeFlags.ShrinkCenter; buttons(r); }

    // ---- windows ----
    /* the cargo hold's screen is in TermHold.cs */
    void Loot(int i) => Show("loot", W.FrameDef(P.Frame).Fixtures.FirstOrDefault(f => f.Id == "box" + i)?.Name ?? "Container", 620, 690, () => { Store(_body, "box" + i, "Inside", true); Store(_body, "pack", "Your pack"); Done(); Keys_("Shift-click take   Q drop"); });
}
