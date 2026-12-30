"""Mesure les rappels de rendu réels. Le mode rapide sert uniquement à obtenir la sauvegarde du siège."""

import re
import sys

from native import run
from parcours import Pad, get, siege


def snapshot(prefix, pack=None):
    p = Pad()
    p.opening()
    p.f = 4900
    p.job(2, 4)
    for d in range(1, 5):
        if d > 1:
            p.f = (d - 1) * 17000
            p.press(p.A)
        siege(p, d)
    p.f = 68000
    p.press(p.A)
    p.f = 78300
    p.press(p.B, 2200)
    p.shots = {350, 80500}
    out = p.run(prefix + "milieu", pack=pack)
    s = get(out)
    assert s["Day"] == 5 and s["Result"] == 0 and len(s["Foes"]) >= 3
    print("Vague en cours", s["Spawned"], len(s["Foes"]), "ennemis")


def report(path):
    log = (path / "profile/Mods/mods.log").read_text().replace(",", ".")
    rows = re.findall(r" • (\d+) dessins en ([0-9.]+)s • calcul ([0-9.]+)ms • dessin ([0-9.]+)ms", log)
    assert len(rows) >= 5, rows
    samples = [tuple(map(float, row)) for row in rows[:5]]
    cold = samples.pop(0)
    print("Série initiale", cold)
    n = sum(x[0] for x in samples)
    dur = sum(x[1] for x in samples)
    print("Mesures", samples)
    print(
        f"{n:.0f} dessins / {dur:.3f} s = {n/dur:.2f} i/s. Calcul {sum(q[2] for q in samples)/len(samples):.3f} ms, dessin {sum(q[0]*q[3] for q in samples)/n:.3f} ms"
    )


if __name__ == "__main__":
    prefix = sys.argv[1]
    pack = next((a for a in sys.argv[2:] if a.endswith(".tfmod")), None)
    snapshot(prefix, pack)
    for phase in ["jour", "nuit"]:
        night = phase == "nuit"
        extra = ["--TF_HOLD=113-1378:1;1379-1424:33;1425-1719:1"] if night else []
        out = run(
            prefix + phase,
            pack=pack,
            live=True,
            shots="1730",
            previous=prefix + "milieu" if night else None,
            extra=extra,
        )
        report(out)
