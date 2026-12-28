using ColdBlack.Sim; using ColdBlack.Net; using System.Text.Json.Nodes;

/// <summary>How people look (<c>sim/Styles.cs</c>): within the rules and only with what they have, special pieces bought or earned and never lost, outfits, saves of any age, and other games told.</summary>
static class StyleTests
{
    static void Do(World w, Player p, CStyle c) { w.Submit(p.Id, c); for (int i = 0; i < 3; i++) w.Tick(); }
    static void Dock(World w, Ship s, string st) { s.Dock = DockState.Docked; s.DockedAt = st; s.Bay = w.FreeBays(st).First(); s.Pos = w.SiteNow[st].pos + w.BayOf(s).Ship; s.Rot = w.BayOf(s).Rot; s.Super = Sc.Off; foreach (var q in w.Players.Where(q => q.Frame == s.Id)) { q.Pos = w.BayOf(s).Out(q.Pos); q.Frame = st; } }
    static string Told(World w, Player p) => string.Join(" | ", w.Events.Where(e => e.Who == p.Id && e.Kind == "msg").Select(e => e.Text));
    static string With(Player p, Sty k, int n) { var s = p.Style.Copy(); s[k] = n; return Styles.Text(s); }

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("looks: every table fits, a made-up look is always allowed and free, and people differ", () =>
        {
            foreach (var k in Enum.GetValues<Sty>()) Is(Styles.Choices(k) >= 2 && Styles.Plain()[(int)k] < Styles.Choices(k), $"{k} has no choices"); foreach (var x in Styles.Special) Is(x.N < Styles.Names[x.Part].Length && x.Price > 0 == (x.Done == null) && x.Price > 0 == (x.Need == ""), $"{x.Key} is neither sold nor earned");
            var p = new Player(); Is(Styles.Check(p, p.Style) == null, "the plain look is refused"); var seen = new HashSet<string>(); for (ulong i = 0; i < 400; i++) { var s = Styles.Random(i); Is(Styles.Check(p, s) == null, $"look {i}: {Styles.Check(p, s)}"); seen.Add(Styles.Text(s)); Is(Styles.Parse(Styles.Text(s)) is { } b && b.Same(s), "the text form"); } Is(seen.Count > 390, $"only {seen.Count} looks of 400");
            var on = Enumerable.Range(0, 40).Select(i => "st" + i).ToList(); foreach (var x in Styles.Special.Where(x => x.Price > 0)) Is(on.Any(s => Styles.Sells(s, x)) && on.Any(s => !Styles.Sells(s, x)), $"{x.Key} is sold everywhere or nowhere");
        });
        T("looks: everybody on every station has a job with a wardrobe and a look within the rules, the same each time, and neighbours do not share a face", () =>
        {
            var bad = new List<string>(); foreach (var (type, d) in new[] { ("Exchange", StructureDef.Exchange), ("Refinery", StructureDef.Smelter), ("Foundry", StructureDef.Works), ("Agri-ring", StructureDef.Gardens), ("Habitat", StructureDef.Warren), ("Outpost", StructureDef.Outpost), ("City", StructureDef.Port) }) foreach (ulong seed in new ulong[] { 1, 77, 4242 })
            {
                var npc = d.Fixtures.Where(f => f.Kind == Fx.Npc).ToList(); var look = new Dictionary<int, Style>(); if (npc.Count == 0) bad.Add(d.Id + " has nobody");
                foreach (var f in npc)
                {
                    if (!Trades.Known(f.Name)) bad.Add($"{d.Id}: nobody knows what a {f.Name} wears"); int i = int.Parse(f.Id[3..]); var s = look[i] = Trades.Look(type, seed, i, f.Name); if (!s.Same(Trades.Look(type, seed, i, f.Name))) bad.Add($"{d.Id}: {f.Name} changes");
                    for (int k = 0; k < Styles.All; k++) if (s.N[k] < 0 || s.N[k] >= Styles.Choices((Sty)k)) bad.Add($"{d.Id}: {f.Name} has {(Sty)k} {s.N[k]}");
                }
                foreach (var (i, a) in look) foreach (var (j, b) in look) if (j > i && j - i < 12 && a[Sty.Head] == b[Sty.Head]) bad.Add($"{d.Id}: {i} and {j} have one face");
            }
            Is(bad.Count == 0, string.Join("; ", bad.Distinct().Take(6)));
        });
        T("looks: every station has an outfitter with room to stand before it, every ship a clothes locker, and both open", () =>
        {
            var bad = new List<string>(); foreach (var d in new[] { StructureDef.Exchange, StructureDef.Smelter, StructureDef.Works, StructureDef.Gardens, StructureDef.Warren, StructureDef.Outpost, StructureDef.Port })
            {
                var f = d.Fixtures.Single(f => f.Kind == Fx.Outfitter); var c = f.Box.Center; bool x = f.Face.X != 0; double deep = x ? f.Box.Size.X : f.Box.Size.Z; var at = c + f.Face * (deep / 2 + 0.6); var stand = Box.At(new(at.X, 1, at.Z), x ? 1.0 : 1.4, 1.8, x ? 1.4 : 1.0); if (!d.Rooms[f.Room].Box.Has(new(at.X, 1, at.Z))) bad.Add($"{d.Id}: its front is not in {d.Rooms[f.Room].Name}");
                static bool Hits(Box a, Box b) => a.Min.X < b.Max.X - 0.02 && b.Min.X < a.Max.X - 0.02 && a.Min.Y < b.Max.Y - 0.02 && b.Min.Y < a.Max.Y - 0.02 && a.Min.Z < b.Max.Z - 0.02 && b.Min.Z < a.Max.Z - 0.02;
                foreach (var s in d.Solids.Where(s => !s.Box.Equals(f.Box)).Select(s => s.Box).Concat(d.Doors.Select(q => q.Box)).Concat(d.Fixtures.Where(q => q != f).Select(q => q.Box))) if (Hits(s, f.Box) || Hits(s, stand)) bad.Add($"{d.Id}: {s.Min} to {s.Max} is in the way");
            }
            Is(bad.Count == 0, string.Join("\n", bad)); foreach (var d in new[] { StructureDef.Kestrel, StructureDef.Merlin, StructureDef.Pelican }) Is(d.Fixtures.Count(f => f.Kind == Fx.Wardrobe) == 1, d.Id + " has no clothes locker");
        });
        T("looks: set within the rules, even asleep; bad ones and pieces not owned are refused with the reason", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; Is(a.Style.Same(Styles.First(7, a.Id)), "a new player has no look of their own"); a.Asleep = true; Do(w, a, new("set", "", With(a, Sty.Head, 5))); Is(a.Style[Sty.Head] == 5, "asleep: could not choose"); a.Asleep = false;
            var was = Styles.Text(a.Style); foreach (var bad in new[] { "", "1,2|", With(a, Sty.Head, 12), With(a, Sty.Top, 4), With(a, Sty.Age, 101), was + "lower", was.Replace(",", ",-"), was + "AVERYLONGNAMEINDEED", new string('9', 500) }) { w.Events.Clear(); Do(w, a, new("set", "", bad)); Is(Styles.Text(a.Style) == was && Told(w, a) != "", $"took '{bad[..Math.Min(30, bad.Length)]}'"); }
        });
        T("looks: a piece is bought at an outfitter that has it, once, and outlives its owner; outfits are saved, worn, renamed and dropped", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; var x = Styles.Special.First(x => x.Price > 0 && x.Part == Sty.Top && Styles.Sells("home/st0", x)); a.Credits = 5000; Do(w, a, new("buy", x.Key)); Is(a.Owned.Count == 0 && a.Credits == 5000, "bought in space");
            var s = w.Ships.First(s => s.Owner == a.Id); Dock(w, s, "home/st0"); w.Tick(); var not = Styles.Special.First(x => x.Price > 0 && !Styles.Sells("home/st0", x)); Do(w, a, new("buy", not.Key)); Do(w, a, new("buy", "Top:9")); Is(a.Owned.Count == 0, "bought what is not sold here"); double bulk = a.Bulk();
            a.Credits = x.Price - 1; Do(w, a, new("buy", x.Key)); Is(a.Owned.Count == 0, "bought without the money"); a.Credits = 5000; Do(w, a, new("buy", x.Key)); Do(w, a, new("buy", x.Key)); Is(a.Owned.Contains(x.Key) && a.Credits == 5000 - x.Price && a.Bulk() == bulk, $"not bought once: {a.Credits}");
            Do(w, a, new("save", "", "Work")); Do(w, a, new("set", "", With(a, x.Part, x.N))); Do(w, a, new("save", "", "Shore leave")); Do(w, a, new("wear", N: 0)); Is(a.Style[Sty.Top] != x.N, "the first outfit is not on"); int head = a.Style[Sty.Head]; Do(w, a, new("wear", N: 1)); Is(a.Style[Sty.Top] == x.N && a.Style[Sty.Head] == head, "the second outfit is not on");
            Do(w, a, new("rename", "", "Best", 1)); Do(w, a, new("drop", N: 0)); Do(w, a, new("drop", N: 9)); Is(a.Outfits.Count == 1 && a.Outfits[0].Name == "Best", "outfits not renamed or dropped"); for (int i = 0; i < 20; i++) Do(w, a, new("save")); Is(a.Outfits.Count == Styles.MostOutfits, $"{a.Outfits.Count} outfits");
            var look = Styles.Text(a.Style); w.Kill(a, "test"); w.Submit(a.Id, new CRespawn()); for (int i = 0; i < 1200; i++) w.Tick(); Is(!a.Dead && a.Owned.Contains(x.Key) && Styles.Text(a.Style) == look, "lost on death"); var b = World.Load(w.Save()).Players[0]; Is(b.Owned.SetEquals(a.Owned) && Styles.Text(b.Style) == look && b.Outfits.Count == a.Outfits.Count, "not kept in the save");
        });
        T("looks: pieces are earned by what is done, and kept when a standing falls", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; void Sec() { for (int i = 0; i < 70; i++) w.Tick(); } Sec(); Is(a.Owned.Count == 0, "something for nothing: " + string.Join(" ", a.Owned)); a.Deeds["jobs"] = 10; a.Civic.Rep["Concord Authority"] = 90; Sec();
            Is(a.Owned.SetEquals(new[] { "Gear:4", "Top:9" }), "earned: " + string.Join(" ", a.Owned)); a.Civic.Rep["Concord Authority"] = -50; Sec(); Is(a.Owned.Contains("Top:9"), "taken away again");
        });
        T("looks: an old save's people are given one, and one from an older game is made whole", () =>
        {
            var w = World.Create(7, "Ada", false); var old = JsonNode.Parse(w.Save())!.AsObject(); old["Version"] = 6; var p = old["Players"]![0]!.AsObject(); foreach (var k in new[] { "Style", "Owned", "Outfits", "Deeds" }) p.Remove(k); var a = World.Load(old.ToJsonString()).Players[0]; Is(a.Style.Same(Styles.First(7, a.Id)) && a.Owned.Count == 0, "no look");
            var s = JsonNode.Parse(w.Save())!.AsObject(); s["Players"]![0]!["Style"]!["N"] = new JsonArray(1, 99, 3); a = World.Load(s.ToJsonString()).Players[0]; Is(a.Style.N.Length == Styles.All && a.Style.N[0] == 1 && a.Style.N[1] == 0 && a.Style.N[2] == 3, "not mended");
        });
        T("looks: other games are told how somebody looks, and when it changes", () =>
        {
            var n = new Lan(World.Empty(7, false)); var ra = n.Add("Ada"); var rb = n.Add("Bob"); n.Run(2); var a = n.S.W.Who(ra.Me)!; var b = n.S.W.Who(rb.Me)!; b.Frame = a.Frame; b.Pos = a.Pos + new D3(0.8, 0, 0); n.Run(2); Is(rb.W.Who(ra.Me)!.Style.Same(a.Style) && !a.Style.Same(b.Style), "Bob does not see Ada's look");
            ra.Send(new CStyle("set", "", With(ra.P, Sty.Hair, 6))); n.Run(2); Is(ra.P.Style[Sty.Hair] == 6 && rb.W.Who(ra.Me)!.Style[Sty.Hair] == 6 && rb.P.Style.Same(b.Style), "the change did not reach Bob");
        });
    }
}
