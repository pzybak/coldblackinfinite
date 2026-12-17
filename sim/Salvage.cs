namespace ColdBlack.Sim;

/// <summary>Taking wrecks apart. Plate, cable and lagging come off in pieces. Machinery sits in four clamps, and is live until somebody finds its isolator.</summary>
public partial class StructureDef
{
    /// <summary>What the machines in this wreck are, as items: the fixture "part0" is Parts[0].</summary>
    public List<string> Parts = new();
    public const int Plate = 0, Loom = 1, Lagging = 2, Boards = 3; public const double StripSize = 0.9;
    static readonly string[] StripNames = { "Hull plating", "Cable loom", "Pipe lagging", "Circuit boards" };
    int _strips;
    /// <summary>Something to strip, flat against a wall at (x, y, z), facing into the room.</summary>
    void Strip(int kind, double x, double y, double z, D3 face, int room) { double w = StripSize / 2, t = 0.13; var c = new D3(x, y, z) + face * t; var h = new D3(face.X != 0 ? t : w, face.Y != 0 ? t : w, face.Z != 0 ? t : w); Prop("strip" + _strips++, Fx.Strip, new(c - h, c + h), face, StripNames[kind], room, kind, false); }
    /// <summary>A machine to cut out: its box, the way its front faces, and where its isolator is, if it has one.</summary>
    void Machine(string item, double x0, double x1, double y0, double y1, double z0, double z1, D3 face, int room, D3? iso = null, D3? isoFace = null)
    {
        int j = Parts.Count; Parts.Add(item); var b = Box.Of(x0, x1, y0, y1, z0, z1); Prop("part" + j, Fx.Part, b, face, Items.Get(item).Name, room, j, false); var side = face.X != 0 ? new D3(0, 0, 1) : new D3(1, 0, 0); var c = b.Center; double w = (face.X != 0 ? b.Size.Z : b.Size.X) / 2 - 0.02, h = b.Size.Y / 2 - 0.1, f = (face.X != 0 ? b.Size.X : b.Size.Z) / 2 - 0.02;
        for (int k = 0; k < 4; k++) { var at = c + side * (w * (k % 2 == 0 ? -1 : 1)) + new D3(0, h * (k < 2 ? 1 : -1), 0) + face * f; Prop($"clamp{j}_{k}", Fx.Clamp, Box.At(at, 0.22, 0.22, 0.22), face, "Clamp", room, j * 4 + k, false); }
        if (iso is { } q) Prop("iso" + j, Fx.Isolator, Box.At(q, 0.3, 0.36, 0.3), isoFace ?? face, item switch { "capacitor" => "Bus isolator", "pump" => "Coolant valve", _ => "Propellant valve" }, room, j, false);
    }
}

public partial class World
{
    static readonly (string item, string each)[] Stripped = { ("scrap", "steel"), ("wire", "wire"), ("polymer", "polymer"), ("electronics", "electronics") };
    const int Isolated = 16, Gone = 32;
    public WreckState? WreckAt(string id) { foreach (var w in Wrecks) if (w.Id == id) return w; if (IsGround(id) && PlaceOf(id) is { Kind: "crash" } pl) { var k = NewWreck(pl.Site); Wrecks.Add(k); return k; } return null; }   /* a crash site's state is made the first time anybody asks, and is the same everywhere until somebody changes it */
    /// <summary>Pieces in a thing to strip: different in every wreck, the same each time you look.</summary>
    public int StripMax(string site, Fixture f) => (f.Idx == StructureDef.Boards ? 1 : 3) + (int)(Rng.Hash((Site(site) ?? PlaceOf(site)!.Site).Seed, f.Id) % (f.Idx == StructureDef.Boards ? 2UL : 4UL));
    public int StripLeft(string site, Fixture f) => Math.Max(0, StripMax(site, f) - (WreckAt(site)?.Cut.GetValueOrDefault(f.Id) ?? 0));
    public int PartBits(string site, int j) => WreckAt(site)?.Cut.GetValueOrDefault("part" + j) ?? 0;
    public bool PartGone(string site, int j) => (PartBits(site, j) & Gone) != 0; public bool ClampCut(string site, int j, int k) => (PartBits(site, j) & 1 << k) != 0; public bool IsolatorShut(string site, int j) => (PartBits(site, j) & Isolated) != 0;
    static int ClampsLeft(int bits) => 4 - System.Numerics.BitOperations.PopCount((uint)bits & 15);

    Aim? DescribeSalvage(Player p, string key, string site, Fixture x)
    {
        bool torch = p.InHand == "torch"; int bits = x.Kind is Fx.Clamp ? PartBits(site, x.Idx / 4) : PartBits(site, x.Idx);
        switch (x.Kind)
        {
            case Fx.Strip: return new(key, $"{x.Name}  {StripLeft(site, x)} left", torch ? "cut" : "", torch ? 2.6 / p.Arms : 0, torch ? "" : Want(p, "torch"), true, true);
            case Fx.Clamp: { var d = FrameDef(site); bool live = (bits & Isolated) == 0 && d.Fixtures.Any(f => f.Id == "iso" + x.Idx / 4); return new(key, $"{d.Fix("part" + x.Idx / 4).Name} clamp", torch ? "cut" : "", torch ? 2.4 / p.Arms : 0, !torch ? Want(p, "torch") : live ? Live(d.Parts[x.Idx / 4]) : "", Tool: true); }
            case Fx.Isolator: { bool shut = (bits & Isolated) != 0; return new(key, $"{x.Name}  {(shut ? "shut" : "open")}", shut ? "" : "shut off", 1, ""); }
            case Fx.Part: { int left = ClampsLeft(bits); return new(key, x.Name, left == 0 ? "pull free" : "", 1.2, left > 0 ? $"held by {left} clamp{(left == 1 ? "" : "s")}" : ""); }
        }
        return null;
    }
    static string Live(string item) => item switch { "capacitor" => "still charged. Find its isolator first", "pump" => "still under pressure. Find its valve first", _ => "fuel still in the lines. Find its valve first" };
    void DoSalvage(Player p, string site, Fixture x)
    {
        if (WreckAt(site) is not { } w) return; if (w.Touched == 0) w.Touched = Now; int j = x.Kind == Fx.Clamp ? x.Idx / 4 : x.Idx; var key = "part" + j; int bits = w.Cut.GetValueOrDefault(key);
        switch (x.Kind)
        {
            case Fx.Strip: { if (!p.Has("torch") || StripLeft(site, x) < 1) return; int n = w.Cut.GetValueOrDefault(x.Id); var id = n % 3 == 2 ? Stripped[x.Idx].each : Stripped[x.Idx].item; if (!p.Fits(id)) { Tell(p, "Your pack is full. Stow what you have in your hold"); p.HoldDone = true; return; } w.Cut[x.Id] = n + 1; p.Give(id); Event("pick", p.Id, 0.6); Showed(p, "salvage"); break; }
            case Fx.Isolator: w.Cut[key] = bits | Isolated; Event("clunk", p.Id, 0.8); break;
            case Fx.Clamp:
                {
                    if (!p.Has("torch") || (bits & 1 << x.Idx % 4) != 0) return; var d = FrameDef(site); w.Cut[key] = bits | 1 << x.Idx % 4; Event("clunk", p.Id, 0.6); if ((bits & Isolated) != 0 || d.Fixtures.All(f => f.Id != "iso" + j)) break;
                    w.Cut[key] |= Isolated; var (what, harm) = d.Parts[j] switch { "capacitor" => ("a capacitor bank", 46), "pump" => ("boiling coolant", 34), _ => ("burning propellant", 40) }; Event("burst", site, j, d.Parts[j]);   // it lets go all at once, and is safe after that
                    foreach (var q in Players) if (q.Frame == site && (q.Pos - x.Box.Center).Length is var r && r < 3) { double k = q == p ? 1 : 1 - r / 3; Hurt(q, "arml", harm * k, what); Hurt(q, "armr", harm * k, what); Hurt(q, "torso", harm * 0.4 * k, what); if (q.SuitOn) q.SuitHull = Math.Max(0, q.SuitHull - harm * 0.5 * k); var away = q.Pos - x.Box.Center; if (!q.Walking && away.Length > 0.1) q.Vel += away.Norm() * (2.5 * k); }
                    Tell(p, $"It was still live. You were caught by {what}"); break;
                }
            case Fx.Part: if (ClampsLeft(bits) > 0 || (bits & Gone) != 0 || p.Load != null) return; w.Cut[key] = bits | Gone; var item = FrameDef(site).Parts[j]; p.Load = new() { Big = item, Items = new() { [item] = 1 } }; Tell(p, $"{Items.Get(item).Name} in hand. Take it to your hold, or press {{key:alt}} to put it down"); Event("pick", p.Id, 1); break;
        }
    }
    /// <summary>True once there is nothing left in a wreck worth coming for, or it was opened up long ago.</summary>
    bool Picked(WreckState w) => w.Touched > 0 && Now - w.Touched > 72 * 3600 || w.RecorderTaken && w.Loot.Values.All(l => l.Count == 0) && FrameDef(w.Id).Parts.Select((_, j) => j).All(j => PartGone(w.Id, j));
}
