namespace Tmtys.App;

/// <summary>One sidebar tab: plain name, small space title, its pop color, and a hover text.</summary>
public sealed record Page(string Name, string SpaceTitle, string Pop, string Tip);

public static class Pages
{
    public static readonly IReadOnlyList<Page> All = new[]
    {
        new Page("My devices", "Earthling Gear", "PopRedBrush", "Your mics, speakers and headsets, and which ones Windows uses now."),
        new Page("Mic test", "Testing 1, 2, 3", "PopYellowBrush", "Talk and see if your mic hears you. Hear yourself back. Check your mic level."),
        new Page("Speaker test", "Can You Hear Me Now", "PopGreenBrush", "Play a test beep on the left, then on the right."),
        new Page("Fix my problem", "Repair Bay", "PopBlueBrush", "Pick your problem. Earl checks the usual causes and tells you the fix."),
        new Page("App volumes", "Sound Board", "PopRedBrush", "The volume of each app that plays sound now."),
        new Page("Settings", "Ship Settings", "PopYellowBrush", "Dark mode, Earl, and information about the program."),
    };
}
