namespace ColdBlack.Sim;

/// <summary>Looking at things and using them. The client draws what Look() returns; the server acts on the same answer.</summary>
public partial class World
{
    public Aim? Look(Player p) { var c = Cast(p); return c.HasValue ? Describe(p, c.Value.key, c.Value.frame) : null; }

    /// <summary>Whether one player has a clear line to another's head.</summary>
    public bool Sees(Player a, Player b)
    {
        if (a.Frame != b.Frame) return true; var o = a.Eye; var d = b.Eye - o; var l = d.Length; if (l < 0.3) return true; if (l > 30) return false; GatherAll(a, l + 0.5); d /= l; foreach (var x in _near) if (x.Ray(o, d) < l - 0.35) return false; return true;
    }
    /// <summary>The first usable thing along the player's view, if no wall is in front of it.</summary>
    (string key, string frame)? Cast(Player p)
    {
        if (p.Dead || p.Asleep || p.Seated || p.Rides != "" || p.AtTerminal || p.AtSensors || p.Blackout > 0) return null; var o = p.Eye; var d = p.View * D3.Forward; double wall = Player.Reach, best = Player.Reach + 1e-6; (string, string)? hit = null;
        _aiming = true; GatherAll(p, 3); _aiming = false; foreach (var b in _near) wall = Math.Min(wall, b.Ray(o, d));   /* parked vehicles are met by their own shape below, not by the boxes people walk round */
        void Frame(string f, BerthDef? via)
        {
            var def = FrameDef(f); var oo = via?.In(o) ?? o; var dd = via?.InDir(d) ?? d;
            void Try(string key, Box b, double bias = 0) { var t = b.Ray(oo, dd); if (t - bias < best && t <= wall + 0.06) { best = t - bias; hit = (key, f); } }
            foreach (var x in def.Fixtures) { if ((x.Box.Closest(oo) - oo).LengthSq < 16 && !Spent(f, x)) Try(x.Id, x.Kind == Fx.Breaker || x.Kind == Fx.Plug || x.Kind == Fx.Socket || x.Kind == Fx.Valve ? x.Box : x.Box.Grow(0.03)); }
            for (int i = 0; i < def.Doors.Count; i++) if (!def.Doors[i].Hole && !DoorIsOpen(f, i)) Try("leaf" + i, def.Doors[i].Box);
            if (Ship_(f) is { } s) { for (int i = 0; i < s.Crates.Count; i++) if ((s.Crates[i].Box.Closest(oo) - oo).LengthSq < 16) Try("crate" + i, s.Crates[i].Box); foreach (var ft in s.Faults) Try("fault" + ft.Id, Box.At(ft.Pos, 0.45, 0.45, 0.45), 0.35); int room = RoomOf(p).room; if (room >= 0 && s.Rooms[room].Fire > 0) Try("fire" + room, FireBox(s, room), 0.1); }
            foreach (var dr in Lying(f)) Try("drop" + dr.Id, dr.Big == "" ? Box.At(dr.Pos, 0.6, 0.6, 0.6) : BoxOf(dr), dr.Big == "" ? 0.2 : 0.02);
            foreach (var r in RigsAt(f)) { var fx = SeamOf(r); if ((fx.Box.Center - oo).LengthSq < 30) foreach (var (part, x, y, z, w) in RigParts) Try($"rig{r.Id}.{part}", Bit(fx, x, y, z, w), part == "body" ? 0 : 0.1); }
        }
        Frame(p.Frame, null); if (Beside(p) is { } docked) Frame(docked.Id, BayOf(docked));
        foreach (var v in Rovers) if ((v.Rider == "" || v.Passenger == "" && v.Def.Seats > 1 && v.Rider != p.Id) && p.Rides != v.Id && RoverRay(p.Frame, o, d, v) is var t && t < best && t <= wall + 0.06) { best = t; hit = ("rover" + v.Id, v.Frame); }
        if (IsGround(p.Frame) && ModuleRay(p.Frame, o, d) is var (mk, mt) && mt < best && mt <= wall + 0.06) { best = mt; hit = (mk, p.Frame); }
        return hit;
    }
    /// <summary>Nothing left here to use.</summary>
    bool Spent(string f, Fixture x) => x.Kind switch { Fx.Ore => TopLeft(f, x) == 0 && DeepLeft(f, x) == 0 || RigOn(f, x.Id) != null, Fx.Strip => StripLeft(f, x) == 0, Fx.Clamp => ClampCut(f, x.Idx / 4, x.Idx % 4), Fx.Part => PartGone(f, x.Idx), Fx.Seal => !HasDen(f) || WreckAt(f) is not { VentedAt: 0 }, _ => false };
    public static Box FireBox(Ship s, int room) { var b = s.Def.Rooms[room].Box; var c = b.Center; return Box.At(new(c.X, 0.5, c.Z), Math.Min(1.4, b.Size.X), 1, Math.Min(1.6, b.Size.Z)); }
    public static int OreMax(Fixture f) => 6 + (int)(Rng.Hash((ulong)f.Idx, f.Id) % 7);

    Aim Describe(Player p, string key, string frame)
    {
        if (Barred(p, key, frame) is { } why) return About(p, key, frame) with { Use = "", Hold = 0, Alt = why }; if (key.StartsWith("rover")) return RoverAim(p, key); if (key.StartsWith("bm")) return ModuleAim(p, key);
        if (p.Load != null && Ship_(frame) is { } hs && (key.StartsWith("crate") || key.StartsWith("hold"))) return new(key, $"Hold  {hs.CargoBulk():0}/{hs.HoldMax:0}", "stow " + (p.Load.Big == Canister ? "the ore" : "the " + NameOf(p.Load).ToLower()), 0.4, Tool: true);
        var a = About(p, key, frame); if (p.Load == null || a.Use == "" || key.StartsWith("leaf") || !key.StartsWith("drop") && !key.StartsWith("fire") && !key.StartsWith("fault") && !key.StartsWith("rig") && !HandsFull(FrameDef(frame).Fix(key).Kind) || key.EndsWith(".body") || key.EndsWith(".cell")) return a; return a with { Use = "", Hold = 0, Alt = "your hands are full" };
    }
    /// <summary>What to do about a tool that is not in hand.</summary>
    static string Want(Player p, string id)
    {
        if (p.Load != null) return "your hands are full"; var n = Items.Get(id).Name.ToLower(); if (!p.Has(id)) return $"needs {(id == "sealant" || id == "parts" ? "" : "aeiou".Contains(n[0]) ? "an " : "a ")}{n}"; int i = p.Grid.S.FindIndex(s => s?.Id == id); return i is >= 0 and < 9 ? $"{i + 1}  {n} in hand" : $"put the {n} in a quick slot: TAB";
    }
    /// <summary>Puts something from the pack in a player's hand, moving it to a quick slot if it has none.</summary>
    public bool Ready(Player p, string id)
    {
        p.Grid.Fix(p.Bag, PackSlots); var g = p.Grid.S; int i = g.FindIndex(s => s?.Id == id); if (i < 0) return false; if (i > 8) { int to = g.FindIndex(s => s == null); if (to is < 0 or > 8) to = 8; (g[i], g[to]) = (g[to], g[i]); i = to; } p.Slot = i; Event("slot", p.Id, i); return true;
    }
    public static void Choose(Player p) { if (p.In.Pick is >= 1 and <= 9) p.Slot = p.In.Pick - 1; else if (p.In.Pick == 10) p.Slot = -1; }
    public const double UseTime = 0.7;
    /// <summary>Uses what is in hand on nothing in particular: eats it, wears it, runs it. False if there is nothing to do with it.</summary>
    bool Wield(Player p, double dt)
    {
        var id = p.InHand; if (id == "") return false; if (id == "pistol") { p.HoldId = "hand:pistol"; p.Hold = 0; p.HoldDone = true; Trigger(p); return true; } bool tool = id is "drill" or "torch"; var use = Items.Get(id).Use; if (!tool && use == "") return false; var key = "hand:" + id; if (p.HoldId != key) { p.HoldId = key; p.Hold = 0; } p.Hold += dt; if (tool || p.Hold < UseTime) return true;
        p.Hold = 0; p.HoldDone = true; if (!Mirror && !UseItem(p, id) && use is "eat" or "drink" or "heal" or "splint" or "medkit" or "trauma") Tell(p, use switch { "eat" => "Not hungry", "drink" => "Not thirsty", _ => "No injury this would help" }); return true;
    }
    Aim About(Player p, string key, string frame)
    {
        if (key.StartsWith("rig")) return DescribeRig(p, key); if (key.StartsWith("rover")) return RoverAim(p, key); if (key.StartsWith("bm")) return ModuleAim(p, key);
        if (key.StartsWith("leaf")) return Door(p, key, frame, int.Parse(key[4..]));
        if (key.StartsWith("crate")) { var l = Ship_(frame)!.Crates; int i = int.Parse(key[5..]); if (i >= l.Count) return new(key, "", ""); var k = l[i]; return new(key, k.Good == "" ? "Ship's stores" : $"{k.N}x {Items.Get(k.Good).Name}{(k.To == "" ? "" : $" for {Site(k.To)!.Name}")}", "open the hold", 0, k.To == "" ? "" : $"sealed, property of {k.Client}"); }
        if (key.StartsWith("drop")) { var d = Drops.First(x => "drop" + x.Id == key); return new(key, NameOf(d), d.Big == "" ? "take" : d.Big == Canister ? "empty into your pack" : "pick up"); }
        if (key.StartsWith("fire")) return new(key, "Fire", "fight with extinguisher", 2.5);
        var ship = Ship_(frame);
        if (key.StartsWith("fault")) { var f = ship!.Faults.First(x => x.Id.ToString() == key[5..]); bool has = p.InHand == f.Need; return new(key, f.Label, has ? "repair" : "", has ? 3 / p.Arms : 0, has ? "" : Want(p, f.Need) + (f.Need is "patch" or "cable" or "parts" && !p.Has(f.Need) && ship.Cargo.GetValueOrDefault(f.Need) > 0 ? "; there are spares in the hold" : ""), Tool: true); }
        var x = FrameDef(frame).Fix(key); var name = x.Name;
        switch (x.Kind)
        {
            case Fx.DoorPanel: return Door(p, key, frame, x.Idx);
            case Fx.Breaker: { var b = ship!.Breakers[x.Idx]; return new(key, $"{name}  {b.Load:0.0}/{b.Rating:0} kW", b.Closed ? "open" : "reset", 0, b.Bypass ? "{key:alt} remove bypass" : "{key:alt} bypass (no protection)"); }
            case Fx.Plug: { int c = ship!.Devs[x.Idx].Circuit; return p.CarriedPlug == x.Id ? new(key, $"{name} cable in hand", "put back") : new(key, $"{name}  on {StructureDef.Circuits[c]}  {ship.Devs[x.Idx].Load:0.0} kW", "pull its plug", 0, ship.Devs[x.Idx].On ? "{key:alt} switch off" : "{key:alt} switch on"); }
            case Fx.Socket: return p.CarriedPlug != "" ? new(key, name, $"connect {ship!.Def.Fix(p.CarriedPlug).Name}") : new(key, $"{name}  {ship!.Breakers[x.Idx].Load:0.0}/{ship.Breakers[x.Idx].Rating:0} kW", "");
            case Fx.Valve: return new(key, $"{name}  {ship!.Rooms[x.Idx].Valve * 100:0}% open  {ship.P(x.Idx) * 100:0}% atm", "hold to turn", 99, "", true);
            case Fx.AirlockPanel when ship == null: return LockPanel(p, key, frame, x.Idx);
            case Fx.AirlockPanel: /* its pressure is on the display over it (LockGauges) */ { bool open = ship!.DoorOpen[ship.Def.LockIn] || ship.DoorOpen[ship.Def.LockOut]; return new(key, name, open ? "" : PumpOut(ship) ? "pump air out" : "let air in", 0, open ? "close both doors first" : ""); }
            case Fx.Terminal: return frame.StartsWith("ship") && !ship!.D("computer").Powered ? new(key, name, "", 0, "no power") : new(key, name, "use");
            case Fx.Plc: return new(key, name, "", 0, "programmed from the ship computer (F2)");
            case Fx.Bunk: return new(key, name, "sleep 8 hours", 1.5, p.Jobs.Any(c => c.Expires < Now + 8 * 3600) ? "a contract will expire before you wake" : "");
            case Fx.PilotSeat: return new(key, name, "sit");
            case Fx.Sensors: return SensorAim(p, key, ship, name);
            case Fx.Galley: return new(key, $"{name}  water {ship!.Water / ship.WaterMax * 100:0}%", "drink", 0, "{key:alt} heat a ration from the hold");
            case Fx.Locker: return new(key, name, ship == null ? "" : (p.SuitOn || p.Has("suit")) && Taken(ship) ? "hang up suit" : !Taken(ship) ? "take suit" : "", 0.8, ship == null ? "" : "{key:alt} paint your suit"); case Fx.Wardrobe: return new(key, name, "open");   /* only the suit: tools and spares are in the hold */
            case Fx.Charger: return new(key, $"{name}  battery {p.SuitBattery:0}%  oxygen {p.SuitO2:0}%", "", 0, p.SuitOn ? ship!.D("charger").Powered ? "charging while you stand here" : "no power" : "wear the suit to charge it");
            case Fx.Reactor: return new(key, $"{name}  {ship!.Breakers.Sum(b => b.Load):0.0}/{ship.ReactorMax * ship.Reactor / 100:0} kW  fuel {ship.Fuel / ship.FuelMax * 100:0}%", "");
            case Fx.Battery: return new(key, $"{name}  {ship!.Battery / ship.BatteryMax * 100:0}%", "");
            case Fx.Drive: { var d = ship!.D("drive"); bool can = p.InHand == "parts" && ship.DriveWear >= 1 && !ship.DriveFault; return new(key, $"{name}  {(d.Powered ? "running" : !d.Cable ? "cable cut" : d.Health <= 20 ? "damaged" : "no power")}  worn {ship.DriveWear:0}%", can ? "service" : "", can ? 4 / p.Arms : 0, can ? "a spare part's worth of maintenance" : ship.DriveFault ? "mend its fault first" : ship.DriveWear < 1 ? "" : Want(p, "parts") + " to service it", Tool: true); }
            case Fx.Engineer: return new(key, name, "use");
            case Fx.GravGen: case Fx.O2Gen: case Fx.Heater: case Fx.Recycler: { var id = x.Id == "grav" ? "grav" : x.Id; var d = ship!.D(id); string extra = x.Kind == Fx.O2Gen ? $"  air tank {ship.Air / ship.AirMax * 100:0}%" : x.Kind == Fx.Recycler ? $"  water {ship.Water / ship.WaterMax * 100:0}%" : ""; return new(key, $"{name}  {(d.Powered ? "running" : !d.Cable ? "cable cut" : d.Health <= 20 ? "damaged" : "no power")}{extra}", ""); }
            case Fx.Slot when ship!.Slots[x.Idx] is { Module: not ("" or "medbay") } ms: { var mn = Items.Modules.First(m => m.Id == ms.Module).Name; if (ms.Jam) return new(key, $"{mn}  jammed", "clear the jam", EngRoom.ClearTime / p.Arms); if (p.InHand == "parts" && ms.Wear >= 1) return new(key, $"{mn}  worn {ms.Wear:0}%", "service", 4 / p.Arms, "a spare part's worth of maintenance", Tool: true); return new(key, mn, "use", 0, ms.Wear >= 1 ? $"worn {ms.Wear:0}%" : ""); }
            case Fx.Slot: { var s = ship!.Slots[x.Idx]; return new(key, s.Module == "" ? $"{name} (empty)" : Items.Modules.First(m => m.Id == s.Module).Name, s.Module == "medbay" ? "treat injuries" : s.Module == "" ? "" : "use", s.Module == "medbay" ? 4 : 0, s.Module == "" ? "fit a module at a shipyard" : ""); }
            case Fx.Hold: return new(key, $"{name}  {ship!.CargoBulk():0}/{ship.HoldMax:0}", "open");
            case Fx.Container: { var l = WreckAt(frame)!.Loot.GetValueOrDefault($"box{x.Idx}"); bool any = l is { Count: > 0 }; return new(key, name, any ? "search" : "", any ? 1.2 : 0, any ? "" : "empty"); }
            case Fx.Recorder: { bool t = WreckAt(frame)!.RecorderTaken; return new(key, name, t ? "" : "cut loose", t ? 0 : 3, t ? "already removed" : ""); }
            case Fx.Log: return new(key, name, "read");
            case Fx.Ore: 
                {
                    var o = Items.Get(OreIds[x.Idx]); bool dr = p.InHand == "drill"; int top = TopLeft(frame, x), deep = DeepLeft(frame, x); var name2 = $"{o.Name} seam  {(top > 0 ? $"{top} at the surface, " : "")}{deep} below"; if (p.Load?.Big == "extractor") return new(key, name2, deep > 0 ? "anchor extractor" : "", 2.5, deep > 0 ? "" : "nothing left below", Tool: true);
                    bool can = dr && top > 0 && p.Load == null; return new(key, name2, can ? "drill" : "", can ? 2.2 / p.Arms : 0, can ? "" : top == 0 ? "only an extractor can reach the rest" : Want(p, "drill"), can, true);
                }
            case Fx.Strip: case Fx.Clamp: case Fx.Part: case Fx.Isolator: return DescribeSalvage(p, key, frame, x)!;
            case Fx.Seal: { bool torch = p.InHand == "torch"; return new(key, $"{name}  air behind it", torch ? "cut open" : "", torch ? 3.5 / p.Arms : 0, torch ? "everything behind it goes to vacuum" : "walk through it", Tool: true); }
            case Fx.Npc: return new(key, name, Serves(FrameDef(frame), x) switch { Fx.Market => "buy and sell", Fx.Clinic => "ask for treatment", Fx.Berths => "ask about berths", Fx.Finance => "talk about your loan", Fx.Shipyard => "fuel and repairs", _ => "talk" }); case Fx.Clinic: return new(key, name, "open"); default: return new(key, name, "open");
        }
    }
    /// <summary>The counter somebody who works at a station stands for, which talking to them opens; null for anybody who only talks.</summary>
    public static Fx? Serves(StructureDef d, Fixture npc)
    {
        Fx? k = npc.Name switch { "Storekeeper" or "Market trader" or "Broker" or "Seed keeper" or "Ore buyer" => Fx.Market, "Medic" or "Nurse" or "Doctor" or "Dentist" => Fx.Clinic, "Berth clerk" => Fx.Berths, "Loan officer" => Fx.Finance, "Mechanic" or "Fuel clerk" or "Repairer" => Fx.Shipyard, _ => null };
        return k is { } w && d.Fixtures.Any(f => f.Kind == w && (f.Box.Center - npc.Box.Center).Length < 15) ? w : null;
    }
    Aim? Door(Player p, string key, string frame, int i)
    {
        var d = FrameDef(frame).Doors[i]; bool open = DoorIsOpen(frame, i);
        if (LockDoor(frame, i) != null && LockOf(frame) is { } lk) { bool outer = i == FrameDef(frame).OutOut; return new(key, $"{d.Name} door", "", 0, open ? "" : "worked from the airlock control panel"); }
        if (Ship_(frame) is not { } s) return BayOf(frame, d.B) != null ? null /* it opens by itself, and the lamps and the display over it say why it has not */ : new(key, $"{d.Name} door", "", 0, "sealed by the bridge computer"); double dp = Math.Abs(s.P(d.A) - s.P(d.B)); string warn = "";   /* the gauge over the door panel shows the pressures */
        if (Cycles(p, s, i, dp)) return s.LockCycle ? new(key, $"{d.Name} door  pumping out", "", 0, "opens when empty") : new(key, $"{d.Name} door{warn}", "cycle airlock");
        if (!open && dp > 0.25) return new(key, $"{d.Name} door{warn}", "force open", 2.5, Math.Min(s.P(d.A), s.P(d.B)) < 0.45 && i != s.Def.LockOut ? "no air beyond: what is on this side goes through with you" : ""); return new(key, $"{d.Name} door{warn}", open ? "close" : "open", s.D("doors").Powered ? 0 : 1.6, s.D("doors").Powered ? "" : "no power, cranking by hand");
    }
    /// <summary>What the airlock button does next: the opposite of what the pump is doing, or of how the room is now.</summary>
    static bool PumpOut(Ship s) { if (s.AirlockPump != 0) return s.AirlockPump > 0; double l = s.P(s.Def.Airlock); return Math.Abs(l - s.P(s.Def.Doors[s.Def.LockIn].A)) <= Math.Abs(l - s.LockTo) && s.Rooms[s.Def.Airlock].Foul < 0.02; }   // pump towards outside when the lock is nearer the cabin's air; otherwise fill it
    /// <summary>The outer door, used from outside with air behind it, runs the airlock instead of opening.</summary>
    bool Cycles(Player p, Ship s, int i, double dp) => i == s.Def.LockOut && !s.DoorOpen[i] && dp > 0.1 && Math.Abs(s.P(s.Def.Airlock) - s.LockTo) > 0.05 && RoomOf(p).room < 0;
    static bool Taken(Ship s) => s.LockerEmpty;

    void Interact(Player p, double dt)
    {
        Choose(p); bool use = p.In.Use, fire = p.In.Fire, alt = p.In.Alt && !p.AltWas; p.AltWas = p.In.Alt; if (alt && p.Load != null && !p.Dead && !p.Seated) { PutDown(p); return; } if (p.Seated && !use) return;   /* in the pilot seat the trigger and the second button work the ship's guns (sim/Guns.cs) */ if (!use && !fire && !alt) { p.Hold = 0; p.HoldId = ""; p.HoldDone = false; return; }
        if (p.Rides != "") { if (use && !p.HoldDone) { p.HoldDone = true; GetOff(p); } return; }   // E gets out of a rover
        if (fire && !alt && p.InHand == "pistol") { if (!p.HoldDone) Wield(p, dt); return; }   // a gun is fired at whatever is in front of it
        var hit = Cast(p); if (hit is not { } h) { if (alt || p.HoldDone || !fire || !Wield(p, dt)) p.Hold = 0; return; } if (alt) { if (Barred(p, h.key, h.frame) is { } no) Tell(p, char.ToUpper(no[0]) + no[1..]); else AltUse(p, h.key, h.frame); return; } if (p.HoldDone) return;
        // the left mouse button is for what is in hand, E for everything else; an empty hand does both
        var a = Describe(p, h.key, h.frame); bool any = a.Use is not ("" or "empty"); if (fire && !(any && a.Tool) && Wield(p, dt)) return; if (p.HoldId != h.key) { p.HoldId = h.key; p.Hold = 0; } if (!any || a.Tool && !fire && p.Load == null) { p.Hold = 0; return; }
        if (h.key.StartsWith("valve")) { var r = Ship_(h.frame)!.Rooms[int.Parse(h.key[5..])]; if (p.Hold == 0) _valveDir[p.Id] = r.Valve > 0.5 ? -1 : 1; r.Valve = Math.Clamp(r.Valve + _valveDir[p.Id] * dt * 0.8, 0, 1); p.Hold += dt; if (r.Valve is 0 or 1) { p.HoldDone = true; Event("clunk", p.Id, 0.5); } return; }
        p.Hold += dt; if (p.Hold < a.Hold) return; p.Hold = 0; if (!a.Repeat) p.HoldDone = true; Do(p, h.key, h.frame);
    }
    readonly Dictionary<string, int> _valveDir = new();

    void AltUse(Player p, string key, string frame)
    {
        if (key.StartsWith("rover")) { if (RoverKey(key) is { } rv) { if (LiftFrom(p, rv) is { } ls) LiftLoad(p, rv, ls); else if (rv.Tray.Count > 0) OffTray(p, rv); else LoadRover(p, rv); } return; }
        if (Ship_(frame) is not { } s) return; if (key.StartsWith("brk")) { var b = s.Breakers[int.Parse(key[3..])]; b.Bypass = !b.Bypass; Event("clunk", p.Id, 1); s.Note(Now, $"{p.Name} {(b.Bypass ? "bypassed" : "restored")} breaker {key[3..] switch { var n => int.Parse(n) + 1 }}"); }
        else if (key.StartsWith("plug")) { var d = s.Devs[int.Parse(key[4..])]; d.On = !d.On; Event("switch", p.Id, 1); }
        else if (key == "locker") Event("ui", p.Id, 0, "suitrack");
        else if (key == "galley") { if (s.Cargo.GetValueOrDefault("ration") < 1) { Tell(p, "No rations in the hold"); return; } if (p.Food > 96) { Tell(p, "Not hungry"); return; } AddCargo(s, "ration", -1); p.Food = Math.Min(100, p.Food + 55); Event("use", p.Id, 1); }
    }
    static readonly string[] Talk0 = { "Pad one's yours. Try not to scorch it.", "That hull's older than I am. Keep the breakers honest and she'll fly.", "Last crew bypassed a breaker to save ten minutes. We scraped them out of Engineering." };

    void Do(Player p, string key, string frame)
    {
        var s = Ship_(frame); if (p.Load != null && s != null && (key.StartsWith("crate") || key.StartsWith("hold"))) { Stow(p, s); return; } if (key.StartsWith("rig")) { DoRig(p, key); return; } if (key.StartsWith("bm")) { DoModule(p, key); return; } if (key.StartsWith("rover")) { if (p.Load == null) GetOn(p, key); else if (RoverKey(key) is { } rv) OnTray(p, rv); return; }
        if (key.StartsWith("drop")) { var d = Drops.First(x => "drop" + x.Id == key); if (d.Big != "" && d.Big != Canister) { if (p.Load == null) { Lift(d); p.Load = d; Event("pick", p.Id, 1); } return; } foreach (var (id, n) in d.Items.ToList()) { int k = Pocket(p, id, n); if (k == 0) continue; if ((d.Items[id] -= k) <= 0) d.Items.Remove(id); } if (d.Items.Count == 0) Lift(d); else Tell(p, "Your pack is full"); Event("pick", p.Id, 1); return; }
        if (key.StartsWith("crate")) { Event("ui", p.Id, 0, "hold"); return; }
        if (key.StartsWith("fire")) { var r = s!.Rooms[int.Parse(key[4..])]; r.Fire = Math.Max(0, r.Fire - 0.5); if (r.Fire == 0) s.Note(Now, "Fire out"); Event("extinguish", p.Id, 1); return; }
        if (key.StartsWith("fault")) { var f = s!.Faults.First(x => "fault" + x.Id == key); if (!p.Has(f.Need)) return; p.Give(f.Need, -1); s.Repair(f); s.Note(Now, $"Repaired: {f.Label}"); Event("repair", p.Id, 1); return; }
        var fx = key.StartsWith("leaf") ? null : FrameDef(frame).Fix(key); int i = fx?.Idx ?? int.Parse(key[4..]);
        if (fx?.Kind == Fx.AirlockPanel && s == null) { if (LockGoal(frame, fx.Idx) is { } g && FrameDef(frame) is var dd) AskLock(frame, g > 0 ? dd.OutIn : dd.OutOut); return; }
        if (fx == null || fx.Kind == Fx.DoorPanel) { if (s == null) return; double dp = Math.Abs(s.P(s.Def.Doors[i].A) - s.P(s.Def.Doors[i].B));
            if (Cycles(p, s, i, dp)) { if (s.DoorOpen[s.Def.LockIn]) { s.DoorOpen[s.Def.LockIn] = false; Event("door", frame, 0); } s.AirlockPump = -1; s.LockCycle = true; Event("pump", frame, 1); return; }
            s.DoorOpen[i] = !s.DoorOpen[i]; s.ForcedDoor = -1; s.ForcedT = 0; if (s.DoorOpen[i] && dp > 0.25) { s.ForcedDoor = i; s.ForcedT = Ship.ForcedHold; } Event("door", frame, s.DoorOpen[i] ? 1 : 0); if ((i == s.Def.LockIn || i == s.Def.LockOut) && s.DoorOpen[i]) s.AirlockPump = 0; return; }
        switch (fx.Kind)
        {
            case Fx.Breaker: { var b = s!.Breakers[i]; b.Closed = !b.Closed; if (b.Closed) b.Heat = 0; Event("breaker", p.Id, b.Closed ? 1 : 0); break; }
            case Fx.Plug: if (p.CarriedPlug == key) p.CarriedPlug = ""; else p.CarriedPlug = key; Event("switch", p.Id, 1); break;
            case Fx.Socket: if (p.CarriedPlug == "") break; s!.Devs[int.Parse(p.CarriedPlug[4..])].Circuit = i; s.Note(Now, $"{s.Def.Fix(p.CarriedPlug).Name} wired to {StructureDef.Circuits[i]}"); p.CarriedPlug = ""; Event("clunk", p.Id, 1); break;
            case Fx.AirlockPanel: s!.AirlockPump = PumpOut(s) ? -1 : 1; Event("pump", frame, 1); break;
            case Fx.Terminal: p.AtTerminal = true; p.TermAt = frame; p.TermIdx = i; if (s != null && frame == s.Id && p.Walking) SitAtTerminal(p, s, fx); break;
            case Fx.Bunk: if (CantSleep(p) is { } why) Tell(p, why); else p.Asleep = true; break;
            case Fx.Sensors: ManSensors(p, s); break;
            case Fx.PilotSeat: if (People.Any(q => q.Seated && RoomOf(q).ship == s)) break; p.Seated = true; p.Walking = true; p.Vel = D3.Zero; PutAboard(p, s!, s!.Def.Seat); p.Pitch = 0; p.Crouched = false; break;
            case Fx.Galley: if (s!.Water < 1) { Tell(p, "The tank is dry"); break; } s.Water -= 1; p.Water = Math.Min(100, p.Water + 35); Event("use", p.Id, 1); break;
            case Fx.Locker:
                if (s == null) break;
                if ((p.SuitOn || p.Has("suit")) && Taken(s)) { if (p.SuitOn) { p.SuitOn = p.Boots = false; Event("suit", p.Id, 0.6); } else p.Give("suit", -1); s.LockerEmpty = false; Tell(p, "Suit hung up in the locker"); break; }   // back on its hook, not into the pack
                if (p.SuitOn) { Tell(p, "There is a suit on the hook already"); break; }
                if (!Taken(s)) { if (!p.Fits("suit")) { Tell(p, "Your pack is full"); break; } s.LockerEmpty = true; p.Give("suit"); ToggleSuit(p); Tell(p, "Work suit on. {key:boots} toggles magnetic boots, {key:suit} takes the suit off."); } break;
            case Fx.Drive: if (p.InHand == "parts" && s!.DriveWear >= 1 && !s.DriveFault) { p.Give("parts", -1); s.Service(0, Now); Event("repair", p.Id, 1); } break;
            case Fx.Engineer: Event("ui", p.Id, 0, "engineer"); break; case Fx.Wardrobe: Event("ui", p.Id, 0, "wardrobe"); break;
            case Fx.Slot when s!.Slots[i] is { Module: not ("" or "medbay") } ms: if (ms.Jam) { s.ClearJam(i, true, Now); Event("clunk", p.Id, 1); } else if (p.InHand == "parts" && ms.Wear >= 1) { p.Give("parts", -1); s.Service(i + 1, Now); Event("repair", p.Id, 1); } else Event("ui", p.Id, i, "machine"); break;
            case Fx.Slot: { var sl = s!.Slots[i]; if (sl.Module == "medbay") { if (!s.D("slot" + i).Powered) { Tell(p, "No power"); break; } p.Head = p.Torso = p.ArmL = p.ArmR = p.LegL = p.LegR = 100; Event("use", p.Id, 1); } else if (sl.Module != "") Event("ui", p.Id, i, "machine"); break; }
            case Fx.Hold: Event("ui", p.Id, 0, "hold"); break;
            case Fx.Container: Event("ui", p.Id, i, "loot"); break;
            case Fx.Recorder: { var w = WreckAt(frame)!; if (!p.Fits("recorder")) { Tell(p, "Your pack is full"); break; } w.RecorderTaken = true; p.Give("recorder"); var job = p.Jobs.FirstOrDefault(c => c.Kind == "salvage" && c.Site == frame) ?? p.Jobs.FirstOrDefault(c => c.Kind == "salvage"); Tell(p, job != null && job.To != "" ? $"Flight recorder recovered. Hand it in at {NameOf(job.To)}" : "Flight recorder recovered"); Event("pick", p.Id, 1); break; }
            case Fx.Log: Event("log", p.Id, i, LogText(frame, i)); break;
            case Fx.Strip: case Fx.Clamp: case Fx.Part: case Fx.Isolator: DoSalvage(p, frame, fx); break;
            case Fx.Seal: if (p.InHand == "torch" && WreckAt(frame) is { VentedAt: 0 } wk && HasDen(frame)) { wk.VentedAt = Math.Max(Now, 1e-3); Event("vented", frame, 1); Heard(frame, fx.Box.Center, fx.Box.Center, p); } break;
            case Fx.Ore: { if (p.Load?.Big == "extractor") { Anchor(p, frame, fx); break; } if (TopLeft(frame, fx) < 1) break; var id = OreIds[i]; if (!p.Fits(id)) { Tell(p, "Your pack is full. Stow the ore in your hold"); p.HoldDone = true; break; } var k = frame + fx.Id; Mined[k] = Mined.GetValueOrDefault(k) + 1; p.Give(id); Sampled(p, frame, id); Event("pick", p.Id, 0.6); Showed(p, "mine"); break; }
            case Fx.Npc: if (Serves(FrameDef(frame), fx) is { } at) Event("ui", p.Id, 0, at.ToString().ToLower()); else Event("talk", p.Id, i, Rumour(p, frame, i)); break;
            case Fx.Berths: case Fx.Market: case Fx.Board: case Fx.Finance: case Fx.Shipyard: case Fx.Clinic: case Fx.Outfitter: Event("ui", p.Id, 0, fx.Kind.ToString().ToLower()); break;
        }
    }

    static string LogText(string frame, int i) => i switch
    {
        0 => "MATE'S LOG\n\nOwners moved the insurance date again. Nobody moves an insurance date for a ship they expect back.\n\nTwo lifeboats, nine of us. I have not told the others I counted.",
        1 => "MASTER'S NOTE, BRIDGE\n\nVault code changed. I am not writing it down this time. Lattice support says the terminal locks out anyone without it. Their support also says 1.3 is \"feature complete\", and Okoro got in last week by leaning on the keyboard.\n\nSixty-four characters, he says. After that it stops arguing.",
        _ => "CARGO TALLY\n\nCrates one to three: as manifest.\nVault: not on the manifest. Not on any manifest. Signed for by a man with no company badge and very clean shoes."
    };
    /// <summary>Station gossip is read straight off the live economy, so it is worth acting on.</summary>
    string Rumour(Player p, string frame, int i)
    {
        var st = Econ.St(frame); var site = Site(frame)!; var r = new Rng(Rng.Hash((ulong)(Now / 600), (ulong)i, site.Seed));
        if (i == 0) return r.Pick(Talk0); if (i == 5) return p.Loan.Debt <= 0 ? "Your file is closed. It happens less than you would think." : p.Loan.Missed > 0 ? $"You are {p.Loan.Missed} payment(s) behind. {p.Loan.Lender} has people for that, and I am the polite one." : $"{p.Loan.Debt:0} credits outstanding. {p.Loan.Payment} due in {(p.Loan.NextDue - Now) / 3600:0} hours. We do so value punctuality.";
        if (i == 3) return Security(p, site, r);
        var best = (from a in Econ.Stations from b in Econ.Stations where a != b from g in a.Stock.Keys where b.Target.ContainsKey(g) && a.Stock[g] > 8 && Items.Get(g).Freight let m = b.Bid(g) - a.Ask(g) where m > 0 orderby (double)m / Items.Get(g).Bulk descending select (a, b, g, m)).Take(6).ToList();
        if (best.Count > 0 && r.Chance(65)) { var x = r.Pick(best); return $"{Site(x.b.Id)!.Name} is paying {x.b.Bid(x.g)} for {Items.Get(x.g).Name.ToLower()}. They're {x.a.Ask(x.g)} at {Site(x.a.Id)!.Name}. You didn't hear it from me."; }
        var t = Econ.Traders.FirstOrDefault(t => t.To == frame && t.Qty > 0 && t.Eta > Now); if (t != null && r.Chance(60)) return $"The {t.Name} is due in with {t.Qty} of {Items.Get(t.Good).Name.ToLower()} in about {(t.Eta - Now) / 60:0} minutes. Price'll drop when it does.";
        var low = st.Used.Keys.MinBy(st.Ratio)!; return $"We're nearly out of {Items.Get(low).Name.ToLower()} here. Everyone pretends not to notice.";
    }
}
