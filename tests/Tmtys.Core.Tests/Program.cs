using System.Reflection;
using System.Text.RegularExpressions;
using Tmtys.Core;

var tests = typeof(Tests).GetMethods(BindingFlags.Public | BindingFlags.Static);
var failed = 0;
foreach (var t in tests)
{
    try { t.Invoke(null, null); Console.WriteLine($"PASS {t.Name}"); }
    catch (TargetInvocationException e) { failed++; Console.WriteLine($"FAIL {t.Name}: {e.InnerException?.Message}"); }
}
Console.WriteLine($"{tests.Length - failed}/{tests.Length} passed");
return failed == 0 ? 0 : 1;

static class Tests
{
    static void Check(bool ok, string what) { if (!ok) throw new Exception(what); }

    static readonly string[] Tabs = { "My devices", "Mic test", "Speaker test", "Fix my problem", "App volumes", "Settings" };

    public static void EarlHasAllThreeCatchphrases()
    {
        Check(EarlQuotes.Catchphrases.Count == 3, "three catchphrases");
        foreach (var c in EarlQuotes.Catchphrases)
            Check(EarlQuotes.Idle.Contains(c), $"idle list has \"{c}\"");
    }

    public static void EarlHasAtLeastTwentySayings() => Check(EarlQuotes.Idle.Count >= 20, "at least 20 idle sayings");

    public static void EarlNeverSpeaksInTheThirdPerson()
    {
        foreach (var s in EarlQuotes.Idle.Concat(Tabs.Select(EarlQuotes.ForTab)))
            Check(!Regex.IsMatch(s, @"\b(Earl|EARL)\b"), $"\"{s}\" must not name Earl (he says \"I\")");
    }

    public static void EveryTabHasItsOwnLine()
    {
        foreach (var tab in Tabs)
            Check(!EarlQuotes.Catchphrases.Contains(EarlQuotes.ForTab(tab)), $"tab {tab} has its own line");
    }

    public static void NextIdleNeverRepeats()
    {
        var r = new Random(7);
        string? last = null;
        for (var i = 0; i < 500; i++)
        {
            var next = EarlQuotes.NextIdle(r, last);
            Check(next != last, "same saying two times in a row");
            last = next;
        }
    }

    public static void LightAndDarkHaveTheSameColors()
    {
        Check(Palette.Light.Keys.OrderBy(k => k).SequenceEqual(Palette.Dark.Keys.OrderBy(k => k)), "same keys in light and dark");
        Check(!Palette.Light.Keys.Intersect(Palette.Pops.Keys).Any(), "pops are separate");
    }

    public static void TextIsEasyToRead()
    {
        foreach (var dark in new[] { false, true })
        {
            var p = Palette.For(dark);
            var mode = dark ? "dark" : "light";
            foreach (var bg in new[] { "BgBrush", "SidebarBrush", "CardBrush", "InputBrush" })
            {
                Check(Palette.Contrast(p["TextBrush"], p[bg]) >= 7, $"{mode}: text on {bg}");
                Check(Palette.Contrast(p["MutedBrush"], p[bg]) >= 4.5, $"{mode}: soft text on {bg}");
            }
            Check(Palette.Contrast(p["OnAccentBrush"], p["AccentBrush"]) >= 4.5, $"{mode}: button text");
            Check(Palette.Contrast(p["OnAccentBrush"], p["AccentHoverBrush"]) >= 4.5, $"{mode}: button text on hover");
            Check(Palette.Contrast(p["OutlineBrush"], p["BubbleBrush"]) >= 7, $"{mode}: speech bubble text");
        }
    }

    public static void SettingsRoundTrip()
    {
        var path = Path.Combine(Path.GetTempPath(), "tmtys-test-" + Guid.NewGuid().ToString("N"), "settings.json");
        try
        {
            Check(!AppSettings.Load(path).DarkMode, "default is light");
            Check(AppSettings.Load(path).ShowEarl, "Earl shows by default");
            Check(new AppSettings { DarkMode = true, ShowEarl = false }.Save(path), "save works");
            var back = AppSettings.Load(path);
            Check(back.DarkMode && !back.ShowEarl, "values come back");
        }
        finally { Directory.Delete(Path.GetDirectoryName(path)!, true); }
    }

    public static void BrokenSettingsFileGivesDefaults()
    {
        var path = Path.Combine(Path.GetTempPath(), "tmtys-test-" + Guid.NewGuid().ToString("N") + ".json");
        try
        {
            File.WriteAllText(path, "{ this is not json");
            var s = AppSettings.Load(path);
            Check(!s.DarkMode && s.ShowEarl, "defaults");
        }
        finally { File.Delete(path); }
    }
}
