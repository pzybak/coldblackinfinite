# Ship financing, and the way out of locked clamps

Built 23 December 2026 (simulation, commands, replication, console and tests only; no screens yet). Code in `sim/Financing.cs`, console in `sim/FinCheats.cs`, tests in `tests/Financing.cs`. Protocol 28, save version 5.

## The starter loan, as before

48,000 cr owed, 1,600 cr every 24 h. A missed payment adds the payment to the arrears, a fee of 10% of the payment to the debt and costs 4 standing with the faction of the lender's station. Two missed: the account is flagged and most services are refused. Three missed: default, and the docking clamps lock on docking. Paying off the arrears at a credit office puts the account back in good standing. The ten terms (`sim/Terms.cs`) belong to the starter loan alone.

## Financing a hull

- Once nothing is owed (the starter loan paid off, or any later loan), a player may finance a Merlin or a Pelican at a station's shipyard (a station whose yard desk is "Shipyard & services"; the outposts' and ports' "Fuel & repairs" desks do not lend). One loan at a time.
- Command: `CTrade("finance", HULL)`. Refused, with the reason told: not at a shipyard; a hull not sold new; the account flagged; a loan outstanding; a warrant from the station's faction; four hulls already; not enough for the down payment.
- The down payment is charged at once. What is left plus a finance charge is the new debt, paid every 24 h through the same machinery as the starter loan (payment, next due, missed, arrears, standing, the lender, the station). The lender is the first company of the station where the hull was financed.
- The new ship stands as the loan's security (`Loan.Ship`): in default it is the one the clamps lock. The player's other ships are free. If the financed ship is lost, every ship the player owns stands as security again, as with the starter loan. No repossession.
- A financed ship's loan has no terms: no allowances, no walk-through on the radio, no objectives. The officer only warns of missed payments.
- The ship cannot be renamed while she is still owed on; the player's other ships can.
- Paying early: any credit office takes any amount, as before. The finance charge is added when the loan is made, so paying early saves nothing (a first guess, kept simple).

### Numbers

| | |
|---|---|
| Down payment | 30% of the price with no record, 5 points less per point of record, between 10% and 60%; rounded up to 100 cr |
| Finance charge | 15% of what is left after the down payment with no record, 2.5 points less per point of record, between 5% and 30%; added to the debt once |
| Term | 30 payments, one every 24 h (the starter loan's 48,000 / 1,600); the payment is what is owed over 30, rounded up to 10 cr |
| Record points | +1 per loan paid off with no payment missed on it, -1 per payment ever missed, -2 per supervised run run from; between -6 and +4 |

What that comes to:

| Record | Merlin (26,000) | Pelican (140,000) |
|---|---|---|
| None (score 0, a debug game) | 7,800 down, 20,930 owed, 700 a day | 42,000 down, 112,700 owed, 3,760 a day |
| Starter loan paid cleanly (+1) | 6,500 down, 21,938 owed, 740 a day | 35,000 down, 118,125 owed, 3,940 a day |
| One payment missed ever (-1) | 9,100 down, 19,858 owed, 670 a day | 49,000 down, 106,925 owed, 3,570 a day |
| Best (+4) | 2,600 down, 24,570 owed, 820 a day | 14,000 down, 132,300 owed, 4,410 a day |
| Worst (-6) | 15,600 down, 13,520 owed, 460 a day | 84,000 down, 72,800 owed, 2,430 a day |

A better record always costs less in all (down plus owed) and asks less up front; the daily payment can be a little higher because more is financed.

### The credit record

`Player.Record` (`CreditRecord`): `Paid` (loans paid off), `Clean` (of those, paid with no payment missed on that loan; `Loan.Late` counts a loan's own misses), `Missed` (payments missed ever), `Fled` (supervised runs run from). Saved and replicated. A save from before (version 4 or older) gets one clean loan if its starter loan was already paid off, and its current missed payments.

## A flagged account may sell

While the account is flagged (two or more missed), selling at the market is allowed again. The lender takes the proceeds to the arrears first (they also come off the debt, as any payment does); the seller keeps whatever is left once the arrears are clear. Clearing them puts the account in good standing (missed back to 0). Buying, new contracts and the other services stay refused. Selling charts is not a market sale and stays refused.

## The supervised run

- Offered at the credit office when the clamps are locked (in default, with a ship held for the lender in a bay at this station) and the player cannot pay the arrears from their credits. Command: `CTrade("supervised")`. Query for a screen: `World.RunOfferFor(player, out why)`.
- One haul contract: up to 24 of a good this station makes or stocks (as many as fit the held ship's free hold; a full hold is refused with "sell something to make room"), to the nearest orbital station in the same system that will give clearance, within 3 hours. Its pay is the arrears (rounded up), and goes straight to them, so one finished run puts the account back in good standing.
- The clamps on that ship open for the trip. Only one run at a time.
- Running from the law: giving the job up, letting it run out, docking anywhere but the destination (including back where it started, once she has left the bay), or leaving the system. Each means a fine of 2,000 cr (times the faction's fine scale) and 15 standing lost with the faction of the lender's station (`Book` in `sim/Law.cs`, so it becomes a warrant if unpaid for a day), a point on the record's `Fled`, the lender's cargo written off out of the hold, and the clamps lock again wherever she next docks. Ship lost on the run: the run ends with no fine and the arrears stand.

## The loan's clock stops while the clamps hold

While the account is in default and a ship held as security is in a bay or in storage at any station, payments falling due add no arrears, no fee and no missed payment, and cost no standing; the arrears stay frozen. The same during a supervised run (so the run's pay, the arrears at the start, always clears them). A ship in default flying free still runs up fees: docking anywhere clamps her and stops the clock.

## Console (debug games)

- `fin`: the loan, the record and the offer on each hull.
- `fin offer HULL`: the offer, and why it cannot be taken now.
- `fin buy HULL`: finance it (at a shipyard).
- `fin miss N`: N payments missed at once (at most 30).
- `fin run`: ask for a supervised run.
- `fin record CLEAN MISSED FLED`: set the record.

## What the future screens will need

The Financing tab (credit office) and the shipyard's Hulls tab can read all of this from the player and the world; nothing is server-only.

- **An offer** (`World.OfferFor(player, hull)` or `World.Offer(record, hull)`, a `FinanceOffer`): `Price`, `Down`, `DownPercent`, `Owed` (after the down payment, with the charge), `ChargePercent`, `Payment` (every 24 h), `Term` (payments). `World.CantFinance(player, hull)` gives the reason a button would be greyed, or null.
- **The loan** (`Player.Loan`): `Lender`, `Station`, `Debt`, `Payment`, `NextDue`, `Arrears`, `Missed`, `Standing`, `Ship` (the financed ship's id; empty for the starter loan), `Starter`, `Late`. `World.Clamped(ship)`, `World.Pledged(player, ship)`, `World.Frozen(player)`.
- **The credit record** (`Player.Record`): `Paid`, `Clean`, `Missed`, `Fled`, and `World.Score(record)`.
- **The supervised run on offer** (`World.RunOfferFor(player, out why)`, a `RunOffer`): `To` (station id), `Good`, `Qty`, `Pay`, `Time` (seconds), or the reason there is none.
- **The run under way** (`Player.Run`, a `SupervisedRun`): `Job` (its contract in `Player.Jobs`), `Ship`, `From`, `To`, `Sys`, `Pay`, `Expires`, `Left` (she has left the bay).
- Commands: `CTrade("finance", HULL)`, `CTrade("supervised")`, and the existing `CTrade("pay", "", N)`, `CTrade("deliver", JOB)`, `CTrade("quit", JOB)`.
- Today's market screen is no longer closed to a flagged account (selling goes to the arrears; the sim refuses buying with a message). The cockpit's CLAMPS LOCKED BY LENDER reads `World.Clamped`.
