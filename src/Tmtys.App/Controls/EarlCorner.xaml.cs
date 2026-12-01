using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tmtys.Core;

namespace Tmtys.App.Controls;

/// <summary>
/// Earl E. Adopter and his UFO. Idle: Earl bounces (two frames), the UFO lights blink, and Earl says
/// a new idle saying every 30 to 60 seconds. A click on Earl makes his fake mustache slip.
/// <see cref="Say"/> pops the bubble in with a few hard steps and types the text letter by letter.
/// When Windows animations are off, everything stands still and the text shows at once.
/// </summary>
public partial class EarlCorner : UserControl
{
    private static readonly double[] PopSteps = { 0.55, 0.85, 1.06, 1.0 };

    private readonly DispatcherTimer _bounce = new() { Interval = TimeSpan.FromMilliseconds(500) };
    private readonly DispatcherTimer _blink = new() { Interval = TimeSpan.FromMilliseconds(650) };
    private readonly DispatcherTimer _idle = new();
    private readonly DispatcherTimer _pop = new() { Interval = TimeSpan.FromMilliseconds(45) };
    private readonly DispatcherTimer _type = new() { Interval = TimeSpan.FromMilliseconds(24) };
    private readonly DispatcherTimer _slip = new() { Interval = TimeSpan.FromMilliseconds(1600) };
    private readonly Random _random = new();
    private string? _last;
    private string _text = "";
    private int _shown;
    private int _popStep;
    private bool _up, _blinkOn, _slipping;

    public EarlCorner()
    {
        InitializeComponent();
        _bounce.Tick += (_, _) => { _up = !_up; UpdateFrames(); };
        _blink.Tick += (_, _) => { _blinkOn = !_blinkOn; UpdateFrames(); };
        _idle.Tick += (_, _) => { SayIdle(); ScheduleIdle(); };
        _pop.Tick += OnPopTick;
        _type.Tick += OnTypeTick;
        _slip.Tick += (_, _) => { _slip.Stop(); _slipping = false; UpdateFrames(); };
        Earl.MouseLeftButtonUp += (_, e) => { OnEarlClick(); e.Handled = true; };
        Ufo.MouseLeftButtonUp += (_, e) => { Say("That is not my UFO under the tarp. It is a food truck."); e.Handled = true; };
        Loaded += async (_, _) => await WalkInAsync();
        // Subscribe while loaded (the control can be unloaded and loaded again, for example by the layout screenshots).
        Loaded += (_, _) => { Services.HolidayCostume.Changed -= OnCostumeChanged; Services.HolidayCostume.Changed += OnCostumeChanged; UpdateFrames(); };
        Unloaded += (_, _) => { Services.HolidayCostume.Changed -= OnCostumeChanged; _bounce.Stop(); _blink.Stop(); _idle.Stop(); _pop.Stop(); _type.Stop(); _slip.Stop(); };
    }

    private static bool Animate => SystemParameters.ClientAreaAnimation;

    /// <summary>Earl's full-body height in art pixels (with the free row for the bounce).</summary>
    public const int ArtRows = 60;

    /// <summary>The width Earl's column needs at a size (the UFO is the widest part).</summary>
    public static double ColumnWidth(int size) => 46 * 2 * size + 12 * size + 12;

    /// <summary>
    /// Earl grows with the window (size 3 to 5, in screen pixels per art pixel). The UFO is twice his scale,
    /// so he still fits in it, and it stands behind him. The bubble tail keeps pointing at his beanie.
    /// </summary>
    public void SetSize(int size)
    {
        Earl.Scale = size;
        Ufo.Scale = 2 * size;
        Ufo.Margin = new Thickness(0, 0, 12 * size, 0);
        // The bubble (text + 2 borders + padding) must fit in Earl's column, or the words get cut.
        BubbleText.Width = Math.Min(230 + 20 * size, ColumnWidth(size) - 12 - 44);
        BubbleText.FontSize = size >= 5 ? 15 : size == 4 ? 14 : 13;
        BubbleText.LineHeight = BubbleText.FontSize + 6;
        Tail.Margin = new Thickness(0, -3, 24 * size - 9, 0);
    }

    private void OnCostumeChanged()
    {
        UpdateFrames();
        var quotes = Holidays.Quotes(Services.HolidayCostume.Current);
        if (quotes.Count > 0 && IsLoaded) Say(quotes[0]);
    }

    private void UpdateFrames()
    {
        Earl.Frame = Services.HolidayCostume.Dress(_slipping ? "earl_slip" : _up ? "earl_idle" : "earl_ok");
        Ufo.Frame = Services.HolidayCostume.Dress(_blinkOn ? "ufo_b" : "ufo_a");
    }

    private void OnEarlClick()
    {
        _slipping = true;
        UpdateFrames();
        _slip.Stop();
        _slip.Start();
        Say("My mustache is real. Please do not pull it.");
    }

    /// <summary>Earl walks in from the right side when the program starts and says one of his catchphrases.</summary>
    private async Task WalkInAsync()
    {
        if (Animate)
        {
            double[] xs = { 320, 230, 150, 85, 35, 8, -4, 0 };
            foreach (var x in xs) { Walk.X = x; await Task.Delay(45); }
            _bounce.Start();
            _blink.Start();
        }
        Walk.X = 0;
        var holiday = Holidays.Quotes(Services.HolidayCostume.Current);
        Say(holiday.Count > 0 ? holiday[0] : EarlQuotes.Catchphrases[_random.Next(EarlQuotes.Catchphrases.Count)]);
        ScheduleIdle();
    }

    private void ScheduleIdle()
    {
        _idle.Stop();
        _idle.Interval = TimeSpan.FromSeconds(_random.Next(30, 61));
        _idle.Start();
    }

    private void SayIdle() => Say(_last = Services.HolidayCostume.MaybeQuote(_random) ?? EarlQuotes.NextIdle(_random, _last));

    /// <summary>Shows a new speech bubble. Earl's speech is always in capital letters.</summary>
    public void Say(string text)
    {
        _pop.Stop();
        _type.Stop();
        _text = text.ToUpperInvariant();
        Bubble.Visibility = Visibility.Visible;
        ScheduleIdle();

        if (!Animate)
        {
            BubbleScale.ScaleX = BubbleScale.ScaleY = 1;
            BubbleText.Text = _text;
            return;
        }

        // Reserve the full size first so the bubble does not jump while the text types in.
        BubbleText.Text = _text;
        BubbleText.Measure(new Size(BubbleText.Width, double.PositiveInfinity));
        BubbleText.MinHeight = BubbleText.DesiredSize.Height;
        BubbleText.Text = "";
        _shown = 0;
        _popStep = 0;
        BubbleScale.ScaleX = BubbleScale.ScaleY = PopSteps[0];
        _pop.Start();
    }

    private void OnPopTick(object? sender, EventArgs e)
    {
        _popStep++;
        if (_popStep >= PopSteps.Length)
        {
            _pop.Stop();
            _type.Start();
            return;
        }
        BubbleScale.ScaleX = BubbleScale.ScaleY = PopSteps[_popStep];
    }

    private void OnTypeTick(object? sender, EventArgs e)
    {
        _shown = Math.Min(_text.Length, _shown + 2);
        BubbleText.Text = _text[.._shown];
        if (_shown >= _text.Length) _type.Stop();
    }
}
