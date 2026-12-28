using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Someone who works on a station: a <see cref="Figure"/> dressed for the job (sim/Trades.cs), standing as the job has them stand, with what they hold (art/staff.py). They breathe, shift their weight, work with their hands, look about, and turn their head to whoever comes near.</summary>
public partial class Person : Node3D
{
    Figure _f = null!; Trade _trade = null!; float _ph, _yaw, _pitch, _t, _next, _idle, _side, _owed; bool _far, _long; Rng _r; Node3D? _held; Stand _s = null!; int _turn;
    /// <summary>A way to stand. The wrists' places are as if the person were at the origin looking along -z; the elbows point the way E says. Roll turns the hands over, from thumbs up to palms down.</summary>
    record Stand(Vector3 L, Vector3 R, Vector3 E, float Lean = 0.02f, float Roll = 0, float Nod = -0.05f, float Wide = 0.05f, Vector3 Grip = default, float Busy = 0);
    static readonly Dictionary<string, Stand> Ways = new()
    {
        ["rest"] = new(new(-0.3f, 0.86f, -0.03f), new(0.3f, 0.86f, -0.03f), new(1, -0.2f, 0.8f)),
        ["belt"] = new(new(-0.18f, 1.02f, -0.15f), new(0.18f, 1.02f, -0.15f), new(1, 0, 0.35f), Wide: 0.08f, Roll: 0.5f),
        ["back"] = new(new(-0.07f, 0.97f, 0.2f), new(0.07f, 0.95f, 0.21f), new(1, 0, 0.6f), Wide: 0.1f, Lean: -0.01f, Nod: 0),
        ["clasp"] = new(new(-0.07f, 1.0f, -0.24f), new(0.07f, 0.99f, -0.25f), new(1, -0.1f, 0.4f), Roll: 0.5f),
        ["pad"] = new(new(-0.15f, 1.14f, -0.26f), new(0.15f, 1.14f, -0.26f), new(1, -0.8f, 0.3f), Nod: -0.3f, Grip: new(0, 1.2f, -0.35f)),
        ["counter"] = new(new(-0.27f, 1.09f, -0.33f), new(0.27f, 1.09f, -0.33f), new(1, -0.2f, 0.5f), Lean: 0.1f, Roll: 1.2f, Busy: 0.05f),
        ["mug"] = new(new(-0.27f, 1.08f, -0.3f), new(0.2f, 1.12f, -0.27f), new(1, -0.6f, 0.4f), Lean: 0.06f, Roll: 0.2f, Grip: new(0.17f, 1.13f, -0.37f)),
        ["rod"] = new(new(-0.22f, 1.17f, -0.36f), new(0.17f, 0.98f, -0.22f), new(1, -0.5f, 0.4f), Lean: 0.05f, Wide: 0.09f, Grip: new(0.12f, 0.99f, -0.3f), Busy: 0.015f),
        ["tray"] = new(new(-0.2f, 1.05f, -0.27f), new(0.2f, 1.05f, -0.27f), new(1, -0.9f, 0.4f), Nod: -0.2f, Grip: new(0, 1.02f, -0.37f)),
        ["work"] = new(new(-0.16f, 1.12f, -0.32f), new(0.16f, 1.14f, -0.3f), new(1, -0.7f, 0.3f), Lean: 0.05f, Nod: -0.25f, Wide: 0.08f, Grip: new(0.14f, 1.15f, -0.39f), Busy: 0.035f),
        ["spray"] = new(new(-0.3f, 0.88f, -0.06f), new(0.19f, 1.2f, -0.4f), new(1, -0.7f, 0.4f), Wide: 0.08f, Grip: new(0.18f, 1.22f, -0.49f), Busy: 0.06f),
        ["asleep"] = new(new(-0.1f, 1.13f, -0.2f), new(0.1f, 1.17f, -0.21f), new(1, -0.5f, 0.2f), Lean: 0.08f, Nod: -0.62f, Roll: 0.6f),
    };
    /// <summary>Everybody standing about in the stations now drawn: the crowd one hears is counted from them.</summary>
    public static readonly HashSet<Person> All = new();
    public override void _EnterTree() => All.Add(this); public override void _ExitTree() => All.Remove(this);
    public static Person Make(string job, Style look, ulong seed)
    {
        var p = new Person { _trade = Trades.Of(job), _r = new Rng(seed) }; p._s = Ways[p._trade.Stands]; p._long = look[Sty.Top] is 4 or 5 or 11;   /* a long coat keeps the legs together */ p._f = new Figure(p, false, look); p._f.Root.Scale = Vector3.One * p._f.Size; p._ph = (float)p._r.Range(0, 20); p._side = p._r.Chance(50) ? 1 : -1; p._turn = p._r.Int(0, 3) is var k ? (int)k : 0;
        if (p._trade.Holds != "") { p._held = Models.Make(p._trade.Holds); p._f.Root.AddChild(p._held); } p.Set(0); return p;
    }
    /// <summary>Puts the arm so that its wrist is at w, in the body's axes, with the elbow out to e.</summary>
    void Reach(int i, Vector3 w, Vector3 e, float roll)
    {
        var a = _f.Fore[i].Position; var f = _f.Palm / 1.33f; if (i == 0) f.X = -f.X; float la = a.Length(), lf = f.Length(); var s = _f.Arm[i].Position; var d = w - s; float len = Mathf.Clamp(d.Length(), 0.1f, (la + lf) * 0.998f); d = d.Normalized(); float x = (la * la - lf * lf + len * len) / (2 * len), h = Mathf.Sqrt(Mathf.Max(la * la - x * x, 0)); var up = (e - d * e.Dot(d)).Normalized(); var at = d * x + up * h; var u = at.Normalized(); var v = (d * len - at).Normalized();
        // both halves of the arm turn about the elbow's hinge, square to the plane they lie in
        var hinge = u.Cross(v); hinge = hinge.Length() < 1e-3f ? Vector3.Right : hinge.Normalized(); Quaternion Along(Vector3 y, Vector3 rest) => new Basis(hinge, -y, hinge.Cross(-y)).Orthonormalized().GetRotationQuaternion() * new Quaternion(rest.Normalized(), Vector3.Down);
        var qa = Along(u, a); var qf = new Quaternion(v, (i == 0 ? 1 : -1) * roll) * Along(v, f); _f.Arm[i].Quaternion = qa; _f.Fore[i].Quaternion = qa.Inverse() * qf;
    }
    void Set(float dt)
    {
        float b = Mathf.Sin(_t * 1.5f + _ph), sway = Mathf.Sin(_t * 0.37f + _ph * 2), roll = 0.02f * _side + 0.008f * sway; bool asleep = _trade.Stands == "asleep"; if (asleep) sway *= 2.5f; var f = _f;
        // the weight on one leg, the other knee a little bent
        float[] th = new float[2], sh = new float[2]; for (int i = 0; i < 2; i++) { bool rests = i == (_side > 0 ? 0 : 1); float k = _long ? 0.25f : 1; th[i] = rests ? 0.13f * k : 0.02f; sh[i] = rests ? -0.2f * k : -0.05f; }
        float hips = f.Sole + f.Up * Mathf.Cos(0.02f) + f.Low * Mathf.Cos(-0.03f) - 0.006f, lean = _s.Lean - 0.006f * b; f.Hips.Position = new(0.012f * _side + 0.006f * sway, hips, 0); f.Hips.Rotation = new(-lean, 0, roll);
        for (int i = 0; i < 2; i++) { float q = i == 0 ? -1 : 1; f.Thigh[i].Rotation = new(th[i] + lean, -q * 0.12f, q * (_long ? 0.02f : _s.Wide) - roll); f.Shin[i].Rotation = new(sh[i], 0, 0); }
        f.Head.Rotation = new(_pitch + lean + 0.008f * b, _yaw, -_yaw * 0.06f - roll); f.Pose();   /* the shoulders have to be where they will be before the arms reach */
        float work = _s.Busy * Mathf.Sin(_t * 2.1f + _ph) * Mathf.Clamp(Mathf.Sin(_t * 0.31f + _ph) * 3 + 1, 0, 1); var move = new Vector3(work, 0.3f * work, 0.4f * work) + new Vector3(0, 0.003f * b, 0); var inv = f.Hips.Transform.AffineInverse();
        Reach(0, inv * (_s.L + move * (_trade.Stands is "spray" ? 0 : 1)), inv.Basis * (_s.E with { X = -_s.E.X }), _s.Roll); Reach(1, inv * (_s.R + move), inv.Basis * _s.E, _s.Roll); if (_held != null) _held.Position = _s.Grip + move; f.Pose();
    }
    /// <summary>eye is where the visitor's eyes are, in the same axes as this person's position. Null when nobody is about.</summary>
    public void Move(float dt, Vector3? eye)
    {
        _t += dt; _owed += dt; float far = 0; bool asleep = _trade.Stands == "asleep"; if (GetViewport()?.GetCamera3D() is { } cam) far = cam.GlobalPosition.DistanceTo(GlobalPosition); bool rough = Avatar.ForceFar || (_far ? far > 16 : far > 18); if (rough != _far) { _far = rough; _f.Far(rough); if (_held != null) _held.Visible = far < 40; }
        int every = far < 9 ? 1 : far < 18 ? 2 : 6; if (++_turn % every != 0) return; dt = _owed; _owed = 0; float want = 0, tip = _s.Nod; bool see = false;
        if (eye is { } e && !asleep) { var d = Transform.AffineInverse() * e - new Vector3(0, 1.64f * _f.Size, 0); float away = d.Length(), a = Mathf.Atan2(-d.X, -d.Z); if (away < 3.6f && Mathf.Abs(a) < 1.9f) { see = true; want = Mathf.Clamp(a, -1.15f, 1.15f); tip = Mathf.Clamp(Mathf.Atan2(d.Y, new Vector2(d.X, d.Z).Length()), -0.45f, 0.3f); } }
        if (!see && !asleep) { if (_t > _next) { _next = _t + (float)_r.Range(2.5, 8); _idle = _r.Chance(45) ? 0 : (float)_r.Range(-0.6, 0.6); } want = _idle; if (_idle != 0) tip *= 0.3f; } if (asleep) tip += 0.05f * Mathf.Sin(_t * 0.4f);
        float k = 1 - Mathf.Exp(-dt * (see ? 5 : 2.2f)); _yaw += (want - _yaw) * k; _pitch += (tip - _pitch) * k; Set(dt);
    }
}
