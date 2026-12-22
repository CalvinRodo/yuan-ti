using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;

namespace DarkSun.Engine;

/// <summary>One UI language module, as its <c>locale.json</c> describes it.</summary>
public sealed record LocalizationModule(string Id, string Name, string Codec, bool Default);

/// <summary>
/// The language modules under <c>res://localizations/&lt;id&gt;/</c>. Each has a
/// <c>locale.json</c> manifest and a <c>strings.json</c> table (see
/// <c>localizations/README.md</c>); English is the fallback. A new language is a
/// folder, not an engine change.
/// </summary>
public static class Localizations
{
    public const string Root = "res://localizations";

    private static List<LocalizationModule>? _all;

    /// <summary>Every installed module, by display name.</summary>
    public static IReadOnlyList<LocalizationModule> All => _all ??= Scan();

    public static LocalizationModule? Get(string id) =>
        All.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase));

    public static bool Has(string id) => Get(id) is not null;

    /// <summary>The module marked <c>"default": true</c>, else English, else the first one.</summary>
    public static string DefaultId =>
        All.FirstOrDefault(m => m.Default)?.Id
        ?? (Has("en") ? "en" : All.Count > 0 ? All[0].Id : "en");

    /// <summary>The name to show for a module (its own name, never translated).</summary>
    public static string NameOf(string id) => Get(id)?.Name ?? id;

    /// <summary>The next module id when stepping through the list; <paramref name="current"/> may be empty (auto).</summary>
    public static string Next(string current, int step)
    {
        if (All.Count == 0)
        {
            return current;
        }
        string id = Has(current) ? current : DefaultId;
        int index = All.ToList().FindIndex(m => m.Id == id);
        index = (index + step + All.Count) % All.Count;
        return All[index].Id;
    }

    private static List<LocalizationModule> Scan()
    {
        var found = new List<LocalizationModule>();
        using DirAccess? dir = DirAccess.Open(Root);
        if (dir is null)
        {
            return found;
        }
        foreach (string id in dir.GetDirectories())
        {
            string path = $"{Root}/{id}/locale.json";
            if (!Godot.FileAccess.FileExists(path))
            {
                continue;
            }
            try
            {
                using var file = Godot.FileAccess.Open(path, Godot.FileAccess.ModeFlags.Read);
                Manifest? data = JsonSerializer.Deserialize<Manifest>(file.GetAsText());
                if (data is null)
                {
                    continue;
                }
                found.Add(new LocalizationModule(
                    string.IsNullOrWhiteSpace(data.Id) ? id : data.Id!,
                    string.IsNullOrWhiteSpace(data.Name) ? id : data.Name!,
                    data.Codec ?? "auto",
                    data.Default));
            }
            catch (Exception e)
            {
                GD.PushWarning($"Localization {path}: {e.Message}");
            }
        }
        return [.. found.OrderBy(m => m.Name, StringComparer.OrdinalIgnoreCase)];
    }

    private sealed class Manifest
    {
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        [JsonPropertyName("name")]
        public string? Name { get; set; }

        [JsonPropertyName("codec")]
        public string? Codec { get; set; }

        [JsonPropertyName("default")]
        public bool Default { get; set; }
    }
}
