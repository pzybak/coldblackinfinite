using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Hands that close on things. The ways to hold are shapes in the models, worked out by art/figures/fingers.py, which also says where the held thing then is: "grip" round a bar, "cup" round a mug, "pinch" on a plate, the thumb on top. A glove knows only "grip".</summary>
public sealed partial class Figure
{
    /// <summary>How each wrist is bent, in the hips' axes, on top of the forearm.</summary>
    public readonly Quaternion[] Wrist = { Quaternion.Identity, Quaternion.Identity };
    /// <summary>A hold, in the axes of a forearm that hangs straight down: the middle of the held thing seen from the wrist, the way the thumb's side of the hand faces, and the way the palm does.</summary>
    public readonly record struct Hold(Vector3 At, Vector3 Up, Vector3 Palm);
    static Dictionary<string, Hold>? _holds; readonly float[] _closed = new float[2]; readonly string[] _way = { "", "" };
    static Dictionary<string, Hold> Holds()
    {
        if (_holds != null) return _holds; _holds = new(); foreach (var (who, l) in Json.ParseString(Godot.FileAccess.GetFileAsString("res://models/people/hands.json")).AsGodotDictionary()) foreach (var (k, v) in l.AsGodotDictionary()) { var d = v.AsGodotDictionary(); Vector3 V(string n) { var a = d[n].AsFloat64Array(); return new((float)a[0], (float)a[1], (float)a[2]); } _holds[who.AsString() + " " + k.AsString()] = new(V("at"), V("up"), V("palm")); }
        return _holds;
    }
    public Hold HoldOf(int i, string way) { var s = i == 0 ? "_l" : "_r"; var h = Holds()[(_suit ? "suit grip" : "plain " + way) + s]; var q = _set[i * 4 + 1]; return new(q * (h.At * _girth["hand" + s].X), q * h.Up, q * h.Palm); }
    /// <summary>The middle of what a hand holds, seen from the elbow, while the wrist is straight.</summary>
    public Vector3 HeldAt(int i, string way) { var f = Palm / 1.33f; if (i == 0) f.X = -f.X; return f + HoldOf(i, way).At; }
    /// <summary>Closes a hand: 0 as it hangs, 1 all the way.</summary>
    public void Close(int i, string way, float k) { if (_way[i] == way && Mathf.Abs(_closed[i] - k) < 0.004f) return; _way[i] = way; _closed[i] = k; Fingers(i); }
    void Fingers(int i)
    {
        var g = _suit ? _outfit : _parts.FirstOrDefault(x => x.GetMeta("file").AsString() == "hands"); if (g == null) return; Fingers(g, i); if (_twin.TryGetValue(g, out var t)) Fingers(t, i);
    }
    void Fingers(MeshInstance3D g, int i) { var s = i == 0 ? "_l" : "_r"; for (int n = 0; n < g.GetBlendShapeCount(); n++) { var name = ((ArrayMesh)g.Mesh).GetBlendShapeName(n).ToString(); if (name.EndsWith(s)) g.SetBlendShapeValue(n, name == (_suit ? "grip" : _way[i]) + s ? _closed[i] : 0); } }
}
