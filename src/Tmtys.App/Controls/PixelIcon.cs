using System.Windows;
using System.Windows.Media;

namespace Tmtys.App.Controls;

/// <summary>A small 10x8 pixel icon (setup icons), drawn crisp in the text color of the theme.</summary>
public sealed class PixelIcon : FrameworkElement
{
    private static readonly string[][] Art =
    {
        // Controller
        new[] { "..........", ".########.", "##.####.##", "#...##.#.#", "##.####.##", "##########", "###....###", "##......##" },
        // Headset
        new[] { "...####...", "..#....#..", ".#......#.", ".#......#.", "##......##", "##......##", "##......##", ".........." },
        // Briefcase
        new[] { "...####...", "...#..#...", "##########", "##########", "####..####", "##########", "##########", ".........." },
        // Music note
        new[] { "....######", "....######", "....#....#", "....#....#", "....#....#", "..###..###", ".####.####", "..##...##." },
        // Movie (clapper board)
        new[] { "#.#.#.#.##", "##########", "..........", "##########", "#........#", "#........#", "#........#", "##########" },
        // Microphone
        new[] { "...####...", "..######..", "..######..", "..######..", ".#.####.#.", "..#....#..", "....##....", "..######.." },
        // Moon
        new[] { "...####...", ".###......", "###.......", "###.......", "###.......", "####......", ".######...", "...####..." },
        // Star
        new[] { "....##....", "....##....", "##########", ".########.", "..######..", "..##..##..", ".##....##.", ".#......#." },
    };

    public static readonly DependencyProperty IndexProperty = DependencyProperty.Register(nameof(Index), typeof(int), typeof(PixelIcon),
        new FrameworkPropertyMetadata(0, FrameworkPropertyMetadataOptions.AffectsRender));

    public static readonly DependencyProperty FillProperty = DependencyProperty.Register(nameof(Fill), typeof(Brush), typeof(PixelIcon),
        new FrameworkPropertyMetadata(Brushes.Black, FrameworkPropertyMetadataOptions.AffectsRender));

    public int Index { get => (int)GetValue(IndexProperty); set => SetValue(IndexProperty, value); }
    public Brush Fill { get => (Brush)GetValue(FillProperty); set => SetValue(FillProperty, value); }

    /// <summary>Size of one pixel in device-independent units.</summary>
    public int Scale { get; init; } = 3;

    public PixelIcon()
    {
        SnapsToDevicePixels = true;
        SetResourceReference(FillProperty, "TextBrush");
    }

    protected override Size MeasureOverride(Size availableSize) => new(10 * Scale, 8 * Scale);

    protected override void OnRender(DrawingContext dc)
    {
        var rows = Art[Math.Clamp(Index, 0, Art.Length - 1)];
        for (var y = 0; y < rows.Length; y++)
            for (var x = 0; x < rows[y].Length; x++)
                if (rows[y][x] == '#') dc.DrawRectangle(Fill, null, new Rect(x * Scale, y * Scale, Scale, Scale));
    }
}
