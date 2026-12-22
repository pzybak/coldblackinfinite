# Exploration and danger: decisions and plan

Not built yet. This records the user's calls of 23 December 2026 and a plan that follows them. Combat itself (shields, hits on specific parts, weapons, fighting on foot) is in the design document's Combat section.

## Exploration
**Decisions:**
- Chart data is sold through a **cartographers' guild**: a desk at many stations, not every one, plus its own offices in settled frontier systems.
- Being **first** in a system is bragging rights. The discoverer's name goes on the star in everyone's chart. Every visit adds detail to the shared map, for everyone.

**Plan:**
- **What you carry:** a ship records what it sees: the star, the worlds it passed close enough to scan, wrecks, seams, places to land. That record is cargo with no mass, kept until sold.
- **Who pays:** the guild pays by how new the data is (nobody has sold this system before, or nobody has sold it lately), by distance from settled space, and by detail (a world landed on and assayed is worth more than one glimpsed from the arrival point).
- **First discovery:** selling data on a system nobody has sold before puts your name on it, server-wide. The name is held in the sparse galaxy state, so it costs nothing for the systems nobody has reached.
- **The shared map:** sold data fills everyone's chart: which stars sell fuel, which have stations, what the wilds hold. Until someone sells a system, the chart shows only what can be seen from afar: star kind and brightness. Unexplored space is honestly unknown, and explorers make the map useful for traders.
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
