using System.Diagnostics; using ColdBlack.Net; using ColdBlack.Sim;
/// <summary>Many players at once against a server that is running, over real sockets: `dotnet run --project tests -- --load ADDRESS [players] [seconds] [password]`. They walk about, look round, talk now and then and use things.</summary>
static class Load
{
    public static int Run(string at, int n, int sec, string pass)
    {
        var l = new List<UdpJoin>(); var r = new Rng(3); var sw = Stopwatch.StartNew(); double next = 0; int k = 0; long from = 0; double since = 0;
        while (sw.Elapsed.TotalSeconds < sec)
        {
            if (l.Count < n && k % 12 == 0) l.Add(new UdpJoin(at, Identity.New(), "Bot " + (l.Count + 1), pass)); foreach (var j in l) j.Poll(); var now = sw.Elapsed.TotalSeconds; if (now < next) { Thread.Sleep(1); continue; } next = Math.Max(next + World.Dt, now - 0.1); k++;
            for (int i = 0; i < l.Count; i++) { if (l[i].R is not { } x) continue; int t = k + i * 41; x.Tick(new MoveInput(t / 50 % 3 - 1, 0, t / 90 % 2 == 0 ? 1 : -1, 0, Math.Sin(t / 37.0) * 0.03, Math.Sin(t / 61.0) * 0.004, t % 200 > 150, false, false, t % 300 < 20, false), null); if (t % 3000 == 0) x.Send(new CSay("Anybody selling a water pump?")); x.W?.Events.Clear(); }
            if (since == 0 && now > sec * 0.5) { since = now; from = l.Sum(j => j.R?.BytesIn ?? 0); }
        }
        var on = l.Where(j => j.R?.Stage == Replica.Step.Playing).ToList(); double kb = (l.Sum(j => j.R?.BytesIn ?? 0) - from) / 1024.0 / (sw.Elapsed.TotalSeconds - since) / Math.Max(1, on.Count); Console.WriteLine($"{on.Count} of {n} playing, {kb:0} KB/s to each, {on.DefaultIfEmpty().Average(j => j?.R?.Ping ?? 0):0} ms, {on.Sum(j => j.R!.Corrections)} corrections in {on.Sum(j => j.R!.Poses)} positions"); foreach (var g in l.Where(j => j.Failed).GroupBy(j => j.Why)) Console.WriteLine($"{g.Count()}: {g.Key}"); foreach (var j in l) j.Dispose(); return on.Count == n ? 0 : 1;
    }
}
