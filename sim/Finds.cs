namespace ColdBlack.Sim;

/// <summary>Something a ship's sensors picked up near where she came out of a jump: a ship in distress, a drifting wreck, a cargo pod, a rich seam, or in an uncharted system a lost survey probe's data cache.
/// It is a site of its own for a while (its <see cref="Site"/>, address "system/fxN"), shared by everyone in the system, and then it is gone.</summary>
public class Find
{
    /// <summary>Its site's address, and what it is: beacon, wreck, pod, seam or cache.</summary>
    public string Id = "", Kind = "", Sys = "";
    /// <summary>A ship in distress: what she is short of (fuel, air, an item, or evac when only taking her crew off will do), how much, what her crew pay, whose standing it earns, and her ship's id.</summary>
    public string Need = "", Faction = "", Ship = ""; public int Qty, Pay;
    /// <summary>When it was picked up and when it is gone; for a ship helped, when she lights her drive and leaves.</summary>
    public double Born, Ends, Gone;
    /// <summary>A beacon left so long that only a wreck is there; a ship that has been helped or abandoned.</summary>
    public bool Old, Done;
    /// <summary>Ships whose crews the distress call has already reached; players whose sensors have read the data cache.</summary>
    public List<string> Told = new(), Read = new();
    /// <summary>Where it is: an orbit round the star close to the arrival point it was seen from.</summary>
    public SiteDef Site = new();
}

public partial class SaveData { public List<Find>? Finds; public Dictionary<string, double>? FindRolled; public int NextFind = 1; }

/// <summary>Things to find at stops. On coming out of a jump the sensors sometimes pick up something near the arrival point (<see cref="FindChance"/>): an optional detour of a few minutes, never needed.
/// Finds are rolled on the server from the world's seed, the star and the moment, kept in <see cref="Finds"/> (saved, sent to clients as sites), last 30 to 60 minutes and are gone; a star that has just been rolled for is quiet for <see cref="Quiet"/>, so jumping back and forth farms nothing.</summary>
public partial class World
{
    /// <summary>What the sensors have picked up and not yet lost, in every system.</summary>
    public List<Find> Finds = new();
    /// <summary>When each star was last rolled for, while that was less than <see cref="Quiet"/> ago.</summary>
    public Dictionary<string, double> FindRolled = new(); int _nextFind = 1;
    /// <summary>Ships come out of a jump this tick: their sensors look round at its end, once nothing else is going through the lists of ships and wrecks.</summary>
    readonly List<Ship> _arrived = new();

    // ---- tuning (first guesses for the balance pass)
    /// <summary>How long a find lasts, s: between these.</summary>
    public const double FindLife0 = 1800, FindLife1 = 3600;
    /// <summary>After a roll at a star, hit or miss, nothing more is rolled there for this long, s, whoever arrives.</summary>
    public const double Quiet = 3600;
    /// <summary>How far from the arrival point a find lies, m: a short supercruise hop.</summary>
    public const double FindNear = 2e8, FindFar = 1.2e9;
    /// <summary>The share of finds in a system of each character, before lawless space adds its own.</summary>
    public static double FindShare(Settled c) => c switch { Settled.Core => 0.2, Settled.Farming => 0.26, Settled.Industrial => 0.3, Settled.Mining => 0.34, Settled.Frontier => 0.4, Settled.Derelict => 0.46, _ => 0.4 };
    /// <summary>Where no faction keeps law there is more adrift, by this much.</summary>
    public const double Lawless = 1.15;

    /// <summary>The address of a find: its local id starts "fx".</summary>
    public static bool IsFind(string id) => id.IndexOf('/') is > 0 and var i && id.Length > i + 2 && id[i + 1] == 'f' && id[i + 2] == 'x';
    public Find? FindAt(string id) { foreach (var f in Finds) if (f.Id == id) return f; return null; }
    /// <summary>The finds in a system.</summary>
    public IEnumerable<Find> FindsIn(string sys) => Finds.Where(f => f.Sys == sys);

    /// <summary>The chance that a ship coming out of a jump into the current system picks something up: about one arrival in three, more in wild and lawless space, fewer in a busy core.
    /// The one place it is decided, so the crew sensor station to come can raise it (<see cref="SensorGain"/>).</summary>
    public double FindChance(Ship s) => Math.Min(1, Math.Min(0.75, FindShare(Sys.Character) * (Lawful(Sys) ? 1 : Lawless)) * SensorGain(s));
    /// <summary>For tests: a gain on every ship's sensors besides the station's (<see cref="SensorGain"/>). Not saved.</summary>
    internal double SensorBoost = 1;
    /// <summary>Whether any lawful faction has a station in a system.</summary>
    static bool Lawful(StarSystem y) => y.Sites.Any(x => x.Def == "station" && x.Faction != "" && Civ.Of(x.Faction).Lawful);
    /// <summary>The hook for the ambushes that will come with combat: the share of finds that are a trap. Nothing is a trap yet.</summary>
    public double TrapShare(Ship s) => 0;

    /// <summary>A ship has come out of a jump into the current system: once a star is quiet again, a roll for something near; then the sensors report whatever is there to be found, near or far.</summary>
    internal void Sensed(Ship s)
    {
        if (Mirror || Who(s.Owner) is null) return; var star = s.SysId; if (FindRolled.Count > 0 && FindRolled.Values.Any(t => Now - t >= Quiet)) { FindRolled = FindRolled.Where(k => Now - k.Value < Quiet).ToDictionary(k => k.Key, k => k.Value); FindLook = FindLook.Where(k => FindRolled.ContainsKey(k.Key)).ToDictionary(k => k.Key, k => k.Value); }   /* a new table, so a loaded game's matches this one's to the last entry */
        if (!FindRolled.ContainsKey(star)) { FindRolled[star] = Now; var r = RollAt(star, Now); double c = FindChance(s); FindLook[star] = c; if (r.Unit() < c) { FindLook[star] = 2; Spawn(s, KindFor(Sys, s, ref r), ref r); } }
        foreach (var f in FindsIn(star).Where(f => !f.Done)) Report(s, f);
    }
    /// <summary>Which kind of find, by where: data caches only where nobody has charted (twice as often for an active scan, which picks them out), ships in trouble and lost cargo where there is traffic, wrecks and seams where there is not.</summary>
    string KindFor(StarSystem y, Ship s, ref Rng r)
    {
        bool wild = !ChartedStar(y.Id), busy = y.Sites.Any(x => x.Def == "station"); var w = wild ? new[] { ("cache", Active(ScanOf(s)) ? 64 : 32), ("wreck", 24), ("seam", 30), ("beacon", 10), ("pod", 4) } : !busy ? new[] { ("wreck", 34), ("seam", 30), ("pod", 14), ("beacon", 22) } : y.Character is Settled.Core or Settled.Farming or Settled.Industrial ? new[] { ("beacon", 36), ("pod", 34), ("wreck", 18), ("seam", 12) } : new[] { ("beacon", 30), ("pod", 25), ("seam", 25), ("wreck", 20) };
        int roll = (int)r.Int(0, w.Sum(x => x.Item2) - 1); foreach (var (k, n) in w) { if (roll < n) return k; roll -= n; } return "wreck";
    }
    /// <summary>The sensor line and the small notice for a find: what, how far, which way.</summary>
    void Report(Ship s, Find f)
    {
        if (!SiteNow.TryGetValue(f.Id, out var at)) return; double d = (at.pos - s.Pos).Length; Say(s, $"Sensors: {f.Site.Type.ToLower()}, {Km(d)} off. {f.Site.Name}");
        foreach (var p in People) if (p.Frame == s.Id || p.Id == s.Owner) Event("signal", p.Id, 0, f.Site.Name);
    }
    static string Km(double m) => m >= 1e9 ? $"{m / 1e9:0.0} million km" : m >= 1e6 ? $"{m / 1000:#,0} km" : $"{m / 1000:0.0} km";

    /// <summary>Somewhere a short supercruise hop from a ship, clear of every world's well, on an orbit round the star close to hers so it keeps its distance while it lasts: its position, and the orbit's inclination, node, mean anomaly at time zero and radius.</summary>
    (D3 at, double incl, double lan, double m0, double sma)? Near(D3 from, D3 vel, double far, ref Rng r)
    {
        var sun = Sys.Bodies[0]; if (from.Length < 1) return null; var n0 = from.Cross(vel); n0 = n0.Length > 1e-6 * from.Length ? n0.Norm() : D3.Up;   /* standing still against the star: any plane will do */ var radial = from.Norm();
        for (int k = 0; k < 16; k++)
        {
            var u = new D3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)); if (u.Length < 0.2) continue; u = (u.Norm() - radial * u.Norm().Dot(radial) * 0.85).Norm();   /* mostly round the star, not in towards it */
            var at = from + u * r.Range(FindNear, far); bool clear = true;
            for (int i = 1; i < Sys.Bodies.Count && clear; i++) { var b = Sys.Bodies[i]; double d = (BodyNow[i] - at).Length; if (d < b.R + ScFloorOf(i) * 4 || b.Mu / (d * d) > JumpDrive.Well * 0.5) clear = false; }
            foreach (var x in Sys.Sites) if (clear && SiteNow.TryGetValue(x.Id, out var sp) && (sp.pos - at).Length < 2e6) clear = false;
            if (!clear) continue;
            var n = (n0 - at.Norm() * n0.Dot(at.Norm())).Norm(); double incl = Math.Acos(Math.Clamp(n.Y, -1, 1)), si = Math.Sin(incl), lan = si < 1e-9 ? 0 : Math.Atan2(n.X / si, n.Z / si); double cl = Math.Cos(lan), sl = Math.Sin(lan), ci = Math.Cos(incl);
            var e1 = new D3(cl, 0, -sl); var e2 = new D3(-ci * sl, si, -ci * cl); double R = at.Length, M = Math.Atan2(at.Dot(e2), at.Dot(e1)), mean = Math.Sqrt(sun.Mu / (R * R * R));
            double m0 = (M - mean * Now) % Math.Tau; if (m0 < 0) m0 += Math.Tau; return (at, incl, lan, m0, R);
        }
        return null;
    }

    /// <summary>Makes a find of a kind near a ship in the current system, puts it on the chart of everybody there and reports it to her. Null if nowhere near was clear.</summary>
    public Find? Spawn(Ship s, string kind, ref Rng r)
    {
        if (Near(s.Pos - BodyNow[0], s.Vel - Sys.BodyVel(0, Now), FindReach(s), ref r) is not { } o) return null;
        var f = new Find { Id = Sys.Ref($"fx{_nextFind++}"), Kind = kind, Sys = Sys.Id, Born = Now, Ends = Now + r.Range(FindLife0, FindLife1) };
        f.Site = new SiteDef { Id = f.Id, Body = 0, Sma = o.sma, Incl = o.incl, Lan = o.lan, M0 = o.m0, Seed = r.Next() }; Dress(f, ref r); Finds.Add(f); Plant(_here, f); Stock(f, ref r); return f;
    }
    /// <summary>Puts a find's site into its system's list and its clock, as a renewed site is.</summary>
    void Plant(SysState x, Find f)
    {
        if (x.Forgotten) return; if (!x.Sys.Sites.Any(y => y.Id == f.Id)) x.Sys.Sites.Add(f.Site); x.Targets = null;
        var was = _here; _here = x; try { double t = Math.Abs(x.BodyAt - (Now + Dt)) < 1e-6 ? Now + Dt : Now; SiteNow[f.Id] = SiteAt(f.Site, t); if (SiteNext != SiteNow) SiteNext[f.Id] = SiteAt(f.Site, t + Dt); }   /* at the end of a tick everything is a tick on already; between ticks the two tables are one, and the next tick works out where it goes */ finally { _here = was; } if (f.Site.Def == "wreck" && WreckAt(f.Id) == null) Wrecks.Add(NewWreck(f.Site));
    }
    /// <summary>On rebuilding a system's sites: its finds go back in.</summary>
    void Replant() { foreach (var f in Finds) if (f.Sys == SysHere && !Sys.Sites.Any(y => y.Id == f.Id)) Sys.Sites.Add(f.Site); }

    /// <summary>Takes a find away with everything that was left at it: its wreck, drops, ore dug, the ship in distress, and anybody's course to it.</summary>
    internal void Lose(Find f)
    {
        Finds.Remove(f); if (Systems.TryGetValue(f.Sys, out var x) && !x.Forgotten) { x.Sys.Sites.RemoveAll(y => y.Id == f.Id); x.Targets = null; }
        SiteNow.Remove(f.Id); SiteNext.Remove(f.Id); Wrecks.RemoveAll(w => w.Id == f.Id); Fields.Remove(f.Id); if (Drops.RemoveAll(d => d.Frame == f.Id) > 0) _nDrops = -1;
        if (Mined.Keys.Any(k => k.StartsWith(f.Id + "ore"))) { var keep = Mined.Where(k => !k.Key.StartsWith(f.Id + "ore")).ToList(); Mined.Clear(); foreach (var (k, v) in keep) Mined[k] = v; }   /* a fresh table: one with holes would lay new entries down in another order than a loaded one */
        if (Charted.Contains(f.Id)) { var keep = Charted.Where(k => k != f.Id).ToList(); Charted.Clear(); foreach (var k in keep) Charted.Add(k); }
        if (f.Ship != "") Ships.RemoveAll(s => s.Id == f.Ship);
        foreach (var s in Ships) { if (s.Target == f.Id) { s.Target = ""; if (s.Autopilot is 1 or 2 or 3) { s.Autopilot = 0; s.Throttle = 0; } } if (s.Queued == f.Id) s.Queued = ""; }
    }

    /// <summary>Once a second: finds whose time is up are gone (not while anybody is in one or a machine stands on it); a ship helped leaves; distress calls reach ships coming near; data caches are read; marked cargo taken up is noted.</summary>
    void Finding()
    {
        Operators(); if (_arrived.Count > 0) { var was0 = SysHere; foreach (var s in _arrived) if (!s.Destroyed) { Enter(s.SysId); Sensed(s); } _arrived.Clear(); Enter(was0); }
        if (Mirror || _scan % 60 != 41) return; var was = SysHere;
        foreach (var f in Finds.ToList())
        {
            if (f.Gone > 0 && Now >= f.Gone && f.Ship != "" && !People.Any(p => p.Frame == f.Ship)) { Ships.RemoveAll(s => s.Id == f.Ship); f.Ship = ""; }
            bool held = People.Any(p => p.Frame == f.Id || f.Ship != "" && p.Frame == f.Ship) || RigsAt(f.Id).Count > 0, spent = f.Kind == "pod" && Lying(f.Id).Count == 0 || f.Kind == "beacon" && f.Done && f.Ship == "";
            if ((Now >= f.Ends || spent) && !held) { Lose(f); continue; }
            if (!Ticking(f.Sys) || !SiteNow.TryGetValue(f.Id, out var at)) continue; Enter(f.Sys);
            if (f.Kind == "beacon" && !f.Done) Calls(f, at.pos); if (f.Kind == "cache") ReadCache(f, at.pos);
        }
        foreach (var p in People) if (p.Load is { Mark.Length: > 0 } d) Claimed(p, d);
        Enter(was);
    }
}
