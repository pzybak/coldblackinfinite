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
}
