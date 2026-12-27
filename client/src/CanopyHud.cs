using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>The marks on the canopy's own glass, all of it: brackets round places and ships wherever a window shows them, the aiming mark at the nose, the drift mark, and warnings low and high on the front window.
/// Each pane carries a flat picture of its own, so what it shows stays where it is on the glass and grows and shrinks with it as one walks about. The marks are lined up for the pilot's eye: from the seat a bracket sits on its place, from elsewhere it does not. Names keep inside the pane their mark is on.</summary>
public partial class ShipView
{
    /// <summary>The front window's own layout, in units of the lettering: this wide and high, the aiming mark at its middle, <see cref="SightY"/> down. <see cref="GlassUnit"/> is one unit in metres on the front glass.</summary>
    const float SightW = 640, SightH = 640, SightY = 480, GlassUnit = 0.0026f; bool _scOn; double _dropAt = -99;
    /// <summary>One window: its corners in the flight deck's axes, its own flat axes (right and up as the pilot sees them), and the picture on it.</summary>
    sealed class Pane { public Vector3[] C = null!; public Vector3 O, X, Up; public float Unit; public Vector2[] Poly = null!; public Rect2 Box; public SubViewport Vp = null!; public Pen Pen = null!; public MeshInstance3D Mesh = null!; public bool Hit; public Vector2 At(Vector3 v) => new((v - O).Dot(X) / Unit, -(v - O).Dot(Up) / Unit); }
    /// <summary>All six, the front window first.</summary>
    Pane[]? _panes; Pane _pane = null!; bool Front => _pane == _panes![0];
    void MakeCanopy()
    {
        var quads = new List<Vector3[]> { new[] { Low_[2], Mir(Low_[2]), Mir(High_[2]), High_[2] }, new[] { High_[1], High_[2], Mir(High_[2]), Mir(High_[1]) } };
        foreach (var f in new Func<Vector3, Vector3>[] { v => v, Mir }) for (int i = 0; i < 2; i++) quads.Add(new[] { f(Low_[i]), f(Low_[i + 1]), f(High_[i + 1]), f(High_[i]) });
        var inside = new Vector3(0, 1.1f, -7.5f); float front = 0; _panes = new Pane[quads.Count];
        for (int k = 0; k < quads.Count; k++)
        {
            var c = quads[k].Select(v => v + (inside - v).Normalized() * 0.012f).ToArray(); var mid = (c[0] + c[1] + c[2] + c[3]) / 4; var n = (c[2] - c[0]).Cross(c[3] - c[1]).Normalized(); if (n.Dot(inside - mid) < 0) n = -n;
            var up = (Vector3.Up - n * n.Y).Normalized(); float dist = (PilotEye - mid).Dot(n); if (k == 0) front = dist;
            var a = new Pane { C = c, X = (-n).Cross(up), Up = up, Unit = GlassUnit * Mathf.Clamp(dist / front, 0.6f, 1.1f), O = mid }; _panes[k] = a;
            if (k == 0) { a.O = Hit(a, Vector3.Forward)!.Value; a.O -= a.X * (SightW / 2 * a.Unit) - a.Up * (SightY * a.Unit); }
            a.Poly = c.Select(a.At).ToArray(); a.Box = new Rect2(a.Poly[0], Vector2.Zero); foreach (var q in a.Poly) a.Box = a.Box.Expand(q);
            a.Vp = new SubViewport { Disable3D = true, TransparentBg = true, RenderTargetUpdateMode = SubViewport.UpdateMode.Disabled, Msaa2D = Viewport.Msaa.Msaa2X }; a.Pen = new Pen { D = p => DrawPane(p, a) }; a.Vp.AddChild(a.Pen); K(0).AddChild(a.Vp);
            var mat = new ShaderMaterial { Shader = Mats.Sh("canopyhud"), RenderPriority = 2 }; mat.SetShaderParameter(Sn.Of("tex"), a.Vp.GetTexture()); var st = new SurfaceTool(); st.Begin(Mesh.PrimitiveType.Triangles); bool turn = (c[1] - c[0]).Cross(c[2] - c[0]).Dot(n) > 0;   /* the engine's front faces run clockwise: seen from inside only */
            foreach (var i in turn ? new[] { 0, 2, 1, 0, 3, 2 } : new[] { 0, 1, 2, 0, 2, 3 }) { st.SetUV((a.Poly[i] - a.Box.Position) / a.Box.Size); st.AddVertex(c[i]); }
            a.Mesh = new MeshInstance3D { Mesh = st.Commit(), MaterialOverride = mat, CastShadow = GeometryInstance3D.ShadowCastingSetting.Off, Visible = false }; K(0).AddChild(a.Mesh);
        }
    }
    /// <summary>Where the pilot's line of sight that way crosses a pane, if it does.</summary>
    static Vector3? Hit(Pane a, Vector3 d) { var r = Geometry3D.RayIntersectsTriangle(PilotEye, d, a.C[0], a.C[1], a.C[2]); if (r.VariantType == Variant.Type.Nil) r = Geometry3D.RayIntersectsTriangle(PilotEye, d, a.C[0], a.C[2], a.C[3]); return r.VariantType == Variant.Type.Nil ? null : r.AsVector3(); }
    /// <summary>Whether any window shows the pilot what lies that way.</summary>
    bool Glazed(D3 d) { var v = d.V(); foreach (var a in _panes!) if (Hit(a, v) != null) return true; return false; }
    /// <summary>Every frame: the marks drawn again for where the ship points now, or put out. A pane with nothing on it costs nothing.</summary>
    void SyncCanopy(bool on)
    {
        if (_panes == null) { if (!on) return; MakeCanopy(); } float ppm = Mathf.Clamp(GetTree().Root.GetTexture().GetSize().Y * 0.42f, 300, 950);
        foreach (var a in _panes!)
        {
            if (!on) { a.Mesh.Visible = false; continue; } float k = a.Unit * ppm; var size = (Vector2I)(a.Box.Size * k).Ceil(); if (a.Vp.Size != size) { a.Vp.Size = size; a.Pen.Size = size; a.Vp.OversamplingOverride = k; } a.Pen.QueueRedraw();
        }
    }
    /// <summary>How far a pane's glass reaches to either side between two heights, clear of its frames.</summary>
    (float a, float b) Span(float y0, float y1)
    {
        float lo = -1e9f, hi = 1e9f; var c = _pane.Poly;
        foreach (var y in new[] { y0, y1 }) { float l = 1e9f, h = -1e9f; for (int i = 0; i < 4; i++) { var (p, q) = (c[i], c[(i + 1) % 4]); if ((p.Y > y) == (q.Y > y)) continue; float x = p.X + (q.X - p.X) * (y - p.Y) / (q.Y - p.Y); l = Math.Min(l, x); h = Math.Max(h, x); } lo = Math.Max(lo, l); hi = Math.Min(hi, h); }
        return (lo + 24, hi - 24);
    }
    /// <summary>A mark's name and a second line, beside it where the pane has room (right, else left), or under or over it: never across a window frame.</summary>
    void Tag(Pen p, Vector2 q, float gap, string name, int size, string sub, int small, Color c)
    {
        float w = Math.Max(Pen.Len(Type.Bold, name, size), sub == "" ? 0 : Pen.Len(Type.Text, sub, small)), x = q.X + gap, y = q.Y - 4; int al = -1; var (a, b) = Span(q.Y - size, q.Y + 24);
        if (x + w > b) { if (q.X - gap - w >= a && !(Front && q.X > SightW / 2 && q.X - gap - w < SightW / 2 + 60 && Math.Abs(q.Y - SightY) < 60)) /* never over the aiming mark */ { x = q.X - gap; al = 1; } else { al = 0; y = q.Y + gap + size; if (y + 40 > _pane.Box.End.Y || Front && Math.Abs(q.X - SightW / 2) < 90 && Math.Abs(q.Y - SightY) < 60 /* the lock warning is under the aiming mark */) y = q.Y - gap - small - 6; (a, b) = Span(y - size, y + 26); x = b - a > w ? Math.Clamp(q.X, a + w / 2, b - w / 2) : (a + b) / 2; } }
        p.T(Type.Bold, name, x, y, size, c, al); if (sub != "") p.T(Type.Text, sub, x, y + small + 2, small, new Color(c, 0.85f), al);
    }

    void DrawPane(Pen p, Pane a)
    {
        _pane = a; a.Hit = Front; if (S.Dock == DockState.Free) { float k = a.Unit <= 0 ? 1 : p.Size.X / a.Box.Size.X; p.DrawSetTransform(-a.Box.Position * k, 0, new(k, k)); DrawMarks(p); }
        a.Vp.RenderTargetUpdateMode = a.Hit ? SubViewport.UpdateMode.Once : SubViewport.UpdateMode.Disabled; a.Mesh.Visible = a.Hit;
    }
    void DrawMarks(Pen p)
    {
        Vector2? At(D3 dir) { if (Hit(_pane, dir.V()) is not { } h) return null; _pane.Hit = true; return _pane.At(h); }   /* where a direction shows on this pane, if it does */
        var inv = S.Rot.Inv(); var c0 = new Vector2(SightW / 2, SightY);
        if (Front) { p.Ring(c0.X, c0.Y, 15, CInk, 2); foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) }) p.Ln(c0.X + dx * 22, c0.Y + dy * 22, c0.X + dx * 34, c0.Y + dy * 34, CInk, 2); if (S.Autopilot == 0 && !S.CpuControl && Stick.Length() > 0.01f) { var q = c0 + Stick * 130; p.Ln(c0.X, c0.Y, q.X, q.Y, new Color(CAmber, 0.4f), 2); p.O(q.X, q.Y, 6, CAmber); } }
        var rel = S.Vel - S.RefVel; if (S.Super != Sc.On && rel.Length > 1.5 && At(inv * rel.Norm()) is { } v) { p.Ring(v.X, v.Y, 10, CCyan, 2.5f); p.Ln(v.X + 10, v.Y, v.X + 24, v.Y, CCyan, 2.5f); p.Ln(v.X - 10, v.Y, v.X - 24, v.Y, CCyan, 2.5f); p.Ln(v.X, v.Y - 10, v.X, v.Y - 22, CCyan, 2.5f); }
        string Rate(string id) { var to = _w.SiteNow[id].pos - S.Pos; var cl = to.Norm().Dot(S.Vel - _w.SiteNow[id].vel); return Dist(to.Length) + (S.Super == Sc.On || Math.Abs(cl) < 0.5 ? "" : $", {(cl > 0 ? "closing" : "opening")} {Math.Abs(cl):0} m/s"); }
        void Mark(D3 pos, string name, Color c, bool edge, string sub = "")
        {
            var d = inv * (pos - S.Pos).Norm();
            if (At(d) is { } q)
            {
                foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) }) { p.Ln(q.X + x * 20, q.Y + y * 20, q.X + x * 10, q.Y + y * 20, c, 2.5f); p.Ln(q.X + x * 20, q.Y + y * 20, q.X + x * 20, q.Y + y * 10, c, 2.5f); }
                Tag(p, q, 30, name, 28, sub, 24, c); return;
            }
            if (!edge || !Front || Glazed(d)) return; /* no window shows it from here: an arrow round the aiming mark, the way to turn the nose */ var e = new Vector2((float)d.X, -(float)d.Y); e = e.Length() < 0.01f ? Vector2.Down : e.Normalized(); var a = c0 + e * new Vector2(210, e.Y > 0 ? 38 : 210); var o = e.Orthogonal(); p.DrawColoredPolygon(new[] { a + e * (e.Y > 0.7f ? 15 : 22), a + o * 13, a - o * 13 }, c);
        }
        if (Front) { if (S.Super == Sc.On) _scOn = true; else if (_scOn) { _scOn = false; _dropAt = _w.Now; } if (_w.Now - _dropAt is >= 0 and < 4) p.T(Type.Bold, "NORMAL SPACE", SightW / 2, 210, 56, new Color(CAmber, (float)Math.Clamp(4 - (_w.Now - _dropAt), 0, 1)), 0, 6);
        if (Radio.Count > 0 && _w.Now - RadioAt is >= 0 and < 7) { var m = Radio[^1]; p.T(Type.Text, m, SightW / 2, SightH - 16, Pen.Fit(Type.Text, m, SightW - 40, 30), CAmber, 0); } }
        foreach (var x in _w.Sys.Sites) if (x.Id != S.Target && (_w.SiteNow[x.Id].pos - S.Pos).Length < 40000) Mark(_w.SiteNow[x.Id].pos, x.Name, new Color(CCyan, 0.8f), false, Rate(x.Id)); foreach (var x in _w.PlacesAround(S.Pos, 25000)) if (x.Id != S.Target && _w.Charted.Contains(x.Id)) Mark(_w.PosOf(x.Id), x.Name, new Color(CCyan, 0.8f), false, Dist((_w.PosOf(x.Id) - S.Pos).Length));
        if (S.Autopilot == 4 && !S.ApNote.StartsWith("Slowing") /* until she is slow the spot is only a first guess, far off */ && _w.Over(S.Pos) is >= 0 and var gi) { var gb = _w.Sys.Bodies[gi]; var lp = _w.BodyNow[gi] + _w.BodyRot(gi, _w.Now) * S.LandAim * (gb.R + gb.Land.Height(S.LandAim)); Mark(lp, "Landing spot", CGreen, false, Dist((lp - S.Pos).Length)); }
        if (S.Target != "") Mark(_w.TargetPos(S), _w.Targets().FirstOrDefault(x => x.id == S.Target).name ?? "", CAmber, true, _w.SiteNow.ContainsKey(S.Target) ? Rate(S.Target) : Dist((_w.TargetPos(S) - S.Pos).Length));
        else if (S.JumpDest != "" && S.JumpDest != S.SysId && _w.Stars.Get(_w.RouteOf(S) is { Count: > 0 } legs ? legs[0].To.Id : S.JumpDest) is { } star) { var here = _w.StarOf(S.SysId); Mark(S.Pos + (star.Ly - here.Ly).Norm() * 1e9, star.Name, CViolet, true, $"{here.To(star):0.0} ly"); }   /* on a jump course: the next star */
        GunSight(p, At, inv); if (!Front) return;   /* the weapons: client/src/CockpitGuns.cs */
        if (S.Warn is { } w) { var a = $"COLLISION: {w.Name}"; int z = Pen.Fit(Type.Bold, a, SightW - 150, 44); float bw = Math.Max(Pen.Len(Type.Bold, a, z), 380) + 48, x = SightW / 2 - bw / 2; p.R(x, 62, bw, 92, new Color(CRed, Blink ? 0.95f : 0.6f)); var dk = new Color("0a0c0e"); p.T(Type.Bold, a, SightW / 2, 104, z, dk, 0); p.T(Type.Bold, $"{Dist(w.Dist)} ahead, {w.Speed:0} m/s, {w.Time:0} s", SightW / 2, 140, 30, dk, 0); }
    }
}
