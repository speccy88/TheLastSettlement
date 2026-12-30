"""Agréger les essais conservés localement sans copier de capture, profil ou état de jeu."""

import argparse
import hashlib
import json
import re
from pathlib import Path

from native import ROOT, WORK
from parcours import get

parser = argparse.ArgumentParser()
parser.add_argument("serie", help="Préfixe utilisé par verifier.py")
parser.add_argument("--bis", help="Préfixe facultatif du second essai de performance.py")
parser.add_argument("--reprise", help="Deuxième étape si la partie chronométrée a été relancée.")
parser.add_argument("--chrono", help="Nom du parcours de duree.py --live")
parser.add_argument("--pack", type=Path, default=ROOT / "dist/TheLastSettlement-1.0.0.tfmod")
parser.add_argument("--sortie", type=Path, help="Fichier JSON de destination, stdout par défaut")
args = parser.parse_args()
if not __debug__ or any(
    not re.fullmatch("[A-Za-z0-9_-]+", n)
    for n in (args.serie, args.chrono, args.bis, args.reprise)
    if n
):
    raise ValueError("Indiquer des noms de parcours simples, sans option -O")
report = json.loads((WORK / "validation" / args.serie / "bilan.json").read_text())
checks = report["checks"]
assert len(checks) == 28 and all(checks.values()), "Série native incomplète"
expected = hashlib.sha256(args.pack.read_bytes()).hexdigest()
assert report["sha256"] == expected, "Les essais ne correspondent pas au paquet fourni"
report["commandes"] = "Entrées automatisées de Triforge"
prefix = args.serie + "-"
runs = {}


def read(name):
    folder = WORK / "runs" / name
    m = json.loads((folder / "mesure.json").read_text())
    log = (folder / "profile/Mods/mods.log").read_text()
    assert m["code"] == 0 and m["sha256"] == expected
    assert "0 substitutions" in log and "Exception" not in log
    assert (
        hashlib.sha256((folder / "profile/Mods" / args.pack.name).read_bytes()).hexdigest() == expected
    )
    return m, log


for check in list(checks) + ["jour", "milieu", "nuit"]:
    if check != "cadence":
        runs[check] = read(prefix + check)

first = runs["cinq"][1]
report["triforge"] = re.search(r"\[START\] Triforge ([0-9.]+)", first).group(1)
api, count = re.search(r"Triforge API ([0-9.]+) • (\d+) motifs", first).groups()
report.update(api=api, motifs=int(count), substitutions=0)
for state in ("Solid", "Floor"):
    assert all(f"Collision {i},37 • " + "/".join([state] * 4) in first for i in range(26, 32))
report["collisions"] = {"sections": 6, "sous_tuiles_par_section": 4, "états": ["Solid", "Floor"]}
report["parties"] = {}


def summarize(name, log):
    s = get(WORK / "runs" / name)
    rows = re.findall(r"Aube N(\d+) (\w+), foyer (\d+), éliminés (\d+)", log)
    assert [int(d) for d, *_ in rows] == list(range(1, s["Day"] + 1))
    assert sum(int(row[3]) for row in rows) == s["TotalKills"]
    assert s["Sites"][2]["Hp"] == int(rows[-1][2]) > 0
    assert s["Result"] == {5: 3, 30: 4}[s["Day"]]
    return {
        "dernierJour": s["Day"],
        "victoire": rows[-1][1],
        "pas": s["Tick"],
        "secondesSimulation": round(s["Tick"] / 30, 3),
        "foyerAprèsChaqueSiège": [int(r[2]) for r in rows],
        "éliminations": s["TotalKills"],
        "convois": s["Convoys"],
        "bonusMoulin": s["Milled"],
        "épéeTrempée": s["Tempered"],
        "outilsAffûtés": s["Blades"],
        "planBastion": s["KeepPlan"],
        "sourceFermée": s["Sealed"],
        "sceaux": bin(s["Seals"]).count("1"),
    }


for name, prior in [("cinq", None), ("habitation", "house"), ("campagne", None), ("artisanat", "cinq")]:
    log = (runs[prior][1] if prior else "") + runs[name][1]
    report["parties"][name] = summarize(prefix + name, log)


def sample(log):
    matches = re.findall(
        r" • N(\d+) (Day|Dusk|Night) t=\d+ \w+ .*? • (\d+) dessins en ([0-9.]+)s • calcul ([0-9.]+)ms • dessin ([0-9.]+)ms",
        log.replace(",", "."),
    )
    return [
        (phase, int(draws), float(seconds), float(calc), float(draw))
        for _, phase, draws, seconds, calc, draw in matches
    ]


def measurement(rows):
    elapsed = sum(r[2] for r in rows)
    draws = sum(r[1] for r in rows)
    assert draws > 0 and elapsed > 0
    return {
        "séries": len(rows),
        "secondes": round(elapsed, 3),
        "dessins": draws,
        "dessinsParSeconde": round(draws / elapsed, 2),
        "calculMoyenMs": round(sum(r[3] for r in rows) / len(rows), 3),
        "dessinMoyenMs": round(sum(r[4] * r[1] for r in rows) / draws, 3),
    }


def two_phases(source):
    summary = {}
    for phase in ["jour", "nuit"]:
        m, log = source[phase]
        assert not m["fast"] and not m["sound"] and m["display"]["resolution"] == "1280x720"
        rows = sample(log)
        assert len(rows) >= 5
        summary[phase] = measurement(rows[1:5])
    return summary


report["cadence"] = two_phases(runs)
if args.bis:
    report["secondeMesure"] = two_phases({phase: read(args.bis + phase) for phase in ("jour", "nuit")})

if args.chrono:
    m, log = read(args.chrono)
    assert not m["fast"]

    def fingerprint(text, kind):
        return re.findall("État " + kind + r" ([A-F0-9]+:\d+)", text)

    durations = [m["seconds"]]
    windows = [measurement(sample(log))]
    if args.reprise:
        resumed, second = read(args.reprise)
        assert (
            not resumed["fast"]
            and resumed["display"] == m["display"]
            and resumed["sound"] == m["sound"]
        )
        assert fingerprint(log, "écrit")[-1] == fingerprint(second, "lu")[0]
        durations.append(resumed["seconds"])
        windows.append(measurement(sample(second)))
        log += second
    live = summarize(args.reprise or args.chrono, log)
    assert fingerprint(log, "écrit")[-1] == fingerprint(first, "écrit")[-1]
    assert live == report["parties"]["cinq"], "Les parcours court et chronométré divergent"
    rows = sample(log)
    assert len(rows) > 225
    report["tempsRéel"] = {
        "secondesParProcessus": durations,
        "secondesCumulées": round(sum(durations), 3),
        "renduParProcessus": windows,
        "sériesSous35": sum(r[1] / r[2] < 35 for r in rows),
        "sériesAuMoins58": sum(r[1] / r[2] >= 58 for r in rows),
        "étatFinalIdentique": True,
        "son": m["sound"],
        "résolution": m["display"]["resolution"],
        "mêmeBilanQueCinq": True,
        "complet": measurement(rows),
        **{
            phase: measurement([r for r in rows if r[0] == phase]) for phase in ["Day", "Dusk", "Night"]
        },
    }

screen = WORK / "validation" / args.serie / "affichage.json"
if screen.is_file():
    group = json.loads(screen.read_text())
    assert set(group) == set("ABCD")
    stamps = set()
    for key, data in group.items():
        info, text = read(prefix + "affichage" + key)
        assert not info["fast"] and "Écran Pause" in text
        measured = measurement(sample(text)[1:5])
        assert measured["dessinsParSeconde"] == data["dessinsParSeconde"]
        assert all(info["display"][field] == v for field, v in data["consigne"].items())
        stamps.add(re.findall(r"État écrit ([A-F0-9]+:\d+)", text)[-1])
    assert len(stamps) == 1
    report["affichage"] = group

output = json.dumps(report, indent=2, ensure_ascii=False)
if args.sortie:
    args.sortie.write_text(output + "\n")
else:
    print(output)
