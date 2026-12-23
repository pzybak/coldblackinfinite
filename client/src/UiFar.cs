using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The menu's view of other systems: what a job to another star means for your ship. (The price lists heard from other systems are the market's OTHER SYSTEMS tab, TermMarket.cs.)</summary>
public partial class Ui
{
    /// <summary>"In Velka, 1 jump for your ship, about 31 fuel": the destination's system, jumps and fuel by the route planner for your ship's mass (with the job's cargo, if still to be loaded). Empty for a job in this system.</summary>
    string Jumps(Contract c, Ship? ship, bool named = false)
    {
        var k = c.FarSys; if (k == "" || k == W.SysHere) return ""; var star = W.StarOf(k).Name; var j = W.JumpsFor(ship ?? W.Mine(P), c);
        if (j == null) return W.Mine(P) == null ? $"In {star}" : $"In {star}: beyond your ship's reach as she is"; var (n, fuel) = j.Value; var s = ship ?? W.Mine(P)!;
        return $"{(named ? "" : $"In {star}, ")}{n} jump{(n == 1 ? "" : "s")}, about {fuel:0} fuel{(fuel > s.FuelMax ? ", more than her tanks hold" : fuel > s.Fuel ? $", {s.Fuel:0} aboard" : "")}";
    }
}
