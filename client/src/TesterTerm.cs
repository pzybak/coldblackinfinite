using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>The station terminals, a picture of each page, to lay beside the approved mockups (TermMarket, TermYard, TermYardFit, TermYardHulls, TermBerths). `tools/shots.sh OUT term-`.</summary>
    async Task TermShots()
    {
        static void Desk(World w, Ship s, Player p) { Docked(w, s, p); Stand(p, 31.9, -1); p.Credits = 12480; }
        static void Heard(World w, string good, int bid, double ago)
        {   // another station of this system's prices, heard a while ago, paying well for one good
            var st = w.Econ.St("home/st2"); var b = new Bulletin { At = w.Now - ago }; foreach (var g in st.Target.Keys) b.P[g] = new[] { st.Ask(g), st.Bid(g), (int)st.Stock[g] }; b.P[good] = new[] { bid + 20, bid, 40 }; w.Prices["home/st2"] = b;
        }
        static void Cargo(Ship s, Player p) { s.Cargo.Clear(); s.Cargo["electronics"] = 4; s.Cargo["steel"] = 12; s.Cargo["organics"] = 20; p.Bag["medkit"] = 2; p.Bag["water"] = 5; }
        await Shot("term-market", (w, p, s) => { Desk(w, s, p); Cargo(s, p); Heard(w, "electronics", w.Econ.St("home/st0").Ask("electronics") + 39, 2400); }, 20, 7, () => { M.Ui._good = "electronics"; M.Ui._mq = 20; M.Ui.Service("market", 0); });
        await Shot("term-market-pack", (w, p, s) => { Desk(w, s, p); Cargo(s, p); }, 20, 7, () => { M.Ui._good = "medkit"; M.Ui._mq = 1; M.Ui.Service("market", 0); M.Ui.MarketPack(); });
        await Shot("term-market-news", (w, p, s) => { Desk(w, s, p); var far = w.SystemFor("s1"); int i = 0; foreach (var st in far.Econ.Stations) { var b = new Bulletin { At = w.Now - 3600 * (3 + 7 * i), Via = i % 2 == 0 ? far.Econ.Traders[i].Name : "a pilot" }; foreach (var g in st.Target.Keys) b.P[g] = new[] { st.Ask(g), st.Bid(g), (int)st.Stock[g] }; w.Prices[st.Id] = b; i++; } }, 20, 7, () => M.Ui.MarketNews(false));
        static void Hurt(World w, Ship s)
        {   // the mockup's damage: a breach in the cabin, the coolant pump, the cargo lights' cable
            var rooms = s.Def.Rooms; int Room(string n) => Math.Max(0, rooms.FindIndex(r => r.Name.Contains(n, StringComparison.OrdinalIgnoreCase))); D3 Mid(int i) => (rooms[i].Box.Min + rooms[i].Box.Max) * 0.5;
            int c = Room("cabin"), e = Room("engine"), h = Room("cargo"); s.AddFault("breach", "", c, Mid(c), 1, "test", w.Now); s.AddFault("device", "coolant pump", e, Mid(e), 1, "test", w.Now); s.AddFault("cable", "cargo lights", h, Mid(h) + new D3(0.8, 0, 1), 1, "test", w.Now);
            s.Hull = 74; s.Fuel = s.FuelMax * 0.38; s.Air = s.AirMax * 0.92; s.Water = s.WaterMax * 0.7;
        }
        await Shot("term-yard", (w, p, s) => { Desk(w, s, p); Hurt(w, s); }, 20, 7, () => M.Ui.Service("shipyard", 0));
        await Shot("term-yard-noship", (w, p, s) => { Desk(w, s, p); s.Owner = ""; }, 20, 7, () => M.Ui.Service("shipyard", 0));
        static void Parts(World w, Player p, Ship s)
        {   // a refinery in A, B empty, a pulse laser on the nose; a medical fabricator kept here and a medical bay kept elsewhere
            s.Slots[0].Module = "refinery"; s.Slots[1].Module = ""; s.Guns[0] = "pulselaser"; p.Parts.Add(new StoredPart { Id = p.NextPart++, Kind = "module", Item = "medfab", Station = "home/st0", Paid = 4800 }); p.Parts.Add(new StoredPart { Id = p.NextPart++, Kind = "module", Item = "medbay", Station = "home/st2", Paid = 9500 });
        }
        await Shot("term-yardfit", (w, p, s) => { Desk(w, s, p); Parts(w, p, s); }, 20, 7, () => { M.Ui._slot = "module1"; M.Ui._fitPick = ""; M.Ui.YardFit(); });
        await Shot("term-yardfit-gun", (w, p, s) => { Desk(w, s, p); Parts(w, p, s); }, 20, 7, () => { M.Ui._slot = "gun1"; M.Ui._fitPick = "b:autocannon"; M.Ui.YardFit(); });
        await Shot("term-yardhulls", (w, p, s) => { Desk(w, s, p); p.Loan.Debt = 0; p.Record.Paid = p.Record.Clean = 1; }, 20, 7, () => { M.Ui._hull = "merlin"; M.Ui.YardHulls(); });
        await Shot("term-yardhulls-owed", (w, p, s) => { Desk(w, s, p); }, 20, 7, () => { M.Ui._hull = "pelican"; M.Ui.YardHulls(); });
        await Shot("term-berths", (w, p, s) =>
        {   // the ship in use in a bay, one in storage below, one at another station, one on her way here
            Desk(w, s, p); p.Loan.Debt = 0; s.Name = "Long Haul"; Ship Add(string id, string n, string m) { var x = Ship.New(id, n, m); x.Owner = p.Id; w.Ships.Add(x); return x; }
            var a = Add("ship-w", "Little Wren", "kestrel"); a.Dock = DockState.Stored; a.DockedAt = "home/st0"; a.Pos = w.SiteNow["home/st0"].pos;
            var g = Add("ship-g", "Grey Gull", "merlin"); g.Dock = DockState.Docked; g.DockedAt = "home/st2"; g.Bay = 1; g.Pos = w.SiteNow["home/st2"].pos + w.BayOf(g).Ship; g.Rot = w.BayOf(g).Rot; foreach (var k in g.Breakers) k.Closed = true;
            var f = Add("ship-f", "Sparrow", "kestrel"); f.Dock = DockState.Docked; f.DockedAt = "home/st1"; f.Bay = 1; f.Pos = w.SiteNow["home/st1"].pos + w.BayOf(f).Ship; f.Rot = w.BayOf(f).Rot; f.Ferry = new() { From = "home/st1", To = "home/st0", Sys = "home", At = "home", Started = w.Now, Eta = w.Now + 38 * 60 + 20 };
        }, 20, 7, () => M.Ui.Service("berths", 0));
    }
}
