"""Essais d'interface dans Triforge. Chaque parcours crée son propre profil temporaire."""

import json
import re
import sys

from native import run
from parcours import Pad, get


def check_quadrants(name, wide, pack):
    p = Pad()
    p.shot()
    p.wheel(0, -1)
    p.shot()
    for d, n in [(p.Up, 6), (p.Right, 5), (p.Down, 5), (p.Left, 5)]:
        for _ in range(n):
            p.press(d)
        p.shot()
    p.press(p.B, 23)
    p.shot()
    p.press(p.B, 23)
    p.shot()
    p.press(p.X)
    p.shot()
    p.press(p.B, 27)
    p.shot()
    p.press(p.Start)
    p.press(p.Down)
    p.press(p.A)
    p.shot()
    p.press(p.Start)
    p.shot()
    out = p.run(name, wide=wide, pack=pack)
    log = (out / "profile/Mods/mods.log").read_text()
    q = {(int(x) // 32, int(y) // 32) for x, y in re.findall(r"Curseur (\d+),(\d+)", log)}
    assert len(q) == 4 and "Écran Inventory" in log and "Écran Pause" in log
    s = get(out)
    h = s["Hero"]
    assert (
        [h["X"], h["Y"], h["Swing"], h["Cool"]] == [472, 552, 0, 0]
        and s["Wood"] == 12
        and len(s["Sites"]) == 3
    )
    assert (out / "shot_350.png").read_bytes()[16:24] == (1280).to_bytes(4, "big") + (
        800 if wide else 720
    ).to_bytes(4, "big")


def run_part(name, prefix, pack):
    opts = dict(pack=pack)
    if name in ("large", "normal"):
        check_quadrants(prefix + name, name == "large", pack)
        return
    if name == "pad":
        opts.update(
            live=True,
            wide=True,
            audio=True,
            # La parade est tenue à 660. Le coup commence à 760 et dure dix pas de 30 Hz.
            shots="320;369;420;458;485;550;610;660;720;773",
            pad="0:1-790:None;0:334-343:RightShoulder;0:350-377:None,1,0;0:394-400:B;0:424-430:DPadLeft;0:440-447:DPadUp;0:469-479:A;0:499-510:RightShoulder;0:526-532:Y;0:563-570:A;0:593-620:None,-1,0;0:630-670:X;0:685-693:Start;0:698-703:DPadDown;0:745-752:A;0:760-780:A",
        )
    elif name == "mouse":
        opts.update(
            live=True,
            shots="335;380;420;480;550;600;650;720",
            mouse="0:1000,600;302-320:80,685:L;350-370:875,354:L;400:740,413;430-440:740,413:L;490-526:575,360:L;560-580:551,360:R;585-604:180,33:L;620-626:480,540:R",
        )
    elif name == "state":
        opts.update(
            live=True,
            keys="275-311:Left;338-344:X;565-574:LeftShift,F1;615-650:Left;656-679:Up;748-753:F1;794-829:Left;841-852:Up",
            shots="320;555;670;706;771;870;955",
        )
    elif name == "keys":
        opts.update(
            live=True,
            keys="272-277:H;305-312:Z;332-341:G;365-370:Z;410-418:R;438-448:Z;466-477:Space;489-498:D1;518-524:C;555-560:Space;586-595:I;615-625:Z;647-653:K;674-680:N;710-717:X",
            shots="286;348;424;509;535;602;663;701;782",
        )
    elif name in ("slot", "resume"):
        if name == "slot":
            opts.update(
                title=True,
                shots="45;164;197;267;329;410;620",
                extra=["--TF_HOLD=65-69:8;175-179:32;204-208:256"],
            )
        else:
            opts.update(
                title=True,
                previous=prefix + "slot",
                shots="100;176;230;380;611",
                extra=["--TF_HOLD=44-50:8;121-128:32;186-193:256;410-434:64"],
            )
    else:
        raise ValueError(name)
    out = run(prefix + name, **opts)
    log = (out / "profile/Mods/mods.log").read_text()
    assert "0 substitutions" in log
    if name in ("slot", "resume"):
        path = out / "profile/saves/mods/TheLastSettlement"
        assert not (path / "file1.json").exists()
        s = json.loads((path / "file2.json").read_text())["vallée"]
        assert "emplacement 2" in log and s["Hero"]["X"] <= 472
        if name == "resume":
            assert "reprise" in log and s["Hero"]["X"] < 472
        return
    s = get(out)
    h = s["Hero"]
    if name == "pad":
        assert all("Écran " + m in log for m in ["Wheel", "Build", "Pause", "Inventory"])
        assert "Curseur 28,35" in log and h["X"] < 472 and h["Swing"] > 0
    if name == "mouse":
        assert (
            "Plan Tower 32,34" in log and s["Wood"] == 6 and "Écran Inventory" in log and h["X"] < 472
        )
    if name == "keys":
        assert all("Écran " + m in log for m in ["Help", "Map", "Bell", "Build", "Inventory", "Skip"])
        assert s["Clock"] >= 4500 and s["Tick"] < 450 and s["Today"]["Meals"] == 3
    if name == "state":
        assert "reprise" in log and log.count("Livraison • +3 bois") == 2
        assert h["Cargo"] == 0 and s["Wood"] == 15 and s["Deliveries"] == 1 and s["Tick"] < 320


if __name__ == "__main__":
    run_part(sys.argv[1], sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
    print("OK", sys.argv[1])
