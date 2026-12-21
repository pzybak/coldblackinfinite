using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>A city's spaceport: rooms from art/port.py. Cool light let into the ceilings in lines, the terminal hall lit from a coffered ceiling and from the city through its glass, a warm low bar, a white clinic; the pads on the hangar roof lit for whoever is coming down.</summary>
public partial class PortView : HallView
{
    const int Conc = 0, Hall = 1, Clinic = 2, Bar = 3; const float C0 = (float)StructureDef.PtC0, C1 = (float)StructureDef.PtC1, X = (float)StructureDef.PtX, S = (float)StructureDef.PtS, N = (float)StructureDef.PtN, Z = (float)StructureDef.PtZ, LX = (float)StructureDef.PtLockX;
    const string Cool = "eef4ff", Sky = "f4f8ff", Warm = "ffcf96", Med = "f0fbff";
    public override float Haze => 0.004f;
    protected override string[] Rooms => new[] { "pt_concourse", "pt_hall", "pt_clinic", "pt_bar" };
    protected override (string, float, Vector3) Bounce(int i) => i switch { Conc => ("c8ccd0", 0.34f, new(13, 2.2f, 0)), Hall => ("d4d6d4", 0.42f, new(33, 3, -3)), Clinic => ("dde6e8", 0.36f, new(25, 1.6f, 25)), _ => ("8a5a3a", 0.22f, new(40, 1.7f, 25)) };
    protected override float Gloss(int room) => room == Hall ? 0.22f : room == Conc ? 0.16f : 0.06f;
    protected override void Furnish()
    {
        (Night, Bar_, Row_, Rule, Cream, Amber) = (new("071017"), new("0f3a44"), new("101a22"), new("9ad8e0"), new("eef4f4"), new("7fe0d8")); (Frame_, Edge, NumberInk) = ("hull_slate", "paint_teal", "e8fbff");
        Door(D.OutIn, "pt_leaf_l"); Door(D.OutOut, "pt_leaf_l"); Models.Make("pt_lock", Home(Hall)); Lights(); Boards(); Signs();
    }
    void Lights()
    {
        for (float z = -60; z <= 60; z += 10) Omni(Conc, 13, 5.4f, z, Cool, 2.2f, 10, z % 20 == 0);
        foreach (var x in new[] { 24f, 33, 42 }) foreach (var z in new[] { -15f, -3, 9 }) Omni(Hall, x, 8.0f, z, Sky, 2.6f, 13, x == 33 && z == -3);
        Omni(Hall, 41, 6.2f, 0, "e8ffe8", 1.2f, 6); Omni(Hall, X - 2, 2.6f, -9.4f, Cool, 1.0f, 5); Omni(Hall, LX, 2.3f, S - 2.4f, Cool, 1.1f, 3.6f, true);   // under the tree, the market, the lock
        foreach (var x in new[] { 22f, 28 }) Omni(Clinic, x, 3.0f, 25, Med, 1.7f, 7, x == 22);
        foreach (var x in new[] { 35f, 40, 44.5f }) Omni(Bar, x, 3.3f, 26, Warm, 1.3f, 6.5f, x == 40); Omni(Bar, X - 3, 1.2f, 25.5f, "ffb060", 0.6f, 3);
    }
    void Boards()
    {
        Screen(Hall, new(28, 1.7f, N - 0.09f), Pi, 4.6f, 1.9f, 1600, 662, Jobs5); Screen(Hall, new(X - 0.05f, 3.4f, -9.4f), -Pi / 2, 3.4f, 1.3f, 1400, 535, Wanted);
        foreach (var z in new[] { 12f, -12f }) Screen(Conc, new(C1 - 0.1f, 5.0f, z), -Pi / 2, 5.0f, 0.94f, 1600, 300, Traffic);
        Screen(Conc, new(C1 - 0.53f, 2.9f, 4.5f), -Pi / 2, 2.6f, 1.0f, 1300, 500, Berths_);
        Gates(Conc, 3.55f, 3.4f, 0.5f, 2.7f, 2.35f);
    }
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi;
        foreach (var z in new[] { 30f, -30f }) Set(Conc, Art.StationId(Site), C1 - 0.04f, 4.4f, z, r, 5.2f, 1.2f, 0, 0.5f);
        Plaque(Conc, Art.Way(Tint, ("walk", "TERMINAL", "right")), C1 - 0.03f, 3.6f, 20, r, 3.0f, 0.47f, 1.0f); Plaque(Conc, Art.Way(Tint, ("walk", "TERMINAL", "left")), C1 - 0.03f, 3.6f, -20, r, 3.0f, 0.47f, 1.0f);
        Set(Conc, Art.Plate("FUEL & REPAIRS", "0f3a44", "e8fbff", "wrench", 640), C1 - 0.03f, 2.05f, -4.5f, r, 2.0f, 0.28f, 0, 0.7f); Set(Conc, Art.Plate("BERTHS", "0f3a44", "e8fbff", "dock", 512), C1 - 0.03f, 4.0f, 4.5f, r, 1.6f, 0.28f, 0, 0.7f);
        Set(Hall, Art.Plate("PORT MARKET", "0f3a44", "e8fbff", "market", 640), X - 0.04f, 5.0f, -9.4f, r, 3.2f, 0.45f, 0, 0.7f); Set(Hall, Art.Plate("CONTRACTS", "0f3a44", "e8fbff", "board", 640), 28, 3.0f, N - 0.04f, b, 2.4f, 0.34f, 0, 0.7f);
        Set(Hall, Art.Plate("THE CITY", "0f3a44", "e8fbff", "walk", 640), LX, 3.2f, S + 0.04f, f, 2.4f, 0.34f, 0, 0.7f); Set(Hall, Art.Logo(Site.Companies[0], 256, 4.2f, true), 20.5f, 6.2f, N - 0.04f, b, 4.0f, 0.95f, 0, 0.2f);
        Set(Hall, Art.Plate("CLINIC", "e6f0ea", "14406a", "med", 512), 25, 3.0f, N - 0.04f, b, 1.4f, 0.24f, 0, 0.4f); Set(Hall, Art.Plate("BAR", "3a1a10", "ffd08a", "glass", 512), 39.6f, 3.2f, N - 0.04f, b, 1.2f, 0.24f, 0, 0.6f);
        Plaque(Hall, Art.Caution("UNFIT AIR OUTSIDE", "The lock gives you the street's own air. Check your suit before you go.", "suit"), LX - 3.2f, 1.6f, S + 0.03f, f, 1.6f, 0.9f, 0.4f);
        Set(Bar, Poster(2), 33.0f, 1.9f, 31.95f, b, 0.8f, 1.2f, 0.4f); Set(Clinic, Poster(4), 31.95f, 1.8f, 29.5f, r, 0.6f, 0.9f, 0.3f);
    }
    protected override float? Held(int door) => door == D.OutIn || door == D.OutOut ? (W.DoorIsOpen(Site.Id, door) ? 1 : 0) : null;
    Node3D? _outL, _outR; float _outO = -1;
    /// <summary>The outer airlock door seen from the street: the leaves follow the lock, as the ones inside do.</summary>
    public override void _Process(double dt)
    {
        base._Process(dt); if (_outL == null || W == null) return; float want = W.DoorIsOpen(Site.Id, D.OutOut) ? 1 : 0; if (want == _outO) return; _outO = _outO < 0 ? want : Mathf.MoveToward(_outO, want, (float)dt * 2.6f);
        float o = Mathf.SmoothStep(0, 1, _outO); _outL.Position = new(-0.5f - o * 1.0f * 0.97f, 0, 0); _outR!.Position = new(0.5f + o * 1.0f * 0.97f, 0, 0);
    }
    readonly List<Node3D> _gates = new(); float[] _gateO = Array.Empty<float>();
    /// <summary>Each bay's vehicle gate (sim/BayGates.cs): its shutter rises into the wall when the sim has it open, and while it is up the bay can be seen from the grounds.</summary>
    void Gates()
    {
        foreach (var b in D.Berths) { var n = Models.Make("pt_gate", this); n.Position = b.Place(new D3((StructureDef.GateBox.Min.X + StructureDef.GateBox.Max.X) / 2, 0, StructureDef.GateBox.Center.Z)).V(); n.Rotation = new(0, b.Turn * Pi / 2, 0); _gates.Add(n); } _gateO = new float[_gates.Count];
    }
    public override void Sync(World w, float dt, Player p)
    {
        if (_gates.Count == 0 && D.Gates.Count > 0) Gates();
        for (int k = 0; k < _gates.Count; k++) { float want = w.DoorIsOpen(Site.Id, D.Gates[k]) ? 1 : 0; _gateO[k] = Mathf.MoveToward(_gateO[k], want, dt * 0.55f); _gates[k].Position = _gates[k].Position with { Y = Mathf.SmoothStep(0, 1, _gateO[k]) * 4.15f }; Bays[k].Peek = _gateO[k] > 0.01f; }
        base.Sync(w, dt, p);
    }
    protected override void See(Vector3 e, int at, bool[] see) { for (int i = 0; i < see.Length; i++) see[i] = true; }
    protected override DockStyle Docks() => new("pt_bay", "eef4ff", "a0a8b0", 0.8f, "pt_shutter", Signs: bd =>
    {
        const float l = Pi / 2, r = -Pi / 2; bd.Sign(Art.StationId(Site), 4.8f, 6.0f, -15.955f, 0, 8.5f, 1.98f, 0.2f, 0.5f); bd.Sign(Number(bd.I + 1, "2fb8c0"), -2.6f, 7.6f, -15.955f, 0, 5.2f, 5.2f, 0.2f, 0.3f);
        bd.Plaque(Art.Way(Tint, ("walk", "CONCOURSE", "up")), 15.82f, 3.72f, 0, r, 3.4f, 0.53f, 1.1f); bd.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, -5.95f, l, 1.8f, 1.01f, 0.2f);   /* beside the gate's place, not in it */
        bd.Sign(Art.Logo(Site.Companies[0], 256, 4.2f, true), 0.4f, 6.0f, 15.955f, Pi, 6.4f, 1.5f, 0.2f, 0.12f);
    });
    protected override void Outside()
    {
        Models.Make("pt_out", _out); Models.Make("pt_lock", _out);
        { var bx = D.Doors[D.OutOut].Box; var n = new Node3D { Position = new((float)bx.Center.X, (float)bx.Min.Y, (float)bx.Center.Z) }; _out.AddChild(n); _outL = Models.Make("pt_leaf_l", n); _outR = Models.Make("pt_leaf_l", n); _outR.Rotation = new(0, Pi, 0); }
        foreach (var bth in D.Berths) { Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(bth) + 1:00}", Tint), bth.Place(new D3(13.4 + 0.9, 17.4, 1)).V(), -Pi / 2 + bth.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f); foreach (var (x, z) in new[] { (-12.4, -14.4), (12.4, -14.4), (-12.4, 16.4), (12.4, 16.4) }) Beacons((bth.Place(new D3(x, 18.0, z)).V(), "60e0ff")); }
        Beacons((new(-20, 34.6f, -Z), "ff3018"), (new(-21.4f, 15.3f, Z + 0.6f), "ff3018"));
        Art.Put(_out, Art.StationId(Site), new(-5, 10.5f, Z + 0.62f), 0, 18, 4.2f, 0.1f, 1.6f); Art.Put(_out, Art.StationId(Site), new(-5, 10.5f, -Z - 0.62f), Pi, 18, 4.2f, 0.1f, 1.6f); Art.Put(_out, Art.StationId(Site), new(33, 8.2f, S - 0.66f), Pi, 14, 3.3f, 0.1f, 1.6f);
        foreach (var z in new[] { -50.4f, -16.8f, 16.8f, 50.4f }) { var s = new SpotLight3D { SpotRange = 60, SpotAngle = 42, LightEnergy = 5, LightColor = new("f0f6ff"), SpotAttenuation = 0.7f }; _out.AddChild(s); s.LookAtFromPosition(new(C0 + 4, 24, z), new(-8, 14, z)); }
        { var s = new SpotLight3D { SpotRange = 30, SpotAngle = 60, LightEnergy = 4, LightColor = new("f4f8ff"), SpotAttenuation = 0.8f }; _out.AddChild(s); s.LookAtFromPosition(new(LX, 3.4f, S - 6), new(LX, 0, S - 12)); }
    }
}
