namespace ColdBlack.Sim;

/// <summary>How a player has kept their loans: loans paid off in full, those of them paid off without a payment missed, payments missed ever, and supervised runs run from. Lenders read it when they price the next loan.</summary>
public class CreditRecord { public int Paid, Clean, Missed, Fled; }

/// <summary>One haul a lender lets an impounded ship make: the job, the ship whose clamps are open for it, where it was loaded and where it goes, in which system, what it pays (all of it to the arrears), when it runs out, and whether she has left the bay yet.</summary>
public class SupervisedRun { public string Job = "", Ship = "", From = "", To = "", Sys = ""; public int Pay; public double Expires; public bool Left; }

/// <summary>What a lender asks to finance a hull: its price, the down payment, what is owed after it (the rest plus the finance charge), the payment every 24 h and how many of them, and the down share and charge in percent.</summary>
public record FinanceOffer(string Hull, int Price, int Down, int Owed, int Payment, int Term, int DownPercent, double ChargePercent);

/// <summary>The supervised run a lender would offer: the station the cargo goes to, the good and how many, the pay (the arrears) and the seconds allowed.</summary>
public record RunOffer(string To, string Good, int Qty, int Pay, double Time);

public partial class Loan
{
    /// <summary>The ship this loan financed, whose clamps lock in default; empty for the starter loan, whose security is every ship the player owns. Kept after it is paid off.</summary>
    public string Ship = "";
    /// <summary>Payments missed on this loan, as against the credit record's count over every loan.</summary>
    public int Late;
    /// <summary>Whether this is the starter loan, the one with the terms (sim/Terms.cs).</summary>
    public bool Starter => Ship == "";
}

public partial class Player
{
    /// <summary>How they have kept their loans.</summary>
    public CreditRecord Record = new();
    /// <summary>The supervised run under way, or null.</summary>
    public SupervisedRun? Run;
}

/// <summary>Ship financing, and the way out of a locked clamp. Once nothing is owed a player may finance a new hull at a shipyard: a share down, the rest and a finance charge paid every 24 h like the starter loan, the new ship standing as its security.
/// The credit record moves the down share and the charge. An account flagged for arrears may still sell at the market, the lender taking the proceeds to the arrears first; a ship clamped for default may make one supervised haul whose pay goes to the arrears.
/// Running from it is running from the law. While the clamps hold, and during a supervised run, the loan's clock stops. See docs/financing.md.</summary>
public partial class World
{
    /// <summary>The down payment in percent of the price: so much with no record, less or more per point of the record, and its limits.</summary>
    public const int DownBase = 30, DownStep = 5, DownLeast = 10, DownMost = 60;
    /// <summary>The finance charge on what is left after the down payment, in tenths of a percent: so much with no record, less or more per point, and its limits.</summary>
    public const int ChargeBase = 150, ChargeStep = 25, ChargeLeast = 50, ChargeMost = 300;
    /// <summary>Payments a financed hull is paid off in, one every <see cref="Loan.Period"/>: the starter loan's thirty days.</summary>
    public const int FinanceTerm = 30;
    /// <summary>The credit record as points: one for each loan paid off with no payment missed, less one for each payment ever missed and two for each supervised run run from, within these limits.</summary>
    public const int ScoreLeast = -6, ScoreMost = 4;
    /// <summary>A supervised run: the most cargo, the time allowed, and the fine and standing lost with the lender's faction for running from one.</summary>
    public const int RunQty = 24, RunFine = 2000; public const double RunTime = 3 * 3600, RunRep = -15;

    public static int Score(CreditRecord r) => Math.Clamp(r.Clean - r.Missed - 2 * r.Fled, ScoreLeast, ScoreMost);
    /// <summary>The terms a lender offers on a hull to somebody with this record. Whole numbers throughout, so every machine prices it alike.</summary>
    public static FinanceOffer Offer(CreditRecord r, HullDef h)
    {
        int k = Score(r), dp = Math.Clamp(DownBase - DownStep * k, DownLeast, DownMost), ch = Math.Clamp(ChargeBase - ChargeStep * k, ChargeLeast, ChargeMost);
        int down = (int)(((long)h.Price * dp / 100 + 99) / 100 * 100); int owed = (int)(((long)(h.Price - down) * (1000 + ch) + 999) / 1000); int pay = (owed + FinanceTerm * 10 - 1) / (FinanceTerm * 10) * 10;
        return new(h.Id, h.Price, down, owed, pay, FinanceTerm, dp, ch / 10.0);
    }
    /// <summary>The offer on a hull for this player, or null for a hull that is not sold new.</summary>
    public FinanceOffer? OfferFor(Player p, string hull) => HullDef.All.FirstOrDefault(x => x.Id == hull && x.Price > 0) is { } h ? Offer(p.Record, h) : null;
    /// <summary>Whether a station has a shipyard that sells hulls, not only fuel and repairs.</summary>
    public bool Shipyard(string sid) => Site(sid) is { Def: "station" } st && DefOf(st).Fixtures.Any(f => f.Id == "yard" && f.Name.StartsWith("Shipyard"));
    /// <summary>Why this player cannot finance this hull where they stand, or null if they can.</summary>
    public string? CantFinance(Player p, string hull)
    {
        var h = HullDef.All.FirstOrDefault(x => x.Id == hull && x.Price > 0); if (h == null) return "Tessaract Shipworks does not build that hull new";
        var sid = StationOf(p); if (sid == null || !Shipyard(sid)) return "Hulls are financed at a station's shipyard";
        if (Refused(p)) return $"Service refused. {p.Loan.Lender} has flagged this account"; if (p.Loan.Debt > 0) return $"One loan at a time. {p.Loan.Lender} is still owed {Math.Ceiling(p.Loan.Debt):#,0} cr";
        if (Wanted(p, FactionAt(sid))) return $"{FactionAt(sid)} holds a warrant on you. Nobody here lends to the wanted";
        if (Fleet(p).Count() >= FleetMax) return $"The registry allows one captain {FleetMax} hulls. Sell or scrap one first";
        var o = Offer(p.Record, h); return p.Credits < o.Down ? $"The down payment is {o.Down:#,0} cr" : null;
    }
    void Finance(Player p, string hull, Func<int, bool> pay)
    {
        if (CantFinance(p, hull) is { } no) { Tell(p, no); return; } var sid = StationOf(p)!; var o = OfferFor(p, hull)!; int had = Fleet(p).Count();
        BuyShip(p, sid, hull, _ => pay(o.Down)); if (Fleet(p).Count() == had || Mine(p) is not { } s) return;
        var d = p.Loan; d.Lender = Site(sid)!.Companies.FirstOrDefault() ?? d.Lender; d.Station = sid; d.Debt = o.Owed; d.Payment = o.Payment; d.NextDue = Now + Loan.Period; d.Missed = d.Late = 0; d.Arrears = 0; d.Ship = s.Id; d.Bought.Clear();
        s.Note(Now, $"Financed by {d.Lender}: {o.Down:#,0} cr down, {o.Owed:#,0} cr owed"); Tell(p, $"{d.Lender}: {s.Name} financed. {o.Down:#,0} cr down, {o.Owed:#,0} cr owed, {o.Payment:#,0} cr every 24 h at any credit office. She stands as security for the loan");
    }

    /// <summary>Whether a ship stands as security for its owner's loan: the financed ship; for the starter loan, or once the financed ship is lost, every ship they own.</summary>
    public bool Pledged(Player p, Ship s) { var id = p.Loan.Ship; return id == "" || id == s.Id || Ship_(id) is not { Destroyed: false } x || x.Owner != p.Id; }
    /// <summary>Whether the lender has a ship's docking clamps locked: her owner is in default, she is the loan's security, and she is not out on a supervised run.</summary>
    public bool Clamped(Ship s) => Who(s.Owner) is { } p && p.Loan.Debt > 0 && p.Loan.Missed >= 3 && Pledged(p, s) && p.Run?.Ship != s.Id;
    /// <summary>Whether the loan's clock is stopped: in default with a pledged ship held at a station, or on a supervised run. Payments falling due then add neither arrears nor fees.</summary>
    public bool Frozen(Player p) { var d = p.Loan; if (d.Debt <= 0) return false; if (p.Run != null) return true; if (d.Missed < 3) return false; foreach (var s in Ships) if (s.Owner == p.Id && !s.Destroyed && s.Dock is DockState.Docked or DockState.Stored && Pledged(p, s)) return true; return false; }
    /// <summary>Money paid to the lender: off the debt, and off the arrears first; clearing them puts the account back in good standing. A full payment with nothing behind moves the next due date on a day. Nothing left owed is the title.</summary>
    void Repay(Player p, int amt)
    {
        var d = p.Loan; if (amt <= 0) return; d.Debt = Math.Max(0, d.Debt - amt);
        if (d.Arrears > 0) { d.Arrears = Math.Max(0, d.Arrears - amt); if (d.Arrears <= 0) d.Missed = 0; } else if (amt >= d.Payment) d.NextDue += Loan.Period;
        if (d.Debt <= 0) Release(p);
    }
    /// <summary>A flagged account's sale: the lender takes what it can to the arrears and leaves the rest. Returns what is left for the seller.</summary>
    int Garnish(Player p, int got)
    {
        var d = p.Loan; if (!Refused(p) || got <= 0) return got; int take = (int)Math.Min(got, Math.Ceiling(Math.Min(d.Arrears, d.Debt))); if (take <= 0) return got; Repay(p, take); Event("cash", p.Id, 1);
        Tell(p, d.Debt <= 0 ? $"{d.Lender}: {take:#,0} cr of the sale paid off the loan" : d.Arrears <= 0 ? $"{d.Lender}: {take:#,0} cr of the sale taken against the arrears. The account is in good standing again" : $"{d.Lender}: {take:#,0} cr of the sale taken against the arrears. {Math.Ceiling(d.Arrears):#,0} cr still behind"); return got - take;
    }

    // ---- the supervised run
    /// <summary>The pledged ship of this player's in a bay at this station: the one they are at, else any.</summary>
    Ship? HeldAt(Player p, string sid) => ShipAt(p) is { } a && a.DockedAt == sid && Pledged(p, a) ? a : Ships.FirstOrDefault(x => x.Owner == p.Id && !x.Destroyed && x.Dock == DockState.Docked && x.DockedAt == sid && Pledged(p, x));
    /// <summary>The supervised run the lender would offer this player where they stand, or null and why not.</summary>
    public RunOffer? RunOfferFor(Player p, out string why)
    {
        why = ""; var d = p.Loan; var sid = StationOf(p); string? no = null; Ship? s = null; SiteDef? to = null;
        if (p.Run != null) no = "A supervised run is already under way"; else if (sid == null) no = "The lender's credit office is in a station"; else if (d.Debt <= 0 || d.Missed < 3) no = "The clamps are not locked";
        else if ((s = HeldAt(p, sid)) == null) no = $"No ship held for {d.Lender} is in a bay here"; else if (p.Credits >= Math.Ceiling(d.Arrears)) no = $"You can pay the {Math.Ceiling(d.Arrears):#,0} cr of arrears at the credit office";
        else if (p.Jobs.Count >= 5) no = "Five contracts is the limit";
        else { var here = SiteNow[sid].pos; to = Sys.Sites.Where(x => x.Def == "station" && x.Id != sid && x.Ground == "" && SiteNow.ContainsKey(x.Id) && Barred(p, x) == null).MinBy(x => (SiteNow[x.Id].pos - here).Length); if (to == null) no = "There is no station in this system to send cargo to"; }
        if (no != null) { why = no; return null; }
        var st = Econ.St(sid!); var goods = st.Made.Keys.Concat(st.Stock.Keys).Where(g => Items.Has(g) && Items.Get(g).Freight).Distinct().OrderBy(g => g, StringComparer.Ordinal).ToList(); if (goods.Count == 0) { why = "The lender has nothing to send from here"; return null; }
        var good = goods[(int)(Rng.Hash((ulong)(Now / 3600), p.Id + sid) % (ulong)goods.Count)]; int qty = Math.Min(RunQty, (int)((s!.HoldMax - s.CargoBulk()) / Items.Get(good).Bulk + 1e-6));
        if (qty < 1) { why = "The hold is full. Sell something to make room for the lender's cargo"; return null; }
        return new(to!.Id, good, qty, (int)Math.Ceiling(d.Arrears), RunTime);
    }
    /// <summary>Takes the supervised run on offer: the job on the list, the cargo in the hold, the course laid, the clamps open.</summary>
    void StartRun(Player p)
    {
        var o = RunOfferFor(p, out var why); if (o == null) { Tell(p, why); return; } var sid = StationOf(p)!; var s = HeldAt(p, sid)!; var d = p.Loan; var to = Site(o.To)!; var it = Items.Get(o.Good);
        var c = new Contract { Id = Sys.Ref($"c{Econ.NextContract++}"), Kind = "haul", Client = d.Lender, From = sid, To = o.To, Good = o.Good, Qty = o.Qty, Pay = o.Pay, Expires = Now + o.Time, Title = $"Supervised run for {d.Lender}: {o.Qty}x {it.Name} to {to.Name}" };
        p.Jobs.Add(c); AddCargo(s, o.Good, o.Qty); p.Run = new() { Job = c.Id, Ship = s.Id, From = sid, To = o.To, Sys = s.SysId, Pay = o.Pay, Expires = c.Expires }; p.Flies = s.Id; CourseFor(s, o.To, sid);
        Tell(p, $"{d.Lender}: the clamps on {s.Name} are open for one trip. Take {o.Qty} {it.Name.ToLower()} to {to.Name} within {Left(o.Time)}. The pay, {o.Pay:#,0} cr, goes to your arrears. Dock anywhere else, leave the system or let it run out, and it is reported as flight from the law"); Tidy();
    }
    /// <summary>The lender's cargo handed in at the end of a supervised run: the pay goes to the arrears.</summary>
    bool RunPaid(Player p, Contract c)
    {
        if (p.Run?.Job != c.Id) return false; var d = p.Loan; p.Jobs.Remove(c); p.Run = null; Repay(p, c.Pay);
        Tell(p, d.Debt <= 0 ? $"{d.Lender}: supervised run done, and the loan with it" : d.Missed == 0 ? $"{d.Lender}: supervised run done. {c.Pay:#,0} cr paid against the arrears. The account is in good standing and the clamps are open" : $"{d.Lender}: supervised run done. {c.Pay:#,0} cr paid; {Math.Ceiling(d.Arrears):#,0} cr still behind, and the clamps lock again where she next docks"); Tidy(); return true;
    }
    /// <summary>A supervised run's job given up or run out: flight from the law.</summary>
    bool RunQuit(Player p, Contract c, string why) { if (p.Run?.Job != c.Id) return false; Fled(p, why == "" ? "abandoning a supervised run" : "letting a supervised run run out"); return true; }
    /// <summary>Once a second: a supervised run's ship lost, docked anywhere but where she is bound (or back where she started), or out of the system.</summary>
    void Runs()
    {
        if (Mirror) return;
        foreach (var p in People.ToList())
        {
            if (p.Run is not { } r) continue; var s = Ship_(r.Ship);
            if (s == null || s.Destroyed || s.Owner != p.Id) { EndRun(p); Tell(p, $"{p.Loan.Lender}: the ship on the supervised run is lost. The cargo is written off; the arrears stand"); continue; }
            if (s.Dock == DockState.Free) r.Left = true;
            if (s.SysId != r.Sys) Fled(p, "leaving the system on a supervised run");
            else if (s.Dock is DockState.Docked or DockState.Stored && s.DockedAt != r.To && (s.DockedAt != r.From || r.Left)) Fled(p, $"docking at {NameOf(s.DockedAt)} on a supervised run to {NameOf(r.To)}");
        }
    }
    /// <summary>Running from a supervised run: a fine and standing lost with the lender's faction, and a mark on the credit record. The clamps lock again where she next docks.</summary>
    void Fled(Player p, string why)
    {
        var r = p.Run!; EndRun(p); p.Record.Fled++; var d = p.Loan; var at = Site(d.Station) ?? Site(r.From);
        if (at != null && at.Faction != "") Book(p, at.Faction, at.Name, $"{d.Lender} recoveries", why, RunFine, RunRep);
        Tell(p, $"{d.Lender}: supervised run broken off ({why}). The cargo is reported, and the clamps lock again where she next docks");
    }
    /// <summary>A run over without its pay: the job off the list and the lender's cargo out of the hold.</summary>
    void EndRun(Player p)
    {
        var r = p.Run!; p.Run = null; if (p.Jobs.FirstOrDefault(c => c.Id == r.Job) is not { } c) return; p.Jobs.Remove(c);
        if (Ship_(r.Ship) is { Destroyed: false } s && Math.Min(c.Qty, s.Cargo.GetValueOrDefault(c.Good)) is > 0 and var a) AddCargo(s, c.Good, -a); Tidy();
    }
}
