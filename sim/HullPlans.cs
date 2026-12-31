namespace ColdBlack.Sim;

/// <summary>Deck plans for the hulls after the Kestrel. Tessaract builds every hull from the same few modules (the flight deck, the life support bay, the airlock, the workshop bay and the engine room), so a module's furniture is taken from the Kestrel and moved, and only the rooms between them are drawn anew.</summary>
public partial class StructureDef
{
    /// <summary>Ships only: for each of the Kestrel's rooms, which room of this hull is the same module, and how far it has moved. -1 where this hull has none.</summary>
    public (int room, D3 off)[] Graft = Enumerable.Range(0, 8).Select(i => (i, D3.Zero)).ToArray();
    /// <summary>The point of the Kestrel in Kestrel room k, in this hull.</summary>
    public D3 From(int k, D3 p) => p + Graft[k].off;

    /// <summary>Starts a hull: its own rooms in order, each either a module from the Kestrel (kestrel room, offset) or a new room (name, box).</summary>
    static StructureDef Plan(string id, Box envelope, params (string name, int k, D3 off, Box box)[] rooms)
    {
        var d = new StructureDef { Id = id, Gravity = true, Envelope = envelope }; var k = Kestrel; d.Graft = Enumerable.Range(0, 8).Select(_ => (-1, D3.Zero)).ToArray();
        foreach (var (n, kr, off, b) in rooms) { if (kr >= 0) d.Graft[kr] = (d.Rooms.Count, off); d.Rooms.Add(new(n, kr >= 0 ? k.Rooms[kr].Box.Shift(off) : b)); }
        return d;
    }
    /// <summary>Finishes a hull: shell, cockpit glass, plating, the modules' furniture and every door's pads.</summary>
    void Finish(List<Box> plating, IEnumerable<Box> windows, int hub, int hold)
    {
        var k = Kestrel; var cuts = Doors.Select(x => x.Box).Concat(windows).ToList(); Shell(0.1, cuts, "wall");
        if (Graft[0].room >= 0)
        {   // the flight deck: glass from the sill up, as on the Kestrel
            var o = Graft[0].off; var bubble = Box.Of(-1.7, 1.7, Sill, 2.45, -9.1, -6.2).Shift(o);
            Solids = Solids.SelectMany(s => !s.Box.Hits(bubble) ? new[] { s } : s.Box.Minus(bubble).Where(b => b.Volume > 1e-6).Select(b => new Solid(b, s.Mat)).Append(new(new(new(Math.Max(s.Box.Min.X, bubble.Min.X), Math.Max(s.Box.Min.Y, bubble.Min.Y), Math.Max(s.Box.Min.Z, bubble.Min.Z)), new(Math.Min(s.Box.Max.X, bubble.Max.X), Math.Min(s.Box.Max.Y, bubble.Max.Y), Math.Min(s.Box.Max.Z, bubble.Max.Z))), "canopy"))).ToList();
            foreach (var b in new[] { Box.Of(-1.85, 1.85, -0.5, -0.1, -8.6, -6.1), Box.Of(-1.85, -1.7, -0.1, Sill, -8.6, -6.1), Box.Of(1.7, 1.85, -0.1, Sill, -8.6, -6.1) }) Cut(Solids, b.Shift(o), cuts, "hull");
            Solids.Add(new(Box.Of(-1.1, 1.1, -0.5, Sill, -9.9, -9.1).Shift(o), "canopy"));
        }
        foreach (var b in plating) Cut(Solids, b, cuts, "hull");
        int Home(D3 c) { for (int i = 0; i < 8; i++) if (k.Rooms[i].Box.Grow(0.15).Has(c)) return i; return -1; }
        foreach (var s in k.Solids.Where(s => s.Mat == "prop")) if (Home(s.Box.Center) is >= 0 and var h && Graft[h].room >= 0) Solids.Add(new(s.Box.Shift(Graft[h].off), "prop"));
        foreach (var b in k.Clutter) if (Home(b.Center) is >= 0 and var h && Graft[h].room >= 0) Clutter.Add(b.Shift(Graft[h].off));
        foreach (var f in k.Fixtures.Where(f => f.Kind != Fx.DoorPanel && f.Room >= 0 && Graft[f.Room].room >= 0))
        {
            if (f.Kind == Fx.Valve && f.Idx >= Rooms.Count) continue; var (r, o) = Graft[f.Room];
            Fixtures.Add(f with { Box = f.Box.Shift(o), Room = r, Name = f.Kind == Fx.Valve ? $"{Rooms[f.Idx].Name} air valve" : f.Name });
        }
        for (int i = 0; i < Doors.Count; i++)
        {   // a control pad each side of every door
            var b = Doors[i].Box; bool alongX = b.Size.X > b.Size.Z; var c = b.Center;
            if (alongX) { Prop($"door{i}a", Fx.DoorPanel, Box.At(new(c.X + b.Size.X / 2 + 0.12, 1.2, b.Min.Z - 0.02), 0.12, 0.2, 0.05), NZ, Doors[i].Name + " door", Doors[i].A, i, false); Prop($"door{i}b", Fx.DoorPanel, Box.At(new(c.X + b.Size.X / 2 + 0.12, 1.2, b.Max.Z + 0.02), 0.12, 0.2, 0.05), PZ, Doors[i].Name + " door", Doors[i].B, i, false); }
            /* a pad outside stands clear of the surround and the grab rail, which hid it from the side */
            else { double hz = b.Size.Z / 2 + 0.12; Prop($"door{i}a", Fx.DoorPanel, Box.At(new(b.Min.X - 0.02, 1.2, c.Z + hz), 0.05, 0.2, 0.12), NX, Doors[i].Name + " door", Doors[i].A, i, false); Prop($"door{i}b", Fx.DoorPanel, Box.At(new(b.Max.X + 0.02, 1.2, c.Z + hz + (Doors[i].B < 0 ? 0.38 : 0)), 0.05, 0.2, 0.12), PX, Doors[i].Name + " door", Doors[i].B, i, false); }
        }
        Bridge = Graft[0].room; HoldRoom = hold; Airlock = Graft[4].room; Engine = Graft[6].room; LockIn = Doors.FindIndex(x => x.Name == "Inner airlock"); LockOut = Doors.FindIndex(x => x.Name == "Outer airlock");
        Seat = From(0, Seat); Stand = From(0, Stand); ReactorFault = From(6, ReactorFault); PortX = Doors[LockOut].Box.Max.X; Devices = Wire(hub);
    }

    // =================================================================== Merlin: the light prospector
    static StructureDef? _merlin;
    public static StructureDef Merlin => _merlin ??= MakeMerlin();
    /// <summary>One long cabin you live and work in, the flight deck at its head, life support and the airlock off its sides, then the engine room and a short hold with both module bays.</summary>
    static StructureDef MakeMerlin()
    {
        D3 fd = new(0, 0, 2.2), port = new(-0.5, 0, 0), stbd = new(0.5, 0, 0);
        var d = Plan("merlin", Box.Of(-3.45, 3.45, -0.55, 2.95, -7.75, 11.05),
            ("Cockpit", 0, fd, default), ("Cabin", -1, default, Box.Of(-1.2, 1.2, 0, 2.4, -3.8, 3)), ("Life support", 3, port, default), ("Airlock", 4, stbd, default), ("Engineering", 6, D3.Zero, default), ("Cargo hold", -1, default, Box.Of(-1.8, 1.8, 0, 2.4, 7.2, 10.6)));
        double w = 0.5, h = 2.05;
        d.Doors.Add(new("Cockpit", 0, 1, Box.Of(-w, w, 0, h, -4, -3.8)));
        d.Doors.Add(new("Life support", 1, 2, Box.Of(-1.4, -1.2, 0, h, 0.5, 1.5)));
        d.Doors.Add(new("Inner airlock", 1, 3, Box.Of(1.2, 1.4, 0, h, -0.4, 0.6)));
        d.Doors.Add(new("Outer airlock", 3, -1, Box.Of(2.9, 3.4, 0, h, -0.5, 0.7)));
        d.Doors.Add(new("Engineering", 1, 4, Box.Of(-w, w, 0, h, 3, 3.2)));
        d.Doors.Add(new("Cargo hold", 4, 5, Box.Of(-w, w, 0, h, 7, 7.2)));
        // the cabin: bunk to port under a locker, galley and the ship computer to starboard, the interlock by the aft door
        d.Prop("bunk", Fx.Bunk, Box.Of(-1.2, -0.5, 0, 0.6, -3.68, -1.66), PX, "Bunk", 1); d.Prop("wardrobe", Fx.Wardrobe, Box.Of(-1.2, -0.78, 1.5, 2.07, -3.72, -2.1), PX, "Clothes locker", 1, 0, false);
        d.Prop("galley", Fx.Galley, Box.Of(0.55, 1.2, 0, 1.3, -3.68, -2.28), NX, "Galley", 1);
        d.Prop("term0", Fx.Terminal, Box.Of(0.5, 1.2, 0, 1.5, -1.7, -0.5), NX, "Ship computer", 1, 0);
        d.Prop("plc1", Fx.Plc, Box.Of(-1.2, -1.05, 1.2, 1.6, 2.2, 2.7), PX, "Door interlock PLC", 1, 1);
        d.Clutter.AddRange(new[] { Box.Of(-1.2, -0.5, 1.55, 2.05, -3.68, -2.18), Box.Of(0.85, 1.2, 1.4, 2.05, -3.68, -2.28) });
        foreach (var b in new[] { Box.Of(-1.2, -0.8, 1.52, 2.06, -3.72, -2.1), Box.Of(-1.2, -0.5, 0, 1.5, -3.78, -3.71), Box.Of(0.85, 1.2, 1.42, 2.06, -3.72, -2.28), Box.Of(-1.2, -0.95, 1.1, 1.25, -3.45, -3.3), Box.Of(-0.58, -0.5, 0.6, 2.06, -3.72, -3.25), Box.Of(-1.8, -1.62, 0.95, 1.6, 7.45, 8.15), Box.Of(1.38, 1.8, 0, 1.0, 7.3, 8.25), Box.Of(-1.2, -0.5, 0, 0.85, -1.72, -1.66) }) d.Solids.Add(new(b, "prop"));
        // the hold: both module bays, one each side, and the stowage between them
        d.Stow = Box.Of(-0.75, 0.75, 0, 1.8, 9.2, 10.6);
        d.Prop("hold", Fx.Hold, Box.Of(-1.8, -1.6, 1.0, 1.6, 7.4, 8.2), PX, "Cargo manifest", 5, 0, false);
        d.Prop("slot0", Fx.Slot, Box.Of(-1.8, -1.0, 0, 1.7, 8.4, 10.2), PX, "Module slot A", 5, 0);
        d.Prop("slot1", Fx.Slot, Box.Of(1.0, 1.8, 0, 1.7, 8.4, 10.2), NX, "Module slot B", 5, 1);
        var plating = new List<Box> {
            Box.Of(-3.4, 3.4, -0.5, -0.1, -3.9, 3.1), Box.Of(-3.4, 3.4, 2.5, 2.9, -3.9, 3.1), Box.Of(-2.9, 2.9, -0.5, -0.1, 3.1, 7.1), Box.Of(-2.9, 2.9, 2.5, 2.9, 3.1, 7.1), Box.Of(-2.3, 2.3, -0.5, -0.1, 7.1, 11), Box.Of(-2.3, 2.3, 2.5, 2.9, 7.1, 11),
            Box.Of(-3.4, -2.9, -0.1, 2.5, -1.1, 3.1), Box.Of(2.9, 3.4, -0.1, 2.5, -1.1, 3.1), Box.Of(-3.4, -1.3, -0.1, 2.5, -1.5, -1.1), Box.Of(1.3, 3.4, -0.1, 2.5, -1.5, -1.1), Box.Of(-1.7, -1.3, -0.1, 2.5, -3.9, -1.1), Box.Of(1.3, 1.7, -0.1, 2.5, -3.9, -1.1),
            Box.Of(-2.9, -2.5, -0.1, 2.5, 3.1, 7.1), Box.Of(2.5, 2.9, -0.1, 2.5, 3.1, 7.1), Box.Of(-2.3, -1.9, -0.1, 2.5, 7.1, 11), Box.Of(1.9, 2.3, -0.1, 2.5, 7.1, 11), Box.Of(-1.9, 1.9, -0.1, 2.5, 10.7, 11) };
                d.Finish(plating, Array.Empty<Box>(), 1, 5); d.Beds = new[] { new D3(-0.6, 0.05, 9.3), new D3(0.6, 0.05, 9.3) };
        return d;
    }

    // =================================================================== Pelican: the heavy lander
    static StructureDef? _pelican;
    public static StructureDef Pelican => _pelican ??= MakePelican();
    /// <summary>A crew deck forward with two bunks, a wide mess with every module bay off it, the engine room, and a hold twice the Kestrel's.</summary>
    static StructureDef MakePelican()
    {
        D3 fd = new(0, 0, -2.5), port = new(-1.2, 0, 0), stbd = new(1.2, 0, 0);
        var d = Plan("pelican", Box.Of(-4.15, 4.15, -0.55, 2.95, -12.45, 15),
            ("Cockpit", 0, fd, default), ("Quarters", -1, default, Box.Of(-2.4, 2.4, 0, 2.4, -8.5, -3.4)), ("Mess", -1, default, Box.Of(-1.9, 1.9, 0, 2.4, -3.2, 3)), ("Life support", 3, port, default), ("Airlock", 4, stbd, default), ("Workshop", 5, stbd, default), ("Engineering", 6, D3.Zero, default), ("Cargo hold", -1, default, Box.Of(-3.6, 3.6, 0, 2.4, 7.2, 14.4)));
        double w = 0.5, h = 2.05;
        d.Doors.Add(new("Cockpit", 0, 1, Box.Of(-w, w, 0, h, -8.7, -8.5)));
        d.Doors.Add(new("Quarters", 1, 2, Box.Of(-w, w, 0, h, -3.4, -3.2)));
        d.Doors.Add(new("Life support", 2, 3, Box.Of(-2.1, -1.9, 0, h, 0.5, 1.5)));
        d.Doors.Add(new("Inner airlock", 2, 4, Box.Of(1.9, 2.1, 0, h, -0.4, 0.6)));
        d.Doors.Add(new("Outer airlock", 4, -1, Box.Of(3.6, 4.1, 0, h, -0.5, 0.7)));
        d.Doors.Add(new("Workshop", 2, 5, Box.Of(1.9, 2.1, 0, h, 1.7, 2.7)));
        d.Doors.Add(new("Engineering", 2, 6, Box.Of(-w, w, 0, h, 3, 3.2)));
        d.Doors.Add(new("Cargo hold", 6, 7, Box.Of(-0.6, 0.6, 0, h, 7, 7.2)));
        // quarters: two bunks, one each side, galley and the ship computer forward
        d.Prop("bunk", Fx.Bunk, Box.Of(-2.4, -1.5, 0, 0.6, -6.2, -4.16), PX, "Bunk", 1);
        d.Prop("wardrobe", Fx.Wardrobe, Box.Of(-2.4, -1.98, 1.5, 2.07, -6.2, -4.58), PX, "Clothes locker", 1, 0, false);
        d.Prop("bunk2", Fx.Bunk, Box.Of(1.5, 2.4, 0, 0.6, -6.22, -4.2), NX, "Bunk", 1, 1);
        d.Prop("galley", Fx.Galley, Box.Of(-2.4, -1.75, 0, 1.3, -8.4, -7.0), PX, "Galley", 1);
        d.Prop("term0", Fx.Terminal, Box.Of(1.7, 2.4, 0, 1.5, -8.2, -7.0), NX, "Ship computer", 1, 0);
        d.Prop("plc1", Fx.Plc, Box.Of(-1.9, -1.75, 1.2, 1.6, -2.9, -2.4), PX, "Door interlock PLC", 2, 1);
        foreach (var b in new[] { Box.Of(-2.4, -2.0, 1.52, 2.06, -6.2, -4.58), Box.Of(2.0, 2.4, 1.52, 2.06, -5.8, -4.18), Box.Of(-2.4, -1.5, 0, 1.5, -6.26, -6.19), Box.Of(1.5, 2.4, 0, 1.5, -4.19, -4.12), Box.Of(-1.9, -0.43, 0, 0.76, -1.92, 0.12), Box.Of(-2.4, -2.05, 1.42, 2.06, -8.42, -6.98), Box.Of(1.28, 1.64, 0, 0.49, -7.78, -7.42), Box.Of(-1.45, -0.95, 0, 0.44, -4.06, -3.61), Box.Of(0.95, 1.45, 0, 0.44, -4.06, -3.61), Box.Of(-2.4, -2.15, 1.1, 1.25, -5.92, -5.8), Box.Of(-1.6, -1.5, 0.6, 2.06, -6.2, -5.74), Box.Of(2.15, 2.4, 1.1, 1.25, -4.58, -4.46), Box.Of(1.5, 1.6, 0.6, 2.06, -4.64, -4.18), Box.Of(-1.28, -1.02, 0.76, 0.92, -0.86, -0.74), Box.Of(-3.6, -3.42, 0.95, 1.6, 7.65, 8.35), Box.Of(-0.95, -0.85, 0, 1.8, 10.16, 14.4), Box.Of(-2.4, -1.5, 0, 0.85, -4.2, -4.14), Box.Of(1.5, 2.4, 0, 0.85, -6.24, -6.18) }) d.Solids.Add(new(b, "prop"));
        d.Clutter.AddRange(new[] { Box.Of(-2.4, -1.5, 1.55, 2.05, -6.16, -4.66), Box.Of(1.5, 2.4, 1.55, 2.05, -5.72, -4.22) });
        // the hold: tie-down floor, the manifest by the door, module bay B on the starboard wall
        d.Stow = Box.Of(-3.4, -0.9, 0, 1.8, 10.2, 14.2);
        d.Prop("hold", Fx.Hold, Box.Of(-3.6, -3.4, 1.0, 1.6, 7.6, 8.4), PX, "Cargo manifest", 7, 0, false);
        d.Prop("slot1", Fx.Slot, Box.Of(2.7, 3.6, 0, 1.7, 7.6, 9.4), NX, "Module slot B", 7, 1);
        var plating = new List<Box> {
            Box.Of(-4.1, 4.1, -0.5, -0.1, -3.3, 14.8), Box.Of(-4.1, 4.1, 2.5, 2.9, -3.3, 14.8), Box.Of(-2.9, 2.9, -0.5, -0.1, -8.7, -3.3), Box.Of(-2.9, 2.9, 2.5, 2.9, -8.7, -3.3),
            Box.Of(-4.1, -3.6, -0.1, 2.5, -1.1, 14.8), Box.Of(3.6, 4.1, -0.1, 2.5, -1.1, 14.8), Box.Of(-4.1, -1.9, -0.1, 2.5, -3.3, -1.1), Box.Of(2.1, 4.1, -0.1, 2.5, -3.3, -1.1), Box.Of(-2.9, -2.5, -0.1, 2.5, -8.7, -3.3), Box.Of(2.5, 2.9, -0.1, 2.5, -8.7, -3.3),
            Box.Of(-2.5, -1.7, -0.1, 2.5, -9.0, -8.6), Box.Of(1.7, 2.5, -0.1, 2.5, -9.0, -8.6), Box.Of(-3.6, 3.6, -0.1, 2.5, 14.5, 14.8), Box.Of(-3.6, -2.5, -0.1, 2.5, 3.1, 7.1), Box.Of(2.5, 3.6, -0.1, 2.5, 3.1, 7.1) };
                d.Finish(plating, Array.Empty<Box>(), 2, 7); d.Beds = new[] { new D3(2.55, 0.05, 2.2), new D3(2.0, 0.05, 8.5) };
        return d;
    }
}
