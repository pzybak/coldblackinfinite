# Planetary landing: a plan

Agreed 16 December 2026: airless landings first, with groundwork for air next; heavy worlds wait for a better ship; the feel of the descent to be tried and tuned; the ground realist lunar. Stage 1 is built (see below). The design document says: planets you can walk on, **seamless landing anywhere with no loading screens**, real rotation for day and night, ground vehicles later, bases later, and most planets barren.

## What exists to build on
- **Bodies at full scale.** `sim/StarSystem.cs` makes 5 to 8 planets and their moons from physics. Rocky planets are about 0.5 to 1.5 Earth radii (3,000 to 10,000 km), moons about 1,000 to 2,500 km. Each has a radius, mass, spin, tilt, temperature, an `Atmosphere` flag and a seed. Positions come from the clock.
- **Ships feel gravity from every body** (velocity Verlet in `sim/Flight.cs`). Hitting a body's radius today is a crash, or a bump for a ship marked safe.
- **Supercruise** locks out below 1.11 radii and slows near bodies. For a 6,000 km planet it drops you about 660 km up.
- **Frames.** Players walk in a moving frame: a ship or a site (`FramePose` in `sim/Player.cs`). Bodies are not frames yet.
- **Drawing.** Planets are spheres with a noise shader (`client/shaders/planet.gdshader`), placed at their true angular size but pulled in to 26 km and beyond so the depth buffer holds them. Everything is drawn relative to the eye from doubles, which is already a floating origin.
- **What a Kestrel can lift.** Main engine 22 m/s², reverse 14, side and vertical thrusters 9 m/s². Its belly thrusters cannot hover it on an Earth-sized world (9.8 m/s²). Surface gravity here runs from about 0.8 m/s² on small moons to 18 m/s² on the heaviest rocky planets.

## The plan in stages
Each stage is playable on its own, as the design asks ("inside-out").

### Stage 1: an airless moon you can fly down to
- **Terrain heights in the sim.** One deterministic function, `Height(body, direction)`, built from the body's seed in plain C# doubles: big basins, craters by size class, ridges, fine noise. The server and every client compute the same ground, so no terrain is ever sent over the network. Its cost must be measured early, because collision calls it every tick.
- **Drawing the ground.** A cube-sphere split into a quadtree of chunks, each a mesh built on a worker thread from the same height function. Chunks are finer near the camera, with skirts to hide seams between levels. Positions stay relative to a chunk origin, so single-precision Godot holds up; no double-precision engine build is needed. The existing far-away sphere shader hands over to the chunks as you come down, matching colour so the change does not show.
- **Getting down.** Let supercruise go much lower over a body, its speed falling with altitude, and drop out a few tens of kilometres up. The last stretch is on thrusters and takes a few minutes, not an hour.
- **Hitting the ground.** Ship collision against terrain heights under the hull, using the same contact and damage rules as station walls. A cockpit readout of altitude, vertical speed and ground slope replaces the pad view when over a body.
- **Done when** you can fly from a station to the home planet's moon, skim its surface and crash into a crater wall.

### Stage 1 as built (17 December 2026)
- **Heights:** `sim/Terrain.cs`, one per body (`Body.Land`), seeded from the body. Two to five great basins, most flooded flat and dark (maria, `Spot.Mare`); craters in 13 size classes from about 60 km across down to a few metres, each class in a 3D grid of cells so only the eight cells round a point are looked at, deep bowls when small and shallow flat floors with central peaks when large, worn by age, young ones with bright ejecta (`Spot.Fresh`); ridged hills; fine noise, rougher under 400 m. Fewer big craters on the flooded plains. `Height(n, detail)` skips everything finer than `detail`, which is how meshes and coarse checks save time; `Normal`, `Relief` (a hard bound for collision), `Peak` (a sampled guess for drawing), `Finer(detail)` (how much finer detail could add), `Tone` (soil patchiness, drawing only).
- **Cost:** about 3.3 µs a height at full detail, 1.8 µs at 500 m detail, 0.03 µs for basins alone (test "terrain heights are the same every time…"). Collision looks once under the middle of the ship at 64 m detail and only tests the eight hull spheres when within reach of the ground, so a ship cruising a kilometre up costs about 2 µs a tick.
- **Getting down:** `sim/Surface.cs`. Supercruise works down to `ScFloor` (25 km over the mean radius, or the top of the air if higher), at `ScRate` (0.2 per second) times the height above that floor but never under `ScLow` (1,200 m/s). Under the floor it drops out ("Dropping out over …") moving with the ground. From 400 km straight in to drop-out is about 30 s. Stars keep the old rule (0.12 radii, 30 km/s).
- **The ground frame:** below `GroundFrame` (60 km) over a landable body, flight assist holds the ship still against the turning ground, with gravity fed forward so it does not sag, and the flight display says "relative to" the body.
- **Hitting the ground:** every hull sphere against the ground under it, through the station-wall rules: a bounce, drag along the hull, damage over 2.5 m/s, injuries over 9 m/s, destroyed at no hull. The collision warning uses the ground height under the ship.
- **Drawing:** `client/src/GroundView.cs`, `client/shaders/ground.gdshader`. Below 0.3 radii the body is drawn as a cube-sphere quadtree of 32×32 chunks, split when the eye is nearer than `SplitK` chunk widths (2.2, 1.8, 1.4 by picture detail), built on worker threads, six handed to the renderer a frame, pooled, with skirts. Positions come from doubles every frame, interpolated between ticks, and far ground is scaled toward the eye to end within 215 km (other bodies are pushed out to 232 km behind it). Each vertex has its sun shadow marched through the heights, so shadows reach kilometres; the near ship's shadow comes from the ordinary shadow map. Light is half Lommel-Seeliger, so the disc stays flat-lit like the Moon. The far sphere (`planet.gdshader`) wears a 2048×1024 map baked from the same heights and colours once the eye is within 120 radii, and far chunks blend into that map, so the hand-over does not show.
- **Instruments:** `client/src/GroundNav.cs`: in the ground frame the navigation display shows altitude over the ground below, sinking or climbing, speed across, the slope under the ship, time to the ground at this rate, and a height tape.
- **Air (data only):** `sim/Air.cs`. Pressure, scale height, surface temperature, molar mass, gases and colour for every body, from its mass, temperature and the old `Atmosphere` flag, on a random stream of its own so every older number is unchanged (a test checks a fingerprint of 40 systems). `Air.Density(body, altitude)`; `World.AirDrag(ship)` acts in flight and is zero for airless bodies and above any air. `Body.Landable`: airless, rocky or icy, under 6.5 m/s². The map's side panel says what the air is and whether, or why not, a body can be landed on.
- **Trying it:** playtest "Down to a moon" (`test moon`) starts in a 40 km orbit over `World.FirstLanding()`: the home planet's moon if it has a landable one, else the nearest landable moon, else the nearest landable body. Scenes `tools/shots.sh OUT gr-`.
- **Tuning:** `ScFloor`, `ScRate`, `ScLow`, `GroundFrame` in `sim/Surface.cs`; `Air.LandG`; `Terrain.Classes`, `Step`, `Rough`, `RoughMare`, `FinestCrater`, `FinestNoise`; `GroundView.SplitK`, `Take`/`Leave`, `FarFit`, `Finest`, `ApplyPerFrame`, `SunDrift`; colours in `GroundView.Paint`.
- **Not yet:** boulders (small rocks would need a collision answer too); geomorphing between levels (chunks pop slightly when they split); shadows on the far sphere; landing gear and standing on the ground (stage 2).

### Stage 2: landing and walking
- **The body as a frame.** A planet or moon becomes a frame like a ship: it turns with the body's spin, so a ship standing on it stays put while the stars wheel overhead.
- **Landing.** Landing gear (the Kestrel already has a gear model), a "Landed" state like "Docked" that parks the ship in the body's frame, and an autopilot that sets her down on flat ground. Taking off undoes it.
- **On foot.** Walking on height-field ground instead of only boxes, real local gravity (jumps are long on a moon), the sun moving across the sky, surface temperature from the body's heat and the time of day, and the suit as the only air.
- **Bodies too heavy to land on** are marked as such on the map. Either the Kestrel stays off anything heavier than its belly thrusters can hold (about 0.6 g with margin), or it gets stronger vertical thrusters. **This is your call.**
- **Saves and multiplayer** come along at this stage: landed ships and people on surfaces are ordinary state, and the ground is rebuilt from the seed.
- **Done when** two players can land side by side on a moon, walk out, and fly home.

#### Stage 2 design, worked out after stage 1
- **Body frames.** `FramePose` learns a third kind of id, the body ("home/b3"): position from the clock, rotation `World.BodyRot`, velocity `SurfaceVel`. A player or a ship can then have a body as its frame, exactly as people now have a ship or station. Nothing else about frames changes, so drawing, networking (`Rel` in the client snapshots) and saves follow.
- **Landed state.** A new `DockState.Landed`, like `Docked` but parked in the body frame: `Ship.LandedAt` (body id), `LandPos` and `LandRot` in body axes. Each tick a landed ship's world pose is worked out from those, so she turns with the ground and costs nothing. The gear (the model already has it) comes down below 200 m or with a key; touching down with all three feet on ground under 15° of slope at under 2 m/s down and 1 m/s across lands her; anything worse is today's collision. Taking off: thrust up, or the launch key, back to `Free` with the ground's velocity.
- **Feet.** Three gear points (nose, two mains) replace the hull spheres' lowest points when the gear is down: springs against `Terrain.Height` with damping, so she settles on a slope and rocks a little. The settled pose is kept in body axes.
- **Set-down autopilot.** Mode 4 "land": pick the flattest spot within 300 m from a ring of `Normal` samples, hover over it, descend at 5% of height per second, slowing to 1.5 m/s under 20 m.
- **Walking.** `Player` on a body frame walks on `Terrain.Height` (feet against the ground under them, slope limit 35°), with local gravity `SurfaceG` (long, slow jumps on a moon), and the suit as the only air. The airlock opens to the body frame: stepping out moves the player from ship frame to body frame. Boulders become worth adding here (positions from a hash, shared by collision and drawing).
- **Sky.** The sun moves with `BodyRot`; the client's `Sun` already follows it. Surface temperature from `Body.SurfaceT` and whether the sun is up, fed to the suit's warmth.
- **Saves and multiplayer.** Landed ships and people on bodies are ordinary state; the ground is rebuilt from the seed. `SaveUpgrade` needs nothing because old saves have no landed ships.
- **Heavy worlds.** `Air.LandG` stays 6.5 m/s² for the Kestrel; a ship class with stronger belly thrusters raises it per ship (`Ship.LiftG`) when other hulls exist.

### Stage 3: a reason to land
- **Deposits** placed from what the body is made of, for the hand drill and extractors that already exist.
- **Surface wrecks and ruins** for salvage, reusing the derelict system.
- **A small planetary outpost with a pad** that lowers the ship in, as the design asks of planet ports, and that trades.
- **Contracts that go to surfaces.** Planetary production feeds station economies, which is the direction you set for the economy.

### Stage 4: atmospheres
- Scattering light (MIT Godot shaders exist to start from), drag and heating on the way in, clouds, weather from the body's physics, and sound that comes back when there is air.
- This is the hardest stage and should wait until airless worlds feel right. Elite Dangerous shipped airless landings years before atmospheric ones.

### Later
Rovers (first, as decided), then bikes and haulers, then bases, life and settlements from the civilisation layer.

## Questions for you
1. **Start airless?** I suggest an airless moon of the home planet as the first landing target.
2. **Heavy worlds:** keep the Kestrel off them, or give her more lift?
3. **The descent:** is supercruise reaching low over a body, then a few minutes on thrusters, the right feel? The alternative is a separate "orbital glide" mode like Elite's.
4. **Look of the ground:** how far should it go toward real lunar terrain (regolith, boulders, sharp shadows), given the realist style?
5. **One more stop first?** Should planets wait until the sound pass or the open playtest items are done, or start now?

## Risks to test early
- The height function's cost per tick on the server with many ships near the ground.
- Seams and popping between terrain chunks, and the hand-over from the far sphere.
- Shadow quality across kilometres of ground with one sun.
- A 1:1 scale moon is mostly empty: travel times and what fills them.

## Sources
- [Godot docs: large world coordinates (double precision, origin shifting)](https://docs.godotengine.org/en/stable/tutorials/physics/large_world_coordinates.html)
- [Godot blog: emulating double precision on the GPU for large worlds](https://godotengine.org/article/emulating-double-precision-gpu-render-large-worlds)
- [Procedural Planet, Chunked LOD (Godot 4, MIT): quadtree, cube-sphere, origin shifting](https://godotengine.org/asset-library/asset/4942)
- [hoimar/planet-generator (Godot)](https://github.com/hoimar/planet-generator)
- [Cube-sphere seam issues (RPI student paper)](https://www.cs.rpi.edu/~cutler/classes/advancedgraphics/S23/final_projects/gunthz_nelsoe7.pdf)
- [Zylann's Atmosphere shader for Godot 4 (MIT)](https://godotengine.org/asset-library/asset/2002)
- [Extremely Fast Atmosphere (Godot)](https://godotengine.org/asset-library/asset/4218)
- [PC Gamer: how Frontier rebuilt a galaxy's worth of planets for Odyssey](https://www.pcgamer.com/heres-how-frontier-rebuilt-a-galaxys-worth-of-planets-for-elite-dangerous-odyssey)
- [Frontier forums: notes from the Odyssey planetary tech livestream](https://forums.frontier.co.uk/goto/post?id=8957363)
- [Frontier forums: planets start as cubes of patches, made spherical with a terrain offset](https://forums.frontier.co.uk/goto/post?id=8966428)
