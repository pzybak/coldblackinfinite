using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The sea, near the eye: a surface of its own at sea level over chunks that reach below it, with the bed drawn at its true depth underneath, so the shore falls where the ground meets the water and not along the mesh's triangles.
/// Further off, the old way: the ground is drawn level at the sea and painted as water (see the ground shader).</summary>
public partial class GroundView
{
    /// <summary>Chunks no wider than this (metres) that reach below the sea get the sea as its own surface.</summary>
    public const double SeaNear = 4200;
    readonly Dictionary<int, ShaderMaterial> _seas = new();

    /// <summary>Whether a chunk is near enough and low enough for a sea surface, and the sea there is open water, not frozen over.</summary>
    static bool Wet(Terrain t, Terrain.Spot[] spot, D3[] dir, double size)
    {
        if (!t.HasSea || size > SeaNear) return false; bool any = false;
        for (int q = 0; q < spot.Length; q++) if (spot[q].H < t.Sea + 0.5) { any = true; if (Frozen(t, dir[q])) return false; }
        return any;
    }
    static bool Frozen(Terrain t, D3 d) => t.Warm + 12 - 38 * d.Y * d.Y < -6;   /* as the paint has it, with a little to spare */
    /// <summary>The bed under the water: wet and darker the deeper it is.</summary>
    static Color SeaBed(Color c, double h)
    {
        if (h > 0.4) return c; float k = (float)Math.Clamp(-h / 6, 0, 1); var wet = new Color(c.R * 0.62f, c.G * 0.6f, c.B * 0.55f).Lerp(new Color(0.20f, 0.22f, 0.19f), k * 0.6f); return new(wet.R, wet.G, wet.B, 1);
    }
    /// <summary>The sea surface over a chunk: the same grid, at sea level.</summary>
    static void SeaSurface(Job j, Terrain t, D3[] dir, int W, D3 origin)
    {
        int n = G * G; var v = new Vector3[n]; var nm = new Vector3[n]; var u = new Vector2[n]; var u2 = new Vector2[n];
        for (int i = 0; i < G; i++) for (int k = 0; k < G; k++) { var d = dir[(i + 1) * W + k + 1]; int e = i * G + k; v[e] = (d * (t.R + t.Sea) - origin).V(); nm[e] = d.V(); u[e] = new((float)d.X, (float)d.Y); u2[e] = new((float)d.Z, 1); }
        j.WV = v; j.WN = nm; j.WUv = u; j.WUv2 = u2;
    }
    static readonly int[] SeaIndex = Index[..(Seg * Seg * 6)];
    void AddSea(Chunk c, Job j)
    {
        if (j.WV == null || !_seas.TryGetValue(_body, out var m)) return;
        var arr = new Godot.Collections.Array(); arr.Resize((int)Mesh.ArrayType.Max); arr[(int)Mesh.ArrayType.Vertex] = j.WV; arr[(int)Mesh.ArrayType.Normal] = j.WN; arr[(int)Mesh.ArrayType.TexUV] = j.WUv; arr[(int)Mesh.ArrayType.TexUV2] = j.WUv2; arr[(int)Mesh.ArrayType.Index] = SeaIndex;
        c.A.AddSurfaceFromArrays(Mesh.PrimitiveType.Triangles, arr); c.A.SurfaceSetMaterial(c.A.GetSurfaceCount() - 1, m);
    }
    ShaderMaterial SeaMat(Body b)
    {
        var m = new ShaderMaterial { Shader = Mats.Sh("sea"), RenderPriority = -121 };   /* before the air (-120), which hazes it with the rest by the depth of the bed just under it: drawn after, it stayed clear and showed far off as a dark square */ if (b.SurfaceP > 0) { var o = AirView.Of(b); m.SetShaderParameter(Sn.Of("cover"), (float)o.Cover); m.SetShaderParameter(Sn.Of("cloud_h"), (float)o.CloudH); m.SetShaderParameter(Sn.Of("radius"), (float)(b.R / 1000)); m.SetShaderParameter(Sn.Of("seed"), b.Seed % 1000 * 0.37f); }
        return m;
    }
}
