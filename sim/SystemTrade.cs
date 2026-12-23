namespace ColdBlack.Sim;

public partial class SiteDef
{
    /// <summary>What a station makes and uses on top of what its kind does, per hour: a generated system's leaning (a mining system's smelter takes in more ore and more food) and its rare goods. Applied when its books are opened (<see cref="Economy.Open"/>); saved with them after that.</summary>
    public (string g, double make, double use)[] Extra = Array.Empty<(string, double, double)>();
}

public partial class Economy
{
    /// <summary>How many traders a system's economy keeps: home's thirty, as ever; elsewhere five for each place that trades, up to thirty, and none where there is only one place to go.</summary>
    public static int TradersFor(StarSystem sys) { if (sys.Id == StarSystem.Home) return 30; int n = sys.Sites.Count(x => x.Def == "station"); return n < 2 ? 0 : Math.Min(30, n * 5); }
    /// <summary>Opens a new station's shelves for what its system leans it towards, before its kind's own (<see cref="Shelve"/>), so its rates are its kind's plus the leaning.</summary>
    void Lean(StationState st, SiteDef s, double scale)
    {
        foreach (var (g, mk, us) in s.Extra)
        {
            if (mk > 0) st.Made[g] = (Make[s.Type].FirstOrDefault(x => x.g == g).perHour + mk) * scale;
            if (us > 0) st.Used[g] = (Use[s.Type].FirstOrDefault(x => x.g == g).perHour + us) * DMath.Pow(scale, 0.4);
        }
    }
    /// <summary>Whether a station can post an ordinary haul: another station in orbit to take it to, and something it makes that goes by the load.</summary>
    static bool HaulFrom(StarSystem sys, StationState s) => sys.Sites.Any(x => x.Def == "station" && x.Id != s.Id && x.Ground == "") && s.Made.Keys.Any(g => Items.Get(g).Freight);
    /// <summary>A supply job for something the station uses: what a board posts when there is no other work to give. A lone camp's board fills with these.</summary>
    void Want(StarSystem sys, StationState s, SiteDef site, Contract c)
    {
        var goods = s.Used.Keys.Where(g => Items.Get(g).Price >= 9).OrderBy(g => s.Ratio(g)).Take(4).ToList(); if (goods.Count == 0) goods = s.Target.Keys.ToList(); c.Kind = "supply"; c.Good = R.Pick(goods); c.To = s.Id;
        var it = Items.Get(c.Good); c.Qty = (int)Math.Max(1, Math.Min(R.Int(4, 14), HullDef.Kestrel.Hold / it.Bulk)); c.Pay = (int)(Math.Max(s.Mid(c.Good), it.Price) * c.Qty * 1.35 + 250); c.Title = $"Supply {c.Qty}x {it.Name} to {site.Name}";
    }
    /// <summary>The kinds of station and the goods a station's books are opened with: for the checks on a generated system's economy.</summary>
    public static IEnumerable<string> Kinds => Make.Keys;
    /// <summary>What a kind of station makes and uses per hour, before any leaning.</summary>
    public static (string g, double perHour)[] MakesOf(string type) => Make[type];
    public static (string g, double perHour)[] UsesOf(string type) => Use[type];
}

public partial class StarSystem
{
    /// <summary>The goods only some systems make: skimmed from giants, smelted from rich seams, grown on farm rings, stripped from the dead. Everything else is made somewhere in every settled system.</summary>
    public static readonly string[] Rare = { "helium3", "iridium", "vintage", "relics" };

    /// <summary>What a station in a generated system makes and uses on top of its kind, by the system's character: where the leaning makes trade between systems worth a run.
    /// Mining systems sell ore and want food; farming systems sell food and want machines; industry wants ore and sells metal and parts; the core wants the rare goods and the dead sell relics.</summary>
    static (string, double, double)[] Leaning(StarSystem s, Settled c, string type, Body host, bool drift)
    {
        var l = new List<(string, double, double)>(); void A(string g, double mk, double us) => l.Add((g, mk, us)); bool giant = Air.Giant(host);
        if (drift) { A("scrap", 10, 0); A("relics", 0.8, 0); A("ration", 0, 6); A("water", 0, 8); A("arms", 0, 0.8); A("spirits", 0, 1.5); A("medkit", 0, 0.8); return l.ToArray(); }
        switch (c, type)
        {
            case (Settled.Mining, "Refinery"): A("ferrite", 14, 0); A("cuprite", 9, 0); A("rareearth", 3, 0); A("iridium", 0.6, 0); A("ration", 0, 8); A("water", 0, 10); A("organics", 0, 4); A("machine", 0, 1); if (giant) A("helium3", 1.2, 0); break;
            case (Settled.Mining, "Habitat"): A("ration", 0, 6); A("textile", 0, 3); A("vintage", 0, 0.3); A("spirits", 0, 1); break;
            case (Settled.Mining, "Trade hub"): A("ferrite", 8, 0); A("cuprite", 5, 0); A("ration", 0, 6); A("medkit", 0, 0.8); A("parts", 0, 2); break;
            case (Settled.Mining, "Outpost"): A("ferrite", 6, 0); A("cuprite", 4, 0); A("rareearth", 1.5, 0); A("ration", 0, 2); A("water", 0, 3); break;
            case (Settled.Farming, "Agri-ring"): A("organics", 10, 0); A("ration", 20, 0); A("textile", 5, 0); A("vintage", 1, 0); A("machine", 0, 1.5); A("electronics", 0, 1); A("chem", 0, 3); A("parts", 0, 1); break;
            case (Settled.Farming, "Trade hub"): A("organics", 6, 0); A("feast", 2, 0); A("steel", 0, 3); A("machine", 0, 1); A("wire", 0, 1.5); break;
            case (Settled.Farming, "Habitat"): A("vintage", 0.3, 0); A("electronics", 0, 0.6); break;
            case (Settled.Farming, "City"): A("vintage", 0.5, 0); A("organics", 6, 0); A("machine", 0, 1); break;
            case (Settled.Industrial, "Refinery"): A("steel", 8, 0); A("wire", 5, 0); A("ferrite", 0, 12); A("cuprite", 0, 8); A("ration", 0, 4); if (giant) A("helium3", 1.2, 0); break;
            case (Settled.Industrial, "Foundry"): A("machine", 3, 0); A("electronics", 2, 0); A("parts", 4, 0); A("organics", 0, 3); A("ration", 0, 5); A("helium3", 0, 0.6); A("iridium", 0, 0.4); break;
            case (Settled.Industrial, "Trade hub"): A("ration", 0, 4); A("vintage", 0, 0.3); A("relics", 0, 0.1); break;
            case (Settled.Industrial, "Habitat"): A("vintage", 0, 0.3); A("organics", 0, 3); break;
            case (Settled.Industrial, "City"): A("machine", 2, 0); A("vintage", 0, 0.4); A("organics", 0, 4); break;
            case (Settled.Core, "Trade hub"): A("vintage", 0, 0.5); A("iridium", 0, 0.3); A("relics", 0, 0.2); A("helium3", 0, 0.4); A("spirits", 0, 1); break;
            case (Settled.Core, "Foundry"): A("helium3", 0, 0.6); A("iridium", 0, 0.4); break;
            case (Settled.Core, "Habitat"): A("vintage", 0, 0.3); break;
            case (Settled.Core, "City"): A("vintage", 0, 0.6); A("relics", 0, 0.15); A("electronics", 2, 0); break;
            case (Settled.Frontier, _): A("ration", 0, 4); A("parts", 0, 1.5); A("o2can", 0, 2); A("medkit", 0, 0.5); if (type is "Outpost" or "Habitat") A("ferrite", 4, 0); break;
        }
        return l.ToArray();
    }
}
