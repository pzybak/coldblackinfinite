namespace ColdBlack.Sim;

public partial class World
{
    /// <summary>Whether an address names a place or body in a system other than home that the system, as it is built now, does not have. Home is built the same way for ever and never loses a place.</summary>
    bool Vanished(string id) => id.IndexOf('/') > 0 && !(IsFind(id) && FindAt(id) != null) && StarSystem.SystemOf(id) is var sy && sy != StarSystem.Home && Stars.Get(sy) != null && Chart(sy) is { } c && c.BodyAt(id) == null && ChartSite(sy, id) == null;   /* a survey names a body, not a place */

    /// <summary>After a save is loaded: a system other than home is rebuilt from its seed by today's generator, which may build it differently from the one the save was made under. Whatever was left at a place it no longer has is moved to one it has.
    /// A ship docked or stored at a station that is gone is moored at the system's first station, or set adrift out by the star if it has none; a course to a place that is gone is dropped; anybody standing in one goes to a clinic there, or home's;
    /// jobs to or from such places are given up without blame; the books, the news and the wrecks forget them.</summary>
    void Remade()
    {
        foreach (var s in Ships.Where(s => !s.Destroyed && s.SysId != StarSystem.Home))
        {
            if (s.Dock != DockState.Free && Vanished(s.DockedAt))
            {
                var was = SysHere; Enter(s.SysId); var st = Sys.Sites.FirstOrDefault(x => x.Def == "station" && x.Ground == "") ?? Sys.Sites.FirstOrDefault(x => x.Def == "station");
                if (st != null) Moor(s, st.Id); else Adrift(s); Enter(was);
            }
            if (Vanished(s.Target)) s.Target = ""; if (Vanished(s.Queued)) s.Queued = ""; if (Vanished(s.ClearedBy)) { s.ClearedBy = ""; s.Cleared = false; }
        }
        foreach (var p in Players)
        {
            p.Jobs.RemoveAll(c => Vanished(c.To) || Vanished(c.From) || Vanished(c.Site));
            if (!Vanished(p.Frame)) continue; var sy = StarSystem.SystemOf(p.Frame); var st = Systems.TryGetValue(sy, out var x) ? x.Sys.Sites.FirstOrDefault(y => y.Def == "station") : null;
            ToClinic(p, st?.Id ?? Systems[StarSystem.Home].Sys.Ref("st0"));
        }
        Wrecks.RemoveAll(w => Vanished(w.Id)); Raiders.RemoveAll(r => Vanished(r.Site)); Drops.RemoveAll(d => Vanished(d.Frame)); foreach (var k in Prices.Keys.Where(Vanished).ToList()) Prices.Remove(k);
        foreach (var x in Systems.Values)
        {
            var e = x.Econ; foreach (var k in e.Heard.Keys.Where(Vanished).ToList()) e.Heard.Remove(k); if (x.Id == StarSystem.Home) continue;
            e.Stations.RemoveAll(st => Vanished(st.Id)); foreach (var st in e.Stations) st.Board.RemoveAll(c => Vanished(c.To) || Vanished(c.Site));
            if (e.Stations.Count == 0) { e.Traders.Clear(); e.Inbound.Clear(); continue; }
            foreach (var t in e.Traders.Where(t => Vanished(t.From) || Vanished(t.To) || Vanished(t.Port)).ToList()) { var at = e.Stations[(int)(Rng.Hash(Seed, t.Name) % (ulong)e.Stations.Count)].Id; t.From = t.To = at; t.Port = ""; t.Bay = -1; t.Call = Visit.Away; t.Eta = t.Leaves = Now; }
        }
    }
    /// <summary>A ship with nowhere to be in her system: out by the star where a jump would have brought her, clear of every well, on a circular orbit.</summary>
    void Adrift(Ship s)
    {
        s.Dock = DockState.Free; s.DockedAt = ""; s.Bay = -1; s.Landed = false; var sun = Sys.Bodies[0]; var pos = Sys.Positions(Now); s.Pos = new D3(1, 0.08, 0).Norm() * sun.R * JumpDrive.ArriveOut;
        for (int k = 0; k < 40 && InWell(s, pos) != null; k++) s.Pos *= 1.15; s.Vel = s.RefVel = new D3(0, 0, -1) * Math.Sqrt(sun.Mu / s.Pos.Length); s.AngVel = D3.Zero; s.Throttle = 0; _grav.Remove(s.Id);
    }
}
