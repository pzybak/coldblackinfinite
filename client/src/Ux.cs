using Godot;
namespace ColdBlack.Client;

/// <summary>The look of every menu and window (the approved "Hub A" style): colours, type, sizes, and how dates, times and credits are written. Drawing is in UxDraw.cs, ready-made controls in UxParts.cs. See docs/ui.md.</summary>
public static partial class Ux
{
    // ---- colours
    /// <summary>Behind everything.</summary>
    public static readonly Color Page = new("05070a");
    /// <summary>The big panel's fill runs from Top to Bottom; Edge is its 1 px rim.</summary>
    public static readonly Color Top = new(new Color("11171f"), 0.95f), Bottom = new(new Color("080b0f"), 0.97f), Edge = new("3b4859");
    /// <summary>Dividers: Line between sections, Soft round items.</summary>
    public static readonly Color Line = new("263242"), Soft = new("1f2935");
    /// <summary>Text, from strongest to faintest.</summary>
    public static readonly Color Strong = new("eef2f6"), Body = new("d6dde6"), Body2 = new("c9d3de"), Sub = new("b3bfcd"), Muted = new("8f9cad"), Faint = new("6f7c8d");
    /// <summary>The accent. Light is lit text (the active tab, a held item); Hot the hurt-but-alive orange.</summary>
    public static readonly Color Amber = new("f0a640"), Light = new("ffc477"), Hot = new("ffb27a");
    /// <summary>The primary button's gradient and the dark text on it.</summary>
    public static readonly Color BtnTop = new("f6b45a"), BtnBottom = new("d98b25"), BtnInk = new("1a1206"), Ink = new("0b0f14");
    /// <summary>Good, bad (and the rim of a dangerous button), information.</summary>
    public static readonly Color Good = new("7fd1a8"), Bad = new("ff8a7a"), BadEdge = new("6a3a36"), Info = new("7fb8e0");
    /// <summary>Fills: a secondary button or empty bar (Well), a sunken box such as a logo tile or text field (Inset), an unchosen segment (Seg), a menu pop-up (Pop).</summary>
    public static readonly Color Well = new("1a222c"), Inset = new("0b1016"), Seg = new("141b24"), Pop = new("121922");
    /// <summary>An item's square: empty, or holding something.</summary>
    public static readonly Color SlotEmpty = new(1, 1, 1, 0.02f), SlotEmptyEdge = new("1c2633"), SlotFull = new(new Color("7fb8e0"), 0.05f), SlotFullEdge = new("2a3848");
    /// <summary>A list row: plain, or chosen (lit amber).</summary>
    public static readonly Color RowFill = new(1, 1, 1, 0.025f), RowEdge = new("1f2935"), PickFill = new(new Color("f0a640"), 0.12f), PickEdge = new(new Color("f0a640"), 0.55f);
    /// <summary>A colour at a given opacity.</summary>
    public static Color A(Color c, float a) => new(c, a);

    // ---- shapes
    /// <summary>The corner cut of the big panel, and of everything smaller.</summary>
    public const float BigCut = 28, ItemCut = 10;
    /// <summary>The hub panel's size on the 1600x900 canvas.</summary>
    public static readonly Vector2 HubSize = new(1260, 700);
    /// <summary>The open transition: a short rise and fade.</summary>
    public const float OpenTime = 0.16f;
    /// <summary>Set by the screenshot tour: windows open without their transition.</summary>
    public static bool Instant;

    // ---- type
    static readonly Dictionary<string, Font> F_ = new();
    static Font Load(string n) { if (F_.TryGetValue(n, out var f)) return f; return F_[n] = new FontFile { Data = GD.Load<FontFile>($"res://fonts/{n}.ttf").Data, Antialiasing = TextServer.FontAntialiasing.Gray, GenerateMipmaps = true, Hinting = TextServer.Hinting.Light }; }
    /// <summary>Titillium Web: all text and numbers, at 400, 600 or 700.</summary>
    public static Font Reg => Load("TitilliumWeb-Regular"); public static Font Semi => Load("TitilliumWeb-SemiBold"); public static Font Bold => Load("TitilliumWeb-Bold");
    /// <summary>Titillium Web at a CSS weight: 400, 600 or 700.</summary>
    public static Font Weight(int w) => w >= 700 ? Bold : w >= 600 ? Semi : Reg;
    /// <summary>Michroma, for headings, tabs, buttons and section labels: always upper case, letter-spaced by track ems at this size.</summary>
    public static Font Wide(int size, float track = 0.14f)
    {
        var k = $"wide{size}/{track}"; if (F_.TryGetValue(k, out var f)) return f;
        return F_[k] = new FontVariation { BaseFont = Type.Wide, SpacingGlyph = Mathf.RoundToInt(size * track) };
    }
    /// <summary>Sizes from the mockups, in pixels on the 1600x900 canvas: Michroma tabs, section labels, buttons and chips; Titillium for small print, notes, list text, row names, a heading and the credits at the top.</summary>
    public static class Sz { public const int Tab = 12, Label = 11, Button = 10, Chip = 9, Small = 14, Note = 15, Text = 16, Row = 17, Name = 18, Title = 30, Money = 26; }

    // ---- words and numbers
    static readonly System.Globalization.CultureInfo En = System.Globalization.CultureInfo.InvariantCulture;
    /// <summary>A sum of credits without the sign: "12,480". The sign is drawn (<see cref="Credit"/>), never typed.</summary>
    public static string Cr(double v) => Math.Round(v).ToString("#,0", En);
    /// <summary>The calendar for absolute times: Galactic Standard year and day, and the clock. The clock agrees with the stations' own screens; a new game starts on GS 412.073.</summary>
    public static string Date(double now) { long day = (long)Math.Floor(now / 86400) + Epoch; int m = (int)(now / 60 % 1440 + 1440) % 1440; return $"GS {day / 365}.{day % 365 + 1:000} · {m / 60:00}:{m % 60:00}"; }
    /// <summary>The day the clock starts on: year 412, day 73.</summary>
    const long Epoch = 412 * 365 + 72;
    /// <summary>Just the calendar day: "GS 412.073".</summary>
    public static string Day(double at) { long day = (long)Math.Floor(at / 86400) + Epoch; return $"GS {day / 365}.{day % 365 + 1:000}"; }
    /// <summary>A span of time, short: "40 min", "17h 40m", "6 d".</summary>
    public static string Span(double s)
    {
        s = Math.Max(0, s); if (s < 3600) return $"{Math.Max(1, Math.Ceiling(s / 60)):0} min"; if (s < 48 * 3600) { int m = (int)(s / 60); return m % 60 == 0 ? $"{m / 60}h" : $"{m / 60}h {m % 60:00}m"; }
        return $"{Math.Floor(s / 86400):0} d";
    }
    /// <summary>A distance in space, in metres: "41,200 km", "380 Mm", "2.41 AU".</summary>
    public static string Dist(double d) => d < 1e7 ? (d / 1000).ToString("#,0", En) + " km" : d < 2e9 ? (d / 1e6).ToString("#,0", En) + " Mm" : (d / Sim.StarSystem.AU).ToString("0.##", En) + " AU";
    /// <summary>How long ago: "just now", "8 min ago", "2 days ago".</summary>
    public static string Ago(double s) => s < 60 ? "just now" : s < 3600 ? $"{s / 60:0} min ago" : s < 86400 ? $"{s / 3600:0} h ago" : s < 2 * 86400 ? "a day ago" : $"{s / 86400:0} days ago";
}
