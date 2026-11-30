using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Tmtys.Core;
using Tmtys.Core.Audio;
using Tmtys.App.Views;

namespace Tmtys.App;

public partial class MainWindow : Window
{
    private CheckBox? _settingsDark;

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = $"Version {VersionString} (not released)";
        DarkSwitch.IsChecked = App.Settings.DarkMode;
        Corner.Visibility = App.Settings.ShowEarl ? Visibility.Visible : Visibility.Collapsed;
        App.ThemeChanged += () =>
        {
            DarkSwitch.IsChecked = App.Settings.DarkMode;
            if (_settingsDark != null) _settingsDark.IsChecked = App.Settings.DarkMode;
        };
        SourceInitialized += (_, _) => App.SetDarkTitleBar(this, App.Settings.DarkMode);
        Shell.Owner = this;
        Shell.Say = text => { if (Corner.IsVisible) Corner.Say(text); };
        Shell.UndoChanged += UpdateUndo;
        Closed += (_, _) => Shell.Stop();
        Shell.Start();
        UpdateUndo();
        BuildNav();
    }

    public static string VersionString
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return $"{v?.Major}.{v?.Minor}.{v?.Build}";
        }
    }

    private Brush Res(string key) => (Brush)FindResource(key);

    private void BuildNav()
    {
        var first = true;
        foreach (var page in Pages.All)
        {
            var label = new StackPanel();
            label.Children.Add(new TextBlock { Text = page.Name, FontSize = 15, FontWeight = FontWeights.SemiBold });
            var space = new TextBlock { Text = page.SpaceTitle, FontSize = 11, FontFamily = (FontFamily)FindResource("TitleFont") };
            space.SetResourceReference(TextBlock.ForegroundProperty, "BrownBrush");
            label.Children.Add(space);
            var button = new RadioButton { Content = label, GroupName = "Nav", Style = (Style)FindResource("NavButton"), ToolTip = page.Tip };
            button.SetResourceReference(Control.BorderBrushProperty, page.Pop);
            var p = page;
            var sayHello = !first;
            button.Checked += (_, _) => ShowPage(p, sayHello);
            Nav.Children.Add(button);
            if (first) { button.IsChecked = true; first = false; }
        }
    }

    private void ShowPage(Page page, bool sayHello)
    {
        PageTitle.Text = page.Name;
        PageSpace.Text = page.SpaceTitle;
        PageBody.Content = page.Name switch
        {
            "My devices" => Ui.Tabs(("Mics", () => new DevicesView(Flow.Input)), ("Speakers and headsets", () => new DevicesView(Flow.Output))),
            "Mic test" => Ui.Tabs(("Level and recording", () => new MicTestView(helper: false)), ("Mic level helper", () => new MicTestView(helper: true))),
            "Speaker test" => Ui.Tabs(("Left and right", () => new SpeakerTestView())),
            "Fix my problem" => Ui.Tabs(Enum.GetValues<Problem>().Select(p => (Diagnose.Names[p], (Func<UIElement>)(() => new FixView(p)))).ToArray()),
            "App volumes" => Ui.Tabs(("Now playing", () => new AppVolumesView())),
            _ => BuildSettings(),
        };
        if (sayHello && Corner.IsVisible) Corner.Say(EarlQuotes.ForTab(page.Name));
    }

    private void UpdateUndo()
    {
        var last = Shell.Fixes?.LastChange;
        UndoText.Text = last == null ? "No changes yet. Every fix Earl makes can be undone here." : "Last change: " + last.Done;
        UndoButton.Visibility = last == null ? Visibility.Collapsed : Visibility.Visible;
    }

    private void OnUndo(object sender, RoutedEventArgs e) => Shell.UndoLast();

    private StackPanel BuildSettings()
    {
        var panel = new StackPanel();

        _settingsDark = new CheckBox { Style = (Style)FindResource("Switch"), Content = "Dark mode", IsChecked = App.Settings.DarkMode, Margin = new Thickness(0, 10, 0, 0),
            ToolTip = "Switch between the light cream look and the dark brown look. Your choice is saved on this PC." };
        _settingsDark.Click += (_, _) => App.SetDarkMode(_settingsDark.IsChecked == true);
        panel.Children.Add(Card("Display", "Light is the default look. Dark mode uses dark brown with cream text.", _settingsDark));

        var showEarl = new CheckBox { Style = (Style)FindResource("Switch"), Content = "Show Earl", IsChecked = App.Settings.ShowEarl, Margin = new Thickness(0, 10, 0, 0),
            ToolTip = "Show or hide Earl and his \"food truck\" in the corner." };
        showEarl.Click += (_, _) =>
        {
            App.Settings.ShowEarl = showEarl.IsChecked == true;
            App.Settings.Save(AppSettings.DefaultPath);
            Corner.Visibility = App.Settings.ShowEarl ? Visibility.Visible : Visibility.Collapsed;
            if (App.Settings.ShowEarl) Corner.Say("I am back. I was never gone. I was getting a latte.");
        };
        panel.Children.Add(Card("Earl", "Earl E. Adopter is a totally normal human who helps you with sound.", showEarl));

        panel.Children.Add(Card("About",
            $"Take Me To Your Speaker, version {VersionString}.\n\n" +
            "Privacy: the program sends nothing by itself. Your mic sound stays on this PC, and the test recording is never saved. " +
            "\"Report a bug\" and \"Request a feature\" send only the text you see, and only after you click Send.\n\n" +
            "Fonts: Audiowide and Righteous by Astigmatic, SIL Open Font License 1.1.\n" +
            "Sound: NAudio by Mark Heath and contributors, MIT license.", null));
        return panel;
    }

    private Border Card(string title, string text, UIElement? control)
    {
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = title, FontSize = 18, FontWeight = FontWeights.SemiBold });
        var t = new TextBlock { Text = text, FontSize = 13, Margin = new Thickness(0, 6, 0, 0) };
        t.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        body.Children.Add(t);
        if (control != null) body.Children.Add(control);
        return new Border { Style = (Style)FindResource("Card"), Child = body, Margin = new Thickness(0, 0, 0, 12) };
    }

    private void OnDarkSwitch(object sender, RoutedEventArgs e) => App.SetDarkMode(DarkSwitch.IsChecked == true);

    private void OnReportBug(object sender, RoutedEventArgs e) => new ReportDialog(this, ReportKind.Bug).ShowDialog();

    private void OnRequestFeature(object sender, RoutedEventArgs e) => new ReportDialog(this, ReportKind.Feature).ShowDialog();
}
