namespace ColdBlack.Sim;

/// <summary>A lasting group of players: a name, its owner and members with their roles, the players asked to join, the places its members have marked on everybody's chart, and its treasury with the ledger every member can read (sim/Treasury.cs).</summary>
public partial class Syndicate
{
    public string Id = "", Name = ""; public double Founded;
    /// <summary>The owner (who founded it, or took the place over), holding every permission (<see cref="Perm.All"/>), and the member they named to take over after them, or empty.</summary>
    public string Owner = "", Heir = "";
    /// <summary>The owner's settings: who each of <see cref="World.Settings"/> reaches (<see cref="Level"/>), by its key.</summary>
    public Dictionary<string, int> Levels = World.StartLevels();
    public List<SynMember> Members = new();
    /// <summary>Players asked to join, by id: each may accept or decline.</summary>
    public List<string> Asked = new();
    public List<Ping> Pings = new(); public int NextPing = 1;
    /// <summary>The roles members can be given: the Treasurer (<see cref="SynRole.Defaults"/>); custom ones can be added later from the same flags.</summary>
    public List<SynRole> Roles = SynRole.Defaults();
    /// <summary>The treasury, credits; the most a Treasurer may pay out in a day on their own; payouts over this need a second signature; what Treasurers' payouts must leave in it; whether syndicate bases' supplies are paid from it.</summary>
    public long Treasury; public int DayLimit = World.DayLimitStart, CoSign = World.CoSignStart, Reserve; public bool Supplies = true;
    /// <summary>Every movement of the treasury and every handover of a base, newest last, the last <see cref="World.LedgerMost"/> kept.</summary>
    public List<SynEntry> Ledger = new(); public int NextEntry = 1;
    /// <summary>Payouts waiting for a second signature.</summary>
    public List<Payout> Payouts = new();
    /// <summary>What each Treasurer has paid out in the last day, for their limit.</summary>
    public List<SynSpend> Spent = new();
    /// <summary>What each member has put in, less what they have been paid out of it: how the treasury is split if the syndicate is dissolved.</summary>
    public Dictionary<string, long> Given = new();
    /// <summary>Members' bases offered to the syndicate, waiting for the owner (or whoever the owner lets).</summary>
    public List<BaseOffer> Offers = new();
}
/// <summary>One member: who, the roles they hold (ids of <see cref="Syndicate.Roles"/>), and since when.</summary>
public class SynMember { public string Id = ""; public List<string> Roles = new(); public double Since; }
/// <summary>A place a member has marked on every member's chart for a while: a star (Place empty) or a place in that star's system. A Navigator's waypoint lasts a week (Keep).</summary>
public class Ping { public int Id; public string By = "", Sys = "", Place = "", Name = ""; public double Until; public bool Keep; /* a kept waypoint never runs out */ }
/// <summary>How the existing roster shows a member. Roles replaced ranks: Founder is the owner, Officer anybody who holds a role (a Treasurer) (<see cref="World.TierOf"/>).</summary>
public static class Rank
{
    public const int Member = 0, Officer = 1, Founder = 2;
    public static string Name(int r) => r switch { Founder => "owner", Officer => "treasurer", _ => "member" };
}
/// <summary>What a syndicate's transponder network knows of one member: whether their game is on, and where they and their ship are.</summary>
public class Mate
{
    public string Id = "", Name = "", Sys = "", SysName = "", Place = "", PlaceId = "", Ship = "", ShipName = ""; public bool Online;
    /// <summary>Founder, officer or member, as <see cref="World.TierOf"/>; the ids of the roles they hold; and every permission flag they have.</summary>
    public int Rank, Perms; public List<string> Roles = new();
    /// <summary>They let their syndicate aboard their ships and machines.</summary>
    public bool Lets;
    /// <summary>See <see cref="MateState"/>.</summary>
    public int State;
    /// <summary>Where they are in their system, for the system map: only filled in for somebody in the viewer's system.</summary>
    public D3 Pos;
}
public static class MateState
{
    public const int Docked = 1, Landed = 2, Flying = 3, Cruising = 4, Jumping = 5, Ground = 6, Station = 7, Space = 8;
    public static string Say(int s) => s switch { Docked => "docked at", Landed => "landed at", Flying => "flying near", Cruising => "in supercruise near", Jumping => "between the stars, bound for", Ground => "on the ground at", Station => "aboard", Space => "out in space near", _ => "last seen at" };
}
/// <summary>An invitation: to a syndicate, or to a convoy. For a syndicate also how many members it has, when it was founded and its emblem, for the invitation's card.</summary>
public class SynAsk { public string Id = "", Name = "", By = ""; public int Members; public double Founded; public Emblem? Emblem; }
/// <summary>Everything one player is told about their syndicate and convoy: what the transponder network knows, and nothing about anybody else.</summary>
public class SynView
{
    public Syndicate? Syn; public List<Mate> Mates = new(); public List<SynAsk> Asks = new();
    public Convoy? Convoy; public List<SynAsk> ConvoyAsks = new();
    /// <summary>Stations where a member is, where a new player may still have the tow let them go: see <see cref="World.Starts"/>.</summary>
    public List<SynAsk> Starts = new();
    /// <summary>The syndicate's bases, wherever they are: modules are only sent to games in sight of them.</summary>
    public List<SynBase> Bases = new();
}

public partial class Player
{
    /// <summary>Their syndicate counts as crew: its members may come aboard and use their ships, rovers and machines, and build at their bases.</summary>
    public bool SynCrew;
    /// <summary>The station a new player chose to start at instead of the first one, or empty: a start is chosen once.</summary>
    public string Start = "";
    /// <summary>The next base core they set down is founded for their syndicate, not for themselves.</summary>
    public bool SynFound;
}

/// <summary>Syndicates: lasting groups of players with ranks, a roster with where everybody is, a radio channel, pings on the chart, a course to a member, sharing ships and bases, and a start beside a member for a new player.</summary>
public partial class World
{
    public List<Syndicate> Syndicates = new();
    /// <summary>On a copy: what the server said about the player's own syndicate.</summary>
    public SynView? SynSeen;
    public const int MaxMembers = 64, MaxSyndicates = 2000, PingsEach = 3, PingsMost = 12;
    /// <summary>How long a ping stays on the chart, seconds.</summary>
    public const double PingLife = 600; public const int WaypointsMost = 20, WaypointName = 32;
    Dictionary<string, Syndicate>? _synBy, _synId;
    /// <summary>The syndicate a player is in, or null.</summary>
    public Syndicate? SynOf(string id) { if (_synBy == null) { _synBy = new(); _synId = new(); foreach (var y in Syndicates) { _synId[y.Id] = y; foreach (var m in y.Members) _synBy[m.Id] = y; } } return _synBy.GetValueOrDefault(id); }
    void Resyn() { _synBy = null; _synId = null; }
    /// <summary>Two players in the same syndicate.</summary>
    public bool Mates(string a, string b) => a != b && SynOf(a) is { } y && SynOf(b) == y;
    /// <summary>Whether somebody counts as the owner's crew: named crew, or a syndicate mate when the owner lets their syndicate aboard. Never the rules of the server.</summary>
    public bool CrewOf(Player p, string owner) => p.Id != owner && Who(owner) is { } o && (o.Crew.Contains(p.Id) || o.SynCrew && Mates(o.Id, p.Id));
    /// <summary>The syndicate with this id (a syndicate owns bases under its id), or null. On a copy, only the player's own is known.</summary>
    public Syndicate? SynById(string id) { if (id.Length < 2 || id[0] != 'y') return null; SynOf(""); return _synId!.GetValueOrDefault(id); }
    /// <summary>Whether an owner is a syndicate rather than a player.</summary>
    public bool IsSyn(string owner) => SynById(owner) != null;
    /// <summary>Whether a player is a member of the syndicate with this id.</summary>
    public bool MemberOf(Player p, string synId) => SynOf(p.Id) is { } y && y.Id == synId;
    /// <summary>What this player's game is told about their syndicate and convoy; on a copy, what it was told.</summary>
    public SynView SynFor(Player p) => Mirror ? SynSeen ?? new() : ViewFor(p);
    /// <summary>On a copy: takes up what the server says, so permissions and courses read the same here.</summary>
    public void TakeSyn(SynView v)
    {
        SynSeen = v; Syndicates = v.Syn == null ? new() : new() { v.Syn }; Convoys = v.Convoy == null ? new() : new() { v.Convoy }; Resyn();
        foreach (var m in v.Mates) if (Who(m.Id) is { } q && q.Id != Viewer) q.SynCrew = m.Lets;
    }

    /// <summary>A name for a syndicate that fits on a label.</summary>
    public static string SynName(string s) => new string((s ?? "").Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '\'' or '.' or '&').Take(32).ToArray()).Trim();
    void SynCmd(Player p, CSyn c)
    {
        var y = SynOf(p.Id);
        switch (c.What)
        {
            case "found":
                {
                    if (y != null) { Tell(p, "You are in a syndicate already. Leave it first"); return; } var name = SynName(c.S); if (name.Length < 2) { Tell(p, "A syndicate needs a name"); return; }
                    if (Syndicates.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))) { Tell(p, $"There is a syndicate called {name} already"); return; } if (Syndicates.Count >= MaxSyndicates) return;
                    int n = 1; while (Syndicates.Any(x => x.Id == "y" + n) || Modules.Any(m => m.Owner == "y" + n) || Rigs.Any(r => r.Owner == "y" + n)) n++;   /* never an id a dissolved syndicate's things could still carry */
                    var s = new Syndicate { Id = "y" + n, Name = name, Founded = Now, Owner = p.Id, Emblem = Emblems.Default(name) }; s.Members.Add(new() { Id = p.Id, Since = Now }); Syndicates.Add(s); foreach (var x in Syndicates) x.Asked.Remove(p.Id); Resyn();
                    Tell(p, $"{name} founded. You are its owner"); break;
                }
            case "invite":
                {
                    if (y == null || !Can(y, p.Id, Perm.Invite) || Who(c.Id) is not { } q || q == p) return; if (SynOf(q.Id) != null) { Tell(p, $"{q.Name} is in a syndicate already"); return; } if (y.Asked.Contains(q.Id)) return;
                    if (y.Asked.Count >= 32) y.Asked.RemoveAt(0); y.Asked.Add(q.Id); Tell(q, $"{p.Name} invites you to join the syndicate {y.Name}"); Tell(p, $"{q.Name} is invited to {y.Name}"); break;
                }
            case "accept":
                {
                    var j = Syndicates.FirstOrDefault(x => x.Id == c.Id); if (j == null || !j.Asked.Contains(p.Id) || y != null) return; if (j.Members.Count >= MaxMembers) { Tell(p, $"{j.Name} is full"); return; }
                    foreach (var x in Syndicates) x.Asked.Remove(p.Id); Shift(j, () => { j.Members.Add(new() { Id = p.Id, Since = Now }); Resyn(); }); SynRadio(j, $"{p.Name} joined the syndicate"); break;
                }
            case "decline": Syndicates.FirstOrDefault(x => x.Id == c.Id)?.Asked.Remove(p.Id); break;
            case "leave": if (y != null) { Tell(p, $"You left {y.Name}"); Leave(y, p.Id, $"{p.Name} left the syndicate"); } break;
            case "remove":
                {
                    var t = y?.Members.FirstOrDefault(m => m.Id == c.Id); if (t == null || t.Id == p.Id || t.Id == y!.Owner || !Can(y, p.Id, Perm.Remove) || t.Roles.Count > 0 && y.Owner != p.Id) return;   /* only the owner removes somebody who holds a role */
                    if (Who(t.Id) is { } q) Tell(q, $"{p.Name} removed you from {y.Name}"); Leave(y, t.Id, $"{p.Name} removed {Who(t.Id)?.Name ?? "a member"} from the syndicate"); break;
                }
            case "rank": SetRank(p, y, c.Id, c.N); break;
            case "role": SetRole(p, y, c.Id, c.S, c.N != 0); break;
            case "heir": SetHeir(p, y, c.Id); break;
            case "level": SetLevel(p, y, c.S, c.N); break;
            case "owner": case "founder": if (y != null && y.Owner == p.Id && c.Id != p.Id && y.Members.Any(m => m.Id == c.Id)) Crown(y, c.Id, $"{p.Name} handed the owner's place over"); break;
            case "dissolve": if (y != null && y.Owner == p.Id && c.S == "yes") Dissolve(y, $"{p.Name} dissolved the syndicate"); break;
            case "share": p.SynCrew = c.N != 0; Tell(p, p.SynCrew ? "Your syndicate may come aboard and use your ships, rovers and machines, and build at your bases" : "Only your crew may use your ships and machines now"); break;
            case "say": SynChat(p, c.S); break;
            case "emblem": SetEmblem(p, y, c.S); break;   /* sim/Emblems.cs */
            case "ping": Mark(p, y, c.Id, false); break;
            case "waypoint": if (y != null && Can(y, p.Id, Perm.Marks)) Mark(p, y, c.Id, true, c.S); break;
            case "unmark": Unmark(p, y, c.N); break;
            case "course": CourseToMate(p, c.Id); break;
            case "start": StartAt(p, c.Id); break;
            case "pay": SetShare(p, c.Id, c.N); break;
            case "deposit": case "payout": case "approve": case "deny": case "limit": case "cosign": case "reserve": case "supplies": TreasuryCmd(p, y, c); break;
            case "hand": case "takebase": case "nobase": case "baseout": case "basefor": BaseCmd(p, y, c); break;
            default: ConvoyCmd(p, c); break;
        }
    }
    /// <summary>Takes a member out. An owner leaving hands over to the next in line (<see cref="NextOwner"/>); the last one out dissolves the syndicate. What they put in the treasury stays in it, and so do the syndicate's bases, whoever built them.</summary>
    void Leave(Syndicate y, string id, string why)
    {
        var m = y.Members.FirstOrDefault(x => x.Id == id); if (m == null) return; if (y.Members.Count == 1) { Dissolve(y, why); return; }
        var next = y.Owner == id ? NextOwner(y, id) : null;
        Shift(y, () => { y.Members.Remove(m); y.Pings.RemoveAll(g => g.By == (Who(id)?.Name ?? "")); y.Given.Remove(id); y.Payouts.RemoveAll(a => a.To == id || a.By == id); y.Offers.RemoveAll(o => o.By == id); if (y.Heir == id) y.Heir = ""; Resyn(); });
        if (Who(id) is { } q) q.SynFound = false; SynRadio(y, why); if (next != null) Crown(y, next.Id, $"{Who(id)?.Name ?? "The owner"} left");
    }
    /// <summary>A line on the syndicate's radio: every member online hears it.</summary>
    void SynRadio(Syndicate y, string t) { foreach (var m in y.Members) if (Who(m.Id) is { Online: true } q) Event("chat", q.Id, -1, $"{y.Name}\n{t}"); }
    /// <summary>The syndicate's own channel: only its members hear it.</summary>
    void SynChat(Player p, string text)
    {
        text = new string((text ?? "").Where(c => !char.IsControl(c)).Take(MaxChat).ToArray()).Trim(); if (text == "") return;
        if (SynOf(p.Id) is not { } y) { Tell(p, "You are not in a syndicate"); return; } foreach (var m in y.Members) if (Who(m.Id) is { Online: true } q) Event("chat", q.Id, q == p ? 2 : -1, $"{p.Name} ({y.Name})\n{text}");
    }
    /// <summary>Puts a place on every member's chart for <see cref="PingLife"/>, or a waypoint that stays until somebody deletes it, under the name its setter gave (the place's own name if none): a star by its id, or a place in the player's own system. A full list of waypoints refuses a new one rather than drop one.</summary>
    void Mark(Player p, Syndicate? y, string id, bool keep, string name = "")
    {
        if (y == null) return; Ping g;
        if (Stars.Get(id) is { } star) g = new() { By = p.Name, Sys = star.Id, Name = star.Name };
        else if (Targets().FirstOrDefault(t => t.id == id) is { id: not null } t) g = new() { By = p.Name, Sys = SysHere, Place = t.id, Name = t.name };
        else return;
        if (keep && y.Pings.Count(x => x.Keep) >= WaypointsMost) { Tell(p, $"{WaypointsMost} waypoints are set: delete one first"); return; }
        name = new string((name ?? "").Where(c => !char.IsControl(c)).Take(WaypointName).ToArray()).Trim(); if (keep && name != "") g.Name = name;
        g.Id = y.NextPing++; g.Keep = keep; g.Until = keep ? 0 : Now + PingLife;
        if (!keep) { var mine = y.Pings.Where(x => x.By == p.Name && !x.Keep).ToList(); if (mine.Count >= PingsEach) y.Pings.Remove(mine[0]); var brief = y.Pings.Where(x => !x.Keep).ToList(); if (brief.Count >= PingsMost) y.Pings.Remove(brief[0]); }
        y.Pings.Add(g); SynRadio(y, $"{p.Name} {(keep ? "set a waypoint at" : "marked")} {g.Name}{(g.Place == "" ? "" : $", {StarOf(g.Sys).Name} system")}");
    }
    /// <summary>Takes a mark off the chart: one's own, or anybody's for a Navigator.</summary>
    void Unmark(Player p, Syndicate? y, int id)
    {
        if (y?.Pings.FirstOrDefault(g => g.Id == id) is not { } g || g.By != p.Name && !Can(y, p.Id, Perm.Marks)) return; y.Pings.Remove(g); if (g.By != p.Name) SynRadio(y, $"{p.Name} took {g.By}'s mark at {g.Name} off the chart");
    }

    /// <summary>Where a member is as their ship's transponder and the network's stations know it.</summary>
    Mate MateOf(SynMember m, Player viewer)
    {
        var q = Who(m.Id); var y = SynOf(m.Id); var t = new Mate { Id = m.Id, Rank = y == null ? 0 : TierOf(y, m.Id), Perms = y == null ? 0 : PermsOf(y, m.Id), Roles = m.Roles.ToList(), Name = q?.Name ?? "?" }; if (q == null) return t; t.Online = q.Online; t.Lets = q.SynCrew; t.Sys = SysOf(q); t.SysName = StarOf(t.Sys).Name;
        var mine = Mine(q); if (mine != null) { t.Ship = mine.Id; t.ShipName = mine.Name; }
        if (Ship_(q.Frame) is { } s)
        {
            if (s.Jumping == 2) { t.State = MateState.Jumping; t.Place = StarOf(s.JumpHop).Name; t.Sys = s.JumpHop; t.SysName = t.Place; }
            else if (s.Landed) { t.State = MateState.Landed; t.PlaceId = s.LandedAt; t.Place = GroundName(s.LandedAt); }
            else { t.State = s.Super == Sc.On ? MateState.Cruising : MateState.Flying; t.Place = s.Ref; t.PlaceId = s.Id; }
            if (s != mine) { t.Ship = s.Id; t.ShipName = s.Name; }
        }
        else if (Site(q.Frame) is { } st) { bool docked = mine is { Dock: DockState.Docked } d && d.DockedAt == st.Id; t.State = docked ? MateState.Docked : st.Def == "station" ? MateState.Station : MateState.Space; t.Place = st.Name; t.PlaceId = st.Id; }
        else if (IsGround(q.Frame)) { t.State = MateState.Ground; t.PlaceId = q.Frame; t.Place = GroundName(q.Frame); }
        if (t.Sys == SysHere && SysOf(viewer) == SysHere && q.Frame != "" && t.State != MateState.Jumping) { var (fp, _, fr, _) = FramePose(q.Frame); t.Pos = fp + fr * q.Pos; }
        return t;
    }
    /// <summary>The name of a place on the ground, as far as the network knows it here: the place if it is charted in this system, else the world it is on.</summary>
    string GroundName(string id)
    {
        if (GroundSys(id) == SysHere && PlaceOf(id) is { } pl) return pl.Name; var f = id.TrimStart('@'); int c = f.IndexOf(':'); if (c >= 0) f = f[(c + 1)..]; int u = f.IndexOf('_');
        return u > 0 && int.TryParse(f[..u], out int b) && Systems.TryGetValue(GroundSys(id), out var x) && b > 0 && b < x.Sys.Bodies.Count ? x.Sys.Bodies[b].Name : "the ground";
    }
    /// <summary>What the server tells a player about their syndicate and convoy.</summary>
    public SynView ViewFor(Player p)
    {
        var v = new SynView(); var y = SynOf(p.Id);
        foreach (var x in Syndicates) if (x.Asked.Contains(p.Id)) v.Asks.Add(new() { Id = x.Id, Name = x.Name, By = Who(x.Owner)?.Name ?? "", Members = x.Members.Count, Founded = x.Founded, Emblem = Emblems.Copy(x.Emblem) });
        if (y != null) { v.Syn = y; foreach (var m in y.Members.OrderByDescending(m => TierOf(y, m.Id)).ThenBy(m => m.Since)) v.Mates.Add(MateOf(m, p)); v.Bases = SynBases(y); }
        if (Mine(p) is { } s) v.Convoy = ConvoyOf(s); foreach (var c in Convoys) if (c.Asked.Contains(p.Id)) v.ConvoyAsks.Add(new() { Id = c.Id, Name = Who(c.Lead)?.Name ?? "", By = Ship_(c.Ships.FirstOrDefault() ?? "")?.Name ?? "" });
        v.Starts = Starts(p); return v;
    }

    /// <summary>The member's system for a jump course; in the same system, their station or place as the target, or their ship to follow (autopilot follow).</summary>
    void CourseToMate(Player p, string id)
    {
        var q = Who(id); var ship = RoomOf(p).ship ?? ShipAt(p) ?? Mine(p); if (q == null || q == p || ship == null || !May(p, ship.Owner) || !(Mates(p.Id, q.Id) || SameConvoy(p, q))) return;
        var m = MateOf(new() { Id = q.Id }, p); if (m.State == MateState.Jumping) { Tell(p, $"{q.Name} is between the stars"); return; }
        if (m.Sys != ship.SysId) { ship.SetJump(m.Sys); Say(ship, $"Jump course set for {m.SysName}, where {q.Name} is"); return; }
        if (ship.SysId != SysHere) return; var their = Ship_(m.PlaceId);
        if (their != null && their != ship && !their.Landed) { ship.Follow = their.Id; var near = Nearest(their.Pos, 40000); if (near != null) { ship.Target = near.Id; ship.Cleared = false; } Say(ship, $"{q.Name}'s {their.Name} is the one to follow. Autopilot follow flies her there"); return; }
        if (Targets().Any(t => t.id == m.PlaceId)) { ship.Target = m.PlaceId; ship.Cleared = false; if (ship.Autopilot == 2) ship.Autopilot = 0; Say(ship, $"Course set for {m.Place}, where {q.Name} is"); }
        else if (IsGround(m.PlaceId) && GroundBody(m.PlaceId) is >= 0 and var b) { ship.Target = Sys.Ref(Sys.Bodies[b]); Say(ship, $"Course set for {Sys.Bodies[b].Name}: {q.Name} is on its ground at a place not yet charted"); }
        else Tell(p, $"{q.Name} is aboard this ship");
    }

    /// <summary>A new player may have the tow let them go short of a station where a member of a syndicate they belong to or are asked to is, instead of the first one: once, before they have docked anywhere, aboard their own ship. The loan is then that station's.</summary>
    public List<SynAsk> Starts(Player p)
    {
        var l = new List<SynAsk>(); if (p.Start != "" || p.Loan.Shown.Contains("dock") || Now - p.Joined > 4 * 3600 || Mine(p) is not { Dock: DockState.Free, Landed: false, Jumping: 0 } s || p.Frame != s.Id) return l;
        foreach (var y in Syndicates) if (y.Members.Any(m => m.Id == p.Id) || y.Asked.Contains(p.Id)) foreach (var m in y.Members)
            {
                if (m.Id == p.Id || Who(m.Id) is not { } q) continue; var st = StationOf(q); if (st == null || Site(st) is not { Ground: "" } site || l.Any(x => x.Id == st) || st == p.Loan.Station) continue; l.Add(new() { Id = st, Name = $"{site.Name}, {StarOf(StarSystem.SystemOf(st)).Name}", By = q.Name });
            }
        return l;
    }
    void StartAt(Player p, string station)
    {
        if (Starts(p).FirstOrDefault(x => x.Id == station) is not { } a || Mine(p) is not { } s || Site(station) is not { } st) return; var sys = StarSystem.SystemOf(station);
        Enter(sys); s.SysId = sys; if (!s.Been.Contains(sys)) s.Been.Add(sys); _grav.Remove(s.Id); var (pos, vel) = SiteAt(st, Now); var at = new D3(900, 1700, 3600);
        for (int i = 0; i < 400; i++) { at = Quat.Axis(D3.Up, i * 2.399963) * new D3(900, 1700, 3600 + i * 6); if (!Ships.Any(o => o != s && o.SysId == sys && !o.Destroyed && o.Dock == DockState.Free && (o.Pos - pos - at).Length < 200)) break; }
        s.Pos = pos + at; s.Vel = s.RefVel = vel; s.Rot = Quat.Look(pos - s.Pos, D3.Up) * Quat.Axis(D3.Up, 0.5); s.Target = st.Id; s.Super = Sc.Off; s.Autopilot = 0; s.Throttle = 0; s.AngVel = D3.Zero;
        p.Start = station; p.Loan.Station = station; if (st.Companies.Length > 0) p.Loan.Lender = st.Companies[0]; Charted.Add(station); s.Note(Now, $"Tow re-routed to {st.Name}"); Tidy();
        Tell(p, $"Ansel Freight re-routed the tow: you were let go short of {st.Name}, where {a.By} is. The loan is held there now");
    }
    /// <summary>Once a second: pings that have run out come off the chart.</summary>
    void Pings() { foreach (var y in Syndicates) { y.Pings.RemoveAll(g => !g.Keep && g.Until < Now); y.Payouts.RemoveAll(a => a.Until < Now); y.Offers.RemoveAll(o => o.Until < Now); y.Spent.RemoveAll(x => x.At < Now - 86400); } Successions(); }
}

public partial class SaveData
{
    /// <summary>Null in saves from before there were syndicates and convoys.</summary>
    public List<Syndicate>? Syndicates; public List<Convoy>? Convoys;
}

public partial class World
{
    /// <summary>Once a tick, after every ship has moved: convoys jump together, followers ride in formation; twice a second, who is aboard which ship; once a second, old pings come off the chart.</summary>
    void Together() { ConvoyStep(); Tether(); if (Mirror) return; Departures(); if (_scan % 30 == 0) Crews(); if (_scan % 60 == 0) Pings(); }
}
