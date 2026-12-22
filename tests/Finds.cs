using ColdBlack.Sim;

/// <summary>Things to find at stops (<c>sim/Finds.cs</c>): how often and where they turn up, each kind used to the end, no farming, saves, expiry, convoys.</summary>
static class FindsTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Do(World w, string line) { w.Submit("p1", new CCheat(line)); w.Tick(); }
    static void Trade(World w, string what, string id = "", int n = 1) { w.Submit("p1", new CTrade(what, id, n)); w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    /// <summary>A debug game, the ship mended and full, out in clear space over the ecliptic, on a circular orbit round the star.</summary>
    static (World w, Player p, Ship s) Out(bool debug = true)
    {
        var w = World.Create(7, "T", false, debug); var p = w.Players[0]; var s = w.Ships[0]; Fix(s); s.Dock = DockState.Free; s.DockedAt = ""; p.Credits = 20000; p.Frame = s.Id; p.Seated = true; Clear(w, s); Run(w, 0.5); w.Events.Clear(); return (w, p, s);
    }
    static void Clear(World w, Ship s) { var sun = w.Sys.Bodies[0]; s.Pos = new D3(1.6, 0.05, 0.3).Norm() * 1.7 * StarSystem.AU + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (1.7 * StarSystem.AU)); s.Super = Sc.Off; for (int k = 0; k < 40 && w.InWell(s) != null; k++) { s.Pos = (s.Pos - w.BodyNow[0]) * 1.2 + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + (s.Vel - w.Sys.BodyVel(0, w.Now)) / Math.Sqrt(1.2); } w.Moved(s); }
    /// <summary>A star one jump from home.</summary>
    static string Near(World w) => w.Stars.Near(w.Stars.Home, 7).Select(x => x.s).First(s => s.Id != Galaxy.Neighbour && JumpDrive.Route(w.Stars, StarSystem.Home, s.Id, JumpDrive.Mass(w.Ships[0])) is { Count: 1 }).Id;
    /// <summary>A real jump on the drive, to a star one jump away.</summary>
    static void Jump(World w, Ship s, string to) { s.Fuel = s.FuelMax; s.JumpDest = to; Run(w, 0.1); w.ToggleJump(s); Run(w, JumpDrive.Charge + JumpDrive.Transit + 0.5); }
    /// <summary>A find of a kind picked up near the ship, as the console makes one.</summary>
    static Find Make(World w, Ship s, string kind) { int n = w.Finds.Count; if (w.Debug) Do(w, "find " + kind); else { var r = new Rng((ulong)n + 11); w.Spawn(s, kind, ref r); } var f = w.Finds.Count > n ? w.Finds[^1] : null; if (f == null) throw new Exception($"no {kind} made: {string.Join(" | ", w.Events.Where(e => e.Kind == "cheat").Select(e => e.Text).TakeLast(2))}"); return f; }
    /// <summary>Puts the ship beside a find, her speed matched, with it targeted.</summary>
    static void Beside(World w, Ship s, Find f, double m = 600) { var (at, v) = w.SiteNow[f.Id]; var b = w.Ship_(f.Ship); s.Pos = (b?.Pos ?? at) + new D3(m, 0, 0); s.Vel = s.RefVel = b?.Vel ?? v; s.Target = f.Id; s.Super = Sc.Off; w.Moved(s); }
    static void Float(Player p, string site, D3 at) { p.Frame = site; p.Pos = at; p.Vel = D3.Zero; p.Walking = p.Seated = false; p.Up = D3.Up; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; p.Rot = Quat.Identity; p.Pitch = 0; }
    /// <summary>Hangs in front of a box in a site until the player looks at the key, from a few sides and distances.</summary>
    static bool Face(World w, Player p, string site, D3 c, string key, D3? face = null)
    {
        var d = w.DefOf(w.Site(site)!); var dirs = face is { } fc ? new[] { fc } : new[] { D3.Right, D3.Right * -1, D3.Forward, D3.Forward * -1, D3.Up, D3.Up * -1 };
        foreach (var r in new[] { 1.3, 1.1, 1.6, 0.9 }) foreach (var dir in dirs) foreach (var (u, v) in new[] { (0.0, 0.0), (0.5, 0.0), (-0.5, 0.0), (0.0, 0.5), (0.0, -0.5) })
        {
            var side = dir.Perp(); var up = side.Cross(dir); var at = c + dir * r + side * u + up * v; if (d.Solids.Any(s => (s.Box.Closest(at) - at).Length < 0.42) || d.Rocks.Any(k => k.Touch(at).gap < 0.42)) continue;
            Float(p, site, at); p.Rot = Quat.Look(c - at, D3.Up); if (w.Look(p)?.Key == key) return true;
        }
        return false;
    }
    static void Hold(World w, Player p, double t) { bool tool = w.Look(p) is { Tool: true }; w.Submit(p.Id, new CInput(new() { Use = !tool, Fire = tool })); Run(w, t); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("finds: about one arrival in three picks something up, more in lawless space; each lies a short hop off, clear of every well, and keeps its distance", () =>
        {
            var (w, p, s) = Out(false); double want = w.FindChance(s); int hits = 0, n = 400; var kinds = new Dictionary<string, int>();
            for (int i = 0; i < n; i++)
            {
                w.Now += World.Quiet + 1; Clear(w, s); int was = w.Finds.Count; w.Sensed(s); if (w.Finds.Count == was) continue; hits++; var f = w.Finds[^1]; kinds[f.Kind] = kinds.GetValueOrDefault(f.Kind) + 1;
                var at = w.SiteNow[f.Id].pos; double d = (at - s.Pos).Length; Is(d > World.FindNear * 0.8 && d < World.FindFar * 1.2, $"{f.Site.Name} {d / 1e6:0} thousand km off");
                for (int b = 1; b < w.Sys.Bodies.Count; b++) { double g = w.Sys.Bodies[b].Mu / Math.Pow((w.BodyNow[b] - at).Length, 2); Is(g < JumpDrive.Well, $"{f.Site.Name} in the well of {w.Sys.Bodies[b].Name}"); }
                w.Lose(f); if (f.Ship != "") Is(w.Ship_(f.Ship) == null, "her ship left behind");
            }
            double share = hits / (double)n; Is(want is > 0.15 and < 0.5, $"chance {want:0.00}"); Is(Math.Abs(share - want) < 0.08, $"{share:0.00} of arrivals for a chance of {want:0.00}"); Is(w.Sys.Sites.All(x => !World.IsFind(x.Id)) && w.Drops.All(d => !World.IsFind(d.Frame)), "a lost find left something behind");
            Is(kinds.Keys.Count >= 3 && !kinds.ContainsKey("cache"), "kinds in charted space: " + string.Join(", ", kinds));
            Console.WriteLine($"        {hits} of {n} arrivals ({share:P0}, chance {want:P0}) in {w.Sys.Name}, a {w.Sys.Character} system: {string.Join(", ", kinds.OrderBy(k => k.Key).Select(k => $"{k.Value} {k.Key}"))}");
            var f2 = Make(w, s, "pod"); { var (at0, v0) = w.SiteNow[f2.Id]; var keep = (s.Pos, s.Vel); s.Pos = at0 + new D3(30, 0, 0); s.Vel = s.RefVel = v0; w.Moved(s); Run(w, 2); double g = (w.SiteNow[f2.Id].pos - s.Pos).Length; Is(g < 40, $"a ship matched with the pod drifts {g:0} m off in two seconds"); (s.Pos, s.Vel) = keep; s.RefVel = s.Vel; w.Moved(s); } double d0 = (w.SiteNow[f2.Id].pos - s.Pos).Length; Run(w, 60); double d1 = (w.SiteNow[f2.Id].pos - s.Pos).Length; Is(Math.Abs(d1 - d0) < d0 * 0.02, $"drifted from {d0 / 1e6:0} to {d1 / 1e6:0} thousand km in a minute");
            w.Events.Clear(); s.Target = f2.Id; w.SetAutopilot(s, 1); double t = 0; for (; t < 600 && (w.SiteNow[f2.Id].pos - s.Pos).Length > 2000; t += 1) Run(w, 1);
            Is(t < 360, $"the autopilot took {t:0} s to fly {d0 / 1e6:0} thousand km: {(w.SiteNow[f2.Id].pos - s.Pos).Length / 1000:0} km left, '{s.ApNote}'"); Console.WriteLine($"        {d0 / 1e6:0} thousand km to a cargo pod in {t:0} s on the autopilot");
        });
        T("finds: a real jump rolls for the star, the console's star does not, and jumping back and forth within the hour rolls nothing more", () =>
        {
            var (w, p, s) = Out(); var to = Near(w); w.SensorBoost = 10; Jump(w, s, to); Is(s.SysId == to, "did not arrive"); Is(w.FindRolled.ContainsKey(to) && w.FindsIn(to).Count() == 1, $"no roll on arriving: {w.FindRolled.Count}, {w.FindsIn(to).Count()}");
            Is(w.Events.Any(e => e.Kind == "signal" && e.Who == p.Id) && s.Log.Any(l => l.Contains("Sensors:")), "nothing said of it");
            double first = w.FindRolled[to]; for (int k = 0; k < 3; k++) { Clear(w, s); Jump(w, s, StarSystem.Home); Clear(w, s); Jump(w, s, to); }
            Is(s.SysId == to && w.FindRolled[to] == first && w.FindsIn(to).Count() == 1 && w.FindsIn(StarSystem.Home).Count() == 1, $"farmed: {w.FindsIn(to).Count()} at {to}, {w.FindsIn(StarSystem.Home).Count()} at home");
            w.Now += World.Quiet + 1; Clear(w, s); Jump(w, s, StarSystem.Home); Is(s.SysId == StarSystem.Home && w.FindRolled.GetValueOrDefault(StarSystem.Home) > first, $"the star stayed quiet past the hour: in {s.SysId}, {string.Join(" | ", s.Log.TakeLast(3))}");
            var wild = w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild); int n = w.Finds.Count; Do(w, "star " + wild.Id); Is(w.Finds.Count == n && !w.FindRolled.ContainsKey(wild.Id), "the console's star rolled");
        });
        T("finds: a ship in distress calls a ship coming near; hailed alongside she takes the fuel and pays, with standing; then she leaves", () =>
        {
            var (w, p, s) = Out(); var f = Make(w, s, "beacon"); var b = w.Ship_(f.Ship)!; Is(b != null && World.Distressed(b) && w.Site(f.Id)!.Def == "beacon", "no ship in distress");
            f.Need = "fuel"; f.Qty = 20; f.Pay = 800; b.Fuel = 0; Beside(w, s, f, 20000); Run(w, 1.1); Is(w.Events.Any(e => e.Kind == "radio" && e.Who == p.Id && e.Text.Contains("distress call") && e.Text.Contains("fuel")), "no distress call");
            w.Events.Clear(); Run(w, 1.1); Is(!w.Events.Any(e => e.Kind == "radio" && e.Text.Contains("distress call")), "called twice");
            w.Submit(p.Id, new CShip("dock")); Run(w, 0.1); Is(s.Log.Any(l => l.Contains("Come within")), "hailed from 20 km: " + s.Log[^1]); Is(b.Fuel == 0, "fuel passed from 20 km");
            Beside(w, s, f); double fuel = s.Fuel; int cr = p.Credits; double rep = w.Rep(p, f.Faction); w.Submit(p.Id, new CShip("dock")); Run(w, 0.1);
            Is(Math.Abs(s.Fuel - (fuel - 20)) < 0.01 && b.Fuel >= 20, $"fuel {fuel:0} to {s.Fuel:0}, hers {b.Fuel:0}"); Is(p.Credits == cr + 800, $"paid {p.Credits - cr}"); Is(f.Faction == "" || w.Rep(p, f.Faction) == rep + World.AidRep, $"standing with '{f.Faction}' {rep} to {w.Rep(p, f.Faction)}"); Is(f.Done, "not done");
            Is(w.Events.Any(e => e.Kind == "radio" && e.Text.Contains("saved")), "no thanks");
            p.Frame = b.Id; Run(w, 30); Is(w.Ship_(b.Id) != null, "she left with somebody aboard"); p.Frame = s.Id; Run(w, 2.2); Is(w.Ship_(b.Id) == null && w.FindAt(f.Id) == null && w.Site(f.Id) == null, "she did not leave");
        });
        T("finds: with nothing to spare, or her drive gone, the crew come aboard as passengers and pay at the next station you dock at", () =>
        {
            foreach (var need in new[] { "evac", "air" })
            {
                var (w, p, s) = Out(); var f = Make(w, s, "beacon"); f.Need = need; f.Qty = need == "evac" ? 3 : 200; f.Pay = 800; if (need == "air") s.Air = s.AirMax * 0.3; Beside(w, s, f); w.Submit(p.Id, new CShip("dock")); Run(w, 0.1);
                var c = p.Jobs.FirstOrDefault(c => c.Kind == "passage"); Is(c != null && f.Done && c.Qty == (need == "evac" ? 3 : 2), $"{need}: no passage: {string.Join(", ", p.Jobs.Select(j => j.Kind))}"); Is(w.Job(p)?.StartsWith("Passengers aboard") == true, $"{need}: objective '{w.Job(p)}'");
                int cr = p.Credits; Do(w, "dock st1"); Run(w, 0.5); Is(!p.Jobs.Contains(c!) && p.Credits == cr + c!.Pay, $"{need}: not paid on docking: {p.Credits - cr} of {c.Pay}");
                var (w2, p2, s2) = Out(); var g = Make(w2, s2, "beacon"); g.Need = "evac"; g.Qty = 2; Beside(w2, s2, g); w2.Submit(p2.Id, new CShip("dock")); Run(w2, 0.1); var c2 = p2.Jobs.First(c => c.Kind == "passage"); int cr2 = p2.Credits; c2.Expires = w2.Now + 0.5; Run(w2, 61);
                Is(!p2.Jobs.Contains(c2) && p2.Credits == cr2 && p2.Civic.Fines.Count == 0, "passengers who gave up waiting cost something");
            }
        });
        T("finds: a cargo pod's crates are picked up; marked ones are a job to return them, paid at the owner's station, or kept and fined where the law holds", () =>
        {
            foreach (bool keep in new[] { false, true })
            {
                var (w, p, s) = Out(); var f = Make(w, s, "pod"); var crates = w.Lying(f.Id).ToList(); Is(crates.Count is >= 2 and <= 4 && crates.All(d => d.Big == "crate" && d.Items.Count == 1), "crates: " + crates.Count);
                var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && Civ.Of(x.Faction).Lawful); foreach (var d in crates) { d.Mark = st.Id; d.Items = new() { ["steel"] = 6 }; }
                var c0 = crates[0]; Is(Face(w, p, f.Id, c0.Pos, "drop" + c0.Id), $"cannot reach the crate: {w.Look(p)?.Key}"); Hold(w, p, 0.3); Is(p.Load == c0, "not picked up"); Run(w, 1.1);
                var job = p.Jobs.FirstOrDefault(c => c.Kind == "return"); Is(job != null && job.To == st.Id && job.Good == "steel" && job.Qty == 6 && job.Pay > 100, $"no return job: {string.Join(", ", p.Jobs.Select(j => j.Title))}"); Is(c0.Mark == "", "marked twice");
                p.Load = null; w.Drops.Remove(c0); s.Cargo["steel"] = 6; Run(w, 1.1); Is(p.Jobs.Count(c => c.Kind == "return") == 1, "two jobs for one crate");
                if (!keep) { int cr = p.Credits; Do(w, "dock " + StarSystem.Local(st.Id)); Trade(w, "deliver", job!.Id); Is(!p.Jobs.Contains(job) && p.Credits == cr + job.Pay && !s.Cargo.ContainsKey("steel"), $"not paid for the return: {p.Credits - cr} of {job.Pay}, jobs {p.Jobs.Count}"); }
                else { double rep = w.Rep(p, st.Faction); job!.Expires = w.Now + 0.5; Run(w, 61); Is(!p.Jobs.Contains(job) && p.Civic.Fines.Count == 1 && p.Civic.Fines[0].Amount >= World.TheftLeast && w.Rep(p, st.Faction) == rep + World.TheftRep, $"kept with no fine: {p.Civic.Fines.Count}, standing {w.Rep(p, st.Faction)}"); }
                foreach (var d in w.Lying(f.Id).ToList()) w.Drops.Remove(d); p.Frame = s.Id; Run(w, 1.1); Is(w.FindAt(f.Id) == null, "an empty pod stays");
            }
            var (x, _, xs) = Out(false); var banned = x.Sys.Sites.Where(y => y.Def == "station" && Civ.Of(y.Faction).Lawful).SelectMany(y => Civ.Of(y.Faction).Law.Contraband.Select(c => c.good)).ToHashSet(); int bad = 0, marked = 0, pods = 60; var r = new Rng(3);
            for (int i = 0; i < pods; i++) { var f = x.Spawn(xs, "pod", ref r)!; var g = x.Lying(f.Id)[0]; Is(Items.Has(g.Items.First().Key), "no such good " + g.Items.First().Key); if (banned.Contains(g.Items.First().Key)) { bad++; Is(g.Mark == "", "contraband with an owner's mark"); } if (g.Mark != "") marked++; x.Lose(f); }
            Is(banned.Count == 0 || bad is > 5 and < 35, $"{bad} of {pods} pods contraband"); Is(marked > 10, $"{marked} of {pods} marked"); Console.WriteLine($"        of {pods} pods: {bad} contraband here ({string.Join(", ", banned)}), {marked} with an owner's mark");
        });
        T("finds: a drifting wreck has less in it than a fixed derelict, and its strips are cut as any wreck's are", () =>
        {
            var (w, p, s) = Out(); var f = Make(w, s, "wreck"); var k = w.WreckAt(f.Id)!; Is(k != null && w.Site(f.Id)!.Def == "wreck", "no wreck state"); var home = w.WreckAt(StarSystem.Home + "/wk0")!;
            int Sum(WreckState x) => x.Loot.Values.Sum(l => l.Values.Sum()); Is(Sum(k) < Sum(home) && k.Loot["box3"].Count == 0, $"loot {Sum(k)} against {Sum(home)}");
            var d = w.DefOf(w.Site(f.Id)!); p.Bag.Clear(); p.Give("torch"); w.Ready(p, "torch"); var strip = d.Fixtures.First(x => x.Kind == Fx.Strip && w.StripLeft(f.Id, x) > 0);
            Is(Face(w, p, f.Id, strip.Box.Center, strip.Id, strip.Face), "cannot reach a strip"); int left = w.StripLeft(f.Id, strip); Hold(w, p, 3); Is(w.StripLeft(f.Id, strip) < left && p.Bag.GetValueOrDefault("scrap") + p.Bag.GetValueOrDefault("steel") > 0, $"not cut: {string.Join(",", p.Bag)}");
            Is(w.Raiders.All(r => r.Site != f.Id), "squatters in a drifting wreck"); var back = World.Load(w.Save()); Is(back.Save() == w.Save(), "the wreck does not save the same");
        });
        T("finds: a rich seam is one big rock thick with ore and a few broken off it, and its seams are drilled", () =>
        {
            var (w, p, s) = Out(); var f = Make(w, s, "seam"); var d = w.DefOf(w.Site(f.Id)!); Is(d.Rocks.Count is >= 2 and <= 4 && d.Fixtures.Count(x => x.Kind == Fx.Ore && x.Room == 0) >= 6, $"rocks {d.Rocks.Count}, seams {d.Fixtures.Count}");
            p.Bag.Clear(); p.Give("drill"); w.Ready(p, "drill"); var seam = d.Fixtures.First(x => x.Kind == Fx.Ore && x.Room == 0); Is(Face(w, p, f.Id, seam.Box.Center, seam.Id, seam.Face), "cannot reach a seam: " + w.Look(p)?.Key);
            int top = w.TopLeft(f.Id, seam); Hold(w, p, 3); Is(w.TopLeft(f.Id, seam) < top, "not drilled"); Is(World.Load(w.Save()).Mined.ContainsKey(f.Id + seam.Id), "the digging is not saved");
            f.Ends = w.Now; Run(w, 1.1); Is(w.FindAt(f.Id) != null, "lost while somebody was in it"); Float(p, s.Id, D3.Zero); p.Frame = s.Id; Run(w, 1.1); Is(w.FindAt(f.Id) == null && !w.Mined.Keys.Any(k => k.StartsWith(f.Id)), "the seam outlived its time");
        });
        T("finds: a lost probe's data cache in an uncharted system is read in passing and adds to what the guild pays for the survey", () =>
        {
            var (w, p, s) = Out(); var wild = w.Stars.Near(w.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild); Do(w, "star " + wild.Id); Clear(w, s); var v = p.Surveys.First(x => x.Star == wild.Id); int was = w.SurveyValue(v);
            var f = Make(w, s, "cache"); Is(w.Lying(f.Id).Count == 1, "no probe"); Beside(w, s, f, 20000); Run(w, 2.2); Is(v.Caches == 0, "read from 20 km"); w.Events.Clear(); Beside(w, s, f, 1500); Run(w, 1.1);
            Is(v.Caches == 1 && w.SurveyValue(v) > was && w.Events.Any(e => e.Kind == "signal" && e.V == 1), $"not read: {v.Caches}, {was} to {w.SurveyValue(v)}"); Run(w, 2.2); Is(v.Caches == 1, "read twice");
            Console.WriteLine($"        the survey of {wild.Name} from {was} to {w.SurveyValue(v)} cr with a cache read");
        });
        T("finds: they are saved and load back the same; past their time they are gone, also from a system nobody is in, which is then forgotten as before", () =>
        {
            var (w, p, s) = Out(); var a = Make(w, s, "beacon"); var b = Make(w, s, "pod"); var c = Make(w, s, "wreck"); var j = w.Save(); var back = World.Load(j); if (back.Save() != j) { File.WriteAllText("/tmp/claude-1000/s/013744486928/scratchpad/a.json", j); File.WriteAllText("/tmp/claude-1000/s/013744486928/scratchpad/b.json", back.Save()); } Is(back.Save() == j, "a find does not save the same");
            Is(back.Finds.Count == 3 && back.Sys.Sites.Any(x => x.Id == a.Id) && back.SiteNow.ContainsKey(b.Id) && back.Ship_(a.Ship) != null, "finds lost in the save"); Run(w, 3); Run(back, 3); Is(back.Save() == w.Save(), "a loaded game runs on differently");
            var to = Near(w); Jump(w, s, to); Is(s.SysId == to, "did not leave"); w.Now = new[] { a, b, c }.Max(f => f.Ends) + 1; Run(w, 1.1); Is(w.FindsIn(StarSystem.Home).Count() == 0 && !w.Systems[StarSystem.Home].Sys.Sites.Any(x => World.IsFind(x.Id)) && w.Ship_(a.Ship) == null, "finds outlived their time in a system nobody is in");
            Is(!w.Drops.Any(d => World.IsFind(d.Frame) && StarSystem.SystemOf(d.Frame) == StarSystem.Home) && !w.Wrecks.Any(k => World.IsFind(k.Id) && StarSystem.SystemOf(k.Id) == StarSystem.Home), $"something of them left behind: {string.Join(", ", w.Drops.Where(d => World.IsFind(d.Frame)).Select(d => d.Frame + " " + d.Big))} {string.Join(", ", w.Wrecks.Where(k => World.IsFind(k.Id)).Select(k => k.Id))}; finds {string.Join(", ", w.Finds.Select(f => f.Id))}"); back = World.Load(w.Save()); Is(back.Save() == w.Save(), "after expiry the save differs");
        });
        T("finds: a convoy coming out together sees the same find, and every ship hears of it", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; var k = w.Mine(a)!; Fix(k); a.Credits = 50000; var b = w.Join("Bob"); w.Connect(b, true); var m = w.Mine(b)!; Fix(m); a.Crew.Add(b.Id); b.Crew.Add(a.Id);
            Clear(w, k); Clear(w, m); m.Pos += new D3(3000, 0, 0); w.Moved(m); Run(w, 0.2);
            w.Submit(a.Id, new CSyn("convoy")); Run(w, 0.1); w.Submit(a.Id, new CSyn("cinvite", b.Id)); Run(w, 0.1); w.Submit(b.Id, new CSyn("cjoin", w.ConvoyOf(k)!.Id)); Run(w, 0.1); Is(w.ConvoyOf(m) == w.ConvoyOf(k), "not a convoy");
            var to = Near(w); k.JumpDest = to; w.SensorBoost = 10; Run(w, 0.2); w.Events.Clear(); w.ToggleJump(k); w.ToggleJump(m); Run(w, JumpDrive.Charge + World.Countdown + JumpDrive.Transit + 2);
            Is(k.SysId == to && m.SysId == to, "did not arrive together"); var fs = w.FindsIn(to).ToList(); Is(fs.Count == 1, $"{fs.Count} finds for one convoy");
            Is(fs.Count == 1 && new[] { a, b }.All(q => w.Events.Any(e => e.Kind == "signal" && e.Who == q.Id && e.Text == fs[0].Site.Name)), "not every ship heard of it");
        });
    }
}
