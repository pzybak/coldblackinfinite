namespace ColdBlack.Sim;

/// <summary>The hauler's tail lift: parked beside a landed or docked ship of its owner's, it takes freight crates out of her hold onto its bed, as many as fit, without anybody carrying them.
/// At the far end they come off the bed one at a time into somebody's arms, as off a rover's tray.</summary>
public partial class World
{
    /// <summary>The ship whose crates a parked hauler's lift can reach, if any has crates and the bed has room.</summary>
    Ship? LiftFrom(Player p, Rover v)
    {
        if (!v.Def.Lift || v.Rider != "" || !May(p, v.Owner) || !TrayFits(v, Crate())) return null; var (vp, _) = RoverPose(v);
        return Ships.Where(x => (x.Landed || x.Dock == DockState.Docked) && !x.Destroyed && May(p, x.Owner) && x.Cargo.GetValueOrDefault("crate") > 0 && Reaches(x, v)).MinBy(x => EnvGap(x, vp));
    }
    /// <summary>A vehicle taller than this (m) does not fit under a bay's fittings: it is set down outside the gate, and loaded from there.</summary>
    public const double TallInBay = 2.0;
    /// <summary>Where a vehicle too tall for the bay is set down outside a docked ship's bay gate, on the grounds, facing away: null if her bay has no gate.</summary>
    (D3 at, D3 face)? GateOut(Ship s, VehicleDef k)
    {
        if (Site(s.DockedAt) is not { Ground.Length: > 0 } st || DefOf(st) is not { Gates.Count: > 0 } d || s.Bay < 0 || s.Bay >= d.Berths.Count) return null; var b = d.Berths[s.Bay];
        var l = b.Place(StructureDef.GateSpot + new D3(-6.6 - k.Body.Max.Z, 0, 0)); var o = b.OutDir(new D3(-1, 0, 0)); var (sp, _, sr, _) = FramePose(st.Id); var (gp, _, gr, _) = FramePose(st.Ground); var ginv = gr.Inv();
        var at = ginv * (sp + sr * l - gp); var fl = Floor(st.Ground, at); return (double.IsFinite(fl) ? at.With(1, fl) : at, (ginv * (sr * o)).With(1, 0).Norm());
    }
    /// <summary>Whether a parked vehicle stands where a ship can load it or its lift can reach her hold: beside her, or for one docked in a bay with a gate, just outside that gate.</summary>
    bool Reaches(Ship s, Rover v)
    {
        var (vp, _) = RoverPose(v); if (EnvGap(s, vp) < RoverLoad) return true; if (s.Dock != DockState.Docked || Site(s.DockedAt) is not { Ground.Length: > 0 } st) return false;
        if (DefOf(st) is { Gates.Count: 0, OutLock: >= 0 } cd) { var (cp, _, cr, _) = FramePose(st.Id); return (cr.Inv() * (vp - cp) - cd.Doors[cd.OutOut].Box.Center).With(1, 0).Length < 25; }   /* a camp's crane reaches the ground before its airlock */
        if (GateOut(s, v.Def) is not var (at, _)) return false;
        var (gp, _, gr, _) = FramePose(st.Ground); return (gp + gr * at - vp).With(1, 0).Length < 8;
    }
    static Drop Crate() => new() { Big = "crate", Items = new() { ["crate"] = 1 } };
    /// <summary>Crates from the ship's hold onto the bed, front first, until the bed or the hold has no more.</summary>
    void LiftLoad(Player p, Rover v, Ship s)
    {
        int n = 0; while (s.Cargo.GetValueOrDefault("crate") > 0 && TrayFits(v, Crate())) { var d = Crate(); double z = v.Def.TrayFront + v.Tray.Sum(x => SizeOf(x.Big).Z) + SizeOf(d.Big).Z / 2; d.Pos = new(0, v.Def.TrayFloor, z); v.Tray.Add(d); AddCargo(s, "crate", -1); n++; }
        if (n > 0) { Event("clunk", p.Id, 1); Tell(p, $"The lift took {(n == 1 ? "a crate" : $"{n} crates")} out of the hold of {s.Name}{(s.Cargo.GetValueOrDefault("crate") > 0 ? $"; {s.Cargo["crate"]} left in her" : "")}"); }
    }
}
