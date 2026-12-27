namespace ColdBlack.Sim;

public partial class StructureDef
{
    /// <summary>A rich seam picked up at a stop: one rock of a size to work alone, seamed thick with copper and rare earth, and a few small ones broken off it. Smaller than a cluster, richer to the rock.</summary>
    public static StructureDef Seam(ulong seed)
    {
        var d = new StructureDef { Id = "field" }; var r = new Rng(Rng.Hash(seed, "seam")); double ext = 0; int rocks = (int)r.Int(2, 4);
        for (int i = 0; i < rocks; i++)
        {
            var dir = new D3(r.Range(-1, 1), r.Range(-0.5, 0.5), r.Range(-1, 1)); dir = dir.Length < 0.2 ? D3.Right : dir.Norm(); double R = i == 0 ? r.Range(16, 26) : r.Range(5, 11); var p = i == 0 ? D3.Zero : dir * r.Range(45, 110);
            var rock = new Rock(p, R, (int)r.Int(0, 99999)); d.Rocks.Add(rock); ext = Math.Max(ext, p.Length + R); int n = i == 0 ? (int)r.Int(6, 9) : (int)r.Int(1, 3);
            for (int k = 0; k < n * 3 && rock.Seams.Count < n; k++)
            {
                var nd = new D3(r.Range(-1, 1), r.Range(-1, 1), r.Range(-1, 1)); if (nd.Length < 0.2) continue; nd = nd.Norm(); if (rock.Seams.Any(s => (s - nd).Length * R < 5)) continue;
                int kind = r.Chance(45) ? 2 : r.Chance(60) ? 1 : 0; rock.Seam(nd); var o = rock.Normal(nd); d.Fixtures.Add(new($"ore{i}_{k}", Fx.Ore, kind, Box.At(p + nd * rock.Surface(nd) + o * 0.25, 1.7, 1.7, 1.7), o, "", i));
            }
        }
        d.Envelope = Box.At(D3.Zero, ext * 2, ext * 2, ext * 2); return d;
    }
    /// <summary>A place with nothing built at it, only what drifts there: a cargo pod's crates, a probe, a ship in distress. Its frame reaches as far as the box.</summary>
    public static StructureDef Loose(string kind, double size) => new() { Id = kind, Envelope = Box.At(D3.Zero, size, size, size) };
}

public partial class World
{
    /// <summary>The type of site a rich seam is.</summary>
    public const string FindSeam = "Rich seam";
    /// <summary>Owner of a ship in distress: this, then the find's address. Her crew keep her; nobody else flies her.</summary>
    public const string Sos = "sos:";
    public static bool Distressed(Ship s) => s.Owner.StartsWith(Sos);
    static readonly string[] SosNames = { "Halfway House", "Mended Twice", "Short Straw", "Due Diligence", "Wide Berth", "Spare Change", "Fair Wind", "Borrowed Time", "Odd Jobs", "Steady Hand", "Late Start", "Small Hours", "Second Wind", "Near Enough" };
    static readonly string[] Probes = { "Lantern", "Tally", "Plumb", "Sounding", "Fathom", "Reckoner" };
    /// <summary>What can be short aboard a ship in trouble: fuel, air, a part from her hold (with the item), or her drive gone so only taking her crew off will do.</summary>
    static readonly string[] Parts = { "machine", "patch", "cable", "sealant" };

    /// <summary>Whether a find in the system being worked on already bears the name.</summary>
    bool FindNamed(string name) => Finds.Any(f => f.Site.Name == name && SysOf(f.Id) == Sys.Id);
    /// <summary>Names a find and sets what it holds, from its own dice: after its system, unique there among its sites and finds, so unique in the galaxy.</summary>
    void Dress(Find f, ref Rng r)
    {
        var x = f.Site; string lost = r.Pick(Naming.Lost); StarSystem.Word(ref r); var law = Sys.Sites.Where(y => y.Def == "station" && y.Faction != "" && Civ.Of(y.Faction).Lawful).ToList();
        if (f.Kind == "beacon" && !Sys.Sites.Any(y => y.Def == "station") && r.Chance(35)) { f.Kind = "wreck"; f.Old = true; }   /* out where nobody passes, a call can go unanswered too long */
        switch (f.Kind)
        {
            case "beacon":
                {
                    f.Faction = law.Count > 0 ? r.Pick(law).Faction : ""; int roll = (int)r.Int(0, 99); string name = r.Pick(SosNames); x.Name = Sys.Fresh($"Distress: {name}, {Sys.Name}", f.Id, FindNamed); x.Type = "Distress beacon"; x.Def = "beacon"; f.Ship = name;
                    if (roll < 40) { f.Need = "fuel"; f.Qty = (int)r.Int(15, 35); f.Pay = 220 + f.Qty * FuelPrice * 3; }
                    else if (roll < 58) { f.Need = "air"; f.Qty = (int)r.Int(6, 15) * 10; f.Pay = 250 + f.Qty * 3; }
                    else if (roll < 85) { f.Need = r.Pick(Parts); f.Qty = (int)r.Int(1, f.Need == "machine" ? 2 : 3); f.Pay = 200 + Items.Get(f.Need).Price * f.Qty * 2; }
                    else { f.Need = "evac"; f.Qty = (int)r.Int(2, 4); f.Pay = 350 + f.Qty * 150; }
                    break;
                }
            case "wreck": x.Name = Sys.Wreck(f.Old ? "Old beacon" : "Derelict", Array.IndexOf(Naming.Lost, lost), f.Id, FindNamed); x.Type = f.Old ? "Old distress beacon" : "Drifting wreck"; x.Def = "wreck"; break;
            case "pod": x.Name = Sys.Numbered($"Cargo pod {Sys.Name}", r.Int(10, 99), f.Id, FindNamed); x.Type = "Cargo pod"; x.Def = "pod"; break;
            case "seam": x.Name = Sys.Numbered($"Rich seam {Sys.Name}", r.Int(10, 99), f.Id, FindNamed); x.Type = FindSeam; x.Def = "field"; break;
            default: f.Kind = "cache"; x.Name = Sys.Fresh($"Lost probe {r.Pick(Probes)} {r.Int(2, 19)}, {Sys.Name}", f.Id, FindNamed); x.Type = "Data cache"; x.Def = "cache"; break;
        }
    }
    /// <summary>What lies at a find once it is placed: the ship in distress, a pod's crates (some contraband here, some with an owner's mark), a probe's core.</summary>
    void Stock(Find f, ref Rng r)
    {
        var (at, v) = SiteNow[f.Id]; var sr = SiteRot(f.Site);
        if (f.Kind == "beacon")
        {
            var hull = r.Chance(45) ? "kestrel" : r.Chance(65) ? "merlin" : "pelican"; var b = Ship.New($"ship{_nextShip++}", f.Ship, hull); foreach (var x in b.Faults.ToList()) b.Repair(x); foreach (var x in b.Breakers) x.Closed = true;
            b.Owner = Sos + f.Id; b.SysId = f.Sys; b.Pos = at; b.Rot = (sr * Quat.Axis(D3.Up, r.Range(-3, 3))).Norm(); b.Vel = b.RefVel = v; b.Fuel = f.Need == "fuel" ? 0 : b.FuelMax * r.Range(0.1, 0.4); b.Air = f.Need == "air" ? b.AirMax * 0.04 : b.AirMax * 0.6; b.Water = b.WaterMax * 0.5; b.Battery = b.BatteryMax * 0.4;
            b.Note(Now, f.Need == "evac" ? "Drive burned out. Distress call sent" : $"Short of {NeedName(f)}. Distress call sent"); b.Grid.Fix(b.Cargo, HoldSlots); Ships.Add(b); f.Ship = b.Id; return;
        }
        if (f.Kind == "pod")
        {
            var law = Sys.Sites.Where(y => y.Def == "station" && y.Ground == "" && y.Faction != "" && Civ.Of(y.Faction).Lawful).ToList(); var banned = law.SelectMany(y => Civ.Of(y.Faction).Law.Contraband.Select(c => c.good)).Where(Items.Has).Distinct().ToList();
            string good; string mark = ""; if (banned.Count > 0 && r.Chance(30)) good = r.Pick(banned);   /* a smuggler's load, let go before customs saw it */
            else { good = r.Pick(new[] { "steel", "wire", "polymer", "chem", "textile", "electronics", "machine", "organics", "ration" }); if (law.Count > 0 && r.Chance(60)) mark = r.Pick(law).Id; }
            int crates = (int)r.Int(2, 4), each = Math.Max(1, (int)(12 / Items.Get(good).Bulk));
            for (int i = 0; i < crates; i++) Lay(new Drop { Id = _nextDrop++, Frame = f.Id, Big = "crate", Items = new() { [good] = each }, Mark = mark, Pos = new D3(r.Range(-2.5, 2.5), r.Range(-1.5, 1.5), r.Range(-2.5, 2.5)), Turn = r.Range(-3, 3), Expires = f.Ends + 600 });
            f.Need = good; f.Qty = crates * each; return;
        }
        if (f.Kind == "cache") Lay(new Drop { Id = _nextDrop++, Frame = f.Id, Big = "avionics", Items = new() { ["avionics"] = 1 }, Pos = D3.Zero, Turn = r.Range(-3, 3), Expires = f.Ends + 600 });
    }
    /// <summary>What a ship in distress is short of, in words.</summary>
    static string NeedName(Find f) => f.Need switch { "fuel" => $"{f.Qty} units of fuel", "air" => $"{f.Qty} units of air", "evac" => "a way off her", _ => $"{f.Qty} {Items.Get(f.Need).Name.ToLower()}" };

    /// <summary>What is laid out at a find with nothing built at it.</summary>
    StructureDef FindDef(SiteDef s) => Fields.TryGetValue(s.Id, out var d) ? d : Fields[s.Id] = s.Def switch { "pod" => StructureDef.Loose("pod", 10), "cache" => StructureDef.Loose("cache", 6), _ => StructureDef.Loose("beacon", 4) };
    /// <summary>A wreck picked up at a stop is somebody else's leavings: two of its machines already cut out, its plating half stripped, its vault and spares crates bare, and less in the rest.</summary>
    void Gleaned(WreckState k, SiteDef s)
    {
        var r = new Rng(Rng.Hash(s.Seed, "picked")); k.Loot["box2"] = new(); k.Loot["box3"] = new(); k.Loot["box4"] = new(); foreach (var (box, l) in k.Loot) foreach (var g in l.Keys.ToList()) l[g] = Math.Max(1, l[g] / 2);
        var d = StructureDef.WreckOf(s.Id); var gone = Enumerable.Range(0, d.Parts.Count).OrderBy(_ => r.Next()).Take(2).ToList(); foreach (var j in gone) k.Cut["part" + j] = 15 | Isolated | Gone;
        foreach (var x in d.Fixtures.Where(x => x.Kind == Fx.Strip)) if (r.Chance(50)) k.Cut[x.Id] = 9;   /* stripped bare: more than any strip holds */
    }
}
