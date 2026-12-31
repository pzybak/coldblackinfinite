# People: looks, customization and crowds

A plan (28 December 2026), being built. The user's call: the MakeHuman-based bodies are a big step up, the outfits must read as hard science fiction (working gear, not uniforms), players must be able to tell one another apart, and stations and cities need many more kinds of people.

One parts kit serves all three. A player picks parts by hand, a station's staff have theirs chosen by trade, and a city's people get theirs from a hash of who they are.

## A person is a list of choices

| Choice | From |
| --- | --- |
| Body | build, height, age, two base shapes |
| Head | a set of semi-finished heads, then skin tone, eyes, brows, marks |
| Hair | separate from the head: style and colour, or none; beards |
| Undersuit, legs, top layer, boots | the kit |
| Hard parts | shoulders, chest, forearms, shins, back |
| Head gear | visor, eyepiece, mask, hood, cap, helmet |
| Colours | main, second, accent, light |

The same body scale limits as now apply, so every pose, seat and door still fits: height changes a drawn body by a few percent only and never the solid one the simulation uses.

## The look

Worn industrial realism, as in `docs/style.md`: clothes are equipment somebody works in.

- **Yes:** heavy folded cloth, visible seams, webbing and buckles, quilted joints, hose fittings, strapped mag boots, pockets with a purpose, patches, dirt, bare metal where paint has gone.
- **No:** two-tone uniforms, smooth moulded shells, tall stiff collars, epaulettes, lit piping.
- **Lights** only where a machine has one: a lamp, a small screen, a status light.
- **The first-aid mark is a white cross on green.** The red cross on white is a protected emblem.

## Players

- **A `Look` on the player** (`sim/Look.cs`): small whole numbers only, about 24 bytes. It is checked on the server like an emblem is (`Emblems.Check`): an unknown part becomes the plain one, so an old or changed client cannot break others.
- **Sent once** on joining and again when it changes, not with every position. It is a normal part of the save. Existing characters get a look from their id, so nobody is identical on the first day. This needs a new protocol version and a save step.
- **Suits need it most.** In a vacuum there are no faces, so the suit has its own colours, helmet crest and shoulder marks, and the syndicate's emblem on chest and back. Today a player's only mark is one of ten band colours, worked out from their id.
- **Nothing here changes how the game plays.** Looks carry no numbers, so no outfit hides or protects anybody better.
- **Where it is changed:** when a character is made, and later at a locker aboard the ship. Suit colours at the ship's suit rack. Both menus need an approved mockup before they are built.

## Stations and cities

- **Staff** keep a trade's outfit and colours, but the face, build, hair and small gear follow the person's seed. No two dockhands on one station share a face.
- **Culture:** each faction and station type leans the choice of parts and colours: Concord navy and pressed coats, the Warren's cloaks and masks, the Gardens' pale tunics.
- **City crowds** had three near bodies (`art/walkers.py`). The kit gives finished outfits, each reduced to a light body the crowd shader can still walk; the shader already picks skin, hair and clothing colours for each person.

## Cost

The approval figures are far too heavy to ship: 180,000 to 700,000 triangles. Working targets, to be measured on the Steam Deck before the kit grows:

| Distance | Triangles | Moves by |
| --- | --- | --- |
| Under 4 m, players and staff | 25,000 to 35,000 | a skeleton |
| 4 to 18 m | 8,000 | a skeleton |
| Beyond, and shadows | 1,000 | limbs, as now |
| City walkers, near | 1,500 to 2,500 | the crowd shader |

Folds and seams go into textures. Clothes hide the body under them, so what is covered is never drawn. Parts that share a material are joined into one mesh when a person is put together, to keep draw calls down.

## Order of work

1. **Built 28 December, unplayed.** One player figure and suit, with a skeleton, walking, sitting and working in the game (`art/figures`, `client/src/Figure.cs`, `client/shaders/figure.gdshader`). About 40,000 triangles and 8 draw calls each against 130,000 and up to 53 before; with 40 people in view a frame takes the same GPU time as with the old bodies (25.6 against 26.8 ms at 1600x900 on the desktop card), with a third fewer draw calls. Not measured on a Steam Deck. The head, eyes and hair are parts of their own, ready to be swapped. Still to come: fingers that close round what is held, and a middle level of detail.
2. **Built 28 December, unplayed.** `Style`: the simulation, the save, the network, and a look from the id for everybody; the pieces that mix.
3. Mockups of the character and suit menus, then the menus.
4. **Built 28 December, unplayed.** Station staff rebuilt from the kit.
5. **Built 28 December, unplayed.** City crowds.

## Decided (28 December 2026)

- **All sixteen designs are approved** (space suit, player, dock worker, medic, broker, security, and city people A to J).
- **Changing a look** is free when a character is made and later at a locker aboard the ship. A few special pieces are earned.
- **Faces are semi-finished heads** to pick from. Hair and accessories are separate parts, chosen on their own.
- **The look menus are approved** as mocked up (new pilot, ship's locker, suit rack; `Look*` on the UI canvas). The locker can change everything, head and skin included.
- **Special pieces come two ways:** some are unlocked by what a player has done, and some are bought with credits.
- **All ten look screens are approved** (28 December; `Look*` on the UI canvas), among them the outfitter, a station terminal that sells pieces.
- **Looks are not items.** What somebody owns is a list on the person: no pack space, never dropped, stolen, traded or lost on death.

## To fix on the city people before they go in

Seen from behind (28 December): the undersuit shows through at the belt, elbows or hem of City B, E, G and H, and the goggles of F and I float above the hair. City A was fixed the same day (`sling`, `tuck` in `art/figures`).

## Built so far (28 December)
- **The data** (`sim/Styles.cs`, tests in `tests/Styles.cs`): a `Style` is one small number for each choice in `Sty`, plus the name on the suit. The lists only grow at the end; `Styles.Mend` makes an older look whole. `Styles.Special` says what is bought and what is earned. `CStyle` sets, buys, saves and wears. Saves are version 7 (old players get a look from their id), the protocol is 31.
- Outfitters stock about two thirds of the sold pieces each, always the same ones for a station.
- Earned so far: contracts finished (10 and 25), a ship paid off, a system charted first, and being trusted by the Authority or the Protectorate. Prices are 120 to 720 credits. **None of these numbers has been played.**
- **The pieces** (`art/figures/parts.py`, `heads.py`; `client/src/FigureParts.cs`): 12 tops, 3 legs, 3 boots, 4 kinds of gear, 5 hats, a respirator, a scarf and a work tag, 12 heads, 6 hair styles, beards. Everybody else in the game is now drawn from their look, near and far. Cloth is baked grey and dyed by a shader; its seams keep their own shade.
- **The menus** (`client/src/LookUi.cs`, `LookRig.cs`, `TermOutfit.cs`), as mocked up:
  - *New pilot*, after "Start game" (not in debug mode): name, head, hair, body, clothes, accessories; starts from a random look.
  - *Clothes locker* aboard each ship (`Fx.Wardrobe`; in the Kestrel the tall corner locker, in the Merlin and Pelican the cupboards over the bunk): the same pages and saved outfits. Pieces not owned can be tried on but not worn.
  - *Suit rack*: the second action at the suit locker. Colours, markings, helmet.
  - *Outfitter*: a stand in all seven kinds of station (`Fx.Outfitter`, `art/outfit.py`), marked on the station maps. What is bought is only a look: it takes no room and is kept after death.
  - A controller walks the tiles, its triggers change page and its right stick turns and zooms the person.
  - The pictures on the tiles are photographs of the pieces (`client/textures/looks`). After changing a piece take them again with `--tour DIR look-icons`, then import. Other shots start with `look-`; `look-flow` clicks through all of it and prints `ok` lines.
- **Not yet:** joining somebody's server for the first time gives a look from the player's id, to be changed at a locker.
- **Station staff** (`sim/Trades.cs`, `client/src/People.cs`, `art/staff.py`): 28 wardrobes cover every job. A wardrobe lists the pieces and colours it picks from; the station's number and the person's place choose which, and whose face. Twelve people in a row have twelve faces. People without a uniform lean towards their station's colours, and in the Warren many wear scarves, hoods and masks. Their arms are placed by where the wrists go (`Person.Ways`), so they hold slates, trays, mugs and furnace rods, lean on counters, and work with their hands. Beyond 18 m they are the rough body.
- **City crowds** (`art/figures/walk.py`, `client/src/PeopleView.cs`, `client/shaders/people.gdshader`): twelve whole outfits made from the finished pieces, 2,100 to 2,800 triangles each, folds and straps baked into one shared sheet (`client/textures/walk_*.png`). Colours come from a hash of who they are, as before. Rebuild with `art/figures/figures.sh walk` after changing a piece. Legs under long coats are left out, and arms under cloaks keep still, or they come through. At a busy corner people cost 6.7 ms of 25.6 on the desktop card, 1.2 ms more than the old bodies.
- **Trousers under a long coat** are drawn slimmer down to its hem (`Slim` in `client/src/FigureParts.cs`), for players too.
- **Hands that hold** (`art/figures/fingers.py`, `client/src/FigureHands.cs`): three ways to hold, "grip" round a bar, "cup" round a mug, "pinch" on a plate, worked out by bending each finger until it touches the thing and written into the hands as shapes; the suit's gloves know "grip". `client/models/people/hands.json` says where the held thing then is. Staff's arms start from what they hold (`Person.Grab`): the hand goes where the thing is, the forearm turns over, the wrist bends for the rest. Pictures: `ph-a`, `ph-b`, `av-hands`.
- **Three levels of detail** (`Figure.Level`): whole to 7 m, light twins to about 30 m (`art/figures/mids.py`, `mid_*.glb`: each piece at a fifth to a quarter of its triangles, same sheets, weights and shapes), then the rough body, which also casts the shadows. Forty people in the Exchange's hall add 3.6 ms of 19 on the desktop card drawn whole, about 2 to 3 by distance (`av-price`; not measured on a Deck).
- **Dye masks**: red is "dyed at all", green is "of that, a strap". Main colour in red against straps in green looks natural but the card's texture compression cannot hold a red-green edge and breaks it into blocks. Straps 6 mm thick or more are real geometry, thinner ones are painted on. Pictures: `av-close`, `av-close2`, `av-closef`, `av-close2f`.
- **Hair fits every head** (`art/figures/fithair.py`): hair is made on the first head, stretched to the others, and then moved corner by corner until it lies as far off each skull as off the first; the scalp is also drawn in 3 mm under it (14 mm once, which opened a gap at the forehead) (`skin.gdshader`). Goggles are a taut band over whatever hair there is. Pictures from behind: `av-nape0` to `5`, `av-napemid`, `av-napehat`, `av-napefat`, `av-goggles`.
- **Straps and belts** (`taut`, `overway` and `around` in `art/figures/wear.py`): a harness strap is one flat strip from the front of the belt over the shoulder to the back, resting on the highest thing under it (padding included). It was three lengths that followed every crease, with gaps between them. Belts go round the outermost fold but never round a sleeve hanging beside the waist, and follow no arm. Gear for tops with a belt or braces of their own (makes "a" and "c") is a little wider and stands a little further off, to cover them. Armbands and sashes are real geometry; folds tore painted ones.
- **What cannot be seen is left out:** trousers and boot shafts under a robe to the ankles (`Shoes` in `client/src/FigureParts.cs`), and the jacket under a poncho (`light.py`). Pictures: `av-yoke*`, `av-hem*`, `av-robe`.
- **Cloth knows whom it follows** (`follows` in `art/figures/wear.py`): noted for each corner while the arms are still held out, as cut. Taken from the nearest skin once it hangs, a coat's skirt rose with the hand and webs stretched from ribs to sleeve. A strap or pocket goes with the arm or the body, whole.
- **Sleeves belong to the top** (`sleeve` in `art/figures/parts.py`). Overalls are cut at the waist, and hands hang below it, so forearms used to go with the trousers.
- **Gear needs room:** none is drawn over the plate vest, half cloak, poncho, dock harness or armour vest (`Figure.GearOn`).
- **The pressure suit** takes paint from masks (`client/shaders/suit.gdshader`): fabric, hard parts, bands, helmet, crest, stripes, tank, tape, lamps, visor; the syndicate's emblem on chest and pack, a name and a number on the pack.
- **Cost:** with 40 others in the Exchange's hall a frame takes 18.7 ms of GPU time at 1600x900 on the desktop card, against 25.6 with one body for all. Not measured on a Steam Deck.
- **Sheets of made-up people** (31 December, `client/src/TesterCast.cs`): `CBI_FROM=100 CBI_ROWS=8 tools/shots.sh OUT look-cast` draws people with any choice there is, from several sides, in one picture; `CBI_CAST="Hat=3,Head=#"` sets some choices and runs through others, `CBI_VIEWS` picks the sides, `CBI_PX` the size. Look over a sheet after changing any piece. The first ones found, all fixed:
  - beards growing on the ears and torn at the lips: now eight layers with their own shapes ("short", "full" in `heads.py`), standing the way the whole beard does, with sideburns;
  - brows named the wrong way round; brown eyes that shone red; scalps with the cropped hair of the skin sheet when bald; stubble paler than the skin; hard cut edges on hair and brows;
  - the hard hat sat on the crown; the eyepiece's band floated; cheeks showed through the respirator;
  - tight curls with dark gashes: they are shaded as one round shape now;
  - cloth torn at the armpits, cuffs and pockets: `light.py` dropped what the resting arm hid, used the cloth without its smoothing and thickness, and draped pockets over the sleeve beside them. An arm now hides nothing of the body, and textures are taken with the arms held out (`swing`);
  - painted seams with ragged edges: lifted clear of the folds before they are baked.
- **Suits in a camp's lockers** are the same suit people wear, empty (`Figure.Empty`).
