namespace ColdBlack.Sim;

/// <summary>What one pilot has seen of a system nobody has charted, not yet sold: the star itself, the worlds passed close enough to scan, and those set down on.</summary>
public partial class Survey { public string Star = ""; public double At; public List<int> Seen = new(), Landed = new(); /* lost probes' data caches read there (sim/FindWork.cs) */ public int Caches; }
/// <summary>A system on everyone's chart: who sold its data first, when, and the worlds known there from every survey sold since.</summary>
public partial class Discovery { public string By = ""; public double At; public List<int> Seen = new(), Landed = new(); }

public partial class Player
{
    /// <summary>Surveys of uncharted systems this pilot has made and not sold: theirs to sell to the cartographers' guild, or keep secret.</summary>
    public List<Survey> Surveys = new();
}

/// <summary>Exploration: a system in faction space is charted already; one in the wild is not until somebody sells the cartographers' guild a survey of it. A ship's sensors survey an uncharted system as she goes: arriving charts the star, passing a world close scans it, setting down on one surveys it on the ground.
/// The pilot picks which surveys to sell at a guild desk; the first to sell a system puts their name on it for everyone. Whether a star sells fuel is known to every chart from afar (<see cref="Galaxy.Fuelled"/>), so routes can be planned; nothing else is until it is charted.</summary>
public partial class World
{
    /// <summary>Systems charted by somebody's survey, by star id: shared by everyone, saved.</summary>
    public Dictionary<string, Discovery> Discovered = new();
    /// <summary>How close a ship must pass a world to scan it, in its radii, and the least distance however small the world.</summary>
    public const double ScanRadii = 40, ScanLeast = 2e7;
    /// <summary>What the guild pays: for a system, for each world scanned, for each set down on; a share of it for a system somebody charted first; and the more the further from home.</summary>
    public const int ChartPay = 450, WorldPay = 120, LandPay = 380; public const double ChartedShare = 0.25, PayPerLy = 1.0 / 150;

    /// <summary>Whether a star is on everyone's chart: claimed by a faction (they have charted their own), or charted by a survey sold.</summary>
    public bool ChartedStar(string id) => Discovered.ContainsKey(id) || Stars.Get(id) is { } s && !s.Claim.IsWild;
    /// <summary>Whether a station has a cartographers' guild desk: every orbital station in a frontier system, the home system's first station, and two in five of the rest.</summary>
    public bool Guild(string site)
    {
        var st = Site(site); if (st == null || st.Def != "station" || st.Ground != "") return false; if (site == StarSystem.Home + "/st0") return true;
        var sys = SystemFor(StarSystem.SystemOf(site)).Sys; return sys.Character == Settled.Frontier || Rng.Hash(Seed, "guild" + site) % 5 < 2;
    }
    /// <summary>What a survey would fetch at the guild now.</summary>
    public int SurveyValue(Survey v)
    {
        var s = Stars.Get(v.Star); if (s == null) return 0; Discovered.TryGetValue(v.Star, out var d);
        int worlds = v.Seen.Count(i => d == null || !d.Seen.Contains(i)), ground = v.Landed.Count(i => d == null || !d.Landed.Contains(i));
        int detail = v.Detail.Count(i => d == null || !d.Detail.Contains(i)); double pay = (d == null ? ChartPay : ChartPay * ChartedShare) + (v.Star == Hole.Id ? (d == null ? Hole.Pay : Hole.Pay * ChartedShare) : 0) + worlds * WorldPay + ground * LandPay + v.Caches * CachePay + detail * DetailPay; return (int)Math.Round(pay * (1 + (s.Ly - Stars.Home.Ly).Length * PayPerLy) / 10) * 10;
    }
    Survey SurveyOf(Player p, string star) { var v = p.Surveys.FirstOrDefault(x => x.Star == star); if (v == null) { v = new Survey { Star = star, At = Now }; p.Surveys.Add(v); } return v; }

    /// <summary>On arriving in a system: an uncharted one starts a survey, and the first time this pilot has seen it says so.</summary>
    void Arrived(Ship s)
    {
        if (Mirror || Who(s.Owner) is not { } p) return; if (Sys.Hole) HoleHello(s); bool charted = ChartedStar(s.SysId); if (charted && !Surveying(p, s.SysId)) return; bool fresh = p.Surveys.All(x => x.Star != s.SysId); SurveyOf(p, s.SysId);   /* a guild survey job surveys a system charted since it was taken */
        if (fresh && !charted) Event("discover", p.Id, 0, StarOf(s.SysId).Name);
    }
    /// <summary>Every second in each running system: owned ships in an uncharted system scan the worlds they pass and survey those they set down on.</summary>
    void Scans()
    {
        Sensing(); if (Mirror || _scan % 60 != 0) return; bool charted = ChartedStar(Sys.Id); if (charted && !Players.Any(p => Surveying(p, Sys.Id))) return;
        foreach (var s in Ships)
        {
            if (s.SysId != Sys.Id || s.Jumping == 2 || Who(s.Owner) is not { } p || charted && !Surveying(p, Sys.Id)) continue; Survey? v = null; double reach = WorldReach(s);   /* an active scan reaches further */
            for (int i = 1; i < Sys.Bodies.Count && i < BodyNow.Length; i++)
            {
                var b = Sys.Bodies[i]; double d = (BodyNow[i] - s.Pos).Length;
                if (d < Math.Max(ScanLeast, b.R * ScanRadii) * reach) { v ??= SurveyOf(p, Sys.Id); if (!v.Seen.Contains(i)) { v.Seen.Add(i); Event("discover", p.Id, 1, b.Name); } }
                if (s.Landed && d < b.R * 1.1) { v ??= SurveyOf(p, Sys.Id); if (!v.Landed.Contains(i)) { v.Landed.Add(i); Event("discover", p.Id, 2, b.Name); } }
            }
        }
    }
    /// <summary>Sells surveys to the guild desk the pilot is at: one star's, or all of them with "". The first to sell a system charts it under their name.</summary>
    void SellCharts(Player p, string sid, string star)
    {
        if (!Guild(sid)) { Tell(p, "No cartographers' guild here"); return; } int got = 0, n = 0; var first = new List<string>();
        foreach (var v in p.Surveys.Where(x => star == "" || x.Star == star).ToList())
        {
            int pay = SurveyValue(v); got += pay; n++; p.Surveys.Remove(v);
            if (Record(p, v)) first.Add(StarOf(v.Star).Name);
        }
        if (n == 0) return; Earn(p, got, $"{n} survey{(n > 1 ? "s" : "")} sold"); Tell(p, $"Cartographers' guild: {n} survey{(n > 1 ? "s" : "")} bought for {got:#,0} cr" + (first.Count > 0 ? $". First to chart {string.Join(", ", first)}" : ""));
        foreach (var f in first) Event("charted", p.Id, 0, f);
    }
}
