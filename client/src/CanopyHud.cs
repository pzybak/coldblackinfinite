using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The marks on the canopy's own glass, all of it: brackets round places and ships wherever they are seen through a window, the aiming mark at the nose, the drift mark, and warnings low and high on the front window.
/// They are drawn as the eye sees the world, into a picture the size of the screen, and every pane shows its part of it (shaders/canopyhud.gdshader): so a mark sits on its place from anywhere in the cabin, and the window frames and the desk stand in front of it.</summary>
public partial class ShipView
{
    /// <summary>The front window's own layout, in units of the lettering: this wide and high, the aiming mark at its middle, <see cref="SightY"/> down.</summary>
    const float SightW = 640, SightH = 640, SightY = 480;
    /// <summary>Where the right edge of the screen falls in that layout: marks near it have their names on their left.</summary>
    float _sightRight; SubViewport? _canVp; Pen _canPen = null!; MeshInstance3D _canPanes = null!; bool _scOn; double _dropAt = -99;
    /// <summary>The canopy's six panes, in the flight deck's axes.</summary>
    static Vector3[][] Panes => _panes ??= PaneList(); static Vector3[][]? _panes;   /* made at first use: the corners are set in another file, perhaps later */
    static Vector3[][] PaneList()
    {
        var l = new List<Vector3[]> { new[] { Low_[2], Mir(Low_[2]), Mir(High_[2]), High_[2] }, new[] { High_[1], High_[2], Mir(High_[2]), Mir(High_[1]) } };
        foreach (var f in new Func<Vector3, Vector3>[] { v => v, Mir }) for (int i = 0; i < 2; i++) l.Add(new[] { f(Low_[i]), f(Low_[i + 1]), f(High_[i + 1]), f(High_[i]) }); return l.ToArray();
    }
    void MakeCanopy()
    {
        _canVp = new SubViewport { Disable3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa2D = Viewport.Msaa.Msaa2X }; _canPen = new Pen { D = DrawCanopy }; _canVp.AddChild(_canPen); K(0).AddChild(_canVp);
        var mat = new ShaderMaterial { Shader = Mats.Sh("canopyhud"), RenderPriority = 2 }; mat.SetShaderParameter(Sn.Of("tex"), _canVp.GetTexture()); var inside = new Vector3(0, 1.1f, -7.5f); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles);
        foreach (var p in Panes)
        {
            var q = p.Select(v => v + (inside - v).Normalized() * 0.012f).ToArray(); bool turn = (q[1] - q[0]).Cross(q[2] - q[0]).Dot(inside - q[0]) > 0;   /* the engine's front faces run clockwise: seen from inside only */
            foreach (var i in turn ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) st.AddVertex(q[i]);
        }
        _canPanes = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; K(0).AddChild(_canPanes);
    }
    /// <summary>Every frame: the marks drawn again for where the eye is now, or put out.</summary>
    void SyncCanopy(bool on)
    {
        if (_canVp == null) { if (!on) return; MakeCanopy(); } _canPanes.Visible = on; if (!on) return;
        var size = (Vector2I)GetTree().Root.GetTexture().GetSize(); if (_canVp!.Size != size) { _canVp.Size = size; _canPen.Size = size; _canVp.OversamplingOverride = Unit(size.Y); } _canPen.QueueRedraw(); _canVp.RenderTargetUpdateMode = SubViewport.UpdateMode.Once;
    }
    /// <summary>Pixels to one unit of the layout, on a screen this high.</summary>
    static float Unit(float h) => 0.7f * h / 900;

    void DrawCanopy(Pen p)
    {
        if (S.Dock != DockState.Free || GetViewport().GetCamera3D() is not { } cam) return; var deck = K(0).GlobalTransform; var eye = deck.AffineInverse() * cam.GlobalPosition; var px = p.Size / GetViewport().GetVisibleRect().Size; float u = Unit(p.Size.Y);
        Vector2? Screen(Vector3 d) { var w = cam.GlobalPosition + deck.Basis * d * 1000; return cam.IsPositionBehind(w) ? null : cam.UnprojectPosition(w) * px; }
        // everything is drawn in the front window's layout, which hangs on where the nose points
        var mid = new Vector2(SightW / 2, SightY); var nose = Screen(Vector3.Forward) ?? new Vector2(-20000, 0); var at0 = nose - mid * u; p.DrawSetTransform(at0, 0, new(u, u)); var view = new Rect2(-at0 / u, p.Size / u); _sightRight = view.End.X;
        bool Glazed(Vector3 d) { foreach (var q in Panes) if (Geometry3D.RayIntersectsTriangle(eye, d, q[0], q[1], q[2]).VariantType != Variant.Type.Nil || Geometry3D.RayIntersectsTriangle(eye, d, q[0], q[2], q[3]).VariantType != Variant.Type.Nil) return true; return false; }
        Vector2? At(D3 dir) { var d = dir.V(); return Screen(d) is { } s && (s - at0) / u is var q && view.Grow(-16).HasPoint(q) && Glazed(d) ? q : null; }   /* where a direction shows, if a window shows it */
        var inv = S.Rot.Inv(); var c0 = mid;
        p.Ring(c0.X, c0.Y, 15, CInk, 2); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) p.Ln(c0.X + dx * 22, c0.Y + dy * 22, c0.X + dx * 34, c0.Y + dy * 34, CInk, 2); if (S.Autopilot == 0 && !S.CpuControl && Stick.Length() > 0.01f) { var q = c0 + Stick * 130; p.Ln(c0.X, c0.Y, q.X, q.Y, new Color(CAmber, 0.4f), 2); p.O(q.X, q.Y, 6, CAmber); }
        var rel = S.Vel - S.RefVel; if (S.Super != Sc.On && rel.Length > 1.5 && At(inv * rel.Norm()) is { } v) { p.Ring(v.X, v.Y, 10, CCyan, 2.5f); p.Ln(v.X + 10, v.Y, v.X + 24, v.Y, CCyan, 2.5f); p.Ln(v.X - 10, v.Y, v.X - 24, v.Y, CCyan, 2.5f); p.Ln(v.X, v.Y - 10, v.X, v.Y - 22, CCyan, 2.5f); }
        string Rate(string id) { var to = _w.SiteNow[id].pos - S.Pos; var cl = to.Norm().Dot(S.Vel - _w.SiteNow[id].vel); return Dist(to.Length) + (S.Super == Sc.On || Math.Abs(cl) < 0.5 ? "" : $", {(cl > 0 ? "closing" : "opening")} {Math.Abs(cl):0} m/s"); }
        void Mark(D3 pos, string name, Color c, bool edge, string sub = "")
        {
            var d = inv * (pos - S.Pos).Norm();
            if (At(d) is { } q)
            {
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { p.Ln(q.X + x * 20, q.Y + y * 20, q.X + x * 10, q.Y + y * 20, c, 2.5f); p.Ln(q.X + x * 20, q.Y + y * 20, q.X + x * 20, q.Y + y * 10, c, 2.5f); }
                bool flip = q.X > _sightRight - 320; p.T(Type.Bold, name, q.X + (flip ? -30 : 30), q.Y - 4, 28, c, flip ? 1 : -1); if (sub != "") p.T(Type.Text, sub, q.X + (flip ? -30 : 30), q.Y + 22, 24, new Color(c, 0.85f), flip ? 1 : -1); return;
            }
            if (!edge) return; /* no window shows it from here: an arrow round the aiming mark, the way to turn the nose */ var e = new Vector2((float)d.X, -(float)d.Y); e = e.Length() < 0.01f ? Vector2.Down : e.Normalized(); var a = c0 + e * new Vector2(210, e.Y > 0 ? 38 : 210); var o = e.Orthogonal(); p.DrawColoredPolygon(new[] { a + e * (e.Y > 0.7f ? 15 : 22), a + o * 13, a - o * 13 }, c);
        }
        if (S.Super == Sc.On) _scOn = true; else if (_scOn) { _scOn = false; _dropAt = _w.Now; } if (_w.Now - _dropAt is >= 0 and < 4) p.T(Type.Bold, "NORMAL SPACE", SightW / 2, 210, 56, new Color(CAmber, (float)Math.Clamp(4 - (_w.Now - _dropAt), 0, 1)), 0, 6);
        if (Radio.Count > 0 && _w.Now - RadioAt is >= 0 and < 7) { var m = Radio[^1]; p.T(Type.Text, m, SightW / 2, SightH - 16, Pen.Fit(Type.Text, m, SightW - 40, 30), CAmber, 0); }
        foreach (var x in _w.Sys.Sites) if (x.Id != S.Target && (_w.SiteNow[x.Id].pos - S.Pos).Length < 40000) Mark(_w.SiteNow[x.Id].pos, x.Name, new Color(CCyan, 0.8f), false, Rate(x.Id)); foreach (var x in _w.PlacesAround(S.Pos, 25000)) if (x.Id != S.Target && _w.Charted.Contains(x.Id)) Mark(_w.PosOf(x.Id), x.Name, new Color(CCyan, 0.8f), false, Dist((_w.PosOf(x.Id) - S.Pos).Length));
        if (S.Target != "") Mark(_w.TargetPos(S), _w.Targets().FirstOrDefault(x => x.id == S.Target).name ?? "", CAmber, true, _w.SiteNow.ContainsKey(S.Target) ? Rate(S.Target) : Dist((_w.TargetPos(S) - S.Pos).Length));
        else if (S.JumpDest != "" && S.JumpDest != S.SysId && _w.Stars.Get(_w.RouteOf(S) is { Count: > 0 } legs ? legs[0].To.Id : S.JumpDest) is { } star) { var here = _w.StarOf(S.SysId); Mark(S.Pos + (star.Ly - here.Ly).Norm() * 1e9, star.Name, CViolet, true, $"{here.To(star):0.0} ly"); }   /* on a jump course: the next star */
        GunSight(p, At, inv);   /* the weapons: client/src/CockpitGuns.cs */
        if (S.Warn is { } w) { var a = $"COLLISION: {w.Name}"; int z = Pen.Fit(Type.Bold, a, SightW - 60, 44); float bw = Math.Max(Pen.Len(Type.Bold, a, z), 380) + 48, x = SightW / 2 - bw / 2; p.R(x, 22, bw, 92, new Color(CRed, Blink ? 0.95f : 0.6f)); var dk = new Color("0a0c0e"); p.T(Type.Bold, a, SightW / 2, 64, z, dk, 0); p.T(Type.Bold, $"{Dist(w.Dist)} ahead, {w.Speed:0} m/s, {w.Time:0} s", SightW / 2, 100, 30, dk, 0); }
    }
}
