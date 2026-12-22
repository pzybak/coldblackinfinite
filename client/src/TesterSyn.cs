using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>Syndicates: the page with the roster, convoy and crew shares; members and marks on the system map and on the star chart. `tools/shots.sh OUT syn-`.</summary>
    async Task Syns()
    {
        static void Crew(World w, Player p, Ship s)
        {
            void Do(Player q, CSyn c) { w.Submit(q.Id, c); w.Tick(); }
            Player Add(string n) { var q = w.Join(n); w.Connect(q, true); return q; }
            var b = Add("Vesna Orr"); var c = Add("Tomas Reyk"); var d = Add("Ilse Marr"); Do(p, new("found", "", "Iron Wake")); var y = w.SynOf(p.Id)!;
            foreach (var q in new[] { b, c, d }) { Do(p, new("invite", q.Id)); Do(q, new("accept", y.Id)); } Do(p, new("rank", b.Id, "", Rank.Officer)); Do(p, new("share", "", "", 1)); Do(b, new("share", "", "", 1));
            w.ToClinic(b, "home/st2"); var far = w.SystemFor("s1").Sys.Sites.First(x => x.Def == "station" && x.Ground == "").Id; w.ToClinic(d, far); w.Connect(d, false);
            Do(b, new("ping", "home/fd0")); Do(c, new("ping", "s1")); p.Crew.Add(c.Id); Do(p, new("convoy")); Do(p, new("cinvite", c.Id)); Do(c, new("cjoin", w.Convoys[0].Id)); var cs = w.Mine(c)!; cs.Pos = s.Pos + new D3(400, 0, 300); cs.Vel = s.Vel; cs.RefVel = s.RefVel;
            c.Frame = s.Id; c.Pos = new(0, 0.05, -3); p.Crew.Add(c.Id); w.Tick(); s.Hands.Add(c.Id); Do(p, new("pay", c.Id, "", 2)); s.JumpDest = "s1";
        }
        await Shot("syn-page", (w, p, s) => Crew(w, p, s), 20, 7, () => M.Ui.Syndicate());
        await Shot("syn-map", (w, p, s) => Crew(w, p, s), 20, 7, () => M.Ui.Nav());
        await Shot("syn-chart", (w, p, s) => Crew(w, p, s), 30, 7, () => { M.Ui.StarSel = "s1"; M.Ui.Stars(); });
    }
}
