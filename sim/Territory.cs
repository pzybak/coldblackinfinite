namespace ColdBlack.Sim;

/// <summary>Whose space a star lies in. <see cref="Owners"/> holds the powers with a hold on it, strongest first: one for a quiet system, two or three where they meet (<see cref="Contested"/>).
/// "The Drift" alone (<see cref="Lawless"/>) is a lawless gap or a pirate haven inside settled space; none at all (<see cref="Wild"/>) is the wild beyond it, which nobody claims.</summary>
public sealed record Claim(string[] Owners, bool Contested)
{
    public const string Drift = "The Drift";
    public bool Equals(Claim? o) => o is not null && Contested == o.Contested && Owners.AsSpan().SequenceEqual(o.Owners);
    public override int GetHashCode() => Owners.Aggregate(Contested ? 1 : 0, (h, x) => h * 31 + x.GetHashCode());
    /// <summary>Beyond settled space: nobody's.</summary>
    public static readonly Claim Wild = new(Array.Empty<string>(), false);
    /// <summary>The strongest power here, or "" in the wild.</summary>
    public string Owner => Owners.Length > 0 ? Owners[0] : "";
    /// <summary>Nobody's at all.</summary>
    public bool IsWild => Owners.Length == 0;
    /// <summary>Held by the Drift alone: no law, no customs, no traffic control.</summary>
    public bool Lawless => Owners.Length == 1 && Owners[0] == Drift;
}

/// <summary>One of the places a power holds: a capital, a colony, or (for the Drift) a haven, with how far its hold reaches and how strong it is.</summary>
public sealed record Holding(string Faction, D3 At, double Reach, double Strength, bool Capital);

/// <summary>Faction territory: each power holds space round its capital and its colonies, laid out from the galaxy's seed round home. Where two holds are near equal the space is contested; where every hold is weak inside settled space, the Drift has it; past <see cref="Frontier"/> it is wild.
/// Home's own system keeps the owners its generator gave it; the space round it is the old core, where the Authority, the Charter and the Republics meet.</summary>
public sealed partial class Galaxy
{
    /// <summary>How strong the strongest hold must be for a power to own a place, and how near the second must come to the first for it to be contested.</summary>
    public const double ClaimLeast = 0.15, ContestShare = 0.6;
    /// <summary>Below <see cref="ClaimLeast"/>, how much hold all the powers together must have on a place for it to be a lawless gap inside settled space (the Drift's) rather than the wild beyond it.</summary>
    public const double Fringe = 0.03;
    /// <summary>Light years from home past which no power has any hold: the wild.</summary>
    public const double Frontier = 320;
    public readonly List<Holding> Holdings = new();
    /// <summary>Home's claim: the core, shared by the powers whose stations are there.</summary>
    public static readonly Claim HomeClaim = new(new[] { "Concord Authority", "Halcyon Charter", "Hollow Republics" }, true);

    void Lay()
    {
        var r = new Rng(Rng.Hash(Seed, "powers")); double a0 = r.Range(0, Math.Tau);
        D3 Dir(double a, double y = 0) => new D3(DMath.Cos(a), y, DMath.Sin(a)).Norm();
        void Power(string f, double a, double ly, double reach, int colonies)
        {
            var cap = Dir(a, r.Range(-0.05, 0.05)) * ly; Holdings.Add(new(f, cap, reach, 1, true)); var at = cap; double head = a;
            for (int i = 0; i < colonies; i++)
            {
                head += r.Range(-0.9, 0.9); var step = Dir(head, r.Range(-0.12, 0.12)) * r.Range(40, 70); var next = at + step; if (next.Length < at.Length * 0.9) next = at - step * 0.5 + Dir(head + Math.PI / 2) * 30;
                if (next.Length > Frontier - 60) { next = next.Norm() * (Frontier - 60); head = DMath.Atan2(next.Z, next.X) + Math.PI * 0.6; }
                at = next; Holdings.Add(new(f, at, r.Range(60, 95), r.Range(0.6, 0.95), false)); if (r.Chance(30)) at = cap;
            }
        }
        // the old core round home
        Holdings.Add(new("Concord Authority", D3.Zero, 30, 0.75, false)); Holdings.Add(new("Halcyon Charter", D3.Zero, 30, 0.6, false)); Holdings.Add(new("Hollow Republics", D3.Zero, 30, 0.55, false));
        Power("Concord Authority", a0, 32, 130, 9); Power("Halcyon Charter", a0 + 2.3, 48, 130, 9); Power("Hollow Republics", a0 - 2.1, 62, 120, 10); Power("Vanguard Protectorate", a0 + r.Range(0.2, 0.5), 150, 130, 8);
        for (int i = 0; i < 7; i++) Holdings.Add(new(Claim.Drift, Dir(r.Range(0, Math.Tau), r.Range(-0.1, 0.1)) * r.Range(100, 260), r.Range(35, 55), r.Range(0.8, 1.2), false));
    }
    /// <summary>How strong one hold is at a distance: full at its middle, gone at its reach.</summary>
    static double Hold(Holding h, double d) { if (d >= h.Reach) return 0; double u = 1 - d * d / (h.Reach * h.Reach); return h.Strength * u * u; }
    /// <summary>Each power's hold on a place, summed over its holdings.</summary>
    public Dictionary<string, double> Influence(D3 at) { var d = new Dictionary<string, double>(); foreach (var h in Holdings) { double v = Hold(h, (h.At - at).Length); if (v > 0) d[h.Faction] = d.GetValueOrDefault(h.Faction) + v; } return d; }
    /// <summary>Whose space a place on the chart is: the powers that hold it, strongest first; the Drift in a weak gap inside the frontier; nobody beyond.</summary>
    public Claim ClaimAt(D3 at)
    {
        if (at.Length > Frontier + 70) return Claim.Wild; var l = _inf ??= new(); l.Clear();   /* Influence without a dictionary: the chart asks this for every pixel */
        foreach (var h in Holdings) { double v = Hold(h, (h.At - at).Length); if (v <= 0) continue; int i = 0; while (i < l.Count && l[i].f != h.Faction) i++; if (i < l.Count) l[i] = (h.Faction, l[i].v + v); else l.Add((h.Faction, v)); }
        double max = double.NegativeInfinity, sum = 0; foreach (var (_, v) in l) { max = Math.Max(max, v); sum += v; }
        if (l.Count == 0 || max < ClaimLeast) return at.Length < Frontier && sum >= Fringe ? new(new[] { Claim.Drift }, false) : Claim.Wild;
        l.Sort((a, b) => a.v != b.v ? b.v.CompareTo(a.v) : string.CompareOrdinal(a.f, b.f)); double top = l[0].v; int n = 0; while (n < l.Count && n < 3 && l[n].v >= ClaimLeast && l[n].v >= top * ContestShare) n++;
        if (n == 1) return _one.GetOrAdd(l[0].f, f => new(new[] { f }, false));   /* one power's: the same claim every time */
        var own = new string[n]; for (int i = 0; i < n; i++) own[i] = l[i].f; return new(own, own.Length > 1);
    }
    static readonly System.Collections.Concurrent.ConcurrentDictionary<string, Claim> _one = new();
    [ThreadStatic] static List<(string f, double v)>? _inf;
    /// <summary>The owners for a star's stations: the powers of its claim, strongest first; the Drift's for a lawless or wild star. Home's are its own and not asked for. A system generator hands its main station to the first and the rest round them in turn.</summary>
    public static string[] Owners(Star s) => s.Claim.IsWild ? new[] { Claim.Drift } : s.Claim.Owners;

    /// <summary>Each power's capital: the brightest ordinary star (F, G or K) near the middle of its capital hold, made on first use.</summary>
    public IReadOnlyList<(string faction, Star star)> Capitals => _caps ??= Holdings.Where(h => h.Capital).Select(h => (h.Faction, Near(h.At, 15).Select(x => x.s).Where(s => s.Id != StarSystem.Home && s.Id != Neighbour).OrderByDescending(s => s.Kind.Letter is 'F' or 'G' or 'K' && !s.Kind.Giant ? s.Kind.Lum : -1 / (1 + (s.Ly - h.At).Length)).FirstOrDefault() ?? Home)).ToList();
    List<(string, Star)>? _caps;
}
