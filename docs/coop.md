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
