using Tmtys.Core.Audio;
using Tmtys.App.Views;

namespace Tmtys.App.Services;

/// <summary>
/// Watches for a mic, speaker or headset that is plugged in for the first time, and shows the "Use it?" card.
/// At the first start of the program, every device that Windows knows counts as seen (no card for old devices).
/// </summary>
public static class NewDeviceWatch
{
    public static void Start()
    {
        if (Shell.Audio == null) return;
        if (App.Settings.SeenDevices == null)
        {
            App.Settings.SeenDevices = Shell.Read().Devices.Select(d => d.Id).ToList();
            App.SaveSettings();
        }
        _ready = NewDevices.ReadyIds(Shell.Read());
        RememberDefaults(Shell.Read());
        Shell.AudioChanged += Check;
    }

    private static HashSet<string> _ready = new();
    private static string? _defaultIn, _defaultOut;

    private static void RememberDefaults(AudioSnapshot s)
    {
        _defaultIn = s.DefaultInput?.Id;
        _defaultOut = s.DefaultOutput?.Id;
    }

    /// <summary>
    /// Windows, a game or another app moved the sound or the mic to another device that was already plugged in:
    /// a card offers "Put it back". Changes from this program itself (a fix, an undo, a setup) are skipped.
    /// Call before <see cref="UnplugNote"/>, which remembers the new defaults.
    /// </summary>
    private static void SoundChanged(AudioSnapshot now)
    {
        var changes = new[] { NewDevices.ChangedByOther(_defaultOut, _ready, now, Flow.Output), NewDevices.ChangedByOther(_defaultIn, _ready, now, Flow.Input) }
            .Where(c => c != null).Select(c => c!.Value).ToList();
        if (changes.Count == 0 || !App.Settings.SoundChangedCard) return;
        if (DateTime.UtcNow - Shell.LastOwnChange < OwnChangeWindow) return;
        Log.Info($"Sound changed card: {changes.Count} device(s) moved by Windows or another app");
        CornerCard.ShowSoundChanged(changes);
    }

    /// <summary>Windows sends its device notices a short time after a change. A change in this time after our own fix is ours.</summary>
    private static readonly TimeSpan OwnChangeWindow = TimeSpan.FromSeconds(3);

    /// <summary>The device in use was unplugged: a short note says what Windows uses now.</summary>
    private static void UnplugNote(AudioSnapshot now)
    {
        var output = NewDevices.MovedAfterUnplug(_defaultOut, now, Flow.Output);
        var input = NewDevices.MovedAfterUnplug(_defaultIn, now, Flow.Input);
        RememberDefaults(now);
        if (!App.Settings.UnplugNote || output == null && input == null) return;
        // "Turn off" (or its Undo) in this program also moves Windows to another device: that is not an unplug,
        // and the OK pop-up of the fix already says what changed.
        if (DateTime.UtcNow - Shell.LastOwnChange < OwnChangeWindow) return;
        Log.Info("Unplug note");
        var lines = new[] { output == null ? null : "Sound: " + output.Name, input == null ? null : "Mic: " + input.Name }.Where(l => l != null);
        MuteSign.Show("UNPLUGGED", "Windows now uses:\n" + string.Join("\n", lines), "PopBlueBrush", 5);
    }

    /// <summary>"Ask again": only the devices that are plugged in now stay seen.</summary>
    public static void ForgetUnplugged()
    {
        if (Shell.Audio == null) return;
        App.Settings.SeenDevices = Shell.Read().Devices.Where(d => d.IsReady).Select(d => d.Id).ToList();
        App.SaveSettings();
        Log.Info("New devices: seen list reset");
    }

    public static void Stop() => Shell.AudioChanged -= Check;

    private static void Check()
    {
        var seen = App.Settings.SeenDevices ??= new List<string>();
        var now = Shell.Read();
        SoundChanged(now);
        UnplugNote(now);
        var pluggedIn = NewDevices.FindPluggedIn(_ready, now);
        _ready = NewDevices.ReadyIds(now);
        var unseen = NewDevices.Unseen(now, seen);
        var ask = App.Settings.NewDeviceEveryTime ? pluggedIn : NewDevices.Find(now, seen);
        if (unseen.Count > 0)
        {
            seen.AddRange(unseen.Select(d => d.Id));
            App.SaveSettings();
        }
        if (ask.Count == 0) return;
        Log.Info($"New device card: {ask.Count} device(s) Windows does not use");
        if (App.Settings.NewDeviceCard) CornerCard.ShowNewDevice(ask);
    }
}
