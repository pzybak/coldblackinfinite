namespace ColdBlack.Sim;

/// <summary>One crate in the hold. To and Client are empty for the player's own goods.</summary>
public record Crate(Box Box, string Good, int N, string Client, string To);

/// <summary>Contract cargo: who it belongs to, what it looks like in the hold, and what happens when a job goes wrong.</summary>
public partial class World
{
    const double CrateBulk = 9; const int CrateMax = 18;
    /// <summary>How much of a good belongs to clients. It can be carried about, but not sold or used up.</summary>
    public int SealedOf(Player p, string good) => p.Jobs.Where(c => c.Kind == "haul" && c.Good == good).Sum(c => c.Qty);
    /// <summary>How many the player may sell from the hold or the pack.</summary>
    public int Spare(Player p, Ship? s, string good, bool hold) { int h = s?.Cargo.GetValueOrDefault(good) ?? 0, b = p.Bag.GetValueOrDefault(good); return Math.Min(hold ? h : b, Math.Max(0, h + b - SealedOf(p, good))); }

    void Load(Ship s)
    {
        s.Sealed.Clear(); var left = new Dictionary<string, int>(s.Cargo); var l = new List<(string good, int n, string client, string to)>(); var owner = Who(s.Owner);
        if (owner != null) foreach (var c in owner.Jobs) if (c.Kind == "haul") { int n = Math.Min(c.Qty, left.GetValueOrDefault(c.Good)); if (n < 1) continue; left[c.Good] -= n; s.Sealed[c.Good] = s.Sealed.GetValueOrDefault(c.Good) + n; l.Add((c.Good, n, c.Client, c.To)); }
        int odds = 0; double small = 0; foreach (var (g, n) in left.OrderByDescending(x => x.Value * Items.Get(x.Key).Bulk).ThenBy(x => x.Key)) { if (n < 1) continue; if (n * Items.Get(g).Bulk < 6) { odds += n; small += n * Items.Get(g).Bulk; } else l.Add((g, n, "", "")); }
        var st = s.Def.Stow ?? Box.Of(-1.1, 1.1, 0, 1.8, 10.6, 12); int cols = Math.Max(1, (int)((st.Max.X - st.Min.X + 0.07) / 0.73)), rows = Math.Max(1, (int)((st.Max.Z - st.Min.Z + 0.04) / 0.68)), ups = Math.Max(1, (int)((st.Max.Y - st.Min.Y + 0.02) / 0.58)); double cx = (st.Min.X + st.Max.X) / 2;
        var r = new List<Crate>(); void Put(string g, int n, double bulk, string client, string to) { for (int k = (int)Math.Ceiling(bulk / CrateBulk - 1e-6); k > 0 && r.Count < Math.Min(CrateMax, cols * rows * ups); k--) { int i = r.Count, col = i % cols, row = i / cols % rows, up = i / (cols * rows); r.Add(new(Box.At(new(cx + (col - (cols - 1) / 2.0) * 0.73, 0.28 + up * 0.58, st.Max.Z - 0.38 - row * 0.68), 0.66, 0.56, 0.64), g, n, client, to)); } }   // in the hull's stowage, filled from the far end
        foreach (var (g, n, client, to) in l) Put(g, n, n * Items.Get(g).Bulk, client, to); if (odds > 0) Put("", odds, small, "", "");
        if (!r.SequenceEqual(s.Crates)) s.Crates = r;
    }

    /// <summary>What giving up a job costs now, and whether the cargo can simply be handed back.</summary>
    /// <summary>Whether a job is ready to hand in.</summary>
    public bool Done(Player p, Contract c) => c.Kind switch { "salvage" => Have(p, "recorder") > 0, "survey" or "stake" => c.Qty <= 0, "assay" => c.Got >= c.Qty && Have(p, c.Good) >= c.Qty, "courier" or "freight" => false, "dispatch" => p.Has("parcel"), "patrol" or "clear" => c.Qty <= 0, "pickup" => c.Got > 0 && p.Has("parcel"), "explore" => Explored(p, c), "passage" => true, _ => Have(p, c.Good) >= c.Qty };
    /// <summary>The name of a station, place on the ground or body, by id.</summary>
    public string NameOf(string id) => Site(id)?.Name ?? PlaceOf(id)?.Name ?? Sys.BodyAt(id)?.Name ?? id;
    public (int cost, bool back) QuitCost(Player p, Contract c)
    {
        int held = (ShipAt(p)?.Cargo.GetValueOrDefault(c.Good) ?? 0) + p.Bag.GetValueOrDefault(c.Good); if (c.Kind == "haul" && StationOf(p) == c.From && held >= c.Qty) return (Math.Max(50, c.Pay / 10), true);
        return (c.Kind == "haul" ? (int)(Items.Get(c.Good).Price * c.Qty * 1.5) : 200, false);
    }
    /// <summary>A supply job tracks its good when taken; when it ends, the tracking goes too, unless another job wants the good or some is still on hand.</summary>
    void Untrack(Player p, Contract c) { if (c.Kind == "supply" && Needed(p, c.Good) == 0 && Have(p, c.Good) == 0) p.Tracked.Remove(c.Good); }
    void Quit(Player p, Contract c, string why)
    {
        if (FindQuit(p, c, why) || RunQuit(p, c, why)) return;
        var (cost, back) = why == "" ? QuitCost(p, c) : (c.Kind == "haul" ? (int)(Items.Get(c.Good).Price * c.Qty * 1.5) : 200, false); p.Jobs.Remove(c); Untrack(p, c); Dropped(p, c); if (c.Kind == "freight") { int left = c.Qty - c.Got; if (left > 0 && p.Load is { Big: "crate" }) { p.Load = null; left--; } foreach (var sh in Ships.Where(x => x.Owner == p.Id)) { int a = Math.Min(left, sh.Cargo.GetValueOrDefault("crate")); if (a > 0) { AddCargo(sh, "crate", -a); left -= a; } } }   /* its crates go back to the port */
        if ((c.Kind is "courier" or "dispatch" || c.Kind == "pickup" && c.Got > 0) && p.Has("parcel")) p.Give("parcel", -1);   /* the parcel goes back to its sender */
        if (back) { var s = ShipAt(p); int a = Math.Min(c.Qty, s?.Cargo.GetValueOrDefault(c.Good) ?? 0); if (a > 0) AddCargo(s!, c.Good, -a); if (c.Qty > a) p.Give(c.Good, a - c.Qty); var st = Econ.St(c.From); st.Stock[c.Good] = st.Stock.GetValueOrDefault(c.Good) + c.Qty; }
        int pay = Math.Min(cost, p.Credits); p.Credits -= pay; p.Loan.Debt += cost - pay; Tell(p, $"{(why == "" ? "Contract given up" : why)}: {c.Title}. {cost:#,0} cr charged{(cost > pay ? $", {cost - pay:#,0} of it added to your debt" : "")}{(c.Kind == "haul" && !back ? ". The cargo is yours now" : "")}"); Tidy();
    }
    public static string Left(double s) => s < 5400 ? $"{Math.Max(0, Math.Ceiling(s / 60)):0} min" : $"{s / 3600:0} h";

    /// <summary>The next thing to do for the most urgent job, or null without one.</summary>
    public string? Job(Player p)
    {
        if (p.Jobs.Count == 0) return null; var here = StationOf(p); var ship = Mine(p); bool Ready(Contract c) => Done(p, c) && c.Kind != "passage";
        if (p.Jobs.MinBy(c => c.Expires) is { Kind: "passage" } pc && !p.Jobs.Any(c => c.To == here && Ready(c))) return $"Passengers aboard: the crew of a ship in distress, set down at the next station you dock at, {Left(pc.Expires - Now)} left.";
        if (p.Jobs.FirstOrDefault(c => c.Kind == "explore" && here != null && HandsInAt(c, here) && Ready(c)) is { } ex) return $"Hand the survey of {StarOf(ex.Site).Name} in at the contracts desk here for {ex.Pay:#,0} cr.";
        if (p.Jobs.FirstOrDefault(c => c.To == here && c.Kind is "patrol" or "clear" && Ready(c)) is { } fj) return $"{(fj.Kind == "patrol" ? "Report the patrol" : "Claim the bounty")} at the contracts desk here for {fj.Pay:#,0} cr.";
        if (!p.Jobs.Any(c => c.To == here && Ready(c)) && p.Jobs.MinBy(c => c.Expires) is { Kind: "patrol" or "clear" } fc) return $"{FactionTodo(fc)}, {Left(fc.Expires - Now)} left.{(ship == null || ship.Target == (fc.Qty > 0 ? fc.Site : fc.To) ? "" : " Set the course on the map from the pilot seat.")}";
        if (p.Jobs.FirstOrDefault(c => c.To == here && Ready(c)) is { } now) return $"{(now.Kind == "salvage" ? "Hand in the flight recorder" : now.Kind == "survey" ? "Hand in the survey" : now.Kind == "stake" ? "Report the claim" : now.Kind == "assay" ? $"Hand in the {now.Qty} assay samples" : $"Hand in {now.Qty}x {Items.Get(now.Good).Name}")} at the contracts desk here for {now.Pay:#,0} cr.";
        var c = p.Jobs.MinBy(c => c.Expires)!; if (c.Kind == "explore") return $"{ExploreTodo(p, c)}, {Left(c.Expires - Now)} left.{(Ready(c) || ship == null || ship.SysId == c.Site ? "" : ship.JumpDest == c.Site ? " The jump course is laid in." : " Lay the jump course on the star chart.")}";
        string To(string id) => StarSystem.SystemOf(id) is var k && k != "" && ship != null && k != ship.SysId ? (ship.JumpDest == k ? $" In {StarOf(k).Name}: the jump course is laid in." : $" In {StarOf(k).Name}: lay the jump course on the star chart.") : ship?.Target == id ? "" : " Set the course on the map from the pilot seat."; var left = $"{Left(c.Expires - Now)} left.";
        if (Ready(c)) return $"{(c.Kind == "stake" ? "Report the claim" : "Deliver " + (c.Kind == "salvage" ? "the flight recorder" : c.Kind == "survey" ? "the survey" : c.Kind == "assay" ? "the assay samples" : $"{c.Qty}x {Items.Get(c.Good).Name}"))} to {Site(c.To)!.Name}, {left}{To(c.To)}";
        if (c.Kind == "salvage") return $"Recover the flight recorder from {NameOf(c.Site)}, {left}{To(c.Site)}"; if (c.Kind == "survey") return $"Chart {c.Qty} more places on the ground of {NameOf(c.Site)}: fly lower than {ScanHigh / 1000:0} km over it, {left}{To(c.Site)}";
        string Ground(string id) => GroundBody(p.Frame) >= 0 ? "" : To(id);   /* on the ground it is driven or walked to, not flown */
        if (c.Kind == "pickup") return c.Got == 0 ? $"Collect a parcel at {AddressOf(c)}{(Towards(p, c) is { } tp ? ", " + tp : "")}, {left}" : $"The parcel from {AddressOf(c)} is lost. Give the job up on the contracts page";
        if (c.Kind == "freight") { int n = c.Qty - c.Got; return $"Take {(n == 1 ? "the crate" : $"the {n} crates")} to {AddressOf(c)}{(Towards(p, c) is { } tf ? ", " + tf : "")}: they are in the hold, and ride on a rover's tray or a hauler's bed. {left}"; }
        if (c.Kind == "courier") return p.Has("parcel") ? $"Take the parcel to {AddressOf(c)}{(Towards(p, c) is { } tw ? ", " + tw : "")}, {left}" : $"The parcel for {AddressOf(c)} is lost. Give the job up on the contracts page";
        if (c.Kind == "stake") return $"Walk onto {NameOf(c.Site)} to stake the claim, then report to {NameOf(c.To)}, {left}{Ground(c.Site)}";
        if (c.Kind == "assay") return c.Got < c.Qty ? $"Dig {c.Qty - c.Got} more {Items.Get(c.Good).Name.ToLower()} at {NameOf(c.Site)}, {left}{Ground(c.Site)}" : $"Keep {c.Qty}x {Items.Get(c.Good).Name.ToLower()} for the assay at {NameOf(c.To)}, {left}";
        int need = c.Qty - Have(p, c.Good); return $"Find {need} more {Items.Get(c.Good).Name} for {Site(c.To)!.Name}, {left}{(BestSeller(c.Good) is { } b ? $" {Site(b.id)!.Name} sells it at {b.price} cr." : "")}";
    }
}
