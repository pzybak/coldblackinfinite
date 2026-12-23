using ColdBlack.Sim; using ColdBlack.Net;

/// <summary>Insurance, ship loss and rescue (<c>sim/Cover.cs</c>): a week of cover bought at a credit office covers the hull and her fittings, never the cargo, never for more than was paid;
/// a loss with a policy has the same ship rebuilt for the excess, one without leaves only the debt-backed Kestrel; a loss to the law voids the policy; people in suits drift by the wreck and are rescued; nobody can make money by it; and all of it survives a save and the wire.</summary>
static class CoverTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static void Do(World w, string line) { w.Submit("p1", new CCheat(line)); w.Tick(); }
    static void Trade(World w, Player p, string what, string id = "", int n = 1) { w.Submit(p.Id, new CTrade(what, id, n)); w.Tick(); }
    /// <summary>A debug game (no debt), the ship docked at home's first station, the player beside her with money.</summary>
    static (World w, Player p, Ship s) Docked(bool permadeath = false)
    {
        var w = World.Create(7, "T", permadeath, true); var p = w.Players[0]; foreach (var l in new[] { "fix", "fill", "dock st0" }) Do(w, l); var s = w.Ships[0]; s.Cargo.Clear(); p.Credits = 100000; Run(w, 1.2); w.Events.Clear(); return (w, p, s);
    }
    /// <summary>Out in clear space near the station, the player suited in the pilot seat.</summary>
    static void Out(World w, Player p, Ship s, bool suit = true)
    {
        var st = w.Sys.Ref("st0"); var (at, v) = w.SiteNow[st]; s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Pos = at + new D3(0.3, 0.1, 1).Norm() * 30000; s.Vel = s.RefVel = v; s.AngVel = D3.Zero; w.Moved(s);
        p.Frame = s.Id; p.Walking = true; p.Seated = true; p.Pos = s.Def.Seat; p.Vel = D3.Zero; p.Up = D3.Up; p.SuitOn = suit; p.SuitO2 = 100; p.SuitHull = 100; Run(w, 0.3); w.Events.Clear();
    }
    static Player Crew(World w, Ship s, string name, bool suit)
    {
        var q = w.Join(name); w.Connect(q, true); w.Players[0].Crew.Add(q.Id); q.Frame = s.Id; q.Walking = true; q.Pos = new(0, 0.05, -3.4); q.Vel = D3.Zero; q.Up = D3.Up; q.Rot = Quat.Identity; q.SuitOn = suit; q.SuitO2 = 100; q.SuitHull = 100; return q;
    }
    static Ship Npc(World w, Ship near, string role) { var x = Ship.New("ship" + (900 + w.Ships.Count), role == "police" ? "Concord Patrol 3" : "Black Gull", "kestrel"); x.Owner = World.Npc + role; x.Role = role; x.SysId = near.SysId; x.Pos = near.Pos + new D3(0, 0, 900); w.Ships.Add(x); return x; }
    static int Wealth(World w, Player p) => p.Credits + w.Fleet(p).Sum(World.ListValue);

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("insurance: a week of cover bought at a credit office for a ship docked there or anywhere, renewed on from its end, worth what she and her parts cost, and kept across a save and load", () =>
        {
            var (w, p, s) = Docked(); Is(s.Paid == World.KestrelWorth && World.Insurable(s) == World.KestrelWorth, $"a starter Kestrel insurable for {World.Insurable(s)}, paid {s.Paid}");
            Trade(w, p, "weapon", "autocannon", 0); Is(s.Guns[0] == "autocannon" && s.Paid == World.KestrelWorth + 4800, $"fitting a gun: paid {s.Paid}");
            int c0 = p.Credits, value = World.Insurable(s), prem = World.PremiumOf(s); Trade(w, p, "insure", s.Id); var x = World.PolicyOn(p, s.Id);
            Is(x != null && x.Value == value && value == World.KestrelWorth + 4800 && x.Premium == prem && p.Credits == c0 - prem && prem == (int)Math.Ceiling(value * World.CoverRate), $"policy {x?.Value} for {x?.Premium}, paid {c0 - p.Credits}");
            Is(Math.Abs(x!.Until - (w.Now + World.CoverTerm)) < 1 && x.Station == "home/st0" && x.Guns[0] == "autocannon" && x.Excess == (int)Math.Ceiling(value * World.CoverExcess), $"term to {x.Until - w.Now:0}, at {x.Station}");
            double until = x.Until; Run(w, 2); Trade(w, p, "insure", s.Id); Is(p.Policies.Count == 1 && Math.Abs(World.PolicyOn(p, s.Id)!.Until - (until + World.CoverTerm)) < 1e-6, "a renewal did not run on from the end of the term");
            var v = World.Load(w.Save()); var y = World.PolicyOn(v.Players[0], s.Id); Is(y != null && y.Value == x.Value && y.Until == World.PolicyOn(p, s.Id)!.Until && y.Guns[0] == "autocannon" && y.Station == x.Station && v.Ships[0].Paid == s.Paid, "lost in a save");
            Out(w, p, s); int c1 = p.Credits; Trade(w, p, "insure", s.Id); Is(p.Credits == c1, "insured from out in space"); p.Policies.Clear(); w.ToClinic(p, "home/st1"); Trade(w, p, "insure", s.Id); Is(World.PolicyOn(p, s.Id) is { Station: "home/st1" } && p.Credits < c1, "not insured from another station than hers, she out in space (since 23 December a ship is insured wherever she is: tests/Fleet.cs)");
        });
        T("insurance: lost with a policy, the same ship is rebuilt at the policy's station for the excess, fitted as insured: not the cargo, not what was fitted later, not what was taken off", () =>
        {
            var (w, p, s) = Docked(); Trade(w, p, "weapon", "autocannon", 0); Trade(w, p, "shield", "shield"); Trade(w, p, "weapon", "rocketpod", 1); Trade(w, p, "module", "refinery", 0); Trade(w, p, "upgrade", "Standard");
            Trade(w, p, "insure", s.Id); var x = World.PolicyOn(p, s.Id)!; int insured = x.Value; Trade(w, p, "weapon", "", 1); Trade(w, p, "module", "fabricator", 1); s.Cargo["electronics"] = 20; string id = s.Id, name = s.Name;
            Out(w, p, s); w.Destroy(s, "was destroyed by test fire"); Is(s.Destroyed && x.Lost >= 0 && !x.Void, "not lost under the policy"); Is(x.Guns[0] == "autocannon" && x.Guns[1] == "" && x.ShieldGen == "shield" && x.Modules[0] == "refinery" && x.Modules[1] == "" && x.Tier == "Standard", $"covered at loss: {string.Join(",", x.Guns)} {x.ShieldGen} {string.Join(",", x.Modules)} {x.Tier}");
            Is(x.Value < insured && x.Value == World.Worth("kestrel", x.Guns, x.ShieldGen, x.Tier, x.Modules), $"value after the loss {x.Value}, insured {insured}");
            Is(p.Losses.Count == 1 && p.Losses[0].Insured && p.Losses[0].Find != "" && w.FindAt(p.Losses[0].Find) is { } f && f.Ends >= w.Now + World.WreckKeep - 2 && w.Drops.Any(d => d.Frame == f.Id), "no wreck with her cargo on the owner's chart");
            Run(w, World.RescueLawful + 3); Is(!p.Dead && p.Frame == "home/st0" && p.Adrift < 0, $"not rescued: {p.Frame}, adrift {p.Adrift}, dead {p.Dead} {p.Cause}");
            int c0 = p.Credits, ex = x.Excess; Trade(w, p, "claim", id); var n = w.Fleet(p).SingleOrDefault();
            Is(n != null && n.Name == name && n.Model == "kestrel" && n.DockedAt == "home/st0" && n.Dock != DockState.Free && p.Credits == c0 - ex && p.Flies == n.Id, $"claim: {n?.Name} at {n?.DockedAt}, paid {c0 - p.Credits} of {ex}");
            Is(n!.Guns[0] == "autocannon" && n.Guns[1] == "" && n.ShieldGen == "shield" && n.Slots[0].Module == "refinery" && n.Slots[1].Module == "" && n.Computers[0].Cpu.TierName == "Standard" && n.Cargo.Count == 0 && n.Hull == 100 && n.Faults.Count == 0 && n.Paid == x.Value, "rebuilt wrong");
            Is(p.Policies.Count == 0, "the claim did not close the policy"); int c1 = p.Credits; Trade(w, p, "claim", id); Is(p.Credits == c1 && w.Fleet(p).Count() == 1, "claimed twice");
        });
        T("insurance: lost without a policy (or with one run out), she is simply gone, and the shipyard's Kestrel against the debt is the fallback", () =>
        {
            var (w, p, s) = Docked(); Trade(w, p, "insure", s.Id); w.Now += World.CoverTerm + 10; Out(w, p, s); w.Destroy(s, "test"); Is(p.Policies.Count == 0 && p.Losses.Count == 1 && !p.Losses[0].Insured, "a lapsed policy still counted");
            Run(w, World.RescueLawful + 3); Is(p.Frame == "home/st0", "not rescued"); double debt = p.Loan.Debt; Trade(w, p, "claim", s.Id); Is(!w.Fleet(p).Any(), "claimed with no policy");
            Trade(w, p, "newship"); var n = w.Fleet(p).SingleOrDefault(); Is(n != null && p.Loan.Debt == debt + World.NewShipFee && n.Paid == World.NewShipFee && World.Insurable(n) == World.NewShipFee, $"fallback: {n?.Name}, debt {p.Loan.Debt - debt}, insurable {(n == null ? 0 : World.Insurable(n))}");
        });
        T("insurance: lost to the police or a navy the policy is void and pays nothing; lost to pirates, or to another player, it pays", () =>
        {
            foreach (var (role, pays) in new[] { ("police", false), ("navy", false), ("pirate", true) })
            {
                var (w, p, s) = Docked(); Trade(w, p, "insure", s.Id); Out(w, p, s); var by = Npc(w, s, role); w.Sink(s, $"Laser fire from {by.Name}", "", by); var x = World.PolicyOn(p, s.Id);
                Is(s.Destroyed && x != null && x.Void == !pays && p.Losses[0].Void == !pays, $"{role}: void {x?.Void}"); Run(w, World.RescueLawful + 3); int c0 = p.Credits; Trade(w, p, "claim", s.Id);
                Is(w.Fleet(p).Any() == pays && (p.Credits < c0) == pays, $"{role}: claim paid {pays}? fleet {w.Fleet(p).Count()}, spent {c0 - p.Credits}");
            }
        });
        T("ship loss: people aboard in suits are thrown clear and drift by the wreck on their suits' air; without a suit they die; the rescue takes them to the last station used, a friend's ship near makes it stand by", () =>
        {
            var (w, p, s) = Docked(); var q = Crew(w, s, "Quill", true); var r = Crew(w, s, "Rook", false); s.Cargo["water"] = 30; Run(w, 1.2); Out(w, p, s); q.Frame = r.Frame = s.Id; q.Pos = new(0, 0.05, -3.4); r.Pos = new(0, 0.05, -1.4);
            w.Destroy(s, "test"); var f = w.FindAt(p.Losses[0].Find)!; Is(!p.Dead && !q.Dead && r.Dead && p.Frame == f.Id && q.Frame == f.Id && p.Adrift >= 0 && q.Adrift >= 0, $"after the loss: {p.Dead} {q.Dead} {r.Dead}, {p.Frame} {q.Frame}");
            Is(!p.Seated && !p.Walking && (w.FramePose(f.Id).pos + w.FramePose(f.Id).rot * p.Pos - s.Pos).Length < 30, "not drifting by the wreck");
            double o2 = p.SuitO2; Run(w, 60); Is(p.SuitO2 < o2 && p.Adrift >= 0 && p.Frame == f.Id && !p.Dead, $"after a minute: air {p.SuitO2:0.0}, frame {p.Frame}"); int c0 = p.Credits;
            Run(w, World.RescueLawful - 60 + 3); Is(p.Frame == "home/st0" && q.Frame == "home/st0" && p.Adrift < 0 && !p.Dead && !q.Dead && p.Credits == c0 - World.PickupFee, $"rescue: {p.Frame}, {q.Frame}, fee {c0 - p.Credits}");
            Is(w.Events.Any(e => e.Who == p.Id && e.Text.Contains("Saint Clair clinic")), "nobody told");
            // a friend's ship near: the rescue stands by while the suit has a quarter of its air, and getting aboard ends the drifting
            var (w2, p2, s2) = Docked(); var m = w2.Join("Mira"); w2.Connect(m, true); m.Crew.Add(p2.Id); var t = Ship.New("ship77", "Mira's Kestrel", "kestrel"); foreach (var x in t.Faults.ToList()) t.Repair(x); t.Owner = m.Id; w2.Ships.Add(t); m.Frame = "home/st0";
            Out(w2, p2, s2); t.SysId = s2.SysId; t.Pos = s2.Pos + new D3(0, 0, 2000); t.Vel = t.RefVel = s2.Vel; w2.Moved(t); w2.Destroy(s2, "test"); Run(w2, World.RescueLawful + 10);
            Is(p2.Adrift >= 0 && !p2.Dead && p2.Frame != "home/st0", $"rescued with a friend near: {p2.Frame}"); p2.SuitO2 = 20; Run(w2, 2); Is(p2.Frame == "home/st0" && p2.Adrift < 0, "the rescue did not come when the air ran short");
            var (w3, p3, s3) = Docked(); var t3 = Ship.New("ship78", "Spare", "kestrel"); t3.Owner = "p1"; w3.Ships.Add(t3); Out(w3, p3, s3); t3.SysId = s3.SysId; t3.Pos = s3.Pos + new D3(0, 0, 3000); t3.Vel = t3.RefVel = s3.Vel; w3.Moved(t3); w3.Destroy(s3, "test");
            p3.Frame = t3.Id; p3.Pos = new(0, 0.05, -3.4); p3.Walking = true; Run(w3, 2); Is(p3.Adrift < 0 && p3.Frame == t3.Id, "still adrift aboard a ship");
        });
        T("ship loss: into a world's ground nobody comes out; an adrift pilot whose suit runs dry dies; on a permadeath server the dead stay dead but a suited pilot lives and claims her policy", () =>
        {
            var (w, p, s) = Docked(); Out(w, p, s); w.Destroy(s, "flew into a moon", true); Is(p.Dead && p.Losses.Count == 1 && p.Losses[0].Find == "", "survived a crash into the ground");
            var (w2, p2, s2) = Docked(); Out(w2, p2, s2); w2.Destroy(s2, "test"); p2.SuitO2 = 0.5; Run(w2, 100); Is(p2.Dead && p2.Cause.Contains("oxygen"), $"lived without air: {p2.Dead} {p2.Cause}");
            var (w3, p3, s3) = Docked(true); Trade(w3, p3, "insure", s3.Id); var q = Crew(w3, s3, "Rook", false); Out(w3, p3, s3); q.Frame = s3.Id; q.Pos = new(0, 0.05, -1.4); w3.Destroy(s3, "test"); Is(!p3.Dead && q.Dead, "permadeath: wrong who lived");
            w3.Submit(q.Id, new CRespawn()); Run(w3, World.RescueLawful + 3); Is(q.Dead && !p3.Dead && p3.Frame == "home/st0", "permadeath: the dead came back or the living were not rescued"); Trade(w3, p3, "claim", s3.Id); Is(w3.Fleet(p3).Count() == 1, "permadeath: no claim");
        });
        T("insurance: no exploits: insuring and scuttling always loses money, the insured value never exceeds what was paid for her and her parts, and parts taken off after insuring do not come back", () =>
        {
            var g = new Rng(31); string[] guns = { "", "autocannon", "pulselaser", "rocketpod" }, mods = { "fabricator", "refinery", "medfab", "medbay" };
            for (int k = 0; k < 12; k++)
            {
                var (w, p, s) = Docked(); for (int i = 0; i < 6; i++) { switch (g.Int(0, 3)) { case 0: Trade(w, p, "weapon", guns[g.Int(0, 3)], (int)g.Int(0, 2)); break; case 1: Trade(w, p, "shield", g.Int(0, 2) == 0 ? "" : "shield"); break; case 2: Trade(w, p, "module", mods[g.Int(0, 3)], (int)g.Int(0, 1)); break; default: Trade(w, p, "upgrade", "Standard"); break; } }
                Is(World.Insurable(s) <= s.Paid && World.Insurable(s) <= World.ListValue(s), $"#{k}: insurable {World.Insurable(s)}, paid {s.Paid}, list {World.ListValue(s)}");
                int before = Wealth(w, p); Trade(w, p, "insure", s.Id); var x = World.PolicyOn(p, s.Id)!; if (k % 3 == 1) { Trade(w, p, "weapon", "", 0); Trade(w, p, "shield", ""); } s.Cargo["electronics"] = 10; Out(w, p, s); w.Destroy(s, "scuttled"); Run(w, World.RescueLawful + 3);
                foreach (var d in w.Drops.Where(d => d.Frame == p.Losses[0].Find).ToList()) foreach (var (it, n) in d.Items) p.Credits += n * Items.Get(it).Price;   /* even salvaging all her cargo back */
                Trade(w, p, "claim", s.Id); var n2 = w.Fleet(p).Single(); foreach (var i in Enumerable.Range(0, n2.Guns.Length)) Trade(w, p, "weapon", "", i); Trade(w, p, "shield", "");   /* and stripping the rebuilt ship for cash */
                int after = Wealth(w, p) + 10 * Items.Get("electronics").Price * 0; Is(after < before, $"#{k}: scuttling paid: {before} before, {after} after");
            }
            var (w2, p2, s2) = Docked(); Trade(w2, p2, "newship"); Is(World.Insurable(s2) == World.KestrelWorth, "starter"); var (w3, p3, s3) = Docked(); Out(w3, p3, s3); w3.Destroy(s3, "test"); Run(w3, World.RescueLawful + 3); Trade(w3, p3, "newship"); Is(World.Insurable(w3.Fleet(p3).Single()) == World.NewShipFee, "a Kestrel given against the debt insured for more than its fee");
        });
        T("hostile commands: insuring or claiming somebody else's ship, a ship elsewhere, a ship still flying or nonsense changes nothing", () =>
        {
            var (w, p, s) = Docked(); var b = w.Join("Mallory"); w.Connect(b, true); b.Credits = 100000; int bf = w.Fleet(b).Count(); w.ToClinic(b, "home/st0"); Trade(w, b, "insure", s.Id); Is(b.Policies.Count == 0 && b.Credits == 100000 && p.Policies.Count == 0, "insured somebody else's ship");
            Trade(w, p, "insure", s.Id); var x = World.PolicyOn(p, s.Id)!; foreach (var junk in new[] { "", "ship999", "home/st0", "p1", s.Id + "x", new string('s', 500) }) { Trade(w, b, "claim", junk); Trade(w, b, "insure", junk); Trade(w, p, "claim", junk); }
            Trade(w, b, "claim", s.Id); Trade(w, p, "claim", s.Id); Is(b.Credits == 100000 && b.Policies.Count == 0 && w.Fleet(b).Count() == bf && w.Fleet(p).Count() == 1 && x.Lost < 0 && p.Policies.Count == 1, "a claim on a ship still flying, or a stranger's, went through");
            Out(w, p, s); w.Destroy(s, "test"); Trade(w, b, "claim", s.Id); Is(w.Fleet(b).Count() == bf && b.Credits == 100000, "a stranger claimed her"); p.Credits = 10; Run(w, World.RescueLawful + 3); Trade(w, p, "claim", s.Id); Is(!w.Fleet(p).Any() && p.Credits >= 0 && x.Lost >= 0, "claimed without the excess");
        });
        T("the loan officer explains insurance once: the first time the ship is armed, or out where it is dangerous, with no keys named", () =>
        {
            var w = World.Create(7, "T", false); var p = w.Players[0]; var s = w.Ships[0]; foreach (var id in new[] { "wake", "grav" }) p.Loan.Said.Add(id); Run(w, 3); p.RadioQ.Clear(); w.Events.Clear(); Run(w, 4);
            Is(!w.Events.Any(e => e.Kind == "radio" && e.Text.Contains("underwrite")), "spoke of insurance unarmed at home"); s.Rearm(); s.Guns[0] = "autocannon"; Run(w, 70);
            var said = w.Events.Where(e => e.Kind == "radio").Select(e => e.Text).ToList(); Is(said.Any(t => t.Contains("underwrite")) && said.Any(t => t.Contains("void")) && said.Any(t => t.Contains("suit")) && p.Loan.Said.Contains("cover"), "not explained: " + string.Join(" | ", said));
            Is(!said.Any(t => t.Contains("{key") || t.Contains("press")), "named a key"); w.Events.Clear(); s.Guns[1] = "autocannon"; Run(w, 30); Is(!w.Events.Any(e => e.Kind == "radio" && e.Text.Contains("underwrite")), "said twice");
        });
        T("network: a client sees its policy, its wreck and its drifting, and buys and claims cover by command", () =>
        {
            var w = World.Empty(7, false); var lan = new Lan(w); var r = lan.Add("Trader"); lan.Run(4); Is(r.Stage == Replica.Step.Playing, "not playing"); var p = w.Who(r.Me)!; var s = w.Mine(p)!; foreach (var f in s.Faults.ToList()) s.Repair(f);
            s.Dock = DockState.Stored; s.DockedAt = "home/st0"; w.ToClinic(p, "home/st0"); p.Credits = 20000; lan.Run(1.2); r.Send(new CTrade("insure", s.Id)); lan.Run(1);
            Is(p.Policies.Count == 1 && r.P.Policies.Count == 1 && r.P.Policies[0].Value == World.KestrelWorth && r.P.Policies[0].Station == "home/st0", $"the client's copy: {r.P.Policies.Count}");
            Out(w, p, s); p.Loan.Said.Add("cover"); w.Destroy(s, "test"); lan.Run(1); Is(r.P.Losses.Count == 1 && r.P.Losses[0].Insured && r.P.Adrift >= 0 && r.P.Frame == p.Frame && p.Frame.Contains("/fx"), $"the client does not see the loss: {r.P.Losses.Count} {r.P.Adrift} {r.P.Frame} {p.Frame}");
            lan.Run(World.RescueLawful + 2); Is(r.P.Frame == "home/st0" && r.P.Adrift < 0, "the client was not rescued"); r.Send(new CTrade("claim", s.Id)); lan.Run(1); Is(w.Fleet(p).Count() == 1 && r.W.Fleet(r.P).Count() == 1 && r.P.Policies.Count == 0, "claim by command");
        });
    }
}
