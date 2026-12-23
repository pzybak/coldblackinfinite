namespace ColdBlack.Sim;

/// <summary>Trespass: somebody on another player's base or claim without leave. The base warns them first; if they stay, the faction whose law holds on that ground fines them, and a fine left unpaid is a warrant as any other. There is no law in the Drift's space or the wild, so no crime: the base still warns.
/// A syndicate's base or claim: every member has leave, and whoever may manage its bases keeps each one's list. Leave is the owner's to give: their crew have it everywhere (<see cref="Player.Crew"/>), and so does their syndicate if they let it aboard (<see cref="Player.SynCrew"/>), and each base keeps its own list (<see cref="Module.Allow"/>, set at the core's console). A claim (the ground round an extractor) is open to anyone on any of its owner's bases' lists.</summary>
public partial class World
{
    /// <summary>How near (m) the edge of somebody's module, or the middle of their extractor's seam, counts as on their base or claim.</summary>
    public const double TrespassReach = 10, ClaimReach = 20;
    /// <summary>Seconds from the warning to the first fine; seconds between fines while they stay; seconds away after which coming back is a new trespass, warned again.</summary>
    public const double TrespassGrace = 60, TrespassEvery = 600, TrespassForget = 300;
    /// <summary>The base fine (times the faction's <see cref="LawDef.Fines"/>) and the standing it costs.</summary>
    public const int TrespassFine = 300; public const double TrespassRep = -4;

    /// <summary>One trespass going on: where, since when, last seen there, last fined.</summary>
    sealed class Intrusion { public string Key = ""; public double Since, Last, Fined = -1; }
    readonly Dictionary<string, Intrusion> _trespass = new();

    /// <summary>The faction whose law holds on a piece of ground: a lawful station on or round the same body, else the power that holds the system; "" in lawless or wild space.</summary>
    public string LawOn(string frame)
    {
        if (Stars.Get(GroundSys(frame)) is not { } star || star.Claim.IsWild || star.Claim.Lawless) return ""; int body = GroundBody(frame);
        foreach (var s in SystemFor(star.Id).Sys.Sites) if (s.Def == "station" && s.Body == body && Civ.Of(s.Faction).Lawful) return s.Faction;
        foreach (var f in star.Claim.Owners) if (Civ.Of(f).Lawful) return f; return "";
    }
    /// <summary>Whether somebody has leave to be on an owner's ground: the owner, their crew, or on the base's own list (for a claim or a module outside a base, any of the owner's bases' lists).</summary>
    public bool HasLeave(Player p, string owner, Module? core) => p.Id == owner || Who(owner) is { } o && (o.Crew.Contains(p.Id) || o.SynCrew && Mates(o.Id, p.Id)) || MemberOf(p, owner) || (core != null ? core.Allow.Contains(p.Id) : Modules.Any(c => c.Kind == "core" && c.Owner == owner && c.Allow.Contains(p.Id)));
    /// <summary>The base or claim somebody stands on without leave, or null: a key for it, its name, and its owner.</summary>
    public (string key, string where, string owner)? Intruding(Player p)
    {
        if (!IsGround(p.Frame)) return null; int body = GroundBody(p.Frame); if (body < 0) return null; var sys = GroundSys(p.Frame); var at = OnBody(p.Frame, p.Pos);
        foreach (var m in Modules)
        {
            if (m.Owner == p.Id || GroundSys(m.Frame) != sys || GroundBody(m.Frame) != body || OwnerNameOf(m.Owner) == "") continue; double reach = TrespassReach + Math.Max(m.Def.Size.X, m.Def.Size.Z) / 2;
            if ((OnBody(m.Frame, m.Pos) - at).LengthSq > reach * reach) continue; var core = CoreOf(m); if (HasLeave(p, m.Owner, core)) continue;
            return ("b" + (core?.Id ?? m.Id), core?.Name ?? $"{m.OwnerName}'s {m.Def.Name.ToLower()}", m.Owner);
        }
        foreach (var r in Rigs)
        {
            if (r.Owner == p.Id || !IsGround(r.Site) || GroundSys(r.Site) != sys || OwnerNameOf(r.Owner) == "" || GroundBody(r.Site) != body) continue;
            if ((OnBody(r.Site, SeamOf(r).Box.Center) - at).LengthSq > ClaimReach * ClaimReach || HasLeave(p, r.Owner, null)) continue; return ("r" + r.Id, $"{r.OwnerName}'s claim at {NameOf(r.Site)}", r.Owner);
        }
        return null;
    }
    /// <summary>Once a second: everybody on somebody else's base or claim without leave is warned, then fined where there is law, again every so often while they stay.</summary>
    void Trespasses()
    {
        if (Mirror) return;
        foreach (var p in People)
        {
            if (p.Dead || IsRaider(p)) continue; Enter(SysOf(p)); var on = Intruding(p);
            if (on is not var (key, where, owner)) { if (_trespass.TryGetValue(p.Id, out var o) && Now - o.Last > TrespassForget) _trespass.Remove(p.Id); continue; }
            var law = LawOn(p.Frame); var who = Who(owner); var ys = SynById(owner); void Owners(string t) { if (who is { Online: true }) Tell(who, t); else if (ys != null) SynTell(ys, Perm.Bases, t); }
            if (!_trespass.TryGetValue(p.Id, out var t) || t.Key != key || Now - t.Last > TrespassForget)
            {
                _trespass[p.Id] = t = new() { Key = key, Since = Now }; var f = Civ.Of(law);
                Event("radio", p.Id, 0, $"{where}\nPrivate ground. This belongs to {(ys != null ? $"the syndicate {ys.Name}" : who?.Name ?? "somebody")}, and you have no leave to be here. {(law == "" ? "There is no law out here to call, but you have been seen." : $"Leave now, or this is reported to {f.Short} as trespass.")}");
                Owners($"{p.Name} is on {where} without {(ys != null ? "the syndicate's" : "your")} leave");
            }
            t.Last = Now; if (law == "" || Now - t.Since < TrespassGrace || t.Fined >= 0 && Now - t.Fined < TrespassEvery) continue; t.Fined = Now;
            Book(p, law, where, $"{Civ.Of(law).Short[..1].ToUpper()}{Civ.Of(law).Short[1..]} ground patrol", $"trespassing on {where}", TrespassFine, TrespassRep); Owners($"{p.Name} has been fined for trespassing on {where}");
        }
        Enter(StarSystem.Home);
    }
    /// <summary>The owner of a base gives somebody leave to come onto it, or takes it back.</summary>
    void GiveLeave(Player p, string arg, bool on)
    {
        var a = arg.Split(':'); if (a.Length != 2 || !int.TryParse(a[0], out int id) || Modules.FirstOrDefault(m => m.Id == id && m.Kind == "core") is not { } core || !Keeps(p, core.Owner) || Who(a[1]) is not { } q || q == p) return;
        if (on ? core.Allow.Add(q.Id) : core.Allow.Remove(q.Id)) Tell(q, on ? $"{p.Name} gives you leave to come onto {core.Name}" : $"{p.Name} no longer gives you leave to come onto {core.Name}");
    }
}
