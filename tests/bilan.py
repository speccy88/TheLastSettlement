"""Agréger les essais conservés localement sans copier de capture, profil ou état de jeu."""

import argparse
import hashlib
import json
import re
import subprocess
import sys
import xml.etree.ElementTree as ET
from pathlib import Path
from zipfile import ZipFile

from native import ROOT, WORK
from parcours import get

parser = argparse.ArgumentParser()
parser.add_argument("serie", help="Préfixe utilisé par verifier.py")
parser.add_argument("--bis", help="Préfixe facultatif du second essai de performance.py")
parser.add_argument("--reprise", help="Deuxième étape si la partie chronométrée a été relancée.")
parser.add_argument("--chrono", help="Nom du parcours de duree.py --live")
parser.add_argument(
    "--manette", nargs=2, metavar=("PARTIE", "RELECTURE"),
    help="Deux parcours de premiere.py depuis le titre, en temps réel puis en accéléré"
)
parser.add_argument(
    "--comparer", help="Autre série complète exécutée avec une deuxième version de Triforge"
)
parser.add_argument("--pack", type=Path, default=ROOT / "dist/TheLastSettlement-1.1.0.tfmod")
parser.add_argument("--sortie", type=Path, help="Fichier JSON de destination, stdout par défaut")
args = parser.parse_args()
if not __debug__ or any(
    not re.fullmatch("[A-Za-z0-9_-]+", n)
    for n in (args.serie, args.chrono, args.bis, args.reprise, args.comparer)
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
versions_seen = set()


def read(name):
    folder = WORK / "runs" / name
    m = json.loads((folder / "mesure.json").read_text())
    log = (folder / "profile/Mods/mods.log").read_text()
    assert m["code"] == 0 and m["sha256"] == expected
    versions_seen.add(re.search(r"\[START\] Triforge ([0-9.]+)", log).group(1))
    assert "0 substitutions" in log and "Exception" not in log
    assert (
        hashlib.sha256((folder / "profile/Mods" / args.pack.name).read_bytes()).hexdigest() == expected
    )
    return m, log


for check in list(checks) + ["jour", "milieu", "nuit"]:
    if check != "cadence":
        runs[check] = read(prefix + check)

validation = WORK / "validation" / args.serie
if (validation / "confort.json").is_file():
    result = json.loads((validation / "confort.json").read_text())
    assert result["sha256"] == expected
    labels = [
        "langue",
        "retour",
        "annuler",
        "poste",
        "rive",
        "defaite2",
        "reessai2",
        "manette",
        "souris",
    ]
    assert result["runs"] == labels
    for label in labels:
        info, log = read(prefix + label)
        assert info["fast"] == (label not in ["manette", "souris"])
        if label in ["manette", "souris"]:
            assert (
                re.findall(r"Planification True • (\d+)", log)
                == re.findall(r"Planification False • (\d+)", log)
                != []
            )
    report["confort"] = {label: True for label in labels}


def check_guides(section, state):
    """Comparer les deux cartes rédigées pour les joueurs aux constructions du moteur."""
    kinds = [
        "Wall",
        "Gate",
        "Tower",
        "House",
        "Farm",
        "Bridge",
        "Hall",
        "Store",
        "Fire",
    ]
    prices = json.loads((ROOT / "Content/equilibre.json").read_text())["Buildings"]
    sites = [(kinds[b["Kind"]], b["Tile"]) for b in state["Sites"]]
    assert all(b["Done"] for b in state["Sites"])
    for sheet in ("first-night.svg", "premier-soir.svg"):
        svg = ET.parse(ROOT / "Guides" / sheet)
        plan = svg.find(f".//*[@id='{section}']")
        common = svg.find(".//*[@id='village']")
        pieces = [p for group in (common, plan) for p in group if p.get("data-kind")]
        assert [(p.get("data-kind"), int(p.get("data-tile"))) for p in pieces] == sites
        for (kind, tile), piece in zip(sites, pieces):
            rules = prices[kind]
            assert piece.get("{http://www.w3.org/1999/xlink}href") == "#" + kind
            x = tile % 64 - (rules["Width"] - 1) // 2
            y = tile // 64 + 1 - rules["Height"]
            assert int(piece.get("x")) == (x - 21) * 24
            assert int(piece.get("y")) == (y - 29) * 24
        for material in ("Wood", "Stone"):
            assert int(plan.get("data-" + material.lower())) == sum(
                prices[kind][material] for kind, _ in sites[3:]
            )


if (validation / "departs.json").is_file():
    layouts = json.loads((validation / "departs.json").read_text())
    assert layouts["sha256"] == expected
    assert layouts["runs"] == ["plan-tour", "plan-maison", "plan-libre", "plan-clic"]
    report["plans"] = {}
    for label in layouts["runs"]:
        info, log = read(prefix + label)
        assert "Écran Layout" in log and info["fast"] == (label != "plan-clic")
        state = get(WORK / "runs" / (prefix + label))
        count = len(state["Sites"]) - 3
        assert count == {"plan-tour": 7, "plan-maison": 2, "plan-libre": 0, "plan-clic": 2}[label]
        assert ("Passage Silas" in log) == (label == "plan-tour")
        assert log.count("Annulation ") == int(count > 0)
        report["plans"][label] = {
            "ordres": count,
            "ouvragesTerminés": sum(b["Done"] for b in state["Sites"][3:]),
        }
        if label in ("plan-tour", "plan-maison"):
            check_guides("tower" if label == "plan-tour" else "house", state)
            report["plans"][label]["cartesConformes"] = ["fr", "en"]

if (validation / "touches.json").is_file():
    keys = json.loads((validation / "touches.json").read_text())
    assert keys["sha256"] == expected
    assert keys["runs"] == [prefix + "plan-clavier", prefix + "plan-manette"]
    for name in keys["runs"]:
        info, log = read(name)
        assert not info["fast"] and "Écran Layout" in log
        assert log.count("Plan Tower 31,35") == log.count("Annulation Tower 31,35") == 1
    report["raccourcisPlans"] = {"clavier": True, "manette": True}

if (validation / "versions.json").is_file():
    migration = json.loads((validation / "versions.json").read_text())
    assert migration["sha256"] == expected and migration["original"] != expected
    assert set(migration["tests"]) == {"milieu", "cinq", "campagne"}
    for label, case in migration["tests"].items():
        name = prefix + "ancien-" + label
        info, log = read(name)
        assert "Preferences EN" in log and "reprise" in log
        state = get(WORK / "runs" / name)
        assert case["jourAprès"] == state["Day"]
        assert case["étatReprisIdentique"] and case["ancienneSauvegardeIntacte"]
    report["migration"] = {
        "sha256Original": migration["original"],
        **migration["tests"],
    }

if (validation / "duel.json").is_file():
    duel = json.loads((validation / "duel.json").read_text())
    assert duel["sha256"] == expected and set(duel["cases"]) == {
        "expose",
        "garde",
        "parade",
    }
    origin = get(WORK / "runs" / (prefix + "wavesave"))
    for label, stats in duel["cases"].items():
        info, log = read(prefix + label)
        before = re.findall(r"État écrit ([A-F0-9]+:\d+)", runs["wavesave"][1])[-1]
        assert re.search(r"État lu ([A-F0-9]+:\d+)", log).group(1) == before
        state = get(WORK / "runs" / (prefix + label))
        assert stats["vie"] == state["Hero"]["Hp"]
        assert stats["riposteMortelle"] == (state["TotalKills"] == origin["TotalKills"] + 1)
    report["duel"] = duel["cases"]

if (validation / "ambiance.json").is_file():
    sound = json.loads((validation / "ambiance.json").read_text())
    assert sound["sha256"] == expected
    loops = sound["loops"]
    assert set(loops) == {"riviere", "galerie", "assaut1", "assaut5"}
    for label, names in loops.items():
        info, log = read(prefix + label)
        assert info["sound"] and sorted(set(re.findall(r"Boucle (\w+) • True", log))) == names
        assert not re.search(r"(Boucle|Effet) indisponible|Boucle \w+ • False", log)
    assert set().union(*loops.values()) == {f.stem for f in (ROOT / "Content/sons").glob("*.ogg")}
    levels = []
    for i, pair in [(1, [0, 1]), (2, [2, 1])]:
        name = prefix + "sons" + str(i)
        info, log = read(name)
        s = get(WORK / "runs" / name)
        assert info["sound"] and "Écran Options" in log and [s["Effects"], s["Alarms"]] == pair
        levels.append(pair)
    report["audio"] = {"boucles": loops, "actionsEtAlertes": levels}

first = runs["cinq"][1]
report["triforge"] = re.search(r"\[START\] Triforge ([0-9.]+)", first).group(1)
api = re.search(r"\[loader\] Modding API ([0-9.]+)", first).group(1)
count = re.search(r"Triforge API [0-9.]+ • (\d+) motifs", first).group(1)
with ZipFile(args.pack) as archive:
    built_api = json.loads(archive.read("mod.json"))["api"]
report.update(api=api, apiDuPaquet=built_api, motifs=int(count), substitutions=0)
for state in ("Solid", "Floor"):
    assert all(f"Collision {i},37 • " + "/".join([state] * 4) in first for i in range(26, 32))
report["collisions"] = {
    "sections": 6,
    "sous_tuiles_par_section": 4,
    "états": ["Solid", "Floor"],
}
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


for name, prior in [
    ("cinq", None),
    ("habitation", "house"),
    ("campagne", None),
    ("artisanat", "cinq"),
]:
    log = (runs[prior][1] if prior else "") + runs[name][1]
    report["parties"][name] = summarize(prefix + name, log)

if (validation / "guides.json").is_file():
    guides = json.loads((validation / "guides.json").read_text())
    assert guides["sha256"] == expected
    assert guides["runs"] == [prefix + "guide-tour", prefix + "guide-maison"]
    for name in guides["runs"]:
        info, log = read(name)
        assert info["sound"] and info["fast"] and "reprise" in log
        assert ("Preferences EN" if name.endswith("-tour") else "Preferences FR") in log
        original = read(name.replace(prefix + "guide-", prefix + "plan-", 1))[1]
        assert re.findall(r"État écrit (\S+)", original)[-1] == re.findall(r"État lu (\S+)", log)[0]
        outcome = summarize(name, log)
        assert outcome["dernierJour"] == 5 and outcome["éliminations"] == 33
        report["parties"][name[len(prefix) :]] = outcome

if (WORK / "runs" / (prefix + "campaign-en")).is_dir():
    name = prefix + "campaign-en"
    info, log = read(name)
    assert "Preferences EN" in log and "Language FR" not in log
    assert summarize(name, log) == report["parties"]["campagne"]

    def gameplay(name):
        # Ignore only the language and text of a transient on-screen message.
        data = json.loads(
            (WORK / "runs" / name / "profile/saves/mods/TheLastSettlement/file1.json").read_text()
        )
        for key in ("vallée", "aube"):
            for field in ("Hint", "HintEnglish"):
                data[key].pop(field, None)
        return data

    assert gameplay(name) == gameplay(prefix + "campagne")
    report["campagneBilingue"] = {"jours": 30, "étatHorsTexteIdentique": True}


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
            not resumed["fast"] and resumed["display"] == m["display"] and resumed["sound"] == m["sound"]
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
        **{phase: measurement([r for r in rows if r[0] == phase]) for phase in ["Day", "Dusk", "Night"]},
    }

    # Même chronologie de commandes sur trois parcours. Comparer chaque
    # écriture (y compris la fraction de pas), au lieu du seul score final.
    timeline = [prefix + stage for stage in ("fast", "pause4", "suite4")]
    if not args.reprise and all((WORK / "runs" / name / "mesure.json").exists() for name in timeline):
        records = [read(name) for name in timeline]
        assert all(meta["fast"] for meta, _ in records)
        quick, interrupted, restored = (entry for _, entry in records)
        checkpoints = fingerprint(quick, "écrit")
        left, right = (fingerprint(entry, "écrit") for entry in (interrupted, restored))
        assert fingerprint(quick, "lu") == fingerprint(log, "lu") == fingerprint(interrupted, "lu")
        assert fingerprint(restored, "lu") == left[-1:]
        assert checkpoints == fingerprint(log, "écrit") == left[:-1] + right
        assert len(checkpoints) > 100
        report["tempsRéel"]["écrituresIdentiques"] = len(checkpoints)
        report["tempsRéel"]["pasDeRepriseJour4"] = get(WORK / "runs" / timeline[1])["Tick"]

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

assert versions_seen == {report["triforge"]}, "Plusieurs versions de Triforge dans une même série"
if args.comparer:
    # Chaque série doit pouvoir être reproduite et vérifiée séparément.
    other = json.loads(
        subprocess.check_output(
            [sys.executable, "-B", __file__, args.comparer, "--pack", args.pack], text=True
        )
    )
    assert other["triforge"] != report["triforge"]
    fields = [
        "sha256",
        "checks",
        "parties",
        "confort",
        "plans",
        "raccourcisPlans",
        "migration",
        "audio",
        "duel",
        "collisions",
        "campagneBilingue",
        "motifs",
        "substitutions",
    ]
    for key in fields:
        assert other[key] == report[key], key

    def full_save(series, game):
        folder = WORK / "runs" / (series + "-" + game)
        return json.loads((folder / "profile/saves/mods/TheLastSettlement/file1.json").read_text())

    games = [*report["parties"], "campaign-en"]
    for game in games:
        assert full_save(args.serie, game) == full_save(args.comparer, game), game
    report["autreMoteur"] = {
        "triforge": other["triforge"],
        "api": other["api"],
        "scénarios": len(other["checks"]),
        "contrôlesIdentiques": fields,
        "sauvegardesIdentiques": games,
        "cadence": other["cadence"],
    }

if args.manette:
    from premiere import compare

    report["depuisLeTitre"] = compare(args.pack, *args.manette)

output = json.dumps(report, indent=2, ensure_ascii=False)
if args.sortie:
    args.sortie.write_text(output + "\n")
else:
    print(output)
