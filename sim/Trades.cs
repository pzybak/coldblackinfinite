namespace ColdBlack.Sim;

/// <summary>What people with one kind of job wear and how they stand. Kit lists, for each choice of a look, the values it is picked from; one named twice is picked twice as often. Holds is a model from art/staff.py, or "".</summary>
public record Trade(string Name, string Stands, string Holds, string Kit)
{
    public readonly (Sty part, int[] from)[] Picks = Kit.Split(';', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).Select(x => x.Split(' ')).Select(x => (Enum.Parse<Sty>(x[0]), x.Skip(1).Select(int.Parse).ToArray())).ToArray();
}

/// <summary>The looks of the people who work and wait on stations: made from the same pieces as a player's (<see cref="Styles"/>). The job says what they wear; the station and the person's own number say which of it, and whose face they have. Only looks: nothing in the simulation asks for them.</summary>
public static class Trades
{
    // cloths: 0 slate, 1 umber, 2 blue, 3 ochre, 4 moss, 5 charcoal, 6 bone; straps: 0 black, 1 brown, 2 khaki, 3 tan, 4 navy
    static readonly Trade[] All =
    {
        new("docker", "belt", "", "Top 8 8 8 0; TopMain 3 1 5; TopStraps 0 3; Legs 0 1; LegsMain 5 1; Boots 1; BootsMain 0 1; Gear 4; Hat 3 3 0"),
        new("porter", "rest", "", "Top 0 1; TopMain 0 1; Legs 0; LegsMain 5 0; Boots 1; Gear 1; Neck 2"),
        new("clerk", "pad", "staff_pad", "Top 4 5 11; TopMain 2 2 5; TopStraps 0 4; Legs 1; LegsMain 5; Gear 0; Neck 2 0"),
        new("agent", "clasp", "", "Top 11 5; TopMain 5 1 2; TopStraps 0 1; Legs 1; LegsMain 5 1; Gear 0; Neck 1 2 0"),
        new("broker", "clasp", "", "Top 11 4; TopMain 1 5 3; TopStraps 1 0; Legs 1; LegsMain 5; Gear 0; Neck 1 0"),
        new("buyer", "pad", "staff_pad", "Top 1 11; TopMain 1 0 4; Legs 0 1; Gear 0; Neck 2"),
        new("banker", "clasp", "", "Top 5; TopMain 5; TopStraps 0; Legs 1; LegsMain 5; BootsMain 0; Gear 0; Neck 0"),
        new("guard", "back", "", "Top 9; TopMain 5 2; TopStraps 0; Legs 2; LegsMain 5; LegsStraps 0; Boots 2; BootsMain 0; Hat 5 5 0"),
        new("warden", "back", "", "Top 2; TopMain 5 1; TopStraps 0; Legs 2; LegsMain 5; Boots 1; BootsMain 0; Hat 0 2; Face 0 1"),
        new("medic", "clasp", "", "Top 10; TopMain 6; TopStraps 4 0; Legs 0; LegsMain 6 0; Gear 0; Hat 0 2"),
        new("nurse", "pad", "staff_pad", "Top 10; TopMain 6; TopStraps 4; Legs 0; LegsMain 6 2; Gear 0; Hat 2 0"),
        new("cook", "counter", "", "Top 10 0; TopMain 6 1 0; TopStraps 1 0; Legs 0; LegsMain 5; Gear 0"),
        new("bar", "mug", "staff_mug", "Top 6 0; TopMain 5 1; TopStraps 1; Legs 1; LegsMain 5; Gear 0"),
        new("trader", "counter", "", "Top 6 1 0; TopMain 1 3 4; Legs 0 1; Gear 1 0; Neck 1 0"),
        new("furnace", "rod", "staff_rod", "Top 8 2; TopMain 1 3; TopStraps 1 0; Legs 2; LegsMain 1 5; Boots 1; BootsMain 0; Hat 3; Face 1"),
        new("grower", "tray", "staff_tray", "Top 0 6 0; TopMain 4 6 4; TopStraps 2 1; Legs 0; LegsMain 4 1; Boots 1; BootsMain 1 2; Gear 1; GearMain 1 2; Hat 0 4 0"),
        new("fitter", "work", "staff_key", "Top 0 10 0; TopMain 0 2 1; Legs 0 2; LegsMain 0 5; Boots 1; Gear 4 1; Hat 1 3 1"),
        new("foreman", "pad", "staff_pad", "Top 1 8; TopMain 3 0; Legs 0 1; LegsMain 5; Boots 1; Gear 1; Hat 3"),
        new("painter", "spray", "staff_gun", "Top 0; TopMain 6; TopStraps 2; Legs 0; LegsMain 6; Boots 1; Gear 0; Hat 1; Face 1"),
        new("hauler", "rest", "", "Top 1 0 1; TopMain 1 0 5; Legs 0 1; LegsMain 5 1; Boots 1; Gear 1 0; Neck 0 1"),
        new("drinker", "mug", "staff_mug", "Top 1 0 6; TopMain 1 0 4; Legs 0; Boots 1; Gear 0"),
        new("sleeper", "asleep", "", "Top 6 0 1; TopMain 1 0 5; Legs 0; Gear 0; Hat 4 0"),
        new("pilot", "belt", "", "Top 0 1; TopMain 0 2; Legs 0 2; Boots 0; Gear 3 1; Hat 2 0"),
        new("officer", "pad", "staff_pad", "Top 9 4; TopMain 2; TopStraps 4 0; Legs 1; LegsMain 5; BootsMain 0; Gear 0; Hat 0 2"),
        new("courier", "rest", "", "Top 0 1; TopMain 2 3 1; Legs 1; Boots 0; Gear 2; Hat 1 0"),
        new("keeper", "clasp", "", "Top 3 7; TopMain 6 1 3; Legs 1; Gear 0; Hat 0 4"),
        new("traveller", "rest", "", "Top 1 3 4 5 6 7 11; TopMain 0 1 2 3 4 5 6; Legs 0 1; LegsMain 0 1 5; Gear 2; Neck 0 1; Hat 0 0 0 1 4"),
        new("local", "clasp", "", "Top 0 1 3 6 7 11; TopMain 0 1 2 3 4 5 6; Legs 0 1; LegsMain 0 1 5; Gear 0 1; Neck 0 1; Face 0 0 0 1; Hat 0 0 0 4"),
    };
    static readonly Dictionary<string, Trade> ByName = All.ToDictionary(t => t.Name);
    /// <summary>The kind of work a job is, or null for a job nobody has listed.</summary>
    static string? Kind(string job) => job switch
    {
        "Dockhand" => "docker", "Porter" => "porter", "Berth clerk" or "Draughtsman" or "Fuel clerk" => "clerk", "Shipping agent" or "Clerk on a break" => "agent", "Broker" => "broker", "Ore buyer" or "Buyer with a clipboard" or "Surveyor" => "buyer", "Loan officer" => "banker", "Security" => "guard", "Block warden" => "warden",
        "Medic" or "Dentist" or "Doctor" => "medic", "Nurse" => "nurse", "Cook" or "Tea keeper" => "cook", "Bartender" or "Barkeep" => "bar", "Stallkeeper" or "Storekeeper" or "Market trader" or "Scrap sorter" => "trader", "Furnace hand" or "Caster" or "Charger" => "furnace", "Grower" or "Picker" or "Herbalist" or "Nursery hand" or "Seed keeper" => "grower",
        "Fitter" or "Plater" or "Repairer" or "Mechanic" => "fitter", "Line chief" => "foreman", "Painter" => "painter", "Off-shift hauler" or "Furnace hand, off shift" or "Driller off shift" or "Stevedore off shift" or "Driller suiting up" or "Water carrier" => "hauler", "Drunk" => "drinker", "Asleep on their feet" => "sleeper",
        "Pilot between ships" => "pilot", "Customs officer" => "officer", "Courier" => "courier", "Shrine keeper" => "keeper", "Waiting passenger" or "Traveller waiting" or "Visitor" => "traveller", "Customer" or "Tile player" or "Neighbour" or "Tenant" or "Lodger" => "local", _ => null
    };
    static int N(ref Rng r, int lo, int hi) => (int)r.Int(lo, hi);
    public static bool Known(string job) => Kind(job) != null;
    public static Trade Of(string job) => ByName[Kind(job) ?? "traveller"];

    /// <summary>For each head (art/figures/heads.py): whether it is a woman's, and the skin tones it is given.</summary>
    static readonly (bool woman, int light, int dark)[] Heads = { (false, 0, 2), (true, 1, 4), (false, 4, 7), (true, 0, 2), (true, 4, 7), (false, 1, 4), (false, 1, 4), (true, 0, 3), (true, 4, 7), (false, 0, 3), (false, 1, 3), (false, 4, 7) };
    /// <summary>What people who do not wear a uniform lean towards on each kind of station: colours of cloth, and how often (percent) a scarf, a hood and a mask.</summary>
    static (int[] cloth, int scarf, int hood, int mask) Ways(string station) => station switch
    {
        "Refinery" => (new[] { 1, 3, 5 }, 10, 5, 25), "Agri-ring" => (new[] { 4, 6, 6 }, 10, 10, 0), "Foundry" => (new[] { 0, 5, 3 }, 10, 5, 10), "Habitat" => (new[] { 1, 5, 4 }, 35, 25, 25), "Outpost" => (new[] { 3, 0, 1 }, 35, 10, 15), "City" => (new[] { 6, 2, 0 }, 15, 0, 0), _ => (new[] { 5, 2, 1 }, 20, 0, 0)
    };
    static bool Civil(string kind) => kind is "traveller" or "local" or "drinker" or "hauler" or "sleeper" or "trader" or "courier";

    /// <summary>A person's face and build, from a number. <paramref name="turn"/> goes through the heads one after another, so twelve people standing about have twelve faces.</summary>
    static Style Body(ref Rng r, int turn)
    {
        var s = new Style(); s[Sty.Head] = turn % Heads.Length; var (woman, light, dark) = Heads[s[Sty.Head]]; s[Sty.Shape] = woman ? 1 : 0; s[Sty.Skin] = N(ref r, light, dark); s[Sty.Eyes] = s[Sty.Skin] > 3 ? 0 : N(ref r, 0, 5);
        s[Sty.Age] = N(ref r, 8, 88); int[] men = { 0, 0, 2, 2, 5, 5, 6, 4 }, women = { 1, 1, 3, 3, 3, 2, 5, 4 }; s[Sty.Hair] = (woman ? women : men)[N(ref r, 0, 7)]; s[Sty.HairColour] = s[Sty.Skin] > 3 ? N(ref r, 0, 1) : N(ref r, 0, 5); if (N(ref r, 0, 24) == 0) s[Sty.HairColour] = N(ref r, 8, 9);
        s[Sty.Grey] = s[Sty.Age] > 45 ? Math.Min(100, N(ref r, 0, 40) + (s[Sty.Age] - 45)) : 0; s[Sty.Brows] = woman ? N(ref r, 0, 1) : N(ref r, 1, 2); s[Sty.Beard] = woman || N(ref r, 0, 1) == 0 ? 0 : N(ref r, 1, 3); s[Sty.Height] = N(ref r, 10, 90) - (woman ? 10 : 0); s[Sty.Weight] = N(ref r, 15, 85); s[Sty.Muscle] = N(ref r, 20, 85); return s;
    }
    /// <summary>How somebody on a station looks: the same every time for one station and place on it.</summary>
    /// <param name="seed">the station's</param><param name="i">which of its people</param>
    public static Style Look(string station, ulong seed, int i, string job)
    {
        var r = new Rng(Rng.Hash(seed, "looks:" + i)); int from = (int)(Rng.Hash(seed, "faces") % 12), step = new[] { 1, 5, 7, 11 }[Rng.Hash(seed, "facing") % 4]; var t = Of(job); var s = Body(ref r, from + i * step);
        foreach (var (part, of) in t.Picks) s[part] = of[N(ref r, 0, of.Length - 1)]; s[Sty.LegsStraps] = N(ref r, 0, 2); s[Sty.GearMain] = t.Name == "grower" ? s[Sty.GearMain] : N(ref r, 0, 3); s[Sty.NeckMain] = N(ref r, 0, 6);
        if (Civil(t.Name))
        {
            var (cloth, scarf, hood, mask) = Ways(station); if (N(ref r, 0, 99) < 55) s[Sty.TopMain] = cloth[N(ref r, 0, cloth.Length - 1)]; if (s[Sty.Neck] == 0 && N(ref r, 0, 99) < scarf) s[Sty.Neck] = 1; if (s[Sty.Hat] == 0 && N(ref r, 0, 99) < hood) s[Sty.Hat] = 4; if (N(ref r, 0, 99) < mask) s[Sty.Face] = 1;
        }
        if (s[Sty.Face] == 1 && s[Sty.Beard] > 1) s[Sty.Beard] = 1; return s;   /* a mask has to seal */
    }
}
