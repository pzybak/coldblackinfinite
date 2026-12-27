# Sound: where it stands and where to take it

Research notes, 16 December 2026, after the evening playtest called the radio static "horrendous".

## What there is now (after steps 1 and 2, 16 December)
- **Recorded sounds load from files.** `client/sounds/*.ogg` (CC0, mono, 44.1 kHz, in Git LFS) are listed in `client/src/SoundBank.cs`: a name, one or more files picked at random for variation, a base volume, a pitch range, loop or not, and the synthesised sound that stands in if the files are missing. Any name without a file still plays its synthesised version from `client/src/Sfx.cs`, so sounds can be replaced one at a time. `tools/sounds.py` rebuilds the files from the downloads; `licences/SOUNDS.md` records every source, author and licence.
- **Sounds at a place.** `Sfx.At` plays a one-shot from an `AudioStreamPlayer3D` under the ship's node; `Sfx.Spot` is a loop at a place (two players, one clear and one muffled, crossfaded).
- **The ship is an instrument** (`client/src/ShipSound.cs`): the oxygen generator's fan, the water recycler, the heater, the gravity generator, the supercruise drive and the reactor each run their own loop at their fixture, louder while working, and only while powered. Losing power spins a machine down over a couple of seconds with its pitch sagging; power back spins it up. Doors and breakers sound where they are when they move (also when a breaker trips by itself, or the airlock opens at the end of a cycle). The airlock pump runs at the airlock; a breach hisses at the hole, as loud as there is air left to push out. Every 15 to 60 seconds the hull knocks or creaks somewhere.
- **Air and doors.** A sound in room R reaches the listener straight through the air only if no shut door is between them, and only as loud as the thinner of the two airs (R's and the listener's) allows. Through one shut door it is muffled (the Behind bus, a 520 Hz low-pass) and halved; through two, a fifth. Standing on the deck or sitting, the frame carries a little of everything even in vacuum, muffled. So in a vented airlock you hear the ship's machines as a dull rumble through your boots, and nothing at all once you float free.
- **Footsteps** on the deck, one per stride, quieter crouched; in vacuum they come through the suit.
- Buses: World (low-pass following the air around the listener), Guns (reverb, limiter), Suit (1.4 kHz low-pass), Behind (520 Hz low-pass, into World).
- The radio has no continuous static; the synthesised squelch at the ends of a line stays until a recorded one is found.

### Replaced so far, and what to listen to first
Judged only by description, length and spectrum, so all of them need a listen. In order of how much they matter:
1. `door`: a pneumatic puff with a heavy metal clunk as the leaf lands. Built from two sources; the timing (clunk at 0.2 s) was set to the 0.3 s the door takes to move.
2. `fan` (oxygen generator, Life support): a large fan loop, blade beat about 5 Hz. The loudest machine.
3. `reactor` (Engineering): a synthesised steam-boiler rumble from OpenGameArt, the least sure fit.
4. `grav` (gravity generator): a deep 78 Hz hum.
5. `breaker_on` / `breaker_off`: a real circuit breaker.
6. `alarm`: a short two-tone alarm, about 1.8 s per cycle. May be too shrill or too "game".
7. `step`: boots on a hard floor (metal heel on concrete). Footsteps are new, so their loudness (`SoundBank` "step", 0.25) needs a judgement too.
8. `clunk` (heavy metal plate), `knock` and `creak` (the hull), `switch` (devices, plugs, the lamp), `click` (menu and terminal buttons: real switch clicks).
9. `pump` (airlock), `recycler`, `heater`, `drive`, `vent` (room tone of air in the ducts).

### Step 3, 17 December
- `squelch` (three takes): band-limited static from Kenney's interface pack with the click of the key in front, at the end of each radio line. Quieter than the synthesised one (`SoundBank` 0.5).
- `crash` (three takes): a ship meeting something: a low thump, buckling plate, a low-passed crunch and loose metal settling after it.
- `hiss`: the steady start of four steam releases, levelled and joined into a 2 s loop; breaches, the airlock and wind on the hull.
- **Rooms ring.** The reverb that followed the room on the Guns bus now has a lighter twin on the World bus, set from the same room volume and air, so doors, clunks and machines sound like the room they are in.
- **Other ships are heard** (`client/src/ShipsHeard.cs`): an engine loop at each ship under thrust within 150 m, as loud as she burns (`ShipView.Burn`, from what clients already know of her thrust). Straight through the air you stand in (a bay, a world with air), faintly through the hull when you are aboard your own ship, not at all in vacuum. It is the synthesised `engine` until a recording is found.
- Not done: a recorded pistol (step 6), a voice for the radio (the radio is text).

### Step 4, 20 December: flight
- **The drive** (`thrust`): a steady stretch of a long thruster burn, low-passed, as a loop in the engine room (`ShipSound.Flight`). As loud and as high as the ship is pushed forward (`Felt`); it reaches the cockpit through the doors when there is air and through the frame when there is not. It replaces the synthesised `engine` loop that played everywhere at once.
- **Manoeuvring thrusters** (`rcs`, three takes): a short pop and roar at a corner of the hull, on the side the push comes from, every 0.16 to 0.3 s while she turns or slides. They are outside the hull, so in vacuum they come only through the frame to someone seated or standing.
- **Other ships** (`engine`): a large engine loop, replacing the synthesised one in `ShipsHeard`.
- **Supercruise** (`warp`): a deep drone of two engine loops. The kick going in and out (`boom`, `thud`) and the spool-up (`charge`) stay synthesised.
- **Docking**: the clamps (`clamp`, two takes: a hydraulic push, then the jaws) just after the skids touch the pad; the bay lift's motor (`lift`) under the ship while it lowers or raises her; a `clunk` where it stops and starts; the clamps letting go (`unclamp`) as she leaves the shaft.

### Steps 5 and 6, 20 December: stations and the pistol
- **A station's hall** (`station`): a low ambient loop under everything while you are in a station and not aboard a ship, in place of the synthesised one. The room reverb on the World bus already follows the room you stand in.
- **People talking** (`crowd`): a concourse recording low-passed to about 1 kHz so no word can be made out. It grows with the people drawn within 22 m of you (`Person.All`, `Main.Crowd`) and with the air. It is the one CC BY sound: its credit is in `licences/SOUNDS.md`.
- **The pistol** (`pistol`, three takes; `pistol_far`, two): a 9 mm Walther PPQ from The Free Firearm Sound Library (CC0), close and from further off. The outdoor tail is cut to 0.55 s so the Guns bus can add the room. The synthesised punch stays under it for the thump through the hands, and the slide, magazine and cases stay synthesised. In vacuum one's own shot is still only the punch and the mechanism through the suit. `Sfx.Gun` falls back to the synthesised layers if the files are missing.
- Also fixed: the ship's machine loops used the Kestrel's room numbers, which threw on every frame aboard a Merlin (six rooms) and placed them wrongly on a Pelican; they now use the room their fixture is in.

Still synthesised: wind (worlds with air), hum, fire, drill, torch, jet, breath, murmur, charge, boom, hurt, cash, msg, deny, pick, spray, repair, suit, key, trip/thud stand-ins, and the whole pistol.

### 21 December: cities
- **Traffic** (`city`, synthesised in `client/src/SfxCity.cs`): a low bed of traffic all round, swelling slowly, and nine electric cars in its 26 s loop going by close, tyres hissing and a motor whine a little high coming and low going. Louder where the city is dense and near a kerb; fades out by 500 m up; a third as loud from a seat or inside a ship.
- **People on the pavement** (`street`, the station's `crowd.ogg` again): by the density and how near the eye is to a pavement; gone by 50 m up.
- Both levels come from `PeopleView.Hear`. Not yet heard by anyone: the levels are a guess from the signal's RMS.

### 22 December: the jump drive, bases, extractors on the ground, the charts
Everything built since 18 December that made no sound. Not heard by anyone yet: levels are matched by RMS to the ship's machines (the files are levelled to -18 dB like the others; the synthesised loops are built to about the same) and need a listen.
- **The jump drive.** While it charges (12 s), `spool` (synthesised in `client/src/SfxMachines.cs`: a big rotating machine's harmonic hum on 38 Hz with a slow moan over it; darker since 27 December) runs in the engine room as a ship's machine does (`ShipSound.Flight`), louder and higher as the charge nears the jump: its pitch goes from 0.6 to 1.1 times. Cancelled or jumped, it runs down over 3 s with its pitch sagging. The jump itself (`jump`, recorded): a low slam through the frame, plates flexing, the hull ringing and a long low roll (7.5 s; since 27 December slowed, low-passed and with a sinking low tone under it, `deepen` in `tools/sounds.py`, as the first one was called brash and bright), with a jolt of the view and the pad. Between the stars (6 s) `transit` (synthesised): a deep rumble with two low tones beating slowly, heard everywhere aboard. Dropping out (`dropout`, recorded): a shorter jolt, the hull settling and a knock. All of it is the ship's structure, so it is heard in vacuum too, dull through the World bus's filter. `client/src/JumpSound.cs`.
- **Base machines** (`client/src/BaseSound.cs`): each module runs its own loop at its place while it has work and power, spun up and down as a ship's machines are: the ice drill's `auger`, the `melter` (its heater and boiling water), the `electrolyser` (bubbling cells and a rectifier's hum), the `refinery` (crushers and rollers), a silo's `conveyor` while it has extractors to empty and room, the base `reactor` (the ship's reactor loop, lower, a little louder under load), a `charger`'s transformer hum (synthesised) with a relay's click as each cell is done, the greenhouse's fans and the base computer's fan (the duct `vent`, faster), the core's electronics (`hum`), the maintenance `drone`'s rotors (synthesised) following it as it flies. "Working" is the sim's own test (`World.Busy`, also used by the base's power share) and only while the base is being worked out (its core's clock is less than 150 s old).
- **The hab**: its room's air fan heard inside, its lock's pump and air while it cycles, and each door of the lock as it opens or shuts, like a ship's airlock.
- **The freight lander**: the drive loop (`thrust`) at the lander, heard up to 900 m off where there is air, louder and higher as it nears the pad; a heavy settling (`crash`, low, and `clamp`) as it touches down and `unclamp` as it lifts.
- **Extractors on the ground** (`FieldView.RigHum`): `extractor`, a drill beating as it bites, at each one while its bit turns. Before, only extractors in space were heard, through the suit's soles from within 5 m.
- **How sound outside on the ground reaches you** (`GroundEar`): through the world's own air (its surface pressure) and the listener's, so on an airless moon a base is silent from a few metres off; through a hab's walls or a ship's hull muffled; and what shakes the ground (the drill, the reactor, the refinery, the conveyors, the extractors, the lander's touchdown) comes up through the boots of somebody standing within 8 m, low and dull, air or not.
- **The charts**: a click picking a star or a place on the galaxy chart and the system map, a lower one setting a course or a target, and the deny tone when a target is set away from the seat.
- Vehicles were already done (rover, bike and hauler motor and wheels, 20 to 21 December). The jump autopilot's lines are the ship's own messages, which already chime (`msg`). Not done: a sound for a city port's vehicle gate opening.

**Listen first:** (1) `jump` and `dropout` (lay a course on the galaxy chart and jump; there is no jump playtest yet), and the `spool` under the charge: the spool's top level (`ShipSound`, 0.25) and the jump at 0.8 are the guesses that matter most. (2) The `refinery` (0.18), the silo's `conveyor`, the `extractor` (0.18), the reactor and the drone: playtest `base2`, standing within 8 m of each (the moon has no air, so only the ground carries them, and the drone is not heard at all), and from inside the hab (its fan, lock and doors). The ice drill's `auger` (0.22) wherever one is set down. (3) The freight lander overhead: playtest `base2` is on an airless moon, so only its touchdown comes through the ground there; on a world with air the engines are heard from far off. (4) The `melter`, the `electrolyser` and the charger's hum, best on a world with air. Levels are in `client/src/BaseSound.cs` and `ShipSound.Flight`.

### Still to do
- Recorded squelch for the radio, and the band-pass voice (step 3).
- Breach hiss and airlock air from a recording (the steam hisses found were bursts, not continuous).
- Station machines at their places (step 5 has the hall tone and the crowd only).
- Room reverb per room (only the Guns bus has a reverb that follows the room).

## Direction: sound follows the simulation
Two shipped games set the rule this game already half follows.
- **Hardspace: Shipbreaker:** no airborne sound in vacuum. Hazards still need to be heard, so the team rebuilt them as "felt" sounds that deliberately do not sound like their airborne versions.
- **Hellion:** in a suit, sound reaches you through contact and vibration in solid things. Plain low-pass filtering did not convince; they tuned it by ear.
- **Netflix's Away** found total silence on spacewalks "remarkably flat" and leaned on sound inside the helmet: breathing, suit fans, the radio.

For this game:
- **Air carries sound, and the sim already knows the air.** Loudness and brightness come from the pressure of the room each sound is in, not only the player's room. A sound behind a shut door is muffled; an open door lets it through.
- **In vacuum,** you hear only what touches you (boots on a hull, a tool in your hands, a knock through the frame you are standing on) plus the inside of your suit: breathing, the fan, the radio, the tank regulator. This is the Suit bus, made richer.
- **The ship is an instrument.** Each powered device runs its own loop at its own place: life-support fans, the reactor, pumps, the gravity generator. Trip a breaker and that corner of the ship goes quiet. This turns sound into information, which suits the maintenance game.
- **Rooms have their own acoustics:** a small tiled airlock, a padded cabin, a big station bay, a crowded concourse. Godot can send sound to a reverb bus per area.
- **The radio is a voice through a band-pass filter** (about 300 Hz to 3 kHz, a little distortion), with a recorded squelch at each end. It needs no continuous hiss.

## Where recorded sound can come from
The repository is public and Apache-2.0, so every file in it must be licensed for anyone to copy.

| Source | Licence | Fit |
| --- | --- | --- |
| **Kenney** (Sci-Fi Sounds, Impact Sounds and others) | CC0 | Free to put in the repo. Small packs, game-ready, some sci-fi colour. A good first layer for UI clicks and impacts. |
| **Freesound** | Per sound: CC0, CC-BY, or CC-BY-NC | CC0: free. CC-BY: allowed with a credit line (title, author, link, licence) in `licences/`. CC-BY-NC: **not usable**, because a game that is ever sold counts as commercial. Best source for specific things: vents, servos, metal stress, crowd murmur. |
| **OpenGameArt** | Per file, often CC0 | Some CC0 ambience and ship packs. Check each file's licence. |
| **Sonniss GDC bundles** | Royalty-free, no attribution | Allowed inside finished games, but the licence forbids supplying the sounds as files to anyone, "modified or re-designed". A public repo would do exactly that. It could only work as a private pack added when the game is packaged, so open-source builds would lack the sounds. **Not recommended** unless Sonniss grants written permission (they offer custom licences). |
| **BBC Sound Effects** | RemArc: personal, educational or research use only | **Not usable** for a game that might be sold. |
| **Your own recordings** | Yours, released under the project's licence | Cheap and distinctive. Metal panels, doors, vents, fridge hums, a bicycle pump for the airlock, breath into a mask. A phone or a small handheld recorder is enough for foley, and pitching and layering turn them into ship sounds. |

**Recommendation:** start with CC0 (Kenney, then Freesound CC0), fill the gaps from Freesound CC-BY with credits, and record foley for whatever makes the ship's character: doors, vents, the hull, the airlock. Keep a `licences/SOUNDS.md` listing every file, its source, author and licence, and check it in review. Convert everything to OGG Vorbis and loop with crossfades so the loops do not tick.

## Tools and engine
- **Plain Godot is enough for now.** `AudioStreamPlayer3D` handles positional sound and Doppler. Godot's docs describe `AudioStreamRandomizer` (a different clip, pitch and volume each play, which stops repeated sounds sounding mechanical), and reverb buses per `Area3D`. It has no built-in occlusion, but the sim already knows which doors are shut, which is better than ray tests.
- **FMOD and Wwise** have Godot 4 integrations (`utopia-rise/fmod-gdextension` is MIT, but the FMOD and Wwise engines themselves are closed source). They are ruled out by the project's open-source rule.
- **Steam Audio** is now open source; `stechyo/godot-steam-audio` is an MIT GDExtension for occlusion and physical reverb. It is worth a look later, but it is a native extension to build for every platform, and the door-aware filtering above covers most of the need.
- **Editing:** Audacity and SoX (both free) for cleaning, trimming, looping and batch conversion.

## Proposed order
Steps 1 and 2 were done on 16 December; see "What there is now".
1. **Groundwork:** move from built-in synthesis to loading files, with a manifest that names each sound, its file and its variations; add positional players, and the per-room air and door filtering.
2. **The ship first:** per-device loops (fans, pumps, reactor, gravity), doors, breakers, the airlock cycle, footsteps on deck, magnetic boots, hull knocks.
3. **The suit:** breathing that follows effort and oxygen, the fan, the regulator, the band-pass radio, contact sounds in vacuum.
4. **Flight:** thrusters felt through the frame, supercruise in and out, docking clamps, the bay lift.
5. **Stations:** bay and concourse ambience with reverb, crowd murmur, machines.
6. **Last:** UI clicks and the pistol, re-recorded or replaced.

Each step replaces synthesised sounds one by one, so the game never goes silent in between.

## Sources
- [Audiokinetic: Sound in the Silence of Space, the systems of Hardspace: Shipbreaker](https://www.audiokinetic.com/en/sound-in-the-silence-of-space-the-systems-of-hardspace-shipbreaker)
- [GDC Vault: Breaking the Silence, the sound of Hardspace: Shipbreaker](https://gdcvault.com/play/1027227/Breaking-the-Silence-The-Sound)
- [Audiokinetic: Hellion, sounds from outer space](https://www.audiokinetic.com/en/blog/sounds-from-outer-space-hellion-game)
- [Space.com: the sound design of Netflix's Away](https://www.space.com/netflix-away-hilary-swank-sound-design.html)
- [Kenney: Sci-Fi Sounds (CC0)](https://www.kenney.nl/assets/sci-fi-sounds)
- [OpenGameArt: sci-fi ambience SFX](https://opengameart.org/content/sci-fi-ambience-sfx)
- [Freesound FAQ](https://www.freesound.org/help/faq)
- [Roblox DevForum: using Freesound sounds in a game and crediting them](https://devforum.roblox.com/t/can-i-use-freesoundorg-sounds-in-my-game-how-do-i-credit-them/3326853)
- [Sonniss GDC bundle licence](https://sonniss.com/gdc-bundle-license)
- [Freesound forum: republishing Sonniss sounds](https://freesound.org/forum/legal-help-and-attribution-questions/42190)
- [CDM: BBC gives away 16,000 sound effects, but disallows commercial use](https://cdm.link/bbc-gives-away-16k-wav-sound-effects-disallows-using/)
- [Godot docs: audio streams (AudioStreamRandomizer, reverb buses, Doppler)](https://docs.godotengine.org/en/stable/tutorials/audio/audio_streams.html)
- [utopia-rise/fmod-gdextension](https://github.com/utopia-rise/fmod-gdextension)
- [alessandrofama/wwise-godot-integration](https://www.github.com/alessandrofama/wwise-godot-integration)
- [stechyo/godot-steam-audio](https://www.github.com/stechyo/godot-steam-audio)
