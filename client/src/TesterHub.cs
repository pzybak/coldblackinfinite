using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>The hub, a picture of each tab, to lay beside the approved mockups. `tools/shots.sh OUT hub-`.</summary>
    async Task HubShots()
    {
        static void Kit(World w, Player p, Ship s)
        {   // a pack like the mockup's: a cutting torch in hand, some hurt, textile and scrap to make with
            Docked(w, s, p); Stand(p, 42.2, -10.3); p.Bag["torch"] = 1; p.Bag["textile"] = 4; p.Bag["scrap"] = 2; p.Bag["medkit"] = 2; p.Bag["o2can"] = 3; p.Bag["rounds"] = 100; p.Head = 60; p.ArmL = 40; p.SuitOn = false;
        }
        void Hand(string id) { var w = M.W!; var p = M.P; int i = p.Grid.S.FindIndex(x => x?.Id == id); if (i > 0) { w.Submit(p.Id, new CSlot("pack", i, "pack", 0)); M.Advance(0.05); } p.Slot = 0; }
        static void Crew(World w, Player p, Ship s)
        {
            void Do(Player q, CSyn c) { w.Submit(q.Id, c); w.Tick(); }
            Player Add(string n) { var q = w.Join(n); w.Connect(q, true); return q; }
            var b = Add("Vesna Orr"); var c = Add("Tomas Reyk"); var d = Add("Ilse Marr"); Do(p, new("found", "", "Iron Wake")); var y = w.SynOf(p.Id)!;
            foreach (var q in new[] { b, c, d }) { Do(p, new("invite", q.Id)); Do(q, new("accept", y.Id)); } Do(p, new("rank", b.Id, "", Rank.Officer)); Do(p, new("share", "", "", 1));
            Do(b, new("ping", "home/fd0")); p.Crew.Add(c.Id); Do(p, new("convoy")); Do(p, new("cinvite", c.Id)); Do(c, new("cjoin", w.Convoys[0].Id)); var cs = w.Mine(c)!; cs.Pos = s.Pos + new D3(400, 0, 300); cs.Vel = s.Vel; cs.RefVel = s.RefVel;
            c.Frame = s.Id; c.Pos = new(0, 0.05, -3); w.Tick(); s.Hands.Add(c.Id); Do(p, new("pay", c.Id, "", 2)); s.JumpDest = "s1";
        }
        await Shot("hub-pack", (w, p, s) => Kit(w, p, s), 20, 7, () => { M.Ui.Pack(); Hand("torch"); });
        await Shot("hub-pack-whole", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Bag.Remove("textile"); }, 20, 7, () => M.Ui.Pack());
        await Shot("hub-contracts", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Credits = 12480; foreach (var c in w.Econ.St("home/st0").Board.Where(c => c.Kind == "haul" && !c.Abroad).Take(2).ToList()) w.Submit("p1", new CTrade("accept", c.Id)); }, 20, 7, () => { var b = M.W!.Econ.St("home/st0").Board; foreach (var k in new[] { "salvage", "supply" }) if (b.FirstOrDefault(c => c.Kind == k) is { } c) M.W.Submit("p1", new CTrade("accept", c.Id)); M.Advance(0.05); M.Ui.Contracts(); });
        await Shot("hub-contracts-loan", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => M.Ui.Contracts());
        await Shot("hub-syndicate", (w, p, s) => Crew(w, p, s), 20, 7, () => M.Ui.Syndicate());
        await Shot("hub-fleet", (w, p, s) => Crew(w, p, s), 20, 7, () => M.Ui.Fleet());
        await Shot("hub-comms", (w, p, s) => Crew(w, p, s), 20, 7, () => { M.Hud.Heard("Vesna Orr\nMeet at the seam base.", false, true); M.Hud.Heard("Tomas Reyk\nOn my way.", false); M.Ui.Comms(); });
        await Shot("hub-factions", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => M.Ui.Factions());
        await Shot("hub-codex", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => M.Ui.Codex());
    }
}
