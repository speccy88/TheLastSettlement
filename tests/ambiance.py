"""Vérifier le démarrage des huit boucles dans le moteur avec le son activé."""

import hashlib
import json
import re
import sys
from pathlib import Path

from native import WORK, run
from parcours import Pad

series = sys.argv[1]
pack = Path(sys.argv[2]).resolve(strict=True)
if not __debug__ or not re.fullmatch("[A-Za-z0-9_-]+", series):
    raise ValueError(series)
folder = WORK / "validation" / series
stamp = hashlib.sha256(pack.read_bytes()).hexdigest()
assert json.loads((folder / "bilan.json").read_text())["sha256"] == stamp
prefix = series + "-"
loops = {}


def check(label, out, expected):
    measures = json.loads((out / "mesure.json").read_text())
    assert measures["sound"] and measures["sha256"] == stamp
    log = (out / "profile/Mods/mods.log").read_text()
    assert not re.search(r"(Boucle|Effet) indisponible|Boucle \w+ • False|Exception", log)
    active = set(re.findall(r"Boucle (\w+) • True", log))
    assert set(expected) <= active, (label, expected, active)
    loops[label] = sorted(active)
    print("OK", label, *sorted(active))


p = Pad()
p.press(p.Right, 115)
p.shot(570)
check(
    "riviere", p.run(prefix + "riviere", pack=pack, audio=True), ["saule", "bosquet", "braises", "rive"]
)

p = Pad()
for button, frames in [(p.Right, 25), (p.Up, 296), (p.Left, 49), (p.Up, 46)]:
    p.press(button, frames)
p.press(p.A)
p.shot(945)
check("galerie", p.run(prefix + "galerie", pack=pack, audio=True), ["grotte"])

for label, save, song in [("assaut1", "wavesave", "remparts"), ("assaut5", "milieu", "siege")]:
    out = run(prefix + label, previous=prefix + save, shots="331", pack=pack, audio=True)
    check(label, out, [song, "veille"])

assert len(set().union(*loops.values())) == 8
(folder / "ambiance.json").write_text(json.dumps({"sha256": stamp, "loops": loops}, indent=2) + "\n")
