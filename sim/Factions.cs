namespace ColdBlack.Sim;

/// <summary>What a faction thinks of somebody, read off their transponder: from hostile to honoured.</summary>
public enum Standing { Hostile = -2, Distrusted = -1, Neutral = 0, Trusted = 1, Honoured = 2 }

/// <summary>A faction's laws, as its stations enforce them.</summary>
/// <param name="Contraband">goods that may not be brought into its stations, each with the reason its customs give</param>
/// <param name="Scan">the chance a neutral transponder's hold is scanned on docking, 0 to 1. Zero means the faction keeps no customs at all; otherwise the distrusted and the wanted are always scanned</param>
/// <param name="TrustedScan">the same chance for a trusted or honoured transponder</param>
/// <param name="Fines">what its fines come to against the base amounts in <see cref="Civ"/></param>
/// <param name="BarsWanted">whether its stations refuse docking to a transponder with a warrant on it</param>
public record LawDef((string good, string why)[] Contraband, double Scan, double TrustedScan, double Fines, bool BarsWanted)
{
    /// <summary>Why a good is banned here, or null if it is not.</summary>
    public string? Banned(string good) { foreach (var (g, why) in Contraband) if (g == good) return why; return null; }
}

/// <summary>One of the hand-made powers. Keyed by name, so a system made from any seed can hand its stations to any of them.</summary>
/// <param name="Short">how its own people say it in a sentence: "the Authority"</param>
/// <param name="Colour">its colour, 0xRRGGBB, for the galaxy map's territories and borders: five hues well apart, so nobody has to tell two reds from each other (each power's own signs and flags are in client/src/Art.cs)</param>
/// <param name="Values">what it cares about, in a line</param>
/// <param name="Look">how its stations and cities look</param>
/// <param name="Sound">how they sound</param>
/// <param name="Jobs">the kinds of work it posts on its own stations' boards (<see cref="World"/>, FactionJobs.cs)</param>
/// <param name="Rival">the faction that takes it badly when you work for this one</param>
/// <param name="Hails">its traffic control, the first time a ship comes into its space</param>
/// <param name="Cleared">its customs, when a scanned hold is clean</param>
/// <param name="Security">what its security officers say when spoken to</param>
public record FactionDef(string Name, string Short, uint Colour, string Values, string Look, string Sound, LawDef Law, string[] Jobs, string Rival, string[] Hails, string[] Cleared, string[] Security)
{
    /// <summary>Whether it is a government that keeps any law at all.</summary>
    public bool Lawful => Law.Fines > 0;
}

/// <summary>The factions, their laws, and the numbers standing and law run on. Plain named constants: none of it is tuned by play yet.</summary>
public static class Civ
{
    // ---- standing: -100 to 100 per faction, 0 to start
    public const double Least = -100, Most = 100, HostileAt = -50, DistrustedAt = -15, TrustedAt = 15, HonouredAt = 50;
    /// <summary>Earned for one of a faction's own jobs. Ordinary contracts are the companies' work and earn none.</summary>
    public const double FactionJobRep = 4;
    /// <summary>Lost with a faction's rival for each of its faction jobs done.</summary>
    public const double RivalCut = 1;
    /// <summary>Lost for a faction job given up or let expire, and for a missed loan payment (with the faction of the lender's station).</summary>
    public const double QuitRep = -3, MissedRep = -4;
    // ---- crimes: base fines in credits (times the faction's Law.Fines) and the standing each costs
    /// <summary>Contraband found on docking: three times what the goods are worth here, at least this much. The goods are seized.</summary>
    public const int ContrabandLeast = 250; public const double ContrabandTimes = 3, ContrabandRep = -6;
    /// <summary>Firing a gun aboard a station or a ship berthed there.</summary>
    public const int ShotFine = 400; public const double ShotRep = -8;
    /// <summary>Shooting a person there.</summary>
    public const int AssaultFine = 1500; public const double AssaultRep = -20;
    /// <summary>Striking a station faster than this (m/s): a base fine and so much per m/s.</summary>
    public const double RamSpeed = 6, RamRep = -5; public const int RamFine = 200, RamPerMs = 50;
    /// <summary>Firing on another player's ship in a faction's space (one fine for each two minutes of it), and destroying her there.</summary>
    public const int ShipFireFine = 2500, ShipKillFine = 15000; public const double ShipFireRep = -25, ShipKillRep = -60;
    /// <summary>Destroying a player's ship where no faction keeps law: the word gets round every lawful power.</summary>
    public const double WildKillRep = -6;
    /// <summary>A fine unpaid this long (s) becomes a warrant.</summary>
    public const double Grace = 86400;
    /// <summary>What fuel and yard repairs cost at a faction's stations, by your standing with it (Hostile to Honoured).</summary>
    public static readonly double[] YardRate = { 1.3, 1.15, 1, 0.9, 0.8 };
    /// <summary>How near a station a ship comes before its traffic control hails her (m), and how near a patrol must fly to log a place's transponders.</summary>
    public const double HailRange = 60000, PatrolRange = 20000;

    public static Standing Step(double rep) => rep <= HostileAt ? Standing.Hostile : rep <= DistrustedAt ? Standing.Distrusted : rep >= HonouredAt ? Standing.Honoured : rep >= TrustedAt ? Standing.Trusted : Standing.Neutral;
    public static double Rate(Standing s) => YardRate[(int)s + 2];
    public static string Word(Standing s) => s.ToString();

    static readonly LawDef NoLaw = new(Array.Empty<(string, string)>(), 0, 0, 0, false);
    public static readonly FactionDef[] All =
    {
        new("Concord Authority", "the Authority", 0x4a86e8, "Order, records and debts paid on time. Everything licensed, taxed and logged.",
            "White panels numbered to the last bolt, cameras over every door, queue lines painted on the deck.", "A soft chime before every announcement, read out in three languages.",
            new(new[] { ("stim", "unlicensed stimulants") }, 1, 1, 1, true), new[] { "patrol", "seized", "clear" }, "Vanguard Protectorate",
            new[] { "Authority traffic control. Your transponder is logged; keep to the marked lanes.", "This is Concord Authority space. Transponders on, weapons stowed, debts current.", "Authority traffic. Flight plan noted. Have a safe and orderly day." },
            new[] { "Hold scanned and logged. Nothing to declare. Proceed to the concourse.", "Scan complete. Manifest matches. Thank you for your compliance.", "Hold logged. Nothing found. Your visit has been recorded." },
            new[] { "Authority space. Your transponder is logged, your face is logged, this conversation is logged. Have a safe day.", "Unattended baggage will be destroyed. Unattended people will be fined.", "Fines are payable at any credit office. Leave one a day and it becomes a warrant, and then you don't dock here.", "Stims are unlicensed in Authority space. Customs scan every hold, every time." }),
        new("Halcyon Charter", "the Charter", 0xf0b83c, "Contracts honoured and property respected. Rights come with shares, and shares come with money.",
            "Brass and dark glass, company crests on every bulkhead, the share index on every wall.", "A string quartet in the halls, and the index read out on the hour.",
            new(Array.Empty<(string, string)>(), 0.3, 0, 1.25, true), new[] { "consign", "insure", "requisition" }, "Hollow Republics",
            new[] { "Halcyon Charter traffic. Berths are allotted by account standing; yours is on file.", "Welcome to Charter space. Keep to the company lanes; damages are invoiced.", "Charter traffic control. Trade well, and settle your accounts before you leave." },
            new[] { "Spot check complete. Thank you for trading under the Charter.", "Random inspection complete. Nothing owing." },
            new[] { "Under the Charter everything has an owner. Most of it isn't you.", "Damages are invoiced at replacement cost. Plus the paperwork.", "Shareholders get the fast lane. Everybody else gets spot checks.", "Pay your fines at the credit office. The Charter turns debtors away at the dock." }),
        new("Hollow Republics", "the Republics", 0x35b58c, "Self-rule, fair shares and nobody's debt. Suspicious of companies and of their police.",
            "Patched plate, hand-painted signs, laundry on the gantries and union notices on every door.", "Radio music on the concourse, and the council's notices read by whoever is on shift.",
            new(Array.Empty<(string, string)>(), 0, 0, 0.6, false), new[] { "relief", "camp", "ground" }, "Halcyon Charter",
            new[] { "Republic traffic, go ahead. Nobody here is going to scan you, so don't make us.", "You're in the Republics now. Pay your way and mind the gantries.", "Republic control. Berths are first come, first served. Companies too." },
            Array.Empty<string>(),
            new[] { "No customs here. We trust you until you give us a reason.", "The council fines what the Authority would jail you for. Don't test that.", "Companies get a berth like anyone else. Just not a vote.", "The camps down on the moons are always short of something. Ask at the board." }),
        new("Vanguard Protectorate", "the Protectorate", 0xe0352b, "Discipline, strength, the border held. Buys weapons, ships and the people to fly them.",
            "Grey armour plate, stencilled unit numbers, sandbagged checkpoints at every hatch.", "Curfew bells, and orders read over the tannoy.",
            new(new[] { ("spirits", "spirits, under the dry law"), ("vintage", "wine, under the dry law") }, 1, 0.5, 1.5, true), new[] { "requisition", "clear", "patrol" }, "Concord Authority",
            new[] { "Protectorate picket. State your business and keep your guns cold.", "Martial law is in force in Protectorate space. Docking is a privilege.", "Picket control. You are being watched. Proceed." },
            new[] { "Hold inspected by the picket. Cleared.", "Inspection complete. Proceed to the checkpoint." },
            new[] { "Martial law. And the dry law: spirits are seized at the dock.", "The Protectorate pays well for arms, and better for pilots.", "A fine here is a test of loyalty. Pay it." }),
        new("The Drift", "the Drift", 0x8d6fb0, "Nothing owed to anybody. Pirates, scavenger clans and wreck-strippers.",
            "Welded scrap, film airlocks and work lamps strung on wire.", "Silence on the radio, until there isn't.",
            NoLaw, Array.Empty<string>(), "Concord Authority", Array.Empty<string>(), Array.Empty<string>(), new[] { "Who's asking?" }),
    };
    /// <summary>The faction by name. A name nobody wrote (or none) gets a quiet power with no law and no jobs of its own, so any generated system works.</summary>
    public static FactionDef Of(string name) { foreach (var f in All) if (f.Name == name) return f; return new(name, name, 0x8b8677, "", "", "", NoLaw, Array.Empty<string>(), "", Array.Empty<string>(), Array.Empty<string>(), Array.Empty<string>()); }
    /// <summary>The governments that register ships: a trader flies the flag it was registered under.</summary>
    public static readonly string[] Flags = { "Concord Authority", "Halcyon Charter", "Hollow Republics", "Vanguard Protectorate" };
    /// <summary>Which flag a trader flies: Ansel's fleet is registered with the Authority; independents wherever their owner found it cheapest.</summary>
    public static string Registry(Trader t) => t.Company == "Ansel Freight" ? Flags[0] : Flags[(int)(Rng.Hash(17, t.Name) % (ulong)Flags.Length)];
}
