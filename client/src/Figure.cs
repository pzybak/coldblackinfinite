using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A person on a skeleton (client/models/fig_*.glb, built by art/people). The nodes here are the joints: whoever moves the figure turns them and calls <see cref="Pose"/>, and things worn or held hang on them.
/// A joint that is not turned means a limb hanging straight down, whatever way the figure stood when it was modelled.</summary>
public sealed partial class Figure
{
    public readonly Node3D Root = new(), Hips = new(), Head = new(); public readonly Node3D[] Arm = new Node3D[2], Fore = new Node3D[2], Thigh = new Node3D[2], Shin = new Node3D[2];
    /// <summary>Lengths of the leg, and how high the ankle is above the floor.</summary>
    public readonly float Up, Low, Sole;
    /// <summary>Where the palm is, seen from the elbow.</summary>
    public readonly Vector3 Palm;
    /// <summary>How flat the feet are kept: 1 on a floor, 0 adrift.</summary>
    public float Flat = 1;
    readonly Skeleton3D _sk; readonly Dictionary<string, int> _b = new(); readonly Transform3D[] _rest, _at; readonly int[] _dad; readonly Quaternion[] _set = new Quaternion[8]; readonly Vector3 _mid; readonly List<MeshInstance3D> _near = new(); MeshInstance3D? _farBody, _glass, _outfit; readonly bool _suit; static readonly Aabb Room = new(new(-1.3f, -1.2f, -1.3f), new(2.6f, 3.4f, 2.6f)); int _lod; readonly List<MeshInstance3D> _light = new(); readonly Dictionary<MeshInstance3D, MeshInstance3D> _twin = new(); bool _far => _lod == 2;
    static Texture2D Tex(string n) => GD.Load<Texture2D>("res://textures/" + n);
    /// <summary>A person as they chose to look, in a pressure suit or in their clothes.</summary>
    public Figure(Node3D parent, bool suit, Style s, string called = "") : this(suit ? "fig_suit" : "people/far_a", parent, s) { _suit = suit; Called = called; Wear(s); }
    Figure(string name, Node3D parent, Style style)
    {
        var m = GD.Load<PackedScene>($"res://models/{name}.glb").Instantiate<Node3D>(); parent.AddChild(Root); Root.AddChild(m); _sk = m.FindChildren("*", "Skeleton3D", true, false).OfType<Skeleton3D>().First();
        _level = new(Vector3.Right, -0.17f); int n = _sk.GetBoneCount(); _rest = new Transform3D[n]; _at = new Transform3D[n]; _dad = new int[n]; for (int i = 0; i < n; i++) { _b[_sk.GetBoneName(i)] = i; _rest[i] = _sk.GetBoneGlobalRest(i); _dad[i] = _sk.GetBoneParent(i); }
        Build(style); foreach (var g in m.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>())
        {
            var part = g.Name.ToString(); if (name != "fig_suit") { g.QueueFree(); continue; } g.Skin = Fitted(g.Skin, null); g.CustomAabb = Room;
            if (part == "far") { _farBody = g; g.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; } else { _near.Add(g); g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; if (part == "glass") _glass = g; else _outfit = g; }
        }
        if (name == "fig_suit") foreach (var (g, part) in new[] { (_outfit!, "outfit"), (_glass!, "glass") }) Twin(g, "../mid_fig_suit", part, null);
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
    static readonly string[] Limbs = { "arm", "fore", "hand", "thigh", "shin", "foot" }; int[]? _ix; Vector3[] _from = null!;
    /// <summary>Turns a bone. Where it sits on the one before it never changes, so only the hips are ever moved: each call into the engine costs, and there are seventeen bones to a person.</summary>
    void Bone(int i, Quaternion q, in Transform3D hips) { int d = _dad[i]; var at = d < 0 ? hips * (_rest[i].Origin - _mid) : _at[d] * _from[i]; var g = new Transform3D(new Basis(q) * _rest[i].Basis, at); _at[i] = g; if (d < 0) _sk.SetBonePosePosition(i, at); _sk.SetBonePoseRotation(i, (d < 0 ? g.Basis : _at[d].Basis.Transposed() * g.Basis).GetRotationQuaternion()); }
    /// <summary>Puts the skeleton where the joints say. The back bends along its length, and the arms' joints go where the shoulders end up.</summary>
    public void Pose()
    {
        if (_ix == null) { _ix = new[] { "hips", "spine", "chest", "neck", "head" }.Concat(new[] { "_l", "_r" }.SelectMany(k => Limbs.Select(b => b + k))).Select(n => _b[n]).ToArray(); _from = new Vector3[_rest.Length]; for (int n = 0; n < _rest.Length; n++) if (_dad[n] >= 0) { _from[n] = _rest[_dad[n]].AffineInverse() * _rest[n].Origin; _sk.SetBonePosePosition(n, _from[n]); } }
        var x = _ix; var ht = Hips.Transform; Quaternion h = ht.Basis.GetRotationQuaternion(), e = Quaternion.FromEuler(new(0, ht.Basis.GetEuler().Y, 0)); Bone(x[0], e.Slerp(h, 0.5f), ht); Bone(x[1], e.Slerp(h, 0.8f), ht); Bone(x[2], e.Slerp(h, 1.12f), ht); var hd = h * Head.Quaternion; Bone(x[3], h.Slerp(hd, 0.45f), ht); Bone(x[4], hd * _level, ht);
        var inv = ht.AffineInverse(); Head.Position = inv * _at[x[4]].Origin; if (_chest != null) _chest.Transform = _at[x[2]] * _rest[x[2]].AffineInverse();
        for (int i = 0; i < 2; i++)
        {
            int o = i * 4, k = 5 + i * 6; Quaternion a = h * Arm[i].Quaternion, fl = Fore[i].Quaternion, f = a * fl, t = h * Thigh[i].Quaternion, c = t * Shin[i].Quaternion; Bone(x[k], a * _set[o], ht); Bone(x[k + 1], f * _set[o + 1], ht); Bone(x[k + 2], (Wrist[i] == Quaternion.Identity ? f : h * Wrist[i] * h.Inverse() * f) * _set[o + 1], ht); Arm[i].Position = inv * _at[x[k]].Origin;
            Bone(x[k + 3], t * _set[o + 2], ht); Bone(x[k + 4], c * _set[o + 3], ht); Bone(x[k + 5], c.Slerp(e, Flat * 0.8f), ht); Thigh[i].Position = inv * _at[x[k + 3]].Origin;
        }
    }
    /// <summary>How closely somebody that far from the camera is drawn: 0 whole, 1 the light pieces (art/figures/mids.py), 2 the rough body, which otherwise only casts the shadow. They hold on a little to what they are.</summary>
    public static int LevelAt(float d, int now) => Avatar.ForceLevel >= 0 ? Avatar.ForceLevel : d > (now == 2 ? 30 : 33) ? 2 : d > (now >= 1 ? 6.5f : 7.5f) ? 1 : 0;
    public void Level(int to) { if (to == _lod) return; _lod = to; bool on = _far; foreach (var n in _near) n.Visible = to == 0; foreach (var n in _light) n.Visible = to == 1; foreach (var n in _marks) n.Visible = !on; if (_farBody != null) _farBody.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; }
}
