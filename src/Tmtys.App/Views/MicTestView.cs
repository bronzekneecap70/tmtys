using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tmtys.App.Services;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Mic test: live level bar, record 5 seconds and hear it back. The recording lives in memory only and is
/// deleted when the user leaves the page. Also the Mic level helper (3 s quiet, then 5 s talking).
/// </summary>
public sealed class MicTestView : StackPanel
{
    private readonly bool _helper;
    private readonly LevelBar _bar = new();
    private readonly TextBlock _status = Ui.Text("", 14, margin: new Thickness(0, 6, 0, 0));
    private readonly WrapPanel _buttons = new();
    private readonly DispatcherTimer _ui = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private MicListener? _mic;
    private float _peak;
    private float[]? _recording;
    private bool _busy;

    public MicTestView(bool helper)
    {
        _helper = helper;
        _ui.Tick += (_, _) => { _bar.Set(_peak); _peak *= 0.6f; };
        Loaded += (_, _) => { Shell.AudioChanged += Restart; Restart(); };
        Unloaded += (_, _) => { Shell.AudioChanged -= Restart; StopMic(); _recording = null; };
    }

    private void Restart()
    {
        if (_busy) return;
        StopMic();
        // The bar, status and buttons are reused: take them out of the old card first.
        foreach (var e in new FrameworkElement[] { _bar, _status, _buttons })
            if (e.Parent is Panel old) old.Children.Remove(e);
        Children.Clear();
        if (Shell.Audio is not { } audio) { Children.Add(Shell.NoAudioCard()); return; }
        var device = audio.DefaultDevice(Flow.Input);
        if (device == null)
        {
            Children.Add(Ui.Card(Ui.Heading("No mic found"), Ui.Text("Plug in a mic or headset. If it is plugged in, go to Fix my problem > Nobody hears me.", muted: true)));
            return;
        }

        string name;
        try { name = device.FriendlyName; } catch (System.Runtime.InteropServices.COMException) { name = "your mic"; }
        try
        {
            _mic = new MicListener(device);
            _mic.Level += p => { if (p > _peak) _peak = p; };
            _mic.Stopped += why => Dispatcher.BeginInvoke(() => { if (why != null) _status.Text = "The mic stopped. Windows said: " + why; });
            _mic.Start();
            _ui.Start();
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or ArgumentException or InvalidOperationException)
        {
            Children.Add(Ui.Card(Ui.Heading("Earl cannot listen to your mic"),
                Ui.Text("Windows did not let the program use the mic. Check the mic privacy setting (Fix my problem > Nobody hears me).\n\nWindows said: " + ex.Message, muted: true)));
            return;
        }

        var header = Ui.Text($"Mic: {name}", 13, muted: true);
        if (_helper)
        {
            _status.Text = "Earl checks your mic level in two steps: 3 seconds of quiet, then 5 seconds of normal talking.";
            _buttons.Children.Clear();
            _buttons.Children.Add(Ui.Button("Check my mic level", async (_, _) => await HelperAsync(), main: true));
            Children.Add(Ui.Card(Ui.Heading("Mic level helper"), header, _bar, _status, _buttons));
        }
        else
        {
            _status.Text = "Talk. The bar moves when your mic hears you.";
            _buttons.Children.Clear();
            _buttons.Children.Add(Ui.Button("Record 5 seconds", async (_, _) => await RecordAsync(), main: true,
                tooltip: "Records 5 seconds into memory. It is never saved to a file."));
            Children.Add(Ui.Card(Ui.Heading("Level and recording"), header, _bar, _status, _buttons,
                Ui.Text("Privacy: the recording stays in memory and is deleted when you leave this page.", 11, muted: true, margin: new Thickness(0, 10, 0, 0))));
        }
    }

    private void StopMic()
    {
        _ui.Stop();
        _mic?.Dispose();
        _mic = null;
        _bar.Set(0);
    }

    private async Task RecordAsync()
    {
        if (_mic == null || _busy) return;
        _busy = true;
        _buttons.IsEnabled = false;
        try
        {
            _status.Text = "Recording... say something (5 seconds).";
            _recording = await _mic.KeepAsync(5);
            _status.Text = "Done. Click \"Play it back\" to hear yourself.";
            _buttons.Children.Clear();
            _buttons.Children.Add(Ui.Button("Play it back", async (_, _) => await PlayBackAsync(), main: true));
            _buttons.Children.Add(Ui.Button("Record again", async (_, _) => await RecordAsync()));
        }
        catch (TaskCanceledException) { _status.Text = "The recording stopped."; }
        finally { _busy = false; _buttons.IsEnabled = true; }
    }

    private async Task PlayBackAsync()
    {
        if (_recording == null || _mic == null || Shell.Audio?.DefaultDevice(Flow.Output) is not { } speaker)
        {
            _status.Text = "Earl finds no speaker or headset to play it on.";
            return;
        }
        _busy = true;
        _buttons.IsEnabled = false;
        try
        {
            _status.Text = "Playing...";
            await SoundPlayer.MonoAsync(speaker, _recording, _mic.SampleRate);
            _status.Text = "Did you hear yourself? If yes, your mic works. If no sound came, go to Speaker test.";
        }
        catch (Exception ex) when (ex is System.Runtime.InteropServices.COMException or InvalidOperationException or ArgumentException)
        {
            _status.Text = "Windows did not play the sound: " + ex.Message;
        }
        finally { _busy = false; _buttons.IsEnabled = true; speaker.Dispose(); }
    }

    private async Task HelperAsync()
    {
        if (_mic == null || _busy) return;
        _busy = true;
        _buttons.IsEnabled = false;
        try
        {
            _status.Text = "Step 1 of 2: be quiet for 3 seconds...";
            var quiet = LevelStats.From(await _mic.KeepAsync(3));
            _status.Text = "Step 2 of 2: talk normally for 5 seconds, like in a game chat...";
            var talking = LevelStats.From(await _mic.KeepAsync(5));
            var verdict = MicLevel.Judge(quiet, talking);
            _status.Text = MicLevel.Text(verdict);
            Shell.Say?.Invoke(verdict == MicVerdict.Good ? "You sound great. Very human. Like me." : "I have a tip for you, fellow human.");

            _buttons.Children.Clear();
            var mic = Shell.Audio?.Read().DefaultInput;
            if (mic?.Volume is { } v && MicLevel.SuggestedVolume(verdict, v) is { } suggested)
                _buttons.Children.Add(Ui.Button($"Set mic volume to {Fix.Percent(suggested)}",
                    (_, _) => Shell.ApplyFix(new Fix.SetVolume(mic.Id, mic.Name, suggested)), main: true,
                    tooltip: $"Your mic is at {Fix.Percent(v)} now. You can undo it."));
            _buttons.Children.Add(Ui.Button("Check again", async (_, _) => await HelperAsync()));
        }
        catch (TaskCanceledException) { _status.Text = "The check stopped."; }
        finally { _busy = false; _buttons.IsEnabled = true; }
    }
}
