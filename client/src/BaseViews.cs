using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A base module as drawn (art/base.py): the core's console showing its base, a battery bank's gauge, the cells in a charger's rack, a solar array's wings turned to the sun.</summary>
public partial class ModuleView : Node3D
{
    public Module M = null!; TermDraw? _term; Node3D _m = null!; Node3D? _gauge, _wing; Node3D?[] _cells = new Node3D?[4], _doors = new Node3D?[4]; Vector3[] _shut = new Vector3[4]; float[] _open = new float[4]; OmniLight3D? _lamp, _lockLamp; Label3D? _screen; float _next; Node3D? _auger, _fill, _level, _lamps, _beacon; bool _busy, _lit; float _blink; Node3D? _drone; Vector3 _home, _to; bool _away; float _spin; Node3D? _lander, _jets; OmniLight3D? _jetLight; Module? _core; readonly List<MeshInstance3D> _skins = new(); float _worn = -1; static ShaderMaterial? _wearMat; Node3D? _belts; string _beltKey = "";
    public override void _Ready()
    {
        _m = Models.Make("bm_" + M.Kind, this); _gauge = Models.Part(_m, "gauge"); _wing = Models.Part(_m, "wing"); for (int i = 0; i < 4; i++) _cells[i] = Models.Part(_m, "cell" + i); _auger = Models.Part(_m, "auger"); _fill = Models.Part(_m, "fill"); _level = Models.Part(_m, "level"); _lamps = Models.Part(_m, "lamps"); _beacon = Models.Part(_m, "lamp"); _drone = Models.Part(_m, "drone"); if (_drone != null) _home = _to = _drone.Position;
        foreach (var mi in Meshes(_m)) _skins.Add(mi);
        if (M.Kind == "pad") { _lander = Models.Make("bm_lander", this); _lander.Visible = false; _jets = Models.Part(_lander, "jets"); _jetLight = new OmniLight3D { Position = new(0, 0.6f, 0), OmniRange = 14, LightEnergy = 2.5f, LightColor = new("ffb070"), ShadowEnabled = false }; _lander.AddChild(_jetLight); }
        if (M.Kind == "hab")
        {
            string[] dn = { "door_in_l", "door_in_r", "door_out_l", "door_out_r" }; for (int i = 0; i < 4; i++) if ((_doors[i] = Models.Part(_m, dn[i])) is { } d) _shut[i] = d.Position;
            _lamp = new OmniLight3D { Position = new(0, 2.45f, -0.9f), OmniRange = 5.5f, LightEnergy = 1.1f, LightColor = new("ffe6c8"), ShadowEnabled = true, Visible = false }; AddChild(_lamp);
            LockBoard.Hab(this, M, () => _lit);
            _lockLamp = new OmniLight3D { Position = new(0, 2.3f, 1.65f), OmniRange = 2.6f, LightEnergy = 0.7f, LightColor = new("dcefff"), ShadowEnabled = false, Visible = false }; AddChild(_lockLamp);
        }
        if (M.Kind == "computer") _term = TermDraw.Make(this, new(0, 1.16f, 0.347f), Vector3.Back, 0.74f, 0.48f, 0, null, false).draw;   /* on the console's glass (art/base.py, computer) */
        if (M.Kind == "core") { _screen = new Label3D { Font = Type.Text, FontSize = 30, PixelSize = 0.0011f, Modulate = new("9fe8c0"), OutlineSize = 0, Shaded = false, DoubleSided = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Position = new(-0.36f, 1.72f, 0.73f) }; AddChild(_screen); }   /* on the console's glass (art/base.py, core) */
    }
    /// <summary>A silo's conveyors: a low belt on legs along the ground from its back to each extractor its base feeds, laid again when that set changes. They are drawn in the ground frame's own space (undoing this view's place and turn).</summary>
    void Belts(World w, List<Rig> rigs)
    {
        string key = string.Join(",", rigs.Select(r => r.Id)) + M.Pos + M.Turn; if (key == _beltKey) return; _beltKey = key; _belts?.QueueFree(); _belts = new Node3D(); AddChild(_belts); _belts.Transform = new Transform3D(new Basis(Vector3.Up, M.Turn * Mathf.Pi / 2), M.Pos.V()).AffineInverse(); if (w.Spot(M.Frame) is not { } g) return;
        var belt = new BoxMesh { Size = new(0.42f, 0.08f, 1) }; var leg = new BoxMesh { Size = new(0.05f, 1, 0.05f) }; var rail = new BoxMesh { Size = new(0.04f, 0.12f, 1) }; var steel = Models.Mat("steel_dark"); var top = Models.Mat("rubber");
        void Put(Mesh mesh, Material mat, Vector3 at, Vector3 along, float len) { var mi = new MeshInstance3D { Mesh = mesh, MaterialOverride = mat }; _belts!.AddChild(mi); mi.Transform = new Transform3D(Basis.LookingAt(along.Normalized(), Vector3.Up) * Basis.FromScale(new(1, 1, len)), at); }
        foreach (var r in rigs)
        {
            var q = g.Rot.Inv() * (w.OnBody(r.Site, w.SeamOf(r).Box.Center) - g.Origin); var from = M.Pos + World.Turned(M, new D3(0, 0, -1.2)); var d = (q - from).With(1, 0); double len = d.Length - 1.4; if (len < 1) continue; var dir = d.Norm(); int n = (int)Math.Ceiling(len / 2.0);
            var side = new Vector3((float)-dir.Z, 0, (float)dir.X);
            for (int i = 0; i <= n; i++)
            {
                var p0 = from + dir * (len * i / n); double y0 = w.Floor(M.Frame, p0); var a = new Vector3((float)p0.X, (float)y0 + 0.55f, (float)p0.Z);
                foreach (var sd in new[] { -0.17f, 0.17f }) { var lg = new MeshInstance3D { Mesh = leg, MaterialOverride = steel, Scale = new(1, 0.6f, 1) }; _belts.AddChild(lg); lg.Position = new Vector3(a.X, (float)y0 + 0.27f, a.Z) + side * sd; }
                if (i == n) break; var p1 = from + dir * (len * (i + 1) / n); var b1 = new Vector3((float)p1.X, (float)w.Floor(M.Frame, p1) + 0.55f, (float)p1.Z); var seg = b1 - a;
                Put(belt, top, (a + b1) / 2, seg, seg.Length()); foreach (var sd in new[] { -0.23f, 0.23f }) Put(rail, steel, (a + b1) / 2 + side * sd, seg, seg.Length());
            }
        }
    }
    static IEnumerable<MeshInstance3D> Meshes(Node n) { foreach (var c in n.GetChildren()) { if (c is MeshInstance3D mi) yield return mi; foreach (var d in Meshes(c)) yield return d; } }
    /// <summary>Dust, streaks and scuffs over every mesh of the model as it wears (shaders/wear.gdshader); none on a module still near new. Each mesh is told where it stands under the model's root, so the dust rises from the module's feet wherever its part is.</summary>
    void Wear_()
    {
        _worn = (float)M.Wear; _wearMat ??= new ShaderMaterial { Shader = GD.Load<Shader>("res://shaders/wear.gdshader") }; bool on = _worn > 0.08f; var inv = _m.GlobalTransform.AffineInverse();
        foreach (var mi in _skins)
        {
            if (!IsInstanceValid(mi)) continue; mi.MaterialOverlay = on ? _wearMat : null; if (!on) continue; var t = inv * mi.GlobalTransform; var b = t.Basis;
            mi.SetInstanceShaderParameter("wear", _worn); mi.SetInstanceShaderParameter("row_x", new Vector4(b.X.X, b.Y.X, b.Z.X, t.Origin.X)); mi.SetInstanceShaderParameter("row_y", new Vector4(b.X.Y, b.Y.Y, b.Z.Y, t.Origin.Y)); mi.SetInstanceShaderParameter("row_z", new Vector4(b.X.Z, b.Y.Z, b.Z.Z, t.Origin.Z));
        }
    }
    /// <summary>Seconds the freight lander takes to come down from overhead, stands on the pad after the call, and takes to climb away; the height it comes from, m.</summary>
    const double Descent = 120, Stand = 60, Climb = 60, From = 350;
    /// <summary>A pad's freight lander, worked out from the pad's own clock: it comes down in the two minutes before the call, stands while the goods change hands, and climbs away, its jets lit while it flies. Nothing comes while the base is unpowered or its owner away (its clock stops then).</summary>
    void Lander(World w)
    {
        if (_core == null || !M.On || !_lit) { _lander!.Visible = false; return; }
        double t = M.Part * 3600 + Math.Max(0, w.Now - _core.At), lead = World.FreightHours * 3600 - t; double h; bool fly;
        if (lead < 0) { h = 0; fly = false; }   /* down, the call not yet made: the base works itself out once a minute */
        else if (lead <= Descent) { double k = lead / Descent; h = From * k * k; fly = lead > 0.5; }   /* slowing as it comes down */
        else if (t <= Stand) { h = 0; fly = false; }
        else if (t <= Stand + Climb) { double k = (t - Stand) / Climb; h = From * k * k; fly = true; }
        else { _lander!.Visible = false; return; }
        _lander!.Visible = true; _lander.Position = new Vector3((float)(h * 0.5), 0.2f + (float)h, (float)(h * 0.2)); _lander.Rotation = new Vector3(0, (float)(h / From) * 1.2f, 0);
        float flick = 0.85f + 0.15f * Mathf.Sin((float)w.Now * 37); if (_jets != null) _jets.Visible = fly; _jetLight!.Visible = fly; _jetLight.LightEnergy = 2.5f * flick;
    }
    /// <summary>Every quarter second: what its parts show.</summary>
    public void Tick(World w, float dt)
    {
        if (_wing != null) { float want = 0; if (w.Spot(M.Frame) is { } g) { var s = g.Rot.Inv() * (w.BodyRot(g.Body, w.Now).Inv() * (w.BodyNow[0] - w.BodyNow[g.Body])).Norm(); var l = Unturn(s); if (l.Y > 0) want = Mathf.Clamp(Mathf.Atan2((float)l.Z, (float)l.Y), -1.05f, 1.05f); } var r = _wing.Rotation; r.X = Mathf.MoveToward(r.X, want, dt * 0.05f); _wing.Rotation = r; }   /* slowly, as a tracker does */
        for (int i = 0; i < 4; i++) if (_doors[i] is { } d) { bool open = i < 2 ? M.In : M.Out; _open[i] = Mathf.MoveToward(_open[i], open ? 1 : 0, dt * 1.6f); d.Position = _shut[i] + new Vector3((i % 2 == 0 ? -0.48f : 0.48f) * _open[i], 0, 0); }   /* the halves slide apart into the walls */
        if (_auger != null && _busy) _auger.RotateY(dt * 4.5f);
        if (_drone != null) { _spin += dt; var want = _away ? _to + new Vector3(Mathf.Cos(_spin * 0.7f) * 0.9f, Mathf.Sin(_spin * 2.1f) * 0.1f, Mathf.Sin(_spin * 0.7f) * 0.9f) : _home; _drone.Position = _drone.Position.MoveToward(want, dt * 2.5f); }   /* out to the module it mends and round it, then home to the dock */
        if (_lander != null) Lander(w);
        if (_term != null) { _term.Show(_lit && M.On ? M.Comp?.Term : null); _term.Poll(); }
        if (Mathf.Abs((float)M.Wear - _worn) > 0.01f || _drone != null && _away) Wear_();
        if (_beacon != null) { _blink = (_blink + dt) % 1.6f; _beacon.Visible = _lit && _blink < 0.25f; }
        if ((_next -= dt) > 0) return; _next = 0.25f; var core = _core = w.CoreOf(M); var b = core != null ? w.BaseOf(core) : new() { M }; var (kwh, max) = w.Stored(b); _b = b; _kwh = kwh;
        if (_gauge != null) _gauge.Scale = new(Mathf.Max(0.001f, (float)(max > 0 ? kwh / max : 0)), 1, 1);
        for (int i = 0; i < 4; i++) if (_cells[i] != null) _cells[i]!.Visible = i < M.Cells;
        if (_screen != null) _screen.Text = Console_(w, b, kwh, max);
        if (_fill != null) _fill.Scale = new(1, Mathf.Max(0.001f, (float)(M.Ice / World.HopperKg)), 1); if (_level != null) _level.Scale = new(1, Mathf.Max(0.001f, (float)(M.Water / World.MelterKg)), 1);
        if (_auger != null) _busy = M.On && kwh > 0 && core != null && M.Ice < World.HopperKg - 0.01 && w.IceUnder(M) > 0;
        _lit = kwh > 0; if (_lamps != null) _lamps.Visible = kwh > 0 && World.WetOf(b).water > 0.01;
        if (_drone != null) { _away = kwh > 0 && World.Mending(b, M) && w.Modules.FirstOrDefault(x => x.Id == M.Tend) is { } t && t != M; if (_away && w.Modules.First(x => x.Id == M.Tend) is var tm) _to = Transform.AffineInverse() * (tm.Pos.V() + new Vector3(0, (float)tm.Def.Size.Y + 0.9f, 0)); }
        if (M.Kind == "silo") Belts(w, core != null ? w.RigsOn(b) : new());
        if (_lamp != null) { _lamp.Visible = kwh > 0; _lockLamp!.Visible = kwh > 0; _lockLamp.LightColor = M.Goal != 0 ? new("ffb060") : new("dcefff"); }
    }
    D3 Unturn(D3 v) => (M.Turn & 3) switch { 0 => v, 1 => new(-v.Z, v.Y, v.X), 2 => new(-v.X, v.Y, -v.Z), _ => new(v.Z, v.Y, -v.X) };
    /// <summary>The core's console: the base's power, what comes in and goes out, how long the store lasts, its modules and the extractors it runs. What the machine knows, nothing more.</summary>
    string Console_(World w, List<Module> b, double kwh, double max)
    {
        double net = M.Gen - M.Draw; var rigs = w.RigsOn(b); string lasts = net < -1e-3 ? $"{kwh / -net:0.0} H LEFT" : net > 1e-3 && kwh < max - 0.05 ? $"FULL IN {(max - kwh) / net:0.0} H" : kwh >= max - 0.05 ? "FULL" : "STEADY";
        string bar = new string('|', (int)Math.Round(max > 0 ? kwh / max * 20 : 0)).PadRight(20, '.');
        var (air, amax) = World.AirOf(b); var habs = b.Where(m => m.Kind == "hab").ToList();
        return $"{M.Name.ToUpper()}\n\nSTORE  {kwh:0.0} / {max:0} KWH\n[{bar}]\n{lasts}\n\nIN   {M.Gen:0.00} KW\nOUT  {M.Draw:0.00} KW\n{(amax > 0 ? $"\nAIR  {air:0} / {amax:0} M3" : "")}{(b.Any(m => m.Kind is "icedrill" or "melter") && World.WetOf(b) is var (ice, wat) ? $"\nICE  {ice:0} KG   WATER  {wat:0} KG" : "")}{string.Concat(habs.Select(h => $"\nHAB  {World.RoomP(h) * 100:0}%{(h.Stale > 0.3 ? " STALE" : "")}"))}{(b.Count(m => m.Wear >= World.WornFrom) is > 0 and var worn ? $"\nWORN  {worn} MODULE{(worn > 1 ? "S" : "")}" : "")}{(b.FirstOrDefault(m => m.Kind == "pad") is { } pd ? $"\nFREIGHT IN {Math.Max(0, World.FreightHours - pd.Part):0.0} H" : "")}\n\nMODULES     {b.Count}\nEXTRACTORS  {rigs.Count}";
    }
}

public partial class Main
{
    readonly Dictionary<int, ModuleView> _modules = new(); Node3D? _ghost; string _ghostKit = ""; bool _ghostOk;
    /// <summary>Every base module near, standing in its ground frame; and where the kit the local player carries would go.</summary>
    void Modules_(World w, float dt)
    {
        foreach (var (id, mv) in _modules.ToList()) if (!IsInstanceValid(mv) || w.Modules.All(x => x.Id != id)) { if (IsInstanceValid(mv)) mv.QueueFree(); _modules.Remove(id); }
        foreach (var m in w.Modules)
        {
            var on = Holder(m.Frame); _modules.TryGetValue(m.Id, out var have); if (on == null) { if (have != null) { have.Visible = false; have.Hush(); } continue; }
            if (have == null) { have = new ModuleView { M = m }; on.AddChild(have); _modules[m.Id] = have; } else if (have.GetParent() != on) have.Reparent(on, false);
            have.M = m; have.Visible = true; have.Transform = new Transform3D(new Basis(Vector3.Up, m.Turn * Mathf.Pi / 2), m.Pos.V()); have.Tick(w, dt); have.Hear(w, dt);
        }
        Ghost(w);
    }
    /// <summary>A pale copy of the module a carried kit would make, where it would stand: blue where it can go, red where it cannot.</summary>
    void Ghost(World w)
    {
        if (_ghost != null && !IsInstanceValid(_ghost)) _ghost = null; var kit = P.Load?.Big ?? ""; bool show = ModuleDef.IsKit(kit) && World.IsGround(P.Frame) && P.Walking && !P.Dead; if (!show) { if (_ghost != null) _ghost.Visible = false; return; }
        var (why, at, turn, frame) = w.Siting(P, kit); var on = Holder(frame); if (on == null) { if (_ghost != null) _ghost.Visible = false; return; }
        if (_ghost == null || _ghostKit != kit || !IsInstanceValid(_ghost)) { _ghost?.QueueFree(); _ghost = Models.Make("bm_" + kit[4..], this); _ghostKit = kit; _ghostOk = !(why == ""); }
        if (_ghost.GetParent() != on) { if (_ghost.GetParent() is { } gp) gp.RemoveChild(_ghost); on.AddChild(_ghost); }
        if (_ghostOk != (why == "")) { _ghostOk = why == ""; var mat = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, AlbedoColor = _ghostOk ? new Color(0.45f, 0.85f, 1f, 0.22f) : new Color(1f, 0.35f, 0.3f, 0.22f), CullMode = BaseMaterial3D.CullModeEnum.Back, NoDepthTest = false };
            foreach (var mi in _ghost.FindChildren("*", "MeshInstance3D", true, false).Cast<MeshInstance3D>()) { mi.MaterialOverride = mat; mi.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; } }
        _ghost.Visible = at.LengthSq > 0; _ghost.Transform = new Transform3D(new Basis(Vector3.Up, turn * Mathf.Pi / 2), at.V());
    }
}
