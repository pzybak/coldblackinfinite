using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>What a wreck down on the ground left behind it: the furrow it ploughed coming in, behind its tail, and the pieces it shed along it (art/wrecks.py, crash_debris), each settled on the ground where it fell. All from the site's seed, the same for everybody.</summary>
public static class CrashSite
{
    /// <summary>How far behind the wreck the scar runs, m, how wide it is at the wreck, and how many pieces lie along it.</summary>
    const float Run = 90, Wide = 9; const int Pieces = 30;
    /// <summary>The scar and the pieces round a wreck on the ground, under node n (the wreck's view, in the site's frame).</summary>
    public static void Strew(Node3D n, World w, SiteDef site, StructureDef d)
    {
        var e = d.Envelope; var r = new Rng(site.Seed ^ 0x5ca2); float z0 = (float)e.Max.Z - 6;
        double Ground(double x, double z) { var h = w.Floor(site.Id, new D3(x, e.Max.Y, z), false); return double.IsFinite(h) ? h : e.Min.Y; }
        // the furrow: a few decals one after another so each lies close to the ground under it
        float sway(float z) => 0.8f * Mathf.Sin((z - z0) * 0.035f + (float)(site.Seed % 7)); var tex = Scar(); const int Steps = 4; float len = Run / Steps;
        for (int k = 0; k < Steps; k++)
        {
            float zc = z0 + len * (k + 0.5f), wd = Wide * (1 - 0.45f * k / Steps); var dc = new Decal { TextureAlbedo = tex, Size = new(wd, 10, len + 2), Position = new(sway(zc), (float)Ground(sway(zc), zc), zc), Rotation = new(0, (float)(r.Unit() - 0.5) * 0.08f, 0), CullMask = GroundView.Layer, Modulate = new(0.75f, 0.72f, 0.7f, 1 - 0.12f * k), AlbedoMix = 1, UpperFade = 0.3f, LowerFade = 0.3f };
            n.AddChild(dc);
        }
        // the pieces: the big ones near, the small ones thrown furthest; a few off to the sides
        for (int i = 0; i < Pieces; i++)
        {
            double t = DMath.Pow(r.Unit(), 1.4), z = z0 + 4 + t * (Run - 4), side = (r.Unit() - 0.5) * (Wide + t * 22); int kind = i < 6 ? i % 4 : (int)r.Int(0, 8); if (r.Unit() < 0.15) { z = e.Center.Z + (r.Unit() - 0.5) * e.Size.Z; side = (e.Size.X / 2 + 2 + r.Unit() * 10) * (r.Unit() < 0.5 ? -1 : 1); }
            var m = Models.Make("crash_debris", n); foreach (var c in m.GetChildren()) if (c is Node3D c3) c3.Visible = c3.Name == $"deb{kind}";
            float yaw = (float)(r.Unit() * Mathf.Tau), tilt = (float)((r.Unit() - 0.5) * 0.25), sc = (float)(0.7 + r.Unit() * 0.5 * (1 - t));
            m.Transform = new Transform3D(new Basis(Vector3.Up, yaw) * new Basis(Vector3.Right, tilt) * Basis.FromScale(Vector3.One * sc), new((float)side, (float)Ground(side, z) - 0.06f * sc, (float)z));
        }
    }
    static ImageTexture? _scar;
    /// <summary>The furrow as seen from above: a trough of churned dark ground in streaks along its length, bright spoil thrown up along both lips, soft at the ends.</summary>
    static ImageTexture Scar()
    {
        if (_scar != null) return _scar; const int W = 256, H = 256; var rng = new Rng(77);
        var streak = new float[W]; for (int s = 0; s < 70; s++) { int at = (int)rng.Int(0, W); float a = (float)rng.Unit(), wd = 1 + (float)rng.Unit() * 4; for (int x = 0; x < W; x++) streak[x] += a * Mathf.Exp(-(x - at) * (x - at) / (4 * wd * wd)); }
        var alb = Image.CreateEmpty(W, H, false, Image.Format.Rgba8);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
        {
            float v = (y + 0.5f) / H, u = (x + 0.5f) / W * 2 - 1 + 0.05f * Mathf.Sin(v * 9 + 1) + 0.03f * Mathf.Sin(v * 23), au = Mathf.Abs(u) * (1 + 0.12f * Mathf.Sin(v * 31 + (u > 0 ? 2 : 0)) + 0.08f * Mathf.Sin(v * 67 + (u > 0 ? 5 : 1))), ends = Mathf.SmoothStep(0, 0.1f, v) * Mathf.SmoothStep(1, 0.75f, v), st = Mathf.Min(streak[x], 1);
            float lump = 0.5f + 0.5f * Mathf.Sin(y * 0.21f + streak[x] * 3) * Mathf.Sin(x * 0.37f + y * 0.05f), trough = Mathf.SmoothStep(0.62f, 0.2f, au), lip = Mathf.Exp(-(au - 0.72f) * (au - 0.72f) / 0.012f);
            float clod = 0.5f + 0.5f * Mathf.Sin(v * 47 + streak[x] * 5) * Mathf.Sin(v * 13 + u * 3), g = Mathf.Lerp(0.62f, 0.10f + 0.08f * st - 0.03f * lump + 0.06f * clod, trough), a = Mathf.Clamp((trough * 1.4f + lip * 0.7f) * ends, 0, 1); alb.SetPixel(x, y, new Color(g * 1.03f, g, g * 0.95f, a));
        }
        return _scar = ImageTexture.CreateFromImage(alb);
    }
}
