# Status and decisions

## Built
- **Body:** walking, zero-g, magnetic boots, suit, oxygen/water/food/warmth, injuries per body part, death and respawn, optional permadeath, sleep.
- **Ship:** eight rooms with their own pressure and temperature, fire, breaches, wired circuits and breakers, modules, faults that always have a logged cause.
- **Computers:** one simulated CPU for the ship computer, door PLC and derelict terminals; assembler, LC compiler, debugger, data bus.
- **Flight:** Newtonian with gravity from every body, flight assist, supercruise, approach and docking autopilot, collisions, towing.
- **Cockpit:** canopy on all sides; speed, navigation, systems, radio, warnings and the pilot's own condition on displays, with nothing drawn over them; aiming marks on a glass sight.
- **Storage:** square grids for pack, hold and derelict containers, with quick slots.
- **Hands:** the chosen quick slot (mouse wheel, 1 to 9) is what one holds, seen in first person and by others. Left mouse uses it (`Wield` and `Interact` in `sim/Interaction.cs`); E is only for things fixed in the world. Food and medicine take 0.7 s of holding, one per click. Held things are drawn small and close (`Small`, `Carry` in `client/src/Drill.cs` and `Torch.cs`), inside the space the body keeps clear, so they cannot poke through walls. Scenes `hd-`.
- **The loan as a first chapter:** `sim/Terms.cs`. The objective line names the next term until all ten are met. The payment that clears the debt opens the title (`client/src/Title.cs`); from then on there are no more objectives except contracts taken, and the ship can be renamed at any credit office, which repaints it on the hull. Debug games have no debt and none of this. Scenes `debt-`.
- **Pause:** stops everything that is drawn or heard except the menu (`Stopped` in `client/src/Main.cs`). Scene `still` compares pictures taken a second apart in nine places. Games with others do not stop.
- **Map and prices:** one system. Stations broadcast prices hourly, rock clusters are surveyed by flying within 80 km, and goods can be tracked.
- **Main menu:** a live scene (`MenuScene` in `client/src/Menu.cs`) using the game's own sky, planet and ship, with the logotype drawn in code (`Wordmark`). Works with mouse, arrow keys or gamepad. The pause, settings, controls and death pages share the style. Render every page with `tools/shots.sh OUTDIR menu`.
- **Airlock:** pumping it out also holds its supply valve shut until it is filled again or the inner door opens. From outside, the outer door cycles the airlock. A door cranked open by hand resists the interlock for 4 seconds (`Ship.ForcedHold`).
- **Collision warning:** `Ahead` in `sim/Flight.cs` steps along the ship's path and warns when braking should start. Silent under autopilot. The glass and the navigation display also show closing speed, and the flight display shows how far is left before supercruise works.
- **Emergency patch:** one hull patch in the airlock locker, replaced at every dock.
- **Debug mode:** a tick box on the New game page. No debt, and `` ` `` or F1 opens a console. Commands are in `sim/Cheats.cs` and are refused in normal games.
- **Supercruise limits:** engages 5 km from a station, ignores the station it started beside until 15 km out, and ends 12 km short of the target. Docking is only offered within 15 km (`DropOut`, `DockRange` in `sim/Flight.cs`).
- **Autopilot and mouse:** while it is flying somewhere the mouse only looks round. Steering keys or 0 switch it off.
- **Doors:** a closing door pushes people out (`Nudge` in `sim/Player.cs`).
- **Contracts screen:** K, from anywhere.
- **Decompression:** `Draught` in `sim/Player.cs` pulls people along with the air that actually moves through each doorway (`Ship.Flow`). Magnetic boots hold against the airlock alone. The door interlock normally shuts the inner door in time.
- **Haulage:** `sim/Hauling.cs`. Client cargo is sealed, stands in the hold as crates, and can be given up for a fee or a penalty. Rush jobs run on a clock from pickup. The objective line follows the most urgent job.
- **Docking lift:** a plate that goes down the shaft with the ship; the station stays visible throughout (`tools/shots.sh OUTDIR lift`).
- **People:** `art/people.py` and `client/src/People.cs`. 18 figures, one per trade; `Person.Wears` picks one from the job name. Clothes are distance fields turned into meshes, gear is kit shapes. They breathe, look about, and turn their heads to whoever is within 3.6 m. Scenes `pp-` (line-up) and `pn0-` to `pn4-` (everybody at their post).
- **Rock clusters:** `sim/Rocks.cs` gives each asteroid an outline (`Surface`) that the collision and the mesh in `client/src/FieldView.cs` both use. Ore seams are models (`art/ores.py`) that lose a lump per piece drilled; veins on the rock show where they are. `client/src/Drill.cs` is the drill in first person. Scenes `rock-`.
- **Exchange station:** `sim/Exchange.cs` and `client/src/ExchangeView.cs`. Customs, trading hall with a gallery, clinic, bar and credit office. The price boards, ticker, ship movements and security screens show live data; the cameras follow the player. Saves made in the old layout put people on the nearest clear floor (`Rehouse` in `sim/Player.cs`).
- **Smelter, Gardens and Works:** `sim/Smelter.cs`, `sim/Gardens.cs`, `sim/Works.cs`, their models in `art/` under the same names and a view each in `client/src/`. Render them with `tools/shots.sh OUTDIR sm-`, `gd-` and `wk-`.
- **Warren:** `sim/Warren.cs`, `art/warren.py`, `client/src/WarrenView.cs`. The fifth station, residential: a court 30 m deep with galleries, four lanes, four alleys, six bays, and a noodle bar, dentist, pawnshop, repair shop, flat and bunkhouse to walk into. It buys food, water and medicine and makes little. What can be seen from where is worked out through its doorways (`See`). Saves from before it existed find it open. Scenes `wa-`, people `pn4-`.
- **Derelicts:** `sim/Wrecks.cs`, `art/wrecks.py`, `client/src/WreckView.cs`. A looted hauler, a liner with a broken back and a burned tanker, each with its own layout but the same things to find. Render them with `tools/shots.sh OUTDIR wr`.
- **Extractors:** `sim/Extractors.cs`. A machine is anchored on a seam, takes an industrial cell (4 hours) and fills four canisters from the ore below the surface, which the hand drill cannot reach. The canisters stay on the machine and empty into the pack. Nothing is simulated while it digs: `Read` works out its state from the time it was last touched, so a server can hold thousands of them and they keep digging while their owner is elsewhere in the world. They pause while the owner is offline. The owner is told when one stops.
- **Performance:** graphics settings are in `Settings.Picture` (`client/src/Main.cs`); `tools/shots.sh OUTDIR cost` measures them, and with `CBI_EVERY=1` every effect by itself. People beyond 18 m are drawn with simple bodies from `art/far.py`, which also cast everybody's shadows. People and ships that are far away or off screen are updated less often (`Due` in `Avatar.cs` and `ShipView.cs`), ships in storage are not drawn, and new ships are built one per frame.
- **Big things:** `sim/Heavy.cs`. Extractors and salvaged machines are carried in both hands, one at a time, put down with F, and stay where they are left for three days.
- **Salvage:** `sim/Salvage.cs`, `client/src/Salvage.cs`, `art/salvage.py`. Wrecks have plating, cable, lagging and circuit boards to strip, and four machines each, held by four clamps. A machine still connected to its coolant, fuel or power bursts when it is cut loose, so its isolator has to be shut first. Every piece belongs to the wreck, so what one person takes is gone for everyone.
- **Renewal:** `sim/Renewal.cs`. A stripped wreck or an exhausted cluster is replaced by another somewhere else once nobody is using it. The number of sites grows with the number of people online.
- **Server rules:** `Rules` in `sim/Heavy.cs` says who may touch whose machines (only the owner, others while the owner is online, or anyone) and how many extractors a person may have. They are saved with the world, and set on the page that opens a game to others or in `server.json`.
- **Scenes for mining and salvage:** `ms-` in place, `md-` the models alone.
- **Network play:** see [network.md](network.md). Host from the pause menu, join from the main menu, or run `./run-server.sh`. Own movement and the ship one flies answer at once and are corrected by the server. Chat, player list, crew, name tags. Scenes `net` (a client joining a server through the real menus) and `av-` (other players).
- **Other players' bodies:** `art/crew.py`, `client/src/Avatar.cs`. A pressure suit and a coverall with separate limbs, posed by what the player is doing.
- **Fighting on foot:** `sim/Combat.cs`, `sim/Raiders.cs`, `client/src/Pistol.cs`, `client/src/Gunfire.cs`, `art/arms.py`. Fights are meant to be rare, short and dangerous. The pistol holds eight, fires once per click and reloads by itself from rounds in the pack (2.4 s); the Foundry makes both. A round hurts the part it strikes (head 62, torso 36, limbs 30) and tears the suit's seal. Hulls are layered against micrometeoroids, so a pistol round only marks one: each gun has a pierce rating, and only heavy rounds (rifle armour-piercing, gauss and rail guns, explosives, ships' guns, none built yet) will hole a ship. On a protected (PvE) server players cannot hurt each other. About two wrecks in five, always the second and never the first or third, have two or three armed people living in them who watch doorways, hear shots, search, then go back to their posts. R swaps in a fresh magazine early; an empty one is swapped by itself. They live behind a soft airlock (two sheets of film on a scaffold frame) in rooms they sealed, with plate welded over the broken windows and work lamps strung up; one keeps watch outside. There is air in there, so shots are loud and ring, and a cutting torch through the airlock empties it in half a minute with a rush that pulls at anyone nearby. They are not marksmen: the first shots of a fight are hurried and wide, later ones settle, and they aim where a target was a moment ago, so moving and crouching pay (standing at 6 m: about one shot in three hits at first, two in three once settled; running, one in six to one in four). They see a crouching player only up close, and you are warned by radio when within 6 km. What they carry is left for anybody. Sent to clients as `h:` keys; protocol 4. Scenes `gun-` and `squat-`; playtest `test fight`.
- **How a shot feels:** the hands are built on their bones (`art/hand.py`: metacarpals, three phalanges a finger, a thumb out of the thenar pad, joint limits) and set on the grip in `hands_on_grip` in `art/arms.py`: the palm is placed by a few landmarks and settled with the web pressed on the back strap, the gun then pressed into the glove so flesh flattens where it meets it; each forearm leaves its wrist at an angle a wrist can make, so the right arm comes in from the right; each finger closes joint by joint until it touches, the trigger finger is fitted to the trigger face, and the support hand closes over the shooting hand. `clearance()` there reports any place a hand enters the gun or the other hand. Recoil is springs, stepped in pieces of 1/240 s: the gun goes back and its muzzle climbs, the view jumps about two degrees and settles in a quarter of a second without moving the aim, and a hit throws the head. The slide cycles and locks open on the last round, cases fly out to the right and tumble or drift, and the reload is a sequence with a sound at each step: magazine out, it lands, the new one seats, the slide closes. The muzzle lights the room for 70 ms with shadows; the light stays this side of a wall close in front and dims there. Sound is layers (crack, body, punch, mechanism; a dull version for far off) on a `Guns` bus whose reverb follows the volume of the room the listener is in; in vacuum one's own shot comes through the suit only (`Gun`, `Room` in `client/src/Sfx.cs`). `tools/shots.sh DIR sfx` writes the sounds as WAV files.
- **Star system:** generated from a seed; five stations with interiors, derelicts, asteroid mining, 30 NPC traders, supply chains, contracts, the loan.

## Not built
- Landing on planets, surfaces, vehicles, bases. Planets can be seen and orbited only.
- Ship-to-ship combat, boarding, armour, other weapons; people living in wrecks do not yet leave them or chase anyone outside.
- Factions as a simulation: reputation, borders, wars, law.
- Other star systems, gates, jump drives. The map therefore covers one system; there is no galaxy map yet.
- Extractors controlled from the ship computer.
- Structural ship changes, other hulls, share trading, the wrist computer, radio links between computers.
- The Godot fork. Stock Godot has been enough so far.

- Voice chat, text channels, and a public list of servers. Servers are found on the local network or by address.

## Decisions the design document left open
| Question | Choice here | Where |
| --- | --- | --- |
| Orbits for ships | Full n-body gravity from all bodies; stations and planets on fixed paths | `sim/Flight.cs`, `sim/StarSystem.cs` |
| Loan | 48,000 cr, 1,600 per 24 h; missed payments lead to fees, then refused service, then locked clamps. Ten terms teach the basics and take off half; the middle haul pays about 1,550, so some 15 of them cover the rest | `Loan` in `sim/Economy.cs`, `sim/Terms.cs` |
| Starter ship | "Kestrel", one deck, eight rooms, 160 cargo space | `sim/Structures.cs` |
| High-level language | LC, a small C compiled to the ship CPU | `sim/Computer/Compiler.cs` |
| Names of places | Every station, wreck, rock cluster, planet and contract is addressed as `system/place` (`home/st0`), ready for more than one system. Ships belong to no system. Saves from before this are converted when loaded | `StarSystem.Ref`, `sim/SaveUpgrade.cs` |
| Accounts | None. Each copy of the game makes its own key, and servers know players by it | `net/Identity.cs` |
| An empty server | Its clock stops until somebody joins | `server/Program.cs` |
| Permadeath with others | The dead player starts over as somebody new; the world goes on | `NetServer.Disconnected` |
| Prices | Local only, driven by stock against target. The map shows each station's last broadcast, which can be up to an hour old | `StationState` in `sim/Economy.cs` |

## Needs a playtest
Built and covered by automated checks, but not yet played by hand. Take a line out once it has been.
- **The Warren** (`goto st4`): finding the way round, crowding, frame rate.
- **Hand drill and extractors** (`give extractor`, `give icell`, `goto fd0`): anchoring, digging times, whether the trip back is worth it.
- **Salvage** (`give torch`, `goto wk0`): cutting times, whether the isolators are noticed before something bursts.
- **Carrying big things:** through doors and airlocks, in zero-g, into the hold.
- **Prices** of everything above.
- **Network play** between two real computers, ideally over the internet: so far it has only run on one machine, with delay and loss simulated. How walking, flying and docking feel with 100 ms delay; two people aboard one ship, one flying and one walking about; docking side by side; sleeping together.

## Still open
- **Visual pass.** The Kestrel, all five stations, the three derelicts and the people are done. Asteroid fields and the hand drill are done too. So are extractors, salvage and the 41 items (`art/items.py`); each inventory icon is a photograph of the item's own model.
- **Balance.** Numbers are checked by tests for sanity, not tuned by people playing.
- **Determinism.** Generation mixes integer hashing with floating-point math, so identical results across different CPUs are likely but not guaranteed as the document asks.
