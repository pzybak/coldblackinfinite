# Working on coldblackinfinite

A first-person space survival, flying and trading game. A deterministic C# simulation (`sim/`, .NET 10, doubles, 60 Hz) runs on the server and every client; a Godot 4.7.2 .NET client (`client/`) draws it. Also `net/` (protocol), `server/` (dedicated server), `tests/` (unit tests and the career bot), `art/` (Blender Python scripts that build every model), `tools/`.

Start here:
- `docs/status.md`: what is built, what is not, what needs a playtest, what is open, and **Next up**.
- `coldblackinfinite game design doc.md`: the full design.
- `docs/planets.md`, `docs/ships.md`, `docs/sound.md`, `docs/network.md`, `docs/style.md`: per-topic plans and what was built.

## Commands
- Build the client: `cd client && dotnet build`.
- Unit tests: `dotnet run -c Release --project tests [name filter]`. The filter is a substring of a test name. The whole suite takes about 7 minutes: run it once before a commit, not after every change. To run it faster, build once (`dotnet build -c Release tests`) and then run four parts at once with `dotnet run -c Release --no-build --project tests -- --part k/4` for k from 0 to 3.
- Screenshots without touching the desktop: `tools/shots.sh OUTDIR <shot-name filter>` (several at once each need their own `XNUM=101`, `XNUM=111`, …; with `CBI_COST=1` each shot also prints what each part of the ground view costs in GPU time and triangles), or `play` for the full tour (every check prints `ok`). Shots are defined in `client/src/Tester.cs` as `await Shot("name", (w, p, s) => {...}, frames)`. A filtered run prints no `ok` lines; look at the PNGs.
- Linux package: `tools/package.sh linux` writes `dist/coldblackinfinite-linux/` (`VERSION.txt` holds the commit).
- Career bot (long, overnight only): `dotnet run -c Release --project tests -- --career DAYS [SEED] [PLAYERS]`.
- Always set a scratch `XDG_DATA_HOME` before running the game or tests, so the user's real saves and playtest notes are never touched.
- `tools/godot` is not in git. In a new git worktree, symlink it to the main checkout's copy and run `git lfs checkout`, or models fail to load.

## Code style
- Dense C#, often several statements on one line, matching what is there.
- Never put a `//` comment in the middle of a line of code: it swallows the rest of the line. Use `/* */` mid-line.
- `/// <summary>` doc comments in plain English.
- Prefer new files to growing big ones.

## Working rules
- Verify a fix with a quick targeted repro: a single test filter or one shot, seconds long. No long runs after every change.
- The repo is public (Apache-2.0, Git LFS for models, textures, fonts and sounds). Check a diff for personal paths or email addresses before pushing. Never commit `server-data/`, `dist/` or `*.pem`.
- Commit when a piece is finished and push to `origin main`.
- Sounds and other assets must be CC0, or CC-BY with a credit in `licences/`. No Sonniss or BBC sounds. No closed-source middleware (no FMOD, Wwise or Steamworks).
- In-world screens show only what the machine knows: no key hints and no body stats on them. Controls live in the menu's help tables (`client/src/Ui.cs`) and binds (`client/src/Binds.cs`).
- F8 in the game writes a playtest note: a picture, a JSON world snapshot and a line in `playtest/notes.md` in the game's user data folder. Read those when the user says they left notes. Playtest scenarios are on the pause menu's Playtest page (`sim/Playtests.cs`), not on F8.
