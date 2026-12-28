using Godot;
namespace ColdBlack.Client;

/// <summary>Models drawn as many instances through one shader that colours them by part (traffic, people on foot).</summary>
public static class PartMesh
{
    /// <summary>A model (client/models/NAME.glb) as one mesh, each vertex marked (UV x) with the number of the part its material names, as a shader that colours by part reads it; a material not named is part other.</summary>
    public static ArrayMesh Load(string name, IReadOnlyDictionary<string, int> parts, int other)
    {
        var root = GD.Load<PackedScene>($"res://models/{name}.glb").Instantiate<Node3D>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var idx = new List<int>();
        void Walk(Node x, Transform3D at)
        {
            var here = x is Node3D n3 && x != root ? at * n3.Transform : at;
            if (x is MeshInstance3D { Mesh: ArrayMesh me })
                for (int s = 0; s < me.GetSurfaceCount(); s++)
                {
                    var a = me.SurfaceGetArrays(s); var vs = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); var ns = a[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array(); var ix = a[(int)Godot.Mesh.ArrayType.Index].AsInt32Array(); int b = v.Count;
                    float part = parts.TryGetValue(me.SurfaceGetMaterial(s)?.ResourceName ?? "", out var p) ? p : other;
                    foreach (var q in vs) { v.Add(here * q); uv.Add(new(part, 0)); } foreach (var q in ns) n.Add((here.Basis * q).Normalized()); foreach (var q in ix) idx.Add(b + q);
                }
            foreach (var c in x.GetChildren()) Walk(c, here);
        }
        Walk(root, Transform3D.Identity); root.QueueFree();
        var arr = new Godot.Collections.Array(); arr.Resize((int)Godot.Mesh.ArrayType.Max); arr[(int)Godot.Mesh.ArrayType.Vertex] = v.ToArray(); arr[(int)Godot.Mesh.ArrayType.Normal] = n.ToArray(); arr[(int)Godot.Mesh.ArrayType.TexUV] = uv.ToArray(); arr[(int)Godot.Mesh.ArrayType.Index] = idx.ToArray();
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr); return m;
    }
    /// <summary>A body for the crowds (art/figures/walk.py, or one of art/walkers.py), which the shader walks: UV the place on the shared sheet (-1 for a body with none), UV2 x the part, CUSTOM0 how much each corner goes with the arm, the forearm, the leg and the shin.</summary>
    /// <param name="tile">which twelfth of the sheet is this body's, or -1</param>
    public static ArrayMesh Walker(string name, IReadOnlyDictionary<string, int> parts, int tile)
    {
        const float Across = 4, Down = 3; var root = GD.Load<PackedScene>($"res://models/{name}.glb").Instantiate<Node3D>(); var v = new List<Vector3>(); var n = new List<Vector3>(); var uv = new List<Vector2>(); var uv2 = new List<Vector2>(); var tan = new List<float>(); var limb = new List<byte>(); var idx = new List<int>();
        static float Soft(float a, float b, float x) { x = Mathf.Clamp((x - a) / (b - a), 0, 1); return x * x * (3 - 2 * x); }
        void Go(Node x, Transform3D at)
        {
            var here = x is Node3D n3 && x != root ? at * n3.Transform : at;
            if (x is MeshInstance3D { Mesh: ArrayMesh me })
                for (int s = 0; s < me.GetSurfaceCount(); s++)
                {
                    var a = me.SurfaceGetArrays(s); var vs = a[(int)Godot.Mesh.ArrayType.Vertex].AsVector3Array(); var ns = a[(int)Godot.Mesh.ArrayType.Normal].AsVector3Array(); int b = v.Count; float part = parts.TryGetValue(me.SurfaceGetMaterial(s)?.ResourceName ?? "", out var p) ? p : 2;
                    var us = tile < 0 ? null : a[(int)Godot.Mesh.ArrayType.TexUV].AsVector2Array(); var ts = tile < 0 ? null : a[(int)Godot.Mesh.ArrayType.Tangent].AsFloat32Array(); var cs = tile < 0 ? null : a[(int)Godot.Mesh.ArrayType.Color].AsColorArray();
                    for (int i = 0; i < vs.Length; i++)
                    {
                        var q = here * vs[i]; v.Add(q); n.Add((here.Basis * ns[i]).Normalized()); uv2.Add(new(part, 0)); uv.Add(us == null ? new(-1, -1) : new((us[i].X + tile % 4) / Across, (us[i].Y + tile / 4) / Down)); for (int k = 0; k < 4; k++) tan.Add(ts == null ? k is 0 or 3 ? 1 : 0 : ts[i * 4 + k]);
                        float arm, fore, leg, shin; if (cs != null) (arm, fore, leg, shin) = (cs[i].R, cs[i].G, cs[i].B, cs[i].A); else { arm = Soft(0.185f, 0.215f, Mathf.Abs(q.X)) * (q.Y < 1.45f ? 1 : 0); fore = 0; leg = Soft(0.96f, 0.82f, q.Y) * (1 - arm); shin = Soft(0.56f, 0.44f, q.Y) * leg; }
                        foreach (var k in new[] { arm, fore, leg, shin }) limb.Add((byte)Mathf.RoundToInt(Mathf.Clamp(k, 0, 1) * 255));
                    }
                    foreach (var q in a[(int)Godot.Mesh.ArrayType.Index].AsInt32Array()) idx.Add(b + q);
                }
            foreach (var c in x.GetChildren()) Go(c, here);
        }
        Go(root, Transform3D.Identity); root.Free();
        var arr = new Godot.Collections.Array(); arr.Resize((int)Godot.Mesh.ArrayType.Max); void Put(Godot.Mesh.ArrayType k, Variant d) => arr[(int)k] = d; Put(Godot.Mesh.ArrayType.Vertex, v.ToArray()); Put(Godot.Mesh.ArrayType.Normal, n.ToArray()); Put(Godot.Mesh.ArrayType.Tangent, tan.ToArray()); Put(Godot.Mesh.ArrayType.TexUV, uv.ToArray()); Put(Godot.Mesh.ArrayType.TexUV2, uv2.ToArray()); Put(Godot.Mesh.ArrayType.Custom0, limb.ToArray()); Put(Godot.Mesh.ArrayType.Index, idx.ToArray());
        var m = new ArrayMesh(); m.AddSurfaceFromArrays(Godot.Mesh.PrimitiveType.Triangles, arr, flags: (Godot.Mesh.ArrayFormat)((long)Godot.Mesh.ArrayCustomFormat.Rgba8Unorm << (int)Godot.Mesh.ArrayFormat.FormatCustom0Shift)); return m;
    }
}
