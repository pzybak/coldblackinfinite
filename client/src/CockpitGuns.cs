using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The weapons on the collimated sight: what fire control knows. A diamond round the locked ship with her range, closing speed and what her shield and hull read on the sensors;
/// the ring where the fixed cannon's rounds will meet her; the guns' state and what is left in the hold; and a warning when another ship has locked on to this one.</summary>
public partial class ShipView
{
    void GunSight(Pen p, Func<D3, Vector2?> at, Func<Vector2, bool> on, Quat inv)
    {
        var lockers = _w.Ships.Where(x => x != S && !x.Destroyed && x.Lock == S.Id && x.Armed).ToList();
        if (lockers.Count > 0 && S.D("sensors").Powered) { var a = lockers.Count == 1 ? $"LOCKED ON: {lockers[0].Name.ToUpper()}" : $"LOCKED ON BY {lockers.Count} SHIPS"; float w = Pen.Len(Type.Bold, a, 30) + 36; p.R(p.W / 2 - w / 2, p.H - 128, w, 44, new Color(CRed, Blink ? 0.9f : 0.45f)); p.T(Type.Bold, a, p.W / 2, p.H - 96, 30, new("0a0c0e"), 0); }
        Hostiles(p, at, on, inv);   /* computer-flown ships and an open hail: client/src/CockpitHostiles.cs */
        if (!S.Armed) return; bool up = S.D("weapons").Powered; var col = up ? CAmber : new Color(CAmber, 0.4f);
        // the guns and their ammunition, along the bottom left
        float y = p.H - 30, x = 26; var seen = new HashSet<string>();
        for (int i = 0; i < S.Guns.Length; i++)
        {
            if (S.Gun(i) is not { } g || !seen.Add(g.Id)) continue; int n = S.Guns.Count(v => v == g.Id); string left = g.Ammo == "" ? "" : $" {S.Cargo.GetValueOrDefault(g.Ammo)}";
            string t = (n > 1 ? $"{n}x " : "") + g.Name.ToUpper() + left + (g.Turret && g.Kind != "pd" ? (S.Turret == 0 ? " HOLD" : " FIRE") : ""); bool dry = g.Ammo != "" && S.Cargo.GetValueOrDefault(g.Ammo) <= 0;
            p.T(Type.Bold, t, x, y, 24, dry ? new Color(CRed, Blink ? 1 : 0.5f) : col); x += Pen.Len(Type.Bold, t, 24) + 34;
        }
        if (!up) p.T(Type.Bold, "WEAPONS: NO POWER", 26, y - 32, 26, new Color(CRed, Blink ? 1 : 0.5f));
        if (S.Shielding is { } sd) { string t = $"SHIELD {S.Shield / sd.Max * 100:0}%"; p.T(Type.Bold, t, p.W - 26, y, 24, S.Shield <= 0 ? new Color(CRed, Blink ? 1 : 0.5f) : S.D("shield").Powered ? CCyan : new Color(CCyan, 0.4f), 1); }
        // the locked ship
        if (S.Lock == "" || _w.Ship_(S.Lock) is not { Destroyed: false } t2) return; var to = t2.Pos - S.Pos; double d = to.Length; var cl = to.Norm().Dot(S.Vel - t2.Vel);
        string info = $"{Dist(d)}, {(cl > 0 ? "closing" : "opening")} {Math.Abs(cl):0} m/s" + (t2.Shielding != null ? $", shield {Math.Max(0, t2.Shield) / t2.Shielding.Max * 100:0}%" : "") + $", hull {t2.Hull:0}%";
        if (at(inv * to.Norm()) is { } q && on(q)) { float r = 26; p.Ln(q.X, q.Y - r, q.X + r, q.Y, col, 3); p.Ln(q.X + r, q.Y, q.X, q.Y + r, col, 3); p.Ln(q.X, q.Y + r, q.X - r, q.Y, col, 3); p.Ln(q.X - r, q.Y, q.X, q.Y - r, col, 3); bool flip = q.X > p.W - 360; p.T(Type.Bold, t2.Name, q.X + (flip ? -36 : 36), q.Y - 4, 28, col, flip ? 1 : -1); p.T(Type.Text, info, q.X + (flip ? -36 : 36), q.Y + 22, 22, new Color(col, 0.85f), flip ? 1 : -1); }
        else p.T(Type.Bold, $"LOCK: {t2.Name}, {info}", p.W / 2, 44, 24, col, 0);
        // where the fixed cannon's rounds meet her: lead from the ship's centre, as fire control works it
        var fixedGun = S.Guns.Select(Weaponry.Weapon).FirstOrDefault(g => g is { Turret: false, Kind: "kinetic" or "rocket" }); if (fixedGun == null || d > fixedGun.Range * 1.2) return;
        var lead = World.Lead(S.Pos, S.Vel, t2, fixedGun.Kind == "rocket" ? fixedGun.Speed + Weaponry.RocketAcc * Weaponry.RocketBurn * 0.6 : fixedGun.Speed);
        if (at(inv * lead) is { } l && on(l)) { p.Ring(l.X, l.Y, 13, col, 3); p.O(l.X, l.Y, 3, col); if (at(inv * to.Norm()) is { } q2 && on(q2)) p.Ln(q2.X, q2.Y, l.X, l.Y, new Color(col, 0.35f), 1.5f); }
    }
    readonly Dictionary<int, (string id, Node3D n, Node3D? head)> _guns = new();
    /// <summary>The guns on the hull's hardpoints, as fitted: put on or taken off as the yard changes them; a turret's head turns towards the ship locked, or back to the bow.</summary>
    void Hardpoints(World w)
    {
        var ms = Weaponry.MountsOf(S.Model);
        for (int i = 0; i < ms.Length; i++)
        {
            string id = i < S.Guns.Length ? S.Guns[i] : ""; if (_guns.TryGetValue(i, out var g) && g.id != id) { g.n.QueueFree(); _guns.Remove(i); }
            if (id != "" && !_guns.ContainsKey(i)) { var m = ms[i]; var n = Models.Make("gun_" + id, this); var up = m.Up.V(); var back = -m.Dir.V(); var x = up.Cross(back).Normalized(); n.Transform = new Transform3D(new Basis(x, back.Cross(x), back), m.Pos.V()); _guns[i] = g = (id, n, n.FindChild("head", true, false) as Node3D); }
            if (id == "" || g.head == null) continue; var aim = Vector3.Forward;
            if (S.Lock != "" && w.Ship_(S.Lock) is { Destroyed: false } t) { var l = (S.Rot.Inv() * (t.Pos - S.Pos)).V(); var b = g.n.Transform.Basis; var q = b.Inverse() * l; q.Y = 0; if (q.LengthSquared() > 1e-6) aim = q.Normalized(); }
            float want = Mathf.Atan2(-aim.X, -aim.Z); g.head.Rotation = new(0, Mathf.LerpAngle(g.head.Rotation.Y, want, 0.12f), 0);
        }
    }
}
