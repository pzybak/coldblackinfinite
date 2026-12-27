using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The hit mark: four short strokes round the crosshair and a tick in the ear when a round of the player's own finds somebody, or a gun of the ship they are in finds another ship. White for a hit, amber for one that tells (a head, or plating rather than shield), red and lower for the last one.</summary>
public partial class Hud
{
    double _hitAt = -9; int _hitKind;
    /// <summary>A shot of the player's landed: 0 a hit, 1 a hit that tells, 2 the one that finished them. Soft for a shield's glimmer.</summary>
    public void Struck(int kind, bool soft = false)
    {
        bool again = _now - _hitAt < 0.06; _hitKind = again ? Math.Max(kind, _hitKind) : kind; _hitAt = _now; if (again && kind < 2) return;   /* several rounds in one moment are one tick */
        M.Snd.Play(kind == 2 ? "hitdown" : "hitmark", soft ? 0.3f : 0.55f, kind == 1 ? 1.25f : 1, true);
    }
    void HitMark(float W, float H)
    {
        float t = (float)(_now - _hitAt), last = _hitKind == 2 ? 0.45f : 0.22f; if (t < 0 || t > last) return; float k = 1 - t / last, from = 9 + (1 - k) * 4, len = _hitKind == 2 ? 13 : 9;
        var c = (_hitKind switch { 0 => Strong, 1 => Lit, _ => Red }) with { A = Mathf.Min(1, k * 1.6f) }; var mid = new Vector2(W, H) / 2;
        foreach (var d in new[] { new Vector2(1, 1), new(-1, 1), new(1, -1), new(-1, -1) }) { var n = d.Normalized(); DrawLine(mid + n * from, mid + n * (from + len), new Color(0, 0, 0, c.A * 0.5f), 4.5f, true); DrawLine(mid + n * from, mid + n * (from + len), c, 2.4f, true); }
    }
}
