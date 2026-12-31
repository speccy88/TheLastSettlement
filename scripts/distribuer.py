"""Deux archives contrôlées, sans parcourir le dossier de travail privé."""

import json
import stat
from pathlib import Path
from zipfile import ZIP_DEFLATED, ZipFile, ZipInfo

from controler import CONTENT, FILENAME, MOD, ROOT, VERSION, digest, require, verify
from plans import GUIDES, guide

DIST = ROOT / "dist"
ENTRY = f"{MOD}-{VERSION}"
SOURCES = [
    ".editorconfig",
    ".gitignore",
    "Jouer.command",
    "Play.command",
    "README.md",
    "README.en.md",
    "Guides/premier-soir.svg",
    "Guides/first-night.svg",
    "TESTS.md",
    "TheLastSettlement.csproj",
    "TheLastSettlementMod.cs",
    "Triforge.Setup.sh",
    "Triforge.Setup.ps1",
    "Triforge.Setup.png",
    "Triforge.Mod.targets",
    "Triforge.Shaders.targets",
    "Shaders/Triforge.fxh",
    "Properties/PublishProfiles/Triforge.pubxml",
    "Package/README.md",
    "Package/icon.png",
    "Package/banner.png",
    "Package/package.json",
    "scripts/settings.json",
    "tests/Simulation.csproj",
    "tests/resultats.json",
]


def collect():
    paths = set(SOURCES) | CONTENT
    for pattern in [
        "Source/Colonie/*.cs",
        "Source/Rendu/*.cs",
        "Source/Jeu/*.cs",
        "tests/*.cs",
        "tests/*.py",
        "scripts/*.py",
        "scripts/*.sh",
    ]:
        paths.update(f.relative_to(ROOT).as_posix() for f in ROOT.glob(pattern))
    return paths


def write_release(output, files):
    with ZipFile(output, "w") as target:
        for name in sorted(files):
            src = ROOT / name
            require(src.is_file() and not src.is_symlink() and src.resolve().is_relative_to(ROOT), name)
            require(not set(Path(name).parts) & {".triforge", "obj", "bin", "__pycache__"}, name)
            payload = src.read_bytes()
            if src.suffix not in (".wav", ".ogg", ".png", ".tfmod"):
                require(
                    str(Path.home()).encode() not in payload and str(ROOT).encode() not in payload,
                    "Chemin privé dans " + name,
                )
            entry = ZipInfo(f"{MOD}/{name}", (2026, 12, 31, 0, 0, 0))
            entry.create_system = 3
            mode = 0o755 if name.endswith((".sh", ".command")) else 0o644
            entry.external_attr = (stat.S_IFREG | mode) << 16
            target.writestr(entry, payload, compress_type=ZIP_DEFLATED, compresslevel=9)
    with ZipFile(output) as z:
        require(z.testzip() is None and len(z.namelist()) == len(files), "Échec du contrôle ZIP")
        for name in files:
            require(z.read(f"{MOD}/{name}") == (ROOT / name).read_bytes(), name)
    print(output.name, len(files), "fichiers", output.stat().st_size, "octets")


def main():
    verify(DIST / FILENAME, True)
    for language, filename in GUIDES.items():
        require(
            (ROOT / "Guides" / (filename + ".svg")).read_bytes() == guide(language).encode(),
            "Actualiser les cartes avec python3 scripts/plans.py",
        )
    proofs = json.loads((ROOT / "tests" / "resultats.json").read_text())
    require(
        proofs.get("sha256") == digest((DIST / FILENAME).read_bytes()),
        "Refaire les essais et régénérer tests/resultats.json pour ce paquet",
    )
    sources = collect()
    source_archive = DIST / (ENTRY + "-sources.zip")
    suite_archive = DIST / (ENTRY + "-complet.zip")
    write_release(source_archive, sources)
    write_release(suite_archive, sources | {"dist/" + FILENAME})
    text = "".join(
        f"{digest(p.read_bytes())}  {p.name}\n" for p in [DIST / FILENAME, source_archive, suite_archive]
    )
    (DIST / "SHA256SUMS.txt").write_text(text)


if __name__ == "__main__":
    main()
