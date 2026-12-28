# People

Scripts that build the people of the game, clothed and on a skeleton. Plan and decisions: `docs/characters.md`.

- `hum.py`: a body from MakeHuman, and the cameras for pictures.
- `wear.py`: cutting clothes from the body and letting them fall as cloth. Results are kept in `art/.cache/figures/drape`.
- `cast.py`, `kit2.py`, `cast2.py`: straps, plates, hoses, helmets and the like. The figures in `cast.py` and `cast2.py` are the first two rounds, which were turned down; their parts are still used.
- `cast3.py`: the sixteen approved figures.
- `light.py`: makes one light enough for the game: drops what is hidden, bakes small things into textures, binds it to 17 bones, and makes a rough body for shadows and distance.
- `parts.py`: the approved clothes as single pieces on one body, in neutral grey where they can be dyed, so that any goes with any.
- `heads.py`: the twelve heads, with hair, beards, brows, eyes and hands, and the skins they share.
- `fars.py`: the rough bodies for shadows and distance, coloured in the game from the look.
- `fingers.py`: teaches finished hands and gloves to close on things. `figures.sh heads` and `game` run it.
- `fithair.py`: fits every hair and the goggles to every head, as shapes. `figures.sh heads` runs it; after rebuilding `hat1` alone, run `heads` again.
- `mids.py`: light twins of all pieces for a few metres off. `figures.sh install` runs it.
- `install.py`: copies the finished pieces into `client/`.
- `figures.sh`: runs all this. For everything from nothing: `pieces`, `heads`, `install`, then `game` for the pressure suit.

## What to fetch first

Nothing here is needed to build or play the game: the finished models are in `client/models`. To rebuild them:

1. Blender 5.3.
2. The MPFB add-on from extensions.blender.org, installed into `art/.cache/figures/blender` (set `BLENDER_USER_RESOURCES` to that folder when installing). It is GPL and is only a tool: none of its code is in the game.
3. The "MakeHuman system assets" pack from the MakeHuman community site, unpacked into `art/.cache/figures/makehuman`. It is CC0.

`walk.py` (`figures.sh walk`) puts the finished pieces together into the twelve light bodies of the city crowds and bakes their shared sheet. Run it again after changing a piece, and retake the menu pictures (`look-icons`, see docs/characters.md).
