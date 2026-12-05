using System.Text.Json;

namespace Tmtys.Core;

/// <summary>
/// The user's choices. Saved only on this PC (in the user's local app data folder). Never sent.
/// A missing or broken file gives the defaults.
/// </summary>
public enum ThemeMode { System, Light, Dark }

public sealed class AppSettings
{
    /// <summary>Old switch from 0.1/0.2 (true = dark). Read only to keep the user's old choice.</summary>
    public bool DarkMode { get; set; }

    /// <summary>The theme choice. Null in old files: then DarkMode decides (dark, else Same as Windows).</summary>
    public ThemeMode? Theme { get; set; }

    public ThemeMode EffectiveTheme => Theme ?? (DarkMode ? ThemeMode.Dark : ThemeMode.System);

    /// <summary>Dark or light colors now. Same as Windows follows the Windows app mode.</summary>
    public bool IsDark(bool windowsIsDark) => EffectiveTheme switch
    {
        ThemeMode.Dark => true,
        ThemeMode.Light => false,
        _ => windowsIsDark,
    };

    /// <summary>The next choice for the sidebar Theme button: Same as Windows, Light, Dark, then again.</summary>
    public static ThemeMode Next(ThemeMode m) => m switch
    {
        ThemeMode.System => ThemeMode.Light,
        ThemeMode.Light => ThemeMode.Dark,
        _ => ThemeMode.System,
    };

    public static string Label(ThemeMode m) => m switch
    {
        ThemeMode.System => "Same as Windows",
        ThemeMode.Light => "Light",
        _ => "Dark",
    };
    public bool ShowEarl { get; set; } = true;

    /// <summary>Holiday costumes for Earl (PC clock only). The user can turn them off.</summary>
    public bool HolidayCostumes { get; set; } = true;

    /// <summary>Mute key for the whole PC (toggle the mic). Empty = off.</summary>
    public string MuteHotkey { get; set; } = Hotkey.Default;
    public bool MuteSound { get; set; } = true;
    public bool MuteSign { get; set; } = true;

    /// <summary>Closing the window keeps the program in the tray, so the mute key keeps working.</summary>
    public bool StayInTray { get; set; } = true;
    public bool TrayNoteShown { get; set; }
    /// <summary>The "new device" card (first plug-in of a mic, speaker or headset). On by default.</summary>
    public bool NewDeviceCard { get; set; } = true;

    /// <summary>False (default): ask only the first time a device is plugged in. True: ask each time.</summary>
    public bool NewDeviceEveryTime { get; set; }

    /// <summary>A short note when the device in use is unplugged and Windows moves to another one.</summary>
    public bool UnplugNote { get; set; } = true;

    /// <summary>A card when Windows or another app changes the speaker or mic in use, with "Put it back". On by default.</summary>
    public bool SoundChangedCard { get; set; } = true;

    /// <summary>Seconds until the card closes by itself. 0 = it stays until a click.</summary>
    public int NewDeviceSeconds { get; set; } = 20;

    /// <summary>Windows ids of the devices the program has seen. Null = first start: everything there now counts as seen.</summary>
    public List<string>? SeenDevices { get; set; }

    /// <summary>The 3 setups (Gaming, Meeting, Music; the user can rename them). Saved on this PC only.</summary>
    public List<Tmtys.Core.Audio.Setup> Setups { get; set; } = Tmtys.Core.Audio.Setups.Defaults();

    /// <summary>Quick Check problems the user ignores (by title). They do not stop "ready". Saved on this PC only.</summary>
    public List<string> IgnoredChecks { get; set; } = new();

    /// <summary>Loudness of the program's own test sounds, 5 to 100 percent (Windows volume is not changed).</summary>
    public int TestVolume { get; set; } = 50;

    /// <summary>The sample level for a test volume: 50% is the normal level (0.2), 100% is 0.4.</summary>
    public static float TestAmplitude(int percent) => 0.4f * Math.Clamp(percent, 5, 100) / 100f;

    /// <summary>The version whose "What's New" pop-up the user saw. Null on a PC that never ran 1.1.1 or later.</summary>
    public string? LastSeenVersion { get; set; }

    /// <summary>True when there was no settings file: the first start on this PC (no "What's New" then).</summary>
    [System.Text.Json.Serialization.JsonIgnore] public bool FirstStart { get; private set; }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TakeMeToYourSpeaker", "settings.json");

    public static AppSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new AppSettings { FirstStart = true };
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(path), Json) ?? new AppSettings();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException)
        {
            return new AppSettings();
        }
    }

    /// <summary>Saves the settings. Returns false when Windows does not allow the write (the program keeps working).</summary>
    public bool Save(string path)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            File.WriteAllText(path, JsonSerializer.Serialize(this, Json));
            return true;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }
}
