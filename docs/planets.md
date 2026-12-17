# Planetary landing: a plan

Draft, 16 December 2026. To be agreed before any code is written. The design document says: planets you can walk on, **seamless landing anywhere with no loading screens**, real rotation for day and night, ground vehicles later, bases later, and most planets barren.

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

### Stage 2: landing and walking
- **The body as a frame.** A planet or moon becomes a frame like a ship: it turns with the body's spin, so a ship standing on it stays put while the stars wheel overhead.
- **Landing.** Landing gear (the Kestrel already has a gear model), a "Landed" state like "Docked" that parks the ship in the body's frame, and an autopilot that sets her down on flat ground. Taking off undoes it.
- **On foot.** Walking on height-field ground instead of only boxes, real local gravity (jumps are long on a moon), the sun moving across the sky, surface temperature from the body's heat and the time of day, and the suit as the only air.
- **Bodies too heavy to land on** are marked as such on the map. Either the Kestrel stays off anything heavier than its belly thrusters can hold (about 0.6 g with margin), or it gets stronger vertical thrusters. **This is your call.**
- **Saves and multiplayer** come along at this stage: landed ships and people on surfaces are ordinary state, and the ground is rebuilt from the seed.
- **Done when** two players can land side by side on a moon, walk out, and fly home.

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
