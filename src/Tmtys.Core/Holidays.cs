namespace Tmtys.Core;

public enum Holiday { None, Halloween, Christmas, NewYear, Valentine, StPatrick, Easter, July4, Thanksgiving }

/// <summary>
/// Holiday costumes. Uses only the PC clock (no network). A costume shows from 7 days before the holiday
/// to 1 day after it, then Earl goes back to normal. When two windows touch (Christmas and New Year),
/// the holiday that is nearer wins; on a tie, the earlier holiday wins.
/// </summary>
public static class Holidays
{
    public const int DaysBefore = 7;
    public const int DaysAfter = 1;

    private static readonly Holiday[] All =
    {
        Holiday.NewYear, Holiday.Valentine, Holiday.StPatrick, Holiday.Easter,
        Holiday.July4, Holiday.Halloween, Holiday.Thanksgiving, Holiday.Christmas,
    };

    /// <summary>The holiday costume for this date, or <see cref="Holiday.None"/>.</summary>
    public static Holiday Active(DateOnly date)
    {
        var best = Holiday.None;
        var bestDistance = int.MaxValue;
        var bestDay = DateOnly.MaxValue;
        foreach (var year in new[] { date.Year - 1, date.Year, date.Year + 1 })
        foreach (var holiday in All)
        {
            var day = DayOf(holiday, year);
            var offset = date.DayNumber - day.DayNumber; // negative = before the holiday
            if (offset < -DaysBefore || offset > DaysAfter) continue;
            var distance = Math.Abs(offset);
            if (distance < bestDistance || (distance == bestDistance && day < bestDay))
            {
                best = holiday;
                bestDistance = distance;
                bestDay = day;
            }
        }
        return best;
    }

    /// <summary>The day of the holiday in a year.</summary>
    public static DateOnly DayOf(Holiday holiday, int year) => holiday switch
    {
        Holiday.NewYear => new DateOnly(year, 1, 1),
        Holiday.Valentine => new DateOnly(year, 2, 14),
        Holiday.StPatrick => new DateOnly(year, 3, 17),
        Holiday.Easter => EasterSunday(year),
        Holiday.July4 => new DateOnly(year, 7, 4),
        Holiday.Halloween => new DateOnly(year, 10, 31),
        Holiday.Thanksgiving => FourthThursdayOfNovember(year),
        Holiday.Christmas => new DateOnly(year, 12, 25),
        _ => throw new ArgumentOutOfRangeException(nameof(holiday)),
    };

    /// <summary>Western (Gregorian) Easter Sunday: the "Anonymous Gregorian" calculation.</summary>
    public static DateOnly EasterSunday(int year)
    {
        int a = year % 19, b = year / 100, c = year % 100, d = b / 4, e = b % 4;
        int f = (b + 8) / 25, g = (b - f + 1) / 3, h = (19 * a + b - d - g + 15) % 30;
        int i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451;
        int month = (h + l - 7 * m + 114) / 31, day = (h + l - 7 * m + 114) % 31 + 1;
        return new DateOnly(year, month, day);
    }

    /// <summary>US Thanksgiving: the 4th Thursday of November.</summary>
    public static DateOnly FourthThursdayOfNovember(int year)
    {
        var first = new DateOnly(year, 11, 1);
        var toThursday = ((int)DayOfWeek.Thursday - (int)first.DayOfWeek + 7) % 7;
        return first.AddDays(toThursday + 21);
    }

    /// <summary>
    /// Earl's holiday sayings. First person. Like all his lines: an alien hint always slips out and is corrected
    /// at once (owner rule, checked by a test).
    /// </summary>
    public static IReadOnlyList<string> Quotes(Holiday holiday) => holiday switch
    {
        Holiday.Halloween => new[]
        {
            "Ahh, my real face... I mean, my COSTUME! A very good costume.",
            "Trick or treat, fellow human. I am dressed as an alien. It is a costume. From Ohio.",
            "Spooky. Your mic is not haunted. It is muted.",
        },
        Holiday.Christmas => new[]
        {
            "On my planet we also have sweaters... I mean, in Ohio. We have sweaters in Ohio.",
            "All I want for Christmas is clear sound. In stereo.",
            "I put lights on my food truck. A normal food truck.",
        },
        Holiday.NewYear => new[]
        {
            "Happy new Earth year! I mean... new year. Just a normal year.",
            "My resolution: one mic, zero echo.",
            "Ten, nine, eight... check your mic before the party call.",
        },
        Holiday.Valentine => new[]
        {
            "I love you... in stereo.",
            "Roses are red, your mic is not muted. Good.",
            "Be my valentine, fellow human. Left ear AND right ear.",
        },
        Holiday.StPatrick => new[]
        {
            "Is the rainbow a portal? Asking for a friend. A normal friend. From Ohio.",
            "I found a pot of gold. It was a pot of good audio.",
            "Green is my lucky color. It is not my skin color. It is a hat.",
        },
        Holiday.Easter => new[]
        {
            "This egg is definitely not my ship. I mean, my food truck. It is an egg.",
            "Some bunny has their headphones on backwards. Check L and R.",
            "I hid an egg. Do not look under the tarp.",
        },
        Holiday.July4 => new[]
        {
            "Your fireworks are primitive... I mean, awesome! Very awesome.",
            "Stars, stripes and good stereo.",
            "Independence from echo. I approve.",
        },
        Holiday.Thanksgiving => new[]
        {
            "How do you humans... I mean, WE humans eat this? I am a normal human. Eating normally.",
            "I am thankful for clear sound and this whole turkey.",
            "Pass the gravy. And unmute your mic, Grandma.",
        },
        _ => Array.Empty<string>(),
    };

    /// <summary>Name for the user.</summary>
    public static string Name(Holiday holiday) => holiday switch
    {
        Holiday.NewYear => "New Year",
        Holiday.Valentine => "Valentine's Day",
        Holiday.StPatrick => "St. Patrick's Day",
        Holiday.July4 => "4th of July",
        _ => holiday.ToString(),
    };
}
