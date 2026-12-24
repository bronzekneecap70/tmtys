namespace Tmtys.Core;

/// <summary>
/// The "What's New" pop-up (family rule 24): after each update, one time, a short list of what changed.
/// Not at the first start on a PC (then everything is new), and not in the layout screenshots.
/// </summary>
public static class WhatsNew
{
    /// <summary>The notes for each version, newest first. Keep them short: one line per change.</summary>
    public static readonly (string Version, string[] Lines)[] Notes =
    {
        ("1.1.4", new[]
        {
            "Now built on .NET 10, Microsoft's current long-term version, so it gets Windows security fixes again (support for .NET 8 ended in November 2026).",
        }),
        ("1.1.3", new[]
        {
            "\"Start with Windows\" starts me hidden in the tray again, as it should. Before, my window opened.",
            "When you start me a second time, the open copy comes to the front, with no error in the background.",
        }),
        ("1.1.2", new[]
        {
            "Headphone Test: when Windows spatial sound (for example Windows Sonic) is on, I use it again for real 3D places. Before, the test always used the stereo estimate.",
        }),
        ("1.1.1", new[]
        {
            "The \"Unplugged\" note no longer comes up when you click Turn off (or Undo) in this program. Nothing was unplugged then.",
            "The update window shows the list of changes as plain text.",
            "This \"What's New\" pop-up after each update.",
        }),
    };

    /// <summary>
    /// The lines to show at this start, or an empty list. <paramref name="lastSeen"/> is the version whose pop-up the
    /// user saw (null: the user came from 1.1.0 or older, so only this version's lines show).
    /// </summary>
    public static IReadOnlyList<string> LinesFor(string current, string? lastSeen, bool firstStart)
    {
        if (firstStart || lastSeen == current) return Array.Empty<string>();
        return Notes.Where(n => !Release.IsNewer(n.Version, current)
                && (lastSeen == null ? n.Version == current : Release.IsNewer(n.Version, lastSeen)))
            .SelectMany(n => n.Lines).ToList();
    }

    /// <summary>The pop-up text: one bullet per line.</summary>
    public static string Text(IEnumerable<string> lines) =>
        string.Join("\n", lines.Select(l => "• " + l)) + "\n\nThe full list is in the change log on the GitHub page.";
}
