namespace ColdBlack.Sim;

/// <summary>Something on a body's ground worth landing for: for now an outcrop of ore. A place is worked out from the body's seed like the ground itself, so a galaxy of bodies costs nothing until somebody comes near one; only what people change there (ore dug, machines left, what is charted) is stored.
/// Its id is a ground frame id (see World.Spot), so it is a frame people stand in, drill in and leave machines in like any rock cluster.</summary>
public sealed class Place
{
    public string Id = "", Kind = "", Name = ""; public int Body; public ulong Seed; /// <summary>Its direction from the body's centre, in the body's axes.</summary>
    public D3 N; public SiteDef Site = null!; internal StructureDef? Def;
}

public partial class World
{
    // ---- tuning
    /// <summary>Places lie in cells about this wide (m) on each body; this share of cells holds one.</summary>
    public const double PlaceCell = 9000, PlaceShare = 0.3;
    /// <summary>The share of places that are a ship that came down, and how uneven (m) the ground under one may be.</summary>
    public const double CrashShare = 0.22, CrashRough = 3.5;
    /// <summary>Ships lower than ScanHigh (m) over a body chart the places within ScanReach (m) of the ground under them.</summary>
    public const double ScanHigh = 30000, ScanReach = 12000;
    /// <summary>People within this of a place (m) are measured in its frame.</summary>
    public const double PlaceReach = 120;
    /// <summary>The set-down autopilot keeps this far (m) from the middle of a place.</summary>
    public const double PlaceKeep = 45;

    readonly Dictionary<(int, int, long, long), Place?> _cells = new(); readonly Dictionary<string, Place?> _places = new();
    static readonly (D3 n, D3 u, D3 v)[] Faces = { (D3.Right, D3.Up, new(0, 0, 1)), (-D3.Right, new(0, 0, 1), D3.Up), (D3.Up, new(0, 0, 1), D3.Right), (-D3.Up, D3.Right, new(0, 0, 1)), (new(0, 0, 1), D3.Right, D3.Up), (new(0, 0, -1), D3.Up, D3.Right) };
    static long Cells(Body b) => (long)Math.Ceiling(b.R * Math.PI / 2 / PlaceCell);

    /// <summary>The places on body i whose middles lie within reach (m) of the ground at direction n (body axes), nearest first.</summary>
    public List<Place> PlacesNear(int i, D3 n, double reach)
    {
        var l = new List<Place>(); var b = Sys.Bodies[i]; if (!b.Landable) return l; long cells = Cells(b); double pad = (reach * 1.5 / b.R + 1e-12) * 4 / Math.PI, far2 = reach * reach / (b.R * b.R);
        for (int f = 0; f < 6; f++)
        {
            var (fn, fu, fv) = Faces[f]; double z = n.Dot(fn); if (z < 0.5) continue; double a = Math.Atan(n.Dot(fu) / z) * 4 / Math.PI, c = Math.Atan(n.Dot(fv) / z) * 4 / Math.PI; if (Math.Abs(a) > 1 + pad || Math.Abs(c) > 1 + pad) continue;
            long Cell(double q) => Math.Clamp((long)Math.Floor((q + 1) / 2 * cells), 0, cells - 1);
            for (long x = Cell(a - pad); x <= Cell(a + pad); x++) for (long y = Cell(c - pad); y <= Cell(c + pad); y++) if (PlaceIn(i, f, x, y) is { } p && (p.N - n).LengthSq < far2 && !l.Contains(p)) l.Add(p);
        }
        l.Sort((p, q) => (p.N - n).LengthSq.CompareTo((q.N - n).LengthSq)); return l;
    }
    /// <summary>The place in one cell of a body, or null. The same on every machine.</summary>
    Place? PlaceIn(int i, int f, long x, long y)
    {
        if (_cells.TryGetValue((i, f, x, y), out var got)) return got; if (_cells.Count > 20000) _cells.Clear(); var b = Sys.Bodies[i]; var t = b.Land; long cells = Cells(b); var (fn, fu, fv) = Faces[f]; ulong h = Rng.Hash(Rng.Hash(Sys.Seed, (ulong)b.Seed), Rng.Hash((ulong)f, (ulong)x, (ulong)y)); var r = new Rng(h); Place? pl = null;
        bool crash = false; if (r.Unit() < PlaceShare) { crash = r.Unit() < CrashShare;
            for (int k = 0; k < 4 && pl == null; k++)
            {
                double ca = -1 + 2 * (x + r.Range(0.12, 0.88)) / cells, cb = -1 + 2 * (y + r.Range(0.12, 0.88)) / cells; var n = (fn + fu * Math.Tan(ca * Math.PI / 4) + fv * Math.Tan(cb * Math.PI / 4)).Norm(); double yaw = r.Range(-Math.PI, Math.PI);
                if (t.HasSea && t.Height(n, 50) < t.Sea + 6 || Math.Acos(Math.Clamp(t.Normal(n, 25, 2).Dot(n), -1, 1)) > 0.16) continue;   /* dry and fairly flat */
                var id = GroundId(i, n, yaw); var g = Spot(id); if (g == null) break; var q = new Rng(Rng.Hash(h, "name"));
                if (crash && Lying(g, StructureDef.WreckOf(id)) is { } lift) { id = Raised(id, lift); pl = new() { Id = id, Kind = "crash", Body = i, N = g.Origin.Norm(), Seed = h, Name = $"Derelict: {StarSystem.Lost[q.Int(0, StarSystem.Lost.Length - 1)]}" }; pl.Site = new() { Id = id, Name = pl.Name, Type = "Crash site", Def = "wreck", Body = i, Seed = h }; break; }
                pl = new() { Id = id, Kind = "outcrop", Body = i, N = g.Origin.Norm(), Seed = h }; pl.Name = $"Outcrop {StarSystem.Word(ref q)}-{q.Int(100, 999)}"; pl.Site = new() { Id = id, Name = pl.Name, Type = "Outcrop", Def = pl.Kind, Body = i, Seed = h };
            } }
        _cells[(i, f, x, y)] = pl; if (pl != null) _places[pl.Id] = pl; return pl;
    }
    /// <summary>The place a frame id names, or null if it names none.</summary>
    public Place? PlaceOf(string id)
    {
        if (!IsGround(id)) return null; if (_places.TryGetValue(id, out var p)) return p; if (Spot(id) is not { } g) return null; var n = g.Origin.Norm(); var b = Sys.Bodies[g.Body]; long cells = Cells(b); Place? hit = null;
        for (int f = 0; f < 6 && hit == null; f++) { var (fn, fu, fv) = Faces[f]; double z = n.Dot(fn); if (z < 0.5) continue; double a = Math.Atan(n.Dot(fu) / z) * 4 / Math.PI, c = Math.Atan(n.Dot(fv) / z) * 4 / Math.PI; if (Math.Abs(a) > 1 || Math.Abs(c) > 1) continue; long x = Math.Clamp((long)Math.Floor((a + 1) / 2 * cells), 0, cells - 1), y = Math.Clamp((long)Math.Floor((c + 1) / 2 * cells), 0, cells - 1); if (PlaceIn(g.Body, f, x, y) is { } q && q.Id == id) hit = q; }
        if (_places.Count > 20000) _places.Clear(); return _places[id] = hit;
    }
    /// <summary>What is laid out in a place's frame: its rocks and seams.</summary>
    public StructureDef PlaceDef(Place p) => p.Def ??= p.Kind == "crash" ? StructureDef.WreckOf(p.Id) : Outcrop(p);
    /// <summary>How near (m) people must come to a place to be in its frame.</summary>
    public double ReachOf(Place p) => p.Kind == "crash" ? PlaceDef(p).Envelope.Size.Length / 2 + 30 : PlaceReach;
    /// <summary>How high a wreck's own origin stands over a ground frame for its keel to lie half a metre into the lowest ground under it, or null if the ground under it is too uneven.</summary>
    double? Lying(GroundSpot g, StructureDef d)
    {
        var e = d.Envelope; double lo = double.MaxValue, hi = double.MinValue; for (int a = 0; a < 3; a++) for (int c = 0; c < 3; c++) { double y = LocalGround(g, e.Min.X + e.Size.X * a / 2, e.Min.Z + e.Size.Z * c / 2); lo = Math.Min(lo, y); hi = Math.Max(hi, y); }
        return hi - lo > CrashRough ? null : lo - 0.5 - e.Min.Y;
    }
    /// <summary>The places near a point in space: on the body whose ground is under it, within reach (m).</summary>
    public List<Place> PlacesAround(D3 at, double reach) { int i = Over(at); if (i < 0) return new(); return PlacesNear(i, BodyRot(i, BodyAt).Inv() * (at - BodyNow[i]).Norm(), reach); }

    /// <summary>Height of the ground (frame Y) under a point x, z of a ground frame, worked out in the body's axes, so it is the same at any time.</summary>
    double LocalGround(GroundSpot g, double x, double z) { var b = Sys.Bodies[g.Body]; var n = (g.Origin + g.Rot * new D3(x, 0, z)).Norm(); return (g.Rot.Inv() * (n * (b.R + b.Land.Height(n)) - g.Origin)).Y; }

    /// <summary>Two to five rocks of the body's bedrock standing out of the ground, with seams of ore on their sides within reach of somebody standing beside them. Which ores is set by the body.</summary>
    StructureDef Outcrop(Place pl)
    {
        var d = new StructureDef { Id = "outcrop" }; var g = Spot(pl.Id)!; var r = new Rng(Rng.Hash(pl.Seed, "outcrop")); var mix = new Rng(Rng.Hash((ulong)Sys.Bodies[pl.Body].Seed, "ores")); bool air = Sys.Bodies[pl.Body].SurfaceP > 0; double copper = air ? mix.Range(0.2, 0.35) : mix.Range(0.2, 0.5), rare = air ? mix.Range(0.4, 0.7) : mix.Range(0.06, 0.3);   /* water and weather laid down richer ore where there is air: worth the long way down */ double ext = 0; int n = (int)r.Int(2, 5);
        for (int i = 0; i < n; i++)
        {
            double R = i == 0 ? r.Range(5, 8.5) : r.Range(2.8, 6), a = r.Range(0, Math.Tau), at = i == 0 ? 0 : r.Range(9, 26); double x = Math.Cos(a) * at, z = Math.Sin(a) * at; if (d.Rocks.Any(k => new D3(k.Pos.X - x, 0, k.Pos.Z - z).Length < k.R + R * 0.6)) continue;
            int seed = (int)r.Int(0, 99999); double tall = new Rock(D3.Zero, R, seed).Surface(D3.Up); var rock = new Rock(new D3(x, LocalGround(g, x, z) - tall * r.Range(0.2, 0.4), z), R, seed);   /* its top stands 60 to 80% of its height out of the ground */ d.Rocks.Add(rock); ext = Math.Max(ext, at + R); int want = (int)r.Int(2, 4);
            for (int k = 0, got = 0; k < (i == 0 ? 90 : 30) && got < want; k++)
            {
                double az = r.Range(0, Math.Tau), want0 = r.Range(0.5, 1.5), sy = 0.3; D3 nd = D3.Up; for (int it = 0; it < 4; it++) { nd = new D3(Math.Cos(az) * Math.Sqrt(1 - sy * sy), sy, Math.Sin(az) * Math.Sqrt(1 - sy * sy)); var q = rock.Pos + nd * rock.Surface(nd); sy = Math.Clamp((LocalGround(g, q.X, q.Z) + want0 - rock.Pos.Y) / rock.Surface(nd), 0, 0.95); }   /* the height on its side within reach of somebody standing */
                var p = rock.Pos + nd * rock.Surface(nd); double up = p.Y - LocalGround(g, p.X, p.Z); if (up is < 0.3 or > 1.9 || rock.Seams.Any(s => (s - nd).Length * R < 5)) continue;
                double roll = r.Unit(); int kind = roll < rare ? 2 : roll < rare + copper ? 1 : 0; rock.Seam(nd); var o = rock.Normal(nd); d.Fixtures.Add(new($"ore{i}_{k}", Fx.Ore, kind, Box.At(rock.Pos + nd * rock.Surface(nd) + o * 0.25, 1.7, 1.7, 1.7), o, "", d.Rocks.Count - 1)); got++;
            }
        }
        d.Envelope = Box.At(D3.Zero, ext * 2, 20, ext * 2); return d;
    }
    /// <summary>The top of a rock (frame Y) over a point x, z of its frame, or null if the point is not over it.</summary>
    static double? RockTop(Rock k, double x, double z)
    {
        double dx = x - k.Pos.X, dz = z - k.Pos.Z, s2 = dx * dx + dz * dz; if (s2 >= k.R * k.R) return null; double y = k.R;
        for (int it = 0; it < 5; it++) { var q = new D3(dx, y, dz); double s = k.Surface(q / q.Length); if (s * s <= s2) return null; y = Math.Sqrt(s * s - s2); }
        return k.Pos.Y + y;
    }
    /// <summary>The highest rock top of a place under a point of its frame, or -infinity.</summary>
    double PlaceRocks(string frame, D3 l) { if (PlaceOf(frame) is not { } pl) return double.NegativeInfinity; double top = double.NegativeInfinity; foreach (var k in PlaceDef(pl).Rocks) if (RockTop(k, l.X, l.Z) is { } y) top = Math.Max(top, y); return top; }
    /// <summary>The middle of a place's rock that stands more than a step over somebody's feet at a point of the place's frame.</summary>
    D3? PlaceRockBy(Player p, D3 l) { if (PlaceOf(p.Frame) is not { } pl) return null; foreach (var k in PlaceDef(pl).Rocks) if (RockTop(k, l.X, l.Z) is { } y && y > p.Pos.Y + StepUp) return k.Pos; return null; }

    /// <summary>Once a second: ships low over a body chart the places round the ground under them, and say what they found.</summary>
    void ScanGround()
    {
        foreach (var s in Ships)
        {
            if (s.Destroyed || s.Dock != DockState.Free || !s.D("sensors").Powered) continue; int i = Over(s.Pos); if (i < 0) continue; var b = Sys.Bodies[i]; var w = s.Pos - BodyNow[i]; if (w.Length - b.R > ScanHigh) continue;
            foreach (var pl in PlacesNear(i, BodyRot(i, Now).Inv() * w.Norm(), ScanReach)) { if (!Charted.Add(pl.Id)) continue; _targets = null; if (Who(s.Owner) is { } own) foreach (var c in own.Jobs) if (c.Kind == "survey" && c.Qty > 0 && c.Site == Sys.Ref(b)) { c.Qty--; Tell(own, c.Qty > 0 ? $"Survey of {b.Name}: {c.Qty} more to chart" : $"Survey of {b.Name} complete. Hand it in at {NameOf(c.To)}"); } if (pl.Kind == "crash") { Say(s, $"Sensors: a ship down on the ground, {pl.Name[10..]}"); continue; } var o = Ores(pl.Id); Say(s, $"Sensors: {pl.Name}, " + string.Join(", ", o.Where(k => k.Value > 0).Select(k => $"{k.Value} {Items.Get(k.Key).Name.ToLower()}"))); }
        }
        // crash sites nobody has changed, with nobody near, are forgotten: they are the same when somebody comes back
        Wrecks.RemoveAll(k => IsGround(k.Id) && Pristine(k) && !People.Any(p => p.Frame == k.Id) && !Ships.Any(s => !s.Destroyed && (s.Pos - FramePose(k.Id).pos).LengthSq < 8000.0 * 8000));
    }
    /// <summary>Work on the ground for a station's contract board: the recorder of a ship down on a body a bought ship can land on, or charting a body's ground. False if none was found.</summary>
    bool GroundJob(SiteDef st, Rng r, Contract c)
    {
        var bodies = Sys.Bodies.Where(b => b.Landable && b.SurfaceG <= HullDef.Pelican.Lifts).ToList(); if (bodies.Count == 0) return false; var b = r.Pick(bodies); double heavy = GroundPay(b);
        if (r.Chance(55))
        {
            var dir = new D3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)).Norm(); if (PlacesNear(b.Id, dir, 90000).FirstOrDefault(x => x.Kind == "crash") is not { } pl) return false;
            c.Kind = "salvage"; c.Site = pl.Id; c.To = st.Id; c.Pay = (int)(r.Int(40, 70) * 100 * heavy); c.Title = $"Recover the flight recorder from {pl.Name[10..]}, down on {b.Name}"; return true;
        }
        c.Kind = "survey"; c.Site = Sys.Ref(b); c.To = st.Id; c.Qty = (int)r.Int(4, 9); c.Pay = (int)((900 + c.Qty * r.Int(3, 5) * 100) * heavy); c.Title = $"Chart {c.Qty} places on the ground of {b.Name}"; return true;
    }
    /// <summary>How much more work on a body's ground pays than on a light airless moon: more where only a bigger hull lands, and several times over where there is air, since going down through it and climbing back out takes most of an hour.</summary>
    public static double GroundPay(Body b) => (b.SurfaceG > HullDef.Kestrel.Lifts ? 1.5 : 1) * (b.SurfaceG > HullDef.Merlin.Lifts ? 1.4 : 1) * (b.SurfaceP > 0 ? 3.5 + 1.5 * Math.Min(1, b.SurfaceP / 101325) : 1);
    /// <summary>Whether nobody has changed anything in a wreck yet.</summary>
    bool Pristine(WreckState k) { if (k.Touched > 0 || k.Cut.Count > 0 || k.RecorderTaken || k.VaultOpen || k.VentedAt > 0) return false; var o = NewWreck(PlaceOf(k.Id)?.Site ?? new SiteDef { Id = k.Id }); return k.Loot.Sum(l => l.Value.Values.Sum()) == o.Loot.Sum(l => l.Value.Values.Sum()); }
    /// <summary>Charted places, as targets.</summary>
    IEnumerable<(string, string, string)> PlaceTargets() { foreach (var id in Charted) if (IsGround(id) && PlaceOf(id) is { } p) yield return (p.Id, p.Name, p.Site.Type); }
}
