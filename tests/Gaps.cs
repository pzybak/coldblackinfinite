using ColdBlack.Sim;

/// <summary>Small gaps closed together: trespass on bases and claims, far jobs from the ground, the freight hand at market prices, the guild's survey contracts and what the chart shows of charted wild systems.</summary>
static class GapsTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static Module Put(World w, Player p, string frame, string kind, D3 at) { var m = new Module { Id = w.NextModule++, Kind = kind, Owner = p.Id, OwnerName = p.Name, Frame = frame, Pos = at.With(1, w.Floor(frame, at)), At = w.Now }; w.Modules.Add(m); return m; }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("trespass: on somebody's base without leave you are warned, then fined under the law of that ground; leave from the base's list or the crew lets you be; no law in the wild", () =>
        {
            var w = World.Create(7, "Owner", false, true); var p = w.Players[0]; var s = w.Mine(p)!; w.Submit(p.Id, new CCheat("test landed")); w.Tick(); Is(s.Landed, "not landed");
            var frame = s.LandedAt; var core = Put(w, p, frame, "core", new D3(30, 0, 0)); Put(w, p, frame, "battery", new D3(34, 0, 0)); core.Name = "Owner's base";
            var law = w.LawOn(frame); Is(law != "" && Civ.Of(law).Lawful, $"no law on home's ground: '{law}'");
            var q = w.Join("Visitor"); w.Connect(q, true); q.Frame = frame; q.Walking = true; q.Up = D3.Up; q.Vel = D3.Zero; var by = new D3(26, 0, 4); q.Pos = by.With(1, w.Floor(frame, by) + 0.02); Run(w, 0.1);
            Is(w.Intruding(q) is { } on && on.owner == p.Id, "standing by the base is not on it"); w.Events.Clear(); Run(w, 1.1);
            Is(w.Events.Any(e => e.Kind == "radio" && e.Who == q.Id && e.Text.Contains("Private ground")), "no warning"); Is(q.Civic.Fines.Count == 0, "fined at once, with no warning first");
            Run(w, World.TrespassGrace + 1); Is(q.Civic.Fines.Count == 1 && q.Civic.Fines[0].Why.Contains("trespass") && q.Civic.Fines[0].Faction == law && q.Civic.Fines[0].Where == core.Name, "not fined for staying: " + string.Join("; ", q.Civic.Fines.Select(f => $"{f.Faction} {f.Why} at {f.Where}")));
            Is(w.Rep(q, law) == World.TrespassRep, $"standing {w.Rep(q, law)}"); Run(w, 5); Is(q.Civic.Fines.Count == 1, "fined again at once");
            w.Submit(p.Id, new CItem("leave", $"{core.Id}:{q.Id}", 1)); Run(w, 0.1); Is(core.Allow.Contains(q.Id) && w.Intruding(q) == null, "leave from the list not given");
            w.Submit(q.Id, new CItem("leave", $"{core.Id}:{q.Id}", 0)); Run(w, 0.1); Is(core.Allow.Contains(q.Id), "somebody took their own leave away on another's base");
            w.Submit(p.Id, new CItem("leave", $"{core.Id}:{q.Id}", 0)); Run(w, 0.1); Is(w.Intruding(q) != null, "leave not taken back"); p.Crew.Add(q.Id); Is(w.Intruding(q) == null, "crew are not let be"); p.Crew.Remove(q.Id);
            var back = World.Load(w.Save()); core.Allow.Add(q.Id); back = World.Load(w.Save()); Is(back.Modules.First(m => m.Id == core.Id).Allow.Contains(q.Id), "the list is not saved"); core.Allow.Clear();
            var far = new D3(80, 0, 0); q.Pos = far.With(1, w.Floor(frame, far) + 0.02); Run(w, 1.1); Is(w.Intruding(q) == null, "80 m off is still on the base");
            var g = w.Spot(frame)!; var pl = w.PlacesNear(g.Body, g.Origin.Norm(), 40000).First(x => x.Kind == "outcrop" && w.FrameDef(x.Id).Fixtures.Any(f => f.Kind == Fx.Ore)); var seam = w.FrameDef(pl.Id).Fixtures.First(f => f.Kind == Fx.Ore);
            w.Rigs.Add(new Rig { Id = 77, Owner = p.Id, OwnerName = p.Name, Site = pl.Id, Seam = seam.Id, Kind = seam.Idx, At = w.Now }); var at = seam.Box.Center + new D3(6, 0, 0); q.Frame = pl.Id; q.Pos = at.With(1, w.Floor(pl.Id, at) + 0.02); Run(w, 0.1);
            Is(w.Intruding(q) is { key: "r77" }, "on the claim round an extractor and not trespassing"); core.Allow.Add(q.Id); Is(w.Intruding(q) == null, "a base's leave does not open its owner's claims"); core.Allow.Clear();
            var wild = w.Stars.Near(w.Stars.Home, 300).Select(x => x.s).First(x => x.Claim.IsWild); Is(w.LawOn("@" + wild.Id + ":0_1_2") == "", "law in the wild");
            var drift = w.Stars.Near(w.Stars.Home, 300).Select(x => x.s).FirstOrDefault(x => x.Claim.Lawless); if (drift != null) Is(w.LawOn("@" + drift.Id + ":0_1_2") == "", "law in the Drift's space");
        });
        T("freight hand: the air bottles and fuel rods it brings cost what the system's own stations ask, plus its cut, and come off their shelves", () =>
        {
            var w = World.Create(7, "Owner", false, true); var p = w.Players[0]; var s = w.Mine(p)!; w.Submit(p.Id, new CCheat("test landed")); w.Tick(); var frame = s.LandedAt;
            var core = Put(w, p, frame, "core", new D3(30, 0, 0)); core.At = w.Now; Put(w, p, frame, "battery", new D3(34, 0, 0)).Charge = 40; var tanks = Put(w, p, frame, "tanks", new D3(30, 0, 5)); tanks.Air = 0; var pad = Put(w, p, frame, "pad", new D3(30, 0, -12)); pad.Part = World.FreightHours - 0.001;
            var sellers = w.Econ.Stations.Where(x => x.Target.ContainsKey("airtank")).ToList(); Is(sellers.Count > 0, "nobody sells air");
            foreach (var x in sellers) x.Stock["airtank"] = x.Target["airtank"] * 6;   /* plenty: cheap */ int n = (int)(ModuleDef.Tanks.Tank / World.BottleAir); var (sid, cost) = w.FreightPrice("airtank", n); int list = (int)(Items.Get("airtank").Price * World.FreightBuys * n);
            Is(sid != null && cost < list * 0.85, $"plentiful air at {cost} cr is no cheaper than the list price's {list}"); double had = w.Econ.St(sid!).Stock["airtank"]; p.Credits = 50000; int c0 = p.Credits; Run(w, 61);
            Is(pad.Draw > 0 && Math.Abs(pad.Draw - cost) <= cost * 0.1 && c0 - p.Credits == (int)pad.Draw, $"paid {pad.Draw} for {n} bottles, the market says {cost}"); Is(w.Econ.St(sid!).Stock["airtank"] < had - n + 1, "the bottles did not come off the shelf");
            Is(World.AirOf(w.BaseOf(core)).air >= n * World.BottleAir * 0.99, "no air brought");
            foreach (var x in sellers) x.Stock["airtank"] = 4; var (none, at) = w.FreightPrice("airtank", n); Is(none == null && at == list, "with nobody able to sell that many, not the list price");
            var rods = w.Econ.Stations.FirstOrDefault(x => x.Target.ContainsKey("fuelrod")); if (rods != null) { var (rs, rc) = w.FreightPrice("fuelrod", 1); Is(rs != null || rods.Stock.GetValueOrDefault("fuelrod") < 1, "rods on a shelf but bought at list"); }
        });
        T("guild survey contracts: a guild desk near the wild posts a survey of an uncharted system; taken, it lays the jump course; surveyed there (even if charted meanwhile), it is paid at any guild desk and the survey goes to the guild", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Ships[0]; s.Dock = DockState.Free; s.DockedAt = ""; void Cheat(string c) { w.Submit(p.Id, new CCheat(c)); w.Tick(); }
            Contract? job = null; SiteDef? desk = null; Star? at = null;
            foreach (var wild in w.Stars.Near(w.Stars.Home, 200).OrderBy(x => x.ly).Select(x => x.s).Where(x => x.Claim.IsWild).Take(40))
            {
                foreach (var c in w.Stars.Near(wild, 7).OrderBy(x => x.ly).Select(x => x.s).Where(x => !x.Claim.IsWild).Take(2))
                {
                    Cheat("star " + c.Id); var g = w.SysHere != c.Id ? null : w.Sys.Sites.FirstOrDefault(x => w.Guild(x.Id)); if (g == null) continue;
                    w.Econ.NextTick = w.Now; w.Tick(); job = w.Econ.St(g.Id).Board.FirstOrDefault(x => x.Kind == "explore"); if (job != null) { desk = g; at = c; break; }
                }
                if (job != null) break;
            }
            Is(job != null, "no guild desk near the wild posted a survey"); var target = w.Stars.Get(job!.Site)!; Is(target.Claim.IsWild && !w.ChartedStar(target.Id) && job.Abroad && job.Qty >= 1 && job.Pay > FarTrade.JumpPay && job.Client == World.GuildName, $"{job.Title}: {job.Pay} cr");
            Is(job.Title.Contains(target.Name) && w.Econ.St(desk!.Id).Board.Count(c => c.Faction == "" && !c.Abroad) == 6, "the ordinary board changed or the title does not name the star");
            Cheat("dock " + desk.Id); Is(w.StationOf(p) == desk.Id, "not docked at the desk"); w.Submit(p.Id, new CTrade("accept", job.Id)); w.Tick(); Is(p.Jobs.Contains(job) && w.Mine(p)!.JumpDest == target.Id, $"taken: {p.Jobs.Contains(job)}, course {w.Mine(p)!.JumpDest}");
            Is(w.Job(p)!.Contains(target.Name), "the objective does not name the star: " + w.Job(p)); w.Submit(p.Id, new CTrade("deliver", job.Id)); w.Tick(); Is(p.Jobs.Contains(job), "handed in before it was done");
            w.Discovered[target.Id] = new Discovery { By = "Somebody", At = w.Now };   /* charted by another while she was on the way */
            s = w.Mine(p)!; s.Dock = DockState.Free; s.DockedAt = ""; Cheat("star " + target.Id); Is(s.SysId == target.Id && p.Surveys.Any(v => v.Star == target.Id), "no survey made of a charted system on a survey job");
            var v = p.Surveys.First(v => v.Star == target.Id); for (int i = 1; i <= job.Qty; i++) if (!v.Seen.Contains(i)) v.Seen.Add(i); if (job.Land > 0) v.Landed.Add(1); Is(w.Done(p, job), "not done with the worlds scanned");
            Cheat("star " + at!.Id); var other = w.Sys.Sites.Where(x => w.Guild(x.Id)).OrderBy(x => x.Id == desk.Id).First(); Cheat("dock " + other.Id); int c0 = p.Credits; w.Submit(p.Id, new CTrade("deliver", job.Id)); w.Tick();
            Is(p.Credits == c0 + job.Pay && !p.Jobs.Contains(job) && p.Surveys.All(x => x.Star != target.Id), $"not paid at {other.Name}: {p.Credits - c0} of {job.Pay}"); Is(w.Discovered[target.Id].By == "Somebody" && w.Discovered[target.Id].Seen.Count >= job.Qty, "the survey did not go to the guild");
            var st = w.Econ.St(desk.Id); st.Board.RemoveAll(c => c.Kind == "explore"); w.Econ.NextTick = w.Now; w.Tick(); var next = st.Board.FirstOrDefault(c => c.Kind == "explore");
            if (next != null) { Is(next.Site != target.Id, "a survey posted of a charted system"); w.Discovered[next.Site] = new Discovery { By = "X" }; w.Econ.NextTick = w.Now; w.Tick(); Is(!st.Board.Contains(next), "a survey of a system charted since stays on the board"); }
            Console.WriteLine($"        {desk.Name} in {at.Name}: {job.Title}, {job.Pay:#,0} cr");
        });
        T("the chart: an uncharted wild system shows nothing but whether it sells fuel; charted, its stations and what they sell show, as a faction's own systems do", () =>
        {
            var w = World.Create(7, "Tester", false, true); var wild = w.Stars.Near(w.Stars.Home, 200).OrderBy(x => x.ly).Select(x => x.s).Where(x => x.Claim.IsWild).Take(80).FirstOrDefault(x => w.Chart(x.Id)!.Sites.Any(st => st.Def == "station"));
            Is(wild != null, "no wild system with a station near home"); Is(w.ChartedSites(wild!.Id) == null, "an uncharted system shows its stations");
            w.Discovered[wild.Id] = new Discovery { By = "Somebody", At = w.Now }; var shown = w.ChartedSites(wild.Id); Is(shown != null && shown.Count == w.Chart(wild.Id)!.Sites.Count(x => x.Def == "station") && shown.Count > 0, "a charted system does not show its stations");
            Is(shown!.All(x => Economy.Makes(x.Type).Length > 0 || x.Type == "City"), "a station with nothing to sell: " + string.Join(", ", shown.Select(x => x.Type)));
            var claimed = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).First(x => !x.Claim.IsWild && x.Id != StarSystem.Home); Is(w.ChartedSites(claimed.Id) != null, "a faction's system does not show its stations");
        });
    }
}
