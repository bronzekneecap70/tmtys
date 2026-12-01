using System.Windows;
using System.Windows.Controls;
using Tmtys.App.Controls;
using Tmtys.App.Services;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Setups: 3 saved sound setups (Gaming, Meeting, Music by default). "Save what I use now" keeps the mic, the speaker
/// or headset and their volumes. "Use" puts them all back in one click; the blue Undo puts the old sound back.
/// Each setup can get a new name and one of 8 pixel icons.
/// </summary>
public sealed class SetupsView : StackPanel
{
    private int? _editing;

    public SetupsView()
    {
        Loaded += (_, _) => { Shell.AudioChanged += Build; Build(); };
        Unloaded += (_, _) => Shell.AudioChanged -= Build;
    }

    private void Build()
    {
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        var now = Shell.Read();
        var setups = App.Settings.Setups;
        for (var i = 0; i < setups.Count; i++) Children.Add(Card(i, setups[i], now));
    }

    private Border Card(int index, Setup setup, AudioSnapshot now)
    {
        var icon = new PixelIcon { Index = setup.Icon, Scale = 3, Margin = new Thickness(0, 2, 12, 0), VerticalAlignment = VerticalAlignment.Center,
            ToolTip = Setups.Icons[Math.Clamp(setup.Icon, 0, Setups.Icons.Length - 1)] };
        var title = Ui.Row(icon, Ui.Text(setup.Name, 17, bold: true));
        if (Setups.IsActive(setup, now)) title.Children.Add(Ui.Tag("IN USE", "PopGreenBrush", "Windows uses this setup now: the same mic, speaker or headset and volumes."));
        var missing = setup.IsSaved ? Setups.Missing(setup, now) : null;
        if (missing != null) title.Children.Add(Ui.Tag("NOT PLUGGED IN", "PopYellowBrush", missing));

        string Line(string kind, string? name, float? volume) => name == null ? $"{kind}: not saved" : $"{kind}: {name}" + (volume is { } v ? $" ({Fix.Percent(v)})" : "");
        var details = setup.IsSaved
            ? Ui.Text(Line("Mic", setup.MicName, setup.MicVolume) + "\n" + Line("Sound", setup.SpeakerName, setup.SpeakerVolume), 13, muted: true, margin: new Thickness(0, 4, 0, 0))
            : Ui.Text("Not saved yet. Set up your sound, then click \"Save what I use now\".", 13, muted: true, margin: new Thickness(0, 4, 0, 0));

        var use = Ui.Button("Use", (_, _) => Use(setup), main: true,
            tooltip: missing ?? "Windows uses this mic and this speaker or headset (for all sound and for chat) at the saved volumes. The blue Undo puts your old sound back.");
        use.IsEnabled = setup.IsSaved && missing == null;
        var save = Ui.Button("Save what I use now", (_, _) => Save(setup), main: !setup.IsSaved, tooltip: "Keeps the mic and the speaker or headset that Windows uses now, with their volumes.");
        var edit = Ui.Button(_editing == index ? "Done" : "Name and icon", (_, _) => { _editing = _editing == index ? null : index; Build(); },
            tooltip: "Give this setup a new name and a pixel icon.");
        // A setup that is not saved yet has nothing to use: "Save" is its first button.
        var card = Ui.Card(title, details, setup.IsSaved ? Ui.Row(use, save, edit) : Ui.Row(save, edit));
        if (_editing == index) ((StackPanel)card.Child).Children.Add(Editor(setup));
        return card;
    }

    private UIElement Editor(Setup setup)
    {
        var panel = new StackPanel { Margin = new Thickness(0, 12, 0, 0) };
        var name = new TextBox { Text = setup.Name, MaxLength = 24, MinWidth = 220, FontSize = 14, HorizontalAlignment = HorizontalAlignment.Left, ToolTip = "Up to 24 letters." };
        name.LostKeyboardFocus += (_, _) => Rename(setup, name.Text);
        name.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) { Rename(setup, name.Text); _editing = null; Build(); } };
        panel.Children.Add(Ui.Text("Name", 13, muted: true));
        panel.Children.Add(name);
        panel.Children.Add(Ui.Text("Icon", 13, muted: true, margin: new Thickness(0, 10, 0, 0)));
        var icons = new WrapPanel();
        for (var i = 0; i < Setups.Icons.Length; i++)
        {
            var index = i;
            var button = new Button { Content = new PixelIcon { Index = i, Scale = 3 }, Margin = new Thickness(0, 6, 8, 0), Padding = new Thickness(8, 6, 8, 6),
                ToolTip = Setups.Icons[i] };
            button.SetResourceReference(StyleProperty, setup.Icon == i ? "MainButton" : "GhostButton");
            button.Click += (_, _) => { Rename(setup, name.Text); setup.Icon = index; App.SaveSettings(); Build(); };
            icons.Children.Add(button);
        }
        panel.Children.Add(icons);
        return panel;
    }

    private static void Rename(Setup setup, string text)
    {
        var clean = text.Trim();
        if (clean.Length == 0 || clean == setup.Name) return;
        setup.Name = clean;
        App.SaveSettings();
    }

    private void Save(Setup setup)
    {
        var now = Shell.Read(fresh: true);
        if (now.DefaultInput == null && now.DefaultOutput == null) { MessageDialog.Show(Window.GetWindow(this)!, "Nothing to save", "Windows uses no mic and no speaker now."); return; }
        if (setup.IsSaved && !MessageDialog.Ask(Window.GetWindow(this)!, $"Save over \"{setup.Name}\"?",
                "The old devices and volumes of this setup are replaced by what Windows uses now.", "Save over it", "Keep the old one"))
            return;
        Setups.SaveNow(setup, now);
        App.SaveSettings();
        Log.Info("Setup saved");
        MessageDialog.Show(Window.GetWindow(this)!, "Saved", $"\"{setup.Name}\" now has:\nMic: {setup.MicName ?? "none"}\nSound: {setup.SpeakerName ?? "none"}");
        Build();
    }

    public static void Use(Setup setup, bool quiet = false)
    {
        Log.Info("Setup used");
        Shell.ApplyFix(new Fix.UseSetup(setup), quiet);
    }
}
