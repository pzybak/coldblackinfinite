using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The air of the world the eye is near: sky, haze, sunsets and clouds in one layer over the picture (shaders/air.gdshader), the sunlight and skylight that come through it for everything below, dust, rain and snow on the wind, and the glow round a hull that comes in fast.
/// What the air does to light is worked out from the same pressure, scale height and gas the ship flies in (<see cref="Air"/>).</summary>
public partial class AirView : Node3D
{
    // ---- tuning
    /// <summary>The air is drawn in full within this many radii of a body's centre, and not at all beyond the second: past that the far sphere's own rim does.</summary>
    /// <summary>Within None radii of a world the air is drawn on the screen, fully from Full in, eased over time too: the halo shell and the planet's own clouds give way to it while the world is still small in the sky, so the change does not show as the air popping in on a pass in supercruise.</summary>
    const double Full = 20, None = 40; float _wt; int _wi = -1;
    /// <summary>Sunlight on a surface square to it, as the light in <see cref="SpaceView"/> gives it.</summary>
    const float SunLevel = 2.6f;

    /// <summary>What a body's air does to light, per km at the ground: scattered by the gas; scattered and lost by dust and droplets; their scale heights in km, how far the haze throws light forward; and the clouds: cover 0 to 1, height in km, colour.</summary>
    public sealed record Optics(Vector3 Ray, double RayH, Vector3 Haze, Vector3 HazeOut, double HazeH, float HazeG, double Cover, double CloudH, Vector3 CloudCol);
    static readonly Dictionary<Body, Optics> _optics = new();
    public static Optics Of(Body b)
    {
        if (_optics.TryGetValue(b, out var o)) return o; double h = b.ScaleH / 1000, rho = Air.Density(b, 0); var gas = Hex(b.AirCol); var r = new Vector3(5.8e-3f, 13.5e-3f, 33.1e-3f) * (float)(Math.Min(rho, 12) / 1.2 * (b.Kind == BodyKind.Desert ? 1.4 : 1));
        Vector3 C(double k) => new((float)(gas.R * k), (float)(gas.G * k), (float)(gas.B * k)); static Vector3 G(double k) => Vector3.One * (float)k; double bar = b.SurfaceP / 1e5; var roll = new Rng(Rng.Hash((ulong)b.Seed, "clouds")); double u = roll.Unit();
        if (b.SurfaceP > Air.LandP) { double t = 3 / h; o = new(r * 0.3f, h, C(t), G(t * 1.02), h, 0.6f, 0.95, Math.Min(h * 3, 50), new(0.9f, 0.82f, 0.62f)); }
        else if (b.Kind == BodyKind.Ocean) o = new(r, h, G(0.05), G(0.054), 1.3, 0.76f, 0.35 + 0.35 * u, 2.6, G(0.95));
        else if (b.Kind == BodyKind.Ice) { double t = (0.18 + 0.35 * Math.Min(1, bar / 3)) / h; o = new(r, h, C(t * 0.45) + G(t * 0.5), G(t * 1.05), h, 0.62f, 0.2 + 0.35 * u, 4.5, new(0.93f, 0.88f, 0.8f)); }
        else { double t = (0.25 + 0.4 * Math.Min(1, bar / 0.3)) / h; o = new(r, h, C(t * 0.75) + G(t * 0.2), G(t * 1.04), h, 0.66f, 0.05 + 0.25 * u * Math.Min(1, bar * 4), 9, new(0.9f, 0.86f, 0.82f)); }
        return _optics[b] = o;
    }
    static Color Hex(uint c) => new Color(((c >> 16) & 255) / 255f, ((c >> 8) & 255) / 255f, (c & 255) / 255f).SrgbToLinear();

    World _w = null!; SpaceView _space = null!; GroundView _ground = null!; ShaderMaterial _m = null!, _plasma = null!; MeshInstance3D _sheet = null!, _shock = null!; CpuParticles3D _blow = null!; StandardMaterial3D _speck = null!; float _heat, _shade = 1;
    /// <summary>The colour and strength of skylight where the eye is, zero out of any air; how hard the wind blows past the eye, m/s; how rough the weather is, 0 to 1.</summary>
    public Vector3 SkyLight; public float Wind, Storm;
    public void Setup(World w, SpaceView space, GroundView ground)
    {
        _w = w; _space = space; _ground = ground; _m = new ShaderMaterial { Shader = Mats.Sh("air"), RenderPriority = -120 }; AddChild(_sheet = new MeshInstance3D { Mesh = new QuadMesh { Size = new(2, 2) }, MaterialOverride = _m, ExtraCullMargin = 16384, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        _plasma = new ShaderMaterial { Shader = Mats.Sh("plasma") }; AddChild(_shock = new MeshInstance3D { Mesh = new SphereMesh { Radius = 1, Height = 2, RadialSegments = 48, Rings = 32 }, MaterialOverride = _plasma, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false });
        _speck = new StandardMaterial3D { Transparency = BaseMaterial3D.TransparencyEnum.Alpha, ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, AlbedoTexture = ShipView.Soft() };
        AddChild(_blow = new CpuParticles3D { Amount = 700, Lifetime = 2.2, Preprocess = 2, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new(16, 7, 16), Gravity = Vector3.Zero, LocalCoords = false, Spread = 4, Emitting = false, Visible = false, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Mesh = new QuadMesh { Size = new(0.03f, 0.03f), Material = _speck } });
    }
    /// <summary>Air between a height (km) and the sun at this sine over the horizon, in scale heights; the shader has the same sum.</summary>
    static double Column(double R, double h, double mu, double sc)
    {
        double x = (R + h) / sc, c = Math.Sqrt(Math.PI / 2 * x), d = Math.Exp(-Math.Max(h, 0) / sc); if (mu >= 0) return d * c / ((c - 1) * mu + 1);
        double s = Math.Sqrt(Math.Max(1 - mu * mu, 1e-9)); return 2 * Math.Sqrt(Math.PI / 2 * x * s) * Math.Exp(Math.Clamp((R - (R + h) * s) / sc, -60, 12)) - d * c / ((c - 1) * -mu + 1);
    }
    static Vector3 Through(Optics o, double R, double h, double mu) { double a = o.RayH * Column(R, h, mu, o.RayH), b = o.HazeH * Column(R, h, mu, o.HazeH); float E(float r, float z) => (float)Math.Exp(-Math.Min(60, r * a + z * b)); return new(E(o.Ray.X, o.HazeOut.X), E(o.Ray.Y, o.HazeOut.Y), E(o.Ray.Z, o.HazeOut.Z)); }

    /// <param name="inv">rotation from system space into the frame everything is drawn in</param><param name="outside">nothing over the eye but sky</param>
    public void Sync(World w, D3 eye, Quat inv, Vector3 cam, Ship? ship, bool outside, float dt)
    {
        int i = -1; double near = double.MaxValue; foreach (var x in w.Sys.Bodies) if (x.SurfaceP > 0 && x.Kind is not (BodyKind.Gas or BodyKind.IceGiant) && (w.BodyNow[x.Id] - eye).Length / x.R is var q && q < None && q < near) { near = q; i = x.Id; }
        float tw = i < 0 ? 0 : (float)Math.Clamp((None - near) / (None - Full), 0, 1); _wt = i != _wi ? tw : Mathf.MoveToward(_wt, tw, dt * 0.6f); _wi = i;
        foreach (var x in w.Sys.Bodies) if (x.SurfaceP > 0) _space.Drawn(x.Id, x.Id == i ? _wt : 0, x.Landable ? (float)Of(x).Cover : 0, (float)(w.Now / 3600), (float)(x.R / 1000));
        Deep(w, eye, dt); _sheet.Visible = i >= 0; SkyLight = Vector3.Zero; Wind = Storm = 0; var star = _space.Light.Col; var sunTint = new Vector3(star.R, star.G, star.B); var dim = Vector3.One; Shock(w, ship, eye, inv, cam, dt); if (i < 0) { _space.Dim(dim); _ground.Light(null, SkyLight, 1, D3.Up, 0); Blow(null, default, outside); return; }
        var b = w.Sys.Bodies[i]; var o = Of(b); sunTint *= _space.Light.At((w.BodyNow[i] - w.BodyNow[0]).Length);   /* the star's light as strong as it is at this world: its sky and sunsets take the star's colour */ var d = w.BodyNow[i] - eye; double R = b.R / 1000, alt = d.Length / 1000 - R; var up = -d.Norm(); var sun = (w.BodyNow[0] - w.BodyNow[i]).Norm(); double mu = up.Dot(sun); var turn = w.BodyRot(i, w.Now).Inv(); var n = turn * up; var (wl, storm) = w.Weather(i, n, alt * 1000, w.Now); float weight = _wt, hours = (float)(w.Now / 3600), seed = b.Seed % 1000 * 0.37f;
        double cover = o.Cover; bool low = alt * 1000 < Air.Top(b); float dusty = b.Kind == BodyKind.Desert && low ? 1 + 5 * (float)(storm * storm * Math.Exp(-alt / o.HazeH)) : 1;   /* a dust storm thickens the air round about */
        _m.SetShaderParameter(Sn.Of("center"), (inv * d * 0.001).V()); _m.SetShaderParameter(Sn.Of("height"), (float)alt); _m.SetShaderParameter(Sn.Of("radius"), (float)R); _m.SetShaderParameter(Sn.Of("top"), (float)(Math.Min(Air.Top(b) / 1000, o.RayH * 9))); _m.SetShaderParameter(Sn.Of("ray"), o.Ray); _m.SetShaderParameter(Sn.Of("ray_h"), (float)o.RayH); _m.SetShaderParameter(Sn.Of("haze"), o.Haze * dusty); _m.SetShaderParameter(Sn.Of("haze_out"), o.HazeOut * dusty); _m.SetShaderParameter(Sn.Of("haze_h"), (float)o.HazeH); _m.SetShaderParameter(Sn.Of("haze_g"), o.HazeG);
        _m.SetShaderParameter(Sn.Of("sun_dir"), (inv * sun).V()); _m.SetShaderParameter(Sn.Of("sun"), sunTint * SunLevel * Mathf.Pi); _m.SetShaderParameter(Sn.Of("to_body"), new Basis((turn * inv.Inv()).Q())); _m.SetShaderParameter(Sn.Of("weight"), weight); bool chunks = _space.Under == i; _m.SetShaderParameter(Sn.Of("chunks"), chunks); _m.SetShaderParameter(Sn.Of("near_km"), (float)(GroundView.Near / 1000)); _m.SetShaderParameter(Sn.Of("squeeze"), (float)_ground.Squeeze);
        _m.SetShaderParameter(Sn.Of("cloud_h"), (float)o.CloudH); _m.SetShaderParameter(Sn.Of("cover"), (float)cover); _m.SetShaderParameter(Sn.Of("seed"), seed); _m.SetShaderParameter(Sn.Of("hours"), hours); _m.SetShaderParameter(Sn.Of("cloud_col"), o.CloudCol); var vp = GetViewport(); _m.SetShaderParameter(Sn.Of("pix"), 2 * Mathf.Tan(Mathf.DegToRad((vp.GetCamera3D()?.Fov ?? 75) / 2)) / Mathf.Max(1, vp.GetVisibleRect().Size.Y));
        // light for what is down in it: the sun through the air and the cloud between, and the sky's own
        double hk = Math.Max(alt, 0); if (low) dim = Through(dusty > 1 ? o with { HazeOut = o.HazeOut * dusty } : o, R, hk, mu); float shade = 1;
        if (cover > 0 && alt < o.CloudH && mu > 0.02) { var ns = turn * sun; shade = 1 - 0.8f * (float)Cover((n + (ns - n * mu) * (o.CloudH / (R * Math.Max(mu, 0.06)))).Norm(), seed, cover, hours, R, 0.4); } _shade = Mathf.Lerp(_shade, shade, 1 - Mathf.Exp(-dt * 4));
        { double thin = Math.Exp(-hk / o.RayH), lit = Math.Max(mu, 0) + 0.06 * Math.Exp(-Math.Max(0, Math.Abs(mu) * 14)) * (mu < 0 ? 1 : 0.5); if (mu < -0.2) lit = 0; float S(float r, float z, float zo, float c) { double t = (r * o.RayH + z * o.HazeH) * thin, lost = (zo - z) * o.HazeH * thin; return (float)(SunLevel * c * lit * 0.62 * (1 - Math.Exp(-t / Math.Max(lit, 0.12))) * Math.Exp(-lost)); }
          SkyLight = new(S(o.Ray.X, o.Haze.X, o.HazeOut.X, sunTint.X), S(o.Ray.Y, o.Haze.Y, o.HazeOut.Y, sunTint.Y), S(o.Ray.Z, o.Haze.Z, o.HazeOut.Z, sunTint.Z)); float grey = (SkyLight.X + SkyLight.Y + SkyLight.Z) / 3; if (alt < o.CloudH) { float k = (1 - _shade) * 0.9f; SkyLight = SkyLight.Lerp(Vector3.One * (grey + SunLevel * 0.14f * (float)Math.Max(mu, 0)), k); } if (!low) SkyLight = Vector3.Zero; }
        _space.Dim(dim * _shade); _ground.Light(b, SkyLight, _shade, turn * sun, hours);
        Storm = (float)storm; Wind = (float)wl.Length; Blow(chunks && alt < 4 ? b : null, (inv * (turn.Inv() * wl)).V(), outside && ship == null);
    }
    /// <summary>Under a giant's cloud tops: nothing but its own air all round, thicker and darker the deeper, and the sky gone.</summary>
    void Deep(World w, D3 eye, float dt)
    {
        double depth = 0; Body? g = null; foreach (var x in w.Sys.Bodies) if (Air.Giant(x) && x.R - (w.BodyNow[x.Id] - eye).Length is var dd && dd > depth) { depth = dd; g = x; }
        var e = _space.Env; if (g == null) { if (e.FogEnabled) e.FogEnabled = false; return; } double k = depth / g.ScaleH; float lit = (float)Math.Exp(-k * 0.9), thick = (float)(1 - Math.Exp(-k * 1.5));
        var c = Hex(g.AirCol); e.FogEnabled = true; e.FogMode = Godot.Environment.FogModeEnum.Exponential; e.FogLightColor = new Color(c.R * lit, c.G * lit, c.B * lit); e.FogDensity = 0.00004f + 0.004f * thick; e.FogSkyAffect = 1; e.FogLightEnergy = 1; e.FogSunScatter = 0.3f * lit;
        _space.Dim(Vector3.One * (float)Math.Exp(-k * 1.2));
    }
    /// <summary>Dust, rain or snow going by on the wind, for an eye out in it.</summary>
    void Blow(Body? b, Vector3 wind, bool show)
    {
        bool rain = b?.Kind == BodyKind.Ocean && b.SurfaceT > 273, on = show && b != null && (b.Kind == BodyKind.Desert ? Wind > 5 : Storm > 0.35f); if (_blow.Emitting != on) { _blow.Emitting = on; _blow.Visible = on; } if (!on) return;
        var light = SkyLight * 0.7f + Vector3.One * 0.02f; var c = b!.Kind == BodyKind.Desert ? Hex(b.AirCol) : new Color(0.8f, 0.82f, 0.85f); _speck.AlbedoColor = new(Mathf.Min(1, c.R * light.X * 1.4f), Mathf.Min(1, c.G * light.Y * 1.4f), Mathf.Min(1, c.B * light.Z * 1.4f), rain ? 0.3f : 0.55f); var fall = Vector3.Down * (rain ? 9 : b.Kind == BodyKind.Desert ? 0.2f : 1.4f); var v = wind + fall; float s = v.Length();
        ((QuadMesh)_blow.Mesh).Size = rain ? new(0.012f, 0.35f) : b.Kind == BodyKind.Desert ? new(0.025f, 0.025f) : new(0.035f, 0.035f); _blow.Direction = v / Mathf.Max(s, 0.1f); _blow.InitialVelocityMin = s * 0.8f; _blow.InitialVelocityMax = s * 1.15f; _speck.BillboardMode = rain ? BaseMaterial3D.BillboardModeEnum.FixedY : BaseMaterial3D.BillboardModeEnum.Particles; _blow.Position = GetViewport().GetCamera3D().Position - v * 0.6f;
    }
    void Shock(World w, Ship? s, D3 eye, Quat inv, Vector3 cam, float dt)
    {
        _heat = Mathf.Lerp(_heat, s is { Landed: false } ? Mathf.Clamp(((float)s.Skin - 750) / 650, 0, 1.2f) : 0, 1 - Mathf.Exp(-dt * 2)); _shock.Visible = _heat > 0.01f; if (!_shock.Visible || s == null || w.AirAt(s) is not { } a || a.through.Length < 50) { _shock.Visible = false; return; }
        _plasma.SetShaderParameter(Sn.Of("heat"), _heat); var dir = (inv * a.through.Norm()).V(); var box = s.Def.Envelope; var l = s.Rot.Inv() * a.through.Norm(); float along = (float)(Math.Abs(l.X) * box.Size.X + Math.Abs(l.Y) * box.Size.Y + Math.Abs(l.Z) * box.Size.Z) / 2, wide = (float)Math.Sqrt(Math.Max(1, box.Size.Length * box.Size.Length / 4 - along * along));
        var basis = Basis.LookingAt(dir, Mathf.Abs(dir.Y) > 0.95f ? Vector3.Right : Vector3.Up); _shock.Transform = new Transform3D(basis.ScaledLocal(new(wide * 1.15f, wide * 1.15f, along * 2.2f + 3)), (inv * (s.Pos + s.Rot * box.Center - eye)).V() + cam - dir * along * 0.8f);
    }

    // ---- the cloud sheet, as shaders/clouds.gdshaderinc has it
    static double H(int x, int y, int z) { uint n = ((uint)x * 1597334673u ^ (uint)y * 3812015801u ^ (uint)z * 2798796415u) * 1597334673u; n = (n ^ (n >> 15)) * 2246822519u; n ^= n >> 13; return (n >> 8) / 16777215.0; }
    static double N(D3 p)
    {
        int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y), z = (int)Math.Floor(p.Z); double fx = p.X - x, fy = p.Y - y, fz = p.Z - z; fx *= fx * (3 - 2 * fx); fy *= fy * (3 - 2 * fy); fz *= fz * (3 - 2 * fz); static double L(double a, double b, double t) => a + (b - a) * t;
        return L(L(L(H(x, y, z), H(x + 1, y, z), fx), L(H(x, y + 1, z), H(x + 1, y + 1, z), fx), fy), L(L(H(x, y, z + 1), H(x + 1, y, z + 1), fx), L(H(x, y + 1, z + 1), H(x + 1, y + 1, z + 1), fx), fy), fz);
    }
    public static double Cover(D3 p, double seed, double cover, double hours, double radius, double km)
    {
        if (cover <= 0) return 0; var q = new D3(p.X * 3.5 + seed + hours * 0.006, p.Y * 6 + seed, p.Z * 3.5 + seed + hours * 0.004); double s = 0, a = 0.5, sum = 0, wave = radius / 4, w = 1.1 * (N(q * 0.7 + new D3(3, 3, 3)) - 0.5); q += new D3(w, w, w);
        for (int i = 0; i < 12; i++) { double k = Math.Clamp(wave / km - 1.5, 0, 1); if (k <= 0) break; s += a * k * (N(q) - 0.5); sum += a * a; q = new D3(-0.8 * q.Y - 0.6 * q.Z, 0.8 * q.X + 0.36 * q.Y - 0.48 * q.Z, 0.6 * q.X - 0.48 * q.Y + 0.64 * q.Z) * 2.13 + new D3(7.1, 7.1, 7.1); wave /= 2.13; a *= 0.76; }
        double v = s / Math.Sqrt(sum), from = 0.26 + (-0.2 - 0.26) * cover, t = Math.Clamp((v - from) / 0.2, 0, 1); return t * t * (3 - 2 * t);
    }
}
