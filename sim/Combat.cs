namespace ColdBlack.Sim;

/// <summary>Firearms. Fights are rare, short and dangerous: two or three hits put somebody down, only heavy rounds can hole a hull, and the server decides every shot from where everybody really is.</summary>
public partial class World
{
    public const int MagSize = 8; public const double ShotGap = 0.3, ReloadTime = 2.4, GunRange = 80;
    /// <summary>What one pistol round does to each part of a body, before a suit takes its share.</summary>
    public static double Wound(string part) => part switch { "head" => 62, "torso" => 36, _ => 30 };
    /// <summary>How hard each gun's round hits a wall, against <see cref="HullStops"/>. A hull is layered against micrometeoroids, so a pistol or a submachine gun only marks it; heavy rifle rounds, gauss and rail guns, explosives and ships' guns go through.</summary>
    public static readonly Dictionary<string, double> Pierce = new() { ["pistol"] = 0.25 };
    /// <summary>What a round must reach to hole a ship's outer skin.</summary>
    public const double HullStops = 1;

    /// <summary>One pull of the trigger: a shot, or a reload when the magazine is empty. Each press fires once.</summary>
    void Trigger(Player p)
    {
        if (Mirror || p.Dead || p.Seated || p.AtTerminal || p.Reload > 0 || p.ShotT > 0) return;
        if (p.Mag <= 0) { if (p.Has("rounds")) StartReload(p); else { Event("dry", p.Id, 1); Tell(p, "No rounds. Markets sell them"); } return; }
        var d = p.View * D3.Forward; double wobble = 0.004 + (1 - p.Arms) * 0.05 + (p.Walking ? Math.Min(0.02, p.Vel.Length * 0.004) : 0.012) + (p.StimT > 0 ? 0 : (100 - p.Head) * 0.0002);
        Fire(p, p.Frame, p.Eye, Spread(d, wobble)); Fired(p);
    }
    /// <summary>A round leaves the gun. Used by players and by the people who live in wrecks alike.</summary>
    void Fire(Player p, string frame, D3 from, D3 dir)
    {
        p.Mag--; p.ShotT = ShotGap; Shoot(p, frame, from, dir, Pierce.GetValueOrDefault(p.InHand)); if (p.Mag == 0 && p.Has("rounds")) StartReload(p);
    }
    void StartReload(Player p) { p.Reload = ReloadTime; Event("reload", p.Id, 1); }
    /// <summary>R: a fresh magazine before this one runs dry, if there are rounds to fill it with.</summary>
    void Reload(Player p)
    {
        if (Mirror || p.Dead || p.Seated || p.AtTerminal || p.InHand != "pistol" || p.Reload > 0 || p.Mag >= MagSize) return;
        if (!p.Has("rounds")) { Tell(p, "No rounds. Markets sell them"); return; } StartReload(p);
    }
    /// <summary>Every tick: the gun cools between shots, and a reload finishes or is abandoned. Rounds left in a gun that is no longer carried go back into the pack.</summary>
    void Arms(Player p, double dt)
    {
        if (Mirror) return; p.ShotT = Math.Max(0, p.ShotT - dt);
        if (p.Reload > 0) { if (p.InHand != "pistol" || p.Dead) p.Reload = 0; else if ((p.Reload -= dt) <= 0) { p.Reload = 0; int k = Math.Min(MagSize - p.Mag, p.Bag.GetValueOrDefault("rounds")); if (k > 0) { p.Give("rounds", -k); p.Mag += k; } Event("loaded", p.Id, 1); } }
        if (p.Mag > 0 && !p.Has("pistol")) { p.Give("rounds", p.Mag); p.Mag = 0; }
    }
    /// <summary>A direction knocked off true by up to about sigma radians.</summary>
    D3 Spread(D3 d, double sigma)
    {
        var a = d.Perp(); var b = d.Cross(a); double r = sigma * Math.Sqrt(-2 * DMath.Log(Math.Max(1e-9, _r.Unit()))), t = _r.Unit() * Math.Tau; return (d + (a * DMath.Cos(t) + b * DMath.Sin(t)) * r).Norm();
    }

    /// <summary>Who and what a round meets first. Walls, rock and other people stop it.</summary>
    public (double dist, Player? who, string part) Trace(Player shooter, string frame, D3 o, D3 d)
    {
        double best = GunRange; Player? hit = null; string part = ""; GatherAt(frame, o, GunRange); foreach (var b in _near) { var t = b.Ray(o, d); if (t > 0.02 && t < best) best = t; }
        foreach (var k in FrameDef(frame).Rocks) { if ((k.Pos - o).Length > GunRange + k.R) continue; for (double s = 0; s < best; s += 0.4) if (k.Touch(o + d * s).gap < 0.05) { best = s; break; } }
        foreach (var q in Targets(frame)) { if (q == shooter || q.Dead) continue; var (t, pt) = BodyHit(q, o, d); if (t < best) { best = t; hit = q; part = pt; } }
        return (best, hit, part);
    }
    /// <summary>Everybody a round could hit in a place: players and the people in wrecks.</summary>
    IEnumerable<Player> Targets(string frame) { foreach (var p in People) if (p.Frame == frame) yield return p; foreach (var r in Raiders) if (r.Site == frame) yield return r.B; }
    /// <summary>Where a line meets a body, and which part: head, torso, an arm or a leg.</summary>
    public static (double t, string part) BodyHit(Player q, D3 o, D3 d)
    {
        var up = q.Walking ? q.Up : q.Rot * D3.Up; var fwd = q.Rot * D3.Forward; fwd = (fwd - up * fwd.Dot(up)).Norm(); var right = fwd.Cross(up); var feet = q.Walking ? q.Pos : q.Pos - up * 0.9; double k = (q.Walking ? q.Height : 1.75) / 1.75;
        var rel = o - feet; var lo = new D3(rel.Dot(right), rel.Dot(up), rel.Dot(fwd)); var ld = new D3(d.Dot(right), d.Dot(up), d.Dot(fwd));
        double best = double.PositiveInfinity; string part = "";
        void Try(Box b, string n) { var t = b.Ray(lo, ld); if (t < best) { best = t; part = n; } }
        Try(Box.Of(-0.12, 0.12, 1.5 * k, 1.78 * k, -0.13, 0.13), "head"); Try(Box.Of(-0.2, 0.2, 0.86 * k, 1.5 * k, -0.14, 0.14), "torso");
        Try(Box.Of(0.2, 0.32, 0.86 * k, 1.46 * k, -0.1, 0.1), "armr"); Try(Box.Of(-0.32, -0.2, 0.86 * k, 1.46 * k, -0.1, 0.1), "arml");
        Try(Box.Of(0, 0.19, 0, 0.86 * k, -0.12, 0.12), "legr"); Try(Box.Of(-0.19, 0, 0, 0.86 * k, -0.12, 0.12), "legl");
        return (best, part);
    }
    /// <summary>Works out one shot and tells everybody near enough to see or hear it.</summary>
    void Shoot(Player who, string frame, D3 o, D3 d, double pierce)
    {
        var (dist, hit, part) = Trace(who, frame, o, d); var end = o + d * dist; string kind = hit != null ? "flesh" : dist < GunRange - 0.01 ? "wall" : "";
        if (hit != null)
        {
            bool shielded = !IsRaider(who) && !IsRaider(hit) && Rules.Protect == Protection.PvE;   // a protected server: players cannot hurt each other
            if (shielded) { kind = "glance"; if (!_toldShield.Contains(who.Id)) { _toldShield.Add(who.Id); Tell(who, "This server protects players from each other"); } }
            else { Hurt(hit, part, Wound(part), "a gunshot"); Assaulted(who, hit, frame); if (hit.SuitOn) { hit.SuitHull = Math.Max(0, hit.SuitHull - 15); if (hit.SuitHull <= 0) { kind = "suit"; Tell(hit, "Your suit is holed and losing air. The jets still work: get inside."); } } Startle(hit, who, o); }
        }
        else if (kind == "wall" && pierce >= HullStops && Puncture(frame, end, d)) kind = "hull";
        Event("shot", frame, kind switch { "flesh" or "suit" => 2, "hull" => 3, "wall" => 1, _ => 0 }, FormattableString.Invariant($"{who.Id} {o.X:0.###} {o.Y:0.###} {o.Z:0.###} {end.X:0.###} {end.Y:0.###} {end.Z:0.###} {part}{(hit is { Dead: true } ? " down" : "")}"));
        Heard(frame, o, end, who);
    }
    readonly HashSet<string> _toldShield = new();
    /// <summary>A round heavy enough that hits the outer skin of a ship from either side leaves a small hole, and the air starts to go.</summary>
    bool Puncture(string frame, D3 at, D3 d)
    {
        if (Ship_(frame) is not { } s || s.Safe) return false; int a = s.Def.RoomAt(at - d * 0.35), b = s.Def.RoomAt(at + d * 0.35); if ((a < 0) == (b < 0)) return false;   // a wall between two rooms, or nowhere near the ship
        int room = a >= 0 ? a : b; s.Hull = Math.Max(0, s.Hull - 0.4); s.AddFault("breach", "", room, at, 0.1, "a heavy round", Now); return true;
    }
}
