namespace ColdBlack.Sim;

/// <summary>Debug mode: puts a player straight into a situation worth trying, with everything it needs. `test NAME` in the console, or the Playtest page.</summary>
public partial class World
{
    public record Playtest(string Id, string Title, string Look);
    public static readonly Playtest[] Playtests =
    {
        new("warren", "The Warren", "Docked, with money to spend. Find the noodle bar, the dentist and the bunkhouse, then get back to your ship. Do you get lost? Does the picture stutter anywhere?"),
        new("drill", "Hand drill", "In front of a seam with the drill in hand. Hold {key:fire}. Is digging by hand satisfying, and is it too quick or too slow?"),
        new("extractor", "Setting up an extractor", "Extractor in your hands, power cell in your pack. {key:fire} uses what you hold: anchor it on the seam, then fit the cell. Is it clear what to do?"),
        new("harvest", "Emptying an extractor", "One of yours has been running for hours. Empty the canisters into your pack and stow the ore in your ship. A full rack is about two trips: are they worth it?"),
        new("salvage", "Cutting a machine loose", "At a live machine in a wreck, torch in hand. Do you notice the isolator before something bursts? Are the cutting times right?"),
        new("carry", "Big things through airlocks", "Aboard, beside a wreck, with big machines in the hold. Carry one outside and bring it back in. Does it catch on anything?"),
        new("loan", "The last of the debt", "In the credit office, two terms short and with the money to pay. Pay it off, read the title and name your ship, then go and look at her side. Does it feel like an ending and a beginning?"),
        new("sell", "What it all sells for", "Docked with ore and salvage in the hold. Do the prices feel right for the work?"),
        new("dock", "Flying in by hand", "In the seat, 12 km out and moving. Ask for clearance and dock without the autopilot. In a shared game: does the ship answer at once?"),
        new("fight", "People in a wreck", "Outside the second wreck with a pistol, a medkit and spare rounds. Two or three people live inside and will not talk. Get in, deal with them and take what they had. Is it over quickly? Does a hit feel serious? Behind their soft airlock there is air: do shots sound different in there, and what happens if you take a torch to it?"),
        new("moon", "Down to a moon", "In the seat, in a low orbit 40 km over the first moon you can land on, with flight assist off so the orbit holds. Switch assist on ({key:assist}) and she stops over the ground, or press {key:landauto} and she lands herself; then go down on thrusters, skim the craters, and try hitting a crater wall. Is the descent the right length? Does the ground look right at every height, with no seams or popping?"),
        new("landed", "Down on a moon", "In the seat, already set down on the first moon you can land on. Stand up, suit up, cycle the airlock and step out: walk away from her and look back, try the long, slow jumps, climb the ladder under the airlock and come back aboard. Then lift off with {key:up}, fly a little way, and set her down again by hand or with {key:landauto}. Does walking on the ground feel right? Is the touchdown gentle when it should be?"),
        new("outpost", "A camp on a moon", "In the seat, three kilometres out from a mining camp on a moon and a kilometre up, with the camp as the target. Press {key:dockauto} and the autopilot asks for a bay and brings you down onto a pad on the hangar roof, or fly it in yourself. Walk through the ready room to the mess: sell ore at the camp store, take work from the board. Does it feel like a place people work? Is the way down onto the roof clear?"),
        new("outcrop", "Ore on the ground", "In the seat, 1.5 km over the first moon you can land on, with a drill, an extractor and a cell aboard. Fly low and watch the sensors chart outcrops. Open the map with {key:map}, pick one from the list beside it, choose Set course, close the map and press {key:landauto}: she flies there and sets down beside it. Walk over, drill a seam, anchor the extractor. Are outcrops easy to find? Is it worth the trip?"),
        new("air", "Down through the air", "In a Pelican where supercruise ends, over a world with air. Fly her down nose first, or press {key:landauto} to be set down. Does the air feel like air: the slowing, the roar, the light? Is it too long?"),
        new("ashore", "On a world with air", "Set down by daylight in a Pelican. Look at the sky, then go out and walk. Do the ground, the haze and the wind look and sound right? Watch the frame rate."),
        new("base", "A base on a moon", "Set down on the first moon you can land on in a Pelican, standing in her hold with the kits for a base: a core, a battery bank, a solar array, a cell charger, a hab and air tanks, with industrial cells, air bottles and an extractor. Take each kit out from the hold's screen and set it down outside: does the ghost show plainly where it will go, and why not when it cannot? Charge a battery by hand, fill the air tanks from the bottles, go into the hab through its lock and take your suit off, read the core's console, anchor the extractor on an outcrop within 30 m of the base and see it run with no cell. Pack a module up again."),
        new("base2", "A base that runs itself", "Stand by an established base on an outcrop of the first moon you can land on, your Pelican set down nearby: a core, battery banks, solar arrays, a reactor, a hab with air, an extractor on the seam with an ore silo's conveyor to it, a refinery, a landing pad and a maintenance drone, all running and some of it worn. Read the core's console, follow the ore from the extractor to the silo and the refinery's bin, watch the drone fly out to mend, go into the hab, wait out a freight call (sleep in the bunk). Does it read as a base that looks after itself, and is it plain what each part does?"),
        new("vehicles", "Rover, bike and hauler", "Set down on the first moon you can land on in a Pelican, standing in her hold with a rover, a bike and a hauler in it. Take each out from the hold's screen and drive it: does each feel its own, the bike quick and light, the hauler slow and heavy? In a shared game, ride beside somebody in the rover. Load them back."),
        new("freight", "Bulk freight in a city", "In the hold of a Pelican docked at a city port, with a hauler and a bulk freight job of crates aboard. Take the hauler out (it is set down outside the bay's gate), load the crates with its tail lift (the second use key at its side), drive to the address and carry them to the door. Can you find the way from the cab? Are the streets wide enough?"),
        new("hire", "A rover for hire", "At a city port's berth desk with money to spend. Hire a rover, find it outside the gates and drive the streets. Hand it in at the desk when you are done: is the price fair?"),
        new("combat", "A target drone", "In the seat, well out from the station, with cannon and rockets forward, a turret on her back, a light shield and ammunition in the hold. A target drone drifts 1.2 km ahead behind its own shield, and its turret shoots back, badly. {key:guns} fires the cannon along the sight, {key:rockets} the rockets, {key:lock} locks the drone for the turret and the lead ring. Then sit at the sensor station and lock it from there: is the turret better worked by hand? Does a hit feel like a hit, through the frame and on the sight? Watch the hull and the shield and what breaks inside when she takes rounds."),
        new("scavs", "Scavengers", "In the seat, unarmed, well out from the station with electronics in the hold. An old ship comes at you and fires while it demands cargo. Dump some out of the hatch ({key:clearance}), or charge the supercruise drive ({key:cruise}) and run: five seconds under fire. Does it feel like a threat you can shrug off, not a death sentence? Do they break off early when hurt?"),
        new("pirates", "A pirate crew", "In the seat, armed (cannon, rockets, a turret, a light shield), out from the station with a valuable hold. A crew of two or three comes out 6 km off and hails with a demand. Pay ({key:clearance} dumps the cargo; the sensor station also pays credits), fight, or run in supercruise once the charge is done. Do they hail before they shoot? Is a fight against three survivable if you run when it goes badly? Do they follow you to where you drop out?"),
        new("police", "Stopped by the police", "In the seat, 20 km from the station with a warrant on your transponder. A patrol comes out and orders you to stop. Stop and hold still ({key:clearance} cuts the drive): the fine comes out of your account and the warrant is lifted. Or run, and they open fire. Is it plain what they want?"),
        new("navy", "A navy flight", "In the seat, armed, near the station, wanted for destroying a ship. A navy flight of heavy ships comes for you: surrender ({key:clearance}) or run. Are they frightening? Can you get away by supercruise?"),
        new("lost", "Losing the ship", "In the seat and in your suit, the ship insured at the station, her hull at 12%, and a pirate crew already firing. Let her go: are you thrown clear, is drifting on the suit's air tense, does the rescue come, and is the claim at the credit office clear? Or run, and see whether she makes it."),
        new("together", "Two aboard", "Everybody playing is brought aboard your ship and made crew. One flies hard while another walks about, then swap. Does anybody slide, jump or fall through?"),
    };
    /// <summary>A place on a body where the sun stands 24° over the horizon, so shadows are long, and a heading across the sun's line.</summary>
    public (D3 up, D3 along) LowSun(Body b)
    {
        var c = BodyNow[b.Id]; var sun = (BodyNow[0] - c).Norm(); var side = sun.Cross(D3.Up).Norm(); if (side.Length < 0.5) side = sun.Perp();
        var up = (sun * DMath.Cos(1.15) + side * DMath.Sin(1.15)).Norm(); var along = up.Cross(sun.Cross(up)).Norm() * -1; if (along.Length < 0.5) along = up.Perp(); return (up, along);
    }
    /// <summary>Lends somebody a ship of a hull for a test, next to any they own: theirs stays where it is.</summary>
    Ship Lend(Player p, string hull)
    {
        var s = Ships.FirstOrDefault(x => x.Owner == p.Id && !x.Destroyed && x.Model == hull); if (s == null) { var h = HullDef.Of(hull); s = Ship.New($"ship{_nextShip++}", h.Name, h.Id); s.Owner = p.Id; Ships.Add(s); Moor(s, Sys.Ref("st0"), -1); }
        p.Flies = s.Id; s.Systems(0.1, Now, false); return s;
    }
    public void RunTest(Player p, string name)
    {
        void Out(string t) => Event("cheat", p.Id, 1, t); var t = Playtests.FirstOrDefault(x => x.Id == name); if (t == null) { Out("test NAME, one of: " + string.Join(", ", Playtests.Select(x => x.Id))); return; }
        var s = Mine(p); if (s == null) { Cheat(p, "newship"); s = Mine(p)!; }
        p.Load = null; p.HoldId = ""; p.Hold = 0; p.CarriedPlug = ""; Restore(p); Cheat(p, "fix"); Cheat(p, "fill"); void Have(string id) { if (!p.Has(id)) p.Give(id); } void Stow(string id, int n) { int k = Math.Min(n - s.Cargo.GetValueOrDefault(id), (int)((s.HoldMax - s.CargoBulk()) / Items.Get(id).Bulk)); if (k > 0) AddCargo(s, id, k); }
        string Near(bool wreck) => Sys.Sites.First(x => x.Def != "station" && x.Def == "wreck" == wreck).Id; Fixture Seam(string at) => DefOf(Site(at)!).Fixtures.First(f => f.Kind == Fx.Ore && RigOn(at, f.Id) == null && TopLeft(at, f) > 0 && DeepLeft(at, f) > 20);
        void FloatAt(string at, D3 pos, D3 look, D3? up = null) { p.Seated = p.AtTerminal = p.Asleep = p.Crouched = p.Boots = p.Walking = false; p.SuitOn = true; p.Frame = at; p.Pos = pos; p.Vel = D3.Zero; p.Pitch = 0; var d = look - pos; p.Rot = Quat.Look(d, up ?? (Math.Abs(d.Norm().Y) > 0.95 ? D3.Forward : D3.Up)); p.Up = D3.Up; }
        void InHold() { var hb = s.Def.Rooms[s.Def.HoldRoom].Box; p.Seated = p.AtTerminal = p.Asleep = p.Crouched = false; p.Walking = true; p.SuitOn = true; p.Vel = D3.Zero; p.Pitch = 0; Board(p, s); PutAboard(p, s, new(hb.Center.X, hb.Min.Y + 0.05, hb.Center.Z)); }
        void AtSeam(string at, Fixture f, double far) { var (o, x, y, z) = Stand(f); FloatAt(at, o + y * 1.6 + z * far, o + y * 0.5, y); } static Drop Whole(string id) => new() { Big = id, Items = new() { [id] = 1 } };
        switch (name)
        {
            case "warren": p.Credits = Math.Max(p.Credits, 3000); Cheat(p, "dock st4"); break;
            case "drill": { var at = Near(false); Jump(p, s, at); Have("drill"); Ready(p, "drill"); AtSeam(at, Seam(at), 1.4); break; }
            case "extractor": { var at = Near(false); Jump(p, s, at); Have("icell"); Ready(p, "icell"); Rigs.RemoveAll(r => r.Owner == p.Id && Rigs.Count(q => q.Owner == p.Id) >= Rules.RigsEach); _nRigs = -1; AtSeam(at, Seam(at), 2.2); p.Load = Whole("extractor"); break; }
            case "harvest": { var at = Near(false); Jump(p, s, at); var f = Seam(at); Rigs.RemoveAll(r => r.Owner == p.Id); Rigs.Add(new() { Id = _nextRig++, Owner = p.Id, OwnerName = p.Name, Site = at, Seam = f.Id, Kind = f.Idx, At = Now - 2.5 * 3600, Power = CellLife }); _nRigs = -1; AtSeam(at, f, 2.4); break; }
            case "salvage": { var at = Near(true); Jump(p, s, at); Have("torch"); Ready(p, "torch"); var def = DefOf(Site(at)!); var f = def.Fixtures.FirstOrDefault(x => x.Kind == Fx.Part && !PartGone(at, x.Idx)); if (f == null) { Out("This wreck has nothing left. goto another first"); return; } var side = f.Face.Cross(D3.Up).Norm(); FloatAt(at, f.Box.Center + f.Face * 1.7 + D3.Up * 0.5 - side * 0.7, f.Box.Center); break; }
            case "carry": { var at = Near(true); Jump(p, s, at); foreach (var id in new[] { "extractor", "pump", "thruster" }) Stow(id, 1); Board(p, s); PutAboard(p, s, new(0, 0.05, 7.4)); p.Rot = Quat.Axis(D3.Up, Math.PI); break; }
            case "loan": { p.Loan = new() { Lender = p.Loan.Lender, Station = p.Loan.Station, Debt = 4200, NextDue = Now + Loan.Period, Shown = Terms.Select(x => x.Id).Where(x => x is not ("mine" or "salvage")).ToHashSet() }; p.Credits = Math.Max(p.Credits, 6000); Cheat(p, "dock st0"); var fx = DefOf(Site(Sys.Ref("st0"))!).Fix("finance"); p.Seated = p.AtTerminal = p.Boots = p.SuitOn = false; p.Frame = Sys.Ref("st0"); p.Pos = new(54.2, StructureDef.GalY + 0.05, -1.1); p.Up = D3.Up; p.Walking = true; p.Vel = D3.Zero; p.Pitch = 0; var to = fx.Box.Center - p.Pos; p.Rot = Quat.Look(new(to.X, 0, to.Z), D3.Up); break; }
            case "sell": { foreach (var (id, n) in new[] { ("ferrite", 12), ("cuprite", 8), ("rareearth", 3), ("pump", 1), ("avionics", 1), ("scrap", 6) }) Stow(id, n); Cheat(p, "dock st0"); break; }
            case "fight": { var at = Sys.Ref("wk1"); Jump(p, s, at); Raiders.RemoveAll(r => r.Site == at); Occupy(Site(at)!); Have("pistol"); Have("medkit"); if (p.Bag.GetValueOrDefault("rounds") < 24) p.Give("rounds", 24 - p.Bag.GetValueOrDefault("rounds")); p.Mag = MagSize; Ready(p, "pistol"); FloatAt(at, new(12, 2, 0.5), new(0, 1.2, 0.5)); break; }
            case "combat": { var at = Sys.Ref("st0"); Jump(p, s, at); var (c, v) = SiteNow[at]; s.Pos = c + (s.Pos - c).Norm() * 30000; s.Rot = Quat.Look(c - s.Pos, D3.Up); s.Vel = s.RefVel = v; s.AngVel = D3.Zero; s.Assist = true; s.Throttle = 0; s.Autopilot = 0; _grav.Remove(s.Id); Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true;
                    Ships.RemoveAll(x => IsNpc(x) && x.SysId == s.SysId); ArmCheat(s, "", -1); s.Shield = Weaponry.Shield("shield")!.Max; s.Lock = ""; var d = Drone(s, 1200); d.Rot = (s.Rot * Quat.Axis(D3.Up, 0.7)).Norm(); break; }
            case "scavs": case "pirates": case "police": case "navy": case "lost":
                {
                    var at = Sys.Ref("st0"); Jump(p, s, at); var (c, v) = SiteNow[at]; s.Pos = c + (s.Pos - c).Norm() * (name is "police" or "navy" ? 20000 : 30000); s.Rot = Quat.Look((s.Pos - c).Norm(), D3.Up); s.Vel = s.RefVel = v; s.AngVel = D3.Zero; s.Assist = true; s.Throttle = 0; s.Autopilot = 0; _grav.Remove(s.Id); Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true;
                    foreach (var g in Wings.Where(x => x.Sys == s.SysId).ToList()) Disband(g); Ships.RemoveAll(x => IsNpc(x) && x.SysId == s.SysId); s.Lock = ""; string fac = Site(at)!.Faction; p.Civic.Fines.RemoveAll(f => f.Faction == fac); Let.Remove(p.Id + "|" + fac);
                    if (name == "scavs") { s.Rearm(); for (int i = 0; i < s.Guns.Length; i++) s.Guns[i] = ""; s.ShieldGen = ""; s.Shield = 0; Stow("electronics", 8); }
                    else { ArmCheat(s, "", -1); s.Shield = Weaponry.Shield("shield")!.Max; Stow("electronics", 10); Stow("machine", 6); }
                    if (name == "police") { p.Civic.Fines.Add(new Fine { Faction = fac, Why = $"striking {Site(at)!.Name} at 9 m/s", Where = Site(at)!.Name, Amount = 650, At = Now - Civ.Grace - 60, Told = true }); p.Credits = Math.Max(p.Credits, 3000); }
                    if (name == "navy") p.Civic.Fines.Add(new Fine { Faction = fac, Why = "destroying a ship in its space", Where = Site(at)!.Name, Amount = 15000, At = Now - 600 });
                    if (name == "lost") { s.Hull = 12; p.SuitOn = true; p.SuitO2 = p.SuitBattery = p.SuitHull = 100; p.Policies.RemoveAll(x => x.Ship == s.Id); p.Policies.Add(new Policy { Ship = s.Id, Name = s.Name, Model = s.Model, Station = at, Value = Insurable(s), Premium = PremiumOf(s), From = Now, Until = Now + CoverTerm, Guns = (string[])s.Guns.Clone(), ShieldGen = s.ShieldGen, Tier = s.Computers[0].Cpu.TierName, Modules = s.Slots.Select(x => x.Module).ToArray() }); p.Loan.Said.Add("cover"); }
                    var w = Muster(name switch { "scavs" => "scav", "pirates" or "lost" => "pirate", _ => name }, s, name is "scavs" or "lost" ? 2500 : 6000, fac, s.Rot * D3.Forward); if (w != null && name == "lost") { w.Stage = Wing.Fight; foreach (var x in Flying(w)) { x.Stance = Stances.Hostile; x.Foe = s.Id; } } if (w != null && w.Law) w.Why = name == "navy" ? Crimes(p, fac) : $"There is a warrant on your transponder: {Owed(p, fac):#,0} credits.";
                    break;
                }
            case "dock": { var at = Sys.Ref("st0"); Jump(p, s, at); var (c, v) = SiteNow[at]; s.Pos = c + (s.Pos - c).Norm() * 12000; s.Rot = Quat.Look(c - s.Pos, D3.Up); s.RefVel = v; s.Vel = v + (c - s.Pos).Norm() * 80; s.Assist = true; s.Throttle = 0.3; _grav.Remove(s.Id); Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true; break; }
            case "moon":
                {
                    if (FirstLanding() is not { } b) { Out("No body in this system can be landed on"); return; } Jump(p, s, Sys.Ref(b)); int i = b.Id; var c = BodyNow[i]; var (up, along) = LowSun(b); double r = b.R + b.Land.Height(BodyRot(i, Now).Inv() * up) + 40000;
                    s.Pos = c + up * r; s.Vel = s.RefVel = Sys.BodyVel(i, Now) + along * Math.Sqrt(b.Mu / r); s.Rot = Quat.Look(along, up); s.Assist = false; s.Throttle = 0; _grav.Remove(s.Id); Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true; break;
                }
            case "landed":
                {
                    if (FirstLanding() is not { } b) { Out("No body in this system can be landed on"); return; } Jump(p, s, Sys.Ref(b)); var (up, along) = LowSun(b);
                    if (!PutDown(s, b.Id, up, along)) { Out("Could not find ground to stand her on"); return; } Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true; break;
                }
            case "outpost":
                {
                    if (Sys.Sites.FirstOrDefault(x => x.Type == "Outpost") is not { } op) { Out("No outpost in this system"); return; } Jump(p, s, op.Id); var r = SiteRot(op); var (c, v) = SiteNow[op.Id];
                    s.Pos = c + r * new D3(3000, 1000, 400); s.Vel = s.RefVel = v; s.Rot = Quat.Look(r * new D3(-1, -0.2, 0), r * D3.Up); s.Assist = true; s.Throttle = 0; s.Dock = DockState.Free; s.Target = op.Id; _grav.Remove(s.Id); Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true; break;
                }
            case "outcrop":
                {
                    if (FirstLanding() is not { } b) { Out("No body in this system can be landed on"); return; } Jump(p, s, Sys.Ref(b)); var (up, along) = LowSun(b); int i = b.Id; double g = b.Land.Height(BodyRot(i, Now).Inv() * up);
                    s.Pos = BodyNow[i] + up * (b.R + g + 1500); s.Vel = s.RefVel = SurfaceVel(i, s.Pos, Now); s.Rot = Quat.Look(along, up); s.Assist = true; s.Throttle = 0; s.Dock = DockState.Free; _grav.Remove(s.Id); Board(p, s); PutAboard(p, s, new(0, 0, -7.35)); p.Seated = true;
                    foreach (var (it, n) in new[] { ("drill", 1), ("icell", 1) }) if (!p.Has(it)) p.Give(it, n); Stow("extractor", 1); break;
                }
            case "air": case "ashore":
                {
                    if (FirstAir(HullDef.Pelican) is not { } b) { Out("No world with air in this system can be landed on"); return; } s = Lend(p, "pelican"); Jump(p, s, Sys.Ref(b)); int i = b.Id; var (up, along) = LowSun(b); up = Ashore(i, up);
                    if (name == "air") { s.Pos = BodyNow[i] + up * (b.R + ScFloorOf(i) - 500); s.RefVel = SurfaceVel(i, s.Pos, Now); s.Vel = s.RefVel + along * 120; s.Rot = Quat.Look(along - up * 0.35, up); s.Assist = true; s.Throttle = 0.5; _grav.Remove(s.Id); }
                    else if (!PutDown(s, i, up, along)) { Out("Could not find ground to stand her on"); return; }
                    Board(p, s); PutAboard(p, s, s.Def.Seat); p.Seated = true; break;
                }
            case "base2":
                {
                    if (FirstLanding() is not { } b) { Out("No body in this system can be landed on"); return; } var pl = PlacesNear(b.Id, LowSun(b).up, 60000).FirstOrDefault(x => x.Kind == "outcrop" && FrameDef(x.Id).Fixtures.Any(f => f.Kind == Fx.Ore)); if (pl == null) { Out("No outcrop with ore near enough"); return; }
                    s = Lend(p, "pelican"); Jump(p, s, Sys.Ref(b)); var ax = pl.N.Perp(); if (!PutDown(s, b.Id, (pl.N + ax * (90 / b.R)).Norm(), ax.Cross(pl.N))) { Out("Could not find ground to stand her on"); return; }
                    Modules.RemoveAll(m => m.Owner == p.Id); Rigs.RemoveAll(r => r.Owner == p.Id); Charted.Add(pl.Id); var seam = FrameDef(pl.Id).Fixtures.Where(f => f.Kind == Fx.Ore).OrderBy(f => RigOn(pl.Id, f.Id) != null).First(); var rig = new Rig { Id = _nextRig++, Owner = p.Id, OwnerName = p.Name, Site = pl.Id, Seam = seam.Id, Kind = seam.Idx, At = Now, Power = CellLife }; if (RigOn(pl.Id, seam.Id) == null) Rigs.Add(rig);   /* in a shared game somebody else may have the seams */
                    var sc = seam.Box.Center.With(1, 0); bool Clear(D3 c, double half) { if (Modules.Any(o => o.Frame == pl.Id && (o.Pos - c).With(1, 0).Length < half + 12)) return false; double lo = double.MaxValue, hi = double.MinValue; for (int i = -4; i <= 4; i++) for (int j = -4; j <= 4; j++) { var q = c + new D3(i * half / 4, 0, j * half / 4); double g = Floor(pl.Id, q, false); if (Floor(pl.Id, q) > g + 0.05) return false; lo = Math.Min(lo, g); hi = Math.Max(hi, g); } return hi - lo < 2.5; }
                    var c0 = sc + seam.Face.With(1, 0).Norm() * 16; foreach (var d in new[] { 18.0, 22, 26, 30 }) { var hit = Enumerable.Range(0, 12).Select(k => (D3?)(sc + new D3(DMath.Cos(k * Math.PI / 6), 0, DMath.Sin(k * Math.PI / 6)) * d)).FirstOrDefault(c => Clear(c!.Value, 13)); if (hit is { } h) { c0 = h; break; } }   /* clear, gentle ground beside the seam for a base */
                    var dir = (c0 - sc).With(1, 0).Norm(); var sd = new D3(-dir.Z, 0, dir.X); int tn = Math.Abs(dir.X) > Math.Abs(dir.Z) ? (dir.X > 0 ? 1 : 3) : (dir.Z > 0 ? 0 : 2);   /* facing away from the seam, towards whoever walks up */
                    Module? Put(string k, D3 off) { var at = c0 + off; var sz = ModuleDef.Of(k).Size; var m = new Module { Id = NextModule++, Kind = k, Owner = p.Id, OwnerName = p.Name, Frame = pl.Id, Turn = tn, At = Now, Name = "Seam base" }; var (lo, hi) = FootSpan(pl.Id, at, (tn & 1) == 1 ? new D3(sz.Z, sz.Y, sz.X) : sz); if (hi - lo > 1.2) return null; m.Pos = at.With(1, hi - 0.05); if (Modules.Any(o => o.Frame == m.Frame && BoxOf(o).Hits(BoxOf(m)))) return null; Modules.Add(m); return m; }
                    if (Put("core", D3.Zero) is not { } core) { Out("No room for another base by this outcrop"); return; } core.Charge = core.Def.Store * 0.8; foreach (var (k, o) in new[] { ("battery", sd * 4), ("battery", sd * 4 + dir * 3), ("solar", -sd * 5), ("solar", -sd * 5 - dir * 5), ("reactor", sd * 8 - dir * 3), ("silo", dir * -0.5 + sd * -1 - dir * 6), ("refinery", sd * 4 - dir * 6), ("drone", -sd * 9), ("tanks", sd * 9 + dir * 4), ("pad", -dir * 18 + sd * 2) }) { var m = Put(k, o); if (m == null) continue; m.Charge = m.Def.Store * 0.8; if (k == "reactor") m.Fuel = RodLife * 0.6; if (k == "tanks") m.Air = m.Def.Tank * 0.7; if (k == "refinery") m.Bin["steel"] = 6; if (k == "silo") m.Ore[OreIds[seam.Idx]] = 40; if (k == "pad") m.Part = FreightHours - 0.2; m.Wear = 0.25; }
                    var hab = Put("hab", -dir * 9 + sd * 12) ?? Put("hab", -dir * 12 - sd * 12); if (hab != null) { hab.Gas = (HabRoom.Volume + HabLock.Volume) * 0.95; hab.In = true; hab.LockP = 1; } var worn = Modules.Where(m => m.Owner == p.Id && m.Kind == "solar").FirstOrDefault(); if (worn != null) worn.Wear = 0.7;
                    p.Seated = p.AtTerminal = p.Asleep = p.Crouched = false; p.Walking = true; p.SuitOn = true; p.Vel = D3.Zero; p.Pitch = 0; p.Frame = pl.Id; p.Up = D3.Up; var at0 = c0 + dir * 12 + sd * 6; p.Pos = at0.With(1, Floor(pl.Id, at0)); p.Rot = Quat.Look((c0 - dir * 6 - at0).With(1, 0).Norm(), D3.Up); break;
                }
            case "base":
                {
                    if (FirstLanding() is not { } b) { Out("No body in this system can be landed on"); return; } s = Lend(p, "pelican"); Jump(p, s, Sys.Ref(b)); var (up, along) = LowSun(b);
                    if (!PutDown(s, b.Id, up, along)) { Out("Could not find ground to stand her on"); return; } Modules.RemoveAll(m => m.Owner == p.Id); foreach (var (k, n) in new[] { ("kit_core", 1), ("kit_battery", 1), ("kit_solar", 1), ("kit_charger", 1), ("kit_hab", 1), ("kit_tanks", 1), ("extractor", 1) }) Stow(k, n); p.Give("icell", 4 - p.Bag.GetValueOrDefault("icell")); p.Give("airtank", 4 - p.Bag.GetValueOrDefault("airtank")); InHold(); break;
                }
            case "vehicles":
                {
                    if (FirstLanding() is not { } b) { Out("No body in this system can be landed on"); return; } s = Lend(p, "pelican"); Jump(p, s, Sys.Ref(b)); var (up, along) = LowSun(b);
                    if (!PutDown(s, b.Id, up, along)) { Out("Could not find ground to stand her on"); return; } foreach (var k in new[] { "rover", "bike", "hauler" }) Stow(k, 1); InHold(); break;
                }
            case "freight": case "hire":
                {
                    if (Sys.Cities.FirstOrDefault() is not { } city || Site(city.Id) is not { } port) { Out("No city in this system"); return; } if (name == "freight") s = Lend(p, "pelican"); p.Flies = s.Id; Cheat(p, "dock " + port.Name);
                    if (name == "hire")
                    {
                        p.Credits = Math.Max(p.Credits, 5000); p.Loan.Arrears = 0; p.Loan.Missed = 0; var f = DefOf(port).Fix("berths"); p.Seated = p.AtTerminal = p.Asleep = p.Crouched = false; p.Walking = true; p.SuitOn = false; p.Frame = port.Id; p.Up = D3.Up; p.Vel = D3.Zero;
                        p.Pos = (f.Box.Center + f.Face * 1.1).With(1, f.Box.Min.Y + 0.02); p.Rot = Quat.Look((-f.Face).With(1, 0).Norm(), D3.Up); p.Pitch = -0.1; break;
                    }
                    Contract? c = null, any = null; for (ulong k = 1; k < 400 && c == null; k++) { var j = new Contract(); if (!CityJob(port, new Rng(Sys.Seed ^ k * 0x9E3779B97F4A7C15UL), j)) continue; any ??= j; if (j.Kind == "freight" && j.Qty > 2) c = j; }
                    if (c == null && any == null) { Out("No street in reach of the port"); return; }
                    if (c == null) { c = any!; c.Kind = "freight"; c.Good = "crate"; c.Qty = 4; c.Pay *= 6; c.Limit = 7200; c.Title = $"Bulk freight: 4 crates to {AddressOf(c)}, a hauler's load"; }   /* a small city posts none: its nearest door will do */
                    c.Id = $"pt{_nextShip++}"; c.Expires = Now + c.Limit; foreach (var j in p.Jobs.Where(j => j.Kind == "freight").ToList()) p.Jobs.Remove(j); p.Jobs.Add(c); s.Cargo.Remove("crate"); AddCargo(s, "crate", c.Qty); Stow("hauler", 1); InHold(); break;
                }
            case "together":
                {
                    var at = Sys.Ref("st0"); Jump(p, s, at); Board(p, s); double z = -3.5; foreach (var q in People.Where(q => q != p && !q.Dead)) { p.Crew.Add(q.Id); q.Crew.Add(p.Id); q.Load = null; q.Seated = q.AtTerminal = q.Asleep = q.Crouched = false; q.Vel = D3.Zero; q.Walking = true; q.Pitch = 0; PutAboard(q, s, new(0, 0.05, z)); z += 0.9; if (z > 1) z = -3.5; Tell(q, $"{p.Name} brought you aboard for a test"); } if (People.Count() == 1) Out("Nobody else is here yet"); break;
                }
        }
        Tidy(); Out($"{t.Title}. {t.Look}");
    }
}
