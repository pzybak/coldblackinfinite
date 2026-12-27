using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>A cannon round or a rocket in flight, in system coordinates: which ship fired it and who answers for it, what it is, where it is going, the gravity it falls in (the shooter's, taken once: a round lives two seconds), how old it is and how long it lasts. Lasers are not shots: they hit at once.</summary>
public class Shot { public int Id; public string From = "", By = "", Gun = "", Kind = "", Sys = ""; public D3 Pos, Vel, Dir, G; public double Age, Life, Damage; }
public partial class SaveData { public List<Shot>? Shots; public int NextShot = 1; }
/// <summary>Gunnery, from the pilot seat or the sensor station: lock (Id a ship on the contacts list, "" to let go), ahead (lock what is nearest the nose), turret (N: 0 hold fire, 1 fire on the lock).</summary>
public record CGun(string What, string Id = "", int N = 0) : Cmd;

public partial class Ship
{
    /// <summary>The weapon on each hardpoint (<see cref="Weaponry.MountsOf"/>), "" for none.</summary>
    public string[] Guns = Array.Empty<string>();
    /// <summary>The shield generator fitted ("" for none), what it holds now, and seconds since it last took a hit.</summary>
    public string ShieldGen = ""; public double Shield, ShieldQuiet = 99;
    /// <summary>The ship the guns are locked on, and whether the turrets fire on it (1) or hold (0).</summary>
    public string Lock = ""; public int Turret = 1;
    /// <summary>Seconds until each hardpoint can fire again.</summary>
    [NoNet] public double[] Cool = Array.Empty<double>();
    /// <summary>Who last hurt her and when: who answers if she is lost.</summary>
    [NoNet] public string HitBy = ""; [NoNet] public double HitAt = -99;
    /// <summary>Energy the guns drew since the last systems step, kJ; when she was lost.</summary>
    [JsonIgnore] public double GunKj, Sunk; [NoNet] public double GunKw;
    [JsonIgnore] public Mount[] Mounts => Weaponry.MountsOf(Model);
    public WeaponDef? Gun(int i) => i < Guns.Length ? Weaponry.Weapon(Guns[i]) : null;
    [JsonIgnore] public ShieldDef? Shielding => Weaponry.Shield(ShieldGen);
    [JsonIgnore] public bool Armed { get { foreach (var g in Guns) if (g != "") return true; return false; } }
    /// <summary>The weapons and the shield devices draw nothing at all until something is fitted.</summary>
    bool Unfitted(string dev) => dev switch { "weapons" => !Armed, "shield" => ShieldGen == "", _ => false };
    /// <summary>Sizes the hardpoint lists to the hull: saves and ships from before there were guns have none.</summary>
    public void Rearm() { int n = Mounts.Length; if (Guns.Length != n) { var g = new string[n]; for (int i = 0; i < n; i++) g[i] = i < Guns.Length ? Guns[i] ?? "" : ""; Guns = g; } if (Cool.Length != n) Cool = new double[n]; }
    /// <summary>After loading: devices and load priorities added to the list since the save was made are put in, and the hardpoints sized to the hull.</summary>
    public void Refit()
    {
        var defs = Def.Devices; if (Devs.Length < defs.Length) { var l = Devs.ToList(); for (int i = l.Count; i < defs.Length; i++) l.Add(new Dev { Circuit = defs[i].Circuit }); Devs = l.ToArray(); }
        var pr = EngRoom.Prio(); if (Prio.Length < pr.Length) { var l = Prio.ToList(); for (int i = l.Count; i < pr.Length; i++) l.Add(pr[i]); Prio = l.ToArray(); } Rearm();
    }
    static readonly StructureDef.DeviceDef WDef = StructureDef.ShipDevices.First(d => d.Id == "weapons"), SDef = StructureDef.ShipDevices.First(d => d.Id == "shield");

    /// <summary>Ten times a second, before the circuits are summed: what the guns drew since the last step, and the shield's charge and draw. A shield with no power behind it fades in a few seconds.</summary>
    void ArmsStep(double dt)
    {
        GunKw += (GunKj / dt - GunKw) * 0.3; GunKj = 0; if (GunKw < 0.01) GunKw = 0; D("weapons").Work = Math.Clamp(GunKw / (WDef.Work - WDef.Idle), 0, 3);   /* a gun fires in pulses; the circuit sees them smoothed over half a second or so */   /* lasers firing flat out can ask more of the circuit than its plug is rated for */
        var sd = Shielding; var sv = D("shield"); if (sd == null) { Shield = 0; sv.Work = 0; return; }
        ShieldQuiet += dt; bool charge = Shield < sd.Max && ShieldQuiet >= sd.Delay;
        sv.Work = Math.Clamp(((charge ? sd.Kw : sd.Idle) - SDef.Idle) / (SDef.Work - SDef.Idle), 0, 1.5);
        if (!sv.Powered) Shield = Math.Max(0, Shield - sd.Max / Weaponry.ShieldFade * dt); else if (charge) Shield = Math.Min(sd.Max, Shield + sd.Regen * dt);
    }

    static double SegDist(D3 p, D3 a, D3 b) { var ab = b - a; double l = ab.LengthSq, t = l < 1e-12 ? 0 : Math.Clamp((p - a).Dot(ab) / l, 0, 1); return (a + ab * t - p).Length; }
    /// <summary>A hit that went through the plating at a point (ship's axes), going one way: what it meets inside. The hole lets the air out where plating meets space, machines near its track are damaged and their cables cut,
    /// the computer's data lines can be severed, the reactor hit, a duct cut, a fire started. Returns the room it came into and its track, or room -1 if it went into nothing that matters.</summary>
    public (int room, D3 a, D3 b) Pierced(D3 lp, D3 ld, double dmg, string kind, string cause, double now, ref Rng r)
    {
        var defs = Def.Devices; int room = -1; D3 at = lp; double reach = Weaponry.Reach(kind);
        for (double k = 0; k <= reach && room < 0; k += 0.2) { var q = lp + ld * k; for (int i = 0; i < Def.Rooms.Count; i++) if (Def.Rooms[i].Box.Has(q)) { room = i; at = q; break; } }
        if (room < 0) return (-1, lp, lp);
        var rb = Def.Rooms[room].Box; var end = at + ld * reach; bool rocket = kind == "rocket";
        if (r.Unit() < (rocket ? 1 : kind == "kinetic" ? 0.55 : 0.3)) { int hr = room; var hp = at; double bd = double.MaxValue; for (int i = 0; i < Def.Rooms.Count; i++) foreach (var q in Def.OuterWall(i)) { var d = (q - lp).LengthSq; if (d < bd) { bd = d; hr = i; hp = q; } }
            AddFault("breach", "", hr, hp, rocket ? 0.8 : kind == "kinetic" ? 0.25 : 0.15, cause, now); }
        for (int k = 0; k < Devs.Length; k++)
        {
            if (Unfitted(defs[k].Id)) continue; var fp = FixPos(k); double d = SegDist(fp, at, end); if (d > 1.3) continue; double near = 1 - d / 1.3; var n = defs[k].Name; int fr = defs[k].Room;
            if (r.Unit() < 0.2 + 0.8 * near) { var h0 = Devs[k].Health; Devs[k].Health = Math.Max(0, h0 - dmg * 3 * near); if (h0 > 20 && Devs[k].Health <= 20) AddFault("device", n, fr, fp, 1, cause, now); }
            if (Devs[k].Cable && r.Unit() < 0.3 * near) { var fb = Def.Rooms[fr].Box; Devs[k].Cable = false; AddFault("cable", n, fr, new(Math.Clamp(fp.X + 0.1, fb.Min.X + 0.05, fb.Max.X - 0.05), 1.75, fp.Z), 1, cause, now); }
        }
        if (r.Unit() < (rocket ? 0.35 : 0.12) && Computers.Length > 0 && Computers[0].Wiring.Where(w => w is not ("" or "terminal")).ToArray() is { Length: > 0 } lines)
            AddFault("data", lines[r.Int(0, lines.Length - 1)], room, new(Math.Clamp(at.X, rb.Min.X + 0.1, rb.Max.X - 0.1), rb.Max.Y - 0.15, Math.Clamp(at.Z, rb.Min.Z + 0.1, rb.Max.Z - 0.1)), 1, cause, now);
        if (room == Def.Engine && r.Unit() < (rocket ? 0.5 : 0.1)) { Reactor = Math.Max(15, Reactor - dmg * 1.5); AddFault("device", "Reactor", room, Def.ReactorFault, 1, cause, now); }
        if (r.Unit() < (rocket ? 0.4 : 0.1)) { var c = rb.Center; AddFault("duct", $"{Def.Rooms[room].Name} duct", room, new(c.X + rb.Size.X * 0.3, rb.Max.Y - 0.2, c.Z), 1, cause, now); }
        if (r.Unit() < (rocket ? 0.45 : kind == "energy" ? 0.15 : 0.04)) Rooms[room].Fire = Math.Max(Rooms[room].Fire, 0.2);
        return (room, at, end);
    }
}

/// <summary>Ship combat: guns fire from the pilot seat, the gunnery station or the ship's computer, rounds and rockets fly, shields take what they can, and the rest goes into the hull and what is behind it.
/// Everything is decided on the server once a tick at its end, when every ship and body agrees on the time; clients see it as events (gun, rocket, hit, pd, dry) and draw from those.</summary>
public partial class World
{
    /// <summary>Rounds and rockets in flight, in every system.</summary>
    public List<Shot> Shots = new(); int _nextShot = 1;
    /// <summary>Ships nobody owns that fly and fight on their own, like the target drone: their owner starts so.</summary>
    public const string Npc = "npc:";
    public static bool IsNpc(Ship s) => s.Owner.StartsWith(Npc);
    /// <summary>How far round a hull its shield sits, m.</summary>
    public const double ShieldPad = 1.4;
    /// <summary>How near the target drone lets a ship come before it locks on and fires, m.</summary>
    public const double DroneReach = 2200;

    /// <summary>A ship that can be hit: in flight or on the ground, not berthed, not in supercruise.</summary>
    static bool Hittable(Ship t) => !t.Destroyed && t.Dock == DockState.Free && t.Super == Sc.Off;
    /// <summary>Whether a ship's guns may fire: in flight, the drive quiet, the weapons powered.</summary>
    static bool Ready(Ship s) => !s.Destroyed && s.Dock == DockState.Free && s.Super == Sc.Off && s.Jumping == 0 && s.D("weapons").Powered;
    /// <summary>Who sits at a ship's controls with leave to use them.</summary>
    Player? PilotOf(Ship s) { foreach (var p in People) if (p.Seated && !p.Dead && RoomOf(p).ship == s && May(p, s.Owner)) return p; return null; }
    /// <summary>A fixed gun's line: crossing the ship's centre line at <see cref="Weaponry.Converge"/> ahead, at the height of the sight.</summary>
    static D3 Bore(Mount m) => (new D3(0, 1.2, -Weaponry.Converge) - m.Pos).Norm();
    /// <summary>Where to aim a round of this speed fired from a ship moving so, to meet a target: the target's place when the round gets there.</summary>
    public static D3 Lead(D3 from, D3 vel, Ship t, double speed)
    {
        var r = t.Pos - from; var v = t.Vel - vel; double tt = r.Length / speed; for (int i = 0; i < 4; i++) tt = (r + v * tt).Length / speed; return (r + v * tt).Norm();
    }

    /// <summary>Once a tick, for the current system, at the end of the tick: the target drone picks its mark, every gun that is told to fires, rounds and rockets fly and hit.</summary>
    void Guns()
    {
        if (Mirror) return; Fly();   /* what was in flight moves on first: a round fired now leaves the muzzle where the ship is at the end of this tick */
        if (_scan % 6 == 2) Musters(); if (_scan % 120 == 5) Strays(); if (_scan % 60 == 29) { Patrols(); Sightings(); }   /* computer-flown wings: sim/Wings.cs, sim/Ambush.cs */
        foreach (var s in Ships)
        {
            if (s.SysId != SysHere || s.Destroyed || !s.Armed) continue; if (s.Cool.Length != s.Guns.Length) s.Rearm();
            for (int i = 0; i < s.Cool.Length; i++) if (s.Cool[i] > -Dt) s.Cool[i] -= Dt;
            if (s.Ai != null) Dogfight(s); else if (IsNpc(s)) Drone(s); else if (s.Lock != "" && _scan % 30 == 7 && !(Ship_(s.Lock) is { } lk && Hittable(lk) && Contacts(s).Any(c => c.Id == lk.Id))) { s.Lock = ""; Say(s, "Weapons: lock lost"); }
            if (!Ready(s)) continue; var ms = s.Mounts; Player? pilot = null; bool asked = false;
            for (int i = 0; i < ms.Length && i < s.Guns.Length; i++)
            {
                var w = s.Gun(i); if (w == null || s.Cool[i] > 0) continue; var m = ms[i]; var at = s.Pos + s.Rot * m.Pos;
                if (!w.Turret)
                {
                    if (s.Ai != null) { if (w.Kind == "rocket" ? s.Ai.Alt : s.Ai.Fire) Fire(s, i, w, at, Spread(s.Rot * Bore(m), w.Spread), s.Owner); continue; }
                    if (!asked) { pilot = PilotOf(s); asked = true; } if (pilot == null || !(w.Kind == "rocket" ? pilot.In.Alt : pilot.In.Fire)) continue;
                    Fire(s, i, w, at, Spread(s.Rot * Bore(m), w.Spread), pilot.Id); continue;
                }
                if (w.Kind == "pd") { Defend(s, i, w, at); continue; }
                if (s.Turret == 0 || Ship_(s.Lock) is not { } t || !Hittable(t) || t.SysId != s.SysId || (t.Pos - at).Length > w.Range) continue;
                var gunner = OperatorOf(s); if (gunner == null && !s.D("computer").Powered) continue;
                var dir = Lead(at, s.Vel, t, w.Speed); if (dir.Dot(s.Rot * m.Up) < -0.05) continue;   /* below the turret's ring: the hull is in the way */
                Fire(s, i, w, at, Spread(dir, s.Ai != null ? 0.005 + (1 - s.Ai.Skill) * 0.018 : gunner != null ? Weaponry.GunnerSpread : Weaponry.ComputerSpread), gunner?.Id ?? s.Owner);
            }
        }
        if (_scan % 60 == 23) Ships.RemoveAll(s => s.Destroyed && IsNpc(s) && Now - s.Sunk > 5);
    }
    /// <summary>The target drone: locks the nearest crewed ship that comes within reach and lets its turret work.</summary>
    void Drone(Ship s)
    {
        if (s.Lock != "" && Ship_(s.Lock) is { } t) { var to = (t.Pos - s.Pos).Norm(); var f = s.Rot * D3.Forward; f -= to * f.Dot(to); if (f.Length > 1e-6) s.Rot = Quat.Slerp(s.Rot, Quat.Look(f.Norm(), to), 0.01); }   /* rolls its back, and the turret on it, towards what it has locked */
        if (_scan % 30 != 11) return; Ship? best = null; double bd = DroneReach;
        foreach (var o in Ships) if (o != s && !IsNpc(o) && Hittable(o) && o.SysId == s.SysId && (o.Pos - s.Pos).Length is var d && d < bd) { bd = d; best = o; }
        s.Lock = best?.Id ?? ""; s.Turret = 1;
    }
    /// <summary>One shot from a hardpoint: ammunition from the hold, energy from the circuit, the cooldown that keeps its rate; a laser hits at once, a round or rocket is let go.</summary>
    void Fire(Ship s, int i, WeaponDef w, D3 at, D3 dir, string by)
    {
        if (w.Ammo != "")
        {
            if (s.Cargo.GetValueOrDefault(w.Ammo) - s.Sealed.GetValueOrDefault(w.Ammo) < 1) { s.Cool[i] = 0.5; if (!Recent(s.Id + "dry" + i, 6)) { Say(s, $"{w.Name}: out of {Items.Get(w.Ammo).Name.ToLower()}"); Event("dry", s.Id, i); } return; }
            if (--s.Cargo[w.Ammo] <= 0) s.Cargo.Remove(w.Ammo);
        }
        s.GunKj += w.Kw / w.Rate; s.Cool[i] = Math.Max(s.Cool[i], -Dt) + 1 / w.Rate; var l = s.Rot.Inv() * dir;
        if (w.Speed <= 0)
        {
            var (t, d, lp, ld, sh) = Beam(s, at, dir, w.Range); Event("gun", s.Id, i, $"{l.X:0.#####} {l.Y:0.#####} {l.Z:0.#####} {(t != null ? d : w.Range):0.#} 0 0");
            if (t != null) Hit(t, lp, ld, w.Damage, w.Kind, s, by, w.Name, sh, 0); return;
        }
        var shot = new Shot { Id = _nextShot++, From = s.Id, By = by, Gun = w.Id, Kind = w.Kind, Sys = s.SysId, Pos = at, Dir = dir, Vel = s.Vel + dir * w.Speed, G = Sys.Gravity(at, BodyNow), Life = w.Kind == "rocket" ? Weaponry.RocketLife : w.Range / w.Speed, Damage = w.Damage };
        Shots.Add(shot); Event(w.Kind == "rocket" ? "rocket" : "gun", s.Id, i, $"{l.X:0.#####} {l.Y:0.#####} {l.Z:0.#####} {w.Range:0} {w.Speed:0} {shot.Id}");
    }
    /// <summary>Point defence: the nearest rocket closing on the ship within reach, shot at; about one burst in two stops it.</summary>
    void Defend(Ship s, int i, WeaponDef w, D3 at)
    {
        Shot? best = null; double bd = w.Range;
        foreach (var sh in Shots) if (sh.Kind == "rocket" && sh.Life > 0 && sh.Sys == s.SysId && sh.From != s.Id && (sh.Pos - at).Length is var d && d < bd && (sh.Vel - s.Vel).Dot(at - sh.Pos) > 0) { bd = d; best = sh; }
        if (best == null) return; s.GunKj += w.Kw / w.Rate; s.Cool[i] = Math.Max(s.Cool[i], -Dt) + 1 / w.Rate; bool kill = _r.Unit() < Weaponry.PdKill; if (kill) best.Life = -1;
        var l = s.Rot.Inv() * (best.Pos - s.Pos); Event("pd", s.Id, i, $"{l.X:0.##} {l.Y:0.##} {l.Z:0.##} {best.Id} {(kill ? 1 : 0)}");
    }
    /// <summary>Every round and rocket in this system moves on a tick and is tested against every ship it could reach; rockets burn for their first seconds and go off near a hull.</summary>
    void Fly()
    {
        bool any = false;
        foreach (var sh in Shots)
        {
            if (sh.Sys != SysHere || sh.Life <= 0) continue; any = true; var p0 = sh.Pos; bool rocket = sh.Kind == "rocket";
            if (rocket && sh.Age < Weaponry.RocketBurn) sh.Vel += sh.Dir * (Weaponry.RocketAcc * Dt); sh.Vel += sh.G * Dt; sh.Pos += sh.Vel * Dt; sh.Age += Dt;
            Ship? best = null; double bt = 2; D3 bp = default, bdir = default; bool bsh = false;
            foreach (var t in Ships)
            {
                if (t.Id == sh.From || t.SysId != sh.Sys || !Hittable(t)) continue; var a = p0 - (t.Pos - t.Vel * Dt); var b = sh.Pos - t.Pos; double reach = ReachOf(t.H) + 2;
                if (SegLen(a, b) > reach) continue; var inv = t.Rot.Inv(); var la = inv * a; var lb = inv * b;
                var (u, onShield) = Struck(t, la, lb, rocket ? Weaponry.RocketFuse * 0.3 : 0); if (u < bt) { bt = u; best = t; bp = la + (lb - la) * u; bdir = (lb - la).Norm(); bsh = onShield; }
            }
            if (best != null) { sh.Life = -1; var w = Weaponry.Weapon(sh.Gun); Hit(best, bp, bdir, sh.Damage, sh.Kind, Ship_(sh.From), sh.By, w?.Name ?? sh.Gun, bsh, sh.Id); }
            else if (sh.Age >= sh.Life) sh.Life = -1;
        }
        if (any) Shots.RemoveAll(sh => sh.Sys == SysHere && sh.Life <= 0);
    }
    static readonly Dictionary<string, (D3, D3)> _bubble = new();
    /// <summary>A hull's shield: an ellipsoid round its outline with <see cref="ShieldPad"/> to spare, its centre and half-axes in the ship's axes.</summary>
    public static (D3 c, D3 e) Bubble(HullDef h)
    {
        lock (_bubble)
        {
            if (_bubble.TryGetValue(h.Id, out var r)) return r; var lo = new D3(1e9, 1e9, 1e9); var hi = -1 * lo; foreach (var b in h.Outline) { lo = new(Math.Min(lo.X, b.Min.X), Math.Min(lo.Y, b.Min.Y), Math.Min(lo.Z, b.Min.Z)); hi = new(Math.Max(hi.X, b.Max.X), Math.Max(hi.Y, b.Max.Y), Math.Max(hi.Z, b.Max.Z)); }
            var c = (lo + hi) / 2; var e = (hi - lo) / 2 + new D3(ShieldPad, ShieldPad, ShieldPad); double k = 1;
            foreach (var b in h.Outline) for (int i = 0; i < 8; i++) { var q = new D3((i & 1) == 0 ? b.Min.X : b.Max.X, (i & 2) == 0 ? b.Min.Y : b.Max.Y, (i & 4) == 0 ? b.Min.Z : b.Max.Z) - c; k = Math.Max(k, new D3(q.X / (e.X - 0.5), q.Y / (e.Y - 0.5), q.Z / (e.Z - 0.5)).Length); }
            return _bubble[h.Id] = (c, e * k);
        }
    }
    static readonly Dictionary<string, double> _reach = new();
    /// <summary>How far from a hull's origin any of it reaches, m.</summary>
    public static double ReachOf(HullDef h) { lock (_reach) { if (_reach.TryGetValue(h.Id, out var r)) return r; var (bc, be) = Bubble(h); double m = bc.Length + Math.Max(be.X, Math.Max(be.Y, be.Z)); foreach (var (c, r0) in h.Spheres) m = Math.Max(m, c.Length + r0); foreach (var b in h.Outline) for (int k = 0; k < 8; k++) m = Math.Max(m, new D3((k & 1) == 0 ? b.Min.X : b.Max.X, (k & 2) == 0 ? b.Min.Y : b.Max.Y, (k & 4) == 0 ? b.Min.Z : b.Max.Z).Length); return _reach[h.Id] = m; } }
    static double SegLen(D3 a, D3 b) { var ab = b - a; double l = ab.LengthSq, t = l < 1e-12 ? 0 : Math.Clamp(-a.Dot(ab) / l, 0, 1); return (a + ab * t).Length; }
    /// <summary>A laser pulse: the first ship along its line within range, how far, the point and direction in that ship's axes, and whether her shield took it.</summary>
    (Ship? t, double d, D3 lp, D3 ld, bool shield) Beam(Ship s, D3 at, D3 dir, double range)
    {
        Ship? best = null; double bt = 2; D3 bp = default, bd = default; bool bs = false; var seg = dir * range;
        foreach (var t in Ships)
        {
            if (t == s || t.SysId != s.SysId || !Hittable(t)) continue; var a = at - t.Pos; if (SegLen(a, a + seg) > ReachOf(t.H) + 2) continue; var inv = t.Rot.Inv(); var la = inv * a; var lb = inv * (a + seg);
            var (u, sh) = Struck(t, la, lb, 0); if (u < bt) { bt = u; best = t; bp = la + (lb - la) * u; bd = (lb - la).Norm(); bs = sh; }
        }
        return (best, bt * range, bp, bd, bs);
    }
    /// <summary>Where along a segment (ship's axes, 0 to 1) something first meets a ship: her shield bubble while it holds, else her plating. Above 1 for a miss.</summary>
    public static (double u, bool shield) Struck(Ship t, D3 a, D3 b, double grow)
    {
        var d = b - a; double best = 2;
        if (t.Shield > 0 && t.ShieldGen != "")
        {
            var (c, e) = Bubble(t.H); D3 U(D3 v) => new(v.X / e.X, v.Y / e.Y, v.Z / e.Z); var ua = U(a - c);
            if (ua.Length >= 1) { double u = RaySphere(ua, U(d), D3.Zero, 1 + grow / Math.Min(e.X, Math.Min(e.Y, e.Z))); if (u <= 1) return (u, true); }   /* a segment that starts inside the bubble is leaving it, or came in through it already */
        }
        foreach (var bx in t.H.Outline) { double u = (grow > 0 ? bx.Grow(grow) : bx).Ray(a, d); if (u < best) best = u; }
        return (best, false);
    }
    static double RaySphere(D3 o, D3 d, D3 c, double r)
    {
        var m = o - c; double A = d.LengthSq, B = m.Dot(d), C = m.LengthSq - r * r; if (A < 1e-12) return C <= 0 ? 0 : 2; double disc = B * B - A * C; if (disc < 0) return 2;
        double u = (-B - Math.Sqrt(disc)) / A; return u >= 0 ? u : C <= 0 ? 0 : 2;
    }

    /// <summary>Players' ships are spared one another's fire on a protected server, an offline player's on one that keeps the absent safe, everybody's in lawful space on a server that keeps the peace there, and a new pilot's for a while (<see cref="NoFight"/>).</summary>
    bool Spared(string by, Ship t) => Who(by) is { } p && Who(t.Owner) is { } v && v != p && NoFight(p, v, t) != null;
    /// <summary>Something struck a ship at a point (her axes), going one way. The shield takes what it can; the rest comes off the hull, and some of it gets through to what is behind. A hull worn to nothing is the ship lost.</summary>
    void Hit(Ship t, D3 lp, D3 ld, double dmg, string kind, Ship? from, string by, string what, bool onShield, int shot)
    {
        if (Spared(by, t)) { Event("hit", t.Id, 0, $"{lp.X:0.##} {lp.Y:0.##} {lp.Z:0.##} {(onShield ? "shield" : "hull")} {kind} {shot} {by}"); return; }
        t.ShieldQuiet = 0; if (by != "" && by != t.Owner) { t.HitBy = by; t.HitAt = Now; } if (t.Ai != null) Provoked(t, from, by); else if (from != null) Clash(by, from, t);   /* sim/Holdups.cs */
        string where = "hull";
        if (onShield)
        {
            double take = dmg * Weaponry.ShieldTakes(kind); if (take <= t.Shield) { t.Shield -= take; dmg = 0; where = "shield"; }
            else { dmg *= 1 - t.Shield / take; t.Shield = 0; where = "broke"; t.Note(Now, "Shield down"); var (u, _) = Struck(t, lp, lp + ld * 30, 0); if (u <= 1) lp += ld * (30 * u); else dmg = Math.Min(dmg, 0); }
        }
        Event("hit", t.Id, dmg, $"{lp.X:0.##} {lp.Y:0.##} {lp.Z:0.##} {where} {kind} {shot} {by}");
        if (dmg <= 0 || t.Safe) return; var cause = $"{what} fire from {from?.Name ?? "another ship"}";
        double was = t.Hull; t.Hull = Math.Max(0, t.Hull - dmg * Weaponry.HullTakes(kind) / Weaponry.ArmourOf(t.Model) * 100); Crime(by, from, t, false); Capture(by, t); if (was >= 25 && t.Hull < 25 && t.Hull > 0 && t.Ai == null) Say(t, "HULL CRITICAL. Suits on");
        if (t.Hull <= 0) { Sink(t, cause, by, from); return; }
        if (_r.Unit() >= Weaponry.Pierce(kind) * (1 + (100 - t.Hull) / 100)) return;   /* worn plating lets more through */
        var (room, a, b) = t.Pierced(lp, ld, dmg, kind, cause, Now, ref _r); if (room < 0) return;
        foreach (var p in People.ToList()) if (!p.Dead && p.Frame == t.Id && InShipEnvelope(p) && SegDistW(p.Pos + new D3(0, 1, 0), a, b) < 0.7) Hurt(p, "torso", dmg * (kind == "rocket" ? 1.2 : 2.5), cause);
    }
    static double SegDistW(D3 p, D3 a, D3 b) { var ab = b - a; double l = ab.LengthSq, t = l < 1e-12 ? 0 : Math.Clamp((p - a).Dot(ab) / l, 0, 1); return (a + ab * t - p).Length; }

    /// <summary>A ship's hull is gone: what is left of her hold drifts as wreckage to be picked over, those aboard in suits drift by it, and her insurance answers (<see cref="Destroy"/>). Lost to the police or a navy, the policy is void.
    /// The hook for what comes later: salvage of the hull itself.</summary>
    internal void Sink(Ship t, string cause, string by, Ship? from)
    {
        if (t.Destroyed || t.Safe) return; Crime(by, from, t, true); Destroy(t, "was destroyed by " + char.ToLowerInvariant(cause[0]) + cause[1..], false, from?.Role is "police" or "navy"); t.Sunk = Now; t.Lock = ""; t.Shield = 0;
        if (Who(by) is { } k && k.Id != t.Owner) Tell(k, $"{t.Name} destroyed");
        if (t.Ai != null) Downed(t, by); else { Unmarked(t); Hunt(by, t); }   /* sim/Wings.cs; bounties: sim/Bounties.cs */
    }
    /// <summary>The hold of a ship lost in flight, spread in crates round where she was, as a find on an orbit through that point round whatever she was nearest. Some of it burns with her.
    /// A player's lasts longer (<see cref="WreckKeep"/>), so its owner can go back for what is left; with nothing left of the hold there is a wreck only if somebody is coming out of her alive (always).</summary>
    public Find? Wreckage(Ship t, bool always = false)
    {
        var goods = t.Cargo.Where(kv => kv.Value > 0).Select(kv => (kv.Key, n: (int)Math.Round(kv.Value * _r.Range(0.4, 0.8)))).Where(x => x.n > 0).ToList(); if (goods.Count == 0 && !always) return null;
        int body = Escort(t); var f = new Find { Id = Sys.Ref($"fx{_nextFind++}"), Kind = "pod", Sys = Sys.Id, Born = Now, Ends = Now + (IsNpc(t) || t.Ai != null || Who(t.Owner) == null ? 1800 : WreckKeep) };
        f.Site = Circle(body, t.Pos, t.Vel); f.Site.Id = f.Id; f.Site.Name = $"Wreckage: {t.Name}"; f.Site.Type = "Wreckage"; f.Site.Def = "pod"; f.Site.Seed = _r.Next(); Finds.Add(f); Plant(_here, f);
        int crates = 0, total = 0;
        foreach (var (g, n0) in goods) { int n = n0, each = Math.Max(1, (int)(12 / Items.Get(g).Bulk)); while (n > 0 && crates < 16) { int k = Math.Min(each, n); n -= k; total += k; crates++; Lay(new Drop { Id = _nextDrop++, Frame = f.Id, Big = "crate", Items = new() { [g] = k }, Pos = new D3(_r.Range(-4, 4), _r.Range(-2, 2), _r.Range(-4, 4)), Turn = _r.Range(-3, 3), Expires = f.Ends + 600 }); } }
        f.Need = goods.Count > 0 ? goods[0].Key : ""; f.Qty = total; return f;
    }
    /// <summary>A circular orbit round a body through a point, in the plane the point is moving in: where a find left by a ship can stay near where she was.</summary>
    SiteDef Circle(int body, D3 pos, D3 vel)
    {
        double t = _here.BodyAt; var rel = pos - BodyNow[body]; var rv = vel - Sys.BodyVel(body, t); var n = rel.Cross(rv); n = n.Length > 1e-9 * Math.Max(1, rel.Length * rv.Length) ? n.Norm() : D3.Up;
        double incl = DMath.Acos(Math.Clamp(n.Y, -1, 1)), si = DMath.Sin(incl), lan = si < 1e-9 ? 0 : DMath.Atan2(n.X / si, n.Z / si); double cl = DMath.Cos(lan), sl = DMath.Sin(lan), ci = DMath.Cos(incl);
        var e1 = new D3(cl, 0, -sl); var e2 = new D3(-ci * sl, si, -ci * cl); double R = Math.Max(1, rel.Length), M = DMath.Atan2(rel.Dot(e2), rel.Dot(e1)), mean = Math.Sqrt(Sys.Bodies[body].Mu / (R * R * R));
        double m0 = (M - mean * t) % Math.Tau; if (m0 < 0) m0 += Math.Tau; return new SiteDef { Body = body, Sma = R, Incl = incl, Lan = lan, M0 = m0 };
    }

    /// <summary>The faction whose law holds over a ship in flight: a lawful station's traffic control within hail range, else the lawful power that holds the system; none in lawless or wild space.</summary>
    public (string faction, string where, string speaker) SpaceLaw(Ship s)
    {
        SiteDef? st = null; double bd = Civ.HailRange;
        foreach (var x in Sys.Sites) if (x.Def == "station" && x.Faction != "" && Civ.Of(x.Faction).Lawful && SiteNow.TryGetValue(x.Id, out var sp) && (sp.pos - s.Pos).Length is var d && d < bd) { bd = d; st = x; }
        if (st != null) return (st.Faction, st.Name, $"{st.Name} traffic control");
        if (Stars.Get(s.SysId) is not { } star || star.Claim.IsWild || star.Claim.Lawless) return ("", "", "");
        foreach (var f in star.Claim.Owners) if (Civ.Of(f).Lawful) return (f, star.Name, $"{Civ.Of(f).Short} patrol"); return ("", "", "");
    }
    /// <summary>Firing on another player's ship where a faction keeps law is assault; destroying her is murder, unless that power has a bounty out on her owner: a wanted transponder is fair game in the space of the power that wants it.
    /// Out where nobody keeps law, only the word that gets round: standing with every lawful power falls for a kill (not of somebody with a power's bounty on them), and the bounties answer (sim/Bounties.cs).</summary>
    void Crime(string by, Ship? from, Ship t, bool kill)
    {
        if (Mirror || Who(by) is not { } p || Who(t.Owner) is not { } v || v == p || p.Crew.Contains(v.Id) || v.Crew.Contains(p.Id)) return;
        var (faction, where, speaker) = SpaceLaw(t);
        if (faction == "") { if (kill && !Bounties.Any(b => b.Target == v.Id && b.Warrant)) foreach (var f in Civ.All) if (f.Lawful) Repute(p, f.Name, Civ.WildKillRep, $"destroying {v.Name}'s ship"); return; }
        if (WarrantOn(v, faction) != null) return;
        if (kill) Book(p, faction, where, speaker, $"destroying {v.Name}'s ship {t.Name}", Civ.ShipKillFine, Civ.ShipKillRep);
        else if (!Recent(p.Id + "fire" + t.Id, 120)) Book(p, faction, where, speaker, $"firing on {v.Name}'s ship {t.Name}", Civ.ShipFireFine, Civ.ShipFireRep);
    }

    /// <summary>The gunnery commands: from the pilot seat or the sensor station of a ship one has leave to use.</summary>
    void GunCmd(Player p, CGun c)
    {
        var s = RoomOf(p).ship; if (s == null || s.Destroyed || !May(p, s.Owner) || !(p.Seated || OperatorOf(s) == p)) return;
        switch (c.What)
        {
            case "lock": if (c.Id == "") { s.Lock = ""; break; } if (c.Id != s.Id && s.D("sensors").Powered && Contacts(s).Any(x => x.Id == c.Id && x.Kind is "ship" or "distress" or "hostile" or "police" or "wanted") && Ship_(c.Id) is { } t) { s.Lock = t.Id; Say(s, $"Weapons: locked on {t.Name}"); } break;
            case "ahead":
                {
                    if (!s.D("sensors").Powered) break; var nose = s.Rot * D3.Forward; Ship? best = null; double ba = 0.35;
                    foreach (var x in Contacts(s)) if (x.Kind is "ship" or "distress" or "hostile" or "police" or "wanted" && x.Id != s.Lock && Ship_(x.Id) is { } o && Hittable(o) && DMath.Acos(Math.Clamp((o.Pos - s.Pos).Norm().Dot(nose), -1, 1)) is var a && a < ba) { ba = a; best = o; }
                    if (best != null) { s.Lock = best.Id; Say(s, $"Weapons: locked on {best.Name}"); } else if (s.Lock != "") { s.Lock = ""; Say(s, "Weapons: lock released"); }
                    break;
                }
            case "turret": s.Turret = Math.Clamp(c.N, 0, 1); break;
        }
    }
    /// <summary>The yard fits a weapon on a hardpoint (N) or a shield generator, taking half of what the old one cost off the price; with no Id it takes the old one off for half its price.</summary>
    void Fit(Player p, CTrade t, Ship? ship, Func<int, bool> pay)
    {
        if (ship == null) return; ship.Rearm();
        if (t.What == "weapon")
        {
            var ms = ship.Mounts; if (t.N < 0 || t.N >= ms.Length) return; var old = Weaponry.Weapon(ship.Guns[t.N]);
            if (t.Id == "") { if (old == null) return; ship.Guns[t.N] = ""; p.Credits += old.Price / 2; Spent(ship, -old.Price / 2); Event("cash", p.Id, 1); ship.Note(Now, $"{old.Name} taken off: {ms[t.N].Name}"); return; }
            var w = Weaponry.Weapon(t.Id); if (w == null || w == old || !Weaponry.Fits(w, ms[t.N]) || !pay(w.Price - (old?.Price ?? 0) / 2)) return; Spent(ship, w.Price - (old?.Price ?? 0) / 2); ship.Guns[t.N] = w.Id; ship.Cool[t.N] = 0; ship.Note(Now, $"{w.Name} fitted: {ms[t.N].Name}");
        }
        else
        {
            var old = ship.Shielding;
            if (t.Id == "") { if (old == null) return; ship.ShieldGen = ""; ship.Shield = 0; p.Credits += old.Price / 2; Spent(ship, -old.Price / 2); Event("cash", p.Id, 1); ship.Note(Now, $"{old.Name} taken out"); return; }
            var sd = Weaponry.Shield(t.Id); if (sd == null || sd == old || !pay(sd.Price - (old?.Price ?? 0) / 2)) return; Spent(ship, sd.Price - (old?.Price ?? 0) / 2); ship.ShieldGen = sd.Id; ship.Shield = 0; ship.ShieldQuiet = 99; ship.Note(Now, $"{sd.Name} fitted");
        }
    }
    /// <summary>A target drone: an unmanned Kestrel with a light shield and a turret its computer works badly, that fires on whoever comes near. For the playtest and the debug console.</summary>
    public Ship Drone(Ship near, double dist)
    {
        var d = Ship.New($"ship{_nextShip++}", "Target drone", "kestrel"); foreach (var x in d.Faults.ToList()) d.Repair(x); foreach (var b in d.Breakers) b.Closed = true; d.Owner = Npc + "drone"; d.SysId = near.SysId;
        d.Pos = near.Pos + near.Rot * new D3(0, 0, -dist); d.Rot = (near.Rot * Quat.Axis(D3.Up, 2.4)).Norm(); d.Vel = d.RefVel = near.Vel; d.Ref = near.Ref; d.Assist = false; d.Rearm(); d.Guns[2] = "turret"; d.ShieldGen = "shield"; d.Shield = Weaponry.Shield("shield")!.Max;
        d.Cargo["shells"] = 300; d.Cargo["machine"] = 3; d.Cargo["electronics"] = 4; d.Grid.Fix(d.Cargo, HoldSlots); Ships.Add(d); return d;
    }
    /// <summary>The console's "arm": a weapon on a hardpoint, or with none named the playtest's set: cannon and rockets forward, a turret if there is a mount for it, a light shield, and ammunition in the hold.</summary>
    string ArmCheat(Ship s, string id, int mount)
    {
        s.Rearm(); var ms = s.Mounts;
        if (id != "") { var w = Weaponry.Weapon(id); if (w == null) return "Weapons: " + string.Join(", ", Weaponry.Weapons.Select(x => x.Id)); int k = mount >= 0 ? mount : Array.FindIndex(ms, m => Weaponry.Fits(w, m)); if (k < 0 || k >= ms.Length || !Weaponry.Fits(w, ms[k])) return $"{w.Name} does not fit there"; s.Guns[k] = w.Id; return $"{w.Name} on the {ms[k].Name.ToLower()}"; }
        for (int i = 0; i < ms.Length; i++) s.Guns[i] = ms[i].Size == "M" ? "turret" : i % 2 == 0 ? "autocannon" : "rocketpod"; s.ShieldGen = "shield"; s.ShieldQuiet = 99;
        s.Cargo["shells"] = Math.Max(s.Cargo.GetValueOrDefault("shells"), 1200); s.Cargo["rockets"] = Math.Max(s.Cargo.GetValueOrDefault("rockets"), 12); s.Grid.Fix(s.Cargo, HoldSlots);
        return $"Armed: {string.Join(", ", ms.Select((m, i) => $"{Weaponry.Weapon(s.Guns[i])?.Name ?? "nothing"} on the {m.Name.ToLower()}"))}; a light shield; shells and rockets in the hold";
    }
}
