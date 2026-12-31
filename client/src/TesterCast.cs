using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Sheets of made-up people, to look over for faults: `tools/shots.sh OUT look-cast`. Every choice there is may turn up. CBI_CAST sets some of them for all ("Hat=3,Beard=3"; "Head=#" runs through the choices one by one), CBI_FROM the first seed, CBI_ROWS how many people, CBI_VIEWS which views (face, turned, side, back, front, behind, high).</summary>
public partial class Tester
{
    static readonly Dictionary<string, LookRig.View> CastViews = new() { ["face"] = new(0.4f, 1.62f, 0), ["turned"] = new(0.4f, 1.62f, 0.75f), ["side"] = new(0.44f, 1.6f, 1.57f), ["back"] = new(0.46f, 1.6f, 2.7f), ["bust"] = new(0.85f, 1.4f, 0.4f), ["front"] = new(2.0f, 0.92f, 0.15f), ["behind"] = new(2.0f, 0.92f, 3.5f), ["chest"] = new(0.9f, 1.25f, -0.5f), ["low"] = new(1.15f, 0.55f, 0.5f) };
    static string Env(string k, string or) => System.Environment.GetEnvironmentVariable(k) is { Length: > 0 } v ? v : or;
    /// <summary>Anybody at all: any choice, paid for or not.</summary>
    static Style Anybody(ulong seed) { var r = new Rng(seed * 7919 + 3); var s = Styles.Random(seed * 31 + 5); foreach (var k in new[] { Sty.Head, Sty.Hair, Sty.Top, Sty.Legs, Sty.Boots, Sty.Gear, Sty.Hat, Sty.Face, Sty.Neck, Sty.NeckMain, Sty.HairColour }) s[k] = (int)r.Int(0, Styles.Choices(k) - 1); if (r.Int(0, 1) == 0) s[Sty.Hat] = 0; if (r.Int(0, 2) > 0) s[Sty.Face] = 0; if (r.Int(0, 1) == 0) s[Sty.Neck] = 0; foreach (var k in new[] { Sty.Height, Sty.Weight, Sty.Muscle, Sty.Age }) s[k] = (int)r.Int(0, 100); s[Sty.Beard] = s[Sty.Shape] == 0 ? (int)r.Int(0, 3) : 0; return s; }
    async Task CastSheet()
    {
        var rig = new LookRig(); AddChild(rig); rig.On = true; Ux.Instant = true; int from = int.Parse(Env("CBI_FROM", "0")), rows = int.Parse(Env("CBI_ROWS", "8")), px = int.Parse(Env("CBI_PX", "300")); var views = Env("CBI_VIEWS", "face,turned,side,back,front,behind").Split(','); bool suit = Env("CBI_SUIT", "") != "";
        var sets = Env("CBI_CAST", "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split('=')).ToList(); int across = Math.Max(1, int.Parse(Env("CBI_ACROSS", "1"))); int lines = (rows + across - 1) / across; rig.Vp.Size = new(px, px); rig.Vp.TransparentBg = false; var sheet = Image.CreateEmpty(px * views.Length * across, px * lines, false, Image.Format.Rgb8);
        for (int i = 0; i < rows; i++)
        {
            var s = Env("CBI_PLAIN", "") != "" ? new Style() : Anybody((ulong)(from + i)); foreach (var kv in sets) { var k = Enum.Parse<Sty>(kv[0]); s[k] = kv[1].StartsWith('#') ? (kv[1].Length > 1 ? (from + i) / int.Parse(kv[1][1..]) : from + i) % Styles.Choices(k) : int.Parse(kv[1]); }
            GD.Print($"cast {from + i}: " + string.Join(" ", new[] { Sty.Shape, Sty.Head, Sty.Skin, Sty.Hair, Sty.Beard, Sty.Brows, Sty.Age, Sty.Weight, Sty.Muscle, Sty.Height, Sty.Top, Sty.Legs, Sty.Boots, Sty.Gear, Sty.Hat, Sty.Face, Sty.Neck }.Select(k => $"{k}={s[k]}"))); rig.Wear(s, suit);
            for (int v = 0; v < views.Length; v++) { rig.Frame(CastViews[views[v]] with { Mid = CastViews[views[v]].Mid * (views[v] is "front" or "behind" or "low" ? 1 : Figure.Tallness(s[Sty.Height])) }, true); await Frames(3); var im = rig.Vp.GetTexture().GetImage(); im.Convert(Image.Format.Rgb8); sheet.BlitRect(im, new(0, 0, px, px), new((i % across * views.Length + v) * px, i / across * px)); }
        }
        sheet.SavePng($"{Dir}/look-cast-{from}.png"); rig.QueueFree();
    }
}
