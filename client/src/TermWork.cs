using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The contracts terminal's Work tab (mockup TermWork): the jobs offered here with the client's logo, the job, where, pay and time, how many are held; a job that cannot be taken is dimmed with why in red.
/// The chosen one as the hub's Contracts tab shows it: the client, the title, the four tiles in a row, where it goes, the hold after loading and whether its cargo is under seal, and ACCEPT. Work held that is handed in here comes in at the top.
/// Bounties and Post a Bounty are TermBounty.cs; the guild, where the station has a desk, TermGuild.cs.</summary>
public partial class Ui
{
    /// <summary>The job chosen on the Work tab.</summary>
    internal string _work = "";
    /// <summary>The contracts terminal's tabs: Work, and at a lawful power's station Bounties and (on a server where players fight) Post a Bounty; the guild's desk apart, where there is one.</summary>
    List<TermTab> BoardTabs(int on)
    {
        var l = new List<TermTab> { new("Work", on == 0, Board) }; bool law = Civ.Of(W.FactionAt(Sid)).Lawful;
        if (law) l.Add(new("Bounties", on == 1, BountyBoard)); if (law && W.PvpOn) l.Add(new("Post a bounty", on == 2, PostBounty)); if (W.Guild(Sid)) l.Add(new("Guild", on == 3, GuildDesk, true)); return l;
    }
    string BoardSig() => Bag() + Hold() + (int)(W.Now / 60) + W.Refused(P) + W.Rep(P, W.FactionAt(Sid)).ToString("0") + P.Civic.Fines.Count + string.Join(",", P.Jobs.Select(c => c.Id + c.Got + c.Loaded)) + string.Join(",", W.Econ.St(Sid).Board.Select(c => c.Id)) + P.Rewards.Count + P.Credits;

    /// <summary>Whether a held contract is ready to be handed in at this station.</summary>
    bool Ready(Contract c)
    {
        if (!W.HandsInAt(c, Sid)) return false; if (c.Kind == "explore") return W.Explored(P, c);
        int have = c.Kind == "salvage" ? W.Have(P, "recorder") : c.Kind is "survey" or "patrol" or "clear" ? (c.Qty <= 0 ? 1 : 0) : W.Have(P, c.Good), want = c.Kind is "salvage" or "survey" or "patrol" or "clear" ? 1 : c.Qty; return have >= want;
    }
    /// <summary>Why a job on this board cannot be taken, in a few words, or null.</summary>
    string? CantTake(Contract c, Ship? ship, double free)
    {
        if (W.Refused(P)) return "Account flagged"; if (c.Faction != "" && W.Wanted(P, c.Faction)) return $"Wanted by {Civ.Of(c.Faction).Short}";
        if (W.Closed(P, c) != null) return $"{Civ.Word((Standing)c.Needs)} only"; if (c.Kind == "haul" && ship == null) return "No ship docked here";
        if (c.Kind == "haul" && Items.Get(c.Good).Bulk * c.Qty > free + 1e-6) return "Does not fit your hold"; return null;
    }

    void Board() => Term("board", "Contracts", () =>
    {
        var ship = W.ShipAt(P); double used = ship?.CargoBulk() ?? 0, free = (ship?.HoldMax ?? 0) - used; var jobs = W.Econ.St(Sid).Board.OrderBy(c => c.Kind switch { "haul" => 0, "supply" => 1, _ => 2 }).ThenByDescending(c => c.Pay).ToList();
        if (jobs.All(c => c.Id != _work)) _work = jobs.FirstOrDefault(c => CantTake(c, ship, free) == null)?.Id ?? jobs.FirstOrDefault()?.Id ?? "";
        var (a, b) = HubBits.Split(_body, 560, 32, 8, 16);
        var h = Ux.Row(a, 8); HubBits.Head(h, "Offered here"); Ux.Spring(h); Ux.Text(h, $"{P.Jobs.Count} of 5 held", 14, Ux.Muted);
        var ready = P.Jobs.Where(Ready).ToList(); if (ready.Count > 0)
        {   // work held that is handed in here
            var r = TermBits.Banner(a, Ux.Good, ready.Count == 1 ? $"Ready to hand in · {ShortTitle(ready[0])}" : $"Ready to hand in · {ready.Count} contracts");
            TermBits.Side(TermBits.Pay(r, "Hand in", ready.Sum(c => c.Pay), Ux.Kind.Grad, () => { foreach (var c in ready) M.Send(new CTrade("deliver", c.Id)); }));
        }
        Control? chosen = null; var list = Kept(HubBits.Scroll(a, 8, true), "board", () => chosen); if (jobs.Count == 0) Ux.Text(list, "Nothing offered here.", 16, Ux.Muted);
        foreach (var c in jobs)
        {
            bool on = c.Id == _work; string id = c.Id; var no = CantTake(c, ship, free); var card = TermBits.Card(list, on ? TermBits.Look.Lit : TermBits.Look.Plain, () => { _work = id; Refill(); }, new(14, 11)); if (on) chosen = card; if (no != null) card.Modulate = new(1, 1, 1, 0.55f);
            var r = Ux.Row(card, 14); Logo(r, c.Client, 40, 24); var v = HubBits.Lines(r, 1); TermBits.Trim(Ux.Text(v, ShortTitle(c), 16, on ? Ux.Light : Ux.Strong)); TermBits.Trim(Ux.Text(v, no ?? Where(c), 13, no != null ? Ux.Bad : Ux.Faint));
            var rt = Ux.Col(r, 1); rt.SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Money(rt, c.Pay, 16, TermBits.Row, 600, "", 13, 4).Alignment = BoxContainer.AlignmentMode.End; Ux.IconText(rt, "clock", Ux.Span(Time(c)), 13, Ux.Muted, 13, 4).Alignment = BoxContainer.AlignmentMode.End;
        }
        if (jobs.FirstOrDefault(c => c.Id == _work) is { } pc) WorkDetail(b, pc, ship, used, free);
    }, BoardSig, BoardTabs(0));
    /// <summary>A job's time: from pickup when the clock starts then, else what is left of the offer.</summary>
    double Time(Contract c) => c.Limit > 0 ? c.Limit : c.Expires - W.Now;
    /// <summary>Where a job on the board sends you, in a few words: the jumps to another system, the star to survey, or the place in this one.</summary>
    string Where(Contract c)
    {
        if (c.Kind == "explore") return W.StarOf(c.Site).Name; var far = Far_(c);
        if (far is { } f) return f.n > 0 ? $"{f.n} jump{(f.n == 1 ? "" : "s")}" : W.StarOf(c.FarSys).Name; return W.NameOf(Next(c));
    }
    /// <summary>The job chosen: its client and title, the four tiles, where it goes, the hold after loading, the seal, and ACCEPT.</summary>
    void WorkDetail(VBoxContainer b, Contract c, Ship? ship, double used, double free)
    {
        var br = Art.Of(c.Client); Color bg = new(br.Bg), fg = new(br.Fg); var tint = bg.Luminance > fg.Luminance ? bg : fg;
        var hd = Ux.Row(b, 14); Logo(hd, c.Client, 56, 34); var hv = Ux.Col(hd, 2); hv.SizeFlagsVertical = SizeFlags.ShrinkCenter; hv.SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Caps(hv, $"{KindWord(c)} · {c.Client}", 10, tint, 0.16f);
        var t = Ux.Caps(hv, ShortTitle(c), 20, Ux.Strong, 0.05f); t.AutowrapMode = TextServer.AutowrapMode.WordSmart; t.CustomMinimumSize = new(1, 0);
        var tiles = Ux.Row(b, 8); string cargo = c.Kind == "salvage" ? "1" : c.Good != "" && c.Qty > 0 && c.Kind is not ("assay" or "survey") ? c.Qty.ToString() : c.Kind == "passage" ? c.Qty.ToString() : "\u2014";
        TermBits.Tile(tiles, "credit", "Pay", Ux.Cr(c.Pay)); TermBits.Tile(tiles, "clock", c.Limit > 0 ? "Time from pickup" : "Time left", Ux.Span(Time(c))); TermBits.Tile(tiles, "cargo", "Cargo", cargo);
        TermBits.Tile(tiles, "standing", c.Faction != "" ? $"Standing with {Civ.Of(c.Faction).Short}" : "Standing", c.Faction != "" ? $"+{Civ.FactionJobRep:0}" : "\u2014");
        var rows = Ux.Col(b, 0); var far = Far_(c); string to = c.Kind == "explore" ? W.StarOf(c.Site).Name : W.NameOf(Next(c));
        TermBits.Line(rows, "To", to + (far is { } f ? f.n > 0 ? $" · {f.n} jump{(f.n == 1 ? "" : "s")}" : $" · {W.StarOf(c.FarSys).Name}" : ""), null, 16, 7);
        double size = c.Good == "" ? 0 : Items.Get(c.Good).Bulk * c.Qty; if (c.Kind == "haul" && ship != null) TermBits.Line(rows, "Your hold after", $"{used + size:0} / {ship.HoldMax:0}", size > free + 1e-6 ? Ux.Bad : null, 16, 7);
        if (c.Kind == "haul") TermBits.Line(rows, "Under seal", "Customs pass it", null, 16, 7);
        HubBits.Fill(b); var no = P.Jobs.Count >= 5 ? "Five contracts is the limit" : W.Closed(P, c) ?? CantTake(c, ship, free); string id = c.Id;
        TermBits.Pay(b, "Accept", -1, Ux.Kind.Grad, () => M.Send(new CTrade("accept", id)), no == null, no ?? "");
    }
}
