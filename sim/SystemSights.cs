namespace ColdBlack.Sim;

public partial class StarSystem
{
    /// <summary>The kind of rock cluster with seams thick and rich in the rarer ores: more seams to a rock, more of them copper and rare earth (<see cref="StructureDef.Field(ulong, bool)"/>). Found mostly where nobody has mined yet.</summary>
    public const string RichField = "Rich asteroids";

    /// <summary>A generated system's wrecks and rock clusters, by its character: a dead system's wrecks gather round the world where it died, an empty one is all rock and a rich seam or two, a mining one has rocks to spare.
    /// A belt of rubble, where the system has one, holds clusters of its own round the star. Rolls from a stream of its own.</summary>
    static void Oddities(StarSystem s, List<double> belts, Body main)
    {
        var c = s.Character; var r = new Rng(Rng.Hash(s.Seed, "sights")); var planets = s.Bodies.Where(b => b.Parent == 0 && b.Kind != BodyKind.Star).ToList();
        int wrecks = c switch { Settled.Core => (int)r.Int(1, 2), Settled.Farming => (int)r.Int(1, 2), Settled.Industrial or Settled.Mining or Settled.Frontier => (int)r.Int(2, 3), Settled.Derelict => (int)r.Int(5, 7), _ => r.Chance(40) ? 1 : 0 };
        int fields = c switch { Settled.Core or Settled.Farming or Settled.Derelict => 2, Settled.Industrial or Settled.Frontier => 3, Settled.Mining => (int)r.Int(4, 5), _ => (int)r.Int(3, 5) };
        int rich = c switch { Settled.Mining => 2, Settled.Frontier => 1, Settled.Empty => (int)r.Int(1, 2), Settled.Industrial => r.Chance(30) ? 1 : 0, Settled.Derelict => r.Chance(40) ? 1 : 0, _ => 0 };
        var grave = c == Settled.Derelict ? new[] { main, r.Pick(planets) } : null;   /* where the system died: most of its wrecks drift there */
        var names = Naming.Lost.ToList();
        for (int i = 0; i < wrecks; i++)
        {
            var b = grave != null && r.Chance(75) ? r.Pick(grave) : r.Pick(planets); var name = names[(int)r.Int(0, names.Count - 1)]; names.Remove(name);
            var x = Site(ref r, s.Ref($"wk{i}"), s.Wreck("Derelict", Array.IndexOf(Naming.Lost, name)), "Derelict", "wreck", b, r.Int(24, 33) / 10.0); Clear(s, x, b); s.Sites.Add(x);
        }
        int f = 0; var giants = planets.Where(b => Air.Giant(b) || s.Bodies.Any(m => m.Parent == b.Id)).ToList();
        for (int i = 0; i < fields; i++, f++)
        {
            var b = giants.Count > 0 && r.Chance(60) ? r.Pick(giants) : r.Pick(planets); bool rc = f < rich && !belts.Any();
            Word(ref r); var x = Site(ref r, s.Ref($"fd{f}"), s.Numbered($"Rock cluster {s.Name}", r.Int(10, 99)), rc ? RichField : "Asteroids", "field", b, r.Int(36, 45) / 10.0); Clear(s, x, b); s.Sites.Add(x);
        }
        foreach (var au in belts)
        {   // clusters strung round the belt, the rich ones among them
            int m = (int)r.Int(3, 4); double lan = r.Range(0, Math.Tau), m0 = r.Range(0, Math.Tau); var star = s.Bodies[0];
            for (int i = 0; i < m; i++, f++)
            {
                bool rc = i < rich; var x = Site(ref r, s.Ref($"fd{f}"), $"{s.Name} Belt{(belts.Count > 1 ? $" {belts.IndexOf(au) + 1}" : "")}, cluster {Roman(i + 1)}", rc ? RichField : "Asteroids", "field", star, au * AU * r.Range(0.97, 1.03) / star.R);
                x.Incl *= 0.15; x.Lan = lan; x.M0 = m0 + i * Math.Tau / m + r.Range(-0.2, 0.2); s.Sites.Add(x);
            }
        }
        s.WrecksAtStart = wrecks; s.FieldsAtStart = f;
    }
}

public partial class StructureDef
{
    /// <summary>A rock cluster, rich or ordinary: a rich one has more seams to a rock and more of them copper and rare earth. The ordinary one is <see cref="Field(ulong)"/>, roll for roll.</summary>
    public static StructureDef Field(ulong seed, bool rich) => rich ? MakeField(seed, true) : Field(seed);
}
