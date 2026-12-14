using System.Diagnostics; using ColdBlack.Net; using ColdBlack.Sim;
/// <summary>A long session in one process: people on bad lines who fly, dock, trade, salvage, mine, leave and come back. Compares what each client believes with the server: `dotnet run --project tests -- --soak [minutes] [players]`.</summary>
static class Soak
{
    public static List<string> Run(double minutes, int players, bool say)
    {
        var bad = new List<string>(); var r = new Rng(11); var n = new Lan(World.Empty(7, false, true), new() { MaxPlayers = 100 }); n.W.Rules.Protect = Protection.OfflineSafe; var ids = Enumerable.Range(0, players).Select(_ => Identity.New()).ToList(); foreach (var i in ids) n.S.O.Admins.Add(i.Name_()); int k = 0, acts = 0, docks = 0; bool quiet = false; var doing = new Dictionary<string, string>();
        (MoveInput, CFly?) Play(Replica c)
        {
            if (quiet) return (default, new CFly(0, 0, 0, 0, 0, 0)); int t = k + int.Parse(c.Me[1..]) * 97; if (c.P.Seated) return (default, new CFly(0.5 + Math.Sin(t / 300.0) * 0.5, 0, 0, Math.Sin(t / 90.0) * 0.3, Math.Sin(t / 130.0) * 0.4, 0));
            bool work = t % 700 < 420; return (work ? new MoveInput(0, 0, 0, 0, 0, 0, false, false, false, t % 1400 < 700, false, t % 1400 >= 700, t / 1400 % 10) : new MoveInput(t / 50 % 3 - 1, 0, t / 80 % 2 == 0 ? 1 : -1, 0, Math.Sin(t / 37.0) * 0.03, Math.Sin(t / 61.0) * 0.004, false, false, t % 300 == 0, t % 120 < 40, false), null);
        }
        void Join(int i) => n.Add("P" + i, 3 + i % 6, 2, 0.04, ids[i], play: Play); for (int i = 0; i < players; i++) { Join(i); n.Run(0.2); } n.Run(3);
        string[] goods = { "ferrite", "cuprite", "scrap", "ration", "water", "patch", "steel", "pump", "icell" }; var took = new List<double>(); var sw = Stopwatch.StartNew(); long bytes = n.C.Sum(c => c.c.BytesOut);
        for (int round = 0; round < minutes * 4; round++)
        {
            foreach (var (c, _, _, _) in n.C) if (c.Stage == Replica.Step.Playing && r.Next() % 3 == 0) { if (c.P.Dead) { c.Send(new CRespawn()); continue; } var t = World.Playtests[(int)r.Int(0, World.Playtests.Length - 1)].Id; if (t == "together" && round % 4 != 0) t = "salvage"; doing[c.Me] = t; c.Send(new CCheat("test " + t)); }
            var at = Stopwatch.GetTimestamp();
            for (int s = 0; s < 15; s++)
            {
                for (int q = 0; q < 60; q++) { k++; n.Run(1 / 60.0); } foreach (var (c, _, _, _) in n.C) if (c.Stage == Replica.Step.Playing) { acts++; c.Send((r.Next() % 9) switch { 0 => new CTrade("buy", goods[(int)r.Int(0, goods.Length - 1)], 2, r.Next() % 2 == 0), 1 => new CTrade("sell", goods[(int)r.Int(0, goods.Length - 1)], 2, true), 2 => new CShip("auto", 2), 3 => new CShip("dock", 0), 4 => new CItem("putdown", "", 1), 5 => new CItem("stow", goods[(int)r.Int(0, goods.Length - 1)], 1), 6 => new CItem("drop", goods[(int)r.Int(0, goods.Length - 1)], 1), 7 => new CItem("suit", "", 1), _ => new CShip("assist", 0) }); }
            }
            took.Add(Stopwatch.GetElapsedTime(at).TotalMilliseconds / 900); docks += n.W.Ships.Count(s => s.Dock == DockState.Docked);
            if (round % 8 == 5) { var gone = (int)r.Int(0, n.C.Count - 1); var (c, l, cl, _) = n.C[gone]; int who = int.Parse(Server(n, c)!.Name[1..]); l.Dead = true; if (r.Next() % 2 == 0) n.S.Disconnected(cl); n.C.RemoveAt(gone); Join(who); n.Run(4); }
            if (round % 4 != 3) continue; quiet = true; n.Run(8); quiet = false;
            foreach (var (c, _, _, _) in n.C)
            {
                if (c.Stage != Replica.Step.Playing) { bad.Add($"round {round}: {c.Stage} {c.Error}"); continue; } var p = Server(n, c)!; string w = $"round {round}, {p.Name} after {doing.GetValueOrDefault(c.Me)}: "; if (p.Dead != c.P.Dead) bad.Add(w + "dead or not"); if (p.Dead) continue;
                if (c.P.Frame != p.Frame) bad.Add(w + $"in {c.P.Frame}, really {p.Frame}; knows it: {c.W.Ship_(p.Frame) != null}, server has both: {n.W.Ship_(c.P.Frame) != null}, dock {n.W.Ship_(p.Frame)?.Dock} {n.W.Ship_(p.Frame)?.DockedAt}, theirs {n.W.Ship_(c.P.Frame)?.Dock}, at {p.Pos} and {c.P.Pos}, poses {c.Poses}, dead {p.Dead}, seated {p.Seated}, age {n.W.Now - c.W.Now:0.0}"); else if ((c.P.Pos - p.Pos - p.Vel * (c.W.Now - n.W.Now)).Length > 0.15 + Math.Max(0, p.Vel.Length - 8) * 0.25) /* its clock runs ahead on purpose; somebody blown about hits walls meanwhile */ bad.Add(w + $"{(c.P.Pos - p.Pos).Length:0.00} m off in {p.Frame}, velocity {p.Vel.Length:0.0}");
                if (c.P.Credits != p.Credits || !Same(c.P.Bag, p.Bag)) bad.Add(w + "money or pack"); if ((c.P.Load?.Big ?? "") != (p.Load?.Big ?? "")) bad.Add(w + "hands");
                if (n.W.Ships.FirstOrDefault(s => s.Owner == p.Id && !s.Destroyed) is { } ship && c.W.Ship_(ship.Id) is { } mine) { if (!Same(ship.Cargo, mine.Cargo)) bad.Add(w + "hold"); if (ship.Dock != mine.Dock || ship.Dock != DockState.Free && ship.DockedAt != mine.DockedAt) bad.Add(w + $"ship {mine.Dock}, really {ship.Dock}"); if (Math.Abs(ship.Hull - mine.Hull) > 1) bad.Add(w + "hull"); }
            }
        }
        foreach (var l in n.Log.Where(l => l.Contains("failed"))) bad.Add(l); if (say) { Console.WriteLine($"{minutes} min with {players} players, {acts} commands, {docks} dockings seen; per tick with all clients {took.Take(Math.Max(1, took.Count / 5)).Average():0.00} ms at first, {took.TakeLast(Math.Max(1, took.Count / 5)).Average():0.00} ms at the end; {(n.C.Sum(c => c.c.BytesOut) - bytes) / 1024.0 / players / minutes / 60:0} KB/s each; memory {GC.GetTotalMemory(true) >> 20} MB; save {n.W.Save().Length >> 10} KB; {sw.Elapsed.TotalSeconds:0} s"); foreach (var g in bad.GroupBy(b => b[(b.IndexOf(':') + 1)..].Split(',')[0])) Console.WriteLine($"  {g.Count()} x {g.First()}"); Console.WriteLine($"{bad.Count} disagreements"); } return bad;
    }
    static Player? Server(Lan n, Replica c) => n.W.Who(c.Me); static bool Same(Dictionary<string, int> a, Dictionary<string, int> b) => a.Where(x => x.Value != 0).OrderBy(x => x.Key).SequenceEqual(b.Where(x => x.Value != 0).OrderBy(x => x.Key));
    static string Name_(this Identity i) => Identity.Name(i.Public);
}
