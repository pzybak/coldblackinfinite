using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The small notice when the sensors chart something nobody has: a new system on arrival, a world scanned in passing or surveyed on the ground, a system put on everyone's chart under your name. Brief and quiet, since it comes often: a card that drops in at the top, holds a moment and fades; several at once wait their turn, worlds seen together share one card.</summary>
public partial class Hud
{
    readonly List<(string head, string name, double len)> _found = new(); double _foundAt = -99;
    /// <summary>Queues a notice: kind 0 an uncharted system, 1 a world scanned, 2 a world surveyed on the ground, 3 a system charted under your name, 4 something picked up near on arrival, 5 a lost probe's data cache read, 6 a detail scan of a world taken at the sensor station.</summary>
    public void Found(int kind, string name)
    {
        string head = kind switch { 0 => "UNCHARTED SYSTEM", 1 => "WORLD SCANNED", 2 => "GROUND SURVEYED", 4 => "SIGNAL DETECTED", 5 => "DATA CACHE READ", 6 => "DETAIL SCAN", _ => "FIRST TO CHART" }; double len = kind is 1 or 2 ? 2.6 : 4.2;
        int at = _found.FindIndex(f => f.head == head && kind is 1 or 2); if (at > 0 || at == 0 && _now - _foundAt < 0.4) { _found[at] = (head, _found[at].name + ", " + name, len); return; }
        if (_found.Count == 0) _foundAt = _now; _found.Add((head, name, len));
    }
    void DrawFound(float W)
    {
        if (_found.Count == 0) return; double t = _now - _foundAt; var (head, name, len) = _found[0]; if (t > len) { _found.RemoveAt(0); _foundAt = _now; return; }
        float a = (float)Math.Clamp(Math.Min(t / 0.25, (len - t) / 0.6), 0, 1), drop = (float)(1 - Math.Clamp(t / 0.3, 0, 1)); drop *= drop;
        bool big = head is "UNCHARTED SYSTEM" or "FIRST TO CHART"; int ns = big ? 22 : 17; var nw = F.GetStringSize(name, HorizontalAlignment.Left, -1, Z(ns)).X; float w = Math.Max(nw, F.GetStringSize(head, HorizontalAlignment.Left, -1, Z(11)).X) + 44, h = big ? 64 : 54, x = W / 2 - w / 2, y = 92 - drop * 18;
        DrawRect(new(x, y, w, h), new Color(0.02f, 0.03f, 0.035f, 0.66f * a)); DrawRect(new(x, y + h - 2, w * (float)Math.Clamp(1 - t / len, 0, 1), 2), new Color(Cyan, 0.7f * a));
        float glint = (float)Math.Clamp(1 - t / 0.9, 0, 1); DrawRect(new(x, y, w, h), new Color(Cyan, 0.18f * glint * glint * a), false, 1.5f);
        T(new(x + 22, y + 22), head, 11, new Color(Cyan, a)); T(new(x + 22, y + (big ? 52 : 44)), name, ns, new Color(Ink, a));
    }
}
