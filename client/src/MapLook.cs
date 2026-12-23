using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map's own look: its fonts, colours, icons and the chamfered shapes its panels and buttons are drawn with. Kept in one place so it can be switched to the shared theme (client/src/Theme*.cs) when that lands.</summary>
public static class MapLook
{
    // ---- colours, from the approved mockups
    public static readonly Color Page = new("05070a"), PanelTop = new(0.067f, 0.090f, 0.122f, 0.94f), PanelBot = new(0.031f, 0.043f, 0.059f, 0.96f), Edge = new("3b4859"), Rule = new("263242"), RuleSoft = new("1f2935"),
        Strong = new("eef2f6"), Body = new("d6dde6"), Body2 = new("c9d3de"), Value = new("e1e7ee"), Muted = new("8f9cad"), Faint = new("6f7c8d"), Off = new("5a6878"), Gone = new("4a5563"), GoneHead = new("3f4a58"),
        Amber = new("f0a640"), AmberLight = new("ffc477"), BtnTop = new("f6b45a"), BtnBot = new("d98b25"), BtnInk = new("1a1206"), Good = new("7fd1a8"), Bad = new("ff8a7a"), Info = new("7fb8e0"), Chip = new("1a222c"), Dark = new("141b24"), Orbit = new("2c3a4b"), Lead = new("3b4859"), Moon = new("24503f");

    // ---- fonts: Michroma for headings, labels and buttons (upper case, tracked), Titillium Web for the rest
    static readonly Dictionary<string, Font> Fonts = new();
    static Font Load(string n) { if (Fonts.TryGetValue(n, out var f)) return f; return Fonts[n] = new FontFile { Data = GD.Load<FontFile>($"res://fonts/{n}.ttf").Data, Antialiasing = TextServer.FontAntialiasing.Gray, GenerateMipmaps = true }; }
    public static Font Text => Load("TitilliumWeb-Regular"); public static Font Semi => Load("TitilliumWeb-SemiBold"); public static Font Bold => Load("TitilliumWeb-Bold"); public static Font WideBase => Load("Michroma-Regular");
    /// <summary>Michroma with letters spaced by <paramref name="track"/> pixels.</summary>
    public static Font Wide(float track) { var k = "wide" + track; if (Fonts.TryGetValue(k, out var f)) return f; return Fonts[k] = new FontVariation { BaseFont = WideBase, SpacingGlyph = (int)Math.Round(track) }; }
    /// <summary>Width of a string in a font at a size.</summary>
    public static float Len(Font f, string s, int size) => f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X;

    /// <summary>Text on a canvas with a dark halo behind it (as the mockups' map labels have), baseline at y; align -1 left, 0 centre, 1 right.</summary>
    public static void Say(CanvasItem c, Font f, string s, float x, float y, int size, Color col, int align = -1, int halo = 3)
    {
        float w = Len(f, s, size); if (align == 0) x -= w / 2; else if (align > 0) x -= w; var at = new Vector2(Mathf.Round(x), Mathf.Round(y));
        if (halo > 2) c.DrawStringOutline(f, at, s, HorizontalAlignment.Left, -1, size, halo, new Color(Page, 0.92f * col.A)); else if (halo > 0) c.DrawString(f, at + Vector2.One, s, HorizontalAlignment.Left, -1, size, new Color(Page, 0.9f * col.A));   /* a plain shadow for the many small names: an outline costs more to draw */ c.DrawString(f, at, s, HorizontalAlignment.Left, -1, size, col);
    }

    // ---- icons: the mockups' own SVG paths (24 by 24, stroked)
    public static readonly Dictionary<string, string> Paths = new()
    {
        ["station"] = "M12 3l7 4v10l-7 4-7-4V7z", ["credit"] = "M18 5H9l-4.5 7L9 19h9M12 2v20", ["rock"] = "M5 15l4-8 5 3 5-4-2 10H6z", ["syndicate"] = "M12 3l8 4v6c0 4-3 7-8 8-5-1-8-4-8-8V7z", ["pin"] = "M12 21s-7-6-7-11a7 7 0 0 1 14 0c0 5-7 11-7 11z",
        ["danger"] = "M12 3l9 16H3zM12 10v4M12 17v.5", ["faction"] = "M4 6l5-2 6 2 5-2v14l-5 2-6-2-5 2zM9 4v14M15 6v14", ["fuel"] = "M7 21V5h7v16M14 9h3l2 3v6a2 2 0 0 1-4 0v-3h-1M4 21h13", ["star"] = "M12 3l2.5 6.5L21 10l-5 4.5 1.5 6.5L12 17.5 6.5 21 8 14.5 3 10l6.5-.5z",
        ["city"] = "M4 20V9l4-3 4 3V5l4-2 4 3v14z", ["wreck"] = "M6 6l12 12M18 6L6 18", ["day"] = "M12 3a9 9 0 1 0 0 18z", ["counter"] = "M4 8h16v12H4zM9 8V5h6v3", ["person"] = "M12 4a3 3 0 1 0 0 6a3 3 0 1 0 0-6M5 20c1-4 4-6 7-6s6 2 7 6",
        ["berth"] = "M4 18h16M7 18V9l5-4 5 4v9", ["doors"] = "M4 12h4M16 12h4M8 7v10M16 7v10", ["arrow"] = "M3 12h14M13 6l6 6-6 6", ["track"] = "M12 4a8 8 0 1 0 0 16a8 8 0 1 0 0-16M12 10a2 2 0 1 0 0 4a2 2 0 1 0 0-4M12 2v4M12 18v4M2 12h4M18 12h4",
        ["zoom"] = "M11 4a7 7 0 1 0 0 14a7 7 0 1 0 0-14M21 21l-5-5M11 8v6M8 11h6", ["stop"] = "M6 6h12v12H6z", ["search"] = "M11 4a7 7 0 1 0 0 14a7 7 0 1 0 0-14M21 21l-5-5", ["plan"] = "M4 18l5-6 4 3 7-9M15 6h5v5",
    };
    static readonly Dictionary<string, Texture2D> Icons = new();
    /// <summary>An icon as a white texture to tint, drawn from its SVG path at four times its size for clean scaling.</summary>
    public static Texture2D Icon(string n, float stroke = 1.8f)
    {
        var k = n + stroke; if (Icons.TryGetValue(k, out var t)) return t; var img = new Image();
        img.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='#fff' stroke-width='{stroke.ToString(System.Globalization.CultureInfo.InvariantCulture)}' stroke-linecap='round' stroke-linejoin='round'><path d='{Paths[n]}'/></svg>", 4); img.GenerateMipmaps(); return Icons[k] = ImageTexture.CreateFromImage(img);
    }
    /// <summary>The game's credit sign, filled in, for prices.</summary>
    public static void Draw(CanvasItem c, string icon, Vector2 mid, float size, Color col, float stroke = 1.8f) => c.DrawTextureRect(Icon(icon, stroke), new Rect2(mid - new Vector2(size, size) / 2, new Vector2(size, size)), false, col);

    // ---- shapes
    /// <summary>The outline of a rectangle with its top-left and bottom-right corners cut by <paramref name="cut"/>.</summary>
    public static Vector2[] Cut(Rect2 r, float cut) { float x0 = r.Position.X, y0 = r.Position.Y, x1 = r.End.X, y1 = r.End.Y; cut = Math.Min(cut, Math.Min(r.Size.X, r.Size.Y) / 2); return new[] { new Vector2(x0 + cut, y0), new(x1, y0), new(x1, y1 - cut), new(x1 - cut, y1), new(x0, y1), new(x0, y0 + cut) }; }
    /// <summary>A chamfered shape filled top to bottom from one colour to another, with an optional one-pixel border.</summary>
    public static void Panel(CanvasItem c, Rect2 r, float cut, Color top, Color bottom, Color? edge = null)
    {
        var p = Cut(r, cut); var cols = new Color[p.Length]; for (int i = 0; i < p.Length; i++) cols[i] = top.Lerp(bottom, (p[i].Y - r.Position.Y) / Math.Max(1, r.Size.Y)); c.DrawPolygon(p, cols);
        if (edge is { } e) { var q = Cut(r.Grow(-0.5f), cut); c.DrawPolyline(q.Append(q[0]).ToArray(), e, 1); }
    }
    /// <summary>The big panel's amber mark on its cut top-left corner.</summary>
    public static void Corner(CanvasItem c, Vector2 at, float cut = 18, float len = 28) { c.DrawPolyline(new[] { at + new Vector2(0, len), at + new Vector2(0, cut), at + new Vector2(cut, 0), at + new Vector2(len, 0) }, Amber, 2); }
    /// <summary>Faint horizontal scan lines over a rectangle, one pixel in three.</summary>
    public static void Scan(CanvasItem c, Rect2 r) { var pts = new Vector2[(int)(r.Size.Y / 3) * 2]; for (int i = 0; i < pts.Length / 2; i++) { float y = r.Position.Y + i * 3 + 0.5f; pts[i * 2] = new(r.Position.X, y); pts[i * 2 + 1] = new(r.End.X, y); } if (pts.Length > 1) c.DrawMultiline(pts, new Color(1, 1, 1, 0.022f), 1); }
    /// <summary>A key cap for the key strip and the level bar: the key's name in a thin box.</summary>
    public static float Key(CanvasItem c, string k, float x, float baseline, int size = 12, float pad = 6, float h = 17)
    {
        float w = Len(Bold, k, size) + pad * 2; var r = new Rect2(x, baseline - h + 4, w, h); c.DrawRect(r.Grow(-0.5f), Edge, false, 1); c.DrawString(Bold, new(x + pad, baseline), k, HorizontalAlignment.Left, -1, size, Muted); return w;
    }

    // ---- words
    /// <summary>The in-universe calendar, Galactic Standard: year.day and the clock.</summary>
    public static string Date(double now) { long s = (long)now; long day = s / 86400; return $"GS {412 + day / 365}.{day % 365 + 1:000} · {s / 3600 % 24:00}:{s / 60 % 60:00}"; }
    /// <summary>How long ago, in words: "12 min ago", "3 h ago", "2 days ago".</summary>
    public static string Ago(double sec) => sec < 90 ? "just now" : sec < 5400 ? $"{sec / 60:0} min ago" : sec < 172800 ? $"{sec / 3600:0} h ago" : $"{sec / 86400:0} days ago";
    /// <summary>A distance in the map's units: m, km, AU.</summary>
    public static string Far(double m) => m < 2000 ? $"{m:#,0} m" : m < 0.05 * StarSystem.AU ? $"{m / 1000:#,0} km" : $"{m / StarSystem.AU:0.0#} AU";
}

/// <summary>A button in the map's style: a chamfered box with an icon and Michroma caps; primary ones amber. Focusable, so a controller can reach it.</summary>
public partial class MapButton : Control
{
    public string Text = "", IconName = ""; public bool Primary, Lit, Off; public Action? Pressed; public int Size_ = 10; public bool Small;
    bool _hover, _down;
    public override void _Ready() { FocusMode = FocusModeEnum.All; MouseDefaultCursorShape = CursorShape.PointingHand; MouseEntered += () => { _hover = true; QueueRedraw(); }; MouseExited += () => { _hover = false; _down = false; QueueRedraw(); }; FocusEntered += QueueRedraw; FocusExited += QueueRedraw; }
    public override void _GuiInput(InputEvent e)
    {
        if (e is InputEventMouseButton { ButtonIndex: MouseButton.Left } b) { if (b.Pressed) _down = true; else if (_down) { _down = false; Fire(); } QueueRedraw(); AcceptEvent(); }
        else if (e.IsActionPressed("ui_accept")) { Fire(); AcceptEvent(); }
    }
    void Fire() { if (Off || Pressed == null) return; Pressed(); }
    public override void _Draw()
    {
        var r = new Rect2(Vector2.Zero, Size); bool hot = !Off && (_hover || HasFocus());
        if (Primary && !Off) { MapLook.Panel(this, r, 10, hot ? MapLook.BtnTop.Lightened(0.08f) : MapLook.BtnTop, MapLook.BtnBot); }
        else if (Primary) MapLook.Panel(this, r, 10, new("2a2418"), new("2a2418"));
        else if (Lit) MapLook.Panel(this, r, 10, new Color(MapLook.Amber, 0.14f), new Color(MapLook.Amber, 0.14f), new Color(MapLook.Amber, 0.55f));
        else MapLook.Panel(this, r, 10, Small ? MapLook.Dark : MapLook.Chip, Small ? MapLook.Dark : MapLook.Chip, Small ? null : hot ? MapLook.Amber : MapLook.Edge);
        if (hot && !Primary && Small) MapLook.Panel(this, r, 10, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), new Color(MapLook.Amber, 0.5f));
        var ink = Primary ? (Off ? new Color("6f6550") : MapLook.BtnInk) : Lit ? MapLook.AmberLight : Off ? MapLook.Gone : Small ? MapLook.Muted : MapLook.Body;
        var f = MapLook.Wide(Size_ * 0.12f); float tw = MapLook.Len(f, Text, Size_), iw = IconName == "" ? 0 : 15 + 8, x = (Size.X - tw - iw) / 2;
        if (IconName != "") MapLook.Draw(this, IconName, new(x + 7.5f, Size.Y / 2), 15, ink, 2.2f);
        DrawString(f, new(x + iw, Size.Y / 2 + Size_ * 0.42f), Text, HorizontalAlignment.Left, -1, Size_, ink);
    }
}
