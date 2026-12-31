using Godot; using ColdBlack.Net; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Playing with others: letting people into this game, or being in somebody else's.</summary>
public partial class Main
{
    public NetServer? Srv; UdpHost? _host; public UdpJoin? Join; public string JoinAt = ""; Identity? _id; CFly? _fly; readonly Dictionary<string, Avatar> _people = new(); readonly Dictionary<int, Avatar> _squat = new(); int _poses; float _silent; public int Port => _host?.Port ?? 0;
    public Identity Id => _id ??= Identity.Load(ProjectSettings.GlobalizePath("user://identity.pem")); /// <summary>Empty if the key cannot be read or made. That rules out playing with others, not playing.</summary>
    public string MyKey { get { try { return Id.Id; } catch (Exception e) { if (!_noKey) GD.Print("No identity: " + e.Message); _noKey = true; return ""; } } } bool _noKey; public bool Remote => Join?.R is { Stage: Replica.Step.Playing }; public bool Hosting => Srv != null;
    /// <summary>One pilot in a game that is not open to others, that nobody else has played in, and in no syndicate: what is only for playing together stays out of the menus.</summary>
    public bool Alone => !Shared && !Hosting && (W == null || W.Players.Count(p => !World.IsRaider(p)) < 2 && W.SynFor(P).Syn == null);
    /// <summary>Others are in this game, so it cannot be paused.</summary>
    public bool Shared => Remote || Srv != null && Srv.Clients.Any(c => c.Player != null); public bool Stopped => Paused && !Shared; public bool Silent => Remote && _silent > 2;
    public (int asleep, int all) Sleepers() => Remote ? (Join!.R!.Roster.L.Count(s => s.Asleep), Join.R.Roster.L.Count) : (W!.People.Count(p => p.Asleep), W.People.Count());

    /// <summary>Opens this game to others. Returns what went wrong, or nothing.</summary>
    public string HostGame()
    {
        if (W == null || Remote) return "Load a game first"; StopHosting(); try { Srv = new NetServer(W, new() { Name = Set.HostName == "" ? $"{P.Name}'s game" : Set.HostName, Password = Set.HostPass, MaxPlayers = Math.Clamp(Set.HostMax, 2, 100), Port = Set.HostPort, Announce = Set.HostShown, Banned = Set.Banned }, Id, P) { Log = t => GD.Print(t) }; _host = new UdpHost(Srv); return ""; } catch (Exception e) { Srv?.Stop(""); Srv = null; _host = null; return e.Message; }
    }
    public void StopHosting() { _host?.Dispose(); _host = null; Srv = null; }
    public void JoinGame(string address, string password, bool trust = false)
    {
        if (MyKey == "") { Ui.Lost("Your identity file, identity.pem in the game's user folder, cannot be read. Put back a copy, or move it away to start as somebody new"); return; }
        Drop(); _joinPass = password; JoinAt = address; _poses = 0; _silent = 0; var known = Set.Servers.FirstOrDefault(s => s.Address == address); Join = new UdpJoin(address, Id, Set.Name, password, key => trust || known == null || known.Key == "" || known.Key == key);
    }
    string _joinPass = ""; /* after a lost line: seconds left to keep trying, and until the next try */ float _again, _wait; public float Again => _again; public void GiveUp() { _again = 0; Drop(); }
    /// <summary>Ends the connection without saying anything about it.</summary>
    public void Drop() { Join?.Dispose(); Join = null; }
    void Remember(Replica r) { var s = Set.Servers.FirstOrDefault(x => x.Address == JoinAt); if (s == null) Set.Servers.Insert(0, s = new() { Address = JoinAt }); else { Set.Servers.Remove(s); Set.Servers.Insert(0, s); } s.Name = r.ServerName; s.Key = r.ServerKey; if (Set.Servers.Count > 20) Set.Servers.RemoveAt(20); Set.Apply(this); }

    /// <summary>Every frame, in a game or not.</summary>
    void Network(float dt)
    {
        _host?.Poll(); if (_again > 0 && (_again -= dt) <= 0) { GiveUp(); Ui.Lost("The connection was lost, and the server has not answered since"); return; } if (Join == null && _again > 0 && (_wait -= dt) <= 0) JoinGame(JoinAt, _joinPass);
        if (Join == null) return; Join.Poll(); if (Join == null) return; if (Join.Failed) { var why = Join.Why; bool retry = Join.Dropped && (Playing || _again > 0); Drop(); if (retry) { _wait = 2; if (Playing) { _again = 90; W = null; Clear(); Ui.Rejoining(); } return; } _again = 0; if (Playing) { W = null; Clear(); } Curtain.End(); Ui.Lost(why); return; } if (Join.R is not { Stage: Replica.Step.Playing } r) return;
        _again = 0; if (W != r.W) { Remember(r); Start(r.W, "", r.Me); } _silent = r.Poses != _poses ? 0 : _silent + dt; _poses = r.Poses;
    }
    void Clear() { Playing = false; foreach (var c in _world.GetChildren()) c.QueueFree(); _ships.Clear(); _sites.Clear(); _people.Clear(); _space = null; }
    void AdvanceRemote(double dt)
    {
        var r = Join!.R!; _acc += dt * r.Rate; int n = 0; while (_acc >= World.Dt && n++ < 8) { r.Tick(_test is { Real: false } ? _test.In : Gather(), P.Seated ? _fly : null); _acc -= World.Dt; _a = _b; _b = Take(); Events(); } if (n >= 8) _acc = 0;
    }
    /// <summary>Everybody else who is near enough to be seen.</summary>
    void Others(World w, float dt)
    {
        foreach (var p in w.People) if (p != P && p.Frame != "" && !_people.ContainsKey(p.Id)) { var a = new Avatar { P = p }; _world.AddChild(a); _people[p.Id] = a; }
        foreach (var (id, a) in _people.ToList())
        {
            if (!IsInstanceValid(a)) { _people.Remove(id); continue; } if (w.Who(id) is not { Online: true } p || p != a.P) { a.QueueFree(); _people.Remove(id); continue; }
            int turn = ++_turnOf; if (a.Due(dt, _cam, _frameNo + turn) is not (> 0 and var owed)) { if (a.Visible) a.Peek(w, P, _seconds + turn % 8 * 0.03); continue; }
            a.Sync(w, owed, Holder(p.Frame)); if (a.Visible) a.Peek(w, P, _seconds);
        }
        foreach (var r in w.Raiders) if (r.B.Frame == P.Frame && !_squat.ContainsKey(r.Id)) { var a = new Avatar { P = r.B }; _world.AddChild(a); _squat[r.Id] = a; }   // the people in a wreck, drawn only near it, with no name over them
        foreach (var (id, a) in _squat.ToList())
        {
            var r = w.Raiders.FirstOrDefault(x => x.Id == id); if (!IsInstanceValid(a) || r == null || r.B != a.P || r.B.Frame != P.Frame) { if (IsInstanceValid(a)) a.QueueFree(); _squat.Remove(id); continue; }
            int turn = ++_turnOf; if (a.Due(dt, _cam, _frameNo + turn) is (> 0 and var owed)) a.Sync(w, owed, _sites.TryGetValue(r.Site, out var v) ? v : null);
        }
        _seconds += dt; _frameNo++; _turnOf = 0;
    }
    int _frameNo, _turnOf; double _seconds; public IEnumerable<Avatar> Seen => _people.Values.Where(a => IsInstanceValid(a) && a.Visible);
}
/// <summary>A server somebody has played on.</summary>
public class KnownServer { public string Address = "", Name = "", Key = ""; }
