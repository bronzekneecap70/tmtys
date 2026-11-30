namespace Tmtys.App;

/// <summary>One sidebar tab: plain name, small space title, its pop color, and its subtabs.</summary>
public sealed record Page(string Name, string SpaceTitle, string Pop, string Tip, IReadOnlyList<SubPage> SubPages);

/// <summary>One subtab and what it will show (Part 1 shows this text as a placeholder).</summary>
public sealed record SubPage(string Name, string Shows);

public static class Pages
{
    public static readonly IReadOnlyList<Page> All = new[]
    {
        new Page("My devices", "Earthling Gear", "PopRedBrush", "Your mics, speakers and headsets, and which ones Windows uses now.", new[]
        {
            new SubPage("Mics", "Each mic on this PC. A star shows the one Windows uses now. Click \"Use this one\" to change it. You can undo."),
            new SubPage("Speakers and headsets", "Each speaker and headset. A star shows the one Windows uses now. Click \"Use this one\" to change it. You can undo."),
        }),
        new Page("Mic test", "Testing 1, 2, 3", "PopYellowBrush", "Talk and see if your mic hears you.", new[]
        {
            new SubPage("Level and recording", "A live level bar while you talk. Record 5 seconds and hear it back. The recording is never saved."),
            new SubPage("Mic level helper", "Tells you if your mic is too quiet, good, too loud, or has too much background noise."),
        }),
        new Page("Speaker test", "Can You Hear Me Now", "PopGreenBrush", "Play a test sound on the left, then on the right.", new[]
        {
            new SubPage("Left and right", "Plays a sound on the left, then on the right. You answer \"I heard it\" or \"I did not\"."),
        }),
        new Page("Fix my problem", "Repair Bay", "PopBlueBrush", "Pick your problem. Earl checks the usual causes and tells you the fix.", new[]
        {
            new SubPage("Nobody hears me", "Checks: mic muted, wrong mic, mic blocked by the Windows privacy setting, mic volume at zero, mic unplugged."),
            new SubPage("I hear nothing", "Checks: sound muted, wrong speaker or headset, volume at zero, device unplugged, app volume at zero."),
            new SubPage("Too quiet", "Checks: device volume, app volume, and mic level."),
            new SubPage("Echo", "Checks: speakers that your mic can hear, and \"Listen to this device\"."),
            new SubPage("Friends hear my game", "Checks: the mic picks up your speakers, or the wrong mic is used."),
        }),
        new Page("App volumes", "Sound Board", "PopRedBrush", "The volume of each app that plays sound now.", new[]
        {
            new SubPage("Now playing", "Each app that plays sound now (game, chat, browser), with its own volume and mute."),
        }),
        new Page("Settings", "Ship Settings", "PopYellowBrush", "Dark mode, Earl, and information about the program.", Array.Empty<SubPage>()),
    };
}
