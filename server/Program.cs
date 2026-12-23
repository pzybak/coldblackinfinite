using System.Collections.Concurrent; using System.Diagnostics; using System.Runtime.InteropServices; using System.Text.Json; using System.Text.Json.Serialization; using ColdBlack.Net; using ColdBlack.Sim;
// A server without a screen. usage: coldblack-server [FOLDER]   Everything it needs is kept in that folder: server.json, world.json and its key.
var dir = Path.GetFullPath(args.FirstOrDefault() ?? "server-data"); if (args.Contains("--help") || args.Contains("-h")) { Console.WriteLine("usage: coldblack-server [FOLDER]\nThe folder (default: server-data) holds server.json, world.json and server.pem. Missing ones are made."); return 0; }
Directory.CreateDirectory(dir); string At(string n) => Path.Combine(dir, n); Action<string>? reply = null;
// server.log beside the world: everything said on the console and more, dated; the old one is kept as server.log.1 once it passes 20 MB
if (File.Exists(At("server.log")) && new FileInfo(At("server.log")).Length > 20 << 20) File.Move(At("server.log"), At("server.log.1"), true); var log = new StreamWriter(At("server.log"), true) { AutoFlush = true };
void Note(string t) { lock (log) log.WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {t}"); }
void Say(string t) { Console.WriteLine($"{DateTime.Now:HH:mm:ss} {t}"); Note(t); reply?.Invoke(t); }
var how = new JsonSerializerOptions { IncludeFields = true, WriteIndented = true, ReadCommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true, Converters = { new JsonStringEnumConverter() } };
void Put(string path, string text) { var t = path + ".tmp"; File.WriteAllText(t, text); File.Move(t, path, true); }
Config c; try { c = File.Exists(At("server.json")) ? JsonSerializer.Deserialize<Config>(File.ReadAllText(At("server.json")), how) ?? new() : new(); } catch (JsonException e) { Say($"server.json cannot be read: {e.Message}"); return 1; }
if (c.MaxPlayers is < 1 or > 200 || c.Port is < 1 or > 65535) { Say("server.json: MaxPlayers must be 1 to 200, and Port 1 to 65535"); return 1; } void SaveConfig() => Put(At("server.json"), JsonSerializer.Serialize(c, how)); SaveConfig();

World w; var file = At("world.json"); if (File.Exists(file)) { try { w = World.Load(File.ReadAllText(file), false); } catch (Exception e) { Say($"world.json cannot be read, and is left as it is: {e.Message}"); return 1; } Say($"{w.Sys.Name}, day {(int)(w.Now / 86400) + 1}, {w.Players.Count} known players"); }
else { var seed = ulong.TryParse(c.Seed, out var n) ? n : c.Seed == "" ? (ulong)Random.Shared.Next(1000000) : Rng.Hash(0, c.Seed); w = World.Empty(seed, c.Permadeath, c.Debug); Say($"A new world: {w.Sys.Name}, seed {seed}"); } w.Rules.Protect = c.Protect; w.Rules.RigsEach = c.ExtractorsEach; w.Rules.LawfulPvP = c.LawfulPvP; w.Rules.Fresh = c.NewPilotHours;
var net = new NetServer(w, new() { Name = c.Name, Password = c.Password, MaxPlayers = c.MaxPlayers, Port = c.Port, Announce = c.Announce, Admins = c.Admins, Banned = c.Banned, Only = c.Invited }, Identity.Load(At("server.pem"))) { Log = Say }; var asked = new Queue<(Player p, string line)>(); net.Typed = (p, l) => { Say($"command  {p.Name}: {l}"); asked.Enqueue((p, l)); };
UdpHost host; try { host = new UdpHost(net); } catch (IOException e) { Say(e.Message); return 1; } Say($"{c.Name} is open on UDP port {host.Port}. Type help for commands"); Task? writing = null;
void Save(bool wait = false) { if (writing is { IsCompleted: false }) { if (!wait) return; writing.Wait(); } var json = w.Save(); writing = Task.Run(() => { try { Put(file, json); } catch (Exception e) { Say("The world could not be saved: " + e.Message); } }); if (wait) writing.Wait(); } Save();

bool stop = false; var typed = new ConcurrentQueue<string>(); var reader = new Thread(() => { while (Console.ReadLine() is { } l) typed.Enqueue(l); }) { IsBackground = true }; reader.Start(); void Quit(PosixSignalContext x) { x.Cancel = true; stop = true; } using var s1 = PosixSignalRegistration.Create(PosixSignal.SIGINT, Quit); using var s2 = PosixSignalRegistration.Create(PosixSignal.SIGTERM, Quit);
var clock = Stopwatch.StartNew(); double next = 0, saved = 0, busy = 0, worst = 0, tBusy = 0, tWorst = 0; int ticks = 0, tTicks = 0; var journal = new Journal(w, net, Say, Note); while (!stop)
{
    host.Poll(); while (typed.TryDequeue(out var l)) try { Run(l.Trim()); } catch (Exception e) { Say(e.Message); }
    while (asked.TryDequeue(out var q)) { reply = t => w.Tell(q.p, t); try { if (q.line.Split(' ')[0].ToLowerInvariant() is "admin" or "unadmin") Say("Only the server's own console or server.json can change who is an admin"); else Run(q.line.Trim()); } catch (Exception e) { Say(e.Message); } reply = null; }
    double now = clock.Elapsed.TotalSeconds; if (now < next) { Thread.Sleep((int)Math.Clamp((next - now) * 1000, 1, 8)); continue; } if (now - next > 1) { Say($"Running {now - next:0.0} s behind; catching up"); next = now; } next += World.Dt;
    // nobody here: time stands still, so nothing happens to anybody's ship
    if (net.Clients.Count == 0 && !w.People.Any()) { next = now + 0.05; net.Before(); continue; }
    var t = Stopwatch.GetTimestamp(); net.Before(); w.Events.Clear(); w.Tick(); journal.Tick(now, () => { var l = tTicks == 0 ? "" : $"{tBusy / tTicks:0.00} ms a tick, {tWorst:0.0} at worst"; tBusy = tWorst = tTicks = 0; return l; }); net.After(); var ms = Stopwatch.GetElapsedTime(t).TotalMilliseconds; busy += ms; worst = Math.Max(worst, ms); ticks++; tBusy += ms; tWorst = Math.Max(tWorst, ms); tTicks++; if (now - saved > c.SaveEveryMinutes * 60) { saved = now; Save(); }
}
Say("Closing"); host.Dispose(); Save(true); log.Dispose(); return 0;

void Run(string line)
{
    var a = line.Split(' ', 2, StringSplitOptions.TrimEntries); var arg = a.Length > 1 ? a[1] : ""; if (a[0] == "") return; Player? Who() { var p = w.Players.FirstOrDefault(p => p.Id == arg || string.Equals(p.Name, arg, StringComparison.OrdinalIgnoreCase)); if (p == null) Say("No such player"); return p; }
    switch (a[0].TrimStart('/').ToLowerInvariant())
    {
        case "help": Say("players, all, say TEXT, kick NAME, ban NAME, unban KEY, admin NAME, unadmin NAME, invite KEY, save, load (how busy the server is), stop"); break;
        case "players": foreach (var p in w.People) Say($"{p.Id}  {p.Name}  {net.Of(p.Id)?.Ping} ms  {(p.Admin ? "admin  " : "")}{p.Key}"); Say($"{w.People.Count()} of {c.MaxPlayers}"); break; case "all": foreach (var p in w.Players) Say($"{p.Id}  {p.Name}  {(p.Online ? "here" : "away")}  {p.Key}"); break;
        case "say": foreach (var p in w.People) w.Tell(p, "Server: " + arg); break; case "kick": if (Who() is { } k) { if (net.Of(k.Id) is { } kc) net.Kick(kc, "You were removed from the server"); else Say("They are not here"); } break;
        case "ban": if (Who() is { Key: not "" } b) { if (!c.Banned.Contains(b.Key)) c.Banned.Add(b.Key); SaveConfig(); if (net.Of(b.Id) is { } bc) net.Kick(bc, "You are banned from this server"); Say($"{b.Name} is banned"); } break; case "unban": Say(c.Banned.Remove(arg) ? "Done" : "That key is not banned"); SaveConfig(); break;
        case "admin": if (Who() is { Key: not "" } ad) { if (!c.Admins.Contains(ad.Key)) c.Admins.Add(ad.Key); ad.Admin = true; SaveConfig(); Say($"{ad.Name} is an admin"); } break; case "unadmin": if (Who() is { } ua) { c.Admins.Remove(ua.Key); ua.Admin = false; SaveConfig(); Say("Done"); } break;
        case "invite": if (arg.Length == 32) { c.Invited.Add(arg); SaveConfig(); Say("Done. Only invited players and admins can join now"); } else Say("invite KEY, as shown by the command all"); break; case "save": Save(); Say("Saved"); break;
        case "load": Say(ticks == 0 ? "Nobody has been here" : $"{busy / ticks:0.00} ms a tick on average, {worst:0.0} at worst, of {World.Dt * 1000:0.0}. {GC.GetTotalMemory(false) >> 20} MB"); busy = worst = ticks = 0; break; case "stop": case "quit": case "exit": stop = true; break; default: Say("Unknown command. Type help"); break;
    }
}
/// <summary>server.json. Player keys are what the command "all" shows.</summary>
class Config { public string Name = "A coldblackinfinite server", Password = "", Seed = ""; public int MaxPlayers = 50, Port = Protocol.Port, ExtractorsEach = 4, SaveEveryMinutes = 5; public bool Announce = true, Permadeath, Debug; public Protection Protect = Protection.OfflineSafe; /* players may fight in lawful space (with the law after them); hours a new pilot is spared other players */ public bool LawfulPvP = true; public double NewPilotHours = 2; public List<string> Admins = new(), Banned = new(), Invited = new(); }
