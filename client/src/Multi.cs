using Godot; using ColdBlack.Net; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The pages for playing with others: finding a game, opening one's own, who is here, and talking.</summary>
public partial class Ui
{
    LineEdit _say = null!; Finder? _find; VBoxContainer? _games; float _ask; string _shown = "", _addr = ""; static readonly Color Soft = new("a9a596");
    void InitMulti()
    {
        _say = new LineEdit { Visible = false, MaxLength = World.MaxChat, PlaceholderText = "Say something to everybody here" }; AddChild(_say); _say.SetAnchorsPreset(LayoutPreset.BottomLeft); _say.OffsetLeft = 28; _say.OffsetRight = 640; _say.OffsetTop = -228; _say.OffsetBottom = -190; _say.AddThemeFontOverride("font", Type.Text); _say.AddThemeFontSizeOverride("font_size", 18); _say.AddThemeColorOverride("font_color", Ink); _say.TextSubmitted += t => { SendSay(t); Close(); };
    }
    public void Chat() { Current = "chat"; _sayToSyn = false; _say.PlaceholderText = "Say something to everybody here"; _say.Text = ""; _say.Visible = true; _say.CallDeferred(Control.MethodName.GrabFocus); }
    void MultiProcess(float dt)
    {
        if (Current == "multi")
        {
            _find ??= new(); _find.Poll(); if ((_ask -= dt) < 0) { _ask = 2; _find.Ask(); foreach (var s in M.Set.Servers) _find.Ask(s.Address); } var now = string.Join("|", _find.Games.Values.Select(g => $"{g.Address}{g.Name}{g.Players}{g.Ping / 20}")); if (now != _shown && _games != null && IsInstanceValid(_games)) { _shown = now; Games(); }
        }
        else if (_find != null) { _find.Dispose(); _find = null; _shown = ""; _ask = 0; }
        if (Current == "joining" && _res2 != null && IsInstanceValid(_res2)) _res2.Text = M.Join?.R?.Stage switch { null => "Looking for the server", Replica.Step.Loading => "Loading the world", _ => "Joining" }; if (Current == "joining" && M.Curtain.On && M.W == null) { var r = M.Join?.R; M.Curtain.Step(r?.Stage switch { null => "Looking for the server", Replica.Step.Loading => $"Loading the world, {r.BytesIn / 1024:#,0} KB", _ => "Joining" }, r == null ? 0.08f : r.Stage == Replica.Step.Loading ? 0.25f : 0.45f); }
    }
    Label? _res2;
    LineEdit Field(Container r, string label, string v, Action<string> a, float w = 320, int max = 60, bool secret = false) { if (label != "") L(r, label, Soft, 16, false, 150); var l = new LineEdit { Text = v, CustomMinimumSize = new(w, 0), MaxLength = max, Secret = secret }; l.AddThemeFontOverride("font", Type.Menu); l.AddThemeFontSizeOverride("font_size", 20); l.TextChanged += t => a(t); r.AddChild(l); return l; }
    Button Line(string t, Action a) { var b = B(_body, t, a); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; return b; }
    void Space(float h) => _body.AddChild(new Control { CustomMinimumSize = new(0, h) });

    // ---- finding a game
    void Multi()
    {
        if (M.Set.Name == "") M.Set.Name = "Hauler"; Show("multi", "Multiplayer", 860, 0, () =>
        {
            Field(Row(), "Your name", M.Set.Name, t => M.Set.Name = t, 320, 24); Space(4); var r = Row(); var a = Field(r, "Address", _addr, t => _addr = t); a.PlaceholderText = "example.net or 10.0.0.5"; a.TextSubmitted += _ => Connect(_addr); B(r, "Connect", () => Connect(_addr)); Space(14);
            L(_body, "Games on this network and servers you have played on", Ink, 18); _games = new VBoxContainer(); _games.AddThemeConstantOverride("separation", 10); _body.AddChild(_games); Games(); Space(10); Para(_body, "To let others into a game of your own, load it, press ESC and choose Open to other players.", Soft); B((Container)_foot, "Back", () => { M.Set.Apply(M); MainMenu(); });
        });
    }
    void Games()
    {
        var p = _games!; foreach (var c in p.GetChildren()) { p.RemoveChild(c); c.QueueFree(); } var live = _find?.Games.Values.OrderBy(g => g.Ping).ToList() ?? new(); var off = M.Set.Servers.Where(s => live.All(g => g.Address != s.Address)).ToList(); if (live.Count + off.Count == 0) { L(p, "None found so far", Soft, 15); return; }
        void One(string name, string info, string address, bool on, bool known) { var r = Row(p); var v = new VBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill }; v.AddThemeConstantOverride("separation", -2); r.AddChild(v); var b = B(v, name, () => Connect(address), on); b.AddThemeFontOverride("font", Type.MenuHead); b.AddThemeFontSizeOverride("font_size", 25); b.SizeFlagsHorizontal = SizeFlags.ShrinkBegin; L(v, info, Soft, 14); if (known) B(r, "Forget", () => { M.Set.Servers.RemoveAll(s => s.Address == address); M.Set.Apply(M); Games(); }).SizeFlagsVertical = SizeFlags.ShrinkCenter; }
        foreach (var g in live) { bool same = g.Version == Protocol.Version; One(g.Name == "" ? g.Address : g.Name, same ? $"{g.Address}, {g.Players} of {g.Max} players, {g.Ping} ms{(g.Password ? ", password needed" : "")}" : $"{g.Address}, runs {(g.Version < Protocol.Version ? "an older" : "a newer")} version of the game", g.Address, same, M.Set.Servers.Any(s => s.Address == g.Address)); } foreach (var s in off) One(s.Name == "" ? s.Address : s.Name, $"{s.Address}, no answer", s.Address, true, true);
    }
    string _pass = ""; /// <summary>For the tester.</summary>
    public void Join_(string at, string pass) => Connect(at, pass);
    void Connect(string address, string pass = "", bool trust = false)
    {
        address = address.Trim(); if (address == "") return; M.Set.Apply(M); M.GiveUp(); M.JoinGame(address, pass, trust); Show("joining", "Connecting", 620, 0, () => { L(_body, address, Soft, 16); _res2 = L(_body, "Looking for the server", Ink, 18); B((Container)_foot, "Cancel", () => { M.Drop(); Multi(); }); }); M.Curtain.Begin("Joining " + address, () => { M.Drop(); M.Curtain.End(); Multi(); });
    }
    /// <summary>The line went dead during play. Main keeps trying; this says so.</summary>
    public void Rejoining() { M.ShowMenu(); Show("rejoining", "Connection lost", 760, 0, () => { Para(_body, "Trying to get you back in. The server knows you, so you return to where you were.", Ink, 17); L(_body, $"{M.Again:0} s before giving up", Soft, 15); B((Container)_foot, "Stop trying", () => { M.GiveUp(); Multi(); }); }, () => $"{M.Again:0}"); }
    /// <summary>Not connected, or not any more.</summary>
    public void Lost(string why)
    {
        M.ShowMenu(); var at = M.JoinAt; bool secret = why is "This server needs a password" or "Wrong password", other = why == "This is not the server that was at this address before"; if (secret) _pass = "";
        Show("lost", secret ? "Password" : "Not connected", 760, 0, () =>
        {
            Para(_body, why + ".", Ink, 17); if (secret) { Space(6); var r = Row(); var f = Field(r, "Password", "", t => _pass = t, 320, 60, true); f.TextSubmitted += _ => Connect(at, _pass); B(r, "Connect", () => Connect(at, _pass)); }
            else if (other) { Para(_body, "Its owner may have set it up again. If nobody told you so, somebody may be pretending to be that server.", Soft); Space(8); Line("Connect anyway", () => Connect(at, "", true)); } else { Space(8); Line("Try again", () => Connect(at, _pass)); } B((Container)_foot, "Back", Multi);
        });
    }

    // ---- opening one's own
    void HostPage()
    {
        var s = M.Set; if (M.Hosting)
        {
            Show("hosting", "Hosting", 860, 0, () =>
            {
                if (M.Srv == null) { Para(_body, "This game is closed to others.", Ink, 17); B((Container)_foot, "Back", Pause); return; } Para(_body, $"{M.Srv!.O.Name} is open{(s.HostPass != "" ? " to anybody with the password" : "")}. {W.People.Count()} of {M.Srv.O.MaxPlayers} players are here.", Ink, 17); Space(6); L(_body, "On this network, others can join at", Soft, 16); foreach (var a in Addresses()) L(_body, a + (M.Port == Protocol.Port ? "" : ":" + M.Port), Ink, 20);
                Para(_body, $"For people elsewhere, your router has to forward UDP port {M.Port} to this computer. They then use your public address.", Soft); Space(10); Line("Close it to others", () => { M.StopHosting(); HostPage(); }); B((Container)_foot, "Back", Pause);
            }, () => W.People.Count().ToString()); return;
        }
        string bad = ""; Show("host", "Open to other players", 860, 0, () =>
        {
            Field(Row(), "Name", s.HostName == "" ? $"{P.Name}'s game" : s.HostName, t => s.HostName = t, 320, 40); Field(Row(), "Password", s.HostPass, t => s.HostPass = t).PlaceholderText = "none"; Field(Row(), "Most players", s.HostMax.ToString(), t => s.HostMax = int.TryParse(t, out var n) ? Math.Clamp(n, 2, 100) : 8, 90, 3); Field(Row(), "Port", s.HostPort.ToString(), t => s.HostPort = int.TryParse(t, out var n) && n is > 0 and < 65536 ? n : Protocol.Port, 90, 5); Space(6);
            Tick(_body, "Show it to everybody on this network", s.HostShown, v => s.HostShown = v); Space(6); L(_body, "Other people's ships and machines", Soft, 16); foreach (var (m, t) in new[] { (Protection.PvE, "Only their owner and crew can use them"), (Protection.OfflineSafe, "Open to all while their owner is playing"), (Protection.PvP, "Open to all, always") }) { var b = Line(t, () => { W.Rules.Protect = m; Refill(); }); b.Icon = Box_(W.Rules.Protect == m); }
            if (W.Rules.Protect != Protection.PvE) { Space(6); L(_body, "Players' ships fighting one another", Soft, 16); Tick(_body, "Also in lawful space, with the law after them", W.Rules.LawfulPvP, v => W.Rules.LawfulPvP = v); Tick(_body, "New pilots are spared for their first two hours of play", W.Rules.Fresh > 0, v => W.Rules.Fresh = v ? 2 : 0); }
            Space(14); if (bad != "") L(_body, bad, Red, 16);
            Big("Start hosting", () => { s.Apply(M); bad = M.HostGame(); if (bad == "") HostPage(); else Refill(); }); B((Container)_foot, "Back", Pause);
        });
    }
    static IEnumerable<string> Addresses() { try { return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0).SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.Address.ToString()).DefaultIfEmpty("127.0.0.1").ToList(); } catch (Exception) { return new[] { "127.0.0.1" }; } }

    // ---- who is here
    List<Roster.Seat> Seats() => M.Remote ? M.Join!.R!.Roster.L : W.People.Select(p => new Roster.Seat { Id = p.Id, Name = p.Name, Admin = p.Admin, Ping = M.Srv?.Of(p.Id)?.Ping ?? 0 }).ToList();
    public void Players() => Show("players", M.Remote ? M.Join!.R!.ServerName : "Players", 820, 480, () =>
    {
        var l = Seats(); Para(_body, $"{(l.Count == 1 ? "Only you are" : l.Count + " people are")} here. Crew can fly your ship, use its hold and work your machines.", Dim); foreach (var s in l)
        {
            var r = Row(); var dot = new ColorRect { Color = Avatar.Colour(s.Id), CustomMinimumSize = new(7, 24), SizeFlagsVertical = SizeFlags.ShrinkCenter }; r.AddChild(dot); bool me = s.Id == P.Id; L(r, s.Name + (me ? " (you)" : "") + (s.Admin ? ", admin" : ""), me ? Amber : Ink, 17, true); L(r, me && !M.Remote ? "" : $"{s.Ping} ms", Dim, 14, false, 80); if (me) { L(r, "", null, 14, false, M.Hosting ? 300 : 130); continue; }
            bool crew = P.Crew.Contains(s.Id); B(r, crew ? "Remove from crew" : "Make crew", () => M.Send(new CCrew(s.Id, !crew)), true, 160); if (M.Srv is { } srv) { B(r, "Kick", () => { if (srv.Of(s.Id) is { } c) srv.Kick(c, "The host removed you"); }, true, 60); B(r, "Ban", () => Confirm("Ban this player?", $"{s.Name} cannot come back to games you host.", () => { if (srv.Of(s.Id) is { } c) { M.Set.Banned.Add(c.Key); M.Set.Apply(M); srv.Kick(c, "The host banned you"); } Players(); }, Players), true, 60); }
        }
        Done();
    }, () => string.Join("|", Seats().Select(s => $"{s.Id}{s.Name}{s.Admin}{s.Ping / 10}{P.Crew.Contains(s.Id)}")));
}
