using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>What about somebody's looks can be chosen. New ones go at the end: a look is kept and sent as one whole number for each, in this order.</summary>
public enum Sty
{
    Shape, Head, Skin, Eyes, Age, Hair, HairColour, Grey, Beard, Brows, Height, Weight, Muscle,
    Top, TopMain, TopStraps, Legs, LegsMain, LegsStraps, Boots, BootsMain, Gear, GearMain, Hat, Face, Neck, NeckMain,
    Suit, Hard, Bands, Visor, EmblemChest, EmblemPack, NameBack, Stripes, StripesColour, Tank, Tape, Shell, Crest, CrestColour, Lamps, LampColour, Number
}
/// <summary>How somebody looks: a small whole number for each <see cref="Sty"/>, and the name stencilled on their suit ("" is their own name). It is only looks: nothing in the simulation asks for it.</summary>
public class Style
{
    public int[] N = Styles.Plain(); public string Label = "";
    [JsonIgnore] public int this[Sty s] { get => N[(int)s]; set => N[(int)s] = value; }
    public Style Copy() => new() { N = (int[])N.Clone(), Label = Label };
    public bool Same(Style o) => Label == o.Label && N.AsSpan().SequenceEqual(o.N);
}
/// <summary>Clothes saved under a name, to change into in one step.</summary>
public class Outfit { public string Name = ""; public int[] N = Array.Empty<int>(); }
/// <summary>One choice that is not everybody's from the start: bought at an outfitter for <paramref name="Price"/>, or, with a price of 0, unlocked by what somebody has done (<paramref name="Need"/> says what).</summary>
public record StylePiece(Sty Part, int N, int Price, string Need = "", Func<World, Player, bool>? Done = null) { public string Key => $"{Part}:{N}"; public string Name => Styles.Names[Part][N]; }
/// <summary>style: "set" (Text: the whole look), "buy" (Id: a piece), "save" (Text: a name; saves the clothes worn), "wear", "drop" and "rename" (N: which outfit; Text: its new name).</summary>
public record CStyle(string What, string Id = "", string Text = "", int N = 0) : Cmd;

/// <summary>The choices there are, which of them have to be earned or bought, and the rules for a look. Every list only ever grows at its end, because looks hold places in it.</summary>
public static class Styles
{
    public const int MostOutfits = 12, LongestLabel = 12;
    static readonly string[] Cloth = { "Slate", "Umber", "Blue", "Ochre", "Moss", "Charcoal", "Bone" }, Strap = { "Black", "Brown", "Khaki", "Tan", "Navy" }, Paint = { "Bone", "White", "Grey", "Slate", "Sand", "Olive", "Rust", "Navy" }, Band = { "Orange", "Blue", "Yellow", "Green", "Magenta", "Bone", "Royal blue", "Red", "Teal", "Violet" }, OnOff = { "Off", "On" };
    static string[] Count(string what, int n) => Enumerable.Range(1, n).Select(i => $"{what} {i}").ToArray();
    /// <summary>What each choice is called. A <see cref="Sty"/> that is not here is a slider from 0 to 100, or <see cref="Sty.Number"/>, 0 to 99.</summary>
    public static readonly Dictionary<Sty, string[]> Names = new()
    {
        [Sty.Shape] = new[] { "Broad", "Narrow" }, [Sty.Head] = Count("Head", 12), [Sty.Skin] = Count("Skin tone", 8), [Sty.Eyes] = new[] { "Dark brown", "Hazel", "Green", "Teal", "Blue", "Grey" },
        [Sty.Hair] = new[] { "Short, side parted", "Bob", "Cropped", "Ponytail", "Afro", "Swept back", "None" }, [Sty.HairColour] = new[] { "Black", "Dark brown", "Brown", "Light brown", "Blond", "Red", "Grey", "White", "Blue", "Plum" }, [Sty.Beard] = new[] { "None", "Stubble", "Short", "Full" }, [Sty.Brows] = new[] { "Thin", "Medium", "Heavy" },
        [Sty.Top] = new[] { "Coverall", "Padded jacket", "Plate vest", "Half cloak", "Long coat", "Belted coat", "Hooded smock", "Poncho", "Dock harness", "Armour vest", "Braced coverall", "Field coat" }, [Sty.TopMain] = Cloth, [Sty.TopStraps] = Strap,
        [Sty.Legs] = new[] { "Work trousers", "Panelled trousers", "Padded trousers" }, [Sty.LegsMain] = Cloth, [Sty.LegsStraps] = Strap, [Sty.Boots] = new[] { "Deck boots", "Work boots", "Armoured boots" }, [Sty.BootsMain] = Strap,
        [Sty.Gear] = new[] { "None", "Belt and pouches", "Crossbody bag", "Chest rig", "Tool harness" }, [Sty.GearMain] = Strap, [Sty.Hat] = new[] { "None", "Goggles", "Eyepiece", "Hard hat", "Hood", "Armoured helmet" }, [Sty.Face] = new[] { "None", "Respirator" }, [Sty.Neck] = new[] { "None", "Scarf", "Work tag" }, [Sty.NeckMain] = Cloth,
        [Sty.Suit] = Paint, [Sty.Hard] = Paint, [Sty.Bands] = Band, [Sty.Visor] = new[] { "Clear", "Amber", "Smoke", "Mirror" }, [Sty.EmblemChest] = OnOff, [Sty.EmblemPack] = OnOff, [Sty.NameBack] = OnOff,
        [Sty.Stripes] = new[] { "None", "One", "Two", "Chevron" }, [Sty.StripesColour] = new[] { "White", "Black", "Orange", "Yellow", "Blue", "Red" }, [Sty.Tank] = new[] { "Orange", "White", "Yellow", "Blue", "Olive", "Red" }, [Sty.Tape] = new[] { "None", "Arms", "All over" },
        [Sty.Shell] = Paint, [Sty.Crest] = new[] { "None", "One", "Two", "Checks" }, [Sty.CrestColour] = Band, [Sty.Lamps] = new[] { "Pair", "Left", "Right" }, [Sty.LampColour] = new[] { "Warm", "White", "Cold" },
    };
    /// <summary>How many choices there are: a value is from 0 to one less.</summary>
    public static int Choices(Sty s) => Names.TryGetValue(s, out var l) ? l.Length : s == Sty.Number ? 100 : 101;
    /// <summary>What a saved outfit holds: what is worn aboard, and nothing of the body or the suit.</summary>
    public static bool Worn(Sty s) => s is >= Sty.Top and <= Sty.NeckMain;
    public static readonly int All = Enum.GetValues<Sty>().Length;
    /// <summary>The look everything starts from: a slate coverall and the bone suit with orange bands.</summary>
    public static int[] Plain()
    {
        var n = new int[All]; void Set(Sty s, int v) => n[(int)s] = v; Set(Sty.Skin, 1); Set(Sty.Age, 22); Set(Sty.HairColour, 2); Set(Sty.Brows, 1); Set(Sty.Height, 55); Set(Sty.Weight, 42); Set(Sty.Muscle, 50); Set(Sty.Gear, 1); Set(Sty.Visor, 1); Set(Sty.EmblemChest, 1); Set(Sty.EmblemPack, 1); Set(Sty.NameBack, 1); Set(Sty.LampColour, 1); return n;
    }
    static StylePiece Rep(Sty part, int n, string faction, Standing least) => new(part, n, 0, $"{faction.Split(' ')[0]}: {Civ.Word(least)}", (w, p) => w.StandingOf(p, faction) >= least);
    /// <summary>What is not free from the start. Everything else is everybody's.</summary>
    public static readonly StylePiece[] Special =
    {
        new(Sty.Top, 1, 380), new(Sty.Top, 2, 520), new(Sty.Top, 3, 290), new(Sty.Top, 4, 640), new(Sty.Top, 5, 720), new(Sty.Top, 6, 340), new(Sty.Legs, 2, 260), new(Sty.Gear, 3, 240), new(Sty.Hat, 2, 180), new(Sty.Hat, 4, 150), new(Sty.Face, 1, 120), new(Sty.Visor, 3, 450), new(Sty.Stripes, 3, 200),
        new(Sty.Top, 8, 0, "Finish 25 contracts", (_, p) => p.Deeds.GetValueOrDefault("jobs") >= 25), new(Sty.Gear, 4, 0, "Finish 10 contracts", (_, p) => p.Deeds.GetValueOrDefault("jobs") >= 10), new(Sty.Crest, 3, 0, "Pay off a ship", (_, p) => p.Record.Paid > 0),
        Rep(Sty.Top, 9, "Concord Authority", Standing.Trusted), Rep(Sty.Hat, 5, "Vanguard Protectorate", Standing.Trusted), Rep(Sty.Boots, 2, "Vanguard Protectorate", Standing.Trusted), new(Sty.Bands, 9, 0, "Chart a system first", (_, p) => p.Deeds.GetValueOrDefault("charted") > 0),
    };
    static readonly Dictionary<(Sty, int), StylePiece> At = Special.ToDictionary(x => (x.Part, x.N)); static readonly Dictionary<string, StylePiece> ByKey = Special.ToDictionary(x => x.Key);
    public static StylePiece? Piece(Sty part, int n) => At.GetValueOrDefault((part, n));
    public static StylePiece? Piece(string key) => ByKey.GetValueOrDefault(key);
    public static bool Owns(Player p, Sty part, int n) => Piece(part, n) is not { } x || p.Owned.Contains(x.Key);
    /// <summary>Whether a station's outfitter has a piece for sale. Each stocks about two thirds of them, always the same ones.</summary>
    public static bool Sells(string station, StylePiece x) => x.Price > 0 && Rng.Hash(41, station + "|" + x.Key) % 3 != 0;
    /// <summary>Why a look cannot be worn by this player, or null if it can.</summary>
    public static string? Check(Player p, Style? s)
    {
        if (s?.N == null || s.N.Length != All || s.Label == null) return "That is not a look"; if (s.Label != Label(s.Label)) return "That name does not fit on a suit";
        for (int i = 0; i < All; i++) if (s.N[i] < 0 || s.N[i] >= Choices((Sty)i)) return "No such choice"; else if (!Owns(p, (Sty)i, s.N[i])) return $"You do not have the {Names[(Sty)i][s.N[i]].ToLowerInvariant()} yet"; return null;
    }
    /// <summary>A name as it can be stencilled: capitals, and short.</summary>
    public static string Label(string s) { var t = new string((s ?? "").ToUpperInvariant().Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or '.').Take(LongestLabel).ToArray()).Trim(); return t; }
    /// <summary>The look as text, to send: its numbers split by ',', then '|' and the name on the suit.</summary>
    public static string Text(Style s) => string.Join(",", s.N) + "|" + s.Label;
    /// <summary>A look from its text, or null if the text is not one (its values are not checked: see <see cref="Check"/>).</summary>
    public static Style? Parse(string? t)
    {
        if (string.IsNullOrEmpty(t) || t.Length > 400) return null; int bar = t.IndexOf('|'); if (bar < 0) return null; var f = t[..bar].Split(','); if (f.Length != All) return null; var s = new Style { Label = t[(bar + 1)..] };
        for (int i = 0; i < All; i++) if (!int.TryParse(f[i], System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out s.N[i])) return null; return s;
    }
    /// <summary>A look made up from a number, of free things only. The same number always gives the same look, so people who never chose one still differ.</summary>
    public static Style Random(ulong seed)
    {
        var r = new Rng(seed); var s = new Style(); int Of(Sty k) { int n; do n = (int)r.Int(0, Choices(k) - 1); while (Piece(k, n) != null); return n; }
        foreach (var k in new[] { Sty.Shape, Sty.Head, Sty.Skin, Sty.Eyes, Sty.Hair, Sty.Brows, Sty.Top, Sty.TopMain, Sty.TopStraps, Sty.Legs, Sty.LegsMain, Sty.LegsStraps, Sty.Boots, Sty.BootsMain, Sty.Gear, Sty.GearMain, Sty.Bands }) s[k] = Of(k);
        s[Sty.HairColour] = (int)r.Int(0, 6); s[Sty.Age] = (int)r.Int(8, 70); s[Sty.Grey] = s[Sty.Age] > 45 ? (int)r.Int(0, 60) : 0; if (s[Sty.Shape] == 0 && r.Int(0, 2) == 0) s[Sty.Beard] = (int)r.Int(1, 3);
        foreach (var k in new[] { Sty.Height, Sty.Weight, Sty.Muscle }) s[k] = (int)r.Int(20, 80); s[Sty.Number] = (int)r.Int(1, 99); return s;
    }
    /// <summary>Makes a look from an older game whole: choices added since then start as in <see cref="Plain"/>, and anything out of range does too.</summary>
    public static void Mend(Style s) { var n = Plain(); for (int i = 0; i < All && i < (s.N?.Length ?? 0); i++) if (s.N![i] >= 0 && s.N[i] < Choices((Sty)i)) n[i] = s.N[i]; s.N = n; s.Label = Label(s.Label); }
    /// <summary>A look with an outfit's clothes on.</summary>
    public static Style Dressed(Style s, Outfit o) { var t = s.Copy(); int k = 0; for (int i = 0; i < All; i++) if (Worn((Sty)i) && k < o.N.Length) t.N[i] = o.N[k++]; return t; }
    /// <summary>The look somebody has before they choose one.</summary>
    public static Style First(ulong world, string id) => Random(Rng.Hash(world, "style:" + id));
}

public partial class Player
{
    /// <summary>How they look. Others are told of it; only they, and the save, know what they own.</summary>
    public Style Style = new();
    /// <summary>The special pieces they have earned or bought (<see cref="StylePiece.Key"/>). Not things: they take no room, and are never dropped, stolen, sold or lost.</summary>
    public HashSet<string> Owned = new();
    public List<Outfit> Outfits = new();
    /// <summary>Counts of what they have done, for what that unlocks: "jobs" contracts finished, "charted" systems charted first.</summary>
    public Dictionary<string, int> Deeds = new();
}

public partial class World
{
    void Deed(Player p, string what) => p.Deeds[what] = p.Deeds.GetValueOrDefault(what) + 1;
    /// <summary>Gives everybody online the pieces they have earned. Once earned they are kept, whatever happens to a standing later.</summary>
    void Unlocks()
    {
        if (Mirror) return; foreach (var p in People) foreach (var x in Styles.Special) if (x.Done != null && !p.Owned.Contains(x.Key) && x.Done(this, p)) { p.Owned.Add(x.Key); Tell(p, $"Unlocked for your locker: {x.Name.ToLowerInvariant()}"); Event("unlock", p.Id, 0, x.Key); }
    }
    void StyleCmd(Player p, CStyle c)
    {
        switch (c.What)
        {
            case "set": { var s = Styles.Parse(c.Text); if (Styles.Check(p, s) is { } no) { Tell(p, no); return; } p.Style = s!; break; }
            case "buy":
                {
                    if (Styles.Piece(c.Id) is not { Price: > 0 } x || StationOf(p) is not { } sid || !Styles.Sells(sid, x)) { Tell(p, "Not sold here"); return; } if (p.Owned.Contains(x.Key)) { Tell(p, "You have that already"); return; }
                    if (Refused(p)) { Tell(p, $"Service refused. {p.Loan.Lender} has flagged this account"); return; } if (p.Credits < x.Price) { Tell(p, $"Not enough credits ({x.Price} needed)"); return; }
                    p.Credits -= x.Price; Event("cash", p.Id, 1); p.Owned.Add(x.Key); Tell(p, $"Bought: {x.Name.ToLowerInvariant()}. It is in your locker"); break;
                }
            case "save": { if (p.Outfits.Count >= Styles.MostOutfits) { Tell(p, $"{Styles.MostOutfits} outfits is the limit"); return; } p.Outfits.Add(new() { Name = Clean(c.Text == "" ? $"Outfit {p.Outfits.Count + 1}" : c.Text), N = Enumerable.Range(0, Styles.All).Where(i => Styles.Worn((Sty)i)).Select(i => p.Style.N[i]).ToArray() }); break; }
            case "wear": if (c.N >= 0 && c.N < p.Outfits.Count) { var s = Styles.Dressed(p.Style, p.Outfits[c.N]); if (Styles.Check(p, s) is { } no) Tell(p, no); else p.Style = s; } break;
            case "drop": if (c.N >= 0 && c.N < p.Outfits.Count) p.Outfits.RemoveAt(c.N); break;
            case "rename": if (c.N >= 0 && c.N < p.Outfits.Count && c.Text.Trim() != "") p.Outfits[c.N].Name = Clean(c.Text); break;
        }
    }
}
