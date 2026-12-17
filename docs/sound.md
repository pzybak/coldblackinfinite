# Sound: where it stands and where to take it

Research notes, 16 December 2026, after the evening playtest called the radio static "horrendous".

## What there is now
- Every sound is synthesised in `client/src/Sfx.cs` at 22 kHz: about forty one-shots and fourteen loops built from sine waves and filtered noise. No sound files are shipped.
- Nothing is positional. Every player is a plain `AudioStreamPlayer`; there is no `AudioStreamPlayer3D`, so a hiss from a hole or a door closing behind you comes from nowhere in particular.
- Three buses: World (one low-pass that follows the air pressure around the player), Guns (reverb and a limiter), Suit (a 1.4 kHz low-pass for what reaches you through the suit and hands).
- The radio static was silenced on 16 December.

The bus idea is right and worth keeping. The sounds themselves are the problem: synthesised noise and sines read as "placeholder" and grate on repeat.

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
