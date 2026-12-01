using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace Tmtys.App.Views;

/// <summary>Small builders for themed UI made in code. All colors are resource references, so dark mode switches them.</summary>
public static class Ui
{
    public static TextBlock Text(string text, double size = 14, bool muted = false, bool bold = false, Thickness? margin = null)
    {
        var t = new TextBlock { Text = text, FontSize = size, TextWrapping = TextWrapping.Wrap, Margin = margin ?? new Thickness(0) };
        if (bold) t.FontWeight = FontWeights.SemiBold;
        t.SetResourceReference(TextBlock.ForegroundProperty, muted ? "MutedBrush" : "TextBrush");
        return t;
    }

    public static TextBlock Heading(string text) => Text(text, 18, bold: true, margin: new Thickness(0, 0, 0, 6));

    public static Border Card(params UIElement[] children)
    {
        var panel = new StackPanel();
        foreach (var c in children) panel.Children.Add(c);
        var card = new Border { Child = panel, Margin = new Thickness(0, 0, 0, 12) };
        card.SetResourceReference(FrameworkElement.StyleProperty, "Card");
        return card;
    }

    /// <summary>A colored tag. Every tag has a hover explanation and a word (never color alone).</summary>
    public static Border Tag(string text, string popKey, string tooltip)
    {
        var t = new TextBlock { Text = text, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = popKey == "PopYellowBrush" ? new SolidColorBrush(Color.FromRgb(0x3B, 0x2A, 0x1E)) : Brushes.White };
        var b = new Border { Child = t, CornerRadius = new CornerRadius(9), Padding = new Thickness(9, 2, 9, 2), Margin = new Thickness(0, 0, 6, 4),
            VerticalAlignment = VerticalAlignment.Center, ToolTip = tooltip };
        b.SetResourceReference(Border.BackgroundProperty, popKey);
        return b;
    }

    /// <summary>The ⓘ hover mark: the details show on hover, so the page itself stays short.
    /// The tooltip is plain text: the themed ToolTip style wraps it (a control as tooltip would show its type name).</summary>
    public static Border InfoMark(string more)
    {
        var i = new TextBlock { Text = "i", FontSize = 12, FontWeight = FontWeights.Bold, FontStyle = FontStyles.Italic,
            HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        i.SetResourceReference(TextBlock.ForegroundProperty, "BrownBrush");
        var mark = new Border
        {
            Width = 20, Height = 20, CornerRadius = new CornerRadius(10), Margin = new Thickness(8, 0, 0, 0), BorderThickness = new Thickness(1),
            VerticalAlignment = VerticalAlignment.Top, Cursor = System.Windows.Input.Cursors.Help, ToolTip = more, Child = i, Focusable = false,
        };
        mark.SetResourceReference(Border.BackgroundProperty, "InputBrush");
        mark.SetResourceReference(Border.BorderBrushProperty, "LineBrush");
        ToolTipService.SetInitialShowDelay(mark, 150);
        ToolTipService.SetShowDuration(mark, 30000);
        return mark;
    }

    /// <summary>One short line with a ⓘ mark for the details.</summary>
    public static DockPanel Short(string line, string more, double size = 13, bool muted = true)
    {
        var row = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
        var mark = InfoMark(more);
        DockPanel.SetDock(mark, Dock.Right);
        row.Children.Add(mark);
        row.Children.Add(Text(line, size, muted));
        return row;
    }

    public static Button Button(string text, RoutedEventHandler click, bool main = false, string? tooltip = null)
    {
        var b = new Button { Content = text, Margin = new Thickness(0, 8, 8, 0), ToolTip = tooltip };
        b.SetResourceReference(FrameworkElement.StyleProperty, main ? "MainButton" : "GhostButton");
        b.Click += click;
        return b;
    }

    public static WrapPanel Row(params UIElement[] children)
    {
        var w = new WrapPanel();
        foreach (var c in children) w.Children.Add(c);
        return w;
    }

    public static TabControl Tabs(params (string Header, Func<UIElement> Build)[] tabs)
    {
        var control = new TabControl();
        foreach (var (header, build) in tabs)
        {
            var item = new TabItem { Header = header };
            var b = build;
            // Build the content when the tab opens, so a closed tab does not use the mic or the speakers.
            item.Content = new ContentControl { Focusable = false, VerticalAlignment = VerticalAlignment.Top };
            control.Items.Add(item);
            item.Tag = b;
        }
        control.SelectionChanged += (s, e) =>
        {
            if (e.OriginalSource != control) return;
            foreach (TabItem item in control.Items)
                if (item.Content is ContentControl cc)
                    cc.Content = item.IsSelected ? MainWindow.SafeBuild((Func<UIElement>)item.Tag) : null;
        };
        control.SelectedIndex = 0;
        return control;
    }
}

/// <summary>The level bar: 24 blocks, green, then yellow, then red at the top (with words around it, never color alone).</summary>
public sealed class LevelBar : WrapPanel
{
    private const int Count = 24;
    private readonly Rectangle[] _blocks = new Rectangle[Count];

    public LevelBar()
    {
        Orientation = Orientation.Horizontal;
        Margin = new Thickness(0, 8, 0, 4);
        ToolTip = "How loud your mic hears you now. Green is good. Yellow is loud. Red is too loud.";
        for (var i = 0; i < Count; i++)
        {
            _blocks[i] = new Rectangle { Width = 14, Height = 26, Margin = new Thickness(0, 0, 4, 0), RadiusX = 2, RadiusY = 2 };
            Children.Add(_blocks[i]);
        }
        Set(0);
    }

    public void Set(float peak)
    {
        var lit = Tmtys.Core.Audio.Signal.Segments(peak, Count);
        for (var i = 0; i < Count; i++)
        {
            var key = i >= lit ? "LineBrush" : i < 16 ? "PopGreenBrush" : i < 21 ? "PopYellowBrush" : "PopRedBrush";
            _blocks[i].SetResourceReference(Shape.FillProperty, key);
        }
    }
}
