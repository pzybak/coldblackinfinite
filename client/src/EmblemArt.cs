using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>How each of the emblem library's shapes (<see cref="Emblems.Shapes"/>) is drawn, and emblems drawn whole as textures. The sim knows only the shapes' ids: the drawing is the client's.
/// Each shape is SVG in a 100 unit square, centred, a base filling the square; the symbols are drawn in a 24 unit square scaled up, as the emblem screen's mockup draws them.</summary>
public static class EmblemArt
{
    const string Shield = "M50 6l38 14v30c0 24-17 38-38 44C29 88 12 74 12 50V20z", Hex = "M50 6l40 23v42L50 94 10 71V29z";
    /// <summary>A symbol drawn in the 24 unit square: filled, or a stroke of a width.</summary>
    static string F24(string d) => $"<g transform='scale(4.1667)'><path d='{d}' fill='C'/></g>";
    static string S24(string d, double w, string join = "miter") => $"<g transform='scale(4.1667)'><path d='{d}' fill='none' stroke='C' stroke-width='{w.ToString(System.Globalization.CultureInfo.InvariantCulture)}' stroke-linejoin='{join}'/></g>";
    /// <summary>Each shape's SVG, its colour written C.</summary>
    static readonly Dictionary<string, string> Svg = new()
    {
        ["shield"] = $"<path d='{Shield}' fill='C'/>", ["shieldrim"] = $"<path d='{Shield}' fill='none' stroke='C' stroke-width='4'/>",
        ["disc"] = "<circle cx='50' cy='50' r='44' fill='C'/>", ["ring"] = "<circle cx='50' cy='50' r='42' fill='none' stroke='C' stroke-width='5'/>",
        ["hexagon"] = $"<path d='{Hex}' fill='C'/>", ["hexrim"] = $"<path d='{Hex}' fill='none' stroke='C' stroke-width='4'/>",
        ["square"] = "<rect x='8' y='8' width='84' height='84' fill='C'/>",
        ["roundel"] = "<circle cx='50' cy='50' r='41' fill='none' stroke='C' stroke-width='6'/><circle cx='50' cy='50' r='27' fill='none' stroke='C' stroke-width='6'/><circle cx='50' cy='50' r='11' fill='C'/>",
        ["star"] = F24("M12 3l2.5 6 6.5.5-5 4 1.6 6.5L12 16.6 6.4 20l1.6-6.5-5-4 6.5-.5z"), ["dot"] = "<circle cx='50' cy='50' r='33' fill='C'/>", ["triangle"] = F24("M12 3l9 16H3z"),
        ["chevrons"] = S24("M2 13.6l10-10 10 10M4.7 20.9l7.3-7.3 7.3 7.3", 3.2), ["plus"] = S24("M12 2v20M2 12h20", 3), ["lens"] = F24("M4 12c4-8 12-8 16 0-4 8-12 8-16 0z"),
        ["starline"] = S24("M12 3l3 6h6l-5 4 2 7-6-4-6 4 2-7-5-4h6z", 2), ["pennant"] = F24("M6 3h12v6l-6 12L6 9z"),
        ["target"] = "<circle cx='50' cy='50' r='33' fill='none' stroke='C' stroke-width='10'/><circle cx='50' cy='50' r='12.5' fill='C'/>", ["caret"] = S24("M3 20L12 4l9 16M8 14h8", 2.5),
        ["burst"] = S24("M12 2l3 7 7 1-5 5 1 7-6-3-6 3 1-7-5-5 7-1z M12 8v8", 1.8), ["diamond"] = F24("M12 3.5l8.5 8.5-8.5 8.5-8.5-8.5z"),
        ["chevron"] = S24("M2 17l10-10 10 10", 3.2), ["bar"] = F24("M2 10h20v4H2z"), ["wing"] = F24("M1 8c5 0 9 2 11 6 2-4 6-6 11-6-2 5-6 8-11 8S3 13 1 8z"),
        ["crescent"] = F24("M15 3a9 9 0 1 0 6 15 7 7 0 1 1-6-15z"), ["bolt"] = F24("M13 2L5 14h6l-1 8 8-12h-6z"), ["arrow"] = F24("M12 2l8 9h-5v11H9V11H4z"),
    };
    static string Inv(double v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);
    /// <summary>One layer as SVG in the 100 unit square: placed, sized, mirrored, flipped and turned.</summary>
    static string Layer(EmblemLayer l)
    {
        if (!Svg.TryGetValue(l.Shape, out var s)) return ""; double k = l.Size / 100.0; var col = Emblems.Palette[Math.Clamp(l.Colour, 0, Emblems.Palette.Length - 1)];
        return $"<g transform='translate({Inv(50 + l.X / 2.0)} {Inv(50 + l.Y / 2.0)}) rotate({l.Turn}) scale({Inv(l.Mirror ? -k : k)} {Inv(l.Flip ? -k : k)}) translate(-50 -50)'>{s.Replace("'C'", $"'{col}'")}</g>";
    }
    static readonly Dictionary<string, Texture2D> Cache = new();
    /// <summary>An emblem drawn px pixels square. hull: as painted on a hull, without a filled ground at the bottom.</summary>
    public static Texture2D? Tex(Emblem? e, int px, bool hull = false)
    {
        if (e == null || e.Layers.Count == 0 || px < 2) return null; var key = $"{Emblems.Text(e)}|{px}|{hull}"; if (Cache.TryGetValue(key, out var t)) return t; if (Cache.Count > 400) Cache.Clear();
        var ls = e.Layers.AsEnumerable(); if (hull && Emblems.Shape(e.Layers[0].Shape) is { Base: true } b && !b.Id.EndsWith("rim") && b.Id is not ("ring" or "roundel")) ls = ls.Skip(1);
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 100 100' width='{px}' height='{px}'>{string.Concat(ls.Select(Layer))}</svg>";
        var img = new Image(); if (img.LoadSvgFromString(svg, 1) != Error.Ok) return null; img.GenerateMipmaps(); return Cache[key] = ImageTexture.CreateFromImage(img);
    }
    /// <summary>One shape on its own in a colour, filling the square: for the shape picker and the layer list.</summary>
    public static Texture2D? Shape(string id, int colour, int px) => Tex(new Emblem { Layers = { new() { Shape = id, Colour = colour } } }, px);
    /// <summary>A shape on its own in any colour (a picker's lit or plain ink): drawn white, to be tinted.</summary>
    public static Texture2D? White(string id, int px) => Shape(id, 0, px);
    /// <summary>A syndicate's emblem by its id or name, as far as this game knows: its own syndicate's, else what the server said of those with somebody online, else the one its name gives.</summary>
    public static Emblem Of(World w, Syndicate? own, string id, string name)
    {
        if (own is { } y && (y.Id == id || y.Name == name) && y.Emblem.Layers.Count > 0) return y.Emblem;
        if (w.SynCards().FirstOrDefault(c => c.Id == id || c.Name == name) is { Emblem.Layers.Count: > 0 } c) return c.Emblem; return Emblems.Default(name);
    }
    /// <summary>An emblem as a control, size pixels square, drawn from what get gives each frame it is asked to (live while it is being edited).</summary>
    public static Drawn View(Container? p, Func<Emblem?> get, float size, bool hull = false, bool live = false)
    {
        var d = new Drawn { CustomMinimumSize = new(size, size), SizeFlagsVertical = Control.SizeFlags.ShrinkCenter, SizeFlagsHorizontal = Control.SizeFlags.ShrinkCenter, Live = live, D = q => { if (Tex(get(), (int)size, hull) is { } t) q.DrawTextureRect(t, new(Vector2.Zero, new(size, size)), false); } };
        p?.AddChild(d); return d;
    }
    /// <summary>An emblem in a sunken square tile, as beside a syndicate's name.</summary>
    public static PanelContainer Tile(Container? p, Func<Emblem?> get, float tile, float mark, bool live = false)
    {
        var t = Ux.Tile(p, tile, Ux.Edge); var c = new CenterContainer { MouseFilter = Control.MouseFilterEnum.Ignore }; t.AddChild(c); View(c, get, mark, false, live); return t;
    }
}
