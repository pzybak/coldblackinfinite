using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The pictures on the tiles of the look menus, one strip for each kind of choice (client/textures/looks). They are photographs of the real pieces, taken by the game itself: `tools/shots.sh OUT look-icons` takes them again after the pieces change.</summary>
public static class LookIcons
{
    /// <summary>One strip: its name, the size of a picture, how many, which of a choice's numbers the first is, and the choice.</summary>
    public record Strip(string Name, int W, int H, int N, int From, Sty Part);
    public static readonly Strip[] All =
    {
        new("heads", 194, 194, 12, 0, Sty.Head), new("hairs", 194, 194, 6, 0, Sty.Hair), new("tops", 288, 320, 12, 0, Sty.Top), new("legs", 288, 320, 3, 0, Sty.Legs), new("boots", 288, 320, 3, 0, Sty.Boots), new("gear", 288, 320, 4, 1, Sty.Gear),
        new("hats", 288, 320, 5, 1, Sty.Hat), new("face", 288, 320, 1, 1, Sty.Face), new("neck", 288, 320, 2, 1, Sty.Neck), new("suits", 288, 320, 4, 0, Sty.Suit)
    };
    /// <summary>The suit parts that are sold or earned, in the order of the "suits" strip.</summary>
    static readonly (Sty part, int n)[] SuitParts = { (Sty.Visor, 3), (Sty.Stripes, 3), (Sty.Crest, 3), (Sty.Bands, 9) };
    static readonly Dictionary<string, Texture2D> Loaded = new();
    static Texture2D? Tex(string n) { if (Loaded.TryGetValue(n, out var t)) return t; var p = $"res://textures/looks/{n}.png"; return ResourceLoader.Exists(p) ? Loaded[n] = GD.Load<Texture2D>(p) : null; }
    /// <summary>The picture of a choice, or null if there is none.</summary>
    public static AtlasTexture? Of(Sty part, int n)
    {
        var s = All.FirstOrDefault(s => s.Part == part && s.Name != "suits"); int i = s == null ? -1 : n - s.From; if (s == null) { i = Array.IndexOf(SuitParts, (part, n)); s = All[^1]; } if (i < 0 || i >= s.N || Tex(s.Name) is not { } t) return null;
        return new AtlasTexture { Atlas = t, Region = new(i * s.W, 0, s.W, s.H), FilterClip = true };
    }
    /// <summary>Takes every strip again.</summary>
    public static async System.Threading.Tasks.Task Make(Node on)
    {
        var rig = new LookRig(); on.AddChild(rig); rig.On = true; var dir = ProjectSettings.GlobalizePath("res://textures/looks/"); System.IO.Directory.CreateDirectory(dir); bool was = Ux.Instant; Ux.Instant = true;
        int[] colour = { 0, 1, 3, 3, 2, 3, 5, 4, 1, 5, 6, 1 };
        foreach (var s in All)
        {
            var strip = Image.CreateEmpty(s.W * s.N, s.H, false, Image.Format.Rgba8); rig.Vp.Size = new(s.W, s.H);
            for (int i = 0; i < s.N; i++)
            {
                var k = new Style(); k[Sty.Gear] = 0; bool suit = s.Name == "suits"; LookRig.View v;
                switch (s.Name)
                {
                    case "heads": k[Sty.Head] = i; k[Sty.Skin] = new[] { 1, 6, 1, 3, 0, 7, 2, 4, 1, 5, 2, 0 }[i]; k[Sty.Hair] = new[] { 0, 2, 5, 1, 3, 4, 0, 2, 1, 2, 5, 3 }[i]; k[Sty.HairColour] = new[] { 2, 0, 1, 1, 4, 0, 3, 0, 5, 0, 1, 2 }[i]; v = new(0.36f, 1.63f, 0.35f); break;
                    case "hairs": k[Sty.Hair] = i; v = new(0.36f, 1.64f, i == 3 ? 1.2f : 0.6f); break;
                    case "tops": k[Sty.Top] = i; k[Sty.TopMain] = colour[i]; k[Sty.LegsMain] = 5; k[Sty.TopStraps] = i is 1 or 8 ? 1 : 0; v = new(0.94f, 1.12f, 0.3f); break;
                    case "legs": k[Sty.Legs] = i; k[Sty.LegsMain] = new[] { 0, 5, 1 }[i]; v = new(1.12f, 0.55f, 0.35f); break;
                    case "boots": k[Sty.Boots] = i; k[Sty.LegsMain] = 5; v = new(0.56f, 0.22f, 0.7f); break;
                    case "gear": k[Sty.Gear] = i + 1; k[Sty.GearMain] = 1; v = new(0.98f, 1.08f, 0.35f); break;
                    case "hats": k[Sty.Hat] = i + 1; k[Sty.TopMain] = new[] { 0, 5, 3, 1, 5 }[i]; v = new(0.5f, 1.63f, 0.5f); break;
                    case "face": k[Sty.Face] = 1; v = new(0.46f, 1.58f, 0.5f); break;
                    case "neck": k[Sty.Neck] = i + 1; k[Sty.NeckMain] = 1; v = new(0.56f, 1.42f, 0.3f); break;
                    default: var (part, n) = SuitParts[i]; k[part] = n; k[Sty.NameBack] = 0; if (part == Sty.Stripes) k[Sty.StripesColour] = 2; if (part == Sty.Crest) { k[Sty.CrestColour] = 0; k[Sty.Shell] = 1; } v = part switch { Sty.Visor => new(0.62f, 1.66f, 0.45f), Sty.Crest => new(0.66f, 1.68f, 2.5f), _ => new(0.8f, 1.35f, 1.1f) }; break;
                }
                rig.Wear(k, suit); rig.Frame(v, true); rig.Heads(s.Name is "heads" or "hairs" or "hats" or "face" or "neck"); for (int f = 0; f < 4; f++) await on.ToSignal(on.GetTree(), SceneTree.SignalName.ProcessFrame);
                var im = rig.Vp.GetTexture().GetImage(); im.Convert(Image.Format.Rgba8); strip.BlitRect(im, new(0, 0, s.W, s.H), new(i * s.W, 0));
            }
            strip.SavePng(dir + s.Name + ".png");
        }
        Ux.Instant = was; rig.QueueFree();
    }
}
