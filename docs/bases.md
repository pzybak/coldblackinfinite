# Bases

The user's call (22 December 2026): bases are **very modular**, and like Satisfactory they take a lot of effort at first but grow more self-sustaining as they are built out, until at the end they are "a well oiled machine" that mostly looks after itself. The design document already says base building is its own system, separate from ship building (foundations, pressurised structures, links to extractors), and that bases, like extractors, run while their owner is in the world and stop while they are offline.

## The idea

A base is a set of **modules** set down on the ground near one another. Every module is bought as a kit (a crate in the hold, so a hauler or a rover brings it from the ship) and set down by hand where the player stands. Modules join into one base when they are close enough: a module's links reach 30 m, and a base is everything joined that way. Every module takes some things and gives others:

| Flow | Unit | Stored in |
| --- | --- | --- |
| Power | kW | battery bank (kWh) |
| Air | kg of oxygen | air tanks |
| Water | kg | water tanks |
| Ice | kg | ice hoppers |
| Ore | pieces | ore silos, the extractors' own racks |
| Industrial cells | each | the cell charger's rack |

### Early: fed by hand

- **Base core:** founds the base. A short mast with the base's name in light, a console (a screen showing what the base makes and uses, what is stored, and how long each store lasts), a small battery, links to modules round it.
- **Battery bank:** stores power. Charged at first by fitting industrial cells into it, by hand.
- **Air tank rack:** stores air. Filled at first from bought air canisters, by hand.
- **Hab:** a pressurised room to sleep and change in, with an airlock. Breathes the base's air and uses its power; it leaks a little. The place a player wakes when they die near the base.

### Middle: taking over the chores

- **Solar array:** power by day, as much as the sun's height gives (none at night; a moon's night can last days, so the battery must be big or something else must carry the night).
- **Ice drill:** set down on icy ground (the ground's own ice, from the seed); digs ice slowly while it has power.
- **Electrolyser:** turns water into air, using a lot of power.
- **Ice melter:** turns ice into water.
- **Cell charger:** charges industrial cells from the base's power, so the extractors nearby can be kept running by carrying a cell over, instead of buying them.
- **Power line to extractors:** an extractor within a link's reach of the base runs from the base's power and needs no cell.

### Late: the well oiled machine

- **Reactor:** steady power day and night, fuelled rarely (a fuel rod lasts weeks of game time).
- **Ore silo** with a **conveyor** to the extractors within reach: their ore is collected without a walk out.
- **Refinery:** ore to refined goods, for sale or for kits.
- **Greenhouse:** food, and air from the plants, with water.
- **Landing pad** with a **freight hand**: sells what is in the silos to the camp or city it is linked to on a set run, and buys what the base runs short of.

## The rules

- A base and its modules belong to the player who set down the core, under the same protection rules as extractors (`World.May`).
- Coming onto somebody else's base (within 10 m of one of its modules) or claim (20 m round an extractor's seam) without leave is trespass (`sim/Trespass.cs`, `docs/civilizations.md`): a warning, then fines where a faction's law holds. The core's console has a page of who has leave; the owner's crew always do.
- The freight hand buys what it brings (fuel rods, air bottles) at the price of the cheapest station of the base's system that has them on its shelves, plus its cut (`FreightBuys`, 1.3), and takes them off that shelf; at list price plus its cut where none has enough.
- A base only runs while its owner is in the world (like extractors). Its flows are worked out once a minute in steps; it never needs anyone near it.
- Every module has health. Dust, cold and meteorites (later) wear it; worn modules work worse until mended with a repair kit. A late base keeps itself in repair with a maintenance drone.
- Kits are bought at outposts and cities, and later made at a base's own refinery and fabricator.
- What a module needs and makes is shown on its own small screen and on the core's console, never as a HUD overlay.

## Stages

1. **The flow model and the first modules** (built first): base core, battery bank, air tanks, solar array, cell charger, power line to extractors. Kits, setting them down, the console, saving, tests. Modules stand outside; nobody lives in them yet.
2. **Living there** (built): the hab, standing in the ground frame (its walls solid, a deck inside, `sim/BaseHab.cs`), with a lock on its front that cycles by itself for somebody at its outer door and from panels inside; its room takes air from the base's air tanks, filled from air bottles by hand, loses a little all the time and some at each pump-out, and goes stale without power; a bunk to sleep in. Somebody who dies wakes in their own hab on the world they died on, if its room has air and its base power (before a ship's medbay); with no medbay aboard any ship of theirs, in any such hab of theirs, before a station's clinic.
3. **Air and water from the ground** (built, `sim/BaseIce.cs`): ice under the ground from the body's seed (none on warm worlds, in patches some kilometres across, richer towards the poles, everywhere on ice worlds); the ice drill digs it into its hopper (30 kg an hour on the richest ground, 3 kW) and must stand on icy ground; the melter makes it water (40 kg an hour, 1.5 kW) with a tap to drink from; the electrolyser splits water into air for the tanks (about 10 m³ an hour, 4 kW). The machines share the base's power and slow together as its store runs dry. Carrying a drill kit shows the ice below. The shot `gr-base-ice`.
4. **The machine:** reactor, ore silo and conveyors, refinery, greenhouse, landing pad and freight hand, wear and the maintenance drone.
   - Built (`sim/BaseMachine.cs`, shot `pl-base-silo`): the **reactor** (cities only; up to 12 kW, following the load, so a rod meant for three weeks at full power lasts far longer at a small base; fitted by hand); the **ore silo** (600 pieces; its conveyors, drawn as belts on legs along the ground, empty every extractor the base feeds each minute; emptied into the pack at its chute); the **greenhouse** (2 kW of lamps, 1.2 kg of water an hour, half a tray of greens an hour up to 12, and 1.5 m³ of air an hour into the tanks). Fuel rods and fresh greens are new items.
   - Built: the **refinery** (two ferrite to a steel plate, two cuprite to copper wire, four rare earth to electronics, from the silos, a piece every six minutes at 5 kW, into a bin of 100); the **landing pad** (7 m square on jacks, shot `pl-base-pad`) where a **freight hand** calls every six hours of a powered base: it takes the refinery's bins and the silos' ore at seven tenths of list price, and brings a fuel rod for a reactor with less than five days left and air bottles for tanks under a quarter full where nothing makes air, at thirteen tenths, charged to the owner. The freight hand is not drawn yet (nothing lands); its call is a message and a line on the console.
   - Footprints are sampled on a grid (5 by 5 under a big one) so a bump under a pad's middle is not missed; a pad, like a hab, needs gentle ground.
   - Built (`sim/BaseWear.cs`): **wear**: every module of a running base wears 2% a day; past half worn it works worse, down to a fifth of its best when worn out (solar output, a reactor's most, every machine's rate); the console counts worn modules and a module says how worn it is. **Spare parts** in hand mend half of a module's wear. The **maintenance drone** (a dock with a drone that flies out to the module it mends and circles it) mends half a module's wear a day, the most worn first, using a steel plate from the refinery's bin for each quarter: a base with an extractor, a silo, a refinery and a drone keeps itself.
   - The freight lander is drawn (`client/src/BaseViews.cs`, model `bm_lander`): it comes down over the pad in the two minutes before a call, its jets lit, stands a minute and climbs away (shots `pl-base-lander`, `pl-base-pad`). Not heard yet. Wear shows on the models (`client/shaders/wear.gdshader`, an overlay on every mesh: dust kicked up round the feet and settled on top, dark streaks down the sides, pale scuffs at chest height; shot `pl-base-wear`).
5. **Automation:** the base's computer on the data bus, as on ships, for those who want to program it.
   - Built (`sim/BaseBus.cs`, firmware `sim/Assets/basecore.lc`, model `bm_computer`, shots `pl-base-pc`, `pl-base-term`): the **base computer**, a kit from city markets (6,800 cr). F at its screen opens the terminal, as at a ship's; it runs while the base has power and its owner is in the world. The stock shell, BaseCore, is written in LC and answers `stat` (stored power, making and using, sun, reactor fuel, air, water, ice, the hab), `mods` (every module, on or off, its wear), `on n` and `off n` (anything but the core and the computer), `goods` (silos, bins, ripe greens, the next freight call) and `freight` (calls the freight hand at the next minute).
   - Its bus is wired for good: port 0 terminal, 1 power, 2 life, 3 modules, 4 goods (the map is on the workbench's bus page, `BaseBus.Map`). F2 at it opens the workbench: a program flashed there is a whole image, main() at power-up in place of the shell, and Stock puts BaseCore back. A test flashes one that keeps the solar array off while the store is under 50 kWh.
   - Not yet: the debugger shows nothing on a network client (a CPU's memory is not sent, as on ships); no stat for the hab's own lock; the computer cannot load or unload the silo or move goods.
