using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Net;

public class ServerOptions { public string Name = "A coldblackinfinite server", Password = ""; public int MaxPlayers = 100, Port = Protocol.Port; public bool Announce = true; public List<string> Admins = new(), Banned = new(), Only = new(); }

/// <summary>Serves a world to other machines. It decides nothing itself: it passes on what people ask for, and tells each of them what they could see from where they are. Call Before and After around every tick, on the thread that runs the world.</summary>
public sealed class NetServer
{
    public sealed class Client
    {
        internal IWire Wire = null!; internal Seal? Seal; internal byte[] Theirs = Array.Empty<byte>(), Mine = Array.Empty<byte>(); internal int Stage; internal long Since; internal readonly Queue<(uint seq, MoveInput m, CFly? f)> In = new(); internal uint Ack, Queued; internal MoveInput Last; internal readonly Dictionary<string, (Blob b, int ver)> Has = new(); internal double Tokens = 300; internal bool Ready, Gone; internal Task<CLoad>? Build;
        public Player? Player; public string Key = ""; public string Address => Wire.Address; public int Ping => Wire.Ping; public long BytesOut, BytesIn;
    }
    /// <summary>Something sent to whoever can see it, kept so that only differences have to be sent.</summary>
    internal sealed class Blob { public byte[] Data = Array.Empty<byte>(), Delta = Array.Empty<byte>(); public int Ver; public long Tick = -1, Used; }

    public readonly World W; public readonly ServerOptions O; public readonly Identity Id; public readonly List<Client> Clients = new(); public Action<string> Log = _ => { }; readonly Dictionary<string, Blob> _blobs = new(); readonly Writer _w = new(), _t = new(); long _tick; readonly Roster _roster = new();
    /// <summary>The player sitting at the machine that runs this, if there is one.</summary>
    public readonly Player? Host; static readonly long Second = System.Diagnostics.Stopwatch.Frequency; static long Clock => System.Diagnostics.Stopwatch.GetTimestamp();
    public NetServer(World w, ServerOptions o, Identity id, Player? host = null) { W = w; O = o; Id = id; Host = host; w.Shared = true; w.Fault = (p, c, e) => Log($"A command from {p.Name} failed: {c.GetType().Name}: {e.Message}"); if (host != null) { host.Admin = true; if (w.Players.All(p => p.Key != id.Id)) host.Key = id.Id; } }
    /// <summary>Stops serving. The world goes on for whoever is at this machine.</summary>
    public void Stop(string why) { foreach (var c in Clients.ToList()) Kick(c, why); W.Shared = false; W.Fault = null; }

    // ================================================================== coming and going
    public Client Connect(IWire wire) { var c = new Client { Wire = wire, Since = Clock }; Clients.Add(c); return c; }
    public void Disconnected(Client c, string why = "") { if (c.Gone) return; c.Gone = true; Clients.Remove(c); c.Seal?.Dispose(); if (c.Player is { } p) { if (p.Dead && W.Permadeath) p.Key = ""; /* their next life is somebody new */ W.Connect(p, false); Log($"{p.Name} left{(why == "" ? "" : $" ({why})")}"); Everyone($"{p.Name} left"); } }
    public void Kick(Client c, string why) { if (c.Gone) return; if (c.Seal != null) { var w = new Writer(); w.Byte((byte)Msg.Kick); w.Str(why); Send(c, w.Span, true); } c.Wire.Close(why); Disconnected(c, why); }
    public Client? Of(string player) => Clients.FirstOrDefault(c => c.Player?.Id == player);
    void Everyone(string text) { foreach (var p in W.People) W.Tell(p, text); }
    void Refuse(Client c, string why) { var w = new Writer(); w.Byte((byte)Msg.Refused); w.Str(why); Send(c, w.Span, true); Log($"Refused {c.Address}: {why}"); c.Wire.Close(why); Disconnected(c); }
    /// <summary>Bytes sent by kind of message, for the server console.</summary>
    public readonly long[] Sent = new long[16]; void Send(Client c, ReadOnlySpan<byte> m, bool reliable) { Sent[m[0] & 15] += m.Length; var b = c.Seal!.Close(m, reliable ? 0 : 1); c.BytesOut += b.Length; c.Wire.Send(b, reliable); }

    public void Receive(Client c, ReadOnlySpan<byte> data, bool reliable)
    {
        if (c.Gone) return; c.BytesIn += data.Length;
        try
        {
            if (c.Stage == 0) { Greet(c, data); return; }
            var m = c.Seal!.Open(data, reliable ? 0 : 1, Protocol.MaxFromClient); if (m == null) { if (reliable) throw new BadMessage("not genuine"); return; } var r = new Reader(m); var kind = (Msg)r.Byte();
            if (c.Stage == 1) { if (kind != Msg.Auth) throw new BadMessage("out of turn"); Admit(c, ref r); return; }
            if (kind == Msg.Input) Inputs(c, ref r); else if (kind == Msg.Command) Command(c, ref r); else throw new BadMessage("unknown message");
        }
        catch (BadMessage e) { Log($"Dropped {c.Player?.Name ?? c.Address}: {e.Message}"); c.Wire.Close("Bad message"); Disconnected(c, "bad message"); }
    }
    void Greet(Client c, ReadOnlySpan<byte> data)
    {
        if (data.Length > 600) throw new BadMessage("bad greeting"); var r = new Reader(data); if ((Msg)r.Byte() != Msg.Hello || r.Str() != Protocol.Tag) throw new BadMessage("not a player"); int v = (int)r.UInt(); c.Theirs = r.Bytes().ToArray(); var (key, pub) = Seal.Half(); using (key) { c.Mine = pub; c.Seal = Seal.Join(key, c.Theirs, c.Theirs, pub, true); }
        var w = new Writer(); w.Byte((byte)Msg.Answer); w.UInt(Protocol.Version); w.Bytes(pub); w.Bytes(Id.Public); w.Bytes(Id.Sign("server", c.Theirs, pub)); w.Str(O.Name); w.Bool(O.Password != ""); c.Wire.Send(w.ToArray(), true); c.Stage = 1;
        if (v != Protocol.Version) Refuse(c, v < Protocol.Version ? "Your game is older than this server's. Update it to play here" : "This server runs an older version of the game");
    }
    void Admit(Client c, ref Reader r)
    {
        var pub = r.Bytes().ToArray(); var sig = r.Bytes().ToArray(); var name = World.Clean(r.Text()); var pass = r.Text(); if (!Identity.Check(pub, sig, "client", c.Theirs, c.Mine, Id.Public)) { Refuse(c, "Your identity could not be checked"); return; } c.Key = Identity.Name(pub);
        if (O.Banned.Contains(c.Key)) { Refuse(c, "You are banned from this server"); return; } bool admin = O.Admins.Contains(c.Key); if (O.Only.Count > 0 && !O.Only.Contains(c.Key) && !admin) { Refuse(c, "This server is for invited players only"); return; }
        if (O.Password != "" && !System.Security.Cryptography.CryptographicOperations.FixedTimeEquals(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(pass)), System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(O.Password)))) { Refuse(c, pass == "" ? "This server needs a password" : "Wrong password"); return; }
        if (c.Key == Host?.Key) { Refuse(c, "You are already playing here, on the machine that hosts it"); return; } if (Clients.FirstOrDefault(x => x != c && x.Key == c.Key && x.Player != null) is { } old) Kick(old, "You joined from somewhere else");
        if (W.People.Count() >= O.MaxPlayers && !admin) { Refuse(c, "The server is full"); return; }
        var p = W.Players.FirstOrDefault(x => x.Key == c.Key); bool fresh = p == null; string Free(string n) { var s = n; for (int i = 2; W.Players.Any(x => x != p && string.Equals(x.Name, s, StringComparison.OrdinalIgnoreCase)); i++) s = $"{n} {i}"; return s; } p ??= W.Join(Free(name), c.Key); p.Name = Free(name); p.Admin = admin; p.Listening = false; W.Connect(p, true); c.Player = p; c.Stage = 2;
        var w = new Writer(); w.Byte((byte)Msg.Welcome); w.ULong(W.Seed); w.Str(p.Id); w.Double(W.Now); Send(c, w.Span, true); Log($"{p.Name} joined from {c.Address}{(fresh ? ", for the first time" : "")}, key {c.Key}"); Everyone($"{p.Name} joined");
    }
    void Inputs(Client c, ref Reader r)
    {   // each message repeats what may not have arrived, newest last
        uint first = (uint)r.UInt(); int n = r.Byte(); for (int i = 0; i < n; i++) { var m = Orders.Controls(ref r); CFly? f = r.Bool() ? Orders.Stick(ref r) : null; uint seq = first + (uint)i; if (seq <= c.Queued || seq > c.Queued + 600 && c.Queued > 0) continue; c.Queued = seq; if (c.In.Count < 30) c.In.Enqueue((seq, m, f)); }
    }
    /// <summary>Given what an admin types in chat after a slash. A server without a screen sets it, so it can be run from inside the game.</summary>
    public Action<Player, string>? Typed;
    void Command(Client c, ref Reader r)
    {
        if ((c.Tokens -= 1) < 0) { if (c.Tokens < -3000) throw new BadMessage("too many commands"); return; } var cmd = Orders.Read(ref r); var p = c.Player!;
        if (cmd is CFlash f) { if (f.Source.Length > World.MaxSource) throw new BadMessage("program too large"); if (c.Build != null || W.Comp(p, f.Computer) is not { } comp || !p.AtTerminal) return; c.Tokens -= 30; int words = comp.Cpu.Mem.Length; c.Build = Task.Run(() => World.Prepare(f, words, World.Bare(f, comp))); return; } if (Typed != null && cmd is CSay { Text: ['/', ..] } say) { if (p.Admin) { Log($"{p.Name}: {say.Text}"); Typed(p, say.Text[1..]); } else W.Tell(p, "Only admins can give commands to the server"); return; } W.Submit(p.Id, cmd);
    }

    // ================================================================== around each tick
    public void Before()
    {
        foreach (var c in Clients.ToList())
        {
            if (c.Stage < 2) { if (Clock - c.Since > 10 * Second) { c.Wire.Close("Timed out"); Disconnected(c); } continue; } c.Tokens = Math.Min(300, c.Tokens + 100 * World.Dt); var p = c.Player!;
            if (c.Build is { IsCompleted: true } b) { c.Build = null; if (b.IsCompletedSuccessfully) W.Submit(p.Id, b.Result); else Log($"Build for {p.Name} failed: {b.Exception?.InnerException?.Message}"); }
            // one step of controls a tick, however fast they arrive; when too many are waiting two are taken as one
            if (c.In.Count == 0) { W.Submit(p.Id, new CInput(c.Last with { LookX = 0, LookY = 0 })); continue; } var (seq, m, f) = c.In.Dequeue(); if (c.In.Count > 12) { var (s2, m2, f2) = c.In.Dequeue(); m = m2 with { LookX = m.LookX + m2.LookX, LookY = m.LookY + m2.LookY }; seq = s2; f = f2; }
            c.Ack = seq; c.Last = m; W.Submit(p.Id, new CInput(m)); if (f != null && p.Seated) W.Submit(p.Id, f);
        }
    }
    /// <summary>Call before the world's events are cleared.</summary>
    public void After()
    {
        _tick++; bool state = _tick % Protocol.StateEvery == 0, slow = _tick % Protocol.SlowEvery == 0; var live = Clients.Where(c => c.Stage == 2).ToList(); if (live.Count == 0) return; if (state) { Seats(); foreach (var (k, b) in _blobs.ToList()) if (_tick - b.Used > 1200) _blobs.Remove(k); }
        foreach (var c in live) { W.Enter(W.SysOf(c.Player!)); var near = Near(c.Player!); Events(c, near); if (state) States(c, near, slow); if (c.Ready && (_tick + c.Player!.Id.GetHashCode()) % Protocol.PoseEvery == 0) Poses(c, near); } W.Look();
    }
    void Seats() { _roster.L = W.People.Select(p => new Roster.Seat { Id = p.Id, Name = p.Name, Admin = p.Admin, Ping = (Of(p.Id)?.Ping ?? 0) / 10 * 10, Ship = W.Mine(p)?.Id ?? "", Asleep = p.Asleep }).ToList(); _roster.Max = O.MaxPlayers; _roster.Server = O.Name; _roster.Syns = W.SynCards(); }

    /// <summary>What somebody could see from where they are: their surroundings are all a client is ever told about.</summary>
    sealed class View { public HashSet<string> Frames = new(); public List<Ship> Ships = new(); public List<Player> People = new(); public string? Station; public D3 At; public Ship? Aboard; }
    public const double Sight = 60000, PeopleSight = 1500, RoverSight = 3000;
    D3 Where(Player p) { var (fp, _, fr, _) = W.FramePose(p.Frame); return fp + fr * p.Pos; }
    View Near(Player p)
    {
        var v = new View { At = Where(p), Aboard = W.Ship_(p.Frame) ?? W.RoomOf(p).ship }; v.Frames.Add(p.Frame); foreach (var s in W.Sys.Sites) if ((W.SiteNow[s.Id].pos - v.At).LengthSq < Sight * Sight) { v.Frames.Add(s.Id); if (s.Def == "station") v.Station = s.Id; } v.Station = W.StationOf(p) ?? v.Station;
        foreach (var s in W.Ships) { if (s.SysId != W.SysHere) continue; /* another star's: its numbers mean nothing here */ if (s.Owner != p.Id && s != v.Aboard && (s.Destroyed || s.Dock == DockState.Stored || (s.Pos - v.At).LengthSq > Sight * Sight)) continue; v.Ships.Add(s); v.Frames.Add(s.Id); }
        foreach (var q in W.People) if (q != p && W.SysOf(q) == W.SysHere && (v.Frames.Contains(q.Frame) || World.IsGround(q.Frame)) && (q.Frame == p.Frame ? (q.Pos - p.Pos).LengthSq : (Where(q) - v.At).LengthSq) < PeopleSight * PeopleSight) v.People.Add(q); return v;
    }
    void Events(Client c, View v)
    {
        _w.Clear(); _w.Byte((byte)Msg.Event); int n = 0; foreach (var e in W.Events) { if (e.Who != c.Player!.Id && !v.Frames.Contains(e.Who)) continue; _w.Str(e.Kind); _w.Str(e.Who); _w.Double(e.V); _w.Str(e.Text); n++; } if (n > 0) Send(c, _w.Span, true);
    }

    // ------------------------------------------------------------------ what changes now and then
    Blob Get(string key, bool refresh, Action<Writer> fill)
    {
        if (!_blobs.TryGetValue(key, out var b)) _blobs[key] = b = new(); b.Used = _tick; if (b.Ver > 0 && (!refresh || b.Tick == _tick)) return b; b.Tick = _tick; _t.Clear(); fill(_t); if (b.Ver > 0 && _t.Span.SequenceEqual(b.Data)) return b; b.Delta = b.Ver > 0 ? Patch.Make(b.Data, _t.Span) : Array.Empty<byte>(); b.Data = _t.ToArray(); b.Ver++; return b;
    }
    /// <summary>Whether somebody is in or on a ship that is close by: then what happens aboard matters at once.</summary>
    bool Occupied(Ship s, View v) => v.People.Any(q => q.Frame == s.Id || (Where(q) - s.Pos).LengthSq < 900);
    void States(Client c, View v, bool slow)
    {
        var p = c.Player!; _w.Clear(); _w.Byte((byte)Msg.State); _w.Double(W.Now); int start = _w.Length; var seen = new HashSet<string>();
        // each rate has its own versions, so that a change is always from what this client has
        void Put(string key, bool fast, Action<Writer> fill, bool far = false)
        {
            seen.Add(key); bool has = c.Has.TryGetValue(key, out var had), due = fast || (far ? _tick / Protocol.StateEvery % 50 == Num(key) % 50 : slow); var name = fast ? key : far ? key + "~~" : key + "~"; if (has && !due && had.b == _blobs.GetValueOrDefault(name)) return; var b = Get(name, due, fill); if (has && had.b == b && had.ver == b.Ver) return; bool patch = has && had.b == b && had.ver == b.Ver - 1; _w.Byte(patch ? (byte)2 : (byte)1); _w.Str(key); _w.Bytes(patch ? b.Delta : b.Data); c.Has[key] = (b, b.Ver);
        }
        Put("w:" + W.SysHere, false, w => Codec<Common>.Write(w, new Common { Rules = W.Rules, Permadeath = W.Permadeath, Debug = W.Debug, Charted = W.Charted, Discovered = W.Discovered, Piracy = W.Piracy, Bounties = W.Bounties, Spots = W.Spots, Roaming = W.Sys.Sites.Where(s => s.Def != "station").ToList(), Mined = W.Mined })); Put("r", false, w => Codec<Roster>.Write(w, _roster)); Put("b", false, w => Codec<Dictionary<string, Bulletin>>.Write(w, W.Prices)); Put("t:" + W.SysHere, false, w => Codec<List<Trader>>.Write(w, W.Econ.Traders));
        Put("m:" + p.Id, true, w => Codec<Player>.Write(w, p)); Put("y:" + p.Id, false, w => Codec<SynView>.Write(w, W.ViewFor(p))); Put("f:" + p.Id, false, w => Codec<List<ShipCard>>.Write(w, W.FleetFor(p)));   /* every ship of theirs, wherever she is (sim/FleetView.cs) */ if (W.RadioOf(p) != null) Put("j:" + p.Id, false, w => Codec<List<RadioJob>>.Write(w, W.RadioJobs(p)));   /* the boards of this system's stations, heard by radio */   /* the syndicate's transponder network, and the convoy */ foreach (var s in v.Ships) { bool close = s.Owner == p.Id || s == v.Aboard || (s.Pos - v.At).LengthSq < 150 * 150 && s.Dock != DockState.Stored && Occupied(s, v) || v.Aboard is { } ab && (ab.Lock == s.Id || s.Lock == ab.Id) || W.Now - s.HitAt < 5 && (s.Pos - v.At).LengthSq < 6000 * 6000;   /* in a fight: her shield and hull as they change */ Put("s:" + s.Id, close, w => { Codec<Ship>.Write(w, s); foreach (var k in s.Computers) w.Str(k.Cpu.TierName); }, !close && (s.Pos - v.At).LengthSq > 400 * 400); }
        if (v.Station is { } st) Put("e:" + st, true, w => Codec<StationState>.Write(w, W.EconOf(st).St(st))); foreach (var f in v.Frames)
        {
            if (W.WreckAt(f) is { } k) Put("k:" + f, true, w => Codec<WreckState>.Write(w, k)); if (W.Lying(f) is { Count: > 0 } d || c.Has.ContainsKey("d:" + f)) Put("d:" + f, true, w => Codec<List<Drop>>.Write(w, W.Lying(f))); if (W.RigsAt(f) is { Count: > 0 } g || c.Has.ContainsKey("g:" + f)) Put("g:" + f, true, w => Codec<List<Rig>>.Write(w, W.RigsAt(f))); if (W.Raiders.Any(r => r.Site == f) || c.Has.ContainsKey("h:" + f)) Put("h:" + f, true, w => Codec<List<Squatter>>.Write(w, W.SquattersAt(f)));
        }
        { var rv = W.Rovers.Where(x => W.SysOf(x.Frame) == W.SysHere && (W.RoverPose(x).pos - v.At).LengthSq < RoverSight * RoverSight).ToList(); if (rv.Count > 0 || c.Has.ContainsKey("v:" + p.Id)) Put("v:" + p.Id, true, w => Codec<List<Rover>>.Write(w, rv)); }
        { var bm = W.Modules.Where(x => W.SysOf(x.Frame) == W.SysHere).Where(x => x.Frame == p.Frame || W.Spot(x.Frame) is { } g && (W.GroundPose(g).pos + W.GroundPose(g).rot * x.Pos - v.At).LengthSq < RoverSight * RoverSight).ToList(); if (bm.Count > 0 || c.Has.ContainsKey("u:" + p.Id)) Put("u:" + p.Id, true, w => Codec<List<Module>>.Write(w, bm)); }   /* base modules in sight */
        foreach (var q in v.People) Put("l:" + q.Id, true, w => Codec<Looks>.Write(w, new Looks { Id = q.Id, Style = q.Style, Load = q.Load, Env = Math.Round(q.Env, 1), Held = q.Hold > 0 ? q.HoldId : "", Hand = q.InHand }));
        if (p.AtTerminal && W.Ship_(p.TermAt) is { } ts && W.May(p, ts.Owner)) Put("c:" + ts.Id, true, w => { foreach (var k in ts.Computers) { Codec<Cpu>.Write(w, k.Cpu); Codec<HashSet<int>>.Write(w, k.Cpu.Breaks); } });
        foreach (var k in c.Has.Keys.Where(k => !seen.Contains(k)).ToList()) { c.Has.Remove(k); _w.Byte(3); _w.Str(k); } if (_w.Length > start) Send(c, _w.Span, true); if (!c.Ready) { c.Ready = true; p.Listening = true; Send(c, new[] { (byte)Msg.Ready }, true); }
    }

    /// <summary>The number in an id such as p12.</summary>
    static int Num(string id) { int n = 0; foreach (var ch in id) if (char.IsAsciiDigit(ch)) n = n * 10 + ch - 48; return n; }

    // ------------------------------------------------------------------ what moves
    void Poses(Client c, View v)
    {
        var p = c.Player!; _w.Clear(); _w.Byte((byte)Msg.Pose); _w.Double(W.Now); _w.UInt(c.Ack); _w.Byte((byte)c.In.Count); Stance.Of(p).Write(_w); _w.Float(p.Hold); _w.Str(p.HoldId); _w.Bool(p.HoldDone); var mine = W.Ship_(p.Frame); _w.Bool(mine != null); if (mine != null) Motion.Of(W, mine).Write(_w); Send(c, _w.Span, false);
        long turn = _tick / Protocol.PoseEvery; void Begin(Msg m) { _w.Clear(); _w.Byte((byte)m); _w.Double(W.Now); } void Flush(Msg m) { if (_w.Length > 9) Send(c, _w.Span, false); Begin(m); }
        Begin(Msg.Ships); foreach (var s in v.Ships)
        {   // what is far off, or standing still in a bay, is sent less often
            if (s == mine || s.Destroyed) continue; double d = (s.Pos - v.At).LengthSq; bool coasts = s.Throttle == 0 && s.Autopilot == 0 && s.Super == Sc.Off && s.Dock == DockState.Free && s.Strafe.LengthSq + s.Rates.LengthSq < 1e-6; int each = s.Dock is DockState.Docked or DockState.Stored ? 20 : d < 3000 * 3000 ? coasts ? d < 300 * 300 ? 3 : 10 : 1 : d < 2e4 * 2e4 ? 4 : 10; if ((turn + Num(s.Id)) % each != 0) continue; Net.Sight.Write(_w, W, s); if (_w.Length > Protocol.Datagram - 160) Flush(Msg.Ships);
        }
        Flush(Msg.People); string frame = ""; foreach (var (q, rank) in v.People.Select(q => (q, d: q.Frame == p.Frame ? (q.Pos - p.Pos).LengthSq : 900)).OrderBy(x => x.d).Select((x, i) => (x.q, i + (x.d > 900 ? 12 : 0))).OrderBy(x => x.q.Frame))
        {   // the nearest dozen at the full rate, the rest of a crowd less often, people standing still hardly at all
            bool still = q.Vel.LengthSq < 1e-4; int each = (rank < 12 ? 1 : rank < 36 ? 3 : 6) * (still && q.In.LookX == 0 && q.In.LookY == 0 ? 3 : 1); if ((turn + Num(q.Id)) % each != 0) continue;
            if (q.Frame != frame) { _w.UInt(0); _w.Str(frame = q.Frame); } _w.UInt((ulong)Num(q.Id)); Figure.Write(_w, q); if (_w.Length > Protocol.Datagram - 120) { Flush(Msg.People); frame = ""; }
        }
        Flush(Msg.People);
    }
}
