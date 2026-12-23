# Galaxy: more than one star

Built 22 December: first the home system and one generated neighbour, a jump drive, a star chart with a route planner, systems that sleep, and per-system saves and network; then (same day, later) a whole galaxy made from the seed on demand, faction territory, a planner for routes across thousands of light years, a chart from the whole disc down to a few light years, and the real neighbouring stars in the sky.

## The galaxy (`sim/Galaxy.cs`, `GalaxyShape.cs`, `StarKinds.cs`, `StarNames.cs`, `Territory.cs`)
A server holds only the systems people are in; the galaxy itself is never made whole.

- **Shape.** A disc about as big as ours (`Galaxy.Total()` sums to about 5.7 × 10¹⁰ stars for seed 7): an exponential disc (scale length `Rd` = 9,000 ly, scale height `Hz` = 300 ly flaring outward, edge at `Edge` = 50,000 ly), four logarithmic spiral arms at 12° (`ArmLow` 0.65 between them, about 2.5 to 1 in them), and a bulge of scale 1,500 ly. Density is capped at `Most` = 0.25 stars/ly³ in the core, so a jump there still has a few hundred stars to choose from.
- **Home.** At the chart's origin, `R0` = 26,000 ly from the core and `Above` = 55 ly above the plane, at the edge of an arm. The density there is `Local` = 0.005 stars/ly³ (the Sun's neighbourhood has 0.004 to 0.005). The core's direction and the arms' turn come from the seed.
- **Axes.** The chart's axes are every system's own: +Y is galactic north, the galactic plane is the XZ plane. A star along +X from here is seen along +X in this sky, and arrivals use the same rule.
- **Cubes.** Space is cut into cubes of `Cell` = 10 ly. A cube's star count is Poisson from the density at its middle, rolled from the cube's own hash (`CountIn`); its k-th star is made from the cube's hash and k alone (`Make`), so the first few of a cube can be made without the rest. `InCell` makes a cube's stars once and keeps them (up to 300,000 cubes, then the cache is let go; a cube made again is identical). `Near(point, ly)` and `Within` ask only the cubes they touch.
- **Ids.** A made star's id is "g" and its cube and number in base 36 (`IdOf`, `Parse`), at most 12 characters and free of '/', ':', '_', '@', '.' and '-', so addresses ("gb4269igwsh/st0", "@gb4269igwsh:3_...") work unchanged. `Get(id)` makes only that cube.
- **Fixed stars.** `home` keeps the world's seed and is at the origin. `s1`, the first neighbour, keeps the place, seed, name and station owners it had in the two-star galaxy (the same rolls), so old saves still find it; no made star lies within `MinSep` = 1.5 ly of either. Both are added to the cube they fall in, so every query sees them.
- **Kinds (`StarKind`).** Spectral class ("G2 V", "K4 III", "DA"), mass, radius, luminosity and temperature, and a colour from the temperature. Shares per thousand: M 620, K 150, G 90, F 50, A 20, B 5, O 0.2, white dwarfs 55, giants 10. Young bright stars (O, B, A) are more common in the arms, giants and white dwarfs in the core. Within 40 ly of home: M 1571, K 381, G 247, F 155, white dwarfs 136, A 27, B 26, giants 23, O 1. Home and `s1` keep the star their generator rolls (`StarKind.Rolled`).
- **Names.** Every star has a catalogue name that spells its place: its sector (a column of space 1,000 ly across, named by three syllables, shuffled by the seed) and its cube and number there, "Voskarin KX-B 301-4". `FromCatalog` reads it back to the id. Stars in claimed space also get a given name from their seed (`ProperName`); wild stars are called by their catalogue name.
- **Search (`Find`).** By id or catalogue name, any star in the galaxy is found at once, without scanning. By given name (or its start), through an index of claimed space made the first time somebody searches: about 106,000 stars, about 0.7 s, once per world (on the chart's worker thread or the first search). Results are sorted by distance.

### The interface for system generation
`StarSystem.Generate(seed, id, star)` takes the `Star`: its `Name` (the system and its bodies are called by it), its `Kind` and its `Claim`. With a star it builds the system round them (`StarSystem.Generated`, see "Inside a system" below). Home and `s1` pass no star and are generated exactly as before; `s1`'s stations keep its old owners, home's powers shuffled by its seed.

### Territory (`Territory.cs`)
- **Holds.** Each power holds space round its capital (reach 120 to 130 ly) and 8 to 10 colonies strung out from it (reach 60 to 95 ly), laid out from the seed round home: the Authority's capital about 32 ly from home, the Charter's 48, the Republics' 62, the Protectorate's about 150 (behind the Authority, its rival). The old core round home is shared by the Authority, the Charter and the Republics, the three powers whose stations are there (`HomeClaim`; home's own owners are its generator's, unchanged). The Drift has seven havens 100 to 260 ly out.
- **Claim (`ClaimAt`).** Each hold is full at its middle and fades to nothing at its reach. The strongest power owns a place if its hold is at least `ClaimLeast` = 0.15. Others within `ContestShare` = 0.6 of it share it (contested, up to three). Where every hold is weak but some reaches (`Fringe` = 0.03), the place is the Drift's (lawless). Past that, and past `Frontier` = 320 ly from home, it is wild: nobody's.
- **Within 400 ly of home (seed 7):** each power 6 to 8%, contested 3%, the Drift's gaps 5%, wild 68%. Settled space is about 250 ly across in radius.
- **Capitals (`Capitals`).** The brightest F, G or K star within 15 ly of each capital hold's middle.

### Connectivity (test "a disc of tens of billions…")
Share of stars cut off from the biggest cluster when every pair within the reach is joined (a 120 ly box, the middle 60 ly counted):

| Where | Stars/ly³ | 5 ly | 6 ly | 8 ly | 10 ly |
|---|---|---|---|---|---|
| Home | 0.0050 | 99.5% | 2.8% | 0.0% | 0.0% |
| In an arm (home's ring) | 0.0087 | 2.9% | 0.2% | 0.0% | 0.0% |
| Between the arms | 0.0034 | 100% | 22% | 0.3% | 0.0% |
| Outer disc (1.5 × home's radius) | 0.0010 | 100% | 100% | 90% | 4.5% |
| Near the core | 0.15 | 0% | 0% | 0% | 0% |

A full Kestrel (6.9 ly) crosses home's neighbourhood freely; only 0.1% of stars near home have no star within its reach. A full Pelican (5.0 ly) is just below what it takes to cross (about 5.5 ly at home's density) and is held to small clusters until her hold is lighter. Between the arms a Kestrel wants to be light; the outer disc takes 10 ly.

## Route planner (`sim/Route.cs`)
`JumpDrive.Route(galaxy, from, to, mass, fewest)`: A* over the stars, the neighbours of each found by asking the cubes within reach.
- **By fuel** (the default): each jump costs its length (and a hair per jump, so ties go to fewer); the estimate is the straight line.
- **By jumps** (`Ship.JumpFewest`, "Fewest jumps" on the chart, `CShip("routeby", 1)`): each jump costs one (and a hair per light year, so ties go to less fuel); the estimate is the straight line over the reach.
- **Exact or weighted.** Routes up to `ExactLy` = 60 ly are the best there is (tested against brute force round home, by fuel and by jumps). Longer ones weigh the estimate by `Greedy` = 1.2, and by `Greedier` = 1.5 past `FarLy` = 400 ly: never dearer than the weight times the best, and far quicker.
- **Bounded.** A first search of 12,000 stars finds most routes. If it fails, a flood of `IslandLook` = 3,000 stars round the destination finds out whether it is on an island the start cannot reach (then no route, at once). Otherwise a search of up to `MostSearched` = 120,000 stars, and if that fails, once more with the weight doubled.
- **Reach.** The reach is rounded down to a hundredth of a light year. Routes are kept by (from, to, reach, mode, fuel), the last 1,000, so the drive, the autopilot and the cockpit can ask every frame. From a star that sells fuel the search starts on full tanks whatever is aboard, so such a route is kept without the fuel.
- **Thick space** (`sim/GalaxyJumps.cs`). Where a cube holds more than `SearchCell` = 32 stars (toward the core a cube holds up to 250, and a jump has hundreds to choose from) the search weighs only the cube's first 32, made one by one from its hash; the end of the search is always weighed. Cubes with fewer, which is all of settled space, are weighed whole and in the same order as before, so routes there are unchanged. The planner's cubes are let go of past `SearchKeep` = 800,000 stars.
- **Threads.** Each search counts what it has weighed in its own variable, so searches on several threads at once never cut each other short (they used to share `Galaxy.Searched`), and a search can be cancelled (it then keeps nothing).
- **Timings** (seed 7, empty Kestrel 8.6 ly, test "long routes…"): 50 ly 9 jumps in under 10 ms; 200 ly 32 jumps in 3 ms (by jumps 30 ms); 1,000 ly about 170 jumps in under 10 ms; 3,000 ly 537 jumps by fuel in 17 ms, 500 by jumps in 38 ms. Routes run 1.1 to 1.25 times the straight line. A route of 9,400 ly (1,875 jumps) was plotted for the chart shot. A route to a star nobody can reach ends in under a second.

## Routes across the galaxy (`sim/RoutePlan.cs`, `sim/RoutePlanner.cs`, `sim/JumpCourse.cs`; 23 December)
Planned in two levels, so that a route of 30,000 ly and 6,000 jumps takes a second or two and bounded memory, and so that the drive never plans more than one stretch in a tick.
- **Short routes** (up to `LongLy` = 150 ly) are one search, exactly as before and exactly as the drive plans them.
- **The coarse way** (`RoutePlan.Coarse`). A* over cubes of `Sector` = 40 ly with 26 neighbours, made from the galaxy's density alone (no star is made): a step costs its length times 1 + `Thin` / n, where n is how many stars a jump has to choose from there (density times the volume of her reach) or, for a ship that counts fuel, how many stars that sell fuel are within a tank's range (`FuelShare` = 0.14 of the stars, the share in unclaimed space). The estimate is weighted by `CoarseGreedy` = 1.25. The cubes found are then straightened: from each corner on to the furthest of the next 24 the straight line to which crosses no thinner space than the way it cuts off. Seed 7, home to the core: 27 corners, 1.009 times the straight line, 35 ms.
- **Waypoints** (`RoutePlan.Waypoints`) every `Stride` = 120 ly along it, evenly spaced: each the star nearest the way that sells fuel (looking 2.5, 5, 10 then 20 ly out).
- **Stretches.** Each stretch between waypoints is planned by the ordinary search, side by side on half the machine's threads (at most six). From a star that sells fuel the search starts on full tanks, so a stretch does not depend on the fuel she arrives with: the stretches are planned alone and the answer is the same however the work was split (a test checks one thread against six, and the background planner against the drive's own planner). A stretch search is capped at `SegMost` = 8,000 stars. A stretch that fails is mended in order: its end waypoint moved to the next star near it that sells fuel (up to three), or dropped and the stretch planned on to the next. Then the legs are made over the whole chain at once, with fill-ups where the fuel would not reach the next star that sells it (`JumpDrive.Legs`).
- **The drive flies it a stretch at a time.** `CShip("course", 0, "DEST|WAYPOINT,WAYPOINT,...")` sends the waypoints with the course (`Ship.JumpVia`, saved and sent, protocol 26; checked by their form, at most `MostVia` = 2,000). `World.RouteOf` plans only to the next waypoint (`World.NextStop`), with the fuel she really has, so the fuel stops for the legs she is about to fly are always right. Waypoints she reaches are dropped. A course laid without waypoints (an old save, a job, the console) is given `Ahead` = 4 at a time from where she is, more as she nears the last. More than `Astray` = 360 ly from her next waypoint, they are laid again from where she is. The drive never plans a stretch longer than `SimMost` = 400 ly. "Jumps to go" is the stretch's count plus an estimate for the rest ("about").
- **Timings** (seed 7, test "six thousand jumps toward the core", 6 threads): a Pelican with full tanks from home to a star 25,480 ly off toward the core: 6,193 jumps, 32,375 ly (1.27 times the straight line), 3,088 fill-ups, 213 waypoints, 2 to 3.5 s; the managed heap grows by about 260 MB at most, let go of afterwards. An empty Kestrel to a star 24,700 ly off: 4,381 jumps in 1.4 to 2 s. The old single search took 3.3 s for the Pelican's (5,483 jumps, 1.23 times the straight line: a single search is a little shorter, the waypoints cost about 4%), allocated 960 MB, and was made again on the main thread every time the ship's fuel dropped by a step (1.8 s) or the path cache was cleared by somebody else's searches. The drive's first stretch of such a course takes 150 to 250 ms with its waypoints (less when the chart has just planned it), then 0.01 ms a tick.
- **The background planner** (`RoutePlanner`): one plan at a time on worker threads; a new ask supersedes the one in hand, which is cancelled; `Cancel` stops it; `Poll` once a frame takes a finished plan on the reading thread; `Step` and `Steps` count stretches. Nothing is planned unless asked.

## Star chart (`client/src/GalaxyMap.cs`, `client/src/StarMap.cs`, bind N)
- **View.** From above the galactic plane, a cube of space: the stars within half the view's width above and below the chart's plane (the current system's plane until moved). Wheel to zoom (6 ly to 140,000 ly across), drag to pan, shift and wheel or "Plane up/down" to move the plane. Buttons go "Here", "Settled space" or "Galaxy".
- **Every star.** Below about 100 ly across every star in view is drawn, clickable and labelled when zoomed in (name, distance and fuel near you). Further out the stars of each cube are drawn by rank (the first share of each cube, the last one partly), within a budget of 7,000. The glow holds the rest: stars per square light year through the slab, from the generator's own density, colour by arm and core. As you zoom in the glow gives way to the stars in proportion, so no region pops in or goes empty. At the whole disc's scale the glow is the disc: arms, core and the thinning edge.
- **Territory.** Each power's space is shaded in its colour, contested space a little more, the Drift's darkly; borders are lit. Capitals are marked and named, and settled space is ringed at wide zooms.
- **On the chart.** You are here; home; the drive's reach at your mass; the selected star; the course (violet ring); the route with each leg's distance and fuel when there is room, and the total. Visited stars (`Ship.Been`, logged on each arrival) have a green ring; stars you have price news of have a faint one. Search results are marked.
- **Side list.** The system and its star class, catalogue name and owners; the ship's mass, reach and fuel; search (a given name in claimed space or a catalogue name anywhere, Enter or Find); plan by least fuel or fewest jumps; the selected star with its class, distance and owners, and the route's legs (the first 14, then a count), totals, fuel warnings, "Set jump course", "Clear course" and "Show"; the stars in reach.
- **Choosing a star plans nothing** (since 23 December). Clicking a star selects it and shows what is known of it. A route is planned only when asked: "Least fuel" or "Fewest jumps" (which also set how the drive plans), "Set jump course" or a double-click (planned first if it is not, then set when done: "Set when plotted"). Planning runs in the background (`Ui.Plans`, a `RoutePlanner`): the progress is the side list's "Plotting the route... 40 of 213 stretches" line, "Stop" cancels it, and a new ask supersedes it. The ship's own course is planned through its waypoints to be shown whenever the chart is open on it and it is not already (`client/src/StarMapPlans.cs`).
- **Fast.** The glow, the territory and which stars to draw are worked out on a worker thread whenever the view moves. Meanwhile the last result is drawn where it belongs, so panning and zooming stay smooth. The stars are one multimesh, its buffer handed over in one call (it was two calls a star). A route is drawn by `RouteLines` (`client/src/RouteLines.cs`), built once a course: the line at levels of detail (each dropping points closer than 2, 6, 18... ly to the last kept), the level fine enough for the scale drawn as polylines through the part on screen only; dots, distances and fuel rings only where legs are long enough on screen. The side list shows the first 14 legs and a count, never a row a leg. The chart control is kept across the side list's rebuilds, so a drag or a wheel in hand goes on.
- **The map bench** (`client/src/TesterBench.cs`, `tools/shots.sh OUT bench-`): the chart with no route, ~120 jumps, 4,400 jumps (an empty Kestrel) and 6,200 jumps (a Pelican) to stars by the core, and the system map, each dragged, wheeled and clicked through Godot's own input path; it prints the time between frames, the maps' own main-thread time by part, the GPU's and render thread's time, and the frames from input to drawn, and checks that choosing stars planned nothing and that the maps' own time stays under budget (times `CBI_SLOW`).

## In the sky (`client/src/SpaceStars.cs`, `client/shaders/sky.gdshader`)
- **Real stars.** Every star within `SkyLy` = 80 ly brighter than `Faintest` (luminosity over distance squared; the Sun is that faint at about 45 ly) is in its true direction. The `Glowing` = 10 brightest get a glow of their own; the rest (up to 2,500) are pin-points in one mesh facing the camera's middle, coloured by temperature and sized and brightened by apparent brightness. So most red dwarfs, even close ones, are too faint to see, as in the real sky.
- **Milky Way.** It lies along the galactic plane, is shifted south by how far the star is above the plane, is brighter toward the galaxy's core (with a bulge glow there), and is brighter or fainter by how thick the stars are here. The shader's own scattered stars remain as the unresolved background.
- When the system changes, the client rebuilds the sky, bodies, ground and air (`client/src/MainStars.cs`). The jump tunnel hides the rebuild.

## Systems (`sim/Systems.cs`)
- **What a system holds.** Each system is a `SysState`: its `StarSystem`, its `Economy`, its body positions, its place cache, and whether it is awake.
- **Context.** `World.Sys`, `Econ`, `BodyNow` and `BodyNext` read the current system.
  - `Enter(id)` switches the current system. `Look()` goes back to the viewer's.
  - The tick enters the right system for each ship, player and raider.
  - Between ticks, the world shows the viewer's system: `World.Viewer`, or the first person online.
- **Addresses.** Site ids carry their system (`s1/st0`). Ground ids outside home are qualified (`@s1:3_lat_lon_yaw`); home's stay as they were (`@3_...`).
  - `World.Site(id)` works across the whole galaxy.
  - `Spot(id)` only finds ground in the current system.
- **Where things are.**
  - A ship stores `SysId`.
  - A person is in the system of whatever their frame is: a ship, a site or a piece of ground.
- **Station owners.** A made star's stations go to the powers whose space it is in (`StarSystem.OwnersOf(star)`: `Claim.Owners`, the Drift in its gaps, nobody in the wild). The neighbour `s1` keeps its old owners: home's powers shuffled by its seed.

## Inside a system (`sim/SystemGen.cs`, `SystemSettle.cs`, `SystemSights.cs`, `SystemTrade.cs`, `SystemNames.cs`; built 22 December)
Every made star's system is built from its seed, its star's kind and its claim. Each stage rolls from a stream of its own ("system", "companion", "settled", "stations", "sights", "outposts", "cities"), so changing one leaves the others alone. Home and `s1` do not go through it.
- **Worlds by the star.** Red dwarfs: two to six worlds packed close; flares strip the air off a quarter of the inner ones. Stars like the sun: four to eight, spread as home's are; one in ten has a hot giant close in. Hot A, B and O stars: three to six, far out. A giant has swallowed its inner worlds: two to four, far out and warmed. A white dwarf: one to three cold cinders, mostly airless, and a belt of rubble. One star in five (not giants or white dwarfs) has a dim red companion far out, a second star in the sky.
  - Gas giants have two to five moons, ice giants one to three, big rocky worlds sometimes one or two. 18% of a giant's moons are big; cold big moons keep a nitrogen sky, warm ones may have air.
  - 45% of systems with a snow line have a belt there: rock clusters round the star ("{Name} Belt, cluster N"). Giants are ringed 55% of the time, big rocky worlds 6%.
- **Who settled it (`Settled`):** Core, Industrial, Mining, Farming, Frontier, Derelict, Empty. Weighted by what the system has (breathable worlds draw cores and farms, airless moons and bright stars miners, giants industry, red dwarfs frontiers, white dwarfs the dead), by distance from home (old and busy near it, raw far out), by a contested border (fewer cores, more industry, frontiers and wrecks) and by the owner (the Authority builds cores, the Charter industry and farms, the Republics frontiers and mines, the Protectorate forts and foundries).
  - The Drift's gaps: 45% Frontier, 30% Derelict, 15% Mining, 10% Empty, all Drift-owned. Wild space: 25% Derelict (perhaps a Drift den among the wrecks), the rest Empty: rocks, ore and ground, no stations.
- **Stations** follow the character, with the existing seven types and their art: a core has a trade hub, foundry, agri-ring, refinery and habitat (and maybe one more); industry two refineries, a foundry and a hub; mining a refinery and a habitat; farming two agri-rings and a hub; a frontier maybe one habitat or hub; a dead system maybe a Drift habitat. Each goes where its work is (the exchange over the main world, farms over the mildest, smelters over the world with most moons). 22% of lived-in systems have a lone station far out at the edge. Names per power (`Naming`): the Authority's are formal, the Republics' plain, the Drift's "Scabhole" and "Rot's Den".
- **Camps and cities** reuse `Outposts` and `City`: camps on airless moons first (none to four by character), cities on worlds with air, large in the core and on farm worlds, a sealed town in a mining system, a small one on the frontier.
- **Points of interest (`SystemSights.cs`):** wrecks (none to two in most systems, five to seven in a dead one, clustered round a graveyard world, each with its own name), rock clusters, rich clusters ("Rich asteroids": five to eight seams, more rare earth and copper), belts, ringed worlds, the lone edge station. Renewal keeps each system at its own starting number of wrecks and clusters (`StarSystem.Wanted`).
- **Economy (`SystemTrade.cs`).** Each station's make and use lean by character and host (`SiteDef.Extra`): a mining refinery sells ore and wants food and water, a farm world's agri-ring sells food and textiles and wants machines, an industrial refinery buys ore for steel and wire, a core's hub and foundries want the rare goods. Four rare goods are made only in some kinds of system and wanted in others, so there are reasons to carry them across stars: Helium-3 (refineries over giants in industrial and mining systems; wanted by foundries and core hubs), Iridium ingots (mining refineries; wanted by foundries), Orbital vintage (farm worlds; wanted by habitats, hubs and cities elsewhere, and contraband under the Protectorate's dry law) and Salvaged relics (Drift dens; wanted by core hubs and cities). Traders: 5 a station up to 30, none with fewer than two stations. A station with nothing to haul posts a supply job. Jobs to other stars (`Abroad.cs`) only go where a Kestrel with a full hold gets on one tank, since a star on the way may now have nowhere to fill up.
- **Saves.** A save whose system was built differently still loads (`sim/Remade.cs`): a ship docked at a station that is gone is moored at the first station there is (or left adrift), jobs, prices, wrecks and books for places that are gone are dropped, and somebody standing in one wakes at the clinic.
- **Numbers (test "four hundred generated systems", 400 stars spread from home to 450 ly, world 7).** Claimed: Core 11%, Industrial 19%, Mining 22%, Farming 12%, Frontier 26%, Derelict 10%; a station in 97%. The Drift's: Frontier 45%, Derelict 36%, Mining 9%, Empty 9%; a station 82%. Wild: Derelict 23%, Empty 77%; a station 14%. Red dwarfs (62% of stars) span every character; 60% have a station. Per system 4.4 planets, 3.6 moons, 3.0 stations, 2.2 wrecks, 4.4 rock clusters, 0.49 cities. Every system has rock to mine and ground to land on, or both. 8.8 ms to build a system (home 17.8 ms), most of it in the terrain of worlds with camps and cities.
- **Shots.** `tools/shots.sh OUT sys-`: a core, a frontier, a dead system and a mining system's belt, each from the cockpit and on the system map.

## Sleep and catch-up
- **Which systems run.** A system ticks only while somebody online is in it. If nobody is online anywhere, home ticks, as before.
- **What a sleeping system costs.** Its traders, planets and books stand still. It costs nothing but memory.
- **Waking up.** When somebody arrives, `CatchUp` brings the system up to date in one step:
  - **No shortcut.** The economy is run again by the same rules it runs by awake (production, use, traders), never by a formula that settles shelves on its own. So selling into a station and leaving its system to sleep gains nothing: it comes back no nearer its usual prices than if it had stayed awake (test "sleeping is no shortcut").
  - **The last `Replay` = 2 h** are replayed minute by minute, so contracts, prices and news are fresh.
  - **The `Coarse` = 22 h before that** are replayed in `CoarseMin` = 5-minute steps (`Economy.Tick(sys, now, minutes)`: the same rates times the step, a made good stops at the same cap, the job boards are left alone and posted fresh in the minute steps).
  - **Anything older** is left out: trader timers move on by it and nothing changes in it. A system asleep for days has recovered from what players did less than an awake one, never more. A round trip at one station already loses on the spread, so slower recovery cannot be milked either.
  - **Cost:** about 120 ms for a full day's catch-up on the home system's 8 stations and 30 traders. The traders' search now keeps a running tally of what is on its way where and each good's asking price, instead of asking every trader for every candidate, so awake systems got cheaper too.
  - **Drifting ships** in that system are carried along with the place or body they were near.
- **A newly built system** is warmed up the way an empty world is: 600 minutes of economy.
- **Home asleep.** Drops and contracts still expire once a minute, because they belong to everybody.

## Ground work in every system (`sim/GroundAll.cs`)
Rovers, bikes and haulers (out of the hold, driven, parked, loaded aboard, charged), rover hire, extractors, assays and stakes, bases and all their modules (power, ice, air, reactor, silo, refinery, greenhouse, wear, drone, the freight hand at a pad, the base computer, waking in your own hab), squatters in wrecks, camp and city jobs, and the renewal of spent rock fields and stripped wrecks all work in any system as at home. Nothing is refused outside home any more.
- **Where it runs.** Every ground machine is worked on in its own system: a base, extractor or rover is entered into its frame's system before it is read or moved (`RunBase`, `SettleIn`, `InSysOf`). An extractor is only fed by a base in its own system.
- **While its system sleeps, for the first `GroundAwake` = 24 h** (`Replay` + `Coarse`, the same span the economy is run again for):
  - a base still works itself out once a minute, by the same rules. A sleeping system's bodies stand where they were when it fell asleep, so for that minute its clock is set to now (`Daylit`) and the sun stands where it truly does, then put back (ships left drifting there keep their place by what they were near). The cost is one `Positions(now)` a minute for each sleeping system with a base;
  - an extractor's work is worked out from when it was last touched, as always;
  - a parked rover charges; a hired one is fetched when its deposit runs out; hab locks finish cycling;
  - the freight hand waits (below).
  - So for that day a sleeping base makes exactly what an awake one would (test: two copies of one world, one with somebody in the neighbour's system and one without, agree to the last digit after 20 h).
- **Past 24 h asleep** the ground stands still and the time is left out: bases drop it (`core.At` moves on), extractors are written down up to when it stopped (`GroundNow`, and `Rested` when the system wakes), rovers do not charge. So leaving a system asleep longer makes less than staying, never more; a stilled base also burns no rod and takes no wear, which is a pause, not a gain.
- **Only where somebody is:** a base computer's program, and the squatters in a wreck.
- **Renewal.** Spent rock fields and stripped wrecks give way to new ones in every system somebody is in. Home's slot turns are saved as before (`wk0`); another system's under its id (`s1/wk0`), and replayed when that system is built.
- **Respawn.** Without a medbay you wake in a hab of yours in the system you died in, else at the nearest clinic there; never in another star's system.
- **Freight hand.** It sells each good at the station of the base's own system that pays best: that station's price for the lot, less the hand's cut (`FreightSells` = 0.7 of what a good fetches where it sells at its usual price), and the goods go into that station's stock. Where no station there buys a good, it pays 0.7 of list. In a sleeping system it does not call, since those books stand still and would pay stale prices; the pad keeps counting, and the hand calls in the first minute after somebody comes, at the caught-up prices.
- **Network.** The server already sent only the current system's rovers, modules and extractors; a test now covers it.

## The jump drive (`JumpDrive` in `sim/Galaxy.cs`, play in `sim/JumpDrive.cs`)
Simple, documented constants:

| Quantity | Formula / value |
|---|---|
| Mass (t) | hull mass + 0.25 × cargo bulk + 0.05 × fuel |
| Range (ly) | 9 × cbrt(38 / mass) |
| Fuel | 5 × ly × mass / 38 |
| Charge | 12 s |
| Transit | 6 s |
| Gravity well | the drive will not charge while any planet or moon pulls harder than 0.003 m/s² (the star does not count) |

**Range by hull** (empty with full tanks; full hold):

| Hull | Empty | Full |
|---|---|---|
| Kestrel | 8.6 ly | 6.9 ly |
| Merlin | 9.9 ly | 8.2 ly |
| Pelican | 6.1 ly | 5.0 ly |

A cube root rather than a square root, so that a full Pelican still makes the nearest star.

**In play:**
- **Set a course.** `CShip("course", 0, starId)` sets `Ship.JumpDest`. It works from anywhere aboard, or from the star chart. `""` clears it.
- **Charge by hand.** `CShip("jump")` (bind H) charges the drive for the first jump of the cheapest route, or stops the charge.
  - Fuel is burned when the charge completes.
  - Then follows a 6 s transit, with the supercruise tunnel on screen.
  - The arrival message says how many jumps are left.
- **Arrival (Elite style).** The ship comes out `ArriveOut` = 30 of the star's own radii from it (about 0.14 AU from a star like ours, its disc eight times as wide as the Sun from Earth), on the side facing the star it came from, on a circular orbit round the star, facing it. From there it supercruises out to the worlds. Every arrival opens on the system's sun, and no one world is favoured.
  - It is pushed out by ×1.15 steps until it is clear of every well.
  - It is put on a circular orbit around the star.
- **The jump autopilot** (mode 5, bind 5):
  - It climbs out of the well in supercruise: radially away from the body pulling hardest, tilted toward the next star.
  - Once out of the well, it drops out, turns to the star, charges and jumps.
  - It repeats this for every leg, then stops.
- **Cockpit.**
  - **Nav display:** with a course set, it shows the next star, the distance, the range at the current mass, the fuel for the jump against fuel aboard, and what is in the way (the well, out of reach, not enough fuel), then the charge and the transit.
  - **Flight display:** shows the charge and "JUMP IN PROGRESS".
  - **DRIVE lamp:** lights for the jump drive as well as for supercruise.
- **Console.** The `star ID` command puts the ship where a jump would bring her.

## Trade across systems (`sim/Abroad.cs`, built 22 December)
Written for many stars. Contracts go to any orbital station within two jumps (charted, never built). Traders go only to systems already built, so traders never make a server hold a system nobody has been to. All numbers are named first guesses in `FarTrade`, not balanced.

- **Own books.** The neighbour has its own stations, books and contracts, from the same economy code, so its prices differ from home's.
- **Contracts to other stars.** Each orbital station keeps `FarTrade.Slots` = 2 jobs to stations in other systems beside its six ordinary ones and its faction's two. They are made from rolls of their own (`Economy.NextFar`), so the ordinary board is unchanged. Destinations are orbital stations within `FarTrade.Jumps` = 2 jumps for a Kestrel with a full hold.
  - **Long haul** (half): what the station makes, to a station there that uses it, 10 to 40 units, sized to a Kestrel's hold.
  - **Dispatch** (a quarter): sealed papers (a parcel) carried to the desk there; shorter deadlines.
  - **Supply** (a quarter, only with news): a shortage heard of in the news (asking 1.3 times list price or more, news under two days old) of something this station sells.
  - **Pay:** the ordinary pay for the work, plus `JumpPay` = 1,800 cr a jump, plus twice the fuel for the way there for a Kestrel (full for hauls, empty for dispatches) at the fuel price.
  - **Time:** 30 to 60 h (dispatches 8 to 16 h) plus `JumpHours` = 10 h a jump: the climb out of the wells, the charge, and the supercruise out from the arrival point by the star (30 star radii, about 0.14 AU) to the stations.
  - **Factions:** where the station's faction owns the destination station too, 40% are posted as its own job (its standing, its mark, 1.2 times the pay).
  - **Accepting** one sets the ship's jump course (`Ship.JumpDest`) through the route planner, not her local course. When the course is run, the course is laid for the job's station there (`CourseOn`). Delivery is at that station's desk as for any job; a job is never handed in after its time, even before the minute's sweep.
  - Far work is reckoned from the destination's chart (`World.Chart`: its stars, bodies and stations made from its seed, never run), so a system is not built just because a board somewhere names it. `World.Site` falls back on the chart too, so any copy can name a far station.
- **News travels with ships.** Each system's books keep `Economy.Heard`: the last price list of each station in other systems within `NewsLy` = 20 ly, at most `NewsAge` = 30 days old, with when it was true and who brought it (`Bulletin.Via`).
  - A trader that jumps carries its system's lists as they were when it left, and whatever news was heard there.
  - Docked at a station, the pilot's own knowledge (`World.Prices`) and the station's news are swapped, newest wins. So you can know prices at the next star without going, as old as the last ship that came. A board is live only while somebody stands at it.
  - The market's **Other systems** page (`client/src/UiFar.cs`) shows, per system, the distance, jumps and fuel for your ship, the age of the news and who brought it, and per good the best price heard there against this counter's. The "best price elsewhere" column, the tracked goods and the objective line name only stations in the current system.
- **Traders between the stars.** When a trader has sold up, it may weigh a run abroad (`TraderOut`): one of its own system's traders looks now and then (`TraderLook` = 15 in 100), with at most `TradersAway` = 3 away at once and one jump a run; one abroad always heads home. It goes if the run clears its fuel by `TraderGain` = 2,500 cr at the bid last heard there, or at 0.9 of list price at a station that uses the good where nothing is heard.
  - It loads, casts off and climbs out (`OutTime` = 30 min, its `To` empty and `Abroad` the station it is bound for), then leaves the books (`Economy.Exported`) for the destination's `Economy.Inbound` with its news, arriving after `JumpTime` a jump and `InTime` in from the edge.
  - It lands in the first minute the destination runs at or after its time (`Economy.Imported`), sells and trades there, and later comes home. A trader bound for a sleeping system waits in its inbound list and lands when it wakes, in the catch-up's steps.
  - The ship movements board names the star a trader is leaving for; the contract screen in the hall marks jobs to other systems with their star.
  - Since 23 December city ports and camps on the ground keep far jobs too, by the same rules (still to orbital stations at the far end).
- **No profit from sleep** (tests in `tests/Abroad.cs`, beside "sleeping is no shortcut" in `tests/Galaxy.cs`):
  - prices: a waking system reruns its economy (the lead's catch-up), so a shelf bought out (or flooded) and left to sleep refills (or clears) no faster than awake;
  - contracts: a job held expires on the world's clock whatever its system is doing, cannot be handed in a moment late, and a board's lapsed work is gone when its system wakes;
  - traders: each trader is in exactly one place (a system's books or one inbound list), and the goods out equal the goods in plus those between the stars, through sleep, waking and a save.
- **Career bot.** Every dozen trips or so the bot takes a job to the next star off the board if there is one (a long haul or a dispatch), and otherwise buys what sells best there. It jumps, docks, hands the job in, sells and refuels, buys what sells best at home, jumps back and docks (`tests/CareerStars.cs`). `Career.Far` runs one such go in seconds; the test "the career bot takes a contract to the next star…" runs it.

## Saves and network
- **Saves.** `SaveData.Systems` holds every system except home: its id, its books and when it fell asleep. Home's books stay in `Econ` as before. Systems are rebuilt from their seed. Ships and players bring theirs back on load, even from a save without the list.
- **Saves (22 December):** contracts to other systems are ordinary contracts with a `To` in another system; news (`Economy.Heard`), traders between the stars (`Economy.Inbound`) and the counts in and out are saved with each system's books.
- **Network (protocol 17 since 23 December: a base core's leave list, guild survey jobs; 15: ships carry `JumpFewest` and `Been`; 14 before the galaxy, 13 before trade across systems).** Traders carry `Abroad` and `Home`, price lists `Via`.
  - The server enters each client's system before it builds that client's update. It sends only that system's ships, people, rovers, modules, traders (`t:sys`) and world blob (`w:sys`).
  - A client's mirror runs only the system it is looking at.
- **Traffic control.** Each power's traffic control hails a ship arriving in its space, keyed by system and power. Coming up on a Charter station at the neighbour is a new hail even after Charter space at home.

## Tests (`tests/Galaxy.cs`, `tests/GalaxyScale.cs`)
`tests/GalaxyScale.cs` covers: the same stars from the same seed in any order of making; ids naming their cube; `Near` against a brute-force box; the disc's numbers, kinds and the islands table above; territory (home's core, capitals, contested edges, the Drift, the wild, a made system's owners and kind); search by catalogue name anywhere and by given name; the planner against brute force round home by fuel and by jumps, and a route to a star with nobody in reach; long routes with timings; and home and `s1` exactly as old saves knew them, with a ship at a made star saved and loaded.

`tests/Galaxy.cs` covers:
- the chart;
- the formulas, including that every hull reaches the neighbour;
- the route planner;
- the neighbour's addresses, ground and books;
- a jump there and back, with home asleep and then caught up;
- that sleeping costs nothing;
- the traffic-control hail;
- saves;
- the network;
- an autopilot trade run to the neighbour and back.

`tests/GroundSys.cs` covers ground work in the neighbour: a rover out of the hold and charging, kits set down into a running base, an extractor anchored and fed; a base left asleep against one kept awake (equal for 20 h, the freight hand waiting and calling on waking, standing still past 24 h); rover hire, hand-in, and fetching while asleep; a mined-out field renewed and saved, and squatters there; the network sending each client only its own system's ground. Shots: `gr-s1-base`, `gr-s1-rover`.

Shots: `starchart`, `jumpcharge`, `jumping`, `arrive`, `arrivesun`; the chart at several zooms `map-near` (36 ly), `map-120`, `map-300`, `map-settled` (800 ly, territory), `map-route` (a 420 ly route), `map-arms` (9,000 ly), `map-disc` (the whole galaxy), `map-find` (a star 9,400 ly off found by its catalogue name, with the route); the sky `sky-stars` (toward the brightest neighbour) and `sky-core` (toward the galactic core) (`client/src/TesterGalaxy.cs`).

## Performance at galaxy scale (23 December)
Three test modes measure it (`tests/Scale.cs`, `tests/ScaleBench.cs`, `tests/Fingerprint.cs`):
- `--scale [PLAYERS=32] [SYSTEMS=16] [MINUTES=8] [SEED=7]`: career bots spread over that many systems, behind the dedicated server's own code (`NetServer`, a replica handshake per player, the down link counted and then dropped). Players stay at their stations' boards, and one in four jumps to another star every few trips. It prints each tick's server time (mean, p50, p99, p99.9, worst, and the worst ticks with what was built), what each tick allocates, the systems built, awake and asleep, the bytes sent to each client, memory, and save size, save time and load time. About a minute.
- `--hitches [SEED]`: the parts of going to another star, timed alone: generate, chart, prime, build, wake after a day, an economy minute; memory and save size per built system. Run with `DOTNET_TieredCompilation=0` for steady numbers.
- `--fingerprint [SEED]`: hashes of generated books, charts, a system woken after a day, a whole save, and eight bots over four systems for 12 minutes. For a change meant only to be faster: the hashes must not change.

Numbers on the development machine (32 players, 16 systems, 8 game minutes), before and after:
| | before | after |
|---|---|---|
| server tick mean / p99 / p99.9 | 1.25 / 2.36 / 3.33 ms | 1.26 / 2.43 / 3.11 ms |
| worst tick | 575 ms (first boards of far jobs), 187 ms (a save-sized minute) | 60 ms (a station's first ground jobs) |
| a system built on arrival | 53 to 68 ms | 1.6 to 2.2 ms (made on a worker during the charge) |
| a system woken on arrival | 1.5 ms (asleep minutes) | 1.4 ms |
| allocated a tick | 546 KB | 525 KB |
| network, each client | 9.6 KB a game second | same |
| memory | 33 MB managed, 133 MB working set | 33 MB, 127 MB |
| save | 3810 KB in 200 ms, loaded in 1300 ms | 3810 KB in 205 ms, loaded in 770 ms |

`--hitches`: charting a system 17.6 ms to 0.8 ms; priming 54 to 38 ms; building 66 to 53 ms; waking after a day asleep 191 to 105 ms (worst 378 to 188); an economy minute 0.47 to 0.37 ms. A built system holds about 170 KB and saves about 65 KB.

What changed, every part checked by the fingerprint:
- **Work done ahead** (`sim/JumpAhead.cs`, tests "work done ahead"). When a ship starts charging for a star nobody has built, the system is generated and primed on a worker thread from the moment the charge would end; on arrival `Build` takes it if the clock and nothing else has moved. A sleeping destination is caught up a few of its five-minute steps a tick during the charge, with the clock set to the moment it will wake. What those steps read outside the system is noted (its traders in other systems' books, which systems are built, supply jobs held to it) and must still be so on waking; traders it sends to other stars are held back and sent on waking; a step that would send one to a system not built stops there. The books as they were are kept: saves hold them, and they are put back if the charge stops, the system wakes at another moment, or anything noted changes. Tests compare a world with `Foresee` on against one with it off, to the last digit, for a new system, a system asleep 20 hours, and a charge stopped and begun again with the system woken by somebody else.
- **Charts without the ground.** `World.Chart` builds a light chart: worlds, stations, wrecks and rocks, no camps or cities (which need terrain). A ground place in it is asked for from the full build. 18 ms to 0.7 ms.
- **The reach of a station's far boards** (`World.Within`): kept per star, mass and jumps; for a system just built it is worked out on a worker, and the routes of its first minute's boards come from there.
- **Economy minute**: traders' searches no longer make garbage (inbound by station, a port's spare goods once a search, stocks relaxed in place).
- Stars by id kept without a lock (the drive asks its route's ends every tick); the table of where every place will be next tick is used again, not made anew.

**Forgetting** (`sim/Forget.cs`, tests "forgetting"):
- A wreck nobody has changed (`Fresh`: its parts written out match a new one's from the seed) is left out of saves and made again on loading. At 32 players the save went from 3810 KB to 2023 KB (wrecks were 1786 KB of it); with 36 systems built, 2344 KB to 1461 KB. Saving takes the same time (about 35 ms warm).
- A system asleep longer than `World.ForgetAfter` (an hour) with nothing of anybody's in it (no ship, person, rover, base, rig, drop or job there, and no site renewed) lets go of its worlds, sites, caches and untouched wrecks: 154 of its 174 KB, in 0.5 ms. Its books stay, in memory and in saves, since its neighbours' traders still read them. Entered again, its worlds are made from the seed (about 17 ms, or on a worker while a ship charges for it), its untouched wrecks put back and its sites where they stood. A world that forgets and one that keeps everything save the same to the last character, before and after going back.
- What still grows with every system ever built is its books: about 35 KB each in a save and about 20 KB in memory. They cannot come back from the seed: a sleeping system's catch-up moves its timetables on but keeps its stocks and traders. Letting books go after, say, a month asleep and making the system afresh then would be a change to play, for the user to decide.
- `--fingerprint` saves with every wreck (`World.SaveAll`), so its hashes still compare with those from before.

**Fewer allocations.** A server tick at 32 players allocated 497 KB; now 280 KB: ship, site, hull, tier, bay and device lookups no longer make closures. `CBI_ALLOCS=1` with `--scale` lists what is allocated most (sampled by the runtime). Most of what is left is the network's messages (each encrypted into a new array) and strings.

**The client at scale** (`client/src/TesterPerf.cs`, `tools/shots.sh OUT perf-`): the chart panned across the whole disc, zoomed from the disc to 30 ly, panned across settled space and near home, the sky turned, and arriving at another star. Each prints the time between frames, the world's ticks and our drawing each frame, what the main thread allocates and what is allocated most. Under xvfb the frame time is the software renderer's (60 to 200 ms, shared with whatever else is running), so only our own code's numbers mean much: the world's ticks take about 0.5 ms a frame and our drawing about 1.2 ms. Fixed: the chart's worker made a dictionary and sorted lists for every pixel's claim (`Galaxy.ClaimAt`, now checked against the old way at 20,961 places in `--fingerprint`) and an array for every pixel's edge; panning near home made 1,100 collections of the young heap in 300 frames, now 40. Shader parameter names were made anew on every call, several every frame (`Sn.Of`). The main thread's allocation went from about 68 to 45 KB a frame (20 in the world's ticks, 16 in our drawing).

Still open: a station's first ground jobs place outcrops and crashes on the ground (20 to 60 ms the first time; it reads the world's caches, so it cannot simply go to a worker). Measured 23 December: `PlacesNear` over a camp's 30 km takes 1 to 4 ms warm (10 to 16 places); most of the rest is building each chosen outcrop's rocks and seams (`Outcrop`, 1.5 to 4 ms each, for an assay job's ores), once per job on the board. Not changed: making it cheaper without changing what is generated needs the outcrop's terrain sampling made cheaper or moved off the tick, which is not a small change; the save is still written out on the server's main thread (about 35 ms at 32 players); bases in sleeping systems (now run for a week) are not in the load test; real frame times need a run on a desktop with a GPU of its own.

## Open
- **The galaxy is not played.** Its scale, the kinds' shares, the territory layout and the planner's weights are first guesses.
- **A full Pelican** (5.0 ly) cannot cross home's neighbourhood (it takes about 5.5 ly). Either that is the price of a hauler, or `Local` goes up to about 0.006, or the Pelican's reach does.
- **Wild systems** are mostly empty (see "Inside a system"): 14% have a station, a Drift den among wrecks.
- **Names.** Given names repeat (about 10,000 combinations for about 100,000 settled stars); search lists them all, nearest first. Catalogue names are unique.
- **The chart's plane.** The chart shows a cube round a plane. The height of a star is only shown by the slab (no 3D view). A rotating 3D view is the natural next step.
- **Far bright stars.** The sky shows real stars to 80 ly. Brighter ones further off (giants, B stars) are left to the shader's background.
- **The Milky Way lies along the ecliptic** of every system, because the chart's axes are the systems' axes. Tilting the galaxy against the systems would make the sky more natural, but every place that uses chart directions would have to turn with it.
- **Ground work in a sleeping system** stops after 24 h. A player with a base in each system has to visit to keep both going: by design for now, worth a playtest.
- **Freight hand** supplies (rods, air bottles): bought at the system's own prices since 23 December (`World.FreightPrice`); list price × 1.3 only where no station there has them.
- **Base computers** do not run while their system sleeps.
- **Threads.** With systems split across clients, the client's worker threads (ground, cities) read `World.Sys`, which follows the context. That is safe while one system is shown, but it is worth a look if a host shows one system and serves another.
- **Pose anchor.** The client's pose anchor may jump for a frame at the moment of a jump. The tunnel hides it.
- **Not played.** Range, fuel price and the 12 s charge have not been played. They are first guesses.

- **Generated systems are not played.** The character weights, the share of wild systems with anything in them, and the rare goods' prices are first guesses.
- **Belt clusters that run out** are replaced round a planet, not in the belt.

## Decisions (22 December)
- The galaxy is real-sized (tens of billions of stars), made only where asked; home's density is the Sun's. The first neighbour keeps its old id `s1` (not a cube id), so old saves need no upgrade.
- Star ids name their cube; star names are given names in settled space and catalogue names everywhere, so any star can be found without an index of the galaxy.
- Routes longer than 60 ly are planned a little greedily (at most 1.2 or 1.5 times the best), so a route across the galaxy takes milliseconds.
- Traders between the stars go only to systems already built.
- Arrivals come in close, by the star, Elite style (above). A first try put them just outside the main station's world; the user chose the star instead.
- Range falls with the cube root of mass: kept.
- The gravity-well limit stays at 3 mm/s². A round trip is a supercruise from the star to the station, docking, and a climb out of that world's well before the next jump; a tighter limit would make the climb from a gas giant's moons tedious, a looser one would let ships jump from beside a station.
- Ground machines outside home: they work everywhere; asleep, by the same rules for the same 24 h as the economy, then still.
- Catch-up: by the economy's own rules, capped, never faster than awake (above).

## Fuel stops, hull drives, a week for bases (23 December)
- **Fuel stops.** A course is planned on the fuel a ship can actually get (`sim/RouteFuel.cs`, the labelled search in `Galaxy.Fueled`). Any star with a station in orbit sells fuel (`Galaxy.Fuelled`, remembered per star). That is worked out without building the system: its worlds and character (`StarSystem.Sketch`, about 0.01 ms) and the first rolls of its station plan (`StarSystem.Plan`, split out of `Settle` with the same dice in the same order). A test checks the answer against systems built in full. The search carries the fuel left; a star that sells fuel fills the tanks; no jump may burn more than is left. Fuel is counted at the ship's heaviest (full tanks) and her fuel rounded down to `FuelStep` = 5, so a plan is never too hopeful. The legs where she must fill up are marked (`Leg.Refuel`): a ring and "fuel" on the chart, "Fill up at" in the route list. The drive will not jump from a fill-up star until the tanks are full, and says whether a star is out of reach or only out of reach on the fuel sold on the way. A Kestrel's 100 fuel is about 16 ly, so a 160 ly course has about 13 fill-ups; it plans in about 25 ms.

- **Hull drives.** `HullDef.Drive` multiplies a hull's reach (fuel still follows mass). The Pelican's is 1.15: a full hold reaches 5.76 ly, enough to leave home's neighbourhood.
- **Bases asleep for a week.** `GroundAwake` is now 7 days (the user's call), for bases, extractors and parked rovers together. The freight hand still waits for somebody to come, so a base asleep makes no more than one awake.
- **The jump autopilot fills up** (`sim/JumpFill.cs`): at a leg marked for fuel with the tanks not full, it hands over to the docking autopilot for the nearest station that will have her, buys a full tank with the owner's credits on docking (as "fuel" at the desk does, air and water too), launches, and takes up the course once clear. Too few credits holds the course with a radio line; the pilot taking the controls ends it.

- **Decision (23 December): a visited system's books are kept for ever.** Stocks, traders and boards, about 35 KB of save each, stay as players left them. This only grows with systems actually visited: a few MB for a solo career, about 350 MB at 10,000 on a busy server. Revisit if a long-running server shows it matters. The option then is to relax a system's economy back to its natural state after about a month of game time with no visitors.

## The Anchor: the black hole at the middle (23 December)
The galaxy now has what most real ones have at their centre: a supermassive black hole. It is called the **Anchor** (catalogue Kabeloph MD-Q 250-4093), at `Galaxy.Centre`, 26,000 ly from home. It is a fixed star like home and its neighbour (`Galaxy.Hole`, made in `sim/Hole.cs`). No other star is made within 2 ly of it, and the catalogue number it takes was never given before. So every other star, name and system is exactly as before, and the world fingerprints did not change.
- **Numbers** (`Hole`): 4.0 million suns, about Sagittarius A*. Schwarzschild radius rs = 1.18e10 m, 0.079 AU. Gravity is Paczyński–Wiita, GM/(r−rs)², and only for this body (`StarSystem.HolePull`). It gives the real last stable orbit at 3 rs and a plunge inside it, and plain Newton far out. Orbits there (`Hole.Orbit`) use the same law.
- **Arrival.** A jump drops a ship 200 rs out (15.8 AU) on a circular orbit at 0.05 c, where the pull is 96 m/s². The hull sits at about 385 K, and the drive can charge and jump out again.
- **Heat.** The disc (3 to 28 rs, 160 suns) warms the hull as starlight does (`Hole.Skin`). It passes 1500 K, where the hull starts to burn, at about 12 rs (0.9 AU), and reaches about 3000 K at 3 rs. Radiation hurts the crew inside 8 rs. Supercruise is spared the disc's heat and light (the field carries the ship through), warns inside 15 rs, and is caught at its floor, 3 rs: "Drive overwhelmed". See "Falling in" below.
- **Nothing there:** no worlds, no stations, no fuel (`Fuelled` false, `Wanted` 0). Six S-stars ("Anchor S2" and on) orbit at 700 to 4000 rs on steep, eccentric orbits.
- **Discovery.** The first survey pays a 2,500 cr bonus per scanned body, so about 535,000 cr with one S-star. Charting it again pays a share of that, as anywhere else. The sensors say what it is on arrival (`HoleHello`).
- **Routes:** the planner reaches it like any star with no fuel. From a fuel star 2.4 ly away it is one jump there and one back. With empty tanks there is no route.
- **Look** (`client/src/HoleView.cs`, `client/shaders/hole.gdshader`): a full-screen layer drawn after the solid parts, before the transparent ones. Each pixel's light is traced back past the hole. Far out it uses the weak-field bend. Inside 40 rs it integrates the null geodesic (x'' = −1.5 h² x / r⁵). That gives the black shadow, the photon ring, the far side of the disc bent up over the top and under the bottom, and the sky smeared round it.
  - The disc is a thin Shakura–Sunyaev profile with flowing noise. It is lit by Doppler beaming and gravitational redshift (g⁴ toned to 3 and the colour shift to 55%, for the realist look), so the approaching side is bright and the receding side dim and red.
  - Behind it, it bends the picture already drawn (the stars by the hole are drawn solid so they bend too), and where the bent light leaves the screen it uses the same sky (`skyfn.gdshaderinc`, shared with `sky.gdshader`).
  - Once the disc is under about 12 pixels across, a soft warm point takes its place.
- **The sky near the core** (`SpaceStars.cs`, `skyfn.gdshaderinc`): from home only a faint knot at the heart of the bulge. Within the bulge the glow spreads round the sky and the stars crowd.
- **Chart:** a marker and "the Anchor, black hole". At galaxy scale the old "Galactic core" label stays.
- **Sound** (`SfxAbyss.cs`, `HoleSound.cs`): a synthesised rumble with two tones a beat apart (31 and 33.5 Hz). It is faint at arrival and fills the cabin close in.
- **Tests** (`tests/Hole.cs`, "the black hole at the middle"): where it is, determinism and finding it by name; the pull and orbit; a safe arrival by a real jump; heat, radiation, the horizon and the plunge inside 3 rs; supercruise into it; the discovery and its pay surviving a save; no fuel, with routes coping.
- **Shots** (`client/src/TesterHole.cs`): `hole-arrive`, `hole-close`, `hole-edge`, `hole-above`, `hole-neighbour`, `hole-far`, `hole-chart`, `hole-chart-wide`. GPU time a frame on an RTX 2070 Super under xvfb (`CBI_COST=1`): about 8 ms at arrival, 13 to 20 ms with the disc filling the view (a shared, noisy GPU; the lens is about 5 ms of that), and nothing when it is off screen.

## Falling in (23 December, `sim/Fall.cs`, `client/src/Fall.cs`, `MainFall.cs`, `FallView.cs`, `SfxFall.cs`, `client/shaders/fall.gdshader`)
At 4 million suns the trip from the horizon to the middle takes about 26 s of the pilot's own time, so the end is shown at roughly that length.
- **The point of no return** (`Hole.Past`): inside the last stable orbit (3 rs), moving inward with less angular momentum than the least circular orbit has, a ship is lost. So is any ship inside 1 rs, and a ship whose supercruise reaches the 3 rs floor. Before this, every dive burned up at about 12 rs and nobody could reach the horizon.
- **Nobody survives** (`World.Fell`): the ship is destroyed with no wreck to find, and everyone aboard dies, suited or not, inside or outside the hull. Cause: "your ship fell through the event horizon of the Anchor". Nobody is thrown clear, and rescue never comes.
- **Insurance pays.** The policy covers loss anywhere, and the Anchor is not excluded, so a ship lost there is insured like any other: "She was insured". The claim costs the usual excess at a station. A respawn where there is no station (the Anchor has none) goes to the last station used, else home. That code used to throw.
- **The sequence** is presentation only, on each client. The sim has already decided the loss. It starts on the "death" event when the cause is the horizon and plays for 24 s from the cockpit. No input steers. A first viewing cannot be skipped. On later ones, Esc or Start skips after 10 s (`Settings.FallSeen`). Then the usual death screen and respawn follow. Everyone aboard sees it, each from their own place.
  - 0 to 3 s: the shadow fills the lower view. The disc's gold light is bent over its edge, and the sky is smeared round. Small creaks.
  - 3 to 7 s: the ship tips over the edge. The disc streams by in gold streaks, and the stars stretch and race (the clock outside running fast).
  - 7 to 10 s: the universe gathers overhead into a shrinking circle with a bright rim, turning white and then blue (the blueshift). The disc's light dies away, the cabin goes cold and blue, and the ship's power flickers.
  - 10 to 17 s: past the horizon the circle shrinks to a bright blue coin of the whole sky. Thin spiralling streams of the last gas fall with the ship. Creaks become groans, the screens die, and the power goes at 16.4 s.
  - 17 to 19.6 s: the tide. The circle is drawn out into a vertical thread of light, brightest along its spine, and the cabin shakes.
  - 19.6 s: silence. One last point of light hangs in the dark.
  - 21 to 24 s: a single low tone fades, and the cabin fades to black.
- **Drawing it** (`fall.gdshader`): a full-screen layer behind the cockpit. For each pixel it takes the direction seen by a hovering observer at radius r (squeezed by the fall's schedule). It traces the light back by Binet integration (u'' = −u + 1.5u²) through the disc and the plunging streams, then out to the sky with a blueshift (1/sqrt(1−1/r)). The escape cone (sin ψ = (3√3/2)·sqrt(1−1/r)/r) gives the circle's size and rim.
  - The heat, glow and gas code is shared with `hole.gdshader` (`holefn.gdshaderinc`).
  - The cabin's lights follow the disc and then the cold circle, and the ship's lights and screens fade with its power (`ShipViewFall.cs`).
- **Sound** (`SfxFall.cs`, synthesised): the low rumble swells and climbs. The hull groans and cracks at each creak. A cold chord rises from 9 s, a rushing noise toward the tide, then silence at 19.6 s and one 196 Hz tone dying.
- **From outside** (`client/src/MainFallOutside.cs`, drawing only): a watcher sees what light climbing out of the well would show. The lost ship's own view is kept, lit as it was.
  - She falls away toward the shadow, quickly at first, then seems to slow and creep up to its edge without ever crossing it. The edge is found by the same steps the lens shader takes (`LostShadow`), so she meets the edge it draws.
  - Her light reddens and dims together. The hole's rs/c, about 40 s, is pressed into 13.5 s: the whole lit hull is multiplied toward orange, then deep red, then black (an overlay, so her lighting and detail stay).
  - Any blinking light on her (a distress beacon) blinks slower and slower until it stops.
  - Near the edge the lens flattens her along the rim and a soft red glow smears there. A faint second picture shows on the opposite side of the ring.
  - She ends as a frozen red smudge pressed onto the shadow's edge, and is gone.
  - The disc, bent all round the sky this close, lights her watcher's side through a light of her own (render layer 12).
- **Tests** (`tests/Fall.cs`, "falling into the black hole"): the fall is deterministic (two identical worlds lose the ship on the same tick, with the same save); a circular orbit inside 3 rs is not lost; supercruise in warns and is caught at its floor; nobody survives, suited inside, suited outside, or in the seat; insured and uninsured losses; and a save made after the loss.
- **Shots** (`client/src/TesterFall.cs`): `fall-00` to `fall-12` (0.4 to 23.4 s), `fall-outside-0` to `-5` (0 to 12 s), `fall-outside-film` (14 s at 24 frames a second, by name only), and `fall-film` (24 frames a second of the whole sequence, 1280×720 JPEGs; asked for by name only). GPU time a frame on an RTX 2070 Super under xvfb (`CBI_COST=1`): see `docs/status.md`.

