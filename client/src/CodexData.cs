using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The Codex pages made from the game's own tables, so they are never out of date: every good and piece of equipment (<see cref="Items"/>), every hull, ship module, weapon and shield, every faction and every kind of station; and the numbers the hand-written pages quote as {name}.</summary>
public static class CodexData
{
    static readonly System.Globalization.CultureInfo En = System.Globalization.CultureInfo.InvariantCulture;
    static string N(double v, string f = "#,0.##") => v.ToString(f, En);
    static string Cr(double v) => N(v, "#,0") + " cr";
    /// <summary>Numbers from the simulation for the hand-written pages: {charge} becomes "12".</summary>
    public static readonly Dictionary<string, string> Vals = new()
    {
        ["charge"] = N(JumpDrive.Charge), ["transit"] = N(JumpDrive.Transit), ["reach"] = N(JumpDrive.Reach), ["refmass"] = N(JumpDrive.RefMass), ["fuelperly"] = N(JumpDrive.FuelPerLy), ["well"] = N(JumpDrive.Well, "0.###"), ["arriveout"] = N(JumpDrive.ArriveOut),
        ["cargotonnes"] = N(JumpDrive.CargoTonnes), ["fueltonnes"] = N(JumpDrive.FuelTonnes), ["fuelprice"] = N(World.FuelPrice), ["newship"] = N(World.NewShipFee),
        ["jobrep"] = N(Civ.FactionJobRep), ["rivalcut"] = N(Civ.RivalCut), ["quitrep"] = N(-Civ.QuitRep), ["missedrep"] = N(-Civ.MissedRep), ["hostileat"] = N(-Civ.HostileAt), ["distrustedat"] = N(-Civ.DistrustedAt), ["trustedat"] = N(Civ.TrustedAt), ["honouredat"] = N(Civ.HonouredAt),
        ["grace"] = N(Civ.Grace / 3600), ["contraband"] = N(Civ.ContrabandLeast), ["contrabandx"] = N(Civ.ContrabandTimes), ["contrabandrep"] = N(-Civ.ContrabandRep), ["shotfine"] = N(Civ.ShotFine), ["shotrep"] = N(-Civ.ShotRep), ["assaultfine"] = N(Civ.AssaultFine), ["assaultrep"] = N(-Civ.AssaultRep),
        ["ramspeed"] = N(Civ.RamSpeed), ["ramfine"] = N(Civ.RamFine), ["rampers"] = N(Civ.RamPerMs), ["ramrep"] = N(-Civ.RamRep), ["shipfire"] = N(Civ.ShipFireFine), ["shipfirerep"] = N(-Civ.ShipFireRep), ["shipkill"] = N(Civ.ShipKillFine), ["shipkillrep"] = N(-Civ.ShipKillRep), ["wildkillrep"] = N(-Civ.WildKillRep),
        ["rate0"] = N(Civ.YardRate[0] * 100), ["rate1"] = N(Civ.YardRate[1] * 100), ["rate3"] = N(Civ.YardRate[3] * 100), ["rate4"] = N(Civ.YardRate[4] * 100),
        ["loan"] = N(new Loan().Debt), ["loanpay"] = N(new Loan().Payment), ["period"] = N(Loan.Period / 3600),
    };

    /// <summary>The topic area a thing in the item list is filed under: freight goods under trade, base kits and mining gear under bases, guns and rounds under combat and law; the rest under none (the Equipment page lists them).</summary>
    static string AreaOf(Item it) => it.Id is "suit" or "drill" or "torch" ? "" : it.Id.StartsWith("kit_") || it.Id is "fuelrod" or "airtank" or "greens" or "icell" or "extractor" ? "bases" : it.Id is "pistol" or "rounds" or "shells" or "rockets" ? "law" : it.Freight && !it.Id.StartsWith("bp_") && it.Id is not ("rover" or "bike" or "hauler" or "crate" or "pump" or "avionics" or "thruster" or "capacitor") ? "trade" : "";
    /// <summary>A sentence from an item's own note, only where it names no key or button (controls live in the menu's help tables).</summary>
    static IEnumerable<string> Facts(string info) => System.Text.RegularExpressions.Regex.Split(info, @"(?<=\.)\s+").Where(s => s != "" && !s.Contains("{key:") && !s.Contains("mouse", StringComparison.OrdinalIgnoreCase) && !s.Contains("click", StringComparison.OrdinalIgnoreCase) && !System.Text.RegularExpressions.Regex.IsMatch(s, @"\bpress(es|ed)?\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase));
    /// <summary>The station kind pages are titled apart from the base module and the ship module of the same name.</summary>
    public static string StationTitle(string kind) => kind == "Refinery" ? "Refinery station" : kind;
    static string Machine(string m) => m switch { "hand" => "by hand", "refinery" => "in a ship's [[Compact refinery]]", "fabricator" => "in a ship's [[General fabricator]]", "medfab" => "in a ship's [[Medical fabricator]]", _ => "in a " + m };
    static string And(IList<string> l) => l.Count == 0 ? "" : l.Count == 1 ? l[0] : string.Join(", ", l.Take(l.Count - 1)) + " and " + l[^1];
    static string L(string id) => $"[[{Items.Get(id).Name}]]";
    static string Lower(string s) => s.Length > 1 && char.IsUpper(s[0]) && !char.IsUpper(s[1]) ? char.ToLowerInvariant(s[0]) + s[1..] : s;

    public static IEnumerable<CodexPage> Made()
    {
        foreach (var it in Items.List) yield return Good(it);
        foreach (var m in Items.Modules) yield return ShipModule(m);
        foreach (var w in Weaponry.Weapons) yield return Weapon(w);
        foreach (var s in Weaponry.Shields) yield return Shield(s);
        foreach (var h in HullDef.All) yield return Hull(h);
        foreach (var f in Civ.All) yield return Faction(f);
        foreach (var k in Economy.Make.Keys) yield return StationKind(k);
        foreach (var p in Indexes()) yield return p;
    }

    static CodexPage Good(Item it)
    {
        var p = new CodexPage { Id = CodexBook.Slug(it.Name), Title = it.Name, Area = AreaOf(it), Pic = "item:" + it.Id };
        bool kit = ModuleDef.IsKit(it.Id), bp = it.Use.StartsWith("learn:");
        bool gear = it.Id is "suit" or "drill" or "torch", mass = it.Freight && !gear && !it.Heavy;
        string what = kit ? "a base module, delivered as a kit and set down on open ground" : bp ? "a data chip that teaches a ship's [[General fabricator]] new work" : gear ? "a tool carried in the pack" : it.Id is "rover" or "bike" or "hauler" ? "a ground vehicle, carried in a ship's hold" : it.Heavy ? "carried in both hands or in a ship's hold" : it.Freight ? "a good traded by the load at station [[Markets|markets]] and carried in a ship's hold" : "carried in the pack";
        var bare = it.Name.Split(" (")[0]; bool many = !bp && bare.EndsWith('s') && !bare.EndsWith("ss"); string name = mass || many || bp ? $"**{it.Name}**" : $"{(Lower(it.Name)[0] is 'a' or 'e' or 'i' or 'o' or 'u' ? "An" : "A")} **{Lower(it.Name)}**";
        p.Blocks.Add((0, $"{name} {(many ? "are" : "is")} {what}." + (it.Info != "" ? " " + string.Join(" ", Facts(it.Info)) : "")));
        p.Info.Add(("Bulk", N(it.Bulk) + (it.Heavy ? ", heavy" : ""))); if (it.Price > 0) p.Info.Add(("List price", Cr(it.Price)));
        if (kit) { var d = ModuleDef.All.First(x => x.Kit == it.Id); if (d.Sun > 0) p.Info.Add(("Solar", N(d.Sun) + " kW in full sun")); if (d.Work > 0) p.Info.Add(("Draws", N(d.Work) + " kW working")); if (d.Store > 0) p.Info.Add(("Stores", N(d.Store) + " kWh")); if (d.Tank > 0) p.Info.Add(("Holds", N(d.Tank) + " m³ of air")); }
        if (bp) p.Blocks.Add((0, $"Once read into the fabricator it makes {And(it.Use[6..].Split(',').Select(L).ToList())}."));
        var made = Economy.Make.Where(k => k.Value.Any(x => x.g == it.Id)).Select(k => $"[[{StationTitle(k.Key)}|{Lower(Plural(StationTitle(k.Key)))}]]").ToList(); var used = Economy.Use.Where(k => k.Value.Any(x => x.g == it.Id)).Select(k => $"[[{StationTitle(k.Key)}|{Lower(Plural(StationTitle(k.Key)))}]]").ToList();
        var deals = Economy.Deals.Where(k => k.Value.Contains(it.Id)).Select(k => $"[[{StationTitle(k.Key)}|{Lower(Plural(StationTitle(k.Key)))}]]").ToList();
        if (made.Count + used.Count + deals.Count > 0)
        {
            p.Blocks.Add((1, "Where it is traded"));
            if (made.Count > 0) p.Blocks.Add((0, $"Made at {And(made)}, which sell it cheapest when their shelves are full."));
            if (used.Count > 0) p.Blocks.Add((0, $"Used at {And(used)}, which pay most for it when they run short."));
            if (deals.Count > 0) p.Blocks.Add((0, $"Also dealt in at {And(deals)}."));
        }
        var from = Items.Recipes.Where(r => r.Out == it.Id).ToList(); var into = Items.Recipes.Where(r => r.In.Any(x => x.id == it.Id)).ToList();
        if (from.Count + into.Count > 0)
        {
            p.Blocks.Add((1, "Making"));
            foreach (var r in from) p.Blocks.Add((2, $"{r.Count} made {Machine(r.Machine)} from {And(r.In.Select(x => $"{x.n} {L(x.id)}").ToList())}{(r.Seconds > 0 ? $", in {N(r.Seconds)} s" : "")}{(r.Known || r.Machine is "hand" or "refinery" ? "" : ", once its [[Blueprint|blueprint]] is read")}."));
            foreach (var r in into.Where(r => r.Out != it.Id)) p.Blocks.Add((2, $"Goes into {L(r.Out)}, made {Machine(r.Machine)}."));
        }
        var bans = Civ.All.Where(f => f.Law.Banned(it.Id) != null).ToList();
        if (bans.Count > 0) { p.Blocks.Add((1, "Law")); foreach (var f in bans) p.Blocks.Add((0, $"[[Contraband]] at every [[{f.Name}]] station: {f.Law.Banned(it.Id)}. Customs seize it on docking and fine the carrier.")); }
        if (it.Id == "arms") p.Info.Add(("Carried", "under seal"));
        return p;
    }
    static string Plural(string s) => s.EndsWith("y") ? s[..^1] + "ies" : s.EndsWith("s") ? s : s == "City" ? "cities" : s + "s";

    static CodexPage ShipModule(Items.Module m)
    {
        var p = new CodexPage { Id = CodexBook.Slug(m.Name), Title = m.Name, Area = "flying", Pic = "icon:station" };
        p.Blocks.Add((0, $"The **{m.Name.ToLowerInvariant()}** is a [[Ship modules|ship module]], fitted in one of a hull's module bays at a shipyard. " + string.Join(" ", Facts(m.Info).Where(s => !s.Contains("kW")))));
        p.Info.Add(("Price", Cr(m.Price))); var kw = System.Text.RegularExpressions.Regex.Match(m.Info, @"(\d+) kW"); if (kw.Success) p.Info.Add(("Draws", kw.Value)); p.Info.Add(("Fits", "a module bay"));
        var rs = Items.Recipes.Where(r => r.Machine == m.Id).ToList();
        if (rs.Count > 0) { p.Blocks.Add((1, "What it makes")); foreach (var r in rs) p.Blocks.Add((2, $"{r.Count} {L(r.Out)} from {And(r.In.Select(x => $"{x.n} {L(x.id)}").ToList())}, {N(r.Seconds)} s{(r.Known ? "" : ", from a [[Blueprint|blueprint]]")}.")); }
        return p;
    }
    static CodexPage Weapon(WeaponDef w)
    {
        var p = new CodexPage { Id = CodexBook.Slug(w.Name), Title = w.Name, Area = "law", Pic = "icon:target" };
        string kind = w.Kind switch { "kinetic" => "fires rounds that take time to arrive", "energy" => "strikes at once and needs no ammunition", "rocket" => "fires unguided rockets", _ => "shoots down rockets near the ship" };
        p.Blocks.Add((0, $"The **{w.Name.ToLowerInvariant()}** is a {(w.Size == "S" ? "small" : "medium")} [[Ship weapons|ship weapon]], {(w.Turret ? "on a turret" : "fixed to fire ahead")}. It {kind}. " + string.Join(" ", Facts(w.Info))));
        p.Info.Add(("Hardpoint", w.Size == "S" ? "small or medium" : "medium")); p.Info.Add(("Mount", w.Turret ? "turret" : "fixed")); p.Info.Add(("Rate", N(w.Rate) + " a second")); if (w.Speed > 0) p.Info.Add(("Round speed", N(w.Speed) + " m/s")); p.Info.Add(("Range", N(w.Range / 1000, "0.#") + " km"));
        if (w.Damage > 0) p.Info.Add(("Damage", N(w.Damage) + " a hit")); if (w.Kw > 0) p.Info.Add(("Draws", N(w.Kw) + " kW firing")); if (w.Ammo != "") p.Info.Add(("Ammunition", L(w.Ammo))); p.Info.Add(("Price", Cr(w.Price)));
        return p;
    }
    static CodexPage Shield(ShieldDef s)
    {
        var p = new CodexPage { Id = CodexBook.Slug(s.Name), Title = s.Name, Area = "law", Pic = "icon:shield" };
        p.Blocks.Add((0, $"The **{s.Name.ToLowerInvariant()}** is a [[Shields|shield generator]]. It takes damage before the hull does and comes back {N(s.Regen)} points a second once {N(s.Delay)} seconds have passed without a hit, as long as it has power."));
        p.Info.Add(("Holds", N(s.Max) + " points")); p.Info.Add(("Recharge", N(s.Regen) + " a second")); p.Info.Add(("After", N(s.Delay) + " s quiet")); p.Info.Add(("Draws", $"{N(s.Idle)} kW up, {N(s.Kw)} kW charging")); p.Info.Add(("Price", Cr(s.Price)));
        return p;
    }
    static CodexPage Hull(HullDef h)
    {
        var p = new CodexPage { Id = CodexBook.Slug(h.Name), Title = h.Name, Area = "flying", Pic = "icon:ship" };
        p.Blocks.Add((0, $"The **{h.Name}** is a {h.Kind} built by {h.Maker} ({h.Mark}). " + (h.Price > 0 ? $"Sold new at any [[Shipyard|shipyard]] once nothing is owed, or [[Financing|financed]] there." : "Out of production: sold second-hand, on [[Loans|credit]].")));
        double full = h.Mass + h.Hold * JumpDrive.CargoTonnes + h.Fuel * JumpDrive.FuelTonnes, empty = h.Mass + h.Fuel * JumpDrive.FuelTonnes;
        p.Info.Add(("Maker", h.Maker)); p.Info.Add(("Kind", h.Kind)); p.Info.Add(("Mass", N(h.Mass) + " t empty")); p.Info.Add(("Hold", N(h.Hold))); p.Info.Add(("Fuel", N(h.Fuel))); p.Info.Add(("Air", N(h.Air) + " m³"));
        p.Info.Add(("Reactor", N(h.Reactor) + " kW")); p.Info.Add(("Top speed", N(h.Cap) + " m/s")); p.Info.Add(("Armour", N(Weaponry.ArmourOf(h.Id)))); if (h.Price > 0) p.Info.Add(("Price", Cr(h.Price)));
        p.Blocks.Add((1, "Jump range"));
        p.Blocks.Add((0, $"With full tanks her [[Jump drive|jump drive]] reaches {N(JumpDrive.Range(empty, h.Drive), "0.0")} ly with an empty hold and {N(JumpDrive.Range(full, h.Drive), "0.0")} ly with a full one. A jump burns about {N(JumpDrive.Fuel(empty, 1), "0.0")} fuel a light year when she is empty{(h.Drive != 1 ? $"; her bigger drive reaches {N((h.Drive - 1) * 100)}% further than an ordinary one at the same [[Mass|mass]]" : "")}."));
        p.Blocks.Add((1, "Flight"));
        p.Blocks.Add((0, $"Thrust: {N(h.Fwd)} m/s² ahead, {N(h.Back)} astern, {N(h.Side)} to the side and {N(h.Up)} from the belly thrusters. Those hold her up against {N(h.Lifts / 9.81, "0.0#")} g, so she can [[Landing|land]] on worlds up to that pull."));
        var mounts = Weaponry.MountsOf(h.Id); p.Blocks.Add((1, "Hardpoints"));
        foreach (var m in mounts) p.Blocks.Add((2, $"{m.Name}: {(m.Size == "S" ? "small" : "medium")}."));
        return p;
    }
    static CodexPage Faction(FactionDef f)
    {
        var p = new CodexPage { Id = CodexBook.Slug(f.Name), Title = f.Name, Area = "law", Pic = "mark:" + f.Name, Also = { f.Short.StartsWith("the ") ? f.Short[4..] : f.Short } };
        p.Blocks.Add((0, $"**{f.Name}** ({f.Short}). {f.Values}"));
        var law = f.Law;
        if (f.Lawful)
        {
            p.Info.Add(("Customs", law.Scan <= 0 ? "none" : law.Scan >= 1 ? "every hold" : $"{N(law.Scan * 100)}% of holds")); if (law.Scan > 0) p.Info.Add(("If trusted", law.TrustedScan <= 0 ? "no checks" : law.TrustedScan >= 1 ? "every hold" : $"{N(law.TrustedScan * 100)}% of holds"));
            p.Info.Add(("Fines", $"×{N(law.Fines)}")); p.Info.Add(("Warrants", law.BarsWanted ? "refused docking" : "docking allowed")); if (f.Rival != "") p.Info.Add(("Rival", $"[[{f.Rival}]]"));
            p.Blocks.Add((1, "Law"));
            p.Blocks.Add((0, (law.Scan <= 0 ? "It keeps no customs." : law.Scan >= 1 ? "Its customs scan every hold on docking." : $"Its customs spot-check {N(law.Scan * 100)}% of holds on docking.") + (law.Scan > 0 ? law.TrustedScan <= 0 ? " Trusted pilots are not checked." : law.TrustedScan < law.Scan ? $" Trusted pilots are checked {N(law.TrustedScan * 100)}% of the time." : "" : "") + $" Its [[Fines and warrants|fines]] are {N(law.Fines)} times the base amounts." + (law.BarsWanted ? " Its stations refuse docking to a transponder with a warrant on it." : " A warrant does not close its stations.")));
            foreach (var (g, why) in law.Contraband) p.Blocks.Add((2, $"[[Contraband]]: {L(g)}, {why}."));
            p.Blocks.Add((1, "Standing"));
            p.Blocks.Add((0, $"Its own work on its stations' boards earns +{N(Civ.FactionJobRep)} [[Standing|standing]] a job, and costs {N(Civ.RivalCut)} with {(f.Rival != "" ? $"[[{f.Rival}]]" : "its rival")}. Jobs it posts: {And(f.Jobs.Select(JobWord).ToList())}."));
        }
        else { p.Info.Add(("Law", "none")); p.Blocks.Add((0, "It keeps no law and posts no work. Its dens are where the wild begins, and the squatters living in wrecks are its people.")); }
        return p;
    }
    static string JobWord(string k) => k switch { "patrol" => "patrols", "seized" => "seized goods under seal", "clear" => "bounties on squatters", "consign" => "consignments", "insure" => "underwriters' recorders", "requisition" => "requisitions", "relief" => "relief lifts to camps", "camp" => "camp supply runs", "ground" => "ground work", _ => k };
    static CodexPage StationKind(string kind)
    {
        var t = StationTitle(kind); var p = new CodexPage { Id = CodexBook.Slug(t), Title = t, Area = "trade", Pic = kind == "City" ? "icon:base" : "icon:station" };
        p.Blocks.Add((0, $"{(kind == "City" ? "A" : kind is "Agri-ring" or "Outpost" ? "An" : "A")} **{t.ToLowerInvariant()}** is a kind of [[Stations|station]]. What it makes it sells cheap; what it uses it buys dear."));
        var make = Economy.Make[kind].OrderByDescending(x => x.perHour).Select(x => L(x.g)).ToList(); var use = Economy.Use.GetValueOrDefault(kind)?.OrderByDescending(x => x.perHour).Select(x => L(x.g)).ToList() ?? new();
        p.Info.Add(("Makes", N(make.Count) + " goods")); p.Info.Add(("Uses", N(use.Count) + " goods"));
        p.Blocks.Add((1, "Makes")); p.Blocks.Add((0, And(make) + "."));
        if (use.Count > 0) { p.Blocks.Add((1, "Uses")); p.Blocks.Add((0, And(use) + ".")); }
        if (Economy.Deals.TryGetValue(kind, out var d)) { p.Blocks.Add((1, "Also deals in")); p.Blocks.Add((0, And(d.Select(L).ToList()) + ".")); }
        return p;
    }
    /// <summary>The list pages: goods, equipment, ships, ship modules, weapons, factions, stations, base modules.</summary>
    static IEnumerable<CodexPage> Indexes()
    {
        CodexPage Ix(string title, string area, string lead, IEnumerable<string> links, string pic) { var p = new CodexPage { Title = title, Area = area, Pic = pic }; p.Blocks.Add((0, lead)); foreach (var l in links) p.Blocks.Add((2, l)); return p; }
        yield return Ix("Goods", "trade", "Everything traded by the load at station [[Markets|markets]] and carried in a ship's hold. Prices are set by each station's stock: no two markets agree.", Items.List.Where(i => AreaOf(i) == "trade").OrderBy(i => i.Name).Select(i => $"[[{i.Name}]]"), "icon:cargo");
        yield return Ix("Equipment", "", "What a pilot carries in the pack or rides on the ground: food, medicine, suit supplies, tools, repair kits and vehicles.", Items.List.Where(i => AreaOf(i) == "" && i.Price > 0).OrderBy(i => i.Name).Select(i => $"[[{i.Name}]]"), "icon:suit");
        yield return Ix("Ships", "flying", "Hulls sold at shipyards. A pilot may own four; the rest wait in storage where they were left.", HullDef.All.Select(h => $"[[{h.Name}]], {h.Kind}"), "icon:ship");
        yield return Ix("Ship modules", "flying", "Machines fitted in a hull's module bays at a shipyard. Each draws power from the ship's circuits while it works.", Items.Modules.Select(m => $"[[{m.Name}]]"), "icon:station");
        yield return Ix("Ship weapons", "law", "Guns fitted to a hull's hardpoints at a shipyard: a small gun on any hardpoint, a medium one only on a medium mount. Fitting over an old gun pays its price less half of what the old one cost.", Weaponry.Weapons.Select(w => $"[[{w.Name}]], {(w.Size == "S" ? "small" : "medium")}"), "icon:target");
        yield return Ix("Factions", "law", "The powers that own stations and keep law in their space. Each reads your [[Standing|standing]] off your transponder.", Civ.All.Select(f => $"[[{f.Name}]]"), "icon:standing");
        yield return Ix("Stations", "trade", "Stations come in kinds, and the kind decides what their [[Markets|market]] makes and uses. Every station has a market, a contracts board and a berth desk; most have a shipyard desk.", Economy.Make.Keys.Select(k => $"[[{StationTitle(k)}]]"), "icon:station");
        yield return Ix("Base modules", "bases", "Kits for a base on open ground, bought at outposts and set down within 30 m of the [[Base core|base core]] or of one another.", ModuleDef.All.Select(d => $"[[{Items.Get(d.Kit).Name}]]"), "icon:base");
    }
}
