using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public static class Cv
{
    public static Vector3 V(this D3 d) => new((float)d.X, (float)d.Y, (float)d.Z);
    public static Quaternion Q(this Quat q) => new Quaternion((float)q.X, (float)q.Y, (float)q.Z, (float)q.W).Normalized();
    public static Color Hex(string h) => new(h);
}

/// <summary>Shared materials. Everything built is one shader with different numbers.</summary>
public static class Mats
{
    static readonly Dictionary<string, Material> C = new(); static readonly Dictionary<string, Shader> S = new();
    public static Shader Sh(string n) => S.TryGetValue(n, out var s) ? s : S[n] = GD.Load<Shader>($"res://shaders/{n}.gdshader");
    static ShaderMaterial P(string b, string accent, float cx, float cy, float metal, float rough, float grime, float stripe = 0, float tread = 0, float win = 0, float rust = 0)
    {
        var m = new ShaderMaterial { Shader = Sh("panel") }; m.SetShaderParameter(Sn.Of("base"), new Color(b)); m.SetShaderParameter(Sn.Of("accent"), new Color(accent)); m.SetShaderParameter(Sn.Of("cell"), new Vector2(cx, cy)); m.SetShaderParameter(Sn.Of("metal"), metal); m.SetShaderParameter(Sn.Of("rough"), rough); m.SetShaderParameter(Sn.Of("grime"), grime); m.SetShaderParameter(Sn.Of("stripe"), stripe); m.SetShaderParameter(Sn.Of("tread"), tread); m.SetShaderParameter(Sn.Of("windows"), win); m.SetShaderParameter(Sn.Of("rust"), rust); return m;
    }
    static StandardMaterial3D Std(string col, float metal, float rough) => new() { AlbedoColor = new(col), Metallic = metal, Roughness = rough };
    public static StandardMaterial3D Glow(string col, float e) { var k = $"glow{col}{e}"; if (C.TryGetValue(k, out var m)) return (StandardMaterial3D)m; var c = new Color(col); var r = new StandardMaterial3D { AlbedoColor = c * 0.3f, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = e }; C[k] = r; return r; }
    public static Material Get(string n)
    {
        if (C.TryGetValue(n, out var m)) return m;
        return C[n] = n switch
        {
            "wall" => P("5f6460", "6e4526", 1.7f, 1.2f, 0.35f, 0.5f, 0.75f, 0.07f), "floor" => P("34383a", "8a4a17", 0.8f, 0.8f, 0.6f, 0.46f, 0.9f, 0, 1), "ceiling" => P("3f4443", "3f4443", 0.8f, 1.2f, 0.4f, 0.6f, 0.8f),
            "hull" => P("6d6c64", "a3541b", 2.1f, 1.1f, 0.55f, 0.5f, 0.8f, 0.14f), "rust" => P("3f3a35", "5b2d14", 1.3f, 0.9f, 0.4f, 0.75f, 0.95f, 0.1f, 0, 0, 1), "station" => P("59636a", "2f5557", 2.6f, 1.7f, 0.35f, 0.46f, 0.6f, 0.08f),
            "station_hull" => P("53575b", "7d3f16", 7, 4.4f, 0.4f, 0.62f, 0.6f, 0.12f, 0, 2.2f), "pad" => P("3a3d3f", "a3541b", 3, 3, 0.4f, 0.66f, 0.9f), "shaft" => P("33373a", "6e4526", 4.6f, 2.3f, 0.5f, 0.6f, 0.9f, 0.12f), "grate" => P("3c4042", "b87414", 0.6f, 0.6f, 0.6f, 0.5f, 0.8f, 0, 1), "crate" => P("4d4a3c", "7a4426", 3f, 1.5f, 0.3f, 0.6f, 0.7f, 0.4f),
            "pillar" or "trim" => P("2a2d2f", "b87414", 0.9f, 1.6f, 0.6f, 0.45f, 0.7f), "prop" or "case" => P("4b4f4c", "6e4526", 0.9f, 0.7f, 0.45f, 0.45f, 0.6f, 0.05f), "dark" => P("17191a", "17191a", 0.5f, 0.4f, 0.5f, 0.5f, 0.6f), "door" => P("6a5236", "c07a1c", 0.5f, 0.7f, 0.5f, 0.45f, 0.8f, 0.25f),
            "steel" => Std("8b9094", 0.9f, 0.32f), "pipe" => Std("6b5a48", 0.75f, 0.42f), "copper" => Std("8c4b2a", 0.9f, 0.35f), "rubber" => Std("101112", 0, 0.85f), "cloth" => Std("3d4436", 0, 0.95f), "cushion" => Std("2b2320", 0, 0.8f), "white" => Std("a9a799", 0.1f, 0.5f), "skin" => Std("8d6a52", 0, 0.7f), "hazard" => Std("c08a1a", 0.2f, 0.55f), "red" => Std("7d1f16", 0.3f, 0.5f),
            "glass" => new StandardMaterial3D { AlbedoColor = new Color(0.55f, 0.68f, 0.7f, 0.06f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.22f, Metallic = 0, MetallicSpecular = 0.12f, CullMode = BaseMaterial3D.CullModeEnum.Disabled, RimEnabled = true, Rim = 0.25f, RimTint = 0.6f },   /* faint enough to see through, present enough that a pane reads as a pane and catches the cabin lights */
            _ => Std("ff00ff", 0, 1)
        };
    }
    public static readonly string[] CircuitCol = { "3f8fd0", "4fb36a", "d9a02c", "b04ad0", "d0572f", "9aa0a3" };
}

/// <summary>Collects simple shapes and turns them into one mesh with a surface per material. Faces carry UVs in metres.</summary>
public class Kit
{
    readonly Dictionary<Material, SurfaceTool> _s = new(); public Transform3D At = Transform3D.Identity;
    SurfaceTool T(Material m) { if (_s.TryGetValue(m, out var t)) return t; t = new(); t.Begin(Mesh.PrimitiveType.Triangles); t.SetMaterial(m); return _s[m] = t; }
    void Quad(SurfaceTool t, Vector3 o, Vector3 u, Vector3 v, Vector3 n, Vector2 uv0)
    {
        float lu = u.Length(), lv = v.Length(); var tan = u / lu; var b = At.Basis; n = (b * n).Normalized(); var tg = (b * tan).Normalized(); float w = n.Cross(tg).Dot(b * v) > 0 ? 1 : -1; var p = new[] { o, o + u, o + u + v, o + v }; var q = new[] { uv0, uv0 + new Vector2(lu, 0), uv0 + new Vector2(lu, lv), uv0 + new Vector2(0, lv) };
        var order = (u.Cross(v)).Dot(At.Basis.Inverse() * n) > 0 ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }; foreach (var i in order) { t.SetNormal(n); t.SetTangent(new Plane(tg, w)); t.SetUV(q[i]); t.AddVertex(At * p[i]); }
    }
    public Kit Box(Vector3 c, Vector3 s, Material m)
    {
        var t = T(m); var a = c - s / 2; var X = new Vector3(s.X, 0, 0); var Y = new Vector3(0, s.Y, 0); var Z = new Vector3(0, 0, s.Z);
        Quad(t, a + X, Z, Y, Vector3.Right, new(a.Z, a.Y)); Quad(t, a, Z, Y, Vector3.Left, new(a.Z, a.Y)); Quad(t, a + Y, X, Z, Vector3.Up, new(a.X, a.Z)); Quad(t, a, X, Z, Vector3.Down, new(a.X, a.Z)); Quad(t, a + Z, X, Y, Vector3.Back, new(a.X, a.Y)); Quad(t, a, X, Y, Vector3.Forward, new(a.X, a.Y)); return this;
    }
    public Kit Box(Vector3 c, Vector3 s, string m) => Box(c, s, Mats.Get(m));
    public Kit Box(Box b, string m) => Box(b.Center.V(), b.Size.V(), m);
    public Kit B(float x0, float x1, float y0, float y1, float z0, float z1, string m) => Box(new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2, new(x1 - x0, y1 - y0, z1 - z0), m);
    public Kit B(float x0, float x1, float y0, float y1, float z0, float z1, Material m) => Box(new Vector3(x0 + x1, y0 + y1, z0 + z1) / 2, new(x1 - x0, y1 - y0, z1 - z0), m);
    public Kit Cyl(Vector3 a, Vector3 b, float r, Material m, int n = 14, float r2 = -1, bool caps = true)
    {
        if (r2 < 0) r2 = r; var t = T(m); var ax = (b - a).Normalized(); var x = (Mathf.Abs(ax.Y) < 0.9f ? ax.Cross(Vector3.Up) : ax.Cross(Vector3.Right)).Normalized(); var y = ax.Cross(x); float len = (b - a).Length(); var tg = At.Basis * ax;
        Vector3 D(int i) { var f = Mathf.Tau * i / n; return x * Mathf.Cos(f) + y * Mathf.Sin(f); }
        void Vx(Vector3 p, Vector3 nn, Vector2 uv) { t.SetNormal((At.Basis * nn).Normalized()); t.SetTangent(new Plane(tg.Normalized(), 1)); t.SetUV(uv); t.AddVertex(At * p); }
        for (int i = 0; i < n; i++)
        {
            var d0 = D(i); var d1 = D(i + 1); var p0 = a + d0 * r; var p1 = a + d1 * r; var q0 = b + d0 * r2; var q1 = b + d1 * r2; float u0 = r * Mathf.Tau * i / n, u1 = r * Mathf.Tau * (i + 1) / n;
            Vx(p0, d0, new(0, u0)); Vx(q1, d1, new(len, u1)); Vx(p1, d1, new(0, u1)); Vx(p0, d0, new(0, u0)); Vx(q0, d0, new(len, u0)); Vx(q1, d1, new(len, u1));
            if (caps) { Vx(a, -ax, Vector2.Zero); Vx(p0, -ax, new(0, r)); Vx(p1, -ax, new(r, r)); Vx(b, ax, Vector2.Zero); Vx(q1, ax, new(r, r)); Vx(q0, ax, new(0, r)); }
        }
        return this;
    }
    /// <summary>A flat convex polygon facing towards a point, or away from it.</summary>
    public Kit Poly(Vector3[] p, Material m, Vector3 towards, bool away)
    {
        var t = T(m); var n = (p[1] - p[0]).Cross(p[2] - p[0]).Normalized(); if (n.Dot(towards - p[0]) < 0 != away) n = -n; var u = (p[1] - p[0]).Normalized(); var v = n.Cross(u); bool flip = (p[1] - p[0]).Cross(p[2] - p[0]).Dot(n) > 0;
        void X(int i) { t.SetNormal((At.Basis * n).Normalized()); t.SetTangent(new Plane(At.Basis * u, 1)); var d = p[i] - p[0]; t.SetUV(new(d.Dot(u), d.Dot(v))); t.AddVertex(At * (p[i] + n * 0.002f)); } for (int i = 1; i < p.Length - 1; i++) { X(0); if (flip) { X(i + 1); X(i); } else { X(i); X(i + 1); } } return this;
    }
    public Kit Cyl(Vector3 a, Vector3 b, float r, string m, int n = 14, float r2 = -1) => Cyl(a, b, r, Mats.Get(m), n, r2);
    /// <summary>A ring or wheel lying across the given axis.</summary>
    public Kit Ring(Vector3 c, Vector3 axis, float R, float r, Material m, int n = 20) { axis = axis.Normalized(); var x = (Mathf.Abs(axis.Y) < 0.9f ? axis.Cross(Vector3.Up) : axis.Cross(Vector3.Right)).Normalized(); var y = axis.Cross(x); for (int i = 0; i < n; i++) { float a = Mathf.Tau * i / n, b = Mathf.Tau * (i + 1.08f) / n; Cyl(c + (x * Mathf.Cos(a) + y * Mathf.Sin(a)) * R, c + (x * Mathf.Cos(b) + y * Mathf.Sin(b)) * R, r, m, 8, -1, false); } return this; }
    /// <summary>A hanging cable between two points.</summary>
    public Kit Cable(Vector3 a, Vector3 b, Vector3 outward, float sag, float r, Material m) { Vector3 P(float t) => a.Lerp(b, t) + (Vector3.Down * sag + outward) * 4 * t * (1 - t); for (int i = 0; i < 12; i++) Cyl(P(i / 12f), P((i + 1.1f) / 12f), r, m, 6, -1, false); return this; }
    public MeshInstance3D Build(Node3D parent, bool shadow = true) { var mesh = new ArrayMesh(); foreach (var t in _s.Values) t.Commit(mesh); var mi = new MeshInstance3D { Mesh = mesh, CastShadow = shadow ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off }; parent.AddChild(mi); return mi; }
}
