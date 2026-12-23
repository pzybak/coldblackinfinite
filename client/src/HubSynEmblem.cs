using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Syndicate tab's emblem editor: the layers (the top one first, dragged to reorder), the emblem large on a grid (the chosen layer dragged to move it) with how it looks small, beside a name and painted on a hull,
/// and for the chosen layer its shape, colour, size, turn, mirror, flip and delete. Save sends the whole emblem; for a syndicate not yet founded it is kept for the founding.</summary>
public partial class Ui
{
    /// <summary>The emblem being edited, the layer chosen (an index into its layers, bottom first) and the page to go back to.</summary>
    Emblem _em = new(); int _emSel; string _emBack = "settings";

    /// <summary>Opens the editor on a copy of an emblem.</summary>
    public void SynEdit(Emblem e, string back) { _em = Emblems.Copy(e); _emSel = _em.Layers.Count - 1; _emBack = back; SynGo("emblem"); }
    EmblemLayer? EmLayer => _emSel >= 0 && _emSel < _em.Layers.Count ? _em.Layers[_emSel] : null;

    void SynEmblem()
    {
        var y = Syn.Syn; if (y != null ? !World.Can(y, P.Id, Perm.Emblem) : _emBack != "found") { _synPage = "overview"; SynFill(); return; }
        if (_em.Layers.Count == 0) _em = Emblems.Default(y?.Name ?? World.SynName(_synName)); _emSel = Math.Clamp(_emSel, 0, _em.Layers.Count - 1);
        var page = Ux.Col(_body, 14); page.SizeFlagsVertical = SizeFlags.ExpandFill; var hd = Ux.Row(page, 14);
        var back = Ux.Text(hd, "\u2039 " + (_emBack == "found" ? "Syndicate" : char.ToUpper(_emBack[0]) + _emBack[1..]), 14, Ux.Muted); back.MouseFilter = MouseFilterEnum.Stop; back.MouseDefaultCursorShape = CursorShape.PointingHand;
        back.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Ux.Clicked?.Invoke(); EmLeave(); } }; Ux.Caps(hd, "Emblem", 20, Ux.Strong, 0.08f);
        var cols = Ux.Row(page, 0); cols.SizeFlagsVertical = SizeFlags.ExpandFill;
        // layers
        var a = Ux.Col(cols, 6); a.CustomMinimumSize = new(260, 0); var lh = Ux.Row(a, 8); HubBits.Head(lh, "Layers"); Ux.Spring(lh); Ux.Text(lh, $"{_em.Layers.Count} of {Emblems.Most}", 13, Ux.Faint);
        for (int i = _em.Layers.Count - 1; i >= 0; i--) EmRow(a, i);
        HubBits.Gap(a, 0); HubBits.Big(a, "Add layer", Ux.Kind.Secondary, () => { _em.Layers.Insert(_emSel + 1, new() { Shape = "star", Colour = 0, Size = 30 }); _emSel++; Refill(); }, _em.Layers.Count < Emblems.Most).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        cols.AddChild(new Control { CustomMinimumSize = new(26, 0) }); cols.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = MouseFilterEnum.Ignore });
        // the emblem, large and small
        var mid = new CenterContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; cols.AddChild(mid); var mc = Ux.Col(mid, 22); EmCanvas(mc);
        var prev = Ux.Row(mc, 18); prev.Alignment = BoxContainer.AlignmentMode.Center; EmblemArt.Tile(prev, () => _em, 44, 35, true); var nm = Ux.Row(prev, 8); EmblemArt.View(nm, () => _em, 22, false, true); Ux.Text(nm, y?.Name ?? World.SynName(_synName), 13, Ux.Muted);
        var hull = new PanelContainer(); hull.AddThemeStyleboxOverride("panel", new CutBox { Grad = true, Fill = new("59616b"), Fill2 = new("3c434b"), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 10, ContentMarginBottom = 10 }); prev.AddChild(hull); EmblemArt.View(hull, () => _em, 36, true, true);
        cols.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = MouseFilterEnum.Ignore }); cols.AddChild(new Control { CustomMinimumSize = new(26, 0) });
        // the chosen layer
        var b = Ux.Col(cols, 8); b.CustomMinimumSize = new(330, 0); var l = EmLayer!;
        HubBits.Head(b, "Shape"); var grid = new GridContainer { Columns = 7 }; grid.AddThemeConstantOverride("h_separation", 5); grid.AddThemeConstantOverride("v_separation", 5); b.AddChild(grid);
        foreach (var s in Emblems.Shapes.Where(s => !s.Base).Concat(Emblems.Shapes.Where(s => s.Base))) EmShape(grid, s, l.Shape == s.Id);
        HubBits.Gap(b, 0); HubBits.Head(b, "Colour"); var sw = new GridContainer { Columns = 6 }; sw.AddThemeConstantOverride("h_separation", 10); sw.AddThemeConstantOverride("v_separation", 10); b.AddChild(sw);
        for (int i = 0; i < Emblems.Palette.Length; i++) EmSwatch(sw, i, l.Colour == i);
        HubBits.Gap(b, 0); HubBits.Head(b, "Place");
        EmSlider(b, "Size", Emblems.SizeLeast, Emblems.SizeMost, l.Size, x => { if (EmLayer is { } q) q.Size = (int)x; }, x => $"{x:0}%");
        EmSlider(b, "Turn", 0, 359, l.Turn, x => { if (EmLayer is { } q) q.Turn = (int)x; }, x => $"{x:0}°");
        var fl = Ux.Row(b, 6); foreach (var (name, on, act) in new (string, bool, Action)[] { ("Mirror", l.Mirror, () => l.Mirror = !l.Mirror), ("Flip", l.Flip, () => l.Flip = !l.Flip) })
        { var bt = HubBits.Big(fl, name, Ux.Kind.Secondary, () => { act(); Refill(); }); bt.SizeFlagsHorizontal = SizeFlags.ExpandFill; if (on) foreach (var s in new[] { "font_color", "font_hover_color", "font_focus_color" }) bt.AddThemeColorOverride(s, Ux.Light); }
        HubBits.Big(fl, "Delete", Ux.Kind.Danger, () => { _em.Layers.RemoveAt(_emSel); _emSel = Math.Max(0, _emSel - 1); Refill(); }, _em.Layers.Count > 1).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        HubBits.Fill(b); var end = Ux.Row(b, 8); HubBits.Big(end, "Cancel", Ux.Kind.Secondary, EmLeave).SizeFlagsHorizontal = SizeFlags.ExpandFill; HubBits.Big(end, "Save", Ux.Kind.Grad, EmSave).SizeFlagsHorizontal = SizeFlags.ExpandFill;
    }
    /// <summary>A layer in the list: the handle it is dragged by, its shape in its colour, its name and its colour.</summary>
    void EmRow(Container p, int i)
    {
        var l = _em.Layers[i]; bool on = i == _emSel; var box = Ux.Item(p, on, () => { _emSel = i; Refill(); }, null, new(10, 8));
        if (!on) { var cb = (CutBox)box.GetThemeStylebox("panel"); cb.Fill = Ux.A(Colors.White, 0.03f); cb.Edge = Ux.Line; }
        var r = Ux.Row(box, 10); Ux.Glyph(r, "drag", 14, Ux.Faint); var sh = l.Shape; int col = l.Colour; r.AddChild(new Drawn { CustomMinimumSize = new(22, 22), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => { if (EmblemArt.Shape(sh, col, 22) is { } t) d.DrawTextureRect(t, new(0, 0, 22, 22), false); } });
        Ux.Text(r, Emblems.Shape(l.Shape)?.Name ?? l.Shape, 15, on ? Ux.Light : Ux.Body).SizeFlagsHorizontal = SizeFlags.ExpandFill;
        r.AddChild(new Drawn { CustomMinimumSize = new(14, 14), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => { d.DrawRect(new(0, 0, 14, 14), new Color(Emblems.Palette[col])); d.DrawRect(new(0.5f, 0.5f, 13, 13), Ux.Edge, false, 1); } });
        box.SetDragForwarding(Callable.From<Vector2, Variant>(at => { var pv = Ux.Text(null, Emblems.Shape(l.Shape)?.Name ?? l.Shape, 15, Ux.Light); box.SetDragPreview(pv); return i; }),
            Callable.From<Vector2, Variant, bool>((at, d) => d.VariantType == Variant.Type.Int), Callable.From<Vector2, Variant>((at, d) => EmMove((int)d, i)));
    }
    /// <summary>Moves a layer to another's place in the order, keeping it chosen.</summary>
    void EmMove(int from, int to)
    {
        if (from == to || from < 0 || from >= _em.Layers.Count || to < 0 || to >= _em.Layers.Count) return; var l = _em.Layers[from]; _em.Layers.RemoveAt(from); _em.Layers.Insert(to, l); _emSel = to; Refill();
    }
    /// <summary>The emblem large over a faint grid, the chosen layer boxed; dragging on it moves the chosen layer.</summary>
    void EmCanvas(Container p)
    {
        const float S = 340, E = 300; var c = new Drawn { CustomMinimumSize = new(S, S), Live = true, MouseFilter = MouseFilterEnum.Stop, MouseDefaultCursorShape = CursorShape.Move };
        c.D = d =>
        {
            d.DrawRect(new(0, 0, S, S), Ux.Inset); for (float x = 33; x < S; x += 34) { d.DrawRect(new(x, 0, 1, S), Ux.A(Colors.White, 0.04f)); d.DrawRect(new(0, x, S, 1), Ux.A(Colors.White, 0.04f)); } d.DrawRect(new(0.5f, 0.5f, S - 1, S - 1), Ux.Line, false, 1);
            float o = (S - E) / 2; if (EmblemArt.Tex(_em, (int)E) is { } t) d.DrawTextureRect(t, new(o, o, E, E), false);
            if (EmLayer is { } l) { float w = E * l.Size / 100f * (Emblems.Shape(l.Shape)?.Base == true ? 0.9f : 0.85f), cx = o + E * (50 + l.X / 2f) / 100, cy = o + E * (50 + l.Y / 2f) / 100; var r = new Rect2(cx - w / 2, cy - w / 2, w, w); Dashed(d, r, Ux.Light); }
        };
        Vector2? last = null;
        c.GuiInput += e =>
        {
            if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } mb) last = mb.Pressed ? mb.Position : null;
            else if (e is InputEventMouseMotion mm && last is { } at && EmLayer is { } l) { var dl = (mm.Position - at) * 200 / E; int nx = Math.Clamp(l.X + (int)Math.Round(dl.X), -Emblems.Span, Emblems.Span), ny = Math.Clamp(l.Y + (int)Math.Round(dl.Y), -Emblems.Span, Emblems.Span); if (nx != l.X) { l.X = nx; last = at with { X = mm.Position.X }; } if (ny != l.Y) { l.Y = ny; last = (last ?? at) with { Y = mm.Position.Y }; } }
        };
        p.AddChild(c);
    }
    static void Dashed(CanvasItem d, Rect2 r, Color c)
    {
        void Line(Vector2 a, Vector2 b) { float len = (b - a).Length(); var u = (b - a) / len; for (float s = 0; s < len; s += 6) d.DrawLine(a + u * s, a + u * Math.Min(len, s + 3), c, 1); }
        Line(r.Position, new(r.End.X, r.Position.Y)); Line(new(r.End.X, r.Position.Y), r.End); Line(r.End, new(r.Position.X, r.End.Y)); Line(new(r.Position.X, r.End.Y), r.Position);
    }
    /// <summary>A shape in the picker, lit when it is the chosen layer's.</summary>
    void EmShape(Container p, EmblemShape s, bool on)
    {
        var b = new Button { CustomMinimumSize = new(42, 42), TooltipText = s.Name, FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand };
        var box = new CutBox { Fill = on ? Ux.A(Ux.Amber, 0.14f) : Ux.Seg, Edge = on ? Ux.A(Ux.Amber, 0.55f) : Ux.Line };
        foreach (var st in new[] { "normal", "pressed", "hover_pressed", "disabled" }) b.AddThemeStyleboxOverride(st, box); b.AddThemeStyleboxOverride("hover", box.With(x => x.Fill = on ? x.Fill : new("1b2430"))); b.AddThemeStyleboxOverride("focus", box.With(x => { x.Fill = Colors.Transparent; x.Edge = Ux.A(Ux.Light, 0.8f); }));
        var id = s.Id; var col = on ? Ux.Light : Ux.Body2; b.AddChild(new Drawn { Position = new(9, 9), Size = new(24, 24), D = d => { if (EmblemArt.White(id, 24) is { } t) d.DrawTextureRect(t, new(0, 0, 24, 24), false, col); } });
        b.Pressed += () => { Ux.Clicked?.Invoke(); if (EmLayer is { } l) { l.Shape = id; Refill(); } }; p.AddChild(b);
    }
    /// <summary>A colour in the palette, ringed when it is the chosen layer's.</summary>
    void EmSwatch(Container p, int i, bool on)
    {
        var b = new Button { CustomMinimumSize = new(26, 26), Flat = true, FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, MouseDefaultCursorShape = CursorShape.PointingHand }; var col = new Color(Emblems.Palette[i]);
        foreach (var st in new[] { "normal", "hover", "pressed", "hover_pressed", "focus" }) b.AddThemeStyleboxOverride(st, new StyleBoxEmpty());
        b.AddChild(new Drawn { Size = new(26, 26), D = d => { d.DrawRect(new(0, 0, 26, 26), col); if (on) d.DrawRect(new(-3, -3, 32, 32), Ux.Light, false, 2); else d.DrawRect(new(0.5f, 0.5f, 25, 25), Ux.Edge, false, 1); } });
        b.Pressed += () => { Ux.Clicked?.Invoke(); if (EmLayer is { } l) { l.Colour = i; Refill(); } }; p.AddChild(b);
    }
    /// <summary>A slider for the chosen layer, its name at the left and its value at the right; the emblem follows it as it moves.</summary>
    void EmSlider(Container p, string name, double lo, double hi, double v, Action<double> set, Func<double, string> say)
    {
        var r = Ux.Row(p, 10); var n = Ux.Text(r, name, 14, Ux.Muted); n.CustomMinimumSize = new(62, 0); var s = Ux.Slider(r, lo, hi, v, set, say, 0, 1); s.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        if (s.GetChild(1) is Label l) { l.AddThemeFontSizeOverride("font_size", 14); l.CustomMinimumSize = new(40, 0); }
    }
    void EmLeave() { var to = _emBack == "found" ? "overview" : _emBack; _em = new(); SynGo(to); }
    void EmSave()
    {
        if (Emblems.Check(_em) is { } no) { M.Hud.Msg(no); return; }
        if (_emBack == "found") _foundEmblem = Emblems.Copy(_em); else if (Syn.Syn is { } y && Emblems.Text(_em) != Emblems.Text(y.Emblem)) M.Send(new CSyn("emblem", "", Emblems.Text(_em)));
        EmLeave();
    }
}
