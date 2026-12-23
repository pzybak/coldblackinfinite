namespace ColdBlack.Sim;

/// <summary>A member's base offered to the syndicate: its core, who offered it, and until when the offer stands.</summary>
public class BaseOffer { public int Core; public string By = ""; public double Until; }
/// <summary>What a member's game is told of one syndicate base, or of a member's base offered to it: where it is, how big, its power, and who built or handed it over.</summary>
public class SynBase { public int Id; public string Name = "", Sys = "", SysName = "", Body = "", From = "", FromName = ""; public int Modules, Rigs; public double Kwh, Max; public bool Offered; }

/// <summary>Bases of players and of syndicates. A base belongs to a player or to a syndicate (its modules' <see cref="Module.Owner"/> is then the syndicate's id).
/// Somebody's crew, and their syndicate if they let it aboard, may build at a player's base, and what they set down is the base's owner's. At a syndicate base every member may build and use;
/// taking its stock needs <see cref="Perm.Stock"/>, and packing up or rearranging, who may come onto it, and handing bases in and out need <see cref="Perm.Bases"/>. A syndicate base stays the syndicate's when whoever built it leaves.</summary>
public partial class World
{
    /// <summary>How many bases a syndicate may hold: two a member, at most this.</summary>
    public const int SynBasesMost = 24;
    public int SynBaseCap(Syndicate y) => Math.Min(SynBasesMost, 2 * y.Members.Count);
    /// <summary>Whether a player may build at bases of this owner: their own, as the owner's crew (named, or the syndicate when the owner lets it aboard), or a syndicate's they are a member of.</summary>
    public bool Builds(Player p, string owner) => p.Id == owner || CrewOf(p, owner) || MemberOf(p, owner);
    /// <summary>A player's name, or a syndicate's.</summary>
    public string OwnerNameOf(string owner) => Who(owner)?.Name ?? SynById(owner)?.Name ?? "";
    /// <summary>Whether anybody who owns this is in the world: the player, or for a syndicate any of its members. Bases and extractors run only then.</summary>
    bool Awake(string owner) { foreach (var p in Players) if (p.Id == owner) return p.Online; return SynById(owner) is { } y && SynAwake(y); }
    bool SynAwake(Syndicate y) { foreach (var m in y.Members) if (Who(m.Id) is { Online: true }) return true; return false; }
    /// <summary>Whether a player may take what something of this owner's holds (ore, goods): for a syndicate's, a member with <see cref="Perm.Stock"/>; otherwise as <see cref="May"/>.</summary>
    public bool MayTake(Player p, string owner) => May(p, owner) && (SynById(owner) is not { } y || !MemberOf(p, owner) || Can(y, p.Id, Perm.Stock));
    /// <summary>Whether a player may pack up something of this owner's, or rearrange it: for a syndicate's, a member with <see cref="Perm.Bases"/>; otherwise as <see cref="May"/>.</summary>
    public bool MayPack(Player p, string owner) => May(p, owner) && (SynById(owner) is not { } y || !MemberOf(p, owner) || Can(y, p.Id, Perm.Bases));
    /// <summary>Whether a player keeps a base's list of who may come onto it: its owner, or for a syndicate's a member with <see cref="Perm.Bases"/>.</summary>
    public bool Keeps(Player p, string owner) => p.Id == owner || SynById(owner) is { } y && MemberOf(p, owner) && Can(y, p.Id, Perm.Bases);

    /// <summary>The owner of the base a module set down here would join, if it is somebody else's (or a syndicate's) that the player may build at; else null.</summary>
    string? BuildsFor(Player p, string frame, D3 at)
    {
        var wb = OnBody(frame, at); var core = Modules.Where(c => c.Kind == "core" && c.Owner != p.Id && Builds(p, c.Owner) && GroundBody(c.Frame) == GroundBody(frame)).FirstOrDefault(c => BaseOf(c).Any(o => (OnBody(o.Frame, o.Pos) - wb).Length <= LinkReach));
        return core != null && !Modules.Any(c => c.Kind == "core" && c.Owner == p.Id && GroundBody(c.Frame) == GroundBody(frame) && BaseOf(c).Any(o => (OnBody(o.Frame, o.Pos) - wb).Length <= LinkReach)) ? core.Owner : null;
    }
    /// <summary>The owner a fresh core belongs to: the player's syndicate if they chose to found the base for it, else the player.</summary>
    string CoreOwner(Player p) => p.SynFound && SynOf(p.Id) is { } y ? y.Id : p.Id;
    /// <summary>The owner an extractor anchored here belongs to: a syndicate whose base it stands by (the player a member, and no base of their own nearer), else the player.</summary>
    string RigOwner(Player p, string site, Fixture f)
    {
        if (SynOf(p.Id) is not { } y) return p.Id; var at = OnBody(site, f.Box.Center); double Near(string owner) => Modules.Where(m => m.Owner == owner && GroundSys(m.Frame) == GroundSys(site) && GroundBody(m.Frame) == GroundBody(site)).Select(m => (OnBody(m.Frame, m.Pos) - at).Length).DefaultIfEmpty(double.MaxValue).Min();
        double ys = Near(y.Id); return ys <= RigReach && ys < Near(p.Id) && Rigs.Count(r => r.Owner == y.Id) < Rules.RigsEach * Math.Max(1, Modules.Count(m => m.Kind == "core" && m.Owner == y.Id)) ? y.Id : p.Id;
    }

    /// <summary>Does something that may change whether a syndicate counts as in the world (a member joining or leaving): its bases and extractors are worked out up to now first, and if they stop or start running their clocks start from now.</summary>
    void Shift(Syndicate y, Action a)
    {
        bool was = SynAwake(y); foreach (var c in Modules.Where(m => m.Kind == "core" && m.Owner == y.Id).ToList()) RunBase(c); var rigs = Rigs.Where(r => r.Owner == y.Id).ToList(); foreach (var r in rigs) SettleIn(r);
        a(); if (SynAwake(y) != was) foreach (var r in rigs) r.At = Now;
    }
    /// <summary>Hands a base (its core and every module joined to it, and the extractors it feeds that belong to the same owner) to a new owner, worked out up to now first.</summary>
    void GiveBase(Module core, string to)
    {
        RunBase(core); var b = BaseOf(core); var rigs = RigsOn(b); foreach (var r in rigs) SettleIn(r); string name = OwnerNameOf(to); bool was = Awake(core.Owner);
        foreach (var m in b) { m.Owner = to; m.OwnerName = name; } foreach (var r in rigs) { r.Owner = to; r.OwnerName = name; if (Awake(to) != was) r.At = Now; }
        if (!IsSyn(to)) core.From = "";
    }

    void BaseCmd(Player p, Syndicate? y, CSyn c)
    {
        if (y == null) return; var core = Modules.FirstOrDefault(m => m.Id == c.N && m.Kind == "core");
        switch (c.What)
        {
            case "basefor": p.SynFound = c.N != 0; Tell(p, p.SynFound ? $"The next base core you set down founds a base for {y.Name}" : "The next base core you set down is your own"); break;
            case "hand":
                {
                    if (core == null || core.Owner != p.Id) return; if (Modules.Count(m => m.Kind == "core" && m.Owner == y.Id) >= SynBaseCap(y)) { Tell(p, $"{y.Name} holds {SynBaseCap(y)} bases already"); return; }
                    if (Can(y, p.Id, Perm.Bases)) { Handed(y, core, p, p); return; }
                    y.Offers.RemoveAll(o => o.Core == core.Id); if (y.Offers.Count >= 16) y.Offers.RemoveAt(0); y.Offers.Add(new() { Core = core.Id, By = p.Id, Until = Now + PayoutWait });
                    SynTell(y, Perm.Bases, $"{p.Name} offers {core.Name} to the syndicate"); Tell(p, $"{core.Name} is offered to {y.Name}. The owner, or whoever the owner lets manage bases, takes it in"); break;
                }
            case "takebase":
                {
                    if (core == null || !Can(y, p.Id, Perm.Bases) || y.Offers.FirstOrDefault(o => o.Core == core.Id) is not { } o) return; y.Offers.Remove(o);
                    if (core.Owner != o.By || y.Members.All(m => m.Id != o.By) || Who(o.By) is not { } giver) return; if (Modules.Count(m => m.Kind == "core" && m.Owner == y.Id) >= SynBaseCap(y)) { Tell(p, $"{y.Name} holds {SynBaseCap(y)} bases already"); return; }
                    Handed(y, core, giver, p); break;
                }
            case "nobase": if (core != null && y.Offers.FirstOrDefault(o => o.Core == core.Id) is { } no && (no.By == p.Id || Can(y, p.Id, Perm.Bases))) { y.Offers.Remove(no); if (Who(no.By) is { } q && q != p) Tell(q, $"{p.Name} did not take {core.Name} into the syndicate"); } break;
            case "baseout":
                {
                    if (core == null || core.Owner != y.Id || !Can(y, p.Id, Perm.BaseOut) || y.Members.All(m => m.Id != c.Id) || Who(c.Id) is not { } q) return; if (Modules.Count(m => m.Kind == "core" && m.Owner == q.Id) >= BasesEach) { Tell(p, $"{q.Name} has {BasesEach} bases already"); return; }
                    GiveBase(core, q.Id); Entry(y, "base", p.Id, q.Id, 0, $"{core.Name} given out to {q.Name}"); SynRadio(y, $"{p.Name} gave {core.Name} out of the syndicate to {q.Name}"); break;
                }
        }
    }
    /// <summary>A member's base becomes the syndicate's.</summary>
    void Handed(Syndicate y, Module core, Player giver, Player by)
    {
        GiveBase(core, y.Id); core.From = giver.Id; y.Offers.RemoveAll(o => o.Core == core.Id); Entry(y, "base", by.Id, giver.Id, 0, $"{core.Name} handed to the syndicate by {giver.Name}{(by != giver ? $", taken in by {by.Name}" : "")}");
        SynRadio(y, $"{core.Name} is a syndicate base now, handed over by {giver.Name}");
    }
    /// <summary>The syndicate's bases, and members' bases offered to it, as a member's game is told of them.</summary>
    public List<SynBase> SynBases(Syndicate y)
    {
        var l = new List<SynBase>();
        foreach (var core in Modules.Where(m => m.Kind == "core" && (m.Owner == y.Id || y.Offers.Any(o => o.Core == m.Id && o.By == m.Owner))))
        {
            var b = BaseOf(core); var (kwh, max) = Stored(b); var sys = GroundSys(core.Frame); int body = GroundBody(core.Frame); var stars = Stars.Get(sys); bool off = core.Owner != y.Id;
            string bn = Systems.TryGetValue(sys, out var x) && body >= 0 && body < x.Sys.Bodies.Count ? x.Sys.Bodies[body].Name : "";
            l.Add(new() { Id = core.Id, Name = core.Name, Sys = sys, SysName = stars?.Name ?? sys, Body = bn, From = off ? core.Owner : core.From, FromName = OwnerNameOf(off ? core.Owner : core.From), Modules = b.Count, Rigs = RigsOn(b).Count, Kwh = kwh, Max = max, Offered = off });
        }
        return l;
    }
}
