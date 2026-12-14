using System.Net; using System.Net.Sockets; using LiteNetLib; using LiteNetLib.Utils;
namespace ColdBlack.Net;

/// <summary>What a server says about itself to somebody looking for a game.</summary>
public record Found(string Address, string Name, int Players, int Max, bool Password, int Version, int Ping);

sealed class UdpWire(NetPeer p) : IWire
{
    public void Send(byte[] d, bool reliable) { if (p.ConnectionState != ConnectionState.Connected) return; if (reliable) p.Send(d, 0, DeliveryMethod.ReliableOrdered); else if (d.Length <= p.GetMaxSinglePacketSize(DeliveryMethod.Sequenced)) p.Send(d, 1, DeliveryMethod.Sequenced); }
    public void Close(string why) { var w = new NetDataWriter(); w.Put(why, 200); p.Disconnect(w); } public string Address => p.Address.ToString(); public int Ping => p.RoundTripTime;
    internal static string Why(DisconnectInfo i, string otherwise) { try { if (i.AdditionalData is { EndOfData: false } d && d.GetString(200) is { Length: > 0 } s) return s; } catch (Exception) { } return i.Reason switch { DisconnectReason.ConnectionFailed or DisconnectReason.HostUnreachable or DisconnectReason.NetworkUnreachable => "No server answered at that address", DisconnectReason.Timeout => "The connection was lost", DisconnectReason.UnknownHost => "There is no such address", DisconnectReason.ConnectionRejected => "The server is not taking new connections", DisconnectReason.RemoteConnectionClose => otherwise, _ => otherwise }; }
}

/// <summary>Takes connections for a NetServer. Everything happens in Poll, on the thread that calls it.</summary>
public sealed class UdpHost : IDisposable
{
    readonly NetManager _m; readonly NetServer _s; readonly Dictionary<int, NetServer.Client> _of = new(); readonly Dictionary<IPAddress, (long at, int n)> _asked = new(); public int Port => _m.LocalPort;
    public UdpHost(NetServer s)
    {
        _s = s; var l = new EventBasedNetListener(); _m = new NetManager(l) { ChannelsCount = 2, AutoRecycle = true, UnconnectedMessagesEnabled = true, BroadcastReceiveEnabled = s.O.Announce, DisconnectTimeout = 12000, UpdateTime = 10 };
        l.ConnectionRequestEvent += r => { if (_m.ConnectedPeersCount < s.O.MaxPlayers + 20 && s.Clients.Count(c => c.Stage < 2 && c.Address == r.RemoteEndPoint.Address.ToString()) < 24) r.AcceptIfKey(Protocol.Tag); else r.Reject(); };
        l.PeerConnectedEvent += p => _of[p.Id] = s.Connect(new UdpWire(p)); l.PeerDisconnectedEvent += (p, i) => { if (_of.Remove(p.Id, out var c)) s.Disconnected(c, i.Reason == DisconnectReason.Timeout ? "lost the connection" : ""); };
        l.NetworkReceiveEvent += (p, r, ch, how) => { if (_of.TryGetValue(p.Id, out var c)) s.Receive(c, r.GetRemainingBytesSpan(), how == DeliveryMethod.ReliableOrdered); };
        l.NetworkReceiveUnconnectedEvent += (from, r, type) =>
        {   // the question is as long as the longest answer, so this cannot be used to flood a third party
            if (!s.O.Announce || r.AvailableBytes < Finder.AskSize) return; try { if (r.GetString(40) != Protocol.Tag) return; long stamp = r.GetLong(); var now = Environment.TickCount64; var (at, n) = _asked.GetValueOrDefault(from.Address); if (now - at > 1000) { if (_asked.Count > 2000) _asked.Clear(); (at, n) = (now, 0); } _asked[from.Address] = (at, n + 1); if (n > 10) return; var w = new NetDataWriter(); w.Put(Protocol.Tag); w.Put(stamp); w.Put(Protocol.Version); w.Put(s.O.Name, 60); w.Put(s.W.People.Count()); w.Put(s.O.MaxPlayers); w.Put(s.O.Password != ""); _m.SendUnconnectedMessage(w, from); } catch (Exception) { }
        };
        if (!_m.Start(s.O.Port)) throw new IOException($"Port {s.O.Port} is already in use");
    }
    public void Poll() => _m.PollEvents(); public void Dispose() { _s.Stop("The server closed"); _m.Stop(); }
    /// <summary>For tests: gone without a word, as when a machine loses power.</summary>
    public void Cut() => _m.Stop(false);
}

/// <summary>A client's connection.</summary>
public sealed class UdpJoin : IDisposable
{
    readonly NetManager _m; public Replica? R { get; private set; } public string Error { get; private set; } = ""; public bool Failed => Error != "" || R?.Stage == Replica.Step.Failed; public string Why => R is { Error: not "" } r ? r.Error : Error; readonly Task<IPEndPoint?> _find; bool _asked; /// <summary>The line went dead, or nobody answered: worth another try. Not set when the server said goodbye.</summary>
    public bool Dropped { get; private set; }
    public UdpJoin(string address, Identity id, string name, string password, Func<string, bool>? trust = null)
    {
        var l = new EventBasedNetListener(); _m = new NetManager(l) { ChannelsCount = 2, AutoRecycle = true, DisconnectTimeout = 12000, UpdateTime = 10 }; l.PeerConnectedEvent += p => R = new Replica(new UdpWire(p), id, name, password, trust); l.PeerDisconnectedEvent += (p, i) => { var why = UdpWire.Why(i, "The server closed the connection"); Dropped = R is not { Stage: Replica.Step.Failed } && i.Reason is DisconnectReason.Timeout or DisconnectReason.ConnectionFailed or DisconnectReason.HostUnreachable or DisconnectReason.NetworkUnreachable; if (R != null) R.Fail(why); Error = why; };
        l.NetworkReceiveEvent += (p, r, ch, how) => R?.Receive(r.GetRemainingBytesSpan(), how == DeliveryMethod.ReliableOrdered); _m.Start(); _find = Finder.Resolve(address);
    }
    public void Poll() { if (!_asked && _find.IsCompleted) { _asked = true; if (_find.Result is { } at) _m.Connect(at, Protocol.Tag); else Error = "There is no such address"; } _m.PollEvents(); }
    public void Dispose() { if (R is { Stage: not Replica.Step.Failed }) R.Leave(); _m.Stop(true); }
}

/// <summary>Looks for games: everything on the local network, and any addresses it is told to ask.</summary>
public sealed class Finder : IDisposable
{
    internal const int AskSize = 160; readonly NetManager _m; public readonly Dictionary<string, Found> Games = new(); readonly Dictionary<string, string> _names = new();
    public Finder()
    {
        var l = new EventBasedNetListener(); _m = new NetManager(l) { UnconnectedMessagesEnabled = true, AutoRecycle = true, UpdateTime = 10 };
        l.NetworkReceiveUnconnectedEvent += (from, r, _) => { try { if (r.GetString(40) != Protocol.Tag) return; long at = r.GetLong(); int v = r.GetInt(); var name = r.GetString(60); int n = r.GetInt(), max = r.GetInt(); bool pass = r.GetBool(); var ip = from.Address.IsIPv4MappedToIPv6 ? from.Address.MapToIPv4() : from.Address; var key = new IPEndPoint(ip, from.Port).ToString(); lock (_names) if (_names.TryGetValue(key, out var asked)) key = asked; if (Games.Count < 200 || Games.ContainsKey(key)) Games[key] = new(key, name, n, max, pass, v, (int)Math.Clamp(Environment.TickCount64 - at, 0, 9999)); } catch (Exception) { } }; _m.Start();
    }
    static NetDataWriter Question() { var w = new NetDataWriter(); w.Put(Protocol.Tag); w.Put(Environment.TickCount64); w.Put(new byte[AskSize]); return w; }
    public void Ask(int port = Protocol.Port) => _m.SendBroadcast(Question(), port);
    public async void Ask(string address) { try { if (await Resolve(address) is { } at) { lock (_names) _names[at.ToString()] = address; _m.SendUnconnectedMessage(Question(), at); } } catch (Exception) { } }
    public void Poll() => _m.PollEvents(); public void Dispose() => _m.Stop();
    /// <summary>Reads "name", "name:port", "1.2.3.4:port" or "[::1]:port".</summary>
    public static async Task<IPEndPoint?> Resolve(string a)
    {
        a = a.Trim(); int port = Protocol.Port; if (a == "" || a.Length > 260) return null; if (IPAddress.TryParse(a, out var plain)) return new(plain, port); int c = a.LastIndexOf(':'); if (c > 0) { if (!int.TryParse(a[(c + 1)..], out port) || port is < 1 or > 65535) return null; a = a[..c].Trim('[', ']'); } if (IPAddress.TryParse(a, out plain)) return new(plain, port);
        try { var l = await System.Net.Dns.GetHostAddressesAsync(a).ConfigureAwait(false); var ip = l.FirstOrDefault(x => x.AddressFamily == AddressFamily.InterNetwork) ?? l.FirstOrDefault(); return ip == null ? null : new(ip, port); } catch (SocketException) { return null; }
    }
}
