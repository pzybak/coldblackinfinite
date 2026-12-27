namespace ColdBlack.Sim;

/// <summary>Names for what is built in a generated system, after the system or world it is in (unique in the galaxy), in the manner of whoever built it: the Authority numbers and files its stations, the Charter names them after its companies,
/// the Republics after people and hard luck, the Protectorate after forts. Each culture has its own syllables, so two powers' places do not sound alike.</summary>
public static class Naming
{
    static readonly Dictionary<string, (string[] a, string[] b, string[] c)> Syll = new()
    {
        ["Concord Authority"] = (new[] { "Ord", "Val", "Tess", "Cens", "Aur", "Prim", "Sev", "Lex", "Cur", "Mag" }, new[] { "a", "e", "i", "o" }, new[] { "ria", "tum", "lis", "nia", "dor", "nus", "ra", "ton" }),
        ["Halcyon Charter"] = (new[] { "Ash", "Pem", "Hale", "Wyn", "Cor", "Bel", "Gild", "Thorn", "Mere", "Lang" }, new[] { "", "er", "e", "ing" }, new[] { "ford", "ton", "wick", "ley", "mont", "hurst", "gate", "field" }),
        ["Hollow Republics"] = (new[] { "Grit", "Slag", "Dust", "Tin", "Cinder", "Rust", "Coal", "Hard", "Flint", "Gall" }, new[] { "" }, new[] { "town", "hole", "rest", "row", "pan", "drift", "end", "yard" }),
        ["Vanguard Protectorate"] = (new[] { "Kr", "Vor", "St", "Dr", "Gr", "Kh", "Br", "Tr" }, new[] { "a", "o", "u", "ae" }, new[] { "kov", "hal", "nek", "gard", "mir", "zan", "rek", "dun" }),
        ["The Drift"] = (new[] { "Scab", "Gut", "Rag", "Rot", "Bone", "Ash", "Hook", "Wick" }, new[] { "" }, new[] { "s", "heap", "hole", "nest", "pit" }),
    };
    /// <summary>A made-up word in a power's manner; the old neutral syllables for a power with none of its own.</summary>
    public static string Word(string faction, ref Rng r) { if (!Syll.TryGetValue(faction, out var s)) return StarSystem.Word(ref r); return r.Pick(s.a) + r.Pick(s.b) + r.Pick(s.c); }

    /// <summary>What each kind of station is called for, as the home system names them.</summary>
    static string Noun(string type) => type switch { "Refinery" => "Smelter", "Agri-ring" => "Gardens", "Foundry" => "Works", "Habitat" => "Warren", _ => "Exchange" };
    /// <summary>The company a kind of station belongs to most naturally, if one does.</summary>
    public static string? CompanyFor(string type) => type switch { "Refinery" => "Halden Metals", "Foundry" => "Tessaract Shipworks", "Agri-ring" => "Saint Clair Biomedical", "Trade hub" => "Ansel Freight", "Habitat" => "Sunfall Power", _ => null };

    /// <summary>An orbital station's name in its owner's manner, after its system (place): the owner's own word is still rolled, so nothing rolled after it moves.</summary>
    public static string Station(string faction, string type, ref Rng r, string place)
    {
        Word(faction, ref r); string w = place, n = Noun(type);
        return faction switch
        {
            "Concord Authority" => r.Chance(50) ? $"{w} {n} {r.Int(2, 19)}" : $"{w} Registry {n}",
            "Halcyon Charter" => r.Chance(55) && CompanyFor(type) is { } c ? $"{c.Split(' ')[0]} {w} {n}" : $"{w} {n}",
            "Hollow Republics" => r.Pick(new[] { $"{w} {n}", $"Free {w}", $"{w} Cooperative", $"Union {n} {w}" }),
            "Vanguard Protectorate" => r.Pick(new[] { $"Bastion {w}", $"Picket {w}", $"Fort {w} {n}", $"{w} Garrison" }),
            "The Drift" => r.Pick(new[] { $"{w} Squat", $"The {w} Hulk", $"{w}'s Den" }),   /* never the bare name: the star bears it */
            _ => $"{w} {n}",
        };
    }
    /// <summary>A camp on the ground in its owner's manner, after the world it stands on (place).</summary>
    public static string Camp(string faction, ref Rng r, string place)
    {
        Word(faction, ref r); string w = place;
        return faction switch
        {
            "Concord Authority" => $"{w} Licence {r.Int(10, 99)}",
            "Halcyon Charter" => $"{w} {r.Pick(new[] { "Claim", "Holding", "Concession" })}",
            "Hollow Republics" => $"{w} {r.Pick(new[] { "Diggings", "Camp", "Pit", "Shift" })}",
            "Vanguard Protectorate" => $"{w} {r.Pick(new[] { "Outpost", "Quarry", "Firebase" })}",
            _ => $"{w} {r.Pick(new[] { "Camp", "Diggings", "Claim", "Pit" })}",
        };
    }
    /// <summary>A lone station out at the edge of a system, after the system (place).</summary>
    public static string Edge(string faction, ref Rng r, string place) { Word(faction, ref r); return $"{place} {r.Pick(new[] { "Waystation", "Farpoint", "Lighthouse", "Last Stop" })}"; }
    /// <summary>A city's name in its founders' manner.</summary>
    public static string City(string faction, ref Rng r) => Word(faction, ref r);

    /// <summary>Ships lost in a system's past, for the wrecks of a dead or quiet one: the home list's and more.</summary>
    public static readonly string[] Lost = StarSystem.Lost.Concat(new[] { "Lean Season", "Promissory", "Hard Currency", "Margin of Error", "Last Instalment", "Writ of Passage", "Ballast and Bone", "Grace Period", "Sundry Items", "Closing Balance", "Absent Friends", "Due Diligence" }).ToArray();
}
