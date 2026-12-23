using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The flight deck: a faceted canopy, and every number the pilot needs on real displays instead of on the player's screen.</summary>
public partial class ShipView
{
    static readonly Color CInk = new("e9e1cf"), CDim = new(0.91f, 0.88f, 0.81f, 0.45f), CAmber = new("ffae3d"), CCyan = new("6fdcf0"), CRed = new("ff4a2c"), CGreen = new("6fe39a"), CViolet = new("a79bff");
    public static readonly Vector3 PilotEye = new(0, 1.18f, -7.35f); const float GlassZ = -8.42f, GlassY = 1.17f, GlassW = 1.0f, GlassH = 0.52f;
    public Vector2 Stick; public bool Manned; public string Order = ""; World _w = null!; readonly List<Live> _screens = new(); Live _glass = null!, _lampsRow = null!; Node3D _stickN = null!, _leverN = null!; int _frame; public readonly List<string> Radio = new(); public double RadioAt = -99;

    static readonly Vector3[] Low_ = { new(1.72f, 0.62f, -6.5f), new(1.72f, 0.62f, -8.5f), new(0.95f, 0.62f, -9.85f) }, High_ = { new(1.36f, 2.32f, -6.5f), new(1.32f, 2.32f, -7.75f), new(0.72f, 2.2f, -8.85f) };
    static Vector3 Mir(Vector3 v) => new(-v.X, v.Y, v.Z);

    bool _scOn; double _dropAt = -99;
    static readonly string[] ScreenName = { "COMMS", "SYSTEMS", "FLIGHT", "NAV" };
    void Cockpit()
    {
        var inside = new Vector3(0, 1.1f, -7.5f); var k = new Kit(); var g = new Kit(); var glass = Mats.Get("glass");
        void Pane(Kit q, Material m, params Vector3[] p) { q.Poly(p, m, inside, false); if (m != glass) q.Poly(p, m, inside, true); }
        foreach (bool right in new[] { true, false })
        {
            Vector3 S(Vector3 v) => right ? v : Mir(v); var (b0, b1, b2) = (S(Low_[0]), S(Low_[1]), S(Low_[2])); var (t0, t1, t2) = (S(High_[0]), S(High_[1]), S(High_[2])); Pane(g, glass, b0, b1, t1, t0); Pane(g, glass, b1, b2, t2, t1);
            // chin: hull plates tapering under the nose
            Vector3 c0 = S(new(1.85f, 0.62f, -8.5f)), c1 = S(new(1.0f, 0.62f, -9.9f)), d0 = S(new(1.85f, -0.5f, -8.5f)), d1 = S(new(0.8f, -0.25f, -9.6f)); Pane(k, Mats.Get("hull"), c0, c1, d1, d0); Pane(k, Mats.Get("hull"), d0, d1, new(0, -0.25f, -9.6f), new(0, -0.5f, -8.5f)); Pane(k, Mats.Get("hull"), c1, new(0, 0.62f, -9.9f), new(0, -0.25f, -9.6f), d1); Pane(k, Mats.Get("dark"), b1, c0, c1, b2);
            float s = right ? 1 : -1; k.B(Math.Min(s * 1.6f, s * 1.85f), Math.Max(s * 1.6f, s * 1.85f), 0.6f, 0.63f, -8.5f, -6.5f, "dark"); k.B(Math.Min(s * 1.36f, s * 1.85f), Math.Max(s * 1.36f, s * 1.85f), 0.62f, 2.5f, -6.5f, -6.2f, "dark");
        }
        Pane(g, glass, Low_[2], Mir(Low_[2]), Mir(High_[2]), High_[2]); Pane(g, glass, High_[1], High_[2], Mir(High_[2]), Mir(High_[1]));
        k.B(-1.4f, 1.4f, 2.32f, 2.5f, -7.75f, -6.2f, "hull");
        var set = Models.Make(L.Modules.GetValueOrDefault(0, "cockpit"), K(0)); _stickN = Models.Part(set, "stick"); _leverN = Models.Part(set, "lever");
        Action<Pen>[] draw = { DrawComms, DrawSystems, DrawFlight, DrawNav, _ => { } };
        for (int i = 0; i < 5; i++)
        {
            int o = Math.Abs(i - 2); float a = (i - 2) * 0.57f, R = 0.9f; float w = 0.44f, h = 0.258f; var c = new Vector3(Mathf.Sin(a) * R, 0.715f + (o == 1 ? 0.025f : o == 2 ? 0.1f : 0), PilotEye.Z - Mathf.Cos(a) * R); var to = (PilotEye - c).Normalized(); var b = Basis.LookingAt(-to, Vector3.Up); var at = new Transform3D(b, c + b.Z * 0.002f);
            if (i == 4) { TermDraw.Make(K(0), Vector3.Zero, Vector3.Back, 0.1f, 0.1f, 0, null, false).mesh.Visible = false; var (m, d, mat) = TermDraw.Make(K(0), Vector3.Zero, Vector3.Back, w, h, 0, S.Mfd, true, new Rect2(0, 0, 30, 9)); m.Transform = at; Mfd = d; _mfdMat = mat; } else { int n = i; var d = draw[i]; _screens.Add(Live.Make(K(0), at, w, h, 600, 352, p => { p.R(0, 0, p.W, p.H, new("04080b")); d(p); p.R(0, p.H - 30, p.W, 30, new Color(CInk, 0.06f)); p.T(Type.Text, ScreenName[n], 16, p.H - 8, 20, new Color(CInk, 0.3f), -1, 3); })); }
        }
        // annunciators along the top of the dash
        _lampsRow = Live.Make(K(0), new Transform3D(Basis.LookingAt(-(PilotEye - new Vector3(0, 0.911f, -8.25f)).Normalized(), Vector3.Up), new(0, 0.911f, -8.25f)), 0.54f, 0.063f, 720, 84, DrawLamps);
        // the sight: a pane of coated glass that carries the aiming marks
        _glass = Live.Make(K(0), new Transform3D(Basis.Identity, new(0, GlassY, GlassZ)), GlassW, GlassH, 1200, 624, DrawGlass, "glasshud");
        SensorConsole(); k.Build(K(0)); g.Build(K(0), false); Art.Put(K(0), Art.Plate("Canopy release", "c8391b", "fff4e6", "warn"), new(1.03f, 2.205f, -6.223f), Mathf.Pi, 0.32f, 0.06f); foreach (var (p, col, e, r) in new[] { (new Vector3(0, 0.95f, -8.0f), "8fc8d8", 0.2f, 1.8f), (new Vector3(0, 0.42f, -7.75f), "ff9a4a", 0.16f, 1.3f), (new Vector3(1.28f, 0.8f, -7.8f), "ffb070", 0.1f, 0.9f), (new Vector3(-1.28f, 0.8f, -7.8f), "ffb070", 0.1f, 0.9f) }) K(0).AddChild(new OmniLight3D { Position = p, LightColor = new(col), LightEnergy = e, OmniRange = r, LightSize = 0.1f });
    }

    void SyncCockpit(World w, float dt)
    {
        _w = w; bool on = S.D("flight").Powered, sens = S.D("sensors").Powered; _screens[0].Power(sens ? 1 : 0); _screens[1].Power(S.BusUp ? 1 : 0); _screens[2].Power(on ? 1 : 0); _screens[3].Power(sens ? 1 : 0); _glass.Power(on && S.Dock == DockState.Free && Manned ? 1 : 0);   /* a collimated display: it lines up only from the seat, so it shows only to whoever sits there */ _lampsRow.Power(S.BusUp ? 1 : 0.15f);
        bool near = Manned || GetViewport().GetCamera3D() is { } c && (K(0).GlobalTransform * PilotEye - c.GlobalPosition).Length() < 9; if (!near) return; _frame++; _glass.Refresh(); int q = _frame % 5; if (q < 4) _screens[q].Refresh(); else if (q == 4) _lampsRow.Refresh(); SyncSensors(q);
        double th = S.Autopilot > 0 ? Math.Min(1, (S.Vel - S.RefVel).Length / S.H.Cap) : S.Throttle; Turn(_leverN, new(Mathf.LerpAngle(_leverN.Rotation.X, (float)(0.5 - th * 1.1), Mathf.Min(1, dt * 10)), 0, 0)); Turn(_stickN, new(Stick.Y * 0.3f, 0, -Stick.X * 0.3f));
    }

    static string Dist(double d) => d < 10000 ? $"{d:0} m" : d < 1e7 ? $"{d / 1000:0.0} km" : d < 2e9 ? $"{d / 1e6:0.0} Mm" : $"{d / StarSystem.AU:0.000} AU";
    static (string n, string u) Split(double v) => v < 1000 ? ($"{v:0.0}", "m/s") : v < 1e6 ? ($"{v / 1000:0.00}", "km/s") : v < 3e7 ? ($"{v / 1000:0}", "km/s") : ($"{v / World.C:0.00}", "c");
    bool Blink => _w.Now % 1 < 0.55;

    // ------------------------------------------------------------------ displays, 600 x 352
    void DrawFlight(Pen p)
    {
        bool sc = S.Super == Sc.On; var rel = S.Vel - S.RefVel; var (n, u) = Split(sc ? S.ScSpeed : rel.Length); p.T(Type.Text, sc ? "SUPERCRUISE" : "SPEED", 22, 34, 24, CDim, -1, 2); p.T(Type.Text, sc ? "" : "relative to " + S.Ref, 580, 34, 22, CDim, 1); p.T(Type.Bold, n, 20, 136, 122, CInk); p.T(Type.Bold, u, 26 + Pen.Len(Type.Bold, n, 122), 136, 40, CAmber);
        // throttle
        double th = S.Autopilot > 0 ? Math.Min(1, rel.Length / S.H.Cap) : S.Throttle; p.T(Type.Text, "THRUST", 22, 180, 22, CDim, -1, 2); p.R(22, 190, 330, 26, new Color(CInk, 0.08f)); float z = 22 + 110; p.R(th >= 0 ? z : z + 110 * (float)th * 2, 190, (float)Math.Abs(th) * (th >= 0 ? 220 : 220), 26, th >= 0 ? CAmber : CCyan); p.R(z - 1, 184, 3, 38, CInk);
        // where the ship is drifting, seen from the cockpit
        var v = S.Rot.Inv() * rel; float cx = 500, cy = 148, r = 92; p.Ring(cx, cy, r, new Color(CInk, 0.25f), 2); p.Ring(cx, cy, r / 2, new Color(CInk, 0.12f), 1.5f); p.Ln(cx - r, cy, cx + r, cy, new Color(CInk, 0.15f), 1.5f); p.Ln(cx, cy - r, cx, cy + r, new Color(CInk, 0.15f), 1.5f); p.T(Type.Text, "DRIFT", cx, cy + r + 28, 20, CDim, 0, 2);
        if (!sc && rel.Length > 0.3) { var l = new Vector2((float)v.X, -(float)v.Y); var m = l.Length(); var d = m < 0.05f ? Vector2.Zero : l / m * r * Mathf.Min(1, Mathf.Log(1 + m) / Mathf.Log(1 + (float)S.H.Cap)); p.Ln(cx, cy, cx + d.X, cy + d.Y, CCyan, 4); p.Ring(cx + d.X, cy + d.Y, 8, CCyan, 3); if (v.Z > 1) p.T(Type.Bold, "REVERSE", cx, cy - 8, 24, CCyan, 0); } p.O(cx + Stick.X * r, cy + Stick.Y * r, 6, CAmber);
        // what is flying the ship
        var lk = S.Super == Sc.Off && S.Dock == DockState.Free ? _w.Lock(S) : null; string st = S.Warn is { } hit ? $"COLLISION IN {hit.Time:0} S" : S.Dock == DockState.Docked ? Local.Of(_w).Loan.Missed >= 3 ? "CLAMPS LOCKED BY LENDER" : DockNote() : S.Dock == DockState.Raising ? "LAUNCHING" : S.Dock == DockState.Lowering ? "LOWERING" : S.Landed ? "LANDED" : S.Jumping == 2 ? "JUMP IN PROGRESS" : S.Jumping == 1 ? $"JUMP DRIVE CHARGING {S.JumpT / JumpDrive.Charge * 100:0}%" : S.Super == Sc.Charging ? $"DRIVE CHARGING {S.ScCharge * 100:0}%" : S.Autopilot > 0 ? S.ApNote.ToUpper() : S.CpuControl ? "COMPUTER HAS THE STICK" : sc ? "MANUAL CRUISE" : S.Assist ? "MANUAL, ASSISTED" : "MANUAL, NO ASSIST"; var sc2 = S.Warn != null ? CRed : S.Held ? CRed : S.Autopilot > 0 || S.Dock == DockState.Docked && st != "DOCKED" || S.Super != Sc.Off || S.CpuControl ? CAmber : CInk;
        p.R(22, 242, 330, 62, new Color(sc2, 0.14f)); p.R(22, 242, 6, 62, sc2); p.T(Type.Bold, st, 42, 285, Pen.Fit(Type.Bold, st, 300, 38), sc2); p.T(Type.Text, lk is { } k ? $"supercruise in {Dist(k.left)}" : "", 372, 300, Pen.Fit(Type.Text, lk is { } k2 ? $"supercruise in {Dist(k2.left)}" : "", 216, 24), CInk);
    }
    void DrawNav(Pen p)
    {
        if (S.Cleared && S.Autopilot == 0 && _w.Nearest(S.Pos, 600) is { Def: "station" } pad) { Pad(p, pad); return; } if (S.Dock == DockState.Free && DrawJump(p)) return;
        if (_w.OverGround(S) is { } gr) { DrawGround(p, gr.body, gr.alt, gr.vs, gr.hs, gr.slope); return; }
        if (S.Target == "") { p.Ic("pin", 250, 70, 100, CDim); p.T(Type.Bold, "NO DESTINATION", 300, 226, 44, CInk, 0, 2); p.T(Type.Text, "Pick one on the map", 300, 266, 28, CDim, 0); return; }
        var t = _w.Targets().FirstOrDefault(x => x.id == S.Target); if (t.id == null) return; var to = _w.TargetPos(S) - S.Pos; double d = to.Length; var site = _w.Site(S.Target); string ic = site == null ? "planet" : site.Def switch { "station" => "station", "wreck" => "wreck", "beacon" => "radio", "pod" => "crate", "cache" => "eye", _ => "rock" }; p.R(20, 18, 62, 62, CAmber); p.Ic(ic, 28, 26, 46, new("04080b")); p.T(Type.Bold, t.name, 98, 48, Pen.Fit(Type.Bold, t.name, 480, 42), CInk); p.T(Type.Text, t.type, 98, 78, 26, CDim);
        var ds = Dist(d).Split(' '); p.T(Type.Bold, ds[0], 20, 190, 106, CInk); p.T(Type.Bold, ds[1], 28 + Pen.Len(Type.Bold, ds[0], 106), 190, 40, CAmber); var rel = S.Super == Sc.On ? S.Rot * D3.Forward * S.ScSpeed : S.Vel - (_w.SiteNow.TryGetValue(S.Target, out var tv) ? tv.vel : S.RefVel); double cl = to.Norm().Dot(rel); var eta = cl > 1 ? d / cl : -1;
        p.T(Type.Text, "ARRIVAL", 22, 232, 22, CDim, -1, 2); p.T(Type.Bold, eta < 0 ? "not closing" : eta > 3.1536e8 * 10 ? "centuries" : eta > 6.3e7 ? $"{eta / 3.156e7:0.0} years" : eta > 359999 ? $"{eta / 86400:#,0} days" : eta > 3600 ? $"{(int)eta / 3600} h {(int)eta / 60 % 60:00} min" : $"{(int)eta / 60:00}:{(int)eta % 60:00}", 22, 276, 42, eta < 0 ? CDim : CInk); if (S.Dock == DockState.Free && Math.Abs(cl) > 0.5) { var (cn, cu) = Split(Math.Abs(cl)); p.T(Type.Text, cl > 0 ? "CLOSING" : "OPENING", 232, 232, 22, CDim, -1, 2); p.T(Type.Bold, $"{cn} {cu}", 232, 276, Pen.Fit(Type.Bold, $"{cn} {cu}", 160, 42), CInk); }
        // bearing ball: where the target is around the nose
        var b = S.Rot.Inv() * to.Norm(); float cx = 490, cy = 190, r = 86; p.Ring(cx, cy, r, new Color(CInk, 0.25f), 2); p.Ring(cx, cy, r * 0.5f, new Color(CInk, 0.12f), 1.5f); float ang = (float)Math.Acos(Math.Clamp(-b.Z, -1, 1)) / Mathf.Pi; var dir = new Vector2((float)b.X, -(float)b.Y); dir = dir.Length() < 1e-4f ? Vector2.Zero : dir.Normalized() * ang * r; if (b.Z < 0) p.O(cx + dir.X, cy + dir.Y, 9, CAmber); else p.Ring(cx + dir.X, cy + dir.Y, 9, CAmber, 3); p.Ln(cx - 7, cy, cx + 7, cy, CInk, 2); p.Ln(cx, cy - 7, cx, cy + 7, CInk, 2); p.T(Type.Text, b.Z < 0 ? "AHEAD" : "BEHIND", cx, cy + r + 26, 20, CDim, 0, 2);
    }
    /// <summary>What the station is doing with the ship while it sits in the bay, so a launch that waits on the pumps does not look broken.</summary>
    string DockNote()
    {
        bool tube = _w.DefOf(_w.Site(S.DockedAt)!).Tubes;
        if (S.Held) return "HELD: SOMEONE IN THE BAY";
        if (S.Venting) return tube ? S.BayP > 0 ? $"EMPTYING TUBE {S.BayP:0.00} ATM" : "TUBE WITHDRAWING" : $"VENTING BAY {S.BayP:0.00} ATM";
        if (tube && S.Tube < 1) return "TUBE REACHING OUT";
        return S.BayP < 1 ? $"FILLING {(tube ? "TUBE" : "BAY")} {S.BayP:0.00} ATM" : "DOCKED";
    }
    void Pad(Pen p, SiteDef st)
    {
        var bay = _w.DefOf(st).Berths[Math.Max(S.Bay, 0)]; var l = bay.InDir(_w.SiteRot(st).Inv() * (S.Pos - _w.SiteNow[st.Id].pos) - bay.Pad); float cx = 180, cy = 164, s = 9; p.Box(cx - 9.3f * s, cy - 14 * s, 18.6f * s, 28 * s, CAmber, 3); p.Ln(cx, cy - 14 * s, cx, cy + 14 * s, new Color(CAmber, 0.4f), 2); p.P(new Color(CAmber, 0.8f), cx - 10, cy - 11 * s, cx + 10, cy - 11 * s, cx, cy - 13 * s); var f = bay.InDir(S.Rot * D3.Forward); float an = Mathf.Atan2((float)f.X, -(float)f.Z); Vector2 C(float x, float y) { var v = new Vector2(x, y).Rotated(an); return new(Mathf.Clamp(cx + (float)l.X * s, 20, 340) + v.X, Mathf.Clamp(cy + (float)l.Z * s, 20, 300) + v.Y); } bool ok = Math.Sqrt(l.X * l.X + l.Z * l.Z) < 2.5 && f.Z < -0.97; var q = new[] { C(0, -52), C(16, -26), C(30, 20), C(30, 44), C(-30, 44), C(-30, 20), C(-16, -26) }; p.DrawColoredPolygon(q, new Color(ok ? CGreen : CCyan, 0.85f));
        p.T(Type.Text, $"ABOVE PAD {S.Bay + 1:00}", 372, 60, 24, CDim, -1, 2); p.T(Type.Bold, $"{l.Y:0} m", 370, 130, 78, CInk); p.T(Type.Text, "OFF CENTRE", 372, 176, 24, CDim, -1, 2); p.T(Type.Bold, $"{Math.Sqrt(l.X * l.X + l.Z * l.Z):0.0} m", 370, 222, 48, ok ? CGreen : CInk); p.T(Type.Bold, ok ? "SET HER DOWN" : "LINE UP, NOSE TO THE ARROW", 370, 286, Pen.Fit(Type.Bold, ok ? "SET HER DOWN" : "LINE UP, NOSE TO THE ARROW", 215, 40), ok ? CGreen : CAmber);
    }
    void DrawSystems(Pen p)
    {
        (string ic, string n, double v)[] b = { ("ship", "HULL", S.Hull / 100), ("fire", "FUEL", S.Fuel / S.FuelMax), ("bolt", "BATTERY", S.Battery / S.BatteryMax), ("air", "AIR", S.Air / S.AirMax), ("drop", "WATER", S.Water / S.WaterMax) }; for (int i = 0; i < 5; i++) { float y = 20 + i * 58; var (ic, n, v) = b[i]; var c = v < 0.2 ? Blink ? CRed : new Color(CRed, 0.4f) : CInk; p.Ic(ic, 20, y, 36, c); p.T(Type.Text, n, 70, y + 18, 21, CDim, -1, 2); p.T(Type.Bold, $"{v * 100:0}", 292, y + 34, 36, c, 1); p.R(70, y + 25, 178, 11, new Color(CInk, 0.1f)); p.R(70, y + 25, 178 * (float)Math.Clamp(v, 0, 1), 11, v < 0.2 ? CRed : CAmber); }
        // deck plan: colour is pressure
        var lk = S.Def.Rooms; float s = 13.2f, ox = 450, oz = 128; for (int i = 0; i < lk.Count; i++) { var r = lk[i].Box; float x = ox + (float)r.Min.X * s, y = oz + (float)r.Min.Z * s, w = (float)r.Size.X * s - 2, h = (float)r.Size.Z * s - 2; double pr = S.P(i); bool leak = S.Faults.Any(f => f.Kind == "breach" && f.Room == i), fire = S.Rooms[i].Fire > 0; var c = fire ? CRed : pr < 0.6 ? CRed : pr < 0.85 ? CAmber : new Color("3b7d5a"); p.R(x, y, w, h, new Color(c, (fire || leak) && Blink ? 1 : 0.5f)); p.Box(x, y, w, h, c, 2); if (Math.Min(w, h) > 18) p.Ic(Art.Rooms[i].icon, x + w / 2 - 8, y + h / 2 - 8, 16, CInk); if (leak || fire) p.T(Type.Bold, fire ? "FIRE" : "LEAK", ox + 42, y + h / 2 + 8, 24, CRed); } p.T(Type.Text, $"{S.Breakers.Sum(x => x.Load):0.0} kW of {S.ReactorMax * S.Reactor / 100:0}", 590, 302, 22, CDim, 1);
    }
    void DrawComms(Pen p)
    {
        float y = 34; if (Order != "") { p.R(14, 12, 6, 104, CAmber); p.T(Type.Bold, "NEXT", 32, 34, 24, CAmber, -1, 2); p.Wrap(Type.Text, Order, 32, 60, 550, 25, CInk, 1.05f, 3); y = 146; } else if (Local.Of(_w).Jobs.Count > 0) { var c = Local.Of(_w).Jobs[0]; p.R(14, 12, 6, 70, CAmber); p.T(Type.Bold, "CONTRACT", 32, 34, 24, CAmber, -1, 2); p.Wrap(Type.Text, $"{c.Title}, {(c.Expires - _w.Now) / 3600:0} h left", 32, 64, 550, 25, CInk, 1.05f, 2); y = 120; }
        if (Local.Of(_w).Tracked.Count > 0) { int q = 0; foreach (var g in Local.Of(_w).Tracked.Take(6)) { p.Tex(ItemArt.Icon(g), 16 + q * 96, 268, 44, 44); int need = _w.Needed(Local.Of(_w), g); p.T(Type.Bold, need > 0 ? $"{_w.Have(Local.Of(_w), g)}/{need}" : $"{_w.Have(Local.Of(_w), g)}", 62 + q++ * 96, 300, 24, need > 0 && _w.Have(Local.Of(_w), g) >= need ? CGreen : CInk); } }
        p.T(Type.Bold, "RADIO", 20, y, 24, CCyan, -1, 2); y += 28; foreach (var m in Radio.AsEnumerable().Reverse().Take(5)) { if (y > (Local.Of(_w).Tracked.Count > 0 ? 250 : 300)) break; p.O(26, y - 8, 3, CCyan); y = p.Wrap(Type.Text, m, 40, y, 545, 24, new Color(CInk, 0.85f), 1.05f, 2) + 5; }
    }
    void DrawLamps(Pen p)
    {
        var a = new (string t, bool on, Color c)[] { ("LEAK", (S.AlarmBits & 1) != 0, CRed), ("FIRE", (S.AlarmBits & 2) != 0, CRed), ("BREAKER", (S.AlarmBits & 4) != 0, CAmber), ("LOW AIR", (S.AlarmBits & 8) != 0, CRed), ("LOW FUEL", S.Fuel < 10, CRed), ("GRAVITY", (S.AlarmBits & 64) != 0, CAmber), ("ASSIST", S.Assist, CGreen), ("AUTO", S.Autopilot > 0, CGreen), ("CLEARED", S.Cleared, CGreen), ("DRIVE", S.Super != Sc.Off || S.Jumping > 0, CViolet) };
        for (int i = 0; i < a.Length; i++) { var (t, on, c) = a[i]; bool lit = on && (c != CRed || Blink); float x = i % 5 * 144 + 2, y = i / 5 * 42 + 2; p.R(x, y, 140, 38, lit ? c : new Color("12171a")); p.T(Type.Bold, t, x + 70, y + 30, 30, lit ? new("0a0c0e") : new Color(CInk, 0.22f), 0, 1); }
    }
    void DrawGlass(Pen p)
    {
        if (S.Dock != DockState.Free) return; var eye = PilotEye; Vector2? At(D3 dir) { var d = dir.V(); if (d.Z > -0.05f) return null; float t = (GlassZ - eye.Z) / d.Z; return new((eye.X + d.X * t) / GlassW * p.W + p.W / 2, p.H / 2 - (eye.Y + d.Y * t - GlassY) / GlassH * p.H); } var inv = S.Rot.Inv(); bool On(Vector2 q) => q.X > 24 && q.X < p.W - 24 && q.Y > 24 && q.Y < p.H - 24;
        var c0 = At(D3.Forward)!.Value; p.Ring(c0.X, c0.Y, 15, CInk, 2); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) p.Ln(c0.X + dx * 22, c0.Y + dy * 22, c0.X + dx * 34, c0.Y + dy * 34, CInk, 2); if (S.Autopilot == 0 && !S.CpuControl && Stick.Length() > 0.01f) { var q = c0 + Stick * 150; p.Ln(c0.X, c0.Y, q.X, q.Y, new Color(CAmber, 0.4f), 2); p.O(q.X, q.Y, 6, CAmber); }
        var rel = S.Vel - S.RefVel; if (S.Super != Sc.On && rel.Length > 1.5 && At(inv * rel.Norm()) is { } v && On(v)) { p.Ring(v.X, v.Y, 10, CCyan, 2.5f); p.Ln(v.X + 10, v.Y, v.X + 24, v.Y, CCyan, 2.5f); p.Ln(v.X - 10, v.Y, v.X - 24, v.Y, CCyan, 2.5f); p.Ln(v.X, v.Y - 10, v.X, v.Y - 22, CCyan, 2.5f); }
        string Rate(string id) { var to = _w.SiteNow[id].pos - S.Pos; var v = to.Norm().Dot(S.Vel - _w.SiteNow[id].vel); return Dist(to.Length) + (S.Super == Sc.On || Math.Abs(v) < 0.5 ? "" : $", {(v > 0 ? "closing" : "opening")} {Math.Abs(v):0} m/s"); }
        void Mark(D3 at, string name, Color c, bool edge, string sub = "") { var d = inv * (at - S.Pos).Norm(); if (At(d) is { } q && On(q)) { foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { p.Ln(q.X + x * 20, q.Y + y * 20, q.X + x * 10, q.Y + y * 20, c, 2.5f); p.Ln(q.X + x * 20, q.Y + y * 20, q.X + x * 20, q.Y + y * 10, c, 2.5f); } bool flip = q.X > p.W - 320; p.T(Type.Bold, name, q.X + (flip ? -30 : 30), q.Y - 4, 28, c, flip ? 1 : -1); if (sub != "") p.T(Type.Text, sub, q.X + (flip ? -30 : 30), q.Y + 22, 24, new Color(c, 0.85f), flip ? 1 : -1); } else if (edge) { var e = new Vector2((float)d.X, -(float)d.Y); e = e.Length() < 0.01f ? Vector2.Down : e.Normalized(); var m = new Vector2(p.W / 2, p.H / 2); float k = Math.Min((p.W / 2 - 40) / Math.Max(0.01f, Math.Abs(e.X)), (p.H / 2 - 40) / Math.Max(0.01f, Math.Abs(e.Y))); var a = m + e * k; var o = e.Orthogonal(); p.DrawColoredPolygon(new[] { a + e * 22, a + o * 13, a - o * 13 }, c); } }
        if (S.Super == Sc.On) _scOn = true; else if (_scOn) { _scOn = false; _dropAt = _w.Now; } if (_w.Now - _dropAt is >= 0 and < 4) { var a = "NORMAL SPACE"; float al = (float)Math.Clamp(4 - (_w.Now - _dropAt), 0, 1); p.T(Type.Bold, a, p.W / 2, p.H * 0.3f, 56, new Color(CAmber, al), 0, 6); }
        if (Radio.Count > 0 && _w.Now - RadioAt is >= 0 and < 7) { var m = Radio[^1]; int z = Pen.Fit(Type.Text, m, p.W - 60, 30); p.T(Type.Text, m, p.W / 2, p.H - 16, z, CAmber, 0); }
        foreach (var x in _w.Sys.Sites) if (x.Id != S.Target && (_w.SiteNow[x.Id].pos - S.Pos).Length < 40000) Mark(_w.SiteNow[x.Id].pos, x.Name, new Color(CCyan, 0.8f), false, Rate(x.Id)); foreach (var x in _w.PlacesAround(S.Pos, 25000)) if (x.Id != S.Target && _w.Charted.Contains(x.Id)) Mark(_w.PosOf(x.Id), x.Name, new Color(CCyan, 0.8f), false, Dist((_w.PosOf(x.Id) - S.Pos).Length)); if (S.Target != "") Mark(_w.TargetPos(S), (_w.Targets().FirstOrDefault(x => x.id == S.Target).name ?? ""), CAmber, true, _w.SiteNow.ContainsKey(S.Target) ? Rate(S.Target) : Dist((_w.TargetPos(S) - S.Pos).Length));
        GunSight(p, At, On, inv);   /* the weapons: client/src/CockpitGuns.cs */
        if (S.Warn is { } w) { var a = $"COLLISION: {w.Name}"; float bw = Math.Max(Pen.Len(Type.Bold, a, 44), 380) + 48, x = p.W / 2 - bw / 2; p.R(x, 22, bw, 92, new Color(CRed, Blink ? 0.95f : 0.6f)); var dk = new Color("0a0c0e"); p.T(Type.Bold, a, p.W / 2, 64, 44, dk, 0); p.T(Type.Bold, $"{Dist(w.Dist)} ahead, {w.Speed:0} m/s, {w.Time:0} s", p.W / 2, 100, 30, dk, 0); }
    }
}
