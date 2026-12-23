# Ships

Every ship is a hull (`sim/Hulls.cs`, `HullDef`) with a deck plan (`StructureDef`). `Ship.Model` names the hull. Saves made before there was a choice have no model, so they load as Kestrels. All hulls are built by Tessaract Shipworks, and each shipyard desk sells the new ones. You can buy one only after the loan is paid. You can own up to four hulls. The ship you are using is `Player.Flies` (`World.Mine`). The others wait in storage at the station where you left them, and the berth desk at that station brings them up.

| | Kestrel TSW-4 | Merlin TSW-2 | Pelican TSW-7 |
|---|---|---|---|
| Role | light freighter (the loan ship) | light prospector | heavy lander |
| Price | not sold new | 26,000 cr | 140,000 cr |
| Mass | 38 t | 24 t | 110 t |
| Top speed (assist) | 220 m/s | 250 m/s | 180 m/s |
| Thrust ahead / astern / side | 22 / 14 / 9 m/s² | 28 / 16 / 12 | 14 / 10 / 6 |
| Lift / down | 9 / 9 m/s² | 15 / 12 | 28 / 8 |
| Holds itself up to (lift ÷ 1.5) | 6 m/s² | 10 m/s² | 18.7 m/s² |
| Hold | 160 | 90 | 400 |
| Fuel / water / air | 100 / 100 / 500 | 90 / 80 / 380 | 220 / 200 / 900 |
| Battery / reactor | 3,000 kJ / 36 kW | 2,400 kJ / 30 kW | 6,000 kJ / 60 kW |
| Fuel burn (Kestrel = 1) | 1 | 0.8 | 2 |
| Rooms / doors | 8 / 8 | 6 / 6 | 8 / 8 |

Pricing: the loan is 48,000 cr and a typical haul pays about 1,500 cr. The Merlin costs about 17 hauls, which is a few hours of play once the loan is clear. The Pelican costs about 90 hauls, and its 400-unit hold earns them faster, so it is a real goal. Contracts are still sized to the Kestrel's hold. That makes the Pelican's extra space useful for carrying more than one job, and for your own trading.

## Hardpoints and shields
Every hull has hardpoints (`sim/Weaponry.cs`, `Points`), each with a size (S or M), a position, the direction its fixed gun points and the side its turret ring faces: Kestrel port and starboard wing-pod guns (S) and a dorsal mount (M); Merlin port and starboard chin guns (S); Pelican port and starboard nose guns (S), dorsal and ventral mounts (M). A small mount takes a fixed gun, a medium one a turret or point defence. The guns' models (`art/shipguns.py`, `gun_*`) sit on the hardpoints as fitted, and a turret's head turns towards the lock. Two devices were added to every ship's board for them (`StructureDef.ShipDevices`, now 16): "weapons" on BRIDGE and "shield" on DRIVE; both draw nothing until something is fitted. The engine room's outlet panel has a third row for them (`art/rooms.py`). A shield is an ellipsoid round the hull's outline (`World.Bubble`), 1.4 m clear of it. Armour, the hull points one percent of hull stands for: Kestrel 500, Merlin 360, Pelican 900 (`Weaponry.ArmourOf`). See `docs/danger.md` for the rest.

## Deck plans

The hulls share modules. The flight deck, life support, the airlock, the workshop and the engine room are the Kestrel's rooms and furniture, moved into place; the flight deck and engine room are dressed differently on each hull (below). `StructureDef.Graft` records, for each Kestrel room, which room of the new hull holds that module and how far it was moved. The sim copies the module's fixtures, solid props and clutter across (`StructureDef.Finish` in `sim/HullPlans.cs`). The client builds each module inside a node placed at that offset (`ShipView.K`), so everything written in Kestrel coordinates still works. This includes the switchboard, the valves, the cockpit and its screens, the suit and the reactor light. The rooms between the modules are new, and each new hull has its own exterior.

- **Merlin:** one long cabin (bunk, galley, ship computer, the door interlock) with the flight deck at its head. Life support opens off the port side and the airlock off the starboard side. The engine room is behind the cabin, and a short hold behind that has both module bays, one on each wall. There is no corridor and no workshop. Outside, the hull is slim with a cabin spine, radiators on the engine room, a sensor mast, ore clamps and lift grilles on the belly, and three engine bells.
- **Pelican:** the crew quarters forward have two bunks, the galley and the ship computer. Next is a wide mess with a bolted table and benches. Life support, the airlock and the workshop open off the mess, and the engine room is behind it. Last is a 7.2 × 7.2 m hold with a stowage cage, cargo rails and module bay B. Outside, the hull is broad and boxy, with a stern cargo ramp, two shoulder nacelles carrying four engines, and five banks of belly thrusters.

**Flight decks and engine rooms of their own (20 December):** the Merlin and Pelican keep the Kestrel's seat, desk, screens, glass, switchboard and machines exactly where they are, because the cockpit screens, breakers, cables and gauges are placed in Kestrel coordinates. What surrounds them is each hull's own (`ShipLook.Modules`, models built by `KS.cockpit(...)` and `R.engineering(...)` with an `extra` function in `art/fleet.py`).
- **Merlin:** cool grey panels on slate frames and lighter canopy frames; a survey readout hung over the port shelf, a cased ore sample on the starboard desk wing. In the engine room, three feed lines overhead, one to each bell; an ore assay rack with a small screen and a row of sample tubes on the forward bulkhead; the radiator panel's gauges by the reactor; signal-orange floor lines.
- **Pelican:** white panels on olive frames and canopy frames a third heavier; a camera monitor looking down past the legs; a strip of guarded lift switches overhead at the back; a jump seat folded against the bulkhead. In the engine room, olive paint and grating underfoot; twin coolant mains overhead with handwheels; a chain hoist over the reactor; a second cell cabinet on the forward bulkhead.
- **Life support, airlocks and workshop (21 December)**, the same way (`R.life`, `R.airlock`, `R.workshop` with an `extra` function): every machine, valve, locker and port stays where the Kestrel has it.
  - *Merlin:* cool grey paint; a gas analyser on the life support's aft panel with its sample line and a spare scrubber cartridge clipped above; core tubes and sample bags beside the airlock's cycle control; signal-orange floor lines at the doors.
  - *Pelican:* white paint and grating underfoot; an emergency mask cabinet for the crew and a pressure log board in life support; a tether reel and magnetic boots in the airlock; an olive workshop with a welding set strapped in the corner, its torch and goggles on the board, a lamp on a chain.
  - *Doors:* slate on the Merlin and olive on the Pelican (`ShipLook.Door` names the models, `merlin_door100` and so on, built by `k.door(..., P=paint)`); the Kestrel keeps her yellow ones.
  - Shots `merlin-life`, `-life2`, `-lock`, `-lock2`, the same for `pelican-`, and `pelican-workshop`, `-workshop2`.
- `art/build.py` checks a module built in Kestrel coordinates against the hull's collision where the hull moved it (`("merlin_cockpit", (0, 0, 2.2))` in `CHECK`). Shots `merlin-deck`, `-deck2`, `-engine`, `-engine2` and the same for `pelican-`.
- The hull models' frame round the back of the canopy (`collar` in `art/fleet.py`) used to come through the cockpit's side posts and roof; it now starts outside them.

Some code limits all hulls to 8 rooms and 8 doors: the ship computer's bus registers, the door PLC and `Ship.Flow`. The stock OS asks the bus how many rooms a hull has and what they are called (life port 8, and 128 + 16 × room for the names).

**Outsides (17 December):** the Merlin and Pelican hulls are built from `section`s in `art/fleet.py`: plated flanks, roof and belly with the long edges chamfered (`chamfers`), and open tapering rings (`ring_loft`) where one section meets a wider or narrower one, instead of flat steps. `cap` closes an end round its chamfers. The Merlin has a chin under the canopy and cowls round its bells; the Pelican's nacelles sit on faired pylons and its belly stays flat for the legs. Collision is still the boxes in `sim/HullPlans.cs`: the skin only takes volume away at the edges. Shots `merlin-front/rear/low`, `pelican-front/rear/low`.

## Adding a hull

1. **Sim:** in `sim/HullPlans.cs`, write `MakeX()`. Call `Plan(id, envelope, rooms…)`, giving each room as a Kestrel module `(name, kestrelRoom, offset, default)` or a new room `(name, -1, default, box)`. Add the doors. The inner and outer airlock doors must be named `"Inner airlock"` and `"Outer airlock"`. The outer door must sit on the starboard side between z −1.5 and 1.5, so that a docking tube can reach it. Add the new rooms' fixtures: every `ShipDevices` fixture must exist somewhere (`bunk`, `galley`, `term0`, `plc1`, `hold`, `slot0`, `slot1`, plus whatever the modules bring). Then add hull plating and call `Finish(plating, windows, hubRoom, holdRoom)`, and set `Beds` (where a medical bay in each slot lays somebody down).
2. **HullDef:** in `sim/Hulls.cs`, add the hull's performance numbers, price, collision spheres and outline, and add it to `All`. The hull must fit a bay: x within ±9 and z within −13 to 15.
3. **Art:** in `art/fleet.py`, add a model for each new room and for the hull and legs. Build the rooms from the Kestrel's furniture functions in `art/rooms.py` (`bunk`, `galley`, `terminal`, `plc`, `manifest`), each of which takes a placement matrix. Register the room models in `CHECK` in `art/build.py` and the deck plan in the `--solids` list in `tests/Program.cs`. Then run `art/build.sh <models>` until it reports no `no collision` lines.
4. **Client:** in `client/src/ShipLooks.cs`, add a `ShipLook`. It needs the room models, lamps over the troffers, posters, nav lights, engine mouths, where the name and the yard's mark are painted, and an entry in `Of`.
5. **Check:** the test `every hull: …` walks every door, cycles the airlock, sits in the seat and docks at the Warren to walk out through the tube. The `<id>-` shots in `client/src/Tester.cs` show the new hull inside and out.
