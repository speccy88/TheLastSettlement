"""Du titre français au sixième jour en anglais avec une manette virtuelle et le son."""

import argparse
import hashlib
import json
import re
from pathlib import Path

from native import WORK, run
from parcours import Pad


# Boutons physiques d'une manette Xbox. Le moteur traduit ensuite chaque entrée.
# Aucune sélection de langue, de partie ou de fichier par argument de lancement.
def actions():
    frames = []

    def hold(frame, key, length=6):
        assert not frames or frames[-1][1] < frame
        frames.append((frame, frame + length - 1, key))

    hold(42, "DPadRight")
    hold(67, "Start")
    hold(204, "B")
    hold(496, "RightShoulder")
    hold(506, "Y")
    hold(560, "B")
    # Trois premières commandes, passage de Silas, quatre confirmations et reprise.
    for t in (682, 728, 774, 820, 982, 1028, 1074, 1120, 1166):
        hold(t, "B")
    # Le héros approche la tour, demande un garde et choisit Silas.
    hold(2830, "DPadRight", 24)
    hold(2870, "B")
    hold(2930, "B")
    hold(2980, "DPadDown")
    hold(3010, "DPadDown")
    hold(3040, "B")
    hold(3110, "DPadLeft", 24)
    shots = [
        35,
        56,
        169,
        465,
        504,
        550,
        631,
        716,
        836,
        966,
        1150,
        1240,
        2860,
        2910,
        2963,
        3034,
        3075,
        5160,
    ]
    # Les bilans attendent quelques secondes. Reprendre avec B, défendre avec A.
    starts = (0, 16400, 30620, 45760, 59800, 74500)
    for day, base in enumerate(starts[:-1]):
        if day:
            hold(base, "B")
        attack = base + (10300 if day else 11500)
        limit = starts[day + 1]
        if day == 4:
            hold(attack, "A", 3500)
            hold(attack + 3500, "DPadDown", 46)
            attack += 3546
        hold(attack, "A", limit - attack - 90)
        shots.extend([base + (11100 if not day else 10000), limit - 1600, limit - 50])
    hold(starts[-1], "B")
    # Le conseil arrête l'horloge. L'heure de sauvegarde est ainsi indépendante
    # de la dernière présentation de l'image et de la fermeture du moteur.
    hold(starts[-1] + 150, "Start")
    shots.append(starts[-1] + 114)
    shots.append(starts[-1] + 245)
    return frames, shots


def pressed(log):
    return [(int(n), button) for n, button in re.findall(r"Entrée F(\d+) (\w+) ", log)]


def align(frames, controls, events):
    """Rejouer les pressions observées. Les relâchements restent aux instants prévus."""
    # Les trois premiers gestes appartiennent au titre et au choix du fichier.
    # Le journal des entrées commence à l'ouverture de la vallée.
    aligned = frames[:3]
    assert len(events) == len(frames) - len(aligned)
    for (start, end, key), (received, button) in zip(frames[3:], events):
        assert button in vars(Pad) and controls[key] == getattr(Pad, button), (
            key,
            button,
        )
        assert start <= received <= end, (key, start, received, end)
        aligned.append((received, end, key))
    return aligned


def journey(name, pack, live, reference=None, *, play):
    assert re.fullmatch("[A-Za-z0-9_-]+", name)
    frames, shots = actions()
    # En accéléré, le moteur lit les états internes par TF_HOLD. En temps
    # réel, le pilote virtuel passe par les boutons de la manette Xbox.
    controls = {
        "DPadRight": Pad.Right,
        "DPadLeft": Pad.Left,
        "DPadDown": Pad.Down,
        "Start": Pad.Start,
        "A": Pad.B,
        "B": Pad.A,
        "Y": Pad.X,
        "RightShoulder": Pad.R,
    }
    # Une capture peut retarder la lecture d'un bouton de quelques images.
    # Reprendre les numéros de trames du journal du moteur. La nouvelle
    # colonie se crée au titre, sans lire la sauvegarde comme état initial.
    if reference:
        assert not live and re.fullmatch("[A-Za-z0-9_-]+", reference)
        other = WORK / "runs" / reference
        earlier = json.loads((other / "mesure.json").read_text())
        assert earlier["code"] == 0 and earlier["sound"] and not earlier["fast"]
        assert earlier["sha256"] == hashlib.sha256(pack.read_bytes()).hexdigest()
        other_log = (other / "profile/Mods/mods.log").read_text()
        frames = align(frames, controls, pressed(other_log))
    pad = f"0:1-{shots[-1]+3}:None" + "".join(f";0:{a}-{b}:{k}" for a, b, k in frames)
    held = ";".join(f"{a}-{b}:{controls[k]}" for a, b, k in frames)
    out = WORK / "runs" / name
    if play:
        run(
            name,
            pack=pack,
            title=True,
            live=live,
            audio=True,
            shots=";".join(map(str, shots)),
            pad=pad if live else "",
            extra=[] if live else ["--TF_HOLD=" + held],
            timeout=1950 if live else 180,
        )
    args = json.loads((out / "args.json").read_text())
    assert ("--TF_FAST=1" in args) != live
    assert not any(
        a.startswith(("--TLS_DIRECT", "--TLS_LANG", "--TF_NOAUDIO")) for a in args
    )
    assert ("--TF_PAD=" + pad if live else "--TF_HOLD=" + held) in args
    assert all((out / f"shot_{n}.png").is_file() for n in shots)
    results = json.loads((out / "mesure.json").read_text())
    assert results["code"] == 0 and results["sound"] and results["fast"] != live
    assert results["sha256"] == hashlib.sha256(pack.read_bytes()).hexdigest()
    assert (out / "profile/Mods" / pack.name).read_bytes() == pack.read_bytes()
    log = (out / "profile/Mods/mods.log").read_text()
    received = align(frames, controls, pressed(log))
    assert live or received == frames
    assert "Preferences FR" in log and "Language FR" not in log
    assert "Language EN" in log and "Colonie choisie • emplacement 1" in log
    assert "Écran Layout" in log and "Passage Silas" in log and "Écran Post" in log
    assert log.count("Plan Wall ") == 6 and log.count("Plan Tower ") == 1
    assert "0 substitutions" in log and "Watchtower • Construction complete" in log
    assert all(
        f"Boucle {s} • True" in log
        for s in ("saule", "braises", "bosquet", "veille", "remparts", "siege")
    )
    assert not re.search(
        r"(Boucle|Effet) indisponible|Boucle \w+ • False|Exception", log
    )
    dawns = re.findall(r"Aube N(\d+) (\w+), foyer (\d+), éliminés (\d+)", log)
    assert [row[1] for row in dawns] == ["Morning"] * 4 + ["Five"], dawns
    state = Path("profile/saves/mods/TheLastSettlement/file1.json")
    final = json.loads((out / state).read_text())
    data = final["vallée"]
    assert (data["Day"], data["Result"], data["TotalKills"]) == (6, 0, 33)
    assert "Silas • Heading to the tower" in log
    assert log.count("Écran Pause") == 1
    assert data["Sites"][2]["Hp"] == int(dawns[-1][2]) > 0
    stamps = re.findall(r"État écrit (\S+)", log)
    if reference:
        assert pressed(log) == pressed(other_log)
        before = re.findall(r"État écrit (\S+)", other_log)
        assert stamps == before and final == json.loads((other / state).read_text())
    if play:
        if reference:
            print("États identiques à la référence.")
        print(
            results["seconds"], "s,", len(stamps), "écritures,", len(shots), "captures"
        )
        print("Foyer à chaque aube", *[d[2] for d in dawns])
        mode = "manette virtuelle" if live else "entrées accélérées"
        print(f"OK • Jour 6 en anglais depuis le titre, avec le son • {mode}")
    return {
        "triforge": re.search(r"\[START\] Triforge ([0-9.]+)", log).group(1),
        "secondes": results["seconds"],
        "son": results["sound"],
        "langueAuTitre": "fr",
        "langueChoisie": "en",
        "pressionsDansLeVal": len(pressed(log)),
        "jourAprèsLaVictoire": data["Day"],
        "éliminations": data["TotalKills"],
        "foyerAprèsChaqueSiège": [int(row[2]) for row in dawns],
        "écritures": len(stamps),
    }


def compare(pack, original, replay):
    result = journey(original, pack, True, play=False)
    again = journey(replay, pack, False, original, play=False)
    assert all(v == again[k] for k, v in result.items() if k != "secondes")
    return {
        **result,
        "écrituresIdentiquesEnRelecture": True,
        "étatFinalIdentique": True,
    }


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("name")
    parser.add_argument("pack", type=Path)
    mode = parser.add_mutually_exclusive_group()
    mode.add_argument(
        "--live", action="store_true", help="Vitesse normale, environ 21 minutes"
    )
    mode.add_argument(
        "--reference",
        help="Rejouer une partie --live en accéléré et comparer les sauvegardes",
    )
    options = parser.parse_args()
    if not __debug__:
        parser.error("Conserver les assertions Python actives.")
    journey(
        options.name,
        options.pack.resolve(strict=True),
        options.live,
        options.reference,
        play=True,
    )
