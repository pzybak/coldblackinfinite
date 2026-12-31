using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The pressure display of an airlock that is not a ship's: a camp's, a port's, a base's hab. The same instrument as in a ship's lock (LockGauges), on the wall by each of its panels and beside its outer door, so nothing about the lock has to be written over the view.</summary>
public partial class LockBoard : Node3D
{
    Func<(double p, int goal, bool lit)?> _read = null!; Live _face = null!; float _t; (int, int, bool) _was = (-1, 0, false);
    /// <summary>Puts one on a wall: at is the point on the wall behind its middle, n the way it faces, w its width (it is a little over half as high).</summary>
    public static LockBoard Make(Node3D home, Vector3 at, Vector3 n, float w, Func<(double p, int goal, bool lit)?> read)
    {
        var b = new LockBoard { _read = read }; home.AddChild(b); b._face = ShipView.Housed(b, at, n, w, w * 0.53f, 512, b.Draw); return b;
    }
    void Draw(Pen p) { if (_read() is var (v, goal, _)) ShipView.Pressure(p, v, goal > 0 ? "FILLING" : goal < 0 ? "EMPTYING" : "", false); }
    public override void _Process(double dt)
    {
        if ((_t -= (float)dt) > 0 || !IsVisibleInTree()) return; _t = 0.15f; if (_read() is not var (v, goal, lit)) return;
        var now = ((int)Math.Round(v * 100), goal == 0 ? 0 : goal + 10 * (int)(Time.GetTicksMsec() / 400 % 2 + 1), lit); if (now == _was) return; _was = now; _face.Power(lit ? 1 : 0); _face.Refresh();
    }
    /// <summary>A station's airlock onto the ground: over the panel in the lock, over the one by its inner door, and outside beside the outer door.</summary>
    public static void Station(World w, SiteDef site, StructureDef d, Node3D inside, Node3D outside)
    {
        if (d.OutLock < 0) return; (double, int, bool)? Read() => w.LockOf(site.Id) is { } l ? (l.P, l.Goal, true) : null;
        foreach (var f in d.Fixtures.Where(f => f.Kind == Fx.AirlockPanel))
        {
            var n = f.Face.V(); float deep = (float)Math.Abs(f.Box.Size.Dot(f.Face)) / 2; bool small = f.Idx == 1; var at = f.Box.Center.V() + n * (deep - 0.012f) + Vector3.Up * (small ? 0.12f : 0.13f);
            foreach (var home in small ? new[] { inside } : new[] { inside, outside }) Make(home, at, n, small ? 0.34f : 0.5f, Read);
        }
        var o = d.Doors[d.OutOut].Box; Make(outside, new((float)o.Max.X + 0.42f, (float)o.Min.Y + 1.55f, (float)o.Min.Z - 0.06f), new(0, 0, -1), 0.34f, Read);
    }
    /// <summary>A hab's lock: over the panel outside, the one in the lock and the one in the room.</summary>
    public static void Hab(Node3D home, Module m, Func<bool> lit)
    {
        (double, int, bool)? Read() => (m.In ? World.RoomP(m) : m.LockP, m.Goal, lit());
        Make(home, new(0.72f, 1.68f, 2.45f), new(0, 0, 1), 0.23f, Read); Make(home, new(0.83f, 1.72f, 1.65f), new(-1, 0, 0), 0.36f, Read); Make(home, new(0.74f, 1.68f, 0.83f), new(0, 0, -1), 0.25f, Read);
    }
}
