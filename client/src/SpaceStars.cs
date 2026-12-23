using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The real stars round this one in the sky, each where it truly lies from here and as bright as its luminosity over its distance squared makes it: the few brightest as glowing points, the rest (to about the naked eye's limit, out to <see cref="SkyLy"/>) as dots in one mesh.
/// The sky shader's Milky Way lies along the galactic plane (the chart's XZ plane), brightest toward the galaxy's core, shifted by how far above or below the plane this star is, and brighter or fainter by how thick the stars are here. The procedural stars of the sky shader stay behind them all as the unresolved background.</summary>
public partial class SpaceView
{
    readonly List<(MeshInstance3D m, D3 dir)> _far = new(); MeshInstance3D? _shell; const float FarAt = 200000;   /* inside the camera's far plane with room to spare: further out it is clipped */
    /// <summary>How far out real stars are drawn, light years, and the faintest drawn: luminosity (suns) over light years squared. The Sun is that faint at about 45 ly. The brightest <see cref="Glowing"/> get a glow of their own.</summary>
    public const double SkyLy = 80, Faintest = 0.0005, Brightest = 0.12; public const int Glowing = 10, MostDots = 2500;
    void Stars(World w)
    {
        var g = w.Stars; var here = w.StarOf(w.SysHere);
        var seen = g.Near(here, SkyLy).Select(x => (x.s, ly: x.ly, f: x.s.Kind.Lum / (x.ly * x.ly))).Where(x => x.f >= Faintest && x.ly > 0.01).OrderByDescending(x => x.f).Take(MostDots).ToList();
        float Level(double f) => (float)Math.Clamp((Math.Log10(f) - Math.Log10(Faintest)) / (Math.Log10(Brightest) - Math.Log10(Faintest)), 0, 1.3);
        foreach (var (s, ly, f) in seen.Take(Glowing))
        {
            var c = StarCol(s.Kind.TempK); float k = 0.2f + 1.2f * Level(f);
            var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, BillboardMode = BaseMaterial3D.BillboardModeEnum.Enabled, AlbedoTexture = Corona(), AlbedoColor = new(c.R * 3f * k, c.G * 3f * k, c.B * 3f * k, 1), DisableFog = true, NoDepthTest = false };
            var m = new MeshInstance3D { Mesh = new QuadMesh { Size = Vector2.One * FarAt * 0.03f * Mathf.Sqrt(k) }, MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(m); _far.Add((m, (s.Ly - here.Ly).Norm()));
        }
        // the rest: a quad for each, facing the middle of the sky, in one mesh
        var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); int n = 0;
        foreach (var (s, ly, f) in seen.Skip(Glowing))
        {
            var d = (s.Ly - here.Ly).Norm(); var u = d.Cross(Math.Abs(d.Y) < 0.9 ? D3.Up : D3.Right).Norm(); var v = d.Cross(u); float lv = Level(f), size = FarAt * (0.0022f + 0.0035f * lv); var c = StarCol(s.Kind.TempK) * (0.45f + 2.2f * lv * lv); c.A = 1;
            Vector3 P(double a, double b) => (d * FarAt + u * (a * size) + v * (b * size)).V();
            void Vx(double a, double b) { st.SetColor(c); st.SetUV(new Vector2((float)(a + 1) / 2, (float)(b + 1) / 2)); st.AddVertex(P(a, b)); }
            Vx(-1, -1); Vx(1, -1); Vx(1, 1); Vx(-1, -1); Vx(1, 1); Vx(-1, 1); n++;
        }
        if (n > 0) { _shell = new MeshInstance3D { Mesh = st.Commit(), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, MaterialOverride = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, VertexColorUseAsAlbedo = true, AlbedoTexture = StarMapView.Pin, CullMode = BaseMaterial3D.CullModeEnum.Disabled, DisableFog = true }, ExtraCullMargin = FarAt * 2 }; AddChild(_shell);
            if (_lens != null && _shell.MaterialOverride is StandardMaterial3D sm) { sm.Transparency = BaseMaterial3D.TransparencyEnum.AlphaScissor; sm.AlphaScissorThreshold = 0.5f; sm.AlphaAntialiasingMode = BaseMaterial3D.AlphaAntiAliasing.AlphaToCoverage; sm.BlendMode = BaseMaterial3D.BlendModeEnum.Mix; }   /* by the black hole the stars are drawn with what is solid, so the lens bends them with the rest of the sky */ }
        // the Milky Way: the galactic plane through here, its core, and how thick the stars are here
        double above = here.Ly.Y - g.Centre.Y, mid = (g.Centre - here.Ly).Length; var core = mid > 1 ? (g.Centre - here.Ly).Norm() : D3.Right;   /* at the black hole itself the core is all round */
        SkyParam("pole", new Vector3(0, 1, 0)); SkyParam("band_shift", (float)(above / Math.Sqrt(above * above + 1200 * 1200)));
        SkyParam("core_dir", core.V()); SkyParam("mw_bright", (float)Math.Clamp(Math.Pow(g.Density(here.Ly) / Galaxy.Local, 0.35), 0.3, 2.5));
        // near the core the bulge spreads across the sky, and deep in it glows all round and the sky is crowded with stars; from home's distance none of this changes anything
        SkyParam("bulge_k", (float)(9 * Math.Clamp(mid / 20000, 0.04, 1))); SkyParam("inside", (float)Math.Pow(Math.Clamp(1 - mid / Galaxy.Bulge, 0, 1), 2)); SkyParam("crowd", (float)Math.Clamp(Math.Log10(g.Density(here.Ly) / Galaxy.Local) / Math.Log10(Galaxy.Most / Galaxy.Local), 0, 1));
    }
    void Far(Quat inv, Vector3 cam) { foreach (var (m, d) in _far) { m.Position = cam + (inv * d).V() * FarAt; m.Visible = !Indoors; } if (_shell != null) { _shell.Position = cam; _shell.Quaternion = inv.Q(); _shell.Visible = !Indoors; } }
}
