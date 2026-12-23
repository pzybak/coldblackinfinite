using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>What the dedicated server writes about the game as it runs, besides joins and errors: deaths, crashes, ships docking and leaving, chat and direct messages (kept nowhere else), cheats,
/// what each player is told (trades, contracts, refusals), and every ten minutes who is where. Ship announcements go to the log file only, the rest to the console too.</summary>
sealed class Journal(World w, NetServer net, Action<string> say, Action<string> file)
{
    readonly Dictionary<string, DockState> _dock = new(); double _status = -1;
    /// <summary>The ten-minute line: who is online and where.</summary>
    public const double StatusEvery = 600;
    string Who(string id) => w.Players.FirstOrDefault(p => p.Id == id)?.Name ?? id;
    string Place(string id) => w.Ship_(id) is { } s ? $"{s.Name} ({Who(s.Owner)}){(s.Dock == DockState.Free && w.Nearest(s.Pos, 1e12) is { } n ? $", {Far((w.SiteNow[n.Id].pos - s.Pos).Length)} from {n.Name}" : "")}" : id == "" ? "space" : w.NameOf(id);
    static string Far(double d) => d < 10000 ? $"{d:0} m" : d < 1e8 ? $"{d / 1000:#,0} km" : $"{d / StarSystem.AU:0.00} AU";
    /// <summary>Called after every tick, with the tick's events still in the world.</summary>
    public void Tick(double now, Func<string> load)
    {
        var said = new HashSet<string>();
        foreach (var e in w.Events)
            switch (e.Kind)
            {
                case "death": if (w.Players.FirstOrDefault(p => p.Id == e.Who) is { } d) say($"{d.Name} died in {Place(d.Frame)}: {d.Cause}"); break;
                case "crash": if (w.Ship_(e.Who) is { } cs && e.V > 0.2) say($"{cs.Name} ({Who(cs.Owner)}) hit something at {e.V * 25:0} m/s, hull {cs.Hull:0}%"); break;
                case "chat": if (e.V > 0) { var i = e.Text.IndexOf('\n'); say($"chat  {e.Text[..Math.Max(0, i)]}: {e.Text[(i + 1)..]}"); } break;
                case "dm": if (e.V > 0 && e.Text.Split('\n', 3) is { Length: 3 } dm) say($"dm    {Who(e.Who)} > {dm[1]}: {dm[2]}"); break;
                case "cheat": say($"cheat  {Who(e.Who)}: {e.Text}"); break;
                case "title": say($"{Who(e.Who)} paid off the loan"); break;
                case "msg" when e.V == 0: say($"to {Who(e.Who)}: {e.Text}"); break;
                case "msg": if (said.Add(e.Text)) file($"ship  {e.Text}"); break;   // a ship's announcement reaches everybody aboard: once is enough
            }
        foreach (var s in w.Ships)
        {
            var was = _dock.GetValueOrDefault(s.Id, s.Dock); _dock[s.Id] = s.Dock; if (was == s.Dock || s.Owner == "") continue;
            if (s.Dock == DockState.Docked) say($"{s.Name} ({Who(s.Owner)}) docked at {Place(s.DockedAt)}");
            else if (was is DockState.Docked or DockState.Raising && s.Dock == DockState.Free) say($"{s.Name} ({Who(s.Owner)}) left {Place(s.DockedAt)}");
            else if (s.Dock == DockState.Settling) say($"{s.Name} ({Who(s.Owner)}) setting down at {Place(s.DockedAt)}");
        }
        if (now - _status < StatusEvery && _status >= 0) return; _status = now; var on = w.People.ToList();
        say($"day {(int)(w.Now / 86400) + 1} {TimeSpan.FromSeconds(w.Now % 86400):hh\\:mm}, {on.Count} online{(on.Count > 0 ? ": " + string.Join(", ", on.Select(p => $"{p.Name} in {Place(p.Frame)}{(net.Of(p.Id) is { } c ? $" ({c.Ping} ms)" : "")}")) : "")}. {load()}");
    }
}
