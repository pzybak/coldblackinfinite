using System.Text.Json.Serialization;
namespace ColdBlack.Sim;

public partial class Player
{
    public string Id = "", Name = ""; [NoNet] public string Frame = "";          // structure this position is measured in
    /// <summary>The ship of theirs they are using now. The others wait in storage. Empty in saves from before anyone could own two: then it is their only one.</summary>
    public string Flies = "";
    /// <summary>The rover they are driving, or empty; and while driving, how far they look round from straight ahead (radians).</summary>
    public string Rides = ""; [NoNet] public double Look;
    [NoNet] public D3 Pos, Vel; [NoNet] public Quat Rot = Quat.Identity; [NoNet] public double Pitch; // walking: Pos is the feet. Floating: Pos is the body's centre.
    /* what their loan officer has still to say, and when the next line comes */ [JsonIgnore] public Queue<string> RadioQ = new(); [JsonIgnore] public double RadioAt; /* false while their game is still loading the world: nothing is said to them until it can be heard */ [JsonIgnore] public bool Listening = true;
    [JsonIgnore] public bool Online = true, Lamp; /* who may come aboard and use their things */ public HashSet<string> Crew = new(); /* proves who they are when they join a server; see net/Identity.cs */ [NoNet] public string Key = ""; public bool Admin; /* when they first came, and when they last left */ public double Joined, Left = -1; public bool God; /* debug mode: takes no damage and has no needs */ [NoNet] public bool Walking, Crouched, Seated, Asleep, SuitOn, Boots, Dead, AtTerminal; public int TermIdx; public string TermAt = ""; [NoNet] public D3 Up = D3.Up;
    public double Oxygen = 100, Food = 82, Water = 74, Warmth = 100; [NoNet] public double Stamina = 100; public double Head = 100, Torso = 100, ArmL = 100, ArmR = 100, LegL = 100, LegR = 100, StimT; [NoNet] public double Blackout;
    public double SuitO2 = 100, SuitBattery = 100, SuitHull = 100; /* the body still wears the suit it died in, though the suit is counted in what it dropped */ public bool DiedSuited; public int Credits = 900; /* what they owe on their ship */ public Loan Loan = new(); /* contracts they have taken */ public List<Contract> Jobs = new(); public Dictionary<string, int> Bag = new(); public Layout Grid = new(); public List<string> Tracked = new(); public HashSet<string> Learned = new(); public string CarriedPlug = "";
    /// <summary>The one big thing in their hands.</summary>
    public Drop? Load;
    public string Cause = ""; public double DeadAt; public int Deaths; /* rounds in the pistol */ public int Mag; [JsonIgnore, Net] public double Reload; [JsonIgnore] public double ShotT; /* the gun is up: for drawing others */ [JsonIgnore] public bool Aiming;
    [JsonIgnore] public D3 Wind; /* how hard escaping air pulls, m/s² */ [JsonIgnore] public double Swept; /* seconds until the feet find the deck again */ [JsonIgnore] public MoveInput In = new(); [JsonIgnore] public double Hold; [JsonIgnore] public string HoldId = ""; [JsonIgnore] public bool AltWas, HoldDone, Thrusting, Near; [JsonIgnore, Net] public bool Charging; [JsonIgnore, Net] public double Env; [JsonIgnore] public int Grounded;
    /// <summary>Which quick slot is in hand, and what that is. Their own side decides, so it changes without waiting for a server.</summary>
    [NoNet] public int Slot = -1; /* -1: nothing in hand */ [JsonIgnore] public string InHand => Load == null && Slot >= 0 && Slot < Grid.S.Count && Grid.S[Slot] is { } s && Has(s.Id) ? s.Id : "";
    public const double BagMax = 60, Reach = 2.1;
    public double Bulk() => Bag.Sum(b => Items.Get(b.Key).Bulk * b.Value);
    public bool Has(string id, int n = 1) => Bag.GetValueOrDefault(id) >= n;
    public void Give(string id, int n = 1) { var v = Bag.GetValueOrDefault(id) + n; if (v <= 0) Bag.Remove(id); else Bag[id] = v; }
    public bool Fits(string id, int n = 1) => !Items.Get(id).Heavy && Bulk() + Items.Get(id).Bulk * n <= BagMax + 1e-6;
    [JsonIgnore] public double Legs => Math.Min(1, (LegL + LegR) / 200 + (StimT > 0 ? 0.4 : 0)); [JsonIgnore] public double Arms => Math.Clamp((ArmL + ArmR) / 200 + (StimT > 0 ? 0.4 : 0), 0.25, 1);
    [JsonIgnore] public double MaxStamina => StimT > 0 ? 100 : 35 + 0.65 * Torso; [JsonIgnore] public bool Crawling => LegL <= 0 && LegR <= 0 && StimT <= 0;
    [JsonIgnore] public double Height => Crawling ? 0.7 : Crouched ? 1.15 : 1.75;
    [JsonIgnore] public D3 Eye => Rides != "" ? Pos + Rot * VehicleDef.OfId(Rides).Eye : Walking ? Pos + Up * (Seated || AtSensors ? 1.18 : Height - 0.13) : Pos; [JsonIgnore] public Quat View => Rides != "" ? Rot * Quat.Axis(D3.Up, Look) * Quat.Axis(D3.Right, Pitch) : Rot * Quat.Axis(D3.Right, Pitch);
}
/// <summary>One frame of controls. Axes are -1..1, look deltas are radians.</summary>
public record struct MoveInput(double X, double Y, double Z, double Roll, double LookX, double LookY, bool Sprint, bool Crouch, bool Jump, bool Use, bool Alt, /* use what is in the hands */ bool Fire = false, /* quick slot to have in hand, 1 to 9; 10 empties the hand; 0 leaves it */ int Pick = 0);

public partial class World
{
    public StructureDef FrameDef(string id) => id.StartsWith("ship") ? Ship_(id)!.Def : IsGround(id) ? PlaceOf(id) is { } pl ? PlaceDef(pl) : StructureDef.Ground : DefOf(Site(id)!);
    public (D3 pos, D3 vel, Quat rot, D3 ang) FramePose(string id) { if (Ship_(id) is { } s) return (s.Pos, s.Vel, s.Rot, s.AngVel); if (IsGround(id)) return Spot(id) is { } g ? GroundPose(g) : (D3.Zero, D3.Zero, Quat.Identity, D3.Zero); var d = Site(id)!; if (d.Ground != "" && Spot(d.Ground) is { } gs) { var gp = GroundPose(gs); return (SiteNow[id].pos, SiteNow[id].vel, gp.rot, gp.ang); } var n = SiteNow[id]; return (n.pos, n.vel, SiteRot(d), D3.Zero); }
    public Ship? Ship_(string id) { foreach (var s in Ships) if (s.Id == id) return s; return null; }   /* no closure: asked many times a tick */
    static bool InEnv(Ship s, D3 p) => s.Def.Envelope.Grow(0.02).Has(p);
    public bool InShipEnvelope(Player p) { var q = p.Pos + p.Up * (p.Walking ? 0.5 : 0); if (p.Frame.StartsWith("ship")) return Ship_(p.Frame) is { } f ? InEnv(f, q) : StructureDef.Kestrel.Envelope.Grow(0.02).Has(q); return Beside(p) is { } s && InEnv(s, BayOf(s).In(q)); }
    /// <summary>Everybody who is in the game now. People who are offline are not in the world at all: nothing sees, moves or hurts them.</summary>
    public IEnumerable<Player> People { get { foreach (var p in Players) if (p.Online) yield return p; } }
    public Player? Who(string id) { foreach (var p in Players) if (p.Id == id) return p; return null; }
    IEnumerable<Player> Aboard(Ship s) => People.Where(p => !p.Dead && p.Frame == s.Id && InShipEnvelope(p));
    /// <summary>The ship the player is standing in, and where in it.</summary>
    public (Ship? ship, int room) RoomOf(Player p)
    {
        var q = p.Pos + p.Up * (p.Walking ? 0.6 : 0); if (Ship_(p.Frame) is { } s) return (s, s.Def.RoomAt(q)); if (Beside(p) is { } b && b.Def.RoomAt(BayOf(b).In(q)) is >= 0 and var r) return (b, r); return (null, -1);
    }
    public bool DoorIsOpen(string frame, int i) => Ship_(frame) is { } s ? s.DoorOpen[i] : LockDoor(frame, i) is { } ld ? ld : GateDoor(frame, i) is { } gd ? gd : FrameDef(frame).Doors[i] is var d && (d.Hole || BayOf(frame, d.B) is { } bay && (FrameDef(frame).Tubes ? TubeAir(frame, bay) : BayAir(frame, bay)) >= 0.98) || Wrecks.FirstOrDefault(w => w.Id == frame) is { VaultOpen: true };
    /// <summary>Which berth of a station a room is, if it is one.</summary>
    public int? BayOf(string frame, int room) { if (Site(frame)?.Def != "station") return null; var bs = DefOf(Site(frame)!).Berths; for (int k = 0; k < bs.Count; k++) if (bs[k].Room == room) return k; return null; }

    readonly List<Box> _near = new();
    /// <summary>Everything solid near a point. A docked ship is gathered through the berth it stands in, so its boxes come out in the station's axes.</summary>
    void Gather(string frame, D3 at, double r, BerthDef? via, bool clear)
    {
        if (clear) _near.Clear(); var def = FrameDef(frame); if (via != null) at = via.In(at); var q = Box.At(at, r * 2, r * 2, r * 2); bool inside = def.Exterior.Count == 0 || def.Envelope.Grow(0.5).Has(at); void Add(in Box b) { if (b.Hits(q)) _near.Add(via?.Out(b) ?? b); }
        foreach (var b in inside ? def.Solids : def.Exterior) Add(b.Box); if (!inside) return;
        if (Ship_(frame) is { Crates.Count: > 0 } cs) { var me = People.Where(x => x.Frame == frame || via != null && x.Frame == cs.DockedAt).Select(x => (x.Walking ? Body(x.Pos, x.Up, 1.75) : Box.At(x.Pos, 0.7, 0.7, 0.7)) is var b && x.Frame == frame ? b : via!.In(b)).ToList(); foreach (var k in cs.Crates) if (!me.Any(m => m.Grow(-1e-4).Hits(k.Box))) Add(k.Box); }  // cargo loaded onto somebody lets them walk out of it
        if (def.Tubes && via == null) for (int k = 0; k < def.Berths.Count; k++) if (InBay(frame, k) is { Dock: DockState.Docked, Tube: >= 1 } ts) foreach (var t in ts.Def.TubeWallsTo) Add(def.Berths[k].Place(t));   // a tube that has reached its ship
        foreach (var b in def.Glass) Add(b.Box); if (def.Patches.Count > 0 && HasDen(frame)) foreach (var b in def.Patches) Add(b);
        for (int i = 0; i < def.Doors.Count; i++) if (!DoorIsOpen(frame, i)) Add(def.Doors[i].Box);
        if (def.Parts.Count > 0) foreach (var f in def.Fixtures) if (f.Kind == Fx.Part && !PartGone(frame, f.Idx)) Add(f.Box);
        foreach (var r0 in RigsAt(frame)) foreach (var b in Solid(r0)) Add(b);
        if (via == null && IsGround(frame)) foreach (var m in Modules) if (m.Frame == frame) foreach (var sb in Solids(m)) Add(sb);
        if (via == null && IsGround(frame) && !_aiming) foreach (var v in Rovers) if (v.Frame == frame && v.Rider == "") foreach (var rb in RoverBoxes(v)) if (rb.Hits(q)) _near.Add(rb);
        foreach (var d in Lying(frame)) if (d.Big != "" && BoxOf(d) is var b && b.Hits(q) && !Underfoot(frame, b, via)) Add(b);
    }
    /// <summary>Whether somebody is already inside a box, so it can be put down on them without holding them fast.</summary>
    bool Underfoot(string frame, Box b, BerthDef? via) { foreach (var p in People) { if (p.Frame != frame && (via == null || Beside(p)?.Id != frame)) continue; var m = p.Walking ? Body(p.Pos, p.Up, 1.75) : Box.At(p.Pos, 0.7, 0.7, 0.7); if ((p.Frame == frame ? m : via!.In(m)).Grow(-1e-4).Hits(b)) return true; } return false; }
    void GatherAt(string frame, D3 at, double r) { Gather(frame, at, r, null, true); if (IsGround(frame)) { OutpostWalls(frame, at, r); CityWalls(frame, at, r); } if (Beside(frame, at) is { } s) Gather(s.Id, at, r, BayOf(s), false); else if (Site(frame) is { Def: "station" } st) Guests(st, at, r); }
    /// <summary>Traders' ships are shut to visitors: just their outlines, on their landing legs.</summary>
    void Guests(SiteDef st, D3 at, double r) { var q = Box.At(at, r * 2, r * 2, r * 2); foreach (var t in Econ.Traders) if (t.Port == st.Id && t.Call == Visit.Berthed && DefOf(st).Berths[t.Bay] is var b && (b.Ship - at).Length < 20) foreach (var x in StructureDef.Outline[t.Hull]) if (b.Out(x) is var o && o.Hits(q)) _near.Add(o); }
    void GatherAll(Player p, double r) { GatherAt(p.Frame, p.Pos, r); foreach (var b in Pinching(p)) _near.Remove(b); }
    /// <summary>Shut doors with the player standing in them.</summary>
    List<Box> Pinching(Player p)
    {
        var me = (p.Walking ? Body(p.Pos, p.Up, p.Height) : Box.At(p.Pos, 0.7, 0.7, 0.7)).Grow(-1e-3); var l = new List<Box>(); void In(string frame, BerthDef? via) { var def = FrameDef(frame); for (int i = 0; i < def.Doors.Count; i++) if ((via?.Out(def.Doors[i].Box) ?? def.Doors[i].Box) is var b && b.Hits(me) && !DoorIsOpen(frame, i)) l.Add(b); }
        In(p.Frame, null); if (Beside(p) is { } s) In(s.Id, BayOf(s)); return l;
    }
    /// <summary>A door closing on somebody pushes them out to the side they are nearer.</summary>
    void Nudge(Player p, double dt)
    {
        foreach (var b in Pinching(p)) { int ax = b.Size.X < b.Size.Z ? 0 : 2; double side = p.Pos[ax] >= b.Center[ax] ? 1 : -1; p.Pos = p.Pos.With(ax, p.Pos[ax] + side * 2.5 * dt); if (p.Vel[ax] * side < 0) p.Vel = p.Vel.With(ax, 0); }
    }
    /// <summary>Moves somebody out of furniture that was not there when they saved.</summary>
    void Unstick(Player p)
    {
        if (p.Seated || p.Dead) return; if (Site(p.Frame) is { Def: "station" } st0) { Rehouse(p, DefOf(st0)); return; } if (Site(p.Frame) is { Def: "wreck" }) { if (Blocked(Box.At(p.Pos, 0.5, 0.5, 0.5))) p.Pos = new(14, 2, 6); return; } if (Ship_(p.Frame) is not { } s) return; GatherAll(p, 2.5); if (!Blocked((p.Walking ? Body(p.Pos, p.Up, p.Height) : Box.At(p.Pos, 0.5, 0.5, 0.5)).Grow(-0.03))) return;
        int room = s.Def.RoomAt(p.Pos + new D3(0, p.Walking ? 0.5 : 0, 0)); if (room < 0 || s.Def.Standing(room) is not { Count: > 0 } st) return; var at = st.MinBy(q => (q - p.Pos).With(1, 0).LengthSq); p.Pos = at + new D3(0, p.Walking ? 0.02 : 1.0, 0); p.Vel = D3.Zero;
    }
    /// <summary>The same for a station whose layout has changed since: the nearest clear floor, or the clinic if where they stood is no longer a room.</summary>
    void Rehouse(Player p, StructureDef d)
    {
        bool Clear(D3 q) { GatherAt(p.Frame, q, 2.5); return !Blocked(Body(q, D3.Up, 1.75).Grow(-0.03)); }
        bool Aboard(D3 q) => Beside(p.Frame, q) is { } b && b.Def.RoomAt(BayOf(b).In(q) + new D3(0, 0.5, 0)) >= 0;
        bool Floor(D3 q) => Blocked(Box.At(q - new D3(0, 0.15, 0), 0.3, 0.3, 0.3)); bool In(D3 q) => d.RoomAt(q + new D3(0, 0.5, 0)) >= 0;
        if (!d.Envelope.Has(p.Pos) || !p.Walking || Aboard(p.Pos)) return; if (In(p.Pos) && Clear(p.Pos)) return;
        for (double r = 0.25; In(p.Pos) && r < 8; r += 0.25) for (int i = 0; i < 24; i++) { double a = Math.Tau * i / 24; var q = p.Pos + new D3(DMath.Cos(a) * r, 0, DMath.Sin(a) * r); if (In(q) && !Aboard(q) && Clear(q) && Floor(q)) { p.Pos = q; p.Vel = D3.Zero; return; } }
        p.Pos = d.Clinic; p.Vel = D3.Zero; p.Rot = Quat.Axis(D3.Up, d.ClinicYaw); p.Pitch = 0;
    }
    static Box Body(D3 feet, D3 up, double h) { const double w = 0.28; var a = feet + up * 0.02; var b = feet + up * h; var side = new D3(up.X != 0 ? 0 : w, up.Y != 0 ? 0 : w, up.Z != 0 ? 0 : w); return new(new D3(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Min(a.Z, b.Z)) - side, new D3(Math.Max(a.X, b.X), Math.Max(a.Y, b.Y), Math.Max(a.Z, b.Z)) + side); }
    bool Blocked(in Box b) { foreach (var n in _near) if (n.Hits(b)) return true; return false; }

    public bool InStation(Player p) => Site(p.Frame) is { Def: "station" } s && DefOf(s).Envelope.Has(p.Pos);
    public bool SuitWorks(Player p) => p.SuitOn && p.SuitHull > 0;
    /// <summary>True if the spot has breathable pressure. Fills in ambient temperature.</summary>
    public bool Breathable(Player p, out double pressure, out double temp)
    {
        var (s, room) = RoomOf(p); if (s != null && room >= 0) { pressure = s.P(room); temp = s.Rooms[room].Temp; return s.Good(room) > 0.45; }   // pressure is all the gas; only the part that is not foul outside air keeps somebody alive
        if (DenAirAt(p) is >= 0 and var den) { pressure = den; temp = 14; return den > 0.45; }
        if (OutpostAir(p) is { } oa) { pressure = oa; temp = oa > 0.5 ? 18 : OutsideTemp(p); return pressure > 0.45; }
        if (HabAir(p) is var (hp, hok, ht)) { pressure = hp; temp = ht; return hok; }   // in a base's hab
        if (SealedAir(p)) { pressure = 1; temp = 19; return true; }   // under a sealed city's glass
        if (InStation(p)) { pressure = BayOf(p.Frame, DefOf(Site(p.Frame)!).RoomAt(p.Pos)) is { } bay ? DefOf(Site(p.Frame)!) is { Tubes: true } td && td.Berths[bay].Place(InBay(p.Frame, bay)?.Def.TubeTo ?? StructureDef.TubeIn).Has(p.Pos) ? TubeAir(p.Frame, bay) : BayAir(p.Frame, bay) : 1; temp = 19 - 60 * (1 - pressure); return pressure > 0.45; }   // a bay is only as full as its pumps have made it
        temp = OutsideTemp(p); if (GroundBody(p.Frame) is >= 0 and var gb) { pressure = Sys.Bodies[gb].SurfaceP / 101325; return Air.Fit(Sys.Bodies[gb]); } pressure = 0; return false;
    }

    /// <summary>The pull of air rushing through doorways. It follows the air that really moves, so a full ship emptying through the airlock pulls far harder than the airlock alone.</summary>
    D3 Draught(Player p)
    {
        if (Ship_(p.Frame) is not { Dock: DockState.Free } s) return DenDraught(p); int room = RoomOf(p).room; var at = p.Walking ? p.Pos + p.Up * 0.9 : p.Pos; var sum = D3.Zero;
        for (int i = 0; i < s.Def.Doors.Count; i++)
        {
            double q = s.Flow[i]; var d = s.Def.Doors[i]; if (Math.Abs(q) < 0.5 || room != d.A && room != d.B) continue; var c = d.Box.Center; var rel = at - c; double l = rel.Length; if (room < 0 && l > 5) continue;
            var from = s.Def.Rooms[d.A].Box.Center; var n = d.Box.Size.X < d.Box.Size.Z ? new D3(Math.Sign(c.X - from.X), 0, 0) : new D3(0, 0, Math.Sign(c.Z - from.Z)); n *= Math.Sign(q);
            sum += (rel.Dot(n) < -0.35 ? (c + n * 0.4 - at).Norm() : n) * (Math.Abs(q) * (p.SuitOn ? 0.9 : 1.35) / (1 + l * l / 3.2));  // towards the opening, then straight out of it
        }
        return sum.ClampLen(60);
    }
    void Move(Player p, double dt)
    {
        p.Wind = p.Dead || p.Seated ? D3.Zero : Draught(p); double pull = p.Wind.Length; p.Swept = Math.Max(0, p.Swept - dt); if (pull > 2 && !Mirror) p.Asleep = false;
        if (pull > (p.Boots && p.SuitOn ? 30 : 7)) { p.Swept = 0.5; p.AtTerminal = false; }  // a person can brace against a little; magnetic boots hold against an airlock, not against a whole ship
        p.Thrusting = false; var i = p.In; if (p.Dead || p.Asleep) return; if (p.Blackout > 0) { p.Blackout -= dt; i = new(); }
        if (p.Rides != "") { Drive(p, i, dt); return; }
        var (ship, room) = RoomOf(p); bool grav = ship != null ? ship.Heavy(room) || room < 0 && ship.Dock == DockState.Docked : InStation(p);   /* past a docked ship's outer door but not yet out of her envelope is the station's dock, with its weight: without it the floor went from under the feet for a tick at the lock's sill, and the eye jumped */ int gb = GroundBody(p.Frame); if (gb >= 0) grav = true;   /* on a body's ground, in a landed ship or out of it, there is weight everywhere */
        if (gb < 0 && Site(p.Frame) is { Ground: not "" } gst) { gb = GroundOf(gst); grav = true; } double gee = gb < 0 || ship != null && room >= 0 && ship.GravityOn ? 9.81 : GroundG(gb);
        if (p.Seated)
        {
            p.Pitch = Math.Clamp(p.Pitch + i.LookY, -1.2, 1.2); p.Walking = true; return;
        }
        if (p.AtTerminal || p.AtSensors) { i.X = i.Y = i.Z = i.LookX = i.LookY = i.Roll = 0; i.Jump = i.Crouch = i.Sprint = false; }
        Nudge(p, dt); double lr = p.Walking ? 0.95 : 0.8; GatherAll(p, 4);
        bool wasWalking = p.Walking; bool stick = false; D3 up = D3.Up;
        if (grav) stick = true;
        else if (p.Boots && p.SuitOn)
        {   // magnetic boots hold to any deck, wall or hull the feet are near
            if (p.Walking) { var feet = Body(p.Pos - p.Up * 0.25, p.Up, 0.3); stick = Blocked(feet); up = p.Up; }
            if (!stick)
            {
                double best = p.Walking ? 1.4 : 1.15; D3 n = D3.Zero; var c = p.Walking ? p.Pos + p.Up * 0.9 : p.Pos; foreach (var b in _near) { var d = c - b.Closest(c); if (d.Length < best && d.Length > 1e-4) { best = d.Length; n = d; } }
                if (n.Length > 0) { int ax = Math.Abs(n.X) > Math.Abs(n.Y) ? Math.Abs(n.X) > Math.Abs(n.Z) ? 0 : 2 : Math.Abs(n.Y) > Math.Abs(n.Z) ? 1 : 2; up = D3.Zero.With(ax, Math.Sign(n[ax])); stick = true; }
            }
        }
        if (p.Swept > 0) stick = false;
        if (stick && (!p.Walking || !up.Equals(p.Up)))
        {   // stand up on the new surface
            var c = p.Walking ? p.Pos + p.Up * 0.9 : p.Pos; var look = p.View * D3.Forward; var feet = c - up * 0.9; for (int k = 0; k < 30 && Blocked(Body(feet, up, 1.1)); k++) feet += up * 0.06;
            if (Blocked(Body(feet, up, 1.1))) stick = false;
            else { p.Pos = feet; p.Up = up; p.Walking = true; p.Crouched = Blocked(Body(feet, up, 1.75)); var flat = look - up * look.Dot(up); if (flat.Length < 0.05) flat = p.Rot * D3.Up * -Math.Sign(look.Dot(up)); p.Rot = Quat.Look(flat, up); p.Pitch = DMath.Asin(Math.Clamp(look.Dot(up), -0.99, 0.99)); }
        }
        if (!stick && p.Walking) { p.Pos += p.Up * 0.9; p.Walking = false; p.Rot = p.View; p.Pitch = 0; p.Grounded = 0; }
        if (p.Walking) Walk(p, i, dt, grav, gee, gb >= 0 && room < 0); else { p.Vel += p.Wind * dt; if (grav && p.Swept > 0) p.Vel += D3.Up * (-9.81 * dt); Float(p, i, dt, ship, room); }
        Reframe(p);
    }

    void Walk(Player p, MoveInput i, double dt, bool grav, double gee = 9.81, bool ground = false)
    {
        p.Rot = (Quat.Axis(p.Up, i.LookX) * p.Rot).Norm(); p.Pitch = Math.Clamp(p.Pitch + i.LookY, -1.5, 1.5);
        bool crouch = i.Crouch || p.Crawling; if (crouch != p.Crouched) { if (crouch) p.Crouched = true; else if (!Blocked(Body(p.Pos, p.Up, 1.75))) p.Crouched = false; }
        bool run = i.Sprint && p.Load == null && !p.Crouched && p.Stamina > 2 && p.Legs > 0.5 && i.Z < 0; double sp = (p.Crawling ? 0.6 : p.Crouched ? 1.5 : run ? 5 : 3) * (0.45 + 0.55 * p.Legs) * (grav ? 1 : 0.6) * (p.Load != null && grav ? 0.7 : 1);
        var want = p.Rot * new D3(i.X, 0, i.Z).ClampLen(1) * sp + (p.Wind - p.Up * p.Wind.Dot(p.Up)) * (p.Boots && p.SuitOn ? 0.03 : 0.3); double vu = p.Vel.Dot(p.Up); var lat = p.Vel - p.Up * vu; lat += (want - lat) * Math.Min(1, (p.Grounded > 0 ? 12 * Math.Clamp(gee / 4, 0.35, 1) : gee < 5 ? 0.8 : 3) * dt); if (run && lat.Length > 2) p.Stamina = Math.Max(0, p.Stamina - 7 * dt);
        vu -= (grav ? gee : 6) * dt; if (i.Jump && p.Grounded > 0 && p.Stamina > 5 && !p.Crouched && p.Legs > 0.3) { if (!grav) { p.Boots = false; p.Vel = lat + p.Up * 1.6; return; } vu = gee < 5 ? 2.6 : 4.1; p.Stamina -= 5; p.Grounded = 0; }
        if (ground && Ladder(p, i) is { } climb) { vu = climb; lat *= 0.5; p.Grounded = 3; }   /* the boarding ladder under the airlock */
        p.Vel = lat + p.Up * vu; var mv = p.Vel * dt; if (p.Grounded > 0 && grav) foreach (var b in FrameDef(p.Frame).Belts) if (b.Box.Has(p.Pos)) { mv += b.Vel * dt; break; } if (p.Grounded > 0) p.Grounded--; if (ground) mv = Steep(p, mv);
        for (int ax = 0; ax < 3; ax++)
        {
            double d = mv[ax]; if (d == 0) continue; var to = p.Pos.With(ax, p.Pos[ax] + d); bool vertical = p.Up[ax] != 0;
            if (!Blocked(Body(to, p.Up, p.Height))) { p.Pos = to; continue; }
            if (!vertical && p.Grounded > 0)
            {   // step up onto stairs and sills
                var lift = to + p.Up * 0.35; if (!Blocked(Body(p.Pos + p.Up * 0.35, p.Up, p.Height)) && !Blocked(Body(lift, p.Up, p.Height))) { p.Pos = lift; for (int k = 0; k < 35 && !Blocked(Body(p.Pos - p.Up * 0.01, p.Up, p.Height)); k++) p.Pos -= p.Up * 0.01; continue; }
            }
            if (vertical && d * p.Up[ax] < 0)
            {
                double v = -p.Vel.Dot(p.Up); if (grav && v > 8) { Hurt(p, "legl", (v - 8) * 9, "a fall"); Hurt(p, "legr", (v - 8) * 9, "a fall"); } p.Grounded = 6;
                double lo = 0, hi = d; for (int k = 0; k < 10; k++) { var m = (lo + hi) / 2; if (Blocked(Body(p.Pos.With(ax, p.Pos[ax] + m), p.Up, p.Height))) hi = m; else lo = m; } p.Pos = p.Pos.With(ax, p.Pos[ax] + lo);
            }
            p.Vel = p.Vel.With(ax, 0);
        }
        if (ground) Underfoot(p, vu);
    }

    void Float(Player p, MoveInput i, double dt, Ship? ship, int room)
    {
        p.Rot = (p.Rot * Quat.Axis(D3.Up, i.LookX) * Quat.Axis(D3.Right, i.LookY) * Quat.Axis(D3.Forward, i.Roll * 1.4 * dt)).Norm(); p.Pitch = 0; const double R = 0.4;
        var wish = new D3(i.X, i.Y, i.Z).ClampLen(1); double wall = 9; foreach (var b in _near) wall = Math.Min(wall, (p.Pos - b.Closest(p.Pos)).Length); var def = FrameDef(p.Frame); foreach (var k in def.Rocks) if ((p.Pos - k.Pos).Length < k.R + 2) wall = Math.Min(wall, k.Touch(p.Pos).gap); p.Near = wall < 1.1;
        p.Thrusting = false;
        if (wish.Length > 0.05)
        {
            if (p.SuitOn && p.SuitBattery > 0) { p.Vel += p.Rot * wish * ((p.Load != null ? 2.2 : 3.2) * dt); p.Thrusting = true; p.SuitBattery = Math.Max(0, p.SuitBattery - 100 * dt / 900); }
            else if (p.Near) { p.Vel += p.Rot * wish * (3.4 * dt); if (p.Swept <= 0) p.Vel = p.Vel.ClampLen(2.6); }
        }
        else if (p.Near && p.Swept <= 0) p.Vel -= p.Vel * Math.Min(1, 2.2 * dt);             // hands find something to hold
        else if (p.SuitOn && p.SuitBattery > 0 && i.Crouch) { var b = p.Vel.ClampLen(3.2 * dt); p.Vel -= b; if (b.Length > 1e-4) { p.Thrusting = true; p.SuitBattery = Math.Max(0, p.SuitBattery - 100 * dt / 900 * 0.6); } }
        if (Ship_(p.Frame) is { } s && s.Dock != DockState.Docked)
        {   // the ship accelerates and turns under a floating body; the body does not
            var w = s.AngVel; p.Vel += (-s.Felt - w.Cross(p.Vel) * 2 - w.Cross(w.Cross(p.Pos))) * dt;
        }
        p.Vel = p.Vel.ClampLen(60); p.Pos += p.Vel * dt; double hit = 0;
        void Push(D3 q) { var d = p.Pos - q; var l = d.Length; if (l >= R) return; var n = l < 1e-6 ? D3.Up : d / l; p.Pos = q + n * R; var v = p.Vel.Dot(n); if (v < 0) { hit = Math.Max(hit, -v); p.Vel -= n * (v * 1.15); } }
        for (int k = 0; k < 2; k++) foreach (var b in _near) Push(b.Closest(p.Pos)); foreach (var k in def.Rocks) if ((p.Pos - k.Pos).Length < k.R + R) { var (gap, n) = k.Touch(p.Pos); if (gap < R) { p.Pos += n * (R - gap); var v = p.Vel.Dot(n); if (v < 0) { hit = Math.Max(hit, -v); p.Vel -= n * (v * 1.15); } } }
        if (hit > 6) { Hurt(p, "torso", (hit - 6) * 6, "hitting a wall in zero-g"); Hurt(p, "head", (hit - 6) * 4, "hitting a wall in zero-g"); if (p.SuitOn) p.SuitHull = Math.Max(0, p.SuitHull - (hit - 6) * 5); }
    }

    /// <summary>Keep the player attached to whichever structure they are nearest, carrying velocity across.</summary>
    void Reframe(Player p)
    {   // a copy leaves close calls to the server: it does not know exactly where far ships are
        if (GroundFrames(p) || OutOfOutpost(p) || OutOfGate(p)) return;
        if (Ship_(p.Frame) is { Dock: not DockState.Free } sh) { if (sh.Dock == DockState.Docked && !InShipEnvelope(p)) ToStationFrame(p, sh); return; }
        if (InStation(p)) return;
        if (Ship_(p.Frame) != null && InShipEnvelope(p)) return; var (fp, fv, fr, fa) = FramePose(p.Frame); var wp = fp + fr * p.Pos; string best = p.Frame; double cur = Gap(p.Frame, wp) * (Mirror ? 0.4 : 0.8) - 2, bd = cur;
        foreach (var s in Ships) if (s.Id != p.Frame && !s.Destroyed && s.Dock == DockState.Free && (s.Pos - wp).Length < 3000 && Gap(s.Id, wp) is var g && g < bd) { bd = g; best = s.Id; }
        foreach (var s in Sys.Sites) if (s.Id != p.Frame && (SiteNow[s.Id].pos - wp).Length < 3000 && Gap(s.Id, wp) is var g && g < bd) { bd = g; best = s.Id; }
        if (best == p.Frame) return; var (np, nv, nr, na) = FramePose(best); var wv = fv + fr * (p.Vel + fa.Cross(p.Pos)); var inv = nr.Inv(); if (p.Walking) { p.Pos += p.Up * 0.9; wp += fr * (p.Up * 0.9); p.Rot = p.View; p.Pitch = 0; p.Walking = false; }
        p.Pos = inv * (wp - np); p.Vel = inv * (wv - nv) - na.Cross(p.Pos); p.Rot = (inv * fr * p.Rot).Norm(); p.Frame = best;
    }
    double Gap(string f, D3 wp) { var (fp, _, fr, _) = FramePose(f); var l = fr.Inv() * (wp - fp); var d = FrameDef(f); if (d.Rocks.Count > 0) return d.Rocks.Min(k => (l - k.Pos).Length is var q && q > k.R + 4 ? q - k.R : k.Touch(l).gap); return (l - d.Envelope.Closest(l)).Length; }

    // ------------------------------------------------------------------ the body
    void Live(Player p, double dt)
    {
        if (p.Dead) return; bool air = Breathable(p, out var pr, out var temp); var (ship, room) = RoomOf(p); p.Env = pr; if (p.God) { Restore(p); p.Charging = false; p.StimT = Math.Max(0, p.StimT - dt); return; } double work = p.Vel.Length > 3.5 && p.Walking ? 1.8 : 1; work *= 1 + (100 - p.Torso) / 120;
        bool suit = SuitWorks(p), breathing = air;
        if (!air && suit && p.SuitO2 > 0) { p.SuitO2 = Math.Max(0, p.SuitO2 - 100 * work * dt / 1800 * (1 + (100 - p.SuitHull) / 40)); breathing = true; }
        else if (air && ship != null && room >= 0) ship.Rooms[room].Gas = Math.Max(0, ship.Rooms[room].Gas - 0.016 * work * dt);
        p.Oxygen = Math.Clamp(p.Oxygen + (breathing ? 22 : -100.0 / 75 * work) * dt, 0, 100);
        p.Food = Math.Max(0, p.Food - 100 * dt / 4200); p.Water = Math.Max(0, p.Water - 100 * work * dt / 3000);
        double feels = temp; if (p.SuitOn && p.SuitBattery > 0 && (temp < 12 || temp > 35)) { feels = 20; p.SuitBattery = Math.Max(0, p.SuitBattery - 100 * dt / 14400 * (1 + Math.Max(0, temp - 35) / 100 + Math.Max(0, -120 - temp) / 200 + (pr > 0.1 && temp < 0 ? -temp / 120 * Math.Min(pr, 2) : 0))); /* four hours in open space; cooling on sunlit ground costs more, and so does deep night, or cold air that carries the heat away */ }
        double dw = feels < 10 ? (feels - 10) * 0.010 : feels > 45 ? -(feels - 45) * 0.03 : 1.2; if (pr < 0.1 && feels < 0) dw *= 0.45; if (pr < 0.1 && feels > 45) dw *= 0.15; /* no air to carry the heat: only what shines and what the boots touch */ p.Warmth = Math.Clamp(p.Warmth + dw * dt, 0, 100);
        p.Stamina = Math.Min(p.MaxStamina, p.Stamina + (p.Vel.Length < 3.6 ? 11 : 0) * (p.Food < 15 || p.Water < 15 ? 0.4 : 1) * dt); p.StimT = Math.Max(0, p.StimT - dt);
        p.Charging = false; if (p.SuitOn && ship != null && room == ship.Def.Fix("charger").Room) { var c = ship.Def.Fix("charger").Box.Center; if (p.Frame != ship.Id) c = BayOf(ship).Out(c); if ((c - p.Pos).Length < 2.4) { p.Charging = p.SuitBattery < 100; if (ship.D("charger").Powered) p.SuitBattery = Math.Min(100, p.SuitBattery + 1.6 * dt); if (ship.Air > 5 && p.SuitO2 < 100 && ship.P(4) > 0.3) { p.SuitO2 = Math.Min(100, p.SuitO2 + 3 * dt); ship.Air -= 0.05 * dt; } } }
        if (ship != null && room >= 0 && ship.Rooms[room].Fire > 0.15) { var f = ship.Rooms[room].Fire * (p.SuitOn ? 0.35 : 1); Hurt(p, "armr", 2 * f * dt, "fire"); Hurt(p, "legl", 2 * f * dt, "fire"); Hurt(p, "torso", 1.6 * f * dt, "fire"); }
        if (ship == null && Site(p.Frame) is { Def: "station" } hs && DefOf(hs).Hot is { Count: > 0 } hot && hot.Any(h => h.Grow(0.05).Has(p.Pos + new D3(0, 0.1, 0)))) { foreach (var k in new[] { "legl", "legr" }) Hurt(p, k, 45 * dt, "molten metal"); Hurt(p, "torso", 30 * dt, "molten metal"); }
        if (p.Head < 30 && p.StimT <= 0 && p.Blackout <= 0 && _r.Unit() < 0.02 * dt) p.Blackout = 3;
        if (p.Oxygen <= 0) Kill(p, pr < 0.1 ? "ran out of oxygen in vacuum" : "suffocated"); else if (p.Water <= 0) Kill(p, "died of thirst"); else if (p.Food <= 0) Kill(p, "starved"); else if (p.Warmth <= 0) Kill(p, temp > 45 ? "died of heat" : "froze to death");
    }
    public void Hurt(Player p, string part, double n, string cause)
    {
        if (Mirror || p.Dead || p.God || n <= 0) return; if (p.SuitOn) n *= 0.9;
        switch (part) { case "head": p.Head = Math.Max(0, p.Head - n); break; case "torso": p.Torso = Math.Max(0, p.Torso - n); break; case "arml": p.ArmL = Math.Max(0, p.ArmL - n); break; case "armr": p.ArmR = Math.Max(0, p.ArmR - n); break; case "legl": p.LegL = Math.Max(0, p.LegL - n); break; case "legr": p.LegR = Math.Max(0, p.LegR - n); break; }
        if (n > 1) Event("hurt", p.Id, Math.Min(1, n / 30)); if (p.Head <= 0 || p.Torso <= 0) Kill(p, "killed by " + cause);
    }
    public void Kill(Player p, string cause)
    {
        if (Mirror || p.Dead || p.God) return; p.Dead = true; p.Cause = cause; p.DeadAt = Now; p.Deaths++; p.Seated = p.Asleep = p.AtTerminal = false; if (p.Rides != "") GetOff(p, true); Event("death", p.Id, 1); PutDown(p); if (p.Mag > 0) { p.Give("rounds", p.Mag); p.Mag = 0; } p.Reload = 0;
        if (p.Bag.Count > 0 || p.SuitOn) { var loot = new Dictionary<string, int>(p.Bag); if (p.SuitOn) loot["suit"] = loot.GetValueOrDefault("suit") + 1; Lay(new Drop { Id = _nextDrop++, Frame = p.Frame, Pos = p.Walking ? p.Pos + p.Up * 0.2 : p.Pos, Items = loot, Owner = p.Id, Expires = Now + 86400 }); }
        p.DiedSuited = p.SuitOn; p.Bag.Clear(); p.SuitOn = p.Boots = false; p.CarriedPlug = "";
    }
    public bool UseItem(Player p, string id)
    {
        if (!p.Has(id)) return false; var use = Items.Get(id).Use; string Worst(params string[] k) => k.MinBy(x => Part(p, x))!;
        void Heal(string k, double n) { var v = Math.Min(100, Part(p, k) + n); switch (k) { case "head": p.Head = v; break; case "torso": p.Torso = v; break; case "arml": p.ArmL = v; break; case "armr": p.ArmR = v; break; case "legl": p.LegL = v; break; default: p.LegR = v; break; } }
        switch (use.Split(':')[0])
        {
            case "eat": if (p.Food > 96) return false; p.Food = Math.Min(100, p.Food + 45); break; case "eat2": p.Food = 100; p.Water = Math.Min(100, p.Water + 30); break; case "drink": if (p.Water > 96) return false; p.Water = Math.Min(100, p.Water + 50); break;
            case "heal": { var k = Worst("head", "torso", "arml", "armr", "legl", "legr"); if (Part(p, k) >= 99) return false; Heal(k, 15); break; } case "splint": { var k = Worst("arml", "armr", "legl", "legr"); if (Part(p, k) >= 99) return false; Heal(k, 45); break; }
            case "medkit": { var k = Worst("head", "torso", "arml", "armr", "legl", "legr"); if (Part(p, k) >= 99) return false; Heal(k, 50); break; } case "trauma": { var k = Worst("head", "torso"); if (Part(p, k) >= 99) return false; Heal(k, 85); break; }
            case "stim": p.StimT = 120; p.Stamina = 100; break; case "o2": if (!p.SuitOn) { Tell(p, "Put the suit on first"); return false; } p.SuitO2 = 100; break; case "cell": if (!p.SuitOn) { Tell(p, "Put the suit on first"); return false; } p.SuitBattery = Math.Min(100, p.SuitBattery + 50); break;
            case "learn": { var ids = use[6..].Split(','); if (ids.All(p.Learned.Contains)) { Tell(p, "You already know this"); return false; } foreach (var x in ids) p.Learned.Add(x); Tell(p, "Learned: " + string.Join(", ", ids.Select(x => Items.Get(x).Name))); break; }
            case "suit": ToggleSuit(p); return true; default: return false;
        }
        p.Give(id, -1); Event("use", p.Id, 0.5); return true;
    }
    public static double Part(Player p, string k) => k switch { "head" => p.Head, "torso" => p.Torso, "arml" => p.ArmL, "armr" => p.ArmR, "legl" => p.LegL, _ => p.LegR };
    public void ToggleSuit(Player p) { if (p.SuitOn) { p.SuitOn = p.Boots = false; p.Give("suit"); } else if (p.Has("suit")) { p.Give("suit", -1); p.SuitOn = true; } else { Tell(p, "You are not carrying a suit. There is one in the airlock locker"); return; } Event("suit", p.Id, 0.6); }
}
