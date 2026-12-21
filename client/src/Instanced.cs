using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A set of models drawn many times over as instances: every part of every model in two multimeshes, a near one that casts shadows and a far one that does not.
/// Placements come as twelve floats each (a basis and an origin, row by row, as <see cref="Put"/> writes them), per model.</summary>
public sealed class Instanced
{
    sealed class Part { public int Kind; public Transform3D Local; public MultiMeshInstance3D Near = null!, Far = null!; }
    readonly List<Part> _parts = new();
    public readonly int Kinds;

    /// <summary>Loads the models (client/models/NAME.glb), their materials from <see cref="Models.Mat"/>, and hangs their instances under the parent.</summary>
    public Instanced(Node3D parent, IReadOnlyList<string> names)
    {
        Kinds = names.Count;
        for (int k = 0; k < names.Count; k++)
        {
            var root = GD.Load<PackedScene>($"res://models/{names[k]}.glb").Instantiate<Node3D>();
            void Walk(Node n, Transform3D at)
            {
                var here = n is Node3D n3 && n != root ? at * n3.Transform : at;
                if (n is MeshInstance3D { Mesh: ArrayMesh me })
                {
                    for (int i = 0; i < me.GetSurfaceCount(); i++) me.SurfaceSetMaterial(i, Models.Mat(me.SurfaceGetMaterial(i).ResourceName)); var p = new Part { Kind = k, Local = here };
                    foreach (bool near in new[] { true, false }) { var m = new MultiMeshInstance3D { Multimesh = new MultiMesh { TransformFormat = MultiMesh.TransformFormatEnum.Transform3D, Mesh = me }, CastShadow = near ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.Off, Visible = false, ExtraCullMargin = 50 }; parent.AddChild(m); if (near) p.Near = m; else p.Far = m; }
                    _parts.Add(p);
                }
                foreach (var c in n.GetChildren()) Walk(c, here);
            }
            Walk(root, Transform3D.Identity); root.QueueFree();
        }
    }
    /// <summary>Writes one placement: X, Y, Z the model's axes (scaled as they are to be drawn), at its origin.</summary>
    public static void Put(List<float> to, D3 X, D3 Y, D3 Z, D3 at) => to.AddRange(new[] { (float)X.X, (float)Y.X, (float)Z.X, (float)at.X, (float)X.Y, (float)Y.Y, (float)Z.Y, (float)at.Y, (float)X.Z, (float)Y.Z, (float)Z.Z, (float)at.Z });
    /// <summary>Takes new placements per model, near and far.</summary>
    public void Fill(List<float>[] near, List<float>[] far) { foreach (var p in _parts) { Fill(p.Near.Multimesh, near[p.Kind], p.Local); Fill(p.Far.Multimesh, far[p.Kind], p.Local); } }
    /// <summary>Shows or hides them all, placed by tr; returns how many instances are drawn.</summary>
    public int Show(bool on, Transform3D tr)
    {
        int n = 0;
        foreach (var p in _parts) foreach (var m in new[] { p.Near, p.Far }) { bool vis = on && m.Multimesh.InstanceCount > 0; if (m.Visible != vis) m.Visible = vis; if (vis) { m.Transform = tr; n += m.Multimesh.InstanceCount; } }
        return n;
    }
    /// <summary>Instances of one part of a model: each placement times where the part sits in its model.</summary>
    static void Fill(MultiMesh mm, List<float> a, Transform3D local)
    {
        int n = a.Count / 12; mm.InstanceCount = n; if (n == 0) return; var buf = new float[n * 12];
        for (int i = 0; i < n; i++) { int o = i * 12; var t = new Transform3D(new Basis(new Vector3(a[o], a[o + 4], a[o + 8]), new Vector3(a[o + 1], a[o + 5], a[o + 9]), new Vector3(a[o + 2], a[o + 6], a[o + 10])), new Vector3(a[o + 3], a[o + 7], a[o + 11])) * local;
            buf[o] = t.Basis.X.X; buf[o + 1] = t.Basis.Y.X; buf[o + 2] = t.Basis.Z.X; buf[o + 3] = t.Origin.X; buf[o + 4] = t.Basis.X.Y; buf[o + 5] = t.Basis.Y.Y; buf[o + 6] = t.Basis.Z.Y; buf[o + 7] = t.Origin.Y; buf[o + 8] = t.Basis.X.Z; buf[o + 9] = t.Basis.Y.Z; buf[o + 10] = t.Basis.Z.Z; buf[o + 11] = t.Origin.Z; }
        mm.Buffer = buf;
    }
}
