namespace ColdBlack.Sim;

/// <summary>What somebody living in a wreck is doing.</summary>
public enum Mood { Idle, Fight, Search, Home }
/// <summary>An armed squatter in a derelict. The body is an ordinary Player that is never in the player list: it walks, is hurt and dies by the same rules as everybody else.</summary>
public class Raider
{
    public int Id; public string Site = ""; public Player B = new(); public Mood Mood; public string Target = ""; public D3 Post, Seen; public double Facing, Skill = 1;
    /// <summary>When the target was last seen, when it may first be shot at, when the next shot may come, when to look about again, and when the body was found dead.</summary>
    public double Since = -1e9, Spot, Next, Look, Step, DiedAt = -1; public int Side;
    /// <summary>Shots fired since the target was spotted: the first are hurried and wild, later ones settle.</summary>
    public int Shots;
}

public partial class World
{
    public List<Raider> Raiders = new(); int _nextRaider = 1;
    public static bool IsRaider(Player p) => p.Id.StartsWith('r');
    /// <summary>Whether a wreck has people living in it. Of the first three only the second does, so there is always a quiet one to learn salvage on and one to be warned off; after that, two in five.</summary>
    /// <summary>A squatted wreck keeps air in the rooms its people sealed.</summary>
    public bool HasDen(string site) => Squatted(site) && Site(site) is { Def: "wreck" } && FrameDef(site).Seal >= 0;
    /// <summary>How much of an atmosphere is left behind the soft airlock: all of it until somebody cuts it, then it is gone in half a minute.</summary>
    public double DenAir(string site) => !HasDen(site) || WreckAt(site) is not { } w ? 0 : w.VentedAt == 0 ? 1 : DMath.Exp(-(Now - w.VentedAt) / VentTime);
    public const double VentTime = 6;
    /// <summary>The air where somebody is in a wreck, or -1 outside its sealed rooms.</summary>
    double DenAirAt(Player p) { if (!HasDen(p.Frame)) return -1; var d = FrameDef(p.Frame); int room = d.RoomAt(p.Walking ? p.Pos + p.Up * 0.9 : p.Pos); return Array.IndexOf(d.Den, room) >= 0 ? DenAir(p.Frame) : -1; }
    /// <summary>The rush of air out through a cut airlock: towards it from inside, then straight out.</summary>
    D3 DenDraught(Player p)
    {
        if (!HasDen(p.Frame) || WreckAt(p.Frame) is not { VentedAt: > 0 } w || Now - w.VentedAt > VentTime * 4) return D3.Zero; var d = FrameDef(p.Frame); var door = d.Doors[d.Seal]; var c = door.Box.Center; var at = p.Walking ? p.Pos + p.Up * 0.9 : p.Pos;
        var rel = at - c; double l = rel.Length; if (l > 9) return D3.Zero; var inner = d.Rooms[d.Den[0]].Box.Center; var n = door.Box.Size.X < door.Box.Size.Z ? new D3(Math.Sign(c.X - inner.X), 0, 0) : door.Box.Size.Y < door.Box.Size.X && door.Box.Size.Y < door.Box.Size.Z ? new D3(0, Math.Sign(c.Y - inner.Y), 0) : new D3(0, 0, Math.Sign(c.Z - inner.Z));
        double q = 26 * DenAir(p.Frame); return (rel.Dot(n) < -0.35 ? (c + n * 0.4 - at).Norm() : n) * (q * (p.SuitOn ? 0.9 : 1.35) / (1 + l * l / 3.2));
    }
    /// <summary>For pictures: every wreck lived in.</summary>
    public static bool SquatAll;
    public static bool Squatted(string site) => SquatAll || SlotOf(site) switch { ("wk1", 0) => true, (_, 0) => false, _ => Rng.Hash(91, site) % 100 < 40 };

    /// <summary>Puts two or three armed people in a wreck that has them, each in a different room.</summary>
    void Occupy(SiteDef s)
    {
        if (!Squatted(s.Id) || Raiders.Any(r => r.Site == s.Id)) return; var d = DefOf(s); var r = new Rng(Rng.Hash(s.Seed, "squat")); int n = 2 + (int)r.Int(0, 1);
        var rooms = Enumerable.Range(0, d.Rooms.Count).Where(i => i != d.Doors[2].B).ToList();   // not behind the vault door
        var home = rooms.Where(i => d.Den.Contains(i)).ToList(); if (home.Count == 0) home = rooms; var watch = rooms.Except(home).DefaultIfEmpty(home[0]).ToList(); int off = (int)r.Int(0, 9);   // they live in the sealed rooms; one keeps watch outside
        for (int k = 0; k < n; k++)
        {
            int room = k < n - 1 ? home[(k + off) % home.Count] : watch[off % watch.Count]; var b = d.Rooms[room].Box; D3? at = null;
            for (int t = 0; t < 40 && at == null; t++) { var q = new D3(r.Range(b.Min.X + 0.5, b.Max.X - 0.5), b.Min.Y + 0.02, r.Range(b.Min.Z + 0.5, b.Max.Z - 0.5)); GatherAt(s.Id, q, 2); if (!Blocked(Body(q + new D3(0, 0.06, 0), D3.Up, 1.7).Grow(0.04)) && Blocked(Box.At(q - new D3(0, 0.08, 0), 0.3, 0.2, 0.3)) && Raiders.All(x => x.Site != s.Id || (x.Post - q).Length > 2)) at = q; }
            if (at is not { } p) continue; double yaw = r.Range(0, Math.Tau); var body = new Player { Id = "r" + _nextRaider, Name = r.Pick(new[] { "Squatter", "Scavenger", "Stripper", "Lookout" }), Frame = s.Id, Pos = p, Walking = true, Up = D3.Up, SuitOn = true, Boots = true, Rot = Quat.Axis(D3.Up, yaw), Mag = MagSize };
            body.Give("pistol"); body.Give("rounds", (int)r.Int(4, 16)); if (r.Chance(40)) body.Give("medkit"); if (r.Chance(50)) body.Give("ration", (int)r.Int(1, 3)); if (r.Chance(30)) body.Give("o2can"); Ready(body, "pistol");
            Raiders.Add(new Raider { Id = _nextRaider++, Site = s.Id, B = body, Post = p, Facing = yaw, Skill = r.Range(0.8, 1.25), Side = r.Chance(50) ? 1 : -1 });
        }
    }
    /// <summary>The people in each wreck, while anybody is there to meet them; the rest stand still and cost nothing.</summary>
    void Squatters(double dt)
    {
        if (Mirror || Raiders.Count == 0) return; Raiders.RemoveAll(r => r.DiedAt >= 0 && Now - r.DiedAt > 1800 || Site(r.Site) == null);
        foreach (var r in Raiders)
        {
            if (!People.Any(p => p.Frame == r.Site)) continue; var b = r.B; Enter(StarSystem.SystemOf(r.Site));
            if (b.Dead) { if (r.DiedAt < 0) { r.DiedAt = Now; foreach (var d in Drops) if (d.Owner == b.Id) d.Owner = ""; } continue; }   // what they had is anybody's
            Think(r, dt); b.Aiming = r.Mood == Mood.Fight; Move(b, dt); Arms(b, dt); if (!b.Pos.Finite) { b.Pos = r.Post; b.Vel = D3.Zero; }
        }
    }
    /// <summary>Looks for players in sight: in front, or close enough to hear. Crouching in the dark further off goes unnoticed.</summary>
    Player? Spot(Raider r)
    {
        var b = r.B; Player? best = null; double bd = 1e9; var fwd = b.Rot * D3.Forward;
        foreach (var q in People)
        {
            if (q.Frame != r.Site || q.Dead || q.God && !Debug) continue; var to = q.Eye - b.Eye; double l = to.Length; if (l > 30) continue;
            bool front = to.Dot(fwd) > l * 0.34, near = l < 3.5, wary = r.Mood != Mood.Idle; if (!near && !front && !wary) continue; if (!wary && q.Crouched && l > 9) continue;
            if (l < bd && Sees(b, q)) { bd = l; best = q; }
        }
        return best;
    }
    void Think(Raider r, double dt)
    {
        var b = r.B; var go = D3.Zero; D3? face = null; double turn = 2.2;
        if (Now >= r.Look)
        {
            r.Look = Now + 0.2; if (Spot(r) is { } q) { if (r.Mood != Mood.Fight || Now - r.Since > 3) { r.Spot = Now + _r.Range(0.5, 1.0) / r.Skill; r.Shots = 0; if (r.Mood != Mood.Fight) Event("spotted", q.Id, 1); } r.Mood = Mood.Fight; r.Target = q.Id; r.Seen = q.Eye; r.Since = Now; }
        }
        var t = Who(r.Target); bool see = t != null && Now - r.Since < 0.3 && !t.Dead && t.Frame == r.Site;
        switch (r.Mood)
        {
            case Mood.Idle: { r.Facing += DMath.Sin(Now * 0.23 + r.Id) * 0.25 * dt; face = b.Eye + Quat.Axis(D3.Up, r.Facing) * D3.Forward; turn = 0.6; break; }
            case Mood.Fight:
                {
                    if (t == null || t.Dead || t.Frame != r.Site) { r.Mood = Mood.Home; break; }
                    var chest = t.Walking ? t.Pos + t.Up * (t.Height * 0.68) : t.Pos; face = see ? chest : r.Seen; turn = 4;
                    if (!see) { if (Now - r.Since > 9) { r.Mood = Mood.Search; break; } go = Towards(r, r.Seen); break; }
                    double l = (chest - b.Eye).Length; var to = (chest - b.Eye).Norm(); var fwd = b.View * D3.Forward;
                    if (Now >= r.Spot && Now >= r.Next && b.Reload <= 0 && fwd.Dot(to) > DMath.Cos(0.1))
                    {
                        if (b.Mag <= 0) { if (b.Has("rounds")) StartReload(b); else { r.Mood = Mood.Home; break; } }
                        else
                        {
                            // squatters, not marksmen: a hurried first shot, steadier after; they aim where the target was a moment ago, so moving is worth something
                            double sigma = (0.045 + 0.006 * t.Vel.Length + (t.Crouched ? -0.008 : 0)) / r.Skill * (1 + 0.8 * DMath.Pow(0.6, r.Shots));
                            var at = (chest - t.Vel * 0.08 - b.Eye).Norm(); Fire(b, r.Site, b.Eye, Spread(at, sigma)); r.Shots++; r.Next = Now + _r.Range(0.55, 1.05) / r.Skill;
                        }
                    }
                    if (Now >= r.Step) { r.Step = Now + _r.Range(0.8, 2.0); r.Side = _r.Chance(30) ? 0 : _r.Chance(50) ? 1 : -1; }
                    var flat = (chest - b.Pos); flat -= b.Up * flat.Dot(b.Up); var side = flat.Cross(b.Up).Norm(); go = side * r.Side * 0.7 + (l > 14 ? flat.Norm() : l < 4 ? flat.Norm() * -1 : D3.Zero);
                    break;
                }
            case Mood.Search: { if (Now - r.Since > 30) { r.Mood = Mood.Home; break; } if ((r.Seen - b.Eye).Length > 1.5) go = Towards(r, r.Seen); r.Facing += dt * 1.1; face = b.Eye + Quat.Axis(D3.Up, r.Facing) * D3.Forward; break; }
            case Mood.Home: { r.Target = ""; var gap = r.Post - b.Pos; gap -= b.Up * gap.Dot(b.Up); if (gap.Length < 0.5) { r.Mood = Mood.Idle; break; } go = Towards(r, r.Post); break; }
        }
        if (face == null && go.LengthSq > 1e-6) face = b.Eye + go;
        double lookX = 0, lookY = 0; if (face is { } f)
        {
            var to = f - b.Eye; var fl = to - b.Up * to.Dot(b.Up); if (fl.Length > 1e-3) { var fwd = b.Rot * D3.Forward; double ang = DMath.Atan2(fwd.Cross(fl).Dot(b.Up), fwd.Dot(fl)); lookX = Math.Clamp(ang, -turn * dt, turn * dt); }
            double pitch = DMath.Atan2(to.Dot(b.Up), Math.Max(1e-3, fl.Length)); lookY = Math.Clamp(pitch - b.Pitch, -turn * dt, turn * dt);
        }
        var right = b.Rot * D3.Right; var ahead = b.Rot * D3.Forward; if (go.LengthSq > 1) go = go.Norm();
        b.In = new MoveInput(go.Dot(right), 0, -go.Dot(ahead), 0, lookX, lookY, false, false, false, false, false);
    }
    /// <summary>Which way to walk to get somewhere in a wreck: straight there when nothing is in the way, otherwise to the doorway that leads towards it.</summary>
    D3 Towards(Raider r, D3 to)
    {
        var b = r.B; var d = FrameDef(r.Site); var from = b.Pos + b.Up * 1.0; var aim = to; var line = aim - from; double l = line.Length; if (l < 0.3) return D3.Zero;
        GatherAt(r.Site, from, l + 1); var dir = line / l; bool clear = true; foreach (var x in _near) if (x.Ray(from, dir) < l - 0.4) { clear = false; break; }
        if (!clear) { int a = d.RoomAt(from), z = d.RoomAt(aim); if (a >= 0 && z >= 0 && a != z && NextDoor(r.Site, d, a, z) is { } door) { var c = door.Box.Center; aim = new D3(c.X, b.Pos.Y + 1.0, c.Z); } }
        var flat = aim - from; flat -= b.Up * flat.Dot(b.Up); return flat.Length < 0.2 ? D3.Zero : flat.Norm();
    }
    /// <summary>The first doorway on the shortest way between two rooms, through doors that are open.</summary>
    DoorDef? NextDoor(string frame, StructureDef d, int from, int to)
    {
        var prev = new Dictionary<int, (int room, int door)> { [from] = (-1, -1) }; var q = new Queue<int>(); q.Enqueue(from);
        while (q.Count > 0) { int x = q.Dequeue(); if (x == to) break; for (int i = 0; i < d.Doors.Count; i++) { var o = d.Doors[i]; int y = o.A == x ? o.B : o.B == x ? o.A : -2; if (y < 0 || prev.ContainsKey(y) || !DoorIsOpen(frame, i)) continue; prev[y] = (x, i); q.Enqueue(y); } }
        if (!prev.ContainsKey(to)) return null; int k = to, door = -1; while (prev[k].room >= 0) { door = prev[k].door; if (prev[k].room == from) break; k = prev[k].room; } return door >= 0 ? d.Doors[door] : null;
    }
    /// <summary>A shot nearby, or a round going past: everybody within earshot turns towards it.</summary>
    void Heard(string frame, D3 from, D3 to, Player who)
    {
        foreach (var r in Raiders)
        {
            if (r.Site != frame || r.B.Dead || r.B == who || r.Mood == Mood.Fight && Now - r.Since < 2) continue; var e = r.B.Eye; if ((e - from).Length > 28 && (e - to).Length > 6) continue;
            if (!IsRaider(who)) { r.Target = who.Id; r.Seen = from; r.Since = Now - 0.5; r.Mood = Mood.Fight; r.Spot = Now + _r.Range(0.4, 0.8) / r.Skill; }
        }
    }
    /// <summary>Somebody shot turns on whoever did it.</summary>
    void Startle(Player hit, Player by, D3 from) { if (!IsRaider(hit) || IsRaider(by)) return; var r = Raiders.First(x => x.B == hit); r.Target = by.Id; r.Seen = from; r.Mood = Mood.Fight; if (Now - r.Since > 1) r.Spot = Math.Max(r.Spot, Now + 0.3); }
    /// <summary>Once, when somebody first comes near a wreck that has people in it.</summary>
    void Warn()
    {
        if (_scan % 60 != 0) return; foreach (var p in People)
        {
            Enter(SysOf(p)); var (fp, _, fr, _) = FramePose(p.Frame); var at = fp + fr * p.Pos; foreach (var s in Sys.Sites)
            {
                if (s.Def != "wreck" || !Raiders.Any(r => r.Site == s.Id && !r.B.Dead) || (SiteNow[s.Id].pos - at).Length > 6000 || !_warned.Add(p.Id + "|" + s.Id)) continue;
                Tell(p, $"Suit radios are talking aboard {s.Name}. They are not answering hails");
            }
        }
    }
    readonly HashSet<string> _warned = new();
}

/// <summary>Somebody living in a wreck, as a client is told about them.</summary>
public class Squatter { public int Id; public string Name = ""; public D3 Pos, Vel, Up; public Quat Rot; public double Pitch, Reload; public bool Walking, Crouched, Dead, Aiming; public string Hand = ""; }
public partial class World
{
    public List<Squatter> SquattersAt(string frame) { var l = new List<Squatter>(); foreach (var r in Raiders) if (r.Site == frame) { var b = r.B; l.Add(new Squatter { Id = r.Id, Name = b.Name, Pos = b.Pos, Vel = b.Vel, Up = b.Up, Rot = b.Rot, Pitch = b.Pitch, Reload = b.Reload, Walking = b.Walking, Crouched = b.Crouched, Dead = b.Dead, Aiming = r.Mood == Mood.Fight, Hand = b.InHand }); } return l; }
    /// <summary>A copy of the world takes what the server says about the people in one place.</summary>
    public void TakeSquatters(string frame, List<Squatter> l)
    {
        Raiders.RemoveAll(r => r.Site == frame && l.All(x => x.Id != r.Id));
        foreach (var x in l)
        {
            var r = Raiders.FirstOrDefault(r => r.Id == x.Id); if (r == null) Raiders.Add(r = new Raider { Id = x.Id, Site = frame, B = new Player { Id = "r" + x.Id, SuitOn = true, Boots = true } }); var b = r.B;
            b.Name = x.Name; b.Frame = frame; b.Pos = x.Pos; b.Vel = x.Vel; b.Up = x.Up; b.Rot = x.Rot; b.Pitch = x.Pitch; b.Reload = x.Reload; b.Walking = x.Walking; b.Crouched = x.Crouched; b.Dead = x.Dead; b.Aiming = x.Aiming; r.Mood = x.Aiming ? Mood.Fight : Mood.Idle;
            if (b.InHand != x.Hand) { b.Bag.Clear(); b.Grid.S.Clear(); b.Slot = 0; if (x.Hand != "" && Items.Has(x.Hand)) { b.Bag[x.Hand] = 1; b.Grid.S.Add(new() { Id = x.Hand, N = 1 }); } }
        }
    }
}
