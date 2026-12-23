namespace ColdBlack.Sim;

/// <summary>One registry for everything that can be carried, sold or used. Bulk = space it takes.</summary>
public record Item(string Id, string Name, double Bulk, int Price, string Use = "", string Info = "") { /* too big for a pack: carried in both hands, or in a hold */ public bool Heavy => Bulk >= 12; /* traded by the load: on the price boards, in contracts and bought into the hold */ public bool Freight => Bulk >= 3 || Id is "ferrite" or "cuprite" or "rareearth"; }
public record Recipe(string Id, string Machine, (string id, int n)[] In, string Out, int Count, double Seconds, bool Known = false);

public static class Items
{
    public static readonly Item[] List =
    {
        new("ferrite", "Ferrite ore", 2, 14, "", "Raw. Refine into steel plate."), new("cuprite", "Cuprite ore", 2, 22, "", "Raw. Refine into copper wire."), new("rareearth", "Rare-earth ore", 2, 50, "", "Raw. Needed for electronics."),
        new("steel", "Steel plate", 4, 46), new("wire", "Copper wire", 3, 58), new("polymer", "Polymer stock", 4, 38), new("chem", "Industrial chemicals", 4, 44), new("organics", "Organics", 4, 26),
        new("textile", "Textiles", 3, 30), new("electronics", "Electronics", 3, 210), new("machine", "Machine parts", 5, 165), new("arms", "Small arms (sealed)", 5, 390), new("spirits", "Spirits", 3, 120), new("scrap", "Hull scrap", 4, 18),
        new("ration", "Ration pack", 1, 9, "eat", "Restores food."), new("water", "Water flask", 1, 4, "drink", "Restores water."), new("feast", "Real meal", 1, 45, "eat2", "Fills you up completely."),
        new("bandage", "Bandage", 0.5, 14, "heal", "Minor injury, any body part."), new("splint", "Splint", 1, 22, "splint", "Leg or arm injury."), new("medkit", "Medkit", 1.5, 110, "medkit", "Moderate injury, any body part."), new("trauma", "Trauma kit", 2, 340, "trauma", "Severe head or torso injury."), new("stim", "Stims", 0.5, 60, "stim", "Masks injuries for two minutes. Heals nothing."),
        new("patch", "Hull patch", 2, 55, "", "Seals a breach."), new("cable", "Cable kit", 1, 40, "", "Replaces a cut power cable."), new("sealant", "Duct sealant", 1, 25, "", "Seals a cut air duct."), new("parts", "Spare parts", 2, 85, "", "Repairs a damaged system."),
        new("o2can", "Suit oxygen canister", 1, 30, "o2", "Refills suit oxygen."), new("cell", "Suit power cell", 1, 45, "cell", "Restores half the suit battery."),
        new("suit", "Work suit", 8, 600, "suit", "Pressure suit. {key:suit} puts it on or takes it off."), new("drill", "Hand drill", 4, 420, "", "Cuts the ore you can see at the surface of a seam."), new("torch", "Cutting torch", 4, 380, "", "Strips wrecks and cuts machinery loose."), new("icell", "Industrial cell", 6, 95, "", "Runs an extractor for four hours."),
        new("extractor", "Extractor", 30, 3400, "", "Carry it to a seam and anchor it there. It digs while you are elsewhere."), new("bike", "Ground bike", 16, 3900, "", "Light two-wheeler for one, kept upright by a gyro: twice a rover's speed and half again its range, and nowhere to put a load. Rides in a ship's hold like a rover."), new("rover", "Ground rover", 40, 7200, "", "Open four-wheeled runabout, two seats, battery drive. Rides in a ship's hold: take it out of the hold of a landed ship to drive it out, and drive it back beside her to load it."), new("pump", "Coolant pump", 20, 620, "", "Salvage. Sell it whole or break it down for spare parts."), new("avionics", "Avionics rack", 14, 1150, "", "Salvage. Sell it whole or break it down for electronics."), new("thruster", "Thruster assembly", 30, 1400, "", "Salvage. Sell it whole or break it down for machine parts."), new("capacitor", "Capacitor bank", 24, 850, "", "Salvage. Sell it whole or break it down for copper wire."),
        new("pistol", "Pistol", 2, 1450, "", "Eight rounds. Left mouse fires, and reloads when it is empty. Too light to hole a ship's hull."), new("rounds", "Pistol rounds", 0.05, 3, "", "For the pistol."),
        new("recorder", "Flight recorder", 3, 0, "", "Somebody is paying for this."), new("parcel", "Parcel", 1, 0, "", "Addressed and sealed. Somebody is waiting for it."), new("crate", "Freight crate", 12, 0, "", "Sealed, addressed and heavy: carried in both hands, or on a rover's tray."), new("bp_fab", "Blueprint: ship consumables", 0.2, 900, "learn:patch,cable,sealant,parts"), new("bp_elec", "Blueprint: electronics", 0.2, 2600, "learn:electronics,machine"), new("bp_med", "Blueprint: field medicine", 0.2, 1500, "learn:medkit,trauma,stim"), new("hauler", "Ground hauler", 110, 16500, "", "Six-wheeled truck with a closed cab for two and a three-metre bed; its tail lift loads freight crates straight from the hold of your ship beside it. Slow, and big: it fills most of a Kestrel's hold."),
        new("kit_core", "Base core", 20, 4200, "", "Founds a base where you set it down on open ground: a mast with a console and a small battery. Modules set down within 30 m of it, or of one another, join its base."),
        new("kit_battery", "Battery bank", 20, 2600, "", "Stores a base's power, 60 kWh. Charge it from the base's solar arrays, or by fitting industrial cells by hand."),
        new("kit_solar", "Solar array", 24, 3200, "", "Charges a base's batteries by day, up to 4.5 kW in full sun. Nothing at night."),
        new("kit_hab", "Hab", 48, 9800, "", "A room to live in on open ground, behind an airlock: a bunk, a table, heat and fresh air while the base has power. It takes its air from the base's air tanks."),
        new("kit_tanks", "Air tanks", 18, 2100, "", "Holds a base's air, 200 m³. Fill them from air bottles by hand."),
        new("airtank", "Air bottle", 3, 70, "", "Twenty-five cubic metres of breathing air under pressure, for a base's air tanks."),
        new("kit_icedrill", "Ice drill", 22, 5200, "", "Digs the ice under a base, up to 30 kg an hour where it lies richest, into its own hopper. It must stand on icy ground: more of it towards the poles and on cold worlds. Draws 3 kW."),
        new("kit_melter", "Ice melter", 14, 2600, "", "Melts a base's ice into water, 40 kg an hour, and holds 200 kg; it has a tap to drink from. Draws 1.5 kW."),
        new("kit_electrolyser", "Electrolyser", 16, 4400, "", "Splits a base's water into air for its tanks, about 10 m³ an hour. Draws 4 kW."),
        new("kit_reactor", "Reactor", 40, 26000, "", "A small fission reactor for a base: up to 12 kW day and night, following the load. A fuel rod lasts three weeks at full power."),
        new("kit_silo", "Ore silo", 36, 7400, "", "Holds 600 pieces of ore. Its conveyors take the ore from every extractor the base feeds, so nobody walks out to empty them."),
        new("kit_greenhouse", "Greenhouse", 44, 8800, "", "Grows greens to eat under lamps, from the base's water, and gives air to its tanks. Draws 2 kW."),
        new("kit_refinery", "Refinery", 46, 15500, "", "Refines the ore in a base's silos: two ferrite to a steel plate, two cuprite to copper wire, four rare earth to electronics, a piece every six minutes. Draws 5 kW."),
        new("kit_pad", "Landing pad", 50, 12000, "", "A pad for a base. A freight hand calls at it every six hours: it sells what the refinery made and the ore in the silos at seven tenths of list price, and brings a fuel rod or air bottles when the base runs low, charged to you."),
        new("kit_drone", "Maintenance drone", 16, 9400, "", "A drone and its dock. It keeps a base's modules mended, using steel plate from the refinery's bin: one plate mends a quarter of a module's wear."),
        new("kit_computer", "Base computer", 10, 6800, "", "A console on a base's data bus: what the base stores and makes, every module and its wear, switched on and off from the prompt, or by a program of your own."),
        new("fuelrod", "Fuel rod", 6, 3800, "", "Fuel for a base's reactor: three weeks at full power."),
        new("greens", "Fresh greens", 1, 14, "eat", "Leaves and sprouts grown at a base. Restores food."),
        new("kit_charger", "Cell charger", 12, 2400, "", "Charges industrial cells from a base's power, one every three hours, four to a rack. The base also runs its owner's extractors within 30 m with no cell at all."),
        new("helium3", "Helium-3", 3, 170, "", "Fusion fuel skimmed from a giant's air. Refined only over gas and ice giants, in mining and industrial systems."),
        new("iridium", "Iridium ingots", 3, 440, "", "A rare metal from rich seams, smelted only in mining systems."),
        new("vintage", "Orbital vintage", 3, 260, "", "Wine from the farm rings of agricultural systems. Sold where people have money to spend."),
        new("relics", "Salvaged relics", 3, 520, "", "Fittings, keepsakes and old-world things stripped from wrecks, sold by the scavengers of dead systems. Collectors in the core pay well."),
        new("shells", "Cannon shells", 0.02, 2, "", "20 mm rounds for ship cannons and turrets, fed to the guns from the hold."), new("rockets", "Rockets", 0.6, 70, "", "Unguided rockets for a ship's rocket pod, fed from the hold.")
    };
    static readonly Dictionary<string, Item> Map = List.ToDictionary(i => i.Id);
    public static Item Get(string id) => Map[id];
    public static bool Has(string id) => Map.ContainsKey(id);
    public static readonly Recipe[] Recipes =
    {
        new("bandage", "hand", new[] { ("textile", 1) }, "bandage", 3, 0, true), new("splint", "hand", new[] { ("textile", 1), ("scrap", 1) }, "splint", 2, 0, true),
        new("steel", "refinery", new[] { ("ferrite", 2) }, "steel", 1, 12, true), new("wire", "refinery", new[] { ("cuprite", 2) }, "wire", 1, 12, true), new("rescrap", "refinery", new[] { ("scrap", 3) }, "steel", 1, 15, true), new("sealant", "fabricator", new[] { ("polymer", 1) }, "sealant", 3, 10),
        new("un_pump", "fabricator", new[] { ("pump", 1) }, "parts", 6, 30, true), new("un_avionics", "fabricator", new[] { ("avionics", 1) }, "electronics", 5, 40, true), new("un_thruster", "fabricator", new[] { ("thruster", 1) }, "machine", 7, 45, true), new("un_capacitor", "fabricator", new[] { ("capacitor", 1) }, "wire", 12, 30, true),
        new("patch", "fabricator", new[] { ("steel", 1), ("polymer", 1) }, "patch", 3, 18), new("cable", "fabricator", new[] { ("wire", 1), ("polymer", 1) }, "cable", 4, 14), new("parts", "fabricator", new[] { ("steel", 1), ("wire", 1) }, "parts", 2, 20),
        new("electronics", "fabricator", new[] { ("wire", 1), ("rareearth", 1), ("polymer", 1) }, "electronics", 1, 40), new("machine", "fabricator", new[] { ("steel", 2), ("wire", 1) }, "machine", 1, 35),
        new("medkit", "medfab", new[] { ("textile", 1), ("chem", 1) }, "medkit", 2, 30), new("trauma", "medfab", new[] { ("textile", 1), ("chem", 2), ("organics", 1) }, "trauma", 1, 45), new("stim", "medfab", new[] { ("chem", 1), ("organics", 1) }, "stim", 4, 25),
    };
    public record Module(string Id, string Name, int Price, string Info);
    public static readonly Module[] Modules =
    {
        new("fabricator", "General fabricator", 5200, "Makes ship consumables, electronics and machine parts from blueprints. 8 kW."), new("refinery", "Compact refinery", 4100, "Turns ore and scrap into steel and wire. 8 kW."),
        new("medfab", "Medical fabricator", 4800, "Makes medkits, trauma kits and stims. 8 kW."), new("medbay", "Medical bay", 9500, "Heals injuries. You respawn here instead of at a station clinic. 8 kW."),
    };
}

public partial class StationState
{
    public string Id = ""; public Dictionary<string, double> Stock = new(), Target = new(), Made = new(), Used = new();
    public List<Contract> Board = new();
    /// <summary>A good the station has asked to be brought: it is short, and keeps what little it has rather than sell it back to whoever would deliver it.</summary>
    public bool Wants(string g, IEnumerable<Contract> taken) => Board.Concat(taken).Any(c => c.Kind == "supply" && c.To == Id && c.Good == g);
    /// <summary>Every good the station has asked to be brought (<see cref="Wants"/>), at once.</summary>
    public HashSet<string> Wanted(IEnumerable<Contract> taken) { var h = new HashSet<string>(); foreach (var c in Board.Concat(taken)) if (c.Kind == "supply" && c.To == Id) h.Add(c.Good); return h; }
    public double Ratio(string g) => Stock.GetValueOrDefault(g) / Math.Max(1, Target.GetValueOrDefault(g));
    /// <summary>Local mid price. Scarcity raises it, glut lowers it; there is no global price list.</summary>
    public double Mid(string g) => MidAt(g, Stock.GetValueOrDefault(g));
    double MidAt(string g, double stock) => Items.Get(g).Price * Math.Clamp(DMath.Pow(1 / Math.Max(0.02, stock / Math.Max(1, Target.GetValueOrDefault(g))), 0.45), 0.4, 3.2);
    public int Ask(string g) => (int)Math.Ceiling(Mid(g) * 1.04); public int Bid(string g) => Target.ContainsKey(g) ? (int)(Mid(g) * 0.94) : 0;
    /// <summary>What a load fetches, unit by unit: each one sold fills the shelf a little and makes the next worth less. Without this a hold full of anything sold at the price of the first, wherever shelves were bare.</summary>
    public long SellValue(string g, int n) { if (!Target.ContainsKey(g)) return 0; long sum = 0; double s0 = Stock.GetValueOrDefault(g); for (int k = 0; k < n; k++) sum += (int)(MidAt(g, s0 + k) * 0.94); return sum; }
    /// <summary>What a load costs, unit by unit: each one bought empties the shelf a little and makes the next dearer.</summary>
    public long BuyCost(string g, int n) { long sum = 0; double s0 = Stock.GetValueOrDefault(g); for (int k = 0; k < n; k++) sum += (int)Math.Ceiling(MidAt(g, s0 - k) * 1.04); return sum; }
    /// <summary>How many can be bought with so much money, the price rising as they go.</summary>
    public int Afford(string g, int n, long credits) { double s0 = Stock.GetValueOrDefault(g); long sum = 0; for (int k = 0; k < n; k++) { sum += (int)Math.Ceiling(MidAt(g, s0 - k) * 1.04); if (sum > credits) return k; } return n; }
}
public partial class Trader { public string Name = "", Company = "", From = "", To = "", Good = ""; public int Qty, Hold; public double Eta, Credits;
    /// <summary>The visit to a port: which, which bay, how far along, and when it casts off.</summary>
    public string Port = ""; public int Bay = -1; public Visit Call; public double CallT, Leaves;
    /// <summary>Giving way on its path in or out (<see cref="World.Along"/>): 0 under way, 1 slowing to a stop or stopped, 2 getting under way again; since when; and how many seconds along the path it was then.</summary>
    public int Wait; public double WaitT, WaitAt;
    /// <summary>0 a Kestrel, 1 a Drover freighter.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public int Hull => Hold > 115 ? 1 : 0;
}
/// <summary>A job. The station has it on its board, or a player has taken it.</summary>
public partial class Contract
{
    public string Id = "", Kind = "", Title = "", Client = "", From = "", To = "", Good = "", Site = ""; public int Qty, Pay; public double Expires, Limit; /* rush jobs: seconds allowed from pickup */ public bool Loaded, Warned; /* a haul out to a camp short of it */ public bool Camp; /* assay samples dug so far at the place */ public int Got;
}
/// <summary>The starting debt. Miss payments and enforcement steps up: fees, then refused service, then docking clamps.</summary>
public partial class Loan
{
    public const double Period = 86400; public string Lender = "", Station = ""; public double Debt = 48000, NextDue = Period; public int Payment = 1600, Missed; public double Arrears;
    public HashSet<string> Shown = new(); /* terms met */ public string Officer = ""; /* who at the lender looks after this loan */ public HashSet<string> Said = new(); /* what they have said on the radio */ public Dictionary<string, string> Bought = new(); /* goods, and the station they came from */ public double Released = -1; /* when it was paid off: the title is theirs */
    public string Standing => Debt <= 0 ? "PAID IN FULL" : Missed switch { 0 => "Good standing", 1 => "Overdue: fees applied", 2 => "Delinquent: services refused", _ => "Default: impound on docking" };
}

public partial class Economy
{
    public List<StationState> Stations = new(); public List<Trader> Traders = new(); public Rng R; public double NextTick; public int NextContract = 1;
    // what each kind of station makes and uses per hour: (inputs) -> outputs, plus what its people consume
    public static readonly Dictionary<string, (string g, double perHour)[]> Make = new()
    {
        ["Trade hub"] = new[] { ("polymer", 9.0), ("spirits", 2.2), ("o2can", 4), ("cell", 3), ("scrap", 6), ("ferrite", 12), ("cuprite", 8), ("rareearth", 2) },
        ["Refinery"] = new[] { ("steel", 20.0), ("wire", 13), ("chem", 14), ("rareearth", 3), ("ferrite", 18), ("cuprite", 12) },
        ["Agri-ring"] = new[] { ("organics", 16.0), ("textile", 11), ("ration", 38), ("water", 50), ("feast", 2), ("medkit", 3), ("bandage", 8), ("stim", 2), ("splint", 3), ("trauma", 0.5) },
        ["Foundry"] = new[] { ("machine", 6.5), ("electronics", 5), ("arms", 1.6), ("parts", 9), ("patch", 6), ("cable", 7), ("sealant", 6), ("drill", 0.4), ("suit", 0.3), ("torch", 0.4), ("icell", 3), ("extractor", 0.2), ("rover", 0.15), ("bike", 0.2), ("hauler", 0.05), ("kit_core", 0.1), ("kit_battery", 0.15), ("kit_solar", 0.15), ("kit_charger", 0.15), ("pistol", 0.3), ("rounds", 40) },
        ["Habitat"] = new[] { ("scrap", 9.0), ("textile", 7), ("parts", 5), ("feast", 4), ("spirits", 2), ("stim", 4), ("splint", 2), ("cell", 3) },
        ["Outpost"] = new[] { ("ferrite", 16.0), ("cuprite", 10), ("rareearth", 2.5), ("water", 10), ("scrap", 2) },
        ["City"] = new[] { ("organics", 12.0), ("ration", 3), ("textile", 8), ("feast", 5), ("polymer", 5), ("spirits", 3), ("electronics", 2), ("parts", 4), ("medkit", 1.5), ("bandage", 4), ("water", 12) },
    };
    public static readonly Dictionary<string, (string g, double perHour)[]> Use = new()
    {
        ["Trade hub"] = new[] { ("ration", 11.0), ("water", 14), ("textile", 4), ("electronics", 1.3), ("machine", 1.2), ("medkit", 0.7), ("spirits", 0.6), ("arms", 0.9), ("organics", 5), ("chem", 3), ("parts", 2.5), ("patch", 2), ("cable", 2), ("sealant", 2), ("steel", 2), ("wire", 1) },
        ["Refinery"] = new[] { ("ferrite", 26.0), ("cuprite", 17), ("ration", 7), ("water", 9), ("machine", 1.6), ("parts", 2), ("spirits", 0.4), ("medkit", 0.5), ("scrap", 3), ("polymer", 1) },
        ["Agri-ring"] = new[] { ("chem", 5.0), ("polymer", 2), ("machine", 1.1), ("electronics", 0.6), ("spirits", 0.2), ("parts", 1.5), ("steel", 1) },
        ["Foundry"] = new[] { ("steel", 11.0), ("wire", 8), ("rareearth", 3.4), ("polymer", 3), ("ration", 8), ("water", 10), ("medkit", 0.5), ("electronics", 1.2), ("textile", 3), ("chem", 1.5), ("bandage", 2) },
        ["Outpost"] = new[] { ("ration", 3.0), ("parts", 1.8), ("cell", 1.5), ("o2can", 2), ("medkit", 0.3), ("spirits", 0.5), ("organics", 1.2) },
        ["City"] = new[] { ("ferrite", 5.0), ("cuprite", 3), ("rareearth", 1.5), ("steel", 2), ("wire", 1.2), ("chem", 1.5), ("machine", 0.5), ("cell", 1.2), ("arms", 0.3) },   // ore and a little finished metal: a city on its own ground grows its food and makes most of what it needs
        ["Habitat"] = new[] { ("ration", 22.0), ("water", 30), ("organics", 8), ("polymer", 3), ("chem", 2), ("electronics", 1.1), ("medkit", 1.2), ("bandage", 4), ("patch", 2), ("sealant", 3), ("wire", 2), ("steel", 2) },
    };
    static readonly string[] Stocked = { "ration", "water", "feast", "bandage", "splint", "medkit", "patch", "cable", "sealant", "parts", "o2can", "airtank", "cell", "icell", "suit", "drill", "torch", "pistol", "rounds", "ferrite", "cuprite", "rareearth", "scrap", "steel", "wire", "polymer", "chem", "organics", "textile", "electronics", "machine", "spirits" };

    /// <summary>The fewest a market keeps of things sold by the handful, where eight would be no use: rounds go a magazine at a time.</summary>
    static readonly Dictionary<string, double> Least = new() { ["rounds"] = 160, ["bandage"] = 16, ["ration"] = 24, ["water"] = 24 };
    /// <summary>Ship ammunition, where it is kept and how much: the foundries make it, the hubs and the outposts on the edge sell it.</summary>
    static readonly Dictionary<string, (string g, double n)[]> Armoury = new() { ["Foundry"] = new[] { ("shells", 900.0), ("rockets", 40) }, ["Trade hub"] = new[] { ("shells", 500.0), ("rockets", 16) }, ["Outpost"] = new[] { ("shells", 300.0), ("rockets", 8) } };
    /// <summary>What each kind of station deals in besides: extractors, and machinery out of wrecks.</summary>
    static readonly string[] Parts = { "pump", "avionics", "capacitor", "thruster" };
    public static readonly Dictionary<string, string[]> Deals = new() { ["Trade hub"] = new[] { "extractor", "avionics", "capacitor", "pump" }, ["Refinery"] = new[] { "extractor", "pump", "capacitor" }, ["Agri-ring"] = new[] { "pump" }, ["Foundry"] = new[] { "thruster", "avionics", "pump", "capacitor" }, ["Habitat"] = new[] { "pump", "capacitor", "avionics" }, ["Outpost"] = new[] { "extractor", "pump", "rover", "bike", "kit_core", "kit_battery", "kit_solar", "kit_charger", "kit_hab", "kit_tanks", "kit_icedrill", "kit_melter", "kit_electrolyser", "kit_silo", "kit_greenhouse", "kit_drone", "kit_computer", "fuelrod" }, ["City"] = new[] { "rover", "bike", "hauler", "pump", "avionics", "capacitor", "kit_core", "kit_battery", "kit_solar", "kit_charger", "kit_hab", "kit_tanks", "kit_icedrill", "kit_melter", "kit_electrolyser", "kit_reactor", "kit_silo", "kit_greenhouse", "kit_refinery", "kit_pad", "kit_drone", "kit_computer", "fuelrod" } };

    public static Economy Create(StarSystem sys)
    {
        var e = new Economy { R = new(Rng.Hash(sys.Seed, "economy")) };
        foreach (var s in sys.Sites.Where(s => s.Def == "station")) e.Open(s, sys.CityOf(s.Id)?.Trade ?? 1);
        string[] names = { "Margin Call", "Second Wind", "Dry Tonnage", "Ketterick", "Long Haul Lucy", "Ansel 114", "Ansel 120", "Ansel 131", "Blue Ledger", "Orrery", "Tin Psalm", "Halfway Debt", "Nadir", "Wren", "Small Mercy", "Ansel 207", "Ansel 212", "Ansel 218", "Parson's Tare", "Kite", "Old Tom Ballast", "Third Notice", "Ansel 231", "Lark of Vex", "Two Kettles", "Ansel 240", "Marrow", "Plain Dealing", "Ansel 244", "Sixpence" };
        foreach (var n in names.Take(TradersFor(sys))) { var at = e.R.Pick(e.Stations).Id; e.Traders.Add(new() { Name = n, Company = n.StartsWith("Ansel") ? "Ansel Freight" : "Independent", From = at, To = at, Hold = (int)e.R.Int(70, 190), Credits = e.R.Int(15000, 50000) }); }
        return e;
    }
    /// <summary>Starts the books of a station, for a new game or for one that was not there when the game was saved.</summary>
    public void Open(SiteDef s, double scale = 1)
    {
        var st = new StationState { Id = s.Id }; Lean(st, s, scale); Shelve(st, s.Type, scale); Stations.Add(st);
    }
    /// <summary>Opens a shelf for everything the station deals in that it has none for, so goods added since a save was made are on sale in it.</summary>
    /// <param name="scale">how much more than an orbital station a place trades: a city's port, by its people</param>
    public void Shelve(StationState st, string type, double scale = 1)
    {
            foreach (var (g, n) in Make[type]) st.Made.TryAdd(g, n * scale); foreach (var (g, n) in Use[type]) st.Used.TryAdd(g, n * DMath.Pow(scale, 0.4));   /* a big city makes most of what it needs on its own ground: what it takes from orbit grows slowly with it */
            foreach (var g in Stocked.Concat(st.Made.Keys).Concat(st.Used.Keys).Concat(Deals[type]).Distinct())
            {
                if (st.Target.ContainsKey(g)) { if (st.Target[g] < Least.GetValueOrDefault(g)) st.Target[g] = Least[g]; continue; }
                double flow = Math.Max(st.Made.GetValueOrDefault(g), st.Used.GetValueOrDefault(g)); st.Target[g] = Math.Max(Least.GetValueOrDefault(g, 8), Math.Round(flow * 12));
                st.Stock[g] = Math.Round(st.Target[g] * (st.Made.ContainsKey(g) ? R.Int(120, 240) : R.Int(35, 90)) / 100.0);
            }
            if (Armoury.TryGetValue(type, out var arms)) foreach (var (g, n) in arms) if (!st.Target.ContainsKey(g)) { var r = new Rng(Rng.Hash(7, st.Id + g)); st.Target[g] = n; st.Stock[g] = Math.Round(n * r.Int(50, 120) / 100.0); }   /* their own dice, so the rest of the market comes out as it did before there were guns */
    }
    public StationState St(string id) => Stations.First(s => s.Id == id);

    /// <summary>Scratch for <see cref="Tick"/>, kept from one minute to the next so that a catch-up of hundreds of minutes makes no garbage: what is on its way to each station by good, and the goods a trader's port has to spare with what they hold and ask.</summary>
    readonly Dictionary<string, Dictionary<string, double>> _inbound = new(); readonly Dictionary<string, (double have, int ask)> _spare = new();
    Dictionary<string, double> Coming(string to) { if (!_inbound.TryGetValue(to, out var d)) _inbound[to] = d = new(); return d; }
    /// <summary>One minute of economy, or several in one step when a sleeping system catches up (by the same rules: nothing comes back faster than it would have). Production needs its inputs: a factory starved of steel makes fewer machines.</summary>
    public void Tick(StarSystem sys, double now, int minutes = 1)
    {
        double h = minutes / 60.0, relax = minutes == 1 ? 0.002 : 1 - DMath.Pow(0.998, minutes); Landing?.Invoke(this, sys, now); List<Trader>? gone = null;
        foreach (var s in Stations)
        {
            double fed = s.Used.Count == 0 ? 1 : s.Used.Average(u => Math.Min(1, s.Stock[u.Key] / Math.Max(1, u.Value * 2)));
            foreach (var (g, n) in s.Used) s.Stock[g] = Math.Max(0, s.Stock[g] - n * h);
            foreach (var (g, n) in s.Made) if (s.Ratio(g) < 3) { double add = n * h * (0.25 + 0.75 * fed); s.Stock[g] = minutes == 1 ? s.Stock[g] + add : Math.Min(s.Stock[g] + add, 3 * Math.Max(1, s.Target[g])); }   /* a long step stops where minute steps would have stopped */
            foreach (var g in s.Stock.Keys) if (!s.Made.ContainsKey(g) && !s.Used.ContainsKey(g)) { ref var v = ref System.Runtime.InteropServices.CollectionsMarshal.GetValueRefOrNullRef(s.Stock, g); v += (s.Target[g] * 0.7 - v) * relax; }  // small local workshops and odds and ends (changed in place, which leaves the keys' order alone)
        }
        foreach (var d in _inbound.Values) d.Clear(); foreach (var o in Traders) if (o.Qty > 0) { var c = Coming(o.To); c[o.Good] = c.GetValueOrDefault(o.Good) + o.Qty; }   /* what is on its way where, kept up to date below: the same sums as asking every trader, without asking every trader */
        foreach (var t in Traders)
        {
            if (now < t.Eta) continue; if (t.To == "") { if (Gone != null) (gone ??= new()).Add(t); continue; }   /* out of the wells: it jumps for another star */
            var here = St(t.To); if (t.Qty > 0) { t.Credits += here.SellValue(t.Good, t.Qty); here.Stock[t.Good] += t.Qty; Coming(t.To)[t.Good] -= t.Qty; t.Qty = 0; }
            t.From = t.To; if (Abroad?.Invoke(sys, t, here, now) == true) continue; double best = 25; string? good = null, dest = null; int qty = 0;
            var spare = _spare; spare.Clear(); foreach (var (g, have) in here.Stock) if (here.Ratio(g) >= 0.6) spare[g] = (have, here.Ask(g));   /* what this port has to spare and asks for it, worked out once a search */
            foreach (var d in Stations)
            {
                if (d == here) continue; var inb = Coming(d.Id);
                foreach (var g in d.Target.Keys)
                {
                    if (!spare.TryGetValue(g, out var sp)) continue; var (have, a) = sp;
                    int q = (int)Math.Min(Math.Min(t.Hold * 4 / Items.Get(g).Bulk, have * 0.4), t.Credits / a); if (q < 1) continue;
                    double coming = d.Stock[g] + inb.GetValueOrDefault(g); q = Math.Min(q, (int)(d.Target[g] * 2 - coming)); if (q < 1) continue;  // no more than they can use
                    double sold = coming + q * 0.5, p = Items.Get(g).Price * Math.Clamp(DMath.Pow(d.Target[g] / Math.Max(1, sold), 0.45), 0.4, 3.2) * 0.94;
                    double gain = (p - a) * q; if (gain <= 25) continue; gain *= 1 + 8 * Math.Max(0, 1 - sold / d.Target[g] * 2);  // stations with empty shelves pay a bonus on arrival, so small essentials get carried too
                    if (gain > best) { best = gain; good = g; dest = d.Id; qty = q; }
                }
            }
            if (good == null) { if (R.Chance(4)) { t.To = R.Pick(Stations).Id; t.Eta = now + R.Int(1800, 5400); t.Leaves = now + 300; } else t.Leaves = t.Eta = now + 300; t.Credits = Math.Max(t.Credits, 8000); continue; }
            t.Credits -= here.BuyCost(good, qty); here.Stock[good] -= qty; t.Good = good; t.Qty = qty; t.To = dest!; { var c = Coming(dest!); c[good] = c.GetValueOrDefault(good) + qty; } t.Eta = now + R.Int(2400, 6600); t.Leaves = now + Math.Min(2400, (t.Eta - now) * 0.42);
        }
        if (gone != null) foreach (var t in gone) { Traders.Remove(t); Gone!(this, t, now); }
        if (minutes > 1) return;   /* a catch-up's long steps leave the boards alone: nobody reads them, and the minute steps at its end post them fresh */
        foreach (var s in Stations) { s.Board.RemoveAll(c => c.Expires < now + 3600 || c.Kind == "supply" && c.Faction == "" && !c.Abroad && c.Qty > 1 && s.Ratio(c.Good) >= 1 || c.Kind == "haul" && c.Camp && St(c.To).Ratio(c.Good) >= 0.8);   /* a shortage the traders, or somebody, have made up is no longer worth posting */ while (s.Board.Count(c => c.Faction == "" && !c.Abroad) < 6) s.Board.Add(MakeContract(sys, s, now)); Posts?.Invoke(sys, s, now); Far?.Invoke(sys, s, now); }
    }

    /// <summary>What a camp cannot do without: a shortage of these is worth a run out to it.</summary>
    public static readonly string[] CampNeeds = { "ration", "o2can", "medkit", "parts", "cell" };
    /// <summary>A bulk lift down to a camp short of something this station makes or holds plenty of: enough to see it through for days, sized to a hold rather than a pack, and paid for the landing at the end of it. Camps are not sent small lots: nobody goes down through a gravity well for a crate.</summary>
    bool LiftDown(StarSystem sys, StationState s, SiteDef site, Contract c)
    {
        if (site.Ground != "") return false;   // lifts down start in orbit
        var want = sys.Sites.Where(x => x.Ground != "" && x.Def == "station" && x.Id != s.Id).Select(x => (site: x, st: St(x.Id))).SelectMany(x => (x.site.Type == "City" ? x.st.Used.Keys.Where(g => Items.Get(g).Freight) : CampNeeds).Where(g => x.st.Used.ContainsKey(g) && x.st.Ratio(g) < 0.5 && (s.Made.ContainsKey(g) || s.Ratio(g) > 1.2)).Select(g => (x.site, g)))
            .Where(x => !Stations.Any(o => o.Board.Any(b => b.Camp && b.To == x.site.Id && b.Good == x.g))).ToList();
        if (want.Count == 0) return false; var (camp, good) = R.Pick(want); var it = Items.Get(good); var cs = St(camp.Id);
        int q = (int)Math.Ceiling(cs.Target[good] * R.Range(1.1, 1.6) - cs.Stock[good]); q = Math.Clamp(q, (int)Math.Ceiling(LiftLeast / it.Bulk), (int)(HullDef.Pelican.Hold / it.Bulk));
        c.Kind = "haul"; c.Camp = true; c.Good = good; c.To = camp.Id; c.Qty = q; c.Pay = LiftPay(sys, camp, good, q); c.Title = $"Bulk lift: {q}x {it.Name} down to {camp.Name}"; return true;
    }
    /// <summary>A bulk lift up from a camp: a hold full of what it digs, to a station that uses it. Three sizes: a Merlin's load, a Kestrel's, and one only a Pelican can take in one go.</summary>
    bool LiftUp(StarSystem sys, StationState s, SiteDef site, Contract c)
    {
        var goods = s.Made.Keys.Where(g => Items.Get(g).Freight && s.Ratio(g) > 0.5).ToList(); if (goods.Count == 0) return false; var good = R.Pick(goods); var it = Items.Get(good);
        bool Orbit(StationState x) => x != s && sys.Sites.First(y => y.Id == x.Id).Ground == ""; var to = Stations.Where(x => Orbit(x) && x.Used.ContainsKey(good)).ToList(); if (to.Count == 0) to = Stations.Where(x => Orbit(x) && x.Target.ContainsKey(good)).ToList(); if (to.Count == 0) return false;
        var over = to.Where(x => sys.Sites.First(y => y.Id == x.Id).Body == site.Body).ToList(); if (over.Count > 0 && R.Chance(70)) to = over;   /* most go to a station over the same world */
        var pick = R.Pick(to).Id; var d = sys.Sites.First(x => x.Id == pick); int size = (int)R.Int(0, 9); double bulk = size < 2 ? R.Range(LiftLeast, 85) : size < 7 ? R.Range(95, HullDef.Kestrel.Hold) : R.Range(220, HullDef.Pelican.Hold);
        c.Kind = "haul"; c.Good = good; c.To = d.Id; c.Qty = Math.Max(1, (int)(bulk / it.Bulk)); c.Pay = LiftPay(sys, site, good, c.Qty); c.Title = $"Bulk lift: {c.Qty}x {it.Name} up to {d.Name}"; return true;
    }
    /// <summary>A city short of something asks for it in bulk on its own board: bought wherever it can be found and brought down in a hold's worth, the landing paid on top.</summary>
    bool BulkSupply(StarSystem sys, StationState s, SiteDef site, Contract c)
    {
        var shorts = s.Used.Keys.Where(g => Items.Get(g).Freight && s.Ratio(g) < 0.7 && !s.Board.Any(b => b.Kind == "supply" && b.Good == g)).ToList(); if (shorts.Count == 0) return false; var good = R.Pick(shorts); var it = Items.Get(good);
        int q = Math.Clamp((int)Math.Ceiling(s.Target[good] * R.Range(0.6, 1.0) - s.Stock[good]), (int)Math.Ceiling(LiftLeast / it.Bulk), (int)(HullDef.Pelican.Hold / it.Bulk));
        c.Kind = "supply"; c.Good = good; c.To = s.Id; c.Qty = q; c.Pay = (int)(s.Mid(good) * q * 1.15) + LiftPay(sys, site, good, q); c.Title = $"Bulk supply: {q}x {it.Name} down to {site.Name}"; return true;
    }
    /// <summary>The least a bulk lift carries, in hold space.</summary>
    public const double LiftLeast = 36;
    /// <summary>A lift pays by the load and for the landing or the climb out: more where the camp's world is heavy, much more through air.</summary>
    int LiftPay(StarSystem sys, SiteDef camp, string good, int q) { var it = Items.Get(good); return (int)((900 + it.Bulk * q * 22 + q * it.Price * 0.15) * World.GroundPay(sys.Bodies[camp.Body]) + R.Int(0, 400)); }
    /// <summary>Makes a contract for work round a camp, on its own ground, if one can be found: set by the world, which knows the ground.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public Func<SiteDef, Rng, Contract, bool>? Camp;
    /// <summary>Makes a contract for work on a body's ground, if one can be found: set by the world, which knows the ground.</summary>
    [System.Text.Json.Serialization.JsonIgnore] public Func<SiteDef, Rng, Contract, bool>? Ground;
    bool CampWork(SiteDef site, Contract c) => Camp != null && Camp(site, R, c);
    Contract MakeContract(StarSystem sys, StationState s, double now)
    {
        var site = sys.Sites.First(x => x.Id == s.Id); var c = new Contract { Id = sys.Ref($"c{NextContract++}"), From = s.Id, Client = R.Pick(site.Companies), Expires = now + R.Int(20, 60) * 3600 }; int roll = (int)R.Int(0, 99);
        if (site.Type == "Outpost" && (roll < 40 ? LiftUp(sys, s, site, c) || CampWork(site, c) : CampWork(site, c) || LiftUp(sys, s, site, c))) return c;   // a camp's board: lifts up to orbit, and work on its own ground
        if (site.Type == "City" && (roll < 35 ? LiftUp(sys, s, site, c) : roll < 55 ? BulkSupply(sys, s, site, c) || LiftUp(sys, s, site, c) : CampWork(site, c) || LiftUp(sys, s, site, c))) return c;   // a port's board: lifts up, its own shortfalls brought down in bulk, work out on the land round the city
        var shorts = s.Used.Keys.Where(g => s.Ratio(g) < 0.6 && Items.Get(g).Price >= 20).ToList();
        if (roll < 28 && shorts.Count > 0)
        {
            c.Kind = "supply"; c.Good = R.Pick(shorts); c.To = s.Id; c.Qty = (int)R.Int(4, 14); c.Pay = (int)(s.Mid(c.Good) * c.Qty * 1.35 + 250); c.Title = $"Supply {c.Qty}x {Items.Get(c.Good).Name} to {site.Name}";
        }
        else if (roll >= 41 && roll < 46 && Parts.Except(Deals[site.Type]).ToList() is { Count: > 0 } big)   // a part the station has no source for: strip one from a derelict, or buy it elsewhere and carry it
        {
            c.Kind = "supply"; c.Good = R.Pick(big); c.To = s.Id; c.Qty = 1; c.Pay = (int)(Items.Get(c.Good).Price * 1.45 + R.Int(2, 6) * 100); c.Title = $"Salvage a {Items.Get(c.Good).Name.ToLower()} for {site.Name}";
        }
        else if (roll >= 46 && roll < 60 && Ground != null && Ground(site, R, c)) { }   // work on the ground of a body
        else if (roll < 46 && sys.Sites.Any(x => x.Def == "wreck" && !World.IsFind(x.Id)))
        {
            var w = R.Pick(sys.Sites.Where(x => x.Def == "wreck" && !World.IsFind(x.Id)).ToList()); c.Kind = "salvage"; c.Site = w.Id; c.To = s.Id; c.Pay = (int)R.Int(26, 44) * 100; c.Title = $"Recover the flight recorder from {w.Name[10..]}";
        }
        else if (roll >= 60 && roll < 72 && LiftDown(sys, s, site, c)) { }   // a camp on a moon running short of what this place makes
        else if (!HaulFrom(sys, s)) Want(sys, s, site, c);   /* nowhere to haul to and nothing to haul: something it uses, wanted */
        else
        {
            var d = R.Pick(sys.Sites.Where(x => x.Def == "station" && x.Id != s.Id && x.Ground == "").ToList()); c.Kind = "haul"; c.Good = R.Pick(s.Made.Keys.Where(g => Items.Get(g).Freight).ToList()); c.To = d.Id; int size = (int)R.Int(0, 9); c.Qty = (int)Math.Min(size < 4 ? R.Int(6, 14) : size < 8 ? R.Int(14, 26) : R.Int(26, 38), HullDef.Kestrel.Hold / Items.Get(c.Good).Bulk);  // small, medium, and loads that fill a Kestrel's hold
            c.Pay = (int)(700 + c.Qty * (30 + Items.Get(c.Good).Price * 0.22) + R.Int(0, 400)); if (R.Chance(5)) { c.Limit = R.Int(20, 35) * 60; c.Pay = (int)(c.Pay * 1.5); } c.Title = $"{(c.Limit > 0 ? "Rush" : "Haul")} {c.Qty}x {Items.Get(c.Good).Name} to {d.Name}";
        }
        return c;
    }
}
