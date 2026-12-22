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

    /// <summary>What a base's reactors give this step, kWh, and what they burn of their rods: they make up what the sun and the store do not cover, and fill the store, up to their power.</summary>
    double Reactors(List<Module> b, double short_, double dt)
    {
        var rs = b.Where(m => m.Kind == "reactor" && m.On && m.Fuel > 0).ToList(); if (rs.Count == 0 || short_ <= 0) return 0; double cap = rs.Count * ReactorKw * dt / 3600, give = Math.Min(cap, short_);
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
        string whose = may ? "" : $"belongs to {m.OwnerName}";
        switch (m.Kind)
        {
            case "reactor": { bool has = p.InHand == "fuelrod", room = m.Fuel < RodLife * 0.05; string left = m.Fuel > 0 ? $"{m.Fuel / 86400:0.0} days of fuel at full power" : "no fuel"; return new(key, $"Reactor  {left}", part == "rod" && has && room ? "fit fuel rod" : "", 1.5, part != "rod" ? (core == null ? "not joined to a base" : "") : !room ? "the rod in it is not spent" : Want(p, "fuelrod"), Tool: true); }
            case "silo": { int n = m.Ore.Values.Sum(); string what = n == 0 ? "empty" : string.Join(", ", m.Ore.Where(kv => kv.Value > 0).Select(kv => $"{kv.Value} {Items.Get(kv.Key).Name.ToLower()}")); var first = m.Ore.FirstOrDefault(kv => kv.Value > 0).Key;
                return new(key, $"Ore silo  {what}", part == "chute" && may && free && n > 0 && first != null && p.Fits(first) ? "empty into your pack" : "", 0.6, part != "chute" ? (core == null ? "not joined to a base" : $"{RigsOn(b).Count} extractors on its conveyors") : whose != "" ? whose : !free ? "your hands are full" : n == 0 ? "empty" : first != null && !p.Fits(first) ? "your pack is full" : ""); }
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
            case "silo": if (part == "chute" && May(p, m.Owner) && p.Load == null) { foreach (var k in m.Ore.Keys.ToList()) { int got = Pocket(p, k, m.Ore[k]); m.Ore[k] -= got; if (m.Ore[k] == 0) m.Ore.Remove(k); if (got > 0) Event("pick", p.Id, 1); } if (m.Ore.Values.Sum() > 0) Tell(p, "Your pack is full. Stow the ore in your hold"); } return true;
            case "greenhouse": if (part == "crop" && May(p, m.Owner)) { int n = Pocket(p, "greens", (int)m.Crop); m.Crop -= n; if (n > 0) Event("pick", p.Id, 1); } return true;
        }
        return false;
    }
}
