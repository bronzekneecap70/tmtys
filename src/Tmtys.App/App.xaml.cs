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

    /// <summary>True when the colors are dark now.</summary>
    public static bool IsDark { get; private set; }

    /// <summary>Raised after the colors change (theme choice, or Windows changed its app mode).</summary>
    public static event Action? ThemeChanged;

    /// <summary>The newest program error (safe mode), for the bug report. Kept in memory only.</summary>
    public static string? LastError { get; private set; }

    protected override void OnStartup(StartupEventArgs e)
    {
        Settings = AppSettings.Load(AppSettings.DefaultPath);
        ApplyTheme();
        SystemEvents.UserPreferenceChanged += (_, args) =>
        {
            if (args.Category == UserPreferenceCategory.General && Settings.EffectiveTheme == ThemeMode.System)
                Current.Dispatcher.BeginInvoke(ApplyTheme);
        };

        // Safe mode: an error in one page shows a message and the program stays open.
        DispatcherUnhandledException += (_, args) =>
        {
            args.Handled = true;
            Remember(args.Exception);
            if (Current.MainWindow is { IsLoaded: true } w)
                MessageDialog.Show(w, "Something went wrong",
                    "Earl caught an error, and the program stays open. If it happens again, click \"Report a bug\". " +
                    "The error text is already in the report, and you can read it before you send.");
        };
        TaskScheduler.UnobservedTaskException += (_, args) => { args.SetObserved(); Remember(args.Exception); };
        base.OnStartup(e);
    }

    public static void Remember(Exception ex)
    {
        var inner = ex is AggregateException { InnerException: { } i } ? i : ex;
        var frames = (inner.StackTrace ?? "").Split('\n').Take(6).Select(l => l.Trim());
        LastError = $"{inner.GetType().Name}: {inner.Message}\n" + string.Join("\n", frames);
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

    /// <summary>Puts the light or dark colors into the app resources. All styles use DynamicResource, so the change is instant.</summary>
    public static void ApplyTheme()
    {
        IsDark = Settings.IsDark(WindowsIsDark());
        var resources = Current.Resources;
        foreach (var (key, rgb) in Palette.For(IsDark).Concat(Palette.Pops))
        {
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            resources[key] = brush;
        }
        foreach (Window w in Current.Windows) SetDarkTitleBar(w, IsDark);
        ThemeChanged?.Invoke();
    }

    /// <summary>Sets the theme choice and saves it on this PC.</summary>
    public static void SetTheme(ThemeMode mode)
    {
        Settings.Theme = mode;
        Settings.DarkMode = mode == ThemeMode.Dark;
        ApplyTheme();
        Settings.Save(AppSettings.DefaultPath);
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

    /// <summary>Makes the Windows title bar dark too (Windows 10 2004 and later; older Windows ignore it).</summary>
    public static void SetDarkTitleBar(Window window, bool dark)
    {
        var hwnd = new WindowInteropHelper(window).Handle;
        if (hwnd == IntPtr.Zero) return;
        var on = dark ? 1 : 0;
        try { DwmSetWindowAttribute(hwnd, 20, ref on, sizeof(int)); }
        catch (DllNotFoundException) { }
        catch (EntryPointNotFoundException) { }
    }
}
