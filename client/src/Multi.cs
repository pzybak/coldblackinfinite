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
    void Space(float h) => _body.AddChild(new Control { CustomMinimumSize = new(0, h) });


    // ---- finding a game
    void Multi()
    {
        if (M.Set.Name == "") M.Set.Name = "Hauler"; Show("multi", "Multiplayer", 0, 0, () =>
        {
            _esc = () => { M.Set.Apply(M); MainMenu(); }; Section(_body, "Multiplayer"); Ux.Space(_body, 6); var c = Ux.Col(_body, 0);
            Fld(SetRow(c, "Your name", "", 330, 12), "Hauler", M.Set.Name, t => M.Set.Name = t, 24);
            var ar = SetRow(c, "Address", "", 420, 12); Fld(ar, "example.net or 10.0.0.5", _addr, t => _addr = t).TextSubmitted += _ => Connect(_addr); Act(ar, "Connect", () => Connect(_addr), Ux.Kind.Grad, true, false);
            Ux.Space(_body, 28); Section(_body, "Games on this network and servers you have played on"); Ux.Space(_body, 8); _games = Ux.Col(_body, 2); Games();
            Ux.Space(_body, 20); Ux.Para(_body, "To let others into a game of your own, load it, press ESC and choose Open to other players.", Ux.Sz.Small, Ux.Faint);
        });
    }
    void Games()
    {
        var p = _games!; foreach (var c in p.GetChildren()) { p.RemoveChild(c); c.QueueFree(); } var live = _find?.Games.Values.OrderBy(g => g.Ping).ToList() ?? new(); var off = M.Set.Servers.Where(s => live.All(g => g.Address != s.Address)).ToList(); if (live.Count + off.Count == 0) { Ux.Text(p, "None found so far", Ux.Sz.Note, Ux.Muted); return; }
        void One(string name, string info, string address, bool on, bool known) { var r = Ux.Row(p, 10); var b = Pick(r, name, false, () => Connect(address), info); b.Disabled = !on; if (known) Act(r, "Forget", () => { M.Set.Servers.RemoveAll(s => s.Address == address); M.Set.Apply(M); Games(); }, Ux.Kind.Ghost, true, false).SizeFlagsVertical = SizeFlags.ShrinkCenter; }
        foreach (var g in live) { bool same = g.Version == Protocol.Version; One(g.Name == "" ? g.Address : g.Name, same ? $"{g.Address} · {g.Players} of {g.Max} players · {g.Ping} ms{(g.Password ? " · password needed" : "")}" : $"{g.Address} · runs {(g.Version < Protocol.Version ? "an older" : "a newer")} version of the game", g.Address, same, M.Set.Servers.Any(s => s.Address == g.Address)); } foreach (var s in off) One(s.Name == "" ? s.Address : s.Name, $"{s.Address} · no answer", s.Address, true, true);
    }
    string _pass = ""; /// <summary>For the tester.</summary>
    public void Join_(string at, string pass) => Connect(at, pass);
    void Connect(string address, string pass = "", bool trust = false)
    {
        address = address.Trim(); if (address == "") return; M.Set.Apply(M); M.GiveUp(); M.JoinGame(address, pass, trust); void Stop() { M.Drop(); Multi(); }
        Show("joining", "Connecting", 0, 0, () => { _esc = Stop; Section(_body, "Connecting"); Ux.Space(_body, 14); Ux.Text(_body, address, Ux.Sz.Text, Ux.Muted); _res2 = Ux.Text(_body, "Looking for the server", Ux.Sz.Name, Ux.Strong); Ux.Space(_body, 20); Act(Ux.Row(_body), "Cancel", Stop, Ux.Kind.Secondary, true, false); }); M.Curtain.Begin("Joining " + address, () => { M.Drop(); M.Curtain.End(); Multi(); });
    }
    /// <summary>The line went dead during play. Main keeps trying; this says so.</summary>
    public void Rejoining()
    {
        M.ShowMenu(); void Stop() { M.GiveUp(); Multi(); }
        Show("rejoining", "Connection lost", 0, 0, () => { _esc = Stop; Section(_body, "Connection lost"); Ux.Space(_body, 14); Ux.Para(_body, "Trying to get you back in. The server knows you, so you return to where you were.", Ux.Sz.Row, Ux.Body2); Ux.Text(_body, $"{M.Again:0} s before giving up", Ux.Sz.Note, Ux.Muted); Ux.Space(_body, 20); Act(Ux.Row(_body), "Stop trying", Stop, Ux.Kind.Secondary, true, false); }, () => $"{M.Again:0}");
    }
    /// <summary>Not connected, or not any more.</summary>
    public void Lost(string why)
    {
        M.ShowMenu(); var at = M.JoinAt; bool secret = why is "This server needs a password" or "Wrong password", other = why == "This is not the server that was at this address before"; if (secret) _pass = "";
        Show("lost", secret ? "Password" : "Not connected", 0, 0, () =>
        {
            _esc = Multi; Section(_body, secret ? "Password" : "Not connected"); Ux.Space(_body, 14); Ux.Para(_body, why + ".", Ux.Sz.Row, Ux.Body2);
            if (secret) { Ux.Space(_body, 6); var r = SetRow(Ux.Col(_body, 0), "Password", "", 420, 12); var f = Fld(r, "", "", t => _pass = t, 60, 0, true); f.TextSubmitted += _ => Connect(at, _pass); Act(r, "Connect", () => Connect(at, _pass), Ux.Kind.Grad, true, false); f.CallDeferred(Control.MethodName.GrabFocus); }
            else if (other) { Ux.Para(_body, "Its owner may have set it up again. If nobody told you so, somebody may be pretending to be that server.", Ux.Sz.Note, Ux.Muted); Ux.Space(_body, 20); Act(Ux.Row(_body), "Connect anyway", () => Connect(at, "", true), Ux.Kind.Secondary, true, false); }
            else { Ux.Space(_body, 20); Act(Ux.Row(_body), "Try again", () => Connect(at, _pass), Ux.Kind.Secondary, true, false); }
        });
    }

    // ---- opening one's own
    /// <summary>Open to other players: the options, then Start hosting; once open, where others join and a way to close it.</summary>
    void HostPage()
    {
        var s = M.Set; if (M.Hosting)
        {
            Show("hosting", "Hosting", 0, 0, () =>
            {
                _esc = Pause; Section(_body, "Hosting"); Ux.Space(_body, 14); if (M.Srv == null) { Ux.Para(_body, "This game is closed to others.", Ux.Sz.Row, Ux.Body2); return; }
                Ux.Para(_body, $"{M.Srv!.O.Name} is open{(s.HostPass != "" ? " to anybody with the password" : "")}. {W.People.Count()} of {M.Srv.O.MaxPlayers} players are here.", Ux.Sz.Row, Ux.Body2);
                Ux.Space(_body, 24); Section(_body, "On this network, others can join at"); Ux.Space(_body, 6); foreach (var a in Addresses()) Ux.Text(_body, a + (M.Port == Protocol.Port ? "" : ":" + M.Port), 20, Ux.Strong, 600);
                Ux.Space(_body, 16); Ux.Para(_body, $"For people elsewhere, your router has to forward UDP port {M.Port} to this computer. They then use your public address.", Ux.Sz.Note, Ux.Muted);
                Act((Container)_foot, "Close it to others", () => { M.StopHosting(); HostPage(); }, Ux.Kind.Danger);
            }, () => W.People.Count().ToString()); return;
        }
        string bad = ""; Show("host", "Open to other players", 0, 0, () =>
        {
            _esc = Pause; Section(_body, "Open to other players"); Ux.Space(_body, 6); var c = Ux.Col(_body, 0); var r = W.Rules;
            Fld(SetRow(c, "Name", "", 330, 12), "", s.HostName == "" ? $"{P.Name}'s game" : s.HostName, t => s.HostName = t, 40); Fld(SetRow(c, "Password", "", 330, 12), "None", s.HostPass, t => s.HostPass = t);
            int[] most = { 2, 4, 8, 16 }; Seg(SetRow(c, "Most players", "", 330, 12), most.Select(n => n.ToString()).ToList(), Array.IndexOf(most, s.HostMax), i => s.HostMax = most[i], Ux.Sz.Chip); Sw(SetRow(c, "Show it on this network", "", 330, 12), s.HostShown, v => s.HostShown = v);
            var prot = new[] { Protection.PvE, Protection.OfflineSafe, Protection.PvP }; Seg(SetRow(c, "Other players' ships and machines", "", 420, 12), new[] { "Their crew", "Owner online", "Anyone" }, Array.IndexOf(prot, r.Protect), i => r.Protect = prot[i], Ux.Sz.Chip);
            var fr = SetRow(c, "Ships fighting one another", "", 420, 12); var fresh = Ux.Toggle((Container)((Container)fr.GetParent()).GetChild(0), "New pilots are spared for their first two hours", r.Fresh > 0, v => r.Fresh = v ? 2 : 0); fresh.W = 26; fresh.H = 14; fresh.AddThemeFontSizeOverride("font_size", 13); foreach (var k in new[] { "normal", "hover", "pressed", "focus", "hover_pressed" }) fresh.AddThemeStyleboxOverride(k, new StyleBoxEmpty { ContentMarginLeft = 34 }); foreach (var k in new[] { "font_color", "font_pressed_color", "font_focus_color", "font_hover_pressed_color" }) fresh.AddThemeColorOverride(k, Ux.Faint); fresh.AddThemeColorOverride("font_hover_color", Ux.Muted);
            Seg(fr, new[] { "Off", "Lawless space", "Everywhere" }, r.Protect == Protection.PvE ? 0 : r.LawfulPvP ? 2 : 1, i => { if (i == 0) r.Protect = Protection.PvE; else { if (r.Protect == Protection.PvE) r.Protect = Protection.OfflineSafe; r.LawfulPvP = i == 2; } }, Ux.Sz.Chip);
            Fld(SetRow(c, "Port", "", 330, 12), "", s.HostPort.ToString(), t => s.HostPort = int.TryParse(t, out var n) && n is > 0 and < 65536 ? n : Protocol.Port, 5, 120);
            if (bad != "") Ux.Text((Container)_foot, bad, Ux.Sz.Note, Ux.Bad); Act((Container)_foot, "Start hosting", () => { s.Apply(M); bad = M.HostGame(); if (bad == "") HostPage(); else Refill(); });
        });
    }
    static IEnumerable<string> Addresses() { try { return System.Net.NetworkInformation.NetworkInterface.GetAllNetworkInterfaces().Where(n => n.OperationalStatus == System.Net.NetworkInformation.OperationalStatus.Up && n.GetIPProperties().GatewayAddresses.Count > 0).SelectMany(n => n.GetIPProperties().UnicastAddresses).Where(a => a.Address.AddressFamily == System.Net.Sockets.AddressFamily.InterNetwork).Select(a => a.Address.ToString()).DefaultIfEmpty("127.0.0.1").ToList(); } catch (Exception) { return new[] { "127.0.0.1" }; } }

    // ---- who is here
    List<Roster.Seat> Seats() => M.Remote ? M.Join!.R!.Roster.L : W.People.Select(p => new Roster.Seat { Id = p.Id, Name = p.Name, Admin = p.Admin, Ping = M.Srv?.Of(p.Id)?.Ping ?? 0 }).ToList();
    /// <summary>Who is here, with their ping; crew is given or taken here, and the host can kick or ban.</summary>
    public void Players() => Show("players", M.Remote ? M.Join!.R!.ServerName : "Players", 0, 0, () =>
    {
        _esc = M.Paused ? Pause : Close; var l = Seats(); Section(_body, M.Remote ? M.Join!.R!.ServerName : "Players"); Ux.Space(_body, 10); Ux.Para(_body, $"{(l.Count == 1 ? "Only you are" : l.Count + " people are")} here. Crew can fly your ship, use its hold and work your machines.", Ux.Sz.Note, Ux.Muted); Ux.Space(_body, 8); var c = Ux.Col(_body, 0);
        foreach (var s in l)
        {
            var pc = new PanelContainer(); pc.AddThemeStyleboxOverride("panel", new StyleBoxFlat { BgColor = Colors.Transparent, BorderColor = Ux.Soft, BorderWidthBottom = 1, ContentMarginTop = 10, ContentMarginBottom = 10 }); c.AddChild(pc); var r = Ux.Row(pc, 12);
            r.AddChild(new ColorRect { Color = Avatar.Colour(s.Id), CustomMinimumSize = new(4, 22), SizeFlagsVertical = SizeFlags.ShrinkCenter, MouseFilter = MouseFilterEnum.Ignore }); bool me = s.Id == P.Id; Ux.Text(r, s.Name, Ux.Sz.Row, me ? Ux.Light : new Color("e1e7ee")); if (me) Ux.Chip(r, "You", Ux.Amber); if (s.Admin) Ux.Chip(r, "Admin", Ux.Info); Ux.Spring(r);
            if (!me || M.Remote) Ux.Text(r, $"{s.Ping} ms", Ux.Sz.Small, Ux.Muted); if (me) continue;
            bool crew = P.Crew.Contains(s.Id); Act(r, crew ? "Remove from crew" : "Make crew", () => M.Send(new CCrew(s.Id, !crew)), Ux.Kind.Secondary, true, false);
            if (M.Srv is { } srv) { Act(r, "Kick", () => { if (srv.Of(s.Id) is { } cl) srv.Kick(cl, "The host removed you"); }, Ux.Kind.Ghost, true, false); Act(r, "Ban", () => Confirm("Ban this player?", $"{s.Name} cannot come back to games you host.", () => { if (srv.Of(s.Id) is { } cl) { M.Set.Banned.Add(cl.Key); M.Set.Apply(M); srv.Kick(cl, "The host banned you"); } Players(); }, Players), Ux.Kind.Danger, true, false); }
        }
    }, () => string.Join("|", Seats().Select(s => $"{s.Id}{s.Name}{s.Admin}{s.Ping / 10}{P.Crew.Contains(s.Id)}")));
}
