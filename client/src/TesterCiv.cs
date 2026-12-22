using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>The factions: the standing page, a board with a faction's own work, fines at the credit office, and the customs screen at the Exchange. `tools/shots.sh OUT fac-`.</summary>
    async Task Powers()
    {
        static void Record(World w, Player p)
        {
            var home = w.FactionAt("home/st0"); var other = w.Sys.Sites.Select(s => s.Faction).First(f => f != home);
            p.Civic.Rep[home] = 22; p.Civic.Last[home] = "+4 for work done for the Authority"; p.Civic.Rep[other] = -18; p.Civic.Last[other] = "-6 for 3 stims carried aboard"; p.Civic.Rep["Vanguard Protectorate"] = -3; p.Civic.Last["Vanguard Protectorate"] = "-1 for working for the Authority";
            p.Civic.Fines.Add(new Fine { Faction = home, Why = "firing a weapon aboard " + w.Site("home/st0")!.Name, Where = w.Site("home/st0")!.Name, Amount = 400, At = w.Now - 3600 });
            p.Civic.Fines.Add(new Fine { Faction = other, Why = "striking a station at 11 m/s", Where = "Helemeth Smelter", Amount = 940, At = w.Now - Civ.Grace - 60 });
        }
        await Shot("fac-standing", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); Record(w, p); }, 20, 7, () => M.Ui.Factions());
        await Shot("fac-board", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Civic.Rep[w.FactionAt("home/st0")] = 22; }, 20, 7, () => M.Ui.Service("board", 0));
        await Shot("fac-fines", (w, p, s) => { Docked(w, s, p); Up(p, 54.2, -1.1); Record(w, p); }, 20, 7, () => M.Ui.Service("finance", 0));
        await Shot("fac-customs", (w, p, s) => { Docked(w, s, p); Stand(p, 19.0, -1.4); Aim2(p, new(20, 2.42, -4.955)); p.Civic.Rep[w.FactionAt("home/st0")] = 22; }, 70);
        await Shot("fac-customs-fined", (w, p, s) => { Docked(w, s, p); Stand(p, 19.0, -1.4); Aim2(p, new(20, 2.42, -4.955)); Record(w, p); }, 70);
    }
}
