using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>An extractor on a seam. Nothing here changes while it works: what it has dug is worked out from At when somebody looks, so thousands of them cost nothing.</summary>
public class Rig
{
    public int Id; public string Owner = "", OwnerName = "", Site = "", Seam = ""; public int Kind; public bool On = true, Warned;
    /// <summary>The moment the numbers below were true.</summary>
    public double At; public double Power; /* seconds of running left */ public double Part; /* of the next piece */ public int[] Cans = new int[4];
}
public enum RigState { Running, Off, NoPower, Full, WorkedOut, Waiting }
/// <summary>An extractor as it is at one moment.</summary>
public record struct RigNow(RigState State, int Ore, double Part, double Power, int Left);

public partial class World
{
    public List<Rig> Rigs = new(); public Rules Rules = new(); int _nextRig = 1; double _nextRound;
    public const double CellLife = 4 * 3600; public const int Rack = 4 * CanHolds;
    /// <summary>Seconds an extractor needs for one piece of ferrite, cuprite and rare earth.</summary>
    public static readonly double[] DigTime = { 90, 120, 300 };
    /// <summary>Ore below what a hand drill can reach.</summary>
    public static int DeepMax(Fixture f) => (f.Idx == 2 ? 30 : 60) + (int)(Rng.Hash((ulong)f.Idx + 91, f.Id) % 9) * (f.Idx == 2 ? 8 : 15);
    static string DeepKey(string site, string seam) => site + seam + "+";
    public int DeepLeft(string site, Fixture f) => Math.Max(0, DeepMax(f) - Mined.GetValueOrDefault(DeepKey(site, f.Id)));
    public int TopLeft(string site, Fixture f) => Math.Max(0, OreMax(f) - Mined.GetValueOrDefault(site + f.Id));
    public Rig? RigOn(string site, string seam) { foreach (var r in RigsAt(site)) if (r.Seam == seam) return r; return null; }
    public Fixture SeamOf(Rig r) => FrameDef(r.Site).Fix(r.Seam);

    /// <summary>Whether a player may work, empty or take something that belongs to somebody. The one place this is decided.</summary>
    public bool May(Player p, string owner) => p.Id == owner || owner == "" || (owner.StartsWith(Squat) ? !Held(owner) : owner.StartsWith(Sos) ? false : Who(owner) is { } o && (o.Crew.Contains(p.Id) || o.SynCrew && Mates(o.Id, p.Id)) || MemberOf(p, owner) || Rules.Protect switch { Protection.PvP => true, Protection.OfflineSafe => Awake(owner), _ => false });

    /// <summary>What an extractor has done by now, without changing anything.</summary>
    public RigNow Read(Rig r)
    {
        int ore = r.Cans.Sum(), deep = DeepLeft(r.Site, SeamOf(r)); double part = r.Part, power = r.Power, each = DigTime[r.Kind], now = GroundNow(r.Site);   /* in a long sleep, only up to when its system's ground stood still */
        if (r.On && now > r.At && Awake(r.Owner)) { double n = Math.Max(0, Math.Min(Math.Min((now - r.At) / each, power / each), Math.Min(Rack - ore, deep) - part)); part += n; power = Math.Max(0, power - n * each); int whole = (int)(part + 1e-9); part = Math.Max(0, part - whole); ore += whole; deep -= whole; }
        return new(deep <= 0 ? RigState.WorkedOut : ore >= Rack ? RigState.Full : !r.On ? RigState.Off : power <= 1e-6 ? RigState.NoPower : Awake(r.Owner) ? RigState.Running : RigState.Waiting, ore, part, power, deep);
    }
    /// <summary>Writes the work done so far into the books. Called before anything about the machine or its owner changes.</summary>
    public RigNow Settle(Rig r)
    {
        var n = Read(r); int dug = n.Ore - r.Cans.Sum(); if (dug > 0) { var k = DeepKey(r.Site, r.Seam); Mined[k] = Mined.GetValueOrDefault(k) + dug; for (int i = 0; i < r.Cans.Length && dug > 0; i++) { int q = Math.Min(dug, CanHolds - r.Cans[i]); r.Cans[i] += q; dug -= q; } }
        r.Part = n.Part; r.Power = n.Power; r.At = Now; return n;
    }
    /// <summary>What is in each canister now, counting what has not been written down yet.</summary>
    public int InCan(Rig r, int i, RigNow n) { int more = n.Ore - r.Cans.Sum(); for (int k = 0; k < i; k++) more -= Math.Min(more, CanHolds - r.Cans[k]); return r.Cans[i] + Math.Min(more, CanHolds - r.Cans[i]); }

    // ---------------------------------------------------------------- where its parts are
    /// <summary>The ground under a seam and the directions an extractor on it stands by: x along the rack, y out of the rock, z to its front.</summary>
    public static (D3 at, D3 x, D3 y, D3 z) Stand(Fixture f) { var y = f.Face; var x = y.Perp(); return (f.Box.Center - y * 0.25, x, y, x.Cross(y)); }
    static Box Bit(Fixture f, double x, double y, double z, double s) { var (o, ax, ay, az) = Stand(f); return Box.At(o + ax * x + ay * y + az * z, s, s, s); }
    /// <summary>The parts of an extractor that can be used. art/ores.py models them in the same places.</summary>
    static readonly (string part, double x, double y, double z, double s)[] RigParts = { ("can0", -0.6, 0.62, 0.62, 0.4), ("can1", -0.2, 0.62, 0.62, 0.4), ("can2", 0.2, 0.62, 0.62, 0.4), ("can3", 0.6, 0.62, 0.62, 0.4), ("body", 0, 1.32, 0.3, 0.62), ("cell", 0.72, 1.3, 0.2, 0.44), ("base", -0.8, 0.95, -0.15, 0.4) };
    static readonly (double x, double y, double z, double s)[] RigSolid = { (-0.45, 0.5, 0.35, 0.8), (0.45, 0.5, 0.35, 0.8), (-0.35, 1.25, 0.2, 0.7), (0.35, 1.25, 0.2, 0.7), (0, 0.5, -0.4, 0.7), (0, 1.2, -0.4, 0.6), (0, 1.85, -0.3, 0.6) };
    public IEnumerable<Box> Solid(Rig r) { var f = SeamOf(r); foreach (var (x, y, z, s) in RigSolid) yield return Bit(f, x, y, z, s); }

    static string Hours(double s) => s >= 3600 ? $"{s / 3600:0.0} h" : $"{s / 60:0} min";
    Aim DescribeRig(Player p, string key)
    {
        var (r, part) = RigKey(key); var n = Read(r); var ore = Items.Get(OreIds[r.Kind]).Name; bool may = May(p, r.Owner), take = MayTake(p, r.Owner), pack = MayPack(p, r.Owner), free = p.Load == null; string whose = may ? "" : $"belongs to {r.OwnerName}";
        if (part.StartsWith("can")) { int i = part[3] - '0', c = InCan(r, i, n); if (may && !take) whose = $"{r.OwnerName}'s stock: the owner keeps it"; return new(key, $"{ore}  {c} of {CanHolds}", take && free && c > 0 && p.Fits(OreIds[r.Kind]) ? "empty into your pack" : "", 0.5, whose != "" ? whose : !free ? "your hands are full" : c == 0 ? "empty" : !p.Fits(OreIds[r.Kind]) ? "your pack is full" : ""); }
        switch (part)
        {
            case "cell": { bool has = p.InHand == "icell", room = n.Power < CellLife; return new(key, $"Power cell  {(n.Power > 0 ? Hours(n.Power) + " left" : "flat")}", has && room ? "fit industrial cell" : "", 0.8, room ? has ? "" : Want(p, "icell") : "charged", Tool: true); }
            case "base": return new(key, "Anchor", pack && free && n.Ore == 0 ? "release and lift off" : "", 3, whose != "" ? whose : !pack ? $"{r.OwnerName}'s: only its owner's chosen may pack it up" : n.Ore > 0 ? "empty the canisters first" : !free ? "your hands are full" : "");
            default: return new(key, $"Extractor  {n.State switch { RigState.Running => $"{3600 / DigTime[r.Kind]:0} per hour", RigState.Off => "switched off", RigState.NoPower => "no power", RigState.Full => "rack full", RigState.WorkedOut => "seam worked out", _ => "waiting for its owner" }}  {n.Left} left below", may && n.State != RigState.WorkedOut ? r.On ? "switch off" : "switch on" : "", 0, whose);
        }
    }
    (Rig r, string part) RigKey(string key) { int d = key.IndexOf('.'); int id = int.Parse(key[3..d]); return (Rigs.First(x => x.Id == id), key[(d + 1)..]); }
    void DoRig(Player p, string key)
    {
        var (r, part) = RigKey(key); if (part != "cell" && !May(p, r.Owner)) return; Settle(r); r.Warned = false;
        if (part.StartsWith("can")) { int i = part[3] - '0'; if (!MayTake(p, r.Owner) || p.Load != null || r.Cans[i] < 1) return; int k = Pocket(p, OreIds[r.Kind], r.Cans[i]); r.Cans[i] -= k; if (r.Cans[i] > 0) Tell(p, "Your pack is full. Stow the ore in your hold"); if (k > 0) Event("pick", p.Id, 1); }
        else if (part == "cell") { if (!p.Has("icell") || r.Power >= CellLife) return; p.Give("icell", -1); r.Power += CellLife; r.On = true; Event("clunk", p.Id, 0.8); }
        else if (part == "base") { if (!MayPack(p, r.Owner) || p.Load != null || r.Cans.Sum() > 0) return; int cells = (int)(r.Power / CellLife + 0.05); for (; cells > 0 && p.Fits("icell"); cells--) p.Give("icell"); Rigs.Remove(r); _nRigs = -1; p.Load = new() { Big = "extractor", Items = new() { ["extractor"] = 1 } }; Event("clunk", p.Id, 1); }
        else { r.On = !r.On; Event("switch", p.Id, 1); }
    }
    /// <summary>Sets the extractor a player carries on a seam.</summary>
    void Anchor(Player p, string site, Fixture f)
    {
        if (p.Load?.Big != "extractor" || RigOn(site, f.Id) != null || DeepLeft(site, f) < 1) return; if (Rigs.Count(r => r.Owner == p.Id) >= Rules.RigsEach) { Tell(p, $"You already have {Rules.RigsEach} extractors out. Lift one first"); p.HoldDone = true; return; }
        p.Load = null; var owner = RigOwner(p, site, f); Rigs.Add(new() { Id = _nextRig++, Owner = owner, OwnerName = OwnerNameOf(owner), Site = site, Seam = f.Id, Kind = f.Idx, At = Now }); _nRigs = -1; Tell(p, p.Has("icell") ? "Extractor anchored. Fit an industrial cell to start it" : "Extractor anchored. It needs an industrial cell to run"); Event("clunk", p.Id, 1);
    }
    /// <summary>Once a minute: tells owners which of their machines have stopped, once each.</summary>
    void Rounds()
    {
        if (Now < _nextRound) return; _nextRound = Now + 60;
        foreach (var r in Rigs)
        {
            if (r.Warned || !Awake(r.Owner)) continue; Enter(SysOf(r.Site)); var n = Read(r); if (n.State is not (RigState.Full or RigState.NoPower or RigState.WorkedOut) || n.State == RigState.NoPower && r.Power <= 0 && n.Ore == 0) continue;
            Settle(r); r.Warned = true; var why = $"Extractor at {NameOf(r.Site)} has stopped: {n.State switch { RigState.Full => "its rack is full", RigState.NoPower => "its power cell is flat", _ => "the seam is worked out" }}"; if (Who(r.Owner) is { } o) Tell(o, why); else if (SynById(r.Owner) is { } y) SynTell(y, Perm.Bases | Perm.Stock, why);
        }
    }
}
