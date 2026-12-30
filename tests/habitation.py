"""Reprendre l'ouverture habitation et porte, garder Maël et défendre jusqu'à la cinquième aube."""

import sys
from pathlib import Path

from parcours import Pad, get

prefix = sys.argv[1]
pack = next((Path(arg) for arg in sys.argv[2:] if arg.endswith(".tfmod")), None)
p = Pad()
for d in range(2, 6):
    base = 320 + (d - 2) * 17_000
    p.f = base
    p.press(p.A)
    # Alba et Silas assurent le guet au sol. Maël nourrit quatre personnes.
    if d == 2:
        p.job(2, 4)
    p.f = base + 9850
    p.wheel(-1, -1)
    p.press(p.Down)
    p.press(p.A)
    p.press(p.B, 6200)
    p.shot(base + 12_100)
    p.shot(base + 13_450)
    p.shot(base + 16_680)
out = p.run(prefix + "habitation", previous=prefix + "house", pack=pack, timeout=180)
log = (out / "profile/Mods/mods.log").read_text()
s = get(out)
for line in log.splitlines():
    if "Aube N" in line:
        print(line)
print("Foyer", s["Sites"][2]["Hp"], "vie", s["Hero"]["Hp"], "ennemis éliminés", s["TotalKills"])
assert "0 substitutions" in log and "reprise" in log and log.count("Aube N") == 4
assert s["Day"] == 5 and s["Result"] == 3 and s["BossSlain"] and s["TotalKills"] == 33
assert s["Sites"][2]["Hp"] > 0 and all(b["Kind"] != 2 for b in s["Sites"])
assert len(s["People"]) == 4 and s["People"][3]["Name"] == "Maël" and s["Today"]["Meals"] == 4
