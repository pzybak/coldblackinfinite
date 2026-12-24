using Godot;
namespace ColdBlack.Client;

/// <summary>Small parts the Syndicate and Fleet tabs share, in the house style: section labels, small and outlined buttons, the online dot, a drop-down field, a pop-up menu, a split page and a list that scrolls.</summary>
public static class HubBits
{
    /// <summary>Icons these tabs draw that the kit does not have yet.</summary>
    public static void Icons()
    {
        Ux.Icons.TryAdd("edit", "<path d='M4 20h4L19 9l-4-4L4 16z'/>"); Ux.Icons.TryAdd("drag", "<path d='M8 6h8M8 12h8M8 18h8'/>");
        Ux.Icons.TryAdd("aim", "<circle cx='12' cy='12' r='9'/><path d='M12 3v4M12 17v4M3 12h4M17 12h4'/><circle cx='12' cy='12' r='2'/>"); Ux.Icons.TryAdd("padlock", "<rect x='5' y='11' width='14' height='10'/><path d='M8 11V8a4 4 0 0 1 8 0v3'/>");
    }
    /// <summary>A section label: Michroma 10, muted, tracked.</summary>
    public static Label Head(Container p, string s) => Ux.Caps(p, s, 10);
    /// <summary>A small button, as on a row (JOIN, SIGN, TAKE IN): Michroma 9.</summary>
    public static Button Small(Container p, string text, Ux.Kind k, Action a, bool on = true) => Ux.Btn(p, text, k, a, on, 9, new(12, 7), 0.12f);
    /// <summary>A page button (INVITE, DEPOSIT, LEAVE SYNDICATE): Michroma 10, the secondary ones with a rim.</summary>
    public static Button Big(Container p, string text, Ux.Kind k, Action a, bool on = true)
    {
        var b = Ux.Btn(p, text, k, a, on, 10, new(16, 11), 0.12f); b.CustomMinimumSize = new(0, 40); if (k == Ux.Kind.Secondary) Rim(b); if (k == Ux.Kind.Grad) Glow(b); return b;
    }
    /// <summary>Gives a button's boxes a 1 px rim.</summary>
    public static void Rim(Button b, Color? c = null) { foreach (var s in new[] { "normal", "hover", "pressed", "disabled", "hover_pressed" }) if (b.GetThemeStylebox(s) is CutBox x) b.AddThemeStyleboxOverride(s, x.With(y => y.Edge = c ?? Ux.Edge)); }
    /// <summary>The soft amber light round a primary button.</summary>
    public static void Glow(Button b) { foreach (var s in new[] { "normal", "hover" }) if (b.GetThemeStylebox(s) is CutBox x) b.AddThemeStyleboxOverride(s, x.With(y => { y.Glow = Ux.Amber; y.GlowR = 12; })); }
    /// <summary>The dot before a member: lit green with a glow when their game is on.</summary>
    public static Drawn Dot(Container p, bool on)
    {
        var d = new Drawn { CustomMinimumSize = new(9, 9), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, D = q => { var c = new Vector2(4.5f, 4.5f); if (on) for (int i = 4; i >= 1; i--) q.DrawCircle(c, 4.5f + i * 1.5f, Ux.A(Ux.Good, 0.06f)); q.DrawCircle(c, 4.5f, on ? Ux.Good : Ux.Edge); } };
        p.AddChild(d); return d;
    }
    /// <summary>A drop-down: the choice in a sunken box with ▾, opening a menu of choices under it.</summary>
    public static Button Drop(Container p, string text, Control host, Func<IList<(string text, Color col, Action a, bool sep)>> items, bool on = true)
    {
        var b = new Button { Text = text + " ▾", Alignment = HorizontalAlignment.Left, Disabled = !on, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FocusMode = Ux.Focusing() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
        var box = new CutBox { Fill = Ux.Inset, Edge = Ux.Edge, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 9, ContentMarginBottom = 9 };
        foreach (var s in new[] { "normal", "pressed", "disabled", "hover_pressed" }) b.AddThemeStyleboxOverride(s, box); b.AddThemeStyleboxOverride("hover", box.With(x => x.Edge = Ux.Faint)); b.AddThemeStyleboxOverride("focus", box.With(x => { x.Fill = Colors.Transparent; x.Edge = Ux.A(Ux.Light, 0.7f); }));
        b.AddThemeFontOverride("font", Ux.Reg); b.AddThemeFontSizeOverride("font_size", 15); foreach (var s in new[] { "font_color", "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, Ux.Strong);
        b.Pressed += () => { Ux.Clicked?.Invoke(); Menu(host, b, items(), b.Size.X, true); }; p.AddChild(b); return b;
    }
    /// <summary>A small pop-up menu by a control: under it, its right edge on the control's (or its left with left), over a veil that closes it on any click outside. The first item takes the focus, lit.</summary>
    public static Control Menu(Control host, Control at, IList<(string text, Color col, Action a, bool sep)> items, float width = 210, bool left = false)
    {
        Shut(); var veil = new Control { MouseFilter = Control.MouseFilterEnum.Stop }; host.AddChild(veil); veil.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect); _open = veil; if (Hosts.Add(host)) host.VisibilityChanged += Shut;
        veil.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true }) veil.QueueFree(); };
        var pc = new PanelContainer { Theme = Ux.Theme }; pc.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.Pop, Edge = Ux.Edge, ContentMarginLeft = 6, ContentMarginRight = 6, ContentMarginTop = 6, ContentMarginBottom = 6 }); veil.AddChild(pc);
        var v = Ux.Col(pc, 0); Button? first = null;
        foreach (var (text, col, a, sep) in items)
        {
            if (sep) { var m = new MarginContainer(); m.AddThemeConstantOverride("margin_top", 4); m.AddThemeConstantOverride("margin_bottom", 4); v.AddChild(m); Ux.Rule(m); }
            var b = new Button { Text = text, Alignment = HorizontalAlignment.Left, FocusMode = Control.FocusModeEnum.All, MouseDefaultCursorShape = Control.CursorShape.PointingHand };
            var off = new StyleBoxFlat { BgColor = Colors.Transparent, ContentMarginLeft = 12, ContentMarginRight = 12, ContentMarginTop = 9, ContentMarginBottom = 9 }; var lit = (StyleBoxFlat)off.Duplicate(); lit.BgColor = Ux.A(Ux.Amber, 0.12f);
            foreach (var s in new[] { "normal", "disabled" }) b.AddThemeStyleboxOverride(s, off); foreach (var s in new[] { "hover", "pressed", "focus", "hover_pressed" }) b.AddThemeStyleboxOverride(s, lit);
            b.AddThemeFontOverride("font", Ux.Reg); b.AddThemeFontSizeOverride("font_size", 15); b.AddThemeColorOverride("font_color", col); var hot = col == Ux.Bad ? Ux.Bad : Ux.Light;
            foreach (var s in new[] { "font_hover_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) b.AddThemeColorOverride(s, hot);
            b.Pressed += () => { Ux.Clicked?.Invoke(); veil.QueueFree(); a(); }; v.AddChild(b); first ??= b;
        }
        pc.CustomMinimumSize = new(width, 0); var r = at.GetGlobalRect(); var hr = host.GetGlobalRect();
        pc.Position = new Vector2(left ? r.Position.X : r.End.X - width, r.End.Y + 4) - hr.Position; first?.CallDeferred(Control.MethodName.GrabFocus); return veil;
    }
    static Control? _open; static readonly HashSet<Control> Hosts = new();
    /// <summary>Closes the menu that is open, if any: when its page is filled again or the hub is closed.</summary>
    public static void Shut() { if (_open != null && GodotObject.IsInstanceValid(_open)) _open.QueueFree(); _open = null; }
    /// <summary>A page in two: a column of a set width, a 1 px line with gap pixels either side, and the rest; both fill the height.</summary>
    public static (VBoxContainer l, VBoxContainer r) Split(Container p, float lw, int gap, int lsep, int rsep)
    {
        var root = Ux.Row(p, 0); root.SizeFlagsVertical = Control.SizeFlags.ExpandFill; root.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; var l = Ux.Col(root, lsep); l.CustomMinimumSize = new(lw, 0);
        root.AddChild(new Control { CustomMinimumSize = new(gap, 0) }); root.AddChild(new ColorRect { Color = Ux.Line, CustomMinimumSize = new(1, 0), MouseFilter = Control.MouseFilterEnum.Ignore }); root.AddChild(new Control { CustomMinimumSize = new(gap, 0) });
        var r = Ux.Col(root, rsep); r.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return (l, r);
    }
    /// <summary>A list that takes the height left and scrolls when it is longer.</summary>
    public static VBoxContainer Scroll(Container p, int gap, bool fade = false)
    {
        Container at = p; if (fade) { at = new MarginContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill }; p.AddChild(at); }
        var sc = new ScrollContainer { SizeFlagsVertical = Control.SizeFlags.ExpandFill, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, HorizontalScrollMode = ScrollContainer.ScrollMode.Disabled }; at.AddChild(sc);
        var v = Ux.Col(sc, gap); v.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; if (!fade) return v;
        sc.VerticalScrollMode = ScrollContainer.ScrollMode.ShowNever; sc.FollowFocus = true;   /* a long list shows a thin mark at its right and fades only while more lies below; the wheel, or the focus, scrolls it */
        at.AddChild(new Drawn { MouseFilter = Control.MouseFilterEnum.Ignore, D = d => { float over = v.Size.Y - sc.Size.Y; if (over <= 1) return; float y = sc.ScrollVertical, left = over - y, H = d.Size.Y;
            float th = Mathf.Max(24, H * H / v.Size.Y); d.DrawRect(new(d.Size.X - 2, 0, 2, H), Ux.A(Ux.Line, 0.6f)); d.DrawRect(new(d.Size.X - 2, (H - th) * Mathf.Clamp(y / over, 0, 1), 2, th), Ux.A(Ux.Amber, 0.7f));
            if (left > 1) { float h = Mathf.Min(28, left); for (int i = 0; i < 8; i++) d.DrawRect(new(0, H - h + h * i / 8f, d.Size.X - 6, h / 8f + 0.5f), Ux.A(Ux.Bottom, 0.75f * (i + 1) / 8f)); }
            if (y > 1) { float h = Mathf.Min(16, y); for (int i = 0; i < 6; i++) d.DrawRect(new(0, h * i / 6f, d.Size.X - 6, h / 6f + 0.5f), Ux.A(Ux.Bottom, 0.6f * (6 - i) / 6f)); } }, Live = true });
        return v;
    }
    /// <summary>Room that pushes what follows to the bottom.</summary>
    public static Control Fill(Container p) { var c = new Control { SizeFlagsVertical = Control.SizeFlags.ExpandFill, MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddChild(c); return c; }
    /// <summary>A fixed gap.</summary>
    public static Control Gap(Container p, float h) { var c = new Control { CustomMinimumSize = new(h, h), MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddChild(c); return c; }
    /// <summary>A name and a line under it, the column taking the room left in its row.</summary>
    public static VBoxContainer Lines(Container p, int gap = 0) { var v = Ux.Col(p, gap); v.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; v.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return v; }
    /// <summary>A whole number typed with or without separators, or -1.</summary>
    public static long Num(string s) { var d = new string((s ?? "").Where(char.IsDigit).ToArray()); return d.Length is > 0 and < 11 && long.TryParse(d, out var n) ? n : -1; }
}
