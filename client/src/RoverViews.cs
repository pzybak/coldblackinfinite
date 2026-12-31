using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A rover as drawn: its body, its wheels turning as it rolls and the front pair steered (the rear pair against it, where they steer too), its headlights while somebody drives it, and the screen on its dash.</summary>
public partial class RoverView : Node3D
{
    public Rover V = null!; Node3D _m = null!; Node3D[] _wheel = null!; SpotLight3D[] _lamp = null!; float _lean; int _steered; OmniLight3D? _cab; Label3D _screen = null!; float _roll, _steer, _next; Vector3 _was; Quaternion _wasQ = Quaternion.Identity; bool _has; Node3D? _tray; string _trayWas = "";
    /// <summary>Every vehicle drawn just now: city traffic swings out round them (TrafficView).</summary>
    public static readonly HashSet<RoverView> Live = new();
    public override void _ExitTree() => Live.Remove(this);
    public override void _Ready()
    {
        Live.Add(this);
        bool bike = V.Kind == "bike", big = V.Kind == "hauler"; _m = Models.Make(V.Kind, this); string[] n = bike ? new[] { "wheel_f", "wheel_r" } : big ? new[] { "wheel_fl", "wheel_fr", "wheel_ml", "wheel_mr", "wheel_rl", "wheel_rr" } : new[] { "wheel_fl", "wheel_fr", "wheel_rl", "wheel_rr" }; _wheel = n.Select(x => Models.Part(_m, x)).ToArray(); _steered = bike ? 1 : 2;
        var lamps = bike ? new[] { new Vector3(0, 0.8f, -0.97f) } : big ? new[] { new Vector3(-0.8f, 1.32f, -3.2f), new(0.8f, 1.32f, -3.2f) } : new[] { new Vector3(-0.45f, 0.86f, -1.72f), new(0.45f, 0.86f, -1.72f) }; _lamp = lamps.Select((at, i) => new SpotLight3D { SpotRange = bike ? 70 : 50, SpotAngle = bike ? 24 : 30, SpotAngleAttenuation = 0.9f, LightEnergy = bike ? 9 : 7, LightColor = new("f4efe2"), ShadowEnabled = i == 0, Position = at, Rotation = new(-0.08f, 0, 0), Visible = false }).ToArray(); foreach (var l in _lamp) AddChild(l);
        if (big) { _cab = new OmniLight3D { OmniRange = 2.4f, LightEnergy = 0.35f, LightColor = new("ffd9b0"), ShadowEnabled = false, Position = new(0, 2.85f, -1.7f), Visible = false }; AddChild(_cab); }   /* a dim lamp in the hauler's closed cab */
        var face = bike ? new Node3D { Position = new(0, 1.0f, -0.5f), Rotation = new(-0.9f, 0, 0) } : big ? new Node3D { Position = new(-0.55f, 2.22f, -2.52f), Rotation = new(-0.6f, 0, 0) } : new Node3D { Position = new((float)World.RoverEye.X, 1.12f, -0.8f), Rotation = new(-0.75f, 0, 0) }; AddChild(face);   /* where art/rover.py and art/bike.py put the screen */
        _screen = new Label3D { Font = Type.Text, FontSize = 30, PixelSize = bike ? 0.00042f : 0.0009f, Modulate = new("9fe8c0"), OutlineSize = 0, Shaded = false, DoubleSided = false, HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, Position = bike ? new(-0.092f, 0.05f, 0.016f) : new(-0.225f, 0.1f, 0.027f), VisibilityRangeEnd = 9, LineSpacing = -4 }; face.AddChild(_screen);
    }
    /// <summary>Moves the wheels and the lights, and every quarter second what the screen shows. driven: somebody is in the seat; mine: it is the local player.</summary>
    public void Tick(World w, Player me, bool driven, bool mine, float dt)
    {
        var at = GlobalPosition; var q = GlobalTransform.Basis.GetRotationQuaternion(); var fwd = q * Vector3.Forward;
        if (_has && dt > 0)
        {
            float run = (at - _was).Dot(fwd); _roll += run / (V.Kind == "hauler" ? 0.56f : V.Kind == "bike" ? 0.36f : 0.42f); float yaw = (_wasQ.Inverse() * q).GetEuler().Y / dt, sp = run / dt; float want = mine ? -(float)me.In.X * 0.55f / (1 + Mathf.Abs(sp) / 6) : Mathf.Abs(sp) > 0.5f ? Mathf.Clamp(Mathf.Atan(yaw * (float)(V.Def.FourSteer ? V.Def.HalfBase : 2 * V.Def.HalfBase) / sp), -0.55f, 0.55f) : _steer;
            _steer = Mathf.Lerp(_steer, want, 1 - Mathf.Exp(-dt * 8)); if (V.Kind == "bike") _lean = Mathf.Lerp(_lean, Mathf.Clamp(Mathf.Atan(yaw * sp / 9.81f), -0.6f, 0.6f), 1 - Mathf.Exp(-dt * 6));   /* a bike leans into a bend as far as the bend asks */
        }
        _was = at; _wasQ = q; _has = true; Tray();
        int front = _steered; for (int i = 0; i < _wheel.Length; i++) _wheel[i].Basis = (i < front ? new Basis(Vector3.Up, _steer) : V.Def.FourSteer && i >= _wheel.Length - 2 ? new Basis(Vector3.Up, -_steer) : Basis.Identity) * new Basis(Vector3.Right, -_roll);
        if (V.Kind == "bike") _m.Basis = new Basis(Vector3.Forward, -_lean);
        foreach (var l in _lamp) l.Visible = driven; if (_cab != null) _cab.Visible = driven; if ((_next -= dt) > 0) return; _next = 0.25f; _screen.Visible = driven;
        if (driven) _screen.Text = mine ? Readout(w, me) : $"BAT {V.Battery:0}%";
    }
    /// <summary>What rides on the cargo tray, strapped down where the sim put it; made again only when that changes.</summary>
    void Tray()
    {
        var key = string.Join(",", V.Tray.Select(d => d.Big + d.Items.Sum(i => i.Value))); if (key == _trayWas) return; _trayWas = key; _tray?.QueueFree(); _tray = null; if (V.Tray.Count == 0) return;
        _tray = new Node3D(); AddChild(_tray); foreach (var d in V.Tray) { var m = Carry.Model(d); m.Position = d.Pos.V(); m.Rotation = new(0, (float)d.Turn + Mathf.Pi, 0); _tray.AddChild(m); }
    }
    /// <summary>What the rover's own instruments know: its speed and charge, which way it heads, and the beacons it hears: the camps on this ground, and the places its driver's work is at.</summary>
    string Readout(World w, Player me)
    {
        int b = w.GroundBody(me.Frame); if (b < 0 && w.Sys.Sites.FirstOrDefault(s => s.Id == me.Frame) is { Ground: not "" } st) b = w.GroundBody(st.Ground); if (b < 0) return "";   /* in a port's bay: on the ground it stands on */ var (fp, _, fr, _) = w.FramePose(me.Frame); var inv = w.BodyRot(b, w.BodyAt).Inv(); var R = w.Sys.Bodies[b].R; D3 Dir(D3 wp) => inv * (wp - w.BodyNow[b]).Norm();
        var here = Dir(fp + fr * me.Pos); var ahead = Dir(fp + fr * (me.Pos + (me.Rot * D3.Forward).With(1, 0).Norm() * 50)); double hdg = World.BearingDeg(here, ahead), sp = me.Vel.With(1, 0).Length * 3.6;
        string Beacon(string tag, D3 n) { double km = (n - here).Length * R / 1000, brg = World.BearingDeg(here, n); var nm = tag.Length > 12 ? tag[..12] : tag; return $"{nm,-12} {(km < 10 ? $"{km:0.0}" : $"{km:0}"),5} km {brg:000}"; }
        var lines = new List<string> { $"{sp,3:0} km/h   BAT {V.Battery:0}%", $"HDG {hdg:000} {World.Compass(hdg).ToUpper()}" };
        foreach (var s in w.Sys.Sites) if (s.Ground != "" && w.GroundOf(s) == b && w.Spot(s.Ground) is { } g) lines.Add(Beacon(s.Name.ToUpper(), g.Origin.Norm()));
        foreach (var c in me.Jobs) if (World.IsGround(c.Site) && w.PlaceOf(c.Site) is { } pl && pl.Body == b && !w.Done(me, c) && lines.Count < 5) lines.Add(Beacon(pl.Name.ToUpper(), pl.N));
        return string.Join("\n", lines);
    }
}

public partial class Main
{
    readonly Dictionary<string, RoverView> _rovers = new(); readonly Dictionary<string, Node3D> _grounds = new(); readonly HashSet<string> _groundUsed = new();
    /// <summary>The node things in a frame hang on: a ship's, a site's or a place's view, or one standing for a stretch of plain ground, made when first asked for.</summary>
    Node3D? Holder(string frame)
    {
        if (_ships.TryGetValue(frame, out var s)) return s; if (_sites.TryGetValue(frame, out var v)) return v; if (!World.IsGround(frame) || W!.Spot(frame) == null) return null; _groundUsed.Add(frame);
        if (!_grounds.TryGetValue(frame, out var g) || !IsInstanceValid(g)) { g = new Node3D(); _world.AddChild(g); _grounds[frame] = g; PlaceGround(g, frame); } return g;
    }
    void PlaceGround(Node3D g, string frame) { var (fp, _, fr, _) = W!.FramePose(_b.Frame); var (gp, _, gr, _) = W.FramePose(frame); var inv = fr.Inv(); g.Transform = new Transform3D(new Basis((inv * gr).Q()), (inv * (gp - fp)).V()); }
    /// <summary>Keeps each stretch of ground where it is relative to the eye, and lets go of those nothing stands on.</summary>
    void Grounds() { foreach (var (id, g) in _grounds.ToList()) { if (!IsInstanceValid(g)) { _grounds.Remove(id); continue; } if (_groundUsed.Contains(id) || g.GetChildCount() > 0) PlaceGround(g, id); else { g.QueueFree(); _grounds.Remove(id); } } _groundUsed.Clear(); }
    /// <summary>Every rover near: the local player's own drawn where the camera is, one somebody else drives under them, the rest where they were parked. Then its sounds, for whoever is in its seat.</summary>
    void Rovers(World w, float dt)
    {
        foreach (var (id, rv) in _rovers.ToList()) if (!IsInstanceValid(rv) || w.Rovers.All(x => x.Id != id)) { if (IsInstanceValid(rv)) rv.QueueFree(); _rovers.Remove(id); }
        foreach (var v in w.Rovers)
        {
            bool mine = P.Rides == v.Id; Node3D? on; Transform3D t;
            if (mine) { on = _world; t = new Transform3D(new Basis(P.Rot.Q()), _setEye - (P.Rot * (v.Def.Eye + (v.Passenger == P.Id ? v.Def.Gap : D3.Zero))).V()); }
            else if (v.Rider != "" && _people.TryGetValue(v.Rider, out var a) && IsInstanceValid(a) && a.Visible && a.GetParent() is Node3D ap) { on = ap; t = a.Seat; }
            else { on = Holder(v.Frame); t = new Transform3D(new Basis(v.Rot.Q()), v.Pos.V()); }
            _rovers.TryGetValue(v.Id, out var have); if (on == null) { if (have != null) have.Visible = false; continue; }
            if (have == null) { have = new RoverView { V = v }; on.AddChild(have); _rovers[v.Id] = have; } else if (have.GetParent() != on) have.Reparent(on, false);
            have.V = v; have.Visible = true; have.Transform = t; have.Tick(w, P, v.Rider != "" || mine, mine, dt);
        }
        Grounds(); float sp = P.Rides == "" ? 0 : (float)P.Vel.With(1, 0).Length, push = P.Rides == "" ? 0 : Mathf.Abs((float)P.In.Z), amb = Set.Ambience * 2;
        float top = (float)VehicleDef.OfId(P.Rides).Top, pitch = P.Rides.StartsWith("bk") ? 1.25f : P.Rides.StartsWith("hl") ? 0.72f : 1;   /* a bike's motor is smaller and runs faster, a hauler's bigger and slower */
        Snd.Loop("rover_motor", P.Rides == "" ? 0 : (0.05f + 0.16f * Mathf.Min(1, sp / top) + 0.1f * push) * amb, pitch * (0.55f + 0.8f * Mathf.Min(1, sp / top) + 0.1f * push)); Snd.Loop("rover_roll", P.Rides == "" || P.Grounded == 0 ? 0 : 0.3f * Mathf.Min(1, sp / 5) * amb, 0.7f + 0.5f * Mathf.Min(1, sp / 12));
    }
}
