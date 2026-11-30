using System.Windows;
using System.Windows.Controls;
using Tmtys.App.Services;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>Speaker test: a soft beep on the left, then on the right. The user answers "I heard it" or "I did not".</summary>
public sealed class SpeakerTestView : StackPanel
{
    private static readonly (string Side, int Channel)[] Steps = { ("left", 0), ("right", 1) };
    private readonly TextBlock _status = Ui.Text("", 14, margin: new Thickness(0, 6, 0, 0));
    private readonly WrapPanel _buttons = new();
    private readonly List<string> _missed = new();
    private int _step;

    public SpeakerTestView()
    {
        Loaded += (_, _) => Build();
    }

    private void Build()
    {
        foreach (var e in new FrameworkElement[] { _status, _buttons })
            if (e.Parent is Panel old) old.Children.Remove(e);
        Children.Clear();
        if (Shell.Audio is not { } audio) { Children.Add(Shell.NoAudioCard()); return; }
        var output = audio.Read().DefaultOutput;
        if (output == null)
        {
            Children.Add(Ui.Card(Ui.Heading("No speaker or headset found"), Ui.Text("Plug one in. Then go to Fix my problem > I hear nothing.", muted: true)));
            return;
        }
        _status.Text = "Earl plays a soft beep on the left side, then on the right side. Put on your headset, or sit in front of your speakers.";
        _buttons.Children.Clear();
        _buttons.Children.Add(Ui.Button("Start", async (_, _) => { _step = 0; _missed.Clear(); await PlayStepAsync(); }, main: true));
        _buttons.Children.Add(Ui.Button("Beep on both sides", async (_, _) => await BeepAsync(-1), tooltip: "One beep on all speakers."));
        Children.Add(Ui.Card(Ui.Heading("Left and right"), Ui.Text($"Plays on: {output.Name}", 13, muted: true), _status, _buttons));
    }

    private async Task<bool> BeepAsync(int channel)
    {
        if (Shell.Audio?.DefaultDevice(Flow.Output) is not { } speaker) { _status.Text = "Earl finds no speaker or headset."; return false; }
        _buttons.IsEnabled = false;
        try { await SoundPlayer.ToneAsync(speaker, channel); return true; }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
        {
            _status.Text = "Windows did not play the beep: " + ex.Message;
            return false;
        }
        finally { _buttons.IsEnabled = true; speaker.Dispose(); }
    }

    private async Task PlayStepAsync()
    {
        var (side, channel) = Steps[_step];
        _status.Text = $"Listen... the beep is on the {side}.";
        _buttons.Children.Clear();
        if (!await BeepAsync(channel)) return;
        _status.Text = $"Did you hear the beep on the {side}?";
        _buttons.Children.Add(Ui.Button("I heard it", async (_, _) => await AnswerAsync(true), main: true));
        _buttons.Children.Add(Ui.Button("I did not", async (_, _) => await AnswerAsync(false)));
        _buttons.Children.Add(Ui.Button("Play it again", async (_, _) => await PlayStepAsync()));
    }

    private async Task AnswerAsync(bool heard)
    {
        if (!heard) _missed.Add(Steps[_step].Side);
        _step++;
        if (_step < Steps.Length) { await PlayStepAsync(); return; }

        _buttons.Children.Clear();
        _status.Text = _missed.Count switch
        {
            0 => "Both sides work. Your sound is fine.",
            2 => "You heard nothing. Go to Fix my problem > I hear nothing. Earl checks the usual causes.",
            _ => $"The {_missed[0]} side did not play. Check the cable (push it in firmly), and the balance in your headset app. Some headsets have a broken side.",
        };
        Shell.Say?.Invoke(_missed.Count == 0 ? "Stereo! My favorite. Where I come from we have nine speakers." : "Hmm. Let me help, fellow human.");
        _buttons.Children.Add(Ui.Button("Test again", async (_, _) => { _step = 0; _missed.Clear(); await PlayStepAsync(); }));
    }
}
