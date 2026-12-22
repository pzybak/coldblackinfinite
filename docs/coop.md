# Playing together, and long trips: decisions and plan

From the user's playtests: a passenger on a friend's ship had nothing to do, and a solo pilot on a long autopilot trip had nothing to do either. Teaming up needed to be easier. The user's calls (23 December 2026):

- **Syndicate** is the name of a lasting player group. **Crew** is the lighter layer: who may come aboard and use a ship, as `Player.Crew` already is.
- **Rule:** crew makes a ship better but is never required. A solo pilot can do everything.
- **Crew roles,** all of them wanted:
  - *Making things on the way:* the fabricator and refinery run through travel. Buy raw, arrive refined.
  - *Engineer's console:* in the engine room. Tune the jump drive for a faster charge or less fuel per jump, at a cost in wear. Keep power and wear in hand. Nothing breaks at random; wear comes from use.
  - *Sensors and gunnery,* combined into one station: active scans find more in uncharted systems (surveys pay more) and spot what is near arrivals; with combat, the same seat runs the turrets.
  - *Trade planning:* the trade terminal and long-distance price reports in flight; accepting contracts by radio.
- **Things to find at stops:** yes. At arrivals and fuel stops the sensors sometimes pick up something near: a distress beacon, a drifting wreck, a cargo pod, a seam, and later an ambush. Each is an optional detour, so a long route becomes small decisions.
- **No time skip.** Time always runs at the same rate.
- **Pay:** contract pay and sales are split automatically among the crew aboard, by shares the owner sets (even by default).
- **Convoys:** a strict shared jump. The leader sets the destination, and the route is planned for the convoy's worst ship (shortest reach, smallest tank). Each member charges, a countdown starts when all are ready, they jump together and come out together in formation. In a system, members' autopilots can follow the leader.

## Syndicate features
- **Roster:** members, who's online, and where (system; docked, landed or flying), shown on the galaxy chart and system map through a syndicate transponder network (so the in-world screens stay honest).
- **Communication:** a syndicate radio channel, and pings that put a place on every member's chart.
- **Meeting up:** "set course to a member". A new player can choose to start at a member's station.
- **Sharing:** members may use and build at each other's bases, and get ship access by syndicate permission. Surveys sold credit the syndicate as well as the person.
- **Ranks:** founder, officer, member. Invitations; leaving; officers can remove members.
- **Later:** a treasury, and big contracts that need several ships.

## Build order
1. Syndicates (roster, locations, channel, pings, course to a member, base and ship permissions) and automatic crew pay shares.
2. Convoys: a shared route, a countdown jump, formation arrival, following in a system.
3. Things to find at stops (also for solo players).
4. Crew stations: making things on the way, the engineer's console, sensors, trade planning. Gunnery comes with combat.

## What was built (step 1 and 2, 23 December)
**Syndicates** (`sim/Syndicate.cs`, page in `client/src/UiSyn.cs`, marks in `client/src/SynMarks.cs`). One command, `CSyn(What, Id, S, N)`, carries every verb: `found`, `invite`, `accept`, `decline`, `leave`, `remove`, `rank`, `share`, `say`, `ping`, `course`, `start`, `pay`, and the convoy verbs below. Each checks who may do it on the server; a hostile client's nonsense is refused and changes nothing.
- A syndicate has a name (unique, 2 to 32 characters), up to 64 members, and ranks founder, officer and member. Officers and the founder invite and remove those below them; the founder promotes and demotes. When the founder leaves, the highest rank who has been in longest takes over; the last one out ends the syndicate. A player is in one syndicate at a time.
- **Roster:** each member's online state and where their transponder last put them (docked, landed, flying, in supercruise, between the stars, on the ground, aboard a station), with the system. Sent to each client only for its own player, in the `y:` state blob (`SynView`), so a client learns nothing of other syndicates. Shown on the Syndicate page (pause menu, or U), as green marks on the star chart (members' stars) and on the system map (members in this system).
- **Channel and marks:** Y opens the chat line on the syndicate's channel (`say`), shown in green. "Mark for the syndicate" on the map's side panel or the star chart's selected star (`ping`) puts the place on every member's chart for ten minutes, three marks a member and twelve a syndicate at once.
- **Course to a member:** to their system if they are elsewhere (the jump course), else the follow autopilot onto their ship if they are flying, else a target on their station or place.
- **Sharing:** "Members may come aboard..." (`share`, `Player.SynCrew`) makes every member crew for that player: boarding, flying and lending under `World.May`, leave on their bases under trespass, and building at their bases (`sim/SynBases.cs`; a module set down at a member's base belongs to the base's owner). Surveys sold to the guild are credited "Name of Syndicate".
- **A new player's start:** while the tow has not let them go (a fresh player, aboard their own ship, the first four hours), a player invited to or in a syndicate is offered each orbital station where a member is (`start`): the ship is moved near it, possibly in another system, and the loan is held there. Once only. The opening's radio story is unchanged.
- **Crew pay** (`sim/CrewPay.cs`): every place that pays a contract or a hold sale goes through `World.Earn`. The crew of a ship's trip are those aboard (and, while docked or landed, those who came off her at that stop); it is split by the owner's shares (0 to 10 each, even by default, `pay`), rounding down, with what is left to the one paid. Pack sales stay the seller's own. Nobody is in two crews at once.

**Convoys** (`sim/Convoy.cs`, `sim/Follow.cs`): `convoy` forms one led by your ship; `cinvite` asks a syndicate mate or a named crew member; `cjoin`/`cdecline`; `cleave`; `cdrop` (leader only). Up to eight ships.
- The leader's jump course is everyone's, planned for the worst ship: the shortest reach, the smallest tank, the least fuel aboard, and each ship's own burn. Fill-ups where any ship needs one; the jump autopilot fills each ship on its own and the convoy waits for all.
- Every drive charges and holds charged; when all are charged and clear of wells the countdown is five seconds, then all jump together and come out side by side, 600 m apart. A member out of the system, more than 5 million km off, not charging (with why) or bound elsewhere holds the convoy, with one radio line each time the reason changes. If the leader leaves, the next ship leads.
- **Follow autopilot** (mode 6, key 6): keeps loose formation on the leader (120 m slots, 900 m in supercruise), follows into supercruise and out, waits while the leader is docked or landed, and hands over to the jump autopilot when the leader starts a jump.

**Not done:** in-world screens do not show convoy state (it is on the Syndicate page and in the autopilot's note); no treasury; the follow autopilot does not land or dock after the leader.

## What was built (step 3, 23 December)
**Things to find at stops** (`sim/Finds.cs` for rolling, placing and losing them; `sim/FindKinds.cs` for what each kind holds; `sim/FindWork.cs` for using them; tests in `tests/Finds.cs`; shots `find-`).
- **When:** coming out of a real jump (not the console's `star`), the ship's sensors roll once for the star. The chance is `World.FindChance`: a share by the system's character (core 20%, farming 26%, industrial 30%, mining 34%, frontier 40%, derelict 46%), 15% more where no lawful faction has a station, capped at 75%, then times `SensorGain` (1 now; the sensor station of step 4 raises it). A star rolled for, hit or miss, is quiet for an hour whoever arrives, so jumping back and forth between two stars finds nothing more. Fuel stops are arrivals like any other, so they roll too.
- **Where and how long:** 200,000 to 1.2 million km from the arrival point (a minute or three on the autopilot), clear of every world's well and of other sites, on a circular orbit round the star that keeps its distance from where the ship came out. It lasts 30 to 60 minutes, then it is gone with all that was left at it (its wreck, crates, ore dug, the ship in distress, anybody's course to it), but not while somebody is in it or an extractor stands on it. Finds are rolled on the server from the world's seed, the star and the moment, kept in `World.Finds` (saved) and planted into their system's sites as `system/fxN`, so they reach clients as roaming sites, are targetable, on the map and the cockpit's target screen, and the autopilot flies to them. They expire in systems nobody is in, and a system with a live find is not forgotten until it expires.
- **Telling the pilot:** a sensor line in the ship's log and radio ("Sensors: cargo pod, 640,000 km off. Cargo pod Ruel-42"), and a small "SIGNAL DETECTED" card (`HudFound`, kind 4). Every ship arriving while a find lasts hears of it, so a convoy coming out together sees the same finds.
- **Kinds** (which by place: data caches only where nobody has charted; ships in trouble and lost cargo where there is traffic; wrecks and seams where there is not):
  - **Ship in distress** (`beacon`): a real Kestrel, Merlin or Pelican held where she drifts, short of fuel (15 to 35), air (60 to 150), a part from the hold (machine, hull patch, cable, sealant), or with her drive burned out. She calls on the radio when a ship comes within 40 km. Alongside (2 km, speed matched within 25 m/s), the clearance key hails her: what she needs comes from the tanks, the hold or the pack, and she pays (fuel at three times its price plus 220, and so on) with +3 standing with the system's lawful faction, then lights her drive and leaves. Without it to spare, or with her drive gone, her crew come aboard: a passage job, paid at the next station you dock at (+2 standing); given up or run out, it costs nothing. Out where no station is, a call is sometimes old and only a wreck is left ("Old beacon"). Never a trap yet: `World.TrapShare` is the hook for ambushes.
  - **Drifting wreck:** a wreck like the derelicts, but somebody's leavings: two machines already cut out, half the plating stripped, the vault and spares crates bare, half the rest. Salvaged as any wreck. No squatters, no recorder jobs.
  - **Cargo pod:** two to four crates adrift. Lifted like any crate and stowed in the hold. 30% of them, where a lawful faction bans something, are that contraband, and customs deal with it on docking as ever. Most of the rest, where a lawful station is, carry an owner's mark: taking one up makes a job to return it there for a finder's share (30% of its worth plus 100); kept past six hours, or the job given up, it is theft under that station's law (a fine of 1.5 times its worth, at least 300, and -4 standing).
  - **Rich seam:** one rock of 16 to 26 m thick with six to nine seams and a few small ones broken off it; drilled as any field.
  - **Data cache:** a lost survey probe in an uncharted system; passing within 3 km with the sensors on reads it into your survey of the system, and the guild pays 150 more for it (times the distance factor). Read once a pilot.
- **Console:** `find beacon|wreck|pod|seam|cache` makes one near the ship in a debug game.

**Not done:** ambushes (with combat); a sensor operator raising the chance (step 4); the ship in distress has no beacon light of her own, and the pod's crates are the hold's crate model, not a pod.
