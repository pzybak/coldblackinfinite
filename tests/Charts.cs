using ColdBlack.Sim;

/// <summary>Exploration: surveys of uncharted systems made by flying there, sold one by one or all at once to the cartographers' guild, the first seller's name on the chart, nothing for faction space.</summary>
static class ChartsTests
{
    static void Tick(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Cheat(World w, Player p, string c) { w.Submit(p.Id, new CCheat(c)); w.Tick(); }
    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("exploration: a wild system is surveyed by arriving and passing its worlds, the survey is sold to the guild one system at a time, and the first seller charts it for everyone", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Ships[0]; s.Dock = DockState.Free; s.DockedAt = "";
            var wild = w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).Where(x => x.Claim.IsWild).Take(2).ToList(); Is(wild.Count == 2, "no wild stars near home");
            var claimed = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).First(x => !x.Claim.IsWild && x.Id != StarSystem.Home);
            Cheat(w, p, "star " + claimed.Id); Is(p.Surveys.Count == 0 && w.ChartedStar(claimed.Id), "a faction's system was surveyed as uncharted");
            w.Events.Clear(); Cheat(w, p, "star " + wild[0].Id); Is(!w.ChartedStar(wild[0].Id) && p.Surveys.Count == 1 && w.Events.Any(e => e.Kind == "discover" && e.V == 0 && e.Text == wild[0].Name), $"no survey or notice on arriving in {wild[0].Name}");
            var sys = w.Sys; int world = Enumerable.Range(1, sys.Bodies.Count - 1).FirstOrDefault(i => sys.Bodies[i].Parent == 0); Is(world > 0, "a system with no worlds proves nothing");
            w.Events.Clear(); s.Pos = w.BodyNow[world] + new D3(1, 0, 0) * sys.Bodies[world].R * 6; s.Vel = D3.Zero; Tick(w, 1.1);
            Is(p.Surveys[0].Seen.Contains(world) && w.Events.Any(e => e.Kind == "discover" && e.V == 1), $"{sys.Bodies[world].Name} not scanned in passing"); w.Events.Clear(); Tick(w, 2); Is(!w.Events.Any(e => e.Kind == "discover"), "the same world noticed twice");
            Cheat(w, p, "star " + wild[1].Id); Is(p.Surveys.Count == 2, "the second system not surveyed");
            var back = World.Load(w.Save()); Is(back.Players[0].Surveys.Count == 2 && back.Players[0].Surveys.Any(v => v.Seen.Contains(world)), "surveys lost in the save");
            Cheat(w, p, "star " + StarSystem.Home); Cheat(w, p, "dock " + StarSystem.Home + "/st0"); Tick(w, 0.1); Is(w.StationOf(p) == StarSystem.Home + "/st0" && w.Guild(w.StationOf(p)!), $"not docked at a guild desk: {w.StationOf(p)}");
            int c0 = p.Credits, v0 = w.SurveyValue(p.Surveys.First(v => v.Star == wild[0].Id)); w.Submit(p.Id, new CTrade("charts", wild[0].Id)); Tick(w, 0.1);
            Is(p.Credits == c0 + v0 && v0 > 0, $"paid {p.Credits - c0} for a survey worth {v0}"); Is(w.Discovered.TryGetValue(wild[0].Id, out var d) && d.By == p.Name && d.Seen.Contains(world) && w.ChartedStar(wild[0].Id), "not charted under the seller's name");
            Is(p.Surveys.Count == 1 && p.Surveys[0].Star == wild[1].Id && !w.ChartedStar(wild[1].Id), "the survey kept back was sold or charted too");
            var q = w.Join("Other"); var later = new Survey { Star = wild[0].Id, Seen = { world } }; Is(w.SurveyValue(later) < v0 / 2, $"a survey of a charted system, nothing new in it, still pays {w.SurveyValue(later)}");
            back = World.Load(w.Save()); Is(back.Discovered.TryGetValue(wild[0].Id, out var bd) && bd.By == p.Name, "the chart lost in the save");
            Console.WriteLine($"        {wild[0].Name}, {(wild[0].Ly - w.Stars.Home.Ly).Length:0} ly out, sold for {v0} cr; the same again from somebody else {w.SurveyValue(later)} cr");
        });
        T("exploration: a station with no guild desk buys no surveys, and a pilot's surveys go to nobody else", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var noDesk = w.Sys.Sites.FirstOrDefault(x => x.Def == "station" && x.Ground == "" && !w.Guild(x.Id)); Is(noDesk != null, "every home station has a desk");
            Is(w.Sys.Sites.Count(x => w.Guild(x.Id)) >= 1, "no guild at home"); var wild = w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild);
            p.Surveys.Add(new Survey { Star = wild.Id }); var s = w.Ships[0]; s.Dock = DockState.Free; s.DockedAt = ""; Cheat(w, p, "dock " + noDesk!.Id); Tick(w, 0.1); int c0 = p.Credits;
            w.Submit(p.Id, new CTrade("charts", "")); Tick(w, 0.1); Is(p.Credits == c0 && p.Surveys.Count == 1 && !w.ChartedStar(wild.Id), "sold where there is no desk");
        });
    }
}
