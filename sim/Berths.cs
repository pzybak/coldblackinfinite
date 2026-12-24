using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

/// <summary>One place at a station where a ship can stand: a bay, the lift shaft over it and the pad on the roof. At is the bay floor under the ship's origin; Turn is quarter turns about up, so bays can face any way along the walls.</summary>
public record BerthDef(string Name, D3 At, int Turn, int Room)
{
    /// <summary>Where the ship's own origin ends up, and how far above that the pad is.</summary>
    public static readonly D3 Keel = new(0, 1.3, 0);
    public D3 Ship => At + Keel; public D3 Pad => Ship + D3.Up * StructureDef.ShaftDrop; public Quat Rot => Turn == 0 ? Quat.Identity : Quat.Axis(D3.Up, Turn * Math.PI / 2);
    static D3 Spin(D3 p, int q) => (q & 3) switch { 1 => new(p.Z, p.Y, -p.X), 2 => new(-p.X, p.Y, -p.Z), 3 => new(-p.Z, p.Y, p.X), _ => p };
    static Box Spin(Box b, int q) { var a = Spin(b.Min, q); var c = Spin(b.Max, q); return new(new(Math.Min(a.X, c.X), Math.Min(a.Y, c.Y), Math.Min(a.Z, c.Z)), new(Math.Max(a.X, c.X), Math.Max(a.Y, c.Y), Math.Max(a.Z, c.Z))); }
    /// <summary>Between the station's axes and those of the ship standing here.</summary>
    public D3 In(D3 p) => Spin(p - Ship, -Turn); public D3 Out(D3 p) => Ship + Spin(p, Turn); public D3 InDir(D3 d) => Spin(d, -Turn); public D3 OutDir(D3 d) => Spin(d, Turn);
    public Box In(Box b) => Spin(b.Shift(-Ship), -Turn); public Box Out(Box b) => Spin(b, Turn).Shift(Ship);
    /// <summary>From the bay's own axes, with the floor at zero, to the station's.</summary>
    public D3 Place(D3 p) => At + Spin(p, Turn); public Box Place(Box b) => Spin(b, Turn).Shift(At); public D3 Bay(D3 p) => Spin(p - At, -Turn); public Box Bay(Box b) => Spin(b.Shift(-At), -Turn);
}

/// <summary>Where a trader's ship is. It is a picture of the economy: cargo changes hands whether or not there was a berth free for the ship.</summary>
public enum Visit { Away, Inbound, Lowering, Berthed, Raising, Outbound }

/// <summary>A moving floor: whoever stands on it is carried along.</summary>
public record Belt(Box Box, D3 Vel);

public partial class StructureDef
{
    public List<Belt> Belts = new();
    /// <summary>A bay in its own axes: 28 by 32 m, 11 m high, the way out at +x with a window each side, the lift shaft in the ceiling. Every station uses this shape and dresses it differently.</summary>
    public static readonly Box BayRoom = Box.Of(-12, 16, 0, 11, -16, 16), BayDoor = Box.Of(16, 16.4, 0, 3.2, -2, 2), BayShaft = Box.Of(-9, 9, 11, 11.4, -13, 15);
    public static readonly Box[] BayWindows = { Box.Of(16, 16.4, 0.95, 3.1, 3.75, 8.15), Box.Of(16, 16.4, 0.95, 3.1, -8.15, -3.75) };
    /// <summary>Openings to cut for all bays, then what stands in them. hall is the room every bay opens onto.</summary>
    IEnumerable<Box> BayCuts() => Berths.SelectMany(b => BayWindows.Append(BayShaft).Select(b.Place));
    void AddBay(D3 at, int turn, int hall) { var b = new BerthDef($"Bay {Berths.Count + 1}", at, turn, Rooms.Count); Berths.Add(b); Rooms.Add(new(b.Name, b.Place(BayRoom))); Doors.Add(new(b.Name, hall, b.Room, b.Place(BayDoor))); }   // a real door: shut while the bay is not at pressure
    /// <summary>Cargo standing about in a bay: one of three arrangements, so neighbours differ.</summary>
    public static readonly Box[][] BayStores = {
        new[] { Box.Of(10.2, 15.3, 0, 2.5, -15.7, -13.3), Box.Of(12.6, 15.2, 0, 1.3, -12.3, -10.9), Box.Of(-11.4, -9, 0, 2.5, 9.4, 13.6), Box.Of(10.2, 12, 0, 1.2, 13.4, 15.2), Box.Of(-11.4, -10, 0, 1.7, -13.4, -9.4), Box.Of(12.5, 14.1, 0, 1.15, 10, 12.9), Box.Of(12.5, 14.1, 1.15, 2, 10, 11.3) },
        new[] { Box.Of(-11.4, -9, 0, 5, 9.4, 13.6), Box.Of(-11.4, -9, 0, 2.5, -13.8, -9.4), Box.Of(10.6, 15.4, 0, 2.5, 12.6, 15), Box.Of(12.4, 14.2, 0, 1.2, -15.2, -13.4), Box.Of(10.2, 12, 0, 0.9, -15.2, -13.4) },
        new[] { Box.Of(10.2, 15.3, 0, 2.5, 13.2, 15.6), Box.Of(-11.4, -10, 0, 1.7, 9.6, 13.6), Box.Of(-11.4, -10, 0, 1.7, -13.4, -9.4), Box.Of(12.5, 14.1, 0, 1.15, -13, -10.1), Box.Of(12.5, 14.1, 1.15, 2, -13, -11.7), Box.Of(12.6, 15.2, 0, 1.3, 9.8, 11.2) } };
    void FitBays()
    {
        for (int i = 0; i < Berths.Count; i++)
        {
            var b = Berths[i]; void S(double x0, double x1, double y0, double y1, double z0, double z1, string m = "prop") => Solids.Add(new(b.Place(Box.Of(x0, x1, y0, y1, z0, z1)), m));
            S(-9.4, 9.4, 11.2, 11.4, -13.4, 15.4, "shaft"); S(3, 6, 0, 1.3, -2, 2); for (int k = 0; k < 4; k++) S(6 + k * 0.4, 6.4 + k * 0.4, 0, 1.3 - 0.325 * (k + 1) + 0.0001, -1.2, 1.2);
            foreach (var z in new[] { 3.2, 8.7, 14.2, -3.2, -8.7, -14.2 }) { S(-12, -11.5, 0, 11, z - 0.4, z + 0.4); S(15.5, 16, 0, 11, z - 0.4, z + 0.4); }
            S(-12, -9.6, 0, 2.8, -2.6, 1.8); foreach (var c in BayStores[i % 3]) Solids.Add(new(b.Place(c), "prop")); foreach (var w in BayWindows) Glass.Add(new(b.Place(Box.Of(16.14, 16.26, w.Min.Y, w.Max.Y, w.Min.Z, w.Max.Z)), "glass"));
        }
    }
    public List<BerthDef> Berths = new();
    /// <summary>Bays that are never pressurised: a flexible tube runs from the concourse door to the ship's airlock instead.</summary>
    public bool Tubes;
    /// <summary>Inside a docking tube, in a bay's own axes: from the ship's airlock, over the platform and down its steps, to the door.</summary>
    public static readonly Box TubeIn = Box.Of(2.9, 16, -0.3, 3.5, -1.5, 1.5);
    public static readonly Box[] TubeWalls = { Box.Of(2.9, 16, 0, 3.6, -1.62, -1.5), Box.Of(2.9, 16, 0, 3.6, 1.5, 1.62), Box.Of(2.9, 16, 3.5, 3.62, -1.62, 1.62) };
    /// <summary>Where the dockhand waits: on the concourse beside the first bay's door, out of the way of its air.</summary>
    public (D3 at, int room, D3 face) Dockside() { var b = Berths[0]; return (b.Place(new D3(17.3, 0, -3.0)), Doors.First(d => d.B == b.Room).A, b.OutDir(new D3(0, 0, 1))); }
    /// <summary>Simple outlines of the ships that call, for other ships to bump into. The first is the Kestrel's.</summary>
    public static readonly Box[][] Outline = { new[] { Box.Of(-2.95, 2.95, -0.55, 2.95, -9.95, 12.55), Box.Of(-5.4, 5.4, 0.1, 2.1, 4.6, 13) }, new[] { Box.Of(-2.95, 2.95, -0.7, 5.4, -12.2, 14.2), Box.Of(-5.6, 5.6, 0.2, 4.2, 3.4, 13.6), Box.Of(-5.2, 5.2, 0.4, 3.8, -11, -3.2) } };
}

public partial class World
{
    // ---------------------------------------------------------------- which ship, which bay
    public const double LowerTime = 14, RaiseTime = 12, Glide = 45; const double ClearFor = 900, IdleBefore = 600;
    public BerthDef BayOf(Ship s) => DefOf(Site(s.DockedAt)!) is var d ? d.Berths[Math.Clamp(s.Bay, 0, d.Berths.Count - 1)] : null!;
    /// <summary>The docked ship a point in the station is in or right beside.</summary>
    public Ship? Beside(string frame, D3 at) { if (Site(frame)?.Def != "station") return null; foreach (var s in Ships) if (s.Dock == DockState.Docked && s.DockedAt == frame && !s.Destroyed && s.Def.Envelope.Grow(5).Has(BayOf(s).In(at))) return s; return null; }
    public Ship? Beside(Player p) => Beside(p.Frame, p.Pos);
    public Ship? InBay(string st, int i) { foreach (var s in Ships) if (!s.Destroyed && s.Bay == i && (s.DockedAt == st && s.Dock is not (DockState.Free or DockState.Stored) || s.Cleared && s.ClearedBy == st && s.Dock == DockState.Free)) return s; return null; }
    public Trader? CallerIn(string st, int i) { foreach (var t in Econ.Traders) if (t.Port == st && t.Bay == i && t.Call != Visit.Away) return t; return null; }
    public bool BayFree(string st, int i) => InBay(st, i) == null && CallerIn(st, i) == null;
    public IEnumerable<int> FreeBays(string st) { int n = DefOf(Site(st)!).Berths.Count; for (int i = 0; i < n; i++) if (BayFree(st, i)) yield return i; }
    int FirstFree(string st) { foreach (var i in FreeBays(st)) return i; return -1; }
    public List<Ship> Queue(string st) => Ships.Where(s => !s.Destroyed && s.Queued == st).OrderBy(s => s.QueuedAt).ToList();

    void ToShipFrame(Player p, Ship s) { var b = BayOf(s); p.Frame = s.Id; p.Pos = b.In(p.Pos); Turned(p, b, true); }
    void ToStationFrame(Player p, Ship s) { var b = BayOf(s); p.Frame = s.DockedAt; p.Pos = b.Out(p.Pos); Turned(p, b, false); }
    static void Turned(Player p, BerthDef b, bool inward) { if (b.Turn == 0) return; p.Vel = inward ? b.InDir(p.Vel) : b.OutDir(p.Vel); p.Up = inward ? b.InDir(p.Up) : b.OutDir(p.Up); p.Rot = ((inward ? b.Rot.Inv() : b.Rot) * p.Rot).Norm(); }
    /// <summary>Puts somebody at a spot in a ship, measured in the ship's axes, whether it is docked or not.</summary>
    /// <summary>On the stool in front of a ship's computer desk, facing it, rather than wherever the player stood when they reached for the keys. The stool stands <see cref="StoolOut"/> out from the middle of the desk's front in every hull.</summary>
    void SitAtTerminal(Player p, Ship s, Fixture fx)
    {
        var b = fx.Box; var n = fx.Face; var c = (b.Min + b.Max) * 0.5; double ext = Math.Abs(n.X) * (b.Max.X - b.Min.X) / 2 + Math.Abs(n.Z) * (b.Max.Z - b.Min.Z) / 2;
        PutAboard(p, s, new D3(c.X, b.Min.Y, c.Z) + n * (ext + StoolOut), Quat.Look(-n, D3.Up)); p.Vel = D3.Zero; p.Pitch = -0.1; p.Crouched = false;
    }
    public const double StoolOut = 0.24;
    /// <summary>Getting up from the stool: a step back from the desk, clear of it, so the body is not left standing inside the desk's front.</summary>
    void StandFromTerminal(Player p)
    {
        if (Ship_(p.TermAt) is not { } s || !p.Walking || s.Def.Fixtures.FirstOrDefault(f => f.Id == "term" + p.TermIdx) is not { Kind: Fx.Terminal } fx) return; bool docked = p.Frame != s.Id; if (docked && !(s.Dock == DockState.Docked && p.Frame == s.DockedAt)) return;
        var b = fx.Box; var n = fx.Face; var c = (b.Min + b.Max) * 0.5; double ext = Math.Abs(n.X) * (b.Max.X - b.Min.X) / 2 + Math.Abs(n.Z) * (b.Max.Z - b.Min.Z) / 2;
        foreach (var d in new[] { 0.62, 0.75, 0.9, 0.5 }) { var at = new D3(c.X, b.Min.Y, c.Z) + n * (ext + d); var q = docked ? BayOf(s).Out(at) : at; GatherAt(p.Frame, q, 2); if (!Blocked(Body(q + new D3(0, 0.06, 0), D3.Up, 1.7))) { p.Pos = q; p.Vel = D3.Zero; return; } }
    }
    void PutAboard(Player p, Ship s, D3 at, Quat rot) { p.Pos = at; p.Rot = rot; p.Up = D3.Up; p.Frame = s.Id; if (s.Dock == DockState.Docked) ToStationFrame(p, s); }
    void PutAboard(Player p, Ship s, D3 at) { p.Pos = at; p.Rot = Quat.Identity; p.Up = D3.Up; p.Frame = s.Id; if (s.Dock == DockState.Docked) ToStationFrame(p, s); }

    // ---------------------------------------------------------------- landing clearance
    public void RequestDock(Ship s)
    {
        if (Mirror || Hailed(s)) return;
        var st = Site(s.Target); if (st?.Def != "station") st = Nearest(s.Pos, DockRange); if (st?.Def != "station") { Say(s, "No station in range"); return; }
        if ((SiteNow[st.Id].pos - s.Pos).Length > DockRange) { Say(s, $"Too far from {st.Name}. Clearance is given within {DockRange / 1000:0} km"); return; }
        if (Barred(Who(s.Owner), st) is { } no) { if (!Recent(s.Id + "barred", 20)) Say(s, no); return; }
        if (s.Cleared && s.ClearedBy == st.Id) return; s.Cleared = false; if (s.Queued == st.Id) return; s.Queued = st.Id; s.QueuedAt = Now; Assign(st.Id);
        if (!s.Cleared) Say(s, $"{st.Name} control: every berth is taken. You are number {Queue(st.Id).FindIndex(x => x == s) + 1} in the queue. Hold outside.");
    }
    /// <summary>Gives free bays to whoever has waited longest.</summary>
    void Assign(string st)
    {
        foreach (var s in Queue(st))
        {
            int i = FirstFree(st); if (i < 0) return; s.Bay = i; s.Queued = ""; var d = DefOf(Site(st)!);
            if (s.Dock == DockState.Stored) { s.Dock = DockState.Recall; s.DockT = 0; if (Who(s.Owner) is { } o) Tell(o, $"{s.Name} is coming up from storage to {d.Berths[i].Name.ToLower()}"); }
            else { s.Cleared = true; s.ClearedBy = st; s.ClearedAt = Now; Say(s, $"{Site(st)!.Name} control: cleared for {d.Berths[i].Name.ToLower()}. Set down gently."); }
        }
    }
    /// <summary>Once a second: who waits, who has waited too long, who has to make room.</summary>
    void Harbour()
    {
        foreach (var s in Ships)
        {
            if (s.Destroyed) continue;
            if (s.Dock == DockState.Free && (s.Cleared || s.Queued != ""))
            {
                var id = s.Cleared ? s.ClearedBy : s.Queued; if (Site(id) is not { } st || s.Super == Sc.On || s.Target != "" && s.Target != id || (SiteNow[id].pos - s.Pos).Length > DockRange * 1.2) { s.Cleared = false; s.Queued = ""; }
                else if (s.Cleared && Now - s.ClearedAt > ClearFor) { s.Cleared = false; Say(s, $"{st.Name} control: your clearance has lapsed. Ask again when you are ready to land."); }
            }
            if (s.Dock == DockState.Docked) { var o = Who(s.Owner); if (o is { Online: true } && StationOf(o) == s.DockedAt || People.Any(p => RoomOf(p).ship == s)) s.SeenAt = Now; }
        }
        Each(Berth);
    }
    /// <summary>The stations of the system being worked on: queues, guests asked to leave, idle ships sent below.</summary>
    void Berth()
    {
        foreach (var st in Sys.Sites)
        {
            if (st.Def != "station") continue; var q = Queue(st.Id); if (q.Count == 0) continue; Assign(st.Id); if ((q = Queue(st.Id)).Count == 0) continue;
            if (Econ.Traders.Any(t => t.Port == st.Id && t.Call is Visit.Raising) || Ships.Any(s => s.DockedAt == st.Id && s.Dock == DockState.Raising)) continue;   // somebody is already leaving
            if (Econ.Traders.Where(t => t.Port == st.Id && t.Call == Visit.Berthed).MinBy(t => t.Leaves) is { } guest) { guest.Call = Visit.Raising; guest.CallT = Now; continue; }
            // a ship nobody is using goes below. One with anybody aboard is never moved.
            var idle = Ships.Where(s => s.Dock == DockState.Docked && s.DockedAt == st.Id && Now - s.SeenAt > IdleBefore && !People.Any(p => Beside(p) == s || p.Frame == s.Id)).MinBy(s => s.SeenAt); if (idle != null) Stow(idle);
        }
    }
    void Stow(Ship s) { s.DoorOpen[s.Def.LockOut] = false; s.Dock = DockState.Raising; s.DockT = 0; s.ToStore = true; if (Who(s.Owner) is { } o) Tell(o, $"{Site(s.DockedAt)!.Name} has moved {s.Name} to storage. Call it back from the berth desk there"); }
    /// <summary>Asks for a stored ship back.</summary>
    void CallUp(Player p, string sid, string id = "") { var s = Ships.FirstOrDefault(x => x.Owner == p.Id && !x.Destroyed && x.Dock == DockState.Stored && x.DockedAt == sid && (id == "" || x.Id == id)); if (s == null || s.Queued != "") return; s.Queued = sid; s.QueuedAt = Now; Assign(sid); if (s.Dock == DockState.Stored) Tell(p, $"Every berth is taken. {s.Name} is number {Queue(sid).IndexOf(s) + 1} in the queue"); }
    /// <summary>Most ships one player may own at once.</summary>
    public const int FleetMax = 4;
    /// <summary>Buys a new hull at a station's shipyard. Only once the loan is paid off. The ship you were using, if it is in a bay here and nobody is aboard, goes below to storage; the new one comes up in its place and is the one you use from now on.</summary>
    void BuyShip(Player p, string sid, string hull, Func<int, bool> pay)
    {
        var h = HullDef.All.FirstOrDefault(x => x.Id == hull && x.Price > 0); if (h == null) return;
        if (p.Loan.Debt > 0) { Tell(p, $"Tessaract Shipworks sells new hulls only to clear accounts. Settle with {p.Loan.Lender} first"); return; }
        if (Fleet(p).Count() >= FleetMax) { Tell(p, $"The registry allows one captain {FleetMax} hulls. Sell or scrap one first"); return; }
        if (!pay(h.Price)) return;
        var s = Ship.New($"ship{_nextShip++}", h.Name, h.Id); s.Paid = h.Price; s.Owner = p.Id; s.Target = sid; s.Cargo["drill"] = 1; s.Cargo["patch"] = 1; Ships.Add(s); Leave_(p, sid); Moor(s, sid); p.Flies = s.Id; s.Note(Now, $"Bought new from Tessaract Shipworks at {Site(sid)!.Name}");
        Tell(p, s.Dock == DockState.Docked ? $"Your {h.Name} is in {BayOf(s).Name.ToLower()}" : $"Your {h.Name} is in storage below. Ask for it at the berth desk");
    }
    /// <summary>Switches to another of your ships kept at this station. The one you were using goes below if it is in a bay here with nobody aboard.</summary>
    void TakeOut(Player p, string sid, string id)
    {
        var s = Fleet(p).FirstOrDefault(x => x.Id == id && x.DockedAt == sid && x.Dock != DockState.Free); if (s == null || s.Id == Mine(p)?.Id) return; Leave_(p, sid); p.Flies = s.Id;
        if (s.Dock == DockState.Stored) CallUp(p, sid, s.Id); else Tell(p, $"{s.Name} is in {BayOf(s).Name.ToLower()}");
    }
    /// <summary>Sends the ship a player was using below, if it is in a bay at this station and empty.</summary>
    void Leave_(Player p, string sid) { if (Mine(p) is { Dock: DockState.Docked } old && old.DockedAt == sid && !People.Any(q => q.Frame == old.Id || RoomOf(q).ship == old)) Stow(old); }
    /// <summary>The player's own ship at the station they are in, if it is in a bay: the one they stand in, or the one they use, or any other of theirs.</summary>
    public Ship? ShipAt(Player p) { var st = StationOf(p); return st == null ? null : RoomOf(p).ship is { Dock: DockState.Docked } r && r.Owner == p.Id ? r : Mine(p) is { Dock: DockState.Docked } m && m.DockedAt == st ? m : Ships.FirstOrDefault(s => s.Owner == p.Id && !s.Destroyed && s.Dock == DockState.Docked && s.DockedAt == st); }
    /// <summary>The ship a player is using now, whichever station or stretch of space it is in.</summary>
    public Ship? Mine(Player p) => Ships.FirstOrDefault(s => s.Id == p.Flies && s.Owner == p.Id && !s.Destroyed) ?? Ships.FirstOrDefault(s => s.Owner == p.Id && !s.Destroyed);
    /// <summary>Every ship a player owns that is still in one piece.</summary>
    public IEnumerable<Ship> Fleet(Player p) => Ships.Where(s => s.Owner == p.Id && !s.Destroyed);
    /// <summary>Puts a ship straight into a bay. With none free a trader has to leave at once; with none of those either, it goes to storage.</summary>
    void Moor(Ship s, string sid, int bay = -1)
    {
        s.Cleared = false; s.Queued = ""; s.DockedAt = ""; s.Dock = DockState.Free; s.Landed = false; s.Bay = -1; s.SysId = StarSystem.SystemOf(sid); s.Jumping = 0; if (bay < 0 || !BayFree(sid, bay)) bay = FirstFree(sid);
        if (bay < 0 && Econ.Traders.Where(t => t.Port == sid && t.Call != Visit.Away).MinBy(t => t.Leaves) is { } guest) { bay = guest.Bay; guest.Call = Visit.Away; guest.Bay = -1; }
        s.Dock = bay < 0 ? DockState.Stored : DockState.Docked; s.BayP = 1; s.Tube = DefOf(Site(sid)!).Tubes ? 1 : 0; s.Venting = s.Held = false; s.DockedAt = sid; s.Bay = bay; s.SeenAt = Now; s.Super = Sc.Off; s.Autopilot = 0; s.AngVel = D3.Zero; s.Vel = SiteNow[sid].vel; Seat(s); foreach (var b in s.Breakers) b.Closed = true;
        foreach (var p in Players.Where(p => p.Frame == s.Id).ToList()) if (bay >= 0) ToStationFrame(p, s); else { p.Frame = sid; p.Seated = p.Asleep = p.AtTerminal = false; p.Pos = DefOf(Site(sid)!).Clinic; p.Rot = Quat.Identity; p.Up = D3.Up; p.Walking = true; }   // a full station takes the ship below and lets its people out first
    }
    void Seat(Ship s) { if (s.Dock == DockState.Docked) { var b = BayOf(s); var sr = SiteRot(Site(s.DockedAt)!); s.Pos = SiteNow[s.DockedAt].pos + sr * b.Ship; s.Rot = sr * b.Rot; } else s.Pos = SiteNow[s.DockedAt].pos; }

    // ---------------------------------------------------------------- traders in port
    /// <summary>Where a trader should be now: at the place it is loading, or the place it is about to reach.</summary>
    string PortOf(Trader t) => Now >= t.Eta - Glide ? t.To : Now < t.Leaves ? t.From : "";
    /// <summary>Moves trader ships through their visits. After a jump in time they are simply found where they belong.</summary>
    void Traffic(bool jump = false)
    {
        foreach (var t in Econ.Traders)
        {
            var port = PortOf(t);
            if (jump) { t.Call = Visit.Away; t.Bay = -1; if (port != "" && Book(t, port)) t.Call = Visit.Berthed; continue; }
            switch (t.Call)
            {
                case Visit.Away: if (port != "" && (Now < t.Eta || t.Leaves - Now > 240) && Book(t, port)) { t.Call = Visit.Inbound; t.CallT = Now; t.Wait = 0; } break;
                case Visit.Inbound: GiveWay(t); if (Along(t, Now) > Glide) { t.Call = Visit.Lowering; t.CallT = Now; } break;
                case Visit.Lowering: if (Now - t.CallT > LowerTime) { t.Call = Visit.Berthed; t.CallT = Now; } break;
                case Visit.Berthed: if (port != t.Port && Now - t.CallT > 60 && !InTheWay(t, Visit.Outbound, 0, 20)) { t.Call = Visit.Raising; t.CallT = Now; } break;
                case Visit.Raising: if (Now - t.CallT > RaiseTime) { t.Call = Visit.Outbound; t.CallT = Now; t.Wait = 0; } break;
                case Visit.Outbound: GiveWay(t); if (Along(t, Now) > Glide) { t.Call = Visit.Away; t.Bay = -1; } break;
            }
        }
    }
    /// <summary>Traders take any bay, but always leave some for everybody else.</summary>
    bool Book(Trader t, string port)
    {
        var d = DefOf(Site(port)!); if (Queue(port).Count > 0) return false; var free = FreeBays(port).ToList(); if (free.Count <= Math.Max(1, d.Berths.Count / 4)) return false;
        t.Port = port; t.Bay = free[(int)(Rng.Hash(Seed, t.Name + t.Eta.ToString("0")) % (ulong)free.Count)]; return true;
    }
    static double Ease(double x) { x = Math.Clamp(x, 0, 1); return x * x * (3 - 2 * x); }
    /// <summary>Seconds a trader giving way takes to lose its speed (and to find it again), how far ahead along its path it looks for a ship in a column, and the longest it waits for one.</summary>
    const double HoldTau = 1.5, HoldLook = 9, HoldMax = 120;
    /// <summary>How far along its path in or out a trader is, in seconds of an unhindered run: the clock, but for the time spent giving way. A function of the time, so every copy draws the same smooth stop.</summary>
    public static double Along(Trader t, double now)
    {
        if (t.Wait == 0 || t.Call is not (Visit.Inbound or Visit.Outbound)) return now - t.CallT; double x = Math.Max(0, now - t.WaitT), ease = HoldTau * (1 - DMath.Exp(-x / HoldTau)); return t.WaitAt + (t.Wait == 1 ? ease : x - ease);
    }
    /// <summary>Stops a trader short of a ship going down to its bay or coming up out of it, and sends it on once that is clear.</summary>
    void GiveWay(Trader t)
    {
        double at = Along(t, Now); if (t.Wait == 2 && Now - t.WaitT > HoldTau * 6) { t.Wait = 0; t.CallT = Now - at; } if ((_scan + t.Bay) % 10 != 0 || t.Wait == 1 && Now - t.WaitT < HoldTau * 4) return;   /* a stop is finished before the next thought */
        bool blocked = InTheWay(t, t.Call, at, t.Wait == 1 ? HoldLook + 3 : HoldLook); if (t.Wait != 1 && blocked && t.Wait == 0) { t.Wait = 1; t.WaitT = Now; t.WaitAt = at; } else if (t.Wait == 1 && (!blocked || Now - t.WaitT > HoldMax)) { t.Wait = 2; t.WaitT = Now; t.WaitAt = at; }
    }
    /// <summary>Whether a trader's path, from so many seconds along it and for so many more, comes within a few metres of a ship in its bay's column or of the rest of that column. Not if it is already there: then the way out is onward.</summary>
    bool InTheWay(Trader t, Visit leg, double from, double ahead)
    {
        if (Site(t.Port) is not { } st) return false; var d = DefOf(st); var (c, _) = SiteNow[st.Id]; var inv = SiteRot(st).Inv(); var shape = StructureDef.Outline[t.Hull]; var b = d.Berths[t.Bay];
        foreach (var s in Ships)
        {
            if (s.Destroyed || s.Bay < 0 || s.Bay >= d.Berths.Count || s.Bay == t.Bay || s.Super != Sc.Off) continue; var pad = d.Berths[s.Bay].Pad; var lp = inv * (s.Pos - c); double lo, hi; var rot = d.Berths[s.Bay].Rot;
            if (s.Dock == DockState.Free) { if (!s.Cleared || s.ClearedBy != st.Id || lp.Y - pad.Y is < -3 or > 260 || new D3(lp.X - pad.X, 0, lp.Z - pad.Z).Length > 12) continue; lo = pad.Y; hi = lp.Y; } else if (s.DockedAt == st.Id && s.Dock is DockState.Lowering or DockState.Raising) { lo = pad.Y; hi = pad.Y + (s.Dock == DockState.Raising ? 60 : 0); } else continue;
            bool Near(double a) { var (p, r) = Path(b, leg, a); var ri = r.Inv(); for (double y = lo; ; y = Math.Min(hi, y + 4)) { foreach (var (hp, hr) in s.H.Spheres) { var q = ri * (new D3(pad.X, y, pad.Z) + rot * hp - p); foreach (var x in shape) if ((q - x.Closest(q)).Length < hr + 5) return true; } if (y >= hi) return false; } }
            if (Near(from)) continue; for (double a = from + 0.5; a <= Math.Min(Glide, from + ahead); a += 0.5) if (Near(a)) return true;
        }
        return false;
    }
    /// <summary>A trader's ship in the station's axes at a given moment, for drawing and for bumping into.</summary>
    public (D3 pos, Quat rot) CallerPose(Trader t, double now)
    {
        var b = DefOf(Site(t.Port)!).Berths[t.Bay]; double s = now - t.CallT; if (t.Call is Visit.Inbound or Visit.Outbound) return Path(b, t.Call, Along(t, now));
        switch (t.Call)
        {
            case Visit.Lowering: return (b.Ship + D3.Up * (StructureDef.ShaftDrop * (1 - Ease(s / LowerTime))), b.Rot);
            case Visit.Raising: return (b.Ship + D3.Up * (StructureDef.ShaftDrop * Ease(s / RaiseTime)), b.Rot);
            default: return (b.Ship, b.Rot);
        }
    }
    /// <summary>A trader's way in to its pad or out from it, so many seconds along.</summary>
    static (D3 pos, Quat rot) Path(BerthDef b, Visit leg, double s)
    {
        var nose = b.Rot * D3.Forward; switch (leg)
        {
            case Visit.Inbound: { double left = Math.Clamp(1 - s / Glide, 0, 1), up = 170 * Math.Min(1, left * 2.2) * Math.Min(1, left * 2.2), far = Math.Max(0, left - 0.36); return (b.Pad + D3.Up * up + (D3.Up * 0.55 - nose) * (far * far * 5200), b.Rot); }
            case Visit.Outbound: { double k = Math.Clamp(s / Glide, 0, 1), far = Math.Max(0, k - 0.3); return (b.Pad + D3.Up * (200 * Math.Min(1, k * 2.4) * Math.Min(1, k * 2.4)) + (D3.Up * 0.35 + nose) * (far * far * 9000), b.Rot); }
            default: return (b.Pad, b.Rot);
        }
    }
    /// <summary>Pushes anybody in the bay off the lift plate while a ship is coming down on them.</summary>
    void ClearPlate(Player p)
    {
        if (!p.Walking || Site(p.Frame) is not { Def: "station" } st) return; var d = DefOf(st);
        for (int i = 0; i < d.Berths.Count; i++)
        {
            var b = d.Berths[i]; var q = b.Bay(p.Pos); if (Math.Abs(q.X) > 7.4 || Math.Abs(q.Z - 1) > 15 || q.Y is < -1 or > 2) continue;
            double h = InBay(st.Id, i) is { Dock: DockState.Lowering } s ? StructureDef.ShaftDrop * (1 - Ease(s.DockT / LowerTime)) : CallerIn(st.Id, i) is { Call: Visit.Lowering } t ? StructureDef.ShaftDrop * (1 - Ease((Now - t.CallT) / LowerTime)) : 99; if (h > 9) return;
            GatherAll(p, 2); var to = p.Pos + b.OutDir(new(q.X >= 0 ? 1 : -1, 0, 0)) * (4 * Dt); if (!Blocked(Body(to, p.Up, p.Height))) p.Pos = to; return;
        }
    }
    /// <summary>Ships are solid to each other. The lighter touch: both are pushed apart and the one flying takes the knock.</summary>
    void Bump(Ship s, SiteDef? near)
    {
        void Against(D3 pos, Quat rot, D3 vel, Box[] shape, string what)
        {
            if ((pos - s.Pos).Length > 45) return; double deep = 0; D3 n = D3.Zero, at = D3.Zero; foreach (var (hp, hr) in s.H.Spheres) { var c = rot.Inv() * (s.Pos + s.Rot * hp - pos); foreach (var b in shape) { var v = c - b.Closest(c); var l = v.Length; if (l >= hr) continue; var dir = l > 1e-6 ? v / l : D3.Up; if (hr - l > deep) { deep = hr - l; n = rot * dir; at = hp; } } }
            if (deep <= 0) return; s.Pos += n * deep; double v0 = -(s.Vel - vel).Dot(n); if (v0 <= 0) return; s.Vel += n * (v0 * 1.2); if (v0 > 2.5 && !s.Safe) { s.Impact(at, v0 * v0 / 900, $"struck {what} at {v0:0} m/s", Now, ref _r); Event("crash", s.Id, Math.Min(1, v0 / 25)); }
        }
        foreach (var o in Ships) if (o != s && !o.Destroyed && o.Dock is not (DockState.Stored or DockState.Recall or DockState.Docked) && o.Super != Sc.On) Against(o.Pos, o.Rot, o.Vel, o.H.Outline, o.Name);
        if (near?.Def == "station") foreach (var t in Econ.Traders) if (t.Port == near.Id && t.Call is Visit.Inbound or Visit.Lowering or Visit.Raising or Visit.Outbound) { var (p, r) = CallerPose(t, Now); var sr = SiteRot(near); Against(SiteNext[near.Id].pos + sr * p, sr * r, SiteNext[near.Id].vel, StructureDef.Outline[t.Hull], t.Name); }
    }

    /// <summary>The autopilot gives way near a station: it closes on another ship, or on a trader coming and going, no faster than a touch would be harmless, and edges aside. A ship in its bay's column has right of way and does not call this; ships rising and sinking in their shafts are given way to like any other.
    /// Leaving, it only slows: stepping aside so close to the hull put ships into the station.
    /// Without it two pilots cleared at once flew into each other at thirty metres a second.</summary>
    D3 Traffic(Ship s, D3 want, SiteDef t, bool aside = true)
    {
        var sr = SiteRot(t); var (sp, sv) = SiteNow[t.Id];
        void Give(D3 op, D3 ov, double size)
        {
            var away = s.Pos - op; double d = away.Length; if (d > 160 || d < 1e-3) return; var n = away / d; double gap = d - 14 - size;   // centre to centre, less both ships' reach
            double close = -(want - ov).Dot(n), cap = Math.Max(1.2, gap * 0.22); if (close > cap) want += n * (close - cap);
            if (aside && gap < 25) want += n * (25 - gap) * 0.06;   // and drift apart, so two that meet head on do not stand nose to nose
        }
        bool moved = true; foreach (var o in Ships) { if (o == s) { moved = false; continue; } if (!o.Destroyed && o.Dock is not (DockState.Stored or DockState.Recall or DockState.Docked) && o.Super != Sc.On) Give(moved ? o.Pos - o.Vel * Dt : o.Pos, o.Dock == DockState.Free ? o.Vel - sv : D3.Zero, o.Def.Envelope.Size.Length / 2 + 0.5 is var r && r > 14 ? r : 14); }
        foreach (var tr in Econ.Traders) if (tr.Port == t.Id && tr.Call is Visit.Inbound or Visit.Lowering or Visit.Raising or Visit.Outbound) { var (p0, _) = CallerPose(tr, Now); var (p1, _) = CallerPose(tr, Now + 0.5); Give(sp + sr * p0, sr * (p1 - p0) * 2, tr.Hull == 0 ? 14 : 16); }
        return want;
    }

    /// <summary>For saves made when a station was one bay and a hall: people and things in the old bay go to the same spot in bay 1.</summary>
    void Rebuilt(int from)
    {
        if (from >= 1) return; static bool Old(D3 p) => p.X < 16.2 && Math.Abs(p.Z) < 16.3 && p.Y is > -1 and < 11;
        foreach (var p in Players) if (Site(p.Frame) is { Def: "station" } st && Old(p.Pos)) { var b = DefOf(st).Berths[0]; p.Pos = b.Place(p.Pos); Turned(p, b, false); }
        foreach (var x in Drops) if (Site(x.Frame) is { Def: "station" } st && Old(x.Pos)) x.Pos = DefOf(st).Berths[0].Place(x.Pos);
        foreach (var s in Ships) if (s.Dock != DockState.Free) { s.Bay = 0; s.Rot = BayOf(s).Rot; } else s.Cleared = false;
    }
}
