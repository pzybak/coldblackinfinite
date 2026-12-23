using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The fall into the Anchor drawn (<see cref="Fall"/>): one layer over everything beyond the ship (client/shaders/fall.gdshader) in place of the lens, and the light in the cabin: the disc's warm light from below fading, the cold light of the circle overhead coming round with the turn, and then nothing.</summary>
public partial class SpaceView
{
    ShaderMaterial? _fallM; MeshInstance3D? _fallSheet;
    void FallLayer()
    {
        _fallM = new ShaderMaterial { Shader = Mats.Sh("fall"), RenderPriority = -120 }; foreach (var (n, v) in new (string, float)[] { ("disc_in", (float)Hole.DiscIn), ("disc_out", (float)Hole.DiscOut), ("glow", HoleGlow), ("beam", HoleBeam), ("tint", HoleTint) }) _fallM.SetShaderParameter(Sn.Of(n), v);
        AddChild(_fallSheet = new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, MaterialOverride = _fallM, ExtraCullMargin = 16384, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
    }
    /// <summary>Each frame of the fall, after everything else has been placed; with f null or over, the layer is put away.</summary>
    /// <param name="inv">rotation from system space into the frame everything is drawn in</param>
    public void FallSync(Fall? f, Transform3D cam, Quat inv)
    {
        if (_fallSheet == null || _fallM == null) return; bool on = f is { On: true }; _fallSheet.Visible = on; Sun.LightSpecular = on ? 0.15f : 0.5f; if (!on) return; float t = f!.T;
        if (_lensSheet != null) _lensSheet.Visible = false; if (_holeGlare != null) _holeGlare.Visible = false; _dust.Visible = false; _tunnel.Visible = false; foreach (var (m, _) in _far) m.Visible = false; if (_shell != null) _shell.Visible = false;   /* the stars are drawn here, bent */
        var tq = f.Tumble(t); var o = tq * f.Out0; var vp = GetViewport(); float pix = 2 * Mathf.Tan(Mathf.DegToRad((vp.GetCamera3D()?.Fov ?? 75) / 2)) / Mathf.Max(1, vp.GetVisibleRect().Size.Y);
        _fallM.SetShaderParameter(Sn.Of("way_out"), o); _fallM.SetShaderParameter(Sn.Of("axis"), tq * f.Axis0); _fallM.SetShaderParameter(Sn.Of("to_space"), new Basis(inv.Inv().Q()) * new Basis(tq.Inverse())); _fallM.SetShaderParameter(Sn.Of("slit"), cam.Basis.Y);
        _fallM.SetShaderParameter(Sn.Of("r"), f.R(t)); _fallM.SetShaderParameter(Sn.Of("squeeze"), f.Squeeze(t)); _fallM.SetShaderParameter(Sn.Of("stretch"), f.Stretch(t)); _fallM.SetShaderParameter(Sn.Of("spin"), f.Spin); _fallM.SetShaderParameter(Sn.Of("clock"), f.Clock);
        _fallM.SetShaderParameter(Sn.Of("gain"), f.Gain(t)); _fallM.SetShaderParameter(Sn.Of("spark"), f.Spark(t)); _fallM.SetShaderParameter(Sn.Of("pix"), pix); _fallM.SetShaderParameter(Sn.Of("bright"), 1f);
        // the light in the cabin: warm from the disc below at first, then cold from the way out as the ship turns to it, flaring with the thread, then gone
        float warm = 1 - Mathf.SmoothStep(3, 10, t), cold = Mathf.SmoothStep(8, 13, t) * (0.7f + 1.4f * f.Stretch(t)) * f.Gain(t) + f.Spark(t) * 0.02f; var from = (-o * warm + o * cold + cam.Basis.Y * 0.3f).Normalized();
        Sun.LookAtFromPosition(Vector3.Zero, -from, Mathf.Abs(from.Y) > 0.95f ? Vector3.Right : Vector3.Up); Sun.LightColor = StarLight.Of(Hole.TempK).Lerp(new Color(0.72f, 0.82f, 1f), Mathf.Clamp(cold / Mathf.Max(warm + cold, 1e-3f), 0, 1)); Sun.LightEnergy = StarLight.Level * (warm * 1.1f + cold * 1.6f); Sun.Visible = Sun.LightEnergy > 0.002f; Sun.LightAngularDistance = 2;
        Env.AmbientLightEnergy = Mathf.Lerp(0.3f, 0.02f, Mathf.SmoothStep(9, 16, t)) * (1 - Mathf.SmoothStep(Fall.Out, Fall.Len, t)); Env.VolumetricFogEnabled = false;
    }
}
