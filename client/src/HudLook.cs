using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The HUD in the style of the menus (the approved mockups "HUD on foot" and "HUD in the pilot seat"): dark glass cards with cut corners, Titillium for words and Michroma for the small capitals.
/// The radio, or failing that the task in hand, at the top left with the contract picked out for the HUD under it; messages down the top right; the body as a narrow panel of icons and bars at the bottom left, the same on foot and in the seat;
/// the quick slots at the bottom middle, the item in hand named over them; and for the first seconds in a seat its controls along the bottom edge.</summary>
public partial class Hud
{
    static readonly Color Glass = new(0.04f, 0.055f, 0.075f, 0.66f), Rim = new(0.23f, 0.28f, 0.35f, 0.8f), Strong = new("eef2f6"), Text = new("d6dde6"), Muted = new("8f9cad"), Lit = new("ffc477"), Good = new("6fe39a"), Warn = new("ff8a4a");
    static Font Reg => Ux.Reg; static Font Semi => Ux.Semi;

    /// <summary>A card: a rectangle with its top left and bottom right corners cut by k, filled, with a rim.</summary>
    void Cut(Rect2 r, float k, Color fill, Color rim, float alpha = 1)
    {
        var p = new[] { r.Position + new Vector2(k, 0), new Vector2(r.End.X, r.Position.Y), new Vector2(r.End.X, r.End.Y - k), new Vector2(r.End.X - k, r.End.Y), new Vector2(r.Position.X, r.End.Y), r.Position + new Vector2(0, k) };
        DrawColoredPolygon(p, fill with { A = fill.A * alpha }); if (rim.A > 0) DrawPolyline(p.Append(p[0]).ToArray(), rim with { A = rim.A * alpha }, 1);
    }
    /// <summary>Words with a faint shadow under them, so they read over a lit wall.</summary>
    void Say(Font f, Vector2 at, string s, int size, Color c, HorizontalAlignment al = HorizontalAlignment.Left, float w = -1) { if (al == HorizontalAlignment.Right && w <= 0) { at.X -= f.GetStringSize(s, HorizontalAlignment.Left, -1, size).X; al = HorizontalAlignment.Left; w = -1; }   /* right-aligned to the point given */
        DrawString(f, at + new Vector2(1, 1), s, al, w, size, new Color(0, 0, 0, c.A * 0.6f)); DrawString(f, at, s, al, w, size, c); }
    /// <summary>Small capitals in Michroma, tracked.</summary>
    void Caps(Vector2 at, string s, int size, Color c) => DrawString(Ux.Wide(size), at, s.ToUpper(), HorizontalAlignment.Left, -1, size, c);
    float CapsW(string s, int size) => Ux.Wide(size).GetStringSize(s.ToUpper(), HorizontalAlignment.Left, -1, size).X;
    static List<string> Lines(Font f, string s, int size, float w) { var r = new List<string>(); foreach (var para in Binds.Fill(s).Split('\n')) { var l = ""; foreach (var x in para.Split(' ')) { var t = l == "" ? x : l + " " + x; if (l != "" && f.GetStringSize(t, HorizontalAlignment.Left, -1, size).X > w) { r.Add(l); l = x; } else l = t; } r.Add(l); } return r; }

    /// <summary>The card at the top left: somebody on the radio, the words coming as they are spoken; else the task in hand and who set it. Returns where the next card may start.</summary>
    float Voice(World w, Player p, float y)
    {
        string who, words; float a; int shown;
        if (RadioShown && !M.Ui.Open) { who = _rWho; words = _rText; a = (float)Math.Clamp(1.6 + _rText.Length / 15.0 - (_now - _rAt), 0, 1) * (float)Math.Clamp((_now - _rAt) * 5, 0, 1); shown = Spoken; }
        else { words = M.Paused || p.AtTerminal || p.Seated ? "" : w.Objective(p); who = p.Loan.Debt > 0 && p.Loan.Officer != "" ? p.Loan.Officer + " · loan officer" : ""; a = 1; shown = int.MaxValue; }
        if (words == "" || a <= 0) return y;
        const float x = 28, wd = 420; var ls = Lines(Reg, words, 18, wd - 40); float h = 40 + ls.Count * 24; Cut(new(x, y, wd, h), 16, Glass, Rim, a); DrawRect(new(x, y + 16, 3, h - 16), new Color(Amber, a));
        var ic = new Rect2(x + 20, y + 11, 13, 13); Ux.Icon(this, RadioShown && !M.Ui.Open ? "radio" : "contract", ic, new Color(Amber, a)); Caps(new(x + 40, y + 22), RadioShown && !M.Ui.Open ? "Radio" : "Task", 9, new Color(Amber, a)); if (who != "") Caps(new(x + 46 + CapsW(RadioShown && !M.Ui.Open ? "Radio" : "Task", 9), y + 22), who, 9, new Color(Muted, a));
        int left = shown; for (int i = 0; i < ls.Count && left > 0; i++) { var l = ls[i]; Say(Reg, new(x + 20, y + 48 + i * 24), l[..Math.Min(l.Length, left)], 18, new Color(Strong, a)); left -= l.Length + 1; }
        return y + h + 12;
    }
    /// <summary>The contract picked out with Track on HUD in the hub's Contracts tab, in short: what it is, how far along, the time left and the pay.</summary>
    void JobCard(World w, Player p, float y)
    {
        var c = p.Jobs.FirstOrDefault(j => j.Id == M.Ui.HudJob); if (c == null) return; const float x = 28, wd = 300;
        Cut(new(x, y, wd, 58), 10, Glass, Rim); Ux.Icon(this, "contract", new(x + 14, y + 10, 14, 14), Amber); var t = M.Ui.ShortTitle(c); Say(Semi, new(x + 36, y + 23), t, 16, Strong, HorizontalAlignment.Left, wd - 50);
        int need = c.Good != "" ? w.Needed(p, c.Good) : 0, have = c.Good != "" ? w.Have(p, c.Good) : 0; bool done = w.Done(p, c);
        string prog = done ? "ready to hand in" : need > 0 ? $"{have} / {need} aboard" : c.Kind == "salvage" ? "recorder to recover" : "";
        Say(Reg, new(x + 14, y + 46), prog, 14, done || need > 0 && have >= need ? Good : Muted); Say(Reg, new(x + 150, y + 46), World.Left(c.Expires - w.Now), 14, c.Expires - w.Now < 6 * 3600 ? Warn : Muted); var pay = $"{c.Pay:#,0}"; float pw = Reg.GetStringSize(pay, HorizontalAlignment.Left, -1, 14).X; Ux.Credit(this, new(x + wd - 14 - pw - 15, y + 35), 12, Amber); Say(Reg, new(x + wd - 14, y + 46), pay, 14, Amber, HorizontalAlignment.Right, 0);
    }
    /// <summary>Messages down the top right, each on its own card, newest at the top, gone after eight seconds. Ship messages stay off it while aboard: she says them on her own screens.</summary>
    void Messages(Player p, float W)
    {
        float y = 26; for (int i = _msg.Count - 1, n = 0; i >= 0 && n < 5; i--, n++)
        {
            var a = (float)Math.Clamp(8 - (_now - _msg[i].at), 0, 1) * (n == 0 ? 1 : 0.75f); if (a <= 0 || _msg[i].ship && M.W!.RoomOf(p).ship != null) continue;
            var ls = Lines(Reg, _msg[i].t, 16, 420); float tw = ls.Max(l => Reg.GetStringSize(l, HorizontalAlignment.Left, -1, 16).X), h = 14 + ls.Count * 21; var r = new Rect2(W - 28 - tw - 28, y, tw + 28, h);
            Cut(r, 10, Glass, _msg[i].ship ? new Color(Amber, 0.5f) : Rim, a); for (int k = 0; k < ls.Count; k++) Say(Reg, new(r.Position.X + 14, y + 22 + k * 21), ls[k], 16, new Color(_msg[i].ship ? Lit : Text, a)); y += h + 6;
        }
    }
    /// <summary>The body: one row a need, an icon, a bar and the number, with no words, in a narrow panel at the bottom left; the suit's tank, cell and seal under them while it is worn.</summary>
    void Body(Player p, float H)
    {
        var rows = new List<(string ic, double v, Color c)> { ("oxygen", p.Oxygen, new("7fd6f0")), ("water", p.Water, new("5aa8f0")), ("food", p.Food, new("e8c86a")), ("warmth", p.Warmth, Warn) };
        if (p.Stamina < p.MaxStamina - 2) rows.Add(("stamina", p.Stamina / p.MaxStamina * 100, Text)); int body = rows.Count;
        if (p.SuitOn) { rows.Add(("tank", p.SuitO2, new("7fd6f0"))); rows.Add(("cell", p.SuitBattery, Amber)); if (p.SuitHull < 99) rows.Add(("seal", p.SuitHull, Text)); }
        const float x = 28, wd = 150, rh = 21; float h = 18 + rows.Count * rh + (rows.Count > body ? 8 : 0), y = H - 26 - h; Cut(new(x, y, wd, h), 10, Glass, Rim); float yy = y + 10;
        for (int i = 0; i < rows.Count; i++)
        {
            if (i == body) { DrawLine(new(x + 12, yy + 3), new(x + wd - 12, yy + 3), new Color(Rim, 0.6f), 1); yy += 8; }
            var (ic, v, c) = rows[i]; bool low = v < 25; var k = low ? (_now % 0.8 < 0.45 ? Red : new Color(Red, 0.55f)) : c; Ux.Icon(this, ic, new(x + 12, yy, 15, 15), k, 1.9f);
            var bar = new Rect2(x + 36, yy + 5, wd - 36 - 40, 5); DrawRect(bar, new Color(0.1f, 0.13f, 0.17f, 0.9f)); DrawRect(bar with { Size = new(bar.Size.X * (float)Math.Clamp(v / 100, 0, 1), 5) }, k);
            Say(Reg, new(x + wd - 12, yy + 13), $"{Math.Max(0, v):0}", 14, low || v < 35 ? Warn : Text, HorizontalAlignment.Right, 0); yy += rh;
        }
        bool hurt = new[] { "head", "torso", "arml", "armr", "legl", "legr" }.Any(k => World.Part(p, k) < 99); if (hurt)
        {   // a small figure over the panel, one shape a part
            var o = new Vector2(x + 24, y - 92); void B(string k, float bx, float by, float bw, float bh) { var v = World.Part(p, k) / 100; DrawRect(new(o + new Vector2(bx, by), new(bw, bh)), v > 0.99 ? new Color(Text, 0.35f) : Amber.Lerp(Red, (float)(1 - v)) with { A = v <= 0 ? 0.35f : 0.95f }); }
            B("head", -6, 0, 12, 13); B("torso", -10, 15, 20, 28); B("arml", -17, 15, 5, 27); B("armr", 12, 15, 5, 27); B("legl", -10, 45, 9, 31); B("legr", 1, 45, 9, 31);
        }
    }
    /// <summary>The first nine squares of the pack as cut-corner slots, the one in hand lit; the name of what is in hand over them for a moment after it changes.</summary>
    void Slots(Player p, float W, float H)
    {
        if (p.Grid.S.Count < 9) return; const float s = 52, g = 6; float x = W / 2 - (s * 9 + g * 8) / 2, y = H - s - 22;
        for (int i = 0; i < 9; i++)
        {
            var r = new Rect2(x + i * (s + g), y, s, s); bool f = i == p.Slot && p.Load == null; if (f) Cut(r.Grow(3), 12, new Color(Amber, 0.12f), new Color(0, 0, 0, 0));
            Cut(r, 10, f ? new Color(0.94f, 0.65f, 0.25f, 0.18f) : new Color(0.03f, 0.045f, 0.06f, 0.62f), f ? Amber : new Color(Muted, 0.25f)); if (p.Grid.S[i] is { } k) SlotView.Item(this, k.Id, k.N, r.Grow(-4));
            DrawString(Semi, r.Position + new Vector2(11, 13), $"{i + 1}", HorizontalAlignment.Left, -1, 11, f ? Lit : new Color(Muted, 0.8f));
        }
        var a = (float)Math.Clamp((2.4 - (_now - _fl)) * 2, 0, 1); if (a > 0 && p.InHand is { Length: > 0 } h) Say(Reg, new(0, y - 12), Items.Get(h).Name, 16, new Color(Strong, a), HorizontalAlignment.Center, W);
    }
    /// <summary>For twelve seconds after sitting down, the seat's controls along the bottom edge, each with its key or button in a cap.</summary>
    void SeatKeys(float W, float H)
    {
        var a = (float)Math.Clamp(12 - (_now - _seatAt), 0, 1); if (a <= 0 || M.Ui.Open) return; static string L(string id) => Binds.Label(id);
        var keys = Pad.On ? new[] { ("stand", "leave seat"), ("map", "map"), ("clearance", "clearance"), ("launch", "launch"), ("approach", "autopilot"), ("assist", "assist"), ("cruise", "supercruise"), ("stop", "stop") }
                          : new[] { ("stand", "leave seat"), ("map", "map"), ("clearance", "clearance"), ("launch", "launch"), ("approach", "go"), ("dockauto", "dock"), ("landauto", "land"), ("assist", "assist"), ("cruise", "supercruise"), ("stop", "stop") };
        var parts = keys.Select(k => (cap: L(k.Item1), word: k.Item2)).ToList(); float Wd((string cap, string word) k) => Math.Max(22, Semi.GetStringSize(k.cap, HorizontalAlignment.Left, -1, 12).X + 12) + 7 + Reg.GetStringSize(k.word, HorizontalAlignment.Left, -1, 15).X;
        float total = parts.Sum(Wd) + 22 * (parts.Count - 1) + 40, x = (W - total) / 2, y = H - 22 - 40; Cut(new(x, y, total, 40), 10, Glass, Rim, a); x += 20;
        foreach (var k in parts)
        {
            float cw = Math.Max(22, Semi.GetStringSize(k.cap, HorizontalAlignment.Left, -1, 12).X + 12); var cr = new Rect2(x, y + 9, cw, 22); DrawRect(cr, new Color(Rim, a), false, 1.5f);
            DrawString(Semi, new(x, y + 25), k.cap, HorizontalAlignment.Center, cw, 12, new Color(Text, a)); Say(Reg, new(x + cw + 7, y + 26), k.word, 15, new Color(Muted, a)); x += Wd(k) + 22;
        }
    }
    /// <summary>What the crosshair is on: its name in small capitals, then what a press does with the key or button in a cap, then a note.</summary>
    void Prompt(Aim aim, float W, float H)
    {
        Caps(new((W - CapsW(aim.Name, 12)) / 2, H / 2 + 52), aim.Name, 12, Strong);
        var key = Binds.Label(aim.Tool ? "fire" : "use"); string verb = aim.Use == "" ? "" : aim.Use.StartsWith("hold") ? aim.Use : aim.Hold > 0 ? "hold to " + aim.Use : aim.Use;
        float y = H / 2 + 78; if (verb != "")
        {
            float cw = Math.Max(22, Semi.GetStringSize(key, HorizontalAlignment.Left, -1, 13).X + 12), vw = Reg.GetStringSize(verb, HorizontalAlignment.Left, -1, 17).X, x = (W - cw - 8 - vw) / 2;
            var cr = new Rect2(x, y - 16, cw, 22); DrawRect(cr, new Color(Amber, 0.18f)); DrawRect(cr, Amber, false, 1.5f); DrawString(Semi, new(x, y), key, HorizontalAlignment.Center, cw, 13, Lit); Say(Reg, new(x + cw + 8, y + 1), verb, 17, Lit); y += 24;
        }
        if (aim.Alt != "") Say(Reg, new(0, y), Binds.Fill(aim.Alt), 14, Muted, HorizontalAlignment.Center, W);
    }
}
