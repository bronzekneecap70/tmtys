namespace Tmtys.Core;

/// <summary>
/// Family rule 16: the full-body mascot in the bottom-right corner is about 1/4 of the window's inner height,
/// kept between 180 and 300 screen pixels, at the largest whole pixel scale that fits (crisp pixel art).
/// </summary>
public static class MascotSize
{
    public const double MinHeight = 180, MaxHeight = 300;

    /// <summary>Screen pixels per art pixel for a mascot that is <paramref name="artRows"/> art pixels tall.</summary>
    public static int Scale(double innerHeight, int artRows)
    {
        var target = Math.Clamp(innerHeight / 4, MinHeight, MaxHeight);
        var min = (int)Math.Ceiling(MinHeight / artRows);
        var max = (int)Math.Floor(MaxHeight / artRows);
        return Math.Clamp((int)Math.Floor(target / artRows), Math.Max(1, Math.Min(min, max)), Math.Max(1, max));
    }
}
