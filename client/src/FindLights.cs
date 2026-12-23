using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A flashing light that shows from far off: a small lamp, the light it throws, and a glow that keeps the same size on the screen however far away it is, so a pilot coming up on it sees a point blinking long before the thing itself. Its own clock; nothing in the world depends on it.</summary>
public partial class Blinker : Node3D
{
    /// <summary>Colour, seconds between flashes, how long a flash lasts, a second flash after the first (a distress beacon's), how bright and how far its light reaches, how big its glow is on the screen.</summary>
    public string Col = "ffffff"; public float Period = 1.2f, Flash = 0.09f, Energy = 3, Range = 12, Glow = 0.05f, Phase; public bool Twice;
    /// <summary>Seen from afar as she falls into the Anchor: how fast her clock runs to the watcher (1 as normal, toward 0 frozen), how bright her light still comes through, and the colour it is shifted to.</summary>
    public float Rate = 1, Fade = 1; public Color Tint = Colors.White; double _own = double.NaN;
    OmniLight3D _light = null!; MeshInstance3D _glow = null!; StandardMaterial3D _lamp = null!, _gm = null!;
    /// <summary>For pictures: every light held on.</summary>
    public static bool Steady;
    static Texture2D? _soft;
    public override void _Ready()
    {
        var c = new Color(Col); _lamp = new StandardMaterial3D { AlbedoColor = c * 0.35f, EmissionEnabled = true, Emission = c, EmissionEnergyMultiplier = 0.2f, Roughness = 0.3f };
        AddChild(new MeshInstance3D { Mesh = new SphereMesh { Radius = 0.045f, Height = 0.06f, IsHemisphere = true, RadialSegments = 12, Rings = 4 }, MaterialOverride = _lamp, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off });
        _light = new OmniLight3D { LightColor = c, OmniRange = Range, LightEnergy = 0, Position = new(0, 0.12f, 0), ShadowEnabled = false }; AddChild(_light);
        _soft ??= new GradientTexture2D { Width = 64, Height = 64, Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(1, 0.5f), Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0, 0.18f, 1 } } };
        var m = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, FixedSize = true, AlbedoTexture = _soft, AlbedoColor = c, NoDepthTest = false };
        _gm = m; _glow = new MeshInstance3D { Mesh = new QuadMesh { Size = new(Glow, Glow) }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Position = new(0, 0.05f, 0), Visible = false }; AddChild(_glow);
    }
    public override void _Process(double delta)
    {
        double now = Time.GetTicksMsec() / 1000.0; if (Rate != 1 || !double.IsNaN(_own)) { if (double.IsNaN(_own)) _own = now; _own += delta * Rate; now = _own; }   /* her own clock, slowed as the watcher sees it */
        float t = (float)((now + Phase) % Period); bool on = Steady || t < Flash || Twice && t > Flash * 2.2f && t < Flash * 3.2f;
        _glow.Visible = on && Fade > 0.003f; _light.LightEnergy = on ? Energy * Fade : 0; _lamp.EmissionEnergyMultiplier = (on ? 6 : 0.2f) * Fade;
        if (Fade < 1 || Tint != Colors.White) { var c = new Color(Col) * Tint; _light.LightColor = c; _lamp.Emission = c; _gm.AlbedoColor = new Color(c.R * Fade, c.G * Fade, c.B * Fade); }
    }
}

/// <summary>Where things found carry their lights: a ship in distress shows a red beacon flashing twice on her back; a cargo pod's locator buoy, among its crates, a small white strobe.</summary>
public static class FindLights
{
    /// <summary>The distress beacon on a ship in distress, on top of her hull amidships.</summary>
    public static void Beacon(Node3D ship, Ship s)
    {
        if (!World.Distressed(s)) return; var e = s.Def.Envelope; var at = new Vector3(0, (float)e.Max.Y - 0.05f, (float)e.Center.Z);
        var k = new Kit(); k.Cyl(at, at + new Vector3(0, 0.12f, 0), 0.07f, Models.Mat("steel_dark"), 12); k.Build(ship, false);
        ship.AddChild(new Blinker { Col = "ff3018", Period = 1.6f, Flash = 0.12f, Twice = true, Energy = 6, Range = 22, Glow = 0.07f, Position = at + new Vector3(0, 0.12f, 0), Phase = (float)(Rng.Hash(1, s.Id) % 1000) / 1000f });
    }
    /// <summary>A cargo pod's locator buoy, among its crates: a short drum with a strobe on top.</summary>
    public static void Pod(Node3D site, SiteDef x)
    {
        if (x.Def != "pod") return; var k = new Kit(); k.Cyl(new(0, -0.18f, 0), new(0, 0.18f, 0), 0.16f, Models.Mat("paint_orange"), 14); k.Cyl(new(0, 0.18f, 0), new(0, 0.24f, 0), 0.07f, Models.Mat("steel_dark"), 10); k.Cyl(new(0, -0.22f, 0), new(0, -0.18f, 0), 0.12f, Models.Mat("steel_dark"), 10); k.Build(site);
        site.AddChild(new Blinker { Col = "f4f8ff", Period = 1.1f, Flash = 0.07f, Energy = 3, Range = 14, Glow = 0.06f, Position = new(0, 0.24f, 0), Phase = (float)(x.Seed % 1000) / 1000f });
    }
}
