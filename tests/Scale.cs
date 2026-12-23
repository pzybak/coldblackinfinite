using System.Diagnostics; using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>The galaxy under load: many career bots spread over many systems of one world, served by the dedicated server's own code (<see cref="NetServer"/>) to clients that only count what they are sent.
/// Some stay and trade in their own system, a quarter wander from star to star (building new systems and waking sleeping ones). Measures each server tick (mean, p99, worst), memory, systems built, awake and asleep, bytes sent to each client, and the save.
/// `dotnet run -c Release --project tests -- --scale [PLAYERS] [SYSTEMS] [GAME MINUTES] [SEED]`; the defaults (32 players, 16 systems, 8 game minutes) take about a minute. A longer run, for overnight: `--scale 32 16 600`.</summary>
static partial class Career
{
    /// <summary>A connection that keeps what is sent until it is muted, then only counts it: a client that has joined and is no longer read.</summary>
    sealed class Pipe : IWire { public readonly Queue<(byte[] d, bool rel)> Q = new(); public bool Mute; public long Bytes; public void Send(byte[] d, bool rel) { Bytes += d.Length; if (!Mute) Q.Enqueue((d, rel)); } public void Close(string why) { } public string Address => "pipe"; public int Ping => 0; }

    sealed partial class Bot
    {
        /// <summary>The station it first flies to (home's first if null); 0 a career as usual, 1 staying in its own system, 2 wandering from star to star.</summary>
        public string? First; public int Roams; public int RoamEvery = 3; public int Roamed;
        /// <summary>Every few trips, a jump to another star within one jump that has two orbital stations or more, and on to one of them. Jobs here are given up first.</summary>
        IEnumerable<bool> Roam()
        {
            if (Trips < _abroad || S.Dock != DockState.Docked) yield break; _abroad = Trips + RoamEvery; bool ok = false;
            foreach (var c in P.Jobs.ToList()) foreach (var x in Say(new CTrade("quit", c.Id))) yield return x;
            foreach (var (g, n) in S.Cargo.ToList()) if (n > 0 && St(Here).Bid(g) > 0 && !VehicleDef.IsVehicle(g)) foreach (var x in Say(new CTrade("sell", g, n, true))) yield return x;
            if (S.Fuel < S.FuelMax - 1) foreach (var x in Say(new CTrade("fuel"))) yield return x;
            double reach = JumpDrive.Range(JumpDrive.Mass(S)) * 0.95; var here = W.StarOf(S.SysId);
            var near = W.Stars.Near(here, reach).Select(x => x.s).Where(s => s.Id != S.SysId && Tradeable(W, s.Id)).ToList(); if (near.Count == 0) yield break;
            var to = near[(int)(Rng.Hash((ulong)Trips, _id + Roamed) % (ulong)near.Count)]; Roamed++;
            foreach (var x in Jump(to.Id, r => ok = r)) yield return x; if (!ok) yield break;
            var there = W.SystemFor(to.Id).Econ.Stations.Where(o => Go(o.Id) && W.Site(o.Id)?.Ground == "").ToList(); if (there.Count == 0) { Bad($"no station at {to.Name}"); yield break; }
            foreach (var x in Fly(there.MinBy(o => (W.SiteNow[o.Id].pos - S.Pos).Length)!.Id, r => ok = r)) yield return x;
        }
    }
    /// <summary>A star whose system a bot can trade in: two orbital stations or more (read from its chart, not built).</summary>
    static bool Tradeable(World w, string id) => w.Chart(id) is { } c && c.Sites.Count(x => x.Def == "station" && x.Ground == "" && x.Type != "City") >= 2;

    public static int Scale(int players, int systems, double minutes, ulong seed)
    {
        Console.WriteLine($"  {players} players across {systems} systems for {minutes} game minutes, seed {seed}");
        var w = World.Empty(seed, false, true); w.Rules.Protect = Protection.OfflineSafe; var issues = new List<string>(); void Bad(string x) { if (issues.Count < 200) issues.Add($"{w.Now / 60:0.0} min: {x}"); }
        var net = new NetServer(w, new() { MaxPlayers = 200 }, Identity.New());
        // the systems: home and the nearest stars two orbital stations or more, built by sending a ship there
        var sw = Stopwatch.StartNew(); var stars = new List<string> { StarSystem.Home }; foreach (var (s, _) in w.Stars.Near(w.Stars.Home, 60)) { if (stars.Count >= systems) break; if (Tradeable(w, s.Id)) stars.Add(s.Id); }
        Console.WriteLine($"  chose {stars.Count} systems in {sw.ElapsedMilliseconds} ms: {string.Join(", ", stars.Select(s => w.StarOf(s).Name))}");
        // everybody joins through the server's own handshake; once in, their client is no longer read, only counted
        var ends = new List<(Replica r, Pipe up, Pipe down, NetServer.Client c, Identity id)>();
        for (int i = 0; i < players; i++) { var id = Identity.New(); net.O.Admins.Add(Identity.Name(id.Public)); var up = new Pipe(); var down = new Pipe(); var c = net.Connect(down); ends.Add((new Replica(up, id, "Bot" + (i + 1), ""), up, down, c, id)); }
        void Pump() { foreach (var (r, up, down, c, _) in ends) { while (up.Q.TryDequeue(out var m)) net.Receive(c, m.d, m.rel); while (down.Q.TryDequeue(out var m)) r.Receive(m.d, m.rel); if (c.Player != null && !down.Mute) { down.Mute = true; down.Q.Clear(); } } }
        void Step() { Pump(); net.Before(); w.Events.Clear(); w.Tick(); net.After(); }
        for (int k = 0; k < 600 && ends.Any(e => e.c.Player == null); k++) Step();
        if (ends.Any(e => e.c.Player == null)) { Console.WriteLine("  not everybody got in"); return 1; }
        // each to a station in their system: ship moved there as a jump would, then docked
        for (int i = 0; i < players; i++) { var p = ends[i].c.Player!; var sys = stars[i % stars.Count]; if (sys != StarSystem.Home) w.Submit(p.Id, new CCheat("star " + sys)); Step(); var st = Stations(w, sys)[i / stars.Count % Stations(w, sys).Count]; w.Submit(p.Id, new CCheat("dock " + StarSystem.Local(st.Id))); w.Submit(p.Id, new CCheat("fill")); w.Submit(p.Id, new CCheat("board")); Step(); if (w.Mine(p)!.DockedAt != st.Id) Bad($"{p.Name} not docked at {st.Id}: {w.Mine(p)!.DockedAt}"); }
        for (int k = 0; k < 60; k++) Step();
        var bots = new List<Bot>(); for (int i = 0; i < players; i++) { var p = ends[i].c.Player!; var ms0 = w.Mine(p)!; p.Credits = 20000; p.Frame = ms0.Id; p.Pos = ms0.Def.Stand; p.Walking = true; p.Seated = false; var sys = stars[i % stars.Count]; var l = Stations(w, sys); bots.Add(new Bot(() => w, p.Id, Bad) { First = l[(i / stars.Count + 1) % l.Count].Id, Roams = i % 4 == 3 ? 2 : 1, _abroad = i % 4 == 3 ? 1 : 0 }); }
        var runs = bots.Select(b => b.Play().GetEnumerator()).ToList(); var live = runs.Select(_ => true).ToList();
        // the run: bots outside the clock, the server's tick (inputs, world, what is sent) on it
        var ms = new List<double>(); var worst = new List<(double ms, double at, string what)>(); long alloc = 0, sent0 = 0; double from = w.Now; int built0 = w.Systems.Count; var built = new List<(string id, double ms)>(); var roused = new List<(string id, double ms)>();
        using var types = Environment.GetEnvironmentVariable("CBI_ALLOCS") != null ? new Allocs() : null;   /* what the ticks allocate, by type: sampled, and slows the run a little */
        int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2); double nextFight = Environment.GetEnvironmentVariable("CBI_NOFIGHTS") != null ? double.MaxValue : w.Now + 60; int fights = 0, peakAi = 0; sw.Restart(); double end = w.Now + minutes * 60, warm = w.Now + 30;
        while (w.Now < end)
        {
            Pump();   /* no net.Before: the bots are these clients' hands, and hold their own controls as a client would */
            for (int i = 0; i < runs.Count; i++) if (live[i]) { try { bots[i].Feed(); live[i] = runs[i].MoveNext(); } catch (Exception ex) { Bad($"Bot{i + 1} threw: {ex.GetType().Name}: {ex.Message} at {ex.StackTrace?.Split('\n').FirstOrDefault()?.Trim()}"); live[i] = false; } }
            var sys0 = w.Systems.Keys.ToHashSet(); var awake0 = w.Systems.Values.Where(x => x.Awake).Select(x => x.Id).ToHashSet(); long a0 = GC.GetAllocatedBytesForCurrentThread(); var t = Stopwatch.GetTimestamp();
            w.Events.Clear(); w.Tick(); net.After();
            double d = Stopwatch.GetElapsedTime(t).TotalMilliseconds; long a1 = GC.GetAllocatedBytesForCurrentThread();
            foreach (var e in w.Events) if (e.Kind == "msg") foreach (var b in bots) b.Heard(e);
            if (w.Now >= nextFight) { nextFight = w.Now + 45; foreach (var sh in w.Ships.Where(x => x.Owner != "" && !World.IsNpc(x) && x.Ai == null && x.Dock == DockState.Free && x.Super == Sc.Off && !x.Destroyed).GroupBy(x => x.SysId).Select(g => g.First()).ToList()) if (!w.Wings.Any(g => g.Mark == sh.Id) && w.Muster("pirate", sh, 4000) != null) fights++; }   /* a crew at one flying ship in each system every 45 s, the worst the ambushes would do */
            peakAi = Math.Max(peakAi, w.Ships.Count(x => x.Ai != null));
            if (w.Now < warm) continue; if (sent0 == 0) { sent0 = ends.Sum(e => e.c.BytesOut); from = w.Now; }
            ms.Add(d); alloc += a1 - a0; var news = w.Systems.Keys.Where(k => !sys0.Contains(k)).ToList(); var woke = w.Systems.Values.Where(x => x.Awake && !awake0.Contains(x.Id) && sys0.Contains(x.Id)).Select(x => x.Id).ToList();
            foreach (var n in news) built.Add((n, d)); foreach (var n in woke) roused.Add((n, d));
            if (d > 8) worst.Add((d, w.Now, string.Join(" ", news.Select(n => "built " + n).Concat(woke.Select(n => "woke " + n)))));
        }
        double wall = sw.Elapsed.TotalSeconds, game = w.Now - from; ms.Sort(); double P(double q) => ms[Math.Min(ms.Count - 1, (int)(ms.Count * q))];
        long bytes = ends.Sum(e => e.c.BytesOut) - sent0; var awake = w.Systems.Values.Count(x => x.Awake);
        Console.WriteLine($"\n  {ms.Count} ticks ({game / 60:0.0} game min) in {wall:0.0} s");
        Console.WriteLine($"  server tick: mean {ms.Average():0.00} ms, p50 {P(0.5):0.00}, p99 {P(0.99):0.00}, p99.9 {P(0.999):0.00}, worst {ms[^1]:0.0}; {alloc / ms.Count / 1024.0:0.0} KB allocated a tick; GCs gen0 {GC.CollectionCount(0) - gc0}, gen2 {GC.CollectionCount(2) - gc2}");
        foreach (var x in worst.OrderByDescending(x => x.ms).Take(8)) Console.WriteLine($"    {x.ms,6:0.0} ms at {x.at / 60:0.00} min {x.what}");
        Console.WriteLine($"  systems: {w.Systems.Count} built ({w.Systems.Count - built0} in the run), {awake} awake, {w.Systems.Count - awake} asleep, {w.Systems.Values.Count(x => x.Forgotten)} forgotten (forgot {w.Forgot}, remembered {w.Remembered}); charts {w.ChartCount}");
        foreach (var b in built) Console.WriteLine($"    built {b.id} in a {b.ms:0.0} ms tick"); foreach (var b in roused) Console.WriteLine($"    woke {b.id} in a {b.ms:0.0} ms tick");
        Console.WriteLine($"  fights: {fights} wings mustered at players, {peakAi} computer-flown ships at once at most, {w.Piracy.Count} pirate reports");
        Console.WriteLine($"  network: {bytes / Math.Max(1, game) / players / 1024.0:0.00} KB a game second to each client ({players} clients)");
        if (types != null) Console.WriteLine("  allocated most: " + string.Join(", ", types.Top(16)));
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); Console.WriteLine($"  memory: {GC.GetTotalMemory(true) >> 20} MB managed, {Environment.WorkingSet >> 20} MB working set");
        sw.Restart(); var json = w.Save(); double save = sw.Elapsed.TotalMilliseconds; sw.Restart(); w.Save(); double save2 = sw.Elapsed.TotalMilliseconds; w.SaveAll = true; sw.Restart(); var every = w.Save(); double save3 = sw.Elapsed.TotalMilliseconds; w.SaveAll = false; sw.Restart(); var back = World.Load(json); double load = sw.Elapsed.TotalMilliseconds;
        Console.WriteLine($"  save: {json.Length / 1024} KB in {save:0} ms, {save2:0} ms the next time; with every wreck {every.Length / 1024} KB in {save3:0} ms (loaded in {load:0} ms); {SaveParts(json)}");
        foreach (var b in bots) Console.WriteLine("    " + b.Line() + (b.Roams == 2 ? $"  roamed {b.Roamed}" : ""));
        Console.WriteLine($"  {issues.Count} issues"); foreach (var g in issues.GroupBy(i => i[(i.IndexOf(':') + 2)..].Split(':')[0]).OrderByDescending(g => g.Count()).Take(20)) Console.WriteLine($"    {g.Count(),4} x {g.First()}");
        return 0;
    }
    /// <summary>A system's orbital stations a bot docks at, its chart's if it is not built.</summary>
    static List<SiteDef> Stations(World w, string sys) => w.Chart(sys)!.Sites.Where(x => x.Def == "station" && x.Ground == "" && x.Type != "City").ToList();
    /// <summary>The biggest parts of a save, by top-level key.</summary>
    static string SaveParts(string json)
    {
        using var d = System.Text.Json.JsonDocument.Parse(json); return string.Join(", ", d.RootElement.EnumerateObject().Select(p => (p.Name, n: p.Value.GetRawText().Length)).OrderByDescending(x => x.n).Take(6).Select(x => $"{x.Name} {x.n / 1024} KB"));
    }
    /// <summary>What is allocated, by type, from the runtime's own sampling (an event about every 100 KB). Its own events are left out.</summary>
    sealed class Allocs : System.Diagnostics.Tracing.EventListener
    {
        readonly Dictionary<string, long> _by = new();
        protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource s) { if (s.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(s, System.Diagnostics.Tracing.EventLevel.Verbose, (System.Diagnostics.Tracing.EventKeywords)1); }
        protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e)
        {
            if (e.EventName == null || !e.EventName.StartsWith("GCAllocationTick") || e.Payload == null || e.PayloadNames == null) return; int ti = e.PayloadNames.IndexOf("TypeName"), ai = e.PayloadNames.IndexOf("AllocationAmount64"); if (ti < 0) return;
            var t = e.Payload[ti] as string ?? "?"; long a = ai >= 0 ? Convert.ToInt64(e.Payload[ai]) : 100000; lock (_by) _by[t] = _by.GetValueOrDefault(t) + a;
        }
        static readonly string[] Own = { "MoreEventInfo", "EventWrittenEventArgs", "ReadOnlyCollection", "System.Object[]", "WeakReference", "System.UInt16" };
        public IEnumerable<string> Top(int n) { lock (_by) return _by.Where(x => !Own.Any(o => x.Key.Contains(o))).OrderByDescending(x => x.Value).Take(n).Select(x => $"{x.Key.Replace("ColdBlack.Sim.", "")} {x.Value >> 20} MB").ToList(); }
    }
}
