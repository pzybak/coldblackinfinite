namespace ColdBlack.Sim;

/// <summary>Debug mode: commands for testing. They only work in a game that was started with debug mode on.</summary>
public partial class World
{
    public static readonly (string use, string what)[] CheatHelp =
    {
        ("money N", "add N credits"), ("debt N", "set the debt; 0 clears it"), ("fin [offer|buy HULL]", "ship financing: the loan and record, an offer, a financed hull"), ("fin miss N", "N loan payments missed at once"), ("fin run", "ask for a supervised run"), ("fin record C M F", "set the credit record: clean loans, missed, fled"), ("give ITEM [N]", "put items in your pack, or in the hold if the pack is full"), ("items", "list every item"),
        ("star ID", "your ship to another star, where a jump would bring her"), ("goto [PLACE]", "move the ship and you to a place; no name means the current target"), ("dock [PLACE]", "put the ship in a station's bay; no name means the nearest"), ("places", "list every place"), ("board", "put you in your ship's cockpit"), ("newship [HULL]", "replace your ships with one new one, free: kestrel, or another hull the yards sell"),
        ("god", "switch damage to you and your ship on or off"), ("heal", "restore your body, needs and suit"), ("fix", "repair the ship, refill its rooms and close its breakers"), ("fill", "fill fuel, air, water and battery"),
        ("leak [ROOM]", "open a breach"), ("fire [ROOM]", "start a fire"), ("test NAME", "go straight to something worth trying; no name lists them"), ("time HOURS", "move the clock forward, up to 240 hours"), ("find KIND", "something picked up near the ship: beacon, wreck, pod, seam or cache"),
        ("arm [WEAPON MOUNT]", "fit a weapon on a hardpoint (0 first); no name: cannon, rockets, a turret, a shield and ammunition"), ("drone [M]", "a target drone that shoots back weakly, M metres ahead (default 1200)"), ("hostile KIND [M]", "a wing that comes for your ship: scav, pirate, police or navy, M metres ahead (default 6000)"), ("calm", "every computer-flown wing in this system goes away"), ("syn [help]", "syndicates, the treasury, syndicate bases and crew shares: syn help lists it all"),
    };
    void Cheat(Player p, string line)
    {
        void Out(string t) => Event("cheat", p.Id, 1, t); if (!Debug) { Out("Debug mode is off in this game"); return; } if (Shared && !p.Admin) { Out("Only admins can use the console here"); return; } if (p.Dead) { Out("Respawn first"); return; }
        var a = line.Trim().ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries); if (a.Length == 0) return; var rest = string.Join(" ", a.Skip(1)); var ship = Mine(p);
        bool Num(int i, out int n) { n = 0; if (a.Length <= i || !double.TryParse(a[i], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d) || !double.IsFinite(d)) return false; n = (int)Math.Clamp(d, -1e9, 1e9); return true; }
        bool NoShip() { if (ship != null) return false; Out("You have no ship. Use newship"); return true; }
        switch (a[0])
        {
            case "help": Out(string.Join("\n", CheatHelp.Concat(FleetHelp).Select(h => $"{h.use,-15}{h.what}"))); break;
            case "money": if (!Num(1, out var m)) { Out("money N"); break; } p.Credits = (int)Math.Clamp((long)p.Credits + m, 0, 1_000_000_000); Out($"{p.Credits:#,0} cr"); break;
            case "debt": if (!Num(1, out var db) || db < 0) { Out("debt N"); break; } p.Loan.Debt = db; p.Loan.Missed = 0; p.Loan.Arrears = 0; p.Loan.NextDue = Now + Loan.Period; Out(db == 0 ? "Debt cleared" : $"Debt is {db:#,0} cr"); break;
            case "fin": Out(FinCheat(p, a)); break;
            case "parts": case "send": case "insure": case "emblem": case "dm": Out(FleetCheat(p, a, line)); break;   /* sim/FleetCheats.cs */
            case "items": Out(string.Join("\n", Items.List.Select(i => $"{i.Id,-15}{i.Name}"))); break;
            case "places": Out(string.Join("\n", Targets().Select(t => $"{StarSystem.Local(t.id),-15}{t.name} ({t.type})"))); break;
            case "give":
                {
                    int n = 1, words = a.Length; if (words > 2 && Num(words - 1, out var k)) { n = Math.Clamp(k, 1, 999); words--; } var name = string.Join(" ", a.Skip(1).Take(words - 1)); if (name == "") { Out("give ITEM [N]"); break; }
                    var it = Items.List.FirstOrDefault(i => i.Id == name) ?? Items.List.FirstOrDefault(i => i.Name.ToLowerInvariant().StartsWith(name)) ?? Items.List.FirstOrDefault(i => i.Name.ToLowerInvariant().Contains(name)); if (it == null) { Out($"No item called {name}. Use items"); break; }
                    int pack = it.Heavy ? 0 : Math.Clamp((int)((Player.BagMax - p.Bulk()) / it.Bulk + 1e-6), 0, n), hold = ship == null ? 0 : Math.Clamp((int)((ship.HoldMax - ship.CargoBulk()) / it.Bulk + 1e-6), 0, n - pack); if (pack > 0) p.Give(it.Id, pack); if (hold > 0) AddCargo(ship!, it.Id, hold); Tidy();
                    Out(pack + hold == 0 ? "No room in your pack or the hold" : $"{it.Name}: " + string.Join(", ", new[] { pack > 0 ? $"{pack} in your pack" : "", hold > 0 ? $"{hold} in the hold" : "", pack + hold < n ? $"no room for {n - pack - hold}" : "" }.Where(x => x != ""))); break;
                }
            case "star": if (NoShip()) break; Out(StarCheat(ship!, rest)); break;
            case "goto": { if (NoShip()) break; var id = rest == "" ? ship!.Target : Place(rest); if (id == null || id == "") { Out(rest == "" ? "goto PLACE" : $"No place called {rest}. Use places"); break; } Jump(p, ship!, id); Out($"At {Targets().First(t => t.id == id).name}"); break; }
            case "dock":
                {
                    if (NoShip()) break; int wantBay = a.Length > 2 && Num(a.Length - 1, out var bn) ? bn - 1 : -1; if (wantBay >= 0) rest = string.Join(" ", a.Skip(1).Take(a.Length - 2)); var id = rest != "" ? Place(rest) : Sys.Sites.Where(x => x.Def == "station").MinBy(x => (SiteNow[x.Id].pos - ship!.Pos).Length)!.Id; var st = id == null ? null : Site(id); if (st?.Def != "station") { Out($"{(id == null ? $"No place called {rest}" : Targets().First(t => t.id == id).name + " is not a station")}. Use places"); break; }
                    Leave(p, ship!); Moor(ship!, st.Id, wantBay); Arrive(ship!, st); _grav.Remove(ship!.Id); Out($"Docked at {st.Name}"); break;
                }
            case "board": if (NoShip()) break; Board(p, ship!); Out($"Aboard the {ship!.Name}"); break;
            case "newship":
                {
                    var st = Sys.Sites.Where(x => x.Def == "station").MinBy(x => (SiteNow[x.Id].pos - (ship?.Pos ?? FramePose(p.Frame).pos)).Length); if (st == null) break;
                    var hd = HullDef.All.FirstOrDefault(x => x.Id == rest) ?? HullDef.Kestrel; var s = Ship.New($"ship{_nextShip++}", hd.Name, hd.Id); s.Owner = p.Id; s.Target = st.Id; p.Flies = s.Id; foreach (var q in Players) if (q.Frame.StartsWith("ship") && Ship_(q.Frame)?.Owner == p.Id) q.Frame = st.Id; Ships.RemoveAll(x => x.Owner == p.Id); Ships.Add(s); Moor(s, st.Id); Board(p, s); Out($"New ship at {st.Name}"); break;
                }
            case "god": p.God = a.Length > 1 ? a[1] is "on" or "1" : !p.God; Out(p.God ? "You and your ship take no damage" : "Damage is back on"); break;
            case "heal": Restore(p); Out("Healed"); break;
            case "fix":
                {
                    if (NoShip()) break; var s = ship!; foreach (var f in s.Faults.ToList()) s.Repair(f); s.Hull = s.Reactor = 100; for (int i = 0; i < s.Devs.Length; i++) { var d = s.Devs[i]; d.Health = 100; d.Cable = d.On = true; d.Circuit = StructureDef.ShipDevices[i].Circuit; }
                    for (int i = 0; i < s.Rooms.Length; i++) { var r = s.Rooms[i]; r.Fire = 0; r.Valve = 1; r.Temp = 21; if (i != s.Def.Airlock || !s.DoorOpen[s.Def.LockOut] || s.Dock == DockState.Docked) r.Gas = s.Def.Rooms[i].Box.Volume; } s.Battery = Math.Max(s.Battery, s.BatteryMax / 2); foreach (var b in s.Breakers) { b.Closed = true; b.Bypass = false; b.Heat = 0; } s.PatchTaken = false; Out("Ship repaired"); break;
                }
            case "arm": if (NoShip()) break; Out(ArmCheat(ship!, a.Length > 1 ? a[1] : "", Num(2, out var mi) ? mi : -1)); break;
            case "drone": { if (NoShip()) break; if (ship!.Dock != DockState.Free || ship.Super != Sc.Off) { Out("Out in flight first"); break; } double dd = Num(1, out var dn) ? Math.Clamp(dn, 100, 20000) : 1200; var d = Drone(ship, dd); Out($"{d.Name} {dd:0} m ahead"); break; }
            case "hostile": { if (NoShip()) break; if (ship!.Dock != DockState.Free || ship.Super != Sc.Off) { Out("Out in flight first"); break; } var k = a.Length > 1 ? a[1] switch { "scavs" or "scavenger" or "scavengers" => "scav", "pirates" => "pirate", "patrol" => "police", _ => a[1] } : ""; double hd = Num(2, out var hn) ? Math.Clamp(hn, 500, 50000) : 6000;
                    var g = Muster(k, ship, hd); if (g == null) { Out("hostile scav|pirate|police|navy [M]; police and navies need a lawful power"); break; } if (g.Law) g.Why = Wanted(p, g.Faction) ? $"There is a warrant on your transponder: {Owed(p, g.Faction):#,0} credits." : "Routine inspection."; Out($"{g.Name}: {string.Join(", ", g.Ships.Select(i => Ship_(i)!.Name))}, {hd:0} m ahead"); break; }
            case "calm": { int n = 0; foreach (var g in Wings.Where(x => x.Sys == SysOf(p)).ToList()) { Disband(g); n++; } Out($"{n} wing{(n == 1 ? "" : "s")} sent away"); break; }
            case "fill": if (NoShip()) break; ship!.Fuel = ship.FuelMax; ship.Water = ship.WaterMax; ship.Air = ship.AirMax; ship.Battery = ship.BatteryMax; Out("Fuel, air, water and battery are full"); break;
            case "leak": case "fire":
                {
                    if (NoShip()) break; int r = rest == "" ? RoomOf(p) is var (rs, ri) && rs == ship && ri >= 0 ? ri : 7 : ship!.Def.Rooms.FindIndex(x => x.Name.ToLowerInvariant().StartsWith(rest)); if (r < 0) { Out("Rooms: " + string.Join(", ", ship!.Def.Rooms.Select(x => x.Name))); break; }
                    var room = ship!.Def.Rooms[r]; if (a[0] == "fire") ship.Rooms[r].Fire = 0.5; else ship.AddFault("breach", "", r, new(room.Box.Max.X, 1.2, room.Box.Center.Z), 0.4, "debug command", Now); Out($"{(a[0] == "fire" ? "Fire" : "Leak")} in {room.Name}"); break;
                }
            case "test": RunTest(p, rest); break;
            case "syn": Out(SynCheat(p, line)); break;
            case "find": if (NoShip()) break; Out(FindCheat(ship!, rest)); break;
            case "time": if (!Num(1, out var h) || h is < 1 or > 240) { Out("time HOURS, from 1 to 240"); break; } if (Ships.Any(s => !s.Destroyed && (s.Super != Sc.Off || s.Dock is not (DockState.Free or DockState.Docked)))) { Out("Not during supercruise or docking"); break; } SkipNight(h); Out($"{h} hours later"); break;
            default: Out($"Unknown command {a[0]}. Use help"); break;
        }
    }
    /// <summary>A place by its short address, its full address, or the start of its name.</summary>
    string? Place(string n) { var l = Targets(); foreach (var f in new Func<(string id, string name, string type), bool>[] { t => t.id == n || StarSystem.Local(t.id) == n, t => t.name.ToLowerInvariant().StartsWith(n), t => t.name.ToLowerInvariant().Contains(n) }) foreach (var t in l) if (f(t)) return t.id; return null; }
    static void Restore(Player p) { p.Oxygen = p.Food = p.Water = p.Warmth = p.Stamina = p.Head = p.Torso = p.ArmL = p.ArmR = p.LegL = p.LegR = p.SuitO2 = p.SuitBattery = p.SuitHull = 100; p.Blackout = 0; }
    void Board(Player p, Ship s)
    {
        p.Seated = p.AtTerminal = p.Asleep = p.Crouched = false; p.Vel = D3.Zero; p.Walking = true; p.Pitch = 0; PutAboard(p, s, s.Def.Stand);
    }
    /// <summary>Frees the ship from wherever it is, with the player and anyone else inside still aboard.</summary>
    void Leave(Player p, Ship s)
    {
        if (!InShipEnvelope(p) || RoomOf(p).ship != s) Board(p, s); if (s.Dock != DockState.Free) { s.DoorOpen[s.Def.LockOut] = false; foreach (var q in People.Where(q => q.Frame == s.DockedAt && InShipEnvelope(q))) ToShipFrame(q, s); }
        s.Dock = DockState.Free; s.DockedAt = ""; s.Super = Sc.Off; s.ScCharge = s.ScSpeed = 0; s.Autopilot = 0; s.CpuControl = s.Cleared = false; s.Queued = ""; s.Bay = -1; s.Throttle = 0; s.Strafe = s.Rates = s.AngVel = D3.Zero; _grav.Remove(s.Id);
    }
    void Jump(Player p, Ship s, string id)
    {
        Leave(p, s); D3 at, vel, look;
        if (Site(id) is { } t) { var (c, v) = SiteNow[id]; at = c + SiteRot(t) * (t.Def switch { "station" => new D3(0, 120, 700), "wreck" => new D3(34, 2, 6), _ => new D3(0, 40, 120) }); vel = v; look = c; }
        else { int i = Enumerable.Range(0, Sys.Bodies.Count).First(i => Sys.Ref(Sys.Bodies[i]) == id); var b = Sys.Bodies[i]; var r = new D3(1, 0.15, 0.4).Norm() * (b.R * 1.6); at = BodyNow[i] + r; look = BodyNow[i]; vel = Sys.BodyVel(i, Now) + r.Norm().Perp() * Math.Sqrt(b.Mu / r.Length); }
        s.Pos = at; s.Vel = s.RefVel = vel; s.Rot = Quat.Look(look - at, D3.Up); s.Target = id;
    }
}
