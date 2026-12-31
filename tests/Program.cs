using ColdBlack.Sim; using ColdBlack.Sim.Computer; using System.Diagnostics; using ColdBlack.Net;
// A plain console runner: no packages, no network. `dotnet run --project tests [filter] [--part k/n]`
if (args.Length == 2 && args[0] == "--solids")
{   // for art/build.sh, which checks the models against what a player can bump into
    foreach (var (n, k) in new[] { ("kestrel", StructureDef.Kestrel), ("merlin", StructureDef.Merlin), ("pelican", StructureDef.Pelican), ("exchange", StructureDef.Exchange), ("smelter", StructureDef.Smelter), ("gardens", StructureDef.Gardens), ("works", StructureDef.Works), ("warren", StructureDef.Warren), ("outpost", StructureDef.Outpost), ("port", StructureDef.Port), ("wreck0", StructureDef.WreckOf("wk0")), ("wreck1", StructureDef.WreckOf("wk1")), ("wreck2", StructureDef.WreckOf("wk2")) }) File.WriteAllText(Path.Combine(args[1], n + ".json"), "[" + string.Join(",", k.Solids.Where(s => s.Mat != "canopy").Select(s => s.Box).Concat(k.Glass.Select(g => g.Box)).Concat(k.Doors.Select(d => d.Box)).Concat(k.Hot).Select(b => FormattableString.Invariant($"[{b.Min.X},{b.Min.Y},{b.Min.Z},{b.Max.X},{b.Max.Y},{b.Max.Z}]"))) + "]");
    File.WriteAllText(Path.Combine(args[1], "berths.json"), "{" + string.Join(",", new[] { ("exch", StructureDef.Exchange), ("smelt", StructureDef.Smelter), ("gard", StructureDef.Gardens), ("works", StructureDef.Works), ("warr", StructureDef.Warren), ("op", StructureDef.Outpost), ("pt", StructureDef.Port) }.Select(x => $"\"{x.Item1}\":[" + string.Join(",", x.Item2.Berths.Select(b => FormattableString.Invariant($"[{b.At.X},{b.At.Y},{b.At.Z},{b.Turn}]"))) + "]")) + "}");   /* where the bays are: the outer hulls are cut out of them (Set.carve in art/kit.py) */
    for (int i = 0; i < 3; i++) { var b = StructureDef.Exchange.Berths[i]; string J(IEnumerable<Box> l) => "[" + string.Join(",", l.Select(x => b.Bay(x)).Select(b => FormattableString.Invariant($"[{b.Min.X},{b.Min.Y},{b.Min.Z},{b.Max.X},{b.Max.Y},{b.Max.Z}]"))) + "]"; var all = StructureDef.Exchange; var t = J(all.Solids.Where(s => s.Mat != "shaft").Select(s => s.Box).Concat(all.Glass.Select(g => g.Box)).Concat(all.Doors.Select(d => d.Box)).Where(x => b.Place(StructureDef.BayRoom).Grow(1).Hits(x))); File.WriteAllText(Path.Combine(args[1], $"bay{i}.json"), t); if (i == 0) File.WriteAllText(Path.Combine(args[1], "bay.json"), t); }
    return 0;
}
if (args.Length > 0 && args[0] == "--worlds")
{
    int fit = 0, air = 0, homeAir = 0, none = 0; for (ulong sd = 1; sd <= 200; sd++) { var sys = StarSystem.Generate(sd); var home = sys.Bodies.Where(b => b.Parent == 0 && b.Kind != BodyKind.Star).OrderBy(b => Math.Abs(b.TempK - 280)).First(); var c = sys.Bodies.Where(b => b.Landable && b.SurfaceP > 0).ToList(); air += c.Count; fit += c.Count(Air.Fit); if (c.Contains(home)) homeAir++; if (c.Count == 0) none++;
        if (sd <= 12) Console.WriteLine($"{sd}: " + string.Join("  ", c.Select(b => $"{b.Name} {b.Kind} {b.SurfaceP / 1e5:0.00}bar {b.SurfaceT - 273:0}C g{b.SurfaceG:0.0} R{b.R / 1e3:0}km{(Air.Fit(b) ? " FIT" : "")}{(b == home ? " HOME" : "")}{(b.Parent > 0 ? " moon" : "")}"))); }
    Console.WriteLine($"air-landable {air}, fit {fit}, home is air-landable {homeAir}, systems with none {none}");
    int nc = 0; for (ulong sd = 1; sd <= 200; sd++) { var sys = StarSystem.Generate(sd); nc += sys.Cities.Count; if (sd > 8) continue;
        foreach (var c in sys.Cities) { var t0 = DateTime.Now; var land = c.Land; int nb = 0; double tall = 0; long e = (long)Math.Ceiling(c.Reach * City.Edge / StarSystem.CityPitch); for (long i = -e; i <= e; i++) for (long j = -e; j <= e; j++) foreach (var b in land.Block(c, i, j)) { nb++; tall = Math.Max(tall, b.Top - b.Base); }
            Console.WriteLine($"  {sd} {c.Name} on {sys.Bodies[c.Body].Name} ({sys.Bodies[c.Body].Kind}{(c.Sealed ? ", sealed" : "")}) {c.People}, reach {c.Reach / 1000:0.0} km, tallest planned {c.Tall:0} m built {tall:0} m, {nb} buildings in {(DateTime.Now - t0).TotalSeconds:0.0} s, trade x{c.Trade:0.0}"); } }
    Console.WriteLine($"{nc} cities in 200 systems"); return 0;
}
if (args.Length > 1 && args[0] == "--replay") return Career.Replay(args[1], args.Length > 2 ? double.Parse(args[2]) : 90);
if (args.Length > 0 && args[0] == "--restarts") { var rb = Career.Restarts(args.Length > 1 ? ulong.Parse(args[1]) : 7); foreach (var x in rb) Console.WriteLine("  " + x); Console.WriteLine($"{rb.Count} problems"); return rb.Count == 0 ? 0 : 1; }
if (args.Length > 1 && args[0] == "--steep") { foreach (var a in args.Skip(1)) Console.WriteLine("  " + RoughDriveTests.Steep(ulong.Parse(a))); return 0; }
if (args.Length > 3 && args[0] == "--rough") { var (sp, line, tr) = RoughDriveTests.Go(ulong.Parse(args[1]), args[2], double.Parse(args[3]) * Math.PI / 180, args.Length > 4 ? double.Parse(args[4]) : 2000); Console.WriteLine("  " + line); return tr ? 1 : 0; }   /* one drive across a rough moon: `--rough SEED rover|bike HEADING° [METRES]` */
if (args.Length > 1 && args[0] == "--drive") { var db = Career.DriveOn(args[1], args.Length > 2 ? args[2] : "ship"); Console.WriteLine($"{db.Count} problems"); return db.Count == 0 ? 0 : 1; }
if (args.Length > 1 && args[0] == "--ground") { var gb = Career.Trial(args[1], args.Length > 2 ? ulong.Parse(args[2]) : 7); foreach (var x in gb) Console.WriteLine("  " + x); Console.WriteLine($"{gb.Count} problems"); return gb.Count == 0 ? 0 : 1; }
if (args.Length > 0 && args[0] == "--career") return Career.Run(args.Length > 1 ? double.Parse(args[1]) : 3, args.Length > 2 ? ulong.Parse(args[2]) : 7, args.Length > 3 ? int.Parse(args[3]) : 1);
if (args.Length > 0 && args[0] == "--soak") return Soak.Run(args.Length > 1 ? double.Parse(args[1]) : 10, args.Length > 2 ? int.Parse(args[2]) : 10, true).Count == 0 ? 0 : 1;
if (args.Length >= 2 && args[0] == "--load") return Load.Run(args[1], args.Length > 2 ? int.Parse(args[2]) : 100, args.Length > 3 ? int.Parse(args[3]) : 40, args.Length > 4 ? args[4] : "");
if (args.Length > 0 && args[0] == "--scale") return Career.Scale(args.Length > 1 ? int.Parse(args[1]) : 32, args.Length > 2 ? int.Parse(args[2]) : 16, args.Length > 3 ? double.Parse(args[3]) : 8, args.Length > 4 ? ulong.Parse(args[4]) : 7);
if (args.Length > 0 && args[0] == "--hitches") return Career.Hitches(args.Length > 1 ? ulong.Parse(args[1]) : 7);
if (args.Length > 0 && args[0] == "--mathbits") return MathBits.Run();
if (args.Length > 0 && args[0] == "--fingerprint") return Career.Fingerprint(args.Length > 1 ? ulong.Parse(args[1]) : 7);
/* `--part k/n` runs every n-th test from the k-th (from 0), so the suite can run as n processes side by side */
int part = 0, parts = 1; { int pi = Array.IndexOf(args, "--part"); if (pi >= 0 && pi + 1 < args.Length) { var kn = args[pi + 1].Split('/'); part = int.Parse(kn[0]); parts = int.Parse(kn[1]); args = args.Where((_, i) => i != pi && i != pi + 1).ToArray(); } }
int bad = 0, ok = 0, seen = 0; var filter = args.FirstOrDefault() ?? "";
void T(string name, Action f) { if (!name.Contains(filter) || seen++ % parts != part) return; var sw = Stopwatch.StartNew(); try { f(); ok++; Console.WriteLine($"  ok    {name}  ({sw.ElapsedMilliseconds} ms)"); } catch (Exception e) { bad++; Console.WriteLine($"  FAIL  {name}\n        {e.Message}\n{(e is Check ? "" : e.StackTrace)}"); } }
void Is(bool c, string m) { if (!c) throw new Check(m); }

string RunLc(string src, int ms = 2000) { var c = new Cpu(Tier.Standard); var t = new Terminal(); c.Bus = new TermBus(t); c.Load(Assembler.Build(Compiler.ToAsm(src, true)).Words); c.Reset(); for (int i = 0; i < ms / 10; i++) c.Run(0.01); Is(c.Fault == null, "cpu fault " + c.Fault); return t.Text().TrimEnd(); }
void Lc(string body, string want) { var got = RunLc(body); Is(got == want, $"wanted '{want}', got '{got}'"); }
World New(ulong seed = 7) => World.Create(seed, "Tester", false);
void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); } }
void Quiet(World w) { var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; s.Breakers[2].Closed = true; s.Rooms[7].Valve = 1; s.Rooms[7].Gas = s.Def.Rooms[7].Box.Volume; foreach (var r in s.Rooms) r.Temp = 16; Run(w, 3); }
// Walk like a player: turn toward a point in the ship and hold forward.
void FaceTo(World w, Player p, D3 at) { var v = at - p.Eye; p.Rot = Quat.Look(new D3(v.X, 0, v.Z), D3.Up); p.Pitch = Math.Atan2(v.Y, Math.Sqrt(v.X * v.X + v.Z * v.Z)); }
bool Walk(World w, Player p, double x, double z, double max = 12) { for (int i = 0; i < max * 60; i++) { var to = new D3(x - p.Pos.X, 0, z - p.Pos.Z); if (to.Length < 0.12) { w.Submit(p.Id, new CInput(default)); w.Tick(); return true; } p.Rot = Quat.Look(to, D3.Up); w.Submit(p.Id, new CInput(new() { Z = -Math.Min(1, to.Length * 3) })); w.Tick(); } w.Submit(p.Id, new CInput(default)); w.Tick(); return false; }
void Use(World w, Player p, string key, string frame, double hold = 0.1) { var def = w.FrameDef(frame); var f = def.Fix(key); var spot = f.Box.Center + f.Face * (Math.Abs(f.Box.Size.Dot(f.Face)) / 2); FaceTo(w, p, p.Frame == frame ? spot : w.BayOf(w.Ships.First(s => s.Id == frame)).Out(spot)); Is(w.Look(p)?.Key == key, $"aimed at {key} from {p.Pos} but saw {w.Look(p)?.Key ?? "nothing"}"); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, hold); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }
void Door(World w, int i) { w.Ships[0].DoorOpen[i] = true; }

Console.WriteLine("computer");
T("cpu arithmetic and flags", () => { var c = new Cpu(Tier.Basic); c.Load(Assembler.Build(".org 0\n.word go\n.org 16\ngo: mov r0, 0x7fff\n add r0, 1\n jn neg\n halt\nneg: jl bad\n mov r1, 7\n mul r1, 6\n mov r2, 100\n mod r2, 7\n mov r3, -20\n sdiv r3, 6\n halt\nbad: halt").Words); c.Reset(); c.Run(1); Is(c.R[0] == 0x8000 && c.R[1] == 42 && c.R[2] == 2 && (short)c.R[3] == -3, $"{c.R[0]:x} {c.R[1]} {c.R[2]} {(short)c.R[3]}"); Is(c.Halted, "halt"); });
T("cpu stack, calls and interrupts", () => { var c = new Cpu(Tier.Basic); c.Load(Assembler.Build(".word go, tick\n.org 16\ngo: mov r0, 10\n out 0xff00, r0\n ei\nlp: wait\n jmp lp\ntick: add r5, 1\n iret").Words); c.Reset(); for (int i = 0; i < 100; i++) c.Run(0.01); Is(c.R[5] is >= 95 and <= 100, $"ticks {c.R[5]}"); Is(c.SP == 16383, "stack balanced"); });
T("assembler reports the line", () => { try { Assembler.Build("nop\nnop\nfrob r1"); Is(false, "no error"); } catch (BuildError e) { Is(e.Line == 3, "line " + e.Line); } });
T("disassembler round trip", () => { var img = Assembler.Build(Ship.Asset("latticeos.asm")); int bads = 0; for (int a = 16; a < 600;) { var (t, n) = Assembler.Disasm(x => x < img.Words.Length ? img.Words[x] : (ushort)0, (ushort)a); if (!t.StartsWith(".word")) { var b = Assembler.Build(t); for (int k = 0; k < n; k++) if (b.Words[k] != img.Words[a + k]) bads++; } a += n; } Is(bads == 0, bads + " mismatches"); });
T("every instruction is bounded: random memory never escapes", () => { var r = new Rng(99); for (int k = 0; k < 400; k++) { var t = Tier.All[k % 5]; var c = new Cpu(t); for (int i = 0; i < Math.Min(c.Mem.Length, 70000); i++) c.Mem[i] = (ushort)r.Next(); c.Bus = new TermBus(new Terminal()); c.Reset(); c.IE = true; for (int i = 0; i < 20; i++) { c.Raise((int)r.Int(0, 15)); c.Run(0.02); } } });
T("assembler and compiler survive garbage", () => { var r = new Rng(5); const string ch = "int main(){}[];=+-*/&|<>!~^%,.:'\"\\ \n0x9arfwhilefor"; for (int k = 0; k < 3000; k++) { var s = new string(Enumerable.Range(0, (int)r.Int(1, 120)).Select(_ => ch[(int)r.Int(0, ch.Length - 1)]).ToArray()); if (k % 3 == 0) s = "void main(){" + s; try { Assembler.Build(s); } catch (BuildError) { } try { Assembler.Build(Compiler.ToAsm(s, true)); } catch (BuildError) { } } });
T("compiler is safe against nesting bombs", () => { foreach (var s in new[] { "void main(){x=" + new string('(', 5000) + "}", "int a[2]; void main(){ a" + string.Concat(Enumerable.Repeat("[a", 40)) + string.Concat(Enumerable.Repeat("]", 40)) + "=1;}" }) { var sw = Stopwatch.StartNew(); try { Compiler.ToAsm(s, true); } catch (BuildError) { } Is(sw.ElapsedMilliseconds < 3000 * Slow.K, "too slow: " + sw.ElapsedMilliseconds); } });
T("lc: expressions", () => Lc("void main(){ printn(2+3*4-10/3); putc(32); printn(-17%5); putc(32); printn((1<<6)|3); putc(32); printn(7>3 && 2!=2 || 5<=5); putc(32); printn(!0 + ~0); }", "11 -2 67 1 0"));
T("lc: recursion and loops", () => Lc("int fib(int n){ if(n<2) return n; return fib(n-1)+fib(n-2);} void main(){ for(int i=0;i<12;i++){ if(i==3) continue; if(i==10) break; printn(fib(i)); putc(32);} int k=3; while(k) { k--; printn(k);} }", "0 1 1 3 5 8 13 21 34 210"));
T("lc: arrays, pointers, strings", () => Lc("int g[4]={1,2,3}; int s[]=\"hey\"; int sum(int *a,int n){int t=0; for(int i=0;i<n;i++) t+=a[i]; return t;} void main(){ int b[3]; b[0]=5; b[1]=b[0]*2; b[2]=1; g[3]=sum(b,3); printn(sum(g,4)); print(s); int x=4; int *p; }", "22hey") );
T("lc: good errors", () => { foreach (var (s, l) in new[] { ("void main(){\n foo();\n}", 2), ("void main(){\n\n x = 1;\n}", 3), ("int a;\nint a;", 2) }) try { Compiler.ToAsm(s, true); Is(false, "accepted " + s); } catch (BuildError e) { Is(e.Line == l, $"line {e.Line} for {s}: {e.Message}"); } });

Console.WriteLine("stock os");
string Type(World w, Computer_ c, string s, double t = 1.2) { c.Term.Put(12); foreach (var ch in s + "\n") c.Term.Keys.Enqueue(ch); Run(w, t); return c.Term.Text(); }
T("os boots and runs commands", () =>
{
    var w = New(); Quiet(w); var c = w.Ships[0].Computers[0]; Is(c.Term.Text().Contains("LatticeOS 1.3"), "banner: " + c.Term.Text());
    var t = Type(w, c, "stat"); Is(t.Contains("REACTOR") && t.Contains("all nominal"), t); t = Type(w, c, "rooms"); Is(t.Contains("cargo hold"), t); t = Type(w, c, "power"); Is(t.Contains("18.0"), t);
    Type(w, c, "brk 3"); Is(!w.Ships[0].Breakers[2].Closed, "breaker"); t = Type(w, c, "nonsense"); Is(t.Contains("unknown"), t); t = Type(w, c, "peek 0x1004"); Is(t.Contains("FFFF"), t); Is(w.Ships[0].Mfd.Text(true).Contains("BREAKER OPEN"), "mfd: " + w.Ships[0].Mfd.Text(true));
});
T("the ship computer's help lists each command with its argument, and a word where a number goes is refused", () =>
{
    var w = New(); Quiet(w); var p = w.Players[0]; p.AtTerminal = true; p.TermAt = "ship1"; var c = w.Ships[0].Computers[0]; Run(w, 0.5);
    var t = Type(w, c, "help"); Is(t.Contains("brk <1-6>") && t.Contains("ap <0-3>"), t); t = Type(w, c, "ap n"); Is(t.Contains("approach target") && !t.Contains("ok"), t); Is(w.Ships[0].Autopilot == 0, "autopilot " + w.Ships[0].Autopilot);
    t = Type(w, c, "brk x"); Is(t.Contains("needs a valid number"), t);
});
T("user program runs and returns; background hook keeps running", () =>
{
    var w = New(); Quiet(w); var p = w.Players[0]; p.AtTerminal = true; p.TermAt = "ship1"; var c = w.Ships[0].Computers[0];
    w.Submit("p1", new CFlash(0, "int n; void tick(){ n++; out(6*256, 40 + n % 20); } void main(){ print(\"hi there\"); background(&tick); }", "lc")); Run(w, 0.1); Is(w.Events.Any(e => e.Kind == "build" && e.V == 1), string.Join("|", w.Events.Select(e => e.Text)));
    var t = Type(w, c, "run"); Is(t.Contains("hi there"), t); Run(w, 1); Is(w.Ships[0].LightLevel is >= 40 and < 60, "lights " + w.Ships[0].LightLevel); t = Type(w, c, "ver"); Is(t.Contains("1.3"), "shell still alive: " + t);
});
T("vault terminal: wrong code refused, 64-word overflow gets in", () =>
{
    var w = New(); var k = w.Wrecks[0]; w.Players[0].Frame = k.Id; w.Players[0].Pos = new(0, 1, 5); w.Players[0].Walking = false; w.Players[0].SuitOn = true; Run(w, 1); var c = k.Computer; var t = Type(w, c, "letmein"); Is(t.Contains("denied"), t); Type(w, c, "door 2"); Is(!k.VaultOpen, "opened without access");
    t = Type(w, c, new string('a', 64)); Is(t.Contains("denied"), "64 exactly should fail: " + t); t = Type(w, c, new string('a', 70), 2); Is(t.Contains("welcome"), t); Type(w, c, "door 2"); Is(k.VaultOpen, "vault should open");
});
T("interlock PLC shuts a door onto vacuum", () => { var w = New(); Quiet(w); var s = w.Ships[0]; s.Rooms[4].Gas = 0; s.Rooms[4].Valve = 0; s.DoorOpen[3] = true; Run(w, 1); Is(!s.DoorOpen[3], "door still open"); Is(s.P(2) > 0.5, "corridor kept its air"); });

Console.WriteLine("ship systems");
T("overload trips the breaker and names the cause", () => { var w = New(); var s = w.Ships[0]; s.Breakers[2].Closed = true; Run(w, 12); Is(!s.Breakers[2].Closed, "should trip"); Is(s.Log.Any(l => l.Contains("HAB tripped")), "log"); });
T("moving the heater fixes it for good", () => { var w = New(); Quiet(w); Run(w, 240); Is(w.Ships[0].Breakers.All(b => b.Closed), "trip: " + string.Join("\n", w.Ships[0].Log)); Is(w.Ships[0].GravityOn, "gravity"); });
T("bypassed overload burns a device", () => { var w = New(); var s = w.Ships[0]; s.Breakers[2].Closed = true; s.Breakers[2].Bypass = true; Run(w, 20); Is(s.Faults.Any(f => f.Cause.StartsWith("overload")), "no fault"); Is(s.Rooms.Any(r => r.Fire > 0), "no fire"); });
T("a healthy ship left alone for six hours has no new faults", () => { var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; for (int h = 0; h < 12; h++) { p.Food = p.Water = 100; Run(w, 1800); } Is(!p.Dead, p.Cause); Is(s.Faults.Count == 0, string.Join(";", s.Faults.Select(f => f.Label + f.Cause))); Is(s.P(1) > 0.95 && s.Rooms[1].Temp > 18, $"p {s.P(1)} t {s.Rooms[1].Temp}"); Is(s.Fuel > 5 && s.Water > 40, $"fuel {s.Fuel} water {s.Water} air {s.Air}"); });
T("breach drains a room; sealing and the vent restore it", () => { var w = New(); Quiet(w); var s = w.Ships[0]; s.Rooms[1].Valve = 0; s.AddFault("breach", "", 1, new(-2.4, 1, -3), 1, "test", 0); Run(w, 120); Is(s.P(1) < 0.1, "p " + s.P(1)); s.Repair(s.Faults[0]); s.Rooms[1].Valve = 1; Run(w, 60); Is(s.P(1) > 0.9, "refill " + s.P(1)); });
T("air is conserved between tank and rooms", () => { var w = New(); Quiet(w); var s = w.Ships[0]; w.Players.Clear(); s.D("o2gen").On = false; double A() => s.Air + s.Rooms.Sum(r => r.Gas); var a = A(); s.DoorOpen[1] = s.DoorOpen[2] = true; s.AirlockPump = -1; s.Rooms[4].Valve = 0; Run(w, 60); Is(Math.Abs(A() - a) < 1e-6, $"{a} -> {A()}"); });

Console.WriteLine("body");
T("airlock empties, stays empty, opens, and fills again from its own panel", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; p.Walking = true; p.Up = D3.Up; p.Pos = new(1.5, 0.05, 0.1); p.Crouched = false; Run(w, 0.3); Is(s.Rooms[4].Valve > 0.9, "the valve is left as a new game has it"); double a = s.Air + s.Rooms.Sum(r => r.Gas);
    Use(w, p, "lockpanel", s.Id); Run(w, 6); Is(s.P(4) < 0.01, $"pumped out, {s.P(4):0.00} atm"); Run(w, 30); Is(s.P(4) < 0.01, $"stays empty, {s.P(4):0.00} atm"); Is(s.P(2) > 0.95, "corridor untouched");
    s.DoorOpen[4] = true; Run(w, 10); double air = s.Air; s.D("o2gen").On = false; Run(w, 10); Is(Math.Abs(s.Air - air) < 1e-6, "an open outer door does not drain the tank"); s.DoorOpen[4] = false; Run(w, 1); Use(w, p, "lockpanel", s.Id); Run(w, 6); Is(s.P(4) > 0.95, $"filled, {s.P(4):0.00} atm"); s.DoorOpen[3] = true; Run(w, 2); Is(s.DoorOpen[3] && s.P(4) > 0.9, "inner door opens onto air");
});
T("a forced door stays open long enough to use", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.Walking = true; p.Up = D3.Up; p.Pos = new(1.5, 0.05, 0.1); Run(w, 0.3); FaceTo(w, p, new(2.4, 1.2, 0.1)); Is(w.Look(p)?.Use == "force open", "" + w.Look(p));
    w.Submit("p1", new CInput(new() { Use = true })); Run(w, 2.7); w.Submit("p1", new CInput(default)); Run(w, 2); Is(s.DoorOpen[4], "shut again at once"); Is(s.P(2) > 0.95, "inner door held");
});
T("the airlock can be worked from outside, even with the inner door open", () =>
{
    foreach (bool inner in new[] { false, true })
    {
        var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; s.DoorOpen[3] = inner; p.Walking = false; p.Pos = new(3.6, 1.3, 0.1); p.Vel = D3.Zero; p.Pitch = 0; p.Rot = Quat.Look(new(-1, 0, 0), D3.Up); w.Tick();
        Is(w.Look(p)?.Use == "cycle airlock", "" + w.Look(p)); w.Submit("p1", new CInput(new() { Use = true })); Run(w, 0.1); w.Submit("p1", new CInput(default)); for (int i = 0; i < 600 && !s.DoorOpen[4]; i++) { p.Vel = D3.Zero; w.Tick(); }
        Is(s.DoorOpen[4] && !s.DoorOpen[3] && s.P(4) < 0.05, "opened onto vacuum"); Run(w, 5); Is(s.DoorOpen[4], "stays open"); Is(s.P(2) > 0.9, "corridor kept its air");
        for (int i = 0; i < 600 && p.Pos.X > 1.7; i++) { w.Submit("p1", new CInput(new() { Z = -0.5 })); w.Tick(); } w.Submit("p1", new CInput(default)); Run(w, 1); Is(w.RoomOf(p).room == 4, "inside " + p.Pos); s.DoorOpen[4] = false; Run(w, 0.5); Use(w, p, "lockpanel", s.Id); Run(w, 5); Is(s.P(4) > 0.95, "filled"); s.DoorOpen[3] = true; Run(w, 1); Is(s.DoorOpen[3], "inner door opens");
    }
});
T("suit thrusters stop when gravity or death ends the flight", () =>
{
    foreach (var how in new[] { "gravity", "death" })
    {
        var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; p.Walking = false; p.Pos = new(4.2, 1.3, 0.1); p.Vel = D3.Zero; p.Pitch = 0; p.Rot = Quat.Look(new(-1, 0, 0), D3.Up); s.Rooms[4].Gas = 0; s.Rooms[4].Valve = 0; s.DoorOpen[4] = true;
        w.Submit("p1", new CInput(new() { Z = -1 })); Run(w, 0.2); Is(p.Thrusting, "thrusting outside"); if (how == "death") w.Kill(p, "a test"); else { p.Pos = new(0, 1.0, 0.1); /* the empty airlock has no weight; the corridor has */ for (int i = 0; i < 600 && !p.Walking; i++) w.Tick(); Is(p.Walking, "on the corridor floor"); } w.Submit("p1", new CInput(default)); Run(w, 1); Is(!p.Thrusting, "still thrusting after " + how);
    }
});
T("collision warning: in time to brake, quiet otherwise", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; s.Assist = false; s.AngVel = D3.Zero; var wk = w.Sys.Sites.First(x => x.Def == "wreck"); var (c, v) = w.SiteNow[wk.Id]; var dir = new D3(0, 0, 1);
    void Put(double dist, double speed, D3 off = default) { (c, v) = w.SiteNow[wk.Id]; s.Pos = c + dir * dist + off; s.Vel = v - dir * speed; s.RefVel = v; Run(w, 0.2); }
    Put(4000, 30); Is(s.Warn == null, "4 km out is too early: " + s.Warn); Put(80, 30); Is(s.Warn?.Name == wk.Name && s.Warn.Time is > 0.5 and < 4, "80 m at 30 m/s: " + s.Warn); Put(80, 30, new(0, 300, 0)); Is(s.Warn == null, "passing 300 m clear: " + s.Warn); Put(80, -30); Is(s.Warn == null, "leaving: " + s.Warn); Put(80, 1); Is(s.Warn == null, "creeping in: " + s.Warn);
    Put(1500, 200); Is(s.Warn != null, "1.5 km at 200 m/s cannot stop much later"); s.Assist = true; s.Throttle = 0; double hull = s.Hull; Run(w, 25); Is(s.Hull == hull, "braking on the warning still hit it");
});
T("the docking autopilot and a normal launch raise no collision warning", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; w.SetAutopilot(s, 2); for (int i = 0; i < 60 * 300 && s.Dock != DockState.Docked; i++) { w.Tick(); Is(s.Warn == null, "docking: " + s.Warn); } Is(s.Dock == DockState.Docked, "docked"); w.Launch(s); for (int i = 0; i < 60 * 25; i++) { w.Tick(); Is(s.Warn == null, "launch: " + s.Warn); } Is(s.Dock == DockState.Free, "free");
});
T("mass lock says how far is left and stays out of the log", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var k = w.Lock(s); Is(k is { left: > 0 and < 5000 }, "lock " + k); int n = s.Log.Count; w.Events.Clear(); for (int i = 0; i < 5; i++) w.ToggleSuper(s); Is(s.Log.Count == n && s.Super == Sc.Off, "log"); Is(w.Events.Any(e => e.Text.StartsWith("Too close for supercruise. Get 5 km clear")), string.Join("|", w.Events.Select(e => e.Text)));
});
T("the airlock locker holds only the suit; the drill and the spare patches are in the hold", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.Bag.Clear(); p.Walking = true; p.Up = D3.Up; p.Pos = new(1.4, 0.05, 0.5); var f = s.Def.Fix("locker"); FaceTo(w, p, f.Box.Center); Is(w.Look(p)?.Key == "locker", "aim " + w.Look(p)); Is(w.Look(p)!.Alt == "{key:alt} paint your suit", "the alt use: " + w.Look(p)!.Alt);   /* opens a page and hands nothing out */
    for (int i = 0; i < 2; i++) { w.Submit("p1", new CInput(new() { Alt = true })); Run(w, 0.1); w.Submit("p1", new CInput(default)); Run(w, 0.1); } Is(!p.Has("patch"), "a patch from the locker"); Is(s.Cargo.GetValueOrDefault("drill") == 1 && s.Cargo.GetValueOrDefault("patch") == 3, $"hold: {s.Cargo.GetValueOrDefault("drill")} drill, {s.Cargo.GetValueOrDefault("patch")} patches");
});
T("cheat commands do nothing outside debug mode", () => { var w = New(); var p = w.Players[0]; int c = p.Credits; foreach (var l in new[] { "money 5000", "god", "debt 0", "dock" }) w.Submit("p1", new CCheat(l)); w.Tick(); Is(p.Credits == c && !p.God && w.Players[0].Loan.Debt == 48000 && w.Ships[0].Dock == DockState.Free, "changed"); });
T("debug mode: no debt, and every command works", () =>
{
    var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; Ship S() => w.Ships.First(x => x.Owner == "p1"); string Do(string l) { w.Events.Clear(); w.Submit("p1", new CCheat(l)); w.Tick(); return w.Events.LastOrDefault(e => e.Kind == "cheat")?.Text ?? ""; }
    Is(w.Players[0].Loan.Debt == 0, "debt"); w = World.Load(w.Save()); p = w.Players[0]; Is(w.Debug && w.Players[0].Loan.Debt == 0, "survives a save"); Is(!w.Objective(p).Contains("Pay "), w.Objective(p)); foreach (var (use, _) in World.CheatHelp) Is(Do("help").Contains(use), use);
    int c = p.Credits; Do("money 5000"); Is(p.Credits == c + 5000, "money"); Do("money -999999999"); Is(p.Credits == 0, "money floor"); Do("fix"); Run(w, 5); Is(S().Faults.Count == 0 && S().Breakers.All(b => b.Closed) && Enumerable.Range(0, 8).All(i => S().P(i) > 0.95) && p.Walking, "fix"); S().Fuel = 3; Do("fill"); Is(S().Fuel > 99, "fill");
    Is(Do("give medkit 2").Contains("2 in your pack") && p.Has("medkit", 2), "give"); Is(Do("give hull patch 1").StartsWith("Hull patch"), "by name"); Is(Do("give steel 30").Contains("in the hold"), "overflow to hold"); Is(Do("give unicorn").StartsWith("No item"), "unknown item"); Is(Do("places").Contains("st0"), "places"); Is(Do("items").Contains("medkit"), "items");
    foreach (var t in w.Targets().Where(t => t.type != "Star" && w.Site(t.id)?.Type != "City").ToList()) { Do("goto " + StarSystem.Local(t.id)); Is(!S().Destroyed && S().Target == t.id, t.id); Run(w, 5); Is(!p.Dead && !S().Destroyed && S().Hull == 100 && S().Warn == null && w.RoomOf(p).ship == S(), $"{t.name}: hull {S().Hull} warn {S().Warn}"); }
    Do("dock st1"); Run(w, 2); Is(S().DockedAt == "home/st1" && w.StationOf(p) == "home/st1" && w.RoomOf(p).ship == S(), "dock"); p.Pos = new(49, 0.05, -4); Do("goto wk0"); Run(w, 1); Is(p.Frame == S().Id && S().Dock == DockState.Free && w.RoomOf(p).room >= 0, "goto brings you along"); Do("dock"); Run(w, 1); Is(S().Dock == DockState.Docked, "dock nearest"); Do("goto st0");
    double now = w.Now; Is(Do("time 24") == "24 hours later" && w.Now - now > 86399, "time"); Is(w.Players[0].Loan.Missed == 0, "no debt, no missed payments"); Do("leak cargo"); Is(S().Faults.Any(f => f.Kind == "breach" && f.Room == 7), "leak"); Do("fire galley"); Do("fire 99"); Do("fix"); Do("god"); p.Food = 1; w.Hurt(p, "head", 500, "x"); w.Kill(p, "x"); Run(w, 1); Is(!p.Dead && p.Head == 100 && p.Food == 100, "god");
    var b = w.Sys.Bodies[1]; S().Pos = w.BodyNow[1]; Run(w, 1); Is(!S().Destroyed && (S().Pos - w.BodyNow[1]).Length >= b.R, "god ship leaves a planet"); Do("god off"); p.Torso = 20; Do("heal"); Is(p.Torso == 100, "heal"); p.Frame = "home/st0"; p.Pos = new(49, 0.05, -4); Do("board"); Is(w.RoomOf(p).ship == S(), "board"); var old = S().Id; Do("newship"); Run(w, 1); Is(S().Id != old && w.RoomOf(p).ship == S() && w.Players[0].Loan.Debt == 0, "newship"); Do("debt 100"); Is(w.Players[0].Loan.Debt == 100, "debt N"); Is(Do("frob").StartsWith("Unknown"), "unknown"); foreach (var g in new[] { "", "give", "goto", "goto nowhere", "time", "time 1e99", "money x", "dock wk0", "leak nowhere", "give steel -5" }) Do(g);
});
T("every hull: each door walks through, the airlock cycles, the seat takes a pilot, and the tube reaches the outer door", () =>
{
    foreach (var h in HullDef.All)
    {
        var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; void Do(string l) { w.Submit("p1", new CCheat(l)); w.Tick(); } Do("newship " + h.Id); Do("fix"); Do("fill"); var s = w.Mine(p)!; var d = s.Def; Run(w, 3); Is(s.Model == h.Id && w.Ships.Count(x => x.Owner == "p1") == 1, h.Id + ": one new ship");
        Is(d.Rooms.Count <= 8 && d.Doors.Count <= 8 && d.Fixtures.Count(f => f.Kind == Fx.Valve) == d.Rooms.Count && StructureDef.ShipDevices.All(x => x.Fixture == "" || d.Fixtures.Any(f => f.Id == x.Fixture)), h.Id + ": fixtures");
        D3 Mid(int r) { var b = d.Rooms[r].Box; var c = new D3(b.Center.X, 0.05, b.Center.Z); return d.Solids.Any(x => x.Box.Grow(0.4).Has(c + new D3(0, 0.5, 0))) ? new D3(b.Center.X, 0.05, b.Min.Z + 0.6) : c; }
        for (int i = 0; i < d.Doors.Count; i++)
        {
            var dr = d.Doors[i]; if (dr.B < 0) continue; for (int k = 0; k < d.Doors.Count; k++) s.DoorOpen[k] = k != d.LockOut; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; var a = d.Rooms[dr.A].Box; var c = dr.Box.Center;
            var n = dr.Box.Size.X > dr.Box.Size.Z ? new D3(0, 0, Math.Sign(a.Center.Z - c.Z)) : new D3(Math.Sign(a.Center.X - c.X), 0, 0); var from = new D3(c.X, 0.05, c.Z) + n * 0.6; var to = new D3(c.X, 0.05, c.Z) - n * 0.6; p.Pos = from; Run(w, 0.1);
            Is(w.RoomOf(p).room == dr.A, $"{h.Id}: {d.Rooms[dr.A].Name} side of the {dr.Name} door, at {p.Pos}"); Is(Walk(w, p, to.X, to.Z, 4), $"{h.Id}: through the {dr.Name} door, stuck at {p.Pos}"); Is(w.RoomOf(p).room == dr.B, $"{h.Id}: into {d.Rooms[dr.B].Name}, at {p.Pos}");
        }
        for (int k = 0; k < d.Doors.Count; k++) s.DoorOpen[k] = false; Run(w, 2); var lk = d.Rooms[d.Airlock].Box; p.Pos = new(lk.Center.X, 0.05, lk.Center.Z); p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; Run(w, 0.3); Use(w, p, "lockpanel", s.Id); Run(w, 8); Is(s.P(d.Airlock) < 0.01, $"{h.Id}: pumped out, {s.P(d.Airlock):0.00}"); Is(s.P(d.Bridge) > 0.95, h.Id + ": cockpit untouched");
        Use(w, p, "lockpanel", s.Id); Run(w, 8); Is(s.P(d.Airlock) > 0.95, $"{h.Id}: filled, {s.P(d.Airlock):0.00}");
        p.Pos = d.Stand; Run(w, 0.3); Use(w, p, "seat", s.Id); Run(w, 0.5); Is(p.Seated, h.Id + ": seated");
        Do("dock st4"); Run(w, 20); Is(s.Dock == DockState.Docked && s.Tube >= 1, $"{h.Id}: docked with the tube out, {s.Dock} {s.Tube:0.00}"); p.Seated = false; p.Frame = s.Id; p.Walking = true; p.Pos = new(lk.Center.X, 0.05, lk.Center.Z); Run(w, 0.5); s.DoorOpen[d.LockOut] = true; Run(w, 1);
        Is(Walk(w, p, d.PortX - 0.15, 0.1, 6), $"{h.Id}: to the outer door, stuck at {p.Pos} in {p.Frame}"); for (int i = 0; i < 60 && p.Frame == s.Id; i++) { w.Submit("p1", new CInput(new() { Z = -1 })); w.Tick(); } var tube = w.BayOf(s).Out(new D3(d.PortX + 1.5, 0, 0.1)); Is(p.Frame != s.Id && Walk(w, p, tube.X, tube.Z, 6), $"{h.Id}: out into the tube, stuck at {p.Pos} in {p.Frame}"); Is(w.InStation(p) && w.Breathable(p, out _, out _), $"{h.Id}: in the tube, breathing, at {p.Pos}");
    }
});
T("a captain clear of debt buys a Merlin, the Kestrel goes below, and the berth desk swaps them back", () =>
{
    var (w, p, s, _) = Docked(); var st = s.DockedAt; void Trade(string what, string id = "") { w.Submit(p.Id, new CTrade(what, id)); w.Tick(); } p.Frame = st; p.Walking = true; p.Pos = w.DefOf(w.Site(st)!).Clinic; Run(w, 0.5); Is(w.StationOf(p) == st, "standing in the station");
    p.Credits = 30000; p.Loan.Debt = 1000; Trade("buyship", "merlin"); Is(w.Fleet(p).Count() == 1 && p.Credits == 30000, $"refused while in debt: {w.Fleet(p).Count()} {p.Credits} {p.Loan.Debt} at {w.StationOf(p)}"); p.Loan.Debt = 0; Trade("buyship", "kestrel"); Is(w.Fleet(p).Count() == 1, "the Kestrel is not sold new");
    Trade("buyship", "merlin"); var m = w.Mine(p)!; Is(w.Fleet(p).Count() == 2 && m.Model == "merlin" && p.Credits == 30000 - HullDef.Merlin.Price && m.DockedAt == st, $"bought: {m.Model} {p.Credits}"); Run(w, 30);
    Is(s.Dock == DockState.Stored && s.DockedAt == st, $"the Kestrel went below: {s.Dock}"); Is(m.Dock == DockState.Docked && w.ShipAt(p) == m, $"the Merlin is up: {m.Dock}"); Is(m.HoldMax == HullDef.Merlin.Hold && m.Rooms.Length == 6, "a Merlin's hold and rooms");
    w = World.Load(w.Save()); p = w.Players[0]; Is(w.Mine(p)!.Model == "merlin" && w.Fleet(p).Count() == 2, "survives a save"); s = w.Fleet(p).First(x => x.Model == "kestrel"); m = w.Mine(p)!;
    Trade("fly", s.Id); Run(w, 40); Is(w.Mine(p) == s && s.Dock == DockState.Docked && m.Dock == DockState.Stored, $"swapped back: kestrel {s.Dock}, merlin {m.Dock}");
});
T("opening a pressurised airlock throws you out; an empty one does not", () =>
{
    (World w, Player p, Ship s) Set(Action<Player, Ship> f) { var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; p.Walking = true; p.Up = D3.Up; p.Pos = new(1.7, 0.05, 0.1); p.Vel = D3.Zero; f(p, s); Run(w, 0.3); s.ForcedDoor = 4; s.ForcedT = 4; s.DoorOpen[4] = true; return (w, p, s); }
    var (w, p, s) = Set((p, s) => { }); double air = s.Rooms.Sum(r => r.Gas); Run(w, 2.5); double v1 = p.Vel.Length; Is(p.Pos.X > 5 && !p.Walking && w.RoomOf(p).room < 0, $"still aboard at {p.Pos}"); Is(v1 is > 2 and < 12, $"airlock alone: {v1:0.0} m/s"); Is(!p.Dead && p.Torso > 60, "hurt " + p.Torso);
    (w, p, s) = Set((p, s) => { s.DoorOpen[3] = true; p.Pos = new(0, 0.05, 0.1); }); Run(w, 0.5); Is(!s.DoorOpen[3] && p.Pos.X < 1, "the interlock shuts the inner door and saves the corridor " + p.Pos); (w, p, s) = Set((p, s) => { s.Computers[1].Cpu.Paused = true; s.DoorOpen[3] = true; p.Pos = new(0, 0.05, 0.1); }); Run(w, 4); double v2 = p.Vel.Length; Is(p.Pos.X > 5, $"corridor, with the inner door open: {p.Pos} {v2:0.0} m/s"); Console.WriteLine($"        thrown out at {v1:0.0} m/s from the airlock, {v2:0.0} m/s from the corridor");
    (w, p, s) = Set((p, s) => { s.Rooms[4].Gas = 0; s.LockVented = true; }); Run(w, 2.5); Is(p.Pos.X < 2.4, "pulled out of an empty airlock " + p.Pos); (w, p, s) = Set((p, s) => p.Boots = true); Run(w, 2.5); Is(p.Pos.X < 2.8 && p.Walking, "boots let go " + p.Pos);
    (w, p, s) = Set((p, s) => { s.Computers[1].Cpu.Paused = true; s.DoorOpen[3] = true; p.Pos = new(0, 0.05, -3); }); Run(w, 0.5); Is(p.Wind.Length < 7, "a room away from the corridor is calmer: " + p.Wind.Length); w = New(); Quiet(w); s = w.Ships[0]; p = w.Players[0]; w.SetAutopilot(s, 2); for (int i = 0; i < 60 * 300 && s.Dock != DockState.Docked; i++) w.Tick(); p.Walking = true; p.Frame = "home/st0"; var berth = w.BayOf(s); p.Pos = berth.Out(new D3(1.7, 0.05, 0.1)); s.DoorOpen[4] = true; Run(w, 1); Is((berth.In(p.Pos) - new D3(1.7, 0, 0.1)).Length < 0.5, "pulled out at a dock");
});
Contract Haul(World w, string good = "steel", int n = 20) { var c = new Contract { Id = "home/test", Kind = "haul", Good = good, Qty = n, From = "home/st0", To = "home/st1", Client = "Ansel Freight", Pay = 2000, Title = "Haul test", Expires = w.Now + 90000 }; w.Econ.St("home/st0").Board.Add(c); return c; }
(World w, Player p, Ship s, Contract c) Docked() { var w = World.Create(7, "T", false, true); var p = w.Players[0]; foreach (var l in new[] { "fix", "fill", "dock st0" }) { w.Submit("p1", new CCheat(l)); w.Tick(); } var s = w.Ships[0]; s.Cargo.Clear(); p.Credits = 5000; var c = Haul(w); w.Submit("p1", new CTrade("accept", c.Id)); Run(w, 0.3); return (w, p, s, c); }
T("haulage: loaded, sealed, stacked in the hold, delivered and paid", () =>
{
    var (w, p, s, c) = Docked(); Is(w.Players[0].Jobs.Count == 1 && s.Cargo["steel"] == 20 && s.Target == "home/st1", "accepted, course " + s.Target); Is(s.Crates.Count == 9 && s.Crates.All(k => k.To == "home/st1" && s.Def.Stow!.Value.Grow(0.05).Has(k.Box.Min) && s.Def.Stow.Value.Grow(0.05).Has(k.Box.Max)), "crates " + s.Crates.Count);
    w.Submit("p1", new CTrade("sell", "steel", 20)); Run(w, 0.1); Is(s.Cargo["steel"] == 20 && p.Credits == 5000, "sold the client's cargo"); s.Cargo["steel"] = 23; w.Submit("p1", new CTrade("sell", "steel", 99)); Run(w, 0.1); Is(s.Cargo["steel"] == 20 && p.Credits > 5000, "own steel sells"); Is(w.Objective(p).Contains("Deliver 20x Steel plate"), w.Objective(p)); int cr = p.Credits;
    w.Submit("p1", new CCheat("dock st1")); Run(w, 0.2); Is(w.Events.Any(e => e.Text.Contains("due here")), "arrival notice"); Is(w.Objective(p).StartsWith("Hand in 20x"), w.Objective(p)); w.Submit("p1", new CTrade("deliver", c.Id)); Run(w, 0.3); Is(p.Credits == cr + 2000 && s.Crates.Count == 0 && w.Players[0].Jobs.Count == 0, "paid");
});
T("haulage: giving up, at the start and on the way", () =>
{
    var (w, p, s, c) = Docked(); Is(w.QuitCost(p, c) == (200, true), "fee " + w.QuitCost(p, c)); w.Submit("p1", new CTrade("quit", c.Id)); Run(w, 0.3); Is(p.Credits == 4800 && !s.Cargo.ContainsKey("steel") && w.Players[0].Jobs.Count == 0, "returned");
    (w, p, s, c) = Docked(); w.Submit("p1", new CCheat("dock st1")); Run(w, 0.2); int price = Items.Get("steel").Price * 30; w.Submit("p1", new CTrade("quit", c.Id)); Run(w, 0.3); Is(p.Credits == 5000 - price && s.Cargo["steel"] == 20 && w.Spare(p, s, "steel", true) == 20, $"bought the cargo, {p.Credits}");
});
T("haulage: rush jobs time from pickup, warn, and lapse", () =>
{
    var (w, p, s, _) = Docked(); w.Players[0].Jobs.Clear(); var c = Haul(w, "wire", 5); c.Limit = 1200; w.Submit("p1", new CTrade("accept", c.Id)); Run(w, 0.2); Is(Math.Abs(c.Expires - w.Now - 1200) < 2, "clock"); w = World.Load(w.Save()); p = w.Players[0]; c = w.Players[0].Jobs[0]; Is(c.Limit == 1200 && w.Ships[0].Crates.Count > 0, "saved"); c.Expires = w.Now + 400; Run(w, 61); Is(c.Warned, "warned"); c.Expires = w.Now + 1; int cr = p.Credits; Run(w, 62); Is(w.Players[0].Jobs.Count == 0 && p.Credits < cr, "lapsed");
});
T("a full hold leaves the room usable and its leaks in reach", () =>
{
    var (w, p, s, _) = Docked(); s.Cargo["ferrite"] = 40; Run(w, 0.3); Is(s.Crates.Count == 18, "crates " + s.Crates.Count); var r = new Rng(4); for (int i = 0; i < 40; i++) { var q = s.Def.Repairable(7, new(r.Int(-240, 240) / 100.0, 1.2, r.Int(720, 1200) / 100.0), true); Is(s.Def.CanReach(7, q) && !s.Crates.Any(k => k.Box.Grow(0.1).Has(q)), "behind the cargo: " + q); }
    w.Submit("p1", new CCheat("goto st0")); Run(w, 0.5); p.Walking = true; p.Vel = D3.Zero; p.Pos = new(0, 0.05, 8.5); Walk(w, p, 0, 11.3, 3); Is(p.Pos.Z < 10.45, "walked through the crates " + p.Pos); Is(w.Look(p)?.Name.Contains("Steel plate for Helemeth Smelter") == true || w.Look(p)?.Key.StartsWith("crate") == true, "look " + w.Look(p)); p.Pos = new(0, 0.05, 11.3); Is(Walk(w, p, 0, 9), "trapped inside the cargo " + p.Pos);
});
T("the autopilot reaches every station in good time", () =>
{
    var w = World.Create(3, "T", false, true); var p = w.Players[0]; void Do(string l) { w.Submit("p1", new CCheat(l)); w.Tick(); } Do("god"); Do("fix"); var s = w.Ships[0]; var ids = w.Econ.Stations.Select(x => x.Id).Where(x => w.Site(x)!.Type != "City").ToList(); double worst = 0;   /* a city port is down through air no Kestrel flies in */
    foreach (var a in ids) foreach (var b in ids) if (a != b) { Do("dock " + a); Do("fill"); Run(w, 0.5); s.Target = b; double t0 = w.Now; w.Launch(s); Run(w, 14 + World.BayVent + 1); w.SetAutopilot(s, 1); for (int i = 0; i < 60 * 900 && s.Dock != DockState.Docked; i++) { if (s.Autopilot != 2 && s.Super == Sc.Off && (w.TargetPos(s) - s.Pos).Length < World.DockRange) w.SetAutopilot(s, 2); w.Tick(); } Is(s.DockedAt == b, $"{a} to {b} after {w.Now - t0:0} s: {s.ApNote}"); worst = Math.Max(worst, w.Now - t0); } Console.WriteLine($"        slowest trip {worst:0} s");
});
T("sealed cities: the air under the galleries is kept, their glass is solid, and the locks at the crossings let people through; a gallery's back is glass where no building fronts it; a park's links lead into its dome, whose glass is solid", () =>
{
    var w = World.Create(1, "T", false, true); var p = w.Players[0]; var c = w.Sys.Cities[0]; var t = c.Land; Is(c.Sealed, "seed 1's capital is sealed");
    D3 L(double a, double b) { var g = w.Spot(p.Frame)!; var n = c.Dir(a, b); return g.Rot.Inv() * (n * (t.R + t.Height(n) + 0.1) - g.Origin); }
    void Put(double a, double b) { p.Seated = p.AtTerminal = false; p.SuitOn = true; p.Frame = c.Frame(a, b); p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = L(a, b); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); }
    var (bi, bj) = Enumerable.Range(1, 12).SelectMany(i => Enumerable.Range(-12, 10).Select(j => ((long)i, (long)j))).First(q => t.Furnished(c, q.Item1, q.Item2) && !t.Park(c, q.Item1, q.Item2) && Terrain.Sides(c, q.Item1, q.Item2).Count() == 4 && t.Block(c, q.Item1, q.Item2).Length > 0
        && c.Frame(Terrain.BlockAt(q.Item1, q.Item2).x0 + 20, Terrain.BlockAt(q.Item1, q.Item2).z0 - 4) == c.Frame(Terrain.BlockAt(q.Item1, q.Item2).x1 - Terrain.LockAt, Terrain.BlockAt(q.Item1, q.Item2).z0 + 2.5));
    var (x0, x1, z0, _) = Terrain.BlockAt(bi, bj); double xm = x0 + 20;
    Put(xm, z0 + 2.5); Run(w, 0.5); Is(w.SealedAir(p) && w.Breathable(p, out var pr, out _) && pr > 0.9, "the air under the gallery is kept");
    Put(xm, z0 - 4); Run(w, 0.5); Is(!w.SealedAir(p) && !w.Breathable(p, out _, out _), "the road is out in the foul air");
    var to = L(xm, z0 + 2.5); Walk(w, p, to.X, to.Z, 6); Is(!w.SealedAir(p), $"walked through the glass: {(p.Pos - to).Length:0.0} m from the pavement");
    Put(x1 - Terrain.LockAt, z0 - 4); Run(w, 0.3); to = L(x1 - Terrain.LockAt, z0 + 2.5); Is(Walk(w, p, to.X, to.Z, 8) && w.SealedAir(p), $"not in through the lock: {(p.Pos - to).Length:0.0} m short");
    {   // where no building fronts the gallery its back is glass: a yard is out in the foul air, and not walked into
        var (yi, yj, ya, yb) = Enumerable.Range(1, 20).SelectMany(i => Enumerable.Range(-20, 30).Select(j => ((long)i, (long)j))).Where(q => t.Dome(c, q.Item1, q.Item2) == null)
            .SelectMany(q => t.Backs(c, q.Item1, q.Item2).Where(b => b.k == 0 && b.b - b.a > 8).Select(b => (q.Item1, q.Item2, b.a, b.b))).First(); var (yx0, _, yz0, _) = Terrain.BlockAt(yi, yj); double ym = yx0 + (ya + yb) / 2;
        Put(ym, yz0 + 2.5); Run(w, 0.3); Is(w.SealedAir(p), "in the gallery before a yard"); to = L(ym, yz0 + Terrain.Pavement + 4); Is(!Walk(w, p, to.X, to.Z, 6) && w.SealedAir(p), $"walked out through the gallery's back into a yard: {(p.Pos - to).Length:0.0} m from it");
    }
    {   // a park: from the gallery through the link into the dome, all in kept air; from the park's open ground, not through the dome's glass
        var (pi, pj) = Enumerable.Range(-30, 60).SelectMany(i => Enumerable.Range(-30, 60).Select(j => ((long)i, (long)j))).First(q => t.Dome(c, q.Item1, q.Item2) != null && Terrain.Sides(c, q.Item1, q.Item2).Count() == 4);
        var (cx, cz, r) = t.Dome(c, pi, pj)!.Value; var (_, _, pz0, _) = Terrain.BlockAt(pi, pj);
        Put(cx, pz0 + 2.5); Run(w, 0.3); bool kept = w.SealedAir(p); var start = p.Frame;
        foreach (var dz in new[] { Terrain.Pavement + 0.6, cz - r - pz0 + 0.8, cz - r - pz0 + 4 }) { to = L(cx, pz0 + dz); if (p.Frame != start || !Walk(w, p, to.X, to.Z, 8)) { kept = false; break; } kept &= w.SealedAir(p); }
        Is(kept, $"not through the link into the dome, kept air all the way: {p.Frame} {(p.Pos - to).Length:0.0} m short");
        double a = Math.PI / 4, ox = cx + Math.Cos(a) * (r + 3), oz = cz + Math.Sin(a) * (r + 3); Put(ox, oz); Run(w, 0.3); Is(!w.SealedAir(p), "the park's ground outside the dome is in the foul air");
        to = L(cx + Math.Cos(a) * (r - 3), cz + Math.Sin(a) * (r - 3)); Is(!Walk(w, p, to.X, to.Z, 6) && !w.SealedAir(p), $"walked in through the dome's glass: {(p.Pos - to).Length:0.0} m from inside");
    }
});
T("supercruise does not drop out for the place it left once clear of it, when the bubble's change of pace swings that place back past; still does when flown straight back into it", () =>
{
    var w = World.Create(11, "T", false, true); void Do(string l) { w.Submit("p1", new CCheat(l)); w.Tick(); } Do("god"); Do("fix"); var s = w.Ships[0]; Do("dock " + w.Econ.Stations[0].Id); Do("fill"); Run(w, 0.5); w.Launch(s); for (int i = 0; i < 60 * 120 && s.Dock != DockState.Free; i++) w.Tick(); Run(w, 2);
    var st = w.Sys.Sites.First(x => x.Id.EndsWith("st3")); var away = new D3(0.3, 0.8, -0.5).Norm(); var target = w.Sys.Sites.First(x => x.Type == "Outpost").Id;
    void Cruising(double at, D3 face, bool clear) { var (c, v) = w.SiteNow[st.Id]; s.Pos = c + away * at; s.Vel = s.RefVel = v; s.Rot = Quat.Look(face, D3.Up); s.Super = Sc.On; s.ScSpeed = 3000; s.ScFrom = st.Id; s.ScClear = clear; s.Target = target; s.Autopilot = 0; s.Throttle = 0; }
    Cruising(16000, away, false); w.Tick(); Is(s.Super == Sc.On && s.ScClear, "past the place it left, still in supercruise and clear of it");
    Cruising(4000, away, true); w.Tick(); Is(s.Super == Sc.On, $"dropped out for {st.Name}, swung back past behind her after the bubble changed pace");
    Cruising(4000, -away, false); w.Tick(); Is(s.Super == Sc.Off, $"flown straight back into {st.Name} without ever clearing it, and not dropped out");
});
T("the autopilot never loops in and out of supercruise, between any two places", () =>
{
    var w = World.Create(3, "T", false, true); void Do(string l) { w.Submit("p1", new CCheat(l)); w.Tick(); } Do("god"); Do("fix"); var s = w.Ships[0]; Do("dock " + w.Econ.Stations[0].Id); Do("fill"); Run(w, 0.5); w.Launch(s); for (int i = 0; i < 60 * 120 && s.Dock != DockState.Free; i++) w.Tick(); Is(s.Dock == DockState.Free, "never launched: " + s.Dock); Run(w, 5); var sites = w.Sys.Sites.Where(x => x.Type != "City").Select(x => x.Id).ToList(); int most = 0; string worst = ""; var r = new Random(5);
    foreach (var a in sites) foreach (var b in sites) if (a != b)
    {
        s.Fuel = 100; s.Hull = 100; var (c, v) = w.SiteNow[a]; var dir = new D3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Norm(); s.Pos = c + dir * 2500; s.Vel = s.RefVel = v; s.Rot = Quat.Look(new D3(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5), D3.Up); s.Super = Sc.Off; s.Target = b; w.SetAutopilot(s, 1);
        int engaged = 0; var was = s.Super; double t0 = w.Now; for (int i = 0; i < 60 * 900 && s.Autopilot == 1; i++) { w.Tick(); if (s.Super == Sc.On && was != Sc.On) engaged++; was = s.Super; }
        Is(s.Autopilot == 3, $"{a} to {b}: not there after {w.Now - t0:0} s, {engaged} engagements, {s.ApNote}, {(w.TargetPos(s) - s.Pos).Length:0} m out"); Is(engaged <= 2, $"{a} to {b}: supercruise engaged {engaged} times");
        if (engaged > most) { most = engaged; worst = $"{a} to {b}"; }
    }
    Console.WriteLine($"        {sites.Count * (sites.Count - 1)} trips, at most {most} supercruise engagements ({worst})");
});
T("the autopilot to a crash site on a moon goes into supercruise once and comes down over it", () =>
{
    var w = World.Create(3, "T", false, true); void Do(string l) { w.Submit("p1", new CCheat(l)); w.Tick(); } Do("god"); Do("fix"); var s = w.Ships[0]; Do("dock " + w.Econ.Stations[0].Id); Do("fill"); Run(w, 0.5); w.Launch(s); for (int i = 0; i < 60 * 120 && s.Dock != DockState.Free; i++) w.Tick(); Run(w, 5);
    var moons = w.Sys.Bodies.Where(b => b.Parent > 0 && b.Landable).ToList(); Is(moons.Count > 0, "no landable moon"); int trips = 0;
    foreach (var m in moons.Take(2))
    {
        var rot = w.BodyRot(m.Id, w.BodyAt); Place? pl = null; foreach (var d in new[] { D3.Up, D3.Right, D3.Forward, -D3.Up, -D3.Right, -D3.Forward }) { pl = w.PlacesNear(m.Id, d, m.R * 1.5).FirstOrDefault(x => x.Kind == "crash"); if (pl != null) break; } if (pl == null) continue; trips++;
        s.Fuel = 100; s.Hull = 100; var (c, v) = w.SiteNow[w.Econ.Stations[0].Id]; s.Pos = c + new D3(0, 2500, 0); s.Vel = s.RefVel = v; s.Super = Sc.Off; s.Target = pl.Id; w.SetAutopilot(s, 1);
        int engaged = 0; var was = s.Super; string note = ""; var log = new List<string>(); double t0 = w.Now;
        for (int i = 0; i < 60 * 1800 && s.Autopilot == 1; i++) { w.Tick(); if (s.Super == Sc.On && was != Sc.On) engaged++; was = s.Super; if (s.ApNote != note) { note = s.ApNote; if (log.Count < 30) log.Add($"{w.Now - t0:0}s {note} {(w.TargetPos(s) - s.Pos).Length / 1000:0} km"); } }
        Console.WriteLine($"        {pl.Name}: {engaged} engagement, {w.Now - t0:0} s, held {(w.TargetPos(s) - s.Pos).Length:0} m from it"); Is(engaged <= 1 && s.Autopilot == 3 && (w.TargetPos(s) - s.Pos).Length < 3000, $"to {pl.Name} on {m.Name}: supercruise engaged {engaged} times, autopilot {s.Autopilot}, {(w.TargetPos(s) - s.Pos).Length:0} m out, site {(w.Site(pl.Id) == null ? "none" : "found")}:\n            " + string.Join("\n            ", log));
    }
    Is(trips > 0, "no crash site on a moon");
});
T("supercruise does not cut out beside the station it started from", () =>
{
    foreach (var ang in new[] { 0.0, 60, 90, 120, 180 }) foreach (var mine in new[] { true, false })
    {
        var w = World.Create(7, "T", false, true); w.Submit("p1", new CCheat("god")); w.Submit("p1", new CCheat("fix")); w.Tick(); var s = w.Ships[0]; var (pos, vel) = w.SiteNow["home/st0"]; var up = (pos - w.BodyNow[Enumerable.Range(0, w.Sys.Bodies.Count).MinBy(i => (w.BodyNow[i] - pos).Length)]).Norm();
        s.Target = mine ? "home/st0" : ""; s.Pos = pos + up * 5300; s.Vel = vel; s.Rot = Quat.Look(Quat.Axis(up.Perp(), ang * Math.PI / 180) * up, up.Perp()); s.Assist = true; s.Throttle = 0; Run(w, 0.2); w.ToggleSuper(s);
        if (ang == 180) { Is(s.Super == Sc.Off, "engaged at the station"); continue; } Is(s.Super == Sc.Charging, $"{ang}: refused"); s.Throttle = 1; Run(w, 12); Is(s.Super == Sc.On, $"{ang} {mine}: dropped, {string.Join(" / ", s.Log.TakeLast(2))}");
    }
});
T("docking needs to be within range", () =>
{
    var w = World.Create(7, "T", false, true); w.Submit("p1", new CCheat("fix")); w.Tick(); var s = w.Ships[0]; s.Target = "home/st1"; w.SetAutopilot(s, 2); Is(s.Autopilot == 2 && !s.Cleared, "the docking autopilot should fly in from afar, uncleared"); w.RequestDock(s); Is(!s.Cleared, "cleared from afar"); s.Target = "home/st0"; s.Pos = w.SiteNow["home/st0"].pos + D3.Up * 14000; s.Vel = w.SiteNow["home/st0"].vel; w.SetAutopilot(s, 2); Is(s.Autopilot == 2 && s.Cleared, "refused within range");
});
T("the docking autopilot flies in from outside clearance range and docks", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var (c, v) = w.SiteNow["home/st0"]; s.Pos = c + new D3(1, 0.2, 0.4).Norm() * 40000; s.Vel = v; s.Target = "home/st0"; w.SetAutopilot(s, 2); Is(s.Autopilot == 2, "refused from 40 km");
    double t = 0; while (s.Dock != DockState.Docked && t < 400) { Run(w, 1); t++; } Is(s.Dock == DockState.Docked, $"not docked after {t} s: {s.ApNote}, {(s.Pos - w.SiteNow["home/st0"].pos).Length:0} m"); Console.WriteLine($"        docked from 40 km in {t} s");
});
T("leaving a derelict, the autopilot goes round it rather than back through it", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var wk = w.Sys.Sites.First(x => x.Def == "wreck"); var dest = w.Sys.Sites.Where(x => x.Def == "station").MaxBy(x => (w.SiteNow[x.Id].pos - w.SiteNow[wk.Id].pos).Length)!;
    var to = (w.SiteNow[dest.Id].pos - w.SiteNow[wk.Id].pos).Norm(); s.Pos = w.SiteNow[wk.Id].pos - to * 1500; s.Vel = w.SiteNow[wk.Id].vel; s.Rot = Quat.Look(-to, D3.Up); s.Target = dest.Id; w.SetAutopilot(s, 1);
    double near = 1e9, t = 0; bool cruised = false; while (t < 200 && !(cruised && (s.Pos - w.SiteNow[wk.Id].pos).Length > 30000)) { Run(w, 0.25); t += 0.25; if (s.Super == Sc.On) cruised = true; if (cruised) near = Math.Min(near, (s.Pos - w.SiteNow[wk.Id].pos).Length); Is(!(cruised && s.Super == Sc.Off && s.Autopilot == 1 && (s.Pos - w.SiteNow[wk.Id].pos).Length < 30000), $"dropped out by the wreck at {(s.Pos - w.SiteNow[wk.Id].pos).Length:0} m"); }
    Is(cruised, $"never reached supercruise: {s.ApNote}"); Is(near > 4500, $"passed {near:0} m from the wreck"); Console.WriteLine($"        in supercruise after {t:0} s, passing the wreck at {near:0} m");
});
T("the airlock has no weight once it is pumped down", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.Walking = true; p.Up = D3.Up; p.Pos = new(1.7, 0.05, 0.1); p.Vel = D3.Zero; Run(w, 0.5); Is(p.Walking && s.Heavy(4), "standing in a full airlock");
    s.Rooms[4].Gas = 0; s.Rooms[4].Valve = 0; Run(w, 1); Is(!p.Walking && !s.Heavy(4), "still weighed down in an empty airlock"); p.Boots = true; Run(w, 1.5); Is(p.Walking, "boots took hold");
});
T("the suit hangs back up in the locker", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.Bag.Clear(); p.Grid.S.Clear(); p.Walking = true; p.Up = D3.Up; p.Pos = new(1.4, 0.05, 0.5); FaceTo(w, p, s.Def.Fix("locker").Box.Center);
    void Press() { w.Submit("p1", new CInput(new() { Use = true })); Run(w, 1.2); w.Submit("p1", new CInput(default)); Run(w, 0.2); }
    Press(); Is(p.SuitOn && !p.Has("drill") && s.LockerEmpty, "took the suit, and only the suit"); Press(); Is(!p.SuitOn && !p.Has("suit") && !s.LockerEmpty, $"hung up: on {p.SuitOn}, carried {p.Bag.GetValueOrDefault("suit")}");
    Press(); Is(p.SuitOn, "took it again"); w.ToggleSuit(p); Is(p.Has("suit"), "off into the pack"); Press(); Is(!p.Has("suit") && !s.LockerEmpty, "hung up from the pack");
});
T("salvage contracts ask for parts their station does not sell", () =>
{
    var w = New(); int n = 0; for (int k = 0; k < 400; k++) { w.Econ.Tick(w.Sys, w.Now += 3600); foreach (var st in w.Sys.Sites.Where(x => x.Def == "station")) foreach (var c in w.Econ.St(st.Id).Board.Where(c => c.Title.StartsWith("Salvage a"))) { n++; Is(!w.Econ.St(st.Id).Target.ContainsKey(c.Good) || w.Econ.St(st.Id).Ask(c.Good) > c.Pay, $"{st.Name} sells the {c.Good} it wants salvaged, at {w.Econ.St(st.Id).Ask(c.Good)} for {c.Pay}"); } }
    Is(n > 0, "no salvage contracts seen");
});
T("a finished supply job stops tracking its good", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; w.SetAutopilot(s, 2); for (int i = 0; i < 60 * 300 && s.Dock != DockState.Docked; i++) w.Tick(); var st = s.DockedAt; var c = new Contract { Id = "x1", Kind = "supply", Good = "pump", Qty = 1, To = st, From = st, Pay = 900, Title = "Salvage a coolant pump" };
    w.Econ.St(st).Board.Add(c); w.Submit("p1", new CTrade("accept", "x1")); w.Tick(); Is(p.Tracked.Contains("pump"), "tracked on taking it"); p.Give("pump"); w.Submit("p1", new CTrade("deliver", "x1")); w.Tick(); Is(!p.Jobs.Contains(c) && !p.Tracked.Contains("pump"), $"still tracked: jobs {p.Jobs.Count}, tracked {string.Join(",", p.Tracked)}");
});
T("at the Warren a tube runs out to the airlock; the bay stays in vacuum", () =>
{
    var w = World.Create(3, "T", false, true); void Do(string l) { w.Submit("p1", new CCheat(l)); w.Tick(); } Do("fix"); var s = w.Ships[0]; var p = w.Players[0]; var wa = w.Sys.Sites.First(x => x.Def == "station" && w.DefOf(x).Tubes); var def = w.DefOf(wa);
    Do("dock " + wa.Id); Do("fill"); Run(w, 0.5); int bay = s.Bay; var b = def.Berths[bay]; int door = def.Doors.FindIndex(d => d.B == b.Room);
    Is(s.Tube == 1 && s.ExtP == 1 && s.Around == 0 && w.BayAir(wa.Id, bay) == 0 && w.TubeAir(wa.Id, bay) == 1 && w.DoorIsOpen(wa.Id, door), $"moored without a tube: {s.Tube} {w.TubeAir(wa.Id, bay)}");
    // breathing in the tube, not beside it
    p.Frame = wa.Id; p.Walking = true; p.Up = D3.Up; p.SuitOn = false; p.Pos = b.Place(new D3(12, 0.05, 0)); Run(w, 0.2); Is(p.Env > 0.95, "no air in the tube: " + p.Env);
    p.Pos = b.Place(new D3(12, 0.05, 6)); Run(w, 0.2); Is(p.Env == 0, "air in a tube station's bay: " + p.Env);
    // walking out of the tube is stopped by its wall
    p.Pos = b.Place(new D3(12, 0.05, 0)); Run(w, 0.2); var side = b.Place(new D3(12, 0, 4)); Walk(w, p, side.X, side.Z, 3); Is(b.Place(StructureDef.TubeIn).Has(p.Pos), "walked through the tube wall to " + b.In(p.Pos));
    // leaving: held while somebody unsuited is in it, then emptied, drawn in, and up
    w.Launch(s); Run(w, 5); Is(s.Venting && s.BayP == 1 && s.Held, $"emptied the tube round somebody: {s.BayP:0.00}");
    p.Pos = b.Place(new D3(20, 0.05, 0)); for (int i = 0; i < 60 * 30 && s.Dock == DockState.Docked; i++) w.Tick(); Is(s.Dock == DockState.Raising && s.Tube == 0 && !w.DoorIsOpen(wa.Id, door), $"did not leave cleanly: {s.Dock} tube {s.Tube:0.00}");
    // coming back: the tube reaches out, seals, fills, and only then is it docked
    for (int i = 0; i < 60 * 30 && s.Dock != DockState.Free; i++) w.Tick(); w.Submit("p1", new CCheat("god")); w.Tick(); s.Target = wa.Id; w.SetAutopilot(s, 2); for (int i = 0; i < 60 * 300 && s.Dock != DockState.Docked; i++) w.Tick(); Is(s.Dock == DockState.Docked && s.Tube < 0.1 && !w.DoorIsOpen(wa.Id, def.Doors.FindIndex(d => d.B == def.Berths[s.Bay].Room)), $"back: {s.Dock} tube {s.Tube:0.00}");
    for (int i = 0; i < 60 * 20 && s.BayP < 1; i++) w.Tick(); Is(s.Tube == 1 && s.BayP == 1 && s.Log.Any(l => l.Contains("tube sealed")), $"tube never filled: {s.Tube:0.00} {s.BayP:0.00}"); Is(w.BayAir(wa.Id, s.Bay) == 0, "bay filled");
});
T("a bay is pumped down before its lift moves and up again after, with its door shut meanwhile", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; w.SetAutopilot(s, 2); for (int i = 0; i < 60 * 300 && s.Dock != DockState.Lowering; i++) w.Tick(); Is(s.Dock == DockState.Lowering && s.BayP == 0, $"lowered into a full bay: {s.Dock} {s.BayP:0.00}");
    var st = s.DockedAt; int bay = s.Bay; var def = w.DefOf(w.Site(st)!); int door = def.Doors.FindIndex(d => d.Name == def.Berths[bay].Name); Is(w.BayAir(st, bay) == 0 && !w.DoorIsOpen(st, door), "bay door open onto vacuum");
    for (int i = 0; i < 60 * 30 && s.Dock != DockState.Docked; i++) w.Tick(); Is(s.Dock == DockState.Docked && s.BayP < 0.2 && s.ExtP < 0.2, $"docked into air at once: {s.BayP:0.00}");
    for (int i = 0; i < 60 * 30 && s.BayP < 1; i++) w.Tick(); Is(s.BayP == 1 && w.DoorIsOpen(st, door), "never pressurised, or the door stayed shut"); Is(s.Log.Any(l => l.Contains("Docked at")), "arrival not announced after the pumps");
    // someone on the floor without a suit holds the vent; with one, it goes ahead
    p.Frame = st; p.Walking = true; p.Up = D3.Up; p.SuitOn = false; p.Pos = def.Berths[bay].Place(new D3(10, 0.05, 10)); w.Launch(s); Run(w, 10); Is(s.Venting && s.BayP == 1 && s.Dock == DockState.Docked, $"vented over somebody: {s.BayP:0.00} {s.Dock}");
    p.SuitOn = true; p.SuitO2 = p.SuitBattery = p.SuitHull = 100; Run(w, World.BayVent + 1); Is(s.Dock == DockState.Raising && p.Env < 0.2 && !p.Dead, $"suited: {s.Dock}, air {p.Env:0.00}");
    Run(w, 20); Is(s.Dock == DockState.Free && w.BayAir(st, bay) == 1, $"bay not back to air: {s.Dock} {w.BayAir(st, bay)}");
});
T("a closing door pushes people out instead of trapping them", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; for (int i = 0; i < s.Def.Doors.Count; i++) foreach (var off in new[] { -0.1, 0.1 }) foreach (var walk in new[] { true, false })
    {
        for (int k = 0; k < s.DoorOpen.Length; k++) s.DoorOpen[k] = false; foreach (var r in s.Rooms) r.Gas = 0; var b = s.Def.Doors[i].Box; int ax = b.Size.X < b.Size.Z ? 0 : 2; p.Frame = s.Id; p.Walking = walk; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = new D3(b.Center.X, walk ? b.Min.Y + 0.02 : b.Center.Y, b.Center.Z).With(ax, b.Center[ax] + off); Run(w, 1);
        double gap = Math.Abs(p.Pos[ax] - b.Center[ax]) - b.Size[ax] / 2; Is(gap > 0.25, $"door {i} {off} {(walk ? "walking" : "floating")}: gap {gap:0.00} at {p.Pos}"); Is(Math.Sign(p.Pos[ax] - b.Center[ax]) == Math.Sign(off), $"door {i}: wrong side");
    }
});
T("a contract can be given up and its course set away from a desk", () =>
{
    var (w, p, s, c) = Docked(); w.Submit("p1", new CCheat("goto st0")); Run(w, 0.3); Is(w.StationOf(p) == null, "still docked"); p.Seated = false; s.Target = ""; w.Submit("p1", new CShip("target", 0, c.To)); Run(w, 0.1); Is(s.Target == c.To, "course"); w.Submit("p1", new CTrade("quit", c.Id)); Run(w, 0.1); Is(w.Players[0].Jobs.Count == 0 && s.Cargo["steel"] == 20 && p.Credits < 5000, "gave up");
});
T("vacuum without a suit kills in about a minute", () => { var w = New(); var p = w.Players[0]; foreach (var r in w.Ships[0].Rooms) { r.Gas = 0; r.Valve = 0; } int s = 0; while (!p.Dead && s < 200) { Run(w, 1); s++; } Is(s is > 50 and < 100, "seconds " + s); Is(p.Cause.Contains("oxygen"), p.Cause); });
T("suit battery matches the design numbers", () => { var w = New(); var p = w.Players[0]; w.Submit("p1", new CInput(default)); p.SuitOn = true; foreach (var r in w.Ships[0].Rooms) { r.Gas = 0; r.Valve = 0; r.Temp = -80; } Run(w, 60); Is(Math.Abs(100 - p.SuitBattery - 100 * 60 / 14400.0) < 0.05, "heat " + p.SuitBattery); });
T("limbs never kill, torso does", () => { var w = New(); var p = w.Players[0]; foreach (var l in new[] { "legl", "legr", "arml", "armr" }) w.Hurt(p, l, 500, "x"); Is(!p.Dead && p.Crawling, "limbs"); w.Hurt(p, "torso", 500, "x"); Is(p.Dead, "torso"); });
T("sleep: eight hours pass, body and ship stand still", () => { var w = New(); Quiet(w); var p = w.Players[0]; var s = w.Ships[0]; double f = p.Food, air = s.Air, t = w.Now; var rel = s.Pos - w.SiteNow["home/st0"].pos; p.Asleep = true; w.Tick(); Is(Math.Abs(w.Now - t - 28800) < 1, "time"); Is(Math.Abs(p.Food - f) < 0.1 && Math.Abs(s.Air - air) < 1, "needs"); Is((s.Pos - w.SiteNow["home/st0"].pos - rel).Length < 1, "station keeping"); });

Console.WriteLine("space");
T("same seed, same system; body positions repeat", () => { var a = StarSystem.Generate(42); var b = StarSystem.Generate(42); Is(a.Bodies.Count == b.Bodies.Count && a.Sites[2].Name == b.Sites[2].Name, "gen"); Is(a.BodyPos(3, 1e7).Equals(b.BodyPos(3, 1e7)), "pos"); });
T("300 seeds generate sane systems", () => { for (ulong i = 0; i < 300; i++) { var s = StarSystem.Generate(i); Is(s.Sites.Count == 13 + s.Cities.Count && s.Sites.Count(x => x.Type == "Outpost") == 2 && s.Sites.Count(x => x.Type == "City") == s.Cities.Count, "sites"); foreach (var b in s.Bodies) Is(b.R > 1e5 && b.Mu > 0 && s.BodyPos(b.Id, 1e6).Finite, b.Name); foreach (var x in s.Sites.Where(x => x.Ground == "")) foreach (var b in s.Bodies) Is((s.SitePos(x, 5e5) - s.BodyPos(b.Id, 5e5)).Length > b.R * 1.2, $"seed {i}: {x.Name} inside {b.Name}"); } });
T("free orbit holds its energy for two hours", () => { var w = New(); Quiet(w); var s = w.Ships[0]; w.Players.Clear(); int b = w.Site("home/st0")!.Body; var B = w.Sys.Bodies[b]; s.Assist = false; s.Throttle = 0; var r0 = new D3(B.R * 5.2, 0, 0); s.Pos = w.BodyNow[b] + r0; s.Vel = w.Sys.BodyVel(b, w.Now) + new D3(0, 0, Math.Sqrt(B.Mu / r0.Length)); Run(w, 1); double E() { var v = s.Vel - w.Sys.BodyVel(b, w.Now); return v.LengthSq / 2 - B.Mu / (s.Pos - w.BodyNow[b]).Length; } var e = E(); Run(w, 7200); Is(Math.Abs(E() / e - 1) < 0.01, $"{e} -> {E()}"); });
T("flight assist caps speed, removing it does not", () => { var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; p.Seated = true; p.Frame = s.Id; p.Pos = new(0, 0, -7.35); s.Rot = Quat.Identity; w.Submit("p1", new CFly(1, 0, 0, 0, 0, 0)); Run(w, 30); Is(Math.Abs((s.Vel - s.RefVel).Length - World.Cap) < 3, "cap " + (s.Vel - s.RefVel).Length); s.Assist = false; Run(w, 10); Is((s.Vel - s.RefVel).Length > 400, "uncapped"); });
T("ramming the station hurts", () => { var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; s.Pos = w.SiteNow["home/st0"].pos + new D3(10, 0, 200); s.Vel = w.SiteNow["home/st0"].vel + new D3(0, 0, -30); s.RefVel = w.SiteNow["home/st0"].vel; s.Assist = false; s.Rot = Quat.Identity; Run(w, 8); Is(s.Hull < 100 && s.Faults.Count > 0, $"hull {s.Hull} faults {s.Faults.Count}"); Is(s.Faults.All(f => f.Cause.Contains("collision")), "cause"); });

T("all damage on the ship can be reached and repaired", () =>
{
    var d = StructureDef.Kestrel; for (int i = 0; i < d.Rooms.Count; i++) { Is(d.Standing(i).Count > 0, "nowhere to stand in " + d.Rooms[i].Name); Is(d.OpenWall(i).Count > 2, $"no open wall in {d.Rooms[i].Name}: {d.OpenWall(i).Count}"); }
    var r = new Rng(5); int n = 0; for (int k = 0; k < 400; k++)
    {
        var w = New(); Quiet(w); var s = w.Ships[0]; var p = w.Players[0]; s.Impact(new(r.Range(-3, 3), r.Range(-1, 3), r.Range(-10, 13)), 1, "test", 0, ref r);
        foreach (var f in s.Faults.ToList())
        {
            n++; bool hit = false; p.Walking = true; p.Up = D3.Up; p.Give(f.Need); foreach (var q in s.Def.Standing(f.Room).OrderBy(q => (q - f.Pos).LengthSq).Take(60)) { p.Frame = s.Id; p.Pos = q + new D3(0, 0.02, 0); FaceTo(w, p, f.Pos); if (w.Look(p) is { } a && a.Key == "fault" + f.Id) { hit = true; break; } }
            Is(hit, $"{f.Label} in {s.Def.Rooms[f.Room].Name} at {f.Pos} cannot be reached"); s.Repair(f);
        }
    }
    Is(n > 300, "faults " + n);
});
T("a bay's door has nothing to say: it opens by itself", () => { var w = New(); Quiet(w); var p = w.Players[0]; foreach (var id in new[] { "home/st0", "home/st4" }) { var d = w.DefOf(w.Site(id)!); var bd = d.Berths[0]; int i = d.Doors.FindIndex(x => x.B == bd.Room); var c = d.Doors[i].Box.Center; var at = bd.Place(new D3(18.2, 0.02, 0)); p.Frame = id; p.Walking = true; p.Up = D3.Up; p.Pos = at; p.Rot = Quat.Look((c - at).With(1, 0).Norm(), D3.Up); p.Pitch = 0; Is(w.Look(p) == null, id + ": " + w.Look(p)?.Name); } });
T("an old save with somebody standing where furniture now is sets them free", () => { foreach (var at in new D3[] { new(-2.0, 0.02, -1.5), new(1.45, 0.02, -3), new(1.5, 0.02, -7) }) { var w = New(); Quiet(w); var p = w.Players[0]; p.Frame = w.Ships[0].Id; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.Pos = at; var v = World.Load(w.Save()); var q = v.Players[0]; Is(v.Ships[0].Def.Standing(v.Ships[0].Def.RoomAt(at + new D3(0, 0.5, 0))).Any(s => (s - q.Pos).Length < 0.05), $"still in it at {q.Pos}"); } });
T("an old save with a leak behind equipment is moved into reach", () => { var w = New(); Quiet(w); var s = w.Ships[0]; s.AddFault("breach", "", 6, new(2.4, 1, 6.2), 0.5, "t", 0); s.Faults[0].Pos = new(2.4, 0.6, 6.2); var v = World.Load(w.Save()); Is(v.Ships[0].Def.CanReach(6, v.Ships[0].Faults[0].Pos), "still hidden"); });
T("inventory squares: move, split, merge, swap, transfer, and never lose an item", () =>
{
    var w = New(); Quiet(w); var p = w.Players[0]; var s = w.Ships[0]; p.Bag.Clear(); p.Bag["ration"] = 10; p.Bag["bandage"] = 3; w.Submit("p1", new CSlot("pack", 0, "sort")); w.Tick(); int At(string id) => p.Grid.S.FindIndex(x => x?.Id == id); int a = At("ration"), b = At("bandage");
    w.Submit("p1", new CSlot("pack", a, "pack", 20, 4)); w.Tick(); Is(p.Grid.S[20]!.N == 4 && p.Grid.S[a]!.N == 6, "split"); w.Submit("p1", new CSlot("pack", 20, "pack", b)); w.Tick(); Is(p.Grid.S[b]!.Id == "ration" && p.Grid.S[20]!.Id == "bandage", "swap"); w.Submit("p1", new CSlot("pack", b, "pack", a)); w.Tick(); Is(p.Grid.S[a]!.N == 10 && p.Grid.S[b] == null, "merge");
    w.Submit("p1", new CSlot("pack", a, "hold", 3)); w.Tick(); Is(p.Bag["ration"] == 10, "hold is out of reach from here"); p.Walking = true; p.Frame = s.Id; p.Pos = new(0, 0.02, 10); int had = s.Cargo.GetValueOrDefault("ration"); w.Submit("p1", new CSlot("pack", a, "hold", -1)); w.Tick(); Is(!p.Bag.ContainsKey("ration") && s.Cargo["ration"] == had + 10, "stow");
    var r = new Rng(9); int Total() => p.Bag.Values.Sum() + s.Cargo.Values.Sum(); int t0 = Total(); for (int i = 0; i < 4000; i++) { w.Submit("p1", new CSlot(r.Chance(50) ? "pack" : "hold", (int)r.Int(-1, 55), r.Chance(50) ? "pack" : "hold", (int)r.Int(-1, 55), (int)r.Int(0, 12))); if (i % 50 == 0) w.Tick(); }
    for (int i = 0; i < 100; i++) w.Tick(); Is(Total() == t0, $"items {t0} -> {Total()}"); foreach (var (d, g) in new[] { (p.Bag, p.Grid), (s.Cargo, s.Grid) }) foreach (var (id, n) in d) Is(g.S.Where(x => x?.Id == id).Sum(x => x!.N) == n, "grid and counts disagree on " + id);
});
T("price bulletins arrive hourly by radio, live when docked", () => { var w = New(); Quiet(w); Is(w.Prices.Count == w.Econ.Stations.Count, "first bulletin"); var t = w.Prices["home/st2"].At; Run(w, 3700); Is(w.Prices["home/st2"].At > t && w.Now - w.Prices["home/st2"].At < 200, "hourly"); w.Ships[0].D("sensors").On = false; t = w.Prices["home/st2"].At; Run(w, 3700); Is(w.Prices["home/st2"].At == t, "radio off, no news"); Is(w.BestBuyer("ration") != null, "buyer"); });

Console.WriteLine("planets");
World Moon(out Ship s, out Body b, double alt, double down = 0, bool level = true)
{
    var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("test moon")); w.Tick(); s = w.Ships.First(x => x.Owner == p.Id); b = w.FirstLanding()!; int i = b.Id;
    var up = (s.Pos - w.BodyNow[i]).Norm(); double g = b.Land.Height(w.BodyRot(i, w.Now).Inv() * up); s.Pos = w.BodyNow[i] + up * (b.R + g + alt); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now) - up * down; s.Rot = Quat.Look(up.Perp(), up); s.Assist = level; s.Throttle = 0; s.AngVel = D3.Zero; return w;
}
double Above(World w, Ship s, Body b) { var d = s.Pos - w.BodyNow[b.Id]; return d.Length - b.R - b.Land.Height(w.BodyRot(b.Id, w.Now).Inv() * d.Norm()); }
T("terrain heights are the same every time, smooth, bounded and cheap", () =>
{
    var b = World.Create(7, "Tester", false).FirstLanding(); Is(b != null, "system 7 has a body to land on"); var t1 = new Terrain(b!); var t2 = new Terrain(b!); var r = new Rng(3); double lo = 0, hi = 0;
    var dirs = Enumerable.Range(0, 20000).Select(_ => new D3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)).Norm()).ToArray();
    foreach (var n in dirs.Take(2000)) { double h = t1.Height(n); Is(h == t2.Height(n) && double.IsFinite(h), "not repeatable"); lo = Math.Min(lo, h); hi = Math.Max(hi, h); Is(Math.Abs(h) < t1.Relief, $"{h:0} outside relief {t1.Relief:0}"); }
    // neighbouring points a metre apart never differ by a cliff: the slope stays under about 70 degrees
    foreach (var n in dirs.Take(2000)) { var m = (n + n.Perp() * (1 / b!.R)).Norm(); Is(Math.Abs(t1.Height(n) - t1.Height(m)) < 3, "cliff"); }
    double sum = 0; foreach (var n in dirs) sum += t1.Height(n); /* warm */ var sw = Stopwatch.StartNew(); foreach (var n in dirs) sum += t1.Height(n); double us = sw.Elapsed.TotalMicroseconds / dirs.Length;
    sw.Restart(); foreach (var n in dirs) sum += t1.Height(n, 500); double coarse = sw.Elapsed.TotalMicroseconds / dirs.Length;
    Console.WriteLine($"        {b!.Name}: radius {b.R / 1000:0} km, {b.SurfaceG:0.00} m/s², heights {lo:0} to {hi:0} m, relief bound {t1.Relief:0} m; {us:0.00} µs a height, {coarse:0.00} µs at 500 m detail");
    Is(us < 6 * Slow.K, $"a height takes {us:0.0} µs");
});
T("the air rolls on its own: every older number of 40 systems is unchanged", () =>
{
    ulong h = 1469598103934665603; void Add(double v) => h = (h ^ (ulong)BitConverter.DoubleToInt64Bits(v)) * 1099511628211; for (ulong sd = 0; sd < 40; sd++) { var sy = StarSystem.Generate(sd); foreach (var b in sy.Bodies) { Add(b.R); Add(b.Mu); Add(b.Sma); Add(b.M0); Add(b.Spin); Add(b.Seed); Add((int)b.Kind); Add(b.Atmosphere ? 1 : 0); Add(b.TempK); } foreach (var x in sy.Sites.Where(x => x.Ground == "")) { Add(x.Sma); Add(x.Seed); Add(x.Name.Length); } }   /* outposts came later, on a roll of their own */
    Is(h == 0xa20fc41e17ade56bUL, $"systems changed: {h:x16}");   /* taken from the generator before the air was added; recorded again when the portable maths (DMath) went in, the same on every machine since */
});
T("air: airless bodies have none; what can be landed on is neither crushing nor scorching; air thins with height", () =>
{
    int land = 0, airy = 0, airland = 0; for (ulong sd = 0; sd < 60; sd++) foreach (var b in StarSystem.Generate(sd).Bodies.Skip(1))
    {
        if (b.Landable) { land++; if (b.SurfaceP > 0) airland++; Is(b.SurfaceG <= Air.LandG && b.SurfaceP <= Air.LandP && b.Kind is not (BodyKind.Gas or BodyKind.IceGiant or BodyKind.Lava) && b.Atmosphere == b.SurfaceP > 0, b.Name); if (b.SurfaceP > 0) Is(b.SurfaceT <= Air.LandT, b.Name + " too hot"); }
        if (b.Atmosphere) { airy++; Is(b.SurfaceP > 0 && b.ScaleH > 1000 && b.ScaleH < 400000 && b.SurfaceT > 30, $"{b.Name} {b.SurfaceP} {b.ScaleH}"); Is(Air.Density(b, 0) > Air.Density(b, b.ScaleH) && Air.Density(b, Air.Top(b) + 1) == 0, "density"); }
    }
    Is(land > 30 && airy > 30 && airland > 30, $"{land} landable, {airland} of them with air, of {airy} with air");
});
T("supercruise goes down to tens of kilometres over a moon and drops out moving with the ground", () =>
{
    var w = Moon(out var s, out var b, 400000); var up = (s.Pos - w.BodyNow[b.Id]).Norm(); s.Rot = Quat.Look(-up * 1.5 + up.Perp(), up); Run(w, 0.2); Is(s.ScReady, "drive not ready"); s.Super = Sc.On; s.ScSpeed = 3000; s.Throttle = 1; double t = 0;
    while (s.Super == Sc.On && t < 300) { Run(w, 0.5); t += 0.5; } double a = Above(w, s, b); var rel = (s.Vel - w.SurfaceVel(b.Id, s.Pos, w.Now)).Length;
    Console.WriteLine($"        dropped out after {t:0} s at {a / 1000:0.0} km, {rel:0} m/s over the ground"); Is(s.Super == Sc.Off && a > World.ScFloor - 15000 && a < World.ScFloor + 5000 && rel < 200, $"{s.Super} {a:0} {rel:0}");
});
T("over a moon, flight assist holds the ship still against the ground", () =>
{
    var w = Moon(out var s, out var b, 600); Run(w, 20); double a = Above(w, s, b), rel = (s.Vel - w.SurfaceVel(b.Id, s.Pos, w.Now)).Length; Is(Math.Abs(a - 600) < 40 && rel < 2 && s.Ref == b.Name, $"altitude {a:0}, drifting {rel:0.0} m/s, frame {s.Ref}");
});
T("the ground: a touch bumps, a hard landing hurts, a dive destroys", () =>
{
    var w = Moon(out var s, out var b, 2.1, 1, false); Run(w, 6); Is(s.Hull == 100 && !s.Destroyed && Above(w, s, b) > -0.5, $"touch: hull {s.Hull}, altitude {Above(w, s, b):0.0}");
    w = Moon(out s, out b, 30, 20, false); Run(w, 4); Is(s.Hull < 100 && !s.Destroyed && Above(w, s, b) > -2, $"hard landing: hull {s.Hull}");
    w = Moon(out s, out b, 300, 250, false); Run(w, 4); Is(s.Destroyed, $"dive: hull {s.Hull}");
});
// set down on the moon, the player seated, the ship standing on her gear
World Landed(out Ship s, out Body b, out Player p) { var w = World.Create(7, "Tester", false, true); var q = w.Players[0]; p = q; w.Submit(q.Id, new CCheat("test landed")); w.Tick(); s = w.Ships.First(x => x.Owner == q.Id); b = w.FirstLanding()!; return w; }
// over the flattest ground near where the moon test starts, feet a little above it, sinking
World OverFlat(out Ship s, out Body b, double feet, double sink)
{
    var w = Moon(out s, out b, 50, 0, false); int i = b.Id; var (aim, _) = w.FlatSpot(i, s.Pos); var rot = w.BodyRot(i, w.Now); var up = rot * aim; var n = rot * b.Land.Normal(aim, 10, 1);
    s.Rot = Quat.Look(up.Perp() - n * up.Perp().Dot(n), n); s.Pos = w.BodyNow[i] + up * (b.R + b.Land.Height(aim) + feet) - s.Rot * new D3(0, s.H.Feet[0].Y, 0); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now) - up * sink; s.Gear = true; s.GearT = 1; s.AngVel = D3.Zero; w.Moved(s); return w;
}
T("landing: a gentle touchdown on the gear lands her, and she stays put on the turning ground", () =>
{
    var w = OverFlat(out var s, out var b, 0.6, 1.2); Run(w, 3); Is(s.Landed && s.Hull == 100 && World.IsGround(s.LandedAt), $"landed {s.Landed}, hull {s.Hull}, at {s.LandedAt}");
    int i = b.Id; D3 Rel() => w.BodyRot(i, w.Now).Inv() * (s.Pos - w.BodyNow[i]); Run(w, 7); var r0 = Rel(); var p0 = s.Pos; Run(w, 600); var moved = (s.Pos - p0).Length; var slip = (Rel() - r0).Length;
    Console.WriteLine($"        in ten minutes she went {moved / 1000:0} km with the moon and slipped {slip * 1000:0.0} mm on the ground"); Is(slip < 0.01 && moved > 1000, $"slipped {slip} m, moved {moved} m");
    var feet = s.H.Feet.Select(f => { var d = s.Pos + s.Rot * f - w.BodyNow[i]; return d.Length - b.R - b.Land.Height(w.BodyRot(i, w.Now).Inv() * d.Norm()); }).ToArray(); Is(feet.All(h => Math.Abs(h + World.SagRest) < 0.35), "feet off the ground: " + string.Join(", ", feet.Select(h => h.ToString("0.00"))));
    foreach (var m in new[] { "merlin", "pelican" }) { var x = Ship.New("ship9" + m.Length, m, m); w.Ships.Add(x); var (up, al) = w.LowSun(b); Is(w.PutDown(x, i, up, al) && x.Landed, m + " stands on her gear"); Run(w, 1); Is(x.Landed && w.OverGround(x) is { alt: < 0.2 and > -0.3 }, $"{m}: altitude {w.OverGround(x)?.alt:0.00} on the ground"); }
});
T("landing: a hard touchdown on the gear is a collision, and hurts her", () =>
{
    var w = OverFlat(out var s, out var b, 0.5, 6); Run(w, 0.5); Is(!s.Landed && s.Hull < 100, $"landed {s.Landed}, hull {s.Hull}");
    w = OverFlat(out s, out b, 0.5, 1.2); s.Vel += s.Rot * D3.Right * 4; Run(w, 0.4); Is(!s.Landed, "landed sliding at 4 m/s");
});
T("landing: from the moon playtest's orbit, assist does not lift her, and the set-down autopilot brings her all the way down", () =>
{
    var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("test moon")); w.Tick(); var s = w.Ships.First(x => x.Owner == p.Id); var b = w.FirstLanding()!; Quiet(w);
    double h0 = Above(w, s, b); s.Assist = true; Run(w, 60); double h1 = Above(w, s, b); Is(h1 < h0 + 2000, $"assist in orbit climbed from {h0:0} m to {h1:0} m");
    w.Submit(p.Id, new CShip("auto", 4)); double t = 0; while (!s.Landed && !s.Destroyed && t < 1500) { Run(w, 5); t += 5; }
    Console.WriteLine($"        down from orbit in {t:0} s"); Is(s.Landed && s.Hull == 100, $"landed {s.Landed} after {t} s at {Above(w, s, b):0} m, hull {s.Hull}, {s.ApNote}");
});
T("landing: with a moon chosen, either landing key flies her there from far out and sets her down", () =>
{
    foreach (var mode in new[] { 2, 4 })
    {
        var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("test moon")); w.Tick(); var s = w.Ships.First(x => x.Owner == p.Id); var b = w.FirstLanding()!; Quiet(w); var c = w.BodyNow[b.Id];
        s.Pos = c + (s.Pos - c).Norm() * b.R * 12; w.Moved(s); s.Target = w.Sys.Ref(b); w.Submit(p.Id, new CShip("auto", mode)); Run(w, 0.1); Is(s.Autopilot == 2, $"key {mode}: autopilot {s.Autopilot}: {string.Join(" / ", s.Log.TakeLast(2))}");
        double t = 0; while (!s.Landed && !s.Destroyed && s.Autopilot != 0 && t < 1500) { Run(w, 5); t += 5; } Console.WriteLine($"        key {mode}: from 12 radii out in {t:0} s"); Is(s.Landed && s.Hull == 100, $"key {mode}: landed {s.Landed} after {t} s at {Above(w, s, b):0} m, hull {s.Hull}, {s.ApNote}, {string.Join(" / ", s.Log.TakeLast(3))}");
        w.SetAutopilot(s, 2); Run(w, 1); Is(s.Landed, "asked to land where she stands, she lifted off");
    }
});
T("opening: the holed hold has no air to breathe, its door shuts itself, and it stays open once the valve has filled it", () =>
{
    (World, Player, Ship) Up() { var w = World.Create(7, "Tester", false, false); var p = w.Players[0]; var s = w.Mine(p)!; s.D("heater").Circuit = 1; foreach (var k in s.Breakers) k.Closed = true; Run(w, 5); return (w, p, s); }
    var (w, p, s) = Up(); int h = s.Def.HoldRoom; Is(s.P(h) < 0.01 && Enumerable.Range(0, 8).Where(i => i != h).All(i => s.P(i) > 0.95), "only the hold is empty"); double air = s.Air; Run(w, 60); Is(s.P(h) < 0.01 && s.Air >= air - 1, "shut off, it costs nothing");
    p.Walking = true; p.Up = D3.Up; p.Pos = new(0, 0.05, 10); p.Vel = D3.Zero; p.Oxygen = 100; double t = 0; while (!p.Dead && t < 300) { Run(w, 1); t++; if (t == 20) Is(p.Oxygen < 85, $"no suit, oxygen {p.Oxygen:0}"); } Is(p.Dead && t > 60, $"without a suit, dead after {t} s"); Console.WriteLine($"        without a suit in the empty hold: {t:0} s");
    (w, p, s) = Up(); s.DoorOpen[7] = true; s.ForcedDoor = 7; s.ForcedT = Ship.ForcedHold; Run(w, 1); double gulp = s.P(h); Is(gulp > 0.3, $"the ship's air goes in, {gulp:0.00}"); Run(w, 4); Is(!s.DoorOpen[7], "shuts itself"); Run(w, 25); double left = s.P(h); Is(left < 0.45, $"the hole empties it again, {left:0.00}"); Console.WriteLine($"        hold after the door opens {gulp * 100:0}%, 30 s later {left * 100:0}%");
    foreach (var f in s.Faults.ToList()) s.Repair(f); s.Rooms[h].Valve = 1; Run(w, 20); Is(s.P(h) > 0.95, $"filled {s.P(h):0.00}"); s.DoorOpen[7] = true; Run(w, 8); Is(s.DoorOpen[7], "an aired hold's door stays open");
});
T("debug game: a sound ship, awake, no debt and no walk-through", () =>
{
    var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var s = w.Mine(p)!; Is(!s.Faults.Any() && s.Breakers.All(b => b.Closed) && s.Rooms.All(r => r.Valve == 1), "sound"); Is(s.Fuel == s.FuelMax && s.Air == s.AirMax && s.Water == s.WaterMax && s.Battery == s.BatteryMax, "full");
    Run(w, 120); Is(s.GravityOn && p.Walking && Enumerable.Range(0, 8).All(i => s.P(i) > 0.95) && s.Breakers.All(b => b.Closed), "still sound"); Is(p.Loan.Debt == 0 && w.Objective(p) == "", w.Objective(p)); Is(!w.Events.Any(e => e.Kind == "radio" && e.Who == p.Id) && p.RadioQ.Count == 0, "the officer spoke"); Is(Walk(w, p, 0, -1.8), "can walk " + p.Pos);
});
T("opening: the leak is not sealed till the hold has air, and the task says so", () =>
{
    var w = World.Create(7, "Tester", false, false); var p = w.Players[0]; var s = w.Mine(p)!; s.D("heater").Circuit = 1; foreach (var k in s.Breakers) k.Closed = true; Run(w, 2); foreach (var f in s.Faults.ToList()) s.Repair(f); double debt = p.Loan.Debt; Run(w, 3);
    Is(!p.Loan.Shown.Contains("hull") && w.Objective(p).Contains("wheel"), $"patched only: {w.Objective(p)}"); s.Rooms[s.Def.HoldRoom].Valve = 1; Run(w, 3); Is(p.Loan.Shown.Contains("hull") && p.Loan.Debt < debt && !w.Objective(p).Contains("wheel"), $"valve open: {w.Objective(p)}");
});
T("landing: the set-down autopilot finds flat ground and lands her; thrust up lifts her off", () =>
{
    var w = Moon(out var s, out var b, 400, 0, true); var p = w.Players[0]; Quiet(w); w.Submit(p.Id, new CShip("auto", 4)); Run(w, 0.1); Is(s.Autopilot == 4 && s.Gear, $"autopilot {s.Autopilot} {s.ApNote} {string.Join(" / ", s.Log.TakeLast(3))}"); double t = 0; while (!s.Landed && t < 240) { Run(w, 1); t++; }
    Console.WriteLine($"        down from 400 m in {t:0} s"); Is(s.Landed && s.Hull == 100, $"landed {s.Landed} after {t} s, hull {s.Hull}, {s.ApNote}");
    w = Landed(out s, out b, out p); Is(s.Landed && p.Seated, "the landed playtest"); s.Strafe = new(0, 1, 0); Run(w, 3); s.Strafe = D3.Zero; Is(!s.Landed && Above(w, s, b) > 3, $"lifted {Above(w, s, b):0.0} m");
    Run(w, 1); w.Submit(p.Id, new CShip("gear")); Run(w, 4); Is(!s.Gear && s.GearT == 0, "gear up in flight");
});
T("on foot: out of the airlock onto the ground, a walk, and back up the ladder", () =>
{
    var w = Landed(out var s, out var b, out var p); p.Seated = false; p.SuitOn = true; var lk = s.Def.Doors[s.Def.LockOut].Box; s.Rooms[s.Def.Airlock].Gas = 0; s.DoorOpen[s.Def.LockOut] = true; double z = lk.Center.Z;
    D3 In(D3 at) { if (p.Frame == s.Id) return at; var (fp, _, fr, _) = w.FramePose(p.Frame); return fr.Inv() * (s.Pos + s.Rot * at - fp); }
    double low = 9; bool Go(D3 to, double sec, Func<bool>? done = null) { for (int k = 0; k < sec * 60; k++) { var d = In(to) - p.Pos; d = new(d.X, 0, d.Z); if (done?.Invoke() ?? d.Length < 0.15) return true; p.Rot = Quat.Look(d, D3.Up); w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); if (w.GroundBody(p.Frame) >= 0 && w.RoomOf(p).room < 0) low = Math.Min(low, p.Pos.Y - w.Floor(p.Frame, p.Pos)); } return false; }
    p.Pos = new(1.6, 0.02, z); p.Up = D3.Up; p.Walking = true; Run(w, 0.5); Is(p.Frame == s.Id && w.RoomOf(p).room == s.Def.Airlock && p.Walking, $"standing in the airlock: {p.Frame} room {w.RoomOf(p).room} walking {p.Walking}");
    Is(Go(new(16, 0, z), 20, () => World.IsGround(p.Frame)), $"stepped out: {p.Frame} at {p.Pos}"); Run(w, 3); double fl = w.Floor(p.Frame, p.Pos); Is(p.Walking && Math.Abs(p.Pos.Y - fl) < 0.05, $"standing on the ground: {p.Pos.Y:0.00} over {fl:0.00}");
    Is(!w.Breathable(p, out var pr, out _) && pr == 0, "vacuum outside"); var at = p.Pos; Go(new(16, 0, z + 25), 20); Is((p.Pos - at).Length > 15 && World.IsGround(p.Frame), $"walked {(p.Pos - at).Length:0.0} m");
    Is(low > -0.05, $"sank {low:0.00} m into the ground"); var y0 = p.Pos.Y; for (int k = 0; k < 30; k++) { w.Submit(p.Id, new CInput(new() { Jump = k == 0 })); w.Tick(); } Is(p.Pos.Y - y0 > 0.5, $"a long jump on a moon: {p.Pos.Y - y0:0.00} m up after half a second");
    Run(w, 4); Is(Go(new(4.5, 0, z), 30), $"back to the ship: {p.Frame} {p.Pos}"); Is(Go(new(1.6, 0.02, z), 15, () => p.Frame == s.Id && w.RoomOf(p).room == s.Def.Airlock), $"up the ladder into the airlock: {p.Frame} {p.Pos} room {w.RoomOf(p).room}");
});
T("rocks: the same from everywhere, across the cube's edges, and few near the first landing", () =>
{
    var b = World.Create(7, "Tester", false).FirstLanding()!; var t = b.Land; var q = new Rng(3); int found = 0, missed = 0;
    for (int i = 0; i < 60; i++)
    {
        var n = i % 3 == 0 ? new D3(1, 1, q.Range(-0.9, 0.9)).Norm() : new D3(q.Range(-1, 1), q.Range(-1, 1), q.Range(-1, 1)).Norm(); var a = new List<Boulder>(); t.Rocks(n, 150, 2, a); found += a.Count; Is(a.Distinct().Count() == a.Count, "a rock twice");
        foreach (var r in a) { var c = new List<Boulder>(); t.Rocks(r.N, 1, 2, c); if (!c.Contains(r)) missed++; Is(r.Top - r.Ground > 0 && r.Top - r.Ground < Terrain.RockHigh, $"stands {r.Top - r.Ground:0.0} m"); }
    }
    Is(missed == 0 && found > 100, $"{found} found, {missed} missed from close by"); var sw = System.Diagnostics.Stopwatch.StartNew(); double s = 0; for (int i = 0; i < 20000; i++) s += t.Solid(new D3(q.Range(-1, 1), q.Range(-1, 1), q.Range(-1, 1)).Norm());
    Console.WriteLine($"        {found / 60.0:0} boulders within 150 m; {sw.Elapsed.TotalMicroseconds / 20000:0.0} µs to ask what is solid"); Is(sw.Elapsed.TotalMicroseconds / 20000 < 15 * Slow.K, "too slow");
});
// the biggest rock of a kind near the landed ship, and the player on the ground so far west of it, in the ground's frame
(Boulder rock, D3 at) RockNear(World w, Ship s, Body b, Player p, double lo, double hi)
{
    p.Seated = false; p.SuitOn = true; p.Frame = s.LandedAt; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; var (fp, _, fr, _) = w.FramePose(p.Frame); var rot = w.BodyRot(b.Id, w.BodyAt); var l = new List<Boulder>(); for (int k = 2; k < 4; k++) b.Land.Rocks((rot.Inv() * (fp - w.BodyNow[b.Id])).Norm(), 900, k, l);
    D3 In(Boulder r) => fr.Inv() * (w.BodyNow[b.Id] + rot * (r.N * (b.R + r.Ground)) - fp); var k1 = l.Where(r => r.Top - r.Ground > lo && r.Top - r.Ground < hi && In(r) is var v && new D3(v.X, 0, v.Z).Length > 60).MinBy(r => In(r).Length); return (k1, In(k1));
}
T("on foot: a boulder stops people, lets them round it, and can be stood on", () =>
{
    var w = Landed(out var s, out var b, out var p); var (r, at) = RockNear(w, s, b, p, 1.2, 4); Is(r.A > 0, "no boulder near"); double wide = r.Wide;
    void Put(double side) { p.Pos = at + new D3(-(wide + 3), 0, side); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); p.Vel = D3.Zero; p.Rot = Quat.Look(new D3(1, 0, 0), D3.Up); p.Pitch = 0; }
    double up = 0; void Walk1(double sec) { for (int k = 0; k < sec * 60; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); up = Math.Max(up, p.Pos.Y - w.Floor(p.Frame, p.Pos, false)); } }
    Put(0); Walk1(1.0); Is(up < 0.6, $"walked up a rock {r.Top - r.Ground:0.0} m high to {up:0.00} m"); up = 0; Put(Math.Min(r.A, r.B) * 0.6); Walk1(12); Is(p.Pos.X > at.X + 1 && up < 0.6, $"went round: {p.Pos.X - at.X:0.0} m past, {up:0.00} m up");
    p.Pos = at + new D3(0, 6, 0); p.Vel = D3.Zero; p.Grounded = 0; w.Submit(p.Id, new CInput(default)); Run(w, 6); double stand = p.Pos.Y - w.Floor(p.Frame, p.Pos, false); Is(stand > (r.Top - r.Ground) * 0.7, $"stands {stand:0.00} m up on a rock {r.Top - r.Ground:0.00} m high");
});
T("places: outcrops are the same everywhere, found from their ids, charted from low flight, and drilled and mined on foot", () =>
{
    var w = Landed(out var s, out var b, out var p); var v = World.Create(7, "Tester", false); int i = b.Id; var rot = w.BodyRot(i, w.Now); var n = rot.Inv() * (s.Pos - w.BodyNow[i]).Norm();
    var sw = System.Diagnostics.Stopwatch.StartNew(); var near = w.PlacesNear(i, n, 60000); double ms = sw.Elapsed.TotalMilliseconds; var far = v.PlacesNear(i, n, 60000); Is(near.Count > 3 && near.Select(x => x.Id).SequenceEqual(far.Select(x => x.Id)), $"{near.Count} within 60 km, the same in another world");
    var u = World.Create(7, "Tester", false); Is(near.All(x => u.PlaceOf(x.Id)?.Name == x.Name) && u.PlaceOf(s.LandedAt) == null, "known from the id alone"); Console.WriteLine($"        {near.Count} outcrops within 60 km, {ms:0.0} ms to find them cold; nearest {(near[0].N - n).Length * b.R / 1000:0.0} km");
    near = near.Where(x => x.Kind == "outcrop").ToList(); foreach (var x in near) { var d = w.PlaceDef(x); Is(d.Rocks.Count >= 1 && d.Fixtures.Count(f => f.Kind == Fx.Ore) >= 2, $"{x.Name}: {d.Rocks.Count} rocks, {d.Fixtures.Count} seams"); }
    var pl = near[0]; var g = w.Spot(pl.Id)!; s.Landed = false; s.Pos = w.BodyNow[i] + rot * (pl.N * (b.R + 8000)); s.Vel = w.SurfaceVel(i, s.Pos, w.Now); s.Dock = DockState.Free; Run(w, 1.2); Is(w.Charted.Contains(pl.Id) && w.Targets().Any(x => x.id == pl.Id) && (w.PosOf(pl.Id) - w.FramePose(pl.Id).pos).Length < 1, "charted from 8 km up, and a target");
    var o = rot * (pl.N * b.R); var off = rot * (g.Rot * new D3(1, 0, 0)); var at = (o + off * 140).Norm(); p.Seated = false; p.SuitOn = true; p.Frame = World.GroundId(i, rot.Inv() * at, 0); p.Walking = true; p.Up = D3.Up; p.Pos = new D3(0, w.Floor(p.Frame, D3.Zero), 0); p.Vel = D3.Zero;
    for (int k = 0; k < 60 * 70 && p.Frame != pl.Id; k++) { var (fp, _, fr, _) = w.FramePose(p.Frame); var to = fr.Inv() * (w.FramePose(pl.Id).pos - fp); p.Rot = Quat.Look(new D3(to.X, 0, to.Z), D3.Up); w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); }
    Is(p.Frame == pl.Id && new D3(p.Pos.X, 0, p.Pos.Z).Length < World.PlaceReach + 5, $"walked into its frame: {p.Frame} at {p.Pos}, {(w.FramePose(pl.Id).pos - w.FramePose(p.Frame).pos - w.FramePose(p.Frame).rot * p.Pos).Length:0} m from it, floor {w.Floor(p.Frame, p.Pos, false):0.0}"); w.Submit(p.Id, new CInput(default));
    var def = w.PlaceDef(pl); var f = def.Fixtures.First(x => x.Kind == Fx.Ore); var flat = new D3(f.Face.X, 0, f.Face.Z).Norm(); p.Pos = f.Box.Center + flat * 1.1; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.5); var aim = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y);
    Is(w.Look(p)?.Key == f.Id, $"sees the seam: {w.Look(p)?.Key}, eye {p.Eye}, seam {f.Box.Center}, stands {p.Pos.Y - w.Floor(p.Frame, p.Pos, false):0.00} over the ground"); p.Give("drill"); w.Ready(p, "drill"); int top = w.TopLeft(pl.Id, f); Hold(w, p, 3); Is(w.TopLeft(pl.Id, f) < top && p.Has(World.OreIds[f.Idx]), $"drilled: {top} to {w.TopLeft(pl.Id, f)}");
    Run(w, 0.3); p.Load = new() { Big = "extractor", Items = new() { ["extractor"] = 1 } }; Hold(w, p, 3); var r = w.RigOn(pl.Id, f.Id); Is(r != null, $"anchored: {p.Load?.Big}, looking at {w.Look(p)?.Key}"); r!.Power = World.CellLife; w.Now += 900; Is(w.Read(r).Ore > 0 && World.Load(w.Save()).Rigs.Count == 1, $"an extractor digs on the ground: {w.Read(r)}");
    var (spot, _) = w.FlatSpot(i, w.FramePose(pl.Id).pos, 300); Is((spot - pl.N).Length * b.R > World.PlaceKeep, $"set-down keeps {(spot - pl.N).Length * b.R:0} m off");
    var x0 = def.Rocks[0]; p.Pos = x0.Pos + new D3(0, x0.R + 3, 0); p.Vel = D3.Zero; p.Grounded = 0; Run(w, 4); Is(p.Pos.Y > w.Floor(p.Frame, p.Pos, false) + 0.5, $"stands on the rock: {p.Pos.Y - w.Floor(p.Frame, p.Pos, false):0.0} m over the ground");
});
T("places: the set-down autopilot flies across to a charted outcrop and lands beside it", () =>
{
    var w = Moon(out var s, out var b, 1500, 0, true); var p = w.Players[0]; Quiet(w); int i = b.Id; var n = w.BodyRot(i, w.Now).Inv() * (s.Pos - w.BodyNow[i]).Norm(); var pl = w.PlacesNear(i, n, 40000).First(x => (x.N - n).Length * b.R > 6000); w.Charted.Add(pl.Id); s.Target = pl.Id;
    double far = (pl.N - n).Length * b.R; w.Submit(p.Id, new CShip("auto", 4)); Run(w, 0.1); Is(s.Autopilot == 4, $"autopilot {s.Autopilot}: {string.Join(" / ", s.Log.TakeLast(2))}"); double t = 0; while (!s.Landed && t < 600) { Run(w, 1); t++; }
    var at = w.BodyRot(i, w.Now).Inv() * (s.Pos - w.BodyNow[i]).Norm(); double off = (at - pl.N).Length * b.R; Console.WriteLine($"        {far / 1000:0.0} km across and down from 1.5 km in {t:0} s, {off:0} m from its middle");
    Is(s.Landed && s.Hull == 100 && off < 260 && off > World.PlaceKeep, $"landed {s.Landed} hull {s.Hull} {off:0} m off: {s.ApNote}");
});
T("places: crash sites lie level on even ground, are walked into and stood in, give up their recorder, and are forgotten while nobody has changed them", () =>
{
    var w = Landed(out var s, out var b, out var p); int i = b.Id; var rot = w.BodyRot(i, w.Now); var n = rot.Inv() * (s.Pos - w.BodyNow[i]).Norm(); var all = w.PlacesNear(i, n, 120000); var cr = all.Where(x => x.Kind == "crash").ToList();
    Console.WriteLine($"        {cr.Count} crash sites and {all.Count - cr.Count} outcrops within 120 km"); Is(cr.Count >= 2 && cr.All(x => World.IsGround(x.Id) && w.PlaceOf(x.Id) == x && World.Create(7, "Tester", false).PlaceOf(x.Id)?.Name == x.Name), "crash sites known from their ids");
    var pl = cr[0]; var d = w.PlaceDef(pl); Is(StructureDef.WreckKind(pl.Id) is 0 or 2 && w.Wrecks.All(k => k.Id != pl.Id), "a hauler or a tanker, with no state until asked");
    var rec = d.Fixtures.First(f => f.Kind == Fx.Recorder); var rm = d.Rooms.First(r => r.Box.Has(rec.Box.Center) || r.Box.Grow(0.5).Has(rec.Box.Center)); p.Seated = false; p.SuitOn = true; p.Frame = pl.Id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero;
    p.Pos = new D3(rm.Box.Center.X, rm.Box.Min.Y + 0.3, rm.Box.Center.Z); Run(w, 2); Is(Math.Abs(p.Pos.Y - rm.Box.Min.Y) < 0.15 && p.Frame == pl.Id, $"stands on the deck of the {rm.Name}: {p.Pos.Y:0.00} over {rm.Box.Min.Y:0.00}, frame {p.Frame}");
    var flat = new D3(rec.Face.X, 0, rec.Face.Z); flat = flat.Length > 0.1 ? flat.Norm() : new D3(1, 0, 0); p.Pos = (rec.Box.Center + flat * 0.9).With(1, rm.Box.Min.Y); Run(w, 0.3); var aim = rec.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y);
    Is(w.Look(p)?.Key == rec.Id, $"sees the recorder: {w.Look(p)?.Key}"); var lk = w.Look(p); Hold(w, p, 3.6); Is(p.Has("recorder") && w.WreckAt(pl.Id)!.RecorderTaken, $"took the recorder: {lk}");
    var other = cr[1]; Is(w.WreckAt(other.Id) != null, "asked about"); p.Frame = s.Id; p.Seated = true; p.Pos = new(0, 0, -7.35); Run(w, 2); Is(w.Wrecks.Any(k => k.Id == pl.Id) && w.Wrecks.All(k => k.Id != other.Id), $"kept the one changed, forgot the other: {string.Join(", ", w.Wrecks.Where(k => World.IsGround(k.Id)).Select(k => k.Id))}");
    var v = World.Load(w.Save()); Is(v.WreckAt(pl.Id)!.RecorderTaken, "saved");
});
T("places: a ship flown into a crash site on the ground hits it, is hurt and is thrown clear, never through her", () =>
{
    var w = Landed(out var s, out var b, out var p); int i = b.Id; var n = w.BodyRot(i, w.Now).Inv() * (s.Pos - w.BodyNow[i]).Norm(); var pl = w.PlacesNear(i, n, 120000).First(x => x.Kind == "crash"); var d = w.PlaceDef(pl); var e = d.Envelope;
    p.Seated = true; p.Frame = s.Id; p.Pos = s.Def.Seat; w.TakeOff(s); var (fp, fv, fr, _) = w.GroundPose(w.Spot(pl.Id)!); var at = new D3(e.Max.X + 26, e.Center.Y + 2.5, e.Center.Z);
    s.Pos = fp + fr * at; s.Vel = fv + fr * new D3(-16, 0, 0); s.Rot = fr * Quat.Look(new D3(-1, 0, 0), D3.Up); s.AngVel = D3.Zero; s.Landed = false; s.Autopilot = 0; s.Throttle = 0; s.Assist = false; double hull = s.Hull; int knocks = 0, inside = 0;
    for (int k = 0; k < 60 * 6; k++) { w.Tick(); foreach (var ev in w.Events) if (ev.Kind == "crash" && ev.Who == s.Id) knocks++; w.Events.Clear(); var (gp, _, gr, _) = w.GroundPose(w.Spot(pl.Id)!); if (e.Has(gr.Inv() * (s.Pos - gp))) inside++; }
    Is(knocks > 0 && s.Hull < hull, $"hit her: {knocks} knocks, hull {hull:0.0} to {s.Hull:0.0}"); Is(inside == 0, $"the ship's middle was inside her for {inside} ticks");
});
T("places: stations post work on the ground: a recorder from a crash site, and charting a body, which flying low does", () =>
{
    var (w, p, s, _) = Docked(); p.Jobs.Clear(); int crash = 0, survey = 0; for (int k = 0; k < 40; k++) { w.Now += 3600 * 30; Run(w, 61); crash = survey = 0; foreach (var st in w.Econ.Stations) foreach (var c in st.Board) { if (c.Kind == "salvage" && World.IsGround(c.Site)) crash++; if (c.Kind == "survey") survey++; } if (crash > 0 && survey > 0) break; }
    Is(crash > 0 && survey > 0, $"{crash} recorders on the ground, {survey} surveys on the boards"); var here = w.Econ.St(s.DockedAt);
    var sv = new Contract { Id = "x1", Kind = "survey", Site = w.Sys.Ref(w.FirstLanding()!), To = s.DockedAt, Qty = 3, Pay = 2000, Title = "survey", Expires = w.Now + 36000 }; here.Board.Add(sv); s.Target = ""; w.Submit("p1", new CTrade("accept", "x1")); w.Tick(); Is(p.Jobs.Contains(sv) && s.Target == sv.Site, $"accepted, course {s.Target}");
    var b = w.FirstLanding()!; int i = b.Id; s.Dock = DockState.Free; s.DockedAt = ""; var dir = new D3(0.2, 0.9, 0.3).Norm(); double c0 = p.Credits; for (int k = 0; k < 40 && sv.Qty > 0; k++) { var d = w.BodyRot(i, w.Now) * new D3(dir.X + k * 0.01, dir.Y, dir.Z).Norm(); s.Pos = w.BodyNow[i] + d * (b.R + 8000); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); Run(w, 1.1); }
    Is(sv.Qty <= 0 && w.Done(p, sv) && w.Job(p)!.Contains("survey"), $"charted: {sv.Qty} left, {w.Job(p)}");
    w.Submit("p1", new CCheat("dock st0")); Run(w, 0.5); w.Submit("p1", new CTrade("deliver", "x1")); w.Tick(); Is(!p.Jobs.Contains(sv) && p.Credits == c0 + 2000, $"paid {p.Credits - c0}");
    var cr = w.Econ.Stations.SelectMany(x => x.Board).FirstOrDefault(c => c.Kind == "salvage" && World.IsGround(c.Site)) ?? throw new Exception("none left"); var on = w.Econ.Stations.First(x => x.Board.Contains(cr)); w.Submit("p1", new CCheat($"dock {StarSystem.Local(on.Id)}")); Run(w, 0.5);
    w.Submit("p1", new CTrade("accept", cr.Id)); w.Tick(); Is(p.Jobs.Contains(cr) && w.Charted.Contains(cr.Site) && w.Targets().Any(x => x.id == cr.Site) && w.Job(p)!.Contains("Recover"), $"the crash site is charted and a target: {w.Job(p)}");
});
T("camps: a camp's board posts bulk lifts up to orbit and work on its own ground; stations send camps only bulk lifts", () =>
{
    var w = World.Create(7, "T", false, true); var camp = w.Sys.Sites.First(x => x.Type == "Outpost"); var cs = w.Econ.St(camp.Id); var g = w.Spot(camp.Ground)!; var b = w.Sys.Bodies[g.Body]; int up = 0, ground = 0;
    for (int k = 0; k < 30; k++)
    {
        cs.Board.Clear(); w.Econ.NextTick = w.Now; w.Tick();
        foreach (var c in cs.Board)
        {
            if (c.Kind == "haul" && c.Title.StartsWith("Bulk lift") && w.Site(c.To)!.Type != "Outpost" && c.Qty * Items.Get(c.Good).Bulk >= Economy.LiftLeast - 2) up++;
            if (c.Kind is "stake" or "assay" or "salvage" && World.IsGround(c.Site) && c.To == camp.Id) { double km = (w.PlaceOf(c.Site)!.N - g.Origin.Norm()).Length * b.R / 1000; Is(km * 1000 > World.CampNear && km * 1000 < World.CampFar + 100, $"{c.Title}: {km:0.0} km"); ground++; }
        }
        foreach (var st in w.Econ.Stations) foreach (var c in st.Board) if (c.Kind == "haul" && w.Site(c.To)!.Type == "Outpost") Is(c.Camp && c.Title.StartsWith("Bulk lift") && c.Qty * Items.Get(c.Good).Bulk >= Economy.LiftLeast - 1, "a small lot to a camp: " + c.Title);
    }
    Console.WriteLine($"        {up} lifts up and {ground} ground jobs on {camp.Name}'s board in 30 postings"); Is(up > 0 && ground > 0, $"{up} lifts up, {ground} ground jobs");
});
T("camps: a claim is staked on foot at the place, assay samples are dug there, and both are handed in at the camp", () =>
{
    var w = World.Create(7, "T", false, true); var p = w.Players[0]; var camp = w.Sys.Sites.First(x => x.Type == "Outpost"); var cs = w.Econ.St(camp.Id); w.Submit(p.Id, new CCheat("dock " + camp.Name)); Run(w, 0.5); p.Jobs.Clear();
    Contract? stake = null, assay = null; for (int k = 0; k < 60 && (stake == null || assay == null); k++) { cs.Board.Clear(); w.Econ.NextTick = w.Now; w.Tick(); stake ??= cs.Board.FirstOrDefault(c => c.Kind == "stake"); assay ??= cs.Board.FirstOrDefault(c => c.Kind == "assay" && c != stake && c.Site != stake?.Site); }
    Is(stake != null && assay != null, "no claim or assay posted"); foreach (var c in new[] { stake!, assay! }) { if (!cs.Board.Contains(c)) cs.Board.Add(c); w.Submit(p.Id, new CTrade("accept", c.Id)); w.Tick(); Is(p.Jobs.Contains(c), "not accepted: " + c.Title); }
    void Put(string place) { p.Seated = p.AtTerminal = false; p.SuitOn = true; p.Frame = place; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = new D3(30, 0, 30); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos, false)); }
    Is(!w.Done(p, stake!), "staked before going"); Put(stake!.Site); Run(w, 1.2); Is(stake.Qty == 0 && w.Done(p, stake), $"not staked: {p.Frame}");
    Put(assay!.Site); var def = w.PlaceDef(w.PlaceOf(assay.Site)!); p.Give("drill"); w.Ready(p, "drill");
    foreach (var f in def.Fixtures.Where(x => x.Kind == Fx.Ore && World.OreIds[x.Idx] == assay.Good))
    {
        if (assay.Got >= assay.Qty) break; var flat = new D3(f.Face.X, 0, f.Face.Z).Norm(); p.Pos = f.Box.Center + flat * 1.1; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); var aim = f.Box.Center - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y);
        for (int k = 0; k < 8 && assay.Got < assay.Qty && w.Look(p)?.Key == f.Id; k++) Hold(w, p, 2.6);
    }
    Is(assay.Got >= assay.Qty && w.Done(p, assay), $"dug {assay.Got} of {assay.Qty} {assay.Good}, have {p.Bag.GetValueOrDefault(assay.Good)}");
    w.Submit(p.Id, new CCheat("dock " + camp.Name)); Run(w, 0.5); p.Frame = w.Ships.First(x => x.Owner == p.Id).Id; p.Pos = new(0, 0.05, -3); Run(w, 0.2); int cr = p.Credits, ore = p.Bag.GetValueOrDefault(assay.Good);
    foreach (var c in new[] { stake, assay }) { w.Submit(p.Id, new CTrade("deliver", c.Id)); w.Tick(); } Is(p.Jobs.Count == 0 && p.Credits == cr + stake.Pay + assay.Pay && p.Bag.GetValueOrDefault(assay.Good) == ore - assay.Qty, $"paid {p.Credits - cr} of {stake.Pay + assay.Pay}; {p.Jobs.Count} left");
});
T("cities: on worlds with air, the capital the biggest, on dry land, the port on its flat clear of buildings, and the same buildings every time", () =>
{
    int n = 0, big = 0;
    for (ulong seed = 0; seed < 40; seed++)
    {
        var sys = StarSystem.Generate(seed); var cs = sys.Cities; if (cs.Count == 0) continue; Is(cs[0].Pop >= cs.Skip(1).Select(c => c.Pop).DefaultIfEmpty(0).Max(), $"seed {seed}: the capital is not the biggest");
        foreach (var c in cs)
        {
            n++; if (c.Pop > 1e6) big++; var b = sys.Bodies[c.Body]; var t = b.Land; Is(b.Landable && b.SurfaceP > 0 && !Air.Giant(b), $"{c.Name} on {b.Name}, a world without air");
            Is(t.Height(c.C) > t.Sea && t.Urban(c.C) > 0.5, $"{c.Name}: its heart {t.Height(c.C) - t.Sea:0} m over the sea, {t.Urban(c.C):0.00} built up");
            var site = sys.Sites.Single(x => x.Id == c.Id && x.Type == "City" && x.Ground != ""); Is(sys.CityOf(site.Id) == c, "its port");
            var port = c.Dir(City.PortX, c.PortZ); Is(t.BuildingAt(port, 0) == double.NegativeInfinity && t.BuildingAt(c.Dir(City.PortX + 60, c.PortZ + 60), 0) == double.NegativeInfinity, $"{c.Name}: a building on the port");
            {   // the port's own streets: its footprint is clear of every street, and from its street door the way runs over the forecourt and down the avenue to the streets round its grounds
                bool clear = true; for (double x = -21.4; x <= 48.6; x += 2) for (double z = -67.6; z <= 67.6; z += 2) if (Terrain.Lay(c, City.PortX + x, c.PortZ + z).into < 0) clear = false;
                var (_, _, gz0, _) = c.Grounds; bool way = Terrain.Lay(c, 0, c.PortZ + StructureDef.PtS - 6).kind == 2; for (double z = c.PortZ + StructureDef.PtS - 6; z > gz0 - 20; z -= 2) { var (into, kind) = Terrain.Lay(c, 0, z); if (kind != 2 && into >= 0) way = false; }
                Is(clear && way, $"{c.Name}: the port's streets (footprint clear {clear}, a way from the door {way})");
            }
            var r = new Rng(seed * 31 + (ulong)c.Body); int built = 0;
            for (int k = 0; k < 60; k++)
            {
                double x = r.Range(-c.Reach, c.Reach), z = r.Range(-c.Reach, c.Reach); var (i, j) = Terrain.BlockOf(x, z); var a = t.Block(c, i, j); built += a.Length;
                foreach (var q in a) { var d = c.Dir(q.X, q.Z); Is(t.Height(d) > t.Sea - 1 && q.High > 3 && q.Top > t.Height(d), $"{c.Name}: a {Terrain.Kinds[q.Kind]} {q.High:0} m high, {t.Height(d) - t.Sea:0.0} m over the sea"); var (bx0, bx1, bz0, bz1) = Terrain.BlockAt(i, j); Is(q.X - q.A >= bx0 - 1 && q.X + q.A <= bx1 + 1 || q.Kind == 6 || t.ArcologyAt(c, i, j) is { } arc && q.Base >= arc.Deck - 0.01, $"{c.Name}: a building out in the street"); }
            }
            var fresh = StarSystem.Generate(seed).Cities.First(x => x.Id == c.Id); for (int k = 0; k < 20; k++) { double x = r.Range(-c.Reach, c.Reach), z = r.Range(-c.Reach, c.Reach); var (i, j) = Terrain.BlockOf(x, z); Is(t.Block(c, i, j).SequenceEqual(fresh.Land.Block(fresh, i, j)), $"{c.Name}: block {i},{j} differs"); }
            Is(c.Sealed || built > 0, $"{c.Name}: nothing built in 60 blocks");
            for (long i = -40; i < 40; i++) for (long j = -40; j < 40; j++) if (t.ArcologyAt(c, i, j) is { } ar && i == ar.I && j == ar.J) for (int k = 1; k < Terrain.ArcSpan; k++) Is(Terrain.LineW(ar.I + k) < Terrain.Avenue && Terrain.LineW(ar.J + k) < Terrain.Avenue, $"{c.Name}: an avenue, and the flyers' lanes over it, under the arcology at {ar.I}, {ar.J}");
        }
    }
    Console.WriteLine($"        {n} cities in 40 systems, {big} of over a million"); Is(n >= 30 && big > 3, $"{n} cities, {big} big");
});
T("cities: a port posts couriers and pickups; a courier's parcel is handed over on taking the job and paid for at the door, not before; a pickup is collected at the door and paid for at the port", () =>
{
    var w = World.Create(5, "T", false, true); var p = w.Players[0]; var c = w.Sys.Cities[0]; var t = c.Land; var port = w.Sys.Sites.First(x => x.Id == c.Id); var ps = w.Econ.St(port.Id); w.Submit(p.Id, new CCheat("dock " + port.Name)); Run(w, 0.5); p.Jobs.Clear();
    Contract? job = null; for (int k = 0; k < 80 && job == null; k++) { ps.Board.Clear(); w.Econ.NextTick = w.Now; w.Tick(); job = ps.Board.FirstOrDefault(x => x.Kind == "courier"); }
    Is(job != null, "no courier posted"); var (_, x, z) = w.Door(job!)!.Value; double far = Math.Sqrt((x - City.PortX) * (x - City.PortX) + (z - c.PortZ) * (z - c.PortZ)); Console.WriteLine($"        {job!.Title}: {job.Pay} cr, {job.Limit / 60:0} min");
    Is(far >= World.CourierNear - 1 && far <= World.CourierFar + 1 && System.Text.RegularExpressions.Regex.IsMatch(job.Title, @"to \d+ \w+ (Street|Avenue|Way|Boulevard),"), $"{far:0} m from the port: {job.Title}");
    Is(new[] { (2.0, 0.0), (-2.0, 0.0), (0.0, 2.0), (0.0, -2.0) }.Any(o => t.BuildingAt(c.Dir(x + o.Item1, z + o.Item2), 0) > double.NegativeInfinity), "no building behind the door");
    w.Submit(p.Id, new CTrade("accept", job.Id)); w.Tick(); Is(p.Jobs.Contains(job) && p.Has("parcel"), "not taken, or no parcel"); int cr = p.Credits;
    w.Submit(p.Id, new CTrade("deliver", job.Id)); w.Tick(); Is(p.Jobs.Contains(job) && p.Credits == cr, "paid at the port's desk");
    void Put(double a, double b) { var id = c.Frame(a, b); var g = w.Spot(id)!; var n = c.Dir(a, b); p.Seated = p.AtTerminal = false; p.SuitOn = true; p.Frame = id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = g.Rot.Inv() * (n * (t.R + t.Height(n) + 0.1) - g.Origin); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); }
    double ox = Math.Abs(x - Math.Round(x / StarSystem.CityPitch) * StarSystem.CityPitch) < Math.Abs(z - Math.Round(z / StarSystem.CityPitch) * StarSystem.CityPitch) ? 1 : 0;   /* the street runs along z when the door faces a line of x */
    Put(x + (1 - ox) * 25, z + ox * 25); Run(w, 1.5); Is(p.Jobs.Contains(job), "delivered from 25 m away"); Is(w.Job(p)!.Contains(c.Address(x, z)) && w.Job(p)!.Contains(" m "), "the objective: " + w.Job(p));
    Put(x + (1 - ox) * 2, z + ox * 2); Run(w, 1.5); Is(!p.Jobs.Contains(job) && !p.Has("parcel") && p.Credits == cr + job.Pay, $"not delivered at the door: {p.Credits - cr} paid, frame {p.Frame}");
    Contract? up = null; for (int k = 0; k < 120 && up == null; k++) { ps.Board.Clear(); w.Econ.NextTick = w.Now; w.Tick(); up = ps.Board.FirstOrDefault(x => x.Kind == "pickup"); }
    Is(up != null, "no pickup posted"); Console.WriteLine($"        {up!.Title}: {up.Pay} cr"); w.Submit(p.Id, new CCheat("dock " + port.Name)); Run(w, 0.5); w.Submit(p.Id, new CTrade("accept", up.Id)); w.Tick(); Is(p.Jobs.Contains(up) && !p.Has("parcel") && !w.Done(p, up), "taken with a parcel already");
    var (_, ux, uz) = w.Door(up)!.Value; Put(ux, uz); Run(w, 1.5); Is(up.Got == 1 && p.Has("parcel") && w.Done(p, up), "not collected at the door");
    w.Submit(p.Id, new CCheat("dock " + port.Name)); Run(w, 0.5); p.Frame = w.Ships.First(x => x.Owner == p.Id).Id; p.Pos = new(0, 0.05, -3); Run(w, 0.2); cr = p.Credits; w.Submit(p.Id, new CTrade("deliver", up.Id)); w.Tick();
    Is(!p.Jobs.Contains(up) && !p.Has("parcel") && p.Credits == cr + up.Pay && w.Econ.St(port.Id).Stock.GetValueOrDefault("parcel") == 0, $"not paid at the desk: {p.Credits - cr}");
});
T("cities: walking into a building stops at its wall; a ship let down over a tower comes to rest on its roof", () =>
{
    var w = World.Create(5, "T", false, true); var p = w.Players[0]; var s = w.Ships.First(x => x.Owner == p.Id); var c = w.Sys.Cities[0]; var t = c.Land; var bs = new List<Building>(); t.BuildingsNear(c, 0, -900, 600, bs);
    var tw = bs.Where(b => b.Kind is 0 or 1 && b.High > 40).OrderBy(b => Math.Abs(b.X) + Math.Abs(b.Z + 900)).First(); var id = c.Frame(tw.X, tw.Z + tw.B + 6); var g = w.Spot(id)!;
    D3 L(double a, double b, double up) { var n = c.Dir(a, b); return g.Rot.Inv() * (n * (t.R + t.Height(n) + up) - g.Origin); }
    s.Dock = DockState.Free; s.DockedAt = ""; s.Pos = w.BodyNow[c.Body] + w.BodyRot(c.Body, w.Now) * (c.C * (t.R + 6000)); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); s.Safe = true;
    p.Frame = id; p.Seated = false; p.SuitOn = true; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = L(tw.X, tw.Z + tw.B + 6, 0); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); var wall = L(tw.X, tw.Z, 0); p.Rot = Quat.Look(new D3(wall.X - p.Pos.X, 0, wall.Z - p.Pos.Z), D3.Up); p.Pitch = 0; Run(w, 0.3);
    for (int k = 0; k < 60 * 6; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); }
    var box = w.BuildingBox(p.Frame, c, tw); Is(!box.Grow(0.2).Has(p.Pos + new D3(0, 1, 0)) && (p.Pos - L(tw.X, tw.Z + tw.B, 0)).With(1, 0).Length < 2.5, $"walked to {(p.Pos - L(tw.X, tw.Z + tw.B, 0)).With(1, 0).Length:0.0} m from the wall, frame {p.Frame}");
    p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; var roof = c.Dir(tw.X, tw.Z); s.Pos = w.BodyNow[c.Body] + w.BodyRot(c.Body, w.Now) * (roof * (t.R + tw.Top + 40)); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); s.Rot = Quat.Look(w.BodyRot(c.Body, w.Now) * c.Z, (s.Pos - w.BodyNow[c.Body]).Norm());
    for (int k = 0; k < 60 * 25; k++) { w.Submit(p.Id, new CInput(new() { Y = -0.3 })); w.Tick(); }
    double over = (s.Pos - w.BodyNow[c.Body]).Length - t.R - t.Height(w.BodyRot(c.Body, w.Now).Inv() * (s.Pos - w.BodyNow[c.Body]).Norm()); Console.WriteLine($"        walked up to a {Terrain.Kinds[tw.Kind]} {tw.High:0} m high; the ship rests {over - tw.High:0.0} m over its roof, hull {s.Hull:0}");
    Is(over > tw.High - 3 && over < tw.High + 25, $"the ship is {over:0} m over the ground by a {tw.High:0} m building");
});
T("cities: the set-down autopilot over the middle of a city flies over the roofs and comes down in a street or a yard, not on a roof", () =>
{
    const ulong seed = 5; var w = World.Create(seed, "T", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("newship pelican")); w.Tick(); var s = w.Ships.First(x => x.Owner == p.Id); var c = w.Sys.Cities[0]; var t = c.Land; var rot = w.BodyRot(c.Body, w.Now);
    s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; var near = new List<Building>(); t.BuildingsNear(c, 150, -c.Reach * 0.15, 250, near); var top = near.Where(b => b.Kind != 6).MaxBy(b => b.High); var n0 = c.Dir(top.X, top.Z); s.Pos = w.BodyNow[c.Body] + rot * (n0 * (t.R + top.Top + 120)); s.Vel = s.RefVel = w.SurfaceVel(c.Body, s.Pos, w.Now); s.Rot = Quat.Look(rot * c.Z, (s.Pos - w.BodyNow[c.Body]).Norm()); s.Safe = true;
    p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; s.Assist = true; s.Throttle = 0; s.Systems(0.1, w.Now, false); w.Moved(s); w.Tick(); w.SetAutopilot(s, 4); double low = 1e9; int k = 0;
    for (; k < 60 * 240 && !s.Landed; k++) { w.Tick(); var n = w.BodyRot(c.Body, w.Now).Inv() * (s.Pos - w.BodyNow[c.Body]).Norm(); double roof = t.BuildingAt(n, 0); if (roof > double.NegativeInfinity) low = Math.Min(low, (s.Pos - w.BodyNow[c.Body]).Length - t.R - roof); }
    var nd = w.BodyRot(c.Body, w.Now).Inv() * (s.Pos - w.BodyNow[c.Body]).Norm(); Console.WriteLine($"        {s.Log[^2].Split("  ")[1]}; down in {k / 60.0:0} s, {t.Urban(nd):0.00} built up there, never nearer than {low:0} m over a roof, hull {s.Hull:0}");
    Is(s.Landed && t.BuildingAt(nd, 4) == double.NegativeInfinity && s.Hull > 99 && low > 5, $"landed {s.Landed}, on a roof {t.BuildingAt(nd, 4) > double.NegativeInfinity}, hull {s.Hull:0}, {low:0} m");
});
T("rovers: out of the hold of a landed ship, driven across the ground, out of the seat and back in, and loaded again", () =>
{
    var w = Landed(out var s, out var b, out var p); s.Cargo["rover"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
    w.Submit(p.Id, new CItem("take", "rover")); w.Tick(); Is(w.Rovers.Count == 1 && !s.Cargo.ContainsKey("rover"), $"not out: {w.Rovers.Count} rovers, {s.Cargo.GetValueOrDefault("rover")} in the hold"); var v = w.Rovers[0];
    D3 World_(Player q) { var (fp, _, fr, _) = w.FramePose(q.Frame); return fp + fr * q.Pos; } D3 OnGround(Player q) => w.BodyRot(b.Id, w.Now).Inv() * (World_(q) - w.BodyNow[b.Id]); D3 Local(D3 wp) => s.Rot.Inv() * (wp - s.Pos);
    var (vp, _) = w.RoverPose(v); Is((vp - s.Pos).Length < 25 && !s.Def.Envelope.Grow(1).Has(Local(vp)) && Math.Abs(v.Pos.Y - w.Floor(v.Frame, v.Pos)) < 0.3, $"set down {(vp - s.Pos).Length:0.0} m from her, {v.Pos.Y - w.Floor(v.Frame, v.Pos):0.00} over the ground");
    void Face(D3 wp) { var (fp, _, fr, _) = w.FramePose(p.Frame); var aim = fr.Inv() * (wp - fp) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); }
    void Beside() { var (fp, _, fr, _) = w.FramePose(v.Frame); p.Frame = v.Frame; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = v.Pos + v.Rot * new D3(-2.4, 0, 0); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); Face(w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 0.8, 0)); }
    Beside(); Is(w.Look(p)?.Key == "rover" + v.Id, $"does not see the rover: {w.Look(p)?.Key} {w.Look(p)?.Name}"); Hold(w, p, 0.2); Is(p.Rides == v.Id && v.Rider == p.Id && !p.Walking, "not in the seat");
    var a = OnGround(p); double sunk = 0; int air = 0; for (int k = 0; k < 60 * 12; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); var hf = (p.Rot * D3.Forward).With(1, 0).Norm(); var hx = hf.Cross(D3.Up); double wh = 0; foreach (var x in new[] { -0.85, 0.85 }) foreach (var z in new[] { -1.2, 1.2 }) wh += w.Floor(p.Frame, p.Pos + hf * z + hx * x) / 4; sunk = Math.Min(sunk, p.Pos.Y - wh); if (p.Grounded == 0) air++; } double run = (OnGround(p) - a).Length, sp = p.Vel.Length;
    Console.WriteLine($"        {run:0} m in 12 s on {b.Name} ({b.SurfaceG:0.00} m/s²), {sp:0.0} m/s, {air / 60.0:0.0} s off the ground, battery {v.Battery:0.0}%");
    bool brink = w.RoverAhead(p) == "slope" && (p.Rot * D3.Forward).Y < -0.6; if (brink) Console.WriteLine("        stopped at the brink of a crater wall too steep to climb back up");   /* this line meets one on this moon */ Is(run > 40 && (sp > 5 || brink) && sunk > -0.1 && (p.Rot * D3.Up).Y > 0.7, $"drove {run:0.0} m, {sp:0.0} m/s, sank {sunk:0.00} m, up {(p.Rot * D3.Up).Y:0.00}");
    var h0 = (p.Rot * D3.Forward).With(1, 0).Norm(); var hw = w.FramePose(p.Frame).rot * h0; for (int k = 0; k < 60 * 5; k++) { w.Submit(p.Id, new CInput(new() { Z = -1, X = 1 })); w.Tick(); } var hw1 = w.FramePose(p.Frame).rot * (p.Rot * D3.Forward); double turn = Math.Acos(Math.Clamp(hw.Dot(hw1.Norm()), -1, 1)) * 180 / Math.PI; Is(turn > 30, $"turned {turn:0}°");
    int t = 0; for (; t < 60 * 30 && p.Vel.With(1, 0).Length > 0.05; t++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } Is(p.Vel.With(1, 0).Length <= 0.05 && p.Grounded > 0 && Math.Abs(p.Pos.Y - w.Floor(p.Frame, p.Pos)) < 0.1, $"still going {p.Vel.Length:0.0} m/s, {p.Pos.Y - w.Floor(p.Frame, p.Pos):0.00} over the ground"); Console.WriteLine($"        stopped in {t / 60.0:0.0} s");
    w.Submit(p.Id, new CInput(default)); w.Tick(); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.5); Is(p.Rides == "" && v.Rider == "" && p.Walking && Math.Abs(p.Pos.Y - w.Floor(p.Frame, p.Pos)) < 0.1, $"not out of the seat: rides {p.Rides}, walking {p.Walking}");
    Is(World.Load(w.Save()).Rovers.Count == 1, "not saved");
    // into the ship: she stops it short of her hull
    var gp = w.FramePose(s.LandedAt); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var at = gp.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 12) - gp.pos); v.Frame = s.LandedAt; v.Pos = at.With(1, w.Floor(v.Frame, at)); v.Rot = Quat.Look((gp.rot.Inv() * -side).With(1, 0).Norm(), D3.Up);
    Beside(); Hold(w, p, 0.2); Is(p.Rides == v.Id, "not back in"); double least = 99; for (int k = 0; k < 60 * 12; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); var l = Local(World_(p) + w.FramePose(p.Frame).rot * (p.Rot * new D3(0, 0.75, -1.3))); least = Math.Min(least, (l - s.Def.Envelope.Closest(l)).Length); }
    Is(least > 0.3, $"drove into her: {least:0.00} m"); for (int k = 0; k < 120; k++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.3);
    Beside(); Is(w.Look(p) is { Alt: var al } && al.Contains("load"), $"no loading offered: {w.Look(p)}"); Alt(w, p); Is(s.Cargo.GetValueOrDefault("rover") == 1 && w.Rovers.Count == 0, $"not loaded: {s.Cargo.GetValueOrDefault("rover")}");
});
T("bases: kits set down on the ground join one base round its core; a battery charged by hand runs a cell charger; packed up again; kept in a save; idle while the owner is away", () =>
{
    var w = Landed(out var s, out var b, out var p); p.Seated = false; p.SuitOn = true; p.Slot = -1; var gp = w.FramePose(s.LandedAt); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var g0 = gp.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 14) - gp.pos);
    void Stand(D3 at, D3 face) { p.Frame = s.LandedAt; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = at.With(1, w.Floor(p.Frame, at)); p.Rot = Quat.Look(face.With(1, 0).Norm(), D3.Up); p.Pitch = 0; Run(w, 0.3); }
    void Look(D3 at) { var aim = at - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); w.Tick(); }
    void Alt() { w.Submit(p.Id, new CInput(new() { Alt = true })); w.Tick(); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }
    var fw = gp.rot.Inv() * side; fw = fw.With(1, 0).Norm(); var across = new D3(-fw.Z, 0, fw.X);
    Module? Put(string kit, D3 from) { int n = w.Modules.Count; for (int k = 0; k < 8 && w.Modules.Count == n; k++) { p.Load = new Drop { Big = kit, Items = new() { [kit] = 1 } }; Stand(from + across * (k * 3.0), fw); Alt(); } return w.Modules.Count > n ? w.Modules[^1] : null; }
    Is(w.Siting(p, "kit_battery").why == "" == false, "a battery set down with no base");
    var core = Put("kit_core", g0); Is(core != null && core.Kind == "core" && p.Load == null && core.Owner == p.Id, $"no core: {w.Modules.Count}, load {p.Load?.Big}");
    p.Load = new Drop { Big = "kit_battery", Items = new() { ["kit_battery"] = 1 } }; Stand(g0 + fw * 60, fw); Alt(); Is(w.Modules.Count == 1 && p.Load?.Big == "kit_battery", "set down 60 m away"); p.Load = null;
    var bat = Put("kit_battery", core!.Pos - fw * 1.5 + across * 3); var sol = Put("kit_solar", core.Pos - fw * 1.5 + across * 9); var chg = Put("kit_charger", core.Pos - fw * 1.5 - across * 4);
    Is(bat != null && sol != null && chg != null && w.BaseOf(core).Count == 4 && w.CoreOf(chg!) == core, $"base of {w.BaseOf(core).Count}");
    foreach (var m in w.Modules) foreach (var o in w.Modules) Is(m == o || !World.BoxOf(m).Hits(World.BoxOf(o)), $"{m.Kind} inside {o.Kind}");
    Stand(bat!.Pos + (World.BoxOf(bat).Center - bat.Pos).With(1, 0) + fw * 0, fw); var port = World.BoxOf(bat); 
    var pa = bat.Pos + (bat.Turn switch { 0 => new D3(0.7, 0.85, 0.57), 1 => new D3(0.57, 0.85, -0.7), 2 => new D3(-0.7, 0.85, -0.57), _ => new D3(-0.57, 0.85, 0.7) }); var outv = (pa - bat.Pos).With(1, 0); var nrm = bat.Turn switch { 0 => new D3(0, 0, 1), 1 => new D3(1, 0, 0), 2 => new D3(0, 0, -1), _ => new D3(-1, 0, 0) };
    Stand(pa + nrm * 1.2, -nrm); p.Give("icell", 2); w.Ready(p, "icell"); Look(pa); Is(w.Look(p) is { Use: "fit industrial cell" }, $"no cell offered: {w.Look(p)}");
    w.Submit(p.Id, new CInput(new() { Fire = true })); Run(w, 1.0); w.Submit(p.Id, new CInput(default)); Run(w, 0.1); var bs = w.BaseOf(core); Is(Math.Abs(w.Stored(bs).kwh - World.CellKwh) < 0.2 && p.Bag.GetValueOrDefault("icell") == 1, $"stored {w.Stored(bs).kwh:0.00} kWh, {p.Bag.GetValueOrDefault("icell")} cells");
    sol!.On = false; double was = w.Stored(bs).kwh; core.At -= 3600; w.RunBase(core); double used = was - w.Stored(bs).kwh; Is(Math.Abs(used - 2.1) < 0.05 && Math.Abs(chg!.Part - 1.95 / World.CellKwh) < 0.01, $"used {used:0.00} kWh, charger at {chg.Part:0.00}");
    for (int h = 0; h < 2; h++) { core.At -= 3600; w.RunBase(core); } Is(w.Stored(bs).kwh < 1e-6 && chg.Part < 1 && core.Draw < 2, $"ran dry wrong: {w.Stored(bs).kwh:0.00}, part {chg.Part:0.00}, draw {core.Draw:0.00}");
    sol.On = true; double sun = Math.Max(0, w.SunOver(b.Id, (w.Spot(core.Frame)!.Origin + w.Spot(core.Frame)!.Rot * core.Pos).Norm()).sin); core.At -= 1800; w.RunBase(core); Console.WriteLine($"        sun {sun:0.00}: {core.Gen:0.00} kW in, {core.Draw:0.00} out, {w.Stored(bs).kwh:0.00} kWh");
    Is(Math.Abs(core.Gen - 4.5 * sun) < 0.01, $"solar gave {core.Gen:0.00} kW at sun {sun:0.00}");
    var save = w.Save(); var w2 = World.Load(save); Is(w2.Modules.Count == 4 && w2.Modules.Select(m => m.Kind).OrderBy(k => k).SequenceEqual(w.Modules.Select(m => m.Kind).OrderBy(k => k)) && w2.NextModule == w.NextModule, "not saved");
    w.Connect(p, false); double off = w.Stored(bs).kwh; double part = chg.Part; core.At -= 7200; Run(w, 61); w.Connect(p, true); Run(w, 61); Is(Math.Abs(w.Stored(bs).kwh - off) < 0.2 && Math.Abs(chg.Part - part) < 0.05, $"ran while away: {off:0.00} -> {w.Stored(bs).kwh:0.00}");
    chg.Cells = 0; var ca = chg.Pos + (chg.Turn switch { 0 => new D3(0, 0.3, 0.47), 1 => new D3(0.47, 0.3, 0), 2 => new D3(0, 0.3, -0.47), _ => new D3(-0.47, 0.3, 0) }); var cn = chg.Turn switch { 0 => new D3(0, 0, 1), 1 => new D3(1, 0, 0), 2 => new D3(0, 0, -1), _ => new D3(-1, 0, 0) };
    p.Slot = -1; Stand(ca + cn * 1.1, -cn); Look(ca); Is(w.Look(p) is { Use: "pack up" }, $"no pack up: {w.Look(p)}"); Hold(w, p, 3.2); Is(p.Load?.Big == "kit_charger" && !w.Modules.Contains(chg), $"not packed: {p.Load?.Big}");
    var cp = core.Pos + (core.Turn switch { 0 => new D3(0.45, 0.35, 0.74), 1 => new D3(0.74, 0.35, -0.45), 2 => new D3(-0.45, 0.35, -0.74), _ => new D3(-0.74, 0.35, 0.45) }); var cnn = core.Turn switch { 0 => new D3(0, 0, 1), 1 => new D3(1, 0, 0), 2 => new D3(0, 0, -1), _ => new D3(-1, 0, 0) };
    p.Load = null; Stand(cp + cnn * 1.1, -cnn); Look(cp); Is(w.Look(p) is { Use: "" } l && l.Alt.Contains("other modules"), $"core packs up with modules round it: {w.Look(p)}");
});
T("bases: an extractor within 30 m of a base runs from its power and needs no cell; one further off does not", () =>
{
    var w = Landed(out var s, out var b, out var p); var g = w.Spot(s.LandedAt)!; var pl = w.PlacesNear(b.Id, g.Origin.Norm(), 40000).First(x => x.Kind == "outcrop" && w.FrameDef(x.Id).Fixtures.Count(f => f.Kind == Fx.Ore) >= 2);
    Is(World.IsGround(pl.Id), "a place is not a ground frame: " + pl.Id); var seams = w.FrameDef(pl.Id).Fixtures.Where(f => f.Kind == Fx.Ore).ToList(); var f0 = seams[0]; var far = seams.Skip(1).OrderByDescending(f => (f.Box.Center - f0.Box.Center).Length).First();
    Rig Rig_(Fixture f) { var r = new Rig { Id = w.Rigs.Count + 1, Owner = p.Id, OwnerName = p.Name, Site = pl.Id, Seam = f.Id, Kind = f.Idx, At = w.Now }; w.Rigs.Add(r); return r; }
    var r0 = Rig_(f0); var r1 = Rig_(far); var at = f0.Box.Center + new D3(6, 0, 6); at = at.With(1, w.Floor(pl.Id, at));
    var core = new Module { Id = w.NextModule++, Kind = "core", Owner = p.Id, OwnerName = p.Name, Frame = pl.Id, Pos = at, At = w.Now - 600 }; var bat = new Module { Id = w.NextModule++, Kind = "battery", Owner = p.Id, OwnerName = p.Name, Frame = pl.Id, Pos = at + new D3(3, 0, 0), Charge = 40 }; w.Modules.Add(core); w.Modules.Add(bat);
    double dfar = w.Modules.Min(m => (m.Pos - far.Box.Center).Length); w.RunBase(core); var bs = w.BaseOf(core); Console.WriteLine($"        {pl.Name}: near seam fed to {r0.Power / 3600:0.0} h, far one ({dfar:0} m off) {r1.Power / 3600:0.0} h, base left {w.Stored(bs).kwh:0.0} kWh");
    Is(r0.Power > World.CellLife * 0.99 && w.Read(r0).State == RigState.Running, $"near extractor not fed: {r0.Power:0} s, {w.Read(r0).State}"); Is(dfar <= World.RigReach || r1.Power == 0, "far extractor fed");
    int fed = r1.Power > 0 ? 2 : 1; Is(Math.Abs(w.Stored(bs).kwh - (40 - fed * World.CellKwh - 0.1 * 600 / 3600)) < 0.05, $"base paid {40 - w.Stored(bs).kwh:0.00} kWh for {fed}");
    bat.Charge = 5; core.Charge = 0; r0.Power = 0; core.At = w.Now - 60; w.RunBase(core); Is(r0.Power == 0 && w.Stored(w.BaseOf(core)).kwh > 4.9, $"a base under a tenth fed its extractors: {w.Stored(w.BaseOf(core)).kwh:0.00} kWh left, extractor {r0.Power:0} s");
    bat.Charge = 20; r0.Power = 0; core.At = w.Now - 60; w.RunBase(core); Is(r0.Power > 0 && w.Stored(w.BaseOf(core)).kwh >= 0.1 * 68 - 0.01, $"kept less than a tenth: {w.Stored(w.BaseOf(core)).kwh:0.00} kWh left, extractor {r0.Power:0} s");
});
T("bases: a reactor carries a base through the night on a rod that lasts weeks; an ore silo's conveyors empty the extractors it feeds; a refinery makes goods of the ore; a greenhouse grows greens and air from water; a pad's freight hand sells the goods and brings a rod", () =>
{
    var w = Landed(out var s, out var b, out var p); var g = w.Spot(s.LandedAt)!; var pl = w.PlacesNear(b.Id, g.Origin.Norm(), 40000).First(x => x.Kind == "outcrop" && w.FrameDef(x.Id).Fixtures.Any(f => f.Kind == Fx.Ore));
    var f0 = w.FrameDef(pl.Id).Fixtures.First(f => f.Kind == Fx.Ore); var r0 = new Rig { Id = w.Rigs.Count + 1, Owner = p.Id, OwnerName = p.Name, Site = pl.Id, Seam = f0.Id, Kind = f0.Idx, At = w.Now }; w.Rigs.Add(r0);
    Module M(string k, D3 off) { var at = f0.Box.Center + new D3(6, 0, 6) + off; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = pl.Id, Pos = at.With(1, w.Floor(pl.Id, at)), At = w.Now }; w.Modules.Add(m); return m; }
    var core = M("core", D3.Zero); var bat = M("battery", new(3, 0, 0)); var re = M("reactor", new(0, 0, 4)); var si = M("silo", new(-4, 0, 0)); var gh = M("greenhouse", new(-4, 0, 5)); var me = M("melter", new(4, 0, 5)); var tk = M("tanks", new(7, 0, 0)); var rf = M("refinery", new(-8, 0, 0)); var bs = w.BaseOf(core);
    Is(bs.Count == 8, $"base of {bs.Count}"); core.Charge = 0; bat.Charge = 0; me.Water = 30;
    for (int h = 0; h < 6; h++) { w.Now += 3600; w.RunBase(core); } Is(w.Stored(bs).kwh < 0.01 || bs.Sum(m => m.Def.Sun) > 0, "power from nowhere");
    Is(gh.Crop == 0 && w.Read(r0).Power == 0, $"an unpowered base worked: crop {gh.Crop:0.0}, extractor {r0.Power:0}");
    re.Fuel = World.RodLife; for (int h = 0; h < 12; h++) { w.Now += 3600; w.RunBase(core); } double full = re.Fuel; for (int h = 0; h < 6; h++) { w.Now += 3600; w.RunBase(core); }
    double used = full - re.Fuel; Console.WriteLine($"        18 h on the reactor, the last 6 counted: store {w.Stored(bs).kwh:0.0} of {w.Stored(bs).max:0} kWh, rod burnt {used / 3600:0.0} full-power hours, greens {gh.Crop:0.0}, water {me.Water:0.0} kg, air {tk.Air:0.0} m³, silo {si.Ore.Values.Sum()} ore, extractor holds {r0.Cans.Sum()}, refinery made {string.Join(", ", rf.Bin.Select(kv => $"{kv.Value} {kv.Key}"))}");
    Is(w.Stored(bs).kwh > w.Stored(bs).max * 0.95, "the reactor did not fill the store"); Is(used > 0 && used < 6 * 3600 * 0.6, $"the rod burnt {used / 3600:0.0} h at full power in 6 h: it should follow the load");
    Is(gh.Crop > 2 && tk.Air > 5 && me.Water < 30, $"greenhouse: {gh.Crop:0.0} greens, {tk.Air:0.0} m³, {me.Water:0.0} kg water"); Is(rf.Bin.Values.Sum() > 0, "the refinery made nothing"); Is(si.Ore.Values.Sum() + rf.Bin.Values.Sum() > 0 && r0.Cans.Sum() == 0, $"the silo took nothing: {si.Ore.Values.Sum()}, extractor {r0.Cans.Sum()}");
    si.Ore["ferrite"] = si.Ore.GetValueOrDefault("ferrite") + 10;   /* the refinery keeps up with one extractor, so the silo may stand empty */
    int ore = si.Ore.Values.Sum(); var id = si.Ore.Keys.First(); int had = p.Bag.GetValueOrDefault(id); var chute = World.Turned(si, new D3(0, 0.95, 1.12)); var stand = si.Pos + World.Turned(si, new D3(0, 0, 2.0)); p.Seated = false; p.Frame = pl.Id; p.Walking = true; p.Vel = D3.Zero; p.Up = D3.Up; p.Pos = stand.With(1, w.Floor(pl.Id, stand)); p.Slot = -1; var aim = si.Pos + chute - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); w.Tick();
    Is(w.Look(p) is { Use: "empty into your pack" }, $"chute: {w.Look(p)}"); Hold(w, p, 0.7); Is(p.Bag.GetValueOrDefault(id) > had && si.Ore.Values.Sum() < ore, $"took nothing from the silo: {p.Bag.GetValueOrDefault(id) - had}");
    int made = rf.Bin.Values.Sum(); var gd = rf.Bin.Keys.First(); int hadg = p.Bag.GetValueOrDefault(gd); var bin = World.Turned(rf, new D3(0.8, 0.8, 1.02)); stand = rf.Pos + World.Turned(rf, new D3(0.8, 0, 2.0)); p.Pos = stand.With(1, w.Floor(pl.Id, stand)); aim = rf.Pos + bin - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); w.Tick();
    Is(w.Look(p) is { Use: "take what it made" }, $"bin: {w.Look(p)}"); Hold(w, p, 0.7); Is(p.Bag.GetValueOrDefault(gd) > hadg, "took nothing from the refinery");
    var pad = M("pad", new(0, 0, -9)); Is(w.BaseOf(core).Contains(pad), "the pad is not in the base"); rf.Bin.Clear(); rf.Bin["steel"] = 10; si.Ore.Clear(); re.Fuel = 86400; p.Credits = 10000; pad.Part = World.FreightHours - 0.01; var offer = w.FreightOffer("steel", 10); var rod = w.FreightPrice("fuelrod", 1); w.Now += 60; w.RunBase(core);
    int want = 10000 + (offer?.pay ?? (int)(46 * World.FreightSells * 10)) - rod.cost; Console.WriteLine($"        the freight hand: credits {p.Credits} (want {want}), rod {re.Fuel / 86400:0.0} days, bin {rf.Bin.Values.Sum()}");
    Is(rf.Bin.Count == 0 && re.Fuel > World.RodLife && p.Credits == want, "the freight hand did not call as it should");
});
T("bases: modules wear as the base runs and work worse past half worn; spare parts mend one by hand; a drone keeps the base mended with the refinery's steel", () =>
{
    var w = Landed(out var s, out var b, out var p); var f = s.LandedAt; var g0 = w.FramePose(f); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var c = g0.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 14) - g0.pos); c = c.With(1, 0);
    Module M(string k, D3 off) { var at = c + off; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = f, Pos = at.With(1, w.Floor(f, at)), At = w.Now }; w.Modules.Add(m); return m; }
    var core = M("core", D3.Zero); var so = M("solar", new(4, 0, 0)); var bat = M("battery", new(-4, 0, 0)); bat.Charge = 30; var bs = w.BaseOf(core);
    for (int d = 0; d < 5 * 24; d++) { w.Now += 3600; w.RunBase(core); } Is(Math.Abs(so.Wear - 0.1) < 0.002, $"wear after 5 days {so.Wear:0.000}"); so.Wear = 0.8; Console.WriteLine($"        wear 0.8: solar works at {World.Eff(so) * 100:0}%");
    Is(World.Eff(so) < 0.6, $"wear {so.Wear:0.00}");
    double sun = w.Spot(f) is { } g ? Math.Max(0, w.SunOver(g.Body, (g.Origin + g.Rot * so.Pos).Norm()).sin) : 0; core.At = w.Now - 60; w.RunBase(core); Is(sun <= 0 || Math.Abs(core.Gen - so.Def.Sun * sun * World.Eff(so)) < 0.01, $"a worn array gave {core.Gen:0.00} kW of {so.Def.Sun * sun:0.00}");
    p.Seated = false; p.Frame = f; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Give("parts", 1);
    var stand = so.Pos + World.Turned(so, new D3(0, 0, 2.2)); p.Pos = stand.With(1, w.Floor(f, stand)); w.Ready(p, "parts"); var aim = so.Pos + new D3(0, 1.2, 0) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); w.Tick();
    Is(w.Look(p) is { Use: "mend with spare parts" }, $"mend: {w.Look(p)}, in hand {p.InHand}"); Hold(w, p, 2.2); Is(so.Wear < 0.35 && !p.Has("parts"), $"not mended by hand: {so.Wear:0.00}");
    var dr = M("drone", new(0, 0, 4)); var rf = M("refinery", new(0, 0, -5)); rf.On = false; rf.Bin["steel"] = 10; foreach (var m in w.BaseOf(core)) m.Wear = 0.6; bat.Charge = 30; var re = M("reactor", new(-4, 0, 5)); re.Fuel = World.RodLife; re.Wear = 0.6;
    for (int h = 0; h < 48; h++) { w.Now += 3600; w.RunBase(core); } var all = w.BaseOf(core); Console.WriteLine($"        48 h with a drone: wear {string.Join(" ", all.Select(m => $"{m.Kind} {m.Wear:0.00}"))}; steel left {rf.Bin.GetValueOrDefault("steel")}");
    Is(all.Sum(m => m.Wear) < 0.6 * all.Count - 0.6, "the drone mended too little"); Is(rf.Bin.GetValueOrDefault("steel") is > 0 and < 10, "the drone used no steel, or all of it");
});
T("bases: a base computer's stock firmware reads the base and switches its modules from the prompt; a program of your own flashed over it runs the base", () =>
{
    var w = Landed(out var s, out var b, out var p); var f = s.LandedAt; var g0 = w.FramePose(f); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var c = (g0.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 14) - g0.pos)).With(1, 0);
    Module M(string k, D3 off) { var at = c + off; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = f, Pos = at.With(1, w.Floor(f, at)), At = w.Now, Name = "Prompt base" }; w.Modules.Add(m); return m; }
    var core = M("core", D3.Zero); var bat = M("battery", new(4, 0, 0)); bat.Charge = 40; var so = M("solar", new(-4, 0, 0)); var pad = M("pad", new(0, 0, -9)); var pc = M("computer", new(0, 0, 4));
    p.Seated = false; p.Frame = f; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Slot = -1; var stand = pc.Pos + new D3(0, 0, 1.3); p.Pos = stand.With(1, w.Floor(f, stand)); var aim = pc.Pos + new D3(0, 1.16, 0.36) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); w.Tick();
    Is(w.Look(p) is { Use: "use the terminal" }, $"screen: {w.Look(p)}"); w.Submit(p.Id, new CInput(new() { Use = true })); w.Tick(); w.Submit(p.Id, new CInput(default)); Run(w, 0.5); Is(p.AtTerminal && w.TermOf(p) == pc.Comp, $"not at the terminal: {p.AtTerminal} {p.TermAt}");
    void Type(string t) { foreach (var ch in t) { w.Submit(p.Id, new CKey(ch)); w.Tick(); } Run(w, 0.6); }
    string Screen() => pc.Comp!.Term.Text();
    Type("stat\n"); Console.WriteLine("        " + Screen().Replace("\n", "\n        ")); Is(Screen().Contains("power") && Screen().Contains("kWh"), "no stat on the screen");
    int si = w.BaseOf(core).IndexOf(so); Type("mods\n"); Is(Screen().Contains("solar"), "mods lists no solar array"); Type($"off {si}\n"); Is(!so.On, $"off {si} left the array on"); Type($"on {si}\n"); Is(so.On, "on did not switch it back");
    Type("off 0\n"); Is(core.On, "the core was switched off"); Type("freight\n"); Is(pad.Part >= World.FreightHours, "freight did not call the freight hand");
    var src = "void main() { while (1) { if (in(256) < 500) out(896 + 2, 0); else out(896 + 2, 1); } }";   /* a program of the player's own: the array off while the store is under 50 kWh */
    w.Submit(p.Id, new CFlash(0, src, "lc")); w.Tick(); Run(w, 0.3); Is(!so.On, $"the player's program did not run: solar on {so.On}, screen {Screen()[^Math.Min(80, Screen().Length)..]}");
    w.Submit(p.Id, new CFlash(0, "", "stock")); w.Tick(); Run(w, 0.5); Type("ver\n"); Is(Screen().Contains("BaseCore"), "stock firmware not restored");
    bat.Charge = 0; core.Charge = 0; Run(w, 0.3); bool was = so.On; Type("on 2\n"); Is(so.On == was, "the computer ran without power");
});
T("bases: a hab fills from the base's tanks; in through its lock, breathing without a suit, and out again; its walls stand in the way; without power its air goes stale; you wake there when you die on its world", () =>
{
    var w = Landed(out var s, out var b, out var p); p.Seated = false; p.SuitOn = true; p.Slot = -1; var gp = w.FramePose(s.LandedAt); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var f = s.LandedAt;
    var fw = (gp.rot.Inv() * side).With(1, 0).Norm(); var c0 = gp.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 16) - gp.pos);
    Module M(string k, D3 at, int turn) { var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = f, Pos = at, Turn = turn, At = w.Now, Name = "Test base" }; var fb = World.BoxOf(m); double hi = double.MinValue; foreach (var (x, z) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1), (0, 0) }) hi = Math.Max(hi, w.Floor(f, at + new D3(x * fb.Size.X / 2, 0, z * fb.Size.Z / 2), false)); m.Pos = at.With(1, hi - 0.05); w.Modules.Add(m); return m; }
    var hab = M("hab", c0, 0); var core = M("core", c0 + new D3(6, 0, 0), 0); var bat = M("battery", c0 + new D3(6, 0, -4), 0); var tk = M("tanks", c0 + new D3(-6, 0, 0), 0); bat.Charge = 50; tk.Air = 200;
    Is(w.BaseOf(core).Count == 4, $"base of {w.BaseOf(core).Count}"); core.At -= 60; w.RunBase(core); Is(Math.Abs(World.RoomP(hab) - 1) < 0.01 && tk.Air < 200 - 40, $"room {World.RoomP(hab):0.00} atm, tanks {tk.Air:0}");
    D3 L(double x, double y, double z) => hab.Pos + new D3(x, y, z); void Stand(D3 at, D3 face) { p.Frame = f; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = at.With(1, w.Floor(f, at)); p.Rot = Quat.Look(face.With(1, 0).Norm(), D3.Up); p.Pitch = 0; Run(w, 0.2); }
    void Look(D3 at) { var aim = at - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); w.Tick(); }
    Stand(L(-3.8, 0, -1), new D3(1, 0, 0)); for (int k = 0; k < 180; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); } Is(World.Local(hab, p.Pos).X < -2.95, $"walked into the wall: {World.Local(hab, p.Pos).X:0.00}");
    Stand(L(0, 0, 3.1), new D3(0, 0, -1)); Run(w, World.LockTime + 1); Is(hab.Out && hab.LockP < 0.01, $"outer door shut for somebody at it: {hab.LockP:0.00}");
    Stand(L(0, 0, 1.6), new D3(0, 0, -1)); Is(Math.Abs(p.Pos.Y - (hab.Pos.Y + World.HabDeck)) < 0.05 && w.InHab(f, p.Pos + D3.Up * 0.6) is (_, 1), $"not on the lock's deck: {p.Pos.Y - hab.Pos.Y:0.00}");
    Look(L(0.8, 1.35, 1.65)); Is(w.Look(p) is { Use: "fill and open the inner door" }, $"lock panel: {w.Look(p)}"); Hold(w, p, 0.2); Run(w, World.LockTime + 1); double pr = 0; Is(hab.In && !hab.Out && w.Breathable(p, out pr, out _) && pr > 0.95, $"lock not filled: in {hab.In}, {hab.LockP:0.00}");
    Stand(L(-1, 0, -1), new D3(0, 0, -1)); p.SuitOn = false; Run(w, 60); Is(!p.Dead && w.Breathable(p, out pr, out _) && pr > 0.9, $"room air: {pr:0.00}");
    Look(L(-1.85, 0.6, -1.85)); Is(w.Look(p) is { Use: "sleep" }, $"bunk: {w.Look(p)}");
    p.SuitOn = true; Stand(L(0, 0, 1.6), new D3(0, 0, 1)); Look(L(0.8, 1.35, 1.65)); Is(w.Look(p) is { Use: "pump out and open the outer door" }, $"lock panel out: {w.Look(p)}"); double air0 = tk.Air; Hold(w, p, 0.2); Run(w, World.LockTime + 1);
    Is(hab.Out && !hab.In && World.RoomP(hab) > 0.95 && tk.Air > air0, $"not out: out {hab.Out}, room {World.RoomP(hab):0.00}, tanks {air0:0.0} -> {tk.Air:0.0}");
    Stand(L(0, 0, 1.6), new D3(0, 0, -1)); Look(L(0.8, 1.35, 1.65)); Hold(w, p, 0.2); Run(w, World.LockTime + 1); Stand(L(-1, 0, -1), new D3(0, 0, -1));
    bat.Charge = 0; core.Charge = 0; for (int h = 0; h < 3; h++) { core.At -= 3600; w.RunBase(core); } Is(hab.Stale > 0.6 && !w.Breathable(p, out _, out _), $"stale {hab.Stale:0.00} with no power");
    bat.Charge = 50; hab.Stale = 0; p.SuitOn = true; Stand(L(0, 0, 8), new D3(0, 0, 1)); w.Kill(p, "test"); Is(p.Dead, "not dead"); w.Submit(p.Id, new CRespawn()); w.Tick();
    Is(!p.Dead && p.Frame == f && w.InHab(f, p.Pos + D3.Up * 0.6) is ({ } wh, 0) && wh == hab && w.Breathable(p, out pr, out _) && pr > 0.9, $"did not wake in the hab: frame {p.Frame}, at {World.Local(hab, p.Pos)}");
});
T("bases: ice under the ground towards the poles of cold worlds; a drill digs it, a melter makes water you can drink, an electrolyser makes air for the tanks, all on the base's power", () =>
{
    var w = Landed(out var s, out var b, out var p); int icy = 0, warm = 0; foreach (var bd in w.Sys.Bodies.Where(x => x.Landable)) { var r = new Rng((ulong)bd.Id + 5); for (int k = 0; k < 200; k++) { var n = new D3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)).Norm(); if (w.IceIn(bd.Id, n) > 0) icy++; } if (bd.TempK > 300 && bd.Kind != BodyKind.Ice) warm += Enumerable.Range(0, 50).Count(k => w.IceIn(bd.Id, new D3(Math.Sin(k), 0.1, Math.Cos(k)).Norm()) > 0); }
    Console.WriteLine($"        {icy} icy spots of {200 * w.Sys.Bodies.Count(x => x.Landable)} on landable bodies; {warm} at the equators of warm ones"); Is(icy > 0 && warm == 0, "ice nowhere, or on a warm world's equator");
    var rr = new Rng(3); D3 dir = D3.Up; double best = 0; Body? ib = null; foreach (var bd in w.Sys.Bodies.Where(x => x.Landable)) { for (int k = 0; k < 4000 && best < 0.4; k++) { var n = new D3(rr.Range(-1, 1), rr.Range(-1, 1), rr.Range(-1, 1)).Norm(); double ice = w.IceIn(bd.Id, n); if (ice > best) { best = ice; dir = n; ib = bd; } } if (best >= 0.4) break; }
    Is(ib != null, "no ice on any landable body"); b = ib!; var f = World.GroundId(b.Id, dir, 0.0); Is(w.Spot(f) != null, "no ground frame at the ice"); D3? spot = D3.Zero; Console.WriteLine($"        ice {best:0.00} on {b.Name}");
    Module M(string k, D3 at) { var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = f, Pos = at.With(1, w.Floor(f, at)), At = w.Now, Name = "Ice base" }; w.Modules.Add(m); return m; }
    var c = spot.Value; var core = M("core", c + new D3(4, 0, 0)); var bat = M("battery", c + new D3(4, 0, 4)); bat.Charge = 60; var dr = M("icedrill", c); var me = M("melter", c + new D3(-4, 0, 0)); var el = M("electrolyser", c + new D3(-4, 0, 4)); var tk = M("tanks", c + new D3(0, 0, 5));
    Is(w.IceUnder(dr) > 0, "the drill stands on no ice"); var bs = w.BaseOf(core); for (int h = 0; h < 3; h++) { core.At -= 3600; w.RunBase(core); } double used = 60 - w.Stored(bs).kwh;
    Console.WriteLine($"        3 h: hopper {dr.Ice:0.0} kg, water {me.Water:0.0} kg, air {tk.Air:0.0} m³, {used:0.0} kWh used");
    Is(tk.Air > 1 && used > 5 && used <= 60, $"no air made: {tk.Air:0.0} m³, {used:0.0} kWh");
    var p2 = w.Join("Thirsty"); w.Connect(p2, true); p2.Frame = f; p2.Walking = true; p2.Up = D3.Up; p2.SuitOn = false; p2.Water = 40; p2.Slot = -1; me.Water = 10; var tap = me.Pos + new D3(0.35, 0.95, 0.62); p2.Pos = (tap + new D3(0, 0, 1.0)).With(1, w.Floor(f, tap + new D3(0, 0, 1.0))); var aim = tap - p2.Eye; p2.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p2.Pitch = Math.Asin(aim.Norm().Y); w.Tick();
    Is(w.Look(p2) is { Use: "drink" }, $"tap: {w.Look(p2)}, water {p2.Water:0}"); Hold(w, p2, 0.8); Is(p2.Water > 70 && me.Water < 10, $"drank nothing: {p2.Water:0}, tap {me.Water:0.0}");
});
T("bikes: out of the hold of a landed ship, ridden twice as fast as a rover, one seat and no tray, and loaded again", () =>
{
    var w = Landed(out var s, out var b, out var p); s.Cargo["bike"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
    double bulk = s.CargoBulk(); w.Submit(p.Id, new CItem("take", "bike")); w.Tick(); Is(w.Rovers.Count == 1 && w.Rovers[0].Kind == "bike" && w.Rovers[0].Id.StartsWith("bk") && !s.Cargo.ContainsKey("bike"), $"not out: {w.Rovers.Count}"); var v = w.Rovers[0]; Is(Items.Get("bike").Bulk < Items.Get("rover").Bulk / 2, "as big as a rover");
    D3 World_(Player q) { var (fp, _, fr, _) = w.FramePose(q.Frame); return fp + fr * q.Pos; } D3 OnGround(Player q) => w.BodyRot(b.Id, w.Now).Inv() * (World_(q) - w.BodyNow[b.Id]);
    void Face(Player x, D3 wp) { var (fp, _, fr, _) = w.FramePose(x.Frame); var aim = fr.Inv() * (wp - fp) - x.Eye; x.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); x.Pitch = Math.Asin(aim.Norm().Y); }
    void Beside(Player x, double side) { x.Frame = v.Frame; x.Walking = true; x.Up = D3.Up; x.Vel = D3.Zero; x.Seated = false; x.Pos = v.Pos + v.Rot * new D3(side, 0, 0); x.Pos = x.Pos.With(1, w.Floor(x.Frame, x.Pos)); Run(w, 0.3); Face(x, w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 0.7, 0)); }
    p.Load = new Drop { Big = "extractor" }; Beside(p, -1.8); Is(w.Look(p) is { Key: var lk, Use: "" } && lk == "rover" + v.Id, $"offered a tray: {w.Look(p)}"); p.Load = null; Run(w, 0.1);
    Beside(p, -1.8); Is(w.Look(p) is { Use: "ride" }, $"no ride offered: {w.Look(p)}"); Hold(w, p, 0.2); Is(p.Rides == v.Id && v.Rider == p.Id && Math.Abs((p.Eye - p.Pos).Y - VehicleDef.Bike.Eye.Y) < 0.05, "not on it");
    var q = w.Join("Pal"); q.Online = true; q.SuitOn = true; q.Slot = -1; Beside(q, 1.8); Is(w.Look(q)?.Key != "rover" + v.Id || w.Look(q)?.Use == "", $"a second seat offered: {w.Look(q)}"); Hold(w, q, 0.2); Is(q.Rides == "" && v.Passenger == "", "a passenger got on");
    var a = OnGround(p); double sunk = 0; for (int k = 0; k < 60 * 12; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); var hf = (p.Rot * D3.Forward).With(1, 0).Norm(); sunk = Math.Min(sunk, p.Pos.Y - (w.Floor(p.Frame, p.Pos + hf * 0.72) + w.Floor(p.Frame, p.Pos - hf * 0.72)) / 2); }
    double run = (OnGround(p) - a).Length, sp = p.Vel.Length; Console.WriteLine($"        {run:0} m in 12 s on {b.Name}, {sp:0.0} m/s, battery {v.Battery:0.0}%, up {(p.Rot * D3.Up).Y:0.000}");
    bool brink = w.RoverAhead(p) == "slope" && (p.Rot * D3.Forward).Y < -0.6; Is(run > 90 && (sp > 15 || brink) && sunk > -0.1 && (p.Rot * D3.Up).Y > 0.7, $"rode {run:0.0} m, {sp:0.0} m/s, sank {sunk:0.00} m");   /* the line meets the brink of a crater wall too steep to climb back up, where it stops */
    for (int k = 0; k < 60 * 45 && p.Vel.With(1, 0).Length > 0.05; k++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } w.Submit(p.Id, new CInput(default)); w.Tick(); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.5); Is(p.Rides == "" && v.Rider == "" && p.Walking, $"not off it: {p.Vel.Length:0.0} m/s");
    var gp = w.FramePose(s.LandedAt); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var at = gp.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 4) - gp.pos); v.Frame = s.LandedAt; v.Pos = at.With(1, w.Floor(v.Frame, at)); v.Rot = Quat.Look((gp.rot.Inv() * -side).With(1, 0).Norm(), D3.Up);
    Beside(p, -1.8); Is(w.Look(p) is { Alt: var al } && al.Contains("load"), $"no loading offered: {w.Look(p)}"); Alt(w, p); Is(s.Cargo.GetValueOrDefault("bike") == 1 && w.Rovers.Count == 0 && Math.Abs(s.CargoBulk() - bulk) < 1e-6, $"not loaded: {s.Cargo.GetValueOrDefault("bike")}");
});
T("haulers: out of the hold of a landed ship, the tail lift takes freight crates from her hold onto the bed, driven with them, and one taken off into the arms", () =>
{
    var w = Landed(out var s, out var b, out var p); s.Cargo.Clear(); s.Cargo["hauler"] = 1; s.Cargo["crate"] = 4; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
    Is(s.CargoBulk() <= s.HoldMax, $"a hauler and four crates do not fit a {s.H.Name}: {s.CargoBulk()} of {s.HoldMax}");
    w.Events.Clear(); w.Submit(p.Id, new CItem("take", "hauler")); w.Tick(); Is(w.Rovers.Count == 1 && w.Rovers[0].Kind == "hauler" && w.Rovers[0].Id.StartsWith("hl"), $"not out: {string.Join(" / ", w.Events.Select(e => e.Text))}"); var v = w.Rovers[0];
    D3 World_(Player q) { var (fp, _, fr, _) = w.FramePose(q.Frame); return fp + fr * q.Pos; } D3 OnGround(Player q) => w.BodyRot(b.Id, w.Now).Inv() * (World_(q) - w.BodyNow[b.Id]);
    void Face(D3 wp) { var (fp, _, fr, _) = w.FramePose(p.Frame); var aim = fr.Inv() * (wp - fp) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); }
    void Beside(double z = 0) { p.Frame = v.Frame; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Seated = false; p.Pos = v.Pos + v.Rot * new D3(-2.3, 0, z); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); Face(w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 1.2, z)); }
    Beside(); Is(w.Look(p) is { Alt: var al } && al.Contains("crates from the hold"), $"no lift offered: {w.Look(p)}"); Alt(w, p); Is(v.Tray.Count == 4 && !s.Cargo.ContainsKey("crate") && v.Tray.All(d => d.Big == "crate"), $"lift took {v.Tray.Count}, {s.Cargo.GetValueOrDefault("crate")} left in the hold");
    Is(v.Tray.Max(d => d.Pos.Z + Heavy_(d) / 2) <= v.Def.TrayFront + v.Def.TrayLength + 0.02, "crates hang off the bed"); static double Heavy_(Drop d) => World.SizeOf(d.Big).Z;
    Hold(w, p, 0.2); Is(p.Rides == v.Id && v.Rider == p.Id && ((p.Rot.Inv() * (p.Eye - p.Pos)) - VehicleDef.Hauler.Eye).Length < 0.01, $"not in the cab: rides {p.Rides}, look {w.Look(p)}");
    var a = OnGround(p); for (int k = 0; k < 60 * 10; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); } double run = (OnGround(p) - a).Length, sp = p.Vel.Length; Console.WriteLine($"        {run:0} m in 10 s, {sp:0.0} m/s, battery {v.Battery:0.0}%");
    Is(run > 30 && sp <= VehicleDef.Hauler.Top + 1.5 && v.Tray.Count == 4, $"drove {run:0.0} m at {sp:0.0} m/s with {v.Tray.Count} crates");
    for (int k = 0; k < 60 * 40 && p.Vel.With(1, 0).Length > 0.05; k++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } w.Submit(p.Id, new CInput(default)); w.Tick(); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.5); Is(p.Rides == "" && p.Walking, "not out of the cab");
    Beside(1); Is(w.Look(p) is { Alt: var al2 } && al2.Contains("off"), $"no taking off offered: {w.Look(p)}"); Alt(w, p); Is(p.Load is { Big: "crate" } && v.Tray.Count == 3, $"not in the arms: {p.Load?.Big}, {v.Tray.Count} on the bed");
    Is(World.Load(w.Save()).Rovers[0] is { Kind: "hauler", Tray.Count: 3 }, "not saved");
});
T("haulers: too tall for a city port's bay, set down outside its gate, the lift loads crates from there, and loaded back from there", () =>
{
    var w = World.Create(5, "T", false, true); var p = w.Players[0]; var c = w.Sys.Cities[0]; var port = w.Sys.Sites.First(x => x.Id == c.Id); var d = w.DefOf(port); w.Submit(p.Id, new CCheat("dock " + port.Name)); Run(w, 3);
    var s = w.Ships.First(x => x.Owner == p.Id); s.Cargo.Clear(); s.Cargo["hauler"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
    s.Cargo["crate"] = 3; w.Events.Clear(); w.Submit(p.Id, new CItem("take", "hauler")); w.Tick(); Is(w.Rovers.Count == 1 && w.Rovers[0].Frame == port.Ground, $"not outside the gate: {string.Join(" / ", w.Events.Select(e => e.Text))}"); var v = w.Rovers[0];
    var (sp, _, sr, _) = w.FramePose(port.Id); var (gp, _, gr, _) = w.FramePose(port.Ground); var l = sr.Inv() * (gp + gr * v.Pos - sp); var gate = d.Doors[d.Gates[s.Bay]].Box; Console.WriteLine($"        set down {(l - gate.Center).With(1, 0).Length:0.0} m from the gate's middle");
    Is(d.RoomAt(l + D3.Up * 0.5) < 0 && (l - gate.Center).With(1, 0).Length < 12, $"not just outside the gate: {l}");
    p.Frame = v.Frame; p.Walking = true; p.Up = D3.Up; p.Pos = v.Pos + v.Rot * new D3(-2.3, 0, 0.5); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); var (fp, _, fr, _) = w.FramePose(p.Frame); var aim = fr.Inv() * (w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 1.2, 0.5) - fp) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y);
    Is(w.Look(p) is { Alt: var al } && al.Contains("crates from the hold"), $"no lift offered outside the gate: {w.Look(p)}"); Alt(w, p); Is(v.Tray.Count == 3 && !s.Cargo.ContainsKey("crate"), $"lift took {v.Tray.Count}");
    v.Tray.Clear(); Alt(w, p); Is(s.Cargo.GetValueOrDefault("hauler") == 1 && w.Rovers.Count == 0, "not loaded back from outside the gate");
});
T("rovers: a second player rides beside the driver, goes where the rover goes, gets out on the other side, and keeps it from being loaded", () =>
{
    var w = Landed(out var s, out var b, out var p); s.Cargo["rover"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
    w.Submit(p.Id, new CItem("take", "rover")); w.Tick(); var v = w.Rovers[0]; var q = w.Join("Pal"); q.Online = true; q.SuitOn = true; q.Slot = -1;
    D3 World_(Player x) { var (fp, _, fr, _) = w.FramePose(x.Frame); return fp + fr * x.Pos; }
    void Face(Player x, D3 wp) { var (fp, _, fr, _) = w.FramePose(x.Frame); var aim = fr.Inv() * (wp - fp) - x.Eye; x.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); x.Pitch = Math.Asin(aim.Norm().Y); }
    void Beside(Player x, double side) { x.Frame = v.Frame; x.Walking = true; x.Up = D3.Up; x.Vel = D3.Zero; x.Seated = false; x.Pos = v.Pos + v.Rot * new D3(side, 0, 0); x.Pos = x.Pos.With(1, w.Floor(x.Frame, x.Pos)); Run(w, 0.3); Face(x, w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 0.8, 0)); }
    Beside(p, -2.4); Hold(w, p, 0.2); Is(p.Rides == v.Id && v.Rider == p.Id, "the owner is not in the driver's seat");
    Beside(q, 2.4); Is(w.Look(q) is { Use: var u } && u.StartsWith("ride"), $"no ride offered: {w.Look(q)}"); Hold(w, q, 0.2); Is(q.Rides == v.Id && v.Passenger == q.Id && v.Rider == p.Id && !q.Walking, $"not in the seat beside: rides {q.Rides}, passenger {v.Passenger}");
    var gap = World_(q) - World_(p); var right = w.FramePose(p.Frame).rot * (p.Rot * D3.Right); Is(Math.Abs(gap.Length - World.SeatGap.Length) < 0.05 && gap.Dot(right) > 0.5, $"not sat beside: {gap.Length:0.00} m, {gap.Dot(right):0.00} to the right");
    var a = World_(q); for (int k = 0; k < 60 * 8; k++) { w.Submit(p.Id, new CInput(new() { Z = -1, X = k > 240 ? 0.6 : 0 })); w.Submit(q.Id, new CInput(new() { Z = -1, LookX = 0.002 })); w.Tick(); }
    gap = World_(q) - World_(p); Is((World_(q) - a).Length > 30 && Math.Abs(gap.Length - World.SeatGap.Length) < 0.05 && q.Rides == v.Id, $"did not ride along: moved {(World_(q) - a).Length:0.0} m, {gap.Length:0.00} m from the driver");
    w.Submit(q.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(q.Id, new CInput(default)); Run(w, 0.2); Is(q.Rides == v.Id, "got out going fast");
    for (int k = 0; k < 60 * 20 && p.Vel.With(1, 0).Length > 0.05; k++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } w.Submit(p.Id, new CInput(default)); w.Tick();
    w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.3); Is(p.Rides == "" && v.Rider == "" && q.Rides == v.Id, $"driver out, passenger in: driver rides '{p.Rides}', passenger rides '{q.Rides}'");
    Run(w, 1); gap = World_(q) - w.RoverPose(v).pos; Is(Math.Abs(gap.Length - World.SeatGap.Length) < 0.05, $"the passenger moved off the parked rover: {gap.Length:0.00} m");
    Beside(p, -2.4); Alt(w, p); Is(w.Rovers.Count == 1 && q.Rides == v.Id, "loaded with somebody in it");
    w.Submit(q.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(q.Id, new CInput(default)); Run(w, 0.3); var rt = w.FramePose(v.Frame).rot * (v.Rot * D3.Right); var off = World_(q) - w.RoverPose(v).pos;
    Is(q.Rides == "" && v.Passenger == "" && q.Walking && off.Dot(rt) > 0.8 && Math.Abs(q.Pos.Y - w.Floor(q.Frame, q.Pos)) < 0.1, $"not out on the right: rides '{q.Rides}', {off.Dot(rt):0.00} m to the right");
    var r = World.Load(w.Save()).Rovers[0]; Is(r.Passenger == "" && r.Rider == "", "not saved empty");
});
T("rovers: out of a docked ship onto her bay floor, out through the bay's gate onto a city port's grounds and back in, and loaded again; the bay pumped down for it where the air is unfit", () =>
{
    foreach (ulong seed in new ulong[] { 5, 1 })
    {
        var w = World.Create(seed, "T", false, true); var p = w.Players[0]; var c = w.Sys.Cities[0]; var port = w.Sys.Sites.First(x => x.Id == c.Id); var d = w.DefOf(port); w.Submit(p.Id, new CCheat("dock " + port.Name)); Run(w, 3);
        var s = w.Ships.First(x => x.Owner == p.Id); Is(s.Dock == DockState.Docked && s.DockedAt == port.Id && s.Bay >= 0, $"not docked: {s.Dock} at {s.DockedAt}"); var bay = d.Berths[s.Bay];
        s.Cargo["rover"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
        w.Events.Clear(); w.Submit(p.Id, new CItem("take", "rover")); w.Tick(); Is(w.Rovers.Count == 1, $"not out: {w.Rovers.Count} rovers; {string.Join(" / ", w.Events.Select(e => e.Kind + " " + e.Text))}; room {w.RoomOf(p)}"); var v = w.Rovers[0]; Is(v.Frame == port.Id && d.RoomAt(v.Pos + D3.Up * 0.5) == bay.Room, $"not on the bay floor: {v.Frame} {v.Pos}");
        void Face(D3 wp) { var (fp, _, fr, _) = w.FramePose(p.Frame); var aim = fr.Inv() * (wp - fp) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); }
        void Beside() { p.Frame = v.Frame; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = v.Pos + v.Rot * new D3(2.4, 0, 0); if (double.IsFinite(w.Floor(p.Frame, p.Pos))) p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); Face(w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 0.8, 0)); }
        Beside(); Hold(w, p, 0.2); Is(p.Rides == v.Id, $"not in the seat: {w.Look(p)?.Key}; p {p.Frame} {p.Pos} rover {v.Frame} {v.Pos}, dead {p.Dead} asleep {p.Asleep} seated {p.Seated} terminal {p.AtTerminal} black {p.Blackout:0.0} walking {p.Walking}");
        int opened = -1, tick = 0; double least = 1;
        bool To(D3 at, double secs) { for (int k = 0; k < secs * 60; k++, tick++) { var to = (at - p.Pos).With(1, 0); if (to.Length < 1.2) { for (int q = 0; q < 90; q++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } return true; } p.Rot = Quat.Look(to.Norm(), D3.Up); w.Submit(p.Id, new CInput(new() { Z = p.Vel.Length > 4 ? 0 : -1 })); w.Tick(); if (s.Gate == 2 && opened < 0) opened = tick; least = Math.Min(least, s.BayP); } return false; }
        var o = bay.Place(new D3(-12.5, 0, 5.95)); var lawn = bay.Place(new D3(-40, 0, 5.95));
        Is(To(lawn, 40) && p.Frame == port.Ground, $"not out on the grounds: frame {p.Frame}, at {p.Pos}, gate {s.Gate}, bay air {s.BayP:0.00}"); Console.WriteLine($"        {(c.Sealed ? "sealed" : "open")} city: the gate open after {opened / 60.0:0.0} s, the bay air down to {least:0.00}");
        Is(c.Sealed ? least < 0.05 : least > 0.99, $"the bay air went to {least:0.00}"); Run(w, c.Sealed ? 20 : 4); Is(s.Gate == 0 && s.BayP >= 1 && !w.DoorIsOpen(port.Id, d.Gates[s.Bay]), $"the gate not shut behind: {s.Gate}, bay air {s.BayP:0.00}");
        Is(To(o, 40) && To(bay.Place(new D3(-7.5, 0, 5.95)), 20) && p.Frame == port.Id && d.RoomAt(p.Pos + D3.Up * 0.5) == bay.Room, $"not back in the bay: frame {p.Frame}, at {p.Pos}, gate {s.Gate}");
        Run(w, c.Sealed ? 20 : 4); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.5); Is(p.Rides == "" && p.Walking, "not out of the seat");
        Beside(); Is(w.Look(p) is { Alt: var al } && al.Contains("load"), $"no loading offered: {w.Look(p)}"); Alt(w, p); Is(s.Cargo.GetValueOrDefault("rover") == 1 && w.Rovers.Count == 0, $"not loaded: {s.Cargo.GetValueOrDefault("rover")}");
    }
});
T("city freight: crates loaded into the hold of a ship docked at the port, onto a rover's tray in her bay, off it at the address and carried to the door; paid for the last", () =>
{
    var w = World.Create(5, "T", false, true); var p = w.Players[0]; var c = w.Sys.Cities[0]; var t = c.Land; var port = w.Sys.Sites.First(x => x.Id == c.Id); var ps = w.Econ.St(port.Id); w.Submit(p.Id, new CCheat("dock " + port.Name)); Run(w, 3); p.Jobs.Clear();
    var s = w.Ships.First(x => x.Owner == p.Id); Contract? job = null; for (int k = 0; k < 200 && job == null; k++) { ps.Board.Clear(); w.Econ.NextTick = w.Now; w.Tick(); job = ps.Board.FirstOrDefault(x => x.Kind == "freight" && x.Qty == 2); }
    Is(job != null, "no freight posted"); var (_, x, z) = w.Door(job!)!.Value; double far = Math.Sqrt((x - City.PortX) * (x - City.PortX) + (z - c.PortZ) * (z - c.PortZ)); Console.WriteLine($"        {job!.Title}: {job.Pay} cr, {job.Limit / 60:0} min, {far:0} m out");
    Is(far >= World.FreightNear - 1, $"only {far:0} m out"); s.Cargo.Remove("crate"); w.Submit(p.Id, new CTrade("accept", job.Id)); w.Tick(); Is(p.Jobs.Contains(job) && s.Cargo.GetValueOrDefault("crate") == 2, $"not loaded: {s.Cargo.GetValueOrDefault("crate")} crates in the hold");
    s.Cargo["rover"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; void InHold() { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3); } InHold();
    w.Submit(p.Id, new CItem("take", "rover")); w.Tick(); Is(w.Rovers.Count == 1, "no rover out"); var v = w.Rovers[0];
    void Face(D3 wp) { var (fp, _, fr, _) = w.FramePose(p.Frame); var aim = fr.Inv() * (wp - fp) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); }
    void Behind() { p.Frame = v.Frame; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = v.Pos + v.Rot * new D3(2.2, 0, 1.2); if (double.IsFinite(w.Floor(p.Frame, p.Pos))) p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); Face(w.RoverPose(v).pos + w.RoverPose(v).rot * new D3(0, 0.9, 1.2)); }   /* at its side, by the tray */
    for (int k = 0; k < 2; k++) { InHold(); w.Submit(p.Id, new CItem("take", "crate")); w.Tick(); Is(p.Load is { Big: "crate" }, $"crate {k + 1} not in hand"); Behind(); Is(w.Look(p) is { Use: "put it on the tray" }, $"no tray offered for crate {k + 1}: {w.Look(p)}"); Hold(w, p, 0.1); }
    Is(v.Tray.Count == 2 && v.Tray.All(d => d.Big == "crate") && s.Cargo.GetValueOrDefault("crate") == 0, $"not both on the tray: {v.Tray.Count}");
    w.Submit(p.Id, new CTrade("deliver", job.Id)); w.Tick(); Is(p.Jobs.Contains(job), "paid at the port's desk");
    /* at the address (the drive itself is tested with the gate): the rover parked in the street 12 m along from the door */
    double ox = Math.Abs(x - Math.Round(x / StarSystem.CityPitch) * StarSystem.CityPitch) < Math.Abs(z - Math.Round(z / StarSystem.CityPitch) * StarSystem.CityPitch) ? 1 : 0;
    D3 At(string id, double a, double b) { var g = w.Spot(id)!; var n = c.Dir(a, b); var l = g.Rot.Inv() * (n * (t.R + t.Height(n) + 0.1) - g.Origin); return l.With(1, w.Floor(id, l)); }
    { double sx = ox * 8, sz = (1 - ox) * 8; if (Terrain.Lay(c, x + sx, z + sz).into > -1) (sx, sz) = (-sx, -sz); double ax = x + sx + (1 - ox) * 12, az = z + sz + ox * 12; var id = c.Frame(ax, az); v.Frame = id; v.Pos = At(id, ax, az); var ah = At(id, ax + (1 - ox) * 5, az + ox * 5) - v.Pos; v.Rot = Quat.Look(ah.With(1, 0).Norm(), D3.Up); }   /* out in the road, along it */
    for (int k = 0; k < 2; k++)
    {
        Behind(); Alt(w, p); Is(p.Load is { Big: "crate" } && v.Tray.Count == 1 - k, $"crate {k + 1} not off the tray: tray {v.Tray.Count}, hands {p.Load?.Big}, look {w.Look(p)}, p {p.Frame} {p.Pos} v {v.Frame} {v.Pos}");
        int cr = p.Credits; var id = c.Frame(x, z); p.Frame = id; p.Pos = At(id, x + (1 - ox) * 2, z + ox * 2); Run(w, 1.5);
        Is(p.Load == null && job.Got == k + 1, $"crate {k + 1} not signed for at the door: got {job.Got}, hands {p.Load?.Big}"); Is(k == 0 ? p.Jobs.Contains(job) && p.Credits == cr : !p.Jobs.Contains(job) && p.Credits == cr + job.Pay, $"paid wrong after crate {k + 1}: {p.Credits - cr}");
    }
});
T("rovers: an extractor on the tray rides along, two canisters fit where a second extractor does not, and a loaded tray keeps it out of the hold", () =>
{
    var w = Landed(out var s, out var b, out var p); s.Cargo["rover"] = 1; p.Seated = false; p.SuitOn = true; var hr = s.Def.Rooms[s.Def.HoldRoom].Box; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(hr.Center.X, hr.Min.Y + 0.05, hr.Center.Z); p.Slot = -1; Run(w, 0.3);
    w.Submit(p.Id, new CItem("take", "rover")); w.Tick(); var v = w.Rovers[0];
    void Face(D3 wp) { var (fp, _, fr, _) = w.FramePose(p.Frame); var aim = fr.Inv() * (wp - fp) - p.Eye; p.Rot = Quat.Look(new D3(aim.X, 0, aim.Z), D3.Up); p.Pitch = Math.Asin(aim.Norm().Y); }
    void Stand(D3 off, D3 look) { p.Frame = v.Frame; p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = v.Pos + v.Rot * off; p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); Run(w, 0.3); Face(w.RoverPose(v).pos + w.RoverPose(v).rot * look); }
    void Behind() => Stand(new(0, 0, 3.4), new(0, 0.9, 1.2));
    p.Load = new Drop { Big = "extractor" }; Behind(); Is(w.Look(p) is { Use: "put it on the tray" }, $"no tray offered: {w.Look(p)}"); Hold(w, p, 0.1);
    Is(p.Load == null && v.Tray.Count == 1 && v.Tray[0].Big == "extractor", $"not on the tray: hands {p.Load?.Big}, tray {v.Tray.Count}"); Is(w.Look(p) is { Name: var nm } && nm.Contains("extractor"), $"the tray is not shown: {w.Look(p)?.Name}");
    p.Load = new Drop { Big = "extractor" }; Is(w.Look(p) is { Use: "" } && !World.TrayFits(v, p.Load), "a second extractor fits"); p.Load = null;
    D3 OnBody() => w.BodyRot(b.Id, w.Now).Inv() * (w.RoverPose(v).pos - w.BodyNow[b.Id]); var at = OnBody(); Stand(new(-2.4, 0, 0), new(0, 0.8, 0)); Hold(w, p, 0.2); Is(p.Rides == v.Id, $"not in the seat: {w.Look(p)} hands {p.Load?.Big} at {(p.Pos - v.Pos)} frames {p.Frame == v.Frame} walking {p.Walking} pitch {p.Pitch:0.00}");
    for (int k = 0; k < 60 * 6; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); } for (int k = 0; k < 60 * 6 && p.Vel.With(1, 0).Length > 0.05; k++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); }
    w.Submit(p.Id, new CInput(default)); w.Tick(); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.3); double moved = (OnBody() - at).Length;
    Is(p.Rides == "" && moved > 20 && v.Tray.Count == 1, $"drove {moved:0} m, out {p.Rides == ""}, tray {v.Tray.Count}"); var back = World.Load(w.Save()); Is(back.Rovers[0].Tray is [{ Big: "extractor" }], "the tray is not saved");
    Behind(); Is(w.Look(p) is { Alt: var al } && al.Contains("off the tray"), $"no taking off offered: {w.Look(p)}"); Alt(w, p); Is(p.Load?.Big == "extractor" && v.Tray.Count == 0, $"not taken off: hands {p.Load?.Big}, tray {v.Tray.Count}");
    p.Load = null; foreach (var k in new[] { 0, 1 }) { p.Load = new Drop { Big = World.Canister, Items = { ["ferrite"] = 8 } }; Behind(); Hold(w, p, 0.1); } Is(v.Tray.Count == 2 && p.Load == null, $"two canisters: tray {v.Tray.Count}, hands {p.Load?.Big}");
    var gp = w.FramePose(s.LandedAt); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var near = gp.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + 4) - gp.pos); v.Frame = s.LandedAt; v.Pos = near.With(1, w.Floor(v.Frame, near)); Behind(); Alt(w, p); Is(w.Rovers.Count == 1 && p.Load?.Big == World.Canister, $"loaded with things on the tray: {w.Rovers.Count} rovers");
    v.Battery = 40; Run(w, 60); Is(v.Battery > 42.5 && v.Battery < 44 && w.Look(p) is { Name: var cn } && cn.Contains("charging"), $"charging beside her: battery {v.Battery:0.0}%, {w.Look(p)?.Name}");
    Console.WriteLine($"        an extractor rode {moved:0} m on the tray; two canisters fit; a full tray stays out of the hold; beside her it charged to {v.Battery:0.0}% in a minute");
});
T("rovers: hired at a city port's or a camp's berth desk, set down outside, driven, kept out of a hold, handed in for what is left of the deposit, and fetched once it runs out", () =>
{
    foreach (var (seed, city) in new (ulong, bool)[] { (5, true), (7, false) })
    {
        var w = World.Create(seed, "T", false, true); var p = w.Players[0]; var site = city ? w.Sys.Sites.First(x => x.Id == w.Sys.Cities[0].Id) : w.Sys.Sites.First(x => x.Type == "Outpost"); var d = w.DefOf(site); if (city) { w.Submit(p.Id, new CCheat("dock " + site.Name)); Run(w, 3); }
        p.Frame = site.Id; p.Walking = true; p.Seated = false; p.Up = D3.Up; p.SuitOn = true; p.Pos = d.Rooms[0].Box.Center.With(1, d.Rooms[0].Box.Min.Y + 0.05); p.Credits = 5000; Is(w.StationOf(p) == site.Id && w.HiresRovers(site.Id), $"not at {site.Name}");
        w.Events.Clear(); w.Submit(p.Id, new CTrade("hire")); w.Tick(); var v = w.HiredBy(p); Is(v != null && p.Credits == 5000 - World.HireDeposit && v!.Frame == site.Ground, $"not hired: {p.Credits} cr, {w.Rovers.Count} rovers; {string.Join(" / ", w.Events.Select(e => e.Kind + " " + e.Text))}"); v = v!;
        var (sp, _, sr, _) = w.FramePose(site.Id); var l = sr.Inv() * (w.RoverPose(v).pos - sp); Is(d.RoomAt(l + D3.Up * 0.5) < 0 && l.With(1, 0).Length < World.HireReturn && Math.Abs(v.Pos.Y - w.Floor(v.Frame, v.Pos)) < 0.3, $"not set down outside: {l} in its axes, room {d.RoomAt(l + D3.Up * 0.5)}");
        w.Submit(p.Id, new CTrade("hire")); w.Tick(); Is(w.Rovers.Count(x => x.HireFrom != "") == 1 && p.Credits == 5000 - World.HireDeposit, "a second one hired");
        Console.WriteLine($"        {site.Name}: set down {l.With(1, 0).Length:0} m from its middle, {(d.Gates.Count > 0 ? "by a gate" : "by the outer door")}");
        // driven a little way, then back and parked: two hours and a bit cost three hours
        var walk = (p.Frame, p.Pos); p.Frame = v.Frame; p.Pos = v.Pos; p.Rot = v.Rot; p.Walking = false; p.Grounded = 3; p.Rides = v.Id; v.Rider = p.Id; var a = v.Pos; for (int k = 0; k < 60 * 4; k++) { w.Submit(p.Id, new CInput(new() { Z = -1 })); w.Tick(); }
        (sp, _, sr, _) = w.FramePose(site.Id); double went = (sr.Inv() * (w.RoverPose(v).pos - sp)).With(1, 0).Length; for (int k = 0; k < 60 * 10 && p.Vel.With(1, 0).Length > 0.05; k++) { w.Submit(p.Id, new CInput(new() { Jump = true })); w.Tick(); } w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.3);
        Is(p.Rides == "" && v.Rider == "", "not out of it"); Console.WriteLine($"        drove out to {went:0} m from the middle");
        var gone = w.Rovers.Count; typeof(World).GetMethod("LoadRover", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(w, new object[] { p, v }); Is(w.Rovers.Count == gone && w.Rovers.Contains(v), "a hired rover went into a hold");
        p.Frame = walk.Item1; p.Pos = walk.Item2; p.Walking = true; v.HiredAt = w.Now - 2.2 * 3600; Is(w.HireDue(v) == 3 * World.HireHour, $"due {w.HireDue(v)}");
        if (!w.HireNear(v, site.Id)) { var gl = sr.Inv() * (w.RoverPose(v).pos - sp); Is(false, $"not near enough to hand in: {gl.With(1, 0).Length:0} m"); }
        int was = p.Credits; w.Submit(p.Id, new CTrade("handin")); w.Tick(); Is(w.HiredBy(p) == null && p.Credits == was + World.HireDeposit - 3 * World.HireHour, $"not handed in: {p.Credits - was} cr back");
        // one left out: fetched when the deposit is used up, its load set down
        w.Submit(p.Id, new CTrade("hire")); w.Tick(); v = w.HiredBy(p)!; v.Tray.Add(new Drop { Big = "extractor", Pos = new(0, World.TrayFloor, World.TrayFront + 0.4) }); int drops = w.Drops.Count; v.HiredAt = w.Now - World.HireDeposit / World.HireHour * 3600 + 30; Run(w, 5); Is(w.HiredBy(p) == v, "fetched early");
        Run(w, 61); Is(w.HiredBy(p) == null && w.Drops.Count == drops + 1 && w.Drops[^1].Big == "extractor", $"not fetched: {w.HiredBy(p) != null}, {w.Drops.Count - drops} set down");
    }
});
T("rovers: a parked rover charges at an outpost, and not out on the plain", () =>
{
    var w = World.Create(7, "T", false, true); var p = w.Players[0]; var camp = w.Sys.Sites.First(x => x.Type == "Outpost"); var (gp, _, gr, _) = w.FramePose(camp.Ground); var (sp, _, sr, _) = w.FramePose(camp.Id);
    Rover At(double d) { var wp = sp + sr * new D3(d, 0, 0); var l = gr.Inv() * (wp - gp); var v = new Rover { Id = "rv" + d, Owner = p.Id, Frame = camp.Ground, Pos = l.With(1, w.Floor(camp.Ground, l)), Battery = 20 }; w.Rovers.Add(v); return v; }
    var near = At(40); var far = At(400); Run(w, 120); Console.WriteLine($"        40 m from {camp.Name}: {near.Battery:0.0}%; 400 m out: {far.Battery:0.0}%");
    Is(near.Battery > 26 && far.Battery == 20 && w.Charger(near) == camp.Name, $"near {near.Battery:0.0}%, far {far.Battery:0.0}%");
});
T("air: gas and ice giants have no ground: no places, no landing, and a ship sinking through the cloud tops is crushed, not stopped", () =>
{
    var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; Run(w, 0.5); var s = w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); var gs = w.Sys.Bodies.Where(Air.Giant).ToList(); Is(gs.Count > 0 && gs.All(b => !b.Landable && w.PlacesNear(b.Id, D3.Up, 90000).Count == 0), $"{gs.Count} giants, none landable");
    var g = gs[0]; int i = g.Id; var up = (w.BodyNow[0] - w.BodyNow[i]).Norm(); s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.Pos = w.BodyNow[i] + up * (g.R + 2000); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now) - up * 60; s.Rot = Quat.Look(-up, up.Perp()); s.Assist = false; s.Throttle = 0; s.Autopilot = 0;
    Is(w.Over(s.Pos) < 0 && w.OverGround(s) == null, "no ground under her"); double deep = 0, t = 0; while (!s.Destroyed && t < 1800) { s.Throttle = 1; Run(w, 1); t++; deep = Math.Max(deep, g.R - (s.Pos - w.BodyNow[i]).Length); }
    Console.WriteLine($"        driven down into {g.Name}: crushed {deep / 1000:0} km under the cloud tops after {t:0} s ({s.Log.LastOrDefault()})"); Is(s.Destroyed && deep > 20000 && deep < 200000, $"destroyed {s.Destroyed} at {deep / 1000:0} km down");
});
T("landing: a boulder under the hull is struck, and the set-down autopilot keeps clear of them", () =>
{
    var w = Landed(out var s, out var b, out var p); var (r, _) = RockNear(w, s, b, p, 1.5, 4); Is(r.A > 0, "no boulder near"); int i = b.Id; var up = w.BodyRot(i, w.Now) * r.N; var n = w.BodyRot(i, w.Now) * b.Land.Normal(r.N, 10, 1);
    p.Seated = true; p.Frame = s.Id; p.Pos = new(0, 0, -7.35); s.Landed = false; s.Gear = true; s.GearT = 1; s.Rot = Quat.Look(up.Perp() - n * up.Perp().Dot(n), n); s.Pos = w.BodyNow[i] + up * (b.R + r.Top + 1.5); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now) - up * 5; s.AngVel = D3.Zero; w.Moved(s); Run(w, 0.6); Is(!s.Landed && s.Hull < 100, $"landed {s.Landed}, hull {s.Hull:0.0}");
    double worst = 0; var q = new Rng(5); for (int k = 0; k < 12; k++) { var d = new D3(q.Range(-1, 1), q.Range(-1, 1), q.Range(-1, 1)).Norm(); var (aim, _) = w.FlatSpot(i, w.BodyNow[i] + w.BodyRot(i, w.Now) * d * b.R); worst = Math.Max(worst, b.Land.Rubble(aim, 6)); } Is(worst < 0.7, $"picked ground with a rock {worst:0.0} m high under the hull");
});
T("day and night on the ground: hot at noon, cold at night, and the sun sets when it says", () =>
{
    var w = World.Create(7, "Tester", false); var b = w.FirstLanding()!; int i = b.Id; w.BodyAt = w.Now; D3 Sun() => (w.BodyRot(i, w.BodyAt).Inv() * (w.BodyNow[0] - w.BodyNow[i])).Norm(); var s = Sun(); double noon = World.GroundTemp(b, 1), night = World.GroundTemp(b, -0.5), low = World.GroundTemp(b, 0.2);
    Console.WriteLine($"        {b.Name}: {noon:0} °C at noon, {low:0} °C with the sun low, {night:0} °C at night"); Is(noon > low && low > night && night > -273, "temperatures"); Is(w.SunOver(i, s).sin > 0.999 && w.SunOver(i, -s).sin < -0.999, "overhead");
    foreach (double turn in new[] { -1.2, -0.3, 0.9, 2.0, 3.0, -2.2 })
    {
        var n = Quat.Axis(D3.Up, turn) * new D3(s.X, 0, s.Z).Norm(); var (sin, change) = w.SunOver(i, n); double At(double t) => n.Dot(w.BodyRot(i, w.Now + t).Inv() * (w.BodyNow[0] - w.BodyNow[i]).Norm()); Is(double.IsFinite(change) && Math.Abs(At(change)) < 0.01 && Math.Sign(At(change * 0.9)) == Math.Sign(sin) && Math.Sign(At(change + b.Spin * 0.02)) == -Math.Sign(sin), $"turn {turn}: sun at {sin:0.00}, changes in {change / 3600:0.0} h, then {At(change):0.000}");
    }
    Is(Air.Landing(b, HullDef.Kestrel).StartsWith("Landable"), "the first landing suits a Kestrel"); var heavy = new Body { Name = "Heavy", Kind = BodyKind.Rock, R = 4e6, Mu = 6.4 * 16e12, Landable = true }; Is(Air.Landing(heavy, HullDef.Kestrel).Contains("Merlin or a Pelican") && Air.Landing(heavy, HullDef.Pelican).StartsWith("Landable"), Air.Landing(heavy, HullDef.Kestrel));
});
Console.WriteLine("air");
// a Pelican over a world with air, 24 degrees of sun, nose along the ground
World Airy(out Ship s, out Body b, double alt, ulong seed = 1, BodyKind? kind = null, string hull = "pelican")
{
    var w = World.Create(seed, "Tester", false, true); var p = w.Players[0]; w.Submit(p.Id, new CCheat("newship " + hull)); w.Tick(); s = w.Ships.First(x => x.Owner == p.Id); b = kind == null ? w.FirstAir(HullDef.Pelican)! : w.Sys.Bodies.First(x => x.Landable && x.SurfaceP > 0 && x.Kind == kind); w.Submit(p.Id, new CCheat("goto " + StarSystem.Local(w.Sys.Ref(b)))); w.Submit(p.Id, new CCheat("fill")); Run(w, 0.5);   /* until her breakers feed her */
    int i = b.Id; var (up, along) = w.LowSun(b); up = w.Ashore(i, up); s.Pos = w.BodyNow[i] + up * (b.R + b.Land.Surf(w.BodyRot(i, w.Now).Inv() * up) + alt); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now); s.Rot = Quat.Look(along, up); s.Assist = true; s.Throttle = 0; w.Moved(s); return w;
}
T("air: the ground of every kind of world stays within its bounds, and seas have shores", () =>
{
    foreach (var k in new[] { BodyKind.Desert, BodyKind.Ocean, BodyKind.Ice })
    {
        Body? b = null; for (ulong sd = 0; b == null; sd++) b = StarSystem.Generate(sd).Bodies.FirstOrDefault(x => x.Landable && x.SurfaceP > 0 && x.Kind == k); var t = b.Land; var q = new Rng(4); var dirs = Enumerable.Range(0, 20000).Select(_ => new D3(q.Range(-1, 1), q.Range(-1, 1), q.Range(-1, 1)).Norm()).ToArray();
        var sw = Stopwatch.StartNew(); var h = dirs.Select(n => t.Height(n)).ToArray(); double us = sw.Elapsed.TotalMicroseconds / h.Length, gap = dirs.Take(4000).Max(n => Math.Abs(t.Height(n) - t.Height(n, 64))); int wet = h.Count(x => x < t.Sea); var sl = dirs.Take(3000).Where(n => !t.Wet(n)).Select(n => Math.Acos(Math.Clamp(t.Normal(n, 10, 1).Dot(n), -1, 1)) * 180 / Math.PI).Order().ToArray();
        Console.WriteLine($"        {b.Name} ({k}): {b.SurfaceP / 1e5:0.00} bar, heights {h.Min():0} to {h.Max():0} m, bound {t.Relief:0}, {wet * 100.0 / h.Length:0}% sea, slope over 10 m median {sl[sl.Length / 2]:0.0}°, one in ten over {sl[sl.Length * 9 / 10]:0}°; {us:0.0} µs a height");
        Is(h.All(x => Math.Abs(x) < t.Relief) && gap < t.Finer(64) && us < 8 * Slow.K, $"bounds: gap {gap:0} of {t.Finer(64):0}, {us:0.0} µs"); Is(k == BodyKind.Ocean ? wet > h.Length / 5 && wet < h.Length * 0.9 : wet == 0, $"{wet} wet of {h.Length}"); Is(sl[sl.Length / 2] < 12, "too steep to land on");
    }
});
T("air: falling from the edge of it, drag brings her down to a speed she can land from", () =>
{
    var w = Airy(out var s, out var b, 50000); s.Assist = false; double top = 0, hot = 0; int t = 0; double alt = 0; for (; t < 1500; t++) { Run(w, 1); alt = w.OverGround(s)!.Value.alt; double v = (s.Vel - w.SurfaceVel(b.Id, s.Pos, w.Now)).Length; top = Math.Max(top, v); hot = Math.Max(hot, s.Skin); if (alt < 1500 || s.Destroyed) break; }
    double end = (s.Vel - w.SurfaceVel(b.Id, s.Pos, w.Now)).Length; Console.WriteLine($"        {b.Name}, {b.SurfaceP / 1e5:0.00} bar, {b.SurfaceG:0.0} m/s²: {t} s down from 50 km, fastest {top:0} m/s, skin to {hot - 273:0} °C, {end:0} m/s at {alt:0} m, hull {s.Hull:0}"); Is(!s.Destroyed && s.Hull > 99 && end < 200 && top > end * 2, "did not slow");
    s.Assist = true; Run(w, 12); double vs = w.OverGround(s)!.Value.vs; Is(!s.Destroyed && Math.Abs(vs) < 3, $"not holding: {vs:0.0} m/s");
});
T("air: coming in at orbital speed burns her up", () =>
{
    var w = Airy(out var s, out var b, 90000); int i = b.Id; var up = (s.Pos - w.BodyNow[i]).Norm(); s.Vel = w.SurfaceVel(i, s.Pos, w.Now) + (up.Perp() - up * 0.15).Norm() * 7500; s.Assist = false; s.Rot = Quat.Look(up.Perp(), up); w.Moved(s); double hot = 0; for (int t = 0; t < 120 && !s.Destroyed; t++) { Run(w, 1); hot = Math.Max(hot, s.Skin); } Is(s.Destroyed && s.Log.Any(l => l.Contains("burned up")), $"skin {hot:0} K, hull {s.Hull:0}, {s.Log.LastOrDefault()}");
});
T("air: thick air crushes a hull that goes too deep", () =>
{
    var w = World.Create(7, "Tester", false, true); var s = w.Ships[0]; var b = w.Sys.Bodies.First(x => x.SurfaceP > 60e5 && !x.Landable); var up = new D3(1, 0.1, 0).Norm(); s.Dock = DockState.Free; s.DockedAt = ""; s.Pos = w.BodyNow[b.Id] + up * (b.R + 2000); s.Vel = s.RefVel = w.SurfaceVel(b.Id, s.Pos, w.Now); s.Assist = false; w.Moved(s); for (int t = 0; t < 120 && !s.Destroyed; t++) { Run(w, 1); s.Pos = w.BodyNow[b.Id] + up * (b.R + 2000); s.Vel = w.SurfaceVel(b.Id, s.Pos, w.Now); w.Moved(s); } Is(s.Destroyed && s.Log.Any(l => l.Contains("crushed")), $"hull {s.Hull:0}, {s.Log.LastOrDefault()}");
});
T("air: the set-down autopilot brings a Pelican down from where supercruise ends", () =>
{
    foreach (var (seed, kind) in new[] { (1UL, BodyKind.Ocean), (1UL, BodyKind.Desert), (42UL, BodyKind.Ice) })
    {
        var w = Airy(out var s, out var b, 1000, seed, kind); var up = (s.Pos - w.BodyNow[b.Id]).Norm(); s.Pos = w.BodyNow[b.Id] + up * (b.R + w.ScFloorOf(b.Id) - 200); s.Vel = s.RefVel = w.SurfaceVel(b.Id, s.Pos, w.Now); w.Moved(s); double f0 = s.Fuel, hot = 0, wind = 0; w.SetAutopilot(s, 4); Is(s.Autopilot == 4, s.Log.LastOrDefault() ?? "refused"); int t = 0; for (; t < 1200 && !s.Landed && !s.Destroyed; t++) { Run(w, 1); hot = Math.Max(hot, s.Skin); wind = w.AirAt(s)?.wind.Length ?? 0; }
        Console.WriteLine($"        {b.Name} ({kind}, {b.SurfaceP / 1e5:0.00} bar, {b.SurfaceG:0.0} m/s²): {t} s from {w.ScFloorOf(b.Id) / 1000:0} km, skin to {hot - 273:0} °C, wind at the ground {wind:0} m/s, fuel {f0 - s.Fuel:0.0}, hull {s.Hull:0}"); Is(s.Landed && s.Hull > 99, $"landed {s.Landed}, hull {s.Hull}, autopilot {s.Autopilot} {s.ApNote}, {w.OverGround(s)?.alt:0} m up, {string.Join(" / ", s.Log.TakeLast(4))}; {string.Join(" / ", w.Events.TakeLast(4).Select(e => e.Text))}"); Is(t < 900, "too long");
        w.TakeOff(s); s.Autopilot = 0; s.Assist = true; s.Strafe = new(0, 1, 0); Run(w, 20); Is(w.OverGround(s)!.Value.alt > 60, "cannot climb out");
    }
});
T("air: a Kestrel is told she cannot hold herself up, and does not try", () =>
{
    var w = Airy(out var s, out var b, 2000, 1, null, "kestrel"); w.SetAutopilot(s, 4); Is(s.Autopilot == 0, "set-down accepted"); Is(Air.Landing(b, HullDef.Kestrel).Contains("Too heavy") && Air.Landing(b, HullDef.Pelican).StartsWith("Landable"), Air.Landing(b, HullDef.Kestrel)); Is(w.FirstLanding()!.SurfaceP == 0, "first landing has air");
});
T("air: the playtests lend a Pelican, over the world or on it, and leave her owner's own ship alone", () =>
{
    foreach (var name in new[] { "air", "ashore" })
    {
        var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var own = w.Ships[0]; w.Submit(p.Id, new CCheat("test " + name)); w.Tick(); var s = w.Ships.First(x => x.Id == p.Frame); Is(w.Ships.Contains(own) && s != own && s.Model == "pelican" && p.Seated, $"{name}: in {s.Model}"); Run(w, 20);
        var over = w.OverGround(s); Is(over != null && over.Value.body.SurfaceP > 0 && !s.Destroyed && s.Hull > 99 && s.Landed == (name == "ashore") && s.D("flight").Powered, $"{name}: landed {s.Landed}, hull {s.Hull}"); w.Submit(p.Id, new CCheat("test " + name)); w.Tick(); Is(w.Ships.Count(x => x.Model == "pelican" && x.Owner == p.Id) == 1, "a second Pelican");
    }
});
T("air: water will not hold a landing, and people tread it", () =>
{
    var w = Airy(out var s, out var b, 1000, 1, BodyKind.Ocean); int i = b.Id; var q = new Rng(3); D3 n; do n = new D3(q.Range(-1, 1), q.Range(-1, 1), q.Range(-1, 1)).Norm(); while (b.Land.Height(n, 100) > -300); var up = w.BodyRot(i, w.Now) * n; s.Pos = w.BodyNow[i] + up * (b.R + 3); s.Vel = s.RefVel = w.SurfaceVel(i, s.Pos, w.Now) - up; s.Rot = Quat.Look(up.Perp(), up); s.Gear = true; s.GearT = 1; s.Assist = false; w.Moved(s); Run(w, 10);
    double a = (s.Pos - w.BodyNow[i]).Length - b.R; Is(!s.Landed && !s.Destroyed && a > 0 && a < 4, $"landed {s.Landed}, {a:0.0} m over the sea, hull {s.Hull}"); s.Pos += up * 2000; w.Moved(s); w.SetAutopilot(s, 4); Is(s.Autopilot == 0, "set-down accepted over the open sea");
    var p = w.Players[0]; p.Frame = World.GroundId(i, n, n.Perp()); p.Pos = new(0, w.Floor(p.Frame, D3.Zero) + 0.02, 0); p.Vel = D3.Zero; p.Walking = true; p.SuitOn = true; p.Seated = false; w.BodyAt = w.Now; double depth = -b.Land.Height(n); Is(Math.Abs(p.Pos.Y - (depth - World.Wade)) < 0.2, $"feet {p.Pos.Y:0.0} over the sea floor, {depth:0.0} m deep");
});
T("air: outside, pressure and breath are the world's own, and good air comes in through the lock", () =>
{
    Body? fit = null; ulong seed = 0; for (; seed < 200 && fit == null; seed++) fit = StarSystem.Generate(seed).Bodies.FirstOrDefault(x => Air.Fit(x) && x.Landable); Is(fit != null, "no breathable world in 200 systems"); seed--;
    foreach (var (sd, good) in new[] { (seed, true), (42UL, false) })
    {
        var w = Airy(out var s, out _, 500, sd, good ? BodyKind.Ocean : BodyKind.Ice); int i = good ? fit!.Id : w.Over(s.Pos); var b = w.Sys.Bodies[i]; var (up, along) = w.LowSun(b); Is(w.PutDown(s, i, up, along), "not down"); Run(w, 1); var p = w.Players[0]; p.SuitOn = !good; p.Seated = false; p.Walking = true; p.Up = D3.Up; p.Frame = s.LandedAt; p.Pos = new(25, 0, 0); p.Pos = p.Pos.With(1, w.Floor(p.Frame, p.Pos)); double o2 = p.SuitO2; Run(w, 60);
        bool ok = w.Breathable(p, out var pr, out var temp); Console.WriteLine($"        {b.Name}: {pr:0.00} atm outside, {temp:0} °C, {(ok ? "fit to breathe" : "not fit to breathe")}"); Is(ok == good && Math.Abs(pr - b.SurfaceP / 101325) < 1e-6, $"{ok} {pr}"); Is(!p.Dead && p.Oxygen > 99 && (good ? p.SuitO2 == o2 : p.SuitO2 < o2 - 2), $"oxygen {p.Oxygen:0}, suit {o2:0} to {p.SuitO2:0}");
        s.DoorOpen[s.Def.LockIn] = false; s.DoorOpen[s.Def.LockOut] = true; s.ForcedDoor = s.Def.LockOut; s.ForcedT = 4; Run(w, 3); int lk = s.Def.Airlock; Is(Math.Abs(s.P(lk) - b.SurfaceP / 101325) < 0.05 && (good ? s.Good(lk) > 0.45 : s.Good(lk) < 0.1), $"airlock at {s.P(lk):0.00} atm, {s.Good(lk):0.00} of it breathable, outside {b.SurfaceP / 101325:0.00}");
        if (good) continue;   // foul air: the lock is purged before it is filled, and pumps down to the air outside, not to nothing
        s.DoorOpen[s.Def.LockOut] = false; s.ForcedDoor = -1; s.AirlockPump = 1; Run(w, 40); Is(s.AirlockPump == 0 && s.P(lk) > 0.95 && s.Rooms[lk].Foul < 0.01 && s.Good(lk) > 0.9, $"purged and filled: {s.P(lk):0.00} atm, foul {s.Rooms[lk].Foul:0.00}");
        s.AirlockPump = -1; Run(w, 40); Is(s.AirlockPump == 0 && Math.Abs(s.P(lk) - s.ExtP) < 0.03, $"pumped to the outside's {s.ExtP:0.00} atm, not to nothing: {s.P(lk):0.00}");
    }
});
Console.WriteLine("economy");
T("ore is freight: on the boards and in the hold's trade list, though it is small", () =>
{
    foreach (var g in new[] { "ferrite", "cuprite", "rareearth" }) Is(Items.Get(g).Freight && Items.Get(g).Bulk == 2, g); Is(!Items.Get("patch").Freight && Items.Get("steel").Freight, "others");
    var e = new List<double>(); for (ulong sd = 1; sd < 9; sd++) { var c = Economy.Create(StarSystem.Generate(sd)); foreach (var g in new[] { "ferrite", "cuprite", "rareearth" }) e.Add(c.Stations.Max(x => x.Bid(g)) * HullDef.Kestrel.Hold / Items.Get(g).Bulk); } Console.WriteLine($"        a hold of ore sells for {e.Min():0} to {e.Max():0}"); Is(e.Average() < 5000, "mining outpays everything else");
});
T("four weeks of trade stays alive", () => { for (ulong sd = 1; sd < 6; sd++) { var sys = StarSystem.Generate(sd); var e = Economy.Create(sys); int moves = 0; for (int i = 0; i < 60 * 24 * 28; i++) { e.Tick(sys, i * 60); moves += e.Traders.Count(t => t.Qty > 0); } foreach (var s in e.Stations) foreach (var (g, v) in s.Stock) Is(double.IsFinite(v) && v >= 0 && s.Ratio(g) < 8, $"{s.Id} {g} {v}"); double starved = e.Stations.Average(s => s.Used.Keys.Count(g => s.Ratio(g) < 0.05) / (double)s.Used.Count); Console.WriteLine($"        seed {sd}: {starved:P0} of inputs starved: {string.Join(" ", e.Stations.SelectMany(s => s.Used.Keys.Where(g => s.Ratio(g) < 0.05).Select(g => s.Id + "/" + g)))}"); Is(starved < 0.12, $"seed {sd}: {starved:P0} of inputs starved"); Is(moves > 1000, "nobody is trading"); } });
T("buying raises the price; no instant round trip profit", () => { var w = New(); var st = w.Econ.St("home/st0"); foreach (var g in st.Target.Keys) Is(st.Ask(g) >= st.Bid(g), g); var a = st.Ask("polymer"); st.Stock["polymer"] *= 0.5; Is(st.Ask("polymer") > a, "price"); });
T("the Exchange: every counter, the stairs, the gallery and the rooms off it, on foot", () => {
    var (w, p, s, c) = Docked(); var d = StructureDef.Exchange; const string f = "home/st0"; Is(w.DefOf(w.Site(f)!) == d && w.DefOf(w.Site("home/st1")!) != d, "layout by type"); p.Frame = f; p.Walking = true; p.Seated = false; p.Pos = new(14.6, 0.05, 0); p.Vel = D3.Zero;
    void Go(double x, double z) => Is(Walk(w, p, x, z, 12), $"stuck at {p.Pos} on the way to {x}, {z}"); void Ui(string key, string ui) { w.Events.Clear(); Use(w, p, key, f); Is(w.Events.Any(e => e.Text == ui), $"{key} from {p.Pos}"); }
    Go(20, 0); Go(30.5, 0); Go(32.2, 0); Ui("market", "market"); Go(31, 5); Go(29.8, 10.4); Ui("yard", "shipyard"); Go(34, 5.5); Go(42, 10); Go(42, 15.2); Go(42.8, 16.5); FaceTo(w, p, new(42.8, 1.6, 18.15)); Is(w.Look(p)?.Key == "npc2", "bartender " + w.Look(p)); Go(42, 15.2); Go(42, 10); Go(38.6, 5); Go(38.6, -5); Go(33.5, -6); Go(30.5, -10); Go(30.5, -13.2); Go(32.6, -14.8); Go(32.6, -16.9); Ui("clinic", "clinic"); Go(32.6, -14); Go(30.5, -13.2); Go(30.5, -10); Go(32, -5); Go(39, -4); Go(39.5, 0);
    Go(49.5, 0); Is(Math.Abs(p.Pos.Y - StructureDef.GalY) < 0.1, "top of the stairs " + p.Pos); Go(55.9, 0); Ui("finance", "finance"); Go(50, 0); foreach (var (x, z) in new[] { (50.4, 10.2), (26.4, 10.2), (26.4, -10.2), (50.4, -10.2), (50.4, 0) }) { Go(x, z); Is(Math.Abs(p.Pos.Y - StructureDef.GalY) < 0.1, "fell off the gallery " + p.Pos); }
    Go(38.5, 0); Is(p.Pos.Y < 0.1, "down again " + p.Pos); Is(w.Breathable(p, out _, out _), "air");
});
(World w, Player p, Func<double, double, bool> go, Action<string, string> ui) Visit_(StructureDef d, string f, D3 at)
{
    var (w, p, s, c) = Docked(); Is(w.DefOf(w.Site(f)!) == d, "layout by type"); Empty(w); w.Submit("p1", new CCheat("dock " + f[5..] + " 1")); Run(w, 2); p.Frame = f; p.Walking = true; p.Seated = false; p.SuitOn = false; p.Up = D3.Up; p.Pos = at; p.Vel = D3.Zero;
    return (w, p, (x, z) => { Is(Walk(w, p, x, z, 40), $"stuck at {p.Pos} on the way to {x}, {z}"); return true; }, (key, ui) => { w.Events.Clear(); Use(w, p, key, f); Is(w.Events.Any(e => e.Text == ui), $"{key} from {p.Pos}: {w.Look(p)}"); });
}
/// Walks into every bay from the hall, if the door can be reached in a straight line from (x, z) beside it.
void Bays(World w, Player p, StructureDef d, Func<BerthDef, IEnumerable<D3>> way) { foreach (var b in d.Berths) { foreach (var q in way(b)) Is(Walk(w, p, q.X, q.Z, 60), $"{b.Name}: stuck at {p.Pos} on the way to {q}"); if (d.Tubes) { Is(w.InBay(p.Frame, d.Berths.IndexOf(b)) is { Tube: >= 1 } || !w.DoorIsOpen(p.Frame, d.Doors.FindIndex(x => x.B == b.Room)), $"{b.Name}: open onto vacuum with no tube"); continue; } foreach (var q in new[] { new D3(18, 0, 0), new D3(12, 0, 0), new D3(12, 0, 6), new D3(8, 0, 12), new D3(12, 0, 6), new D3(12, 0, 0), new D3(18, 0, 0) }.Select(b.Place)) Is(Walk(w, p, q.X, q.Z), $"{b.Name}: stuck at {p.Pos}"); } }
T("the Smelter: every counter, the bridges, the stairs both ways and the rooms off it, on foot", () => {
    var d = StructureDef.Smelter; const double L = StructureDef.SmLow, U = StructureDef.SmTop; var (w, p, Go, Ui) = Visit_(d, "home/st1", new(18, 0.05, 0)); void Y(double y, string what) => Is(Math.Abs(p.Pos.Y - y) < 0.1, $"{what}: {p.Pos}");
    Go(18, 12); Go(18.4, 18.4); Ui("market", "market"); Go(22.6, 18.4); Go(22.6, 23.2); Go(28.5, 23.2); FaceTo(w, p, new(28.5, 1.6, 25.6)); Is(w.Look(p)?.Key == "npc2", "cook " + w.Look(p)); Go(22.6, 23.2); Go(22.6, 18.4); Go(18.4, 18.4); Go(0, 18.2); Go(-18.4, 18.4); Ui("board", "board"); Go(-24, 18.4); Go(-26.5, 20.2); Go(-28.7, 21.6); Go(-28.7, 23); Ui("clinic", "clinic"); Go(-28.7, 21.6); Go(-26.5, 20.2); Go(-24, 18.4); Go(-18.4, 18.4);
    Go(-18.4, 0); Go(-18.4, -18.4); Ui("berths", "berths"); Go(-24, -18.4); Go(-24.6, -20.9); Ui("finance", "finance"); Go(-24, -18.4); Go(-18.4, -18.4); Go(0, -18.2); Go(18.4, -18.4); Ui("yard", "shipyard"); Go(22.5, -18.4); Go(22.5, -21.8); Go(32.6, -21.8); Go(32.6, -25); Go(32.6, -21.8); Go(22.5, -21.8); Go(22.5, -18.4); Go(18.4, -18.4); Go(18.2, 0);
    Go(7, 0); Y(0, "hearth"); Go(7, 7); Go(9.3, 7.9); Go(9.3, 9.3); Go(1.1, 9.3); Y(U, "charging deck"); Go(1.1, 7.2); Go(-7, 7); Go(-7, -7); Go(7, -7.4); Y(U, "round the furnace top"); Go(7, 7); Go(1.1, 7.2); Go(1.1, 9.3); Go(9.3, 9.3); Y(0, "down to the hearth"); Go(9.3, 7.9); Go(7, 7); Go(0, 7); Go(0, 18); Go(14, 18); Go(14, 7.6); Y(L, "casting floor"); Go(14, 2); Go(7.5, 2); Go(7.5, -8); Go(-8, -8); Go(-14, -8); Go(-14, -18); Y(0, "up the other stair");
    Bays(w, p, d, b => b.Turn switch { 0 => new[] { new D3(-18, 0, -18), new D3(-18, 0, 0) }, 3 => new[] { new D3(-18, 0, -18), new D3(0, 0, -18) }, 2 => new[] { new D3(18, 0, -18), new D3(18, 0, 0) }, _ => new[] { new D3(18, 0, 18), new D3(0, 0, 18) } }); Is(w.Breathable(p, out _, out _), "air");
    p.Pos = new(0, L + 1, 12); p.Vel = D3.Zero; double was = p.LegL; Run(w, 0.5); Is(p.LegL < was - 10, "stood in molten metal unhurt " + p.Pos);
});
T("the Gardens: every counter, all round the ring, the court and its gallery, on foot", () => {
    var d = StructureDef.Gardens; const double G = StructureDef.GaGal; var (w, p, Go, Ui) = Visit_(d, "home/st2", new(-19.8, 0.05, 0)); void Y(double y, string what) => Is(Math.Abs(p.Pos.Y - y) < 0.1, $"{what}: {p.Pos}");
    Go(-19.8, 0.4); Go(-14, 0); Go(-13.9, 7.9); Ui("board", "board"); Go(-13.9, 1); Go(-9.4, 0); Go(-7, 0); Go(-6.4, 6); Go(-6, 10); Go(-6, 15); Go(-6, 18.4); Go(-9.4, 18.6); Go(-9.4, 19.2); FaceTo(w, p, new(-9.4, 1.6, 21.4)); Is(w.Look(p)?.Key == "npc2", "tea keeper " + w.Look(p)); Go(-6, 18.4); Go(-6, 25); Go(0, 25.6); Go(6, 25.2); Go(6, 21); Go(8, 20.2); Go(8, 18.2); Ui("finance", "finance"); Go(8, 20.2); Go(6, 21); Go(6, 25.4); Go(13.6, 25.6);
    Go(13.6, 16.8); Go(19.8, 16.8); Go(19.8, 0); Go(14, 0); Go(14, -7.9); Ui("yard", "shipyard"); Go(14, 0); Go(6.6, 0); Go(6.4, 6.7); Go(-3.4, 6.7); Go(-3.4, 9); Go(3, 9); Go(4.8, 9); Y(G, "gallery"); Go(4.8, 10.9); foreach (var (x, z) in new[] { (10.9, 10.9), (10.9, -10.9), (-9.6, -10.9), (-9.9 - 0.4, -10.9) }) { Go(x, z); Y(G, "round the gallery"); } Go(4.8, -10.9); Go(10.9, -10.9); Go(10.9, 10.9); Go(4.8, 10.9); Go(4.8, 9); Go(-3.4, 9); Y(0, "down again");
    Go(-6.4, 6.4); Go(-6.4, -6); Go(-6, -10); Go(-6, -15.8); Ui("market", "market"); Go(-10, -16); Go(-10, -19.4); Go(-6, -20.6); Go(-6, -25); Go(0, -25.5); Ui("berths", "berths"); Go(0, -25.5); Go(6, -25); Go(6, -21.6); Go(4, -16); Go(2.6, -15.6); Ui("clinic", "clinic"); Go(4, -16); Go(6, -21.6); Go(6, -25.4); Go(0, -25.6); Go(0, -31);
    D3 At(double x, double z) => new(x, 0, z); Bays(w, p, d, b => b.Name switch { "Bay 1" => new[] { At(-11, -31), At(-13.6, -28), At(-13.6, -16.8), At(-19.8, -16.8) }, "Bay 2" => new[] { At(-19.8, 16.2) }, "Bay 3" => new[] { At(-19.8, 0), At(-6.6, 0), At(-6.3, 6.4), At(6.3, 6.4), At(6.6, 0), At(19.8, 0), At(19.8, -16.2) }, "Bay 4" => new[] { At(19.8, 16.2) }, "Bay 5" => new[] { At(19.8, -16.8), At(13.6, -16.8), At(13.6, -28), At(0, -31.2) }, _ => new[] { At(13.6, -28), At(13.6, 28), At(0, 31.4) } }); Is(w.Breathable(p, out _, out _), "air");
});
T("the Works: every counter, both streets, down to the line and under the hulls, on foot", () => {
    var d = StructureDef.Works; const double L = StructureDef.WkLow; var (w, p, Go, Ui) = Visit_(d, "home/st3", new(-14, 0.05, 0)); void Y(double y, string what) => Is(Math.Abs(p.Pos.Y - y) < 0.1, $"{what}: {p.Pos}"); D3 At(double x, double z) => new(x, 0, z);
    Go(-14, 13.9); Ui("board", "board"); Go(-14, 23.1); Ui("market", "market"); Go(-14, 18.5); Go(0, 18.5); Y(0, "bridge"); Go(14, 18.5); Go(14, 50); Go(14, 55.6); Go(13, 56.4); Go(9.5, 56.6); Go(9.5, 58); Ui("finance", "finance"); Go(9.5, 56.6); Go(13.6, 56); Go(14, 55); Go(14, 50); Go(0, 49.4); Go(-14, 50); Go(-14, 56); Go(-12.6, 58); Go(-7, 57.8); Ui("clinic", "clinic"); Go(-12.6, 58); Go(-14, 56); Go(-14, 50);
    Go(9.7, 48.6); Go(9.7, 44); Go(9.7, 41); Y(L, "the line"); Go(6.6, 40); Go(6.6, 31); Go(6.6, 31); Go(0, 27); Go(0, 18); Go(0, 10); Go(0, -8); Go(0, -20); Go(0, -24); Go(5, -24); Go(5.6, -36); Go(5.6, -47); Go(-6.4, -47); Go(-9.7, -40.4); Y(L, "still down"); Go(-9.7, -44); Go(-9.7, -48.6); Y(0, "up at the other end");
    Go(-14, -50); Go(-14, -56); Go(-14.4, -62.6); Go(-9.6, -62.8); Go(-9.6, -63.3); FaceTo(w, p, new(-9.6, 1.6, -65.05)); Is(w.Look(p)?.Key == "npc2", "cook " + w.Look(p)); Go(-9.6, -62.6); Go(-14.4, -62.6); Go(-14, -56); Go(-14, -50); Go(14, -50); Go(14, -56); Go(13.6, -61.4); Go(14, -56); Go(14, -50); Go(14, -23.1); Ui("yard", "shipyard"); Go(14, -13.9); Ui("berths", "berths"); Go(14, -18.5); Go(-14, -18.5); Go(-14, -37);
    Bays(w, p, d, b => b.Turn == 0 ? new[] { At(-14, b.At.Z) } : p.Pos.X < 0 ? new[] { At(-14, 18.5), At(14, 18.5), At(14, b.At.Z) } : new[] { At(14, b.At.Z) }); Is(w.Breathable(p, out _, out _), "air");
});
T("the Warren: every counter, the alleys, both galleries, the bridge and the rooms off them, on foot", () => {
    var d = StructureDef.Warren; const double U = StructureDef.WaG1, V = StructureDef.WaG2; var (w, p, Go, Ui) = Visit_(d, "home/st4", new(15.6, 0.05, -16)); void Y(double y, string what) => Is(Math.Abs(p.Pos.Y - y) < 0.1, $"{what}: {p.Pos}"); void Sees(string id, D3 at) { FaceTo(w, p, at); Is(w.Look(p)?.Key == id, $"{id} from {p.Pos}, saw {w.Look(p)?.Key}"); } D3 At(double x, double z) => new(x, 0, z);
    Go(15.6, -19); Go(9.4, -19); Ui("yard", "shipyard"); Go(15.6, -19); Go(15.6, -4.1); Go(6, -4.1); Go(3, -4.1); Go(-0.6, -4.1); Go(-0.6, -10); Go(-2.1, -13); Go(-2.1, -27.5); Go(-2.1, -10); Go(2.6, -4); Go(2.6, 3); Go(5.6, 3); Go(10, 3); Go(11.9, 3); Sees("npc4", new(11.6, 1.6, 1.5)); Go(10, 4); Sees("npc2", new(9.6, 1.6, 6.2)); Go(11.9, 3); Go(15, 3); Go(15, 12.5); Ui("market", "market"); Go(15, 7.4);
    Go(15.5, 27); Go(2.1, 27); Go(2.1, 11); Go(0, 10.2); Go(0, 7.4); Ui("board", "board"); Go(0, 9.8); Go(-4.8, 10.6); Go(-4.8, 5.6); Y(U, "first gallery"); Go(-6.2, 5.4); Go(-6.2, 11.2); Go(6.0, 11.2); Go(5.8, 8.8); Go(6.2, 4.3); Go(9, 4.3); Sees("npc13", new(10.6, U + 1.6, 4.2)); Go(6.2, 4.3); Go(6.2, -8.7); Go(4.8, -8.7); Go(4.8, -3.4); Y(V, "second gallery"); Go(6.2, -3.4); Go(6.2, 0); Go(-6.2, 0.1 - 0.4); Y(V, "the bridge"); Go(-10, -0.7); Sees("npc14", new(-10.2, V + 1.6, 1.5)); Go(-6.2, -0.7); Go(-6.2, -11); Go(-6.2, 0); Go(6.2, -0.1); Go(6.2, -3.4); Go(4.8, -3.4); Go(4.8, -8.7); Go(6.2, -8.7); Go(6.2, -11.2); Go(-6.2, -11.2); Go(-6.2, 5.4); Go(-4.8, 5.4); Go(-4.8, 11); Y(0, "down again");
    Go(-3.3, 11); Go(-3.3, 4.1); Go(-15.5, 4.1); Go(-15.5, -3.6); Go(-11.6, -3.6); Go(-9.2, -4.4); Ui("clinic", "clinic"); Go(-11.6, -3.6); Go(-15.5, -3.6); Go(-15.5, -13.5); Ui("berths", "berths"); Go(-15.5, 17); Go(-10.8, 17); Ui("finance", "finance"); Go(-15.5, 17); Go(-15.5, 27); Go(-15.5, 17);
    Bays(w, p, d, b => b.Name switch { "Bay 1" => new[] { At(-15.5, -27.5), At(15.5, -27.5), At(15.5, -16.2) }, "Bay 2" => new[] { At(15.5, 16.2) }, "Bay 3" => new[] { At(15.5, 27.5), At(-15.5, 27.5), At(-15.5, -16.2) }, "Bay 4" => new[] { At(-15.5, 16.2) }, "Bay 5" => new[] { At(-15.5, -27.5), At(0, -27.5) }, _ => new[] { At(0, -27.5), At(15.5, -27.5), At(15.5, 27.5), At(0, 27.5) } }); Is(w.Breathable(p, out _, out _), "air");
});
T("a save from before the Warren was built finds it open for trade", () => { var w = New(); Run(w, 2); w.Econ.Stations.RemoveAll(s => s.Id == "home/st4"); foreach (var t in w.Econ.Traders) { if (t.To == "home/st4") t.To = "home/st0"; if (t.From == "home/st4") t.From = "home/st0"; } var v = World.Load(w.Save()); Is(v.Econ.Stations.Count == w.Econ.Stations.Count + 1 && v.Econ.St("home/st4").Ask("ration") > 0, "stations"); Run(v, 130); Is(v.Prices.Count >= 4, "prices"); });
T("derelicts: in from +x, and every container, log, terminal and recorder within reach", () => {
    foreach (var (id, way) in new (string, D3[][])[] {
        ("wk0", new D3[][] { new D3[] { new(6, 2, 6), new(1, 2, 6), new(-1.6, 1.4, 8.7) }, new D3[] { new(1.4, 1.4, 7) }, new D3[] { new(-1.4, 1.2, 3.4) }, new D3[] { new(0, 1.4, 4) }, new D3[] { new(0, 1.2, 1), new(0, 1.2, -3.8), new(2.4, 1.4, -3.8) }, new D3[] { new(0, 1.2, -3.8), new(0, 1.2, -7.6), new(0, 1.3, -8.8) }, new D3[] { new(1.2, 1.3, -8.8) }, new D3[] { new(-1.4, 1.2, -8) } }),
        ("wk1", new D3[][] { new D3[] { new(9, 2, 0.5), new(0.8, 1.2, 0.5), new(0.8, 1, 6.4), new(2.5, 0.2, 6.6) }, new D3[] { new(-1.1, 0.2, 9.4) }, new D3[] { new(2.8, 0.4, 8.5), new(2.8, 0, 12), new(2.8, 0, 14.6) }, new D3[] { new(2.8, 0, 12), new(2.8, 0.6, 8), new(0, 1.2, 0.5), new(0, 1.4, -4.6), new(-0.2, 1.3, -6.6) }, new D3[] { new(0, 1.3, -5.3), new(0, 4, -5.3), new(0, 4, -6.8), new(2.6, 4, -6.8) }, new D3[] { new(0, 4, -6.8), new(0, 4, -11.4), new(0.2, 4.2, -12.6) }, new D3[] { new(1.6, 4.1, -12.4) }, new D3[] { new(-1.4, 4, -12) } }),
        ("wk2", new D3[][] { new D3[] { new(9, 1.2, 1.9), new(0, 1.2, 1.9), new(0, 1.2, 7.6), new(-0.7, 0.9, 9.6) }, new D3[] { new(0.8, 0.8, 9.8) }, new D3[] { new(0, 1.2, 5), new(0, 1.2, -2.2) }, new D3[] { new(0, 1.2, -6), new(0, 1.2, -9) }, new D3[] { new(-0.8, 1.2, -8.2) }, new D3[] { new(0.8, 1.2, -9.8) }, new D3[] { new(0, 1.2, -10.4), new(0, 1.2, -12.4), new(0, 1.3, -14) }, new D3[] { new(1, 1.2, -13.6) }, new D3[] { new(-0.9, 1.1, -12.8) } }) })
    {
        var w = New(); Quiet(w); w.Raiders.Clear(); /* the way in, not a fight */ var f = "home/" + id; var d = w.DefOf(w.Site(f)!); var p = w.Players[0]; p.Frame = f; p.Pos = new(16, 2, id == "wk1" ? 0.5 : id == "wk2" ? 1.9 : 6); p.Vel = D3.Zero; p.Walking = false; p.Seated = false; p.SuitOn = true; p.Rot = Quat.Identity; var left = d.Fixtures.Where(x => x.Room != 2 && x.Kind is not (Fx.Strip or Fx.Part or Fx.Clamp or Fx.Isolator or Fx.Seal) && x.Id is not ("box3" or "box4")).Select(x => x.Id).ToHashSet();
        Is(d.Fixtures.Count(x => x.Kind == Fx.Container) == 6 && d.Doors[2].Name == "Vault" && !d.Doors[2].Hole, id + " parts"); foreach (var x in d.Fixtures) Is(d.Solids.Count(q => q.Mat != "prop" && q.Box.Grow(-0.02).Hits(x.Box)) == 0, $"{id} {x.Id} is stuck in a wall");
        void Fly(D3 to) { for (int t = 0; t < 60 * 25; t++) { if ((p.Pos - to).Length < 0.25) return; var v = (to - p.Pos) * 0.9; if (v.Length > 1.6) v = v.Norm() * 1.6; var a = (v - p.Vel) * 2; if (a.Length > 1) a = a.Norm(); a = p.Rot.Inv() * a; w.Submit("p1", new CInput(new() { X = a.X, Y = a.Y, Z = a.Z })); w.Tick(); p.SuitO2 = p.SuitBattery = 100; } Is(false, $"{id}: stuck at {p.Pos} on the way to {to}"); }
        void Look(string id2) { var to = d.Fix(id2).Box.Center; p.Rot = Quat.Look(to - p.Eye, D3.Up); p.Pitch = 0; if (w.Look(p)?.Key == id2) left.Remove(id2); }
        foreach (var leg in way) { foreach (var q in leg) Fly(q); foreach (var x in left.ToList()) Look(x); p.Rot = Quat.Identity; }
        Is(left.Count == 0, $"{id}: out of reach: {string.Join(", ", left)}"); w.Wrecks.First(x => x.Id == f).VaultOpen = true;
        foreach (var q in id switch { "wk0" => new D3[] { new(0, 1.2, -7.4), new(0, 1.2, -3.8), new(-2.6, 1.2, -3.8) }, "wk1" => new D3[] { new(0, 4, -9.6), new(0, 4, -2), new(0, 1.2, 0.5), new(-1.8, 1, 8), new(-1.8, -0.1, 12.2), new(-1.8, 0, 15.4) }, _ => new D3[] { new(0, 1.2, -10), new(0, 1.2, 8), new(0, 1.1, 12.7) } }) Fly(q);
        left = new() { "box3", "box4" }; foreach (var x in left.ToList()) Look(x); Is(left.Count == 0, $"{id} vault: out of reach: {string.Join(", ", left)}");
    }
});
(World w, Player p) Out(string site, D3 at, params string[] kit) { var w = New(); Quiet(w); Empty(w); var p = w.Players[0]; Float(p, site, at); p.Bag.Clear(); foreach (var k in kit) p.Give(k); if (kit.Length > 0) w.Ready(p, kit[0]); return (w, p); }
void Float(Player p, string site, D3 at) { p.Frame = site; p.Pos = at; p.Vel = D3.Zero; p.Walking = p.Seated = false; p.Up = D3.Up; p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; p.Rot = Quat.Identity; p.Pitch = 0; }
void Face(World w, Player p, string site, Fixture f, string? key = null, Box? box = null)
{   // hang in front of something with it in view
    var b = box ?? f.Box; var side = f.Face.Perp(); var up = side.Cross(f.Face); foreach (var r in new[] { 1.3, 1.1, 1.6, 0.9 }) foreach (var (u, v) in new[] { (0, 0), (0.5, 0), (-0.5, 0), (0, 0.5), (0, -0.5), (0.6, 0.6), (-0.6, 0.6), (0.6, -0.6), (-0.6, -0.6) }) foreach (var dir in box == null ? new[] { f.Face } : new[] { f.Face, side, side * -1, up, up * -1 })
    {
        var at = b.Center + dir * r + side * u + up * v; if (w.DefOf(w.Site(site)!).Solids.Any(s => (s.Box.Closest(at) - at).Length < 0.42) || w.DefOf(w.Site(site)!).Rocks.Any(k => k.Touch(at).gap < 0.42)) continue; Float(p, site, at); p.Rot = Quat.Look(b.Center - at, D3.Up); if (w.Look(p)?.Key == (key ?? f.Id)) return;
    }
    Is(false, $"{site} {key ?? f.Id} cannot be reached: {w.Look(p)?.Key}");
}
/// E, or the left mouse button where the thing in hand does the work
MoveInput Act(World w, Player p) { bool tool = w.Look(p) is { Tool: true }; return new() { Use = !tool, Fire = tool }; }
void Hold(World w, Player p, double t) { w.Submit(p.Id, new CInput(Act(w, p))); Run(w, t); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }
void Alt(World w, Player p) { w.Submit(p.Id, new CInput(new() { Alt = true })); Run(w, 0.05); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }
Player Friend(World w, string id, string site) { var q = new Player { Id = id, Name = id }; Float(q, site, new(0, 60, 0)); w.Players.Add(q); return q; }
Fixture Seam(World w, string site, int kind) { foreach (var f in w.DefOf(w.Site(site)!).Fixtures.Where(f => f.Idx == kind)) return f; throw new Exception("no seam"); }
Rig Anchor(World w, Player p, string site, Fixture f) { p.Load = new() { Big = "extractor", Items = new() { ["extractor"] = 1 } }; p.Bag.Clear(); p.Give("icell"); w.Ready(p, "icell"); Face(w, p, site, f); Hold(w, p, 3); var r = w.RigOn(site, f.Id)!; Is(r != null && p.Load == null, "not anchored"); var c = Part(w, r!, "cell"); Face(w, p, site, f, $"rig{r!.Id}.cell", c); Hold(w, p, 1.2); Is(!p.Has("icell") && r.Power > 14000, "no cell " + r.Power); return r; }
Box Part(World w, Rig r, string part) { var f = w.SeamOf(r); var (o, x, y, z) = World.Stand(f); var (a, b, c, s) = part switch { "cell" => (0.72, 1.3, 0.2, 0.44), "base" => (-0.8, 0.95, -0.15, 0.4), "body" => (0.0, 1.32, 0.3, 0.62), _ => (-0.6 + 0.4 * (part[3] - '0'), 0.62, 0.62, 0.4) }; return Box.At(o + x * a + y * b + z * c, s, s, s); }

T("salvage: every strip, machine, clamp and isolator in the wrecks is clear of the furniture and can be reached", () =>
{
    foreach (var id in new[] { "wk0", "wk1", "wk2" })
    {
        var site = "home/" + id; var (w, p) = Out(site, new(30, 2, 0), "torch"); var d = w.DefOf(w.Site(site)!); var mine = d.Fixtures.Where(f => f.Kind is Fx.Strip or Fx.Part or Fx.Clamp or Fx.Isolator).ToList();
        foreach (var f in mine) { if (f.Kind != Fx.Clamp) { foreach (var s in d.Solids) Is(!s.Box.Grow(-0.02).Hits(f.Box), $"{id} {f.Id} is inside a {s.Mat} {s.Box}"); foreach (var o in d.Fixtures) if (o != f && o.Kind is not (Fx.Clamp or Fx.Ore)) Is(!o.Box.Grow(-0.02).Hits(f.Box), $"{id} {f.Id} overlaps {o.Id}"); foreach (var q in d.Doors) Is(!q.Box.Hits(f.Box), $"{id} {f.Id} blocks {q.Name}"); } Face(w, p, site, f); }
        Is(mine.Count(f => f.Kind == Fx.Part) == 4, "machines");
    }
});
T("salvage: cut a machine loose, carry it out, stow it, and break it down", () =>
{
    const string site = "home/wk0"; var (w, p) = Out(site, new(30, 2, 0), "torch"); var d = w.DefOf(w.Site(site)!); Face(w, p, site, d.Fix("part2")); Is(w.Look(p)!.Use == "", "free before its clamps are cut");
    for (int k = 0; k < 4; k++) { Face(w, p, site, d.Fix($"clamp2_{k}")); Hold(w, p, 2.7); Is(w.ClampCut(site, 2, k), "clamp " + k); } Is(p.Torso == 100, "avionics bite"); Face(w, p, site, d.Fix("part2")); Hold(w, p, 1.5); Is(p.Load?.Big == "avionics" && w.PartGone(site, 2), "not in hand"); Alt(w, p); Is(p.Load == null && w.Lying(site).Count == 1, "put down"); var dr = w.Drops.Last(); Is(dr.Big == "avionics", dr.Big);
    p.Rot = Quat.Look(World.BoxOf(dr).Center - p.Pos, D3.Up); Hold(w, p, 0.2); Is(p.Load?.Big == "avionics" && w.Lying(site).Count == 0, "pick up"); var s = w.Ships[0]; s.Cargo.Clear(); var hold = s.Def.Fix("hold").Box.Center; p.Frame = s.Id; p.Walking = true; p.Pos = new(-1.2, 0.02, 8); FaceTo(w, p, hold); Is(w.Look(p)?.Use.StartsWith("stow") == true, "stow: " + w.Look(p)); Hold(w, p, 0.6); Is(p.Load == null && s.Cargo.GetValueOrDefault("avionics") == 1, "stowed");
    w.Submit("p1", new CSlot("hold", s.Grid.S.FindIndex(x => x?.Id == "avionics"), "pack")); w.Tick(); Is(p.Load?.Big == "avionics" && !p.Bag.ContainsKey("avionics") && !s.Cargo.ContainsKey("avionics"), "a machine went in a pack"); Hold(w, p, 0.6); s.Slots[0].Module = "fabricator"; s.Slots[0].Recipe = ""; w.Submit("p1", new CItem("machine", "0:un_avionics", 1)); Run(w, 60); Is(s.Cargo.GetValueOrDefault("electronics") == 5, "broken down: " + string.Join(",", s.Cargo));
});
T("salvage: cutting into a live machine hurts everybody near it; shutting it off first does not", () =>
{
    const string site = "home/wk0"; foreach (bool shut in new[] { true, false }) { var (w, p) = Out(site, new(30, 2, 0), "torch"); var d = w.DefOf(w.Site(site)!); if (shut) { Face(w, p, site, d.Fix("iso1")); Hold(w, p, 1.3); Is(w.IsolatorShut(site, 1), "valve"); } Face(w, p, site, d.Fix("clamp1_0")); Is(shut == (w.Look(p)!.Alt == ""), "warning: " + w.Look(p)!.Alt); Hold(w, p, 2.7); Is(shut == (p.ArmL == 100), $"shut {shut}: arm {p.ArmL}"); Is(!p.Dead && w.ClampCut(site, 1, 0) && w.IsolatorShut(site, 1), "after"); var arm = p.ArmL; Face(w, p, site, d.Fix("clamp1_1")); Hold(w, p, 5.5); Is(p.ArmL == arm, "twice"); }
});
T("salvage: two people on one machine share the work and only one takes it; strips run out", () =>
{
    const string site = "home/wk0"; var (w, p) = Out(site, new(30, 2, 0), "torch"); var q = Friend(w, "p2", site); q.Give("torch"); w.Ready(q, "torch"); var d = w.DefOf(w.Site(site)!); Face(w, p, site, d.Fix("clamp2_0")); Face(w, q, site, d.Fix("clamp2_3")); foreach (var x in new[] { p, q }) w.Submit(x.Id, new CInput(Act(w, x))); Run(w, 2.6); Is(w.ClampCut(site, 2, 0) && w.ClampCut(site, 2, 3), "both at once");
    foreach (var x in new[] { p, q }) w.Submit(x.Id, new CInput(default)); w.Tick(); w.WreckAt(site)!.Cut["part2"] = 15; Face(w, p, site, d.Fix("part2")); q.Pos = p.Pos; q.Rot = p.Rot; foreach (var x in new[] { p, q }) w.Submit(x.Id, new CInput(Act(w, x))); Run(w, 1.6); Is((p.Load != null) != (q.Load != null), $"{p.Load?.Big} {q.Load?.Big}");
    p.Load = null; w.Submit("p1", new CInput(default)); w.Tick(); var f = d.Fix("strip0"); int n = w.StripMax(site, f); Face(w, p, site, f); Hold(w, p, 2.7 * n + 4); Is(w.StripLeft(site, f) == 0 && p.Bag.GetValueOrDefault("scrap") + p.Bag.GetValueOrDefault("steel") == n, $"{n}: " + string.Join(",", p.Bag)); Is(w.Look(p)?.Key != "strip0", "still there");
});
T("hands: the chosen quick slot is in hand; left mouse uses it, E only uses the world", () =>
{
    const string site = "home/fd0"; var (w, p) = Out(site, new(0, 60, 0)); foreach (var (id, n) in new[] { ("ration", 2), ("drill", 1), ("cuprite", 1) }) p.Give(id, n); p.Grid.Fix(p.Bag, World.PackSlots); int At(string id) => p.Grid.S.FindIndex(s => s?.Id == id) + 1; void In(MoveInput m, double t) { w.Submit("p1", new CInput(m)); Run(w, t); w.Submit("p1", new CInput(default)); Run(w, 0.05); }
    In(new() { Pick = At("ration") }, 0.05); Is(p.InHand == "ration", "in hand: " + p.InHand); p.Food = 30; In(new() { Use = true }, 1); Is(p.Bag["ration"] == 2, "E ate it"); In(new() { Fire = true }, 0.3); Is(p.Bag["ration"] == 2, "a short click ate it"); In(new() { Fire = true }, 3); Is(p.Bag["ration"] == 1 && p.Food > 70, "one click, one ration: " + p.Bag["ration"]);
    var f = Seam(w, site, 0); Face(w, p, site, f); int top = w.TopLeft(site, f); Is(w.Look(p)!.Use == "" && w.Look(p)!.Alt.StartsWith(At("drill").ToString()), "says which key: " + w.Look(p)!.Alt); p.Food = 30; In(new() { Use = true }, 3); Is(w.TopLeft(site, f) == top, "drilled without the drill"); Is(w.Look(p) != null, "lost sight");
    In(new() { Pick = At("drill") }, 0.05); Face(w, p, site, f); In(new() { Use = true }, 3); Is(w.TopLeft(site, f) == top, "E drills"); Face(w, p, site, f); In(new() { Fire = true }, 3); Is(w.TopLeft(site, f) == top - 1, "left mouse does not drill"); p.Rot = Quat.Look(f.Face, D3.Up); w.Submit("p1", new CInput(new() { Fire = true })); Run(w, 1); Is(p.Hold > 0 && p.HoldId == "hand:drill", "does not turn in the open"); w.Submit("p1", new CInput(default)); Run(w, 0.05);
    p.Bag.Remove("drill"); Is(p.InHand == "", "still holding what is gone"); Is(World.Load(w.Save()).Players[0].Slot == p.Slot, "saved"); p.Bag.Clear(); p.Grid.S.Clear(); p.Give("ration"); p.Grid.Fix(p.Bag, World.PackSlots); (p.Grid.S[0], p.Grid.S[20]) = (null, p.Grid.S[0]); Is(w.Ready(p, "ration") && p.Slot < 9 && p.InHand == "ration", "fetched from the pack");
    p.Load = new() { Big = "pump", Items = new() { ["pump"] = 1 } }; Is(p.InHand == "", "both hands are full");
});
T("heavy loads: one at a time, put down where there is weight they rest on the floor, and death drops them", () =>
{
    var w = New(); Quiet(w); Empty(w); var p = w.Players[0]; var s = w.Ships[0]; p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(0, 0.02, 8.5); p.Rot = Quat.Identity; p.Pitch = 0; s.Cargo.Clear(); s.Cargo["pump"] = 2; Run(w, 0.2); w.Submit("p1", new CItem("take", "pump")); w.Tick(); w.Submit("p1", new CItem("take", "pump")); w.Tick(); Is(p.Load != null && s.Cargo["pump"] == 1 && !p.Has("pump"), "one only"); Is(!p.Fits("pump"), "fits a pack"); Alt(w, p); var d = w.Drops.Single(); Is(d.Frame == s.Id && Math.Abs(d.Pos.Y) < 0.03, "floor " + d.Pos); Is(s.Def.Solids.All(x => !x.Box.Grow(-0.01).Hits(World.BoxOf(d))), "in a wall");
    var v = World.Load(w.Save()); Is(v.Save() == w.Save() && v.Drops[0].Big == "pump", "saved"); w.Submit("p1", new CItem("take", "pump")); w.Tick(); Is(p.Load != null, "second"); w.Kill(p, "test"); Is(p.Load == null && w.Drops.Count(x => x.Big == "pump") == 2, "dropped on death");
    var u = New(); Quiet(u); Empty(u); var c = u.Players[0]; c.Frame = u.Ships[0].Id; c.Walking = true; c.Up = D3.Up; c.Pos = new(0, 0.02, 8.5); c.Rot = Quat.Identity; c.Pitch = 0; c.Bag.Clear(); c.Load = new() { Big = World.Canister, Items = new() { ["ferrite"] = 8 } }; Alt(u, c); var e = u.Drops.Single().Pos + D3.Up * 0.3 - c.Eye; c.Pitch = Math.Atan2(e.Y, e.With(1, 0).Length); Run(u, 0.1); Is(u.Look(c)?.Use == "empty into your pack", "old canister " + u.Look(c)); Hold(u, c, 0.3); Is(c.Load == null && c.Bag.GetValueOrDefault("ferrite") == 8 && u.Drops.Count == 0, "an old canister empties");
});
T("extractors: anchor, power, dig, warn once, empty, lift off; the seam runs out for good", () =>
{
    const string site = "home/fd0"; var (w, p) = Out(site, new(0, 60, 0)); var f = Seam(w, site, 0); int deep = w.DeepLeft(site, f); var r = Anchor(w, p, site, f); double t = w.Now; w.Now += 900; var n = w.Read(r); Is(n.State == RigState.Running && n.Ore == 10 && n.Left == deep - 10, $"a quarter of an hour: {n}"); int msgs = 0; w.Events.Clear(); w.Now += 3600 * 2; for (int i = 0; i < 70 * 60; i++) { w.Tick(); msgs += w.Events.Count(e => e.Text.StartsWith("Extractor at")); w.Events.Clear(); p.SuitO2 = 100; } n = w.Read(r); Is(n.State == RigState.Full && n.Ore == 40, "" + n); Is(msgs == 1, "told " + msgs);
    Face(w, p, site, f, $"rig{r.Id}.base", Part(w, r, "base")); Is(w.Look(p)!.Use == "", "lifted with a full rack"); for (int i = 0; i < 4; i++) { Face(w, p, site, f, $"rig{r.Id}.can{i}", Part(w, r, "can" + i)); p.Bag.Remove("ferrite"); if (i == 3) { p.Bag.Clear(); p.Give("cuprite", 27); Hold(w, p, 0.8); Is(p.Bag["ferrite"] == 3 && w.InCan(r, i, w.Read(r)) == 7, "fills what room there is"); Hold(w, p, 0.1); Is(w.Look(p) is { Use: "", Alt: "your pack is full" }, "" + w.Look(p)); p.Bag.Clear(); w.Submit("p1", new CInput(default)); w.Tick(); } Hold(w, p, 0.8); Is(p.Load == null && p.Bag.GetValueOrDefault("ferrite") == (i == 3 ? 7 : 10), "canister " + i); Is(w.InCan(r, i, w.Read(r)) == 0, "emptied"); p.Bag.Remove("ferrite"); }
    Face(w, p, site, f, $"rig{r.Id}.base", Part(w, r, "base")); Hold(w, p, 3.4); Is(p.Load?.Big == "extractor" && w.Rigs.Count == 0 && w.DeepLeft(site, f) == deep - 40, $"lifted {p.Load?.Big} {w.DeepLeft(site, f)} of {deep}"); p.Load = null; int got = 40; r = Anchor(w, p, site, f); for (int i = 0; i < 20; i++) { r.Power = World.CellLife; w.Now += 3600; w.Settle(r); got += r.Cans.Sum(); Array.Clear(r.Cans); } Is(got == deep && w.Read(r).State == RigState.WorkedOut, $"{got} of {deep}");
});
T("extractors: one long look and many short ones agree, through a save as well", () =>
{
    const string site = "home/fd0"; var (w, p) = Out(site, new(0, 60, 0)); var f = Seam(w, site, 1); var a = Anchor(w, p, site, f); var v = World.Load(w.Save()); var b = v.Rigs[0]; for (int i = 0; i < 977; i++) { w.Now += 3.7; w.Settle(a); } v.Now = w.Now; var (x, y) = (w.Read(a), v.Read(b)); Is(x.Ore == y.Ore && Math.Abs(x.Part - y.Part) < 1e-6 && Math.Abs(x.Power - y.Power) < 1e-3, $"{x} / {y}"); v = World.Load(w.Save()); Is(v.Save() == w.Save(), "round trip");
});
T("extractors: they stop while their owner is away, strangers cannot empty them, and each player has a limit", () =>
{
    const string site = "home/fd0"; var (w, p) = Out(site, new(0, 60, 0)); var q = Friend(w, "p2", site); var f = Seam(w, site, 0); var r = Anchor(w, p, site, f); w.Now += 900; w.Connect(p, false); w.Now += 36000; Is(w.Read(r) is { Ore: 10, State: RigState.Waiting }, "away " + w.Read(r)); w.Connect(p, true); Is(w.Read(r).Ore == 10, "back"); w.Now += 900; Is(w.Read(r).Ore == 20, "goes on " + w.Read(r));
    void Try(bool may) { Face(w, q, site, f, $"rig{r.Id}.can0", Part(w, r, "can0")); Is(w.Look(q)!.Use != "" == may, "look " + w.Look(q)); Hold(w, q, 0.8); Is(q.Has("ferrite") == may && q.Load == null, "take"); q.Bag.Remove("ferrite"); } Try(false); w.Rules.Protect = Protection.OfflineSafe; Try(true); w.Connect(p, false); w.Now += 900; Try(false); w.Rules.Protect = Protection.PvP; w.Settle(r); r.Cans[0] = 5; Try(true); w.Connect(p, true);
    w.Rules.RigsEach = 2; int set = 1; foreach (var g in w.DefOf(w.Site(site)!).Fixtures.Where(g => g != f).Take(2)) { p.Load = new() { Big = "extractor", Items = new() { ["extractor"] = 1 } }; Face(w, p, site, g); Hold(w, p, 3); if (p.Load == null) set++; } Is(set == 2 && w.Rigs.Count == 2, "limit " + set);
});
T("ten thousand extractors cost the tick nothing", () =>
{
    var w = New(); Quiet(w); var f = w.DefOf(w.Site("home/fd0")!).Fixtures; for (int i = 0; i < 10000; i++) w.Rigs.Add(new() { Id = i, Owner = "p1", Site = "home/fd0", Seam = f[i % f.Count].Id, Kind = f[i % f.Count].Idx, Power = 1e9 }); Run(w, 1); var sw = Stopwatch.StartNew(); Run(w, 20); var us = sw.Elapsed.TotalMicroseconds / 1200; Is(us < 2500 * Slow.K, $"{us:0} us a tick"); Console.Write($"{us:0} us a tick  ");
});
T("stripped wrecks and worked-out clusters are replaced once everybody has gone, the same way after a save", () =>
{
    var (w, p) = Out("home/wk0", new(30, 2, 0)); var s = w.Ships[0]; s.Pos = w.SiteNow["home/wk0"].pos + new D3(100, 0, 0); s.Target = "home/wk0"; var k = w.WreckAt("home/wk0")!; k.Touched = 1; k.RecorderTaken = true; foreach (var l in k.Loot.Values) l.Clear(); for (int j = 0; j < 4; j++) k.Cut["part" + j] = 63; w.Drops.Add(new() { Id = 900, Frame = "home/wk0", Items = new() { ["scrap"] = 1 }, Expires = 1e12 }); foreach (var f in w.DefOf(w.Site("home/fd0")!).Fixtures) w.Mined["home/fd0" + f.Id] = World.OreMax(f); w.Charted.Add("home/fd0"); w.Now += 61; Run(w, 0.1); Is(w.Site("home/wk0") != null, "replaced under somebody's feet"); Is(w.Site("home/fd0") == null && w.Site("home/fd0-1") != null && w.Mined.Keys.All(x => !x.StartsWith("home/fd0ore")) && !w.Charted.Contains("home/fd0"), "cluster");
    p.Frame = "home/st0"; p.Pos = w.DefOf(w.Site("home/st0")!).Clinic; p.Walking = true; s.Pos = w.SiteNow["home/st0"].pos + new D3(5000, 0, 0); w.Now += 61; Run(w, 0.1); Is(w.Site("home/wk0") == null && w.WreckAt("home/wk0-1") is { Touched: 0 } && s.Target == "" && w.Drops.All(x => x.Id != 900) && w.Wrecks.Count == 3 && w.Sys.Sites.Count == 13 + w.Sys.Cities.Count, $"wreck: {string.Join(" ", w.Sys.Sites.Select(x => x.Id))}, target {s.Target}, {w.Wrecks.Count} wrecks, drops {w.Drops.Count}, frame {p.Frame}, dist {(s.Pos - (w.SiteNow.TryGetValue("home/wk0", out var q0) ? q0.pos : D3.Zero)).Length:0}"); Is(w.DefOf(w.Site("home/wk0-1")!) == StructureDef.WreckOf("wk1"), "kind"); var v = World.Load(w.Save()); Is(v.Save() == w.Save() && v.Sys.Sites.Select(x => x.Id + x.Name + x.Sma).SequenceEqual(w.Sys.Sites.Select(x => x.Id + x.Name + x.Sma)), "round trip"); Run(w, 3); Run(v, 3);
    for (int i = 0; i < 40; i++) w.Players.Add(new() { Id = "x" + i, Frame = "home/st0", Pos = p.Pos, Walking = true, God = true }); for (int i = 0; i < 12; i++) { w.Now += 61; Run(w, 0.05); } Is(w.Wrecks.Count == 13 && w.Sys.Sites.Count(x => x.Def == "field") == 13, $"more people, more places: {w.Wrecks.Count}"); Is(w.Sys.Sites.Select(x => x.Id).Distinct().Count() == w.Sys.Sites.Count, "ids"); v = World.Load(w.Save()); Is(v.Sys.Sites.Select(x => x.Id).OrderBy(x => x).SequenceEqual(w.Sys.Sites.Select(x => x.Id).OrderBy(x => x)) && v.Sys.Sites.Select(x => x.Sma).Sum() is var m && Math.Abs(m - w.Sys.Sites.Sum(x => x.Sma)) < 1, "extra places saved"); foreach (var x in w.Sys.Sites.Where(x => x.Ground == "")) foreach (var b in w.Sys.Bodies) Is((w.SiteNow[x.Id].pos - w.BodyNow[b.Id]).Length > b.R * 1.2, x.Name + " in " + b.Name);
});
T("a save from before salvage opens with the new goods on sale", () => { var w = New(); Run(w, 1); foreach (var s in w.Econ.Stations) foreach (var g in new[] { "torch", "icell", "extractor", "pump" }) { s.Stock.Remove(g); s.Target.Remove(g); s.Made.Remove(g); } var v = World.Load(w.Save()); var st = v.Econ.St("home/st3"); Is(st.Stock["torch"] > 0 && st.Ask("torch") > 0 && st.Stock["pump"] >= 0 && v.Econ.St("home/st0").Stock["extractor"] > 0, "shelves"); Run(v, 70); });

T("docking at every station from every side, round whatever stands on it", () => {
    foreach (var st in new[] { "home/st0", "home/st1", "home/st2", "home/st3", "home/st4" }) foreach (var d in new D3[] { new(0, -1, 0), new(1, 0.1, 0), new(-1, -0.4, 0), new(0.1, -0.3, 1), new(0.2, -1, -0.4), new(1, 1, 0) })
    {
        var w = New(); Quiet(w); var s = w.Ships[0]; Empty(w); foreach (var o in w.Econ.Traders) o.Port = ""; var (c, v) = w.SiteNow[st]; s.Pos = c + d.Norm() * 900; s.Vel = v; s.Target = st; w.SetAutopilot(s, 2); double t = 0; while (s.Dock != DockState.Docked && t < 300) { Run(w, 1); t++; } Is(s.Dock == DockState.Docked && s.Hull == 100, $"{w.Site(st)!.Type} from {d}: {s.Dock} {s.ApNote} hull {s.Hull}");
    }
});
T("outposts: camps stand on solid ground in every system, never on a giant, levelled, and a ship docks at one from above and from the side", () => {
    foreach (var seed in new ulong[] { 7, 11, 23, 99, 1234 }) { var sys = StarSystem.Generate(seed); var ops = sys.Sites.Where(x => x.Type == "Outpost").ToList(); Is(ops.Count == 2 && ops.All(o => sys.Bodies[o.Body].Landable && o.Ground != "" && o.Def == "station"), $"seed {seed}: {ops.Count} outposts on {string.Join(", ", ops.Select(o => sys.Bodies[o.Body].Kind))}"); Console.WriteLine($"        seed {seed}: {string.Join(", ", ops.Select(o => $"{o.Name} on {sys.Bodies[o.Body].Name} ({sys.Bodies[o.Body].Kind}{(sys.Bodies[o.Body].Parent > 0 ? ", moon" : "")})"))}"); }
    var w = New(); var op = w.Sys.Sites.First(x => x.Type == "Outpost"); var b = w.Sys.Bodies[op.Body]; var g = w.Spot(op.Ground)!; var n = g.Origin.Norm(); var e = n.Perp();
    for (int i = 0; i < 12; i++) { var m = (n * b.R + (e * Math.Cos(i * 0.52) + n.Cross(e) * Math.Sin(i * 0.52)) * 60).Norm(); Is(Math.Abs(b.Land.Height(m) - b.Land.Height(n)) < 0.01 && b.Land.RockAt(m, 3) == null, "levelled and cleared"); }
    Is(w.Econ.Stations.Any(x => x.Id == op.Id) && w.Econ.St(op.Id).Made.ContainsKey("ferrite"), "a market");
    foreach (var d in new D3[] { new(0, 1, 0), new(1, 0.15, 0.3) })
    {
        w = New(); Quiet(w); var s = w.Ships[0]; Empty(w); foreach (var o in w.Econ.Traders) o.Port = ""; var (c, v) = w.SiteNow[op.Id]; var r = w.SiteRot(op); s.Dock = DockState.Free; s.DockedAt = ""; s.Pos = c + r * (d.Norm() * 1500); s.Vel = s.RefVel = v; s.Rot = r; s.Target = op.Id; w.SetAutopilot(s, 2); double t = 0, low = 1e9;
        while (s.Dock != DockState.Docked && t < 400 && !s.Destroyed) { Run(w, 1); t++; low = Math.Min(low, (r.Inv() * (s.Pos - w.SiteNow[op.Id].pos)).Y); }
        Is(s.Dock == DockState.Docked && s.Hull == 100 && !s.Landed, $"from {d}: {s.Dock} {s.ApNote} hull {s.Hull} after {t} s, lowest {low:0.0} m"); Console.WriteLine($"        docked from {d} in {t} s");
        var p = w.Players[0]; Run(w, 30); w.Submit(p.Id, new CShip("stand")); Run(w, 1); Is(w.StationOf(p) == op.Id, "at the outpost: " + w.StationOf(p)); Is(Math.Abs(p.Vel.Y) < 0.01 && p.Pos.Y < 3, "standing in the bay");
        w.Submit(p.Id, new CShip("sit")); w.Launch(s); double hy = 0; for (int i = 0; i < 60; i++) { Run(w, 1); hy = (r.Inv() * (s.Pos - w.SiteNow[op.Id].pos)).Y; } Is(s.Dock == DockState.Free && !s.Destroyed && s.Hull == 100 && hy > 16.5, $"launched: {s.Dock} hull {s.Hull} {hy:0} m up"); Console.WriteLine($"        a minute after launch: {hy:0} m over the outpost");
    }
});
T("outposts: out through the airlock onto the moon in a suit, a walk, and back in; a shut outer door opens for somebody outside it", () =>
{
    var w = New(); Quiet(w); var op = w.Sys.Sites.First(x => x.Type == "Outpost"); var p = w.Players[0]; var d = StructureDef.Outpost; var l = w.Econ.St(op.Id).Lock; double X = StructureDef.OpLockX;
    p.Seated = false; p.Frame = op.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(X, 0.02, -30); p.Vel = D3.Zero; p.SuitOn = true; p.SuitO2 = p.SuitBattery = p.SuitHull = 100; Run(w, 0.5);
    void Ask(int door) { FaceTo(w, p, d.Doors[door].Box.Center); Is(w.Look(p)?.Key == "leaf" + door, $"aimed at door {door} from {p.Pos}, saw {w.Look(p)?.Key}"); w.Submit(p.Id, new CInput(new() { Use = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, 0.05); }
    bool Air() => w.Breathable(p, out _, out _);
    Is(Walk(w, p, X, -36), $"into the lock: stuck at {p.Pos}"); Is(Air(), "air in the lock");
    Ask(d.OutOut); Run(w, 1); Is(l.Goal == 0 && l.In, "the door itself worked the lock"); Use(w, p, "lockpanel", op.Id); Run(w, World.LockTime + 1); Is(l.Out && !l.In && l.P == 0 && !Air(), $"pumped out: in {l.In} out {l.Out} {l.P:0.00} atm");
    Is(Walk(w, p, X, -40), $"out of the door: stuck at {p.Pos} in {p.Frame}"); Is(p.Frame == op.Ground, "on the ground's frame: " + p.Frame);
    Is(Walk(w, p, X + 20, -70, 25), $"across the ground: stuck at {p.Pos}"); Run(w, 1); Is(Math.Abs(p.Pos.Y) < 0.4 && Math.Abs(p.Vel.Y) < 0.05 && !p.Dead, $"standing on the moon at {p.Pos}, {p.Vel}");
    Is(!Walk(w, p, X - 20, -20, 12) && p.Pos.Z < -34, $"the hab's wall stops a walk through it: {p.Pos}");
    Is(Walk(w, p, X, -45, 20) && Walk(w, p, X, -36.4), $"back to the lock: stuck at {p.Pos} in {p.Frame}"); Is(p.Frame == op.Id, "in the outpost's frame: " + p.Frame);
    Is(Walk(w, p, X, -35.4), $"across the lock: {p.Pos}"); Use(w, p, "lockpanel", op.Id); Run(w, World.LockTime + 1); Is(l.In && !l.Out && l.P == 1 && Air(), $"filled: in {l.In} out {l.Out} {l.P:0.00} atm"); Is(Walk(w, p, X, -30), $"into the ready room: stuck at {p.Pos}");
    // somebody outside a shut outer door: the lock pumps out and opens for them
    p.Frame = op.Ground; p.Pos = new(X, 0.3, -44); p.Vel = D3.Zero; Run(w, 1); Is(!Walk(w, p, X, -37.5, 4) && p.Pos.Z < -38.0, $"the shut outer door stops them: {p.Pos}"); Run(w, World.LockTime + 1); Is(l.Out, "it opened for them");
    Is(Walk(w, p, X, -36.4) && p.Frame == op.Id, $"in: {p.Pos} in {p.Frame}");
    // the panel beside the inner door brings the lock back to the inside
    p.Pos = new(X + 1.5, 0.02, -32.6); p.Vel = D3.Zero; Run(w, 0.3); Use(w, p, "lockcall", op.Id); Run(w, World.LockTime + 1); Is(l.In && !l.Out && l.P == 1, $"called in: in {l.In} out {l.Out} {l.P:0.00}");
});
T("outposts: the autopilot takes a ship from a station across the system, down to an outpost and into a bay", () => {
    var w = New(); Quiet(w); Empty(w); var s = w.Ships[0]; var op = w.Sys.Sites.First(x => x.Type == "Outpost"); foreach (var f in s.Faults.ToList()) s.Repair(f); s.Fuel = s.FuelMax; w.Launch(s); Run(w, 20); s.Target = op.Id; w.SetAutopilot(s, 2); double t = 0; string last = "";
    while (s.Dock != DockState.Docked && t < 3600 && !s.Destroyed) { Run(w, 1); t++; if (s.ApNote != last && (int)t % 1 == 0) { Console.WriteLine($"        {t,5:0} s  {s.ApNote}  {(s.Pos - w.SiteNow[op.Id].pos).Length / 1000:0.0} km  {s.Super}"); last = s.ApNote; } }
    Is(s.Dock == DockState.Docked && s.Hull == 100, $"{s.Dock} {s.ApNote} hull {s.Hull} after {t} s, {(s.Pos - w.SiteNow[op.Id].pos).Length:0} m off"); Console.WriteLine($"        docked at {op.Name} in {t / 60:0} min");
});
T("outposts: landed a few kilometres from a camp, the autopilot lifts off without touching the ground again and docks there", () => {
    var w = New(); Quiet(w); Empty(w); var s = w.Ships[0]; var op = w.Sys.Sites.First(x => x.Type == "Outpost"); foreach (var f in s.Faults.ToList()) s.Repair(f); s.Fuel = s.FuelMax;
    int b = op.Body; var u = (w.SiteNow[op.Id].pos - w.BodyNow[b]).Norm(); var e = u.Perp(); var up = (u * w.Sys.Bodies[b].R + e * 3500).Norm(); Is(w.PutDown(s, b, up, e.Cross(u).Norm()), "not down"); Run(w, 3); Is(s.Landed, "not landed");
    s.Target = op.Id; w.SetAutopilot(s, 2); double t = 0, low = 1e9; bool lifted = false; while (s.Dock != DockState.Docked && t < 900 && !s.Destroyed) { Run(w, 0.5); t += 0.5; if (!s.Landed) lifted = true; if (lifted && s.Landed) break; }
    Is(lifted && !s.Landed && s.Dock == DockState.Docked && s.Hull == 100, $"{s.Dock} landed {s.Landed} {s.ApNote} hull {s.Hull} after {t} s, {(s.Pos - w.SiteNow[op.Id].pos).Length:0} m off"); Console.WriteLine($"        docked in {t:0} s");
    // and out again: once the clamps let go she holds herself up, and does not sink back onto the pad
    w.Launch(s); t = 0; while (s.Dock != DockState.Free && t < 60) { Run(w, 0.1); t += 0.1; } Is(s.Dock == DockState.Free, $"not released: {s.Dock}"); double Alt() => (s.Pos - w.BodyNow[b]).Length - (w.SiteNow[op.Id].pos - w.BodyNow[b]).Length;
    double a0 = Alt(); low = a0; for (int k = 0; k < 80; k++) { Run(w, 0.1); low = Math.Min(low, Alt()); } Console.WriteLine($"        released {a0:0.0} m over the pad's frame, lowest {low:0.0} m, {Alt():0.0} m after 8 s"); Is(low > a0 - 0.5 && s.Hull == 100, $"sank from {a0:0.0} to {low:0.0} m, hull {s.Hull}");
});
T("a ship's computer sits its user on the stool in front of it, facing the screen, docked or flying", () =>
{
    foreach (var docked in new[] { true, false })
    {
        var (w, p, s, _) = Docked(); if (!docked) { w.Launch(s); Run(w, 40); } p.Seated = false; p.Walking = true; p.Frame = s.Id; p.Pos = new(0.6, 0.05, -2.2); p.Vel = D3.Zero; if (docked) { p.Frame = s.DockedAt; p.Pos = w.BayOf(s).Out(p.Pos); }
        Use(w, p, "term0", s.Id); var at = p.Frame == s.Id ? p.Pos : w.BayOf(s).In(p.Pos); var face = p.Frame == s.Id ? p.Rot * D3.Forward : w.BayOf(s).InDir(p.Rot * D3.Forward);
        Is(p.AtTerminal && (at - new D3(1.46, 0, -3.0)).Length < 0.1 && face.X > 0.95, $"docked {docked}: at {at}, facing {face}, at terminal {p.AtTerminal}");
        w.Submit("p1", new CLeaveTerminal()); w.Tick(); var before = p.Pos; for (int i = 0; i < 40; i++) { w.Submit(p.Id, new CInput(new() { Z = 1 })); w.Tick(); } w.Submit(p.Id, new CInput(default)); w.Tick(); Is(!p.AtTerminal && (p.Pos - before).Length > 0.3, $"docked {docked}: stuck after getting up, moved {(p.Pos - before).Length:F2} m");
    }
});
T("the docks: every bay is reached on foot from customs, and every seat, desk and window stands clear", () => {
    var (w, p, s, c) = Docked(); var d = StructureDef.Exchange; const string f = "home/st0"; Is(d.Berths.Count == 8, "bays"); foreach (var t in w.Econ.Traders) { t.Port = ""; t.Bay = -1; t.Call = Visit.Away; t.Eta = 1e9; t.Leaves = 0; } p.Frame = f; p.Walking = true; p.Seated = false; p.SuitOn = false;
    foreach (var b in d.Berths) { p.Pos = new(14.6, 0.05, 0); p.Vel = D3.Zero; p.Rot = Quat.Identity; var door = b.Place(new D3(18, 0, 0)); double lane = 14.4; Is(Walk(w, p, lane, 0, 5) && Walk(w, p, lane, door.Z, 45) && Walk(w, p, door.X, door.Z), $"{b.Name}: stuck at {p.Pos} in the docks"); var i = b.Place(new D3(12, 0, 0)); Is(Walk(w, p, i.X, i.Z), $"{b.Name}: door, {p.Pos}"); Is(w.RoomOf(p).room < 0 && d.RoomAt(p.Pos + new D3(0, 0.5, 0)) == b.Room, b.Name + ": not in the bay"); var k = b.Place(new D3(8, 0, 12)); Is(Walk(w, p, i.X, b.Place(new D3(12, 0, 6)).Z) && Walk(w, p, k.X, k.Z), $"{b.Name}: stuck at {p.Pos} beside the plate"); }
    Is(Enumerable.Range(0, 8).Select(i => d.Berths[i].Place(new D3(18, 0, 0))).All(q => Math.Abs(q.Z) <= 71), "too far to walk"); p.Pos = new(11.3, 0.05, 12); p.Vel = D3.Zero; Run(w, 3); Is(p.Pos.Z > 16.5, "the moving floor stands still " + p.Pos);
    var (near, far) = (d.Berths[0], d.Berths[7]); foreach (var (b, t) in new[] { (near, 0), (far, 2) }) { Is(b.Turn == t && (b.In(b.Out(new D3(1, 2, 3))) - new D3(1, 2, 3)).Length < 1e-9 && (b.Rot * new D3(1, 2, 3) - b.OutDir(new D3(1, 2, 3))).Length < 1e-9, "axes of " + b.Name); }
});
Ship Extra(World w, int n, string target, bool bot = true) { var s = Ship.New($"ship{100 + n}", "Kestrel"); s.Owner = "p" + (100 + n); s.Name = "Guest " + n; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; w.Ships.Add(s); var (c, v) = w.SiteNow[target]; var r = new Rng((ulong)n * 77 + 5); s.Pos = c + new D3(r.Range(-1, 1), r.Range(0.1, 0.6), r.Range(-1, 1)).Norm() * (1200 + 260 * n); s.Vel = s.RefVel = v; s.Target = target; s.Fuel = 100; if (!w.Players.Any(p => p.Id == s.Owner)) w.Players.Add(new Player { Id = s.Owner, Name = "Guest " + n, Frame = s.Id, Pos = new(0, 0, -7.35), Seated = true, Walking = true, SuitOn = true, God = true }); Run(w, 1); if (bot) w.SetAutopilot(s, 2); return s; }
void Empty(World w) { foreach (var t in w.Econ.Traders) { t.Port = ""; t.Bay = -1; t.Call = Visit.Away; t.Eta = 1e9; t.Leaves = 0; } }
T("twelve ships at once: eight dock in their own bays, four queue, and leave room for each other", () => {
    var w = New(); Quiet(w); Empty(w); w.Ships[0].Pos = w.SiteNow["home/st0"].pos + new D3(0, 3000, 0); w.Ships[0].Vel = w.SiteNow["home/st0"].vel; var l = Enumerable.Range(0, 12).Select(i => Extra(w, i, "home/st0")).ToList(); double near = 1e9;
    void Wait(Func<bool> f, double max, string m) { double t = 0; while (!f() && t < max) { Run(w, 1); t++; foreach (var a in l) foreach (var b in l) if (a != b && a.Dock == DockState.Free && b.Dock == DockState.Free) near = Math.Min(near, (a.Pos - b.Pos).Length); } Is(f(), $"{m}: {string.Join("; ", l.Select(s => $"{s.Name} {s.Dock} bay {s.Bay} {s.Cleared} {s.ApNote} hull {s.Hull:0} {(s.Pos - w.SiteNow["home/st0"].pos)}"))}"); }
    Wait(() => l.Count(s => s.Dock == DockState.Docked) == 8, 900, "eight docked"); Is(l.Where(s => s.Dock == DockState.Docked).Select(s => s.Bay).Distinct().Count() == 8, "two ships in one bay"); Run(w, 5); Is(w.Queue("home/st0").Count == 4, "queue " + w.Queue("home/st0").Count); Is(l.All(s => s.Hull == 100), "bent: " + string.Join(", ", l.Select(s => s.Hull))); Is(w.Players.Where(p => p.Id != "p1").All(p => l.First(s => s.Owner == p.Id) is var s && (s.Dock != DockState.Docked || w.RoomOf(p).ship == s)), "somebody is not in their own ship");
    var first = w.Queue("home/st0")[0]; var bay = l.First(s => s.Dock == DockState.Docked); w.Launch(bay); Run(w, 20); Is(bay.Dock == DockState.Free && first.Cleared && first.Bay >= 0, "the first in the queue gets the bay"); bay.Target = ""; bay.Pos += new D3(0, 2000, 0); Wait(() => first.Dock == DockState.Docked, 300, "and lands in it"); Console.WriteLine($"        closest two ships came: {near:0} m");
});
T("doors, seats and cargo of neighbours stay their own", () => {
    var w = New(); Quiet(w); Empty(w); var a = w.Ships[0]; var b = Extra(w, 1, "home/st0", false); w.Submit("p1", new CCheat("fix")); var p = w.Players[0]; var q = w.Players[1]; foreach (var s in new[] { a, b }) { s.Dock = DockState.Free; } w.Submit("p1", new CCheat("x")); typeof(World).GetMethod("Moor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(w, new object[] { a, "home/st0", 0 }); typeof(World).GetMethod("Moor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.Invoke(w, new object[] { b, "home/st0", 2 }); Run(w, 0.1); Is(a.Bay == 0 && b.Bay == 2 && w.BayOf(b).Turn == 2, "bays");
    foreach (var (x, s) in new[] { (p, a), (q, b) }) { Is(x.Frame == "home/st0" || x.Frame == s.Id, x.Frame); Is(w.RoomOf(x).ship == s, $"{x.Name} is in {w.RoomOf(x).ship?.Name ?? "no ship"} at {x.Pos}"); w.Submit(x.Id, new CShip("stand")); }
    Run(w, 0.5); Is(q.Frame == "home/st0", "still in the ship's axes"); var bb = w.BayOf(b); bool Go(double x, double z) => bb.Out(new D3(x, 0, z)) is var t && Walk(w, q, t.X, t.Z); b.DoorOpen[0] = b.DoorOpen[1] = b.DoorOpen[2] = true; Is(Go(0.75, -7.1) && Go(0, -6.6) && Go(0, -3) && Go(0, 0.1), "through a ship that faces the other way, " + bb.In(q.Pos)); b.DoorOpen[3] = b.DoorOpen[4] = true; Is(Go(4.5, 0.1) && w.RoomOf(q).ship == null, "out of it"); Is(!a.DoorOpen[4], "opened the neighbour's door"); Is(Go(0, 0.1) && Go(0, -3) && Go(0, -6.6) && Go(0.8, -6.8), "back in " + bb.In(q.Pos)); Use(w, q, "seat", b.Id); Is(q.Seated && w.RoomOf(q).ship == b, "seat"); var nose = q.Rot * D3.Forward; Is((nose - bb.Rot * D3.Forward).Length < 1e-6, "faces the windscreen");
    int cr = p.Credits = q.Credits = 1000; a.Cargo.Clear(); b.Cargo.Clear(); b.Cargo["steel"] = 2; w.Submit(q.Id, new CTrade("sell", "steel", 2)); w.Submit("p1", new CTrade("sell", "steel", 2)); Run(w, 0.1); Is(q.Credits > 1000 && p.Credits == 1000, "sold from the wrong hold"); w.Submit(q.Id, new CShip("launch")); Run(w, 14 + World.BayVent + 1); Is(b.Dock == DockState.Free && a.Dock == DockState.Docked && q.Frame == b.Id && Math.Abs(q.Pos.X) < 0.1 && Math.Abs(q.Pos.Z + 7.35) < 0.1, $"launched {b.Dock}, pilot at {q.Pos} in {q.Frame}"); Is(b.Hull == 100, "hull");
    foreach (var gone in w.Players.Skip(1).ToList()) w.Connect(gone, false); var v = World.Load(w.Save()); Is(v.Save() == w.Save(), "round trip");
});
T("a full station stores a ship nobody is using, never one with somebody aboard, and brings it back", () => {
    var w = New(); Quiet(w); Empty(w); var l = Enumerable.Range(0, 8).Select(i => Extra(w, i, "home/st0", false)).ToList(); var moor = typeof(World).GetMethod("Moor", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!; for (int i = 0; i < 8; i++) moor.Invoke(w, new object[] { l[i], "home/st0", i }); Run(w, 0.5); var gone = w.Players.First(p => p.Id == l[3].Owner); gone.Seated = false; gone.Frame = "home/st2"; gone.Pos = new(-19.8, 0.05, 0); w.Connect(gone, false); foreach (var s in l) s.SeenAt = w.Now - (s == l[3] ? 700 : 5000);
    Is(l.All(s => s.Dock == DockState.Docked), "moored"); var late = Extra(w, 9, "home/st0"); double t = 0; while (late.Dock != DockState.Docked && t++ < 400) Run(w, 1); Is(late.Dock == DockState.Docked && late.Bay == 3 && l[3].Dock == DockState.Stored && l.Count(s => s.Dock == DockState.Docked) == 7, $"{late.Dock} in {late.Bay}; {string.Join(" ", l.Select(s => s.Dock))}");
    foreach (var away in w.Players.Skip(1).ToList()) w.Connect(away, false); var v = World.Load(w.Save()); Is(v.Save() == w.Save(), "round trip"); foreach (var back in w.Players) if (back != gone) w.Connect(back, true); gone.Frame = "home/st0"; gone.Pos = new(14, 0.05, 0); gone.Walking = true; gone.Online = true; gone.Dead = false; w.Submit(gone.Id, new CTrade("recall")); Run(w, 1); Is(l[3].Queued == "home/st0", "asked for"); w.Launch(l[5]); Run(w, 15 + World.BayVent + 1); Is(l[3].Dock == DockState.Recall && l[3].Bay == 5, $"on its way: {l[3].Dock} {l[3].Bay}"); Run(w, 45); Is(l[3].Dock == DockState.Docked && w.ShipAt(gone) == l[3], "back " + l[3].Dock);
});
T("traders call, stay a while and leave, and give way to players", () => {
    var w = New(); Quiet(w); var ships = w.Ships[0]; Is(w.Econ.Traders.Any(t => t.Call == Visit.Berthed), "nobody in port at the start"); var seen = new HashSet<Visit>(); double sum = 0; int n = 0; for (int i = 0; i < 3600; i++) { w.Now += 1; w.Tick(); if (i % 60 == 0) foreach (var st in w.Sys.Sites.Where(s => s.Def == "station")) { var c = w.Econ.Traders.Where(t => t.Port == st.Id && t.Call != Visit.Away).ToList(); Is(c.Select(t => t.Bay).Distinct().Count() == c.Count, "two traders in one bay"); Is(w.DefOf(st).Berths.Count == 1 || w.FreeBays(st.Id).Any(), "no room left for players"); if (st.Id == "home/st0") { sum += c.Count; n++; } } foreach (var t in w.Econ.Traders) seen.Add(t.Call); }
    Is(seen.Count == 6, "phases seen: " + string.Join(" ", seen)); Console.WriteLine($"        {sum / n:0.0} traders at the Exchange on average"); foreach (var t in w.Econ.Traders.Where(t => t.Call != Visit.Away)) foreach (var at in new[] { 0.0, 5, 20, 44 }) { var was = t.CallT; t.CallT = w.Now - at; var (q, r) = w.CallerPose(t, w.Now); Is(double.IsFinite(q.Length), "pose"); t.CallT = was; }
});
T("traders hold off a ship in its bay's column, coming in and going out", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; int runs = 0, hits = 0, held = 0, stuck = 0; double worst = 0; bool all = Environment.GetEnvironmentVariable("CBI_ALL") == "1"; var bad = new List<string>();
    foreach (var st in all ? new[] { "home/st0", "home/st1", "home/st2", "home/st3", "home/st4" } : new[] { "home/st0", "home/st4" }) foreach (var leg in new[] { Visit.Inbound, Visit.Outbound })
    {
        var site = w.Site(st)!; int n = w.DefOf(site).Berths.Count; for (int i = 0; i < n; i++) for (int j = 0; j < n; j++) foreach (double start in leg == Visit.Inbound ? new[] { 10.0, 18, 20, 22 } : new[] { 1.0, 9, 11, 13 })   /* they cross other columns 160 to 190 m up, 25 s into the way in and 16 s into the way out */
        {
            if (i == j || !all && (i * 5 + j * 3 + (int)start) % 7 != 0) continue; w.Players[0].Torso = w.Players[0].Head = 100; Empty(w); var t = w.Econ.Traders[0]; t.Port = st; t.Bay = j; t.Call = leg; t.CallT = w.Now - start; t.Wait = 0; t.To = t.From = st; t.Eta = leg == Visit.Inbound ? w.Now : 1e9; t.Leaves = leg == Visit.Inbound ? 1e9 : 0;
            var b = w.DefOf(site).Berths[i]; var sr = w.SiteRot(site); var (c, v) = w.SiteNow[st]; s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = i; s.Cleared = true; s.ClearedBy = st; s.ClearedAt = w.Now; s.Target = st; s.Fuel = 100; s.Pos = c + sr * (b.Pad + D3.Up * 187); s.Rot = sr * b.Rot; s.Vel = s.RefVel = v; s.AngVel = D3.Zero; s.Hull = 100; s.Grace = 0; w.Moved(s); w.SetAutopilot(s, 2);
            double near = 0; for (int k = 0; k < 75 * 60 && (s.Dock == DockState.Free || t.Call == leg); k++) { var v0 = s.Vel; w.Tick(); if (s.Dock == DockState.Free) near = Math.Max(near, 100 - s.Hull); if (t.Wait == 1) held++; } runs++; if (near > 0) { hits++; worst = Math.Max(worst, near); bad.Add($"{st} {leg} ship {i} trader {j} from {start}"); } if (t.Call == leg) stuck++;
        }
    }
    Console.WriteLine($"        {runs} meetings, {hits} strikes, held for {held / 60.0 / runs:0.0} s on average, {stuck} traders still waiting after a minute"); Is(hits == 0 && stuck == 0, $"{hits} strikes of {runs}, worst took {worst:0.0} hull; {stuck} stuck; {string.Join("; ", bad.Take(4))}");
});
T("rocks are solid where they are drawn, and every seam on them can be drilled", () =>
{
    var w = New(); int seen = 0; foreach (var site in w.Sys.Sites.Where(s => s.Def == "field"))
    {
        var d = w.DefOf(site); var p = w.Players[0]; p.Frame = site.Id; p.Walking = false; p.Seated = false; p.SuitOn = true; p.Give("drill");
        foreach (var r in d.Rocks) for (int i = 0; i < 300; i++) { var g = new Rng((ulong)(i * 7919 + r.Seed)); var dir = new D3(g.Range(-1, 1), g.Range(-1, 1), g.Range(-1, 1)).Norm(); double a = r.Surface(dir); Is(a <= r.R && a > r.R * 0.3, $"rock of {r.R} reaches {a}"); var (gap, n) = r.Touch(r.Pos + dir * a); Is(Math.Abs(gap) < 1e-6 && n.Dot(dir) > 0.1, $"surface at {gap}, {n.Dot(dir)}"); }
        foreach (var f in d.Fixtures)
        {
            var r = d.Rocks[f.Room]; p.Pos = f.Box.Center + f.Face * 5; p.Vel = f.Face * -2; for (int i = 0; i < 600; i++) { p.Rot = Quat.Look(f.Box.Center - p.Pos, D3.Up); w.Submit("p1", new CInput(new MoveInput())); w.Tick(); p.Frame = site.Id; p.SuitO2 = 100; p.Oxygen = 100; }
            double gap = r.Touch(p.Pos).gap; Is(gap > 0.3 && gap < 2, $"{site.Id} {f.Id}: came to rest {gap:0.00} m from the rock"); var aim = w.Look(p); Is(aim != null && aim.Key.StartsWith("ore"), $"{site.Id} {f.Id}: sees {aim?.Key ?? "nothing"}"); seen++;
        }
    }
    Is(seen > 20, "seams " + seen);
});
T("a save from before a station was rebuilt puts people on clear floor", () => {
    foreach (var at in new D3[] { new(24.7, 0, 0.13), new(35, 0.02, 0), new(49, 0.05, -4), new(48, 0.02, 3), new(29.5, 0.02, 12.6), new(43, 0.02, 0), new(8, 0.02, 8) })
    {
        var (w, p, s, c) = Docked(); p.Frame = "home/st0"; p.Walking = true; p.Seated = false; p.Pos = at; var v = World.Load(w.Save().Replace("\"Layout\":1", "\"Layout\":0")); var q = v.Players[0]; var d = StructureDef.Exchange; Run(v, 1); Is(d.RoomAt(q.Pos + new D3(0, 0.5, 0)) >= 0 && q.Grounded > 0, $"{at} became {q.Pos}"); var was = q.Pos; foreach (var dir in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) Walk(v, q, was.X + dir.Item1, was.Z + dir.Item2, 1); Is((q.Pos - was).Length > 0.02 || Walk(v, q, was.X + 0.5, was.Z, 1), $"cannot move from {q.Pos}");
    }
});
T("missed payments escalate and paying clears them", () => { var w = New(); w.Now = 86400 * 2 + 10; Run(w, 0.1); Is(w.Players[0].Loan.Missed == 2 && w.Refused(w.Players[0]), "missed " + w.Players[0].Loan.Missed); var p = w.Players[0]; p.Frame = "home/st0"; p.Pos = new(48, 0, 3); p.Credits = 10000; w.Submit("p1", new CTrade("pay", "", (int)w.Players[0].Loan.Arrears)); Run(w, 0.1); Is(w.Players[0].Loan.Missed == 0, "cleared"); });

T("terms of the loan: each once, half the debt, then the title and a name", () =>
{
    var (w, p, s, c) = Docked(); var d = p.Loan; p.Jobs.Clear(); s.Cargo.Clear(); w.Debug = false; d.Shown.Clear(); d.Debt = 48000; p.Credits = 20000; s.Fuel = 50; Run(w, 1); Is(d.Shown.SetEquals(new[] { "power", "hull", "dock" }) && d.Debt == 48000 - 3 * World.Allowance, $"{string.Join(",", d.Shown)} {d.Debt}"); Is(w.Objective(p).StartsWith("Refuel"), w.Objective(p));
    void Do(Cmd x) { w.Submit("p1", x); Run(w, 0.2); } var sid = w.StationOf(p)!; Do(new CTrade("name", "Too soon")); Is(s.Name == "Kestrel", "named before it was paid for"); Do(new CTrade("fuel")); Is(d.Shown.Contains("fuel"), "fuel"); double was = d.Debt; s.Fuel = 50; Do(new CTrade("fuel")); Is(d.Debt == was, "paid for the same thing twice");
    Do(new CTrade("pay", "", 1600)); Is(d.Shown.Contains("pay") && d.Debt == was - 1600 - World.Allowance, "payment " + d.Debt);
    var g = w.Econ.St(sid).Stock.First(x => x.Value > 5 && !Items.Get(x.Key).Heavy && w.Econ.St(sid).Ask(x.Key) < 300).Key; Do(new CTrade("buy", g, 2, false)); Do(new CTrade("sell", g, 1, false)); Is(!d.Shown.Contains("trade"), "sold where it was bought"); d.Bought[g] = "home/elsewhere"; Do(new CTrade("sell", g, 1, false)); Is(d.Shown.Contains("trade"), "trade");
    var v = World.Load(w.Save()); Is(v.Players[0].Loan.Shown.SetEquals(d.Shown) && v.Players[0].Loan.Debt == d.Debt, "survives a save");
    p.Give("textile", 4); var rc = Items.Recipes.First(r => r.Machine == "hand" && r.In.All(i => i.id == "textile")); Do(new CItem("craft", rc.Id)); Is(d.Shown.Contains("make"), "craft"); foreach (var t in World.Terms) Is(t.Name != "" && t.How.EndsWith('.'), t.Id);
    d.Debt = 900; Is(w.Objective(p).Contains("pay off"), w.Objective(p)); w.Events.Clear(); w.Submit("p1", new CTrade("pay", "", 5000)); w.Tick(); Is(d.Debt == 0 && d.Released >= 0 && w.Events.Any(e => e.Kind == "title"), "title"); Is(w.Objective(p) == "", w.Objective(p));
    Do(new CTrade("name", "  ")); Is(s.Name == "Kestrel", "blank name"); Do(new CTrade("name", "Second<b> Wind")); Is(s.Name == "Secondb Wind", s.Name); d.Debt = 500; w.Submit("p1", new CTrade("pay", "", 500)); w.Events.Clear(); w.Tick(); Is(!w.Events.Any(e => e.Kind == "title"), "title twice");
});
T("the first days pay enough: contracts on the first station's board", () =>
{
    var pays = new List<int>(); int afford = 0, worlds = 12; for (ulong q = 1; q <= (ulong)worlds; q++) { var w = New(q); var b = w.Econ.St("home/st0").Board; pays.AddRange(b.Where(c => c.Kind == "haul").Select(c => c.Pay)); if (b.Where(c => c.Kind == "haul").Sum(c => c.Pay) + 900 >= 1600) afford++; }
    pays.Sort(); Console.WriteLine($"        {pays.Count / (double)worlds:0.0} hauls on the board, middle one pays {pays[pays.Count / 2]}, from {pays[0]} to {pays[^1]}; about {(48000 - World.Allowance * World.Terms.Length) / pays[pays.Count / 2]} of them pay off the rest"); Is(afford == worlds, $"only {afford} of {worlds} first boards cover the first payment");
});

Console.WriteLine("combat");
void Press(World w, Player p, double after = 0.35) { w.Submit(p.Id, new CInput(new() { Fire = true })); Run(w, 0.1); w.Submit(p.Id, new CInput(default)); Run(w, after); }
(World w, Raider r, Player p) Squat() { var w = New(); Quiet(w); Empty(w); var site = w.Sys.Sites.First(s => s.Def == "wreck" && w.Raiders.Any(r => r.Site == s.Id)).Id; var r = w.Raiders.First(x => x.Site == site); double yaw = Enumerable.Range(0, 24).Select(i => i * Math.Tau / 24).MaxBy(a => w.Trace(r.B, site, r.B.Eye, Quat.Axis(D3.Up, a) * D3.Forward).dist); r.B.Rot = Quat.Axis(D3.Up, yaw); r.Facing = yaw;   /* turned to where there is room in front of them */ var p = w.Players[0]; p.Bag.Clear(); p.Frame = site; p.SuitOn = true; p.Walking = false; p.Pos = new(0, 60, 0); Run(w, 0.1); return (w, r, p); }
T("pistol: one round a press, eight to a magazine, reloads from the pack by itself or on R, and clicks when there is nothing left", () =>
{
    var (w, p, s, _) = Docked(); p.Bag.Clear(); p.Give("pistol"); p.Give("rounds", 10); w.Ready(p, "pistol"); p.Walking = true; p.Pos = new(0, 0.02, 1.2); p.Rot = Quat.Identity; p.Pitch = 0; Run(w, 0.2);
    Press(w, p); Is(p.Reload > 0 && p.Mag == 0, "an empty gun reloads"); Run(w, World.ReloadTime + 0.1); Is(p.Mag == 8 && p.Bag["rounds"] == 2, $"loaded {p.Mag}, {p.Bag.GetValueOrDefault("rounds")} left");
    w.Submit(p.Id, new CInput(new() { Fire = true })); Run(w, 1.5); w.Submit(p.Id, new CInput(default)); Run(w, 0.1); Is(p.Mag == 7, "held down fires once: " + p.Mag);
    for (int i = 0; i < 7; i++) Press(w, p); Is(p.Mag == 0 && p.Reload > 0, "reloads by itself when empty " + p.Mag); Run(w, World.ReloadTime + 0.1); Is(p.Mag == 2 && !p.Has("rounds"), "the last two");
    Press(w, p); Press(w, p); w.Events.Clear(); Press(w, p); Is(w.Events.Any(e => e.Kind == "dry"), "click"); p.Mag = 3; w.Ready(p, "pistol"); p.Bag.Remove("pistol"); Run(w, 0.1); Is(p.Mag == 0 && p.Bag["rounds"] == 3, "rounds come out of a gun put away");
    p.Give("pistol"); w.Ready(p, "pistol"); p.Give("rounds", -3); p.Give("rounds", 2); p.Mag = 5; Run(w, 0.1); w.Submit(p.Id, new CItem("reload")); w.Tick(); Is(p.Reload > 0, "R reloads a magazine that is not empty"); Run(w, World.ReloadTime + 0.1); Is(p.Mag == 7 && !p.Has("rounds"), $"topped up from what was left: {p.Mag}");
    w.Submit(p.Id, new CItem("reload")); w.Tick(); Is(p.Reload == 0, "nothing to reload with"); p.Give("rounds", 4); p.Mag = 8; w.Submit(p.Id, new CItem("reload")); w.Tick(); Is(p.Reload == 0, "a full magazine stays");
});
T("rounds: walls stop them, they wound the part they strike, and a protected server keeps players from hurting each other", () =>
{
    const string site = "home/wk0"; var (w, p) = Out(site, new(30, 2, 0), "pistol", "rounds"); var q = Friend(w, "p2", site); q.Pos = p.Pos + new D3(-4, 0, 0); q.Rot = Quat.Look(new D3(1, 0, 0), D3.Up); p.Rot = Quat.Look(q.Pos - p.Pos, D3.Up); p.Mag = 8; Run(w, 0.1);
    foreach (var (dy, want) in new[] { (0.75, "head"), (0.2, "torso"), (-0.6, "leg") }) { var (_, who, part) = w.Trace(p, site, p.Eye, (q.Pos + new D3(0, dy, 0) - p.Eye).Norm()); Is(who == q && part.StartsWith(want), $"{want}: {who?.Id} {part}"); }
    var keep = q.Pos; q.Pos = new(0, 900, 0); var (d0, wall, _) = w.Trace(p, site, p.Eye, new D3(-1, 0, 0)); q.Pos = keep; Is(wall == null && d0 < 28, "the hull stops a round " + d0);
    double Health(Player x) => x.Head + x.Torso + x.ArmL + x.ArmR + x.LegL + x.LegR; FaceTo(w, p, q.Pos); w.Rules.Protect = Protection.PvE; Press(w, p); Is(Health(q) == 600, "protected"); w.Rules.Protect = Protection.PvP; int hits = 0; for (int i = 0; i < 3; i++) { var h = Health(q); Press(w, p); if (Health(q) < h) hits++; } Is(hits >= 2 && q.SuitHull < 100, $"{hits} of 3 hit, suit {q.SuitHull}");
});
T("a pistol round only marks a hull; a heavy one through the outer hull leaves a leak, but not through a wall between rooms", () =>
{
    var (w, p, s, _) = Docked(); var r = new Rng(3); int hull = 0, inner = 0, marked = 0; p.Walking = true; double was = World.Pierce["pistol"];
    for (int k = 0; k < 400 && (hull < 3 || inner < 3); k++)
    {
        int room = (int)r.Int(0, 7); var b = s.Def.Rooms[room].Box; var at = new D3(r.Range(b.Min.X + 0.4, b.Max.X - 0.4), b.Min.Y + 1.2, r.Range(b.Min.Z + 0.4, b.Max.Z - 0.4)); var dir = new D3(r.Range(-1, 1), r.Range(-0.3, 0.3), r.Range(-1, 1)).Norm(); p.Frame = s.Id; p.Pos = at - new D3(0, 1.62, 0);
        var (dist, who, _) = w.Trace(p, s.Id, at, dir); if (who != null || dist >= World.GunRange) continue; var end = at + dir * dist; int a = s.Def.RoomAt(end - dir * 0.35), z = s.Def.RoomAt(end + dir * 0.35); bool outer = (a < 0) != (z < 0); if (a >= 0 && z >= 0 && a == z) continue;
        int before = s.Faults.Count(f => f.Kind == "breach"); s.Safe = false; s.Dock = DockState.Free; p.Mag = 1; p.Give("pistol"); w.Ready(p, "pistol"); FaceTo(w, p, end); p.Pos = at - new D3(0, 1.62, 0);
        void Shot() { p.Mag = 1; w.Submit(p.Id, new CInput(new() { Fire = true })); w.Tick(); w.Submit(p.Id, new CInput(default)); w.Tick(); p.ShotT = 0; p.Reload = 0; }
        if (outer) { Shot(); Is(s.Faults.Count(f => f.Kind == "breach") == before, $"a pistol holed the hull at {end}"); marked++; }
        World.Pierce["pistol"] = World.HullStops; try { Shot(); } finally { World.Pierce["pistol"] = was; }
        int after = s.Faults.Count(f => f.Kind == "breach"); if (outer) { if (after > before) hull++; } else { Is(after == before, $"a leak from an inner wall at {end}"); inner++; } foreach (var f in s.Faults.ToList()) s.Repair(f);
    }
    Is(hull >= 3 && inner >= 3 && marked >= 3, $"hull {hull}, inner {inner}, marked {marked}");
});
T("people in wrecks: they see a player in front of them, shoot after a moment, hear shots behind them, and leave their things when they die", () =>
{
    Is(!World.Squatted("home/wk0"), "the first wreck is quiet"); var (w, r, p) = Squat(); var b = r.B; Is(b.Has("pistol") && b.Mag == 8 && b.InHand == "pistol", "armed");
    var fwd = b.Rot * D3.Forward; p.Pos = b.Eye + fwd * 5; p.Rot = Quat.Look(fwd * -1, D3.Up); double t = w.Now; for (int i = 0; i < 60 * 6 && p.Torso + p.Head + p.ArmL + p.ArmR + p.LegL + p.LegR == 600; i++) w.Tick(); Is(r.Mood == Mood.Fight && w.Now - t < 5.5, $"{r.Mood} after {w.Now - t:0.0} s"); Is(w.Now - t > 0.4, "shot at once");
    var (w2, r2, p2) = Squat(); var b2 = r2.B; p2.Give("pistol"); p2.Give("rounds", 8); w2.Ready(p2, "pistol"); p2.Mag = 8; var back = b2.Rot * D3.Forward * -1; var spot = b2.Eye + back * 6; if (w2.Trace(p2, r2.Site, b2.Eye, back).dist > 6.5) { p2.Pos = spot; p2.Rot = Quat.Look(back, D3.Up); Run(w2, 2); Is(r2.Mood == Mood.Idle, "saw behind itself"); Press(w2, p2); Run(w2, 0.5); Is(r2.Mood == Mood.Fight, "did not hear a shot"); }
    w.Hurt(b, "torso", 200, "test"); Run(w, 0.2); Is(b.Dead && r.DiedAt >= 0, "dead"); var d = w.Drops.FirstOrDefault(x => x.Frame == r.Site && x.Items.ContainsKey("pistol")); Is(d != null && d.Owner == "", "left a pistol for anybody");
});
T("a squatted wreck keeps air behind a soft airlock and plates over its windows; a torch through the airlock lets it all out", () =>
{
    var (w, r, p) = Squat(); var site = r.Site; var d = w.FrameDef(site); w.Raiders.RemoveAll(x => x.Site == site); Is(!w.HasDen("home/wk0") && w.HasDen(site), "only squatted wrecks");
    void At(D3 q) { p.Walking = true; p.Up = D3.Up; p.Vel = D3.Zero; p.Pos = q; Run(w, 0.3); }
    var den = d.Rooms[d.Den[0]].Box; At(new(den.Center.X, den.Min.Y + 0.02, den.Center.Z)); Is(p.Env > 0.95, "air in the sealed rooms " + p.Env);
    var outRoom = Enumerable.Range(0, d.Rooms.Count).First(i => !d.Den.Contains(i) && i != d.Doors[2].B); var o = d.Rooms[outRoom].Box; At(new(o.Center.X, o.Min.Y + 0.02, o.Center.Z)); Is(p.Env < 0.05, "vacuum outside them " + p.Env);
    var pb = d.Patches[0]; var br = d.Rooms[d.RoomAt(pb.Center + new D3(0, 0, 0.5))].Box; var from = new D3(pb.Center.X, pb.Center.Y, br.Center.Z); var (dist, _, _) = w.Trace(p, site, from, (pb.Center - from).Norm()); Is(dist < (pb.Center - from).Length + 0.1, $"a round through the plated window: {dist:0.0}");
    var door = d.Doors[d.Seal]; var c = door.Box.Center; var n = (c - den.Center); n = Math.Abs(n.X) > Math.Abs(n.Z) ? new D3(Math.Sign(n.X), 0, 0) : new D3(0, 0, Math.Sign(n.Z)); var stand = c - n * 1.3; At(new(stand.X, door.Box.Min.Y + 0.02, stand.Z));
    p.Give("torch"); w.Ready(p, "torch"); FaceTo(w, p, c); for (int i = 0; i < 60 * 6 && w.WreckAt(site)!.VentedAt == 0; i++) { w.Submit(p.Id, new CInput(new() { Fire = true })); w.Tick(); } w.Submit(p.Id, new CInput(default)); w.Tick();
    Is(w.WreckAt(site)!.VentedAt > 0, "the torch cut the airlock open"); Run(w, 0.5); Is(p.Wind.Length > 1, "the air pulls towards the cut " + p.Wind.Length);
    Run(w, 30); Is(p.Env < 0.01, "and is gone " + p.Env); var v = World.Load(w.Save()); Is(v.WreckAt(site)!.VentedAt == w.WreckAt(site)!.VentedAt, "saved");
});
T("a camp short of rations gets a bulk lift posted at a station that has them; delivering it restocks the camp; the posting goes when the camp is restocked", () =>
{
    var w = World.Create(7, "T", false, true); var p = w.Players[0]; foreach (var l in new[] { "fix", "fill", "dock st0" }) { w.Submit("p1", new CCheat(l)); w.Tick(); } var s = w.Ships[0]; s.Cargo.Clear(); p.Credits = 5000; p.Jobs.Clear();
    var camp = w.Sys.Sites.First(x => x.Type == "Outpost"); var cs = w.Econ.St(camp.Id); var here = w.Econ.St(p.Frame == s.Id ? s.DockedAt : w.StationOf(p)!); cs.Stock["ration"] = 0; here.Stock["ration"] = here.Target.GetValueOrDefault("ration", 20) * 3 + 60;
    Contract? c = null; for (int i = 0; i < 80 && c == null; i++) { here.Board.Clear(); foreach (var o in w.Econ.Stations) o.Board.RemoveAll(x => x.Camp); w.Econ.NextTick = w.Now; w.Tick(); cs.Stock["ration"] = 0; c = here.Board.FirstOrDefault(x => x.Camp && x.To == camp.Id && x.Good == "ration"); }
    Is(c != null, "never posted"); Is(c!.Kind == "haul" && c.Title.StartsWith("Bulk lift") && c.Pay > 1400 && c.Qty >= Economy.LiftLeast, c.Title + " " + c.Pay); Is(w.Econ.Stations.Sum(o => o.Board.Count(b => b.Camp && b.To == camp.Id && b.Good == "ration")) == 1, "posted twice");
    w.Submit("p1", new CTrade("accept", c.Id)); w.Tick(); Is(p.Jobs.Contains(c) && s.Cargo.GetValueOrDefault("ration") >= c.Qty, "not loaded");
    w.Submit("p1", new CCheat("dock " + camp.Name)); for (int i = 0; i < 5; i++) w.Tick(); Is(s.DockedAt == camp.Id, $"not docked at the camp: {s.DockedAt}"); int cr = p.Credits; w.Submit("p1", new CTrade("deliver", c.Id)); w.Tick();
    Is(!p.Jobs.Contains(c) && p.Credits == cr + c.Pay && cs.Stock.GetValueOrDefault("ration") >= c.Qty, $"not delivered: {cs.Stock.GetValueOrDefault("ration")}");
    cs.Stock["ration"] = 0; for (int i = 0; i < 80 && !here.Board.Any(x => x.Camp); i++) { here.Board.Clear(); w.Econ.NextTick = w.Now; w.Tick(); cs.Stock["ration"] = 0; } Is(here.Board.Any(x => x.Camp), "no second posting");
    cs.Stock["ration"] = 500; w.Econ.NextTick = w.Now; w.Tick(); Is(!w.Econ.Stations.Any(o => o.Board.Any(b => b.Camp && b.Good == "ration" && b.To == camp.Id)), "still posted after the camp was restocked");
});
T("the people in a wreck came on a boat: made when a ship comes near, locked while they live, the first aboard has her after", () =>
{
    var w = New(); Quiet(w); var site = w.Sys.Sites.First(s => s.Def == "wreck" && w.Raiders.Any(r => r.Site == s.Id)); var p = w.Players[0]; var mine = w.Ships.First(s => s.Owner == p.Id); Run(w, 2); Is(!w.Ships.Any(World.Unclaimed), "made before anybody came");
    mine.Dock = DockState.Free; mine.DockedAt = ""; mine.Pos = w.SiteNow[site.Id].pos + new D3(3000, 0, 0); mine.Vel = mine.RefVel = w.SiteNow[site.Id].vel; p.Frame = mine.Id; p.Pos = new(0, 0, -7.35); p.Seated = true; Run(w, 2);
    var b = w.Ships.FirstOrDefault(World.Unclaimed); Is(b != null && b.Model == "merlin" && w.WreckAt(site.Id)!.Boat == b.Id, "no boat"); var at = b!.Pos - w.SiteNow[site.Id].pos; Is(at.Length > 20 && at.Length < 200, $"moored {at.Length:F0} m off");
    Is(w.Manned(b) && !w.May(p, b.Owner), "open while they live"); Run(w, 5); Is((b.Pos - w.SiteNow[site.Id].pos - at).Length < 1, "drifted off"); int n = w.Ships.Count; Run(w, 3); Is(w.Ships.Count == n, "a second boat");
    foreach (var r in w.Raiders.Where(r => r.Site == site.Id)) { r.B.Dead = true; } Run(w, 1); Is(!w.Manned(b) && w.May(p, b.Owner) && World.Unclaimed(b), "theirs once they are dead");
    p.Seated = false; p.Walking = true; p.Frame = b.Id; p.Pos = b.Def.Rooms[0].Box.Center with { Y = b.Def.Rooms[0].Box.Min.Y + 0.05 }; p.Up = D3.Up; p.Vel = D3.Zero; Run(w, 2); Is(b.Owner == p.Id, $"not taken: {b.Owner}");
    var v = World.Load(w.Save()); Is(v.Ships.Any(s => s.Id == b.Id && s.Owner == p.Id) && v.WreckAt(site.Id)!.Boat == b.Id, "saved");
});
T("saves keep the people in wrecks; a save from before them finds them there", () =>
{
    var w = New(); Run(w, 0.5); Is(w.Raiders.Count > 0, "nobody"); var v = World.Load(w.Save()); Is(v.Save() == w.Save() && v.Raiders.Count == w.Raiders.Count, "round trip");
    var j = System.Text.Json.Nodes.JsonNode.Parse(w.Save())!.AsObject(); j.Remove("Raiders"); var old = World.Load(j.ToJsonString()); Is(old.Raiders.Count == w.Raiders.Count, $"old save: {old.Raiders.Count}");
});

Console.WriteLine("whole game");
T("a knock holes an outer wall, never a wall with another room behind it", () =>
{
    var w = New(); var s = w.Ships[0]; var r = new Rng(5); int holes = 0;
    for (int k = 0; k < 400; k++)
    {
        var at = new D3(r.Range(-4, 4), r.Range(0, 3), r.Range(-10, 12)); s.Faults.Clear(); s.Hull = 100; s.Impact(at, 1.2, "test", 0, ref r);
        foreach (var f in s.Faults.Where(f => f.Kind == "breach")) { holes++; var b = s.Def.Rooms[f.Room].Box; bool onWall = Math.Abs(f.Pos.X - b.Min.X) < 1e-6 || Math.Abs(f.Pos.X - b.Max.X) < 1e-6 || Math.Abs(f.Pos.Z - b.Min.Z) < 1e-6 || Math.Abs(f.Pos.Z - b.Max.Z) < 1e-6; Is(onWall, $"{f.Pos} not on a wall of {s.Def.Rooms[f.Room].Name}"); var n = new D3(f.Pos.X == b.Min.X ? -1 : f.Pos.X == b.Max.X ? 1 : 0, 0, f.Pos.Z == b.Min.Z ? -1 : f.Pos.Z == b.Max.Z ? 1 : 0); Is(s.Def.RoomAt(f.Pos + n * 0.4) < 0, $"{f.Pos} in {s.Def.Rooms[f.Room].Name} opens into another room"); }
    }
    Is(holes > 50, "holes " + holes);
});
T("first hour, played through the same inputs a person has", () =>
{
    var w = New(); var p = w.Players[0]; var s = w.Ships[0]; Is(!s.GravityOn, "starts in zero-g"); Run(w, 1); Is(!p.Walking, "floating");
    // drift to engineering by hand (doors are open to keep this about the panel)
    foreach (var i in new[] { 1, 6, 2 }) s.DoorOpen[i] = true; D3[] path = { new(0, 1.2, -3), new(0, 1.2, 1), new(0, 1.2, 4.2), new(-1.0, 1.3, 4.7) };
    foreach (var q in path) { int n = 0; while ((q - p.Pos).Length > 0.25 && n++ < 60 * 25) { var d = p.Rot.Inv() * ((q - p.Pos) * 1.2 - p.Vel); w.Submit("p1", new CInput(new() { X = Math.Clamp(d.X * 3, -1, 1), Y = Math.Clamp(d.Y * 3, -1, 1), Z = Math.Clamp(d.Z * 3, -1, 1) })); w.Tick(); } Is(n < 60 * 25, $"stuck at {p.Pos} going to {q}"); }
    w.Submit("p1", new CInput(default)); Run(w, 1); bool Said(string beat) { Run(w, 1.05); return p.Loan.Said.Contains(beat); }
    Is(w.Events.Any(e => e.Kind == "radio" && e.Who == "p1" && e.Text.Contains("Do you read")) && Said("wake") && Said("eng"), "the officer wakes them and talks them into Engineering: " + string.Join(",", p.Loan.Said));
    void Aim0(D3 at) { p.Rot = Quat.Look(at - p.Eye, D3.Up); p.Pitch = 0; } void Tap(string k) { Aim0(s.Def.Fix(k).Box.Center); Is(w.Look(p)?.Key == k, $"aimed {k}, saw {w.Look(p)?.Key}"); w.Submit("p1", new CInput(new() { Use = true })); Run(w, 0.1); w.Submit("p1", new CInput(default)); Run(w, 0.1); }
    Is(w.Objective(p).Contains("HEATER"), w.Objective(p)); Tap("plug5"); Is(p.CarriedPlug == "plug5", "plug"); Is(Said("plug"), "officer: a socket"); Tap("sock1"); Is(s.D("heater").Circuit == 1, "circuit"); Tap("brk2"); Run(w, 3); Is(s.GravityOn && p.Walking, "gravity back"); Is(Said("grav"), "officer: the floor, then the suit"); Is(w.Objective(p).Contains("suit") && s.P(7) < 0.01, "no air in the hold: " + w.Objective(p));
    // the suit, then through the hold's door by force, and patch the hole
    p.Give("suit"); w.ToggleSuit(p); Is(p.SuitOn && Said("suited"), "officer: the door"); Is(w.Objective(p).Contains("force"), w.Objective(p));
    void Through() { Is(Walk(w, p, 0.3, 6.3), "to door " + p.Pos); Use(w, p, "door7a", s.Id, 3); } Through(); Is(s.DoorOpen[7], "forced open"); Run(w, 1); double low = Enumerable.Range(0, 8).Where(i => i != 7).Min(s.P);
    Is(Walk(w, p, 0, 10), "hold " + p.Pos); Run(w, 4); Is(!s.DoorOpen[7], "it shuts itself"); Is(p.Torso > 80 && !p.Dead, $"through the door unhurt, {p.Torso:0}"); Console.WriteLine($"        the ship drops to {low * 100:0}% as the air goes through, hold {s.P(7) * 100:0}%, tank {s.Air:0}"); Is(Walk(w, p, 1.4, 10.2), "leak " + p.Pos); var f = s.Faults[0]; FaceTo(w, p, f.Pos); Is(w.Look(p)?.Name == "Hull breach", "see breach: " + w.Look(p)); w.Ready(p, "patch"); w.Submit("p1", new CInput(new() { Fire = true })); Run(w, 4); Is(s.Faults.Count == 0, "patched"); Is(Said("patched"), "officer: the valve"); w.Submit("p1", new CInput(default));
    Is(Walk(w, p, 0, 10) && Walk(w, p, 0.3, 7.9), "back to the door " + p.Pos); Use(w, p, "door7b", s.Id, 3); Is(s.DoorOpen[7], "out again");
    Is(Walk(w, p, 0, 5), "engineering " + p.Pos); Run(w, 12); foreach (var i in new[] { 1, 6, 2 }) s.DoorOpen[i] = true;   /* the interlock shut them on the rush of air */
    Is(Walk(w, p, 0, 1) && Walk(w, p, -1.3, 1), "life support " + p.Pos); p.Pos = new(-1.35, 0.05, 1.2); Use(w, p, "valve7", s.Id, 2); Is(s.Rooms[7].Valve == 1, "valve"); Run(w, 20); Is(s.P(7) > 0.95 && !s.CutOff(7), $"the hold fills, {s.P(7):0.00}"); w.ToggleSuit(p); p.Give("suit", -1); Is(Said("valve"), "officer: the seat");
    Is(Walk(w, p, 0, 1) && Walk(w, p, 0, -3), "cabin"); s.DoorOpen[0] = true; Is(Walk(w, p, 0, -6.6) && Walk(w, p, 0.8, -6.8), "cockpit " + p.Pos); Use(w, p, "seat", s.Id); Is(p.Seated, "seated"); Is(Said("seat"), "officer: leave the throttle alone");
    foreach (var tr in w.Econ.Traders) if (tr.Port == "home/st0") { tr.Port = ""; tr.Bay = -1; tr.Call = Visit.Away; tr.Eta = 1e9; }   /* the walk below is laid out from the first bay: keep the traders, who shift with every new item, out of it */
    w.Submit("p1", new CShip("auto", 2)); double t = 0; while (!(s.Dock == DockState.Docked && s.BayP >= 1) && t < 400) { Run(w, 1); t++; } Is(s.Dock == DockState.Docked, $"docked? {s.ApNote} rel {s.Pos - w.SiteNow["home/st0"].pos} hull {s.Hull}"); Is(s.Hull == 100, "clean docking, hull " + s.Hull); Is(Said("docked"), "officer: the terms"); Is(p.Warmth > 40, "cold, not frozen: " + p.Warmth); Console.WriteLine($"        docked after {t} s");
    w.Submit("p1", new CShip("stand")); Run(w, 0.2); s.DoorOpen[3] = s.DoorOpen[4] = true; var bay = w.BayOf(s); bool WalkIn(double x, double z, double max = 12) => bay.Place(new D3(x, 0, z)) is var q && Walk(w, p, q.X, q.Z, max); bool WalkShip(double x, double z) => bay.Out(new D3(x, 0, z)) is var q && Walk(w, p, q.X, q.Z); Is(WalkShip(0, -6.6) && WalkShip(0, 0.1), "corridor " + p.Pos); Is(WalkShip(4.5, 0.1), "dock platform " + p.Pos + p.Frame); Is(p.Frame == "home/st0", "frame " + p.Frame);
    Is(WalkIn(12, 0) && p.Pos.Y < 0.2, "down the steps " + p.Pos); Is(WalkIn(18, 0) && Walk(w, p, 14.6, -4) && Walk(w, p, 14.6, 0), "along the docks " + p.Pos); Is(Walk(w, p, 30.5, 0, 20) && Walk(w, p, 35.5, -4.5) && Walk(w, p, 42.2, -10.3), "board " + p.Pos); Use(w, p, "board", "home/st0"); Is(w.Events.Any(e => e.Text == "board"), "board ui");
    var c = w.Econ.St("home/st0").Board.FirstOrDefault(c => c.Kind == "haul" && s.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty <= s.HoldMax); /* one that fits her hold, as a person would pick */ if (c != null) { w.Submit("p1", new CTrade("accept", c.Id)); Run(w, 0.1); Is(w.Players[0].Jobs.Count == 1, "accepted"); }
    Is(w.Refused(w.Players[0]) == false, "ok"); p.Credits = 5000; w.Submit("p1", new CTrade("pay", "", w.Players[0].Loan.Payment)); Run(w, 0.1); Is(w.Players[0].Loan.NextDue > 90000, "paid");
    // and fly the cargo to another station
    Is(Walk(w, p, 35.5, -4.5) && Walk(w, p, 30.5, 0) && Walk(w, p, 14.6, 0, 20) && Walk(w, p, 14.6, -4) && WalkIn(18, 0, 20) && WalkIn(12, 0) && WalkShip(4.5, 0.1) && WalkShip(0.2, 0.1) && WalkShip(0, -3) && WalkShip(0, -6.6) && WalkShip(0.8, -6.8), "back aboard " + p.Pos); Use(w, p, "seat", s.Id); s.DoorOpen[3] = false; w.Submit("p1", new CShip("launch")); Run(w, 14 + World.BayVent + 1); Is(s.Dock == DockState.Free, "launched " + s.Dock);
    foreach (var dest in new[] { c?.To ?? "home/st1", "home/wk0" }) { bool dock = w.Site(dest)!.Def == "station"; w.Submit("p1", new CShip("target", 0, dest)); w.Submit("p1", new CShip("auto", 1)); t = 0; while (t < 1500 && (dock ? s.Dock != DockState.Docked : s.Autopilot != 3) && !p.Dead) { p.Food = p.Water = 100; if (dock && s.Autopilot == 3) w.Submit("p1", new CShip("auto", 2)); Run(w, 1); t++; } Is(dock ? s.Dock == DockState.Docked : s.Autopilot == 3, $"{dest}: {s.ApNote} sc {s.Super} {s.ScSpeed} dist {(w.TargetPos(s) - s.Pos).Length} fuel {s.Fuel} ap {s.Autopilot} dead {p.Cause}\n{string.Join("\n", s.Log.TakeLast(6))}"); Console.WriteLine($"        {w.Site(dest)!.Name} after {t} s, fuel {s.Fuel:0}, hull {s.Hull:0}"); Is(s.Hull == 100, "hull"); if (dock) { int cr = p.Credits; if (c != null) { w.Submit("p1", new CTrade("deliver", c.Id)); Run(w, 0.1); Is(p.Credits > cr, "paid for haul"); } w.Submit("p1", new CTrade("fuel")); w.Submit("p1", new CShip("launch")); Run(w, 14 + World.BayVent + 1); } }
    // spacewalk to the derelict
    w.Submit("p1", new CShip("stand")); p.SuitOn = true; p.SuitO2 = p.SuitBattery = 100; Run(w, 0.2); p.Pos = new(1.6, 0.05, 0.1); p.Crouched = false; s.AirlockPump = 0; s.Rooms[4].Gas = 0; s.Rooms[4].Valve = 0; Run(w, 0.5); s.DoorOpen[4] = true; Run(w, 0.2);
    Is(Walk(w, p, 2.8, 0.1, 5) || p.Frame != s.Id || !p.Walking, "doorway"); for (int k = 0; k < 60 * 12 && p.Frame == s.Id && p.Pos.X < 7; k++) { var d = p.Rot.Inv() * D3.Right; w.Submit("p1", new CInput(new() { X = d.X, Y = d.Y, Z = d.Z })); w.Tick(); } Is(!p.Walking, $"outside and floating {p.Pos}"); var wk = w.Site("home/wk0")!; int g = 0; D3 goal() { var r = w.SiteRot(wk); var wp = w.SiteNow["home/wk0"].pos + r * (g == 0 ? new D3(14, 2, 6) : new D3(0, 2, 6)); var (fp, _, fr, _) = w.FramePose(p.Frame); return fr.Inv() * (wp - fp); }
    for (t = 0; t < 60 * 90; t++) { var q = goal(); if ((q - p.Pos).Length < 1.5) { if (++g == 2) break; continue; } var d = p.Rot.Inv() * (((q - p.Pos) * 0.35).ClampLen(4) - p.Vel); w.Submit("p1", new CInput(new() { X = Math.Clamp(d.X * 3, -1, 1), Y = Math.Clamp(d.Y * 3, -1, 1), Z = Math.Clamp(d.Z * 3, -1, 1) })); w.Tick(); }
    Is(g == 2 && p.Frame == "home/wk0", $"reached wreck? g {g} frame {p.Frame} pos {p.Pos} {p.Cause}"); Console.WriteLine($"        crossed to the wreck in {t / 60:0} s, suit battery {p.SuitBattery:0}%");
});
T("save and load continues identically", () => { var w = New(); Run(w, 5); var v = World.Load(w.Save()); Is(v.Save() == w.Save(), "round trip"); Run(w, 5); Run(v, 5); Is((v.Ships[0].Pos - w.Ships[0].Pos).Length < 1e-3 && Math.Abs(v.Ships[0].Air - w.Ships[0].Air) < 1e-6, $"diverged {(v.Ships[0].Pos - w.Ships[0].Pos).Length}"); });
T("every place names its system, and another system's places are never mistaken for ours", () =>
{
    var w = New(); var far = StarSystem.Generate(99, "far"); var same = StarSystem.Generate(7, "far"); Is(w.Targets().All(t => StarSystem.SystemOf(t.id) == "home"), "unaddressed place"); Is(!far.Sites.Select(s => s.Id).Concat(far.Bodies.Select(far.Ref)).Intersect(w.Targets().Select(t => t.id)).Any(), "two systems share an address");
    Is(same.Name == w.Sys.Name && same.Sites.Zip(w.Sys.Sites).All(p => p.First.Name == p.Second.Name && p.First.Seed == p.Second.Seed), "the address changed what is generated");
    Is(w.Sys.BodyAt("home/b1") == w.Sys.Bodies[1] && w.Sys.BodyAt("far/b1") == null && w.Sys.BodyAt("home/st0") == null && w.Sys.BodyAt("") == null && w.Sys.BodyAt("home/b999") == null && w.Site("far/st0") == null, "lookup");
    var jobs = w.Econ.Stations.SelectMany(s => s.Board).Concat(Economy.Create(far) is var e && Tick(e) ? e.Stations.SelectMany(s => s.Board) : Array.Empty<Contract>()).ToList(); Is(jobs.Count >= 60 && jobs.Select(c => c.Id).Distinct().Count() == jobs.Count, "contract ids clash"); bool Tick(Economy e) { e.Tick(far, 0); return true; }
    var s0 = w.Ships[0]; s0.Target = "far/b1"; s0.Autopilot = 1; Run(w, 1); w.Submit("p1", new CShip("target", 0, "far/st0")); Run(w, 0.1); Is(s0.Target == "far/b1", "accepted a target in another system");
});
// A save as it was before the loan and the contracts belonged to each player.
string Before(string json) { var d = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(json)!; var p = d["Players"]![0]!.AsObject(); d["Debt"] = p["Loan"]!.DeepClone(); d["Active"] = p["Jobs"]!.DeepClone(); p.Remove("Loan"); p.Remove("Jobs"); return d.ToJsonString(World.Json); }
T("version 1 saves load with every address filled in", () =>
{
    var w = New(); Quiet(w); var p = w.Players[0]; var s = w.Ships[0]; p.Name = "st0"; w.Players[0].Jobs.Add(w.Econ.St("home/st0").Board[0]); w.Mined["home/fd0ore1"] = 3; w.Charted.Add("home/fd0"); w.Drops.Add(new() { Id = 9, Frame = "home/wk1", Items = new() { ["steel"] = 1 }, Expires = 1e9 }); w.Raiders.Clear(); /* nobody lived in wrecks then */ p.AtTerminal = false; p.TermAt = "home/wk0"; s.Target = "home/b2";
    Empty(w); var now = w.Save(); var bn = (System.Text.Json.Nodes.JsonObject)System.Text.Json.Nodes.JsonNode.Parse(Before(now))!; bn["Version"] = 1; /* only the save's own version: a terminal keeps a "Version" too */ var old = System.Text.RegularExpressions.Regex.Replace(bn.ToJsonString(World.Json), "\"home/c(\\d+)\"", "$1").Replace("\"home/", "\""); Is(!old.Contains("home/") && old != now, "not an old save");
    var v = World.Load(old); Is(v.Save() == now, "differs from a save made today"); Is(v.Players[0].Name == "st0" && v.Players[0].Frame == s.Id, "touched something that is not a place"); Run(v, 5); Run(w, 5); Is(v.Save() == w.Save(), "diverged");
    try { World.Load(now.Replace($"\"Version\":{SaveData.Current}", $"\"Version\":{SaveData.Current + 1}")); } catch (InvalidDataException) { return; } Is(false, "loaded a save from the future");
});
Console.WriteLine("more than one player");
T("everybody has their own debt, contracts and ship", () =>
{
    var w = New(); var a = w.Players[0]; var b = w.Join("Second"); Is(b.Id == "p2" && !b.Online && w.Ships.Count == 2 && w.Ships[1].Owner == "p2", "joined"); w.Connect(b, true); Run(w, 1); Is(b.Frame == w.Ships[1].Id && !b.Dead, "aboard their own ship"); Is((w.Ships[0].Pos - w.Ships[1].Pos).Length > 150, "ships apart");
    a.Loan.Debt = 0; b.Loan.Missed = 3; Is(!w.Refused(a) && w.Refused(b), "refusals are personal"); b.Jobs.Add(new() { Id = "x", Title = "Job", Kind = "supply", Good = "steel", Qty = 1, To = "home/st0", Expires = 1e9 }); Is(w.Job(a) == null && w.Job(b) != null, "jobs are personal"); Is(w.Objective(b).Contains("HAB"), w.Objective(b));
    w.Submit("p2", new CSay("hello\nthere")); w.Events.Clear(); w.Tick(); Is(w.Events.Count(e => e.Kind == "chat" && e.Text == "Second\nhellothere") == 2, "chat reaches both");
});
T("time stands still for people who are offline", () =>
{
    var w = New(); Quiet(w); var b = w.Join("Second"); w.Connect(b, true); var s = w.Ships[1]; Run(w, 1); b.Jobs.Add(new() { Id = "x", Title = "Job", Kind = "supply", Good = "steel", Qty = 1, To = "home/st0", Expires = w.Now + 600 }); double due = b.Loan.NextDue - w.Now, food = b.Food, fuel = s.Fuel; w.Connect(b, false); var off = s.Pos - w.SiteNow["home/st0"].pos;
    w.Players[0].Loan.Debt = 0; w.Debug = true; w.Submit("p1", new CCheat("time 72")); Run(w, 5); Is(w.Parked(s) && Math.Abs(s.Fuel - fuel) < 1e-9, "ship shut down"); Is((s.Pos - w.SiteNow["home/st0"].pos).Length < 20000 && !s.Destroyed, "ship kept its place"); Is(b.Loan.Missed == 0 && b.Jobs.Count == 1, "nothing fell due");
    var v = World.Load(w.Save(), false); Is(v.People.Count() == 0, "nobody is online after loading on a server"); b = v.Who("p2")!; Run(v, 2); v.Connect(b, true); Run(v, 1); Is(Math.Abs(b.Loan.NextDue - v.Now - due) < 3 && Math.Abs(b.Jobs[0].Expires - v.Now - 600) < 3, "clocks go on from where they were"); Is(Math.Abs(b.Food - food) < 0.1 && b.Frame == "ship2" && !b.Dead, "back aboard, no hungrier"); Is(!v.Parked(v.Ships[1]), "ship awake");
});
T("somebody who left aboard a docked ship comes back aboard, or to the clinic if it was stored", () =>
{
    var w = New(); Quiet(w); var b = w.Join("Second"); w.Connect(b, true); var s = w.Ships[1]; Run(w, 0.5); b.Frame = s.Id; b.Walking = true; b.Pos = new(0, 0.05, -3); Dock2(w, s, "home/st0"); Run(w, 0.5); Is(b.Frame == "home/st0" && w.RoomOf(b).ship == s, "docked, in the ship");
    w.Connect(b, false); Is(b.Frame == s.Id, "kept with the ship"); Run(w, 1); w.Connect(b, true); Run(w, 0.5); Is(w.RoomOf(b).ship == s && b.Frame == "home/st0", "back aboard"); w.Connect(b, false); s.Dock = DockState.Stored; s.Bay = -1; w.Connect(b, true); Run(w, 0.5); Is(b.Frame == "home/st0" && w.RoomOf(b).ship == null && !b.Dead, "clinic");
});
T("a stranger cannot use your ship; crew can", () =>
{
    var w = New(); Quiet(w); var s = w.Ships[0]; var a = w.Players[0]; var b = w.Join("Second"); w.Connect(b, true); b.Frame = s.Id; b.Walking = true; b.Up = D3.Up; b.SuitOn = true; b.Pos = new(0, 0.02, -6.2); b.Vel = D3.Zero; a.Pos = new(0, 0.02, 10); Run(w, 0.3);
    FaceTo(w, b, s.Def.Fix("seat").Box.Center); Is(w.Look(b) is { Use: "", Alt: { } alt } && alt.Contains("Tester"), "seat refused: " + w.Look(b)); b.Pos = new(0, 0.02, 9); Run(w, 0.2); Is(w.RoomOf(b).room == 7 && w.Store(b, "hold") == null, "hold shut");
    int steel = s.Cargo["patch"]; w.Submit("p2", new CItem("take", "patch", 1)); w.Submit("p2", new CSlot("hold", 0, "pack")); Run(w, 0.1); Is(s.Cargo["patch"] == steel, "nothing taken"); w.Submit("p1", new CCrew("p2", true)); Run(w, 0.1); Is(w.Store(b, "hold") != null && w.May(b, "p1") && !w.May(a, "p2"), "crew may, one way only");
    w.Submit("p1", new CCrew("p2", false)); w.Rules.Protect = Protection.PvP; Run(w, 0.1); Is(w.Store(b, "hold") != null, "open to all in PvP"); w.Rules.Protect = Protection.OfflineSafe; w.Connect(a, false); Is(w.Store(b, "hold") == null, "safe while the owner is away");
});
void Dock2(World w, Ship s, string st) { s.Dock = DockState.Docked; s.DockedAt = st; s.Bay = w.FreeBays(st).First(); s.Pos = w.SiteNow[st].pos + w.BayOf(s).Ship; s.Rot = w.BayOf(s).Rot; foreach (var q in w.Players.Where(q => q.Frame == s.Id)) { q.Pos = w.BayOf(s).Out(q.Pos); q.Frame = st; } }
T("playtests: each one starts where it says, and nobody dies of it", () =>
{
    foreach (var t in World.Playtests) foreach (ulong seed in new ulong[] { 7, 21 })
    {
        var w = World.Create(seed, "Tester", false, true); var p = w.Players[0]; var b = w.Join("Second"); w.Connect(b, true); Run(w, 1); w.Submit("p1", new CCheat("test " + t.Id)); w.Tick(); Is(w.Events.Any(e => e.Kind == "cheat" && e.Text.StartsWith(t.Title)), t.Id + ": " + string.Join("; ", w.Events.Where(e => e.Kind == "cheat").Select(e => e.Text))); Run(w, 0.5); var aim = w.Look(p)?.Use ?? ""; var s = w.Ships[0];
        switch (t.Id)
        {
            case "warren": Is(s.DockedAt == "home/st4" && w.RoomOf(p).ship == s, "warren"); break; case "drill": Is(aim.Contains("drill"), "drill: " + aim); break; case "extractor": Is(aim.Contains("anchor"), "extractor: " + w.Look(p)); break; case "harvest": Is(w.Look(p) is { Key: var k } && k.StartsWith("rig") && w.Read(w.Rigs[0]).Ore > 20, "harvest: " + w.Look(p)); break;
            case "salvage": Is(w.Look(p) != null, "salvage sees nothing"); break; case "carry": Is(s.Cargo.GetValueOrDefault("thruster") == 1 && w.RoomOf(p) is var (rs, r) && rs == s && r == 7, "carry: room " + w.RoomOf(p).room); break; case "sell": Is(s.Dock == DockState.Docked && s.Cargo["ferrite"] >= 12, "sell"); break; case "dock": Is(p.Seated && s.Dock == DockState.Free, "dock"); break; case "together": Is(w.RoomOf(b).ship == s && w.May(b, "p1"), "together"); break; case "base": Is(w.RoomOf(p) is var (bs_, br_) && bs_ != null && bs_.Landed && br_ == bs_.Def.HoldRoom && bs_.Cargo.GetValueOrDefault("kit_core") == 1 && bs_.Cargo.GetValueOrDefault("kit_hab") == 1 && bs_.CargoBulk() <= bs_.HoldMax && p.Has("icell", 4) && p.Has("airtank", 4), "base: " + w.RoomOf(p)); break; case "vehicles": Is(w.RoomOf(p) is var (vs, vr) && vs != null && vs.Landed && vr == vs.Def.HoldRoom && new[] { "rover", "bike", "hauler" }.All(k => vs.Cargo.GetValueOrDefault(k) == 1), "vehicles: " + w.RoomOf(p)); break;
            case "base2": Is(w.Modules.Count(m => m.Owner == p.Id) >= 9 && w.Modules.Any(m => m.Owner == p.Id && m.Kind == "hab") && w.Rigs.Any(r => r.Owner == p.Id) && World.IsGround(p.Frame) && w.Modules.Where(m => m.Kind == "core" && m.Owner == p.Id).Sum(c => w.BaseOf(c).Count) == w.Modules.Count(m => m.Owner == p.Id), $"base2: {w.Modules.Count(m => m.Owner == p.Id)} modules ({string.Join(" ", w.Modules.Where(m => m.Owner == p.Id).Select(m => m.Kind))}), all in one base, frame {p.Frame}"); break;
            case "freight": Is(p.Jobs.Any(j => j.Kind == "freight" && j.Qty > 2) && w.Ships.First(x => x.Id == p.Flies) is { Dock: DockState.Docked } fs && fs.Cargo.GetValueOrDefault("hauler") == 1 && fs.Cargo.GetValueOrDefault("crate") > 2 && w.Site(fs.DockedAt)!.Type == "City", "freight: " + string.Join(", ", p.Jobs.Select(j => j.Title))); break;
            case "combat": Is(p.Seated && s.Armed && s.ShieldGen != "" && s.Cargo.GetValueOrDefault("shells") > 100 && w.Ships.Any(x => World.IsNpc(x) && (x.Pos - s.Pos).Length is > 1000 and < 1500), "combat: no drone ahead or no guns"); break;
            case "hire": Is(w.StationOf(p) is { } hs && w.HiresRovers(hs) && p.Credits >= World.HireDeposit && !w.Refused(p), "hire: at " + w.StationOf(p)); break; case "fight": Is(p.InHand == "pistol" && p.Mag == 8 && w.Raiders.Count(r => r.Site == p.Frame && !r.B.Dead) >= 2 && w.Raiders.All(r => r.Mood == Mood.Idle), "fight: " + string.Join(",", w.Raiders.Where(r => r.Site == p.Frame).Select(r => r.Mood))); break;
        }
        if (t.Id == "lost") { Is(p.Seated && p.SuitOn && s.Hull < 13 && World.PolicyOn(p, s.Id) is { } lp && w.Covers(lp) && w.Wings.Any(g => g.Mark == s.Id && g.Stage == Wing.Fight), "lost: not insured, suited and under fire"); Run(w, 30); Is(!p.Dead && s.Destroyed && p.Adrift >= 0 && World.PolicyOn(p, s.Id)!.Lost >= 0, $"lost, seed {seed}: destroyed {s.Destroyed}, dead {p.Dead}, adrift {p.Adrift}"); _ = World.Load(w.Save()); continue; }
        Run(w, 15); Is(!p.Dead && !b.Dead && !s.Destroyed && p.Torso > 99, $"{t.Id}, seed {seed}: hurt"); _ = World.Load(w.Save());
    }
});
Console.WriteLine("network");
Player Server(Lan n, Replica r) => n.W.Who(r.Me)!;
T("a landed ship and people on the ground reach everybody", () =>
{
    var n = new Lan(New()); var a = n.Add("Ada"); var bo = n.Add("Bob"); n.Run(2); var pa = Server(n, a); var pb = Server(n, bo); var s = n.W.Ships.First(x => x.Owner == pa.Id); var b = n.W.FirstLanding()!; var (up, along) = n.W.LowSun(b); Is(n.W.PutDown(s, b.Id, up, along), "set down");
    foreach (var (q, x) in new[] { (pa, 25.0), (pb, 28.0) }) { q.Seated = q.AtTerminal = false; q.SuitOn = true; q.Frame = s.LandedAt; q.Pos = new(x, 0, 0); q.Pos = q.Pos.With(1, n.W.Floor(q.Frame, q.Pos)); q.Walking = true; q.Up = D3.Up; q.Vel = D3.Zero; }
    n.Run(4); D3 On(World w, Ship x) => w.BodyRot(b.Id, w.Now).Inv() * (x.Pos - w.BodyNow[b.Id]); /* clocks differ a little: compare on the turning ground */ var cs = a.W.Ship_(s.Id)!; Is(cs.Landed && cs.LandedAt == s.LandedAt && (On(a.W, cs) - On(n.W, s)).Length < 0.1, $"Ada's copy of her ship: landed {cs.Landed}, {(On(a.W, cs) - On(n.W, s)).Length:0.00} m off");
    Is(a.P.Frame == s.LandedAt && (a.P.Pos - pa.Pos).Length < 0.05, $"Ada on the ground: {a.P.Frame} {(a.P.Pos - pa.Pos).Length:0.00} m off");
    Is(bo.W.Who(pa.Id) is { } ada && ada.Frame == s.LandedAt && (ada.Pos - pa.Pos).Length < 0.3, $"Bob sees Ada on the ground: {bo.W.Who(pa.Id)?.Frame}");
    Is(bo.W.Ship_(s.Id) is { Landed: true } bs && (On(bo.W, bs) - On(n.W, s)).Length < 0.5, "Bob sees her ship standing there");
});
T("differences between versions always rebuild the new one", () =>
{
    var r = new Rng(4); for (int k = 0; k < 4000; k++) { var a = Enumerable.Range(0, (int)r.Int(0, 80)).Select(_ => (byte)r.Int(0, 3)).ToArray(); var b = a.ToList(); for (int i = (int)r.Int(0, 4); i > 0; i--) { int at = (int)r.Int(0, b.Count); if (r.Int(0, 2) == 0 && at < b.Count) b[at] = (byte)r.Int(0, 9); else if (r.Int(0, 1) == 0) b.Insert(at, 7); else if (at < b.Count) b.RemoveAt(at); } Is(Patch.Apply(a, Patch.Make(a, b.ToArray())).SequenceEqual(b), "case " + k); }
});
T("ships, people and stations survive the trip", () =>
{
    var w = New(); Quiet(w); void Same<V>(V v, Func<V> blank) where V : class { var a = new Writer(); Codec<V>.Write(a, v); var r = new Reader(a.Span); var c = Codec<V>.Read(ref r, blank())!; Is(r.End, typeof(V).Name + " left over"); var b = new Writer(); Codec<V>.Write(b, c); Is(a.Span.SequenceEqual(b.Span), typeof(V).Name + " changed"); Console.WriteLine($"        {typeof(V).Name} {a.Length} bytes"); }
    Same(w.Ships[0], () => Ship.New("x", "Kestrel")); Same(w.Ships[0], () => new Ship()); Same(w.Players[0], () => new Player()); Same(w.Econ.Stations[0], () => new StationState()); Same(w.Wrecks[0], () => new WreckState()); Same(w.Econ.Traders, () => new()); Same(w.Prices, () => new()); Same(w.Sys.Sites, () => new()); Same(w.Ships[0].Computers[0].Cpu, () => new Cpu());
});
T("every command survives the trip, and nonsense does not", () =>
{
    foreach (var c in new Cmd[] { new CShip("super", 2, "x"), new CItem("take", "patch", 3), new CSlot("hold", 1, "pack"), new CTrade("buy", "steel", 2), new CKey(65), new CLeaveTerminal(), new CFlash(0, "void main(){}", "lc"), new CDebug(0, "break", 4), new CRespawn(), new CCheat("god"), new CCrew("p2", true), new CSay("hello"), new CSyn("found", "", "Iron Wake", 1) }) { var a = new Writer(); Is(Orders.Write(a, c), c.GetType().Name + " cannot be sent"); var r = new Reader(a.Span); Is(Orders.Read(ref r).Equals(c) && r.End, c.ToString()); }
    Is(!Orders.Write(new Writer(), new CLoad(new(0, "", "lc"), null, "")), "a client could send a finished build"); var g = new Rng(8); for (int k = 0; k < 20000; k++) { var b = Enumerable.Range(0, (int)g.Int(0, 40)).Select(_ => (byte)g.Next()).ToArray(); try { var r = new Reader(b); Orders.Read(ref r); } catch (BadMessage) { } }
});
T("the sealed pipe refuses anything altered or repeated", () =>
{
    var (a, pa) = Seal.Half(); var (b, pb) = Seal.Half(); using var c = Seal.Join(a, pb, pa, pb, false); using var s = Seal.Join(b, pa, pa, pb, true); var big = Enumerable.Range(0, 5000).Select(i => (byte)(i / 50)).ToArray(); var m = c.Close(big, 0); Is(m.Length < 1000, "not compressed"); var bent = m.ToArray(); bent[20] ^= 1; Is(s.Open(bent, 0, 1 << 20) == null, "altered"); Is(s.Open(m, 0, 1000) == null, "over the limit"); var m2 = c.Close(big, 0); Is(s.Open(m2, 0, 1 << 20)!.SequenceEqual(big), "opened"); Is(s.Open(m2, 0, 1 << 20) == null, "repeated"); Is(s.Open(c.Close(big, 1), 0, 1 << 20) == null, "wrong lane"); Is(c.Open(c.Close(big, 0), 0, 1 << 20) == null, "sent back to its sender");
});
T("people in a wreck reach a player who goes aboard, move as they do there, and are forgotten when the player leaves", () =>
{
    var n = new Lan(New()); var a = n.Add("Ada"); n.Run(2); var p = Server(n, a); var r = n.W.Raiders.First(x => x.Site == "home/wk1"); Is(a.W.Raiders.Count == 0, "told about a wreck far away");
    p.Frame = r.Site; p.Pos = r.B.Pos + new D3(0, 40, 0); p.Walking = false; p.Vel = D3.Zero; p.SuitOn = true; n.Run(2); var c = a.W.Raiders.FirstOrDefault(x => x.Id == r.Id); Is(c != null && (c.B.Pos - r.B.Pos).Length < 0.5 && c.B.InHand == "pistol" && c.B.Id.StartsWith('r'), $"{c?.B.Pos} {r.B.Pos} {c?.B.InHand}");
    r.B.Dead = true; n.Run(0.5); Is(c!.B.Dead, "still standing"); p.Frame = "home/st0"; p.Pos = new(0, 0.02, 0); p.Walking = true; n.Run(2); Is(a.W.Raiders.All(x => x.Site != r.Site), "remembered after leaving");
});
T("joining: a player is known by their key, not their name", () =>
{
    var n = new Lan(New(), new() { Password = "sesame" }); var id = Identity.New(); var a = n.Add("Ada", 3, id: id, pass: "sesame"); var bad = n.Add("Bob", 3, pass: "guess"); var thief = n.Add("Ada", 3, pass: "sesame"); var sus = n.Add("Eve", 3, pass: "sesame", trust: _ => false); n.Run(3);
    Is(a.Stage == Replica.Step.Playing, a.Stage + a.Error); Is(bad.Stage == Replica.Step.Failed && bad.Error == "Wrong password", bad.Error); Is(thief.Stage == Replica.Step.Playing && thief.Me != a.Me && Server(n, thief).Name == "Ada 2", "somebody took over a name"); Is(sus.Stage == Replica.Step.Failed, "trusted a different server"); Is(a.Roster.L.Count == 3 && a.W.Players.Count == 3, "roster " + a.Roster.L.Count);
    var p = Server(n, a); int before = p.Credits; n.C[0].l.Dead = true; n.S.Disconnected(n.C[0].c); Is(!p.Online, "left"); var back = n.Add("Ada B", 3, id: id, pass: "sesame"); n.Run(3); Is(back.Me == a.Me && p.Online && p.Name == "Ada B" && n.W.Ships.Count == 3, "came back as themselves"); Is(back.P.Credits == before, "credits"); var twice = n.Add("Ada C", 3, id: id, pass: "sesame"); n.Run(3); Is(twice.Stage == Replica.Step.Playing && back.Stage == Replica.Step.Failed && n.W.People.Count() == 3, "the same person twice");
});
T("rubbish on the wire closes one connection and disturbs nobody else", () =>
{
    var n = new Lan(New()); var a = n.Add("Ada"); n.Run(1); var g = new Rng(3); for (int k = 0; k < 300; k++) { var l = new BadLink(new Rng(1), 0, 0, 0); var c = n.S.Connect(new BadLink.End(l, false)); n.S.Receive(c, Enumerable.Range(0, (int)g.Int(0, 300)).Select(_ => (byte)g.Next()).ToArray(), k % 2 == 0); Is(c.Address == "test" && l.Dead, "accepted"); } n.S.Connect(new BadLink.End(new BadLink(new Rng(1), 0, 0, 0), false)); n.Run(1); Is(a.Stage == Replica.Step.Playing && n.S.Clients.Count == 2, "Ada was disturbed");
});
(MoveInput, CFly?) Wander(Replica r, ref int k) { k++; return (new MoveInput(k / 50 % 3 - 1, 0, k / 90 % 2 == 0 ? 1 : -1, 0, Math.Sin(k / 37.0) * 0.03, Math.Sin(k / 61.0) * 0.004, k % 200 > 150, k % 400 > 360, k % 170 == 0, false, false), null); }
void Aboard(Player p, Ship s, double z = -3) { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(0, 0.05, z); p.Vel = D3.Zero; }
T("driving a rover is predicted: hardly ever corrected on a good line, and both sides end in the same place", () =>
{
    int k = 0; bool go = true; var n = new Lan(New()); var a = n.Add("Ada", 3, play: r => { k++; return (go ? new MoveInput(Math.Sin(k / 70.0) * 0.8, 0, k % 400 < 330 ? -1 : 1, 0, Math.Sin(k / 37.0) * 0.02, 0, false, false, k % 500 > 470, false, false) : new MoveInput { Jump = true }, null); }); n.Run(2);
    var pa = Server(n, a); var s = n.W.Ships.First(x => x.Owner == pa.Id); var b = n.W.FirstLanding()!; var (up, along) = n.W.LowSun(b); Is(n.W.PutDown(s, b.Id, up, along), "set down");
    var v = new Rover { Id = "rv1", Owner = pa.Id, Frame = s.LandedAt, Pos = new(30, 0, 0) }; v.Pos = v.Pos.With(1, n.W.Floor(v.Frame, v.Pos)); n.W.Rovers.Add(v); pa.Seated = pa.AtTerminal = false; pa.SuitOn = true; pa.Frame = v.Frame; pa.Pos = v.Pos; pa.Rot = Quat.Identity; pa.Vel = D3.Zero; pa.Walking = false; pa.Up = D3.Up; pa.Grounded = 3; pa.Rides = v.Id; v.Rider = pa.Id;
    n.Run(3); int c = a.Corrections; var at = pa.Pos; n.Run(25); go = false; n.Run(10); Console.WriteLine($"        {a.Corrections - c} corrections in {a.Poses} positions; {(pa.Pos - at).Length:0} m driven"); Is(a.P.Rides == v.Id && a.W.Rovers.Count == 1, "Ada's copy is not in the rover");
    Is(a.Corrections - c <= 6, "corrections " + (a.Corrections - c)); Is(a.P.Frame == pa.Frame && (a.P.Pos - pa.Pos).Length < 0.05, $"{a.P.Frame} {a.P.Pos} and {pa.Frame} {pa.Pos}");
});
T("walking on a good line is never corrected", () =>
{
    int k = 0; var n = new Lan(New()); var a = n.Add("Ada", 3, play: r => Wander(r, ref k)); n.Run(2); Aboard(Server(n, a), n.W.Ship_(Server(n, a).Frame)!); n.Run(3); int c = a.Corrections; n.Run(30); Console.WriteLine($"        {a.Corrections - c} corrections in {a.Poses} positions"); Is(a.Corrections - c <= 3, "corrections " + (a.Corrections - c));
});
T("walking on a bad line stays smooth and ends in the same place", () =>
{
    int k = 0; bool go = true; var n = new Lan(New()); var a = n.Add("Ada", 8, 4, 0.08, play: r => go ? Wander(r, ref k) : (default, null)); n.Run(4); Aboard(Server(n, a), n.W.Ship_(Server(n, a).Frame)!); n.Run(3); int c = a.Corrections; n.Run(30); go = false; n.Run(3); var p = Server(n, a); Console.WriteLine($"        {a.Corrections - c} corrections; {n.C[0].c.BytesOut / 37 / 1024.0:0.0} KB/s down, {n.C[0].c.BytesIn / 37 / 1024.0:0.0} KB/s up");
    Is(a.P.Frame == p.Frame && (a.P.Pos - p.Pos).Length < 0.02, $"{a.P.Frame} {a.P.Pos} and {p.Frame} {p.Pos}"); Is(a.Corrections - c < 60, "corrections " + (a.Corrections - c));
});
T("flying on a bad line: the pilot's own ship answers at once and agrees with the server", () =>
{
    int k = 0; bool go = true; var n = new Lan(New()); var a = n.Add("Ada", 6, 3, 0.05, play: r => { k++; return (default, go ? new CFly(0.6, 0, 0, Math.Sin(k / 80.0) * 0.5, Math.Sin(k / 130.0) * 0.5, 0) : new CFly(0, 0, 0, 0, 0, 0)); }); n.Run(3); var p = Server(n, a); var s = n.W.Ship_(p.Frame)!; foreach (var f in s.Faults.ToList()) s.Repair(f); Aboard(p, s, -8.8); p.Seated = true; n.Run(2); int c = a.Corrections; n.Run(20); Is(p.Seated && a.P.Seated, "seated"); Is(s.Vel.Length > 0 && (s.Vel - s.RefVel).Length > 5, "the ship did not move"); go = false; n.Run(6);
    var mine = a.W.Ship_(s.Id)!; var (sp, _) = n.W.SiteNow["home/st0"]; var (mp, _) = a.W.SiteNow["home/st0"]; double off = (s.Pos - sp - (mine.Pos - mp) + (mine.Vel - a.W.SiteNow["home/st0"].vel) * (a.W.Now - n.W.Now)).Length; /* the client's clock runs ahead on purpose */ Console.WriteLine($"        {a.Corrections - c} corrections, {off:0.000} m apart"); Is(off < 3, "apart " + off); Is(a.Corrections - c < 80, "corrections " + (a.Corrections - c));
});
T("two people see each other, and what one does reaches the other", () =>
{
    int k = 0; var n = new Lan(New()); var a = n.Add("Ada", 4, 2, 0.05, play: r => Wander(r, ref k)); var b = n.Add("Bob", 5, 2, 0.05); n.Run(3); var pa = Server(n, a); var pb = Server(n, b); var s = n.W.Ship_(pa.Frame)!; foreach (var f in s.Faults.ToList()) s.Repair(f); Aboard(pa, s); Aboard(pb, s, 2); pa.SuitOn = true; n.Run(3); double worst = 0; for (int i = 0; i < 20; i++) { n.Run(0.25); var seen = b.W.Who(a.Me)!; Is(seen.Frame == s.Id, "in " + seen.Frame); worst = Math.Max(worst, (seen.Pos - pa.Pos).Length); } Is(worst < 2.5, "far from the truth: " + worst); Is(b.W.Who(a.Me)!.SuitOn, "suit");
    a.Send(new CSay("hello")); b.W.Events.Clear(); bool heard = false; for (int i = 0; i < 30 && !heard; i++) { n.Run(0.1); heard = b.W.Events.Any(e => e.Kind == "chat" && e.Text == "Ada\nhello"); } Is(heard, "chat");   // both ends drop and resend: give it time pa.Pos = new(0, 0.05, -3); a.Send(new CShip("light", 0)); s.DoorOpen[0] = !s.DoorOpen[0]; s.Cargo["steel"] = 7; n.Run(1); var m = b.W.Ship_(s.Id)!; Is(m.DoorOpen[0] == s.DoorOpen[0] && m.Cargo["steel"] == 7, "ship state"); Is(Math.Abs(m.Rooms[2].Temp - s.Rooms[2].Temp) < 1, "rooms");
    n.S.Disconnected(n.C[0].c); n.Run(1); Is(b.W.Who(a.Me) == null && b.Roster.L.Count == 2, "still there after leaving");
});
T("people elsewhere are nobody's business", () =>
{
    var n = new Lan(New()); var a = n.Add("Ada"); var b = n.Add("Bob"); n.Run(1); var s = n.W.Ship_(Server(n, b).Frame)!; s.Pos = n.W.SiteNow["home/st2"].pos + new D3(0, 3000, 0); s.Vel = s.RefVel = n.W.SiteNow["home/st2"].vel; n.Run(2); Is(a.W.Ship_(s.Id) == null && a.W.Who(b.Me)!.Frame == "" && b.W.Ship_(s.Id) != null, "told about a ship across the system"); Is(a.W.Econ.St("home/st0").Stock.Count > 0, "station here");
});
T("over real sockets on this machine: find it, join it, play, and be told why when it closes", () =>
{
    var w = New(); var s = new NetServer(w, new() { Name = "Test server", Port = 0, Password = "x" }, Identity.New()); using var h = new UdpHost(s); var at = "127.0.0.1:" + h.Port; using var f = new Finder(); using var bad = new UdpJoin(at, Identity.New(), "Bob", "no"); using var j = new UdpJoin(at, Identity.New(), "Ada", "x"); f.Ask(at);
    void Go(double sec, Func<bool> until) { var sw = Stopwatch.StartNew(); while (sw.Elapsed.TotalSeconds < sec && !until()) { h.Poll(); s.Before(); w.Events.Clear(); w.Tick(); s.After(); j.Poll(); bad.Poll(); f.Poll(); j.R?.Tick(new MoveInput(0, 0, 1, 0, 0, 0, false, false, false, false, false), null); Thread.Sleep(8); } }
    Go(6, () => j.R is { Stage: Replica.Step.Playing, Poses: > 30 } && bad.Failed && f.Games.Count > 0); Is(j.R?.Stage == Replica.Step.Playing, "join: " + j.R?.Stage + j.Why); Is(bad.Why == "Wrong password", "why: " + bad.Why); Is(f.Games.Count == 1 && f.Games[at] is { Name: "Test server", Password: true, Max: 100 }, "found " + string.Join(", ", f.Games.Values)); s.Kick(s.Of(j.R!.Me)!, "Testing"); Go(3, () => j.Failed); Is(j.Why == "Testing", j.Why);
    using var none = new UdpJoin("127.0.0.1:1", Identity.New(), "Ada", ""); var sw = Stopwatch.StartNew(); while (!none.Failed && sw.Elapsed.TotalSeconds < 12) { none.Poll(); Thread.Sleep(10); } Is(none.Why == "No server answered at that address", none.Why);
});
T("hostile commands: no crash, nothing for free, nobody else's things", () =>
{
    var g = new Rng(12); var ints = new[] { -2000000000, int.MinValue, int.MaxValue, -1000, -5, -1, 0, 1, 2, 7, 99, 100000 }; int kinds = 0; var faults = new Dictionary<string, string>(); var src = Repo.Read("sim/World.cs") + Repo.Read("sim/Commands.cs"); var words = System.Text.RegularExpressions.Regex.Matches(src, "\"([a-z0-9_]{2,14})\"").Select(m => m.Groups[1].Value).Concat(Items.List.Select(i => i.Id)).Concat(Items.Recipes.Select(r => r.Id)).Distinct().ToArray();
    for (int world = 0; world < 6; world++)
    {
        var w = New((ulong)world + 3); Quiet(w); var a = w.Players[0]; var b = w.Join("Mallory"); w.Connect(b, true); b.God = true; a.God = true; w.Shared = true; string V(string l) { var x = l.Split(' '); return g.Int(0, 9) == 0 ? words[g.Int(0, words.Length - 1)] : x[g.Int(0, x.Length - 1)]; } string Good() => g.Int(0, 4) == 0 ? "nonsense" : Items.List[g.Int(0, Items.List.Length - 1)].Id; Cmd? last = null; int done = 0, given = 5000; w.Fault = (p, c, e) => faults.TryAdd($"{c}".Split('\n')[0][..Math.Min(90, $"{c}".Split('\n')[0].Length)], e.GetType().Name + " " + e.StackTrace!.Split('\n')[0].Trim()); var mine = w.Ships[0]; w.Muster(world % 2 == 0 ? "pirate" : "police", mine, 4000, w.SpaceLaw(mine).faction ?? "");   /* a hail open on somebody else's ship */ var hold = string.Join(",", mine.Cargo.OrderBy(x => x.Key)); int cash = a.Credits; b.Credits = 5000; double debt = b.Loan.Debt;
        string[] at = { "home/st0", "home/st1", b.Frame, "home/wk0" }; var econ = w.Econ.St("home/st0"); string W() => g.Int(0, 9) switch { 0 => "", 1 => "home/st0", 2 => "home/wk0", 3 => econ.Board.Count > 0 ? econ.Board[(int)g.Int(0, econ.Board.Count - 1)].Id : "", 4 => $"{g.Int(-3, 3)}:{words[g.Int(0, words.Length - 1)]}", 5 => "ship" + g.Int(0, 3), _ => words[g.Int(0, words.Length - 1)] }; int N() => ints[g.Int(0, ints.Length - 1)]; double worth = double.MaxValue;
        for (int i = 0; i < 12000; i++)
        {
            if (i % 400 == 0) { if (b.Credits < 5000) { given += 5000 - b.Credits; b.Credits = 5000; } w.ToClinic(b, at[i / 400 % 2]); b.Walking = true; b.AtTerminal = false; if (i % 1200 == 800) { b.Frame = w.Ships[1].Destroyed ? b.Frame : w.Ships[1].Id; b.Pos = new(0, 0.05, -3); b.AtTerminal = i % 2400 == 800; b.TermAt = b.Frame; } }
            last = g.Int(0, 9) switch { 0 => new CShip(V("assist super dock launch auto target stand tow"), N(), W()), 1 or 2 => new CItem(V("use suit boots stow take drop craft machine stopmachine track wake lamp putdown recall"), g.Int(0, 2) == 0 ? W() : Good(), N()), 3 or 4 => new CTrade(V("buy sell fuel repair upgrade module weapon shield accept deliver pay rescue newship heal recall"), g.Int(0, 2) == 0 ? W() : g.Int(0, 5) == 0 ? V("medbay fabricator refinery medfab Standard Advanced Military PLC") : Good(), N(), g.Int(0, 1) == 0), 5 => new CDebug(N(), V("pause step run reset break wire"), N()), 6 => new CSlot(V("pack hold loot0 ground sort"), N(), V("pack hold loot0 ground sort"), N(), N()), 7 => new CCrew(W(), g.Int(0, 1) == 0), 8 => new CSyn(V("found invite accept decline leave remove rank share say ping course start pay convoy cinvite cjoin cdecline cdrop cleave"), W(), W(), N()), _ => g.Int(0, 2) switch { 0 => new CGun(V("lock ahead turret"), W(), N()), 1 => new CHail(V("pay dump submit refuse"), W()), _ => new CCheat(W() + " " + N()) } }; w.Submit("p2", last); int c0 = b.Credits; if (i % 3 == 0) w.Tick(); if (b.Credits != c0) done++; Is(b.Credits >= 0, $"credits {b.Credits} after {last}"); Is(b.Bag.Values.All(n => n >= 0) && w.Ships.All(s => s.Cargo.Values.All(n => n >= 0)), "negative goods after " + last); Is(b.Credits + 1 <= given + (b.Loan.Debt > debt ? b.Loan.Debt - debt : 0) + 400000, "credits from nowhere after " + last);
        }
        Is(string.Join(",", mine.Cargo.OrderBy(x => x.Key)) == hold && a.Credits == cash && mine.Owner == "p1", "somebody else's things were touched"); Is(done > 20, "hardly anything got through: " + done); kinds += done; _ = World.Load(w.Save());
    }
    Console.WriteLine($"        {kinds} commands changed a balance"); Is(faults.Count == 0, "\n        " + string.Join("\n        ", faults.Take(12).Select(f => f.Key + "  ->  " + f.Value)));
});
T("a server's world starts empty and can be played alone later", () => { var w = World.Empty(5, true); for (int i = 0; i < 400; i++) w.Tick(); var v = World.Load(w.Save(), false); Is(v.Players.Count == 0, "somebody is there"); var p = v.Join("Ada", "k1"); v.Connect(p, true); Run(v, 2); var u = World.Load(v.Save(), true, "k1"); Is(u.People.Single().Key == "k1", "not the right person"); });
T("permadeath on a server: the dead start over as somebody new", () =>
{
    var n = new Lan(World.Empty(7, true)); var id = Identity.New(); var a = n.Add("Ada", 2, id: id); n.Run(2); var p = Server(n, a); n.W.Kill(p, "froze"); n.Run(1); Is(a.P.Dead, "told"); a.Send(new CRespawn()); n.Run(1); Is(p.Dead, "came back to life"); n.S.Disconnected(n.C[0].c); n.C[0].l.Dead = true; var b = n.Add("Ada", 2, id: id); n.Run(2); var q = Server(n, b); Is(q != p && !q.Dead && !b.P.Dead && n.W.Ships.Count(s => s.Owner == q.Id) == 1, "a new start"); Is(World.Load(n.W.Save(), false).Players.Count == 2, "save");
});
T("two aboard on bad lines: one flies hard, the other walks about and is never thrown", () =>
{
    int k = 0, q = 0; bool go = true; var n = new Lan(New()); var a = n.Add("Ada", 6, 3, 0.05, play: r => { q++; return (default, go ? new CFly(0.8, 0, 0, Math.Sin(q / 60.0) * 0.8, Math.Sin(q / 97.0) * 0.8, 0.3) : new CFly(0, 0, 0, 0, 0, 0)); }); var b = n.Add("Bob", 7, 3, 0.05, play: r => go ? Wander(r, ref k) : (default, null)); n.Run(3);
    var pa = Server(n, a); var pb = Server(n, b); var s = n.W.Ship_(pa.Frame)!; foreach (var f in s.Faults.ToList()) s.Repair(f); pa.Crew.Add(pb.Id); Aboard(pa, s, -8.8); pa.Seated = true; Aboard(pb, s, -3); n.Run(3); int c = b.Corrections, ca = a.Corrections; double jump = 0, worst = 0, slip = 0; int c0 = c; var last = b.P.Eye + b.Slip; var sizes = new List<double>();
    for (int i = 0; i < 1500; i++) { n.Run(1 / 60.0); Is(b.P.Frame == s.Id && pb.Frame == s.Id, $"tick {i}: {b.P.Frame} and {pb.Frame}"); var e = b.P.Eye + b.Slip; if (b.Corrections != c0) { c0 = b.Corrections; sizes.Add(b.Slip.Length); } slip = Math.Max(slip, b.Slip.Length); jump = Math.Max(jump, (e - last).Length); last = e; worst = Math.Max(worst, (b.P.Pos - pb.Pos).Length); Is(!pb.Dead && !s.Destroyed, "hurt"); }
    Console.WriteLine($"        walker: {b.Corrections - c} corrections, biggest step in one tick {jump:0.000} m, at most {worst:0.00} m ahead; pilot: {a.Corrections - ca}; offset after a correction: middle {sizes.Order().ElementAt(sizes.Count / 2) * 1000:0.0} mm, biggest {slip * 1000:0} mm; ship at {(s.Vel - s.RefVel).Length:0} m/s"); go = false; n.Run(3); Is((b.P.Pos - pb.Pos).Length < 0.05, $"ended {(b.P.Pos - pb.Pos).Length:0.00} m apart"); Is(jump < 0.5, "jumped " + jump); Is(slip < 0.3 && sizes.Order().ElementAt(sizes.Count / 2) < 0.005, "corrected too far"); /* the pilot's hand cannot be foreseen, so tiny corrections are normal */
});
T("computer memory is packed in a save, and the plain lists of older saves still load", () =>
{
    var w = New(); Run(w, 2); var m = w.Ships[0].Computers[0].Cpu.Mem; m[300] = 65535; m[^1] = 7; var j = w.Save(); Is(World.Load(j).Ships[0].Computers[0].Cpu.Mem.SequenceEqual(m), "packed"); var o = System.Text.Json.Nodes.JsonNode.Parse(j)!; var cpu = o["Ships"]![0]!["Computers"]![0]!["Cpu"]!; Is(cpu["Mem"]!.GetValueKind() == System.Text.Json.JsonValueKind.String, "not packed"); cpu["Mem"] = new System.Text.Json.Nodes.JsonArray(m.Select(x => (System.Text.Json.Nodes.JsonNode)System.Text.Json.Nodes.JsonValue.Create(x)).ToArray()); Is(World.Load(o.ToJsonString()).Ships[0].Computers[0].Cpu.Mem.SequenceEqual(m), "plain");
});
T("saving a full server", () =>
{
    var w = World.Empty(7, false); var r = new Rng(5); for (int i = 0; i < 100; i++) { var p = w.Join("P" + i, "key" + i); w.Connect(p, true); } Run(w, 3); w.Mined["x"] = 1; w.Save(); double best = 1e9; int size = 0; for (int i = 0; i < 4; i++) { var sw = Stopwatch.StartNew(); var j = w.Save(); best = Math.Min(best, sw.Elapsed.TotalMilliseconds); size = j.Length; } Console.WriteLine($"        {size / 1048576.0:0.0} MB in {best:0} ms, {size / 1024 / 100} KB each");
    using var d = System.Text.Json.JsonDocument.Parse(w.Save()); foreach (var e in d.RootElement.EnumerateObject().OrderByDescending(e => e.Value.GetRawText().Length).Take(3)) Console.WriteLine($"        {e.Name} {e.Value.GetRawText().Length / 1024} KB"); foreach (var e in d.RootElement.GetProperty("Ships")[0].EnumerateObject().OrderByDescending(e => e.Value.GetRawText().Length).Take(4)) Console.WriteLine($"          ship.{e.Name} {e.Value.GetRawText().Length} B");
});
T("a dedicated server restarts at any moment of a second player's trip: they come back alive and can fly on", () => { var o = Console.Out; Console.SetOut(TextWriter.Null); List<string> rb; try { rb = Career.Restarts(7, 40); } finally { Console.SetOut(o); } Is(rb.Count == 0, string.Join("; ", rb.Take(3))); });
T("two players work the stations for four hours: every trip docks, every save comes back the same, nothing runs off", () => { var o = Console.Out; Console.SetOut(TextWriter.Null); int r; try { r = Career.Run(1 / 6.0, 3, 2); } finally { Console.SetOut(o); } Is(r == 0, "the career bot found issues: run tests --career 0.17 3 2"); });
void Ground(string what, ulong seed) { var o = Console.Out; Console.SetOut(TextWriter.Null); List<string> gb; try { gb = Career.Trial(what, seed); } finally { Console.SetOut(o); } Is(gb.Count == 0, $"{string.Join("; ", gb.Take(3))} (run tests --ground {what} {seed})"); }
T("the career bot's rover: a way past a camp's hangar is planned round it, not into it", () => { foreach (ulong sd in new ulong[] { 7, 5 }) { int n = Career.PastCamp(sd); Is(n >= 0 && n <= 2, n < 0 ? $"seed {sd}: never got past" : $"seed {sd}: {n} bumps on the way"); } });
T("the career bot's rover: down beside the camp, out of the hold, driven to a claim and back over the ground, loaded, and paid", () => Ground("rover", 5));
T("the career bot's bike on a rough moon: out over crater country to a claim and back, never left in a dip it cannot climb out of", () => Ground("bike", 7));
T("the career bot's bike in a sealed city: out of the bay and the port's grounds, along the streets to a door, the parcel paid, back into the hold", () => Ground("citybike", 7));
T("the career bot's hauler: crates from the hold onto the bed by the lift, to a door across the city, each signed for, and the hauler back in", () => Ground("hauler", 3));
T("the docking autopilot from ground set down by a far place to the camp: over the hills, not through them", () => Ground("hop", 3));
T("a Pelican comes down to a port on a heavy world level on her belly thrusters, not nose first into the ground", () => Ground("land", 3));
T("a Pelican lifts from each city port of a heavy world (Umborin III, 17 m/s²) to its station by the docking autopilot: held up past the drive's floor, and the bubble keeps the world's pace, not the station's, while low over it", () => Ground("lift", 3));
T("a session of flying, docking, trading and salvage on bad lines: every client still agrees with the server", () => { var bad = Soak.Run(3, 8, false); Is(bad.Count == 0, string.Join("; ", bad.Take(5))); });
T("a dedicated server takes commands typed in chat, from admins only, and does not repeat them to others", () =>
{
    var n = new Lan(New()); var got = new List<string>(); n.S.Typed = (p, l) => got.Add(p.Name + " " + l); var a = n.Add("Ada"); var b = n.Add("Bob"); n.Run(1); Server(n, a).Admin = true; a.W.Events.Clear(); a.Send(new CSay("/kick Bob")); b.Send(new CSay("/stop")); b.Send(new CSay("hello")); n.Run(1); Is(got.SequenceEqual(new[] { "Ada kick Bob" }), string.Join("; ", got)); Is(a.W.Events.Count(e => e.Kind == "chat") == 1, "chat");
});
T("a crowd in one station", () =>
{
    var w = New(); var n = new Lan(w, new() { MaxPlayers = 101 }); var st = "home/st0"; for (int i = 0; i < 100; i++) { int k = i * 37; n.Add("P" + i, 3, 1, 0.02, play: r => Wander(r, ref k)); n.Run(1 / 60.0); } n.Run(2); Is(n.C.All(c => c.r.Stage == Replica.Step.Playing), "not everybody got in: " + string.Join("; ", n.C.Where(c => c.r.Stage != Replica.Step.Playing).Select(c => $"{c.r.Stage} {c.r.Error} {c.r.Me}")) + " / " + string.Join("; ", n.Log.Where(l => !l.Contains("joined")))); foreach (var c in n.C) { var p = Server(n, c.r); w.ToClinic(p, st); } n.Run(2); long before = n.C.Sum(c => c.c.BytesOut); Array.Clear(n.S.Sent); var srv = new Stopwatch();
    for (int t = 0; t < 600; t++) { foreach (var (r, l, c, _) in n.C) { l.Now++; foreach (var (d, rel) in l.Take(true)) n.S.Receive(c, d, rel); foreach (var _2 in l.Take(false)) { } } foreach (var (r, l, c, play) in n.C) { var (m, f) = play(r); r.Tick(m, f); } srv.Start(); n.S.Before(); w.Events.Clear(); w.Tick(); n.S.After(); srv.Stop(); } double kb = (n.C.Sum(c => c.c.BytesOut) - before) / 10.0 / 1024 / 100, ms = srv.Elapsed.TotalMilliseconds / 600; Console.WriteLine($"        {ms:0.0} ms a tick on the server, {kb:0} KB/s to each: " + string.Join(", ", Enumerable.Range(0, 16).Where(i => n.S.Sent[i] > 0).Select(i => $"{(Msg)i} {n.S.Sent[i] / 10.0 / 1024 / 100:0.0}"))); Is(ms < 14 * Slow.K, "too slow"); Is(kb < 150, "too much traffic");
});
T("a tick fits easily in a frame", () => { var w = New(); Quiet(w); Run(w, 2); var sw = Stopwatch.StartNew(); Run(w, 20); var us = sw.Elapsed.TotalMicroseconds / 1200; Console.WriteLine($"        {us:0} us per tick"); Is(us < 4000 * Slow.K, "slow"); });
CivTests.Run(T, Is);
Console.WriteLine("galaxy"); GalaxyTests.All(T, Is);
Console.WriteLine("galaxy at scale"); GalaxyScaleTests.All(T, Is);
Console.WriteLine("fuel stops"); RouteFuelTests.All(T, Is);
Console.WriteLine("routes across the galaxy"); RoutePlanTests.All(T, Is);
Console.WriteLine("exploration"); ChartsTests.All(T, Is);
Console.WriteLine("the black hole at the middle"); HoleTests.All(T, Is);
Console.WriteLine("falling into the black hole"); FallTests.All(T, Is);
Console.WriteLine("abroad"); AbroadTests.All(T, Is);
Console.WriteLine("syndicates"); SyndicateTests.All(T, Is);
Console.WriteLine("convoys"); ConvoyTests.All(T, Is);
Console.WriteLine("syndicate roles, treasury and bases"); SynTreasuryTests.All(T, Is);
Console.WriteLine("finds"); FindsTests.All(T, Is);
Console.WriteLine("sensors and trade planning"); SensorsTests.All(T, Is); Console.WriteLine("ship combat"); CombatTests.All(T, Is); Console.WriteLine("computer ships that fight"); HostileTests.All(T, Is); Console.WriteLine("insurance, ship loss and rescue"); CoverTests.All(T, Is); Console.WriteLine("players lying in wait and bounties"); BountyTests.All(T, Is);
Console.WriteLine("ship financing"); FinancingTests.All(T, Is);
Console.WriteLine("the fleet away: stored parts, ships sent for, insurance anywhere"); FleetTests.All(T, Is);
Console.WriteLine("emblems and chat"); CommsTests.All(T, Is);
Console.WriteLine("looks"); StyleTests.All(T, Is);
Console.WriteLine("engine room"); EngineerTests.All(T, Is);
Console.WriteLine("ground in every system"); GroundSysTests.All(T, Is); Notes30Tests.All(T, Is);
Console.WriteLine("rough moons"); RoughDriveTests.All(T, Is);
Console.WriteLine("gaps"); GapsTests.All(T, Is);
Console.WriteLine("generated systems"); SystemGenTests.All(T, Is);
Console.WriteLine("work done ahead"); AheadTests.All(T, Is);
Console.WriteLine("forgetting"); ForgetTests.All(T, Is);
Console.WriteLine("saves"); Career.SaveTests(T, Is);
Console.WriteLine("determinism"); DeterminismTests.All(T, Is);
Console.WriteLine($"\n{ok} passed, {bad} failed"); return bad;

class Check(string m) : Exception(m);
class TermBus(Terminal t) : IBus { public ushort In(int p, int r) => p == 0 ? t.In(r) : (ushort)0; public void Out(int p, int r, ushort v) { if (p == 0) t.Out(r, v); } }
