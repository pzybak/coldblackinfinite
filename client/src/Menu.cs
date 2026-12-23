using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What is behind the main menu: the Kestrel, adrift on the night side of a giant planet as the star comes up. Same sky, planet and ship as in the game.</summary>
public partial class MenuScene : Node3D
{
    public Camera3D Cam = null!; World _w = null!; SpaceView _space = null!; ShipView _ship = null!; Body _b = null!; readonly List<(DirectionalLight3D l, float e)> _lit = new(); ShaderMaterial _glare = null!; float _t; public Vector2 SunUv = new(0.8f, 0.4f); public float Light;
    /// <summary>The shot: system seed, distance in planet radii, camera yaw, pitch, roll, height of the star over the edge, ship x y z, ship yaw, pitch, roll, field of view, thrust. Set CB_MENU to 14 numbers to try another.</summary>
    static float[] K = { 23, 1.9f, 17, -6, -10, 1.3f, 11, -5.5f, -60, -42, 12, 14, 38, 5 };
    public override void _Ready()
    {
        if (OS.GetEnvironment("CB_MENU") is { Length: > 0 } e) K = e.Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        _w = World.Create((ulong)K[0], "", false); _b = _w.Sys.Bodies.FirstOrDefault(b => b.Kind == BodyKind.Gas && b.Rings) ?? _w.Sys.Bodies[^1]; var s = _w.Ships[0]; foreach (var f in s.Faults.ToList()) s.Repair(f); s.D("heater").Circuit = 1; s.Breakers[2].Closed = true; s.Rooms[7].Valve = 1; s.Rooms[7].Gas = 60; s.LightLevel = 100; for (int i = 0; i < 90; i++) _w.Tick();
        _space = new(); AddChild(_space); _space.Setup(_w); _ship = new ShipView { S = s }; AddChild(_ship);
        // Stage lighting for the ship: a hard warm edge from the star's side, and a little cold light on the side that faces us.
        void Lit(Vector3 from, string col, float e, bool sh) { var l = new DirectionalLight3D { LightColor = new(col), LightEnergy = e, ShadowEnabled = sh, SkyMode = DirectionalLight3D.SkyModeEnum.LightOnly }; AddChild(l); l.LookAtFromPosition(from, Vector3.Zero, Vector3.Up); _lit.Add((l, e)); } Lit(new(0.5f, 0.75f, -0.75f), "ffcf9c", 4.2f, true); Lit(new(-0.8f, 0.25f, 0.6f), "7f9fc0", 0.3f, false);
        _glare = new ShaderMaterial { Shader = Mats.Sh("glare"), RenderPriority = 5 }; AddChild(new MeshInstance3D { Mesh = new QuadMesh { Size = new(900, 900) }, Position = new(0, 0, -1000), MaterialOverride = _glare, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }); _Process(0);
    }
    public override void _Process(double delta)
    {
        float dt = (float)Math.Min(delta, 0.1); _t += dt; float Rd(int i) => Mathf.DegToRad(K[i]); var s = _w.Ships[0];
        // Drawn with the star straight ahead (-Z) and the planet below it. The star clears the edge in the first seconds, then hangs there.
        double rise = 1 - Math.Exp(-_t / 2.2), dist = _b.R * K[1], edge = Math.Asin(1 / K[1]), th = edge + Mathf.DegToRad((float)(-1.0 + (1.0 + K[5]) * rise)) + Math.Sin(_t * 0.02) * 0.004;
        var c = _w.BodyNow[_b.Id]; var sun = (_w.BodyNow[0] - c).Norm(); var up = sun.Perp(); var inv = Quat.Look(sun, up).Inv(); var eye = c - (sun * Math.Cos(th) - up * Math.Sin(th)) * dist;
        var q = new Quaternion(Vector3.Up, Rd(2) + Mathf.Sin(_t * 0.05f) * 0.012f) * new Quaternion(Vector3.Right, Rd(3) + Mathf.Sin(_t * 0.037f + 1) * 0.008f) * new Quaternion(Vector3.Back, Rd(4)); Cam.Transform = new Transform3D(new Basis(q), Vector3.Zero); Cam.Fov = K[12];
        var turn = new Quaternion(Vector3.Up, Rd(9) + _t * 0.006f) * new Quaternion(Vector3.Right, Rd(10) + Mathf.Sin(_t * 0.11f) * 0.02f) * new Quaternion(Vector3.Back, Rd(11) + Mathf.Sin(_t * 0.08f) * 0.03f); _ship.Transform = new Transform3D(new Basis(q * turn), q * (new Vector3(K[6], K[7], K[8]) + new Vector3(Mathf.Sin(_t * 0.06f) * 0.5f, Mathf.Sin(_t * 0.09f) * 0.25f, 0))) * new Transform3D(Basis.Identity, new(0, -1.2f, -3));
        s.Felt = new(0, 0, -K[13] * (1 + 0.05 * Math.Sin(_t * 1.7))); _ship.Sync(_w, dt, ""); _space.Sync(_w, eye, inv, Vector3.Zero, null, dt); _space.Env.AmbientLightEnergy = 0.12f; _space.Env.VolumetricFogEnabled = false;
        var sc = Cam.UnprojectPosition(new Vector3(0, 0, -1000)); var vs = GetViewport().GetVisibleRect().Size; SunUv = sc / vs; Light = Mathf.SmoothStep(0.4f, 4f, _t); _glare.SetShaderParameter(Sn.Of("a"), Light); foreach (var (l, e) in _lit) l.LightEnergy = e * (0.15f + 0.85f * Light);
    }
    /// <summary>Screen goes from black to the scene over this.</summary>
    public float Fade => 1 - Mathf.SmoothStep(0.05f, 1.6f, _t);
}

/// <summary>The name of the game, drawn as stencilled hull lettering. Units: x-height 10, stroke 2.2, baseline at 0, y up.</summary>
public partial class Wordmark : Control
{
    public const string Name_ = "coldblackinfinite"; const float S = 2.2f, G = 0.75f, Gap = 1.8f; float _u = 1, _x; public ShaderMaterial Mat = new() { Shader = Mats.Sh("wordmark") };
    static readonly Dictionary<char, float> W = new() { ['c'] = 8.4f, ['o'] = 9.8f, ['l'] = S, ['d'] = 9.8f, ['b'] = 9.8f, ['a'] = 9.8f, ['k'] = 9, ['i'] = S, ['n'] = 9.4f, ['f'] = 6.1f, ['t'] = 6.1f, ['e'] = 9.8f };
    public static float Units => Name_.Sum(c => W[c]) + Gap * (Name_.Length - 1);
    public override void _Ready() { Material = Mat; MouseFilter = MouseFilterEnum.Ignore; Resized += QueueRedraw; }
    Vector2 P(float x, float y) => new((_x + x) * _u, (14 - y) * _u);
    void Bar(float x0, float y0, float x1, float y1) { var a = P(x0, y1); DrawRect(new(a, P(x1, y0) - a), Colors.White); }
    /// <summary>A stroke through the points with its inner corners rounded off at radius r.</summary>
    void Line(float r, params float[] xy)
    {
        var p = new List<Vector2>(); int n = xy.Length / 2; Vector2 V(int i) => new(xy[i * 2], xy[i * 2 + 1]);
        for (int i = 0; i < n; i++) { if (i == 0 || i == n - 1) { p.Add(V(i)); continue; } var b = V(i); var a = b + (V(i - 1) - b).Normalized() * r; var c = b + (V(i + 1) - b).Normalized() * r; for (int k = 0; k <= 14; k++) { float t = k / 14f; var a1 = a.Lerp(b, 0.58f); var c1 = c.Lerp(b, 0.58f); p.Add(a.BezierInterpolate(a1, c1, c, t)); } }
        DrawPolyline(p.Select(v => P(v.X, v.Y)).ToArray(), Colors.White, S * _u, true);
    }
    public override void _Draw()
    {
        _u = Size.X / Units; _x = 0; const float h = S / 2, t = 10 - h, r = 3.35f;
        foreach (var ch in Name_)
        {
            float w = W[ch], m = w / 2, e = w - h;
            switch (ch)
            {
                case 'c': Line(r, w, t, h, t, h, h, w, h); break;
                case 'o': Line(r, m - G / 2, t, h, t, h, h, m - G / 2, h); Line(r, m + G / 2, t, e, t, e, h, m + G / 2, h); break;
                case 'l': Bar(0, 0, S, 14); break;
                case 'd': Bar(w - S, 0, w, 14); Line(r, w - S - G, t, h, t, h, h, w - S - G, h); break;
                case 'a': Bar(w - S, 0, w, 10); Line(r, w - S - G, t, h, t, h, h, w - S - G, h); break;
                case 'b': Bar(0, 0, S, 14); Line(r, S + G, t, e, t, e, h, S + G, h); break;
                case 'k': Bar(0, 0, S, 14); DrawColoredPolygon(new[] { P(S + G, 5), P(w - 3.1f, 10), P(w, 10), P(S + G + 3.1f, 5), P(w, 0), P(w - 3.1f, 0) }, Colors.White); break;
                case 'i': Bar(0, 0, S, 10); Bar(0, 11.8f, S, 14); break;
                case 'n': Bar(0, 0, S, 10); Line(r, S + G, t, e, t, e, 0); break;
                case 'f': Line(3.6f, w, 14 - h, h, 14 - h, h, 0); Bar(S + G, 10 - S, w, 10); break;
                case 't': Line(3.6f, h, 13, h, h, w, h); Bar(S + G, 10 - S, w, 10); break;
                case 'e': Line(r, w, h, h, h, h, t, e, t, e, 4.4f); Bar(S + G, 4.0f, w, 4.0f + 1.8f); break;
            }
            _x += w + Gap;
        }
    }
}
