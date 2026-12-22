namespace ColdBlack.Sim;

/// <summary>Worked-out rock clusters and stripped wrecks give way to new ones, and there are more of both when more people are playing. Each slot only stores how many times it has been replaced; the rest comes from the seed again.</summary>
public partial class World
{
    /// <summary>Slot, such as "wk0", to the number of times it has been replaced. Slots beyond the first three appear here when they open.</summary>
    public Dictionary<string, int> Turns = new(); double _nextRenew;
    const double Nearby = 60000; public const int MostSlots = 24;
    static string LocalId(string slot, int turn) => turn == 0 ? slot : $"{slot}-{turn}";
    /// <summary>Slot and turn of a site: "home/wk0-2" is the third wreck in slot wk0.</summary>
    public static (string slot, int turn) SlotOf(string id) { var l = StarSystem.Local(id); int d = l.IndexOf('-'); return d < 0 ? (l, 0) : (l[..d], int.Parse(l[(d + 1)..])); }
    /// <summary>How many clusters, and how many wrecks, there should be something left in.</summary>
    public int SlotsWanted => Math.Min(MostSlots, 3 + Players.Count(p => p.Online) / 4);

    /// <summary>Rebuilds the list of the current system's sites from the saved turns (<see cref="TurnsHere"/>).</summary>
    void Replace()
    {
        foreach (var (slot, turn) in TurnsHere().OrderBy(t => t.slot[..2], StringComparer.Ordinal).ThenBy(t => int.Parse(t.slot[2..])))
        {
            var s = Sys.Wander(slot[..2], int.Parse(slot[2..]), turn, LocalId(slot, turn)); int i = Sys.Sites.FindIndex(x => SlotOf(x.Id).slot == slot); if (i >= 0) Sys.Sites[i] = s; else Sys.Sites.Add(s);
        }
        Replant(); _targets = null;
    }
    bool Spent(SiteDef s) { if (s.Def == "wreck") return WreckAt(s.Id) is { } w && Picked(w); double all = 0, left = 0; foreach (var f in DefOf(s).Fixtures) if (f.Kind == Fx.Ore) { all += OreMax(f); left += TopLeft(s.Id, f); } return left < all * 0.12; }
    bool InUse(SiteDef s) { if (RigsAt(s.Id).Count > 0 || Players.Any(p => p.Jobs.Any(c => c.Site == s.Id))) return true; var at = SiteNow[s.Id].pos; return People.Any(p => p.Frame == s.Id) || Ships.Any(x => !x.Destroyed && x.SysId == SysHere && !Unclaimed(x) && (x.Dock == DockState.Free && (x.Pos - at).Length < Nearby)); }
    /// <summary>Once a minute: in every system somebody is in, spent sites give way to new ones (<see cref="RenewHere"/>).</summary>
    void Renew() { if (Now < _nextRenew) return; _nextRenew = Now + 60; Each(RenewHere); }
    void RenewHere()
    {
        int want = SlotsWanted;
        foreach (var kind in new[] { "wk", "fd" })
        {
            var here = Sys.Sites.Where(s => s.Def == (kind == "wk" ? "wreck" : "field") && !IsFind(s.Id)).ToList(); int good = 0; foreach (var s in here) { if (!Spent(s)) { good++; continue; } if (RigsAt(s.Id).Count > 0) continue; if (!InUse(s)) Turn(s); good++; }   // somebody still there will leave soon; machines may stand for ever
            if (good < Sys.Wanted(kind, want) && here.Count < MostSlots) { var slot = kind + here.Count; Turns[TurnKey(slot)] = 0; var s = Sys.Wander(kind, here.Count, 0, slot); Sys.Sites.Add(s); Open(s); }
        }
    }
    void Open(SiteDef s) { SiteNow[s.Id] = SiteAt(s, Now); if (s.Def == "wreck") { Wrecks.Add(NewWreck(s)); Occupy(s); } _targets = null; }
    /// <summary>Takes a site away with everything recorded about it, and puts the next one in its slot.</summary>
    void Turn(SiteDef old)
    {
        var (slot, turn) = SlotOf(old.Id); int i = Sys.Sites.IndexOf(old); Turns[TurnKey(slot)] = turn + 1; var s = Sys.Wander(slot[..2], int.Parse(slot[2..]), turn + 1, LocalId(slot, turn + 1)); Sys.Sites[i] = s;
        foreach (var k in Mined.Keys.Where(k => k.StartsWith(old.Id + "ore")).ToList()) Mined.Remove(k); Wrecks.RemoveAll(w => w.Id == old.Id); Raiders.RemoveAll(r => r.Site == old.Id); Ships.RemoveAll(x => x.Owner == Squat + old.Id); Drops.RemoveAll(d => d.Frame == old.Id); _nDrops = -1; Charted.Remove(old.Id); Fields.Remove(old.Id); SiteNow.Remove(old.Id);
        foreach (var x in Ships) if (x.Target == old.Id) { x.Target = ""; if (x.Autopilot > 0) { x.Autopilot = 0; x.Throttle = 0; } } foreach (var st in Econ.Stations) st.Board.RemoveAll(c => c.Site == old.Id); Open(s);
    }
}
