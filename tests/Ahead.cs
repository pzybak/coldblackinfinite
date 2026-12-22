using ColdBlack.Sim;

/// <summary>Work done ahead while a ship charges her jump drive (<c>sim/JumpAhead.cs</c>): a world doing it and one that does not (<see cref="World.Foresee"/>) must come out the same to the last digit.</summary>
static class AheadTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static void Quiet(World w) { var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } Run(w, 3); }
    static void Clear(World w, Ship s) { s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); }
    /// <summary>Two copies of one world, one working ahead and one not.</summary>
    static (World a, World b) Pair() { var a = World.Create(7, "Tester", false); var b = World.Create(7, "Tester", false); b.Foresee = false; Quiet(a); Quiet(b); return (a, b); }
    static void Both((World a, World b) w, Action<World> f) { f(w.a); f(w.b); }
    /// <summary>Lays a course for a star and starts the charge, from clear space with full tanks.</summary>
    static void Charge(World w, string star) { var s = w.Ships[0]; s.Fuel = s.FuelMax; s.JumpDest = star; Clear(w, s); Run(w, 0.1); w.ToggleJump(s); }
    static string Near(World w) => w.Stars.Near(w.Stars.Home, 7).Select(x => x.s).First(s => s.Id != Galaxy.Neighbour && JumpDrive.Route(w.Stars, StarSystem.Home, s.Id, JumpDrive.Mass(w.Ships[0])) is { Count: 1 }).Id;

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("work done ahead: a system nobody has built, made on a worker while the drive charges, comes out as if made on arrival", () =>
        {
            var w = Pair(); var to = Near(w.a); Both(w, x => Charge(x, to)); Run(w.a, 6); Run(w.b, 6); Is(w.a.Forwarded(to) && !w.a.Systems.ContainsKey(to), "nothing begun ahead");
            Both(w, x => Run(x, JumpDrive.Charge + JumpDrive.Transit)); Is(w.a.Foreseen == 1, $"the work done ahead was not used: {w.a.Foreseen}"); Is(w.a.Ships[0].SysId == to, "did not arrive");
            Both(w, x => Run(x, 90)); Is(w.a.Save() == w.b.Save(), "the worlds differ");
        });
        T("work done ahead: a system asleep most of a day is caught up step by step while the drive charges, the same as all at once on arrival; a save during it holds the books untouched", () =>
        {
            var w = Pair(); var to = Near(w.a); Both(w, x => { Charge(x, to); Run(x, JumpDrive.Charge + JumpDrive.Transit + 5); }); Is(w.a.Ships[0].SysId == to, "did not get there");
            Both(w, x => { Charge(x, StarSystem.Home); Run(x, JumpDrive.Charge + JumpDrive.Transit + 5); x.SetClock(x.Now + 20 * 3600); Run(x, 1); }); Is(!w.a.Systems[to].Awake, "it is not asleep");
            int used = w.a.Foreseen; Both(w, x => Charge(x, to)); Run(w.a, 4); Run(w.b, 4); int steps = w.a.AheadSteps_(to); Is(steps > 20, $"only {steps} steps ahead"); Is(w.a.Save() == w.b.Save(), "a save during the steps is not the save without them");
            Both(w, x => Run(x, JumpDrive.Charge + JumpDrive.Transit)); Is(w.a.Foreseen == used + 1, $"the steps were not used: {w.a.Foreseen - used}"); Both(w, x => Run(x, 60)); Is(w.a.Save() == w.b.Save(), "the worlds differ");
            Console.WriteLine($"        {steps} of the catch-up's steps taken in the first four seconds of the charge");
        });
        T("work done ahead: a charge stopped and begun again, and a wake that was not foreseen, put the books back and still come out the same", () =>
        {
            var w = Pair(); var to = Near(w.a); Both(w, x => { Charge(x, to); Run(x, JumpDrive.Charge + JumpDrive.Transit + 5); Charge(x, StarSystem.Home); Run(x, JumpDrive.Charge + JumpDrive.Transit + 5); x.SetClock(x.Now + 30 * 3600); Run(x, 1); });
            int used = w.a.Foreseen; Both(w, x => { Charge(x, to); Run(x, 5); x.ToggleJump(x.Ships[0]); Run(x, 2); }); Is(!w.a.Forwarded(to) && w.a.Save() == w.b.Save(), "a stopped charge left its work behind");
            Both(w, x => { x.ToggleJump(x.Ships[0]); Run(x, 6); }); Is(w.a.AheadSteps_(to) > 0, "no steps taken ahead"); Both(w, x => { x.Rouse(x.Systems[to]); Run(x, JumpDrive.Charge + JumpDrive.Transit); });   /* woken by somebody else, at another moment */ Is(w.a.Ships[0].SysId == to, "did not arrive"); Is(w.a.Foreseen == used, "work done for another moment was used");
            Both(w, x => Run(x, 60)); Is(w.a.Save() == w.b.Save(), "the worlds differ");
        });
    }
}
