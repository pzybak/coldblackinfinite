namespace ColdBlack.Sim;

/// <summary>Flight half of the world: Newtonian motion under real gravity, flight assist, supercruise, autopilot, docking, collisions.</summary>
public partial class World
{
    /// <summary>The Kestrel's speed cap and thrusts. Every hull has its own in HullDef; these are where the Kestrel's come from.</summary>
    public const double Cap = 220, AccFwd = 22, AccBack = 14, AccSide = 9, C = 299792458;

    /// <summary>A station, wreck or rock cluster by its address, in whichever system it is.</summary>
    public SiteDef? Site(string id) => StarSystem.SystemOf(id) is var k && k == Sys.Id ? Find(Sys.Sites, id) : Systems.TryGetValue(k, out var x) && !x.Forgotten ? Find(x.Sys.Sites, id) : k == "" ? null : ChartSite(k, id);
    /// <summary>The first site with an id, without a closure: asked many times a tick.</summary>
    static SiteDef? Find(List<SiteDef> l, string id) { foreach (var s in l) if (s.Id == id) return s; return null; }
    public List<(string id, string name, string type)> Targets() { if (_targetsFor != Charted.Count) _targets = null; _targetsFor = Charted.Count; return _targets ??= Sys.Sites.Select(s => (s.Id, s.Name, s.Type)).Concat(Sys.Bodies.Select(b => (Sys.Ref(b), b.Name, b.Kind.ToString()))).Concat(PlaceTargets()).ToList(); }
    public D3 PosOf(string id) => IsGround(id) ? FramePose(id).pos : Sys.BodyAt(id) is { } b ? BodyNow[b.Id] : SiteNow.TryGetValue(id, out var p) ? p.pos : D3.Zero;
    public D3 TargetPos(Ship s) => s.Target == "" ? s.Pos : PosOf(s.Target);
    /// <summary>Attitude of a site. Stations hold still; wrecks drift at whatever angle they were left at.</summary>
    public Quat SiteRot(SiteDef s, bool next = false) { if (s.Ground != "" && Spot(s.Ground) is { } g) return GroundPose(g, next).rot; if (s.Def == "station") return Quat.Identity; var r = new Rng(s.Seed); return Quat.FromVec(new(r.Int(-90, 90) / 100.0, r.Int(-150, 150) / 100.0, r.Int(-60, 60) / 100.0)); }
    public StructureDef DefOf(SiteDef s) => s.Def switch { "station" => StructureDef.StationOf(s.Type), "wreck" => StructureDef.WreckOf(s.Id), "outcrop" => PlaceDef(PlaceOf(s.Id)!), "beacon" or "pod" or "cache" => FindDef(s), _ => Fields.TryGetValue(s.Id, out var f) ? f : Fields[s.Id] = s.Type == FindSeam ? StructureDef.Seam(s.Seed) : StructureDef.Field(s.Seed, s.Type == StarSystem.RichField) };

    public SiteDef? Nearest(D3 p, double within) { SiteDef? best = null; foreach (var s in Sys.Sites) { var d = (SiteNow[s.Id].pos - p).Length; if (d < within) { within = d; best = s; } } return best; }

    public string? MassLock(Ship s) => Lock(s)?.name;
    /// <summary>What is too close for supercruise, how much room the drive needs round it, and how much further away the ship has to get.</summary>
    public (string name, double need, double left)? Lock(Ship s, double slack = 1)
    {
        for (int i = 0; i < Sys.Bodies.Count; i++) { var b = Sys.Bodies[i]; double l = (BodyNow[i] - s.Pos).Length, fl = ScFloorOf(i); if (l < b.R + fl * slack) return (b.Name, fl, b.R + fl - l); }
        return Nearest(s.Pos, 5000 * slack) is { } n ? (n.Name, 5000, 5000 - (SiteNow[n.Id].pos - s.Pos).Length) : null;
    }
    /// <summary>What the ship will hit if nobody does anything, once it is close enough that braking should start. Runs after the ship has moved, so it needs where things are at the end of the tick.</summary>
    Threat? Ahead(Ship s, SiteDef? near)
    {
        if (s.Autopilot > 0) return null; Threat? best = null;
        for (int i = 0; i < Sys.Bodies.Count; i++)
        {
            if (Air.Giant(Sys.Bodies[i])) continue; /* nothing solid to hit */ var r = s.Pos - BodyNext[i]; double R = GroundR(i, s.Pos), l = r.Length; var v = s.Vel - Sys.BodyVel(i, Now); double sp = v.Length; if (sp < 1 || l - R > sp * 60) continue; double b = r.Dot(v) / sp, q = b * b - (l * l - R * R); if (b >= 0 || q < 0) continue;
            double dist = Math.Max(0, -b - Math.Sqrt(q)); if (dist < sp * 60 && (best == null || dist / sp < best.Time)) best = new(Sys.Bodies[i].Name, dist, sp, dist / sp);
        }
        if (near == null || Now < s.Grace) return best; var (pos, vel) = SiteNext[near.Id]; var rel = s.Vel - vel; double c = rel.Length; if (c < (s.Cleared ? 6 : 3)) return best;
        double see = c * c / (2 * s.H.Back) * 1.5 + c * 3; var def = DefOf(near); var rp = s.Pos - pos; if (rp.Length > def.Envelope.Size.Length + 400 + see) return best;
        // step along the path by the gap to the nearest surface, which can never jump past one
        var inv = SiteRot(near).Inv(); var p = inv * rp; var dir = inv * rel / c; var lq = inv * s.Rot; var boxes = def.Exterior.Count > 0 ? def.Exterior : def.Solids; var hull = s.H.Spheres.Select(h => (p: lq * h.p, h.r)).ToArray();
        for (double t = 0; t < see;)
        {
            double gap = see; foreach (var (hp, hr) in hull) { var o = p + dir * t + hp; foreach (var b in boxes) gap = Math.Min(gap, (b.Box.Closest(o) - o).Length - hr); foreach (var k in def.Rocks) gap = Math.Min(gap, (k.Pos - o).Length - k.R - hr); }
            if (gap < 0.3) { if (t > 0 && (best == null || t / c < best.Time)) best = new(near.Name, t, c, t / c); break; } t += Math.Max(gap, 0.5);
        }
        return best;
    }
    public void ToggleSuper(Ship s)
    {
        if (Mirror) return;
        if (s.Super == Sc.On) { Drop(s, s.ScSpeed > 3e6); return; }
        if (s.Super == Sc.Charging) { s.Super = Sc.Off; s.ScCharge = 0; return; }
        if (s.Dock != DockState.Free || s.Landed) return; if (!s.ScReady) { Say(s, "Supercruise drive has no power or fuel"); return; }
        if (Lock(s) is { } m) { foreach (var p in Aboard(s)) Event("msg", p.Id, 1, $"Too close for supercruise. Get {(m.need < 10000 ? $"{m.need / 1000:0} km" : $"{m.need / 1000:#,0} km")} clear of {m.name}"); return; }
        // a drive started pointing at something close by would only drop out again at once
        if (s.Autopilot == 0) foreach (var t in Sys.Sites)
        {
            var c = SiteNow[t.Id].pos - s.Pos; double along = c.Dot(s.Rot * D3.Forward), far = c.Length; if (far > DropOut || along < 0 || Math.Sqrt(Math.Max(0, far * far - along * along)) > 4500) continue;
            foreach (var p in Aboard(s)) Event("msg", p.Id, 1, t.Id == s.Target ? $"{t.Name} is only {far / 1000:0.0} km ahead. Fly there on thrusters" : $"{t.Name} is {far / 1000:0.0} km ahead. Turn away from it first"); return;
        }
        s.Super = Sc.Charging; s.ScCharge = 0;
    }
    /// <summary>Hands the ship to the autopilot (0 off, 1 fly there, 2 fly there and dock, 3 hold, 4 set down, 5 follow the jump course, 6 follow a ship). Asked to go or dock with nothing in this system to go to but a course laid for another star, it follows the course.</summary>
    public void SetAutopilot(Ship s, int mode)
    {
        if (s.JumpDest != "" && s.JumpDest != s.SysId && (mode == 1 && s.Target == "" || mode == 2 && Site(s.Target)?.Def != "station")) { mode = 5; Say(s, $"Autopilot: following the jump course to {Stars.Get(s.JumpDest)?.Name ?? "the next star"}"); }
        if (mode is 2 or 4 && GroundTarget(s) is >= 0 and var land && (mode == 2 || Over(s.Pos) < 0)) { mode = LandOn(s, land); if (mode == 2) { s.Autopilot = 2; s.ApNote = ""; return; } }
        s.Autopilot = mode is >= 0 and <= 6 ? mode : 0; if (mode == 6 && Ship_(s.Follow) is not { Destroyed: false }) { s.Autopilot = 0; Say(s, "Autopilot: nobody to follow. Join a convoy, or set a course to a syndicate mate"); return; } s.ApNote = ""; if (mode == 0) { s.Throttle = 0; s.Strafe = s.Rates = D3.Zero; return; } if (mode == 4) { StartSetDown(s); return; }
        if (mode == 2) { if (Site(s.Target)?.Def != "station") { s.Autopilot = 0; Say(s, "Docking needs a station selected"); } else if ((SiteNow[s.Target].pos - s.Pos).Length <= DockRange) RequestDock(s); else Say(s, $"Autopilot: flying to {Site(s.Target)!.Name}. Clearance is asked for within {DockRange / 1000:0} km"); }
        else if (mode == 1 && s.Target == "") { s.Autopilot = 0; Say(s, "No target selected"); }
    }
    /// <summary>How far from its target supercruise ends, and how near a ship must be before a station will deal with it.</summary>
    public const double DropOut = 12000, DockRange = 15000, Clear = 7000; /* how wide a berth the autopilot gives a place it is leaving */
    public void Launch(Ship s)
    {
        if (s.Landed && s.D("flight").Powered && s.Fuel > 0) { TakeOff(s); return; } if (s.Dock != DockState.Docked) return; if (Clamped(s) && Who(s.Owner)!.Loan is var debt) { Say(s, $"Docking clamps locked. {debt.Lender} has impounded this ship until the arrears are paid"); return; }
        if (!s.D("flight").Powered) { Say(s, "Flight controls have no power"); return; }
        if (s.Venting) return; s.ToStore = false; s.DoorOpen[s.Def.LockOut] = false; foreach (var p in People.Where(p => p.Frame == s.DockedAt && InShipEnvelope(p))) ToShipFrame(p, s); s.Venting = true; s.Held = false; Say(s, Tubed(s) ? $"{Site(s.DockedAt)!.Name} control: emptying the tube to {BayOf(s).Name.ToLower()}. Clear it." : $"{Site(s.DockedAt)!.Name} control: pumping down {BayOf(s).Name.ToLower()}. Clear the floor.");
    }
    /// <summary>The bay's air goes back into the station's tanks before the lift moves, and comes out of them after; nobody unsuited may be on the floor while it is out.</summary>
    public const double BayVent = 7, BayPump = 14, TubeVent = 3, TubePump = 5, TubeReach = 6;
    /// <summary>Whether a docked ship is met by a tube rather than a pressurised bay.</summary>
    bool Tubed(Ship s) => Site(s.DockedAt) is { } st && DefOf(st).Tubes;
    bool Pump(Ship s, double to, double dt)
    {
        bool tube = Tubed(s); if (to < s.BayP && OnBayFloor(s) is { } who) { if (!s.Held) Say(s, $"{Site(s.DockedAt)!.Name} control: holding. {who} is in {(tube ? "the tube to " : "")}{BayOf(s).Name.ToLower()} without a suit."); s.Held = true; return false; }
        s.Held = false; s.BayP = to < s.BayP ? Math.Max(to, s.BayP - dt / (tube ? TubeVent : BayVent)) : Math.Min(to, s.BayP + dt / (tube ? TubePump : BayPump)); return s.BayP == to;
    }
    /// <summary>Someone who would be hurt by the air going: in the bay, or its tube, outside the ship, with no working suit.</summary>
    string? OnBayFloor(Ship s) { var b = BayOf(s); var def = DefOf(Site(s.DockedAt)!); return Players.FirstOrDefault(p => !p.Dead && p.Frame == s.DockedAt && (def.Tubes ? b.Place(s.Def.TubeTo).Has(p.Pos) : def.RoomAt(p.Pos) == b.Room) && !InShipEnvelope(p) && !SuitWorks(p))?.Name; }
    /// <summary>The air in a docking tube: what the ship at the end of it has let in, if it reaches the ship.</summary>
    public double TubeAir(string st, int i) => InBay(st, i) is { Dock: DockState.Docked, Tube: >= 1 } s ? s.BayP : 0;
    /// <summary>The air in a station's bay: whatever the ship in it has made of it, nothing while a lift is moving, otherwise full. A tube station's bays are never filled.</summary>
    public double BayAir(string st, int i)
    {
        if (Site(st) is { } site && DefOf(site).Tubes) return 0;
        if (InBay(st, i) is { } s) return s.Dock switch { DockState.Lowering or DockState.Raising or DockState.Recall => 0, DockState.Docked or DockState.Settling => s.BayP, _ => 1 };
        return CallerIn(st, i) is { Call: Visit.Lowering or Visit.Raising } ? 0 : 1;
    }
    void Drop(Ship s, bool hard)
    {
        if (Mirror) return;
        s.Super = Sc.Off; s.ScCharge = 0; if (!Sys.Hole) s.Skin = 250; var f = s.Rot * D3.Forward; var near = Nearest(s.Pos, 60000);
        if (near != null) s.RefVel = SiteNow[near.Id].vel;
        else if (Over(s.Pos) is var gb and >= 0) s.RefVel = SurfaceVel(gb, s.Pos, Now);   /* low over the ground: come out moving with it */
        else
        {   // come out on a circular orbit round whatever pulls hardest here
            int b = Enumerable.Range(0, Sys.Bodies.Count).MaxBy(i => Sys.Bodies[i].Mu / (BodyNow[i] - s.Pos).LengthSq); Orbit(s, b, BodyNow[b], f);
        }
        s.Vel = s.RefVel + f * 120; s.ScSpeed = 0; _grav.Remove(s.Id); Dropped(s);   /* a wing chasing her comes out near her (sim/Wings.cs) */
        if (hard) { Say(s, "Emergency drop: structural stress"); s.Impact(new(_r.Range(-2.4, 2.4), 1.2, _r.Range(-6, 12)), 0.35, "emergency drop from supercruise", Now, ref _r); foreach (var p in Aboard(s)) Hurt(p, "torso", 8, "thrown around by an emergency drop"); }
    }

    readonly Dictionary<string, D3> _grav = new();
    void Fly(Ship s, double dt)
    {
        if (s.Destroyed) return; s.Safe = Mirror || Who(s.Owner) is { God: true }; if (s.Jumping > 0 && JumpStep(s, dt)) { s.Felt = D3.Zero; s.Warn = null; return; } if (s.Dock != DockState.Free || s.Super == Sc.On) s.Warn = null;
        if (s.Landed) { OnGround(s, dt); return; }
        if (s.Dock != DockState.Free) { Docking(s, dt); return; }
        if (Sys.Hole) { HoleStep(s, dt); if (s.Destroyed) return; }   /* the black hole's heat, light and horizon (sim/Hole.cs) */
        Legs(s, dt); bool power = s.D("flight").Powered; if (!power) { s.Autopilot = 0; s.CpuControl = false; }
        var near = Nearest(s.Pos, 40000); s.Ref = near?.Name ?? "free-fall frame";
        if (s.Autopilot > 0 && power) { Pilot(s, near, dt); if (near?.Def == "station" && s.Super == Sc.Off && s.ApNote != "Descending to pad" && (s.Pos - SiteNow[near.Id].pos).Length < 1200) _apVel = Traffic(s, _apVel, near, !s.ApNote.StartsWith("Clearing") && !s.ApNote.StartsWith("Going round")); }   /* near any station, coming, going or passing: give way */
        if (s.Autopilot > 0 && power && s.Super == Sc.Off && !s.ApNote.StartsWith("Descending")) _apVel = Around(s, _apVel, near);
        var thr = power ? Math.Clamp(s.Throttle, -1, 1) : 0; var rate = power ? s.Rates : D3.Zero;
        // --- rotation
        if (s.Assist || s.Autopilot > 0)
        {
            var want = new D3(rate.X * 0.9, rate.Y * 0.55, rate.Z * 1.5); if (power) s.AngVel += (want - s.AngVel).ClampLen(1.6 * dt);
        }
        else s.AngVel += new D3(rate.X, rate.Y * 0.7, rate.Z * 1.4) * (1.1 * dt);
        s.AngVel = s.AngVel.ClampLen(2.5); s.Rot = (s.Rot * Quat.FromVec(s.AngVel * dt)).Norm();
        // --- supercruise replaces ordinary motion
        if (s.Super == Sc.Charging) { if (!s.ScReady) { s.Super = Sc.Off; Say(s, "Supercruise stopped: the drive lost power or fuel"); } else if (Lock(s, 0.95) is { } lk) { s.Super = Sc.Off; Say(s, $"Supercruise stopped: too close to {lk.name}"); } else if ((s.ScCharge += dt / 5) >= 1) { s.Super = Sc.On; s.ScSpeed = 3000; s.Cleared = false; s.ScFrom = Nearest(s.Pos, DropOut + 3000)?.Id ?? ""; s.ScClear = false; } }
        if (s.Super == Sc.On) { Cruise(s, thr, dt); s.D("flight").Work = 0.1; s.Felt = D3.Zero; return; }
        // --- thrust, in the ship's axes
        var acc = D3.Zero; var rel = s.Vel - s.RefVel; var h = s.H;   /* this hull's thrust on each axis */
        if (power && s.Fuel > 0)
        {
            var hold = Hold(s); if (s.Autopilot > 0) { acc = (s.Rot.Inv() * ((_apVel - rel) * 1.6)).ClampLen(12) + hold; acc = new(Math.Clamp(acc.X, -12, 12), Math.Clamp(acc.Y, -12, Math.Max(12, h.Up)), Math.Clamp(acc.Z, -Math.Max(12, h.Fwd), 12)); }
            else if (s.Assist) { var lv = s.Rot.Inv() * rel; var e = (new D3(s.Strafe.X * 45, s.Strafe.Y * 45, -thr * h.Cap) - lv) * 1.8 + hold; acc = new(Math.Clamp(e.X, -h.Side, h.Side), Math.Clamp(e.Y, -h.Down, h.Up), Math.Clamp(e.Z, -h.Fwd, h.Back)); }
            else acc = new(s.Strafe.X * h.Side, s.Strafe.Y * (s.Strafe.Y > 0 ? h.Up : h.Down), thr > 0 ? -thr * h.Fwd : -thr * h.Back);
        }
        s.Felt = acc; s.D("flight").Work = Math.Min(1, acc.Length / h.Fwd); s.Fuel = Math.Max(0, s.Fuel - acc.Length / h.Fwd * 0.012 * h.Burn * dt);
        // --- velocity Verlet under gravity from every body
        if (!_grav.TryGetValue(s.Id, out var g0)) g0 = Sys.Gravity(s.Pos, BodyNow); var drag = AirDrag(s, dt); if (s.Destroyed) return; var th = s.Rot * acc + drag; s.Felt += s.Rot.Inv() * drag;
        s.Pos += s.Vel * dt + (g0 + th) * (0.5 * dt * dt); var g1 = Sys.Gravity(s.Pos, BodyNext); _grav[s.Id] = g1; s.Vel += (g0 + g1) * (0.5 * dt) + th * dt;
        int over = near == null || near.Ground != "" ? Over(s.Pos) : -1; if (over >= 0 && near == null) s.Ref = Sys.Bodies[over].Name; s.RefVel = near != null && over < 0 ? SiteNext[near.Id].vel : over >= 0 ? /* over the ground, near a camp or not, it is the ground under her that moves with her: the camp kilometres off moves otherwise on a spinning world */ SurfaceVel(over, s.Pos, Now + Dt) : s.RefVel + (g0 + g1) * (0.5 * dt);
        Collide(s, near, dt); if (s.Dock == DockState.Free) Bump(s, near); if (_scan % 6 == 0) s.Warn = s.Dock == DockState.Free && !s.Destroyed ? Ahead(s, near) : null;
    }

    void Cruise(Ship s, double thr, double dt)
    {
        s.Fuel = Math.Max(0, s.Fuel - 0.035 * s.H.Burn * dt); if (!s.ScReady) { Drop(s, true); return; }
        double limit = 300 * C; int lockBody = -1;
        for (int i = 0; i < Sys.Bodies.Count; i++) { var d = (BodyNow[i] - s.Pos).Length; var alt = d - Sys.Bodies[i].R - ScFloorOf(i); if (alt <= 0) lockBody = i; limit = Math.Min(limit, ScLimit(Sys.Bodies[i], alt)); }
        foreach (var t in Sys.Sites) { var d = (SiteNow[t.Id].pos - s.Pos).Length; if (t.Id == s.Target) limit = Math.Min(limit, Math.Max(2000, d / 5)); if (t.Id == s.ScFrom) { if (d > DropOut + 3000) s.ScClear = true; if (s.ScClear ? t.Id != s.Target : d > 4500) continue; }   /* once clear of the place just left the bubble takes another pace, and that can swing the place back past: never drop for it then, unless coming back to it */ if (d < 5000 || d < (t.Id == s.Target ? DropOut : 6000) && (SiteNow[t.Id].pos - s.Pos).Dot(s.Rot * D3.Forward) > 0) { Say(s, $"Dropping out near {t.Name}"); Drop(s, false); return; } }
        if (lockBody == 0 && Sys.Hole && !s.Safe) { Say(s, $"Drive overwhelmed: past the last stable orbit of the {Sys.Bodies[0].Name}, falling"); Fell(s); return; }   /* the black hole's floor is its point of no return (sim/Fall.cs) */
        if (lockBody >= 0) { Say(s, Sys.Bodies[lockBody].Landable ? $"Dropping out over {Sys.Bodies[lockBody].Name}{(Sys.Bodies[lockBody].SurfaceG > s.H.Lifts ? $". She pulls {Sys.Bodies[lockBody].SurfaceG:0.0} m/s², more than these belly thrusters can hold up" : "")}" : $"Too deep in the gravity well of {Sys.Bodies[lockBody].Name}"); Drop(s, false); return; }
        double want = Math.Max(3000, Math.Max(0, thr) * limit); s.ScSpeed = want < s.ScSpeed ? s.ScSpeed + (want - s.ScSpeed) * Math.Min(1, 3 * dt) : Math.Min(want, s.ScSpeed * (1 + 1.1 * dt));
        s.Pos += s.Rot * D3.Forward * (s.ScSpeed * dt) ; _grav.Remove(s.Id);
        // the bubble rides along with the target or nearest body, so a moving planet does not slide away
        var fr = s.ScFrom != "" && !s.ScClear && SiteNow.ContainsKey(s.ScFrom) ? SiteNow[s.ScFrom].vel : Site(s.Target) is { } ts && (SiteNow[ts.Id].pos - s.Pos).Length < 5e8 && !Hugging(s, SiteNow[ts.Id].pos) ? Pace(s, ts) : Sys.BodyVel(Escort(s), Now); /* until it is clear of the place it left, it keeps that place's pace, so the place does not swing into it */ s.Pos += fr * dt; s.RefVel = fr; s.Vel = fr;
    }

    /// <summary>The pace the bubble keeps going to a place: the place's own, but within a few drive floors of a body, and further from the place than from the floor, mostly the body's.
    /// A station orbits a heavy world at 10 km/s; taken all at once just over the floor, a good part of that points down and puts her under the floor in a second or two (a Pelican up from Umborin III). A place on the ground moves with its body already.</summary>
    D3 Pace(Ship s, SiteDef t)
    {
        var tv = SiteNow[t.Id].vel; if (GroundOf(t) >= 0) return tv; int i = Escort(s); var b = Sys.Bodies[i]; if (b.Kind == BodyKind.Star) return tv;
        double fl = ScFloorOf(i), above = (BodyNow[i] - s.Pos).Length - b.R - fl, far = (SiteNow[t.Id].pos - s.Pos).Length; double k = Math.Clamp(Math.Max(above / Math.Max(1, far), (above - 2 * fl) / (3 * fl)), 0, 1);   /* all the place's own from five floors up, as before */
        return k >= 1 ? tv : Sys.BodyVel(i, Now) * (1 - k) + tv * k;
    }
    /// <summary>Whether the ship is low over a body that the target is not near: climbing away from a moon's ground, it keeps the moon's pace until it is clear, or the moon sweeps up into it.</summary>
    bool Hugging(Ship s, D3 target) { for (int i = 0; i < Sys.Bodies.Count; i++) { double r = Sys.Bodies[i].R; if ((BodyNow[i] - s.Pos).Length < r * 1.5 && (BodyNow[i] - target).Length > r * 3) return true; } return false; }

    /// <summary>The body supercruise keeps pace with. Close to one it has to be that one: a moon overtakes a ship that follows its planet instead.</summary>
    int Escort(Ship s)
    {
        int best = -1; double b = 8; for (int i = 0; i < Sys.Bodies.Count; i++) { double r = (BodyNow[i] - s.Pos).Length / Sys.Bodies[i].R; if (r < b) { b = r; best = i; } }
        return best >= 0 ? best : Enumerable.Range(0, Sys.Bodies.Count).MinBy(i => (BodyNow[i] - s.Pos).Length / DMath.Pow(Sys.Bodies[i].Mu, 0.4));
    }

    // ------------------------------------------------------------------ autopilot, the stock firmware
    D3 _apVel;
    /// <summary>For a place on the ground: how high over it, in supercruise floors, supercruise is aimed, how near that the drive is dropped, and within how far of it a ship already low over its body flies the rest without the drive.</summary>
    public const double OverAt = 1.1, OverRange = 250000, OverDrop = 6000;
    /// <summary>Where the autopilot stops for a target, in the target's own axes, and the radius it keeps clear of.</summary>
    static (D3 p, double clear) Standoff(SiteDef t) => t.Def switch { "station" => (new(0, 200, 0), 170), "wreck" => (new(34, 2, 6), 30), "beacon" => (new(0, 45, 80), 70), "pod" => (new(0, 12, 26), 14), "cache" => (new(0, 10, 30), 12), _ => (new(0, 85, 0), 70) };
    /// <summary>Out on the way, a ship lying in the autopilot's path (one parked there, its owner gone, or simply stopped, or a trader coming or going that has stopped to let her by) is gone round rather than pushed against: slow toward it and slide sideways off its line.</summary>
    D3 Around(Ship s, D3 want, SiteDef? near)
    {
        if (want.LengthSq < 1) return want; var dir = want.Norm(); double mine = s.Def.Envelope.Size.Length / 2;
        void Past(D3 at, double size)
        {
            var r = at - s.Pos; if (r.LengthSq > 250 * 250) return; double along = r.Dot(dir); if (along < 0) return;
            var lat = r - dir * along; double reach = mine + size + 8; if (lat.Length > reach) return;
            var side = lat.Length > 0.5 ? -lat.Norm() : dir.Perp(); want = want.ClampLen(Math.Max(4, along * 0.25)) + side * Math.Min(25, (reach - lat.Length) * 1.5 + 3);
        }
        bool moved = true; foreach (var o in Ships) { if (o == s) { moved = false; continue; } if (s.Autopilot == 6 && o.Id == s.Follow) continue; /* the ship it keeps station on */ if (!o.Destroyed && o.Dock == DockState.Free && !o.Landed) Past(moved ? o.Pos - o.Vel * Dt : o.Pos, o.Def.Envelope.Size.Length / 2); }   /* those before her in the list have already moved this tick: put them back to the same moment */
        if (near?.Def == "station") foreach (var t in Econ.Traders) if (t.Port == near.Id && t.Call is Visit.Inbound or Visit.Outbound) { var (p, _) = CallerPose(t, Now); Past(SiteNow[near.Id].pos + SiteRot(near) * p, t.Hull == 0 ? 14 : 16); }   /* a trader on its way in or out, which waits for her as she waits for it */
        return want;
    }
    void Pilot(Ship s, SiteDef? near, double dt)
    {
        s.Strafe = D3.Zero; s.Assist = true; _apVel = D3.Zero; s.Throttle = 0; s.Rates = D3.Zero;
        void Turn(Quat to) { var e = (s.Rot.Inv() * to).ToVec() * 1.5; s.Rates = new(Math.Clamp(e.X / 0.9, -1, 1), Math.Clamp(e.Y / 0.55, -1, 1), Math.Clamp(e.Z / 1.5, -1, 1)); }
        if (s.Autopilot == 5) { JumpPilot(s, dt); return; } if (s.Autopilot == 6) { FollowPilot(s, dt); return; }
        if (s.Autopilot == 3) { s.ApNote = "Holding position"; if (s.Super == Sc.On) ToggleSuper(s); return; }
        if (s.Autopilot == 4) { SetDown(s); return; }
        var t = Site(s.Target); var tp = TargetPos(s); var to = tp - s.Pos; double dist = to.Length; var up = s.Rot * D3.Up;
        // a place on a body's ground: supercruise comes in over it rather than at it, so the drive's floor does not drop her out short; once low over that body, the rest is flown
        int gb = t == null ? -1 : GroundOf(t); var pl = t == null ? PlaceOf(s.Target) : null; if (pl != null) gb = pl.Body; int world = t == null && pl == null && s.Autopilot == 2 ? GroundTarget(s) : -1; if (world >= 0) { gb = world; var wc = BodyNow[gb]; tp = wc + (s.Pos - wc).Norm() * Sys.Bodies[gb].R; to = tp - s.Pos; dist = to.Length; }   /* to land on a world itself: straight in to the ground under her */   /* a wreck or an outcrop on the ground is a place, not a site: the same way in, over it */
        D3 Over(double h) => t != null ? tp + SiteRot(t) * D3.Up * h : tp + (tp - BodyNow[gb]).Norm() * h;
        bool low = gb >= 0 && s.Super == Sc.Off && dist < OverRange && (BodyNow[gb] - s.Pos).Length < Sys.Bodies[gb].R + ScFloorOf(gb) * OverAt + OverDrop * 2;
        if (t == null && !((pl != null || world >= 0) && (low || dist <= 30000)) || dist > 30000 && !low)
        {
            if (gb >= 0) { to = Over(ScFloorOf(gb) * OverAt) - s.Pos; dist = to.Length; if (s.Super == Sc.On && dist < OverDrop) { ToggleSuper(s); s.ApNote = "Dropping out"; return; } }
            if (t == null && world < 0 && Sys.BodyAt(s.Target) is { } tb && dist < tb.R * 1.6) { if (s.Super == Sc.On) ToggleSuper(s); s.Autopilot = 0; Say(s, $"Arrived at {tb.Name}"); return; }
            // steer round the nearest body in the way: along the edge of the cone it blocks, or up and over when already low
            var aim = to; var ahead = to.Norm(); double first = double.MaxValue; void Round(D3 c, double keep)
            {
                double along = c.Dot(ahead), far = c.Length; if (along < 0 || along > dist || along > first) return;
                var miss = ahead * along - c; if (miss.Length >= keep) return; first = along; var n = c / far; var side = (ahead - n * ahead.Dot(n)) is var q && q.Length > 1e-3 ? q.Norm() : n.Perp();
                double sin = Math.Min(1, keep * 1.05 / far), cos = far > keep * 1.05 ? Math.Sqrt(1 - sin * sin) : -0.35; aim = (n * cos + side * sin) * far;
            }
            for (int i = 0; i < Sys.Bodies.Count; i++) if (Sys.Ref(Sys.Bodies[i]) != s.Target) Round(BodyNow[i] - s.Pos, Sys.Bodies[i].R * 1.3);
            foreach (var x in Sys.Sites) if (x.Id != s.Target && (SiteNow[x.Id].pos - s.Pos).Length < 1e6) Round(SiteNow[x.Id].pos - s.Pos, 6500);
            double off = DMath.Acos(Math.Clamp((s.Rot * D3.Forward).Dot(aim.Norm()), -1, 1)); Turn(Quat.Look(aim, up));
            if (s.Super == Sc.On) { s.Throttle = off < 0.25 ? 1 : 0.05; s.ApNote = "Supercruise"; return; }
            var lk = s.Super == Sc.Charging ? null : Lock(s, 1.3)?.name;   /* a margin over the floor, so the drive does not start where a dip drops it straight out */
            // leaving a place: out on the side that faces the target, and if the place itself is between the ship and the target, sideways until the line to the target clears it,
            // so the drive does not start straight back through the zone that drops it out
            D3 dir = D3.Zero; string why = ""; var dep = s.Super == Sc.Charging ? null : Nearest(s.Pos, Clear + 2000);
            if (dep != null && GroundOf(dep) is var db && db >= 0) { if (dep.Id != s.Target) { dir = (s.Pos - BodyNow[db]).Norm(); why = $"Climbing out from {dep.Name}"; } }   /* a place on the ground: straight up, never sideways into the hills round it */
            else if (dep != null && dep.Id != s.Target)
            {
                var r = s.Pos - SiteNow[dep.Id].pos; var th = aim.Norm(); /* the way the drive will point, bent round any planet */ double al = r.Dot(th); var side = r - th * al;
                if (al < 0 && side.Length < Clear) { dir = side.Length > 1 ? side.Norm() : th.Perp(); if (r.Length < 5000) dir = (dir + r.Norm() * 0.3).Norm(); why = $"Going round {dep.Name}"; }
                else if (r.Length < 5000) { dir = (th + r.Norm()).Norm(); why = $"Clearing mass lock: {dep.Name}"; }
            }
            if (why == "" && lk != null) { var n = Nearest(s.Pos, 5200); dir = n != null && GroundOf(n) < 0 ? (s.Pos - SiteNow[n.Id].pos).Norm() : (s.Pos - BodyNow[Enumerable.Range(0, Sys.Bodies.Count).MinBy(i => (BodyNow[i] - s.Pos).Length - Sys.Bodies[i].R)]).Norm(); why = $"Clearing mass lock: {lk}"; }
            if (why != "") { _apVel = dir * s.H.Cap; s.ApNote = why; return; }
            s.ApNote = "Aligning"; if (off < 0.1 && s.Super == Sc.Off) { if (s.ScReady) ToggleSuper(s); else { s.Autopilot = 0; Say(s, "Autopilot: supercruise drive unavailable"); } } else if (s.Super == Sc.Charging) s.ApNote = "Drive charging"; return;
        }
        if (s.Super != Sc.Off) { ToggleSuper(s); return; }
        if (world >= 0) { if (this.Over(s.Pos) == world) { SetAutopilot(s, 4); return; } _apVel = to.Norm() * s.H.Cap; s.ApNote = $"Going down to {Sys.Bodies[world].Name}"; return; }
        if (pl != null) { OverPlace(s, pl, tp, Turn); return; }
        var rot = SiteRot(t!); var (sp, clear) = Standoff(t); if (s.Autopilot == 2 && !s.Cleared && dist <= DockRange) RequestDock(s); var center = DefOf(t).Rocks.Count > 0 ? D3.Zero : DefOf(t).Envelope.Center; var lp = rot.Inv() * (s.Pos - tp); var goal = sp; bool dock = s.Autopilot == 2 && s.Cleared, wait = s.Autopilot == 2 && !s.Cleared && s.Queued == t.Id; var bay = dock ? DefOf(t).Berths[s.Bay] : null; var pad = bay?.Pad ?? D3.Zero; if (bay != null) goal = sp = new(pad.X, sp.Y, pad.Z); if (wait) goal = sp += new D3(-60, 70 + 45 * Queue(t.Id).IndexOf(s), 0);
        var flat = new D3(lp.X - pad.X, 0, lp.Z - pad.Z); double depth = lp.Y - pad.Y; bool column = dock && flat.Length < 4 && depth < 190 && depth > -2.5;
        if (column) goal = pad;
        else
        {   // go round the structure, not through it
            var d = goal - lp; double tt = Math.Clamp((center - lp).Dot(d) / Math.Max(1, d.LengthSq), 0, 1); if ((lp + d * tt - center).Length < clear * 0.97) { var a = (lp - center).Norm(); var b = (goal - center).Norm(); var m = a + b * 0.55; if (m.Length < 0.2) m = a + a.Perp(); goal = center + m.Norm() * clear * 1.25; if ((lp - center).Length < clear) goal = center + a * clear * 1.3; }
        }
        var left = goal - lp; double ld = left.Length; double v = Math.Min(column ? 12 : 200, Math.Sqrt(2 * 5 * ld) * 0.85); if (column) v = Math.Min(v, 0.8 + ld * 0.28); else if (ld < 8) v = ld * 0.5;
        var vl = left.Norm() * v; if (column) { vl = flat * -0.8; vl.Y = flat.Length < 1.5 ? -v : 0; } _apVel = rot * vl;
        if (gb >= 0 && !column && ld > 400) KeepUp(s, gb, tp + rot * goal);
        bool level = gb >= 0 && Sys.Bodies[gb].SurfaceG > s.H.Back * 0.8; var lh = new D3(left.X, 0, left.Z);   /* a world that pulls harder than her retros push: she comes down on her belly thrusters, level, never nose first */
        if (dock && (flat.Length < 60 || column)) Turn(rot * bay!.Rot); else if (level && lh.Length > 1) Turn(Quat.Look(rot * lh, rot * D3.Up)); else if (ld > 150) Turn(Quat.Look(rot * left, rot * D3.Up)); else Turn(Quat.Look(tp + rot * center - s.Pos, rot * D3.Up));
        s.ApNote = column ? "Descending to pad" : dock ? "Docking approach" : wait ? $"Number {Queue(t.Id).IndexOf(s) + 1} in the queue" : "Approaching";
        if (!dock && !wait && ld < 4 && (s.Vel - s.RefVel).Length < 1.5 && goal.Equals(sp)) { s.Autopilot = 3; Say(s, $"Autopilot: arrived. Holding beside {t.Name}"); }
    }

    /// <summary>The last of the way to a place on the ground, once out of supercruise low over its world: across, kept over the ground, to a height over it from which to choose where to set down, and held there.</summary>
    void OverPlace(Ship s, Place pl, D3 tp, Action<Quat> turn)
    {
        var up = (tp - BodyNow[pl.Body]).Norm(); var goal = tp + up * OverHold; var g = goal - s.Pos; var hz = g - up * g.Dot(up); double hd = hz.Length;
        if (hd < OverHold && Math.Abs(g.Dot(up)) < OverHold && (s.Vel - s.RefVel).Length < 6) { if (s.Autopilot == 2) { SetAutopilot(s, 4); return; } s.Autopilot = 3; Say(s, $"Over {pl.Name}. Holding here: choose where to set down"); return; }
        double v = Math.Min(250, Math.Sqrt(2 * 5 * g.Length) * 0.85); if (g.Length < 8) v = g.Length * 0.5; _apVel = g.Norm() * v; KeepUp(s, pl.Body, goal);
        turn(Quat.Look(hd > 200 ? hz : (s.Rot * D3.Forward) - up * (s.Rot * D3.Forward).Dot(up), up)); s.ApNote = $"Approaching {pl.Name}";
    }
    /// <summary>How high over a place on the ground the autopilot brings her and holds, to set down from (m).</summary>
    public const double OverHold = 1500;
    /// <summary>Flying low to a place on a world's ground: kept over the ground between, as the set-down keeps her (a height that grows with the way left), not on the straight line to it, which cuts through the hills and, a long way across a small world, under the curve of its ground.</summary>
    void KeepUp(Ship s, int gb, D3 goal)
    {
        var b = Sys.Bodies[gb]; var c = BodyNow[gb]; var inv = BodyRot(gb, Now).Inv(); var up = (s.Pos - c).Norm(); var v = _apVel; var hz = v - up * v.Dot(up); var g = goal - s.Pos; double far = (g - up * g.Dot(up)).Length; if (far < 400) return;
        var dir = hz.Length > 1e-3 ? hz.Norm() : (g - up * g.Dot(up)).Norm(); double floor = 0; foreach (var ahead in new[] { 0.0, 150, 300, 600, 1000 }) floor = Math.Max(floor, b.Land.Surf(inv * (s.Pos + dir * Math.Min(ahead, far) - c).Norm(), 2));
        double alt = (s.Pos - c).Length - b.R - floor, hold = Math.Clamp(far * 0.06, 60, 500); if (alt >= hold) return;
        double vs = Math.Min(40, (hold - alt) * 0.5 + 5); if (alt < hold * 0.5) hz *= Math.Max(0.15, alt / (hold * 0.5));   /* low: up first, and slow across till she is */
        _apVel = hz + up * Math.Max(v.Dot(up), vs);
    }

    // ------------------------------------------------------------------ docking
    void Docking(Ship s, double dt)
    {
        var st = Site(s.DockedAt)!; var (pos, vel) = SiteNext[st.Id]; s.DockT += dt; s.Vel = s.RefVel = vel; s.AngVel = s.Felt = D3.Zero; s.Ref = st.Name; s.D("flight").Work = 0; if (s.Dock == DockState.Stored) { s.Pos = pos; return; }
        var b = BayOf(s); var sr = SiteRot(st, true); D3 up = sr * D3.Up; if (s.Dock != DockState.Settling) s.Rot = sr * b.Rot;   /* turned as the place will be at the end of the tick, where it will be: a camp turns with its world */
        switch (s.Dock)
        {
            case DockState.Settling: { var f = Ease(s.DockT / 2.5); if (!Mirror && s.DockT >= 2.5 && s.DockT - dt < 2.5) Event("touch", s.Id, 1);   /* the skids meet the pad */ s.Pos = Held(s, pos, sr, b); s.Rot = sr * Quat.Slerp(s.DockRot, b.Rot, f); if (f >= 1 && (s.BayP <= 0 || DefOf(st).Tubes || Pump(s, 0, dt))) { s.Dock = DockState.Lowering; s.DockT = 0; } break; }   // on the pad while the bay below is pumped down
            case DockState.Recall: s.Pos = Held(s, pos, sr, b); s.BayP = 0; if (s.DockT > 25) { s.Dock = DockState.Lowering; s.DockT = 0; } break;
            case DockState.Lowering: { s.BayP = 0; s.Tube = 0; var f = Ease(s.DockT / LowerTime); s.Pos = Held(s, pos, sr, b); if (f >= 1) { s.Dock = DockState.Docked; s.SeenAt = Now; if (!Mirror) Say(s, DefOf(st).Tubes ? $"{st.Name} control: shutters closed. Running a tube out to you." : $"{st.Name} control: shutters closed. Pressurising {b.Name.ToLower()}."); } break; }
            case DockState.Docked:
                s.Pos = Held(s, pos, sr, b);
                if (DefOf(st).Tubes)   // the tube reaches out and seals before its air comes; going, it is emptied and drawn back
                {
                    if (s.Venting) { if (s.BayP > 0) Pump(s, 0, dt); else if (s.Tube > 0) s.Tube = Math.Max(0, s.Tube - dt / TubeReach); else { s.Venting = false; s.DoorOpen[s.Def.LockOut] = false; foreach (var p in People.Where(p => p.Frame == s.DockedAt && InShipEnvelope(p))) ToShipFrame(p, s); s.Dock = DockState.Raising; s.DockT = 0; } }
                    else if (s.Tube < 1) { s.Tube = Math.Min(1, s.Tube + dt / TubeReach); if (s.Tube >= 1 && !Mirror) Say(s, $"{st.Name} control: tube sealed to your airlock. Filling it."); }
                    else if (s.BayP < 1 && Pump(s, 1, dt) && !Mirror) Arrive(s, st);
                    break;
                }
                if (s.Venting) s.Gate = 0; else if (Gate(s, st, dt)) break;   // the gate has the bay's air
                if (s.Venting) { if (Pump(s, 0, dt)) { s.Venting = false; s.DoorOpen[s.Def.LockOut] = false; foreach (var p in People.Where(p => p.Frame == s.DockedAt && InShipEnvelope(p))) ToShipFrame(p, s); s.Dock = DockState.Raising; s.DockT = 0; } }
                else if (s.BayP < 1 && Pump(s, 1, dt) && !Mirror) Arrive(s, st);
                break;
            case DockState.Raising:
                {
                    var f = Ease(s.DockT / RaiseTime); s.Pos = Held(s, pos, sr, b); if (f < 1) break; if (s.ToStore) { s.ToStore = false; s.Dock = DockState.Stored; s.Bay = -1; break; }
                    s.BayP = 1; s.Tube = 0; s.Dock = DockState.Free; s.Vel = vel + up * 6; s.Pos += up * 0.5; s.Throttle = 0; s.Autopilot = 0; s.Cleared = false; s.Grace = Now + 6; _grav.Remove(s.Id); if (s.Target == st.Id) s.Target = ""; Say(s, $"{st.Name} control: clamps released. Safe flying."); break;
                }
        }
    }

    /// <summary>Where a station's bay holds a ship at this stage of docking, from the station's place and turn: settling onto the pad, going down or up the shaft, or below.</summary>
    D3 Held(Ship s, D3 pos, Quat sr, BerthDef b) => s.Dock switch
    {
        DockState.Settling => pos + sr * D3.Lerp(s.DockFrom, b.Pad, Ease(s.DockT / 2.5)), DockState.Recall => pos + sr * b.Pad,
        DockState.Lowering => pos + sr * b.Ship + sr * D3.Up * (StructureDef.ShaftDrop * (1 - Ease(s.DockT / LowerTime))), DockState.Raising => pos + sr * b.Ship + sr * D3.Up * (StructureDef.ShaftDrop * Ease(s.DockT / RaiseTime)), _ => pos + sr * b.Ship
    };
    /// <summary>The same for a ship in a save just loaded, by where her station is now.</summary>
    internal D3 Held(Ship s) { var st = Site(s.DockedAt)!; return Held(s, SiteNow[st.Id].pos, SiteRot(st), BayOf(s)); }

    void Collide(Ship s, SiteDef? near, double dt)
    {
        for (int i = 0; i < Sys.Bodies.Count; i++) if (Sys.Bodies[i].Landable) { Ground(s, i); if (s.Destroyed) return; } else if ((s.Pos - BodyNext[i]).Length < Sys.Bodies[i].R * (Air.Giant(Sys.Bodies[i]) ? 0.97 : 1)) { if (s.Safe) { var up = (s.Pos - BodyNext[i]).Norm(); s.Pos = BodyNext[i] + up * (Sys.Bodies[i].R * 1.001); s.Vel = Sys.BodyVel(i, Now) + up * 50; _grav.Remove(s.Id); return; } if (i == 0 && Sys.Hole) Fell(s); else Destroy(s, $"flew into {Sys.Bodies[i].Name}", true); return; }
        if (near == null) return; var def = DefOf(near); var (pos, vel) = SiteNext[near.Id]; var rot = SiteRot(near); var rp = s.Pos - pos; if (rp.Length > def.Envelope.Size.Length + 400) return;
        var lp = rot.Inv() * rp; var lq = rot.Inv() * s.Rot; var lv = rot.Inv() * (s.Vel - vel);
        // landing on the pad
        if (near.Def == "station" && s.Cleared && s.ClearedBy == near.Id && Now > s.Grace && s.Bay >= 0 && s.Bay < def.Berths.Count) /* a copy may hear of the clearance before the berth */
        {
            var b = def.Berths[s.Bay]; var d = lp - b.Pad; var nose = b.InDir(lq * D3.Forward);
            if (Math.Abs(d.X) < 5 && Math.Abs(d.Z) < 5 && d.Y is > -1.5 and < 2.5 && lv.Length < 6 && (lq * D3.Up).Y > 0.92 && nose.Z < -0.8)
            { s.Dock = DockState.Settling; s.DockT = 0; s.DockedAt = near.Id; s.DockFrom = lp; s.DockRot = lq; s.Autopilot = 0; s.CpuControl = false; s.Throttle = 0; s.Super = Sc.Off; s.Cleared = false; return; }
        }
        if (def.Rocks.Count > 0 && lv.Length > 60 && _r.Unit() < (lv.Length - 60) * 0.0012 * dt) s.Impact(lq * D3.Zero + new D3(_r.Range(-2, 2), 1, _r.Range(-9, 11)), 0.22, $"debris strike at {lv.Length:0} m/s inside a rock cluster", Now, ref _r);
        if (Contact(s, def, lp, lq, lv, rot, near.Name) is var hit && hit > Civ.RamSpeed) Rammed(s, near, hit);
    }

    /// <summary>The hull's spheres against a structure's solids and rocks, in its frame (lp, lq and lv the ship's place, turn and speed there; rot the structure's turn): the ship is pushed out of the deepest overlap, bounced, and hurt by a hard one.</summary>
    double Contact(Ship s, StructureDef def, D3 lp, Quat lq, D3 lv, Quat rot, string name)
    {
        double worst = 0; D3 wn = D3.Zero, wp = D3.Zero; double deepest = 0;
        foreach (var (hp, hr) in s.H.Spheres)
        {
            var c = lp + lq * hp;
            void Hit(D3 q, double r) { var d = c - q; double l = d.Length; if (l >= hr + r) return; double pen = hr + r - l; if (pen > deepest) { deepest = pen; wn = l < 1e-6 ? D3.Up : d / l; wp = hp; } }
            foreach (var b in def.Exterior.Count > 0 ? def.Exterior : def.Solids)
            {
                if (b.Box.Has(c)) { var bc = b.Box; double best = 1e9; D3 n = D3.Up; for (int k = 0; k < 3; k++) { var lo = c[k] - bc.Min[k]; var hi = bc.Max[k] - c[k]; if (lo < best) { best = lo; n = D3.Zero.With(k, -1); } if (hi < best) { best = hi; n = D3.Zero.With(k, 1); } } if (best + hr > deepest) { deepest = best + hr; wn = n; wp = hp; } }
                else Hit(b.Box.Closest(c), 0);
            }
            foreach (var k in def.Rocks) if ((c - k.Pos).Length < k.R + hr) { var (gap, n) = k.Touch(c); if (hr - gap > deepest) { deepest = hr - gap; wn = n; wp = hp; } }
        }
        if (deepest <= 0) return 0; worst = -lv.Dot(wn); s.Pos += rot * (wn * deepest);
        if (worst > 0)
        {
            s.Vel += rot * (wn * (worst * 1.25)); s.AngVel += new D3(_r.Range(-1, 1), _r.Range(-1, 1), _r.Range(-1, 1)) * Math.Min(1.2, worst * 0.03);
            if (worst > 2.5) { var e = worst * worst / 900; var from = s.Rot.Inv() * (rot * -wn); s.Impact(wp + from * 2, e, $"collision with {name} at {worst:0.0} m/s", Now, ref _r); Event("crash", s.Id, Math.Min(1, worst / 25)); foreach (var p in Aboard(s)) if (worst > 9) { Hurt(p, "torso", (worst - 9) * 2.2, "a collision"); Hurt(p, "head", (worst - 9) * 1.2, "a collision"); } if (s.Hull <= 0) Destroy(s, $"collision with {name} at {worst:0} m/s"); }
        }
        return worst;
    }
    /// <summary>A ship is lost. In open space what is left of her hold drifts as wreckage, and anybody aboard in a working suit is thrown clear to drift by it until rescued (<see cref="Bail"/>); the rest die with her. Into a world's ground or air (burn) nobody comes out.
    /// Law: the police or a navy took her, which voids her insurance (<see cref="Lost"/>).</summary>
    public void Destroy(Ship s, string cause, bool burn = false, bool law = false)
    {
        if (s.Destroyed || s.Safe || Mirror) return; var aboard = People.Where(p => p.Frame == s.Id && !p.Dead).ToList(); var wreck = burn ? null : Wreckage(s, aboard.Any(p => !InShipEnvelope(p) || SuitWorks(p) || p.God));
        s.Destroyed = true; s.Note(Now, "Ship lost: " + cause); Event("boom", s.Id, 1);
        foreach (var p in aboard) if (wreck != null && (!InShipEnvelope(p) || SuitWorks(p) || p.God)) Bail(p, s, wreck); else if (InShipEnvelope(p)) Kill(p, "your ship " + cause);
        Lost(s, cause, wreck, law);
    }
}
