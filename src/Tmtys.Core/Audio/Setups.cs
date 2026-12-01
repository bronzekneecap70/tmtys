namespace Tmtys.Core.Audio;

/// <summary>
/// A saved setup: the mic and the speaker or headset that Windows uses, with their volumes.
/// "Use" puts them all back in one click, and one Undo puts the whole setup back.
/// Saved on this PC only (Windows device ids and names stay on the PC).
/// </summary>
public sealed class Setup
{
    public string Name { get; set; } = "";
    /// <summary>One of the 8 pixel icons (<see cref="Setups.Icons"/>).</summary>
    public int Icon { get; set; }
    public string? MicId { get; set; }
    public string? MicName { get; set; }
    public float? MicVolume { get; set; }
    public string? SpeakerId { get; set; }
    public string? SpeakerName { get; set; }
    public float? SpeakerVolume { get; set; }

    public bool IsSaved => MicId != null || SpeakerId != null;
}

public static class Setups
{
    /// <summary>The 8 pixel icons a setup can have (names for the hover text and the log).</summary>
    public static readonly string[] Icons = { "Controller", "Headset", "Briefcase", "Music note", "Movie", "Microphone", "Moon", "Star" };

    /// <summary>The 3 setups of a new user: Gaming, Meeting, Music (empty until saved).</summary>
    public static List<Setup> Defaults() => new()
    {
        new Setup { Name = "Gaming", Icon = 0 },
        new Setup { Name = "Meeting", Icon = 2 },
        new Setup { Name = "Music", Icon = 3 },
    };

    /// <summary>Saves what Windows uses now into the setup (the name and icon stay).</summary>
    public static void SaveNow(Setup setup, AudioSnapshot now)
    {
        var mic = now.DefaultInput;
        var speaker = now.DefaultOutput;
        setup.MicId = mic?.Id;
        setup.MicName = mic?.Name;
        setup.MicVolume = mic?.Volume;
        setup.SpeakerId = speaker?.Id;
        setup.SpeakerName = speaker?.Name;
        setup.SpeakerVolume = speaker?.Volume;
    }

    /// <summary>What is missing to use the setup now (a device that is unplugged or turned off), or null when it can be used.</summary>
    public static string? Missing(Setup setup, AudioSnapshot now)
    {
        var missing = new List<string>();
        if (setup.MicId != null && !now.Devices.Any(d => d.Id == setup.MicId && d.IsReady)) missing.Add($"the mic \"{setup.MicName}\"");
        if (setup.SpeakerId != null && !now.Devices.Any(d => d.Id == setup.SpeakerId && d.IsReady)) missing.Add($"\"{setup.SpeakerName}\"");
        return missing.Count == 0 ? null : "Plug in or turn on " + string.Join(" and ", missing) + " first.";
    }

    /// <summary>True when Windows uses exactly this setup now (devices and volumes within 2%).</summary>
    public static bool IsActive(Setup setup, AudioSnapshot now)
    {
        if (!setup.IsSaved) return false;
        bool Same(string? id, float? volume, AudioDevice? current) =>
            id == null || current != null && current.Id == id && (volume == null || current.Volume == null || Math.Abs(volume.Value - current.Volume.Value) < 0.02f);
        return Same(setup.MicId, setup.MicVolume, now.DefaultInput) && Same(setup.SpeakerId, setup.SpeakerVolume, now.DefaultOutput);
    }
}
