# Galaxy: more than one star

Built 22 December. The home system and one generated neighbour, a jump drive, a star chart with a route planner, systems that sleep, and per-system saves and network. Everything is built so that `Galaxy.Count` can grow without code changes; only the neighbour is generated for now.

## The chart (`sim/Galaxy.cs`)
- `Galaxy.Of(worldSeed, n)` lays out `n` stars from the world seed. Nothing on it is saved.
- **Home** is `home`, at the origin. It keeps the world seed, so home is the same system it always was.
- **The neighbour** is `s1`, 4 to 5 ly away (`NearLo`, `NearHi`). Every hull reaches it fully loaded.
- **Further stars** (`s2`, `s3`, ...) are scattered on a thin disc about `Spacing` = 5 ly apart, never closer than `MinSep` = 2 ly to each other.
- **Seeds and names.** A system's seed is `Rng.Hash(world, "star:" + id)`. Its name is the name its generator gives its star, so the chart and the system always agree.
- **Directions in the sky.** The chart's axes are the same as every system's own. A star that lies along +X from here is seen along +X in this sky. Arrivals use the same rule.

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
- **Station owners.** The neighbour's stations belong to the same powers as home's (`Civ.Flags`). The names are shuffled by the star's seed. No faction behaviour was added for this.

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

## Route planner
`JumpDrive.Route(galaxy, from, to, mass)` is Dijkstra on fuel. Ties go to fewer jumps. Every leg must be within range at the given mass, and the mass is held constant along the route. It returns null when no route exists. It is tested against Bellman-Ford on 400 stars.

## Star chart (`client/src/StarMap.cs`, bind N, or the "Star chart" button on the map)
- **The view.** The chart is seen from above the galactic plane. It shows light-year rings, the drive's reach at the current mass, each star's distance and fuel, and the route to the selected star.
- **The side list.** It shows the route's legs with distance and fuel, warns when the fuel aboard is short, and has "Set jump course" and "Clear course" buttons.
- **Mouse.** Double-click a star to set the course.

## In the sky (`client/src/SpaceStars.cs`)
- Every other star within 30 ly is a billboard 200 km out, in the star's colour. Its brightness falls off with distance.
- When the system changes, the client rebuilds the sky, bodies, ground and air (`client/src/MainStars.cs`). The jump tunnel hides the rebuild.

## Trade across systems (`sim/Abroad.cs`, built 22 December)
Written for many stars; tested with the two there are. All numbers are named first guesses in `FarTrade`, not balanced.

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
- **No profit from sleep** (tests in `tests/Abroad.cs`, beside "sleeping is no shortcut" in `tests/Galaxy.cs`):
  - prices: a waking system reruns its economy (the lead's catch-up), so a shelf bought out (or flooded) and left to sleep refills (or clears) no faster than awake;
  - contracts: a job held expires on the world's clock whatever its system is doing, cannot be handed in a moment late, and a board's lapsed work is gone when its system wakes;
  - traders: each trader is in exactly one place (a system's books or one inbound list), and the goods out equal the goods in plus those between the stars, through sleep, waking and a save.
- **Career bot.** Every dozen trips or so the bot takes a job to the next star off the board if there is one (a long haul or a dispatch), and otherwise buys what sells best there. It jumps, docks, hands the job in, sells and refuels, buys what sells best at home, jumps back and docks (`tests/CareerStars.cs`). `Career.Far` runs one such go in seconds; the test "the career bot takes a contract to the next star…" runs it.

## Saves and network
- **Saves.** `SaveData.Systems` holds every system except home: its id, its books and when it fell asleep. Home's books stay in `Econ` as before. Systems are rebuilt from their seed. Ships and players bring theirs back on load, even from a save without the list.
- **Saves (22 December):** contracts to other systems are ordinary contracts with a `To` in another system; news (`Economy.Heard`), traders between the stars (`Economy.Inbound`) and the counts in and out are saved with each system's books.
- **Network (protocol 14; 13 before trade across systems).** Traders carry `Abroad` and `Home`, price lists `Via`.
  - The server enters each client's system before it builds that client's update. It sends only that system's ships, people, rovers, modules, traders (`t:sys`) and world blob (`w:sys`).
  - A client's mirror runs only the system it is looking at.
- **Traffic control.** Each power's traffic control hails a ship arriving in its space, keyed by system and power. Coming up on a Charter station at the neighbour is a new hail even after Charter space at home.

## Tests (`tests/Galaxy.cs`)
They cover:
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

Shots: `starchart`, `jumpcharge`, `jumping`, `arrive`, `arrivesun`.

## Open
- **Ground work in a sleeping system** stops after 24 h. A player with a base in each system has to visit to keep both going: by design for now, worth a playtest.
- **Freight hand** supplies (rods, air bottles) are still bought at list price × 1.3, not from the system's books.
- **Base computers** do not run while their system sleeps.
- **Threads.** With systems split across clients, the client's worker threads (ground, cities) read `World.Sys`, which follows the context. That is safe while one system is shown, but it is worth a look if a host shows one system and serves another.
- **Pose anchor.** The client's pose anchor may jump for a frame at the moment of a jump. The tunnel hides it.
- **Not played.** Range, fuel price and the 12 s charge have not been played. They are first guesses.

## Decisions (22 December)
- Arrivals come in close, by the star, Elite style (above). A first try put them just outside the main station's world; the user chose the star instead.
- Range falls with the cube root of mass: kept.
- The gravity-well limit stays at 3 mm/s². A round trip is a supercruise from the star to the station, docking, and a climb out of that world's well before the next jump; a tighter limit would make the climb from a gas giant's moons tedious, a looser one would let ships jump from beside a station.
- Ground machines outside home: they work everywhere; asleep, by the same rules for the same 24 h as the economy, then still.
- Catch-up: by the economy's own rules, capped, never faster than awake (above).
