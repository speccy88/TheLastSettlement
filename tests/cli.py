"""Exercice borné de dotnet run sur le profil de travail officiel, sans modifier les parties du joueur."""

import shutil
import subprocess
import tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
work = root / ".triforge"
(work / "validation").mkdir(parents=True, exist_ok=True)
output = Path(tempfile.mkdtemp(prefix="dotnet-", dir=work / "validation"))
profile = output / "profile"
profile.mkdir()
shutil.copyfile(root / "scripts" / "settings.json", profile / "settings.json")
subprocess.run(["dotnet", "build"], cwd=root, check=True, timeout=120)
args = [
    "dotnet",
    "run",
    "--no-build",
    "--no-launch-profile",
    "--",
    "--profile",
    profile,
    "--assets",
    work / "Game" / "Assets" / "zelda3_assets.dat",
    "--TLS_DIRECT=1",
    f"--TF_SHOT=-1,480,{output}",
    "--TF_FAST=1",
    "--TF_NOAUDIO=1",
    "--TF_NOTOASTS=1",
    "--TF_MOUSE=0:1000,600",
    "--TF_KEYS=0-0:LeftAlt",
]
with (output / "console.log").open("w") as sink:
    subprocess.run(args, cwd=root, stdout=sink, stderr=subprocess.STDOUT, check=True, timeout=90)
log = (work / "Mods" / "mods.log").read_text()
assert "0 substitutions" in log and "Exception" not in log
assert (output / "shot_480.png").stat().st_size and (
    profile / "saves/mods/TheLastSettlement/file1.json"
).is_file()
print("OK • dotnet run et sauvegarde temporaire", output)
