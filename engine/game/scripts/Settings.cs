using DarkSun.Game.Movement;
using Godot;

namespace DarkSun.Engine;

/// <summary>
/// The player's options, in <c>user://settings.cfg</c> (an INI file, also
/// editable by hand), read once and applied where they matter. The Options
/// window (<see cref="OptionsWindow"/>) changes them; <see cref="Save"/> writes
/// them back, keeping the file's other keys (the game folder, the SoundFont).
/// <list type="bullet">
/// <item><c>[audio]</c> <c>music_volume</c>, <c>sound_volume</c> (0–1), <c>music_on</c>, <c>sound_on</c>,
/// <c>music_device</c> (<c>auto</c>, <c>soundfont</c>, <c>adlib</c>, <c>opl3</c>: see <see cref="Music"/>);</item>
/// <item><c>[display]</c> <c>fullscreen</c>, <c>lock_view</c> (no more of the map than the original's screen), <c>shadows</c>,
/// <c>dust</c>, <c>enemy_rings</c> (0 none, 1 under the enemy chosen with Tab, 2 under every enemy),
/// <c>spell_effects</c> (<c>original</c>, <c>particles_pixel</c>, <c>particles_modern</c>: see <see cref="SpellEffectsMode"/>),
/// <c>lighting</c> (<c>off</c>, <c>pixel</c>, <c>smooth</c>: see <see cref="LightingMode"/>), <c>day_night</c>, <c>spell_lights</c>,
/// <c>screen_shake</c> (with the modern spell effects);</item>
/// <item><c>[game]</c> <c>skip_intro</c>, <c>autosave</c> (on entering a region), <c>original_pathfinding</c>,
/// <c>difficulty</c> (0–3: easy, balanced, hard, hideous), <c>animations</c> (the map's animated things),
/// <c>choose_enemy_keys</c> (Tab and Enter choose and attack an enemy in a fight), <c>leader_alone</c> (only the leader
/// shows on the map, as in the original), <c>follow_leader</c> (the others
/// follow the member who walks, as in the original), <c>quick_collapse</c> (COLLAPSE PARTY gathers them quickly);</item>
/// <item><c>[mods]</c> <c>bundled_on</c>: the mods that come with the game turned on (the tabletop rules).</item>
/// <item><c>[keys]</c> an action's keys, as the key help names them (<c>quick_save = "F5"</c>, <c>"Shift+F11"</c>, several with " / ").</item>
/// </list>
/// </summary>
public static class Settings
{
    public const string Path = "user://settings.cfg";

    private static ConfigFile? _file;

    private static ConfigFile File
    {
        get
        {
            if (_file is null)
            {
                _file = new ConfigFile();
                _file.Load(Path); // missing: all defaults
            }
            return _file;
        }
    }

    private static T Get<[MustBeVariant] T>(string section, string key, T fallback) where T : notnull =>
        File.HasSectionKey(section, key) ? File.GetValue(section, key).As<T>() : fallback;

    private static void Set(string section, string key, Variant value) => File.SetValue(section, key, value);

    public static float MusicVolume
    {
        get => Math.Clamp(Get("audio", "music_volume", 1f), 0f, 1f);
        set => Set("audio", "music_volume", Math.Clamp(value, 0f, 1f));
    }

    public static float SoundVolume
    {
        get => Math.Clamp(Get("audio", "sound_volume", 1f), 0f, 1f);
        set => Set("audio", "sound_volume", Math.Clamp(value, 0f, 1f));
    }

    public const string AutoDevice = "auto", SoundFontDevice = "soundfont", AdLib = "adlib", Opl3 = "opl3";

    /// <summary>The music devices, in the order the Options window steps through them.</summary>
    public static readonly string[] MusicDevices = [AutoDevice, SoundFontDevice, AdLib, Opl3];

    /// <summary>What plays the music (<see cref="Music"/>).</summary>
    public static string MusicDevice
    {
        get => Get("audio", "music_device", AutoDevice) is var d && MusicDevices.Contains(d) ? d : AutoDevice;
        set => Set("audio", "music_device", MusicDevices.Contains(value) ? value : AutoDevice);
    }

    public static bool MusicOn
    {
        get => Get("audio", "music_on", true);
        set => Set("audio", "music_on", value);
    }

    public static bool SoundOn
    {
        get => Get("audio", "sound_on", true);
        set => Set("audio", "sound_on", value);
    }

    /// <summary>GAME DIFFICULTY: 0 easy, 1 balanced, 2 hard, 3 hideous (creatures' hit points 50–200 %).</summary>
    public static int Difficulty
    {
        get => Math.Clamp(Get("game", "difficulty", 1), 0, 3);
        set => Set("game", "difficulty", Math.Clamp(value, 0, 3));
    }

    /// <summary>ANIMATIONS ON/OFF: the map's animated things move.</summary>
    public static bool Animations
    {
        get => Get("game", "animations", true);
        set => Set("game", "animations", value);
    }

    public static bool Fullscreen
    {
        get => Get("display", "fullscreen", false);
        set => Set("display", "fullscreen", value);
    }

    /// <summary>
    /// The view shows no more of a map than the original's 320 × 200 screen (<see cref="PixelScaler"/>: the
    /// viewport kept at 640 × 400, bordered in a bigger window; no zooming out past the original's), so a
    /// region's size isn't given away. Off, the viewport fills the window and the map zooms out to ½.
    /// </summary>
    public static bool LockView
    {
        get => Get("display", "lock_view", true);
        set => Set("display", "lock_view", value);
    }

    /// <summary>Living figures on the map cast shadows (<see cref="FloorEffects"/>; after the Obsidian Edition's).</summary>
    public static bool Shadows
    {
        get => Get("display", "shadows", true);
        set => Set("display", "shadows", value);
    }

    /// <summary>Walking on sand or dirt raises dust (<see cref="FloorEffects"/>; after the Obsidian Edition's).</summary>
    public static bool Dust
    {
        get => Get("display", "dust", true);
        set => Set("display", "dust", value);
    }

    /// <summary>Red rings in a fight: 0 none, 1 under the enemy chosen with Tab, 2 under every enemy (the chosen one's thicker).</summary>
    public static int EnemyRings
    {
        get => Math.Clamp(Get("display", "enemy_rings", 1), 0, 2);
        set => Set("display", "enemy_rings", Math.Clamp(value, 0, 2));
    }

    public const string OriginalEffects = "original", PixelParticles = "particles_pixel", ModernParticles = "particles_modern";

    /// <summary>The spell looks, in the order the Options window steps through them.</summary>
    public static readonly string[] SpellEffectModes = [OriginalEffects, PixelParticles, ModernParticles];

    /// <summary>
    /// How spells look in a fight (<c>[display] spell_effects</c>): <c>original</c>, DSUN.EXE's animations, or particles
    /// (<c>SpellParticles</c>) in the game's own pixels and palette (<c>particles_pixel</c>) or in a modern style
    /// (<c>particles_modern</c>); a spell with no particles keeps the original's. <see cref="SpellEffectsForRun"/> overrides it.
    /// </summary>
    public static string SpellEffectsMode
    {
        get => _spellEffectsForRun ?? (Get("display", "spell_effects", OriginalEffects) is var m && SpellEffectModes.Contains(m) ? m : OriginalEffects);
        set
        {
            _spellEffectsForRun = null; // chosen in the Options window: that, from now on
            Set("display", "spell_effects", SpellEffectModes.Contains(value) ? value : OriginalEffects);
        }
    }

    /// <summary>The particles' style, or null for the original's animations.</summary>
    public static DarkSun.Game.Animation.ParticleStyle? SpellEffects => SpellEffectsMode switch
    {
        PixelParticles => DarkSun.Game.Animation.ParticleStyle.Pixel,
        ModernParticles => DarkSun.Game.Animation.ParticleStyle.Modern,
        _ => null,
    };

    /// <summary>The spell looks for this run only, not saved (<c>--spell-effects=MODE</c>, the checks); null goes back to the saved one.</summary>
    public static string? SpellEffectsForRun
    {
        get => _spellEffectsForRun;
        set => _spellEffectsForRun = value is null || SpellEffectModes.Contains(value) ? value : OriginalEffects;
    }

    private static string? _spellEffectsForRun;

    public const string LightingOff = "off", PixelLighting = "pixel", SmoothLighting = "smooth";

    /// <summary>The lightings, in the order the Options window steps through them.</summary>
    public static readonly string[] LightingModes = [LightingOff, PixelLighting, SmoothLighting];

    /// <summary>
    /// The map's light (<c>[display] lighting</c>; none in DSUN.EXE, so <c>off</c>, the map as the original draws it, is the
    /// default): <c>pixel</c> lights it in steps, each colour one of the region's palette's, or <c>smooth</c> (<see cref="LightingLayer"/>).
    /// <see cref="LightingForRun"/> overrides it.
    /// </summary>
    public static string LightingMode
    {
        get => _lightingForRun ?? (Get("display", "lighting", LightingOff) is var m && LightingModes.Contains(m) ? m : LightingOff);
        set
        {
            _lightingForRun = null;
            Set("display", "lighting", LightingModes.Contains(value) ? value : LightingOff);
        }
    }

    /// <summary>The lighting for this run only, not saved (<c>--lighting=MODE</c>, the checks); null goes back to the saved one.</summary>
    public static string? LightingForRun
    {
        get => _lightingForRun;
        set => _lightingForRun = value is null || LightingModes.Contains(value) ? value : LightingOff;
    }

    private static string? _lightingForRun;

    /// <summary>With the lighting on, the sky outdoors follows the game clock (off: always the light of noon).</summary>
    public static bool DayNight
    {
        get => Get("display", "day_night", true);
        set => Set("display", "day_night", value);
    }

    /// <summary>With the lighting on, spells throw light where they are cast, fly, burst and lie.</summary>
    public static bool SpellLights
    {
        get => Get("display", "spell_lights", true);
        set => Set("display", "spell_lights", value);
    }

    /// <summary>The view shakes with the modern spell effects that call for it (a fireball, an ice storm).</summary>
    public static bool ScreenShake
    {
        get => Get("display", "screen_shake", true);
        set => Set("display", "screen_shake", value);
    }

    /// <summary>In a fight, Tab chooses an enemy (Shift+Tab goes back) and Enter attacks it (after the Obsidian Edition's).</summary>
    public static bool ChooseEnemyKeys
    {
        get => Get("game", "choose_enemy_keys", true);
        set => Set("game", "choose_enemy_keys", value);
    }

    /// <summary>Out of a fight, dragging a box on the map picks the characters in it; a click walks only them.</summary>
    public static bool BoxSelect
    {
        get => Get("game", "box_select", false);
        set => Set("game", "box_select", value);
    }

    /// <summary>The UI language module (<c>[ui] language</c>); empty means the module marked default.</summary>
    public static string Language
    {
        get => Get("ui", "language", "");
        set => Set("ui", "language", value);
    }

    public static bool SkipIntro
    {
        get => Get("game", "skip_intro", false);
        set => Set("game", "skip_intro", value);
    }

    public static bool Autosave
    {
        get => Get("game", "autosave", true);
        set => Set("game", "autosave", value);
    }

    /// <summary>The combat log on the map is shown (L shows and hides it).</summary>
    public static bool CombatLogOpen
    {
        get => Get("combat_log", "open", true);
        set => Set("combat_log", "open", value);
    }

    /// <summary>How much the combat log says: 0 the least, 1 in short, 2 in detail (<c>LogLevel</c>).</summary>
    public static int CombatLogLevel
    {
        get => Get("combat_log", "level", 1);
        set => Set("combat_log", "level", value);
    }

    /// <summary>The combat log's size: 0 collapsed, 1 docked, 2 expanded.</summary>
    public static int CombatLogSize
    {
        get => Get("combat_log", "size", 1);
        set => Set("combat_log", "size", value);
    }

    /// <summary>Repair the shipped scripts' known bugs as they load (<c>GplRepairs</c>: dead triggers in Darkhold, the Lava Rifts ranger, Linara, the halfling, ranger tracking, the sewer grate).</summary>
    public static bool ScriptRepairs
    {
        get => Get("game", "script_repairs", true);
        set => Set("game", "script_repairs", value);
    }

    /// <summary>Is the bundled mod <paramref name="name"/> on (<c>[mods] bundled_on</c>, names separated by commas)?</summary>
    public static bool BundledModOn(string name) =>
        Get("mods", "bundled_on", "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Contains(name, StringComparer.OrdinalIgnoreCase);

    /// <summary>Turn the bundled mod <paramref name="name"/> on or off (saved with <see cref="Save"/>).</summary>
    public static void SetBundledMod(string name, bool on)
    {
        var names = Get("mods", "bundled_on", "").Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Where(n => !n.Equals(name, StringComparison.OrdinalIgnoreCase)).ToList();
        if (on)
        {
            names.Add(name);
        }
        Set("mods", "bundled_on", string.Join(",", names));
    }

    /// <summary>As in the original: a click or the arrow keys walk the leader and the others follow; off, each walks alone.</summary>
    public static bool FollowLeader
    {
        get => Get("game", "follow_leader", true);
        set => Set("game", "follow_leader", value);
    }

    /// <summary>As in the original: only the leader shows on the map until COLLAPSE PARTY spreads the party out (the others show in a fight); off, a new game shows everyone.</summary>
    public static bool LeaderAlone
    {
        get => Get("game", "leader_alone", true);
        set => Set("game", "leader_alone", value);
    }

    /// <summary>As in the original: COLLAPSE PARTY's members walk into the leader quickly; off, at their walking pace.</summary>
    public static bool QuickCollapse
    {
        get => Get("game", "quick_collapse", true);
        set => Set("game", "quick_collapse", value);
    }

    public static bool OriginalPathfinding
    {
        get => Get("game", "original_pathfinding", false);
        set => Set("game", "original_pathfinding", value);
    }

    /// <summary>The keys saved for <paramref name="action"/> ("F5", "Shift+F11", "↑ / W"), or null for its defaults.</summary>
    public static string? KeysFor(string action) =>
        File.HasSectionKey("keys", action) ? File.GetValue("keys", action).AsString() : null;

    public static void SetKeys(string action, string? keys)
    {
        if (keys is null)
        {
            if (File.HasSectionKey("keys", action))
            {
                File.EraseSectionKey("keys", action);
            }
        }
        else
        {
            Set("keys", action, keys);
        }
    }

    /// <summary>Write the options; false if the file can't be written.</summary>
    public static bool Save() => File.Save(Path) == Error.Ok;

    /// <summary>Put the options into effect (at start-up, and after the Options window changes them).</summary>
    public static void Apply()
    {
        if (Music.Instance is { } music)
        {
            music.Volume = MusicOn ? MusicVolume : 0;
            if (music.Device != MusicDevice)
            {
                music.UseDevice(MusicDevice);
            }
        }
        if (Sounds.Instance is { } sounds)
        {
            sounds.Volume = SoundOn ? SoundVolume : 0;
        }
        Walker.UseOriginalPathfinding = OriginalPathfinding;
        PixelScaler.Instance?.Fit();
        if (DisplayServer.GetName() != "headless")
        {
            DisplayServer.WindowMode wanted = Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed;
            if (DisplayServer.WindowGetMode() != wanted && !(wanted == DisplayServer.WindowMode.Windowed && DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Maximized))
            {
                DisplayServer.WindowSetMode(wanted);
            }
        }
        Controls.ApplySavedKeys();
    }

    /// <summary>Forget the loaded file (tests, or after editing it by hand).</summary>
    public static void Reload() => _file = null;
}
