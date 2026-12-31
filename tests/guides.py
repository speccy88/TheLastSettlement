"""Reprendre les deux parties réellement bâties en suivant les plans et gagner cinq nuits."""

import hashlib
import json
import re
import sys
from pathlib import Path

from native import WORK
from parcours import Pad, get, siege

series = sys.argv[1]
pack = Path(sys.argv[2]).resolve(strict=True)
if not __debug__ or not re.fullmatch("[A-Za-z0-9_-]+", series):
    raise ValueError(series)
validation = WORK / "validation" / series
stamp = hashlib.sha256(pack.read_bytes()).hexdigest()
assert json.loads((validation / "departs.json").read_text())["sha256"] == stamp


def escort(p):
    # Le chariot est au sud-ouest. Repasser par la porte et rejoindre le feu.
    p.press(p.Down, 226)
    p.press(p.Left, 40)
    p.press(p.A)
    p.shot()
    p.press(p.Right, 40)
    p.press(p.Up, 226)
    p.shot(1500)


def attempt(house):
    route = "maison" if house else "tour"
    previous = series + "-plan-" + route
    src = WORK / "runs" / previous
    child = series + "-guide-" + route
    saved = get(src)
    assert (saved["Day"], saved["Result"]) == (1, 0)
    assert all(site["Done"] for site in saved["Sites"])
    assert len(saved["Sites"]) == (5 if house else 10)
    assert json.loads((src / "mesure.json").read_text())["sha256"] == stamp
    # Le profil est fermé après la construction. Recaler les commandes sur son horloge.
    offset = 2 * saved["Clock"]
    p = Pad()
    p.shot()
    if house:
        escort(p)
        p.f = 7200 - offset
        p.job(1, 4)
    else:
        p.f = 4900 - offset
        p.job(2, 4)
    for day in range(1, 6):
        # Seule la première journée a déjà commencé. Le bilan attend une confirmation.
        base = -offset if day == 1 else 17_000 * (day - 1)
        if day > 1:
            p.f = base
            p.press(p.A)
            if day == 2 and house:
                p.job(2, 4)
        if house:
            p.f = base + 9850
            p.wheel(-1, -1)
            p.press(p.Down)
            p.press(p.A)
            p.press(p.B, 6200)
        elif day == 1:
            p.f = 10300 - offset
            p.press(p.B, 6000)
        else:
            siege(p, day)
            continue
        p.shot(base + 16660)
    out = p.run(child, english=not house, wide=house, pack=pack, previous=previous, audio=True)
    log = (out / "profile/Mods/mods.log").read_text()
    before = (src / "profile/Mods/mods.log").read_text()
    assert re.findall(r"État écrit (\S+)", before)[-1] == re.findall(r"État lu (\S+)", log)[0]
    assert "0 substitutions" in log and "reprise" in log
    assert not re.search(r"(Boucle|Effet) indisponible|Boucle \w+ • False|Exception", log)
    assert {"saule", "bosquet", "remparts", "veille", "siege"} <= set(
        re.findall(r"Boucle (\w+) • True", log)
    )
    assert log.count("Aube N") == 5
    s = get(out)
    assert s["Day"] == 5 and s["Result"] == 3 and s["BossSlain"] and s["TotalKills"] == 33
    assert s["Sites"][2]["Hp"] > 0
    assert s["People"][2]["Name"] == "Silas" and s["People"][2]["Job"] == 4
    if house:
        assert s["People"][3]["Name"] == "Maël" and s["Today"]["Meals"] == 4
        assert all(b["Kind"] != 2 for b in s["Sites"])
    else:
        assert len(s["People"]) == 3 and any(b["Kind"] == 2 for b in s["Sites"])
    print("OK", route, "N5", s["Sites"][2]["Hp"], "PV", s["TotalKills"], "éliminations")
    return child


if __name__ == "__main__":
    games = [attempt(False), attempt(True)]
    (validation / "guides.json").write_text(
        json.dumps({"sha256": stamp, "runs": games}, indent=2) + "\n"
    )
