using Godot;
namespace ColdBlack.Client;

public partial class ShipView
{
    List<(Light3D l, float e)>? _fallLights; List<(ShaderMaterial m, float p)>? _fallScreens; List<(StandardMaterial3D m, float e)>? _fallGlow;
    /// <summary>The ship's own light as she falls into the Anchor (<see cref="Fall.Power"/>): 1 as she was, 0 every lamp, strip and screen out. Applied after each <see cref="Sync"/>, from what they showed when the fall began.</summary>
    public void Failing(float f)
    {
        if (_fallLights == null)
        {
            _fallLights = new(); _fallScreens = new(); _fallGlow = new();
            void Walk(Node n) { if (n is Light3D l) _fallLights.Add((l, l.Visible ? l.LightEnergy : 0)); if (n is MeshInstance3D { MaterialOverride: ShaderMaterial sm } && sm.Shader?.ResourcePath is { } path && (path.EndsWith("screen.gdshader") || path.EndsWith("crt.gdshader")) && sm.GetShaderParameter(Sn.Of("power")).VariantType != Variant.Type.Nil) _fallScreens!.Add((sm, (float)sm.GetShaderParameter(Sn.Of("power")))); foreach (var c in n.GetChildren()) Walk(c); }
            Walk(this); foreach (var m in _stripMats) _fallGlow.Add((m, m.EmissionEnergyMultiplier));
        }
        foreach (var (l, e) in _fallLights) if (IsInstanceValid(l)) { l.LightEnergy = e * f; l.Visible = e * f > 0.005f; }
        foreach (var (m, p) in _fallScreens!) m.SetShaderParameter(Sn.Of("power"), p * f); foreach (var (m, e) in _fallGlow!) m.EmissionEnergyMultiplier = e * f;
    }
}
