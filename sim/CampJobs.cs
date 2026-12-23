namespace ColdBlack.Sim;

/// <summary>Work a camp posts on its own board and that is done on its own ground, without going back up: staking claims and digging assay samples at outcrops round it, and recovering the recorder of a ship down nearby.
/// Also the charting of places by people on the ground, which a rover's scanner does over a few kilometres.</summary>
public partial class World
{
    /// <summary>Camp work lies between these distances (m) from the camp.</summary>
    public const double CampNear = 2000, CampFar = 30000;
    /// <summary>How far (m) a rover's scanner charts places round it, and somebody on foot.</summary>
    public const double RoverScan = 2500, FootScan = 150;

    /// <summary>Work round a camp for its board, if there is any to be had: a place within CampFar of it, not already on the board. False if none was found.</summary>
    bool CampJob(SiteDef camp, Rng r, Contract c)
    {
        if (Spot(camp.Ground) is not { } g) return false; var b = Sys.Bodies[g.Body]; var n = g.Origin.Norm(); var board = Econ.St(camp.Id).Board; double Km(Place pl) => (pl.N - n).Length * b.R / 1000;
        var near = PlacesNear(g.Body, n, CampFar).Where(pl => Km(pl) * 1000 > CampNear && !board.Any(x => x.Site == pl.Id) && !Players.Any(p => p.Jobs.Any(x => x.Site == pl.Id))).ToList(); if (near.Count == 0) return false;
        var crash = near.Where(pl => pl.Kind == "crash").ToList(); var rock = near.Where(pl => pl.Kind == "outcrop").ToList(); int roll = (int)r.Int(0, 99); c.To = camp.Id;
        if (crash.Count > 0 && (roll < 30 || rock.Count == 0))
        {
            var pl = r.Pick(crash); double km = Km(pl); c.Kind = "salvage"; c.Site = pl.Id; c.Pay = (int)(1500 + km * 70 + r.Int(0, 300)); c.Title = $"Recover the flight recorder from {pl.Name[10..]}, {km:0} km {Bearing(camp, pl)} of camp"; return true;
        }
        if (rock.Count == 0) return false;
        { var pl = r.Pick(rock); double km = Km(pl); var ores = Ores(pl.Id).Where(o => o.Value >= 3).ToList();
            if (roll < 70 && ores.Count > 0)
            {
                var (ore, have) = r.Pick(ores); c.Kind = "assay"; c.Site = pl.Id; c.Good = ore; c.Qty = (int)Math.Min(r.Int(3, 6), have); c.Pay = (int)(600 + km * 60 + c.Qty * Items.Get(ore).Price * 2 + r.Int(0, 200)); c.Title = $"Assay: dig {c.Qty}x {Items.Get(ore).Name.ToLower()} at {pl.Name}, {km:0} km {Bearing(camp, pl)} of camp"; return true;
            }
            c.Kind = "stake"; c.Site = pl.Id; c.Qty = 1; c.Pay = (int)(400 + km * 60 + r.Int(0, 200)); c.Title = $"Stake a claim at {pl.Name}, {km:0} km {Bearing(camp, pl)} of camp"; return true; }
    }
    /// <summary>Which way a place lies from a camp, as a compass point.</summary>
    string Bearing(SiteDef camp, Place pl) => Compass(BearingDeg(Spot(camp.Ground)!.Origin.Norm(), pl.N));
    /// <summary>The bearing (degrees from north, clockwise) from one point on a body to another, both as directions from its centre in its axes.</summary>
    public static double BearingDeg(D3 from, D3 to)
    {
        var north = D3.Up - from * from.Y; if (north.Length < 1e-6) north = D3.Forward - from * from.Dot(D3.Forward); north = north.Norm(); var east = north.Cross(from).Norm(); var d = to - from * to.Dot(from);
        double a = DMath.Atan2(d.Dot(east), d.Dot(north)) * 180 / Math.PI; return a < 0 ? a + 360 : a;
    }
    public static string Compass(double deg) => new[] { "north", "north-east", "east", "south-east", "south", "south-west", "west", "north-west" }[(int)Math.Round(deg / 45) % 8];

    /// <summary>A seam dug at a place: counts towards an assay of it.</summary>
    void Sampled(Player p, string place, string ore)
    {
        foreach (var c in p.Jobs) if (c.Kind == "assay" && c.Site == place && c.Good == ore && c.Got < c.Qty) { c.Got++; Tell(p, c.Got < c.Qty ? $"Assay sample {c.Got} of {c.Qty}" : $"Assay samples complete. Take them to {NameOf(c.To)}"); return; }
    }
    /// <summary>Once a second: claims staked by people on foot at them, and places charted by people on the ground near them.</summary>
    void GroundWork()
    {
        foreach (var p in People)
        {
            Enter(SysOf(p)); if (p.Dead || GroundBody(p.Frame) is var i && i < 0 || RoomOf(p).ship != null) continue;
            if (p.Walking && p.Rides == "") foreach (var c in p.Jobs) if (c.Kind == "stake" && c.Qty > 0 && c.Site == p.Frame) { c.Qty = 0; Tell(p, $"Claim marker set at {NameOf(c.Site)}. Report to {NameOf(c.To)}"); Event("clunk", p.Id, 1); }
            var (fp, _, fr, _) = FramePose(p.Frame); var w = fp + fr * p.Pos - BodyNow[i]; var n = BodyRot(i, BodyAt).Inv() * w.Norm(); Courier(p, i, n);
            foreach (var pl in PlacesNear(i, n, p.Rides != "" ? RoverScan : FootScan)) if (!Charted.Contains(pl.Id)) Chart(pl, p, t => Tell(p, (p.Rides != "" ? "Rover scanner: " : "") + t));
        }
    }
    /// <summary>A place newly charted: it counts towards the survey of its body that whoever found it is doing, and they are told what is there.</summary>
    void Chart(Place pl, Player? own, Action<string> say)
    {
        if (!Charted.Add(pl.Id)) return; _targets = null; var b = Sys.Bodies[pl.Body];
        if (own != null) foreach (var c in own.Jobs) if (c.Kind == "survey" && c.Qty > 0 && c.Site == Sys.Ref(b)) { c.Qty--; Tell(own, c.Qty > 0 ? $"Survey of {b.Name}: {c.Qty} more to chart" : $"Survey of {b.Name} complete. Hand it in at {NameOf(c.To)}"); }
        if (pl.Kind == "crash") { say($"a ship down on the ground, {pl.Name[10..]}"); return; } var o = Ores(pl.Id); say($"{pl.Name}, " + string.Join(", ", o.Where(k => k.Value > 0).Select(k => $"{k.Value} {Items.Get(k.Key).Name.ToLower()}")));
    }
}
