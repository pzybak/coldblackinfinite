using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>Draws one ship from its definition and live state. Reads the simulation, never writes it.</summary>
public partial class ShipView : Node3D
{
    public Ship S = null!; readonly StructureDef D = StructureDef.Kestrel; readonly List<(OmniLight3D l, int room, float e)> _lights = new(); readonly List<(MeshInstance3D m, int room)> _strips = new(); readonly List<StandardMaterial3D> _stripMats = new();
    readonly List<Node3D> _doors = new(); readonly List<float> _doorT = new(); readonly Node3D[] _levers = new Node3D[6]; readonly MeshInstance3D[] _leds = new MeshInstance3D[6]; readonly Node3D[] _valves = new Node3D[8]; readonly MeshInstance3D?[] _cables = new MeshInstance3D?[14]; readonly int[] _cableFor = new int[14];
    readonly List<MeshInstance3D> _doorLeds = new(); readonly Dictionary<int, Node3D> _faults = new(); readonly Dictionary<int, Node3D> _fires = new(); OmniLight3D _core = null!, _siren = null!; Node3D _ring = null!; public TermDraw Term = null!, Mfd = null!; ShaderMaterial _termMat = null!, _mfdMat = null!; Node3D _exhaust = null!; StandardMaterial3D _flame = null!; readonly Node3D[] _mods = new Node3D[2]; readonly string[] _modName = { "?", "?" }; OmniLight3D[] _engineLights = new OmniLight3D[2]; float _t; Node3D _gear = null!;
    public static Color CabinTint = new("ffe3c2"); string _carried = "";

    public static Dictionary<int, string> FaultPrompt = new();
    static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

    public override void _Ready() { Shell(); Dress(); Fixtures(); Cockpit(); Signs(); Exterior(); }

    /// <summary>Rooms whose whole inside comes from a model in client/models.</summary>
    static bool Modelled(int room) => room is 0 or 2;
    void Shell()
    {
        var k = new Kit(); foreach (var s in D.Solids) if (s.Mat is not ("prop" or "canopy") && !(s.Mat == "floor" && Modelled(D.RoomAt(s.Box.Center + new D3(0, 0.2, 0))))) k.Box(s.Box, s.Mat); k.Build(this);
        var g = new Kit(); foreach (var s in D.Glass) g.Box(s.Box, "glass"); g.Build(this, false);
        for (int i = 0; i < D.Doors.Count; i++)
        {
            var b = D.Doors[i].Box; bool x = b.Size.X > b.Size.Z && i != 4; var sz = b.Size.V(); var n = new Node3D { Position = b.Center.V(), Rotation = new(0, x ? 0 : Mathf.Pi / 2, 0) }; AddChild(n); var leaf = Models.Make((x ? sz.X : sz.Z) > 1.1f ? "door120" : "door100"); n.AddChild(leaf);
            foreach (var (side, yaw) in new[] { (1, 0f), (-1, Mathf.Pi) })
            {   // stencils: where the door leads, seen from each side
                var ctr = b.Center + (x ? new D3(0, 0, -side * 0.4) : new D3(-side * 0.4, 0, 0)); int to = D.RoomAt(new(ctr.X, 1, ctr.Z)); string nm = to < 0 ? "Vacuum" : D.Rooms[to].Name;
                float hw = (x ? sz.X : sz.Z) / 4; foreach (var q in new[] { -1, 1 }) Art.Put(Models.Part(leaf, q * side < 0 ? "L" : "R"), q < 0 ? Art.Stencil(to < 0 ? "EVA" : $"A{to + 1:00}", true) : Art.Stencil(nm, false), new(q * side * hw, 0.845f, side * 0.0305f), yaw, 0.28f, 0.07f, 0.5f);
            }
            _doors.Add(n); _doorT.Add(0);
            // frame with a worn hazard lip
            var f = new Kit(); var o = b.Grow(0); float fw = 0.07f; if (x) { foreach (var zz in new[] { b.Min.Z - 0.015, b.Max.Z + 0.015 }) { if (Modelled(D.RoomAt(new(b.Center.X, 1, zz < b.Center.Z ? zz - 0.2 : zz + 0.2)))) continue; f.B((float)b.Min.X - fw, (float)b.Min.X, 0, sz.Y + fw, (float)zz - 0.02f, (float)zz + 0.02f, "trim"); f.B((float)b.Max.X, (float)b.Max.X + fw, 0, sz.Y + fw, (float)zz - 0.02f, (float)zz + 0.02f, "trim"); f.B((float)b.Min.X, (float)b.Max.X, sz.Y, sz.Y + fw, (float)zz - 0.02f, (float)zz + 0.02f, "hazard"); } }
            else foreach (var xx in new[] { b.Min.X - 0.015, b.Max.X + 0.015 }) { if (Modelled(D.RoomAt(new(xx < b.Center.X ? xx - 0.2 : xx + 0.2, 1, b.Center.Z)))) continue; f.B((float)xx - 0.02f, (float)xx + 0.02f, 0, sz.Y + fw, (float)b.Min.Z - fw, (float)b.Min.Z, "trim"); f.B((float)xx - 0.02f, (float)xx + 0.02f, 0, sz.Y + fw, (float)b.Max.Z, (float)b.Max.Z + fw, "trim"); f.B((float)xx - 0.02f, (float)xx + 0.02f, sz.Y, sz.Y + fw, (float)b.Min.Z, (float)b.Max.Z, "hazard"); }
            f.Build(this);
        }
    }

    void Lamp(int room, float x, float y, float z, float len, bool alongZ, float energy, float range, bool shadow = false)
    {
        bool own = Modelled(room); if (!own) { var k = new Kit(); k.Box(new(x, y, z), alongZ ? new(0.2f, 0.06f, len + 0.1f) : new(len + 0.1f, 0.06f, 0.2f), "trim"); k.Build(this, false); } var m = new StandardMaterial3D { EmissionEnabled = true, AlbedoColor = new(0.1f, 0.1f, 0.1f) }; var s = new Kit(); s.Box(new(x, y - 0.035f, z), alongZ ? new(own ? 0.2f : 0.1f, 0.02f, len) : new(len, 0.02f, 0.1f), m); _strips.Add((s.Build(this, false), room)); _stripMats.Add(m);
        var l = new OmniLight3D { Position = new(x, y - 0.25f, z), OmniRange = range, OmniAttenuation = 1.3f, ShadowEnabled = shadow, LightSize = 0.12f, LightVolumetricFogEnergy = 0.6f }; AddChild(l); _lights.Add((l, room, energy));
    }
    readonly List<ReflectionProbe> _probes = new(); float _probeLit = -1;
    void Probe(Vector3 c, Vector3 size, Vector3 eye) { var p = new ReflectionProbe { Position = c, Size = size, OriginOffset = eye - c, Interior = true, BoxProjection = true, UpdateMode = ReflectionProbe.UpdateModeEnum.Once, AmbientMode = ReflectionProbe.AmbientModeEnum.Color, AmbientColor = CabinTint, MaxDistance = 30 }; AddChild(p); _probes.Add(p); }
    void Dress()
    {
        var k = new Kit(); var pipe = Mats.Get("pipe"); var cu = Mats.Get("copper"); var st = Mats.Get("steel");
        foreach (var (r, i) in D.Rooms.Select((r, i) => (r, i)).Where(x => !Modelled(x.i)))
        {   // ribs, skirting and pipe runs give every room its edges
            var a = r.Box.Min.V(); var b = r.Box.Max.V(); foreach (var x in new[] { a.X, b.X }) foreach (var z in new[] { a.Z, b.Z }) { float sx = x == a.X ? 1 : -1, sz = z == a.Z ? 1 : -1; k.Box(new(x + sx * 0.045f, (a.Y + b.Y) / 2, z + sz * 0.045f), new(0.09f, b.Y - a.Y, 0.09f), "trim"); }
            foreach (var x in new[] { a.X, b.X }) { float s = x == a.X ? 1 : -1; k.Box(new(x + s * 0.05f, b.Y - 0.06f, (a.Z + b.Z) / 2), new(0.1f, 0.12f, b.Z - a.Z), "trim"); if (b.X - a.X > 2) for (float z = a.Z + 1.6f; z < b.Z - 0.8f; z += 1.6f) if (i != 6 || x > 0) k.Box(new(x + s * 0.03f, b.Y * 0.5f, z), new(0.06f, b.Y, 0.12f), "trim"); }
            if (b.X - a.X > 2 || i == 2) { float px = a.X + 0.17f; k.Cyl(new(px, b.Y - 0.09f, a.Z), new(px, b.Y - 0.09f, b.Z), 0.045f, pipe); k.Cyl(new(px + 0.11f, b.Y - 0.07f, a.Z), new(px + 0.11f, b.Y - 0.07f, b.Z), 0.028f, cu); px = b.X - 0.15f; k.Cyl(new(px, b.Y - 0.1f, a.Z), new(px, b.Y - 0.1f, b.Z), 0.06f, pipe); for (float z = a.Z + 0.5f; z < b.Z; z += 1.1f) k.Box(new(px, b.Y - 0.1f, z), new(0.15f, 0.15f, 0.04f), "trim"); }
        }
        k.Build(this);
        Lamp(0, 0, 2.3f, -6.74f, 0.72f, false, 1.3f, 4, true); Lamp(1, 0, 2.36f, -4.7f, 1.3f, true, 1.1f, 5.5f, true); Lamp(1, 0, 2.36f, -2.4f, 1.3f, true, 1.0f, 5.5f); Lamp(2, 0, 2.407f, 0.075f, 0.9f, true, 1.1f, 4.5f, true); Lamp(2, 0, 2.407f, 2.23f, 0.8f, true, 1.0f, 4, true); Lamp(3, -1.4f, 2.36f, 1, 1.6f, true, 0.9f, 4); Lamp(4, 1.65f, 2.36f, 0.1f, 1, true, 0.9f, 4, true); Lamp(5, 1.3f, 2.36f, 2.2f, 0.9f, true, 0.8f, 3.5f); Lamp(6, 0, 2.36f, 4.2f, 1.2f, true, 1.0f, 5, true); Lamp(6, -0.8f, 2.36f, 6, 1.2f, true, 0.8f, 5); Lamp(7, 0, 2.36f, 8.5f, 1.4f, true, 0.9f, 5.5f, true); Lamp(7, 0, 2.36f, 10.9f, 1.4f, true, 0.7f, 5);
        // what the polished parts reflect, and the light that bounces about: one box each, drawn once and again when the lighting changes
        Probe(new(0, 1.2f, 1), new(1.9f, 2.7f, 4.4f), new(0, 1.5f, 1)); Probe(new(0, 1.0f, -7.9f), new(4.2f, 3.1f, 4.2f), new(0, 1.35f, -7.1f)); Models.Make("corridor", this);
        _siren = new OmniLight3D { LightColor = new("ff2a12"), OmniRange = 6, LightEnergy = 0, Position = new(0, 2, 1) }; AddChild(_siren);
    }

    void Fixtures()
    {
        var k = new Kit(); var rub = Mats.Get("rubber"); var st = Mats.Get("steel");
        // --- cabin
        k.B(-2.4f, -1.5f, 0, 0.42f, -5.9f, -3.9f, "case"); k.B(-2.36f, -1.54f, 0.42f, 0.56f, -5.86f, -3.94f, "cushion"); k.B(-2.34f, -1.56f, 0.56f, 0.61f, -5.2f, -3.96f, "cloth"); k.B(-2.3f, -1.7f, 0.56f, 0.67f, -5.82f, -5.45f, "white"); k.B(-2.4f, -1.5f, 1.55f, 2.05f, -5.9f, -4.4f, "case");
        k.B(1.75f, 2.4f, 0, 0.92f, -5.9f, -4.5f, "case"); k.B(1.72f, 2.4f, 0.92f, 0.96f, -5.92f, -4.48f, "steel"); k.B(2.05f, 2.4f, 1.4f, 2.05f, -5.9f, -4.5f, "case"); k.Cyl(new(2.2f, 0.96f, -5.5f), new(2.2f, 1.22f, -5.5f), 0.09f, st); k.Cyl(new(2.25f, 0.96f, -5.0f), new(2.25f, 1.2f, -5.0f), 0.02f, st); k.Cyl(new(2.25f, 1.2f, -5.0f), new(2.08f, 1.16f, -5.0f), 0.02f, st); k.Cyl(new(1.95f, 0.96f, -4.75f), new(1.95f, 1.05f, -4.75f), 0.04f, "red"); k.Box(new(1.745f, 0.6f, -5.2f), new(0.02f, 0.03f, 1.1f), "steel");
        k.B(1.85f, 2.4f, 0, 0.78f, -3.6f, -2.4f, "case"); k.B(1.62f, 2.4f, 0.74f, 0.79f, -3.62f, -2.38f, "steel"); k.B(1.66f, 1.86f, 0.79f, 0.815f, -3.28f, -2.72f, "dark"); k.B(2.06f, 2.4f, 0.8f, 1.5f, -3.52f, -2.48f, "dark"); for (int r = 0; r < 4; r++) for (int c = 0; c < 14; c++) k.Box(new(1.69f + r * 0.045f, 0.822f, -3.24f + c * 0.037f), new(0.034f, 0.016f, 0.029f), "case"); k.Cyl(new(1.75f, 0.3f, -3), new(1.35f, 0.3f, -3), 0.04f, st); k.Cyl(new(1.35f, 0.44f, -3), new(1.35f, 0.49f, -3), 0.2f, "cushion"); k.Cyl(new(1.35f, 0.3f, -3), new(1.35f, 0.44f, -3), 0.04f, st);
        k.Box(new(-2.33f, 1.4f, -2.15f), new(0.13f, 0.4f, 0.5f), "case"); for (int i = 0; i < 4; i++) k.Box(new(-2.255f, 1.52f, -2.32f + i * 0.09f), new(0.015f, 0.025f, 0.025f), Mats.Glow(i == 1 ? "f2a33a" : "58e08a", 2)); for (int i = 0; i < 4; i++) k.Cable(new(-2.28f, 1.22f, -2.3f + i * 0.08f), new(-2.36f, 2.2f, -2.5f + i * 0.2f), new(0.06f, 0, 0), 0.1f, 0.009f, Mats.Get(i % 2 == 0 ? "rubber" : "red"));
        // --- life support: tanks, recycler, valve manifold
        foreach (var z in new[] { -0.65f, -0.15f }) { k.Cyl(new(-2.08f, 0.12f, z), new(-2.08f, 1.42f, z), 0.23f, "white", 20); k.Cyl(new(-2.08f, 1.42f, z), new(-2.08f, 1.54f, z), 0.23f, "white", 20, 0.09f); k.Cyl(new(-2.08f, 0.5f, z), new(-2.08f, 0.58f, z), 0.235f, "hazard", 20); k.Cyl(new(-2.08f, 1.5f, z), new(-2.08f, 2.3f, z), 0.035f, "pipe"); } k.B(-2.4f, -1.78f, 0, 0.12f, -0.9f, 0.1f, "trim");
        k.B(-2.4f, -1.78f, 0, 1.2f, 2.0f, 2.9f, "case"); k.Cyl(new(-1.77f, 0.75f, 2.45f), new(-1.74f, 0.75f, 2.45f), 0.22f, "steel", 24); k.Cyl(new(-1.75f, 0.75f, 2.45f), new(-1.735f, 0.75f, 2.45f), 0.17f, Mats.Glow("2c7fa0", 0.8f), 24); k.Cyl(new(-2.1f, 1.2f, 2.3f), new(-2.1f, 2.35f, 2.3f), 0.05f, "pipe");
        k.B(-1.6f, -1.0f, 0.05f, 0.9f, 2.6f, 2.95f, "case"); for (int i = 0; i < 9; i++) k.Box(new(-1.52f + i * 0.055f, 0.47f, 2.59f), new(0.02f, 0.68f, 0.03f), Mats.Glow("ff5a1e", 0.55f)); k.Cyl(new(-2.36f, 1.04f, 0.2f), new(-2.36f, 1.04f, 1.95f), 0.05f, "pipe"); k.Cyl(new(-2.36f, 1.9f, 0.2f), new(-2.36f, 1.9f, 1.95f), 0.05f, "pipe");
        for (int i = 0; i < 8; i++) { float y = 1.25f + (i / 4) * 0.42f, z = 0.45f + (3 - i % 4) * 0.4f; k.Cyl(new(-2.36f, i < 4 ? 1.04f : 1.9f, z), new(-2.36f, y, z), 0.03f, "copper"); k.Cyl(new(-2.38f, y, z), new(-2.3f, y, z), 0.05f, st); var n = new Node3D { Position = new(-2.29f, y, z) }; AddChild(n); var vk = new Kit(); var m = Mats.Get("red"); vk.Ring(Vector3.Zero, Vector3.Right, 0.1f, 0.013f, m, 18); vk.Cyl(new(0, -0.1f, 0), new(0, 0.1f, 0), 0.009f, m); vk.Cyl(new(0, 0, -0.1f), new(0, 0, 0.1f), 0.009f, m); vk.Cyl(new(-0.03f, 0, 0), new(0.02f, 0, 0), 0.02f, st); vk.Build(n); _valves[i] = n; Tag(D.Rooms[i].Name, new(-2.39f, y - 0.16f, z), Mathf.Pi / 2, 0.3f, Art.Rooms[i].col, "ffffff", Art.Rooms[i].icon); }
        // --- airlock
        k.B(1.0f, 1.8f, 0, 2, -0.98f, -0.9f, "case"); k.B(1.0f, 1.04f, 0, 2, -0.98f, -0.62f, "case"); k.B(1.76f, 1.8f, 0, 2, -0.98f, -0.62f, "case"); k.B(1.0f, 1.8f, 1.96f, 2.0f, -0.98f, -0.62f, "case"); k.B(1.0f, 1.8f, 0, 0.06f, -0.98f, -0.62f, "case"); k.Cyl(new(1.04f, 1.85f, -0.8f), new(1.76f, 1.85f, -0.8f), 0.015f, st);
        k.B(1.9f, 2.35f, 1.0f, 1.5f, -0.99f, -0.88f, "case"); k.Cyl(new(2.02f, 1.35f, -0.88f), new(2.02f, 1.35f, -0.84f), 0.05f, "steel"); k.Cyl(new(2.2f, 1.35f, -0.88f), new(2.2f, 1.35f, -0.84f), 0.05f, "copper"); k.Cable(new(2.02f, 1.33f, -0.84f), new(2.25f, 0.9f, -0.95f), new(0, 0, 0.08f), 0.25f, 0.016f, Mats.Get("hazard")); k.Box(new(1.575f, 1.4f, 1.17f), new(0.35f, 0.4f, 0.06f), "case"); k.Box(new(1.5f, 1.45f, 1.135f), new(0.1f, 0.1f, 0.03f), Mats.Glow("58e08a", 1.6f)); k.Box(new(1.65f, 1.45f, 1.135f), new(0.1f, 0.1f, 0.03f), Mats.Glow("ff4a2c", 1.6f)); for (float z = -0.6f; z < 0.8f; z += 0.14f) k.B(0.92f, 2.38f, 0.001f, 0.004f, z, z + 0.05f, "hazard");
        // --- engineering: reactor behind a guard, battery rack, gravity ring, drive coils
        k.B(0.95f, 2.35f, 0, 0.35f, 3.9f, 5.3f, "case"); k.B(0.95f, 2.35f, 1.8f, 2.1f, 3.9f, 5.3f, "case"); k.Cyl(new(1.65f, 0.35f, 4.6f), new(1.65f, 1.8f, 4.6f), 0.3f, Mats.Glow("2fa0b4", 1.5f), 24); foreach (var y in new[] { 0.55f, 0.9f, 1.25f, 1.6f }) k.Ring(new(1.65f, y, 4.6f), Vector3.Up, 0.42f, 0.045f, st, 24); foreach (var x in new[] { 1.02f, 2.28f }) foreach (var z in new[] { 3.97f, 4.6f, 5.23f }) if (x < 2 || z != 4.6f) k.Cyl(new(x, 0.35f, z), new(x, 1.8f, z), 0.04f, "trim"); k.Cyl(new(1.65f, 2.1f, 4.6f), new(1.65f, 2.4f, 4.6f), 0.16f, "copper");
        k.B(1.6f, 2.4f, 0, 1.1f, 5.7f, 6.9f, "dark"); for (int i = 0; i < 6; i++) { float z = 5.82f + (i % 3) * 0.37f, y = 0.1f + (i / 3) * 0.48f; k.B(1.56f, 1.62f, y, y + 0.4f, z, z + 0.32f, "case"); k.Box(new(1.55f, y + 0.32f, z + 0.05f), new(0.02f, 0.03f, 0.03f), Mats.Glow("58e08a", 2)); k.Cyl(new(1.6f, y + 0.2f, z + 0.22f), new(1.53f, y + 0.2f, z + 0.22f), 0.02f, i % 2 == 0 ? "red" : "rubber"); }
        k.B(0.65f, 1.5f, 0, 0.2f, 6.25f, 6.95f, "case"); k.Cyl(new(1.075f, 0.2f, 6.6f), new(1.075f, 0.8f, 6.6f), 0.07f, st); _ring = new Node3D { Position = new(1.075f, 0.52f, 6.6f) }; AddChild(_ring); var gk = new Kit(); gk.Ring(Vector3.Zero, new(0.25f, 1, 0), 0.27f, 0.05f, Mats.Get("copper"), 24); gk.Ring(Vector3.Zero, new(-0.3f, 1, 0.2f), 0.19f, 0.025f, Mats.Glow("6fa8ff", 1.6f), 24); gk.Build(_ring, false);
        k.Cyl(new(-2.35f, 0.6f, 6.75f), new(-0.8f, 0.6f, 6.75f), 0.2f, "dark", 20); for (int i = 0; i < 8; i++) k.Ring(new(-2.25f + i * 0.19f, 0.6f, 6.75f), Vector3.Right, 0.24f, 0.04f, Mats.Get(i % 2 == 0 ? "copper" : "steel"), 18); k.B(-2.4f, -0.75f, 0, 0.3f, 6.52f, 7, "case"); k.B(-2.4f, -0.75f, 0.95f, 1.2f, 6.62f, 7, "case");
        // --- breaker panel
        k.B(-2.4f, -2.375f, 0.5f, 2.1f, 3.3f, 6.15f, "dark"); k.B(-2.4f, -2.34f, 2.1f, 2.15f, 3.28f, 6.17f, "trim"); k.B(-2.4f, -2.34f, 0.46f, 0.5f, 3.28f, 6.17f, "trim");
        for (int i = 0; i < 6; i++)
        {
            float z = 3.65f + (5 - i) * 0.44f; var col = Mats.CircuitCol[i]; k.Box(new(-2.365f, 1.86f, z), new(0.05f, 0.26f, 0.18f), "case"); k.Box(new(-2.365f, 1.52f, z), new(0.05f, 0.16f, 0.22f), Std(col)); k.Cyl(new(-2.35f, 1.52f, z), new(-2.325f, 1.52f, z), 0.045f, "rubber"); Tag($"{i + 1}  {StructureDef.Circuits[i]}", new(-2.37f, 1.667f, z), Mathf.Pi / 2, 0.36f, Mats.CircuitCol[i], "ffffff"); Tag($"{Ship.Ratings[i]:0} kW", new(-2.37f, 2.04f, z), Mathf.Pi / 2, 0.2f);
            var lv = new Node3D { Position = new(-2.335f, 1.86f, z) }; AddChild(lv); var lk = new Kit(); lk.Box(new(0.035f, 0.04f, 0), new(0.06f, 0.11f, 0.05f), "hazard"); lk.Box(new(0.005f, 0, 0), new(0.02f, 0.06f, 0.07f), "rubber"); lk.Build(lv); _levers[i] = lv; _leds[i] = Led(new(-2.335f, 1.955f, z + 0.065f), 0.022f);
        }
        for (int i = 0; i < StructureDef.ShipDevices.Length; i++) { var c = PlugPos(i); k.Box(c + new Vector3(-0.015f, 0, 0), new(0.04f, 0.12f, 0.14f), "case"); Tag(StructureDef.ShipDevices[i].Name, c + new Vector3(-0.02f, -0.1f, 0), Mathf.Pi / 2, 0.36f); _cableFor[i] = -1; }
        // --- hold: rails, netting posts, manifest pad
        k.Box(new(-2.33f, 1.3f, 8), new(0.12f, 0.6f, 0.8f), "case"); k.Box(new(-2.265f, 1.32f, 8), new(0.01f, 0.42f, 0.62f), Mats.Glow("1c5a44", 0.8f)); foreach (var x in new[] { -1.1f, 1.1f }) k.B(x - 0.04f, x + 0.04f, 0, 0.02f, 7.4f, 11.9f, "hazard");
        // --- door pads
        foreach (var f in D.Fixtures.Where(f => f.Kind == Fx.DoorPanel)) { var pd = Models.Make("doorpad", this); pd.Position = f.Box.Center.V(); pd.Rotation = new(0, Mathf.Atan2((float)f.Face.X, (float)f.Face.Z), 0); var l = Led(f.Box.Center.V() + f.Face.V() * 0.006f + new Vector3(0, 0.057f, 0), 0.022f); l.SetMeta("door", f.Idx); _doorLeds.Add(l); }
        k.Build(this);
        _core = new OmniLight3D { Position = new(0.9f, 1.1f, 4.6f), LightColor = new("46c8d8"), OmniRange = 4, LightEnergy = 0.8f, ShadowEnabled = true }; AddChild(_core);
        (_, Term, _termMat) = TermDraw.Make(this, new(2.052f, 1.16f, -3), Vector3.Left, 0.92f, 0.6f, 0, S.Computers[0].Term, false);
        Tag("Door interlock", new(-2.262f, 1.3f, -2.15f), Mathf.Pi / 2, 0.34f, "0b1b2a", "7fe3ff"); Tag("Keep breakers honest", new(-2.395f, 0.4f, 4.7f), Mathf.Pi / 2, 0.6f, "e2a51d", "15171a", "warn");
    }
    static StandardMaterial3D Std(string c) { var m = new StandardMaterial3D { AlbedoColor = new Color(c) * 0.6f, Roughness = 0.6f }; return m; }
    MeshInstance3D Led(Vector3 p, float s) { var m = new MeshInstance3D { Mesh = new BoxMesh { Size = new(s, s, s) }, Position = p, MaterialOverride = Mats.Glow("58e08a", 2.5f), CastShadow = GeometryInstance3D.ShadowCastingSetting.Off }; AddChild(m); return m; }
    void Tag(string t, Vector3 p, float yaw, float w, string bg = "15171a", string fg = "e9e1cf", string? icon = null, float h = 0) { var tex = Art.Plate(t, bg, fg, icon); Art.Put(this, tex, p + new Vector3(0.005f * Mathf.Sin(yaw), 0, 0.005f * Mathf.Cos(yaw)), yaw, w, h > 0 ? h : w * 72 / 384, 0.25f); }
    void Signs()
    {
        float pi = Mathf.Pi; void Room(int i, double x, double y, double z, float yaw, float w = 0.62f) => Art.Put(this, Art.RoomSign(i, D.Rooms[i].Name), V(x, y, z), yaw, w, w * 224 / 768, 0.35f);
        // each plate names the room beyond the door it hangs beside, on both sides
        Room(0, -0.98, 1.72, -5.99, 0); Room(1, 0, 2.2, -6.224, pi, 0.5f); Room(2, -0.98, 1.72, -1.21, pi); Room(1, 0, 2.24, -0.982, 0, 0.5f); Room(3, -0.456, 2.285, 1.0, pi / 2, 0.5f); Room(4, 0.456, 2.285, 0.1, -pi / 2, 0.5f); Room(5, 0.456, 2.285, 2.2, -pi / 2, 0.5f); Room(6, 0, 2.24, 2.982, pi, 0.5f); Room(2, -0.98, 1.72, 3.21, 0); Room(7, -0.98, 1.72, 6.985, pi); Room(6, -0.98, 1.72, 7.21, 0); Room(2, 0.91, 2.2, 0.1, pi / 2, 0.45f); Room(2, 0.91, 2.2, 2.2, pi / 2, 0.45f); Room(2, -0.91, 2.2, 1.0, -pi / 2, 0.45f);
        Art.Put(this, Art.Caution("HIGH VOLTAGE", "Pull the breaker before you pull the plug.", "bolt"), new(-2.385f, 2.265f, 4.72f), pi / 2, 0.36f, 0.2f); Art.Put(this, Art.Caution("VACUUM", "Check the gauge. Then check it again.", "lock"), new(2.385f, 1.45f, 0.95f), -pi / 2, 0.36f, 0.2f); Art.Put(this, Art.Caution("HOT CORE", "No hands. No hair. No drinks.", "fire"), new(0.945f, 1.95f, 4.6f), -pi / 2, 0.32f, 0.18f);
        Art.Put(this, Art.Logo("Sunfall Power"), new(0.945f, 0.18f, 4.6f), -pi / 2, 0.7f, 0.167f); Art.Put(this, Art.Logo("Lattice Systems"), new(1.843f, 0.5f, -3), -pi / 2, 0.5f, 0.119f); Art.Put(this, Art.Logo("Orecore Extraction"), new(0, 2.15f, 11.985f), pi, 1.3f, 0.31f, 0.8f); Art.Put(this, Art.Logo("Saint Clair Biomedical"), new(1.4f, 1.75f, -0.89f), 0, 0.5f, 0.119f);
        Art.Put(this, Art.Poster(2), new(2.385f, 1.35f, 11.1f), -pi / 2, 0.8f, 1.2f, 0.7f); Art.Put(this, Art.Poster(1), new(-2.385f, 1.35f, 10.6f), pi / 2, 0.8f, 1.2f, 0.6f); Art.Put(this, Art.Poster(7), new(2.385f, 1.45f, -1.75f), -pi / 2, 0.55f, 0.825f, 0.3f);
        // what the hull says about her
        foreach (var s in new[] { 1f, -1f }) { Art.Put(this, Art.Bake("shipname" + S.Name, 1600, 420, p => { p.T(Type.Wide, S.Name.ToUpper(), 20, 230, Pen.Fit(Type.Wide, S.Name.ToUpper(), 1560, 230), CInk); p.R(20, 268, 1560, 14, new("c8391b")); p.T(Type.Bold, "TSW-4471   TESSARACT SHIPWORKS   YARD 3", 22, 380, 84, new Color(CInk, 0.85f), -1, 4); }), new(s * 2.96f, 1.7f, -3.5f), s * pi / 2, 3.4f, 0.8925f, 0.7f); Art.Put(this, Art.Bake("hullmark", 400, 400, p => Art.Mark(p, Art.Of("Tessaract Shipworks"), 20, 20, 360, new("c8391b"), new("c8391b"))), new(s * 5.52f, 1.1f, 8.7f), s * pi / 2, 0.9f, 0.9f, 0.6f); }
    }
    static Vector3 PlugPos(int i) => new(-2.35f, 0.95f - (i / 7) * 0.3f, 3.5f + (6 - i % 7) * 0.4f);

    void Exterior()
    {
        var k = new Kit(); var st = Mats.Get("steel");
        foreach (var s in new[] { -1f, 1f })
        {   // engine pods
            float x = s * 4.5f; k.Cyl(new(x, 1.1f, 12.9f), new(x, 1.1f, 13.9f), 0.72f, "dark", 24, 0.95f); k.Cyl(new(x, 1.1f, 4.7f), new(x, 1.1f, 3.8f), 0.85f, "hull", 24, 0.45f); k.Ring(new(x, 1.1f, 13.85f), Vector3.Back, 0.95f, 0.06f, st, 28); for (int i = 0; i < 4; i++) k.B(x - 0.95f, x + 0.95f, 2.08f, 2.18f, 5.4f + i * 1.8f, 6.1f + i * 1.8f, "trim"); k.B(s > 0 ? 5.4f : -5.5f, s > 0 ? 5.5f : -5.4f, 0.6f, 1.6f, 5.6f, 11.8f, "trim");
            foreach (var z in new[] { -7.9f, 11.6f }) { float y = z < 0 ? 0.1f : 1.9f, o = z < 0 ? -0.3f : 0; k.Box(new(s * ((z < 0 ? 2.18f : 2.98f) + o), y, z), new(0.22f, 0.4f, 0.5f), "dark"); k.Cyl(new(s * ((z < 0 ? 2.25f : 3.05f) + o), y, z), new(s * ((z < 0 ? 2.45f : 3.25f) + o), y, z), 0.07f, st, 12, 0.12f); }
        }
        for (int i = 0; i < 7; i++) k.B(-1.6f + (i % 3) * 0.3f, 1.1f - (i % 2) * 0.5f, 2.9f, 3.0f + (i % 3) * 0.07f, -5.2f + i * 2.4f, -3.9f + i * 2.4f, i % 2 == 0 ? "trim" : "hull"); k.Cyl(new(-1.2f, 2.9f, 1), new(-1.2f, 4.7f, 1), 0.03f, st); k.Cyl(new(-1.0f, 2.9f, 1.3f), new(-1.0f, 3.9f, 1.3f), 0.02f, st); k.Cyl(new(1.2f, 2.95f, 3), new(1.2f, 3.3f, 3), 0.5f, "white", 20, 0.35f); foreach (var z in new[] { 0f, 3.2f, 6.4f, 9.6f }) k.B(-2.1f, 2.1f, -0.62f, -0.5f, z - 0.5f, z + 0.8f, "trim"); k.B(-2.98f, -2.9f, 0.2f, 0.5f, -5.5f, 4.2f, "hazard"); k.B(2.9f, 2.98f, 0.2f, 0.5f, 1.4f, 4.2f, "hazard"); k.Build(this);
        _gear = new Node3D(); AddChild(_gear); var g = new Kit(); foreach (var (x, z) in new[] { (0f, -7.4f), (-2.2f, 9.5f), (2.2f, 9.5f) }) { g.Cyl(new(x, -0.5f, z), new(x, -1.2f, z), 0.09f, st); g.B(x - 0.3f, x + 0.3f, -1.3f, -1.2f, z - 0.4f, z + 0.4f, "trim"); } g.Build(_gear);
        foreach (var (x, c) in new[] { (-5.55f, "ff3018"), (5.55f, "30ff60") }) AddChild(new MeshInstance3D { Mesh = new BoxMesh { Size = new(0.12f, 0.12f, 0.3f) }, Position = new(x, 1.1f, 5.2f), MaterialOverride = Mats.Glow(c, 6) });
        _flame = new StandardMaterial3D { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = BaseMaterial3D.BlendModeEnum.Add, AlbedoColor = new(0.35f, 0.7f, 1, 0.6f), CullMode = BaseMaterial3D.CullModeEnum.Disabled }; _exhaust = new Node3D { Position = new(0, 1.1f, 13.7f) }; AddChild(_exhaust); var f = new Kit(); foreach (var s in new[] { -1f, 1f }) { f.Cyl(new(s * 4.5f, 0, 0), new(s * 4.5f, 0, 3.4f), 0.78f, _flame, 18, 0.05f, false); f.Cyl(new(s * 4.5f, 0, 0), new(s * 4.5f, 0, 2), 0.45f, _flame, 14, 0.03f, false); } f.Build(_exhaust, false); for (int i = 0; i < 2; i++) { _engineLights[i] = new OmniLight3D { Position = new(i == 0 ? -4.5f : 4.5f, 1.1f, 14.6f), LightColor = new("7fc0ff"), OmniRange = 9, LightEnergy = 0 }; AddChild(_engineLights[i]); }
    }

    void Module(int i)
    {
        _mods[i]?.QueueFree(); var n = new Node3D(); AddChild(n); _mods[i] = n; var f = D.Fix("slot" + i).Box; var k = new Kit(); var c = f.Center.V(); var s = f.Size.V(); float x0 = c.X - s.X / 2, x1 = c.X + s.X / 2, z0 = c.Z - s.Z / 2, z1 = c.Z + s.Z / 2; var m = S.Slots[i].Module;
        if (m == "") { foreach (var z in new[] { z0 + 0.04f, z1 - 0.04f }) foreach (var x in new[] { x0 + 0.04f, x1 - 0.04f }) k.Cyl(new(x, 0, z), new(x, 1.7f, z), 0.03f, "steel"); k.B(x0, x1, 0, 0.06f, z0, z1, "trim"); k.B(x0, x1, 1.66f, 1.7f, z0, z1, "trim"); k.Cable(new(x1 - 0.1f, 1.6f, z0 + 0.3f), new(x1 - 0.2f, 0.1f, z1 - 0.3f), Vector3.Zero, 0.1f, 0.02f, Mats.Get("rubber")); }
        else if (m == "medbay") { k.B(x0, x1, 0, 0.6f, z0, z1, "white"); k.B(x0 + 0.06f, x1 - 0.05f, 0.6f, 0.72f, z0 + 0.06f, z1 - 0.06f, "cushion"); k.B(x1 - 0.12f, x1, 0.7f, 1.7f, z0, z1, "white"); k.B(x0, x1, 1.62f, 1.7f, z0, z1, "white"); k.Box(new(c.X, 1.6f, c.Z), new(0.1f, 0.02f, s.Z * 0.8f), Mats.Glow("bfe8ff", 3)); k.Box(new(x1 - 0.13f, 1.25f, c.Z), new(0.02f, 0.3f, 0.45f), Mats.Glow("3fd0a0", 1)); n.AddChild(new OmniLight3D { Position = new(c.X - 0.1f, 1.4f, c.Z), LightColor = new("bfe8ff"), OmniRange = 2.5f, LightEnergy = 0.7f }); }
        else { var gl = m == "refinery" ? "ff7a1e" : m == "medfab" ? "3fd0a0" : "6fc7ff"; k.B(x0, x1, 0, 0.75f, z0, z1, "case"); k.B(x1 - 0.18f, x1, 0.75f, 1.7f, z0, z1, "case"); k.B(x0, x1, 1.45f, 1.7f, z0, z1, "case"); foreach (var z in new[] { z0 + 0.05f, z1 - 0.05f }) k.B(x0, x0 + 0.08f, 0.75f, 1.45f, z - 0.05f, z + 0.05f, "trim"); k.Box(new(c.X, 0.765f, c.Z), new(s.X * 0.6f, 0.02f, s.Z * 0.6f), Mats.Glow(gl, 1.4f)); k.Cyl(new(c.X, 1.45f, c.Z), new(c.X, 1.1f, c.Z), 0.07f, "steel", 12, 0.02f); k.B(c.X - 0.2f, c.X + 0.2f, 1.36f, 1.42f, z0 + 0.1f, z1 - 0.1f, "steel"); n.AddChild(new OmniLight3D { Position = new(c.X - 0.1f, 1.1f, c.Z), LightColor = new(gl), OmniRange = 2.2f, LightEnergy = 0.6f }); }
        k.Build(n); _modName[i] = m;
    }

    readonly List<Node3D> _crates = new(); List<Crate>? _loaded;
    /// <summary>The hold's crates: a client's carry their logo and where they are going, the player's own show what is inside.</summary>
    void Cargo(World w)
    {
        if (ReferenceEquals(_loaded, S.Crates)) return; _loaded = S.Crates; foreach (var n in _crates) n.QueueFree(); _crates.Clear(); if (S.Crates.Count == 0) return; var all = new Node3D(); AddChild(all); _crates.Add(all); var k = new Kit();
        foreach (var c in S.Crates)
        {
            var b = c.Box; var m = b.Center.V(); float x0 = (float)b.Min.X, x1 = (float)b.Max.X, y0 = (float)b.Min.Y, y1 = (float)b.Max.Y, z0 = (float)b.Min.Z, z1 = (float)b.Max.Z; bool own = c.To == ""; k.B(x0 + 0.02f, x1 - 0.02f, y0 + 0.02f, y1 - 0.02f, z0 + 0.02f, z1 - 0.02f, own ? "crate" : "case"); foreach (var y in new[] { y0, y1 - 0.05f }) k.B(x0, x1, y, y + 0.05f, z0, z1, "trim"); foreach (var x in new[] { x0, x1 - 0.05f }) k.B(x, x + 0.05f, y0, y1, z0, z1, "trim");
            var brand = own ? null : Art.Of(c.Client); string to = own ? "" : w.Site(c.To)!.Name, name = c.Good == "" ? "Ship's stores" : Items.Get(c.Good).Name;
            var t = Art.Bake($"crate{c.Good}{c.Client}{to}", 384, 288, p => { p.R(0, 0, 384, 288, new(own ? "c9bf9f" : "e9e4d4")); var ink = new Color("15171a"); if (brand != null) { p.Tex(Art.Logo(c.Client), 0, 0, 384, 91); p.T(Type.Text, "TO", 18, 138, 26, ink); p.T(Type.Bold, to, 18, 186, Pen.Fit(Type.Bold, to, 348, 52), ink); p.T(Type.Text, name, 18, 226, Pen.Fit(Type.Text, name, 240, 30), ink); for (int i = 0, x = 18; x < 260; i++) { int bw = 2 + (i * 7 + name.Length) % 5; p.R(x, 242, bw, 30, ink); x += bw + 3; } p.R(290, 214, 76, 58, new("c8391b")); p.T(Type.Bold, "SEALED", 328, 250, 24, new("fff4e6"), 0); } else { p.Box(8, 8, 368, 272, ink, 4); p.T(Type.Bold, name, 192, 168, Pen.Fit(Type.Bold, name, 330, 64), ink, 0); } });
            Art.Put(all, t, new(m.X, m.Y, z0 - 0.004f), Mathf.Pi, 0.5f, 0.375f, 0.35f);
        }
        k.Build(all);
    }
    /// <summary>Moves a part only when it has somewhere to go: touching it redraws the shadows of every lamp in reach.</summary>
    static void Turn(Node3D n, Vector3 r) { if ((n.Basis.Inverse() * Basis.FromEuler(r)).GetEuler().LengthSquared() > 1e-7f) n.Rotation = r; }
    public void Sync(World w, float dt, string carried)
    {
        Cargo(w);
        _t += dt; bool lit = S.D("lights").Powered; float lvl = lit ? S.LightLevel / 100f : 0; bool alarm = (S.AlarmBits & 3) != 0 || S.Buzzer; float emer = lit ? 0 : 0.55f; bool cockpit = S.Dock == DockState.Free;
        float brown = S.Battery < 100 && lit ? 0.75f + 0.25f * Mathf.Sin(_t * 31) * Mathf.Sin(_t * 17) : 1;
        for (int i = 0; i < _lights.Count; i++) { var (l, room, e) = _lights[i]; l.LightColor = lit ? CabinTint : new("ff3b1e"); l.LightEnergy = e * (lit ? lvl * brown * (room == 0 && cockpit ? 0.3f : 1) : emer); l.Visible = l.LightEnergy > 0.01f; _stripMats[i].Emission = l.LightColor; _stripMats[i].EmissionEnergyMultiplier = lit ? 5 * lvl * brown : 0.6f; }
        float glowing = lit ? lvl : 0.12f; if (Mathf.Abs(glowing - _probeLit) > 0.04f) { _probeLit = glowing; for (int i = 0; i < _probes.Count; i++) { var p = _probes[i]; p.AmbientColor = lit ? CabinTint : new("ff3b1e"); p.AmbientColorEnergy = glowing * (i == 1 && cockpit ? 0.05f : 0.16f); p.OriginOffset += new Vector3(0, p.OriginOffset.Y > 0.3f ? -0.001f : 0.001f, 0); } }
        _siren.LightEnergy = alarm ? Mathf.Max(0, Mathf.Sin(_t * 4.5f)) * 1.4f : 0; _core.LightEnergy = S.Fuel > 0 ? 0.65f + 0.1f * Mathf.Sin(_t * 2.1f) : 0;
        for (int i = 0; i < _doors.Count; i++) { float was = _doorT[i]; _doorT[i] = Mathf.MoveToward(was, S.DoorOpen[i] ? 1 : 0, dt * 3.2f); if (_doorT[i] == was) continue; var b = D.Doors[i].Box; bool x = b.Size.X > b.Size.Z && i != 4; float tr = (float)(x ? b.Size.X : b.Size.Z) / 2 * Mathf.SmoothStep(0, 1, _doorT[i]) * 0.97f; var lf = (Node3D)_doors[i].GetChild(0); Models.Part(lf, "L").Position = new(-tr, 0, 0); Models.Part(lf, "R").Position = new(tr, 0, 0); }
        foreach (var l in _doorLeds) { int i = (int)l.GetMeta("door"); var d = D.Doors[i]; bool risk = Math.Abs(S.P(d.A) - S.P(d.B)) > 0.15; l.MaterialOverride = Mats.Glow(!S.D("doors").Powered ? "331008" : risk ? "ff3b1e" : S.DoorOpen[i] ? "58e08a" : "f2a33a", 2.5f); }
        for (int i = 0; i < 6; i++) { var b = S.Breakers[i]; Turn(_levers[i], new(0, 0, Mathf.LerpAngle(_levers[i].Rotation.Z, b.Closed ? 0.35f : -0.9f, Mathf.Min(1, dt * 18)))); _leds[i].MaterialOverride = Mats.Glow(b.Bypass ? "d58cff" : !b.Closed ? "ff3b1e" : b.Load > b.Rating ? "f2a33a" : "58e08a", 2.5f); }
        for (int i = 0; i < 8; i++) Turn(_valves[i], new(Mathf.Wrap((float)S.Rooms[i].Valve * -7, -Mathf.Pi, Mathf.Pi), 0, 0));
        for (int i = 0; i < _cables.Length; i++) { int want = carried == "plug" + i ? -2 : S.Devs[i].Circuit; if (_cableFor[i] == want) continue; _cableFor[i] = want; _cables[i]?.QueueFree(); _cables[i] = null; if (want == -2) continue; var k = new Kit(); var a = PlugPos(i) + new Vector3(0.02f, 0.03f, 0); var e = new Vector3(-2.32f, 1.52f, 3.65f + (5 - want) * 0.44f); k.Cyl(a - new Vector3(0.02f, 0, 0), a + new Vector3(0.05f, 0, 0), 0.025f, "rubber"); k.Cable(a + new Vector3(0.05f, 0, 0), e + new Vector3(0.03f + i * 0.002f, -0.02f, (i % 5 - 2) * 0.014f), new(0.05f + (i % 3) * 0.025f, 0, 0), 0.06f + (i % 4) * 0.025f, 0.011f, Std(Mats.CircuitCol[want])); _cables[i] = k.Build(this); }
        _ring.Rotate(Vector3.Up, S.GravityOn && S.D("grav").Powered ? dt * 5 : 0); for (int i = 0; i < 2; i++) if (_modName[i] != S.Slots[i].Module) Module(i);
        Term.T = S.Computers[0].Term; Term.Poll(); Mfd.Poll(); float on = S.D("computer").Powered ? 1 : 0; _termMat.SetShaderParameter("power", on); _mfdMat.SetShaderParameter("power", on); SyncCockpit(w, dt);
        float th = S.Super == Sc.On ? 1.6f : Mathf.Clamp((float)-S.Felt.Z / 22, 0, 1); _exhaust.Scale = new(1, 1, Mathf.Max(0.02f, th * (1 + 0.06f * Mathf.Sin(_t * 60)))); _exhaust.Visible = th > 0.02f; _flame.AlbedoColor = S.Super == Sc.On ? new(0.5f, 0.4f, 1, 0.6f) : new(0.35f, 0.7f, 1, 0.5f); foreach (var l in _engineLights) { l.LightEnergy = th * 3; l.Visible = th > 0.02f; } _gear.Visible = S.Dock != DockState.Free || S.Cleared;
        foreach (var f in S.Faults) if (!_faults.ContainsKey(f.Id)) _faults[f.Id] = MakeFault(f); foreach (var id in _faults.Keys.ToList()) if (!S.Faults.Any(f => f.Id == id)) { _faults[id].QueueFree(); _faults.Remove(id); }
        foreach (var f in S.Faults) if (f.Kind == "breach" && _faults[f.Id].GetNodeOrNull<CpuParticles3D>("jet") is { } j) j.Emitting = S.P(f.Room) - S.ExtP > 0.05;
        for (int i = 0; i < 8; i++) { var fire = S.Rooms[i].Fire; if (fire > 0 && !_fires.ContainsKey(i)) _fires[i] = MakeFire(i); if (_fires.TryGetValue(i, out var n)) { if (fire <= 0) { n.QueueFree(); _fires.Remove(i); } else { n.Scale = Vector3.One * (0.4f + (float)fire); n.GetNode<OmniLight3D>("l").LightEnergy = (float)fire * 4 * (0.8f + 0.2f * Mathf.Sin(_t * 23) * Mathf.Sin(_t * 13.7f)); } } }
    }
    static StandardMaterial3D Puff(Color c, bool add) => new() { ShadingMode = BaseMaterial3D.ShadingModeEnum.Unshaded, Transparency = BaseMaterial3D.TransparencyEnum.Alpha, BlendMode = add ? BaseMaterial3D.BlendModeEnum.Add : BaseMaterial3D.BlendModeEnum.Mix, BillboardMode = BaseMaterial3D.BillboardModeEnum.Particles, AlbedoColor = c, AlbedoTexture = Soft(), VertexColorUseAsAlbedo = true };
    static GradientTexture2D? _soft; public static GradientTexture2D Soft() => _soft ??= new() { Fill = GradientTexture2D.FillEnum.Radial, FillFrom = new(0.5f, 0.5f), FillTo = new(0.5f, 0), Width = 64, Height = 64, Gradient = new Gradient { Colors = new[] { new Color(1, 1, 1, 1), new Color(1, 1, 1, 0) }, Offsets = new[] { 0f, 1f } } };
    static Gradient Fade(Color a, Color b) => new() { Colors = new[] { a, b }, Offsets = new[] { 0f, 1f } };
    Node3D MakeFault(Fault f)
    {
        var n = new Node3D { Position = f.Pos.V() }; AddChild(n); var room = D.Rooms[f.Room].Box; var inward = (room.Center - f.Pos).V(); inward = Mathf.Abs(inward.X) / (float)room.Size.X > Mathf.Abs(inward.Z) / (float)room.Size.Z ? new(Mathf.Sign(inward.X), 0, 0) : new(0, 0, Mathf.Sign(inward.Z));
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
