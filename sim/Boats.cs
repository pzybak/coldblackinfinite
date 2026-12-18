namespace ColdBlack.Sim;

public partial class WreckState { /// <summary>The ship the people living in the wreck came out on, once it has been made; it stays recorded after somebody takes her, so no second one turns up.</summary>
    public string Boat = ""; }

/// <summary>The boat at a lived-in wreck: a Merlin moored a little way off, a real ship. While anybody who flew her is alive her airlock is locked from inside and she is held where she is;
/// once they are dead the first person to come aboard has her. She is made when somebody first comes near the wreck, so worlds and saves that never go there carry nothing.</summary>
public partial class World
{
    /// <summary>Owner of a boat nobody has taken yet: this, then the wreck's id.</summary>
    public const string Squat = "squat:";
    /// <summary>How near somebody has to come before the boat is made, m.</summary>
    public const double BoatNear = 20000;
    static readonly string[] BoatNames = { "Second Chance", "Finders Keepers", "Low Ambition", "Nobody's Business", "Salvage Rights", "Small Mercy", "Long Odds", "Last Orders" };
    public static bool Unclaimed(Ship s) => s.Owner.StartsWith(Squat);
    /// <summary>Whether the people a boat belongs to are still alive.</summary>
    public bool Manned(Ship s) => Unclaimed(s) && Held(s.Owner);
    bool Held(string owner) => Raiders.Any(r => r.Site == owner[Squat.Length..] && !r.B.Dead);
    /// <summary>Where the boat lies in the wreck's axes: off the side away from the way in, which is from +x.</summary>
    public (D3 at, Quat rot) BoatSpot(SiteDef site)
    {
        var d = FrameDef(site.Id); var r = new Rng(site.Seed ^ 0xB0A7UL); double x1 = d.Rooms.Max(q => q.Box.Max.X), y0 = d.Rooms.Min(q => q.Box.Min.Y), y1 = d.Rooms.Max(q => q.Box.Max.Y), z0 = d.Rooms.Min(q => q.Box.Min.Z), z1 = d.Rooms.Max(q => q.Box.Max.Z);
        var at = new D3(-x1 - 26, (y0 + y1) / 2 + r.Range(-3, 5), r.Range(z0, z1)); var rot = Quat.Axis(D3.Up, r.Range(-0.5, 0.5) + Math.PI / 2) * Quat.Axis(D3.Right, r.Range(-0.12, 0.12)); return (at, rot);
    }
    /// <summary>Makes each lived-in wreck's boat when somebody first comes near, takes it away with the wreck, and hands it over once its people are dead.</summary>
    void Boats()
    {
        if (Mirror) return;
        foreach (var k in Wrecks)
        {
            if (k.Boat != "" || !HasDen(k.Id) || IsGround(k.Id) || Site(k.Id) is not { } site || !SiteNow.ContainsKey(k.Id)) continue; var c = SiteNow[k.Id].pos;
            if (!Ships.Any(s => s.Owner != "" && !Unclaimed(s) && !s.Destroyed && (s.Pos - c).LengthSq < BoatNear * BoatNear)) continue;
            var r = new Rng(site.Seed ^ 0x5EA1UL); var b = Ship.New($"ship{_nextShip++}", r.Pick(BoatNames), "merlin"); var (at, rot) = BoatSpot(site); var sr = SiteRot(site); b.Owner = Squat + k.Id; b.Pos = c + sr * at; b.Rot = (sr * rot).Norm(); b.Vel = b.RefVel = SiteNow[k.Id].vel;
            b.Fuel = b.FuelMax * r.Range(0.3, 0.6); foreach (var (g, n) in new[] { ("ration", (int)r.Int(2, 8)), ("scrap", (int)r.Int(2, 10)), ("rounds", (int)r.Int(0, 20)), ("o2can", (int)r.Int(0, 3)) }) if (n > 0) b.Cargo[g] = n;
            foreach (var x in b.Breakers) x.Closed = true; b.Note(Now, "Moored off a wreck by people who did not mean to be found"); Ships.Add(b); k.Boat = b.Id;
        }
        foreach (var s in Ships)
        {
            if (!Unclaimed(s) || Manned(s)) continue; var p = People.FirstOrDefault(q => !q.Dead && q.Frame == s.Id && s.Def.RoomAt(q.Pos + q.Up * 0.6) >= 0 && !World.IsRaider(q)); if (p == null) continue;
            s.Owner = p.Id; s.Note(Now, $"Taken by {p.Name}: nobody is coming back for her"); Tell(p, $"Nobody is coming back for the {s.Name}. She is yours now"); Event("title", p.Id, 0);
        }
    }
}
