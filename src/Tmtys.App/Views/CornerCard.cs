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
/// The small card in the bottom-right corner of the primary monitor. Two kinds:
/// <list type="bullet">
/// <item>New device: a mic, speaker or headset is plugged in for the first time and Windows does not use it ("Use it" / "Not now").</item>
/// <item>Sound changed: Windows, a game or another app moved the sound or the mic to another device ("Put it back" / "Keep it").</item>
/// </list>
/// It also shows while the window is in the tray. It never takes the focus from a game (clicks still work). It closes by itself
/// after the time in Settings (default 20 s), but not while the mouse is on it. Not animated (normal pop-up rule).
/// Every change from a card goes through the fix runner, so the blue Undo button puts it back.
/// </summary>
public sealed class CornerCard : Window
{
    private static CornerCard? _open;
    private readonly DispatcherTimer _close = new() { Interval = TimeSpan.FromSeconds(Math.Max(5, App.Settings.NewDeviceSeconds)) };

    private CornerCard(string title, string lines, string question, string popKey, Func<Action, Button[]> buttons)
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;

        var stripe = new Border { Height = 4, CornerRadius = new CornerRadius(2), Margin = new Thickness(0, 0, 0, 10) };
        stripe.SetResourceReference(Border.BackgroundProperty, popKey);
        var body = new StackPanel { Width = 300 };
        body.Children.Add(stripe);
        body.Children.Add(Ui.Text(title, 16, bold: true));
        body.Children.Add(Ui.Text(lines, 13, margin: new Thickness(0, 4, 0, 4)));
        body.Children.Add(Ui.Text(question, 13, muted: true));
        body.Children.Add(Ui.Row(buttons(Close)));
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

    // ---------- New device ----------

    private static CornerCard NewDevice(IReadOnlyList<AudioDevice> devices) => new(
        NewDevices.Title(devices),
        string.Join("\n", devices.Select(d => (d.Flow == Flow.Input ? "Mic: " : "Sound: ") + d.Name)),
        devices.Count == 1 ? "Windows does not use it now. Use it?" : "Windows does not use them now. Use them?",
        "PopBlueBrush",
        close => new[]
        {
            Ui.Button("Use it", (_, _) => { UseNew(devices); close(); }, main: true,
                tooltip: "Windows uses it for all sound and for chat apps. The blue Undo button in my window puts the old one back."),
            Ui.Button("Not now", (_, _) => close(), tooltip: App.Settings.NewDeviceEveryTime
                ? "Nothing changes. I ask again the next time you plug it in." : "Nothing changes. I do not ask again for this device."),
        });

    public static void ShowNewDevice(IReadOnlyList<AudioDevice> devices) => Open(NewDevice(devices));

    private static void UseNew(IReadOnlyList<AudioDevice> devices)
    {
        Log.Info("New device card: use it");
        // One device for each direction: a headset has one speaker part and one mic part.
        var fixes = devices.GroupBy(d => d.Flow).Select(g => g.First())
            .Select(d => (Fix)new Fix.UseDevice(d.Id, d.Flow, d.Name)).ToList();
        Shell.ApplyAll(fixes, quiet: true);
    }

    // ---------- Sound changed ----------

    private static CornerCard SoundChanged(IReadOnlyList<(AudioDevice Old, AudioDevice New)> changes) => new(
        "Your sound changed",
        string.Join("\n", changes.Select(c => c.New.Flow == Flow.Input
            ? $"Mic now: {c.New.Name}\nMic before: {c.Old.Name}"
            : $"Sound now: {c.New.Name}\nSound before: {c.Old.Name}")),
        "Windows or another app changed it. Put the old one back?",
        "PopYellowBrush",
        close => new[]
        {
            Ui.Button("Put it back", (_, _) => { PutBack(changes); close(); }, main: true,
                tooltip: "Windows uses your old device again, for all sound and for chat apps. The blue Undo button in my window can undo this."),
            Ui.Button("Keep it", (_, _) => { Log.Info("Sound changed card: keep it"); close(); }, tooltip: "Nothing changes."),
        });

    public static void ShowSoundChanged(IReadOnlyList<(AudioDevice Old, AudioDevice New)> changes) => Open(SoundChanged(changes));

    private static void PutBack(IReadOnlyList<(AudioDevice Old, AudioDevice New)> changes)
    {
        Log.Info("Sound changed card: put it back");
        Shell.ApplyAll(changes.Select(c => (Fix)new Fix.UseDevice(c.Old.Id, c.Old.Flow, c.Old.Name)).ToList(), quiet: true);
    }

    // ---------- Common ----------

    private static void Open(CornerCard card)
    {
        _open?.Close();
        _open = card;
        _open.Show();
    }

    /// <summary>Layout screenshots: the card content without the window.</summary>
    public static FrameworkElement PreviewNewDevice(IReadOnlyList<AudioDevice> devices) => Preview(NewDevice(devices));

    /// <summary>Layout screenshots: the card content without the window.</summary>
    public static FrameworkElement PreviewSoundChanged(IReadOnlyList<(AudioDevice Old, AudioDevice New)> changes) => Preview(SoundChanged(changes));

    private static FrameworkElement Preview(CornerCard w)
    {
        var content = (FrameworkElement)w.Content;
        w.Content = null;
        w.Close();
        return content;
    }

    private const int ExStyle = -20, NoActivate = 0x08000000, ToolWindow = 0x80;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
