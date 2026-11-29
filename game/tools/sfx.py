"""Procedural sound effects for the tower game (own work, no licence strings attached).

Usage: python tools/sfx.py assets/sfx

Since 2026-11-28 the sounds aim for "full and round" instead of chiptune beeps (wish of the father): plucked strings
and soft bells instead of square waves, a low body under every hit, a touch of saturation and a short room reverb.
"""
import sys
import wave

import numpy as np
from scipy.signal import butter, fftconvolve, sosfilt

SR = 32000
rng = np.random.default_rng(7)
out = sys.argv[1]


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, attack=0.005, decay=0.2):
    x = np.arange(n) / SR
    return np.clip(x / attack, 0, 1) * np.exp(-x / decay)


def lp(x, hz, order=2):
    return sosfilt(butter(order, hz, "low", fs=SR, output="sos"), x)


def hp(x, hz, order=2):
    return sosfilt(butter(order, hz, "high", fs=SR, output="sos"), x)


def bp(x, lo, hi, order=2):
    return sosfilt(butter(order, [lo, hi], "band", fs=SR, output="sos"), x)


def noise(sec):
    return rng.standard_normal(int(SR * sec))


def pad(x, n):
    return np.pad(x, (0, max(0, n - len(x))))[:n]


def mix(*parts):
    n = max(len(p) for p in parts)
    return sum(pad(p, n) for p in parts)


def seq(parts, gap=0.0):
    """Notes one after the other, each ringing on under the next (overlap by gap seconds)."""
    step = int(SR * gap)
    total = sum(len(p) for p in parts) + 1
    y = np.zeros(total)
    at = 0
    for p in parts:
        y[at:at + len(p)] += p
        at += max(1, len(p) - step)
    return y[:at + step]


_ir = lp(noise(0.9), 6000) * np.exp(-t(0.9) / 0.22)
_ir /= np.sqrt(np.sum(_ir ** 2))


def room(x, wet=0.18):
    """A short, warm room: the dry sound plus a decaying cloud of echoes."""
    tail = fftconvolve(np.pad(x, (0, len(_ir))), _ir)[:len(x) + len(_ir)]
    return np.pad(x, (0, len(_ir))) + wet * tail


def warm(x, drive=1.6):
    return np.tanh(drive * x) / np.tanh(drive)


def save(name, x, gain=0.9):
    # A gentle master low-pass: no hiss on a phone speaker, the body of the sound stays.
    x = lp(x - np.mean(x), 8000, 1)
    # A few milliseconds of fade at the end, so no sound stops with a click.
    fade = min(len(x), int(SR * 0.02))
    x[-fade:] *= np.linspace(1, 0, fade)
    x = x / (np.max(np.abs(x)) + 1e-9) * gain
    data = (x * 32767).astype(np.int16)
    with wave.open(f"{out}/{name}.wav", "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())


def sine(freq, sec):
    return np.sin(2 * np.pi * np.cumsum(np.broadcast_to(freq, t(sec).shape)) / SR)


def pluck(freq, sec, bright=0.5, decay=0.996):
    """Karplus-Strong: a plucked string, warm instead of beeping."""
    n = int(SR * sec)
    period = max(2, int(SR / freq))
    buf = lp(rng.uniform(-1, 1, period), 1500 + 8000 * bright, 1)
    y = np.empty(n)
    for i in range(n):
        v = buf[i % period]
        y[i] = v
        buf[i % period] = decay * 0.5 * (v + buf[(i + 1) % period])
    # The excitation noise would hiss on top of the string; the string itself lives below a few kHz.
    return lp(y, 1200 + 3000 * bright)


def bell(freq, sec, decay=0.5):
    """A soft mallet bell: a few inharmonic partials that die away at their own speed."""
    x = t(sec)
    partials = [(1.0, 1.0, 1.0), (2.0, 0.45, 0.6), (3.01, 0.25, 0.4), (4.2, 0.12, 0.25)]
    return sum(a * np.sin(2 * np.pi * freq * r * x) * np.exp(-x / (decay * d)) for r, a, d in partials) \
        * np.clip(x / 0.004, 0, 1)


def brass(freq, sec, bright=2500):
    """A round horn: detuned saws through a low-pass, with a soft swell and a little vibrato."""
    x = t(sec)
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.5 * x) * np.clip(x / 0.15, 0, 1)
    saw = sum(((np.cumsum(np.broadcast_to(freq * d * vib, x.shape)) / SR) % 1.0) * 2 - 1 for d in (0.996, 1.0, 1.004))
    shape = np.clip(x / 0.04, 0, 1) * np.clip((sec - x) / 0.08, 0, 1)
    return lp(saw / 3, bright) * shape


def thump(start, end, sec, fall=0.04):
    x = t(sec)
    return sine(end + (start - end) * np.exp(-x / fall), sec) * env(len(x), 0.001, sec / 3)


# Cannon: a deep boom with a pitch drop, a crack on top and rumble underneath.
boom = thump(160, 42, 1.1, 0.06) * 1.3
crack = hp(noise(0.08), 1500) * env(int(SR * 0.08), 0.0005, 0.015)
rumble = lp(noise(1.1), 220) * env(int(SR * 1.1), 0.003, 0.35) * 4
save("cannon", room(warm(mix(boom, crack * 0.8, rumble)), 0.22))

# Arrow from a tower: a short string twang and the air it cuts.
twang = pluck(196, 0.35, 0.7, 0.99) * env(int(SR * 0.35), 0.001, 0.12)
air = bp(noise(0.3), 1200, 5000) * np.sin(np.pi * np.clip(t(0.3) / 0.3, 0, 1)) ** 2 * 0.35
save("arrow", room(mix(twang, air), 0.12), 0.6)

# The hero's crossbow: a heavy wooden thunk, the string snapping forward and the bolt hissing away.
body = thump(320, 120, 0.35, 0.025) * 1.2
string = pluck(110, 0.4, 0.9, 0.993) * env(int(SR * 0.4), 0.001, 0.09)
click = hp(noise(0.03), 2500) * env(int(SR * 0.03), 0.0003, 0.006)
hiss = bp(noise(0.35), 2000, 7000) * np.exp(-t(0.35) / 0.12) * np.clip(t(0.35) / 0.03, 0, 1) * 0.4
save("crossbow", room(warm(mix(body, string * 0.9, click * 0.7, hiss)), 0.15), 0.85)

# The hero's bolt strikes: a solid thwack with body, not a click.
smack = thump(420, 150, 0.25, 0.015)
splinter = bp(noise(0.12), 800, 4000) * env(int(SR * 0.12), 0.0005, 0.03)
save("hit", room(warm(mix(smack * 1.1, splinter * 0.7), 2.0), 0.12), 0.8)

# Fire arrow (strong tower): the twang, a whoosh of flame and crackle.
roar = lp(noise(0.6), 900) * env(int(SR * 0.6), 0.02, 0.22) * 2.5
crackle = (rng.random(int(SR * 0.6)) > 0.992) * rng.standard_normal(int(SR * 0.6)) * env(int(SR * 0.6), 0.01, 0.25) * 2
save("fire_arrow", room(warm(mix(twang, air, roar, crackle)), 0.15), 0.75)

# Hero punch (kept for older builds): a dull thud.
save("punch", room(mix(thump(200, 80, 0.25, 0.02), splinter * 0.4), 0.1), 0.7)

# A skeleton falls apart: dry bones clattering on the ground, each knock a hollow wooden click.
clatter = np.zeros(int(SR * 0.7))
for when, f in [(0.0, 900), (0.05, 1300), (0.11, 700), (0.17, 1100), (0.26, 800), (0.37, 1200), (0.5, 950)]:
    knock = bp(noise(0.05), f * 0.8, f * 1.25) * env(int(SR * 0.05), 0.0004, 0.012) * (1 - when)
    at = int(SR * when)
    clatter[at:at + len(knock)] += knock
save("bones", room(mix(clatter * 2, thump(140, 70, 0.3, 0.03) * 0.5), 0.15), 0.65)

# Pick up a word: two plucked notes going up.
save("pickup", room(seq([pluck(659.25, 0.18, 0.6), pluck(987.77, 0.35, 0.6)], 0.08), 0.15), 0.6)

# Lay a word down: two soft plucks going down.
save("drop", room(seq([pluck(587.33, 0.18, 0.3), pluck(392.0, 0.35, 0.3)], 0.08), 0.15), 0.5)

# Correct: a bright bell arpeggio over a warm low note.
arp = seq([bell(f, 0.5, 0.35) for f in [523.25, 659.25, 783.99]] + [bell(1046.5, 1.0, 0.6)], 0.4)
save("correct", room(mix(arp, pluck(130.81, 1.2, 0.4) * 0.6), 0.2), 0.7)

# Wrong: a low, soft "dum-dum" down, not a buzzer.
save("wrong", room(seq([brass(196.0, 0.22, 900), brass(146.83, 0.45, 700)], 0.03), 0.18), 0.55)

# Castle hit: a heavy boom on wood with rumble.
save("castle_hit", room(warm(mix(thump(120, 38, 0.9, 0.08) * 1.4, lp(noise(0.9), 300) * env(int(SR * 0.9), 0.002, 0.3) * 4)), 0.25), 0.8)

# Victory fanfare: horns in thirds with a timpani roll under the last chord.
fan = [(523.25, 0.16), (523.25, 0.16), (523.25, 0.16), (659.25, 0.34), (587.33, 0.16), (659.25, 0.16), (783.99, 0.9)]
horns = seq([mix(brass(f, d + 0.05), brass(f * 1.26, d + 0.05) * 0.5) for f, d in fan], 0.05)
roll = lp(noise(1.0), 180) * np.clip(t(1.0) / 0.8, 0, 1) * 3
save("victory", room(warm(mix(horns, np.pad(roll, (max(0, len(horns) - len(roll)), 0)) * 0.4)), 0.25), 0.75)

# Defeat: a slow falling horn line.
save("defeat", room(seq([brass(f, 0.4, 1200) for f in [392, 349.23, 311.13, 261.63]], 0.05), 0.3), 0.6)

# A wave starts: a low war horn, two swelling notes, and a drum under it.
horn = seq([mix(brass(146.83, 0.55, 1400), brass(73.42, 0.55, 600) * 0.6),
            mix(brass(196.0, 0.85, 1600), brass(98.0, 0.85, 700) * 0.6)], 0.05)
drum = mix(thump(110, 50, 0.6, 0.05), np.pad(thump(110, 50, 0.6, 0.05), (int(SR * 0.55), 0)))
save("wave_start", room(warm(mix(horn, drum * 0.8)), 0.25), 0.7)

# A wave is cleared: a quick climbing bell run that rings out on a full chord.
run = seq([bell(f, 0.3, 0.2) for f in [659.25, 783.99, 1046.5, 1318.5]], 0.18)
chord = mix(bell(1046.5, 1.2, 0.7), bell(1318.5, 1.2, 0.7) * 0.7, bell(1568.0, 1.2, 0.7) * 0.6,
            pluck(261.63, 1.2, 0.4) * 0.7)
save("wave_clear", room(seq([run, chord], 0.05), 0.22), 0.75)

# A tower gains a level: a rising sweep with sparkling bells on top.
x = t(0.6)
sweep = lp(sine(220 * 2 ** (x / 0.6 * 2), 0.6) + 0.3 * sine(440 * 2 ** (x / 0.6 * 2), 0.6), 3000) * env(len(x), 0.01, 0.4) * 0.6
sparkle = seq([bell(f, 0.4, 0.2) for f in [1567.98, 2093.0, 2637.0]], 0.3)
save("level_up", room(mix(sweep, np.pad(sparkle, (int(SR * 0.25), 0)) * 0.7), 0.2), 0.7)

# UI tap: a tiny wooden tick.
save("tap", bp(noise(0.03), 1500, 3500) * env(int(SR * 0.03), 0.0003, 0.006), 0.4)

# Hero's sword swing (kept for older builds): a swish.
swish = bp(noise(0.32), 400, 3000) * np.sin(np.pi * np.clip(t(0.32) / 0.32, 0, 1)) ** 2
save("sword", room(swish, 0.1), 0.6)
print("ok")
