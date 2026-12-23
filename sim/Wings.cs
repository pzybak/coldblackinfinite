using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

public partial class Ship
{
    /// <summary>A computer-flown fighting ship: the wing she flies with (<see cref="Wing.Id"/>), her role (scav, pirate, police, navy), the power her transponder reads ("" when it is off), the ship she is after,
    /// and how she stands to it (<see cref="Stances"/>). All "" and 0 on players' ships.</summary>
    public string Wing = "", Role = "", Flag = "", Foe = ""; public int Stance;
    /// <summary>On the lead ship of a wing whose hail is open: what it asks, in credits (0 for an order to stop and be searched), whether it takes credits as well as cargo, and when it runs out.</summary>
    public int Demand; public bool TakesCredits; public double Due;
    /// <summary>The computer pilot's state. Null on every ship a person flies.</summary>
    [NoNet] public Brain? Ai;
}

/// <summary>How a computer-flown ship stands to the ship she is after: nothing yet, a hail open (pay, or stop), attacking, running, or leaving.</summary>
public static class Stances { public const int None = 0, Hailing = 1, Hostile = 2, Running = 3, Leaving = 4; }

/// <summary>A crew of computer-flown ships met together: a pair of scavengers, a pirate crew, a police patrol, a navy flight. It has one mark (the ship it came for) and goes through stages:
/// closing (<see cref="Stalk"/>), a hail with a demand or an order (<see cref="Hailing"/>), a fight, a chase to where the mark drops out of supercruise, picking up what was paid, and leaving.
/// Its ships are ordinary ships in <see cref="World.Ships"/> flown by <see cref="World.Dogfight"/>; those away in supercruise on a chase wait in <see cref="Away"/>.</summary>
public partial class Wing
{
    public const int Stalk = 0, Hailing = 1, Fight = 2, Chase = 3, Leave = 4, Scoop = 5;
    /// <summary>Its id ("wN"), what it is (scav, pirate, police, navy), whose it is (police and navies), the system, the ship it came for, its name on the radio, why the police stopped her, the pod of what was paid, and for police called to a fight, the wing they came for.</summary>
    public string Id = "", Kind = "", Faction = "", Sys = "", Mark = "", Name = "", Why = "", Pod = "", Against = "";
    public int Stage, Demand, Follows, Lost, Size;
    /// <summary>Whether its demand takes credits as well as cargo; whether it has called the police (or, police, for help); whether the mark has been fined for running from it.</summary>
    public bool Credits, Called, Backup, Fined;
    /// <summary>She was already charging her supercruise drive when they hailed, so she gets a moment to answer before it counts as running.</summary>
    public bool Charging;
    /// <summary>Seconds in this stage, when the hail runs out (or a chase comes out of supercruise), seconds the mark has held still for the police, and when it was met.</summary>
    public double T, Due, Held, Born;
    public List<string> Ships = new(); public List<Ship> Away = new(); public Rng R;
    [JsonIgnore] public bool Open => Stage == Hailing;
    [JsonIgnore] public bool Law => Kind is "police" or "navy";
}
/// <summary>Where computer pirates have been seen, by star: the last time, and how many wings, for the chart.</summary>
public partial class Sighting { public double At; public int Seen; public string Kind = ""; }
public partial class SaveData { public List<Wing>? Wings; public int NextWing = 1; public Dictionary<string, Sighting>? Piracy; public Dictionary<string, double>? TrapRolled, Let; }
/// <summary>Answering a hail from the pilot seat or the sensor station: pay (credits), dump (cargo out of the hatch to the value), submit (stop for the police, or surrender to a navy), refuse. Id the wing, "" for the first open one.
/// A player's own hail (sim/Holdups.cs): demand (Id the ship hailed, N the credits asked), let (call it off).</summary>
public record CHail(string What, string Id = "", int N = 0) : Cmd;

/// <summary>Computer ships that fight, in tiers by who they are: scavengers (old, weak, after cargo, quick to run), pirate crews (two or three ships that hail first with a demand and fight if refused),
/// police (stop, search, fine, seize; fight those who run or shoot) and navies (only for the gravest crimes; very dangerous). Supercruise is never broken by anybody: it is the way out, and only a chase to where the ship drops out follows it.</summary>
public partial class World
{
    public List<Wing> Wings = new(); int _nextWing = 1;
    /// <summary>Where pirates and scavengers have been met, by star; a report is dropped after <see cref="PirateFor"/>.</summary>
    public Dictionary<string, Sighting> Piracy = new();
    /// <summary>How long a report of pirates stays on the chart, game seconds.</summary>
    public const double PirateFor = 3 * 86400;
    /// <summary>Who the police of a faction have just searched or let go, by player id and faction: no patrol stops them again before this time.</summary>
    public Dictionary<string, double> Let = new();

    // ---- tuning (first guesses for the balance pass)
    /// <summary>How long a hail gives before the guns come out, s: a pirate's demand, a scavenger's, the police's order to stop.</summary>
    public const double PirateWait = 30, ScavWait = 12, PoliceWait = 25;
    /// <summary>Seconds after a hail before a supercruise charge counts as running: a pilot already charging when they speak has that long to answer or stop it.</summary>
    public const double HailGrace = 3;
    /// <summary>How near the lead ship comes before hailing, m, and how long she tries to get there before hailing from where she is.</summary>
    public const double HailAt = 2600, HailTry = 40;
    /// <summary>How long the police want a ship held still before they are satisfied, s, and how slow counts as still against them, m/s.</summary>
    public const double HoldFor = 5, StillAt = 30;
    /// <summary>What a pirate crew asks: this share of what the hold is worth, at least <see cref="DemandLeast"/>; with an empty hold, this share of the pilot's credits, within these bounds.</summary>
    public const double PirateShare = 0.3, ScavShare = 0.2, CreditShare = 0.15; public const int DemandLeast = 600, CreditLeast = 500, CreditMost = 4000;
    /// <summary>Paying once the shooting has started costs this much more.</summary>
    public const double Surrender = 1.5;
    /// <summary>Bounties a lawful power pays for a pirate or scavenger destroyed in its space, and the standing it gives.</summary>
    public const int PirateBounty = 1500, ScavBounty = 400; public const double BountyRep = 2;
    /// <summary>Running from the police or refusing to stop, and firing on them: fines and standing, before the faction's multiplier.</summary>
    public const int ResistFine = 1000, PoliceFireFine = 2500, PoliceKillFine = 15000; public const double ResistRep = -10, PoliceFireRep = -25, PoliceKillRep = -60;
    /// <summary>How long a patrol leaves alone somebody it has searched, s.</summary>
    public const double LetFor = 1800;
    /// <summary>How long a wing waits on a chase for the mark to drop out, s, and how far from her it comes out, m.</summary>
    public const double ChaseWait = 180, ChaseNear = 3500, ChaseFar = 6000;

    public Wing? WingOf(Ship s) { if (s.Wing == "") return null; foreach (var g in Wings) if (g.Id == s.Wing) return g; return null; }
    Wing? WingById(string id) { foreach (var g in Wings) if (g.Id == id) return g; return null; }
    /// <summary>The wings after a ship, with a hail open to her first.</summary>
    public IEnumerable<Wing> WingsOn(Ship s) => Wings.Where(g => g.Mark == s.Id).OrderByDescending(g => g.Open);
    /// <summary>The wing's ships still here and not destroyed, lead first.</summary>
    List<Ship> Flying(Wing g) { var l = new List<Ship>(); foreach (var id in g.Ships) if (Ship_(id) is { Destroyed: false } x) l.Add(x); return l; }
    /// <summary>What the radio names the speaker: the lead ship, and the power her transponder reads.</summary>
    string Voice(Wing g) { var lead = Flying(g).FirstOrDefault()?.Name ?? g.Name; return g.Kind switch { "player" => $"{lead}, transponder reads {g.Name}", "police" => $"{lead}, {g.Faction} patrol", "navy" => $"{lead}, {g.Faction} navy", _ => $"{lead}, no transponder" }; }
    /// <summary>A line on the radio from a wing to everybody aboard its mark, and the mark's owner, and into her log.</summary>
    void Call(Wing g, string text)
    {
        if (Mirror || Ship_(g.Mark) is not { } m) return; m.Note(Now, $"{Voice(g)}: {text}");
        foreach (var p in People) if ((p.Frame == m.Id || p.Id == m.Owner) && !p.Dead) Event("radio", p.Id, 0, $"{Voice(g)}\n{text}");
    }
    /// <summary>What a hold is worth to a pirate, cr: everything that is not a client's under seal.</summary>
    static int HoldWorth(Ship s) { int v = 0; foreach (var (g, n) in s.Cargo) v += Math.Max(0, n - s.Sealed.GetValueOrDefault(g)) * Items.Get(g).Price; return v; }
    static string Cr(int n) => $"{n:#,0}";

    // ================================================================== making a wing
    /// <summary>The ships of a wing by kind: hull, guns on each hardpoint, shield, hull left, skill (aim, handling, how soon she breaks off a run) and the hull she runs at.</summary>
    static (string hull, string[] guns, string shield, double hull0, double skill, double nerve) Loadout(string kind, int i, ref Rng r)
    {
        switch (kind)
        {
            case "scav": { bool m = r.Chance(50); double h = r.Range(55, 80); return (m ? "merlin" : "kestrel", m ? new[] { "autocannon", r.Chance(40) ? "autocannon" : "" } : new[] { "autocannon", "", "" }, r.Chance(30) ? "shield" : "", h, r.Range(0.2, 0.35), Math.Max(30, h - r.Range(12, 20))); }
            case "pirate": return i == 0 ? ("kestrel", new[] { "autocannon", "autocannon", "turret" }, "shield", 100, r.Range(0.55, 0.7), r.Range(30, 38)) : ("merlin", new[] { "autocannon", r.Chance(50) ? "rocketpod" : "pulselaser" }, "shield", r.Range(88, 100), r.Range(0.4, 0.55), r.Range(36, 45));
            case "police": return ("kestrel", new[] { "autocannon", "autocannon", "turret" }, "shield", 100, r.Range(0.6, 0.75), r.Range(22, 28));
            default: return ("pelican", new[] { "pulselaser", "pulselaser", "turret", "turret" }, "shield2", 100, r.Range(0.85, 0.95), r.Range(10, 14));
        }
    }
    static readonly string[] ScavNames = { "Patchwork", "Last Chance", "Lean Times", "Rust Bucket", "Hungry Mile", "Odd Jobs", "Stray Dog", "Bent Nail", "Leftovers", "Second Helping", "Short Straw", "Make Do" };
    static readonly string[] PirateNames = { "Black Tally", "Red Ledger", "Quiet Knife", "Cold Comfort", "Hangman's Due", "Long Shadow", "Gallows Bird", "Iron Toll", "Grey Widow", "Bad Penny", "Sharp Practice", "Night Heron", "Dead Reckoning", "Fair Warning" };
    static readonly string[] CrewNames = { "Kell's crew", "the Tally Men", "Vesk's Knives", "the Ledger", "Orrin's lot", "the Night Herons", "the Toll Gang", "Marrow's crew" };
    static readonly string[] Pirated = { "electronics", "machine", "spirits", "stim", "medkit", "parts", "iridium", "relics", "helium3", "vintage" };
    /// <summary>Calls up a wing of a kind for a mark in the current system: its ships so far off her in a spread round the direction given (her nose when none), moving with her, facing her, guns and shield fitted, ammunition and loot in the hold.
    /// Police and navies fly under a faction's flag; with none given, the law that holds over the mark's ship.</summary>
    public Wing? Muster(string kind, Ship mark, double dist, string faction = "", D3? from = null, int size = 0)
    {
        if (Mirror || kind is not ("scav" or "pirate" or "police" or "navy")) return null;
        if (kind is "police" or "navy" && faction == "") { faction = SpaceLaw(mark).faction; if (faction == "") faction = Civ.All.FirstOrDefault(f => f.Lawful)?.Name ?? ""; } if (kind is "police" or "navy" && !Civ.Of(faction).Lawful) return null;
        var g = new Wing { Id = $"w{_nextWing++}", Kind = kind, Faction = kind is "police" or "navy" ? faction : "", Sys = mark.SysId, Mark = mark.Id, Born = Now, R = new Rng(Rng.Hash(Rng.Hash(Seed, $"wing{_nextWing}"), (ulong)Math.Round(Now * 60))) };
        var r = g.R; int n = size > 0 ? size : kind switch { "scav" => r.Chance(25) ? 2 : 1, "pirate" => r.Chance(40) ? 3 : 2, "police" => r.Chance(50) ? 2 : 1, _ => r.Chance(50) ? 3 : 2 }; g.Size = n;
        g.Name = kind switch { "pirate" => CrewNames[r.Int(0, CrewNames.Length - 1)], "scav" => "scavengers", "police" => $"{Civ.Of(faction).Short} patrol", _ => $"{Civ.Of(faction).Short} navy" };
        g.Follows = kind switch { "pirate" => r.Chance(50) ? 1 : 0, "police" => 2, "navy" => 2, _ => 0 };
        var axis = (from ?? mark.Rot * D3.Forward).Norm(); var a = axis.Perp().Norm(); var b = axis.Cross(a); string word = faction.Split(' ')[0]; var used = new HashSet<string>();
        for (int i = 0; i < n; i++)
        {
            var (hull, guns, shield, h0, skill, nerve) = Loadout(kind, i, ref r); string name;
            do name = kind switch { "scav" => ScavNames[r.Int(0, ScavNames.Length - 1)], "pirate" => PirateNames[r.Int(0, PirateNames.Length - 1)], "police" => $"{word} Patrol {r.Int(2, 39)}", _ => $"{word} Lancer {r.Int(2, 19)}" }; while (!used.Add(name));
            var s = Ship.New($"ship{_nextShip++}", name, hull); foreach (var x in s.Faults.ToList()) s.Repair(x); foreach (var bk in s.Breakers) { bk.Closed = true; bk.Bypass = true; }
            s.Owner = Npc + kind; s.Wing = g.Id; s.Role = kind; s.Flag = g.Faction; s.Foe = mark.Id; s.SysId = mark.SysId; s.Hull = h0; s.Fuel = s.FuelMax; s.Rearm(); for (int k = 0; k < s.Guns.Length && k < guns.Length; k++) s.Guns[k] = Weaponry.Fits(Weaponry.Weapon(guns[k]) ?? Weaponry.Weapons[0], s.Mounts[k]) ? guns[k] : "";
            s.ShieldGen = shield; s.Shield = Weaponry.Shield(shield)?.Max ?? 0; s.Cargo["shells"] = 600; if (s.Guns.Contains("rocketpod")) s.Cargo["rockets"] = 8;
            if (kind is "pirate" or "scav") { int k = (int)r.Int(1, kind == "pirate" ? 3 : 2); for (int j = 0; j < k; j++) AddCargo(s, kind == "scav" ? r.Pick(new[] { "scrap", "steel", "wire", "parts" }) : Pirated[r.Int(0, Pirated.Length - 1)], (int)r.Int(2, kind == "scav" ? 8 : 6)); } else { AddCargo(s, "parts", 2); AddCargo(s, "medkit", 2); }
            s.Grid.Fix(s.Cargo, HoldSlots);
            double ang = (i - (n - 1) / 2.0) * 0.45 + r.Range(-0.15, 0.15), el = r.Range(-0.2, 0.2); var off = (axis * DMath.Cos(ang) + a * DMath.Sin(ang)) * DMath.Cos(el) + b * DMath.Sin(el);
            s.Pos = mark.Pos + off.Norm() * (dist + r.Range(-250, 250) + i * 180); s.Vel = mark.Vel; s.RefVel = mark.RefVel; s.Rot = Quat.Look((mark.Pos - s.Pos).Norm(), D3.Up); s.AngVel = D3.Zero; s.Assist = true;
            s.Ai = new Brain { Skill = skill, Nerve = nerve, Run = r.Range(7, 13), R = new Rng(r.Next()) }; Ships.Add(s); _grav.Remove(s.Id); g.Ships.Add(s.Id);
        }
        g.R = r; Wings.Add(g); if (kind is "pirate" or "scav") Seen(mark.SysId, kind);
        return g;
    }
    /// <summary>Notes a pirate or scavenger wing met at a star, for the chart.</summary>
    void Seen(string star, string kind, bool player = false) { var x = Piracy.TryGetValue(star, out var o) ? o : Piracy[star] = new Sighting(); x.At = Now; x.Seen++; if (player) x.Players++; if (x.Kind != "pirate") x.Kind = kind; }

    // ================================================================== a wing's turn, ten times a second
    /// <summary>Every wing in the current system, ten times a second: what stage it is at, what its ships do, what it says.</summary>
    void Musters()
    {
        if (Mirror) return; if (_drops.Count > 0) { foreach (var s in _drops.Where(x => x.SysId == SysHere).ToList()) { _drops.Remove(s); if (!s.Destroyed && s.Super == Sc.Off) Approach(s); } if (_drops.Count > 64) _drops.Clear(); } if (Wings.Count == 0) return;
        Arrivals(); foreach (var g in Wings.ToList()) if (g.Sys == SysHere && !Coming(g)) { g.T += 0.1; Step(g); }
        Wings.RemoveAll(g => g.Ships.Count == 0 && g.Away.Count == 0 && !Coming(g));
    }
    /// <summary>A patrol on its way to a fight, not here yet.</summary>
    static bool Coming(Wing g) => g.Against != "" && g.Stage == Wing.Chase && g.Due > 0;
    /// <summary>Takes a wing away with every ship of it; a player's demand only ends, her ship is hers.</summary>
    void Disband(Wing g) { if (g.Kind == "player") { EndHold(g); return; } foreach (var id in g.Ships) Ships.RemoveAll(s => s.Id == id && !s.Destroyed); g.Ships.Clear(); g.Away.Clear(); Wings.Remove(g); }
    /// <summary>Wings in a system nobody is in any more are gone with it, and a fighting ship whose wing is gone goes too.</summary>
    void Strays()
    {
        if (Mirror) return; foreach (var g in Wings.ToList()) if (!Ticking(g.Sys)) Disband(g); if (Piracy.Values.Any(x => Now - x.At > PirateFor)) Piracy = Piracy.Where(x => Now - x.Value.At <= PirateFor).ToDictionary(x => x.Key, x => x.Value);
        if (Ships.Any(s => s.Ai != null && WingOf(s) == null)) Ships.RemoveAll(s => s.Ai != null && WingOf(s) == null && !s.Destroyed);
    }
    void Stage(Wing g, int st) { g.Stage = st; g.T = 0; }
    void Step(Wing g)
    {
        if (g.Kind == "player") { Holdup(g); return; }   /* a player's demand: sim/Holdups.cs */
        var mine = Flying(g); var mark = Ship_(g.Mark); bool here = mark != null && !mark.Destroyed && mark.SysId == g.Sys && mark.Jumping < 2;
        // ships that have gone into supercruise: away on a chase, or gone
        foreach (var s in mine) if (s.Super == Sc.On && s.Ai is { Cruise: > 2 }) { Ships.Remove(s); if (g.Stage == Wing.Chase) { s.Ai.Cruise = 0; g.Away.Add(s); } else g.Ships.Remove(s.Id); }
        g.Ships.RemoveAll(id => Ship_(id) is not { } x || x.Destroyed && Now - x.Sunk > 4); mine = Flying(g);
        if (mine.Count == 0 && g.Away.Count == 0) { g.Ships.Clear(); return; }
        if (!here && g.Stage != Wing.Leave) { Off(g, mine); return; }
        var lead = mine.FirstOrDefault(); int alive = mine.Count;
        switch (g.Stage)
        {
            case Wing.Stalk:
                {
                    foreach (var s in mine) Order(s, Moves.Close, mark!.Id, Stances.None);
                    if (lead == null) break; double d = (lead.Pos - mark!.Pos).Length;
                    if (mark.Super != Sc.Off && g.Kind != "scav") { Hail(g, mine, mark); g.Charging = true; break; }   /* she is leaving: they speak at once, from wherever they are */
                    if (d < HailAt || g.T > HailTry) Hail(g, mine, mark);
                    break;
                }
            case Wing.Hailing:
                {
                    Hailers(g, mine, mark!);
                    if (mark!.Super != Sc.Off && (!g.Charging || g.T > HailGrace)) { if (g.Law) Fled(g, mark); Open(g, mine, g.Law ? "Failure to stop. Weapons free." : "Running? Wrong answer."); break; }
                    if (g.Law)
                    {
                        double rel = (mark.Vel - mark.RefVel).Length, d = lead == null ? 0 : (mark.Pos - lead.Pos).Length;
                        if (rel < StillAt && d < 8000) g.Held += 0.1; else g.Held = Math.Max(0, g.Held - 0.05);
                        if (g.Held >= HoldFor) { Searched(g, mark); Unhail(mine); Stage(g, Wing.Leave); break; }
                    }
                    if (Now >= g.Due) { if (g.Law) Fled(g, mark); Open(g, mine, g.Law ? "You were told to stop. Weapons free." : g.Kind == "scav" ? "Have it your way." : "Time's up."); }
                    break;
                }
            case Wing.Fight:
                {
                    if (g.Against != "") { Assist(g, mine); break; }
                    foreach (var s in mine) if (s.Ai!.Mode is not (Moves.Flee or Moves.Leave)) { if (Ship_(s.Foe) is not { } f || !Hittable(f) || f.SysId != s.SysId) s.Foe = mark!.Id; s.Stance = Stances.Hostile; if (s.Ai.Mode is Moves.Hold or Moves.Idle or Moves.Go) Order(s, Moves.Close, s.Foe, Stances.Hostile); }
                    if (mark!.Super == Sc.On) { if (g.Follows > 0) { Stage(g, Wing.Chase); foreach (var s in mine) Order(s, Moves.Leave, "", Stances.Running); } else { Call(g, g.Law ? "Lost her. Logging the transponder." : "Gone. Let her go."); Off(g, mine); } break; }
                    int running = mine.Count(s => s.Ai!.Mode == Moves.Flee); bool broken = g.Lost * 2 >= g.Size || running * 2 >= alive && alive > 0;
                    if (broken && !g.Law) { Call(g, g.Kind == "scav" ? "Not worth dying for. We're gone." : "We're hit bad. Pulling out!"); Off(g, mine, true); break; }
                    if (!g.Law && !g.Called && SpaceLaw(mark).faction is { Length: > 0 } law && Who(mark.Owner) != null) { g.Called = true; Police(g, mark, law); }
                    if (g.Law && !g.Backup && mine.Any(s => s.Hull < 60)) { g.Backup = true; Call(g, "Officer under fire. Requesting assistance."); g.Due = Now + g.R.Range(20, 35); }
                    if (g.Law && g.Backup && g.Due > 0 && Now >= g.Due && g.Size < 5) { g.Due = 0; if (Muster(g.Kind, mark, ChaseFar, g.Faction, (lead?.Pos ?? mark.Pos) - mark.Pos, 1) is { } bk) { foreach (var id in bk.Ships) { g.Ships.Add(id); Ship_(id)!.Wing = g.Id; } bk.Ships.Clear(); Wings.Remove(bk); g.Size++; } }
                    break;
                }
            case Wing.Chase:
                {
                    if (g.T > ChaseWait) { Off(g, mine); g.Away.Clear(); break; }
                    if (g.Due > 0 && Now >= g.Due && mark!.Super == Sc.Off) Emerge(g, mark);
                    break;
                }
            case Wing.Scoop:
                {
                    var pod = FindAt(g.Pod); var at = pod != null && SiteNow.TryGetValue(pod.Id, out var pp) ? pp.pos : (D3?)null;
                    foreach (var s in mine) { Order(s, at != null ? Moves.Go : Moves.Leave, "", Stances.Leaving); if (at != null) s.Ai!.Off = at.Value; }
                    if (pod == null || g.T > 14 || lead != null && at != null && (lead.Pos - at.Value).Length < 400) { if (pod != null && Lying(pod.Id) is { Count: > 0 } l) { foreach (var d in l.ToList()) Lift(d); } Off(g, mine); }
                    break;
                }
            case Wing.Leave: Off(g, mine); break;
        }
    }
    /// <summary>A ship's orders: how she flies, at whom, how she stands to her mark. A player's ship only carries how she stands.</summary>
    static void Order(Ship s, int mode, string foe, int stance)
    {
        if (s.Ai is not { } a) { if (foe != "") s.Foe = foe; s.Stance = stance; return; } if (a.Mode is Moves.Flee && mode != Moves.Leave) return; if (a.Mode != mode && !(mode == Moves.Close && a.Mode is Moves.Run or Moves.Extend or Moves.Evade)) { a.Mode = mode; a.T = 0; a.Off = D3.Zero; }
        if (foe != "") s.Foe = foe; s.Stance = stance;
    }
    /// <summary>The whole wing goes: into supercruise and away.</summary>
    void Off(Wing g, List<Ship> mine, bool run = false) { if (g.Kind == "player") { EndHold(g); return; } if (g.Stage != Wing.Leave) Stage(g, Wing.Leave); Unhail(mine); foreach (var s in mine) if (s.Ai!.Mode != Moves.Flee) Order(s, run ? Moves.Flee : Moves.Leave, "", run ? Stances.Running : Stances.Leaving); g.Away.Clear(); }
    static void Unhail(List<Ship> mine) { foreach (var s in mine) { s.Demand = 0; s.Due = 0; s.TakesCredits = false; } }
    /// <summary>The guns come out.</summary>
    void Open(Wing g, List<Ship> mine, string line) { if (g.Kind == "player") { if (mine.FirstOrDefault() is { } me) Turned(g, me, $"{Ship_(g.Mark)?.Name ?? "She"} refused your demand"); return; } Call(g, line); Unhail(mine); Stage(g, Wing.Fight); foreach (var s in mine) Order(s, Moves.Close, g.Mark, Stances.Hostile); }

    /// <summary>The hail: a demand (pirates: a share of the hold, or credits if it is empty; scavengers: cargo), an order to stop (police), an order to surrender (a navy). A crew that finds its mark too well guarded, or not worth the powder, goes instead.</summary>
    void Hail(Wing g, List<Ship> mine, Ship mark)
    {
        var owner = Who(mark.Owner); int worth = HoldWorth(mark); double guard = Guard(mark), strength = mine.Count * (g.Kind == "scav" ? 0.5 : 1);
        if (!g.Law && guard > (g.Kind == "scav" ? 1.5 : strength) + 0.01) { Call(g, g.Kind == "scav" ? "Too many guns on you. Never mind." : "Too many guns on you. Another day."); Off(g, mine); return; }
        switch (g.Kind)
        {
            case "pirate":
                if (worth >= DemandLeast) { g.Demand = Round(Math.Max(DemandLeast, worth * PirateShare)); g.Credits = true; Call(g, $"Cut your drive and listen. That hold of yours is heavy. Put {Cr(g.Demand)} credits' worth of it out of the cargo hatch, or send the credits across, and you fly on. {PirateWait:0} seconds."); }
                else if (owner != null && owner.Credits >= CreditLeast) { g.Demand = Round(Math.Clamp(owner.Credits * CreditShare, CreditLeast, CreditMost)); g.Credits = true; Call(g, $"Nothing in the hold worth taking? Then it's {Cr(g.Demand)} credits across, and you fly on. {PirateWait:0} seconds."); }
                else { Call(g, "Nothing worth the powder. Go on, get."); Off(g, mine); return; }
                g.Due = Now + PirateWait; break;
            case "scav":
                if (worth < 150) { Open(g, mine, "Empty? Then we'll take her apart for scrap."); return; }
                g.Demand = Round(Math.Max(150, worth * ScavShare)); g.Credits = false; g.Due = Now + ScavWait; Call(g, $"Dump your cargo. {Cr(g.Demand)} worth, out the hatch, now, and we leave you be."); break;
            case "police":
                g.Demand = 0; g.Due = Now + PoliceWait; Call(g, $"This is the {Civ.Of(g.Faction).Name}. Cut your drive and hold position for inspection.{(g.Why != "" ? " " + g.Why : "")}"); break;
            default:
                g.Demand = 0; g.Due = Now + PoliceWait; Call(g, $"{Civ.Of(g.Faction).Name} navy. {(g.Why != "" ? g.Why + " " : "")}Stop and surrender, or be destroyed."); break;
        }
        Stage(g, Wing.Hailing); Hailers(g, mine, mark);
    }
    /// <summary>A wing's ships while its hail is open: holding off the mark, guns quiet, the lead carrying the demand for the mark's screens; scavengers come on shooting.</summary>
    static void Hailers(Wing g, List<Ship> mine, Ship mark)
    {
        foreach (var s in mine) if (g.Kind == "scav") Order(s, Moves.Close, mark.Id, Stances.Hostile); else Order(s, Moves.Hold, mark.Id, Stances.Hailing);
        if (mine.FirstOrDefault() is { } lead) { lead.Demand = g.Demand; lead.Due = g.Due; lead.TakesCredits = g.Credits; if (g.Kind == "scav") lead.Stance = Stances.Hailing; }
    }
    static int Round(double v) => (int)Math.Round(v / 50) * 50;
    /// <summary>How much guarding a ship has: every armed ship of a player within 5 km of her counts one, half again with a shield up, her own included. Escorts and armed convoys count.</summary>
    double Guard(Ship m)
    {
        double g = 0; foreach (var o in Ships) if (o.Ai == null && !o.Destroyed && o.SysId == m.SysId && o.Armed && Who(o.Owner) != null && Hittable(o) && (o.Pos - m.Pos).Length < 5000) g += o.Shield > 0 ? 1.5 : 1;
        return g;
    }

    // ================================================================== answers
    /// <summary>The hail answered from the pilot seat or the sensor station.</summary>
    void HailCmd(Player p, CHail c)
    {
        if (c.What is "demand" or "let") { HoldCmd(p, c); return; }   /* sim/Holdups.cs */
        var s = RoomOf(p).ship; if (s == null || s.Destroyed || !May(p, s.Owner) || !(p.Seated || OperatorOf(s) == p)) return;
        var g = WingsOn(s).FirstOrDefault(x => (c.Id == "" || x.Id == c.Id) && (x.Open || x.Stage == Wing.Fight && x.Against == "")); if (g == null) { Tell(p, "Nobody is hailing this ship"); return; } Reply(p, s, g, c.What);
    }
    /// <summary>The clearance key with a hail open: does what it asks (cargo out of the hatch if the hold covers it, else credits; stop for the police). False with no hail open, and the key asks for docking as before.</summary>
    bool Answer(Player p, Ship s)
    {
        var g = WingsOn(s).FirstOrDefault(x => x.Open || x.Stage == Wing.Fight && x.Against == "" && x.Kind != "scav"); if (g == null || Mirror) return false;
        Reply(p, s, g, g.Law ? "submit" : HoldWorth(s) >= Ask(g) || g.Kind == "scav" ? "dump" : "pay"); return true;
    }
    /// <summary>What the wing asks now: more once it has started shooting.</summary>
    static int Ask(Wing g) => g.Stage == Wing.Fight && g.Kind != "player" ? Round(Math.Max(DemandLeast, g.Demand) * Surrender) : g.Demand;
    void Reply(Player p, Ship s, Wing g, string what)
    {
        var mine = Flying(g);
        switch (what)
        {
            case "pay":
                {
                    if (g.Law || g.Kind == "scav" || !g.Credits && g.Stage != Wing.Fight) { Tell(p, g.Law ? "They want you stopped, not paid" : "They want cargo, not credits"); return; }
                    int ask = Ask(g); if (ask <= 0) return; if (p.Credits < ask) { Tell(p, $"Not enough credits: {Cr(ask)} asked"); return; }
                    p.Credits -= ask; Event("cash", p.Id, 1); s.Note(Now, $"Paid {Cr(ask)} cr to {Voice(g)}"); if (g.Kind == "player") { PaidOver(g, s, p, ask); return; } Call(g, "Pleasure doing business. Fly safe, now."); Off(g, mine); return;
                }
            case "dump":
                {
                    if (g.Law) { Tell(p, "They want you stopped"); return; } int ask = Ask(g); if (HoldWorth(s) < ask) { Tell(p, $"The hold is worth less than the {Cr(ask)} asked"); return; }
                    var pod = Jettison(s, ask); if (pod == null) return; g.Pod = pod.Id; if (g.Kind == "player") { Stage(g, Wing.Scoop); return; } Call(g, g.Kind == "scav" ? "That'll do. Nobody needs to get hurt." : "Pleasure doing business. Fly safe, now."); Unhail(mine); Stage(g, Wing.Scoop); return;
                }
            case "submit":
                {
                    if (!g.Law) { Tell(p, "Pay them, or run"); return; } if (g.Stage == Wing.Fight) { Call(g, "Hold your fire! Cut your drive and hold position."); Stage(g, Wing.Hailing); g.Due = Now + PoliceWait; g.Held = 0; foreach (var x in mine) Order(x, Moves.Hold, s.Id, Stances.Hailing); }
                    s.Throttle = 0; s.Strafe = s.Rates = D3.Zero; s.Assist = true; if (s.Super == Sc.Charging) { s.Super = Sc.Off; s.ScCharge = 0; } if (s.Autopilot != 3) SetAutopilot(s, 0); return;
                }
            case "refuse": if (g.Open) Open(g, mine, g.Law ? "Refusing a lawful order. Weapons free." : "Wrong answer."); if (g.Law) Fled(g, s); return;
        }
    }
    /// <summary>Puts goods out of a ship's cargo hatch worth at least so much, dearest first, as crates drifting where she is: a pod anyone can pick over. Null if nothing went.</summary>
    public Find? Jettison(Ship s, int worth)
    {
        var goods = new List<(string g, int n)>(); int got = 0;
        foreach (var (k, n0) in s.Cargo.Select(kv => (kv.Key, n: kv.Value - s.Sealed.GetValueOrDefault(kv.Key))).Where(x => x.n > 0 && Items.Get(x.Key).Price > 0).OrderByDescending(x => Items.Get(x.Key).Price).ThenBy(x => x.Key).ToList())
        {
            if (got >= worth) break; int each = Items.Get(k).Price, n = Math.Min(n0, (worth - got + each - 1) / each); if (n <= 0) continue; goods.Add((k, n)); got += n * each;
        }
        if (goods.Count == 0) return null; foreach (var (k, n) in goods) AddCargo(s, k, -n); s.Note(Now, "Jettisoned: " + string.Join(", ", goods.Select(x => $"{x.n} {Items.Get(x.g).Name.ToLower()}")));
        var f = new Find { Id = Sys.Ref($"fx{_nextFind++}"), Kind = "pod", Sys = Sys.Id, Born = Now, Ends = Now + 1800 }; int body = Escort(s);
        f.Site = Circle(body, s.Pos + s.Rot * new D3(0, -20, 30), s.Vel); f.Site.Id = f.Id; f.Site.Name = $"Jettisoned: {s.Name}"; f.Site.Type = "Jettisoned cargo"; f.Site.Def = "pod"; f.Site.Seed = Rng.Hash((ulong)_nextFind, s.Id); Finds.Add(f); Plant(_here, f);
        int crates = 0, total = 0;
        foreach (var (k, n0) in goods) { int n = n0, each = Math.Max(1, (int)(12 / Items.Get(k).Bulk)); while (n > 0 && crates < 16) { int q = Math.Min(each, n); n -= q; total += q; crates++; Lay(new Drop { Id = _nextDrop++, Frame = f.Id, Big = "crate", Items = new() { [k] = q }, Pos = new D3((crates % 4 - 1.5) * 2.5, (crates / 4 % 2 - 0.5) * 2, (crates / 8 - 0.5) * 3), Turn = crates * 0.7, Expires = f.Ends + 600 }); } }
        f.Need = goods[0].g; f.Qty = total; s.Grid.Fix(s.Cargo, HoldSlots); Event("jettison", s.Id, total); return f;
    }

    // ================================================================== the law in space
    /// <summary>The mark ran from the police or would not stop: a fine for it, once a wing.</summary>
    void Fled(Wing g, Ship s) { if (g.Fined || Who(s.Owner) is not { } p) return; g.Fined = true; Book(p, g.Faction, StarOf(g.Sys).Name, Flying(g).FirstOrDefault()?.Name ?? g.Name, $"failing to stop for {Civ.Of(g.Faction).Short}'s patrol", ResistFine, ResistRep); }
    /// <summary>A ship held still for the police: banned goods are seized and fined, fines owed to the faction are taken from the owner's account (and what is short of them from the hold), and the patrol lets her go for a while.</summary>
    void Searched(Wing g, Ship s)
    {
        var p = Who(s.Owner); var f = Civ.Of(g.Faction); if (p == null || !f.Lawful) { Call(g, "Carry on."); return; } string where = StarOf(g.Sys).Name, who = Voice(g); var found = new List<string>();
        foreach (var (k, why) in f.Law.Contraband) { int n = Math.Max(0, s.Cargo.GetValueOrDefault(k) - s.Sealed.GetValueOrDefault(k)); if (n <= 0) continue; AddCargo(s, k, -n); found.Add($"{n} {Items.Get(k).Name.ToLower()}"); Book(p, g.Faction, where, who, $"{n} {Items.Get(k).Name.ToLower()} in the hold of {s.Name} ({why})", Math.Max(Civ.ContrabandLeast, (int)(Civ.ContrabandTimes * Items.Get(k).Price * n)), Civ.ContrabandRep); }
        int owed = Owed(p, g.Faction), took = 0, seized = 0;
        if (owed > 0)
        {
            took = Math.Min(p.Credits, owed); p.Credits -= took; int left = owed - took; if (took > 0) Event("cash", p.Id, 1);
            if (left > 0 && HoldWorth(s) > 0) { foreach (var (k, n0) in s.Cargo.Select(kv => (kv.Key, n: kv.Value - s.Sealed.GetValueOrDefault(kv.Key))).Where(x => x.n > 0 && Items.Get(x.Key).Price > 0).OrderByDescending(x => Items.Get(x.Key).Price).ThenBy(x => x.Key).ToList()) { if (left <= 0) break; int each = Items.Get(k).Price, n = Math.Min(n0, (left + each - 1) / each); AddCargo(s, k, -n); left -= n * each; seized += n * each; } }
            int paid = Math.Min(owed, took + seized);
            foreach (var x in p.Civic.Fines.Where(x => x.Faction == g.Faction).OrderBy(x => x.At).ToList()) { if (paid <= 0) break; int t = Math.Min(paid, x.Amount); x.Amount -= t; paid -= t; if (x.Amount <= 0) p.Civic.Fines.Remove(x); }
            s.Grid.Fix(s.Cargo, HoldSlots);
        }
        string line = found.Count > 0 ? $"Seized: {string.Join(", ", found)}." : "Hold is clean."; if (owed > 0) line += Owed(p, g.Faction) == 0 ? $" {Cr(owed)} credits of fines settled{(seized > 0 ? ", part of it in cargo" : "")}. The warrant is lifted." : $" {Cr(took + seized)} of the {Cr(owed)} credits you owe taken. The rest stands: pay it at a credit office.";
        Call(g, line + " You may go. Safe flying."); Let[p.Id + "|" + g.Faction] = Now + LetFor; if (found.Count > 0 || seized > 0) Tidy(); if (g.Hunter != "") Captured(g, p, s, Math.Min(owed, took + seized));   /* a bounty hunter's catch: sim/Bounties.cs */
    }
    /// <summary>Somebody fired on a computer-flown ship. Her wing turns on whoever did it; the police book it; a hail is answered with guns.</summary>
    void Provoked(Ship t, Ship? from, string by)
    {
        if (Mirror || WingOf(t) is not { } g || from == null || from.Wing == g.Id) return; var mine = Flying(g);
        if (t.Ai is { Mode: not (Moves.Flee or Moves.Leave) }) { t.Foe = from.Id; if (t.Ai.Mode is Moves.Hold or Moves.Idle) Order(t, Moves.Close, from.Id, Stances.Hostile); }
        if (g.Stage is Wing.Stalk or Wing.Hailing or Wing.Scoop or Wing.Leave && g.Against == "" && Who(by) != null) Open(g, mine, g.Law ? "Officer under fire! Weapons free." : "So that's how it is.");
        if (g.Law && Who(by) is { } p && !Recent(p.Id + "polfire" + g.Id, 120)) Book(p, g.Faction, StarOf(g.Sys).Name, t.Name, $"firing on {Civ.Of(g.Faction).Short}'s {(g.Kind == "navy" ? "navy" : "patrol")} ship {t.Name}", PoliceFireFine, PoliceFireRep);
    }
    /// <summary>A computer-flown ship destroyed: her wing counts the loss; a lawful power owes a bounty on pirates and scavengers destroyed in its space, collected at its stations; destroying police or a navy ship is murder.</summary>
    void Downed(Ship t, string by)
    {
        if (Mirror) return; if (WingOf(t) is { } g) g.Lost++;
        if (Who(by) is not { } p) return; var law = SpaceLaw(t).faction;
        if (t.Role is "pirate" or "scav" && law != "") { int b = t.Role == "pirate" ? PirateBounty : ScavBounty; p.Rewards.Add(new Reward { Faction = law, Amount = b, Why = $"the {(t.Role == "pirate" ? "pirate" : "scavenger")} {t.Name}", At = Now }); Repute(p, law, BountyRep, $"destroying the pirate {t.Name}"); Event("radio", p.Id, 0, $"{Civ.Of(law).Name}\nBounty of {Cr(b)} credits on {t.Name} is yours. Collect it at the bounty board of any {Civ.Of(law).Short} station. Thank you, pilot."); }   /* the standing bounty on pirates, collected like any other: sim/Bounties.cs */
        else if (t.Role is "police" or "navy" && Civ.Of(t.Flag).Lawful) Book(p, t.Flag, StarOf(t.SysId).Name, $"{Civ.Of(t.Flag).Name}", $"destroying {Civ.Of(t.Flag).Short}'s ship {t.Name}", PoliceKillFine, PoliceKillRep);
    }
    /// <summary>A player's ship has been lost: every wing after her goes home.</summary>
    void Unmarked(Ship t) { foreach (var g in Wings.ToList()) if (g.Mark == t.Id && g.Against == "") { var m = Flying(g); if (g.Stage == Wing.Chase) g.Away.Clear(); Off(g, m); } }

    // ================================================================== chases: no interdiction, but a wing can follow to where she drops out
    /// <summary>Players' ships that have dropped out of supercruise since the wings last looked: the approach to a station may be watched (<see cref="Approach"/>).</summary>
    readonly List<Ship> _drops = new();
    /// <summary>A ship has dropped out of supercruise: any wing chasing her comes out near her a few seconds later.</summary>
    internal void Dropped(Ship s)
    {
        if (Mirror) return; if (s.Ai == null && Who(s.Owner) != null && !_drops.Contains(s)) _drops.Add(s); if (Wings.Count == 0) return;
        foreach (var g in Wings) if (g.Mark == s.Id && g.Stage == Wing.Chase && g.Follows > 0 && g.Away.Count > 0) { g.Due = Now + g.R.Range(7, 14); g.T = 0; }
    }
    /// <summary>The chasing wing comes out of supercruise near its mark, and the fight goes on.</summary>
    void Emerge(Wing g, Ship mark)
    {
        g.Follows--; g.Due = 0; var r = g.R; var dir = new D3(r.Range(-1, 1), r.Range(-0.3, 0.3), r.Range(-1, 1)); if (dir.Length < 0.2) dir = D3.Right; dir = dir.Norm(); var side = dir.Perp().Norm(); int i = 0;
        foreach (var s in g.Away)
        {
            s.Super = Sc.Off; s.ScCharge = s.ScSpeed = 0; s.SysId = mark.SysId; s.Pos = mark.Pos + (dir + side * (i * 0.15)).Norm() * (r.Range(ChaseNear, ChaseFar) + i * 200); s.Vel = mark.Vel + dir * -40; s.RefVel = mark.RefVel; s.Rot = Quat.Look((mark.Pos - s.Pos).Norm(), D3.Up); s.AngVel = D3.Zero;
            s.Ai!.Mode = Moves.Close; s.Ai.T = 0; s.Ai.Cruise = 0; s.Foe = mark.Id; s.Stance = Stances.Hostile; Ships.Add(s); _grav.Remove(s.Id); if (!g.Ships.Contains(s.Id)) g.Ships.Add(s.Id); i++;
        }
        g.Away.Clear(); Stage(g, Wing.Fight); Call(g, g.Law ? "Did you think we'd lose you? Weapons free." : "Thought you'd lost us?");
    }

    // ================================================================== police called to a fight
    /// <summary>A pirate or scavenger wing attacks a player's ship in a power's space: a patrol is on its way, sooner near a station.</summary>
    void Police(Wing g, Ship mark, string faction)
    {
        double near = Sys.Sites.Where(x => x.Def == "station" && x.Faction == faction && SiteNow.ContainsKey(x.Id)).Select(x => (SiteNow[x.Id].pos - mark.Pos).Length).DefaultIfEmpty(double.MaxValue).Min();
        double wait = near < Civ.HailRange ? g.R.Range(20, 35) : g.R.Range(45, 75); var w = new Wing { Id = $"w{_nextWing++}", Kind = "police", Faction = faction, Sys = g.Sys, Mark = mark.Id, Against = g.Id, Born = Now, Due = Now + wait, Name = $"{Civ.Of(faction).Short} patrol", R = new Rng(g.R.Next()), Stage = Wing.Chase };
        Wings.Add(w);
        foreach (var p in People) if ((p.Frame == mark.Id || p.Id == mark.Owner) && !p.Dead) Event("radio", p.Id, 0, $"{Civ.Of(faction).Name} traffic\nWe have you under attack. A patrol is on its way: hold on.");
    }
    /// <summary>A patrol called to a fight: it comes when due, goes for the pirates' ships, and once they are gone, leaves.</summary>
    void Assist(Wing g, List<Ship> mine)
    {
        var them = WingById(g.Against); var foes = them == null ? new List<Ship>() : Flying(them).Where(x => x.Ai!.Mode is not (Moves.Leave) && Hittable(x)).ToList();
        if (foes.Count == 0) { if (g.T > 3) { if (Ship_(g.Mark) is { } m && !m.Destroyed) Call(g, "Area clear. Safe flying."); Off(g, mine); } return; }
        foreach (var s in mine) { var f = foes.MinBy(x => (x.Pos - s.Pos).Length)!; Order(s, Moves.Close, f.Id, Stances.Hostile); s.Foe = f.Id; }
        if (them != null && them.Stage is not Wing.Leave && mine.Any(s => (s.Pos - foes[0].Pos).Length < 5000)) { them.Called = true; Call(them, "Patrol on us. We're done here!"); Off(them, Flying(them), true); }
    }
    /// <summary>Wings waiting to come (a patrol on its way to a fight): they come out of supercruise near the mark when due.</summary>
    void Arrivals()
    {
        foreach (var g in Wings.ToList())
        {
            if (g.Sys != SysHere || g.Against == "" || g.Stage != Wing.Chase || g.Due <= 0 || Now < g.Due) continue; g.Due = 0; g.Away.Clear();
            if (Ship_(g.Mark) is not { Destroyed: false } m || m.SysId != g.Sys || WingById(g.Against) is not { } them || Flying(them).Count == 0) { Wings.Remove(g); continue; }
            var foe = Flying(them)[0]; if (Muster("police", m, ChaseFar, g.Faction, foe.Pos - m.Pos) is not { } w) { Wings.Remove(g); continue; }
            g.Ships.AddRange(w.Ships); g.Size = w.Size; foreach (var id in w.Ships) { var s = Ship_(id)!; s.Wing = g.Id; s.Foe = foe.Id; s.Stance = Stances.Hostile; } w.Ships.Clear(); Wings.Remove(w); Stage(g, Wing.Fight);
            Call(g, "Patrol on the scene. Break off and stand down, all of you.");
        }
    }
}
