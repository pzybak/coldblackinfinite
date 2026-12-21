using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A city's spaceport. For now only its bays; the hall, the concourse and the outside come from art/port.py.</summary>
public partial class PortView : StationView
{
    protected override void Interior() { }
    protected override void Outside() { }
    protected override DockStyle Docks() => new("op_bay", "e6eeff", "8a9098", 0.7f, "op_shutter");
    protected override void Busy(float dt, Player p, bool near) { }
}
