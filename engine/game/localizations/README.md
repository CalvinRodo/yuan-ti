# Localization modules

The engine's own text (the parts `DSUN.EXE` supplied) is a language module, not
a code change. One folder per language:

```
localizations/
  en/            English: every key, the fallback
    locale.json
    strings.json
  de/            a language you add (German here)
    locale.json
    strings.json
    codec.json   umlauts, for the game font
```

Game text itself (GFF/EXE/scripts, fonts, artwork) stays in the game folder or
a mod; the engine ships no game text.

## `locale.json`

```json
{
  "id": "de",
  "name": "Deutsch",
  "codec": "codec.json"
}
```

| field | meaning |
|-------|---------|
| `id` | the folder name; `DARKSUN_LANG` and `[ui] language` use it |
| `name` | the name shown in Options › Language, in that language |
| `codec` | `identity` (Latin text drawn as-is), `codec.json` (a file beside the manifest), or `auto` (default: use `codec.json` if present, else identity) |
| `default` | the module used when nothing chooses one; English sets it |

A codec is optional. Any glyph the game's 256-glyph font does not have is
drawn with the bundled Unicode font (`fonts/NotoSans-Regular.ttf`, SIL OFL).
A new language can therefore write plain Unicode in `strings.json` and omit
`codec.json`; the fallback covers scripts the original font never had. Keep a
codec for a language that reuses the game's glyph slots (as Russian does) when
the authentic look matters.

## `strings.json`

Keys are the English source text, values are the translation:

```json
{
  "SAVE": "SPEICHERN",
  "leader_line": "{0} IST ANFÜHRER"
}
```

- `en/strings.json` must contain every key; a language may translate only part
  of it, and the rest comes from English key by key.
- Keep placeholders (`{0}`, `{1}`) exactly as they are.
- Keys that look like sentences (`leader_line`, `bar_hp`, …) are format
  strings; the English text is the key for plain labels and tooltips.

## Choosing a language

1. `DARKSUN_LANG=de` in the environment (wins over everything).
2. Options › Language (saved as `[ui] language` in `user://settings.cfg`); a new
   choice takes effect on the next launch.
3. The module with `"default": true`.

## Adding a language

```bash
python3 engine/tools/localize.py new fr --name Français
python3 engine/tools/localize.py todo fr       # keys still English
python3 engine/tools/localize.py batch fr      # JSON batches for translation
python3 engine/tools/localize.py apply fr out/locale/fr/*.json
python3 engine/tools/localize.py check
```

`new` copies `en` (so the language works at once) and writes the manifest.
`batch` splits the untranslated keys into small JSON files that a translator or
a language model can fill in; `apply` merges the answers back; `check` verifies
key sets, placeholders and formatter arguments.

For a font whose glyph codes are remapped (as Russian's is), add
`codec.json`:

```json
{
  "encode": {"Ä": "<", "ä": "]"},
  "decode": {"<": "Ä", "]": "ä"}
}
```

`encode` turns Unicode into game-font codes (what the engine draws), `decode`
turns game-font text back for Godot's own tooltips.
