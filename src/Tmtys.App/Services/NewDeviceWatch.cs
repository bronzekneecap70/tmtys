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
        Shell.AudioChanged += Check;
    }

    private static HashSet<string> _ready = new();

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
        if (App.Settings.NewDeviceCard) NewDeviceCard.Show(ask);
    }
}
