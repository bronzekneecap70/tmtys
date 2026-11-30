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
    private readonly List<RadioButton> _navButtons = new();
    private readonly WrapPanel _navWrap = new() { Margin = new Thickness(10, 0, 10, 0) };
    private bool? _tall;
    private WrapPanel? _settingsTheme;

    public MainWindow()
    {
        InitializeComponent();
        VersionText.Text = $"Version {VersionString} (not released)";
        Corner.Visibility = App.Settings.ShowEarl ? Visibility.Visible : Visibility.Collapsed;
        App.ThemeChanged += UpdateThemeButtons;
        UpdateThemeButtons();
        SourceInitialized += (_, _) => App.SetDarkTitleBar(this, App.IsDark);
        SizeChanged += (_, _) => SetTall(ActualHeight > ActualWidth);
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
            _navButtons.Add(button);
            if (first) { button.IsChecked = true; first = false; }
        }
    }

    private void ShowPage(Page page, bool sayHello)
    {
        PageTitle.Text = page.Name;
        PageSpace.Text = page.SpaceTitle;
        PageBody.Content = SafeBuild(() => page.Name switch
        {
            "My devices" => Ui.Tabs(("Mics", () => new DevicesView(Flow.Input)), ("Speakers and headsets", () => new DevicesView(Flow.Output))),
            "Mic test" => Ui.Tabs(("Level and recording", () => new MicTestView(helper: false)), ("Mic level helper", () => new MicTestView(helper: true))),
            "Speaker test" => Ui.Tabs(("Left and right", () => new SpeakerTestView())),
            "Fix my problem" => Ui.Tabs(Enum.GetValues<Problem>().Select(p => (Diagnose.Names[p], (Func<UIElement>)(() => new FixView(p)))).ToArray()),
            "App volumes" => Ui.Tabs(("Now playing", () => new AppVolumesView())),
            _ => BuildSettings(),
        });
        if (sayHello && Corner.IsVisible) Corner.Say(EarlQuotes.ForTab(page.Name));
    }

    /// <summary>Safe mode: when a page cannot be built, show a card instead of closing the program.</summary>
    public static UIElement SafeBuild(Func<UIElement> build)
    {
        try { return build(); }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            App.Remember(ex);
            return Ui.Card(Ui.Heading("This page had a problem"),
                Ui.Text("Earl could not open this page. The other pages still work. Click \"Report a bug\" to tell us: the error text is already in the report.", muted: true));
        }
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

        _settingsTheme = new WrapPanel { Margin = new Thickness(0, 6, 0, 0) };
        panel.Children.Add(Card("Look", "Same as Windows follows the Windows app mode (light or dark). Light is cream. Dark is dark brown.", _settingsTheme));
        UpdateThemeButtons();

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

    private void OnThemeButton(object sender, RoutedEventArgs e) => App.SetTheme(AppSettings.Next(App.Settings.EffectiveTheme));

    private void UpdateThemeButtons()
    {
        var mode = App.Settings.EffectiveTheme;
        ThemeButton.Content = "Theme: " + AppSettings.Label(mode);
        if (_settingsTheme == null) return;
        _settingsTheme.Children.Clear();
        foreach (var m in Enum.GetValues<ThemeMode>())
        {
            var choice = m;
            _settingsTheme.Children.Add(Ui.Button(AppSettings.Label(m), (_, _) => App.SetTheme(choice), main: m == mode,
                tooltip: m == mode ? "This is the look now." : "Use this look."));
        }
    }

    /// <summary>
    /// Tall window (taller than wide): the sidebar becomes a top bar, cards use the full width, and Earl gets smaller.
    /// The same controls move; nothing is built twice.
    /// </summary>
    private void SetTall(bool tall)
    {
        if (_tall == tall) return;
        _tall = tall;
        foreach (var e in new FrameworkElement[] { TitlePanel, ReportPanel, VersionText, NavScroll, _navWrap })
            switch (e.Parent)
            {
                case Panel p: p.Children.Remove(e); break;
                case Decorator d: d.Child = null; break;
            }
        foreach (var b in _navButtons)
            if (b.Parent is Panel p) p.Children.Remove(b);

        if (tall)
        {
            TitlePanel.Margin = new Thickness(18, 12, 18, 6);
            ReportPanel.Margin = new Thickness(10, 0, 10, 0);
            var extras = new WrapPanel { Margin = new Thickness(14, 4, 14, 0) };
            extras.Children.Add(ReportPanel);
            VersionText.Margin = new Thickness(4, 6, 0, 0);
            extras.Children.Add(VersionText);
            foreach (var b in _navButtons) _navWrap.Children.Add(b);
            TopStack.Children.Clear();
            TopStack.Children.Add(TitlePanel);
            TopStack.Children.Add(_navWrap);
            TopStack.Children.Add(extras);
            Side.Visibility = Visibility.Collapsed;
            TopBar.Visibility = Visibility.Visible;
            SideColumn.Width = new GridLength(0);
            Grid.SetColumn(ContentGrid, 0);
            Grid.SetColumnSpan(ContentGrid, 2);
            ContentGrid.Margin = new Thickness(16, 12, 12, 8);
        }
        else
        {
            if (TopStack.Children.Count > 2 && TopStack.Children[2] is Panel extras) extras.Children.Clear();
            TopStack.Children.Clear();
            TitlePanel.Margin = new Thickness(18, 18, 18, 10);
            ReportPanel.Margin = new Thickness(14, 8, 14, 0);
            VersionText.Margin = new Thickness(18, 8, 18, 14);
            foreach (var b in _navButtons) Nav.Children.Add(b);
            NavScroll.Content = Nav;
            DockPanel.SetDock(TitlePanel, Dock.Top);
            DockPanel.SetDock(VersionText, Dock.Bottom);
            DockPanel.SetDock(ReportPanel, Dock.Bottom);
            SideDock.Children.Clear();
            SideDock.Children.Add(TitlePanel);
            SideDock.Children.Add(VersionText);
            SideDock.Children.Add(ReportPanel);
            SideDock.Children.Add(NavScroll);
            Side.Visibility = Visibility.Visible;
            TopBar.Visibility = Visibility.Collapsed;
            SideColumn.Width = new GridLength(240);
            Grid.SetColumn(ContentGrid, 1);
            Grid.SetColumnSpan(ContentGrid, 1);
            ContentGrid.Margin = new Thickness(28, 18, 20, 8);
        }
        Corner.SetCompact(tall);
    }

    private void OnReportBug(object sender, RoutedEventArgs e) => new ReportDialog(this, ReportKind.Bug).ShowDialog();

    private void OnRequestFeature(object sender, RoutedEventArgs e) => new ReportDialog(this, ReportKind.Feature).ShowDialog();
}
