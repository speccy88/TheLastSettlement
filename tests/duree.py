"""Rejoue les cinq nuits à cadence réelle si --live est présent. Aucun saut d'horloge."""

import argparse
import json
import re
from pathlib import Path

from native import WORK
from parcours import Pad, get


def report(out, first_log=""):
    log = first_log + (out / "profile/Mods/mods.log").read_text()
    s = get(out)
    print("Chronique •", s["Tick"], "pas •", round(s["Tick"] / 30, 2), "secondes dans la vallée")
    for line in log.splitlines():
        if "Aube N" in line:
            print(line)
    rows = re.findall(
        r" • N(\d+) (Day|Dusk|Night) t=\d+ Valley .*? • (\d+) dessins en ([0-9.]+)s",
        log.replace(",", "."),
    )
    rows = [
        (int(day), phase, int(draw), float(secs)) for day, phase, draw, secs in rows if int(draw) > 5
    ]
    if rows:
        for phase in ["Day", "Dusk", "Night", "Total"]:
            group = [r for r in rows if phase == "Total" or r[1] == phase]
            seconds = sum(x[3] for x in group)
            count = sum(x[2] for x in group)
            if seconds:
                print(
                    phase,
                    len(group),
                    "séries",
                    count,
                    "dessins",
                    round(seconds, 3),
                    "s",
                    round(count / seconds, 2),
                    "i/s",
                )
    assert s["Day"] == 5 and s["Result"] == 3 and s["BossSlain"] and s["Sites"][2]["Hp"] > 0
    assert s["TotalKills"] == 33 and "0 substitutions" in log and log.count("Aube N") == 5
    assert 33_000 < s["Tick"] < 40_000


if __name__ == "__main__":
    parser = argparse.ArgumentParser()
    parser.add_argument("name")
    parser.add_argument("pack", type=Path, nargs="?")
    parser.add_argument("--live", action="store_true")
    parser.add_argument("--audio", action="store_true", help="Activer les sons du mod et les boucles.")
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument(
        "--pause-jour4", action="store_true", help="Arrêter à dix secondes du quatrième crépuscule."
    )
    mode.add_argument("--reprendre", help="Dossier de la première étape dans .triforge/runs.")
    args = parser.parse_args()
    name = args.name
    pack = args.pack
    p = Pad()
    p.opening()
    p.shot(2400)
    p.f = 4900
    p.job(2, 4)
    p.shot(5310)
    # Les bilans restent ouverts environ trois secondes à la fin du combat.
    starts = [0, 14760, 28980, 44120, 58160, 72840]
    for day, base in enumerate(starts[:-1]):
        if day:
            p.f = base
            p.press(p.A)
        p.f = base + 10300
        if day == 4:
            p.press(p.B, 3500, 0)
            p.press(p.B | p.Down, 46, 0)
        p.press(p.B, starts[day + 1] - p.f - 60)
        p.shot(base + 11850)
        p.shot(base + 13450)
        p.shot(starts[day + 1] - 30)
    first_log = ""
    if args.pause_jour4:
        stop = starts[3] + 4200 * 2
        # La capture peut être décalée d'une mise à jour. Geler le conseil avant de fermer
        # stabilise la fraction de pas, même si deux mises à jour précèdent un dessin.
        p.keys = [cmd for cmd in p.keys if int(cmd.split("-", 1)[0]) < stop]
        p.f = stop + 1
        p.press(p.Start)
        p.shots = {frame for frame in p.shots if frame <= stop} | {stop + 60}
    if args.reprendre:
        if not re.fullmatch("[A-Za-z0-9_-]+", args.reprendre):
            raise ValueError(args.reprendre)
        prior = WORK / "runs" / args.reprendre
        first_log = (prior / "profile/Mods/mods.log").read_text()
        data = json.loads((prior / "profile/saves/mods/TheLastSettlement/file1.json").read_text())
        s = data["vallée"]
        assert 2 <= s["Day"] <= 5 and s["Result"] == 0 and data["phase"] in (0, 5)
        # Dès J2, il n’y a plus de roue ou de fiche pendant la journée. L’heure et
        # la fraction de pas donnent donc le dernier numéro de trame traité.
        last = starts[s["Day"] - 1] + s["Clock"] * 2 + data["phase"] // 5 - 1
        # Première trame active à la reprise de cet emplacement en mode direct.
        delta = last - 80
        adjusted = []
        for interval in p.keys:
            lo, hi, mask = map(int, re.split("[-:]", interval))
            if hi > last:
                adjusted.append(f"{max(81,lo-delta)}-{hi-delta}:{mask}")
        p.keys = adjusted
        p.shots = {frame - delta for frame in p.shots if frame > last} | {280}
    out = p.run(name, pack=pack, timeout=2100, live=args.live, previous=args.reprendre, audio=args.audio)
    if args.pause_jour4:
        s = get(out)
        assert s["Day"] == 4 and s["Clock"] == 4200 and s["Tick"] == 25712
        print("Sauvegarde du quatrième jour •", s["Tick"], "pas")
    else:
        if first_log:
            before = re.findall(r"État écrit ([A-F0-9]+:\d+)", first_log)[-1]
            after = re.findall(r"État lu ([A-F0-9]+:\d+)", (out / "profile/Mods/mods.log").read_text())[
                0
            ]
            assert before == after
        report(out, first_log)
