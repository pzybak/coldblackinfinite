using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A person put together from their look (sim/Styles.cs): a head, hair, beard and hands, and a piece of clothing for each choice, all made on one skeleton (art/figures/parts.py, heads.py), so any go with any.</summary>
public sealed partial class Figure
{
    /// <summary>The colours of the choices, in the order of <see cref="Styles.Names"/>.</summary>
    public static readonly Color[] SkinTones = Hex("f0d3bf e2b799 cf9d79 b57e5a 96613f 754730 573323 3c241b"), HairColours = Hex("14110f 33231a 5b402c 8a6238 b98f55 8c3d22 8f9296 e4e1da 355e78 7a3550"), EyeColours = Hex("4a2f1c 7a5630 6f7a45 5f8a86 5d86ad 8b95a0"),
        Cloths = Hex("59605f 5b4a3a 38506b 8a6f42 4f6146 3c3f45 a9a496"), Straps = Hex("2a2b28 4a4034 6b6a5e 8a5a2a 33414f");
    static Color[] Hex(string s) => s.Split(' ').Select(x => new Color(x)).ToArray();
    static readonly Dictionary<string, Dictionary<string, (Mesh mesh, Skin skin)>> Kits = new(); static readonly Dictionary<string, Material> Shared = new(); static (string skin, Transform3D fit)[]? _heads;
    /// <summary>The meshes in a model file, by name. Read once.</summary>
    static Dictionary<string, (Mesh mesh, Skin skin)> Kit(string file)
    {
        if (Kits.TryGetValue(file, out var k)) return k; k = new(); var n = GD.Load<PackedScene>($"res://models/people/{file}.glb").Instantiate<Node3D>(); foreach (var g in n.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) k[g.Name] = (g.Mesh, g.Skin); n.Free(); return Kits[file] = k;
    }
    static Texture2D Sheet(string n) => GD.Load<Texture2D>("res://textures/people/" + n);
    /// <summary>For each head: which skin it has, and what carries hair and hats made on the first head to it. The file's axes are Blender's, z up.</summary>
    static (string skin, Transform3D fit)[] Heads()
    {
        if (_heads != null) return _heads; var d = Json.ParseString(Godot.FileAccess.GetFileAsString("res://models/people/heads.json")).AsGodotDictionary(); var l = new List<(string, Transform3D)>();
        foreach (var h in d["heads"].AsGodotArray()) { var g = h.AsGodotDictionary(); var m = g["fit"].AsGodotArray().Select(r => r.AsFloat64Array().Select(x => (float)x).ToArray()).ToArray(); var toZ = new Basis(new(1, 0, 0), new(0, 0, -1), new(0, 1, 0)).Transposed(); var b = new Basis(new(m[0][0], m[1][0], m[2][0]), new(m[0][1], m[1][1], m[2][1]), new(m[0][2], m[1][2], m[2][2])); var up = new Transform3D(toZ, Vector3.Zero); l.Add((g["skin"].AsString(), up.AffineInverse() * new Transform3D(b, new(m[0][3], m[1][3], m[2][3])) * up)); }
        return _heads = l.ToArray();
    }
    /// <summary>How much bigger or smaller than usual they are.</summary>
    public float Size { get; private set; } = 1; public Style? Worn { get; private set; }
    readonly List<MeshInstance3D> _parts = new(); readonly Dictionary<string, Vector3> _girth = new();

    /// <summary>How tall a choice of height makes somebody, against the usual.</summary>
    public static float Tallness(int height) => 1 + (height - 55) / 45f * 0.045f;
    /// <summary>How wide and deep each part of the body is, from the build. Told to the skins, not the skeleton, so it stays with its own bone.</summary>
    void Build(Style s)
    {
        float n = s[Sty.Shape], w = (s[Sty.Weight] - 42) / 58f, m = (s[Sty.Muscle] - 50) / 50f, sh = 1 - 0.085f * n + 0.05f * m + 0.03f * w, arm = 1 - 0.1f * n + 0.11f * m + 0.08f * w, leg = 1 - 0.04f * n + 0.05f * m + 0.1f * w; Size = Tallness(s[Sty.Height]);
        _girth["hips"] = new(1 + 0.01f * n + 0.1f * w, 1, 1 + 0.14f * w); _girth["spine"] = new(1 - 0.06f * n + 0.14f * w, 1, 1 - 0.03f * n + 0.22f * w); _girth["chest"] = new(sh, 1, 1 - 0.04f * n + 0.05f * m + 0.1f * w);
        foreach (var k in new[] { "_l", "_r" }) { _girth["arm" + k] = _girth["fore" + k] = new(arm, 1, arm); _girth["hand" + k] = Vector3.One * (1 - 0.07f * n); _girth["thigh" + k] = new(leg, 1, leg); _girth["shin" + k] = new(1 + (leg - 1) * 0.7f, 1, 1 + (leg - 1) * 0.7f); }
        foreach (var k in new[] { "arm_l", "fore_l", "hand_l", "arm_r", "fore_r", "hand_r" }) { int i = _b[k]; var t = _rest[i]; t.Origin += new Vector3(_rest[_b["arm" + k[^2..]]].Origin.X * (sh - 1), 0, 0); _wide[i] = t; }
        foreach (var (i, t) in _wide) _rest[i] = t; _wide.Clear();
    }
    /// <summary>Whether two looks have the same build. A figure is made for one build; another needs a new figure.</summary>
    public static bool SameBuild(Style a, Style b) => a[Sty.Shape] == b[Sty.Shape] && a[Sty.Height] == b[Sty.Height] && a[Sty.Weight] == b[Sty.Weight] && a[Sty.Muscle] == b[Sty.Muscle];
    readonly Dictionary<int, Transform3D> _wide = new();
    /// <summary>Trousers under a long coat are drawn slimmer, down to the coat's hem, so that they do not come through it.</summary>
    static float Slim(int top, string bone) => top == 6 ? bone.StartsWith("thigh") ? 0.9f : bone == "hips" ? 0.95f : 1 : top is not (4 or 5 or 11) ? 1 : bone.StartsWith("thigh") ? 0.84f : bone == "hips" ? 0.93f : top == 5 && bone.StartsWith("shin") ? 0.84f : 1;
    Skin Fitted(Skin a, Transform3D? fit, int under = -1)
    {
        var s = new Skin(); for (int i = 0; i < a.GetBindCount(); i++) { var n = a.GetBindName(i).ToString(); if (n == "") n = _sk.GetBoneName(a.GetBindBone(i)); var at = a.GetBindPose(i); if (fit is { } f) at *= f; if (_girth.TryGetValue(n, out var g)) at = new Transform3D(Basis.FromScale(g), Vector3.Zero) * at; if (Slim(under, n) is < 1 and var k) at = new Transform3D(Basis.FromScale(new(k, 1, k)), Vector3.Zero) * at; s.AddNamedBind(n, at); }
        return s;
    }
    MeshInstance3D? Put(string file, string mesh, Material mat, Transform3D? fit = null, bool shadow = false)
    {
        if (!Kit(file).TryGetValue(mesh, out var k)) return null; var g = new MeshInstance3D { Name = mesh, Mesh = k.mesh, Skin = Fitted(k.skin, fit, file.StartsWith("wr_legs") ? Worn![Sty.Top] : -1), MaterialOverride = mat, CustomAabb = Room, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off };
        _sk.AddChild(g); g.Skeleton = new NodePath(".."); _parts.Add(g); _near.Add(g); g.Visible = _lod == 0; g.SetMeta("file", file); if (!file.StartsWith("far_")) Twin(g, "mid_" + file, mesh, fit); return g;
    }
    /// <summary>The light piece that stands in for a whole one from a few metres off, if there is one, in the same colours.</summary>
    void Twin(MeshInstance3D of, string file, string mesh, Transform3D? fit)
    {
        if (!Kit(file).TryGetValue(mesh, out var k)) return; var g = new MeshInstance3D { Name = mesh + "_mid", Mesh = k.mesh, Skin = Fitted(k.skin, fit, file.StartsWith("mid_wr_legs") ? Worn![Sty.Top] : -1), MaterialOverride = of.MaterialOverride, CustomAabb = Room, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = _lod == 1 };
        _sk.AddChild(g); g.Skeleton = new NodePath(".."); _light.Add(g); _twin[of] = g;
    }
    /// <summary>Shapes hair or goggles to the head, and goggles to the hair under them (art/figures/fithair.py).</summary>
    void Lies(MeshInstance3D? g) { if (g == null) return; if (_twin.TryGetValue(g, out var t)) Lies(t); foreach (var n in new[] { "on" + Worn![Sty.Head], "hair" + Worn[Sty.Hair] }) if (g.FindBlendShapeByName(n) is >= 0 and var i) g.SetBlendShapeValue(i, 1); }
    /// <summary>Hides or shows the head and hair alone, for a picture of clothes.</summary>
    public void ShowHead(bool on) { foreach (var g in _parts) if (g.GetMeta("file").AsString() is var f && (f.StartsWith("head") || f.StartsWith("hair"))) g.Visible = on; }
    /// <summary>A suit with nobody in it, on its hooks.</summary>
    public void Empty() { foreach (var g in _parts) { _near.Remove(g); if (_twin.Remove(g, out var t)) { _light.Remove(t); t.QueueFree(); } g.QueueFree(); } _parts.Clear(); }
    static ShaderMaterial Sheeted(string shader, params (string, string)[] t) { var m = new ShaderMaterial { Shader = Mats.Sh(shader) }; foreach (var (k, f) in t) m.SetShaderParameter(k, Sheet(f)); return m; }
    void Cloth(string piece, Color main, Color straps, Transform3D? fit = null)
    {
        var f = "wr_" + piece; var m = Sheeted("wear", ("col", f + "_col.jpg"), ("nrm", f + "_nrm.jpg"), ("orm", f + "_orm.jpg"), ("msk", f + "_msk.jpg")); m.SetShaderParameter("weave", Tex("fabric_nrm.jpg")); m.SetShaderParameter(Sn.Of("main"), main); m.SetShaderParameter(Sn.Of("straps"), straps); var g = Put(f, "outfit", m, fit, true); if (piece.StartsWith("hat") || piece.StartsWith("face")) Lies(g); if (piece.StartsWith("boots") && Worn![Sty.Top] == 5 && g != null) { g.Mesh = Shoes(f, g.Mesh); if (_twin.TryGetValue(g, out var t)) t.Mesh = Shoes("mid_" + f, t.Mesh); }
        Put(f, "glass", Glass(2), fit);
    }
    static readonly Dictionary<string, Mesh> Lows = new();
    /// <summary>Boots as they are worn under a robe to the ankles: without the shafts, whose plates would come through it.</summary>
    static Mesh Shoes(string file, Mesh boots)
    {
        if (Lows.TryGetValue(file, out var made)) return made; var a = boots.SurfaceGetArrays(0); var at = a[(int)Mesh.ArrayType.Vertex].AsVector3Array(); var ix = a[(int)Mesh.ArrayType.Index].AsInt32Array(); var left = new List<int>();
        for (int i = 0; i + 2 < ix.Length; i += 3) if (Mathf.Min(at[ix[i]].Y, Mathf.Min(at[ix[i + 1]].Y, at[ix[i + 2]].Y)) < 0.24f) { left.Add(ix[i]); left.Add(ix[i + 1]); left.Add(ix[i + 2]); }
        a[(int)Mesh.ArrayType.Index] = left.ToArray(); var m = new ArrayMesh(); m.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, a); return Lows[file] = m;
    }
    /// <summary>Whether a top leaves room for gear on it: which make of it lies on that top, or none.</summary>
    public static string GearOn(int top) => top switch { 0 or 10 => "a", 1 => "b", 4 or 5 or 6 or 11 => "c", _ => "" };
    /// <summary>Puts a look on: in a suit only the head shows. Does nothing if it is on already.</summary>
    public void Wear(Style s)
    {
        bool suit = _suit;
        if (Worn != null && Worn.Same(s)) return; foreach (var g in _parts) { _near.Remove(g); if (_twin.Remove(g, out var t)) { _light.Remove(t); t.QueueFree(); } g.QueueFree(); } _parts.Clear(); Worn = s.Copy();
        var (kind, fit) = Heads()[s[Sty.Head]]; float age = s[Sty.Age] / 100f, fat = Mathf.Clamp((s[Sty.Weight] - 42) / 58f, -0.6f, 1), grey = s[Sty.Grey] / 100f; var hair = HairColours[s[Sty.HairColour]]; var tone = SkinTones[s[Sty.Skin]]; int hat = suit ? 0 : s[Sty.Hat], style = s[Sty.Hair]; bool bare = hat >= 3 || suit && style is 1 or 3 or 4;
        var hf = "head" + s[Sty.Head]; void Shape(MeshInstance3D? g) { if (g == null) return; if (_twin.TryGetValue(g, out var t)) Shape(t); for (int i = 0; i < g.GetBlendShapeCount(); i++) g.SetBlendShapeValue(i, g.Mesh is ArrayMesh a ? a.GetBlendShapeName(i).ToString() switch { "old" => age, "fat" => fat, "short" => s[Sty.Beard] == 2 ? 1 : 0, "full" => s[Sty.Beard] == 3 ? 1 : 0, _ => 0 } : 0); }
        int beard0 = s[Sty.Beard]; var sk = Sheeted("skin", ("young", $"skin_{kind}_young.jpg"), ("grown", $"skin_{kind}_middleage.jpg"), ("aged", $"skin_{kind}_old.jpg")); void Set(ShaderMaterial m, string k, Variant v) => m.SetShaderParameter(Sn.Of(k), v); var dull = hair.Lerp(new Color(hair.Luminance, hair.Luminance, hair.Luminance), 0.3f).Lerp(new Color("adadaf"), grey * 0.9f); Set(sk, "tone", tone); Set(sk, "hair", beard0 == 1 && dull.Luminance > tone.Luminance * 0.55f ? dull * (tone.Luminance * 0.55f / dull.Luminance) : dull);   /* stubble is never paler than the skin it is on */ Set(sk, "age", age); int beard = beard0; Set(sk, "stubble", beard == 0 ? 0f : beard == 1 ? 0.8f : 1.1f); Set(sk, "scalp", style == 6 ? 0f : bare ? suit ? 0.8f : 0.3f : style is 2 or 5 ? 0.45f : 0.3f);
        Set(sk, "tuck", hat >= 3 && !suit ? 0.01f : style < 6 && !bare ? 0.003f : 0f); Shape(Put(hf, "skin", sk)); var eye = $"eyes{s[Sty.Eyes]}"; if (!Shared.TryGetValue(eye, out var em)) Shared[eye] = em = new StandardMaterial3D { AlbedoTexture = Sheet(eye + ".png"), AlbedoColor = new Color(0.72f, 0.71f, 0.7f), Roughness = 0.14f, MetallicSpecular = 0.3f, Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor, AlphaScissorThreshold = 0.4f }; Shape(Put(hf, "eyes", em));
        ShaderMaterial Hair(string t, bool flat, float cut) { var m = Sheeted("hair", ("tex", t)); Set(m, "hair", hair); Set(m, "grey", grey); Set(m, "flat_", flat); Set(m, "cut", cut); Set(m, "matt", cut < 0.2f); Set(m, "calm", t is "hair2.png" or "hair4.png" ? 0.35f : 0.6f); m.RenderPriority = -1;   /* before a visor in front of it */ return m; } Shape(Put(hf, "brows" + (2 - s[Sty.Brows]), Hair($"brows{2 - s[Sty.Brows]}.png", true, 0.35f))); var la = Hair("lashes.png", true, 0.35f); Set(la, "hair", new Color("1a1412")); Set(la, "grey", 0f); Shape(Put(hf, "lashes", la));
        if (style < 6 && !bare) Lies(Put("hair" + style, "hair", Hair($"hair{style}.png", false, style == 4 ? 0.12f : 0.4f), fit));   /* as it lies on this head: art/figures/fithair.py */ if (beard > 1) { var bm = new ShaderMaterial { Shader = Mats.Sh("beard") }; Set(bm, "hair", dull); Set(bm, "grey", grey * 0.9f); Shape(Put(hf, "beard", bm)); }
        if (suit) { Paint(s); return; } var hm = Sheeted("skin", ("young", "hands.jpg")); Set(hm, "tone", tone); Set(hm, "head", false); Put("hands", "skin", hm); Fingers(0); Fingers(1);
        int top = s[Sty.Top]; Color C(Sty k) => Cloths[s[k]]; Color S(Sty k) => Straps[s[k]]; Cloth("top" + top, C(Sty.TopMain), S(Sty.TopStraps)); if (top != 5) Cloth("legs" + s[Sty.Legs], C(Sty.LegsMain), S(Sty.LegsStraps));   /* nobody sees them under a robe, but knees and pockets came through it */ Cloth("boots" + s[Sty.Boots], S(Sty.BootsMain), S(Sty.BootsMain));
        var body = new ShaderMaterial { Shader = Mats.Sh("figure_far") }; Set(body, "top", C(Sty.TopMain)); Set(body, "legs", C(Sty.LegsMain)); Set(body, "skin", tone); Set(body, "hair", style == 6 ? tone : hair); Set(body, "boots", S(Sty.BootsMain)); if (_farBody != null) _farBody.QueueFree();
        _farBody = Put("far_" + (top is 3 or 7 ? "c" : top is 4 or 5 or 6 or 11 ? "b" : "a"), "far", body)!; _parts.Remove(_farBody); _near.Remove(_farBody); _farBody.Visible = true; _farBody.CastShadow = _far ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly;
        if (s[Sty.Gear] > 0 && GearOn(top) is { Length: > 0 } on) Cloth($"gear{s[Sty.Gear]}{on}", S(Sty.GearMain), S(Sty.GearMain)); if (hat > 0) Cloth("hat" + hat, C(Sty.TopMain), S(Sty.TopStraps), fit); if (s[Sty.Face] > 0) Cloth("face1", C(Sty.TopMain), S(Sty.TopStraps), fit); if (s[Sty.Neck] == 2 || s[Sty.Neck] == 1 && top is not (3 or 7)) Cloth("neck" + s[Sty.Neck], C(Sty.NeckMain), S(Sty.TopStraps));
    }

    // ---- the pressure suit
    /// <summary>The paints of the suit rack.</summary>
    public static readonly Color[] Paints = Hex("a9a496 d6d4cb 7d8285 4d5356 a8895c 5a603f 8a4326 2b3a52"), Bands = Hex("c4511f 2f7f9e c79a1e 5f8f3a 9a3f7a d8d2c0 3f59a8 a52a2a 2f9a80 7a5fb0"), StripeColours = Hex("eef2f6 1b1d1f c4511f c79a1e 2f7f9e a52a2a"), Tanks = Hex("c4511f d6d4cb c79a1e 2f7f9e 5a603f 8a1f18"), Lamps = Hex("ffd9a0 f4f4ee bcd8ff");
    Node3D? _chest; readonly List<GeometryInstance3D> _marks = new(); Texture2D? _emblem;
    static StandardMaterial3D Glass(int visor) => Shared.TryGetValue("glass" + visor, out var g) ? (StandardMaterial3D)g : (StandardMaterial3D)(Shared["glass" + visor] = new StandardMaterial3D
    {
        AlbedoColor = visor switch { 0 => new Color(0.5f, 0.55f, 0.58f, 0.08f), 1 => new Color(0.22f, 0.11f, 0.03f, 0.42f), 2 => new Color(0.03f, 0.035f, 0.04f, 0.5f), _ => new Color(0.75f, 0.6f, 0.36f, 0.97f) }, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = visor == 3 ? 0.12f : 0.06f, Metallic = visor == 3 ? 0.95f : 0, MetallicSpecular = 0.7f
    });
    void Paint(Style s)
    {
        var m = new ShaderMaterial { Shader = Mats.Sh("suit") }; foreach (var t in new[] { "col", "nrm", "orm", "glow", "id1", "id2", "id3", "crest", "stripe", "tape" }) m.SetShaderParameter(t, Tex($"fig_suit_{t}.jpg")); m.SetShaderParameter("weave", Tex("fabric_nrm.jpg")); void Set(string k, Variant v) => m.SetShaderParameter(Sn.Of(k), v); Vector3 One(int k) => k == 0 ? default : new(k == 1 ? 1 : 0, k == 2 ? 1 : 0, k == 3 ? 1 : 0);
        Set("fabric", Paints[s[Sty.Suit]]); Set("hard", Paints[s[Sty.Hard]]); Set("bands", Bands[s[Sty.Bands]]); Set("shell", Paints[s[Sty.Shell]]); Set("tank", Tanks[s[Sty.Tank]]); Set("crest_c", Bands[s[Sty.CrestColour]]); Set("stripe_c", StripeColours[s[Sty.StripesColour]]); Set("lamp", Lamps[s[Sty.LampColour]]);
        Set("crest_on", One(s[Sty.Crest])); Set("stripe_on", One(s[Sty.Stripes])); Set("tape_on", new Vector2(s[Sty.Tape] > 0 ? 1 : 0, s[Sty.Tape] > 1 ? 1 : 0)); Set("lamps", s[Sty.Lamps] switch { 1 => new Vector2(1, 0), 2 => new Vector2(0, 1), _ => Vector2.One }); _outfit!.MaterialOverride = _twin[_outfit].MaterialOverride = m; _glass!.MaterialOverride = _twin[_glass].MaterialOverride = Glass(s[Sty.Visor]);
        var far = new ShaderMaterial { Shader = Mats.Sh("suit_far") }; far.SetShaderParameter(Sn.Of("fabric"), Paints[s[Sty.Suit]]); far.SetShaderParameter(Sn.Of("bands"), Bands[s[Sty.Bands]]); _farBody!.MaterialOverride = far; Marks(s);
    }
    /// <summary>The syndicate's emblem and the name on a suit. Which syndicate they are in is not part of the look, so it is told separately; null for none.</summary>
    public void Emblem(Texture2D? t) { if (!_suit || t == _emblem) return; _emblem = t; if (Worn != null) Marks(Worn); }
    /// <summary>Their own name, for a suit whose look gives no other.</summary>
    public string Called = "";
    void Marks(Style s)
    {
        foreach (var g in _marks) g.QueueFree(); _marks.Clear(); if (_chest == null) { _chest = new Node3D(); _sk.AddChild(_chest); }
        void Add(GeometryInstance3D g, Vector3 at, Vector3 face) { var z = face.Normalized(); var x = Vector3.Up.Cross(z).Normalized(); g.Transform = new Transform3D(new Basis(x, z.Cross(x), z), at + z * 0.0025f); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; g.Visible = !_far; _chest!.AddChild(g); _marks.Add(g); }
        void Badge(float size, Vector3 at, Vector3 face) => Add(new Sprite3D { Texture = _emblem, PixelSize = size / _emblem!.GetWidth(), Shaded = true, AlphaCut = SpriteBase3D.AlphaCutMode.Discard, TextureFilter = BaseMaterial3D.TextureFilterEnum.LinearWithMipmapsAnisotropic }, at, face);
        if (_emblem != null && s[Sty.EmblemChest] == 1) Badge(0.07f, ChestAt, ChestFace); if (_emblem != null && s[Sty.EmblemPack] == 1) Badge(0.11f, PackAt, Vector3.Back); var word = s[Sty.NameBack] == 1 ? s.Label != "" ? s.Label : Styles.Label(Called) : ""; if (s[Sty.Number] > 0) word = $"{word} {s[Sty.Number]:00}".Trim(); if (word == "") return;
        Add(new Label3D { Text = word, Font = Type.Stencil, FontSize = 48, PixelSize = Mathf.Min(0.00045f, 0.19f / (word.Length * 42f)), OutlineSize = 0, Modulate = Paints[s[Sty.Hard]].Luminance > 0.35f ? new Color("1b1d1f") : new Color("e8e6de"), Shaded = true, AlphaCut = Label3D.AlphaCutMode.Discard, DoubleSided = false }, NameAt, Vector3.Back);
    }
    static readonly Vector3 ChestAt = new(-0.1134f, 1.3462f, -0.151f), ChestFace = new(-0.356f, 0.377f, -0.839f), PackAt = new(0, 1.41f, 0.258f), NameAt = new(0, 1.318f, 0.258f);
}
