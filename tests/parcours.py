"""Parcours natif. Boutons reproduits par le pilote de manette virtuelle du SDK."""

import json
import re
import sys

from native import run


class Pad:
    A = 256
    B = 1
    R = 2048
    X = 512
    Start = 8
    L = 1024
    Left = 64
    Right = 128
    Up = 16
    Down = 32

    def __init__(self):
        self.keys = []
        self.shots = set()
        self.f = 350

    def press(self, b, dur=4, rest=6):
        self.keys.append(f"{self.f}-{self.f+dur-1}:{b}")
        self.f += dur + rest

    def shot(self, t=None):
        self.shots.add(t or self.f)

    def wheel(self, dx, dy):
        self.press(self.R)
        self.press(
            (self.Left if dx < 0 else self.Right if dx > 0 else 0)
            + (self.Up if dy < 0 else self.Down if dy > 0 else 0)
        )
        self.press(self.A)

    def place(self, x, y):
        for i in range(abs(x - 29)):
            self.press(self.Right if x > 29 else self.Left)
        for i in range(abs(y - 36)):
            self.press(self.Down if y > 36 else self.Up)
        self.press(self.A)

    def job(self, person, role):
        self.wheel(-1, 0)
        for _ in range(person):
            self.press(self.Down)
        self.press(self.A)
        for _ in range(role):
            self.press(self.Down)
        self.press(self.A)

    def opening(self):
        self.shot()
        self.wheel(1, 0)
        self.place(31, 35)
        self.wheel(0, -1)
        self.place(26, 37)
        self.press(self.A + self.Right, 34)
        self.press(self.R)
        self.shot()

    def run(self, name, english=False, **kwargs):
        extra = ["--TF_HOLD=" + ";".join(self.keys)]
        if english:
            extra.append("--TLS_LANG=en")
        return run(
            name,
            shots=";".join(map(str, sorted(self.shots))),
            extra=extra,
            **kwargs,
        )


def get(out):
    return json.loads((out / "profile/saves/mods/TheLastSettlement/file1.json").read_text())["vallée"]


def siege(p, d):
    base = (d - 1) * 17000
    p.f = base + 10300
    if d == 5:
        p.press(p.B, 3500, 0)
        p.press(p.B + p.Down, 46, 0)
        p.press(p.B, 1550)
    else:
        p.press(p.B, 6000)
    p.shot(base + 11850)
    p.shot(base + 13450)
    p.shot(base + 16600)


def expedition(p, base):
    p.f = base + 1210
    p.press(p.Right, 25)
    p.press(p.Up, 74)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Down)
    p.press(p.A)
    p.press(p.Down)
    p.press(p.Down)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.B | p.Up, 49, 0)
    p.shot()
    p.press(p.B, 320)
    p.shot()
    p.press(p.Left, 74)
    p.shot()
    p.press(p.A)
    p.press(p.Right, 74)
    p.press(p.Up, 36)
    p.shot()
    p.press(p.A)
    p.press(p.Down, 36)
    p.press(p.Right, 74)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Left, 74)
    p.press(p.Down, 62)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Down, 74)
    p.press(p.Left, 25)
    p.shot()
    p.f = base + 9680
    p.wheel(-1, -1)
    p.press(p.Down)
    p.press(p.A)
    p.press(p.B, 8600)
    p.shot(base + 10950)
    p.shot(base + 12550)
    p.shot(base + 14450)
    p.shot(base + 18150)


def campaign(p, offset, end):
    for d in range(6, end + 1):
        base = offset + (d - 6) * 18400
        p.f = base
        p.press(p.A)
        if d == 30:
            expedition(p, base)
            return
        if d == 6:
            p.press(p.Up, 58)
        p.job(1, 2)
        p.f = base + 9420
        p.job(1, 4)
        p.f = base + 9840
        p.wheel(-1, -1)
        p.press(p.Down)
        p.press(p.A)
        p.press(p.B, 8000)
        if d in (6, 8, 12, 15, 20, 25, 29):
            p.shot(base + 13350)
            p.shot(base + 17000)
        if d == end:
            p.shot(base + 18190)


if __name__ == "__main__":
    p = Pad()
    end = int(sys.argv[2])
    p.opening()
    p.shot(2400)
    p.f = 4900
    p.job(2, 4)
    p.shot(5310)
    for d in range(1, min(end, 5) + 1):
        if d > 1:
            p.f = (d - 1) * 17000
            p.press(p.A)
        siege(p, d)
    if end > 5:
        campaign(p, 85000, end)
    out = p.run(
        sys.argv[1],
        english="--english" in sys.argv,
        wide="--wide" in sys.argv,
        live="--live" in sys.argv,
        timeout=1800 if "--live" in sys.argv else 300,
        pack=next((a for a in sys.argv[3:] if a.endswith(".tfmod")), None),
    )
    log = (out / "profile/Mods/mods.log").read_text()
    if "--english" in sys.argv:
        assert "Preferences EN" in log and "Language FR" not in log
    print(
        "\n".join(
            line
            for line in log.splitlines()
            if re.search(r"Aube|Plan |Garde|Brèche|Collision|Source fermée", line)
        )
    )
    s = get(out)
    print(s["Day"], s["Result"], s["Hero"], s["TotalKills"])
    assert s["Day"] == end and s["Result"] == {5: 3, 30: 4}.get(end, 1)
    assert s["Sites"][2]["Hp"] > 0 and s["Sites"][2]["Kind"] == 8
    assert log.count("Aube N") == end and "0 substitutions" in log
    if end == 30:
        assert s["Sealed"] and s["Seals"] == 7 and s["KeepPlan"]
