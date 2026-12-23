using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

public partial class Player
{
    /// <summary>Sitting at the sensor station of the ship they are in: its operator. Not saved; others see it as a flag on how they sit.</summary>
    [JsonIgnore] public bool AtSensors;
}
public partial class Ship
{
    /// <summary>The world the sensor station is taking a detail scan of (its body index, -1 for none), and how many seconds it has worked at it.</summary>
    [JsonIgnore, Net] public int ScanBody = -1; [JsonIgnore, Net] public double ScanT;
}
public partial class Survey { /* worlds the sensor station took a detail scan of */ public List<int> Detail = new(); }
public partial class Discovery { /* worlds whose detail scans the guild has bought */ public List<int> Detail = new(); }
public partial class SaveData { public Dictionary<string, double>? FindLook; }

/// <summary>The sensor station's verbs: "leave" gets up from it; "accept" takes a contract by radio from a station in this system (<see cref="Contract.Id"/> in Id).</summary>
public record CSensor(string What, string Id = "") : Cmd;

/// <summary>How the ship's sensors are worked now: dark (no power), bare (no ship computer to run them), a passive scan by the ship computer, an active scan by hand from the station with the ship stopped, or an active scan by an operator while somebody else is aboard to fly.</summary>
public enum ScanMode { Dark, Bare, Passive, Hand, Crew }

/// <summary>A thing the sensors see near: its id, name, what it is (ship, wanted, hostile, police, distress, find, station, wreck, field), how far, and how fast it closes (negative: opening).</summary>
public record Contact(string Id, string Name, string Kind, double Dist, double Closing);

/// <summary>The sensor station, a seat and console on the flight deck of every hull (the guns will be worked from it too, with combat). An operator scanning makes the ship find more at each stop, from further off; in a system nobody has charted she scans worlds from further away, takes detail scans the guild pays for, and reads lost probes' caches from afar.
/// Crew makes it better but is never needed: alone, the pilot can sit there with the ship stopped and scan by hand, a little worse; with nobody there the ship computer runs a passive scan, worse again. Nothing is rolled twice: a later, better look at a star only reconsiders the roll made on arriving there.</summary>
public partial class World
{
    // ---- tuning (first guesses for the balance pass)
    /// <summary>What the sensors find against a bare set: a passive scan by the ship computer, an active one by hand, an active one by an operator with somebody else aboard.</summary>
    public const double PassiveGain = 1.15, HandGain = 1.3, CrewGain = 1.5;
    /// <summary>How much further an active scan reaches a world, by hand and by an operator.</summary>
    public const double HandReach = 1.8, OperatorReach = 2.5;
    /// <summary>Seconds an operator takes over a detail scan of a world; by hand it takes half again as long.</summary>
    public const double DetailTime = 60;
    /// <summary>What the guild pays for each world's detail scan, before distance.</summary>
    public const int DetailPay = 160;
    /// <summary>Under this speed against what she is near, m/s, a ship is stopped, for a scan by hand.</summary>
    public const double StopSpeed = 30;
    /// <summary>How far an active scan picks out a lost probe's data cache, m.</summary>
    public const double CacheFar = 120000;
    /// <summary>How far the sensors show ships, m, before gain; places (stations, wrecks, rock fields) show this many times further.</summary>
    public const double ShipRange = 5e7, PlaceTimes = 60;

    /// <summary>For each star rolled for in the last <see cref="Quiet"/>, the best chance its roll has been looked at with: 2 once it found something. A better look later reconsiders the same roll, never a new one.</summary>
    public Dictionary<string, double> FindLook = new();

    /// <summary>Whoever sits at a ship's sensor station.</summary>
    public Player? OperatorOf(Ship s) { foreach (var p in People) if (p.AtSensors && !p.Dead && RoomOf(p).ship == s) return p; return null; }
    /// <summary>Not under way: docked, set down, or drifting slowly with the drives quiet and no autopilot.</summary>
    public static bool Stopped(Ship s) => s.Dock != DockState.Free || s.Landed || s.Super == Sc.Off && s.Jumping == 0 && s.Autopilot == 0 && (s.Vel - s.RefVel).Length < StopSpeed;
    /// <summary>How the ship's sensors are being worked now.</summary>
    public ScanMode ScanOf(Ship s)
    {
        if (!s.D("sensors").Powered) return ScanMode.Dark;
        if (OperatorOf(s) is { } op) { foreach (var q in People) if (q != op && !q.Dead && !q.Asleep && RoomOf(q).ship == s) return ScanMode.Crew; if (Stopped(s)) return ScanMode.Hand; }
        return s.D("computer").Powered ? ScanMode.Passive : ScanMode.Bare;
    }
    /// <summary>An active scan: somebody at the station, working it.</summary>
    public static bool Active(ScanMode m) => m >= ScanMode.Hand;
    /// <summary>How much more the ship's sensors find than a bare set, by how they are worked.</summary>
    public double SensorGain(Ship s) => Gain(ScanOf(s)) * SensorBoost;
    public static double Gain(ScanMode m) => m switch { ScanMode.Crew => CrewGain, ScanMode.Hand => HandGain, ScanMode.Passive => PassiveGain, _ => 1 };
    /// <summary>How much further than a bare set the ship scans worlds in an uncharted system: only an active scan reaches further.</summary>
    public double WorldReach(Ship s) => ScanOf(s) switch { ScanMode.Crew => OperatorReach, ScanMode.Hand => HandReach, _ => 1 };
    /// <summary>How far off something found can lie: further with an active scan.</summary>
    double FindReach(Ship s) { var m = ScanOf(s); return Active(m) ? FindFar * Gain(m) : FindFar; }
    /// <summary>The roll for a star at the moment it was made: the same dice whenever it is looked at again.</summary>
    Rng RollAt(string star, double at) => new(Rng.Hash(Rng.Hash(Seed, "finds" + star), (ulong)Math.Round(at * 60)));

    /// <summary>What the sensors see near the ship: ships within their range, everything found in the system, and the stations, wrecks and rock fields within many times that; nearest first.</summary>
    public List<Contact> Contacts(Ship s, int most = 24)
    {
        var l = new List<Contact>(); double g = SensorGain(s), r = ShipRange * g;
        foreach (var q in Ships)
        {
            if (q == s || q.Destroyed || q.SysId != s.SysId || q.Dock is DockState.Docked or DockState.Stored or DockState.Raising or DockState.Lowering) continue; var d = q.Pos - s.Pos; double n = d.Length; if (n > r) continue;
            var k = Distressed(q) ? "distress" : KindOf(q, s); if (k == "ship" && q.Ai == null && q.Role == "" && Priced(q.Owner)) k = "wanted";   /* a price on her owner: sim/Bounties.cs */
            l.Add(new(q.Id, q.Name, k, n, n < 1e-6 ? 0 : d.Norm().Dot(s.Vel - q.Vel)));
        }
        if (s.SysId == SysHere) foreach (var x in Sys.Sites)
        {
            if (x.Ground != "" || x.Def is not ("station" or "wreck" or "field" or "beacon" or "pod" or "cache") || !SiteNow.TryGetValue(x.Id, out var at)) continue; bool find = IsFind(x.Id); var d = at.pos - s.Pos; double n = d.Length; if (!find && n > r * PlaceTimes) continue;
            if (x.Def == "beacon" && FindAt(x.Id) is { Ship: not "" } f && l.Any(c => c.Id == f.Ship)) continue;   /* the ship herself is on the list */
            l.Add(new(x.Id, x.Name, find ? "find" : x.Def, n, n < 1e-6 ? 0 : d.Norm().Dot(s.Vel - at.vel)));
        }
        return l.OrderBy(c => c.Dist).Take(most).ToList();
    }

    /// <summary>What a ship reads as to another's sensors: hostile (a pirate or scavenger, or anybody fighting her), police (a patrol or a navy ship that is not), or just a ship.</summary>
    public static string KindOf(Ship q, Ship to) => q.Role is "pirate" or "scav" || q.Foe == to.Id && q.Stance == Stances.Hostile ? "hostile" : q.Role is "police" or "navy" ? "police" : "ship";
    /// <summary>Where the operator sits: on a stool before the station, facing it. Null on a hull without one.</summary>
    public static (D3 at, Quat rot)? SensorSeat(Ship s) => SensorSeat(s.Def);
    public static (D3 at, Quat rot)? SensorSeat(StructureDef d)
    {
        if (d.Fixtures.FirstOrDefault(f => f.Kind == Fx.Sensors) is not { } fx) return null; var b = fx.Box; var n = fx.Face; var c = (b.Min + b.Max) * 0.5; double ext = Math.Abs(n.X) * (b.Max.X - b.Min.X) / 2 + Math.Abs(n.Z) * (b.Max.Z - b.Min.Z) / 2;
        return (new D3(c.X, b.Min.Y, c.Z) + n * (ext + StoolOut + 0.04), Quat.Look(-n, D3.Up));
    }
    /// <summary>What looking at the station says.</summary>
    Aim SensorAim(Player p, string key, Ship? s, string name)
    {
        if (s == null) return new(key, name, ""); if (!s.D("sensors").Powered) return new(key, name, "", 0, "no power");
        if (OperatorOf(s) is { } o && o != p) return new(key, name, "", 0, $"{o.Name} has the sensors"); return new(key, name, "sit at the sensors");
    }
    /// <summary>Sits down at the station and opens its screen, for the owner and their crew.</summary>
    void ManSensors(Player p, Ship? s)
    {
        if (s == null || p.Seated || p.Load != null) return; if (!May(p, s.Owner)) { Tell(p, $"{s.Name}: not your ship"); return; } if (OperatorOf(s) is { } o && o != p) { Tell(p, $"{o.Name} has the sensors"); return; }
        if (SensorSeat(s) is not { } seat) return; p.AtSensors = true; p.Walking = true; p.Crouched = false; PutAboard(p, s, seat.at, seat.rot); p.Vel = D3.Zero; p.Pitch = -0.2; Event("ui", p.Id, 0, "sensors");
    }
    /// <summary>Gets up from the station.</summary>
    void Unman(Player p) { if (!p.AtSensors) return; p.AtSensors = false; p.Vel = D3.Zero; }
    /// <summary>The sensor station's commands.</summary>
    void SensorCmd(Player p, CSensor c)
    {
        switch (c.What) { case "leave": Unman(p); break; case "accept": RadioAccept(p, c.Id); break; }
    }

    /// <summary>Once a tick: an operator who is no longer at the station (gone off the ship, into the pilot seat, asleep, dead or carried off) is not its operator.</summary>
    void Operators()
    {
        foreach (var p in People)
        {
            if (!p.AtSensors) continue; var s = RoomOf(p).ship; bool at = s != null && !p.Dead && !p.Seated && !p.Asleep && p.Rides == "" && SensorSeat(s) is { } seat && ((p.Frame == s.Id ? p.Pos : s.Dock == DockState.Docked && p.Frame == s.DockedAt ? BayOf(s).In(p.Pos) : seat.at + new D3(9, 9, 9)) - seat.at).Length < 0.9;
            if (!at) Unman(p);
        }
    }
    /// <summary>Once a second in each running system, for ships whose station is worked: a better look at the star's roll, a detail scan of the nearest world scanned, and with nothing to scan the work is put down.</summary>
    void Sensing()
    {
        if (Mirror || _scan % 60 != 13 || !People.Any(p => p.AtSensors)) return;
        foreach (var s in Ships.ToList())   /* a look again can bring a ship in distress into the list */
        {
            if (s.SysId != Sys.Id || s.Destroyed || s.Jumping == 2 || Distressed(s)) continue; var m = ScanOf(s); if (!Active(m)) { s.ScanBody = -1; s.ScanT = 0; continue; }
            LookAgain(s); Detail(s, m);
        }
    }
    /// <summary>The roll made when somebody came out of a jump here, looked at again with this ship's better sensors: if it would have found something with this chance, it does now. Only once a roll, and only up to the best chance there is, so nothing is farmed.</summary>
    void LookAgain(Ship s)
    {
        var star = s.SysId; if (!FindRolled.TryGetValue(star, out var at) || !FindLook.TryGetValue(star, out var was) || Now - at >= Quiet) return; double c = FindChance(s); if (c <= was + 1e-9) return; FindLook[star] = c;
        var r = RollAt(star, at); if (r.Unit() >= c) return; FindLook[star] = 2; if (Spawn(s, KindFor(Sys, s, ref r), ref r) is { } f) Report(s, f);
    }
    /// <summary>A detail scan of the nearest world scanned in this survey within the station's reach: a minute's work for an operator, half again by hand, then the world's details go to the guild with the survey.</summary>
    void Detail(Ship s, ScanMode m)
    {
        if (Who(s.Owner) is not { } p || ChartedStar(Sys.Id) && !Surveying(p, Sys.Id) || p.Surveys.FirstOrDefault(x => x.Star == Sys.Id) is not { } v) { s.ScanBody = -1; s.ScanT = 0; return; }
        double reach = WorldReach(s); int best = -1; double bd = 0;
        foreach (var i in v.Seen) { if (v.Detail.Contains(i) || i <= 0 || i >= Sys.Bodies.Count || i >= BodyNow.Length) continue; double d = (BodyNow[i] - s.Pos).Length; if (d < Math.Max(ScanLeast, Sys.Bodies[i].R * ScanRadii) * reach && (best < 0 || d < bd)) { best = i; bd = d; } }
        if (best != s.ScanBody) { s.ScanBody = best; s.ScanT = 0; } if (best < 0) return;
        s.ScanT += 1; if (s.ScanT < DetailTime * (m == ScanMode.Crew ? 1 : 1.5)) return; v.Detail.Add(best); s.ScanBody = -1; s.ScanT = 0; var name = Sys.Bodies[best].Name;
        Say(s, $"Sensors: detail scan of {name} done. It goes to the guild with the survey"); foreach (var q in People) if (q.Id == p.Id || RoomOf(q).ship == s) Event("discover", q.Id, 6, name);
    }
}
