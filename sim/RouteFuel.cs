namespace ColdBlack.Sim;

public partial class StarSystem
{
    /// <summary>A system's worlds and what kind of place it is (<see cref="Settled"/>), worked out the way <see cref="Generated"/> starts, without its stations, camps, cities or wrecks.</summary>
    public static StarSystem Sketch(Star star)
    {
        if (star.Id == ColdBlack.Sim.Hole.Id) return ColdBlack.Sim.Hole.System(star.Seed, star, true);
        var r = new Rng(Rng.Hash(star.Seed, "system")); Word(ref r); var s = new StarSystem { Id = star.Id, Seed = star.Seed, Name = star.Name, Sun = star.Kind, Owners = OwnersOf(star) };
        Worlds(s, star.Kind, ref r); Air.Fill(s); var q = new Rng(Rng.Hash(star.Seed, "settled")); s.Character = CharacterOf(s, star, ref q); return s;
    }
}

public partial class StarSystem
{
    /// <summary>Whether a ship can fill her tanks at this star: whether its system has a station in orbit (any station sells fuel). Worked out from the first rolls of its making, without building it; home and the first neighbour by building them.</summary>
    public static bool Fuelled(Star star)
    {
        if (star.Id == ColdBlack.Sim.Hole.Id) return false; if (star.Id is Home or Galaxy.Neighbour) return Generate(star.Seed, star.Id).Sites.Any(x => x.Def == "station" && x.Ground == "");
        var s = Sketch(star); if (s.Character == Settled.Empty || s.Bodies.All(b => b.Kind == BodyKind.Star)) return false; var r = new Rng(Rng.Hash(star.Seed, "stations")); return Plan(s, ref r).plan.Count > 0;
    }
}

public sealed partial class Galaxy
{
    readonly Dictionary<string, bool> _fuel = new();
    /// <summary>Whether a ship can fill her tanks at this star (<see cref="StarSystem.Fuelled"/>), remembered.</summary>
    public bool Fuelled(Star s) { lock (_fuel) if (_fuel.TryGetValue(s.Id, out var f)) return f; bool v = StarSystem.Fuelled(s); lock (_fuel) { if (_fuel.Count > 200000) _fuel.Clear(); _fuel[s.Id] = v; } return v; }
}

public sealed partial class Galaxy
{
    sealed class Label { public Star S = null!; public double G, F; public Label? Prev; }
    /// <summary>The search of <see cref="Search"/> with the fuel left carried along (labels rather than one node a star): costs and estimates as there; a label is dropped when another at the same star costs no more and has no less fuel.</summary>
    Star[]? Fueled(Star a, Star b, double reach, bool fewest, int most, double more, double tank, double fuel, double perLy, out bool gaveUp, CancellationToken ct = default)
    {
        gaveUp = false;
        double eps = 1e-4 / reach, D = (a.Ly - b.Ly).Length, w = D <= JumpDrive.ExactLy ? 1 : (D <= JumpDrive.FarLy ? JumpDrive.Greedy : JumpDrive.Greedier) * more;
        double H(D3 p) { double d = (p - b.Ly).Length; return fewest ? (w > 1 ? d / reach : Math.Ceiling(d / reach - 1e-9)) + eps * d : d; }
        double Cost(double ly) => fewest ? 1 + eps * ly : ly + 1e-6;
        var done = new Dictionary<string, double>(); var open = new Dictionary<string, (double g, double f)>(); var q = new PriorityQueue<Label, (double, double, long)>(); long seq = 0; int seen = 0;
        q.Enqueue(new Label { S = a, F = Fuelled(a) ? tank : fuel }, (w * H(a.Ly), H(a.Ly), seq++)); Label? end = null;
        while (q.TryDequeue(out var n, out _))
        {
            if (done.TryGetValue(n.S.Id, out var bf) && n.F <= bf + 1e-9) continue; done[n.S.Id] = n.F;   /* labels come off in order of cost: one with more fuel than the last is still worth going on from */
            if (n.S.Id == b.Id) { end = n; break; } if (++seen > most) { gaveUp = true; Searched = seen; return null; } if ((seen & 255) == 0) ct.ThrowIfCancellationRequested();
            double f = Fuelled(n.S) ? tank : n.F;
            foreach (var s in Jumps(n.S.Ly, reach, b))
            {
                if (s.Id == n.S.Id) continue; double ly = (s.Ly - n.S.Ly).Length, left = f - perLy * ly; if (left < -1e-9) continue; double g = n.G + Cost(ly);
                if (done.TryGetValue(s.Id, out var df) && left <= df + 1e-9) continue; if (open.TryGetValue(s.Id, out var o) && o.g <= g && o.f >= left - 1e-9) continue;
                if (!open.TryGetValue(s.Id, out o) || g < o.g) open[s.Id] = (g, left); q.Enqueue(new Label { S = s, G = g, F = left, Prev = n }, (g + w * H(s.Ly), H(s.Ly), seq++));
            }
        }
        Searched = seen; if (end == null) return null; var l = new List<Star>(); for (var x = end; x != null; x = x.Prev) l.Add(x.S); l.Reverse(); return l.ToArray();
    }
}
