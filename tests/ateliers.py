"""Deuxième parcours de campagne à partir d'une victoire réelle du scénario court."""

import sys

from parcours import Pad, expedition, get


def mine(p):
    p.press(p.Right, 25)
    p.press(p.Up, 296)
    p.press(p.Left, 49)
    p.press(p.Up, 46)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Left, 25)
    p.press(p.Up, 98)
    p.press(p.Right, 25)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Up + p.B, 74, 0)
    p.press(p.B, 220)
    p.shot()
    p.press(p.A)
    p.press(p.Right, 74)
    p.press(p.Down, 61)
    p.press(p.A)
    p.press(p.A)
    p.shot()
    p.press(p.Down, 25)
    p.press(p.Right, 15)
    p.press(p.A)
    p.shot()
    p.press(p.Left, 15)
    p.press(p.Down, 49)
    p.press(p.Left, 25)
    p.shot()


def family(p):
    p.press(p.Right, 62)
    p.press(p.Down, 13)
    p.press(p.Right, 194)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Left, 194)
    p.press(p.Up, 13)
    p.press(p.Left, 62)
    p.shot()
    p.f += 810
    p.shot()


def plan(p, idx):
    p.press(p.Up, 4)
    p.press(p.Down, 2)
    p.press(p.Start)
    p.press(p.Down)
    p.press(p.Down)
    p.press(p.A)
    for _ in range(idx):
        p.press(p.Down)
    p.shot()
    p.press(p.A)
    p.shot()


def forge(p):
    plan(p, 0)
    p.press(p.Left)
    p.press(p.Left)
    p.press(p.Left)
    p.press(p.Up)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 2000
    p.press(p.Left, 34)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Right, 14)
    p.shot()


def mill(p):
    plan(p, 1)
    for _ in range(6):
        p.press(p.Right)
    for _ in range(8):
        p.press(p.Up)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 2400
    p.press(p.Right, 64)
    p.press(p.Up, 60)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Down)
    p.press(p.A)
    p.shot()
    p.press(p.Down, 60)
    p.press(p.Left, 64)
    p.shot()


def fortify(p):
    plan(p, 3)
    for _ in range(5):
        p.press(p.Right)
    p.press(p.Down)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 2650
    plan(p, 2)
    for _ in range(3):
        p.press(p.Right)
    for _ in range(3):
        p.press(p.Down)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.R)


def run(name, last, previous, pack):
    p = Pad()
    start = 240
    for day in range(6, last + 1):
        base = start + 18400 * (day - 6)
        p.f = base
        p.press(p.A)
        if day == 30:
            expedition(p, base)
            break
        if day == 6:
            p.press(p.Up, 58)
        p.job(1, 0 if day <= 7 else 2)
        p.job(2, 1)
        p.f = base + 600
        if day == 6:
            mine(p)
        if day == 7:
            p.wheel(-1, 1)
            p.press(p.A)
            p.shot()
            p.f = base + 3300
            family(p)
        if day == 8:
            forge(p)
        if day == 12:
            mill(p)
        if day == 20:
            fortify(p)
        p.shot(base + 6100)
        p.f = base + 9000
        p.job(2, 4)
        p.job(1, 4)
        p.f = base + 9840
        p.wheel(-1, -1)
        p.press(p.Down)
        p.press(p.A)
        p.press(p.B, 8000)
        p.shot(base + 14500)
        p.shot(base + 18100)
    out = p.run(name, previous=previous, pack=pack, timeout=180)
    s = get(out)
    print(
        [
            s[k]
            for k in (
                "Day",
                "Result",
                "Tick",
                "Wood",
                "Stone",
                "Food",
                "Rubies",
                "Tools",
                "Passage",
                "Cache",
                "Family",
                "Trading",
                "Convoys",
                "Tempered",
                "Blades",
                "KeepPlan",
            )
        ]
    )
    print([(b["Kind"], b["Tile"] % 64, b["Tile"] // 64, b["Hp"]) for b in s["Sites"]])
    print(s["Hero"])
    log = (out / "profile/Mods/mods.log").read_text()
    assert "0 substitutions" in log and log.count("Aube N") == last - 5
    assert s["Day"] == last and s["Result"] == (4 if last == 30 else 1) and s["Sites"][2]["Hp"] > 0
    assert s["Tools"] and s["Cache"] and s["Passage"]
    if last >= 7:
        assert s["Family"] and s["Trading"]
    if last >= 8:
        assert s["Tempered"] and s["Blades"] and s["Convoys"] >= 1
    if last >= 12:
        assert s["Milled"] > 0 and s["Mill"] == 2
    if last >= 15:
        assert s["KeepPlan"]
    if last >= 20:
        assert {9, 10, 11, 12} <= {b["Kind"] for b in s["Sites"] if b["Done"]}
    if last == 30:
        assert s["Sealed"] and s["Seals"] == 7
    print(
        "OK •",
        s["Convoys"],
        "convois,",
        s["Milled"],
        "unités du moulin,",
        s["TotalKills"],
        "ennemis vaincus",
    )
    return s


if __name__ == "__main__":
    run(sys.argv[1], int(sys.argv[2]), sys.argv[3], sys.argv[4] if len(sys.argv) > 4 else None)
