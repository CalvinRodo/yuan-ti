using System;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace DarkSun.Engine;

/// <summary>
/// The engine's own UI strings (the parts the original EXE supplied). A
/// language is a module under <c>res://localizations/</c> (see
/// <see cref="Localizations"/>); <c>DARKSUN_LANG</c> overrides the saved
/// choice, and English fills any key the chosen module leaves out.
///
/// A module may provide a <c>codec.json</c> with <c>encode</c> and
/// <c>decode</c> character maps when the game font uses repurposed glyph
/// codes (as the Russian FONT 100 does). Latin-script languages need no
/// codec: their text is drawn unchanged.
/// </summary>
public static class Locale
{
    public static readonly string Language = ResolveLanguage();

    private static readonly IFontCodec Codec = CreateCodec(Language);

    private static readonly Dictionary<string, string> Strings = Load();

    /// <summary>The translated string for <paramref name="key"/>, encoded for the game font.</summary>
    public static string Get(string key) =>
        Strings.TryGetValue(key, out string? text) ? Codec.Encode(text) : key;

    /// <summary>
    /// An engine UI phrase translated by its English text; a phrase the table
    /// does not know (a character's name, say) is left exactly as it came.
    /// </summary>
    public static string Tr(string english) =>
        Strings.TryGetValue(english, out string? text) ? Codec.Encode(text) : english;

    /// <summary>A translated format string, encoded for the game font.</summary>
    public static string TrFormat(string english, params string[] args) =>
        Codec.Encode(string.Format(Strings.TryGetValue(english, out string? text) ? text : english, args));

    /// <summary>The plain translated text, for Godot's own widgets (tooltips) that do not use the game font.</summary>
    public static string Plain(string english) => Strings.TryGetValue(english, out string? text) ? text : english;

    /// <summary>Format a plain translated phrase for a Godot-native widget.</summary>
    public static string Format(string english, params string[] args) => string.Format(Plain(english), args);

    /// <summary>Wrap long native-tooltip text to a readable width (Godot does not wrap TooltipText).</summary>
    public static string Wrap(string text, int width = 60)
    {
        var result = new StringBuilder();
        string[] paragraphs = text.Replace("\r\n", "\n").Split('\n');
        for (int p = 0; p < paragraphs.Length; p++)
        {
            int line = 0;
            foreach (string word in paragraphs[p].Split(' ', StringSplitOptions.RemoveEmptyEntries))
            {
                if (line == 0)
                {
                    result.Append(word);
                    line = word.Length;
                }
                else if (line + 1 + word.Length > width)
                {
                    result.Append('\n').Append(word);
                    line = word.Length;
                }
                else
                {
                    result.Append(' ').Append(word);
                    line += 1 + word.Length;
                }
            }
            if (p + 1 < paragraphs.Length)
            {
                result.Append('\n');
            }
        }
        return result.ToString().TrimEnd('\n');
    }

    /// <summary>Turn game-font text (as SPIN and GPL data store it) back into readable Unicode.</summary>
    public static string Decode(string text) => Codec.Decode(text);

    /// <summary>Upper-case for the current language; encoded game-font text must not be ASCII-uppercased.</summary>
    public static string Upper(string text) => Codec.IsIdentity ? text.ToUpperInvariant() : text;

    /// <summary><c>DARKSUN_LANG</c>, then the saved choice, then the module marked default.</summary>
    private static string ResolveLanguage()
    {
        string? asked = System.Environment.GetEnvironmentVariable("DARKSUN_LANG");
        if (!string.IsNullOrWhiteSpace(asked) && Localizations.Has(asked))
        {
            return asked.ToLowerInvariant();
        }
        try
        {
            string saved = Settings.Language;
            if (!string.IsNullOrWhiteSpace(saved) && Localizations.Has(saved))
            {
                return saved.ToLowerInvariant();
            }
        }
        catch (Exception)
        {
            // No settings yet (a headless tool, a first run): the module default is fine.
        }
        return Localizations.DefaultId;
    }

    private static IFontCodec CreateCodec(string language)
    {
        string kind = Localizations.Get(language)?.Codec ?? "auto";
        if (kind == "identity")
        {
            return new IdentityCodec();
        }
        string path = kind is "auto" or "" ? $"res://localizations/{language}/codec.json" : $"res://localizations/{language}/{kind}";
        if (Godot.FileAccess.FileExists(path))
        {
            try
            {
                using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
                var data = JsonSerializer.Deserialize<CodecFile>(file.GetAsText());
                if (data is not null)
                {
                    return new TableCodec(data.Encode ?? [], data.Decode ?? []);
                }
            }
            catch (Exception e)
            {
                GD.PushWarning($"Locale codec {path}: {e.Message}");
            }
        }
        return new IdentityCodec();
    }

    /// <summary>English first, then the chosen language over it, so a partial module is usable.</summary>
    private static Dictionary<string, string> Load()
    {
        var strings = new Dictionary<string, string>();
        if (Language != "en")
        {
            Merge(strings, "en");
        }
        Merge(strings, Language);
        return strings;
    }

    private static void Merge(Dictionary<string, string> into, string language)
    {
        string path = $"res://localizations/{language}/strings.json";
        if (!Godot.FileAccess.FileExists(path))
        {
            return;
        }
        try
        {
            using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
            Dictionary<string, string>? table = JsonSerializer.Deserialize<Dictionary<string, string>>(file.GetAsText());
            if (table is null)
            {
                return;
            }
            foreach ((string key, string text) in table)
            {
                into[key] = text;
            }
        }
        catch (Exception e)
        {
            GD.PushWarning($"Locale {path}: {e.Message}");
        }
    }

    private sealed class CodecFile
    {
        [JsonPropertyName("encode")]
        public Dictionary<string, string>? Encode { get; set; }

        [JsonPropertyName("decode")]
        public Dictionary<string, string>? Decode { get; set; }
    }

    private interface IFontCodec
    {
        bool IsIdentity { get; }
        string Encode(string text);
        string Decode(string text);
    }

    private sealed class IdentityCodec : IFontCodec
    {
        public bool IsIdentity => true;
        public string Encode(string text) => text;
        public string Decode(string text) => text;
    }

    private sealed class TableCodec(Dictionary<string, string> encode, Dictionary<string, string> decode) : IFontCodec
    {
        private readonly Dictionary<char, char> _encode = ToChars(encode);
        private readonly Dictionary<char, char> _decode = ToChars(decode);

        public bool IsIdentity => false;

        public string Encode(string text) => Map(text, _encode);

        public string Decode(string text) => Map(text, _decode);

        private static Dictionary<char, char> ToChars(Dictionary<string, string> source)
        {
            var map = new Dictionary<char, char>();
            foreach ((string from, string to) in source)
            {
                if (from.Length == 1 && to.Length == 1)
                {
                    map[from[0]] = to[0];
                }
            }
            return map;
        }

        private static string Map(string text, Dictionary<char, char> map)
        {
            var builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                builder.Append(map.TryGetValue(c, out char mapped) ? mapped : c);
            }
            return builder.ToString();
        }
    }
}
