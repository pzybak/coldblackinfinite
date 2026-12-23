using ColdBlack.Sim; using ColdBlack.Net; using System.Text.Json.Nodes;

/// <summary>Syndicate emblems (<c>sim/Emblems.cs</c>) and chat (<c>sim/Comms.cs</c>): an emblem for every new syndicate, set only by whom the owner allows and only within the rules, kept in saves (an old save's syndicates given one) and told to every game;
/// direct messages to players online only; and no chat of any kind kept in a save or sent to a game that joins later.</summary>
static class CommsTests
{
    static void Run(World w, double sec) { for (int i = 0; i < sec * 60; i++) w.Tick(); }
    static Player Add(World w, string name) { var p = w.Join(name); w.Connect(p, true); return p; }
    static void Do(World w, Player p, CSyn c) { w.Submit(p.Id, c); Run(w, 0.05); }
    static string Told(World w, Player p) => string.Join(" | ", w.Events.Where(e => e.Who == p.Id && e.Kind == "msg").Select(e => e.Text));

    public static void All(Action<string, Action> T, Action<bool, string> Is)
    {
        T("emblems: a new syndicate has one from its name; the owner sets it, a member only if the setting lets them; bad emblems refused with the reason", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; var b = Add(w, "Bob"); Do(w, a, new("found", "", "Iron Wake")); var y = w.SynOf(a.Id)!; Do(w, a, new("invite", b.Id)); Do(w, b, new("accept", y.Id));
            Is(Emblems.Check(y.Emblem) == null && y.Emblem.Layers.Count == 3 && Emblems.Text(y.Emblem) == Emblems.Text(Emblems.Default("Iron Wake")), "no default emblem: " + Emblems.Text(y.Emblem));
            Is(Emblems.Text(Emblems.Default("Iron Wake")) != Emblems.Text(Emblems.Default("Red Comet")) || Emblems.Text(Emblems.Default("Iron Wake")) != Emblems.Text(Emblems.Default("Blue Gull")), "every name gets the same emblem");
            const string mine = "shield,3,0,0,100,0,0;shieldrim,5,0,0,100,0,0;chevrons,5,0,12,46,0,0;star,0,0,-40,22,0,1"; w.Events.Clear(); Do(w, b, new("emblem", "", mine)); Is(Emblems.Text(y.Emblem) != mine && Told(w, b).Contains("owner"), "a member changed it: " + Told(w, b));
            Do(w, a, new("emblem", "", mine)); Is(Emblems.Text(y.Emblem) == mine && y.Emblem.Layers[3].Mirror && !y.Emblem.Layers[3].Flip, "the owner could not: " + Emblems.Text(y.Emblem));
            Do(w, a, new("level", "", "emblem", Level.Members)); Do(w, b, new("emblem", "", "disc,9,0,0,100,0,0")); Is(y.Emblem.Layers.Count == 1 && y.Emblem.Layers[0].Shape == "disc", "a member let to could not");
            var bad = new[] { "", "nonsense", "blob,1,0,0,50,0,0", "star,12,0,0,50,0,0", "star,-1,0,0,50,0,0", "star,1,101,0,50,0,0", "star,1,0,0,0,0,0", "star,1,0,0,151,0,0", "star,1,0,0,50,360,0", "star,1,0,0,50,0", string.Join(";", Enumerable.Repeat("star,1,0,0,50,0,0", 13)), new string('x', 5000) };
            foreach (var t in bad) { w.Events.Clear(); Do(w, a, new("emblem", "", t)); Is(y.Emblem.Layers.Count == 1 && y.Emblem.Layers[0].Shape == "disc" && Told(w, a) != "", $"took a bad emblem {t[..Math.Min(40, t.Length)]}: {Told(w, a)}"); }
            Do(w, a, new("emblem", "", string.Join(";", Enumerable.Repeat("star,1,0,0,50,0,3", 12)))); Is(y.Emblem.Layers.Count == 12, "twelve layers refused");
            var e = Emblems.Parse(mine)!; Is(Emblems.Text(e) == mine && Emblems.Shapes.Count(s => s.Base) >= 3 && Emblems.Shapes.Count(s => !s.Base) >= 12 && Emblems.Palette.Length == 12, "the text form or the library");
        });
        T("emblems: kept in a save, given to an old save's syndicates, and told to every game with a member online", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; Do(w, a, new("found", "", "Iron Wake")); Do(w, a, new("emblem", "", "hexagon,4,0,0,100,0,0;bolt,6,0,0,40,30,2"));
            var w2 = World.Load(w.Save()); Is(Emblems.Text(w2.Syndicates[0].Emblem) == "hexagon,4,0,0,100,0,0;bolt,6,0,0,40,30,2", "the emblem was not saved");
            var old = JsonNode.Parse(w.Save())!.AsObject(); old["Version"] = 5; var y0 = old["Syndicates"]![0]!.AsObject(); y0.Remove("Emblem"); y0["Levels"]!.AsObject().Remove("emblem"); var w3 = World.Load(old.ToJsonString());
            Is(Emblems.Text(w3.Syndicates[0].Emblem) == Emblems.Text(Emblems.Default("Iron Wake")) && w3.Syndicates[0].Levels["emblem"] == Level.Owner, "an old save's syndicate was not given an emblem");
            var n = new Lan(World.Empty(7, false)); var ra = n.Add("Ada"); var rb = n.Add("Bob"); n.Run(2); ra.Send(new CSyn("found", "", "Iron Wake")); n.Run(2);
            var card = rb.W.SynCards().FirstOrDefault(); Is(card != null && card.Name == "Iron Wake" && card.Online.Contains(ra.Me) && Emblems.Text(card.Emblem) == Emblems.Text(Emblems.Default("Iron Wake")) && rb.W.SynCardOf(ra.Me) == card, "the emblem did not reach another game");
            ra.Send(new CSyn("emblem", "", "ring,7,0,0,100,0,0")); n.Run(2); Is(rb.W.SynCardOf(ra.Me) is { } c2 && Emblems.Text(c2.Emblem) == "ring,7,0,0,100,0,0" && Emblems.Text(ra.W.SynFor(ra.P).Syn!.Emblem) == "ring,7,0,0,100,0,0", "the change did not reach the games");
        });
        T("chat: direct messages reach only the one they are for, only online; no chat of any kind is kept in a save", () =>
        {
            var w = World.Create(7, "Ada", false); var a = w.Players[0]; var b = Add(w, "Bob"); var c = Add(w, "Cy"); Do(w, a, new("found", "", "Iron Wake")); Do(w, a, new("invite", b.Id)); Do(w, b, new("accept", w.SynOf(a.Id)!.Id)); w.Events.Clear();
            w.Submit(a.Id, new CTell(b.Id, "meet me at\nthe yard")); w.Tick(); var dm = w.Events.Where(e => e.Kind == "dm").ToList();
            Is(dm.Count == 2 && dm.Any(e => e.Who == b.Id && e.V == 0 && e.Text == $"{a.Id}\nAda\nmeet me atthe yard") && dm.Any(e => e.Who == a.Id && e.V == 1 && e.Text == $"{b.Id}\nBob\nmeet me atthe yard"), "the message: " + string.Join(" | ", dm.Select(e => $"{e.Who} {e.V} {e.Text}")));
            w.Connect(c, false); w.Events.Clear(); w.Submit(a.Id, new CTell(c.Id, "you there?")); w.Tick(); Is(!w.Events.Any(e => e.Kind == "dm") && Told(w, a).Contains("not on the server"), "to somebody offline: " + Told(w, a));
            w.Events.Clear(); w.Submit(a.Id, new CTell(a.Id, "me")); w.Submit(a.Id, new CTell("p99", "nobody")); w.Submit(a.Id, new CTell(b.Id, "   ")); w.Tick(); Is(!w.Events.Any(e => e.Kind == "dm"), "to oneself, nobody, or nothing");
            w.Submit(a.Id, new CSay("SECRET-GLOBAL")); w.Submit(a.Id, new CSyn("say", "", "SECRET-SYN")); w.Submit(b.Id, new CTell(a.Id, "SECRET-DIRECT")); w.Tick(); Is(w.Events.Count(e => e.Text.Contains("SECRET")) >= 5, "the chat was not said");
            var save = w.Save(); Is(!save.Contains("SECRET"), "chat kept in the save"); var w2 = World.Load(save); Is(w2.Events.Count == 0, "a loaded game starts with events");
        });
        T("chat over the network: direct messages reach only the one they are for, and a game that joins later hears nothing said before", () =>
        {
            var n = new Lan(World.Empty(7, false)); var ra = n.Add("Ada"); var rb = n.Add("Bob"); var rc = n.Add("Cy"); n.Run(2); var heard = new List<(string who, string kind, string t)>();
            void Listen(double s) { for (int i = 0; i < s * 20; i++) { n.Run(0.05); foreach (var (r, nm) in new[] { (ra, "a"), (rb, "b"), (rc, "c") }) { foreach (var e in r.W.Events.Where(e => e.Kind is "chat" or "dm")) heard.Add((nm, e.Kind, e.Text)); r.W.Events.Clear(); } } }
            ra.Send(new CTell(rb.Me, "just you")); ra.Send(new CSay("everybody")); Listen(1);
            Is(heard.Any(h => h.who == "b" && h.kind == "dm" && h.t.EndsWith("just you")) && heard.Any(h => h.who == "a" && h.kind == "dm") && !heard.Any(h => h.who == "c" && h.kind == "dm"), "direct: " + string.Join(" | ", heard));
            Is(heard.Count(h => h.kind == "chat" && h.t.EndsWith("everybody")) == 3, "global chat is not server-wide: " + string.Join(" | ", heard));
            var rd = n.Add("Dee"); n.Run(3); Is(!rd.W.Events.Any(e => e.Kind is "chat" or "dm"), "a late joiner was sent old chat: " + string.Join(" | ", rd.W.Events.Where(e => e.Kind is "chat" or "dm").Select(e => e.Text)));
        });
    }
}
