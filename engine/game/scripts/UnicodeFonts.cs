using System.Collections.Generic;
using Godot;

namespace DarkSun.Engine;

/// <summary>
/// A dynamic Unicode font for text that is not the game's 9 px bitmap font:
/// localization corpora, whose strings are Unicode, and any script the
/// original font was never designed for. A localization module may name its
/// own <c>font.ttf</c>; otherwise <see cref="DefaultPath"/> (Noto Sans, OFL)
/// is used. Rendered without antialiasing or hinting so the pixels stay
/// crisp at the game's size.
/// </summary>
public static class UnicodeFonts
{
    public const string DefaultPath = "res://fonts/NotoSans-Regular.ttf";
    public const int Size = 8;

    private static readonly Dictionary<string, FontFile?> Cache = [];
    private static bool _missingReported;

    /// <summary>The font at <paramref name="path"/>, the default if empty, or null.</summary>
    public static FontFile? Load(string? path = null)
    {
        string file = string.IsNullOrWhiteSpace(path) ? DefaultPath : path;
        if (Cache.TryGetValue(file, out FontFile? cached))
        {
            return cached;
        }
        FontFile? font = null;
        if (Godot.FileAccess.FileExists(file))
        {
            try
            {
                font = new FontFile();
                font.LoadDynamicFont(file);
                font.Antialiasing = TextServer.FontAntialiasing.None;
                font.SubpixelPositioning = TextServer.SubpixelPositioning.Disabled;
                font.Hinting = TextServer.Hinting.None;
                font.MultichannelSignedDistanceField = false;
            }
            catch (System.Exception e)
            {
                GD.PushWarning($"Unicode font {file}: {e.Message}");
                font = null;
            }
        }
        else if (!_missingReported)
        {
            _missingReported = true;
            GD.PushWarning($"Unicode font not found: {file}");
        }
        Cache[file] = font;
        return font;
    }

    /// <summary>Label settings in the Unicode font, or null when it is unavailable.</summary>
    public static LabelSettings? Settings(Color colour, int size = Size, string? path = null) =>
        Load(path) is { } font ? new LabelSettings { Font = font, FontSize = size, FontColor = colour } : null;

    /// <summary>Use the Unicode font for <paramref name="control"/>'s theme font items.</summary>
    public static bool Use(Control control, Color colour, int size = Size, string? path = null,
        params string[] fonts)
    {
        if (Load(path) is not { } font)
        {
            return false;
        }
        foreach (string name in fonts.Length == 0 ? ["font"] : fonts)
        {
            control.AddThemeFontOverride(name, font);
            control.AddThemeFontSizeOverride(name == "font" ? "font_size" : name + "_size", size);
        }
        control.AddThemeColorOverride("font_color", colour);
        control.AddThemeColorOverride("default_color", colour);
        return true;
    }
}
