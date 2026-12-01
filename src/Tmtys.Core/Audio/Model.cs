namespace Tmtys.Core.Audio;

/// <summary>Input (mic) or output (speakers, headset).</summary>
public enum Flow { Output, Input }

/// <summary>Windows device state, in plain words.</summary>
public enum DeviceState { Ready, TurnedOff, Unplugged, Missing }

/// <summary>What kind of device Windows says it is (when the driver tells).</summary>
public enum FormFactor { Unknown, Speakers, Headphones, Headset, Microphone, Other }

/// <summary>The three Windows "default" jobs. Sensei-family rule: "Use this one" sets all three.</summary>
public enum DeviceRole { Console, Multimedia, Communications }

/// <summary>One sound device as the program sees it. Volume is 0 to 1. Null volume: Windows did not tell.</summary>
public sealed record AudioDevice(
    string Id,
    string Name,
    Flow Flow,
    DeviceState State,
    FormFactor FormFactor,
    bool IsDefault,
    bool IsDefaultForChat,
    float? Volume,
    bool? Muted)
{
    public bool IsReady => State == DeviceState.Ready;

    /// <summary>A "device" that records what the PC plays (Stereo Mix and similar). As a mic it sends your game sound to chat.</summary>
    public bool IsLoopback =>
        Flow == Flow.Input &&
        (Name.Contains("Stereo Mix", StringComparison.OrdinalIgnoreCase) ||
         Name.Contains("What U Hear", StringComparison.OrdinalIgnoreCase) ||
         Name.Contains("Wave Out Mix", StringComparison.OrdinalIgnoreCase) ||
         Name.Contains("Loopback", StringComparison.OrdinalIgnoreCase));

    /// <summary>Headphones or a headset: the mic cannot hear what this device plays.</summary>
    public bool IsOnEars => FormFactor is FormFactor.Headphones or FormFactor.Headset ||
        Name.Contains("headphone", StringComparison.OrdinalIgnoreCase) ||
        Name.Contains("headset", StringComparison.OrdinalIgnoreCase) ||
        Name.Contains("earbuds", StringComparison.OrdinalIgnoreCase);
}

/// <summary>One app that has sound on an output device (the Windows volume mixer). Volume is 0 to 1.</summary>
public sealed record AppSound(int ProcessId, string Name, float Volume, bool Muted, bool IsSystemSounds);

/// <summary>The Windows microphone privacy setting (read only).</summary>
public enum MicPrivacy { Allowed, Blocked, Unknown }

/// <summary>Everything the checks need, read at one moment.</summary>
public sealed record AudioSnapshot(
    IReadOnlyList<AudioDevice> Devices,
    IReadOnlyList<AppSound> Apps,
    MicPrivacy MicPrivacy)
{
    public IEnumerable<AudioDevice> Outputs => Devices.Where(d => d.Flow == Flow.Output);
    public IEnumerable<AudioDevice> Inputs => Devices.Where(d => d.Flow == Flow.Input);
    public AudioDevice? DefaultOutput => Outputs.FirstOrDefault(d => d.IsDefault && d.IsReady);
    public AudioDevice? DefaultInput => Inputs.FirstOrDefault(d => d.IsDefault && d.IsReady);
}

/// <summary>
/// The only way the program reads or changes Windows sound. The Windows version uses the Windows Core Audio API;
/// tests use a fake. Every change is small and can be undone.
/// </summary>
public interface IAudioSystem
{
    AudioSnapshot Read();
    void SetDefault(string deviceId, IReadOnlyCollection<DeviceRole> roles);
    void SetVolume(string deviceId, float volume);
    void SetMuted(string deviceId, bool muted);
    /// <summary>Turns a device on or off in Windows (the same as Enable / Disable in the Windows sound window).</summary>
    void SetEnabled(string deviceId, bool enabled);
    void SetAppVolume(int processId, float volume);
    void SetAppMuted(int processId, bool muted);
    /// <summary>The device that Windows uses now for a job, or null.</summary>
    string? GetDefaultId(Flow flow, DeviceRole role);
}
