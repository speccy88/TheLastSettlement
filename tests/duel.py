"""Rejouer le même assaut avec trois réponses à un coup de mêlée, dans le moteur."""

import hashlib
import json
import re
import sys
from pathlib import Path

from native import WORK, run
from parcours import get

series = sys.argv[1]
pack = Path(sys.argv[2]).resolve(strict=True)
if not __debug__ or not re.fullmatch("[A-Za-z0-9_-]+", series):
    raise ValueError(series)
folder = WORK / "validation" / series
checksum = hashlib.sha256(pack.read_bytes()).hexdigest()
assert json.loads((folder / "bilan.json").read_text())["sha256"] == checksum
prefix = series + "-"
previous = prefix + "wavesave"
before = get(WORK / "runs" / previous)
assert len(before["Foes"]) == 1 and before["Hero"]["Hp"] == 100
enemy = before["Foes"][0]["Id"]
result = {}

# Même orientation et même riposte dans les trois cas. Seul le moment où
# le joueur lève le bouclier change. Aucun état de jeu n'est modifié.
for label, shield, hp, kills in [
    ("expose", "", 90, 0),
    ("garde", "355-420:2;", 98, 0),
    ("parade", "403-420:2;", 100, 1),
]:
    out = run(
        prefix + label,
        previous=previous,
        pack=pack,
        shots="394;410;418;428;450",
        extra=["--TLS_LANG=en", "--TF_HOLD=301-302:128;" + shield + "421-428:1"],
    )
    assert json.loads((out / "mesure.json").read_text())["sha256"] == checksum
    log = (out / "profile/Mods/mods.log").read_text()
    state = get(out)
    assert "0 substitutions" in log and "reprise" in log
    assert ("Parried! Strike back." in log) == bool(kills)
    assert state["Hero"]["Hp"] == hp and state["TotalKills"] == before["TotalKills"] + kills
    assert any(f["Id"] == enemy for f in state["Foes"]) == (kills == 0)
    result[label] = {"vie": hp, "riposteMortelle": bool(kills)}
    print("OK", label, hp, kills)

(folder / "duel.json").write_text(json.dumps({"sha256": checksum, "cases": result}, indent=2) + "\n")
