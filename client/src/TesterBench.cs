using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The map bench: the star chart with no route, a route of about a hundred jumps and one of thousands to a star by the galactic core, and the system map, each panned by dragging, zoomed with the wheel and clicked, through Godot's own input path.
/// `tools/shots.sh OUT bench-` prints for each phase the time between frames, the maps' own main-thread time (input, process, drawing and the side list's rebuilds), the GPU's and the render thread's time, and how many frames an input took to be drawn.
/// Under xvfb the time between frames is mostly the copy to the virtual screen (about 60 ms even with no menu open), so the maps' own time and the GPU's are the numbers to watch.</summary>
public partial class Tester
{
    async Task Benches()
    {
        static Star Toward(World w, double ly, double a) => w.Stars.Near(new D3(Math.Cos(a) * ly, 0, Math.Sin(a) * ly), 12)[0].s;
        static Star Core(World w, double k) { var g = w.Stars; var at = g.Home.Ly + (g.Centre - g.Home.Ly) * k; return g.Near(at with { Y = g.Centre.Y }, 12)[0].s; }
        if (("bench-chart-none").StartsWith(Only)) await ChartBench("bench-chart-none", (w, s) => null, 0);
        if (("bench-chart-100").StartsWith(Only)) await ChartBench("bench-chart-100", (w, s) => Toward(w, 640, 4.0), 0);
        if (("bench-chart-core").StartsWith(Only)) await ChartBench("bench-chart-core", (w, s) => Core(w, 0.95), 0);
        if (("bench-chart-core-pelican").StartsWith(Only)) await ChartBench("bench-chart-core-pelican", (w, s) => Core(w, 0.98), 0, "pelican");
        if (("bench-map").StartsWith(Only)) await MapBench("bench-map");
    }

    static void Seat(Player p) { p.Walking = true; p.Seated = true; p.Pos = new(0, 0, -7.35); p.Rot = Quat.Identity; p.Pitch = 0; }
    /// <summary>Per frame: the time since the last, the maps' own time, the GPU's and the render thread's.</summary>
    sealed class Phase { public readonly List<double> Dt = new(), Own = new(), Gpu = new(), Rcpu = new(), Lat = new(); public readonly Dictionary<string, double> Parts = new(); public Dictionary<string, double> Worst = new(); public double WorstOwn = -1; public int WorstGc; }
    static string Sum(string name, Phase p)
    {
        static double P(List<double> l, double q) { if (l.Count == 0) return 0; var o = l.OrderBy(x => x).ToList(); return o[Math.Min(o.Count - 1, (int)(o.Count * q))]; }
        return $"    {name,-7} frame mean {p.Dt.Average():0.0} ms p99 {P(p.Dt, 0.99):0.0} | maps' own code mean {p.Own.Average():0.00} ms p99 {P(p.Own, 0.99):0.00} worst {p.Own.Max():0.0} | gpu mean {p.Gpu.Average():0.00} ms | render cpu mean {p.Rcpu.Average():0.00} ms" + (p.Lat.Count > 0 ? $" | input to drawn: mean {p.Lat.Average():0.0} frames, worst {p.Lat.Max():0}" : "") + (p.Parts.Count > 0 ? "\n            parts a frame: " + string.Join(", ", p.Parts.OrderByDescending(x => x.Value).Select(x => $"{x.Key} {x.Value / p.Dt.Count:0.00} ms")) : "") + $"\n            worst frame {p.WorstOwn:0.0} ms (collections {p.WorstGc}): " + string.Join(", ", p.Worst.OrderByDescending(x => x.Value).Take(6).Select(x => $"{x.Key} {x.Value:0.00}")) + $", outside the parts {p.WorstOwn - p.Worst.Values.Sum():0.00}";
    }
    async Task<Phase> Measure(int n, Func<int, Task<long?>> step)
    {
        var p = new Phase(); var vr = GetViewport().GetViewportRid(); RenderingServer.ViewportSetMeasureRenderTime(vr, true); ulong last = Time.GetTicksUsec(); var wait = new List<(long key, ulong at)>();
        for (int i = 0; i < n; i++)
        {
            MapCost.Ms = 0; MapCost.Parts.Clear(); int gc0 = GC.CollectionCount(0); var key = await step(i); if (key is { } k) wait.Add((k, _pushed)); await Frames(1);
            ulong now = Time.GetTicksUsec(); p.Dt.Add((now - last) / 1000.0); last = now; p.Own.Add(MapCost.Ms); if (MapCost.Ms > p.WorstOwn) { p.WorstOwn = MapCost.Ms; p.Worst = new(MapCost.Parts); p.WorstGc = GC.CollectionCount(0) - gc0; } foreach (var (pk, pv) in MapCost.Parts) p.Parts[pk] = p.Parts.GetValueOrDefault(pk) + pv; p.Gpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeGpu(vr)); p.Rcpu.Add(RenderingServer.ViewportGetMeasuredRenderTimeCpu(vr));
            for (int j = wait.Count - 1; j >= 0; j--) if (MapCost.Key == wait[j].key) { p.Lat.Add(Math.Max(0, (long)MapCost.Frame - (long)wait[j].at)); wait.RemoveAt(j); } else if (Engine.GetProcessFrames() - wait[j].at > 30) { p.Lat.Add(30); wait.RemoveAt(j); }
        }
        return p;
    }
    ulong _pushed;
    /// <summary>Opens and closes a map ten times: the frame each opening lands in, and the maps' own time in it (building the screen included).</summary>
    async Task<Phase> Opening(Action open) => await Measure(20, async i => { if (i % 2 == 0) { M.Ui.Close(); await Frames(1); open(); } return null; });
    /// <summary>Feeds an event in as the window would: Godot takes it at the start of the next frame, so drawn on that frame is one frame after the push, the soonest there is.</summary>
    void Push(InputEvent e) { Godot.Input.ParseInputEvent(e); _pushed = Engine.GetProcessFrames(); }
    static InputEventMouseMotion Motion(Vector2 at, Vector2 rel, bool held) => new() { Position = at, GlobalPosition = at, Relative = rel, ButtonMask = held ? MouseButtonMask.Left : 0 };
    static InputEventMouseButton Button(Vector2 at, MouseButton b, bool down, bool dbl = false) => new() { Position = at, GlobalPosition = at, ButtonIndex = b, Pressed = down, DoubleClick = dbl, ButtonMask = down && b == MouseButton.Left ? MouseButtonMask.Left : 0 };

    /// <summary>Sets a world up as <see cref="Perf"/> does, with the ship's hold filled by <paramref name="cargo"/> tonnes (a heavier ship jumps shorter), the course set for the star given and its route planned, then opens the star chart on home and drags, wheels and clicks.</summary>
    async Task ChartBench(string name, Func<World, Ship, Star?> dest, double cargo, string? hull = null)
    {
        if (Only != "" && !name.Contains(Only)) return; var w = World.Create(7, "Tester", false); var s = w.Ships[0]; if (hull != null) s = Swap(w, s, hull); foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; }
        for (int i = 0; i < 400; i++) w.Tick(); In = default; Seat(w.Players[0]); s.Fuel = s.FuelMax; s.Cargo.Clear(); if (cargo > 0) s.Cargo["steel"] = (int)(cargo / JumpDrive.CargoTonnes / Items.Get("steel").Bulk); for (int i = 0; i < 20; i++) w.Tick(); M.Start(w, ""); await Frames(30);
        var to = dest(w, s); M.Ui.Stars(); M.Ui.MapLy = 60; M.Ui.MapAt = w.Stars.Home.Ly; var sw = System.Diagnostics.Stopwatch.StartNew(); string plan = "no route";
        if (to != null)
        {
            var got = await BenchPlan(to.Id, 300); plan = got is { } g ? $"{g.jumps} jumps, {g.ly:#,0} ly to {to.Name} ({to.Ly.Length:#,0} ly off), planned in {sw.Elapsed.TotalSeconds:0.00} s" : $"no route to {to.Name} after {sw.Elapsed.TotalSeconds:0.0} s";
        }
        M.Ui.Stars(); await Frames(30); var view = All(GetTree().Root).OfType<StarMapView>().First(); var rect = view.GetGlobalRect(); var mid = rect.GetCenter();
        GD.Print($"{name}: {s.H.Name} at {JumpDrive.Mass(s):0} t, reach {JumpDrive.Range(s):0.00} ly; {plan}");
        long K() => MapCost.Of(M.Ui.MapAt.X, M.Ui.MapAt.Z, M.Ui.MapLy, M.Ui.StarSel);
        GD.Print(Sum("open", await Opening(() => M.Ui.Stars()))); M.Ui.Stars(); await Frames(10);
        var idle = await Measure(90, i => Task.FromResult<long?>(null)); GD.Print(Sum("idle", idle));
        Push(Motion(mid, Vector2.Zero, false)); Push(Button(mid, MouseButton.Left, true)); await Frames(2); var at = mid;
        var pan = await Measure(150, i => { var d = new Vector2(i % 60 < 30 ? 7 : -7, i % 40 < 20 ? 3 : -3); at += d; Push(Motion(at, d, true)); return Task.FromResult<long?>(null); });
        Push(Button(at, MouseButton.Left, false)); await Frames(2); pan.Lat.Clear(); GD.Print(Sum("pan", pan));
        var zoom = await Measure(160, async i => { if (i % 4 != 0) return null; var e = Button(mid + new Vector2(40, -30), i / 4 % 40 < 20 ? MouseButton.WheelUp : MouseButton.WheelDown, true); var before = K(); Push(e); await Frames(1); return K() == before ? null : K(); });
        GD.Print(Sum("zoom", zoom));
        M.Ui.MapLy = 40; M.Ui.MapAt = w.Stars.Home.Ly; await Frames(10); var stars = w.Stars.Near(w.Stars.Home, 14).Select(x => x.s).Where(x => x.Id != w.SysHere).Take(12).ToList();
        var pick = await Measure(120, async i => { if (i % 10 != 0) return null; var st = stars[i / 10 % stars.Count]; double px = Math.Min(rect.Size.X, rect.Size.Y) / M.Ui.MapLy; var q = rect.Position + rect.Size / 2 + new Vector2((float)((st.Ly.X - M.Ui.MapAt.X) * px), (float)((st.Ly.Z - M.Ui.MapAt.Z) * px)); Push(Motion(q, Vector2.Zero, false)); await Frames(1); Push(Button(q, MouseButton.Left, true)); Push(Button(q, MouseButton.Left, false)); await Frames(1); return K(); });
        GD.Print(Sum("select", pick)); GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{name}.png");
        Check(M.Ui.Plans.Asked == null && (to == null ? M.Ui.Plans.Done == null : M.Ui.Plans.Done?.Ask.To == to.Id), $"{name}: choosing {stars.Count} stars planned nothing");
        double own = new[] { idle, pan, zoom, pick }.Average(x => x.Own.Average()), slow = double.TryParse(System.Environment.GetEnvironmentVariable("CBI_SLOW"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var k) && k >= 1 ? k : 1;
        Check(own < 6 * slow && pan.Own.Max() < 25 * slow && zoom.Lat.Count > 0 && zoom.Lat.Max() <= 1, $"{name}: the chart's own code {own:0.00} ms a frame (under {6 * slow:0}), panning at worst {pan.Own.Max():0.0} ms (under {25 * slow:0}), the wheel drawn on the frame it came");
        M.Ui.Current = ""; M.Ui.Close();
    }

    /// <summary>The system map: dragged, wheeled and clicked as the chart is.</summary>
    async Task MapBench(string name)
    {
        if (Only != "" && !name.Contains(Only)) return; var w = World.Create(7, "Tester", false); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; }
        for (int i = 0; i < 400; i++) w.Tick(); In = default; Seat(w.Players[0]); for (int i = 0; i < 20; i++) w.Tick(); M.Start(w, ""); await Frames(30); M.Ui.Nav(); await Frames(30);
        var view = All(GetTree().Root).OfType<MapView>().First(); var rect = view.GetGlobalRect(); var mid = rect.GetCenter(); GD.Print($"{name}: the {w.Sys.Name} system, {w.Sys.Sites.Count} places");
        GD.Print(Sum("open", await Opening(() => M.Ui.Nav()))); M.Ui.Nav(); await Frames(10); view = All(GetTree().Root).OfType<MapView>().First(); rect = view.GetGlobalRect(); mid = rect.GetCenter();
        var idle = await Measure(90, i => Task.FromResult<long?>(null)); GD.Print(Sum("idle", idle));
        Push(Motion(mid, Vector2.Zero, false)); Push(Button(mid, MouseButton.Left, true)); await Frames(2); var at = mid;
        var pan = await Measure(150, i => { var d = new Vector2(i % 60 < 30 ? 7 : -7, i % 40 < 20 ? 3 : -3); at += d; Push(Motion(at, d, true)); return Task.FromResult<long?>(null); });
        Push(Button(at, MouseButton.Left, false)); await Frames(2); GD.Print(Sum("pan", pan));
        var zoom = await Measure(160, async i => { if (i % 4 != 0) return null; Push(Button(mid + new Vector2(40, -30), i / 4 % 40 < 20 ? MouseButton.WheelUp : MouseButton.WheelDown, true)); await Frames(0); return null; });
        GD.Print(Sum("zoom", zoom));
        var pick = await Measure(120, async i => { if (i % 10 != 0) return null; var q = mid + new Vector2(-200 + i * 3, 40); Push(Motion(q, Vector2.Zero, false)); await Frames(1); Push(Button(q, MouseButton.Left, true)); Push(Button(q, MouseButton.Left, false)); return null; });
        GD.Print(Sum("select", pick)); GetViewport().GetTexture().GetImage().SavePng($"{Dir}/{name}.png");
        double own = new[] { idle, pan, zoom, pick }.Average(x => x.Own.Average()), slow = double.TryParse(System.Environment.GetEnvironmentVariable("CBI_SLOW"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var k) && k >= 1 ? k : 1;
        Check(own < 5 * slow, $"{name}: the map's own code {own:0.00} ms a frame (under {5 * slow:0})");
        M.Ui.Current = ""; M.Ui.Close();
    }

    /// <summary>Plans the route to a star as the chart's plan button does, and sets the course when it is done (as "Set jump course" does): the jumps and light years, or null for none.</summary>
    async Task<(int jumps, double ly)?> BenchPlan(string id, double secs)
    {
        M.Ui.StarSel = id; M.Ui.Course(id); var sw = System.Diagnostics.Stopwatch.StartNew(); while (sw.Elapsed.TotalSeconds < secs && M.Ui.Plans.Busy) await Frames(1); await Frames(3);
        return M.Ui.ShownCourse(id) is { Legs: { } l } c ? (l.Count, c.Ly) : null;
    }
}
