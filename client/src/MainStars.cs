using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Following the player from one star to the next: the sky, the planets and the ground are built again for the system they are in.</summary>
public partial class Main
{
    string _shown = "";
    /// <summary>Once the world shows another system, puts up that system's sky and bodies in place of the last one's. The jump tunnel hides the moment it takes.</summary>
    void Restar()
    {
        var w = W!; if (w.SysHere == _shown || _space == null) { _shown = w.SysHere; return; } _shown = w.SysHere;
        foreach (var v in _sites.Values) v.QueueFree(); _sites.Clear(); foreach (var id in _ships.Keys.Where(k => w.Ship_(k) is not { } s || s.SysId != w.SysHere).ToList()) { _ships[id].QueueFree(); _ships.Remove(id); }
        _space.QueueFree(); _ground!.QueueFree(); _air!.QueueFree(); _space = new(); _world.AddChild(_space); _space.Setup(w); _ground = new(); _world.AddChild(_ground); _ground.Setup(w, _space); _air = new(); _world.AddChild(_air); _air.Setup(w, _space, _ground); Set.Apply(this);
    }
}
