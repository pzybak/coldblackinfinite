# Civilizations

The layer after planets in the build order: the powers that own the stations, what they think of the player, their laws, and their own work. Kept light on purpose: simple named constants, nothing tuned by play yet.

## What is built (22 December)

### Factions (`sim/Factions.cs`)
Each hand-made faction is a `FactionDef`, keyed by name (`Civ.Of(name)`), so a system made from any seed can give its stations to any of them. A name nobody wrote gets a quiet power with no law and no jobs, so nothing breaks.

| Faction | Values | Law | Its own jobs | Rival |
| --- | --- | --- | --- | --- |
| Concord Authority | Order, records, debts paid | Customs scan every hold, every time. Stims are contraband. Fines x1. Warrants refuse docking | patrols, seized goods under seal, bounties on squatters | Vanguard Protectorate |
| Halcyon Charter | Contracts, property, shares | No contraband. Spot checks 30% (none if trusted). Fines x1.25. Warrants refuse docking | consignments (big ones trusted-only), underwriters' recorders, company requisitions | Hollow Republics |
| Hollow Republics | Self-rule, nobody's debt | No customs at all. Fines x0.6. Warrants do not refuse docking | bulk relief lifts to camps, camp supply runs, ground work | Halcyon Charter |
| Vanguard Protectorate | Discipline, the border held | Scans every hold (half the time if trusted). Spirits are contraband (the dry law). Fines x1.5. Warrants refuse docking | requisitions of arms, rounds and parts, bounties, patrols | Concord Authority |
| The Drift | Nothing owed to anybody | None (the squatters in wrecks are Drift) | none | Concord Authority |

Each also has a line on how its stations look and sound, traffic-control hails, customs lines and security officers' lines. The Vanguard Protectorate owns no station in the home system today; the generated systems can give it some.

### Standing (`sim/Law.cs`, `Player.Civic`)
- Per faction, -100 to 100, 0 to start. Steps: **Hostile** at -50 or less, **Distrusted** at -15 or less, **Neutral**, **Trusted** from 15, **Honoured** from 50.
- Earned: +4 for one of its own faction jobs (`FactionJobRep`), and -1 with its rival for each (`RivalCut`). Ordinary contracts are the companies' work and earn none.
- Lost: -3 for a faction job given up or left to expire (`QuitRep`), -4 for a missed loan payment with the faction of the lender's station (`MissedRep`; none while the clamps hold, see `docs/financing.md`), -15 and a 2,000 cr fine with that faction for running from a supervised run (`RunRep`, `RunFine` in `sim/Financing.cs`), and by crimes (below).
- The last cause of every change is kept (`Civic.Last`) and shown on the Standing page; a step change is told in a message naming the cause.
- What it opens and closes: Hostile is refused docking at that faction's stations; faction jobs marked trusted-only need Trusted; customs always scan the Distrusted; fuel and repairs cost 130 / 115 / 100 / 90 / 80% from Hostile to Honoured (`YardRate`).

### Law
Crimes the simulation already sees, each booked as a `Fine` with what it was for, where, how much and when, told on the radio by the station's security:

| Crime | Where | Base fine | Standing |
| --- | --- | --- | --- |
| Contraband found by customs on docking (hold and the packs of everyone aboard; client cargo under seal passes). Goods seized | the faction's stations | 3x local value, at least 250 | -6 |
| Firing a gun on a station (not aboard your own berthed ship) | stations | 400, once a minute at most | -8 |
| Shooting a person on a station or aboard a ship berthed there | stations | 1,500 | -20 |
| Striking a station faster than 6 m/s | stations | 200 + 50 per m/s | -5 |
| Failing to stop for a patrol in space (running from the order, or charging supercruise after it) | the faction's space near its stations | 1,000, once a stop | -10 |
| Firing on a patrol or navy ship | anywhere the faction's ships are | 2,500, once every two minutes | -25 |
| Destroying a patrol or navy ship | anywhere | 15,000 | -60 |
| Firing on a player's ship (not one this power has its own bounty on) | within hail of a lawful station, or a lawful power's system | 2,500, once every two minutes | -25 |
| Destroying a player's ship (the same) | the same | 15,000 | -60 |
| Extortion: a demand for cargo or credits made to a player's ship | the same | 2,000, once a target every ten minutes | -20 |
| Trespass: staying on another player's base (within 10 m of a module) or claim (within 20 m of an extractor's seam) without leave, a minute after the warning, again every 10 minutes while there | ground under a lawful faction's law | 300 | -4 |

Base fines are multiplied by the faction's `Law.Fines`. A fine unpaid for 24 hours (`Grace`) becomes a **warrant**: announced on the radio, and the faction's stations (where `BarsWanted`) refuse clearance with a message naming the amount and the first fine's cause. The wanted get no faction work. Fines are paid at any credit office (the Account page), which clears the warrant. The tow and the replacement ship still work, so nobody is stranded.

**Police in space** (22 December, `sim/Wings.cs`, `sim/Ambush.cs`, `docs/danger.md`): within 25 km of a lawful station, a ship with a warrant is stopped by a patrol of two; one carrying the faction's banned goods is spot-checked now and then at the faction's scan rate. Held still for 5 s, the patrol takes the fines owed from the account (from the cargo if the account falls short), which lifts the warrant, and seizes banned goods, booked as contraband found by customs; then it lets her be for half an hour. Running is fined and fired on. A murderer brings a navy flight. A pirate destroyed in faction space earns a bounty (1,500 cr, scavengers 400), collected at the power's bounty board, and +2 standing. Traffic control sends a patrol to a pirate attack near its station.

**Bounties** (22 December, `sim/Bounties.cs`, `docs/danger.md` phase 5): a power posts its own bounty on anybody it holds a warrant on for 3,000 cr or more, or a fine for destroying a ship: half the fines, 1,000 to 25,000, standing while the warrant does. Firing on and destroying that person in its space is no crime. A hunter who disables them there brings its patrol to take them in; held still, the fines are taken, the hunter is paid out of the bounty and the target is charged it. Players post bounties of their own at any lawful station's bounty board, held by its power with a 10% fee. Every claim is collected at the power's stations, and the wanted collect nothing from the power that wants them. No kill pays more than 80% of what it cost the target.

### Faction jobs (`sim/FactionJobs.cs`)
Each station keeps two of its faction's own jobs (`FactionSlots`) beside the six ordinary ones. They are made from their own rolls, so the ordinary board is exactly what it was without them (tested). They reuse the work the game has: hauls (`seized`, `consign`, `relief` as a bulk lift to a camp), supply (`requisition`, `camp` supply to an outpost), recorders (`insure`) and ground work (`ground`), and add two kinds:
- **patrol**: fly within 20 km of two to four places to log their transponders, then report back. The course moves on to the next place by itself.
- **clear**: a bounty on the squatters living in a wreck, trusted-only; done when none is left alive.

Faction jobs carry the faction's mark on the board, pay a little more than ordinary work, and count for more standing.

### People in the world
- Traffic control hails a ship on the radio the first time she comes within 60 km of a station of another faction, with what the transponder reads if not neutral, and whether there is a warrant.
- Customs speak on the radio after a clean scan; security fines on the radio.
- Security officers on the concourse speak their faction's law and what your transponder reads, owed fines and warrants included.
- Traders fly under a flag: their name boards read `REG. <FACTION>` (`Civ.Registry`: Ansel's fleet under the Authority, independents wherever their owner chose).
- The customs screen at the Exchange heads with the station's faction and shows the visitor's standing, fines due or an outstanding warrant.

### Menu UI
- **Standing** page (button on the contracts page, K): each power in the system and any other you have dealings with, its values, your step and a bar, what it means for you, the last cause, and fines owed.
- **Contracts desk**: a line saying what the faction's desk reads off your transponder; closed jobs say why in red and cannot be accepted.
- **Account** (credit office): a Fines block per faction with each fine's cause, place and time left, and a button to pay.
- Shots: `tools/shots.sh OUT fac-` (`fac-standing`, `fac-board`, `fac-fines`, `fac-customs`, `fac-customs-fined`).

### Tests (`tests/Civics.cs`, run from the end of `tests/Program.cs`)
Factions in 100 systems; standing from contracts, faction jobs, the rival and giving up, and that it is saved; customs (seized and fined, sealed cargo passes, no customs in the Republics, the dry law); warrants (refused at the dock with the reason, no faction work, paid and cleared, hostile refused with the cause, cheaper fuel when honoured); gunfire (aboard your own ship no, on the concourse one fine a burst); boards (faction jobs of the right kinds, the ordinary board unchanged); patrol and bounty from accept to pay; ramming (soft touch no, 14 m/s yes).

## Still open
- **Trespass** (built 23 December, `sim/Trespass.cs`, test "trespass" in `tests/Gaps.cs`): the base or claim speaks on the radio the moment somebody without leave comes on it ("Private ground..."), and tells its owner. Staying a minute (`TrespassGrace`) is a fine under the law of that ground, and every 10 minutes after (`TrespassEvery`); leaving for 5 minutes (`TrespassForget`) makes the next time a new trespass, warned again. The law of a piece of ground (`World.LawOn`) is that of a lawful station on or round the same body, else the strongest lawful power holding the system; in the Drift's space and the wild there is none, so the base only warns. Leave: the owner, their crew (`Player.Crew`), and a list per base (`Module.Allow` on the core, set at the core's console: "who may come onto the base", page `client/src/UiBase.cs`); a claim, and a module outside any base, are open to anyone on any of its owner's bases' lists. `Rules` still decides who may touch whose machines; trespass is only about standing there. Not yet: police who come to remove a trespasser; a lone extractor's claim with its own list.
- **Borders and wars**: no territory changes, no faction strength, no link to the economy's health. The design's "Overall state" layer (a few numbers per faction per system) is the place for it.
- **Prices** at the market do not follow standing; only fuel and repairs do.
- **Police** fly since phase 3 (`docs/danger.md`), and bounty hunters since phase 5. A power does not yet send its own ships after the wanted outside its space.
- **Hollow Republics** never refuse the wanted; they also keep no customs. Whether the Hostile should still be let in there is a call to make.
- **Paying fines remotely**: only at a credit office. Somebody wanted by every faction in a system can still dock at a station of a faction that does not bar the wanted, or be towed in.
- **The Drift** has no stations and no standing (it is not lawful); killing squatters does not change anybody's standing except through bounties.
- Faction storylines (the design's open question) are not started.
