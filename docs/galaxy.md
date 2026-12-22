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

## Trade across systems
- **Own books.** The neighbour has its own stations, books and contracts, from the same economy code, so its prices differ from home's.
- **Contracts** do not cross systems. A contract's places are all in the system of the board it is on.
- **Prices you know.** Price lists you have heard stay known after you jump, but only the current system's map lists them.
- **Career bot.** Every dozen trips or so the bot buys what sells best at the neighbour and jumps. It docks, sells and refuels there, buys what sells best at home, jumps back and docks (`tests/CareerStars.cs`).
  - One game day on seed 7: 23 jumps, 11 runs, about 160 s and 32 fuel per jump, no issues.

## Saves and network
- **Saves.** `SaveData.Systems` holds every system except home: its id, its books and when it fell asleep. Home's books stay in `Econ` as before. Systems are rebuilt from their seed. Ships and players bring theirs back on load, even from a save without the list.
- **Network (protocol 13).**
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

Shots: `starchart`, `jumpcharge`, `jumping`, `arrive`, `arrivesun`.

## Open
- **Ground machines only at home.** Rovers, extractors, base modules, rover hire, rounds and wear run on home's clock. Outside home, setting one down or hiring one is refused with a radio line ("The claims registry has no office in ... yet").
- **Raiders and squatters** only live at home.
- **Threads.** With systems split across clients, the client's worker threads (ground, cities) read `World.Sys`, which follows the context. That is safe while one system is shown, but it is worth a look if a host shows one system and serves another.
- **Pose anchor.** The client's pose anchor may jump for a frame at the moment of a jump. The tunnel hides it.
- **Not played.** Range, fuel price and the 12 s charge have not been played. They are first guesses.

## Decisions (22 December)
- Arrivals come in close, by the star, Elite style (above). A first try put them just outside the main station's world; the user chose the star instead.
- Range falls with the cube root of mass: kept.
- The gravity-well limit stays at 3 mm/s². A round trip is a supercruise from the star to the station, docking, and a climb out of that world's well before the next jump; a tighter limit would make the climb from a gas giant's moons tedious, a looser one would let ships jump from beside a station.
- Ground machines outside home: being made to work everywhere.
- Catch-up: by the economy's own rules, capped, never faster than awake (above).
