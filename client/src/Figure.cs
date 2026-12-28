using Godot;
namespace ColdBlack.Client;

/// <summary>A person on a skeleton (client/models/fig_*.glb, built by art/people). The nodes here are the joints: whoever moves the figure turns them and calls <see cref="Pose"/>, and things worn or held hang on them.
/// A joint that is not turned means a limb hanging straight down, whatever way the figure stood when it was modelled.</summary>
public sealed class Figure
{
    public readonly Node3D Root = new(), Hips = new(), Head = new(); public readonly Node3D[] Arm = new Node3D[2], Fore = new Node3D[2], Thigh = new Node3D[2], Shin = new Node3D[2];
    /// <summary>Lengths of the leg, and how high the ankle is above the floor.</summary>
    public readonly float Up, Low, Sole;
    /// <summary>Where the palm is, seen from the elbow.</summary>
    public readonly Vector3 Palm;
    /// <summary>How flat the feet are kept: 1 on a floor, 0 adrift.</summary>
    public float Flat = 1;
    readonly Skeleton3D _sk; readonly Dictionary<string, int> _b = new(); readonly Transform3D[] _rest, _at; readonly int[] _dad; readonly Quaternion[] _set = new Quaternion[8]; readonly Vector3 _mid; readonly List<MeshInstance3D> _near = new(); readonly MeshInstance3D _farBody; bool _far;
    static readonly Dictionary<string, Material> Cache = new();
    static Texture2D Tex(string n) => GD.Load<Texture2D>("res://textures/" + n);
    /// <summary>The surfaces of a figure's parts, by the name of the part. Clothes and rough bodies carry their wearer's colour, so each wearer has their own.</summary>
    static Material Surface(string fig, string part, Color own)
    {
        if (part == "outfit") { var m = new ShaderMaterial { Shader = Mats.Sh("figure") }; foreach (var t in new[] { "col", "nrm", "orm", "glow" }) m.SetShaderParameter(t, Tex($"{fig}_{t}.jpg")); m.SetShaderParameter("weave", Tex("fabric_nrm.jpg")); m.SetShaderParameter(Sn.Of("tint"), own); return m; }
        if (part == "far") { var m = new ShaderMaterial { Shader = Mats.Sh("figure_far") }; m.SetShaderParameter(Sn.Of("tint"), own); return m; }
        if (Cache.TryGetValue(fig + part, out var old)) return old; Texture2D T(string e) => Tex($"{fig}_{part}.{e}");
        StandardMaterial3D Cut(float rough) => new() { AlbedoTexture = T("png"), Roughness = rough, MetallicSpecular = 0.3f, Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor, AlphaScissorThreshold = 0.4f, CullMode = BaseMaterial3D.CullModeEnum.Disabled };
        return Cache[fig + part] = part switch
        {
            "skin" => new StandardMaterial3D { AlbedoTexture = T("jpg"), Roughness = 0.62f, MetallicSpecular = 0.35f, SubsurfScatterEnabled = true, SubsurfScatterStrength = 0.2f, SubsurfScatterSkinMode = true }, "eyes" => Cut(0.14f) /* the clear front of the eye is cut away, or it would cover the iris */,
            "glass" => new StandardMaterial3D { AlbedoColor = new Color(0.03f, 0.035f, 0.04f, 0.3f), Transparency = BaseMaterial3D.TransparencyEnum.Alpha, Roughness = 0.06f, MetallicSpecular = 0.7f }, "hair" => Cut(0.6f), _ => Cut(0.8f)
        };
    }
    public Figure(string name, Node3D parent, Color own)
    {
        var m = GD.Load<PackedScene>($"res://models/{name}.glb").Instantiate<Node3D>(); parent.AddChild(Root); Root.AddChild(m); _sk = m.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        _level = new(Vector3.Right, name == "fig_crew" ? -0.34f : -0.16f); int n = _sk.GetBoneCount(); _rest = new Transform3D[n]; _at = new Transform3D[n]; _dad = new int[n]; for (int i = 0; i < n; i++) { _b[_sk.GetBoneName(i)] = i; _rest[i] = _sk.GetBoneGlobalRest(i); _dad[i] = _sk.GetBoneParent(i); }
        MeshInstance3D? far = null; foreach (var g in m.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) { var part = g.Name.ToString(); g.MaterialOverride = Surface(name, part, own); g.CustomAabb = new Aabb(new(-1.3f, -1.2f, -1.3f), new(2.6f, 3.4f, 2.6f)); if (part == "far") { far = g; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; } else { _near.Add(g); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } } _farBody = far!;
        Vector3 At(string b) => _rest[_b[b]].Origin; _mid = (At("thigh_l") + At("thigh_r")) / 2; _mid = new(0, _mid.Y, _mid.Z); Root.AddChild(Hips); Hips.Position = _mid; Hips.AddChild(Head); Head.Position = At("head") - _mid;
        for (int i = 0; i < 2; i++)
        {
            var s = i == 0 ? "_l" : "_r"; Vector3 sh = At("arm" + s), el = At("fore" + s), wr = At("hand" + s), hip = At("thigh" + s), knee = At("shin" + s), foot = At("foot" + s);
            // arms keep the way they stand off the body, which the clothes were made for; legs come nearer to straight
            Vector3 Hang(Vector3 d, float keep) => new Vector3(d.X * keep, -new Vector2(d.Y, d.Z).Length(), 0).Normalized() * d.Length(); Vector3 a = Hang(el - sh, 1), f = Hang(wr - el, 0.4f), t = Hang(knee - hip, 0.45f), c = Hang(foot - knee, 0.45f);
            Quaternion Turn(Vector3 from, Vector3 to) => new(from.Normalized(), to.Normalized()); _set[i * 4] = Turn(el - sh, a); _set[i * 4 + 1] = Turn(wr - el, f); _set[i * 4 + 2] = Turn(knee - hip, t); _set[i * 4 + 3] = Turn(foot - knee, c);
            Node3D Joint(Node3D on, Vector3 at) { var j = new Node3D { Position = at }; on.AddChild(j); return j; } Arm[i] = Joint(Hips, sh - _mid); Fore[i] = Joint(Arm[i], a); Thigh[i] = Joint(Hips, hip - _mid); Shin[i] = Joint(Thigh[i], t); if (i == 1) { Up = -t.Y; Low = -c.Y; Sole = foot.Y; Palm = f * 1.33f; }
        }
        Pose();
    }
    /// <summary>The heads were modelled looking a little upwards.</summary>
    readonly Quaternion _level;
    void Bone(string n, Quaternion q) { int i = _b[n], d = _dad[i]; var at = d < 0 ? Hips.Transform * (_rest[i].Origin - _mid) : _at[d] * (_rest[d].AffineInverse() * _rest[i].Origin); var g = new Transform3D(new Basis(q) * _rest[i].Basis, at); _at[i] = g; var l = d < 0 ? g : _at[d].AffineInverse() * g; _sk.SetBonePosePosition(i, l.Origin); _sk.SetBonePoseRotation(i, l.Basis.GetRotationQuaternion()); }
    /// <summary>Puts the skeleton where the joints say. The back bends along its length, and the arms' joints go where the shoulders end up.</summary>
    public void Pose()
    {
        Quaternion h = Hips.Quaternion, e = Hips.Basis.GetEuler() is var u ? Quaternion.FromEuler(new(0, u.Y, 0)) : default; Bone("hips", e.Slerp(h, 0.5f)); Bone("spine", e.Slerp(h, 0.8f)); Bone("chest", e.Slerp(h, 1.12f)); var hd = h * Head.Quaternion; Bone("neck", h.Slerp(hd, 0.45f)); Bone("head", hd * _level);
        var inv = Hips.Transform.AffineInverse(); Head.Position = inv * _at[_b["head"]].Origin;
        for (int i = 0; i < 2; i++)
        {
            var s = i == 0 ? "_l" : "_r"; int o = i * 4; Quaternion a = h * Arm[i].Quaternion, f = a * Fore[i].Quaternion, t = h * Thigh[i].Quaternion, c = t * Shin[i].Quaternion; Bone("arm" + s, a * _set[o]); Bone("fore" + s, f * _set[o + 1]); Bone("hand" + s, f * _set[o + 1]); Arm[i].Position = inv * _at[_b["arm" + s]].Origin;
            Bone("thigh" + s, t * _set[o + 2]); Bone("shin" + s, c * _set[o + 3]); Bone("foot" + s, c.Slerp(e, Flat * 0.8f)); Thigh[i].Position = inv * _at[_b["thigh" + s]].Origin;
        }
    }
    /// <summary>From further off the rough body stands in for the whole; near by it only casts the shadow.</summary>
    public void Far(bool on) { if (on == _far) return; _far = on; foreach (var n in _near) n.Visible = !on; _farBody.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; }
}
