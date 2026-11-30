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

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    public static string DefaultPath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "TakeMeToYourSpeaker", "settings.json");

    public static AppSettings Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new AppSettings();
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
