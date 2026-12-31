"""Vérifie la liste blanche et les empreintes du paquet Triforge sans l'extraire."""

import hashlib
import json
import sys
from pathlib import Path
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[1]
MOD = "TheLastSettlement"
VERSION = "1.1.0"
FILENAME = f"{MOD}-{VERSION}.tfmod"
CONTENT = {f"Content/{f}.json" for f in ("assemblages", "campagne", "equilibre", "motifs")}
CONTENT |= {
    f"Content/sons/{f}.wav"
    for f in (
        "alarme",
        "aube",
        "bois",
        "cloche",
        "fini",
        "impact",
        "lame",
        "tir",
        "bouclier",
        "parade",
        "charge",
        "pas",
        "page",
        "piece",
    )
}
CONTENT |= {
    f"Content/sons/{f}.ogg"
    for f in ("saule", "remparts", "siege", "bosquet", "rive", "braises", "grotte", "veille")
}
PICTURES = {"package/banner.png", "package/icon.png"}
FILES = {MOD + ".dll", MOD + ".pdb"} | CONTENT | PICTURES


def require(condition, message):
    if not condition:
        raise ValueError(message)


def digest(data):
    return hashlib.sha256(data).hexdigest()


def verify(path, sources=False):
    with ZipFile(path) as archive:
        names = archive.namelist()
        require(
            set(names) == FILES | {"mod.json"} and len(names) == 1 + len(FILES),
            "Contenu inattendu dans le paquet",
        )
        require(archive.testzip() is None, "Archive endommagée")
        data = json.loads(archive.read("mod.json"))
        require(
            data["id"] == MOD and data["version"] == VERSION and data["entry"] == MOD + ".dll",
            "Mod ou version inattendue",
        )
        require(
            data["originalGameOnly"] and data["built"]["optimized"] and not data["dependencies"],
            "Profil de publication incorrect",
        )
        require(set(data["files"]) == FILES, "Manifeste incomplet")
        for name, checksum in data["files"].items():
            payload = archive.read(name)
            require(digest(payload) == checksum, "Empreinte incorrecte • " + name)
            if name.endswith(".json"):
                json.loads(payload)
            if name.endswith(".wav"):
                require(payload[:4] == b"RIFF" and payload[8:12] == b"WAVE", "Son invalide")
            if name.endswith(".ogg"):
                require(payload[:4] == b"OggS" and b"vorbis" in payload[:64], "Boucle invalide")
            if name in PICTURES:
                require(payload.startswith(b"\x89PNG\r\n\x1a\n"), "Image invalide")
            if sources and name in CONTENT | PICTURES:
                require(
                    payload == (ROOT / name.replace("package/", "Package/")).read_bytes(),
                    "Source différente • " + name,
                )
            if name.endswith((".pdb", ".dll")):
                for token in (b"/Users/", b"/Volumes/", b".triforge/Game", b"zelda3_assets.dat"):
                    require(token not in payload, "Chemin local privé • " + name)
        return data


def check_install(profile, manifest):
    target = profile / "Mods" / MOD
    actual = json.loads((target / "mod.json").read_text())
    require(actual["files"] == manifest["files"], "Version installée différente du paquet")
    for path, checksum in manifest["files"].items():
        require(digest((target / path).read_bytes()) == checksum, "Installation incomplète • " + path)


if __name__ == "__main__":
    path = Path(sys.argv[1]) if len(sys.argv) > 1 else ROOT / "dist" / FILENAME
    manifest = verify(path, True)
    print(
        f"{path.name} • API {manifest['api']} • {len(manifest['files'])} fichiers contrôlés et manifeste • {path.stat().st_size} octets"
    )
    print("SHA-256", digest(path.read_bytes()))
