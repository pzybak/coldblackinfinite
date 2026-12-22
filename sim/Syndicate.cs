namespace ColdBlack.Sim;

/// <summary>A lasting group of players: a name, its members with their ranks, the players asked to join, and the places its members have marked on everybody's chart.</summary>
public class Syndicate
{
    public string Id = "", Name = ""; public double Founded;
    public List<SynMember> Members = new();
    /// <summary>Players asked to join, by id: each may accept or decline.</summary>
    public List<string> Asked = new();
    public List<Ping> Pings = new();
}
/// <summary>One member: who, their rank (see <see cref="Rank"/>) and since when.</summary>
public class SynMember { public string Id = ""; public int Rank; public double Since; }
/// <summary>A place a member has marked on every member's chart for a while: a star (Place empty) or a place in that star's system.</summary>
public class Ping { public string By = "", Sys = "", Place = "", Name = ""; public double Until; }
/// <summary>A syndicate's ranks. Officers invite and remove members; the founder also sets ranks.</summary>
public static class Rank
{
    public const int Member = 0, Officer = 1, Founder = 2;
    public static string Name(int r) => r switch { Founder => "founder", Officer => "officer", _ => "member" };
}
/// <summary>What a syndicate's transponder network knows of one member: whether their game is on, and where they and their ship are.</summary>
public class Mate
{
    public string Id = "", Name = "", Sys = "", SysName = "", Place = "", PlaceId = "", Ship = "", ShipName = ""; public int Rank; public bool Online;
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
/// <summary>An invitation: to a syndicate, or to a convoy.</summary>
public class SynAsk { public string Id = "", Name = "", By = ""; }
/// <summary>Everything one player is told about their syndicate and convoy: what the transponder network knows, and nothing about anybody else.</summary>
public class SynView
{
    public Syndicate? Syn; public List<Mate> Mates = new(); public List<SynAsk> Asks = new();
    public Convoy? Convoy; public List<SynAsk> ConvoyAsks = new();
    /// <summary>Stations where a member is, where a new player may still have the tow let them go: see <see cref="World.Starts"/>.</summary>
    public List<SynAsk> Starts = new();
}

public partial class Player
{
    /// <summary>Their syndicate counts as crew: its members may come aboard and use their ships, rovers and machines, and build at their bases.</summary>
    public bool SynCrew;
    /// <summary>The station a new player chose to start at instead of the first one, or empty: a start is chosen once.</summary>
    public string Start = "";
}

/// <summary>Syndicates: lasting groups of players with ranks, a roster with where everybody is, a radio channel, pings on the chart, a course to a member, sharing ships and bases, and a start beside a member for a new player.</summary>
public partial class World
{
    public List<Syndicate> Syndicates = new();
    /// <summary>On a copy: what the server said about the player's own syndicate.</summary>
    public SynView? SynSeen;
    public const int MaxMembers = 64, MaxSyndicates = 2000, PingsEach = 3, PingsMost = 12;
    /// <summary>How long a ping stays on the chart, seconds.</summary>
    public const double PingLife = 600;
    Dictionary<string, Syndicate>? _synBy;
    /// <summary>The syndicate a player is in, or null.</summary>
    public Syndicate? SynOf(string id) { if (_synBy == null) { _synBy = new(); foreach (var y in Syndicates) foreach (var m in y.Members) _synBy[m.Id] = y; } return _synBy.GetValueOrDefault(id); }
    void Resyn() => _synBy = null;
    /// <summary>Two players in the same syndicate.</summary>
    public bool Mates(string a, string b) => a != b && SynOf(a) is { } y && SynOf(b) == y;
    /// <summary>Whether somebody counts as the owner's crew: named crew, or a syndicate mate when the owner lets their syndicate aboard. Never the rules of the server.</summary>
    public bool CrewOf(Player p, string owner) => p.Id != owner && Who(owner) is { } o && (o.Crew.Contains(p.Id) || o.SynCrew && Mates(o.Id, p.Id));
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
        var y = SynOf(p.Id); var me = y?.Members.FirstOrDefault(m => m.Id == p.Id);
        switch (c.What)
        {
            case "found":
                {
                    if (y != null) { Tell(p, "You are in a syndicate already. Leave it first"); return; } var name = SynName(c.S); if (name.Length < 2) { Tell(p, "A syndicate needs a name"); return; }
                    if (Syndicates.Any(x => string.Equals(x.Name, name, StringComparison.OrdinalIgnoreCase))) { Tell(p, $"There is a syndicate called {name} already"); return; } if (Syndicates.Count >= MaxSyndicates) return;
                    int n = 1; while (Syndicates.Any(x => x.Id == "y" + n)) n++; var s = new Syndicate { Id = "y" + n, Name = name, Founded = Now }; s.Members.Add(new() { Id = p.Id, Rank = Rank.Founder, Since = Now }); Syndicates.Add(s); foreach (var x in Syndicates) x.Asked.Remove(p.Id); Resyn();
                    Tell(p, $"{name} founded. You are its founder"); break;
                }
            case "invite":
                {
                    if (y == null || me!.Rank < Rank.Officer || Who(c.Id) is not { } q || q == p) return; if (SynOf(q.Id) != null) { Tell(p, $"{q.Name} is in a syndicate already"); return; } if (y.Asked.Contains(q.Id)) return;
                    if (y.Asked.Count >= 32) y.Asked.RemoveAt(0); y.Asked.Add(q.Id); Tell(q, $"{p.Name} invites you to join the syndicate {y.Name}"); Tell(p, $"{q.Name} is invited to {y.Name}"); break;
                }
            case "accept":
                {
                    var j = Syndicates.FirstOrDefault(x => x.Id == c.Id); if (j == null || !j.Asked.Contains(p.Id) || y != null) return; if (j.Members.Count >= MaxMembers) { Tell(p, $"{j.Name} is full"); return; }
                    foreach (var x in Syndicates) x.Asked.Remove(p.Id); j.Members.Add(new() { Id = p.Id, Rank = Rank.Member, Since = Now }); Resyn(); SynRadio(j, $"{p.Name} joined the syndicate"); break;
                }
            case "decline": Syndicates.FirstOrDefault(x => x.Id == c.Id)?.Asked.Remove(p.Id); break;
            case "leave": if (y != null) { Leave(y, p.Id); SynRadio(y, $"{p.Name} left the syndicate"); Tell(p, $"You left {y.Name}"); } break;
            case "remove":
                {
                    var t = y?.Members.FirstOrDefault(m => m.Id == c.Id); if (t == null || t == me || t.Rank >= me!.Rank || me.Rank < Rank.Officer) return; Leave(y!, t.Id);
                    SynRadio(y!, $"{p.Name} removed {Who(t.Id)?.Name ?? "a member"} from the syndicate"); if (Who(t.Id) is { } q) Tell(q, $"{p.Name} removed you from {y!.Name}"); break;
                }
            case "rank":
                {
                    var t = y?.Members.FirstOrDefault(m => m.Id == c.Id); if (t == null || t == me || me!.Rank != Rank.Founder || c.N is < Rank.Member or > Rank.Founder) return;
                    if (c.N == Rank.Founder) me.Rank = Rank.Officer; t.Rank = c.N; SynRadio(y!, $"{Who(t.Id)?.Name ?? "A member"} is now {(c.N == Rank.Founder ? "the founder" : c.N == Rank.Officer ? "an officer" : "a member")}"); break;
                }
            case "share": p.SynCrew = c.N != 0; Tell(p, p.SynCrew ? "Your syndicate may come aboard and use your ships, rovers and machines, and build at your bases" : "Only your crew may use your ships and machines now"); break;
            case "say": SynChat(p, c.S); break;
            case "ping": Mark(p, y, c.Id); break;
            case "course": CourseToMate(p, c.Id); break;
            case "start": StartAt(p, c.Id); break;
            case "pay": SetShare(p, c.Id, c.N); break;
            default: ConvoyCmd(p, c); break;
        }
    }
    /// <summary>Takes a member out. A founder leaving hands over to the highest rank and longest standing; the last one out closes the syndicate.</summary>
    void Leave(Syndicate y, string id)
    {
        var m = y.Members.FirstOrDefault(x => x.Id == id); if (m == null) return; y.Members.Remove(m); y.Pings.RemoveAll(g => g.By == (Who(id)?.Name ?? "")); Resyn();
        if (y.Members.Count == 0) { Syndicates.Remove(y); return; }
        if (m.Rank == Rank.Founder) { var next = y.Members.OrderByDescending(x => x.Rank).ThenBy(x => x.Since).First(); next.Rank = Rank.Founder; SynRadio(y, $"{Who(next.Id)?.Name ?? "A member"} is now the founder"); }
    }
    /// <summary>A line on the syndicate's radio: every member online hears it.</summary>
    void SynRadio(Syndicate y, string t) { foreach (var m in y.Members) if (Who(m.Id) is { Online: true } q) Event("chat", q.Id, -1, $"{y.Name}\n{t}"); }
    /// <summary>The syndicate's own channel: only its members hear it.</summary>
    void SynChat(Player p, string text)
    {
        text = new string((text ?? "").Where(c => !char.IsControl(c)).Take(MaxChat).ToArray()).Trim(); if (text == "") return;
        if (SynOf(p.Id) is not { } y) { Tell(p, "You are not in a syndicate"); return; } foreach (var m in y.Members) if (Who(m.Id) is { Online: true } q) Event("chat", q.Id, q == p ? 2 : -1, $"{p.Name} ({y.Name})\n{text}");
    }
    /// <summary>Puts a place on every member's chart for <see cref="PingLife"/>: a star by its id, or a place in the player's own system.</summary>
    void Mark(Player p, Syndicate? y, string id)
    {
        if (y == null) return; Ping g;
        if (Stars.Get(id) is { } star) g = new() { By = p.Name, Sys = star.Id, Name = star.Name };
        else if (Targets().FirstOrDefault(t => t.id == id) is { id: not null } t) g = new() { By = p.Name, Sys = SysHere, Place = t.id, Name = t.name };
        else return;
        g.Until = Now + PingLife; var mine = y.Pings.Where(x => x.By == p.Name).ToList(); if (mine.Count >= PingsEach) y.Pings.Remove(mine[0]); if (y.Pings.Count >= PingsMost) y.Pings.RemoveAt(0); y.Pings.Add(g);
        SynRadio(y, $"{p.Name} marked {g.Name}{(g.Place == "" ? "" : $", {StarOf(g.Sys).Name} system")}");
    }

    /// <summary>Where a member is as their ship's transponder and the network's stations know it.</summary>
    Mate MateOf(SynMember m, Player viewer)
    {
        var q = Who(m.Id); var t = new Mate { Id = m.Id, Rank = m.Rank, Name = q?.Name ?? "?" }; if (q == null) return t; t.Online = q.Online; t.Lets = q.SynCrew; t.Sys = SysOf(q); t.SysName = StarOf(t.Sys).Name;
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
        foreach (var x in Syndicates) if (x.Asked.Contains(p.Id)) v.Asks.Add(new() { Id = x.Id, Name = x.Name, By = Who(x.Members.FirstOrDefault(m => m.Rank == Rank.Founder)?.Id ?? "")?.Name ?? "" });
        if (y != null) { v.Syn = y; foreach (var m in y.Members.OrderByDescending(m => m.Rank).ThenBy(m => m.Since)) v.Mates.Add(MateOf(m, p)); }
        if (Mine(p) is { } s) v.Convoy = ConvoyOf(s); foreach (var c in Convoys) if (c.Asked.Contains(p.Id)) v.ConvoyAsks.Add(new() { Id = c.Id, Name = Who(c.Lead)?.Name ?? "", By = Ship_(c.Ships.FirstOrDefault() ?? "")?.Name ?? "" });
        v.Starts = Starts(p); return v;
    }

    /// <summary>The member's system for a jump course; in the same system, their station or place as the target, or their ship to follow (autopilot follow).</summary>
    void CourseToMate(Player p, string id)
    {
        var q = Who(id); var ship = RoomOf(p).ship ?? ShipAt(p) ?? Mine(p); if (q == null || q == p || ship == null || !May(p, ship.Owner) || !(Mates(p.Id, q.Id) || SameConvoy(p, q))) return;
        var m = MateOf(new() { Id = q.Id }, p); if (m.State == MateState.Jumping) { Tell(p, $"{q.Name} is between the stars"); return; }
        if (m.Sys != ship.SysId) { ship.JumpDest = m.Sys; Say(ship, $"Jump course set for {m.SysName}, where {q.Name} is"); return; }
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
    void Pings() { foreach (var y in Syndicates) y.Pings.RemoveAll(g => g.Until < Now); }
}

public partial class SaveData
{
    /// <summary>Null in saves from before there were syndicates and convoys.</summary>
    public List<Syndicate>? Syndicates; public List<Convoy>? Convoys;
}

public partial class World
{
    /// <summary>Once a tick, after every ship has moved: convoys jump together, followers ride in formation; twice a second, who is aboard which ship; once a second, old pings come off the chart.</summary>
    void Together() { ConvoyStep(); Tether(); if (Mirror) return; if (_scan % 30 == 0) Crews(); if (_scan % 60 == 0) Pings(); }
}
