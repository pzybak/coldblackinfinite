#!/usr/bin/env python3
"""Builds client/sounds/*.ogg from downloaded CC0 packs. usage: python3 -I tools/sounds.py SRC
SRC holds the unpacked downloads listed in licences/SOUNDS.md: SRC/kenney/<pack>/Audio/..., SRC/oga/<page>/...
Every sound is made mono at 44.1 kHz, its silence trimmed, its peak set to -1 dBFS; loops are crossfaded end into start so they do not tick.
Needs ffmpeg (with libvorbis) and numpy."""
import os, subprocess, sys
import numpy as np

SR = 44100
SRC = sys.argv[1]
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "client", "sounds")

def load(rel):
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

def mix(*parts):
    """(signal, start in seconds, gain) layered into one."""
    n = max(int(t * SR) + len(s) for s, t, g in parts); y = np.zeros(n)
    for s, t, g in parts: i = int(t * SR); y[i:i + len(s)] += s * g
    return y

def save(name, x):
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
