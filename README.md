# coldblackinfinite

You wake up weightless in a dark cabin, on a ship you owe 48,000 credits for. Something tripped a breaker. The ship log says what.

This is a playable build of the first four layers of the [design document](<coldblackinfinite game design doc.md>): body, ship, flight, and one star system. See [docs/status.md](docs/status.md) for what exists and what does not.

## Run it

Linux x86-64, a Vulkan GPU, the .NET 10 SDK, and [Git LFS](https://git-lfs.com), which holds the models and textures. Install LFS before cloning.

    git lfs install
    git clone https://github.com/pzybak/coldblackinfinite.git
    cd coldblackinfinite
    ./run.sh

The first run downloads the official Godot 4.7.2 .NET build (checksum verified) into `tools/godot/`. Distribution packages of Godot often lack C# support, which is why the project brings its own.

## The first hour

1. Float to Engineering. Breaker 3 (HAB) is carrying the heater as well as gravity and trips. Pull the HEATER plug, put it in LIFE or SPARE, reset the breaker.
2. The cargo hold has a leak. Take the hull patch in hand, hold the left mouse button on the hole, then open its valve in Life support.
3. Sit in the pilot seat, press `T` for the map and set a course to the station, then `2` to dock.
4. You owe 48,000 credits on the ship, 1,600 of them every 24 hours. The loan has ten terms, each something worth knowing how to do: refuel, complete a contract, trade, mine, salvage and so on. Doing one for the first time takes 2,400 off.
5. When the debt is paid the ship is yours to name, and nobody tells you what to do next.

What is in the chosen quick slot is in your hand: turn the mouse wheel or press `1` to `9`, and use it with the left mouse button (a pistol fires once per click and reloads itself when empty). `E` works doors, switches, machines and whatever else is fixed in place.

To mine, take a hand drill to a rock cluster, or carry an extractor there, anchor it on a seam and fit an industrial cell; come back and empty its canisters into your pack. To salvage, take a cutting torch to a derelict. Shut a machine's isolator before cutting its clamps. Big things go in both hands; `F` puts them down.

The objective line at the top left follows these steps. `H` shows all controls.

In the pilot seat, flight data is on the ship's displays; hold the right mouse button or `ALT` to look around. `TAB` opens the pack: drag items between squares; the first nine are the quick slots. `M` opens the map, which also shows what every station pays for a chosen good.

## If it runs slowly

*Settings* has *Graphics* (Low, Medium, High) and *3D resolution*. High is how the game is meant to look. On an RTX 2070 Super, Medium takes about 60% of High's time per frame and Low about half. Lowering the 3D resolution keeps the text and displays sharp.

## Playing with others

- **Let people into your game:** load it, press `ESC`, choose *Open to other players*. On the same network they find it under *Multiplayer* by themselves. For people elsewhere, forward UDP port 27415 to your computer and give them your public address.
- **Join:** *Multiplayer* in the main menu.
- **Run a dedicated server:** `tools/package.sh server` makes downloads for Linux (x64 and ARM) and Windows that need nothing else installed, no graphics card and no game files. From the source, `./run-server.sh [FOLDER]`. Settings are in `FOLDER/server.json`; type `help` for its commands, or `/help` in the game's chat as an admin. [How to set one up](docs/network.md#running-a-dedicated-server).

`ENTER` chats, `P` shows who is here and lets you make somebody crew: only you and your crew can fly your ship and use its hold. Your identity is the file `identity.pem` in the game's user folder. Keep a copy if you want to stay the same person on another computer, and give it to nobody. [docs/network.md](docs/network.md) has the details.

## Giving it to somebody

`tools/package.sh` makes copies for Linux and Windows in `dist/` that run without the .NET SDK or anything else installed. The first run fetches Godot's export templates (1.2 GB). Everybody in a game needs the same version; it is written in `VERSION.txt`.

## Playtesting

Start a new game with debug mode on, then `ESC`, *Playtest*. Each entry puts you straight into something worth trying, with the tools for it. `F8` takes a picture and lets you write what is wrong; notes are kept in the `playtest` folder beside your saves, with a copy of the world unless you are in somebody else's game.

## Debug mode

Tick **Debug mode** on the New game page to start without debt. `` ` `` or `F1` opens a console; type `help` for the commands, such as `money 5000`, `give medkit 2`, `goto st1`, `fix` and `god`.

## The computer

The ship's terminal is a 16-bit machine running a small operating system written in its own assembly. Press `F2` at the terminal for the workbench: write assembly or LC (a small C), debug it, and rewire the data bus. Everything works without programming.

## Layout

| Path | What |
| --- | --- |
| `sim/` | The whole game as plain C#, with no Godot dependency. Fixed 60 Hz tick, commands in, state out. |
| `net/` | Network play in plain C#: server, the client's predicted copy of the world, connections. |
| `server/` | The server without a screen. |
| `client/` | Godot project: drawing, sound, input, menus. Never changes game state directly. |
| `tests/` | `dotnet run -c Release --project tests [filter]`, including a scripted first hour. |
| `tools/shots.sh` | `tools/shots.sh OUTDIR [scene]` renders test scenes off-screen. Scene `play` drives the client with real key and mouse events. Needs `xvfb-run`. Scene `art` prints contact sheets of signs, logos and item icons. Set `XDG_DATA_HOME` to a scratch folder to keep test saves and settings away from your own. |
| `art/` | Blender scripts that build the models, and the script that fetches the scanned materials. `art/build.sh [model]` rebuilds `client/models/`; playing the game does not need Blender. |

Signs and sounds are generated in code; item icons are photographs of the item models, taken when the game starts. Models come from the scripts in `art/`. Materials in `client/textures/` are scans from ambientCG under CC0 (list in `CREDITS.txt` there). The typefaces in `client/fonts/` are under the SIL Open Font License, with their licence texts beside them. See [docs/style.md](docs/style.md) for the visual style.

## Licence

[Apache-2.0](LICENSE). Textures and typefaces have their own free licences, listed in [NOTICE](NOTICE).
