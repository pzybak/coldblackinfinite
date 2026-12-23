using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The small notice when the sensors chart something nobody has: a new system on arrival, a world scanned in passing or surveyed on the ground, a system put on everyone's chart under your name. The pop-up of the approved mockup: an amber card at the top centre with a four-pointed star, what happened in small capitals, the name, and for a new system how many worlds it has. It drops in, holds a moment and fades; several at once wait their turn, worlds seen together share one card. The standing pop-ups beside it are in HudPops.cs.</summary>
public partial class Hud
{
    readonly List<(string head, string name, string sub, double len)> _found = new(); double _foundAt = -99;
    /// <summary>Queues a notice: kind 0 an uncharted system, 1 a world scanned, 2 a world surveyed on the ground, 3 a system charted under your name, 4 something picked up near on arrival, 5 a lost probe's data cache read, 6 a detail scan of a world taken at the sensor station.</summary>
    public void Found(int kind, string name)
    {
        string head = kind switch { 0 => "NEW SYSTEM SURVEYED", 1 => "WORLD SCANNED", 2 => "GROUND SURVEYED", 4 => "SIGNAL DETECTED", 5 => "DATA CACHE READ", 6 => "DETAIL SCAN", _ => "FIRST TO CHART" }; double len = kind is 1 or 2 ? 2.6 : 4.2;
        string sub = ""; if (kind == 0 && M.W is { } w) { int n = w.Sys.Bodies.Count(b => b.Kind != BodyKind.Star); sub = $"{n} world{(n == 1 ? "" : "s")} · uncharted"; }
        int at = _found.FindIndex(f => f.head == head && kind is 1 or 2); if (at > 0 || at == 0 && _now - _foundAt < 0.4) { _found[at] = (head, _found[at].name + ", " + name, "", len); return; }
        if (_found.Count == 0) _foundAt = _now; _found.Add((head, name, sub, len));
    }
    /// <summary>Called from the HUD's drawing: the notice at the top centre, and the standing cards at the right.</summary>
    void DrawFound(float W)
    {
        DrawPops(W); if (_found.Count == 0) return; double t = _now - _foundAt; var (head, name, sub, len) = _found[0]; if (t > len) { _found.RemoveAt(0); _foundAt = _now; return; }
        float a = (float)Math.Clamp(Math.Min(t / 0.25, (len - t) / 0.6), 0, 1), drop = (float)(1 - Math.Clamp(t / 0.3, 0, 1)); drop *= drop;
        var fh = Ux.Wide(10, 0.2f); var fn = Ux.Semi; var fs = Ux.Reg;
        float tw = Math.Max(fh.GetStringSize(head, HorizontalAlignment.Left, -1, 10).X, Math.Max(fn.GetStringSize(name, HorizontalAlignment.Left, -1, 19).X, fs.GetStringSize(sub, HorizontalAlignment.Left, -1, 13).X));
        float w = Math.Max(504, tw + 22 + 30 + 16 + 44), h = sub != "" ? 100 : 80, x = Mathf.Round(W / 2 - w / 2), y = Mathf.Round(150 - drop * 18); var r = new Rect2(x, y, w, h);
        Ux.Box(GetCanvasItem(), r, new CutBox { Grad = true, Fill = new(30 / 255f, 24 / 255f, 12 / 255f, 0.9f * a), Fill2 = new(12 / 255f, 10 / 255f, 6 / 255f, 0.94f * a), Edge = Ux.A(Ux.Amber, 0.55f * a), Glow = Ux.A(Ux.Amber, 0.5f * a), GlowR = 22 });
        float glint = (float)Math.Clamp(1 - t / 0.9, 0, 1); if (glint > 0) Ux.Box(GetCanvasItem(), r, new CutBox { Edge = Ux.A(Ux.Light, 0.35f * glint * glint * a) });
        var c = new Vector2(x + 22 + 15, y + h / 2); for (int i = 8; i >= 1; i--) DrawCircle(c, 3 + i * 2.2f, Ux.A(new Color("ffc878"), 0.05f * a));
        UxIcons2.Add(); DrawTextureRect(Ux.Glyph("spark"), new(c - new Vector2(15, 15), new(30, 30)), false, new Color(new Color("ffe2a8"), a));
        float tx = x + 22 + 30 + 16, ty = y + (h - (sub != "" ? 68 : 46)) / 2;
        DrawString(fh, new(tx, ty + fh.GetAscent(10) + 3), head, HorizontalAlignment.Left, -1, 10, Ux.A(Ux.Amber, a));
        DrawString(fn, new(tx, ty + 18 + fn.GetAscent(19)), name, HorizontalAlignment.Left, -1, 19, Ux.A(Ux.Strong, a));
        if (sub != "") DrawString(fs, new(tx, ty + 48 + fs.GetAscent(13)), sub, HorizontalAlignment.Left, -1, 13, Ux.A(Ux.Muted, a));
    }
}
