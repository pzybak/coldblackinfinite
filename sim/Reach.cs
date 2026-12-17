namespace ColdBlack.Sim;

/// <summary>Works out which parts of a room a person can actually get to, so damage never lands somewhere that cannot be repaired.</summary>
public partial class StructureDef
{
    /// <summary>Drawn furniture without collision that still hides the wall behind it.</summary>
    public List<Box> Clutter = new();
    /// <summary>Floor set aside for cargo. Nothing that needs repairing lands behind it.</summary>
    public Box? Stow;
    List<D3>[]? _stand, _wall, _outer; const double EyeH = 1.62;
    public IReadOnlyList<D3> Standing(int room) { Survey(); return _stand![room]; }
    public IReadOnlyList<D3> OpenWall(int room) { Survey(); return _wall![room]; }
    /// <summary>Open wall with space behind it, not another room: where a hole can let air out.</summary>
    public IReadOnlyList<D3> OuterWall(int room) { Survey(); return _outer![room]; }

    bool Sees(D3 feet, D3 at)
    {
        var o = feet + new D3(0, EyeH, 0); var d = at - o; var l = d.Length; if (l > Player.Reach - 0.35) return false; d = d / l;
        foreach (var s in Solids) if (s.Box.Ray(o, d) < l - 0.07) return false; foreach (var s in Glass) if (s.Box.Ray(o, d) < l - 0.07) return false; foreach (var b in Clutter) if (b.Ray(o, d) < l - 0.07) return false; return !(Stow is { } w && w.Ray(o, d) < l - 0.07);
    }
    public bool CanReach(int room, D3 at) => Standing(room).Any(s => Sees(s, at));

    void Survey()
    {
        if (_wall != null) return; _stand = new List<D3>[Rooms.Count]; var wall = new List<D3>[Rooms.Count]; var outer = new List<D3>[Rooms.Count]; const double g = 0.15;
        for (int i = 0; i < Rooms.Count; i++)
        {
            var b = Rooms[i].Box; int nx = (int)(b.Size.X / g), nz = (int)(b.Size.Z / g); var free = new bool[nx + 1, nz + 1]; var seen = new bool[nx + 1, nz + 1]; D3 P(int x, int z) => new(b.Min.X + x * g, b.Min.Y, b.Min.Z + z * g); var q = new Queue<(int, int)>();
            for (int x = 0; x <= nx; x++) for (int z = 0; z <= nz; z++) { var p = P(x, z); var body = new Box(p + new D3(-0.3, 0.08, -0.3), p + new D3(0.3, 1.8, 0.3)); free[x, z] = !Solids.Any(s => s.Box.Hits(body)) && !(Stow is { } w0 && w0.Hits(body)); if (free[x, z] && Doors.Any(d => (d.A == i || d.B == i) && d.Box.Grow(0.5).Has(p + new D3(0, 0.6, 0)))) { seen[x, z] = true; q.Enqueue((x, z)); } }
            var st = new List<D3>(); while (q.TryDequeue(out var c)) { st.Add(P(c.Item1, c.Item2)); foreach (var (dx, dz) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) { int x = c.Item1 + dx, z = c.Item2 + dz; if (x < 0 || z < 0 || x > nx || z > nz || !free[x, z] || seen[x, z]) continue; seen[x, z] = true; q.Enqueue((x, z)); } }
            _stand[i] = st; wall[i] = new(); outer[i] = new();
            foreach (var (ax, side) in new[] { (0, -1), (0, 1), (2, -1), (2, 1) })
            {
                double len = ax == 0 ? b.Size.Z : b.Size.X; var n = ax == 0 ? new D3(side, 0, 0) : new D3(0, 0, side);
                for (double u = 0.25; u <= len - 0.25; u += 0.2) for (double y = 0.45; y <= 1.7; y += 0.2)
                    {
                        var p = ax == 0 ? new D3(side < 0 ? b.Min.X : b.Max.X, b.Min.Y + y, b.Min.Z + u) : new D3(b.Min.X + u, b.Min.Y + y, side < 0 ? b.Min.Z : b.Max.Z); var room = Box.At(p - n * 0.1, 0.34, 0.34, 0.34);
                        if (!Solids.Any(s => s.Mat is not ("prop" or "canopy") && s.Box.Has(p + n * 0.05)) || Doors.Any(d => d.Box.Grow(0.15).Has(p)) || Solids.Any(s => s.Mat == "prop" && s.Box.Hits(room)) || Fixtures.Any(f => f.Box.Hits(room)) || Clutter.Any(c => c.Hits(room)) || Stow is { } w && w.Hits(room)) continue;
                        if (st.Any(s => Sees(s, p))) { wall[i].Add(p); if (RoomAt(p + n * 0.4) < 0 && y >= 0.8) outer[i].Add(p); }
                    }
            }
        }
        _wall = wall; _outer = outer;
    }
    /// <summary>The closest repairable place to where the damage landed. Holes go on open wall; other damage only moves if it is out of reach.</summary>
    public D3 Repairable(int room, D3 at, bool hole)
    {
        var w = hole && OuterWall(room).Count > 0 ? OuterWall(room) : OpenWall(room); if (w.Count == 0 || !hole && CanReach(room, at)) return at; return w.MinBy(p => (p - at).LengthSq);
    }
}
