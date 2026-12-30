"""Comparer des réglages sur la même séquence de la nuit 5, avec une pause identique à la fin."""

import json
import re
import sys
from pathlib import Path

from native import WORK, run
from parcours import get
from performance import report

series = sys.argv[1]
assert re.fullmatch("[A-Za-z0-9_-]+", series)
pack = Path(sys.argv[2])
path = WORK / "validation" / series
reference = WORK / "runs" / (series + "-nuit")
before = (reference / "profile/Mods/mods.log").read_text()
result = {}
frozen = None
configs = [("A", 1280, 720, 60), ("B", 1280, 720, 120), ("C", 800, 450, 60), ("D", 1280, 720, 60)]
for label, w, h, cap in configs:
    display = dict(resolution=f"{w}x{h}", renderLines=h, fpsLimit=cap)
    out = run(
        series + "-affichage" + label,
        pack=pack,
        live=True,
        shots="1550;1730",
        previous=series + "-milieu",
        display=display,
        extra=["--TF_HOLD=113-1378:1;1379-1424:33;1425-1679:1;1680-1684:8"],
    )
    log = (out / "profile/Mods/mods.log").read_text()
    assert "Écran Pause" in log and "0 substitutions" in log

    # Les horodatages de sortie peuvent varier d'une mise à jour après la dernière capture.
    # Les trois sauvegardes automatiques en pleine mesure sont aux mêmes pas de simulation.
    def states(text):
        return re.findall(r"État (?:lu|écrit) ([A-F0-9]+:\d+)", text)

    assert len(states(log)) >= 5 and states(log)[:4] == states(before)[:4]
    assert get(out)["Day"] == 5 and get(out)["Result"] == 0
    if frozen:
        assert states(log)[-1] == frozen
    frozen = states(log)[-1]
    report(out)
    frame = (out / "shot_1550.png").read_bytes()[16:24]
    real = [int.from_bytes(frame[i : i + 4], "big") for i in (0, 4)]
    rows = re.findall(r" • (\d+) dessins en ([0-9.]+)s", log.replace(",", "."))
    assert len(rows) >= 5
    draws = sum(int(x) for x, _ in rows[1:5])
    duration = round(sum(float(y) for _, y in rows[1:5]), 3)
    result[label] = {
        "consigne": display,
        "tailleMesurée": real,
        "dessins": draws,
        "secondes": duration,
        "dessinsParSeconde": round(draws / duration, 2),
    }
    print("COMPARAISON", label, real, result[label]["dessinsParSeconde"], flush=True)
    (path / "affichage.json").write_text(json.dumps(result, ensure_ascii=False, indent=2) + "\n")
