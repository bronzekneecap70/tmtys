namespace Tmtys.Core.Audio;

/// <summary>
/// The "new device" check: a mic, speaker or headset that is plugged in for the FIRST time (never seen on this PC
/// by the program), while Windows does not use it. Those get the small "Use it?" card, one time only.
/// The seen list holds Windows device ids only, on this PC (never sent).
/// </summary>
public static class NewDevices
{
    /// <summary>The devices that are ready now and not seen before. Add their ids to the seen list after the call.</summary>
    public static IReadOnlyList<AudioDevice> Unseen(AudioSnapshot now, IReadOnlyCollection<string> seen) =>
        now.Devices.Where(d => d.IsReady && !seen.Contains(d.Id)).ToList();

    /// <summary>Of the unseen devices, the ones to ask about: Windows does not use them yet.</summary>
    public static IReadOnlyList<AudioDevice> Find(AudioSnapshot now, IReadOnlyCollection<string> seen) =>
        Unseen(now, seen)
            .Where(d => !d.IsDefault)
            .OrderBy(d => d.Flow == Flow.Output ? 0 : 1) // the speaker or headset first, then its mic
            .ToList();

    /// <summary>The ready device ids now (for the "every time" mode).</summary>
    public static HashSet<string> ReadyIds(AudioSnapshot s) => s.Devices.Where(d => d.IsReady).Select(d => d.Id).ToHashSet();

    /// <summary>"Every time" mode: devices that became ready since the last look (plugged in again), while Windows does not use them.</summary>
    public static IReadOnlyList<AudioDevice> FindPluggedIn(IReadOnlySet<string> readyBefore, AudioSnapshot now) =>
        now.Devices.Where(d => d.IsReady && !readyBefore.Contains(d.Id) && !d.IsDefault)
            .OrderBy(d => d.Flow == Flow.Output ? 0 : 1).ToList();

    /// <summary>
    /// "Something changed my sound": Windows now uses another device for this direction, while the old one is still
    /// plugged in and the new one was already plugged in before (so it is not an unplug and not a new plug-in).
    /// That happens when Windows, a game or another app changes the default. Returns (old, new) or null.
    /// The caller skips changes that this program made itself.
    /// </summary>
    public static (AudioDevice Old, AudioDevice New)? ChangedByOther(string? oldDefaultId, IReadOnlySet<string> readyBefore, AudioSnapshot now, Flow flow)
    {
        if (oldDefaultId == null) return null;
        var current = now.Devices.FirstOrDefault(d => d.Flow == flow && d.IsDefault && d.IsReady);
        if (current == null || current.Id == oldDefaultId || !readyBefore.Contains(current.Id)) return null;
        var old = now.Devices.FirstOrDefault(d => d.Id == oldDefaultId && d.Flow == flow);
        return old is { IsReady: true } ? (old, current) : null;
    }

    /// <summary>
    /// Unplug note: the device Windows used for this direction is gone (not ready), and Windows now uses another one.
    /// Returns the new device, or null when nothing like that happened.
    /// </summary>
    public static AudioDevice? MovedAfterUnplug(string? oldDefaultId, AudioSnapshot now, Flow flow)
    {
        if (oldDefaultId == null) return null;
        var current = now.Devices.FirstOrDefault(d => d.Flow == flow && d.IsDefault && d.IsReady);
        if (current == null || current.Id == oldDefaultId) return null;
        var old = now.Devices.FirstOrDefault(d => d.Id == oldDefaultId);
        return old is { IsReady: true } ? null : current;
    }

    /// <summary>The card title: "New headset", "New mic", "New speaker", or "New devices" for a mix.</summary>
    public static string Title(IReadOnlyList<AudioDevice> devices)
    {
        if (devices.Count == 0) return "";
        if (devices.Any(d => d.FormFactor == FormFactor.Headset) || devices.Any(d => d.Flow == Flow.Input) && devices.Any(d => d.Flow == Flow.Output && d.IsOnEars))
            return "New headset";
        if (devices.All(d => d.Flow == Flow.Input)) return devices.Count == 1 ? "New mic" : "New mics";
        if (devices.All(d => d.Flow == Flow.Output))
            return devices.All(d => d.IsOnEars) ? "New headphones" : devices.Count == 1 ? "New speaker" : "New speakers";
        return "New devices";
    }
}
