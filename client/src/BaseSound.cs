using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>How a machine standing on the ground outside reaches the listener, worked out once a frame. Sound needs air: outdoors it travels only through the world's own air, so on an airless moon a base is silent
/// from a few metres off. Through a hab's walls or a ship's hull it arrives muffled. What is bolted to the ground and shakes it (a drill, a reactor) also comes up through the boots of somebody standing within a few metres, low and dull, air or not.</summary>
public static class GroundEar
{
    public static Sfx? Snd; public static World? W; public static Vector3 Ear; public static float Amb, Air; static Player? _p; static Module? _hab; static bool _ship, _feet;
    public static void Begin(Sfx snd, World w, Player p, Vector3 ear, float ears, float amb)
    {
        Snd = snd; W = w; _p = p; Ear = ear; Air = Mathf.Clamp(ears * 1.8f, 0, 1); Amb = amb; _hab = w.InHab(p.Frame, p.Pos)?.hab; _ship = w.RoomOf(p).ship != null; _feet = p.Walking && p.Grounded > 0 && !p.Seated && p.Rides == "" && !_ship;
    }
    /// <summary>How much of a sound at a place on a body's ground (global position) arrives straight and muffled. self = the hab it is in, if it is a hab's own; ground = it shakes the ground.</summary>
    public static (float c, float m) Reach(int body, Vector3 at, Module? self = null, bool ground = false)
    {
        if (W == null || _p == null) return (0, 0); float o = body >= 0 && body < W.Sys.Bodies.Count ? Mathf.Clamp((float)(W.Sys.Bodies[body].SurfaceP / 101325) * 1.8f, 0, 1) : 0, d = at.DistanceTo(Ear);
        float c, m; if (_hab != null) { if (self == _hab) { c = Air; m = 0; } else { c = 0; m = Mathf.Min(o, Air) * 0.3f; } }   /* inside a hab: its own machines in the room, the rest through its walls */
        else if (self != null) { c = 0; m = Mathf.Min(o, Air) * 0.25f; }   /* a hab's insides heard from outside it */
        else if (_ship) { c = 0; m = Mathf.Min(o, Air) * 0.2f; }   /* through the hull of a ship set down beside it */
        else { c = Mathf.Min(o, Air) * (_p.Rides != "" ? 0.6f : 1); m = 0; }
        if (ground && _feet && d < 8) m = Mathf.Max(m, 0.3f * (1 - d / 8));   /* through the ground and the boots, as the ship's frame carries its machines */
        return (c, m);
    }
}

/// <summary>A base module heard: each machine runs its own loop at its place while it has work and power, spinning up and running down as a ship's machines do; doors, relays and the freight lander's touchdown sound once.
/// Levels are set against the ship's machines (ShipSound.Machines), heard from a few metres off.</summary>
public partial class ModuleView
{
    readonly Dictionary<string, Sfx.Spot> _hum = new(); readonly HashSet<string> _heard = new(); List<Module> _b = new(); double _kwh; float _hn; bool _pow, _busy_, _belt, _known, _inWas, _outWas, _downWas; int _cellsWas;
    /// <summary>Called every frame after <see cref="Tick"/>.</summary>
    public void Hear(World w, float dt)
    {
        if (GroundEar.Snd is not { } x) return; _heard.Clear(); float k = GroundEar.Amb; var core = _core; bool live = core != null && w.Now - core.At < 150 && M.On;   /* a base nobody is near stands still: its clock stops */
        if ((_hn -= dt) <= 0) { _hn = 0.25f; _pow = live && _kwh > 0; var (ice, water) = World.WetOf(_b); var (air, amax) = World.AirOf(_b); _busy_ = _pow && w.Busy(_b, M, ice, water, air, amax); _belt = M.Kind == "silo" && _pow && M.Ore.Values.Sum() < World.SiloHolds && w.RigsOn(_b).Count > 0; }   /* what it is doing, four times a second */
        bool pow = _pow, busy = _busy_;
        switch (M.Kind)
        {
            case "core": Run(x, "hum", "hum", this, new(0, 1.4f, 0), pow, 0.06f * k, 1, false, dt); break;   /* the console's electronics */
            case "computer": Run(x, "fan", "vent", this, new(0, 0.7f, 0), pow, 0.03f * k, 1.5f, false, dt); break;   /* its cooling fan: air through a small duct */
            case "charger": Run(x, "charger", "charger", this, new(0, 0.9f, 0), busy, 0.07f * k, 1, false, dt); if (_known && M.Cells > _cellsWas) One(x, new(0, 1.0f, 0.47f), "switch", 0.5f, false); break;   /* its transformer while it charges; a relay as each cell is done */
            case "icedrill": Run(x, "auger", "auger", this, new(0, 0.8f, 0), busy, 0.22f * k, 0.95f, true, dt, 2, 3); break;
            case "melter": Run(x, "melter", "melter", this, new(0, 0.9f, 0), busy, 0.1f * k, 1, false, dt, 3, 5); break;
            case "electrolyser": Run(x, "electrolyser", "electrolyser", this, new(0, 0.9f, 0), busy, 0.08f * k, 1, false, dt); break;
            case "reactor": Run(x, "reactor", "reactor", this, new(0, 1.2f, 0), live && M.Fuel > 0, (0.08f + 0.06f * (float)Math.Min(1, core!.Draw / Math.Max(1, World.ReactorKw))) * k, 0.85f, true, dt, 3, 6); break;
            case "silo": Run(x, "conveyor", "conveyor", this, new(0, 0.6f, -1.2f), _belt, 0.09f * k, 1, true, dt); break;
            case "greenhouse": Run(x, "vent", "vent", this, new(0, 1.3f, 0), busy, 0.06f * k, 1.1f, false, dt); break;   /* its fans moving the air over the beds */
            case "refinery": Run(x, "refinery", "refinery", this, new(0, 1.2f, 0), busy, 0.18f * k, 1, true, dt, 2, 4); break;
            case "drone": if (_drone != null) Run(x, "drone", "drone", _drone, Vector3.Zero, _away, 0.12f * k, 1, false, dt, 0.8f, 1.2f); break;
            case "hab": Hab(x, pow, k, dt); break;
            case "pad": Pad_(x, k, dt); break;
        }
        _known = true; _cellsWas = M.Cells;
        foreach (var key in _hum.Keys.Where(q => !_heard.Contains(q) || !_hum[q].Alive).ToList()) { _hum[key].Free(); _hum.Remove(key); }
    }
    /// <summary>Lets every loop go, when the module is out of reach and no longer drawn.</summary>
    public void Hush() { foreach (var sp in _hum.Values) sp.Free(); _hum.Clear(); }
    /// <summary>A hab: the fan moving its room's air, heard inside; its lock's pump and the air it moves while it cycles; each door of the lock as it opens and shuts.</summary>
    void Hab(Sfx x, bool pow, float k, float dt)
    {
        Run(x, "air", "vent", this, new(0, 2.3f, -0.9f), pow, 0.05f * k, 1, false, dt, 1.5f, 2.5f, true);
        var lk = new Vector3(0, 1.4f, 1.65f); Run(x, "pump", "pump", this, lk, pow && M.Goal != 0, 0.15f, M.Goal > 0 ? 1 : 0.9f, false, dt, 0.4f, 0.8f, true); Run(x, "lockair", "hiss", this, lk, pow && M.Goal != 0, 0.06f, 0.7f, false, dt, 0.3f, 0.5f, true);
        if (_known && M.In != _inWas) One(x, new(0, 1.2f, 0.9f), "door", 0.8f, false, true); if (_known && M.Out != _outWas) One(x, new(0, 1.2f, 2.4f), "door", 0.8f, false, true); _inWas = M.In; _outWas = M.Out;
    }
    /// <summary>The freight lander: its engines roaring as it comes down and climbs away, heard far off where there is air; a heavy settling on the pad as it touches down and the clamps letting go as it lifts.</summary>
    void Pad_(Sfx x, float k, float dt)
    {
        if (_lander == null) return; bool fly = _lander.Visible && _jets is { Visible: true }; float hgt = _lander.Visible ? _lander.Position.Y : 999, near = 1 - Mathf.Clamp(hgt / (float)From, 0, 1);
        Run(x, "lander", "thrust", _lander, new(0, 0.5f, 0), fly, (0.25f + 0.5f * near) * k, 0.7f + 0.25f * near, false, dt, 1.5f, 1.2f, false, 15, 900);
        bool down = _lander.Visible && hgt < 0.5f; if (_known && down && !_downWas) { One(x, Vector3.Zero, "crash", 0.35f, true, false, 0.6f); One(x, Vector3.Zero, "clamp", 0.6f, true); } else if (_known && !down && _downWas && _lander.Visible) One(x, Vector3.Zero, "unclamp", 0.6f, true); _downWas = down;
    }
    /// <summary>A loop at a place on the module, as <see cref="ShipSound"/> runs a ship's machines: up over `up` seconds when it starts work, down over `down` when it stops, its pitch sagging. Freed once quiet or out of hearing.</summary>
    void Run(Sfx x, string key, string snd, Node3D where, Vector3 pos, bool on, float vol, float pitch, bool ground, float dt, float up = 1.5f, float down = 2.5f, bool inside = false, float unit = 3, float max = 45)
    {
        var at = where.ToGlobal(pos); if (at.DistanceTo(GroundEar.Ear) > max) return; _heard.Add(key);
        if (!_hum.TryGetValue(key, out var sp)) { if (!on || !x.Has(snd)) { _heard.Remove(key); return; } _hum[key] = sp = x.Place(where, pos, snd, unit, max); }
        sp.Run = Mathf.MoveToward(sp.Run, on ? 1 : 0, dt / (on ? up : down)); if (on) sp.Level = vol; var (c, m) = GroundEar.Reach(GroundEar.W!.GroundBody(M.Frame), at, inside ? M : null, ground); float g = sp.Level * sp.Run;
        sp.Set(g * c, g * m, pitch * (0.45f + 0.55f * sp.Run), dt); if (!on && sp.Run <= 0) _heard.Remove(key);
    }
    void One(Sfx x, Vector3 pos, string n, float v, bool ground, bool inside = false, float pitch = 1)
    {
        var (c, m) = GroundEar.Reach(GroundEar.W!.GroundBody(M.Frame), ToGlobal(pos), inside ? M : null, ground); if (c > 0.01f) x.At(this, pos, n, v * c, pitch); else if (m > 0.01f) x.At(this, pos, n, v * m * 1.4f, pitch, true);
    }
}

/// <summary>Extractors standing on the ground heard: each drill beating as it bites, spun up and down with its bit. In space the suit's soles carry the nearest one instead (FieldView.Hum).</summary>
public partial class FieldView
{
    readonly Dictionary<int, Sfx.Spot> _rigHum = new();
    void RigHum(int id, Node3D n, float spin, float dt)
    {
        if (GroundEar.Snd is not { } x) return; var at = n.ToGlobal(new Vector3(0, 1, 0)); _rigHum.TryGetValue(id, out var sp);
        if (at.DistanceTo(GroundEar.Ear) > 45 || spin <= 0.001f) { if (sp != null) { sp.Free(); _rigHum.Remove(id); } return; }
        if (sp == null || !sp.Alive) { if (!x.Has("extractor")) return; _rigHum[id] = sp = x.Place(n, new Vector3(0, 1, 0), "extractor"); }
        var (c, m) = GroundEar.Reach(Site.Body, at, null, true); float g = 0.18f * GroundEar.Amb * spin; sp.Set(g * c, g * m, 0.45f + 0.55f * spin, dt);
    }
    void RigsGone(List<Rig> here) { foreach (var id in _rigHum.Keys.Where(k => here.All(r => r.Id != k)).ToList()) { _rigHum[id].Free(); _rigHum.Remove(id); } }
}
