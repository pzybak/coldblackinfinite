using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The other stars of the chart in the sky, each a bright point where it lies from this one: the nearest at a few light years is among the brightest in the sky.</summary>
public partial class SpaceView
{
    readonly List<(MeshInstance3D m, D3 dir)> _far = new(); const float FarAt = 200000;   /* inside the camera's far plane with room to spare: further out it is clipped */
    void Stars(World w)
    {
        var here = w.StarOf(w.SysHere); foreach (var (s, ly) in w.Stars.Near(here, 30))
        {
            var c = StarCol(StarSystem.Of(s).Bodies[0].TempK); float k = (float)Math.Clamp(4.5 / ly, 0.2, 1.4);
            var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, AlbedoTexture = Corona(), AlbedoColor = new(c.R * 3f * k, c.G * 3f * k, c.B * 3f * k, 1), DisableFog = true, NoDepthTest = false };
            var m = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * FarAt * 0.03f * Mathf.Sqrt(k) }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(m); _far.Add((m, (s.Ly - here.Ly).Norm()));
        }
    }
    void Far(Quat inv, Vector3 cam) { foreach (var (m, d) in _far) { m.Position = cam + (inv * d).V() * FarAt; m.Visible = !Indoors; } }
}
