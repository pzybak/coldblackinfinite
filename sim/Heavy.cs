namespace ColdBlack.Sim;

/// <summary>Who may touch whose machines. The same three modes cover everything a player leaves standing in the world.</summary>
public enum Protection { PvE, OfflineSafe, PvP }
/// <summary>What the owner of a server sets. Players' ships fight one another only where <see cref="Protect"/> lets them (never under PvE); <see cref="LawfulPvP"/> off keeps the peace between players in lawful space too;
/// <see cref="Fresh"/> is the hours of play a new pilot is spared other players' guns and demands (0: none).</summary>
public class Rules { public Protection Protect = Protection.PvE; public int RigsEach = 4; public bool LawfulPvP = true; public double Fresh = 2; }

/// <summary>Things too big for a pack: extractors and the machinery cut out of wrecks. One person carries one, in both hands, and everyone can see it. Ore goes in the pack; a loose canister only comes from a save made when they were carried too.</summary>
public partial class World
{
    public const string Canister = "canister"; public const int CanHolds = 10;
    /// <summary>How much room a big thing takes up, resting on the middle of its base.</summary>
    public static D3 SizeOf(string big) => big switch { Canister => new(0.44, 0.62, 0.44), "extractor" => new(0.9, 0.8, 0.8), "pump" => new(0.9, 0.7, 0.6), "avionics" => new(0.6, 0.7, 0.5), "thruster" => new(0.8, 0.8, 0.8), "capacitor" => new(0.7, 0.7, 0.5), "crate" => new(0.7, 0.55, 0.42), _ when big.StartsWith("kit_") => new(0.9, 0.75, 0.7), _ => new(0.6, 0.6, 0.6) };
    public static Box BoxOf(Drop d) { var z = SizeOf(d.Big); return Box.At(d.Pos + new D3(0, z.Y / 2, 0), z.X, z.Y, z.Z); }
    public static string NameOf(Drop d) => d.Big == Canister && d.Items.Count > 0 ? $"{Items.Get(d.Items.Keys.First()).Name} canister, {d.Items.Values.First()} of {CanHolds}" : d.Big == "" ? "Dropped gear" : Items.Get(d.Big).Name;
    static double BulkOf(Drop d) => d.Items.Sum(i => Items.Get(i.Key).Bulk * i.Value);

    /// <summary>What lies or stands in each place, so nobody has to look through everything in the world.</summary>
    Dictionary<string, List<Drop>> _lying = new(); Dictionary<string, List<Rig>> _rigs = new(); int _nDrops = -1, _nRigs = -1; static readonly List<Drop> NoDrops = new(); static readonly List<Rig> NoRigs = new();
    void Lay(Drop d) { Drops.Add(d); _nDrops = -1; } void Lift(Drop d) { Drops.Remove(d); _nDrops = -1; }
    public List<Drop> Lying(string frame) { if (_nDrops != Drops.Count) { _lying = Drops.GroupBy(d => d.Frame).ToDictionary(g => g.Key, g => g.ToList()); _nDrops = Drops.Count; } return _lying.GetValueOrDefault(frame, NoDrops); }
    public List<Rig> RigsAt(string site) { if (_nRigs != Rigs.Count) { _rigs = Rigs.GroupBy(r => r.Site).ToDictionary(g => g.Key, g => g.ToList()); _nRigs = Rigs.Count; } return _rigs.GetValueOrDefault(site, NoRigs); }

    /// <summary>Puts down what the player carries, at arm's length, on the floor if there is weight and the room has one.</summary>
    void PutDown(Player p)
    {
        if (p.Load is not { } d) return; if (ModuleDef.IsKit(d.Big) && IsGround(p.Frame) && !p.Dead && SetDown(p)) return; p.Load = null; var z = SizeOf(d.Big); double r = Math.Max(z.X, z.Z) / 2; var eye = p.Eye; var dir = p.View * D3.Forward; bool weight = InStation(p) || RoomOf(p) is var (sh, rm) && sh != null && sh.Heavy(rm);
        if (weight) { dir = dir.With(1, 0); dir = dir.Length < 0.1 ? p.Rot * D3.Forward : dir.Norm(); eye = p.Pos + D3.Up * (z.Y / 2 + 0.12); } GatherAll(p, 3); double t = 1.0 + r * 0.5; foreach (var b in _near) t = Math.Min(t, b.Ray(eye, dir) - r); foreach (var k in FrameDef(p.Frame).Rocks) for (double q = 0.2; q < t + r; q += 0.2) if (k.Touch(eye + dir * q).gap < 0.1) { t = q - r; break; }
        var at = eye + dir * Math.Max(0, t) - new D3(0, z.Y / 2, 0); if (weight) { double fall = 3; foreach (var x in new[] { -0.8, 0.8 }) foreach (var y in new[] { -0.8, 0.8 }) foreach (var b in _near) fall = Math.Min(fall, b.Ray(at + new D3(x * z.X / 2, 0.1, y * z.Z / 2), D3.Up * -1) - 0.1); if (fall < 3) at -= new D3(0, Math.Max(0, fall), 0); }
        d.Id = _nextDrop++; d.Frame = p.Frame; d.Pos = at; d.Turn = DMath.Atan2(-dir.X, -dir.Z); d.Expires = Now + 3 * 86400;
        if (RoomOf(p).ship is { Dock: DockState.Docked } s && p.Frame != s.Id) { var b = BayOf(s); d.Frame = s.Id; d.Pos = b.In(at); }   // it stays aboard when the ship leaves
        Lay(d); Event("clunk", p.Id, 0.5);
    }
    /// <summary>Puts as many of something in a player's pack as fit, and says how many that was.</summary>
    static int Pocket(Player p, string id, int n) { while (n > 0 && !p.Fits(id, n)) n--; if (n > 0) p.Give(id, n); return n; }
    /// <summary>Empties what the player carries into the hold of the ship they stand in.</summary>
    void Stow(Player p, Ship s)
    {
        if (p.Load is not { } d) return; double room = s.HoldMax - s.CargoBulk(); int moved = 0; foreach (var (id, n) in d.Items.ToList()) { int k = Math.Min(n, (int)(room / Items.Get(id).Bulk + 1e-6)); if (k < 1) continue; AddCargo(s, id, k); room -= k * Items.Get(id).Bulk; moved += k; if ((d.Items[id] -= k) <= 0) d.Items.Remove(id); }
        if (moved == 0) { Tell(p, "No room in the hold"); return; } if (d.Items.Count == 0) p.Load = null; else Tell(p, "The hold is full"); Tidy(); Event("clunk", p.Id, 0.8);
    }
    /// <summary>Takes one big thing out of the hold and into the player's hands.</summary>
    bool Unstow(Player p, Dictionary<string, int> from, string id)
    {
        if (VehicleDef.IsVehicle(id)) return Deploy(p, from, id); if (p.Load != null) { Tell(p, "Your hands are full"); return false; } if (from.GetValueOrDefault(id) < 1) return false; Add(from, id, -1); p.Load = new() { Big = id, Items = new() { [id] = 1 } }; Tell(p, $"{Items.Get(id).Name} in hand. {{key:alt}} puts it down"); Event("pick", p.Id, 1); return true;
    }
    static bool HandsFull(Fx k) => k is not (Fx.DoorPanel or Fx.AirlockPanel or Fx.Hold or Fx.Ore);
}
