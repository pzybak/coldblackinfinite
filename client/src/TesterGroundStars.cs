using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Pictures of ground work in another star's system: a base and a rover beside the ship, set down on the neighbour's first landable moon. `tools/shots.sh OUT gr-s1`.</summary>
public partial class Tester
{
    /// <summary>The ship and the player moved to the neighbour's system and set down on its first landable moon, the sun low.</summary>
    static void ToNeighbour(World w, Player p, Ship s) { s.SysId = "s1"; s.Target = ""; w.Enter("s1"); s.Pos = new D3(0.3, 2.2, 0.1) * StarSystem.AU; s.Vel = s.RefVel = D3.Zero; OnMoon(w, s); p.Frame = s.Id; }
    /// <summary>A small working base set down beside her, in her landing axes.</summary>
    static void NeighbourBase(World w, Player p, Ship s)
    {
        Module M(string k, D3 at, int turn) { var g = s.LandPos + s.LandRot * at; var m = new Module { Id = w.NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = s.LandedAt, Pos = new D3(g.X, 0, g.Z), Turn = turn, At = w.Now, Name = "Tester's base" }; m.Pos = m.Pos.With(1, w.Floor(m.Frame, m.Pos)); w.Modules.Add(m); return m; }
        M("core", new(-14, 0, -16), 1); M("battery", new(-14, 0, -12.5), 1); M("solar", new(-20, 0, -12), 1); M("solar", new(-20, 0, -17), 1); M("charger", new(-12.5, 0, -23), 0).Cells = 2; var hb = M("hab", new(-4, 0, -27), 0); hb.Gas = 46; hb.In = true; hb.LockP = 1; M("tanks", new(-9, 0, -30), 0).Air = 140; M("reactor", new(-20, 0, -24), 0).Fuel = World.RodLife;
        foreach (var m in w.Modules) m.Charge = m.Def.Store * 0.6;
    }
    async Task GroundStars()
    {
        await Shot("gr-s1-base", (w, p, s) => { ToNeighbour(w, p, s); Afoot(w, p, s, new(-4, 0, -6), new(-15, 1.0, -18)); NeighbourBase(w, p, s); }, 120);
        await Shot("gr-s1-rover", (w, p, s) => { ToNeighbour(w, p, s); Afoot(w, p, s, new(-14, 0, -2), new(-9, 0.8, -12)); Parked(w, p, s, new(-9, 0, -12)); NeighbourBase(w, p, s); }, 60);
    }
}
