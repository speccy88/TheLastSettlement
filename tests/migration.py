"""Copier les fichiers 1.0 d'un profil d'essai, puis contrôler la reprise dans 1.1."""

import json
import re
import shutil
import subprocess
import sys
import tempfile
from pathlib import Path

from native import WORK, run
from profil import fingerprint
from lanceur import LEGACY, MARKER, MOD, TAG, assets, engine, legacy_saves, prepare


def main(name, original):
    if not __debug__:
        raise RuntimeError("Ne pas utiliser Python -O")
    old_run = run(name, pack=original, shots="350;590", extra=["--TF_HOLD=270-305:64;337-344:256"])
    source = old_run / "profile"
    written = re.findall(r"État écrit ([A-F0-9]+:\d+)", (source / "Mods/mods.log").read_text())[-1]
    with tempfile.TemporaryDirectory(dir=WORK / "runs") as temp:
        folder = Path(temp)
        old, new = folder / LEGACY, folder / TAG
        shutil.copytree(source, old)
        (old / MARKER).write_text(MOD)
        (old / "profile.json").write_text(json.dumps({"rom": assets().parent.name}))
        (old / "saves/save0.sav").write_bytes(b"old quicksave")
        link = old / "saves/mods/link"
        link.symlink_to(old / "profile.json")
        assert legacy_saves(old) is None
        link.unlink()
        unknown = old / "saves/mods" / MOD / "file3.json"
        unknown.write_text('{"saule":0}')
        assert legacy_saves(old) is None
        unknown.unlink()
        assert legacy_saves(old)
        before = fingerprint(old)
        exe = engine()
        asset = prepare(new, exe)
        assert not (new / "saves/save0.sav").exists()
        assert fingerprint(old) == before
        for rel, value in fingerprint(new / "saves").items():
            assert before[Path("saves") / rel] == value
        raw = old_run / "new"
        raw.mkdir()
        subprocess.run(
            [
                exe,
                "--profile",
                new,
                "--assets",
                asset,
                "--TF_FAST=1",
                "--TF_NOAUDIO=1",
                "--TLS_DIRECT=1",
                "--TLS_LANG=en",
                "--TLS_TRACE=1",
                "--TF_NOTOASTS=1",
                "--TF_KEYS=0-0:LeftAlt",
                "--TF_MOUSE=0:1000,600",
                f"--TF_SHOT=-1,350,{raw}",
            ],
            cwd=new,
            check=True,
            timeout=90,
        )
        log = (new / "Mods/mods.log").read_text()
        assert "reprise" in log and "0 substitutions" in log and "Exception" not in log
        assert re.search(r"État lu ([A-F0-9]+:\d+)", log).group(1) == written
        assert (raw / "shot_350.png").is_file()
        again = fingerprint(new)
        prepare(new, exe)
        assert fingerprint(new) == again and fingerprint(old) == before
        clean = folder / "other"
        clean.mkdir()
        shutil.copytree(old, clean / LEGACY)
        prepare(clean / TAG, exe, fresh=True)
        assert not (clean / TAG / "saves/mods" / MOD / "file1.json").exists()
        print("OK • version 1.0 intacte, reprise 1.1 identique, copie unique, option --fresh")


if __name__ == "__main__":
    main(sys.argv[1], Path(sys.argv[2]).resolve(strict=True))
