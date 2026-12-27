# Sounds

Every recorded sound in `client/sounds/` and where it came from. All but one are released into the public domain under
[CC0 1.0](https://creativecommons.org/publicdomain/zero/1.0/); no credit is required, but the authors are named here anyway.
`crowd.ogg` is CC BY 4.0: its credit line below must stay with it.
Sounds not listed here are synthesised in code (`client/src/Sfx.cs`).

The files were converted with `tools/sounds.py`: mono, 44.1 kHz, silence trimmed, peaks or loudness levelled, loops crossfaded end into start, OGG Vorbis.
Some are layered from two sources; both are listed.

Rule for new sounds: CC0, or CC-BY with a line here giving title, author, link and licence. Never NC, never Sonniss GDC bundles, never BBC Sound Effects, nothing without a clear licence.

| Our file | Made from | Source | Author | Licence |
| --- | --- | --- | --- | --- |
| `door_0..2.ogg` | `sfx100v2_air_03.ogg` (low-passed), layered with `impactMetal_heavy_000/002/004.ogg` | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2); [Impact Sounds](https://kenney.nl/assets/impact-sounds) | rubberduck; Kenney | CC0 |
| `breaker_on.ogg`, `breaker_off.ogg` | `switch on.wav`, `switch off.wav` | [SFX: Circuit Breaker](https://opengameart.org/content/sfx-circuit-breaker) | CleytonKauffman | CC0 |
| `clunk_0..4.ogg` | `impactPlate_heavy_000..004.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) | Kenney | CC0 |
| `knock_0..4.ogg` | `impactMetal_heavy_000..004.ogg` | [Impact Sounds](https://kenney.nl/assets/impact-sounds) | Kenney | CC0 |
| `creak_0..2.ogg` | `metal_interaction1.wav`, `metal_interaction2.wav`, `metal_swing1.wav` | [Metal Interactions](https://opengameart.org/content/metal-interactions) | qubodup | CC0 |
| `step_0..9.ogg` | `metal_steps_01, 02, 04, 05, 06, 07, 08, 10, 13, 16.wav` | [Metal footsteps on concrete](https://opengameart.org/content/metal-footsteps-on-concrete) | Thimras | CC0 |
| `switch_0..1.ogg` | `switch_01.ogg`, `switch_02.ogg` | [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx) | rubberduck | CC0 |
| `switch_2..3.ogg` | `sfx100v2_switch_01.ogg`, `sfx100v2_switch_02.ogg` | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | rubberduck | CC0 |
| `click_0..3.ogg` | `click.3, click.4, click.5, click.7.ogg` | [10 Clicks and Switches](https://opengameart.org/content/10-clicks-and-switches) | StarNinjas | CC0 |
| `alarm.ogg` | `alarm_0.ogg` | [Short alarm](https://opengameart.org/content/short-alarm) | yd | CC0 |
| `fan.ogg` | `sfx_zonec_largefanloop.wav` (first 14 s) | [Sound Effect Large Fan Loop](https://opengameart.org/content/sound-effect-large-fan-loop) | Kresiek The Furry | CC0 |
| `vent.ogg` | `airvent-large-loop.wav` | [Airvent loop](https://opengameart.org/content/airvent-loop) | Longor | CC0 |
| `reactor.ogg` | `generator_loop.wav` (first 14 s) | [Steam boiler sound loop](https://opengameart.org/content/steam-boiler-sound-loop) | bart | CC0 |
| `grav.ogg` | `SFX SCI FI Hum.mp3` (first 12 s) | [Sci-fi ambience SFX](https://opengameart.org/content/sci-fi-ambience-sfx) | Fun Gi Development | CC0 |
| `recycler.ogg` | `pump_02.ogg` | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `heater.ogg` | `machine_11.ogg` | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `pump.ogg` | `pump_01.ogg` | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `drive.ogg` | `loop.flac` | [Engine/Mechanic working sound](https://opengameart.org/content/enginemechanic-working-sound) | jwiese | dual CC-BY 3.0 / CC0; used under CC0 |
| `squelch_0..2.ogg` | `scratch_001/004/005.ogg` (band-passed 300 Hz to 3 kHz) with `glitch_001/002/004.ogg` (low-passed) for the key | [Interface Sounds](https://kenney.nl/assets/interface-sounds) | Kenney | CC0 |
| `crash_0..2.ogg` | `lowFrequency_explosion_001.ogg`, `explosionCrunch_000/002/004.ogg` (low-passed), `impactPlate_heavy_000/002/004.ogg`, `metal_falling_01/02.ogg` | [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds); [Impact Sounds](https://kenney.nl/assets/impact-sounds); [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | Kenney; rubberduck | CC0 |
| `hiss.ogg` | the first half-second of `steam hisses - Marker #1..4.wav`, levelled and joined | [Steam release sounds](https://opengameart.org/content/steam-release-sounds) | bart | CC0 |

| `thrust.ogg` | `thrusterFire_001.ogg` (1.2 to 4.8 s, levelled, low-passed) | [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 |
| `rcs_0..2.ogg` | `thrusterFire_000/002/004.ogg` (0.45 s from the burn), with `sfx100v2_air_01/02/03.ogg` (low-passed) | [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds); [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | Kenney; rubberduck | CC0 |
| `engine.ogg` | `spaceEngineLarge_003.ogg` | [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 |
| `warp.ogg` | `spaceEngine_001.ogg` with `spaceEngineLow_004.ogg` (low-passed) | [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 |
| `clamp_0..1.ogg` | `sfx100v2_air_03/01.ogg` (low-passed), `metal_slam_01.ogg` / `slam_02.ogg`, `lowFrequency_explosion_001.ogg` (low-passed) | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2); [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx); [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx); [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | rubberduck; Kenney | CC0 |
| `unclamp.ogg` | `spring_05.ogg`, `sfx100v2_air_01.ogg` (low-passed), `metal_slam_01.ogg` | [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx); [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2); [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | rubberduck | CC0 |
| `lift.ogg` | `sfx100v2_loop_machine_01.ogg` (low-passed) | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | rubberduck | CC0 |
| `pistol_0..2.ogg` | `X_39P.wav` (Walther PPQ, 9 mm, near), three shots, tails cut to 0.55 s | [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library) | The Free Firearm Sound Library team | CC0 |
| `pistol_far_0..1.ogg` | `X_31P.wav` (Walther PPQ, 9 mm, mid distance), two shots, low-passed | [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library) | The Free Firearm Sound Library team | CC0 |
| `station.ogg` | `ambient_01.ogg` (low-passed) | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `crowd.ogg` | `Union Station Bay Concourse Ambience (Freesound).ogg`, 2 to 32 s, low-passed to about 1 kHz so no word can be made out, levelled, looped | [Wikimedia Commons](https://commons.wikimedia.org/wiki/File:Union_Station_Bay_Concourse_Ambience_(Freesound).ogg), from [Freesound 788889](https://freesound.org/people/PascalHD/sounds/788889/) | PascalHD | **CC BY 4.0** ([licence](https://creativecommons.org/licenses/by/4.0/)); changed as described |
| `rover_motor.ogg` | `spaceEngineSmall_002.ogg`, band-passed, looped | [Sci-Fi Sounds](https://kenney.nl/assets/sci-fi-sounds) | Kenney | CC0 |
| `rover_roll.ogg` | `rolling.ogg` (low-passed), looped | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `jump.ogg` | `sfx100v2_thunder_01.ogg` (low-passed to about 220 Hz), `slam_02.ogg`, `metal_sheet_06.ogg`, `gong_02.ogg` (low-passed), slowed, with a low tone made in `tools/sounds.py` | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2); [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx); [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | rubberduck | CC0 |
| `dropout.ogg` | `slam_03.ogg`, 1.8 s of `sfx100v2_thunder_01.ogg` (low-passed), `metal_sheet_03.ogg`, `metal_hit_03.ogg`, slowed, with a low tone made in `tools/sounds.py` | [100 CC0 SFX](https://opengameart.org/content/100-cc0-sfx); [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2); [100 CC0 metal and wood SFX](https://opengameart.org/content/100-cc0-metal-and-wood-sfx) | rubberduck | CC0 |
| `auger.ogg` | `sfx100v2_loop_machine_04.ogg` (low-passed) | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | rubberduck | CC0 |
| `refinery.ogg` | `sfx100v2_loop_machine_02.ogg` (low-passed) | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | rubberduck | CC0 |
| `electrolyser.ogg` | `sfx100v2_loop_water_01.ogg` (band-passed), with a 100 Hz hum made in `tools/sounds.py` | [100 CC0 SFX #2](https://opengameart.org/content/100-cc0-sfx-2) | rubberduck | CC0 |
| `extractor.ogg` | `machine_08.ogg` (low-passed) | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `melter.ogg` | `water_boiling.ogg` with `machine_11.ogg` (both low-passed) | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
| `conveyor.ogg` | `machine_06.ogg` (low-passed) | [30 CC0 SFX loops](https://opengameart.org/content/30-cc0-sfx-loops) | rubberduck | CC0 |
Licences checked on each page on 16 December 2026, again for the step 4 sounds on 20 December 2026, and for the four rubberduck packs (all marked CC0 on their pages) on 22 December 2026, when the jump drive and base machine sounds were made. The Kenney packs carry a `License.txt` stating CC0.
