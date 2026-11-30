using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Tmtys.Core;

namespace Tmtys.App;

public partial class App : Application
{
    public static AppSettings Settings { get; private set; } = new();

    /// <summary>Raised after the user turns dark mode on or off.</summary>
    public static event Action? ThemeChanged;

    protected override void OnStartup(StartupEventArgs e)
    {
        Settings = AppSettings.Load(AppSettings.DefaultPath);
        ApplyTheme(Settings.DarkMode);
        base.OnStartup(e);
    }

    /// <summary>Puts the light or dark colors into the app resources. All styles use DynamicResource, so the change is instant.</summary>
    public static void ApplyTheme(bool dark)
    {
        var resources = Current.Resources;
        foreach (var (key, rgb) in Palette.For(dark).Concat(Palette.Pops))
        {
            var brush = new SolidColorBrush(Color.FromRgb((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb));
            brush.Freeze();
            resources[key] = brush;
        }
        foreach (Window w in Current.Windows) SetDarkTitleBar(w, dark);
        ThemeChanged?.Invoke();
    }

    /// <summary>Turns dark mode on or off and saves the choice on this PC.</summary>
    public static void SetDarkMode(bool dark)
    {
        if (Settings.DarkMode == dark) return;
        Settings.DarkMode = dark;
        ApplyTheme(dark);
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
