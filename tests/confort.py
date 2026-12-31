"""Parcours de la version bilingue dans le vrai moteur, sans édition des sauvegardes."""

import hashlib
import json
import re
import sys
from pathlib import Path

from native import WORK, run
from parcours import Pad, siege

prefix = sys.argv[1]
pack = Path(sys.argv[2]).resolve(strict=True)
if not __debug__ or not re.fullmatch("[A-Za-z0-9_-]+", prefix):
    raise ValueError(prefix)
checksum = hashlib.sha256(pack.read_bytes()).hexdigest()
cases = []


def record(label, p, previous=None, **opts):
    p.shot()
    out = p.run(
        prefix + "-" + label, pack=pack, previous=prefix + "-" + previous if previous else None, **opts
    )
    return inspect(label, out)


def inspect(label, out):
    assert json.loads((out / "mesure.json").read_text())["sha256"] == checksum
    root = out / "profile"
    log = (root / "Mods/mods.log").read_text()
    assert "0 substitutions" in log and "Exception" not in log
    state = json.loads((root / "saves/mods/TheLastSettlement/file1.json").read_text())
    cases.append(label)
    return log, state


def choices(*buttons):
    for key in buttons:
        p.press(key)
    p.shot()


# Title in French, then choose English and use the council with the D-pad.
p = Pad()
p.f = 42
choices(p.Right)
p.f = 67
p.press(p.Start)
p.shot(169)
p.f = 204
p.press(p.A)
p.f = 515
p.shot()
choices(p.Start, *([p.Down] * 5), p.A)
choices(p.Down, p.Down, p.Down, p.A, p.Down, p.A, p.Down, p.Left, p.Down, p.Left, p.Left)
choices(p.B)
choices(p.B, p.X)
choices(p.Down, p.Down, p.A)
choices(p.A)
p.f += 90
log, meta = record("langue", p, title=True, wide=True)
assert "Language EN" in log and "Repère 1" in log and meta["repere"] == 1
assert re.findall(r"Écran (\w+)", log)[-6:] == ["Options", "Pause", "None", "Inventory", "Map", "None"]

# A different process, using only the normal files and Triforge preferences.
p = Pad()
p.shot()
choices(p.L)
choices(p.A)
choices(p.Start, p.Up)
p.press(p.A)
p.f += 115
p.shot()
p.press(p.Start)
p.f += 120
p.shot()
p.press(p.A)
p.f += 290
log, restored = record("retour", p, previous="langue", previous_settings=True)
assert "Preferences EN tips=False reduce=True music=1 ambience=0" in log
assert "Repère -1" in log and restored["repere"] == -1 and log.count("reprise • N1") >= 2
assert restored["vallée"]["Tick"] > meta["vallée"]["Tick"]

# Paused planning, two blueprints, two refunds and no accidental swing.
p = Pad()
choices(p.Start, p.Down, p.A)
choices(p.Up, p.A, p.A)
choices(p.Right, p.A)
choices(2)
choices(2, p.Start)
p.f += 50
log, meta = record("annuler", p)
s = meta["vallée"]
assert log.count("Annulation Wall") == 2 and s["Wood"] == 12 and len(s["Sites"]) == 3
assert s["Hero"]["Swing"] == 0 and s["Hero"]["Cool"] == 0

# Build the tower, then assign Silas at the tower itself, not through global roles.
p = Pad()
p.wheel(1, 0)
p.place(31, 35)
p.f = 2350
p.press(p.Right, 24)
p.shot()
choices(p.A)
choices(p.A)
choices(p.Down, p.Down, p.A)
p.f += 1800
log, meta = record("poste", p)
s = meta["vallée"]
tower = next(b for b in s["Sites"] if b["Kind"] == 2 and b["Done"])
silas = next(w for w in s["People"] if w["Name"] == "Silas")
assert "Écran Detail" in log and "Écran Post" in log
assert silas["Job"] == 4 and silas["AssignedTower"] == silas["Tower"] == tower["Id"]

# Stand on the bank. Checking the cost must not commit the whole stock.
p = Pad()
p.press(p.Right, 115)
p.shot()
choices(p.A)
choices(p.B, p.B)
log, meta = record("rive", p)
s = meta["vallée"]
assert "Écran Build" in log and s["Wood"] == 12 and len(s["Sites"]) == 3

# Win Night 1, leave the next raid undefended, close Triforge and retry Day 2.
p = Pad()
p.opening()
siege(p, 1)
p.f = 17000
p.press(p.A)
p.shot()
p.f = 36200
log, lost = record("defaite2", p)
assert lost["bilan"] == 2 and lost["jour"] == 2
assert lost["aube"]["Clock"] == 0 and lost["aube"]["Day"] == 2
p = Pad()
p.shot()
choices(p.A)
choices(p.B)
choices(p.A, p.Down, p.A)
p.f += 360
log, saved = record("reessai2", p, previous="defaite2")
assert saved["jour"] == 2 and saved["bilan"] == 0 and saved["aube"] == lost["aube"]
assert log.count("Écran Retry") == 2 and "reprise • N2" in log
assert 0 < saved["vallée"]["Clock"] < 300 and saved["braise"] > 0
assert saved["vallée"]["TotalKills"] == lost["aube"]["TotalKills"] == 4

# Both sticks have host-level shortcuts. The dedicated View button must freeze
# construction, and shield + RB must select a new object without opening a panel.
out = run(
    prefix + "-manette",
    pack=pack,
    live=True,
    extra=["--TLS_LANG=en"],
    shots="310;352;395;442;500;546;580;610;685;734;784;810;852;891",
    pad=(
        "0:1-901:None;0:334-343:RightShoulder;0:356-371:Back;0:405-416:B;"
        "0:452-461:B;0:503-513:X;0:556-567:A;0:589-597:Back;0:630-638:A;"
        "0:661-668:Back;0:702-710:Back;0:719-754:DPadLeft;0:762-773:DPadDown;"
        "0:791-803:X;0:804-817:X+RightShoulder;0:818-834:X;0:836-850:X+RightShoulder;0:851-862:X"
    ),
)
log, meta = inspect("manette", out)
times = re.findall(r"Planification (True|False) • (\d+)", log)
assert [b for b, _ in times] == ["True", "False"] * 2
assert times[0][1] == times[1][1] and times[2][1] == times[3][1]
assert "Annulation Wall" in log and meta["vallée"]["Wood"] == 12
assert set(re.findall(r"Sélection [12] • Resource (\d+)", log)) == {"2265", "2330"}
assert log.count("Écran Wheel") == 2

# Mouse only. Pause on the wheel, place a tower and resume with the top banner.
out = run(
    prefix + "-souris",
    pack=pack,
    live=True,
    shots="337;390;444;510;565;629;690",
    mouse=(
        "0:1000,600;302-320:80,685:L;350-370:748,640:L;406-413:875,354:L;"
        "453-460:742,416:L;538-546:672,43:L;598-608:80,685:L;646-658:523,640:L"
    ),
)
log, meta = inspect("souris", out)
times = re.findall(r"Planification (True|False) • (\d+)", log)
assert [b for b, _ in times] == ["True", "False"] and times[0][1] == times[1][1]
assert "Plan Tower 32,34" in log and meta["vallée"]["Wood"] == 6
assert re.findall(r"Écran (\w+)", log)[-2:] == ["Wheel", "None"]

folder = WORK / "validation" / prefix
folder.mkdir(exist_ok=True, parents=True)
(folder / "confort.json").write_text(json.dumps({"sha256": checksum, "runs": cases}, indent=2))
print("OK •", " ".join(cases))
