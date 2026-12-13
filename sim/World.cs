using System.Text.Json; using System.Text.Json.Serialization;
using ColdBlack.Sim.Computer;
namespace ColdBlack.Sim;

public class SaveData
{
    public const int Current = 2; public int Version = Current;
    /// <summary>Which floor plans the save was made with. Older ones have their people and ships moved to the same place in the new plan.</summary>
    public const int Plan = 1; public int Layout;
    public ulong Seed; public double Now; public bool Permadeath, Debug; public Rng Rand; public List<Player> Players = new(); public List<Ship> Ships = new(); public List<WreckState> Wrecks = new(); public Economy Econ = new(); public Loan Debt = new();
    public Dictionary<string, int> Mined = new(), Turns = new(); public List<Drop> Drops = new(); public List<Rig> Rigs = new(); public Rules Rules = new(); public List<Contract> Active = new(); public int NextDrop = 1, NextShip = 2, NextRig = 1; public double TutorialDone; public Dictionary<string, Bulletin> Prices = new(); public HashSet<string> Charted = new();
}

/// <summary>The authoritative game state. Clients submit commands and read; nothing here knows about graphics.</summary>
public partial class World
{
    public const double Dt = 1 / 60.0;
    public ulong Seed; public double Now; public bool Permadeath, Debug; public StarSystem Sys; public Economy Econ = new(); public Loan Debt = new();
    public List<Player> Players = new(); public List<Ship> Ships = new(); public List<WreckState> Wrecks = new(); public List<Drop> Drops = new(); public List<Contract> Active = new(); public Dictionary<string, int> Mined = new();
    public Dictionary<string, StructureDef> Fields = new(); public D3[] BodyNow = null!, BodyNext = null!; public Dictionary<string, (D3 pos, D3 vel)> SiteNow = new(), SiteNext = new();
    public List<GameEvent> Events = new(); Rng _r; int _nextDrop = 1, _nextShip = 2; readonly System.Collections.Concurrent.ConcurrentQueue<(string, Cmd)> _in = new();
    static readonly string[] OreIds = { "ferrite", "cuprite", "rareearth" };

    World(ulong seed) { Seed = seed; Sys = StarSystem.Generate(seed); _r = new(Rng.Hash(seed, "runtime")); Clockwork(); }
    void Clockwork()
    {
        BodyNow = Sys.Positions(Now); BodyNext = Sys.Positions(Now + Dt); SiteNow = new(); SiteNext = new();
        foreach (var s in Sys.Sites) { SiteNow[s.Id] = (Sys.SitePos(s, Now), Sys.SiteVel(s, Now)); SiteNext[s.Id] = (Sys.SitePos(s, Now + Dt), Sys.SiteVel(s, Now + Dt)); }
    }
    public void Submit(string player, Cmd c) { if (_in.Count < 4096) _in.Enqueue((player, c)); }
    void Event(string k, string who, double v, string t = "") { if (Events.Count < 200) Events.Add(new(k, who, v, t)); }
    public void Tell(Player p, string t) => Event("msg", p.Id, 0, t);
    void Say(Ship s, string t) { s.Note(Now, t); foreach (var p in Players) if (p.Frame == s.Id || p.Frame == s.DockedAt || p.Id == s.Owner) Event("msg", p.Id, 1, t); }

    public static World Create(ulong seed, string playerName, bool permadeath, bool debug = false)
    {
        var w = new World(seed) { Permadeath = permadeath, Debug = debug }; w.Econ = Economy.Create(w.Sys); for (int i = 0; i < 600; i++) w.Econ.Tick(w.Sys, i * 60 - 36000); w.Econ.NextTick = 0; foreach (var t in w.Econ.Traders) t.Eta = Math.Max(0, t.Eta); w.Traffic(true);
        var home = w.Site(w.Sys.Ref("st0"))!; w.Debt.Lender = home.Companies[0]; w.Debt.Station = home.Id; if (debug) w.Debt.Debt = 0;
        foreach (var s in w.Sys.Sites.Where(s => s.Def == "wreck")) w.Wrecks.Add(w.NewWreck(s));
        var ship = Ship.New("ship1", "Kestrel"); ship.Owner = "p1"; w.Ships.Add(ship); var (pos, vel) = w.SiteNow[home.Id]; ship.Pos = pos + new D3(900, 1700, 3600); ship.Vel = ship.RefVel = vel; ship.Rot = Quat.Look(pos - ship.Pos, D3.Up) * Quat.Axis(D3.Up, 0.5); ship.Target = home.Id;
        // the state the last owner left it in: every fault here has a reason
        ship.D("heater").Circuit = 2; ship.Breakers[2].Closed = false; ship.Rooms[7].Valve = 0; ship.Rooms[7].Gas *= 0.8; foreach (var r in ship.Rooms) r.Temp = 16;
        ship.Note(0, "Breaker 3 HAB tripped: 12.5 kW on a 10 kW breaker"); ship.Note(0, "HEATER was moved to the HAB circuit by the previous owner");
        ship.AddFault("breach", "", 7, new(2.4, 1.2, 10.4), 0.07, "old patch failed (previous owner)", 0);
        foreach (var (id, n) in new[] { ("patch", 2), ("cable", 1), ("parts", 1), ("ration", 4), ("water", 6), ("scrap", 2) }) ship.Cargo[id] = n;
        var p = new Player { Id = "p1", Name = playerName, Frame = ship.Id, Pos = new(-0.9, 1, -4.9), Rot = Quat.Axis(D3.Up, -Math.PI / 2) }; p.Give("patch"); p.Give("bandage", 2); p.Give("ration", 2); p.Give("water", 2); w.Players.Add(p); w.Charted.Add(home.Id); w.Tidy(); w.News();
        return w;
    }
    WreckState NewWreck(SiteDef s)
    {
        var r = new Rng(Rng.Hash(s.Seed, "loot")); var k = new WreckState { Id = s.Id }; var c = k.Computer; c.Name = "Vault control"; c.Device = "wreck"; c.Cpu = new(Tier.Basic); c.Wiring = new[] { "terminal", "", "", "vault" }; Ship.FlashStock(c, "latticeos.asm");
        Dictionary<string, int> L(params (string, int, int)[] e) { var d = new Dictionary<string, int>(); foreach (var (id, lo, hi) in e) { var n = (int)r.Int(lo, hi); if (n > 0) d[id] = n; } return d; }
        k.Loot["box0"] = L(("scrap", 2, 6), ("steel", 1, 4)); k.Loot["box1"] = L(("wire", 1, 4), ("polymer", 0, 4)); k.Loot["box2"] = L(("machine", 0, 2), ("parts", 1, 2)); k.Loot["box5"] = L(("ration", 1, 4), ("bandage", 1, 3), ("medkit", 0, 1), ("o2can", 1, 2));
        k.Loot["box3"] = L(("electronics", 4, 7), ("rareearth", 1, 3)); k.Loot["box4"] = new() { [StructureDef.WreckKind(s.Id) switch { 0 => "bp_fab", 1 => "bp_elec", _ => "bp_med" }] = 1, ["arms"] = (int)r.Int(2, 4) }; return k;
    }

    // ================================================================== the server tick: fixed 60 Hz
    public void Tick()
    {
        while (_in.TryDequeue(out var q)) { var p = Players.FirstOrDefault(x => x.Id == q.Item1); if (p != null) Handle(p, q.Item2); }
        BodyNext = Sys.Positions(Now + Dt); SiteNext = new(Sys.Sites.Count); foreach (var s in Sys.Sites) SiteNext[s.Id] = (Sys.SitePos(s, Now + Dt), Sys.SiteVel(s, Now + Dt));
        foreach (var s in Ships)
        {
            if (s.Destroyed) continue; s.SysAcc += Dt; if (s.SysAcc >= 0.1) { s.SysAcc -= 0.1; s.Systems(0.1, Now, Players.Any(p => p.Charging && RoomOf(p).ship == s)); }
            foreach (var c in s.Computers) RunCpu(c, s.D(c.Device).Powered, new ShipBus(this, s, c)); Fly(s, Dt);
            if (s.Reactor < 100 && !s.Faults.Any(f => f.Target == "Reactor")) s.Reactor = 100;
        }
        // from here on everything is at the end of the tick: ships, bodies and sites agree on the time
        BodyNow = BodyNext; SiteNow = SiteNext;
        foreach (var k in Wrecks) if (Players.Any(p => p.Frame == k.Id)) RunCpu(k.Computer, true, new WreckBus(k, k.Computer));
        foreach (var p in Players) { Interact(p, Dt); Move(p, Dt); ClearPlate(p); Live(p, Dt); if (!p.Pos.Finite) { p.Pos = new(0, 1, 2); p.Vel = D3.Zero; } }
        Now += Dt; Slow(); Scan(); Traffic(); if (_scan % 60 == 0) Harbour(); if (_scan % 6 == 0) Tidy(); Rounds(); Renew(); if (Players.Any(p => p.Online) && Players.All(p => p.Asleep || !p.Online)) SkipNight();
    }
    void RunCpu(Computer_ c, bool power, IBus bus) { if (!power) { c.Running = false; return; } if (!c.Running) { c.Running = true; c.Cpu.Reset(); } c.Cpu.Bus = bus; c.Cpu.Clock = Now; c.Cpu.Run(Dt); }
    void Slow()
    {
        while (Econ.NextTick <= Now) { Econ.Tick(Sys, Econ.NextTick); Econ.NextTick += 60; News(); if (Drops.RemoveAll(d => d.Expires < Now) > 0) _nDrops = -1; Contracts(); }
        if (Debt.Debt <= 0) Debt.NextDue = Math.Max(Debt.NextDue, Now + Loan.Period);  // a debt taken on later starts with a full day to pay
        while (Debt.Debt > 0 && Now >= Debt.NextDue)
        {
            Debt.Missed++; Debt.Arrears += Debt.Payment; var fee = Debt.Payment * 0.1; Debt.Debt += fee; Debt.NextDue += Loan.Period;
            foreach (var p in Players) Tell(p, $"{Debt.Lender}: payment missed. {fee:0} cr penalty added. Status: {Debt.Standing}");
        }
    }
    void SkipNight(double hours = 8)
    {
        double skip = hours * 3600; foreach (var s in Ships)
        {
            if (s.Destroyed || s.Dock != DockState.Free) continue; var n = Nearest(s.Pos, 40000); if (n != null) { var rel = s.Pos - SiteNow[n.Id].pos; s.Pos = Sys.SitePos(n, Now + skip) + rel; s.Vel = s.RefVel = Sys.SiteVel(n, Now + skip); _grav.Remove(s.Id); continue; }
            double t = Now; const double h = 4; var g = Sys.Gravity(s.Pos, Sys.Positions(t)); bool dead = false;
            for (int i = 0; i < (int)(skip / h) && !dead; i++) { s.Pos += s.Vel * h + g * (0.5 * h * h); t += h; var bp = Sys.Positions(t); var g1 = Sys.Gravity(s.Pos, bp); s.Vel += (g + g1) * (0.5 * h); g = g1; for (int b = 0; b < bp.Length; b++) if ((bp[b] - s.Pos).Length < Sys.Bodies[b].R) { Destroy(s, $"fell into {Sys.Bodies[b].Name} while the crew slept"); dead = true; } }
            s.RefVel = s.Vel; _grav.Remove(s.Id);
        }
        Now += skip; Clockwork(); Slow(); foreach (var p in Players) { if (!p.Asleep) continue; p.Asleep = false; p.Stamina = p.MaxStamina; Event("wake", p.Id, hours); }
        foreach (var s in Ships) if (s.Dock != DockState.Free) Seat(s); Traffic(true);
    }
    string? CantSleep(Player p)
    {
        var (s, _) = RoomOf(p); if (s == null) return "Not here"; if (s.Super != Sc.Off) return "Not while in supercruise"; if (s.Dock is not (DockState.Free or DockState.Docked)) return "Not while docking"; if (s.Felt.Length > 0.5) return "Not while thrusting"; if ((s.AlarmBits & 3) != 0) return "An alarm is sounding"; if (s.Autopilot is 1 or 2) return "Not while the autopilot is flying"; return null;
    }

    // ================================================================== contracts and money
    void Contracts()
    {
        foreach (var c in Active.ToList()) if (c.Expires < Now)
            {
                Quit(Players[0], c, "Contract expired");
            }
            else if (!c.Warned && c.Expires - Now < (c.Limit > 0 ? 600 : 7200)) { c.Warned = true; Tell(Players[0], $"{Left(c.Expires - Now)} left: {c.Title}"); }
    }
    public string? StationOf(Player p) => Site(p.Frame)?.Def == "station" ? p.Frame : Ship_(p.Frame) is { Dock: DockState.Docked } s ? s.DockedAt : null;
    public bool Refused => Debt.Missed >= 2;
    void Arrive(Ship s, SiteDef st)
    {
        Say(s, $"Docked at {st.Name}. Air and shore power connected."); Event("docked", s.Id, 1); int jobs = Active.Count(c => c.To == st.Id && c.Kind == "haul"); if (jobs > 0) Say(s, $"{(jobs == 1 ? "A delivery is" : $"{jobs} deliveries are")} due here. Hand over at the contracts desk"); foreach (var r in s.Rooms) if (r.Gas < 0.5) r.Gas += 0.5; if (s.PatchTaken) { s.PatchTaken = false; Say(s, "Emergency hull patch replaced in the airlock locker"); }
        if (Debt.Missed >= 3) Say(s, $"{Debt.Lender} has locked the docking clamps. Settle the arrears at a credit office to leave.");
    }
    static void AddCargo(Ship s, string id, int n) { var v = s.Cargo.GetValueOrDefault(id) + n; if (v <= 0) s.Cargo.Remove(id); else s.Cargo[id] = v; }

    public const int FuelPrice = 9, RescueFee = 2500, NewShipFee = 12000;
    public int RepairCost(Ship s) => (int)((100 - s.Hull) * 14 + s.Faults.Sum(f => f.Kind == "device" ? 160 : 70));
    public static readonly (string tier, int price)[] ComputerPrices = { ("Standard", 7800), ("Advanced", 26000) };
    void Trade(Player p, CTrade t)
    {
        if (t.What == "quit") { if (Active.FirstOrDefault(x => x.Id == t.Id) is { } qc) Quit(p, qc, ""); return; }
        var sid = StationOf(p); if (sid == null) return; var st = Econ.St(sid); var ship = ShipAt(p); int n = Math.Clamp(t.N, 1, 999);
        if (Refused && t.What is not ("recall" or "pay" or "heal" or "rescue" or "newship" or "deliver" or "quit")) { Tell(p, $"Service refused. {Debt.Lender} has flagged this account"); return; }
        bool Pay(int c) { if (p.Credits < c) { Tell(p, $"Not enough credits ({c} needed)"); return false; } p.Credits -= c; Event("cash", p.Id, 1); return true; }
        switch (t.What)
        {
            case "buy":
                if (!Items.Has(t.Id) || !st.Stock.ContainsKey(t.Id)) return; n = Math.Min(n, (int)st.Stock[t.Id]); if (n < 1) { Tell(p, "Sold out"); return; }
                { if (!t.Hold && Items.Get(t.Id).Heavy) { Tell(p, "Too big for a pack. Buy it into your hold"); return; } var bulk = Items.Get(t.Id).Bulk; double room = t.Hold ? ship == null ? 0 : Ship.HoldMax - ship.CargoBulk() : Player.BagMax - p.Bulk(); n = Math.Min(n, (int)(room / bulk + 1e-6)); if (n < 1) { Tell(p, t.Hold ? "No room in the hold" : "No room in your pack"); return; } }
                { int each = st.Ask(t.Id); n = Math.Min(n, p.Credits / each); if (n < 1) { Tell(p, "Not enough credits"); return; } Pay(each * n); st.Stock[t.Id] -= n; if (t.Hold) AddCargo(ship!, t.Id, n); else p.Give(t.Id, n); }
                break;
            case "sell":
                {
                    if (!Items.Has(t.Id)) return; int have = Spare(p, ship, t.Id, t.Hold); if (have < 1 && SealedOf(t.Id) > 0) { Tell(p, "That cargo belongs to a client"); return; } n = Math.Min(n, have); int bid = st.Bid(t.Id); if (n < 1 || bid < 1) return;
                    if (t.Hold) AddCargo(ship!, t.Id, -n); else p.Give(t.Id, -n); p.Credits += bid * n; st.Stock[t.Id] += n; Event("cash", p.Id, 1); break;
                }
            case "fuel": if (ship == null) return; { int u = (int)Math.Ceiling(100 - ship.Fuel); u = Math.Min(u, p.Credits / FuelPrice); if (u > 0 && Pay(u * FuelPrice)) ship.Fuel = Math.Min(100, ship.Fuel + u); ship.Air = Ship.AirMax; ship.Water = 100; } break;
            case "repair": if (ship == null) return; { var c = RepairCost(ship); if (c > 0 && Pay(c)) { ship.Hull = 100; foreach (var f in ship.Faults.ToList()) ship.Repair(f); foreach (var d in ship.Devs) { d.Health = 100; d.Cable = true; } ship.Reactor = 100; ship.Note(Now, $"Yard repairs at {Site(sid)!.Name}"); } } break;
            case "upgrade": if (ship == null) return; { var (tier, price) = ComputerPrices.FirstOrDefault(x => x.tier == t.Id); if (tier == null || Tier.Get(tier).Ips <= ship.Computers[0].Cpu.Tier.Ips || !Pay(price)) return; var c = ship.Computers[0]; c.Cpu = new(Tier.Get(tier)); Ship.FlashStock(c, "latticeos.asm"); c.Running = false; Array.Resize(ref c.Wiring, c.Cpu.Tier.Ports); for (int i = 8; i < c.Wiring.Length; i++) c.Wiring[i] ??= ""; } break;
            case "module": if (ship == null || t.N is < 0 or > 1) return; { var m = Items.Modules.FirstOrDefault(x => x.Id == t.Id); if (m == null || ship.Slots.Any(x => x.Module == m.Id)) return; var sl = ship.Slots[t.N]; var old = Items.Modules.FirstOrDefault(x => x.Id == sl.Module); if (Pay(m.Price - (old?.Price ?? 0) / 2)) { ship.Slots[t.N] = new() { Module = m.Id }; ship.Note(Now, $"{m.Name} fitted in slot {"AB"[t.N]}"); } } break;
            case "accept":
                {
                    var c = st.Board.FirstOrDefault(x => x.Id == t.Id); if (c == null) return; if (Active.Count >= 5) { Tell(p, "Five contracts is the limit"); return; }
                    if (c.Kind == "haul") { if (ship == null) { Tell(p, "Your ship has to be docked here to load cargo"); return; } if (ship.CargoBulk() + Items.Get(c.Good).Bulk * c.Qty > Ship.HoldMax) { Tell(p, "Not enough room in the hold"); return; } AddCargo(ship, c.Good, c.Qty); }
                    st.Board.Remove(c); Active.Add(c); if (c.Limit > 0) c.Expires = Now + c.Limit; if (c.Kind == "supply" && !p.Tracked.Contains(c.Good)) ItemCmd(p, new CItem("track", c.Good), ship); var go = c.Kind == "haul" ? c.To : c.Kind == "salvage" ? c.Site : ""; bool set = ship != null && go != "" && (ship.Target == "" || ship.Target == sid); if (set) { ship!.Target = go; ship.Cleared = false; } Tell(p, $"Accepted: {c.Title}{(set ? ". Course set" : "")}"); Tidy(); break;
                }
            case "deliver":
                {
                    var c = Active.FirstOrDefault(x => x.Id == t.Id); if (c == null || c.To != sid) return;
                    if (c.Kind == "salvage") { if (p.Has("recorder")) p.Give("recorder", -1); else if (ship?.Cargo.GetValueOrDefault("recorder") > 0) AddCargo(ship, "recorder", -1); else { Tell(p, "You do not have the recorder"); return; } }
                    else { int hold = ship?.Cargo.GetValueOrDefault(c.Good) ?? 0, bag = p.Bag.GetValueOrDefault(c.Good); if (hold + bag < c.Qty) { Tell(p, $"{c.Qty - hold - bag} more {Items.Get(c.Good).Name} needed"); return; } int a = Math.Min(hold, c.Qty); if (a > 0) AddCargo(ship!, c.Good, -a); if (c.Qty > a) p.Give(c.Good, a - c.Qty); st.Stock[c.Good] = st.Stock.GetValueOrDefault(c.Good) + c.Qty; st.Target.TryAdd(c.Good, 20); }
                    Active.Remove(c); p.Credits += c.Pay; Event("cash", p.Id, 1); Tell(p, $"Contract paid: {c.Pay} cr"); break;
                }
            case "pay":
                {
                    int amt = (int)Math.Min(Math.Min(t.N, p.Credits), Math.Ceiling(Debt.Debt)); if (amt <= 0) return; p.Credits -= amt; Debt.Debt = Math.Max(0, Debt.Debt - amt); Event("cash", p.Id, 1);
                    if (Debt.Arrears > 0) { Debt.Arrears = Math.Max(0, Debt.Arrears - amt); if (Debt.Arrears <= 0) Debt.Missed = 0; } else if (amt >= Debt.Payment) Debt.NextDue += Loan.Period;
                    Tell(p, Debt.Debt <= 0 ? "The ship is yours. Nobody owns you." : $"{Debt.Lender}: received {amt} cr. Balance {Debt.Debt:0} cr"); break;
                }
            case "heal": { int c = (int)(600 - p.Head - p.Torso - p.ArmL - p.ArmR - p.LegL - p.LegR) / 4; if (Pay(Math.Min(c, p.Credits))) { p.Head = p.Torso = p.ArmL = p.ArmR = p.LegL = p.LegR = 100; p.Warmth = 100; } break; }
            case "recall": CallUp(p, sid); break;
            case "rescue": { var s = Ships.FirstOrDefault(x => x.Owner == p.Id && !x.Destroyed && x.Dock == DockState.Free); if (s == null) return; Debt.Debt += RescueFee; Moor(s, sid); Tell(p, $"Ansel Freight towed your ship in. {RescueFee} cr added to your debt"); break; }
            case "newship": { if (Ships.Any(x => x.Owner == p.Id && !x.Destroyed)) return; Ships.RemoveAll(x => x.Owner == p.Id); Debt.Debt += NewShipFee; var s = Ship.New($"ship{_nextShip++}", "Kestrel"); s.Owner = p.Id; s.Target = sid; Ships.Add(s); Moor(s, sid); Tell(p, $"Replacement hull issued. {NewShipFee} cr added to your debt"); break; }
        }
    }

    void Respawn(Player p)
    {
        if (!p.Dead || Permadeath) return; var bay = Ships.FirstOrDefault(s => s.Owner == p.Id && !s.Destroyed && s.Slots.Any(x => x.Module == "medbay") && s.P(0) > 0.4 && s.Dock is DockState.Free or DockState.Docked);
        p.Dead = false; p.Oxygen = p.Warmth = p.Stamina = p.Head = p.Torso = p.ArmL = p.ArmR = p.LegL = p.LegR = 100; p.Food = p.Water = 80; p.SuitO2 = p.SuitBattery = p.SuitHull = 100; p.Vel = D3.Zero; p.Up = D3.Up; p.Walking = true; p.Pitch = 0; p.Crouched = false;
        if (bay != null) { bool a = bay.Slots[0].Module == "medbay"; PutAboard(p, bay, a ? new(1.35, 0.05, 2.2) : new(0.8, 0.05, 8.3)); return; }
        var near = Sys.Sites.Where(s => s.Def == "station").MinBy(s => (SiteNow[s.Id].pos - (Ships.FirstOrDefault(x => x.Owner == p.Id)?.Pos ?? D3.Zero)).Length)!; p.Frame = near.Id; var at = DefOf(near); p.Pos = at.Clinic; p.Rot = Quat.Axis(D3.Up, at.ClinicYaw); Tell(p, $"Saint Clair clinic, {near.Name}. Clothes: complimentary.");
    }

    // ================================================================== commands
    public Computer_? Comp(Player p, int i) { if (Ship_(p.Frame) is { } s || (s = RoomOf(p).ship ?? Beside(p)) != null) return i >= 0 && i < s.Computers.Length ? s.Computers[i] : null; return null; }
    public Computer_? TermOf(Player p) => !p.AtTerminal ? null : Wrecks.FirstOrDefault(w => w.Id == p.TermAt)?.Computer ?? Ship_(p.TermAt)?.Computers[p.TermIdx];
    void Handle(Player p, Cmd cmd)
    {
        if (cmd is CRespawn) { Respawn(p); return; } if (cmd is CCheat ch) { Cheat(p, ch.Line); return; }
        if (cmd is CInput ci) { var m = ci.In; static double F(double v, double l) => double.IsFinite(v) ? Math.Clamp(v, -l, l) : 0; p.In = m with { X = F(m.X, 1), Y = F(m.Y, 1), Z = F(m.Z, 1), Roll = F(m.Roll, 1), LookX = F(m.LookX, 1.5), LookY = F(m.LookY, 1.5) }; return; }
        if (p.Dead || p.Asleep) return; var ship = RoomOf(p).ship; if (cmd is CShip { What: "target" }) ship ??= ShipAt(p);
        switch (cmd)
        {
            case CFly f when p.Seated && ship != null:
                if (ship.Autopilot > 0 && (Math.Abs(f.Pitch) + Math.Abs(f.Yaw) + Math.Abs(f.Roll) + Math.Abs(f.StrafeX) + Math.Abs(f.StrafeY) > 0.35)) { ship.Autopilot = 0; ship.Throttle = 0; Say(ship, "Autopilot disengaged"); }
                if (ship.Autopilot == 0 && !ship.CpuControl) { static double K(double v) => double.IsFinite(v) ? Math.Clamp(v, -1, 1) : 0; ship.Throttle = K(f.Throttle); ship.Strafe = new(K(f.StrafeX), K(f.StrafeY), 0); ship.Rates = new(K(f.Pitch), K(f.Yaw), K(f.Roll)); } break;
            case CShip c when ship != null && (p.Seated || c.What is "tow" or "target"):
                switch (c.What)
                {
                    case "stand": p.Seated = false; p.Vel = D3.Zero; { var f = ship.Dock == DockState.Docked; PutAboard(p, ship, new(0.75, 0.05, -7.2)); } ship.Strafe = ship.Rates = D3.Zero; break;
                    case "assist": ship.Assist = !ship.Assist; break; case "super": ship.CpuControl = false; if (ship.Autopilot > 0) ship.Autopilot = 0; ToggleSuper(ship); break; case "dock": RequestDock(ship); break; case "launch": Launch(ship); break;
                    case "auto": if (ship.Dock == DockState.Free) { if (ship.D("flight").Powered) SetAutopilot(ship, (int)c.V); else Say(ship, "Flight controls have no power"); } break; case "target": if (Targets().Any(t => t.id == c.S)) { ship.Target = c.S; ship.Cleared = false; if (ship.Autopilot == 2) ship.Autopilot = 0; } break;
                    case "tow": if (ship.Dock == DockState.Free && ship.Super == Sc.Off) { var st = Sys.Sites.Where(s => s.Def == "station").MinBy(s => (SiteNow[s.Id].pos - ship.Pos).Length)!; Debt.Debt += RescueFee; Moor(ship, st.Id); Say(ship, $"Ansel Freight tow: delivered to {st.Name}. {RescueFee} cr added to your debt"); } break;
                } break;
            case CItem c: ItemCmd(p, c, ship); Tidy(); break;
            case CSlot c: SlotCmd(p, c); break;
            case CTrade t: Trade(p, t); break;
            case CKey k: if (TermOf(p) is { } tc && tc.Term.Keys.Count < 256) { tc.Term.Keys.Enqueue(k.Ch); tc.Cpu.Raise(2); } break;
            case CLeaveTerminal: p.AtTerminal = false; break;
            case CFlash f when p.AtTerminal && Comp(p, f.Computer) is { } c:
                try
                {
                    if (f.Lang == "stock") { Ship.FlashStock(c, f.Computer == 0 ? "latticeos.asm" : "interlock.lc"); c.Term.Put(12); Event("build", p.Id, 1, "Stock firmware restored"); break; }
                    bool bare = f.Computer != 0; var asm = f.Lang == "lc" ? Compiler.ToAsm(f.Source, bare) : f.Source; var img = Assembler.Build(asm, c.Cpu.Mem.Length); if (img.Words.Length == 0) throw new BuildError(0, "nothing to load");
                    c.Source = f.Source; c.Lang = f.Lang; c.Cpu.Breaks.Clear();
                    if (img.Origin == 0) { Array.Clear(c.Cpu.Mem); c.Cpu.RomTop = 0; c.Cpu.Load(img.Words); c.Cpu.Reset(); Event("build", p.Id, 1, $"Flashed {img.Words.Length} words over the whole machine"); }
                    else { c.Cpu.Write(Compiler.OsHook, 0); Array.Clear(c.Cpu.Mem, Compiler.OsProgramOrigin, Math.Min(0x2000, c.Cpu.Mem.Length - Compiler.OsProgramOrigin - 256)); c.Cpu.Load(img.Words, img.Origin); Event("build", p.Id, 1, $"Loaded {img.Words.Length} words at 0x{img.Origin:X4}. Type run at the prompt"); }
                }
                catch (BuildError e) { Event("build", p.Id, 0, e.Message); }
                break;
            case CDebug d when p.AtTerminal && Comp(p, d.Computer) is { } c:
                switch (d.What) { case "pause": c.Cpu.Paused = true; break; case "run": if (c.Cpu.Paused) { c.Cpu.Paused = false; c.Cpu.Step(); } break; case "step": c.Cpu.Paused = true; c.Cpu.Step(); break; case "reset": c.Cpu.Reset(); c.Term.Put(12); break; case "break": if (!c.Cpu.Breaks.Remove(d.V) && c.Cpu.Breaks.Count < 16) c.Cpu.Breaks.Add(d.V); break;
                    case "wire": { int port = d.V >> 8, dev = d.V & 255; if (port < c.Wiring.Length && port < c.Cpu.Tier.Ports) c.Wiring[port] = dev < ShipBus.Devices.Length ? ShipBus.Devices[dev] : ""; break; } } break;
        }
    }
    void ItemCmd(Player p, CItem c, Ship? ship)
    {
        switch (c.What)
        {
            case "track": if (!Items.Has(c.Id)) break; if (!p.Tracked.Remove(c.Id)) { p.Tracked.Add(c.Id); if (p.Tracked.Count > 6) p.Tracked.RemoveAt(0); } break;
            case "use": UseItem(p, c.Id); break; case "suit": ToggleSuit(p); break;
            case "boots": if (p.SuitOn) { p.Boots = !p.Boots; Event("boots", p.Id, p.Boots ? 1 : 0); } else Tell(p, "Magnetic boots are part of the suit"); break;
            case "putdown": PutDown(p); break;
            case "stow": case "take":
                {
                    if (ship == null || RoomOf(p).room != 7 || !Items.Has(c.Id)) return; bool stow = c.What == "stow"; if (!stow && Items.Get(c.Id).Heavy) { Unstow(p, ship.Cargo, c.Id); return; } int n = Math.Min(Math.Max(1, c.N), stow ? p.Bag.GetValueOrDefault(c.Id) : ship.Cargo.GetValueOrDefault(c.Id)); var b = Items.Get(c.Id).Bulk; n = Math.Min(n, (int)((stow ? Ship.HoldMax - ship.CargoBulk() : Player.BagMax - p.Bulk()) / b + 1e-6)); if (n < 1) { Tell(p, "No room"); return; }
                    p.Give(c.Id, stow ? -n : n); AddCargo(ship, c.Id, stow ? n : -n); break;
                }
            case "drop": { int n = Math.Min(Math.Max(1, c.N), p.Bag.GetValueOrDefault(c.Id)); if (n < 1) return; p.Give(c.Id, -n); Lay(new() { Id = _nextDrop++, Frame = p.Frame, Pos = p.Walking ? p.Pos + p.Up * 0.2 + p.Rot * D3.Forward * 0.5 : p.Pos, Items = new() { [c.Id] = n }, Expires = Now + 86400 }); break; }
            case "craft": { var r = Items.Recipes.FirstOrDefault(x => x.Id == c.Id && x.Machine == "hand"); if (r == null || r.In.Any(i => !p.Has(i.id, i.n))) return; foreach (var (id, n) in r.In) p.Give(id, -n); p.Give(r.Out, r.Count); Event("craft", p.Id, 1); break; }
            case "machine":
                {   // Id = slot:recipe
                    var a = c.Id.Split(':'); if (ship == null || a.Length != 2 || !int.TryParse(a[0], out var si) || si is < 0 or > 1) return; var s = ship.Slots[si]; var r = Items.Recipes.FirstOrDefault(x => x.Id == a[1] && x.Machine == s.Module); if (r == null || s.Recipe != "") return;
                    if (!r.Known && !p.Learned.Contains(r.Id)) { Tell(p, "You do not know this recipe. Find or buy the blueprint"); return; }
                    if (!ship.TakeInputs(r)) { Tell(p, "The hold is short of materials"); return; } s.Recipe = r.Id; s.Progress = 0; s.Repeat = Math.Clamp(c.N, 1, 50); break;
                }
        }
    }

    // ================================================================== saving: the seed, the clock, and what changed
    public static readonly JsonSerializerOptions Json = new() { IncludeFields = true, IgnoreReadOnlyProperties = true, NumberHandling = JsonNumberHandling.AllowNamedFloatingPointLiterals };
    public string Save() => JsonSerializer.Serialize(new SaveData { Layout = SaveData.Plan, Seed = Seed, Now = Now, Permadeath = Permadeath, Debug = Debug, Rand = _r, Players = Players, Ships = Ships, Wrecks = Wrecks, Econ = Econ, Debt = Debt, Mined = Mined, Turns = Turns, Rigs = Rigs, Rules = Rules, Drops = Drops, Active = Active, Prices = Prices, Charted = Charted, NextDrop = _nextDrop, NextShip = _nextShip, NextRig = _nextRig }, Json);
    public static World Load(string json)
    {
        var d = SaveUpgrade.Read(json);
        var w = new World(d.Seed) { Now = d.Now, Permadeath = d.Permadeath, Debug = d.Debug, Players = d.Players, Ships = d.Ships, Wrecks = d.Wrecks, Econ = d.Econ, Debt = d.Debt, Mined = d.Mined, Turns = d.Turns ?? new(), Rigs = d.Rigs ?? new(), Rules = d.Rules ?? new(), _nextRig = d.NextRig, Drops = d.Drops, Active = d.Active, Prices = d.Prices ?? new(), Charted = d.Charted ?? new(), _nextDrop = d.NextDrop, _nextShip = d.NextShip, _r = d.Rand }; w.Replace(); w.Clockwork(); foreach (var k in w.Wrecks) k.Cut ??= new(); foreach (var p in w.Players) { p.AtTerminal = false; p.Asleep = false; }
        foreach (var s in w.Ships) foreach (var f in s.Faults) f.Pos = s.Def.Repairable(f.Room, f.Pos, f.Kind == "breach");  // saves from before damage was kept in reach
        if (d.Layout < SaveData.Plan) { w.Rebuilt(d.Layout); w.Traffic(true); } foreach (var s in w.Ships) if (s.Dock is not (DockState.Free or DockState.Stored)) s.Pos = w.SiteNow[s.DockedAt].pos + w.BayOf(s).Ship; foreach (var p in w.Players) w.Unstick(p);
        foreach (var s in w.Sys.Sites) if (s.Def == "station" && w.Econ.Stations.All(x => x.Id != s.Id)) w.Econ.Open(s); else if (s.Def == "station") w.Econ.Shelve(w.Econ.St(s.Id), s.Type); w.Tidy(); if (w.Prices.Count == 0) w.News(); return w;
    }

    /// <summary>The current step of the opening, read from state, so nothing can be done in the wrong order.</summary>
    public string Objective(Player p)
    {
        var s = Ships.FirstOrDefault(x => x.Owner == p.Id && !x.Destroyed); if (s == null) return "Your ship is gone. A shipyard will issue a replacement against your debt."; bool settled = Now > 4 * 3600 && Debt.Debt < 46000; if (settled && (Job(p) is null || s.Faults.Count == 0)) return Job(p) ?? "";
        if (!s.D("grav").Powered && s.Dock != DockState.Docked && s.Faults.Count < 4) return s.Breakers[2].Load > 10 || s.D("heater").Circuit == 2 ? "Gravity is out. In Engineering, the HAB breaker is carrying the heater as well. Unplug HEATER, plug it into LIFE or SPARE, then reset breaker 3." : "Reset breaker 3 HAB in Engineering.";
        if (s.Faults.FirstOrDefault(f => f.Kind == "breach") is { } b) return $"{s.Def.Rooms[b.Room].Name} is leaking. Find the hiss and hold E to patch it. Open its air valve in Life support afterwards.";
        if (s.Dock != DockState.Docked && Now < 4 * 3600 && Debt.NextDue <= Loan.Period) return $"Sit in the pilot seat and dock at {Site(Debt.Station)!.Name}. {((SiteNow[Debt.Station].pos - s.Pos).Length > DockRange ? "T opens the map; 1 flies there." : "T opens the map; 2 docks for you.")}";
        if (Job(p) is { } job && (p.Credits < Debt.Payment || Debt.NextDue - Now > 4 * 3600)) return job;
        if (Debt.Debt > 0 && Debt.NextDue <= Loan.Period) return $"Pay {Debt.Lender} {Debt.Payment} cr at a credit office within {Math.Max(0, (Debt.NextDue - Now) / 3600):0} h. The contract board pays; so do ore, salvage and cargo.";
        return "";
    }
}
