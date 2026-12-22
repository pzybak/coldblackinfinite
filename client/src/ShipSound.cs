using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The ship the player is in, as heard from where they stand. Every machine hums at its own place and only while it has power, so a tripped breaker quiets its corner.
/// Doors, breakers, the airlock pump and the hiss of a breach sound where they are. How much arrives depends on the air: a sound needs air in its room and around the listener,
/// and each shut door on the way muffles it. In vacuum only what comes through the deck under your boots is left.</summary>
public class ShipSound
{
    readonly Sfx _x; readonly Random _r = new(7); Ship? _s; ShipView? _v; bool[] _doors = Array.Empty<bool>(); bool[] _brk = Array.Empty<bool>(); int[] _k = Array.Empty<int>(); float _air; bool _touch; double _knock = 25; DockState _dock; bool _clamped; D3 _spin; float _puff, _jc; Vector3 _lo, _hi;
    readonly Dictionary<string, Sfx.Spot> _spots = new(); readonly HashSet<string> _seen = new();
    public ShipSound(Sfx x) => _x = x;
    /// <summary>Device id, its sound, its volume idle and working, its pitch idle and working. The files are levelled to -18 dB; these keep the ship's hum about where the synthesised one was.</summary>
    static readonly (string dev, string snd, float idle, float work, float p0, float p1)[] Machines =
    {
        ("o2gen", "fan", 0.1f, 0.18f, 0.92f, 1), ("recycler", "recycler", 0.02f, 0.07f, 1, 1), ("heater", "heater", 0.015f, 0.05f, 1, 1), ("grav", "grav", 0.15f, 0.15f, 1, 1), ("drive", "drive", 0.03f, 0.15f, 0.85f, 1.15f),
    };

    /// <summary>Called every frame. room = the listener's room in s (-1 = not in it); air = the pressure around the listener; amb = the ambience setting.</summary>
    public void Tick(Ship? s, ShipView? v, int room, Player p, float air, float amb, float dt)
    {
        if (v != null && !GodotObject.IsInstanceValid(v)) v = null; if (s != _s || v != _v) { Quiet(); _s = s; _v = v; if (s != null) { _doors = (bool[])s.DoorOpen.Clone(); _brk = s.Breakers.Select(b => b.Closed).ToArray(); _dock = s.Dock; _clamped = s.Dock != DockState.Free; _spin = s.AngVel; _lo = s.Def.Rooms.Select(r => r.Box.Min.V()).Aggregate((a, b) => a.Min(b)); _hi = s.Def.Rooms.Select(r => r.Box.Max.V()).Aggregate((a, b) => a.Max(b)); } }
        if (s == null || v == null) return; bool live = room >= 0 && !s.Destroyed; var d = s.Def; _air = air; _touch = p.Seated || p.Walking && p.Grounded > 0; Paths(s, room);
        // doors and breakers sound when they move, wherever they were moved from; nothing sounds for what changed while the player was away
        for (int i = 0; i < _doors.Length && i < s.DoorOpen.Length; i++) if (s.DoorOpen[i] != _doors[i]) { _doors[i] = s.DoorOpen[i]; if (!live) continue; var dd = d.Doors[i]; var a = Reach(dd.A); var b = Reach(dd.B); var (c, m) = a.c + a.m >= b.c + b.m ? a : b; One(dd.Box.Center.V() + new Vector3(0, 0.6f, 0), "door", c, m, 0.8f); }
        for (int i = 0; i < _brk.Length && i < s.Breakers.Length; i++) if (s.Breakers[i].Closed != _brk[i]) { _brk[i] = s.Breakers[i].Closed; if (!live) continue; var f = d.Fix($"brk{i}"); var (c, m) = Reach(f.Room); One(f.Box.Center.V(), _brk[i] ? "breaker_on" : "breaker_off", c, m, 0.9f); }
        _seen.Clear(); float k = live ? amb : 0;
        foreach (var (dev, snd, idle, work, p0, p1) in Machines)
        {
            int di = Array.FindIndex(StructureDef.ShipDevices, x => x.Id == dev); if (di < 0) continue; var def = StructureDef.ShipDevices[di]; var x = s.Devs[di]; float w = (float)x.Work;
            var fx = d.Fix(def.Fixture); Run("m" + dev, snd, fx.Box.Center.V(), fx.Room,   /* the room the machine stands in on this hull, not the Kestrel's numbering */ x.Powered, Mathf.Lerp(idle, work, w) * k, Mathf.Lerp(p0, p1, w), dt);
        }
        float load = Mathf.Clamp((float)(s.Breakers.Sum(b => b.Load) / s.ReactorMax), 0, 1); Run("reactor", "reactor", d.Fix("reactor").Box.Center.V(), d.Engine, s.Fuel > 0 && s.Reactor > 0, (0.08f + 0.08f * load) * k, 0.9f + 0.2f * load, dt);
        // the airlock pump, and the air it moves
        var lp = d.Fix("lockpanel").Box.Center.V() + new Vector3(0, 0.6f, 0); Run("pump", "pump", lp, d.Airlock, s.AirlockPump != 0, 0.15f * (live ? 1 : 0), s.AirlockPump < 0 ? 1 : 0.9f, dt, 0.4f, 0.8f); Run("pumpair", "hiss", lp, d.Airlock, s.AirlockPump != 0, 0.06f * (live ? 1 : 0), 0.7f, dt, 0.3f, 0.5f);
        // air escaping through a hole: as loud as there is air left to push out
        foreach (var f in s.Faults) if (f.Kind is "breach" or "duct") { float pr = (float)s.P(f.Room); Run("f" + f.Id, "hiss", f.Pos.V(), f.Room, pr > 0.05f, 0.5f * Mathf.Clamp(pr * 1.5f, 0, 1) * (live ? 1 : 0), 0.85f + 0.3f * pr, dt, 0.1f, 0.6f); }
        Flight(s, live, k, dt);
        foreach (var key in _spots.Keys.Where(x => !_seen.Contains(x) || !_spots[x].Alive).ToList()) { _spots[key].Free(); _spots.Remove(key); }
        // a worn hull ticks and knocks as it warms and cools, somewhere in the ship now and then
        if (live && (_knock -= dt) <= 0)
        {
            _knock = 15 + _r.NextDouble() * 45; int r = _r.Next(d.Rooms.Count); var bx = d.Rooms[r].Box; var at = new Vector3((float)(bx.Min.X + _r.NextDouble() * (bx.Max.X - bx.Min.X)), (float)bx.Max.Y - 0.1f, (float)(bx.Min.Z + _r.NextDouble() * (bx.Max.Z - bx.Min.Z)));
            var (c, m) = Reach(r); One(at, _r.Next(3) == 0 ? "creak" : "knock", c, m, 0.3f + (float)_r.NextDouble() * 0.25f, true);
        }
    }
    /// <summary>The ship moving: the drive roaring in the engine room as hard as she is pushed forward, the manoeuvring thrusters puffing at her corners as she turns or slides,
    /// and docking: the clamps taking the skids, the bay lift running under her, its stops, and the clamps letting go. Outside the hull there is rarely air, so most of it arrives through the frame.</summary>
    void Flight(Ship s, bool live, float k, float dt)
    {
        var d = s.Def; float fwd = s.Super == Sc.On ? 0 : Mathf.Clamp((float)(-s.Felt.Z / s.H.Fwd), 0, 1), slide = s.Super == Sc.On ? 0 : Mathf.Clamp((float)(new D3(s.Felt.X, s.Felt.Y, 0).Length / s.H.Side), 0, 1);
        Run("thrust", "thrust", d.Rooms[d.Engine].Box.Center.V(), d.Engine, fwd > 0.02f, (0.06f + 0.3f * fwd) * k, 0.8f + 0.35f * fwd, dt, 0.15f, 0.35f);
        float turn = dt > 0 ? Mathf.Clamp((float)((s.AngVel - _spin).Length / dt / 1.6), 0, 1) : 0; _spin = s.AngVel; float want = s.Dock == DockState.Free ? Mathf.Max(turn, slide) : 0;
        if ((_puff -= dt) <= 0 && want > 0.08f && live)
        {   // a thruster quad at a corner of the hull: front or back, by chance, on the side the push comes from
            _puff = 0.16f + (float)_r.NextDouble() * 0.14f; var at = new Vector3(s.Felt.X > 0 ? _lo.X : _hi.X, _r.Next(2) == 0 ? _lo.Y : _hi.Y, _r.Next(2) == 0 ? _lo.Z : _hi.Z); var (c, m) = Reach(-1); One(at, "rcs", c, m * 1.6f, (0.25f + 0.5f * want) * k / 2);
        }
        // docking: the jaws close on the skids just after they touch; the lift hums while it carries her; it stops with a clunk; the jaws let go as she leaves
        var under = new Vector3((_lo.X + _hi.X) / 2, _lo.Y, (_lo.Z + _hi.Z) / 2); var (uc, um) = Reach(-1);
        if (s.Dock == DockState.Settling && s.DockT >= 2.65 && !_clamped) { _clamped = true; if (live) One(under, "clamp", uc, um * 1.8f, 0.9f); }
        if (s.Dock != _dock)
        {
            if (live && _dock == DockState.Lowering && s.Dock == DockState.Docked || _dock == DockState.Docked && s.Dock == DockState.Raising) One(under, "clunk", uc, um * 1.6f, 0.7f);
            if (live && _dock == DockState.Raising && s.Dock == DockState.Free) One(under, "unclamp", uc, um * 1.8f, 0.9f);
            if (s.Dock == DockState.Free) _clamped = false; _dock = s.Dock;
        }
        // the jump drive charging: spooling up in the engine room, louder and higher as the jump nears; cancelled or jumped, it runs down with its pitch sagging
        if (s.Jumping == 1) _jc = Mathf.Clamp((float)(s.JumpT / JumpDrive.Charge), 0, 1); Run("spool", "spool", d.Rooms[d.Engine].Box.Center.V(), d.Engine, s.Jumping == 1, (0.05f + 0.2f * _jc * _jc) * k, 0.5f + 0.85f * _jc, dt, 1.5f, 3);   /* the pitch it reached, kept as it runs down */
        Run("lift", "lift", under, -1, s.Dock is DockState.Lowering or DockState.Raising, 0.35f * k, s.Dock == DockState.Raising ? 1.05f : 0.95f, dt, 0.5f, 0.6f);
    }
    /// <summary>For every room, the fewest shut doors between it and the listener. The last entry is outside.</summary>
    void Paths(Ship s, int room)
    {
        var d = s.Def; int n = d.Rooms.Count; if (_k.Length != n + 1) _k = new int[n + 1]; Array.Fill(_k, 99); _k[room < 0 ? n : room] = 0;
        for (bool more = true; more;) { more = false; for (int i = 0; i < d.Doors.Count; i++) { var dd = d.Doors[i]; int a = dd.A < 0 ? n : dd.A, b = dd.B < 0 ? n : dd.B, c = s.DoorOpen[i] || dd.Hole ? 0 : 1; if (_k[a] + c < _k[b]) { _k[b] = _k[a] + c; more = true; } if (_k[b] + c < _k[a]) { _k[a] = _k[b] + c; more = true; } } }
    }
    /// <summary>How much of a sound in room r arrives: straight through the air, and muffled through doors and the frame.</summary>
    (float c, float m) Reach(int r)
    {
        float a = Mathf.Clamp(Mathf.Min((float)_s!.P(r), _air) * 1.8f, 0, 1); int k = _k[r < 0 ? _k.Length - 1 : r]; float touch = _touch ? 0.3f : 0;   // sound needs air where it starts and where it is heard
        return k == 0 ? (a, touch * (1 - a)) : (0, Mathf.Max(a * (k == 1 ? 0.5f : k == 2 ? 0.2f : 0.07f), touch));
    }
    void One(Vector3 at, string n, float c, float m, float v, bool quiet = false) { if (c > 0.01f) _x.At(_v!, at, n, v * c); else if (m > 0.01f) _x.At(_v!, at, n, v * m * (quiet ? 0.7f : 1.4f), 1, true); }
    /// <summary>A loop at a place. It spins up over `up` seconds when it gets power and runs down over `down` when it loses it, the pitch sagging as it goes.</summary>
    void Run(string key, string snd, Vector3 at, int room, bool on, float vol, float pitch, float dt, float up = 1.2f, float down = 2.5f)
    {
        _seen.Add(key); if (!_spots.TryGetValue(key, out var sp)) { if (!on || !_x.Has(snd)) return; _spots[key] = sp = _x.Place(_v!, at, snd); }
        sp.Run = Mathf.MoveToward(sp.Run, on ? 1 : 0, dt / (on ? up : down)); if (on) sp.Level = vol; var (c, m) = Reach(room); float g = sp.Level * sp.Run;
        sp.Set(g * c, g * m, pitch * (0.45f + 0.55f * sp.Run), dt); if (!on && sp.Run <= 0) _seen.Remove(key);
    }
    /// <summary>Lets every loop go, when the player leaves for the menu or the ship goes.</summary>
    public void Quiet() { foreach (var sp in _spots.Values) sp.Free(); _spots.Clear(); _s = null; _v = null; }
}
