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
        ("bouclier", 0.21, 228),
        ("parade", 0.44, 763),
        ("charge", 0.33, 86),
        ("pas", 0.115, 122),
        ("page", 0.064, 424),
        ("piece", 0.19, 1240),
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
        elif name in ["bouclier", "parade", "piece"]:
            v = (
                sin(a) * 0.25 + sin(1.63 * a) * 0.22 + sin(2.71 * a) * 0.1 + sin(4.22 * a) * 0.08
            ) * exp(-5.1 * r)
            v += (noise * 1.8 + n * 0.12) * exp(-43 * r)
        elif name == "charge":
            v = (noise * 2.3 + sin(a * (1 - 0.33 * r)) * 0.53) * sin(pi * r) * exp(-1.4 * r)
        elif name in ["pas", "page"]:
            v = (noise * 1.16 + n * 0.09 + sin(a * (1.3 - 0.48 * r)) * 0.25) * exp(-6.1 * r)
        else:
            v = (
                sin(a) * 0.54 + sin(a * 2.62) * 0.19 + sin(a * 3.99) * 0.1 + sin(a * 0.992) * 0.22
            ) * exp(-4.3 * r)
        v *= min(1, t * 750, (duration - t) * 190)
        pcm += struct.pack("<h", int(24300 * max(-1, min(1, v))))
    with wave.open(str(folder / (name + ".wav")), "wb") as f:
        f.setparams((1, 2, sr, 0, "NONE", "not compressed"))
        f.writeframes(pcm)
