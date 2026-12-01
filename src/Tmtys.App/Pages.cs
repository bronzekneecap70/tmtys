namespace Tmtys.App;

/// <summary>
/// One page: its name, its pop color, one short line under the title, and the details for the ⓘ hover mark.
/// ShowLine false: the page's first card already says it (the line is still the sidebar tooltip).
/// Settings is not a sidebar tab: the gear next to the Online/Offline sign opens it.
/// </summary>
public sealed record Page(string Name, string Pop, string Line, string More, bool ShowLine = true);

public static class Pages
{
    public static readonly IReadOnlyList<Page> All = new[]
    {
        new Page("Quick Check", "PopGreenBrush", "One click before a game or a call: are your mic and sound ready?",
            "Listens to your mic for 3 seconds (only the level, nothing is saved) and checks mute, volume, the mic privacy setting and the devices for chat apps. Fixes happen only after you click, with Undo.", ShowLine: false),
        new Page("My Devices", "PopRedBrush", "Your mics and speakers. Pick the one Windows uses.",
            "Windows uses one default mic and one default speaker or headset. \"Use this one\" changes the default. You can undo it."),
        new Page("Setups", "PopYellowBrush", "Save your sound for gaming, meetings or music. Switch in one click.",
            "A setup keeps the mic, the speaker or headset and their volumes. \"Use\" puts them all back. The blue Undo puts your old sound back. The tray menu has your setups too."),
        new Page("Mic Test", "PopYellowBrush", "Talk, see the level, and hear yourself back.",
            "The 5 second recording stays in memory only. It is never saved and it is deleted after you hear it."),
        new Page("Headphone Test", "PopGreenBrush", "A sound from 6 places: left, right, front, back, up and down.",
            "Left and right find a broken side. Front, back, up and down are real with Windows spatial sound (for example Windows Sonic), and an estimate on plain stereo."),
        new Page("Fix My Problem", "PopBlueBrush", "Pick your problem. I check the usual causes.",
            "Fixes happen only after you click, and every fix has an Undo. Lines I cannot see from Windows are marked \"Check yourself\"."),
        new Page("App Volumes", "PopRedBrush", "The volume of each app that plays sound now.",
            "Only the volume inside Windows changes. The app's own settings stay the same."),
    };

    public static readonly Page Settings = new("Settings", "PopYellowBrush", "Look, Earl, logs, reports and About.",
        "Your choices are saved on this PC only.", ShowLine: false);
}
