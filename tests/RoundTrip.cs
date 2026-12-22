using System.Text.Json; using ColdBlack.Sim;

/// <summary>Saves that load back the same: at any moment of a trader's day, docking included, and after varied play (a base, a rover, far work, a survey of another star's world, a forgotten system). A loaded world must save the same and then run on the same as the one it came from.</summary>
static partial class Career
{
    static void Ticks(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    /// <summary>The first place two saves differ, as a path into the JSON with both values; null if they are the same.</summary>
    public static string? SaveDiff(string a, string b)
    {
        if (a == b) return null; using var da = JsonDocument.Parse(a); using var db = JsonDocument.Parse(b);
        static string V(JsonElement e) { var t = e.GetRawText(); return t.Length > 120 ? t[..120] + "…" : t; }
        static string? D(JsonElement x, JsonElement y, string at)
        {
            if (x.ValueKind != y.ValueKind) return $"{at}: {V(x)} against {V(y)}";
            switch (x.ValueKind)
            {
                case JsonValueKind.Object: { var ys = y.EnumerateObject().ToDictionary(p => p.Name, p => p.Value); foreach (var p in x.EnumerateObject()) { if (!ys.Remove(p.Name, out var q)) return $"{at}/{p.Name}: only in the first"; if (D(p.Value, q, at + "/" + p.Name) is { } r) return r; } return ys.Count > 0 ? $"{at}/{ys.Keys.First()}: only in the second" : null; }
                case JsonValueKind.Array: { int n = x.GetArrayLength(), m = y.GetArrayLength(); for (int i = 0; i < Math.Min(n, m); i++) if (D(x[i], y[i], $"{at}/{i}") is { } r) return r + (n != m ? $" (lengths {n} and {m})" : ""); return n != m ? $"{at}: lengths {n} and {m}" : null; }
                default: return x.GetRawText() == y.GetRawText() ? null : $"{at}: {V(x)} against {V(y)}";
            }
        }
        return D(da.RootElement, db.RootElement, "") ?? "the same JSON, written differently";
    }

    public static void SaveTests(Action<string, Action> T, Action<bool, string> Is)
    {
        T("saves: a trader's first hours, saved every half minute, docking and undocking included, load back the same", () =>
        {
            var w = World.Create(7, "Bot1", false); var b = new Bot(() => w, w.Players[0].Id, _ => { }); var run = b.Play().GetEnumerator(); double next = 200; int checks = 0, docking = 0;
            while (w.Now < 2.5 * 3600)
            {
                b.Feed(); if (!run.MoveNext()) break; w.Tick(); w.Events.Clear(); if (w.Now < next) continue; next = w.Now + 29.7; checks++;
                var s = w.Ships[0]; if (s.Dock is not (DockState.Free or DockState.Docked)) docking++; var json = w.Save(); var back = World.Load(json).Save(); Is(back == json, $"at {w.Now:0} s, ship {s.Dock} {s.DockT:0.0} s: {SaveDiff(json, back)}");
            }
            Console.WriteLine($"        {checks} saves in {w.Now / 3600:0.0} h, {docking} of them while docking or undocking, trips {b.Trips}"); Is(docking > 0, "never saved in the middle of docking");
        });
        T("saves: a base, a rover, far work, a survey of another star's world and a forgotten system come back from a save the same, and run on the same", () =>
        {
            var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var br in s.Breakers) br.Closed = true; foreach (var r in s.Rooms) r.Valve = 1; Ticks(w, 2);
            w.Submit(p.Id, new CCheat("test base2")); w.Tick(); w.Events.Clear(); Is(w.Modules.Count(m => m.Owner == p.Id) >= 9 && World.IsGround(p.Frame), "no base to stand by");
            var v = new Rover { Id = "rv9", Owner = p.Id, Frame = p.Frame, Pos = p.Pos + new D3(6, 0, 3), Battery = 60 }; v.Pos = v.Pos.With(1, w.Floor(v.Frame, v.Pos)); w.Rovers.Add(v);
            var far = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).Where(x => x.Id != StarSystem.Home && w.Chart(x.Id) is { } c && c.Sites.Any(y => y.Def == "station") && c.Bodies.Any(y => y.Landable)).Take(2).ToList(); Is(far.Count == 2, "not two systems with stations near");
            // a survey of a far world, on its station's board and taken, as a board makes them
            var fs = w.SystemFor(far[0].Id); var body = fs.Sys.Bodies.First(y => y.Landable); var st = fs.Econ.Stations[0]; var job = st.Board[0];
            Contract Survey(int n) => new() { Id = $"{st.Id}/t{n}", Kind = "survey", Site = fs.Sys.Ref(body), To = st.Id, Qty = 5, Pay = 4000, Expires = w.Now + 86400, Title = $"Chart 5 places on the ground of {body.Name}", Client = job.Client };
            st.Board.Add(Survey(1)); p.Jobs.Add(Survey(2));
            // far work posted at home, and a second system built, left and forgotten
            w.Build(far[1].Id); w.Forget(w.Systems[far[1].Id]); Is(w.Systems[far[1].Id].Forgotten, "not forgotten"); Ticks(w, 20); Is(w.Econ.Stations.Any(x => x.Board.Any(c => c.Abroad)), "no far work on home's boards");
            var json = w.Save(); var b = World.Load(json); var again = b.Save(); Is(again == json, "loaded, it saves otherwise: " + SaveDiff(json, again));
            Is(b.Players[0].Jobs.Any(c => c.Kind == "survey") && b.SystemFor(far[0].Id).Econ.Stations[0].Board.Any(c => c.Kind == "survey"), "a survey of another star's world was dropped on loading");
            Ticks(w, 90); Ticks(b, 90); var x1 = w.Save(); var x2 = b.Save(); Is(x1 == x2, "after 90 s the two run otherwise: " + SaveDiff(x1, x2));
        });
    }
}
