using ColdBlack.Net; using ColdBlack.Sim;

/// <summary>Syndicates: founding, invitations, ranks, leaving; sharing ships and bases; saves; the roster with locations, pings and a course to a member over the network; a new player's start beside a member; crew pay split by shares with no way to be paid twice or paid off the ship; and commands from a hostile client.</summary>
static class SyndicateTests
{
    static World New(ulong seed = 7) => World.Create(seed, "Ada", false);
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) { w.Tick(); w.Events.Clear(); } }
    static Player Add(World w, string name) { var p = w.Join(name); w.Connect(p, true); return p; }
    static void Do(World w, Player p, CSyn c) { w.Submit(p.Id, c); Run(w, 0.05); }
    static void Dock(World w, Ship s, string st) { s.Dock = DockState.Docked; s.DockedAt = st; s.Bay = w.FreeBays(st).First(); s.Pos = w.SiteNow[st].pos + w.BayOf(s).Ship; s.Rot = w.BayOf(s).Rot; s.Super = Sc.Off; foreach (var q in w.Players.Where(q => q.Frame == s.Id)) { q.Pos = w.BayOf(s).Out(q.Pos); q.Frame = st; } }
    static void Aboard(World w, Player p, Ship s, double z = -3) { p.Frame = s.Id; p.Walking = true; p.Up = D3.Up; p.Pos = new(0, 0.05, z); p.Vel = D3.Zero; if (s.Dock == DockState.Docked) { p.Pos = w.BayOf(s).Out(p.Pos); p.Frame = s.DockedAt; } }
    static string Station(World w, string sys) { var was = w.SysHere; w.Enter(sys); var id = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "").Id; w.Enter(was); return id; }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("syndicates: found, invite, accept, the owner's settings, the Treasurer role, remove and leave; the owner's place passes on, and the last one out closes it", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var d = Add(w, "Di");
            Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id); Is(y is { Name: "Iron Wake" } && y.Owner == a.Id && y.Members.Single().Roles.Count == 0, "not founded");
            Do(w, b, new("found", "", "iron wake")); Is(w.SynOf(b.Id) == null && w.Syndicates.Count == 1, "a second syndicate of the same name");
            Do(w, c, new("accept", y!.Id)); Is(w.SynOf(c.Id) == null, "joined without being asked");
            Do(w, a, new("invite", b.Id)); Is(y.Asked.Contains(b.Id) && w.ViewFor(b).Asks.Any(x => x.Id == y.Id), "not asked"); Do(w, b, new("accept", y.Id)); Is(w.SynOf(b.Id) == y && !y.Asked.Contains(b.Id), "did not join");
            Do(w, b, new("invite", c.Id)); Is(y.Asked.Contains(c.Id), "every member may invite by default"); Do(w, c, new("accept", y.Id)); Is(w.SynOf(c.Id) == y, "the member's invitation did not work");
            Do(w, b, new("level", "", "invite", Level.Owner)); Is(y.Levels["invite"] == Level.Members, "a member changed a setting"); Do(w, a, new("level", "", "invite", Level.Owner)); Do(w, b, new("invite", d.Id)); Is(!y.Asked.Contains(d.Id), "a member invited once only the owner may");
            Do(w, b, new("role", a.Id, "treasurer", 1)); Do(w, b, new("role", b.Id, "treasurer", 1)); Is(y.Members.All(m => m.Roles.Count == 0), "a member gave a role");
            Do(w, a, new("role", b.Id, "treasurer", 1)); Do(w, a, new("role", c.Id, "treasurer", 1)); Is(World.TierOf(y, b.Id) == Rank.Officer && World.Can(y, b.Id, Perm.Pay) && World.Can(y, c.Id, Perm.Pay) && !World.Can(y, b.Id, Perm.Invite), "two Treasurers, and a Treasurer is not made a recruiter");
            Do(w, a, new("level", "", "invite", Level.Treasurers)); Is(World.Can(y, b.Id, Perm.Invite), "the Treasurers' level did not reach a Treasurer"); Do(w, a, new("role", c.Id, "treasurer", 0)); Is(!World.Can(y, c.Id, Perm.Invite | Perm.Pay), "the role not taken back");
            Do(w, b, new("remove", c.Id)); Is(w.SynOf(c.Id) == y, "removed by somebody the owner did not let"); Do(w, a, new("level", "", "remove", Level.Members)); Do(w, c, new("remove", b.Id)); Is(w.SynOf(b.Id) == y, "a member removed a Treasurer");
            Do(w, b, new("remove", a.Id)); Is(w.SynOf(a.Id) == y, "the owner removed"); Do(w, b, new("remove", c.Id)); Is(w.SynOf(c.Id) == null, "could not remove a member once every member may");
            Do(w, c, new("found", "", "Cy's Lot")); Is(w.SynOf(c.Id)?.Name == "Cy's Lot", "could not found another"); Do(w, a, new("invite", c.Id)); Do(w, c, new("accept", y.Id)); Is(w.SynOf(c.Id)?.Name == "Cy's Lot", "in two syndicates at once");
            Do(w, a, new("leave")); Is(w.SynOf(a.Id) == null && y.Members.Single().Id == b.Id && y.Owner == b.Id, "the owner's place did not pass on"); Do(w, b, new("leave")); Is(!w.Syndicates.Contains(y), "an empty syndicate is left");
            Do(w, a, new("rank", c.Id, "", Rank.Officer)); Is(w.SynOf(c.Id)!.Members.First(m => m.Id == c.Id).Roles.Count == 0, "the old rank verb worked from outside");
        });
        T("syndicates: a mate may come aboard and use a ship, and build at a base, only while its owner lets the syndicate in; and nobody else", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var k = w.Mine(a)!; Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; Do(w, a, new("invite", b.Id)); Do(w, b, new("accept", y.Id));
            Is(!w.May(b, a.Id) && !w.Builds(b, a.Id), "a mate may before the owner lets the syndicate in"); Do(w, b, new("share", "", "", 1)); Is(!w.May(a, b.Id) || b.SynCrew, "setting it set somebody else's");
            Do(w, a, new("share", "", "", 1)); Is(a.SynCrew && w.May(b, a.Id) && w.Builds(b, a.Id) && w.CrewOf(b, a.Id), "the mate may not once let in"); Is(!w.May(c, a.Id) && !w.Builds(c, a.Id), "somebody outside the syndicate may");
            Aboard(w, b, k, 9); Is(w.Store(b, "hold") != null, "the mate cannot open the hold");
            Do(w, b, new("leave")); Is(!w.May(b, a.Id) && w.Store(b, "hold") == null, "still may after leaving"); Do(w, a, new("share", "", "", 0)); Is(!a.SynCrew, "not shut again");
        });
        T("syndicates: kept in the save with ranks, pings and who lets the syndicate in, and so is a convoy", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; Do(w, a, new("invite", b.Id)); Do(w, b, new("accept", y.Id)); Do(w, a, new("rank", b.Id, "", Rank.Officer)); Do(w, a, new("share", "", "", 1)); Do(w, a, new("deposit", "", "", 300)); Do(w, a, new("level", "", "stock", Level.Owner));
            Do(w, a, new("ping", "home/st2")); Do(w, b, new("ping", "s1")); Is(y.Pings.Count == 2, "pings: " + y.Pings.Count); a.Crew.Add(b.Id); Do(w, a, new("convoy")); Do(w, a, new("cinvite", b.Id)); Do(w, b, new("cjoin", w.Convoys[0].Id));
            var v = World.Load(w.Save()); var z = v.SynOf(b.Id); Is(z != null && z.Name == "Iron Wake" && v.SynOf(a.Id) == z && z.Members.First(m => m.Id == b.Id).Roles.SequenceEqual(new[] { "treasurer" }) && z.Owner == a.Id && z.Pings.Count == 2 && z.Treasury == 300 && z.Ledger.Count == 2 && z.Levels["stock"] == Level.Owner, "syndicate not kept"); Is(v.Who(a.Id)!.SynCrew && v.May(v.Who(b.Id)!, a.Id), "sharing not kept");
            Is(v.Convoys.Count == 1 && v.Convoys[0].Ships.Count == 2 && v.ConvoyOf(v.Mine(v.Who(b.Id)!)!) == v.Convoys[0], "convoy not kept");
            w.SetClock(w.Now + World.PingLife + 1); Run(w, 1.1); Is(y.Pings.Count == 0, "pings did not run out");
        });
        T("syndicates: the roster says who is online and where; a course to a member is a jump course to their star, their station, or their ship to follow", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; Do(w, a, new("invite", b.Id)); Do(w, b, new("accept", y.Id)); var kb = w.Mine(b)!;
            w.ToClinic(a, "home/st2"); var m = w.ViewFor(b).Mates.First(x => x.Id == a.Id); Is(m.Online && m.State == MateState.Station && m.PlaceId == "home/st2" && m.Sys == StarSystem.Home, $"roster: {m.State} {m.Place}"); Is(w.ViewFor(c).Mates.Count == 0, "told an outsider the roster");
            Do(w, b, new("course", a.Id)); Is(kb.Target == "home/st2", "no course to the mate's station: " + kb.Target); Do(w, c, new("course", a.Id)); Is(w.Mine(c)!.Target != "home/st2" || w.Mine(c)!.Target == "", "an outsider found the member");
            var ka = w.Mine(a)!; Aboard(w, a, ka); m = w.ViewFor(b).Mates.First(x => x.Id == a.Id); Is(m.State == MateState.Flying && m.PlaceId == ka.Id && m.Pos.Length > 0, $"roster in flight: {m.State} {m.PlaceId}"); Do(w, b, new("course", a.Id)); Is(kb.Follow == ka.Id, "not set to follow the mate's ship");
            var far = Station(w, "s1"); w.ToClinic(a, far); m = w.ViewFor(b).Mates.First(x => x.Id == a.Id); Is(m.Sys == "s1" && m.State == MateState.Station, "roster in another system: " + m.Sys); Do(w, b, new("course", a.Id)); Is(kb.JumpDest == "s1", "no jump course to the mate's star");
            w.Connect(a, false); Is(!w.ViewFor(b).Mates.First(x => x.Id == a.Id).Online, "offline not shown");
        });
        T("syndicates: a new player can have the tow let them go by a member's station instead, once, and the opening goes on there", () =>
        {
            var w = New(); var a = w.Players[0]; Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; w.ToClinic(a, "home/st2"); var b = Add(w, "Bob"); var kb = w.Mine(b)!;
            Is(w.ViewFor(b).Starts.Count == 0, "offered a start without being asked"); Do(w, a, new("invite", b.Id)); var st = w.ViewFor(b).Starts; Is(st.Count == 1 && st[0].Id == "home/st2" && st[0].By == "Ada", "no start offered");
            Do(w, b, new("start", "home/st4")); Is(b.Start == "" && kb.Target == "home/st0", "started at a station nobody offered"); Do(w, b, new("start", "home/st2"));
            Is(b.Start == "home/st2" && b.Loan.Station == "home/st2" && kb.Target == "home/st2" && (kb.Pos - w.SiteNow["home/st2"].pos).Length < 6000 && b.Frame == kb.Id, $"not let go by the station: {(kb.Pos - w.SiteNow["home/st2"].pos).Length:0} m");
            Is(w.Objective(b).Length > 0 && w.ViewFor(b).Starts.Count == 0, "offered again"); var far = Station(w, "s1"); w.ToClinic(a, far); var c = Add(w, "Cy"); Do(w, a, new("invite", c.Id)); Do(w, c, new("accept", y.Id)); Do(w, c, new("start", far)); Is(w.Mine(c)!.SysId == "s1" && c.Loan.Station == far && w.SysOf(c) == "s1", "no start at a station in another system");
            Run(w, 2); Is(!w.Mine(c)!.Destroyed && w.Who(c.Id)!.Frame == w.Mine(c)!.Id, "lost on the way");
        });
        T("crew pay: hold sales and contract pay are split among the crew aboard by the owner's shares; never to anybody off the ship, never twice", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); var k = w.Mine(a)!; a.Crew.Add(b.Id); Dock(w, k, "home/st0"); Aboard(w, a, k, -6); Aboard(w, b, k, 9); Aboard(w, c, k, 9.5); Run(w, 1);
            Is(k.Hands.SequenceEqual(new[] { b.Id }), "the crew of her trip: " + string.Join(",", k.Hands)); int a0 = a.Credits, b0 = b.Credits, c0 = c.Credits; var st = w.Econ.St("home/st0"); k.Cargo["steel"] = 20; int value = (int)st.SellValue("steel", 10);
            w.Submit(a.Id, new CTrade("sell", "steel", 10)); Run(w, 0.05); Is(a.Credits - a0 + b.Credits - b0 == value && c.Credits == c0, $"not the whole, or a stranger paid: {a.Credits - a0} + {b.Credits - b0} of {value}, stranger {c.Credits - c0}"); Is(Math.Abs((a.Credits - a0) - (b.Credits - b0)) <= 1, "not even");
            Do(w, a, new("pay", b.Id, "", 3)); Do(w, b, new("pay", b.Id, "", 10)); Is(k.Shares.GetValueOrDefault(b.Id) == 3, "the crew set their own share"); a0 = a.Credits; b0 = b.Credits; value = (int)st.SellValue("steel", 10); w.Submit(a.Id, new CTrade("sell", "steel", 10)); Run(w, 0.05);
            Is(Math.Abs((a.Credits - a0) - (b.Credits - b0)) <= 1 && World.Pending(k) != null, $"a split set in port paid before she left: {a.Credits - a0} and {b.Credits - b0}");
            k.Dock = DockState.Free; Run(w, 0.05); Is(k.Split.GetValueOrDefault(b.Id) == 3 && World.Pending(k) == null, "the split did not come into force as she left"); Dock(w, k, "home/st0"); Aboard(w, a, k, -6); Aboard(w, b, k, 9); Run(w, 1); k.Cargo["steel"] = 20;
            a0 = a.Credits; b0 = b.Credits; value = (int)st.SellValue("steel", 10); w.Submit(a.Id, new CTrade("sell", "steel", 10)); Run(w, 0.05);
            Is(b.Credits - b0 == value * 3 / 4 && a.Credits - a0 + b.Credits - b0 == value, $"shares 1:3 paid {a.Credits - a0} and {b.Credits - b0} of {value}");
            var job = new Contract { Id = "t1", Kind = "dispatch", To = "home/st0", Pay = 1000, Expires = w.Now + 3600, Title = "Papers to the yard" }; a.Jobs.Add(job); a.Give("parcel"); a0 = a.Credits; b0 = b.Credits; w.Submit(a.Id, new CTrade("deliver", "t1")); Run(w, 0.05);
            Is(a.Credits - a0 == 250 && b.Credits - b0 == 750, $"contract split {a.Credits - a0} and {b.Credits - b0}"); w.Submit(a.Id, new CTrade("deliver", "t1")); Run(w, 0.05); Is(a.Credits - a0 == 250, "paid twice");
            w.ToClinic(b, "home/st2"); Run(w, 1); k.Cargo["steel"] = 10; a0 = a.Credits; b0 = b.Credits; value = (int)st.SellValue("steel", 5); w.Submit(a.Id, new CTrade("sell", "steel", 5)); Run(w, 0.05); Is(b.Credits == b0 && a.Credits - a0 == value, "paid somebody at another station");
            Aboard(w, b, k, 9); Run(w, 1); w.Submit(a.Id, new CShip("launch")); k.Dock = DockState.Free; k.DockedAt = ""; k.Bay = -1; w.ToClinic(b, "home/st0"); Run(w, 1); Is(!k.Hands.Contains(b.Id), "a hand left behind is still crew of the trip once she has left");
            w.Submit(b.Id, new CTrade("sell", "steel", 5)); Run(w, 0.05); Is(k.Cargo.GetValueOrDefault("steel") == 5, "the crew sold the owner's cargo from the station");
        });
        T("syndicates: hostile commands from a client never crash, never join or change somebody else's syndicate, ship or credits", () =>
        {
            var w = New(); var a = w.Players[0]; var b = Add(w, "Mallory"); var c = Add(w, "Cy"); Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; Do(w, a, new("invite", c.Id)); Do(w, c, new("accept", y.Id)); Do(w, a, new("convoy"));
            var faults = new List<string>(); w.Fault = (p, cmd, e) => faults.Add($"{cmd}: {e.GetType().Name} {e.StackTrace?.Split('\n')[0]}"); var g = new Rng(3); var k = w.Mine(a)!; int a0 = a.Credits, c0 = c.Credits;
            string[] whats = { "found", "invite", "accept", "decline", "leave", "remove", "rank", "share", "say", "ping", "course", "start", "pay", "convoy", "cinvite", "cjoin", "cdecline", "cdrop", "cleave", "nonsense", "" };
            string[] ids = { "", a.Id, b.Id, c.Id, y.Id, "y2", w.Convoys[0].Id, k.Id, "home/st0", "s1", "home/st9", "zz", new string('x', 3000), "../../x", "p0", "-1" }; int[] ns = { int.MinValue, -1, 0, 1, 2, 3, 10, 11, int.MaxValue };
            for (int i = 0; i < 4000; i++) { w.Submit(b.Id, new CSyn(whats[g.Int(0, whats.Length - 1)], ids[g.Int(0, ids.Length - 1)], ids[g.Int(0, ids.Length - 1)], ns[g.Int(0, ns.Length - 1)])); if (i % 4 == 0) { w.Tick(); w.Events.Clear(); } }
            Run(w, 1); Is(faults.Count == 0, string.Join("\n        ", faults.Take(5))); Is(w.SynOf(b.Id) != y && y.Members.Count == 2 && y.Owner == a.Id && y.Members.First(m => m.Id == c.Id).Roles.Count == 0, "Mallory changed a syndicate she is not in");
            Is(a.Credits == a0 && c.Credits == c0 && k.Shares.Count == 0 && !a.SynCrew && k.JumpDest == "", "Mallory touched somebody else's things"); Is(w.Convoys.First().Ships.SequenceEqual(new[] { k.Id }), "Mallory changed the convoy"); Is(w.Syndicates.All(x => x.Name.Length <= 32), "a long name");
            _ = World.Load(w.Save());
        });
        T("syndicates over the network: the roster and the convoy reach the member's game, the radio and pings only the members", () =>
        {
            var n = new Lan(World.Empty(7, false)); var ra = n.Add("Ada"); var rb = n.Add("Bob"); var rc = n.Add("Cy"); n.Run(2); var a = n.W.Who(ra.Me)!; var b = n.W.Who(rb.Me)!;
            ra.Send(new CSyn("found", "", "Iron Wake")); n.Run(0.5); ra.Send(new CSyn("invite", b.Id)); n.Run(1); Is(rb.W.SynFor(rb.P).Asks.Any(x => x.Name == "Iron Wake"), "the invitation did not reach Bob's game");
            rb.Send(new CSyn("accept", rb.W.SynFor(rb.P).Asks[0].Id)); n.Run(1.5); var v = rb.W.SynFor(rb.P); Is(v.Syn?.Name == "Iron Wake" && v.Mates.Count == 2 && v.Mates.Any(m => m.Id == a.Id && m.Online && m.Place != ""), "the roster did not reach Bob's game: " + string.Join(", ", v.Mates.Select(m => $"{m.Name} {m.State} {m.Place}")));
            Is(rc.W.SynFor(rc.P).Syn == null && rc.W.SynFor(rc.P).Mates.Count == 0, "Cy was told about the syndicate");
            var heard = new List<(string who, string t)>(); for (int i = 0; i < 40; i++) { if (i == 1) ra.Send(new CSyn("say", "", "Meet at the yard")); n.Run(0.05); foreach (var (r, nm) in new[] { (ra, "a"), (rb, "b"), (rc, "c") }) { foreach (var e in r.W.Events.Where(e => e.Kind == "chat")) heard.Add((nm, e.Text)); r.W.Events.Clear(); } }
            Is(heard.Any(h => h.who == "b" && h.t.Contains("Meet at the yard")) && heard.Any(h => h.who == "a" && h.t.Contains("Meet")) && !heard.Any(h => h.who == "c"), "radio: " + string.Join(" | ", heard));
            ra.Send(new CSyn("ping", "home/st2")); n.Run(1.5); Is(rb.W.SynFor(rb.P).Syn?.Pings.Any(g => g.Place == "home/st2") == true, "the ping did not reach Bob's chart");
            b.SynCrew = false; a.SynCrew = true; n.Run(1.5); Is(rb.W.May(rb.P, a.Id), "Bob's game does not know Ada lets the syndicate aboard");
            a.Crew.Add(b.Id); ra.Send(new CSyn("convoy")); n.Run(0.5); ra.Send(new CSyn("cinvite", b.Id)); n.Run(1); Is(rb.W.SynFor(rb.P).ConvoyAsks.Count == 1, "the convoy invitation did not reach Bob"); rb.Send(new CSyn("cjoin", rb.W.SynFor(rb.P).ConvoyAsks[0].Id)); n.Run(1.5);
            Is(rb.W.SynFor(rb.P).Convoy?.Ships.Count == 2, "the convoy did not reach Bob's game");
        });
    }
}
