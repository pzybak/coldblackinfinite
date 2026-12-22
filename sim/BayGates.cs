namespace ColdBlack.Sim;

/// <summary>A gate for vehicles in the back wall of each bay of a port on the ground: a rover goes down a docked ship's ramp onto the bay floor and is driven out through it onto the port's grounds, and in again.
/// The bay is the airlock. Where the air outside cannot be breathed, the bay is pumped down before the gate opens (held while anybody without a suit is on its floor) and filled again after it shuts.</summary>
public partial class StructureDef
{
    /// <summary>The gate in a bay's own axes: through its back wall and the hangar wall behind it, between two piers.</summary>
    public static readonly Box GateBox = Box.Of(-13, -12, 0, 4.2, 4.0, 7.9);
    /// <summary>Where a rover comes down off a docked ship, in a bay's own axes, facing the gate.</summary>
    public static readonly D3 GateSpot = new(-8.6, 0, 5.95);
    /// <summary>The door of each bay's gate, by bay; empty where the bays have none.</summary>
    public List<int> Gates = new();
    /// <summary>A gate in the back wall of every bay: call before the shell is cut.</summary>
    void AddGates() { foreach (var b in Berths) { Gates.Add(Doors.Count); Doors.Add(new($"{b.Name} gate", b.Room, -1, b.Place(GateBox))); } }
    /// <summary>The hangar's outside, a box with a hole in its back wall at each bay's gate: the back wall's pieces, and the rest.</summary>
    IEnumerable<Box> GatedHangar(double x0, double x1, double y0, double y1, double z0, double z1)
    {
        double back = x0 + 1; yield return Box.Of(back, x1, y0, y1, z0, z1); double z = z0;
        foreach (var g in Gates.Select(i => Doors[i].Box).OrderBy(b => b.Min.Z)) { yield return Box.Of(x0, back, y0, y1, z, g.Min.Z); yield return Box.Of(x0, back, g.Max.Y, y1, g.Min.Z, g.Max.Z); z = g.Max.Z; }
        yield return Box.Of(x0, back, y0, y1, z, z1);
    }
}

public partial class World
{
    /// <summary>How near (m) a driven rover must come to a gate for it to open.</summary>
    public const double GateCall = 10;
    /// <summary>Whether door i of a frame is a bay's gate, and if so whether it is open: only while the ship in that bay has it open.</summary>
    bool? GateDoor(string frame, int i) { var d = FrameDef(frame); int k = d.Gates.IndexOf(i); return k < 0 ? null : InBay(frame, k) is { Dock: DockState.Docked, Gate: 2 }; }
    /// <summary>The way through a bay's gate, in the station's axes: from just inside to a little way out on the ground, as wide as the gate.</summary>
    static Box GateWay(BerthDef b, double outside) => b.Place(Box.Of(-13 - outside, -11.9, -1, 5, 4.0, 7.9));
    /// <summary>The gate of the bay a docked ship is in: wanted open while a rover its people may drive is being driven up to it, from either side, and kept open while anything stands in it.
    /// Opening, the bay is pumped down first where the air outside is unfit; shutting, it is filled again. True while the gate has the bay's air (the ship's own pumping waits).</summary>
    bool Gate(Ship s, SiteDef st, double dt)
    {
        var d = DefOf(st); if (d.Gates.Count <= s.Bay || s.Bay < 0) return false; var b = d.Berths[s.Bay]; var gate = d.Doors[d.Gates[s.Bay]].Box; var (fp, _, fr, _) = FramePose(st.Id); var inv = fr.Inv();
        bool want = false, inWay = false;
        foreach (var v in Rovers)
        {
            var l = inv * (RoverPose(v).pos - fp); if (gate.Grow(2.2).Has(l + D3.Up * 0.5)) inWay = true;
            if (v.Rider != "" && v.Def.Body.Max.Y <= TallInBay && Who(v.Rider) is { } r && May(r, s.Owner) && (l - gate.Center).With(1, 0).Length < GateCall) want = true;   /* not for one too tall for the bay */
        }
        foreach (var p in People) if (p.Frame == st.Id || p.Frame == st.Ground) if (gate.Grow(0.4).Has(p.Pos + D3.Up * 0.5)) inWay = true;
        bool fit = GroundBody(st.Ground) is >= 0 and var gb && Air.Fit(Sys.Bodies[gb]);
        switch (s.Gate)
        {
            case 0: if (!want) return false; s.Gate = 1; if (!Mirror) Say(s, fit ? $"{st.Name} control: opening the {b.Name.ToLower()} gate." : $"{st.Name} control: pumping {b.Name.ToLower()} down for the gate."); return true;
            case 1: if (!want) { s.Gate = 3; return true; } if (fit || Pump(s, 0, dt)) { s.Gate = 2; Event("door", s.Id, 1); } return true;
            case 2: if (!want && !inWay) { s.Gate = 3; Event("door", s.Id, 1); } return true;
            default: if (fit ? true : Pump(s, 1, dt)) s.Gate = 0; return true;
        }
    }
    /// <summary>Out through an open gate onto the ground: anybody in a port's frame who is outside its rooms and past the way through. True when it moved them.</summary>
    bool OutOfGate(Player p)
    {
        if (Site(p.Frame) is not { Ground: not "" } s || DefOf(s) is not { Gates.Count: > 0 } d || d.RoomAt(p.Pos + D3.Up * 0.6) >= 0) return false;
        foreach (var b in d.Berths) if (GateWay(b, 4.5).Has(p.Pos + D3.Up * 0.5)) return false; Carry(p, s.Ground); return true;
    }
    /// <summary>In from the ground through an open gate, into the port's frame. True when it moved them.</summary>
    bool IntoGate(Player p, SiteDef s, StructureDef d)
    {
        for (int k = 0; k < d.Gates.Count; k++) if (DoorIsOpen(s.Id, d.Gates[k]) && GateWay(d.Berths[k], 2.5).Has(p.Pos + D3.Up * 0.5)) { Carry(p, s.Id); return true; } return false;
    }
    /// <summary>The way down a docked ship's ramp onto the floor of her bay, facing its gate; null if the bay has no gate.</summary>
    (D3 at, D3 face)? GateDeploy(Ship s) { if (Site(s.DockedAt) is not { } st || DefOf(st) is not { Gates.Count: > 0 } d || s.Bay < 0 || s.Bay >= d.Berths.Count) return null; var b = d.Berths[s.Bay]; return (b.Place(StructureDef.GateSpot), b.OutDir(new D3(-1, 0, 0))); }
}
