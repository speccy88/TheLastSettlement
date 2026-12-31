"""Relire les profils jetables d’une série 1.0.0 dans le paquet 1.1.0."""

import argparse
import hashlib
import json
import re
from pathlib import Path

from native import WORK, run
from parcours import get


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()


def log(folder):
    return (folder / "profile/Mods/mods.log").read_text()


def slots(folder):
    path = folder / "profile/saves"
    return {f.relative_to(path).as_posix(): digest(f) for f in path.rglob("*") if f.is_file()}


def check(old, new, before, after):
    results = {}
    for label, frames, buttons in [
        ("milieu", "310;1280;3140", "90-1378:1;1379-1424:33;1425-2450:1"),
        ("cinq", "310;520", "355-360:256"),
        ("campagne", "310", ""),
    ]:
        previous = old + "-" + label
        src = WORK / "runs" / previous
        expected = json.loads((src / "mesure.json").read_text())
        assert digest(src / "profile/Mods" / before.name) == expected["sha256"] == digest(before)
        files = slots(src)
        start = get(src)
        extra = ["--TLS_LANG=en"]
        if buttons:
            extra += ["--TF_HOLD=" + buttons]
        out = run(new + "-ancien-" + label, previous=previous, pack=after, shots=frames, extra=extra)
        assert digest(out / "profile/Mods" / after.name) == digest(after)
        assert slots(src) == files
        state = get(out)
        written = re.findall(r"État écrit ([A-F0-9]+:\d+)", log(src))[-1]
        loaded = re.search(r"État lu ([A-F0-9]+:\d+)", log(out)).group(1)
        assert written == loaded, label
        assert "Preferences EN" in log(out) and "0 substitutions" in log(out)
        if label == "milieu":
            assert start["Day"] == 5 and start["Result"] == 0 and len(start["Foes"]) >= 3
            assert state["Day"] == 5 and state["Result"] == 3 and state["BossSlain"]
            assert state["TotalKills"] == 33 and state["Sites"][2]["Hp"] > 0
        elif label == "cinq":
            assert start["Day"] == 5 and start["Result"] == 3
            saved = json.loads((out / "profile/saves/mods/TheLastSettlement/file1.json").read_text())
            assert state["Day"] == 6 and state["Result"] == 0 and state["Campaign"]
            assert saved["aube"]["Day"] == 6 and saved["aube"]["Clock"] == 0
            assert state["TotalKills"] == start["TotalKills"]
        else:
            assert start["Day"] == 30 and start["Result"] == 4
            assert start == state and state["Sealed"] and state["Seals"] == 7
        results[label] = {
            "jourAvant": start["Day"],
            "jourAprès": state["Day"],
            "étatReprisIdentique": True,
            "ancienneSauvegardeIntacte": True,
        }
        print("OK", label, results[label])
    folder = WORK / "validation" / new
    folder.mkdir(exist_ok=True, parents=True)
    (folder / "versions.json").write_text(
        json.dumps(
            {"original": digest(before), "sha256": digest(after), "tests": results},
            ensure_ascii=False,
            indent=2,
        )
        + "\n"
    )


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("ancien", help="Préfixe de la série de verifier.py utilisant le paquet 1.0.0")
    parser.add_argument("nouveau", help="Préfixe de la série de verifier.py utilisant le paquet 1.1.0")
    parser.add_argument("original", type=Path)
    parser.add_argument("paquet", type=Path)
    opt = parser.parse_args()
    if not __debug__ or not all(re.fullmatch("[A-Za-z0-9_-]+", a) for a in (opt.ancien, opt.nouveau)):
        raise ValueError("Utiliser des préfixes simples et activer les assertions")
    check(opt.ancien, opt.nouveau, opt.original.resolve(strict=True), opt.paquet.resolve(strict=True))
