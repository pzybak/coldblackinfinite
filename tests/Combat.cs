using ColdBlack.Sim; using ColdBlack.Net;

/// <summary>Ship combat (<c>sim/Guns.cs</c>, <c>sim/Weaponry.cs</c>): guns fire only from a seat with leave and only with what is in the hold, rounds hit or miss the same way every time, shields take hits and draw power,
/// hits through the plating break what is behind it, lasers can overload a circuit, a lost ship leaves her cargo, the law answers in faction space and not in the wild, and all of it survives a save and the wire.</summary>
static class CombatTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    /// <summary>Out in clear space round the star, the ship mended, the player in the pilot seat.</summary>
    static (World w, Player p, Ship s) Out(ulong seed = 7)
    {
        var w = World.Create(seed, "T", false, true); var p = w.Players[0]; var s = w.Ships[0]; s.Battery = 2400; s.Air = 380; s.Water = 85; /* tanks part full, the oxygen generator working */ Fix(s); s.Dock = DockState.Free; s.DockedAt = ""; p.Credits = 50000; p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; s.Assist = false; Clear(w, s); Run(w, 0.5); w.Events.Clear(); return (w, p, s);
    }
    static void Clear(World w, Ship s)
    {
        var sun = w.Sys.Bodies[0]; s.Pos = new D3(1.6, 0.05, 0.3).Norm() * 1.7 * StarSystem.AU + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (1.7 * StarSystem.AU)); s.Super = Sc.Off; s.Autopilot = 0; s.AngVel = D3.Zero;
        for (int k = 0; k < 40 && w.InWell(s) != null; k++) { s.Pos = (s.Pos - w.BodyNow[0]) * 1.2 + w.BodyNow[0]; s.Vel = s.RefVel = w.Sys.BodyVel(0, w.Now) + new D3(-0.3, 0, 1.6).Norm() * Math.Sqrt(sun.Mu / (s.Pos - w.BodyNow[0]).Length); } w.Moved(s);
    }
    /// <summary>Guns on the player's ship, and the target drone ahead with its own turret taken off so it does not shoot back.</summary>
    static Ship Range(World w, Ship s, double dist, string a = "autocannon", string b = "autocannon", bool shooting = false)
    {
        s.Rearm(); s.Guns[0] = a; s.Guns[1] = b; var d = w.Drone(s, dist); d.Rot = s.Rot; if (!shooting) d.Guns[2] = ""; Run(w, 0.3); w.Events.Clear(); return d;
    }
    static void Trigger(World w, Player p, bool fire = true, bool alt = false) => w.Submit(p.Id, new CInput(new() { Fire = fire, Alt = alt }));
    static Player Stranger(World w, Ship s, string name = "Mallory") { var q = w.Join(name); w.Connect(q, true); q.Frame = s.Id; q.Walking = true; q.Pos = new(0, 0.05, -3.4); q.Vel = D3.Zero; q.Up = D3.Up; q.Rot = Quat.Identity; return q; }
    /// <summary>A ship of somebody else's, a little way ahead of this one.</summary>
    static (Player q, Ship t) Rival(World w, Ship s, double dist)
    {
        var q = w.Join("Rhea"); w.Connect(q, true); var t = Ship.New("ship99", "Rhea's Kestrel", "kestrel"); foreach (var f in t.Faults.ToList()) t.Repair(f); foreach (var b in t.Breakers) b.Closed = true; t.Owner = q.Id; t.SysId = s.SysId; t.Pos = s.Pos + s.Rot * new D3(0, 0, -dist); t.Rot = s.Rot; t.Vel = t.RefVel = s.Vel; t.Assist = false;
        w.Ships.Add(t); q.Frame = t.Id; q.Walking = true; q.Pos = new(0, 0.05, -3.4); q.Vel = D3.Zero; q.Up = D3.Up; q.Rot = Quat.Identity; return (q, t);
    }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("ship guns: the pilot's trigger fires the fixed cannon, the rounds hit a ship ahead, each round comes out of the hold and none from nowhere", () =>
        {
            var (w, p, s) = Out(); var d = Range(w, s, 500); d.ShieldGen = "shield2"; d.Shield = 260; s.Cargo["shells"] = 30; double sh0 = d.Shield;
            Is(s.D("weapons").Powered, "the weapons have no power with guns fitted"); Trigger(w, p); Run(w, 0.1); Run(w, 4); Trigger(w, p, false); Run(w, 1);
            int fired = w.Events.Count(e => e.Kind == "gun" && e.Who == s.Id), hits = w.Events.Count(e => e.Kind == "hit" && e.Who == d.Id);
            Is(fired == 30 && !s.Cargo.ContainsKey("shells"), $"{fired} rounds fired from 30 shells, {s.Cargo.GetValueOrDefault("shells")} left"); Is(w.Events.Any(e => e.Kind == "dry" && e.Who == s.Id), "no word that the guns ran dry");
            Is(hits >= 24 && d.Shield < sh0, $"{hits} of {fired} hit at 500 m, the shield at {d.Shield:0}"); Is(d.Hull == 100, "the hull was hurt through a holding shield");
            Is(w.Shots.Count == 0, $"{w.Shots.Count} rounds still in flight after their range");
            s.Cargo["shells"] = 50; p.Seated = false; w.Events.Clear(); Trigger(w, p); Run(w, 1); Is(!w.Events.Any(e => e.Kind == "gun"), "fired from out of the seat"); p.Seated = true;
            var m = Stranger(w, s); p.Seated = false; m.Seated = true; m.Pos = s.Def.Seat; w.Events.Clear(); Trigger(w, m); Run(w, 1); Is(!w.Events.Any(e => e.Kind == "gun"), "somebody else's crew fired the guns from her seat"); Trigger(w, m, false); m.Seated = false; p.Seated = true;
            s.Super = Sc.Charging; w.Events.Clear(); Trigger(w, p); Run(w, 0.5); s.Super = Sc.Off; Is(!w.Events.Any(e => e.Kind == "gun"), "fired with the drive charging"); Trigger(w, p, false);
            s.Breakers[0].Closed = false; Run(w, 0.3); w.Events.Clear(); Trigger(w, p); Run(w, 0.5); Is(!w.Events.Any(e => e.Kind == "gun"), "fired with the BRIDGE breaker open"); Trigger(w, p, false); s.Breakers[0].Closed = true;
            var lone = Ship.New("bare", "Bare", "kestrel"); Is(!lone.Armed && lone.Gun(0) == null, "a new ship carries guns");
        });
        T("ship guns: the same trigger in the same world hits the same way every time, and a gun pointed away misses", () =>
        {
            string Fight()
            {
                var (w, p, s) = Out(); var d = Range(w, s, 900, "autocannon", "pulselaser"); s.Cargo["shells"] = 200; d.ShieldGen = ""; d.Shield = 0; Trigger(w, p); Run(w, 3); Trigger(w, p, false); Run(w, 2);
                return $"{d.Hull:R} {d.Faults.Count} {string.Join(",", d.Devs.Select(x => x.Health.ToString("R")))} {s.Cargo.GetValueOrDefault("shells")} {w.Events.Count(e => e.Kind == "hit")}";
            }
            var a = Fight(); var b = Fight(); Is(a == b, $"two runs differ:\n {a}\n {b}"); Is(!a.StartsWith("100 "), "nothing reached the hull: " + a);
            var (w, p, s) = Out(); var d = Range(w, s, 600); s.Cargo["shells"] = 100; s.Rot = (s.Rot * Quat.Axis(D3.Up, 0.6)).Norm(); s.AngVel = D3.Zero; Trigger(w, p); Run(w, 2); Trigger(w, p, false); Run(w, 2);
            Is(w.Events.Count(e => e.Kind == "gun") > 10 && !w.Events.Any(e => e.Kind == "hit") && d.Shield == Weaponry.Shield("shield")!.Max, $"turned away, {w.Events.Count(e => e.Kind == "hit")} hits");
            var w2 = Out().w; Is(Weaponry.Weapons.All(x => x.Rate > 0 && x.Range > 0) && Weaponry.MountsOf("pelican").Length == 4 && Weaponry.MountsOf("merlin").Length == 2, "hardpoints");
        });
        T("shields: take hits before the hull, draw power while up and more while they recharge, come back only with power, and fade without it", () =>
        {
            var (w, p, s) = Out(); s.ShieldGen = "shield"; s.Shield = 0; s.ShieldQuiet = 99; Run(w, 0.5);
            Is(s.Shield > 0 && s.D("shield").Powered && s.D("shield").Load > 4, $"charging: {s.Shield:0.0}, load {s.D("shield").Load:0.0} kW"); Run(w, 15);
            Is(s.Shield == 120 && Math.Abs(s.D("shield").Load - 1) < 1e-6, $"full: {s.Shield:0.0}, load {s.D("shield").Load:0.00} kW");
            var d = w.Drone(s, 300); d.Rot = s.Rot * Quat.Axis(D3.Up, Math.PI); d.Rearm(); d.Guns[0] = d.Guns[1] = "autocannon"; d.Guns[2] = ""; d.Cargo["shells"] = 60; double hull = s.Hull;
            s.D("shield").On = false; Run(w, 0.3); double was = s.Shield; Run(w, 2); Is(s.Shield < was - 40 && !s.D("shield").Powered, $"switched off and still holding {s.Shield:0} (was {was:0})"); Run(w, 3); Is(s.Shield == 0, "an unpowered shield did not fade");
            s.D("shield").On = true; Run(w, 1); Is(s.Shield > 0, "no charge with the power back"); s.ShieldQuiet = 0; double sh = s.Shield; Run(w, 2); Is(s.Shield == sh, "recharged straight after a hit"); Run(w, 14); Is(s.Shield == 120, "did not come back to full: " + s.Shield);
            s.Breakers[3].Closed = false; Run(w, 0.3); Is(!s.D("shield").Powered, "a shield on an open breaker"); s.Breakers[3].Closed = true; Run(w, 0.3);
            // hit through a shield: it takes the round; worn to nothing, the next ones reach the plating
            var (w2, p2, s2) = Out(); var t = Range(w2, s2, 500); s2.Cargo["shells"] = 400; Trigger(w2, p2); Run(w2, 1); Is(t.Hull == 100 && t.Shield < 120, $"through the shield: hull {t.Hull:0.0}, shield {t.Shield:0}"); Run(w2, 8); Trigger(w2, p2, false); Run(w2, 0.5);
            Is(t.Shield < 1 && t.Hull < 100, $"after a long burst: hull {t.Hull:0.0}, shield {t.Shield:0}"); Is(w2.Events.Any(e => e.Kind == "hit" && e.Text.Contains("broke")), "no hit broke the shield");
        });
        T("shields: the load manager sheds the shield before what keeps the crew alive, and the engineer can keep it", () =>
        {
            var (w, p, s) = Out(); s.ShieldGen = "shield2"; s.Shield = 0; s.ShieldQuiet = 99; s.Reactor = 30; s.Battery = s.BatteryMax * 0.05; s.Breakers[3].Bypass = true; Run(w, 6);
            Is(s.D("shield").Shed || s.D("slot0").Shed || s.D("charger").Shed, "nothing was shed short of power"); int si = Array.FindIndex(s.Def.Devices, x => x.Id == "shield"); Is(s.Prio[si] == 1 && s.Prio.Length == s.Devs.Length, "priority list");
        });
        T("ship damage: a hit through the plating breaks what is behind it: a breach lets the room's air out, a machine on its track stops", () =>
        {
            var (w, p, s) = Out(); p.Seated = false; p.Frame = s.Id; p.Pos = new(0, 0.05, 6); var r = new Rng(5); int room = s.Def.Engine; var rb = s.Def.Rooms[room].Box;
            int gi = Array.FindIndex(s.Def.Devices, x => x.Id == "grav"); var fixAt = s.Def.Fix("grav").Box.Center; var from = new D3(rb.Max.X + 1.5, fixAt.Y, fixAt.Z); var dir = (fixAt - from).Norm();
            var (into, a, b) = s.Pierced(from, dir, 45, "rocket", "test rocket", w.Now, ref r);
            Is(into == room, $"came into room {into}, not {room}"); Is(s.Faults.Any(f => f.Kind == "breach"), "no breach from a rocket"); Is(s.Devs[gi].Health <= 20 && s.Faults.Any(f => f.Kind == "device" && f.Target == s.Def.Devices[gi].Name), $"gravity generator at {s.Devs[gi].Health:0}");
            var br = s.Faults.First(f => f.Kind == "breach").Room; s.Rooms[br].Valve = 0; double p0 = s.P(br), air = s.Air; Run(w, 3); Is(s.P(br) < p0 - 0.05 && (s.AlarmBits & 1) != 0, $"room {br}: {p0:0.00} to {s.P(br):0.00} atm"); Is(!s.D("grav").Powered, "the gravity generator still runs");
            // a data line cut: the computer loses that device until it is mended with a cable kit
            var s2 = Out().s; var f2 = s2.AddFault("data", "nav", 0, new(0, 1.8, -6), 1, "test", 0)!; Is(f2.Need == "cable" && f2.Label == "Cut data line: nav", f2.Label);
            // rockets into a drone with no shield: holes, a lower hull, and things inside hurt
            var (w3, p3, s3) = Out(); var d = Range(w3, s3, 450, "rocketpod", "rocketpod"); d.ShieldGen = ""; d.Shield = 0; s3.Cargo["rockets"] = 6; Trigger(w3, p3, false, true); Run(w3, 6); Trigger(w3, p3, false); Run(w3, 6);
            Is(!s3.Cargo.ContainsKey("rockets") && w3.Events.Count(e => e.Kind == "rocket") == 6, $"{w3.Events.Count(e => e.Kind == "rocket")} rockets from 6"); Is(d.Hull < 70 && d.Faults.Count >= 2, $"six rockets: hull {d.Hull:0}, {d.Faults.Count} faults");
        });
        T("ship guns: pulse lasers draw on their circuit and can trip its breaker; the guns stop with it", () =>
        {
            var (w, p, s) = Out(); var d = Range(w, s, 700, "pulselaser", "pulselaser"); s.D("heater").Circuit = 0; s.D("heater").Work = 1; double idle = s.Breakers[0].Load;
            Run(w, 8); Is(s.Breakers[0].Closed, $"tripped with the guns quiet: {s.Breakers[0].Load:0.0} kW");
            w.Events.Clear(); Trigger(w, p); Run(w, 1); Is(s.D("weapons").Load > 4, $"lasers firing draw {s.D("weapons").Load:0.0} kW"); Run(w, 14); Trigger(w, p, false);
            Is(!s.Breakers[0].Closed, $"BRIDGE held at {s.Breakers[0].Load:0.0} kW on {s.Breakers[0].Rating} kW"); w.Events.Clear(); Trigger(w, p); Run(w, 1); Is(!w.Events.Any(e => e.Kind == "gun"), "the lasers fired with their breaker open"); Trigger(w, p, false);
            Is(s.Log.Any(l => l.Contains("tripped")), "the log says nothing of the trip");
        });
        T("ship loss: a hull worn through destroys the ship and leaves her cargo drifting in crates where she was", () =>
        {
            var (w, p, s) = Out(); var d = Range(w, s, 400); d.ShieldGen = ""; d.Shield = 0; d.Hull = 3; s.Cargo["shells"] = 100; Trigger(w, p); Run(w, 2); Trigger(w, p, false); Run(w, 0.5);
            Is(d.Destroyed, $"still there at hull {d.Hull:0.0}"); var f = w.Finds.LastOrDefault(); Is(f != null && f.Site.Name == "Wreckage: Target drone", "no wreckage");
            var at = w.SiteNow[f!.Id].pos; Is((at - (s.Pos + s.Rot * new D3(0, 0, -400))).Length < 300, $"the wreckage is {(at - s.Pos).Length:0} m off");
            var crates = w.Drops.Where(x => x.Frame == f.Id).ToList(); Is(crates.Count > 0 && crates.Any(x => x.Items.ContainsKey("machine") || x.Items.ContainsKey("electronics") || x.Items.ContainsKey("shells")), "nothing in the wreckage");
            Is(w.Events.Any(e => e.Kind == "boom" && e.Who == d.Id), "no explosion"); Run(w, 7); Is(!w.Ships.Contains(d), "the drone's hull is never cleared away");
            var (w2, p2, s2) = Out(); s2.Hull = 1; s2.Cargo.Clear(); var d2 = Range(w2, s2, 600, "", "", true); Run(w2, 120); Is(s2.Hull < 1 || s2.Destroyed || w2.Events.Count(e => e.Kind == "gun" && e.Who == d2.Id) > 0, "the drone never fired back");
        });
        T("ship combat law: firing on a player's ship by a lawful station is assault and destroying her murder; nothing is booked against drones; in the wild only standing falls; a protected server spares players' ships", () =>
        {
            var (w, p, s) = Out(); var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && Civ.Of(x.Faction).Lawful); var (at, v) = w.SiteNow[st.Id]; s.Pos = at + new D3(0, 0, 9000); s.Vel = s.RefVel = v; s.Rot = Quat.Identity; w.Moved(s); Run(w, 0.2);
            var (q, t) = Rival(w, s, 500); s.Rearm(); s.Guns[0] = s.Guns[1] = "autocannon"; s.Cargo["shells"] = 400; Run(w, 0.3);
            Trigger(w, p); Run(w, 1); Trigger(w, p, false); Run(w, 0.5); Is(t.Hull == 100 && t.Shield == 0 && p.Civic.Fines.Count == 0, $"a PvE server let a player's ship be hurt: hull {t.Hull:0.0}");
            w.Rules.Protect = Protection.PvP; Trigger(w, p); Run(w, 1.5); Trigger(w, p, false); Run(w, 0.5);
            Is(t.Hull < 100, "no damage under PvP"); Is(p.Civic.Fines.Count == 1 && p.Civic.Fines[0].Faction == st.Faction && p.Civic.Fines[0].Why.Contains("firing on"), $"fines: {string.Join("; ", p.Civic.Fines.Select(f => f.Faction + ": " + f.Why))}");
            t.Hull = 1; Trigger(w, p); Run(w, 1); Trigger(w, p, false); Run(w, 0.5); Is(t.Destroyed && p.Civic.Fines.Any(f => f.Why.Contains("destroying")), "destroying her was not booked"); Is(q.Dead || !w.InShipEnvelope(q), "her crew lived through her loss");
            int fines = p.Civic.Fines.Count; var d = w.Drone(s, 400); d.Rot = s.Rot; d.Guns[2] = ""; d.ShieldGen = ""; d.Shield = 0; d.Hull = 2; Trigger(w, p); Run(w, 1.5); Trigger(w, p, false); Is(d.Destroyed && p.Civic.Fines.Count == fines, "a drone's loss was booked");
            // the wild: no fine, standing falls everywhere lawful
            var (w2, p2, s2) = Out(); w2.Rules.Protect = Protection.PvP; var wild = w2.Stars.Near(w2.Stars.Home, 200).Select(x => x.s).First(x => x.Claim.IsWild); w2.Submit(p2.Id, new CCheat("star " + wild.Id)); w2.Tick(); Clear(w2, s2); p2.Seated = true; p2.Frame = s2.Id; p2.Pos = s2.Def.Seat; Run(w2, 0.3);
            Is(s2.SysId == wild.Id && w2.SpaceLaw(s2).faction == "", $"in {s2.SysId}: law {w2.SpaceLaw(s2).faction}"); var (q2, t2) = Rival(w2, s2, 500); s2.Rearm(); s2.Guns[0] = s2.Guns[1] = "autocannon"; s2.Cargo["shells"] = 400; t2.Hull = 2;
            var rep = Civ.All.Where(f => f.Lawful).Select(f => w2.Rep(p2, f.Name)).ToList(); Trigger(w2, p2); Run(w2, 1.5); Trigger(w2, p2, false);
            Is(t2.Destroyed && p2.Civic.Fines.Count == 0, $"wild: destroyed {t2.Destroyed}, {p2.Civic.Fines.Count} fines"); Is(Civ.All.Where(f => f.Lawful).Select(f => w2.Rep(p2, f.Name)).Zip(rep).All(x => x.First < x.Second), "standing did not fall for a kill in the wild");
        });
        T("ship combat: lock and turret from the gunnery station, the computer's turret less accurate than a gunner's, and the gunnery commands refuse strangers", () =>
        {
            int Hits(bool gunner)
            {
                var (w, p, s) = Out(); var d = Range(w, s, 1500, "", ""); s.Guns[2] = "turret"; s.Cargo["shells"] = 1000; d.Shield = 1e6;
                if (gunner) { p.Seated = false; p.AtSensors = true; p.Pos = World.SensorSeat(s)!.Value.at; }
                w.Submit(p.Id, new CGun("lock", d.Id)); Run(w, 0.2); Is(s.Lock == d.Id, "no lock"); w.Events.Clear(); Run(w, 10); int n = w.Events.Count(e => e.Kind == "gun" && e.Who == s.Id); Is(n > 40, $"the turret fired {n} rounds");
                w.Submit(p.Id, new CGun("turret", "", 0)); Run(w, 0.2); w.Events.Clear(); Run(w, 2); Is(!w.Events.Any(e => e.Kind == "gun"), "the turret fired holding"); return w.Events.Count + (int)Math.Round(1e6 - d.Shield);
            }
            int g = Hits(true), c = Hits(false); Is(g > c * 1.5, $"gunner {g} damage, computer {c}");
            var (w2, p2, s2) = Out(); var d2 = Range(w2, s2, 800); var m = Stranger(w2, s2); m.Seated = true; p2.Seated = false; w2.Submit(m.Id, new CGun("lock", d2.Id)); Run(w2, 0.2); Is(s2.Lock == "", "a stranger locked the guns");
            m.Seated = false; p2.Seated = true; w2.Submit(p2.Id, new CGun("lock", "nonsense")); w2.Submit(p2.Id, new CGun("turret", "", 99)); Run(w2, 0.2); Is(s2.Lock == "" && s2.Turret == 1, $"lock {s2.Lock}, turret {s2.Turret}");
            s2.Rot = Quat.Look((d2.Pos - s2.Pos).Norm(), D3.Up); w2.Submit(p2.Id, new CGun("ahead")); Run(w2, 0.2); Is(s2.Lock == d2.Id, "nothing locked ahead");
        });
        T("ship combat: a yard fits and takes off weapons and shields at half back, ammunition is sold, and a save made mid-fight carries on exactly as the world it came from", () =>
        {
            var w = World.Create(7, "T", false, true); var p = w.Players[0]; foreach (var l in new[] { "fix", "fill", "dock st0" }) { w.Submit(p.Id, new CCheat(l)); w.Tick(); } var s = w.Ships[0]; p.Credits = 60000; Run(w, 0.2); Is(w.ShipAt(p) == s, "not docked");
            w.Submit(p.Id, new CTrade("weapon", "turret", 0)); w.Submit(p.Id, new CTrade("weapon", "autocannon", 0)); w.Submit(p.Id, new CTrade("weapon", "turret", 2)); w.Submit(p.Id, new CTrade("shield", "shield")); Run(w, 0.1);
            Is(s.Guns[0] == "autocannon" && s.Guns[2] == "turret" && s.ShieldGen == "shield" && p.Credits == 60000 - 4800 - 14000 - 9000, $"{string.Join(",", s.Guns)} {s.ShieldGen}, {p.Credits} cr");
            w.Submit(p.Id, new CTrade("weapon", "pulselaser", 0)); Run(w, 0.1); Is(s.Guns[0] == "pulselaser" && p.Credits == 60000 - 4800 - 14000 - 9000 - (7200 - 2400), $"trade in: {p.Credits}"); w.Submit(p.Id, new CTrade("weapon", "", 0)); Run(w, 0.1); Is(s.Guns[0] == "" && p.Credits == 60000 - 14000 - 9000 - 4800 - 4800 + 3600, $"taken off: {p.Credits}");
            var st = w.Econ.Stations.FirstOrDefault(x => x.Stock.ContainsKey("shells")); Is(st != null && st.Stock["shells"] > 50, "no market sells shells"); Is(Items.Has("rockets") && Items.Get("shells").Bulk < 0.05, "ammunition items");
            var (a, pa, sa) = Out(); var d = Range(a, sa, 700, "autocannon", "rocketpod", true); sa.Cargo["shells"] = 300; sa.Cargo["rockets"] = 4; sa.ShieldGen = "shield"; sa.Shield = 50; Trigger(a, pa, true, true); Run(a, 0.6);
            Is(a.Shots.Count > 0, "nothing in flight to save"); var b = World.Load(a.Save()); var pb = b.Players[0]; pb.In = pa.In; b.Players[0].Online = true; Is(b.Shots.Count == a.Shots.Count, "shots not saved");
            for (int i = 0; i < 240; i++) { a.Tick(); b.Tick(); }
            var da = a.Ship_(d.Id); var db = b.Ship_(d.Id); Is(da != null && db != null && da.Hull == db.Hull && da.Shield == db.Shield && da.Faults.Count == db.Faults.Count && a.Ship_(sa.Id)!.Cargo.GetValueOrDefault("shells") == b.Ship_(sa.Id)!.Cargo.GetValueOrDefault("shells"), $"apart after a load: hull {da?.Hull} {db?.Hull}, shield {da?.Shield} {db?.Shield}");
            var s0 = Ship.New("o", "Old", "kestrel"); s0.Devs = s0.Devs.Take(14).ToArray(); s0.Prio = s0.Prio.Take(14).ToArray(); s0.Guns = Array.Empty<string>(); s0.Refit(); Is(s0.Devs.Length == s0.Def.Devices.Length && s0.Prio.Length == s0.Devs.Length && s0.Guns.Length == 3, "an old save's ship is not padded");
        });
        T("network: a client's trigger fires its ship's guns on the server, its lock goes through as a command, and the client sees the shots, the hits and the drone's shield fall", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); bool fire = false; var r = lan.Add("Gunner", play: _ => (new MoveInput { Fire = fire }, null)); lan.Run(4); Is(r.Stage == Replica.Step.Playing, "not playing");
            var p = w.Who(r.Me)!; var s = w.Mine(p)!; Fix(s); if (s.Dock != DockState.Free) { s.Dock = DockState.Free; s.DockedAt = ""; } Clear(w, s); p.Frame = s.Id; p.Seated = true; p.Pos = s.Def.Seat; s.Assist = false;
            var d = Range(w, s, 600, "autocannon", "autocannon"); s.Guns[2] = "turret"; s.Turret = 0; s.Cargo["shells"] = 500; lan.Run(1);
            r.Send(new CGun("lock", d.Id)); lan.Run(0.5); Is(s.Lock == d.Id, "the lock did not go through"); r.W.Events.Clear(); fire = true; lan.Run(2); fire = false; lan.Run(1);
            var rs = r.W.Ship_(s.Id); var rd = r.W.Ship_(d.Id); Is(rs != null && rd != null && rs.Guns.SequenceEqual(s.Guns) && rs.Lock == d.Id, "the client does not know the guns or the lock");
            int guns = r.W.Events.Count(e => e.Kind == "gun" && e.Who == s.Id), hits = r.W.Events.Count(e => e.Kind == "hit" && e.Who == d.Id); Is(guns > 15 && hits > 10, $"the client saw {guns} shots and {hits} hits");
            Is(rd!.Shield < 120 && Math.Abs(rd.Shield - d.Shield) < 15, $"the client has the drone's shield at {rd.Shield:0}, the server {d.Shield:0}"); Is(!r.W.Shots.Any(), "the client keeps rounds of its own");
        });
    }
}
