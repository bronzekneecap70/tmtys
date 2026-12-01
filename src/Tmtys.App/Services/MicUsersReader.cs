using Microsoft.Win32;
using Tmtys.Core.Audio;

namespace Tmtys.App.Services;

/// <summary>
/// Reads the Windows mic privacy list (which apps used the mic, and when). READ ONLY: nothing is changed,
/// and nothing leaves the PC. The log gets only the number of apps.
/// </summary>
public static class MicUsersReader
{
    private const string Root = @"Software\Microsoft\Windows\CurrentVersion\CapabilityAccessManager\ConsentStore\microphone";

    public static IReadOnlyList<MicUser> Read()
    {
        var entries = new List<(string, long, long)>();
        try
        {
            using var root = Registry.CurrentUser.OpenSubKey(Root);
            if (root == null) return Array.Empty<MicUser>();
            foreach (var name in root.GetSubKeyNames())
            {
                if (name == "NonPackaged")
                {
                    using var nonPackaged = root.OpenSubKey(name);
                    if (nonPackaged == null) continue;
                    foreach (var app in nonPackaged.GetSubKeyNames()) Add(nonPackaged, app);
                }
                else Add(root, name);
            }
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException)
        {
            Log.Warn("Who Is Listening: " + ex.GetType().Name);
        }
        return MicUsers.From(entries);

        void Add(RegistryKey parent, string name)
        {
            using var key = parent.OpenSubKey(name);
            if (key == null) return;
            entries.Add((name, ToLong(key.GetValue("LastUsedTimeStart")), ToLong(key.GetValue("LastUsedTimeStop"))));
        }
    }

    private static long ToLong(object? value) => value switch { long l => l, int i => i, _ => 0 };
}
