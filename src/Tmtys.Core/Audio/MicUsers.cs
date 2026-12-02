namespace Tmtys.Core.Audio;

/// <summary>One app that used the mic: from the Windows mic privacy list (read only).</summary>
public sealed record MicUser(string Name, bool InUse, DateTime? LastUsed, string? HelpKey);

/// <summary>
/// "Who Is Listening": the apps that Windows lists under mic privacy, with "in use now" and the last time.
/// Windows keeps one entry per app (key name) with two times: start and stop of the last use (FILETIME, UTC).
/// Stop = 0 means the app uses the mic now. Only the program file name is shown: never a folder path
/// (a path has the user name in it).
/// </summary>
public static class MicUsers
{
    private static readonly (string Match, string Name, string? Help)[] Known =
    {
        ("discord", "Discord", "Discord"), ("ms-teams", "Microsoft Teams", "Teams"), ("msteams", "Microsoft Teams", "Teams"),
        ("teams", "Microsoft Teams", "Teams"), ("zoom", "Zoom", "Zoom"), ("steamwebhelper", "Steam", "Steam"), ("steam", "Steam", "Steam"),
        ("obs64", "OBS Studio", null), ("chrome", "Google Chrome", null), ("msedge", "Microsoft Edge", null), ("firefox", "Firefox", null),
        ("windowscamera", "Windows Camera", null), ("soundrecorder", "Sound Recorder", null), ("skype", "Skype", null),
        ("slack", "Slack", null), ("nvidia", "NVIDIA app", null), ("whatsapp", "WhatsApp", null),
    };

    /// <summary>Step-by-step help to pick the right mic inside the app (the program never changes other apps).</summary>
    public static readonly IReadOnlyDictionary<string, string[]> Help = new Dictionary<string, string[]>
    {
        ["Discord"] = new[] { "Click the gear (User Settings) at the bottom left.", "Open \"Voice & Video\".", "Under \"Input Device\", pick your mic. \"Default\" means the Windows mic.", "Click \"Let's Check\" and talk: the bar must move." },
        ["Teams"] = new[] { "Click the three dots (...) next to your picture, then \"Settings\".", "Open \"Devices\" (or \"Audio\").", "Under \"Microphone\", pick your mic.", "Use \"Make a test call\" to hear yourself." },
        ["Zoom"] = new[] { "Open Zoom, click your picture, then \"Settings\".", "Open \"Audio\".", "Under \"Microphone\", pick your mic.", "Click \"Test Mic\" and talk." },
        ["Steam"] = new[] { "In Steam, open \"Steam\" > \"Settings\".", "Open \"Voice\".", "Under \"Voice Input Device\", pick your mic.", "Click \"Test Microphone\" and talk." },
    };

    /// <summary>Makes the list from the raw Windows entries: (key name, start FILETIME, stop FILETIME).</summary>
    public static IReadOnlyList<MicUser> From(IEnumerable<(string Key, long Start, long Stop)> entries)
    {
        var list = new List<MicUser>();
        foreach (var (key, start, stop) in entries)
        {
            if (start <= 0 && stop <= 0) continue; // allowed, never used
            var (name, help) = NameOf(key);
            var inUse = start > 0 && stop == 0;
            DateTime? last = inUse ? null : stop > 0 ? DateTime.FromFileTimeUtc(stop) : null;
            list.Add(new MicUser(name, inUse, last, help));
        }
        // One line per app name: in use wins, else the newest time.
        return list.GroupBy(u => u.Name)
            .Select(g => g.OrderByDescending(u => u.InUse).ThenByDescending(u => u.LastUsed).First())
            .OrderByDescending(u => u.InUse).ThenByDescending(u => u.LastUsed).ToList();
    }

    /// <summary>
    /// Adds the apps that record from a mic now (Windows sound sessions) to the privacy list. Some apps (for example
    /// Discord in a call) show up only here, or show here first. An app found in both is marked "in use now".
    /// </summary>
    public static IReadOnlyList<MicUser> WithActive(IReadOnlyList<MicUser> fromPrivacy, IEnumerable<string> activeProgramNames)
    {
        var list = fromPrivacy.ToList();
        foreach (var program in activeProgramNames.Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var (name, help) = NameOf(program);
            var i = list.FindIndex(u => u.Name == name);
            if (i >= 0) list[i] = list[i] with { InUse = true, LastUsed = null };
            else list.Add(new MicUser(name, true, null, help));
        }
        return list.OrderByDescending(u => u.InUse).ThenByDescending(u => u.LastUsed).ToList();
    }

    /// <summary>A short readable name from a Windows key (a path with # instead of \, or a store app id).</summary>
    public static (string Name, string? Help) NameOf(string key)
    {
        var file = key.Split('#', '\\').Last();
        if (file.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) file = file[..^4];
        var underscore = file.IndexOf('_');
        if (underscore > 0) file = file[..underscore]; // store app: "Publisher.App_hash"
        var lower = file.ToLowerInvariant();
        foreach (var (match, name, help) in Known)
            if (lower.Contains(match)) return (name, help);
        var dot = file.LastIndexOf('.');
        if (dot > 0 && dot < file.Length - 1) file = file[(dot + 1)..]; // "Microsoft.WindowsCamera" -> "WindowsCamera"
        return (file, null);
    }

    /// <summary>"in use now", "5 minutes ago", "today 14:05", "yesterday", "3 days ago", or a date.</summary>
    public static string When(MicUser user, DateTime nowLocal)
    {
        if (user.InUse) return "in use now";
        if (user.LastUsed is not { } utc) return "used before";
        var t = utc.ToLocalTime();
        var ago = nowLocal - t;
        if (ago.TotalMinutes < 1) return "just now";
        if (ago.TotalMinutes < 60) return $"{(int)ago.TotalMinutes} min ago";
        if (t.Date == nowLocal.Date) return "today " + t.ToString("HH:mm");
        if (t.Date == nowLocal.Date.AddDays(-1)) return "yesterday";
        if (ago.TotalDays < 7) return $"{(int)ago.TotalDays} days ago";
        return t.ToString("yyyy-MM-dd");
    }
}
