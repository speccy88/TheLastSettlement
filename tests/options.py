"""Contrôle les niveaux des deux catégories sonores après deux ouvertures du même profil."""

import re
import sys
from pathlib import Path

from parcours import Pad, get

prefix = sys.argv[1]
pack = Path(sys.argv[2])
previous = None
before = None
for i in (1, 2):
    p = Pad()
    p.shot()
    p.press(p.Start)
    for _ in range(5):
        p.press(p.Down)
    p.press(p.A)
    p.shot()
    if i == 1:
        p.press(p.A)  # Les actions passent de 3 à 0.
        p.press(p.Down)
        p.press(p.A)
        p.press(p.A)  # Les alertes passent de 3 à 0 puis 1.
    else:
        p.press(p.A)
        p.press(p.A)  # Les actions passent de 0 à 2, sans toucher à la cloche.
    p.shot()
    p.press(p.B)
    p.shot()
    name = prefix + str(i)
    out = p.run(name, previous=previous, pack=pack, audio=True)
    s = get(out)
    log = (out / "profile/Mods/mods.log").read_text()
    assert "Écran Options" in log and "0 substitutions" in log
    if before:
        assert before == re.search(r"État lu ([A-F0-9]+:\d+)", log).group(1)
    before = re.findall(r"État écrit ([A-F0-9]+:\d+)", log)[-1]
    assert (s["Effects"], s["Alarms"]) == ((0, 1) if i == 1 else (2, 1))
    print("OK", i, "actions", s["Effects"], "alertes", s["Alarms"])
    previous = name
