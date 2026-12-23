namespace ColdBlack.Sim;

/// <summary>What a kind of base module is: its size standing on the ground (x across its front, y up, z front to back), the power it makes at full sun and draws while it works, what it stores, and the parts of it that can be used.</summary>
public sealed record ModuleDef(string Kind, string Name, D3 Size, double Sun, double Idle, double Work, double Store, (string part, D3 at, D3 size)[] Parts, double Tank = 0)
{
    /// <summary>The item a module is bought, carried and packed up as.</summary>
    public string Kit => "kit_" + Kind;
    public static readonly ModuleDef Core = new("core", "Base core", new(1.4, 3.0, 1.4), 0, 0.1, 0.1, 8, new[] { ("console", new D3(0, 1.45, 0.72), new D3(0.8, 0.6, 0.1)), ("base", new D3(0.45, 0.35, 0.74), new D3(0.35, 0.35, 0.12)) });
    public static readonly ModuleDef Battery = new("battery", "Battery bank", new(2.2, 1.3, 1.1), 0, 0, 0, 60, new[] { ("port", new D3(0.7, 0.85, 0.57), new D3(0.3, 0.3, 0.1)), ("base", new D3(-0.75, 0.35, 0.57), new D3(0.35, 0.35, 0.1)) });
    public static readonly ModuleDef Solar = new("solar", "Solar array", new(3.6, 2.4, 2.0), 4.5, 0, 0, 0, new[] { ("base", new D3(0, 0.55, 0.45), new D3(0.5, 0.4, 0.3)) });
    public static readonly ModuleDef Charger = new("charger", "Cell charger", new(1.2, 1.4, 0.9), 0, 0.05, 2.0, 0, new[] { ("rack", new D3(0, 1.0, 0.47), new D3(0.8, 0.35, 0.1)), ("base", new D3(0, 0.3, 0.47), new D3(0.35, 0.3, 0.1)) });
    /// <summary>A hab: a room to live in behind a lock on its front (sim/BaseHab.cs gives its walls and rooms).</summary>
    public static readonly ModuleDef Hab = new("hab", "Hab", new(6.0, 2.85, 4.9), 0, 0.5, 0.5, 0, new[] { ("panel_out", new D3(0.72, 1.35, 2.48), new D3(0.22, 0.3, 0.06)), ("panel", new D3(0.8, 1.35, 1.65), new D3(0.06, 0.3, 0.26)), ("panel_in", new D3(0.72, 1.35, 0.8), new D3(0.22, 0.3, 0.06)), ("bunk", new D3(-1.85, 0.5, -1.85), new D3(1.9, 0.6, 0.85)), ("base", new D3(2.0, 0.6, 0.98), new D3(0.35, 0.35, 0.1)) });
    /// <summary>Air tanks: the base's air, m³ at a breathing pressure, filled by hand from air bottles.</summary>
    public static readonly ModuleDef Tanks = new("tanks", "Air tanks", new(1.6, 2.1, 1.2), 0, 0, 0, 0, new[] { ("valve", new D3(0.45, 1.0, 0.62), new D3(0.3, 0.3, 0.1)), ("base", new D3(-0.45, 0.4, 0.62), new D3(0.35, 0.35, 0.1)) }, 200);
    /// <summary>An ice drill: an auger into icy ground, a hopper for what it digs (sim/BaseIce.cs).</summary>
    public static readonly ModuleDef IceDrill = new("icedrill", "Ice drill", new(1.6, 3.2, 1.6), 0, 0.1, 3.0, 0, new[] { ("hopper", new D3(0, 1.0, 0.82), new D3(0.7, 0.45, 0.1)), ("base", new D3(0.55, 0.35, 0.82), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A melter: ice from the hoppers to water, with a tap.</summary>
    public static readonly ModuleDef Melter = new("melter", "Ice melter", new(1.4, 1.7, 1.2), 0, 0.05, 1.5, 0, new[] { ("tap", new D3(0.35, 0.95, 0.62), new D3(0.25, 0.25, 0.12)), ("base", new D3(-0.4, 0.35, 0.62), new D3(0.3, 0.3, 0.1)) });
    /// <summary>An electrolyser: water to air for the tanks.</summary>
    public static readonly ModuleDef Electrolyser = new("electrolyser", "Electrolyser", new(1.8, 1.9, 1.2), 0, 0.05, 4.0, 0, new[] { ("base", new D3(0.6, 0.35, 0.62), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A reactor: steady power day and night from a fuel rod that lasts weeks (sim/BaseMachine.cs).</summary>
    public static readonly ModuleDef Reactor = new("reactor", "Reactor", new(2.0, 2.6, 2.0), 0, 0.2, 0, 0, new[] { ("rod", new D3(0.55, 1.1, 1.02), new D3(0.35, 0.35, 0.1)), ("base", new D3(-0.6, 0.35, 1.02), new D3(0.3, 0.3, 0.1)) });
    /// <summary>An ore silo: its conveyors take the ore from the extractors the base feeds.</summary>
    public static readonly ModuleDef Silo = new("silo", "Ore silo", new(2.2, 4.0, 2.2), 0, 0.3, 0, 0, new[] { ("chute", new D3(0, 0.95, 1.12), new D3(0.6, 0.45, 0.1)), ("base", new D3(0.75, 0.35, 1.12), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A greenhouse: greens to eat and air for the tanks, from water and light.</summary>
    public static readonly ModuleDef Greenhouse = new("greenhouse", "Greenhouse", new(4.0, 2.6, 3.0), 0, 0.2, 2.0, 0, new[] { ("crop", new D3(0.9, 0.95, 1.52), new D3(0.8, 0.5, 0.1)), ("base", new D3(-1.5, 0.35, 1.52), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A refinery: the silos' ore into steel, wire and electronics.</summary>
    public static readonly ModuleDef Refinery = new("refinery", "Refinery", new(3.0, 3.2, 2.0), 0, 0.3, 5.0, 0, new[] { ("bin", new D3(0.8, 0.8, 1.02), new D3(0.8, 0.5, 0.1)), ("base", new D3(-1.1, 0.35, 1.02), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A landing pad: a freight hand calls at it every few hours to sell what the base made and bring what it runs short of.</summary>
    public static readonly ModuleDef Pad = new("pad", "Landing pad", new(7.0, 0.2, 7.0), 0, 0.1, 0, 0, new[] { ("beacon", new D3(3.2, 1.2, 3.2), new D3(0.4, 1.4, 0.4)), ("base", new D3(3.2, 0.5, 3.42), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A maintenance drone and its dock: it keeps the base mended with steel from the refinery (sim/BaseWear.cs).</summary>
    public static readonly ModuleDef Drone = new("drone", "Maintenance drone", new(1.2, 1.1, 1.2), 0, 0.05, 0.6, 0, new[] { ("base", new D3(0, 0.3, 0.62), new D3(0.3, 0.3, 0.1)) });
    /// <summary>A base computer: a console on the base's bus, for those who would program their base (sim/BaseBus.cs, firmware sim/Assets/basecore.lc).</summary>
    public static readonly ModuleDef Computer = new("computer", "Base computer", new(0.9, 1.5, 0.7), 0, 0.05, 0, 0, new[] { ("screen", new D3(0, 1.16, 0.36), new D3(0.7, 0.45, 0.1)), ("base", new D3(0.28, 0.3, 0.37), new D3(0.3, 0.3, 0.1)) });
    public static readonly ModuleDef[] All = { Core, Battery, Solar, Charger, Hab, Tanks, IceDrill, Melter, Electrolyser, Reactor, Silo, Greenhouse, Refinery, Pad, Drone, Computer };
    public static ModuleDef Of(string kind) => All.First(d => d.Kind == kind);
    public static bool IsKit(string id) => id.StartsWith("kit_") && All.Any(d => d.Kit == id);
}

/// <summary>A module set down on the ground. Its owner is a player or a syndicate (sim/SynBases.cs). Modules of one owner within <see cref="World.LinkReach"/> of one another, in a chain from a core, make one base; the core keeps the base's name and clock.</summary>
public class Module
{
    public int Id; public string Kind = "", Owner = "", OwnerName = "", Frame = "", Name = "";
    /// <summary>A syndicate base's core: the member who founded it for the syndicate or handed it over. It goes back to them if the syndicate is dissolved.</summary>
    public string From = "";
    public D3 Pos; /* the middle of its foot, in its ground frame */ public int Turn; /* quarter turns about up; its front faces +z turned so far */ public bool On = true;
    /// <summary>Power stored, kWh (a core and a battery bank).</summary>
    public double Charge;
    /// <summary>A charger: how far the next cell is charged, 0 to 1, and how many charged cells stand in its rack.</summary>
    public double Part; public int Cells;
    /// <summary>A core: when its base was last worked out, and what it made and drew then (kW).</summary>
    public double At, Gen, Draw;
    /// <summary>Air tanks: the air in them, m³. A hab: the air in its room, m³; how stale it has gone, 0 to 1; its lock's pressure (0 to 1, atm), which way it is cycling, and which of its doors stand open.</summary>
    public double Air, Gas, Stale, LockP; public int Goal; public bool In, Out;
    /// <summary>An ice drill: the ice in its hopper, kg. A melter: the water in it, kg.</summary>
    public double Ice, Water;
    /// <summary>A reactor: seconds of full power left in its rod. A greenhouse: its ripe greens (and how far the next has grown). An ore silo: the ore in it, by item.</summary>
    public double Fuel, Crop; public Dictionary<string, int> Ore = new();
    /// <summary>A refinery: the goods it has made, waiting in its bin.</summary>
    public Dictionary<string, int> Bin = new();
    /// <summary>How worn it is, 0 (new) to 1 (worn out). A drone: the module it is mending.</summary>
    public double Wear; public int Tend;
    /// <summary>A base computer: its CPU, screen and program (sim/BaseBus.cs).</summary>
    public Computer_? Comp;
    /// <summary>A core: the players its owner has given leave to come onto the base (sim/Trespass.cs). The owner's crew have it always.</summary>
    public HashSet<string> Allow = new();
    public ModuleDef Def => ModuleDef.Of(Kind);
}

public partial class World
{
    public List<Module> Modules = new(); public int NextModule = 1; double _nextBase;
    /// <summary>How far apart (m) modules can stand and still be one base; how near (m) an extractor must stand to run from a base's power; how many bases each player may have.</summary>
    public const double LinkReach = 30, RigReach = 30; public const int BasesEach = 2;
    /// <summary>What an extractor draws, kW; the power in an industrial cell, kWh (an extractor runs <see cref="CellLife"/> on one); the cells a charger's rack holds.</summary>
    public const double RigKw = 1.5, CellKwh = CellLife / 3600 * RigKw; public const int RackCells = 4;

    // ---------------------------------------------------------------- where its parts are
    /// <summary>The lowest and highest ground under a foot of the size given (x and z) centred at a point: a grid of samples, finer under a big foot, so a bump under the middle of a pad is not missed.</summary>
    public (double lo, double hi) FootSpan(string frame, D3 at, D3 size) { int n = Math.Max(size.X, size.Z) > 3 ? 4 : 2; double lo = double.MaxValue, hi = double.MinValue; for (int i = 0; i <= n; i++) for (int j = 0; j <= n; j++) { double h = Floor(frame, at + new D3((i / (double)n - 0.5) * size.X, 0, (j / (double)n - 0.5) * size.Z), false); lo = Math.Min(lo, h); hi = Math.Max(hi, h); } return (lo, hi); }
    public static D3 Turned(Module m, D3 v) => (m.Turn & 3) switch { 0 => v, 1 => new(v.Z, v.Y, -v.X), 2 => new(-v.X, v.Y, -v.Z), _ => new(-v.Z, v.Y, v.X) };
    /// <summary>The box a module fills on the ground.</summary>
    public static Box BoxOf(Module m) { var s = Turned(m, m.Def.Size); s = new(Math.Abs(s.X), s.Y, Math.Abs(s.Z)); return Box.At(m.Pos + new D3(0, s.Y / 2, 0), s.X, s.Y, s.Z); }
    static Box PartBox(Module m, D3 at, D3 size) { var s = Turned(m, size); return Box.At(m.Pos + Turned(m, at), Math.Abs(s.X), s.Y, Math.Abs(s.Z)); }
    /// <summary>A module's middle in its body's axes, so modules and extractors in different ground frames can be measured against one another.</summary>
    public D3 OnBody(string frame, D3 l) => Spot(frame) is { } g ? g.Origin + g.Rot * l : l;
    public IEnumerable<Module> ModulesAt(string frame) => Modules.Where(m => m.Frame == frame);

    /// <summary>A core and every module joined to it: the owner's modules in the same frame, each within LinkReach of one already in.</summary>
    public List<Module> BaseOf(Module core)
    {
        var all = Modules.Where(m => m.Owner == core.Owner && m.Frame == core.Frame).ToList(); var on = new List<Module> { core }; var left = all.Where(m => m != core && m.Kind != "core").ToList();
        for (bool more = true; more;) { more = false; foreach (var m in left.ToList()) if (on.Any(o => (o.Pos - m.Pos).Length <= LinkReach)) { on.Add(m); left.Remove(m); more = true; } }
        return on;
    }
    /// <summary>The core whose base a module belongs to, if any.</summary>
    public Module? CoreOf(Module m) => m.Kind == "core" ? m : Modules.Where(c => c.Kind == "core" && c.Owner == m.Owner && c.Frame == m.Frame).FirstOrDefault(c => BaseOf(c).Contains(m));
    /// <summary>A base's stored power and the most it can hold, kWh.</summary>
    public (double kwh, double max) Stored(List<Module> b) => (b.Sum(m => m.Charge), b.Sum(m => m.Def.Store));
    /// <summary>Extractors close enough to a base to run from its power: its owner's, on the ground, within RigReach of one of its modules.</summary>
    public List<Rig> RigsOn(List<Module> b) { var at = b.Select(m => OnBody(m.Frame, m.Pos)).ToList(); return Rigs.Where(r => r.Owner == b[0].Owner && IsGround(r.Site) && GroundSys(r.Site) == GroundSys(b[0].Frame) && OnBody(r.Site, SeamOf(r).Box.Center) is var q && at.Any(a => (a - q).Length <= RigReach)).ToList(); }

    // ---------------------------------------------------------------- running
    /// <summary>Works out a base up to now, a minute at a time: the sun on its arrays, what its modules draw, its stores, the cells it charges and the extractors it feeds. A base only runs while its owner is in the world. Run in the base's own system (<see cref="RunBase"/>).</summary>
    void RunBaseHere(Module core)
    {
        double dt = Now - core.At; core.At = Now; if (dt <= 0 || Mirror) return; if (!Awake(core.Owner)) return; var b = BaseOf(core); dt = Math.Min(dt, 3600);
        double sun = Spot(core.Frame) is { } g ? Math.Max(0, SunOver(g.Body, (g.Origin + g.Rot * core.Pos).Norm()).sin) : 0;
        double gen = b.Where(m => m.On).Sum(m => m.Def.Sun * Eff(m)) * sun; var busy = Wanting(b);
        double idle = b.Where(m => m.On).Sum(m => m.Def.Idle), work = busy.Sum(x => x.kw); var (kwh, max) = Stored(b);
        double have = kwh + (gen - idle) * dt / 3600, nuke = Reactors(b, work * dt / 3600 + max - have, dt); have += nuke; gen += nuke * 3600 / dt; double run = work <= 0 ? 0 : Math.Clamp(have / (work * dt / 3600), 0, 1);   /* the machines slow together, then stop, as the store runs dry */
        have = Math.Clamp(have - work * run * dt / 3600, 0, max); Work(b, busy, run, dt);
        foreach (var r in RigsOn(b)) { if (!r.On) continue; Settle(r); double want = (CellLife - r.Power) / 3600 * RigKw, give = Math.Min(want, Math.Max(0, have - max * 0.1)); if (give <= 0) continue; r.Power += give * 3600 / RigKw; have -= give; }   /* the extractors take what is left over a tenth */
        Convey(b, RigsOn(b), have > 0); Freight(b, dt, have > 0); Age(b, dt); Share(b, have); core.Gen = gen; core.Draw = idle + work * run; Breathe(b, dt, have > 0);
    }
    /// <summary>Spreads a base's power over its stores by how much each holds.</summary>
    static void Share(List<Module> b, double kwh) { double max = b.Sum(m => m.Def.Store); foreach (var m in b) m.Charge = max > 0 ? kwh * m.Def.Store / max : 0; }
    /// <summary>Once a minute: every base works itself out.</summary>
    void Bases() { if (Now < _nextBase) return; _nextBase = Now + 60; foreach (var c in Modules.Where(m => m.Kind == "core").ToList()) RunBase(c); }

    // ---------------------------------------------------------------- setting down and packing up
    /// <summary>Why a kit cannot be set down where the player stands, or "" if it can; and where it would go.</summary>
    public (string why, D3 at, int turn, string frame) Siting(Player p, string kit)
    {
        var d = ModuleDef.All.First(x => x.Kit == kit); if (!IsGround(p.Frame) || !p.Walking) return ("set it down on open ground", D3.Zero, 0, p.Frame);
        var fw = (p.Rot * D3.Forward).With(1, 0); if (fw.Length < 0.1) fw = D3.Forward; fw = fw.Norm(); int turn = ((int)Math.Round(DMath.Atan2(-fw.X, -fw.Z) / (Math.PI / 2)) % 4 + 4) % 4;   /* its front to the player */
        var m = new Module { Kind = d.Kind, Turn = turn }; var foot = BoxOf(m); double reach = Math.Max(foot.Size.X, foot.Size.Z) / 2 + 1.2; var at = p.Pos + fw * reach; var frame = p.Frame;
        var mine = Modules.Where(o => o.Kind == "core" && Builds(p, o.Owner)).ToList(); var wb = OnBody(p.Frame, at); var near = mine.FirstOrDefault(c => GroundBody(c.Frame) == GroundBody(p.Frame) && BaseOf(c).Any(o => (OnBody(o.Frame, o.Pos) - wb).Length <= LinkReach));
        if (near != null && near.Frame != p.Frame && Spot(near.Frame) is { } hg)   /* the player stands in another ground frame than the base: the module goes in the base's */
        { frame = near.Frame; at = hg.Rot.Inv() * (wb - hg.Origin); var f2 = (hg.Rot.Inv() * (Spot(p.Frame)!.Rot * fw)).With(1, 0).Norm(); turn = ((int)Math.Round(DMath.Atan2(-f2.X, -f2.Z) / (Math.PI / 2)) % 4 + 4) % 4; m.Turn = turn; foot = BoxOf(m); }
        var (lo, hi) = FootSpan(frame, at, foot.Size);
        if (hi - lo > (d.Kind is "hab" or "pad" ? HabSlope : 0.9)) return ("the ground is too steep here", at, turn, frame);
        if (d.Kind == "icedrill" && Spot(frame) is { } ig && IceIn(ig.Body, (ig.Origin + ig.Rot * at).Norm()) <= 0) return ("there is no ice under this ground", at, turn, frame); at = at.With(1, hi - 0.05); m.Pos = at; m.Frame = frame; var box = BoxOf(m);
        if (InCity(frame, at)) return ("not in a city", at, turn, frame);
        foreach (var o in ModulesAt(frame)) if (BoxOf(o).Grow(0.3).Hits(box)) return ($"the {o.Def.Name.ToLower()} is in the way", at, turn, frame);
        foreach (var v in Rovers) if (v.Frame == frame && RoverBoxes(v).Any(rb => rb.Hits(box))) return ($"the {v.Def.Noun()} is in the way", at, turn, frame);
        foreach (var k in FrameDef(frame).Rocks) if (k.Touch(box.Center).gap < Math.Max(box.Size.X, box.Size.Z) / 2) return ("a rock is in the way", at, turn, frame);
        if (d.Kind == "core") { if (near != null) return ("this base has a core already", at, turn, frame); var co = CoreOwner(p); if (co != p.Id) { if (Modules.Count(c => c.Kind == "core" && c.Owner == co) >= SynBaseCap(SynById(co)!)) return ($"{OwnerNameOf(co)} holds {SynBaseCap(SynById(co)!)} bases already", at, turn, frame); } else if (mine.Count(c => c.Owner == p.Id) >= BasesEach) return ($"you have {BasesEach} bases already", at, turn, frame); }
        else if (near == null) return (mine.Count == 0 ? "set down a base core first" : $"too far from your base: within {LinkReach:0} m of one of its modules", at, turn, frame);
        return ("", at, turn, frame);
    }
    bool InCity(string frame, D3 at) => Spot(frame) is { } g && Sys.Bodies[g.Body].Land.Cities.Any(c => ((g.Origin + g.Rot * at).Norm() - c.C).Length * Sys.Bodies[g.Body].R < c.Reach * City.Edge + 200);
    /// <summary>Sets down the kit the player carries as a module, or says why not and keeps it in hand.</summary>
    bool SetDown(Player p)
    {
        if (p.Load is not { } l || !ModuleDef.IsKit(l.Big)) return false; var (why, at, turn, frame) = Siting(p, l.Big); if (why != "") { Tell(p, char.ToUpper(why[0]) + why[1..]); return true; }
        var d = ModuleDef.All.First(x => x.Kit == l.Big); var o = d.Kind == "core" ? CoreOwner(p) : BuildsFor(p, frame, at) ?? p.Id; var m = new Module { Id = NextModule++, Kind = d.Kind, Owner = o, OwnerName = OwnerNameOf(o), Frame = frame, Pos = at, Turn = turn, At = Now };
        if (d.Kind == "core") { m.Name = o == p.Id ? $"{p.Name}'s base" : $"{OwnerNameOf(o)} base {Modules.Count(c => c.Kind == "core" && c.Owner == o) + 1}"; if (SynById(o) is { } ys) { m.From = p.Id; p.SynFound = false; Entry(ys, "base", p.Id, p.Id, 0, $"{m.Name} founded for the syndicate by {p.Name}"); } }
        foreach (var c in Modules.Where(c => c.Kind == "core" && c.Owner == o && c.Frame == frame).ToList()) RunBase(c);   /* the base it joins is worked out up to now first */
        Modules.Add(m); p.Load = null; Event("clunk", p.Id, 1); Tell(p, d.Kind switch { "core" => "Base core set down. Modules within 30 m of it join its base", "battery" => "Battery bank set down. Fit industrial cells to charge it", "solar" => "Solar array set down. It charges the base's batteries by day", _ => $"{d.Name} set down" }); return true;
    }

    // ---------------------------------------------------------------- looking and using
    /// <summary>The module part a ray from the eye meets first, and how far along.</summary>
    public (string key, double t)? ModuleRay(string frame, D3 o, D3 dir)
    {
        (string, double)? best = null; foreach (var m in ModulesAt(frame)) { var b = BoxOf(m); if ((b.Closest(o) - o).LengthSq > 25) continue; double tb = double.PositiveInfinity; foreach (var sb in Solids(m)) tb = Math.Min(tb, sb.Ray(o, dir)); string key = $"bm{m.Id}.body"; double t = tb;
            foreach (var (part, at, size) in m.Def.Parts) { double tp = PartBox(m, at, size).Grow(0.03).Ray(o, dir); if (tp - 0.1 < t) { t = tp - 0.1; key = $"bm{m.Id}.{part}"; } } if (t <= Player.Reach + 0.5 && (best == null || t < best.Value.Item2)) best = (key, t); }
        return best;
    }
    (Module m, string part)? ModuleKey(string key) { int d = key.IndexOf('.'); if (d < 3 || !int.TryParse(key[2..d], out int id)) return null; var m = Modules.FirstOrDefault(x => x.Id == id); return m == null ? null : (m, key[(d + 1)..]); }
    static string Kw(double k) => k >= 10 ? $"{k:0} kW" : $"{k:0.0} kW";
    /// <summary>How long a base's store lasts at what it draws now, or how long it takes to fill.</summary>
    static string Lasts(double kwh, double max, double net) => net < -1e-3 ? $"{kwh / -net:0.0} h left" : net > 1e-3 && kwh < max - 0.05 ? $"full in {(max - kwh) / net:0.0} h" : kwh >= max - 0.05 ? "full" : "steady";
    /// <summary>What looking at a part of a module offers, with how worn it is said where nothing else is.</summary>
    Aim ModuleAim(Player p, string key) { var a = ModuleAim_(p, key); return ModuleKey(key) is var (m, part) && part != "base" && a.Alt == "" && Worn(m) != "" ? a with { Alt = Worn(m) } : a; }
    Aim ModuleAim_(Player p, string key)
    {
        if (ModuleKey(key) is not var (m, part)) return new(key, "", ""); bool may = May(p, m.Owner), free = p.Load == null; string whose = may ? "" : $"belongs to {m.OwnerName}"; var core = CoreOf(m); var b = core != null ? BaseOf(core) : new() { m }; var (kwh, max) = Stored(b); double net = core != null ? core.Gen - core.Draw : 0;
        string power = core == null ? "not joined to a base" : $"{kwh:0.0} of {max:0} kWh, {Lasts(kwh, max, net)}";
        if (part == "base") { bool alone = m.Kind != "core" || b.Count == 1, pack = MayPack(p, m.Owner); return new(key, $"{m.Def.Name}  pack up", pack && free && alone ? "pack up" : "", 3, whose != "" ? whose : !pack ? $"{m.OwnerName}'s: only its owner's chosen may pack it up" : !free ? "your hands are full" : !alone ? "pack up the base's other modules first" : m.Kind == "charger" && m.Cells > 0 ? "take the cells first" : m.Kind == "silo" && m.Ore.Values.Sum() > 0 || m.Kind == "refinery" && m.Bin.Values.Sum() > 0 ? "empty it first" : ""); }
        if (MendAim(p, m, part, key) is { } mend) return mend;
        if (MachineAim(p, m, part, key, core, b, may, free) is { } ma) return ma;
        if (m.Kind == "computer") return new(key, $"Base computer{(core == null ? "" : $"  {core.Name}")}", part == "screen" && may && free && core != null ? "use the terminal" : "", 0, part != "screen" ? "" : !may ? $"belongs to {m.OwnerName}" : core == null ? "not joined to a base" : !(Stored(b).kwh > 0) ? "no power" : "");
        switch (m.Kind)
        {
            case "core": return new(key, $"{core?.Name ?? m.Name}  {power}", part == "console" && Keeps(p, m.Owner) && free ? "who may come onto the base" : "", 0, $"{Kw(m.Gen)} in, {Kw(m.Draw)} out, {b.Count} modules");
            case "battery": { bool has = p.InHand == "icell", room = kwh < max - CellKwh * 0.5; return new(key, $"Battery bank  {power}", part == "port" && has && room && core != null ? "fit industrial cell" : "", 0.8, part != "port" ? "" : core == null ? "not joined to a base" : !room ? "full" : has ? "" : Want(p, "icell"), Tool: true); }
            case "solar": { double sun = core != null && Spot(m.Frame) is { } g ? Math.Max(0, SunOver(g.Body, (g.Origin + g.Rot * m.Pos).Norm()).sin) : 0; return new(key, $"Solar array  {Kw(m.Def.Sun * sun)} of {Kw(m.Def.Sun)}", "", 0, sun <= 0 ? "the sun is down" : core == null ? "not joined to a base" : ""); }
            case "hab": { var lg = HabGoal(m, part); string st = $"Airlock  {(m.In ? RoomP(m) : m.LockP) * 100:0}% atm{(m.Goal < 0 ? ", pumping out" : m.Goal > 0 ? ", filling" : m.Out ? ", outer door open" : m.In ? ", inner door open" : "")}";
                if (part == "bunk") { var ha = HabAir(p); return new(key, $"Bunk  room {RoomP(m) * 100:0}% atm{(m.Stale > 0.3 ? ", stale" : "")}", ha is { ok: true } ? "sleep" : "", 0.5, ha is { ok: true } ? "" : "the air is not fit to sleep in"); }
                if (part.StartsWith("panel")) return new(key, st, lg is null ? "" : lg < 0 ? "pump out and open the outer door" : "fill and open the inner door", 0, lg < 0 && !SuitWorks(p) && part != "panel_out" ? "vacuum outside: you have no suit on" : core == null ? "not joined to a base" : !(Stored(b).kwh > 0) ? "no power" : "");
                return new(key, $"Hab  room {RoomP(m) * 100:0}% atm", "", 0, core == null ? "not joined to a base" : ""); }
            case "tanks": { var (air, amax) = AirOf(b); bool has = p.InHand == "airtank"; return new(key, $"Air tanks  {air:0} of {amax:0} m³", part == "valve" && has && air < amax - BottleAir * 0.5 ? "empty an air bottle into them" : "", 1.2, part != "valve" ? "" : air >= amax - BottleAir * 0.5 ? "full" : has ? "" : Want(p, "airtank"), Tool: true); }
            case "icedrill": { double ice = IceUnder(m); return new(key, $"Ice drill  {m.Ice:0} of {HopperKg:0} kg, {ice * 100:0}% ice below", "", 0, core == null ? "not joined to a base" : ice <= 0 ? "no ice below" : m.Ice >= HopperKg - 0.01 ? "hopper full" : !(Stored(b).kwh > 0) ? "no power" : $"{DrillRate * ice:0} kg an hour"); }
            case "melter": { bool thirsty = p.Water < 96; return new(key, $"Ice melter  {m.Water:0} of {MelterKg:0} kg water", part == "tap" && m.Water >= TapKg && thirsty && !p.SuitOn ? "drink" : "", 0.6, part != "tap" ? (core == null ? "not joined to a base" : "") : m.Water < TapKg ? "dry" : p.SuitOn ? "not through a suit" : !thirsty ? "not thirsty" : ""); }
            case "electrolyser": { var (_, water) = WetOf(b); var (air, amax) = AirOf(b); return new(key, $"Electrolyser  {(water > 0.01 && air < amax - 0.01 && Stored(b).kwh > 0 ? $"{LyseRate * AirPerKg:0} m³ of air an hour" : "idle")}", "", 0, core == null ? "not joined to a base" : water <= 0.01 ? "no water" : amax <= 0 ? "no air tanks" : air >= amax - 0.01 ? "the tanks are full" : !(Stored(b).kwh > 0) ? "no power" : ""); }
            case "charger": return new(key, $"Cell charger  {m.Cells} of {RackCells} charged{(m.Cells < RackCells ? $", next {m.Part * 100:0}%" : "")}", part == "rack" && may && m.Cells > 0 && free ? "take a charged cell" : m.On ? "switch off" : "switch on", 0.4, whose != "" ? whose : part == "rack" && m.Cells > 0 && !p.Fits("icell") ? "your pack is full" : core == null ? "not joined to a base" : "");
        }
        return new(key, m.Def.Name, "");
    }
    void DoModule(Player p, string key)
    {
        if (ModuleKey(key) is not var (m, part)) return; var core = CoreOf(m); if (core != null) RunBase(core);
        if (part == "base" && m.Kind == "hab" && People.Any(q => InHab(q.Frame, q.Pos + q.Up * 0.6)?.hab == m)) { Tell(p, "Somebody is inside it"); return; }
        if (part == "base") { if (!MayPack(p, m.Owner) || p.Load != null || m.Kind == "core" && core != null && BaseOf(core).Count > 1) return; if (m.Kind == "charger" && m.Cells > 0 || m.Kind == "silo" && m.Ore.Values.Sum() > 0 || m.Kind == "refinery" && m.Bin.Values.Sum() > 0) return; Modules.Remove(m); if (core != null && m != core) { var b = BaseOf(core); Share(b, Math.Min(Stored(b).kwh, Stored(b).max)); } p.Load = new() { Big = m.Def.Kit, Items = new() { [m.Def.Kit] = 1 } }; Event("clunk", p.Id, 1); return; }
        if (m.Kind == "battery" && part == "port") { if (core == null || !p.Has("icell")) return; var b = BaseOf(core); var (kwh, max) = Stored(b); if (kwh > max - CellKwh * 0.5) return; p.Give("icell", -1); Share(b, Math.Min(max, kwh + CellKwh)); Event("clunk", p.Id, 0.8); return; }
        if (DoMend(p, m, part) || DoMachine(p, m, part)) return;
        if (m.Kind == "core" && part == "console" && Keeps(p, m.Owner) && p.Load == null) { Event("ui", p.Id, m.Id, "base"); return; }
        if (m.Kind == "computer" && part == "screen" && May(p, m.Owner) && p.Load == null) { CompOf(m); p.AtTerminal = true; p.TermAt = ModuleTerm + m.Id; p.TermIdx = 0; return; }
        if (m.Kind == "hab") { if (part == "bunk") { if (HabAir(p) is { ok: true }) p.Asleep = true; return; } if (part.StartsWith("panel") && HabGoal(m, part) is { } g && core != null && Stored(BaseOf(core)).kwh > 0) Ask(m, g); return; }
        if (m.Kind == "tanks" && part == "valve") { if (!p.Has("airtank")) return; var b = core != null ? BaseOf(core) : new() { m }; var (air, amax) = AirOf(b); if (air > amax - BottleAir * 0.5) return; p.Give("airtank", -1); Draw_(b, -BottleAir); Event("pump", p.Id, 0.6); return; }
        if (m.Kind == "melter" && part == "tap") { if (m.Water < TapKg || p.SuitOn || p.Water >= 96) return; m.Water -= TapKg; p.Water = Math.Min(100, p.Water + TapDrink); Event("use", p.Id, 1); return; }
        if (m.Kind == "charger") { if (!May(p, m.Owner)) return; if (part == "rack" && m.Cells > 0) { if (!p.Fits("icell")) { Tell(p, "Your pack is full"); return; } m.Cells--; p.Give("icell"); Event("pick", p.Id, 1); } else { m.On = !m.On; Event("switch", p.Id, 1); } }
    }
}
