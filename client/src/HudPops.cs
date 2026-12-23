using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Standing changes in the moment: a small card slides in at the top right for each faction whose standing moved, with its mark, its name, ▲ or ▼ and by how much, the reason the simulation gave, and a short bar showing the move; when the step changes it says "NOW TRUSTED" in the step's colour instead of the bar. Several stack, newest at the bottom; each holds a few seconds and fades. Read straight off the player's standing (<see cref="Civic"/>), whose last cause the simulation keeps.</summary>
public partial class Hud
{
    sealed class Pop { public string Faction = "", Why = ""; public double From, To, Born; public float Y = -1; }
    readonly List<Pop> _pops = new(); readonly Dictionary<string, double> _repWas = new(); Player? _repOf;
    const double PopLife = 5.5; const float PopW = 432;

    /// <summary>Compares each faction's standing with the last frame's and puts up a card for each change (adding to one still showing for the same faction).</summary>
    void WatchStanding()
    {
        var p = M.P; if (Baseline()) return;
        foreach (var (f, v) in p.Civic.Rep)
        {
            double was = _repWas.GetValueOrDefault(f); if (Math.Abs(v - was) < 0.5) continue; _repWas[f] = v;
            var why = p.Civic.Last.GetValueOrDefault(f, ""); int k = why.IndexOf(" for "); why = k >= 0 ? why[(k + 5)..] : ""; if (why.Length > 0) why = char.ToUpper(why[0]) + why[1..];
            var old = _pops.FirstOrDefault(x => x.Faction == f && _now - x.Born < PopLife - 1); if (old != null) { old.To = v; old.Why = why; old.Born = _now; } else _pops.Add(new Pop { Faction = f, From = was, To = v, Why = why, Born = _now });
        }
        _pops.RemoveAll(x => _now - x.Born > PopLife); while (_pops.Count > 4) _pops.RemoveAt(0);
    }
    /// <summary>A new player (a game loaded or joined): their standing as it is now is the start, and no card is shown for it. True if it was new.</summary>
    bool Baseline() { var p = M.P; if (p == _repOf) return false; _repOf = p; _repWas.Clear(); foreach (var (k, v) in p.Civic.Rep) _repWas[k] = v; _pops.Clear(); return true; }
    /// <summary>Shows a standing change put up by hand (the screenshot tour).</summary>
    public void PopStanding(string faction, double from, double to, string why) { Baseline(); _pops.Add(new Pop { Faction = faction, From = from, To = to, Why = why, Born = _now }); }

    void DrawPops(float W)
    {
        if (M.W == null) return; WatchStanding(); if (_pops.Count == 0) return; UxIcons2.Add();
        float top = 110; foreach (var m in _msg) if (_now - m.at < 8) top = Math.Max(top, 40 + 24 * _msg.Count(x => _now - x.at < 8) + 12);   /* below any message lines at the right */
        float y = top;
        foreach (var p in _pops)
        {
            double t = _now - p.Born; float a = (float)Math.Clamp(Math.Min(t / 0.2, (PopLife - t) / 0.6), 0, 1), slide = (float)Math.Pow(1 - Math.Clamp(t / 0.28, 0, 1), 3) * 60;
            var was = Civ.Step(p.From); var now = Civ.Step(p.To); bool step = was != now, up = p.To > p.From; float h = step ? 96 : 88;
            if (p.Y < 0) p.Y = y; p.Y = Mathf.Lerp(p.Y, y, 0.25f); var r = new Rect2(Mathf.Round(W - 28 - PopW + slide), Mathf.Round(p.Y), PopW, h); DrawCard(r, p, a, up, step, now); y += h + 10;
        }
    }
    void DrawCard(Rect2 r, Pop p, float a, bool up, bool step, Standing now)
    {
        var ci = GetCanvasItem(); Color A(Color c, float k = 1) => new(c, c.A * k * a);
        Ux.Box(ci, r, new CutBox { Grad = true, Fill = new(17 / 255f, 23 / 255f, 31 / 255f, 0.92f * a), Fill2 = new(8 / 255f, 11 / 255f, 15 / 255f, 0.94f * a), Edge = A(Ux.Edge) });
        var dir = up ? Ux.Good : Ux.Bad; DrawRect(new(r.Position.X, r.Position.Y + Ux.ItemCut, 3, r.Size.Y - Ux.ItemCut), A(dir));
        float x = r.Position.X + 16, cy = r.Position.Y + r.Size.Y / 2; var tile = new Rect2(x, cy - 21, 42, 42);
        Ux.Box(ci, tile, new CutBox { Fill = A(Ux.Inset), Edge = A(Ux.Line) }); DrawTextureRect(Ui.Mark(p.Faction), new(tile.Position + new Vector2(8, 8), new(26, 26)), false, new Color(1, 1, 1, a));
        float tx = x + 42 + 14, tw = r.End.X - 18 - tx, ty = r.Position.Y + 14; var f16 = Ux.Reg; var f17 = Ux.Semi;
        DrawString(f16, new(tx, ty + f16.GetAscent(16) + 2), p.Faction, HorizontalAlignment.Left, -1, 16, A(Ux.Strong));
        var amt = $"{Math.Abs(p.To - p.From):0}"; float aw = f17.GetStringSize(amt, HorizontalAlignment.Left, -1, 17).X; DrawString(f17, new(r.End.X - 18 - aw, ty + f17.GetAscent(17) + 1), amt, HorizontalAlignment.Left, -1, 17, A(dir));
        DrawTextureRect(Ux.Glyph(up ? "up" : "down", 3), new(r.End.X - 18 - aw - 16, ty + 8, 12, 12), false, A(dir));
        float ry = ty + 28 + (step ? -2 : 0); if (p.Why != "") DrawString(f16, new(tx, ry + f16.GetAscent(13)), Clip(p.Why, f16, 13, tw), HorizontalAlignment.Left, -1, 13, A(Ux.Muted));
        if (step)
        {
            var sc = now switch { Standing.Hostile => Ux.Bad, Standing.Distrusted => Ux.Hot, Standing.Trusted => Ux.Good, Standing.Honoured => new("9fe0bd"), _ => Ux.Sub }; var fw = Ux.Wide(10, 0.16f);
            DrawString(fw, new(tx, ry + 25 + fw.GetAscent(10)), "NOW " + Civ.Word(now).ToUpperInvariant(), HorizontalAlignment.Left, -1, 10, A(sc));
        }
        else
        {   // the bar: -100 to 100, filled from the middle to where it was, the move lit
            float by = ry + 26, bw = tw; DrawRect(new(tx, by, bw, 4), A(Ux.Well)); float X(double v) => tx + bw * (float)((Math.Clamp(v, Civ.Least, Civ.Most) - Civ.Least) / (Civ.Most - Civ.Least)); float mid = X(0), f = X(p.From), t = X(p.To);
            var col = p.To >= 0 ? Ux.Good : Ux.Bad; DrawRect(new(Math.Min(mid, f), by, Math.Abs(f - mid), 4), A(col)); float lo = Math.Min(f, t), hi = Math.Max(f, t);
            for (int i = 3; i >= 1; i--) DrawRect(new(lo - i, by - i, hi - lo + 2 * i, 4 + 2 * i), A(col, 0.12f)); DrawRect(new(lo, by, Math.Max(2, hi - lo), 4), A(up ? new Color("d7ffe9") : new Color("ffd0c8")));
        }
    }
    static string Clip(string s, Font f, int size, float w) { if (f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X <= w) return s; while (s.Length > 1 && f.GetStringSize(s + "…", HorizontalAlignment.Left, -1, size).X > w) s = s[..^1]; return s + "…"; }
}
