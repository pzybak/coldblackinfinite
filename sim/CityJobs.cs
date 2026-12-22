using System.Globalization;
namespace ColdBlack.Sim;

/// <summary>Work a city's port posts that is done in its streets: a parcel carried from the port to a door somewhere in the city, on foot or by rover, paid on arrival; or one collected from a door and brought back to the port's desk.
/// The door is on the building line of a block that has a building there; its address (<see cref="City.Address"/>) is in the job's title, and the street names are on the signs at the corners.</summary>
public partial class World
{
    /// <summary>A courier's door lies between these distances from the port, m; how near the door one has to come with the parcel, m.</summary>
    public const double CourierNear = 400, CourierFar = 4000, CourierAt = 6;
    /// <summary>Freight goes at least this far from the port, m: too far to carry a crate in both hands, so it wants a rover.</summary>
    public const double FreightNear = 1500;
    /// <summary>What a freight job's crates hold, for its title.</summary>
    static readonly string[] Freights = { "machine parts", "medical stores", "seed stock", "printer feed", "cable drums", "filters", "lab glass", "pump spares", "cultures, kept cold", "data cores" };

    /// <summary>A parcel to deliver for a port's board, if a door can be found. False if none was.</summary>
    bool CityJob(SiteDef port, Rng r, Contract c)
    {
        if (Sys.CityOf(port.Id) is not { } city) return false; var t = city.Land; const double P = StarSystem.CityPitch;
        for (int tries = 0; tries < 24; tries++)
        {
            double far = Math.Min(CourierFar, city.Reach * 0.8); if (far < CourierNear * 1.5) return false; double d = r.Range(CourierNear, far), a = r.Range(0, Math.Tau);
            double px = City.PortX + Math.Cos(a) * d, pz = city.PortZ + Math.Sin(a) * d; var (i, j) = Terrain.BlockOf(px, pz); var (x0, x1, z0, z1) = Terrain.BlockAt(i, j);
            if (t.Density(city, (x0 + x1) / 2, (z0 + z1) / 2) < 0.12 || city.PortBlock(i, j)) continue;
            var bl = t.Block(city, i, j); if (bl.Length == 0) continue; int side = (int)r.Int(0, 3); const double W = Terrain.Pavement;
            /* the building line of that side, the way along it, and a door somewhere along it with a building behind */
            double along = side < 2 ? r.Range(z0 + 10, z1 - 10) : r.Range(x0 + 10, x1 - 10), line = side switch { 0 => x0 + W, 1 => x1 - W, 2 => z0 + W, _ => z1 - W };
            double dx = side < 2 ? line : along, dz = side < 2 ? along : line;
            if (city.InGrounds(side == 0 ? x0 - 3 : side == 1 ? x1 + 3 : dx, side == 2 ? z0 - 3 : side == 3 ? z1 + 3 : dz)) continue;
            bool Behind(Building b) => side switch { 0 => Math.Abs(b.X - b.A - line) < 1.5, 1 => Math.Abs(b.X + b.A - line) < 1.5, 2 => Math.Abs(b.Z - b.B - line) < 1.5, _ => Math.Abs(b.Z + b.B - line) < 1.5 } && (side < 2 ? Math.Abs(along - b.Z) < b.B - 2 : Math.Abs(along - b.X) < b.A - 2);
            if (!bl.Any(Behind)) continue;
            var n = city.Dir(dx, dz); if (t.HasSea && t.Height(n) < t.Sea + 0.5) continue;
            double km = Math.Sqrt((dx - City.PortX) * (dx - City.PortX) + (dz - city.PortZ) * (dz - city.PortZ)) / 1000; var from = city.Dir(City.PortX, city.PortZ);
            c.Good = "parcel"; c.Qty = 1; c.To = port.Id; c.Site = $"addr:{dx.ToString("R", CultureInfo.InvariantCulture)}:{dz.ToString("R", CultureInfo.InvariantCulture)}"; string where = $"{city.Address(dx, dz)}, {km:0.0} km {Compass(BearingDeg(from, n))} of the port";
            if (d >= FreightNear && r.Chance(45))
            {   // crates, loaded into the hold of a ship docked at the port; out of the bay on a rover's tray
                c.Kind = "freight"; c.Good = "crate"; c.Qty = r.Chance(28) ? (int)r.Int(3, 5) : r.Chance(50) ? 2 : 1; c.Pay = (int)(c.Qty * (420 + km * 360) + r.Int(0, 200)); c.Limit = 2400 + km * 1500;
                c.Title = c.Qty > 2 ? $"Bulk freight: {c.Qty} crates of {Freights[r.Int(0, Freights.Length - 1)]} to {where}, a hauler's load" : $"Freight: {(c.Qty == 1 ? "a crate" : "two crates")} of {Freights[r.Int(0, Freights.Length - 1)]} to {where}"; return true;
            }
            if (r.Chance(35)) { c.Kind = "pickup"; c.Pay = (int)(260 + km * 300 + r.Int(0, 150)); c.Limit = 1500 + km * 1800; c.Title = $"Pickup: collect a parcel at {where}, and bring it back"; return true; }
            c.Kind = "courier"; c.Pay = (int)(220 + km * 170 + r.Int(0, 120)); c.Limit = 1200 + km * 900; c.Title = $"Courier: a parcel to {where}"; return true;
        }
        return false;
    }
    /// <summary>Where a courier's door is: its city and its place on the city's plane; null for any other job.</summary>
    public (City city, double x, double z)? Door(Contract c)
    {
        if (c.Kind is not ("courier" or "pickup" or "freight") || !c.Site.StartsWith("addr:") || Sys.CityOf(c.To) is not { } city) return null; var f = c.Site.Split(':');
        return (city, double.Parse(f[1], CultureInfo.InvariantCulture), double.Parse(f[2], CultureInfo.InvariantCulture));
    }
    /// <summary>The address a courier's parcel goes to.</summary>
    public string AddressOf(Contract c) => Door(c) is var (city, x, z) ? $"{city.Address(x, z)}, {city.Name}" : "";
    /// <summary>How far and which way the door is from where a person is, if they are on its world.</summary>
    public string? Towards(Player p, Contract c)
    {
        if (Door(c) is not var (city, x, z) || GroundBody(p.Frame) != city.Body) return null; var n = Here(p, city.Body); var to = city.Dir(x, z); double m = (to - n).Length * city.Land.R;
        return m < 1000 ? $"{Math.Max(10, Math.Round(m / 10) * 10):0} m {Compass(BearingDeg(n, to))}" : $"{m / 1000:0.0} km {Compass(BearingDeg(n, to))}";
    }
    /// <summary>Where on a body a person is, as a direction from its centre in its axes.</summary>
    D3 Here(Player p, int body) { var (fp, _, fr, _) = FramePose(p.Frame); return BodyRot(body, BodyAt).Inv() * (fp + fr * p.Pos - BodyNow[body]).Norm(); }
    /// <summary>Once a second for somebody on the ground: a parcel carried to its door is delivered and paid for.</summary>
    void Courier(Player p, int body, D3 n)
    {
        foreach (var c in p.Jobs.ToList())
        {
            if (Door(c) is not var (city, x, z) || city.Body != body || (city.Dir(x, z) - n).Length * city.Land.R > CourierAt) continue;
            if (c.Kind == "freight")
            {   // a crate carried to the door in both hands is signed for; the job is paid when the last is
                if (p.Load is not { Big: "crate" }) continue; p.Load = null; c.Got++; Event("clunk", p.Id, 1);
                if (c.Got < c.Qty) { Tell(p, $"Crate signed for at {city.Address(x, z)}: {c.Qty - c.Got} more to come"); continue; }
                p.Jobs.Remove(c); p.Credits += c.Pay; Event("cash", p.Id, 1); Tell(p, $"Freight delivered to {city.Address(x, z)}: {c.Pay} cr paid"); Showed(p, "job"); Earned(p, c); Tidy(); continue;
            }
            if (c.Kind == "pickup") { if (c.Got == 0) { c.Got = 1; p.Give("parcel"); Tell(p, $"Parcel collected from {city.Address(x, z)}. Take it to {NameOf(c.To)}"); Event("clunk", p.Id, 1); } continue; }
            if (!p.Has("parcel")) continue;
            p.Give("parcel", -1); p.Jobs.Remove(c); p.Credits += c.Pay; Event("cash", p.Id, 1); Tell(p, $"Parcel delivered to {city.Address(x, z)}: {c.Pay} cr paid"); Showed(p, "job"); Earned(p, c); Tidy();
        }
    }
}
