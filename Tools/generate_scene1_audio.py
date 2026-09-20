"""Generate original placeholder nature/footstep sound effects; no downloaded recordings."""
import math
import random
import struct
import wave
from pathlib import Path

OUT = Path(__file__).resolve().parents[1] / "Assets/Scene1/Audio"
RATE = 24000
rng = random.Random(41)

def save(name, data, loop=False):
    if loop:
        # A short overlap joins the end to the beginning without a hard discontinuity.
        n = int(RATE * 0.5)
        for i in range(n):
            a = i / n
            data[i] = data[-n+i] * (1-a) + data[i] * a
        data = data[:-n]
    peak = max(abs(x) for x in data) or 1
    with wave.open(str(OUT / (name + ".wav")), "wb") as f:
        f.setparams((1, 2, RATE, 0, "NONE", "not compressed"))
        f.writeframes(b"".join(struct.pack("<h", int(max(-1, min(1, x / peak * 0.8)) * 32767)) for x in data))

def ambience(kind):
    samples = []
    low = slow = 0
    for i in range(RATE * 20):
        t = i / RATE
        noise = rng.uniform(-1, 1)
        low += (noise - low) * (0.018 if kind == "Wind" else 0.16)
        slow += (noise - slow) * 0.001
        if kind == "Wind":
            value = low * (0.5 + 0.18 * math.sin(t*0.6) + 0.12 * math.sin(t*1.3)) + slow * 0.3
        else:
            value = low * (0.65 + 0.13*math.sin(t*1.7)) + noise * 0.07
            value += 0.025 * math.sin(t*math.tau*720 + 4*math.sin(t*5)) * (0.5+0.5*math.sin(t*2.1))
        samples.append(value)
    save(kind, samples, True)

def rain():
    data = []
    low = 0
    for i in range(RATE * 12):
        noise = rng.uniform(-1, 1)
        low += (noise-low)*0.3
        data.append((noise*0.25 + low)* (0.8 + 0.1*math.sin(i/RATE*0.8)))
    save("Rain", data, True)

def birds():
    samples = [0.] * (RATE * 24)
    for start in [1.2, 3.8, 4.15, 8.2, 12, 12.4, 16.1, 20.5, 21]:
        length = rng.uniform(0.16, 0.32)
        pitch = rng.uniform(1800, 3100)
        for j in range(int(length*RATE)):
            t = j / RATE
            envelope = math.sin(math.pi*t/length)**2
            chirp = math.sin(math.tau*(pitch*t + 1000*t*t) + 2*math.sin(t*70))
            samples[int(start*RATE)+j] += chirp * envelope * 0.35
    save("WoodlandBirds", samples, True)

def footstep(kind, variant):
    data = []
    low = 0
    for i in range(int(RATE*0.3)):
        t = i/RATE
        noise = rng.uniform(-1, 1)
        low += (noise-low)*0.18
        if kind == "Grass":
            value = (noise*0.25+low) * math.exp(-t*23) * (0.7+0.3*math.sin(t*180))
        else:
            value = (math.sin(math.tau*(150+variant*13)*t)*0.7 + math.sin(math.tau*530*t)*0.25) * math.exp(-t*35)
            value += noise*0.35*math.exp(-t*95)
        data.append(value * min(1, t*1200))
    save(f"{kind}Step{variant}", data)

if __name__ == "__main__":
    OUT.mkdir(parents=True, exist_ok=True)
    ambience("Wind")
    ambience("Water")
    birds()
    for kind in ("Grass", "Wood"):
        for variant in range(1, 4): footstep(kind, variant)
    print("Generated wind, water, birds, and six footstep variants.")
