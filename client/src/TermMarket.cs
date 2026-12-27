using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The market terminal (mockup TermMarket): the goods on the left with what you have, the prices and the stock; the chosen good on the right with its prices, the best price heard from another station in this system and how old it is, and a quantity to buy or sell.
/// HOLD and PACK say what you trade from; OTHER SYSTEMS is the price lists heard from other stars.</summary>
public partial class Ui
{
    /// <summary>The good chosen on the market, and how many to buy or sell.</summary>
    internal string _good = ""; internal int _mq = 1;

    /// <summary>The market, trading from the pack.</summary>
    public void MarketPack() => Market(true);
    void Market(bool pocket)
    {
        if (!pocket && W.ShipAt(P) == null) pocket = true;   /* no ship docked here: only the pack can trade */
        Term("market", "Market", () => MarketPage(pocket), () => Bag() + Hold() + string.Join(",", P.Tracked) + (int)(W.Now / 60) + W.Prices.Count, MarketTabs(pocket, 0), r => MarketGauge(r, pocket));
    }
    List<TermTab> MarketTabs(bool pocket, int on) => new() { new("Hold", on == 0 && !pocket, () => Market(false)), new("Pack", on == 0 && pocket, () => Market(true)), new("Other systems", on == 1, () => MarketNews(pocket), true) };
    /// <summary>How full the hold (or the pack) is, at the top right.</summary>
    void MarketGauge(HBoxContainer r, bool pocket)
    {
        var sh = W.ShipAt(P); if (!pocket && sh == null) return; double u = pocket ? P.Bulk() : sh!.CargoBulk(), mx = pocket ? Player.BagMax : sh!.HoldMax; var g = Ux.Row(r, 8);
        Ux.Glyph(g, "bulk", 15, Ux.Sub, 1.8f); float f = (float)Math.Min(1, u / Math.Max(1, mx)); var bar = new Drawn { CustomMinimumSize = new(120, 5), SizeFlagsVertical = SizeFlags.ShrinkCenter, D = d => { d.DrawRect(new(0, 0, 120, 5), new("1c2430")); d.DrawRect(new(0, 0, 120 * f, 5), f > 0.95f ? Ux.Bad : Ux.Amber); } }; g.AddChild(bar);
        Ux.Text(g, $"{u:0.#} / {mx:0}", 15, Ux.Muted);
    }

    void MarketPage(bool pocket)
    {
        UxIcons2.Add(); Ux.Icons.TryAdd("trend", "<path d='M4 17l6-6 4 4 6-6M14 9h6v6'/>");
        var st = W.Econ.St(Sid); var ship = W.ShipAt(P); var goods = st.Target.Keys.OrderBy(g => Items.Get(g).Use != "" || !Items.Get(g).Freight != pocket).ThenBy(Name).ToList();
        int Have(string g) => pocket ? P.Bag.GetValueOrDefault(g) : ship?.Cargo.GetValueOrDefault(g) ?? 0;
        if (!goods.Contains(_good)) _good = goods.FirstOrDefault(g => Have(g) > 0) ?? goods.FirstOrDefault() ?? "";
        var (a, b) = HubBits.Split(_body, 610, 32, 4, 18);
        // the goods
        var hd = Cols(a, 6); foreach (var (t, w) in new[] { ("", 34), ("Goods", 0), ("Have", 64), ("Buy", 64), ("Sell", 64), ("Stock", 92) }) { var l = Ux.Caps(hd, t, 9, Ux.Faint, 0.14f); Fix(l, w); }
        Ux.Rule(a); Control? chosen = null; var list = Kept(HubBits.Scroll(a, 0, true), "market" + pocket, () => chosen);
        foreach (var g in goods)
        {
            bool on = g == _good; int have = Have(g), stock = (int)st.Stock[g]; string id = g;
            var c = TermBits.Card(list, on ? TermBits.Look.Lit : TermBits.Look.Faint, () => { _good = id; Refill(); }, new(12, 8)); if (!on) ((CutBox)c.GetThemeStylebox("panel")).Edge = Colors.Transparent; else chosen = c;
            var r = Cols(c, 0); var ic = Draw_(r, 30, 30, x => SlotView.Item(x, id, 1, new(0, 0, 30, 30), P.Tracked.Contains(id)), false); ic.SizeFlagsVertical = SizeFlags.ShrinkCenter; ic.CustomMinimumSize = new(34, 30);
            Fix(Ux.Text(r, Name(g), 16, on ? Ux.Light : TermBits.Row), 0); Fix(Ux.Text(r, have > 0 ? have.ToString() : "\u2013", 15, have > 0 ? Ux.Amber : TermBits.Off), 64); Fix(Ux.Text(r, st.Ask(g).ToString(), 15, TermBits.Row), 64); Fix(Ux.Text(r, st.Bid(g).ToString(), 15, TermBits.Row), 64);
            var sv = Ux.Col(r, 3); sv.CustomMinimumSize = new(92, 0); sv.SizeFlagsVertical = SizeFlags.ShrinkCenter; var sl = Ux.Text(sv, Ux.Cr(stock), 13, Ux.Muted); sl.HorizontalAlignment = HorizontalAlignment.Right;
            float f = (float)Math.Min(1, st.Ratio(g) / 2); sv.AddChild(new Drawn { CustomMinimumSize = new(0, 3), D = d => { d.DrawRect(new(d.Size.X - 80, 0, 80, 3), new("1c2430")); d.DrawRect(new(d.Size.X - 80, 0, 80 * f, 3), f < 0.25f ? Ux.Bad : new Color("7d8a8f")); } });
        }
        if (_good == "") return; MarketGood(b, st, ship, pocket, _good, Have(_good));
    }
    /// <summary>A row of the goods table: its columns 10 px apart, 12 px in from the sides.</summary>
    static HBoxContainer Cols(Container p, int bottom) { var m = new MarginContainer(); m.AddThemeConstantOverride("margin_left", 12); m.AddThemeConstantOverride("margin_right", 12); m.AddThemeConstantOverride("margin_bottom", bottom); if (p is PanelContainer) { m.AddThemeConstantOverride("margin_left", 0); m.AddThemeConstantOverride("margin_right", 0); } p.AddChild(m); return Ux.Row(m, 10); }
    /// <summary>A column of a set width, its text at the right; width 0 takes the room left.</summary>
    static void Fix(Label l, float w) { if (w <= 0) { l.SizeFlagsHorizontal = SizeFlags.ExpandFill; return; } l.CustomMinimumSize = new(w, 0); l.HorizontalAlignment = HorizontalAlignment.Right; }

    /// <summary>The chosen good: its prices, the best price heard elsewhere in this system, and how many to buy or sell.</summary>
    void MarketGood(VBoxContainer b, StationState st, Ship? ship, bool pocket, string g, int have)
    {
        var it = Items.Get(g); int ask = st.Ask(g), bid = st.Bid(g), stock = (int)st.Stock[g], spare = W.Spare(P, ship, g, !pocket);
        var top = Ux.Row(b, 16); var tile = Ux.Tile(top, 64); tile.AddChild(new TextureRect { Texture = ItemArt.Icon(g), ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize, StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered, CustomMinimumSize = new(64, 64), TextureFilter = TextureFilterEnum.LinearWithMipmaps, MouseFilter = MouseFilterEnum.Ignore });
        var tv = Ux.Col(top, 2); tv.SizeFlagsVertical = SizeFlags.ShrinkCenter; Ux.Caps(tv, it.Name, 21, Ux.Strong, 0.06f); var ln = Ux.Row(tv, 6); Ux.Glyph(ln, "bulk", 15, Ux.Sub, 1.8f); Ux.Text(ln, $"{it.Bulk:0.##} each · {have} in your {(pocket ? "pack" : "hold")}", 15, Ux.Muted);
        var stats = Ux.Row(b, 10); TermBits.Stat(stats, "Buy", ask, $"{Ux.Cr(stock)} in stock"); TermBits.Stat(stats, "Sell", bid, $"you have {spare}");
        // the best price heard from another station in this system, and its age
        var sys = StarSystem.SystemOf(Sid); var best = W.Prices.Where(p => p.Key != Sid && StarSystem.SystemOf(p.Key) == sys && p.Value.Bid(g) > 0 && W.Site(p.Key) != null).OrderByDescending(p => p.Value.Bid(g)).FirstOrDefault();   /* a pair is a value: MaxBy throws on none, which left the page empty */
        if (best.Value != null && best.Value.Bid(g) - ask > 0)
        {
            int there = best.Value.Bid(g); var pc = new PanelContainer(); pc.AddThemeStyleboxOverride("panel", new CutBox { Fill = Ux.A(Ux.Good, 0.06f), Edge = Ux.A(Ux.Good, 0.3f), ContentMarginLeft = 14, ContentMarginRight = 14, ContentMarginTop = 12, ContentMarginBottom = 12 }); b.AddChild(pc);
            var r = Ux.Row(pc, 12); Ux.Glyph(r, "trend", 20, Ux.Good, 2); var v = Ux.Col(r, 0); v.SizeFlagsHorizontal = SizeFlags.ExpandFill; var l1 = Ux.Row(v, 0); Ux.Text(l1, $"{W.Site(best.Key)!.Name} buys at ", 15, TermBits.Row); Ux.Text(l1, there.ToString(), 15, Ux.Good, 700);
            Ux.Text(v, Ux.Ago(W.Now - best.Value.At), 13, Ux.Faint); Ux.Text(r, $"+{there - ask} each", 15, Ux.Good);
        }
        HubBits.Fill(b);
        // how many
        long Cost(int n) => st.BuyCost(g, n); bool can = (pocket || ship != null) && !st.Wants(g, W.Players.SelectMany(x => x.Jobs));
        double used = pocket ? P.Bulk() : ship?.CargoBulk() ?? 0, mx = pocket ? Player.BagMax : ship?.HoldMax ?? 0; int room = it.Bulk <= 0 ? stock : (int)Math.Floor(Math.Max(0, mx - used) / it.Bulk + 1e-6);
        int lo = 0, hi = Math.Min(stock, room); while (lo < hi) { int m = (lo + hi + 1) / 2; if (Cost(m) <= P.Credits) lo = m; else hi = m - 1; } int buyMost = can ? lo : 0, most = Math.Max(1, Math.Max(buyMost, spare)); _mq = Math.Clamp(_mq, 1, most);
        var qr = Ux.Row(b, 12); var dock = Ux.Col(b, 10); Label? qn = null; HSlider? sl = null;
        void Set(int n) { _mq = Math.Clamp(n, 1, most); if (sl != null && (int)sl.Value != _mq) sl.SetValueNoSignal(_mq); if (qn != null) qn.Text = _mq.ToString(); Trade(); }
        void Step(string s, int d) { var x = Ux.Btn(qr, s, Ux.Kind.Secondary, () => Set(_mq + d), true, 20, Vector2.Zero, 0); x.CustomMinimumSize = new(40, 40); x.AddThemeFontOverride("font", Ux.Reg); }
        Step("\u2212", -1); sl = new HSlider { MinValue = 1, MaxValue = most, Step = 1, Value = _mq, SizeFlagsHorizontal = SizeFlags.ExpandFill, SizeFlagsVertical = SizeFlags.ShrinkCenter, FocusMode = Ux.Focusing() ? FocusModeEnum.All : FocusModeEnum.None, Editable = most > 1 }; QtySlider(sl); qr.AddChild(sl); sl.ValueChanged += x => Set((int)x);
        Step("+", 1); qn = Ux.Text(qr, _mq.ToString(), 24, Ux.Strong, 600); qn.CustomMinimumSize = new(54, 0); qn.HorizontalAlignment = HorizontalAlignment.Right;
        void Trade()
        {
            foreach (var c in dock.GetChildren()) { dock.RemoveChild(c); c.QueueFree(); } int n = _mq, s = Math.Min(n, spare);
            var al = Ux.Row(dock, 0); Ux.Text(al, $"{(pocket ? "Pack" : "Hold")} after", 15, Ux.Muted).SizeFlagsHorizontal = SizeFlags.ExpandFill; Ux.Text(al, $"{used + Math.Min(n, buyMost) * it.Bulk:0.#} / {mx:0}", 15, Ux.Muted);
            var br = Ux.Row(dock, 8); bool buy = can && n <= buyMost && n > 0;
            TermBits.Pay(br, $"Buy {n}", (int)Math.Min(int.MaxValue, Cost(Math.Min(n, stock))), Ux.Kind.Grad, () => M.Send(new CTrade("buy", g, n, !pocket)), buy, "", 11);
            TermBits.Pay(br, $"Sell {s}", (int)Math.Min(int.MaxValue, st.SellValue(g, s)), Ux.Kind.Secondary, () => M.Send(new CTrade("sell", g, s, !pocket)), s > 0, "", 11);
        }
        Trade();
    }
    /// <summary>The quantity slider: a dark track, the part chosen in the amber gradient, and a lit grip.</summary>
    static void QtySlider(HSlider s)
    {
        StyleBox T(bool lit) => new CutBox { CutTL = 0, CutBR = 0, Grad = lit, Across = true, Fill = lit ? Ux.BtnBottom : new("1c2430"), Fill2 = Ux.Light, ContentMarginTop = 3, ContentMarginBottom = 3 };
        s.AddThemeStyleboxOverride("slider", T(false)); s.AddThemeStyleboxOverride("grabber_area", T(true)); s.AddThemeStyleboxOverride("grabber_area_highlight", T(true));
        var img = Image.CreateEmpty(4, 18, false, Image.Format.Rgba8); img.Fill(Ux.Light); var tex = ImageTexture.CreateFromImage(img); foreach (var k in new[] { "grabber", "grabber_highlight", "grabber_disabled" }) s.AddThemeIconOverride(k, tex);
    }

    /// <summary>The price lists heard of stations in other systems, nearest star first: per system, how far and how old the news is and who brought it, and for each good the best prices heard there against this counter's.</summary>
    public void MarketNews(bool pocket) => Term("news", "Market", () =>
    {
        var st = W.Econ.St(Sid); var list = Kept(HubBits.Scroll(_body, 8, true), "news");
        var far = W.Prices.Where(x => StarSystem.SystemOf(x.Key) is var k && k != "" && k != W.SysHere && W.Site(x.Key) != null).GroupBy(x => StarSystem.SystemOf(x.Key)).OrderBy(g => W.StarOf(g.Key).Ly.Length).ToList();
        if (far.Count == 0) { Ux.Text(list, "Nothing heard from any other system yet.", 16, Ux.Muted); return; }
        foreach (var sys in far)
        {
            var star = W.StarOf(sys.Key); var newest = sys.Max(x => x.Value.At); var route = W.Mine(P) is { } sh ? JumpDrive.Route(W.Stars, sh.SysId, sys.Key, JumpDrive.Mass(sh), sh.JumpFewest, sh.Drive, sh.FuelMax, sh.Fuel, sh.JumpBurn) : null;
            var by = sys.Select(x => x.Value.Via).Distinct().ToList(); var ships = by.Where(v => v != "" && v != "a pilot").OrderBy(v => v).ToList(); if (by.Contains("") || by.Contains("a pilot")) ships.Add("pilots");
            HubBits.Gap(list, 6); var h = Ux.Row(list, 14); Ux.Caps(h, star.Name, 16, Ux.Strong, 0.06f);
            Ux.Text(h, $"{W.StarOf(W.SysHere).To(star):0.0} ly{(route != null ? $" · {route.Count} jump{(route.Count == 1 ? "" : "s")} · about {route.Sum(l => l.Fuel):0} fuel" : "")}", 15, Ux.Muted); Ux.Spring(h);
            Ux.Text(h, $"{Ux.Ago(W.Now - newest)} · brought by {(ships.Count > 1 ? string.Join(", ", ships.Take(ships.Count - 1)) + " and " + ships[^1] : ships.FirstOrDefault() ?? "pilots")}", 14, Ux.Faint);
            var hd = Cols(list, 4); foreach (var (t, w) in new[] { ("", 34), ("Goods", 0), ("Here buy", 90), ("Here sell", 90), ("There buy", 90), ("There sell", 90), ("Where", 330) }) { var l = Ux.Caps(hd, t, 9, Ux.Faint, 0.14f); Fix(l, w); if (t == "Where") l.HorizontalAlignment = HorizontalAlignment.Left; } Ux.Rule(list);
            foreach (var g in st.Target.Keys.Where(g => Items.Get(g).Freight).OrderBy(Name))
            {
                var sell = sys.Where(x => x.Value.Bid(g) > 0).OrderByDescending(x => x.Value.Bid(g)).FirstOrDefault(); var buy = sys.Where(x => x.Value.Stock(g) > 0).OrderBy(x => x.Value.Ask(g)).FirstOrDefault(); if (sell.Value == null && buy.Value == null) continue;
                int ask = st.Ask(g), bid = st.Bid(g), tb = buy.Value?.Ask(g) ?? 0, ts = sell.Value?.Bid(g) ?? 0; var r = Cols(list, 0); string id = g;
                var ic = Draw_(r, 26, 26, x => SlotView.Item(x, id, 1, new(0, 0, 26, 26)), false); ic.CustomMinimumSize = new(34, 26); ic.SizeFlagsVertical = SizeFlags.ShrinkCenter; Fix(Ux.Text(r, Name(g), 15, TermBits.Row), 0);
                Fix(Ux.Text(r, ask.ToString(), 15, ts > ask ? Ux.Good : TermBits.Row), 90); Fix(Ux.Text(r, bid > 0 ? bid.ToString() : "", 15, tb > 0 && tb < bid ? Ux.Good : TermBits.Row), 90); Fix(Ux.Text(r, tb > 0 ? tb.ToString() : "", 15, TermBits.Row), 90); Fix(Ux.Text(r, ts > 0 ? ts.ToString() : "", 15, ts > ask ? Ux.Good : TermBits.Row), 90);
                var wl = TermBits.Trim(Ux.Text(r, string.Join(", ", new[] { buy.Key, sell.Key }.Where(x => x != null).Distinct().Select(x => $"{W.Site(x!)!.Name} ({Ux.Ago(W.Now - W.Prices[x!].At)})")), 13, Ux.Muted)); wl.SizeFlagsHorizontal = SizeFlags.Fill; wl.CustomMinimumSize = new(330, 0);
            }
        }
    }, () => (int)(W.Now / 60) + "|" + W.Prices.Count, MarketTabs(pocket, 1), r => MarketGauge(r, pocket));
}
