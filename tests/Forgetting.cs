using ColdBlack.Sim;

/// <summary>Forgetting systems and leaving untouched wrecks out of saves (<c>sim/Forget.cs</c>): a world that forgets, or is saved and loaded, must come out the same as one that keeps everything.</summary>
static class ForgetTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Quiet(World w) { var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } Run(w, 3); }
    static void Charge(World w, string star) { var s = w.Ships[0]; s.Fuel = s.FuelMax; s.JumpDest = star; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); Run(w, 0.1); w.ToggleJump(s); }
    static void Go(World w, string star) { Charge(w, star); Run(w, JumpDrive.Charge + JumpDrive.Transit + 5); }
    static string Near(World w) => w.Stars.Near(w.Stars.Home, 7).Select(x => x.s).First(s => s.Id != Galaxy.Neighbour && JumpDrive.Route(w.Stars, StarSystem.Home, s.Id, JumpDrive.Mass(w.Ships[0])) is { Count: 1 }).Id;
    /// <summary>Every wreck, in order of id: what is in memory, whatever order it was made again in.</summary>
    static string Wrecks(World w) => string.Join("\n", w.Wrecks.OrderBy(k => k.Id, StringComparer.Ordinal).Select(k => System.Text.Json.JsonSerializer.Serialize(k, World.Json)));

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("forgetting: untouched wrecks are left out of a save and come back from their seed; a changed one is kept", () =>
        {
            var a = World.Create(7, "Tester", false); Quiet(a); var k = a.Wrecks[1]; k.Loot["box0"].Clear();
            var s = a.Save(); var b = World.Load(s); int all = a.Wrecks.Count, kept = System.Text.Json.JsonDocument.Parse(s).RootElement.GetProperty("Wrecks").GetArrayLength();
            Is(kept == 1, $"{kept} of {all} wrecks saved"); Is(Wrecks(a) == Wrecks(b), "the wrecks loaded are not the ones saved");
            Run(a, 30); Run(b, 30); Is(a.Save() == b.Save() && Wrecks(a) == Wrecks(b), "the loaded world goes on otherwise");
            Console.WriteLine($"        save {s.Length / 1024} KB, {kept} of {all} wrecks in it");
        });
        T("forgetting: a system left asleep is forgotten, and entered again comes out the same as one kept", () =>
        {
            var a = World.Create(7, "Tester", false); var b = World.Create(7, "Tester", false); a.ForgetAfter = 3600; b.ForgetAfter = double.PositiveInfinity; Quiet(a); Quiet(b); var to = Near(a);
            foreach (var x in new[] { a, b }) { Go(x, to); x.Wrecks.FirstOrDefault(k => k.Id.StartsWith(to + "/"))?.Loot["box1"].Clear(); Go(x, StarSystem.Home); x.SetClock(x.Now + 3 * 3600); Run(x, 61); }
            Is(a.Systems[to].Forgotten && a.Forgot == 1 && !b.Systems[to].Forgotten, $"forgot {a.Forgot}"); Is(a.Wrecks.Count < b.Wrecks.Count, "its untouched wrecks are still held");
            Is(a.Save() == b.Save(), "a save with it forgotten is not the save with it kept");
            foreach (var x in new[] { a, b }) { Go(x, to); Run(x, 60); }
            Is(a.Remembered == 1 && a.Ships[0].SysId == to, $"remembered {a.Remembered}"); Is(a.Save() == b.Save() && Wrecks(a) == Wrecks(b), "the worlds differ after coming back");
        });
    }
}
