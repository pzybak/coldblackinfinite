using ColdBlack.Sim; using ColdBlack.Sim.Computer;
namespace ColdBlack.Net;

/// <summary>A client's side of a connection, and its copy of the world. The local player and their ship move at once, from the same code the server runs; when the server turns out to have seen it differently, the copy goes back to what the server said and runs the inputs since then again.</summary>
public sealed class Replica
{
    public enum Step { Greeting, Joining, Loading, Playing, Failed }
    public Step Stage { get; private set; } public string Error { get; private set; } = ""; public World W = null!; public string Me = ""; public Player P = null!; public string ServerName = "", ServerKey = ""; public Roster Roster = new(); public int Ping => _wire.Ping;
    /// <summary>How far the last correction moved the player, fading out. Add it to what is drawn, so a correction is not a jump.</summary>
    public D3 Slip; /* how fast this side's clock should run to stay just ahead of the server */ public double Rate = 1; public int Corrections, Poses; public long BytesIn;
    readonly IWire _wire; readonly Identity _id; readonly string _name, _pass; readonly Func<string, bool> _trust; readonly System.Security.Cryptography.ECDiffieHellman _half; readonly byte[] _pub; byte[] _theirs = Array.Empty<byte>(); Seal? _seal; readonly Writer _w = new();
    readonly Dictionary<string, byte[]> _data = new(); readonly List<(uint seq, MoveInput m, CFly? f)> _pending = new(); uint _seq; double _last = -1, _depth = 2; struct Past { public uint Seq; public Stance S; public Motion? M; } readonly Past[] _past = new Past[256];
    sealed class Other { public List<(double t, string frame, D3 pos, D3 vel, D3 up, Quat rot, double pitch, int flags)> L = new(); } readonly Dictionary<string, Other> _others = new();

    /// <summary>trust is asked once, with the key of the server that answered.</summary>
    public Replica(IWire wire, Identity id, string name, string password, Func<string, bool>? trust = null)
    {
        _wire = wire; _id = id; _name = name; _pass = password; _trust = trust ?? (_ => true); (_half, _pub) = Seal.Half(); _w.Byte((byte)Msg.Hello); _w.Str(Protocol.Tag); _w.UInt(Protocol.Version); _w.Bytes(_pub); wire.Send(_w.ToArray(), true);
    }
    public void Fail(string why) { if (Stage == Step.Failed) return; Stage = Step.Failed; Error = why == "" ? "The connection was lost" : why; _seal?.Dispose(); _seal = null; _half.Dispose(); }
    public void Leave() { _wire.Close("Left"); Fail("You left"); }
    public void Send(Cmd c) { if (Stage != Step.Playing) return; _w.Clear(); _w.Byte((byte)Msg.Command); if (Orders.Write(_w, c)) _wire.Send(_seal!.Close(_w.Span, 0), true); }

    public void Receive(ReadOnlySpan<byte> data, bool reliable)
    {
        if (Stage == Step.Failed) return; BytesIn += data.Length;
        try
        {
            if (Stage == Step.Greeting) { Answer(data); return; } var m = _seal!.Open(data, reliable ? 0 : 1, Protocol.MaxFromServer); if (m == null || !reliable && W == null) return; /* positions can overtake the welcome */ var r = new Reader(m);
            switch ((Msg)r.Byte())
            {
                case Msg.Welcome: { var seed = r.ULong(); Me = r.Text(); var now = r.Double(); W = World.Copy(seed); W.Shared = true; W.Viewer = Me; P = new Player { Id = Me, Name = _name, Frame = "" }; W.Players.Add(P); W.SetClock(now); Stage = Step.Loading; break; }
                case Msg.Refused: case Msg.Kick: { var why = r.Text(); _wire.Close(why); Fail(why); break; }
                case Msg.State: States(ref r); break; case Msg.Ready: if (Stage == Step.Loading) _ready = true; break;
                case Msg.Event: while (!r.End) W.Events.Add(new(r.Text(), r.Text(), r.Double(), r.Text())); break;
                case Msg.Pose: Pose(ref r); break; case Msg.Ships: Ships(ref r); break; case Msg.People: People(ref r); break;
            }
        }
        catch (BadMessage e) { _wire.Close("Bad message"); Fail("The server sent something this game does not understand: " + e.Message); }
    }
    bool _ready;
    void Answer(ReadOnlySpan<byte> data)
    {
        var r = new Reader(data); if ((Msg)r.Byte() != Msg.Answer) throw new BadMessage("no greeting"); r.UInt(); _theirs = r.Bytes().ToArray(); var key = r.Bytes().ToArray(); var sig = r.Bytes().ToArray(); ServerName = r.Text(); bool pass = r.Bool(); if (!Identity.Check(key, sig, "server", _pub, _theirs)) throw new BadMessage("it could not prove who it is"); ServerKey = Identity.Name(key);
        _seal = Seal.Join(_half, _theirs, _pub, _theirs, false); if (!_trust(ServerKey)) { _wire.Close("Left"); Fail("This is not the server that was at this address before"); return; }
        _w.Clear(); _w.Byte((byte)Msg.Auth); _w.Bytes(_id.Public); _w.Bytes(_id.Sign("client", _pub, _theirs, key)); _w.Str(_name); _w.Str(_pass); _wire.Send(_seal.Close(_w.Span, 0), true); Stage = Step.Joining;
    }

    // ------------------------------------------------------------------ the world as the server last described it
    void States(ref Reader r)
    {
        var at = r.Double(); while (!r.End)
        {
            int op = r.Byte(); var key = r.Text(); if (op == 3) { _data.Remove(key); Gone(key); continue; } var b = r.Bytes(); if (op == 2) { if (!_data.TryGetValue(key, out var old)) throw new BadMessage("a change to something unknown"); _data[key] = Patch.Apply(old, b); } else _data[key] = b.ToArray(); Take(key, _data[key]);
        }
    }
    void Take(string key, byte[] data)
    {
        var r = new Reader(data); var id = key.Length > 2 ? key[2..] : "";
        switch (key[0])
        {
            case 'w': { var c = Codec<Common>.Read(ref r)!; W.Rules = c.Rules; W.Permadeath = c.Permadeath; W.Debug = c.Debug; W.Charted = c.Charted; W.Discovered = c.Discovered; W.Piracy = c.Piracy; W.Bounties = c.Bounties; W.Spots = c.Spots; W.Mined = c.Mined; _roam = c.Roaming; _roamIn = id == "" ? StarSystem.Home : id; Sweep(); break; }
            case 'r': { Roster = Codec<Roster>.Read(ref r)!; foreach (var s in Roster.L) { if (s.Id == Me) continue; var p = W.Who(s.Id); if (p == null) W.Players.Add(p = new Player { Id = s.Id }); p.Name = s.Name; p.Admin = s.Admin; } W.Players.RemoveAll(p => p != P && Roster.L.All(s => s.Id != p.Id)); W.CardsSeen = Roster.Syns; break; }
            case 'b': Codec<Dictionary<string, Bulletin>>.Read(ref r, W.Prices); break; case 't': Codec<List<Trader>>.Read(ref r, W.SystemFor(id == "" ? StarSystem.Home : id).Econ.Traders); break;
            case 'm': Codec<Player>.Read(ref r, P); break; case 'j': W.RadioHeard = Codec<List<RadioJob>>.Read(ref r) ?? new(); break; case 'y': W.TakeSyn(Codec<SynView>.Read(ref r)!); break; case 'f': W.FleetSeen = Codec<List<ShipCard>>.Read(ref r) ?? new(); break; case 'v': W.TakeRovers(Codec<List<Rover>>.Read(ref r, W.Rovers.ToList())!); break; case 'u': W.TakeModules(Codec<List<Module>>.Read(ref r, W.Modules.ToList())!); break;
            case 's': { if (_late == id) _late = ""; var s = W.Ship_(id); bool add = s == null; s = Codec<Ship>.Read(ref r, s)!; foreach (var c in s.Computers) { var t = r.Text(); if (c.Cpu.TierName != t || c.Cpu.Mem.Length == 0) c.Cpu = new Cpu(Tier.Get(t)); } if (add) W.Ships.Add(s); break; }
            case 'e': Codec<StationState>.Read(ref r, W.SystemFor(StarSystem.SystemOf(id)).Econ.St(id)); break; case 'k': if (W.WreckAt(id) is { } k) Codec<WreckState>.Read(ref r, k); else W.Wrecks.Add(Codec<WreckState>.Read(ref r)!); break;
            case 'd': _drops[id] = Codec<List<Drop>>.Read(ref r, _drops.GetValueOrDefault(id))!; W.TakeDrops(_drops.Values.SelectMany(x => x)); break; case 'g': _rigs[id] = Codec<List<Rig>>.Read(ref r, _rigs.GetValueOrDefault(id))!; W.TakeRigs(_rigs.Values.SelectMany(x => x)); break; case 'h': _squat[id] = Codec<List<Squatter>>.Read(ref r, _squat.GetValueOrDefault(id))!; W.TakeSquatters(id, _squat[id]); break;
            case 'l': { var l = Codec<Looks>.Read(ref r)!; if (W.Who(id) is { } p && p != P) { p.Style = l.Style; p.Load = l.Load; p.Env = l.Env; p.HoldId = l.Held; p.Hold = l.Held == "" ? 0 : 1; p.Bag.Clear(); p.Grid.S.Clear(); p.Slot = 0; if (l.Hand != "" && Items.Has(l.Hand)) { p.Bag[l.Hand] = 1; p.Grid.S.Add(new() { Id = l.Hand, N = 1 }); } } break; }
            case 'c': if (W.Ship_(id) is { } cs) foreach (var c in cs.Computers) { Codec<Cpu>.Read(ref r, c.Cpu); Codec<HashSet<int>>.Read(ref r, c.Cpu.Breaks); } break;
        }
    }
    string _late = "", _roamIn = StarSystem.Home; List<SiteDef>? _roam; /* what has gone, but not before the player is out of it */
    void Sweep() { if (_late != "" && _late != P.Frame) { W.Ships.RemoveAll(s => s.Id == _late); _late = ""; } if (_roam is { } l && (P.Frame == "" || W.Ship_(P.Frame) != null || W.Site(P.Frame)?.Def == "station" || l.Any(s => s.Id == P.Frame))) { _roam = null; W.Enter(_roamIn); W.TakeSites(l); W.Look(); } }
    readonly Dictionary<string, List<Drop>> _drops = new(); readonly Dictionary<string, List<Rig>> _rigs = new(); readonly Dictionary<string, List<Squatter>> _squat = new();
    void Gone(string key) { var id = key.Length > 2 ? key[2..] : ""; switch (key[0]) { case 's': if (id == P.Frame) _late = id; /* still aboard as far as this side knows */ else W.Ships.RemoveAll(s => s.Id == id); break; case 'd': _drops.Remove(id); W.TakeDrops(_drops.Values.SelectMany(x => x)); break; case 'v': W.TakeRovers(new()); break; case 'j': W.RadioHeard = new(); break; case 'f': W.FleetSeen = new(); break; case 'u': W.TakeModules(new()); break; case 'g': _rigs.Remove(id); W.TakeRigs(_rigs.Values.SelectMany(x => x)); break; case 'h': _squat.Remove(id); W.TakeSquatters(id, new()); break; case 'l': if (W.Who(id) is { } p && p != P) { p.Frame = ""; p.Load = null; _others.Remove(id); } break; } }

    // ------------------------------------------------------------------ what moves
    void Pose(ref Reader r)
    {
        double t = r.Double(); uint ack = (uint)r.UInt(); int depth = r.Byte(); var s = Stance.Read(ref r); double hold = r.Float(); var hid = r.Text(); bool done = r.Bool(); Motion? m = r.Bool() ? Motion.Read(ref r) : null; if (t <= _last && _last - t < 5 || s.Frame == "") return; if (m is { } m0 && W.Ship_(m0.Id) == null || W.Ship_(s.Frame) == null && W.Site(s.Frame) == null && W.Spot(s.Frame) == null) return; _last = t; Poses++;
        // keep about two steps waiting on the server: fewer and it runs dry, more and everything answers late
        _depth += (depth - _depth) * 0.1; Rate = 1 + Math.Clamp((2 - _depth) * 0.012, -0.04, 0.04); if (P.HoldId != hid || Math.Abs(P.Hold - hold) > 0.5) { P.HoldId = hid; P.Hold = hold; } P.HoldDone = done;
        _pending.RemoveAll(p => p.seq <= ack); bool first = Stage == Step.Loading; double want = t + _pending.Count * World.Dt; if (Math.Abs(want - W.Now) > 1e-6) W.Retime(want); var was = _past[ack % 256]; if (!first && was.Seq == ack && was.S.Near(s) && (m == null) == (was.M == null) && (m == null || was.M!.Value.Near(m.Value))) return;
        // wrong about something: back to what the server says, then again through everything since
        if (!first) Corrections++; var before = (P.Frame, P.Eye); var ship = m is { } mm ? W.Ship_(mm.Id) : null; var rest = W.Hang(ship); W.SetClock(t); if (ship != null) m!.Value.To(W, ship); s.To(P); foreach (var p in _pending) { Apply(p.m, p.f); W.Follow(P, W.Ship_(P.Frame) ?? ship, true); Remember(p.seq); } W.Drape(rest);
        if (!first && before.Frame == P.Frame) { var d = before.Eye - P.Eye + Slip; Slip = d.Length < 1.5 ? d : D3.Zero; } else Slip = D3.Zero; if (first && _ready) Stage = Step.Playing; Sweep();
    }
    void Apply(in MoveInput m, CFly? f) { P.In = m; World.Choose(P); if (f != null && P.Seated && W.RoomOf(P).ship is { } s) W.Steer(s, f); }
    void Remember(uint seq) => _past[seq % 256] = new() { Seq = seq, S = Stance.Of(P), M = W.Ship_(P.Frame) is { } s ? Motion.Of(W, s) : null };
    void Ships(ref Reader r)
    {
        double t = r.Double(); while (!r.End)
        {
            var g = Sight.Read(ref r); if (W.Ship_(g.Id) is not { } s || s.Id == P.Frame) continue; double on = Math.Clamp(W.Now - t, 0, 1); if (g.Dock != DockState.Free && g.Dock != DockState.Settling) { s.Dock = g.Dock; s.DockedAt = g.DockedAt; s.Bay = g.Bay; s.DockT = g.DockT + on; s.Super = Sc.Off; s.AngVel = s.Felt = D3.Zero; W.Reseat(s); continue; }
            if (W.AnchorAt(g.Site, g.Body) is not { } a) continue; var to = a.pos + g.Rel + g.Vel * on; var gap = s.Pos - to; if (gap.Length < 25) to += gap * 0.75; var rot = (g.Rot * Quat.FromVec(g.AngVel * on)).Norm(); if (gap.Length < 25) rot = Quat.Slerp(s.Rot, rot, 0.4); s.Dock = g.Dock == DockState.Settling ? DockState.Free : g.Dock; s.Pos = to; s.Vel = a.vel + g.Vel; s.AngVel = g.AngVel; s.Rot = rot; s.Super = g.Super; s.ScSpeed = g.ScSpeed; s.Felt = g.Felt; s.Assist = false; s.Autopilot = 0; s.Throttle = 0; s.Strafe = s.Rates = D3.Zero; W.Moved(s);
        }
    }
    void People(ref Reader r)
    {
        double t = r.Double(); var frame = ""; while (!r.End)
        {
            var n = r.UInt(); if (n == 0) { frame = r.Text(); continue; } var g = Figure.Read(ref r); var id = "p" + n; if (id == Me) continue; if (!_others.TryGetValue(id, out var o)) _others[id] = o = new(); if (o.L.Count > 0 && o.L[^1].t >= t) continue; o.L.Add((t, frame, g.Pos, g.Vel, g.Up, g.Rot, g.Pitch, g.Flags)); if (o.L.Count > 30) o.L.RemoveAt(0);
        }
    }

    /// <summary>One step: send the controls, and move at once as the server will.</summary>
    public void Tick(MoveInput m, CFly? fly)
    {
        if (Stage != Step.Playing) return; m = Orders.Rounded(m); if (fly != null) fly = Orders.Rounded(fly); _seq++; _pending.Add((_seq, m, fly)); if (_pending.Count > 180) _pending.RemoveAt(0);
        int n = Math.Min(_pending.Count, 12); _w.Clear(); _w.Byte((byte)Msg.Input); _w.UInt(_pending[^n].seq); _w.Byte((byte)n); for (int i = _pending.Count - n; i < _pending.Count; i++) { Orders.Controls(_w, _pending[i].m); _w.Bool(_pending[i].f != null); if (_pending[i].f is { } f) Orders.Stick(_w, f); } _wire.Send(_seal!.Close(_w.Span, 1), false);
        Apply(m, fly); W.Follow(P); Remember(_seq); Slip *= DMath.Exp(-World.Dt * 11); if (Slip.LengthSq < 1e-8) Slip = D3.Zero;
        // everybody else is drawn a little in the past, between two places the server really put them
        double server = W.Now - _pending.Count * World.Dt; foreach (var (id, o) in _others)
        {
            if (W.Who(id) is not { } p || o.L.Count == 0) continue; double each = o.L.Count > 1 ? Math.Clamp(o.L[^1].t - o.L[^2].t, 0.05, 0.5) : 0.1, at = server - each * 1.6; int i = o.L.Count - 1; while (i > 0 && o.L[i].t > at) i--; var a = o.L[i]; var b = i + 1 < o.L.Count ? o.L[i + 1] : a; double k = b.t > a.t ? Math.Clamp((at - a.t) / (b.t - a.t), 0, 1) : 0; if (a.frame != b.frame || !a.up.Equals(b.up) || (a.flags & 5) != (b.flags & 5)) { a = b; k = 1; }
            p.Frame = b.frame; p.Pos = D3.Lerp(a.pos, b.pos, k); p.Vel = D3.Lerp(a.vel, b.vel, k); p.Up = b.up; p.Rot = Quat.Slerp(a.rot, b.rot, k); p.Pitch = a.pitch + (b.pitch - a.pitch) * k; Stance.SetFlags(p, b.flags);
        }
    }
}
