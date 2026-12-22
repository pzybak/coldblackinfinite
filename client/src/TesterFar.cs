using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>Trade across systems: the board with jobs to the next star, the contracts page holding one, and the market's news of other systems. `tools/shots.sh OUT far-`.</summary>
    async Task Fars()
    {
        static void Take(World w, Ship s) { s.Cargo.Clear(); w.Econ.NextTick = w.Now; w.Tick(); var c = w.Econ.St("home/st0").Board.FirstOrDefault(c => c.Abroad && c.Kind == "haul"); if (c != null) w.Submit("p1", new CTrade("accept", c.Id)); }
        static void News(World w)
        {
            var far = w.SystemFor("s1"); int i = 0; foreach (var st in far.Econ.Stations)
            { var b = new Bulletin { At = w.Now - 3600 * (3 + 7 * i), Via = i % 2 == 0 ? far.Econ.Traders[i].Name : "a pilot" }; foreach (var g in st.Target.Keys) b.P[g] = new[] { st.Ask(g), st.Bid(g), (int)st.Stock[g] }; w.Prices[st.Id] = b; i++; }
        }
        await Shot("far-board", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); Take(w, s); }, 20, 7, () => M.Ui.Service("board", 0));
        await Shot("far-contracts", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); Take(w, s); }, 20, 7, () => M.Ui.Contracts());
        await Shot("far-news", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); News(w); }, 20, 7, () => M.Ui.MarketNews(false));
    }
}
