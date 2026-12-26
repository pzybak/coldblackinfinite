# The menus' look ("Hub A")

Approved 23 Dec 2026. Every new menu, window and terminal page is built from the small kit in `client/src/Ux*.cs`, so they all look alike. The mockups (1600x900, the same size as the game's canvas, so pixel sizes carry straight over) are the reference; build what they show and nothing more.

## Files
- `Ux.cs`: colours, type, sizes, and how dates, spans, distances and credits are written.
- `UxDraw.cs`: `CutBox` (the cut-corner `StyleBox`), the big panel, scan lines, the line icons, the credit sign, the body figure.
- `UxParts.cs`: ready-made controls. Each takes the parent container first, adds itself and returns itself.
- `UiTerm.cs`, `TermBits.cs`: the station terminals' frame and parts (below).
- `UiHub.cs`: the hub frame (Tab). `HubPack.cs`, `HubContracts.cs`: its first two redesigned tabs. `HubSyn.cs` (Overview, and before joining), `HubSynMoney.cs` (Treasury), `HubSynSettings.cs`, `HubSynEmblem.cs` (the emblem editor): the Syndicate tab. `HubFleet.cs`: the Fleet tab. `HubBits.cs`: small parts those share (section label, small and rimmed buttons, the online dot, a drop-down, a pop-up menu, a split page, a list that scrolls or fades out). `EmblemArt.cs`: how each emblem shape is drawn, and emblems as textures.

## Colours (`Ux.`)
`Page` behind everything; the big panel runs `Top` to `Bottom` with an `Edge` rim; dividers `Line` and `Soft`. Text from `Strong`, `Body`, `Body2`, `Sub`, `Muted` to `Faint`. Accent `Amber`, lit text `Light`, hurt-orange `Hot`. Primary button `BtnTop`/`BtnBottom` with `BtnInk` (or flat `Amber` with `Ink`). `Good`, `Bad` (+ `BadEdge` for a danger button's rim), `Info` (blue: kinds of thing, treasurer chips). Fills: `Well` (secondary button, empty bar), `Inset` (logo tile, text field), `Seg` (unchosen segment), `Pop` (menus, tooltips). `Ux.A(c, a)` gives a colour at an opacity.

## Type
- `Ux.Wide(size, track)`: Michroma, letter-spaced by `track` ems (0.14 for tabs and buttons, 0.16 for section labels). Always upper case; `Ux.Caps` and `Ux.Btn` upper-case for you.
- `Ux.Reg`, `Ux.Semi`, `Ux.Bold` (or `Ux.Weight(400|600|700)`): Titillium Web for all other text and every number.
- Sizes in `Ux.Sz`: tabs 12, section labels 11, buttons 10, chips 9, small print 14, notes 15, list text 16, rows 17, names 18, a page title 30, the credits at the top 26.

## Words and numbers
- `Ux.Cr(12480)` gives "12,480". The credit sign is never typed: put `Ux.Money(...)` (sign + number) or draw `Ux.Credit(...)`.
- `Ux.Date(now)` gives "GS 412.073 · 06:42" for absolute times (a new game starts on day 73 of 412; the clock agrees with the stations' screens). `Ux.Day(at)` just the day.
- `Ux.Span(s)` for times left ("40 min", "17h 40m", "6 d"); `Ux.Ago(s)` for times past ("8 min ago", "2 days ago"); `Ux.Dist(m)` for distances in space.

## Shapes
- `new CutBox { Fill, Fill2, Grad, Across, Edge, EdgeW, Diag, CutTL, CutBR, Glow, GlowR, Under, UnderW, Scan }` is a `StyleBox`: use it for any panel, button or row. Corners cut top-left and bottom-right: `Ux.BigCut` (28) for the big panel, `Ux.ItemCut` (10) for everything else. The rim runs along the four straight sides only (as an outline clipped by the cut does in the mockups); `Diag` rims the cuts too (the big panel). `Grad` fills from `Fill` (top, or left with `Across`) to `Fill2`. `Glow` is the soft amber light round a chosen thing. `Under` is a line along the bottom (the lit tab).
- `Ux.Panel(canvasItem, rect)` draws the big panel: rim, gradient, scan lines, amber corner marks.
- `Ux.Box(rid, rect, cutBox)` and `Ux.Cut(canvasItem, rect, fill, edge)` draw a cut box straight onto a control.
- Icons: `Ux.Icons` holds the mockups' SVG paths (credit, bulk, charge, clock, cargo, standing, arrow, suit, course, more, pin, trash, chat, ship, station, base, lock, target, search, plus, minus, the vitals', radio, contract, chip, file, tick, back, pause, step, play, reset); add new ones there. `Ux.Glyph(parent, name, size, colour, stroke)` as a control, `Ux.Icon(canvasItem, name, rect, colour)` to draw.

## Controls (`UxParts.cs`)
| Call | What |
|---|---|
| `Ux.Text(p, s, size, colour, weight)`, `Ux.Para(...)` | Titillium label; wrapping paragraph |
| `Ux.Caps(p, s, size, colour, track)` | Michroma section label or heading |
| `Ux.Btn(p, text, Ux.Kind.Primary / Grad / Secondary / Danger / Ghost, action, on, size, pad)` | buttons |
| `Ux.IconBtn(p, icon, tip, action, kind)` | 34 px square icon button |
| `Ux.Chip(p, "OWNER", colour)` | rank or kind in a thin box |
| `Ux.KeyCap(p, "Q")`, `Ux.Keys(p, [(key, what)])` | the faint key strip |
| `Ux.Money(p, v, size, colour)`, `Ux.IconText(p, icon, s, size, colour)` | credit sums; icon + words |
| `Ux.Pair(p, name, value, colour)` | a row with a value at the right |
| `Ux.Item(p, chosen, pick, tint)` | a list row in a cut box, lit amber when chosen; fill the returned panel |
| `Ux.Tile(p, size)` | the sunken square for a logo or emblem |
| `Ux.SubTabs(p, [(name, badge)], chosen, pick, boxed)` | boxed tabs inside a page |
| `Ux.Segments(p, options, chosen, pick, width)` | LOW MEDIUM HIGH |
| `Ux.Toggle(p, text, on, set, big)` | the square switch |
| `Ux.Slider(p, lo, hi, v, set, say)` | settings slider with its value at the right |
| `Ux.Field(p, hint, text, changed, "Send", send)` | text field in a sunken cut box, with a button inside |
| `Ux.Bar(p, () => fraction, height)` | progress bar with a glow |
| `Ux.Row`, `Ux.Col`, `Ux.Spring`, `Ux.Rule` | layout helpers with the mockups' gaps |
| `Ux.Rise(control)` | the open transition: rises 10 px and fades in over 160 ms |
| `Ux.Theme` | a Godot `Theme` for plain controls inside the new frames |

Clicks play the window's click sound through `Ux.Clicked`; buttons take the keyboard focus when a controller is in use (`Ux.Focusing`). While a controller is in use, `FocusRing.cs` draws an amber cut-corner rim round whatever has the focus, everywhere, sliding as it moves. `HubBits.Scroll(p, gap, fade: true)` lists show a thin scroll mark at the right and fade at the foot only while more lies below, and scroll to the focused row.

## The hub
Tab opens it (`Ui.Pack()`, or `Contracts()`, `Syndicate()`... for each tab): a 1260x700 panel centred over the blurred game (`shaders/hub_back.gdshader`). Each tab is an ordinary window (`Show(id, ...)` with an id from `Ui.HubTabs`); `Show` notices the id and puts the window's page into the hub instead of its own panel, so `Refill` and the change signature work as everywhere else. Inside a tab's fill:
- `HubSplit(leftWidth, leftGap, rightGap)` gives the usual two columns with the 1 px divider between.
- `HubKeys((key, what), ...)` fills the faint strip at the bottom; a tab without keys gets its room (Contracts).
- No title, no Close button: Esc, Tab and the tab's own key close it; Q and E (a controller's triggers) step through the tabs.
- Syndicate: Overview, Treasury and Settings (the owner's) as sub-tabs under the emblem and name; the emblem tile opens the editor for whoever the "emblem" setting lets; every button shows only to a member who may use it. Fleet: the crew's shares of the ship's trip (the owner's + and −, the change shown "next trip"), the player's ships wherever they are (from the `f:` blob), and the convoy.
- Comms (`HubComms.cs`): the syndicate's channel, the open one and direct messages; lines heard since joining are kept in memory only (`Talk.cs`, emptied on every load or join). `LiveCol` is a column that rebuilds itself when its signature changes, so the log and the roster keep up without the typing field losing its words.
- Factions (`HubFactions.cs`): each lawful power's step and bar, what it opens and closes, fines owed. Standing changes pop up at the top right (`HudPops.cs`, read off `Civic.Rep` and `Civic.Last`), new finds at the top centre (`HudFound.cs`).
- Codex (`HubCodex.cs`, `HubCodexHome.cs`): a small web browser over the reference. Tabs, bookmarks and recently viewed are kept in `user://codex.json` (`CodexState.cs`), not in the save. Pages for every good, hull, module, weapon, shield, faction and kind of station are made from the game's data (`CodexData.cs`); topic pages are written in `client/codex/*.txt` (embedded in the build), where `= Title` starts a page, `== ` a section, `- ` a list item, `[[Page|words]]` a link, `**bold**`, `{name}` a number from `CodexData.Vals`, and `@area` lines the home page's six areas. A written page with the title of a made one adds its sections to it.

Screenshots: `tools/shots.sh OUT hub-` (in `client/src/TesterHub.cs`).

## Station terminals
Every station terminal (market, shipyard, berths, credit office, contracts, the guild's desk) sits in one frame, `client/src/UiTerm.cs`, built from the Term* mockups: the 1260x700 cut-corner panel over the blurred game, its corner marks in the station's accent, and a header with the faction's mark in a 48 px tile, the station's name (Michroma 10, accent) over the terminal's title (Michroma 22), the tabs, and the credits at the top right. The page gets the room under the header's line: `Ui.TermInner`, 1180x567.

- `Term(id, title, fill, sig, tabs, top, brand, accent, money, sub, glyph)` opens one. Like `Show`, `fill` builds the page into `_body` and runs again when `sig` changes; each tab is its own window id. `tabs` is a list of `TermTab(name, on, open, apart)` (the shown one `on`; `apart` puts a small gap before it, as OTHER SYSTEMS has). `top` adds things to the header before the credits (the market's hold gauge). `brand` and `accent` replace the station's faction's mark and tint (the guild's desk: `brand: World.GuildName`).
- The accent is the station's faction's tint, `Ui.TermTints` (Concord gold, Halcyon blue, Hollow green, Vanguard red, Drift slate); the mark is the faction's own (`Art.Mark`), drawn in that tint by `TermLogo`.
- Q and E (a controller's triggers) step through the tabs; Esc closes, as every window. No key hints are drawn on a terminal: it is an in-world screen.
- `TermBits.cs`: `Card(p, Look.Plain / Lit / Faint / Picked, pick)` (a row or tile in a cut box), `Pay(p, text, price, kind, action, on, tip)` (a Michroma button with "· ₵ price" on it, flat and dim when greyed, `tip` saying why), `Stat` (a number in a card under its label), `Gauge` (name, percentage, bar), `Hull` (a ship's outline from above), `Trim`, `Short` (a part's description on one line). Pages split in two with `HubBits.Split(_body, leftWidth, 32, ...)`, label sections with `HubBits.Head`, and put buttons at the foot after `HubBits.Fill`.
- Pages: `TermHold.cs` (the cargo hold, a ship's own: a glyph in place of a logo, no credits), `TermBench.cs` (the workbench: Code, Debugger, Data cables), `TermMarket.cs` (Hold, Pack, Other systems), `TermYard.cs` (Service), `TermYardFit.cs` (Fitting: slots, stored parts here and elsewhere, parts for sale), `TermYardHulls.cs` (Hulls, with the real financing offer), `TermBerths.cs`.
- `TermCredit.cs`: the credit office's Financing tab. While owed: the sum and the ship it is owed on, payment, next due, arrears, standing, PAY (what is due, or all the player has) and PAY IT ALL OFF; on the right the starter loan's terms, a financed ship's credit record, or with the clamps locked the supervised run (`World.RunOfferFor`, `CTrade("supervised")`). Nothing owed: the credit record and the down payment and finance charge it gets (`World.Offer`), and READ THE TITLE once a loan is paid off. `TermCover.cs`: Insurance (every ship from the `f:` blob, lost ships' rebuilds) and Fines.
- `TermWork.cs`: the contracts terminal's Work tab, with work held that hands in here in a banner at the top; its tabs (`BoardTabs`) are Work, Bounties and Post a Bounty at a lawful power's station (Post a Bounty only where players may fight), and GUILD apart where the station has a guild desk. `TermBounty.cs`: Bounties and Post a Bounty. `TermGuild.cs`: the guild's surveys with a box ticked on each, sold together.
- `TermBits.Card` with a pick takes the focus when a controller is in use: the chosen card takes it as the page is built and moving onto another picks it, so the D-pad walks a list. `TermBits.Line` is a detail row (name, value, a faint rule), `Tile` a contracts stat tile, `Check` a tick box, `Banner` a tinted strip with a button (COLLECT, HAND IN).

Screenshots: `tools/shots.sh OUT term-` (in `client/src/TesterTerm.cs`).

## The menus
The title screen, the pause menu (Esc) and every page they open share one frame (`MenuFrame.cs`): a column of Michroma items at x 140 over the game (the title scene, or the game blurred by `shaders/menu_back.gdshader`) under a dark gradient, the selected item lit amber (`MenuItem`: a band fading right and a bar at its left), and the open page to the right. Like the hub, each page is an ordinary window (`Show`); `MenuPlace` puts its panel into the page area, and `_esc` is what Esc (a controller's B) does on it.
- The column: the title screen's (the stencilled wordmark, Continue with the save's line under it, New game, Load game, Multiplayer, Settings, Controls, Quit), the pause menu's (Resume, Map and Contracts with a controller, Settings, Controls, Open to other players or Hosting, Players when hosting or joined, Playtest in a debug game; set apart, Save and exit to menu and Save and quit, or Disconnect; the save and when it was saved at the bottom left), the settings' categories, or the death screen. On a page opened from it, the column keeps its items with that page's lit; on a list (title, pause) the item in focus is lit.
- Pages: `MenuPages.cs` (title, New game, Load game, pause, death, Confirm), `MenuSettings.cs` (Settings: Graphics, Audio, Controls with the key bindings, Gameplay; and the Controls page of help tables), `Multi.cs` (Multiplayer, joining, Open to other players, Hosting, Players), `Notes.cs` (Playtest, the F8 note window).
- Parts: `SetRow` (a settings row: name, a faint line under it, the control at the right, a line below), `Seg`, `Sw`, `Sl`, `Fld` (segments, switch, slider, field sized for it), `Act` (a page's main button, which the keyboard reaches), `Pick` (a list row lit amber when chosen), `Section` (the page's label).
- Playtest: a scenario has a tick once a note was written in it (each note names its test in notes.md).

Screenshots: `tools/shots.sh OUT menu-` (in `client/src/TesterMenu.cs`).
