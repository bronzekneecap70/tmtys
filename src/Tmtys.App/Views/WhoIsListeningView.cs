using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tmtys.App.Services;
using Tmtys.Core;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Who Is Listening (Mic Test): the apps that use the mic now, and the apps that used it before (with the time),
/// from the Windows mic privacy list. Read only. Step-by-step help to pick the right mic in Discord, Teams, Zoom and Steam.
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

    private void Build(bool force)
    {
        var users = MicUsersReader.Read();
        var now = DateTime.Now;
        var key = string.Join("|", users.Select(u => u.Name + MicUsers.When(u, now))) + _openHelp;
        if (!force && key == _shown) return; // nothing changed: keep the page still
        _shown = key;
        if (force) Log.Info($"Who Is Listening: {users.Count} apps, {users.Count(u => u.InUse)} in use");

        Children.Clear();
        var inUse = users.Where(u => u.InUse).ToList();
        var card = Ui.Card(Ui.Heading(inUse.Count switch { 0 => "No app listens to your mic now", 1 => "1 app listens to your mic now", _ => $"{inUse.Count} apps listen to your mic now" }),
            Ui.Short("From the Windows mic privacy list. I only read it.", "Windows keeps this list for each app that asked for the mic. I change nothing, and nothing leaves your PC. Only the program name is shown."));
        var body = (StackPanel)card.Child;
        if (users.Count == 0) body.Children.Add(Ui.Text("Windows has no app in the list yet.", 13, muted: true));
        foreach (var user in users.Take(12))
        {
            var row = Ui.Row();
            if (user.InUse) row.Children.Add(Ui.Tag("LISTENING NOW", "PopRedBrush", "This app has the mic open now."));
            row.Children.Add(Ui.Text(user.Name, 14, bold: user.InUse, margin: new Thickness(0, 0, 10, 0)));
            row.Children.Add(Ui.Text(MicUsers.When(user, now), 13, muted: true, margin: new Thickness(0, 0, 10, 0)));
            if (user.HelpKey is { } help)
                row.Children.Add(Ui.Button(_openHelp == help ? "Hide help" : "Pick the mic in " + help, (_, _) => { _openHelp = _openHelp == help ? null : help; Build(true); },
                    tooltip: $"Step by step: how to pick your mic inside {help}. I do not change {help} myself."));
            body.Children.Add(row);
            if (_openHelp == user.HelpKey && user.HelpKey != null) body.Children.Add(Steps(user.HelpKey));
        }
        Children.Add(card);

        // Help for the 4 chat apps, also when they are not in the list yet.
        var others = MicUsers.Help.Keys.Where(k => !users.Any(u => u.HelpKey == k)).ToList();
        if (others.Count > 0)
        {
            var help = Ui.Card(Ui.Heading("Pick the mic in your chat app"),
                Ui.Text("A chat app can use a different mic than Windows. Pick your app for the steps.", 13, muted: true));
            var hb = (StackPanel)help.Child;
            var buttons = Ui.Row();
            foreach (var app in others)
            {
                var a = app;
                buttons.Children.Add(Ui.Button(app, (_, _) => { _openHelp = _openHelp == a ? null : a; Build(true); }, main: _openHelp == a));
            }
            hb.Children.Add(buttons);
            if (_openHelp != null && others.Contains(_openHelp)) hb.Children.Add(Steps(_openHelp));
            Children.Add(help);
        }
    }

    private static UIElement Steps(string app)
    {
        var steps = MicUsers.Help[app];
        return Ui.Text(string.Join("\n", steps.Select((s, i) => $"{i + 1}. {s}")), 13, margin: new Thickness(0, 6, 0, 8));
    }
}
