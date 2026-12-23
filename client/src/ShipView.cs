using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Draws one ship from its definition and live state. Reads the simulation, never writes it.</summary>
public partial class ShipView : Node3D
{
    /// <summary>How hard her engines and thrusters are pushing, 0..1, as seen from outside: what other people hear of her.</summary>
    public float Burn;
    public Ship S = null!; StructureDef D = StructureDef.Kestrel; ShipLook L = ShipLook.Kestrel; bool _kestrel = true; readonly List<(OmniLight3D l, int room, float e)> _lights = new(); readonly List<(MeshInstance3D m, int room)> _strips = new(); readonly List<StandardMaterial3D> _stripMats = new();
    readonly List<Node3D> _doors = new(); readonly List<float> _doorT = new(); readonly Node3D[] _levers = new Node3D[6]; readonly MeshInstance3D[] _leds = new MeshInstance3D[6]; Node3D[] _valves = new Node3D[8]; readonly MeshInstance3D?[] _cables = new MeshInstance3D?[StructureDef.ShipDevices.Length]; readonly int[] _cableFor = new int[StructureDef.ShipDevices.Length];
    readonly List<MeshInstance3D> _doorLeds = new(); readonly Dictionary<int, Node3D> _faults = new(); readonly Dictionary<int, Node3D> _fires = new(); OmniLight3D _core = null!, _siren = null!; Node3D _ring = null!; public TermDraw Term = null!, Mfd = null!; ShaderMaterial _termMat = null!, _mfdMat = null!; Node3D _exhaust = null!; StandardMaterial3D _flame = null!; readonly Node3D[] _mods = new Node3D[2]; readonly string[] _modName = { "?", "?" }; OmniLight3D[] _engineLights = new OmniLight3D[2]; float _t; Node3D _gear = null!;
    /// <summary>The engineer's console's two screens and each module's own, with what each last drew.</summary>
    readonly Live[] _eng = new Live[2]; readonly string[] _engSig = { "", "" }; readonly Live?[] _modLive = new Live?[2]; readonly string[] _modSig = { "", "" };
    public static Color CabinTint = new("ffe3c2"); string _carried = "";

    public static Dictionary<int, string> FaultPrompt = new();
    static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

    static readonly string[] RoomModel = { "", "cabin", "corridor", "life", "airlock", "workshop", "engineering", "hold" };
    Node3D[] _rooms = new Node3D[8]; bool[] _seen = new bool[8]; readonly Node3D?[] _k = new Node3D?[8];
    /// <summary>Where the Kestrel's room k is in this hull: a node in whichever room holds that module, placed so the Kestrel's coordinates work inside it. Null if this hull has none.</summary>
    Node3D K(int k) => _k[k]!; readonly Node3D[] _needles = new Node3D[6]; readonly MeshInstance3D[] _cells = new MeshInstance3D[6]; Node3D? _suit; Node3D _hull = null!;
    public override void _Ready()
    {
        D = S.Def; L = ShipLook.Of(S.Model); _kestrel = S.Model is "kestrel" or ""; int n = D.Rooms.Count; _rooms = new Node3D[n]; _seen = new bool[n]; _valves = new Node3D[n];
        for (int i = 0; i < n; i++) { AddChild(_rooms[i] = new Node3D()); _seen[i] = true; if (L.Rooms.TryGetValue(i, out var m)) Models.Make(m, _rooms[i]); }
        for (int k = 0; k < 8; k++) { var (r, off) = D.Graft[k]; if (r < 0) continue; if (off.Length < 1e-9) _k[k] = _rooms[r]; else { _k[k] = new Node3D { Position = off.V() }; _rooms[r].AddChild(_k[k]); } if (k != 0 && L.Modules.TryGetValue(k, out var own)) Models.Make(own, _k[k]); else if (RoomModel[k] != "") Models.Make(RoomModel[k], _k[k]); }
        Shell(); Dress(); Fixtures(); Cockpit(); Signs(); Exterior();
    }

    /// <summary>Rooms nobody can see into are not drawn. Sight passes through open doors, the cockpit glass and the cabin window.</summary>
    float _owed; int _turn; bool _away;
    /// <summary>A ship some way off needs no interior and no close attention. Returns the time to catch up on, or nothing for now.</summary>
    public float Due(float dt, bool aboard)
    {
        _owed += dt; _turn++; var cam = GetViewport().GetCamera3D(); float d = cam == null || aboard ? 0 : GlobalPosition.DistanceTo(cam.GlobalPosition); _away = d > (_away ? 55 : 60); if (_turn > 1 && (_turn + GetIndex()) % (d < 60 ? 1 : d < 400 ? 6 : 15) != 0) return 0; var t = _owed; _owed = 0; return t;
    }
    void Look()
    {
        var cam = GetViewport().GetCamera3D(); if (cam == null) return; var at = ToLocal(cam.GlobalPosition); int room = D.RoomAt(new(at.X, at.Y, at.Z)); var see = new bool[_rooms.Length]; var q = new Queue<int>(); void Add(int r) { if (!_away && r >= 0 && !see[r]) { see[r] = true; q.Enqueue(r); } }
        if (room >= 0) Add(room); else { Add(D.Bridge); if (_kestrel && at.X < -2.4f) Add(1); if (_doorT[D.LockOut] > 0) Add(D.Airlock); }
        for (int i = 0; i < _doors.Count; i++) { var b = D.Doors[i].Box.Grow(0.12); if (b.Has(new(at.X, at.Y, at.Z))) { Add(D.Doors[i].A); Add(D.Doors[i].B); } }
        while (q.TryDequeue(out int r)) for (int i = 0; i < _doors.Count; i++) if (_doorT[i] > 0) { if (D.Doors[i].A == r) Add(D.Doors[i].B); else if (D.Doors[i].B == r) Add(D.Doors[i].A); }
        _hull.Visible = _away || room < 0 || see[D.Bridge] || see[D.Airlock] && _doorT[D.LockOut] > 0;
        for (int i = 0; i < _rooms.Length; i++) if (_seen[i] != see[i]) { _seen[i] = see[i]; _rooms[i].Visible = see[i]; }
    }

    void Shell()
    {
        var k = new Kit(); foreach (var s in D.Solids) if (s.Mat is not ("prop" or "canopy" or "floor" or "hull")) k.Box(s.Box, s.Mat); k.Build(this);  // behind the modelled rooms: keeps light in
        var g = new Kit(); foreach (var s in D.Glass) g.Box(s.Box, "glass"); g.Build(this, false);
        for (int i = 0; i < D.Doors.Count; i++)
        {
            var b = D.Doors[i].Box; bool x = b.Size.X > b.Size.Z && i != D.LockOut; var sz = b.Size.V(); var n = new Node3D { Position = b.Center.V(), Rotation = new(0, x ? 0 : Mathf.Pi / 2, 0) }; AddChild(n); var leaf = Models.Make(L.Door + ((x ? sz.X : sz.Z) > 1.1f ? "door120" : "door100")); n.AddChild(leaf);
            foreach (var (side, yaw) in new[] { (1, 0f), (-1, Mathf.Pi) })
            {   // stencils: where the door leads, seen from each side
                var ctr = b.Center + (x ? new D3(0, 0, -side * 0.4) : new D3(-side * 0.4, 0, 0)); int to = D.RoomAt(new(ctr.X, 1, ctr.Z)); string nm = to < 0 ? "Vacuum" : D.Rooms[to].Name;
                float hw = (x ? sz.X : sz.Z) / 4; foreach (var q in new[] { -1, 1 }) Art.Put(Models.Part(leaf, q * side < 0 ? "L" : "R"), q < 0 ? Art.Stencil(to < 0 ? "EVA" : $"A{to + 1:00}", true) : Art.Stencil(nm, false), new(q * side * hw, 0.845f, side * 0.0305f), yaw, 0.28f, 0.07f, 0.5f);
            }
            _doors.Add(n); _doorT.Add(0);
        }
    }

    void Lamp(int room, float x, float y, float z, float len, bool alongZ, float energy, float range, bool shadow = false) { if (_kestrel) Lamp(_rooms[room], room, x, y, z, len, alongZ, energy, range, shadow); else if (_k[room] != null) Lamp(_k[room]!, D.Graft[room].room, x, y, z, len, alongZ, energy, range, shadow); }
    void Lamp(Node3D home, int room, float x, float y, float z, float len, bool alongZ, float energy, float range, bool shadow = false)
    {
        var m = new StandardMaterial3D { EmissionEnabled = true, AlbedoColor = new(0.1f, 0.1f, 0.1f) }; var s = new Kit(); s.Box(new(x, y - 0.035f, z), alongZ ? new(0.2f, 0.02f, len) : new(len, 0.02f, 0.2f), m); _strips.Add((s.Build(home, false), room)); _stripMats.Add(m);
        var l = new OmniLight3D { Position = new(x, y - 0.25f, z), OmniRange = range, OmniAttenuation = 1.3f, ShadowEnabled = shadow, LightSize = 0.12f, LightVolumetricFogEnergy = 0.6f }; home.AddChild(l); _lights.Add((l, room, energy));
    }
    readonly List<ReflectionProbe> _probes = new(); readonly float[] _probeLit = { -1, -1, -1, -1, -1, -1, -1, -1 };
    void Probe(Vector3 c, Vector3 size, Vector3 eye, Node3D? home = null) { var p = new ReflectionProbe { Position = c, Size = size, OriginOffset = eye - c, Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = CabinTint, MaxDistance = 30 }; (home ?? _rooms[_probes.Count]).AddChild(p); _probes.Add(p); }
    const float T = 2.407f;
    void Dress()
    {
        Lamp(0, 0, 2.3f, -6.74f, 0.72f, false, 1.3f, 4, true); Lamp(1, 0, T, -4.7f, 1.3f, true, 1.62f, 5.5f, true); Lamp(1, 0, T, -2.4f, 1.3f, true, 1.49f, 5.5f, true); Lamp(2, 0, T, 0.075f, 0.9f, true, 1.1f, 4.5f, true); Lamp(2, 0, T, 2.23f, 0.8f, true, 1.0f, 4, true); Lamp(3, -1.4f, T, 1, 1.6f, true, 1.62f, 4.5f, true); Lamp(4, 1.65f, T, 0.1f, 1, true, 1.49f, 4, true); Lamp(5, 1.3f, T, 2.2f, 0.9f, true, 1.35f, 3.5f, true); Lamp(6, 0, T, 4.2f, 1.2f, true, 1.62f, 5.5f, true); Lamp(6, -0.8f, T, 6, 1.2f, true, 1.35f, 5, true); Lamp(7, 0, T, 8.5f, 1.4f, true, 1.49f, 5.5f, true); Lamp(7, 0, T, 10.9f, 1.4f, true, 1.22f, 5, true);
        // what the polished parts reflect, and the light that bounces about: one box each, drawn once and again when the lighting changes
        Probe(new(0, 1.0f, -7.9f), new(4.2f, 3.1f, 4.2f), new(0, 1.35f, -7.1f), K(0)); foreach (var (rm, lp, len, az, e, rg) in L.Lamps) Lamp(_rooms[rm], rm, lp.X, lp.Y, lp.Z, len, az, e, rg, true); for (int i = 1; i < _rooms.Length; i++) { var b = D.Rooms[i].Box; Probe(b.Center.V(), b.Size.V() + new Vector3(0.4f, 0.3f, 0.4f), b.Center.V() + new Vector3(0, 0.3f, 0)); }
        _siren = new OmniLight3D { LightColor = new("ff2a12"), OmniRange = 6, LightEnergy = 0, Position = new(0, 2, 1) }; AddChild(_siren);
    }

    void Fixtures()
    {
        float half = Mathf.Pi / 2; var eng = K(6); var life = K(3); var term = D.Fix("term0"); var cabin = _rooms[term.Room];
        // --- life support: a handwheel for each room's air
        for (int i = 0; i < _rooms.Length; i++) { float y = 1.25f + (i / 4) * 0.42f, z = 0.45f + (3 - i % 4) * 0.4f; var n = Models.Make("valve", life); n.Position = new(-2.275f, y, z); _valves[i] = n; Tag(life, D.Rooms[i].Name, new(-2.302f, y + 0.152f, z), half, 0.3f, Art.Rooms[i].col, "ffffff", Art.Rooms[i].icon); }
        // --- switchboard: handle, ammeter and lamp per breaker
        for (int i = 0; i < 6; i++)
        {
            float z = 3.65f + (5 - i) * 0.44f; Tag(eng, $"{i + 1}  {StructureDef.Circuits[i]}", new(-2.352f, 1.667f, z), half, 0.36f, Mats.CircuitCol[i], "ffffff"); Tag(eng, $"{Ship.Ratings[i]:0} kW", new(-2.352f, 2.038f, z), half, 0.2f); Tag(eng, "ON", new(-2.336f, 1.963f, z), half, 0.08f); Tag(eng, "OFF", new(-2.336f, 1.765f, z), half, 0.08f);
            _levers[i] = Models.Make("breaker", eng); _levers[i].Position = new(-2.335f, 1.86f, z); _leds[i] = Led(eng, new(-2.347f, 1.965f, z + 0.135f), 0.022f); var nd = new Node3D { Position = new(-2.339f, 1.862f, z - 0.135f) }; eng.AddChild(nd); _needles[i] = nd; new Kit().Box(new(0, 0.014f, 0), new(0.0015f, 0.044f, 0.0025f), "red").Cyl(new(-0.001f, 0, 0), new(0.002f, 0, 0), 0.005f, "rubber").Build(nd, false);
        }
        for (int i = 0; i < StructureDef.ShipDevices.Length; i++) { Tag(eng, StructureDef.ShipDevices[i].Name, PlugPos(i) + new Vector3(-0.005f, -0.1f, 0), half, 0.34f); _cableFor[i] = -1; }
        for (int i = 0; i < 6; i++) _cells[i] = Led(eng, new(1.652f, 0.1f + i / 3 * 0.49f + 0.3975f, 5.72f + i % 3 * 0.405f + 0.2f), 0.02f, 0.28f);
        _ring = Models.Make("gravring", eng); _ring.Position = new(1.075f, 0.52f, 6.6f);
        Models.Make(S.Model == "kestrel" ? "engconsole" : S.Model + "_engconsole", eng); _eng[0] = Live.Make(eng, new Transform3D(Basis.Identity, new(-1.365f, 1.34f, 3.383f)), 0.41f, 0.32f, 720, 562, p => EngScreens.Drive(p, S)); _eng[1] = Live.Make(eng, new Transform3D(Basis.Identity, new(-0.915f, 1.34f, 3.383f)), 0.41f, 0.32f, 720, 562, p => EngScreens.Power(p, S));   /* the engineer's console (art/engine.py), its screens drawn by EngScreens */
        // --- door pads, one set per room so they hide with it
        foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.DoorPanel)) { var home = f.Room >= 0 ? _rooms[f.Room] : this; var pd = Models.Make("doorpad", home); pd.Position = f.Box.Center.V(); pd.Rotation = new(0, Mathf.Atan2((float)f.Face.X, (float)f.Face.Z), 0); var l = Led(home, f.Box.Center.V() + f.Face.V() * 0.006f + new Vector3(0, 0.057f, 0), 0.022f); l.SetMeta("door", f.Idx); _doorLeds.Add(l); if (f.Idx == D.LockIn || f.Idx == D.LockOut) { int di = f.Idx, rm = f.Room; float yaw = Mathf.Atan2((float)f.Face.X, (float)f.Face.Z); _gauges.Add(Live.Make(home, new Transform3D(new Basis(Vector3.Up, yaw), f.Box.Center.V() + f.Face.V() * 0.012f + new Vector3(0, 0.24f, 0)), 0.25f, 0.147f, 340, 200, q => Gauge(q, di, rm))); } }
        _core = new OmniLight3D { Position = new(0.8f, 1.1f, 4.6f), LightColor = new("46c8d8"), OmniRange = 4, LightEnergy = 0.8f, ShadowEnabled = true }; eng.AddChild(_core);
        var gal = D.Fix("galley"); float gw = (float)(gal.Face.X < 0 ? gal.Box.Max.X : gal.Box.Min.X); var gh = _rooms[gal.Room];
        gh.AddChild(new OmniLight3D { Position = new(gw + (float)gal.Face.X * 0.25f, 1.36f, (float)gal.Box.Center.Z), LightColor = new("ffe2b8"), OmniRange = 1.5f, LightEnergy = 0.5f }); _lights.Add((gh.GetChild<OmniLight3D>(gh.GetChildCount() - 1), gal.Room, 0.5f)); _strips.Add((null!, gal.Room)); _stripMats.Add(new());
        _suit = Models.Part(K(4), "suit");
        (_, Term, _termMat) = TermDraw.Make(cabin, new((float)term.Box.Center.X + 0.002f * -(float)term.Face.X, 1.16f, (float)term.Box.Center.Z), term.Face.V(), 0.92f, 0.6f, 0, S.Computers[0].Term, false);
        var plc = D.Fix("plc1").Box; var pr = _rooms[D.Fix("plc1").Room]; float px = (float)plc.Max.X, pz = (float)plc.Min.Z; for (int i = 0; i < 4; i++) Led(pr, new(px - 0.012f, 1.49f, pz + 0.08f + i * 0.09f), 0.014f).MaterialOverride = Mats.Glow(i == 1 ? "f2a33a" : "58e08a", 2); Tag(pr, "Door interlock", new(px - 0.014f, 1.567f, pz + 0.25f), half, 0.3f, "0b1b2a", "7fe3ff"); Tag(eng, "Keep breakers honest", new(-2.336f, 0.23f, 4.37f), half, 0.5f, "e2a51d", "15171a", "warn");
        var mf = D.Fix("hold"); Art.Put(_rooms[mf.Room], Art.Bake("manifest", 480, 390, p => { p.R(0, 0, 480, 390, new("06140f")); var g = new Color("6fe0a8"); p.T(Type.Bold, "CARGO MANIFEST", 26, 66, 44, g); p.R(26, 86, 428, 3, g); for (int i = 0; i < 6; i++) { p.R(26, 116 + i * 34, 150 + i * 53 % 110, 12, new Color(g, 0.55f)); p.R(390, 116 + i * 34, 64, 12, new Color(g, 0.55f)); } p.T(Type.Text, "Touch to open the hold list", 26, 362, 28, g); }), new((float)mf.Box.Max.X - 0.062f, 1.325f, (float)mf.Box.Center.Z), half, 0.47f, 0.38f, 0.2f);
    }
    static StandardMaterial3D Std(string c) { var m = new StandardMaterial3D { AlbedoColor = new Color(c) * 0.6f, Roughness = 0.6f }; return m; }
    readonly List<Live> _gauges = new(); int _gaugeF;
    /// <summary>The pressure gauge over an airlock door's panel: the air on this side, the air beyond, and whether the door may be opened.</summary>
    void Gauge(Pen p, int door, int room)
    {
        var d = D.Doors[door]; int other = d.A == room ? d.B : d.A; double here = S.P(room), there = S.P(other); var ink = new Color("e9e1cf"); var dim = new Color(ink, 0.5f);
        p.R(0, 0, p.W, p.H, new("04080b")); p.T(Type.Bold, door == D.LockOut ? "OUTER DOOR" : "INNER DOOR", 16, 34, 24, dim, -1, 2);
        p.T(Type.Text, "THIS SIDE", 16, 80, 22, dim, -1, 1); p.T(Type.Bold, $"{here:0.00} atm", p.W - 16, 80, 30, ink, 1);
        p.T(Type.Text, "BEYOND", 16, 118, 22, dim, -1, 1); p.T(Type.Bold, $"{there:0.00} atm", p.W - 16, 118, 30, ink, 1);
        bool pump = S.AirlockPump != 0 && (room == D.Airlock || other == D.Airlock); bool risk = Math.Abs(here - there) > 0.15; bool blink = (int)(Time.GetTicksMsec() / 400) % 2 == 0;
        var (st, c) = pump ? (S.AirlockPump > 0 ? (S.Rooms[D.Airlock].Foul > 0.02 ? "PURGING" : "FILLING") : S.LockTo < 0.05 ? "EMPTYING" : "EQUALISING", new Color("ffae3d")) : risk ? ("DO NOT OPEN", new Color("ff4a2c")) : there > 0.05 && S.Good(other) < 0.45 ? ("EQUAL  UNFIT AIR", new Color("ffae3d")) : ("EQUAL", new Color("6fe39a"));
        p.R(10, 140, p.W - 20, 50, new Color(c, risk && !pump && blink ? 0.9f : 0.2f)); p.T(Type.Bold, st, p.W / 2, 177, 30, risk && !pump && blink ? new("0a0c0e") : c, 0, 2);
    }
    MeshInstance3D Led(Node3D home, Vector3 p, float s, float w = 0) { var m = new MeshInstance3D { Mesh = new BoxMesh { Size = new(w > 0 ? 0.004f : s, s, w > 0 ? w : s) }, Position = p, MaterialOverride = Mats.Glow("58e08a", 2.5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; home.AddChild(m); return m; }
    static void Tag(Node3D home, string t, Vector3 p, float yaw, float w, string bg = "15171a", string fg = "e9e1cf", string? icon = null, float h = 0) { var tex = Art.Plate(t, bg, fg, icon); Art.Put(home, tex, p + new Vector3(0.005f * Mathf.Sin(yaw), 0, 0.005f * Mathf.Cos(yaw)), yaw, w, h > 0 ? h : w * 72 / 384, 0.25f); }
    void Signs()
    {
        float pi = Mathf.Pi; void Room(int at, int i, double x, double y, double z, float yaw) { if (_kestrel) Art.Put(_rooms[at], Art.RoomSign(i, D.Rooms[i].Name), V(x, y, z), yaw, 0.5f, 0.5f * 224 / 768, 0.35f); }
        /* on another hull, only what hangs in a Kestrel module goes up, moved with it; the rest is the Kestrel's own */
        void Hang(int at, Texture2D t, Vector3 p, float yaw, float w, float h, float worn = 0.35f) { if (_kestrel) Art.Put(_rooms[at], t, p, yaw, w, h, worn); else if (at is >= 3 and <= 6 && _k[at] != null) Art.Put(_k[at]!, t, p, yaw, w, h, worn); }
        if (!_kestrel)
        {   // a plate over every door naming the room beyond it, on both sides; the hull's own posters; the terminal's maker
            for (int i = 0; i < D.Doors.Count; i++)
            {
                var d = D.Doors[i]; if (d.B < 0) continue; var b = d.Box; bool x = b.Size.X > b.Size.Z && i != D.LockOut; float y = (float)b.Max.Y + 0.2f;
                foreach (var (from, to, sgn) in new[] { (d.A, d.B, -1), (d.B, d.A, 1) })
                {
                    var rb = D.Rooms[from].Box; var n = x ? new D3(0, 0, Math.Sign(rb.Center.Z - b.Center.Z)) : new D3(Math.Sign(rb.Center.X - b.Center.X), 0, 0); var at = b.Center + n * (x ? b.Size.Z / 2 + 0.018 : b.Size.X / 2 + 0.018);
                    Art.Put(_rooms[from], Art.RoomSign(to, D.Rooms[to].Name, S.H.Name), new((float)at.X, y, (float)at.Z), Mathf.Atan2((float)n.X, (float)n.Z), 0.5f, 0.5f * 224 / 768, 0.35f);
                }
            }
            foreach (var (rm, tex, p, yaw, w, h) in L.Hangs) Art.Put(_rooms[rm], tex(), p, yaw, w, h, 0.4f);
            var tm = D.Fix("term0"); Art.Put(_rooms[tm.Room], Art.Logo("Lattice Systems"), new((float)tm.Box.Center.X - 0.032f, 0.832f, (float)tm.Box.Center.Z - 0.3f), -pi / 2, 0.17f, 0.04f);
        }
        // each plate names the room beyond the door it hangs over, on both sides
        Room(1, 0, 0, 2.25, -5.982, 0); Room(0, 1, 0, 2.2, -6.224, pi); Room(1, 2, 0, 2.25, -1.218, pi); Room(2, 1, 0, 2.24, -0.982, 0); Room(2, 3, -0.456, 2.285, 1.0, pi / 2); Room(2, 4, 0.456, 2.285, 0.1, -pi / 2); Room(2, 5, 0.456, 2.285, 2.2, -pi / 2); Room(2, 6, 0, 2.24, 2.982, pi); Room(3, 2, -1.146, 2.285, 1.0, -pi / 2); Room(4, 2, 1.146, 2.285, 0.1, pi / 2); Room(5, 2, 1.146, 2.285, 2.2, pi / 2); Room(6, 2, 0, 2.25, 3.218, 0); Room(6, 7, 0, 2.25, 6.982, pi); Room(7, 6, 0, 2.25, 7.218, 0);
        Hang(6, Art.Caution("HIGH VOLTAGE", "Pull the breaker before you pull the plug.", "bolt"), new(-1.99f, 1.55f, 3.226f), 0, 0.36f, 0.2f); Hang(4, Art.Caution("VACUUM", "Check the gauge. Then check it again.", "lock"), new(1.18f, 1.55f, 1.174f), pi, 0.36f, 0.2f); Hang(6, Art.Caution("HOT CORE", "No hands. No hair. No drinks.", "fire"), new(0.968f, 1.95f, 4.6f), -pi / 2, 0.32f, 0.18f);
        Hang(6, Art.Logo("Sunfall Power"), new(0.938f, 0.16f, 4.6f), -pi / 2, 0.62f, 0.148f); Hang(1, Art.Logo("Lattice Systems"), new(2.02f, 0.832f, -3.3f), -pi / 2, 0.17f, 0.04f); Hang(7, Art.Logo("Orecore Extraction"), new(0, 2.275f, 11.984f), pi, 0.86f, 0.205f, 0.8f); Hang(4, Art.Logo("Saint Clair Biomedical"), new(1.65f, 2.2f, -0.984f), 0, 0.5f, 0.119f);
        Hang(7, Art.Poster(2), new(2.342f, 1.35f, 11.1f), -pi / 2, 0.8f, 1.2f, 0.7f); Hang(7, Art.Poster(1), new(-2.342f, 1.35f, 10.6f), pi / 2, 0.8f, 1.2f, 0.6f); Hang(1, Art.Poster(7), new(2.374f, 1.5f, -1.78f), -pi / 2, 0.55f, 0.825f, 0.3f);
        // what the hull says about her
        Christen(); foreach (var s in new[] { 1f, -1f }) { Art.Put(this, Art.Bake("hullmark", 400, 400, p => Art.Mark(p, Art.Of("Tessaract Shipworks"), 20, 20, 360, new("c8391b"), new("c8391b"))), new(s * L.Mark.X, L.Mark.Y, L.Mark.Z), s * pi / 2, L.MarkW, L.MarkW, 0.6f); }
    }
    string _named = ""; readonly List<Node3D> _names = new();
    /// <summary>Paints the ship's name on both sides, again when she is given another.</summary>
    void Christen()
    {
        if (_named != "" && _named != S.Name) Art.Forget("shipname" + _named); var name = _named = S.Name; foreach (var n in _names) n.QueueFree(); _names.Clear();
        foreach (var s in new[] { 1f, -1f }) _names.Add(Art.Put(this, Art.Bake("shipname" + name, 1600, 420, p => { p.T(Type.Wide, name.ToUpper(), 20, 230, Pen.Fit(Type.Wide, name.ToUpper(), 1560, 230), new Color("23282a")); p.R(20, 268, 1560, 14, new("c8391b")); p.T(Type.Bold, "TSW-4471   TESSARACT SHIPWORKS   YARD 3", 22, 380, 84, new Color("23282a", 0.85f), -1, 4); }), new(s * L.NameX, L.NameY, s > 0 ? L.NameZs : L.NameZp), s * Mathf.Pi / 2, L.NameW, L.NameW * 0.2624f, name == "Kestrel" ? 0.7f : 0.12f));  // a name of one's own is fresh paint
    }
    static Vector3 PlugPos(int i) => new(-2.35f, 1.03f - (i / 7) * 0.235f, 3.5f + (6 - i % 7) * 0.4f);

    /// <summary>The cockpit seen from outside on a ship nobody here can enter: dark glass in its frame.</summary>
    public static void Canopy(Node3D n)
    {
        var k = new Kit(); var inside = new Vector3(0, 1.1f, -7.5f); var glass = Models.Mat("port"); var bar = Models.Mat("hull_d"); foreach (bool right in new[] { true, false })
        { Vector3 S(Vector3 v) => right ? v : Mir(v); for (int i = 0; i < 2; i++) { k.Poly(new[] { S(Low_[i]), S(Low_[i + 1]), S(High_[i + 1]), S(High_[i]) }, glass, inside, true); k.Cyl(S(Low_[i]), S(Low_[i + 1]), 0.05f, bar); k.Cyl(S(High_[i]), S(High_[i + 1]), 0.05f, bar); k.Cyl(S(Low_[i + 1]), S(High_[i + 1]), 0.045f, bar); } }
        k.Poly(new[] { Low_[2], Mir(Low_[2]), Mir(High_[2]), High_[2] }, glass, inside, true); k.Poly(new[] { High_[1], High_[2], Mir(High_[2]), Mir(High_[1]) }, glass, inside, true); k.Cyl(Low_[2], Mir(Low_[2]), 0.05f, bar); k.Cyl(High_[2], Mir(High_[2]), 0.05f, bar); k.Cyl(High_[1], Mir(High_[1]), 0.05f, bar); k.B(-1.4f, 1.4f, 2.32f, 2.5f, -7.75f, -6.2f, Models.Mat("hull_b")); k.B(-1.85f, 1.85f, 0.4f, 0.63f, -8.5f, -6.2f, Models.Mat("hull_d")); foreach (var s in new[] { -1f, 1f }) k.B(Math.Min(s * 1.36f, s * 1.85f), Math.Max(s * 1.36f, s * 1.85f), 0.62f, 2.5f, -6.5f, -6.1f, Models.Mat("hull_d")); k.Build(n);
    }
    void Exterior()
    {
        _hull = Models.Make(L.Hull, this); FindLights.Beacon(this, S); _gear = Models.Make(L.Gear, this); Ladder();
        foreach (var (at, c) in new[] { (L.Nav[0], "ff3018"), (L.Nav[1], "30ff60") }) AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.06f, 0.12f, 0.34f) }, Position = at, MaterialOverride = Mats.Glow(c, 6) });
        _flame = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new(0.35f, 0.7f, 1, 0.6f), CullMode = BaseMaterial3D.CullModeEnum.Disabled }; _exhaust = new Node3D { Position = new(0, 0, L.Burners[0].at.Z) }; AddChild(_exhaust); var f = new Kit(); foreach (var (b, r) in L.Burners) { var c = new Vector3(b.X, b.Y, 0); f.Cyl(c, c + new Vector3(0, 0, 3.4f * r / 0.78f), r, _flame, 18, 0.05f, false); f.Cyl(c, c + new Vector3(0, 0, 2 * r / 0.78f), r * 0.58f, _flame, 14, 0.03f, false); } f.Build(_exhaust, false); _engineLights = new OmniLight3D[L.Burners.Length]; for (int i = 0; i < L.Burners.Length; i++) { _engineLights[i] = new OmniLight3D { Position = L.Burners[i].at + new Vector3(0, 0, 0.9f), LightColor = new("7fc0ff"), OmniRange = 9, LightEnergy = 0 }; AddChild(_engineLights[i]); }
    }

    static Texture2D Readout(string head, string col, string state, string note) => Art.Bake("readout" + head, 720, head == "MEDICAL BAY" ? 480 : 220, p => { var c = new Color(col); p.R(0, 0, p.W, p.H, new("050a0c")); p.T(Type.Bold, head, 24, 66, Pen.Fit(Type.Bold, head, 480, 54), c); p.T(Type.Bold, state, 696, 64, 40, c, 1); p.R(24, 86, 672, 4, c); p.T(Type.Text, note, 24, 140, 36, new Color(c, 0.8f)); for (int i = 0; i < 24; i++) p.R(24 + i * 28, p.H - 18 - (8 + i * 37 % 41) * (p.H > 300 ? 4 : 1), 18, (8 + i * 37 % 41) * (p.H > 300 ? 4 : 1), new Color(c, 0.35f)); });
    void Module(int i)
    {
        _mods[i]?.QueueFree(); _modLive[i] = null; var m = S.Slots[i].Module; var fx = D.Fix("slot" + i); int room = fx.Room; var n = Models.Make((m == "" ? "empty" : m) + i, _rooms[room]); _mods[i] = n; var f = fx.Box; float deep = (float)f.Size.X; bool port = fx.Face.X > 0; n.Position = new((float)(port ? f.Min.X : f.Max.X), 0, (float)f.Center.Z); if (port) n.Rotation = new(0, Mathf.Pi, 0); _modName[i] = m;
        float w = (float)f.Size.Z; if (m == "medbay") Art.Put(n, Readout("MEDICAL BAY", "3fd0a0", "ready", "lie down to be treated"), new(-0.104f, 1.3f, -0.04f), -Mathf.Pi / 2, 0.48f, 0.32f, 0.1f);
        else if (m != "") { float a = 0.05f, b = w / 2 - 0.12f; int slot = i; _modLive[i] = Live.Make(n, new Transform3D(new Basis(Vector3.Up, -Mathf.Pi / 2), new(-(deep - 0.04f - 0.06f + 0.034f) + 0.002f, 1.52f, (a + b) / 2)), b - a, 0.14f, 720, Math.Clamp((int)(720 * 0.14f / (b - a)), 160, 320), p => EngScreens.Machine(p, S, slot)); _modSig[i] = ""; }   /* its own screen: job, progress, jams and wear (EngScreens) */
        if (m != "") n.AddChild(new OmniLight3D { Position = new(-deep * 0.55f, 1.15f, 0), LightColor = new(m switch { "refinery" => "ff7a1e", "medfab" => "3fd0a0", "medbay" => "bfe8ff", _ => "6fc7ff" }), OmniRange = 2.4f, LightEnergy = 0.5f });
    }

    readonly List<Node3D> _crates = new(); List<Crate>? _loaded;
    /// <summary>The hold's crates: a client's carry their logo and where they are going, the player's own show what is inside.</summary>
    void Cargo(World w)
    {
        if (ReferenceEquals(_loaded, S.Crates)) return; _loaded = S.Crates; foreach (var n in _crates) n.QueueFree(); _crates.Clear(); if (S.Crates.Count == 0) return; var all = new Node3D(); _rooms[D.HoldRoom].AddChild(all); _crates.Add(all);
        foreach (var c in S.Crates)
        {
            var m = c.Box.Center.V(); bool own = c.To == ""; Models.Make(own ? "crate_own" : "crate_client", all).Position = m;
            var brand = own ? null : Art.Of(c.Client); string to = own ? "" : w.Site(c.To)!.Name, name = c.Good == "" ? "Ship's stores" : Items.Get(c.Good).Name;
            var t = Art.Bake($"crate{c.Good}{c.Client}{to}", 384, 288, p => { p.R(0, 0, 384, 288, new(own ? "c9bf9f" : "e9e4d4")); var ink = new Color("15171a"); if (brand != null) { p.Tex(Art.Logo(c.Client), 0, 0, 384, 91); p.T(Type.Text, "TO", 18, 138, 26, ink); p.T(Type.Bold, to, 18, 186, Pen.Fit(Type.Bold, to, 348, 52), ink); p.T(Type.Text, name, 18, 226, Pen.Fit(Type.Text, name, 240, 30), ink); for (int i = 0, x = 18; x < 260; i++) { int bw = 2 + (i * 7 + name.Length) % 5; p.R(x, 242, bw, 30, ink); x += bw + 3; } p.R(290, 214, 76, 58, new("c8391b")); p.T(Type.Bold, "SEALED", 328, 250, 24, new("fff4e6"), 0); } else { p.Box(8, 8, 368, 272, ink, 4); p.T(Type.Bold, name, 192, 168, Pen.Fit(Type.Bold, name, 330, 64), ink, 0); } });
            Art.Put(all, t, new(m.X, m.Y - 0.055f, m.Z - 0.315f), Mathf.Pi, 0.4f, 0.3f, 0.35f);
        }
    }
    /// <summary>Moves a part only when it has somewhere to go: touching it redraws the shadows of every lamp in reach.</summary>
    static void Turn(Node3D n, Vector3 r) { if ((n.Basis.Inverse() * Basis.FromEuler(r)).GetEuler().LengthSquared() > 1e-7f) n.Rotation = r; }
    public void Sync(World w, float dt, string carried)
    { if (S.Name != _named) Christen();
        Cargo(w); Look(); Hardpoints(w);
        _t += dt; bool lit = S.D("lights").Powered; float lvl = lit ? S.LightLevel / 100f : 0; bool alarm = (S.AlarmBits & 3) != 0 || S.Buzzer; float emer = lit ? 0 : 0.55f; bool cockpit = S.Dock == DockState.Free;
        float brown = S.Battery < 100 && lit ? 0.75f + 0.25f * Mathf.Sin(_t * 31) * Mathf.Sin(_t * 17) : 1;
        for (int i = 0; i < _lights.Count; i++) { var (l, room, e) = _lights[i]; l.LightColor = lit ? CabinTint : new("ff3b1e"); l.LightEnergy = e * (lit ? lvl * brown * (room == 0 && cockpit ? 0.3f : 1) : emer); l.Visible = l.LightEnergy > 0.01f; _stripMats[i].Emission = l.LightColor; _stripMats[i].EmissionEnergyMultiplier = lit ? 5 * lvl * brown : 0.6f; }
        float glowing = lit ? lvl : 0.12f; for (int i = 0; i < _probes.Count; i++) if (_seen[i] && Mathf.Abs(glowing - _probeLit[i]) > 0.04f) { _probeLit[i] = glowing; var p = _probes[i]; p.AmbientColor = lit ? CabinTint : new("ff3b1e"); p.AmbientColorEnergy = glowing * (i == 0 && cockpit ? 0.05f : 0.16f); p.OriginOffset += new Vector3(0, p.OriginOffset.Y > 0.3f ? -0.001f : 0.001f, 0); }
        _siren.LightEnergy = alarm ? Mathf.Max(0, Mathf.Sin(_t * 4.5f)) * 1.4f : 0; _core.LightEnergy = S.Fuel > 0 ? 0.65f + 0.1f * Mathf.Sin(_t * 2.1f) : 0;
        for (int i = 0; i < _doors.Count; i++) { float was = _doorT[i]; _doorT[i] = Mathf.MoveToward(was, S.DoorOpen[i] ? 1 : 0, dt * 3.2f); if (_doorT[i] == was) continue; var b = D.Doors[i].Box; bool x = b.Size.X > b.Size.Z && i != D.LockOut; float tr = (float)(x ? b.Size.X : b.Size.Z) / 2 * Mathf.SmoothStep(0, 1, _doorT[i]) * 0.97f; var lf = (Node3D)_doors[i].GetChild(0); Models.Part(lf, "L").Position = new(-tr, 0, 0); Models.Part(lf, "R").Position = new(tr, 0, 0); }
        if (++_gaugeF % 10 == 0) foreach (var g in _gauges) { g.Power(S.D("doors").Powered ? 1 : 0); g.Refresh(); }
        if (_gaugeF % 10 == 5) { float bus = S.BusUp ? 1 : 0; for (int i = 0; i < 2; i++) { _eng[i].Power(bus); var g = EngScreens.Sig(S, i); if (g != _engSig[i]) { _engSig[i] = g; _eng[i].Refresh(); } if (_modLive[i] is { } ml) { ml.Power(S.D("slot" + i).Powered || S.Slots[i].Jam ? 1 : 0.25f); var mg = EngScreens.MachineSig(S, i); if (mg != _modSig[i]) { _modSig[i] = mg; ml.Refresh(); } } } }
        foreach (var l in _doorLeds) { int i = (int)l.GetMeta("door"); var d = D.Doors[i]; bool risk = Math.Abs(S.P(d.A) - S.P(d.B)) > 0.15; l.MaterialOverride = Mats.Glow(!S.D("doors").Powered ? "331008" : risk ? "ff3b1e" : S.DoorOpen[i] ? "58e08a" : "f2a33a", 2.5f); }
        for (int i = 0; i < 6; i++) { var b = S.Breakers[i]; Turn(_levers[i], new(0, 0, Mathf.LerpAngle(_levers[i].Rotation.Z, b.Closed ? 0.5f : -0.5f, Mathf.Min(1, dt * 18)))); float amps = (float)Math.Clamp(b.Closed ? b.Load / b.Rating : 0, 0, 1.15) * 1.8f - 1.047f; _needles[i].Rotation = new(Mathf.Lerp(_needles[i].Rotation.X, -amps, Mathf.Min(1, dt * 5)), 0, 0); _leds[i].MaterialOverride = Mats.Glow(b.Bypass ? "d58cff" : !b.Closed ? "ff3b1e" : b.Load > b.Rating ? "f2a33a" : "58e08a", 2.5f); }
        for (int i = 0; i < 6; i++) { double c = S.Battery / S.BatteryMax * 6 - i; _cells[i].MaterialOverride = Mats.Glow(c > 0.5 ? "58e08a" : c > 0.1 ? "f2a33a" : "2a0d08", 1.8f); } if (_suit != null) _suit.Visible = !S.LockerEmpty;
        for (int i = 0; i < _valves.Length; i++) Turn(_valves[i], new(Mathf.Wrap((float)S.Rooms[i].Valve * -7, -Mathf.Pi, Mathf.Pi), 0, 0));
        for (int i = 0; i < _cables.Length; i++) { int want = carried == "plug" + i ? -2 : S.Devs[i].Circuit; if (_cableFor[i] == want) continue; _cableFor[i] = want; _cables[i]?.QueueFree(); _cables[i] = null; if (want == -2) continue; var k = new Kit(); var a = PlugPos(i) + new Vector3(0.02f, 0.03f, 0); var e = new Vector3(-2.32f, 1.52f, 3.65f + (5 - want) * 0.44f); k.Cyl(a - new Vector3(0.02f, 0, 0), a + new Vector3(0.05f, 0, 0), 0.025f, "rubber"); k.Cable(a + new Vector3(0.05f, 0, 0), e + new Vector3(0.03f + i * 0.002f, -0.02f, (i % 5 - 2) * 0.014f), new(0.05f + (i % 3) * 0.025f, 0, 0), 0.06f + (i % 4) * 0.025f, 0.011f, Std(Mats.CircuitCol[want])); _cables[i] = k.Build(K(6)); }
        _ring.Rotate(Vector3.Up, S.GravityOn && S.D("grav").Powered ? dt * 5 : 0); for (int i = 0; i < 2; i++) if (_modName[i] != S.Slots[i].Module) Module(i);
        Term.T = S.Computers[0].Term; Term.Poll(); Mfd.Poll(); float on = S.D("computer").Powered ? 1 : 0; _termMat.SetShaderParameter(Sn.Of("power"), on); _mfdMat.SetShaderParameter(Sn.Of("power"), on); SyncCockpit(w, dt);
        float th = S.Super == Sc.On ? 1.6f : Mathf.Clamp((float)(-S.Felt.Z / S.H.Fwd), 0, 1); Burn = S.Super == Sc.On ? 0 : Mathf.Clamp((float)(S.Felt.Length / S.H.Fwd), 0, 1); _exhaust.Scale = new(1, 1, Mathf.Max(0.02f, th * (1 + 0.06f * Mathf.Sin(_t * 60)))); _exhaust.Visible = th > 0.02f; _flame.AlbedoColor = S.Super == Sc.On ? new(0.5f, 0.4f, 1, 0.6f) : new(0.35f, 0.7f, 1, 0.5f); foreach (var l in _engineLights) { l.LightEnergy = th * 3; l.Visible = th > 0.02f; } Legs();
        foreach (var f in S.Faults) if (!_faults.ContainsKey(f.Id)) _faults[f.Id] = MakeFault(f); foreach (var id in _faults.Keys.ToList()) if (!S.Faults.Any(f => f.Id == id)) { _faults[id].QueueFree(); _faults.Remove(id); }
        foreach (var f in S.Faults) if (f.Kind == "breach" && _faults[f.Id].GetNodeOrNull<CpuParticles3D>("jet") is { } j) j.Emitting = S.P(f.Room) - S.Around > 0.05;
        for (int i = 0; i < _rooms.Length; i++) { var fire = S.Rooms[i].Fire; if (fire > 0 && !_fires.ContainsKey(i)) _fires[i] = MakeFire(i); if (_fires.TryGetValue(i, out var n)) { if (fire <= 0) { n.QueueFree(); _fires.Remove(i); } else { n.Scale = Vector3.One * (0.4f + (float)fire); n.GetNode<OmniLight3D>("l").LightEnergy = (float)fire * 4 * (0.8f + 0.2f * Mathf.Sin(_t * 23) * Mathf.Sin(_t * 13.7f)); } } }
    }
    /// <summary>The gear folds up into the hull as it retracts, and the legs give a little under her on the ground, so the feet stay where they touched.</summary>
    void Legs()
    {
        float g = S.Dock != DockState.Free || S.Cleared ? 1 : (float)S.GearT, sag = (float)World.Sag(S); if (g == _gearAt && sag == _sagAt) return; _gearAt = g; _sagAt = sag;
        _gear.Visible = g > 0.02f; _gear.Scale = new(1, Mathf.Max(0.05f, g), 1); _gear.Position = new(0, sag, 0); _ladder.Visible = S.Landed; _ladder.Position = new(0, sag, 0);
    }
    float _gearAt = -1, _sagAt = -1; Node3D _ladder = null!;
    /// <summary>A boarding ladder that hangs from the outer airlock door's sill when she stands on the ground.</summary>
    void Ladder()
    {
        _ladder = new Node3D { Visible = false }; AddChild(_ladder); var (top, n) = World.LadderAt(S); var t = top.V(); var o = n.V(); var side = new Vector3(o.Z, 0, -o.X); float foot = (float)S.H.Feet[0].Y; var k = new Kit(); var m = Models.Mat("hull_d");
        Vector3 At(float y) => t + o * (0.08f + 0.22f * (t.Y - y) / (t.Y - foot)) + new Vector3(0, y - t.Y, 0);
        foreach (float sd in new[] { -0.24f, 0.24f }) k.Cyl(At(t.Y + 0.02f) + side * sd, At(foot) + side * sd, 0.025f, m, 8);
        for (float y = t.Y - 0.25f; y > foot + 0.1f; y -= 0.3f) k.Cyl(At(y) - side * 0.24f, At(y) + side * 0.24f, 0.018f, m, 6);
        k.Build(_ladder);
    }
    static StandardMaterial3D Puff(Color c, bool add) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, AlbedoColor = c, AlbedoTexture = Soft(), VertexColorUseAsAlbedo = true };
    static GradientTexture2D? _soft; public static GradientTexture2D Soft() => _soft ??= new() { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 64, Height = 64, Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } };
    static Gradient Fade(Color a, Color b) => new() { Colors = new[] { a, b }, Offsets = new[] { 0f, 1f } };
    Node3D MakeFault(Fault f)
    {
        var n = new Node3D(); AddChild(n); var room = D.Rooms[f.Room].Box; var inward = (room.Center - f.Pos).V(); inward = Mathf.Abs(inward.X) / (float)room.Size.X > Mathf.Abs(inward.Z) / (float)room.Size.Z ? new(Mathf.Sign(inward.X), 0, 0) : new(0, 0, Mathf.Sign(inward.Z)); n.Position = f.Pos.V() + (f.Kind == "breach" ? inward * 0.035f : Vector3.Zero);
        if (f.Kind == "breach")
        {
            var k = new Kit(); var r = new Random(f.Id); for (int i = 0; i < 9; i++) { float a = i * 0.7f, l = 0.05f + (float)f.Sev * 0.08f + (float)r.NextDouble() * 0.05f; var side = inward.Cross(Vector3.Up); var dir = side * Mathf.Cos(a) + Vector3.Up * Mathf.Sin(a); k.Cyl(dir * 0.02f + inward * 0.01f, dir * (l + 0.05f) + inward * 0.02f, 0.016f, Mats.Get("dark"), 5, 0.002f); } k.Build(n);
            n.AddChild(new CpuParticles3D { Name = "jet", Amount = 40, Lifetime = 0.45f, Direction = -inward, Position = inward * 0.45f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Sphere, EmissionSphereRadius = 0.28f, Spread = 4, Gravity = Vector3.Zero, InitialVelocityMin = 0.8f, InitialVelocityMax = 1.2f, ScaleAmountMin = 0.3f, ScaleAmountMax = 0.8f, Mesh = new QuadMesh { Size = new(0.07f, 0.07f), Material = Puff(new(0.7f, 0.8f, 0.9f, 0.22f), false) }, ColorRamp = Fade(new(1, 1, 1, 0.2f), new(1, 1, 1, 0.9f)) });
            n.AddChild(new OmniLight3D { LightColor = new("8fc0ff"), LightEnergy = 0.25f, OmniRange = 1.2f, Position = inward * 0.2f });
        }
        else if (f.Kind == "duct") n.AddChild(new CpuParticles3D { Amount = 24, Lifetime = 0.8f, Direction = Vector3.Down, Spread = 20, Gravity = Vector3.Zero, InitialVelocityMin = 1, InitialVelocityMax = 1.6f, Mesh = new QuadMesh { Size = new(0.2f, 0.2f), Material = Puff(new(0.8f, 0.85f, 0.9f, 0.12f), false) }, ColorRamp = Fade(Colors.White, new(1, 1, 1, 0)) });
        else { n.AddChild(new CpuParticles3D { Amount = 16, Lifetime = 0.5f, Explosiveness = 0.75f, Randomness = 1, Direction = inward, Spread = 60, Gravity = new(0, -5, 0), InitialVelocityMin = 1, InitialVelocityMax = 3, Position = inward * 0.1f, Mesh = new QuadMesh { Size = new(0.025f, 0.025f), Material = Puff(new(1, 0.75f, 0.35f, 1), true) } }); n.AddChild(new OmniLight3D { LightColor = new("ffb060"), LightEnergy = 0.5f, OmniRange = 1.4f, Position = inward * 0.3f }); }
        return n;
    }
    Node3D MakeFire(int room)
    {
        var b = World.FireBox(S, room); var n = new Node3D { Position = new((float)b.Center.X, 0.1f, (float)b.Center.Z) }; AddChild(n);
        n.AddChild(new CpuParticles3D { Amount = 60, Lifetime = 0.9f, EmissionShape = CpuParticles3D.EmissionShapeEnum.Box, EmissionBoxExtents = new((float)b.Size.X * 0.35f, 0.05f, (float)b.Size.Z * 0.35f), Direction = Vector3.Up, Spread = 12, Gravity = new(0, 0.8f, 0), InitialVelocityMin = 0.6f, InitialVelocityMax = 1.4f, ScaleAmountMin = 0.5f, ScaleAmountMax = 1.3f, Mesh = new QuadMesh { Size = new(0.35f, 0.45f), Material = Puff(new(1, 0.38f, 0.08f, 0.5f), true) }, ColorRamp = Fade(new(1, 0.9f, 0.6f, 1), new(0.6f, 0.05f, 0, 0)) });
        n.AddChild(new CpuParticles3D { Amount = 24, Lifetime = 2, Direction = Vector3.Up, Spread = 25, Gravity = new(0, 0.2f, 0), InitialVelocityMin = 0.7f, InitialVelocityMax = 1, Position = new(0, 0.7f, 0), Mesh = new QuadMesh { Size = new(0.8f, 0.8f), Material = Puff(new(0.03f, 0.03f, 0.03f, 0.35f), false) }, ColorRamp = Fade(Colors.White, new(1, 1, 1, 0)) }); n.AddChild(new OmniLight3D { Name = "l", LightColor = new("ff7a2a"), OmniRange = 5, Position = new(0, 0.7f, 0) }); return n;
    }
}
