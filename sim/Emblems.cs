namespace ColdBlack.Sim;

/// <summary>One layer of an emblem: a shape from the library (<see cref="Emblems.Shapes"/>), one of the twelve colours (<see cref="Emblems.Palette"/>), where its middle is (X right and Y down, -100 to 100: the edges of the emblem's square),
/// its size (percent of the square, <see cref="Emblems.SizeLeast"/> to <see cref="Emblems.SizeMost"/>), its turn (degrees clockwise, 0 to 359), and whether it is mirrored (left for right) and flipped (top for bottom), both before it is turned.</summary>
public class EmblemLayer { public string Shape = ""; public int Colour, X, Y, Size = 100, Turn; public bool Mirror, Flip; }
/// <summary>A syndicate's emblem: up to <see cref="Emblems.Most"/> layers, the first drawn first (at the bottom).</summary>
public class Emblem { public List<EmblemLayer> Layers = new(); }
/// <summary>A shape in the library: its id, its name for the layer list, and whether it is a base (a ground the rest sit on, drawn filling the square at size 100) or a symbol.</summary>
public record EmblemShape(string Id, string Name, bool Base);
/// <summary>What every game is told of a syndicate that has somebody online: its id, name and emblem, and which of its members are online, so a name in a list or over a ship can carry the emblem.</summary>
public class SynCard { public string Id = "", Name = ""; public Emblem Emblem = new(); public List<string> Online = new(); }

/// <summary>Syndicate emblems, layered like a soldier's calling card: a fixed library of shapes, twelve colours, and each layer placed, sized, turned, mirrored and flipped. Every game draws them from the same numbers.
/// The text form (<see cref="Text"/>, <see cref="Parse"/>) is what a game sends: layers bottom first, split by ';', each "shape,colour,x,y,size,turn,flags" with flags 1 mirror and 2 flip.</summary>
public static class Emblems
{
    public const int Most = 12, SizeLeast = 4, SizeMost = 150, Span = 100;
    /// <summary>The twelve colours, as the emblem screen shows them: white, light grey, grey, navy, near black, amber, gold, red, magenta, blue, teal, green.</summary>
    public static readonly string[] Palette = { "#eef2f6", "#b3bfcd", "#5a6573", "#1c2733", "#0b1016", "#f0a640", "#e8c46a", "#e0605a", "#c04a8a", "#7fb8e0", "#5fd0c0", "#7fd1a8" };
    /// <summary>The library: bases first, then symbols in the order the emblem screen lays them out.</summary>
    public static readonly EmblemShape[] Shapes =
    {
        new("shield", "Shield", true), new("shieldrim", "Shield rim", true), new("disc", "Disc", true), new("ring", "Ring", true), new("hexagon", "Hexagon", true), new("hexrim", "Hexagon rim", true), new("square", "Square", true), new("roundel", "Roundel", true),
        new("star", "Star", false), new("dot", "Dot", false), new("triangle", "Triangle", false), new("chevrons", "Chevrons", false), new("plus", "Cross", false), new("lens", "Lens", false),
        new("starline", "Star outline", false), new("pennant", "Pennant", false), new("target", "Target", false), new("caret", "Caret", false), new("burst", "Burst", false), new("diamond", "Diamond", false),
        new("chevron", "Chevron", false), new("bar", "Bar", false), new("wing", "Wing", false), new("crescent", "Crescent", false), new("bolt", "Bolt", false), new("arrow", "Arrow", false),
    };
    public static EmblemShape? Shape(string id) { foreach (var s in Shapes) if (s.Id == id) return s; return null; }
    /// <summary>Why an emblem cannot be used, or null if it can.</summary>
    public static string? Check(Emblem? e)
    {
        if (e == null || e.Layers.Count == 0) return "An emblem needs at least one layer"; if (e.Layers.Count > Most) return $"An emblem has at most {Most} layers";
        foreach (var l in e.Layers)
        {
            if (l == null || Shape(l.Shape) == null) return "No such shape"; if (l.Colour is < 0 or >= 12) return "No such colour";
            if (l.X is < -Span or > Span || l.Y is < -Span or > Span) return "A layer must stay over the emblem"; if (l.Size is < SizeLeast or > SizeMost) return $"A layer's size is {SizeLeast}% to {SizeMost}%"; if (l.Turn is < 0 or > 359) return "A layer turns 0 to 359 degrees";
        }
        return null;
    }
    /// <summary>The emblem as text, to send or keep.</summary>
    public static string Text(Emblem e) => string.Join(";", e.Layers.Select(l => $"{l.Shape},{l.Colour},{l.X},{l.Y},{l.Size},{l.Turn},{(l.Mirror ? 1 : 0) | (l.Flip ? 2 : 0)}"));
    /// <summary>An emblem from its text, or null if the text is not one (its values are not checked: see <see cref="Check"/>).</summary>
    public static Emblem? Parse(string? s)
    {
        if (string.IsNullOrWhiteSpace(s) || s.Length > 600) return null; var e = new Emblem(); var inv = System.Globalization.CultureInfo.InvariantCulture;
        foreach (var part in s.Split(';'))
        {
            var f = part.Split(','); if (f.Length != 7 || e.Layers.Count > Most) return null; var n = new int[6];
            for (int i = 0; i < 6; i++) if (!int.TryParse(f[i + 1], System.Globalization.NumberStyles.AllowLeadingSign, inv, out n[i])) return null;
            e.Layers.Add(new() { Shape = f[0].Trim().ToLowerInvariant(), Colour = n[0], X = n[1], Y = n[2], Size = n[3], Turn = n[4], Mirror = (n[5] & 1) != 0, Flip = (n[5] & 2) != 0 });
        }
        return e;
    }
    /// <summary>A copy, so what a game is sent is never the syndicate's own list.</summary>
    public static Emblem Copy(Emblem e) => new() { Layers = e.Layers.Select(l => new EmblemLayer { Shape = l.Shape, Colour = l.Colour, X = l.X, Y = l.Y, Size = l.Size, Turn = l.Turn, Mirror = l.Mirror, Flip = l.Flip }).ToList() };
    /// <summary>A new syndicate's emblem, from its name: a navy shield with a rim and a symbol in one accent colour. The same name always gives the same emblem.</summary>
    public static Emblem Default(string name)
    {
        ulong h = Rng.Hash(0, "emblem:" + (name ?? "").ToLowerInvariant()); int[] accents = { 5, 6, 7, 8, 9, 10, 11, 0 }; string[] marks = { "star", "chevrons", "triangle", "plus", "target", "diamond", "burst", "wing", "crescent", "bolt", "arrow", "caret" };
        int c = accents[(int)(h % (ulong)accents.Length)]; var m = marks[(int)(h / 8 % (ulong)marks.Length)]; bool hex = h / 96 % 3 == 0;
        return new() { Layers = { new() { Shape = hex ? "hexagon" : "shield", Colour = 3 }, new() { Shape = hex ? "hexrim" : "shieldrim", Colour = c }, new() { Shape = m, Colour = c, Y = hex ? 0 : -6, Size = 52 } } };
    }
}

public partial class Syndicate
{
    /// <summary>Its emblem, set by the owner (or whoever the owner's "emblem" setting lets). A new syndicate gets one from its name (<see cref="Emblems.Default"/>).</summary>
    public Emblem Emblem = new();
}

public partial class World
{
    /// <summary>On a copy: what the server said about every syndicate with somebody online.</summary>
    public List<SynCard> CardsSeen = new();
    /// <summary>Every syndicate with a member online, with its emblem: what every game is told. On a copy, what it was told.</summary>
    public List<SynCard> SynCards()
    {
        if (Mirror) return CardsSeen; var d = new Dictionary<string, SynCard>(); var l = new List<SynCard>();
        foreach (var p in People) if (SynOf(p.Id) is { } y) { if (!d.TryGetValue(y.Id, out var c)) { d[y.Id] = c = new() { Id = y.Id, Name = y.Name, Emblem = Emblems.Copy(y.Emblem) }; l.Add(c); } c.Online.Add(p.Id); }
        return l;
    }
    /// <summary>The card of the syndicate a player online is in, or null.</summary>
    public SynCard? SynCardOf(string player) => SynCards().FirstOrDefault(c => c.Online.Contains(player));
    /// <summary>Sets the syndicate's emblem from its text form: refused, with the reason, to somebody the owner's setting does not reach or for an emblem that breaks the rules.</summary>
    void SetEmblem(Player p, Syndicate? y, string text)
    {
        if (y == null) { Tell(p, "You are not in a syndicate"); return; } if (!Can(y, p.Id, Perm.Emblem)) { Tell(p, $"The emblem is changed by {Level.Name(y.Levels.GetValueOrDefault("emblem", Level.Owner))}"); return; }
        var e = Emblems.Parse(text); if (e == null) { Tell(p, "That is not an emblem"); return; } if (Emblems.Check(e) is { } no) { Tell(p, no); return; } if (Emblems.Text(e!) == Emblems.Text(y.Emblem)) return;
        y.Emblem = e!; SynRadio(y, $"{p.Name} changed the syndicate's emblem");
    }
}
