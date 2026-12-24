using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using Tmtys.Core;

namespace Tmtys.App;

public partial class App : Application
{
    public static AppSettings Settings { get; private set; } = new();
    private static EventWaitHandle? _openSignal;

    /// <summary>True when the colors are dark now.</summary>
    public static bool IsDark { get; private set; }

    /// <summary>Raised after the colors change (theme choice, or Windows changed its app mode).</summary>
    public static event Action? ThemeChanged;

    /// <summary>The newest program error (safe mode), for the bug report. Kept in memory only.</summary>
    public static string? LastError { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        Settings = AppSettings.Load(AppSettings.DefaultPath);
        if (e.Args.Length == 2 && e.Args[0] == "--screenshots") Tmtys.App.MainWindow.ScreenshotFolder = System.IO.Path.GetFullPath(e.Args[1]);
        // Test mode "--spatial-check <file>": the Headphone Test's spatial sound check on the speaker or headset that
        // Windows uses, under the same conditions as the program (Windows sound opened on this thread first).
        // Read only, no window; writes one line to the file and closes.
        if (e.Args.Length == 2 && e.Args[0] == "--spatial-check")
        {
            Views.Shell.Start();
            var output = Views.Shell.Audio?.GetDefaultId(Tmtys.Core.Audio.Flow.Output, Tmtys.Core.Audio.DeviceRole.Multimedia);
            var line = output == null ? "No speaker or headset found" : Services.SpatialSound.Report(output);
            try { System.IO.File.WriteAllText(System.IO.Path.GetFullPath(e.Args[1]), $"Take Me To Your Speaker {Tmtys.App.MainWindow.VersionString}: {line}\r\n"); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { }
            Views.Shell.Stop();
            Shutdown();
            return;
        }
        // After an update: the old version is still closing. Wait for it before the single-instance check.
        Services.Updater.WaitForOldVersion(e.Args);
        // One copy at a time: the window can hide in the tray, so a second start only opens the first window.
        if (Tmtys.App.MainWindow.ScreenshotFolder == null)
        {
            _openSignal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\TakeMeToYourSpeaker.Open", out var first);
            if (!first)
            {
                _openSignal.Set();
                Services.Log.Info("Second start: the open program shows its window");
                Shutdown();
                return;
            }
            var signal = _openSignal;
            new Thread(() =>
            {
                try { while (signal.WaitOne()) Dispatcher.BeginInvoke(() => (MainWindow as Tmtys.App.MainWindow)?.ShowFromTray()); }
                catch (ObjectDisposedException) { /* the program is closing */ }
            }) { IsBackground = true, Name = "Open signal" }.Start();
        }
        Services.Log.Info($"Start: Take Me To Your Speaker {Tmtys.App.MainWindow.VersionString}, Windows {Environment.OSVersion.Version}, theme {Settings.EffectiveTheme}");
        // Every window and dialog gets the title bar in the theme colors when it opens.
        EventManager.RegisterClassHandler(typeof(Window), FrameworkElement.LoadedEvent, new RoutedEventHandler((s, _) => ApplyTitleBar((Window)s)));
        ApplyTheme();
        SystemEvents.UserPreferenceChanged += (_, args) =>
        {
            if (args.Category == UserPreferenceCategory.General && Settings.EffectiveTheme == Tmtys.Core.ThemeMode.System)
                Current.Dispatcher.BeginInvoke(ApplyTheme);
        };

        // Safe mode: an error in one page shows a message and the program stays open.
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            Remember(args.Exception);
            if (Current.MainWindow is { IsLoaded: true } w)
                MessageDialog.Show(w, "Something went wrong",
                    "I caught an error, and the program stays open. If it happens again, click \"Report a bug\". " +
                    "The error text is already in the report, and you can read it before you send.");
        };
        // The tray menu is a Windows Forms menu: an error in one of its clicks goes to the same safe mode.
        System.Windows.Forms.Application.SetUnhandledExceptionMode(System.Windows.Forms.UnhandledExceptionMode.CatchException);
        System.Windows.Forms.Application.ThreadException += (_, args) => Remember(args.Exception);
        TaskScheduler.UnobservedTaskException += (_, args) => { args.SetObserved(); Remember(args.Exception); };
        base.OnStartup(e);
        // The window is made here (App.xaml has no StartupUri: WPF does not allow setting it to null later).
        // "Start with Windows" starts the program hidden in the tray: the window exists (mute key, tray icon) but is not shown.
        var window = new Tmtys.App.MainWindow();
        MainWindow = window;
        if (e.Args.Contains("--tray") && Tmtys.App.MainWindow.ScreenshotFolder == null)
        {
            new WindowInteropHelper(window).EnsureHandle();
            Services.Log.Info("Started in the tray");
        }
        else window.Show();
    }

    /// <summary>Frees the "open the window" signal, so a new start right after Quit is a normal first start.</summary>
    public static void CloseOpenSignal()
    {
        _openSignal?.Dispose();
        _openSignal = null;
    }

    public static void Remember(Exception ex)
    {
        var inner = ex is AggregateException { InnerException: { } i } ? i : ex;
        var frames = (inner.StackTrace ?? "").Split('\n').Take(6).Select(l => l.Trim());
        LastError = Services.Log.Clean($"{inner.GetType().Name}: {inner.Message}\n" + string.Join("\n", frames));
        Services.Log.Error("Program error", inner);
    }

    /// <summary>Windows "app mode" (Settings > Personalization > Colors). Light when Windows does not tell.</summary>
    public static bool WindowsIsDark()
    {
        try
        {
            using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize");
            return key?.GetValue("AppsUseLightTheme") is int v && v == 0;
        }
        catch (Exception ex) when (ex is System.Security.SecurityException or UnauthorizedAccessException or System.IO.IOException) { return false; }
    }

    /// <summary>
    /// Puts the light or dark colors into the app resources. All styles use DynamicResource, so the change is instant.
    /// A theme change must never close the program: an error here keeps the old colors and goes to the log.
    /// </summary>
    public static void ApplyTheme()
    {
        try
        {
            IsDark = Settings.IsDark(WindowsIsDark());
            var resources = Current.Resources;
            foreach (var (key, rgb) in Palette.For(IsDark).Concat(Palette.Pops))
            {
                var brush = new SolidColorBrush(ToColor(rgb));
                brush.Freeze();
                resources[key] = brush;
            }
            foreach (Window w in Current.Windows) ApplyTitleBar(w);
        }
        catch (Exception ex) when (ex is not OutOfMemoryException)
        {
            Services.Log.Error("Theme change", ex);
            return;
        }
        try { ThemeChanged?.Invoke(); }
        catch (Exception ex) when (ex is not OutOfMemoryException) { Remember(ex); }
    }

    /// <summary>Changes the colors for the layout screenshots only. Nothing is saved.</summary>
    public static void PreviewTheme(Tmtys.Core.ThemeMode mode)
    {
        Settings.Theme = mode;
        ApplyTheme();
    }

    /// <summary>Sets the theme choice and saves it on this PC.</summary>
    public static void SetTheme(Tmtys.Core.ThemeMode mode)
    {
        Services.Log.Info("Theme: " + mode);
        Settings.Theme = mode;
        Settings.DarkMode = mode == Tmtys.Core.ThemeMode.Dark;
        ApplyTheme();
        SaveSettings();
    }

    /// <summary>Saves the settings on this PC (a failed write is logged, never shown as an error).</summary>
    public static void SaveSettings()
    {
        if (!Settings.Save(AppSettings.DefaultPath)) Services.Log.Warn("Settings were not saved (Windows did not allow the write)");
    }

    private static Color ToColor(int rgb) => Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>
    /// The Windows title bar in the theme colors (background and text), so it never stays white on a dark page.
    /// Dark flag: Windows 10 2004 and later (19 on older builds). Exact colors: Windows 11; Windows 10 ignores them.
    /// </summary>
    public static void ApplyTitleBar(Window window)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        try
        {
            var dark = IsDark ? 1 : 0;
            if (DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int)) != 0) // DWMWA_USE_IMMERSIVE_DARK_MODE
                DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
            var colors = Palette.For(IsDark);
            var caption = Palette.ColorRef(colors["BgBrush"]);
            var text = Palette.ColorRef(colors["TextBrush"]);
            DwmSetWindowAttribute(hwnd, 35, ref caption, sizeof(int)); // DWMWA_CAPTION_COLOR
            DwmSetWindowAttribute(hwnd, 36, ref text, sizeof(int));    // DWMWA_TEXT_COLOR
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { /* very old Windows: default title bar */ }
    }
}
