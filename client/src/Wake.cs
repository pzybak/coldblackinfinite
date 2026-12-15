using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The first seconds of a new life: dark and muffled, a voice on the radio, then eyes that open, close and open again. Looking about comes back before moving does.</summary>
public partial class Wake : Control
{
    /// <summary>Seconds since waking began, or below zero when there is nothing to wake from.</summary>
    public float T = -1;
    public const float Look = 6.2f, Move = 10.5f;
    /// <summary>How far open the eyes are, 0 to 1, over the first ten seconds.</summary>
    public float Open => T < 0 ? 1 : Key(T, (0, 0), (5.2f, 0), (6.4f, 0.35f), (6.9f, 0.04f), (8.3f, 0.72f), (8.65f, 0.32f), (10.4f, 1));
    /// <summary>How much of the world is heard: next to nothing at first, as if through water.</summary>
    public float Ears => T < 0 ? 1 : Key(T, (0, 0.04f), (3, 0.08f), (7.5f, 0.35f), (11, 1));
    public bool Busy => T >= 0 && T < Move;
    static float Key(float t, params (float t, float v)[] k) { if (t <= k[0].t) return k[0].v; for (int i = 1; i < k.Length; i++) if (t <= k[i].t) { float a = (t - k[i - 1].t) / (k[i].t - k[i - 1].t); return Mathf.Lerp(k[i - 1].v, k[i].v, a * a * (3 - 2 * a)); } return k[^1].v; }
    public override void _Ready() { SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect); MouseFilter = MouseFilterEnum.Ignore; }
    public void Step(float dt) { if (T < 0) return; T += dt; if (T > 14) T = -1; QueueRedraw(); }
    public override void _Draw()
    {
        if (T < 0) return; float o = Open, W = Size.X, H = Size.Y; if (o >= 0.97f) return; const int N = 32; float feather = H * 0.16f;
        // two lids, curved like lids are, their edges soft
        foreach (int side in new[] { -1, 1 })
        {
            var solid = new Vector2[N + 3]; var band = new List<Vector2>(); var cols = new List<Color>();
            for (int i = 0; i <= N; i++)
            {
                float x = W * i / N, u = (x - W / 2) / (W / 2), arc = (1 - u * u) * H * 0.07f * o; float edge = H / 2 * (1 - o) - arc + feather * 0.5f * (1 - o);
                edge = Mathf.Max(edge, 0); float y = side < 0 ? edge : H - edge; solid[i] = new(x, y); band.Add(new(x, y)); cols.Add(Colors.Black);
            }
            for (int i = N; i >= 0; i--) { var e = band[i]; band.Add(new(e.X, e.Y - side * feather)); cols.Add(new Color(0, 0, 0, 0)); }
            solid[N + 1] = new(W, side < 0 ? -2 : H + 2); solid[N + 2] = new(0, side < 0 ? -2 : H + 2);
            DrawColoredPolygon(solid, Colors.Black); DrawPolygon(band.ToArray(), cols.ToArray());
        }
        if (o < 0.02f) DrawRect(new(0, 0, W, H), Colors.Black);
    }
}
