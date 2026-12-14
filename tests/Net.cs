using ColdBlack.Net; using ColdBlack.Sim;
/// <summary>A connection that behaves as badly as it is told to, in ticks rather than real time so that every run is the same. Reliable messages are late but whole and in order; the others can also be lost, doubled or overtaken.</summary>
class BadLink(Rng r, int delay, int jitter, double loss)
{
    public readonly List<(int at, byte[] d, bool rel)> Up = new(), Down = new(); public int Now, LastUp, LastDown; public string? Why; public bool Dead; Rng _r = r;
    public class End(BadLink l, bool up) : IWire { public void Send(byte[] d, bool rel) => l.Put(up, d, rel); public void Close(string why) { l.Why ??= why; l.Dead = true; } public string Address => "test"; public int Ping => 0; }
    void Put(bool up, byte[] d, bool rel)
    {
        if (Dead) return; var q = up ? Up : Down; int at = Now + delay + (jitter > 0 ? (int)_r.Int(0, jitter) : 0);
        if (rel) { if (_r.Next() % 1000 < loss * 1000) at += delay * 2 + 6; ref int last = ref up ? ref LastUp : ref LastDown; at = last = Math.Max(at, last); } else if (_r.Next() % 1000 < loss * 1000) return; else if (_r.Next() % 50 == 0) q.Add((at + 3, d, rel)); q.Add((at, d, rel));
    }
    public IEnumerable<(byte[] d, bool rel)> Take(bool up) { var q = up ? Up : Down; var l = q.Where(x => x.at <= Now).ToList(); q.RemoveAll(x => x.at <= Now); return l.OrderBy(x => x.at).Select(x => (x.d, x.rel)); }
}
/// <summary>A server and some clients in one process.</summary>
class Lan
{
    public World W; public NetServer S; public List<(Replica r, BadLink l, NetServer.Client c, Func<Replica, (MoveInput, CFly?)> play)> C = new(); public List<string> Log = new(); double[] _debt = new double[200];
    public Lan(World w, ServerOptions? o = null) { W = w; S = new(w, o ?? new(), Identity.New()) { Log = Log.Add }; }
    public Replica Add(string name, int delay = 0, int jitter = 0, double loss = 0, Identity? id = null, string pass = "", Func<Replica, (MoveInput, CFly?)>? play = null, Func<string, bool>? trust = null)
    { var l = new BadLink(new Rng((ulong)C.Count + 5), delay, jitter, loss); var c = S.Connect(new BadLink.End(l, false)); var r = new Replica(new BadLink.End(l, true), id ?? Identity.New(), name, pass, trust); C.Add((r, l, c, play ?? (_ => (default, null)))); return r; }
    public void Run(double sec)
    {
        for (int t = 0; t < sec * 60; t++)
        {
            foreach (var (r, l, c, _) in C) { l.Now++; foreach (var (d, rel) in l.Take(true)) S.Receive(c, d, rel); } S.Before(); W.Events.Clear(); W.Tick(); S.After();
            for (int i = 0; i < C.Count; i++) { var (r, l, c, play) = C[i]; foreach (var (d, rel) in l.Take(false)) r.Receive(d, rel); for (_debt[i] += r.Rate; _debt[i] >= 1; _debt[i]--) { var (m, f) = r.Stage == Replica.Step.Playing ? play(r) : default; r.Tick(m, f); } }
        }
    }
}
