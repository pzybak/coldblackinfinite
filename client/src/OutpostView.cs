using Godot; using ColdBlack.Sim;
namespace ColdBlack.Client;

/// <summary>An outpost: rooms from art/outpost.py. Caged work lights over the suit lockers, a warm mess with the moon outside its window, and the pads on the hangar roof lit for whoever is coming down.</summary>
public partial class OutpostView : HallView
{
    const int Ready = 0, Mess = 1, Bunk = 2, Sick = 3; const float R = (float)StructureDef.OpReady, M = (float)StructureDef.OpMess, Z = (float)StructureDef.OpZ;
    const string Work = "e6eeff", Warm = "ffd9a8", Clinic = "eef8ff";
    public override float Haze => 0.01f;
    protected override string[] Rooms => new[] { "op_ready", "op_mess", "op_bunk", "op_sick" };
    protected override (string, float, Vector3) Bounce(int i) => i switch { Ready => ("8a9098", 0.26f, new(R + 4, 2.2f, 0)), Mess => ("a08a70", 0.3f, new(23, 1.9f, 0)), Bunk => ("8a8070", 0.2f, new(21, 1.6f, 14)), _ => ("c8d0d0", 0.3f, new(20, 1.6f, -13)) };
    protected override float Gloss(int room) => room == Mess ? 0.12f : 0.05f;
    protected override void Furnish()
    {
        (Night, Bar_, Row_, Rule, Cream, Amber) = (new("0a0d10"), new("3a2a14"), new("151a1f"), new("d8b48a"), new("efe6d6"), new("ffb347")); (Frame_, Edge, NumberInk) = ("paint_slate", "paint_signal", "ffd08a");
        Door(0, "op_leaf"); Door(1, "op_leaf_s"); Door(2, "op_leaf_s"); Door(D.OutIn, "op_leaf_l"); Door(D.OutOut, "op_leaf_l"); Models.Make("op_lock", Home(Ready)); Lights(); Boards(); Signs(); Lockers();
    }
    /// <summary>A suit hung in each half of every locker of the ready room: the same figure people wear, in its light form.</summary>
    void Lockers()
    {
        int k = 0; foreach (var z in new[] { -30f, -26.8f, -19, -15.8f, 15.8f, 19, 26.8f, 30 }) foreach (var q in new[] { -0.6f, 0.6f })
        {
            var f = new Figure(Home(Ready), true, Styles.Random(Site.Seed + (ulong)k++)); f.Empty(); f.Level(1); f.Root.Position = new(R + 8 - 0.4f, 0.1f, z + q); f.Root.Rotation = new(0, Pi / 2, 0); f.Pose();
        }
    }
    void Lights()
    {
        for (float z = -30; z <= 30; z += 6) Omni(Ready, R + 4.1f, 3.9f, z, Work, 2.0f, 8.5f, z == 0 || z == 18 || z == -18);
        foreach (var z in new[] { -6f, 0, 6 }) Omni(Mess, 23, 3.3f, z, Warm, 1.9f, 7.5f, z == 0); Omni(Mess, 25.7f, 1.7f, 8.4f, "ffc890", 1.0f, 3); Omni(Mess, M - 1.2f, 2.6f, -5.8f, Warm, 1.4f, 4.5f);
        foreach (var x in new[] { 19f, 23 }) Omni(Bunk, x, 2.5f, 14.2f, "ffe0b8", 0.9f, 5.5f, x == 19); Omni(Bunk, 18.1f, 1.1f, 17.6f, "ffb070", 0.35f, 1.6f);
        Omni(Ready, (float)StructureDef.OpLockX, 2.3f, -Z - 2.0f, Work, 1.1f, 3.6f, true);   // the airlock's lamp
        foreach (var x in new[] { 19.5f, 22.5f }) Omni(Sick, x, 2.5f, -13.2f, Clinic, 1.6f, 5, x == 19.5f); Omni(Sick, 17.6f, 1.2f, -16, "8fd8ff", 0.5f, 2);
    }
    void Boards()
    {
        Screen(Mess, new(M - 0.03f, 2.95f, -5.8f), -Pi / 2, 2.6f, 0.95f, 1400, 512, Wanted); Screen(Mess, new(R + 8.47f, 1.6f, 4.5f), Pi / 2, 2.75f, 1.17f, 1460, 623, Jobs5);
        Screen(Ready, new(R + 7.97f, 2.7f, 4.7f), -Pi / 2, 3.1f, 1.14f, 1500, 552, Berths_); Screen(Ready, new(R + 7.97f, 2.7f, -4.9f), -Pi / 2, 2.4f, 0.9f, 1200, 450, Traffic);
        Gates(Ready, 3.55f, 3.4f, 0.5f, 2.7f, 2.35f);
    }
    void Signs()
    {
        const float l = Pi / 2, r = -Pi / 2, f = 0, b = Pi;
        Set(Ready, Art.StationId(Site), R + 7.96f, 3.55f, 12.5f, r, 4.2f, 0.98f, 0.4f, 0.4f); Set(Ready, Art.StationId(Site), R + 7.96f, 3.55f, -12.5f, r, 4.2f, 0.98f, 0.4f, 0.4f);
        Plaque(Ready, Art.Caution("STAMP YOUR BOOTS", "Dust in the hab is dust in your lungs.", "warn"), R + 0.03f, 2.2f, 21.4f, l, 1.4f, 0.8f, 0.6f); Plaque(Ready, Art.Caution("CHECK YOUR SEALS", "Two of you, every time, before the lock.", "suit"), R + 7.97f, 2.4f, -22.6f, r, 1.4f, 0.8f, 0.6f);
        Plaque(Ready, Art.Way(Tint, ("walk", "MESS", "right")), R + 0.03f, 3.3f, -3, l, 2.6f, 0.41f, 1.0f); Plaque(Ready, Art.Way(Tint, ("dock", "BAY 1", "left"), ("dock", "BAY 2", "right")), R + 7.97f, 3.6f, 0, r, 2.6f, 0.82f, 1.0f);
        Set(Ready, Art.Plate("FUEL & REPAIRS", "3a1a0a", "ffd08a", "wrench", 640), R + 7.97f, 2.05f, -4.9f, r, 2.0f, 0.28f, 0.2f, 0.6f); Set(Ready, Art.Plate("BERTHS", "10344a", "ffd08a", "dock", 512), R + 7.97f, 2.05f, 4.7f, r, 1.6f, 0.28f, 0.2f, 0.6f);
        Set(Mess, Art.Plate("CAMP STORE", "3a2a14", "ffd08a", "market", 640), M - 2.62f, 0.78f, -5.8f, r, 2.0f, 0.28f, 0.1f, 0.6f); Set(Mess, Art.Logo(Firm(0), 256, 4.2f, true), 19.2f, 2.6f, -8.97f, f, 2.6f, 0.62f, 0.3f, 0.1f);
        Set(Mess, Poster(1), 26.5f, 1.8f, 8.97f, b, 0.8f, 1.2f, 0.5f); Set(Bunk, Poster(3), 17.0f, 1.9f, 18.97f, b, 0.6f, 0.9f, 0.6f); Set(Sick, Art.Plate("SICK BAY", "e6f0ea", "14406a", "med", 512), 19.9f, 2.45f, -9.43f, b, 1.4f, 0.24f, 0.1f, 0.4f);
        Set(Mess, Art.Plate("BUNKS", "3a2a14", "efe6d6", "bed", 512), 19.9f, 2.45f, 8.97f, b, 1.2f, 0.21f, 0.1f, 0.4f); Set(Mess, Art.Plate("SICK BAY", "3a2a14", "efe6d6", "med", 512), 19.9f, 2.45f, -8.97f, f, 1.2f, 0.21f, 0.1f, 0.4f);
    }
    protected override float? Held(int door) => door == D.OutIn || door == D.OutOut ? (W.DoorIsOpen(Site.Id, door) ? 1 : 0) : null;
    Node3D? _outL, _outR; float _outO = -1;
    /// <summary>The outer airlock door seen from the ground: the leaves follow the lock, as the ones inside do.</summary>
    public override void _Process(double dt)
    {
        base._Process(dt); if (_outL == null || W == null) return; float want = W.DoorIsOpen(Site.Id, D.OutOut) ? 1 : 0; if (want == _outO) return; _outO = _outO < 0 ? want : Mathf.MoveToward(_outO, want, (float)dt * 2.6f);
        float o = Mathf.SmoothStep(0, 1, _outO); _outL.Position = new(-0.4f - o * 0.8f * 0.97f, 0, 0); _outR!.Position = new(0.4f + o * 0.8f * 0.97f, 0, 0);
    }
    protected override void See(Vector3 e, int at, bool[] see) { for (int i = 0; i < see.Length; i++) see[i] = true; }
    protected override DockStyle Docks() => new("op_bay", "e6eeff", "8a9098", 0.7f, "op_shutter", Signs: b =>
    {
        const float l = Pi / 2, r = -Pi / 2; b.Sign(Art.StationId(Site), 4.8f, 6.0f, -15.955f, 0, 8.5f, 1.98f, 0.6f, 0.2f); b.Sign(Number(b.I + 1, "d8452a"), -2.6f, 7.6f, -15.955f, 0, 5.2f, 5.2f, 0.6f, 0.1f);
        b.Plaque(Art.Way(Tint, ("walk", "READY ROOM", "up")), 15.82f, 3.72f, 0, r, 3.4f, 0.53f, 1.1f); b.Sign(Art.Caution("LIFT MOVES", "When the light turns, stand behind the line.", "up"), -11.955f, 2.0f, 5.95f, l, 1.8f, 1.01f, 0.35f);
        b.Sign(Art.Logo(Firm(0), 256, 4.2f, true), 0.4f, 6.0f, 15.955f, Pi, 6.4f, 1.5f, 0.6f, 0.12f);
    });
    protected override void Outside()
    {
        Models.Make("op_out", _out); Models.Make("op_lock", _out); foreach (var x in new[] { -2.4f, 1.85f }) { var ch = Models.Make("op_charger", _out); ch.Position = new(x, 0, -34.66f); ch.Rotation = new(0, Pi, 0); }   /* where rovers charge (World.Charger): on the hangar's front wall beside the airlock's porch, where no bank is */   /* seen through the open outer door from outside */ { var b = D.Doors[D.OutOut].Box; var n = new Node3D { Position = new((float)b.Center.X, (float)b.Min.Y, (float)b.Center.Z) }; _out.AddChild(n); _outL = Models.Make("op_leaf_l", n); _outR = Models.Make("op_leaf_l", n); _outR.Rotation = new(0, Pi, 0); var q = D.Doors[D.OutIn].Box; foreach (var sd in new[] { -1, 1 }) { var lf = Models.Make("op_leaf_l", _out); lf.Position = new((float)q.Center.X + sd * 0.4f, (float)q.Min.Y, (float)q.Center.Z); if (sd > 0) lf.Rotation = new(0, Pi, 0); } /* the inner door, always shut while the outer is open: the rooms behind it are not drawn from out here */ }
        // the banks are the moon's own dust pushed up: the colour of the ground they came off
        if (W.Spot(Site.Ground) is { } g) { var bd = W.Sys.Bodies[g.Body]; var n = g.Origin.Norm(); var m = (ShaderMaterial)Models.Mat("rock").Duplicate(); m.SetShaderParameter(Sn.Of("tint"), GroundView.Paint(bd.Land.At(n), 0, 0, bd.Land, n)); m.SetShaderParameter(Sn.Of("dirt"), 0.2f); void Walk(Node x) { if (x is MeshInstance3D { Mesh: { } me } mi) for (int i = 0; i < me.GetSurfaceCount(); i++) if (me.SurfaceGetMaterial(i)?.ResourceName == "rock") mi.SetSurfaceOverrideMaterial(i, m); foreach (var c in x.GetChildren()) Walk(c); } Walk(_out); }
        foreach (var bth in D.Berths) { Art.Put(_out, Art.Bay($"{D.Berths.IndexOf(bth) + 1:00}", Tint), bth.Place(new D3(13.4 + 0.9, 17.4, 1)).V(), -Pi / 2 + bth.Turn * Pi / 2, 3.4f, 2.19f, 0.2f, 1.2f); foreach (var (x, z) in new[] { (-12.4, -14.4), (12.4, -14.4), (-12.4, 16.4), (12.4, 16.4) }) Beacons((bth.Place(new D3(x, 19.2, z)).V(), "ffb040")); }
        Beacons((new(R + 18.5f, (float)StructureDef.OpMast + 0.4f, 22.5f), "ff3018"), (new(-21.4f, 15.3f, -Z - 0.6f), "ff3018"), (new(-21.4f, 15.3f, Z + 0.6f), "ff3018"));
        Art.Put(_out, Art.StationId(Site), new(R + 0.2f, 10.5f, 0), Pi / 2, 18, 4.2f, 0.4f, 1.4f); Art.Put(_out, Art.StationId(Site), new(-5, 10.5f, Z + 0.62f), 0, 18, 4.2f, 0.4f, 1.4f); Art.Put(_out, Art.StationId(Site), new(-5, 10.5f, -Z - 0.62f), Pi, 18, 4.2f, 0.4f, 1.4f);
        foreach (var z in new[] { -16.8f, 16.8f }) { var s = new SpotLight3D { SpotRange = 60, SpotAngle = 42, LightEnergy = 6, LightColor = new("ffe0b0"), SpotAttenuation = 0.7f }; _out.AddChild(s); s.LookAtFromPosition(new(R + 4, 24, z), new(-8, 14, z)); }
        foreach (var (x, z) in new[] { (M + 1.5f, -12f), (M + 1.5f, 12f) }) { var s = new SpotLight3D { SpotRange = 40, SpotAngle = 50, LightEnergy = 3, LightColor = new("ffd8a0"), SpotAttenuation = 0.8f }; _out.AddChild(s); s.LookAtFromPosition(new(x, 4.4f, z), new(x + 14, 0, z * 1.3f)); }
    }
}
