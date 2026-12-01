namespace Tmtys.Core;

/// <summary>
/// Family rule: tab names are written like book and movie titles. Each word starts with a capital letter,
/// except short articles, prepositions and conjunctions in the middle ("Speakers and Headsets").
/// </summary>
public static class Titles
{
    private static readonly HashSet<string> Small = new(StringComparer.Ordinal)
    {
        "a", "an", "the", "and", "but", "or", "nor", "for", "so", "yet", "as", "at", "by", "in", "of", "on", "to", "up", "via",
    };

    public static bool IsTitleCase(string title)
    {
        var words = title.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        for (var i = 0; i < words.Length; i++)
        {
            var w = words[i];
            if (!char.IsLetter(w[0])) continue; // "6 Places"
            var first = i == 0 || i == words.Length - 1;
            if (!first && Small.Contains(w)) continue;
            if (!char.IsUpper(w[0])) return false;
        }
        return true;
    }
}
