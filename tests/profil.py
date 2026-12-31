"""Installation répétée et refus des collisions de noms dans un répertoire temporaire."""

import hashlib
import json
import sys
import tempfile
from pathlib import Path

root = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(root / "scripts"))
from lanceur import MOD, TAG, engine, prepare  # noqa: E402


def fingerprint(folder):
    return {
        f.relative_to(folder): hashlib.sha256(f.read_bytes()).hexdigest()
        for f in folder.rglob("*")
        if f.is_file()
    }


def rejected(profile, exe):
    before = fingerprint(profile)
    try:
        prepare(profile, exe)
    except ValueError:
        assert before == fingerprint(profile)
        return
    raise AssertionError("Lanceur permissif sur un profil différent")


if __name__ == "__main__":
    exe = engine()
    with tempfile.TemporaryDirectory() as tmp:
        base = Path(tmp)
        profile = base / TAG
        profile.mkdir()
        (profile / "profile.json").write_text('{"name":"Ancienne aventure"}')
        rejected(profile, exe)
        linked = base / "lien"
        linked.symlink_to(profile, target_is_directory=True)
        rejected(linked, exe)
        valid = base / "essai" / TAG
        prepare(valid, exe)
        assert json.loads((valid / "settings.json").read_text())["system"]["language"] == "fr"
        sentinel = valid / "saves" / "note.txt"
        sentinel.parent.mkdir(exist_ok=True)
        sentinel.write_text("Partie locale à préserver")
        settings = valid / "settings.json"
        settings.write_text(settings.read_text() + "\n")
        before = fingerprint(valid)
        prepare(valid, exe, english=True)
        assert before == fingerprint(valid)
        other = valid / "Mods" / "AutreJeu"
        other.mkdir()
        rejected(valid, exe)
        other.rmdir()
        local = valid / "Mods" / MOD / "Content" / "equilibre.json"
        local.write_text(local.read_text() + "\n")
        rejected(valid, exe)
        assert sentinel.read_text() == "Partie locale à préserver"
        fresh = base / "English" / TAG
        prepare(fresh, exe, english=True)
        assert json.loads((fresh / "settings.json").read_text())["system"]["language"] == "en"
        prefs = fresh / "Mods" / MOD / "settings.json"
        assert json.loads(prefs.read_text()) == {"english": True}
        prefs.write_text(json.dumps({"english": False, "music": 0}))
        before = fingerprint(fresh)
        prepare(fresh, exe, english=True)
        assert before == fingerprint(fresh)
        print("OK • profil homonyme, lien, préférences, sauvegarde, mod tiers et modification locale")
