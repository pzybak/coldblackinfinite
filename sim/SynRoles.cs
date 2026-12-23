namespace ColdBlack.Sim;

/// <summary>What a member of a syndicate may do, as flags. The owner holds them all; a Treasurer holds <see cref="Pay"/> and <see cref="Rules"/>; the rest are given by the owner's settings (<see cref="Syndicate.Levels"/>) to the owner only, to the owner and Treasurers, or to every member.
/// Kept as flags so roles and settings can grow later without changing how they are checked.</summary>
public static class Perm
{
    /// <summary>Invite players; remove members (never the owner; a Treasurer only by the owner).</summary>
    public const int Invite = 1, Remove = 2;
    /// <summary>Pay members out of the treasury (within the owner's limits); set the treasury's own rules (the reserve, and whether bases' supplies are paid from it).</summary>
    public const int Pay = 4, Rules = 8;
    /// <summary>Syndicate bases: pack up and rearrange their modules and extractors, keep who may come onto them, and take in a member's base offered to the syndicate.</summary>
    public const int Bases = 16;
    /// <summary>Lasting waypoints on every member's chart, and taking anybody's marks off it.</summary>
    public const int Marks = 32;
    /// <summary>Taking the stock out of syndicate bases: the silos' ore, the refineries' bins and the extractors' canisters.</summary>
    public const int Stock = 64;
    /// <summary>Giving and taking roles, and the settings. The owner's alone.</summary>
    public const int Roles = 128;
    /// <summary>Giving a syndicate base back out to a member.</summary>
    public const int BaseOut = 256;
    /// <summary>Changing the syndicate's emblem.</summary>
    public const int Emblem = 512;
    public const int All = 1023;
}

/// <summary>Who a syndicate setting gives a permission to.</summary>
public static class Level
{
    public const int Owner = 0, Treasurers = 1, Members = 2;
    public static string Name(int l) => l switch { Members => "every member", Treasurers => "the owner and Treasurers", _ => "the owner only" };
}

/// <summary>A role a syndicate's members can hold: an id, a name and the permission flags it gives. The game defines one, the Treasurer; the owner is not a role but the syndicate's <see cref="Syndicate.Owner"/>. A member may hold several roles, and several members the same one.</summary>
public class SynRole
{
    public string Id = "", Name = ""; public int Perms;
    public static List<SynRole> Defaults() => new() { new() { Id = "treasurer", Name = "Treasurer", Perms = Perm.Pay | Perm.Rules } };
}

/// <summary>Syndicate roles and settings: the owner holds every permission, gives the Treasurer role and sets who may do the rest; when the owner leaves or stays away too long, the place passes on.</summary>
public partial class World
{
    /// <summary>How long an owner may be away before the place passes to the heir or the next in line, seconds.</summary>
    public const double OwnerAway = 14 * 86400;
    /// <summary>The settings the owner controls, the permission each gives and who has it in a new syndicate: invites by every member; removing members, managing bases, giving bases out and taking others' marks off the chart and changing the emblem by the owner only; taking base stock by every member.</summary>
    public static readonly (string key, int flag, int start, string what)[] Settings =
    {
        ("invite", Perm.Invite, Level.Members, "invite players"), ("remove", Perm.Remove, Level.Owner, "remove members"), ("bases", Perm.Bases, Level.Owner, "rearrange or remove modules at syndicate bases, keep who may come onto them, take in bases offered"),
        ("baseout", Perm.BaseOut, Level.Owner, "give a syndicate base back out to a member"), ("marks", Perm.Marks, Level.Owner, "set lasting waypoints and delete others' marks"), ("stock", Perm.Stock, Level.Members, "take the stock out of syndicate bases"),
        ("emblem", Perm.Emblem, Level.Owner, "change the emblem"),
    };
    public static Dictionary<string, int> StartLevels() => Settings.ToDictionary(s => s.key, s => s.start);
    /// <summary>What a member of a syndicate may do: every flag for the owner; else the flags of the roles they hold and of every setting that reaches them; nothing for somebody not in it.</summary>
    public static int PermsOf(Syndicate y, string id)
    {
        if (id == "") return 0; if (y.Owner == id) return Perm.All; var m = y.Members.FirstOrDefault(x => x.Id == id); if (m == null) return 0;
        int f = 0; foreach (var r in m.Roles) if (y.Roles.FirstOrDefault(x => x.Id == r) is { } d) f |= d.Perms; bool treasurer = m.Roles.Contains("treasurer");
        foreach (var (key, flag, start, _) in Settings) { int l = y.Levels.TryGetValue(key, out var v) ? v : start; if (l >= Level.Members || l == Level.Treasurers && treasurer) f |= flag; }
        return f & ~Perm.Roles;
    }
    /// <summary>Whether a member may do something that needs these permission flags.</summary>
    public static bool Can(Syndicate y, string id, int perm) => (PermsOf(y, id) & perm) == perm;
    /// <summary>How the existing roster shows a member: owner, officer (holds a role), member. See <see cref="Rank"/>.</summary>
    public static int TierOf(Syndicate y, string id) => y.Owner == id ? Rank.Founder : y.Members.FirstOrDefault(m => m.Id == id) is { Roles.Count: > 0 } ? Rank.Officer : Rank.Member;
    /// <summary>A line on the syndicate's radio for only those online who hold these permissions (the owner always).</summary>
    void SynTell(Syndicate y, int perm, string t) { foreach (var m in y.Members) if ((PermsOf(y, m.Id) & perm) != 0 && Who(m.Id) is { Online: true } q) Event("chat", q.Id, -1, $"{y.Name}\n{t}"); }

    /// <summary>The owner gives a member a role or takes it away. Nobody gives a role to the owner, who holds every flag.</summary>
    void SetRole(Player p, Syndicate? y, string id, string role, bool on)
    {
        if (y == null || !Can(y, p.Id, Perm.Roles) || y.Members.FirstOrDefault(m => m.Id == id) is not { } t || t.Id == y.Owner || y.Roles.FirstOrDefault(r => r.Id == role) is not { } d) return;
        if (on == t.Roles.Contains(d.Id)) return; if (on) { if (t.Roles.Count >= 16) return; t.Roles.Add(d.Id); t.Roles.Sort(StringComparer.Ordinal); } else t.Roles.Remove(d.Id);
        SynRadio(y, $"{Who(t.Id)?.Name ?? "A member"} {(on ? "is now" : "is no longer")} a {d.Name}");
    }
    /// <summary>The owner sets who a setting reaches (<see cref="Level"/>).</summary>
    void SetLevel(Player p, Syndicate? y, string key, int level)
    {
        if (y == null || y.Owner != p.Id || level is < Level.Owner or > Level.Members || Settings.All(s => s.key != key)) return; y.Levels[key] = level;
        var s = Settings.First(x => x.key == key); Entry(y, "rule", p.Id, "", 0, $"{Level.Name(level)} may {s.what}"); SynRadio(y, $"{p.Name}: from now {Level.Name(level)} may {s.what}");
    }
    /// <summary>The old ranks, kept so older pages and scripts still work: 2 hands the owner's place over, 1 makes a Treasurer, 0 takes every role.</summary>
    void SetRank(Player p, Syndicate? y, string id, int n)
    {
        if (y == null || y.Owner != p.Id || y.Members.FirstOrDefault(m => m.Id == id) is not { } t || t.Id == p.Id) return;
        if (n == Rank.Founder) Crown(y, t.Id, $"{p.Name} handed the owner's place to {Who(t.Id)?.Name ?? "a member"}");
        else if (n == Rank.Officer) SetRole(p, y, id, "treasurer", true);
        else if (n == Rank.Member) foreach (var r in t.Roles.ToList()) SetRole(p, y, id, r, false);
    }
    /// <summary>Makes a member the owner. The one who was owner stays a member with no roles (the new owner may give them back); the new owner's roles are folded into the owner's place.</summary>
    void Crown(Syndicate y, string id, string why)
    {
        if (y.Members.FirstOrDefault(m => m.Id == id) is not { } t) return; y.Owner = t.Id; t.Roles.Clear(); if (y.Heir == t.Id) y.Heir = "";
        SynRadio(y, $"{why}. {Who(t.Id)?.Name ?? "A member"} is now the owner");
    }
    /// <summary>Who takes the owner's place: the heir the owner named, if still a member; else the longest-standing Treasurer; else the longest-standing member. Never the one leaving.</summary>
    public static SynMember? NextOwner(Syndicate y, string except)
    {
        var l = y.Members.Where(m => m.Id != except && m.Id != y.Owner).ToList(); if (l.Count == 0) return null; if (l.FirstOrDefault(m => m.Id == y.Heir) is { } h) return h;
        return l.OrderByDescending(m => m.Roles.Contains("treasurer")).ThenBy(m => m.Since).ThenBy(m => m.Id, StringComparer.Ordinal).First();
    }
    /// <summary>The owner names who takes over after them, or nobody (an empty id).</summary>
    void SetHeir(Player p, Syndicate? y, string id)
    {
        if (y == null || y.Owner != p.Id) return; if (id == "") { y.Heir = ""; Tell(p, "No heir named: the longest-standing Treasurer takes over, else the longest-standing member"); return; }
        if (y.Members.FirstOrDefault(m => m.Id == id) is not { } t || t.Id == p.Id) return; y.Heir = t.Id; SynRadio(y, $"{p.Name} named {Who(t.Id)?.Name ?? "a member"} to take over as owner after them");
    }
    /// <summary>Once a minute on the server: an owner away longer than <see cref="OwnerAway"/> hands over to the next in line, if there is anyone to take over.</summary>
    void Successions()
    {
        foreach (var y in Syndicates)
        {
            if (Who(y.Owner) is not { Online: false } f || f.Left == -1 || Now - f.Left < OwnerAway) continue; if (NextOwner(y, y.Owner) is not { } n) continue;
            Crown(y, n.Id, $"{f.Name} has been away {(Now - f.Left) / 86400:0} days");
        }
    }
}
