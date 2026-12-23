using ColdBlack.Sim; using ColdBlack.Net; using System.Text.Json.Nodes;

/// <summary>Ship financing and the way out of locked clamps (<c>sim/Financing.cs</c>): a hull financed only with nothing owed, the down payment and the loan it makes, the credit record moving the next offer, a flagged account's sales paying the arrears first,
/// a supervised run that clears them, running from one fined and relocked, the loan's clock stopped while the clamps hold, and all of it surviving a save, an old save, hostile commands and the wire.</summary>
static class FinancingTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Fix(Ship s) { foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; foreach (var b in s.Breakers) b.Closed = true; foreach (var r in s.Rooms) { r.Valve = 1; r.Temp = 16; } s.Fuel = s.FuelMax; }
    static void Do(World w, Player p, string line) { w.Submit(p.Id, new CCheat(line)); w.Tick(); }
    static void Trade(World w, Player p, string what, string id = "", int n = 1, bool hold = true) { w.Submit(p.Id, new CTrade(what, id, n, hold)); w.Tick(); }
    static string Told(World w, Player p) => string.Join(" | ", w.Events.Where(e => e.Who == p.Id && e.Kind is "msg" or "radio" or "cheat").Select(e => e.Text.Replace("\n", ": ")));
    /// <summary>A debug game (nothing owed), the Kestrel mended and docked at a station with a shipyard, the player standing in it with money.</summary>
    static (World w, Player p, Ship k, string st) Yard()
    {
        var w = World.Create(7, "Tester", false, true); var p = w.Players[0]; var k = w.Mine(p)!; Fix(k); var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && w.Shipyard(x.Id)).Id;
        Do(w, p, "dock " + StarSystem.Local(st)); w.ToClinic(p, st); p.Credits = 100000; Run(w, 0.5); w.Events.Clear(); return (w, p, k, st);
    }
    /// <summary>A financed Merlin at the yard, the player broke and the account in default with the clamps locked.</summary>
    static (World w, Player p, Ship m, string st) Clamped()
    {
        var (w, p, _, st) = Yard(); Trade(w, p, "finance", "merlin"); var m = w.Mine(p)!; Run(w, 30); Do(w, p, "fin miss 3"); p.Credits = 0; w.Events.Clear(); return (w, p, m, st);
    }
    /// <summary>The station a supervised run from here would go to, and another one in the system that is neither.</summary>
    static string Other(World w, params string[] not) => w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && !not.Contains(x.Id)).Id;

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("financing: refused with a loan outstanding, a flagged account, too little for the down payment, away from a shipyard, or a hull not sold new", () =>
        {
            var (w, p, k, st) = Yard(); int c0 = p.Credits;
            p.Loan.Debt = 500; Trade(w, p, "finance", "merlin"); Is(w.Fleet(p).Count() == 1 && p.Credits == c0 && Told(w, p).Contains("One loan at a time"), "financed with a loan outstanding: " + Told(w, p));
            p.Loan.Missed = 2; p.Loan.Arrears = 400; w.Events.Clear(); Trade(w, p, "finance", "merlin"); Is(w.Fleet(p).Count() == 1 && Told(w, p).Contains("flagged"), "financed on a flagged account: " + Told(w, p));
            p.Loan.Debt = 0; p.Loan.Missed = 0; p.Loan.Arrears = 0; p.Credits = World.Offer(p.Record, HullDef.Merlin).Down - 1; w.Events.Clear(); Trade(w, p, "finance", "merlin"); Is(w.Fleet(p).Count() == 1 && Told(w, p).Contains("down payment"), "financed short of the down payment: " + Told(w, p));
            p.Credits = c0; w.Events.Clear(); Trade(w, p, "finance", "kestrel"); Trade(w, p, "finance", "nonsense"); Is(w.Fleet(p).Count() == 1 && p.Credits == c0 && p.Loan.Debt == 0, "financed a hull not sold new");
            p.Frame = k.Id; p.Pos = k.Def.Stand; k.Dock = DockState.Free; k.DockedAt = ""; w.Events.Clear(); Trade(w, p, "finance", "merlin"); Is(w.Fleet(p).Count() == 1 && Told(w, p).Contains("shipyard"), "financed out in space: " + Told(w, p));
            if (w.Sys.Sites.FirstOrDefault(x => x.Def == "station" && !w.Shipyard(x.Id)) is { } bare) { w.ToClinic(p, bare.Id); w.Events.Clear(); Trade(w, p, "finance", "merlin"); Is(w.Fleet(p).Count() == 1 && Told(w, p).Contains("shipyard"), $"financed at {bare.Name}, which has no shipyard: " + Told(w, p)); }
        });
        T("financing: the down payment is charged, the loan made on the new hull, the old one not security, and no terms of the starter loan", () =>
        {
            var (w, p, k, st) = Yard(); var o = World.Offer(p.Record, HullDef.Merlin); int c0 = p.Credits; Trade(w, p, "finance", "merlin"); var m = w.Mine(p)!; var d = p.Loan;
            Is(w.Fleet(p).Count() == 2 && m.Model == "merlin" && m != k && p.Credits == c0 - o.Down, $"bought: {w.Fleet(p).Count()} {m.Model} paid {c0 - p.Credits}, down {o.Down}");
            Is(d.Ship == m.Id && !d.Starter && d.Debt == o.Owed && d.Payment == o.Payment && Math.Abs(d.NextDue - w.Now - Loan.Period) < 2 && d.Missed == 0 && d.Station == st && d.Lender != "", $"the loan: {d.Ship} {d.Debt} {d.Payment} due in {d.NextDue - w.Now}");
            Is(o.Down == 7800 && o.Owed == 20930 && o.Payment == 700 && o.Term == World.FinanceTerm && o.Payment * o.Term >= o.Owed, $"the Merlin's terms with no record: {o}");
            Is(w.Pledged(p, m) && !w.Pledged(p, k), "the Merlin is the security, the Kestrel not"); Trade(w, p, "fuel"); Run(w, 2); Is(d.Debt == o.Owed && !d.Shown.Contains("fuel"), $"a term of the starter loan took {o.Owed - d.Debt} off a financed ship's loan");
            Is(!w.MayName(p) || w.ShipAt(p) != m, "the financed ship renamed while owed"); Trade(w, p, "finance", "pelican"); Is(w.Fleet(p).Count() == 2, "a second loan at once");
        });
        T("financing: a loan paid off on time improves the next offer, a missed payment worsens it, and the record is kept", () =>
        {
            var none = World.Offer(new CreditRecord(), HullDef.Pelican); var clean = World.Offer(new CreditRecord { Paid = 1, Clean = 1 }, HullDef.Pelican); var late = World.Offer(new CreditRecord { Missed = 1 }, HullDef.Pelican); var worst = World.Offer(new CreditRecord { Missed = 40, Fled = 9 }, HullDef.Pelican); var best = World.Offer(new CreditRecord { Paid = 30, Clean = 30 }, HullDef.Pelican);
            Is(clean.Down < none.Down && clean.ChargePercent < none.ChargePercent && clean.Down + clean.Owed < none.Down + none.Owed && late.Down > none.Down && late.ChargePercent > none.ChargePercent && late.Down + late.Owed > none.Down + none.Owed, $"offers: none {none}, clean {clean}, late {late}");
            Is(best.DownPercent == World.DownLeast && worst.DownPercent == World.DownMost && best.ChargePercent == World.ChargeLeast / 10.0 && worst.ChargePercent == World.ChargeMost / 10.0, $"limits: {best} {worst}");
            var (w, p, k, st) = Yard(); var o0 = w.OfferFor(p, "merlin")!; Trade(w, p, "finance", "merlin"); Trade(w, p, "pay", "", 999999);
            Is(p.Loan.Debt <= 0 && p.Record.Paid == 1 && p.Record.Clean == 1 && p.Record.Missed == 0, $"paid off: debt {p.Loan.Debt}, record {p.Record.Paid}/{p.Record.Clean}/{p.Record.Missed}"); var o1 = w.OfferFor(p, "merlin")!; Is(o1.Down < o0.Down && o1.ChargePercent < o0.ChargePercent && o1.Down + o1.Owed < o0.Down + o0.Owed, $"the next offer is no better: {o0} then {o1}");
            Trade(w, p, "finance", "merlin"); Is(p.Loan.Debt == o1.Owed && w.Fleet(p).Count() == 3, "the second loan"); double due = p.Loan.NextDue; w.Now = due + 10; Run(w, 0.2);
            Is(p.Loan.Missed == 1 && p.Loan.Late == 1 && p.Record.Missed == 1 && p.Loan.Arrears == o1.Payment, $"a payment missed: {p.Loan.Missed} {p.Record.Missed} {p.Loan.Arrears}"); Trade(w, p, "pay", "", 999999);
            Is(p.Record.Paid == 2 && p.Record.Clean == 1 && World.Score(p.Record) == 0, $"paid off late: {p.Record.Paid}/{p.Record.Clean}/{p.Record.Missed}"); Is(w.OfferFor(p, "merlin")!.Down == o0.Down, "one clean and one missed should be back to no record");
        });
        T("financing: a flagged account may sell, the lender takes the arrears first and the seller the rest; buying stays refused", () =>
        {
            var (w, p, k, st) = Yard(); Trade(w, p, "finance", "merlin"); var m = w.Mine(p)!; Run(w, 30); Do(w, p, "fin miss 2"); Is(w.Refused(p) && p.Loan.Arrears == 2 * p.Loan.Payment, "not flagged");
            var ss = w.Econ.St(st); var g = World.OreIds.Concat(new[] { "scrap", "steel", "polymer" }).First(x => ss.Bid(x) > 0); m.Cargo.Clear(); m.Cargo[g] = 4; p.Credits = 1000; double a0 = p.Loan.Arrears, d0 = p.Loan.Debt; w.Events.Clear();
            Trade(w, p, "buy", g, 1); Is(p.Credits == 1000 && Told(w, p).Contains("refused"), "bought on a flagged account: " + Told(w, p));
            int v1 = (int)ss.SellValue(g, 1); Trade(w, p, "sell", g, 1); Is(m.Cargo.GetValueOrDefault(g) == 3 && Math.Abs(p.Loan.Arrears - Math.Max(0, a0 - v1)) < 1 && p.Credits == 1000 + Math.Max(0, v1 - (int)Math.Ceiling(a0)) && Math.Abs(p.Loan.Debt - (d0 - Math.Min(v1, Math.Ceiling(a0)))) < 1, $"one sold for {v1}: arrears {a0} to {p.Loan.Arrears}, credits {p.Credits}");
            double a1 = p.Loan.Arrears; var g2 = ss.Target.Keys.Where(x => Items.Has(x) && !Items.Get(x).Heavy && ss.Bid(x) > 0).OrderByDescending(ss.Bid).ThenBy(x => x, StringComparer.Ordinal).First(); int n2 = 1; while (ss.SellValue(g2, n2) < a1 + 100 && n2 < 999) n2++; m.Cargo[g2] = n2; int c1 = p.Credits, v = (int)ss.SellValue(g2, n2); Trade(w, p, "sell", g2, n2);
            Is(p.Loan.Arrears == 0 && p.Loan.Missed == 0 && !w.Refused(p) && p.Credits == c1 + v - (int)Math.Ceiling(a1), $"sold for {v}: arrears {p.Loan.Arrears}, missed {p.Loan.Missed}, credits {p.Credits - c1}, arrears were {a1}"); Is(p.Loan.Debt > 0, "the sale paid the whole loan");
        });
        T("supervised run: offered only when the clamps hold and the arrears cannot be paid; its pay clears the arrears and opens the clamps", () =>
        {
            var (w, p, m, st) = Clamped(); Is(w.Clamped(m) && !w.Clamped(w.Fleet(p).First(x => x != m)), "the clamps lock the financed ship alone"); p.Credits = 99999; Trade(w, p, "supervised"); Is(p.Run == null && Told(w, p).Contains("arrears"), "a run offered to somebody who can pay: " + Told(w, p));
            p.Credits = 0; p.Seated = true; p.Frame = m.Id; p.Pos = m.Def.Seat; w.Submit(p.Id, new CShip("launch")); Run(w, 1); Is(m.Dock == DockState.Docked, "she launched with the clamps locked"); w.ToClinic(p, st); w.Events.Clear();
            var o = w.RunOfferFor(p, out var why); Is(o != null && o.Pay == (int)Math.Ceiling(p.Loan.Arrears) && o.Qty >= 1 && o.Qty * Items.Get(o.Good).Bulk <= m.HoldMax && StarSystem.SystemOf(o.To) == StarSystem.SystemOf(st) && o.To != st, $"the offer: {o} {why}");
            Trade(w, p, "supervised"); var r = p.Run; var job = p.Jobs.FirstOrDefault(c => c.Id == r?.Job); Is(r != null && job != null && r.Ship == m.Id && m.Cargo.GetValueOrDefault(o!.Good) >= o.Qty && !w.Clamped(m) && w.Frozen(p), $"the run: {r?.Job} {job?.Title} {Told(w, p)}");
            Trade(w, p, "supervised"); Is(p.Jobs.Count(c => c.Title.StartsWith("Supervised")) == 1, "two runs at once"); double a0 = p.Loan.Arrears; w.Now += 3600; Run(w, 0.2); Is(p.Loan.Arrears == a0, "arrears grew during the run");
            Do(w, p, "dock " + StarSystem.Local(o.To)); w.ToClinic(p, o.To); Run(w, 2); Is(p.Run != null, "the run broken off on reaching her destination: " + Told(w, p));
            Trade(w, p, "deliver", job!.Id); Is(p.Run == null && p.Loan.Arrears == 0 && p.Loan.Missed == 0 && !w.Clamped(m) && p.Jobs.Count == 0 && p.Record.Fled == 0 && p.Credits == 0, $"delivered: run {p.Run?.Job}, arrears {p.Loan.Arrears}, missed {p.Loan.Missed}, credits {p.Credits}");
        });
        T("supervised run: docking elsewhere, abandoning it or letting it run out is running from the law: fined, standing lost, the clamps lock again", () =>
        {
            var (w, p, m, st) = Clamped(); var fac = w.FactionAt(p.Loan.Station); bool law = Civ.Of(fac).Lawful; double rep0 = w.Rep(p, fac); Trade(w, p, "supervised"); var r = p.Run!; var g = p.Jobs[0].Good;
            var third = Other(w, st, r.To); Do(w, p, "dock " + StarSystem.Local(third)); w.ToClinic(p, third); Run(w, 2);
            Is(p.Run == null && p.Record.Fled == 1 && p.Jobs.Count == 0 && m.Cargo.GetValueOrDefault(g) == 0 && w.Clamped(m), $"docked elsewhere: run {p.Run?.Job}, fled {p.Record.Fled}, jobs {p.Jobs.Count}, clamped {w.Clamped(m)}: {Told(w, p)}");
            Is(!law || w.Owed(p, fac) >= World.RunFine && w.Rep(p, fac) < rep0, $"no fine or standing lost with {fac}: {w.Owed(p, fac)} {w.Rep(p, fac)}"); int fines = p.Civic.Fines.Count;
            Trade(w, p, "supervised"); Is(p.Run != null, "no second run after the first went wrong: " + Told(w, p)); Trade(w, p, "quit", p.Run!.Job); Is(p.Run == null && p.Record.Fled == 2 && w.Clamped(m) && (!law || p.Civic.Fines.Count == fines + 1), "abandoned");
            Trade(w, p, "supervised"); var r3 = p.Run!; double a0 = p.Loan.Arrears; w.Now = r3.Expires + 30; Run(w, 1.5); Is(p.Run == null && p.Record.Fled == 3 && w.Clamped(m) && p.Loan.Arrears == a0, $"run out: {p.Run?.Job} fled {p.Record.Fled} arrears {a0} to {p.Loan.Arrears}");
            Trade(w, p, "supervised"); Is(p.Run != null, "a run from somewhere new"); w.Submit(p.Id, new CShip("launch")); m.Dock = DockState.Free; m.DockedAt = ""; Run(w, 2); Do(w, p, "dock " + StarSystem.Local(st)); Run(w, 2); Is(p.Run == null && p.Record.Fled == 4, "back where she started counts as running too: " + Told(w, p));
            Is(World.Score(p.Record) == World.ScoreLeast, "the record after four flights");
        });
        T("supervised run: leaving the system on one is running from the law", () =>
        {
            var (w, p, m, st) = Clamped(); Trade(w, p, "supervised"); Is(p.Run != null, "no run"); var star = w.Stars.Near(w.Stars.Home, 30).Select(x => x.s).First(x => x.Id != StarSystem.Home).Id;
            p.Frame = m.Id; p.Seated = true; p.Pos = m.Def.Seat; m.Dock = DockState.Free; m.DockedAt = ""; Do(w, p, "star " + star); Run(w, 2); Is(m.SysId != StarSystem.Home, "she did not leave: " + Told(w, p)); Is(p.Run == null && p.Record.Fled == 1, "jumped out on a run unpunished: " + Told(w, p));
        });
        T("financing: in default the loan's clock stops while the clamps hold, and goes again once she is out", () =>
        {
            var (w, p, m, st) = Clamped(); var d = p.Loan; Is(w.Frozen(p), "not frozen in default with the ship clamped"); double a0 = d.Arrears, d0 = d.Debt; w.Now += 3 * Loan.Period; Run(w, 0.2);
            Is(d.Arrears == a0 && d.Debt == d0 && d.Missed == 3 && p.Record.Missed == 3 && d.NextDue > w.Now, $"three days clamped: arrears {a0} to {d.Arrears}, debt {d0} to {d.Debt}, missed {d.Missed}");
            m.Dock = DockState.Free; m.DockedAt = ""; Is(!w.Frozen(p), "frozen with her out"); w.Now = d.NextDue + 5; Run(w, 0.2); Is(d.Missed == 4 && d.Arrears == a0 + d.Payment && p.Record.Missed == 4, $"out of the clamps: missed {d.Missed}, arrears {d.Arrears}");
        });
        T("financing: a save mid-loan and mid-run loads whole and runs on alike; an old save gets a credit record", () =>
        {
            var (w, p, m, st) = Clamped(); p.Record.Clean = 2; p.Record.Paid = 3; Trade(w, p, "supervised"); Run(w, 1); var v = World.Load(w.Save()); var q = v.Players[0];
            Is(q.Loan.Ship == m.Id && q.Loan.Late == 3 && q.Loan.Missed == 3 && q.Record.Missed == 3 && q.Record.Clean == 2 && q.Record.Paid == 3 && q.Run?.Job == p.Run!.Job && q.Run.To == p.Run.To && q.Run.Pay == p.Run.Pay && q.Jobs.Any(c => c.Id == p.Run.Job), "lost in the save");
            Is(!v.Clamped(v.Ship_(m.Id)!) && v.Frozen(q), "the loaded run's clamps"); for (int i = 0; i < 600; i++) { w.Tick(); v.Tick(); } string St(World x) => $"{x.Players[0].Loan.Debt:R}|{x.Players[0].Loan.Arrears:R}|{x.Players[0].Run?.Job}|{x.Players[0].Record.Fled}|{x.Players[0].Credits}";
            Is(St(w) == St(v), $"apart after a load: {St(w)} / {St(v)}");
            var o = (JsonNode.Parse(w.Save()) as JsonObject)!; o["Version"] = 4; foreach (var pl in o["Players"]!.AsArray()) { var po = pl!.AsObject(); po.Remove("Record"); po.Remove("Run"); var l = po["Loan"]!.AsObject(); l.Remove("Ship"); l.Remove("Late"); l["Released"] = 100.0; l["Missed"] = 1; l["Debt"] = 2000.0; }
            var u = World.Load(o.ToJsonString()); var up = u.Players[0]; Is(up.Record.Paid == 1 && up.Record.Clean == 1 && up.Record.Missed == 1 && up.Loan.Late == 1 && up.Loan.Starter && up.Run == null, $"an old save's record: {up.Record.Paid}/{up.Record.Clean}/{up.Record.Missed}, late {up.Loan.Late}");
        });
        T("financing: hostile commands, for nonsense hulls, from strangers, away from a station, without debt or money, many at once, and the console in a game without debug, change nothing", () =>
        {
            var (w, p, k, st) = Yard(); var m = w.Join("Mallory"); w.Connect(m, true); m.Loan.Debt = 0; m.Credits = 50; w.ToClinic(m, st); int pc = p.Credits;
            foreach (var what in new[] { "finance", "supervised" }) foreach (var id in new[] { "", "merlin", "pelican", "kestrel", "MERLIN", "ship1", new string('x', 5000), "../../etc", "\0" }) foreach (var n in new[] { int.MinValue, -1, 0, 1, int.MaxValue }) { w.Submit(m.Id, new CTrade(what, id, n)); w.Submit(m.Id, new CTrade(what, id, n, false)); }
            Run(w, 0.5); Is(!w.Fleet(m).Skip(1).Any() && m.Credits == 50 && m.Loan.Debt == 0 && m.Run == null && p.Credits == pc && w.Fleet(p).Count() == 1, $"a stranger's nonsense did something: fleet {w.Fleet(m).Count()}, credits {m.Credits}, debt {m.Loan.Debt}");
            for (int i = 0; i < 50; i++) w.Submit(p.Id, new CTrade("finance", "merlin")); Run(w, 0.5); Is(w.Fleet(p).Count() == 2 && p.Credits == pc - World.Offer(new CreditRecord(), HullDef.Merlin).Down, $"fifty at once bought {w.Fleet(p).Count() - 1}");
            for (int i = 0; i < 20; i++) w.Submit(p.Id, new CTrade("supervised")); Run(w, 0.2); Is(p.Run == null, "a run with the account in good standing");
            Do(w, p, "fin miss -5"); Do(w, p, "fin miss nonsense"); Do(w, p, "fin buy"); Do(w, p, "fin offer"); Do(w, p, "fin record -9 x 3"); Do(w, p, "fin frob"); Is(p.Loan.Missed == 0 && p.Record.Fled == 0, "console nonsense changed the loan"); Do(w, p, "fin miss 99"); Is(p.Loan.Missed == 30, "fin miss is capped");
            var g = World.Create(7, "Plain", false); var gp = g.Players[0]; gp.Credits = 99999; gp.Loan.Debt = 0; foreach (var line in new[] { "fin buy merlin", "fin miss 3", "fin record 9 0 0", "fin run" }) { g.Submit(gp.Id, new CCheat(line)); g.Tick(); }
            Is(gp.Loan.Missed == 0 && gp.Record.Clean == 0 && g.Fleet(gp).Count() == 1, "the console worked in a game without debug");
            var dead = World.Create(7, "Gone", false, true); var dp = dead.Players[0]; dp.Dead = true; dead.Submit(dp.Id, new CTrade("finance", "merlin")); dead.Tick(); Is(dead.Fleet(dp).Count() == 1, "financed while dead");
        });
        T("network: the loan's ship, the credit record and a supervised run reach the client; financing and the run are commands from it", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); var ra = lan.Add("Ada"); lan.Run(4); Is(ra.Stage == Replica.Step.Playing, "not playing"); var a = w.Who(ra.Me)!; var k = w.Mine(a)!; Fix(k);
            var st = w.Sys.Sites.First(x => x.Def == "station" && x.Ground == "" && w.Shipyard(x.Id)).Id; w.Debug = true; w.Submit(a.Id, new CCheat("dock " + StarSystem.Local(st))); a.Admin = true; lan.Run(0.5); w.ToClinic(a, st); a.Loan.Debt = 0; a.Loan.Missed = 0; a.Loan.Arrears = 0; a.Credits = 60000; a.Record.Clean = a.Record.Paid = 1; lan.Run(1);
            ra.Send(new CTrade("finance", "merlin")); lan.Run(1.5); var m = w.Mine(a)!; Is(m.Model == "merlin" && a.Loan.Ship == m.Id, "the client's finance command did not reach the server");
            Is(ra.P.Loan.Ship == m.Id && ra.P.Loan.Debt == a.Loan.Debt && ra.P.Record.Clean == 1 && ra.P.Record.Paid == 1 && !ra.P.Loan.Starter, $"the client's loan: {ra.P.Loan.Ship} {ra.P.Loan.Debt} record {ra.P.Record.Clean}");
            lan.Run(30); w.Submit(a.Id, new CCheat("fin miss 3")); a.Credits = 0; lan.Run(1); Is(ra.P.Loan.Late == 3 && ra.P.Record.Missed == 3 && ra.W.Clamped(ra.W.Ship_(m.Id)!), $"the client does not see the clamps: late {ra.P.Loan.Late}");
            ra.Send(new CTrade("supervised")); lan.Run(1.5); Is(a.Run != null && ra.P.Run?.Job == a.Run.Job && ra.P.Run.To == a.Run.To && ra.P.Jobs.Any(c => c.Id == a.Run.Job) && !ra.W.Clamped(ra.W.Ship_(m.Id)!), $"the client's run: {ra.P.Run?.Job} / {a.Run?.Job}");
        });
    }
}
