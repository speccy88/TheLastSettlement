"""Exécute tous les parcours publics sur une même publication, dans des profils indépendants."""

import argparse
import hashlib
import json
import re
import subprocess
import sys
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
parser = argparse.ArgumentParser()
parser.add_argument("prefix", nargs="?", default=time.strftime("essais%Y%m%d-%H%M%S"))
parser.add_argument("--pack", type=Path, default=ROOT / "dist" / "TheLastSettlement-1.1.0.tfmod")
parser.add_argument("--sans-mesure", action="store_true")
opts = parser.parse_args()
if not __debug__:
    raise RuntimeError("Retirer -O pour activer toutes les assertions")
if not re.fullmatch("[A-Za-z0-9_-]+", opts.prefix):
    raise ValueError(opts.prefix)
name = opts.prefix + "-"
pack = opts.pack.resolve(strict=True)
out = ROOT / ".triforge" / "validation" / opts.prefix
out.mkdir(parents=True)
report = {"package": pack.name, "sha256": hashlib.sha256(pack.read_bytes()).hexdigest(), "checks": {}}
errors = []


def check(label, script, *args):
    command = [sys.executable, "-B", ROOT / "tests" / script, *args, pack]
    log = out / (label + ".log")
    start = time.monotonic()
    with log.open("w") as f:
        result = subprocess.run(command, cwd=ROOT, stdout=f, stderr=subprocess.STDOUT)
    ok = result.returncode == 0
    summary = log.read_text(errors="replace").splitlines()
    print("OK" if ok else "ÉCHEC", label, round(time.monotonic() - start, 1), "s", flush=True)
    report["checks"][label] = ok
    (out / "bilan.json").write_text(json.dumps(report, indent=2))
    if not ok:
        errors.append(label)
        print("\n".join(summary[-7:]), flush=True)


check("cinq", "parcours.py", name + "cinq", "5", "--wide")
check("campagne", "parcours.py", name + "campagne", "30")
check("artisanat", "ateliers.py", name + "artisanat", "30", name + "cinq")
for scenario in [
    "carry",
    "move",
    "mine",
    "west",
    "hall",
    "farm",
    "bridge",
    "house",
    "cancel",
    "mine20",
    "assaut",
    "wavesave",
    "reload",
    "loss",
    "reset",
]:
    check(scenario, "excursions.py", scenario, name)
check("habitation", "habitation.py", name)
for scenario in ["large", "normal", "slot", "resume", "keys", "mouse", "state", "pad"]:
    check(scenario, "commandes.py", scenario, name)
if not opts.sans_mesure:
    check("cadence", "performance.py", name)
print(f"Bilan de {len(report['checks'])} scénarios • {len(errors)} échecs", out)
sys.exit(1 if errors else 0)
