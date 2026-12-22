using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The engine room's screens and the module machines' own: only what the machines know (the drive's setting, charge, wear and faults; the reactor, the battery and every load; a machine's job, progress, wear and jams), and no controls or key hints on any of them.</summary>
public static class EngScreens
{
    static readonly Color Bg = new("04080b"), Ink = new("e9e1cf"), Dim = new(0.91f, 0.88f, 0.81f, 0.5f), Amber = new("ffae3d"), Red = new("ff4a2c"), Green = new("6fe39a"), Cyan = new("6fc7d8");
    static void Bar(Pen p, float x, float y, float w, float h, double f, Color c) { p.R(x, y, w, h, new Color(c, 0.14f)); p.R(x, y, w * (float)Math.Clamp(f, 0, 1), h, c); }
    static Color WearCol(double w) => w >= EngRoom.FaultWear ? Red : w >= EngRoom.JamFrom ? Amber : Green;
    static bool Blink => (int)(Time.GetTicksMsec() / 450) % 2 == 0;
    /// <summary>A key for what a screen shows, to redraw it only when that changes.</summary>
    public static string Sig(Ship s, int which) => which switch
    {
        0 => $"{s.TuneNow}{s.Tune}{(int)s.DriveWear}{s.Tuned}{s.DriveFault}{s.Jumping}{(int)(s.JumpT * 4)}{(int)s.Boosting}{s.Boost}{(int)(JumpDrive.Range(s) * 100)}{string.Join("", s.Slots.Select(x => (int)x.Wear + x.Module + x.State(true)))}{(int)s.Hull}{(s.Slots.Any(x => x.Jam) && Blink)}",
        1 => $"{(int)(s.Battery / s.BatteryMax * 100)}{string.Join("", s.Devs.Select(d => (int)(d.Load * 5) + (d.Shed ? "s" : "") + (d.Powered ? "p" : "")))}{string.Join("", s.Prio)}{s.Boost}{s.Jumping}{(int)s.Boosting}",
        _ => ""
    };

    /// <summary>The console's left screen: the jump drive (its setting, what a charge takes, what a jump burns and reaches, the charge under way) and every system's wear.</summary>
    public static void Drive(Pen p, Ship s)
    {
        p.R(0, 0, p.W, p.H, Bg); var tune = EngRoom.Tunes[s.TuneNow].ToUpperInvariant(); p.T(Type.Bold, "JUMP DRIVE", 22, 44, 34, Ink, -1, 2); p.T(Type.Bold, tune, p.W - 22, 44, 30, s.TuneNow == 0 ? Dim : Amber, 1, 1); p.R(22, 60, p.W - 44, 3, new Color(Ink, 0.4f));
        double rate = s.Jumping == 1 ? s.ChargeRate : s.ChargeRateNow(out _); string[] k = { "CHARGE", "FUEL", "REACH" }; string[] v = { $"{JumpDrive.Charge / rate:0.0} s", $"x{s.JumpBurn:0.00}", $"{JumpDrive.Range(s):0.00} ly" };
        for (int i = 0; i < 3; i++) { float x = 22 + i * (p.W - 44) / 3f; p.T(Type.Text, k[i], x, 94, 20, Dim, -1, 1); p.T(Type.Bold, v[i], x, 128, 32, Ink); }
        if (s.Jumping == 1) { p.T(Type.Bold, $"CHARGING {s.JumpT / JumpDrive.Charge * 100:0}%", 22, 172, 26, Cyan, -1, 1); if (s.Boosting > 0.05) p.T(Type.Text, $"+{s.Boosting:0.0} kW", p.W - 22, 172, 24, Cyan, 1); Bar(p, 22, 182, p.W - 44, 14, s.JumpT / JumpDrive.Charge, Cyan); }
        else if (s.Jumping == 2) { p.T(Type.Bold, "BETWEEN THE STARS", 22, 172, 26, new("a79bff"), -1, 1); Bar(p, 22, 182, p.W - 44, 14, s.JumpT / JumpDrive.Transit, new("a79bff")); }
        else p.T(Type.Text, s.Boost ? "SPARE POWER TO THE CHARGE" : "CHARGES ON ITS OWN FEED", 22, 172, 22, s.Boost ? Cyan : Dim, -1, 1);
        if (s.DriveFault) { var c = Blink ? Red : new Color(Red, 0.5f); p.R(22, 208, p.W - 44, 40, new Color(Red, 0.16f)); p.T(Type.Bold, "FAULT  COILS OUT OF TRUE  STANDARD ONLY", p.W / 2, 236, Pen.Fit(Type.Bold, "FAULT  COILS OUT OF TRUE  STANDARD ONLY", p.W - 64, 24), c, 0, 1); }
        p.T(Type.Bold, "WEAR", 22, 286, 24, Dim, -1, 2); p.R(22, 296, p.W - 44, 2, new Color(Ink, 0.25f));
        var rows = new List<(string, double, string)> { ("DRIVE", s.DriveWear, s.Tuned > 0 ? $"{s.Tuned} TUNED" : "") };
        for (int i = 0; i < 2; i++) { var sl = s.Slots[i]; if (sl.Module is "" or "medbay") continue; rows.Add(($"SLOT {"AB"[i]} {sl.Module.ToUpperInvariant()}", sl.Wear, sl.Jam ? "JAMMED" : sl.Purge > 0 ? "PURGING" : "")); }
        rows.Add(("HULL", 100 - s.Hull, ""));
        for (int i = 0; i < rows.Count; i++) { var (n, w, note) = rows[i]; float y = 332 + i * 40; p.T(Type.Text, n, 22, y, 21, Ink); Bar(p, 250, y - 15, p.W - 250 - 170, 14, w / 100, WearCol(w)); p.T(Type.Bold, $"{w:0}%", p.W - 160, y, 22, WearCol(w), 1); if (note != "") p.T(Type.Text, note, p.W - 22, y, 18, note == "JAMMED" ? (Blink ? Red : new Color(Red, 0.4f)) : Amber, 1); }
    }

    /// <summary>The console's right screen: the reactor and the battery, every load with what it draws and its priority, and what the load manager has shed.</summary>
    public static void Power(Pen p, Ship s)
    {
        p.R(0, 0, p.W, p.H, Bg); double cap = s.Dock == DockState.Docked ? 60 : s.Fuel > 0 ? s.ReactorMax * s.Reactor / 100 : 0, tot = s.Breakers.Sum(b => b.Load) + s.Boosting; bool over = tot > cap + 0.05;
        p.T(Type.Bold, "POWER", 22, 44, 34, Ink, -1, 2); p.T(Type.Bold, $"{tot:0.0} / {cap:0} kW", p.W - 22, 44, 30, over ? Amber : Ink, 1); p.R(22, 60, p.W - 44, 3, new Color(Ink, 0.4f));
        double b = s.Battery / s.BatteryMax; p.T(Type.Text, "BATTERY", 22, 94, 20, Dim, -1, 1); Bar(p, 150, 80, p.W - 300, 16, b, b < EngRoom.ShedAt ? Amber : Green); p.T(Type.Bold, $"{b * 100:0}%", p.W - 22, 96, 24, b < EngRoom.ShedAt ? Amber : Ink, 1);
        int shed = s.Devs.Count(d => d.Shed); p.T(Type.Text, shed > 0 ? $"LOAD MANAGER  {shed} SHED" : s.Boost && s.Jumping == 1 ? "LOADS OFF FOR THE CHARGE" : over ? "DRAWING ON THE BATTERY" : "LOAD MANAGER  ALL ON", 22, 128, 20, shed > 0 || over || s.Boost && s.Jumping == 1 ? Amber : Dim, -1, 1);
        var defs = s.Def.Devices; float top = 160, h = (p.H - top - 8) / defs.Length; string[] pr = { "K", "N", "F" };
        for (int i = 0; i < defs.Length; i++)
        {
            var d = defs[i]; var v = s.Devs[i]; float y = top + i * h + h * 0.72f; bool off = v.Shed || s.ForCharge(i); var c = v.Powered ? Ink : off ? Amber : Dim;
            p.T(Type.Text, d.Name.ToUpperInvariant(), 22, y, (int)(h * 0.62f), c); Bar(p, 330, y - h * 0.5f, 150, h * 0.42f, v.Load / 15, v.Powered ? new Color(Ink, 0.75f) : Dim); p.T(Type.Text, $"{v.Load:0.0}", 540, y, (int)(h * 0.62f), c, 1);
            p.T(Type.Bold, d.Id == "drive" ? "K" : pr[Math.Clamp(i < s.Prio.Length ? s.Prio[i] : 0, 0, 2)], 576, y, (int)(h * 0.62f), Dim); p.T(Type.Text, v.Shed ? "SHED" : s.ForCharge(i) ? "CHARGE" : !v.On ? "OFF" : !v.Powered ? "NO PWR" : "", p.W - 22, y, (int)(h * 0.56f), off ? Amber : Dim, 1);
        }
    }

    /// <summary>A module machine's own screen: its name and state, the job with its progress and what is left, the next job, and its wear.</summary>
    public static void Machine(Pen p, Ship s, int slot)
    {
        var sl = s.Slots[slot]; var col = new Color(sl.Module == "refinery" ? "ff9a4a" : sl.Module == "medfab" ? "3fd0a0" : "7fd0ff"); p.R(0, 0, p.W, p.H, new("050a0c")); var name = Items.Modules.First(x => x.Id == sl.Module).Name.ToUpperInvariant();
        int st = sl.State(s.D("slot" + slot).Powered); if (st == 5 && s.D("slot" + slot).Shed) st = 6; var (word, sc) = st switch { 2 => ("RUNNING", Green), 3 => ("JAMMED", Blink ? Red : new Color(Red, 0.35f)), 4 => ("PURGING", Amber), 5 => ("NO POWER", Red), 6 => ("SHED", Amber), _ => ("IDLE", new Color(col, 0.8f)) };
        float y1 = p.H * 0.27f, y2 = p.H * 0.6f, y3 = p.H * 0.9f; p.T(Type.Bold, name, 24, y1, Pen.Fit(Type.Bold, name, 430, 44), col); p.T(Type.Bold, word, p.W - 24, y1, 38, sc, 1); p.R(24, y1 + 14, p.W - 48, 4, col);
        if (sl.Recipe != "" && Items.Recipes.FirstOrDefault(r => r.Id == sl.Recipe) is { } rc) { var o = Items.Get(rc.Out).Name.ToUpperInvariant(); p.T(Type.Text, o, 24, y2, Pen.Fit(Type.Text, o, 300, 32), new Color(col, 0.9f)); Bar(p, 340, y2 - 22, 230, 22, st == 4 ? 1 - sl.Purge / EngRoom.PurgeTime : sl.Progress / rc.Seconds, st == 4 ? Amber : col); p.T(Type.Bold, $"{sl.Repeat} LEFT", p.W - 24, y2, 28, new Color(col, 0.9f), 1); }
        else if (st == 4) { p.T(Type.Text, "CLEARING THE FEED", 24, y2, 30, Amber); Bar(p, 340, y2 - 22, 356, 22, 1 - sl.Purge / EngRoom.PurgeTime, Amber); }
        else p.T(Type.Text, "NO JOB", 24, y2, 30, new Color(col, 0.6f));
        p.T(Type.Text, $"WORN {sl.Wear:0}%", 24, y3, 28, WearCol(sl.Wear)); if (sl.Next != "") { var n = $"NEXT  {Items.Get(Items.Recipes.First(r => r.Id == sl.Next).Out).Name.ToUpperInvariant()} x{sl.NextN}"; p.T(Type.Text, n, p.W - 24, y3, Pen.Fit(Type.Text, n, 400, 26), new Color(col, 0.8f), 1); }
        else if (!sl.Auto) p.T(Type.Text, "JAMS WAIT FOR A HAND", p.W - 24, y3, 22, new Color(col, 0.6f), 1);
    }
    public static string MachineSig(Ship s, int slot) { var sl = s.Slots[slot]; int st = sl.State(s.D("slot" + slot).Powered); return $"{sl.Module}{sl.Recipe}{(int)(sl.Progress * 4)}{(int)sl.Purge}{st}{s.D("slot" + slot).Shed}{sl.Repeat}{sl.Next}{sl.NextN}{(int)sl.Wear}{sl.Auto}{(st == 3 && Blink)}"; }
}
