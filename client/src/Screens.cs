using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Draws a simulated terminal's character cells into a texture.</summary>
public partial class TermDraw : Control
{
    public Terminal? T; public bool Front; public bool Cursor = true; public static Font Mono => Type.Mono;
    public const int CW = 10, CH = 20; int _ver = -1; public Color[] Pal = { new("8fe0b0"), new("ff5a3c"), new("ffb347"), new("ffe98a"), new("6fc7ff"), new("d58cff"), new("ffffff"), new("5a7d6c") };
    public override void _Draw()
    {
        DrawRect(new Rect2(Vector2.Zero, Size), new Color(0, 0, 0)); if (T == null) return; var cells = Front ? T.Front : T.Cells;
        for (int y = 0; y < Terminal.H; y++) for (int x = 0; x < Terminal.W; x++) { var c = cells[y * Terminal.W + x]; int ch = c & 255; if (ch <= 32 || ch > 126) continue; DrawString(Mono, new(x * CW, y * CH + 15), ((char)ch).ToString(), HorizontalAlignment.Left, -1, 18, Pal[c >> 8 & 7]); }
        if (Cursor && !Front) DrawRect(new Rect2(T.X * CW, T.Y * CH + 3, CW, CH - 4), new Color(Pal[0], 0.7f));
    }
    /// <summary>Draws this terminal from now on (null: a dark screen), redrawn at once if it is another.</summary>
    public void Show(Terminal? t) { if (t == T) return; T = t; _ver = -1; }
    public void Poll() { if (T != null && T.Version != _ver) { _ver = T.Version; QueueRedraw(); if (GetParent() is SubViewport v) v.RenderTargetUpdateMode = SubViewport.UpdateMode.Once; } }
    /// <summary>A screen in the world: quad, shader and its private viewport.</summary>
    public static (MeshInstance3D mesh, TermDraw draw, ShaderMaterial mat) Make(Node3D parent, Vector3 pos, Vector3 face, float w, float h, float tilt, Terminal? t, bool front, Rect2? crop = null)
    {
        var size = new Vector2I(Terminal.W * CW, Terminal.H * CH); if (crop is { } cr) size = new((int)(cr.Size.X * CW), (int)(cr.Size.Y * CH));
        var vp = new SubViewport { Size = size, RenderTargetUpdateMode = SubViewport.UpdateMode.Once, Disable3D = true, TransparentBg = false }; var d = new TermDraw { T = t, Front = front, Size = size }; vp.AddChild(d); parent.AddChild(vp);
        var m = new ShaderMaterial { Shader = Mats.Sh("crt") }; m.SetShaderParameter(Sn.Of("tex"), vp.GetTexture()); var mi = new MeshInstance3D { Mesh = new QuadMesh { Size = new(w, h) }, MaterialOverride = m, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off };
        parent.AddChild(mi); mi.Position = pos; mi.Basis = Basis.LookingAt(-face, Vector3.Up) * new Basis(Vector3.Right, tilt); return (mi, d, m);
    }
}
