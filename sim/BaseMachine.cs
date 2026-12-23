namespace ColdBlack.Sim;

/// <summary>The modules that make a base look after itself: a reactor for steady power day and night, fuelled by hand once in weeks; an ore silo whose conveyors take the ore from the extractors the base feeds; a greenhouse that grows food and makes air from water and light.</summary>
public partial class World
{
    // ---- tuning
    /// <summary>What a reactor gives at full power, kW, and the seconds of full power in a fuel rod (three weeks). A reactor follows the load: it burns only for what the base uses or stores.</summary>
    public const double ReactorKw = 12, RodLife = 21 * 24 * 3600;
    /// <summary>Pieces of ore an ore silo holds.</summary>
    public const int SiloHolds = 600;
    /// <summary>A greenhouse: water it drinks, kg an hour; greens it grows, an hour; how many it can hold ripe; air it makes, m³ an hour.</summary>
    public const double GrowWater = 1.2, GrowRate = 0.5, CropMax = 12, GrowAir = 1.5;
    /// <summary>A refinery's recipes: so much of an ore from the silos makes one piece of a good. Hours a piece takes; pieces its bin holds.</summary>
    public static readonly (string ore, int n, string good)[] Recipes = { ("ferrite", 2, "steel"), ("cuprite", 2, "wire"), ("rareearth", 4, "electronics") };
    public const double RefineHours = 0.1; public const int BinHolds = 100;
    /// <summary>The recipe a refinery would work next: the one whose ore the silos hold most of, as long as there is enough for a piece.</summary>
    static (string ore, int n, string good)? NextRecipe(List<Module> b) { var silos = b.Where(m => m.Kind == "silo").ToList(); int Has(string o) => silos.Sum(s => s.Ore.GetValueOrDefault(o)); return Recipes.Where(r => Has(r.ore) >= r.n).OrderByDescending(r => Has(r.ore) / r.n).Select(r => ((string, int, string)?)r).FirstOrDefault(); }
    /// <summary>A refinery's work for h hours at full power: pieces made from the silos' ore into its bin.</summary>
    void Refine(List<Module> b, Module m, double h)
    {
        m.Part += h / RefineHours;
        while (m.Part >= 1 && m.Bin.Values.Sum() < BinHolds && NextRecipe(b) is var (ore, n, good)) { m.Part -= 1; int need = n; foreach (var s in b.Where(x => x.Kind == "silo")) { int k = Math.Min(need, s.Ore.GetValueOrDefault(ore)); if (k <= 0) continue; s.Ore[ore] -= k; if (s.Ore[ore] == 0) s.Ore.Remove(ore); need -= k; } m.Bin[good] = m.Bin.GetValueOrDefault(good) + 1; }
        if (NextRecipe(b) == null || m.Bin.Values.Sum() >= BinHolds) m.Part = Math.Min(m.Part, 0.99);
    }
    /// <summary>A landing pad's freight hand: hours between its calls; what it pays for what it takes, as a share of the list price where no station of its system buys it (else see <see cref="SellFreight"/>); and what it charges for what it brings, over what it costs at the system's cheapest station (<see cref="FreightPrice"/>), or over list price where none has it.</summary>
    public const double FreightHours = 6, FreightSells = 0.7, FreightBuys = 1.3;
    /// <summary>A reactor's rod is reordered with less than this many seconds of full power left; air bottles when the tanks hold less than this share and nothing makes air.</summary>
    public const double ReorderRod = 5 * 86400, ReorderAir = 0.25;
    /// <summary>Each minute: a powered pad counts the hours to the freight hand's next call. When it comes it takes the refinery bins and the silos' ore and pays the owner for them, and brings a fuel rod for a reactor running low and air bottles for tanks running low, if the owner can pay.</summary>
    void Freight(List<Module> b, double dt, bool powered)
    {
        var pad = b.FirstOrDefault(m => m.Kind == "pad" && m.On); if (pad == null || !powered) return; pad.Part += dt / 3600; if (pad.Part < FreightHours || !Ticking(SysHere)) return; pad.Part = 0;   /* in a sleeping system it waits: it sells at that system's stations, whose books stand still, and calls in the first minute after somebody comes */
        var p = Who(pad.Owner); var ys = p == null ? SynById(pad.Owner) : null; if (p == null && ys == null) return; int got = 0, paid = 0; var sold = new List<string>(); string where = CoreOf(pad)?.Name ?? "the base";
        long Purse() => p != null ? p.Credits : ys!.Supplies ? ys.Treasury : 0; void Spend(int c) { if (p != null) p.Credits -= c; else SynSpend(ys!, c, $"the freight hand's supplies for {where}"); }   /* a syndicate base is paid from the treasury, by its rules */
        foreach (var m in b) foreach (var bin in m.Kind switch { "refinery" => new[] { m.Bin }, "silo" => new[] { m.Ore }, _ => Array.Empty<Dictionary<string, int>>() })
            foreach (var (k, n) in bin.ToList()) { if (n <= 0) continue; got += SellFreight(k, n); sold.Add($"{n} {Items.Get(k).Name.ToLower()}"); bin.Remove(k); }
        if (p != null) p.Credits = (int)Math.Min(int.MaxValue, (long)p.Credits + got); else if (got > 0) got = (int)SynEarn(ys!, got, $"the freight hand bought {string.Join(", ", sold)} at {where}");
        foreach (var r in b.Where(m => m.Kind == "reactor" && m.Fuel < ReorderRod)) { var (k, c) = BuyFreight("fuelrod", 1, (int)Math.Min(int.MaxValue, Purse())); if (k < 1) break; Spend(c); paid += c; r.Fuel += RodLife; }   /* at the system's own prices (sim/GroundAll.cs) */
        var (air, amax) = AirOf(b); if (amax > 0 && air < amax * ReorderAir && !b.Any(m => m.Kind is "electrolyser" or "greenhouse")) { var (n, c) = BuyFreight("airtank", (int)((amax - air) / BottleAir), (int)Math.Min(int.MaxValue, Purse())); if (n > 0) { Spend(c); paid += c; Draw_(b, -n * BottleAir); } }
        pad.Gen = got; pad.Draw = paid; if (got > 0 || paid > 0) { var line = $"The freight hand called at {where}: {(got > 0 ? $"sold {string.Join(", ", sold)} for {got} cr" : "nothing to sell")}{(paid > 0 ? $", brought supplies for {paid} cr" : "")}{(ys != null ? $". The treasury holds {ys.Treasury:#,0} cr" : "")}"; if (p != null) { Tell(p, line); Event("cash", p.Id, 1); } else SynTell(ys!, Perm.Pay | Perm.Bases, line); }
    }
    /// <summary>Whether a refinery has work: ore for a piece in the silos and room in its bin.</summary>
    static bool Refining(List<Module> b, Module m) => m.Bin.Values.Sum() < BinHolds && NextRecipe(b) != null;

    /// <summary>What a base's reactors give this step, kWh, and what they burn of their rods: they make up what the sun and the store do not cover, and fill the store, up to their power.</summary>
    double Reactors(List<Module> b, double short_, double dt)
    {
        var rs = b.Where(m => m.Kind == "reactor" && m.On && m.Fuel > 0).ToList(); if (rs.Count == 0 || short_ <= 0) return 0; double cap = rs.Sum(r => ReactorKw * Eff(r)) * dt / 3600, give = Math.Min(cap, short_);
        foreach (var r in rs) r.Fuel = Math.Max(0, r.Fuel - dt * give / cap); return give;
    }
    /// <summary>Each minute: the base's silos take the ore out of the extractors it feeds, as long as they have room.</summary>
    void Convey(List<Module> b, List<Rig> rigs, bool powered)
    {
        var silos = b.Where(m => m.Kind == "silo" && m.On).ToList(); if (silos.Count == 0 || !powered) return;
        foreach (var r in rigs) { Settle(r); var ore = OreIds[r.Kind]; for (int i = 0; i < r.Cans.Length; i++) foreach (var s in silos) { int k = Math.Min(r.Cans[i], SiloHolds - s.Ore.Values.Sum()); if (k <= 0) continue; r.Cans[i] -= k; s.Ore[ore] = s.Ore.GetValueOrDefault(ore) + k; } }
    }
    /// <summary>A greenhouse's work for h hours at full power: water drunk, greens grown, air made.</summary>
    void Grow(List<Module> b, Module g, double h) { double kg = TakeWater(b, GrowWater * h), f = kg / (GrowWater * h); g.Crop = Math.Min(CropMax, g.Crop + GrowRate * h * f); Draw_(b, -GrowAir * h * f); }

    /// <summary>What can be done with a reactor, a silo or a greenhouse, for <see cref="ModuleAim"/>.</summary>
    Aim? MachineAim(Player p, Module m, string part, string key, Module? core, List<Module> b, bool may, bool free)
    {
        string whose = may ? "" : $"belongs to {m.OwnerName}"; if (may && m.Kind is "silo" or "refinery" && !MayTake(p, m.Owner)) { whose = $"{m.OwnerName}'s stock: the owner keeps it"; may = false; }
        switch (m.Kind)
        {
            case "reactor": { bool has = p.InHand == "fuelrod", room = m.Fuel < RodLife * 0.05; string left = m.Fuel > 0 ? $"{m.Fuel / 86400:0.0} days of fuel at full power" : "no fuel"; return new(key, $"Reactor  {left}", part == "rod" && has && room ? "fit fuel rod" : "", 1.5, part != "rod" ? (core == null ? "not joined to a base" : "") : !room ? "the rod in it is not spent" : Want(p, "fuelrod"), Tool: true); }
            case "silo": { int n = m.Ore.Values.Sum(); string what = n == 0 ? "empty" : string.Join(", ", m.Ore.Where(kv => kv.Value > 0).Select(kv => $"{kv.Value} {Items.Get(kv.Key).Name.ToLower()}")); var first = m.Ore.FirstOrDefault(kv => kv.Value > 0).Key;
                return new(key, $"Ore silo  {what}", part == "chute" && may && free && n > 0 && first != null && p.Fits(first) ? "empty into your pack" : "", 0.6, part != "chute" ? (core == null ? "not joined to a base" : $"{RigsOn(b).Count} extractors on its conveyors") : whose != "" ? whose : !free ? "your hands are full" : n == 0 ? "empty" : first != null && !p.Fits(first) ? "your pack is full" : ""); }
            case "refinery": { int n = m.Bin.Values.Sum(); string what = n == 0 ? "bin empty" : string.Join(", ", m.Bin.Where(kv => kv.Value > 0).Select(kv => $"{kv.Value} {Items.Get(kv.Key).Name.ToLower()}")); var first = m.Bin.FirstOrDefault(kv => kv.Value > 0).Key; var next = NextRecipe(b);
                return new(key, $"Refinery  {what}", part == "bin" && may && free && n > 0 && first != null && p.Fits(first) ? "take what it made" : "", 0.6, part != "bin" ? (core == null ? "not joined to a base" : next is var (o, k, g) ? $"making {Items.Get(g).Name.ToLower()} from {Items.Get(o).Name.ToLower()}" : "no ore in the silos") : whose != "" ? whose : !free ? "your hands are full" : n == 0 ? "empty" : first != null && !p.Fits(first) ? "your pack is full" : ""); }
            case "pad": return new(key, $"Landing pad  freight in {Math.Max(0, FreightHours - m.Part):0.0} h", "", 0, core == null ? "not joined to a base" : m.Gen + m.Draw > 0 ? $"last call sold {m.Gen:0} cr, brought {m.Draw:0} cr" : "");
            case "greenhouse": { int ripe = (int)m.Crop; var (_, water) = WetOf(b); return new(key, $"Greenhouse  {ripe} greens ripe", part == "crop" && may && ripe > 0 && p.Fits("greens") ? "pick greens" : "", 0.8, part != "crop" ? (core == null ? "not joined to a base" : water <= 0.01 ? "no water" : !(Stored(b).kwh > 0) ? "no power" : "") : whose != "" ? whose : ripe == 0 ? "nothing ripe" : !p.Fits("greens") ? "your pack is full" : ""); }
        }
        return null;
    }
    /// <summary>Doing what <see cref="MachineAim"/> offered. Whether it was one of these.</summary>
    bool DoMachine(Player p, Module m, string part)
    {
        switch (m.Kind)
        {
            case "reactor": if (part == "rod" && p.Has("fuelrod") && m.Fuel < RodLife * 0.05) { p.Give("fuelrod", -1); m.Fuel += RodLife; m.On = true; Event("clunk", p.Id, 1); } return true;
            case "silo": if (part == "chute" && MayTake(p, m.Owner) && p.Load == null) { foreach (var k in m.Ore.Keys.ToList()) { int got = Pocket(p, k, m.Ore[k]); m.Ore[k] -= got; if (m.Ore[k] == 0) m.Ore.Remove(k); if (got > 0) Event("pick", p.Id, 1); } if (m.Ore.Values.Sum() > 0) Tell(p, "Your pack is full. Stow the ore in your hold"); } return true;
            case "refinery": if (part == "bin" && MayTake(p, m.Owner) && p.Load == null) { foreach (var k in m.Bin.Keys.ToList()) { int got = Pocket(p, k, m.Bin[k]); m.Bin[k] -= got; if (m.Bin[k] == 0) m.Bin.Remove(k); if (got > 0) Event("pick", p.Id, 1); } if (m.Bin.Values.Sum() > 0) Tell(p, "Your pack is full. Stow the goods in your hold"); } return true;
            case "greenhouse": if (part == "crop" && May(p, m.Owner)) { int n = Pocket(p, "greens", (int)m.Crop); m.Crop -= n; if (n > 0) Event("pick", p.Id, 1); } return true;
        }
        return false;
    }
}
