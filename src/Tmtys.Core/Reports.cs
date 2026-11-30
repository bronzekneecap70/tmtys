namespace Tmtys.Core;

/// <summary>
/// "Report a bug" and "Request a feature". They go through the family relay (the same small Cloudflare
/// Worker as Settings Sensei) into the owner's private inbox. The app name is in the title, so the owner
/// can see which program it is from. Only the text the user sees is sent: nothing else.
/// </summary>
public static class Reports
{
    public const string AppTag = "TMTYS";
    public const int MaxTitle = 80;
    public const int MaxText = 3000;

    /// <summary>A message for the user when the text is too short for the relay, or null when it is OK.</summary>
    public static string? Problem(string title, string text)
    {
        if (title.Trim().Length < 3) return "Please write a short title (3 letters or more).";
        if (text.Trim().Length < 10) return "Please write a bit more (10 letters or more).";
        return null;
    }

    public static string Clean(string s, int max)
    {
        var t = new string(s.Where(c => c == '\n' || c == '\t' || !char.IsControl(c)).ToArray()).Trim();
        return t.Length > max ? t[..max] : t;
    }

    /// <summary>The relay path and JSON body for a bug report.</summary>
    public static (string Path, object Body) Bug(string title, string text, string version) =>
        ("/report", new
        {
            report = Clean($"[Take Me To Your Speaker {version}]\n{Clean(title, MaxTitle)}\n\n{text}", MaxText + 200),
            code = AppTag,
        });

    /// <summary>The relay path and JSON body for a feature request.</summary>
    public static (string Path, object Body) Feature(string title, string text, string version) =>
        ("/idea", new
        {
            title = Clean($"{AppTag}: {title}", MaxTitle),
            idea = Clean(text, MaxText),
            version = $"tmtys {version}",
        });
}
