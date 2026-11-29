# Fonts

`NotoSans-Regular.ttf` is Noto Sans Regular from the Noto Project
(https://github.com/notofonts/noto-fonts), licensed under the SIL Open Font
License 1.1 (`OFL.txt`).

The engine uses it as a **fallback** for characters the game's 256-glyph
bitmap font (`FONT 100`) does not cover: a localization module written in
plain Unicode, a name in another script, or a language whose codec is not
needed. The game's own glyphs stay in the bitmap font, so the original look
is unchanged.

Rendered without antialiasing, hinting or subpixel positioning, at the
screen's pixel size.
