using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Other ships' engines, heard only the way sound can travel: through the air the listener stands in (a station bay, a world with air), or faintly through the hull of a ship they are in. In vacuum, nothing.
/// One engine loop at each ship under thrust within reach, made when she starts burning and freed when she stops or goes out of reach.</summary>
public sealed class ShipsHeard
{
    /// <summary>How far an engine can be heard, m.</summary>
    const float Reach = 150;
    readonly Dictionary<string, Sfx.Spot> _at = new();
    public void Tick(Sfx snd, World w, Player p, Dictionary<string, ShipView> views, Vector3 ear, float ears, float dt)
    {
        var aboard = w.RoomOf(p).ship; float air = ears;
        foreach (var (id, v) in views)
        {
            var s = w.Ship_(id); bool near = s != null && v != null && s != aboard && !s.Destroyed && GodotObject.IsInstanceValid(v) && v.IsVisibleInTree() && v.GlobalPosition.DistanceTo(ear) < Reach;
            float burn = near ? v.Burn : 0; _at.TryGetValue(id, out var spot);
            if (burn < 0.02f && (spot == null || spot.Level < 0.003f)) { if (spot != null) { spot.Free(); _at.Remove(id); } continue; }
            if (spot == null || !spot.Alive) { if (!snd.Has("engine")) continue; _at[id] = spot = snd.Place(v, Vector3.Zero, "engine"); }
            float clear = aboard == null ? air * burn : 0, muffled = aboard != null ? 0.35f * burn * Mathf.Min(1, air + 0.3f) : 0; spot.Level = Mathf.Lerp(spot.Level, clear + muffled, 1 - Mathf.Exp(-dt * 6)); spot.Set(clear * 1.4f, muffled, 0.8f + 0.4f * burn, dt);
        }
        foreach (var id in _at.Keys.Where(k => !views.ContainsKey(k)).ToList()) { _at[id].Free(); _at.Remove(id); }
    }
}
