"""Scénarios d'interaction par les boutons de Triforge, indépendants du rendu."""

import re
import sys

from parcours import Pad, get

name = sys.argv[1]
prefix = sys.argv[2]
cfg = {"pack": sys.argv[3]} if len(sys.argv) > 3 else {}
p = Pad()
if name == "mine":
    p.press(p.Right, 25)
    p.press(p.Up, 296)
    p.shot()
    p.press(p.Left, 49)
    p.press(p.Up, 46)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Left, 25)
    p.press(p.Up, 98)
    p.press(p.Right, 25)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Up + p.B, 74, 0)
    p.shot()
    p.press(p.B, 220)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Right, 74)
    p.press(p.Down, 61)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Down, 25)
    p.press(p.Right, 15)
    p.shot()
    p.press(p.A)
    p.shot()
elif name == "bridge":
    p.wheel(-1, 1)
    p.shot()
    p.press(p.A)
    p.shot()
    p.shot(1200)
    p.shot(2800)
    p.f = 2880
    p.press(p.Right, 258)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Left, 258)
    p.shot()
    p.f += 540
    p.shot()
    p.press(p.Right, 96)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.A)
    p.shot()
    p.shot(p.f + 16)
    p.shot(p.f + 64)
elif name == "carry":
    p.f = 258
    p.press(p.Left, 40)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 215
    p.shot()
elif name == "move":
    p.f = 160
    p.press(p.Left, 34)
    p.press(p.Up, 12)
    p.shot()
    p.f += 100
    p.shot()
    cfg["previous"] = prefix + "carry"
elif name == "loss":
    p.f = 270
    p.press(p.Right, 25)
    p.press(p.Up, 296)
    p.press(p.Left, 49)
    p.press(p.Up, 46)
    p.press(p.A)
    p.shot()
    p.shot(11810)
    p.shot(12800)
    p.shot(14000)
    p.shot(21000)
elif name == "house":
    p.wheel(1, 1)
    p.place(32, 35)
    p.shot()
    p.wheel(1, -1)
    p.place(29, 37)
    p.shot()
    p.shot(3000)
    p.f = 3120
    p.press(p.Down, 226)
    p.press(p.Left, 40)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Right, 40)
    p.press(p.Up, 226)
    p.shot()
    p.shot(5200)
    p.f = 7200
    p.job(1, 4)
    p.f = 9850
    p.wheel(-1, -1)
    p.press(p.Down)
    p.press(p.A)
    p.press(p.B, 6100)
    p.shot(13450)
    p.shot(16200)
elif name == "west":
    p.press(p.Left, 95)
    p.press(p.Down, 12)
    p.shot()
    p.press(p.Left, 164)
    p.shot()
    p.press(p.Up, 160)
    p.shot()
    p.press(p.A)
    p.shot()
elif name == "farm":
    p.wheel(0, 1)
    p.place(32, 35)
    p.shot()
    p.shot(2400)
    p.shot(3250)
    p.shot(4100)
    p.shot(4910)
    p.shot(6700)
    p.shot(8490)
elif name == "cancel":
    p.wheel(0, -1)
    p.place(29, 35)
    p.shot()
    p.press(p.R)
    p.press(p.A)
    p.shot()
    p.press(p.Down)
    p.press(p.A)
    p.shot(620)
elif name == "hall":
    p.press(p.Left, 12)
    p.press(p.Up, 37)
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 200
    p.press(p.A)
    p.shot()
elif name in ("mine20", "assaut"):
    p.f = 11120 if name == "mine20" else 11320
    p.press(p.Right, 25)
    p.press(p.Up, 296)
    p.press(p.Left, 49)
    p.press(p.Up, 46)
    p.shot()
    p.press(p.A)
    p.shot()
    p.f += 1190
    p.shot()
    p.press(p.A)
    p.shot()
    p.shot(p.f + 100)
elif name == "wavesave":
    p.opening()
    p.f = 5200
    p.job(2, 4)
    p.f = 11720
    p.press(p.B, 800)
    p.shot()
elif name == "reload":
    cfg["previous"] = prefix + "wavesave"
    p.f = 135
    p.shot()
    p.press(p.B, 3800)
    p.shot()
elif name == "reset":
    cfg["previous"] = prefix + "loss"
    p.f = 220
    p.shot()
    p.press(p.A)
    p.shot()
    p.press(p.Down)
    p.press(p.A)
    p.shot(700)
else:
    raise ValueError(name)
out = p.run(prefix + name, **cfg)
s = get(out)
print(
    name,
    {
        k: s[k]
        for k in (
            "Day",
            "Result",
            "Clock",
            "Wood",
            "Stone",
            "Raised",
            "Trading",
            "Family",
            "Tools",
            "Passage",
            "Cache",
            "Spawned",
        )
    },
)
print(s["Hero"])

log = (out / "profile/Mods/mods.log").read_text()
assert "0 substitutions" in log
if cfg.get("previous"):
    old = (out.parent / cfg["previous"] / "profile/Mods/mods.log").read_text()
    before = re.findall(r"État écrit ([A-F0-9]+:\d+)", old)[-1]
    after = re.findall(r"État lu ([A-F0-9]+:\d+)", log)[0]
    assert before == after, (before, after)
    print("Restauration intégrale vérifiée", after[:16])
h = s["Hero"]
if name == "carry":
    assert h["Cargo"] == 1 and h["Count"] == 3 and s["Wood"] == 12 and s["Deliveries"] == 0
if name in ["carry", "move"]:
    assert next(n for n in s["Nodes"] if n["Tile"] == 25 + 35 * 64)["Left"] == 0
if name == "move":
    assert h["Cargo"] == 0 and h["Count"] == 0 and s["Wood"] == 15 and s["Deliveries"] == 1
if name == "mine":
    assert (
        s["Tools"]
        and s["Cache"]
        and s["Passage"]
        and s["TotalKills"] == 2
        and h["Room"] == 0
        and h["Hp"] > 100
    )
if name == "bridge":
    assert (
        s["Raised"]
        and s["Trading"]
        and s["Family"]
        and s["Today"]["Saved"] == 2
        and len(s["People"]) == 5
    )
    assert "Écran Winch" in log and "Pont relevé" in log
if name == "house":
    assert (
        s["Result"] == 1
        and s["Sites"][2]["Hp"] > 0
        and [b["Kind"] for b in s["Sites"][3:] if b["Done"]] == [3, 1]
    )
    assert s["Seeds"] and s["Today"]["Meals"] == 4 and s["TotalKills"] == 4
    assert s["People"][-1]["Name"] == "Maël" and s["People"][-1]["Task"] == 0
if name == "west":
    assert s["Axe"] and s["AxeFound"] and s["Rubies"] == 2
if name == "farm":
    assert s["Sites"][-1]["Kind"] == 4 and s["Sites"][-1]["Done"] and s["Today"]["Food"] >= 10
if name == "hall":
    assert "Salle Hall" in log and "Salle Valley" in log and h["Room"] == 0
if name == "cancel":
    assert "Annulé" in log and len(s["Sites"]) == 3 and s["Wood"] == 12
if name in ("mine20", "assaut"):
    rooms = re.findall(r"Salle (Mine|Valley) t=(\d+) foyer=(\d+) groupes=(\d+) • ([^\n]+)", log)
    print(rooms)
    assert [r[0] for r in rooms] == ["Mine", "Valley"] and int(rooms[1][1]) - int(rooms[0][1]) == 600
    assert int(rooms[1][3]) > int(rooms[0][3]) and int(rooms[1][2]) < int(rooms[0][2])
    if name == "assaut":
        start, end = [dict(re.findall(r"#(\d+)\(([^)]+)\)", room[4])) for room in rooms]
        assert any(start[key] != end[key] for key in start.keys() & end.keys()), "Aucun ennemi commun"
    assert h["Room"] == 0
if name == "wavesave":
    assert s["Spawned"] == 2 and s["Result"] == 0 and len(s["Foes"]) >= 1 and s["Foes"][0]["Aim"] != 0
    assert log.count("Solid/Solid/Solid/Solid") >= 6
if name == "reload":
    assert s["Result"] == 1 and s["TotalKills"] == s["SpawnSerial"] == 4 and not s["Foes"]
    assert log.count("Assaut ") == 2 and "Assaut 1/" not in log
if name == "loss":
    assert h["Room"] == 2 and s["Sites"][2]["Hp"] == 0 and s["Result"] == 2 and s["Spawned"] == 4
if name == "reset":
    assert (
        h["Room"] == 0
        and s["Sites"][2]["Hp"] == 300
        and s["Result"] == 0
        and s["Spawned"] == 0
        and s["Tick"] < 300
    )
print("OK", name)
