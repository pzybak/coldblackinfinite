using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Everything far away: sky, star, planets. Bodies are drawn at true angular size, pulled in to distances the depth buffer can hold.</summary>
public partial class SpaceView : Node3D
{
    World _w = null!; readonly List<Node3D> _b = new(); readonly List<ShaderMaterial[]> _m = new(); public DirectionalLight3D Sun = null!; ShaderMaterial _sky = null!; public Godot.Environment Env = null!; SpaceDust _dust = null!; ShaderMaterial _streak = null!; MeshInstance3D _tunnel = null!; float _warp; public bool Indoors;
    /// <summary>How this system's star lights it (<see cref="StarLight"/>); the second, fainter light of a companion star, if the system has one; and each star's glare, by body.</summary>
    public StarLight Light = null!; DirectionalLight3D? _sun2; readonly Dictionary<int, MeshInstance3D> _glare = new(); readonly Dictionary<int, StandardMaterial3D> _disc = new();
    /// <summary>How much bigger than its true size a giant's disc is drawn: its swollen outer layers have no hard edge, and seen from its far-out worlds the disc should still read as big and soft.</summary>
    float _swell = 1;
    static readonly (string, string, string)[] Pal = { ("ffffff", "ffffff", "ffffff"), ("3f3a36", "6b6259", "8d857a"), ("5c3520", "9a6236", "c79a68"), ("3a4a2a", "6f6a42", "8f8a7a"), ("5f7683", "a7bcc6", "dfe8ec"), ("140f0e", "2c211d", "4a3830"), ("8a6a4a", "c9a67c", "e6d7b8"), ("2d5f86", "5f9fc4", "a8d4e6") };
    readonly Dictionary<int, MeshInstance3D> _rings = new();
    public void Setup(World w)
    {
        _w = w; Light = new StarLight(w.Sys); _swell = !Light.Home && w.Sys.Sun is { Giant: true } ? 2.5f : 1; foreach (var b in w.Sys.Bodies)
        {
            var n = new Node3D(); AddChild(n); var ms = new List<ShaderMaterial>(); var sphere = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 128, Rings = 64 };
            if (w.Sys.Hole && b.Id == 0) Lens();   /* the black hole at the galaxy's middle: drawn by its lens (HoleView.cs) */
            else if (b.Kind == BodyKind.Star) { var c = Light.Home ? StarCol(b.TempK) : StarLight.Of(b.TempK); var sm = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, AlbedoColor = c * 6 }; _disc[b.Id] = sm; n.AddChild(new MeshInstance3D { Mesh = sphere, MaterialOverride = sm }); n.AddChild(_glare[b.Id] = new MeshInstance3D { Mesh = new QuadMesh { Size = new(11, 11) }, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, BillboardKeepScale = true, BlendMode = BaseMaterial3D.BlendModeEnum.Add, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoTexture = Corona(), AlbedoColor = new(c, 0.8f) } }); }
            else
            {
                var m = new ShaderMaterial { Shader = Mats.Sh("planet") }; var (a, c, d) = Pal[(int)b.Kind]; var h = (b.Seed % 100 - 50) / 900f; Color J(string s) { var k = new Color(s); return Color.FromHsv(Mathf.PosMod(k.H + h, 1), k.S, k.V); } m.SetShaderParameter(Sn.Of("kind"), (int)b.Kind); m.SetShaderParameter(Sn.Of("seed"), b.Seed % 1000 * 0.37f); m.SetShaderParameter(Sn.Of("c0"), J(a)); m.SetShaderParameter(Sn.Of("c1"), J(c)); m.SetShaderParameter(Sn.Of("c2"), J(d)); m.SetShaderParameter(Sn.Of("sun_col"), Light.Lit(b.Sma > 0 ? Orbit(w, b) : 1e11)); float at = b.Kind is BodyKind.Gas or BodyKind.IceGiant ? 0.6f : b.Atmosphere ? b.Kind == BodyKind.Ocean ? 1 : 0.7f : 0; var ac = b.Kind switch { BodyKind.Desert => new Color("d8935a"), BodyKind.Gas => new Color("e8c79a"), BodyKind.Ice => new Color("a8d0ea"), _ => new Color("5a9bff") }; m.SetShaderParameter(Sn.Of("atmo"), at); m.SetShaderParameter(Sn.Of("atmo_col"), ac); ms.Add(m); n.AddChild(new MeshInstance3D { Mesh = sphere, MaterialOverride = m });
                if (at > 0) { var hm = new ShaderMaterial { Shader = Mats.Sh("halo") }; hm.SetShaderParameter(Sn.Of("col"), ac); hm.SetShaderParameter(Sn.Of("strength"), at); ms.Add(hm); n.AddChild(new MeshInstance3D { Mesh = sphere, MaterialOverride = hm, Scale = Vector3.One * 1.035f }); }
                if (b.Rings) { var rm = new ShaderMaterial { Shader = Mats.Sh("ring") }; rm.SetShaderParameter(Sn.Of("seed"), (float)(b.Seed % 77)); rm.SetShaderParameter(Sn.Of("col"), J(c)); ms.Add(rm); n.AddChild(_rings[b.Id] = new MeshInstance3D { Mesh = new PlaneMesh { Size = new(2, 2) }, MaterialOverride = rm }); }
            }
            foreach (var c in n.GetChildren()) if (c is GeometryInstance3D g) g.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off;  // so far away that they would stretch the sun's shadow map until the hull stopped casting one
            _b.Add(n); _m.Add(ms.ToArray());
        }
        _sky = new ShaderMaterial { Shader = Mats.Sh("sky") }; SkyParam("seed", (float)(w.Seed % 97)); Env = new Godot.Environment { BackgroundMode = Godot.Environment.BGMode.Sky, Sky = new Sky { SkyMaterial = _sky, ProcessMode = Sky.ProcessModeEnum.Realtime, RadianceSize = Sky.RadianceSizeEnum.Size256 }, AmbientLightSource = Godot.Environment.AmbientSource.Color, AmbientLightColor = Light.Ambient().c, AmbientLightEnergy = Light.Ambient().e, ReflectedLightSource = Godot.Environment.ReflectionSource.Disabled, TonemapMode = Godot.Environment.ToneMapper.Agx, TonemapExposure = 1.15f, SsaoEnabled = true, SsaoRadius = 0.7f, SsaoIntensity = 2.6f, SsilEnabled = true, SsilIntensity = 0.8f, SsrEnabled = false, GlowEnabled = true, GlowIntensity = 0.7f, GlowStrength = 0.95f, GlowBloom = 0.03f, GlowHdrThreshold = 1.1f, GlowBlendMode = Godot.Environment.GlowBlendModeEnum.Additive };
        Env.VolumetricFogEnabled = true; Env.VolumetricFogDensity = 0; Env.VolumetricFogLength = 40; Env.VolumetricFogAlbedo = new(0.9f, 0.9f, 0.95f); Env.VolumetricFogAmbientInject = 0; AddChild(new WorldEnvironment { Environment = Env }); Sun = new DirectionalLight3D { ShadowEnabled = true, DirectionalShadowMaxDistance = 260, DirectionalShadowBlendSplits = true, LightEnergy = 2.6f, LightColor = Light.Col, LightAngularDistance = Light.Angle(1e11), ShadowBias = 0.04f, ShadowNormalBias = 1.4f, LightVolumetricFogEnergy = 0.008f }; AddChild(Sun);
        if (!Light.Home && w.Sys.Bodies.Skip(1).FirstOrDefault(x => x.Kind == BodyKind.Star) is { } two) { AddChild(_sun2 = new DirectionalLight3D { ShadowEnabled = false, LightColor = StarLight.Of(two.TempK), LightEnergy = 0, LightVolumetricFogEnergy = 0 }); _sun2.SetMeta("star", two.Id); }   /* a companion far out: a faint second light from another quarter of the sky */
        _dust = new SpaceDust(); AddChild(_dust);
        _streak = new ShaderMaterial { Shader = new Shader { Code = "shader_type spatial; render_mode unshaded, blend_add, cull_disabled, shadows_disabled, depth_draw_never; uniform float a = 0.0; float h(float x){return fract(sin(x*127.1)*43758.5);} void fragment(){ float c = floor(UV.x*220.0); float s = h(c); float v = fract(UV.y*(0.5+s) + TIME*(1.2+s*2.5)); float l = smoothstep(0.985-s*0.05,1.0,v)*step(0.55,h(c+9.0)); float e = smoothstep(0.0,0.25,UV.y)*smoothstep(1.0,0.7,UV.y); ALBEDO = mix(vec3(0.5,0.7,1.0),vec3(0.9,0.7,1.0),s)*l*a*e*2.2; }" } }; Stars(w); _tunnel = new MeshInstance3D { Mesh = new CylinderMesh { TopRadius = 45, BottomRadius = 45, Height = 900, CapTop = false, CapBottom = false, RadialSegments = 64 }, MaterialOverride = _streak, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(_tunnel);
    }
    /// <summary>A body's distance from its star now, in metres: a moon's is its planet's.</summary>
    static double Orbit(World w, Body b) => Math.Max((w.BodyNow[b.Id] - w.BodyNow[0]).Length, 1e9);
    /// <summary>Each star's disc and glare as they look from here, and the companion's faint light: away from home only, where they follow the star's kind and the distance.</summary>
    void Discs(World w, D3 eye, Quat inv, Vector3 cam)
    {
        foreach (var (i, g) in _glare)
        {
            var b = w.Sys.Bodies[i]; var k = i == 0 ? w.Sys.Sun ?? StarKind.Sun : StarKind.Main(b.Mu / (StarSystem.G * 1.989e30)); double m = (w.BodyNow[i] - eye).Length; var (disc, glare, halo) = StarLight.Disc(k, b.R * (i == 0 ? _swell : 1), m); var c = StarLight.Of(b.TempK); _disc[i].AlbedoColor = c * disc; if (g.MaterialOverride is StandardMaterial3D gm) gm.AlbedoColor = new(c * halo, k.Giant ? 1 : 0.8f);   /* a giant's glow is its swollen outer air: thick and close round the disc */
            float R = _b[i].Scale.X, at = _b[i].Position.DistanceTo(cam); if (R > 0 && at > 0) g.Scale = Vector3.One * Mathf.Max(glare * at * 2 / (11 * R), 1.05f);
        }
        if (_sun2 != null) { int j = (int)_sun2.GetMeta("star"); var d = (inv * (w.BodyNow[j] - eye).Norm()).V(); _sun2.LookAtFromPosition(Vector3.Zero, -d, Mathf.Abs(d.Y) > 0.95f ? Vector3.Right : Vector3.Up); _sun2.LightEnergy = StarLight.Level * 0.04f * (float)Math.Pow(StarLight.Seen(w.Sys.Bodies[j].TempK), 0.6) * _in; _sun2.Visible = _sun2.LightEnergy > 0.004f; }
    }
    static GradientTexture2D Corona() => new() { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 256, Height = 256, Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0.35f), new Color(1, 1, 1, 0.06f), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 0.14f, 0.4f, 1f } } };
    public static Color StarCol(double t) => t < 4200 ? new("ffb98a") : t < 5200 ? new("ffd9b0") : t < 6300 ? new("fff2e0") : new("dfe8ff");

    public static int Detail = 2;
    /// <summary>The body whose ground is being drawn in chunks (<see cref="GroundView"/>), so its sphere is not; and how far out the other bodies are pushed so that ground pulled in toward the eye stays in front of them (0 for the usual 26 km).</summary>
    public int Under = -1; public float Behind;
    /// <summary>How much of the sun the eye sees past the body whose ground is drawn, 0.002 to 1. The sun light is dimmed by it for everything; the ground divides it back out and lays its own shadow, so ground still in the sun stays lit while the eye is in the dark.</summary>
    public static float EyeSun = 1; float _in = 1;
    /// <summary>How much of the sun's disc body i leaves uncovered for the eye: a soft edge about a degree wide as the sun goes behind its limb, not a switch.</summary>
    static double SunSeen(World w, D3 eye, int i)
    {
        var b = w.Sys.Bodies[i]; var d = w.BodyNow[i] - eye; var to = w.BodyNow[0] - eye; double r = d.Length, tl = to.Length; if (b.Landable && r <= b.R) r = b.R * (1 + 1e-9);   /* on ground below the mean radius: the horizon is still level */ if (r <= b.R || tl < r) return r <= b.R ? 0 : 1;   /* inside it, or it is beyond the sun */
        double limb = Math.Asin(Math.Min(1, b.R / r)), apart = Math.Acos(Math.Clamp(d.Dot(to) / (r * tl), -1, 1)), half = Math.Max(w.Sys.Bodies[0].R / tl, 0.0087); double x = Math.Clamp((apart - limb + half) / (2 * half), 0, 1); return x * x * (3 - 2 * x);
    }
    /// <summary>Puts a map baked from a landable body's own ground on its sphere, so it matches the chunks that take over from it.</summary>
    public void Map(int i, Texture2D albedo, Texture2D normal) { var m = _m[i][0]; m.SetShaderParameter(Sn.Of("albedo_map"), albedo); m.SetShaderParameter(Sn.Of("normal_map"), normal); m.SetShaderParameter(Sn.Of("use_map"), true); m.SetShaderParameter(Sn.Of("map_gain"), 2.6f); }
    /// <summary>The sunlight where the eye is, dimmed and reddened by the air it has come through.</summary>
    public void Dim(Vector3 k) { var c = Light.Col; Sun.LightColor = new(c.R * k.X, c.G * k.Y, c.B * k.Z); }
    /// <summary>How much of a body's air <see cref="AirView"/> draws (0 to 1), so its sphere leaves that out; and its clouds, for when the sphere draws them.</summary>
    public void Drawn(int i, float air, float cover, float hours, float radius) { foreach (var m in _m[i]) { m.SetShaderParameter(Sn.Of("air_drawn"), air); m.SetShaderParameter(Sn.Of("cover"), cover); m.SetShaderParameter(Sn.Of("hours"), hours); m.SetShaderParameter(Sn.Of("radius"), radius); } }
    /// <param name="inv">rotation from system space into the frame everything is drawn in</param>
    public void Sync(World w, D3 eye, Quat inv, Vector3 cam, Ship? ship, float dt)
    {
        if (Env.SsilEnabled != (Detail == 2)) Env.SsilEnabled = Detail == 2; if (Env.SsaoEnabled != (Detail > 0)) Env.SsaoEnabled = Detail > 0; var order = Enumerable.Range(0, _b.Count).OrderBy(i => (w.BodyNow[i] - eye).Length).ToList(); var sunDir = (inv * (w.BodyNow[0] - eye).Norm()).V(); Sun.LookAtFromPosition(Vector3.Zero, -sunDir, Mathf.Abs(sunDir.Y) > 0.95f ? Vector3.Right : Vector3.Up);
        double lit = 1, litUnder = 1, push = 0; for (int k = 0; k < order.Count; k++)
        {
            int i = order[k]; var b = w.Sys.Bodies[i]; var d = w.BodyNow[i] - eye; double dist = d.Length, at0 = (Behind > 0 ? Behind + k * 2000 : 26000 + k * 9000) + push, fr = Math.Min(b.R / dist, 0.999), at = Behind > 0 ? at0 : Math.Min(Math.Max(at0, 21000 / (1 - fr)), 250000 / (1 + fr)), s = at / dist; push += Math.Max(0, at - at0);   /* a near world's face kept past 21 km, where the drawn air (shaders/air.gdshader) takes depth as a real thing in front of it and would cut a hard disc out of the air; those beyond kept behind it */ _b[i].Position = cam + (inv * d * s).V(); float R = (float)Math.Max(b.R * s * (i == 0 ? _swell : 1), i == 0 ? (Light.Home ? 60 : at * 0.0042) : b.Kind == BodyKind.Star ? at * 0.0009 : 4);   /* away from home a far star is still drawn as big as the sun from about one AU, as an adapted eye sees it, so it blooms as the brightest thing in the sky */ _b[i].Scale = Vector3.One * R; _b[i].Visible = R < at && i != Under;
            if (i > 0) { var bs = (inv * (w.BodyNow[0] - w.BodyNow[i]).Norm()).V(); var spin = new Basis((inv * Quat.Axis(D3.Right, b.Tilt) * Quat.Axis(D3.Up, w.Now / b.Spin * 2 * Math.PI)).Inv().Q()); foreach (var m in _m[i]) { m.SetShaderParameter(Sn.Of("sun_dir"), bs); m.SetShaderParameter(Sn.Of("spin"), spin); m.SetShaderParameter(Sn.Of("time"), (float)(w.Now % 100000)); m.SetShaderParameter(Sn.Of("center"), _b[i].Position); m.SetShaderParameter(Sn.Of("planet_r"), R); } if (_rings.TryGetValue(i, out var rg)) rg.Basis = new Basis(inv.Q()) * Basis.FromEuler(new((float)b.Tilt, 0, 0.1f)).Scaled(Vector3.One * 2.3f);   /* the rings lie in the world's own plane, turned into the frame everything is drawn in like the world itself */ var f = SunSeen(w, eye, i); if (i == Under) litUnder = f; else lit *= f; }
        }
        _in = Mathf.MoveToward(_in, Indoors ? 0 : 1, dt * 3); EyeSun = (float)Math.Max(litUnder, 0.002); double fromSun = (w.BodyNow[0] - eye).Length; Sun.LightEnergy = StarLight.Level * Light.At(fromSun) * _in * (float)lit * EyeSun; if (!Light.Home) { Sun.LightAngularDistance = Light.Angle(fromSun); Discs(w, eye, inv, cam); } Sun.Visible = Sun.LightEnergy > 0.004f * Light.At(fromSun); _sky.SetShaderParameter(Sn.Of("to_space"), new Basis(inv.Inv().Q())); _sky.SetShaderParameter(Sn.Of("bright"), Indoors ? 0.0f : 1.0f);
        bool sc = ship?.Super == Sc.On, jt = ship?.Jumping == 2; _warp = Mathf.MoveToward(_warp, jt ? 1 : sc ? Mathf.Clamp((float)(Math.Log10(ship!.ScSpeed + 1) - 3.5) / 5, 0.08f, 1) : 0, dt * (sc || jt ? 1 : 5)); Far(inv, cam); HoleSync(w, eye, inv, cam);   /* dropping out is sudden */ _streak.SetShaderParameter(Sn.Of("a"), _warp); _tunnel.Visible = _warp > 0.01f;
        if (ship != null) { var q = (inv * ship.Rot).Q(); var sp = (inv * (ship.Pos - eye)).V() + cam; _tunnel.Transform = new Transform3D(new Basis(q) * new Basis(Vector3.Right, Mathf.Pi / 2), sp); var v = (inv * (ship.Vel - ship.RefVel)).V(); float sl = v.Length(); var nb = w.Sys.Bodies[order[0]]; bool airy = Air.Density(nb, (w.BodyNow[order[0]] - eye).Length - nb.R) > 1e-4; _dust.Step(cam, v, !Indoors && !airy && ship.Dock == DockState.Free, sc ? ship.ScSpeed : 0, dt);   /* in a world's air the air has its own look */ } else _dust.Step(cam, Vector3.Zero, false, 0, dt);
    }
}
