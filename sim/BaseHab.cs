namespace ColdBlack.Sim;

/// <summary>A base's hab and its air. The hab stands in the ground frame like any module: its room behind, its lock on its front, walls and shut doors solid, a deck over the ground inside.
/// Its room takes air from the base's tanks and loses a little all the time; without power its air goes stale. The lock cycles by itself for somebody at its outer door, and from its panels inside.
/// Laid out with its front to +z: the room is x ±2.88, z -2.33 to 0.83; the lock x ±0.83, z 0.95 to 2.33; the deck at 0.2; the doors 1 m wide and 2.1 m high (art/base.py, hab, models it to these sizes).</summary>
public partial class World
{
    // ---- tuning
    /// <summary>The hab's deck over its foot; the room and the lock, in its own axes.</summary>
    public const double HabDeck = 0.2; public static readonly Box HabRoom = Box.Of(-2.88, 2.88, HabDeck, 2.73, -2.33, 0.83), HabLock = Box.Of(-0.83, 0.83, HabDeck, 2.5, 0.95, 2.33);
    /// <summary>Air a hab's room loses, m³ an hour, and each person in it uses; the share of the lock's air its pumps save when it is pumped out; how stale (0 to 1) an hour without power makes a lived-in room, and fresh air clears it in this many seconds.</summary>
    public const double HabLeak = 0.4, HabBreath = 0.5, LockSave = 0.7, StaleHour = 0.5, StaleClear = 600;
    /// <summary>The air in a bottle, m³; the steepest ground (m of rise across its foot) a hab will stand on.</summary>
    public const double BottleAir = 25, HabSlope = 0.4;
    static double RoomV => HabRoom.Volume; static double LockV => HabLock.Volume;

    static D3 Unturned(Module m, D3 v) => (m.Turn & 3) switch { 0 => v, 1 => new(-v.Z, v.Y, v.X), 2 => new(-v.X, v.Y, -v.Z), _ => new(v.Z, v.Y, -v.X) };
    static Box TurnedBox(Module m, Box b) { var c = Turned(m, b.Center); var s = Turned(m, b.Size); return Box.At(m.Pos + c, Math.Abs(s.X), s.Y, Math.Abs(s.Z)); }
    /// <summary>A point in a module's own axes.</summary>
    public static D3 Local(Module m, D3 l) => Unturned(m, l - m.Pos);
    static readonly Box[] HabShell = {
        Box.Of(-3.0, 3.0, 0, HabDeck, -2.45, 0.95), Box.Of(-0.95, 0.95, 0, HabDeck, 0.95, 2.45),   /* decks */
        Box.Of(-3.0, -2.88, 0, 2.85, -2.45, 0.95), Box.Of(2.88, 3.0, 0, 2.85, -2.45, 0.95), Box.Of(-3.0, 3.0, 0, 2.85, -2.45, -2.33), Box.Of(-3.0, 3.0, 2.73, 2.85, -2.45, 0.95),   /* the room's sides, back and roof */
        Box.Of(-3.0, -0.5, 0, 2.85, 0.83, 0.95), Box.Of(0.5, 3.0, 0, 2.85, 0.83, 0.95), Box.Of(-0.5, 0.5, 2.3, 2.85, 0.83, 0.95),   /* its front, round the inner door */
        Box.Of(-0.95, -0.83, 0, 2.62, 0.95, 2.45), Box.Of(0.83, 0.95, 0, 2.62, 0.95, 2.45), Box.Of(-0.95, 0.95, 2.5, 2.62, 0.95, 2.45),   /* the lock's sides and roof */
        Box.Of(-0.95, -0.5, 0, 2.62, 2.33, 2.45), Box.Of(0.5, 0.95, 0, 2.62, 2.33, 2.45), Box.Of(-0.5, 0.5, 2.3, 2.62, 2.33, 2.45) };   /* its front, round the outer door */
    static readonly Box DoorIn = Box.Of(-0.5, 0.5, HabDeck, 2.3, 0.85, 0.93), DoorOut = Box.Of(-0.5, 0.5, HabDeck, 2.3, 2.35, 2.43);
    /// <summary>What is solid of a hab: its shell and whichever doors are shut.</summary>
    public static IEnumerable<Box> HabWalls(Module m) { foreach (var b in HabShell) yield return TurnedBox(m, b); if (!m.In) yield return TurnedBox(m, DoorIn); if (!m.Out) yield return TurnedBox(m, DoorOut); }
    /// <summary>The boxes somebody walks into round a module: a hab's walls, anything else's whole box.</summary>
    /// <summary>Where somebody who has died wakes, if not aboard: in a hab of their own on the world they died on (or any of theirs, when no ship of theirs has a medbay), with air in its room and power in its base. The bunk's spare suit and the base's stores see them right.</summary>
    Module? WakeHab(Player p, bool bay)
    {
        int died = GroundBody(p.Frame); bool Fit(Module h) => (h.Owner == p.Id || MemberOf(p, h.Owner)) && h.Kind == "hab" && RoomP(h) >= 0.6 && CoreOf(h) is { } c && Stored(BaseOf(c)).kwh > 0;
        return Modules.Where(Fit).FirstOrDefault(h => died >= 0 && GroundBody(h.Frame) == died) ?? (bay ? null : Modules.FirstOrDefault(h => Fit(h) && GroundSys(h.Frame) == SysHere));   /* not in another star's system: the clinic here is nearer */
    }
    /// <summary>Wakes somebody in a hab, standing between the bunk and the table, facing the inner door; the inner door shut behind nobody.</summary>
    void WakeIn(Player p, Module h) { p.Frame = h.Frame; p.Pos = h.Pos + Turned(h, new D3(-0.4, HabDeck, -1.1)); p.Rot = Quat.Look(Turned(h, new D3(0, 0, 1)), D3.Up); p.Seated = false; p.SuitOn = false; Tell(p, $"You wake in your hab at {CoreOf(h)?.Name ?? "your base"}."); }
    public static IEnumerable<Box> Solids(Module m) => m.Kind == "hab" ? HabWalls(m) : m.Kind == "pad" ? new[] { BoxOf(m), PartBox(m, new D3(3.2, 0.8, 3.2), new D3(0.3, 1.6, 0.3)) } : new[] { BoxOf(m) };
    /// <summary>The deck under a point inside a hab in a ground frame, or -infinity.</summary>
    double HabFloor(string frame, D3 l) { foreach (var m in Modules) if (m.Kind == "hab" && m.Frame == frame) { var q = Local(m, l); if (q.Y > -1 && q.Y < 2 && (Math.Abs(q.X) < 3.0 && q.Z > -2.45 && q.Z < 0.95 || Math.Abs(q.X) < 0.95 && q.Z >= 0.95 && q.Z < 2.45)) return m.Pos.Y + HabDeck; } return double.NegativeInfinity; }
    /// <summary>The hab whose room or lock somebody is in, and which: 0 the room, 1 the lock.</summary>
    public (Module hab, int part)? InHab(string frame, D3 l) { if (!IsGround(frame)) return null; foreach (var m in Modules) if (m.Kind == "hab" && m.Frame == frame) { var q = Local(m, l); if (HabRoom.Grow(0.05).Has(q)) return (m, 0); if (HabLock.Grow(0.05).Has(q)) return (m, 1); } return null; }
    /// <summary>The pressure in a hab's room, atm, counting the lock when the inner door stands open.</summary>
    public static double RoomP(Module h) => h.Gas / (RoomV + (h.In ? LockV : 0));
    /// <summary>The air where somebody stands in a hab: its pressure and whether it keeps them alive. Null outside every hab.</summary>
    (double p, bool ok, double temp)? HabAir(Player p)
    {
        if (InHab(p.Frame, p.Pos + p.Up * 0.6) is not var (h, part)) return null; double pr = part == 0 || h.In ? RoomP(h) : h.LockP; bool warm = CoreOf(h) is { } c && BaseOf(c) is var b && Stored(b).kwh > 0;
        return (pr, pr > 0.45 && (part == 1 && !h.In || h.Stale < 0.6), warm ? 19 : Math.Max(OutsideTemp(p), -20));
    }
    /// <summary>The base's air in its tanks, m³, and the most they hold.</summary>
    public static (double air, double max) AirOf(List<Module> b) => (b.Where(m => m.Kind == "tanks").Sum(m => m.Air), b.Sum(m => m.Def.Tank));
    /// <summary>Takes air out of a base's tanks (or, given a negative amount, puts it back), as much as there is (or room for). What moved.</summary>
    static double Draw_(List<Module> b, double m3)
    {
        double moved = 0; foreach (var t in b.Where(m => m.Kind == "tanks")) { double k = m3 > 0 ? Math.Min(m3 - moved, t.Air) : Math.Max(m3 - moved, t.Air - t.Def.Tank); t.Air -= k; moved += k; if (Math.Abs(m3 - moved) < 1e-9) break; } return moved;
    }
    /// <summary>A minute of a base's air: each hab's room leaks and is breathed, and is topped up from the tanks; without power it goes stale while anybody is in it.</summary>
    void Breathe(List<Module> b, double dt, bool powered)
    {
        foreach (var h in b.Where(m => m.Kind == "hab"))
        {
            int n = People.Count(p => !p.Dead && InHab(p.Frame, p.Pos + p.Up * 0.6) is var (x, k) && x == h && (k == 0 || h.In)); double v = RoomV + (h.In ? LockV : 0);
            h.Gas = Math.Max(0, h.Gas - (HabLeak + n * HabBreath) * dt / 3600); if (powered) h.Gas += Draw_(b, Math.Max(0, v - h.Gas)); if (h.In) h.LockP = Math.Min(1, h.Gas / v);
            h.Stale = powered ? Math.Max(0, h.Stale - dt / StaleClear) : Math.Min(1, h.Stale + dt / 3600 * StaleHour * (n > 0 ? 1 : 0.2));
        }
    }

    /// <summary>Every tick: each hab's lock. Somebody at the outer door outside has it pumped out and opened; the panels inside fill it and open the inner door, or pump it out.</summary>
    void HabLocks(double dt)
    {
        foreach (var h in Modules)
        {
            if (h.Kind != "hab") continue;
            if (h.Goal == 0 && !h.Out && People.Any(p => !p.Dead && p.Frame == h.Frame && Local(h, p.Pos) is var q && Math.Abs(q.X) < 1.2 && q.Z > 2.45 && q.Z < 3.6 && q.Y > -1 && q.Y < 2)) { Ask(h, -1); }
            if (h.Goal == 0) continue; var core = CoreOf(h); var b = core != null ? BaseOf(core) : new() { h }; bool powered = Stored(b).kwh > 0;
            if (h.Goal > 0)
            {
                h.Out = false; double want = Math.Min(1 - h.LockP, dt / LockTime); double got = powered ? Draw_(b, want * LockV) : 0; h.LockP += got / LockV;
                if (got < want * LockV * 0.5 && want > 1e-6)
                {   /* nothing from the tanks, or no power for the pumps: a hand valve lets the room's own air through until the two are level, and then the door opens on whatever there is. Nobody is ever shut in */
                    double level = (h.Gas + h.LockP * LockV) / (RoomV + LockV), by = Math.Clamp(level - h.LockP, -dt / LockTime, dt / LockTime); h.LockP += by; h.Gas = Math.Max(0, h.Gas - by * LockV);
                    if (Math.Abs(level - h.LockP) < 0.01) { h.Gas += h.LockP * LockV; h.In = true; h.LockP = RoomP(h); h.Goal = 0; Event("door", h.Frame, 1); foreach (var p in People) if (InHab(p.Frame, p.Pos + p.Up * 0.6)?.hab == h) Tell(p, RoomP(h) < 0.45 ? $"{(powered ? "The base's air tanks are empty" : "The base has no power")}: there is no air to breathe in the hab. Keep your suit on" : "Lock levelled with the hab by hand"); }
                }
                else if (h.LockP >= 0.999) { h.LockP = 1; h.In = true; h.Gas += LockV; h.Goal = 0; Event("door", h.Frame, 1); }
            }
            else
            {
                if (h.In) { h.In = false; double share = LockV / (RoomV + LockV); h.Gas = Math.Max(0, h.Gas - share * h.Gas); h.LockP = Math.Min(1, h.Gas / RoomV); }   /* the inner door shuts on the lock's share of the air */
                double d = Math.Min(h.LockP, dt / LockTime); h.LockP -= d; if (powered) Draw_(b, -d * LockV * LockSave); /* without power it is let out by hand, and lost */ if (h.LockP <= 0.001) { h.LockP = 0; h.Out = true; h.Goal = 0; Event("door", h.Frame, 1); }
            }
        }
    }
    /// <summary>What a hab's lock panel would do now: +1 fill and open the inner door, -1 pump out and open the outer, null nothing. The one outside only opens the outer door; the one in the room only brings the lock back to the room.</summary>
    static int? HabGoal(Module h, string panel) { if (h.Goal != 0) return null; return panel switch { "panel_out" => h.Out ? null : -1, "panel_in" => h.In ? null : 1, _ => h.In || !h.Out && h.LockP >= 0.5 ? -1 : 1 }; }
    /// <summary>Sets a hab's lock going: +1 fill and open the inner door, -1 pump out and open the outer.</summary>
    void Ask(Module h, int g) { if (g > 0 ? h.In : h.Out) return; if (g > 0) h.Out = false; h.Goal = g; Event("pump", h.Frame, 1); }
}
