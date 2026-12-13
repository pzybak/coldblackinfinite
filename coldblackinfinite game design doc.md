# coldblackinfinite: game design doc

Dec 11, 2026 · @Paul

## Vision & design pillars

This is an open-source, first-person sandbox about surviving, flying and trading in space. The player starts inside one ship. The game grows outward to a procedurally generated, simulated galaxy with 1:1-scale spaceflight, planets you can walk on, and distinct civilizations.

- **Inside-out development:** each layer works as a playable game before the next one goes on top: body survival → ship → flight → star system → planets → civilizations → galaxy.
- **Simulation first:** systems are simulated, not faked, wherever that's practical.
- **Programmable ship:** an in-game computer the player can program is a core feature, not a side feature.
- **Open source:** built on a fork of Godot, with the code public.

* **Name:** coldblackinfinite.
* **Tone:** gritty cyberpunk in the vein of System Shock 2: claustrophobic ships, corporate power, decay. Plenty of customization options (colors, lighting, decor, presets) let players lighten it up if they want.
* **Platform:** PC only.

## Game start & core loop

The player starts in a small, worn starter ship they still owe money on. They earn their way out with any mix of trading, contracts, mining and salvage, and manufacturing. Combat is a full pillar alongside the economy. The game has a setting and lore, but no main story.

### Starting state

- A small, cramped starter ship with basic systems and no medical bay.
- Debt owed on the ship, which gives the first hours of play a clear goal. The lender is one of the fixed companies at the space station nearest the spawn point. If the player stops paying, the company and the local government both come after them (for example, bounties, seizing the ship, and being refused service).

### Ways to earn money

| Activity | What it involves |
| --- | --- |
| Trading & hauling | Buy where goods are cheap, sell where they're scarce |
| Contracts & missions | Jobs from factions, companies and people |
| Mining & salvage | Sell raw materials and parts you recover |
| Manufacturing | Make goods and components to sell |

All four feed into the simulated economy. None of them is the "main" way to play.

### Combat

Combat is a full pillar, as deep as trading. It covers both ship combat and fighting on foot. See the Combat section.

### Story

The game has light framing: a setting, lore, and optional storylines for the major factions. Most of the stories come out of play.

### Open questions

- What's the first hour of play, step by step?
- Debt terms: how big the loan is, the payment schedule, and how quickly enforcement steps up.

## Player character & controls

The player is a first-person character with a body that can be hurt and get tired. Ships normally have artificial gravity, so walking is the default way to move.

### Movement

- **Normal state:** ships have artificial gravity, so the player walks, runs and crouches as in any first-person game.
- **Zero-g:** only happens when the gravity system fails or loses power, or outside the ship. Losing gravity is a failure the player has to deal with, not the everyday state. Magnetic boots keep the player on floors, walls and outer hulls for work and repairs. Suit thrusters handle free movement: crossing open space, spacewalks between objects, or anywhere the boots have nothing to grip.
- **Stamina:** effort drains stamina and increases how fast the player uses oxygen.

### Interaction

How the player interacts depends on the object:

- **Simple objects** (doors, lockers, lights, pickups): look at them and press one key.
- **Important systems** (valves, breaker panels, cables, the ship computer): hands-on controls where the player handles the actual parts.

### Inventory

Inventory is generous and mostly abstract, with light limits. The point is to keep attention on survival and ship systems.

### Body & spacesuit

- **Injuries:** head, torso, arms and legs each take damage separately, with simple effects (see Injuries).
- **Spacesuit:** a piece of equipment with its own systems: an oxygen supply, damage and repair, and its own consumables.

### Injuries

Injuries are kept simple: each body part has one health value, and the effects get stronger as it drops.

| Body part | Effect when injured |
| --- | --- |
| Legs | Slower movement; no sprinting when badly hurt; crawling only when both legs are disabled |
| Arms | Worse aim (more weapon sway); slower hands-on work and repairs |
| Torso | Lower maximum stamina and faster oxygen use (breathing harder); fatal at zero |
| Head | Blurred vision and narrowed view; risk of passing out when badly hurt; fatal at zero |

The torso and head effects are proposals. They link injuries to oxygen and stamina without adding new systems.

### Healing

Injuries to arms and legs never kill: even a badly mauled player can crawl back to a medical bay and save the run. Losing all head or torso health kills outright. Other than that, death comes only from running out of oxygen, water, food or warmth. Armor and suits protect the head and torso (see Combat).

- **Medical bays:** heal injuries cheaply. They're on space stations and planets, and later on the player's own ship once one is installed.
- **Craftable medicine:** carried into the field to treat injuries away from a medical bay. Later, medicine can be made on the ship from resources harvested on planets or bought from others.

### Suit power & thrusters

The suit runs on one rechargeable battery that powers the thrusters, heating and other suit systems. The player recharges it at charging ports wired into the ship's electrical system.

- **One shared battery, so choices matter:** heavy thruster use drains the same battery that keeps the player warm, so a long spacewalk is a trade-off between getting around and staying warm.
- **Linked to ship power:** charging ports draw from the ship's circuits, so they can overload them and trip breakers like any other load.
- **Fiction:** real electric thrusters are far too weak to move a person, so the suit's thruster technology is invented for the game. That fits the light, gamey tone of survival.

Starting tuning for a standard suit battery (in real time):

| Use | Battery life |
| --- | --- |
| Heating only, in cold vacuum | About 4 hours |
| Thrusters only, firing continuously | About 15 minutes |
| Typical spacewalk (heating + short bursts of thrust) | About 1 hour |

The suit's oxygen comes from separate tanks, not the battery. Better suits and extra battery packs extend these times.

### Medicine

| Item | Made | Treats |
| --- | --- | --- |
| Bandage | By hand | Minor injury to any body part |
| Splint | By hand | Leg or arm injury (restores movement and grip faster) |
| Medkit | Medical fabricator | Moderate injuries, any body part |
| Trauma kit | Medical fabricator | Severe head or torso injuries |
| Stims | Medical fabricator | Temporary relief of injury effects; no healing |

Medicine is made in a dedicated **medical fabricator** module, separate from the general fabricator. Its inputs are organic and chemical resources harvested on planets (where life or chemistry allows) or bought from others.

### Open questions

- Exact recipe inputs for each kind of medicine.

## Core survival

The player manages four needs: oxygen, water, food and body temperature. Each is a simple, easy-to-read meter, not a physiological model. Game time runs faster than real time.

### Vitals

| Vital | Goes down from | Refilled by | When it runs out |
| --- | --- | --- | --- |
| Oxygen | Breathing; faster when exerting yourself | Ship air, suit tanks | Fastest killer: minutes |
| Water | Time | Drinking from ship supplies or containers | Debuffs, then death |
| Food | Time | Eating rations and other food | Slow debuffs, then death |
| Body temperature | Cold or heat in the environment; suit failure | Ship climate control, the suit, heaters | Debuffs, then death |

The rates are tuned for fun first, not realism. Food and water drain a little slower than Minecraft's hunger bar. The ship's life-support systems are where the depth comes from. The body meters stay light.

### Time

The game runs on one real-time clock (1:1). Survival needs, day and night, flight, orbits and the simulation all run on it, so a planet's day lasts as long as its real rotation takes. Sleeping in a bed skips 8 hours ahead. Survival meters still drain at gamey rates, faster than real biology, so they matter during a normal play session.

**Sleeping:**

- **The player's needs are unchanged:** the player wakes up with the same meters they had when they went to sleep.
- **Ship systems pause:** nothing is used up, produced, charged or leaked while the player sleeps.
- **The ship still moves:** it keeps coasting along its orbit or path while the rest of the galaxy (orbits, economy, factions) moves forward 8 hours.
- **When you can't sleep:** while thrusting or in supercruise, during alarms (a hull breach, fire, an overload), or with enemies nearby.
- **Multiplayer:** time only skips when every player is asleep.

### Death & respawn

- **Default:** the player respawns at a medical bay with empty pockets and basic clothes. Death comes from running out of oxygen, water, food or warmth, or from losing all head or torso health. Injuries to arms and legs never kill.
- **Respawn points:** fixed places on planets and moons, in space stations, or on ships.
- **Medical bay on your own ship:** an upgrade the player has to buy. The starter ship doesn't have one. Once installed, it becomes a respawn point.

* **Dropped gear:** stays where the player died for 24 hours, then despawns so saves don't keep growing.
* **Respawn cost:** there's no XP or level system. Dying costs the gear you carried, progress, and possibly your ship.
* **Permadeath:** an option chosen when creating a world.

### Open questions

- **Decided:** after a death, the player's ship stays where it was. Whether others can salvage or claim it follows the server's protection mode (see Multiplayer).

## Ship interior & life support

Ships are prefab hulls fitted with modules, and players can modify them structurally. Each room tracks its own pressure, power runs through real wired circuits, and nothing breaks at random: every failure has a cause.

### Hull & modules

- **Default:** buy a prefab hull, then fit modules into its slots and swap them out.
- **Structural changes:** players can modify a hull's structure (for example, adding or removing rooms and changing where modules mount). The player does this work by hand at shipyards on planets or space stations. Later, players can build their own shipyard at their own settlement or on a space station they built.
- **Freeform building:** possible, but meant as an endgame goal for players who've mastered the other systems and have money to spend. It isn't part of the core loop.

### Atmosphere

- Each sealed room is either pressurized or not.
- Hull breaches and open doors to vacuum drain pressure.
- Only pressure is tracked, not separate gases. Breathable means pressurized and supplied with oxygen. Oxygen generators and air tanks supply oxygen, and vents carry it into rooms. Players can mix and match these parts to build their own life-support layouts. Ducts run from generators and tanks to vents in each room, so a cut or closed duct cuts off that room's air supply.

### Power

Generators, batteries, breakers and cables form real circuits that the player routes and manages.

- **With a breaker:** an overload trips it. The player resets it after fixing the cause.
- **Without a breaker:** an overload makes the part fail or explode. The player has to repair the electrical system.

### Damage & maintenance

Nothing fails at random. Failures come from:

- **Damage:** collisions, weapons, the environment.
- **Player-caused failures:** overloads, bad routing, running systems past their limits.

Every fault can be traced to a cause, so a player who understands the systems can avoid it.

### Open questions

- **Decided, module slots:** three sizes (small, medium, large). Every slot has a power connector and a data bus port, so any module can be wired into circuits and computers. A large slot can hold smaller modules, with an adapter.

## Crafting & resources

Simple items are crafted by hand, and everything else is made in machines. Production chains have medium depth. Players learn recipes from blueprints they buy or find, and get raw materials with hand tools, automated extractors and salvage.

### Crafting

- **By hand:** simple, low-tier items such as bandages, basic medicine and field repairs. No machine needed.
- **Machines:** everything else is made in modules on ships or bases (fabricators, refineries and so on). They use power from the ship's circuits and can be controlled by the ship's computers.

### Production chain

Raw resource → refined material → component → finished item. For example: ore → steel plate → hull panel → module. Players can make their own goods or buy any step from the economy.

### Blueprints

- **Bought** from factions and companies.
- **Found** in ruins, wrecks and salvage.

Nothing is known at the start beyond basic hand recipes. A blueprint is the knowledge, and the machine and materials are still needed. Once learned, a blueprint is permanent knowledge for that character (a new character after permadeath starts over).

### Getting resources

| Method | How it works |
| --- | --- |
| Hand tools | First-person drills and cutters for gathering on surfaces and asteroids |
| Automated extractors | Machines placed on deposits that mine over time. They need power and can be automated with PLCs |
| Salvage | Strip wrecks and derelicts for parts, components and materials |

Ships have no mining lasers or drills. Mining is done on foot or with extractors.

### Open questions

- **Decided, extractors:** keep mining while the player is elsewhere in the world, but stop while the player is offline. They follow the same protection and persistence rules as bases.
- **Decided, first machines:** in order of access: general fabricator (components, tools, ammunition), refinery (ore → refined materials), medical fabricator (medicine).

## Ship computer

Computers in the game run a simulated CPU that players program in assembly. The same CPU runs everything from the main ship computer to small embedded controllers. Devices connect to computers over physical data buses. Programming is an optional power tool, not a requirement.

### One CPU, many computers

The same instruction set runs on every kind of computer:

- **Main ship computer:** the ship's central computer, used from in-world terminals.
- **Embedded controllers (like PLCs):** small computers built into devices or set up as stand-alone controllers. For example, one could manage breakers, or seal a door automatically when the room beyond it can't be breathed.
- **Headless computers:** no screen or keyboard. They run on their own and can be reached remotely.
- **Networked computers:** a ship can have several computers that talk to each other.

### Connecting to devices

Devices are wired to computers over a physical data bus. A program reads and writes a device's ports, so if it isn't wired, the computer can't reach it. Data cabling is part of building a ship, like power cabling.

### How the player uses it

- **In-world terminals:** sit down at a screen and type.
- **Programmable cockpit displays:** players can program screens and gauges.
- **Wrist computer:** a dumb terminal with no computing of its own. It controls stationary computers, or remotes into computers set up to allow it. It isn't part of the starting loadout; the player has to get one.

### Role in progression

Coding is optional. The ship's built-in software covers the basics. Players who program get automation, safety interlocks and an edge in efficiency.

### Hardware tiers

Every computer runs the same instruction set, so code works on any of them as long as it fits. Tiers differ in clock speed (instructions per tick), memory and the number of bus ports. PLCs are the smallest and slowest tier, and main ship computers get more capable as the player buys better hardware.

| Tier | Clock (instructions/s) | Memory (16-bit words) | Bus ports | Typical use |
| --- | --- | --- | --- | --- |
| PLC | 1,000 | 1K | 4 | Breakers, door interlocks |
| Basic | 10,000 | 16K | 8 | Starter ship computer |
| Standard | 50,000 | 64K | 16 | Mid-game ships |
| Advanced | 100,000 | 256K (banked) | 32 | Autopilot, fire control |
| Military | 250,000 | 1M (banked) | 64 | Large ships, hacking rigs |

These are starting numbers. Servers cap the total computing each player can use.

### CPU spec (draft)

- **Words and addressing:** 16-bit words. Each address points to one word, and the CPU can address 64K words directly. Higher tiers reach more memory through bank switching.
- **Registers:** eight general registers (R0–R7), a program counter, a stack pointer, and flags (zero, carry, negative, overflow).
- **Instructions:** about 40, each one word long plus an optional value word. They cover arithmetic, logic, shifts, loading and storing, branches, calls and returns, the stack, IN and OUT for bus ports, interrupts, WAIT and HALT.
- **Interrupts:** 16 interrupt vectors, triggered by devices, timers and network messages.
- **Memory map:** RAM, a read-only area for the stock OS (which players can replace), and a bank window on higher tiers.
- **Bus devices:** each device appears as a set of numbered registers on a port. Programs control it with IN and OUT.

### Programming tools

- **In-game assembler:** write and assemble code at a terminal.
- **Higher-level language:** a simple compiled language that compiles down to the same assembly, for when assembly gets tedious.
- **Editing outside the game:** players can write code in their own editor and load it from files. On multiplayer servers it's uploaded as source or a compiled image, and the server treats it as plain data.

### Stock software

The ship's built-in operating system is written in the game's own assembly. Players can read it, change it or replace it, and it doubles as a reference for learning the system.

### Hacking

Computers are hacked through real exploits, meaning actual bugs in the target's in-game code (for example, an unchecked buffer in its software). The attacker needs a connection first: a physical bus port, a network link, or a computer that allows remote access. Patching your own code and the stock OS is how you defend against it.

### Server safety

Player code must never be able to harm the real machine or a multiplayer server. Hacking exists only inside the simulated computers.

- **Interpreted, never native:** player programs are data run by the CPU emulator. They're never compiled to real machine code, and they can't touch files, the network or memory outside their simulated computer.
- **Hard limits:** every computer has fixed memory and a fixed instruction budget per tick. Servers also cap program size, upload rate and total computing per player.
- **Sandboxed build tools:** the assembler and compiler run with limits on time and memory, so a malicious source file can't hang or crash the server.
- **Hardened emulator:** written in memory-safe code and fuzz-tested. Since the game is open source, attackers can read the emulator, so it has to hold up under that.

### Open questions

- **Decided, higher-level language:** a small C-like language that compiles to the game's assembly.
- **Decided, debugger:** included, with breakpoints, stepping, and views of registers and memory.
- **Decided, links between computers:** short-range radio (about 10 km), wired links through docking collars, and station networks. Remote access and hacking need one of these.
- **Decided, stock OS bugs:** each stock OS version ships with a few real vulnerabilities. The company that makes it releases patches, so unpatched ships are softer targets.

## Flight & navigation

Ships fly with real Newtonian physics and real orbital mechanics. The controls feel like Elite Dangerous. A supercruise drive covers distances inside a star system, and interstellar travel moves from gates to jump drives as technology improves.

### Flight model

- Momentum and thrust are simulated, and every body has real gravity. Orbits, transfers and gravity assists all work.
- **Feel:** Elite Dangerous-style manual flight with a stick and throttle. The stock flight-assist software caps speed, as in Elite, to keep flying controllable, and the player can turn it off. Custom flight software written on the ship's computers can do anything, including removing the cap.
- **Leaving the seat:** the pilot can get up mid-flight and walk around the ship. The ship keeps following physics (and autopilot, if it's set).

### Travel

| Scale | How | Notes |
| --- | --- | --- |
| Local (docking, combat, landing) | Thrusters, Newtonian | Flight assist optional |
| Within a star system | Supercruise / warp drive | Leaves normal physics while it's active |
| Between stars, early game | Gates / lanes | Fixed infrastructure built by civilizations |
| Between stars, later | Personal jump drive | Unlocked as technology advances; needs fuel or exotic resources |

### Crew & multiplayer

There are separate crew stations (pilot, engineer, navigator and so on), so eventual multiplayer crews can split up the work. In single-player, the player moves between stations, or the ship computer and autopilot cover them.

### Open questions

- **Decided, supercruise:** no one can pull a ship out of supercruise. The ship drops out automatically at a safe distance from planets and stations, and can't enter supercruise deep in a gravity well.
- **Decided, autopilot:** the stock software includes basic maneuvers (docking, reaching orbit, approaching a target), and players can write or install their own.
- What does a jump drive use as fuel, and how far can it jump?

## Combat

Combat is a full pillar. Ship combat is close-range, Elite-style dogfighting. Shields absorb damage first, and after that hits land on the actual parts of the ship. Fighting on foot plays like a standard shooter built on the body-part injury system, and any ship can be boarded and captured.

### Ship combat

- **Range and feel:** Newtonian dogfighting within a few kilometers, using guns and missiles.
- **Shields:** absorb incoming damage until they're depleted. They draw from the ship's power, so they compete with other systems for it.
- **Hits on specific parts:** once the shields are down, each hit lands on whatever is behind the armor at that spot: modules, cables, rooms. That causes hull breaches, rooms losing pressure, fires, tripped breakers and broken data links, all handled by the systems already described.

### Fighting on foot

- Plays like a standard shooter.
- Damage uses the body-part injury system: legs slow you, arms hurt your aim, the torso cuts stamina and oxygen, and the head blurs your vision.
- The suit can be damaged, so a hole in it during a fight in vacuum becomes an oxygen emergency.

**Enemy NPCs** use a simpler system than the player. Each has a single HP pool, every hit removes HP, headshots remove more, and the NPC dies at zero. They have no per-limb injuries, which keeps them cheap to simulate and easy to read in a fight. Enemies fight until they die: they never surrender and can't be captured.

- **NPC armor:** enemies can wear visible armor, but it doesn't use the player's per-body-part rules. Instead it simply adds to their HP, so better-armored enemies visibly take longer to bring down.
- **Looting:** defeated enemies drop the clothing, armor, suits and weapons they had. Looted gear follows the full player rules once the player equips it. It may come back damaged from the fight, ready to be repaired (proposed).

### Armor & suit protection

Because losing all head or torso health kills, armor and protective suits are what keep a fight survivable. They reduce direct damage to the parts they cover.

- **Coverage by body part:** a helmet, chest armor and limb armor protect their own areas. The head and torso pieces matter most.
- **Range of suits:** from light work suits (cheap and easy to move in) to armored combat suits (heavy protection).
- **Trade-offs (proposed):** heavier armor drains stamina faster and may slow movement. Powered armor draws on the suit battery, competing with thrusters and heating.
- **Wear and repair:** armor absorbs damage and wears down, so it needs repair or replacement through crafting or the economy.
- **Suit integrity:** a hit that gets through can also breach the suit, which makes a fight in vacuum an oxygen problem too.

**Player armor tiers** (starting numbers):

| Tier | Damage reduction on covered part | Stamina drain | Notes |
| --- | --- | --- | --- |
| Work suit | 10% | None | Cheap; starting gear |
| Padded | 20% | +5% | Light protection worn under or over the suit |
| Reinforced | 35% | +10% | Plates over the vital areas |
| Combat | 50% | +20% | Full military suit |
| Heavy | 65% | +35% | Slows movement |
| Powered | 75% | +15% | Draws from the suit battery |

**NPC armor** adds HP: light +25%, medium +50%, heavy +100%, powered +150%.

### Weapons

There are many weapons, spread across damage types so that armor, the environment and ship systems all matter.

**On foot:**

| Category | Weapons |
| --- | --- |
| Melee | Wrench, pipe, combat knife, machete, stun baton, power fist |
| Tools used as weapons | Cutting torch, rivet gun, mining drill |
| Pistols | Holdout pistol, autopistol, heavy revolver, flare pistol |
| Kinetic long guns | SMG, pump shotgun, auto shotgun, assault rifle, battle rifle, marksman rifle, sniper rifle, flechette gun |
| Advanced kinetic | Gauss pistol, gauss rifle, shoulder railgun |
| Energy (power cells or suit battery) | Laser pistol, laser rifle, pulse carbine, plasma rifle, arc projector |
| Heavy & explosive | Grenade launcher, rocket launcher, rotary gun |
| Throwables | Frag, incendiary, EMP and smoke grenades; breaching charge |

**Ammunition types:** standard, armor-piercing, hollow-point (weak against armor), frangible (won't breach a hull, so it's safe inside ships), incendiary (needs oxygen, so it doesn't work in vacuum) and EMP (damages electronics and powered armor). Higher-powered rounds fired inside a pressurized ship can puncture the hull.

**Ships:**

| Category | Weapons |
| --- | --- |
| Kinetic | Autocannon, mass driver, railgun, flak cannon |
| Energy | Pulse laser, beam laser, plasma cannon |
| Disabling | Ion cannon (shuts down electronics), EMP burst (for setting up a boarding) |
| Defense | Point-defense turrets, chaff, decoys |
| Missiles | Unguided rockets, heat-seeking missiles, radar-guided missiles, torpedoes, mines |
| Programmable missiles | Missiles carrying a PLC-tier CPU that runs player code for guidance |

Ammunition and missiles are made in the general fabricator or bought. Energy weapons draw on the ship's circuits, so firing them can overload a circuit and trip breakers like any other load.

### Boarding & capture

1. Disable the target (for example by knocking out its engines, power or flight control).
2. Dock with it or breach its hull.
3. Fight through the interior, where pressure, gravity and power may already be failing.
4. Take control of it, possibly through its computers.

A captured ship can be kept, sold or salvaged.

### Open questions

- **Decided, looting:** defeated enemies drop everything they wore and carried. Their armor comes back damaged.
- **Decided, ship takeover:** by hacking its computers or getting physical access to them.
- All numbers here are starting values, to be tuned in playtesting.

## Star systems & orbital simulation

As in Elite Dangerous, stars, planets and moons follow fixed, predictable orbits that can be calculated from the game clock alone. Ships get the full physics treatment: they feel gravity from every nearby body.

- **Bodies follow fixed paths:** each body's position comes from its orbital elements and the current time. That keeps it cheap and the same every time, so a planet is always where the clock says it should be, even in systems no one has visited.
- **Ships are simulated:** their motion is calculated under gravity from the relevant bodies, which makes orbits, transfers and gravity assists possible.
- **Rotation:** bodies spin, which drives day and night on the surface.
- **Generation:** a system's star type, number of planets and orbits come from a physically based generator (see Galaxy generation).

### Open questions

- Does the ship's simulation feel gravity from every body, or only the strongest nearby one (KSP-style patched conics)?
- How do stations and their orbits fit in: on fixed paths like bodies, or simulated like ships?

## Stations & docking

Stations are places to walk around in, with services, shops and people. How you dock depends on the station's size: big stations have pads and hangars, while small stations and ship-to-ship docking use airlock collars. Players can rent space and eventually own stations.

### Docking

| Station type | How you dock |
| --- | --- |
| Large stations | Ask for clearance and fly onto an assigned pad or into a hangar |
| Small stations, outposts | Line up with a physical airlock collar |
| Ship to ship | Airlock collars (also used for boarding) |

A docking collar can connect power and air between the two sides. Docking can be done by hand, or by an autopilot the player buys or programs.

### Docking bays & size limit

When a ship docks on a pad, the floor opens and lowers the ship into the station. Inside, it's hidden from other players and can't be attacked. This works at stations and at planet ports.

Ships above a size limit can't use docking bays. On planets they can still land on their landing gear away from the port, but they miss out on the benefits of docking, such as safety and being hidden. Players who build very large ships accept that trade-off.

Rules:

- **Bay size:** one fixed size everywhere, for simplicity and consistency. Every ship you can buy fits, so only custom-built ships can go over the limit.
- **What docking gives you:** safety, being hidden, and repairs, refueling and market access from inside the dock.
- **Not something docking gives you:** respawning. Respawn points are set outside the ship, unless the ship has its own medical bay.
- **Oversized ships at space stations:** stay outside and send a shuttle in to dock. The shuttle mounts on the outside wall of the big ship, like an escape pod, and is reached through its own small room (not a full hangar). It can be flown by hand, by autopilot, or by remote control through the ship's computers. Adding a shuttle room is a structural change made at a shipyard, since only custom-built ships ever need one.

Open questions:

- The exact bay dimensions, set by the largest ship you can buy.

### Inside a station

- **Walking around:** shops, bars, mission boards and people to talk to.
- **Terminal services:** repairs, refueling and the market.
- **Rented space:** hangars, storage and workshops.
- **Owned stations:** players can build their own and run a shipyard there.

## Planets & surfaces

Planets are generated from physics: star type, orbital distance, mass and atmosphere decide climate, terrain and whether life exists. Most planets are barren. A surface gets life, settlements or points of interest only when its physics or its strategic value calls for it.

### Generation

- Physical inputs (star, distance, mass, composition, atmosphere) → temperature, terrain, weather, biomes.
- Life appears only where conditions allow it, and it's rare.
- Settlements come from the civilization simulation. They appear where a resource or strategic value draws people.

### What's on a surface (only where it fits)

| Content | Appears when |
| --- | --- |
| Life & ecosystems | Physical conditions support life (rare) |
| Resources to gather or mine | The planet's composition makes them present |
| Settlements & cities | A civilization has a reason to be there (a resource, strategic value, habitability) |
| Ruins & points of interest | History generation or past events left something behind |

### Landing & surface travel

- **Seamless landing anywhere**, with no loading screens.
- **Ground vehicles** carried by the ship.
- **Weather and day/night** from the planet's real rotation and atmosphere.
- **Bases the player builds** on the surface.

### Open questions

- **Decided, base building:** a completely separate system from ship building, with its own parts, rules and building tools. It's built around planet surfaces: foundations, pressurized structures, and connections to extractors.
- **Decided, vehicles in order:** rover first (cargo and passengers), then a fast light bike, then heavy haulers.
- How do bases get power and air: their own generators, or shared systems with similar wiring rules?

## Economy & trading

The economy is a fully simulated supply chain. Every good is made, moved and used up by simulated agents, and prices come out of that activity. It changes constantly and differently in each star system, and those changes affect trade, factions and companies in different ways.

- **Supply chains:** raw resources → processing → manufacturing → consumption. Each step happens at a real place (a mine, refinery, factory, settlement).
- **Prices:** set locally by supply and demand in each system. Nothing is a global price list.
- **NPC traders:** simulated ships actually move goods along real routes. The flow of goods between systems is what links their economies.
- **Each system is different:** a shortage, war, new discovery or blockade in one system changes its prices and production without automatically spreading galaxy-wide. The effects spread outward through trade routes.
- **Who's affected:** factions (stability, war capacity), companies (profit, expansion, collapse) and players (trade opportunities) each feel the same change differently.
- **The player is one actor among many:** their trading, hauling and production feed into the same simulation.

### Companies

- A fixed set of companies always exists (see Civilizations & factions). They never go under, merge or get founded.
- Their fortunes still rise and fall with the economy. Profit, share price and how far they reach into each system all change.
- Players deal with companies by trading their shares, doing contract work for them, buying from them, and owing them money.

### Open questions

- How many kinds of goods are there, and how deep do the production chains go in the background simulation?
- How does the share market work: real order books, or prices set by company performance?

## Civilizations & factions

The galaxy is humans only. Its variety comes from a set of hand-made major factions with distinct cultures, governments and goals, and they change in response to the simulation and to the player.

- **Major factions:** written by hand, with their own culture, look, politics, technology leanings and home territory.
- **Borders and wars:** territory shifts as factions fight, expand or collapse.
- **Reputation and influence:** the player gains standing with factions, takes sides and shifts the balance of power.
- **Links to the economy:** a faction's strength depends on the economy of the systems it holds, and economic shocks can destabilize or strengthen it.

### Major factions (draft)

The lore is kept light: enough for each faction to feel distinct in a sandbox, not a written history.

| Faction | What it is | Where | What it means for players |
| --- | --- | --- | --- |
| Concord Authority | A bureaucratic surveillance state that licenses, taxes and watches everything | The core systems | The safest, most heavily policed space. Enforces debts and bounties, and most starting areas fall under it |
| Halcyon Charter | A state owned by its shareholders, where citizenship comes from holding shares in the companies | Rich industrial systems | Wealth buys rights here. Holding company shares grants access and privileges |
| Hollow Republics | A loose union of frontier mining and labor colonies; poor, proud and self-governed | The frontier | Independent and underfunded. Lots of hauling and defense contracts, and suspicious of the corporations |
| Vanguard Protectorate | A military junta on the border that is always expanding | Contested border systems | Wars, conscription and martial law. A big buyer of weapons and ships |
| The Drift | Not a government: pirates, scavenger clans and wreck-strippers | Lawless space and the gaps between borders | Hostile NPCs, black markets and salvage. No protection |

### Companies (fixed set)

These ten companies always exist. They have offices and markets across faction lines.

| Company | Sector | Ties to gameplay |
| --- | --- | --- |
| Orecore Extraction | Mining | Extractors; mining contracts |
| Halden Metals | Refining | Refineries; buyer of raw ore |
| Tessaract Shipworks | Ships and hulls | Sells ships; runs shipyards |
| Kessler-Vance Arms | Weapons and armor | Weapons, armor, ammunition |
| Saint Clair Biomedical | Medicine | Medical bays, medicine, respawn clinics |
| Lattice Systems | Computers | CPUs, the stock OS, security patches |
| Ansel Freight | Logistics | Hauling contracts; NPC trade fleets |
| Gatewright Consortium | Interstellar gates | Builds and runs gates; charges tolls |
| Pell & Okafor Credit | Finance | Loans, insurance, debt collection |
| Sunfall Power | Energy | Reactors, generators, fuel |

The starting loan can come from any of them, whichever has a presence at the station nearest the spawn point.

### Architecture by planet

Cultures stay distinct mostly through architecture, which follows from each planet's physical conditions:

| Planet condition | Architecture |
| --- | --- |
| High gravity | Low, squat buildings with thick walls and wide bases |
| Low gravity | Tall, thin spires and long arches |
| Thin or no atmosphere | Sealed domes, pressurized tunnels, airlocks everywhere |
| Extreme cold | Buried and insulated; steam and heat vents |
| Extreme heat | Deep underground or heavily shaded; reflective surfaces |
| Oceans | Floating platforms and towns on stilts |
| Tidally locked | Settlements strung along the band between day side and night side |
| High radiation | Shielded, windowless, below ground |

Factions add a lighter layer of their own on top: materials, signage, colors and how much security is visible.

### Open questions

- Do these names and the faction lineup work, or should any be swapped?
- Optional faction storylines: one per faction, or only some?

## Galaxy generation & simulation

The galaxy is Milky Way-sized. Everything is generated from a seed and the game clock, so no system exists in memory until someone looks at it. A changelog of what's happened, plus a cheap simulation of the overall state, covers what a seed can't predict.

### Three layers

1. **Seed + time (free, the same every time):** star positions, system layouts, orbits, planet terrain and climate, resource deposits, and the baseline economy (what each place produces and needs). Any client can rebuild these from the galaxy seed and the current game time.
2. **Overall state (cheap, updated rarely):** a few numbers per system and faction (stock levels, prices, faction strength, control, war status). These are updated on a slow tick, galaxy-wide or per region. This is where wars and economic shocks spread.
3. **Changes log (stored):** everything that broke from the seed: things the player built or destroyed, mined-out deposits, bases, borders that changed, notable events. It's stored sparsely and keyed by location.

When the player arrives somewhere, the full-detail scene is built from seed + time, then adjusted by the overall state, then overlaid with the changes log. Full agent-level simulation (individual NPC ships, station markets) runs only near players.

### Why seed + time alone isn't enough

Seed + time works for anything that runs like clockwork: if you know the time, you know the state. Wars, supply chains and player actions depend on their history, because today's state depends on what happened yesterday. They need the overall-state and changes-log layers.

### Rules

- Generation must give identical results on every machine. Use integer hashing or fixed-point math in the generators, because floating-point results can differ between CPUs and compilers.
- Never store what can be generated again. Store only changes.

## Multiplayer

Multiplayer targets community servers with dozens of players and up to about 100, like Minecraft or Space Engineers servers. The server is in charge of the game state from day one. Server owners decide whether PvP is on, off, or limited to certain zones.

- **Scale:** dozens to about 100 players in one galaxy per server.
- **Hosting:** players and communities run their own servers; single-player runs a local server.
- **PvP:** a server setting: on, off, or by zone (for example, safe areas in secured space and open PvP in lawless space).
- **Crews:** players can crew one ship together at separate stations.
- **Sleeping:** time only skips when every player on the server is asleep. On busy servers that may never happen, and that's fine: the time of day rarely matters much.
- **Player code:** runs under the server's safety rules (see Ship computer).

### Offline players

- **Ships:** stay in the world while their owner is offline. A docked ship is lowered into the station, out of sight and safe from attack.
- **Bases:** always stay in the world.
- **Protection modes (server setting):**

| Mode | Online | Offline |
| --- | --- | --- |
| PvP | Can be attacked | Can be attacked |
| PvP with offline protection | Can be attacked | Protected |
| PvE | Protected | Protected |

In every mode, a docked ship is safe.

### PvE & NPCs

Protection only stops other players. NPC enemies such as pirates and hostile factions can still attack ships and bases in every mode, including PvE.

## Technical architecture

The game is built on a fork of Godot 4. It's designed from day one so that a server is in charge of the game state. All simulation lives in a layer that doesn't depend on the engine, and the code is open source under MIT or Apache-2.0.

### Structure

- **Simulation layer:** plain C# or C++ that doesn't depend on Godot. It contains survival, life support, power and data networks, the CPU emulator, flight physics, the economy, factions and galaxy generation. It runs with no graphics.
- **Client (Godot):** handles rendering, input, audio, UI and local prediction. It never owns the game state.
- **Server in charge from day one:** single-player runs a local server in the same process (as Minecraft does), so multiplayer becomes a networking feature rather than a rewrite.
- **Network efficiency:** clients generate the world locally from the seed. The server sends only the changes log and live entity state.

### Coordinates

Coordinates are nested: galaxy sector (integer) → star system → relative to a body (64-bit) → a floating origin centered on the player for rendering and local physics. 64-bit doubles alone give about millimetre precision out to about 60 AU, which is enough inside a system but not across the galaxy.

### Ship computer runtime

The CPU emulator runs in the simulation layer, with a fixed number of instructions per tick. It gives the same result every time, so the server and clients agree, and player code can't stall the game.

### Godot fork

Keep changes to the fork small and documented so upstream releases can be merged in. The likely changes are rendering at planet scale (terrain LOD, atmospheres) and fixes for double-precision builds.

### Licensing

Code: MIT or Apache-2.0 (Godot itself is MIT, so they're compatible). Apache-2.0 adds an explicit patent grant. Art and audio licensing still needs to be decided separately.

## Decisions log

The main design decisions so far. Each section's open questions list what's still undecided.

| Area | Decision |
| --- | --- |
| Engine | Fork of Godot 4, with a simulation layer that doesn't depend on the engine |
| License | MIT or Apache-2.0 for code |
| Multiplayer | Server in charge from day one; crew stations |
| Gravity on board | Artificial gravity; zero-g only when it fails |
| Interaction | One key for simple objects, hands-on controls for important systems |
| Inventory | Generous, mostly abstract |
| Body | Injuries to body parts, stamina, suit as equipment; armor reduces direct damage |
| Vitals | Oxygen, water, food, body temperature; light and gamey; food and water drain a little slower than Minecraft hunger |
| Time | One real-time clock (1:1); sleeping skips 8 hours, with the player's needs and ship systems paused; in multiplayer everyone must sleep |
| Death | Respawn at a medical bay with empty pockets; no XP system; dying costs gear, progress and possibly the ship; dropped gear despawns after a while; a medical bay on your own ship is a purchase; permadeath is optional; losing all head or torso health kills |
| Ship building | Prefab hulls + modules, with structural changes; freeform building is endgame |
| Atmosphere | Pressure per room |
| Power | Wired circuits with breakers |
| Failures | Damage and player-caused faults only; no random breakdowns |
| Computers | One simulated assembly-language CPU for ship computers, PLCs and headless computers; wired data bus; programming optional |
| Wrist computer | A dumb terminal you have to acquire; not in the starting gear |
| Flight | Newtonian + orbital mechanics with Elite-style controls; the pilot can leave the seat |
| Travel | Supercruise within systems; gates, then jump drives |
| Orbits | Bodies on fixed paths; ships simulated under gravity |
| Planets | Generated from physics; mostly barren; seamless landing; vehicles; bases |
| Economy | Fully simulated supply chains that differ from system to system |
| Civilizations | Humans only; hand-made major factions; changing borders |
| Galaxy | Milky Way-sized; seed + time, plus overall state, plus a changes log |
| Name & tone | coldblackinfinite; gritty System Shock 2-style cyberpunk with options to lighten it; PC only |
| Starting debt | Owed to a company at the nearest station; the company and the government enforce it |
| Flight assist | Stock software caps speed; custom code can do anything |
| Supercruise | No interdiction |
| Blueprints | Permanent knowledge per character |
| Extractors | Mine while you're away but not while you're offline; follow the rules for bases |
| Base building | A fully separate system from ship building |
| Companies | Fixed set of 10; never founded, merged or closed; shares can be traded |
| NPC enemies | One HP pool, headshots do more, armor adds HP; never surrender; drop all their gear |
| Docking | Fixed-size bays fit every ship you can buy; docked ships are hidden and safe; oversized ships send wall-mounted shuttles |
| Server modes | PvP, PvP with offline protection, or PvE (NPCs still attack) |
