using System.Diagnostics;
using System.Reflection;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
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
        VersionText.Text = $"Version {VersionString}";
        App.ThemeChanged += UpdateThemeButtons;
        Network.Changed += UpdateNetwork;
        UpdateNetwork();
        Shell.Owner = this;
        Shell.Say = text => { if (Corner.IsVisible) Corner.Say(text); };
        Shell.UndoChanged += UpdateUndo;
        Closing += OnClosing;
        // Windows sign-out or shut-down: close for real (hiding in the tray would block Windows).
        Application.Current.SessionEnding += (_, _) => _quitting = true;
        // Closing the main window ends the program. Other windows (the mute sign, the new device card) and the tray icon
        // must not keep it alive: an explicit Shutdown ends the process, and the next start works at once.
        Closed += (_, _) =>
        {
            NewDeviceWatch.Stop();
            MuteKey.Stop();
            _tray?.Dispose();
            _tray = null;
            Shell.Stop();
            App.CloseOpenSignal();
            Log.Info("Close");
            // Safety net: if Windows sound or a device driver hangs on the way out, end the process after 5 s anyway.
            new Thread(() => { Thread.Sleep(5000); Environment.Exit(0); }) { IsBackground = true, Name = "Exit guard" }.Start();
            Application.Current.Shutdown();
        };
        Shell.Start();
        UpdateUndo();
        BuildNav();
        UpdateEarlColumn();
        HolidayCostume.Changed += UpdateHolidaySky;
        HolidayCostume.Start(() => App.Settings.HolidayCostumes);
        UpdateHolidaySky();
        if (ScreenshotFolder is { } folder) Loaded += async (_, _) => await TakeScreenshotsAsync(folder);
        else
        {
            // "What's New" after an update: when the window is first on the screen (after a "--tray" start: when the user opens it).
            ContentRendered += (_, _) => ShowWhatsNew();
            // The mute key and the tray icon work for the whole PC, also while the window is hidden.
            SourceInitialized += (_, _) =>
            {
                if (!MuteKey.Start(this)) _muteKeyBusy = true;
                _tray = new Tray(this, Quit);
                NewDeviceWatch.Start();
                StartWithWindows.Refresh();
            };
        }
    }

    private bool _whatsNewChecked;

    /// <summary>The "What's New" pop-up, one time after each update (family rule 24). Not at the first start on a PC.</summary>
    private void ShowWhatsNew()
    {
        if (_whatsNewChecked) return;
        _whatsNewChecked = true;
        var lines = WhatsNew.LinesFor(VersionString, App.Settings.LastSeenVersion, App.Settings.FirstStart);
        if (App.Settings.LastSeenVersion != VersionString)
        {
            App.Settings.LastSeenVersion = VersionString;
            App.SaveSettings();
        }
        if (lines.Count == 0) return;
        Log.Info("What's New shown");
        MessageDialog.ShowLater(this, $"What's New in Version {VersionString}", WhatsNew.Text(lines));
    }

    private Tray? _tray;
    private bool _quitting;
    private bool _muteKeyBusy;

    /// <summary>A second start of the program (or a click on the tray icon) shows the window again.</summary>
    public void ShowFromTray()
    {
        if (_tray != null) _tray.Open();
        else { Show(); Activate(); }
    }

    /// <summary>The X button hides the window to the tray (setting "Stay in the tray"), so the mute key keeps working.</summary>
    private void OnClosing(object? sender, System.ComponentModel.CancelEventArgs e)
    {
        if (_quitting || _tray == null || !App.Settings.StayInTray || Dispatcher.HasShutdownStarted) return;
        e.Cancel = true;
        Hide();
        Log.Info("Window hidden in the tray");
        if (!App.Settings.TrayNoteShown)
        {
            App.Settings.TrayNoteShown = true;
            App.SaveSettings();
            var key = MuteKey.Current?.Text;
            _tray.Note("I am still here", (key != null ? $"{key} still mutes your mic. " : "") + "Right-click my icon for the menu. Quit is there, too.");
        }
    }

    private void OnQuit(object sender, RoutedEventArgs e) => Quit();

    private void Quit()
    {
        Log.Info("Quit");
        _quitting = true;
        foreach (var w in Application.Current.Windows.OfType<Window>().Where(w => w != this).ToList()) w.Close();
        Close();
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
                "Setups" => new SetupsView(),
                "Mic Test" => Ui.Tabs(("Level and Recording", () => new MicTestView(helper: false)), ("Mic Level Helper", () => new MicTestView(helper: true)), ("Who Is Listening", () => new WhoIsListeningView())),
                "Headphone Test" => Ui.Tabs(("6 Places", () => new HeadphoneTestView()), ("Sound Check", () => new SoundCheckView())),
                "Fix My Problem" => Ui.Tabs(Enum.GetValues<Problem>().Select(p => (Diagnose.Names[p], (Func<UIElement>)(() => new FixView(p)))).ToArray()),
                "App Volumes" => new AppVolumesView(),
                _ => Ui.Tabs(("Look", BuildLook), ("Mute Key and Tray", BuildMuteKey), ("New Device Notifications", BuildNewDevices), ("Earl", BuildEarl), ("Logs and Reports", BuildHelp), ("About", BuildAbout)),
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
        return Ui.Card(
            Ui.Short("Earl E. Adopter. A totally normal human.", "He stands in his own column and steps out when the window is narrow. Click him for a new saying."),
            showEarl, costumes);
    }

    private static string KeyText => MuteKey.Current?.Text ?? (string.IsNullOrEmpty(App.Settings.MuteHotkey) ? "Off" : App.Settings.MuteHotkey);

    private UIElement BuildMuteKey()
    {
        var box = new TextBox { IsReadOnly = true, IsReadOnlyCaretVisible = false, MinWidth = 180, FontSize = 15, Margin = new Thickness(0, 8, 8, 0),
            Text = KeyText, ToolTip = "Click here, then press the new keys together. Esc stops." };
        var status = Ui.Text(_muteKeyBusy ? "Another program already uses this key. Pick a different key." : "", 13, muted: true);
        box.GotKeyboardFocus += (_, _) => { box.Text = "Press the keys..."; status.Text = ""; };
        box.LostKeyboardFocus += (_, _) => box.Text = KeyText;
        box.PreviewKeyDown += (_, e) =>
        {
            e.Handled = true;
            var key = e.Key == Key.System ? e.SystemKey : e.Key;
            if (key == Key.Escape) { Keyboard.ClearFocus(); FocusManager.SetFocusedElement(this, this); return; }
            if (key is Key.LeftCtrl or Key.RightCtrl or Key.LeftAlt or Key.RightAlt or Key.LeftShift or Key.RightShift or Key.LWin or Key.RWin) return;
            var name = KeyName(key);
            var mods = Keyboard.Modifiers;
            if ((Keyboard.IsKeyDown(Key.LWin) || Keyboard.IsKeyDown(Key.RWin))) mods |= ModifierKeys.Windows;
            var text = string.Join("+", new[]
            {
                mods.HasFlag(ModifierKeys.Control) ? "Ctrl" : null, mods.HasFlag(ModifierKeys.Alt) ? "Alt" : null,
                mods.HasFlag(ModifierKeys.Shift) ? "Shift" : null, mods.HasFlag(ModifierKeys.Windows) ? "Win" : null, name,
            }.Where(p => p != null));
            if (name == null || Hotkey.Parse(text) is not { } hotkey)
            {
                status.Text = "Use Ctrl, Alt or Win with a letter or a number (like Ctrl+Alt+M), or a key like F9 or Pause.";
                return;
            }
            var old = App.Settings.MuteHotkey;
            if (!MuteKey.Apply(hotkey.Text))
            {
                MuteKey.Apply(old);
                status.Text = $"Another program already uses {hotkey.Text}. Pick a different key.";
                return;
            }
            _muteKeyBusy = false;
            App.Settings.MuteHotkey = hotkey.Text;
            App.SaveSettings();
            box.Text = hotkey.Text;
            status.Text = $"Saved. {hotkey.Text} mutes and unmutes your mic now.";
            Keyboard.ClearFocus();
        };
        var off = Ui.Button("Turn off", (_, _) =>
        {
            MuteKey.Apply(null);
            App.Settings.MuteHotkey = "";
            App.SaveSettings();
            box.Text = "Off";
            status.Text = "The mute key is off. The tray menu can still mute the mic.";
        }, tooltip: "No key mutes the mic. You can set a key again here.");
        var reset = Ui.Button("Use Ctrl+Alt+M", (_, _) =>
        {
            if (MuteKey.Apply(Hotkey.Default)) { App.Settings.MuteHotkey = Hotkey.Default; App.SaveSettings(); box.Text = Hotkey.Default; status.Text = "Saved."; }
            else { MuteKey.Apply(App.Settings.MuteHotkey); status.Text = "Another program already uses Ctrl+Alt+M."; }
        }, tooltip: "Go back to the normal key.");

        CheckBox Switch(string text, bool value, string tip, Action<bool> set, double top = 8)
        {
            var c = new CheckBox { Style = (Style)FindResource("Switch"), Content = text, IsChecked = value, Margin = new Thickness(0, top, 0, 0), ToolTip = tip };
            c.Click += (_, _) => { set(c.IsChecked == true); App.SaveSettings(); Log.Info($"{text}: {c.IsChecked == true}"); };
            return c;
        }

        var panel = new StackPanel();
        panel.Children.Add(Ui.Card(Ui.Heading("Mute key"),
            Ui.Short("One key mutes your mic, in every app and game.", "Press it again to unmute. It mutes the mic that Windows uses (and the chat mic, when that is a different one). It works while my window is hidden in the tray. It is a switch, so it is not in the Undo list."),
            Ui.Row(box, off, reset), status,
            Switch("Play a soft sound", App.Settings.MuteSound, "A low beep when the mic goes off, a high beep when it comes back on.", v => App.Settings.MuteSound = v, 12),
            Switch("Show a small sign", App.Settings.MuteSign, "\"MIC MUTED\" or \"MIC ON\" for 2 seconds in the bottom-right corner. It never takes the focus from your game.", v => App.Settings.MuteSign = v)));
        panel.Children.Add(Ui.Card(Ui.Heading("Tray icon"),
            Ui.Short("The X button hides me in the tray.", "Then the mute key keeps working. Click the tray icon to open the window. Right-click it to mute the mic, pick a mic or a speaker, or quit. A red dot shows a muted mic."),
            Switch("Stay in the tray when I close the window", App.Settings.StayInTray, "Off: the X button closes the program, and the mute key stops.", v => App.Settings.StayInTray = v, 4),
            StartSwitch()));
        return panel;
    }

    /// <summary>Start with Windows (off by default): a shortcut in the user's Startup folder, the program starts in the tray.</summary>
    private CheckBox StartSwitch()
    {
        var c = new CheckBox { Style = (Style)FindResource("Switch"), Content = "Start with Windows (in the tray)", IsChecked = StartWithWindows.IsOn, Margin = new Thickness(0, 8, 0, 0),
            ToolTip = "A shortcut in your own Startup folder. No admin. Then the mute key works from the start. Off removes the shortcut." };
        c.Click += (_, _) =>
        {
            if (!StartWithWindows.Set(c.IsChecked == true))
            {
                c.IsChecked = StartWithWindows.IsOn;
                MessageDialog.Show(this, "Not changed", "Windows did not let me change the Startup folder. Nothing was changed.");
            }
        };
        return c;
    }

    private UIElement BuildNewDevices()
    {
        CheckBox Switch(string text, bool value, string tip, Action<bool> set, double top = 8)
        {
            var c = new CheckBox { Style = (Style)FindResource("Switch"), Content = text, IsChecked = value, Margin = new Thickness(0, top, 0, 0), ToolTip = tip };
            c.Click += (_, _) => { set(c.IsChecked == true); App.SaveSettings(); Log.Info($"{text}: {c.IsChecked == true}"); };
            return c;
        }

        var when = new WrapPanel();
        void FillWhen()
        {
            when.Children.Clear();
            foreach (var (everyTime, label, tip) in new[]
            {
                (false, "First time only", "I ask one time for each device, the first time you plug it in."),
                (true, "Every time", "I ask each time you plug it in while Windows does not use it."),
            })
                when.Children.Add(Ui.Button(label, (_, _) => { App.Settings.NewDeviceEveryTime = everyTime; App.SaveSettings(); Log.Info("New device card every time: " + everyTime); FillWhen(); },
                    main: App.Settings.NewDeviceEveryTime == everyTime, tooltip: tip));
        }
        FillWhen();

        var close = new WrapPanel();
        void FillClose()
        {
            close.Children.Clear();
            foreach (var (seconds, label) in new[] { (10, "10 s"), (20, "20 s"), (60, "1 min"), (0, "Never") })
                close.Children.Add(Ui.Button(label, (_, _) => { App.Settings.NewDeviceSeconds = seconds; App.SaveSettings(); FillClose(); },
                    main: App.Settings.NewDeviceSeconds == seconds,
                    tooltip: seconds == 0 ? "The card stays until you click a button." : $"The card closes by itself after {label}, but not while the mouse is on it."));
        }
        FillClose();

        var forgot = Ui.Text("", 13, muted: true);
        var panel = new StackPanel();
        panel.Children.Add(Ui.Card(Ui.Heading("Corner cards"),
            Ui.Short("Small cards in the corner when your devices change.", "A new mic or headset: \"Use it\" or \"Not now\" (only when Windows does not use it). Sound moved by another app: \"Put it back\" or \"Keep it\". The cards show also when my window is in the tray, and they do not take the focus from your game. Every change from a card has an Undo."),
            Switch("Ask when I plug in a device", App.Settings.NewDeviceCard, "Off: no card. Nothing else changes.", v => App.Settings.NewDeviceCard = v, 4),
            Switch("Show a note when I unplug a device", App.Settings.UnplugNote, "When the device in use is unplugged, Windows picks another one by itself. A short note in the corner tells you which one.", v => App.Settings.UnplugNote = v),
            Switch("Tell me when something changes my sound", App.Settings.SoundChangedCard, "When Windows, a game or another app moves your sound or your mic to another device, a card asks \"Put it back\" or \"Keep it\". Changes you make in this program do not count.", v => App.Settings.SoundChangedCard = v)));
        panel.Children.Add(Ui.Card(Ui.Heading("When to ask"), when));
        panel.Children.Add(Ui.Card(Ui.Heading("Close the card by itself"), close));
        panel.Children.Add(Ui.Card(Ui.Heading("Ask again"),
            Ui.Short("Forget the devices that are not plugged in now.", "For \"First time only\": I ask again for those devices the next time you plug them in."),
            Ui.Row(Ui.Button("Forget them", (_, _) => { NewDeviceWatch.ForgetUnplugged(); forgot.Text = "Done. I ask again for them."; },
                tooltip: "Only my own list on this PC changes. Windows does not change.")), forgot));
        return panel;
    }

    /// <summary>The key name that <see cref="Hotkey.Parse"/> reads, or null for keys that are not allowed.</summary>
    private static string? KeyName(Key key) => key switch
    {
        >= Key.A and <= Key.Z => key.ToString(),
        >= Key.D0 and <= Key.D9 => ((char)('0' + (key - Key.D0))).ToString(),
        >= Key.NumPad0 and <= Key.NumPad9 => null,
        >= Key.F1 and <= Key.F24 => key.ToString(),
        Key.Pause => "Pause",
        Key.Scroll => "ScrollLock",
        Key.Insert => "Insert",
        Key.Home => "Home",
        Key.End => "End",
        Key.PageUp => "PageUp",
        Key.PageDown => "PageDown",
        _ => null,
    };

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

    private UIElement BuildAbout()
    {
        var status = Ui.Text("", 13, muted: true);
        Button? check = null;
        check = Ui.Button("Check for updates", async (_, _) => await CheckForUpdatesAsync(status, check!), main: true,
            tooltip: "Asks the public release page for the newest version. Nothing about you is sent. Needs Online.");
        var panel = new StackPanel();
        panel.Children.Add(Ui.Card(Ui.Heading("Take Me To Your Speaker " + VersionString),
            Ui.Short("The program sends nothing by itself.", "Your mic sound stays on this PC and the test recording is never saved. Reports are sent only after you click Send, and the update check only after you click it, both only while Online."),
            Ui.Row(check, Ui.Button("Download page", (_, _) => Updater.OpenReleasesPage(), tooltip: "Opens the release page in your browser.")), status));
        panel.Children.Add(Ui.Card(Ui.Heading("Credits"),
            Ui.Text("Fonts: Audiowide and Righteous by Astigmatic, SIL Open Font License 1.1.\nSound: NAudio by Mark Heath and contributors, MIT license.", 12, muted: true)));
        return panel;
    }

    private async Task CheckForUpdatesAsync(TextBlock status, Button check)
    {
        if (!Network.Online)
        {
            if (!MessageDialog.Ask(this, "Go Online?", "The update check needs Online. It only asks the release page for the newest version. Online lasts until you close the program.", "Go Online", "Stay Offline"))
                return;
            Network.Set(true);
        }
        check.IsEnabled = false;
        status.Text = "Checking...";
        try
        {
            var release = await Updater.CheckAsync();
            if (release == null || !Updater.IsNewer(release))
            {
                status.Text = $"You have the newest version ({VersionString}).";
                Log.Info("Update check: newest");
                return;
            }
            Log.Info("Update check: " + release.Version + " is out");
            var news = Release.Highlights(release.Notes);
            status.Text = $"Version {release.Version} is out.";
            if (!MessageDialog.Ask(this, $"Update to {release.Version}?",
                    $"You have {VersionString}. Version {release.Version} is out." + (news.Count > 0 ? "\n\nWhat is new:\n" + string.Join("\n", news.Select(n => "• " + n)) : "") +
                    "\n\nI download it, check it, and start the new version. This version then closes. Your settings stay.", "Update now", "Not now"))
                return;
            // Not reversible with Undo: say so before it runs (family rule).
            if (!MessageDialog.Ask(this, "This cannot be undone",
                    "The Undo button cannot put the old version back. To go back, you would download the old version from the download page yourself.",
                    "Update now", "Cancel"))
                return;
            status.Text = "Downloading... 0%";
            await Updater.InstallAsync(release, new Progress<double>(p => status.Text = $"Downloading... {p:P0}"));
            Quit(); // the new version is starting: this one closes by itself (family rule)
        }
        catch (UpdateException ex)
        {
            status.Text = ex.Message;
            Log.Warn("Update: " + ex.Message);
        }
        finally { check.IsEnabled = true; }
    }

    private void UpdateThemeButtons()
    {
        if (_settingsTheme == null) return;
        var mode = App.Settings.EffectiveTheme;
        _settingsTheme.Children.Clear();
        foreach (var m in Enum.GetValues<Tmtys.Core.ThemeMode>())
        {
            var choice = m;
            _settingsTheme.Children.Add(Ui.Button(AppSettings.Label(m), (_, _) => App.SetTheme(choice), main: m == mode,
                tooltip: m == mode ? "This is the look now." : "Use this look."));
        }
    }
}
