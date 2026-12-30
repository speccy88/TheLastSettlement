"""Bruits courts originaux pour les effets du jeu. Aucune source externe."""

import random
import struct
import wave
from math import exp, pi, sin
from pathlib import Path

folder = Path(__file__).resolve().parents[1] / "Content" / "sons"
folder.mkdir(exist_ok=True)
sr = 22050
for num, (name, duration, hz) in enumerate(
    [
        ("bois", 0.14, 185),
        ("tir", 0.13, 670),
        ("impact", 0.19, 99),
        ("lame", 0.23, 740),
        ("fini", 0.24, 980),
        ("cloche", 0.95, 480),
        ("alarme", 1.15, 343),
        ("aube", 1.14, 713),
    ]
):
    rng = random.Random(num)
    pcm = bytearray()
    noise = 0
    for k in range(round(sr * duration)):
        t = k / sr
        r = t / duration
        a = t * hz * 2 * pi
        n = rng.uniform(-1, 1)
        noise = noise * 0.75 + n * 0.25
        if name in ["bois", "impact"]:
            v = (sin(a * (1.15 - 0.34 * r)) * 0.52 + sin(a * 1.66) * 0.25 + n * 0.36) * exp(-6 * r)
        elif name in ["lame", "tir"]:
            v = (noise * 2.1 + sin(a * (1.5 - r * 0.42)) * 0.1) * exp(-(((r - 0.28) / 0.21) ** 2))
        else:
            v = (
                sin(a) * 0.54 + sin(a * 2.62) * 0.19 + sin(a * 3.99) * 0.1 + sin(a * 0.992) * 0.22
            ) * exp(-4.3 * r)
        v *= min(1, t * 750, (duration - t) * 190)
        pcm += struct.pack("<h", int(24300 * max(-1, min(1, v))))
    with wave.open(str(folder / (name + ".wav")), "wb") as f:
        f.setparams((1, 2, sr, 0, "NONE", "not compressed"))
        f.writeframes(pcm)
