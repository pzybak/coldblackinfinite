using Godot;
namespace ColdBlack.Client;

/// <summary>Small parts the station terminals share, in the house style: cards (plain, lit, faint or greyed), buttons with a price on them, the stat box, the hull's outline and a gauge. See docs/ui.md.</summary>
public static class TermBits
{
    /// <summary>The text of a greyed button or an empty slot.</summary>
    public static readonly Color Off = new("4a5563");
    /// <summary>Text a little brighter than body, as the mockups' list rows have it.</summary>
    public static readonly Color Row = new("e1e7ee");
    /// <summary>How a card looks: Plain (a faint fill and rim), Lit (chosen: amber), Faint (no fill, the soft rim: things for sale), Picked (a softer amber, a stored part chosen).</summary>
    public enum Look { Plain, Lit, Faint, Picked }
    /// <summary>A card in a cut box, clicked to pick when pick is given. Fill the returned panel.</summary>
    public static PanelContainer Card(Container p, Look look, Action? pick = null, Vector2? pad = null)
    {
        var q = pad ?? new(14, 12); var pc = new PanelContainer { MouseFilter = pick == null ? Control.MouseFilterEnum.Ignore : Control.MouseFilterEnum.Stop, MouseDefaultCursorShape = pick == null ? Control.CursorShape.Arrow : Control.CursorShape.PointingHand };
        var b = new CutBox { ContentMarginLeft = q.X, ContentMarginRight = q.X, ContentMarginTop = q.Y, ContentMarginBottom = q.Y };
        switch (look)
        {
            case Look.Lit: b.Grad = b.Across = true; b.Fill = Ux.A(Ux.Amber, 0.14f); b.Fill2 = Ux.A(Ux.Amber, 0.03f); b.Edge = Ux.A(Ux.Amber, 0.5f); break;
            case Look.Picked: b.Fill = Ux.A(Ux.Amber, 0.08f); b.Edge = Ux.A(Ux.Amber, 0.45f); break;
            case Look.Faint: b.Edge = Ux.Soft; break;
            default: b.Fill = Ux.A(Colors.White, 0.03f); b.Edge = Ux.Line; break;
        }
        pc.AddThemeStyleboxOverride("panel", b); if (pick != null) pc.GuiInput += e => { if (e is InputEventMouseButton { Pressed: true, ButtonIndex: MouseButton.Left }) { Ux.Clicked?.Invoke(); pick(); } };
        p.AddChild(pc); return pc;
    }
    /// <summary>A terminal button, Michroma, with a sum on it after a dot when price is zero or more ("FILL UP · ₵ 840"): Grad is the lit amber one, Secondary the dark one with a rim; a greyed one is flat and dim whatever its kind. tip says why it is greyed.</summary>
    public static Button Pay(Container p, string text, int price, Ux.Kind k, Action a, bool on = true, string tip = "", int size = 10, string after = "")
    {
        var b = new Button { Disabled = !on, SizeFlagsHorizontal = Control.SizeFlags.ExpandFill, FocusMode = Ux.Focusing() ? Control.FocusModeEnum.All : Control.FocusModeEnum.None, MouseDefaultCursorShape = on ? Control.CursorShape.PointingHand : Control.CursorShape.Arrow, TooltipText = on ? "" : tip };
        Ux.Style(b, k, new(16, 11)); if (k == Ux.Kind.Secondary) HubBits.Rim(b); if (k == Ux.Kind.Grad) HubBits.Glow(b);
        b.AddThemeStyleboxOverride("disabled", new CutBox { Fill = Ux.Seg, ContentMarginLeft = 16, ContentMarginRight = 16, ContentMarginTop = 11, ContentMarginBottom = 11 });
        var ink = !on ? Off : k == Ux.Kind.Grad ? Ux.BtnInk : Ux.Body; var row = new HBoxContainer { Alignment = BoxContainer.AlignmentMode.Center, MouseFilter = Control.MouseFilterEnum.Ignore }; row.AddThemeConstantOverride("separation", 8); b.AddChild(row); row.SetAnchorsAndOffsetsPreset(Control.LayoutPreset.FullRect);
        Ux.Caps(row, price >= 0 ? text + " ·" : text, size, ink, 0.12f); if (price >= 0) { Ux.Glyph(row, "credit", size + 3, ink, 2); Ux.Caps(row, Ux.Cr(price) + after, size, ink, 0.12f); }
        float W(string t) => Ux.Wide(size, 0.12f).GetStringSize(t, HorizontalAlignment.Left, -1, size).X; b.CustomMinimumSize = new(32 + W(price >= 0 ? text.ToUpperInvariant() + " ·" : text.ToUpperInvariant()) + (price >= 0 ? 16 + size + 3 + W(Ux.Cr(price) + after.ToUpperInvariant()) : 0), 38); b.Pressed += () => { Ux.Clicked?.Invoke(); a(); }; p.AddChild(b); return b;
    }
    /// <summary>A button that keeps to its own size at the side of a row, centred on it (BRING IT UP, SEND HERE).</summary>
    public static Button Side(Button b) { b.SizeFlagsHorizontal = Control.SizeFlags.ShrinkEnd; b.SizeFlagsVertical = Control.SizeFlags.ShrinkCenter; return b; }
    /// <summary>A number with its label above and a line below, in a faint card (the market's BUY and SELL).</summary>
    public static PanelContainer Stat(Container p, string label, int value, string under)
    {
        var c = Card(p, Look.Plain, null, new(14, 12)); c.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; var v = Ux.Col(c, 2); Ux.Caps(v, label, 9, Ux.Muted, 0.14f);
        Ux.Money(v, value, 24, Ux.Strong, 600, "", 18, 6); Ux.Text(v, under, 13, Ux.Faint); return c;
    }
    /// <summary>A gauge: its name and value on a line, a bar under them.</summary>
    public static VBoxContainer Gauge(Container p, string name, double frac, Color c)
    {
        var v = Ux.Col(p, 6); v.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; var r = Ux.Row(v, 0); Ux.Text(r, name, 15, Ux.Muted).SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; Ux.Text(r, $"{Math.Clamp(frac, 0, 1) * 100:0}%", 15, Row);
        float f = (float)Math.Clamp(frac, 0, 1); v.AddChild(new Drawn { CustomMinimumSize = new(0, 6), D = d => { d.DrawRect(new(0, 0, d.Size.X, 6), new("1c2430")); d.DrawRect(new(0, 0, d.Size.X * f, 6), c); } }); return v;
    }
    static readonly Dictionary<string, Texture2D> Hulls = new();
    /// <summary>The outline of a hull seen from above, as the mockups draw a ship in a list (44 by 28 units).</summary>
    public static TextureRect Hull(Container p, Color c, float w = 44, float h = 28)
    {
        var k = c.ToHtml(); if (!Hulls.TryGetValue(k, out var t))
        {
            var img = new Image(); img.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 44 28' width='44' height='28' fill='none' stroke='#{c.ToHtml(false)}' stroke-width='1.5'><path d='M2 14c0-5 4-8 9-8l5-4h18l8 6v12l-8 6H16l-5-4c-5 0-9-3-9-8z'/></svg>", 4); img.GenerateMipmaps(); Hulls[k] = t = ImageTexture.CreateFromImage(img);
        }
        var r = new TextureRect { Texture = t, CustomMinimumSize = new(w, h), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.Scale, TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps, SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, MouseFilter = Control.MouseFilterEnum.Ignore }; p.AddChild(r); return r;
    }
    /// <summary>A label that trims with an ellipsis rather than widening its column.</summary>
    public static Label Trim(Label l) { l.TextOverrunBehavior = TextServer.OverrunBehavior.TrimEllipsis; l.CustomMinimumSize = new(1, 0); l.SizeFlagsHorizontal = Control.SizeFlags.ExpandFill; return l; }
    /// <summary>A part's description made short for a line: its sentences joined with dots, the last full stop dropped ("Makes medkits, trauma kits and stims · 8 kW").</summary>
    public static string Short(string info) => info.Trim().TrimEnd('.').Replace(". ", " · ");
}
