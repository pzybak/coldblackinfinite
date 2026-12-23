using Godot;
namespace ColdBlack.Client;

/// <summary>The fall into the Anchor, as the crew see it: about 24 seconds from the moment the ship is past the point of no return (the sim has lost her then, <see cref="ColdBlack.Sim.World.HoleStep"/>) to the end, played from wherever each of them was aboard, then the death screen.
/// Pure presentation: nothing here goes back to the world. Its schedule is a function of the time since it began, so every crewmate's screen shows the same moment, and the pictures can hold any moment still (<see cref="Hold"/>).
/// The geometry follows what physics suggests for an eye hovering ever closer to the horizon (the shadow swelling round the ship, the photon ring sweeping past at 1.5 rs, the outside universe closing into a bright, blueshifted circle overhead, its clock racing),
/// compressed in time: the plunge from the last stable orbit takes the better part of two minutes, and the crossing to the end the 26 seconds a real fall into four million suns would leave. Past the horizon it is an artist's rendition.</summary>
public sealed class Fall
{
    /// <summary>The whole sequence (s), the crossing of the horizon, and how long a later viewing must run before it can be skipped. The first viewing on this machine is never skipped.</summary>
    public const float Len = 24, Cross = 10, SkipAfter = 10;
    /// <summary>How long the ship takes to swing from where she was pointing when she was lost onto the edge of the shadow; when she turns on from following the edge to the way out; and how the disc's band crosses the window (radians from level).</summary>
    public const float Settle = 2.5f, TurnFrom = 6.5f, TurnTo = 10.5f, Roll = 1.1f;
    /// <summary>When the circle overhead is drawn out by the tide into a thread, when it has gone out to a point, and when that point is gone.</summary>
    public const float Tide = 17, Out = 19.6f, Dark = 23.2f;
    /// <summary>The hull creaking under the tide: when, and how hard (shared by the shake of the eye and the score).</summary>
    public static readonly (float t, float k)[] Creaks = { (2.2f, 0.25f), (5.6f, 0.35f), (8.1f, 0.3f), (10.4f, 0.5f), (12.6f, 0.45f), (14.1f, 0.6f), (15.3f, 0.55f), (16.2f, 0.8f), (16.8f, 0.7f), (17.6f, 1f), (18.3f, 0.9f), (18.9f, 1f) };

    public bool On; public float T; bool _skippable;
    /// <summary>Pictures set the moment shown; null lets it run.</summary>
    public float? Hold;
    /// <summary>Where the eye was the moment she was lost, in the ship's axes; the way out of the well and the disc's axis then, in the same axes; and how far from the hole she was (rs).</summary>
    public Transform3D Eye; public Vector3 Out0, Axis0; public float R0 = 3;
    /// <summary>The outside's clock as the eye sees it (s), racing as the eye nears the horizon; the outside sky's turn about the way out (radians).</summary>
    public float Clock, Spin;

    public void Begin(Transform3D eye, Vector3 outward, Vector3 axis, float r0, bool seen) { On = true; T = 0; Eye = eye; Out0 = outward.Normalized(); Axis0 = axis.Normalized(); R0 = Mathf.Clamp(r0, 1.02f, 3.5f); Clock = 0; Spin = 0; _skippable = seen; }
    /// <summary>Moves the sequence on; true once it is over.</summary>
    public bool Step(float dt)
    {
        if (!On) return false; float was = T; T = Hold ?? T + dt; if (Hold != null) { Clock = 0; Spin = 0; for (float t = 0; t < T; t += 1 / 30f) Run(1 / 30f, t); } else Run(T - was, T); return Hold == null && T >= Len;
    }
    void Run(float dt, float t) { float g = Blue(t); Clock += dt * 4 * g; Spin += dt * 0.012f * (g - 1) * (g - 1); }
    /// <summary>A later viewing may be cut short after <see cref="SkipAfter"/>: true if it was.</summary>
    public bool Skip() => _skippable && T >= SkipAfter;

    /// <summary>The eye's distance from the hole (rs): down from where she was lost to just over the horizon at the crossing, quickly at first.</summary>
    public float R(float t) { float u = Mathf.Clamp(t / Cross, 0, 1); return 1.01f + (R0 - 1.01f) * (1 - u) * (1 - u); }
    /// <summary>The blueshift of light falling in from outside to an eye hovering there, 1/√(1 − 1/r), and past the horizon the squeeze on top of it.</summary>
    public float Blue(float t) => 1 / Mathf.Sqrt(Mathf.Max(1 - 1 / R(t), 1e-4f)) / Mathf.Lerp(1, Squeeze(t), 0.5f);
    /// <summary>Past the horizon, how much of the picture's width about the way out is left: all of it at the crossing, down to a point at the end.</summary>
    public float Squeeze(float t) { if (t <= Cross) return 1; float s = Mathf.Exp(-(t - Cross) / 3.4f); if (t > Out) s *= Mathf.Exp(-(t - Out) * 3); return Mathf.Max(s, 0.0005f); }
    /// <summary>The tide drawing the last light out into a thread, 0 to 1 and back to nothing as it goes out.</summary>
    public float Stretch(float t) { float a = Mathf.SmoothStep(Tide, Out - 0.4f, t); float b = 1 - Mathf.SmoothStep(Out - 0.4f, Out + 0.5f, t); return a * b; }
    /// <summary>How far the ship has turned over, 0 to 1.</summary>
    public float Turn(float t) => Mathf.SmoothStep(TurnFrom, TurnTo, t);
    /// <summary>The angle from the hole to the edge of its shadow as the eye sees it (radians): 45 degrees at the last stable orbit, a right angle at the photon sphere, nearly all the sky at the horizon.</summary>
    public float Shadow(float t) { float r = R(t), esc = Mathf.Clamp(2.598f * Mathf.Sqrt(Mathf.Max(1 - 1 / r, 0)) / r, 0, 1); return r >= 1.5f ? Mathf.Asin(esc) : Mathf.Pi - Mathf.Asin(esc); }
    /// <summary>The light as a whole: full until the light goes out, then the last point fading.</summary>
    public float Gain(float t) => t < Out ? 1 : Mathf.Lerp(1, 0.0f, Mathf.SmoothStep(Out, Out + 0.6f, t));
    /// <summary>The last point of light at the way out: there as the thread goes, fading into the dark.</summary>
    public float Spark(float t) => t < Out - 0.3f ? 0 : Mathf.SmoothStep(Out - 0.3f, Out + 0.2f, t) * (1 - Mathf.SmoothStep(Out + 0.6f, Dark, t)) * 6;
    /// <summary>The ship's own power as the tide works on her: steady, flickering at the creaks past the horizon, failing at the hardest and out for the last of the light.</summary>
    public float Power(float t)
    {
        static float Flick(float t, float a, float len) => t < a || t > a + len ? 1 : (Mathf.Sin(t * 71) * Mathf.Sin(t * 23 + 1) > 0.1f ? 0.15f : 1);
        if (t >= 16.35f) return 0; return Flick(t, 12.6f, 0.5f) * Flick(t, 14.1f, 0.45f) * Flick(t, 15.3f, 0.4f) * (t > 14.55f ? 0.55f : 1) * Flick(t, 16.2f, 0.15f);
    }
    /// <summary>The picture's own fade at the very end, after the point is gone.</summary>
    public float Fade(float t) => Mathf.SmoothStep(Dark, Len, t);

    /// <summary>The turn of everything outside relative to the ship (in her axes). From as she was lost she swings over a moment onto the edge of the shadow, its rim just above the middle of the window and the disc's band across it;
    /// she follows that edge as the shadow swells round her, nose rising out of the well (the tide holds a long body along the fall), and comes round to the way out, a little above the middle of the window, as the circle closes.</summary>
    public Quaternion Tumble(float t)
    {
        float beta = Mathf.Lerp(Mathf.Min(Shadow(t) - 0.2f, Mathf.Pi - 0.12f), Mathf.Pi - 0.12f, Turn(t)); var h0 = -Out0; float c = h0.Dot(Axis0);
        // where the hole and the disc's axis are to be, in the eye's own axes: the hole below the middle by beta, the band rolled across
        var aperp = new Vector3(Mathf.Sin(Roll), Mathf.Cos(Roll), 0) * Mathf.Sqrt(Mathf.Max(1 - c * c, 0)); var pitch = new Basis(Vector3.Right, -beta);
        var hT = Eye.Basis * (pitch * new Vector3(0, 0, -1)); var aT = Eye.Basis * (pitch * (aperp + new Vector3(0, 0, -1) * c));
        static Basis Frame(Vector3 h, Vector3 a) { var p = (a - h * h.Dot(a)).Normalized(); return new Basis(h, p, h.Cross(p)); }
        var m = (Frame(hT, aT) * Frame(h0, Axis0).Inverse()).GetRotationQuaternion().Normalized(); return Quaternion.Identity.Slerp(m, Mathf.SmoothStep(0, Settle, t));
    }
    /// <summary>The eye: held where it was, shaken by each creak of the hull, pressed back a little by the turn.</summary>
    public Transform3D Camera(float t)
    {
        var e = Eye; float shake = 0; foreach (var (ct, k) in Creaks) { float d = t - ct; if (d >= 0 && d < 1.2f) shake += k * Mathf.Exp(-d * 4) * (1 - d / 1.2f); }
        float n1 = Mathf.Sin(t * 37.1f) + Mathf.Sin(t * 23.7f + 1.3f), n2 = Mathf.Sin(t * 41.3f + 2.1f) + Mathf.Sin(t * 29.1f), n3 = Mathf.Sin(t * 31.7f + 0.7f);
        var q = new Quaternion(Vector3.Right, (n1 * 0.004f + Mathf.Sin(Mathf.Pi * Turn(t)) * 0.02f) * (1 + shake * 2)) * new Quaternion(Vector3.Up, n2 * 0.003f * (1 + shake * 2)) * new Quaternion(Vector3.Back, n3 * 0.004f * shake);
        e.Basis = e.Basis * new Basis(q); e.Origin += e.Basis * new Vector3(n2, n1, 0) * 0.004f * shake; return e;
    }
}
