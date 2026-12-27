using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

public partial class Tester
{
    /// <summary>The station terminals, a picture of each page, to lay beside the approved mockups (TermMarket, TermYard, TermYardFit, TermYardHulls, TermBerths, TermCredit, TermFinRecord, TermCover, TermWork, TermBounty, TermPostBounty, TermGuild). `tools/shots.sh OUT term-`.</summary>
    async Task TermShots()
    {
        static void Desk(World w, Ship s, Player p) { Docked(w, s, p); Stand(p, 31.9, -1); p.Credits = 12480; }
        static void Heard(World w, string good, int bid, double ago)
        {   // another station of this system's prices, heard a while ago, paying well for one good
            var st = w.Econ.St("home/st2"); var b = new Bulletin { At = w.Now - ago }; foreach (var g in st.Target.Keys) b.P[g] = new[] { st.Ask(g), st.Bid(g), (int)st.Stock[g] }; b.P[good] = new[] { bid + 20, bid, 40 }; w.Prices["home/st2"] = b;
        }
        static void Cargo(Ship s, Player p) { s.Cargo.Clear(); s.Cargo["electronics"] = 4; s.Cargo["steel"] = 12; s.Cargo["organics"] = 20; p.Bag["medkit"] = 2; p.Bag["water"] = 5; }
        await Shot("term-market", (w, p, s) => { Desk(w, s, p); Cargo(s, p); Heard(w, "electronics", w.Econ.St("home/st0").Ask("electronics") + 39, 2400); }, 20, 7, () => { M.Ui._good = "electronics"; M.Ui._mq = 20; M.Ui.Service("market", 0); });
        await Shot("term-market-alone", (w, p, s) => { Desk(w, s, p); Cargo(s, p); w.Prices.Clear(); }, 20, 7, () => { M.Ui._good = "electronics"; M.Ui._mq = 1; M.Ui.Service("market", 0); });   /* no other station's prices known: the page once failed half drawn */
        await Shot("term-market-newsnone", (w, p, s) => { Desk(w, s, p); w.Prices.Clear(); }, 20, 7, () => M.Ui.MarketNews(false));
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
        // the credit office
        static void Office(World w, Ship s, Player p) { Docked(w, s, p); Up(p, 54.2, -1.1); p.Credits = 12480; s.Name = "Long Haul"; }
        await Shot("term-credit", (w, p, s) => { Office(w, s, p); p.Loan.Debt = 43200; p.Loan.NextDue = w.Now + 17 * 3600 + 40 * 60; foreach (var id in new[] { "power", "hull", "dock", "fuel" }) p.Loan.Shown.Add(id); }, 20, 7, () => M.Ui.Service("finance", 0));
        await Shot("term-credit-financed", (w, p, s) => { Office(w, s, p); p.Loan = new Loan { Lender = p.Loan.Lender, Station = p.Loan.Station, Debt = 21938, Payment = 740, NextDue = w.Now + 9 * 3600, Ship = s.Id, Missed = 1, Arrears = 740 }; p.Record.Paid = p.Record.Clean = 1; p.Record.Missed = 1; }, 20, 7, () => M.Ui.Service("finance", 0));
        await Shot("term-credit-clamped", (w, p, s) => { Office(w, s, p); p.Credits = 900; s.Cargo.Clear(); p.Loan.Debt = 30400; p.Loan.Missed = 3; p.Loan.Arrears = 4800; p.Loan.NextDue = w.Now + 5 * 3600; }, 20, 7, () => M.Ui.Service("finance", 0));
        await Shot("term-finrecord", (w, p, s) => { Office(w, s, p); p.Loan.Debt = 0; p.Loan.Released = w.Now - 86400; p.Record.Paid = p.Record.Clean = 1; }, 20, 7, () => M.Ui.Service("finance", 0));
        await Shot("term-cover", (w, p, s) =>
        {   // the ship in use insured, one in storage not, one at another station insured there
            Office(w, s, p); p.Loan.Debt = 0; Ship Add(string id, string n, string m) { var x = Ship.New(id, n, m); x.Owner = p.Id; w.Ships.Add(x); return x; }
            var a = Add("ship-w", "Little Wren", "kestrel"); a.Dock = DockState.Stored; a.DockedAt = "home/st0"; a.Pos = w.SiteNow["home/st0"].pos;
            var g = Add("ship-g", "Grey Gull", "merlin"); g.Dock = DockState.Docked; g.DockedAt = "home/st2"; g.Bay = 1; g.Pos = w.SiteNow["home/st2"].pos + w.BayOf(g).Ship; g.Rot = w.BayOf(g).Rot;
            Policy Pol(Ship x, string at, double left) => new() { Ship = x.Id, Name = x.Name, Model = x.Model, Station = at, Value = World.Insurable(x), Premium = World.PremiumOf(x), From = w.Now - 3 * 86400, Until = w.Now + left };
            p.Policies.Add(Pol(s, "home/st0", 4 * 86400 + 6 * 3600)); p.Policies.Add(Pol(g, "home/st2", 26 * 3600));
        }, 20, 7, () => M.Ui.Cover());
        await Shot("term-fines", (w, p, s) => { Office(w, s, p); var f = w.FactionAt("home/st0"); p.Civic.Fines.Add(new Fine { Faction = f, Why = "firing on a patrol", Where = w.Site("home/st0")!.Name, Amount = 4200, At = w.Now - 3600 }); p.Civic.Fines.Add(new Fine { Faction = f, Why = "smuggling spirits", Where = w.Site("home/st2")!.Name, Amount = 900, At = w.Now - 600 }); }, 20, 7, () => M.Ui.FinesPage());
        // the contracts terminal
        static void Board_(World w, Ship s, Player p) { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Credits = 12480; w.Rules.Protect = Protection.PvP; }
        await Shot("term-work", (w, p, s) => { Board_(w, s, p); s.Cargo.Clear(); foreach (var c in w.Econ.St("home/st0").Board.Where(c => c.Kind != "haul").Take(2).ToList()) w.Submit(p.Id, new CTrade("accept", c.Id)); }, 20, 7, () => { M.Ui._work = ""; M.Ui.Service("board", 0); });
        await Shot("term-work-pad", (w, p, s) => { Board_(w, s, p); }, 20, 7, () => { Pad.On = true; M.Ui._work = ""; M.Ui.Service("board", 0); }); Pad.On = false;
        await Shot("term-work-handin", (w, p, s) => { Board_(w, s, p); s.Cargo.Clear(); p.Jobs.Add(new Contract { Id = "home/cx1", Kind = "supply", Client = w.Site("home/st0")!.Companies.First(), From = "home/st0", To = "home/st0", Good = "steel", Qty = 20, Pay = 1250, Expires = w.Now + 8 * 3600, Title = "Deliver 20 steel" }); s.Cargo["steel"] = 20; }, 20, 7, () => M.Ui.Service("board", 0));
        static void Wanted(World w, Player p)
        {   // a warrant seen at a star nearby, a private bounty, a warrant not seen lately; two kills to collect
            w.Rules.Protect = Protection.PvP; var f = w.FactionAt("home/st0"); var near = w.Stars.Near(w.Stars.Home, 12).Skip(2).First().s.Id;
            foreach (var (n, amt, warrant, star, ago) in new[] { ("Rook Vane", 12000, true, near, 3 * 3600.0), ("Cass Dorrin", 5000, false, "", 0.0), ("Hesk", 2500, true, "", 0.0) })
            { var q = w.Join(n); if (warrant) q.Civic.Fines.Add(new Fine { Faction = f, Why = "firing on a patrol", Where = "home", Amount = 24000, At = w.Now - 2 * 86400 }); w.Bounties.Add(new Bounty { Id = "b" + q.Id, Target = q.Id, Name = q.Name, Faction = f, By = warrant ? "" : "p9", Why = warrant ? "fired on a patrol" : "posted by a private client", Amount = amt, At = w.Now - 5000, Until = warrant ? double.MaxValue : w.Now + 4 * 86400 + 3600 }); w.Ships.RemoveAll(x => x.Owner == q.Id); if (star != "") w.Spots[q.Id + "|" + f] = new Spot { Star = star, At = w.Now - ago }; }
            p.Rewards.Add(new Reward { Faction = f, Amount = 1500, Why = "the pirate Black Tally", At = w.Now - 900 }); p.Rewards.Add(new Reward { Faction = f, Amount = 400, Why = "a scavenger", At = w.Now - 300 });
        }
        await Shot("term-bounty", (w, p, s) => { Board_(w, s, p); Wanted(w, p); }, 20, 7, () => { M.Ui._bounty = ""; M.Ui.BountyBoard(); });
        await Shot("term-postbounty", (w, p, s) =>
        {   // four other players, one offline, one already with a bounty of yours on him
            Board_(w, s, p); w.Rules.Protect = Protection.PvP; var f = w.FactionAt("home/st0");
            foreach (var n in new[] { "Cass Dorrin", "Ilse Marr", "Rook Vane", "Sel Okoro" }) { var q = w.Join(n); q.Online = n != "Ilse Marr"; if (n == "Rook Vane") w.Bounties.Add(new Bounty { Id = "bq", Target = q.Id, Name = q.Name, Faction = f, By = p.Id, Why = "posted by a private client", Amount = 5000, At = w.Now, Until = w.Now + World.BountyFor }); }
        }, 20, 7, () => { M.Ui._postFor = ""; M.Ui._postStep = 2; M.Ui.PostBounty(); });
        await Shot("term-guild", (w, p, s) =>
        {   // four surveys of wild stars, the last charted first by somebody else
            Board_(w, s, p); var wild = w.Stars.Near(w.Stars.Home, 400).Select(x => x.s).Where(x => x.Claim.IsWild && !w.ChartedStar(x.Id)).Take(30).ToList(); int i = 0;
            foreach (var (seen, landed) in new[] { (7, 2), (4, 0), (11, 3), (2, 0) }) { var st = wild[i++]; p.Surveys.Add(new Survey { Star = st.Id, At = w.Now - 86400, Seen = Enumerable.Range(1, seen).ToList(), Landed = Enumerable.Range(1, landed).ToList() }); }
            w.Discovered[wild[3].Id] = new Discovery { By = "Ilse Marr", At = w.Now - 5 * 86400, Seen = new() { 1, 2 } }; foreach (var x in wild.Skip(10).Take(14)) w.Discovered.TryAdd(x.Id, new Discovery { By = p.Name, At = w.Now - 9 * 86400 });
        }, 20, 7, () => { M.Ui._survey = ""; M.Ui._sell.Clear(); M.Ui.GuildDesk(); });
    }
}
