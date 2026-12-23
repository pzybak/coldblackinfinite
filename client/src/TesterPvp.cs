using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of players lying in wait and bounties: another player's demand on the glass and the transponder's state, the sensor station's contacts with a wanted ship and this ship's own demand open, and the bounty board. `tools/shots.sh OUT pvp-`.</summary>
public partial class Tester
{
    /// <summary>Another player, their Kestrel so far ahead of this ship and a little off, facing her.</summary>
    static (Player q, Ship t) Rival(World w, Ship s, string name, double dist)
    {
        var q = w.Join(name); var t = w.Fleet(q).First(); foreach (var f in t.Faults.ToList()) t.Repair(f); t.Dock = DockState.Free; t.DockedAt = ""; t.SysId = s.SysId; t.Pos = s.Pos + s.Rot * new D3(dist * 0.1, dist * 0.05, -dist); t.Rot = Quat.Look((s.Pos - t.Pos).Norm(), s.Rot * D3.Up); t.Vel = s.Vel; t.RefVel = s.RefVel; w.Moved(t);
        t.Name = name + "'s Kestrel"; return (q, t);
    }
    async Task PvpShots()
    {
        await Shot("pvp-hail", (w, p, s) => { Fight(w, p, s, 3000); w.Ships.RemoveAll(World.IsNpc); w.Rules.Protect = Protection.PvP; p.Fresh = 0; var (q, t) = Rival(w, s, "Vesk", 700); t.Rearm(); t.Guns[0] = t.Guns[1] = "autocannon"; t.Foe = s.Id; t.Stance = Stances.Hailing; t.Demand = 2500; t.TakesCredits = true; t.Due = w.Now + 22;
            var f = w.SpaceLaw(s).faction; p.Civic.Fines.Add(new Fine { Faction = f, Why = "destroying a ship", Where = "home", Amount = 15000, At = w.Now - 600 }); w.Bounties.Add(new Bounty { Id = "b1", Target = p.Id, Name = p.Name, Faction = f, Why = "destroying a ship", Amount = 7500, At = w.Now, Until = double.MaxValue }); }, 40);
        await Shot("pvp-demand", (w, p, s) => { Fight(w, p, s, 3000); w.Ships.RemoveAll(World.IsNpc); w.Rules.Protect = Protection.PvP; var (q, t) = Rival(w, s, "Rhea", 2600); w.Connect(q, true); q.Frame = t.Id; q.Seated = true; q.Fresh = 0; p.Fresh = 0;
            var (q2, t2) = Rival(w, s, "Orrin", 5200); t2.Pos += s.Rot * new D3(1800, -400, 0); w.Moved(t2); w.Bounties.Add(new Bounty { Id = "b2", Target = q2.Id, Name = q2.Name, Faction = w.SpaceLaw(s).faction, By = "p9", Why = "posted by a private client", Amount = 12000, At = w.Now, Until = w.Now + World.BountyFor });
            w.Submit(p.Id, new CHail("demand", t.Id, 2500)); w.Tick(); }, 20, 7, () => M.Ui.Sensors());
        await Shot("pvp-board", (w, p, s) => { w.Now += 4000; Docked(w, s, p); Up(p, 54.2, -1.1); p.Credits = 38000; w.Rules.Protect = Protection.PvP; var f = w.FactionAt("home/st0");
            foreach (var (n, amt, warrant, star, ago) in new[] { ("Vesk Marrow", 18000, true, "home", 2400.0), ("Orrin Tal", 12000, false, w.Stars.Near(w.Stars.Home, 12).Skip(2).First().s.Id, 30000.0), ("Ilse Danner", 4000, false, "", 0.0) })
            { var q = w.Join(n); if (warrant) q.Civic.Fines.Add(new Fine { Faction = f, Why = "destroying Ada's ship Long Odds", Where = "home", Amount = 36000, At = w.Now - 5000 }); w.Bounties.Add(new Bounty { Id = "b" + q.Id, Target = q.Id, Name = q.Name, Faction = f, By = warrant ? "" : "p9", Why = warrant ? "destroying Ada's ship Long Odds" : "posted by a private client", Amount = amt, At = w.Now - 5000, Until = warrant ? double.MaxValue : w.Now + 400000 }); if (star != "") w.Spots[q.Id + "|" + f] = new Spot { Star = star, At = w.Now - ago }; }
            p.Rewards.Add(new Reward { Faction = f, Amount = World.PirateBounty, Why = "the pirate Black Tally", At = w.Now - 900 }); p.Rewards.Add(new Reward { Faction = f, Amount = 3200, Why = "Ilse Danner's ship Short Odds", At = w.Now - 300 }); }, 20, 7, () => M.Ui.BountyBoard());
    }
}
