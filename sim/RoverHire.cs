namespace ColdBlack.Sim;

public partial class Rover
{
    /// <summary>For a hired rover: the port or camp it was hired from, and when. Empty for one somebody owns.</summary>
    public string HireFrom = ""; public double HiredAt;
}

/// <summary>Rovers for hire at the berth desk of a port or camp on the ground, for whoever has none of their own with them: a deposit down, so much an hour started, the rest of the deposit back when it is handed in, parked near the desk of any port or camp on the same world.
/// It is set down on the ground outside, by a bay's gate at a port or beside the outer door of a camp. It stays on its world: it does not go into a hold. Left out until the deposit is used up, the firm fetches it.</summary>
public partial class World
{
    /// <summary>The deposit, and what each hour started costs, cr.</summary>
    public const int HireDeposit = 1600, HireHour = 80;
    /// <summary>How near (m) the middle of a port or camp a hired rover must be parked to be handed in there.</summary>
    public const double HireReturn = 160;
    /// <summary>Whether this port or camp hires out rovers: any on the ground.</summary>
    public bool HiresRovers(string sid) => Site(sid) is { Ground.Length: > 0 };
    /// <summary>The rover somebody has on hire, if any.</summary>
    public Rover? HiredBy(Player p) => Rovers.FirstOrDefault(v => v.HireFrom != "" && v.Owner == p.Id);
    /// <summary>What a hired rover has cost so far, cr: every hour started, the deposit at most.</summary>
    public int HireDue(Rover v) => Math.Min(HireDeposit, HireHour * Math.Max(1, (int)Math.Ceiling((Now - v.HiredAt) / 3600 - 1e-9)));
    /// <summary>Whether a hired rover stands parked near enough to this port or camp to be handed in there.</summary>
    public bool HireNear(Rover v, string sid)
    {
        if (Site(sid) is not { Ground.Length: > 0 } s || v.Rider != "" || v.Passenger != "" || GroundBody(v.Frame) != GroundBody(s.Ground)) return false;
        var (sp, _, sr, _) = FramePose(s.Id); return (sr.Inv() * (RoverPose(v).pos - sp)).With(1, 0).Length < HireReturn;
    }

    /// <summary>A rover hired at this desk, set down outside. False, having said why, if it could not be.</summary>
    bool Hire(Player p, string sid, Func<int, bool> pay)
    {
        if (!HiresRovers(sid)) return false; if (HiredBy(p) != null) { Tell(p, "You already have a rover on hire"); return false; }
        var s = Site(sid)!; var spot = HireSpot(s); if (spot == null) { Tell(p, "No room outside to set a rover down just now"); return false; }
        if (!pay(HireDeposit)) return false; var (at, face) = spot.Value;
        Rovers.Add(new Rover { Id = $"rv{_nextRover++}", Owner = p.Id, OwnerName = p.Name, Frame = s.Ground, Pos = at, Rot = Quat.Look(face, D3.Up), HireFrom = sid, HiredAt = Now });
        Tell(p, s.Type == "City" ? $"A rover is waiting outside the gates. {HireHour} cr an hour, out of your deposit of {HireDeposit:#,0} cr" : $"A rover is waiting outside the outer door. {HireHour} cr an hour, out of your deposit of {HireDeposit:#,0} cr"); return true;
    }
    /// <summary>A hired rover handed in at this desk: what is left of the deposit back. False, having said why, if it could not be.</summary>
    bool HandIn(Player p, string sid)
    {
        if (HiredBy(p) is not { } v) return false; if (!HireNear(v, sid)) { Tell(p, "Park the rover outside first, with nobody in it"); return false; }
        if (v.Tray.Count > 0) { Tell(p, "Take what is on the tray off first"); return false; }
        int due = HireDue(v), back = HireDeposit - due; Rovers.Remove(v); Tidy(); p.Credits += back; Event("cash", p.Id, 1); Tell(p, $"Rover handed in: {due:#,0} cr for the hire, {back:#,0} cr of the deposit back"); return true;
    }
    /// <summary>Hired rovers whose deposit is used up are fetched, once nobody is in them; what was on the tray is set down where it stood.</summary>
    void Hires()
    {
        foreach (var v in Rovers.Where(v => v.HireFrom != "" && v.Rider == "" && v.Passenger == "" && Now - v.HiredAt >= HireDeposit / HireHour * 3600.0).ToList())
        {
            Enter(SysOf(v.Frame)); foreach (var d in v.Tray) { d.Frame = v.Frame; d.Pos = v.Pos + v.Rot * d.Pos.With(1, 0); d.Pos = d.Pos.With(1, Floor(v.Frame, d.Pos)); d.Id = _nextDrop++; d.Expires = Now + 3 * 86400; Lay(d); }
            Rovers.Remove(v); if (Who(v.Owner) is { } o) Tell(o, $"The deposit on your hired rover has run out. {NameOf(v.HireFrom)} has fetched it");
        }
    }
    /// <summary>Where a hired rover is set down, in the ground frame a port or camp stands in, and which way it faces: outside one of a port's gates, or to one side of a camp's outer door. Null if every place is taken.</summary>
    /// <summary>The ship of a player's docked at this place, if any: the one its berth desk can lift vehicles out of and into.</summary>
    public Ship? BerthedHere(Player p, string sid) => Ships.FirstOrDefault(x => x.Dock == DockState.Docked && x.DockedAt == sid && !x.Destroyed && May(p, x.Owner));
    /// <summary>A parked vehicle of the player's near enough to this place's outer door or gate for the crane to lift it into their ship docked here.</summary>
    public Rover? ParkedHere(Player p, string sid) => BerthedHere(p, sid) is { } s ? Rovers.FirstOrDefault(v => v.HireFrom == "" && v.Rider == "" && v.Passenger == "" && May(p, v.Owner) && Reaches(s, v)) : null;
    (D3 at, D3 face)? HireSpot(SiteDef s, VehicleDef? kind = null)
    {
        var K = kind ?? VehicleDef.Rover; var d = DefOf(s); var (sp, _, sr, _) = FramePose(s.Id); var (gp, _, gr, _) = FramePose(s.Ground); var ginv = gr.Inv(); var tries = new List<(D3 l, D3 h)>();
        if (d.Gates.Count > 0) foreach (var b in d.Berths) foreach (var side in new[] { 0.0, -5, 5 }) { var o = b.OutDir(new D3(-1, 0, 0)); tries.Add((b.Place(StructureDef.GateSpot + new D3(-14, 0, 0)) + o.Cross(D3.Up) * side, o)); }
        if (d.OutLock >= 0) { var b = d.Doors[d.OutOut].Box; foreach (var x in new[] { 6.0, -6, 10, -10 }) foreach (var z in new[] { 6.0, 10 }) tries.Add((new D3(b.Center.X + x, 0, b.Min.Z - z), new D3(0, 0, -1))); }
        foreach (var (l, h) in tries)
        {
            var at = ginv * (sp + sr * l - gp); var hd = (ginv * (sr * h)).With(1, 0).Norm(); var right = hd.Cross(D3.Up); var fl = Floor(s.Ground, at); if (!double.IsFinite(fl)) continue; at = at.With(1, fl);
            var (a, b2, c, e) = Wheels(s.Ground, at, hd, right, K); if (Math.Max(Math.Max(a, b2), Math.Max(c, e)) - Math.Min(Math.Min(a, b2), Math.Min(c, e)) > 0.8 || Belly(s.Ground, at, hd, right, K) > K.Body.Min.Y + 0.1) continue; at = at.With(1, (a + b2 + c + e) / 4);   /* nor sat on a boulder */
            var v = new Rover { Kind = K.Kind, Frame = s.Ground, Pos = at, Rot = Quat.Look(hd, D3.Up) }; if (RoverBlocked(new Player { Frame = s.Ground, Pos = at }, v, at + hd * 0.01, hd, right) is null && !Rovers.Any(o => o.Frame == s.Ground && (o.Pos - at).Length < 4)) return (at, hd);
        }
        return null;
    }
}
