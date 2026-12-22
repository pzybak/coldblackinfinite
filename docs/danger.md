# Exploration and danger: decisions and plan

Exploration's first part is built (below); danger is not. This records the user's calls of 23 December 2026 and a plan that follows them. Combat itself (shields, hits on specific parts, weapons, fighting on foot) is in the design document's Combat section.

## Exploration
**Decisions:**
- Chart data is sold through a **cartographers' guild**: a desk at many stations, not every one, plus its own offices in settled frontier systems.
- **Hybrid chart:** the route planner and the chart know which stars sell fuel, so fuel routing works everywhere. Nothing else about an uncharted system shows until somebody sells its data.
- **A small discovery notice** pops up when you reach or scan a system nobody has charted: brief and pleasing, not a big banner, since it happens a lot.
- **You choose what to sell:** the guild desk lists your unsold systems, and you pick which to sell. A system kept back stays secret, and stays yours to sell first later (unless someone else sells it first).
- Being **first** in a system is bragging rights. The discoverer's name goes on the star in everyone's chart. Every visit adds detail to the shared map, for everyone.

**Built (23 December):** `sim/Charts.cs`, `client/src/HudFound.cs`, `client/src/UiGuild.cs`, `client/src/StarMapCharts.cs`, tests in `tests/Charts.cs`.
- A system claimed by any faction is charted already. A wild one is uncharted until somebody sells the guild a survey of it (`World.Discovered`, saved and sent to every client).
- **Surveys:** arriving in an uncharted system starts a survey (`Player.Surveys`). Passing within 40 radii of a world (at least 20,000 km) scans it. Setting down on one surveys it on the ground.
- **The notice:** each first sighting puts up a small card at the top of the screen (UNCHARTED SYSTEM, WORLD SCANNED, GROUND SURVEYED, FIRST TO CHART) with a soft two-note chime. It lasts 2.6 to 4.2 s; worlds seen together share a card.
- **Guild desks:** every orbital station in a frontier system, home's first station, and two in five of the rest. The desk is a section of the station's contracts terminal, listing each unsold survey with its own Sell button, plus Sell all. Pay: 450 cr per system (a quarter of that if somebody charted it first), 120 per new world, 380 per world landed on, times 1 + ly from home / 150. A first system 113 ly out with one world fetches about 1,200 cr. To be balanced in the balance pass.
- **The chart** (the star panel) says "Uncharted. Nothing is known of it but its light", whether it sells fuel, and once charted, by whom and how many worlds are known.
- **Survey contracts** (23 December, `sim/GuildJobs.cs`, test "guild survey contracts" in `tests/Gaps.cs`): every guild desk keeps one job (kind `explore`) to an uncharted wild system within two jumps, near enough to go and come back on one tank: scan two to four of its worlds, and on a third of them set down on one too. Pay: twice what the guild would pay for that survey unasked, plus the jumps and the fuel, as far jobs are paid. Accepting lays the jump course to the star; the system is surveyed as the pilot goes even if somebody charts it meanwhile; the job is handed in at any guild desk, and the survey goes to the guild with it (charting the system under the pilot's name if nobody has). A job to a system charted since it was posted comes off the board. In practice the desks near the wild are Drift dens at the edge of settled space, so these jobs are rare near home.
- **The galaxy chart** (23 December): a charted wild star has a small violet diamond round its dot; zoomed close, or chosen, its discoverer's name shows above it ("charted by ..."). Shots `map-charted`, `map-charted-far`.
- **The star panel** (23 December): a charted system (a faction's own, or a wild one somebody has sold) lists its stations, their kind, faction, what their markets sell and the age of any price list heard from them (`World.ChartedSites`). An uncharted one still shows only whether it sells fuel.
- **Not yet:** a guild office with its own fittings in stations. Skipped: every station's desks are drawn by hand in that station's own view (`client/src/GardensView.cs` and the rest), not from the layout's props, and a layout is shared by every station of its kind while only some have a guild desk; an office would need fittings drawn in each view and a way to show them only where there is a desk. The guild stays a section of the contracts terminal.

**Plan:**
- **What you carry:** a ship records what it sees: the star, the worlds it passed close enough to scan, wrecks, seams, places to land. That record is cargo with no mass, kept until sold.
- **Who pays:** the guild pays by how new the data is (nobody has sold this system before, or nobody has sold it lately), by distance from settled space, and by detail (a world landed on and assayed is worth more than one glimpsed from the arrival point).
- **First discovery:** selling data on a system nobody has sold before puts your name on it, server-wide. The name is held in the sparse galaxy state, so it costs nothing for the systems nobody has reached.
- **The shared map:** sold data fills everyone's chart: which stars sell fuel, which have stations, what the wilds hold. Until someone sells a system, the chart shows only what can be seen from afar (star kind and brightness) and whether it sells fuel. Unexplored space is honestly unknown, and explorers make the map useful for traders.
- **Jobs:** the guild posts survey contracts to wild systems (scan these worlds, assay a seam, find a wreck) as cross-system work, using the existing contract system (`sim/Abroad.cs`).

## Danger
**Decisions:**
- **Tiers by who you meet**, not one flat risk: desperate scavengers in old ships, organised pirate crews, faction police, and faction navies.
- **You can lose your ship and cargo**, but not often. Ship **insurance** is needed.
- **No interdiction.** Supercruise is never broken by someone else.
- **Traps at drop-out points.** Danger lives where ships must arrive: jump arrivals near the star, the approach to a station, the star next to a critical fuel stop on a busy route. A pirate can lie in wait there.
- **Players get the same options** as the computer: lying in wait, attacking, piracy, bounty hunting.

**Plan:**
- **Where traps are:** a jump always arrives near the star, on the side facing where the ship came from (`ArriveOut`). So a trap is placed at a star, facing a direction. Busy routes and fuel chokepoints (where `Galaxy.Fueled` courses are forced through one fuel star) are where computer pirates gather, more so in lawless and wild space and in the Drift. The chart can show reported pirate activity, so route choice is a risk choice: a longer course through policed space, or a short one past a known lair.
- **Arrival:** the drive spends a few seconds cooling down after a jump before it can charge again. In that window an arriving ship is exposed, and the choices are to run in supercruise (which cannot be interdicted, but can be followed to where you drop out), fight, or pay. Supercruise charge-up is the real escape test.
- **Tiers:**
  - *Scavengers:* weak, flee early, want cargo.
  - *Pirate crews:* several ships, demand a share of the cargo first and attack if refused.
  - *Police:* act on warrants (`sim/Law.cs`): demand you stop, fine or seize contraband, fight if you run.
  - *Navies:* only in faction war zones or at major crimes; very dangerous.
- **Insurance:** a policy bought at a station covers the hull and fitted parts, not cargo. After a loss you pay a share of the hull's value to get a ship back at your last insured station. The loan officer from the opening can offer it. With no policy, losing the ship means starting over with what is in the bank.
- **Ship loss:** a ship broken past repair leaves a wreck with her cargo, which anyone can salvage. The pilot survives in a suit and is rescued to the last station they used (with the same rules as the existing clinic rescue).
- **PvP:** players can lie in wait at a star the same way computer pirates do. Attacking someone in faction space is a crime with the same law as everything else. In lawless space only reputation and bounties answer. Bounties posted on players are open to other players.

**Build order** once combat is started: ship weapons and shields, then computer ships that fight with tiers, then traps at arrival points, then insurance and wrecks from losses, then police acting on warrants, then players lying in wait and bounties.
