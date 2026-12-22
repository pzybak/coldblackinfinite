# Visual style: worn industrial realism

Everything should look as if a company built it to a budget, and people have worked in it for twenty years. The Kestrel, inside and out, is the benchmark. New work should hold up beside them.

## Rules

- **Shape:** no bare boxes. Edges are bevelled, panels have thickness, gaps, fixings and a reason to open. Detail sits at three sizes: structure, panels, hardware.
- **Purpose:** pipes and cables start and end somewhere. Handles are where hands go, kick plates where boots go.
- **Wear:** paint goes first on exposed edges, dirt collects in corners. `art/kit.py` works out both, so no hand painting is needed.
- **Light:** every light has a visible fixture. Rooms are readable when powered. Dark is for power cuts and wrecks.
- **Reflections:** a room with bare metal needs a reflection probe, or the metal goes black.
- **Colour:** muted paint and bare metal. Saturated colour is for signs, warnings, controls and screens.
- **Words:** labels say something real. No blank plates.

## Kestrel palette (Tessaract Shipworks)

Cream panels and padding, dark grey structure, faded orange rails, ochre doors with hazard bands, checker plate and gratings underfoot.

Each room has an accent: cream and padding in the cabin, sage green in life support, white in the airlock, blue in the workshop, bare grey in engineering, corrugated steel in the hold. Outside: one pale base colour with an orange band, never a patchwork.

## Stations

Each type gets its own layout and finish. The controlling faction adds signs, materials and how much security is on show.

| Type | Layout | Look |
| --- | --- | --- |
| Exchange | Tall trading hall with balconies | Official, polished, cameras everywhere |
| Smelter | Catwalks round a furnace | Soot, heat, heavy steel |
| Gardens | Ring of planted halls | Humid, pale, overgrown |
| Works | Long assembly line | Cranes, half-built hulls |
| Warren | Alleys and lanes round a light well | Housing past every limit, neon, wet floors |

All five are built. Each has several docking bays (six to eight), so many players can use one station at once.

### Exchange palette (Concord Authority)

Travertine walls, black marble bases and columns, white terrazzo with navy inlay, walnut, brass. Navy is the official colour. The working side (the docking bay) is plain painted steel in the same navy. Each room off the hall belongs to someone and looks it: white tile and green for the clinic, dark wood, red leather and neon for the bar, green carpet and filing drawers for the credit office. From outside it is a stepped office tower over a lit ring.

### Smelter palette

Raw concrete, black iron, soot and ochre paint. The furnace is the main light and it flickers, so lamps stay warm and few. Signs are stencilled straight on the sheeting.

### Gardens palette

White steel and glass, pale green, terracotta and wet stone. Plants are the colour. Bright, humid and slightly overgrown; serif lettering on the walls.

### Works palette

Pale steel, dark slate, signal orange on anything that moves or keeps you from falling. Hulls under construction are in green zinc primer. Cold daylight from a saw-toothed roof.

### Warren palette

A home to every hand that built it: tile in jade, bone and pink, distempered concrete, tin sheet, caged windows, no two flats alike (`homes` in `art/warren.py` draws them). The lighting is whatever the shops hung out: pink, teal and amber neon, backlit plastic, sodium lamps, and floors that never dry to mirror it. Shop signs give the trade in Chinese and then in English, set in Noto Sans TC cut down to the characters used; add new ones to `client/fonts/NotoSansTC-Signs.otf` with `pyftsubset`. The oldest module of the station is the shrine in the court. From outside, rooms burst through the yellow frame the housing was meant to fit inside.

### Adding a station type

Solids, rooms, doors and fixtures go in `sim/` (see `sim/Exchange.cs`), returned by `StructureDef.StationOf`. Shared parts such as rails, panels, benches, columns and cameras are in `art/station.py`; the type's own rooms get their own script. The client side is a subclass of `HallView` (doors, boards, cameras, signs, light) chosen in `StationView.Of`; `art/harbour.py` makes its docking bays. Add a walking test that reaches every counter.

## Starlight

Each star lights its own system (`client/src/StarLight.cs`, used by `SpaceView` and `AirView`). One light comes from the star: the sun light on ships, stations, the ground and through the canopy, the planets seen from space, and the sky and sunsets of worlds with air, which scatter the star's own colour.

- **Colour** from the star's temperature: its blackbody colour, pushed a little further from the sun's warm white (fff2e0) so the difference shows the moment you arrive. Red dwarfs give deep orange light, K stars amber, G stars the warm white, F stars white, A and B stars blue-white.
- **Strength** is the flux where the eye is (luminosity over distance squared), squeezed the way an eye adapts: within 1.5 doublings of what a habitable world gets nothing changes; past that it changes by a fifth of the doublings. Then it is scaled by how much of the light an eye sees for its heat (`StarLight.Seen`): about 0.4 to 0.6 for red dwarfs, 1 for the sun, up to 1.3 for B stars. Never under 0.3 of the sun's light nor over 2.2, so a red dwarf's worlds are dim and warm but always readable.
- **Ambient** in space is home's blue-grey, half tinted by the star: thin under red dwarfs (about 0.7 of home's), a little thinner under hard white stars.
- **Shadows** soften with the star's angular size from where you are (0.4 degrees for the sun at 1 AU, 0.08 to 1 degree): soft close in to a red dwarf or a giant, sharp from a small hot star far off.
- **The disc and glare** follow the kind and the distance: a red dwarf is a deep orange ember with little glare (wide in the sky only from its close-in worlds), a hot star a hard blue-white point (never drawn smaller than the sun from about 1 AU, so it still reads as the sun from far out) with a glare that grows with its heat, a giant a big soft orange disc in a thick glow (drawn two and a half times its true size: its swollen outer layers have no hard edge, and its worlds lie far out). Most of what reads as glare is the picture's bloom on the disc, so the disc's brightness is set by kind too.
- **A companion star** (one system in five that is not a giant or a white dwarf, `SystemGen.Worlds`) is drawn as a bright point with its own colour, and gives a faint second light from its quarter of the sky, with no shadows.
- **Home** keeps the look the user approved, whatever its star: the old banded colours (`SpaceView.StarCol`), one strength everywhere, 0.4 degree shadows, the same ambient. A G star elsewhere at its habitable distance looks the same as a sun-like home.

Scenes: `tools/shots.sh OUT star-` (a station from the cockpit, the star, and on foot, for a red dwarf, K, G, F, A and B star, a giant, a white dwarf and a binary, and the binary's companion; skies by day and dusk under a red dwarf, a G and an A star).

## How a model gets into the game

1. A script in `art/` builds it with the shapes in `art/kit.py`, in the game's own coordinates. Anything that stands out from a wall also needs a solid in `sim/Structures.cs` (or the place's own file); `art/build.sh` prints `no collision` for every part a player could walk into.
2. Faces only name a material. `client/src/Models.cs` gives the name its surface, so one change restyles everything.
3. `art/build.sh` writes `client/models/*.glb`. `tools/shots.sh OUTDIR look-` renders the benchmark views.
