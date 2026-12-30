"""Démarrage macOS avec les données locales du lanceur. Aucun téléchargement."""

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

from controler import FILENAME, MOD, ROOT, check_install, require, verify

SUPPORT = Path.home() / "Library" / "Application Support" / "Triforge"
TITLE = "The Last Settlement"
TAG = "the-last-settlement"
MARKER = ".profil-saule"


def engine():
    paths = [Path("/Applications/Triforge.app"), Path.home() / "Applications" / "Triforge.app"]
    for app in paths:
        exe = app / "Contents" / "Resources" / "Triforge" / "Triforge"
        if exe.is_file() and os.access(exe, os.X_OK):
            return exe
    raise FileNotFoundError("Installez Triforge.app dans Applications.")


def assets(rom_id=None):
    candidates = []
    for filename in (SUPPORT / "LauncherData" / "roms").glob("*/rom.json"):
        parent = filename.parent
        asset = parent / "zelda3_assets.dat"
        if not asset.is_file():
            continue
        try:
            info = json.loads(filename.read_text())
        except (OSError, ValueError):
            continue
        if info.get("edited") is not False or info.get("sha1") != parent.name:
            continue
        if rom_id and parent.name != rom_id:
            continue
        candidates.append((info.get("language") == "us", info.get("added", ""), asset))
    if not candidates:
        raise FileNotFoundError(
            "Importez votre copie originale du jeu dans le lanceur Triforge. La version USA a été vérifiée."
        )
    return max(candidates)[2]


def package():
    for path in (ROOT / "dist" / FILENAME, ROOT / ".triforge" / "Packages" / FILENAME):
        if path.is_file():
            return path
    raise FileNotFoundError(f"Placez {FILENAME} dans dist, ou publiez le projet avec .NET 9.")


def prepare(profile, exe):
    src = package()
    data = verify(src)
    marker = profile / MARKER
    if profile.exists():
        require(
            not profile.is_symlink() and marker.is_file() and marker.read_text().strip() == MOD,
            "Un profil portant ce nom existe déjà. Aucune modification. Utilisez le lanceur pour choisir un autre profil.",
        )
        prefs = json.loads((profile / "profile.json").read_text())
        asset = assets(prefs["rom"])
        for rel in ["Mods", "Mods/" + MOD, "Mods/" + FILENAME]:
            require(not (profile / rel).is_symlink(), "Le profil contient un lien inattendu.")
        mods = profile / "Mods"
        others = [
            p.name
            for p in mods.iterdir()
            if p.name not in (MOD, FILENAME) and (p.is_dir() or p.suffix.lower() in (".tfmod", ".dll"))
        ]
        require(not others, "D’autres mods sont présents. Ouvrez ce profil depuis le lanceur.")
        check_install(profile, data)
        require(
            verify(mods / FILENAME)["files"] == data["files"],
            "Le paquet a changé. Mettez le profil à jour depuis Triforge.",
        )
        return asset
    asset = assets()
    profile.parent.mkdir(exist_ok=True, parents=True)
    # L'installation s'effectue à côté de la destination, publiée seulement après vérification.
    with tempfile.TemporaryDirectory(prefix=".nouvelle-colonie-", dir=profile.parent) as d:
        temp = Path(d) / TAG
        mods = temp / "Mods"
        mods.mkdir(parents=True)
        marker = temp / MARKER
        marker.write_text(MOD + "\n")
        (temp / "profile.json").write_text(
            json.dumps(
                {
                    "name": TITLE,
                    "notes": "Survie et construction en solo • val de Saule",
                    "rom": asset.parent.name,
                },
                ensure_ascii=False,
                indent=2,
            )
        )
        shutil.copyfile(ROOT / "scripts" / "settings.json", temp / "settings.json")
        shutil.copyfile(src, mods / src.name)
        subprocess.run(
            [exe, "--profile", temp, "--assets", asset, "--install-mods"],
            cwd=temp,
            check=True,
            timeout=60,
        )
        check_install(temp, data)
        require(not profile.exists(), "Un autre lancement a déjà créé le profil.")
        temp.rename(profile)
    return asset


def test(exe, root):
    root.mkdir(parents=True, exist_ok=True)
    out = Path(tempfile.mkdtemp(prefix="lanceur-", dir=root))
    profile = out / TAG
    prior_tick = -1
    for i in range(2):
        asset = prepare(profile, exe)
        raw = out / f"essai-{i}"
        raw.mkdir()
        args = [
            exe,
            "--profile",
            profile,
            "--assets",
            asset,
            "--TLS_DIRECT=1",
            "--TLS_TRACE=1",
            "--TF_FAST=1",
            "--TF_NOAUDIO=1",
            "--TF_KEYS=0-0:LeftAlt",
            "--TF_MOUSE=0:1000,600",
            "--TF_NOTOASTS=1",
            f"--TF_SHOT=-1,420,{raw}",
        ]
        subprocess.run(args, check=True, cwd=profile, timeout=60)
        log = (profile / "Mods" / "mods.log").read_text()
        require(
            "0 substitutions" in log
            and "Exception" not in log
            and (raw / "shot_420.png").stat().st_size > 0,
            "Échec du rendu",
        )
        state = json.loads((profile / "saves/mods" / MOD / "file1.json").read_text())["vallée"]
        if i == 1:
            require("reprise" in log and state["Tick"] > prior_tick, "Échec de la reprise")
        prior_tick = state["Tick"]
    print("Démarrage et reprise vérifiés dans", out)


def main():
    parser = argparse.ArgumentParser()
    group = parser.add_mutually_exclusive_group()
    group.add_argument("--installer", action="store_true", help="Installer sans démarrer")
    group.add_argument("--choisir", action="store_true", help="Afficher les trois emplacements")
    group.add_argument(
        "--tester", action="store_true", help="Créer une partie temporaire hors des profils du joueur"
    )
    opt = parser.parse_args()
    exe = engine()
    if opt.tester:
        test(exe, ROOT / ".triforge" / "validation")
        return
    profile = SUPPORT / "Profiles" / TAG
    asset = prepare(profile, exe)
    print("Profil prêt •", profile, flush=True)
    if opt.installer:
        return
    os.chdir(profile)
    args = [str(exe), "--profile", str(profile), "--assets", str(asset)]
    if not opt.choisir:
        args.append("--TLS_DIRECT=1")
    os.execv(str(exe), args)


if __name__ == "__main__":
    try:
        main()
    except (ValueError, OSError, KeyError, subprocess.SubprocessError) as exc:
        print("Impossible de lancer la colonie.", exc, file=sys.stderr)
        sys.exit(1)
