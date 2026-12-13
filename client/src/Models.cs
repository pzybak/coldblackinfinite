using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Models built by art/*.py. The files only name their materials; the surfaces come from here, so one change restyles everything.</summary>
public static class Models
{
    static readonly Dictionary<string, Material> C = new();
    static Texture2D Tex(string n) => GD.Load<Texture2D>($"res://textures/{n}.jpg");
    static ShaderMaterial S(string scan, float size, string tint, params (string k, Variant v)[] o)
    {
        var m = new ShaderMaterial { Shader = Mats.Sh("surf") }; foreach (var t in new[] { "col", "nrm", "orm" }) m.SetShaderParameter(t, Tex($"{scan}_{t}")); m.SetShaderParameter("grime", Tex("grime_col")); m.SetShaderParameter("size", size); m.SetShaderParameter("tint", new Color(tint)); foreach (var (k, v) in o) m.SetShaderParameter(k, v); return m;
    }
    static ShaderMaterial Paint(string tint, float chips = 0.5f, float dirt = 0.7f, params (string k, Variant v)[] o) { var m = S("paint", 1.1f, tint, ("paint", true), ("chips", chips), ("dirt", dirt), ("bump", 0.7f)); foreach (var (k, v) in o) m.SetShaderParameter(k, v); return m; }
    static ShaderMaterial Hull(string tint, float chips) => Paint(tint, chips, 0.9f, ("size", 2.6f));
    static ShaderMaterial Cloth(string tint, float size) => S("fabric", size, tint, ("recolor", true), ("rough_add", 0.1f), ("dirt", 0.8f));
    static StandardMaterial3D Plain(string c, float metal, float rough) => new() { AlbedoColor = new(c), Metallic = metal, Roughness = rough };
    public static Material Mat(string n) => C.TryGetValue(n, out var m) ? m : C[n] = n switch
    {
        "paint_cream" => Paint("a8a393", 0.13f), "paint_grey" => Paint("4a5052", 0.15f), "paint_dark" => Paint("25292a", 0.1f), "paint_orange" => Paint("9c4a22", 0.28f), "paint_door" => Paint("83683a", 0.24f), "red" => Paint("8e1f14", 0.3f), "white" => Paint("cfcabb", 0.15f, 0.5f),
        "label" => Paint("c4bfae", 0.1f, 0.5f, ("print", 0.0085f)), "hazard" => Paint("b48a2c", 0.4f, 0.7f, ("stripes", 0.028f)), "pipe" => Paint("6f6657", 0.4f), "copper" => S("steel", 0.5f, "c07a52", ("rough_add", 0.05f)), "steel" => S("steel", 0.6f, "c4c2bb", ("rough_mul", 0.8f)), "iron" => S("iron", 0.8f, "8d8f90", ("metal_mul", 0.85f)),
        "dplate" => S("dplate", 0.9f, "a9a9a6", ("bump", 1.2f), ("rough_mul", 0.95f)), "rubber" => S("rubber", 0.35f, "8a8a8a"), "plastic" => S("plastic", 0.6f, "4b4b49", ("rough_add", 0.1f), ("bump", 0.6f)), "leather" => S("leather", 0.3f, "0f1011", ("recolor", true), ("rough_add", 0.32f)),
        "vinyl" => S("leather", 0.34f, "9d9684", ("recolor", true), ("rough_add", 0.12f), ("dirt", 0.8f)), "seat" => S("leather", 0.32f, "4c2c1b", ("recolor", true), ("rough_add", 0.16f)), "seat_trim" => S("leather", 0.32f, "1d1a18", ("recolor", true)), "webbing" => S("fabric", 0.12f, "c07a2a"),
        "paint_white" => Paint("b9b8ae", 0.1f, 0.6f), "paint_sage" => Paint("7c876f", 0.14f), "paint_blue" => Paint("4b5e6c", 0.16f), "paint_olive" => Paint("5b5a3c", 0.24f), "dial" => Plain("cfcab6", 0, 0.5f), "key" => S("plastic", 0.6f, "8a867a"), "key_b" => S("plastic", 0.6f, "4a3a30"), "visor" => Plain("2a1c08", 0.9f, 0.08f),
        "mattress" => Cloth("8d887a", 0.2f), "blanket" => Cloth("4b5a4a", 0.16f), "sheet" => Cloth("b5b0a2", 0.1f), "curtain" => Cloth("7d4a2c", 0.16f), "jacket" => Cloth("3a4452", 0.12f), "rug" => Cloth("3a2a24", 0.22f), "rug_b" => Cloth("6b5a42", 0.22f), "rug_c" => Cloth("5a2a1c", 0.22f), "hull_a" => Hull("8f8b7d", 0.27f), "hull_b" => Hull("5c605b", 0.2f), "hull_e" => Hull("7d7a6e", 0.28f), "hull_c" => Hull("8c4420", 0.3f), "hull_d" => Hull("2b2f30", 0.14f), "nozzle" => S("iron", 1.2f, "6b5f58", ("rough_mul", 0.8f)), "suit" => Cloth("a9a79d", 0.14f),
        "glow_lamp" => Mats.Glow("ffe2b8", 1.6f), "glow_heat" => Mats.Glow("ff5a1e", 1.1f), "glow_water" => Mats.Glow("2c7fa0", 0.5f), "glow_core" => Mats.Glow("2fa0b4", 1.5f), "glow_field" => Mats.Glow("6fa8ff", 1.6f), "glow_red" => Mats.Glow("ff4a2c", 1.4f), "glow_manifest" => Mats.Glow("1c5a44", 0.5f), "glow_med" => Mats.Glow("3fd0a0", 0.8f), "glow_cold" => Mats.Glow("bfe8ff", 2.5f), "glow_fab" => Mats.Glow("6fc7ff", 1.2f), "glow_melt" => Mats.Glow("ff7a1e", 2.2f),
        "circuit0" or "circuit1" or "circuit2" or "circuit3" or "circuit4" or "circuit5" => Plain("#" + (new Color(Mats.CircuitCol[n[7] - '0']) * 0.6f).ToHtml(false), 0.1f, 0.55f),
        "void" => Plain("030303", 0, 1), "port" or "glass_dark" => Plain("06090b", 0.3f, 0.08f), "glow_amber" => Mats.Glow("ff9a2e", 1.6f), "glow_green" => Mats.Glow("58e08a", 1.4f), "glow_dial" => Mats.Glow("cfe0c0", 0.16f), "glow_under" => Mats.Glow("ff8a3a", 1.1f),
        _ => Plain("ff00ff", 0, 1)
    };
    public static Node3D Make(string name, Node3D? parent = null)
    {
        var n = GD.Load<PackedScene>($"res://models/{name}.glb").Instantiate<Node3D>(); void Walk(Node x) { if (x is MeshInstance3D { Mesh: { } me } mi) for (int i = 0; i < me.GetSurfaceCount(); i++) mi.SetSurfaceOverrideMaterial(i, Mat(me.SurfaceGetMaterial(i).ResourceName)); foreach (var c in x.GetChildren()) Walk(c); } Walk(n); parent?.AddChild(n); return n;
    }
    /// <summary>Takes one named moving part out of a model.</summary>
    public static Node3D Part(Node3D model, string name) => (Node3D)model.FindChild(name, true, false);
}
