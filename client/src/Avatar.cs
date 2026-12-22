using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Another player, as the others see them. The limbs of art/crew.py are hung on each other and moved by what the player is doing.</summary>
public partial class Avatar : Node3D
{
    /// <summary>One set of clothes with its joints.</summary>
    sealed class Body
    {
        public Node3D Root, Hips, Head; public Node3D[] Arm = new Node3D[2], Fore = new Node3D[2], Thigh = new Node3D[2], Shin = new Node3D[2];
        public Body(string model, Node3D parent, Material band, Material farBand)
        {
            Root = new(); parent.AddChild(Root); Hips = new() { Position = new(0, Hip, 0) }; Root.AddChild(Hips); var m = Models.Make(model); foreach (var g in m.FindChildren("*", "MeshInstance3D", true, false).OfType<MeshInstance3D>()) for (int i = 0; i < g.Mesh.GetSurfaceCount(); i++) if (g.Mesh.SurfaceGetMaterial(i).ResourceName == "crew_band") g.SetSurfaceOverrideMaterial(i, band);
            Node3D Hang(string n, Node3D on, Vector3 from) { var p = Models.Part(m, n); var at = p.Position; p.Owner = null; p.GetParent().RemoveChild(p); var h = new Node3D { Position = at - from }; on.AddChild(h); h.AddChild(p); p.Position = Vector3.Zero; return h; }
            var hip = new Vector3(0, Hip, 0); var at = new Dictionary<string, Vector3>(); foreach (var n in new[] { "arm_l", "arm_r", "thigh_l", "thigh_r" }) at[n] = Models.Part(m, n).Position; Hang("body", Hips, hip); Head = Hang("head", Hips, hip);
            for (int i = 0; i < 2; i++) { var q = i == 0 ? "l" : "r"; Arm[i] = Hang("arm_" + q, Hips, hip); Fore[i] = Hang("fore_" + q, Arm[i], at["arm_" + q]); Thigh[i] = Hang("thigh_" + q, Hips, hip); Shin[i] = Hang("shin_" + q, Thigh[i], at["thigh_" + q]); } m.Free();
            // a simple version of every limb casts the shadows, and is all there is to see from further off
            var far = Models.Make(model + "_far"); foreach (var f in far.GetChildren().OfType<MeshInstance3D>().ToList()) { var near = (MeshInstance3D)Root.FindChild(f.Name, true, false); far.RemoveChild(f); f.Owner = null; near.GetParent().AddChild(f); f.Transform = Transform3D.Identity; f.CastShadow = GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; near.CastShadow = GeometryInstance3D.ShadowCastingSetting.Off; for (int i = 0; i < f.Mesh.GetSurfaceCount(); i++) if (f.Mesh.SurfaceGetMaterial(i).ResourceName == "crew_band_far") f.SetSurfaceOverrideMaterial(i, farBand); _limbs.Add((near, f)); } far.Free();
        }
        readonly List<(MeshInstance3D near, MeshInstance3D far)> _limbs = new(); bool _far;
        public void Far(bool on) { if (on == _far) return; _far = on; foreach (var (n, f) in _limbs) { n.Visible = !on; f.CastShadow = on ? GeometryInstance3D.ShadowCastingSetting.On : GeometryInstance3D.ShadowCastingSetting.ShadowsOnly; } }
    }
    const float Hip = 0.93f, Up = 0.43f, Low = 0.405f, Sole = 0.095f, Eye = 1.65f;
    static readonly string[] Colours = { "c4511f", "2f7f9e", "c79a1e", "5f8f3a", "9a3f7a", "d8d2c0", "3f59a8", "a52a2a", "2f9a80", "7a5fb0" };
    public Player P = null!; Body? _suit, _plain; Material _band = null!, _farBand = null!; SpotLight3D _lamp = null!; string _toolId = ""; float _grip; Node3D? _tool, _load; Drop? _held; OmniLight3D _arc = null!; float _t, _walk, _lie, _float, _sit, _low, _work, _type, _hold, _aim; string _frame = ""; bool _seen; double _look; Vector3 _at; Quaternion _turn = Quaternion.Identity; public bool Clear; public Vector3 Tag => GlobalTransform * new Vector3(0, _tall + (P.Walking ? 0.16f : 0.3f) , 0); float _tall = 1.8f;
    readonly float[] _j = new float[8];   // thigh, shin, arm, forearm; left then right
    /// <summary>The colour of someone's band. People living in wrecks wear no colour of the yard's.</summary>
    public static Color Colour(string id) { if (id.StartsWith('r')) return new("4a3b33"); int n = 0; foreach (var c in id) if (char.IsAsciiDigit(c)) n = n * 10 + c - 48; return new(Colours[n % Colours.Length]); }
    public override void _Ready()
    {
        var b = (ShaderMaterial)Models.Mat("crew_band").Duplicate(); b.SetShaderParameter(Sn.Of("tint"), Colour(P.Id)); _band = b; _farBand = new StandardMaterial3D { AlbedoColor = Colour(P.Id), Roughness = 0.85f }; _lamp = new SpotLight3D { SpotRange = 22, SpotAngle = 36, SpotAngleAttenuation = 1.1f, LightEnergy = 4, LightColor = new("f2f0e4"), ShadowEnabled = false, Visible = false, Position = new(0.13f, 0.23f, -0.2f) }; _arc = new OmniLight3D { LightColor = new("9fc4ff"), OmniRange = 4, Visible = false }; AddChild(_arc); Visible = false;
    }
    static float Ease(float a, float b, float dt, float k) => a + (b - a) * (1 - Mathf.Exp(-dt * k));
    /// <summary>How closely somebody has to be followed: everybody in front of the camera, every frame; the rest less often. Returns the time to catch up on, or nothing for now.</summary>
    public float Due(float dt, Camera3D cam, int turn)
    {
        _owed += dt; float d = GlobalPosition.DistanceTo(cam.GlobalPosition); bool seen = Visible && cam.IsPositionInFrustum(GlobalPosition + Vector3.Up * 0.9f) || d < 4; int every = !Visible ? 1 : seen ? d < 14 ? 1 : d < 30 ? 2 : 4 : d < 14 ? 3 : 8;
        bool far = ForceFar || (_isFar ? d > 16 : d > 18); _isFar = far; _suit?.Far(far); _plain?.Far(far); _lamp.ShadowEnabled = d < 10; if (turn % every != 0) return 0; var t = _owed; _owed = 0; return t;
    }
    /// <summary>For the test pictures.</summary>
    public static bool ForceFar; float _owed; bool _isFar;
    /// <summary>Where the rover somebody drives stands, in the same axes as them; and where in it they sit, over the seat a ship's pilot sits on.</summary>
    public Transform3D Seat = Transform3D.Identity; Vector3 _seatAt = SeatOf(VehicleDef.Rover); /// <summary>Where a seated body goes in the driver's seat of a vehicle: under its eye, as far below its seat's top as a body sitting on a chair. A passenger's own place is already moved over to theirs (World.SeatGap).</summary>
    static Vector3 SeatOf(VehicleDef k) => new((float)k.Eye.X, (float)k.Seat - 0.51f, (float)k.Eye.Z);
    public void Sync(World w, float dt, Node3D? on)
    {
        if (on == null || P.Frame == "") { Visible = false; _seen = false; return; } if (GetParent() != on) Reparent(on, false); _t += dt; var p = P;
        var rv = w.Rovers.FirstOrDefault(r => r.Rider == p.Id || r.Passenger == p.Id); if (rv != null) _seatAt = SeatOf(rv.Def); bool lies = p.Asleep || p.Dead && p.Walking, rides = rv != null; var pos = p.Pos.V(); var rot = p.Rot.Q().Normalized(); float tip = 0;
        if (p.Asleep && Bunk(w) is { } bunk) { pos = bunk.at; rot = new Quaternion(Vector3.Up, bunk.yaw); }
        if (!_seen || _frame != p.Frame || (pos - _at).Length() > 2.5f) { _at = pos; _turn = rot; _seen = true; } else { _at = _at.Lerp(pos, 1 - Mathf.Exp(-dt * 28)); _turn = _turn.Slerp(rot, 1 - Mathf.Exp(-dt * 24)); } _frame = p.Frame; Visible = true;
        var v = p.Vel.V(); if (p.Walking) v -= p.Up.V() * v.Dot(p.Up.V()); float sp = v.Length(), way = v.Dot(_turn * Vector3.Forward) < -0.2f ? -1 : 1, step = p.Walking && !p.Seated && !rides && !lies ? Mathf.Clamp(sp / 2.2f, 0, 1) : 0; _walk += way * sp * dt * (sp > 3.6f ? 3.3f : 4.1f);
        _float = Ease(_float, p.Walking || rides ? 0 : 1, dt, 7); _sit = Ease(_sit, p.Seated || rides || p.AtSensors || p.AtTerminal && p.TermAt.StartsWith("ship") && p.Walking ? 1 : 0, dt, 9); _low = Ease(_low, p.Crouched && p.Walking ? 1 : 0, dt, 10); _lie = Ease(_lie, lies ? 1 : 0, dt, p.Dead ? 5 : 30); bool works = p.Hold > 0 && p.HoldId != "", cuts = Torch.Cuts(p), lit = Torch.Lit(p); var inHand = p.Seated || rides || p.AtTerminal || lies ? "" : p.InHand; _grip = Ease(_grip, inHand != "" ? 1 : 0, dt, 9); _work = Ease(_work, works ? 1 : 0, dt, 9); _type = Ease(_type, p.AtTerminal ? 1 : 0, dt, 8); _hold = Ease(_hold, p.Load != null ? 1 : 0, dt, 10); _aim = Ease(_aim, p.Aiming && inHand == "pistol" && p.Reload <= 0 ? 1 : 0, dt, 8);
        float A = (sp > 3.6f ? 0.72f : 0.46f) * step, breath = Mathf.Sin(_t * 1.6f + p.Id.Length), drift = Mathf.Sin(_t * 0.7f);
        for (int i = 0; i < 2; i++)
        {
            float ph = _walk + (i == 0 ? 0 : Mathf.Pi), sw = Mathf.Sin(ph), go = Mathf.Max(0, Mathf.Cos(ph)), q = i == 0 ? -1 : 1; float th = A * sw + 0.05f * step, sh = -(0.06f + A * 1.5f * go + 0.1f * step), ar = -A * 0.75f * sw + 0.02f * breath, fo = 0.14f + A * (sp > 3.6f ? 1.6f : 0.5f);
            void To(ref float a, float b, float k) => a = Mathf.Lerp(a, b, k);
            To(ref th, 1.85f + A * 0.5f * sw, _low); To(ref sh, -2.25f - A * 0.3f * go, _low); To(ref ar, 0.5f, _low * 0.6f); To(ref fo, 0.8f, _low * 0.6f); To(ref th, 1.42f, _sit); To(ref sh, -1.35f, _sit); To(ref ar, 0.85f, _sit); To(ref fo, 0.75f, _sit);
            To(ref th, 0.32f + q * 0.14f + 0.06f * drift, _float); To(ref sh, -0.62f + q * 0.12f - 0.08f * drift, _float); To(ref ar, 0.5f + 0.08f * Mathf.Sin(_t * 0.9f + i), _float); To(ref fo, 0.75f, _float);
            float jig = Mathf.Sin(_t * (cuts ? 31 : 9)) * (cuts ? 0.01f : 0.07f); To(ref ar, (i == 1 ? 1.15f : 0.9f) + jig, _work); To(ref fo, (i == 1 ? 0.55f : 0.8f) - jig, _work); if (i == 1) { To(ref ar, 0.3f, _grip * (1 - _work)); To(ref fo, 1.15f, _grip * (1 - _work)); } To(ref ar, 0.42f, _type); To(ref fo, 1.05f + 0.05f * Mathf.Sin(_t * 13 + i * 2), _type); To(ref ar, 0.72f, _hold); To(ref fo, 0.95f, _hold); To(ref ar, 1.42f + Mathf.Clamp((float)p.Pitch, -0.6f, 0.6f), _aim); To(ref fo, i == 1 ? 0.08f : 0.3f, _aim); To(ref th, 0.06f, _lie); To(ref sh, -0.12f - 0.1f * i, _lie); To(ref ar, 0.1f, _lie); To(ref fo, 0.4f, _lie);
            int o = i * 4; _j[o] = th; _j[o + 1] = sh; _j[o + 2] = ar; _j[o + 3] = fo;
        }
        // the hips are as high as the longer leg allows
        float stand = Sole + Mathf.Max(Up * Mathf.Cos(_j[0]) + Low * Mathf.Cos(_j[0] + _j[1]), Up * Mathf.Cos(_j[4]) + Low * Mathf.Cos(_j[4] + _j[5])), hips = Mathf.Lerp(Mathf.Lerp(stand, 0.46f, _sit), Hip, Mathf.Max(_float, _lie)), lean = 0.34f * _low + (sp > 3.6f ? 0.16f : 0.04f) * step + 0.12f * _work - 0.04f * _hold; lean = Mathf.Lerp(lean, 0.12f, _float) * (1 - _lie); _tall = Mathf.Lerp(hips + 0.86f, 0.5f, _lie); float nod = Mathf.Clamp((float)p.Pitch, -1.1f, 1.1f) * 0.75f * (1 - _lie);
        tip = _lie * Mathf.Pi / 2; var basis = new Basis(_turn * new Quaternion(Vector3.Right, (float)(p.Walking || rides ? 0 : p.Pitch))); var down = basis * new Vector3(0, -Eye * _float, 0); Seat = new Transform3D(new Basis(_turn), _at); if (rides) down = basis * _seatAt; Transform = new Transform3D(basis, _at + down);
        bool suit = p.SuitOn || p.Dead && p.DiedSuited; var b = suit ? _suit ??= new Body("crew_suit", this, _band, _farBand) : _plain ??= new Body("crew_plain", this, _band, _farBand); if (_suit != null) _suit.Root.Visible = suit; if (_plain != null) _plain.Root.Visible = !suit;
        b.Root.Transform = new Transform3D(new Basis(Vector3.Right, tip), new Vector3(0, 0.15f * _lie, -0.9f * _lie)); b.Hips.Position = new(0, hips + 0.018f * step * Mathf.Abs(Mathf.Sin(_walk)), 0); b.Hips.Rotation = new(-lean, 0.07f * step * Mathf.Sin(_walk), 0); b.Head.Rotation = new(nod + lean + (p.Walking ? 0 : 0.15f) * (1 - _lie), 0, 0);
        for (int i = 0; i < 2; i++) { float q = i == 0 ? -1 : 1, spread = 0.06f + 0.14f * _float + 0.1f * _low; int o = i * 4; b.Thigh[i].Rotation = new(_j[o] + lean, 0, q * (0.03f + 0.07f * _float + 0.12f * _sit + 0.16f * _low)); b.Shin[i].Rotation = new(_j[o + 1], 0, 0); b.Arm[i].Rotation = new(_j[o + 2] + lean * 0.6f, -q * 0.22f * Mathf.Max(_work, _type), q * (spread - 0.2f * _hold)); b.Fore[i].Rotation = new(_j[o + 3], q * 0.25f * Mathf.Max(_type, _work), 0); }
        if (_lamp.GetParent() != b.Head) { if (_lamp.GetParent() is { } old) old.RemoveChild(_lamp); b.Head.AddChild(_lamp); } _lamp.Visible = p.Lamp && !p.Dead;
        if (inHand != _toolId) { _tool?.QueueFree(); _tool = null; _toolId = inHand; if (inHand != "") { bool t = inHand is "drill" or "torch" or "pistol"; _tool = Models.Make(t ? "hand_" + inHand : "item_" + inHand); if (t) foreach (var n in new[] { "arms", "arml" }) if (Models.Part(_tool, n) is { } arm) arm.Visible = false; _tool.Scale = Vector3.One * (inHand == "pistol" ? 1 : t ? 0.6f : InHand.Size(inHand)); _tool.Position = new(0, -0.33f, -0.02f); _tool.Rotation = new(-1.5f, 0, 0); } }
        if (_tool != null && _tool.GetParent() != b.Fore[1]) { _tool.GetParent()?.RemoveChild(_tool); b.Fore[1].AddChild(_tool); } _arc.Visible = lit; if (lit) { _arc.Position = new(0.12f, 1.2f, -0.75f); _arc.LightEnergy = 1.2f + 1.6f * GD.Randf(); }
        if (p.Load?.Big != _held?.Big || (p.Load == null) != (_held == null)) { _load?.QueueFree(); _load = null; _held = p.Load; if (_held != null && _held.Big != "") { _load = Carry.Model(_held); AddChild(_load); } } if (_load != null && _held != null) { var z = World.SizeOf(_held.Big); _load.Position = new(0, hips + 0.12f, -0.3f - (float)z.Z * 0.42f); _load.Scale = Vector3.One * 0.8f; }
    }
    (Vector3 at, float yaw)? Bunk(World w)
    {
        var s = w.RoomOf(P).ship; if (s == null) return null; var f = s.Def.Fixtures.FirstOrDefault(x => x.Kind == Fx.Bunk); if (f == null) return null; var c = new D3(f.Box.Center.X, f.Box.Max.Y + 0.01, f.Box.Center.Z); var along = new D3(0, 0, 1); if (P.Frame != s.Id) { var b = w.BayOf(s); c = b.Out(c); along = b.OutDir(along); } var d = along.V(); return (c.V(), Mathf.Atan2(-d.X, -d.Z));
    }
    /// <summary>Whether nothing solid is between the local player and this one; checked a few times a second.</summary>
    public void Peek(World w, Player me, double now) { if (now < _look) return; _look = now + 0.25; Clear = w.Sees(me, P); }
}
