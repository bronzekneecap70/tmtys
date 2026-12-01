using System.Windows;
using System.Windows.Controls;
using Tmtys.App.Services;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Headphone test: a sound from 6 places (left, right, in front, behind, above, below). The user answers
/// "Yes" or "No" for each place. With Windows spatial sound on, Windows makes the places (real 3D).
/// Without it, the program makes a stereo estimate: left and right are exact, the other 4 are hard on plain stereo.
/// </summary>
public sealed class HeadphoneTestView : StackPanel
{
    private static readonly Direction[] Order = Enum.GetValues<Direction>();
    private readonly TextBlock _status = Ui.Text("", 14, margin: new Thickness(0, 10, 0, 0));
    private readonly WrapPanel _buttons = new();
    private readonly List<Direction> _missed = new();
    private int _step;
    private bool _spatial;
    private string? _deviceId;

    public HeadphoneTestView()
    {
        Loaded += (_, _) => Build();
    }

    private void Build()
    {
        foreach (var e in new FrameworkElement[] { _status, _buttons })
            if (e.Parent is Panel old) old.Children.Remove(e);
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        var output = Shell.Read().DefaultOutput;
        if (output == null)
        {
            Children.Add(Ui.Card(Ui.Heading("No headphones or speakers found"), Ui.Text("Plug them in. Then go to Fix my problem > I hear nothing.", muted: true)));
            return;
        }
        _deviceId = output.Id;
        _spatial = SpatialSound.IsOn(output.Id, Direction.Up) && SpatialSound.IsOn(output.Id, Direction.Down);
        Log.Info("Headphone test: " + (_spatial ? "spatial sound" : "stereo estimate"));

        var mode = _spatial
            ? Ui.Tag("SPATIAL SOUND", "PopGreenBrush", "Windows spatial sound (for example Windows Sonic for Headphones or Dolby Atmos) is on. Windows makes the 6 places itself, so they are real.")
            : Ui.Tag("STEREO ESTIMATE", "PopYellowBrush", "Spatial sound is off. Left and right are exact. In front, behind, above and below are an estimate: many people hear them on normal stereo, but not all.");
        var header = Ui.Row(Ui.Text("Plays on: " + output.Name, 13, muted: true, margin: new Thickness(0, 0, 8, 0)), mode);

        _status.Text = "Put on your headphones. You hear a short sound from 6 places. Tell me if each one sounds right.";
        ShowStartButtons();

        var card = Ui.Card(Ui.Heading("6 places"), header, _status, _buttons);
        Children.Add(card);

        var single = new WrapPanel();
        foreach (var d in Order)
        {
            var place = d;
            single.Children.Add(Ui.Button(d.ToString(), async (_, _) => await PlayAsync(place),
                tooltip: $"Plays the sound {Directions.Names[d]} one time."));
        }
        var more = Ui.Card(Ui.Short("Play one place", "Plays one place, with no questions. Good to compare two headsets."), single);
        if (!_spatial)
            ((StackPanel)more.Child).Children.Add(Ui.Row(Ui.Button("Open Windows sound settings", (_, _) => Shell.OpenPage("ms-settings:sound"),
                tooltip: "For real 3D: open your headphones in the list, and set \"Spatial sound\" to \"Windows Sonic for Headphones\". I change nothing there.")));
        Children.Add(more);
    }

    private void ShowStartButtons()
    {
        _buttons.Children.Clear();
        _buttons.Children.Add(Ui.Button("Start", async (_, _) => { _step = 0; _missed.Clear(); await StepAsync(); }, main: true,
            tooltip: "Plays the 6 places one after the other."));
    }

    private async Task<bool> PlayAsync(Direction direction)
    {
        _buttons.IsEnabled = false;
        try
        {
            if (_spatial && _deviceId != null)
            {
                try
                {
                    await SpatialSound.PlayAsync(_deviceId, direction);
                    return true;
                }
                catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or InvalidCastException or ArgumentException)
                {
                    Log.Warn("Spatial sound did not play, stereo estimate from now on: " + ex.Message);
                    _spatial = false;
                }
            }
            if (Shell.Audio?.DefaultDevice(Flow.Output) is not { } speaker) { _status.Text = "I find no headphones or speakers."; return false; }
            try { await SoundPlayer.DirectionAsync(speaker, direction); return true; }
            finally { speaker.Dispose(); }
        }
        catch (Exception ex) when (AudioErrors.Is(ex))
        {
            _status.Text = "Windows did not play the sound: " + ex.Message;
            return false;
        }
        finally { _buttons.IsEnabled = true; }
    }

    private async Task StepAsync()
    {
        var place = Order[_step];
        var name = Directions.Names[place];
        _status.Text = $"Listen... ({_step + 1} of {Order.Length})";
        _buttons.Children.Clear();
        if (!await PlayAsync(place)) { ShowStartButtons(); return; }
        _status.Text = $"Did it sound {name}?";
        _buttons.Children.Add(Ui.Button("Yes", async (_, _) => await AnswerAsync(true), main: true));
        _buttons.Children.Add(Ui.Button("No", async (_, _) => await AnswerAsync(false)));
        _buttons.Children.Add(Ui.Button("Play it again", async (_, _) => await StepAsync()));
    }

    private async Task AnswerAsync(bool heard)
    {
        if (!heard) _missed.Add(Order[_step]);
        _step++;
        if (_step < Order.Length) { await StepAsync(); return; }

        Log.Info($"Headphone test done: {Order.Length - _missed.Count} of {Order.Length}, {(_spatial ? "spatial" : "estimate")}");
        var sides = _missed.Where(d => !Directions.IsEstimate(d)).ToList();
        var places = _missed.Where(Directions.IsEstimate).Select(d => Directions.Names[d]).ToList();
        _status.Text = (sides.Count, places.Count) switch
        {
            (0, 0) => "All 6 places sound right. Your headphones work well.",
            (2, _) => "Left and right both sounded wrong. Check that the headphones are on the right way (L on the left ear). If you heard nothing, go to Fix my problem > I hear nothing.",
            (1, _) => $"The {Directions.Names[sides[0]]} side did not sound right. Push the plug in firmly, check the balance in your headset app, and try other headphones. One side can be broken.",
            _ when _spatial => $"Left and right work. These places did not sound right: {string.Join(", ", places)}. Spatial sound fits some ears better than others. You can try another spatial sound type in the Windows sound settings.",
            _ => $"Left and right work. These places did not sound right: {string.Join(", ", places)}. That is normal on plain stereo. For real 3D, turn on Windows Sonic for Headphones (button below).",
        };
        Shell.Say?.Invoke(_missed.Count == 0
            ? "Up, down, front, back. Like flying a saucer. I mean... like a roller coaster. A normal ride."
            : "Hmm. Let me help, fellow human.");
        _buttons.Children.Clear();
        _buttons.Children.Add(Ui.Button("Test again", async (_, _) => { _step = 0; _missed.Clear(); await StepAsync(); }));
    }
}
