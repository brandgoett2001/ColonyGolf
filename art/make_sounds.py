"""Generates Colony Golf's sound effects from scratch (pure synthesis with numpy).

No samples or recordings are used, so the sounds are original and released as
CC0 (see ColonyGolf/LICENSE-Sounds.txt).
Run: python3 art/make_sounds.py  (from the repository root)
"""
import os
import wave
import numpy as np

SR = 44100
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "ColonyGolf", "Sounds", "ColonyGolf")
rng = np.random.default_rng(42)


def t(sec):
    return np.arange(int(SR * sec)) / SR


def env(n, attack, decay):
    x = np.arange(n) / SR
    a = np.clip(x / max(attack, 1e-4), 0, 1)
    return a * np.exp(-x / decay)


def lowpass(x, cutoff):
    # One-pole low-pass, good enough for shaping noise.
    a = np.exp(-2 * np.pi * cutoff / SR)
    y = np.zeros_like(x)
    acc = 0.0
    for i, v in enumerate(x):
        acc = (1 - a) * v + a * acc
        y[i] = acc
    return y


def highpass(x, cutoff):
    return x - lowpass(x, cutoff)


def click(sec, freqs, decay, noise_amt=0.6, noise_decay=0.004):
    n = int(SR * sec)
    x = t(sec)
    out = np.zeros(n)
    for f, a in freqs:
        out += a * np.sin(2 * np.pi * f * x) * np.exp(-x / decay)
    out += noise_amt * highpass(rng.standard_normal(n), 1500) * np.exp(-x / noise_decay)
    return out


def place(buf, sound, at):
    i = int(at * SR)
    end = min(len(buf), i + len(sound))
    buf[i:end] += sound[:end - i]


def save(name, x, peak=0.85):
    x = x / (np.max(np.abs(x)) + 1e-9) * peak
    # Short fade in/out so there are no clicks at the edges.
    f = int(0.002 * SR)
    x[:f] *= np.linspace(0, 1, f)
    x[-f * 5:] *= np.linspace(1, 0, f * 5)
    data = (x * 32767).astype("<i2")
    os.makedirs(OUT, exist_ok=True)
    path = os.path.join(OUT, name + ".wav")
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(data.tobytes())
    print("wrote", os.path.relpath(path, os.path.join(OUT, "..", "..")), f"{len(x) / SR:.2f}s")


def drive():
    # Crisp club-on-ball "thwack": bright click, body thump, a little whoosh before.
    buf = np.zeros(int(SR * 0.45))
    whoosh = lowpass(rng.standard_normal(int(SR * 0.12)), 2500) * np.sin(np.linspace(0, np.pi, int(SR * 0.12))) ** 2 * 0.25
    place(buf, whoosh, 0.0)
    hit = click(0.35, [(2350, 0.7), (3900, 0.35), (1200, 0.3)], 0.035, noise_amt=1.0, noise_decay=0.003)
    hit += 0.5 * np.sin(2 * np.pi * 180 * t(0.35)) * np.exp(-t(0.35) / 0.03)
    place(buf, hit, 0.1)
    save("Drive", buf)


def putt():
    # Soft putter tap.
    x = click(0.25, [(1450, 0.6), (2600, 0.2)], 0.025, noise_amt=0.35, noise_decay=0.002)
    x += 0.25 * np.sin(2 * np.pi * 300 * t(0.25)) * np.exp(-t(0.25) / 0.02)
    save("Putt", x, peak=0.7)


def cup_drop():
    # The ball rattles on the cup rim, then drops in with a hollow clunk.
    buf = np.zeros(int(SR * 0.7))
    for at, amp, f in ((0.0, 1.0, 3100), (0.075, 0.7, 3300), (0.125, 0.5, 2950), (0.16, 0.35, 3200)):
        place(buf, amp * click(0.12, [(f, 0.8), (f * 1.52, 0.4)], 0.018, noise_amt=0.5, noise_decay=0.002), at)
    hollow = t(0.5)
    clunk = 0.9 * np.sin(2 * np.pi * 620 * hollow) * np.exp(-hollow / 0.09)
    clunk += 0.45 * np.sin(2 * np.pi * 930 * hollow) * np.exp(-hollow / 0.06)
    clunk += 0.3 * lowpass(rng.standard_normal(len(hollow)), 1200) * np.exp(-hollow / 0.01)
    place(buf, clunk, 0.2)
    save("CupDrop", buf)


def splash():
    n = int(SR * 0.8)
    x = t(0.8)
    noise = lowpass(highpass(rng.standard_normal(n), 300), 3500)
    body = noise * env(n, 0.006, 0.16)
    # A few bubbles: short rising sine chirps.
    for at in (0.12, 0.2, 0.27, 0.36):
        bt = t(0.06)
        f = 700 + 900 * bt / 0.06
        b = 0.25 * np.sin(2 * np.pi * np.cumsum(f) / SR) * np.sin(np.linspace(0, np.pi, len(bt)))
        place(body, b, at + rng.uniform(-0.02, 0.02))
    plop = 0.6 * np.sin(2 * np.pi * (220 + 400 * np.exp(-x / 0.02)) * x) * np.exp(-x / 0.05)
    save("Splash", body + plop, peak=0.8)


def sand_thud():
    n = int(SR * 0.35)
    x = t(0.35)
    thud = 0.9 * np.sin(2 * np.pi * 110 * x) * np.exp(-x / 0.05)
    grit = lowpass(rng.standard_normal(n), 1800) * env(n, 0.003, 0.07) * 0.9
    save("SandThud", thud + grit, peak=0.75)


def cart_start():
    # Electric golf cart pulling away: relay click, a motor whine rising in pitch,
    # and a little gravel crunch under the tires.
    dur = 1.3
    n = int(SR * dur)
    x = t(dur)
    f = 180 + 520 * (1 - np.exp(-x / 0.45))           # rising whine
    phase = 2 * np.pi * np.cumsum(f) / SR
    whine = (np.sin(phase) + 0.35 * np.sin(2 * phase) + 0.15 * np.sin(3.01 * phase))
    amp = np.clip(x / 0.12, 0, 1) * np.exp(-np.clip(x - 0.75, 0, None) / 0.25)
    whine *= amp * 0.5
    hum = 0.25 * np.sin(2 * np.pi * 60 * x) * amp
    crunch = lowpass(rng.standard_normal(n), 2500) * 0.18 * np.clip(x / 0.3, 0, 1) * amp
    relay = np.zeros(n)
    place(relay, click(0.05, [(2400, 1.0), (3700, 0.6)], 0.006, noise_amt=0.8), 0.0)
    save("CartStart", whine + hum + crunch + 0.9 * relay, peak=0.7)


def tree_hit():
    # Ball clipping a tree: a hollow wooden knock, then leaves rustling as it drops.
    dur = 0.75
    n = int(SR * dur)
    x = t(dur)
    buf = np.zeros(n)
    place(buf, click(0.18, [(420, 1.0), (690, 0.55), (1130, 0.25)], 0.045, noise_amt=0.5, noise_decay=0.006), 0.0)
    rustle = highpass(lowpass(rng.standard_normal(n), 6000), 1200)
    flutter = 0.6 + 0.4 * np.sin(2 * np.pi * 23 * x + 1.3) * np.sin(2 * np.pi * 7 * x)
    rustle *= np.clip((x - 0.02) / 0.04, 0, 1) * np.exp(-np.clip(x - 0.06, 0, None) / 0.22) * flutter * 0.35
    save("TreeHit", buf + rustle, peak=0.75)


if __name__ == "__main__":
    drive()
    putt()
    cup_drop()
    splash()
    sand_thud()
    cart_start()
    tree_hit()
