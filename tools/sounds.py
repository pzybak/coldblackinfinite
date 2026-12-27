#!/usr/bin/env python3
"""Builds client/sounds/*.ogg from downloaded CC0 packs. usage: python3 -I tools/sounds.py SRC [NAME...]
With names, only the sounds whose file names start with one of them are written, so the rest are not re-encoded.
SRC holds the unpacked downloads listed in licences/SOUNDS.md: SRC/kenney/<pack>/Audio/..., SRC/oga/<page>/...
Every sound is made mono at 44.1 kHz, its silence trimmed, its peak set to -1 dBFS; loops are crossfaded end into start so they do not tick.
Needs ffmpeg (with libvorbis) and numpy."""
import os, subprocess, sys
import numpy as np

SR = 44100
SRC = sys.argv[1]; ONLY = sys.argv[2:]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "client", "sounds")

def load(rel):
    if ONLY and not os.path.exists(os.path.join(SRC, rel)): return np.zeros(SR * 6) + 1e-6   # building a few: what the others need may not be unpacked
    raw = subprocess.run(["ffmpeg", "-v", "quiet", "-i", os.path.join(SRC, rel), "-ac", "1", "-ar", str(SR), "-f", "f32le", "-"], capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).astype(np.float64)

def trim(x, db=-45, pre=0.004, tail=0.05):
    """Cuts the silence off both ends. `db` is how loud the start must be; the end keeps everything above -45 dB."""
    a = np.abs(x); i = np.nonzero(a > a.max() * 10 ** (db / 20))[0]; j = np.nonzero(a > a.max() * 10 ** (-45 / 20))[0]
    if len(i) == 0: return x
    s = max(0, i[0] - int(pre * SR)); e = min(len(x), j[-1] + int(tail * SR)); y = x[s:e].copy()
    f = min(len(y) // 4, int(0.03 * SR)); y[-f:] *= np.linspace(1, 0, f) ** 2   # no click at the end
    return y

def norm(x, db=-1.0): return x / (np.abs(x).max() + 1e-9) * 10 ** (db / 20)
def rms_norm(x, db=-18.0): r = np.sqrt((x ** 2).mean()) + 1e-9; y = x / r * 10 ** (db / 20); return y / max(1, np.abs(y).max() / 0.95)
def lowpass(x, hz):
    a = 1 - np.exp(-2 * np.pi * hz / SR); y = np.empty_like(x); v = 0.0
    for i, s in enumerate(x): v += a * (s - v); y[i] = v
    return y

def loop(x, fade=0.6, seconds=None):
    """Seamless loop: the last `fade` seconds are mixed into the first, equal power."""
    if seconds: x = x[: int(seconds * SR) + int(fade * SR)]
    f = min(int(fade * SR), len(x) // 3); k = np.linspace(0, 1, f)
    y = x[: len(x) - f].copy(); y[:f] = x[:f] * np.sqrt(k) + x[len(x) - f:] * np.sqrt(1 - k); return y

def band(x, lo, hi): y = x - lowpass(x, lo); y = y - lowpass(y, lo); return lowpass(lowpass(y, hi), hi)
def even(x, win=0.08):
    """Takes the swell and fade out of a steady noise: divides by its own smoothed loudness."""
    n = int(win * SR); e = np.sqrt(np.convolve(x ** 2, np.ones(n) / n, mode="same")) + 1e-6; return x / e
def mix(*parts):
    """(signal, start in seconds, gain) layered into one."""
    n = max(int(t * SR) + len(s) for s, t, g in parts); y = np.zeros(n)
    for s, t, g in parts: i = int(t * SR); y[i:i + len(s)] += s * g
    return y

def save(name, x):
    if ONLY and not any(name.startswith(o) for o in ONLY): return
    os.makedirs(OUT, exist_ok=True); p = os.path.join(OUT, name + ".ogg")
    subprocess.run(["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "-", "-c:a", "libvorbis", "-q:a", "5", p], input=x.astype(np.float32).tobytes(), check=True)
    print(f"{name:16s} {len(x) / SR:5.2f}s")

K = "kenney"; O = "oga"
# ---- one-shots
for i, n in enumerate(["000", "002", "004"]):   # a sliding door: a pneumatic puff, and the leaf landing in its frame
    air = trim(load(f"{O}/100-cc0-sfx-2/sfx100v2_air_03.ogg")); hit = trim(load(f"{K}/impact-sounds/Audio/impactMetal_heavy_{n}.ogg"))
    save(f"door_{i}", norm(mix((lowpass(air, 3500 + i * 600), 0, 0.55), (hit, 0.2 + i * 0.03, 1.0))))
save("breaker_on", norm(trim(load(f"{O}/sfx-circuit-breaker/switch on.wav"), -30)))
save("breaker_off", norm(trim(load(f"{O}/sfx-circuit-breaker/switch off.wav"), -30)))
for i in range(5): save(f"clunk_{i}", norm(trim(load(f"{K}/impact-sounds/Audio/impactPlate_heavy_{i:03d}.ogg"))))
for i in range(5): save(f"knock_{i}", norm(trim(load(f"{K}/impact-sounds/Audio/impactMetal_heavy_{i:03d}.ogg"))))
for i, n in enumerate(["metal_interaction1", "metal_interaction2", "metal_swing1"]): save(f"creak_{i}", norm(trim(load(f"{O}/metal-interactions/{n}.wav"))))
for i, n in enumerate([1, 2, 4, 5, 6, 7, 8, 10, 13, 16]): save(f"step_{i}", norm(trim(load(f"{O}/metal-footsteps-on-concrete/metal_steps_{n:02d}.wav"))))
for i, n in enumerate(["100-cc0-sfx/switch_01.ogg", "100-cc0-sfx/switch_02.ogg", "100-cc0-sfx-2/sfx100v2_switch_01.ogg", "100-cc0-sfx-2/sfx100v2_switch_02.ogg"]): save(f"switch_{i}", norm(trim(load(f"{O}/{n}"))))
for i, n in enumerate([3, 4, 5, 7]): save(f"click_{i}", norm(trim(load(f"{O}/10-clicks-and-switches/click.{n}.ogg"))))
# ---- loops
save("alarm", rms_norm(np.concatenate([trim(load(f"{O}/short-alarm/alarm_0.ogg"), tail=0.2), np.zeros(int(0.25 * SR))]), -16))
save("fan", rms_norm(loop(load(f"{O}/sound-effect-large-fan-loop/sfx_zonec_largefanloop.wav"), 1.0, 14)))
save("vent", rms_norm(loop(load(f"{O}/airvent-loop/airvent-large-loop.wav"), 1.0)))
save("reactor", rms_norm(loop(load(f"{O}/steam-boiler-sound-loop/generator_loop.wav"), 1.0, 14)))
save("grav", rms_norm(loop(load(f"{O}/sci-fi-ambience-sfx/SFX SCI FI Hum_0.mp3"), 1.0, 12)))
save("recycler", rms_norm(loop(load(f"{O}/30-cc0-sfx-loops/pump_02.ogg"), 0.3)))
save("heater", rms_norm(loop(load(f"{O}/30-cc0-sfx-loops/machine_11.ogg"), 0.6)))
save("drive", rms_norm(loop(load(f"{O}/enginemechanic-working-sound/loop.flac"), 0.3)))
save("pump", rms_norm(loop(load(f"{O}/30-cc0-sfx-loops/pump_01.ogg"), 0.4)))
# ---- step 3: the radio's squelch, a ship hitting something, air let go
for i, n in enumerate([1, 4, 5]):   # a burst of band-limited static with the click of the key at the front, as a handset's squelch tail
    st = band(trim(load(f"{K}/interface-sounds/Audio/scratch_{n:03d}.ogg")), 300, 3000); ck = lowpass(lowpass(trim(load(f"{K}/interface-sounds/Audio/glitch_{[1, 2, 4][i]:03d}.ogg")), 3500), 3500)
    st = st[: int(0.16 * SR)] * np.linspace(1, 0, int(0.16 * SR)) ** 1.5 if len(st) > int(0.16 * SR) else st; save(f"squelch_{i}", norm(mix((ck, 0, 0.7), (st, 0.012, 1.0)), -3))
for i in range(3):   # a ship meeting something: the low thump through the frame, plate buckling, and what shakes loose after
    th = trim(load(f"{K}/sci-fi-sounds/Audio/lowFrequency_explosion_001.ogg")); pl = lowpass(trim(load(f"{K}/impact-sounds/Audio/impactPlate_heavy_{i * 2:03d}.ogg")), 2500); cr = lowpass(lowpass(trim(load(f"{K}/sci-fi-sounds/Audio/explosionCrunch_{[0, 2, 4][i]:03d}.ogg")), 1800), 1800)
    rt = trim(load(f"{O}/100-cc0-metal-and-wood-sfx/metal_falling_0{1 + i % 2}.ogg")); cr = cr[: int(0.9 * SR)] * np.linspace(1, 0, min(len(cr), int(0.9 * SR))) ** 2
    save(f"crash_{i}", norm(mix((th, 0, 1.0), (pl, 0.005, 0.8), (cr, 0.02, 0.45), (lowpass(lowpass(rt, 3000), 3000), 0.25 + 0.05 * i, 0.25))))
# air: the steady first half-second of five steam releases, end to end and crossfaded, so a breach or the lock hisses without pulsing
if not ONLY or any("hiss".startswith(o) for o in ONLY):
    parts = [trim(load(f"{O}/steam-release-sounds/steam hisses - Marker #{n}.wav"), -30)[int(0.03 * SR): int(0.68 * SR)] for n in (1, 3, 2, 4)]
    f = int(0.15 * SR); k = np.linspace(0, 1, f); h = parts[0]
    for p in parts[1:]: h = np.concatenate([h[:-f], h[-f:] * np.sqrt(1 - k) + p[:f] * np.sqrt(k), p[f:]])
    save("hiss", rms_norm(loop(lowpass(even(h), 7000), 0.15), -20))
# ---- step 4: flight. The drive and the thrusters as the frame carries them, the clamps on the pad, the bay lift, supercruise
th = load(f"{K}/sci-fi-sounds/Audio/thrusterFire_001.ogg")[int(1.2 * SR): int(4.8 * SR)]   # the steady middle of a long burn, without its swell and fade
save("thrust", rms_norm(loop(lowpass(even(th, 0.3) * 0.7 + th / (np.abs(th).max() + 1e-9) * 0.3, 900), 0.6)))
for i, n in enumerate([0, 2, 4]):   # a manoeuvring thruster's puff: the valve's pop and a short low roar, cut off as the valve shuts
    bu = load(f"{K}/sci-fi-sounds/Audio/thrusterFire_{n:03d}.ogg")[int(1.0 * SR): int(1.45 * SR)]; bu = bu * np.minimum(1, np.linspace(0, 1, len(bu)) * 25) * np.linspace(1, 0, len(bu)) ** 1.6
    ai = lowpass(lowpass(trim(load(f"{O}/100-cc0-sfx-2/sfx100v2_air_0{1 + i}.ogg")), 1600), 1600)[: int(0.35 * SR)]; ai = ai * np.linspace(1, 0, len(ai)) ** 2
    save(f"rcs_{i}", norm(mix((bu / (np.abs(bu).max() + 1e-9), 0, 1.0), (ai / (np.abs(ai).max() + 1e-9), 0.01, 0.35))))
save("engine", rms_norm(loop(load(f"{K}/sci-fi-sounds/Audio/spaceEngineLarge_003.ogg")[int(0.3 * SR):], 0.8)))
save("warp", rms_norm(loop(mix((load(f"{K}/sci-fi-sounds/Audio/spaceEngine_001.ogg"), 0, 1.0), (lowpass(load(f"{K}/sci-fi-sounds/Audio/spaceEngineLow_004.ogg"), 600), 0, 0.5))[: int(4.9 * SR)], 0.9)))
for i, (sl, n) in enumerate([("100-cc0-metal-and-wood-sfx/metal_slam_01.ogg", 3), ("100-cc0-sfx/slam_02.ogg", 1)]):   # the clamps: a short hydraulic push, then the jaws closing on the skids
    hy = lowpass(lowpass(trim(load(f"{O}/100-cc0-sfx-2/sfx100v2_air_0{n}.ogg")), 1200), 1200)[: int(0.4 * SR)]; hy = hy * np.linspace(1, 0.2, len(hy))
    jaw = trim(load(f"{O}/{sl}")); lo = lowpass(lowpass(trim(load(f"{K}/sci-fi-sounds/Audio/lowFrequency_explosion_001.ogg")), 300), 300)
    save(f"clamp_{i}", norm(mix((hy / (np.abs(hy).max() + 1e-9), 0, 0.3), (jaw / (np.abs(jaw).max() + 1e-9), 0.32, 1.0), (lo / (np.abs(lo).max() + 1e-9), 0.32, 0.5))))
re = lowpass(trim(load(f"{O}/100-cc0-sfx-2/sfx100v2_air_01.ogg")), 2200)[: int(1.0 * SR)]; re = re * np.linspace(1, 0, len(re)) ** 1.5   # letting go: the jaws spring back and the hydraulics bleed off
save("unclamp", norm(mix((trim(load(f"{O}/100-cc0-sfx/spring_05.ogg")), 0, 1.0), (re / (np.abs(re).max() + 1e-9), 0.05, 0.4), (trim(load(f"{O}/100-cc0-metal-and-wood-sfx/metal_slam_01.ogg")), 0.0, 0.45))))
save("lift", rms_norm(loop(lowpass(load(f"{O}/100-cc0-sfx-2/sfx100v2_loop_machine_01.ogg"), 1500), 0.8)))
# ---- step 6: the pistol, a 9 mm Walther PPQ from The Free Firearm Sound Library: three shots near, two from further off. The outdoor tail is cut short; the Guns bus adds the room
F = "ffsl/Prepared SFX Library/Walther PPQ"
if not ONLY or any(n.startswith(o) for o in ONLY for n in ("pistol",)):
    near = load(f"{F}/X_39P.wav"); mid = load(f"{F}/X_31P.wav")
    for i, t in enumerate([1.41, 6.455, 10.68]):
        x = near[int((t - 0.004) * SR): int((t + 0.55) * SR)]; x = x * np.concatenate([np.ones(int(0.25 * SR)), np.linspace(1, 0, len(x) - int(0.25 * SR)) ** 2]); save(f"pistol_{i}", norm(x, -0.5))
    for i, t in enumerate([1.085, 5.25]):
        x = lowpass(lowpass(mid[int((t - 0.004) * SR): int((t + 1.1) * SR)], 1500), 1500); x = x * np.linspace(1, 0, len(x)) ** 1.2; save(f"pistol_far_{i}", norm(x, -1))
# ---- step 5: stations. A big hall's air and machinery under everything, and people talking: a recorded concourse, low-passed until no word can be made out
save("station", rms_norm(loop(lowpass(load(f"{O}/30-cc0-sfx-loops/ambient_01.ogg"), 2500), 1.0)))
if not ONLY or any("crowd".startswith(o) for o in ONLY):
    cw = load("commons/Union_Station_Bay_Concourse_Ambience.ogg")[int(2 * SR): int(32 * SR)]   # CC BY 4.0, PascalHD: credited in licences/SOUNDS.md
    save("crowd", rms_norm(loop(even(lowpass(lowpass(cw, 1100), 1100), 1.5), 2.0)))
# ---- the rover: its motors' whine and its wheels on the ground, both as the frame and the seat carry them to the driver
save("rover_motor", rms_norm(loop(band(load(f"{K}/sci-fi-sounds/Audio/spaceEngineSmall_002.ogg")[int(0.3 * SR):], 120, 2400), 0.5)))
save("rover_roll", rms_norm(loop(lowpass(lowpass(load(f"{O}/30-cc0-sfx-loops/rolling.ogg"), 700), 700), 0.3)))
# ---- 22 December: the jump drive and base machines. All from the rubberduck packs already listed (30 CC0 SFX loops, 100 CC0 SFX, 100 CC0 SFX #2, 100 CC0 metal and wood SFX)
L = f"{O}/30-cc0-sfx-loops"; V2 = f"{O}/100-cc0-sfx-2"; S1 = f"{O}/100-cc0-sfx"; MW = f"{O}/100-cc0-metal-and-wood-sfx"
def pk(x): return x / (np.abs(x).max() + 1e-9)
def fade(x, a=0.01, b=0.3): n = len(x); e = np.ones(n); i = min(n, int(a * SR)); j = min(n, int(b * SR)); e[:i] = np.linspace(0, 1, i); e[n - j:] *= np.linspace(1, 0, j) ** 2; return x * e
def deepen(x, slow, hz, f0, f1, sub, a, length):
    """Darker and heavier: played slower, so lower; everything over hz taken off; and a low tone under it that sinks from f0 to f1. a is how long the start swells."""
    x = np.interp(np.arange(0, len(x) - 1, slow), np.arange(len(x)), x); x = lowpass(lowpass(lowpass(x, hz), hz), hz)[: int(length * SR)]; x = pk(np.concatenate([x, np.zeros(max(0, int(length * SR) - len(x)))])); t = np.arange(len(x)) / SR
    ph = 2 * np.pi * np.cumsum(f1 + (f0 - f1) * np.exp(-t / 0.9)) / SR; s = np.tanh(1.8 * np.sin(ph)) * np.exp(-t / (length * 0.3)); return fade(np.tanh(1.3 * (x * 0.8 + s * sub)), a, length * 0.45)
if not ONLY or any(n.startswith(o) for o in ONLY for n in ("jump", "dropout")):
    # the jump: the frame takes the drive's pull all at once (a low slam), plates flex and the hull rings, and a long low roll runs on through the structure
    th = lowpass(lowpass(load(f"{V2}/sfx100v2_thunder_01.ogg"), 220), 220); sl = lowpass(lowpass(trim(load(f"{S1}/slam_02.ogg")), 900), 900)
    sh = lowpass(trim(load(f"{MW}/metal_sheet_06.ogg")), 1800); gg = lowpass(lowpass(trim(load(f"{S1}/gong_02.ogg")), 700), 700)
    save("jump", norm(deepen(fade(mix((pk(th), 0, 1.0), (pk(sl), 0, 0.9), (pk(sh), 0.12, 0.3), (pk(gg), 0.08, 0.22)), 0.002, 1.2), 0.62, 380, 74, 34, 0.55, 0.05, 7.5)))   # 27 December: darker and deeper, on a playtest note
    # dropping out: a shorter jolt, the hull settling with a plate's flex and a knock
    sl = lowpass(lowpass(trim(load(f"{S1}/slam_03.ogg")), 1200), 1200); sh = lowpass(trim(load(f"{MW}/metal_sheet_03.ogg")), 2000); kn = lowpass(trim(load(f"{MW}/metal_hit_03.ogg")), 2500)
    tl = th[int(2.2 * SR): int(4.0 * SR)]
    save("dropout", norm(deepen(fade(mix((pk(sl), 0, 1.0), (pk(tl), 0.0, 0.55), (pk(sh), 0.09, 0.35), (pk(kn), 0.55, 0.25)), 0.002, 0.6), 0.72, 420, 58, 34, 0.45, 0.01, 3.0)))
# base machines, each a loop at its module, levelled to -18 dB like the ship's
save("auger", rms_norm(loop(lowpass(lowpass(load(f"{V2}/sfx100v2_loop_machine_04.ogg"), 2600), 2600), 0.5)))   # the ice drill's auger grinding into the ground
save("extractor", rms_norm(loop(lowpass(load(f"{L}/machine_08.ogg"), 2200), 0.5)))   # an extractor's drill on the ground, beating as it bites
if not ONLY or any("melter".startswith(o) for o in ONLY):   # the melter: its heater's hum and the water boiling in it
    bo = load(f"{L}/water_boiling.ogg")[: int(4.4 * SR)]; he = load(f"{L}/machine_11.ogg")[: int(4.4 * SR)]
    save("melter", rms_norm(loop(mix((rms_norm(lowpass(bo, 3500)), 0, 0.8), (rms_norm(lowpass(he, 1500)), 0, 0.6)), 0.6)))
if not ONLY or any("electrolyser".startswith(o) for o in ONLY):   # the electrolyser: gas bubbling up through its cells and the hum of its rectifier
    wa = band(load(f"{V2}/sfx100v2_loop_water_01.ogg"), 150, 3000); t = np.arange(len(wa)) / SR; hum = np.sin(2 * np.pi * 100 * t) * 0.5 + np.sin(2 * np.pi * 200 * t) * 0.3 + np.sin(2 * np.pi * 300 * t) * 0.12
    save("electrolyser", rms_norm(loop(mix((rms_norm(wa), 0, 0.8), (rms_norm(hum), 0, 0.35)), 0.6)))
save("refinery", rms_norm(loop(lowpass(lowpass(load(f"{V2}/sfx100v2_loop_machine_02.ogg"), 3000), 3000), 1.0)))   # the refinery: crushers and rollers
save("conveyor", rms_norm(loop(lowpass(load(f"{L}/machine_06.ogg"), 2500), 0.4)))   # an ore silo's conveyors running
