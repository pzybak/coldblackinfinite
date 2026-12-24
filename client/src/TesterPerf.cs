using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Frame times at galaxy scale: the star chart panned and zoomed across the whole disc and settled space, the sky turned past its nearby stars, and a ship arriving at another star.
/// `tools/shots.sh OUT perf-` prints, for each, the time between frames (mean, p99, worst), our own frame code's time and what the main thread allocates a frame.</summary>
public partial class Tester
{
    async Task PerfShots()
    {
        static void Seat(Player p) { p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
        static void Out(World w, Ship s) { s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); }
        void Chart(double ly, D3 at) { M.Ui.Stars(); M.Ui.StarSel = ""; M.Ui.MapLy = ly; M.Ui.MapAt = at; M.Ui.Stars(); }
        await Perf("perf-map-disc-pan", (w, p, s) => Seat(p), () => Chart(120000, M.W!.Stars.Centre with { Y = 0 }), i => M.Ui.MapAt += new D3(250, 0, 120));
        await Perf("perf-map-zoom-in", (w, p, s) => Seat(p), () => Chart(120000, M.W!.Stars.Home.Ly), i => M.Ui.MapLy = Math.Max(30, M.Ui.MapLy / 1.04));
        await Perf("perf-map-settled-pan", (w, p, s) => Seat(p), () => Chart(800, M.W!.Stars.Home.Ly), i => M.Ui.MapAt += new D3(3, 0, 1.5));
        await Perf("perf-map-near-pan", (w, p, s) => Seat(p), () => Chart(60, M.W!.Stars.Home.Ly), i => M.Ui.MapAt += new D3(0.4, 0, 0.2));
        await Perf("perf-sky", (w, p, s) => { Seat(p); Out(w, s); }, null, i => { var s = M.W!.Ships[0]; s.Rot = Quat.Axis(D3.Up, 0.01) * s.Rot; });
        await Perf("perf-flight", (w, p, s) => { Seat(p); Out(w, s); s.Throttle = 1; s.Vel = s.Rot * D3.Forward * 200; }, null, null);   /* steady flight at speed, to set against supercruise */
        await Perf("perf-cruise", (w, p, s) => { Seat(p); var b = w.Sys.Bodies[w.Site("home/st2")!.Body]; s.Pos = w.BodyNow[b.Id] + new D3(b.R * 60, 0, 0); s.Target = "home/st2"; s.Rot = Quat.Look(w.TargetPos(s) - s.Pos, D3.Up); s.Super = Sc.On; s.ScSpeed = 4e7; s.Autopilot = 1; s.ScCharge = 1; }, null, null);
        await Perf("perf-arrive", (w, p, s) => { Seat(p); Out(w, s); s.Fuel = s.FuelMax; s.JumpDest = "s1"; w.Tick(); w.ToggleJump(s); for (int i = 0; i < 60 * (JumpDrive.Charge + JumpDrive.Transit - 1.5); i++) w.Tick(); }, null, null, 420);
    }

    /// <summary>Sets a world up as <see cref="Shot"/> does, then measures n frames, calling step before each.</summary>
    async Task Perf(string name, Action<World, Player, Ship> set, Action? open, Action<int>? step, int n = 300)
    {
        if (Only != "" && !name.Contains(Only)) return; var w = World.Create(7, "Tester", false); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; }
        for (int i = 0; i < 400; i++) w.Tick(); In = default; set(w, w.Players[0], s); for (int i = 0; i < 20; i++) w.Tick(); M.Start(w, ""); await Frames(30); open?.Invoke(); await Frames(30);
        using var types = new Allocs();
        var dt = new List<double>(); var draw = new List<double>(); var tick = new List<double>(); var proc = new List<double>(); long alloc = 0, ta = 0, da = 0; int gc0 = GC.CollectionCount(0), gc2 = GC.CollectionCount(2); ulong last = Time.GetTicksUsec();
        for (int i = 0; i < n; i++)
        {
            step?.Invoke(i); long a0 = GC.GetAllocatedBytesForCurrentThread(); await Frames(1); alloc += GC.GetAllocatedBytesForCurrentThread() - a0;
            ulong now = Time.GetTicksUsec(); dt.Add((now - last) / 1000.0); last = now; draw.Add(M.DrawMs); tick.Add(M.TickMs); ta += M.TickAlloc; da += M.DrawAlloc; proc.Add(Performance.GetMonitor(Performance.Monitor.TimeProcess) * 1000);
        }
        GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{name}.png"); var o = dt.OrderBy(x => x).ToList(); int worst = dt.IndexOf(o[^1]);
        GD.Print($"{name}  frame: mean {dt.Average():0.0} ms, p99 {o[(int)(o.Count * 0.99)]:0.0}, worst {o[^1]:0.0} (frame {worst}); process (all scripts) mean {proc.Average():0.00} ms, worst {proc.Max():0.0}; world ticks mean {tick.Average():0.00}, worst {tick.Max():0.0}; our drawing mean {draw.Average():0.00}, worst {draw.Max():0.0}");
        GD.Print($"    allocated a frame: {alloc / n / 1024.0:0.0} KB on the main thread, of it {ta / n / 1024.0:0.0} KB in the world's ticks and {da / n / 1024.0:0.0} KB in our drawing; GCs gen0 {GC.CollectionCount(0) - gc0}, gen2 {GC.CollectionCount(2) - gc2}");
        foreach (var k in Enumerable.Range(0, n).OrderByDescending(k => proc[k]).Take(3)) GD.Print($"    frame {k}: {dt[k]:0.0} ms, process {proc[k]:0.0}, ticks {tick[k]:0.0}, drawing {draw[k]:0.0}");
        GD.Print("    allocated most (sampled, all threads): " + string.Join(", ", types.Top(10)));
        M.Ui.Current = ""; M.Ui.Close();
    }
    /// <summary>What is allocated, by type, from the runtime's own sampling (an event about every 100 KB).</summary>
    sealed class Allocs : System.Diagnostics.Tracing.EventListener
    {
        readonly Dictionary<string, long> _by = new(); bool _on;
        protected override void OnEventSourceCreated(System.Diagnostics.Tracing.EventSource s) { if (s.Name == "Microsoft-Windows-DotNETRuntime") EnableEvents(s, System.Diagnostics.Tracing.EventLevel.Verbose, (System.Diagnostics.Tracing.EventKeywords)1); _on = true; }
        protected override void OnEventWritten(System.Diagnostics.Tracing.EventWrittenEventArgs e)
        {
            if (!_on || e.EventName == null || !e.EventName.StartsWith("GCAllocationTick") || e.Payload == null) return; int ti = e.PayloadNames!.IndexOf("TypeName"), ai = e.PayloadNames.IndexOf("AllocationAmount64");
            if (ti < 0) return; var t = e.Payload[ti] as string ?? "?"; long a = ai >= 0 ? Convert.ToInt64(e.Payload[ai]) : 100000; lock (_by) _by[t] = _by.GetValueOrDefault(t) + a;
        }
        static readonly string[] Own = { "MoreEventInfo", "EventWrittenEventArgs", "ReadOnlyCollection", "System.Object[]", "WeakReference", "System.UInt16" };   /* the listener's own */
        public IEnumerable<string> Top(int n) { lock (_by) return _by.Where(x => !Own.Any(o => x.Key.Contains(o))).OrderByDescending(x => x.Value).Take(n).Select(x => $"{x.Key.Replace("ColdBlack.Sim.", "").Replace("ColdBlack.Client.", "").Replace("System.Collections.Generic.", "")} {x.Value >> 10} KB").ToList(); }
    }
}
