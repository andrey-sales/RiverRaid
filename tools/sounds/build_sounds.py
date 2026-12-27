import math
import os
import random
import struct
import wave

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
OUT_DIR = os.path.join(ROOT, "RiverRiderContent", "Sounds")
RATE = 22050


def silence(duration):
    return [0.0] * int(duration * RATE)


def tone(duration, start, end, shape="sine", decay=5.0, volume=1.0):
    out = []
    phase = 0.0
    count = int(duration * RATE)
    for i in range(count):
        t = i / count
        phase += start * (end / start) ** t / RATE
        cycle = phase % 1.0
        if shape == "square":
            value = 0.6 if cycle < 0.5 else -0.6
        elif shape == "saw":
            value = 0.7 * (2 * cycle - 1)
        else:
            value = math.sin(2 * math.pi * cycle)
        out.append(value * math.exp(-decay * t) * volume)
    return out


def noise(rng, duration, cutoff_start, cutoff_end, decay=5.0, volume=1.0):
    out = []
    low = 0.0
    lower = 0.0
    count = int(duration * RATE)
    for i in range(count):
        t = i / count
        cutoff = cutoff_start * (cutoff_end / cutoff_start) ** t
        k = 1 - math.exp(-2 * math.pi * cutoff / RATE)
        low += k * (rng.uniform(-1, 1) - low)
        lower += k * (low - lower)
        out.append(lower * math.exp(-decay * t) * volume)
    return out


def mix(*layers):
    out = [0.0] * max(int(at * RATE) + len(samples) for at, samples in layers)
    for at, samples in layers:
        offset = int(at * RATE)
        for i, value in enumerate(samples):
            out[offset + i] += value
    return out


def explosion(rng, duration, bass, crackles):
    layers = [
        (0, noise(rng, 0.06, 9000, 4000, 4, 1.4)),
        (0, noise(rng, duration, 4200, 160, 5, 2.6)),
        (0, tone(duration * 0.7, bass, bass * 0.3, "sine", 5, 1.1)),
    ]
    for _ in range(crackles):
        at = rng.uniform(0.06, duration * 0.55)
        layers.append((at, noise(rng, 0.05, 6000, 1500, 5, rng.uniform(0.3, 0.8))))
    return mix(*layers)


def melody(notes, step, length, shape="square", decay=4.0):
    return mix(*[(i * step, tone(length, f, f, shape, decay)) for i, f in enumerate(notes)])


def finish(samples, peak):
    driven = [math.tanh(1.3 * s) for s in samples]
    top = max(abs(s) for s in driven) or 1.0
    fade = int(0.008 * RATE)
    attack = int(0.001 * RATE)
    count = len(driven)
    out = []
    for i, s in enumerate(driven):
        gain = min(1.0, i / attack, (count - 1 - i) / fade)
        out.append(s / top * peak * gain)
    return out


def build():
    rng = random.Random(1982)
    boom = explosion(rng, 1.5, 85, 16)
    return {
        "shot": (mix((0, tone(0.13, 1150, 260, "square", 5)), (0, noise(rng, 0.05, 7000, 2500, 5, 0.7))), 0.7),
        "spread": (mix(*[(d, tone(0.16, f, f * 0.25, "square", 5, 0.6)) for d, f in ((0, 900), (0.012, 1120), (0.024, 1350))]), 0.7),
        "laser": (mix((0, tone(0.15, 2600, 520, "saw", 4)), (0, tone(0.15, 2640, 500, "sine", 4, 0.6))), 0.6),
        "rocket": (mix((0, noise(rng, 0.55, 900, 5200, 3.5, 2.2)), (0, tone(0.3, 190, 70, "saw", 5, 0.5))), 0.8),
        "enemy_shot": (mix((0, tone(0.17, 520, 150, "square", 5)), (0, noise(rng, 0.06, 3000, 900, 5, 0.8))), 0.6),
        "hit": (mix((0, noise(rng, 0.07, 8000, 3000, 5, 1.2)), (0, tone(0.09, 1700, 900, "sine", 5, 0.6))), 0.6),
        "explosion_small": (explosion(rng, 0.5, 150, 4), 0.85),
        "explosion_medium": (explosion(rng, 0.85, 110, 9), 0.9),
        "explosion_large": (mix((0, boom), (0.12, explosion(rng, 0.9, 100, 6)), (0.26, explosion(rng, 1.0, 75, 6))), 0.95),
        "player_explosion": (mix((0, boom), (0, tone(1.1, 700, 60, "saw", 3, 0.45))), 0.95),
        "powerup": (melody((523, 659, 784, 1047), 0.065, 0.2), 0.6),
        "shield_break": (mix((0, noise(rng, 0.35, 9500, 1800, 5, 1.0)), *[(i * 0.03, tone(0.3, f, f * 0.8, "sine", 5, 0.5)) for i, f in enumerate((2100, 1650, 1250))]), 0.75),
        "select": (melody((660, 880), 0.045, 0.09), 0.5),
        "game_over": (melody((523, 440, 349, 262), 0.17, 0.36, "square", 3.5), 0.6),
    }


def main():
    os.makedirs(OUT_DIR, exist_ok=True)
    for name, (samples, peak) in build().items():
        data = finish(samples, peak)
        with wave.open(os.path.join(OUT_DIR, name + ".wav"), "wb") as out:
            out.setnchannels(1)
            out.setsampwidth(2)
            out.setframerate(RATE)
            out.writeframes(b"".join(struct.pack("<h", int(s * 32767)) for s in data))
        print(f"{name}.wav {len(data) / RATE:.2f}s")


if __name__ == "__main__":
    main()
