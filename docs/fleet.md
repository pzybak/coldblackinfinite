# The fleet away from you: stored parts, ships sent for, insurance anywhere

Built 23 December 2026 (simulation, commands, replication, console and tests only; no screens yet). Mockups: TermYardFit (Shipyard, Fitting), TermBerths (Berths), TermCover (Credit office, Insurance). Code in `sim/Parts.cs`, `sim/Ferry.cs`, `sim/FleetView.cs`, `sim/Cover.cs`; console in `sim/FleetCheats.cs`; tests in `tests/Fleet.cs`. Protocol 29, save version 6.

## Part storage at stations

- At a station, a module, gun or shield fitted to the player's ship **in a bay there** can be taken off into the station's stores: `CTrade("store", SLOT)`. Slots: `module0`, `module1` (A and B), `gun0` up to the hull's last hardpoint (Kestrel 3, Merlin 2, Pelican 4), `shield`. The ship's computer is not a part (it is only ever upgraded).
- Any part the player keeps **at this station** can be fitted to their ship in a bay here: `CTrade("fitpart", SLOT, PART)` (`PART` is the stored part's number). Whatever was in the slot goes into the stores here in its place (a swap); nothing is sold.
- **Parts stay where they were left.** A part kept at one station is fitted or sold only there. The player's parts everywhere are on the player (`Player.Parts`), so a screen shows the others greyed with their station.
- A stored part can be sold to the yard where it is kept for half its list price, as taking a part off used to pay: `CTrade("sellpart", "", PART)`.
- Buying a part at the yard (`module`, `weapon`, `shield`) still sells what it replaces for half, as before. To keep the old one, store it first.
- A module keeps its wear in storage. What was paid for a part (`StoredPart.Paid`, at most its list price) comes off the ship's insurable sum when it is stored and goes onto whichever ship it is fitted to.
- **Refused, with the reason told:** no ship of the player's in a bay here; no such slot; nothing fitted there; a part of the wrong kind for the slot; a medium gun on a small hardpoint; a second module of the same kind; a module that is working (a recipe running or a medbay healing); a part kept at another station; the ship held by the lender (clamps locked: nothing comes off her and her fitting cannot change); the ship promised to a ferry; **40 parts** already stored (every station together, `World.PartsMost`). A flagged account is refused at the yard, as every other yard service is.

## "Send here": a ship flies herself to you

At a station, the player pays a ferry pilot to bring one of their ships berthed at another station (in a bay or in storage, in this system or another) to the station where they are: `CTrade("send", SHIP)`.

- **She really flies it.** The ferry (`Ship.Ferry`) sets the game's own autopilots going: she is called up from storage to a bay, launches, the jump autopilot takes her out of the wells and through every jump of her course (stopping for fuel where the course says to), and the docking autopilot flies her into a bay here, queueing like anyone else. She burns real fuel and arrives after the real travel time. **Her system runs while she flies**, as if a player were aboard (`World.Ferries` adds it to the systems kept awake), so anyone there sees her; it sleeps again when she leaves.
- **Price** (paid up front): the fuel the trip burns at the fuel price where she is (each jump's fuel by her mass, plus 2 units for flying in each system), plus the pilot's fee: **600 cr, and 300 cr a jump**. The pilot puts that fuel in her tanks before she leaves, as far as it fits; fuel stops on the way are already paid for. Examples: a Kestrel across the home system 618 cr; a Kestrel one jump away 1,179 cr (31 fuel).
- **Time reckoned** (shown before paying): 210 s up and out, 90 s a jump, 240 s in to a bay. Measured: 420 s across the home system, 470 s for one jump. The card's `Ferry.Eta` is moved on as she reaches each system.
- **Refused, with the reason told:** not at a station; not the player's ship; she is not berthed at a station (out in space, landed); she is here already; either end is a ground port ("ferry pilots fly only between stations in orbit"); the lender holds her clamps; the account is flagged; she is in a convoy; somebody is aboard her; two ferries already under way for this captain (`FerriesEach`: each keeps a system running); her hull under 50%; her flight controls or jump drive without power; the station here would refuse her clearance (a hostile standing or a warrant with its power); no course from her star, or more than 120 ly in a straight line; not enough credits.
- **Calling it off** (`CTrade("unsend", SHIP)`): before she has left her bay, the pilot's fee is refunded (the fuel stays in her tanks). Once she is away, nothing is refunded and the pilot puts her in at the nearest station that will have her.

### What happens when things go wrong (decided for the user)

- **Attacked:** the pilot does not fight, answer hails or run; the autopilot flies on, and the owner is told she is under fire (once a minute). If her hull falls below 35% he breaks off and **puts in at the nearest station in that system that will give her clearance**; the ferry ends there and the owner is told where she is and why. Nothing is refunded.
- **Lost:** if she is destroyed the ferry ends; it is an ordinary loss (insurance pays if she was insured and it was not the law; her wreck is marked for her owner). The pilot is not a person in the game.
- **The destination refuses her** (the owner became hostile or wanted with its power while she was on the way): when she reaches its system the pilot puts in at the nearest other station there that will clear her. If no station in that system will, the ferry ends and she holds position where she is, for her owner to fetch.
- **She cannot go on** (no course, the autopilot cannot jump or dock after several tries): the pilot puts in at the nearest station that will have her, or, with none, leaves her holding position.
- **Somebody boards her in space**: the pilot hands her over and the ferry ends. While she is still in her bay he waits for anyone aboard to get off before launching.
- **Her owner goes offline:** time stands still for her, as for everything of theirs. She stops where she is (out in space she is parked as any ship of an absent owner), her system may sleep, and she goes on when the owner is back.
- **Clamps locked while she waits in her bay** (the owner defaulted): the ferry ends.
- Her ship's log notes the ferry; the pilot's routine autopilot chatter is not told to the owner (only the start, being under fire, putting in, and arrival).

## Insurance from anywhere

- A ship can be insured or renewed at **any credit office wherever she is**: in a bay or in storage at another station, at another star, in flight. No surveyor's visit. `CTrade("insure", SHIP)` as before.
- Refused within **5 minutes of her being hit** by anybody (`World.CoverQuiet`): "Pell & Okafor write no cover on a ship under fire".
- Everything else is unchanged (`docs/danger.md` phase 4): a week for 6% of the insured value, renewing runs on from the end of the term and takes her fittings and value afresh, and she is rebuilt after a loss at the station where the policy was bought or last renewed: the credit office the player was at, not where she was.

## Console (debug games; admins on a server)

- `parts`: the slots of the ship in a bay here, and every stored part with its number and station. `parts store SLOT`, `parts fit SLOT N`, `parts sell N`.
- `send`: each ship, where she is, and what sending her here would cost or why not; ferries under way. `send SHIP` (name or id), `send off SHIP`.
- `insure SHIP`: insure a ship wherever she is (at a credit office).

## What the screens need

A game is sent whole only the ships in its own system, so every ship of the player's, wherever she is, now comes in the `f:` blob: `World.FleetFor(player)` gives a list of `ShipCard` on the server and on a copy.

- **ShipCard:** `Id`, `Name`, `Model` (hull id), `Sys`, `At` (station id, empty when not berthed), `Place` (the station's name, the star's name in flight, the ground place, or the star she is jumping to), `State` (`MateState`: Docked, Landed, Flying, Cruising, Jumping), `Bay` (-1 in storage or away), `Hull`, `Fuel`, `FuelMax`, `Value` (what she can be insured for), `Premium` (a week), `Clamped`, `Ferry` (the ferry bringing her, or null), `Send` (a `SendQuote` for sending her to where the player is, or null) and `SendWhy` (why it cannot be done; set together with `Send` when the only problem is money, so the button can show the price greyed).
- **Berths (TermBerths):** each card. "In bay N · in use" from `Bay` and `Player.Flies`; "In storage below" when `At` is here and `Bay` is -1; "At STATION · N jumps" and the SEND HERE price from `Send.Price` and `Send.Jumps` (or `SendWhy`); "On its way here · arrives in N min" from `Ferry` (`To`, `Eta`; `World.FerryLeft(ship)` on the server; `Ferry.PutIn` and `Ferry.Why` when the pilot is putting in elsewhere). Commands `CTrade("send", ID)`, `CTrade("unsend", ID)`, and the existing `recall`/`fly`. `SendQuote`: `From`, `To`, `Jumps`, `Ly`, `Fuel`, `FuelCost`, `Fee`, `Price`, `Time` (seconds).
- **Fitting (TermYardFit):** the ship in a bay here (`World.ShipAt(player)`); its slots `World.SlotsOf(ship)` with `World.FittedIn(ship, slot)`, `World.SlotKind(slot)`, and the hardpoint names from `Weaponry.MountsOf(model)`; "In storage": `Player.Parts` (`Id`, `Kind`, `Item`, `Station`, `Wear`), those here (`World.PartsAt(player, station)`) lit and the rest greyed with "stored at STATION"; names and prices from `World.PartInfo(kind, item)`. Buttons: MOVE TO STORAGE `CTrade("store", SLOT)` (greyed with `World.CantStore(player, ship, slot)`), FIT FROM STORAGE `CTrade("fitpart", SLOT, PART)` (`World.CantFitPart(...)`); a sell button, if wanted, `CTrade("sellpart", "", PART)`. For sale: as before.
- **Insurance (TermCover):** every card: "Value:" `Value`, "Cost to rebuild:" the policy's `Excess` (or 15% of `Value` before one is bought), the premium on the button `Premium`; the policy in `Player.Policies` (`Until`, `Station`: shown "at STATION" when it is not here). `World.CantInsure(player, ship)` on the server; on a copy the card's numbers and `Ship.HitAt` are not sent, so the reason comes back as a message.
