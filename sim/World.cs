using System.Text.Json; using System.Text.Json.Serialization;
using ColdBlack.Sim.Computer;
namespace ColdBlack.Sim;

public partial class SaveData
{
    public const int Current = 7; public int Version = Current;
    /// <summary>Which floor plans the save was made with. Older ones have their people and ships moved to the same place in the new plan.</summary>
    public const int Plan = 1; public int Layout;
    public ulong Seed; public double Now; public bool Permadeath, Debug; public Rng Rand; public List<Player> Players = new(); [System.Text.Json.Serialization.JsonConverter(typeof(ShipsAtOnce))] public List<Ship> Ships = new(); public List<WreckState> Wrecks = new(); public Economy Econ = new();
    public Dictionary<string, int> Mined = new(), Turns = new(); public List<Drop> Drops = new(); public List<Rig> Rigs = new(); public List<Rover> Rovers = new(); public Rules Rules = new(); public Dictionary<string, Discovery>? Discovered; public int NextDrop = 1, NextShip = 2, NextRig = 1, NextRaider = 1, NextRover = 1; /* null in saves from before anybody lived in wrecks */ public List<Raider>? Raiders; public double TutorialDone; public Dictionary<string, Bulletin> Prices = new(); public HashSet<string> Charted = new(); public List<Module>? Modules; public int NextModule = 1; /* the systems other than home that anybody has been to; null in saves from before there were any */ public List<SysSave>? Systems; /* the world's own clocks, so a loaded game does its minute's and hour's work when the saved one would have */ public long Scan, ForgetTick; public double NextRound, NextRenew, NextBase, NextNews;
}

/// <summary>The authoritative game state. Clients submit commands and read; nothing here knows about graphics.</summary>
public partial class World
{
    public const double Dt = 1 / 60.0;
    public ulong Seed; public double Now; public bool Permadeath, Debug;
    public List<Player> Players = new(); public List<Ship> Ships = new(); public List<WreckState> Wrecks = new(); public List<Drop> Drops = new(); public Dictionary<string, int> Mined = new();
    public Dictionary<string, StructureDef> Fields = new(); public Dictionary<string, (D3 pos, D3 vel)> SiteNow = new(), SiteNext = new();
    public List<GameEvent> Events = new(); Rng _r; int _nextDrop = 1, _nextShip = 2; readonly System.Collections.Concurrent.ConcurrentQueue<(string, Cmd)> _in = new();
    public static readonly string[] OreIds = { "ferrite", "cuprite", "rareearth" };

    World(ulong seed) { Seed = seed; Begin(seed); _r = new(Rng.Hash(seed, "runtime")); Clockwork(); }
    void Clockwork()
    {
        var old = SiteNow; SiteNow = new(); SiteNext = new(); foreach (var x in Systems.Values) if (x.Awake || x == _here) Clock(x); else foreach (var s in x.Sys.Sites) if (old.TryGetValue(s.Id, out var v)) { SiteNow[s.Id] = v; SiteNext[s.Id] = v; }   /* a sleeping system's sites stay where it fell asleep */
    }
    /// <summary>Set by a server: told about a command that went wrong, so one player's mistake cannot stop the game for the rest.</summary>
    public Action<Player, Cmd, Exception>? Fault; /* more than one person can be in this game */ public bool Shared;
    public void Submit(string player, Cmd c) { if (_in.Count < 4096) _in.Enqueue((player, c)); }
    void Event(string k, string who, double v, string t = "") { if (!Mirror && Events.Count < 4000) Events.Add(new(k, who, v, t)); }
    public void Tell(Player p, string t) => Event("msg", p.Id, 0, t);
    void Say(Ship s, string t) { if (Mirror) return; s.Note(Now, t); foreach (var p in People) if (p.Frame == s.Id || p.Frame == s.DockedAt || p.Id == s.Owner && s.Ferry == null) Event("msg", p.Id, 1, t); }   /* a ferry's pilot keeps her chatter to himself: sim/Ferry.cs tells her owner what matters */

    public static World Create(ulong seed, string playerName, bool permadeath, bool debug = false) { var w = Empty(seed, permadeath, debug); w.Join(playerName).Online = true; return w; }
    /// <summary>A world nobody has come to yet.</summary>
    public static World Empty(ulong seed, bool permadeath, bool debug = false)
    {
        var w = new World(seed) { Permadeath = permadeath, Debug = debug }; w.Econ = Economy.Create(w.Sys); foreach (var t in w.Econ.Traders) t.Eta = t.Leaves = -36000 + w.Econ.R.Int(0, 3600); /* the traders work through the ten hours before the game too, or every shelf they stock is bare on day one */ for (int i = 0; i < 600; i++) w.Econ.Tick(w.Sys, i * 60 - 36000); w.Econ.NextTick = 0; foreach (var t in w.Econ.Traders) t.Eta = Math.Max(0, t.Eta); w.Traffic(true);
        var home = w.Site(w.Sys.Ref("st0"))!; w._nextShip = 1;
        foreach (var s in w.Sys.Sites.Where(s => s.Def == "wreck")) { w.Wrecks.Add(w.NewWreck(s)); w.Occupy(s); }
        return w;
    }
    internal WreckState NewWreck(SiteDef s)
    {
        var r = new Rng(Rng.Hash(s.Seed, "loot")); var k = new WreckState { Id = s.Id }; var c = k.Computer; c.Name = "Vault control"; c.Device = "wreck"; c.Cpu = new(Tier.Basic); c.Wiring = new[] { "terminal", "", "", "vault" }; Ship.FlashStock(c, "latticeos.asm");
        Dictionary<string, int> L(params (string, int, int)[] e) { var d = new Dictionary<string, int>(); foreach (var (id, lo, hi) in e) { var n = (int)r.Int(lo, hi); if (n > 0) d[id] = n; } return d; }
        k.Loot["box0"] = L(("scrap", 2, 6), ("steel", 1, 4)); k.Loot["box1"] = L(("wire", 1, 4), ("polymer", 0, 4)); k.Loot["box2"] = L(("machine", 0, 2), ("parts", 1, 2)); k.Loot["box5"] = L(("ration", 1, 4), ("bandage", 1, 3), ("medkit", 0, 1), ("o2can", 1, 2));
        k.Loot["box3"] = L(("electronics", 4, 7), ("rareearth", 1, 3)); k.Loot["box4"] = new() { [StructureDef.WreckKind(s.Id) switch { 0 => "bp_fab", 1 => "bp_elec", _ => "bp_med" }] = 1, ["arms"] = (int)r.Int(2, 4) }; if (IsFind(s.Id)) Gleaned(k, s); return k;
    }

    // ================================================================== the server tick: fixed 60 Hz
    public void Tick()
    {
        Wake(); Forward(); Forget(); while (_in.TryDequeue(out var q)) { if (Who(q.Item1) is { Online: true } p) { Enter(SysOf(p)); if (Fault == null) Handle(p, q.Item2); else try { Handle(p, q.Item2); } catch (Exception e) { Fault(p, q.Item2, e); } } }
        Ahead();
        foreach (var s in Ships)
        {
            if (s.Destroyed || !Ticking(s.SysId)) continue; Enter(s.SysId); if (Parked(s)) { Hold(s, Dt); continue; } s.SysAcc += Dt; if (s.SysAcc >= 0.1) { s.SysAcc -= 0.1; s.Systems(0.1, Now, People.Any(p => p.Charging && RoomOf(p).ship == s)); }
            if (s.Ai == null) foreach (var c in s.Computers) RunCpu(c, s.D(c.Device).Powered, new ShipBus(this, s, c)); Fly(s, Dt);   /* a computer-flown fighting ship is flown from sim/Dogfight.cs, not by her own computer */
            if (s.Reactor < 100 && !s.Faults.Any(f => f.Target == "Reactor")) s.Reactor = 100;
        }
        Together();   /* convoys jump together, followers ride in formation; who is aboard which ship */
        // from here on everything is at the end of the tick: ships, bodies and sites agree on the time
        Onward(); Each(Guns);   /* guns fire and rounds fly once every ship has moved */
        foreach (var k in Wrecks) if (People.Any(p => p.Frame == k.Id)) RunCpu(k.Computer, true, new WreckBus(k, k.Computer));
        foreach (var p in People) { Enter(SysOf(p)); Interact(p, Dt); Arms(p, Dt); Move(p, Dt); ClearPlate(p); Live(p, Dt); if (!p.Pos.Finite) { p.Pos = new(0, 1, 2); p.Vel = D3.Zero; } }
        Enter(StarSystem.Home); Squatters(Dt); Each(() => Locks(Dt)); HabLocks(Dt); Each(BaseCpus); Each(JumpFills); Each(Scans); Finding(); Now += Dt; Slow(); Scan(); Warn(); Each(() => Traffic()); if (_scan % 60 == 0) { Harbour(); Boats(); } if (_scan % 6 == 0) Tidy(); Grounds(); Renew(); if (People.Any() && People.All(p => p.Asleep)) SkipNight(); Look();
    }
    void RunCpu(Computer_ c, bool power, IBus bus) { if (!power) { c.Running = false; return; } if (!c.Running) { c.Running = true; c.Cpu.Reset(); } c.Cpu.Bus = bus; c.Cpu.Clock = Now; c.Cpu.Run(Dt); }
    void Slow()
    {
        foreach (var x in Running.ToList()) { if (x.Id == StarSystem.Home) continue; _here = x; Hooks(); while (Econ.NextTick <= Now) { Econ.Tick(Sys, Econ.NextTick); Econ.NextTick += 60; News(); } }   /* every other system with somebody in it */
        Enter(StarSystem.Home); if (!Ticking(StarSystem.Home)) { if (_scan % 3600 == 0) { if (Drops.RemoveAll(d => d.Expires < Now) > 0) _nDrops = -1; Contracts(); } }   /* home asleep: only what is everybody's runs, once a minute */
        else { Hooks(); while (Econ.NextTick <= Now) { Econ.Tick(Sys, Econ.NextTick); Econ.NextTick += 60; News(); if (Drops.RemoveAll(d => d.Expires < Now) > 0) _nDrops = -1; Contracts(); } }
        if (_scan % 30 == 0) Inspect(); if (_scan % 60 == 0) Brief(); if (_scan % 60 == 29) Cover(); if (_scan % 60 == 17) { Civics(); Trespasses(); FactionWork(); Hunts(); Runs(); } if (_scan % 60 == 41) Ferries(); if (_scan % 60 == 53) Unlocks();
        foreach (var p in People)
        {
            var d = p.Loan; if (d.Debt <= 0) d.NextDue = Math.Max(d.NextDue, Now + Loan.Period);  // a debt taken on later starts with a full day to pay
            while (d.Debt > 0 && Now >= d.NextDue) { if (Frozen(p)) { d.NextDue += Loan.Period; continue; } /* held by the lender, or on a supervised run: the clock stops */ d.Missed++; d.Late++; p.Record.Missed++; d.Arrears += d.Payment; var fee = d.Payment * 0.1; d.Debt += fee; d.NextDue += Loan.Period; Tell(p, $"{d.Lender}: payment missed. {fee:0} cr penalty added. Status: {d.Standing}"); Repute(p, FactionAt(d.Station), Civ.MissedRep, $"a loan payment missed to {d.Lender}"); }
        }
    }
    void SkipNight(double hours = 8)
    {
        double skip = hours * 3600; foreach (var s in Ships)
        {
            if (s.Destroyed || s.Dock != DockState.Free || s.Landed || !Ticking(s.SysId)) continue; Enter(s.SysId); var n = Nearest(s.Pos, 40000); if (n != null) { var rel = s.Pos - SiteNow[n.Id].pos; s.Pos = SiteAt(n, Now + skip).pos + rel; s.Vel = s.RefVel = SiteAt(n, Now + skip).vel; _grav.Remove(s.Id); continue; }
            if (Parked(s)) { int at = Escort(s); s.Pos += Sys.Positions(Now + skip)[at] - BodyNow[at]; continue; }
            double t = Now; const double h = 4; var g = Sys.Gravity(s.Pos, Sys.Positions(t)); bool dead = false;
            for (int i = 0; i < (int)(skip / h) && !dead; i++) { s.Pos += s.Vel * h + g * (0.5 * h * h); t += h; var bp = Sys.Positions(t); var g1 = Sys.Gravity(s.Pos, bp); s.Vel += (g + g1) * (0.5 * h); g = g1; for (int b = 0; b < bp.Length; b++) if ((bp[b] - s.Pos).Length < Sys.Bodies[b].R) { Destroy(s, $"fell into {Sys.Bodies[b].Name} while the crew slept", true); dead = true; } }
            s.RefVel = s.Vel; _grav.Remove(s.Id);
        }
        Now += skip; Clockwork(); Slow(); foreach (var p in People) { if (!p.Asleep) continue; p.Asleep = false; p.Stamina = p.MaxStamina; Event("wake", p.Id, hours); }
        foreach (var s in Ships) if (s.Dock != DockState.Free && Ticking(s.SysId)) { Enter(s.SysId); Seat(s); } Each(() => Traffic(true));
    }
    string? CantSleep(Player p)
    {
        var (s, _) = RoomOf(p); if (s == null) return "Not here"; if (s.Super != Sc.Off) return "Not while in supercruise"; if (s.Dock is not (DockState.Free or DockState.Docked)) return "Not while docking"; if (s.Felt.Length > 0.5) return "Not while thrusting"; if ((s.AlarmBits & 3) != 0) return "An alarm is sounding"; if (s.Autopilot is 1 or 2) return "Not while the autopilot is flying"; return null;
    }

    // ================================================================== contracts and money
    void Contracts()
    {
        foreach (var p in People) foreach (var c in p.Jobs.ToList()) if (c.Expires < Now) Quit(p, c, "Contract expired");
            else if (!c.Warned && c.Expires - Now < (c.Limit > 0 ? 600 : 7200)) { c.Warned = true; Tell(p, $"{Left(c.Expires - Now)} left: {c.Title}"); }
    }
    public string? StationOf(Player p) => Site(p.Frame)?.Def == "station" ? p.Frame : Ship_(p.Frame) is { Dock: DockState.Docked } s ? s.DockedAt : null;
    public bool Refused(Player p) => p.Loan.Missed >= 2;
    void Arrive(Ship s, SiteDef st)
    {
        Say(s, $"Docked at {st.Name}. Air and shore power connected."); Event("docked", s.Id, 1); int jobs = (Who(s.Owner)?.Jobs ?? new()).Count(c => c.To == st.Id && c.Kind == "haul"); if (jobs > 0) Say(s, $"{(jobs == 1 ? "A delivery is" : $"{jobs} deliveries are")} due here. Hand over at the contracts desk"); foreach (var r in s.Rooms) if (r.Gas < 0.5) r.Gas += 0.5; Customs(s, st); Disembark(s, st);
        if (Clamped(s) && Who(s.Owner)!.Loan is var debt) Say(s, $"{debt.Lender} has locked the docking clamps. Settle the arrears at a credit office to leave.");
    }
    static void AddCargo(Ship s, string id, int n) { var v = s.Cargo.GetValueOrDefault(id) + n; if (v <= 0) s.Cargo.Remove(id); else s.Cargo[id] = v; }

    public const int FuelPrice = 9, RescueFee = 2500, NewShipFee = 12000;
    public int RepairCost(Ship s) => (int)((100 - s.Hull) * 14 + s.Faults.Sum(f => f.Kind == "device" ? 160 : 70) + s.DriveWear * 22 + s.Slots.Sum(x => x.Wear) * 8);   /* wear: a drive worn to its fault costs about what five spare parts would, a refinery's every load about one part */
    public static readonly (string tier, int price)[] ComputerPrices = { ("Standard", 7800), ("Advanced", 26000) };
    void Trade(Player p, CTrade t)
    {
        if (t.What == "quit") { if (p.Jobs.FirstOrDefault(x => x.Id == t.Id) is { } qc) Quit(p, qc, ""); return; }
        if (t.What is "finance" or "supervised" && StationOf(p) == null) { Tell(p, t.What == "finance" ? "Hulls are financed at a station's shipyard" : "The lender's credit office is in a station"); return; }
        var sid = StationOf(p); if (sid == null) return; var st = Econ.St(sid); var ship = ShipAt(p); int n = Math.Clamp(t.N, 1, 999);
        if (Refused(p) && t.What is not ("recall" or "handin" or "setout" or "takein" or "fly" or "pay" or "fine" or "heal" or "rescue" or "newship" or "deliver" or "quit" or "name" or "claim" or "bounties" or "sell" or "supervised" or "unsend")) { Tell(p, $"Service refused. {p.Loan.Lender} has flagged this account"); return; }
        bool Pay(int c) { if (p.Credits < c) { Tell(p, $"Not enough credits ({c} needed)"); return false; } p.Credits -= c; Event("cash", p.Id, 1); return true; }
        switch (t.What)
        {
            case "charts": SellCharts(p, sid, t.Id); break;
            case "buy":
                if (!Items.Has(t.Id) || !st.Stock.ContainsKey(t.Id)) return; if (st.Wants(t.Id, Players.SelectMany(x => x.Jobs))) { Tell(p, $"{Site(sid)!.Name} is short of {Items.Get(t.Id).Name.ToLower()} itself and is not selling any"); return; } n = Math.Min(n, (int)st.Stock[t.Id]); if (n < 1) { Tell(p, "Sold out"); return; }
                { if (!t.Hold && Items.Get(t.Id).Heavy) { Tell(p, "Too big for a pack. Buy it into your hold"); return; } var bulk = Items.Get(t.Id).Bulk; double room = t.Hold ? ship == null ? 0 : ship.HoldMax - ship.CargoBulk() : Player.BagMax - p.Bulk(); n = Math.Min(n, (int)(room / bulk + 1e-6)); if (n < 1) { Tell(p, t.Hold ? "No room in the hold" : "No room in your pack"); return; } }
                { n = st.Afford(t.Id, n, p.Credits); if (n < 1) { Tell(p, "Not enough credits"); return; } Pay((int)st.BuyCost(t.Id, n)); st.Stock[t.Id] -= n; if (p.Loan.Debt > 0 && p.Loan.Starter && !p.Loan.Shown.Contains("trade")) p.Loan.Bought[t.Id] = sid; if (t.Hold) AddCargo(ship!, t.Id, n); else p.Give(t.Id, n); Tell(p, $"Bought {n} {Items.Get(t.Id).Name.ToLower()}, {(t.Hold ? $"loaded into the hold of {ship!.Name}" : "in your pack")}"); }
                break;
            case "sell":
                {
                    if (!Items.Has(t.Id)) return; int have = Spare(p, ship, t.Id, t.Hold); if (have < 1 && SealedOf(p, t.Id) > 0) { Tell(p, "That cargo belongs to a client"); return; } n = Math.Min(n, have); int bid = st.Bid(t.Id); if (n < 1 || bid < 1) return;
                    if (t.Hold) AddCargo(ship!, t.Id, -n); else p.Give(t.Id, -n); int got = (int)st.SellValue(t.Id, n); st.Stock[t.Id] += n; Tell(p, $"Sold {n} {Items.Get(t.Id).Name.ToLower()} from {(t.Hold ? "the hold" : "your pack")}"); got = Garnish(p, got); /* a flagged account: the lender takes the arrears first */ if (got <= 0) { } else if (t.Hold) Earn(p, got, $"{n} {Items.Get(t.Id).Name.ToLower()} sold", ship); else { p.Credits += got; Event("cash", p.Id, 1); } if (p.Loan.Bought.TryGetValue(t.Id, out var from) && from != sid) { Showed(p, "trade"); p.Loan.Bought.Clear(); } break;
                }
            case "fuel": if (ship == null) return; { int u = (int)Math.Ceiling(ship.FuelMax - ship.Fuel), fp = FuelAt(p, sid); u = Math.Min(u, p.Credits / fp); if (u > 0 && Pay(u * fp)) { ship.Fuel = Math.Min(ship.FuelMax, ship.Fuel + u); Showed(p, "fuel"); } ship.Air = ship.AirMax; ship.Water = ship.WaterMax; } break;
            case "repair": if (ship == null) return; { var c = YardCost(p, ship, sid); if (c > 0 && Pay(c)) { ship.Hull = 100; foreach (var f in ship.Faults.ToList()) ship.Repair(f); foreach (var d in ship.Devs) { d.Health = 100; d.Cable = true; } ship.Reactor = 100; ship.Overhaul(); ship.Note(Now, $"Yard repairs at {Site(sid)!.Name}"); } } break;
            case "upgrade": if (ship == null) return; { var (tier, price) = ComputerPrices.FirstOrDefault(x => x.tier == t.Id); if (tier == null || Tier.Get(tier).Ips <= ship.Computers[0].Cpu.Tier.Ips || !Pay(price)) return; Spent(ship, price); var c = ship.Computers[0]; c.Cpu = new(Tier.Get(tier)); Ship.FlashStock(c, "latticeos.asm"); c.Running = false; Array.Resize(ref c.Wiring, c.Cpu.Tier.Ports); for (int i = 8; i < c.Wiring.Length; i++) c.Wiring[i] ??= ""; } break;
            case "weapon": case "shield": Fit(p, t, ship, Pay); break;
            case "insure": Insure(p, sid, t.Id, Pay); break; case "claim": Claim(p, t.Id, Pay); break;   /* sim/Cover.cs */
            case "bounty": PostBounty(p, sid, t.Id, t.N, Pay); break; case "bounties": Collect(p, sid); break;   /* sim/Bounties.cs */
            case "module": if (ship == null || t.N is < 0 or > 1) return; { var m = Items.Modules.FirstOrDefault(x => x.Id == t.Id); if (m == null || ship.Slots.Any(x => x.Module == m.Id)) return; var sl = ship.Slots[t.N]; var old = Items.Modules.FirstOrDefault(x => x.Id == sl.Module); if (Pay(m.Price - (old?.Price ?? 0) / 2)) { Spent(ship, m.Price - (old?.Price ?? 0) / 2); ship.Slots[t.N] = new() { Module = m.Id }; ship.Note(Now, $"{m.Name} fitted in slot {"AB"[t.N]}"); } } break;
            case "accept":
                {
                    var c = st.Board.FirstOrDefault(x => x.Id == t.Id); if (c == null) return; if (p.Jobs.Count >= 5) { Tell(p, "Five contracts is the limit"); return; } if (Closed(p, c) is { } shut) { Tell(p, shut); return; }
                    if (c.Kind is "haul" or "freight") { if (ship == null) { Tell(p, "Your ship has to be docked here to load cargo"); return; } if (ship.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty > ship.HoldMax) { Tell(p, "Not enough room in the hold"); return; } AddCargo(ship, c.Good, c.Qty); }
                    Took(p, st, c, ship, sid, "Accepted"); break;
                }
            case "deliver":
                {
                    var c = p.Jobs.FirstOrDefault(x => x.Id == t.Id); if (c == null || !HandsInAt(c, sid)) return; if (c.Expires > 0 && c.Expires < Now) { Quit(p, c, "Contract expired"); return; }   /* not a moment after it ran out, whatever the clock of the place it was taken in */
                    if (c.Kind == "courier") { Tell(p, $"The parcel goes to {AddressOf(c)}"); return; } if (c.Kind == "freight") { Tell(p, $"The crates go to {AddressOf(c)}"); return; }
                    if (c.Kind == "passage") { } else if (c.Kind == "explore") { if (!HandInSurvey(p, c)) return; } else
                    if (c.Kind == "pickup") { if (c.Got == 0 || !p.Has("parcel")) { Tell(p, $"The parcel is to be collected at {AddressOf(c)}"); return; } p.Give("parcel", -1); } else
                    if (c.Kind == "survey") { if (c.Qty > 0) { Tell(p, $"{c.Qty} more places to chart"); return; } }
                    else if (c.Kind is "patrol" or "clear") { if (c.Qty > 0) { Tell(p, FactionTodo(c)!); return; } }
                    else if (c.Kind == "stake") { if (c.Qty > 0) { Tell(p, $"The claim at {NameOf(c.Site)} is not staked yet"); return; } }
                    else if (c.Kind == "assay" && c.Got < c.Qty) { Tell(p, $"{c.Qty - c.Got} more {Items.Get(c.Good).Name.ToLower()} to dig at {NameOf(c.Site)}"); return; }
                    else if (c.Kind == "dispatch") { if (!p.Has("parcel")) { Tell(p, "You do not have the papers"); return; } p.Give("parcel", -1); }
                    else if (c.Kind == "salvage") { if (p.Has("recorder")) p.Give("recorder", -1); else if (ship?.Cargo.GetValueOrDefault("recorder") > 0) AddCargo(ship, "recorder", -1); else { Tell(p, "You do not have the recorder"); return; } }
                    else { int hold = ship?.Cargo.GetValueOrDefault(c.Good) ?? 0, bag = p.Bag.GetValueOrDefault(c.Good); if (hold + bag < c.Qty) { Tell(p, $"{c.Qty - hold - bag} more {Items.Get(c.Good).Name} needed"); return; } int a = Math.Min(hold, c.Qty); if (a > 0) AddCargo(ship!, c.Good, -a); if (c.Qty > a) p.Give(c.Good, a - c.Qty); st.Stock[c.Good] = st.Stock.GetValueOrDefault(c.Good) + c.Qty; st.Target.TryAdd(c.Good, 20); }
                    if (RunPaid(p, c)) break; p.Jobs.Remove(c); Untrack(p, c); Tell(p, $"Contract paid: {c.Pay} cr"); Earn(p, c.Pay, c.Title, null, c); Showed(p, "job"); Earned(p, c); break;
                }
            case "pay":
                {
                    int amt = (int)Math.Min(Math.Min(t.N, p.Credits), Math.Ceiling(p.Loan.Debt)); if (amt <= 0) return; p.Credits -= amt; Event("cash", p.Id, 1); Repay(p, amt);
                    if (p.Loan.Debt > 0) { Tell(p, $"{p.Loan.Lender}: received {amt:#,0} cr. Balance {p.Loan.Debt:#,0} cr"); if (p.Loan.Arrears <= 0) Showed(p, "pay"); } break;
                }
            case "heal": { int c = (int)(600 - p.Head - p.Torso - p.ArmL - p.ArmR - p.LegL - p.LegR) / 4; if (Pay(Math.Min(c, p.Credits))) { p.Head = p.Torso = p.ArmL = p.ArmR = p.LegL = p.LegR = 100; p.Warmth = 100; } break; }
            case "hire": Hire(p, sid, Pay); break;
            case "fine": PayFines(p, t.Id); break;
            case "handin": HandIn(p, sid); break;
            case "setout": if (BerthedHere(p, sid) is { } os && VehicleDef.IsVehicle(t.Id)) SetOut(p, os, t.Id); break;   /* the pilot's own rover, bike or hauler, out of the hold */
            case "takein": if (ParkedHere(p, sid) is { } pv) LoadRover(p, pv); break;
            case "recall": CallUp(p, sid, t.Id); break;
            case "buyship": BuyShip(p, sid, t.Id, Pay); break;
            case "finance": Finance(p, t.Id, Pay); break; case "supervised": StartRun(p); break;   /* sim/Financing.cs */
            case "store": StorePart(p, ship, t.Id); break; case "fitpart": FitPart(p, ship, t.Id, t.N); break; case "sellpart": SellPart(p, t.N); break;   /* sim/Parts.cs */
            case "send": SendHere(p, t.Id); break; case "unsend": CallOff(p, t.Id); break;   /* sim/Ferry.cs */
            case "fly": TakeOut(p, sid, t.Id); break;
            case "name": Rename(p, t.Id); break;
            case "rescue": { var s = Mine(p) is { Dock: DockState.Free } m ? m : Ships.FirstOrDefault(x => x.Owner == p.Id && !x.Destroyed && x.Dock == DockState.Free); if (s == null) return; p.Loan.Debt += RescueFee; Moor(s, sid); Tell(p, $"Ansel Freight towed your ship in. {RescueFee} cr added to your debt"); break; }
            case "newship": { if (Ships.Any(x => x.Owner == p.Id && !x.Destroyed)) return; Ships.RemoveAll(x => x.Owner == p.Id); p.Loan.Debt += NewShipFee; var s = Ship.New($"ship{_nextShip++}", "Kestrel"); s.Paid = NewShipFee; s.Owner = p.Id; s.Target = sid; p.Flies = s.Id; Ships.Add(s); Moor(s, sid); Tell(p, $"Replacement hull issued. {NewShipFee} cr added to your debt"); break; }
        }
    }

    void Respawn(Player p)
    {
        if (!p.Dead || Permadeath) return; var bay = Ships.FirstOrDefault(s => s.Owner == p.Id && !s.Destroyed && s.Slots.Any(x => x.Module == "medbay") && s.P(s.Def.Bridge) > 0.4 && s.Dock is DockState.Free or DockState.Docked);
        p.Dead = p.DiedSuited = false; p.Adrift = -1; p.Oxygen = p.Warmth = p.Stamina = p.Head = p.Torso = p.ArmL = p.ArmR = p.LegL = p.LegR = 100; p.Food = p.Water = 80; p.SuitO2 = p.SuitBattery = p.SuitHull = 100; p.Vel = D3.Zero; p.Up = D3.Up; p.Walking = true; p.Pitch = 0; p.Crouched = false;
        if (WakeHab(p, bay != null) is { } hab) { WakeIn(p, hab); return; }
        if (bay != null) { bool a = bay.Slots[0].Module == "medbay"; PutAboard(p, bay, bay.Def.Beds[a ? 0 : 1]); return; }
        var near = Sys.Sites.Where(s => s.Def == "station").MinBy(s => (SiteNow[s.Id].pos - (Ships.FirstOrDefault(x => x.Owner == p.Id)?.Pos ?? D3.Zero)).Length) ?? Site(RescueTo(p, D3.Zero))!; /* no station in this system (the Anchor): the last one used, else home */ p.Frame = near.Id; var at = DefOf(near); p.Pos = at.Clinic; p.Rot = Quat.Axis(D3.Up, at.ClinicYaw); Tell(p, $"Saint Clair clinic, {near.Name}. Clothes: complimentary.");
    }

    // ================================================================== commands
    public Computer_? Comp(Player p, int i) { if (TermModule(p) is { } bm) return CompOf(bm); if (Ship_(p.Frame) is { } s || (s = RoomOf(p).ship ?? Beside(p)) != null) return i >= 0 && i < s.Computers.Length ? s.Computers[i] : null; return null; }
    public Computer_? TermOf(Player p) => !p.AtTerminal ? null : TermModule(p) is { } bm ? CompOf(bm) : Wrecks.FirstOrDefault(w => w.Id == p.TermAt)?.Computer ?? Ship_(p.TermAt)?.Computers[p.TermIdx];
    void Handle(Player p, Cmd cmd)
    {
        if (cmd is CRespawn) { Respawn(p); return; } if (cmd is CCheat ch) { Cheat(p, ch.Line); return; } if (cmd is CTell dm) { Direct(p, dm.To, dm.Text); return; }   /* sim/Comms.cs */
        if (cmd is CInput ci) { var m = ci.In; static double F(double v, double l) => double.IsFinite(v) ? Math.Clamp(v, -l, l) : 0; p.In = m with { X = F(m.X, 1), Y = F(m.Y, 1), Z = F(m.Z, 1), Roll = F(m.Roll, 1), LookX = F(m.LookX, 1.5), LookY = F(m.LookY, 1.5) }; return; }
        if (p.Dead || p.Asleep) { if (cmd is CSay cs) Chat(p, cs.Text); else if (cmd is CStyle ds) StyleCmd(p, ds); else if (cmd is CItem { What: "wake" }) p.Asleep = false; return; } var ship = RoomOf(p).ship; if (cmd is CShip { What: "target" or "course" }) ship ??= ShipAt(p) ?? Mine(p);
        switch (cmd)
        {
            case CFly f when p.Seated && ship != null: Steer(ship, f); break;
            case CShip c when ship != null && (c.What == "stand" || May(p, ship.Owner)) && (p.Seated || c.What is "tow" or "target" or "course"):
                switch (c.What)
                {
                    case "stand": p.Seated = false; p.Vel = D3.Zero; PutAboard(p, ship, ship.Def.Stand); ship.Strafe = ship.Rates = D3.Zero; break;
                    case "jump": if (ship.Dock == DockState.Free) ToggleJump(ship); break; case "course": if (c.S.Split('|', 2) is var cw && (cw[0] == "" || Stars.Get(cw[0]) != null)) { ship.SetJump(cw[0] == ship.SysId ? "" : cw[0], cw.Length > 1 ? ViaOf(cw[1]) : null); if (ship.Autopilot == 5 && ship.JumpDest == "") ship.Autopilot = 0; } break; case "routeby": ship.JumpFewest = c.V != 0; break;
                    case "assist": ship.Assist = !ship.Assist; break; case "gear": ToggleGear(ship); break; case "super": ship.CpuControl = false; if (ship.Autopilot > 0) ship.Autopilot = 0; ToggleSuper(ship); break; case "dock": if (!Answer(p, ship)) RequestDock(ship); break; case "launch": Launch(ship); break;
                    case "auto": if (ship.Dock == DockState.Free) { if (ship.D("flight").Powered) SetAutopilot(ship, (int)c.V); else Say(ship, "Flight controls have no power"); } break; case "target": if (Targets().Any(t => t.id == c.S)) { ship.Target = c.S; ship.Cleared = false; if (ship.Autopilot == 2) ship.Autopilot = 0; } break;
                    case "tow": if (ship.Dock == DockState.Free && ship.Super == Sc.Off) { var st = Sys.Sites.Where(s => s.Def == "station").MinBy(s => (SiteNow[s.Id].pos - ship.Pos).Length)!; (Who(ship.Owner) ?? p).Loan.Debt += RescueFee; Moor(ship, st.Id); Say(ship, $"Ansel Freight tow: delivered to {st.Name}. {RescueFee} cr added to your debt"); } break;
                } break;
            case CItem c: ItemCmd(p, c, ship); Tidy(); break; case CCrew c: if (Who(c.Id) is { } mate && mate != p) { if (c.On) p.Crew.Add(c.Id); else p.Crew.Remove(c.Id); Tell(mate, $"{p.Name} {(c.On ? "lets you use their ship and machines" : "no longer lets you use their ship and machines")}"); } break; case CSay c: Chat(p, c.Text); break; case CSyn c: SynCmd(p, c); break; case CSensor c: SensorCmd(p, c); break; case CGun c: GunCmd(p, c); break; case CHail c: HailCmd(p, c); break; case CStyle c: StyleCmd(p, c); break;
            case CSlot c: SlotCmd(p, c); break;
            case CTrade t: Trade(p, t); Tidy(); break;   // the hold's grid follows what was bought or sold at once, so a save between ticks is whole
            case CKey k: if (TermOf(p) is { } tc && tc.Term.Keys.Count < 256) { tc.Term.Keys.Enqueue(k.Ch); tc.Cpu.Raise(2); } break;
            case CLeaveTerminal: if (p.AtTerminal) StandFromTerminal(p); p.AtTerminal = false; break;
            case CFlash f when p.AtTerminal && f.Source.Length <= MaxSource && Comp(p, f.Computer) is { } c: Install(p, c, Prepare(f, c.Cpu.Mem.Length, Bare(f, c))); break;
            case CLoad l when p.AtTerminal && Comp(p, l.Flash.Computer) is { } c: Install(p, c, l); break;
            case CDebug d when p.AtTerminal && Comp(p, d.Computer) is { } c:
                switch (d.What) { case "pause": c.Cpu.Paused = true; break; case "run": if (c.Cpu.Paused) { c.Cpu.Paused = false; c.Cpu.Step(); } break; case "step": c.Cpu.Paused = true; c.Cpu.Step(); break; case "reset": c.Cpu.Reset(); c.Term.Put(12); break; case "break": if (!c.Cpu.Breaks.Remove(d.V) && c.Cpu.Breaks.Count < 16) c.Cpu.Breaks.Add(d.V); break;
                    case "wire": { int port = d.V >> 8, dev = d.V & 255; if (port >= 0 && port < c.Wiring.Length && port < c.Cpu.Tier.Ports) c.Wiring[port] = dev < ShipBus.Devices.Length ? ShipBus.Devices[dev] : ""; break; } } break;
        }
    }
    /// <summary>Builds a program. It touches nothing in the world, so a server can do it on another thread.</summary>
    public static CLoad Prepare(CFlash f, int words, bool bare)
    {
        if (f.Lang == "stock") return new(f, null, "");
        try { var asm = f.Lang == "lc" ? Compiler.ToAsm(f.Source, bare) : f.Source; var img = Assembler.Build(asm, words); return img.Words.Length == 0 ? new(f, null, "line 0: nothing to load") : new(f, img, ""); } catch (BuildError e) { return new(f, null, e.Message); }
    }
    /// <summary>Whether a program for this computer is a whole image of its own (a ship's door PLC, a base computer) rather than a program for the stock OS to run.</summary>
    public static bool Bare(CFlash f, Computer_ c) => f.Computer != 0 || c.Device == "base";
    void Install(Player p, Computer_ c, CLoad l)
    {
        var f = l.Flash; if (f.Lang == "stock") { Ship.FlashStock(c, c.Device == "base" ? "basecore.lc" : f.Computer == 0 ? "latticeos.asm" : "interlock.lc"); c.Source = ""; c.Lang = "asm"; c.Term.Put(12); Event("build", p.Id, 1, "Stock firmware restored"); return; }
        if (l.Image is not { } img) { Event("build", p.Id, 0, l.Error); return; } if (img.Origin + img.Words.Length > c.Cpu.Mem.Length) { Event("build", p.Id, 0, "This program is too large for the computer"); return; } c.Source = f.Source; c.Lang = f.Lang; c.Cpu.Breaks.Clear();
        if (img.Origin == 0) { Array.Clear(c.Cpu.Mem); c.Cpu.RomTop = 0; c.Cpu.Load(img.Words); c.Cpu.Reset(); Event("build", p.Id, 1, $"Flashed {img.Words.Length} words over the whole machine"); }
        else { c.Cpu.Write(Compiler.OsHook, 0); Array.Clear(c.Cpu.Mem, Compiler.OsProgramOrigin, Math.Min(0x2000, c.Cpu.Mem.Length - Compiler.OsProgramOrigin - 256)); c.Cpu.Load(img.Words, img.Origin); Event("build", p.Id, 1, $"Loaded {img.Words.Length} words at 0x{img.Origin:X4}. Type run at the prompt"); }
    }
    /// <summary>The pilot's stick and throttle. A firm push takes over from the autopilot.</summary>
    public void Steer(Ship ship, CFly f)
    {
        if (ship.Autopilot > 0 && (Math.Abs(f.Pitch) + Math.Abs(f.Yaw) + Math.Abs(f.Roll) + Math.Abs(f.StrafeX) + Math.Abs(f.StrafeY) > 0.35)) { ship.Autopilot = 0; ship.Throttle = 0; Say(ship, "Autopilot disengaged"); }
        if (ship.Autopilot == 0 && !ship.CpuControl) { static double K(double v) => double.IsFinite(v) ? Math.Clamp(v, -1, 1) : 0; ship.Throttle = K(f.Throttle); ship.Strafe = new(K(f.StrafeX), K(f.StrafeY), 0); ship.Rates = new(K(f.Pitch), K(f.Yaw), K(f.Roll)); }
    }
    void ItemCmd(Player p, CItem c, Ship? ship)
    {
        switch (c.What)
        {
            case "track": if (!Items.Has(c.Id)) break; if (!p.Tracked.Remove(c.Id)) { p.Tracked.Add(c.Id); if (p.Tracked.Count > 6) p.Tracked.RemoveAt(0); } break;
            case "use": UseItem(p, c.Id); break; case "suit": ToggleSuit(p); break; case "lamp": p.Lamp = c.N > 0; break; case "reload": Reload(p); break;
            case "boots": if (p.SuitOn) { p.Boots = !p.Boots; Event("boots", p.Id, p.Boots ? 1 : 0); } else Tell(p, "Magnetic boots are part of the suit"); break;
            case "putdown": PutDown(p); break;
            case "leave": GiveLeave(p, c.Id, c.N > 0); break;
            case "stow": case "take":
                {
                    if (ship == null || !May(p, ship.Owner) || RoomOf(p).room != ship.Def.HoldRoom || !Items.Has(c.Id)) return; bool stow = c.What == "stow"; if (!stow && Items.Get(c.Id).Heavy) { Unstow(p, ship.Cargo, c.Id); return; } int n = Math.Min(Math.Max(1, c.N), stow ? p.Bag.GetValueOrDefault(c.Id) : ship.Cargo.GetValueOrDefault(c.Id)); var b = Items.Get(c.Id).Bulk; n = Math.Min(n, (int)((stow ? ship.HoldMax - ship.CargoBulk() : Player.BagMax - p.Bulk()) / b + 1e-6)); if (n < 1) { Tell(p, "No room"); return; }
                    p.Give(c.Id, stow ? -n : n); AddCargo(ship, c.Id, stow ? n : -n); break;
                }
            case "drop": { int n = Math.Min(Math.Max(1, c.N), p.Bag.GetValueOrDefault(c.Id)); if (n < 1) return; p.Give(c.Id, -n); Lay(new() { Id = _nextDrop++, Frame = p.Frame, Pos = p.Walking ? p.Pos + p.Up * 0.2 + p.Rot * D3.Forward * 0.5 : p.Pos, Items = new() { [c.Id] = n }, Expires = Now + 86400 }); break; }
            case "tune": case "boost": case "prio": case "auto": case "mstop": case "mqueue": EngCmd(p, c, ship); break;
            case "craft": { var r = Items.Recipes.FirstOrDefault(x => x.Id == c.Id && x.Machine == "hand"); if (r == null || r.In.Any(i => !p.Has(i.id, i.n))) return; foreach (var (id, n) in r.In) p.Give(id, -n); p.Give(r.Out, r.Count); Event("craft", p.Id, 1); Showed(p, "make"); break; }
            case "machine":
                {   // Id = slot:recipe
                    if (ship != null && !May(p, ship.Owner)) return;
                    var a = c.Id.Split(':'); if (ship == null || a.Length != 2 || !int.TryParse(a[0], out var si) || si is < 0 or > 1) return; var s = ship.Slots[si]; var r = Items.Recipes.FirstOrDefault(x => x.Id == a[1] && x.Machine == s.Module); if (r == null || s.Recipe != "") return;
                    if (!r.Known && !p.Learned.Contains(r.Id)) { Tell(p, "You do not know this recipe. Find or buy the blueprint"); return; }
                    if (!ship.TakeInputs(r)) { Tell(p, "The hold is short of materials"); return; } s.Recipe = r.Id; s.Progress = 0; s.Repeat = Math.Clamp(c.N, 1, 50); Showed(p, "make"); break;
                }
        }
    }

    // ================================================================== saving: the seed, the clock, and what changed
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
    public string Save() => JsonSerializer.Serialize(new SaveData { Layout = SaveData.Plan, Seed = Seed, Now = Now, Permadeath = Permadeath, Debug = Debug, Rand = _r, Players = Players, Ships = Ships, Wrecks = Kept(), Econ = Systems[StarSystem.Home].Econ, Mined = Mined, Turns = Turns, Rigs = Rigs, Rovers = Rovers, NextRover = _nextRover, Modules = Modules, NextModule = NextModule, Rules = Rules, Drops = Drops, Prices = Prices, Charted = Charted, Discovered = Discovered, NextDrop = _nextDrop, NextShip = _nextShip, NextRig = _nextRig, Raiders = Raiders, NextRaider = _nextRaider, Systems = SaveSystems(), Scan = _scan, ForgetTick = _forgetTick, NextRound = _nextRound, NextRenew = _nextRenew, NextBase = _nextBase, NextNews = _nextNews, Syndicates = Syndicates, Convoys = Convoys, Finds = Finds, FindRolled = FindRolled, FindLook = FindLook, NextFind = _nextFind, Shots = Shots, NextShot = _nextShot, Wings = Wings, NextWing = _nextWing, Piracy = Piracy, TrapRolled = TrapRolled, Let = Let, Bounties = Bounties, NextBounty = _nextBounty, Spots = Spots, Hunted = Hunted }, Json);
    /// <summary>With a host, the first player is in the game straight away, as in a game for one. Without, everybody is offline until they join.</summary>
    /// <summary>key says who in the save is sitting here, if it is not the first player.</summary>
    public static World Load(string json, bool host = true, string key = "")
    {
        var d = SaveUpgrade.Read(json);
        var w = new World(d.Seed) { Now = d.Now, Permadeath = d.Permadeath, Debug = d.Debug, Players = d.Players, Ships = d.Ships, Wrecks = d.Wrecks, Econ = d.Econ, Mined = d.Mined, Turns = d.Turns ?? new(), Rigs = d.Rigs ?? new(), Rovers = d.Rovers ?? new(), _nextRover = d.NextRover, Modules = d.Modules ?? new(), NextModule = Math.Max(1, d.NextModule), Rules = d.Rules ?? new(), _nextRig = d.NextRig, Drops = d.Drops, Prices = d.Prices ?? new(), Charted = d.Charted ?? new(), Discovered = d.Discovered ?? new(), _nextDrop = d.NextDrop, _nextShip = d.NextShip, _r = d.Rand, Raiders = d.Raiders ?? new(), _nextRaider = Math.Max(1, d.NextRaider), _scan = (int)d.Scan, _forgetTick = d.ForgetTick, _nextRound = d.NextRound, _nextRenew = d.NextRenew, _nextBase = d.NextBase, _nextNews = d.NextNews, Finds = d.Finds ?? new(), FindRolled = d.FindRolled ?? new(), FindLook = d.FindLook ?? new(), _nextFind = Math.Max(1, d.NextFind), Shots = d.Shots ?? new(), _nextShot = Math.Max(1, d.NextShot) }; w.Unpack(d.Systems); w.Remade(); if (d.Raiders == null) foreach (var s in w.Sys.Sites.Where(s => s.Def == "wreck")) w.Occupy(s); w.Replace(); w.Refill(); w.Clockwork(); foreach (var k in w.Wrecks) k.Cut ??= new(); foreach (var p in w.Players) { p.AtTerminal = false; p.Asleep = false; p.Jobs ??= new(); p.Crew ??= new(); }
        w.Syndicates = d.Syndicates ?? new(); w.Convoys = d.Convoys ?? new(); w.Wings = d.Wings ?? new(); w._nextWing = Math.Max(1, d.NextWing); w.Piracy = d.Piracy ?? new(); w.TrapRolled = d.TrapRolled ?? new(); w.Let = d.Let ?? new(); w.Bounties = d.Bounties ?? new(); w._nextBounty = Math.Max(1, d.NextBounty); w.Spots = d.Spots ?? new(); w.Hunted = d.Hunted ?? new();
        foreach (var s in w.Ships) s.Refit();   /* devices, priorities and hardpoints added since the save was made */
        foreach (var s in w.Ships.Where(s => !s.Destroyed && w.Players.Any(p => p.Id == s.Owner))) { if (!s.DrillTaken) AddCargo(s, "drill", 1); if (!s.PatchTaken) AddCargo(s, "patch", 1); s.DrillTaken = s.PatchTaken = true; }   /* saves from when the suit locker also held a drill and a hull patch: they go to the hold */
        foreach (var s in w.Ships) foreach (var f in s.Faults) f.Pos = s.Def.Repairable(f.Room, f.Pos, f.Kind == "breach");  // saves from before damage was kept in reach
        foreach (var p in w.Players) Styles.Mend(p.Style); if (d.Layout < SaveData.Plan) { w.Rebuilt(d.Layout); w.Traffic(true); } foreach (var s in w.Ships) { w.Enter(s.SysId); if (s.Dock is not (DockState.Free or DockState.Stored)) s.Pos = w.Held(s); s.GearT = s.Gear || s.Landed ? 1 : 0; } foreach (var p in w.Players) { w.Enter(w.SysOf(p)); w.Unstick(p); } w.Enter(StarSystem.Home);
        foreach (var s in w.Sys.Sites) if (s.Def == "station" && w.Econ.Stations.All(x => x.Id != s.Id)) w.Econ.Open(s, w.Sys.CityOf(s.Id)?.Trade ?? 1); else if (s.Def == "station") w.Econ.Shelve(w.Econ.St(s.Id), s.Type, w.Sys.CityOf(s.Id)?.Trade ?? 1); w.Tidy(); if (w.Prices.Count == 0) w.News();
        foreach (var p in w.Players) if (p.Left >= 0) p.Online = false; foreach (var p in w.Players.ToList()) w.Connect(p, host && p == ((key == "" ? null : w.Players.FirstOrDefault(q => q.Key == key)) ?? w.Players[0])); return w;
    }

    /// <summary>The current step of the opening, read from state, so nothing can be done in the wrong order.</summary>
    public string Objective(Player p)
    {
        var s = Mine(p); if (s == null) return p.Policies.FirstOrDefault(x => x.Lost >= 0 && !x.Void) is { } cl ? $"Your ship is gone. She was insured: at any credit office, {cl.Excess:#,0} cr has her rebuilt at {Site(cl.Station)?.Name ?? "the station of the policy"}." : "Your ship is gone. A shipyard will issue a replacement against your debt."; var d = p.Loan;
        if (!s.D("grav").Powered && s.Dock != DockState.Docked && s.Faults.Count < 4) return s.Breakers[2].Load > 10 || s.D("heater").Circuit == 2 ? "Gravity is out. In Engineering, the HAB breaker is carrying the heater as well. Unplug HEATER, plug it into LIFE or SPARE, then reset breaker 3." : "Reset breaker 3 HAB in Engineering.";
        if (s.Faults.FirstOrDefault(f => f.Kind == "breach") is { } b)
        {
            string rn = "The " + s.Def.Rooms[b.Room].Name.ToLower(); bool there = RoomOf(p) is var (rs, ri) && rs == s && ri == b.Room; if (s.P(b.Room) >= 0.6) return $"{rn} is leaking. Find the hiss, take a hull patch in hand and hold {{key:fire}} on the hole.";
            if (!p.SuitOn && !there) return p.Has("suit") ? $"{rn} is holed and has no air. Put your suit on with {{key:suit}} before you go in." : $"{rn} is holed and has no air. Take the suit from the locker in the airlock and put it on with {{key:suit}} before you go in.";
            return there ? "Take a hull patch in hand, find the hole and hold {key:fire} on it." : $"Hold {{key:use}} to force {rn.ToLower()} door. The air on this side goes through with you, and the door shuts itself behind you. Patch the hole inside.";
        }
        if (d.Debt > 0 && d.Starter && !d.Shown.Contains("hull") && !HoldAired(s)) return $"The hold is patched, but its air is still shut off. In Life support, find the red wheel marked {s.Def.Rooms[s.Def.HoldRoom].Name.ToUpper()} and hold {{key:use}} to open it. {d.Lender} takes {Allowance:#,0} cr off your debt once the hold has air.";
        if (s.Dock != DockState.Docked && d.Debt > 0 && d.Starter && !d.Shown.Contains("dock")) return $"Sit in the pilot seat and dock at {Site(d.Station)!.Name}. {{key:map}} opens the map; {{key:dockauto}} flies you in and docks.";
        if (Job(p) is { } job && (p.Credits < d.Payment || d.NextDue - Now > 4 * 3600)) return job;
        if (d.Debt <= 0) return ""; var t = Lesson(p); if (d.Arrears > 0) return $"You are behind. Pay {d.Lender} {Math.Ceiling(d.Arrears):#,0} cr at a credit office.";
        if (d.Debt <= p.Credits) return $"You can pay off the {Math.Ceiling(d.Debt):#,0} cr you still owe. Any credit office will do it.";
        if (d.NextDue - Now < 4 * 3600) return $"Pay {d.Lender} {d.Payment:#,0} cr at a credit office, due in {Left(d.NextDue - Now)}.";
        return t == null ? "" : $"{t.Name}. {t.How}";
    }
}

/// <summary>Writes the ships on every core at once. They are most of a save, and the world stands still meanwhile.</summary>
sealed class ShipsAtOnce : System.Text.Json.Serialization.JsonConverter<List<Ship>>
{
    public override List<Ship> Read(ref System.Text.Json.Utf8JsonReader r, Type t, System.Text.Json.JsonSerializerOptions o) => System.Text.Json.JsonSerializer.Deserialize<List<Ship>>(ref r, o)!;
    public override void Write(System.Text.Json.Utf8JsonWriter w, List<Ship> v, System.Text.Json.JsonSerializerOptions o) { var parts = new byte[v.Count][]; Parallel.For(0, v.Count, i => parts[i] = System.Text.Json.JsonSerializer.SerializeToUtf8Bytes(v[i], o)); w.WriteStartArray(); foreach (var p in parts) w.WriteRawValue(p, true); w.WriteEndArray(); }
}
