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
        static Player Join(World w, string n) { var q = w.Join(n); w.Connect(q, true); return q; }
        static void Act(World w, Player q, CSyn c) { w.Submit(q.Id, c); w.Tick(); }
        static void Asked(World w, Player p)
        {   // two syndicates asking the player in
            foreach (var (owner, name, n) in new[] { ("Cass Dorrin", "Red Lantern", 11), ("Sel Okoro", "Tidewater Survey", 3) }) { var o = Join(w, owner); Act(w, o, new("found", "", name)); var y = w.SynOf(o.Id)!; y.Founded = w.Now - 86400 * n; Act(w, o, new("invite", p.Id)); }
            var red = w.Syndicates.First(y => y.Name == "Red Lantern"); red.Emblem = Emblems.Parse("disc,0,0,0,100,0,0;disc,4,0,0,90,0,0;ring,7,0,0,90,0,0;star,7,0,-4,70,0,0")!; red.Emblem.Layers[1].Colour = 3;
            w.Syndicates.First(y => y.Name == "Tidewater Survey").Emblem = Emblems.Parse("hexagon,3,0,0,100,0,0;hexrim,10,0,0,100,0,0;target,10,0,0,40,0,0;plus,10,0,0,64,0,0")!;
        }
        static void SynKit(World w, Player p, Ship s)
        {   // the mockup's Iron Wake: four members (one away two days), a Treasurer heir, waypoints, a base of its own and one offered, a treasury with payouts waiting
            Docked(w, s, p); Stand(p, 42.2, -10.3); p.Credits = 12480; Crew(w, p, s); var y = w.SynOf(p.Id)!; y.Founded = w.Now - 12 * 86400;
            var b = w.Players.First(q => q.Name == "Vesna Orr"); var c = w.Players.First(q => q.Name == "Tomas Reyk"); var d = w.Players.First(q => q.Name == "Ilse Marr");
            y.Emblem = Emblems.Parse("shield,3,0,0,100,0,0;shieldrim,5,0,0,100,0,0;chevrons,5,0,12,46,0,0;star,0,0,-54,22,0,0")!;
            Act(w, p, new("role", d.Id, "treasurer", 1)); Act(w, p, new("heir", b.Id)); Act(w, p, new("level", "", "marks", 1)); y.Pings.Clear();
            Act(w, b, new("waypoint", "home/st1", "Seam base")); Act(w, p, new("waypoint", "home/st2", "Ice field, good ore")); Act(w, c, new("ping", "home/st0"));
            Module Mod(string k, string owner, string frame, D3 at, string name = "") { var m = new Module { Id = w.NextModule++, Kind = k, Owner = owner, OwnerName = w.OwnerNameOf(owner), Frame = frame, Pos = at, At = w.Now, Name = name, Charge = 40 }; w.Modules.Add(m); return m; }
            var core = Mod("core", y.Id, "@3_1_1_0", D3.Zero, "Seam base"); core.From = b.Id; foreach (var (k, x) in new[] { ("battery", 4.0), ("refinery", 8.0), ("refinery", 12.0), ("silo", -4.0) }) Mod(k, y.Id, "@3_1_1_0", new(x, 0, 0));
            var hers = Mod("core", d.Id, "@4_1_1_0", D3.Zero, "Ilse's outpost"); y.Offers.Add(new() { Core = hers.Id, By = d.Id, Until = w.Now + 20 * 3600 });
            w.Connect(d, false); d.Left = w.Now - 2 * 86400 - 600;
            y.Treasury = 184300; y.Ledger.Clear(); double t0 = Math.Floor(w.Now / 86400) * 86400;
            void L(double at, string kind, Player? by, Player? to, long n, long bal, string note) => y.Ledger.Add(new() { Id = y.NextEntry++, At = at, Kind = kind, By = by?.Id ?? "", ByName = by?.Name ?? "", To = to?.Id ?? "", ToName = to?.Name ?? "", Amount = n, Balance = bal, Note = note });
            L(t0 - 3600 * 5, "deposit", p, null, 3600, 161020, "survey sold"); L(t0 - 3600 * 3, "supplies", null, null, -1140, 159880, "the freight hand's supplies for Seam base"); L(t0 + 4 * 3600 + 720, "deposit", d, null, 20000, 179880, "");
            L(t0 + 5 * 3600 + 3480, "pay", b, c, -4000, 175880, "fuel run"); L(t0 + 6 * 3600 + 1860, "sales", null, null, 8420, 184300, "the freight hand sold ore at Seam base");
            y.Payouts.Add(new() { Id = y.NextEntry++, By = b.Id, To = c.Id, Amount = 14000, Why = "refinery parts", At = w.Now, Until = w.Now + 19 * 3600 + 60 });
            y.Payouts.Add(new() { Id = y.NextEntry++, By = d.Id, To = d.Id, Amount = 2500, Why = "fuel", At = w.Now, Until = w.Now + 6 * 3600 + 60 });
            p.SynCrew = true;
        }
        static void FleetKit(World w, Player p, Ship s)
        {   // the crew of the trip with a change waiting, a ship in storage elsewhere, and a convoy of four
            p.Credits = 12480; Crew(w, p, s); var b = w.Players.First(q => q.Name == "Vesna Orr"); var c = w.Players.First(q => q.Name == "Tomas Reyk"); s.Name = "Iron Duck";
            p.Crew.Add(b.Id); b.Frame = s.Id; b.Pos = new(0, 0.05, 3); s.Hands.Clear(); s.Hands.Add(c.Id); s.Hands.Add(b.Id); s.Split = new() { [p.Id] = 2 }; s.Shares = new() { [p.Id] = 4, [c.Id] = 3, [b.Id] = 3 }; s.Away = true;
            var kade = Join(w, "Kade Somner"); Act(w, kade, new("found", "", "Blue Lantern")); var ana = Join(w, "Ana Vey");
            foreach (var q in new[] { b, kade, ana }) { var qs = w.Mine(q)!; qs.Pos = s.Pos + new D3(-400, 0, 300); qs.Vel = s.Vel; qs.RefVel = s.RefVel; Act(w, p, new("cinvite", q.Id)); Act(w, q, new("cjoin", w.Convoys[0].Id)); }
            w.Mine(c)!.Name = "Halfway"; w.Mine(b)!.Name = "Ox"; foreach (var (q, f) in new[] { (p, 1.0), (c, 0.64), (b, 0.3) }) { var qs = w.Mine(q)!; qs.Jumping = 1; qs.JumpT = f * JumpDrive.Charge; } var spare = Ship.New("ship-spare", "Mote", "merlin"); spare.Owner = p.Id; spare.Dock = DockState.Stored; spare.DockedAt = "home/st2"; spare.Pos = w.SiteNow["home/st2"].pos; w.Ships.Add(spare);
        }
        await Shot("hub-pack", (w, p, s) => Kit(w, p, s), 20, 7, () => { M.Ui.Pack(); Hand("torch"); });
        await Shot("hub-pack-whole", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Bag.Remove("textile"); }, 20, 7, () => M.Ui.Pack());
        await Shot("hub-contracts", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Credits = 12480; foreach (var c in w.Econ.St("home/st0").Board.Where(c => c.Kind == "haul" && !c.Abroad).Take(2).ToList()) w.Submit("p1", new CTrade("accept", c.Id)); }, 20, 7, () => { var b = M.W!.Econ.St("home/st0").Board; foreach (var k in new[] { "salvage", "supply" }) if (b.FirstOrDefault(c => c.Kind == k) is { } c) M.W.Submit("p1", new CTrade("accept", c.Id)); M.Advance(0.05); M.Ui.Contracts(); });
        await Shot("hub-contracts-wreck", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { var b = M.W!.Econ.St("home/st0").Board; if (b.FirstOrDefault(c => c.Kind == "salvage") is { } c) M.W.Submit("p1", new CTrade("accept", c.Id)); M.Advance(0.05); M.Ui.Contracts(); });   /* a wreck to find: which world it orbits, in which system, and where the job was posted */
        await Shot("hub-contracts-loan", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => M.Ui.Contracts());
        await Shot("hub-syn-none", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Credits = 12480; Asked(w, p); }, 20, 7, () => { M.Ui.FoundName = "Iron Wake"; M.Ui.SynGo("overview"); });
        await Shot("hub-syn-overview", (w, p, s) => SynKit(w, p, s), 20, 7, () => { M.Ui.SynGo("overview"); GetTree().CreateTimer(0.25).Timeout += () => M.Ui.SynMenuFor(M.W!.Players.First(q => q.Name == "Tomas Reyk").Id); });
        await Shot("hub-syn-overview-member", (w, p, s) => { SynKit(w, p, s); var y = w.SynOf(p.Id)!; y.Owner = w.Players.First(q => q.Name == "Vesna Orr").Id; }, 20, 7, () => M.Ui.SynGo("overview"));
        await Shot("hub-syn-treasury", (w, p, s) => SynKit(w, p, s), 20, 7, () => M.Ui.SynGo("treasury"));
        await Shot("hub-syn-settings", (w, p, s) => SynKit(w, p, s), 20, 7, () => M.Ui.SynGo("settings"));
        await Shot("hub-syn-emblem", (w, p, s) => SynKit(w, p, s), 20, 7, () => M.Ui.SynEdit(M.W!.SynOf(M.P.Id)!.Emblem, "settings"));
        await Shot("hub-fleet", (w, p, s) => FleetKit(w, p, s), 20, 7, () => M.Ui.Fleet());
        await Shot("hub-fleet-alone", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); p.Credits = 12480; }, 20, 7, () => M.Ui.Fleet());
        void Said(int ch, string who, string text, string at, bool mine = false, bool notice = false, string with = "") { var hm = at.Split(':'); double day = Math.Floor(M.W!.Now / 86400) * 86400; M.Ui.Talk.Add(new(ch, with, who, text, day + int.Parse(hm[0]) * 3600 + int.Parse(hm[1]) * 60, mine, notice)); }
        void Talked()
        {   // the mockup's evening on the syndicate's channel, a little on the open one, and two direct messages from Vesna not yet read
            M.Ui.Talk.Clear(); var v = M.W!.Players.First(x => x.Name == "Vesna Orr").Id;
            Said(1, "Ilse Marr", "Sold the whole ferrite load at Helemeth. Treasury should see it tonight.", "03:12"); Said(1, "Vesna Orr", "Seam base is low on power again. Anyone bring cells?", "06:30"); Said(1, "Tomas Reyk", "Six in the hold. Heading over after this run.", "06:31");
            Said(1, "Iron Wake", "Tomas Reyk set a waypoint: Ambush spot, Vosaethane arrival", "06:33", false, true); Said(1, "Vesna Orr", "Saw two pirates parked there last night. Go round through Mirosk.", "06:34");
            Said(1, "", "Convoy to Hyveis leaves when everyone is charged. Bring fuel, nothing sold there.", "06:40", true); Said(1, "Vesna Orr", "On my way, undocking now.", "06:41");
            Said(0, "Tomas Reyk", "Anyone selling coolant near Hyveis?", "05:58"); Said(0, "Ilse Marr", "Concord yard at Helemeth had some this morning.", "06:02"); Said(0, "", "Thanks, heading there.", "06:05", true);
            Said(2, "Vesna Orr", "Got a minute? Want to talk about the treasury.", "06:20", false, false, v); Said(2, "", "Sure, after this run.", "06:22", true, false, v); Said(2, "Vesna Orr", "Two cells short at the seam base.", "06:43", false, false, v); Said(2, "Vesna Orr", "I'll cover them for now.", "06:44", false, false, v);
            M.Ui.Talk.Unread[v] = 2;
        }
        await Shot("hub-comms", (w, p, s) => { Crew(w, p, s); w.Connect(w.Players.First(x => x.Name == "Ilse Marr"), false); }, 20, 7, () => { Talked(); M.Ui.Comms(); });
        await Shot("hub-comms-global", (w, p, s) => { Crew(w, p, s); w.Connect(w.Players.First(x => x.Name == "Ilse Marr"), false); }, 20, 7, () => { Talked(); M.Ui.Comms(); M.Ui.Comms(); typeof(Ui).GetField("_ch", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!.SetValue(M.Ui, Talk.Everyone); M.Ui.Comms(); });
        await Shot("hub-comms-direct", (w, p, s) => { Crew(w, p, s); w.Connect(w.Players.First(x => x.Name == "Ilse Marr"), false); }, 20, 7, () => { Talked(); M.Ui.CommsTo(M.W!.Players.First(x => x.Name == "Vesna Orr").Id); });
        static void Fined(World w, Player p, Ship s)
        {   // the mockup's standings: trusted by the Charter, owing the Authority for a scan, hunted by the Concord
            Docked(w, s, p); Stand(p, 42.2, -10.3); var f = Civ.All.Where(x => x.Lawful).Select(x => x.Name).ToList(); double[] reps = { 28, -22, 6, -61, 52 };
            for (int i = 0; i < f.Count; i++) p.Civic.Rep[f[i]] = reps[i % reps.Length];
            void F(string fac, string why, string at, int n, double ago) => p.Civic.Fines.Add(new Fine { Faction = fac, Why = why, Where = at, Amount = n, At = w.Now - ago, Told = ago > Civ.Grace });
            F(f[1], "contraband found in a scan", "Helemeth Exchange", 1850, 3600 * 5); F(f[1], "firing near a station", "Mirosk Yard", 400, 3600 * 20); F(f[3], "striking a patrol at 9 m/s", "Hyveis Ring", 2600, Civ.Grace + 60);
        }
        await Shot("hub-factions", (w, p, s) => Fined(w, p, s), 20, 7, () => M.Ui.Factions(Civ.All.Where(x => x.Lawful).ElementAt(0).Name));
        await Shot("hub-factions-fines", (w, p, s) => Fined(w, p, s), 20, 7, () => M.Ui.Factions(Civ.All.Where(x => x.Lawful).ElementAt(1).Name));
        await Shot("hub-factions-wanted", (w, p, s) => Fined(w, p, s), 20, 7, () => M.Ui.Factions(Civ.All.Where(x => x.Lawful).ElementAt(3).Name));
        void Book(params string[] tabs) { var c = new CodexState(); c.Tabs.Clear(); foreach (var t in tabs) c.Tabs.Add(new CodexTab { Page = t }); c.On = 0; c.Marks.AddRange(new[] { "jump-drive", "the-anchor", "insurance" }); c.Recent.AddRange(new[] { "jump-drive", "fuel-stops", "kestrel", "markets", "steel-plate" }); M.Ui.CodexReset(c); CodexState.Path = null; }
        await Shot("hub-codex", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book("jump-drive", "home", "kestrel"); M.Ui.CodexNow.Tabs[0].Back.Add("home"); M.Ui.Codex(); });
        await Shot("hub-codex-home", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book("home"); M.Ui.Codex(); });
        await Shot("hub-codex-search", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book("?fuel", "home"); M.Ui.Codex(); });
        await Shot("hub-codex-ship", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book("kestrel"); M.Ui.Codex(); });
        await Shot("hub-codex-good", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book("steel-plate"); M.Ui.Codex(); });
        await Shot("hub-codex-faction", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book(CodexBook.Find(Civ.All.First(x => x.Lawful).Name)!.Id); M.Ui.Codex(); });
        await Shot("hub-codex-area", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 20, 7, () => { Book("area-trade"); M.Ui.Codex(); });
        await Shot("hub-pops", (w, p, s) => { Docked(w, s, p); Stand(p, 42.2, -10.3); }, 30, 7, () =>
        {   // three standing cards, one of them a change of step, and the discovery card for a new system
            var f = Civ.All.Where(x => x.Lawful).Select(x => x.Name).ToList(); M.Hud.PopStanding(f[0], 24, 28, "Work done for the Charter"); M.Hud.PopStanding(f[1], -12, -22, "Contraband found in a scan"); M.Hud.PopStanding(f[2], 4, 9, "A fine paid");
            M.Hud.Found(0, "Vosaethane");
        });
    }
}
