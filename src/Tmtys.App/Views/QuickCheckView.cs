using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;
using Tmtys.App.Services;
using Tmtys.Core;
using Tmtys.Core.Audio;

namespace Tmtys.App.Views;

/// <summary>
/// Quick Check: one button before a game or a call. It listens to the mic for 3 seconds (level only, in memory,
/// never saved), plays a short sound and asks if the user heard it, runs the Windows checks for mic and sound,
/// and says "ready" or lists the problems with Fix buttons.
/// The mic is opened only after the click.
/// </summary>
public sealed class QuickCheckView : StackPanel
{
    private const double ListenSeconds = 3;
    private readonly LevelBar _bar = new();
    private readonly DispatcherTimer _ui = new() { Interval = TimeSpan.FromMilliseconds(60) };
    private readonly Random _random = new();
    private IReadOnlyList<Finding>? _last;
    private Finding? _voiceOk;
    private Finding? _hearing;
    private TaskCompletionSource<bool>? _answer;
    private float _peak;
    private bool _busy;

    public QuickCheckView()
    {
        _ui.Tick += (_, _) => { _bar.Set(_peak); _peak *= 0.6f; };
        Loaded += (_, _) => { Shell.AudioChanged += OnAudioChanged; Show(); };
        Unloaded += (_, _) => { Shell.AudioChanged -= OnAudioChanged; _ui.Stop(); _answer?.TrySetCanceled(); };
    }

    /// <summary>After a fix (or a device change) the list runs again, without listening again.</summary>
    private void OnAudioChanged()
    {
        if (_busy || _last == null) return;
        // The old mic level may not be true after a volume fix: keep only a good result, and listen again on "Check again".
        var list = Diagnose.Quick(Shell.Read(), null).ToList();
        if (_voiceOk != null) list.Add(_voiceOk);
        if (_hearing is { Level: FindingLevel.Ok }) list.Add(_hearing);
        Show(list);
    }

    private void Show(IReadOnlyList<Finding>? findings = null)
    {
        if (_bar.Parent is Panel old) old.Children.Remove(_bar);
        Children.Clear();
        if (Shell.Audio is null) { Children.Add(Shell.NoAudioCard()); return; }
        _last = findings;

        var ignored = App.Settings.IgnoredChecks;
        var open = findings?.Where(f => f.Level == FindingLevel.Problem && !ignored.Contains(f.Title)).ToList() ?? new List<Finding>();
        var oneClick = open.Where(f => f.Fix is { } x && x is not Fix.OpenPage).Select(f => f.Fix!).ToList();
        var start = Ui.Button(findings == null ? "Start Quick Check" : "Check again", async (_, _) => await RunAsync(), main: oneClick.Count < 2,
            tooltip: "Listens to your mic for 3 seconds (only the level, nothing is saved), plays a short sound, then checks your sound settings.");
        if (findings == null)
        {
            Children.Add(Ui.Card(Ui.Heading("Ready for a game or a call?"),
                Ui.Short("Click Start, say something for 3 seconds, then tell me if you hear a short sound.", "I check your mic, your speaker or headset, the volumes, the mic privacy setting and the chat devices. I only look at the mic level: nothing is recorded or saved. The test sound plays on the speaker or headset that Windows uses, at the test volume (Headphone Test)."),
                Ui.Row(start)));
            return;
        }

        var ready = Diagnose.IsReady(findings, ignored);
        var tag = ready ? Ui.Tag("READY", "PopGreenBrush", "No problem found in Windows (or only problems you ignore). Your mic hears you and your sound is on.")
                        : Ui.Tag("NOT READY", "PopRedBrush", "Something stops your mic or your sound. Fix the lines below from the top, or ignore a line you do not care about.");
        var line = ready ? "All good. Have fun." : open.Count == 1 ? "I found 1 problem. Click its button to fix it." : $"I found {open.Count} problems. Fix them from the top.";
        var buttons = Ui.Row(start);
        if (oneClick.Count > 1)
            buttons.Children.Insert(0, Ui.Button($"Fix all ({oneClick.Count})", (_, _) => Shell.ApplyAll(oneClick), main: true,
                tooltip: "Does every fix below in one click. Windows pages are not opened. The blue Undo button puts the changes back, one at a time."));
        Children.Add(Ui.Card(Ui.Row(tag, Ui.Text(line, 15, bold: true)), buttons));

        foreach (var f in open)
            Children.Add(FindingCard.Build(f, Ui.Button("Ignore", (_, _) => SetIgnored(f.Title, true),
                tooltip: "Hide this problem in Quick Check from now on. It no longer stops \"ready\". You can stop ignoring it at the bottom of the page.")));
        var ok = findings.Where(f => f.Level == FindingLevel.Ok).ToList();
        if (ok.Count > 0)
            Children.Add(Ui.Card(Ui.Text($"OK ({ok.Count})", 14, bold: true),
                Ui.Text(string.Join("\n", ok.Select(f => "✓ " + f.Title)), 13, muted: true)));

        var hidden = findings.Where(f => f.Level == FindingLevel.Problem && ignored.Contains(f.Title)).ToList();
        if (hidden.Count > 0) Children.Add(IgnoredCard(hidden));
    }

    /// <summary>The ignored problems: one tidy row each, the name on the left and "Stop ignoring" on the right.</summary>
    private Border IgnoredCard(IReadOnlyList<Finding> hidden)
    {
        var card = Ui.Card(Ui.Short($"Ignored ({hidden.Count})", "Problems you chose to ignore. They do not stop READY. Click \"Stop ignoring\" to check them again.", 14, muted: false));
        var body = (StackPanel)card.Child;
        ((TextBlock)((DockPanel)body.Children[0]).Children[1]).FontWeight = FontWeights.Bold;
        for (var i = 0; i < hidden.Count; i++)
        {
            var f = hidden[i];
            var row = new DockPanel { Margin = new Thickness(0, i == 0 ? 0 : 6, 0, 0) };
            var button = Ui.Button("Stop ignoring", (_, _) => SetIgnored(f.Title, false),
                tooltip: "Show this problem again. It stops \"ready\" again until it is fixed.");
            button.Margin = new Thickness(12, 0, 0, 0);
            button.VerticalAlignment = VerticalAlignment.Center;
            DockPanel.SetDock(button, Dock.Right);
            row.Children.Add(button);
            var title = Ui.Text("• " + f.Title, 13, muted: true);
            title.VerticalAlignment = VerticalAlignment.Center;
            row.Children.Add(title);
            body.Children.Add(row);
        }
        return card;
    }

    private void SetIgnored(string title, bool ignore)
    {
        var list = App.Settings.IgnoredChecks;
        if (ignore) { if (!list.Contains(title)) list.Add(title); }
        else list.Remove(title);
        App.SaveSettings();
        Log.Info(ignore ? "Quick Check: a problem is ignored" : "Quick Check: a problem is shown again");
        Show(_last);
    }

    private async Task RunAsync()
    {
        if (_busy) return;
        _busy = true;
        try
        {
            if (_bar.Parent is Panel old) old.Children.Remove(_bar);
            Children.Clear();
            var status = Ui.Text("Say something now... (3 seconds)", 15, bold: true, margin: new Thickness(0, 0, 0, 8));
            Children.Add(Ui.Card(Ui.Heading("Listening"), status, _bar));

            var voice = await ListenAsync(status);
            var snap = Shell.Read(fresh: true);
            _hearing = snap.DefaultOutput is { } output ? await HearingAsync(output) : null;
            var findings = Diagnose.Quick(snap, voice).ToList();
            if (_hearing != null) findings.Insert(_hearing.Level == FindingLevel.Problem ? 0 : findings.Count, _hearing);
            _voiceOk = findings.FirstOrDefault(f => f.Level == FindingLevel.Ok && f.Title == "Your mic hears you");
            var ready = Diagnose.IsReady(findings, App.Settings.IgnoredChecks);
            Log.Info($"Quick Check: {(ready ? "ready" : "not ready")}, {findings.Count(f => f.Level == FindingLevel.Problem && !App.Settings.IgnoredChecks.Contains(f.Title))} problems, mic level {(voice == null ? "not checked" : "checked")}, sound {(_hearing == null ? "not played" : _hearing.Level == FindingLevel.Ok ? "heard" : "not heard")}");
            _busy = false;
            Show(findings);
            var lines = ready ? EarlQuotes.QuickReady : EarlQuotes.QuickNotReady;
            Shell.Say?.Invoke(lines[_random.Next(lines.Count)]);
        }
        catch (TaskCanceledException) { Log.Info("Quick Check: page left during the sound test"); }
        finally { _busy = false; _answer = null; }
    }

    /// <summary>
    /// Step 2: a short chime plays on the speaker or headset that Windows uses. The user clicks "Yes" or "No".
    /// "Play again" plays it one more time. The result is a finding (OK, or a problem with a way to fix it).
    /// </summary>
    private async Task<Finding> HearingAsync(AudioDevice output)
    {
        if (_bar.Parent is Panel old) old.Children.Remove(_bar);
        Children.Clear();
        var answer = _answer = new TaskCompletionSource<bool>();
        var status = Ui.Text("Listen... a short sound plays now.", 15, bold: true, margin: new Thickness(0, 0, 0, 4));
        var buttons = Ui.Row();
        Children.Add(Ui.Card(Ui.Heading("Do you hear me?"), status, Ui.Text($"Plays on: {output.Name}", 13, muted: true), buttons));

        async Task PlayAsync()
        {
            buttons.IsEnabled = false;
            try
            {
                if (Shell.Audio?.DefaultDevice(Flow.Output) is { } speaker)
                    using (speaker) await SoundPlayer.DirectionAsync(speaker, Direction.Front, AppSettings.TestAmplitude(App.Settings.TestVolume));
            }
            catch (Exception ex) when (AudioErrors.Is(ex)) { Log.Warn("Quick Check sound: " + ex.Message); }
            finally { buttons.IsEnabled = true; status.Text = "Did you hear the sound?"; }
        }

        buttons.Children.Add(Ui.Button("Yes, I heard it", (_, _) => answer.TrySetResult(true), main: true));
        buttons.Children.Add(Ui.Button("No", (_, _) => answer.TrySetResult(false)));
        buttons.Children.Add(Ui.Button("Play again", async (_, _) => await PlayAsync()));
        await PlayAsync();
        return Diagnose.Hearing(output, await answer.Task);
    }

    /// <summary>3 seconds of the default mic, level only. Null when there is no mic or Windows does not let us listen.</summary>
    private async Task<LevelStats?> ListenAsync(TextBlock status)
    {
        var device = Shell.Audio?.DefaultDevice(Flow.Input);
        if (device == null) return null;
        try
        {
            using var mic = new MicListener(device);
            mic.Level += p => { if (p > _peak) _peak = p; };
            mic.Start();
            _ui.Start();
            var samples = mic.KeepAsync(ListenSeconds);
            var done = await Task.WhenAny(samples, Task.Delay(TimeSpan.FromSeconds(ListenSeconds + 3)));
            return done == samples && samples.IsCompletedSuccessfully ? LevelStats.From(samples.Result) : null;
        }
        catch (Exception ex) when (AudioErrors.Is(ex))
        {
            Log.Warn("Quick Check could not listen: " + ex.Message);
            status.Text = "I could not listen to your mic. I check the rest.";
            return null;
        }
        finally
        {
            _ui.Stop();
            _bar.Set(0);
            device.Dispose();
        }
    }
}
