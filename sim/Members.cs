namespace ColdBlack.Sim;

/// <summary>People coming and going, and whose things are whose.</summary>
public partial class World
{
    public const int MaxSource = 64 * 1024, MaxChat = 200;
    /// <summary>A new player, in a ship with a past and a debt. They are offline until Connect.</summary>
    public Player Join(string name, string key = "")
    {
        var was = _here; _here = Systems[StarSystem.Home];   /* everybody starts at home, whoever is looking where */
        int nth = Players.Count; string id; do id = "p" + ++nth; while (Who(id) != null); var home = Site(Sys.Ref("st0"))!;
        var ship = Ship.New($"ship{_nextShip++}", "Kestrel"); ship.Paid = KestrelWorth; ship.Owner = id; var (pos, vel) = SiteNow[home.Id]; var at = new D3(900, 1700, 3600);
        for (int i = 0; i < 400; i++) { at = Quat.Axis(D3.Up, i * 2.399963) * new D3(900, 1700, 3600 + i * 6); if (!Ships.Any(s => !s.Destroyed && s.Dock == DockState.Free && (s.Pos - pos - at).Length < 200)) break; }
        ship.Pos = pos + at; ship.Vel = ship.RefVel = vel; ship.Rot = Quat.Look(pos - ship.Pos, D3.Up) * Quat.Axis(D3.Up, 0.5); ship.Target = home.Id;
        // the state the tow left it in: put to sleep at the yard, let go short of the station, and cold
        if (Debug) { ship.Fuel = ship.FuelMax; ship.Air = ship.AirMax; ship.Water = ship.WaterMax; ship.Battery = ship.BatteryMax; } else Towed(ship);   /* a debug game starts in a sound ship, with nothing to learn first */
        foreach (var (good, n) in new[] { ("drill", 1), ("patch", 3), ("cable", 1), ("parts", 1), ("ration", 4), ("water", 6), ("scrap", 2) }) ship.Cargo[good] = n; Ships.Add(ship);
        var p = new Player { Id = id, Name = Clean(name), Key = key, Joined = Now, Style = Styles.First(Seed, id), Online = false, Frame = ship.Id, Pos = new(-1.7, 0.95, -4.9), Rot = Quat.Axis(D3.Up, -Math.PI / 2), Pitch = 0.9 };   /* just off the bunk they slept in, face to the ceiling */ p.Give("patch"); p.Give("bandage", 2); p.Give("ration", 2); p.Give("water", 2);
        if (Debug) { p.Pos = new(0, 0.02, -3.6); p.Rot = Quat.Identity; p.Pitch = 0; p.Walking = true; p.Up = D3.Up; foreach (var b in new[] { "free", "ground", "cover" }) p.Loan.Said.Add(b); }   /* on their feet, and the loan officer has nothing to say */
        p.Loan.Lender = home.Companies[0]; p.Loan.Station = home.Id; p.Loan.NextDue = Now + Loan.Period; if (Debug) p.Loan.Debt = 0; p.Fresh = Debug ? 0 : Math.Max(0, Rules.Fresh) * 3600;   /* a new pilot is spared other players for a while: sim/Bounties.cs */ Players.Add(p); Charted.Add(home.Id); Tidy(); News(); _here = was; return p;
    }
    /// <summary>What the tow left of her: the heater on the wrong circuit and the breaker gone, cold, and the hold holed and empty, its air shut off.</summary>
    public void Towed(Ship ship)
    {
        int h = ship.Def.HoldRoom; ship.D("heater").Circuit = 2; ship.Breakers[2].Closed = false; ship.Rooms[h].Valve = 0; ship.Rooms[h].Gas = 0; foreach (var r in ship.Rooms) r.Temp = 5;
        ship.Note(Now - 2400, "Tow released"); ship.Note(Now - 2300, $"{ship.Def.Rooms[h].Name} open to space: air shut off, door sealed"); ship.Note(Now - 600, "Breaker 3 HAB tripped: 12.5 kW on a 10 kW breaker"); ship.Note(Now - 600, "HEATER was put on the HAB circuit at the yard for the tow");
        ship.AddFault("breach", "", h, new(2.4, 1.2, 10.4), 1, "struck by debris under tow", Now);
    }
    /// <summary>A name that fits on a label and cannot pretend to be something else.</summary>
    public static string Clean(string name) { var s = new string((name ?? "").Where(c => char.IsLetterOrDigit(c) || c is ' ' or '-' or '_' or '\'' or '.').Take(24).ToArray()).Trim(); return s == "" ? "Hauler" : s; }

    /// <summary>A player comes or goes. While they are away time stands still for them: no hunger, no payments falling due, no deadlines, and their machines wait. Their ship stays where it is.</summary>
    public void Connect(Player p, bool on)
    {
        if (p.Online == on) return; var sy = SynOf(p.Id); bool synWas = sy != null && SynAwake(sy); foreach (var c in Modules.Where(m => (m.Owner == p.Id || sy != null && m.Owner == sy.Id) && m.Kind == "core").ToList()) RunBase(c); var mine = Rigs.Where(r => r.Owner == p.Id).ToList(); var ours = sy == null ? new List<Rig>() : Rigs.Where(r => r.Owner == sy.Id).ToList(); foreach (var r in mine.Concat(ours)) SettleIn(r);   /* a syndicate's bases run while any member is on */   /* the bases first: they may have topped the extractors up */
        Enter(SysOf(p)); if (on) { p.Online = true; if (p.Left >= 0) { double gone = Math.Max(0, Now - p.Left); p.Loan.NextDue += gone; foreach (var c in p.Jobs) c.Expires += gone; p.Left = -1; } Arrive(p); }
        else
        {
            if (p.Seated) Handle(p, new CShip("stand")); p.Seated = p.AtTerminal = p.Asleep = p.AtSensors = false; p.CarriedPlug = ""; p.Left = Now;
            if (RoomOf(p) is var (s, room) && s is { Dock: DockState.Docked } && room >= 0 && p.Frame != s.Id) ToShipFrame(p, s);   // they stay aboard, wherever the ship is put
            p.In = new(); p.Hold = 0; p.HoldId = ""; p.Online = false;
        }
        foreach (var r in mine) r.At = Now; if (sy != null && SynAwake(sy) != synWas) foreach (var r in ours) r.At = Now; Look();
    }
    /// <summary>Puts somebody who has been away back where they were, if that is still a place to be.</summary>
    void Arrive(Player p)
    {
        if (Ship_(p.Frame) is { Destroyed: false } s) { if (s.Dock == DockState.Docked) ToStationFrame(p, s); else if (s.Dock is DockState.Stored or DockState.Recall) ToClinic(p, s.DockedAt); }
        else if (Site(p.Frame) == null && Spot(p.Frame) == null) ToClinic(p, NearestStation(Mine(p)?.Pos ?? SiteNow[Sys.Ref("st0")].pos));
        Unstick(p);
    }
    string NearestStation(D3 at) => Sys.Sites.Where(s => s.Def == "station").MinBy(s => (SiteNow[s.Id].pos - at).Length)!.Id;
    public void ToClinic(Player p, string station) { var d = DefOf(Site(station)!); p.Frame = station; p.Pos = d.Clinic; p.Rot = Quat.Axis(D3.Up, d.ClinicYaw); p.Pitch = 0; p.Up = D3.Up; p.Vel = D3.Zero; p.Walking = true; p.Crouched = p.Seated = false; }

    /// <summary>A ship nobody can be looking after: its owner is offline and nobody is aboard. It is shut down and keeps its place until somebody comes.</summary>
    public bool Parked(Ship s) { if (Unclaimed(s) || Distressed(s)) return true; if (s.Owner == "" || s.Dock is not (DockState.Free or DockState.Docked or DockState.Stored) || Who(s.Owner) is not { Online: false }) return false; foreach (var p in People) if (p.Frame == s.Id || s.Dock == DockState.Docked && p.Frame == s.DockedAt && RoomOf(p).ship == s) return false; return true; }
    void Hold(Ship s, double dt)
    {
        if (s.Landed) { Sit(s, dt); return; } s.AngVel = s.Felt = D3.Zero; s.Warn = null; if (s.Dock != DockState.Free) { var (at, v) = SiteNext[s.DockedAt]; s.Vel = s.RefVel = v; s.Pos = at + (s.Dock == DockState.Docked ? SiteRot(Site(s.DockedAt)!) * BayOf(s).Ship : D3.Zero); if (s.Dock == DockState.Docked) s.Rot = SiteRot(Site(s.DockedAt)!) * BayOf(s).Rot; return; }
        if (s.Super != Sc.Off) { if (s.Super == Sc.On) Drop(s, false); s.Super = Sc.Off; s.ScCharge = 0; } s.Autopilot = 0; s.Throttle = 0; s.Strafe = s.Rates = D3.Zero; s.CpuControl = false;
        if (Nearest(s.Pos, 40000) is { } n) s.Vel = s.RefVel = SiteNext[n.Id].vel; else { int b = Escort(s); var r = s.Pos - BodyNow[b]; s.Pos = BodyNext[b] + r; Orbit(s, b, BodyNext[b], s.Rot * D3.Forward); _grav.Remove(s.Id); return; }
        s.Pos += s.Vel * dt; _grav.Remove(s.Id);
    }
    /// <summary>Gives a ship the speed that keeps it up: a circular orbit, as near as possible to the way it is facing.</summary>
    void Orbit(Ship s, int body, D3 centre, D3 facing) { var r = s.Pos - centre; var n = r.Norm(); var t = facing - n * facing.Dot(n); t = t.Length < 0.05 ? n.Perp() : t.Norm(); s.Vel = s.RefVel = Sys.BodyVel(body, Now) + t * (body == 0 && Sys.Hole ? Hole.Orbit(r.Length) : Math.Sqrt(Sys.Bodies[body].Mu / r.Length)); }

    /// <summary>What anybody may do aboard somebody else's ship: move about, leave, and help put out a fire or close a leak.</summary>
    static bool Open(string key, Fixture? x) => key.StartsWith("fire") || key.StartsWith("fault") || x?.Kind is Fx.Log or Fx.Reactor or Fx.Battery;
    /// <summary>Why a player may not touch something, or null. Doors let people out of a ship, never in.</summary>
    string? Barred(Player p, string key, string frame)
    {
        if (key.StartsWith("rover")) return RoverKey(key) is { } rv && !May(p, rv.Owner) && !(p.Load == null && rv.Passenger == "" && rv.Def.Seats > 1) ? $"belongs to {rv.OwnerName}" : null;   /* anyone may sit beside the driver */
        if (key.StartsWith("drop")) return Drops.FirstOrDefault(d => "drop" + d.Id == key) is { Owner: { Length: > 0 } o } && !May(p, o) ? $"belongs to {Who(o)?.Name}" : null;
        if (Ship_(frame) is not { } s || May(p, s.Owner)) return null; var x = key.StartsWith("leaf") || key.StartsWith("crate") || key.StartsWith("fire") || key.StartsWith("fault") ? null : s.Def.Fix(key); if (Open(key, x)) return null;
        if ((key.StartsWith("leaf") || x?.Kind is Fx.DoorPanel or Fx.AirlockPanel) && RoomOf(p) is var (inside, room) && inside == s && room >= 0) return null;
        return Unclaimed(s) || Distressed(s) ? $"{s.Name}: locked from inside" : $"{s.Name} belongs to {Who(s.Owner)?.Name ?? "somebody else"}";
    }
    /// <summary>Everybody hears it: the radio is open.</summary>
    void Chat(Player p, string text) { text = new string((text ?? "").Where(c => !char.IsControl(c)).Take(MaxChat).ToArray()).Trim(); if (text != "") foreach (var q in People) Event("chat", q.Id, q == p ? 1 : 0, $"{p.Name}\n{text}"); }
}
