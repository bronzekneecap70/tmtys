using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Tmtys.Core.Audio;
using Tmtys.App.Services;

namespace Tmtys.App.Views;

/// <summary>
/// The small card in the bottom-right corner of the primary monitor when a mic, speaker or headset is plugged in
/// for the first time and Windows does not use it: "Use it" or "Not now". It also shows while the window is in the tray.
/// It never takes the focus from a game (clicks still work). It closes by itself after the time in Settings (default 20 s), but
/// not while the mouse is on it. Not animated (normal pop-up rule).
/// </summary>
public sealed class NewDeviceCard : Window
{
    private static NewDeviceCard? _open;
    private readonly DispatcherTimer _close = new() { Interval = TimeSpan.FromSeconds(Math.Max(5, App.Settings.NewDeviceSeconds)) };

    private NewDeviceCard(IReadOnlyList<AudioDevice> devices)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;

        var names = string.Join("\n", devices.Select(d => (d.Flow == Flow.Input ? "Mic: " : "Sound: ") + d.Name));
        var use = Ui.Button("Use it", (_, _) => { Use(devices); Close(); }, main: true,
            tooltip: "Windows uses it for all sound and for chat apps. The blue Undo button in my window puts the old one back.");
        var later = Ui.Button("Not now", (_, _) => Close(), tooltip: App.Settings.NewDeviceEveryTime ? "Nothing changes. I ask again the next time you plug it in." : "Nothing changes. I do not ask again for this device.");
        var stripe = new Border { Height = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 0, 10) };
        stripe.SetResourceReference(Border.BackgroundProperty, "PopBlueBrush");
        var body = new StackPanel { Width = 300 };
        body.Children.Add(stripe);
        body.Children.Add(Ui.Text(NewDevices.Title(devices), 16, bold: true));
        body.Children.Add(Ui.Text(names, 13, margin: new Thickness(0, 4, 0, 4)));
        body.Children.Add(Ui.Text(devices.Count == 1 ? "Windows does not use it now. Use it?" : "Windows does not use them now. Use them?", 13, muted: true));
        body.Children.Add(Ui.Row(use, later));
        var card = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(14, 12, 14, 14), BorderThickness = new Thickness(1), Child = body };
        card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        Content = card;

        _close.Tick += (_, _) => { if (!IsMouseOver) Close(); };
        Loaded += (_, _) => { if (App.Settings.NewDeviceSeconds > 0) _close.Start(); };
        Closed += (_, _) => { _close.Stop(); if (_open == this) _open = null; };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, ExStyle, GetWindowLong(hwnd, ExStyle) | NoActivate | ToolWindow);
        };
        SizeChanged += (_, _) =>
        {
            var area = SystemParameters.WorkArea; // primary monitor (family rule)
            Left = area.Right - ActualWidth - 24;
            Top = area.Bottom - ActualHeight - 24;
        };
    }

    /// <summary>Layout screenshots: the card content without the window.</summary>
    public static FrameworkElement PreviewContent(IReadOnlyList<AudioDevice> devices)
    {
        var w = new NewDeviceCard(devices);
        var content = (FrameworkElement)w.Content;
        w.Content = null;
        w.Close();
        return content;
    }

    public static void Show(IReadOnlyList<AudioDevice> devices)
    {
        _open?.Close();
        _open = new NewDeviceCard(devices);
        _open.Show();
    }

    private static void Use(IReadOnlyList<AudioDevice> devices)
    {
        Log.Info("New device card: use it");
        // One device for each direction: a headset has one speaker part and one mic part.
        var fixes = devices.GroupBy(d => d.Flow).Select(g => g.First())
            .Select(d => (Fix)new Fix.UseDevice(d.Id, d.Flow, d.Name)).ToList();
        Shell.ApplyAll(fixes, quiet: true);
    }

    private const int ExStyle = -20, NoActivate = 0x08000000, ToolWindow = 0x80;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
