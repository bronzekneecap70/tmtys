using System.Windows;
using System.Windows.Controls;
using Tmtys.App.Services;
using Tmtys.Core;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Sound Check (Headphone Test): three quiet tones (bass, middle, highs) and a balance test (left, center, right).
/// The user answers what they hear; the result is one plain line for bass, highs and balance, with tips.
/// The tones start quiet. Louder and Quieter change the test volume only (never the Windows volume).
/// </summary>
public sealed class SoundCheckView : StackPanel
{
    private static readonly (Band Band, string Name, string Tip)[] Tones =
    {
        (Band.Low, "Bass (60 Hz)", "A deep hum. Small speakers cannot play it."),
        (Band.Middle, "Middle (1 kHz)", "A clear beep, like a phone tone."),
        (Band.High, "Highs (10 kHz)", "A thin, high whistle."),
    };

    private readonly Dictionary<Band, Heard> _answers = new();
    private readonly List<(Side Played, Side Answer)> _balance = new();
    private Side[] _rounds = Array.Empty<Side>();
    private Task _queue = Task.CompletedTask;
    private bool _tonePlaying;

    public SoundCheckView()
    {
        Loaded += (_, _) => Build();
    }

    private void Build()
    {
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        var snap = Shell.Read(fresh: true);
        var output = Shell.TestOutput(snap);
        if (output == null)
        {
            Children.Add(Ui.Card(Ui.Heading("No headphones or speakers found"), Ui.Text("Plug them in. Then go to Fix My Problem > I Hear Nothing.", muted: true)));
            return;
        }

        var level = Ui.Text($"Test volume: {App.Settings.TestVolume}%", 13, muted: true, margin: new Thickness(0, 8, 12, 0));
        Children.Add(Ui.Card(Ui.Heading("Turn your volume down first"),
            Ui.Short("The tones start quiet. Make them louder only if you need to.", "Louder and Quieter change only the test sounds of this program (the same test volume as 6 Places). The Windows volume does not change."),
            Shell.OutputPicker(snap, Build),
            Ui.Row(level,
                Ui.Button("Quieter", (_, _) => { SetVolume(-10); level.Text = $"Test volume: {App.Settings.TestVolume}%"; }, tooltip: "10% quieter."),
                Ui.Button("Louder", (_, _) => { SetVolume(10); level.Text = $"Test volume: {App.Settings.TestVolume}%"; }, tooltip: "10% louder."))));

        var tones = Ui.Card(Ui.Heading("Bass, middle and highs"), Ui.Text("Play each tone. Then click what you hear.", 13, muted: true, margin: new Thickness(0, 0, 0, 4)));
        foreach (var (band, name, tip) in Tones)
        {
            var b = band;
            var row = Ui.Row(Ui.Button("Play", async (_, _) => await PlayToneAsync(b), main: !_answers.ContainsKey(b), tooltip: tip),
                Ui.Text(name, 14, bold: true, margin: new Thickness(4, 14, 12, 0)));
            foreach (var (heard, label) in new[] { (Heard.Well, "I hear it well"), (Heard.Quiet, "Quiet"), (Heard.Nothing, "I hear nothing") })
            {
                var h = heard;
                var answer = Ui.Button(_answers.TryGetValue(b, out var given) && given == h ? "✓ " + label : label, (_, _) => { _answers[b] = h; Build(); });
                row.Children.Add(answer);
            }
            ((StackPanel)tones.Child).Children.Add(row);
        }
        Children.Add(tones);

        var balance = Ui.Card(Ui.Heading("Balance"),
            Ui.Text(_rounds.Length == 0 ? $"A sound plays at the left, in the center or at the right, {SoundCheck.BalanceCount} times, in a new order each time. Click where you hear it."
                : _balance.Count < _rounds.Length ? $"Sound {_balance.Count + 1} of {_rounds.Length}: where did you hear it?" : "Done.", 13, muted: true));
        if (_rounds.Length == 0 || _balance.Count == _rounds.Length)
            ((StackPanel)balance.Child).Children.Add(Ui.Row(Ui.Button(_rounds.Length == 0 ? "Start" : "Again", async (_, _) =>
            {
                _rounds = SoundCheck.BalanceRounds(Random.Shared);
                _balance.Clear();
                Build();
                await PlayBalanceAsync();
            }, main: _rounds.Length == 0)));
        else
        {
            var row = Ui.Row(Ui.Button("Play again", async (_, _) => await PlayBalanceAsync()));
            foreach (var side in Enum.GetValues<Side>())
            {
                var s = side;
                row.Children.Add(Ui.Button(side.ToString(), async (_, _) =>
                {
                    _balance.Add((_rounds[_balance.Count], s));
                    Build();
                    if (_balance.Count < _rounds.Length) await PlayBalanceAsync();
                }, main: true));
            }
            ((StackPanel)balance.Child).Children.Add(row);
        }
        Children.Add(balance);

        var lines = SoundCheck.Judge(_answers, _balance.Count == _rounds.Length ? _balance : Array.Empty<(Side, Side)>());
        if (lines.Count > 0)
        {
            var result = Ui.Card(Ui.Heading("Result"));
            foreach (var line in lines)
            {
                var row = Ui.Row(Ui.Tag(line.Ok ? "OK" : "CHECK", line.Ok ? "PopGreenBrush" : "PopYellowBrush",
                        line.Ok ? "This is fine." : "Something to check. The tip below says how."),
                    Ui.Text($"{line.Area}: {line.Text}", 14, bold: true));
                ((StackPanel)result.Child).Children.Add(row);
                if (line.Tip != null) ((StackPanel)result.Child).Children.Add(Ui.Text(line.Tip, 13, muted: true, margin: new Thickness(0, 0, 0, 8)));
            }
            Children.Add(result);
        }
    }

    private static void SetVolume(int change)
    {
        App.Settings.TestVolume = Math.Clamp(App.Settings.TestVolume + change, 5, 100);
        App.SaveSettings();
    }

    /// <summary>The tones are half the level of the other test sounds: a steady sine sounds louder than a chime.</summary>
    private static float Amplitude => AppSettings.TestAmplitude(App.Settings.TestVolume) * 0.5f;

    /// <summary>A second click on Play while the same tone plays is ignored (no pile of tones).</summary>
    private async Task PlayToneAsync(Band band)
    {
        if (_tonePlaying) return;
        _tonePlaying = true;
        try { await PlayAsync((rate, channels) => SoundCheck.Tone(rate, channels, SoundCheck.Hz[band], 1.5, Amplitude)); }
        finally { _tonePlaying = false; }
    }

    /// <summary>The balance sound of the current round. Fast answers never skip a sound: each one waits its turn.</summary>
    private Task PlayBalanceAsync()
    {
        if (_balance.Count >= _rounds.Length) return Task.CompletedTask;
        var side = _rounds[_balance.Count];
        return PlayAsync((rate, channels) => SoundCheck.Tone(rate, channels, 700, 0.8, Amplitude * 1.4f, SoundCheck.Pan(side)));
    }

    /// <summary>Plays after the sound before it ends (a queue), so two sounds never overlap and none is lost.</summary>
    private Task PlayAsync(Func<int, int, float[]> make)
    {
        var before = _queue;
        var next = PlayAfterAsync(before, make);
        _queue = next;
        return next;
    }

    private async Task PlayAfterAsync(Task before, Func<int, int, float[]> make)
    {
        try { await before; }
        catch (Exception ex) when (ex is not OutOfMemoryException) { /* the sound before had its own error: play this one anyway */ }
        if (Shell.OpenTestSpeaker() is not { } speaker) return;
        try { await SoundPlayer.MadeAsync(speaker, make); }
        catch (Exception ex) when (AudioErrors.Is(ex))
        {
            Log.Warn("Sound Check: " + ex.Message);
            if (Window.GetWindow(this) is { } owner) MessageDialog.Show(owner, "No sound", "Windows did not let me play the test sound. Check that your speakers or headphones are plugged in.");
        }
        finally { speaker.Dispose(); }
    }
}
