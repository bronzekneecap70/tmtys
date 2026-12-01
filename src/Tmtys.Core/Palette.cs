namespace Tmtys.Core;

/// <summary>
/// The 70s palette: muted cream, brown and mustard yellow, with bright primary "pops"
/// (a red, yellow, green and blue stripe). Light is the default; Dark is the dark mode toggle.
/// Colors are 0xRRGGBB. The app turns each key into a brush with the same name.
/// </summary>
public static class Palette
{
    public static readonly IReadOnlyDictionary<string, int> Light = new Dictionary<string, int>
    {
        ["BgBrush"] = 0xF2E6CC,
        ["SidebarBrush"] = 0xE6D3AC,
        ["CardBrush"] = 0xFAF2E0,
        ["InputBrush"] = 0xFFF9EC,
        ["HoverBrush"] = 0xEADBB8,
        ["LineBrush"] = 0xCDB78E,
        ["TextBrush"] = 0x3B2A1E,
        ["MutedBrush"] = 0x6E5340,
        ["AccentBrush"] = 0xD9A83C,
        ["AccentHoverBrush"] = 0xE6BC5C,
        ["OnAccentBrush"] = 0x3B2A1E,
        ["BrownBrush"] = 0x7A4E2C,
        ["BubbleBrush"] = 0xFFFDF6,
        ["OutlineBrush"] = 0x3B2A1E,
    };

    public static readonly IReadOnlyDictionary<string, int> Dark = new Dictionary<string, int>
    {
        ["BgBrush"] = 0x2A1E16,
        ["SidebarBrush"] = 0x231912,
        ["CardBrush"] = 0x3A2A1F,
        ["InputBrush"] = 0x463427,
        ["HoverBrush"] = 0x4E3B2C,
        ["LineBrush"] = 0x5A4532,
        ["TextBrush"] = 0xF2E6CC,
        ["MutedBrush"] = 0xC2A98A,
        ["AccentBrush"] = 0xD9A83C,
        ["AccentHoverBrush"] = 0xE6BC5C,
        ["OnAccentBrush"] = 0x2A1E16,
        ["BrownBrush"] = 0xD8B48A,
        ["BubbleBrush"] = 0xF2E6CC,
        ["OutlineBrush"] = 0x2A1E16,
    };

    /// <summary>The pops. Same in light and dark. Always shown with a word too, never color alone.</summary>
    public static readonly IReadOnlyDictionary<string, int> Pops = new Dictionary<string, int>
    {
        ["PopRedBrush"] = 0xE8463A,
        ["PopYellowBrush"] = 0xF7C531,
        ["PopGreenBrush"] = 0x3AA655,
        ["PopBlueBrush"] = 0x2F6FD6,
    };

    public static IReadOnlyDictionary<string, int> For(bool dark) => dark ? Dark : Light;

    /// <summary>0xRRGGBB as a Windows COLORREF (0x00BBGGRR), for the title bar colors.</summary>
    public static int ColorRef(int rgb) => ((rgb >> 16) & 0xFF) | (rgb & 0xFF00) | ((rgb & 0xFF) << 16);

    /// <summary>WCAG contrast ratio of two colors (1 to 21).</summary>
    public static double Contrast(int a, int b)
    {
        double la = Luminance(a), lb = Luminance(b);
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private static double Luminance(int rgb)
    {
        static double Channel(int c)
        {
            var s = c / 255.0;
            return s <= 0.03928 ? s / 12.92 : Math.Pow((s + 0.055) / 1.055, 2.4);
        }
        return 0.2126 * Channel((rgb >> 16) & 0xFF) + 0.7152 * Channel((rgb >> 8) & 0xFF) + 0.0722 * Channel(rgb & 0xFF);
    }
}
