using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A small model for every item. The same model is photographed for its inventory icon and lies on the deck when dropped.</summary>
public static class ItemArt
{
    public static Texture2D Icon(string id) => Art.Bake3D("item" + id, 192, () => Model(id));
    public static void Warm() { foreach (var i in Items.List) Icon(i.Id); }
    public static void Studio(SubViewport vp, Node3D n)
    {
        vp.AddChild(n); n.Rotation = new(0, -0.6f, 0); var cam = new Camera3D { Projection = Camera3D.ProjectionType.Orthogonal, Size = 1.42f, Position = new(0, 1.5f, 2.4f) }; vp.AddChild(cam); cam.LookAtFromPosition(cam.Position, new(0, 0.42f, 0), Vector3.Up); cam.Current = true;
        cam.Environment = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Color, BackgroundColor = new(0, 0, 0, 0), AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = new("aebfd0"), AmbientLightEnergy = 0.95f, Sky = new Sky { SkyMaterial = new ProceduralSkyMaterial { SkyTopColor = new("c8d2dc"), SkyHorizonColor = new("59636c"), GroundHorizonColor = new("2c2a28"), GroundBottomColor = new("0c0b0a"), SkyCurve = 0.4f } }, ReflectedLightSource = Godot.Environment.ReflectionSource.Sky, TonemapMode = Godot.Environment.ToneMapper.Filmic };
        var a = new DirectionalLight3D { LightEnergy = 1.6f, LightColor = new("fff0dc"), ShadowEnabled = true }; vp.AddChild(a); a.LookAtFromPosition(new(-2, 4, 3), Vector3.Zero, Vector3.Up); var b = new DirectionalLight3D { LightEnergy = 1.2f, LightColor = new("a8c8ff") }; vp.AddChild(b); b.LookAtFromPosition(new(3, 1, -2), Vector3.Zero, Vector3.Up); var c = new DirectionalLight3D { LightEnergy = 0.3f }; vp.AddChild(c); c.LookAtFromPosition(new(2, 1, 3), Vector3.Zero, Vector3.Up);
    }
    /// <summary>Roughly one unit across, standing on y = 0.</summary>
    public static Node3D Model(string id)
    {
        return Models.Make(ModuleDef.IsKit(id) ? "big_" + id : "item_" + id);   /* a base kit is shown as its crate */
    }
}
