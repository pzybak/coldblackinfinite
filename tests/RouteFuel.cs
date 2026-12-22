using System.Diagnostics; using ColdBlack.Sim;

/// <summary>Routes that count the fuel: which stars sell it, worked out without building them, and courses whose every stretch between two such stars a full tank can fly; a full Pelican gets out of home's neighbourhood.</summary>
static class RouteFuelTests
{
    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("fuel stops: whether a star sells fuel is worked out from its first rolls, and agrees with the system built in full", () =>
        {
            var g = Galaxy.Of(7); var stars = g.Near(g.Home, 40).Select(x => x.s).Take(45).Concat(g.Near(g.Home.Ly + new D3(450, 0, 0), 25).Select(x => x.s).Take(30)).ToList(); int bad = 0, yes = 0;
            foreach (var s in stars) { var sys = s.Id is StarSystem.Home or Galaxy.Neighbour ? StarSystem.Generate(s.Seed, s.Id) : StarSystem.Generate(s.Seed, s.Id, s); bool real = sys.Sites.Any(x => x.Def == "station" && x.Ground == ""); if (real) yes++; if (g.Fuelled(s) != real) { bad++; Console.WriteLine($"        {s.Name} ({sys.Character}): said {g.Fuelled(s)}, has a station {real}"); } }
            Console.WriteLine($"        {yes} of {stars.Count} sell fuel"); Is(bad == 0, $"{bad} stars wrong"); Is(yes > 10 && yes < stars.Count, "a sample with no variety proves nothing");
        });
        T("fuel stops: a long course never needs more than a full tank between two stars that sell fuel, and says where to fill up", () =>
        {
            var g = Galaxy.Of(7); var k = HullDef.Kestrel; double mass = k.Mass + k.Fuel * JumpDrive.FuelTonnes; var far = g.Near(g.Home, 160).Select(x => x.s).Where(s => s.Ly.Length > 120 && s.Ly.Length < 160).OrderBy(s => s.Id).First();
            var sw = Stopwatch.StartNew(); var legs = JumpDrive.Route(g, g.Home.Id, far.Id, mass, false, k.Drive, k.Fuel, k.Fuel); double ms = sw.Elapsed.TotalMilliseconds; var plain = JumpDrive.Route(g, g.Home.Id, far.Id, mass);
            Is(legs != null && legs.Count > 0 && plain != null, "no course"); Is(plain!.Sum(l => l.Fuel) > k.Fuel, "the course fits one tank: it proves nothing");
            double perLy = JumpDrive.Fuel(mass, 1), f = k.Fuel; int stops = 0;
            for (int i = 0; i < legs!.Count; i++) { var l = legs[i]; if (l.Refuel) { Is(g.Fuelled(l.From), $"fills up at {l.From.Name}, which sells no fuel"); f = k.Fuel; stops++; } f -= perLy * l.Ly; Is(f > -1e-6, $"runs dry on the jump {l.From.Name} to {l.To.Name}: {f:0.0} left"); }
            Console.WriteLine($"        {far.Name}, {far.Ly.Length:0} ly: {legs.Count} jumps and {stops} fill-ups by fuel ({plain.Count} jumps not counting it), planned in {ms:0} ms");
            Is(stops > 0, "no fill-ups on a course longer than a tank");
            var low = JumpDrive.Route(g, g.Home.Id, far.Id, mass, false, k.Drive, k.Fuel, 10); Is(low != null && low[0].Refuel, "with 10 fuel at a star that sells it, the first jump does not start with a fill-up");
        });
        T("fuel stops: away from any fuel with too little left there is no way, and the drive says so rather than out of reach", () =>
        {
            var g = Galaxy.Of(7); var k = HullDef.Kestrel; double mass = k.Mass; var dry = g.Near(g.Home, 60).Select(x => x.s).First(s => !g.Fuelled(s)); var to = g.Near(dry, 30).Select(x => x.s).First(s => s.Id != dry.Id && (s.Ly - dry.Ly).Length > 12);
            Is(JumpDrive.Route(g, dry.Id, to.Id, mass, false, 1, k.Fuel, 1) == null, "a course from a star that sells no fuel on 1 fuel"); Is(JumpDrive.Route(g, dry.Id, to.Id, mass) != null, "no course even without counting fuel: pick another pair");
        });
        T("jump drives: a Pelican's bigger drive gets her out of home's neighbourhood with a full hold", () =>
        {
            var g = Galaxy.Of(7); var h = HullDef.Pelican; double full = h.Mass + h.Hold * JumpDrive.CargoTonnes + h.Fuel * JumpDrive.FuelTonnes; var far = g.Near(g.Home, 40).Select(x => x.s).Where(s => s.Ly.Length > 30).OrderBy(s => s.Id).First();
            Console.WriteLine($"        a full Pelican reaches {JumpDrive.Range(full, h.Drive):0.00} ly"); Is(JumpDrive.Route(g, g.Home.Id, far.Id, full, false, h.Drive, h.Fuel, h.Fuel) is { Count: > 0 }, $"a full Pelican cannot get to {far.Name}, {far.Ly.Length:0} ly off");
        });
    }
}
