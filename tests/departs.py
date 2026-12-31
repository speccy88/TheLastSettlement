"""Essayer les deux plans facultatifs par la roue, avec le temps de jeu suspendu."""

import hashlib
import json
import re
import sys
from pathlib import Path

from native import WORK, run
from parcours import Pad, get

series = sys.argv[1]
pack = Path(sys.argv[2]).resolve(strict=True) if len(sys.argv) > 2 else None
if not __debug__ or not re.fullmatch("[A-Za-z0-9_-]+", series):
    raise ValueError(series)


def layout(label, house, preview=False):
    p = Pad()
    p.press(p.R)
    p.shot()
    p.press(p.X)
    if house:
        p.press(p.Down)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 180  # Trois secondes pour lire le plan sans confirmer.
    p.shot()
    p.press(p.B)
    p.shot()
    if preview:
        p.press(p.B)
        p.press(p.B)
        p.f += 50
    else:
        p.press(p.A)
        p.shot()
        p.press(p.A, dur=45)
        p.shot()
        p.press(2)
        p.shot()
        for i in range(2 if house else 7):
            if not house and i == 3:  # Silas traverse la troisième section.
                p.press(p.A)
                p.shot()
                p.f += 128
                p.shot()
            p.press(p.A)
            p.shot()
        p.press(p.A)
        p.shot()
        p.shot(5000)
    p.shot()
    out = p.run(series + "-" + label, pack=pack, english=not house, wide=house)
    log = (out / "profile/Mods/mods.log").read_text()
    assert "0 substitutions" in log and "Écran Layout" in log
    s = get(out)
    if preview:
        assert s["Wood"] == 12 and s["Stone"] == 4 and len(s["Sites"]) == 3
        assert "Plan " not in log and s["Tick"] == 104
    else:
        assert log.count("Annulation ") == 1 and log.count("Écran Layout") == 2
        orders = re.findall(r"Plan (\w+) (\d+,\d+)", log)
        expected = (
            [("House", "32,35"), ("Gate", "29,37")]
            if house
            else [("Tower", "31,35")] + [("Wall", f"{x},37") for x in range(26, 32)]
        )
        assert orders == [expected[0]] + expected, orders
        if not house:
            assert log.count("Passage Silas") == 1
        assert len(s["Sites"]) == 3 + len(expected)
        assert all(b["Done"] for b in s["Sites"][3:]), "Les ouvriers finissent les ordres"
        assert s["Hero"]["Swing"] == 0
    return out


def clicks():
    # Laisser le bouton enfoncé sur le premier ordre. Il ne doit pas poser
    # la porte. Rembourser la maison, la replacer et confirmer séparément.
    out = run(
        series + "-plan-clic",
        pack=pack,
        live=True,
        extra=["--TLS_LANG=en"],
        shots="344;391;443;508;571;612;664;737;821",
        mouse=(
            "0:1000,600;310-327:76,680:L;357-369:635,58:L;417-426:756,324:L;"
            "461-508:350,668:L;536-544:579,669:L;590-600:334,670:L;"
            "630-644:365,670:L;710-720:338,667:L"
        ),
    )
    log = (out / "profile/Mods/mods.log").read_text()
    assert re.findall(r"Écran (\w+)", log) == ["None", "Wheel", "Tips", "Layout", "None"]
    assert re.findall(r"(?:Plan|Annulation) \w+ \d+,\d+", log) == [
        "Plan House 32,35",
        "Annulation House 32,35",
        "Plan House 32,35",
        "Plan Gate 29,37",
    ]
    s = get(out)
    assert s["Wood"] == 0 and s["Stone"] == 2 and len(s["Sites"]) == 5
    return out


def shortcuts(controller):
    label = "plan-manette" if controller else "plan-clavier"
    actions = (
        ("RightShoulder", "Y", "B", "B", "X", "A", "A", "A")
        if controller
        else ("C", "H", "X", "X", "U", "Z", "Z", "Z")
    )
    times = [
        (291, 300),
        (335, 346),
        (395, 407),
        (460, 499),
        (528, 539),
        (592, 599),
        (640, 648),
        (685, 693),
    ]
    events = [f"{start}-{end}:{key}" for (start, end), key in zip(times, actions)]
    controls = (
        {"pad": "0:1-756:None;0:" + ";0:".join(events)} if controller else {"keys": ";".join(events)}
    )
    out = run(
        series + "-" + label,
        pack=pack,
        live=True,
        extra=["--TLS_LANG=en"],
        shots="312;370;440;510;570;627;667;730",
        **controls,
    )
    log = (out / "profile/Mods/mods.log").read_text()
    pages = re.findall(r"Écran (\w+)", log)
    assert pages == ["None", "Wheel", "Tips", "Layout", "Tips", "Wheel", "None"], pages
    assert log.count("Plan Tower 31,35") == log.count("Annulation Tower 31,35") == 1
    s = get(out)
    assert (s["Wood"], s["Stone"], len(s["Sites"]), s["Hero"]["Swing"]) == (12, 4, 3, 0)
    print("OK", label)
    return out


if __name__ == "__main__" and "--touches" in sys.argv:
    if pack is None:
        raise ValueError("Il faut indiquer le paquet à vérifier avant --touches.")
    stamp = hashlib.sha256(pack.read_bytes()).hexdigest()
    folder = WORK / "validation" / series
    folder.mkdir(parents=True, exist_ok=True)
    names = []
    for controller in (False, True):
        out = shortcuts(controller)
        assert json.loads((out / "mesure.json").read_text())["sha256"] == stamp
        names.append(out.name)
    (folder / "touches.json").write_text(json.dumps({"sha256": stamp, "runs": names}, indent=2) + "\n")
elif __name__ == "__main__":
    results = {}
    for args in [("plan-tour", False), ("plan-maison", True), ("plan-libre", False, True)]:
        results[args[0]] = layout(*args)
        print("OK", args[0])
    results["plan-clic"] = clicks()
    print("OK", "plan-clic")
    if pack:
        stamp = hashlib.sha256(pack.read_bytes()).hexdigest()
        for out in results.values():
            assert json.loads((out / "mesure.json").read_text())["sha256"] == stamp
        folder = WORK / "validation" / series
        folder.mkdir(parents=True, exist_ok=True)
        (folder / "departs.json").write_text(
            json.dumps({"sha256": stamp, "runs": list(results)}, indent=2) + "\n"
        )
