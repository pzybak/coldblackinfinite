namespace ColdBlack.Sim;

public partial class Wing
{
    /// <summary>A player's demand (<see cref="Kind"/> "player"): the player making it, whose ship is the wing's one ship. For police called by a bounty hunter, the hunter.</summary>
    public string By = "", Hunter = "";
}
public partial class Sighting { /* how many of the reports were players lying in wait or attacking */ public int Players; }

/// <summary>Players lying in wait, with the same hail the computer crews use: from the pilot seat or the sensor station, a demand to another player's ship within hail for credits or cargo out of the hatch, with the same countdown and the same answers (pay, dump, refuse).
/// It is a wing of one ship that nobody but its player flies: the hail shows on the mark's panel and sight as any crew's does, and what is paid goes to the player who asked. What happens after a refusal is the player's to decide.
/// In a lawful power's space a demand is extortion, booked like any crime; everywhere it is a report of piracy on the chart. Nothing here interdicts: supercruise is always the way out.</summary>
public partial class World
{
    // ---- tuning (first guesses for the balance pass)
    /// <summary>How near a player must be to make a demand, m, and how far apart the two ships may drift before the demand lapses.</summary>
    public const double DemandReach = 10000, DemandLapse = 30000;
    /// <summary>The least and the most a player may ask, cr.</summary>
    public const int DemandLeastP = 100, DemandMostP = 1000000;
    /// <summary>A refused or ignored demand stays open as a fight this long after the last hit, s.</summary>
    public const double HoldFight = 120;
    /// <summary>Extortion: a demand made in a lawful power's space. A fine and standing, before the power's multiplier; once a target every ten minutes.</summary>
    public const int ExtortFine = 2000; public const double ExtortRep = -20;

    /// <summary>A demand made, or called off ("let"), from the pilot seat or the sensor station: Id the ship hailed, N what is asked.</summary>
    void HoldCmd(Player p, CHail c)
    {
        var s = RoomOf(p).ship; if (s == null || s.Destroyed || !May(p, s.Owner) || !(p.Seated || OperatorOf(s) == p)) return;
        var mine = Wings.FirstOrDefault(g => g.Kind == "player" && g.Ships.Contains(s.Id));
        if (c.What == "let") { if (mine == null) return; if (Ship_(mine.Mark) is { } mk && mine.Stage == Wing.Hailing) foreach (var q in People) if ((q.Frame == mk.Id || q.Id == mk.Owner) && !q.Dead) Tell(q, $"{p.Name} has called off the demand"); EndHold(mine); Tell(p, "Demand called off"); return; }
        if (Ship_(c.Id) is not { } t || t == s || t.Destroyed || t.Ai != null || t.SysId != s.SysId || Who(t.Owner) is not { } v || v == p) { Tell(p, "Nobody there to hail"); return; }
        if (CrewOf(p, v.Id) || CrewOf(v, p.Id) || Mates(p.Id, v.Id)) { Tell(p, "Not your own crew or syndicate"); return; }
        if (!s.D("sensors").Powered) { Tell(p, "The sensors have no power"); return; }
        if (s.Dock != DockState.Free || s.Landed || s.Super != Sc.Off || s.Jumping > 0 || t.Dock != DockState.Free || t.Landed || t.Super == Sc.On || t.Jumping > 0 || (t.Pos - s.Pos).Length > DemandReach) { Tell(p, $"{t.Name} is not within hail: {DemandReach / 1000:0} km, both in ordinary flight"); return; }
        if (NoFight(p, v, t) is { } why) { Tell(p, why); return; }
        if (mine != null) { Tell(p, "One demand at a time. Call off the one open first"); return; } if (Wings.Any(g => g.Mark == t.Id && g.Open)) { Tell(p, $"Somebody is hailing {t.Name} already"); return; }
        if (c.N < DemandLeastP || c.N > DemandMostP) { Tell(p, $"Ask {Cr(DemandLeastP)} to {Cr(DemandMostP)} cr"); return; } if (Recent(p.Id + "dem" + t.Id, 20)) { Tell(p, "Give them a moment"); return; }
        var g = new Wing { Id = $"w{_nextWing++}", Kind = "player", By = p.Id, Name = p.Name, Sys = s.SysId, Mark = t.Id, Born = Now, Demand = Math.Max(DemandLeastP, Round(c.N)), Credits = true, Size = 1, Due = Now + PirateWait, Charging = t.Super != Sc.Off, R = new Rng(Rng.Hash(Seed, $"hold{_nextWing}")) };
        g.Ships.Add(s.Id); Wings.Add(g); Stage(g, Wing.Hailing); Hailers(g, new() { s }, t); p.Fresh = 0;
        Call(g, $"Cut your drive and listen. Put {Cr(g.Demand)} credits' worth of cargo out of the cargo hatch, or send the credits across, and you fly on. {PirateWait:0} seconds.");
        Tell(p, $"Demand sent to {v.Name}'s {t.Name}: {Cr(g.Demand)} cr in cargo or credits, {PirateWait:0} seconds"); Seen(t.SysId, "pirate", true);
        var (f, where, speaker) = SpaceLaw(t); if (f != "" && WarrantOn(v, f) == null && !Recent(p.Id + "extort" + t.Id, 600)) Book(p, f, where, speaker, $"demanding cargo from {v.Name}'s ship {t.Name}", ExtortFine, ExtortRep);
    }
    /// <summary>A player's demand, ten times a second: it lapses if either ship is gone or they drift apart; running counts as refusing; the time running out leaves it to the player; after a refusal it stays a fight while the shooting goes on.</summary>
    void Holdup(Wing g)
    {
        var me = Flying(g).FirstOrDefault(); var mark = Ship_(g.Mark); var by = Who(g.By);
        if (me == null || by == null || me.SysId != g.Sys || me.Super == Sc.On || me.Dock != DockState.Free || me.Jumping > 0) { if (g.Stage == Wing.Hailing) Lapsed(g, "has gone"); EndHold(g); return; }
        if (mark == null || mark.Destroyed || mark.SysId != g.Sys || mark.Jumping >= 2 || mark.Dock != DockState.Free || (mark.Pos - me.Pos).Length > DemandLapse) { Tell(by, $"{mark?.Name ?? "The ship you hailed"} is out of hail"); EndHold(g); return; }
        switch (g.Stage)
        {
            case Wing.Hailing:
                Hailers(g, new() { me }, mark);
                if (mark.Super != Sc.Off && (!g.Charging || g.T > HailGrace)) { Turned(g, me, $"{mark.Name} is charging her supercruise drive: running"); break; }
                if (Now >= g.Due) Turned(g, me, $"Time's up: {mark.Name} has neither paid nor put cargo out");
                break;
            case Wing.Fight: me.Foe = mark.Id; me.Stance = Stances.Hostile; if (g.T > HoldFight && Now - me.Aggro > HoldFight) EndHold(g); break;
            case Wing.Scoop: { var pod = FindAt(g.Pod); if (pod != null) me.Target = pod.Id; Tell(by, pod != null ? $"{mark.Name} put cargo out of the hatch: {pod.Qty} crates drifting, {KmTo(me, pod)} off. Your target" : $"{mark.Name} put cargo out"); EndHold(g); break; }
            default: EndHold(g); break;
        }
    }
    string KmTo(Ship s, Find f) => SiteNow.TryGetValue(f.Id, out var at) ? $"{(at.pos - s.Pos).Length / 1000:0.0} km" : "near";
    /// <summary>The demand refused, ignored or run from: what happens next is the player's call. Their ship reads hostile to the mark.</summary>
    void Turned(Wing g, Ship me, string why)
    {
        Unhail(new() { me }); Stage(g, Wing.Fight); me.Foe = g.Mark; me.Stance = Stances.Hostile; if (Who(g.By) is { } by) Tell(by, why + ". What now is up to you");
        if (Ship_(g.Mark) is { } m) foreach (var q in People) if ((q.Frame == m.Id || q.Id == m.Owner) && !q.Dead) Tell(q, $"The hail from {g.Name} is closed. They may open fire");
    }
    /// <summary>The hailing ship has gone: the mark is told.</summary>
    void Lapsed(Wing g, string what) { if (Ship_(g.Mark) is { } m) foreach (var q in People) if ((q.Frame == m.Id || q.Id == m.Owner) && !q.Dead) Tell(q, $"{g.Name} {what}. The hail is closed"); }
    /// <summary>A player's demand is over: the wing goes, and their ship stops carrying the hail.</summary>
    void EndHold(Wing g)
    {
        foreach (var id in g.Ships) if (Ship_(id) is { } s) { s.Demand = 0; s.Due = 0; s.TakesCredits = false; if (s.Foe == g.Mark && (s.Stance != Stances.Hostile || Now - s.Aggro > AggroFor)) { s.Foe = ""; s.Stance = Stances.None; } }
        Wings.Remove(g);
    }
    /// <summary>The mark sent the credits across: they go to the player who asked.</summary>
    void PaidOver(Wing g, Ship s, Player payer, int ask)
    {
        if (Who(g.By) is { } by) { by.Credits += ask; Event("cash", by.Id, 1); Tell(by, $"{payer.Name} sent {Cr(ask)} cr across from {s.Name}"); }
        Tell(payer, $"Sent {Cr(ask)} cr to {g.Name}"); EndHold(g);
    }

    // ================================================================== players' ships hitting one another
    /// <summary>A player's ship has hit another player's, where that is allowed: the shooter's new pilot's protection ends, her sensors read hostile to the ship she hit, a demand between them is a fight now, and the chart has a report of piracy.</summary>
    void Clash(string by, Ship from, Ship t)
    {
        if (Mirror || Who(by) is not { } a || Who(t.Owner) is not { } v || a == v || from.Ai != null) return;
        a.Fresh = 0; from.Foe = t.Id; from.Stance = Stances.Hostile; from.Aggro = Now;
        foreach (var g in Wings) if (g.Kind == "player" && g.Stage == Wing.Hailing && (g.Mark == t.Id && g.Ships.Contains(from.Id) || g.Mark == from.Id && g.Ships.Contains(t.Id)) && Flying(g).FirstOrDefault() is { } me) { Turned(g, me, g.Mark == t.Id ? $"You opened fire on {t.Name}" : $"{from.Name} opened fire on you"); break; }
        if (!Recent(a.Id + "seen" + t.SysId, 600) && !a.Crew.Contains(v.Id) && !v.Crew.Contains(a.Id)) Seen(t.SysId, "pirate", true);
    }
}
