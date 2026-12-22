namespace ColdBlack.Sim;

/// <summary>Sent to clients although it is not saved.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class NetAttribute : Attribute { }
/// <summary>Saved, but never sent with the rest: it travels another way, or not at all.</summary>
[AttributeUsage(AttributeTargets.Field | AttributeTargets.Property)] public sealed class NoNetAttribute : Attribute { }

/// <summary>A client's copy of the world. It is built from the seed, filled in by the server, and runs only what can be predicted: the clock, the ships, and the local player's own movement.</summary>
public partial class World
{
    /// <summary>Set on a copy. Nothing here may decide anything then: no damage, no docking clearance, no messages.</summary>
    public bool Mirror;
    public static World Copy(ulong seed) { var w = new World(seed) { Mirror = true }; w.Econ = Economy.Create(w.Sys); foreach (var s in w.Sys.Sites) if (s.Def == "wreck") w.Wrecks.Add(w.NewWreck(s)); return w; }

    /// <summary>One step of prediction. With only set, just that ship moves: used to run again through inputs the server had not seen yet.</summary>
    public void Follow(Player me, Ship? only = null, bool replay = false)
    {
        Seen(); BodyNext = Sys.Positions(Now + Dt); SiteNext = new(Sys.Sites.Count); foreach (var s in Sys.Sites) SiteNext[s.Id] = SiteAt(s, Now + Dt);
        if (replay) { if (only is { Destroyed: false }) Fly(only, Dt); } else { _scan++; foreach (var s in Ships) if (!s.Destroyed && s.SysId == SysHere) Fly(s, Dt); }
        BodyNow = BodyNext; SiteNow = SiteNext; BodyAt = Now + Dt; if (me.In.Use && me.HoldId != "" && !me.HoldDone) me.Hold += Dt; Move(me, Dt); ClearPlate(me); Now += Dt;
    }
    /// <summary>What a ship's position is best measured from: the place it is at, or the body it is near.</summary>
    public (string site, int body) Anchor(D3 pos) => Nearest(pos, 60000) is { } n ? (n.Id, -1) : ("", Enumerable.Range(0, Sys.Bodies.Count).MinBy(i => (BodyNow[i] - pos).Length - Sys.Bodies[i].R));
    public (D3 pos, D3 vel)? AnchorAt(string site, int body) => site != "" ? SiteNow.TryGetValue(site, out var s) ? s : null : body >= 0 && body < BodyNow.Length ? (BodyNow[body], Sys.BodyVel(body, Now)) : null;
    /// <summary>Where each ship is relative to whatever it is near, so the clock can be changed under them.</summary>
    public List<(Ship s, string site, int body, D3 rel)> Hang(Ship? but = null) => Ships.Where(s => !s.Destroyed && s != but).Select(s => { var (site, body) = Anchor(s.Pos); return (s, site, body, s.Pos - AnchorAt(site, body)!.Value.pos); }).ToList();
    public void Drape(List<(Ship s, string site, int body, D3 rel)> l) { foreach (var (s, site, body, rel) in l) if (AnchorAt(site, body) is { } a) { s.Pos = a.pos + rel; _grav.Remove(s.Id); } }
    public void SetClock(double now) { Now = now; Clockwork(); }
    /// <summary>Corrects the clock. Ships keep their place relative to whatever they are near.</summary>
    public void Retime(double now) { if (now == Now) return; var l = Hang(); SetClock(now); Drape(l); }
    /// <summary>Takes over the server's list of wrecks and rock clusters.</summary>
    public void TakeSites(List<SiteDef> roaming)
    {
        foreach (var old in Sys.Sites.Where(s => s.Def != "station").ToList()) if (roaming.All(r => r.Id != old.Id)) { Sys.Sites.Remove(old); Wrecks.RemoveAll(w => w.Id == old.Id); Fields.Remove(old.Id); SiteNow.Remove(old.Id); }
        foreach (var r in roaming) { int i = Sys.Sites.FindIndex(s => s.Id == r.Id); if (i >= 0) Sys.Sites[i] = r; else { Sys.Sites.Add(r); Open(r); } } _targets = null;
    }
    public void TakeDrops(IEnumerable<Drop> d) { Drops.Clear(); Drops.AddRange(d); _nDrops = -1; }
    public void TakeRovers(List<Rover> l) { Rovers.Clear(); Rovers.AddRange(l); }
    public void TakeModules(List<Module> l) { Modules.Clear(); Modules.AddRange(l); }
    public void TakeRigs(IEnumerable<Rig> r) { Rigs.Clear(); Rigs.AddRange(r); _nRigs = -1; }
    public void Moved(Ship s) => _grav.Remove(s.Id);
    /// <summary>Keeps the berth in step while a ship is in a station.</summary>
    public void Reseat(Ship s) { if (s.Landed) { Sit(s, 0); return; } if (s.Dock != DockState.Free && Site(s.DockedAt) != null) { if (s.Dock == DockState.Docked) Seat(s); else Docking(s, 0); } }
}
