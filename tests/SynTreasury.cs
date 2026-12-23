using System.Text.Json.Nodes; using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>Syndicate owners, Treasurers and the owner's settings; succession; the treasury with its limits, second signatures, ledger and dissolution, never making or losing money, across saves; syndicate bases; the crew share lock and contracts paid by the split they were taken under; hostile commands; the network; old saves; convoys across syndicates.</summary>
static class SynTreasuryTests
{
    static World New(ulong seed = 7) => World.Create(seed, "Ada", false);
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static Player Add(World w, string name) { var p = w.Join(name); w.Connect(p, true); return p; }
    static void Do(World w, Player p, CSyn c) { w.Submit(p.Id, c); Run(w, 0.05); }
    static long Money(World w) => w.Players.Sum(p => (long)p.Credits) + w.Syndicates.Sum(y => y.Treasury);
    static void Dock(World w, Ship s, string st) { s.Dock = DockState.Docked; s.DockedAt = st; s.Bay = w.FreeBays(st).First(); s.Pos = w.SiteNow[st].pos + w.BayOf(s).Ship; s.Rot = w.BayOf(s).Rot; s.Super = Sc.Off; foreach (var q in w.Players.Where(q => q.Frame == s.Id)) { q.Pos = w.BayOf(s).Out(q.Pos); q.Frame = st; } }
    static void Aboard(World w, Player p, Ship s, double z = -3) { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(0, 0.05, z); p.Vel = D3.Zero; if (s.Dock == DockState.Docked) { p.Pos = w.BayOf(s).Out(p.Pos); p.Frame = s.DockedAt; } }
    /// <summary>Ada founds Iron Wake and the others join it.</summary>
    static Syndicate Wake(World w, Player a, params Player[] rest) { Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; foreach (var q in rest) { Do(w, a, new("invite", q.Id)); Do(w, q, new("accept", y.Id)); } return y; }
    /// <summary>A base of the player's beside her landed ship: core, battery, solar array, silo, refinery and pad.</summary>
    static List<Module> Base(World w, Player p, Ship s, double off = 14)
    {
        var f = s.LandedAt; var g0 = w.FramePose(f); var side = (s.Rot * new D3(1, 0, 0)).Norm(); var c = (g0.rot.Inv() * (s.Pos + side * (s.Def.Envelope.Max.X + off) - g0.pos)).With(1, 0); var l = new List<Module>();
        Module M(string k, D3 at) { at += c; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = f, Pos = at.With(1, w.Floor(f, at)), At = w.Now }; w.Modules.Add(m); l.Add(m); return m; }
        var core = M("core", D3.Zero); core.Name = $"{p.Name}'s base"; M("battery", new(4, 0, 0)).Charge = 40; M("solar", new(-4, 0, 0)); M("silo", new(0, 0, 5)).Ore["ferrite"] = 40; M("refinery", new(5, 0, 5)); M("pad", new(0, 0, -10)); return l;
    }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("syndicate roles: the owner holds every permission; Treasurers pay; each setting reaches the owner only, the owner and Treasurers, or every member; every verb is refused without its permission", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var e = Add(w, "Eve"); var y = Wake(w, a, b, c); Do(w, a, new("role", b.Id, "treasurer", 1));
            Is(World.PermsOf(y, a.Id) == Perm.All && World.Can(y, b.Id, Perm.Pay | Perm.Rules) && !World.Can(y, c.Id, Perm.Pay) && World.PermsOf(y, e.Id) == 0, "owner, Treasurer, member and outsider");
            Is(World.Can(y, c.Id, Perm.Invite) && World.Can(y, c.Id, Perm.Stock) && !World.Can(y, c.Id, Perm.Remove | Perm.Bases | Perm.BaseOut | Perm.Marks), "defaults: invites and stock for every member, the rest the owner's");
            foreach (var (key, flag, _, _) in World.Settings)
                foreach (var (lv, tr, mem) in new[] { (Level.Owner, false, false), (Level.Treasurers, true, false), (Level.Members, true, true) })
                { Do(w, a, new("level", "", key, lv)); Is(World.Can(y, b.Id, flag) == tr && World.Can(y, c.Id, flag) == mem && World.Can(y, a.Id, flag) && !World.Can(y, e.Id, flag), $"{key} at {Level.Name(lv)}: treasurer {World.Can(y, b.Id, flag)}, member {World.Can(y, c.Id, flag)}"); }
            foreach (var (key, _, start, _) in World.Settings) Do(w, a, new("level", "", key, start));
            Do(w, a, new("role", c.Id, "treasurer", 1)); Is(y.Members.Count(m => m.Roles.Contains("treasurer")) == 2, "two Treasurers at once"); Do(w, a, new("role", c.Id, "treasurer", 0));
            Do(w, a, new("role", a.Id, "treasurer", 1)); Do(w, a, new("role", b.Id, "nonsense", 1)); Is(y.Members.First(m => m.Id == a.Id).Roles.Count == 0 && y.Members.First(m => m.Id == b.Id).Roles.SequenceEqual(new[] { "treasurer" }), "a role given to the owner, or one that does not exist");
            var was = System.Text.Json.JsonSerializer.Serialize(y, World.Json);
            foreach (var q in new[] { b, c, e }) { Do(w, q, new("level", "", "remove", Level.Members)); Do(w, q, new("role", c.Id, "treasurer", 1)); Do(w, q, new("heir", c.Id)); Do(w, q, new("owner", q.Id)); Do(w, q, new("dissolve", "", "yes")); Do(w, q, new("limit", "", "", 5)); Do(w, q, new("cosign", "", "", 5)); Do(w, q, new("remove", b == q ? c.Id : b.Id)); Do(w, q, new("waypoint", "home/st2")); Do(w, q, new("baseout", c.Id, "", 1)); }
            Is(System.Text.Json.JsonSerializer.Serialize(y, World.Json) == was && w.Syndicates.Contains(y), "a verb went through without its permission");
            Do(w, c, new("ping", "home/st2")); var g = y.Pings.Single(); Do(w, b, new("unmark", "", "", g.Id)); Is(y.Pings.Count == 1, "a Treasurer took a member's mark off without leave"); Do(w, a, new("level", "", "marks", Level.Treasurers)); Do(w, b, new("unmark", "", "", g.Id)); Is(y.Pings.Count == 0, "the Treasurer could not once the owner let them");
            Do(w, b, new("waypoint", "home/st2", "Main base")); Is(y.Pings.Single().Keep && y.Pings[0].Name == "Main base", "no named waypoint");
            w.SetClock(w.Now + 400 * 86400.0); Run(w, 1.1); Is(y.Pings.Count == 1, "a waypoint ran out");
        });
        T("syndicate succession: the heir, else the longest-standing Treasurer, else the longest-standing member takes the owner's place when the owner leaves or is gone two weeks", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var d = Add(w, "Di"); var y = Wake(w, a, b, c, d); Do(w, a, new("role", c.Id, "treasurer", 1));
            Do(w, a, new("leave")); Is(y.Owner == c.Id && y.Members.First(m => m.Id == c.Id).Roles.Count == 0, "the Treasurer did not take over: " + y.Owner);
            Do(w, c, new("heir", d.Id)); Do(w, c, new("leave")); Is(y.Owner == d.Id && y.Heir == "", "the heir did not take over: " + y.Owner);
            Do(w, d, new("invite", a.Id)); Do(w, a, new("accept", y.Id)); w.Connect(d, false); d.Left = w.Now - World.OwnerAway + 3600; Run(w, 1.1); Is(y.Owner == d.Id, "taken over before two weeks");
            d.Left = w.Now - World.OwnerAway - 1; Run(w, 1.1); Is(y.Owner == b.Id && y.Members.Any(m => m.Id == d.Id), "the longest-standing member did not take over from the absent owner, or the old owner was put out: " + y.Owner);
            w.Connect(d, true); Run(w, 1.1); Is(y.Owner == b.Id, "the owner's place went back by itself");
        });
        T("syndicate treasury: deposits, payouts within limits, second signatures for large payouts, payouts to oneself and past the day's limit or the reserve, refusals, expiry; every line on the ledger", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var d = Add(w, "Di"); var e = Add(w, "Eve"); var y = Wake(w, a, b, c, d); a.Credits = 100000; b.Credits = 5000;
            Do(w, a, new("role", b.Id, "treasurer", 1)); Do(w, a, new("role", c.Id, "treasurer", 1)); long m0 = Money(w);
            Do(w, a, new("deposit", "", "start-up", 60000)); Do(w, b, new("deposit", "", "", 1000)); Do(w, d, new("deposit", "", "", 99999)); Do(w, d, new("deposit", "", "", -5));
            Is(y.Treasury == 61000 && a.Credits == 40000 && b.Credits == 4000 && y.Given[a.Id] == 60000 && y.Given[b.Id] == 1000 && !y.Given.ContainsKey(d.Id), $"deposits: treasury {y.Treasury}"); Is(Money(w) == m0, "money made or lost by deposits");
            int d0 = d.Credits; Do(w, b, new("payout", d.Id, "fuel run", 500)); Is(d.Credits == d0 + 500 && y.Treasury == 60500 && y.Ledger[^1] is { Kind: "pay", Amount: -500, Balance: 60500 }, "a small payout");
            Do(w, b, new("payout", d.Id, "", 15000)); var big = y.Payouts.SingleOrDefault(); Is(big is { Needs: "" } && d.Credits == d0 + 500 && y.Ledger[^1].Kind == "request", "a large payout went through on one signature");
            Do(w, b, new("approve", "", "", big!.Id)); Do(w, d, new("approve", "", "", big.Id)); Is(y.Payouts.Count == 1, "signed by the one who asked, or by somebody without the role");
            Do(w, c, new("approve", "", "", big.Id)); Is(y.Payouts.Count == 0 && d.Credits == d0 + 15500 && y.Ledger[^1].Note.Contains("signed by Cy"), "the second Treasurer's signature did not pay");
            int b0 = b.Credits; Do(w, b, new("payout", b.Id, "", 100)); Is(b.Credits == b0 && y.Payouts.Count == 1, "a Treasurer paid themselves on one signature"); Do(w, c, new("approve", "", "", y.Payouts[0].Id)); Is(b.Credits == b0 + 100, "the payout to oneself was not signed through");
            Do(w, b, new("payout", d.Id, "", 5000)); var over = y.Payouts.Single(); Is(over.Needs == "owner", "past the day's limit should need the owner"); Do(w, c, new("approve", "", "", over.Id)); Is(y.Payouts.Count == 1, "another Treasurer signed past the day's limit");
            Do(w, a, new("approve", "", "", over.Id)); Is(y.Payouts.Count == 0 && d.Credits == d0 + 20500, "the owner's signature did not pay");
            Do(w, c, new("reserve", "", "", (int)y.Treasury - 100)); Do(w, c, new("payout", d.Id, "", 200)); Is(y.Payouts.Single().Needs == "owner", "below the reserve should need the owner"); Do(w, a, new("deny", "", "", y.Payouts[0].Id)); Is(y.Payouts.Count == 0 && y.Ledger[^1].Kind == "denied", "not refused");
            Do(w, c, new("reserve", "", "", 0)); Do(w, a, new("payout", e.Id, "", 10)); Do(w, b, new("payout", e.Id, "", 10)); Do(w, d, new("payout", d.Id, "", 10)); Do(w, b, new("payout", d.Id, "", (int)y.Treasury + 1)); Is(e.Credits == 900 && y.Payouts.Count == 0, "paid an outsider, or a member paid, or past what the treasury holds");
            Do(w, a, new("payout", d.Id, "", 30000)); Is(y.Payouts.Count == 0 && d.Credits == d0 + 50500, "the owner's own payout needed a signature");
            Do(w, a, new("limit", "", "", 1000)); Do(w, a, new("cosign", "", "", 400)); Is(y.DayLimit == 1000 && y.CoSign == 400, "limits not set"); Do(w, c, new("payout", d.Id, "", 500)); Is(y.Payouts.Single().Needs == "", "over the second-signature line");
            w.SetClock(w.Now + World.PayoutWait + 1); Run(w, 1.1); Is(y.Payouts.Count == 0, "a waiting payout did not run out");
            Is(Money(w) == m0, $"money made or lost: {Money(w) - m0}"); Is(y.Ledger.Zip(y.Ledger.Skip(1)).All(p => p.Second.Balance == p.First.Balance + (p.Second.Kind is "pay" or "deposit" ? p.Second.Amount : 0)), "the ledger's balances do not follow its lines");
            Is(new[] { "deposit", "pay", "request", "denied", "rule" }.All(k => y.Ledger.Any(l => l.Kind == k)) && y.Ledger[^1].Balance == y.Treasury, "the ledger is missing kinds of line");
        });
        T("syndicate treasury: no money made or lost by any mix of deposits, payouts, signatures and refusals, nor across a save and a load, and nothing paid twice", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var d = Add(w, "Di"); var y = Wake(w, a, b, c, d); Do(w, a, new("role", b.Id, "treasurer", 1)); Do(w, a, new("role", c.Id, "treasurer", 1));
            foreach (var q in w.Players) q.Credits = 50000; long m0 = Money(w); var g = new Rng(11); var ps = new[] { a, b, c, d }; string[] verbs = { "deposit", "payout", "approve", "deny", "limit", "cosign", "reserve" };
            for (int i = 0; i < 3000; i++) { var q = ps[(int)g.Int(0, 3)]; var v = verbs[(int)g.Int(0, verbs.Length - 1)]; int n = (int)(v is "approve" or "deny" ? (y.Payouts.Count > 0 && g.Unit() < 0.8 ? y.Payouts[(int)g.Int(0, y.Payouts.Count - 1)].Id : g.Int(-2, 300)) : g.Int(-100, 30000)); w.Submit(q.Id, new CSyn(v, ps[(int)g.Int(0, 3)].Id, "", n)); if (i % 5 == 0) { w.Tick(); w.Events.Clear(); } }
            Run(w, 0.1); Is(Money(w) == m0 && y.Treasury >= 0 && w.Players.All(q => q.Credits >= 0), $"money made or lost: {Money(w) - m0}, treasury {y.Treasury}");
            Do(w, a, new("limit", "", "", 1_000_000)); Do(w, a, new("cosign", "", "", 0)); Do(w, a, new("reserve", "", "", 0)); y.Payouts.Clear(); a.Credits += 5000; m0 += 5000; Do(w, a, new("deposit", "", "", 5000)); Do(w, b, new("payout", d.Id, "", 2000)); var wait = y.Payouts.Single();
            var saved = w.Save(); long ms = Money(w); var v2 = World.Load(saved); var y2 = v2.SynOf(a.Id)!; Is(Money(v2) == ms && y2.Treasury == y.Treasury && y2.Payouts.Single().Id == wait.Id && y2.Ledger.Count == y.Ledger.Count && y2.Given.Count == y.Given.Count, "the treasury not kept in the save");
            var c2 = v2.Who(c.Id)!; v2.Connect(c2, true); int dd = v2.Who(d.Id)!.Credits; v2.Submit(c2.Id, new CSyn("approve", "", "", wait.Id)); Run(v2, 0.05); v2.Submit(c2.Id, new CSyn("approve", "", "", wait.Id)); Run(v2, 0.05);
            Is(v2.Who(d.Id)!.Credits == dd + 2000 && Money(v2) == ms, "the loaded payout paid twice or not at all");
            var v3 = World.Load(saved); Is(Money(v3) == ms && v3.SynOf(a.Id)!.Payouts.Count == 1, "loading the same save again is not as it was saved"); Is(Money(w) == m0, "money made or lost before the save");
        });
        T("syndicate dissolution: the owner dissolves it; the treasury is split by what each put in less what each was paid (4,000 by 3,001, 1,000 and -1: 3,001, 999 and none), rounding to the owner; with nobody owed it splits evenly; bases go back to who brought them", () =>
        {
            var w = World.Create(7, "Ada", false, true); var a = w.Players[0]; w.Submit(a.Id, new CCheat("test landed")); w.Tick(); var s = w.Mine(a)!; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var y = Wake(w, a, b, c);
            var mine = Base(w, a, s); Do(w, a, new("hand", "", "", mine[0].Id)); Is(mine.All(m => m.Owner == y.Id), "not handed over"); a.Credits = 10000; b.Credits = 10000; long m0 = Money(w);
            Do(w, a, new("deposit", "", "", 3001)); Do(w, b, new("deposit", "", "", 1000)); Do(w, a, new("payout", c.Id, "", 1)); Do(w, b, new("dissolve", "", "yes")); Is(w.Syndicates.Contains(y), "a member dissolved it"); int a0 = a.Credits, b0 = b.Credits, c0 = c.Credits;
            Do(w, a, new("dissolve", "", "no")); Is(w.Syndicates.Contains(y), "dissolved without yes"); Do(w, a, new("dissolve", "", "yes"));
            Is(!w.Syndicates.Contains(y) && w.SynOf(b.Id) == null, "not dissolved"); Is(b.Credits - b0 == 999 && c.Credits == c0 && a.Credits - a0 == 3001 && Money(w) == m0, $"split {a.Credits - a0}, {b.Credits - b0}, {c.Credits - c0}"); Is(mine.All(m => m.Owner == a.Id && m.OwnerName == "Ada"), "the base did not go back to Ada");
            var z = Wake(w, a, b, c); Do(w, a, new("payout", c.Id, "", 0)); z.Treasury = 0; a.Credits += 0; m0 = Money(w); Do(w, a, new("deposit", "", "", 3)); Do(w, a, new("payout", a.Id, "", 3)); Do(w, b, new("deposit", "", "", 0));
            Do(w, a, new("deposit", "", "", 10)); Do(w, a, new("payout", a.Id, "", 10)); b.Credits -= 0; z.Given.Clear(); Do(w, c, new("deposit", "", "", 0)); a.Credits -= 7; z.Treasury += 7; m0 = Money(w);
            int a1 = a.Credits, b1 = b.Credits, c1 = c.Credits; Do(w, a, new("dissolve", "", "yes")); Is(b.Credits - b1 == 2 && c.Credits - c1 == 2 && a.Credits - a1 == 3 && Money(w) == m0, $"an even split with the remainder to the owner: {a.Credits - a1}, {b.Credits - b1}, {c.Credits - c1}");
        });
        T("syndicate bases: a member's base handed over; a builder leaving leaves it; members use, the owner's settings pack up and take stock; trespass and leave lists; the freight hand pays the treasury and its supplies come out of it; given back out", () =>
        {
            var w = World.Create(7, "Ada", false, true); var a = w.Players[0]; w.Submit(a.Id, new CCheat("test landed")); w.Tick(); var s = w.Mine(a)!; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var e = Add(w, "Eve"); var y = Wake(w, a, b, c);
            var mine = Base(w, a, s); var core = mine[0]; Do(w, a, new("hand", "", "", core.Id)); Is(mine.All(m => m.Owner == y.Id && m.OwnerName == "Iron Wake") && core.From == a.Id && y.Ledger[^1].Kind == "base", "the owner's base not handed over at once");
            var bobs = Base(w, b, s, 60); Do(w, e, new("hand", "", "", bobs[0].Id)); Do(w, b, new("hand", "", "", bobs[0].Id)); Is(bobs[0].Owner == b.Id && y.Offers.Single().Core == bobs[0].Id, "a member's base not offered, or handed over without the owner");
            Do(w, c, new("takebase", "", "", bobs[0].Id)); Is(bobs[0].Owner == b.Id, "taken in by a member who may not manage bases"); Is(w.ViewFor(c).Bases.Count == 2 && w.ViewFor(c).Bases.Single(x => x.Offered).FromName == "Bob", "the offer not shown");
            Do(w, a, new("takebase", "", "", bobs[0].Id)); Is(bobs.All(m => m.Owner == y.Id) && bobs[0].From == b.Id && y.Offers.Count == 0, "not taken in");
            Do(w, b, new("leave")); Is(bobs.All(m => m.Owner == y.Id), "the builder took the base with them on leaving"); Do(w, a, new("invite", b.Id)); Do(w, b, new("accept", y.Id));
            Is(w.May(c, y.Id) && w.Builds(c, y.Id) && w.MayTake(c, y.Id) && !w.MayPack(c, y.Id) && !w.Keeps(c, y.Id) && w.MayPack(a, y.Id) && w.Keeps(a, y.Id), "a member's leave at a syndicate base");
            Is(!w.May(e, y.Id) && !w.Builds(e, y.Id) && !w.MayTake(e, y.Id), "an outsider may"); Do(w, a, new("level", "", "stock", Level.Owner)); Is(!w.MayTake(c, y.Id) && w.May(c, y.Id), "stock still taken against the owner's setting"); Do(w, a, new("level", "", "bases", Level.Members)); Is(w.MayPack(c, y.Id), "the setting did not let members pack up");
            void Stand(Player q) { q.Frame = core.Frame; q.Walking = true; q.Up = D3.Up; q.Pos = (core.Pos + new D3(2.5, 0, -2.5)).With(1, w.Floor(core.Frame, core.Pos + new D3(2.5, 0, -2.5))); }
            Stand(e); Stand(c); Is(w.Intruding(e) is { owner: var ow } && ow == y.Id && w.Intruding(c) == null, "trespass at a syndicate base"); Do(w, a, new("leave")); Do(w, c, new("leave"));
            Is(w.Syndicates.Contains(y) && y.Owner == b.Id && mine.All(m => m.Owner == y.Id), "the base went with its builder or the owner"); Do(w, b, new("invite", a.Id)); Do(w, a, new("accept", y.Id));
            w.Submit(b.Id, new CItem("leave", $"{core.Id}:{e.Id}")); Run(w, 0.05); w.Submit(e.Id, new CItem("leave", $"{core.Id}:{e.Id}")); Run(w, 0.05);
            foreach (var m in mine.Concat(bobs)) m.Wear = 0; var pad = mine.First(m => m.Kind == "pad"); var rf = mine.First(m => m.Kind == "refinery"); rf.Bin["steel"] = 10; mine.First(m => m.Kind == "silo").Ore.Clear();
            var re = new Module { Id = w.NextModule++, Kind = "reactor", Owner = y.Id, OwnerName = y.Name, Frame = core.Frame, Pos = core.Pos + new D3(-4, 0, 5), Fuel = 86400, At = w.Now }; w.Modules.Add(re); Is(w.BaseOf(core).Contains(re), "the reactor is not in the base");
            a.Credits = 20000; Do(w, a, new("deposit", "", "", 20000)); long t0 = y.Treasury; int ac = a.Credits, bc = b.Credits; pad.Part = World.FreightHours - 0.01; var offer = w.FreightOffer("steel", 10); var rod = w.FreightPrice("fuelrod", 1); w.Now += 60; w.RunBase(core);
            int got = offer?.pay ?? (int)(46 * World.FreightSells * 10); Is(rf.Bin.Count == 0 && re.Fuel > World.RodLife && y.Treasury == t0 + got - rod.cost && a.Credits == ac && b.Credits == bc, $"the freight hand: treasury {y.Treasury - t0} (want {got - rod.cost}), credits moved {a.Credits - ac} {b.Credits - bc}");
            Is(y.Ledger.Any(l => l.Kind == "sales" && l.Amount == got) && y.Ledger.Any(l => l.Kind == "supplies" && l.Amount == -rod.cost), "the base's sales and supplies are not on the ledger");
            Do(w, b, new("supplies", "", "", 0)); re.Fuel = 86400; pad.Part = World.FreightHours - 0.01; t0 = y.Treasury; w.Now += 60; w.RunBase(core); Is(y.Treasury == t0 && re.Fuel < World.RodLife, "supplies paid against the treasury's rules");
            Do(w, a, new("baseout", a.Id, "", core.Id)); Is(core.Owner == y.Id, $"given out by a member the owner did not let: {core.Owner}, a in {w.SynOf(a.Id)?.Id}"); Do(w, b, new("baseout", a.Id, "", core.Id)); Is(core.Owner == a.Id && core.From == "" && mine.All(m => m.Owner == a.Id) && re.Owner == a.Id, "not given back out");
            Do(w, a, new("basefor", "", "", 1)); Is(a.SynFound, "founding for the syndicate not set"); Do(w, b, new("level", "", "bases", Level.Owner));
        });
        T("syndicate bases keep running while their system sleeps as long as any member is in the world, and stand still when none is", () =>
        {
            var w = World.Create(7, "Ada", false, true); var a = w.Players[0]; var s = w.Mine(a)!; foreach (var f in s.Faults.ToList()) s.Repair(f); s.SysId = "s1"; s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; w.Moved(s); Run(w, 0.1);
            w.Submit(a.Id, new CCheat("test landed")); w.Tick(); Is(World.GroundSys(s.LandedAt) == "s1", "not down in the neighbour's system"); var b = Add(w, "Bob"); var y = Wake(w, a, b); var mine = Base(w, a, s); var core = mine[0]; Do(w, a, new("hand", "", "", core.Id));
            w.ToClinic(a, "home/st0"); a.Frame = "home/st0"; w.Connect(a, false); Run(w, 0.2); Is(!w.Systems["s1"].Awake, "the neighbour's system is not asleep"); var sol = mine.First(m => m.Kind == "solar"); double w0 = sol.Wear;
            for (int h = 0; h < 24; h++) { w.Now += 3600; w.RunBase(core); } Is(sol.Wear > w0 && core.At == w.Now, $"the syndicate base stood still while a member was on: wear {w0} to {sol.Wear}");
            w.Connect(b, false); double w1 = sol.Wear; for (int h = 0; h < 24; h++) { w.Now += 3600; w.RunBase(core); } Is(sol.Wear == w1, "the syndicate base ran with nobody of it in the world");
            w.Connect(a, true); for (int h = 0; h < 2; h++) { w.Now += 3600; w.RunBase(core); } Is(sol.Wear > w1, "it did not run again for the giver back on");
        });
        T("crew shares locked for the trip: a split set mid-trip or in port waits for her next departure, everybody aboard is told; selling or delivering after a change pays the old split; a contract pays by the split it was taken under", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var k = w.Mine(a)!; a.Crew.Add(b.Id); Dock(w, k, "home/st0"); Aboard(w, a, k, -6); Aboard(w, b, k, 9); Run(w, 1); var st = w.Econ.St("home/st0");
            w.Submit(a.Id, new CSyn("pay", b.Id, "", 3)); w.Tick(); Is(w.Events.Any(e => e.Who == b.Id && e.Kind == "msg" && e.Text.Contains("next departure")), "the crew were not told of the change"); Run(w, 0.05); Is(World.Pending(k)?[b.Id] == 3 && !k.Split.ContainsKey(b.Id), "not pending");
            k.Dock = DockState.Free; k.DockedAt = ""; w.Tick(); Is(k.Split.GetValueOrDefault(b.Id) == 3 && World.Pending(k) == null && w.Events.Any(e => e.Who == b.Id && e.Text.Contains("in force")), "not in force on leaving"); Run(w, 0.05);
            Do(w, a, new("pay", b.Id, "", 0)); Is(k.Split[b.Id] == 3 && World.Pending(k)?[b.Id] == 0, "a change mid-trip came into force at once");
            Dock(w, k, "home/st0"); Aboard(w, a, k, -6); Aboard(w, b, k, 9); Run(w, 1); k.Cargo["steel"] = 20; int a0 = a.Credits, b0 = b.Credits; int value = (int)st.SellValue("steel", 10); w.Submit(a.Id, new CTrade("sell", "steel", 10)); Run(w, 0.05);
            Is(b.Credits - b0 == value * 3 / 4 && a.Credits - a0 + b.Credits - b0 == value, $"the exploit: the split changed before the sale paid {a.Credits - a0} and {b.Credits - b0} of {value}");
            st.Board.Add(new Contract { Id = "home/t9", Kind = "dispatch", From = "home/st0", To = "home/st0", Pay = 1000, Expires = w.Now + 3600, Title = "Papers" }); w.Submit(a.Id, new CTrade("accept", "home/t9")); Run(w, 0.05); var job = a.Jobs.Single(j => j.Id == "home/t9");
            Is(job.Signed == k.Id && job.Split[b.Id] == 3 && job.Split.Count == 2, "the split not kept with the contract"); k.Dock = DockState.Free; k.DockedAt = ""; Run(w, 0.1); Is(k.Split[b.Id] == 0, "the new split not in force");
            a.Crew.Add(c.Id); Dock(w, k, "home/st0"); Aboard(w, a, k, -6); Aboard(w, b, k, 9); Aboard(w, c, k, 9.5); Run(w, 1); a0 = a.Credits; b0 = b.Credits; int c0 = c.Credits; w.Submit(a.Id, new CTrade("deliver", "home/t9")); Run(w, 0.05);
            Is(a.Credits - a0 == 250 && b.Credits - b0 == 750 && c.Credits == c0, $"the contract paid {a.Credits - a0}, {b.Credits - b0}, {c.Credits - c0}: not by the split it was taken under");
            w.ToClinic(b, "home/st2"); Run(w, 1); st.Board.Add(new Contract { Id = "home/t8", Kind = "dispatch", From = "home/st0", To = "home/st0", Pay = 1000, Expires = w.Now + 3600, Title = "Papers" }); w.Submit(a.Id, new CTrade("accept", "home/t8")); Run(w, 0.05);
            b0 = b.Credits; a0 = a.Credits; w.Submit(a.Id, new CTrade("deliver", "home/t8")); Run(w, 0.05); Is(b.Credits == b0 && a.Credits - a0 + c.Credits - c0 == 1000, "paid somebody not with her");
        });
        T("syndicates: hostile commands for the new verbs (roles, settings, treasury, bases) from an outsider and a member with no leave never crash, move money or change anything", () =>
        {
            var w = World.Create(7, "Ada", false, true); var a = w.Players[0]; w.Submit(a.Id, new CCheat("test landed")); w.Tick(); var s = w.Mine(a)!; var mal = Add(w, "Mallory"); var mel = Add(w, "Mel"); var b = Add(w, "Bob"); var y = Wake(w, a, mel, b);
            Do(w, a, new("role", b.Id, "treasurer", 1)); var mine = Base(w, a, s); Do(w, a, new("hand", "", "", mine[0].Id)); var bobs = Base(w, b, s, 60); Do(w, b, new("hand", "", "", bobs[0].Id)); a.Credits = 9000; Do(w, a, new("deposit", "", "", 9000)); Do(w, b, new("payout", b.Id, "", 50)); mel.Credits = 0; mal.Credits = 0;
            Do(w, a, new("level", "", "invite", Level.Owner)); Do(w, a, new("level", "", "stock", Level.Owner));
            var faults = new List<string>(); w.Fault = (p, cmd, e) => faults.Add($"{cmd}: {e.GetType().Name} {e.StackTrace?.Split('\n')[0]}"); var g = new Rng(5); long m0 = Money(w); string was = System.Text.Json.JsonSerializer.Serialize(y, World.Json); var owners = string.Join(",", w.Modules.Select(m => m.Owner));
            string[] whats = { "role", "level", "heir", "owner", "founder", "dissolve", "deposit", "payout", "approve", "deny", "limit", "cosign", "reserve", "supplies", "hand", "takebase", "nobase", "baseout", "basefor", "waypoint", "unmark", "rank", "remove", "invite" };
            string[] ids = { "", a.Id, b.Id, mel.Id, mal.Id, y.Id, "treasurer", "invite", "stock", "bases", "yes", "x", new string('y', 2000), "-1" }; int[] ns = { int.MinValue, -1, 0, 1, 2, 3, mine[0].Id, bobs[0].Id, y.Payouts.FirstOrDefault()?.Id ?? 5, 9000, int.MaxValue };
            for (int i = 0; i < 6000; i++) { var q = i % 2 == 0 ? mal : mel; w.Submit(q.Id, new CSyn(whats[g.Int(0, whats.Length - 1)], ids[g.Int(0, ids.Length - 1)], ids[g.Int(0, ids.Length - 1)], ns[g.Int(0, ns.Length - 1)])); if (i % 4 == 0) { w.Tick(); w.Events.Clear(); } }
            Run(w, 0.5); Is(faults.Count == 0, string.Join("\n        ", faults.Take(5))); Is(Money(w) == m0 && a.Credits == 0 && mal.Credits == 0 && mel.Credits == 0, "money moved");
            var now = System.Text.Json.JsonSerializer.Deserialize<Syndicate>(System.Text.Json.JsonSerializer.Serialize(y, World.Json), World.Json)!; var then = System.Text.Json.JsonSerializer.Deserialize<Syndicate>(was, World.Json)!;
            Is(now.Owner == then.Owner && now.Treasury == then.Treasury && now.Ledger.Count == then.Ledger.Count && now.Payouts.Count == then.Payouts.Count && now.Offers.Count == then.Offers.Count && System.Text.Json.JsonSerializer.Serialize(now.Levels) == System.Text.Json.JsonSerializer.Serialize(then.Levels) && now.Members.All(m => m.Roles.SequenceEqual(then.Members.First(x => x.Id == m.Id).Roles)) && w.Syndicates.Contains(y), "Mallory or Mel changed the syndicate");
            Is(string.Join(",", w.Modules.Select(m => m.Owner)) == owners && w.SynOf(mal.Id) == null, "a base changed hands"); _ = World.Load(w.Save());
        });
        T("syndicates over the network: owner, roles, settings, the treasury, its ledger and waiting payouts, and the syndicate's bases reach members only; a ship's split in force and pending reaches her people", () =>
        {
            var n = new Lan(World.Empty(7, false)); var ra = n.Add("Ada"); var rb = n.Add("Bob"); var rc = n.Add("Cy"); n.Run(2); var a = n.W.Who(ra.Me)!; var b = n.W.Who(rb.Me)!; a.Credits = 5000;
            ra.Send(new CSyn("found", "", "Iron Wake")); n.Run(0.5); ra.Send(new CSyn("invite", b.Id)); n.Run(1); rb.Send(new CSyn("accept", rb.W.SynFor(rb.P).Asks[0].Id)); n.Run(1);
            ra.Send(new CSyn("role", b.Id, "treasurer", 1)); ra.Send(new CSyn("level", "", "remove", Level.Treasurers)); ra.Send(new CSyn("deposit", "", "kitty", 3000)); n.Run(0.5); rb.Send(new CSyn("payout", b.Id, "me", 20)); n.Run(1.5);
            var v = rb.W.SynFor(rb.P); Is(v.Syn is { Owner: var o, Treasury: 3000 } && o == a.Id && v.Syn.Levels["remove"] == Level.Treasurers && v.Syn.Payouts.Count == 1 && v.Syn.Ledger.Any(l => l.Kind == "deposit" && l.Note == "kitty" && l.ByName == "Ada"), "the treasury did not reach Bob's game");
            Is(v.Mates.First(m => m.Id == b.Id) is { Rank: Rank.Officer } bm && bm.Roles.SequenceEqual(new[] { "treasurer" }) && (bm.Perms & Perm.Pay) != 0 && (bm.Perms & Perm.Remove) != 0, "Bob's roles and permissions did not reach his game"); Is(rb.W.May(rb.P, n.W.SynOf(a.Id)!.Id), "Bob's game does not know he may use the syndicate's things");
            Is(rc.W.SynFor(rc.P).Syn == null, "Cy was told about the treasury"); var k = n.W.Mine(a)!; k.Split[b.Id] = 2; k.Shares[b.Id] = 5; n.Run(1.5); var kk = ra.W.Ship_(k.Id)!; Is(kk.Split.GetValueOrDefault(b.Id) == 2 && World.Pending(kk)?[b.Id] == 5, "the split in force and pending did not reach the owner's game");
        });
        T("saves from before roles: the founder is the owner, an officer a member, ranks gone; ships' old split in force; bases stay personal", () =>
        {
            var w = World.Create(7, "Ada", false, true); var a = w.Players[0]; w.Submit(a.Id, new CCheat("test landed")); w.Tick(); var s = w.Mine(a)!; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var y = Wake(w, a, b, c); var mine = Base(w, a, s); s.Shares[b.Id] = 4;
            var d = (JsonNode.Parse(w.Save()) as JsonObject)!; d["Version"] = 3; foreach (var sy in d["Syndicates"]!.AsArray()) { var o = sy!.AsObject(); foreach (var k in new[] { "Owner", "Heir", "Levels", "Roles", "Treasury", "Ledger", "Payouts", "Spent", "Given", "Offers", "NextEntry", "DayLimit", "CoSign", "Reserve", "Supplies", "NextPing" }) o.Remove(k); foreach (var m in o["Members"]!.AsArray()) { var mo = m!.AsObject(); mo.Remove("Roles"); mo["Rank"] = (string)mo["Id"]! == a.Id ? 1 : (string)mo["Id"]! == b.Id ? 2 : 0; } }
            foreach (var sh in d["Ships"]!.AsArray()) { sh!.AsObject().Remove("Split"); sh.AsObject().Remove("Away"); } foreach (var m in d["Modules"]!.AsArray()) m!.AsObject().Remove("From");
            var v = World.Load(d.ToJsonString()); var z = v.SynOf(a.Id)!; Is(z.Owner == b.Id && z.Members.All(m => m.Roles.Count == 0) && z.Roles.Single().Id == "treasurer" && z.Levels["invite"] == Level.Members && z.Treasury == 0, $"old ranks: owner {z.Owner}");
            var vs = v.Mine(v.Who(a.Id)!)!; Is(vs.Split.GetValueOrDefault(b.Id) == 4 && World.Pending(vs) == null, "the old split not in force"); Is(v.Modules.Where(m => mine.Any(x => x.Id == m.Id)).All(m => m.Owner == a.Id), "a base changed hands in the upgrade");
            Is(!v.Save().Contains("\"Rank\""), "ranks written back out");
        });
        T("convoys need no syndicate: players of two syndicates and one of none convoy together, follow the leader and jump as one", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); Do(w, a, new("found", "", "Iron Wake")); Do(w, b, new("found", "", "Salt Run")); Is(w.SynOf(a.Id) != w.SynOf(b.Id) && w.SynOf(c.Id) == null, "not three sides");
            Do(w, a, new("convoy")); var cv = w.Convoys.Single(); Do(w, a, new("cinvite", b.Id)); Do(w, a, new("cinvite", c.Id)); Is(cv.Asked.Contains(b.Id) && cv.Asked.Contains(c.Id) && w.ViewFor(c).ConvoyAsks.Count == 1, "could not ask players outside the syndicate");
            Do(w, b, new("cjoin", cv.Id)); Do(w, c, new("cjoin", cv.Id)); var ka = w.Mine(a)!; Is(cv.Ships.Count == 3 && w.Mine(b)!.Follow == ka.Id && w.Mine(c)!.Follow == ka.Id && w.ViewFor(c).Convoy == cv, "not one convoy following the leader");
            Do(w, c, new("course", a.Id)); Is(w.Mine(c)!.Follow == ka.Id, "no course to a convoy mate outside the syndicate"); Do(w, c, new("cleave")); Do(w, b, new("cleave")); Is(cv.Ships.Count == 1 && w.Mine(b)!.Follow == "", "not left");
        });
    }
}
