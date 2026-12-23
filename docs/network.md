# Network play

The server runs the only real copy of the world. A client generates the same system from the seed, is told what has changed, and sends what its player wants to do.

| File | What |
| --- | --- |
| `net/Server.cs` | `NetServer`: joining, and what each client is told. Call `Before` and `After` around every `World.Tick`. |
| `net/Replica.cs` | The client's copy of the world: prediction and correction. |
| `sim/Mirror.cs` | What the simulation does differently in such a copy: it decides nothing. |
| `net/Codec.cs` | Turns the simulation's classes into bytes, and the difference between two versions. |
| `net/Protocol.cs` | The messages. **Raise `Protocol.Version` whenever a class that is sent changes.** |
| `net/Identity.cs` | Keys and encryption. |
| `net/Udp.cs` | Sockets, through LiteNetLib (MIT licence). Finding games on the network. |
| `client/src/Net.cs`, `Multi.cs`, `Avatar.cs` | Hosting and joining, the pages, other players' bodies. |
| `server/` | The server without a screen. |

## How it works
- **Controls** go to the server 60 times a second, each message repeating the last twelve steps, so a lost one does not matter. The client moves at once using the simulation's own code. When the server's answer differs, the client goes back to it and runs the later steps again; the picture slides over to the right place.
- **Positions** come 20 times a second, the far ones and large crowds less often. Other people are drawn about 100 ms in the past, between two known places.
- **Everything else** (ships' insides, stations, wrecks, what lies about) is sent as differences, up to ten times a second, and only to those near enough to see it.
- **Fields** are sent if they are saved. `[Net]` adds one that is not saved; `[NoNet]` leaves out one that is.
- **The same world from the same seed on every machine.** A client builds systems, ground, cities and the rest from the seed, so every number must come out to the same bit on Windows, Linux and macOS, x64 and ARM. .NET's `Math.Sin`, `Math.Pow`, `Math.Exp` and the like call each system's C library, which rounds the last bit its own way (the CI saw Windows and Ubuntu build different systems from one seed). So the simulation, the network code and the server use `DMath` (`sim/DMath.cs`, `sim/DMathExp.cs`: musl's and fdlibm's functions ported to C#, basic IEEE arithmetic only, licence in `licences/musl-fdlibm.txt`); `Math.Sqrt`, `Floor`, `Round`, `Abs`, `Min` and `Max` are exact and stay. The client uses `DMath` too where it builds geometry from seeds (ground patches, field views, rocks, crash sites); drawing alone may use `Math` and `Mathf`. The culture is fixed to the invariant one when the simulation loads (`sim/Invariant.cs`), and the client, server and tests set `InvariantGlobalization`, so numbers format and strings sort alike everywhere. Strings are hashed with `Rng.Hash`, never `GetHashCode` (randomised per process). After merging code that adds `Math.Sin` and the like to `sim/`, run `tools/portable-maths.sh`; the test "portable maths: nothing in the simulation ..." lists any that are left.

## A lost connection
After 12 seconds of silence the client says so and keeps trying for 90 seconds. The server knows the player by their key, so they are back where they were. If the server itself crashed, the world is as it was last saved (every few minutes, see `SaveEveryMinutes`).

## Who is who
There are no accounts. Every copy of the game makes a key pair and proves it holds the private half when it joins. A server has one too; if another machine answers at a known address, the client says so. Connections are encrypted and cannot be altered or replayed. The address list answers are not encrypted, and the first visit to a server has nothing to compare its key with.

## Running a dedicated server
`tools/package.sh server` makes `dist/coldblackinfinite-server-*` for Linux (x64 and ARM) and Windows. They need nothing installed, no graphics card and no game files. From the source, `./run-server.sh [FOLDER]` does the same.

1. Unpack it and run `./coldblack-server [FOLDER]`. The first run makes `server.json` in that folder; stop it, edit that, and start it again.
2. Open UDP port 27415 (`Port`) in the firewall, and forward it if the machine is behind a router.
3. Join once. The log then shows your key; put it in `Admins` in `server.json` while the server is stopped, or type `admin NAME` in its console.
4. To start it with the machine, use `coldblack-server.service` from the package. It explains itself at the top.

In the game, admins type commands in chat with a slash: `/help`, `/players`, `/kick NAME`, `/ban NAME`, `/say TEXT`, `/save`, `/stop`. Only the console and `server.json` can make somebody an admin.

Back up the whole folder: `world.json` is the world, `server.pem` is the key by which players recognise the server.

## Rules on a server
- `server.json`: `Protect` is `PvE` (only owners and crew use a ship or machine, and players' ships cannot hurt or hail one another), `OfflineSafe` (anybody can while its owner is playing) or `PvP` (always). `LawfulPvP` (default true): false keeps the peace between players' ships in lawful space. `NewPilotHours` (default 2): how long a new character is spared other players' guns and demands, counted while online (`docs/danger.md` phase 5). `ExtractorsEach`, `MaxPlayers`, `Permadeath`, `Debug` (console for admins only), `Invited` (if not empty, only these keys may join).
- The night only passes when everybody is asleep.
- While somebody is away their ship, loan, contracts and extractors wait.
- Each command is checked by the simulation. A client that sends rubbish is disconnected, and one that sends too much is ignored.

## Measured
On a 12-thread desktop, server and clients on the same machine:
- 97 moving players over real sockets: 6 ms of each 16.7 ms tick on average, 51 KB/s to each (about 5 MB/s, or 40 Mbit/s, in all).
- 100 in one station hall: 63 KB/s to each.
- A line with 8 to 12 ticks of delay each way (130 to 200 ms) and 8% loss: 14 corrections in 30 seconds of walking.

- An hour of game time with 12 players flying, docking, trading, salvaging, leaving and coming back on bad lines: 43,200 commands, no difference between clients and server, no growth in memory or time per tick. `dotnet run -c Release --project tests -- --soak 60 12`.

Repeat the first with `dotnet run -c Release --project tests -- --load ADDRESS PLAYERS SECONDS`. More than about 20 players per process slows the test itself down.

## Limits
- Saving a server with 100 ships holds it up for about one tick (16 ms, 2.9 MB).
- Two copies of the game on one computer are the same person. To try it alone, start the second with another user folder: `XDG_DATA_HOME=/tmp/second ./run.sh`.
- Other players do not block one another's way.
