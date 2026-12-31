using Godot;
namespace ColdBlack.Client;

/// <summary>A box with its top-left and bottom-right corners cut off, the shape of everything in the menus. A fill (flat, or a gradient from top to bottom), a rim (on the straight sides only, unless Diag), a line along the bottom, a soft outer glow, faint scan lines.</summary>
public partial class CutBox : StyleBox
{
    public Color Fill = Colors.Transparent, Fill2 = Colors.Transparent, Edge = Colors.Transparent, Glow = Colors.Transparent, Under = Colors.Transparent;
    /// <summary>Fill2 is the bottom of a gradient; Diag draws the rim along the cuts too (the big panel's way).</summary>
    public bool Grad, Across, Diag, Scan; public float EdgeW = 1, CutTL = Ux.ItemCut, CutBR = Ux.ItemCut, GlowR = 14, UnderW = 2;
    public CutBox() { }
    public CutBox(Color fill, Color edge, float cut = Ux.ItemCut, float padX = 12, float padY = 8) { Fill = fill; Edge = edge; CutTL = CutBR = cut; ContentMarginLeft = ContentMarginRight = padX; ContentMarginTop = ContentMarginBottom = padY; }
    /// <summary>A copy with some changes, for a button's other states.</summary>
    public CutBox With(Action<CutBox> f) { var c = (CutBox)Duplicate(); c.Fill = Fill; c.Fill2 = Fill2; c.Edge = Edge; c.Glow = Glow; c.Under = Under; c.Grad = Grad; c.Across = Across; c.Diag = Diag; c.Scan = Scan; c.EdgeW = EdgeW; c.CutTL = CutTL; c.CutBR = CutBR; c.GlowR = GlowR; c.UnderW = UnderW; f(c); return c; }
    public override void _Draw(Rid ci, Rect2 r) => Ux.Box(ci, r, this);
}

public static partial class Ux
{
    /// <summary>The six corners of a cut box, clockwise from the top-left cut.</summary>
    public static Vector2[] CutPoly(Rect2 r, float tl, float br)
    {
        float x0 = r.Position.X, y0 = r.Position.Y, x1 = r.End.X, y1 = r.End.Y; tl = Mathf.Min(tl, Mathf.Min(r.Size.X, r.Size.Y) / 2); br = Mathf.Min(br, Mathf.Min(r.Size.X, r.Size.Y) / 2);
        return new[] { new Vector2(x0 + tl, y0), new(x1, y0), new(x1, y1 - br), new(x1 - br, y1), new(x0, y1), new(x0, y0 + tl) };
    }
    /// <summary>Draws a cut box into a canvas item.</summary>
    public static void Box(Rid ci, Rect2 r, CutBox b)
    {
        if (r.Size.X < 1 || r.Size.Y < 1) return;
        if (b.Glow.A > 0) { int n = Mathf.Max(2, (int)b.GlowR); for (int i = n; i >= 1; i--) { float g = i - 0.5f, f = 1 - (float)i / (n + 1); var p = CutPoly(r.Grow(g), b.CutTL + g * 0.41f, b.CutBR + g * 0.41f); var loop = new Vector2[7]; Array.Copy(p, loop, 6); loop[6] = p[0]; RenderingServer.CanvasItemAddPolyline(ci, loop, new[] { new Color(b.Glow, b.Glow.A * 0.16f * f * f) }, 1.2f, true); } }
        var poly = CutPoly(r, b.CutTL, b.CutBR);
        if (b.Diag && b.Edge.A > 0) { RenderingServer.CanvasItemAddPolygon(ci, poly, new[] { b.Edge }); var inner = CutPoly(r.Grow(-b.EdgeW), Mathf.Max(0, b.CutTL - b.EdgeW * 0.41f), Mathf.Max(0, b.CutBR - b.EdgeW * 0.41f)); Fill(ci, inner, r.Grow(-b.EdgeW), b); }
        else Fill(ci, poly, r, b);
        if (b.Scan) Scanlines(ci, r.Grow(-b.EdgeW), b.CutTL, b.CutBR);
        if (!b.Diag && b.Edge.A > 0)
        {   // a rim on the four straight sides, as an outline clipped by the cut corners would be
            float h = b.EdgeW / 2, x0 = r.Position.X, y0 = r.Position.Y, x1 = r.End.X, y1 = r.End.Y, tl = poly[0].X - x0, br = x1 - poly[3].X;
            void L(float ax, float ay, float bx, float by) => RenderingServer.CanvasItemAddLine(ci, new(ax, ay), new(bx, by), b.Edge, b.EdgeW);
            L(x0 + tl, y0 + h, x1, y0 + h); L(x1 - h, y0, x1 - h, y1 - br); L(x1 - br, y1 - h, x0, y1 - h); L(x0 + h, y1, x0 + h, y0 + tl);
        }
        if (b.Under.A > 0) RenderingServer.CanvasItemAddRect(ci, new(r.Position.X, r.End.Y - b.UnderW, r.Size.X, b.UnderW), b.Under);
    }
    static void Fill(Rid ci, Vector2[] poly, Rect2 r, CutBox b)
    {
        if (!b.Grad) { if (b.Fill.A > 0) RenderingServer.CanvasItemAddPolygon(ci, poly, new[] { b.Fill }); return; }
        var cols = poly.Select(p => b.Fill.Lerp(b.Fill2, Mathf.Clamp(b.Across ? (p.X - r.Position.X) / r.Size.X : (p.Y - r.Position.Y) / r.Size.Y, 0, 1))).ToArray(); RenderingServer.CanvasItemAddPolygon(ci, poly, cols);
    }
    /// <summary>Faint horizontal lines every third pixel, kept inside the cut corners.</summary>
    public static void Scanlines(Rid ci, Rect2 r, float tl, float br, float a = 0.022f)
    {
        var c = new Color(1, 1, 1, a);
        for (float y = r.End.Y - 1; y >= r.Position.Y; y -= 3) { float t = y - r.Position.Y, u = r.End.Y - y, x0 = r.Position.X + Mathf.Max(0, tl - t), x1 = r.End.X - Mathf.Max(0, br - u); if (x1 > x0) RenderingServer.CanvasItemAddRect(ci, new(x0, y, x1 - x0, 1), c); }
    }
    /// <summary>The big panel: rim, gradient, scan lines and the amber marks at two corners.</summary>
    public static void Panel(CanvasItem c, Rect2 r)
    {
        var ci = c.GetCanvasItem(); Box(ci, r, new CutBox { Fill = Top, Fill2 = Bottom, Grad = true, Edge = Edge, Diag = true, Scan = true, CutTL = BigCut, CutBR = BigCut });
        float x = r.Position.X, y = r.Position.Y; c.DrawRect(new(x + BigCut, y, 40 - BigCut, 2), Amber); c.DrawRect(new(x, y + BigCut, 2, 40 - BigCut), Amber); c.DrawRect(new(r.End.X - 40, r.End.Y - 2, 40, 2), Amber);
    }
    /// <summary>A plain cut box drawn straight onto a control.</summary>
    public static void Cut(CanvasItem c, Rect2 r, Color fill, Color? edge = null, float cut = ItemCut) => Box(c.GetCanvasItem(), r, new CutBox { Fill = fill, Edge = edge ?? Colors.Transparent, CutTL = cut, CutBR = cut });

    // ---- line icons, drawn from the mockups' SVG paths (24 units square)
    /// <summary>Every icon by name.</summary>
    public static readonly Dictionary<string, string> Icons = new()
    {
        ["credit"] = "<path d='M18 5H9l-4.5 7L9 19h9'/><path d='M12 2v20'/>",
        ["bulk"] = "<path d='M6 8h12l2 12H4z'/><path d='M9 8a3 3 0 0 1 6 0'/>",
        ["charge"] = "<path stroke-linejoin='round' d='M13 2L5 14h6l-1 8 8-12h-6z'/>",
        ["clock"] = "<circle cx='12' cy='12' r='9'/><path d='M12 7v5l3 2'/>",
        ["cargo"] = "<path d='M3 7l9-4 9 4v10l-9 4-9-4z'/><path d='M3 7l9 4 9-4M12 11v10'/>",
        ["standing"] = "<path d='M6 13l6-6 6 6'/><path d='M6 19l6-6 6 6'/>",
        ["arrow"] = "<path d='M4 12h15M14 6l6 6-6 6'/>",
        ["suit"] = "<circle cx='12' cy='8' r='5'/><path d='M5 21c0-4 3-7 7-7s7 3 7 7'/><path d='M9 7h6'/>",
        ["course"] = "<circle cx='12' cy='12' r='7'/><path d='M12 2v5M12 17v5M2 12h5M17 12h5'/>",
        ["more"] = "<circle cx='5' cy='12' r='1.3' fill='#fff'/><circle cx='12' cy='12' r='1.3' fill='#fff'/><circle cx='19' cy='12' r='1.3' fill='#fff'/>",
        ["pin"] = "<path d='M12 21s-7-6-7-11a7 7 0 0 1 14 0c0 5-7 11-7 11z'/><circle cx='12' cy='10' r='2.5'/>",
        ["trash"] = "<path d='M5 7h14M10 7V4h4v3M7 7l1 13h8l1-13'/>",
        ["chat"] = "<path d='M4 5h16v11H9l-5 4z'/>",
        ["ship"] = "<path stroke-linejoin='round' d='M3 13l9-9 9 9-3 2-6-4-6 4zM12 11v9'/>",
        ["station"] = "<path stroke-linejoin='round' d='M12 3v18M5 8h14M5 16h14M8 8v8M16 8v8'/>",
        ["base"] = "<path stroke-linejoin='round' d='M3 20h18M5 20v-8l7-5 7 5v8M10 20v-5h4v5'/>",
        ["lock"] = "<path d='M6 11h12v10H6z'/><path d='M9 11V8a3 3 0 0 1 6 0v3'/>",
        ["target"] = "<circle cx='12' cy='12' r='8'/><circle cx='12' cy='12' r='2'/><path d='M12 2v4M12 18v4M2 12h4M18 12h4'/>",
        ["search"] = "<circle cx='11' cy='11' r='6'/><path d='M16 16l5 5'/>",
        ["plus"] = "<path d='M12 5v14M5 12h14'/>", ["minus"] = "<path d='M5 12h14'/>",
        ["oxygen"] = "<circle cx='12' cy='12' r='8.5'/><path d='M8 13a4 4 0 0 1 8 0'/>", ["water"] = "<path d='M12 3c4 5 6 8 6 11a6 6 0 0 1-12 0c0-3 2-6 6-11z'/>", ["food"] = "<path d='M5 10h14l-2 10H7zM8 10a4 4 0 0 1 8 0'/>",
        ["warmth"] = "<path d='M12 3v10M9 17a3 3 0 1 0 6 0c0-1.5-1-2.5-1-3V5a2 2 0 0 0-4 0v9c0 .5-1 1.5-1 3z'/>", ["stamina"] = "<path d='M4 12h4l2-5 4 10 2-5h4'/>", ["tank"] = "<path d='M9 6h6v15H9zM10.5 3h3v3M9 11h6'/>",
        ["cell"] = "<path d='M6 7h11v10H6zM17 10h2v4h-2M9 10l-1 2h3l-1 2'/>", ["seal"] = "<path d='M12 3l7 3v5c0 5-3 8-7 10-4-2-7-5-7-10V6z'/>", ["radio"] = "<path d='M5 12a7 7 0 0 1 14 0M8.5 12a3.5 3.5 0 0 1 7 0M12 13v8'/>", ["contract"] = "<path d='M6 3h12v18H6zM9 8h6M9 12h6M9 16h3'/>",
        ["chip"] = "<path d='M7 7h10v10H7z'/><path d='M10 3v4M14 3v4M10 17v4M14 17v4M3 10h4M3 14h4M17 10h4M17 14h4'/>", ["file"] = "<path d='M6 3h8l4 4v14H6z'/><path d='M14 3v4h4'/>", ["tick"] = "<path d='M5 12l5 5 9-10'/>", ["back"] = "<path d='M20 12H5M10 6l-6 6 6 6'/>",
        ["gear"] = "<circle cx='12' cy='12' r='3'/><circle cx='12' cy='12' r='6.5'/><path d='M12 2.5v3M12 18.5v3M2.5 12h3M18.5 12h3M5.3 5.3l2.1 2.1M16.6 16.6l2.1 2.1M18.7 5.3l-2.1 2.1M7.4 16.6l-2.1 2.1'/>",
        ["pause"] = "<path fill='#fff' stroke='none' d='M6 5h4v14H6zM14 5h4v14h-4z'/>", ["step"] = "<path fill='#fff' stroke='none' d='M5 5l9 7-9 7zM16 5h3v14h-3z'/>", ["play"] = "<path fill='#fff' stroke='none' d='M7 4l13 8-13 8z'/>", ["reset"] = "<path fill='#fff' stroke='none' d='M12 4a8 8 0 1 0 8 8h-3a5 5 0 1 1-5-5V4zM12 1l5 4-5 4z'/>",
    };
    static readonly Dictionary<string, Texture2D> Glyphs = new();
    /// <summary>An icon as a white texture (tint it when drawing), at a stroke width in icon units.</summary>
    public static Texture2D Glyph(string name, float stroke = 2)
    {
        var k = $"{name}/{stroke}"; if (Glyphs.TryGetValue(k, out var t)) return t; var img = new Image();
        img.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='#fff' stroke-width='{stroke.ToString(System.Globalization.CultureInfo.InvariantCulture)}' stroke-linecap='round' stroke-linejoin='miter'>{Icons[name]}</svg>", 6); img.GenerateMipmaps(); return Glyphs[k] = ImageTexture.CreateFromImage(img);
    }
    /// <summary>An icon drawn onto a control, tinted.</summary>
    public static void Icon(CanvasItem c, string name, Rect2 r, Color col, float stroke = 2) => c.DrawTextureRect(Glyph(name, stroke), r, false, col);
    /// <summary>The game's credit sign, a hex C with a bar through it: drawn, never a font character.</summary>
    public static void Credit(CanvasItem c, Vector2 at, float size, Color col, float stroke = 1.8f) => Icon(c, "credit", new(at, new(size, size)), col, stroke);

    // ---- the body in Condition
    /// <summary>Each part's outline in a 120x260 box: head, torso, the arm on the viewer's left (the right arm), the other arm, then the legs the same way.</summary>
    static readonly (string part, string svg)[] Parts =
    {
        ("head", "<ellipse cx='60' cy='25' rx='11' ry='15'/>"),
        ("torso", "<path d='M54 38 C54 44 52 47 48 49 C40 51 33 52 31 56 L37 70 C38 85 41 98 43 108 C40 116 38 122 39 132 L81 132 C82 122 80 116 77 108 C79 98 82 85 83 70 L89 56 C87 52 80 51 72 49 C68 47 66 44 66 38 Z'/>"),
        ("armr", "<path d='M31 56 C25 58 23 65 23 74 L22 100 C21 112 20 124 20 136 C18 142 18 150 21 153 C24 155 27 152 27 146 L28 136 C29 124 31 112 32 100 L36 72 Z'/>"),
        ("arml", "<path d='M89 56 C95 58 97 65 97 74 L98 100 C99 112 100 124 100 136 C102 142 102 150 99 153 C96 155 93 152 93 146 L92 136 C91 124 89 112 88 100 L84 72 Z'/>"),
        ("legr", "<path d='M39 132 L59 132 C59 150 57 168 56 186 C57 200 57 220 55 238 L57 248 C52 250 44 250 41 248 L45 238 C43 222 39 205 42 186 C40 168 37 150 39 132 Z'/>"),
        ("legl", "<path d='M81 132 L61 132 C61 150 63 168 64 186 C63 200 63 220 65 238 L63 248 C68 250 76 250 79 248 L75 238 C77 222 81 205 78 186 C80 168 83 150 81 132 Z'/>"),
    };
    /// <summary>The colours of a body part at a health from 0 to 100: fill, then outline. Whole parts are slate; hurt ones warm to orange, then red.</summary>
    public static (Color fill, Color edge) PartCol(double v) => v > 99 ? (new("4a5a6c"), new("6b7f95")) : v > 50 ? (new("e0905a"), Hot) : v > 0 ? (new("e0605a"), Bad) : (new("5a2422"), new("a0453c"));
    /// <summary>The value's colour beside a part's name.</summary>
    public static Color PartText(double v) => v > 99 ? Body : v > 50 ? Hot : Bad;
    static readonly Dictionary<string, Texture2D> Bodies = new();
    /// <summary>The realistic figure for Condition, each part coloured by its health (from 0 to 100, by part name).</summary>
    public static Texture2D Figure(Func<string, double> health)
    {
        var parts = Parts.Select(f => (f.part, c: PartCol(health(f.part)))).ToList(); var k = string.Join(",", parts.Select(p => p.c.fill.ToHtml())); if (Bodies.TryGetValue(k, out var t)) return t;
        var svg = "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 120 260' width='120' height='260' stroke-width='1.5'>" + string.Join("", Parts.Select((f, i) => $"<g fill='#{parts[i].c.fill.ToHtml(false)}' stroke='#{parts[i].c.edge.ToHtml(false)}'>{f.svg}</g>")) + "</svg>";
        var img = new Image(); img.LoadSvgFromString(svg, 3); img.GenerateMipmaps(); return Bodies[k] = ImageTexture.CreateFromImage(img);
    }
}
