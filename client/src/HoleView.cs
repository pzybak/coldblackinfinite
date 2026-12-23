using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The black hole at the galaxy's middle (<see cref="Hole"/>), drawn in place of a star: one layer over the whole picture (client/shaders/hole.gdshader) traces each pixel's light back past it, so its shadow, its disc and the sky bent round it are where the geometry puts them.
/// Seen from far across its system, where the disc shrinks to a few pixels, a soft warm point takes over, as a star's glare does.</summary>
public partial class SpaceView
{
    ShaderMaterial? _lens; MeshInstance3D? _lensSheet, _holeGlare;
    /// <summary>The disc's brightness at its hottest and how much of the true beaming and colour shift is shown: the realist look, toned for the eye.</summary>
    public const float HoleGlow = 3.5f, HoleBeam = 3f, HoleTint = 0.55f;
    void Lens()
    {
        _lens = new ShaderMaterial { Shader = Mats.Sh("hole"), RenderPriority = -121 }; _lens.SetShaderParameter(Sn.Of("disc_in"), (float)Hole.DiscIn); _lens.SetShaderParameter(Sn.Of("disc_out"), (float)Hole.DiscOut); _lens.SetShaderParameter(Sn.Of("glow"), HoleGlow); _lens.SetShaderParameter(Sn.Of("beam"), HoleBeam); _lens.SetShaderParameter(Sn.Of("tint"), HoleTint);
        AddChild(_lensSheet = new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, MaterialOverride = _lens, ExtraCullMargin = 16384, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        var c = StarLight.Of(Hole.TempK); AddChild(_holeGlare = new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = Corona(), AlbedoColor = new(c * 3, 0.8f), DisableFog = true } }); FallLayer();
    }
    /// <summary>A sky parameter, set on the sky, on the lens and on the fall into the hole (FallView.cs), which draw the same sky where light is bent in from off the screen.</summary>
    void SkyParam(string n, Variant v) { _sky.SetShaderParameter(Sn.Of(n), v); _lens?.SetShaderParameter(Sn.Of(n), v); _fallM?.SetShaderParameter(Sn.Of(n), v); }
    /// <param name="inv">rotation from system space into the frame everything is drawn in</param>
    void HoleSync(World w, D3 eye, Quat inv, Vector3 cam)
    {
        if (_lens == null) return; double rs = w.Sys.Bodies[0].R; var d = w.BodyNow[0] - eye; double far = d.Length / rs; var vp = GetViewport(); float pix = 2 * Mathf.Tan(Mathf.DegToRad((vp.GetCamera3D()?.Fov ?? 75) / 2)) / Mathf.Max(1, vp.GetVisibleRect().Size.Y);
        _lens.SetShaderParameter(Sn.Of("hole"), (inv * d / rs).V()); _lens.SetShaderParameter(Sn.Of("axis"), (inv * w.Sys.Spin).V()); _lens.SetShaderParameter(Sn.Of("hole_at"), _b[0].Position.DistanceTo(cam)); _lens.SetShaderParameter(Sn.Of("to_space"), new Basis(inv.Inv().Q())); _lens.SetShaderParameter(Sn.Of("bright"), Indoors ? 0f : 1f);
        _lens.SetShaderParameter(Sn.Of("pix"), pix); _lens.SetShaderParameter(Sn.Of("clock"), (float)(w.Now % 86400)); _lens.SetShaderParameter(Sn.Of("shown"), _in); _lens.SetShaderParameter(Sn.Of("fog_t"), Env.VolumetricFogEnabled ? Mathf.Exp(-Env.VolumetricFogDensity * Env.VolumetricFogLength) : 1f); _lens.SetShaderParameter(Sn.Of("lens_r"), (float)Math.Max(40, Hole.DiscOut * 1.4)); _lensSheet!.Visible = _in > 0.001f;
        // the brightest stars' glows are drawn over the picture, not bent: those the lens would bend are left out (the rest of the stars are bent with the sky)
        var hd = (inv * d).Norm(); double cut = Math.Atan(Math.Max(40, Hole.DiscOut * 1.4) * 1.3 / Math.Max(far, 1)); foreach (var (m, sd) in _far) if (m.Visible && Math.Acos(Math.Clamp((inv * sd).Dot(hd), -1, 1)) < cut) m.Visible = false;
        // far off, the disc a few pixels across: a warm point in its place
        double disc = Hole.DiscOut / Math.Max(far, 1) / pix; float k = (float)(1 - Math.Clamp((disc - 3) / 9, 0, 1)); float at = _b[0].Position.DistanceTo(cam);
        _holeGlare!.Visible = k > 0.01f && _in > 0.01f; _holeGlare.Position = _b[0].Position; _holeGlare.Scale = Vector3.One * (float)(at * Math.Max(Hole.DiscOut / Math.Max(far, 1) * 2, pix * 14)); if (_holeGlare.MaterialOverride is StandardMaterial3D gm) gm.AlbedoColor = new(StarLight.Of(Hole.TempK) * 3, 0.8f * k);
    }
}
