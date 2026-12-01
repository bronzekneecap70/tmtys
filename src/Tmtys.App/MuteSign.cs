using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Tmtys.App;

/// <summary>
/// The small "MIC MUTED" / "MIC ON" sign in the bottom-right corner of the primary monitor, for 2 seconds.
/// It stays on top of windowed games, never takes the keyboard focus and lets clicks go through.
/// It has no title bar, so the title bar rule does not apply; it uses the theme colors.
/// </summary>
public sealed class MuteSign : Window
{
    private static MuteSign? _sign;
    private readonly DispatcherTimer _hide = new() { Interval = TimeSpan.FromSeconds(2) };
    private readonly TextBlock _title = new() { FontSize = 20 };
    private readonly TextBlock _detail = new() { FontSize = 12, TextWrapping = TextWrapping.Wrap, MaxWidth = 260 };
    private readonly Border _stripe = new() { Width = 6, Margin = new Thickness(0, 0, 12, 0) };

    private MuteSign()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        Topmost = true;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight;
        _title.SetResourceReference(TextBlock.FontFamilyProperty, "TitleFont");
        _title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
        _detail.SetResourceReference(TextBlock.ForegroundProperty, "MutedBrush");
        var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        text.Children.Add(_title);
        text.Children.Add(_detail);
        var row = new DockPanel();
        DockPanel.SetDock(_stripe, Dock.Left);
        row.Children.Add(_stripe);
        row.Children.Add(text);
        var card = new Border { CornerRadius = new CornerRadius(10), Padding = new Thickness(12, 10, 18, 12), BorderThickness = new Thickness(1), Child = row };
        card.SetResourceReference(Border.BackgroundProperty, "CardBrush");
        card.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        Content = card;
        _hide.Tick += (_, _) => { _hide.Stop(); Hide(); };
        SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            SetWindowLong(hwnd, ExStyle, GetWindowLong(hwnd, ExStyle) | NoActivate | ToolWindow | Transparent);
        };
        SizeChanged += (_, _) => PlaceBottomRight();
    }

    /// <summary>Layout screenshots: the sign content without the window.</summary>
    public static FrameworkElement PreviewContent(string title, string detail, string popKey)
    {
        var sign = new MuteSign();
        sign._title.Text = title;
        sign._detail.Text = detail;
        sign._stripe.SetResourceReference(Border.BackgroundProperty, popKey);
        var content = (FrameworkElement)sign.Content;
        sign.Content = null;
        sign.Close();
        return content;
    }

    public static void Show(string title, string detail, string popKey, double seconds = 2)
    {
        _sign ??= new MuteSign();
        _sign._title.Text = title;
        _sign._detail.Text = detail;
        _sign._stripe.SetResourceReference(Border.BackgroundProperty, popKey);
        _sign.Show();
        _sign.PlaceBottomRight();
        _sign._hide.Stop();
        _sign._hide.Interval = TimeSpan.FromSeconds(seconds);
        _sign._hide.Start();
    }

    private void PlaceBottomRight()
    {
        var area = SystemParameters.WorkArea; // primary monitor (family rule)
        Left = area.Right - ActualWidth - 24;
        Top = area.Bottom - ActualHeight - 24;
    }

    private const int ExStyle = -20, NoActivate = 0x08000000, ToolWindow = 0x80, Transparent = 0x20;

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
}
