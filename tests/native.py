"""Contrôle local du mod sur la copie SDK. Les captures et profils restent privés."""

import argparse
import hashlib
import json
import os
import re
import shutil
import subprocess as sp
import time
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
WORK = ROOT / ".triforge"
GAME = WORK / "Game"
# Facultatif, uniquement pour les essais sur une autre installation du moteur.
# Les fichiers de l'application ne sont jamais remplacés. Les données de jeu
# restent celles de la copie SDK déjà validée sur la machine.
EXE = Path(os.environ.get("TLS_TEST_ENGINE", GAME / "Triforge")).expanduser().resolve()
ASSET = GAME / "Assets/zelda3_assets.dat"


def run(
    name,
    shots="800",
    keys="",
    mouse="",
    pad="",
    title=False,
    previous=None,
    live=False,
    extra=(),
    timeout=180,
    slot=-1,
    pack=None,
    wide=False,
    audio=False,
    nosync=False,
    display=None,
    previous_settings=False,
):
    if not re.fullmatch("[A-Za-z0-9_-]+", name):
        raise ValueError(name)
    out = WORK / "runs" / name
    pf = out / "profile"
    pf.mkdir(parents=True, mode=0o700)
    if previous:
        assert re.fullmatch("[A-Za-z0-9_-]+", previous)
        shutil.copytree(out.parent / previous / "profile/saves", pf / "saves")
    if pack:
        (pf / "Mods").mkdir()
        shutil.copy2(pack, pf / "Mods" / Path(pack).name)
        sp.run([EXE, "--profile", pf, "--assets", ASSET, "--install-mods"], cwd=out, check=True, timeout=120)
    else:
        shutil.copytree(WORK / "Mods/TheLastSettlement", pf / "Mods/TheLastSettlement")
    if previous_settings:
        assert previous
        settings = Path("Mods/TheLastSettlement/settings.json")
        shutil.copyfile(out.parent / previous / "profile" / settings, pf / settings)
    cfg = json.loads((ROOT / "scripts/settings.json").read_text())
    if display:
        cfg["display"].update(display)
    if wide:
        cfg["display"].update(aspectRatio="16:10", resolution="1280x800", renderLines=800)
    if not live or nosync:
        cfg["display"]["vSync"] = False
    cfg["controls"]["inBackground"] = True
    (pf / "settings.json").write_text(json.dumps(cfg, indent=2))
    (out / "raw").mkdir()
    args = [
        EXE,
        "--profile",
        pf,
        "--assets",
        ASSET,
        "--TF_NOTOASTS=1",
        f"--TF_SHOT={slot},{shots},{out}/raw",
        "--TF_KEYS=" + (keys or "0-0:LeftAlt"),
        "--TLS_TRACE=1",
    ]
    if not audio:
        args += ["--TF_NOAUDIO=1"]
    if not title:
        args += ["--TLS_DIRECT=1"]
    if not live:
        args += ["--TF_FAST=1"]
    args += ["--TF_MOUSE=" + (mouse or "0:1000,600")]
    if pad:
        args += ["--TF_PAD=" + pad]
    args += extra or []
    (out / "args.json").write_text(json.dumps(list(map(str, args)), indent=2))
    t = time.monotonic()
    with (out / "console.txt").open("w") as log:
        proc = sp.run(args, cwd=out, stdout=log, stderr=sp.STDOUT, stdin=sp.DEVNULL, timeout=timeout)
    elapsed = round(time.monotonic() - t, 3)
    (out / "mesure.json").write_text(
        json.dumps(
            {
                "seconds": elapsed,
                "code": proc.returncode,
                "fast": not live,
                "sound": audio,
                "display": cfg["display"],
                "sha256": hashlib.sha256(Path(pack).read_bytes()).hexdigest() if pack else None,
            },
            indent=2,
        )
    )
    for file in (out / "raw").glob("shot_*.png"):
        sp.run(
            ["magick", "-limit", "thread", "1", file, "-alpha", "off", "PNG24:" + str(out / file.name)],
            check=True,
        )
    log = pf / "Mods/mods.log"
    print("Exit", proc.returncode, elapsed, "s dans Triforge", out)
    if log.exists():
        print(log.read_text(errors="replace")[-1600:])
    if (
        proc.returncode
        or not log.exists()
        or any(not (out / f"shot_{f}.png").exists() for f in shots.split(";"))
    ):
        print((out / "console.txt").read_text(errors="replace")[-1600:])
        raise RuntimeError(name)
    if "loaded: The Last Settlement" not in log.read_text() or re.search(
        r"Exception|\[error\]", log.read_text(), re.I
    ):
        raise RuntimeError(str(log))
    return out


if __name__ == "__main__":
    p = argparse.ArgumentParser()
    p.add_argument("name")
    p.add_argument("--shots", default="800")
    for k in ["keys", "mouse", "pad", "previous", "pack"]:
        p.add_argument("--" + k)
    for k in ["title", "live", "wide", "audio", "nosync"]:
        p.add_argument("--" + k, action="store_true")
    p.add_argument("--timeout", type=float, default=180)
    p.add_argument("--slot", type=int, default=-1)
    p.add_argument("--extra", action="append", default=[])
    run(**vars(p.parse_args()))
