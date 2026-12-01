using System.Windows.Threading;
using Tmtys.Core;

namespace Tmtys.App.Services;

/// <summary>
/// Holiday costumes for Earl and his UFO. Uses only the PC clock (no network). Checks again every minute,
/// so the costume comes and goes at midnight while the program is open. The user can turn costumes off
/// (Settings > Earl). For a preview, start the program with --holiday=christmas (or another holiday).
/// </summary>
public static class HolidayCostume
{
    private static readonly DispatcherTimer Clock = new() { Interval = TimeSpan.FromMinutes(1) };
    private static Holiday? _preview;
    private static Func<bool> _enabled = () => true;

    public static Holiday Current { get; private set; } = Holiday.None;

    /// <summary>Raised on the UI thread when the costume changes.</summary>
    public static event Action? Changed;

    public static void Start(Func<bool> enabled)
    {
        _enabled = enabled;
        foreach (var arg in Environment.GetCommandLineArgs())
            if (arg.StartsWith("--holiday=", StringComparison.OrdinalIgnoreCase) &&
                Enum.TryParse<Holiday>(arg["--holiday=".Length..].Replace("'", "").Replace(".", "").Replace(" ", ""), true, out var h))
                _preview = h;
        Clock.Tick += (_, _) => Refresh();
        Clock.Start();
        Refresh();
    }

    /// <summary>For the layout screenshots: show one holiday (None = back to the clock).</summary>
    public static void Preview(Holiday? holiday) { _preview = holiday; Refresh(); }

    /// <summary>The frame name with the costume, for example "earl_ok@christmas" (or the plain name).</summary>
    public static string Dress(string frame)
    {
        if (Current == Holiday.None) return frame;
        var name = $"{frame}@{Current.ToString().ToLowerInvariant()}";
        return Art.EarlHolidayArt.Frames.ContainsKey(name) ? name : frame;
    }

    public static void Refresh()
    {
        var now = !_enabled() ? Holiday.None : _preview ?? Holidays.Active(DateOnly.FromDateTime(DateTime.Now));
        if (now == Current) return;
        Current = now;
        Log.Info("Holiday costume: " + now);
        Changed?.Invoke();
    }

    /// <summary>A holiday saying about half of the time while a costume shows; otherwise null.</summary>
    public static string? MaybeQuote(Random random)
    {
        var quotes = Holidays.Quotes(Current);
        return quotes.Count > 0 && random.Next(2) == 0 ? quotes[random.Next(quotes.Count)] : null;
    }
}
