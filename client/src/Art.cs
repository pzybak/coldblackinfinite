using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Typefaces. All are open fonts shipped in client/fonts with their licences.</summary>
public static class Type
{
    static readonly Dictionary<string, Font> C = new();
    static Font F(string n, string ext = "ttf") { if (C.TryGetValue(n, out var f)) return f; return C[n] = new FontFile { Data = GD.Load<FontFile>($"res://fonts/{n}.{ext}").Data /* through the importer: a packaged game has no loose font files */, Antialiasing = TextServer.FontAntialiasing.Gray, GenerateMipmaps = true }; }
    public static Font Bold => F("BarlowCondensed-Bold"); public static Font Text => F("BarlowCondensed-Medium"); public static Font Mono => F("ShareTechMono-Regular"); /// <summary>The old windows' text: Titillium Web, as the new look.</summary>
    public static Font Menu => F("TitilliumWeb-Regular"); public static Font MenuHead => F("TitilliumWeb-SemiBold"); static Font W(string n, int wght) { if (C.TryGetValue(n + wght, out var f)) return f; return C[n + wght] = new FontVariation { BaseFont = F(n), VariationOpentype = new Godot.Collections.Dictionary { [TextServerManager.GetPrimaryInterface().NameToTag("wght")] = wght } }; }
    public static Font Wide => F("Michroma-Regular"); public static Font Block => F("BebasNeue-Regular"); public static Font Stencil => F("SairaStencilOne-Regular"); public static Font Fat => F("AbrilFatface-Regular"); public static Font Grid => F("MajorMonoDisplay-Regular"); public static Font Round => F("Righteous-Regular"); public static Font Neon => F("TiltNeon"); public static Font Slab => F("Staatliches-Regular"); /// <summary>Chinese shop signs: only the characters the Warren uses.</summary>
    public static Font Sign => F("NotoSansTC-Signs", "otf"); public static Font Serif => F("CormorantGaramond");
}

/// <summary>A canvas with the handful of drawing verbs the artwork needs.</summary>
public partial class Pen : Control
{
    public Action<Pen>? D; public override void _Draw() => D?.Invoke(this);
    /// <summary>Report lettering that runs off its sign. Set while the art sheets are printed.</summary>
    public static bool Audit;
    public float W => Size.X; public float H => Size.Y;
    public static float Len(Font f, string s, int size, float track = 0) => f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X + track * Math.Max(0, s.Length - 1);
    /// <summary>Text with its baseline at y. align: -1 left, 0 centred, 1 right of x.</summary>
    public float T(Font f, string s, float x, float y, int size, Color c, int align = -1, float track = 0)
    {
        s = Binds.Fill(s); float w = Len(f, s, size, track); if (Audit) { float l = align < 0 ? x : align == 0 ? x - w / 2 : x - w; if (l < -1 || l + w > W + 1) GD.Print($"OVERFLOW {W:0}x{H:0} by {Mathf.Max(-l, l + w - W):0}px: {s}"); } if (align == 0) x -= w / 2; if (align > 0) x -= w; if (track == 0) DrawString(f, new(x, y), s, HorizontalAlignment.Left, -1, size, c); else { float q = x; foreach (var ch in s) { var t = ch.ToString(); DrawString(f, new(q, y), t, HorizontalAlignment.Left, -1, size, c); q += f.GetStringSize(t, HorizontalAlignment.Left, -1, size).X + track; } } return w;
    }
    /// <summary>Largest size up to max at which the text fits in w.</summary>
    public static int Fit(Font f, string s, float w, int max, float track = 0) { float l = Len(f, s, 100, 0); return (int)Math.Min(max, (w - track * Math.Max(0, s.Length - 1)) / Math.Max(1, l) * 100); }
    public void R(float x, float y, float w, float h, Color c) => DrawRect(new(x, y, w, h), c); public void Box(float x, float y, float w, float h, Color c, float t = 2) => DrawRect(new(x + t / 2, y + t / 2, w - t, h - t), c, false, t);
    public void P(Color c, params float[] xy) { var p = new Vector2[xy.Length / 2]; for (int i = 0; i < p.Length; i++) p[i] = new(xy[i * 2], xy[i * 2 + 1]); DrawColoredPolygon(p, c); }
    public void Ln(float x0, float y0, float x1, float y1, Color c, float t = 2) => DrawLine(new(x0, y0), new(x1, y1), c, t, true);
    public void O(float x, float y, float r, Color c) => DrawCircle(new(x, y), r, c, true, -1, true); public void Ring(float x, float y, float r, Color c, float t = 2, float a0 = 0, float a1 = Mathf.Tau) => DrawArc(new(x, y), r, a0, a1, 64, c, t, true);
    public void Ic(string n, float x, float y, float s, Color c) => DrawTextureRect(Art.Glyph(n), new(x, y, s, s), false, c);
    public void Tex(Texture2D t, float x, float y, float w, float h, Color? c = null) => DrawTextureRect(t, new(x, y, w, h), false, c ?? Colors.White);
    /// <summary>Diagonal warning stripes clipped to a rectangle.</summary>
    public void Stripes(float x, float y, float w, float h, Color a, Color b, float step = 24)
    {
        R(x, y, w, h, b); var box = new[] { new Vector2(x, y), new(x + w, y), new(x + w, y + h), new(x, y + h) };
        for (float q = x - h; q < x + w; q += step * 2) foreach (var r in Geometry2D.IntersectPolygons(new[] { new Vector2(q, y + h), new(q + step, y + h), new(q + step + h, y), new(q + h, y) }, box)) if (r.Length > 2) DrawColoredPolygon(r, a);
    }
    /// <summary>Simple word wrap; returns the y after the last line.</summary>
    public float Wrap(Font f, string s, float x, float y, float w, int size, Color c, float lead = 1.12f, int max = 99) { s = Binds.Fill(s); var l = ""; int n = 0; foreach (var para in s.Split('\n')) { foreach (var t in para.Split(' ')) { var k = l == "" ? t : l + " " + t; if (Len(f, k, size) > w && l != "") { if (++n > max) return y; T(f, l, x, y, size, c); y += size * lead; l = t; } else l = k; } if (++n > max) return y; T(f, l, x, y, size, c); y += size * lead; l = ""; } return y; }
}

/// <summary>Artwork drawn once into textures, and displays redrawn live.</summary>
public partial class Art : Node
{
    public static Art I = null!; static readonly Dictionary<string, Texture2D> Tex_ = new(), Glyphs = new(); readonly Queue<Action> _work = new();
    public override void _Ready() => I = this;
    public override void _Process(double d) { for (int i = 0; i < 6 && _work.Count > 0; i++) _work.Dequeue()(); }
    public static bool Busy => I._work.Count > 0;

    /// <summary>Draw something once. The texture is returned at once and filled a frame or two later.</summary>
    public static Texture2D Bake(string key, int w, int h, Action<Pen> draw) { if (Tex_.TryGetValue(key, out var t)) return t; var it = ImageTexture.CreateFromImage(Image.CreateEmpty(w, h, true, Image.Format.Rgba8)); Tex_[key] = it; I._work.Enqueue(() => I.Render(it, w, h, vp => { var p = new Pen { D = draw, Size = new(w, h) }; vp.AddChild(p); }, true)); return it; }
    /// <summary>Drops a picture nobody will ask for again. Whatever still shows it keeps it.</summary>
    public static void Forget(string key) => Tex_.Remove(key);
    public static Texture2D Bake3D(string key, int s, Func<Node3D> model) { if (Tex_.TryGetValue(key, out var t)) return t; var it = ImageTexture.CreateFromImage(Image.CreateEmpty(s, s, true, Image.Format.Rgba8)); Tex_[key] = it; I._work.Enqueue(() => I.Render(it, s, s, vp => ItemArt.Studio(vp, model()), false)); return it; }
    async void Render(ImageTexture it, int w, int h, Action<SubViewport> fill, bool flat)
    {
        var vp = new SubViewport { Size = new(w, h), TransparentBg = true, Disable3D = flat, OwnWorld3D = !flat, RenderTargetUpdateMode = SubViewport.UpdateMode.Always, Msaa2D = Viewport.Msaa.Msaa4X, Msaa3D = Viewport.Msaa.Msaa8X }; AddChild(vp); fill(vp);
        for (int i = 0; i < 3; i++) await ToSignal(RenderingServer.Singleton, RenderingServerInstance.SignalName.FramePostDraw); var img = vp.GetTexture().GetImage(); if (img != null && !img.IsEmpty()) { img.Convert(Image.Format.Rgba8); img.FixAlphaEdges(); img.GenerateMipmaps(); it.SetImage(img); } vp.QueueFree();
    }
    public static ShaderMaterial Mat(Texture2D t, float wear = 0.4f, float glow = 0, float seed = 0, float flicker = 0) { var m = new ShaderMaterial { Shader = Mats.Sh("sign") }; m.SetShaderParameter(Sn.Of("tex"), t); m.SetShaderParameter(Sn.Of("wear"), wear); m.SetShaderParameter(Sn.Of("glow"), glow); m.SetShaderParameter(Sn.Of("seed"), seed); m.SetShaderParameter(Sn.Of("flicker"), flicker); return m; }
    /// <summary>Put a flat graphic in the world, facing along +Z turned by yaw.</summary>
    public static MeshInstance3D Put(Node3D p, Texture2D t, Vector3 at, float yaw, float w, float h, float wear = 0.4f, float glow = 0, float flicker = 0) { var m = new MeshInstance3D { Mesh = new QuadMesh { Size = new(w, h) }, Position = at, Rotation = new(0, yaw, 0), MaterialOverride = Mat(t, wear, glow, (at.X * 7 + at.Z * 3) % 50, flicker), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; p.AddChild(m); return m; }

    // ------------------------------------------------------------------ pictograms, one 24-unit grid, one stroke weight
    static readonly Dictionary<string, string> Svg = new()
    {
        ["helm"] = "<circle cx='12' cy='12' r='7'/><circle cx='12' cy='12' r='2.2'/><path d='M12 2v8M12 14v8M2 12h8M14 12h8'/>", ["bed"] = "<path d='M2.5 5v14M2.5 15h19v4M21.5 15v-3.5a2.5 2.5 0 0 0-2.5-2.5h-8v6'/><circle cx='6.7' cy='11' r='1.9'/>", ["air"] = "<path d='M3 8h10.5a2.7 2.7 0 1 0-2.7-2.7M3 12h15.5a2.7 2.7 0 1 1-2.7 2.7M3 16h7.5a2.5 2.5 0 1 1-2.5 2.5'/>", ["lock"] = "<rect x='3' y='3' width='18' height='18' rx='3'/><path d='M12 3v18M9 9l-3 3 3 3M15 9l3 3-3 3'/>", ["wrench"] = "<path d='M20.5 6.2a5 5 0 0 1-6.6 6.2l-7.6 7.7a1.9 1.9 0 0 1-2.7-2.7l7.7-7.6a5 5 0 0 1 6.3-6.6l-3 3 .4 2.6 2.5.4z'/>", ["bolt"] = "<path d='M13.5 2 5 13.5h6L10.5 22 19 10.5h-6z'/>", ["crate"] = "<rect x='3' y='3' width='18' height='18'/><path d='M3 8h18M3 16h18M8 8v8M16 8v8'/>", ["walk"] = "<circle cx='12.6' cy='4' r='1.8'/><path d='M12.5 8l-1.4 6 3.4 3 .9 4.5M11.1 14 8 21.5M12.5 8 8.5 10v3.4M12.5 8l2.8 3.4 3 .8'/>",
        ["market"] = "<path d='M4 20V10M9.3 20V5M14.6 20v-8M20 20V7M2.5 20h19'/>", ["board"] = "<rect x='4.5' y='4' width='15' height='17'/><path d='M9 4V2.4h6V4M8 10h8M8 14h8M8 18h4'/>", ["ship"] = "<path d='M12 2c2.6 2.6 3.6 6 3.6 9.5V17H8.4v-5.500C8.400 8 9.400 4.600 12 2zM8.400 12 4 16.500V20l4.400-2M15.600 12l4.400 4.500V20l-4.400-2M10.500 20h3'/>", ["med"] = "<path d='M9 3h6v6h6v6h-6v6H9v-6H3V9h6z'/>", ["coin"] = "<circle cx='12' cy='12' r='9'/><path d='M15.500 8.500a4.700 4.700 0 1 0 0 7M12 5.500v13'/>", ["glass"] = "<path d='M4 4h16l-8 9zM12 13v7M7.500 20.500h9M7 7.500h10'/>", ["right"] = "<path d='M3 12h17M13 5l7 7-7 7'/>", ["left"] = "<path d='M21 12H4M11 5l-7 7 7 7'/>", ["up"] = "<path d='M12 21V4M5 11l7-7 7 7'/>", ["warn"] = "<path d='M12 3 22 20.500H2zM12 9.500v5.500M12 17.200v.800'/>", ["eye"] = "<path d='M2 12c3-5 6.300-7 10-7s7 2 10 7c-3 5-6.300 7-10 7s-7-2-10-7z'/><circle cx='12' cy='12' r='3'/>", ["fire"] = "<path d='M12 2.500c1 4 6 6 6 11.500a6 6 0 0 1-12 0c0-2.600 1.400-4 2.400-5.500.6 1.500 1.200 2.200 2.100 2.600C10.200 8 10.600 5 12 2.500z'/>", ["drop"] = "<path d='M12 2.500c3.500 4.500 6 7.800 6 11.500a6 6 0 0 1-12 0c0-3.700 2.500-7 6-11.500z'/>", ["leaf"] = "<path d='M4 20C4 9 10 4 20 4c0 10-5 16-13 14M4 20c2-5 5-8 10-10'/>", ["gear"] = "<circle cx='12' cy='12' r='3'/><circle cx='12' cy='12' r='6.500'/><path d='M12 2.500v3M12 18.500v3M2.500 12h3M18.500 12h3M5.300 5.300l2.100 2.100M16.600 16.600l2.100 2.100M18.700 5.300l-2.100 2.100M7.400 16.600l-2.100 2.100'/>", ["swap"] = "<path d='M3 8.500h16M14 3.500l5 5-5 5M21 15.500H5M10 10.500l-5 5 5 5'/>", ["suit"] = "<circle cx='12' cy='8' r='5.500'/><path d='M8 8.500a4 2.600 0 0 1 8 0 4 2.600 0 0 1-8 0zM6 12.500 3.500 21h17L18 12.500'/>", ["radio"] = "<path d='M12 11v10M8 21h8M8.500 7.500a5 5 0 0 1 7 0M5.500 4.700a9.200 9.200 0 0 1 13 0'/><circle cx='12' cy='10.500' r='1.200'/>", ["rock"] = "<path d='M7 4.500 15 3l6 6.500-2 8.500-8.500 3L3 15.500 3.500 9zM7 4.500l3.500 6L21 9.500M10.500 10.500l-.5 10.500'/>", ["wreck"] = "<path d='M3 15 9 4l3.500 4-2 4 5 1-2 5.500L3 15zM17 6l4 2-2 4M17 17l3 3'/>", ["planet"] = "<circle cx='12' cy='12' r='6'/><path d='M6.500 14.500C3 16.700 1.500 18.500 2.300 19.500c1.200 1.500 6.700-1 12.200-5.300S23.400 5.500 22.200 4c-.8-1-3.200-.4-6.200 1.300'/>", ["pin"] = "<path d='M12 21.500c4-5 6.500-8.300 6.500-12a6.500 6.500 0 0 0-13 0c0 3.700 2.500 7 6.500 12z'/><circle cx='12' cy='9.500' r='2.300'/>", ["station"] = "<circle cx='12' cy='12' r='8.500'/><circle cx='12' cy='12' r='2.500'/><path d='M12 3.500v6M12 14.500v6M3.500 12h6M14.500 12h6'/>", ["dock"] = "<path d='M3 5h18M12 8v9M7 12.500l5 5 5-5M3 21h18'/>", ["star"] = "<path d='m12 2.500 2.900 6.200 6.800.8-5 4.600 1.300 6.700L12 17.500l-6 3.300 1.300-6.700-5-4.600 6.800-.8z'/>", ["hand"] = "<circle cx='12' cy='12' r='9.500'/><path d='M5.300 5.300l13.400 13.400M9 16v-5M11.500 11V6.500M14 11V7.500M16 12.500V9'/>",
    };
    public static Texture2D Glyph(string n) { if (Glyphs.TryGetValue(n, out var t)) return t; var img = new Image(); img.LoadSvgFromString($"<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 24 24' width='24' height='24' fill='none' stroke='#fff' stroke-width='2' stroke-linecap='square' stroke-linejoin='miter'>{Svg[n]}</svg>", 8); img.GenerateMipmaps(); return Glyphs[n] = ImageTexture.CreateFromImage(img); }

    // ------------------------------------------------------------------ companies and governments
    public record Brand(string Name, string Short, string Line, string Bg, string Fg, string Accent, Func<Font> Face, int Track = 0);
    public static readonly Brand[] Brands =
    {
        new("Orecore Extraction", "ORECORE", "We were here first.", "1d1a17", "f08a24", "f3e9d8", () => Type.Block, 4), new("Halden Metals", "HALDEN", "Weight you can trust.", "2b3338", "d9dfe2", "c2452d", () => Type.Slab, 6), new("Tessaract Shipworks", "tessaract", "The fourth side is you.", "b5281e", "fff4e6", "1a1413", () => Type.Wide), new("Kessler-Vance Arms", "KESSLER-VANCE", "Peace, at a distance.", "22261c", "d8c9a0", "a33a22", () => Type.Stencil, 2), new("Saint Clair Biomedical", "Saint Clair", "Your recovery is our asset.", "eef1ea", "0f5a52", "0f5a52", () => Type.Serif),
        new("Lattice Systems", "lattice", "feature complete.", "0b1b2a", "7fe3ff", "ffffff", () => Type.Grid), new("Ansel Freight", "ANSEL", "It gets there.", "f2c230", "14181c", "14181c", () => Type.Bold, 3), new("Gatewright Consortium", "GATEWRIGHT", "All ways are ours.", "2a2145", "e6dcff", "b59cff", () => Type.Bold, 14), new("Pell & Okafor Credit", "Pell & Okafor", "Everyone qualifies.", "123a2c", "f0e2b8", "d2a849", () => Type.Fat), new("Sunfall Power", "Sunfall", "Burning since before you.", "f4e3c1", "c8391b", "f08a24", () => Type.Round, 1),
    };
    public static readonly Brand[] Powers = { new("Concord Authority", "CONCORD AUTHORITY", "Your presence is logged.", "e8e6df", "16253d", "c2452d", () => Type.Bold, 6), new("Halcyon Charter", "HALCYON CHARTER", "By consent of the contracted.", "123b4a", "f0e7d2", "e9a23b", () => Type.Bold, 6), new("Hollow Republics", "HOLLOW REPUBLICS", "Nobody above us.", "33201c", "f2d9b8", "e0562f", () => Type.Bold, 6), new("Vanguard Protectorate", "VANGUARD PROTECTORATE", "Order keeps the lights on.", "1b1c1f", "e4e4e4", "b3261e", () => Type.Bold, 6) };
    /// <summary>The cartographers' guild, whose desks post survey work to the wild (sim/GuildJobs.cs).</summary>
    public static readonly Brand Guild = new(World.GuildName, "CARTOGRAPHERS' GUILD", "First into the dark.", "101820", "e9e1cf", "a79bff", () => Type.Slab, 3);
    public static Brand Of(string n) => n == Guild.Name ? Guild : Brands.Concat(Powers).FirstOrDefault(b => b.Name == n) ?? Brands[0];

    /// <summary>The company mark alone, in a square of side s.</summary>
    public static void Mark(Pen p, Brand b, float x, float y, float s, Color c, Color a)
    {
        float cx = x + s / 2, cy = y + s / 2, u = s / 24; void L(float x0, float y0, float x1, float y1, float t, Color? k = null) => p.Ln(x + x0 * u, y + y0 * u, x + x1 * u, y + y1 * u, k ?? c, t * u); void Pl(Color k, params float[] q) { var r = new float[q.Length]; for (int i = 0; i < q.Length; i++) r[i] = (i % 2 == 0 ? x : y) + q[i] * u; p.P(k, r); }
        switch (b.Name)
        {
            case "Orecore Extraction": Pl(c, 12, 1, 22, 6.5f, 22, 17.5f, 12, 23, 2, 17.5f, 2, 6.5f); Pl(a, 12, 5, 18, 8.5f, 12, 12, 6, 8.5f); Pl(new Color(b.Bg), 6, 11, 12, 14.5f, 18, 11, 18, 13.5f, 12, 17, 6, 13.5f); break;
            case "Halden Metals": Pl(c, 2, 4, 7, 4, 7, 20, 2, 20); Pl(c, 17, 4, 22, 4, 22, 20, 17, 20); Pl(a, 7, 13, 17, 7, 17, 11.5f, 7, 17.5f); break;
            case "Tessaract Shipworks": p.Box(x + 1.5f * u, y + 6.5f * u, 16 * u, 16 * u, c, 1.8f * u); p.Box(x + 6.5f * u, y + 1.5f * u, 16 * u, 16 * u, c, 1.8f * u); L(2.4f, 7.4f, 7.4f, 2.4f, 1.8f); L(16.6f, 7.4f, 21.6f, 2.4f, 1.8f); L(2.4f, 21.6f, 7.4f, 16.6f, 1.8f); L(16.6f, 21.6f, 21.6f, 16.6f, 1.8f); break;
            case "Kessler-Vance Arms": p.Ring(cx, cy, 9 * u, c, 2 * u); foreach (var (dx, dy) in new[] { (0, -1), (0, 1), (-1, 0), (1, 0) }) L(12 + dx * 6, 12 + dy * 6, 12 + dx * 11.5f, 12 + dy * 11.5f, 2.4f, a); Pl(c, 12, 8, 15, 12, 12, 16, 9, 12); break;
            case "Saint Clair Biomedical": p.Ring(cx, cy, 10.5f * u, c, 1.2f * u); p.Ring(cx, cy, 8.6f * u, c, 0.5f * u); p.R(x + 10.6f * u, y + 5.5f * u, 2.8f * u, 13 * u, c); p.R(x + 5.5f * u, y + 9 * u, 13 * u, 2.8f * u, c); break;
            case "Lattice Systems": for (int i = 0; i < 4; i++) for (int j = 0; j < 4; j++) { bool on = i == j || i + j == 3 || i == 0; p.O(x + (3 + i * 6) * u, y + (3 + j * 6) * u, (on ? 2.1f : 1.1f) * u, on ? c : new Color(c, 0.55f)); if (i < 3 && j < 3 && i == j) L(3 + i * 6, 3 + j * 6, 9 + i * 6, 9 + j * 6, 1); } break;
            case "Ansel Freight": for (int i = 0; i < 3; i++) Pl(i == 2 ? a : c, 1 + i * 7, 3, 6 + i * 7, 3, 12 + i * 5.4f, 12, 6 + i * 7, 21, 1 + i * 7, 21, 7 + i * 5.4f, 12); break;
            case "Gatewright Consortium": p.Ring(cx, cy, 10 * u, c, 2.2f * u, -1.2f, 4.34f); p.Ring(cx, cy, 5.5f * u, a, 1.4f * u, 1.94f, 7.48f); p.O(cx, cy, 1.8f * u, c); break;
            case "Pell & Okafor Credit": p.O(cx, cy, 11 * u, a); p.Ring(cx, cy, 9.6f * u, new Color(b.Bg), 0.7f * u); p.T(Type.Fat, "&", cx, cy + 5.6f * u, (int)(16 * u), new Color(b.Bg), 0); break;
            case "Sunfall Power": for (int i = 0; i < 7; i++) { float an = Mathf.Pi + Mathf.Pi * i / 6; L(12 + Mathf.Cos(an) * 8, 15 + Mathf.Sin(an) * 8, 12 + Mathf.Cos(an) * 12, 15 + Mathf.Sin(an) * 12, 1.8f, a); } p.DrawArc(new(cx, y + 15 * u), 3.2f * u, Mathf.Pi, Mathf.Tau, 40, c, 6.4f * u, true); L(1, 17.500f, 23, 17.500f, 1.5f); L(5, 20.500f, 19, 20.500f, 1.5f); break;
            case "Concord Authority": p.Ring(cx, cy, 10.5f * u, c, 1.6f * u); for (int i = 0; i < 8; i++) { var d = Vector2.FromAngle(i * Mathf.Pi / 4); p.Ln(cx + d.X * 4 * u, cy + d.Y * 4 * u, cx + d.X * 9 * u, cy + d.Y * 9 * u, c, (i % 2 == 0 ? 2.2f : 1) * u); } p.O(cx, cy, 2.6f * u, a); break;
            case "Halcyon Charter": Pl(c, 1, 8, 11, 13, 12, 22, 8, 16); Pl(c, 23, 3, 12.5f, 11, 12, 22, 16, 14.5f); Pl(a, 12, 6, 14, 10, 12, 12, 10, 10); break;
            case "Hollow Republics": for (int i = 0; i < 5; i++) p.Ring(cx, cy, 9 * u, i == 0 ? a : c, 3 * u, i * Mathf.Tau / 5 + 0.15f, (i + 1) * Mathf.Tau / 5 - 0.15f); break;
            case World.GuildName: p.Ring(cx, cy, 10 * u, c, 1.4f * u); Pl(a, 12, 1, 14, 10, 23, 12, 14, 14, 12, 23, 10, 14, 1, 12, 10, 10); break;   /* a compass rose */
            default: Pl(c, 2, 2, 22, 2, 22, 13, 12, 23, 2, 13); Pl(new Color(b.Bg), 5, 5, 11, 5, 11, 18, 5, 12); Pl(a, 13, 5, 19, 5, 19, 12, 13, 18); break;
        }
    }
    /// <summary>Mark and name side by side, filling a given height.</summary>
    public static void Lockup(Pen p, Brand b, float x, float y, float w, float h, bool line = false) { var fg = new Color(b.Fg); var ac = new Color(b.Accent); float m = h * (line ? 0.86f : 0.8f); Mark(p, b, x, y + (h - m) / 2, m, fg, ac); float tx = x + m + h * 0.28f; var f = b.Face(); int s = Pen.Fit(f, b.Short, w - (tx - x), (int)(h * (line ? 0.62f : 0.8f)), b.Track); p.T(f, b.Short, tx, y + h * (line ? 0.5f : 0.5f) + s * (line ? 0.2f : 0.34f), s, fg, -1, b.Track); if (line) p.T(Type.Text, b.Line, tx + 2, y + h * 0.93f, (int)(h * 0.2f), new Color(fg, 0.85f)); }
    public static Texture2D Logo(string name, int h = 128, float ratio = 4.2f, bool line = false, bool plate = true) { var b = Of(name); int w = (int)(h * ratio); return Bake($"logo{name}{h}{ratio}{line}{plate}", w, h, p => { if (plate) p.R(0, 0, w, h, new(b.Bg)); float m = h * 0.14f; Lockup(p, b, m, m, w - 2 * m, h - 2 * m, line); }); }

    // ------------------------------------------------------------------ ship and station signs
    static readonly Color Ivory = new("e9e1cf"), Coal = new("15171a");
    public static readonly (string icon, string col)[] Rooms = { ("helm", "3f8fd0"), ("bed", "c98a2b"), ("walk", "8b9094"), ("air", "3d9a62"), ("lock", "c8391b"), ("wrench", "7d5bb0"), ("bolt", "d0a52c"), ("crate", "a8623a") };
    /// <summary>Compartment plate: coloured icon block, deck code, name.</summary>
    public static Texture2D RoomSign(int i, string name, string hull = "Kestrel") => Bake("room" + i + hull, 768, 224, p => { var (ic, col) = Rooms[i]; p.R(0, 0, 768, 224, Ivory); p.R(0, 0, 224, 224, new(col)); p.Ic(ic, 40, 40, 144, Ivory); p.T(Type.Bold, $"A{i + 1:00}", 252, 78, 64, new(col), -1, 2); p.R(252, 94, 488, 5, Coal); var t = name.ToUpper(); int s = Pen.Fit(Type.Bold, t, 490, 108, 2); p.T(Type.Bold, t, 250, 194, s, Coal, -1, 2); p.T(Type.Text, $"TSW {hull.ToUpper()}  DECK A", 744, 74, 30, new Color(Coal, 0.7f), 1, 2); });
    /// <summary>Engraved equipment label.</summary>
    /// <summary>Lettering sprayed straight onto a surface.</summary>
    public static Texture2D Stencil(string t, bool big) => Bake($"stencil{t}{big}", 512, 128, p => { t = t.ToUpper(); int s = Pen.Fit(Type.Bold, t, 500, 116, 3); p.T(Type.Bold, t, 256, 64 + s * 0.36f, s, new("d8d2c0"), 0, 3); });
    public static Texture2D Plate(string t, string bg = "15171a", string fg = "e9e1cf", string? icon = null, int w = 384, int h = 72) => Bake($"plate{t}{bg}{fg}{icon}{w}", w, h, p => { p.R(0, 0, w, h, new(bg)); p.Box(4, 4, w - 8, h - 8, new Color(new Color(fg), 0.5f), 2); float x = 16; if (icon != null) { p.Ic(icon, 12, h * 0.16f, h * 0.68f, new(fg)); x = h * 0.95f; } int s = Pen.Fit(Type.Bold, t.ToUpper(), w - x - 14, (int)(h * 0.74f), 2); p.T(Type.Bold, t.ToUpper(), icon == null ? w / 2f : x, h / 2f + s * 0.35f, s, new(fg), icon == null ? 0 : -1, 2); });
    /// <summary>Hazard placard with a striped border.</summary>
    public static Texture2D Caution(string head, string body, string icon) => Bake("caution" + head, 640, 360, p => { p.Stripes(0, 0, 640, 360, Coal, new("e2a51d"), 30); p.R(26, 26, 588, 308, new("e2a51d")); p.Ic(icon, 50, 84, 180, Coal); p.T(Type.Bold, head, 262, 130, Pen.Fit(Type.Bold, head, 330, 92, 2), Coal, -1, 2); p.Wrap(Type.Text, body, 264, 184, 330, 40, Coal); });
    /// <summary>Overhead wayfinding: pictogram, words, arrow.</summary>
    public static Texture2D Way(string tint, params (string icon, string text, string arrow)[] rows) => Bake("way" + tint + string.Join("", rows.Select(r => r.text + r.arrow)), 1024, 160 * rows.Length, p => { p.R(0, 0, 1024, p.H, new("0e1216")); p.R(0, 0, 14, p.H, new(tint)); for (int i = 0; i < rows.Length; i++) { float y = i * 160; var (ic, t, ar) = rows[i]; p.R(44, y + 26, 108, 108, new(tint)); p.Ic(ic, 58, y + 40, 80, Coal); p.T(Type.Bold, t, 186, y + 112, Pen.Fit(Type.Bold, t, ar == "" ? 800 : 660, 92, 3), Colors.White, -1, 3); if (ar != "") p.Ic(ar, 880, y + 34, 94, new(tint)); if (i > 0) p.R(44, y, 940, 3, new Color(1, 1, 1, 0.15f)); } });
    /// <summary>Lit shop fascia.</summary>
    public static Texture2D Fascia(string key, string icon, string title, string sub, string bg, string fg) => Bake("fascia" + key, 1400, 220, p => { p.R(0, 0, 1400, 220, new(bg)); p.R(0, 0, 220, 220, new(fg)); p.Ic(icon, 40, 40, 140, new(bg)); int s = Pen.Fit(Type.Bold, title, 1120, 150, 10); p.T(Type.Bold, title, 262, 142, s, new(fg), -1, 10); p.T(Type.Text, sub, 266, 194, 42, new Color(new Color(fg), 0.8f), -1, 3); });
    public static readonly Dictionary<string, (string icon, string tint)> Stations = new() { ["Trade hub"] = ("swap", "8fd0ff"), ["Refinery"] = ("drop", "ff9a4a"), ["Agri-ring"] = ("leaf", "9fe07a"), ["Foundry"] = ("gear", "ffcb70"), ["Habitat"] = ("bed", "ff6a9a"), ["Outpost"] = ("pin", "d8b48a"), ["City"] = ("planet", "7fe0d8") };
    /// <summary>The station's own identity: emblem, name, operator line.</summary>
    public static Texture2D StationId(SiteDef s, bool dark = false) => Bake("sid" + s.Name + dark, 1800, 420, p => { var (ic, col) = Stations[s.Type]; var c = dark ? Coal : Ivory; var t = new Color(col); p.O(210, 210, 190, t); p.Ring(210, 210, 160, Coal, 8); p.Ic(ic, 110, 110, 200, Coal); var w = s.Name.ToUpper().Split(' '); int a = Pen.Fit(Type.Block, w[0], 1320, 250, 12); p.T(Type.Block, w[0], 446, 40 + a * 0.76f, a, c, -1, 12); p.R(450, 262, 1320, 8, t); p.T(Type.Bold, w[^1], 448, 388, 120, t, -1, 22); p.T(Type.Text, s.Type.ToUpper(), 1768, 382, 64, new Color(c, 0.8f), 1, 6); });
    /// <summary>A number painted several metres tall on the bay wall.</summary>
    public static Texture2D Bay(string n, string tint) => Bake("bay" + n + tint, 1400, 900, p => { var c = new Color(tint); p.R(0, 0, 60, 900, c); p.T(Type.Bold, "BAY", 110, 190, 190, Ivory, -1, 16); p.T(Type.Block, n, 90, 860, 830, c); p.Ic("dock", 900, 420, 420, new Color(Ivory, 0.9f)); p.T(Type.Bold, "KEEP CLEAR", 904, 130, 92, Ivory, -1, 3); p.T(Type.Text, "MOVING LIFT", 904, 206, Pen.Fit(Type.Text, "MOVING LIFT", 400, 76, 3), Ivory, -1, 3); });

    // ------------------------------------------------------------------ posters: one idea, one typeface, one joke each
    public static Texture2D Poster(int i) => Bake("poster" + i, 600, 900, p =>
    {
        void Foot(Brand b) { p.R(0, 780, 600, 120, new(b.Bg)); Lockup(p, b, 40, 806, 520, 68); }
        switch (i)
        {
            case 0: { var b = Of("Saint Clair Biomedical"); p.R(0, 0, 600, 900, new("eef1ea")); p.O(300, 330, 230, new("cfe3dc")); p.R(255, 150, 90, 360, new("0f5a52")); p.R(120, 285, 360, 90, new("0f5a52")); p.Ring(300, 330, 250, new("0f5a52"), 3); p.T(Type.Serif, "You are", 40, 650, 92, new("0f5a52")); p.T(Type.Serif, "worth saving.", 40, 730, 92, new("0f5a52")); p.T(Type.Text, "Valuation on request.", 44, 768, 28, new("0f5a52")); Foot(b); break; }
            case 1: { var b = Of("Sunfall Power"); p.R(0, 0, 600, 900, new("f08a24")); for (int k = 0; k < 24; k++) { float a = k * Mathf.Tau / 24; p.P(new("f4c15d"), 300, 470, 300 + Mathf.Cos(a) * 900, 470 + Mathf.Sin(a) * 900, 300 + Mathf.Cos(a + 0.13f) * 900, 470 + Mathf.Sin(a + 0.13f) * 900); } p.O(300, 470, 190, new("c8391b")); p.R(0, 660, 600, 130, new("7b1d12")); p.T(Type.Round, "It's always", 300, 120, 88, new("7b1d12"), 0); p.T(Type.Round, "noon here.", 300, 210, 88, new("7b1d12"), 0); p.T(Type.Text, "REACTOR CORES FROM 36 KW", 300, 740, 40, new("f4e3c1"), 0, 3); Foot(b); break; }
            case 2: { var b = Of("Ansel Freight"); p.R(0, 0, 600, 900, new("f2c230")); for (int k = 0; k < 4; k++) p.P(new("14181c"), 40 + k * 110, 330, 100 + k * 110, 330, 190 + k * 110, 480, 100 + k * 110, 630, 40 + k * 110, 630, 130 + k * 110, 480); p.R(0, 0, 600, 300, new("f2c230")); p.T(Type.Bold, "LATE IS A", 40, 140, 130, new("14181c")); p.T(Type.Bold, "FORM OF THEFT", 40, 255, Pen.Fit(Type.Bold, "FORM OF THEFT", 520, 108), new("14181c")); p.R(0, 650, 600, 130, new("f2c230")); p.T(Type.Text, "Haulers wanted. Own ship, own air.", 42, 720, 42, new("14181c")); Foot(b); break; }
            case 3: { var b = Of("Pell & Okafor Credit"); p.R(0, 0, 600, 900, new("123a2c")); p.Box(24, 24, 552, 740, new("d2a849"), 4); p.Box(36, 36, 528, 716, new("d2a849"), 1.5f); p.T(Type.Fat, "&", 300, 430, 400, new("d2a849"), 0); p.T(Type.Fat, "You, us,", 300, 580, 70, new("f0e2b8"), 0); p.T(Type.Fat, "and forty years.", 300, 655, 62, new("f0e2b8"), 0); p.T(Type.Text, "Ship loans without the questions", 300, 715, 32, new("f0e2b8"), 0); Foot(b); break; }
            case 4: { var b = Of("Concord Authority"); p.R(0, 0, 600, 900, new("16253d")); for (int k = 9; k > 0; k--) p.O(300, 330, k * 30, k % 2 == 0 ? new("16253d") : new Color(new Color("e8e6df"), 0.95f)); p.O(300, 330, 34, new("c2452d")); p.T(Type.Bold, "WE SEE YOU", 300, 690, 116, new("e8e6df"), 0, 4); p.T(Type.Text, "and we are glad you are safe", 300, 745, 40, new("e8e6df"), 0); Foot(b); break; }
            case 5: { var b = Of("Kessler-Vance Arms"); p.R(0, 0, 600, 900, new("a33a22")); p.P(new("22261c"), 0, 780, 0, 520, 600, 180, 600, 780); p.T(Type.Stencil, "GOOD", 36, 150, 150, new("f0e2c0")); p.T(Type.Stencil, "FENCES", 36, 290, 150, new("f0e2c0")); Mark(p, b, 300, 430, 260, new("d8c9a0"), new("a33a22")); p.T(Type.Text, "Boarding deterrents for", 40, 700, 38, new("d8c9a0")); p.T(Type.Text, "the small operator", 40, 742, 38, new("d8c9a0")); Foot(b); break; }
            case 6: { var b = Of("Lattice Systems"); p.R(0, 0, 600, 900, new("0b1b2a")); for (int y = 0; y < 16; y++) for (int x = 0; x < 12; x++) { var h = Rng.Hash((ulong)(x * 31 + y), "latt") % 100; p.O(50 + x * 45.5f, 60 + y * 34, h < 30 ? 13 : 4, h < 12 ? new("ffffff") : new Color(new Color("7fe3ff"), h < 30 ? 1 : 0.5f)); } p.T(Type.Grid, "latticeos 1.3", 40, 680, 52, new("7fe3ff")); p.T(Type.Mono, "now with input.", 42, 735, 32, new("ffffff")); Foot(b); break; }
            default: { p.R(0, 0, 600, 900, new("1a1020")); p.Ring(300, 300, 190, new("ff4f8a"), 10); p.Ic("glass", 190, 190, 220, new("ffd27a")); p.T(Type.Neon, "The Low Tithe", 300, 600, 84, new("ff4f8a"), 0); p.T(Type.Neon, "give a little", 300, 680, 52, new("ffd27a"), 0); p.T(Type.Text, "CONCOURSE, LEFT AT THE SAINT", 300, 800, 36, new("c9b6d8"), 0, 2); break; }
        }
        p.R(0, 0, 600, 8, new Color(0, 0, 0, 0.25f)); p.R(0, 300, 600, 2, new Color(0, 0, 0, 0.12f)); p.R(0, 600, 600, 2, new Color(1, 1, 1, 0.08f));
    });
}

/// <summary>A working display in the world. Draw is called whenever Refresh is.</summary>
public class Live
{
    public Pen Pen = null!; public SubViewport Vp = null!; public ShaderMaterial Mat = null!; public MeshInstance3D Mesh = null!;
    public static Live Make(Node3D p, Transform3D at, float w, float h, int px, int py, Action<Pen> draw, string shader = "screen")
    {
        var l = new Live(); l.Vp = new SubViewport { Size = new(px, py), Disable3D = true, TransparentBg = shader == "glasshud", RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Msaa2D = Viewport.Msaa.Msaa4X }; l.Pen = new Pen { D = draw, Size = new(px, py) }; l.Vp.AddChild(l.Pen); p.AddChild(l.Vp);
        l.Mat = new ShaderMaterial { Shader = Mats.Sh(shader) }; l.Mat.SetShaderParameter(Sn.Of("tex"), l.Vp.GetTexture()); l.Mesh = new MeshInstance3D { Mesh = new QuadMesh { Size = new(w, h) }, Transform = at, MaterialOverride = l.Mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; p.AddChild(l.Mesh); return l;
    }
    public void Refresh() { Pen.QueueRedraw(); Vp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; } public void Power(float f) => Mat.SetShaderParameter(Sn.Of("power"), f);
}
