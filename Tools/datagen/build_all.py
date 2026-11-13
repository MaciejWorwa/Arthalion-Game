"""Rebuild the Unity data, or check the checked-in JSON without modifying it."""

import argparse
import json
from pathlib import Path
import runpy
import shutil
import tempfile

import common


GENERATORS = (
    "gen_world_basics", "gen_chars", "gen_abilities", "gen_items", "gen_monsters",
    "gen_crafting", "gen_world", "gen_npcs", "gen_story", "gen_texts", "gen_post",
)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--check", action="store_true", help="Report JSON that differs from a fresh rebuild")
    args = parser.parse_args()
    source_dir = Path(__file__).resolve().parent
    data_dir = Path(common.OUT).resolve()

    with tempfile.TemporaryDirectory(prefix="arthalion-datagen-") as temp:
        generated_dir = Path(temp)
        books = data_dir / "books.json"
        if books.is_file():
            shutil.copyfile(books, generated_dir / books.name)

        common.OUT = temp
        for generator in GENERATORS:
            runpy.run_path(str(source_dir / (generator + ".py")), run_name="__main__")

        changed = []
        if not args.check:
            data_dir.mkdir(parents=True, exist_ok=True)
        for generated in sorted(generated_dir.glob("*.json")):
            destination = data_dir / generated.name
            if destination.is_file():
                try:
                    if json.loads(destination.read_text(encoding="utf-8")) == json.loads(generated.read_text(encoding="utf-8")):
                        continue
                except (UnicodeError, json.JSONDecodeError):
                    pass
            changed.append(generated.name)
            if not args.check:
                shutil.copyfile(generated, destination)

    if args.check and changed:
        print("Dane wymagają regeneracji: " + ", ".join(changed))
        print("Uruchom python Tools/datagen/build_all.py i zapisz zaktualizowane pliki JSON razem z generatorami.")
        return 1
    print("Dane zgodne z generatorami." if args.check else "Zaktualizowane dane: " + (", ".join(changed) or "brak zmian"))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
