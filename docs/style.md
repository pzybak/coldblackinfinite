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

Built so far: the Exchange. The others still share the old layout (`StructureDef.Station`) until their turn.

### Exchange palette (Concord Authority)

Travertine walls, black marble bases and columns, white terrazzo with navy inlay, walnut, brass. Navy is the official colour. The working side (the docking bay) is plain painted steel in the same navy. Each room off the hall belongs to someone and looks it: white tile and green for the clinic, dark wood, red leather and neon for the bar, green carpet and filing drawers for the credit office. From outside it is a stepped office tower over a lit ring.

### Adding a station type

Solids, rooms, doors and fixtures go in `sim/` (see `sim/Exchange.cs`), returned by `StructureDef.StationOf`. Shared parts such as rails, panels, benches, columns and cameras are in `art/station.py`; the type's own rooms get their own script. The client side is a subclass of `StationView` chosen in `StationView.Of`. Add a walking test that reaches every counter.

## How a model gets into the game

1. A script in `art/` builds it with the shapes in `art/kit.py`, in the game's own coordinates. Anything that stands out from a wall also needs a solid in `sim/Structures.cs` (or the station's own file); `art/build.sh` prints `no collision` for every part a player could walk into.
2. Faces only name a material. `client/src/Models.cs` gives the name its surface, so one change restyles everything.
3. `art/build.sh` writes `client/models/*.glb`. `tools/shots.sh OUTDIR look-` renders the benchmark views.
