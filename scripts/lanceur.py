"""Démarrage macOS avec les données locales du lanceur. Aucun téléchargement."""

import argparse
import json
import os
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path
from zipfile import BadZipFile

from controler import FILENAME, MOD, ROOT, check_install, digest, require, verify

SUPPORT = Path.home() / "Library" / "Application Support" / "Triforge"
TITLE = "The Last Settlement 1.1"
LEGACY = "the-last-settlement"
TAG = LEGACY + "-1-1"
MARKER = ".profil-saule"
ENGLISH = "--english" in sys.argv


def text(fr, en):
    return en if ENGLISH else fr


def engine():
    paths = [Path("/Applications/Triforge.app"), Path.home() / "Applications" / "Triforge.app"]
    for app in paths:
        exe = app / "Contents" / "Resources" / "Triforge" / "Triforge"
        if exe.is_file() and os.access(exe, os.X_OK):
            return exe
    raise FileNotFoundError(
        text("Installez Triforge.app dans Applications.", "Install Triforge.app in Applications.")
    )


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
            text(
                "Importez votre copie originale du jeu dans le lanceur Triforge. La version USA a été vérifiée.",
                "Import your original game into the Triforge launcher. This mod was tested with the US version.",
            )
        )
    return max(candidates)[2]


def package():
    for path in (ROOT / "dist" / FILENAME, ROOT / ".triforge" / "Packages" / FILENAME):
        if path.is_file():
            return path
    raise FileNotFoundError(
        text(
            f"Placez {FILENAME} dans dist, ou publiez le projet avec .NET 9.",
            f"Extract the complete ZIP with {FILENAME} in its dist folder.",
        )
    )


def legacy_saves(old):
    """Recognize only the dedicated 1.0 launcher profile and the three normal slots."""
    marker = old / MARKER
    if not old.is_dir() or old.is_symlink() or marker.is_symlink() or not marker.is_file():
        return None
    if marker.read_text().strip() != MOD:
        return None
    prefs = old / "profile.json"
    manifest = old / "Mods" / MOD / "mod.json"
    saves = old / "saves"
    if any(p.is_symlink() for p in (prefs, old / "Mods", manifest.parent, manifest, saves)):
        return None
    if not (prefs.is_file() and manifest.is_file() and saves.is_dir()):
        return None
    info = json.loads(manifest.read_text())
    if info.get("id") != MOD or info.get("version") != "1.0.0":
        return None
    rom = json.loads(prefs.read_text()).get("rom")
    if not rom or any(p.is_symlink() for p in saves.rglob("*")):
        return None
    files = [saves / "sram.dat", saves / "names.lang", saves / "achievements.json"]
    if not files[0].is_file():
        return None
    found = False
    for i in (1, 2, 3):
        name = f"file{i}.json"
        slot = saves / "mods" / MOD / name
        if not slot.is_file():
            if (saves / name).exists():
                return None
            continue
        data = json.loads(slot.read_text())
        if data.get("saule") != 1 or data.get("vallée", {}).get("Version") != 1:
            return None
        found = True
        files.extend(
            [slot, saves / name, saves / f"file{i}.achievements.json", saves / f"file{i}.places.json"]
        )
    if not found:
        return None
    # The original save states, settings, mods and executable files stay in 1.0.
    return rom, {f.relative_to(saves): digest(f.read_bytes()) for f in files if f.is_file()}


def prepare(profile, exe, fresh=False, english=False):
    src = package()
    data = verify(src)
    marker = profile / MARKER
    if profile.exists() or profile.is_symlink():
        require(
            not profile.is_symlink()
            and not marker.is_symlink()
            and marker.is_file()
            and marker.read_text().strip() == MOD,
            text(
                "Un profil portant ce nom existe déjà. Aucune modification. Utilisez le lanceur pour choisir un autre profil.",
                "A different profile already uses that name. Nothing was changed. Select another profile in Triforge.",
            ),
        )
        for rel in ["profile.json", "saves", "settings.json", "Mods", "Mods/" + MOD, "Mods/" + FILENAME]:
            require(
                not (profile / rel).is_symlink(),
                text(
                    "Le profil contient un lien inattendu.",
                    "This profile contains an unexpected symbolic link.",
                ),
            )
        prefs = json.loads((profile / "profile.json").read_text())
        asset = assets(prefs["rom"])
        mods = profile / "Mods"
        others = [
            p.name
            for p in mods.iterdir()
            if p.name not in (MOD, FILENAME) and (p.is_dir() or p.suffix.lower() in (".tfmod", ".dll"))
        ]
        require(
            not others,
            text(
                "D’autres mods sont présents. Ouvrez ce profil depuis le lanceur.",
                "Other mods are installed. Open this profile through the Triforge launcher.",
            ),
        )
        try:
            check_install(profile, data)
        except (ValueError, OSError, KeyError) as exc:
            raise ValueError(
                text(
                    "L’installation de ce profil a changé. Vérifiez-la dans Triforge.",
                    "The installed files have changed. Check this profile in Triforge before playing.",
                )
            ) from exc
        require(
            verify(mods / FILENAME)["files"] == data["files"],
            text(
                "Le paquet a changé. Mettez le profil à jour depuis Triforge.",
                "The package has changed. Update this profile in the Triforge launcher.",
            ),
        )
        return asset
    old = profile.with_name(LEGACY)
    try:
        legacy = legacy_saves(old) if profile.name == TAG and not fresh else None
    except (ValueError, OSError, AttributeError):
        legacy = None
    asset = assets(legacy[0] if legacy else None)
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
                    "notes": (
                        "Solo survival and building • Willow Valley"
                        if english
                        else "Survie et construction en solo • val de Saule"
                    ),
                    "rom": asset.parent.name,
                },
                ensure_ascii=False,
                indent=2,
            )
        )
        config = json.loads((ROOT / "scripts" / "settings.json").read_text())
        if english:
            config["system"]["language"] = "en"
        (temp / "settings.json").write_text(json.dumps(config, indent=2) + "\n")
        shutil.copyfile(src, mods / src.name)
        subprocess.run(
            [exe, "--profile", temp, "--assets", asset, "--install-mods"],
            cwd=temp,
            check=True,
            timeout=60,
        )
        check_install(temp, data)
        # Only initialize a brand new profile. Never reset a player's preference.
        if english:
            (mods / MOD / "settings.json").write_text(json.dumps({"english": True}) + "\n")
        if legacy:
            for name, checksum in legacy[1].items():
                source = old / "saves" / name
                target = temp / "saves" / name
                target.parent.mkdir(exist_ok=True, parents=True)
                require(
                    not source.is_symlink()
                    and source.resolve().is_relative_to((old / "saves").resolve()),
                    text(
                        "Sauvegarde déplacée pendant la copie.",
                        "Save file moved during the copy. Close the older game and try again.",
                    ),
                )
                shutil.copyfile(source, target)
                require(
                    digest(target.read_bytes()) == checksum,
                    text(
                        "Sauvegarde modifiée pendant la copie.",
                        "Save file changed while copying. Close the older game and try again.",
                    ),
                )
            require(
                legacy_saves(old) == legacy,
                text(
                    "Fermez le jeu 1.0 avant de relancer la copie.",
                    "Close the 1.0 game before trying again.",
                ),
            )
            print("1.0 → 1.1   •   Sauvegardes copiées / Saves copied")
        require(
            not (profile.exists() or profile.is_symlink()),
            text(
                "Un autre lancement a déjà créé le profil.",
                "Another launch has already created this profile.",
            ),
        )
        temp.rename(profile)
    return asset


def test(exe, root, english=False):
    root.mkdir(parents=True, exist_ok=True)
    out = Path(tempfile.mkdtemp(prefix="lanceur-", dir=root))
    profile = out / TAG
    prior_tick = -1
    for i in range(2):
        asset = prepare(profile, exe, english=english)
        raw = out / f"essai-{i}"
        raw.mkdir()
        args = [
            exe,
            "--profile",
            profile,
            "--assets",
            asset,
            "--TLS_TRACE=1",
            "--TF_FAST=1",
            "--TF_NOAUDIO=1",
            "--TF_KEYS=0-0:LeftAlt",
            "--TF_MOUSE=0:1000,600",
            "--TF_NOTOASTS=1",
            f"--TF_SHOT=-1,520,{raw}",
        ]
        if english:
            if i == 0:
                args.append("--TLS_LANG=en")
            args.append("--TF_HOLD=65-68:8;198-202:256")
        else:
            args.append("--TLS_DIRECT=1")
        subprocess.run(args, check=True, cwd=profile, timeout=60)
        log = (profile / "Mods" / "mods.log").read_text()
        require(
            "0 substitutions" in log
            and ("Preferences EN" if english else "Preferences FR") in log
            and "Exception" not in log
            and (raw / "shot_520.png").stat().st_size > 0,
            text("Échec du rendu", "The first screen or its language could not be verified."),
        )
        state = json.loads((profile / "saves/mods" / MOD / "file1.json").read_text())["vallée"]
        if i == 1:
            require(
                "reprise" in log and state["Tick"] > prior_tick,
                text("Échec de la reprise", "Could not resume the temporary save."),
            )
        prior_tick = state["Tick"]
    print(text("Démarrage et reprise vérifiés dans", "Launch and resume verified in"), out)


def main():
    parser = argparse.ArgumentParser(
        prog="Play.command" if ENGLISH else "Jouer.command", allow_abbrev=False
    )
    parser.add_argument(
        "--english",
        action="store_true",
        help=text("Afficher le titre en anglais", "Start in English at the title screen"),
    )
    parser.add_argument(
        "--fresh",
        action="store_true",
        help=text(
            "Ignorer la copie depuis 1.0 à la première ouverture",
            "Skip the one-time copy from 1.0 on first launch",
        ),
    )
    group = parser.add_mutually_exclusive_group()
    group.add_argument(
        "--installer",
        "--install",
        action="store_true",
        help=text("Installer sans démarrer", "Create or verify the profile without starting the game"),
    )
    group.add_argument(
        "--choisir",
        "--slots",
        action="store_true",
        help=text("Afficher les trois emplacements", "Start at the title screen to choose a save slot"),
    )
    group.add_argument(
        "--tester",
        "--test",
        action="store_true",
        help=text(
            "Créer une partie temporaire hors des profils du joueur",
            "Verify launch and resume in a separate temporary profile",
        ),
    )
    opt = parser.parse_args()
    exe = engine()
    if opt.tester:
        test(exe, ROOT / ".triforge" / "validation", opt.english)
        return
    profile = SUPPORT / "Profiles" / TAG
    asset = prepare(profile, exe, opt.fresh, english=opt.english)
    print("Profile ready •" if opt.english else "Profil prêt •", profile, flush=True)
    if opt.installer:
        return
    os.chdir(profile)
    args = [str(exe), "--profile", str(profile), "--assets", str(asset)]
    if opt.english:
        args.append("--TLS_LANG=en")
    elif not opt.choisir:
        args.append("--TLS_DIRECT=1")
    os.execv(str(exe), args)


if __name__ == "__main__":
    try:
        main()
    except (
        BadZipFile,
        ValueError,
        OSError,
        KeyError,
        AttributeError,
        TypeError,
        subprocess.SubprocessError,
    ) as exc:
        if "--english" in sys.argv:
            print(
                "The valley could not start. Check that Triforge is installed, your original game is imported and the complete ZIP was extracted.",
                file=sys.stderr,
            )
        else:
            print("Impossible de lancer la colonie.", file=sys.stderr)
        print(exc, file=sys.stderr)
        sys.exit(1)
