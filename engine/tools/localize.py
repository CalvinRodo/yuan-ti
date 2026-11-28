#!/usr/bin/env python3
"""Manage the engine's UI language modules (engine/game/localizations).

    localize.py list
    localize.py new fr --name Français [--codec identity|auto|codec.json]
    localize.py todo fr
    localize.py batch fr --size 40 [--out out/locale/fr]
    localize.py apply fr out/locale/fr/answers-*.json
    localize.py check [fr ...]

A module is a folder with locale.json (id, name, codec, default) and
strings.json (English key -> translation). `new` copies English so the
language works at once; `batch` produces small files for a translator or a
language model, `apply` merges the filled ones back.
"""

from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1] / "game" / "localizations"
FALLBACK = "en"
PLACEHOLDER = re.compile(r"\{[^{}]*\}")


# -- files -------------------------------------------------------------------


def module_dir(lang: str) -> Path:
    return ROOT / lang


def read_json(path: Path) -> dict:
    return json.loads(path.read_text(encoding="utf-8"))


def write_json(path: Path, data: dict) -> None:
    path.parent.mkdir(parents=True, exist_ok=True)
    path.write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")


def manifest(lang: str) -> dict:
    path = module_dir(lang) / "locale.json"
    if not path.is_file():
        raise SystemExit(f"no module '{lang}' ({path} is missing)")
    return read_json(path)


def strings(lang: str) -> dict[str, str]:
    path = module_dir(lang) / "strings.json"
    return read_json(path) if path.is_file() else {}


def languages() -> list[str]:
    return sorted(p.name for p in ROOT.iterdir() if (p / "locale.json").is_file())


def placeholders(text: str) -> list[str]:
    return sorted(PLACEHOLDER.findall(text))


def looks_translated(key: str, value: str, english: dict[str, str]) -> bool:
    """A value that still equals English is probably untranslated (case-only changes count as translated)."""
    return key in english and value != english[key]


# -- commands ----------------------------------------------------------------


def cmd_list(_: argparse.Namespace) -> int:
    english = strings(FALLBACK)
    default = next((lang for lang in languages() if manifest(lang).get("default")), FALLBACK)
    for lang in languages():
        data = manifest(lang)
        table = strings(lang)
        done = sum(1 for key, value in table.items() if looks_translated(key, value, english))
        marker = "*" if lang == default else " "
        codec = data.get("codec", "auto")
        print(f"{marker} {lang:6} {data.get('name', lang):24} {done:3}/{len(english):3} translated  codec={codec}")
    print("\n* = default")
    return 0


def cmd_new(args: argparse.Namespace) -> int:
    lang = args.lang.strip().lower()
    if not re.fullmatch(r"[a-z]{2,3}([-_][a-z0-9]{2,8})?", lang):
        raise SystemExit(f"'{lang}' is not a language id (try de, fr, pt-BR)")
    folder = module_dir(lang)
    if folder.exists() and not args.force:
        raise SystemExit(f"module '{lang}' already exists (use --force to overwrite)")
    english = strings(FALLBACK)
    if not english:
        raise SystemExit(f"{FALLBACK}/strings.json is missing or empty")
    codec = args.codec
    if codec == "auto":
        codec = "identity"
    write_json(folder / "strings.json", dict(english))
    data = {"id": lang, "name": args.name or lang, "codec": codec}
    if args.default:
        data["default"] = True
    write_json(folder / "locale.json", data)
    if args.codec_file:
        write_json(folder / "codec.json", {"encode": {}, "decode": {}})
    print(f"created {folder} ({len(english)} keys, codec {codec})")
    print(f"start the game with DARKSUN_LANG={lang}")
    return 0


def cmd_todo(args: argparse.Namespace) -> int:
    english = strings(FALLBACK)
    table = strings(args.lang)
    todo = [key for key in english if key not in table or not looks_translated(key, table[key], english)]
    for key in todo:
        print(key)
    print(f"\n{len(todo)} of {len(english)} keys still need {args.lang}", file=sys.stderr)
    return 0 if not todo else 1


def cmd_batch(args: argparse.Namespace) -> int:
    english = strings(FALLBACK)
    table = strings(args.lang)
    todo = [key for key in english if key not in table or not looks_translated(key, table[key], english)]
    if not todo:
        print(f"{args.lang} has nothing left to translate")
        return 0
    out = Path(args.out) if args.out else Path("out") / "locale" / args.lang
    out.mkdir(parents=True, exist_ok=True)
    for old in out.glob("batch-*.json"):
        old.unlink()
    size = max(1, args.size)
    for index in range(0, len(todo), size):
        chunk = todo[index:index + size]
        number = index // size + 1
        write_json(out / f"batch-{number:03}.json", {
            "language": args.lang,
            "name": manifest(args.lang).get("name", args.lang),
            "keys": "keys are English source text; translate every value",
            "placeholders": "keep {0}, {1}, … exactly as they are",
            "entries": {key: english[key] for key in chunk},
        })
    print(f"{len(todo)} keys in {(len(todo) + size - 1) // size} file(s) under {out}")
    print("Return each file as {\"translations\": {\"key\": \"translation\"}} and run: locale.py apply "
          f"{args.lang} {out}/batch-*.json")
    return 0


def answer_entries(path: Path) -> dict[str, str]:
    data = read_json(path)
    if isinstance(data, dict) and isinstance(data.get("translations"), dict):
        data = data["translations"]
    if not isinstance(data, dict):
        raise SystemExit(f"{path}: expected an object of key -> translation")
    return {str(key): str(value) for key, value in data.items()}


def cmd_apply(args: argparse.Namespace) -> int:
    english = strings(FALLBACK)
    table = strings(args.lang)
    added = 0
    problems = 0
    for name in args.files:
        path = Path(name)
        for key, value in answer_entries(path).items():
            if key not in english:
                print(f"{path}: unknown key {key!r} (skipped)", file=sys.stderr)
                problems += 1
                continue
            if value == english[key] and key not in table:
                print(f"{path}: {key!r} is still English (kept, run todo)", file=sys.stderr)
            if placeholders(value) != placeholders(english[key]):
                print(f"{path}: {key!r} has placeholders {placeholders(value)}, expected {placeholders(english[key])} (skipped)",
                      file=sys.stderr)
                problems += 1
                continue
            if table.get(key) != value:
                table[key] = value
                added += 1
    write_json(module_dir(args.lang) / "strings.json",
               {key: table[key] for key in english if key in table})
    print(f"{args.lang}: {added} value(s) updated, {len(table)}/{len(english)} keys present")
    return 1 if problems else 0


def cmd_check(args: argparse.Namespace) -> int:
    english = strings(FALLBACK)
    chosen = args.lang or languages()
    failed = False
    for lang in chosen:
        table = strings(lang)
        data = manifest(lang)
        missing = [key for key in english if key not in table]
        extra = [key for key in table if key not in english]
        placeholders_bad = [
            key for key in table
            if key in english and placeholders(table[key]) != placeholders(english[key])
        ]
        untranslated = [key for key in table if key in english and table[key] == english[key]]
        state = "ok" if not (missing or extra or placeholders_bad) else "PROBLEM"
        print(f"{lang} ({data.get('name', lang)}, codec {data.get('codec', 'auto')}): {state}")
        print(f"  {len(table)}/{len(english)} keys, {len(untranslated)} identical to English")
        if missing:
            failed = True
            print(f"  missing ({len(missing)}): {', '.join(missing[:8])}{' …' if len(missing) > 8 else ''}")
        if extra:
            failed = True
            print(f"  unknown ({len(extra)}): {', '.join(extra[:8])}{' …' if len(extra) > 8 else ''}")
        if placeholders_bad:
            failed = True
            print(f"  placeholders differ: {', '.join(placeholders_bad)}")
    return 1 if failed else 0


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    sub = parser.add_subparsers(dest="command", required=True)

    sub.add_parser("list", help="show installed modules").set_defaults(run=cmd_list)

    new = sub.add_parser("new", help="create a module from English")
    new.add_argument("lang")
    new.add_argument("--name", help="name shown in Options (default: the id)")
    new.add_argument("--codec", default="identity", choices=["identity", "auto", "codec.json"],
                     help="font codec (codec.json for a font with remapped glyphs)")
    new.add_argument("--codec-file", action="store_true", help="also write an empty codec.json")
    new.add_argument("--default", action="store_true", help="make it the fallback module")
    new.add_argument("--force", action="store_true")
    new.set_defaults(run=cmd_new)

    todo = sub.add_parser("todo", help="list untranslated keys")
    todo.add_argument("lang")
    todo.set_defaults(run=cmd_todo)

    batch = sub.add_parser("batch", help="write translation batches")
    batch.add_argument("lang")
    batch.add_argument("--size", type=int, default=40)
    batch.add_argument("--out", help="output folder (default out/locale/<lang>)")
    batch.set_defaults(run=cmd_batch)

    apply = sub.add_parser("apply", help="merge answered batches")
    apply.add_argument("lang")
    apply.add_argument("files", nargs="+")
    apply.set_defaults(run=cmd_apply)

    check = sub.add_parser("check", help="validate modules")
    check.add_argument("lang", nargs="*")
    check.set_defaults(run=cmd_check)

    args = parser.parse_args()
    return args.run(args)


if __name__ == "__main__":
    sys.exit(main())
