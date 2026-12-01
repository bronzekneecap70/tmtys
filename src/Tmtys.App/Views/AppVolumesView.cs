using System.Windows;
using System.Windows.Controls;
using Tmtys.App.Services;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>App volumes: each app that plays sound now, with its own volume and mute (the Windows volume mixer).</summary>
public sealed class AppVolumesView : StackPanel
{
    public AppVolumesView()
    {
        Loaded += (_, _) => { Shell.AudioChanged += Build; Build(); };
        Unloaded += (_, _) => Shell.AudioChanged -= Build;
    }

    private void Build()
    {
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        var snap = Shell.Read(fresh: true);
        var output = snap.DefaultOutput;
        Children.Add(Ui.Text(output != null
            ? $"Apps that play sound on \"{output.Name}\". Each app has its own volume, under the main volume."
            : "No speaker or headset found.", 13, muted: true, margin: new Thickness(0, 0, 0, 12)));

        var apps = snap.Apps.OrderBy(a => a.IsSystemSounds).ThenBy(a => a.Name).ToList();
        if (apps.Count == 0)
            Children.Add(Ui.Card(Ui.Heading("No app plays sound now"), Ui.Text("Start a game, a video or a chat. Then click Refresh.", muted: true)));

        foreach (var app in apps)
        {
            var percent = Ui.Text(Fix.Percent(app.Volume), 13, muted: true, margin: new Thickness(10, 0, 0, 0));
            var slider = new Slider { Minimum = 0, Maximum = 100, Value = Math.Round(app.Volume * 100), Width = 260, VerticalAlignment = VerticalAlignment.Center,
                IsMoveToPointEnabled = true, ToolTip = "Drag to change this app's volume. Only this app changes." };
            var pid = app.ProcessId;
            slider.ValueChanged += (_, e) =>
            {
                percent.Text = $"{Math.Round(e.NewValue)}%";
                try { Shell.Audio!.SetAppVolume(pid, (float)(e.NewValue / 100)); }
                catch (Exception ex) when (AudioErrors.Is(ex)) { }
            };
            var row = new WrapPanel();
            row.Children.Add(slider);
            row.Children.Add(percent);

            var tags = new WrapPanel();
            if (app.Muted) tags.Children.Add(Ui.Tag("MUTED", "PopRedBrush", "This app is muted in the Windows volume mixer."));
            if (app.IsSystemSounds) tags.Children.Add(Ui.Tag("WINDOWS", "PopBlueBrush", "Windows' own sounds (notifications, errors)."));

            var card = Ui.Card(Ui.Text(app.Name, 16, bold: true), tags, row);
            if (app.Muted)
                ((StackPanel)card.Child).Children.Add(Ui.Row(Ui.Button("Unmute this app", (_, _) => Shell.ApplyFix(new Fix.UnmuteApp(pid, app.Name)), main: true,
                    tooltip: "Turns this app's sound on. You can undo it.")));
            Children.Add(card);
        }
        Children.Add(Ui.Row(Ui.Button("Refresh", (_, _) => Build(), tooltip: "Read the apps again.")));
    }
}
