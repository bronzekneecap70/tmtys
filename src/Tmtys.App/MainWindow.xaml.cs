using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using Tmtys.Core;
using Tmtys.Core.Audio;
using Tmtys.App.Services;
using Tmtys.App.Views;

namespace Tmtys.App;

public partial class MainWindow : Window
{
    /// <summary>The page content keeps at least this width. Earl gets smaller first, then steps out.</summary>
    private const double ContentMinWidth = 560;

    private readonly Dictionary<FrameworkElement, Thickness> _sidebarMargins = new();
    private bool? _tallLayout;
    private int _earlSize = 3;
    private readonly Dictionary<string, UIElement> _pageCache = new();
    private Page? _page;
    private WrapPanel? _settingsTheme;

    public MainWindow()
    {
        InitializeComponent();
        PlaceOnPrimaryMonitor();
        VersionText.Text = $"Version {VersionString} (not released)";
        App.ThemeChanged += UpdateThemeButtons;
        Network.Changed += UpdateNetwork;
        UpdateNetwork();
        Shell.Owner = this;
        Shell.Say = text => { if (Corner.IsVisible) Corner.Say(text); };
        Shell.UndoChanged += UpdateUndo;
        Closed += (_, _) => { Shell.Stop(); Log.Info("Close"); };
        Shell.Start();
        UpdateUndo();
        BuildNav();
        UpdateEarlColumn();
        HolidayCostume.Changed += UpdateHolidaySky;
        HolidayCostume.Start(() => App.Settings.HolidayCostumes);
        UpdateHolidaySky();
        if (ScreenshotFolder is { } folder) Loaded += async (_, _) => await TakeScreenshotsAsync(folder);
    }

    public static string VersionString
    {
        get
        {
            var v = Assembly.GetExecutingAssembly().GetName().Version;
            return $"{v?.Major}.{v?.Minor}.{v?.Build}";
        }
    }

    /// <summary>
    /// Family rule: the program opens in the middle of the primary monitor (never on a second screen),
    /// and it fits that monitor's work area.
    /// </summary>
    private void PlaceOnPrimaryMonitor()
    {
        var area = SystemParameters.WorkArea;
        Width = Math.Max(MinWidth, Math.Min(Width, area.Width * 0.94));
        Height = Math.Max(MinHeight, Math.Min(Height, area.Height * 0.92));
        // Layout check: "--window=760x1300" opens at that size (for the windowed, wide and tall screenshots).
        var size = Environment.GetCommandLineArgs().Select(a => Regex.Match(a, @"^--window=(\d{3,4})x(\d{3,4})$")).FirstOrDefault(m => m.Success);
        if (size != null)
        {
            Width = Math.Max(MinWidth, Math.Min(int.Parse(size.Groups[1].Value), area.Width));
            Height = Math.Max(MinHeight, Math.Min(int.Parse(size.Groups[2].Value), area.Height));
            Log.Info($"Layout check size: {(int)Width}x{(int)Height}");
        }
        Left = area.Left + (area.Width - Width) / 2;
        Top = area.Top + (area.Height - Height) / 2;
    }

    // ---------- Layout ----------

    private void Root_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        var tall = e.NewSize.Height > e.NewSize.Width;
        if (tall == _tallLayout) return;
        _tallLayout = tall;
        Log.Info($"Layout: {(tall ? "tall" : "wide")}, window {(int)ActualWidth}x{(int)ActualHeight}");
        UseTallLayout(tall);
    }

    /// <summary>
    /// Tall window (taller than wide): the sidebar becomes a top bar, its parts side by side (they wrap).
    /// Wide window: the normal sidebar. The same controls move; nothing is built twice.
    /// </summary>
    private void UseTallLayout(bool tall)
    {
        FrameworkElement[] parts = { LogoBlock, NavScroll, SidebarFooter };
        if (_sidebarMargins.Count == 0)
            foreach (var p in parts) _sidebarMargins[p] = p.Margin;
        SidebarDock.Children.Clear();
        SidebarWrap.Children.Clear();
        foreach (var p in parts)
        {
            p.Margin = tall ? new Thickness(0, 0, 28, 8) : _sidebarMargins[p];
            if (tall) SidebarWrap.Children.Add(p);
            else if (p != NavScroll)
            {
                DockPanel.SetDock(p, p == SidebarFooter ? Dock.Bottom : Dock.Top);
                SidebarDock.Children.Add(p);
            }
        }
        if (!tall) SidebarDock.Children.Add(NavScroll); // the last child fills the space
        SidebarWrap.Visibility = tall ? Visibility.Visible : Visibility.Collapsed;
        SidebarDock.Visibility = tall ? Visibility.Collapsed : Visibility.Visible;
        Nav.Orientation = tall ? Orientation.Horizontal : Orientation.Vertical;
        Nav.ItemWidth = tall ? double.NaN : 196;
        NavScroll.VerticalScrollBarVisibility = tall ? ScrollBarVisibility.Disabled : ScrollBarVisibility.Auto;
        LogoBlock.Width = tall ? 250 : double.NaN;

        Grid.SetRowSpan(SidebarBorder, tall ? 1 : 2);
        Grid.SetColumnSpan(SidebarBorder, tall ? 2 : 1);
        SidebarBorder.BorderThickness = tall ? new Thickness(0, 0, 0, 1) : new Thickness(0, 0, 1, 0);
        Grid.SetRow(MainGrid, tall ? 1 : 0);
        Grid.SetRowSpan(MainGrid, tall ? 1 : 2);
        Grid.SetColumn(MainGrid, tall ? 0 : 1);
        Grid.SetColumnSpan(MainGrid, tall ? 2 : 1);
    }

    private void Main_SizeChanged(object sender, SizeChangedEventArgs e) => UpdateEarlColumn();

    /// <summary>
    /// Family rule 16: Earl is about 1/4 of the window height (180 to 300 px), in his own column.
    /// On a narrow page area he gets smaller, and then steps out, so he never covers the content.
    /// </summary>
    private void UpdateEarlColumn()
    {
        var w = MainGrid.ActualWidth;
        var h = MainGrid.ActualHeight;
        var size = h > 0 ? Tmtys.Core.MascotSize.Scale(h, Controls.EarlCorner.ArtRows) : 3;
        while (size > 3 && w - Controls.EarlCorner.ColumnWidth(size) < ContentMinWidth) size--;
        var show = App.Settings.ShowEarl && (w <= 0 || w - Controls.EarlCorner.ColumnWidth(size) >= ContentMinWidth);
        if (size != _earlSize) { _earlSize = size; Corner.SetSize(size); }
        EarlColumn.Width = new GridLength(show ? Controls.EarlCorner.ColumnWidth(size) : 0);
        if (_sky is FrameworkElement sky) sky.Margin = new Thickness(0, 0, EarlColumn.Width.Value, 20);
        Corner.Visibility = show ? Visibility.Visible : Visibility.Collapsed;
    }

    // ---------- Pages ----------

    private void BuildNav()
    {
        var first = true;
        foreach (var page in Pages.All)
        {
            var label = new TextBlock { Text = page.Name, FontSize = 15, FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap };
            var button = new RadioButton { Content = label, GroupName = "Nav", Style = (Style)FindResource("NavButton"), ToolTip = page.Line };
            button.SetResourceReference(Control.BorderBrushProperty, page.Pop);
            var p = page;
            var sayHello = !first;
            button.Checked += (_, _) => ShowPage(p, sayHello);
            Nav.Children.Add(button);
            if (first) { button.IsChecked = true; first = false; }
        }
    }

    /// <summary>The gear next to the Online/Offline sign opens Settings. No sidebar tab stays selected.</summary>
    private void OnSettings(object sender, RoutedEventArgs e)
    {
        if (_page == Pages.Settings) return;
        foreach (var b in Nav.Children.OfType<RadioButton>()) b.IsChecked = false;
        ShowPage(Pages.Settings, sayHello: true);
    }

    private void ShowPage(Page page, bool sayHello)
    {
        _page = page;
        Log.Info("Page: " + page.Name);
        PageTitle.Text = page.Name;
        PageLine.Text = page.Line;
        PageMore.Content = Ui.InfoMark(page.More);
        PageLineRow.Visibility = page.ShowLine ? Visibility.Visible : Visibility.Collapsed;
        // Each page is built once and kept, so switching back is instant. Its views read the shared sound state again
        // when they show (Loaded), and a closed tab stops the mic.
        if (!_pageCache.TryGetValue(page.Name, out var content))
            _pageCache[page.Name] = content = SafeBuild(() => page.Name switch
            {
                "Quick Check" => new QuickCheckView(), // one view: a single tab button would only repeat the page name
                "My Devices" => Ui.Tabs(("Mics", () => new DevicesView(Flow.Input)), ("Speakers and Headsets", () => new DevicesView(Flow.Output))),
                "Mic Test" => Ui.Tabs(("Level and Recording", () => new MicTestView(helper: false)), ("Mic Level Helper", () => new MicTestView(helper: true))),
                "Headphone Test" => Ui.Tabs(("6 Places", () => new HeadphoneTestView())),
                "Fix My Problem" => Ui.Tabs(Enum.GetValues<Problem>().Select(p => (Diagnose.Names[p], (Func<UIElement>)(() => new FixView(p)))).ToArray()),
                "App Volumes" => Ui.Tabs(("Now Playing", () => new AppVolumesView())),
                _ => Ui.Tabs(("Look", BuildLook), ("Earl", BuildEarl), ("Logs and Reports", BuildHelp), ("About", BuildAbout)),
            });
        PageBody.Content = content;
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
                Ui.Text("I could not open this page. The other pages still work. Use Report a bug (gear button) to tell us: the error text is already in the report.", muted: true));
        }
    }

    private void UpdateUndo()
    {
        var last = Shell.Fixes?.LastChange;
        UndoBar.Visibility = last == null ? Visibility.Collapsed : Visibility.Visible;
        if (last == null) return;
        var more = Shell.Fixes!.UndoCount - 1;
        UndoText.Text = "Last change: " + last.Done + (more > 0 ? $" ({more} more before it)" : "");
    }

    private void OnUndo(object sender, RoutedEventArgs e) => Shell.UndoLast();

    // ---------- Online / Offline ----------

    private void UpdateNetwork()
    {
        var online = Network.Online;
        NetDot.SetResourceReference(System.Windows.Shapes.Shape.FillProperty, online ? "PopGreenBrush" : "MutedBrush");
        NetText.Text = online ? "Online" : "Offline";
        NetButton.ToolTip = online
            ? "Online until you close the program. It is only used when you click Send on a report. Click to go Offline."
            : "Offline: nothing goes on the internet. Online is only needed to send a report. Click to go Online.";
    }

    private void OnNetwork(object sender, RoutedEventArgs e)
    {
        if (Network.Online) { Network.Set(false); return; }
        if (MessageDialog.Ask(this, "Go Online?",
                "Online is only used to send a report after you click Send. Nothing else goes on the internet. Online lasts until you close the program.",
                "Go Online", "Stay Offline"))
            Network.Set(true);
    }

    // ---------- Settings (gear) ----------

    private UIElement BuildLook()
    {
        _settingsTheme = new WrapPanel();
        UpdateThemeButtons();
        return Ui.Card(Ui.Heading("Theme"),
            Ui.Short("Same as Windows, Light or Dark.", "Same as Windows follows the Windows app mode. Light is cream. Dark is dark brown. The title bar follows the theme. Saved on this PC."),
            _settingsTheme);
    }

    private UIElement? _sky;

    /// <summary>The holiday background: behind the cards, to the left of Earl. Gone when there is no costume.</summary>
    private void UpdateHolidaySky()
    {
        if (_sky != null) MainGrid.Children.Remove(_sky);
        _sky = HolidaySky.Build(HolidayCostume.Current, DateTime.Now, EarlColumn.Width.Value);
        if (_sky == null) return;
        Grid.SetColumnSpan(_sky, 2);
        MainGrid.Children.Insert(0, _sky);
    }

    private UIElement BuildEarl()
    {
        var showEarl = new CheckBox { Style = (Style)FindResource("Switch"), Content = "Show Earl", IsChecked = App.Settings.ShowEarl, Margin = new Thickness(0, 4, 0, 0),
            ToolTip = "Show or hide Earl and his \"food truck\" in the corner." };
        showEarl.Click += (_, _) =>
        {
            App.Settings.ShowEarl = showEarl.IsChecked == true;
            App.Settings.Save(AppSettings.DefaultPath);
            Log.Info("Show Earl: " + App.Settings.ShowEarl);
            UpdateEarlColumn();
            if (Corner.IsVisible) Corner.Say("I am back. I was never gone. I was getting a latte.");
        };
        var costumes = new CheckBox { Style = (Style)FindResource("Switch"), Content = "Holiday costumes", IsChecked = App.Settings.HolidayCostumes, Margin = new Thickness(0, 8, 0, 0),
            ToolTip = "Earl dresses up for 8 holidays, from 1 week before to 1 day after. Only the PC clock is used." };
        costumes.Click += (_, _) =>
        {
            App.Settings.HolidayCostumes = costumes.IsChecked == true;
            App.SaveSettings();
            Log.Info("Holiday costumes: " + App.Settings.HolidayCostumes);
            HolidayCostume.Refresh();
        };
        return Ui.Card(Ui.Heading("Earl"),
            Ui.Short("Earl E. Adopter. A totally normal human.", "He stands in his own column and steps out when the window is narrow. Click him for a new saying."),
            showEarl, costumes);
    }

    private UIElement BuildHelp()
    {
        var panel = new StackPanel();
        panel.Children.Add(Ui.Card(Ui.Heading("Report a bug or request a feature"),
            Ui.Short("You read the full text before anything is sent.", "Sending needs Online. Only the text you see is sent: no device names, no user name, no PC name. Copy text sends nothing."),
            Ui.Row(
                Ui.Button("Report a bug", (_, _) => new ReportDialog(this, ReportKind.Bug).ShowDialog(), main: true, tooltip: "Something does not work right? Tell us what happened."),
                Ui.Button("Request a feature", (_, _) => new ReportDialog(this, ReportKind.Feature).ShowDialog(), tooltip: "An idea that makes the program better? Tell us."))));
        panel.Children.Add(Ui.Card(Ui.Heading("Logs"),
            Ui.Short("A log on this PC only, kept for 7 days.", "The log has the start, the main actions and errors. No device names. The user name and the PC name are removed. It is never sent, unless you tick \"Add the log\" in Report a bug and read it first."),
            Ui.Row(Ui.Button("Open logs folder", (_, _) => OpenLogs(), tooltip: Log.Folder.Replace(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "%USERPROFILE%")))));
        return panel;
    }

    private void OpenLogs()
    {
        try
        {
            System.IO.Directory.CreateDirectory(Log.Folder);
            Process.Start(new ProcessStartInfo("explorer.exe", Log.Folder) { UseShellExecute = true });
        }
        catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or System.IO.IOException or UnauthorizedAccessException)
        {
            Log.Warn("Log folder did not open: " + ex.Message);
            MessageDialog.Show(this, "Not opened", "Windows did not open the logs folder. Please try again.");
        }
    }

    private UIElement BuildAbout() => Ui.Card(Ui.Heading("Take Me To Your Speaker " + VersionString),
        Ui.Short("The program sends nothing by itself.", "Your mic sound stays on this PC and the test recording is never saved. Reports are sent only after you click Send, and only while Online."),
        Ui.Text("Fonts: Audiowide and Righteous by Astigmatic, SIL Open Font License 1.1.\nSound: NAudio by Mark Heath and contributors, MIT license.", 12, muted: true));

    private void UpdateThemeButtons()
    {
        if (_settingsTheme == null) return;
        var mode = App.Settings.EffectiveTheme;
        _settingsTheme.Children.Clear();
        foreach (var m in Enum.GetValues<ThemeMode>())
        {
            var choice = m;
            _settingsTheme.Children.Add(Ui.Button(AppSettings.Label(m), (_, _) => App.SetTheme(choice), main: m == mode,
                tooltip: m == mode ? "This is the look now." : "Use this look."));
        }
    }
}
