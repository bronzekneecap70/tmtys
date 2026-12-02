using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tmtys.App.Services;
using Tmtys.Core;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Who Is Listening (Mic Test): the apps that use the mic now, and the apps that used it before (with the time),
/// from the Windows mic privacy list and the Windows sound sessions. Read only. Step-by-step help to pick the right mic in Discord, Teams, Zoom and Steam.
/// The list updates every 3 seconds while the tab is open.
/// </summary>
public sealed class WhoIsListeningView : StackPanel
{
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(3) };
    private string? _openHelp;
    private string _shown = "";

    public WhoIsListeningView()
    {
        _timer.Tick += (_, _) => Build(false);
        Loaded += (_, _) =>
        {
            Build(true);
            _timer.Start();
            Shell.Say?.Invoke(EarlQuotes.WhoIsListening);
        };
        Unloaded += (_, _) => _timer.Stop();
    }

    private const int ShortList = 6;

    /// <summary>Layout screenshots only: a sample list instead of the real one.</summary>
    public static IReadOnlyList<MicUser>? Preview { get; set; }
    private bool _showAll;

    private void Build(bool force)
    {
        var users = Preview ?? MicUsersReader.Read();
        var now = DateTime.Now;
        var key = string.Join("|", users.Select(u => u.Name + MicUsers.When(u, now) + u.Mic)) + _openHelp + _showAll;
        if (!force && key == _shown) return; // nothing changed: keep the page still
        _shown = key;
        if (force) Log.Info($"Who Is Listening: {users.Count} apps, {users.Count(u => u.InUse)} in use");

        Children.Clear();
        var inUse = users.Where(u => u.InUse).ToList();
        var before = users.Where(u => !u.InUse).ToList();

        // 1. Now
        var nowCard = Ui.Card(Ui.Heading(inUse.Count switch { 0 => "No app uses your mic now", 1 => "1 app uses your mic now", _ => $"{inUse.Count} apps use your mic now" }),
            Ui.Short("An app shows here only while it uses the mic, for example in a call.",
                "I read the Windows mic privacy list and the Windows sound sessions. I change nothing, and nothing leaves your PC. Only the program name is shown. The list updates every 3 seconds."));
        var nowBody = (StackPanel)nowCard.Child;
        if (inUse.Count == 0)
            nowBody.Children.Add(Ui.Text("Join a call in your chat app (or start its mic test). The app shows here in a few seconds.", 13, muted: true));
        foreach (var user in inUse)
        {
            var row = new WrapPanel { Margin = new Thickness(0, 4, 0, 0) };
            row.Children.Add(Ui.Tag("LISTENING NOW", "PopRedBrush", "This app has the mic open now."));
            row.Children.Add(Ui.Text(user.Name, 15, bold: true, margin: new Thickness(4, 1, 10, 0)));
            if (user.Mic != null)
                row.Children.Add(Ui.Text("uses: " + user.Mic, 13, muted: true, margin: new Thickness(0, 3, 8, 0)));
            if (user.OtherMic)
                row.Children.Add(Ui.Tag("OTHER MIC", "PopYellowBrush",
                    $"{user.Name} records from a different mic than the one Windows uses. If people cannot hear you, pick your mic inside {user.Name}" +
                    (user.HelpKey != null ? " (the steps are below)." : ".")));
            nowBody.Children.Add(row);
        }
        Children.Add(nowCard);

        // 2. Before: name on the left, time on the right, short list first.
        if (before.Count > 0)
        {
            var card = Ui.Card(Ui.Text("Used the mic before", 15, bold: true, margin: new Thickness(0, 0, 0, 6)));
            var body = (StackPanel)card.Child;
            foreach (var user in _showAll ? before : before.Take(ShortList))
            {
                var row = new DockPanel { Margin = new Thickness(0, 3, 0, 3) };
                var when = Ui.Text(MicUsers.When(user, now), 13, muted: true, margin: new Thickness(12, 0, 0, 0));
                DockPanel.SetDock(when, Dock.Right);
                row.Children.Add(when);
                row.Children.Add(Ui.Text(user.Name, 14));
                body.Children.Add(row);
            }
            if (before.Count > ShortList)
                body.Children.Add(Ui.Row(Ui.Button(_showAll ? "Show less" : $"Show all ({before.Count})", (_, _) => { _showAll = !_showAll; Build(true); })));
            Children.Add(card);
        }

        // 3. Help for the 4 chat apps (one place only, so the page has no repeated buttons).
        var help = Ui.Card(Ui.Heading("Pick the mic in your chat app"),
            Ui.Text("A chat app can use a different mic than Windows. Pick your app for the steps. I do not change the app myself.", 13, muted: true));
        var hb = (StackPanel)help.Child;
        var buttons = Ui.Row();
        foreach (var app in MicUsers.Help.Keys)
        {
            var a = app;
            buttons.Children.Add(Ui.Button(app, (_, _) => { _openHelp = _openHelp == a ? null : a; Build(true); }, main: _openHelp == a));
        }
        hb.Children.Add(buttons);
        if (_openHelp != null) hb.Children.Add(Steps(_openHelp));
        Children.Add(help);
    }

    private static UIElement Steps(string app)
    {
        var steps = MicUsers.Help[app];
        return Ui.Text(string.Join("\n", steps.Select((s, i) => $"{i + 1}. {s}")), 13, margin: new Thickness(0, 6, 0, 8));
    }
}
