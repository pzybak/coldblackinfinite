using System.Diagnostics; using ColdBlack.Sim;

/// <summary>What each part of going to another star costs the server, measured one at a time: `dotnet run -c Release --project tests -- --hitches [SEED]`.</summary>
static partial class Career
{
    public static int Hitches(ulong seed)
    {
        var w = World.Create(seed, "Bot1", false, true); var stars = w.Stars.Near(w.Stars.Home, 40).Select(x => x.s).Take(40).ToList(); var sw = new Stopwatch();
        double Ms(Action a) { sw.Restart(); a(); return sw.Elapsed.TotalMilliseconds; }
        foreach (var s in stars.Take(3)) StarSystem.Of(s);   /* warm */
        var gen = stars.Select(s => Ms(() => StarSystem.Of(s))).ToList(); Console.WriteLine($"  generate a system: mean {gen.Average():0.0} ms, worst {gen.Max():0.0} ({stars.Count} stars within 40 ly)");
        var chart = stars.Select(s => Ms(() => w.Chart(s.Id))).ToList(); Console.WriteLine($"  chart a system: mean {chart.Average():0.0} ms, worst {chart.Max():0.0}");
        var prime = stars.Take(10).Select(s => { var sys = StarSystem.Of(s); return Ms(() => w.Prime(sys)); }).ToList(); Console.WriteLine($"  prime its economy (600 minutes): mean {prime.Average():0.0} ms, worst {prime.Max():0.0}");
        var build = stars.Take(15).Select(s => Ms(() => w.Build(s.Id))).ToList(); Console.WriteLine($"  build a system: mean {build.Average():0.0} ms, worst {build.Max():0.0}");
        // a day asleep: the systems just built, woken a day later
        w.SetClock(w.Now + 86400); var rouse = stars.Take(15).Select(s => Ms(() => { w.Rouse(w.Systems[s.Id]); w.Systems[s.Id].Awake = false; })).ToList(); Console.WriteLine($"  wake a system asleep a day: mean {rouse.Average():0.0} ms, worst {rouse.Max():0.0}");
        var minute = stars.Take(15).Select(s => { var x = w.Systems[s.Id]; w.Enter(s.Id); return Ms(() => { x.Econ.Tick(x.Sys, x.Econ.NextTick); x.Econ.NextTick += 60; }); }).ToList(); w.Look(); Console.WriteLine($"  a minute of a running system's economy: mean {minute.Average():0.00} ms, worst {minute.Max():0.0}");
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); long m0 = GC.GetTotalMemory(true); foreach (var s in stars.Skip(15).Take(20)) w.Build(s.Id); GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); long m1 = GC.GetTotalMemory(true);
        Console.WriteLine($"  memory: {(m1 - m0) / 20 / 1024} KB a built system; {w.Systems.Count} built, {w.ChartCount} charts");
        w.SaveAll = true; var all = w.Save(); w.SaveAll = false; var save = Ms(() => w.Save()); var json = w.Save();
        Console.WriteLine($"  save {json.Length / 1024} KB in {save:0} ms with {w.Systems.Count} systems (every wreck: {all.Length / 1024} KB): {SaveParts(json)}; {json.Length / w.Systems.Count / 1024} KB a system");
        all = json = ""; GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); m1 = GC.GetTotalMemory(true); var forget = w.Systems.Values.Where(x => !x.Awake && x.Id != StarSystem.Home).ToList(); var fm = Ms(() => { foreach (var x in forget) w.Forget(x); }) / forget.Count;
        GC.Collect(); GC.WaitForPendingFinalizers(); GC.Collect(); long m2 = GC.GetTotalMemory(true); Console.WriteLine($"  forget a system: {fm:0.0} ms; {forget.Count} forgotten, {(m1 - m2) / 1024 / forget.Count} KB let go each; {w.Wrecks.Count} wrecks still held");
        var back = forget.Take(15).Select(x => Ms(() => w.Enter(x.Id))).ToList(); w.Look(); Console.WriteLine($"  remember one, on the main thread: mean {back.Average():0.0} ms, worst {back.Max():0.0}");
        return 0;
    }
}
